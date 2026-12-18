using Microsoft.Extensions.Options;
using ShoeHub.Web.Configuration;

namespace ShoeHub.Web.Services;

/// <summary>All price rules in one place: shipping fee and final payable amount.</summary>
public class PricingCalculator
{
    private readonly ShopOptions _options;

    public PricingCalculator(IOptions<ShopOptions> options) => _options = options.Value;

    public decimal FreeShippingThreshold => _options.FreeShippingThreshold;

    public decimal CalculateShipping(decimal subTotal)
    {
        if (subTotal <= 0) return 0m;
        return subTotal >= _options.FreeShippingThreshold ? 0m : _options.ShippingFee;
    }

    public decimal CalculateTotal(decimal subTotal) => subTotal + CalculateShipping(subTotal);
}
