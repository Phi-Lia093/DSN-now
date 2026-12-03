namespace DSNWallpaper;

internal sealed class SettingsForm : Form
{
    private readonly NumericUpDown _poll;
    private readonly CheckBox _signals;
    private readonly CheckBox _orbits;
    private readonly CheckBox _autostart;
    private readonly CheckBox _devtools;
    private readonly Action<Settings> _onSave;

    public SettingsForm(Settings current, Action<Settings> onSave)
    {
        _onSave = onSave;

        Text = "DSN Wallpaper Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        ClientSize = new Size(440, 330);
        BackColor = Color.FromArgb(24, 26, 30);
        ForeColor = Color.FromArgb(225, 232, 240);
        Font = new Font("Segoe UI", 9.5f);
        Icon = AppIcon.Get();

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 18, 20, 12),
            ColumnCount = 2,
            RowCount = 6,
            BackColor = BackColor,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        for (var i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(MakeLabel("Refresh interval (seconds)"), 0, 0);
        _poll = new NumericUpDown
        {
            Minimum = 5,
            Maximum = 60,
            Value = Math.Clamp(current.PollSeconds, 5, 60),
            Width = 90,
            Anchor = AnchorStyles.Left,
            BackColor = Color.FromArgb(38, 41, 46),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        layout.Controls.Add(_poll, 1, 0);

        _signals = MakeCheck("Show antenna signal effects", current.ShowSignals);
        layout.Controls.Add(_signals, 0, 1);
        layout.SetColumnSpan(_signals, 2);

        _orbits = MakeCheck("Show orbit decoration", current.ShowOrbits);
        layout.Controls.Add(_orbits, 0, 2);
        layout.SetColumnSpan(_orbits, 2);

        _autostart = MakeCheck("Start with Windows", current.StartWithWindows);
        layout.Controls.Add(_autostart, 0, 3);
        layout.SetColumnSpan(_autostart, 2);

        _devtools = MakeCheck("Enable developer tools (restart required)", current.DevTools);
        layout.Controls.Add(_devtools, 0, 4);
        layout.SetColumnSpan(_devtools, 2);

        var hint = new Label
        {
            Text = "Click antennas directly on the desktop, or use Open Interactive Panel from the tray.\r\n" +
                   "Refresh pauses automatically for fullscreen apps and the lock screen.",
            AutoSize = false,
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(140, 152, 166),
            Font = new Font("Segoe UI", 8.5f),
            Padding = new Padding(0, 10, 0, 0),
        };
        layout.Controls.Add(hint, 0, 5);
        layout.SetColumnSpan(hint, 2);

        Controls.Add(layout);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 20, 10),
            BackColor = Color.FromArgb(20, 22, 26),
        };
        var cancel = new Button { Text = "Cancel", Width = 88, Height = 30, DialogResult = DialogResult.Cancel };
        var ok = new Button { Text = "Save", Width = 88, Height = 30 };
        ok.Click += (_, _) =>
        {
            var next = current.Clone();
            next.PollSeconds = (int)_poll.Value;
            next.ShowSignals = _signals.Checked;
            next.ShowOrbits = _orbits.Checked;
            next.StartWithWindows = _autostart.Checked;
            next.DevTools = _devtools.Checked;
            next.Normalize();
            next.Save();
            _onSave(next);
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        Controls.Add(buttons);

        AcceptButton = ok;
        CancelButton = cancel;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeMethods.EnableDarkTitleBar(Handle);
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        ForeColor = Color.FromArgb(225, 232, 240),
    };

    private static CheckBox MakeCheck(string text, bool value) => new()
    {
        Text = text,
        Checked = value,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        ForeColor = Color.FromArgb(225, 232, 240),
    };
}
