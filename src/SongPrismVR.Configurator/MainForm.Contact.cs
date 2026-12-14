using System.Globalization;
using System.Runtime.InteropServices;
using SongPrismVR.Core;

namespace SongPrismVR.Configurator;

internal sealed partial class MainForm
{
    private readonly TabPage _contactTab = new() { Tag = "TabContact", AutoScroll = true };
    private readonly CheckBox _contact = TaggedCheckBox("ContactEnable");
    private readonly CheckBox _body = TaggedCheckBox("ContactBodyEnable");
    private readonly CheckBox _markers = TaggedCheckBox("ContactMarkers");
    private readonly CheckBox _vibration = TaggedCheckBox("ContactVibration");
    private readonly CheckBox _motion = TaggedCheckBox("ContactMotion");
    private readonly TextBox _amplitude = new(), _milliseconds = new();
    private readonly ResponseEditor _head = new(), _chest = new(), _thighs = new(), _pelvis = new();

    private sealed class ResponseEditor
    {
        private readonly TextBox _strength = new(), _duration = new(), _range = new(),
            _tilt = new(), _stretch = new();

        public TabPage Build(string key)
        {
            TabPage page = new() { Tag = key, AutoScroll = true };
            var grid = Grid();
            AddRow(grid, "ContactStrength", _strength);
            AddRow(grid, "ContactDuration", _duration);
            AddRow(grid, "ContactRange", _range);
            AddRow(grid, "ContactTilt", _tilt);
            AddRow(grid, "ContactStretch", _stretch);
            page.Controls.Add(grid);
            return page;
        }

        public void Apply(ContactResponse r)
        {
            _strength.Text = FormatNumber(r.StrengthPercent);
            _duration.Text = FormatNumber(r.DurationMultiplier);
            _range.Text = FormatNumber(r.RangePercent);
            _tilt.Text = FormatNumber(r.TiltPercent);
            _stretch.Text = FormatNumber(r.StretchPercent);
        }

        public ContactResponse Read() => new()
        {
            StrengthPercent = ReadNumber(_strength),
            DurationMultiplier = ReadNumber(_duration),
            RangePercent = ReadNumber(_range),
            TiltPercent = ReadNumber(_tilt),
            StretchPercent = ReadNumber(_stretch)
        };
    }

    private static string FormatNumber(double number) => number.ToString("R", CultureInfo.InvariantCulture);
    private static double ReadNumber(TextBox box) =>
        ContactSettings.TryParseNumber(box.Text, out double value)
            ? value : throw new InvalidDataException(UiText.Get("ContactInvalid"));

    private void AddContactTab(TabControl tabs)
    {
        var grid = Grid();
        AddRow(grid, "TabContact", Flow(_contact, _motion, _markers));
        AddRow(grid, "ContactBodyParts", _body);
        AddRow(grid, "ContactHaptic", _vibration);
        AddRow(grid, "ContactPower", _amplitude);
        AddRow(grid, "ContactTime", _milliseconds);
        TabControl regions = new() { Dock = DockStyle.Top, Height = 288 };
        regions.TabPages.Add(_head.Build("ContactHead"));
        regions.TabPages.Add(_chest.Build("ContactChest"));
        regions.TabPages.Add(_thighs.Build("ContactThighs"));
        regions.TabPages.Add(_pelvis.Build("ContactPelvis"));
        _contactTab.Controls.Add(regions);
        _contactTab.Controls.Add(grid);
        tabs.TabPages.Add(_contactTab);
        SetAccess(false);
        tabs.Selecting += (_, e) =>
        {
            if (e.TabPage != _contactTab) return;
            bool allowed = ContactConsent.IsAccepted() || ShowContactNotice();
            SetAccess(allowed);
            e.Cancel = !allowed;
        };
        var guard = new System.Windows.Forms.Timer { Interval = 500 };
        guard.Tick += (_, _) =>
        {
            if (tabs.SelectedTab != _contactTab || ContactConsent.IsAccepted()) return;
            SetAccess(false);
            tabs.SelectedTab = _inputTab;
        };
        tabs.Selected += (_, _) => guard.Enabled = tabs.SelectedTab == _contactTab;
        Disposed += (_, _) => guard.Dispose();

        void SetAccess(bool allowed) => regions.Enabled = grid.Enabled = allowed;
    }

