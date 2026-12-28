using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using FuelTracker.Models;

namespace FuelTracker.Services;

// Kontejner dat pro JSON
public sealed class FuelData
{
    public List<Vehicle> Vehicles { get; set; } = new();
    public List<FuelEntry> FuelEntries { get; set; } = new();
}

// Ukladani a nacitani JSON dat
public sealed class DataStore
{
    // Nastaveni JSON pro ceske znaky
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(
            UnicodeRanges.BasicLatin,
            UnicodeRanges.Latin1Supplement,
            UnicodeRanges.LatinExtendedA)
    };

    private static readonly DateTime MinValidDate = new(1753, 1, 1);
    private static readonly DateTime MaxValidDate = new(9998, 12, 31);

    private readonly string _filePath;

    // Cesta k zaloze poskozeneho souboru
    public string? BackupPath { get; private set; }

    // Nastavi cestu k souboru
    public DataStore(string? customFilePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(customFilePath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FuelTracker", "fuel_data.json")
            : customFilePath;
    }

    // Nacte data z disku
    public FuelData Load()
    {
        BackupPath = null;

        // Prvni spusteni vytvori ukazkova data
        if (!File.Exists(_filePath))
        {
            var seeded = new FuelData();
            SeedDefaultData(seeded);
            Save(seeded);
            return seeded;
        }

        FuelData data = ReadFromDisk();
        Sanitize(data);
        return data;
    }

    // Bezpecne ulozi data pres .tmp
    public void Save(FuelData data)
    {
        string json = JsonSerializer.Serialize(data, JsonOptions);

        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _filePath + ".tmp";
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    // Opravi neplatne hodnoty po nacteni
    private static void Sanitize(FuelData data)
    {
        data.Vehicles = (data.Vehicles ?? new List<Vehicle>()).Where(v => v is not null).ToList();
        data.FuelEntries = (data.FuelEntries ?? new List<FuelEntry>()).Where(e => e is not null).ToList();

        foreach (Vehicle v in data.Vehicles)
        {
            v.Name ??= string.Empty;
            v.MakeModel ??= string.Empty;
            v.FuelType = string.IsNullOrWhiteSpace(v.FuelType) ? "Benzín" : v.FuelType;
            v.InitialOdometer = Math.Max(v.InitialOdometer, 0m);
        }

        foreach (FuelEntry e in data.FuelEntries)
        {
            if (e.Id == Guid.Empty)
            {
                e.Id = Guid.NewGuid();
            }

            if (e.Date < MinValidDate || e.Date > MaxValidDate)
            {
                e.Date = DateTime.Today;
            }

            e.OdometerKm = Math.Max(e.OdometerKm, 0m);
            e.Liters = Math.Max(e.Liters, 0m);
            e.PricePerLiter = Math.Max(e.PricePerLiter, 0m);
            e.TotalCost = Math.Max(e.TotalCost, 0m);
            e.Station ??= string.Empty;
            e.Notes ??= string.Empty;
        }
    }

    // Precte JSON nebo vytvori zalohu
    private FuelData ReadFromDisk()
    {
        try
        {
            string json = File.ReadAllText(_filePath);
            return string.IsNullOrWhiteSpace(json)
                ? new FuelData()
                : JsonSerializer.Deserialize<FuelData>(json, JsonOptions) ?? new FuelData();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Zaloha poskozeneho souboru
            try
            {
                File.Copy(_filePath, _filePath + ".bak", overwrite: true);
                BackupPath = _filePath + ".bak";
            }
            catch (Exception copyEx) when (copyEx is IOException or UnauthorizedAccessException)
            {
            }

            return new FuelData();
        }
    }

    // Smaze docasny soubor
    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }

    // Naplni vychozi testovaci data
    private static void SeedDefaultData(FuelData data)
    {
        var octavia = new Vehicle { Name = "Škoda Octavia", MakeModel = "1.4 TSI", FuelType = "Benzín", InitialOdometer = 125000m };
        var golf = new Vehicle { Name = "Volkswagen Golf", MakeModel = "2.0 TDI", FuelType = "Nafta", InitialOdometer = 84200m };
        var superb = new Vehicle { Name = "Škoda Superb", MakeModel = "1.5 TSI mHEV", FuelType = "Hybrid", InitialOdometer = 48500m };
        data.Vehicles.AddRange([octavia, golf, superb]);

        DateTime today = DateTime.Today;
        FuelEntry Entry(Guid vehicleId, int daysAgo, decimal odometer, decimal liters, decimal price,
            string station, string notes, bool isFull = true, bool missedPrevious = false) => new()
        {
            VehicleId = vehicleId,
            Date = today.AddDays(-daysAgo),
            OdometerKm = odometer,
            Liters = liters,
            PricePerLiter = price,
            TotalCost = Math.Round(liters * price, 2, MidpointRounding.AwayFromZero),
            IsFullTank = isFull,
            MissedPreviousFillUp = missedPrevious,
            Station = station,
            Notes = notes
        };

        data.FuelEntries.AddRange(
        [
            Entry(octavia.Id, 92, 125580m, 38.50m, 37.90m, "ORLEN Benzina Praha", "Dálnice D1 a městský provoz"),
            Entry(octavia.Id, 74, 126190m, 41.20m, 38.50m, "Shell Brno", "Víkendový výlet na Moravu"),
            Entry(octavia.Id, 56, 126490m, 18.00m, 36.90m, "Tank ONO Mělník", "Částečné dotankování před cestou", isFull: false),
            Entry(octavia.Id, 42, 126950m, 31.40m, 37.50m, "MOL Olomouc", "Doplnění do plné nádrže"),
            Entry(octavia.Id, 27, 127570m, 39.80m, 38.20m, "OMV Plzeň", "Běžný týdenní provoz"),
            Entry(octavia.Id, 15, 127890m, 20.50m, 37.40m, "EuroOil Hradec Králové", "Rychlé dotankování po cestě", isFull: false),
            Entry(octavia.Id, 4, 128260m, 24.10m, 38.10m, "ORLEN Benzina Praha", "Doplnění do plna po pracovní cestě"),

            Entry(golf.Id, 105, 84910m, 37.40m, 36.90m, "EuroOil Ostrava", "Výchozí plná nádrž"),
            Entry(golf.Id, 86, 85680m, 40.10m, 37.20m, "ORLEN Benzina Olomouc", "Delší cesta po dálnici"),
            Entry(golf.Id, 70, 85990m, 15.00m, 35.90m, "Tank ONO Jihlava", "První částečné tankování", isFull: false),
            Entry(golf.Id, 58, 86320m, 17.50m, 36.40m, "MOL Brno", "Druhé částečné tankování", isFull: false),
            Entry(golf.Id, 43, 86710m, 21.80m, 37.10m, "Shell Praha", "Dotankování do plné po dvou částečných"),
            Entry(golf.Id, 22, 87940m, 44.20m, 37.50m, "OMV České Budějovice", "Návrat z dovolené – mezitím vynechané tankování", isFull: true, missedPrevious: true),
            Entry(golf.Id, 7, 88720m, 40.90m, 36.80m, "ORLEN Benzina Plzeň", "Kombinovaný provoz město a okresky"),

            Entry(superb.Id, 80, 49150m, 39.20m, 38.40m, "Shell Praha-Chodov", "První plná nádrž po převzetí"),
            Entry(superb.Id, 64, 49890m, 44.80m, 38.90m, "OMV Brno", "Služební cesta po D1"),
            Entry(superb.Id, 49, 50580m, 41.50m, 37.80m, "MOL Pardubice", "Klidná jízda mimo dálnice"),
            Entry(superb.Id, 33, 50940m, 22.00m, 36.50m, "Tank ONO Sokolov", "Částečné dotankování", isFull: false),
            Entry(superb.Id, 19, 51460m, 32.90m, 37.90m, "ORLEN Benzina Karlovy Vary", "Doplnění do plné nádrže"),
            Entry(superb.Id, 3, 52210m, 46.10m, 38.30m, "EuroOil Liberec", "Zimní provoz a dálnice")
        ]);
    }
}
