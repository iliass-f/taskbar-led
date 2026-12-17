using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace TaskbarLed
{
    public class SystemMeterSample
    {
        public double CpuPercent;
        public double RamPercent;
        public ulong RamTotalBytes;
        public ulong RamUsedBytes;
        public double UploadBps;
        public double DownloadBps;
        public float UploadLevel;
        public float DownloadLevel;
    }

    /// <summary>
    /// Samples CPU load (GetSystemTimes), physical memory (GlobalMemoryStatusEx) and
    /// aggregate network throughput (Network Interface performance counters).
    /// </summary>
    public class SystemMonitor : IDisposable
    {
        private const double NetworkAfterglowSeconds = 0.14;
        private const double NetworkFullScaleFactor = 300.0;
        private const long NetworkRefreshMs = 20000;
        private const double CpuSmoothingSeconds = 0.65;

        private class NetCounters
        {
            public PerformanceCounter Sent;
            public PerformanceCounter Received;
        }

        // Virtual / tunnel / loopback adapters are skipped so traffic is counted once, at the physical NIC.
        private static readonly Regex NetExcludePattern = new Regex(
            "loopback|isatap|teredo|pseudo|tunnel|vethernet|hyper-v|virtual|vmware|virtualbox|vbox|npcap|wintun|wireguard|tap[- ]|vpn|bluetooth|kernel debugger|wan miniport|ras async",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly List<NetCounters> netCounters = new List<NetCounters>();
        private readonly Stopwatch clock = new Stopwatch();
        private readonly SystemMeterSample sample = new SystemMeterSample();

        private bool hasCpuRaw;
        private bool hasCpuValue;
        private ulong prevIdle;
        private ulong prevKernel;
        private ulong prevUser;
        private long lastNetRefreshMs = -100000000;

        private double uploadLevel;
        private double downloadLevel;

        public SystemMonitor()
        {
            clock.Start();
            RefreshNetworkCounters(clock.ElapsedMilliseconds);
            SampleCpu(0.1);
            SampleMemory();
            sample.UploadLevel = 0f;
            sample.DownloadLevel = 0f;
        }

        public SystemMeterSample Current
        {
            get { return sample; }
        }

        public int ActiveNetworkCounterCount
        {
            get { return netCounters.Count; }
        }

        public IList<string> ActiveNetworkNames
        {
            get
            {
                List<string> names = new List<string>();
                for (int i = 0; i < netCounters.Count; i++)
                {
                    if (netCounters[i].Sent != null)
                    {
                        names.Add(netCounters[i].Sent.InstanceName);
                    }
                }
                return names;
            }
        }

        public SystemMeterSample Update(double dtSeconds, Sensitivity sensitivity)
        {
            if (dtSeconds <= 0.0)
            {
                dtSeconds = 0.1;
            }

            long nowMs = clock.ElapsedMilliseconds;
            SampleCpu(dtSeconds);
            SampleMemory();

            if (nowMs - lastNetRefreshMs >= NetworkRefreshMs)
            {
                RefreshNetworkCounters(nowMs);
            }

            double sent = 0.0;
            double received = 0.0;
            bool netFailed = false;
            for (int i = 0; i < netCounters.Count; i++)
            {
                try
                {
                    sent += Sanitize(netCounters[i].Sent.NextValue());
                    received += Sanitize(netCounters[i].Received.NextValue());
                }
                catch (Exception ex)
                {
                    AppLog.Error("Network counter read failed", ex);
                    netFailed = true;
                    break;
                }
            }

            if (netFailed)
            {
                DisposeNetworkCounters();
                lastNetRefreshMs = nowMs - NetworkRefreshMs + 2000; // retry in about two seconds
                sent = 0.0;
                received = 0.0;
            }

            double threshold = SettingsStore.NetworkThresholdFor(sensitivity);
            float uploadTarget = Ramp(sent, threshold, NetworkFullScaleFactor);
            float downloadTarget = Ramp(received, threshold, NetworkFullScaleFactor);

            double decay = Math.Exp(-dtSeconds / NetworkAfterglowSeconds);
            uploadLevel = Math.Max(uploadTarget, uploadLevel * decay);
            downloadLevel = Math.Max(downloadTarget, downloadLevel * decay);
            if (uploadLevel < 0.015) uploadLevel = 0.0;
            if (downloadLevel < 0.015) downloadLevel = 0.0;
            if (uploadLevel > 1.0) uploadLevel = 1.0;
            if (downloadLevel > 1.0) downloadLevel = 1.0;

            sample.UploadBps = sent;
            sample.DownloadBps = received;
            sample.UploadLevel = (float)uploadLevel;
            sample.DownloadLevel = (float)downloadLevel;
            return sample;
        }

        private static float Ramp(double bytesPerSecond, double threshold, double fullScaleFactor)
        {
            if (threshold <= 0.0 || bytesPerSecond < threshold)
            {
                return 0f;
            }

            double t = Math.Log(bytesPerSecond / threshold) / Math.Log(fullScaleFactor);
            return (float)(0.30 + 0.70 * LedPalette.Clamp01((float)t));
        }

        private void SampleCpu(double dtSeconds)
        {
            NativeMethods.FILETIME idleFt;
            NativeMethods.FILETIME kernelFt;
            NativeMethods.FILETIME userFt;
            if (!NativeMethods.GetSystemTimes(out idleFt, out kernelFt, out userFt))
            {
                return;
            }

            ulong idle = ToUInt64(idleFt);
            ulong kernel = ToUInt64(kernelFt);
            ulong user = ToUInt64(userFt);

            if (!hasCpuRaw)
            {
                prevIdle = idle;
                prevKernel = kernel;
                prevUser = user;
                hasCpuRaw = true;
                return;
            }

            ulong idleDelta = idle - prevIdle;
            ulong kernelDelta = kernel - prevKernel;
            ulong userDelta = user - prevUser;
            prevIdle = idle;
            prevKernel = kernel;
            prevUser = user;

            ulong total = kernelDelta + userDelta; // kernel time includes idle time
            if (total == 0 || idleDelta > total)
            {
                return;
            }

            double raw = (1.0 - (double)idleDelta / (double)total) * 100.0;
            if (raw < 0.0) raw = 0.0;
            if (raw > 100.0) raw = 100.0;

            if (!hasCpuValue)
            {
                // First real reading: jump straight to it instead of ramping up from zero.
                sample.CpuPercent = raw;
                hasCpuValue = true;
            }
            else
            {
                double alpha = 1.0 - Math.Exp(-dtSeconds / CpuSmoothingSeconds);
                sample.CpuPercent += (raw - sample.CpuPercent) * alpha;
            }
        }

        private void SampleMemory()
        {
            try
            {
                NativeMethods.MEMORYSTATUSEX mem = new NativeMethods.MEMORYSTATUSEX();
                mem.Length = (uint)Marshal.SizeOf(typeof(NativeMethods.MEMORYSTATUSEX));
                if (!NativeMethods.GlobalMemoryStatusEx(ref mem) || mem.TotalPhys == 0UL)
                {
                    return;
                }

                ulong used = mem.TotalPhys > mem.AvailPhys ? mem.TotalPhys - mem.AvailPhys : 0UL;
                sample.RamTotalBytes = mem.TotalPhys;
                sample.RamUsedBytes = used;
                sample.RamPercent = 100.0 * (double)used / (double)mem.TotalPhys;
            }
            catch (Exception ex)
            {
                AppLog.Error("Memory status failed", ex);
            }
        }

        private void RefreshNetworkCounters(long nowMs)
        {
            lastNetRefreshMs = nowMs;
            DisposeNetworkCounters();

            try
            {
                PerformanceCounterCategory category = new PerformanceCounterCategory("Network Interface");
                string[] names = category.GetInstanceNames();
                for (int i = 0; i < names.Length; i++)
                {
                    string name = names[i];
                    if (string.IsNullOrEmpty(name) || NetExcludePattern.IsMatch(name))
                    {
                        continue;
                    }

                    PerformanceCounter sent = null;
                    PerformanceCounter received = null;
                    try
                    {
                        sent = new PerformanceCounter("Network Interface", "Bytes Sent/sec", name, true);
                        received = new PerformanceCounter("Network Interface", "Bytes Received/sec", name, true);
                        sent.NextValue();
                        received.NextValue();

                        NetCounters counters = new NetCounters();
                        counters.Sent = sent;
                        counters.Received = received;
                        netCounters.Add(counters);
                    }
                    catch (Exception ex)
                    {
                        AppLog.Error("Network counter init failed (" + name + ")", ex);
                        if (sent != null) { try { sent.Dispose(); } catch { } }
                        if (received != null) { try { received.Dispose(); } catch { } }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("Network counters unavailable", ex);
            }
        }

        private void DisposeNetworkCounters()
        {
            for (int i = 0; i < netCounters.Count; i++)
            {
                try { if (netCounters[i].Sent != null) netCounters[i].Sent.Dispose(); } catch { }
                try { if (netCounters[i].Received != null) netCounters[i].Received.Dispose(); } catch { }
            }
            netCounters.Clear();
        }

        private static ulong ToUInt64(NativeMethods.FILETIME ft)
        {
            return ((ulong)ft.HighDateTime << 32) | ft.LowDateTime;
        }

        private static double Sanitize(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
            {
                return 0.0;
            }
            return value;
        }

        public void Dispose()
        {
            DisposeNetworkCounters();
            clock.Stop();
        }

        public static string FormatGigabytes(ulong bytes)
        {
            double gb = (double)bytes / (1024.0 * 1024.0 * 1024.0);
            return gb.ToString("0.0", CultureInfo.InvariantCulture) + " GB";
        }
    }
}
