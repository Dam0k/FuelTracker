using FuelTracker.Models;

namespace FuelTracker;

// Dialog pro pridani vozidla
public sealed class VehicleForm : DialogForm
{
    private readonly TextBox _nameTextBox;
    private readonly TextBox _makeModelTextBox;
    private readonly ComboBox _fuelTypeComboBox;
    private readonly NumericUpDown _initialOdometerNumeric;

    public Vehicle CreatedVehicle { get; private set; } = new();

    // Vytvori pole formulare vozidla
    public VehicleForm() : base("Přidat vozidlo", new Size(420, 260))
    {
        _nameTextBox = new TextBox { Dock = DockStyle.Fill, MinimumSize = new Size(220, 0), PlaceholderText = "např. Škoda Octavia" };
        _makeModelTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "např. 1.4 TSI" };
        _fuelTypeComboBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        _fuelTypeComboBox.Items.AddRange(["Benzín", "Nafta", "LPG", "Hybrid"]);
        _fuelTypeComboBox.SelectedIndex = 0;
        _initialOdometerNumeric = CreateNumeric(9999999m, 0, 100m, thousandsSeparator: true);

        AddRow("Název vozidla:", _nameTextBox);
        AddRow("Značka a model:", _makeModelTextBox);
        AddRow("Typ paliva:", _fuelTypeComboBox);
        AddRow("Počáteční tachometr (km):", _initialOdometerNumeric);
        AddButtons();
    }

    // Overi nazev a vytvori vozidlo
    protected override bool TrySave()
    {
        string name = _nameTextBox.Text.Trim();
        if (name.Length == 0)
        {
            return Reject("Zadejte prosím název vozidla.", _nameTextBox);
        }

        CreatedVehicle = new Vehicle
        {
            Name = name,
            MakeModel = _makeModelTextBox.Text.Trim(),
            FuelType = _fuelTypeComboBox.SelectedItem?.ToString() ?? "Benzín",
            InitialOdometer = _initialOdometerNumeric.Value
        };
        return true;
    }
}
