namespace ShoeHub.Web.Configuration;

/// <summary>Business settings bound from the "Shop" section of appsettings.json.</summary>
public class ShopOptions
{
    public decimal ShippingFee { get; set; } = 5m;
    public decimal FreeShippingThreshold { get; set; } = 150m;
}
