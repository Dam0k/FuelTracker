namespace FuelTracker.Models;

// Model zaznamu o tankovani
public class FuelEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public decimal OdometerKm { get; set; }
    public decimal Liters { get; set; }
    public decimal PricePerLiter { get; set; }
    public decimal TotalCost { get; set; }

    // Uzavira vypocet spotreby
    public bool IsFullTank { get; set; } = true;

    // Prerusi rozpracovany usek spotreby
    public bool MissedPreviousFillUp { get; set; }

    public string Station { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}
