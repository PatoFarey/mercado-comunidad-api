using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using ApiMercadoComunidad.Configuration;
using ApiMercadoComunidad.Models;
using ApiMercadoComunidad.Models.DTOs;

namespace ApiMercadoComunidad.Services;

public class StoreService : IStoreService
{
    private readonly IMongoCollection<Store> _storesCollection;
    private readonly IMongoCollection<CommunityStore> _communityStoresCollection;
    private readonly IProductSynchronizeService _synchronizeService;
    private readonly ActiveStoresCache _activeStoresCache;

    public StoreService(IOptions<MongoDbSettings> mongoDbSettings, IProductSynchronizeService synchronizeService, ActiveStoresCache activeStoresCache)
    {
        _activeStoresCache = activeStoresCache;
        var mongoClient = new MongoClient(mongoDbSettings.Value.ConnectionString);
        var mongoDatabase = mongoClient.GetDatabase(mongoDbSettings.Value.DatabaseName);
        _storesCollection = mongoDatabase.GetCollection<Store>("stores");
        _communityStoresCollection = mongoDatabase.GetCollection<CommunityStore>("community_stores");
        _synchronizeService = synchronizeService;

        try
        {
            _storesCollection.Indexes.CreateOne(new CreateIndexModel<Store>(
                Builders<Store>.IndexKeys.Geo2DSphere(s => s.Location),
                new CreateIndexOptions { Name = "ix_location_2dsphere" }));
        }
        catch { /* no bloquea el arranque si no se puede crear el índice */ }
    }

    public async Task<List<StoreResponse>> GetAllAsync()
    {
        var stores = await _storesCollection.Find(_ => true).ToListAsync();
        return stores.Select(MapToStoreResponse).ToList();
    }

    public async Task<StoreResponse?> GetByIdAsync(string id)
    {
        var store = await _storesCollection
            .Find(s => s.Id == id)
            .FirstOrDefaultAsync();

        return store != null ? MapToStoreResponse(store) : null;
    }

    public async Task<StoreResponse?> GetByLinkStoreAsync(string linkStore)
    {
        var store = await _storesCollection
            .Find(s => s.LinkStore == linkStore.ToLower())
            .FirstOrDefaultAsync();

        return store != null ? MapToStoreResponse(store) : null;
    }

    public async Task<List<StoreResponse>> GetByUserIdAsync(string userId)
    {
        var filter = Builders<Store>.Filter.ElemMatch(
            s => s.Users,
            u => u.UserID == userId
        );

        var stores = await _storesCollection
            .Find(filter)
            .ToListAsync();

        return stores.Select(MapToStoreResponse).ToList();
    }

    public async Task<List<StoreResponse>> GetActiveStoresAsync()
    {
        var stores = await _storesCollection
            .Find(s => s.Active == true)
            .ToListAsync();

        return stores.Select(MapToStoreResponse).ToList();
    }

    public async Task<List<StoreResponse>> GetGlobalStoresAsync()
    {
        var stores = await _storesCollection
            .Find(s => s.IsGlobal == true && s.Active == true)
            .ToListAsync();

        return stores.Select(MapToStoreResponse).ToList();
    }

    public async Task<StoreResponse> CreateAsync(CreateStoreRequest request)
    {
        // Verificar si el link_store ya existe
        if (await LinkStoreExistsAsync(request.LinkStore))
            throw new InvalidOperationException("El link de tienda ya existe");

        var store = new Store
        {
            Name = request.Name,
            Dni = request.Dni,
            LinkStore = request.LinkStore.ToLower(),
            Logo = request.Logo ?? string.Empty,
            Phone = request.Phone ?? string.Empty,
            Email = request.Email ?? string.Empty,
            Facebook = request.Facebook ?? string.Empty,
            Instagram = request.Instagram ?? string.Empty,
            Tiktok = request.Tiktok ?? string.Empty,
            Website = request.Website ?? string.Empty,
            Description = request.Description ?? string.Empty,
            IsGlobal = request.IsGlobal,
            Active = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Users = new List<StoreUser>()
        };

        if (request.Address != null)
        {
            store.Address = BuildAddress(request.Address);
            store.Location = BuildLocation(request.Address);
        }

        // Agregar usuario creador si se proporciona
        if (!string.IsNullOrEmpty(request.UserId))
        {
            store.Users.Add(new StoreUser
            {
                UserID = request.UserId,
                Role = "1" // Role admin/owner
            });
        }

        await _storesCollection.InsertOneAsync(store);
        _activeStoresCache.Invalidate();
        return MapToStoreResponse(store);
    }

