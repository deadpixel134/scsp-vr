# SONGforPRISM VR runtime changelog

## 0.1.16 — 2026-12-14

- Show the Live camera position follow toggle on the right stick in all three controller diagrams.

## 0.1.15 — 2026-12-14

- Click the right stick during Live to follow the game camera’s position. Click again to stay at the current position. Both modes retain head tracking and manual navigation.

## 0.1.14 — 2026-12-14

- The guide now opens with a controller diagram, followed by default controls, the VR settings panel and special controls. Button bindings and saved settings are unchanged.

## 0.1.13 — 2026-12-14

- The default left Grip still opens VR settings after 0.8 seconds. The README explains how to avoid conflicts between the panel toggle, trigger clicks and world drag when remapping controls.

## 0.1.12 — 2026-12-14

- Hold the configured panel button for 800 ms to edit VR settings in the headset. A short press toggles the hand panel on release.
- Apply settings live or save them with an atomic backup. Restart-only controls are marked. The menu shares the installer and configurator language and respects desktop contact consent.

## 0.1.11 — 2026-12-14

- Use the Windows display language until a language is selected for this mod. Fall back to English.

## 0.1.10 — 2026-12-14

- Add optional chest, thigh and pelvis contact for compatible skinned rigs, with separate motion settings and continuous per-hand pulse tracking.

## 0.1.9 — 2026-12-14

- Add opt-in head contact for both tracked controllers in stereo scenes. Configure head motion, optional contact points and per-hand entry pulses. Consent is per Windows user and independent of presets.
- Preserve pointer-sized Unity 6 GC handles for safe cleanup of contact objects. Suppress duplicate pulses after temporary tracking loss.

## 0.1.8 — 2026-12-14

- Use the left stick for movement and the right stick for turning and tilting on new installs and resets. Updates preserve the saved movement hand and other settings.

## 0.1.7 — 2026-12-14

- Overlap stereo copies with the wait for the next XR frame once 3D Live delivers complete pairs consistently. Keep the existing synchronization path during transitions and when the source changes.
- Reduce routine diagnostics in the rendering path. Localify frame limits and existing user settings stay unchanged.

## 0.1.6 — 2026-12-13

- Added a Logs tab and a folder shortcut. Runtime, scene and updater logs are off by default. First launch removes only recognized old mod logs once and keeps captures and settings.

## 0.1.5 — 2026-12-13

- Improved hair alignment during fast 3D Live choreography by letting Unity render both eye cameras during its normal camera pass. Hair physics are unchanged.
- Publish a live eye pair only after a new Present and matching updates to both textures. Keep the last complete pair during isolated misses and fall back to the previous rendering path if tracking is unavailable or four consecutive passes are incomplete.
- Verified the fix in captured D3D12 game output for two sequences of *Wandering Dream Chaser*. See the [validation scope](docs/DEVELOPMENT.md) for limitations.
- Added the source reference, Unity Doorstop source archive and expanded third-party notices to the distribution ZIP.

## 0.1.4 — 2026-11-15

- Added installer startup discovery of DMM-registered game folders, with required-file validation and manual selection when no unique installation is found.
- Enabled world drag by default in code and distribution settings, using right Grip and right-hand tracking. Existing explicit disabled settings remain unchanged; missing fields use the new default.
- Updated localized control guides and controller images; removed image footer text and world-drag default-state badges.

## 0.1.3 — 2026-09-22

### OurStream support

- Added content-independent 3D stereo rendering for OurStream viewing scenes by recognizing their stable `LiveCamera` and approved UI overlay topology.
- Added safe stereo-generation replacement when the OurStream camera or UI stack changes.

### Usage notes

- The initial OurStream waiting screen appears as a black 3D stereo environment and must be skipped with PC controls or the mini panel.
- Depending on the environment, OurStream may begin at world origin `(0, 0, 0)`, potentially below the floor; position and viewing-angle adjustment is recommended.

## 0.1.2 — 2026-09-20

### [Issue #1](https://github.com/deadpixel134/scsp-vr/issues/1) improvements

- Added 3D stereo rendering support for Photo Studio scenes.
- Kept the established 3D stereo source active while a 3D Live is paused, avoiding a fallback to the flat panel during temporary camera loss.
- Added one-to-one space-drag locomotion with independent left/right Grip and Trigger activators, independent tracked hands, first-press ownership, and simultaneous thumbstick locomotion.
- Split thumbstick view turning into its own setting and added localized configurator controls, conflict guidance, and validation for world dragging.

### Compatibility note

- Documented that `scsp-localify`'s free-camera option conflicts with VR rendering. Users must disable `baseFreeCamera.enable` before starting the game; SCSP VR does not change this Localify setting automatically.

## 0.1.1 — 2026-08-25

### Stable baseline

- Promoted the user-validated `SPVR-CAND-VR-DEFERRED-SOURCE-FRAME-001-D8409815` behavior to the v0.1.1 stable release line.
- Removed the unsafe direct source-camera completion hook and retained the launch-stable one-frame-deferred source gate.
- Documented the remaining VR-only character/body and hair divergence with intermittent character disappearance as a known deferred issue; flat output remains normal.

### Installer, release, and automatic updates

- Added a localized graphical installer and settings application.
- Added clean-install and `scsp-localify` coexistence policies that preserve existing Localify files, Dobby, and user settings.
- Added transactional install, rollback, modified-file protection, package manifest verification, and SHA-256 release checks.
- Added GitHub automatic updates for stable releases and prereleases with semantic-version precedence.
- Added bounded update downloads, contained ZIP extraction, and trusted staging-directory validation.
- Added Korean, English, and Japanese public documentation plus complete project and third-party license notices.

## 0.1.0 — 2026-08-16

### SCSP-M0: D3D12 bootstrap and flat panel

- Added SONGforPRISM D3D12 device/queue/swapchain/Present capture.
- Added OpenXR `XR_KHR_D3D12_enable` session and final-backbuffer flat quad submission.
- Fixed `XrSwapchainSubImage` ABI field order.
- Added D3D12 resource-state barriers for `CopyResource` around OpenXR swapchain images.
- Switched panel layer to opaque flags, view-space `Z=-1.6m`, and aspect-correct size.
- Added sRGB (`R8G8B8A8_UNORM_SRGB`) preferred panel swapchain format to correct gamma.
- Verified via user VR run: session created, panel displayed, 4340 frame submissions without failure.
