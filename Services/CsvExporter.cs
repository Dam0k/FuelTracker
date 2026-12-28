using System.Globalization;
using System.Text;

namespace FuelTracker.Services;

// Export zaznamu do CSV
public static class CsvExporter
{
    private static readonly CultureInfo CsCulture = CultureInfo.GetCultureInfo("cs-CZ");

    // Sestavi text CSV tabulky
    public static string BuildCsv(IEnumerable<CalculatedFuelEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var sb = new StringBuilder();
        sb.AppendLine("Datum;Tachometr (km);Trasa (km);Litry;Cena/l (Kč);Celkem (Kč);Spotřeba (l/100 km);Plná nádrž;Čerpací stanice;Poznámka");

        foreach (CalculatedFuelEntry item in entries)
        {
            if (item?.Entry is null)
            {
                continue;
            }

            var e = item.Entry;
            string[] fields =
            [
                e.Date.ToString("dd.MM.yyyy", CsCulture),
                e.OdometerKm.ToString("0", CsCulture),
                item.TripKm.ToString("0", CsCulture),
                e.Liters.ToString("0.00", CsCulture),
                e.PricePerLiter.ToString("0.000", CsCulture),
                e.TotalCost.ToString("0.00", CsCulture),
                item.ConsumptionLPer100Km?.ToString("0.00", CsCulture) ?? "-",
                e.IsFullTank ? "Ano" : "Ne",
                e.Station,
                e.Notes
            ];

            sb.AppendLine(string.Join(";", fields.Select(EscapeCsvField)));
        }

        return sb.ToString();
    }

    // Zapise CSV v UTF-8 BOM
    public static void Export(string filePath, IEnumerable<CalculatedFuelEntry> entries) =>
        File.WriteAllText(filePath, BuildCsv(entries), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    // Osetri specialni znaky v bunce
    private static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Contains(';') || value.Contains('"') || value.Contains('\r') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
