using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;

namespace CollectorsVaultApp.Views;

public sealed class OverviewView : BaseVaultView
{
    private readonly Label _kpiValuation;
    private readonly Label _kpiPieces;
    private readonly Label _kpiEscrow;
    private readonly Label _kpiCollectors;
    private readonly DataGridView _vaultSummaryGrid;
    private readonly DataGridView _recentAuditGrid;

    public OverviewView(DatabaseService db) : base(db)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var kpiFlow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 4; i++)
        {
            kpiFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        _kpiValuation = AddKpiCard(kpiFlow, 0, "TOTAL VAULT VALUATION", "$0", Theme.GoldLight);
        _kpiPieces = AddKpiCard(kpiFlow, 1, "SERIALIZED PIECES", "0", Theme.TextPrimary);
        _kpiEscrow = AddKpiCard(kpiFlow, 2, "ESCROW-LOCKED ASSETS", "0", Theme.GoldAccent);
        _kpiCollectors = AddKpiCard(kpiFlow, 3, "VETTED COLLECTORS", "0", Theme.EmeraldNominal);

        _vaultSummaryGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_vaultSummaryGrid);

        var vaultPanel = BuildSectionPanel("GLOBAL CUSTODY DISTRIBUTION (STORE INVENTORY)", _vaultSummaryGrid);

        _recentAuditGrid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_recentAuditGrid);

        var auditPanel = BuildSectionPanel("RECENT VAULT SECURITY & TAMPER EVENTS", _recentAuditGrid);

        root.Controls.Add(kpiFlow, 0, 0);
        root.Controls.Add(vaultPanel, 0, 1);
        root.Controls.Add(auditPanel, 0, 2);

        Controls.Add(root);
        RefreshData();
    }

    private static Label AddKpiCard(TableLayoutPanel parent, int col, string title, string initialValue, Color valueColor)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgCard,
            Margin = new Padding(0, 0, col == 3 ? 0 : 12, 0),
            Padding = new Padding(14)
        };

        var lblTitle = new Label
        {
            Text = title,
            ForeColor = Theme.TextSecondary,
            Font = Theme.FontSmallBold,
            Location = new Point(14, 14),
            AutoSize = true
        };

        var lblValue = new Label
        {
            Text = initialValue,
            ForeColor = valueColor,
            Font = Theme.FontKpi,
            Location = new Point(14, 42),
            AutoSize = true
        };

        card.Controls.Add(lblTitle);
        card.Controls.Add(lblValue);
        parent.Controls.Add(card, col, 0);
        return lblValue;
    }

    private static Panel BuildSectionPanel(string header, Control content)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgCard,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 0, 12)
        };

        var lbl = new Label
        {
            Text = header,
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSmallBold,
            Dock = DockStyle.Top,
            Height = 26
        };

        panel.Controls.Add(content);
        panel.Controls.Add(lbl);
        return panel;
    }

    public override void RefreshData()
    {
        try
        {
            object? val = Db.ExecuteScalar("SELECT COALESCE(SUM(Jewellery_Price), 0) FROM Store_Inventory");
            decimal totalVal = Convert.ToDecimal(val ?? 0m);
            _kpiValuation.Text = totalVal.ToString("C0");

            object? pieces = Db.ExecuteScalar("SELECT COUNT(*) FROM Store_Inventory");
            _kpiPieces.Text = Convert.ToInt32(pieces ?? 0).ToString();

            object? escrow = Db.ExecuteScalar("SELECT COUNT(*) FROM Store_Inventory WHERE Availability_Status = 'Allocated - Escrow Locked'");
            _kpiEscrow.Text = Convert.ToInt32(escrow ?? 0).ToString();

            object? collectors = Db.ExecuteScalar("SELECT COUNT(*) FROM Customer_Details");
            _kpiCollectors.Text = Convert.ToInt32(collectors ?? 0).ToString();

            DataTable dist = Db.QueryTable(
                "SELECT Availability_Status AS Custody_State, COUNT(*) AS Piece_Count, SUM(Weight) AS Total_Grams, SUM(Jewellery_Price) AS Total_Valuation " +
                "FROM Store_Inventory GROUP BY Availability_Status ORDER BY Total_Valuation DESC");
            _vaultSummaryGrid.DataSource = dist;

            DataTable audit = Db.QueryTable(
                "SELECT Audit_ID, Jewellery_ID, Event_Type, Alert_Level, Old_State, New_State, Logged_At " +
                "FROM Vault_Security_Audit ORDER BY Audit_ID DESC LIMIT 15");
            _recentAuditGrid.DataSource = audit;
        }
        catch (Exception ex)
        {
            ShowError("Failed to load overview metrics: " + ex.Message);
        }
    }
}
