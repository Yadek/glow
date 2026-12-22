using Glow.Localization;
using Glow.Monitors;
using Glow.NightShift;
using Glow.Settings;
using Glow.Startup;
using Glow.Update;
using Microsoft.Win32;

namespace Glow.UI;

internal sealed class TrayContext : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly TrayMenu _menu = new();
    private readonly DisplayManager _displays = new();
    private readonly BrightnessPopup _popup;
    private readonly int _iconSize = Math.Clamp(SystemInformation.SmallIconSize.Width, 16, 64);
    private readonly System.Windows.Forms.Timer _animation = new() { Interval = 160 };
    private readonly System.Windows.Forms.Timer _startup = new() { Interval = 4000 };
    private System.Threading.Timer? _resumeRetry;
    private double _phase;
    private bool _checking;
    private volatile bool _closing;
    private GlowDialog? _dialog;

    public TrayContext()
    {
        _popup = new BrightnessPopup(_displays);
        _ = _popup.Handle; // marshal SystemEvents onto this WinForms thread
        _popup.SettingsRequested += ShowSettings;
        _menu.Opening += (_, _) =>
        {
            Theme.Refresh();
            _menu.UpdateColors();
            _menu.Startup.Checked = StartupManager.IsEnabled();
            _menu.Night.CheckState = NightMode.AllEnabled switch
            {
                true => CheckState.Checked, false => CheckState.Unchecked, null => CheckState.Indeterminate
            };
            _menu.Animation.Checked = AppSettings.AnimateTrayIcon;
            _menu.Animation.Enabled = Theme.MotionAllowed;
            _menu.Updates.Enabled = !_checking;
        };
        _menu.Night.Click += (_, _) => NightMode.ToggleAll();
        _menu.Startup.Click += (_, _) => ChangeStartup(!_menu.Startup.Checked);
        _menu.Animation.Click += (_, _) => ChangeAnimation(!_menu.Animation.Checked);
        _menu.Settings.Click += (_, _) => ShowSettings();
        _menu.Updates.Click += async (_, _) => await CheckAsync(true);
        _menu.Quit.Click += (_, _) => Quit();
        GlowIcon.Refresh();
        _tray = new NotifyIcon
        {
            Icon = GlowIcon.Create(_iconSize), Text = Strings.TrayTooltip, Visible = true, ContextMenuStrip = _menu
        };
        _tray.MouseClick += (_, e) =>
        {
            if (_dialog != null) { _dialog.Activate(); return; }
            if (e.Button == MouseButtons.Left) _popup.ToggleFromTray();
            if (e.Button == MouseButtons.Middle) NightMode.ToggleAll();
        };
        _animation.Tick += (_, _) =>
        {
            _phase += 0.18;
            SetIcon(GlowIcon.Create(_iconSize, .5 - .5 * Math.Cos(_phase)));
        };
        _animation.Enabled = AppSettings.AnimateTrayIcon && Theme.MotionAllowed;

        NightMode.Initialize();
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        SystemEvents.SessionSwitch += SessionChanged;
        SystemEvents.SessionEnding += SessionEnding;
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
        _startup.Tick += async (_, _) => { _startup.Stop(); await CheckAsync(false); };
        if (BuildInfo.AutoUpdateCheckEnabled) _startup.Start();
    }

    private void SetIcon(Icon icon)
    {
        var old = _tray.Icon;
        _tray.Icon = icon;
        old?.Dispose();
    }

    private void ChangeAnimation(bool enabled)
    {
        AppSettings.AnimateTrayIcon = enabled;
        ResetAnimation();
    }

    private void ResetAnimation()
    {
        GlowIcon.Refresh();
        _animation.Enabled = AppSettings.AnimateTrayIcon && Theme.MotionAllowed;
        if (!_animation.Enabled) SetIcon(GlowIcon.Create(_iconSize));
    }

    private bool ChangeStartup(bool enabled)
    {
        try { StartupManager.SetEnabled(enabled); }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
        bool actual = StartupManager.IsEnabled();
        if (actual != enabled) ShowNotice(Strings.StartupFailed);
        return actual;
    }

    private void ShowSettings()
    {
        if (_dialog != null) { _dialog.Activate(); return; }
        Theme.Refresh();
        using var form = GlowDialog.Preferences(Updater.CurrentVersion.ToString(), StartupManager.IsEnabled(),
            AppSettings.AnimateTrayIcon, ChangeStartup, ChangeAnimation, _checking);
        if (Present(form) == DialogResult.Retry) _ = CheckAsync(true);
    }

    private DialogResult Present(GlowDialog form)
    {
        var previous = _dialog;
        _dialog = form;
        try { return form.ShowDialog(previous); }
        finally { _dialog = previous; }
    }

    private DialogResult ShowNotice(string title, string body = "", bool confirm = false)
    {
        Theme.Refresh();
        using var notice = GlowDialog.Notice(title, body, confirm);
        return Present(notice);
    }

    private async Task CheckAsync(bool manual)
    {
        if (_checking || _closing) return;
        _checking = true;
        _tray.Text = _menu.Updates.Text = Strings.Checking;
        _dialog?.UpdateState(true, Strings.Checking);
        try
        {
            Updater.UpdateInfo? info;
            try { info = await Updater.CheckAsync(); }
            catch (Exception)
            {
                if (manual && !_closing) ShowNotice(Strings.CheckFailed, Strings.RetryHint);
                return;
            }
            if (_closing) return;
            if (info == null)
            {
                if (manual) ShowNotice(Strings.UpToDate, $"Glow {Updater.CurrentVersion}");
                return;
            }
            if (ShowNotice(Strings.UpdateAvailable(info.Tag), Strings.InstallerNotice, true) != DialogResult.Yes || _closing)
                return;

            _tray.Text = _menu.Updates.Text = Strings.Downloading;
            _dialog?.UpdateState(true, Strings.Downloading);
            string? installer = await Updater.DownloadAsync(info);
            if (_closing) return;
            if (installer == null) { ShowNotice(Strings.UpdateDownloadFailed, Strings.RetryHint); return; }
            try { Updater.LaunchInstaller(installer); }
            catch (Exception)
            {
                try { File.Delete(installer); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                ShowNotice(Strings.UpdateDownloadFailed);
                return;
            }
            Quit();
        }
        finally
        {
            _checking = false;
            if (!_closing)
            {
                _tray.Text = Strings.TrayTooltip;
                _menu.Updates.Text = Strings.CheckUpdates;
                _dialog?.UpdateState(false, Strings.CheckUpdates);
            }
        }
    }

    private void Post(Action action)
    {
        try { _popup.BeginInvoke(() => { if (!_closing) action(); }); }
        catch (InvalidOperationException) { /* already exiting */ }
    }

    private void PreferenceChanged(object sender, UserPreferenceChangedEventArgs e) =>
        Post(() => { Theme.Refresh(); ResetAnimation(); });

    private void DisplayChanged(object? sender, EventArgs e)
    {
        if (_closing) return;
        _displays.Invalidate();
        NightMode.Reapply();
        Post(() => { if (_popup.Visible) _popup.Scan(false); });
    }

    private void PowerChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (_closing || e.Mode != PowerModes.Resume) return;
        DisplayChanged(sender, e);
        _resumeRetry?.Dispose();
        _resumeRetry = new System.Threading.Timer(_ => Post(NightMode.Reapply), null, 3000, Timeout.Infinite);
    }

    private void SessionChanged(object sender, SessionSwitchEventArgs e)
    {
        if (_closing) return;
        if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect) NightMode.Reapply();
    }

    private void SessionEnding(object sender, SessionEndingEventArgs e)
    {
        NightMode.Flush();
        NightMode.RestoreNeutral();
    }

    private async void Quit()
    {
        if (_closing) return;
        _closing = true;
        _tray.Visible = false;
        _popup.Dismiss();
        _dialog?.Close();
        _resumeRetry?.Dispose();
        NightMode.Flush();
        try { await _displays.DisposeAsync().WaitAsync(TimeSpan.FromSeconds(2)); }
        catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
        NightMode.RestoreNeutral();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _closing = true;
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            SystemEvents.PowerModeChanged -= PowerChanged;
            SystemEvents.SessionSwitch -= SessionChanged;
            SystemEvents.SessionEnding -= SessionEnding;
            SystemEvents.UserPreferenceChanged -= PreferenceChanged;
            _resumeRetry?.Dispose();
            _animation.Dispose();
            _startup.Dispose();
            _tray.Icon?.Dispose();
            _tray.Dispose();
            _menu.Dispose();
            _popup.Dispose();
            _displays.Dispose();
        }
        base.Dispose(disposing);
    }
}
