using System.Globalization;
using FuelTracker.Models;
using FuelTracker.Services;

namespace FuelTracker;

// Hlavni okno aplikace
public sealed class Form1 : Form
{
    private static readonly CultureInfo CsCulture = CultureInfo.GetCultureInfo("cs-CZ");
    private static readonly Font UiFont = new("Segoe UI", 9.5f);
    private static readonly Font UiBoldFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    private static readonly Font CardTitleFont = new("Segoe UI", 9f);
    private static readonly Font CardValueFont = new("Segoe UI", 13f, FontStyle.Bold);

    private readonly DataStore _dataStore;
    private FuelData _data = new();
    private FuelStatistics _currentStatistics = new();
    // Potlaci prekresleni pri zmene seznamu
    private bool _isBindingVehicles;

    private readonly ComboBox _vehicleComboBox;
    private readonly Label _avgConsumptionValueLabel;
    private readonly Label _lastConsumptionValueLabel;
    private readonly Label _totalDistanceValueLabel;
    private readonly Label _totalCostValueLabel;
    private readonly Label _avgPriceValueLabel;
    private readonly DataGridView _entriesGrid;

    // Spusti okno s vychozim ulozistem
    public Form1() : this(new DataStore())
    {
    }

    // Sestavi rozvrzeni hlavniho okna
    public Form1(DataStore dataStore)
    {
        _dataStore = dataStore ?? new DataStore();
        Text = "FuelTracker – Evidence spotřeby paliva";
        MinimumSize = new Size(980, 640);
        Size = new Size(1220, 780);
        StartPosition = FormStartPosition.CenterScreen;
        Font = UiFont;
        BackColor = Color.FromArgb(248, 250, 252);

        var rootLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        (_vehicleComboBox, FlowLayoutPanel topBar) = BuildTopBar();
        TableLayoutPanel summaryPanel = BuildSummaryPanel(
            out _avgConsumptionValueLabel,
            out _lastConsumptionValueLabel,
            out _totalDistanceValueLabel,
            out _totalCostValueLabel,
            out _avgPriceValueLabel);
        _entriesGrid = BuildEntriesGrid();

        rootLayout.Controls.Add(topBar, 0, 0);
        rootLayout.Controls.Add(summaryPanel, 0, 1);
        rootLayout.Controls.Add(_entriesGrid, 0, 2);
        Controls.Add(rootLayout);

        Load += OnFormLoad;
    }

