using System.Globalization;

namespace Backtester.Web.Services;

/// <summary>Display formats (English).</summary>
public static class Fmt
{
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

    public static string Percent(double value) => double.IsFinite(value) ? value.ToString("P2", En) : "—";

    public static string Number(double value, int digits = 2) =>
        double.IsFinite(value) ? value.ToString("N" + digits, En) : "—";

    public static string Money(decimal value) => value.ToString("N2", En);

    public static string Quantity(decimal value) => value.ToString("0.####", En);
}
