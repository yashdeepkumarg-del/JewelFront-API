using JewelFront.Application.DTOs;
using JewelFront.Domain.Enums;

namespace JewelFront.Application.Services;

public interface IJewelPricingCalculator
{
    PriceBreakdownDto CalculatePiecePrice(
        decimal grossWeightGrams,
        decimal stoneWeightGrams,
        decimal ratePerGram,
        MakingChargeType makingChargeType,
        decimal makingChargeValue,
        decimal stoneValuation,
        decimal discountAmount = 0m,
        decimal gstPercent = 3.00m);

    OldGoldCalculationDto CalculateOldGold(
        decimal grossWeightGrams,
        decimal purityPercent,
        decimal exchangeRatePerGram);
}

public sealed class JewelPricingCalculator : IJewelPricingCalculator
{
    public PriceBreakdownDto CalculatePiecePrice(
        decimal grossWeightGrams,
        decimal stoneWeightGrams,
        decimal ratePerGram,
        MakingChargeType makingChargeType,
        decimal makingChargeValue,
        decimal stoneValuation,
        decimal discountAmount = 0m,
        decimal gstPercent = 3.00m)
    {
        if (grossWeightGrams < 0) throw new ArgumentOutOfRangeException(nameof(grossWeightGrams));
        if (stoneWeightGrams < 0) throw new ArgumentOutOfRangeException(nameof(stoneWeightGrams));
        if (ratePerGram < 0) throw new ArgumentOutOfRangeException(nameof(ratePerGram));
        if (makingChargeValue < 0) throw new ArgumentOutOfRangeException(nameof(makingChargeValue));
        if (stoneValuation < 0) throw new ArgumentOutOfRangeException(nameof(stoneValuation));
        if (discountAmount < 0) throw new ArgumentOutOfRangeException(nameof(discountAmount));
        if (gstPercent < 0) throw new ArgumentOutOfRangeException(nameof(gstPercent));

        var netWeight = Math.Round(Math.Max(0m, grossWeightGrams - stoneWeightGrams), 3, MidpointRounding.AwayFromZero);
        var metalValue = Math.Round(netWeight * ratePerGram, 2, MidpointRounding.AwayFromZero);

        var makingCharge = makingChargeType switch
        {
            MakingChargeType.Percent => Math.Round(metalValue * (makingChargeValue / 100m), 2, MidpointRounding.AwayFromZero),
            MakingChargeType.PerGram => Math.Round(netWeight * makingChargeValue, 2, MidpointRounding.AwayFromZero),
            MakingChargeType.Flat => Math.Round(makingChargeValue, 2, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        var stone = Math.Round(stoneValuation, 2, MidpointRounding.AwayFromZero);
        var discount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero);
        var taxable = Math.Max(0m, Math.Round(metalValue + makingCharge + stone - discount, 2, MidpointRounding.AwayFromZero));
        var gstAmount = Math.Round(taxable * (gstPercent / 100m), 2, MidpointRounding.AwayFromZero);
        var total = Math.Round(taxable + gstAmount, 2, MidpointRounding.AwayFromZero);

        return new PriceBreakdownDto(
            GrossWeightGrams: Math.Round(grossWeightGrams, 3, MidpointRounding.AwayFromZero),
            StoneWeightGrams: Math.Round(stoneWeightGrams, 3, MidpointRounding.AwayFromZero),
            NetWeightGrams: netWeight,
            RatePerGram: Math.Round(ratePerGram, 2, MidpointRounding.AwayFromZero),
            MetalValue: metalValue,
            MakingCharge: makingCharge,
            StoneValuation: stone,
            DiscountAmount: discount,
            TaxableAmount: taxable,
            GstPercent: Math.Round(gstPercent, 2, MidpointRounding.AwayFromZero),
            GstAmount: gstAmount,
            LineTotal: total);
    }

    public OldGoldCalculationDto CalculateOldGold(
        decimal grossWeightGrams,
        decimal purityPercent,
        decimal exchangeRatePerGram)
    {
        if (grossWeightGrams < 0) throw new ArgumentOutOfRangeException(nameof(grossWeightGrams));
        if (purityPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(purityPercent));
        if (exchangeRatePerGram < 0) throw new ArgumentOutOfRangeException(nameof(exchangeRatePerGram));

        var fineWeight = Math.Round(grossWeightGrams * (purityPercent / 100m), 3, MidpointRounding.AwayFromZero);
        var evaluated = Math.Round(fineWeight * exchangeRatePerGram, 2, MidpointRounding.AwayFromZero);

        return new OldGoldCalculationDto(
            GrossWeightGrams: Math.Round(grossWeightGrams, 3, MidpointRounding.AwayFromZero),
            PurityPercent: Math.Round(purityPercent, 2, MidpointRounding.AwayFromZero),
            NetFineWeightGrams: fineWeight,
            ExchangeRatePerGram: Math.Round(exchangeRatePerGram, 2, MidpointRounding.AwayFromZero),
            EvaluatedAmount: evaluated);
    }
}
