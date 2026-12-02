using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class PersonnelView : BaseVaultView
{
    private readonly DataGridView _grid;
    private readonly TextBox _nameInput;
    private readonly TextBox _contactInput;
    private readonly ComboBox _custodianCombo;
    private readonly ComboBox _shiftCombo;
    private readonly ComboBox _clearanceCombo;

    private sealed class CustodianItem
    {
        public int Id { get; init; }
        public string Label { get; init; } = string.Empty;
        public override string ToString() => Label;
    }

    private static readonly string[] Clearances =
    {
        "UL-TL30 Dual-Custody Keyholder",
        "XRF Non-Destructive Assaying",
        "GIA Laser Inscription Forensics",
        "Armed Diplomatic Escort"
    };

    public PersonnelView(DatabaseService db) : base(db)
    {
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
            Text = "CLEARED SECURITY & FORENSIC PERSONNEL",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSmallBold,
            Dock = DockStyle.Top,
            Height = 26
        };

        _grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_grid);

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
            Text = "ENROLL CLEARED OFFICER",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };

        _nameInput = Theme.CreateTextBox(270);
        _contactInput = Theme.CreateTextBox(270);
        _custodianCombo = Theme.CreateComboBox(270);
        _shiftCombo = Theme.CreateComboBox(270);
        _shiftCombo.Items.AddRange(new object[] { "Alpha Day", "Beta Night", "Gamma Swing" });
        _shiftCombo.SelectedIndex = 0;

        _clearanceCombo = Theme.CreateComboBox(270);
        _clearanceCombo.Items.AddRange(Clearances);
        _clearanceCombo.SelectedIndex = 0;

        var btnAdd = Theme.CreateGoldButton("ENROLL & GRANT CLEARANCE", 270);
        btnAdd.Margin = new Padding(0, 14, 0, 0);
        btnAdd.Click += (_, _) => EnrollOfficer();

        stack.Controls.AddRange(new Control[]
        {
            header,
            Theme.CreateFieldLabel("OFFICER / APPRAISER NAME"),
            _nameInput,
            Theme.CreateFieldLabel("ENCRYPTED CONTACT"),
            _contactInput,
            Theme.CreateFieldLabel("SUPERVISING CUSTODIAN"),
            _custodianCombo,
            Theme.CreateFieldLabel("ASSIGNED SHIFT"),
            _shiftCombo,
            Theme.CreateFieldLabel("SECURITY / FORENSIC CLEARANCE"),
            _clearanceCombo,
            btnAdd
        });

        formCard.Controls.Add(stack);
        layout.Controls.Add(leftPanel, 0, 0);
        layout.Controls.Add(formCard, 1, 0);
        Controls.Add(layout);

        RefreshData();
    }

    public override void RefreshData()
    {
        try
        {
            _grid.DataSource = Db.QueryTable(
                "SELECT ed.Employee_ID, ed.Employee_Name, ed.Employee_Contact, fm.Floor_Manager_Name AS Custodian, " +
                "ed.Work_Shift, COALESCE(GROUP_CONCAT(es.Specialization SEPARATOR ', '), 'Unassigned') AS Clearances " +
                "FROM Employee_Details ed " +
                "INNER JOIN Floor_Manager fm ON ed.Floor_Manager_ID = fm.Floor_Manager_ID " +
                "LEFT JOIN Employee_Specialization es ON ed.Employee_ID = es.Employee_ID " +
                "GROUP BY ed.Employee_ID, ed.Employee_Name, ed.Employee_Contact, fm.Floor_Manager_Name, ed.Work_Shift " +
                "ORDER BY ed.Employee_ID DESC");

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
            ShowError("Failed to load cleared personnel: " + ex.Message);
        }
    }

    private void EnrollOfficer()
    {
        if (string.IsNullOrWhiteSpace(_nameInput.Text) || _custodianCombo.SelectedItem is not CustodianItem cust)
        {
            ShowError("Officer name and supervising custodian are required.");
            return;
        }

        string clearance = _clearanceCombo.SelectedItem?.ToString() ?? Clearances[0];

        try
        {
            Db.ExecuteTransaction((conn, tx) =>
            {
                using var cmdEmp = new MySqlCommand(
                    "INSERT INTO Employee_Details (Employee_Name, Employee_Contact, Floor_Manager_ID, Work_Shift) " +
                    "VALUES (@n, @c, @fm, @sh); SELECT LAST_INSERT_ID();",
                    conn,
                    tx);
                cmdEmp.Parameters.AddWithValue("@n", _nameInput.Text.Trim());
                cmdEmp.Parameters.AddWithValue("@c", _contactInput.Text.Trim());
                cmdEmp.Parameters.AddWithValue("@fm", cust.Id);
                cmdEmp.Parameters.AddWithValue("@sh", _shiftCombo.SelectedItem?.ToString() ?? "Alpha Day");
                long empId = Convert.ToInt64(cmdEmp.ExecuteScalar());

                using var cmdSpec = new MySqlCommand(
                    "INSERT INTO Employee_Specialization (Employee_ID, Specialization) VALUES (@eid, @spec)",
                    conn,
                    tx);
                cmdSpec.Parameters.AddWithValue("@eid", empId);
                cmdSpec.Parameters.AddWithValue("@spec", clearance);
                cmdSpec.ExecuteNonQuery();
            });

            _nameInput.Clear();
            _contactInput.Clear();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to enroll officer: " + ex.Message);
        }
    }
}
