using Backtester.Web.Components;
using Backtester.Web.Data;
using Backtester.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Data: local cache around Twelve Data; otherwise, CSV files from the market-data/csv folder.
// The API key NEVER goes in the code: "dotnet user-secrets set "TwelveData:ApiKey" "..."".
builder.Services.AddSingleton<IMarketDataProvider>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var environment = sp.GetRequiredService<IWebHostEnvironment>();
    var root = Path.Combine(environment.ContentRootPath, "market-data");

    var api = new TwelveDataProvider(
        new HttpClient { Timeout = TimeSpan.FromSeconds(30) },
        configuration["TwelveData:ApiKey"] ?? "");
    var cached = new CachedMarketDataProvider(api, Path.Combine(root, "cache"));
    var csv = new CsvMarketDataProvider(Path.Combine(root, "csv"));
    return new FallbackMarketDataProvider(cached, csv);
});
builder.Services.AddSingleton<BacktestService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
