using System.Globalization;
using System.Net;
using System.Text;
using Backtester.Web.Components.Charts;

namespace Backtester.Web.Services;

/// <summary>Graphiques en lignes sous forme de texte SVG, pour le rapport HTML autonome.</summary>
public static class SvgCharts
{
    private const int W = 900;
    private const int H = 320;
    private const int Left = 70;
    private const int Right = 20;
    private const int Top = 20;
    private const int Bottom = 40;

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static string Line(string title, IReadOnlyList<DateOnly> dates, IReadOnlyList<ChartSeries> series, bool percent = false)
    {
        var n = dates.Count;
        var values = series.SelectMany(s => s.Values).Where(double.IsFinite).ToList();
        if (n < 2 || values.Count == 0)
        {
            return "<p>Pas assez de données pour tracer ce graphique.</p>";
        }

        var min = values.Min();
        var max = values.Max();
        if (max - min < 1e-12)
        {
            min -= 1;
            max += 1;
        }

        var pad = (max - min) * 0.05;
        min -= pad;
        max += pad;

        double X(int i) => Left + (W - Left - Right) * (double)i / (n - 1);
        double Y(double v) => Top + (H - Top - Bottom) * (max - v) / (max - min);
        string F(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);
        string E(string s) => WebUtility.HtmlEncode(s);

        var sb = new StringBuilder();
        sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 ").Append(W).Append(' ').Append(H)
          .Append("\" role=\"img\" aria-label=\"").Append(E(title)).Append("\" style=\"width:100%;height:auto\">");

        for (var k = 0; k <= 4; k++)
        {
            var v = min + (max - min) * k / 4;
            var label = percent ? v.ToString("P0", Fr) : v.ToString("N0", Fr);
            sb.Append("<line x1=\"").Append(Left).Append("\" x2=\"").Append(W - Right).Append("\" y1=\"").Append(F(Y(v)))
              .Append("\" y2=\"").Append(F(Y(v))).Append("\" stroke=\"#e5e7eb\" />");
            sb.Append("<text x=\"").Append(Left - 6).Append("\" y=\"").Append(F(Y(v)))
              .Append("\" text-anchor=\"end\" dominant-baseline=\"middle\" font-size=\"11\" fill=\"#6b7280\">")
              .Append(E(label)).Append("</text>");
        }

        foreach (var s in series)
        {
            sb.Append("<polyline fill=\"none\" stroke-width=\"1.8\" stroke-linejoin=\"round\" stroke=\"").Append(E(s.Color)).Append("\" points=\"");
            for (var i = 0; i < n && i < s.Values.Count; i++)
            {
                if (double.IsFinite(s.Values[i]))
                {
                    sb.Append(F(X(i))).Append(',').Append(F(Y(s.Values[i]))).Append(' ');
                }
            }

            sb.Append("\" />");
        }

        void XLabel(int i, string anchor) =>
            sb.Append("<text x=\"").Append(F(X(i))).Append("\" y=\"").Append(H - 8).Append("\" text-anchor=\"").Append(anchor)
              .Append("\" font-size=\"11\" fill=\"#6b7280\">")
              .Append(dates[i].ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append("</text>");

        XLabel(0, "start");
        XLabel(n / 2, "middle");
        XLabel(n - 1, "end");
        sb.Append("</svg>");

        sb.Append("<div class=\"legend\">");
        foreach (var s in series)
        {
            sb.Append("<span><i style=\"background:").Append(E(s.Color)).Append("\"></i>").Append(E(s.Name)).Append("</span>");
        }

        sb.Append("</div>");
        return sb.ToString();
    }
}
