using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ApiMercadoComunidad.Models;

[BsonIgnoreExtraElements]
public class BankAccount
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("storeId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string StoreId { get; set; } = string.Empty;

    [BsonElement("holderName")]
    public string HolderName { get; set; } = string.Empty;

    [BsonElement("rut")]
    public string Rut { get; set; } = string.Empty;

    [BsonElement("bank")]
    public string Bank { get; set; } = string.Empty;

    [BsonElement("accountType")]
    public string AccountType { get; set; } = string.Empty;

    [BsonElement("accountNumber")]
    public string AccountNumber { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}
