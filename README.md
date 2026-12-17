# Taskbar LED

A tiny, icon-only tray app that brings back the classic HDD activity LED — and adds live **CPU**, **RAM**, **upload** and **download** indicators next to your clock.

No floating window, no panel, no popups. Taskbar LED puts up to five small icons in the Windows 11 taskbar's notification area (system tray), each drawn in code at the taskbar's icon size:

| Disk LED | CPU | RAM | Upload | Download |
| --- | --- | --- | --- | --- |
| Round LED that flashes with physical disk I/O | Blue ring gauge | Violet ring gauge | Orange arrow LED | Mint arrow LED |

![Taskbar meters: CPU, RAM, upload and download icons](docs/meter-icons.png)

![Taskbar LED states](docs/icon-states.png)

## Features

- **Icon only** — no windows, no ads, no telemetry, no network access.
- **Five indicators, each independently toggleable** from right-click → **Tray icons**:
  - **Disk LED** — flashes with real SSD/HDD activity, sampled 10 times per second from Windows' `PhysicalDisk` performance counters. Three styles: `Classic green`, `Read green / Write red` (yellow when both), and `Amber`.
  - **CPU** — a blue ring gauge whose arc and inner glow grow with total CPU load across all logical processors.
  - **RAM** — a violet ring gauge showing physical memory in use.
  - **Upload** — an orange LED with an up-arrow that flashes with network upload traffic.
  - **Download** — a mint LED with a down-arrow that flashes with network download traffic.
- **Live tooltips** — hover any icon for exact numbers, e.g. `CPU usage 10.0% · 16 logical processors`, `RAM usage 9.1 GB used of 31.9 GB · 28%`, `Upload speed 1.2 MB/s`, or the disk's `R` / `W` speeds.
- **Sensitivity presets** — Calm, Balanced, Sensitive: tune how easily the disk LED and network arrows react.
- **Shared right-click menu** — Pause disk LED, Tray icons, Disk LED style, Sensitivity, Start with Windows, About, Exit.
- **Single small exe** — about 430 KB including its multi-size icon, built on the .NET Framework 4.8 that ships with Windows 10/11 (no runtime to install). Typically 1–3% of one CPU core (under 0.2% of total CPU on a 16-thread machine) and ~50–55 MB working set on the test machine.
- **Per-user install** — no administrator rights required.

## Install

**Full step-by-step guide (download, install, pin, verify, update, uninstall, troubleshoot): [INSTALL.md](INSTALL.md)**

### Quick start

