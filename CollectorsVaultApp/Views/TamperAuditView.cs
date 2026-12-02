using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;

namespace CollectorsVaultApp.Views;

public sealed class TamperAuditView : BaseVaultView
{
    private readonly DataGridView _grid;

    public TamperAuditView(DatabaseService db) : base(db)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgCard,
            Padding = new Padding(14)
        };

        var topBar = new Panel { Dock = DockStyle.Top, Height = 36 };
        var lbl = new Label
        {
            Text = "IMMUTABLE VAULT SECURITY & WEIGHT TAMPER AUDIT LOG (trg_vault_tamper_audit)",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            Dock = DockStyle.Left,
            AutoSize = true
        };

        var btnRefresh = Theme.CreateSlateButton("REFRESH LOG", 120);
        btnRefresh.Dock = DockStyle.Right;
        btnRefresh.Click += (_, _) => RefreshData();

        topBar.Controls.Add(btnRefresh);
        topBar.Controls.Add(lbl);

        _grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_grid);
        _grid.CellFormatting += OnCellFormatting;

        card.Controls.Add(_grid);
        card.Controls.Add(topBar);
        Controls.Add(card);

        RefreshData();
    }

    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_grid.Columns[e.ColumnIndex].Name == "Alert_Level" && e.Value != null)
        {
            string level = e.Value.ToString() ?? string.Empty;
            if (level.StartsWith("CRITICAL", StringComparison.Ordinal))
            {
                e.CellStyle!.BackColor = Theme.CrimsonDark;
                e.CellStyle.ForeColor = Theme.CrimsonAlert;
            }
            else
            {
                e.CellStyle!.BackColor = Theme.BgInput;
                e.CellStyle.ForeColor = Theme.GoldLight;
            }
        }
    }

    public override void RefreshData()
    {
        try
        {
            _grid.DataSource = Db.QueryTable(
                "SELECT a.Audit_ID, a.Jewellery_ID, si.Jewellery_Name, a.Event_Type, a.Old_State, a.New_State, a.Alert_Level, a.Logged_At " +
                "FROM Vault_Security_Audit a " +
                "LEFT JOIN Store_Inventory si ON a.Jewellery_ID = si.Jewellery_ID " +
                "ORDER BY a.Audit_ID DESC");
        }
        catch (Exception ex)
        {
            ShowError("Failed to load tamper audit log: " + ex.Message);
        }
    }
}
