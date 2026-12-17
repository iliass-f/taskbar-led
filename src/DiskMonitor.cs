using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;

namespace TaskbarLed
{
    public class LedFrame
    {
        public float Level;
        public Color OnColor;
        public Color OffColor;
        public int ColorIndex;
        // 0 = idle, 1 = reading, 2 = writing, 3 = read + write / busy, 4 = paused, 5 = unavailable
        public int StateKind;
        public string StateText;
        public Color StateColor;
    }

    public static class LedPalette
    {
        public static readonly Color Green = Color.FromArgb(53, 242, 107);
        public static readonly Color Red = Color.FromArgb(255, 84, 84);
        public static readonly Color Amber = Color.FromArgb(255, 182, 72);

        public static readonly Color OffClassic = Color.FromArgb(22, 36, 27);
        public static readonly Color OffAmber = Color.FromArgb(38, 29, 16);
        public static readonly Color OffReadWrite = Color.FromArgb(26, 33, 32);

        public static readonly Color StateIdle = Color.FromArgb(160, 173, 193);
        public static readonly Color StateRead = Color.FromArgb(111, 236, 152);
        public static readonly Color StateWrite = Color.FromArgb(255, 129, 129);
        public static readonly Color StateBoth = Color.FromArgb(255, 197, 104);
        public static readonly Color StatePaused = Color.FromArgb(255, 190, 92);
        public static readonly Color StateError = Color.FromArgb(255, 110, 110);

        public static Color Hsv(float hueDegrees, float saturation, float value)
        {
            hueDegrees = hueDegrees % 360f;
            if (hueDegrees < 0f)
            {
                hueDegrees += 360f;
            }

            saturation = Clamp01(saturation);
            value = Clamp01(value);
            float c = value * saturation;
            float x = c * (1f - Math.Abs(((hueDegrees / 60f) % 2f) - 1f));
            float m = value - c;
            float r = 0f, g = 0f, b = 0f;

            if (hueDegrees < 60f) { r = c; g = x; }
            else if (hueDegrees < 120f) { r = x; g = c; }
            else if (hueDegrees < 180f) { g = c; b = x; }
            else if (hueDegrees < 240f) { g = x; b = c; }
            else if (hueDegrees < 300f) { r = x; b = c; }
            else { r = c; b = x; }

            return Color.FromArgb(
                255,
                (int)Math.Round((r + m) * 255f),
                (int)Math.Round((g + m) * 255f),
                (int)Math.Round((b + m) * 255f));
        }

        // readShare 0 = pure write (red), 1 = pure read (green), 0.5 = yellow (both at once).
        public static Color ReadWriteColor(float readShare)
        {
            readShare = Clamp01(readShare);
            return Hsv(125f * readShare, 0.82f, 1.0f);
        }

        public static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }

    public class DiskSample
    {
        public double ReadBps;
        public double WriteBps;
        public double ActivePercent;
        public bool Valid;
        public long TimestampMs;
    }

    /// <summary>
    /// Samples the Windows PhysicalDisk performance counters and turns them into an LED level.
    /// The LED attacks instantly and fades with a short afterglow, like a real drive light.
    /// </summary>
    public class DiskMonitor : IDisposable
    {
        private readonly Stopwatch clock = new Stopwatch();
        private readonly LedFrame frame = new LedFrame();
        private readonly DiskSample current = new DiskSample();

        private PerformanceCounter readCounter;
        private PerformanceCounter writeCounter;
        private PerformanceCounter idleCounter;
        private bool countersReady;
        private long lastInitAttemptMs = -1000000;
        private float level;
        private float lastReadShare = 0.5f;
        private int lastActiveKind;
        private string lastActiveText = "IDLE";
        private Color lastActiveColor = LedPalette.StateIdle;

        public DiskMonitor()
        {
            clock.Start();
            frame.OnColor = LedPalette.Green;
            frame.OffColor = LedPalette.OffClassic;
            frame.StateKind = 0;
            frame.StateText = "IDLE";
            frame.StateColor = LedPalette.StateIdle;
        }

        public DiskSample Current
        {
            get { return current; }
        }

        public LedFrame CurrentFrame
        {
            get { return frame; }
        }

        public bool CountersReady
        {
            get { return countersReady; }
        }

