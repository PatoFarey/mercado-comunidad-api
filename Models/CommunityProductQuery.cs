namespace ApiMercadoComunidad.Models;

/// <summary>
/// Criterios opcionales para listar productos de una comunidad.
/// </summary>
public class CommunityProductQuery
{
    /// <summary>Texto de búsqueda (Atlas Search; si no está disponible, regex).</summary>
    public string? Q { get; set; }

    /// <summary>Nombre de categoría (sin distinguir mayúsculas ni tildes).</summary>
    public string? Categoria { get; set; }

    /// <summary>true = solo nuevos, false = solo usados, null = todos.</summary>
    public bool? IsNew { get; set; }

    /// <summary>price_asc | price_desc | alpha | newest. Vacío = relevancia (búsqueda) o seed.</summary>
    public string? Sort { get; set; }

    /// <summary>Seed para un orden pseudoaleatorio estable (ej. por sesión).</summary>
    public string? Seed { get; set; }
}
