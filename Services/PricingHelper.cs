namespace ApiMercadoComunidad.Services;

/// <summary>
/// Precios de un producto: Price = precio local, Price2 = precio internet (opcional),
/// DiscountPercentage = descuento (0-100) que se aplica a ambos montos.
/// </summary>
public static class PricingHelper
{
    public static decimal ApplyDiscount(decimal amount, decimal discountPercentage)
    {
        if (amount <= 0 || discountPercentage <= 0)
            return amount;

        var pct = Math.Min(discountPercentage, 100m);
        return Math.Round(amount * (1 - pct / 100m), 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>Precio que paga quien compra por internet: precio internet (o el local si no hay) con descuento.</summary>
    public static decimal FinalOnlinePrice(decimal price, decimal price2, decimal discountPercentage) =>
        ApplyDiscount(price2 > 0 ? price2 : price, discountPercentage);
}
