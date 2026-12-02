using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class ArmoredTransitView : BaseVaultView
{
    private readonly DataGridView _suppliersGrid;
    private readonly DataGridView _ordersGrid;
    private readonly ComboBox _supplierCombo;
    private readonly TextBox _productInput;
    private readonly TextBox _slaInput;
    private readonly TextBox _paymentInput;

    private sealed class SupplierItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public override string ToString() => Name;
    }

    public ArmoredTransitView(DatabaseService db) : base(db)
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
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

        _suppliersGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_suppliersGrid);

        _ordersGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_ordersGrid);

        leftSplit.Controls.Add(WrapGrid("BONDED ARMORED CARRIERS & KIMBERLEY SIGHTHOLDERS", _suppliersGrid), 0, 0);
        leftSplit.Controls.Add(WrapGrid("SEALED CROSS-BORDER VAULT TRANSFERS & TRANSIT SLAS", _ordersGrid), 0, 1);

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
            Text = "DISPATCH ARMORED TRANSFER",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };

        _supplierCombo = Theme.CreateComboBox(270);
        _productInput = Theme.CreateTextBox(270);
        _slaInput = Theme.CreateTextBox(270);
        _slaInput.Text = "48";
        _paymentInput = Theme.CreateTextBox(270);
        _paymentInput.Text = "Insured Escrow Wire";

        var btnDispatch = Theme.CreateGoldButton("AUTHORIZE TRANSIT ORDER", 270);
        btnDispatch.Margin = new Padding(0, 14, 0, 0);
        btnDispatch.Click += (_, _) => CreateTransitOrder();

        stack.Controls.AddRange(new Control[]
        {
            header,
            Theme.CreateFieldLabel("CARRIER / SIGHTHOLDER"),
            _supplierCombo,
            Theme.CreateFieldLabel("MANIFEST / SEALED PARCEL"),
            _productInput,
            Theme.CreateFieldLabel("INSURED SLA (HOURS)"),
            _slaInput,
            Theme.CreateFieldLabel("SETTLEMENT TERMS"),
            _paymentInput,
            btnDispatch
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
            _suppliersGrid.DataSource = Db.QueryTable(
                "SELECT Supplier_ID, Supplier_Name, Supplier_Number, Supplier_Relations FROM Supplier ORDER BY Supplier_ID");

            _ordersGrid.DataSource = Db.QueryTable(
                "SELECT so.Order_ID, s.Supplier_Name, so.Product, so.Delivery_Time AS SLA_Hours, so.Payment " +
                "FROM Supply_Order so INNER JOIN Supplier s ON so.Supplier_ID = s.Supplier_ID " +
                "ORDER BY so.Order_ID DESC");

            _supplierCombo.Items.Clear();
            DataTable sups = Db.QueryTable("SELECT Supplier_ID, Supplier_Name FROM Supplier ORDER BY Supplier_Name");
            foreach (DataRow r in sups.Rows)
            {
                _supplierCombo.Items.Add(new SupplierItem
                {
                    Id = Convert.ToInt32(r["Supplier_ID"]),
                    Name = $"{r["Supplier_ID"]} - {r["Supplier_Name"]}"
                });
            }
            if (_supplierCombo.Items.Count > 0)
            {
                _supplierCombo.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            ShowError("Failed to load armored transit data: " + ex.Message);
        }
    }

    private void CreateTransitOrder()
    {
        if (_supplierCombo.SelectedItem is not SupplierItem sup ||
            string.IsNullOrWhiteSpace(_productInput.Text) ||
            !int.TryParse(_slaInput.Text, out int slaHours))
        {
            ShowError("Enter valid carrier, manifest description, and numeric SLA hours.");
            return;
        }

        try
        {
            Db.ExecuteNonQuery(
                "INSERT INTO Supply_Order (Supplier_ID, Product, Delivery_Time, Payment) VALUES (@sid, @prod, @sla, @pay)",
                new MySqlParameter("@sid", sup.Id),
                new MySqlParameter("@prod", _productInput.Text.Trim()),
                new MySqlParameter("@sla", slaHours),
                new MySqlParameter("@pay", _paymentInput.Text.Trim()));
            _productInput.Clear();
            RefreshData();
        }
        catch (Exception ex)
        {
            ShowError("Failed to dispatch transit order: " + ex.Message);
        }
    }
}
