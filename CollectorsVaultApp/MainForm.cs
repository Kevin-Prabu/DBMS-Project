using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CollectorsVaultApp.Data;
using CollectorsVaultApp.UI;
using CollectorsVaultApp.Views;
using MySqlConnector;

namespace CollectorsVaultApp;

public sealed class MainForm : Form
{
    private readonly DatabaseService _db;
    private readonly Panel _contentHost;
    private readonly Label _headerTitle;
    private readonly Label _threatBadge;
    private readonly Label _pinBadge;
    private readonly System.Windows.Forms.Timer _threatTimer;
    private readonly List<Button> _navButtons = new();
    private BaseVaultView? _currentView;
    private bool _custodianPinUnlocked;
    private int _breachScenarioIndex;

    private static readonly BreachScenario[] BreachScenarios =
    {
        new()
        {
            Headline = "CRITICAL SECURITY BREACH DETECTED",
            SubHeader = "ARMORED CONVOY #BRK-904 SIGNAL LOST — GENEVA TO MUMBAI TRANSIT CORRIDOR",
            Coordinates = "46.2044° N, 6.1432° E (GENEVA TRANSIT CORRIDOR — TRANSPONDER OFFLINE)",
            ProtocolStatus = "GLOBAL VAULT LOCKDOWN PROTOCOL ACTIVE",
            EventType = "CRITICAL INCIDENT - ARMORED TRANSIT HIJACK",
            OldState = "Armored Transit - Nominal GPS",
            NewState = "SIGNAL LOST - GENEVA CORRIDOR LOCKDOWN",
            AlertLevel = "CRITICAL - HIJACK ALERT"
        },
        new()
        {
            Headline = "VAULT PERIMETER SEISMIC ANOMALY",
            SubHeader = "GENEVA FREEPORT VAULT B-12 — THERMAL & VIBRATION SENSOR TRIPPED",
            Coordinates = "46.1886° N, 6.1282° E (GENEVA FREEPORT SUB-LEVEL 3)",
            ProtocolStatus = "EN 1300 VAULT SEAL & AIRLOCK ISOLATION ENGAGED",
            EventType = "CRITICAL INCIDENT - VAULT PERIMETER BREACH",
            OldState = "Geneva Vault B-12 - Armed Nominal",
            NewState = "SEISMIC TRIP - SUB-LEVEL 3 SEALED",
            AlertLevel = "CRITICAL - PERIMETER ALERT"
        },
        new()
        {
            Headline = "UNAUTHORIZED AIRLOCK OVERRIDE ATTEMPT",
            SubHeader = "MUMBAI BKC HIGH-SECURITY HUB — DUAL-CUSTODY BIOMETRIC MISMATCH",
            Coordinates = "19.0653° N, 72.8644° E (MUMBAI BKC CUSTODY WING)",
            ProtocolStatus = "BIOMETRIC LOCKOUT & ARMED RESPONSE TEAM SCRAMBLED",
            EventType = "CRITICAL INCIDENT - BIOMETRIC OVERRIDE",
            OldState = "Mumbai BKC - Dual-Custody Ready",
            NewState = "BIOMETRIC MISMATCH - WING LOCKED DOWN",
            AlertLevel = "CRITICAL - CUSTODY BREACH"
        },
        new()
        {
            Headline = "DIPLOMATIC POUCH ROUTE DEVIATION",
            SubHeader = "LONDON MAYFAIR TO NY FIFTH AVE — ESCORT #BG-218 OFF CORRIDOR",
            Coordinates = "51.5099° N, 0.1456° W (LONDON MAYFAIR DEPARTURE ZONE)",
            ProtocolStatus = "DIPLOMATIC ESCORT INTERCEPT & SATELLITE LOCK ACTIVE",
            EventType = "CRITICAL INCIDENT - ESCORT ROUTE DEVIATION",
            OldState = "Diplomatic Escort - Cleared Route",
            NewState = "ROUTE DEVIATION - INTERCEPT DISPATCHED",
            AlertLevel = "CRITICAL - TRANSIT ALERT"
        },
        new()
        {
            Headline = "FORENSIC WEIGHT TAMPER ALARM",
            SubHeader = "NY FIFTH AVE FLAGSHIP VAULT — XRF ASSAY & SCALE DISCREPANCY",
            Coordinates = "40.7614° N, 73.9776° W (NY FIFTH AVE ASSAY LAB)",
            ProtocolStatus = "FORENSIC CONTAINMENT & AUDIT FREEZE INITIATED",
            EventType = "CRITICAL INCIDENT - ASSAY TAMPER DETECTED",
            OldState = "NY Fifth Ave - Sealed Assay Tray",
            NewState = "WEIGHT ANOMALY - LAB CONTAINMENT ACTIVE",
            AlertLevel = "CRITICAL - WEIGHT TAMPER"
        }
    };

