using Backtester.Web.Domain;

namespace Backtester.Tests.Domain;

public class BarHistoryTests
{
    [Fact]
    public void Future_bars_are_hidden()
    {
        var all = TestData.Bars(5);
        var history = new BarHistory(all, visibleCount: 3);

        Assert.Equal(3, history.Count);
        Assert.Equal(all[2], history.Last);
        Assert.Throws<ArgumentOutOfRangeException>(() => history[3]);
    }

    [Fact]
    public void Enumeration_only_returns_visible_bars()
    {
        var history = new BarHistory(TestData.Bars(5), visibleCount: 2);

        Assert.Equal(2, history.Count());
    }

    [Fact]
    public void Visible_count_larger_than_series_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BarHistory(TestData.Bars(3), visibleCount: 4));
    }
}
