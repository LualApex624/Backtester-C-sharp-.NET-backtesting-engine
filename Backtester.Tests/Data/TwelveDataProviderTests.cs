using System.Net;
using Backtester.Web.Data;
using Backtester.Web.Domain;

namespace Backtester.Tests.Data;

public class TwelveDataProviderTests
{
    // Twelve Data renvoie normalement les barres de la plus récente à la plus ancienne.
    private const string DailyJson = """
        {"meta":{"symbol":"AAPL","interval":"1day"},
         "values":[
           {"datetime":"2026-01-08","open":"12.0","high":"14.0","low":"11.0","close":"13.0","volume":"300"},
           {"datetime":"2026-01-07","open":"10.0","high":"12.5","low":"9.5","close":"12.0","volume":"200"}],
         "status":"ok"}
        """;

    private const string WeeklyJson = """
        {"values":[
           {"datetime":"2026-11-09","open":"10","high":"12","low":"9","close":"11","volume":"1000"},
           {"datetime":"2026-11-02","open":"9","high":"11","low":"8","close":"10","volume":"900"}],
         "status":"ok"}
        """;

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _body;

        public StubHandler(string body)
        {
            _body = body;
        }

        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(_body) });
        }
    }

    [Fact]
    public void Parses_daily_values_and_sorts_them_oldest_first()
    {
        var series = TwelveDataProvider.ParseTimeSeries("aapl", Timeframe.Daily, DailyJson, new DateOnly(2026, 1, 9));

        Assert.Equal("AAPL", series.Symbol);
        Assert.Equal(2, series.Count);
        Assert.Equal(new DateOnly(2026, 1, 7), series.Bars[0].Date);
        Assert.Equal(12.5m, series.Bars[0].High);
        Assert.Equal(300, series.Bars[1].Volume);
    }

    [Fact]
    public void Weekly_drops_the_unfinished_current_week()
    {
        // Le 13/11/2026, la barre du lundi 09/11 n'est pas terminée ; celle du 02/11 l'est.
        var series = TwelveDataProvider.ParseTimeSeries("AAPL", Timeframe.Weekly, WeeklyJson, new DateOnly(2026, 11, 13));

        Assert.Single(series.Bars);
        Assert.Equal(new DateOnly(2026, 11, 2), series.Bars[0].Date);
    }

    [Fact]
    public void Api_error_becomes_a_readable_exception()
    {
        const string json = """{"code":429,"message":"You have run out of API credits","status":"error"}""";

        var ex = Assert.Throws<MarketDataException>(
            () => TwelveDataProvider.ParseTimeSeries("AAPL", Timeframe.Daily, json, new DateOnly(2026, 1, 9)));

        Assert.Contains("API credits", ex.Message);
    }

    [Fact]
    public void Invalid_json_becomes_a_readable_exception()
    {
        Assert.Throws<MarketDataException>(
            () => TwelveDataProvider.ParseTimeSeries("AAPL", Timeframe.Daily, "<html>", new DateOnly(2026, 1, 9)));
    }

    [Fact]
    public async Task Request_uses_symbol_interval_and_key()
    {
        var handler = new StubHandler(DailyJson);
        var provider = new TwelveDataProvider(new HttpClient(handler), "SECRET", () => new DateOnly(2026, 1, 9));

        var series = await provider.GetSeriesAsync("AAPL", Timeframe.Daily);

        var query = handler.LastUri!.Query;
        Assert.Contains("symbol=AAPL", query);
        Assert.Contains("interval=1day", query);
        Assert.Contains("apikey=SECRET", query);
        Assert.Equal(2, series.Count);
    }

    [Fact]
    public async Task Missing_api_key_is_reported_before_any_request()
    {
        var provider = new TwelveDataProvider(new HttpClient(new StubHandler(DailyJson)), "");

        await Assert.ThrowsAsync<MarketDataException>(() => provider.GetSeriesAsync("AAPL", Timeframe.Daily));
    }

    [Fact]
    public void Interval_names_match_the_api()
    {
        Assert.Equal("1day", TwelveDataProvider.IntervalFor(Timeframe.Daily));
        Assert.Equal("1week", TwelveDataProvider.IntervalFor(Timeframe.Weekly));
    }
}
