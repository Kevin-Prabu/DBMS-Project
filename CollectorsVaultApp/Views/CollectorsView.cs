using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class CollectorsView : BaseVaultView
{
    private readonly DataGridView _grid;
    private readonly TextBox _nameInput;
    private readonly TextBox _contactInput;
    private int? _selectedId;

    public CollectorsView(DatabaseService db) : base(db)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        _grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_grid);
        _grid.SelectionChanged += (_, _) => OnRowSelected();

        var leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
        leftPanel.Controls.Add(_grid);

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
            WrapContents = false
        };

        var header = new Label
        {
            Text = "PRIVATE COLLECTOR REGISTRY",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        };

        _nameInput = Theme.CreateTextBox(270);
        _contactInput = Theme.CreateTextBox(270);

        stack.Controls.Add(header);
        stack.Controls.Add(Theme.CreateFieldLabel("COLLECTOR / FAMILY OFFICE / MUSEUM"));
        stack.Controls.Add(_nameInput);
        stack.Controls.Add(Theme.CreateFieldLabel("SECURE CONTACT LINE"));
        stack.Controls.Add(_contactInput);

        var btnRow = new FlowLayoutPanel
        {
            Width = 280,
            Height = 86,
            Margin = new Padding(0, 14, 0, 0)
        };

        var btnAdd = Theme.CreateGoldButton("REGISTER", 132);
        btnAdd.Click += (_, _) => AddCollector();

        var btnUpdate = Theme.CreateSlateButton("UPDATE", 132);
        btnUpdate.Click += (_, _) => UpdateCollector();

        var btnDelete = Theme.CreateCrimsonButton("REMOVE", 132);
        btnDelete.Click += (_, _) => DeleteCollector();

        var btnClear = Theme.CreateSlateButton("CLEAR", 132);
        btnClear.Click += (_, _) => ClearForm();

        btnRow.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });
        stack.Controls.Add(btnRow);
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
                "SELECT cd.Customer_ID, cd.Customer_Name, cd.Customer_Contact, " +
                "COUNT(po.Purchase_Order_ID) AS Active_Contracts, COALESCE(SUM(po.Total_Amount), 0.00) AS Committed_Escrow " +
                "FROM Customer_Details cd " +
                "LEFT JOIN Purchase_Order po ON cd.Customer_ID = po.Customer_ID " +
                "GROUP BY cd.Customer_ID, cd.Customer_Name, cd.Customer_Contact " +
                "ORDER BY cd.Customer_ID DESC");
        }
        catch (Exception ex)
        {
            ShowError("Failed to load collectors: " + ex.Message);
        }
    }

    private void OnRowSelected()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Index < 0)
        {
            return;
        }

        DataGridViewRow row = _grid.CurrentRow;
        if (row.Cells["Customer_ID"].Value == null || row.Cells["Customer_ID"].Value == DBNull.Value)
        {
            return;
        }

        _selectedId = Convert.ToInt32(row.Cells["Customer_ID"].Value);
        _nameInput.Text = row.Cells["Customer_Name"].Value?.ToString() ?? string.Empty;
        _contactInput.Text = row.Cells["Customer_Contact"].Value?.ToString() ?? string.Empty;
    }

    private void AddCollector()
    {
        if (string.IsNullOrWhiteSpace(_nameInput.Text))
        {
            ShowError("Collector name is required.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "INSERT INTO Customer_Details (Customer_Name, Customer_Contact) VALUES (@name, @contact)",
                new MySqlParameter("@name", _nameInput.Text.Trim()),
                new MySqlParameter("@contact", _contactInput.Text.Trim()));
            ClearForm();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to register collector: " + ex.Message);
        }
    }

    private void UpdateCollector()
    {
        if (!_selectedId.HasValue)
        {
            ShowError("Select a collector first.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "UPDATE Customer_Details SET Customer_Name=@name, Customer_Contact=@contact WHERE Customer_ID=@id",
                new MySqlParameter("@name", _nameInput.Text.Trim()),
                new MySqlParameter("@contact", _contactInput.Text.Trim()),
                new MySqlParameter("@id", _selectedId.Value));
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to update collector: " + ex.Message);
        }
    }

    private void DeleteCollector()
    {
        if (!_selectedId.HasValue)
        {
            ShowError("Select a collector first.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery("DELETE FROM Customer_Details WHERE Customer_ID=@id",
                new MySqlParameter("@id", _selectedId.Value));
            ClearForm();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Cannot remove collector with existing acquisition contracts: " + ex.Message);
        }
    }

    private void ClearForm()
    {
        _selectedId = null;
        _nameInput.Clear();
        _contactInput.Clear();
    }
}
