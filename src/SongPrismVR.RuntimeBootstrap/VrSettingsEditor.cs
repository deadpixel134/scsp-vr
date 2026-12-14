using System.Globalization;
using SongPrismVR.Core;

namespace Doorstop;

// Explicitly expose the configurator's VR controls. Legacy VFX and stick scroll
// fields in the schema are not supported by this game's renderer.
internal sealed class VrSettingsEditor
{
    internal sealed record Row(string Group, string Label, Func<string> Value,
        Action<int> Change, bool Restart = false, bool Multiplier = false);

    private readonly List<Row> _rows = new();
    internal IReadOnlyList<Row> Rows => _rows;
    internal VrSettings Draft { get; }
    internal bool Logging { get; private set; }

    internal VrSettingsEditor(VrSettings source, bool consent, bool logging)
    {
        Draft = VrSettingsValidator.Validate(source).Settings;
        Draft.Contact = ContactSettings.Gated(VrSettingsRuntime.CloneContact(Draft.Contact), consent);
        Logging = logging;
        VrRenderSettings r = Draft.Render;
        VrTrackingSettings t = Draft.Tracking;
        VrPanelSettings p = Draft.Panel;
        VrInputSettings i = Draft.Input;
        VrWorldDragSettings d = t.WorldDrag;
        string group = "TabRender";

        void Toggle(string key, Func<bool> get, Action<bool> set, bool restart = false) =>
            _rows.Add(new(group, key, () => get() ? "On" : "Off", _ => set(!get()), restart));

        void Number(string key, Func<double> get, Action<double> set, double step,
            double min = 0, double max = double.MaxValue, bool restart = false, bool multiplier = false) =>
            _rows.Add(new(group, key, () => get().ToString("0.###", CultureInfo.InvariantCulture),
                direction => set(Math.Clamp(Math.Round(get() + direction * step, 4), min, max)), restart, multiplier));

        void Choice<T>(string key, Func<T> get, Action<T> set, Func<T, string> display) where T : struct, Enum
        {
            T[] values = Enum.GetValues<T>();
            _rows.Add(new(group, key, () => display(get()), direction =>
                set(values[(Array.IndexOf(values, get()) + direction + values.Length) % values.Length])));
        }

        static string Hand(VrHand v) => v == VrHand.Left ? "ChoiceLeft" : "ChoiceRight";
        static VrHand Other(VrHand v) => v == VrHand.Left ? VrHand.Right : VrHand.Left;
        static string Button(FaceButtonBinding v) => v == FaceButtonBinding.Primary ? "A / X" : "B / Y";
        static FaceButtonBinding Opposite(FaceButtonBinding v) => v == FaceButtonBinding.Primary
            ? FaceButtonBinding.Secondary : FaceButtonBinding.Primary;

        Toggle("RuntimeEnabled", () => Draft.Runtime.Enabled, v => Draft.Runtime.Enabled = v, true);
        Number("EyeScale", () => r.EyeRenderScale, v => r.EyeRenderScale = (float)v, .01, .5, 2, true);
        Number("WorldEyeScale", () => r.WorldEyeOffsetScale, v => r.WorldEyeOffsetScale = (float)v, .005, 0, .5);
        Toggle("SyncPosition", () => !t.LiveSixDofEnabled, v => t.LiveSixDofEnabled = !v);
        Toggle("LogEnabled", () => Logging, v => Logging = v, true);

        void Spatial(string title, VrSpatialScaleProfile profile)
        {
            group = title;
            Number("SpatialCharacterWorldSize", () => profile.PerceivedCharacterScale * 100,
                v => profile.PerceivedCharacterScale = (float)(v / 100), 5, 10, 400);
            void Axis(string key, Func<SpatialScaleMode> mode, Action<SpatialScaleMode> setMode,
                Func<double> get, Action<double> set)
            {
                Choice(key, mode, setMode, v => v == SpatialScaleMode.Auto ? "SpatialAutoEye" : "Manual");
                Number(key, get, v => { setMode(SpatialScaleMode.Manual); set(v); }, .05, 0, 4, multiplier: true);
            }
            Axis("SpatialEyeOffset", () => profile.EyeOffsetMode, v => profile.EyeOffsetMode = v,
                () => profile.EyeOffsetMultiplier, v => profile.EyeOffsetMultiplier = (float)v);
            Axis("SpatialHeadTranslation", () => profile.HeadTranslationMode, v => profile.HeadTranslationMode = v,
                () => profile.HeadTranslationMultiplier, v => profile.HeadTranslationMultiplier = (float)v);
            Axis("SpatialLocomotion", () => profile.LocomotionMode, v => profile.LocomotionMode = v,
                () => profile.LocomotionMultiplier, v => profile.LocomotionMultiplier = (float)v);
        }
        Spatial("SpatialLive", Draft.Spatial.Live);
        Spatial("SpatialNonLive", Draft.Spatial.NonLive);

        group = "TabPanel";
        Choice("PanelHand", () => p.PanelHand, v => { p.PanelHand = v; p.PointerHand = Other(v); }, Hand);
        Choice("PointerHand", () => p.PointerHand, v => { p.PointerHand = v; p.PanelHand = Other(v); }, Hand);
        Choice("ToggleButton", () => p.ToggleBinding, v => p.ToggleBinding = v, v => v switch
        {
            PanelToggleBinding.Grip => "ChoiceGrip",
            PanelToggleBinding.PrimaryFace => "A / X",
            _ => "B / Y"
        });
        Toggle("StartEnabled", () => p.StartEnabled, v => p.StartEnabled = v, true);
        Toggle("ViewerFacing", () => p.ViewerFacing, v => p.ViewerFacing = v);
        Number("OffsetX", () => p.OffsetX, v => p.OffsetX = (float)v, .005, -.5, .5);
        Number("OffsetY", () => p.OffsetY, v => p.OffsetY = (float)v, .005, -.5, .5);
        Number("OffsetZ", () => p.OffsetZ, v => p.OffsetZ = (float)v, .005, -.5, .5);
        Number("MaximumWidth", () => p.MaximumWidth, v => p.MaximumWidth = (float)v, .01, .1, 1);
        Number("MaximumHeight", () => p.MaximumHeight, v => p.MaximumHeight = (float)v, .01, .1, 1);
        Number("RotationPitch", () => p.RotationPitch, v => p.RotationPitch = (float)v, 1, -180, 180);
        Number("RotationYaw", () => p.RotationYaw, v => p.RotationYaw = (float)v, 1, -180, 180);
        Number("RotationRoll", () => p.RotationRoll, v => p.RotationRoll = (float)v, 1, -180, 180);
        Number("VisibilityHysteresis", () => p.VisibilityHysteresisMilliseconds,
            v => p.VisibilityHysteresisMilliseconds = (int)v, 10, 0, 500);

        group = "TabInput";
        Choice("ClickButton", () => i.PrimaryClickButton,
            v => { i.PrimaryClickButton = v; i.BackButton = Opposite(v); }, Button);
        Choice("BackButton", () => i.BackButton,
            v => { i.BackButton = v; i.PrimaryClickButton = Opposite(v); }, Button);
        Toggle("TriggerEnabled", () => i.TriggerClickEnabled, v => i.TriggerClickEnabled = v);
        Toggle("RequireFocus", () => i.RequireGameFocus, v => i.RequireGameFocus = v);
        Toggle("LocomotionEnabled", () => t.LocomotionEnabled, v => t.LocomotionEnabled = v);
        Choice("LocomotionHand", () => t.LocomotionHand, v => t.LocomotionHand = v, Hand);
        Number("LocomotionSpeed", () => t.LocomotionSpeed, v => t.LocomotionSpeed = (float)v, .1, .1, 5);
        Toggle("ViewTurnEnabled", () => t.ViewTurnEnabled == true, v => t.ViewTurnEnabled = v);
        Choice("ViewTurnMode", () => t.ViewTurnMode, v => t.ViewTurnMode = v,
            v => v == VrViewTurnMode.Snap ? "ChoiceViewTurnSnap" : "ChoiceViewTurnSmooth");
        Number("ViewTurnSpeed", () => t.ViewTurnSpeed, v => t.ViewTurnSpeed = (float)v, 5, 15, 180);
        Number("ViewSnapAngle", () => t.ViewSnapAngleDegrees, v => t.ViewSnapAngleDegrees = (int)v, 15, 15, 60);

        group = "WorldDrag";
        Toggle("WorldDragEnabled", () => d.Enabled, v => d.Enabled = v);
        Toggle("WorldDragLeftGrip", () => d.LeftGripActivation, v => d.LeftGripActivation = v);
        Toggle("WorldDragLeftTrigger", () => d.LeftTriggerActivation, v => d.LeftTriggerActivation = v);
        Toggle("WorldDragRightGrip", () => d.RightGripActivation, v => d.RightGripActivation = v);
        Toggle("WorldDragRightTrigger", () => d.RightTriggerActivation, v => d.RightTriggerActivation = v);
        Toggle("WorldDragTrackLeft", () => d.TrackLeftHand, v => d.TrackLeftHand = v);
        Toggle("WorldDragTrackRight", () => d.TrackRightHand, v => d.TrackRightHand = v);

        if (!consent) return;
        ContactSettings c = Draft.Contact;
        group = "TabContact";
        Toggle("ContactEnable", () => c.Enabled, v => c.Enabled = v);
        Toggle("ContactMotion", () => c.MotionEnabled, v => c.MotionEnabled = v);
        Toggle("ContactMarkers", () => c.ShowLocations, v => c.ShowLocations = v);
        Toggle("ContactBodyEnable", () => c.BodyEnabled, v => c.BodyEnabled = v);
        Toggle("ContactHaptic", () => c.HapticsEnabled, v => c.HapticsEnabled = v);
        Number("ContactPower", () => c.HapticStrengthPercent, v => c.HapticStrengthPercent = v, 5, 0, 100);
        Number("ContactTime", () => c.HapticDurationMs, v => c.HapticDurationMs = v, 5);
        void Response(string title, ContactResponse profile)
        {
            group = title;
            Number("ContactStrength", () => profile.StrengthPercent, v => profile.StrengthPercent = v, 5);
            Number("ContactDuration", () => profile.DurationMultiplier, v => profile.DurationMultiplier = v, .05, .05);
            Number("ContactRange", () => profile.RangePercent, v => profile.RangePercent = v, 5);
            Number("ContactTilt", () => profile.TiltPercent, v => profile.TiltPercent = v, 5);
            Number("ContactStretch", () => profile.StretchPercent, v => profile.StretchPercent = v, 5);
        }
        Response("ContactHead", c.Head);
        Response("ContactChest", c.Chest);
        Response("ContactThighs", c.Thighs);
        Response("ContactPelvis", c.Pelvis);
    }
}
