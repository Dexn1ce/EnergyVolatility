using EnergyVolatility.Pricing.MarketData;
using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using Xunit;

namespace EnergyVolatility.UnitTests.MarketData;

public class MarketOptionPriceValidatorTests
{
    private readonly MarketOptionPriceValidator
        _validator = new();

    private static OptionPricingInput Input()
    {
        return new OptionPricingInput
        {
            OptionQuoteId = 1,
            OptionType = "Call",
            SpotPrice = 100,
            StrikePrice = 90,
            RiskFreeRate = 0,
            DividendYield = 0,
            TimeToMaturity = 1,
            BidPrice = 14,
            AskPrice = 16,
            MarketOptionPrice = 15
        };
    }

    [Fact]
    public void ValidCall_IsAccepted()
    {
        var result = _validator.Validate(Input());

        Assert.Equal(
            MarketPriceValidationStatus.Valid,
            result.Status);

        Assert.True(result.IsValidForImpliedVolatility);

        Assert.Equal(10, result.LowerBound, 10);
        Assert.Equal(100, result.UpperBound, 10);
    }

    [Fact]
    public void ValidPut_IsAccepted()
    {
        var input = Input() with
        {
            OptionType = "Put",
            StrikePrice = 110
        };

        var result = _validator.Validate(input);

        Assert.Equal(
            MarketPriceValidationStatus.Valid,
            result.Status);

        Assert.Equal(10, result.LowerBound, 10);
        Assert.Equal(110, result.UpperBound, 10);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(9.99)]
    public void PriceBelowLowerBound_IsRejected(
        double price)
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = price
            });

        Assert.Equal(
            MarketPriceValidationStatus.BelowLowerBound,
            result.Status);

        Assert.False(result.IsValidForImpliedVolatility);
    }

    [Theory]
    [InlineData(100.01)]
    [InlineData(101)]
    [InlineData(150)]
    public void PriceAboveUpperBound_IsRejected(
        double price)
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = price
            });

        Assert.Equal(
            MarketPriceValidationStatus.AboveUpperBound,
            result.Status);
    }

    [Fact]
    public void PriceAtLowerBound_IsClassified()
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = 10
            });

        Assert.Equal(
            MarketPriceValidationStatus.AtLowerBound,
            result.Status);

        Assert.False(result.IsValidForImpliedVolatility);
    }

    [Fact]
    public void PriceAtUpperBound_IsClassified()
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = 100
            });

        Assert.Equal(
            MarketPriceValidationStatus.AtUpperBound,
            result.Status);

        Assert.False(result.IsValidForImpliedVolatility);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidMarketPrice_IsRejected(
        double price)
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = price
            });

        Assert.Equal(
            MarketPriceValidationStatus.InvalidMarketPrice,
            result.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void InvalidMaturity_IsRejected(
        double maturity)
    {
        var result = _validator.Validate(
            Input() with
            {
                TimeToMaturity = maturity
            });

        Assert.Equal(
            MarketPriceValidationStatus.InvalidMaturity,
            result.Status);
    }

    [Fact]
    public void FullyFeasibleBidAsk_IsRecognized()
    {
        var result = _validator.Validate(Input());

        Assert.Equal(
            BidAskFeasibilityStatus.FullyFeasible,
            result.BidAskStatus);

        Assert.Equal(14.0, result.FeasibleBid!.Value);
        Assert.Equal(16.0, result.FeasibleAsk!.Value);
    }

    [Fact]
    public void LowerBoundOverlap_IsRecognized()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 8,
                AskPrice = 14,
                MarketOptionPrice = 11
            });

        Assert.Equal(
            BidAskFeasibilityStatus.PartiallyFeasible,
            result.BidAskStatus);

        Assert.Equal(10.0, result.FeasibleBid!.Value);
        Assert.Equal(14.0, result.FeasibleAsk!.Value);
    }

    [Fact]
    public void UpperBoundOverlap_IsRecognized()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 95,
                AskPrice = 105,
                MarketOptionPrice = 100
            });

        Assert.Equal(
            BidAskFeasibilityStatus.PartiallyFeasible,
            result.BidAskStatus);

        Assert.Equal(95.0, result.FeasibleBid!.Value);
        Assert.Equal(100.0, result.FeasibleAsk!.Value);
    }

    [Fact]
    public void EntireIntervalBelowBounds_IsRejected()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 5,
                AskPrice = 9,
                MarketOptionPrice = 7
            });

        Assert.Equal(
            BidAskFeasibilityStatus.NoFeasiblePrice,
            result.BidAskStatus);

        Assert.Null(result.FeasibleBid);
        Assert.Null(result.FeasibleAsk);
    }

    [Fact]
    public void EntireIntervalAboveBounds_IsRejected()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 101,
                AskPrice = 105,
                MarketOptionPrice = 103
            });

        Assert.Equal(
            BidAskFeasibilityStatus.NoFeasiblePrice,
            result.BidAskStatus);
    }

    [Fact]
    public void IntervalOnlyTouchesLowerBound_IsRejected()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 8,
                AskPrice = 10,
                MarketOptionPrice = 9
            });

        Assert.Equal(
            BidAskFeasibilityStatus.NoFeasiblePrice,
            result.BidAskStatus);
    }

    [Fact]
    public void IntervalOnlyTouchesUpperBound_IsRejected()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 100,
                AskPrice = 105,
                MarketOptionPrice = 102.5
            });

        Assert.Equal(
            BidAskFeasibilityStatus.NoFeasiblePrice,
            result.BidAskStatus);
    }

    [Fact]
    public void ZeroWidthFeasibleQuote_IsAccepted()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 15,
                AskPrice = 15,
                MarketOptionPrice = 15
            });

        Assert.Equal(
            BidAskFeasibilityStatus.FullyFeasible,
            result.BidAskStatus);
    }

    [Fact]
    public void CrossedQuote_IsRecognized()
    {
        var result = _validator.Validate(
            Input() with
            {
                BidPrice = 16,
                AskPrice = 14
            });

        Assert.Equal(
            BidAskFeasibilityStatus.InvalidQuote,
            result.BidAskStatus);
    }

    [Fact]
    public void NumericalTolerance_ProtectsLowerBound()
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = 10 - 1e-12
            });

        Assert.Equal(
            MarketPriceValidationStatus.AtLowerBound,
            result.Status);
    }

    [Fact]
    public void NumericalTolerance_ProtectsUpperBound()
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = 100 + 1e-12
            });

        Assert.Equal(
            MarketPriceValidationStatus.AtUpperBound,
            result.Status);
    }

    [Fact]
    public void DegenerateBounds_AreRecognized()
    {
        var result = _validator.Validate(
            Input() with
            {
                StrikePrice = 1e-12,
                MarketOptionPrice = 100
            });

        Assert.Equal(
            MarketPriceValidationStatus.DegenerateBounds,
            result.Status);
    }

    [Fact]
    public void DistanceBelowLowerBound_IsCorrect()
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = 7
            });

        Assert.Equal(
            3, result.DistanceBelowLowerBound, 10);
    }

    [Fact]
    public void DistanceAboveUpperBound_IsCorrect()
    {
        var result = _validator.Validate(
            Input() with
            {
                MarketOptionPrice = 105
            });

        Assert.Equal(
            5, result.DistanceAboveUpperBound, 10);
    }

    [Fact]
    public void ActualXomQuote_HasInvalidMidpoint()
    {
        var input = new OptionPricingInput
        {
            OptionQuoteId = 3,
            UnderlyingSymbol = "XOM",
            ContractSymbol = "XOM261211C00130000",
            OptionType = "Call",
            SpotPrice = 163.31,
            StrikePrice = 130,
            RiskFreeRate = 0.043,
            DividendYield = 0,
            TimeToMaturity = 0.004403658524701927,
            BidPrice = 31.15,
            AskPrice = 33.50,
            MarketOptionPrice = 32.325
        };

        var result = _validator.Validate(input);

        Assert.Equal(
            MarketPriceValidationStatus.BelowLowerBound,
            result.Status);

        Assert.Equal(
            BidAskFeasibilityStatus.PartiallyFeasible,
            result.BidAskStatus);

        Assert.False(result.IsValidForImpliedVolatility);

        Assert.True(
            result.DistanceBelowLowerBound > 1);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void ModelGeneratedPrice_IsFeasible(
        string optionType)
    {
        var input = Input() with
        {
            OptionType = optionType,
            RiskFreeRate = 0.05,
            DividendYield = 0.02
        };

        var pricer = new BlackScholesPricer();

        double price = pricer.Price(input, 0.20);

        var result = _validator.Validate(
            input with
            {
                MarketOptionPrice = price,
                BidPrice = price,
                AskPrice = price
            });

        Assert.True(result.IsValidForImpliedVolatility);
    }

    [Fact]
    public void NegativeTolerance_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new MarketOptionPriceValidator(-1));
    }

    [Fact]
    public void InvalidRelativeTolerance_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new MarketOptionPriceValidator(
                relativeTolerance: double.NaN));
    }
}
