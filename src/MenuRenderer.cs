using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TaskbarLed
{
    internal class DarkColorTable : ProfessionalColorTable
    {
        private static readonly Color Bg = Color.FromArgb(24, 28, 36);
        private static readonly Color Hover = Color.FromArgb(40, 48, 62);
        private static readonly Color Border = Color.FromArgb(56, 65, 82);
        private static readonly Color Separator = Color.FromArgb(42, 49, 62);

        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Bg; } }
        public override Color ImageMarginGradientMiddle { get { return Bg; } }
        public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color MenuBorder { get { return Border; } }
        public override Color MenuItemBorder { get { return Hover; } }
        public override Color MenuItemSelected { get { return Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
        public override Color MenuItemPressedGradientBegin { get { return Hover; } }
        public override Color MenuItemPressedGradientMiddle { get { return Hover; } }
        public override Color MenuItemPressedGradientEnd { get { return Hover; } }
        public override Color SeparatorDark { get { return Separator; } }
        public override Color SeparatorLight { get { return Bg; } }
        public override Color CheckBackground { get { return Bg; } }
        public override Color CheckPressedBackground { get { return Hover; } }
        public override Color CheckSelectedBackground { get { return Hover; } }
        public override Color ToolStripBorder { get { return Border; } }
        public override Color ToolStripGradientBegin { get { return Bg; } }
        public override Color ToolStripGradientMiddle { get { return Bg; } }
        public override Color ToolStripGradientEnd { get { return Bg; } }
        public override Color OverflowButtonGradientBegin { get { return Bg; } }
        public override Color OverflowButtonGradientMiddle { get { return Bg; } }
        public override Color OverflowButtonGradientEnd { get { return Bg; } }
        public override Color ButtonCheckedGradientBegin { get { return Hover; } }
        public override Color ButtonCheckedGradientEnd { get { return Hover; } }
        public override Color ButtonCheckedGradientMiddle { get { return Hover; } }
        public override Color ButtonSelectedHighlight { get { return Hover; } }
        public override Color ButtonSelectedHighlightBorder { get { return Hover; } }
        public override Color ButtonSelectedGradientBegin { get { return Hover; } }
        public override Color ButtonSelectedGradientMiddle { get { return Hover; } }
        public override Color ButtonSelectedGradientEnd { get { return Hover; } }
        public override Color ButtonSelectedBorder { get { return Hover; } }
    }

    internal class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Color Bg = Color.FromArgb(24, 28, 36);
        private static readonly Color Hover = Color.FromArgb(40, 48, 62);
        private static readonly Color Border = Color.FromArgb(56, 65, 82);
        private static readonly Color Separator = Color.FromArgb(42, 49, 62);
        private static readonly Color TextColor = Color.FromArgb(236, 241, 248);
        private static readonly Color Muted = Color.FromArgb(120, 132, 152);
        private static readonly Color ArrowColor = Color.FromArgb(170, 181, 198);
        private static readonly Color CheckColor = Color.FromArgb(84, 231, 144);

        public DarkMenuRenderer()
            : base(new DarkColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Bg))
            {
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (Pen p = new Pen(Border, 1f))
            {
                e.Graphics.DrawRectangle(p, r);
            }
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Bg))
            {
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled)
            {
                return;
            }

            Rectangle r = new Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 2);
            if (r.Width <= 0 || r.Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = Rounded(r, 5f))
            using (SolidBrush b = new SolidBrush(Hover))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(b, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? TextColor : Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ImageRectangle;
            if (r.Width < 8 || r.Height < 8)
            {
                r = new Rectangle(r.Left, r.Top, 16, 16);
            }

            float ox = r.Left + (r.Width - 14f) / 2f;
            float oy = r.Top + (r.Height - 14f) / 2f;
            using (Pen pen = new Pen(CheckColor, 1.9f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(ox + 1.8f, oy + 7.2f),
                    new PointF(ox + 5.4f, oy + 10.8f),
                    new PointF(ox + 12.2f, oy + 3.4f)
                });
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            if (e.Vertical)
            {
                return;
            }

            int y = e.Item.Height / 2;
            using (Pen p = new Pen(Separator, 1f))
            {
                e.Graphics.DrawLine(p, 10, y, e.Item.Width - 10, y);
            }
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = e.ArrowRectangle;
            float cx = r.Left + r.Width / 2f - 0.5f;
            float cy = r.Top + r.Height / 2f;
            using (Pen pen = new Pen(e.Item.Enabled ? ArrowColor : Muted, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - 2.2f, cy - 3.6f),
                    new PointF(cx + 2.0f, cy),
                    new PointF(cx - 2.2f, cy + 3.6f)
                });
            }
        }

        private static GraphicsPath Rounded(Rectangle rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }
}