        public LedFrame Update(LedMode mode, Sensitivity sensitivity, double dtSeconds, bool paused)
        {
            long nowMs = clock.ElapsedMilliseconds;
            if (dtSeconds <= 0.0)
            {
                dtSeconds = 0.05;
            }

            EnsureCounters(nowMs);

            double read = 0.0;
            double write = 0.0;
            double active = 0.0;
            bool valid = countersReady;

            if (valid)
            {
                try
                {
                    read = Sanitize(readCounter.NextValue());
                    write = Sanitize(writeCounter.NextValue());
                    active = 100.0 - Sanitize(idleCounter.NextValue());
                    if (active < 0.0) active = 0.0;
                    if (active > 100.0) active = 100.0;
                }
                catch (Exception ex)
                {
                    AppLog.Error("Performance counter read failed", ex);
                    DisposeCounters();
                    lastInitAttemptMs = nowMs;
                    valid = false;
                    read = 0.0;
                    write = 0.0;
                    active = 0.0;
                }
            }

            double target = 0.0;
            if (valid && !paused)
            {
                double threshold = SettingsStore.ThresholdFor(sensitivity);
                double busyMin = SettingsStore.BusyMinFor(sensitivity);

                // Throughput contribution: logarithmic so small bursts and large copies are both visible.
                double bytes = Math.Max(read, write);
                double byteLevel = 0.0;
                if (bytes >= threshold)
                {
                    double t = Math.Log(bytes / threshold) / Math.Log(200.0);
                    byteLevel = 0.30 + 0.70 * LedPalette.Clamp01((float)t);
                }

                // Active-time contribution: catches lots of small operations with little throughput.
                double busyLevel = 0.0;
                if (active >= busyMin)
                {
                    double span = 70.0 - busyMin;
                    if (span < 1.0) span = 1.0;
                    busyLevel = 0.25 + 0.75 * LedPalette.Clamp01((float)((active - busyMin) / span));
                }

                target = Math.Max(byteLevel, busyLevel);
            }

            // Instant attack, 55 ms exponential release.
            double decay = Math.Exp(-dtSeconds / 0.055);
            float newLevel = (float)Math.Max(target, level * decay);
            if (newLevel < 0.015f)
            {
                newLevel = 0f;
            }
            if (newLevel > 1f)
            {
                newLevel = 1f;
            }
            level = newLevel;

            if (valid && !paused)
            {
                current.ReadBps = read;
                current.WriteBps = write;
                current.ActivePercent = active;
                current.Valid = true;
                current.TimestampMs = nowMs;

                if (target > 0.0)
                {
                    double total = read + write;
                    if (total < 1.0)
                    {
                        lastActiveKind = 3;
                        lastActiveText = "BUSY";
                        lastActiveColor = LedPalette.StateBoth;
                    }
                    else if (read >= write * 1.8)
                    {
                        lastActiveKind = 1;
                        lastActiveText = "READING";
                        lastActiveColor = LedPalette.StateRead;
                    }
                    else if (write >= read * 1.8)
                    {
                        lastActiveKind = 2;
                        lastActiveText = "WRITING";
                        lastActiveColor = LedPalette.StateWrite;
                    }
                    else
                    {
                        lastActiveKind = 3;
                        lastActiveText = "READ + WRITE";
                        lastActiveColor = LedPalette.StateBoth;
                    }
                }
            }
            else if (!valid)
            {
                current.ReadBps = 0.0;
                current.WriteBps = 0.0;
                current.ActivePercent = 0.0;
                current.Valid = false;
                current.TimestampMs = nowMs;
            }
            // When paused, the counters keep being read and discarded so resuming has no stale spike.

            Color onColor;
            Color offColor;
            int colorIndex = 0;
            if (mode == LedMode.Amber)
            {
                onColor = LedPalette.Amber;
                offColor = LedPalette.OffAmber;
            }
            else if (mode == LedMode.ReadWrite)
            {
                onColor = LedPalette.Green;
                offColor = LedPalette.OffReadWrite;
                double totalBytes = read + write;
                float share;
                if (totalBytes > 0.0)
                {
                    share = (float)(read / totalBytes);
                    lastReadShare = share;
                }
                else if (target > 0.0)
                {
                    // Busy from many small operations, but no throughput to tell direction.
                    share = 0.5f;
                }
                else
                {
                    // Afterglow: keep the colour of the last I/O instead of snapping to yellow.
                    share = lastReadShare;
                }
                share = LedPalette.Clamp01(share);
                onColor = LedPalette.ReadWriteColor(share);
                colorIndex = (int)Math.Round(share * 8f);
            }
            else
            {
                onColor = LedPalette.Green;
                offColor = LedPalette.OffClassic;
            }

            int stateKind;
            string stateText;
            Color stateColor;
            if (paused)
            {
                stateKind = 4;
                stateText = "PAUSED";
                stateColor = LedPalette.StatePaused;
            }
            else if (!valid)
            {
                stateKind = 5;
                stateText = "UNAVAILABLE";
                stateColor = LedPalette.StateError;
            }
            else if (level > 0.03f)
            {
                stateKind = lastActiveKind;
                stateText = lastActiveText;
                stateColor = lastActiveColor;
            }
            else
            {
                stateKind = 0;
                stateText = "IDLE";
                stateColor = LedPalette.StateIdle;
            }

            frame.Level = level;
            frame.OnColor = onColor;
            frame.OffColor = offColor;
            frame.ColorIndex = colorIndex;
            frame.StateKind = stateKind;
            frame.StateText = stateText;
            frame.StateColor = stateColor;
            return frame;
        }

