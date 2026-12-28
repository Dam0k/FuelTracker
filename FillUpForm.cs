using FuelTracker.Models;

namespace FuelTracker;

// Dialog pro zaznam tankovani
public sealed class FillUpForm : DialogForm
{
    private readonly DateTimePicker _datePicker;
    private readonly NumericUpDown _odometerNumeric;
    private readonly NumericUpDown _litersNumeric;
    private readonly NumericUpDown _pricePerLiterNumeric;
    private readonly NumericUpDown _totalCostNumeric;
    private readonly CheckBox _isFullTankCheckBox;
    private readonly CheckBox _missedPreviousCheckBox;
    private readonly TextBox _stationTextBox;
    private readonly TextBox _notesTextBox;

    private readonly FuelEntry _source;
    // Pojistka proti zacykleni udalosti
    private bool _isUpdating;

    public FuelEntry ResultEntry { get; private set; } = new();

    // Sestavi a predvyplni formular tankovani
    public FillUpForm(FuelEntry source, bool isNew)
        : base(isNew ? "Přidat tankování" : "Upravit tankování", new Size(470, 420))
    {
        _source = source;

        _datePicker = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, MinimumSize = new Size(240, 0) };
        _odometerNumeric = CreateNumeric(9999999m, 0, 10m, thousandsSeparator: true);
        _litersNumeric = CreateNumeric(10000m, 2, 1m);
        _pricePerLiterNumeric = CreateNumeric(10000m, 3, 0.1m);
        _totalCostNumeric = CreateNumeric(1000000m, 2, 10m, thousandsSeparator: true);
        _isFullTankCheckBox = new CheckBox { Text = "Plná nádrž", AutoSize = true };
        _missedPreviousCheckBox = new CheckBox { Text = "Vynechané předchozí tankování", AutoSize = true };
        _stationTextBox = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "např. ORLEN Benzina" };
        _notesTextBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, Height = 56, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Volitelná poznámka..." };

        var checkBoxPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true };
        checkBoxPanel.Controls.AddRange([_isFullTankCheckBox, _missedPreviousCheckBox]);

        AddRow("Datum:", _datePicker);
        AddRow("Stav tachometru (km):", _odometerNumeric);
        AddRow("Množství (l):", _litersNumeric);
        AddRow("Cena za litr (Kč):", _pricePerLiterNumeric);
        AddRow("Celková cena (Kč):", _totalCostNumeric);
        AddRow(null, checkBoxPanel);
        AddRow("Čerpací stanice:", _stationTextBox);
        AddRow("Poznámka:", _notesTextBox);
        AddButtons();

        // Naplni vychozi hodnoty poli
        _datePicker.Value = source.Date < _datePicker.MinDate || source.Date > _datePicker.MaxDate
            ? DateTime.Today
            : source.Date;
        SetClamped(_odometerNumeric, source.OdometerKm);
        SetClamped(_litersNumeric, source.Liters);
        SetClamped(_pricePerLiterNumeric, source.PricePerLiter);
        SetClamped(_totalCostNumeric, source.TotalCost);
        _isFullTankCheckBox.Checked = source.IsFullTank;
        _missedPreviousCheckBox.Checked = source.MissedPreviousFillUp;
        _stationTextBox.Text = source.Station;
        _notesTextBox.Text = source.Notes;

        // Pripoji automaticky prepocet cen
        _litersNumeric.ValueChanged += OnLitersOrPriceChanged;
        _pricePerLiterNumeric.ValueChanged += OnLitersOrPriceChanged;
        _totalCostNumeric.ValueChanged += (_, _) => RunGuarded(RecalculatePricePerLiter);
    }

    // Spusti prepocet bez rekurze
    private void RunGuarded(Action update)
    {
        if (_isUpdating)
        {
            return;
        }

        _isUpdating = true;
        try
        {
            update();
        }
        finally
        {
            _isUpdating = false;
        }
    }

    // Prepocita celkovou cenu nebo cenu/l
    private void OnLitersOrPriceChanged(object? sender, EventArgs e)
    {
        if (sender == _litersNumeric && _pricePerLiterNumeric.Value == 0m && _totalCostNumeric.Value > 0m)
        {
            RunGuarded(RecalculatePricePerLiter);
            return;
        }

        RunGuarded(() => SetClamped(
            _totalCostNumeric,
            Math.Round(_litersNumeric.Value * _pricePerLiterNumeric.Value, 2, MidpointRounding.AwayFromZero)));
    }

    // Dopocita cenu za litr
    private void RecalculatePricePerLiter()
    {
        if (_litersNumeric.Value > 0m)
        {
            SetClamped(
                _pricePerLiterNumeric,
                Math.Round(_totalCostNumeric.Value / _litersNumeric.Value, 3, MidpointRounding.AwayFromZero));
        }
    }

    // Overi vstupy a vytvori zaznam
    protected override bool TrySave()
    {
        if (_odometerNumeric.Value <= 0m)
        {
            return Reject("Stav tachometru musí být větší než 0 km.", _odometerNumeric);
        }

        if (_litersNumeric.Value <= 0m)
        {
            return Reject("Množství paliva musí být větší než 0 litrů.", _litersNumeric);
        }

        ResultEntry = new FuelEntry
        {
            Id = _source.Id,
            VehicleId = _source.VehicleId,
            Date = _datePicker.Value.Date,
            OdometerKm = _odometerNumeric.Value,
            Liters = _litersNumeric.Value,
            PricePerLiter = _pricePerLiterNumeric.Value,
            TotalCost = _totalCostNumeric.Value,
            IsFullTank = _isFullTankCheckBox.Checked,
            MissedPreviousFillUp = _missedPreviousCheckBox.Checked,
            Station = _stationTextBox.Text.Trim(),
            Notes = _notesTextBox.Text.Trim()
        };
        return true;
    }
}