1. **Get the files** — download `TaskbarLed-v1.1.0.zip` from the [latest release](https://github.com/iliass-f/taskbar-led/releases/latest) and extract it, or clone this repository:
   ```powershell
   gh repo clone iliass-f/taskbar-led
   ```
2. **Open the folder** that contains `scripts\install.ps1` in PowerShell or Terminal and run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
   ```
3. **Pin the icons** next to the clock (once):
   - Click the **`^`** (Show hidden icons) button on the taskbar and **drag each Taskbar LED icon onto the taskbar** (Windows may put newly added icons in the overflow first), or
   - Open **Settings → Personalization → Taskbar → Other system tray icons** (or `ms-settings:taskbar`) and switch the **Taskbar LED** icons on.

The installer copies `dist\TaskbarLed.exe` to `%LOCALAPPDATA%\Programs\TaskbarLed\`, adds a **Taskbar LED** shortcut to your Start menu, enables **Start with Windows** for the current user, and launches the app. It keeps your existing settings. Pass `-NoAutostart` or `-NoLaunch` to skip either step.

No admin rights are needed. To try it without installing, just run `dist\TaskbarLed.exe`. Microsoft's taskbar guide documents both the tray toggle and drag-and-drop method ([link](https://support.microsoft.com/en-us/windows/customize-the-taskbar-notification-area-e159e8d2-9ac5-b2bd-61c5-bb63c1d437c3)).

## What each icon shows

| Icon | Look | What it measures | Tooltip example |
| --- | --- | --- | --- |
| **Disk LED** | Glossy round LED; dark when idle | Physical disk reads and writes across all disks (`_Total`) | `Disk LED — READING` / `R 32.5 MB/s   W 0 B/s` |
| **CPU** | Blue ring gauge, clockwise from 12 o'clock + glowing core | Total CPU load across all logical processors, smoothed (~0.65 s) | `CPU usage` / `10.0%  ·  16 logical processors` |
| **RAM** | Violet ring gauge + glowing core | Physical memory in use (`total − available`) | `RAM usage` / `9.1 GB used of 31.9 GB  ·  28%` |
| **Upload** | Orange LED with an up-arrow | Network bytes sent per second across physical adapters | `Upload speed` / `1.2 MB/s` |
| **Download** | Mint LED with a down-arrow | Network bytes received per second across physical adapters | `Download speed` / `14.5 MB/s` |

Live capture from the real tray while the SSD was first written and then read (Disk LED in Read green / Write red mode): dark/green flicker → red (writes) → dark → green (reads).

![Tray LED flashing green and red during disk I/O](docs/tray-flash-sequence.png)

Live capture of all five icons during a 6-thread CPU load plus a download and an upload: the orange upload arrow and mint download arrow light up, the disk LED flashes, the violet RAM gauge holds steady, and the blue CPU gauge fills while the load runs and relaxes afterwards.

![Taskbar meters flashing during CPU and network load](docs/tray-meters-live.png)

## Using the icons

| Action | What happens |
| --- | --- |
| Hover any icon | Tooltip shows that indicator's live values |
| Left-click | Nothing — there is deliberately no window |
| Right-click any icon | Opens the shared settings menu |
| **Pause disk LED / Resume disk LED** | Freezes the disk light dark without exiting; CPU, RAM and network icons keep running |
| **Tray icons** | Show or hide **Disk LED**, **CPU usage**, **RAM usage**, **Upload speed**, **Download speed**. At least one icon always stays visible |
| **Disk LED style** | `Classic green`, `Read green / Write red`, `Amber` |
| **Sensitivity** | `Calm`, `Balanced`, `Sensitive` |
| **Start with Windows** | Toggles the per-user startup entry |
| **About Taskbar LED** | Version and data-source info |
| **Exit** | Stops the app and removes all of its tray icons until the next launch |

### Sensitivity presets

| Preset | Disk: throughput to start glowing | Disk: minimum active time | Network: speed to start glowing (each arrow) |
| --- | --- | --- | --- |
| Calm | 1 MB/s | 12% | 512 KB/s |
| Balanced (default) | 128 KB/s | 3.5% | 32 KB/s |
| Sensitive | 16 KB/s | 1% | 4 KB/s |

Both the disk LED and the network arrows reach full brightness at 200–300× their starting threshold (for the arrows: ≈150 MB/s on Calm, ≈9.6 MB/s on Balanced, ≈1.2 MB/s on Sensitive). CPU and RAM gauges are not affected by this setting.

## How it works

Everything is sampled **10 times per second** (every 100 ms), and icons are only redrawn when their rendered state changes.

### Disk LED

Samples these Windows performance counters for all physical disks (`_Total`):

- `\PhysicalDisk(_Total)\Disk Read Bytes/sec`
- `\PhysicalDisk(_Total)\Disk Write Bytes/sec`
- `\PhysicalDisk(_Total)\% Idle Time`

The LED target brightness is the larger of:

- **Throughput** — a logarithmic ramp from the sensitivity threshold up to 200× that threshold, so both small flurries and full-speed copies show up; and
- **Active time** — a ramp driven by `100 − % Idle Time`, which catches many small operations even when throughput is low.

The LED turns on immediately and decays with a 55 ms afterglow, giving the characteristic quick flicker of a hardware LED rather than a slow meter.

### CPU and RAM

- **CPU** — `GetSystemTimes` deltas across all logical processors (`1 − idle / (kernel + user)`), smoothed with a 0.65 s exponential moving average. The gauge maps 0–100% to a 40-step ring plus a glowing core.
- **RAM** — `GlobalMemoryStatusEx`: physical memory in use = `ullTotalPhys − ullAvailPhys`; the percentage drives the same ring gauge in violet.

### Upload and Download

- Reads the `Network Interface` performance counters `Bytes Sent/sec` and `Bytes Received/sec` for each physical network adapter and sums them.
- Loopback, virtual, Hyper-V/vEthernet, tunnel/VPN and similar adapters are skipped so traffic that traverses a virtual switch or VPN is counted once, at the physical NIC.
- Each direction is mapped to a target brightness with a logarithmic ramp from the sensitivity threshold up to 300× that threshold.
- The arrows use the same glossy LED rendering as the disk light, with an instant attack and a 140 ms exponential afterglow so short packet bursts stay visible.

### Notes

- **Why cached files sometimes don't blink:** the disk counters measure I/O that actually reaches the physical drive, just like the wire that fed an old case LED. Data served from Windows' file cache may not touch the SSD until it is flushed. Background OS writes can also produce the occasional idle flicker — that is expected and is exactly what a real drive LED shows.
- If the disk counters are unavailable, the Disk LED stays dark and its tooltip reports `counters unavailable`; the app retries every 5 seconds. If no physical network adapter counters are found, the upload and download arrows simply stay dark.
- Icons are rendered in code at the shell's current small-icon size (16 px at 100% scaling, 24 px at 150%, etc.), so they stay crisp on high-DPI and on both dark and light taskbars.

## Files and settings

Settings and logs live in `%APPDATA%\TaskbarLed\`:

- `settings.ini` — `Mode`, `Sensitivity`, `Paused`, `ShowDisk`, `ShowCpu`, `ShowRam`, `ShowUpload`, `ShowDownload` (all `Show*` default to `True`)
- `error.log` — only created if something goes wrong

Startup registration is `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\TaskbarLed`.

## Build from source

Requirements: Windows 10/11 with .NET Framework 4.x (the inbox `csc.exe`), PowerShell 5.1 or later. No Visual Studio or SDK needed.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -ExecutionPolicy Bypass -File scripts\install.ps1
powershell -ExecutionPolicy Bypass -File scripts\package.ps1
```

`build.ps1` regenerates `assets\TaskbarLed.ico` and compiles `src\*.cs` into `dist\TaskbarLed.exe`. `package.ps1` creates `release\TaskbarLed-v1.1.0.zip`.

## Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File scripts\uninstall.ps1
```

That stops Taskbar LED and removes the installed files, Start menu shortcut, and startup entry. Add `-RemoveSettings` to also delete `%APPDATA%\TaskbarLed`.

## Project layout

```
TaskbarLed\
  README.md                       Overview, usage, alternatives, sources
  INSTALL.md                      Full installation, pinning, update, uninstall, troubleshooting guide
  dist\TaskbarLed.exe             Ready-to-run app
  docs\icon-states.png            Preview of the Disk LED frames and styles
  docs\meter-icons.png            Preview of the CPU, RAM, upload and download icons
  docs\tray-flash-sequence.png    Live capture of the disk LED flashing green/red
  docs\tray-meters-live.png       Live capture of all five icons under CPU + network load
  assets\TaskbarLed.ico           Multi-size app icon (generated)
  scripts\build.ps1               Compiles with the inbox .NET Framework csc.exe
  scripts\make-icon.ps1           Generates the .ico
  scripts\install.ps1             Per-user install + shortcut + startup + launch
  scripts\uninstall.ps1           Removes files, shortcut and startup entry
  scripts\package.ps1             Builds the release ZIP
  src\Program.cs                  Tray icon host, timer, tooltips, right-click menu, icon toggles
  src\DiskMonitor.cs              PhysicalDisk counters -> LED level/colour/state
  src\SystemMonitor.cs            CPU (GetSystemTimes), RAM (GlobalMemoryStatusEx), network counters
  src\LedVisuals.cs               Glossy LED drawing + cached Disk LED tray frames
  src\MeterVisuals.cs             Ring gauges, arrow LEDs and their cached tray frames
  src\MenuRenderer.cs             Dark right-click menu style
  src\Settings.cs                 Settings file + HKCU startup registration
  src\NativeMethods.cs            Win32 interop (DestroyIcon, GetSystemTimes, GlobalMemoryStatusEx)
  src\AssemblyInfo.cs             Version/assembly metadata
  src\app.manifest                Per-monitor DPI awareness, asInvoker
  .gitignore / .gitattributes     Repo hygiene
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
