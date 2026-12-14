using SongPrismVR.Configurator;
using SongPrismVR.Core;
using SongPrismVR.Management;

namespace Doorstop;

internal sealed partial class SettingsMenu
{
    private readonly string _settingsPath;
    private readonly string _gameRoot;
    private readonly string? _preferences;
    private VrSettingsEditor? _editor;
    private bool _pressed, _back, _waitForRelease, _languageFailure;
    private bool _waitForRemapRelease;
    private long _nextRead;
    private bool? _logging;
    private Task<string>? _save;
    private string _status = "Editing";
    private const int PageSize = 6;
    internal int Page { get; private set; }
    internal int Pages => (Editor.Rows.Count + PageSize - 1) / PageSize;
    internal VrSettingsEditor Editor => _editor ?? throw new InvalidOperationException();
    internal bool Visible => _editor != null;
    internal bool BlocksGameInput => Visible || _waitForRelease;
    internal bool Dirty { get; set; }
    internal VrUiLanguage Language { get; private set; }
    internal bool PointerHit { get; private set; }
    internal float U { get; private set; }
    internal float V { get; private set; }
    internal string Status => _status;
    internal Task? Saving => _save;

    internal SettingsMenu(string logPath, string? preferences = null)
    {
        _settingsPath = VrSettingsRuntime.GetSettingsPath(logPath);
        _gameRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(logPath)!, "..", ".."));
        _preferences = preferences;
    }

    internal void Close()
    {
        _editor = null;
        _waitForRelease = true;
        PointerHit = false;
    }

    internal void Update(OpenXrControllerFrame frame, bool renderable)
    {
        if (_save is { IsCompleted: true })
        {
            _status = _save.GetAwaiter().GetResult();
            _save = null;
            Dirty = true;
        }
        if (!frame.ActionsFocused || !renderable)
        {
            if (Visible) Close();
            return;
        }

        bool click = frame.PointerPrimaryPressed || (VrSettingsRuntime.Current.Input.TriggerClickEnabled &&
            frame.PointerTriggerValue >= (_pressed ? .25f : .72f));
        bool back = frame.PointerBackPressed;
        if (_waitForRelease && !frame.PointerPrimaryPressed && !back &&
            frame.PointerTriggerValue <= .10f && frame.LeftGripValue <= .25f &&
            frame.RightGripValue <= .25f && frame.LeftTriggerValue <= .10f && frame.RightTriggerValue <= .10f)
            _waitForRelease = false;

        long now = Environment.TickCount64;
        if (frame.SettingsToggleRequested)
        {
            if (Visible) { Close(); return; }
            _editor = new VrSettingsEditor(VrSettingsRuntime.Current, ContactConsent.IsAccepted(_preferences),
                _logging ?? LogStorage.IsEnabled(_gameRoot));
            _languageFailure = false;
            _waitForRemapRelease = false;
            Language = VrUiPreferences.Load(_preferences);
            _nextRead = now + 1000;
            Page = 0;
            _status = "Editing";
            Dirty = true;
            _pressed = click;
            _back = back;
        }
        if (!Visible) return;
        if (!_languageFailure && now >= _nextRead)
        {
            _nextRead = now + 1000;
            VrUiLanguage language = VrUiPreferences.Load(_preferences);
            Dirty |= language != Language;
            Language = language;
        }

        PointerHit = false;
        if (frame.PointerAimTracked &&
            D3D12OpenXrPanelRuntime.HitSettings(frame.PointerAimPose, out float u, out float v))
        {
            PointerHit = true;
            U = u;
            V = v;
        }
        // An Apply click can become Back on the next frame after swapping
        // hand or face bindings. Wait for neutral input before accepting edges.
        if (_waitForRemapRelease)
            _waitForRemapRelease = click || back || frame.PointerTriggerValue > .10f;
        else if (back && !_back) Close();
        else if (PointerHit && click && !_pressed) Click(U * Width, V * Height);
        _pressed = click;
        _back = back;
    }

    private void Click(float x, float y)
    {
        Dirty = true;
        if (LanguageButton.Contains(x, y))
        {
            Language = (VrUiLanguage)(((int)Language + 1) % 3);
            _languageFailure = !VrUiPreferences.TrySave(Language, _preferences);
            _status = _languageFailure ? "LanguageFailed" : "StatusLanguageChanged";
            return;
        }
        if (DefaultsButton.Contains(x, y))
        {
            _editor = new VrSettingsEditor(VrSettings.CreateApprovedDefaults(),
                ContactConsent.IsAccepted(_preferences), Editor.Logging);
            Page = 0;
            _status = "DefaultDraft";
            return;
        }
        for (int i = 0; i < PageSize; i++)
        {
            int index = Page * PageSize + i;
            if (index >= Editor.Rows.Count) break;
            int direction = Minus(i).Contains(x, y) ? -1 : Plus(i).Contains(x, y) ? 1 : 0;
            if (direction == 0) continue;
            Editor.Rows[index].Change(direction);
            _status = "Editing";
            return;
        }
        if (Footer(0).Contains(x, y)) Page = (Page + Pages - 1) % Pages;
        else if (Footer(1).Contains(x, y)) Page = (Page + 1) % Pages;
        else if (Footer(2).Contains(x, y)) Apply(false);
        else if (Footer(3).Contains(x, y)) Apply(true);
        else if (Footer(4).Contains(x, y)) Close();
    }

    private void Apply(bool save)
    {
        if (_save != null) { _status = "Saving"; return; }
        VrSettings old = VrSettingsRuntime.Current;
        VrSettings snapshot;
        try { snapshot = VrSettingsRuntime.Publish(Editor.Draft, _preferences); }
        catch (InvalidDataException) { _status = "InvalidDrag"; return; }
        _waitForRemapRelease = snapshot.Panel.PointerHand != old.Panel.PointerHand ||
            snapshot.Input.PrimaryClickButton != old.Input.PrimaryClickButton ||
            snapshot.Input.TriggerClickEnabled != old.Input.TriggerClickEnabled;
        bool logging = Editor.Logging;
        _logging = logging;
        _status = "Applied";
        if (!save) return;

        // The worker owns a detached snapshot. The VR thread can keep rendering
        // even while the atomic write and backup are flushed to disk.
        _status = "Saving";
        _save = Task.Run(() =>
        {
            try
            {
                if (!ContactConsent.IsAccepted(_preferences) && snapshot.Contact.Enabled)
                    return "SaveFailed";
                SettingsStore.SaveAtomic(_settingsPath, snapshot, createBackup: true);
                if (logging != LogStorage.IsEnabled(_gameRoot))
                    LogStorage.SetEnabled(_gameRoot, logging);
                return "Saved";
            }
            catch { return "SaveFailed"; }
        });
    }
}
