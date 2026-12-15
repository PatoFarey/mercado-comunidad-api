// Reduce las imágenes antiguas del bucket de Cloudflare R2.
// Usa los mismos parámetros que BlobStorageService.ProcessImageAsync: máx 900 px, WebP calidad 75.
//
// Por defecto es DRY-RUN (no modifica nada). Para aplicar los cambios usa --apply.
// Sobrescribe el objeto en la MISMA clave, así las URLs guardadas en MongoDB no cambian.
// Antes de sobrescribir copia el original a "_backup-originales/<clave>" (desactivable con --no-backup).
//
// Credenciales por variables de entorno (no se leen de appsettings):
//   R2_ACCOUNT_ID, R2_ACCESS_KEY_ID, R2_SECRET_ACCESS_KEY, R2_BUCKET
//
// Opciones:
//   --apply              aplica los cambios (sin esto, solo simula)
//   --prefix=product/    carpeta a procesar (default: product/)
//   --min-kb=150         solo procesa objetos de al menos N KB (default: 150)
//   --concurrency=4      objetos en paralelo (default: 4)
//   --limit=0            procesa como máximo N objetos (0 = sin límite; útil para probar con pocos)
//   --no-backup          no copia los originales (no recomendado)

import {
  S3Client,
  ListObjectsV2Command,
  GetObjectCommand,
  PutObjectCommand,
  CopyObjectCommand,
} from '@aws-sdk/client-s3'
import sharp from 'sharp'
import { writeFileSync } from 'node:fs'

const MAX_DIMENSION = 900
const WEBP_QUALITY = 75
const BACKUP_PREFIX = '_backup-originales/'
const IMAGE_EXT = /\.(jpe?g|png|webp)$/i // gif/svg se omiten a propósito (animados / vectoriales)

const args = Object.fromEntries(
  process.argv.slice(2).map((a) => {
    const [k, v] = a.replace(/^--/, '').split('=')
    return [k, v ?? true]
  })
)
const APPLY = args.apply === true
const PREFIX = typeof args.prefix === 'string' ? args.prefix : 'product/'
const MIN_BYTES = Number(args['min-kb'] ?? 150) * 1024
const CONCURRENCY = Number(args.concurrency ?? 4)
const LIMIT = Number(args.limit ?? 0)
const BACKUP = args['no-backup'] !== true

const { R2_ACCOUNT_ID, R2_ACCESS_KEY_ID, R2_SECRET_ACCESS_KEY, R2_BUCKET } = process.env
if (!R2_ACCOUNT_ID || !R2_ACCESS_KEY_ID || !R2_SECRET_ACCESS_KEY || !R2_BUCKET) {
  console.error('Faltan variables de entorno: R2_ACCOUNT_ID, R2_ACCESS_KEY_ID, R2_SECRET_ACCESS_KEY, R2_BUCKET')
  process.exit(1)
}
if (PREFIX.startsWith(BACKUP_PREFIX)) {
  console.error('El prefijo no puede ser la carpeta de respaldo.')
  process.exit(1)
}

const s3 = new S3Client({
  region: 'auto',
  endpoint: `https://${R2_ACCOUNT_ID}.r2.cloudflarestorage.com`,
  credentials: { accessKeyId: R2_ACCESS_KEY_ID, secretAccessKey: R2_SECRET_ACCESS_KEY },
  forcePathStyle: true,
})

const fmt = (bytes) => `${(bytes / 1024).toFixed(0)} KB`

async function* listObjects() {
  let token
  do {
    const res = await s3.send(
      new ListObjectsV2Command({ Bucket: R2_BUCKET, Prefix: PREFIX, ContinuationToken: token })
    )
    for (const obj of res.Contents ?? []) yield obj
    token = res.IsTruncated ? res.NextContinuationToken : undefined
  } while (token)
}

async function processObject(obj) {
  const key = obj.Key
  const original = obj.Size
  const get = await s3.send(new GetObjectCommand({ Bucket: R2_BUCKET, Key: key }))
  const input = Buffer.from(await get.Body.transformToByteArray())

  // .rotate() aplica la orientación EXIF (los navegadores la respetan en <img>) y la elimina
  const output = await sharp(input)
    .rotate()
    .resize(MAX_DIMENSION, MAX_DIMENSION, { fit: 'inside', withoutEnlargement: true })
    .webp({ quality: WEBP_QUALITY })
    .toBuffer()

  // Si no se logra reducir al menos un 10 %, se deja el original
  if (output.length >= original * 0.9) {
    return { key, status: 'omitido (sin ganancia)', original, optimized: original }
  }

  if (APPLY) {
    if (BACKUP) {
      await s3.send(
        new CopyObjectCommand({
          Bucket: R2_BUCKET,
          Key: BACKUP_PREFIX + key,
          CopySource: `${R2_BUCKET}/${encodeURIComponent(key).replace(/%2F/g, '/')}`,
        })
      )
    }
    await s3.send(
      new PutObjectCommand({
        Bucket: R2_BUCKET,
        Key: key,
        Body: output,
        ContentType: 'image/webp',
        CacheControl: 'public, max-age=31536000, immutable',
      })
    )
  }
  return { key, status: APPLY ? 'optimizado' : 'se optimizaría', original, optimized: output.length }
}

async function main() {
  console.log(`${APPLY ? 'APLICANDO' : 'DRY-RUN (no se modifica nada; usa --apply para aplicar)'}`)
  console.log(`Bucket: ${R2_BUCKET} | prefijo: "${PREFIX}" | mínimo: ${fmt(MIN_BYTES)} | respaldo: ${BACKUP ? 'sí' : 'NO'}\n`)

  const candidates = []
  let scanned = 0
  for await (const obj of listObjects()) {
    scanned++
    if (obj.Key.startsWith(BACKUP_PREFIX)) continue
    if (!IMAGE_EXT.test(obj.Key)) continue
    if (obj.Size < MIN_BYTES) continue
    candidates.push(obj)
    if (LIMIT > 0 && candidates.length >= LIMIT) break
  }
  console.log(`Objetos revisados: ${scanned} | candidatos (>= ${fmt(MIN_BYTES)}): ${candidates.length}\n`)

  const results = []
  let index = 0
  const worker = async () => {
    while (index < candidates.length) {
      const obj = candidates[index++]
      try {
        const r = await processObject(obj)
        results.push(r)
        console.log(`[${results.length}/${candidates.length}] ${r.status}: ${r.key}  ${fmt(r.original)} -> ${fmt(r.optimized)}`)
      } catch (err) {
        results.push({ key: obj.Key, status: `error: ${err.message}`, original: obj.Size, optimized: obj.Size })
        console.error(`[error] ${obj.Key}: ${err.message}`)
      }
    }
  }
  await Promise.all(Array.from({ length: CONCURRENCY }, worker))

  const before = results.reduce((s, r) => s + r.original, 0)
  const after = results.reduce((s, r) => s + r.optimized, 0)
  const errors = results.filter((r) => r.status.startsWith('error')).length
  console.log(`\nResumen: ${results.length} objetos | ${fmt(before)} -> ${fmt(after)} (ahorro ${fmt(before - after)}) | errores: ${errors}`)

  const report = `optimize-report-${APPLY ? 'apply' : 'dry-run'}-${Date.now()}.csv`
  writeFileSync(
    report,
    'key,status,original_bytes,optimized_bytes\n' +
      results.map((r) => `"${r.key}","${r.status}",${r.original},${r.optimized}`).join('\n')
  )
  console.log(`Reporte: ${report}`)
}

main().catch((e) => {
  console.error(e)
  process.exit(1)
})
