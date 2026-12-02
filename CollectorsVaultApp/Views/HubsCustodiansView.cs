using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class HubsCustodiansView : BaseVaultView
{
    private readonly DataGridView _hubsGrid;
    private readonly DataGridView _custodiansGrid;
    private readonly TextBox _dirNameInput;
    private readonly TextBox _dirContactInput;
    private readonly TextBox _dirStoresInput;
    private readonly TextBox _dirEmpInput;
    private readonly TextBox _custNameInput;
    private readonly TextBox _custPhoneInput;
    private readonly ComboBox _hubCombo;

    private sealed class HubItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public override string ToString() => Name;
    }

    public HubsCustodiansView(DatabaseService db) : base(db)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        var leftSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(0, 0, 12, 0)
        };
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        _hubsGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_hubsGrid);

        _custodiansGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_custodiansGrid);

        leftSplit.Controls.Add(WrapGrid("NATIONAL VAULT HUBS & REGIONAL DIRECTORS", _hubsGrid), 0, 0);
        leftSplit.Controls.Add(WrapGrid("EN 1300 DUAL-CUSTODY VAULT CUSTODIANS", _custodiansGrid), 0, 1);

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

        var lblDir = new Label
        {
            Text = "ADD REGIONAL DIRECTOR",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };

        _dirNameInput = Theme.CreateTextBox(270);
        _dirContactInput = Theme.CreateTextBox(270);
        _dirStoresInput = Theme.CreateTextBox(270);
        _dirStoresInput.Text = "1";
        _dirEmpInput = Theme.CreateTextBox(270);
        _dirEmpInput.Text = "10";

        var btnAddDir = Theme.CreateGoldButton("REGISTER DIRECTOR", 270);
        btnAddDir.Margin = new Padding(0, 10, 0, 18);
        btnAddDir.Click += (_, _) => AddDirector();

        var lblCust = new Label
        {
            Text = "ASSIGN VAULT CUSTODIAN",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 8)
        };

        _custNameInput = Theme.CreateTextBox(270);
        _custPhoneInput = Theme.CreateTextBox(270);
        _hubCombo = Theme.CreateComboBox(270);

        var btnAddCust = Theme.CreateSlateButton("ASSIGN CUSTODIAN", 270);
        btnAddCust.Margin = new Padding(0, 10, 0, 0);
        btnAddCust.Click += (_, _) => AddCustodian();

        stack.Controls.AddRange(new Control[]
        {
            lblDir,
            Theme.CreateFieldLabel("DIRECTOR NAME & HUB"),
            _dirNameInput,
            Theme.CreateFieldLabel("DIRECT CONTACT"),
            _dirContactInput,
            Theme.CreateFieldLabel("ASSIGNED VAULT HUBS"),
            _dirStoresInput,
            Theme.CreateFieldLabel("CLEARED STAFF COUNT"),
            _dirEmpInput,
            btnAddDir,
            lblCust,
            Theme.CreateFieldLabel("CUSTODIAN NAME"),
            _custNameInput,
            Theme.CreateFieldLabel("CUSTODIAN HOTLINE"),
            _custPhoneInput,
            Theme.CreateFieldLabel("REGIONAL DIRECTOR HUB"),
            _hubCombo,
            btnAddCust
        });

        formCard.Controls.Add(stack);
        layout.Controls.Add(leftSplit, 0, 0);
        layout.Controls.Add(formCard, 1, 0);
        Controls.Add(layout);

        RefreshData();
    }

    private static Panel WrapGrid(string title, DataGridView grid)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgCard, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 10) };
        var lbl = new Label { Text = title, ForeColor = Theme.GoldLight, Font = Theme.FontSmallBold, Dock = DockStyle.Top, Height = 24 };
        p.Controls.Add(grid);
        p.Controls.Add(lbl);
        return p;
    }

    public override void RefreshData()
    {
        try
        {
            _hubsGrid.DataSource = Db.QueryTable(
                "SELECT Manager_ID, Manager_Name, Manager_Contact, Assigned_Stores, Total_Employee " +
                "FROM District_Manager ORDER BY Manager_ID");

            _custodiansGrid.DataSource = Db.QueryTable(
                "SELECT fm.Floor_Manager_ID, fm.Floor_Manager_Name, fm.Floor_Manager_Number, dm.Manager_Name AS Regional_Hub " +
                "FROM Floor_Manager fm INNER JOIN District_Manager dm ON fm.Manager_ID = dm.Manager_ID " +
                "ORDER BY fm.Floor_Manager_ID");

            _hubCombo.Items.Clear();
            DataTable hubs = Db.QueryTable("SELECT Manager_ID, Manager_Name FROM District_Manager ORDER BY Manager_Name");
            foreach (DataRow r in hubs.Rows)
            {
                _hubCombo.Items.Add(new HubItem
                {
                    Id = Convert.ToInt32(r["Manager_ID"]),
                    Name = $"{r["Manager_ID"]} - {r["Manager_Name"]}"
                });
            }
            if (_hubCombo.Items.Count > 0)
            {
                _hubCombo.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            ShowError("Failed to load hubs and custodians: " + ex.Message);
        }
    }

    private void AddDirector()
    {
        if (string.IsNullOrWhiteSpace(_dirNameInput.Text) ||
            !int.TryParse(_dirStoresInput.Text, out int stores) ||
            !int.TryParse(_dirEmpInput.Text, out int emp))
        {
            ShowError("Enter valid director name, hub count, and staff count.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "INSERT INTO District_Manager (Manager_Name, Manager_Contact, Assigned_Stores, Total_Employee) " +
                "VALUES (@n, @c, @s, @e)",
                new MySqlParameter("@n", _dirNameInput.Text.Trim()),
                new MySqlParameter("@c", _dirContactInput.Text.Trim()),
                new MySqlParameter("@s", stores),
                new MySqlParameter("@e", emp));
            _dirNameInput.Clear();
            _dirContactInput.Clear();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to add regional director: " + ex.Message);
        }
    }

    private void AddCustodian()
    {
        if (string.IsNullOrWhiteSpace(_custNameInput.Text) || _hubCombo.SelectedItem is not HubItem hub)
        {
            ShowError("Enter custodian name and select a regional hub.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "INSERT INTO Floor_Manager (Floor_Manager_Name, Floor_Manager_Number, Manager_ID) VALUES (@n, @p, @m)",
                new MySqlParameter("@n", _custNameInput.Text.Trim()),
                new MySqlParameter("@p", _custPhoneInput.Text.Trim()),
                new MySqlParameter("@m", hub.Id));
            _custNameInput.Clear();
            _custPhoneInput.Clear();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to assign vault custodian: " + ex.Message);
        }
    }
}
