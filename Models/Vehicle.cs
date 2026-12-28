namespace FuelTracker.Models;

// Model vozidla
public class Vehicle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string MakeModel { get; set; } = string.Empty;
    public string FuelType { get; set; } = "Benzín";

    // Pocatecni stav tachometru
    public decimal InitialOdometer { get; set; }
}
