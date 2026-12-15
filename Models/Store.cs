using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;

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

    [BsonElement("address")]
    [BsonIgnoreIfNull]
    public StoreAddress? Address { get; set; }

    // GeoJSON Point [lng, lat]: permite índice 2dsphere y consultas por cercanía
    [BsonElement("location")]
    [BsonIgnoreIfNull]
    public GeoJsonPoint<GeoJson2DGeographicCoordinates>? Location { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

[BsonIgnoreExtraElements]
public class StoreAddress
{
    [BsonElement("street")]
    public string Street { get; set; } = string.Empty; // calle y número

    [BsonElement("commune")]
    public string Commune { get; set; } = string.Empty;

    [BsonElement("region")]
    public string Region { get; set; } = string.Empty;

    [BsonElement("country")]
    public string Country { get; set; } = "Chile";
}

// Ignora campos antiguos (p. ej. mobile_value) para no romper la lectura de tiendas ya guardadas
[BsonIgnoreExtraElements]
public class StoreTheme
{
    [BsonElement("type")]
    public string Type { get; set; } = string.Empty; // "color" | "preset" | "image"

    [BsonElement("value")]
    public string Value { get; set; } = string.Empty; // hex o preset key (banner simple)

    // Imágenes del banner con imagen. Se conservan aunque el tipo activo sea otro.
    [BsonElement("image_value")]
    public string ImageValue { get; set; } = string.Empty;

    [BsonElement("image_mobile_value")]
    public string ImageMobileValue { get; set; } = string.Empty;
}

public class StoreUser
{
    [BsonElement("userID")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string UserID { get; set; } = string.Empty;

    [BsonElement("role")]
    public string Role { get; set; } = string.Empty;
}
