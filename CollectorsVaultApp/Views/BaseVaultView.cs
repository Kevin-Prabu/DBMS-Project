using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;

namespace CollectorsVaultApp.Views;

public class BaseVaultView : UserControl
{
    protected readonly DatabaseService Db;

    public BaseVaultView(DatabaseService db)
    {
        Db = db;
        Dock = DockStyle.Fill;
        BackColor = Theme.BgRoot;
        ForeColor = Theme.TextPrimary;
        Padding = new Padding(18);
    }

    public virtual void RefreshData()
    {
    }

    protected void ShowError(string message)
    {
        MessageBox.Show(this, message, "Maison Vault Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    protected void ShowInfo(string message)
    {
        MessageBox.Show(this, message, "Maison Vault Ledger", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
