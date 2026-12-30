using FancyZonesHotkeys.Core;

namespace FancyZonesHotkeys.UI;

// Only associates this app's shortcuts with existing displays. No layout editing or snapping.
internal sealed class DisplayAssignmentForm : Form
{
    private readonly DisplayAssignments _assignments;
    private readonly List<MonitorInfo> _screens;
    private readonly List<(ActionDefinition Action, ComboBox Choice)> _rows = new();
    private readonly List<Badge> _badges = new();

    public DisplayAssignmentForm(DisplayAssignments assignments)
    {
        SuspendLayout();
        _assignments = assignments;
        _screens = MonitorManager.GetAllMonitors().OrderBy(m => m.DisplayNumber).ToList();
        Text = "FancyZones Hotkeys  ·  모니터 지정";
        Font = new Font("Malgun Gothic", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(500, 490);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = MinimizeBox = false;
        BackColor = Color.White;

        var title = new Label { Text = "단축키별 모니터 지정", Font = new Font(Font.FontFamily, 15, FontStyle.Bold),
            Location = new Point(22, 16), Size = new Size(450, 34) };
        var hint = new Label { Text = "각 화면에 표시된 번호를 선택한 뒤 저장하세요.",
            Location = new Point(24, 57), Size = new Size(468, 42), ForeColor = Color.FromArgb(64, 75, 94) };
        if (!assignments.Options.ShowBadges) hint.Text = "모니터 번호를 선택한 뒤 저장하세요.";
        if (!assignments.Options.UseSavedBindings) hint.Text = "파일 지정 모드입니다. presets.yaml의 monitor를 변경하세요.";
        var list = new Panel { Location = new Point(20, 99), Size = new Size(466, 320), AutoScroll = true };
        Controls.AddRange([title, hint, list]);
        foreach (var action in assignments.Shortcuts)
        {
            int y = _rows.Count * 40;
            var label = new Label { Text = action.Hotkey, Location = new Point(4, y + 4), Size = new Size(150, 28) };
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = action.Hotkey,
                Location = new Point(160, y), Width = 276 };
            var saved = assignments.Get(action);
            var match = assignments.Target(action, _screens);
            combo.Items.Add($"설정 파일 기본값  ·  #{action.Monitor}");
            foreach (var m in _screens)
                combo.Items.Add($"#{m.DisplayNumber}    {m.Bounds.Width} × {m.Bounds.Height}" + (m.IsPrimary ? "  (주)" : ""));
            if (saved != null && match == null)
            {
                combo.Items.Add($"#{saved.Number}   연결 끊김");
                combo.SelectedIndex = combo.Items.Count - 1;
            }
            else combo.SelectedIndex = saved == null ? 0 : _screens.IndexOf(match!) + 1;
            combo.SelectedIndexChanged += (_, _) => UpdateBadges();
            _rows.Add((action, combo));
            list.Controls.AddRange([label, combo]);
        }
        if (_rows.Count == 0)
            list.Controls.Add(new Label { Text = "설정 파일에 모니터 번호가 지정된 단축키가 없습니다.", AutoSize = true });
        list.Enabled = assignments.Options.UseSavedBindings;
        var cancel = new Button { Text = "취소", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(264, 435, 98, 36) };
        var save = new Button { Text = "저장", Bounds = new Rectangle(373, 435, 102, 36), Enabled = _rows.Count > 0 && list.Enabled };
        save.Click += (_, _) => SaveBindings();
        Controls.AddRange([cancel, save]);
        AcceptButton = save;
        CancelButton = cancel;
        ResumeLayout(true);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!_assignments.Options.ShowBadges) return;
        foreach (var screen in _screens)
        {
            var badge = new Badge();
            _badges.Add(badge);
            badge.Show(this);
            var area = screen.WorkArea;
            badge.Location = new Point(area.Left + 22, area.Top + 22);
        }
        UpdateBadges();
    }

    private void UpdateBadges()
    {
        for (int i = 0; i < _badges.Count; i++)
        {
            var screen = _screens[i];
            var keys = _rows.Where(row => row.Choice.SelectedIndex == i + 1 ||
                (row.Choice.SelectedIndex == 0 && row.Action.Monitor == screen.DisplayNumber.ToString()))
                .Select(row => row.Action.Hotkey);
            _badges[i].SetText(screen.DisplayNumber, string.Join("   ", keys));
        }
    }

    private void SaveBindings()
    {
        try
        {
            var live = MonitorManager.GetAllMonitors();
            if (live.Count != _screens.Count || _screens.Any(m => !live.Any(n => n.DeviceName == m.DeviceName &&
                    n.Instance == m.Instance && n.Model == m.Model && n.Bounds == m.Bounds && n.IsPrimary == m.IsPrimary)))
                throw new InvalidOperationException("모니터 구성이 변경되었습니다. 창을 닫고 다시 열어 주세요.");
            var bindings = _assignments.CopyBindings();
            foreach (var (action, choice) in _rows)
            {
                int index = choice.SelectedIndex - 1;
                if (index < 0) { bindings.Remove(action.Hotkey); continue; }
                bindings[action.Hotkey] = index < _screens.Count
                    ? DisplayBinding.Capture(action.Monitor, _screens[index], _screens.Count)
                    : _assignments.Get(action)!;
            }
            _assignments.Save(bindings);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private sealed class Badge : Form
    {
        private readonly Label _number = new() { AutoSize = true, Font = new Font("Segoe UI", 24, FontStyle.Bold) };
        private readonly Label _keys = new() { AutoSize = true, Font = new Font("Segoe UI", 11), MaximumSize = new Size(430, 0) };
        protected override bool ShowWithoutActivation => true;

        public Badge()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(23, 33, 50);
            ForeColor = Color.White;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(18, 10, 18, 16) };
            panel.Controls.AddRange([_number, _keys]);
            Controls.Add(panel);
        }

        public void SetText(int number, string keys)
        {
            _number.Text = $"#{number}";
            _keys.Text = keys.Length == 0 ? "지정된 단축키 없음" : keys;
        }
    }
}
