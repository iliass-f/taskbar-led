<div align="center">

<h1>Taskbar LED</h1>

<p><strong>Your PC's friendliest little corner.</strong><br>
A classic drive-activity LED, CPU &amp; RAM gauges, and upload/download arrows — living quietly in your Windows 11 tray.</p>

<p>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-4DA6FF?style=for-the-badge&amp;logo=windows11&amp;logoColor=white" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/single%20exe-~430%20KB-FF9F45?style=for-the-badge" alt="Single exe, about 430 KB">
  <img src="https://img.shields.io/badge/telemetry-zero-2EE6A6?style=for-the-badge" alt="Zero telemetry">
  <img src="https://img.shields.io/badge/windows-none-B388FF?style=for-the-badge" alt="No windows">
</p>

<p>
  <a href="#get-started-in-30-seconds">⚡ Get started</a> ·
  <a href="#meet-the-five-icons">🎛 Meet the icons</a> ·
  <a href="#make-it-yours">🎨 Make it yours</a> ·
  <a href="#quiet-by-design">🔒 Quiet by design</a> ·
  <a href="#under-the-hood">🧠 How it works</a> ·
  <a href="INSTALL.md">📖 Full install guide</a>
</p>

<img src="docs/demo.gif" alt="Animated demo of the five Taskbar LED indicators — Upload, Download, Disk LED, RAM and CPU — reacting to a real download, CPU load, upload and disk writes" width="880">

<p><sub>An 11-second loop recorded from live system telemetry: a real download, a 6-thread CPU load with upload and disk writes, then everything settling back down.</sub></p>

</div>

## Hey, welcome 👋

Remember the little blinking light on old PC cases? The one that told you, without a single number, “yep — the computer is doing something”?

Modern laptops and SSDs are silent. **Taskbar LED** brings that feeling back as five tiny, carefully drawn icons next to your clock — and adds a few helpful friends:

- a **classic disk LED** that flashes as your SSD reads and writes,
- a **blue CPU ring** and a **violet RAM ring** that fill up as your PC works,
- an **orange Upload arrow** and a **mint Download arrow** that light up with network traffic.

No window to manage. No popup to close. Nothing to babysit. It just sits in your tray, doing its thing. ✨

## Get started in 30 seconds

⚡ **Four small steps. No admin rights. Nothing else to install.**