    public async Task<StoreResponse?> UpdateAsync(string id, UpdateStoreRequest request)
    {
        var updateDefinition = Builders<Store>.Update
            .Set(s => s.UpdatedAt, DateTime.UtcNow);

        if (!string.IsNullOrEmpty(request.Name))
            updateDefinition = updateDefinition.Set(s => s.Name, request.Name);

        if (!string.IsNullOrEmpty(request.Dni))
            updateDefinition = updateDefinition.Set(s => s.Dni, request.Dni);

        if (!string.IsNullOrEmpty(request.LinkStore))
            updateDefinition = updateDefinition.Set(s => s.LinkStore, request.LinkStore.ToLower());

        if (!string.IsNullOrEmpty(request.Logo))
            updateDefinition = updateDefinition.Set(s => s.Logo, request.Logo);

        if (request.Phone != null)
            updateDefinition = updateDefinition.Set(s => s.Phone, request.Phone);

        if (request.Email != null)
            updateDefinition = updateDefinition.Set(s => s.Email, request.Email);

        if (request.Facebook != null)
            updateDefinition = updateDefinition.Set(s => s.Facebook, request.Facebook);

        if (request.Instagram != null)
            updateDefinition = updateDefinition.Set(s => s.Instagram, request.Instagram);

        if (request.Tiktok != null)
            updateDefinition = updateDefinition.Set(s => s.Tiktok, request.Tiktok);

        if (request.Website != null)
            updateDefinition = updateDefinition.Set(s => s.Website, request.Website);

        if (request.Description != null)
            updateDefinition = updateDefinition.Set(s => s.Description, request.Description);

        if (request.IsGlobal.HasValue)
            updateDefinition = updateDefinition.Set(s => s.IsGlobal, request.IsGlobal.Value);

        if (request.Active.HasValue)
            updateDefinition = updateDefinition.Set(s => s.Active, request.Active.Value);

        if (request.Theme != null)
        {
            var hasImages = !string.IsNullOrEmpty(request.Theme.ImageValue) || !string.IsNullOrEmpty(request.Theme.ImageMobileValue);
            var theme = string.IsNullOrEmpty(request.Theme.Type) && !hasImages
                ? null
                : new StoreTheme
                {
                    Type = request.Theme.Type ?? string.Empty,
                    Value = request.Theme.Value ?? string.Empty,
                    ImageValue = request.Theme.ImageValue ?? string.Empty,
                    ImageMobileValue = request.Theme.ImageMobileValue ?? string.Empty
                };
            updateDefinition = updateDefinition.Set(s => s.Theme, theme);
        }

        if (request.Address != null)
        {
            var address = BuildAddress(request.Address);
            var location = BuildLocation(request.Address);
            updateDefinition = updateDefinition
                .Set(s => s.Address, address)
                .Set(s => s.Location, location);
        }

        var result = await _storesCollection.UpdateOneAsync(
            s => s.Id == id,
            updateDefinition
        );

        _activeStoresCache.Invalidate();

        if (result.ModifiedCount == 0)
            return null;

        // Actualizar o insertar en community_stores
        string idComunidadGlobal = "6821ef5213989f548f64d5b6";
        await UpsertCommunityStoreAsync(idComunidadGlobal, id, request.IsGlobal.GetValueOrDefault());


        // Sincronizar automáticamente después de actualizar
        await _synchronizeService.SynchronizeProductsByStoreAsync(id);

        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        // Soft delete: marcar como inactivo
        var update = Builders<Store>.Update
            .Set(s => s.Active, false)
            .Set(s => s.UpdatedAt, DateTime.UtcNow);

        var result = await _storesCollection.UpdateOneAsync(
            s => s.Id == id,
            update
        );
        _activeStoresCache.Invalidate();

        return result.ModifiedCount > 0;
    }

    public async Task<bool> AddUserToStoreAsync(string storeId, string userId, string role)
    {
        var store = await _storesCollection
            .Find(s => s.Id == storeId)
            .FirstOrDefaultAsync();

        if (store == null)
            return false;

        // Verificar si el usuario ya existe en la tienda
        if (store.Users.Any(u => u.UserID == userId))
            return false;

        var newUser = new StoreUser
        {
            UserID = userId,
            Role = role
        };

        var update = Builders<Store>.Update
            .Push(s => s.Users, newUser)
            .Set(s => s.UpdatedAt, DateTime.UtcNow);

        var result = await _storesCollection.UpdateOneAsync(
            s => s.Id == storeId,
            update
        );

        return result.ModifiedCount > 0;
    }

