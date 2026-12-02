using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class ShiftThreatLogsView : BaseVaultView
{
    private readonly Action _onShiftUpdated;
    private readonly DataGridView _grid;
    private readonly ComboBox _custodianCombo;
    private readonly DateTimePicker _datePicker;
    private readonly ComboBox _shiftCombo;
    private readonly TextBox _workingInput;
    private readonly TextBox _ptoInput;
    private readonly TextBox _absentInput;
    private readonly TextBox _salesInput;

    private sealed class CustodianItem
    {
        public int Id { get; init; }
        public string Label { get; init; } = string.Empty;
        public override string ToString() => Label;
    }

    public ShiftThreatLogsView(DatabaseService db, Action onShiftUpdated) : base(db)
    {
        _onShiftUpdated = onShiftUpdated;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        var leftPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgCard, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 0) };
        var lblGrid = new Label
        {
            Text = "LIVE SECURITY THREAT MONITOR (v_Security_Threat_Monitor)",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSmallBold,
            Dock = DockStyle.Top,
            Height = 26
        };

        _grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_grid);
        _grid.CellFormatting += OnCellFormatting;

        leftPanel.Controls.Add(_grid);
        leftPanel.Controls.Add(lblGrid);

        var formCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgCard,
            Padding = new Padding(16)
        };

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        var header = new Label
        {
            Text = "LOG SHIFT PERIMETER HANDOVER",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };

        _custodianCombo = Theme.CreateComboBox(270);
        _datePicker = new DateTimePicker
        {
            Width = 270,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today
        };
        _shiftCombo = Theme.CreateComboBox(270);
        _shiftCombo.Items.AddRange(new object[] { "Alpha Day", "Beta Night", "Gamma Swing" });
        _shiftCombo.SelectedIndex = 0;

        _workingInput = Theme.CreateTextBox(270);
        _workingInput.Text = "8";
        _ptoInput = Theme.CreateTextBox(270);
        _ptoInput.Text = "0";
        _absentInput = Theme.CreateTextBox(270);
        _absentInput.Text = "0";
        _salesInput = Theme.CreateTextBox(270);
        _salesInput.Text = "1500000";

        var btnLog = Theme.CreateGoldButton("RECORD SHIFT LOG", 270);
        btnLog.Margin = new Padding(0, 14, 0, 0);
        btnLog.Click += (_, _) => RecordShift();

        stack.Controls.AddRange(new Control[]
        {
            header,
            Theme.CreateFieldLabel("VAULT CUSTODIAN"),
            _custodianCombo,
            Theme.CreateFieldLabel("WORK DATE"),
            _datePicker,
            Theme.CreateFieldLabel("SHIFT"),
            _shiftCombo,
            Theme.CreateFieldLabel("GUARDS ON DUTY"),
            _workingInput,
            Theme.CreateFieldLabel("APPROVED PTO"),
            _ptoInput,
            Theme.CreateFieldLabel("UNEXCUSED ABSENCES (TRIGGERS RED ALERT)"),
            _absentInput,
            Theme.CreateFieldLabel("SHIFT MOVEMENT VALUE (USD)"),
            _salesInput,
            btnLog
        });

        formCard.Controls.Add(stack);
        layout.Controls.Add(leftPanel, 0, 0);
        layout.Controls.Add(formCard, 1, 0);
        Controls.Add(layout);

        RefreshData();
    }

    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_grid.Columns[e.ColumnIndex].Name == "Threat_Status" && e.Value != null)
        {
            string status = e.Value.ToString() ?? string.Empty;
            if (status.StartsWith("RED", StringComparison.Ordinal))
            {
                e.CellStyle!.BackColor = Theme.CrimsonDark;
                e.CellStyle.ForeColor = Theme.CrimsonAlert;
            }
            else if (status.StartsWith("AMBER", StringComparison.Ordinal))
            {
                e.CellStyle!.BackColor = ColorTranslator.FromHtml("#451a03");
                e.CellStyle.ForeColor = Theme.GoldAccent;
            }
            else
            {
                e.CellStyle!.BackColor = Theme.EmeraldDark;
                e.CellStyle.ForeColor = Theme.EmeraldNominal;
            }
        }
    }

    public override void RefreshData()
    {
        try
        {
            _grid.DataSource = Db.QueryTable(
                "SELECT Shift_Log_ID, Regional_Director, Vault_Custodian, Work_Date, Work_Shift, " +
                "Employees_Working, Employee_PTO, Employee_Absent, Total_Sales, Threat_Status " +
                "FROM v_Security_Threat_Monitor ORDER BY Shift_Log_ID DESC");

            _custodianCombo.Items.Clear();
            DataTable custs = Db.QueryTable("SELECT Floor_Manager_ID, Floor_Manager_Name FROM Floor_Manager ORDER BY Floor_Manager_Name");
            foreach (DataRow r in custs.Rows)
            {
                _custodianCombo.Items.Add(new CustodianItem
                {
                    Id = Convert.ToInt32(r["Floor_Manager_ID"]),
                    Label = $"{r["Floor_Manager_ID"]} - {r["Floor_Manager_Name"]}"
                });
            }
            if (_custodianCombo.Items.Count > 0)
            {
                _custodianCombo.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            ShowError("Failed to load shift threat logs: " + ex.Message);
        }
    }

    private void RecordShift()
    {
        if (_custodianCombo.SelectedItem is not CustodianItem cust ||
            !int.TryParse(_workingInput.Text, out int working) ||
            !int.TryParse(_ptoInput.Text, out int pto) ||
            !int.TryParse(_absentInput.Text, out int absent) ||
            !decimal.TryParse(_salesInput.Text, out decimal sales))
        {
            ShowError("Enter valid numeric values for all shift fields.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "INSERT INTO Daily_Shift_Log (Floor_Manager_ID, Work_Date, Work_Shift, Employees_Working, Employee_PTO, Employee_Absent, Total_Sales) " +
                "VALUES (@fm, @dt, @sh, @w, @p, @a, @s)",
                new MySqlParameter("@fm", cust.Id),
                new MySqlParameter("@dt", _datePicker.Value.Date),
                new MySqlParameter("@sh", _shiftCombo.SelectedItem?.ToString() ?? "Alpha Day"),
                new MySqlParameter("@w", working),
                new MySqlParameter("@p", pto),
                new MySqlParameter("@a", absent),
                new MySqlParameter("@s", sales));

            RefreshData();
            _onShiftUpdated();
        }
        catch (Exception ex)
        {
            ShowError("Failed to log shift: " + ex.Message);
        }
    }
}
