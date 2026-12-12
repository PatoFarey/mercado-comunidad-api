using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ApiMercadoComunidad.Models;

[BsonIgnoreExtraElements]
public class Products
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("_id_store")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string IdStore { get; set; } = string.Empty;

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("longDescription")]
    public string LongDescription { get; set; } = string.Empty;

    // Precio local (en tienda)
    [BsonElement("price")]
    public decimal Price { get; set; }

    // Precio internet (opcional; 0 = sin precio internet distinto)
    [BsonElement("price2")]
    public decimal Price2 { get; set; }

    // Descuento en % (0-100) que aplica a ambos precios
    [BsonElement("discount_percentage")]
    public decimal DiscountPercentage { get; set; }

    [BsonElement("images")]
    public List<string> Images { get; set; } = new();

    [BsonElement("category")]
    public string Category { get; set; } = string.Empty;

    [BsonElement("active")]
    public bool Active { get; set; } = true;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [BsonElement("synchronized")]
    public bool Synchronized { get; set; } = true;

    [BsonElement("isNew")]
    public bool IsNew { get; set; } = true;

    [BsonElement("shippingInfoProduct")]
    public string ShippingInfoProduct { get; set; } = string.Empty;

    [BsonElement("returnGuarantee")]
    public string ReturnPolicy { get; set; } = string.Empty;

    [BsonElement("paymentMethod")]
    public string PaymentMethod { get; set; } = string.Empty;

    // URL de video de YouTube (solo plan Plus)
    [BsonElement("videoUrl")]
    public string VideoUrl { get; set; } = string.Empty;

    // Código SKU del producto (opcional)
    [BsonElement("sku")]
    public string Sku { get; set; } = string.Empty;

    // Variaciones opcionales (color, talla, stock)
    [BsonElement("variations")]
    public List<ProductVariation> Variations { get; set; } = new();

    // Si es true, la ficha no muestra la cantidad de stock de las variaciones
    [BsonElement("hide_stock")]
    public bool HideStock { get; set; }

}
