using System.Collections.Concurrent;

namespace ApiMercadoComunidad.Services;

/// <summary>
/// Caché de los ids de tiendas activas (y habilitadas) por comunidad, que se usa en el listado de productos.
/// Se invalida al modificar tiendas o su vínculo con comunidades; el TTL es una red de seguridad
/// para cambios hechos fuera de la API (por ejemplo, directamente en la base de datos).
/// </summary>
public class ActiveStoresCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(2);
    private readonly ConcurrentDictionary<string, (List<string> Ids, DateTime ExpiresAt)> _items = new();

    // Versión: evita que una carga iniciada antes de una invalidación repueble el caché con datos viejos
    private long _version;

    public async Task<List<string>> GetOrLoadAsync(string communityMongoId, Func<Task<List<string>>> loader)
    {
        if (_items.TryGetValue(communityMongoId, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
            return cached.Ids;

        var versionAtStart = Interlocked.Read(ref _version);
        var ids = await loader();

        if (Interlocked.Read(ref _version) == versionAtStart)
            _items[communityMongoId] = (ids, DateTime.UtcNow.Add(Ttl));

        return ids;
    }

    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
        _items.Clear();
    }
}
