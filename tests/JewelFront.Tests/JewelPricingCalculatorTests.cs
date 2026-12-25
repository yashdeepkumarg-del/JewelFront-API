using JewelFront.Application.Services;
using JewelFront.Domain.Enums;
using Xunit;

namespace JewelFront.Tests;

public class JewelPricingCalculatorTests
{
    private readonly JewelPricingCalculator _sut = new();

    [Fact]
    public void CalculatePiecePrice_PercentMaking_ReturnsExactBreakdownWith3PctGst()
    {
        var result = _sut.CalculatePiecePrice(
            grossWeightGrams: 12.500m,
            stoneWeightGrams: 2.500m,
            ratePerGram: 7750m,
            makingChargeType: MakingChargeType.Percent,
            makingChargeValue: 10m,
            stoneValuation: 5000m,
            discountAmount: 250m,
            gstPercent: 3.00m);

        // Net = 10g, Metal = 77500, Making = 7750, Stone = 5000, Disc = 250 -> Taxable = 90000, GST 3% = 2700, Total = 92700
        Assert.Equal(10.000m, result.NetWeightGrams);
        Assert.Equal(77500.00m, result.MetalValue);
        Assert.Equal(7750.00m, result.MakingCharge);
        Assert.Equal(90000.00m, result.TaxableAmount);
        Assert.Equal(2700.00m, result.GstAmount);
        Assert.Equal(92700.00m, result.LineTotal);
    }

    [Fact]
    public void CalculatePiecePrice_PerGramMaking_Works()
    {
        var result = _sut.CalculatePiecePrice(
            grossWeightGrams: 20m,
            stoneWeightGrams: 0m,
            ratePerGram: 7000m,
            makingChargeType: MakingChargeType.PerGram,
            makingChargeValue: 500m,
            stoneValuation: 0m);

        Assert.Equal(140000m, result.MetalValue);
        Assert.Equal(10000m, result.MakingCharge);
        Assert.Equal(4500m, result.GstAmount);
        Assert.Equal(154500m, result.LineTotal);
    }

    [Fact]
    public void CalculatePiecePrice_FlatMaking_Works()
    {
        var result = _sut.CalculatePiecePrice(
            grossWeightGrams: 5.0m,
            stoneWeightGrams: 0.5m,
            ratePerGram: 6000m,
            makingChargeType: MakingChargeType.Flat,
            makingChargeValue: 4000m,
            stoneValuation: 10000m);

        Assert.Equal(4.5m, result.NetWeightGrams);
        Assert.Equal(27000m, result.MetalValue);
        Assert.Equal(4000m, result.MakingCharge);
        Assert.Equal(41000m, result.TaxableAmount);
        Assert.Equal(1230m, result.GstAmount);
        Assert.Equal(42230m, result.LineTotal);
    }

    [Fact]
    public void CalculateOldGold_ComputesFineWeightAndValue()
    {
        var result = _sut.CalculateOldGold(grossWeightGrams: 10.0m, purityPercent: 91.6m, exchangeRatePerGram: 7800m);

        Assert.Equal(9.160m, result.NetFineWeightGrams);
        Assert.Equal(71448.00m, result.EvaluatedAmount);
    }
}
