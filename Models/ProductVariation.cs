using MongoDB.Bson.Serialization.Attributes;

namespace ApiMercadoComunidad.Models;

/// <summary>Variación opcional de un producto (color, talla y stock).</summary>
[BsonIgnoreExtraElements]
public class ProductVariation
{
    [BsonElement("color")]
    public string Color { get; set; } = string.Empty;

    [BsonElement("size")]
    public string Size { get; set; } = string.Empty;

    [BsonElement("stock")]
    public int Stock { get; set; }
}
