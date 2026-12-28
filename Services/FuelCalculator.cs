using FuelTracker.Models;

namespace FuelTracker.Services;

// Zaznam s dopocitanou spotrebou
public sealed record CalculatedFuelEntry(FuelEntry Entry, decimal TripKm, decimal? ConsumptionLPer100Km);

// Souhrnne statistiky vozidla
public sealed class FuelStatistics
{
    public decimal? AverageConsumption { get; init; }
    public decimal? LastConsumption { get; init; }
    public decimal TotalDistanceKm { get; init; }
    public decimal TotalCost { get; init; }
    public decimal? AveragePricePerLiter { get; init; }
    public IReadOnlyList<CalculatedFuelEntry> CalculatedEntries { get; init; } = Array.Empty<CalculatedFuelEntry>();
}

// Vypocet spotreby paliva
public static class FuelCalculator
{
    // Spocita statistiky pro vozidlo
    public static FuelStatistics Calculate(Vehicle? vehicle, IEnumerable<FuelEntry> allEntries)
    {
        if (vehicle is null || allEntries is null)
        {
            return new FuelStatistics();
        }

        // Seradi zaznamy chronologicky
        var sortedEntries = allEntries
            .Where(e => e is not null && e.VehicleId == vehicle.Id)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.OdometerKm)
            .ToList();

        var calculated = new List<CalculatedFuelEntry>(sortedEntries.Count);
        decimal previousOdometer = vehicle.InitialOdometer;
        decimal pendingLiters = 0m, pendingKm = 0m;

        // Ceka na prvni plnou nadrz
        bool waitingForFullTank = true;

        decimal totalValidLiters = 0m, totalValidKm = 0m;
        decimal totalDistanceKm = 0m, totalCost = 0m, totalLiters = 0m;
        decimal? lastConsumption = null;

        // Projde zaznamy a scita useky
        foreach (FuelEntry entry in sortedEntries)
        {
            decimal tripKm = Math.Max(entry.OdometerKm - previousOdometer, 0m);
            previousOdometer = entry.OdometerKm;

            totalDistanceKm += tripKm;
            totalCost += entry.TotalCost;
            totalLiters += entry.Liters;

            decimal? consumption = null;

            // Prerusi usek pri vynechanem tankovani
            if (entry.MissedPreviousFillUp)
            {
                waitingForFullTank = true;
            }

            // Ceka na vychozi plnou nadrz
            if (waitingForFullTank)
            {
                pendingLiters = 0m;
                pendingKm = 0m;
                waitingForFullTank = !entry.IsFullTank;
            }
            else
            {
                // Pripocita litry a ujete km
                pendingLiters += entry.Liters;
                pendingKm += tripKm;

                // Uzavre spotrebu pri plne nadrzi
                if (entry.IsFullTank)
                {
                    consumption = Per100Km(pendingLiters, pendingKm);
                    if (consumption.HasValue)
                    {
                        totalValidLiters += pendingLiters;
                        totalValidKm += pendingKm;
                        lastConsumption = consumption;
                    }

                    pendingLiters = 0m;
                    pendingKm = 0m;
                }
            }

            calculated.Add(new CalculatedFuelEntry(entry, tripKm, consumption));
        }

        // Vrati souhrnne statistiky
        return new FuelStatistics
        {
            AverageConsumption = Per100Km(totalValidLiters, totalValidKm),
            LastConsumption = lastConsumption,
            TotalDistanceKm = totalDistanceKm,
            TotalCost = totalCost,
            AveragePricePerLiter = totalLiters > 0m
                ? Math.Round(totalCost / totalLiters, 2, MidpointRounding.AwayFromZero)
                : null,
            CalculatedEntries = calculated
        };
    }

    // Prepocita spotrebu na 100 km
    private static decimal? Per100Km(decimal liters, decimal km)
    {
        if (km <= 0m || liters <= 0m)
        {
            return null;
        }

        try
        {
            return Math.Round((liters / km) * 100m, 2, MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            return null;
        }
    }
}
