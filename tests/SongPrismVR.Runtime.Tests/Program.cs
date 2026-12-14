using System.Globalization;
using Doorstop;
using SongPrismVR.Configurator;
using SongPrismVR.Core;
using SongPrismVR.Management;

static void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
}

var button = new LiveFollowButton();
var follow = new LiveCameraFollow();
var start = new TrackingVector3(1, 2, 3);
var moved = new TrackingVector3(4, 5, 6);
follow.ApplyDefault(false);
follow.Origin = start;
button.Sample(false);
button.Sample(true);
follow.Update(false);
follow.Update(true);
follow.Observe(moved);
Check(!follow.Following && follow.Origin.Equals(start), "ignore non-live click");
button.Sample(false);
button.Sample(true);
button.Sample(false);
follow.Update(true);
follow.Observe(moved);
follow.ApplyDefault(false);
Check(follow.Following && follow.Origin.Equals(moved), "short click between frames survives settings refresh");
button.Sample(true);
follow.Update(true);
button.Sample(true);
follow.Update(true);
follow.Observe(start);
Check(!follow.Following && follow.Origin.Equals(moved), "freeze last origin, no repeat on hold");
button.Sample(null);
button.Sample(true);
follow.Update(true);
Check(!follow.Following, "no phantom click after focus loss");
button.Sample(false);
button.Sample(true);
follow.Update(true);
follow.Observe(start);
Check(follow.Following && follow.Origin.Equals(start), "resume live position");
var nextSession = new LiveCameraFollow();
nextSession.ApplyDefault(true);
Check(nextSession.Following, "saved follow on startup");
nextSession.ApplyDefault(false);
Check(!nextSession.Following, "explicit setting change");
Console.WriteLine("PASS Live follow click, hold, focus, freeze, resume and saved defaults");

var latch = new PanelGesture(false);
Check(latch.Update(true, 1, 0, false) == PanelGesture.Action.None && !latch.Enabled, "press edge");
Check(latch.Update(true, .20f, 799, false) == PanelGesture.Action.HandPanel && latch.Enabled, "short release");
latch.Update(true, 1, 900, false);
Check(latch.Update(true, 0, 940, false) == PanelGesture.Action.None && latch.Enabled, "debounce");
latch.Update(true, 1, 1100, false);
Check(latch.Update(true, 1, 1900, false) == PanelGesture.Action.Settings, "800ms hold");
Check(latch.Update(true, 1, 3200, true) == PanelGesture.Action.None, "hold repeats");
Check(latch.Update(true, 0, 3300, true) == PanelGesture.Action.None && latch.Enabled, "hold must not toggle hand");
latch.Update(true, 1, 3500, true);
Check(latch.Update(true, 0, 4310, true) == PanelGesture.Action.Settings, "sparse sample release");
latch.Update(true, 1, 4500, false);
latch.Update(false, 0, 4600, false);
Check(latch.Update(true, 1, 5600, false) == PanelGesture.Action.None, "tracking interruption");
Check(latch.Update(true, 0, 5700, false) == PanelGesture.Action.None && latch.Enabled, "lost press");
Console.WriteLine("PASS short / long gesture, debounce, focus loss");

