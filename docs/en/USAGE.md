[English](../en/USAGE.md) | [한국어](../ko/USAGE.md) | [日本語](../ja/USAGE.md) · [README](../../README.md) · [Installation](INSTALLATION.md)

# Display, controls, and settings

## Display modes

The mod switches between stereo 3D and aspect-correct flat panels. Supported sources include 3D Live, Photo Studio, and OurStream, with matching Home, costume, and story camera layouts also recognized by the runtime. This does not guarantee every screen in those modes: an unsupported or changing source can return to the flat panel. Live pause retains a safe established stereo source. Video and ordinary menus use a flat panel.

In stereo, show the hand panel with **left Grip**, raise the tracked left hand into view, and point at it with the right controller. It starts hidden. The automatic front panel used outside stereo is separate; the hand-panel toggle does not hide it. You can change the panel hand, pointer hand, starting visibility, size, position, rotation, and viewer-facing behavior.

OurStream's initial waiting screen can be black in stereo. Skip it using PC controls or the hand panel. Its initial viewpoint can be at world origin, including below the floor. Use movement and turning to position yourself after entering.

## Default controls

<table>
<tr><th width="240">Left stick · Move</th><th width="240">Right stick · Turn and tilt</th></tr>
<tr><td colspan="2" align="center"><img width="440" src="../images/meta/quest-3-touch-plus.png" alt="Meta Quest 3 Touch Plus controllers"></td></tr>
</table>

Updates keep your saved movement hand. [Diagram for right-stick movement (previous default)](../images/vr-controls-en.png)

Controller artwork: [Meta](../images/README.md).

These are the packaged defaults for a fresh installation with Touch-style controllers. Updates preserve existing settings.

| Action | Input |
|---|---|
| Point at the panel | Right controller aim |
| Click / drag | A or right trigger; hold while moving to drag |
| Back | B, while pointing at a panel; sends `Esc` |
| Show / hide the stereo hand panel | Tap and release left Grip |
| Open / close VR settings | Hold left Grip for about 0.8 seconds |
| Move | Left stick, head-relative direction |
| Turn | Right stick, 30° snap |
| Toggle Live camera position follow | Click the right stick |
| World drag | Hold right Grip and move the right hand |

Bring the game window to the foreground for clicks and back input. The pointer must intersect a presented panel. If the trigger shakes your aim, try **A**. A mouse can also operate the game. With the pointer hand changed to the left, the default primary/secondary face-button choices correspond to **X/Y** rather than A/B. Buttons can be reassigned in settings.

## In-headset VR settings

**Hold left Grip for about 0.8 seconds** to open VR settings. A short press toggles the hand panel on release. If you changed the panel hand or toggle button, use your assigned control. Settings are available in both flat and stereo views.

Point with the opposite hand and use the click button or the trigger if enabled. Select **Previous / Next** to change pages and **− / +** to edit values. **Defaults** resets the draft. **Apply** changes this session. **Save** also keeps changes for future launches. Save and restart the game to change VR startup, eye render resolution, initial hand panel visibility or logging.

**Cancel / Close**, Back or another long press discards unapplied edits. The menu consumes controller input while open. Release the controls to resume game input.

Use the top-right language button to switch between Korean, English and Japanese. The choice is shared immediately with the SCSP installer and configurator. Contact settings appear only after initial consent in the desktop configurator.

## Movement and fine positioning

Move the view stick horizontally for yaw or vertically for pitch. Return it to center between snap turns. Stick movement follows the current view direction, including head orientation and view-stick adjustments. Look up or down and push forward to move vertically. Default speed is **1.95 m/s** before spatial-profile scaling. The movement hand is configurable; turning uses the opposite hand. Turning can be enabled independently of stick movement, with smooth turning or **15° / 30° / 45° / 60°** snap angles. Default snap is 30°; default smooth-turn speed is 90°/s when selected.

World drag is enabled in new defaults. Existing files explicitly setting it to `false` remain disabled; if the setting is absent, the new default applies. For fine positioning or to check an older setup:

