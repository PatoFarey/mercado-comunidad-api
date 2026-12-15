namespace ApiMercadoComunidad.Models.DTOs;

public class CreateStoreRequest
{
    public string Name { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string LinkStore { get; set; } = string.Empty;
    public string? Logo { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Facebook { get; set; }
    public string? Instagram { get; set; }
    public string? Tiktok { get; set; }
    public string? Website { get; set; }
    public string? Description { get; set; }
    public string? UserId { get; set; } // Usuario creador
    public bool IsGlobal { get; set; } = false;
    public StoreAddressRequest? Address { get; set; }
}

public class UpdateStoreRequest
{
    public string? Name { get; set; }
    public string? Dni { get; set; }
    public string? LinkStore { get; set; }
    public string? Logo { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Facebook { get; set; }
    public string? Instagram { get; set; }
    public string? Tiktok { get; set; }
    public string? Website { get; set; }
    public string? Description { get; set; }
    public bool? IsGlobal { get; set; }
    public bool? Active { get; set; }
    public StoreThemeRequest? Theme { get; set; }
    public StoreAddressRequest? Address { get; set; } // null = sin cambios; con lat/lng vacíos = quitar ubicación
}

public class StoreAddressRequest
{
    public string? Street { get; set; }
    public string? Commune { get; set; }
    public string? Region { get; set; }
    public string? Country { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class StoreAddressResponse
{
    public string Street { get; set; } = string.Empty;
    public string Commune { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class StoreThemeRequest
{
    public string? Type { get; set; }  // "color" | "preset" | "image" | null (sin banner)
    public string? Value { get; set; }
    public string? ImageValue { get; set; }        // banner con imagen: computador
    public string? ImageMobileValue { get; set; }  // banner con imagen: móvil
}

public class StoreResponse
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string Logo { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Facebook { get; set; } = string.Empty;
    public string Instagram { get; set; } = string.Empty;
    public string Tiktok { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LinkStore { get; set; } = string.Empty;
    public List<StoreUser> Users { get; set; } = new();
    public bool IsGlobal { get; set; }
    public bool Active { get; set; }
    public StoreThemeResponse? Theme { get; set; }
    public StoreAddressResponse? Address { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class StoreThemeResponse
{
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string ImageValue { get; set; } = string.Empty;
    public string ImageMobileValue { get; set; } = string.Empty;
}