string root = Path.Combine(Path.GetTempPath(), "spvr-menu-" + Guid.NewGuid().ToString("N"));
string prefs = Path.Combine(root, "prefs");
string log = Path.Combine(root, "vrmod", "logs", "test.jsonl");
string file = VrSettingsRuntime.GetSettingsPath(log);
Directory.CreateDirectory(prefs);
try
{
    VrSettings source = VrSettings.CreateApprovedDefaults();
    source.Contact.Enabled = true;
    VrSettingsRuntime.Publish(source, prefs);
    Check(!VrSettingsRuntime.Current.Contact.Enabled, "unapproved publish");
    Check(VrUiPreferences.Load(prefs, new CultureInfo("ko-KR")) == VrUiLanguage.Korean, "Windows ko");
    Check(VrUiPreferences.Load(prefs, new CultureInfo("ja-JP")) == VrUiLanguage.Japanese, "Windows ja");
    Check(VrUiPreferences.Load(prefs, new CultureInfo("fr-FR")) == VrUiLanguage.English, "Windows fallback");
    File.WriteAllText(Path.Combine(prefs, "ui-language.txt"), "de");
    SettingsMenu menu = new(log, prefs);
    var idle = default(OpenXrControllerFrame) with { ActionsFocused = true };
    var hold = idle with { SettingsToggleRequested = true };
    OpenXrControllerFrame Aim(int x, int y) => idle with
    {
        PointerAimTracked = true,
        PointerAimPose = new(0, 0, 0, 1, (x - 480) / 800f, (360 - y) / 800f, 0)
    };
    void Click(int x, int y)
    {
        var frame = Aim(x, y);
        menu.Update(frame with { PointerPrimaryPressed = true }, true);
        menu.Update(frame, true);
    }
    void Next() => Click(285, 669);
    void Edit(string label)
    {
        int index = menu.Editor.Rows.ToList().FindIndex(row => row.Label == label);
        Check(index >= 0, "missing " + label);
        while (menu.Page != index / 6) Next();
        Click(896, 178 + (index % 6) * 70);
    }
    menu.Update(hold, true);
    Check(menu.Visible && menu.BlocksGameInput && menu.Language == VrUiLanguage.English, "open + fallback");
    Check(menu.Editor.Rows.Count == 51 && !menu.Editor.Rows.Any(e => e.Label.StartsWith("Contact")), "consent hides");
    menu.Update(Aim(480, 360), true);
    Check(menu.PointerHit && Math.Abs(menu.U - .5f) < .001f && Math.Abs(menu.V - .5f) < .001f, "center ray");
    menu.Update(Aim(-6, 390), true);
    Check(!menu.PointerHit, "off quad");
    Click(785, 102);
    Check(!menu.Editor.Draft.Contact.Enabled && menu.Editor.Rows.Count == 51, "defaults remain gated");
    Click(785, 43);
    Check(menu.Language == VrUiLanguage.Japanese && VrUiPreferences.Load(prefs) == menu.Language, "shared choice");
    Edit("WorldEyeScale");
    Check(menu.Editor.Draft.Render.WorldEyeOffsetScale != VrSettingsRuntime.Current.Render.WorldEyeOffsetScale, "draft isolation");
    Click(851, 667);
    Check(!menu.Visible && !menu.BlocksGameInput && !File.Exists(file), "close cancels");
    Check(VrUiPreferences.TrySave(VrUiLanguage.Korean, prefs), "external preference");
    menu.Update(hold, true);
    Check(menu.Language == VrUiLanguage.Korean && menu.Editor.Draft.Render.WorldEyeOffsetScale == .275f, "reload / cancel");
    var trigger = Aim(285, 670) with { PointerTriggerValue = .9f };
    menu.Update(trigger, true);
    menu.Update(trigger, true);
    Check(menu.Page == 1, "trigger rising edge");
    menu.Update(idle, true);
    Click(110, 670);
    Check(menu.Page == 0, "previous page");
    menu.Update(idle, true);
    menu.Update(idle with { PointerBackPressed = true }, true);
    Check(!menu.Visible && menu.BlocksGameInput, "back consumed");
    menu.Update(trigger, true);
    Check(menu.BlocksGameInput, "held trigger quarantined");
    menu.Update(idle, true);
    Check(!menu.BlocksGameInput, "game input restored");
    menu.Update(hold, true);
    menu.Update(default, true);
    Check(!menu.Visible && menu.BlocksGameInput, "focus loss closes menu");
    menu.Update(idle, true);
    menu.Update(hold, true);
    menu.Update(hold, true);
    Check(!menu.Visible, "long press closes");
    Console.WriteLine("PASS ray, page, trigger, cancel, focus, input, language, consent");

    Check(ContactConsent.TryAccept(prefs), "isolated consent fixture");
    menu.Update(hold, true);
    Check(menu.Editor.Rows.Count == 78 && menu.Pages == 13, "all controls");
    foreach (var row in menu.Editor.Rows)
    {
        string before = row.Value();
        row.Change(1);
        Check(row.Value() != before, "unchanged " + row.Label);
        row.Change(-1);
    }
    Click(789, 105);
    Edit("PanelHand");
    Edit("ClickButton");
    Edit("TriggerEnabled");
    Edit("ContactEnable");
    Edit("ContactStrength");
    Edit("WorldEyeScale");
    Check(!VrSettingsRuntime.Current.Contact.Enabled && VrSettingsRuntime.Current.Contact.Head.StrengthPercent == 40, "deep copy");
    menu.Update(Aim(470, 670) with { PointerPrimaryPressed = true }, true);
    menu.Update(Aim(470, 670) with { PointerBackPressed = true }, true);
    Check(menu.Visible, "remapped click must not become back");
    menu.Update(idle, true);
    var applied = VrSettingsRuntime.Current;
    Check(menu.Status == "Applied" && !File.Exists(file) &&
        applied.Contact.Enabled && applied.Contact.Head.StrengthPercent == 45 &&
        applied.Panel.PanelHand == VrHand.Right && applied.Panel.PointerHand == VrHand.Left &&
        applied.Input.PrimaryClickButton == FaceButtonBinding.Secondary &&
        applied.Input.BackButton == FaceButtonBinding.Primary && !applied.Input.TriggerClickEnabled &&
        applied.Render.WorldEyeOffsetScale == .28f, "apply and paired bindings");
    menu.Update(trigger, true);
    Check(menu.Page == 0, "disabled trigger");
    menu.Update(idle, true);
    Edit("ContactStrength");
    Check(applied.Contact.Head.StrengthPercent == 45, "published snapshot never edited");
    Click(648, 669);
    menu.Saving!.GetAwaiter().GetResult();
    menu.Update(idle, true);
    Check(menu.Status == "Saved" && SettingsStore.LoadFromGameRoot(root).Contact.Head.StrengthPercent == 50, "GUI round trip");
    Click(789, 105);
    Check(menu.Editor.Draft.Panel.PanelHand == VrHand.Left && VrSettingsRuntime.Current.Panel.PanelHand == VrHand.Right, "default draft");
    Click(648, 669);
    menu.Saving!.GetAwaiter().GetResult();
    menu.Update(idle, true);
    Check(File.Exists(file + ".bak") && !SettingsStore.LoadFile(file).Contact.Enabled, "atomic save / defaults");
    Console.WriteLine("PASS all 78 controls, live apply, persistence, backup, defaults");

    for (int lang = 0; lang < 3; lang++)
    {
        Check((int)menu.Language == lang, "language cycle");
        for (int p = 0; p < menu.Pages; p++)
        {
            Check(menu.Page == p, "page cycle");
            byte[] pixels = menu.Draw(bgra: true);
            Check(pixels.Length == 960 * 720 * 4 && pixels[3] == 255 && pixels[0] != pixels[960 * 24], "bitmap");
            if (args.Length != 0 && p is 0 or 6)
                File.WriteAllBytes(Path.Combine(args[0], $"page-{lang}-{p}.bgra"), pixels);
            Next();
        }
        Click(785, 43);
    }
    var rgba = menu.Draw(false);
    Check(rgba[0] == 0x42 && rgba[2] == 0xa4, "RGBA color");
    Edit("ContactEnable");
    File.Delete(Path.Combine(prefs, "character-contact-consent.txt"));
    Click(470, 670);
    Check(!VrSettingsRuntime.Current.Contact.Enabled, "revoked before apply");
    Console.WriteLine("PASS 13 pages x 3 languages, RGBA / BGRA, consent recheck");
}
finally { Directory.Delete(root, recursive: true); }
