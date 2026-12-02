using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class VaultCollectionView : BaseVaultView
{
    private readonly Func<string, bool> _ensureCustodianPin;
    private readonly DataGridView _grid;
    private readonly ComboBox _filterStatus;
    private readonly TextBox _searchInput;
    private readonly TextBox _nameInput;
    private readonly TextBox _categoryInput;
    private readonly ComboBox _statusInput;
    private readonly TextBox _priceInput;
    private readonly TextBox _metalInput;
    private readonly TextBox _weightInput;
    private int? _selectedId;
    private string _originalStatus = string.Empty;
    private decimal _originalWeight;

    private static readonly string[] CustodyStates =
    {
        "In Geneva Vault",
        "In Mumbai Vault",
        "In London Vault",
        "In NY Vault",
        "Private Viewing",
        "Armored Transit",
        "Allocated - Escrow Locked"
    };

    public VaultCollectionView(DatabaseService db, Func<string, bool> ensureCustodianPin) : base(db)
    {
        _ensureCustodianPin = ensureCustodianPin;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        var leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _searchInput = Theme.CreateTextBox(210);
        _searchInput.PlaceholderText = "Search piece or metal...";
        _filterStatus = Theme.CreateComboBox(190);
        _filterStatus.Items.Add("ALL CUSTODY STATES");
        _filterStatus.Items.AddRange(CustodyStates);
        _filterStatus.SelectedIndex = 0;

        var btnFilter = Theme.CreateSlateButton("FILTER", 90);
        btnFilter.Click += (_, _) => RefreshData();

        filterBar.Controls.Add(_searchInput);
        filterBar.Controls.Add(_filterStatus);
        filterBar.Controls.Add(btnFilter);

        _grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_grid);
        _grid.SelectionChanged += (_, _) => OnRowSelected();

        leftPanel.Controls.Add(_grid);
        leftPanel.Controls.Add(filterBar);

        var formCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgCard,
            Padding = new Padding(16)
        };

        var formStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        var header = new Label
        {
            Text = "PIECE PROVENANCE & CUSTODY",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };

        _nameInput = Theme.CreateTextBox(270);
        _categoryInput = Theme.CreateTextBox(270);
        _statusInput = Theme.CreateComboBox(270);
        _statusInput.Items.AddRange(CustodyStates);
        _statusInput.SelectedIndex = 0;
        _priceInput = Theme.CreateTextBox(270);
        _metalInput = Theme.CreateTextBox(270);
        _weightInput = Theme.CreateTextBox(270);

        formStack.Controls.Add(header);
        formStack.Controls.Add(Theme.CreateFieldLabel("PIECE NAME"));
        formStack.Controls.Add(_nameInput);
        formStack.Controls.Add(Theme.CreateFieldLabel("CATEGORY"));
        formStack.Controls.Add(_categoryInput);
        formStack.Controls.Add(Theme.CreateFieldLabel("CUSTODY STATUS (PIN-GATED EDIT)"));
        formStack.Controls.Add(_statusInput);
        formStack.Controls.Add(Theme.CreateFieldLabel("VALUATION (USD)"));
        formStack.Controls.Add(_priceInput);
        formStack.Controls.Add(Theme.CreateFieldLabel("METAL TYPE"));
        formStack.Controls.Add(_metalInput);
        formStack.Controls.Add(Theme.CreateFieldLabel("WEIGHT IN GRAMS (PIN-GATED EDIT)"));
        formStack.Controls.Add(_weightInput);

        var btnRow = new FlowLayoutPanel
        {
            Width = 280,
            Height = 86,
            Margin = new Padding(0, 14, 0, 0)
        };

        var btnAdd = Theme.CreateGoldButton("ADD PIECE", 132);
        btnAdd.Click += (_, _) => AddPiece();

        var btnUpdate = Theme.CreateSlateButton("UPDATE PIECE", 132);
        btnUpdate.Click += (_, _) => UpdatePiece();

        var btnDelete = Theme.CreateCrimsonButton("RETIRE PIECE", 132);
        btnDelete.Click += (_, _) => DeletePiece();

        var btnClear = Theme.CreateSlateButton("CLEAR FORM", 132);
        btnClear.Click += (_, _) => ClearForm();

        btnRow.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });
        formStack.Controls.Add(btnRow);
        formCard.Controls.Add(formStack);

        layout.Controls.Add(leftPanel, 0, 0);
        layout.Controls.Add(formCard, 1, 0);
        Controls.Add(layout);

        RefreshData();
    }

    public override void RefreshData()
    {
        try
        {
            string search = _searchInput.Text.Trim();
            string statusFilter = _filterStatus.SelectedItem?.ToString() ?? "ALL CUSTODY STATES";

            string sql = "SELECT Jewellery_ID, Jewellery_Name, Jewellery_Category, Availability_Status, Jewellery_Price, Metal_Type, Weight FROM Store_Inventory WHERE 1=1";
            var parameters = new List<MySqlParameter>();

            if (!string.IsNullOrEmpty(search))
            {
                sql += " AND (Jewellery_Name LIKE @q OR Metal_Type LIKE @q OR Jewellery_Category LIKE @q)";
                parameters.Add(new MySqlParameter("@q", $"%{search}%"));
            }

            if (statusFilter != "ALL CUSTODY STATES")
            {
                sql += " AND Availability_Status = @st";
                parameters.Add(new MySqlParameter("@st", statusFilter));
            }

            sql += " ORDER BY Jewellery_ID DESC";
            _grid.DataSource = Db.QueryTable(sql, parameters.ToArray());
        }
        catch (Exception ex)
        {
            ShowError("Failed to load vault collection: " + ex.Message);
        }
    }

    private void OnRowSelected()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.Index < 0)
        {
            return;
        }

        DataGridViewRow row = _grid.CurrentRow;
        if (row.Cells["Jewellery_ID"].Value == null || row.Cells["Jewellery_ID"].Value == DBNull.Value)
        {
            return;
        }

        _selectedId = Convert.ToInt32(row.Cells["Jewellery_ID"].Value);
        _nameInput.Text = row.Cells["Jewellery_Name"].Value?.ToString() ?? string.Empty;
        _categoryInput.Text = row.Cells["Jewellery_Category"].Value?.ToString() ?? string.Empty;
        _originalStatus = row.Cells["Availability_Status"].Value?.ToString() ?? CustodyStates[0];
        _statusInput.SelectedItem = _originalStatus;
        _priceInput.Text = row.Cells["Jewellery_Price"].Value?.ToString() ?? "0";
        _metalInput.Text = row.Cells["Metal_Type"].Value?.ToString() ?? string.Empty;
        _originalWeight = Convert.ToDecimal(row.Cells["Weight"].Value ?? 0m);
        _weightInput.Text = _originalWeight.ToString("0.00");
    }

    private void AddPiece()
    {
        if (!decimal.TryParse(_priceInput.Text, out decimal price) || !decimal.TryParse(_weightInput.Text, out decimal weight))
        {
            ShowError("Enter valid numeric valuation and weight.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "INSERT INTO Store_Inventory (Jewellery_Name, Jewellery_Category, Availability_Status, Jewellery_Price, Metal_Type, Weight) " +
                "VALUES (@name, @cat, @status, @price, @metal, @wt)",
                new MySqlParameter("@name", _nameInput.Text.Trim()),
                new MySqlParameter("@cat", _categoryInput.Text.Trim()),
                new MySqlParameter("@status", _statusInput.SelectedItem?.ToString() ?? "In Geneva Vault"),
                new MySqlParameter("@price", price),
                new MySqlParameter("@metal", _metalInput.Text.Trim()),
                new MySqlParameter("@wt", weight));
            ClearForm();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to register piece: " + ex.Message);
        }
    }

    private void UpdatePiece()
    {
        if (!_selectedId.HasValue)
        {
            ShowError("Select a piece from the vault ledger first.");
            return;
        }

        if (!decimal.TryParse(_priceInput.Text, out decimal price) || !decimal.TryParse(_weightInput.Text, out decimal weight))
        {
            ShowError("Enter valid numeric valuation and weight.");
            return;
        }

        string newStatus = _statusInput.SelectedItem?.ToString() ?? _originalStatus;
        bool sensitiveChanged = !string.Equals(newStatus, _originalStatus, StringComparison.Ordinal) || weight != _originalWeight;

        if (sensitiveChanged && !_ensureCustodianPin("Modifying piece weight or custody status triggers an immutable Vault Security Audit entry."))
        {
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "UPDATE Store_Inventory SET Jewellery_Name=@name, Jewellery_Category=@cat, Availability_Status=@status, " +
                "Jewellery_Price=@price, Metal_Type=@metal, Weight=@wt WHERE Jewellery_ID=@id",
                new MySqlParameter("@name", _nameInput.Text.Trim()),
                new MySqlParameter("@cat", _categoryInput.Text.Trim()),
                new MySqlParameter("@status", newStatus),
                new MySqlParameter("@price", price),
                new MySqlParameter("@metal", _metalInput.Text.Trim()),
                new MySqlParameter("@wt", weight),
                new MySqlParameter("@id", _selectedId.Value));

            RefreshData();
            ShowInfo("Piece updated. Any custody or weight changes have been logged to Vault_Security_Audit.");
        }
        catch (Exception ex)
        {
            ShowError("Failed to update piece: " + ex.Message);
        }
    }

    private void DeletePiece()
    {
        if (!_selectedId.HasValue)
        {
            ShowError("Select a piece to retire.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery("DELETE FROM Store_Inventory WHERE Jewellery_ID=@id",
                new MySqlParameter("@id", _selectedId.Value));
            ClearForm();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Cannot retire piece (may be locked in an acquisition contract): " + ex.Message);
        }
    }

    private void ClearForm()
    {
        _selectedId = null;
        _nameInput.Clear();
        _categoryInput.Clear();
        _statusInput.SelectedIndex = 0;
        _priceInput.Clear();
        _metalInput.Clear();
        _weightInput.Clear();
    }
}
