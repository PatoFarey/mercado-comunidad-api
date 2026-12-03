namespace ApiMercadoComunidad.Models.DTOs;

public class BankAccountRequest
{
    public string HolderName { get; set; } = string.Empty;
    public string Rut { get; set; } = string.Empty;
    public string Bank { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class BankAccountResponse
{
    public string Id { get; set; } = string.Empty;
    public string StoreId { get; set; } = string.Empty;
    public string HolderName { get; set; } = string.Empty;
    public string Rut { get; set; } = string.Empty;
    public string Bank { get; set; } = string.Empty;
    public string AccountType { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
