using Backtester.Web.Domain;

namespace Backtester.Tests.Domain;

public class PriceSeriesTests
{
    [Fact]
    public void Bars_are_sorted_by_ascending_date()
    {
        var descending = TestData.Bars(5).AsEnumerable().Reverse().ToList();

        var series = new PriceSeries("AAPL", Timeframe.Daily, descending);

        Assert.Equal(5, series.Count);
        Assert.True(series.Bars[0].Date < series.Bars[4].Date);
        Assert.Equal(100m, series.Bars[0].Close);
    }

    [Fact]
    public void Duplicate_dates_are_rejected()
    {
        var bars = TestData.Bars(3);
        bars.Add(bars[1]);

        Assert.Throws<ArgumentException>(() => new PriceSeries("AAPL", Timeframe.Daily, bars));
    }

    [Fact]
    public void Symbol_is_trimmed_and_uppercased()
    {
        var series = new PriceSeries("  aapl ", Timeframe.Weekly, TestData.Bars(2));

        Assert.Equal("AAPL", series.Symbol);
        Assert.Equal(Timeframe.Weekly, series.Timeframe);
    }

    [Fact]
    public void Empty_symbol_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new PriceSeries("  ", Timeframe.Daily, TestData.Bars(2)));
    }
}
