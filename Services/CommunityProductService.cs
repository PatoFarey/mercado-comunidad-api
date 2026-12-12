using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ApiMercadoComunidad.Configuration;
using ApiMercadoComunidad.Models;

namespace ApiMercadoComunidad.Services;

public class CommunityProductService : ICommunityProductService
{
    private readonly IMongoCollection<CommunityProduct> _communityProductsCollection;
    private readonly IMongoCollection<CommunityStore> _communityStoresCollection;
    private readonly IMongoCollection<Store> _storesCollection;
    private readonly ICommunityService _communityService;
    private readonly ActiveStoresCache _activeStoresCache;

    public CommunityProductService(
        IOptions<MongoDbSettings> mongoDbSettings,
        ICommunityService communityService,
        ActiveStoresCache activeStoresCache)
    {
        _activeStoresCache = activeStoresCache;
        var mongoClient = new MongoClient(mongoDbSettings.Value.ConnectionString);
        var mongoDatabase = mongoClient.GetDatabase(mongoDbSettings.Value.DatabaseName);
        _communityProductsCollection = mongoDatabase.GetCollection<CommunityProduct>("community_products");
        _communityStoresCollection = mongoDatabase.GetCollection<CommunityStore>("community_stores");
        _storesCollection = mongoDatabase.GetCollection<Store>("stores");
        _communityService = communityService;
    }

    private Task<List<string>> GetActiveStoreIdsAsync(string communityMongoId) =>
        _activeStoresCache.GetOrLoadAsync(communityMongoId, () => LoadActiveStoreIdsAsync(communityMongoId));

    private async Task<List<string>> LoadActiveStoreIdsAsync(string communityMongoId)
    {
        var communityStoresFilter = Builders<CommunityStore>.Filter.And(
            Builders<CommunityStore>.Filter.Eq(cs => cs.CommunityId, communityMongoId),
            Builders<CommunityStore>.Filter.Eq(cs => cs.Status, true)
        );
        var communityStores = await _communityStoresCollection.Find(communityStoresFilter).ToListAsync();
        var linkedStoreIds = communityStores.Select(cs => cs.StoreId).ToList();

        if (!linkedStoreIds.Any()) return new List<string>();

        var activeStoreIds = await _storesCollection
            .Find(Builders<Store>.Filter.And(
                Builders<Store>.Filter.In(s => s.Id, linkedStoreIds),
                Builders<Store>.Filter.Eq(s => s.Active, true)
            ))
            .Project(s => s.Id!)
            .ToListAsync();

        return activeStoreIds;
    }

    public async Task<List<CommunityProduct>> GetByCommunityIdAsync(string communityId)
    {
        var community = await _communityService.GetByCommunityIdAsync(communityId);
        if (community == null || string.IsNullOrEmpty(community.Id)) return new List<CommunityProduct>();

        var storeIds = await GetActiveStoreIdsAsync(community.Id);
        if (!storeIds.Any()) return new List<CommunityProduct>();

        var filter = Builders<CommunityProduct>.Filter.And(
            Builders<CommunityProduct>.Filter.In(cp => cp.StoreId, storeIds),
            Builders<CommunityProduct>.Filter.Eq(cp => cp.Active, true)
        );

        return await _communityProductsCollection
            .Find(filter)
            .SortByDescending(cp => cp.CreatedAt)
            .ToListAsync();
    }

    private static readonly Collation CategoryCollation = new("es", strength: CollationStrength.Primary);

    // ---------------------------------------------------------------------
    // Índices de community_products (se crean una vez, en segundo plano; CreateOne es idempotente)
    // ---------------------------------------------------------------------
    private int _indexesRequested;