    private void ApplyContact(ContactSettings value)
    {
        _contact.Checked = value.Enabled;
        _markers.Checked = value.ShowLocations;
        _vibration.Checked = value.HapticsEnabled;
        _motion.Checked = value.MotionEnabled;
        _amplitude.Text = FormatNumber(value.HapticStrengthPercent);
        _milliseconds.Text = FormatNumber(value.HapticDurationMs);
        _body.Checked = value.BodyEnabled;
        _head.Apply(value.Head);
        _chest.Apply(value.Chest);
        _thighs.Apply(value.Thighs);
        _pelvis.Apply(value.Pelvis);
    }

    private ContactSettings ReadContact()
    {
        if (!ContactConsent.IsAccepted()) return new();
        ContactSettings value = new()
        {
            Enabled = _contact.Checked,
            MotionEnabled = _motion.Checked,
            ShowLocations = _markers.Checked,
            HapticsEnabled = _vibration.Checked,
            HapticStrengthPercent = ReadNumber(_amplitude),
            HapticDurationMs = ReadNumber(_milliseconds),
            BodyEnabled = _body.Checked,
            Head = _head.Read(),
            Chest = _chest.Read(),
            Thighs = _thighs.Read(),
            Pelvis = _pelvis.Read()
        };
        if (!value.IsValid()) throw new InvalidDataException(UiText.Get("ContactInvalid"));
        return value;
    }

    private bool ShowContactNotice()
    {
        using var dialog = new Form
        {
            StartPosition = FormStartPosition.CenterParent, Text = UiText.Get("ContactTitle"),
            FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
            ClientSize = new Size(660, 440), AutoScaleMode = AutoScaleMode.Dpi,
            Padding = new Padding(20), ShowInTaskbar = false
        };
        using Font bodyFont = new(Font.FontFamily, 11);
        using Font emphasis = new(bodyFont, FontStyle.Bold);
        var notice = new RichTextBox
        {
            Dock = DockStyle.Fill, ReadOnly = true, Font = bodyFont, DetectUrls = false,
            ScrollBars = RichTextBoxScrollBars.Vertical, BackColor = SystemColors.Window
        };
        bool bold = false;
        foreach (string part in UiText.Get("ContactNotice").Split("**"))
        {
            notice.SelectionFont = bold ? emphasis : bodyFont;
            notice.AppendText(part);
            bold = !bold;
        }
        var hint = new Label { Text = UiText.Get("ContactHint"), AutoSize = true, Dock = DockStyle.Bottom,
            Padding = new Padding(0, 10, 0, 10) };
        Button accept = new() { Text = UiText.Get("ContactAccept"), AutoSize = true,
            DialogResult = DialogResult.OK, Enabled = false };
        Button cancel = new() { Text = UiText.Get("ContactDecline"), AutoSize = true,
            DialogResult = DialogResult.Cancel };
        var buttons = Flow(cancel, accept);
        buttons.Dock = DockStyle.Bottom;
        buttons.FlowDirection = FlowDirection.RightToLeft;
        dialog.CancelButton = cancel;
        dialog.Controls.AddRange(new Control[] { notice, hint, buttons });
        using var check = new System.Windows.Forms.Timer { Interval = 100 };
        dialog.Shown += (_, _) =>
        {
            notice.Select(0, 0);
            notice.ScrollToCaret();
            cancel.Focus();
            check.Start();
        };
        check.Tick += (_, _) =>
        {
            if (!notice.IsHandleCreated || notice.TextLength == 0) return;
            ScrollInfo scroll = new() { Size = Marshal.SizeOf<ScrollInfo>(), Mask = 7 };
            if (!GetScrollInfo(notice.Handle, 1, ref scroll) || scroll.Page <= 0 ||
                scroll.Position < scroll.Maximum - scroll.Page) return;
            accept.Enabled = true;
            hint.Text = UiText.Get("ContactRead");
            check.Stop();
        };
        if (dialog.ShowDialog(this) != DialogResult.OK || !accept.Enabled) return false;
        if (ContactConsent.TryAccept()) return true;
        MessageBox.Show(this, UiText.Get("ContactSaveFailed"), dialog.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScrollInfo
    {
        public int Size, Mask, Minimum, Maximum, Page, Position, Track;
    }

    [DllImport("user32.dll")]
    private static extern bool GetScrollInfo(IntPtr window, int bar, ref ScrollInfo info);
}