    public MainForm(DatabaseService db)
    {
        _db = db;
        Text = "Maison Aurelia | Collectors' High-Jewelry & Global Vault Security";
        Size = new Size(1380, 860);
        MinimumSize = new Size(1160, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.BgRoot;
        ForeColor = Theme.TextPrimary;

        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 265,
            BackColor = Theme.BgSidebar,
            Padding = new Padding(12, 16, 12, 16)
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            Padding = new Padding(6, 0, 6, 8)
        };

        var brandTitle = new Label
        {
            Text = "MAISON AURELIA",
            ForeColor = Theme.GoldLight,
            Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
            Location = new Point(6, 4),
            AutoSize = true
        };

        var brandSub = new Label
        {
            Text = "GENEVA · MUMBAI · LONDON · NY",
            ForeColor = Theme.TextMuted,
            Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
            Location = new Point(6, 30),
            AutoSize = true
        };

        brandPanel.Controls.Add(brandTitle);
        brandPanel.Controls.Add(brandSub);

        var navStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        AddSectionHeader(navStack, "COLLECTION & COLLECTORS");
        AddNavButton(navStack, "Overview", false, () => new OverviewView(_db));
        AddNavButton(navStack, "Vault Collection", false, () => new VaultCollectionView(_db, EnsureCustodianPin));
        AddNavButton(navStack, "Private Collectors", false, () => new CollectorsView(_db));
        AddNavButton(navStack, "Acquisition Contracts", false, () => new AcquisitionsView(_db));

        AddSectionHeader(navStack, "SECURITY & CUSTODY (PIN)");
        AddNavButton(navStack, "National Hubs & Custodians", true, () => new HubsCustodiansView(_db));
        AddNavButton(navStack, "Vault Shift Threat Logs", true, () => new ShiftThreatLogsView(_db, PollThreatMonitor));
        AddNavButton(navStack, "Cleared Personnel", true, () => new PersonnelView(_db));
        AddNavButton(navStack, "Armored Transit & Sourcing", true, () => new ArmoredTransitView(_db));
        AddNavButton(navStack, "Tamper Audit Log", true, () => new TamperAuditView(_db));

        sidebar.Controls.Add(navStack);
        sidebar.Controls.Add(brandPanel);

        var rightShell = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgRoot
        };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Theme.BgCard,
            Padding = new Padding(18, 12, 18, 12)
        };

        _headerTitle = new Label
        {
            Text = "Overview",
            ForeColor = Theme.GoldLight,
            Font = Theme.FontTitle,
            Dock = DockStyle.Left,
            AutoSize = true
        };

        var rightBadges = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = false,
            Width = 650,
            Height = 36,
            WrapContents = false
        };

        _threatBadge = new Label
        {
            Text = "CHECKING VAULT PERIMETER...",
            BackColor = Theme.BgInput,
            ForeColor = Theme.GoldLight,
            Font = Theme.FontSmallBold,
            Padding = new Padding(12, 7, 12, 7),
            Margin = new Padding(8, 2, 0, 0),
            AutoSize = true
        };

        _pinBadge = new Label
        {
            Text = "CUSTODY LOCKED",
            BackColor = Theme.BgInput,
            ForeColor = Theme.TextSecondary,
            Font = Theme.FontSmallBold,
            Padding = new Padding(12, 7, 12, 7),
            Margin = new Padding(8, 2, 0, 0),
            AutoSize = true
        };

        var btnSimulateBreach = Theme.CreateCrimsonButton("⚠ SIMULATE BREACH", 160);
        btnSimulateBreach.Height = 30;
        btnSimulateBreach.Margin = new Padding(8, 2, 0, 0);
        btnSimulateBreach.Click += (_, _) => TriggerBreachSimulation();

        var tip = new ToolTip();
        tip.SetToolTip(btnSimulateBreach, "Simulate Armored Transit Hijack / Vault Perimeter Breach");

        rightBadges.Controls.Add(btnSimulateBreach);
        rightBadges.Controls.Add(_threatBadge);
        rightBadges.Controls.Add(_pinBadge);

        header.Controls.Add(rightBadges);
        header.Controls.Add(_headerTitle);

        _contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgRoot
        };

        rightShell.Controls.Add(_contentHost);
        rightShell.Controls.Add(header);

        Controls.Add(rightShell);
        Controls.Add(sidebar);

        _threatTimer = new System.Windows.Forms.Timer { Interval = 10000 };
        _threatTimer.Tick += (_, _) => PollThreatMonitor();
        _threatTimer.Start();

        PollThreatMonitor();
        LoadView("Overview", () => new OverviewView(_db), _navButtons[0]);
    }

    private void AddSectionHeader(FlowLayoutPanel stack, string title)
    {
        var lbl = new Label
        {
            Text = title,
            ForeColor = Theme.TextMuted,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            Width = 236,
            Height = 26,
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(4, 12, 0, 4)
        };
        stack.Controls.Add(lbl);
    }

    private void AddNavButton(FlowLayoutPanel stack, string title, bool requiresPin, Func<BaseVaultView> factory)
    {
        var btn = new Button
        {
            Text = requiresPin ? $"  [PIN] {title}" : $"  {title}",
            Width = 236,
            Height = 38,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.BgSidebar,
            ForeColor = Theme.TextSecondary,
            Font = Theme.FontBody,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 2, 0, 2)
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) =>
        {
            if (requiresPin && !EnsureCustodianPin($"Enter Vault Custodian PIN to access {title}."))
            {
                return;
            }
            LoadView(title, factory, btn);
        };
        _navButtons.Add(btn);
        stack.Controls.Add(btn);
    }

    private bool EnsureCustodianPin(string reason)
    {
        if (_custodianPinUnlocked)
        {
            return true;
        }

        using var dlg = new CustodianPinDialog(reason);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _custodianPinUnlocked = true;
            _pinBadge.Text = "CUSTODY UNLOCKED";
            _pinBadge.BackColor = Theme.EmeraldDark;
            _pinBadge.ForeColor = Theme.EmeraldNominal;
            return true;
        }

        return false;
    }

    private void LoadView(string title, Func<BaseVaultView> factory, Button activeBtn)
    {
        foreach (Button b in _navButtons)
        {
            b.BackColor = Theme.BgSidebar;
            b.ForeColor = Theme.TextSecondary;
            b.Font = Theme.FontBody;
        }

        activeBtn.BackColor = Theme.BgInput;
        activeBtn.ForeColor = Theme.GoldLight;
        activeBtn.Font = Theme.FontSmallBold;

        _headerTitle.Text = title;
        _contentHost.Controls.Clear();
        _currentView?.Dispose();
        _currentView = factory();
        _contentHost.Controls.Add(_currentView);
    }

    private void TriggerBreachSimulation()
    {
        BreachScenario scenario = BreachScenarios[_breachScenarioIndex % BreachScenarios.Length];
        _breachScenarioIndex++;

        int jewelleryId = 1;
        string pieceName = "Armored Transit High-Jewelry Parcel";

        try
        {
            DataTable dt = _db.QueryTable("SELECT Jewellery_ID, Jewellery_Name FROM Store_Inventory ORDER BY Jewellery_ID");
            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[(_breachScenarioIndex - 1) % dt.Rows.Count];
                jewelleryId = Convert.ToInt32(row["Jewellery_ID"]);
                pieceName = row["Jewellery_Name"]?.ToString() ?? pieceName;
            }

            _db.ExecuteNonQuery(
                "INSERT INTO Vault_Security_Audit (Jewellery_ID, Event_Type, Old_State, New_State, Alert_Level) " +
                "VALUES (@jid, @evt, @old, @new, @lvl)",
                new MySqlParameter("@jid", jewelleryId),
                new MySqlParameter("@evt", scenario.EventType),
                new MySqlParameter("@old", scenario.OldState),
                new MySqlParameter("@new", scenario.NewState),
                new MySqlParameter("@lvl", scenario.AlertLevel));

            PollThreatMonitor();
            _currentView?.RefreshData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to log simulated breach: " + ex.Message, "Vault Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        BreachAlertOverlay? overlay = null;
        overlay = new BreachAlertOverlay(pieceName, jewelleryId, scenario, () =>
        {
            if (overlay != null)
            {
                Controls.Remove(overlay);
                overlay.Dispose();
            }
        });

        Controls.Add(overlay);
        overlay.BringToFront();
    }

    private void PollThreatMonitor()
    {
        try
        {
            object? redCountObj = _db.ExecuteScalar("SELECT COUNT(*) FROM v_Security_Threat_Monitor WHERE Employee_Absent > 0");
            int redCount = Convert.ToInt32(redCountObj ?? 0);

            if (redCount > 0)
            {
                _threatBadge.Text = $"RED ALERT: {redCount} UNDERSTAFFED VAULT SHIFT(S)";
                _threatBadge.BackColor = Theme.CrimsonDark;
                _threatBadge.ForeColor = Theme.CrimsonAlert;
            }
            else
            {
                _threatBadge.Text = "VAULT PERIMETER: GREEN NOMINAL";
                _threatBadge.BackColor = Theme.EmeraldDark;
                _threatBadge.ForeColor = Theme.EmeraldNominal;
            }
        }
        catch
        {
            _threatBadge.Text = "THREAT MONITOR OFFLINE";
            _threatBadge.BackColor = Theme.CrimsonDark;
            _threatBadge.ForeColor = Theme.CrimsonAlert;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _threatTimer.Stop();
            _threatTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
