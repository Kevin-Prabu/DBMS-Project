using System.Drawing;
using System.Windows.Forms;

namespace CollectorsVaultApp.UI;

public sealed class CustodianPinDialog : Form
{
    private readonly TextBox _pinInput;
    private readonly Label _errorLabel;

    public CustodianPinDialog(string reason)
    {
        Text = "Vault Custodian Clearance Required";
        Size = new Size(420, 240);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Theme.BgRoot;
        ForeColor = Theme.TextPrimary;

        var title = new Label
        {
            Text = "EN 1300 DUAL-CUSTODY PIN GATE",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSection,
            Location = new Point(22, 18),
            AutoSize = true
        };

        var desc = new Label
        {
            Text = reason,
            ForeColor = Theme.TextSecondary,
            Font = Theme.FontBody,
            Location = new Point(22, 46),
            Size = new Size(360, 36)
        };

        var pinLabel = Theme.CreateFieldLabel("CUSTODIAN PIN (Default: 2026)");
        pinLabel.Location = new Point(22, 88);

        _pinInput = Theme.CreateTextBox(360);
        _pinInput.Location = new Point(22, 108);
        _pinInput.UseSystemPasswordChar = true;

        _errorLabel = new Label
        {
            Text = string.Empty,
            ForeColor = Theme.CrimsonAlert,
            Font = Theme.FontSmallBold,
            Location = new Point(22, 138),
            AutoSize = true
        };

        var btnUnlock = Theme.CreateGoldButton("VERIFY & UNLOCK", 170);
        btnUnlock.Location = new Point(22, 162);
        btnUnlock.Click += (_, _) => ValidatePin();

        var btnCancel = Theme.CreateSlateButton("CANCEL", 100);
        btnCancel.Location = new Point(202, 162);
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        AcceptButton = btnUnlock;
        CancelButton = btnCancel;

        Controls.AddRange(new Control[] { title, desc, pinLabel, _pinInput, _errorLabel, btnUnlock, btnCancel });
    }

    private void ValidatePin()
    {
        if (_pinInput.Text.Trim() == "2026")
        {
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        _errorLabel.Text = "ACCESS DENIED: Invalid Custodian PIN.";
        _pinInput.SelectAll();
        _pinInput.Focus();
    }
}
