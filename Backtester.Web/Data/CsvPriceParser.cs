using System.Globalization;
using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>
/// Lit un fichier CSV de prix. Colonnes reconnues (insensible à la casse) : date (ou datetime), open, high, low, close,
/// volume (facultatif). Séparateur « , » ou « ; » détecté automatiquement. L'ordre des lignes n'a pas d'importance.
/// </summary>
public static class CsvPriceParser
{
    public static PriceSeries Parse(string symbol, Timeframe timeframe, TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var headerLine = ReadNextNonEmptyLine(reader, out var lineNumber);
        if (headerLine is null)
        {
            throw new MarketDataException("Le fichier CSV est vide.");
        }

        var separator = headerLine.Count(c => c == ';') > headerLine.Count(c => c == ',') ? ';' : ',';
        var header = Split(headerLine, separator).Select(h => h.Trim().ToLowerInvariant()).ToList();

        var dateIndex = IndexOfAny(header, "date", "datetime", "timestamp");
        var openIndex = IndexOfAny(header, "open");
        var highIndex = IndexOfAny(header, "high");
        var lowIndex = IndexOfAny(header, "low");
        var closeIndex = IndexOfAny(header, "close");
        var volumeIndex = IndexOfAny(header, "volume");

        if (dateIndex < 0 || openIndex < 0 || highIndex < 0 || lowIndex < 0 || closeIndex < 0)
        {
            throw new MarketDataException(
                "Colonnes obligatoires : date, open, high, low, close (volume est facultatif).");
        }

        var bars = new List<Bar>();
        string? line;
        while ((line = ReadNextNonEmptyLine(reader, out lineNumber, lineNumber)) is not null)
        {
            var cells = Split(line, separator);
            var maxIndex = new[] { dateIndex, openIndex, highIndex, lowIndex, closeIndex }.Max();
            if (cells.Count <= maxIndex)
            {
                throw new MarketDataException($"Ligne {lineNumber} : colonnes manquantes.");
            }

            var date = ParseDate(cells[dateIndex], lineNumber);
            var open = ParseNumber(cells[openIndex], "open", lineNumber);
            var high = ParseNumber(cells[highIndex], "high", lineNumber);
            var low = ParseNumber(cells[lowIndex], "low", lineNumber);
            var close = ParseNumber(cells[closeIndex], "close", lineNumber);
            long volume = 0;
            if (volumeIndex >= 0 && volumeIndex < cells.Count && !string.IsNullOrWhiteSpace(cells[volumeIndex]))
            {
                volume = (long)ParseNumber(cells[volumeIndex], "volume", lineNumber);
            }

            bars.Add(new Bar(date, open, high, low, close, volume));
        }

        if (bars.Count == 0)
        {
            throw new MarketDataException("Le fichier CSV ne contient aucune ligne de données.");
        }

        try
        {
            return new PriceSeries(symbol, timeframe, bars);
        }
        catch (ArgumentException ex)
        {
            throw new MarketDataException(ex.Message, ex);
        }
    }

    public static PriceSeries ParseFile(string symbol, Timeframe timeframe, string path)
    {
        using var reader = new StreamReader(path);
        return Parse(symbol, timeframe, reader);
    }

    private static string? ReadNextNonEmptyLine(TextReader reader, out int lineNumber, int previousLineNumber = 0)
    {
        lineNumber = previousLineNumber;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (!string.IsNullOrWhiteSpace(line))
            {
                return line;
            }
        }

        return null;
    }

    private static List<string> Split(string line, char separator) =>
        line.Split(separator).Select(c => c.Trim().Trim('"')).ToList();

    private static int IndexOfAny(List<string> header, params string[] names)
    {
        foreach (var name in names)
        {
            var index = header.IndexOf(name);
            if (index >= 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static DateOnly ParseDate(string text, int lineNumber)
    {
        // Accepte « 2026-11-12 » et « 2026-11-12 00:00:00 » : on ne garde que la date.
        var datePart = text.Length >= 10 ? text[..10] : text;
        if (DateOnly.TryParseExact(datePart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        throw new MarketDataException($"Ligne {lineNumber} : date invalide « {text} » (format attendu : AAAA-MM-JJ).");
    }

    private static decimal ParseNumber(string text, string column, int lineNumber)
    {
        if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        throw new MarketDataException($"Ligne {lineNumber} : valeur invalide « {text} » dans la colonne {column}.");
    }
}
