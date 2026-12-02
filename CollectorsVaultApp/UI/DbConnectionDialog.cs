using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;

namespace CollectorsVaultApp.UI;

public sealed class DbConnectionDialog : Form
{
    private readonly DatabaseService _db;
    private readonly TextBox _serverInput;
    private readonly TextBox _dbInput;
    private readonly TextBox _userInput;
    private readonly TextBox _pwdInput;
    private readonly Label _statusLabel;

    public DbConnectionDialog(DatabaseService db, string initialError)
    {
        _db = db;
        Text = "MySQL Vault Database Connection";
        Size = new Size(460, 340);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Theme.BgRoot;
        ForeColor = Theme.TextPrimary;

        var title = new Label
        {
            Text = "DIRECT MYSQL CONNECTOR SETUP",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            Location = new Point(22, 16),
            AutoSize = true
        };

        var lblServer = Theme.CreateFieldLabel("SERVER");
        lblServer.Location = new Point(22, 50);
        _serverInput = Theme.CreateTextBox(190);
        _serverInput.Location = new Point(22, 70);
        _serverInput.Text = "localhost";

        var lblDb = Theme.CreateFieldLabel("DATABASE");
        lblDb.Location = new Point(228, 50);
        _dbInput = Theme.CreateTextBox(190);
        _dbInput.Location = new Point(228, 70);
        _dbInput.Text = "collectors_vault_db";

        var lblUser = Theme.CreateFieldLabel("USERNAME");
        lblUser.Location = new Point(22, 108);
        _userInput = Theme.CreateTextBox(190);
        _userInput.Location = new Point(22, 128);
        _userInput.Text = "root";

        var lblPwd = Theme.CreateFieldLabel("PASSWORD");
        lblPwd.Location = new Point(228, 108);
        _pwdInput = Theme.CreateTextBox(190);
        _pwdInput.Location = new Point(228, 128);
        _pwdInput.UseSystemPasswordChar = true;

        _statusLabel = new Label
        {
            Text = initialError,
            ForeColor = Theme.CrimsonAlert,
            Font = Theme.FontBody,
            Location = new Point(22, 168),
            Size = new Size(396, 60)
        };

        var btnConnect = Theme.CreateGoldButton("TEST & CONNECT", 180);
        btnConnect.Location = new Point(22, 242);
        btnConnect.Click += (_, _) => TryConnect();

        var btnExit = Theme.CreateSlateButton("EXIT", 100);
        btnExit.Location = new Point(212, 242);
        btnExit.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        AcceptButton = btnConnect;
        CancelButton = btnExit;

        Controls.AddRange(new Control[]
        {
            title, lblServer, _serverInput, lblDb, _dbInput,
            lblUser, _userInput, lblPwd, _pwdInput,
            _statusLabel, btnConnect, btnExit
        });
    }

    private void TryConnect()
    {
        string conn = $"Server={_serverInput.Text.Trim()};Port=3306;Database={_dbInput.Text.Trim()};Uid={_userInput.Text.Trim()};Pwd={_pwdInput.Text};";
        _db.UpdateConnectionString(conn);
        if (_db.TestConnection(out string err))
        {
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        _statusLabel.Text = err;
    }
}
