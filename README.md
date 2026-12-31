# FancyZones Hotkeys

**English** · [한국어](README_kr.md) · [Example settings](presets.yaml) · [Build](#build-and-test)

A Windows tray app for moving the active window to a specific monitor or a custom PowerToys FancyZones zone. **Tap Shift three times within 500 ms** to center the window on its current monitor.

Centering and monitor moves work on their own. For zone shortcuts, create a custom grid or canvas in FancyZones. PowerToys still handles layout editing and Shift-drag.

<p align="center">
  <img src="assets/fancyzones_hotkey.gif" width="800" alt="Moving a window between monitors with keyboard shortcuts">
</p>

## Download · Windows x64

[Installer](https://github.com/EggR0/FancyZones-Hotkeys/releases/download/v2.1.0/FancyZonesHotkeys_Setup_v2.1.0.exe) · [Portable ZIP](https://github.com/EggR0/FancyZones-Hotkeys/releases/download/v2.1.0/FancyZonesHotkeys_Portable_v2.1.0.zip) · [Release notes and checksums](https://github.com/EggR0/FancyZones-Hotkeys/releases/tag/v2.1.0)

Both packages include the .NET runtime. Exit the previous copy first. The installer preserves an existing `presets.yaml` and provides the new defaults in `presets.example.yaml`. For portable upgrades, extract to a fresh folder and copy any customized settings across.

## First run

1. Run the installer or extract the entire portable ZIP into a writable folder. Choose one package to avoid shortcut conflicts.
2. Start `FancyZonesHotkeys.exe`. Right-click its tray icon and choose **모니터 번호 및 단축키 지정...** (Assign monitors and shortcuts).
3. Each display shows its device number and assigned shortcuts. Select the monitor for each row and click **저장** (Save). These are Windows `DISPLAY` numbers, which can differ from the labels in Display Settings.
4. Focus a window and try the shortcuts below. To change them, choose **Open Settings (presets.yaml)**, save as UTF-8 and choose **Reload Settings**.

### Shortcuts in the repository sample

The [default sample](presets.yaml) uses example device numbers. Change them for your setup. [presets_kr.yaml](presets_kr.yaml) is an alternative that assigns Alt+1 and Alt+2 to zones on the current monitor. The app only loads the file named `presets.yaml` next to the executable.

| Shortcut | Action |
| --- | --- |
| Shift × 3 | Center on the current screen. Restore a maximized window first. |
| Alt+1 / Alt+2 / Alt+3 | Fill the assigned screen. The sample targets displays 3, 2 and 1 respectively. |
| Alt+Shift+← / → | Move to the previous or next monitor, preserving relative position and size. |
| Ctrl+Alt+F / Ctrl+Alt+C | Maximize on display 2 or center in the work area of display 1. |
| Ctrl+Alt+M | Set a 1280 × 720 window at offset (100, 100) on display 2. |
| Ctrl+Alt+1 / Ctrl+Alt+Q | Move to the first zone of the assigned custom layout on display 1 or 2. |
| Ctrl+Alt+F9 / Ctrl+Alt+F10 | Refresh displays or reload the file. Both examples start disabled. |

## Change the centering gesture

Edit the existing `settings.center-window` block. This example changes the gesture to two F8 taps in 800 ms.

```yaml
settings:
  center-window:
    enabled: true
    key: F8
    count: 2
    interval-ms: 800
    restore-maximized: true
    use-work-area: false
```

- **Key** accepts one key, such as `Shift`, `LShift`, `RShift`, `Ctrl` or `F8`. Its normal input still reaches the focused app. The gesture uses Windows Raw Input and does not save typed text.
- **Timing** runs from the first press through the last release. Set `count` to 1–10 and `interval-ms` to 1–60000. Holding a key counts once. Other keys interrupt the sequence.
- **Position** uses the full screen center by default. Set `use-work-area: true` to center within the area outside the taskbar. Both modes keep the window inside the work area.

## Displays and recovery

| When | Tray command |
| --- | --- |
| You edited the YAML file | **Reload Settings** validates the file and re-registers shortcuts. Correct any reported error and reload again. |
| A driver update, dock or wake changed the screens | **Refresh Displays & Hotkeys** rescans devices using the settings already in memory. |
| A shortcut goes to the wrong display | **모니터 번호 및 단축키 지정...** shows the current assignments. Reassign the shortcut or choose the YAML default for that row. |

Automatic refresh waits 1200 ms after the last display, device or wake event. By default it retries once after 3500 ms if a device or shortcut is unavailable. Adjust the triggers, delay and retry policy in `settings.display-refresh`.

Saved assignments live in `%LOCALAPPDATA%\FancyZonesHotkeys\display-bindings.json`. The app checks the monitor model and connector before falling back to screen position. Recheck identical panels after swapping cables. Set `settings.displays.use-saved-bindings` to `false` to use only the YAML numbers.

For stacked or offset monitors, `cycle-order: []` follows the assigned Alt+1 through Alt+9 monitor shortcuts, then remaining displays by number. Use a list such as `cycle-order: [2, 1, 3]` for a fixed order. Set `wrap: false` to stop at the ends.

## Customize shortcuts

In `presets`, use `enabled: false` to disable one entry. A preset can refer to a reusable `target` and override individual fields. Explicit shortcuts take priority over generated zone shortcuts.

- **Monitor** accepts a device number, `active`, `primary`, `next` or `previous`. Choose `fill`, `maximize`, `center`, `preserve-size`, `preserve-relative`, `top-left` or `custom`. Custom coordinates are pixels from the work area's top-left corner.
- **Zone** reads custom layouts from `%LOCALAPPDATA%\Microsoft\PowerToys\FancyZones`. Use `layout: '@applied'` with an applied custom layout, or specify its name or UUID. Zone numbers start at 1. Built-in templates are skipped by automatic assignment.
- **Other settings** include `hotkeys-enabled`, `auto-generate-hotkeys`, the modifier and digit range, notifications and Windows shortcuts. The centering gesture has its own switch. A value of `null` for `run-on-startup` or `add-to-start-menu` preserves the current shortcut. The installer registers startup separately.

## Build and test

Use Windows x64, the .NET 10 SDK and PowerShell in the repository root. The installer also requires Inno Setup 6. **Back up any edited files in `dist` before running the build script.** It recreates that folder.

```powershell
.\build.ps1
```

For a portable build without Inno Setup, publish to a fresh folder and copy the sample configuration there.

```powershell
dotnet publish .\src\FancyZonesHotkeys\FancyZonesHotkeys.csproj -c Release -r win-x64 --self-contained true -o .\dist\portable
Copy-Item .\presets.yaml .\dist\portable\presets.yaml
```

Run the regression checks and validate both sample files without moving any windows.

```powershell
dotnet run --project .\tests\DisplayRecovery.csproj -- --validate .\presets.yaml .\presets_kr.yaml
.\tests\PackagingConsistency.ps1 -RepositoryRoot $PWD.Path
```

Independent project by EggR0. See the [license](LICENSE) and [third-party notices](THIRD-PARTY-NOTICES.md).
