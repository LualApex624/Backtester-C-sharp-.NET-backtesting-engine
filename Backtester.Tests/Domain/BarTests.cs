using Backtester.Web.Domain;

namespace Backtester.Tests.Domain;

public class BarTests
{
    [Fact]
    public void Bar_with_ordered_prices_is_consistent()
    {
        var bar = new Bar(new DateOnly(2026, 11, 12), 357.81m, 359.37m, 354.41m, 354.88m, 31_796_600);
        Assert.True(bar.IsConsistent);
    }

    [Fact]
    public void Bar_with_close_above_high_is_inconsistent()
    {
        var bar = new Bar(new DateOnly(2026, 11, 12), 10m, 10.5m, 9m, 11m, 100);
        Assert.False(bar.IsConsistent);
    }

    [Fact]
    public void Bar_with_non_positive_price_is_inconsistent()
    {
        var bar = new Bar(new DateOnly(2026, 11, 12), 0m, 1m, 0m, 1m, 100);
        Assert.False(bar.IsConsistent);
    }
}
