using System.Drawing;
using System.Windows.Forms;

namespace CollectorsVaultApp.UI;

public static class Theme
{
    public static readonly Color BgRoot = ColorTranslator.FromHtml("#0b0f19");
    public static readonly Color BgSidebar = ColorTranslator.FromHtml("#0f172a");
    public static readonly Color BgCard = ColorTranslator.FromHtml("#111827");
    public static readonly Color BgInput = ColorTranslator.FromHtml("#1e293b");
    public static readonly Color BorderSubtle = ColorTranslator.FromHtml("#1e293b");
    public static readonly Color BorderGold = ColorTranslator.FromHtml("#78350f");

    public static readonly Color GoldLight = ColorTranslator.FromHtml("#fde68a");
    public static readonly Color GoldAccent = ColorTranslator.FromHtml("#f59e0b");
    public static readonly Color CrimsonAlert = ColorTranslator.FromHtml("#ef4444");
    public static readonly Color CrimsonDark = ColorTranslator.FromHtml("#450a0a");
    public static readonly Color EmeraldNominal = ColorTranslator.FromHtml("#10b981");
    public static readonly Color EmeraldDark = ColorTranslator.FromHtml("#064e3b");

    public static readonly Color TextPrimary = ColorTranslator.FromHtml("#f8fafc");
    public static readonly Color TextSecondary = ColorTranslator.FromHtml("#94a3b8");
    public static readonly Color TextMuted = ColorTranslator.FromHtml("#64748b");

    public static readonly Font FontTitle = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font FontSection = new("Segoe UI", 11f, FontStyle.Bold);
    public static readonly Font FontBody = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontSmallBold = new("Segoe UI", 8.5f, FontStyle.Bold);
    public static readonly Font FontKpi = new("Segoe UI", 20f, FontStyle.Bold);

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = BgCard;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = BorderSubtle;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = BgInput,
            ForeColor = GoldLight,
            Font = FontSmallBold,
            Padding = new Padding(8, 8, 8, 8),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        grid.ColumnHeadersHeight = 38;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = BgCard,
            ForeColor = TextPrimary,
            Font = FontBody,
            SelectionBackColor = ColorTranslator.FromHtml("#334155"),
            SelectionForeColor = GoldLight,
            Padding = new Padding(8, 6, 8, 6)
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = BgSidebar,
            ForeColor = TextPrimary,
            Font = FontBody,
            SelectionBackColor = ColorTranslator.FromHtml("#334155"),
            SelectionForeColor = GoldLight,
            Padding = new Padding(8, 6, 8, 6)
        };

        grid.RowTemplate.Height = 34;
    }

    public static Button CreateGoldButton(string text, int width = 140)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = GoldAccent,
            ForeColor = BgRoot,
            Font = FontSmallBold,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    public static Button CreateSlateButton(string text, int width = 120)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = BgInput,
            ForeColor = TextPrimary,
            Font = FontSmallBold,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#334155");
        btn.FlatAppearance.BorderSize = 1;
        return btn;
    }

    public static Button CreateCrimsonButton(string text, int width = 120)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = CrimsonDark,
            ForeColor = CrimsonAlert,
            Font = FontSmallBold,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = CrimsonAlert;
        btn.FlatAppearance.BorderSize = 1;
        return btn;
    }

    public static TextBox CreateTextBox(int width = 200)
    {
        return new TextBox
        {
            Width = width,
            BackColor = BgInput,
            ForeColor = TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = FontBody
        };
    }

    public static ComboBox CreateComboBox(int width = 200)
    {
        return new ComboBox
        {
            Width = width,
            BackColor = BgInput,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = FontBody
        };
    }

    public static Label CreateFieldLabel(string text)
    {
        return new Label
        {
            Text = text,
            ForeColor = TextSecondary,
            Font = FontSmallBold,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 2)
        };
    }

    public static Panel CreateCardPanel()
    {
        return new Panel
        {
            BackColor = BgCard,
            Padding = new Padding(14),
            Margin = new Padding(0, 0, 12, 12)
        };
    }
}
