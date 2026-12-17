using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TaskbarLed
{
    public static class ColorUtil
    {
        public static Color Blend(Color a, Color b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color Lighten(Color c, float amount)
        {
            return Blend(c, Color.FromArgb(c.A, 255, 255, 255), amount);
        }

        public static Color Darken(Color c, float amount)
        {
            return Blend(c, Color.FromArgb(c.A, 0, 0, 0), amount);
        }

        public static Color WithAlpha(Color c, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }
    }

    /// <summary>Draws a glossy through-hole LED with an optional glow.</summary>
    public static class LedRenderer
    {
        public static void DrawLed(Graphics g, float cx, float cy, float radius, Color onColor, Color offColor, float level, bool showGlow)
        {
            level = LedPalette.Clamp01(level);
            SmoothingMode oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (showGlow && level > 0.01f)
            {
                DrawGlow(g, cx, cy, radius * 1.95f, ColorUtil.WithAlpha(onColor, (int)(92f * level)));
                DrawGlow(g, cx, cy, radius * 1.28f, ColorUtil.WithAlpha(ColorUtil.Lighten(onColor, 0.15f), (int)(110f * level)));
            }

            // Dark bezel / holder so the lens stays readable on light and dark taskbars.
            float bezel = radius + Math.Max(1f, radius * 0.16f);
            using (GraphicsPath bezelPath = new GraphicsPath())
            {
                bezelPath.AddEllipse(cx - bezel, cy - bezel, bezel * 2f, bezel * 2f);
                using (LinearGradientBrush bezelBrush = new LinearGradientBrush(
                    new PointF(cx - bezel, cy - bezel), new PointF(cx + bezel, cy + bezel),
                    Color.FromArgb(255, 68, 77, 93), Color.FromArgb(255, 8, 10, 14)))
                {
                    g.FillPath(bezelBrush, bezelPath);
                }
                using (Pen bezelPen = new Pen(Color.FromArgb(190, 4, 6, 9), Math.Max(0.9f, radius * 0.055f)))
                {
                    g.DrawPath(bezelPen, bezelPath);
                }
            }

            // Lens gradient. At level 0 it is dark and glossy; at level 1 it is bright and saturated.
            Color outer;
            Color center;
            if (level <= 0.001f)
            {
                outer = ColorUtil.Darken(offColor, 0.45f);
                center = ColorUtil.Lighten(offColor, 0.24f);
            }
            else
            {
                outer = ColorUtil.Blend(ColorUtil.Darken(offColor, 0.38f), onColor, level);
                center = ColorUtil.Blend(ColorUtil.Lighten(offColor, 0.18f), ColorUtil.Lighten(onColor, 0.74f), level);
            }

            using (GraphicsPath lensPath = new GraphicsPath())
            {
                lensPath.AddEllipse(cx - radius, cy - radius, radius * 2f, radius * 2f);
                using (PathGradientBrush lensBrush = new PathGradientBrush(lensPath))
                {
                    lensBrush.CenterPoint = new PointF(cx - radius * 0.28f, cy - radius * 0.32f);
                    lensBrush.CenterColor = center;
                    Color[] surround = new Color[lensPath.PointCount];
                    for (int i = 0; i < surround.Length; i++)
                    {
                        surround[i] = outer;
                    }
                    lensBrush.SurroundColors = surround;
                    g.FillPath(lensBrush, lensPath);
                }
            }

            // Soft specular highlight in the upper-left of the lens.
            RectangleF highlight = new RectangleF(
                cx - radius * 0.52f, cy - radius * 0.62f, radius * 0.66f, radius * 0.34f);
            using (GraphicsPath hiPath = new GraphicsPath())
            {
                hiPath.AddEllipse(highlight);
                using (PathGradientBrush hiBrush = new PathGradientBrush(hiPath))
                {
                    hiBrush.CenterPoint = new PointF(
                        highlight.X + highlight.Width * 0.5f, highlight.Y + highlight.Height * 0.45f);
                    hiBrush.CenterColor = Color.FromArgb((int)(135f + 85f * level), 255, 255, 255);
                    Color[] surround = new Color[hiPath.PointCount];
                    Color edge = Color.FromArgb(0, 255, 255, 255);
                    for (int i = 0; i < surround.Length; i++)
                    {
                        surround[i] = edge;
                    }
                    hiBrush.SurroundColors = surround;
                    g.FillPath(hiBrush, hiPath);
                }
            }

            // Crisp rim around the lens.
            using (Pen edgePen = new Pen(Color.FromArgb(165, 4, 6, 9), Math.Max(0.9f, radius * 0.065f)))
            {
                g.DrawEllipse(edgePen, cx - radius, cy - radius, radius * 2f, radius * 2f);
            }

            g.SmoothingMode = oldSmoothing;
        }

        private static void DrawGlow(Graphics g, float cx, float cy, float radius, Color color)
        {
            if (color.A <= 0)
            {
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - radius, cy - radius, radius * 2f, radius * 2f);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterPoint = new PointF(cx, cy);
                    brush.CenterColor = color;
                    Color[] surround = new Color[path.PointCount];
                    Color edge = Color.FromArgb(0, color.R, color.G, color.B);
                    for (int i = 0; i < surround.Length; i++)
                    {
                        surround[i] = edge;
                    }
                    brush.SurroundColors = surround;
                    g.FillPath(brush, path);
                }
            }
        }
    }

    /// <summary>Renders and caches taskbar-sized icons for quantized LED states.</summary>
    public class TrayIconCache : IDisposable
    {
        private readonly Dictionary<int, Icon> icons = new Dictionary<int, Icon>();
        private int iconSize = -1;

        public Icon GetIcon(LedMode mode, int colorIndex, int levelIndex, bool off)
        {
            int size = SystemInformation.SmallIconSize.Width;
            if (size < 12)
            {
                size = 16;
            }

            if (size != iconSize)
            {
                Clear();
                iconSize = size;
            }

            if (levelIndex < 0) levelIndex = 0;
            if (levelIndex > 24) levelIndex = 24;
            if (colorIndex < 0) colorIndex = 0;
            if (colorIndex > 8) colorIndex = 8;

            int key = ((int)mode << 16) | (colorIndex << 8) | (levelIndex << 1) | (off ? 1 : 0);
            Icon icon;
            if (icons.TryGetValue(key, out icon))
            {
                return icon;
            }

            icon = Render(mode, colorIndex, levelIndex, off, size);
            icons[key] = icon;
            return icon;
        }

        private static Color OnColorFor(LedMode mode, int colorIndex)
        {
            if (mode == LedMode.Amber)
            {
                return LedPalette.Amber;
            }
            if (mode == LedMode.ReadWrite)
            {
                return LedPalette.ReadWriteColor(colorIndex / 8f);
            }
            return LedPalette.Green;
        }

        private static Color OffColorFor(LedMode mode)
        {
            if (mode == LedMode.Amber)
            {
                return LedPalette.OffAmber;
            }
            if (mode == LedMode.ReadWrite)
            {
                return LedPalette.OffReadWrite;
            }
            return LedPalette.OffClassic;
        }

        private static Icon Render(LedMode mode, int colorIndex, int levelIndex, bool off, int size)
        {
            float level = off ? 0f : (levelIndex / 24f);
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;

                    float cx = size / 2f;
                    float cy = size / 2f;
                    float radius = size * 0.335f;
                    LedRenderer.DrawLed(g, cx, cy, radius, OnColorFor(mode, colorIndex), OffColorFor(mode), level, true);
                }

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