    // Vytvori horni listu s tlacitky
    private (ComboBox VehicleCombo, FlowLayoutPanel Bar) BuildTopBar()
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 10) };
        var label = new Label { Text = "Vozidlo:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 6, 6), Font = UiBoldFont };
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, Margin = new Padding(0, 4, 14, 4), DisplayMember = nameof(Vehicle.Name) };
        combo.SelectedIndexChanged += (_, _) =>
        {
            if (!_isBindingVehicles)
            {
                RefreshView();
            }
        };

        bar.Controls.AddRange(
        [
            label,
            combo,
            CreateToolbarButton("+ Přidat vozidlo", OnAddVehicleClick),
            CreateToolbarButton("Smazat vozidlo", OnDeleteVehicleClick),
            CreateToolbarButton("+ Přidat tankování", OnAddFillUpClick),
            CreateToolbarButton("Upravit", (_, _) => EditSelectedEntry()),
            CreateToolbarButton("Smazat", OnDeleteFillUpClick),
            CreateToolbarButton("Exportovat CSV", OnExportCsvClick)
        ]);

        return (combo, bar);
    }

    // Vytvori panel souhrnnych karet
    private static TableLayoutPanel BuildSummaryPanel(
        out Label avgConsumption,
        out Label lastConsumption,
        out Label totalDistance,
        out Label totalCost,
        out Label avgPrice)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 5, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
        for (int i = 0; i < 5; i++)
        {
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        }
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        panel.Controls.Add(CreateSummaryCard("Průměrná spotřeba", out avgConsumption), 0, 0);
        panel.Controls.Add(CreateSummaryCard("Poslední spotřeba", out lastConsumption), 1, 0);
        panel.Controls.Add(CreateSummaryCard("Celková vzdálenost", out totalDistance), 2, 0);
        panel.Controls.Add(CreateSummaryCard("Celkové náklady", out totalCost), 3, 0);
        panel.Controls.Add(CreateSummaryCard("Průměrná cena/l", out avgPrice), 4, 0);
        return panel;
    }

    // Vytvori tabulku zaznamu tankovani
    private DataGridView BuildEntriesGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252) }
        };

        (string Header, float Weight, DataGridViewContentAlignment Align)[] columns =
        [
            ("Datum", 78, DataGridViewContentAlignment.MiddleLeft),
            ("Tachometr (km)", 90, DataGridViewContentAlignment.MiddleRight),
            ("Trasa (km)", 76, DataGridViewContentAlignment.MiddleRight),
            ("Litry", 64, DataGridViewContentAlignment.MiddleRight),
            ("Cena/l (Kč)", 76, DataGridViewContentAlignment.MiddleRight),
            ("Celkem (Kč)", 86, DataGridViewContentAlignment.MiddleRight),
            ("Spotřeba (l/100 km)", 112, DataGridViewContentAlignment.MiddleRight),
            ("Plná nádrž", 72, DataGridViewContentAlignment.MiddleCenter),
            ("Čerpací stanice", 125, DataGridViewContentAlignment.MiddleLeft),
            ("Poznámka", 150, DataGridViewContentAlignment.MiddleLeft)
        ];

        foreach ((string header, float weight, DataGridViewContentAlignment align) in columns)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                FillWeight = weight,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = align }
            });
        }

        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditSelectedEntry();
            }
        };

        return grid;
    }

    // Vytvori tlacitko horni listy
    private static Button CreateToolbarButton(string text, EventHandler onClick)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(0, 32), Padding = new Padding(8, 2, 8, 2), Margin = new Padding(0, 2, 6, 2) };
        button.Click += onClick;
        return button;
    }

    // Vytvori jednu souhrnnou kartu
    private static GroupBox CreateSummaryCard(string title, out Label valueLabel)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            Height = 76,
            Margin = new Padding(0, 0, 8, 0),
            Padding = new Padding(10, 6, 10, 8),
            BackColor = Color.White,
            Font = CardTitleFont
        };

        valueLabel = new Label
        {
            Text = "-",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = CardValueFont,
            ForeColor = Color.FromArgb(15, 23, 42)
        };

        group.Controls.Add(valueLabel);
        return group;
    }

    // Nacte data pri startu okna
    private void OnFormLoad(object? sender, EventArgs e)
    {
        _data = _dataStore.Load();
        BindVehicles();

        if (_dataStore.BackupPath is not null)
        {
            MessageBox.Show(
                this,
                $"Datový soubor byl poškozený a nepodařilo se jej načíst. Jeho záloha byla uložena do:\n{_dataStore.BackupPath}",
                "Chyba načtení dat",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    // Naplni seznam vozidel v ComboBoxu
    private void BindVehicles(Vehicle? select = null)
    {
        _isBindingVehicles = true;
        try
        {
            _vehicleComboBox.DataSource = null;
            if (_data.Vehicles.Count == 0)
            {
                _vehicleComboBox.Items.Clear();
            }
            else
            {
                _vehicleComboBox.DisplayMember = nameof(Vehicle.Name);
                _vehicleComboBox.DataSource = _data.Vehicles.ToList();
                if (select is not null)
                {
                    _vehicleComboBox.SelectedItem = select;
                }
            }
        }
        finally
        {
            _isBindingVehicles = false;
        }

        RefreshView();
    }

    // Vrati aktualne vybrane vozidlo
    private Vehicle? GetSelectedVehicle() => _vehicleComboBox.SelectedItem as Vehicle;

    // Vrati oznaceny radek v tabulce
    private FuelEntry? GetSelectedEntry() =>
        _entriesGrid.SelectedRows.Count == 0 ? null : _entriesGrid.SelectedRows[0].Tag as FuelEntry;

    // Zobrazi informacni hlasku
    private void ShowInfo(string text, string caption) =>
        MessageBox.Show(this, text, caption, MessageBoxButtons.OK, MessageBoxIcon.Information);

    // Zobrazi potvrzovaci dotaz
    private bool Confirm(string text, string caption, MessageBoxIcon icon = MessageBoxIcon.Question, MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1) =>
        MessageBox.Show(this, text, caption, MessageBoxButtons.YesNo, icon, defaultButton) == DialogResult.Yes;

    // Naformatuje cislo nebo pomlcku
    private static string FormatOrDash(decimal? value, string suffix = "") =>
        value.HasValue ? value.Value.ToString("N2", CsCulture) + suffix : "-";

    // Ulozi data na disk
    private void SaveData()
    {
        try
        {
            _dataStore.Save(_data);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Data se nepodařilo uložit: {ex.Message}", "Chyba ukládání", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Prepocita karty a prekresli tabulku
    private void RefreshView()
    {
        _currentStatistics = FuelCalculator.Calculate(GetSelectedVehicle(), _data.FuelEntries);

        _avgConsumptionValueLabel.Text = FormatOrDash(_currentStatistics.AverageConsumption, " l/100 km");
        _lastConsumptionValueLabel.Text = FormatOrDash(_currentStatistics.LastConsumption, " l/100 km");
        _totalDistanceValueLabel.Text = $"{_currentStatistics.TotalDistanceKm.ToString("N0", CsCulture)} km";
        _totalCostValueLabel.Text = $"{_currentStatistics.TotalCost.ToString("N2", CsCulture)} Kč";
        _avgPriceValueLabel.Text = FormatOrDash(_currentStatistics.AveragePricePerLiter, " Kč");

        // Davkove vlozi radky od nejnovejsiho
        _entriesGrid.SuspendLayout();
        try
        {
            _entriesGrid.Rows.Clear();

            IReadOnlyList<CalculatedFuelEntry> entries = _currentStatistics.CalculatedEntries;
            if (entries.Count == 0)
            {
                return;
            }

            var rows = new DataGridViewRow[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                CalculatedFuelEntry item = entries[entries.Count - 1 - i];
                FuelEntry e = item.Entry;

                var row = new DataGridViewRow();
                row.CreateCells(
                    _entriesGrid,
                    e.Date.ToString("dd.MM.yyyy", CsCulture),
                    e.OdometerKm.ToString("N0", CsCulture),
                    item.TripKm.ToString("N0", CsCulture),
                    e.Liters.ToString("N2", CsCulture),
                    e.PricePerLiter.ToString("N3", CsCulture),
                    e.TotalCost.ToString("N2", CsCulture),
                    FormatOrDash(item.ConsumptionLPer100Km),
                    e.IsFullTank ? "Ano" : "Ne",
                    e.Station,
                    e.Notes);
                row.Tag = e;
                rows[i] = row;
            }

            _entriesGrid.Rows.AddRange(rows);
        }
        finally
        {
            _entriesGrid.ResumeLayout();
        }
    }

    // Prida nove vozidlo pres dialog
    private void OnAddVehicleClick(object? sender, EventArgs e)
    {
        using var dialog = new VehicleForm();
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _data.Vehicles.Add(dialog.CreatedVehicle);
            SaveData();
            BindVehicles(dialog.CreatedVehicle);
        }
    }

    // Smaze vybrane vozidlo i zaznamy
    private void OnDeleteVehicleClick(object? sender, EventArgs e)
    {
        Vehicle? vehicle = GetSelectedVehicle();
        if (vehicle is null)
        {
            ShowInfo("Není vybráno žádné vozidlo ke smazání.", "Žádný výběr");
            return;
        }

        int entryCount = _data.FuelEntries.Count(x => x.VehicleId == vehicle.Id);
        if (Confirm(
            $"Opravdu chcete smazat vozidlo \"{vehicle.Name}\" včetně všech jeho záznamů o tankování ({entryCount})?",
            "Potvrzení smazání vozidla",
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2))
        {
            _data.FuelEntries.RemoveAll(x => x.VehicleId == vehicle.Id);
            _data.Vehicles.RemoveAll(x => x.Id == vehicle.Id);
            SaveData();
            BindVehicles();
        }
    }

    // Prida novy zaznam tankovani
    private void OnAddFillUpClick(object? sender, EventArgs e)
    {
        Vehicle? vehicle = GetSelectedVehicle();
        if (vehicle is null)
        {
            ShowInfo("Nejprve prosím přidejte vozidlo.", "Chybí vozidlo");
            return;
        }

        decimal lastOdometer = _data.FuelEntries
            .Where(x => x.VehicleId == vehicle.Id)
            .Select(x => x.OdometerKm)
            .DefaultIfEmpty(vehicle.InitialOdometer)
            .Max();

        decimal suggestedOdometer = lastOdometer >= 9999599m ? 9999999m : lastOdometer + 400m;
        var template = new FuelEntry { VehicleId = vehicle.Id, OdometerKm = suggestedOdometer };

        using var dialog = new FillUpForm(template, isNew: true);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _data.FuelEntries.Add(dialog.ResultEntry);
            SaveData();
            RefreshView();
        }
    }

    // Upravi vybrany zaznam tankovani
    private void EditSelectedEntry()
    {
        FuelEntry? selected = GetSelectedEntry();
        if (selected is null)
        {
            ShowInfo("Vyberte prosím záznam, který chcete upravit.", "Žádný výběr");
            return;
        }

        using var dialog = new FillUpForm(selected, isNew: false);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            int idx = _data.FuelEntries.FindIndex(x => x.Id == selected.Id);
            if (idx >= 0)
            {
                _data.FuelEntries[idx] = dialog.ResultEntry;
                SaveData();
                RefreshView();
            }
        }
    }

    // Smaze vybrany zaznam tankovani
    private void OnDeleteFillUpClick(object? sender, EventArgs e)
    {
        FuelEntry? selected = GetSelectedEntry();
        if (selected is null)
        {
            ShowInfo("Vyberte prosím záznam, který chcete smazat.", "Žádný výběr");
            return;
        }

        if (Confirm(
            $"Opravdu chcete smazat záznam ze dne {selected.Date.ToString("dd.MM.yyyy", CsCulture)} ({selected.OdometerKm.ToString("N0", CsCulture)} km)?",
            "Potvrzení smazání"))
        {
            _data.FuelEntries.RemoveAll(x => x.Id == selected.Id);
            SaveData();
            RefreshView();
        }
    }

    // Exportuje zaznamy vozidla do CSV
    private void OnExportCsvClick(object? sender, EventArgs e)
    {
        Vehicle? vehicle = GetSelectedVehicle();
        if (vehicle is null)
        {
            ShowInfo("Není vybráno žádné vozidlo.", "Export CSV");
            return;
        }

        char[] invalidChars = Path.GetInvalidFileNameChars();
        string safeName = string.Concat(vehicle.Name.Select(c => invalidChars.Contains(c) ? '_' : c));
        if (safeName.Length > 80)
        {
            safeName = safeName[..80];
        }

        using var saveDialog = new SaveFileDialog
        {
            Title = "Exportovat záznamy do CSV",
            Filter = "CSV soubory (*.csv)|*.csv|Všechny soubory (*.*)|*.*",
            DefaultExt = "csv",
            FileName = $"spotreba_{safeName}_{DateTime.Today:yyyyMMdd}.csv"
        };

        if (saveDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            CsvExporter.Export(saveDialog.FileName, _currentStatistics.CalculatedEntries.Reverse());
            ShowInfo("Export do CSV byl úspěšně dokončen.", "Export CSV");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Export se nezdařil: {ex.Message}", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
