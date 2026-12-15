using ApiMercadoComunidad.Models.DTOs;

namespace ApiMercadoComunidad.Validators;

public static class StoreAddressValidator
{
    // Retorna un mensaje de error, o null si la dirección es válida (o no viene)
    public static string? Validate(StoreAddressRequest? address)
    {
        if (address == null) return null;

        if (address.Latitude.HasValue != address.Longitude.HasValue)
            return "Latitud y longitud deben enviarse juntas.";

        if (address.Latitude is < -90 or > 90 || address.Longitude is < -180 or > 180)
            return "Las coordenadas no son válidas.";

        if (address.Latitude.HasValue && (double.IsNaN(address.Latitude.Value) || double.IsNaN(address.Longitude!.Value)))
            return "Las coordenadas no son válidas.";

        if ((address.Street?.Length ?? 0) > 200 || (address.Commune?.Length ?? 0) > 100 ||
            (address.Region?.Length ?? 0) > 100 || (address.Country?.Length ?? 0) > 100)
            return "La dirección excede el largo permitido.";

        return null;
    }
}
