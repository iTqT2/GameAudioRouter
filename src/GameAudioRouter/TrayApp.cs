using System.Diagnostics;
using NAudio.CoreAudioApi;

namespace GameAudioRouter;

class TrayApp : ApplicationContext
{
    readonly Settings _settings = Settings.Load();
    readonly NotifyIcon _tray;
    readonly ToolStripMenuItem _pauseItem;
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };

    /// <summary>Game folders on their first launch: every new audio process from them gets routed until the game closes.</summary>
    readonly HashSet<string> _firstRun = new();
    /// <summary>Audio-session PIDs already looked at (so each process is checked once).</summary>
    HashSet<uint> _seenPids = new();
    SettingsForm? _form;

    public TrayApp()
    {
        _pauseItem = new ToolStripMenuItem("Pause", null, (_, _) => SetPaused(!_settings.Paused)) { Checked = _settings.Paused };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings...", null, (_, _) => ShowSettings());
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = Theme.AppIcon(SystemInformation.SmallIconSize),
            Text = "Game Audio Router",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => ShowSettings();

        _timer.Tick += (_, _) => Tick();
        _timer.Start();

        if (_settings.TargetDeviceId == null) ShowSettings();
    }

    void SetPaused(bool paused)
    {
        _settings.Paused = _pauseItem.Checked = paused;
        _settings.Save();
    }

    void ShowSettings()
    {
        if (_form is { IsDisposed: false }) { _form.Activate(); return; }
        _form = new SettingsForm(_settings, Theme.Current());
        _form.Show();
    }

    void Tick()
    {
        try { Scan(); }
        catch (Exception ex) { Log(ex.ToString()); }
    }

    void Scan()
    {
        if (_settings.Paused || _settings.TargetDeviceId is not string target) return;

        if (_firstRun.Count > 0) _firstRun.IntersectWith(RunningGameFolders());

        var seenNow = new HashSet<uint>();
        using var enumerator = new MMDeviceEnumerator();
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            using (device)
            {
                var sessions = device.AudioSessionManager.Sessions;
                for (int i = 0; i < sessions.Count; i++)
                {
                    uint pid = sessions[i].GetProcessID;
                    if (pid == 0 || !seenNow.Add(pid) || _seenPids.Contains(pid)) continue;
                    Handle(pid, target);
                }
            }
        }
        _seenPids = seenNow;
    }

    void Handle(uint pid, string target)
    {
        if (ProcessInfo.PathOf(pid) is not string exe || Steam.GameFolder(exe) is not string folder) return;
        string key = folder.ToLowerInvariant();

        if (!_settings.Games.ContainsKey(key))
        {
            var game = new KnownGame { Name = Path.GetFileName(folder), FirstSeen = DateTime.Now };
            _settings.Games[key] = game;

            // Never override a choice the user already made for this exe.
            game.Routed = AudioPolicy.GetAppOutput(pid) == null;
            _settings.Save();
            if (_form is { IsDisposed: false }) _form.RefreshGames();
            if (!game.Routed) return;

            _firstRun.Add(key);
            _tray.ShowBalloonTip(3000, "Game Audio Router", $"{game.Name} → {DeviceName(target)}", ToolTipIcon.Info);
        }

        if (_firstRun.Contains(key))
        {
            AudioPolicy.SetAppOutput(pid, target);
            Log($"Routed {exe} (pid {pid})");
        }
    }

    static HashSet<string> RunningGameFolders()
    {
        var result = new HashSet<string>();
        foreach (var p in Process.GetProcesses())
        {
            using (p)
                if (ProcessInfo.PathOf((uint)p.Id) is string exe && Steam.GameFolder(exe) is string folder)
                    result.Add(folder.ToLowerInvariant());
        }
        return result;
    }

    static string DeviceName(string id)
    {
        try { using var e = new MMDeviceEnumerator(); using var d = e.GetDevice(id); return d.FriendlyName; }
        catch { return "selected device"; }
    }

    static void Log(string message)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameAudioRouter");
        Directory.CreateDirectory(dir);
        File.AppendAllText(Path.Combine(dir, "log.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }
}
