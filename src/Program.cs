using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TaskbarLed
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\TaskbarLed.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    AppLog.Error("UI thread", e.Exception);
                };

                using (LedTrayContext context = new LedTrayContext())
                {
                    Application.Run(context);
                }
            }
        }
    }

    /// <summary>
    /// Icon-only tray application. There is no window: just the indicators in the
    /// notification area (disk LED, CPU gauge, RAM gauge, upload and download arrows),
    /// live tooltips and a shared right-click menu. Every icon can be hidden or shown.
    /// </summary>
    internal class LedTrayContext : ApplicationContext
    {
        private const int IconDisk = 0;
        private const int IconCpu = 1;
        private const int IconRam = 2;
        private const int IconUpload = 3;
        private const int IconDownload = 4;

        private readonly AppSettings settings;
        private readonly DiskMonitor diskMonitor;
        private readonly SystemMonitor systemMonitor;
        private readonly TrayIconCache diskIconCache;
        private readonly MeterIconCache meterIconCache;
        private readonly NotifyIcon[] meterNotify = new NotifyIcon[4];
        private readonly Icon[] lastMeterIcon = new Icon[4];
        private readonly string[] lastMeterTooltip = new string[4];
        private readonly System.Windows.Forms.Timer timer;
        private readonly Stopwatch clock;

        private NotifyIcon diskNotify;
        private Icon lastDiskIcon;

        private ContextMenuStrip menu;
        private ToolStripMenuItem pauseItem;
        private ToolStripMenuItem modeMenu;
        private ToolStripMenuItem sensitivityMenu;
        private ToolStripMenuItem iconsMenu;
        private readonly ToolStripMenuItem[] modeItems;
        private readonly ToolStripMenuItem[] sensitivityItems;
        private ToolStripMenuItem showDiskItem;
        private ToolStripMenuItem showCpuItem;
        private ToolStripMenuItem showRamItem;
        private ToolStripMenuItem showUploadItem;
        private ToolStripMenuItem showDownloadItem;
        private ToolStripMenuItem startupItem;
        private ToolStripMenuItem aboutItem;
        private ToolStripMenuItem exitItem;

        private long lastTickMs = -1;
        private long lastTooltipMs = -100000;
        private long lastTickErrorLogMs = -100000;
        private string lastDiskTooltip = "";
        private bool exiting;
        private bool cleanedUp;

        public LedTrayContext()
        {
            clock = Stopwatch.StartNew();
            settings = SettingsStore.Load();
            diskMonitor = new DiskMonitor();
            systemMonitor = new SystemMonitor();
            diskIconCache = new TrayIconCache();
            meterIconCache = new MeterIconCache();

            modeItems = new ToolStripMenuItem[3];
            sensitivityItems = new ToolStripMenuItem[3];
            BuildMenu();
            SyncMenu();

            // Register icons in a stable order: Disk LED, CPU, RAM, Upload, Download.
            if (settings.ShowDisk)
            {
                EnsureDiskIcon();
            }
            if (settings.ShowCpu) EnsureMeterIcon(MeterKind.Cpu);
            if (settings.ShowRam) EnsureMeterIcon(MeterKind.Ram);
            if (settings.ShowUpload) EnsureMeterIcon(MeterKind.Upload);
            if (settings.ShowDownload) EnsureMeterIcon(MeterKind.Download);

            // Ensure at least one icon is visible even if the settings file was edited by hand.
            if (settings.VisibleIconCount == 0)
            {
                settings.ShowDisk = true;
                EnsureDiskIcon();
                SettingsStore.Save(settings);
                SyncMenu();
            }

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 100;
            timer.Tick += OnTick;
            timer.Start();
        }

        private void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Renderer = new DarkMenuRenderer();
            menu.BackColor = Color.FromArgb(24, 28, 36);
            menu.ForeColor = Color.FromArgb(236, 241, 248);
            menu.Font = new Font("Segoe UI", 9f);
            menu.ShowImageMargin = true;
            menu.ShowCheckMargin = false;
            menu.Padding = new Padding(2, 5, 2, 5);

            pauseItem = new ToolStripMenuItem("Pause disk LED");
            pauseItem.Click += delegate { TogglePause(); };

            iconsMenu = new ToolStripMenuItem("Tray icons");
            showDiskItem = new ToolStripMenuItem("Disk LED");
            showDiskItem.Click += delegate { OnToggleIcon(IconDisk); };
            showCpuItem = new ToolStripMenuItem("CPU usage");
            showCpuItem.Click += delegate { OnToggleIcon(IconCpu); };
            showRamItem = new ToolStripMenuItem("RAM usage");
            showRamItem.Click += delegate { OnToggleIcon(IconRam); };
            showUploadItem = new ToolStripMenuItem("Upload speed");
            showUploadItem.Click += delegate { OnToggleIcon(IconUpload); };
            showDownloadItem = new ToolStripMenuItem("Download speed");
            showDownloadItem.Click += delegate { OnToggleIcon(IconDownload); };
            iconsMenu.DropDownItems.Add(showDiskItem);
            iconsMenu.DropDownItems.Add(showCpuItem);
            iconsMenu.DropDownItems.Add(showRamItem);
            iconsMenu.DropDownItems.Add(showUploadItem);
            iconsMenu.DropDownItems.Add(showDownloadItem);

            modeMenu = new ToolStripMenuItem("Disk LED style");
            string[] modeNames = new string[]
            {
                "Classic green",
                "Read green / Write red",
                "Amber"
            };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                ToolStripMenuItem item = new ToolStripMenuItem(modeNames[i]);
                item.Click += delegate { SetMode((LedMode)index); };
                modeItems[i] = item;
                modeMenu.DropDownItems.Add(item);
            }

            sensitivityMenu = new ToolStripMenuItem("Sensitivity");
            string[] sensitivityNames = new string[]
            {
                "Calm \u2014 ignore background noise",
                "Balanced (recommended)",
                "Sensitive \u2014 catch every I/O"
            };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                ToolStripMenuItem item = new ToolStripMenuItem(sensitivityNames[i]);
                item.Click += delegate { SetSensitivity((Sensitivity)index); };
                sensitivityItems[i] = item;
                sensitivityMenu.DropDownItems.Add(item);
            }

            startupItem = new ToolStripMenuItem("Start with Windows");
            startupItem.Click += delegate { ToggleStartWithWindows(); };

            aboutItem = new ToolStripMenuItem("About Taskbar LED");
            aboutItem.Click += delegate { ShowAbout(); };

            exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { ScheduleExit(); };

            menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(iconsMenu);
            menu.Items.Add(modeMenu);
            menu.Items.Add(sensitivityMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(startupItem);
            menu.Items.Add(aboutItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            menu.Opening += delegate { SyncMenu(); };

            ToolStripMenuItem[] subs = new ToolStripMenuItem[] { iconsMenu, modeMenu, sensitivityMenu };
            for (int i = 0; i < subs.Length; i++)
            {
                ToolStripDropDown drop = subs[i].DropDown;
                drop.Renderer = menu.Renderer;
                drop.BackColor = menu.BackColor;
                drop.ForeColor = menu.ForeColor;
                drop.Font = menu.Font;
                drop.Padding = new Padding(2, 5, 2, 5);
            }
        }

        private void SyncMenu()
        {
            pauseItem.Text = settings.Paused ? "Resume disk LED" : "Pause disk LED";
            pauseItem.Enabled = settings.ShowDisk;
            for (int i = 0; i < 3; i++)
            {
                modeItems[i].Checked = (int)settings.Mode == i;
                sensitivityItems[i].Checked = (int)settings.Sensitivity == i;
            }
            showDiskItem.Checked = settings.ShowDisk;
            showCpuItem.Checked = settings.ShowCpu;
            showRamItem.Checked = settings.ShowRam;
            showUploadItem.Checked = settings.ShowUpload;
            showDownloadItem.Checked = settings.ShowDownload;
            startupItem.Checked = StartupRegistration.IsEnabled();
        }

        private NotifyIcon CreateNotifyIcon(Icon icon, string tooltip)
        {
            NotifyIcon ni = new NotifyIcon();
            ni.Icon = icon;
            ni.Text = ClampTooltip(tooltip);
            ni.ContextMenuStrip = menu;
            ni.Visible = true;
            return ni;
        }

        private void EnsureDiskIcon()
        {
            if (diskNotify != null)
            {
                return;
            }
            Icon icon = diskIconCache.GetIcon(settings.Mode, 0, 0, true);
            diskNotify = CreateNotifyIcon(icon, "Disk LED");
            lastDiskIcon = icon;
            lastDiskTooltip = "Disk LED";
        }

        private void RemoveDiskIcon()
        {
            if (diskNotify == null)
            {
                return;
            }
            try { diskNotify.Visible = false; diskNotify.Dispose(); } catch { }
            diskNotify = null;
            lastDiskIcon = null;
            lastDiskTooltip = "";
        }

        private void EnsureMeterIcon(MeterKind kind)
        {
            int i = (int)kind;
            if (meterNotify[i] != null)
            {
                return;
            }

            Icon icon;
            string tip;
            if (kind == MeterKind.Cpu)
            {
                icon = meterIconCache.GetGauge(kind, 0);
                tip = "CPU usage";
            }
            else if (kind == MeterKind.Ram)
            {
                icon = meterIconCache.GetGauge(kind, 0);
                tip = "RAM usage";
            }
            else
            {
                icon = meterIconCache.GetArrow(kind, 0);
                tip = kind == MeterKind.Upload ? "Upload speed" : "Download speed";
            }

            meterNotify[i] = CreateNotifyIcon(icon, tip);
            lastMeterIcon[i] = icon;
            lastMeterTooltip[i] = tip;
        }

        private void RemoveMeterIcon(MeterKind kind)
        {
            int i = (int)kind;
            if (meterNotify[i] == null)
            {
                return;
            }
            try { meterNotify[i].Visible = false; meterNotify[i].Dispose(); } catch { }
            meterNotify[i] = null;
            lastMeterIcon[i] = null;
            lastMeterTooltip[i] = "";
        }

        private bool IsIconEnabled(int which)
        {
            switch (which)
            {
                case IconDisk: return settings.ShowDisk;
                case IconCpu: return settings.ShowCpu;
                case IconRam: return settings.ShowRam;
                case IconUpload: return settings.ShowUpload;
                default: return settings.ShowDownload;
            }
        }

        private void OnToggleIcon(int which)
        {
            bool currentlyEnabled = IsIconEnabled(which);
            if (currentlyEnabled && settings.VisibleIconCount <= 1)
            {
                SyncMenu();
                MessageBox.Show(
                    "Keep at least one tray icon visible.\r\n\r\nShow another indicator first, then hide this one.",
                    "Taskbar LED",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            bool enable = !currentlyEnabled;
            switch (which)
            {
                case IconDisk:
                    settings.ShowDisk = enable;
                    if (enable) EnsureDiskIcon(); else RemoveDiskIcon();
                    break;
                case IconCpu:
                    settings.ShowCpu = enable;
                    if (enable) EnsureMeterIcon(MeterKind.Cpu); else RemoveMeterIcon(MeterKind.Cpu);
                    break;
                case IconRam:
                    settings.ShowRam = enable;
                    if (enable) EnsureMeterIcon(MeterKind.Ram); else RemoveMeterIcon(MeterKind.Ram);
                    break;
                case IconUpload:
                    settings.ShowUpload = enable;
                    if (enable) EnsureMeterIcon(MeterKind.Upload); else RemoveMeterIcon(MeterKind.Upload);
                    break;
                case IconDownload:
                    settings.ShowDownload = enable;
                    if (enable) EnsureMeterIcon(MeterKind.Download); else RemoveMeterIcon(MeterKind.Download);
                    break;
            }

            SettingsStore.Save(settings);
            SyncMenu();
            lastTooltipMs = -100000;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (exiting)
            {
                return;
            }

            try
            {
                long now = clock.ElapsedMilliseconds;
                double dt = lastTickMs < 0 ? 0.1 : (now - lastTickMs) / 1000.0;
                lastTickMs = now;
                if (dt <= 0.0 || dt > 0.5)
                {
                    dt = 0.1;
                }

                bool refreshTooltips = (now - lastTooltipMs >= 400 || lastTooltipMs < 0);
                if (refreshTooltips)
                {
                    lastTooltipMs = now;
                }

                // ---- Disk LED ----
                LedFrame frame = diskMonitor.Update(settings.Mode, settings.Sensitivity, dt, settings.Paused);
                if (diskNotify != null)
                {
                    bool off = settings.Paused || frame.StateKind == 5;
                    int levelIndex = off ? 0 : (int)Math.Round(Math.Max(0.0, Math.Min(1.0, (double)frame.Level)) * 24.0);
                    int colorIndex = (settings.Mode == LedMode.ReadWrite && !off) ? frame.ColorIndex : 0;
                    Icon next = diskIconCache.GetIcon(settings.Mode, colorIndex, levelIndex, off);
                    if (!ReferenceEquals(next, lastDiskIcon))
                    {
                        lastDiskIcon = next;
                        diskNotify.Icon = next;
                    }
                    if (refreshTooltips)
                    {
                        UpdateDiskTooltip(frame);
                    }
                }

                // ---- CPU, RAM, upload, download ----
                SystemMeterSample m = systemMonitor.Update(dt, settings.Sensitivity);

                if (meterNotify[(int)MeterKind.Cpu] != null)
                {
                    int step = (int)Math.Round(ClampPercent(m.CpuPercent) / 100.0 * MeterIconCache.GaugeSteps);
                    ApplyMeterIcon(MeterKind.Cpu, meterIconCache.GetGauge(MeterKind.Cpu, step));
                    if (refreshTooltips)
                    {
                        SetMeterTooltip(MeterKind.Cpu,
                            "CPU usage\n" + DiskMonitor.FormatPercentNumber(m.CpuPercent) + "%  \u00b7  " +
                            Environment.ProcessorCount + " logical processors");
                    }
                }

                if (meterNotify[(int)MeterKind.Ram] != null)
                {
                    int step = (int)Math.Round(ClampPercent(m.RamPercent) / 100.0 * MeterIconCache.GaugeSteps);
                    ApplyMeterIcon(MeterKind.Ram, meterIconCache.GetGauge(MeterKind.Ram, step));
                    if (refreshTooltips)
                    {
                        SetMeterTooltip(MeterKind.Ram,
                            "RAM usage\n" + SystemMonitor.FormatGigabytes(m.RamUsedBytes) + " used of " +
                            SystemMonitor.FormatGigabytes(m.RamTotalBytes) + "  \u00b7  " +
                            DiskMonitor.FormatPercentNumber(m.RamPercent) + "%");
                    }
                }

                if (meterNotify[(int)MeterKind.Upload] != null)
                {
                    int levelIndex = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, (double)m.UploadLevel)) * MeterIconCache.ArrowSteps);
                    ApplyMeterIcon(MeterKind.Upload, meterIconCache.GetArrow(MeterKind.Upload, levelIndex));
                    if (refreshTooltips)
                    {
                        SetMeterTooltip(MeterKind.Upload, "Upload speed\n" + DiskMonitor.FormatSpeed(m.UploadBps));
                    }
                }

                if (meterNotify[(int)MeterKind.Download] != null)
                {
                    int levelIndex = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, (double)m.DownloadLevel)) * MeterIconCache.ArrowSteps);
                    ApplyMeterIcon(MeterKind.Download, meterIconCache.GetArrow(MeterKind.Download, levelIndex));
                    if (refreshTooltips)
                    {
                        SetMeterTooltip(MeterKind.Download, "Download speed\n" + DiskMonitor.FormatSpeed(m.DownloadBps));
                    }
                }
            }
            catch (Exception ex)
            {
                long now = clock.ElapsedMilliseconds;
                if (now - lastTickErrorLogMs > 10000)
                {
                    lastTickErrorLogMs = now;
                    AppLog.Error("Sampling tick", ex);
                }
            }
        }

        private static double ClampPercent(double value)
        {
            if (double.IsNaN(value) || value < 0.0) return 0.0;
            if (value > 100.0) return 100.0;
            return value;
        }

        private void ApplyMeterIcon(MeterKind kind, Icon icon)
        {
            int i = (int)kind;
            NotifyIcon ni = meterNotify[i];
            if (ni == null)
            {
                return;
            }
            if (!ReferenceEquals(icon, lastMeterIcon[i]))
            {
                lastMeterIcon[i] = icon;
                ni.Icon = icon;
            }
        }

        private void SetMeterTooltip(MeterKind kind, string text)
        {
            int i = (int)kind;
            NotifyIcon ni = meterNotify[i];
            if (ni == null)
            {
                return;
            }
            text = ClampTooltip(text);
            if (text != lastMeterTooltip[i])
            {
                lastMeterTooltip[i] = text;
                ni.Text = text;
            }
        }

        private void UpdateDiskTooltip(LedFrame frame)
        {
            if (diskNotify == null)
            {
                return;
            }

            string text;
            if (settings.Paused)
            {
                text = "Disk LED \u2014 paused\nRight-click to resume";
            }
            else if (frame.StateKind == 5)
            {
                text = "Disk LED \u2014 counters unavailable";
            }
            else
            {
                string r = DiskMonitor.FormatSpeed(diskMonitor.Current.ReadBps);
                string w = DiskMonitor.FormatSpeed(diskMonitor.Current.WriteBps);
                text = "Disk LED \u2014 " + frame.StateText + "\nR " + r + "   W " + w;
            }

            text = ClampTooltip(text);
            if (text != lastDiskTooltip)
            {
                lastDiskTooltip = text;
                diskNotify.Text = text;
            }
        }

        private static string ClampTooltip(string text)
        {
            if (text != null && text.Length > 63)
            {
                return text.Substring(0, 63);
            }
            return text;
        }

        private void TogglePause()
        {
            settings.Paused = !settings.Paused;
            SettingsStore.Save(settings);
            SyncMenu();
            lastTooltipMs = -100000;
        }

        private void SetMode(LedMode mode)
        {
            settings.Mode = mode;
            SettingsStore.Save(settings);
            SyncMenu();
            lastTooltipMs = -100000;
        }

        private void SetSensitivity(Sensitivity sensitivity)
        {
            settings.Sensitivity = sensitivity;
            SettingsStore.Save(settings);
            SyncMenu();
            lastTooltipMs = -100000;
        }

        private void ToggleStartWithWindows()
        {
            bool target = !StartupRegistration.IsEnabled();
            try
            {
                StartupRegistration.SetEnabled(target);
            }
            catch (Exception ex)
            {
                AppLog.Error("Startup registration", ex);
                MessageBox.Show(
                    "Could not update the startup setting:\n\n" + ex.Message,
                    "Taskbar LED",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            SyncMenu();
        }

        private void ShowAbout()
        {
            string text =
                "Taskbar LED 1.1\n\n" +
                "A classic drive-activity LED plus CPU, RAM, upload and download indicators for the Windows 11 notification area.\n\n" +
                "\u2022 Disk LED: flashes with physical-disk reads and writes\n" +
                "\u2022 CPU and RAM: circular ring gauges with live percentages\n" +
                "\u2022 Upload and Download: arrow LEDs that flash with network traffic\n" +
                "\u2022 Toggle any icon from right-click \u2192 Tray icons\n" +
                "\u2022 100% local: no network access, no telemetry, no ads, no windows\n" +
                "\u2022 Settings: %APPDATA%\\TaskbarLed\\settings.ini\n\n" +
                "Tip: drag any icon out of the ^ overflow menu onto the taskbar to keep it visible.\n\n" +
                "Data: PhysicalDisk, Network Interface and Processor performance data, GlobalMemoryStatusEx.";
            MessageBox.Show(text, "About Taskbar LED", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ScheduleExit()
        {
            // Let the context menu close before tearing down the tray icons and menu objects.
            System.Windows.Forms.Timer delay = new System.Windows.Forms.Timer();
            delay.Interval = 40;
            delay.Tick += delegate
            {
                delay.Stop();
                delay.Dispose();
                ExitApplication();
            };
            delay.Start();
        }

        private void ExitApplication()
        {
            Cleanup();
            ExitThread();
        }

        private void Cleanup()
        {
            if (cleanedUp)
            {
                return;
            }
            cleanedUp = true;
            exiting = true;

            try { if (timer != null) { timer.Stop(); timer.Dispose(); } } catch { }
            try { if (diskNotify != null) { diskNotify.Visible = false; diskNotify.Dispose(); } } catch { }
            try
            {
                for (int i = 0; i < meterNotify.Length; i++)
                {
                    if (meterNotify[i] != null)
                    {
                        meterNotify[i].Visible = false;
                        meterNotify[i].Dispose();
                    }
                }
            }
            catch { }
            try { if (menu != null) { menu.Dispose(); } } catch { }
            try { if (diskIconCache != null) { diskIconCache.Dispose(); } } catch { }
            try { if (meterIconCache != null) { meterIconCache.Dispose(); } } catch { }
            try { if (diskMonitor != null) { diskMonitor.Dispose(); } } catch { }
            try { if (systemMonitor != null) { systemMonitor.Dispose(); } } catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Cleanup();
            }
            base.Dispose(disposing);
        }
    }
}
