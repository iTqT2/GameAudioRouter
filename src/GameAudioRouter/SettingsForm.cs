using System.Drawing.Drawing2D;
using Microsoft.Win32;
using NAudio.CoreAudioApi;

namespace GameAudioRouter;

class SettingsForm : Form
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "GameAudioRouter";
    const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    readonly Settings _settings;
    readonly Theme _t;
    readonly ComboBox _devices;
    readonly ToggleSwitch _startup;
    readonly TextBox _search;
    readonly ListView _games;
    readonly Label _gamesCount;
    readonly Button _forget;

    record DeviceItem(string Id, string Name) { public override string ToString() => Name; }

    public SettingsForm(Settings settings, Theme theme)
    {
        _settings = settings;
        _t = theme;

        Text = "Game Audio Router";
        Icon = Theme.AppIcon(new Size(32, 32));
        Font = new Font("Segoe UI", 9.75f);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 620);
        MinimumSize = new Size(480, 520);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        BackColor = _t.Background;
        ForeColor = _t.Text;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 20), ColumnCount = 1 };
        // header, device card, startup card, games header, games list (fills), footer
        foreach (var h in new[] { SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize, SizeType.Percent, SizeType.AutoSize })
            root.RowStyles.Add(new RowStyle(h, 100));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Header
        var header = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 18) };
        header.Controls.Add(new PictureBox { Image = Theme.AppIcon(new Size(48, 48)).ToBitmap(), Size = new Size(48, 48), Margin = new Padding(0, 0, 14, 0) }, 0, 0);
        var titles = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        titles.Controls.Add(new Label { Text = "Game Audio Router", Font = new Font("Segoe UI Semibold", 16f), AutoSize = true, Margin = Padding.Empty });
        titles.Controls.Add(new Label { Text = "Sends new Steam games to your chosen output on their first launch.", ForeColor = _t.SubText, AutoSize = true, Margin = new Padding(2, 2, 0, 0) });
        header.Controls.Add(titles, 1, 0);
        root.Controls.Add(header);

        // Output device card
        _devices = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240, BackColor = _t.Card, ForeColor = _t.Text, Anchor = AnchorStyles.Right };
        root.Controls.Add(Card("Output device", "Where new games' audio is sent", _devices));

        // Startup card
        _startup = new ToggleSwitch(_t) { Anchor = AnchorStyles.Right };
        root.Controls.Add(Card("Start with Windows", "Run quietly in the tray when you sign in", _startup));

        // Games header
        var gamesHeader = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Margin = new Padding(0, 16, 0, 8) };
        gamesHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        gamesHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var gamesTitle = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        gamesTitle.Controls.Add(new Label { Text = "Games", Font = new Font("Segoe UI Semibold", 11f), AutoSize = true, Margin = Padding.Empty });
        _gamesCount = new Label { ForeColor = _t.SubText, AutoSize = true, Margin = new Padding(1, 0, 0, 0) };
        gamesTitle.Controls.Add(_gamesCount);
        gamesHeader.Controls.Add(gamesTitle, 0, 0);
        _search = new TextBox { PlaceholderText = "Search games", BorderStyle = BorderStyle.None, BackColor = _t.Card, ForeColor = _t.Text, Dock = DockStyle.Fill };
        var searchFrame = new Panel { Width = 200, Height = _search.PreferredHeight + 10, BackColor = _t.Card, Padding = new Padding(8, 5, 8, 4), Anchor = AnchorStyles.Right | AnchorStyles.Bottom, Margin = Padding.Empty };
        searchFrame.Paint += (_, e) => { using var pen = new Pen(_t.Border); e.Graphics.DrawRectangle(pen, 0, 0, searchFrame.Width - 1, searchFrame.Height - 1); };
        searchFrame.Controls.Add(_search);
        gamesHeader.Controls.Add(searchFrame, 1, 0);
        root.Controls.Add(gamesHeader);

        // Games list
        _games = new ListView
        {
            View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill, OwnerDraw = true,
            BorderStyle = BorderStyle.None, BackColor = _t.Card, ForeColor = _t.Text, HeaderStyle = ColumnHeaderStyle.Nonclickable,
            Margin = Padding.Empty,
        };
        _games.Columns.Add("Game", 270);
        _games.Columns.Add("Status", 110);
        _games.Columns.Add("First seen", 120);
        _games.DrawColumnHeader += DrawHeader;
        _games.DrawItem += (_, e) => { };
        _games.DrawSubItem += DrawCell;
        var listFrame = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = _t.Border, Margin = Padding.Empty };
        listFrame.Controls.Add(_games);
        root.Controls.Add(listFrame);

        // Footer
        var footer = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Margin = new Padding(0, 12, 0, 0) };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(new Label
        {
            Text = "Forget a game to route it again on its next launch.", ForeColor = _t.SubText,
            AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty,
        }, 0, 0);
        _forget = new Button { Text = "Forget selected", AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = _t.Card, ForeColor = _t.Text, Padding = new Padding(10, 3, 10, 3), Enabled = false, Margin = Padding.Empty };
        _forget.FlatAppearance.BorderColor = _t.Border;
        footer.Controls.Add(_forget, 1, 0);
        root.Controls.Add(footer);

        Controls.Add(root);

        LoadDevices();
        RefreshGames();
        _startup.Checked = Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue(RunName) != null
            && Registry.CurrentUser.OpenSubKey(ApprovedKey)?.GetValue(RunName) is byte[] { Length: > 0 } state
            && state[0] % 2 == 0; // odd = disabled in Task Manager

        _devices.SelectedIndexChanged += (_, _) =>
        {
            _settings.TargetDeviceId = (_devices.SelectedItem as DeviceItem)?.Id;
            _settings.Save();
        };
        _startup.CheckedChanged += (_, _) => SetStartup(_startup.Checked);
        _search.TextChanged += (_, _) => RefreshGames();
        _games.SelectedIndexChanged += (_, _) => _forget.Enabled = _games.SelectedItems.Count > 0;
        _games.Resize += (_, _) => _games.Columns[0].Width = Math.Max(150, _games.ClientSize.Width - _games.Columns[1].Width - _games.Columns[2].Width);
        _forget.Click += (_, _) => ForgetSelected();

        HandleCreated += (_, _) =>
        {
            _t.ApplyNative(this);
            _t.ApplyNative(_games);
            _t.ApplyNative(_devices, "DarkMode_CFD");
        };
        Shown += (_, _) => ActiveControl = _games; // don't start with the dropdown text highlighted
    }

    /// <summary>A Windows 11 settings-style row: title + description on the left, a control on the right.</summary>
    Control Card(string title, string description, Control control)
    {
        var card = new TableLayoutPanel
        {
            ColumnCount = 2, Dock = DockStyle.Top, AutoSize = true, BackColor = _t.Card,
            Padding = new Padding(16, 12, 16, 12), Margin = new Padding(0, 0, 0, 4),
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(_t.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var text = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = Padding.Empty, Anchor = AnchorStyles.Left };
        text.Controls.Add(new Label { Text = title, AutoSize = true, Margin = Padding.Empty });
        text.Controls.Add(new Label { Text = description, ForeColor = _t.SubText, Font = new Font("Segoe UI", 8.75f), AutoSize = true, Margin = Padding.Empty });
        card.Controls.Add(text, 0, 0);
        control.Margin = new Padding(12, 0, 0, 0);
        card.Controls.Add(control, 1, 0);
        return card;
    }

    void DrawHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        using (var bg = new SolidBrush(_t.Card)) e.Graphics.FillRectangle(bg, e.Bounds);
        using (var line = new Pen(_t.Border)) e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        var r = Rectangle.Inflate(e.Bounds, -8, 0);
        TextRenderer.DrawText(e.Graphics, e.Header!.Text, Font, r, _t.SubText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }

    void DrawCell(object? sender, DrawListViewSubItemEventArgs e)
    {
        var bg = e.Item!.Selected ? _t.Selection : _t.Card;
        using (var b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);

        var r = Rectangle.Inflate(e.Bounds, -8, 0);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis;

        if (e.ColumnIndex == 1 && e.Item.Tag is (string, KnownGame g))
        {
            // Status pill
            var size = TextRenderer.MeasureText(e.SubItem!.Text, Font);
            var pill = new Rectangle(r.X, e.Bounds.Y + (e.Bounds.Height - size.Height) / 2, size.Width + 10, size.Height);
            var color = g.Routed ? _t.Accent : _t.SubText;
            if (g.Routed)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pb = new SolidBrush(Color.FromArgb(_t.Dark ? 50 : 30, _t.Accent));
                using var path = Rounded(pill, pill.Height / 2);
                e.Graphics.FillPath(pb, path);
            }
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, pill, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        TextRenderer.DrawText(e.Graphics, e.SubItem!.Text, Font, r, e.ColumnIndex == 0 ? _t.Text : _t.SubText, flags);
    }

    static GraphicsPath Rounded(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    void LoadDevices()
    {
        using var enumerator = new MMDeviceEnumerator();
        foreach (var d in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            using (d) _devices.Items.Add(new DeviceItem(d.ID, d.FriendlyName));

        _devices.SelectedItem = _devices.Items.Cast<DeviceItem>().FirstOrDefault(d => d.Id == _settings.TargetDeviceId);
    }

    /// <summary>Reloads the list; routed games first, newest first.</summary>
    public void RefreshGames()
    {
        string q = _search.Text.Trim();
        _games.BeginUpdate();
        _games.Items.Clear();
        foreach (var (key, g) in _settings.Games
                     .Where(x => q.Length == 0 || x.Value.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                     .OrderByDescending(x => x.Value.Routed).ThenByDescending(x => x.Value.FirstSeen))
        {
            _games.Items.Add(new ListViewItem(new[] { g.Name, g.Routed ? "Routed" : "Left as is", g.FirstSeen.ToString("yyyy-MM-dd") })
            {
                Tag = (key, g),
            });
        }
        _games.EndUpdate();
        _forget.Enabled = false;

        int routed = _settings.Games.Values.Count(g => g.Routed);
        _gamesCount.Text = $"{_settings.Games.Count} known · {routed} routed by this app";
    }

    void ForgetSelected()
    {
        foreach (ListViewItem item in _games.SelectedItems)
            if (item.Tag is (string key, KnownGame _)) _settings.Games.Remove(key);
        _settings.Save();
        RefreshGames();
    }

    static void SetStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        // Windows only launches Run entries marked enabled here (same value Task Manager writes).
        using var approved = Registry.CurrentUser.CreateSubKey(ApprovedKey);
        if (enabled)
        {
            key.SetValue(RunName, $"\"{Environment.ProcessPath}\"");
            approved.SetValue(RunName, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
        }
        else
        {
            key.DeleteValue(RunName, false);
            approved.DeleteValue(RunName, false);
        }
    }
}

/// <summary>Windows 11-style on/off switch.</summary>
class ToggleSwitch : Control
{
    readonly Theme _t;
    bool _checked;

    public event EventHandler? CheckedChanged;

    public bool Checked
    {
        get => _checked;
        set { if (_checked == value) return; _checked = value; Invalidate(); CheckedChanged?.Invoke(this, EventArgs.Empty); }
    }

    public ToggleSwitch(Theme theme)
    {
        _t = theme;
        Size = new Size(44, 22);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var track = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        float r = track.Height / 2;

        using var path = new GraphicsPath();
        path.AddArc(track.X, track.Y, 2 * r, 2 * r, 90, 180);
        path.AddArc(track.Right - 2 * r, track.Y, 2 * r, 2 * r, 270, 180);
        path.CloseFigure();

        if (_checked)
        {
            using var fill = new SolidBrush(_t.Accent);
            g.FillPath(fill, path);
        }
        else
        {
            using var pen = new Pen(_t.SubText, 1f);
            g.DrawPath(pen, path);
        }

        float knob = _checked ? Height - 10 : Height - 12;
        float x = _checked ? track.Right - knob - 5 : track.X + 5;
        using var knobBrush = new SolidBrush(_checked ? (_t.Dark ? Color.Black : Color.White) : _t.SubText);
        g.FillEllipse(knobBrush, x, (Height - knob) / 2f, knob, knob);
    }
}
