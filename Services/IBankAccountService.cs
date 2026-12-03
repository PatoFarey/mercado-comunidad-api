using ApiMercadoComunidad.Models.DTOs;

namespace ApiMercadoComunidad.Services;

public interface IBankAccountService
{
    Task<List<BankAccountResponse>> GetByStoreIdAsync(string storeId);
    Task<BankAccountResponse> CreateAsync(string storeId, BankAccountRequest request);
    Task<BankAccountResponse?> UpdateAsync(string storeId, string id, BankAccountRequest request);
    Task<bool> DeleteAsync(string storeId, string id);
}
