using Backtester.Web.Data;
using Backtester.Web.Domain;

namespace Backtester.Tests.Data;

public class CsvPriceParserTests
{
    private static PriceSeries Parse(string text) =>
        CsvPriceParser.Parse("aapl", Timeframe.Daily, new StringReader(text));

    [Fact]
    public void Parses_comma_separated_file_and_sorts_by_date()
    {
        var series = Parse(
            "date,open,high,low,close,volume\n" +
            "2026-01-07,12,14,11,13,300\n" +
            "2026-01-06,10,12,9,11.5,200\n");

        Assert.Equal("AAPL", series.Symbol);
        Assert.Equal(2, series.Count);
        Assert.Equal(new DateOnly(2026, 1, 6), series.Bars[0].Date);
        Assert.Equal(11.5m, series.Bars[0].Close);
        Assert.Equal(300, series.Bars[1].Volume);
    }

    [Fact]
    public void Parses_semicolon_file_with_datetime_and_any_column_order()
    {
        var series = Parse(
            "Close;Open;Low;High;Datetime\n" +
            "11.5;10;9;12;2026-01-06 00:00:00\n");

        var bar = series.Bars[0];
        Assert.Equal(new DateOnly(2026, 1, 6), bar.Date);
        Assert.Equal(10m, bar.Open);
        Assert.Equal(12m, bar.High);
        Assert.Equal(9m, bar.Low);
        Assert.Equal(11.5m, bar.Close);
        Assert.Equal(0, bar.Volume);
    }

    [Fact]
    public void Rejects_missing_required_column()
    {
        Assert.Throws<MarketDataException>(() => Parse("date,open,high,low\n2026-01-06,1,2,0.5\n"));
    }

    [Fact]
    public void Reports_the_line_of_an_invalid_number()
    {
        var ex = Assert.Throws<MarketDataException>(() => Parse(
            "date,open,high,low,close\n" +
            "2026-01-06,10,12,9,11\n" +
            "2026-01-07,abc,12,9,11\n"));

        Assert.Contains("Ligne 3", ex.Message);
    }

    [Fact]
    public void Rejects_empty_file_and_header_only_file()
    {
        Assert.Throws<MarketDataException>(() => Parse(""));
        Assert.Throws<MarketDataException>(() => Parse("date,open,high,low,close\n"));
    }

    [Fact]
    public void Rejects_duplicate_dates()
    {
        Assert.Throws<MarketDataException>(() => Parse(
            "date,open,high,low,close\n2026-01-06,1,2,1,2\n2026-01-06,1,2,1,2\n"));
    }
}