    public async Task<bool> RemoveUserFromStoreAsync(string storeId, string userId)
    {
        var update = Builders<Store>.Update
            .PullFilter(s => s.Users, u => u.UserID == userId)
            .Set(s => s.UpdatedAt, DateTime.UtcNow);

        var result = await _storesCollection.UpdateOneAsync(
            s => s.Id == storeId,
            update
        );

        return result.ModifiedCount > 0;
    }

    public async Task<bool> LinkStoreExistsAsync(string linkStore)
    {
        var count = await _storesCollection
            .CountDocumentsAsync(s => s.LinkStore == linkStore.ToLower());
        return count > 0;
    }

    private async Task UpsertCommunityStoreAsync(string communityId, string storeId, bool enabled)
    {
        var filter = Builders<CommunityStore>.Filter.And(
            Builders<CommunityStore>.Filter.Eq(cs => cs.CommunityId, communityId),
            Builders<CommunityStore>.Filter.Eq(cs => cs.StoreId, storeId)
        );

        var existing = await _communityStoresCollection
            .Find(filter)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            var update = Builders<CommunityStore>.Update
                .Set(cs => cs.OwnerEnabled, enabled)
                .Set(cs => cs.SellerEnabled, enabled)
                .Set(cs => cs.Status, enabled)
                .Set(cs => cs.UpdatedAt, DateTime.UtcNow);

            await _communityStoresCollection.UpdateOneAsync(
                cs => cs.Id == existing.Id,
                update
            );
        }
        else
        {
            await _communityStoresCollection.InsertOneAsync(new CommunityStore
            {
                CommunityId = communityId,
                StoreId = storeId,
                OwnerEnabled = enabled,
                SellerEnabled = enabled,
                Status = enabled,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        _activeStoresCache.Invalidate();
    }

    private static StoreAddress? BuildAddress(StoreAddressRequest a)
    {
        var address = new StoreAddress
        {
            Street = a.Street?.Trim() ?? string.Empty,
            Commune = a.Commune?.Trim() ?? string.Empty,
            Region = a.Region?.Trim() ?? string.Empty,
            Country = string.IsNullOrWhiteSpace(a.Country) ? "Chile" : a.Country.Trim()
        };
        var isEmpty = address.Street.Length == 0 && address.Commune.Length == 0 && address.Region.Length == 0;
        return isEmpty ? null : address;
    }

    private static GeoJsonPoint<GeoJson2DGeographicCoordinates>? BuildLocation(StoreAddressRequest a)
    {
        if (a.Latitude is null || a.Longitude is null) return null;
        return new GeoJsonPoint<GeoJson2DGeographicCoordinates>(
            new GeoJson2DGeographicCoordinates(a.Longitude.Value, a.Latitude.Value));
    }

    private StoreResponse MapToStoreResponse(Store store)
    {
        return new StoreResponse
        {
            Id = store.Id ?? string.Empty,
            Name = store.Name,
            Dni = store.Dni,
            Logo = store.Logo,
            Phone = store.Phone,
            Email = store.Email,
            Facebook = store.Facebook,
            Instagram = store.Instagram,
            Tiktok = store.Tiktok,
            Website = store.Website,
            Description = store.Description,
            LinkStore = store.LinkStore,
            Users = store.Users,
            IsGlobal = store.IsGlobal,
            Active = store.Active,
            Theme = store.Theme != null ? new StoreThemeResponse { Type = store.Theme.Type, Value = store.Theme.Value, ImageValue = store.Theme.ImageValue ?? string.Empty, ImageMobileValue = store.Theme.ImageMobileValue ?? string.Empty } : null,
            Address = store.Address == null && store.Location == null ? null : new StoreAddressResponse
            {
                Street = store.Address?.Street ?? string.Empty,
                Commune = store.Address?.Commune ?? string.Empty,
                Region = store.Address?.Region ?? string.Empty,
                Country = store.Address?.Country ?? "Chile",
                Latitude = store.Location?.Coordinates.Latitude,
                Longitude = store.Location?.Coordinates.Longitude
            },
            CreatedAt = store.CreatedAt,
            UpdatedAt = store.UpdatedAt
        };
    }
}