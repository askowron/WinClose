using QRCoder;

namespace WinClose;

/// <summary>
/// Zdalne sterowanie: stan usługi WinCloseRemote, instalacja/start/stop (przez UAC)
/// oraz kod QR parowania dla WinCloseRemote (nazwa komputera, adres LAN, token, opcjonalnie relay).
/// </summary>
internal sealed class RemoteForm : Form
{
    private readonly Label _lblStatus;
    private readonly Label _lblRelay;
    private readonly PictureBox _qr;
    private readonly Label _lblNoQr;
    private string? _lastPayload;
    private readonly Label _lblAddress;
    private readonly Label _lblHint;
    private readonly Label _lblNote;
    private readonly ModernButton _btnInstall;
    private readonly ModernButton _btnUninstall;
    private readonly ModernButton _btnToggle;
    private readonly ModernButton _btnNewCode;
    private readonly ModernButton _btnClose;
    private readonly System.Windows.Forms.Timer _timer;

    private static Lang T => L.Current;

    public RemoteForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        SuspendLayout();

        Text = "WinClose";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 660);
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.TextFont(9.5f);
        Icon = Theme.CreateAppIcon();
        DoubleBuffered = true;

        var badge = new IconBadge { Location = new Point(24, 20), Size = new Size(46, 46), Glyph = Theme.GlyphPhone };
        var title = new Label
        {
            Font = Theme.Semibold(15), AutoSize = true, Location = new Point(82, 18), Text = T.Remote,
        };
        var subtitle = new Label
        {
            Font = Theme.TextFont(9), ForeColor = Theme.SubText, AutoSize = true,
            Location = new Point(84, 48), Text = T.RemoteSub,
        };

        _lblStatus = new Label
        {
            Font = Theme.Semibold(10), AutoSize = true, Location = new Point(24, 84),
        };
        _lblRelay = new Label
        {
            Font = Theme.TextFont(9), ForeColor = Theme.SubText, AutoSize = true, Location = new Point(24, 108),
        };

        _btnInstall = new ModernButton
        {
            Kind = ButtonKind.Primary, Radius = 10, Font = Theme.Semibold(10),
            Location = new Point(24, 136), Size = new Size(172, 40), Text = T.InstallService,
        };
        _btnInstall.Click += (_, _) => RunElevated("--install-service");

        _btnUninstall = new ModernButton
        {
            Kind = ButtonKind.Secondary, Radius = 10, Font = Theme.Semibold(10),
            Location = new Point(204, 136), Size = new Size(172, 40), Text = T.UninstallService,
        };
        _btnUninstall.Click += (_, _) => RunElevated("--uninstall-service");

        _btnToggle = new ModernButton
        {
            Kind = ButtonKind.Secondary, Radius = 10, Font = Theme.Semibold(10),
            Location = new Point(24, 184), Size = new Size(172, 36),
        };
        _btnToggle.Click += (_, _) => RunElevated(
            ServiceManager.QueryState() == ServiceStateKind.Running ? "--stop-service" : "--start-service");

        _btnNewCode = new ModernButton
        {
            Kind = ButtonKind.Ghost, Radius = 10, Font = Theme.Semibold(9.5f),
            Location = new Point(204, 184), Size = new Size(172, 36), Text = T.NewPairCode,
        };
        _btnNewCode.Click += (_, _) => NewPairCode();

        // Kod QR na białym tle (kontrast potrzebny do skanowania).
        // Widoczny dopiero po zainstalowaniu usługi; wcześniej w jego miejscu komunikat.
        _qr = new PictureBox
        {
            Location = new Point(76, 236), Size = new Size(248, 248),
            BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.StretchImage,
            Visible = false,
        };
        _lblNoQr = new Label
        {
            Font = Theme.Semibold(11), ForeColor = Theme.SubText,
            Location = new Point(76, 236), Size = new Size(248, 248),
            BackColor = Theme.Surface, BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleCenter,
        };

        _lblAddress = new Label
        {
            Font = Theme.Semibold(10), AutoSize = true, Location = new Point(24, 496),
        };
        _lblHint = new Label
        {
            Font = Theme.TextFont(9.5f), ForeColor = Theme.SubText,
            Location = new Point(24, 522), Size = new Size(352, 36),
        };
        _lblNote = new Label
        {
            Font = Theme.TextFont(8.5f), ForeColor = Theme.Warning,
            Location = new Point(24, 560), Size = new Size(352, 36),
        };
        _lblNote.Text = T.RemoteNote;
        _lblHint.Text = $"{T.PairHint} · {T.AdminHint}";

        _btnClose = new ModernButton
        {
            Kind = ButtonKind.Primary, Radius = 10, Font = Theme.Semibold(10.5f),
            Location = new Point(24, 604), Size = new Size(352, 40), Text = T.Close,
        };
        _btnClose.Click += (_, _) => Close();

        Controls.AddRange([badge, title, subtitle, _lblStatus, _lblRelay,
                           _btnInstall, _btnUninstall, _btnToggle, _btnNewCode,
                           _qr, _lblNoQr, _lblAddress, _lblHint, _lblNote, _btnClose]);

        _timer = new System.Windows.Forms.Timer { Interval = 1500 };
        _timer.Tick += (_, _) => RefreshStatus();
        _timer.Start();

        RefreshStatus();
        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.DarkTitleBar(Handle, Theme.Bg);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _qr.Image?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void RefreshStatus()
    {
        var state = ServiceManager.QueryState();
        _lblStatus.Text = state switch
        {
            ServiceStateKind.Running => T.SvcRunning,
            ServiceStateKind.Stopped => T.SvcStopped,
            ServiceStateKind.NotInstalled => T.SvcNotInstalled,
            _ => T.SvcUnknown,
        };
        _lblStatus.ForeColor = state == ServiceStateKind.Running ? Theme.Accent : Theme.Text;

        bool relay = RemoteConfig.Relay is not null;
        _lblRelay.Text = relay ? T.RelayOn : T.RelayOff;

        _btnInstall.Enabled = state == ServiceStateKind.NotInstalled;
        _btnUninstall.Enabled = state != ServiceStateKind.NotInstalled;
        _btnToggle.Enabled = state != ServiceStateKind.NotInstalled;
        _btnToggle.Text = state == ServiceStateKind.Running ? T.StopService : T.StartService;
        _btnToggle.Invalidate();

        // Kod QR pokazujemy tylko, gdy usługa jest zainstalowana, uruchomiona i ma token maszynowy.
        bool installed = state != ServiceStateKind.NotInstalled;
        bool showQr = state == ServiceStateKind.Running && RemoteConfig.MachineToken is not null;
        _qr.Visible = showQr;
        _lblNoQr.Visible = !showQr;
        _lblNoQr.Text = !installed
            ? $"{T.SvcNotInstalled}\n{T.InstallService}"
            : state == ServiceStateKind.Stopped
                ? $"{T.SvcStopped}\n{T.StartService}"
                : $"{T.SvcUnknown}\n{T.StartService}";
        _btnNewCode.Enabled = showQr;
        _lblHint.Text = showQr
            ? $"{T.PairHint} · {T.AdminHint}"
            : T.AdminHint;

        if (showQr) RefreshQr();

        // Adres pod kodem QR – odświeżany razem ze statusem (zmiana sieci DHCP itp.)
        _lblAddress.Text = $"{T.Address}: {RemoteConfig.ComputerName} · {RemoteConfig.GetLanIp()}:{RemoteConfig.Port}";
    }

    private void RefreshQr()
    {
        try
        {
            string payload = RemoteConfig.BuildPayloadForThisComputer();
            if (payload == _lastPayload && _qr.Image is not null) return;
            _lastPayload = payload;
            using var gen = new QRCodeGenerator();
            using var code = gen.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
            using var qr = new QRCode(code);
            var bmp = qr.GetGraphic(12, Color.Black, Color.White, drawQuietZones: true);
            _qr.Image?.Dispose();
            _qr.Image = bmp;
        }
        catch (Exception ex)
        {
            _lblAddress.Text = ex.Message;
        }
    }

    /// <summary>Operacja wymagająca administratora: gdy UI nie jest podwyższone – ponowne uruchomienie przez UAC.</summary>
    private void RunElevated(string arguments)
    {
        if (ServiceManager.IsAdministrator())
        {
            // Odporność: UI uruchomione jako administrator (rzadko) – wykonaj tutaj przez CLI tej samej instancji.
            var (ok, message) = arguments switch
            {
                "--install-service" => InstallHere(),
                "--uninstall-service" => ServiceManager.Uninstall(),
                "--start-service" => ServiceManager.Start(),
                "--stop-service" => ServiceManager.Stop(),
                _ => (false, arguments),
            };
            if (!ok)
                MessageBox.Show(this, message, T.Remote, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshStatus();
            return;
        }

        if (!ServiceManager.RelaunchElevated(arguments))
            MessageBox.Show(this, T.AdminHint, T.Remote, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        // Status odświeży timer po zakończeniu podwyższonego procesu.
    }

    private (bool Ok, string Message) InstallHere()
    {
        try { RemoteConfig.GetOrCreateMachineToken(); }
        catch (Exception ex) { return (false, ex.Message); }
        return ServiceManager.Install(Environment.ProcessPath!);
    }

    private void NewPairCode()
    {
        // Nowy kod ma sens tylko z zainstalowaną usługą (token maszynowy w HKLM);
        // przycisk jest wtedy wyłączony, a kod QR niewidoczny.
        if (ServiceManager.QueryState() == ServiceStateKind.NotInstalled) return;
        _lastPayload = null; // po rotacji wymuś ponowne wygenerowanie obrazu QR
        RunElevated("--rotate-token");
    }
}
