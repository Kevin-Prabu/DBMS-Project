using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using MySqlConnector;

namespace CollectorsVaultApp.Views;

public sealed class AcquisitionsView : BaseVaultView
{
    private readonly DataGridView _contractsGrid;
    private readonly DataGridView _itemsGrid;
    private readonly ComboBox _collectorCombo;
    private readonly ComboBox _pieceCombo;

    private sealed class ComboItem
    {
        public int Id { get; init; }
        public string Label { get; init; } = string.Empty;
        public override string ToString() => Label;
    }

    public AcquisitionsView(DatabaseService db) : base(db)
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
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        leftSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        _contractsGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_contractsGrid);

        _itemsGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_itemsGrid);

        leftSplit.Controls.Add(WrapGrid("PRIVATE ESCROW ACQUISITION CONTRACTS", _contractsGrid), 0, 0);
        leftSplit.Controls.Add(WrapGrid("SERIALIZED 1-TO-1 LOCKED PIECES (ORDER ITEMS)", _itemsGrid), 0, 1);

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
            Text = "EXECUTE ESCROW ALLOCATION",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };

        var info = new Label
        {
            Text = "Allocating a piece runs an ACID MySQL transaction that locks the piece via trg_lock_collector_asset and logs custody to Vault_Security_Audit.",
            ForeColor = Theme.TextSecondary,
            Font = Theme.FontBody,
            Size = new Size(270, 56),
            Margin = new Padding(0, 0, 0, 8)
        };

        _collectorCombo = Theme.CreateComboBox(270);
        _pieceCombo = Theme.CreateComboBox(270);

        var btnExecute = Theme.CreateGoldButton("LOCK PIECE IN ESCROW", 270);
        btnExecute.Margin = new Padding(0, 16, 0, 0);
        btnExecute.Click += (_, _) => ExecuteAcquisition();

        stack.Controls.Add(header);
        stack.Controls.Add(info);
        stack.Controls.Add(Theme.CreateFieldLabel("VETTED COLLECTOR"));
        stack.Controls.Add(_collectorCombo);
        stack.Controls.Add(Theme.CreateFieldLabel("AVAILABLE VAULT PIECE"));
        stack.Controls.Add(_pieceCombo);
        stack.Controls.Add(btnExecute);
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
            _contractsGrid.DataSource = Db.QueryTable(
                "SELECT po.Purchase_Order_ID, cd.Customer_Name, po.Total_Amount " +
                "FROM Purchase_Order po " +
                "INNER JOIN Customer_Details cd ON po.Customer_ID = cd.Customer_ID " +
                "ORDER BY po.Purchase_Order_ID DESC");

            _itemsGrid.DataSource = Db.QueryTable(
                "SELECT oi.Purchase_Order_ID, si.Jewellery_ID, si.Jewellery_Name, si.Availability_Status, si.Jewellery_Price " +
                "FROM Order_Items oi " +
                "INNER JOIN Store_Inventory si ON oi.Jewellery_ID = si.Jewellery_ID " +
                "ORDER BY oi.Purchase_Order_ID DESC");

            _collectorCombo.Items.Clear();
            DataTable collectors = Db.QueryTable("SELECT Customer_ID, Customer_Name FROM Customer_Details ORDER BY Customer_Name");
            foreach (DataRow r in collectors.Rows)
            {
                _collectorCombo.Items.Add(new ComboItem
                {
                    Id = Convert.ToInt32(r["Customer_ID"]),
                    Label = $"{r["Customer_ID"]} - {r["Customer_Name"]}"
                });
            }
            if (_collectorCombo.Items.Count > 0)
            {
                _collectorCombo.SelectedIndex = 0;
            }

            _pieceCombo.Items.Clear();
            DataTable pieces = Db.QueryTable(
                "SELECT Jewellery_ID, Jewellery_Name, Jewellery_Price FROM Store_Inventory " +
                "WHERE Availability_Status <> 'Allocated - Escrow Locked' ORDER BY Jewellery_Name");
            foreach (DataRow r in pieces.Rows)
            {
                decimal price = Convert.ToDecimal(r["Jewellery_Price"]);
                _pieceCombo.Items.Add(new ComboItem
                {
                    Id = Convert.ToInt32(r["Jewellery_ID"]),
                    Label = $"{r["Jewellery_ID"]} - {r["Jewellery_Name"]} ({price:C0})"
                });
            }
            if (_pieceCombo.Items.Count > 0)
            {
                _pieceCombo.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            ShowError("Failed to load acquisition contracts: " + ex.Message);
        }
    }

    private void ExecuteAcquisition()
    {
        if (_collectorCombo.SelectedItem is not ComboItem collector || _pieceCombo.SelectedItem is not ComboItem piece)
        {
            ShowError("Select both a collector and an available vault piece.");
            return;
        }

        try
        {
            Db.ExecuteTransaction((conn, tx) =>
            {
                using var cmdPo = new MySqlCommand(
                    "INSERT INTO Purchase_Order (Customer_ID, Total_Amount) VALUES (@cid, 0.00); SELECT LAST_INSERT_ID();",
                    conn,
                    tx);
                cmdPo.Parameters.AddWithValue("@cid", collector.Id);
                long poId = Convert.ToInt64(cmdPo.ExecuteScalar());

                using var cmdItem = new MySqlCommand(
                    "INSERT INTO Order_Items (Purchase_Order_ID, Jewellery_ID) VALUES (@poid, @jid)",
                    conn,
                    tx);
                cmdItem.Parameters.AddWithValue("@poid", poId);
                cmdItem.Parameters.AddWithValue("@jid", piece.Id);
                cmdItem.ExecuteNonQuery();
            });

            RefreshData();
            ShowInfo("Escrow contract executed. Piece is now locked and contract total calculated via database trigger.");
        }
        catch (Exception ex)
        {
            ShowError("Escrow allocation failed: " + ex.Message);
        }
    }
}
