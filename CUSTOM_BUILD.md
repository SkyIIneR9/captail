# Independent recording fork

Based on [FaulMit/captail](https://github.com/FaulMit/captail) at
`48414d58950f7c4103ea1194a087e06c1d6ab64b` (0.3.0).
Upstream's GPL-2.0-or-later license and notices remain in effect.

## Controls

Keep the dashboard in Instant Replay mode to use both outputs together:

- **Save replay** retains your existing configured shortcut (upstream default:
  Ctrl+Shift+F10).
- **Alt+PageDown** starts/stops independent continuous recording (new default).
- **Ctrl+Shift+F9** enables/disables replay without stopping that recording.
- The dashboard and tray also have an independent recording action.
- Settings / Hotkeys accepts unmodified keys such as PageUp and PageDown.

The legacy Recording mode remains available for compatibility. Its primary
shortcut still toggles recording. The new shortcut is independently configurable.
Capture settings requiring an encoder restart are blocked during a recording.
Disabling replay during a recording leaves the shared graph warm; enabling it
again starts a fresh retained replay window. Both outputs use the same video
and audio settings and one set of encoders.

## File compatibility and notifications

RAM replay saves use ordinary faststart MP4. Long recordings use fragmented MP4
while writing, then automatically remux to ordinary MP4 after stop. This copies
every stream without re-encoding. An unsuccessful remux retains the source file.
The remux temporarily needs additional disk space roughly equal to the recording.
MKV/Opus behavior is unchanged.

The reproduced Windows duration issue involved a fragmented MP4 whose duration
Windows Shell could not read. A regular MP4 remux retained its H.264/AAC streams
and restored the correct duration and seek index.

Notification windows are prepared at startup and appear without a fade-in.
Start confirmation follows OBS accepting the recording output. Starting capture
from an idle application still requires GPU/audio/capture initialization.

## Build

Use Windows x64 and the .NET SDK selected by `global.json`.
The standard upstream source build also needs Visual Studio C++ Build Tools and
CMake for the native components:

```powershell
dotnet restore .\src\Captail\Captail.csproj --locked-mode
dotnet build .\Captail.sln -c Release --no-restore
```

For a managed-only build using the unchanged native libraries from an existing
Captail 0.3.0 installation or extracted Portable package:

```powershell
.\tools\BuildWithInstalledRuntime.ps1 -InstalledRoot 'C:\Apps\Captail'
```

The self-contained output is `artifacts\custom-build`. Optional `-Dotnet` and
`-Output` arguments select an SDK executable and output directory. This path
does not rebuild native sources and must not be used after changing them.
The opt-in targets do not alter the standard upstream native build workflow.

For installation, exit Captail, back up the existing program folder and
`%APPDATA%\Captail\config.json`, then use the complete published output.
Settings use the same paths and format as upstream; only `ToggleRecordingHotkey`
is added. Do not run both builds simultaneously.

This repository has no fork binary release yet. In-app updates from builds made
from this fork target `SkyIIneR9/captail`, not upstream. Earlier custom builds
made before the fork was created still target upstream and should be rebuilt
to pick up the new update channel.

## Validation

Validated on Windows 10 with NVIDIA RTX 4060, H.264 + AAC, desktop capture:

- Release and Debug builds: zero warnings/errors.
- Real capture: simultaneous recording/replay, save during recording, replay
  disable/re-enable, recording stop with replay still running, and recording-only
  start/stop. RAM and disk buffers passed.
- Full decode of test files with bundled FFmpeg succeeded. Windows Shell reported
  finite durations on generated replay and recording files.
- Installed Release: separate start/save/stop hotkeys worked without mode changes.
- UI: independent dashboard action, separate hotkey field, and unmodified PageUp
  capture checked. Existing configuration values were preserved.
- Capture/player, issue 41, fullscreen-overlay hotkeys, UI/runtime, startup UI,
  localized layout, and agent-context regression scripts passed.

The Debug build includes `--qa-independent-recording` and an optional `--disk`
switch for real capture regression. Exit other Captail instances first. The test
temporarily changes capture settings, restores them on normal completion, and
leaves test clips and PASS/FAIL evidence in `verification` beside the executable.
Back up settings before testing; a process crash can prevent restoration.

Exclusive-fullscreen game behavior and long multi-hour recording were not tested.
