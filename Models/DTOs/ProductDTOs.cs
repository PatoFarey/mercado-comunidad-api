namespace ApiMercadoComunidad.Models.DTOs;

public class CreateProductRequest
{
    public string IdStore { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LongDescription { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Price2 { get; set; }
    public decimal DiscountPercentage { get; set; }
    public List<string> Images { get; set; } = new();
    public string Category { get; set; } = string.Empty;
    public bool IsNew { get; set; } = true;
    public string ShippingInfoProduct { get; set; } = string.Empty;
    public string ReturnPolicy { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public List<ProductVariationDto>? Variations { get; set; }
    public bool HideStock { get; set; }
}

public class UpdateProductRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? LongDescription { get; set; }
    public decimal? Price { get; set; }
    public decimal? Price2 { get; set; }
    public decimal? DiscountPercentage { get; set; }
    public List<string>? Images { get; set; }
    public string? Category { get; set; }
    public bool? Active { get; set; }
    public bool? IsNew { get; set; }
    public string? ShippingInfoProduct { get; set; }
    public string? ReturnPolicy { get; set; }
    public string? PaymentMethod { get; set; }
    public string? VideoUrl { get; set; }
    public string? Sku { get; set; }
    public List<ProductVariationDto>? Variations { get; set; }
    public bool? HideStock { get; set; }
}

public class ProductResponse
{
    public string Id { get; set; } = string.Empty;
    public string IdStore { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LongDescription { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Price2 { get; set; }
    public decimal DiscountPercentage { get; set; }
    public List<string> Images { get; set; } = new();
    public string Category { get; set; } = string.Empty;
    public bool Active { get; set; }
    public bool IsNew { get; set; }
    public string ShippingInfoProduct { get; set; } = string.Empty;
    public string ReturnPolicy { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public List<ProductVariationDto> Variations { get; set; } = new();
    public bool HideStock { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ProductVariationDto
{
    public string Color { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public int Stock { get; set; }
}

// Nuevos DTOs para gestión de imágenes
public class AddImageRequest
{
    public string ImageUrl { get; set; } = string.Empty;
}

public class ReorderImagesRequest
{
    public List<string> Images { get; set; } = new();
}
