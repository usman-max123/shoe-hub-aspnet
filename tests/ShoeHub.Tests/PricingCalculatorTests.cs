namespace ShoeHub.Tests;

public class PricingCalculatorTests
{
    [Fact]
    public void Shipping_IsCharged_WhenSubtotalBelowThreshold()
    {
        var pricing = TestData.Pricing(fee: 5m, freeFrom: 150m);
        Assert.Equal(5m, pricing.CalculateShipping(100m));
    }

    [Theory]
    [InlineData(150)]
    [InlineData(151)]
    [InlineData(500)]
    public void Shipping_IsFree_WhenSubtotalReachesThreshold(int subTotal)
    {
        var pricing = TestData.Pricing(fee: 5m, freeFrom: 150m);
        Assert.Equal(0m, pricing.CalculateShipping(subTotal));
    }

    [Fact]
    public void Shipping_IsZero_ForEmptyCart()
    {
        Assert.Equal(0m, TestData.Pricing().CalculateShipping(0m));
    }

    [Fact]
    public void Total_IsSubtotalPlusShipping()
    {
        var pricing = TestData.Pricing(fee: 5m, freeFrom: 150m);
        Assert.Equal(105m, pricing.CalculateTotal(100m));
        Assert.Equal(200m, pricing.CalculateTotal(200m));
    }
}
