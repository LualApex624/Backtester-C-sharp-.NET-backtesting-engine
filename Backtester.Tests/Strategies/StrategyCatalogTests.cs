using Backtester.Web.Strategies;

namespace Backtester.Tests.Strategies;

public class StrategyCatalogTests
{
    [Fact]
    public void Catalog_lists_the_six_strategies_and_the_benchmark()
    {
        var expected = new[]
        {
            "sma-crossover", "rsi-reversion", "bollinger-reversion", "macd-momentum",
            "donchian-breakout", "ratio-trading", "buy-and-hold"
        };

        Assert.Equal(expected.OrderBy(x => x), StrategyCatalog.All.Select(d => d.Id).OrderBy(x => x));
        Assert.Equal(2, StrategyCatalog.Get("ratio-trading").AssetCount);
    }

    [Fact]
    public void Parameters_are_discovered_with_bounds_and_defaults()
    {
        var descriptor = StrategyCatalog.Get("sma-crossover");

        var shortPeriod = descriptor.Parameters.Single(p => p.PropertyName == "ShortPeriod");

        Assert.Equal(2, descriptor.Parameters.Count);
        Assert.Equal(2.0, shortPeriod.Min);
        Assert.Equal(200.0, shortPeriod.Max);
        Assert.Equal((object)50, shortPeriod.DefaultValue);
    }

    [Fact]
    public void Create_applies_parameter_values()
    {
        var values = new Dictionary<string, object> { ["ShortPeriod"] = 20, ["LongPeriod"] = 100.0 };

        var strategy = (SmaCrossoverStrategy)StrategyCatalog.Create("sma-crossover", values);

        Assert.Equal(20, strategy.ShortPeriod);
        Assert.Equal(100, strategy.LongPeriod);
    }

    [Fact]
    public void Create_rejects_out_of_range_values()
    {
        var values = new Dictionary<string, object> { ["ShortPeriod"] = 1 };

        Assert.Throws<ArgumentException>(() => StrategyCatalog.Create("sma-crossover", values));
    }

    [Fact]
    public void Create_rejects_unknown_parameters()
    {
        var values = new Dictionary<string, object> { ["Nope"] = 1 };

        Assert.Throws<ArgumentException>(() => StrategyCatalog.Create("sma-crossover", values));
    }

    [Fact]
    public void Create_rejects_unknown_strategy()
    {
        Assert.Throws<KeyNotFoundException>(() => StrategyCatalog.Create("does-not-exist"));
    }

    [Fact]
    public void Create_binds_symbols()
    {
        var ratio = (RatioTradingStrategy)StrategyCatalog.Create("ratio-trading", null, new[] { "KO", "PEP" });
        var single = (SmaCrossoverStrategy)StrategyCatalog.Create("sma-crossover", null, new[] { "AAPL" });

        Assert.Equal("KO", ratio.SymbolA);
        Assert.Equal("PEP", ratio.SymbolB);
        Assert.Equal("AAPL", single.Symbol);
    }

    [Fact]
    public void Create_rejects_too_few_symbols()
    {
        Assert.Throws<ArgumentException>(
            () => StrategyCatalog.Create("ratio-trading", null, new[] { "KO" }));
    }
}