1. Close the game and open `game directory\vrmod\tools\SongPrismVR.Configurator.exe`.
2. In **Input**, check **Enable world dragging**; enable it if an existing setting has it off. Keep **Right Grip** as the activator and **Track right hand** selected for the simplest setup.
3. Save, restart the game, and enter a stereo scene.
4. Hold right Grip and move the right hand. The viewpoint moves opposite to your hand, as if pulling the world. Release to keep the offset. Repeat as needed; stick movement can be used at the same time.

The activator and tracked hand can be set independently, including left/right Grip or Trigger activators. If both tracked hands are selected, the activator's hand is preferred when enabled. The first eligible press owns the drag until release or tracking loss; two hands do not add their motion together.

**Input conflicts:** a Grip assigned to panel toggling cannot start world drag. The pointer trigger is reserved for clicking while pointing at a presented panel. After an input is consumed or tracking is lost, release and press again to resume. Using right Grip with the default left-Grip panel toggle avoids that Grip conflict.

During Live, **click the right stick** to follow the game camera’s position. Click again to stay where you are. The button stays on the right even if you change the movement hand. Head tracking, movement and turning remain active. Camera rotation is ignored. Clicks leave the startup setting under **VR / Rendering → Synchronize to game camera position** unchanged (off by default).

## Contact motion

Close the game and open **Contact motion** in the configurator. Read the notice to the end. If you agree, select **I agree**, turn on **Enable contact**, save and restart. Consent belongs to the current Windows user. Profiles and other games cannot grant it.

In a supported 3D scene, close the hand panel, move within reach and bring either grip near the character’s head. No button press is needed. **Show contact points** is off by default. Teal marks a free controller and orange indicates contact. Each hand pulses once on entry (15%, 30 ms) and must leave all enabled contact areas before another pulse.

Turn on **Enable chest, thigh and pelvis contact** to add those areas. The **Chest**, **Thighs** and **Pelvis** tabs control their motion independently.

Under **Head**, the defaults are strength 40%, duration 0.4×, maximum travel 75%, maximum tilt 50% and stretch 45%. Use a decimal point. Duration must be positive. Percentages must be nonnegative and pulse strength cannot exceed 100%. The motion settles back to the current animation. The shared Head bone must be visible to the game. A flat screen or an unrecognized rig has no reaction.

## Change and preserve settings

Close the game before saving. Select the correct game directory in the configurator, adjust values, select **Save**, and relaunch. Opening the configurator also runs its [automatic update check](INSTALLATION.md#update), including prereleases, without an Update / Later prompt.

| Area | Available adjustments |
|---|---|
| VR / Rendering | Enable VR, per-eye render scale 0.50–2.00 (default 0.65), world eye offset, Live camera-position synchronization, VFX |
| Space / Scale | Separate Live/non-Live character/world size (default 100%), automatic or manual eye/head/stick movement scales |
| Hand panel | Panel/pointer hands, initial visibility, viewer-facing, offsets, maximum dimensions, rotation, toggle button |
| Input | Click/back binding, trigger click, foreground requirement, movement, world drag, view turn |
| Contact motion | Head contact with either controller, optional chest, thigh and pelvis contact, and adjustable motion and pulses |

Increase render scale gradually: above 1.00, rendering exceeds the OpenXR-recommended resolution and GPU load increases. VFX is **all off by default**; individual effects can be selected manually. Spatial profiles change perceived scale and movement, so tune them separately from image resolution. Automatic spatial scaling compensates inversely for character/world size.

The saved file is `game directory\vrmod\config\settings.json`. **Export** saves a separate copy. **Import** loads values into the app; **Save** applies them to the game folder. **Defaults** also requires **Save**. **Reload** reads the saved file. Updating does not reset old settings.

For display problems, see [troubleshooting](../../README.md#troubleshooting) and [known limitations](../DEVELOPMENT.md). Close the game before [uninstalling or rolling back](INSTALLATION.md#uninstall-and-rollback).
