using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TaskbarLed
{
    public enum MeterKind
    {
        Cpu = 0,
        Ram = 1,
        Upload = 2,
        Download = 3
    }

    public static class MeterPalette
    {
        public static readonly Color Cpu = Color.FromArgb(77, 166, 255);
        public static readonly Color Ram = Color.FromArgb(179, 136, 255);
        public static readonly Color Upload = Color.FromArgb(255, 159, 69);
        public static readonly Color Download = Color.FromArgb(46, 230, 166);

        public static readonly Color CpuOff = Color.FromArgb(19, 30, 45);
        public static readonly Color RamOff = Color.FromArgb(28, 24, 45);
        public static readonly Color UploadOff = Color.FromArgb(40, 30, 20);
        public static readonly Color DownloadOff = Color.FromArgb(18, 36, 34);

        public static Color AccentFor(MeterKind kind)
        {
            switch (kind)
            {
                case MeterKind.Cpu: return Cpu;
                case MeterKind.Ram: return Ram;
                case MeterKind.Upload: return Upload;
                default: return Download;
            }
        }

        public static Color OffColorFor(MeterKind kind)
        {
            switch (kind)
            {
                case MeterKind.Cpu: return CpuOff;
                case MeterKind.Ram: return RamOff;
                case MeterKind.Upload: return UploadOff;
                default: return DownloadOff;
            }
        }
    }

    public static class MeterRenderer
    {
        /// <summary>Draws a circular ring gauge for CPU / RAM usage (fraction 0..1).</summary>
        public static void DrawGauge(Graphics g, float cx, float cy, float radius, Color accent, Color offColor, float fraction)
        {
            fraction = LedPalette.Clamp01(fraction);
            SmoothingMode oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Soft halo once the meter is busy.
            if (fraction > 0.05f)
            {
                float glowR = radius * 1.18f;
                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(cx - glowR, cy - glowR, glowR * 2f, glowR * 2f);
                    using (PathGradientBrush glow = new PathGradientBrush(glowPath))
                    {
                        glow.CenterPoint = new PointF(cx, cy);
                        glow.CenterColor = Color.FromArgb((int)(68f * fraction), accent);
                        Color edge = Color.FromArgb(0, accent.R, accent.G, accent.B);
                        Color[] surround = new Color[glowPath.PointCount];
                        for (int i = 0; i < surround.Length; i++)
                        {
                            surround[i] = edge;
                        }
                        glow.SurroundColors = surround;
                        g.FillPath(glow, glowPath);
                    }
                }
            }

            // Dark circular badge, matching the LED holder's look.
            RectangleF badge = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);
            using (LinearGradientBrush badgeBrush = new LinearGradientBrush(
                new PointF(cx - radius, cy - radius), new PointF(cx + radius, cy + radius),
                Color.FromArgb(255, 62, 73, 92), Color.FromArgb(255, 8, 10, 15)))
            {
                g.FillEllipse(badgeBrush, badge);
            }
            using (Pen rim = new Pen(Color.FromArgb(215, 4, 6, 9), Math.Max(1f, radius * 0.085f)))
            {
                g.DrawEllipse(rim, badge);
            }

            // Track ring
            float thickness = radius * 0.37f;
            float ringRadius = radius * 0.70f;
            RectangleF ringRect = new RectangleF(cx - ringRadius, cy - ringRadius, ringRadius * 2f, ringRadius * 2f);
            using (Pen track = new Pen(Color.FromArgb(255, 33, 42, 55), thickness))
            {
                g.DrawEllipse(track, ringRect);
            }

            // Progress arc, clockwise from 12 o'clock.
            if (fraction > 0.0005f)
            {
                float sweep = fraction * 360f;
                using (Pen arc = new Pen(accent, thickness))
                {
                    arc.StartCap = LineCap.Round;
                    arc.EndCap = LineCap.Round;
                    if (sweep >= 359.0f)
                    {
                        g.DrawEllipse(arc, ringRect);
                    }
                    else
                    {
                        g.DrawArc(arc, ringRect, -90f, sweep);
                    }
                }
            }

            // Inner lens glows in proportion to load.
            float innerR = Math.Max(1.5f, ringRadius - thickness * 0.5f - radius * 0.085f);
            using (GraphicsPath innerPath = new GraphicsPath())
            {
                innerPath.AddEllipse(cx - innerR, cy - innerR, innerR * 2f, innerR * 2f);
                using (PathGradientBrush inner = new PathGradientBrush(innerPath))
                {
                    inner.CenterPoint = new PointF(cx - innerR * 0.25f, cy - innerR * 0.28f);
                    inner.CenterColor = ColorUtil.Blend(
                        ColorUtil.Lighten(offColor, 0.18f),
                        ColorUtil.Lighten(accent, 0.72f),
                        0.10f + 0.90f * fraction);
                    Color outer = ColorUtil.Blend(ColorUtil.Darken(offColor, 0.45f), accent, 0.22f + 0.40f * fraction);
                    Color[] surround = new Color[innerPath.PointCount];
                    for (int i = 0; i < surround.Length; i++)
                    {
                        surround[i] = outer;
                    }
                    inner.SurroundColors = surround;
                    g.FillPath(inner, innerPath);
                }
            }

            g.SmoothingMode = oldSmoothing;
        }

        /// <summary>Draws a glowing LED with an up or down arrow cut into the lens.</summary>
        public static void DrawArrowLed(Graphics g, float cx, float cy, float radius, Color accent, Color offColor, float level, bool up)
        {
            level = LedPalette.Clamp01(level);
            LedRenderer.DrawLed(g, cx, cy, radius, accent, offColor, level, true);

            Color arrowOff = ColorUtil.Blend(accent, Color.FromArgb(255, 44, 53, 65), 0.42f);
            Color arrowOn = Color.FromArgb(230, 8, 14, 19);
            Color arrowColor = ColorUtil.Blend(arrowOff, arrowOn, level);

            SmoothingMode oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = up ? 1f : -1f;
            float apexY = cy - 0.62f * radius * s;
            float baseY = cy - 0.02f * radius * s;
            float halfWidth = 0.56f * radius;
            float shaftInner = cy - 0.10f * radius * s;
            float shaftTail = cy + 0.62f * radius * s;
            float shaftHalf = 0.21f * radius;

            using (SolidBrush brush = new SolidBrush(arrowColor))
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddPolygon(new PointF[]
                {
                    new PointF(cx, apexY),
                    new PointF(cx + halfWidth, baseY),
                    new PointF(cx - halfWidth, baseY)
                });
                float y0 = Math.Min(shaftInner, shaftTail);
                float y1 = Math.Max(shaftInner, shaftTail);
                path.AddRectangle(new RectangleF(cx - shaftHalf, y0, shaftHalf * 2f, y1 - y0));
                g.FillPath(brush, path);
            }

            g.SmoothingMode = oldSmoothing;
        }
    }

    /// <summary>Renders and caches tray icons for CPU, RAM, upload and download.</summary>
    public class MeterIconCache : IDisposable
    {
        public const int GaugeSteps = 40;
        public const int ArrowSteps = 24;

        private readonly Dictionary<int, Icon> icons = new Dictionary<int, Icon>();
        private int iconSize = -1;

        public Icon GetGauge(MeterKind kind, int stepIndex)
        {
            int size = CurrentIconSize();
            if (size != iconSize)
            {
                Clear();
                iconSize = size;
            }

            if (stepIndex < 0) stepIndex = 0;
            if (stepIndex > GaugeSteps) stepIndex = GaugeSteps;
            int key = (1 << 24) | ((int)kind << 16) | stepIndex;
            Icon icon;
            if (icons.TryGetValue(key, out icon))
            {
                return icon;
            }

            icon = CreateGaugeIcon(kind, stepIndex, size);
            icons[key] = icon;
            return icon;
        }

        public Icon GetArrow(MeterKind kind, int levelIndex)
        {
            int size = CurrentIconSize();
            if (size != iconSize)
            {
                Clear();
                iconSize = size;
            }

            if (levelIndex < 0) levelIndex = 0;
            if (levelIndex > ArrowSteps) levelIndex = ArrowSteps;
            int key = (2 << 24) | ((int)kind << 16) | levelIndex;
            Icon icon;
            if (icons.TryGetValue(key, out icon))
            {
                return icon;
            }

            icon = CreateArrowIcon(kind, levelIndex, size);
            icons[key] = icon;
            return icon;
        }

        public static Icon CreateGaugeIcon(MeterKind kind, int stepIndex, int size)
        {
            if (stepIndex < 0) stepIndex = 0;
            if (stepIndex > GaugeSteps) stepIndex = GaugeSteps;
            float fraction = stepIndex / (float)GaugeSteps;

            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;

                    MeterRenderer.DrawGauge(
                        g, size / 2f, size / 2f, size * 0.415f,
                        MeterPalette.AccentFor(kind), MeterPalette.OffColorFor(kind), fraction);
                }
                return IconFromBitmap(bmp);
            }
        }

        public static Icon CreateArrowIcon(MeterKind kind, int levelIndex, int size)
        {
            if (levelIndex < 0) levelIndex = 0;
            if (levelIndex > ArrowSteps) levelIndex = ArrowSteps;
            float level = levelIndex / (float)ArrowSteps;
            bool up = kind == MeterKind.Upload;

            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;

                    MeterRenderer.DrawArrowLed(
                        g, size / 2f, size / 2f, size * 0.335f,
                        MeterPalette.AccentFor(kind), MeterPalette.OffColorFor(kind), level, up);
                }
                return IconFromBitmap(bmp);
            }
        }

        private static int CurrentIconSize()
        {
            int size = SystemInformation.SmallIconSize.Width;
            return size < 12 ? 16 : size;
        }

        private static Icon IconFromBitmap(Bitmap bmp)
        {
            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using (Icon temp = Icon.FromHandle(hIcon))
                {
                    return (Icon)temp.Clone();
                }
            }
            finally
            {
                NativeMethods.DestroyIcon(hIcon);
            }
        }

        private void Clear()
        {
            foreach (KeyValuePair<int, Icon> pair in icons)
            {
                try { pair.Value.Dispose(); } catch { }
            }
            icons.Clear();
        }

        public void Dispose()
        {
            Clear();
        }
    }
}
