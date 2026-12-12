using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ApiMercadoComunidad.Models;

[BsonIgnoreExtraElements]
public class Store
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("dni")]
    public string Dni { get; set; } = string.Empty;

    [BsonElement("logo")]
    [BsonIgnoreIfDefault]
    public string Logo { get; set; } = string.Empty;

    [BsonElement("facebook")]
    [BsonIgnoreIfDefault]
    public string Facebook { get; set; } = string.Empty;

    [BsonElement("instagram")]
    [BsonIgnoreIfDefault]
    public string Instagram { get; set; } = string.Empty;

    [BsonElement("tiktok")]
    [BsonIgnoreIfDefault]
    public string Tiktok { get; set; } = string.Empty;

    [BsonElement("website")]
    [BsonIgnoreIfDefault]
    public string Website { get; set; } = string.Empty;

    [BsonElement("phone")]
    [BsonIgnoreIfDefault]
    public string Phone { get; set; } = string.Empty;

    [BsonElement("email")]
    [BsonIgnoreIfDefault]
    public string Email { get; set; } = string.Empty;

    [BsonElement("description")]
    [BsonIgnoreIfDefault]
    public string Description { get; set; } = string.Empty;

    [BsonElement("link_store")]
    public string LinkStore { get; set; } = string.Empty;

    [BsonElement("users")]
    public List<StoreUser> Users { get; set; } = new();

    [BsonElement("isGlobal")]
    public bool IsGlobal { get; set; } = false;

    [BsonElement("active")]
    public bool Active { get; set; } = true;

    [BsonElement("theme")]
    [BsonIgnoreIfNull]
    public StoreTheme? Theme { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public class StoreTheme
{
    [BsonElement("type")]
    public string Type { get; set; } = string.Empty; // "color" | "preset" | "image"

    [BsonElement("value")]
    public string Value { get; set; } = string.Empty; // hex, preset key o URL de imagen (desktop)

    // Solo type "image": URL de la imagen para móvil
    [BsonElement("mobile_value")]
    public string MobileValue { get; set; } = string.Empty;
}

public class StoreUser
{
    [BsonElement("userID")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserID { get; set; } = string.Empty;

    [BsonElement("role")]
    public string Role { get; set; } = string.Empty;
}
