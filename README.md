# Taskbar LED

A tiny, icon-only tray app that brings back the classic HDD activity LED — for your SSD.

![Taskbar LED states](docs/icon-states.png)

No floating window, no panel, no popups. The app is a single LED icon in the Windows 11 taskbar's notification area (system tray) next to the clock. It sits dark while the disk is idle, lights up and flickers with real physical-disk I/O, and fades quickly between bursts like a hardware LED.

Live capture from the real tray while the SSD was first written and then read: dark/green flicker → red (writes) → dark → green (reads).

![Tray LED flashing green and red during disk I/O](docs/tray-flash-sequence.png)

## Features

- **Icon only** — no windows, no ads, no telemetry, no network access.
- **Flashes with real SSD/HDD activity** — sampled 10 times per second from Windows' `PhysicalDisk` performance counters.
- **Colored LED styles**
  - `Classic green` — one green LED, like a vintage PC (default).
  - `Read green / Write red` — green for reads, red for writes, yellow when both happen together.
  - `Amber` — a warm single-color LED.
- **Live tooltip** — hover the icon to see the current state and read/write speeds, e.g. `R 14.2 MB/s   W 1.8 MB/s`.
- **Sensitivity presets** — Calm, Balanced, Sensitive.
- **Right-click menu** — Pause/Resume, LED style, Sensitivity, Start with Windows, About, Exit.
- **Single small exe** — about 400 KB including its multi-size icon, built on the .NET Framework 4.8 that ships with Windows 10/11 (no runtime to install). Typically under 1% of one CPU core and ~40–55 MB working set on the test machine.
- **Per-user install** — no administrator rights required.

## Install

**Full step-by-step guide (download, install, pin, verify, update, uninstall, troubleshoot): [INSTALL.md](INSTALL.md)**

### Quick start

