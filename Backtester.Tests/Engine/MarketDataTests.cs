using Backtester.Web.Domain;
using Backtester.Web.Engine;

namespace Backtester.Tests.Engine;

public class MarketDataTests
{
    private static readonly decimal[] Opens = { 100m, 106m, 111m, 107m };
    private static readonly decimal[] Closes = { 105m, 110m, 108m, 120m };

    [Fact]
    public void Dates_are_the_intersection_of_all_series()
    {
        var a = EngineTestData.Series("AAA", Opens, Closes);                       // jours 0 à 3
        var b = EngineTestData.Series("BBB", Opens, Closes, startOffsetDays: 1);   // jours 1 à 4

        var market = new MarketData(new[] { a, b });

        Assert.Equal(3, market.Count);
        Assert.Equal(new DateOnly(2026, 1, 6), market.Dates[0]);
        Assert.Equal(new DateOnly(2026, 1, 8), market.Dates[2]);
    }

    [Fact]
    public void Duplicate_symbols_are_rejected()
    {
        var a = EngineTestData.Series("AAA", Opens, Closes);
        var b = EngineTestData.Series("AAA", Opens, Closes);

        Assert.Throws<ArgumentException>(() => new MarketData(new[] { a, b }));
    }

    [Fact]
    public void Mixed_timeframes_are_rejected()
    {
        var daily = EngineTestData.Series("AAA", Opens, Closes);
        var weekly = EngineTestData.Series("BBB", Opens, Closes, timeframe: Timeframe.Weekly);

        Assert.Throws<ArgumentException>(() => new MarketData(new[] { daily, weekly }));
    }

    [Fact]
    public void Context_only_exposes_bars_up_to_the_current_index()
    {
        var market = new MarketData(new[] { EngineTestData.Series("AAA", Opens, Closes) });

        var context = market.CreateContext(1);

        Assert.Equal(2, context.History("AAA").Count);
        Assert.Equal(110m, context.History("AAA").Last.Close);
    }
}
