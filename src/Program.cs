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
    /// Icon-only tray application. There is no window: just the flashing LED in the
    /// notification area, a live tooltip and a right-click menu.
    /// </summary>
    internal class LedTrayContext : ApplicationContext
    {
        private readonly AppSettings settings;
        private readonly DiskMonitor monitor;
        private readonly TrayIconCache iconCache;
        private readonly NotifyIcon notifyIcon;
        private readonly System.Windows.Forms.Timer timer;
        private readonly Stopwatch clock;

        private ContextMenuStrip menu;
        private ToolStripMenuItem pauseItem;
        private ToolStripMenuItem modeMenu;
        private ToolStripMenuItem sensitivityMenu;
        private readonly ToolStripMenuItem[] modeItems;
        private readonly ToolStripMenuItem[] sensitivityItems;
        private ToolStripMenuItem startupItem;
        private ToolStripMenuItem aboutItem;
        private ToolStripMenuItem exitItem;

        private Icon lastIcon;
        private long lastTickMs = -1;
        private long lastTooltipMs = -100000;
        private long lastTickErrorLogMs = -100000;
        private string lastTooltip = "";
        private bool exiting;
        private bool cleanedUp;

        public LedTrayContext()
        {
            clock = Stopwatch.StartNew();
            settings = SettingsStore.Load();
            monitor = new DiskMonitor();
            iconCache = new TrayIconCache();

            modeItems = new ToolStripMenuItem[3];
            sensitivityItems = new ToolStripMenuItem[3];
            BuildMenu();
            SyncMenu();

            notifyIcon = new NotifyIcon();
            notifyIcon.Icon = iconCache.GetIcon(settings.Mode, 0, 0, true);
            notifyIcon.Text = "Disk LED";
            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.Visible = true;
            lastIcon = notifyIcon.Icon;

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

            pauseItem = new ToolStripMenuItem("Pause LED");
            pauseItem.Click += delegate { TogglePause(); };
            menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripSeparator());

            modeMenu = new ToolStripMenuItem("LED style");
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

            menu.Items.Add(modeMenu);
            menu.Items.Add(sensitivityMenu);
            menu.Items.Add(new ToolStripSeparator());

            startupItem = new ToolStripMenuItem("Start with Windows");
            startupItem.Click += delegate { ToggleStartWithWindows(); };

            aboutItem = new ToolStripMenuItem("About Taskbar LED");
            aboutItem.Click += delegate { ShowAbout(); };

            exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { ScheduleExit(); };

            menu.Items.Add(startupItem);
            menu.Items.Add(aboutItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            menu.Opening += delegate { SyncMenu(); };

            ToolStripMenuItem[] subs = new ToolStripMenuItem[] { modeMenu, sensitivityMenu };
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
            pauseItem.Text = settings.Paused ? "Resume LED" : "Pause LED";
            for (int i = 0; i < 3; i++)
            {
                modeItems[i].Checked = (int)settings.Mode == i;
                sensitivityItems[i].Checked = (int)settings.Sensitivity == i;
            }
            startupItem.Checked = StartupRegistration.IsEnabled();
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

                LedFrame frame = monitor.Update(settings.Mode, settings.Sensitivity, dt, settings.Paused);

                bool off = settings.Paused || frame.StateKind == 5;
                int levelIndex = off ? 0 : (int)Math.Round(Math.Max(0.0, Math.Min(1.0, (double)frame.Level)) * 24.0);
                int colorIndex = (settings.Mode == LedMode.ReadWrite && !off) ? frame.ColorIndex : 0;
                Icon next = iconCache.GetIcon(settings.Mode, colorIndex, levelIndex, off);
                if (!ReferenceEquals(next, lastIcon))
                {
                    lastIcon = next;
                    notifyIcon.Icon = next;
                }

                if (now - lastTooltipMs >= 400 || lastTooltipMs < 0)
                {
                    lastTooltipMs = now;
                    UpdateTooltip(frame);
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

        private void UpdateTooltip(LedFrame frame)
        {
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
                string r = DiskMonitor.FormatSpeed(monitor.Current.ReadBps);
                string w = DiskMonitor.FormatSpeed(monitor.Current.WriteBps);
                text = "Disk LED \u2014 " + frame.StateText + "\nR " + r + "   W " + w;
            }

            if (text.Length > 63)
            {
                text = text.Substring(0, 63);
            }
            if (text != lastTooltip)
            {
                lastTooltip = text;
                notifyIcon.Text = text;
            }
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
                "Taskbar LED 1.0\n\n" +
                "A classic drive-activity LED for the Windows 11 notification area.\n\n" +
                "\u2022 Flashes with real physical-disk reads and writes (10 updates/second)\n" +
                "\u2022 100% local: no network access, no telemetry, no ads, no windows\n" +
                "\u2022 Settings: %APPDATA%\\TaskbarLed\\settings.ini\n\n" +
                "Tip: drag the LED icon out of the ^ overflow menu onto the taskbar to keep it visible.\n\n" +
                "Data source: Windows PhysicalDisk performance counters (all physical disks).";
            MessageBox.Show(text, "About Taskbar LED", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ScheduleExit()
        {
            // Let the context menu close before tearing down the tray icon and menu objects.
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
            try { if (notifyIcon != null) { notifyIcon.Visible = false; notifyIcon.Dispose(); } } catch { }
            try { if (menu != null) { menu.Dispose(); } } catch { }
            try { if (iconCache != null) { iconCache.Dispose(); } } catch { }
            try { if (monitor != null) { monitor.Dispose(); } } catch { }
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
