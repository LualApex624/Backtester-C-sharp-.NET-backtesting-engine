using System.Globalization;

namespace Backtester.Web.Services;

/// <summary>Formats d'affichage (français).</summary>
public static class Fmt
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static string Percent(double value) => double.IsFinite(value) ? value.ToString("P2", Fr) : "—";

    public static string Number(double value, int digits = 2) =>
        double.IsFinite(value) ? value.ToString("N" + digits, Fr) : "—";

    public static string Money(decimal value) => value.ToString("N2", Fr);

    public static string Quantity(decimal value) => value.ToString("0.####", Fr);
}