        private static double Sanitize(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
            {
                return 0.0;
            }
            return value;
        }

        private void EnsureCounters(long nowMs)
        {
            if (countersReady)
            {
                return;
            }
            if (nowMs - lastInitAttemptMs < 5000)
            {
                return;
            }

            lastInitAttemptMs = nowMs;
            try
            {
                readCounter = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total", true);
                writeCounter = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total", true);
                idleCounter = new PerformanceCounter("PhysicalDisk", "% Idle Time", "_Total", true);
                // First read of a rate counter is always 0; prime them now.
                readCounter.NextValue();
                writeCounter.NextValue();
                idleCounter.NextValue();
                countersReady = true;
            }
            catch (Exception ex)
            {
                AppLog.Error("Performance counters unavailable", ex);
                DisposeCounters();
                countersReady = false;
            }
        }

        private void DisposeCounters()
        {
            countersReady = false;
            if (readCounter != null) { try { readCounter.Dispose(); } catch { } readCounter = null; }
            if (writeCounter != null) { try { writeCounter.Dispose(); } catch { } writeCounter = null; }
            if (idleCounter != null) { try { idleCounter.Dispose(); } catch { } idleCounter = null; }
        }

        public void Dispose()
        {
            DisposeCounters();
            clock.Stop();
        }

        public static string FormatSpeed(double bytesPerSecond)
        {
            string number;
            string unit;
            SpeedParts(bytesPerSecond, out number, out unit);
            return number + " " + unit;
        }

        public static void SpeedParts(double bytesPerSecond, out string number, out string unit)
        {
            double v = bytesPerSecond;
            if (double.IsNaN(v) || double.IsInfinity(v) || v < 0.0)
            {
                v = 0.0;
            }

            if (v < 1024.0)
            {
                number = ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
                unit = "B/s";
                return;
            }

            double kb = v / 1024.0;
            if (kb < 1024.0)
            {
                number = FormatMagnitude(kb);
                unit = "KB/s";
                return;
            }

            double mb = kb / 1024.0;
            if (mb < 1024.0)
            {
                number = FormatMagnitude(mb);
                unit = "MB/s";
                return;
            }

            double gb = mb / 1024.0;
            number = FormatMagnitude(gb);
            unit = "GB/s";
        }

        private static string FormatMagnitude(double v)
        {
            if (v < 100.0)
            {
                return v.ToString("0.0", CultureInfo.InvariantCulture);
            }
            return Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
        }

        public static string FormatPercentNumber(double percent)
        {
            if (double.IsNaN(percent) || double.IsInfinity(percent) || percent < 0.0)
            {
                percent = 0.0;
            }
            if (percent > 100.0)
            {
                percent = 100.0;
            }
            if (percent < 9.95)
            {
                return percent.ToString("0.0", CultureInfo.InvariantCulture);
            }
            return Math.Round(percent).ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
