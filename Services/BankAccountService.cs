using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ApiMercadoComunidad.Configuration;
using ApiMercadoComunidad.Models;
using ApiMercadoComunidad.Models.DTOs;

namespace ApiMercadoComunidad.Services;

public class BankAccountService : IBankAccountService
{
    public const int MaxAccountsPerStore = 20;

    private readonly IMongoCollection<BankAccount> _collection;

    public BankAccountService(IOptions<MongoDbSettings> mongoDbSettings)
    {
        var mongoClient = new MongoClient(mongoDbSettings.Value.ConnectionString);
        var mongoDatabase = mongoClient.GetDatabase(mongoDbSettings.Value.DatabaseName);
        _collection = mongoDatabase.GetCollection<BankAccount>("store_bank_accounts");
    }

    public async Task<List<BankAccountResponse>> GetByStoreIdAsync(string storeId)
    {
        var accounts = await _collection
            .Find(a => a.StoreId == storeId)
            .SortBy(a => a.CreatedAt)
            .ToListAsync();

        return accounts.Select(Map).ToList();
    }

    public async Task<BankAccountResponse> CreateAsync(string storeId, BankAccountRequest request)
    {
        var count = await _collection.CountDocumentsAsync(a => a.StoreId == storeId);
        if (count >= MaxAccountsPerStore)
            throw new InvalidOperationException($"Una tienda puede tener hasta {MaxAccountsPerStore} cuentas");

        var now = DateTime.UtcNow;
        var account = new BankAccount
        {
            StoreId = storeId,
            CreatedAt = now,
            UpdatedAt = now
        };
        Apply(account, request);

        await _collection.InsertOneAsync(account);
        return Map(account);
    }

    public async Task<BankAccountResponse?> UpdateAsync(string storeId, string id, BankAccountRequest request)
    {
        var account = await _collection
            .Find(a => a.Id == id && a.StoreId == storeId)
            .FirstOrDefaultAsync();

        if (account == null) return null;

        Apply(account, request);
        account.UpdatedAt = DateTime.UtcNow;

        await _collection.ReplaceOneAsync(a => a.Id == id && a.StoreId == storeId, account);
        return Map(account);
    }

    public async Task<bool> DeleteAsync(string storeId, string id)
    {
        var result = await _collection.DeleteOneAsync(a => a.Id == id && a.StoreId == storeId);
        return result.DeletedCount > 0;
    }

    private static void Apply(BankAccount account, BankAccountRequest r)
    {
        account.HolderName = r.HolderName.Trim();
        account.Rut = r.Rut.Trim();
        account.Bank = r.Bank.Trim();
        account.AccountType = r.AccountType.Trim();
        account.AccountNumber = r.AccountNumber.Trim();
        account.Email = r.Email.Trim();
    }

    private static BankAccountResponse Map(BankAccount a) => new()
    {
        Id = a.Id ?? string.Empty,
        StoreId = a.StoreId,
        HolderName = a.HolderName,
        Rut = a.Rut,
        Bank = a.Bank,
        AccountType = a.AccountType,
        AccountNumber = a.AccountNumber,
        Email = a.Email
    };
}
