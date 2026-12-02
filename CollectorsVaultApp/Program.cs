using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;

namespace CollectorsVaultApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var db = new DatabaseService();
        if (!db.TestConnection(out string err))
        {
            using var dlg = new DbConnectionDialog(db, err);
            if (dlg.ShowDialog() != DialogResult.OK)
            {
                return;
            }
        }

        Application.Run(new MainForm(db));
    }
}
