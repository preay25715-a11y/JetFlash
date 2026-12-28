using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JetFlash.Jet
{
    // สีหลักตามหน้าเดโม JET FLASH
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(6, 11, 24);
        public static readonly Color Panel = Color.FromArgb(13, 22, 40);
        public static readonly Color Line = Color.FromArgb(45, 140, 255);
        public static readonly Color Blue = Color.FromArgb(30, 111, 224);
        public static readonly Color Mag = Color.FromArgb(24, 80, 176);
        public static readonly Color Cyan = Color.FromArgb(54, 209, 255);
        public static readonly Color Ink = Color.FromArgb(232, 242, 255);
        public static readonly Color Dim = Color.FromArgb(143, 180, 214);
        public static readonly Color Ok = Color.FromArgb(53, 208, 127);
        public static readonly Color Warn = Color.FromArgb(255, 90, 90);
        public static readonly Color Console = Color.FromArgb(12, 5, 16);

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // ป้ายมุมโค้ง (หัวโปรแกรม: โวลต์ / License / สถานะ)
    public class PillLabel : Control
    {
        public Color Border = Theme.Line;
        public Color Fill = Color.FromArgb(70, 0, 0, 0);
        public bool Solid = false;
        public PillLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Theme.Cyan;
        }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(r, Height / 2f))
            {
                using (var b = new SolidBrush(Solid ? Border : Fill)) g.FillPath(b, path);
                if (!Solid) using (var pen = new Pen(Border)) g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    // ปุ่มยี่ห้อแนวตั้ง (มีจุดเขียวด้านขวา)
    public class BrandPill : Control
    {
        public bool Active;
        private bool hover;
        public BrandPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Theme.Ink;
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Round(r, r.Height / 2f))
            {
                if (Active)
                {
                    using (var glow = new Pen(Color.FromArgb(90, Theme.Cyan), 4f)) g.DrawPath(glow, path);
                    using (var b = new LinearGradientBrush(r, Theme.Mag, Theme.Blue, 0f)) g.FillPath(b, path);
                }
                else
                {
                    using (var b = new SolidBrush(hover ? Color.FromArgb(40, 45, 140, 255) : Color.FromArgb(70, 0, 0, 0))) g.FillPath(b, path);
                }
                using (var pen = new Pen(Theme.Line)) g.DrawPath(pen, path);
            }
            var tr = new Rectangle(4, 0, Width - 18, Height);
            TextRenderer.DrawText(g, Text, Font, tr, Enabled ? ForeColor : Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            float d = 7f, cx = Width - 12f, cy = Height / 2f;
            using (var gl = new SolidBrush(Color.FromArgb(80, Theme.Ok))) g.FillEllipse(gl, cx - d, cy - d, d * 2, d * 2);
            using (var dot = new SolidBrush(Theme.Ok)) g.FillEllipse(dot, cx - d / 2, cy - d / 2, d, d);
        }
    }

    // การ์ดโมดูล (ชื่อ + ชิป) — เลือกแล้วขอบเขียว
    public class ModuleCard : Control
    {
        public string Title = "";
        public List<string> Chips = new List<string>();
        public bool Selected;
        private bool hover;
        public Font ChipFont;
        public ModuleCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        // คำนวณความสูงที่ต้องใช้ตามความกว้าง (ชิปตัดบรรทัดเอง)
        public int MeasureHeight(int width)
        {
            var titleSz = TextRenderer.MeasureText(Title, Font, new Size(width - 20, 0), TextFormatFlags.WordBreak);
            int y = 8 + titleSz.Height + 6;
            int x = 10, rowH = 0;
            foreach (var c in Chips)
            {
                var cs = ChipSize(c);
                if (x + cs.Width > width - 10 && x > 10) { x = 10; y += rowH + 4; rowH = 0; }
                x += cs.Width + 4;
                rowH = Math.Max(rowH, cs.Height);
            }
            return y + rowH + 10;
        }
        private Size ChipSize(string c)
        {
            var s = TextRenderer.MeasureText(c, ChipFont ?? Font, Size.Empty, TextFormatFlags.NoPadding);
            return new Size(s.Width + 14, s.Height + 6);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Round(r, 10))
            {
                using (var b = new LinearGradientBrush(r, Color.FromArgb(58, 18, 40), Color.FromArgb(38, 12, 28), 90f)) g.FillPath(b, path);
                if (Selected)
                {
                    using (var glow = new Pen(Color.FromArgb(85, Theme.Ok), 4f)) g.DrawPath(glow, path);
                    using (var pen = new Pen(Theme.Ok, 1.5f)) g.DrawPath(pen, path);
                }
                else
                {
                    using (var pen = new Pen(hover ? Color.FromArgb(200, 255, 45, 85) : Color.FromArgb(102, 255, 45, 85))) g.DrawPath(pen, path);
                }
            }
            var titleRect = new Rectangle(10, 8, Width - 20, Height);
            var tsz = TextRenderer.MeasureText(Title, Font, new Size(Width - 20, 0), TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g, Title, Font, titleRect, Theme.Cyan, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            int x = 10, y = 8 + tsz.Height + 6, rowH = 0;
            foreach (var c in Chips)
            {
                var cs = ChipSize(c);
                if (x + cs.Width > Width - 10 && x > 10) { x = 10; y += rowH + 4; rowH = 0; }
                var cr = new RectangleF(x, y, cs.Width, cs.Height);
                using (var cp = Theme.Round(cr, cs.Height / 2f))
                {
                    using (var b = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillPath(b, cp);
                    using (var pen = new Pen(Theme.Cyan)) g.DrawPath(pen, cp);
                }
                TextRenderer.DrawText(g, c, ChipFont ?? Font, Rectangle.Round(cr), Theme.Cyan, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x += cs.Width + 4;
                rowH = Math.Max(rowH, cs.Height);
            }
        }
    }

    // กรอบมุมโค้ง (รายการโมดูล / หน้าต่าง log)
    public class RoundPanel : Panel
    {
        public Color Border = Theme.Line;
        public Color Fill = Color.FromArgb(10, 14, 26);
        public int Radius = 12;
        public RoundPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Parent != null ? Parent.BackColor : Theme.Bg)) g.FillRectangle(bg, ClientRectangle);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(r, Radius))
            {
                using (var b = new SolidBrush(Fill)) g.FillPath(b, path);
                using (var pen = new Pen(Border)) g.DrawPath(pen, path);
            }
        }
    }
}
