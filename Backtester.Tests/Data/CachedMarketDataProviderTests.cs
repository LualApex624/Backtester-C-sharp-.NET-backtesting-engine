using Backtester.Web.Data;
using Backtester.Web.Domain;

namespace Backtester.Tests.Data;

public class CachedMarketDataProviderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "backtester-cache-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private sealed class FakeProvider : IMarketDataProvider
    {
        public int Calls { get; private set; }

        public bool Fail { get; set; }

        public Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Fail)
            {
                throw new MarketDataException("API indisponible");
            }

            var bars = new[]
            {
                new Bar(new DateOnly(2026, 1, 5), 10.25m, 11.5m, 9.75m, 11.125m, 1_000),
                new Bar(new DateOnly(2026, 1, 6), 11.125m, 12m, 10m, 11.5m, 2_000)
            };
            return Task.FromResult(new PriceSeries(symbol, timeframe, bars));
        }
    }

    [Fact]
    public async Task Second_call_is_served_from_the_cache_without_calling_the_api()
    {
        var inner = new FakeProvider();
        var cache = new CachedMarketDataProvider(inner, _folder);

        var first = await cache.GetSeriesAsync("AAPL", Timeframe.Daily);
        var second = await cache.GetSeriesAsync("AAPL", Timeframe.Daily);

        Assert.Equal(1, inner.Calls);
        Assert.Equal(first.Bars, second.Bars);   // aller-retour exact, décimales comprises
    }

    [Fact]
    public async Task Stale_cache_is_refreshed()
    {
        var inner = new FakeProvider();
        var cache = new CachedMarketDataProvider(inner, _folder, TimeSpan.FromHours(12));
        await cache.GetSeriesAsync("AAPL", Timeframe.Daily);
        File.SetLastWriteTimeUtc(cache.PathFor("AAPL", Timeframe.Daily), DateTime.UtcNow.AddDays(-2));

        await cache.GetSeriesAsync("AAPL", Timeframe.Daily);

        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task Stale_cache_is_used_when_the_api_fails()
    {
        var inner = new FakeProvider();
        var cache = new CachedMarketDataProvider(inner, _folder, TimeSpan.FromHours(12));
        await cache.GetSeriesAsync("AAPL", Timeframe.Daily);
        File.SetLastWriteTimeUtc(cache.PathFor("AAPL", Timeframe.Daily), DateTime.UtcNow.AddDays(-2));
        inner.Fail = true;

        var series = await cache.GetSeriesAsync("AAPL", Timeframe.Daily);

        Assert.Equal(2, series.Count);
    }

    [Fact]
    public async Task Api_failure_without_cache_is_reported()
    {
        var inner = new FakeProvider { Fail = true };
        var cache = new CachedMarketDataProvider(inner, _folder);

        await Assert.ThrowsAsync<MarketDataException>(() => cache.GetSeriesAsync("AAPL", Timeframe.Daily));
    }

    [Fact]
    public async Task Daily_and_weekly_are_cached_separately()
    {
        var inner = new FakeProvider();
        var cache = new CachedMarketDataProvider(inner, _folder);

        await cache.GetSeriesAsync("AAPL", Timeframe.Daily);
        await cache.GetSeriesAsync("AAPL", Timeframe.Weekly);

        Assert.Equal(2, inner.Calls);
        Assert.NotEqual(cache.PathFor("AAPL", Timeframe.Daily), cache.PathFor("AAPL", Timeframe.Weekly));
    }

    [Fact]
    public void Unsafe_symbol_characters_never_escape_the_cache_folder()
    {
        var cache = new CachedMarketDataProvider(new FakeProvider(), _folder);

        var path = cache.PathFor("../../etc/passwd", Timeframe.Daily);

        Assert.Equal(_folder, Path.GetDirectoryName(path));
    }
}
