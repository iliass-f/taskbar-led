using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarLed
{
    public enum LedMode
    {
        Classic = 0,
        ReadWrite = 1,
        Amber = 2
    }

    public enum Sensitivity
    {
        Calm = 0,
        Balanced = 1,
        Sensitive = 2
    }

    public class AppSettings
    {
        public LedMode Mode = LedMode.Classic;
        public Sensitivity Sensitivity = Sensitivity.Balanced;
        public bool Paused = false;
        public bool ShowDisk = true;
        public bool ShowCpu = true;
        public bool ShowRam = true;
        public bool ShowUpload = true;
        public bool ShowDownload = true;

        public int VisibleIconCount
        {
            get
            {
                int n = 0;
                if (ShowDisk) n++;
                if (ShowCpu) n++;
                if (ShowRam) n++;
                if (ShowUpload) n++;
                if (ShowDownload) n++;
                return n;
            }
        }
    }

    public static class AppLog
    {
        public static void Error(string context, Exception ex)
        {
            try
            {
                Directory.CreateDirectory(SettingsStore.FolderPath);
                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + context + ": " + ex + Environment.NewLine;
                File.AppendAllText(Path.Combine(SettingsStore.FolderPath, "error.log"), line, Encoding.UTF8);
            }
            catch
            {
                // Logging must never take the app down.
            }
        }
    }

    public static class SettingsStore
    {
        public static readonly string FolderPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TaskbarLed");

        public static readonly string FilePath = Path.Combine(FolderPath, "settings.ini");

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(FilePath))
                {
                    return s;
                }

                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                    {
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();

                    if (string.Equals(key, "Mode", StringComparison.OrdinalIgnoreCase))
                    {
                        LedMode mode;
                        if (Enum.TryParse<LedMode>(value, true, out mode) && Enum.IsDefined(typeof(LedMode), mode))
                        {
                            s.Mode = mode;
                        }
                    }
                    else if (string.Equals(key, "Sensitivity", StringComparison.OrdinalIgnoreCase))
                    {
                        Sensitivity sens;
                        if (Enum.TryParse<Sensitivity>(value, true, out sens) && Enum.IsDefined(typeof(Sensitivity), sens))
                        {
                            s.Sensitivity = sens;
                        }
                    }
                    else if (string.Equals(key, "Paused", StringComparison.OrdinalIgnoreCase))
                    {
                        bool paused;
                        if (bool.TryParse(value, out paused))
                        {
                            s.Paused = paused;
                        }
                    }
                    else if (string.Equals(key, "ShowDisk", StringComparison.OrdinalIgnoreCase))
                    {
                        bool flag;
                        if (bool.TryParse(value, out flag)) s.ShowDisk = flag;
                    }
                    else if (string.Equals(key, "ShowCpu", StringComparison.OrdinalIgnoreCase))
                    {
                        bool flag;
                        if (bool.TryParse(value, out flag)) s.ShowCpu = flag;
                    }
                    else if (string.Equals(key, "ShowRam", StringComparison.OrdinalIgnoreCase))
                    {
                        bool flag;
                        if (bool.TryParse(value, out flag)) s.ShowRam = flag;
                    }
                    else if (string.Equals(key, "ShowUpload", StringComparison.OrdinalIgnoreCase))
                    {
                        bool flag;
                        if (bool.TryParse(value, out flag)) s.ShowUpload = flag;
                    }
                    else if (string.Equals(key, "ShowDownload", StringComparison.OrdinalIgnoreCase))
                    {
                        bool flag;
                        if (bool.TryParse(value, out flag)) s.ShowDownload = flag;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Could not read settings", ex);
            }

            return s;
        }

        public static void Save(AppSettings s)
        {
            try
            {
                Directory.CreateDirectory(FolderPath);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Taskbar LED settings");
                sb.AppendLine("Mode=" + s.Mode.ToString());
                sb.AppendLine("Sensitivity=" + s.Sensitivity.ToString());
                sb.AppendLine("Paused=" + (s.Paused ? "True" : "False"));
                sb.AppendLine("ShowDisk=" + (s.ShowDisk ? "True" : "False"));
                sb.AppendLine("ShowCpu=" + (s.ShowCpu ? "True" : "False"));
                sb.AppendLine("ShowRam=" + (s.ShowRam ? "True" : "False"));
                sb.AppendLine("ShowUpload=" + (s.ShowUpload ? "True" : "False"));
                sb.AppendLine("ShowDownload=" + (s.ShowDownload ? "True" : "False"));
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                AppLog.Error("Could not write settings", ex);
            }
        }

        // Bytes per second at which the LED just starts to glow.
        public static double ThresholdFor(Sensitivity s)
        {
            if (s == Sensitivity.Calm)
            {
                return 1024.0 * 1024.0;          // 1 MB/s: ignore background chatter
            }
            if (s == Sensitivity.Sensitive)
            {
                return 16.0 * 1024.0;            // 16 KB/s: catch tiny I/O
            }
            return 128.0 * 1024.0;               // 128 KB/s: balanced
        }

        // Minimum disk "active time" (%) that can light the LED without much throughput.
        public static double BusyMinFor(Sensitivity s)
        {
            if (s == Sensitivity.Calm)
            {
                return 12.0;
            }
            if (s == Sensitivity.Sensitive)
            {
                return 1.0;
            }
            return 3.5;
        }

        // Network throughput (bytes/sec, separately for upload and download) at which the arrows start to glow.
        public static double NetworkThresholdFor(Sensitivity s)
        {
            if (s == Sensitivity.Calm)
            {
                return 512.0 * 1024.0;           // 512 KB/s: only noticeable transfers
            }
            if (s == Sensitivity.Sensitive)
            {
                return 4.0 * 1024.0;             // 4 KB/s: catch small packets
            }
            return 32.0 * 1024.0;                // 32 KB/s: balanced
        }
    }

    public static class StartupRegistration
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "TaskbarLed";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    object value = key.GetValue(ValueName);
                    string text = value as string;
                    return text != null && text.Trim().Length > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Could not open the current-user startup registry key.");
                }

                if (enabled)
                {
                    string command = "\"" + Application.ExecutablePath + "\" --autostart";
                    key.SetValue(ValueName, command, RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(ValueName, false);
                }
            }
        }
    }
}
