using Backtester.Tests.Strategies;
using Backtester.Web.Data;
using Backtester.Web.Domain;

namespace Backtester.Tests.Data;

public class ProviderChainTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "backtester-csv-" + Guid.NewGuid().ToString("N"));

    public ProviderChainTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    private sealed class OkProvider : IMarketDataProvider
    {
        public int Calls { get; private set; }

        public Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new PriceSeries(symbol, timeframe, StrategyTestData.BarsFromCloses(10, 11, 12)));
        }
    }

    private sealed class FailingProvider : IMarketDataProvider
    {
        private readonly string _message;

        public FailingProvider(string message)
        {
            _message = message;
        }

        public Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default) =>
            Task.FromException<PriceSeries>(new MarketDataException(_message));
    }

    [Fact]
    public async Task Fallback_is_not_used_when_the_primary_works()
    {
        var secondary = new OkProvider();
        var chain = new FallbackMarketDataProvider(new OkProvider(), secondary);

        await chain.GetSeriesAsync("AAPL", Timeframe.Daily);

        Assert.Equal(0, secondary.Calls);
    }

    [Fact]
    public async Task Fallback_is_used_when_the_primary_fails()
    {
        var chain = new FallbackMarketDataProvider(new FailingProvider("API"), new OkProvider());

        var series = await chain.GetSeriesAsync("AAPL", Timeframe.Daily);

        Assert.Equal(3, series.Count);
    }

    [Fact]
    public async Task Both_failures_are_reported_together()
    {
        var chain = new FallbackMarketDataProvider(new FailingProvider("erreur API"), new FailingProvider("erreur CSV"));

        var ex = await Assert.ThrowsAsync<MarketDataException>(() => chain.GetSeriesAsync("AAPL", Timeframe.Daily));

        Assert.Contains("erreur API", ex.Message);
        Assert.Contains("erreur CSV", ex.Message);
    }

    [Fact]
    public async Task Csv_provider_reads_a_daily_file_named_after_the_symbol()
    {
        File.WriteAllText(
            Path.Combine(_folder, "AAPL.csv"),
            "date,open,high,low,close,volume\n2026-01-05,10,12,9,11,100\n2026-01-06,11,13,10,12,200\n");

        var series = await new CsvMarketDataProvider(_folder).GetSeriesAsync("aapl", Timeframe.Daily);

        Assert.Equal(2, series.Count);
    }

    [Fact]
    public async Task Csv_provider_needs_a_dedicated_file_for_weekly_data()
    {
        File.WriteAllText(
            Path.Combine(_folder, "AAPL.csv"),
            "date,open,high,low,close\n2026-01-05,10,12,9,11\n");
        var provider = new CsvMarketDataProvider(_folder);

        await Assert.ThrowsAsync<MarketDataException>(() => provider.GetSeriesAsync("AAPL", Timeframe.Weekly));

        File.WriteAllText(
            Path.Combine(_folder, "AAPL_weekly.csv"),
            "date,open,high,low,close\n2026-01-05,10,12,9,11\n");
        var weekly = await provider.GetSeriesAsync("AAPL", Timeframe.Weekly);
        Assert.Equal(Timeframe.Weekly, weekly.Timeframe);
    }
}
