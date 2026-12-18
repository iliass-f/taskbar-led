# Installation guide

Taskbar LED is a **per-user** Windows app: no administrator rights, no setup wizard, no runtime downloads, no background services. The whole app is one small `.exe` plus a couple of PowerShell scripts that put it in place.

> [!TIP]
> **New here?** Watch the 11-second tour first: all five icons reacting to a real download, CPU load, upload and disk writes, then settling back down. It's in the repository [README](README.md) and saved as [docs/demo.gif](docs/demo.gif).

![Taskbar LED demo](docs/demo.gif)

- **Requirements:** Windows 10 or Windows 11 (64-bit). Windows 11 already includes everything needed (.NET Framework 4.8 and PowerShell).
- **What you get:** up to five icon-only indicators in the notification area (system tray) next to the clock — a flashing disk LED plus CPU and RAM ring gauges and upload/download arrow LEDs. There is no window.
- **Repository:** [github.com/iliass-f/taskbar-led](https://github.com/iliass-f/taskbar-led) (private)

## 1. Get the files

Pick **one** of these options.

### Option A — Download the release ZIP (easiest)

1. Sign in to GitHub with the account that has access to the private repository.
2. Open the latest release: [github.com/iliass-f/taskbar-led/releases/latest](https://github.com/iliass-f/taskbar-led/releases/latest).
3. Under **Assets**, download `TaskbarLed-v1.1.0.zip`.
4. Right-click the ZIP → **Extract All…** → choose a folder (for example `Downloads`).
5. Open the extracted `TaskbarLed` folder.

### Option B — Clone with GitHub CLI

```powershell
gh repo clone iliass-f/taskbar-led
cd taskbar-led
```

### Option C — Clone with Git

```powershell
git clone https://github.com/iliass-f/taskbar-led.git
cd taskbar-led
```

The repository is private, so Git will ask you to sign in to GitHub the first time.

## 2. Install

1. Open the folder that contains `scripts\install.ps1` (the repository root, or the extracted `TaskbarLed` folder).
2. Open **PowerShell** or **Terminal** in that folder:
   - In File Explorer, right-click an empty area of the folder → **Open in Terminal** (Windows 11), or
   - press `Win + X` → **Terminal**, then `cd` into the folder, for example:
     ```powershell
     cd "$env:USERPROFILE\Downloads\TaskbarLed"
     ```
3. Run the installer:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

If PowerShell blocks the downloaded scripts, unblock them once and try again:

```powershell
Get-ChildItem .\scripts\*.ps1 | Unblock-File
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

### What the installer does

| Step | Action |
| --- | --- |
| 1 | Stops any copy of Taskbar LED that is already running |
| 2 | Copies `dist\TaskbarLed.exe` to `%LOCALAPPDATA%\Programs\TaskbarLed\TaskbarLed.exe` |
| 3 | Creates a **Taskbar LED** shortcut in your Start menu (`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Taskbar LED.lnk`) |
| 4 | Enables **Start with Windows** for your user only (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\TaskbarLed`) |
| 5 | Starts Taskbar LED |

No administrator rights are requested and nothing is written to `Program Files` or `HKLM`. Your existing settings are kept when you update.

### Installer options

```powershell
# Install but do not enable Start with Windows
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1 -NoAutostart

# Install but do not launch it right away
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1 -NoLaunch

# Both
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1 -NoAutostart -NoLaunch
```

### Portable / no-install alternative

If you only want to try it, just double-click `dist\TaskbarLed.exe`. It writes its settings to `%APPDATA%\TaskbarLed\`, shows only the tray icons, and stops when you choose **Exit** from the right-click menu. You can turn **Start with Windows** on or off from that menu later.

## 3. Pin the icons next to the clock

Taskbar LED registers up to five tray icons: **Upload speed**, **Download speed**, **Disk LED**, **RAM usage** and **CPU usage**. Windows may place newly added tray icons in the hidden-icons overflow at first, so make them visible once:

1. On the taskbar, click **`^`** (**Show hidden icons**).
2. Find each Taskbar LED icon (round LED, blue ring, violet ring, orange up-arrow, mint down-arrow) and **drag it onto the taskbar next to the clock**; **or**
3. Open **Settings → Personalization → Taskbar → Other system tray icons** (the `ms-settings:taskbar` shortcut opens this page) and switch the **Taskbar LED** icons to **On**.

Windows remembers the positions, so you only do this once. See Microsoft's guide: [Customize the Taskbar in Windows](https://support.microsoft.com/en-us/windows/customize-the-taskbar-notification-area-e159e8d2-9ac5-b2bd-61c5-bb63c1d437c3).

![Taskbar LED states](docs/icon-states.png)

![CPU, RAM, upload and download icons](docs/meter-icons.png)

## 4. Check that it works

1. **Disk LED** — dark while the disk is idle; it flickers and glows while the SSD works (copy a large file or open a big app), then fades back to dark. Right-click → **Disk LED style → Read green / Write red** shows reads in green and writes in red (yellow when both happen at once). **Classic green** is the single vintage LED; **Amber** is a warm one.
2. **CPU** — the blue ring fills while the CPU is busy and relaxes when it is idle. Run something heavy (or a big app launch) and watch the blue arc grow.
3. **RAM** — the violet ring shows the share of physical memory in use (for example 28% after a fresh boot on a 32 GB machine).
4. **Upload / Download** — the orange up-arrow and mint down-arrow LEDs light up when data is sent or received. Download a large file or upload one and watch them flash.
5. **Tooltips** — hover any icon for exact live numbers, for example `Disk LED — READING` / `R 32.5 MB/s   W 0 B/s`, `CPU usage` / `10.0%  ·  16 logical processors`, `RAM usage` / `9.1 GB used of 31.9 GB  ·  28%`, `Upload speed` / `1.2 MB/s`, or `Download speed` / `14.5 MB/s`.

Quick checks from PowerShell:

```powershell
# Is it running?
Get-Process TaskbarLed

# Is Start with Windows registered? (prints the command, or nothing if disabled)
(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').TaskbarLed
```

A real capture of the tray icons during CPU load plus network transfers (Upload arrow lighting in orange, Download arrow in mint, Disk LED flashing, RAM steady, CPU ring filling):

![Tray meters flashing during CPU and network load](docs/tray-meters-live.png)

A real capture of the Disk LED during SSD writes (red) and reads (green):

![Tray LED flashing green and red](docs/tray-flash-sequence.png)

## 5. Everyday use

Right-click **any** of the Taskbar LED icons — they all open the same menu:

| Menu item | What it does |
| --- | --- |
| **Pause disk LED / Resume disk LED** | Freezes the disk light dark without exiting; CPU, RAM and network icons keep updating |
| **Tray icons** | Check or uncheck **Disk LED**, **CPU usage**, **RAM usage**, **Upload speed**, **Download speed** to show/hide each icon. At least one icon always stays visible |
| **Disk LED style** | `Classic green`, `Read green / Write red`, or `Amber` |
| **Sensitivity** | `Calm` ignores background noise, `Balanced` is the default, `Sensitive` catches tiny I/O and small network transfers |
| **Start with Windows** | Toggles the per-user startup entry |
| **About Taskbar LED** | Version and data-source info |
| **Exit** | Stops the app and removes all of its tray icons until the next launch |

Left-clicking an icon does nothing on purpose — Taskbar LED never opens a window.

Settings are stored in `%APPDATA%\TaskbarLed\settings.ini`:

```ini
Mode=ReadWrite          # Classic, ReadWrite or Amber
Sensitivity=Balanced    # Calm, Balanced or Sensitive
Paused=False
ShowDisk=True
ShowCpu=True
ShowRam=True
ShowUpload=True
ShowDownload=True
```

If anything goes wrong, a log may be written to `%APPDATA%\TaskbarLed\error.log`.

## 6. Update

1. Download or pull the newer version.
2. Run `scripts\install.ps1` again. It stops the running copy, replaces the exe and keeps your settings and icon choices.
3. If any icons moved back into the hidden-icons overflow after the update, pin them again (step 3).

## 7. Uninstall

Run the uninstaller from the repository folder or extracted ZIP folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1
```

Add `-RemoveSettings` to also delete `%APPDATA%\TaskbarLed` (settings and logs):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1 -RemoveSettings
```

The uninstaller stops Taskbar LED and removes the installed exe, the Start menu shortcut, and the startup entry.

<details>
<summary>Manual uninstall (if you no longer have the scripts)</summary>

1. Right-click any Taskbar LED icon → **Exit**.
2. Delete the folder `%LOCALAPPDATA%\Programs\TaskbarLed`.
3. Delete the shortcut `Taskbar LED` from `%APPDATA%\Microsoft\Windows\Start Menu\Programs`.
4. In Registry Editor, delete the value `TaskbarLed` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` — or run:
   ```powershell
   Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'TaskbarLed' -ErrorAction SilentlyContinue
   ```
5. Optional: delete `%APPDATA%\TaskbarLed`.

</details>

## 8. Build from source (optional)

You only need this if you want to modify the code; the release already includes the compiled `dist\TaskbarLed.exe`.

Requirements: Windows 10/11, the inbox .NET Framework 4.x C# compiler (`csc.exe`), and PowerShell 5.1 or later. No Visual Studio or SDK is needed.

```powershell
# Rebuild dist\TaskbarLed.exe and assets\TaskbarLed.ico
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# Install the freshly built exe
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1

# Create a release ZIP in release\TaskbarLed-v1.1.0.zip
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
```

## Troubleshooting

| Symptom | Fix |
| --- | --- |
| `install.ps1 cannot be loaded because running scripts is disabled` | Run it exactly as shown with `powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1` |
| Scripts downloaded from the browser are blocked | `Get-ChildItem .\scripts\*.ps1 \| Unblock-File`, then run the installer again |
| Windows SmartScreen warns about an unknown publisher | The exe is not code-signed. Click **More info → Run anyway**, or build it locally from source (section 8) |
| Not all icons are visible | Click `^` (Show hidden icons) and drag each Taskbar LED icon onto the taskbar, or enable them under Settings → Personalization → Taskbar → Other system tray icons |
| An icon disappeared after using **Tray icons** | Right-click another Taskbar LED icon → **Tray icons** and check it again. You can't hide the last visible one |
| Disk LED stays dark while using the PC | Set **Sensitivity → Sensitive**. Files served from Windows' RAM cache may not touch the SSD; copy a large file to force real disk I/O |
| Upload / Download arrows stay dark | Set **Sensitivity → Sensitive**. Very small transfers below the threshold are ignored on Calm/Balanced. Also make sure a physical network adapter is connected (VPN/virtual adapters are counted via the physical NIC) |
| Disk tooltip says `counters unavailable` | Windows performance counters are disabled or damaged. Check `%APPDATA%\TaskbarLed\error.log`; the app retries every 5 seconds |
| I only want some of the icons | Right-click any icon → **Tray icons** and uncheck the ones you don't want. Your choice is saved |
| Don't want it to start with Windows | Right-click any icon and clear **Start with Windows**, or reinstall with `-NoAutostart` |

## What gets created on disk

| Path | Purpose |
| --- | --- |
| `%LOCALAPPDATA%\Programs\TaskbarLed\TaskbarLed.exe` | Installed app |
| `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Taskbar LED.lnk` | Start menu shortcut |
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\TaskbarLed` | Start with Windows entry (only when enabled) |
| `%APPDATA%\TaskbarLed\settings.ini` | Your settings |
| `%APPDATA%\TaskbarLed\error.log` | Error log (only created on errors) |