    private void EnsureIndexesInBackground()
    {
        if (Interlocked.Exchange(ref _indexesRequested, 1) == 1) return;

        _ = Task.Run(async () =>
        {
            try
            {
                var keys = Builders<CommunityProduct>.IndexKeys;

                // Listado por tiendas activas, ordenado por fecha
                await _communityProductsCollection.Indexes.CreateOneAsync(new CreateIndexModel<CommunityProduct>(
                    keys.Ascending(cp => cp.StoreId).Ascending(cp => cp.Active).Descending(cp => cp.CreatedAt),
                    new CreateIndexOptions { Name = "ix_store_active_created" }));

                // Mismo listado filtrando por categoría (con la collation que usan las consultas)
                await _communityProductsCollection.Indexes.CreateOneAsync(new CreateIndexModel<CommunityProduct>(
                    keys.Ascending(cp => cp.StoreId).Ascending(cp => cp.Active).Ascending(cp => cp.Categoria).Descending(cp => cp.CreatedAt),
                    new CreateIndexOptions { Name = "ix_store_active_categoria_created", Collation = CategoryCollation }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CommunityProductService] No se pudieron crear índices: {ex.Message}");
                Interlocked.Exchange(ref _indexesRequested, 0); // reintentar en una próxima request
            }
        });
    }

    public async Task<List<string>> GetCategoriasAsync(string communityId, string? storeId = null)
    {
        var community = await _communityService.GetByCommunityIdAsync(communityId);
        if (community == null || string.IsNullOrEmpty(community.Id)) return new List<string>();

        var storeIds = await GetActiveStoreIdsAsync(community.Id);
        if (!storeIds.Any()) return new List<string>();

        var filter = Builders<CommunityProduct>.Filter.And(
            Builders<CommunityProduct>.Filter.In(cp => cp.StoreId, storeIds),
            Builders<CommunityProduct>.Filter.Eq(cp => cp.Active, true)
        );

        if (!string.IsNullOrEmpty(storeId))
            filter = Builders<CommunityProduct>.Filter.And(filter, Builders<CommunityProduct>.Filter.Eq(cp => cp.StoreId, storeId));

        var categorias = await _communityProductsCollection
            .Distinct(cp => cp.Categoria, filter)
            .ToListAsync();

        return categorias.Where(c => !string.IsNullOrWhiteSpace(c)).OrderBy(c => c).ToList();
    }

    public async Task<PaginatedResult<CommunityProduct>> GetByCommunityIdPaginatedAsync(
        string communityId, int pageNumber, int pageSize, string? storeId = null, CommunityProductQuery? query = null)
    {
        query ??= new CommunityProductQuery();

        var empty = new PaginatedResult<CommunityProduct>
        {
            Data = new List<CommunityProduct>(),
            TotalCount = 0,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        EnsureIndexesInBackground();

        var community = await _communityService.GetByCommunityIdAsync(communityId);
        if (community == null || string.IsNullOrEmpty(community.Id)) return empty;

        var storeIds = await GetActiveStoreIdsAsync(community.Id);
        if (!storeIds.Any()) return empty;

        var fb = Builders<CommunityProduct>.Filter;
        var filter = fb.And(
            fb.In(cp => cp.StoreId, storeIds),
            fb.Eq(cp => cp.Active, true)
        );

        if (!string.IsNullOrEmpty(storeId))
            filter = fb.And(filter, fb.Eq(cp => cp.StoreId, storeId));

        if (!string.IsNullOrWhiteSpace(query.Categoria))
            filter = fb.And(filter, fb.Eq(cp => cp.Categoria, query.Categoria));

        if (query.IsNew.HasValue)
            filter = fb.And(filter, fb.Eq(cp => cp.IsNew, query.IsNew.Value));

        // Collation primaria (ignora mayúsculas y tildes) SOLO cuando se filtra por categoría:
        // con collation distinta a la del índice, Mongo no puede usar los índices por defecto.
        var collation = string.IsNullOrWhiteSpace(query.Categoria) ? null : CategoryCollation;

        // ---- Búsqueda de texto ----
        var hasQuery = !string.IsNullOrWhiteSpace(query.Q);
        List<string>? relevanceIds = null;
        if (hasQuery)
        {
            // En el buscador de una tienda (storeId) no se busca por nombre de tienda
            var includeStore = string.IsNullOrEmpty(storeId);
            relevanceIds = await SearchIdsAsync(query.Q!, storeIds, storeId, includeStore);

            if (relevanceIds is { Count: > 0 })
            {
                filter = fb.And(filter, fb.In(cp => cp.Id, relevanceIds));
            }
            else
            {
                // Atlas Search no disponible, índice aún en construcción o sin resultados: respaldo con regex
                relevanceIds = null;
                filter = fb.And(filter, BuildRegexFilter(query.Q!, includeStore));
            }
        }

        var sort = (query.Sort ?? string.Empty).Trim().ToLowerInvariant();
        var hasSort = sort is "price_asc" or "price_desc" or "alpha" or "newest";
        var hasSeed = !string.IsNullOrWhiteSpace(query.Seed);
        var skip = (pageNumber - 1) * pageSize;

        // ---- Camino simple: sin orden especial ni relevancia ni seed => orden/paginación en Mongo ----
        if (!hasSort && !hasSeed && relevanceIds == null)
        {
            var total = await _communityProductsCollection.CountDocumentsAsync(filter, new CountOptions { Collation = collation });
            var page = await _communityProductsCollection
                .Find(filter, new FindOptions { Collation = collation })
                .SortByDescending(cp => cp.CreatedAt)
                .Skip(skip)
                .Limit(pageSize)
                .ToListAsync();

            return new PaginatedResult<CommunityProduct>
            {
                Data = page,
                TotalCount = (int)total,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        // ---- Camino con orden en memoria: se cargan solo los campos necesarios para ordenar ----
        var candidates = await _communityProductsCollection
            .Find(filter, new FindOptions { Collation = collation })
            .Project(cp => new SortCandidate
            {
                Id = cp.Id,
                Title = cp.Title,
                Price = cp.Price,
                Price2 = cp.Price2,
                Discount = cp.DiscountPercentage,
                CreatedAt = cp.CreatedAt
            })
            .ToListAsync();

        IEnumerable<SortCandidate> ordered = sort switch
        {
            "price_asc" => candidates.OrderBy(c => c.FinalPrice).ThenBy(c => c.Id, StringComparer.Ordinal),
            "price_desc" => candidates.OrderByDescending(c => c.FinalPrice).ThenBy(c => c.Id, StringComparer.Ordinal),
            "alpha" => candidates.OrderBy(c => c.Title, TitleComparer).ThenBy(c => c.Id, StringComparer.Ordinal),
            "newest" => candidates.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id, StringComparer.Ordinal),
            _ when relevanceIds != null => OrderByRelevance(candidates, relevanceIds),
            _ => candidates
                .OrderBy(c => SeededHash(query.Seed!, c.Id))
                .ThenBy(c => c.Id, StringComparer.Ordinal)
        };

        var pageIds = ordered.Skip(skip).Take(pageSize).Select(c => c.Id).ToList();
        var docs = await _communityProductsCollection
            .Find(fb.In(cp => cp.Id, pageIds))
            .ToListAsync();
        var byId = docs.ToDictionary(d => d.Id);

        return new PaginatedResult<CommunityProduct>
        {
            Data = pageIds.Where(byId.ContainsKey).Select(id => byId[id]).ToList(),
            TotalCount = candidates.Count,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    private sealed class SortCandidate
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal Price2 { get; set; }
        public decimal Discount { get; set; }
        public DateTime CreatedAt { get; set; }

        // Mismo criterio que getFinalOnlinePrice del frontend
        public decimal FinalPrice
        {
            get
            {
                var discount = Math.Clamp(Discount, 0, 100);
                var amount = Price2 > 0 ? Price2 : Price;
                return discount > 0
                    ? Math.Round(amount * (1 - discount / 100), MidpointRounding.AwayFromZero)
                    : amount;
            }
        }
    }

    private static readonly StringComparer TitleComparer = StringComparer.Create(
        System.Globalization.CultureInfo.GetCultureInfo("es"), ignoreCase: true);

    private static IEnumerable<SortCandidate> OrderByRelevance(List<SortCandidate> candidates, List<string> relevanceIds)
    {
        var rank = new Dictionary<string, int>(relevanceIds.Count);
        for (var i = 0; i < relevanceIds.Count; i++) rank.TryAdd(relevanceIds[i], i);
        return candidates.OrderBy(c => rank.TryGetValue(c.Id, out var r) ? r : int.MaxValue);
    }

    // ---------------------------------------------------------------------
    // Búsqueda (Atlas Search con respaldo a regex)
    // ---------------------------------------------------------------------

    private const string SearchIndexName = "community_products_search";
    private readonly SemaphoreSlim _searchInitLock = new(1, 1);
    private bool _searchInitDone;
    private bool _searchEnabled;

    /// <summary>Crea el índice de Atlas Search si no existe. Si el cluster no lo soporta, desactiva la búsqueda avanzada.</summary>
    private async Task<bool> EnsureSearchIndexAsync()
    {
        if (_searchInitDone) return _searchEnabled;

        await _searchInitLock.WaitAsync();
        try
        {
            if (_searchInitDone) return _searchEnabled;

            try
            {
                using var cursor = await _communityProductsCollection.SearchIndexes.ListAsync(SearchIndexName);
                var existing = await cursor.ToListAsync();
                if (existing.Count == 0)
                {
                    var definition = new BsonDocument
                    {
                        { "analyzers", new BsonArray
                            {
                                new BsonDocument
                                {
                                    { "name", "folded" },
                                    { "tokenizer", new BsonDocument("type", "standard") },
                                    { "tokenFilters", new BsonArray
                                        {
                                            new BsonDocument("type", "lowercase"),
                                            new BsonDocument("type", "icuFolding")
                                        }
                                    }
                                }
                            }
                        },
                        { "mappings", new BsonDocument
                            {
                                { "dynamic", false },
                                { "fields", new BsonDocument
                                    {
                                        { "title", new BsonArray { TextMapping(), AutocompleteMapping() } },
                                        { "storeName", new BsonArray { TextMapping(), AutocompleteMapping() } },
                                        { "description", TextMapping() },
                                        { "sku", TextMapping() },
                                        { "storeId", new BsonDocument("type", "objectId") },
                                        { "active", new BsonDocument("type", "boolean") }
                                    }
                                }
                            }
                        }
                    };

                    await _communityProductsCollection.SearchIndexes.CreateOneAsync(definition, SearchIndexName);
                }

                _searchEnabled = true;
            }
            catch (Exception ex)
            {
                // Cluster sin Atlas Search (o sin permisos): se usa el respaldo con regex
                Console.WriteLine($"[CommunityProductService] Atlas Search no disponible, se usará regex: {ex.Message}");
                _searchEnabled = false;
            }

            _searchInitDone = true;
            return _searchEnabled;
        }
        finally
        {
            _searchInitLock.Release();
        }
    }

    private static BsonDocument TextMapping() => new()
    {
        { "type", "string" },
        { "analyzer", "folded" },
        { "searchAnalyzer", "folded" }
    };

    private static BsonDocument AutocompleteMapping() => new()
    {
        { "type", "autocomplete" },
        { "analyzer", "lucene.standard" },
        { "tokenization", "edgeGram" },
        { "minGrams", 2 },
        { "maxGrams", 15 },
        { "foldDiacritics", true }
    };

    /// <summary>Ids ordenados por relevancia, o null si Atlas Search no está disponible.</summary>
    private async Task<List<string>?> SearchIdsAsync(string q, List<string> storeIds, string? storeId, bool includeStore)
    {
        if (!await EnsureSearchIndexAsync()) return null;

        try
        {
            var scopedStoreIds = !string.IsNullOrEmpty(storeId) ? new List<string> { storeId } : storeIds;

            var should = new BsonArray
            {
                new BsonDocument("autocomplete", new BsonDocument
                {
                    { "query", q }, { "path", "title" }, { "tokenOrder", "any" },
                    { "fuzzy", new BsonDocument { { "maxEdits", 1 }, { "prefixLength", 2 } } },
                    { "score", new BsonDocument("boost", new BsonDocument("value", 3)) }
                }),
                new BsonDocument("text", new BsonDocument
                {
                    { "query", q }, { "path", new BsonArray { "title", "description", "sku" } },
                    { "fuzzy", new BsonDocument { { "maxEdits", 1 }, { "prefixLength", 2 } } }
                })
            };

            if (includeStore)
            {
                should.Add(new BsonDocument("autocomplete", new BsonDocument
                {
                    { "query", q }, { "path", "storeName" }, { "tokenOrder", "any" },
                    { "fuzzy", new BsonDocument { { "maxEdits", 1 }, { "prefixLength", 2 } } },
                    { "score", new BsonDocument("boost", new BsonDocument("value", 2)) }
                }));
            }

            var pipeline = new[]
            {
                new BsonDocument("$search", new BsonDocument
                {
                    { "index", SearchIndexName },
                    { "compound", new BsonDocument
                        {
                            { "must", new BsonArray
                                {
                                    new BsonDocument("compound", new BsonDocument
                                    {
                                        { "should", should },
                                        { "minimumShouldMatch", 1 }
                                    })
                                }
                            },
                            { "filter", new BsonArray
                                {
                                    new BsonDocument("in", new BsonDocument
                                    {
                                        { "path", "storeId" },
                                        { "value", new BsonArray(scopedStoreIds.Select(id => new BsonObjectId(ObjectId.Parse(id)))) }
                                    }),
                                    new BsonDocument("equals", new BsonDocument { { "path", "active" }, { "value", true } })
                                }
                            }
                        }
                    }
                }),
                new BsonDocument("$limit", 1000),
                new BsonDocument("$project", new BsonDocument("_id", 1))
            };

            var docs = await _communityProductsCollection
                .Aggregate<BsonDocument>(pipeline)
                .ToListAsync();

            return docs.Select(d => d["_id"].AsObjectId.ToString()).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CommunityProductService] Error en Atlas Search, se usará regex: {ex.Message}");
            return null;
        }
    }

    private static FilterDefinition<CommunityProduct> BuildRegexFilter(string q, bool includeStore)
    {
        var fb = Builders<CommunityProduct>.Filter;
        var pattern = System.Text.RegularExpressions.Regex.Escape(q.Trim());
        BsonRegularExpression Rx() => new(pattern, "i");

        var clauses = new List<FilterDefinition<CommunityProduct>>
        {
            fb.Regex(cp => cp.Title, Rx()),
            fb.Regex(cp => cp.Description, Rx()),
            fb.Regex(cp => cp.Sku, Rx())
        };
        if (includeStore) clauses.Add(fb.Regex(cp => cp.StoreName, Rx()));

        return fb.Or(clauses);
    }

    // FNV-1a 32 bits sobre "seed:id": determinista entre procesos/reinicios (string.GetHashCode no lo es).
    private static uint SeededHash(string seed, string id)
    {
        uint hash = 2166136261;
        foreach (var c in seed + ":" + id)
        {
            hash ^= c;
            hash *= 16777619;
        }
        return hash;
    }

    public async Task<List<CommunityProduct>> GetByCategoriaAsync(string communityId, string categoria)
    {
        var community = await _communityService.GetByCommunityIdAsync(communityId);
        if (community == null || string.IsNullOrEmpty(community.Id)) return new List<CommunityProduct>();

        var storeIds = await GetActiveStoreIdsAsync(community.Id);
        if (!storeIds.Any()) return new List<CommunityProduct>();

        var filter = Builders<CommunityProduct>.Filter.And(
            Builders<CommunityProduct>.Filter.In(cp => cp.StoreId, storeIds),
            Builders<CommunityProduct>.Filter.Eq(cp => cp.Categoria, categoria),
            Builders<CommunityProduct>.Filter.Eq(cp => cp.Active, true)
        );

        return await _communityProductsCollection
            .Find(filter)
            .SortByDescending(cp => cp.CreatedAt)
            .ToListAsync();
    }

    public async Task<CommunityProduct?> GetByIdAsync(string id)
    {
        return await _communityProductsCollection
            .Find(cp => cp.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<CommunityProduct> CreateAsync(CommunityProduct communityProduct)
    {
        communityProduct.CreatedAt = DateTime.UtcNow;
        await _communityProductsCollection.InsertOneAsync(communityProduct);
        return communityProduct;
    }

    public async Task UpdateAsync(string id, CommunityProduct communityProduct)
    {
        await _communityProductsCollection.ReplaceOneAsync(cp => cp.Id == id, communityProduct);
    }

    public async Task DeleteAsync(string id)
    {
        await _communityProductsCollection.DeleteOneAsync(cp => cp.Id == id);
    }
}