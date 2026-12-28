namespace FuelTracker;

// Zaklad pro modalni dialogy
public abstract class DialogForm : Form
{
    // Sdileny font pro dialogy
    private static readonly Font DialogFont = new("Segoe UI", 9.5f);

    private readonly TableLayoutPanel _layout;
    private int _nextRow;

    // Nastavi vzhled a mrizku dialogu
    protected DialogForm(string title, Size minimumSize)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = minimumSize;
        Padding = new Padding(16);
        Font = DialogFont;

        _layout = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        Controls.Add(_layout);
    }

    // Prida radek s popiskem
    protected void AddRow(string? labelText, Control control)
    {
        control.Margin = new Padding(0, 4, 0, 4);
        _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        if (labelText is not null)
        {
            _layout.Controls.Add(new Label
            {
                Text = labelText,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 12, 6)
            }, 0, _nextRow);
        }

        _layout.Controls.Add(control, 1, _nextRow++);
    }

    // Prida tlacitka Ulozit a Zrusit
    protected void AddButtons()
    {
        var buttonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0)
        };

        var cancelButton = new Button { Text = "Zrušit", AutoSize = true, MinimumSize = new Size(90, 32), DialogResult = DialogResult.Cancel };
        var saveButton = new Button { Text = "Uložit", AutoSize = true, MinimumSize = new Size(90, 32) };

        saveButton.Click += (_, _) =>
        {
            // Potvrdi rozeditovana cisla pred ulozenim
            ValidateChildren(ValidationConstraints.None);
            CommitNumericInputs(this);
            if (TrySave())
            {
                DialogResult = DialogResult.OK;
            }
        };

        buttonsPanel.Controls.AddRange([cancelButton, saveButton]);
        _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _layout.Controls.Add(buttonsPanel, 0, _nextRow++);
        _layout.SetColumnSpan(buttonsPanel, 2);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    // Overi a ulozi data dialogu
    protected abstract bool TrySave();

    // Zobrazi chybu a vrati fokus
    protected bool Reject(string message, Control focus)
    {
        MessageBox.Show(this, message, "Neplatný údaj", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
        return false;
    }

    // Vytvori ciselne pole
    protected static NumericUpDown CreateNumeric(decimal maximum, int decimalPlaces, decimal increment, bool thousandsSeparator = false) => new()
    {
        Dock = DockStyle.Fill,
        Minimum = 0m,
        Maximum = maximum,
        DecimalPlaces = decimalPlaces,
        Increment = increment,
        ThousandsSeparator = thousandsSeparator
    };

    // Nastavi cislo v povolenem rozsahu
    protected static void SetClamped(NumericUpDown numeric, decimal value) =>
        numeric.Value = Math.Clamp(value, numeric.Minimum, numeric.Maximum);

    // Vynuti potvrzeni ciselnych poli
    private static void CommitNumericInputs(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is NumericUpDown numeric)
            {
                _ = numeric.Value;
            }
            else if (control.HasChildren)
            {
                CommitNumericInputs(control);
            }
        }
    }
}