1. **Grab the ZIP** — download `TaskbarLed-v1.1.0.zip` from the [latest release](https://github.com/iliass-f/taskbar-led/releases/latest) and extract it.
2. **Open the `TaskbarLed` folder in Terminal** — in File Explorer, right-click an empty spot inside the folder → **Open in Terminal**.
3. **Run the installer** — paste this and press Enter:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
   ```
4. **Pin your icons once** — Windows may tuck new tray icons under **`^`** (Show hidden icons). Click `^` and drag each LED / gauge / arrow icon onto the taskbar, or open **Settings → Personalization → Taskbar → Other system tray icons** (or just open `ms-settings:taskbar`) and switch the **Taskbar LED** icons on.

> [!TIP]
> The installer lives in your user folder (`%LOCALAPPDATA%\Programs\TaskbarLed`), adds a **Taskbar LED** shortcut to your Start menu, turns on **Start with Windows**, and launches the app. Prefer to skip installing? Just double-click `dist\TaskbarLed.exe`.

New to PowerShell or want the details? The **[full installation guide](INSTALL.md)** covers installer options, verification steps, updating, uninstalling, manual cleanup, and troubleshooting.

## Meet the five icons

Each icon is a tiny live instrument. Hover over any of them for the exact numbers.

| Icon | What it looks like | What it tells you | Hover example |
| --- | --- | --- | --- |
| 🟠 **Upload** | Orange LED with an up-arrow | How fast your PC is sending data | `Upload speed` / `1.2 MB/s` |
| 🟢 **Download** | Mint LED with a down-arrow | How fast data is arriving | `Download speed` / `14.5 MB/s` |
| 💡 **Disk LED** | Round glass LED that glows and fades | Real reads and writes hitting your physical disk | `Disk LED — READING` / `R 32.5 MB/s   W 0 B/s` |
| 🟣 **RAM** | Violet ring gauge with a glowing core | Share of physical memory in use | `RAM usage` / `9.1 GB used of 31.9 GB  ·  28%` |
| 🔵 **CPU** | Blue ring gauge with a glowing core | Total CPU load across all logical processors | `CPU usage` / `10.0%  ·  16 logical processors` |

- **At rest:** the arrows and disk LED go dark. The CPU and RAM rings always show a live baseline.
- **Under load:** the rings fill clockwise from 12 o’clock; the LEDs brighten, shift colour, and fade quickly like real hardware.
- **Disk moods:** `Classic green`, `Read green / Write red` (green reads, red writes, yellow when both happen together), or `Amber`.

![CPU, RAM, upload and download icon states](docs/meter-icons.png)

![Disk LED states: Classic green, Read green / Write red, Amber](docs/icon-states.png)

<details>
<summary><strong>Peek at real tray captures (raw 24 px icons from the actual taskbar)</strong></summary>

<br>

Disk LED flashing green/red as the SSD is read and written:

![Disk LED capture sequence](docs/tray-flash-sequence.png)

All five icons under CPU, disk and network load:

![All five tray meters during live load](docs/tray-meters-live.png)

The animated demo at the top was recorded from real system telemetry using the app’s own icon renderer at demo scale, so every flash and every number matches what the tray icons were doing.

</details>

## Make it yours

Right-click **any** of the icons — they all open the same friendly little menu.

| I want to… | Do this |
| --- | --- |
| Pause the disk light | Right-click → **Pause disk LED** (the other four keep running) |
| Pick which icons I see | Right-click → **Tray icons** → tick or untick **Disk LED**, **CPU usage**, **RAM usage**, **Upload speed**, **Download speed**. Your choice is saved, and the last visible icon can’t be hidden by accident |
| Change the disk LED’s mood | Right-click → **Disk LED style** → **Classic green**, **Read green / Write red**, or **Amber** |
| Make it calmer — or more sensitive | Right-click → **Sensitivity** → **Calm**, **Balanced**, or **Sensitive** |
| Launch it with Windows | Right-click → **Start with Windows** |
| End the party | Right-click → **Exit** |

Left-clicking does nothing — on purpose. There is no window to open. 😌

### Sensitivity presets

| Preset | Disk LED starts glowing at | Network arrows start glowing at | Feels like |
| --- | --- | --- | --- |
| **Calm** | 1 MB/s or 12% active time | 512 KB/s | Only the big stuff |
| **Balanced** (default) | 128 KB/s or 3.5% active time | 32 KB/s | Everyday sweet spot |
| **Sensitive** | 16 KB/s or 1% active time | 4 KB/s | Catches even tiny blips |

The disk LED reaches full brightness at about 200× its starting threshold; the arrows at about 300×. CPU and RAM gauges are not affected by this setting.

Your choices are stored in `%APPDATA%\TaskbarLed\settings.ini` — `Mode`, `Sensitivity`, `Paused`, and the five `Show*` switches.

## Quiet by design

- 🔒 **100% local** — no network calls, no telemetry, no ads, no accounts, no update pings.
- 🪟 **Zero windows** — no popups, no panels, no notifications. Just tray icons, tooltips and a right-click menu.
- 🪶 **Tiny & self-contained** — one ~430 KB `.exe` on the .NET Framework 4.8 already included with Windows 10/11. No runtime download, no admin rights.
- 🌱 **Light on resources** — typically 1–3% of one CPU core (under 0.2% of total CPU on a 16-thread PC) and ~50–55 MB working set with all five icons showing.
- 🧹 **Easy to remove** — per-user install; one script takes everything back out.

## Under the hood

For the curious: every indicator updates **10 times per second** (every 100 ms), and icons are only redrawn when their rendered state changes.

- **Disk LED** reads Windows’ `PhysicalDisk` counters (`Disk Read Bytes/sec`, `Disk Write Bytes/sec`, `% Idle Time`). Brightness blends a logarithmic throughput ramp with an active-time ramp, and the LED attacks instantly then fades with a 55 ms afterglow — the quick flicker of a real drive light.
- **CPU** derives total load from `GetSystemTimes` deltas across all logical processors, smoothed with a 0.65 s exponential average.
- **RAM** uses `GlobalMemoryStatusEx`: physical memory in use = total − available.
- **Upload / Download** sum the `Network Interface` counters `Bytes Sent/sec` and `Bytes Received/sec` across physical adapters. Loopback, virtual switches, tunnels and VPN adapters are skipped so each byte is counted once. The arrows use a 140 ms afterglow so short bursts stay visible.
- **Icons** are drawn in code with GDI+ at the shell’s current small-icon size (16 px at 100% scaling, 24 px at 150%, etc.), so they stay crisp on high-DPI displays and on light or dark taskbars.

> [!NOTE]
> **Why cached files sometimes don’t blink:** the disk counters measure I/O that actually reaches the physical drive — just like the wire that fed an old case LED. Data served from Windows’ file cache may not touch the SSD until it is flushed. Background OS writes can also cause the occasional quiet-time flicker; that is real disk activity. If the disk counters are unavailable, the Disk LED stays dark and its tooltip says `counters unavailable` while the app retries every 5 seconds. If no physical network adapter is found, the arrows simply stay dark.

## Troubleshooting

| Hmm… | Try this |
| --- | --- |
| I can’t see the icons | They may be waiting in the **`^`** overflow. Drag them onto the taskbar, or enable them under **Settings → Personalization → Taskbar → Other system tray icons**. |
| One icon disappeared | Right-click another Taskbar LED icon → **Tray icons** → tick it again. |
| The disk LED stays dark | Right-click → **Sensitivity → Sensitive**. Files still in Windows’ RAM cache won’t blink until they hit the SSD — copy a large file to test. |
| Upload / Download stay dark | Set **Sensitivity → Sensitive** and make sure a physical network adapter is connected. |
| PowerShell says running scripts is disabled | Run `powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1`. If the ZIP came from the internet, also run `Get-ChildItem .\scripts\*.ps1 \| Unblock-File`. |
| SmartScreen warns about the exe | It isn’t code-signed yet: click **More info → Run anyway**, or build it yourself with `scripts\build.ps1`. |

More help lives in **[INSTALL.md → Troubleshooting](INSTALL.md#troubleshooting)**.

## Build and uninstall

<details>
<summary><strong>Build from source (no Visual Studio needed)</strong></summary>

<br>

You need Windows 10/11, the inbox .NET Framework 4.x C# compiler (`csc.exe`), and PowerShell 5.1 or later.

```powershell
# Rebuild dist\TaskbarLed.exe and assets\TaskbarLed.ico
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# Install the freshly built exe
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1

# Create a release ZIP in release\TaskbarLed-v1.1.0.zip
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
```

</details>

<details>
<summary><strong>Uninstall</strong></summary>

<br>

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1
```

That stops Taskbar LED and removes the installed files, Start menu shortcut, and startup entry. Add `-RemoveSettings` to also delete `%APPDATA%\TaskbarLed`. Manual cleanup steps are in [INSTALL.md](INSTALL.md#7-uninstall).

</details>

<details>
<summary><strong>Project map</strong></summary>

<br>

```text
TaskbarLed/
  README.md                     This page
  INSTALL.md                    Full installation, pinning, update, uninstall and troubleshooting guide
  dist/TaskbarLed.exe           Ready-to-run app
  docs/demo.gif                 Animated demo of all five indicators
  docs/meter-icons.png          CPU, RAM, upload and download icon states
  docs/icon-states.png          Disk LED states and styles
  docs/tray-flash-sequence.png  Real tray capture: disk LED flashing green/red
  docs/tray-meters-live.png     Real tray capture: all five icons under load
  assets/TaskbarLed.ico         Multi-size app icon
  scripts/                      build.ps1, make-icon.ps1, install.ps1, uninstall.ps1, package.ps1
  src/Program.cs                Tray host, timer, tooltips, shared menu, icon toggles
  src/DiskMonitor.cs            PhysicalDisk counters -> LED level, colour, state
  src/SystemMonitor.cs          CPU, RAM and network sampling
  src/LedVisuals.cs             Glossy LED renderer + cached Disk LED frames
  src/MeterVisuals.cs           Ring gauges, arrow LEDs and cached meter frames
  src/MenuRenderer.cs           Dark right-click menu style
  src/Settings.cs               Settings file + per-user startup registration
  src/NativeMethods.cs          Win32 interop (DestroyIcon, GetSystemTimes, GlobalMemoryStatusEx)
  src/AssemblyInfo.cs           Version metadata
  src/app.manifest              Per-monitor DPI awareness, asInvoker
```

</details>

## Existing alternatives

Taskbar LED was built to be a tray-only, single-exe option with no window. If you’d rather use someone else’s drive light, these are worth a look:

| Tool | What it offers | Notes |
| --- | --- | --- |
| [DiskMon](https://learn.microsoft.com/en-us/sysinternals/downloads/diskmon) (Sysinternals / Microsoft) | Logs disk activity; with `diskmon /l` or **Options → Minimize to Tray** it acts as a tray disk light, green for reads and red for writes | Free; also a full disk-monitor window |
| [HDD LED Pro](https://hddledpro.com/) | Real-time HDD/SSD LED in the tray and/or on screen, read/write colours, styles | Freeware, portable; v1.40 (2024) |
| [SSD-LED](https://github.com/SIRprise/SSD-LED) | Open-source drive activity indicator with configurable colours, threshold, interval and autostart | .NET 4.5+; latest release v1.0.7.5 |
| [DiskMonitor](https://apps.microsoft.com/detail/9mv95q28jkhh) (Microsoft Store) | Colour-coded tray icon showing overall drive usage percentage | Free; simple idle/light/medium/heavy states |
| [HDD Light](https://evlarsoft.com/apps/hdd-light-activity-indicator) (EvlarSoft) | Tray LED with afterglow, sensitivity threshold, lamp styles, read/write colours, autostart | Paid ($2.49) |

## Sources

- Microsoft Support — [Customize the Taskbar in Windows](https://support.microsoft.com/en-us/windows/customize-the-taskbar-notification-area-e159e8d2-9ac5-b2bd-61c5-bb63c1d437c3) (how to toggle and drag notification-area icons; accessed Dec 2026)
- Microsoft Learn / Sysinternals — [DiskMon](https://learn.microsoft.com/en-us/sysinternals/downloads/diskmon)
- GitHub — [SIRprise/SSD-LED](https://github.com/SIRprise/SSD-LED) and [releases](https://github.com/SIRprise/SSD-LED/releases)
- [HDD LED Pro](https://hddledpro.com/)
- Microsoft Store — [DiskMonitor](https://apps.microsoft.com/detail/9mv95q28jkhh)
- EvlarSoft — [HDD Light](https://evlarsoft.com/apps/hdd-light-activity-indicator)

---

<p align="center"><sub>Made with care for people who miss the blinking light. 💚</sub></p>
