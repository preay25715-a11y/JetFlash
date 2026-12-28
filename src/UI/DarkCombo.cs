using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Threading;
using System.Threading.Tasks;
using Timer = System.Windows.Forms.Timer;

namespace JetFlash.Jet
{

    // ===================== ComboBox ธีมมืด (วาดทั้งกล่องเอง — Windows วาดช่องปิดเป็นสีขาวเสมอ) =====================
    public class DarkCombo : ComboBox
    {
        private bool hover = false;
        public DarkCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            BackColor = Color.FromArgb(18, 28, 48);
            ForeColor = Color.White;
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0xF || m.Msg == 0x14)
                PaintBox();   // WM_PAINT / WM_ERASEBKGND
        }
        private void PaintBox()
        {
            if (!IsHandleCreated || Width <= 0 || Height <= 0)
                return;
            using (var g = Graphics.FromHwnd(Handle))
            {
                var r = ClientRectangle;
                using (var bg = new SolidBrush(BackColor))
                {
                    g.FillRectangle(bg, r);
                }
                string t = SelectedIndex >= 0 ? GetItemText(SelectedItem) : "";
                var tr = new Rectangle(8, 0, Math.Max(0, r.Width - 38), r.Height);
                TextRenderer.DrawText(g, t, Font, tr, Enabled ? ForeColor : Color.Gray, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                var ar = new Rectangle(r.Width - 28, 1, 27, r.Height - 2);
                using (var ab = new SolidBrush(hover || DroppedDown ? Color.FromArgb(30, 111, 224) : Color.FromArgb(30, 46, 78)))
                {
                    g.FillRectangle(ab, ar);
                }
                int cx = ar.X + ar.Width / 2;
                int cy = r.Height / 2;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var tb = new SolidBrush(Color.White))
                {
                    g.FillPolygon(tb, new Point[] { new Point(cx - 5, cy - 2), new Point(cx + 5, cy - 2), new Point(cx, cy + 4) });
                }
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
                using (var pn = new Pen(Focused || DroppedDown ? Color.FromArgb(45, 140, 255) : Color.FromArgb(48, 84, 148)))
                {
                    g.DrawRectangle(pn, 0, 0, r.Width - 1, r.Height - 1);
                }
            }
        }
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }
        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }
        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            Invalidate();
        }
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }
        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }
    }
}