1. **Get the files** — download `TaskbarLed-v1.0.0.zip` from the [latest release](https://github.com/iliass-f/taskbar-led/releases/latest) and extract it, or clone this repository:
   ```powershell
   gh repo clone iliass-f/taskbar-led
   ```
2. **Open the folder** that contains `scripts\install.ps1` in PowerShell or Terminal and run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
   ```
3. **Pin the LED** next to the clock (once):
   - Click the **`^`** (Show hidden icons) button on the taskbar and **drag the LED icon onto the taskbar**, or
   - Open **Settings → Personalization → Taskbar → Other system tray icons** (or `ms-settings:taskbar`) and switch **Taskbar LED** on.

The installer copies `dist\TaskbarLed.exe` to `%LOCALAPPDATA%\Programs\TaskbarLed\`, adds a **Taskbar LED** shortcut to your Start menu, enables **Start with Windows** for the current user, and launches the app. Pass `-NoAutostart` or `-NoLaunch` to skip either step.

No admin rights are needed. To try it without installing, just run `dist\TaskbarLed.exe`. Microsoft's taskbar guide documents both the tray toggle and drag-and-drop method ([link](https://support.microsoft.com/en-us/windows/customize-the-taskbar-notification-area-e159e8d2-9ac5-b2bd-61c5-bb63c1d437c3)).

Once visible, the LED stays next to the clock and flashes as your drive works.

## Using the LED

| Action | What happens |
| --- | --- |
| Hover the icon | Tooltip shows state (`READING`, `WRITING`, `READ + WRITE`, `BUSY`, `IDLE`, `PAUSED`) and current `R` / `W` speeds |
| Left-click | Nothing — there is deliberately no window |
| Right-click | Settings menu |
| Right-click → **Pause LED / Resume LED** | Freezes the light dark without exiting; right-click to resume |
| Right-click → **LED style** | Classic green, Read green / Write red, Amber |
| Right-click → **Sensitivity** | Calm, Balanced, Sensitive |
| Right-click → **Start with Windows** | Toggles the per-user startup entry |
| Right-click → **Exit** | Stops the LED and removes the tray icon until next launch |

### Sensitivity presets

| Preset | Throughput needed to start glowing | Minimum active time that can light the LED | Good for |
| --- | --- | --- | --- |
| Calm | 1 MB/s | 12% | Ignoring background OS chatter |
| Balanced (default) | 128 KB/s | 3.5% | Everyday use |
| Sensitive | 16 KB/s | 1% | Catching even small I/O |

## How it works

Taskbar LED samples these Windows performance counters for all physical disks (`_Total`):

- `\PhysicalDisk(_Total)\Disk Read Bytes/sec`
- `\PhysicalDisk(_Total)\Disk Write Bytes/sec`
- `\PhysicalDisk(_Total)\% Idle Time`

Every 100 ms the LED target brightness is computed from:

- **Throughput** — a logarithmic ramp from the sensitivity threshold up to 200× that threshold, so both small flurries and full-speed copies show up; and
- **Active time** — a second ramp driven by `100 − % Idle Time`, which catches many small operations even when throughput is low.

The LED turns on immediately and decays with a 55 ms afterglow, giving the characteristic quick flicker of a hardware LED rather than a slow meter. The icon itself is drawn in code at the taskbar's small-icon size, so it is crisp on both dark and light taskbars.

**Why cached files sometimes don't blink:** these counters measure I/O that actually reaches the physical drive, just like the wire that fed an old case LED. Data served from Windows' file cache may not touch the SSD until it is flushed. Background OS writes can also produce the occasional idle flicker — that is expected and is exactly what a real drive LED shows.

If the counters are unavailable (disabled/corrupt performance counters), the icon stays dark and the tooltip reports `counters unavailable`; the app retries every 5 seconds.

## Files and settings

Settings and logs live in `%APPDATA%\TaskbarLed\`:

- `settings.ini` — `Mode`, `Sensitivity`, `Paused`
- `error.log` — only created if something goes wrong

Startup registration is `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\TaskbarLed`.

## Build from source

Requirements: Windows 10/11 with .NET Framework 4.x (the inbox `csc.exe`), PowerShell 5.1 or later. No Visual Studio or SDK needed.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

This regenerates `assets\TaskbarLed.ico` and compiles `src\*.cs` into `dist\TaskbarLed.exe` with the .NET Framework C# compiler.

## Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File scripts\uninstall.ps1
```

That stops Taskbar LED and removes the installed files, Start menu shortcut, and startup entry. Add `-RemoveSettings` to also delete `%APPDATA%\TaskbarLed`.

## Project layout

```
TaskbarLed\
  README.md                     Overview, usage, alternatives, sources
  INSTALL.md                    Full installation, pinning, update, uninstall, troubleshooting guide
  dist\TaskbarLed.exe           Ready-to-run app
  docs\icon-states.png          Preview of the actual LED frames and styles
  docs\tray-flash-sequence.png  Live capture of the tray icon flashing green/red
  assets\TaskbarLed.ico         Multi-size app icon (generated)
  scripts\build.ps1             Compiles with the inbox .NET Framework csc.exe
  scripts\make-icon.ps1         Generates the .ico
  scripts\install.ps1           Per-user install + shortcut + startup + launch
  scripts\uninstall.ps1         Removes files, shortcut and startup entry
  scripts\package.ps1           Builds the release ZIP
  src\Program.cs                Tray icon host, timer, tooltip, right-click menu
  src\DiskMonitor.cs            Performance counters -> LED level/colour/state
  src\LedVisuals.cs             Glossy LED drawing + cached tray icon frames
  src\MenuRenderer.cs           Dark right-click menu style
  src\Settings.cs               Settings file + HKCU startup registration
  src\NativeMethods.cs          DestroyIcon interop
  src\AssemblyInfo.cs           Version/assembly metadata
  src\app.manifest              Per-monitor DPI awareness, asInvoker
  .gitignore / .gitattributes   Repo hygiene
```

## Existing alternatives

Taskbar LED was built to be a tray-only, single-exe option with no window. These existing tools also put a drive light near the clock if you'd rather use someone else's:

| Tool | What it offers | Notes |
| --- | --- | --- |
| [DiskMon](https://learn.microsoft.com/en-us/sysinternals/downloads/diskmon) (Sysinternals/Microsoft) | Logs disk activity; with `diskmon /l` or **Options → Minimize to Tray** it acts as a tray disk light, green for reads and red for writes | Free; also a full disk monitor window |
| [HDD LED Pro](https://hddledpro.com/) | Real-time HDD/SSD LED in the tray and/or on screen, Read/Write colors, styles | Freeware, portable; v1.40 (2024) |
| [SSD-LED](https://github.com/SIRprise/SSD-LED) | Open-source drive activity indicator with configurable colors, threshold, interval and autostart | .NET 4.5+; latest release v1.0.7.5 |
| [DiskMonitor](https://apps.microsoft.com/detail/9mv95q28jkhh) (Microsoft Store) | Color-coded tray icon showing overall drive usage percentage | Free; simple idle/light/medium/heavy states |
| [HDD Light](https://evlarsoft.com/apps/hdd-light-activity-indicator) (EvlarSoft) | Tray LED with afterglow, sensitivity threshold, lamp styles, read/write colors, autostart | Paid ($2.49) |

## Sources

- Microsoft Support — [Customize the Taskbar in Windows](https://support.microsoft.com/en-us/windows/customize-the-taskbar-notification-area-e159e8d2-9ac5-b2bd-61c5-bb63c1d437c3) (how to toggle/drag notification-area icons; accessed Dec 2026)
- Microsoft Learn / Sysinternals — [DiskMon](https://learn.microsoft.com/en-us/sysinternals/downloads/diskmon)
- GitHub — [SIRprise/SSD-LED](https://github.com/SIRprise/SSD-LED) and [releases](https://github.com/SIRprise/SSD-LED/releases)
- [HDD LED Pro](https://hddledpro.com/)
- Microsoft Store — [DiskMonitor](https://apps.microsoft.com/detail/9mv95q28jkhh)
- EvlarSoft — [HDD Light](https://evlarsoft.com/apps/hdd-light-activity-indicator)
