using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace CollectorsVaultApp.UI;

public sealed class BreachAlertOverlay : Panel
{
    private readonly System.Windows.Forms.Timer _flashTimer;
    private readonly Panel _card;
    private readonly Action _onDismiss;
    private bool _isBrightPhase;
    private int _beepCount;

    public BreachAlertOverlay(string pieceName, int jewelleryId, Action onDismiss)
    {
        _onDismiss = onDismiss;
        Dock = DockStyle.Fill;
        BackColor = ColorTranslator.FromHtml("#991b1b");

        _card = new Panel
        {
            Size = new Size(680, 360),
            BackColor = Theme.BgRoot,
            Padding = new Padding(28)
        };
        _card.Paint += (_, e) =>
        {
            Color borderColor = _isBrightPhase ? Theme.GoldAccent : Theme.CrimsonAlert;
            using var pen = new Pen(borderColor, 4);
            e.Graphics.DrawRectangle(pen, 2, 2, _card.Width - 5, _card.Height - 5);
        };

        var header = new Label
        {
            Text = "CRITICAL SECURITY BREACH DETECTED",
            ForeColor = Theme.CrimsonAlert,
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            AutoSize = false,
            Size = new Size(624, 40),
            Location = new Point(28, 24),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var subHeader = new Label
        {
            Text = "ARMORED CONVOY #BRK-904 SIGNAL LOST — GENEVA TO MUMBAI TRANSIT CORRIDOR",
            ForeColor = Theme.GoldLight,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            AutoSize = false,
            Size = new Size(624, 28),
            Location = new Point(28, 72),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var details = new Label
        {
            Text = $"AFFECTED ASSET: #{jewelleryId} — {pieceName}\n" +
                   "LAST KNOWN GPS: 46.2044° N, 6.1432° E (TRANSPONDER OFFLINE)\n" +
                   $"TIMESTAMP (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC\n\n" +
                   "GLOBAL VAULT LOCKDOWN PROTOCOL ACTIVE",
            ForeColor = Theme.TextPrimary,
            Font = new Font("Segoe UI", 10f, FontStyle.Regular),
            AutoSize = false,
            Size = new Size(624, 130),
            Location = new Point(28, 114),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var btnDismiss = new Button
        {
            Text = "AUTHORIZE LOCKDOWN & DISMISS ALERT",
            Size = new Size(340, 44),
            Location = new Point(170, 274),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.GoldAccent,
            ForeColor = Theme.BgRoot,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnDismiss.FlatAppearance.BorderSize = 0;
        btnDismiss.Click += (_, _) => Dismiss();

        _card.Controls.AddRange(new Control[] { header, subHeader, details, btnDismiss });
        Controls.Add(_card);

        Resize += (_, _) => CenterCard();
        CenterCard();

        _flashTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _flashTimer.Tick += (_, _) => OnFlashTick();
        _flashTimer.Start();
        SystemSounds.Hand.Play();
        _beepCount = 1;
    }

    private void CenterCard()
    {
        _card.Location = new Point(
            Math.Max(0, (Width - _card.Width) / 2),
            Math.Max(0, (Height - _card.Height) / 2));
    }

    private void OnFlashTick()
    {
        _isBrightPhase = !_isBrightPhase;
        BackColor = _isBrightPhase
            ? ColorTranslator.FromHtml("#ef4444")
            : ColorTranslator.FromHtml("#991b1b");
        _card.Invalidate();

        if (_beepCount < 3)
        {
            SystemSounds.Hand.Play();
            _beepCount++;
        }
    }

    private void Dismiss()
    {
        _flashTimer.Stop();
        _onDismiss();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _flashTimer.Stop();
            _flashTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}

