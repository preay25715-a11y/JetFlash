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

    public class SplashForm : Form
    {
        private Timer tmr;
        private int prog = 0;
        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(520, 300);
            BackColor = Color.FromArgb(6, 11, 24);
            TopMost = true;
            try
            {
                Icon = LogoRes.AppIcon();
            }
            catch
            {
            }
            DoubleBuffered = true;
            tmr = new Timer();
            tmr.Interval = 40;
            tmr.Tick += OnTick;
            tmr.Start();
        }
        private void OnTick(object s, EventArgs e)
        {
            prog += 2;
            Invalidate();
            if (prog >= 100)
            {
                tmr.Stop();
                DialogResult = DialogResult.OK;
                Close();
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle, Color.FromArgb(15, 37, 80), Color.FromArgb(4, 7, 15), 90.0f))
            {
                g.FillRectangle(b, ClientRectangle);
            }
            var lg = LogoRes.Img();
            if (lg is not null)
                g.DrawImage(lg, (Width - 120) / 2, 24, 120, 120);
            using (var f = new Font("Segoe UI", 26f, FontStyle.Bold))
            {
                var sz = g.MeasureString("JET FLASH", f);
                g.DrawString("JET FLASH", f, Brushes.White, (Width - sz.Width) / 2f, 150f);
            }
            using (var f = new Font("Segoe UI", 10f))
            {
                string t = AppInfo.SHOP + "   ·   V" + AppInfo.VERSION;
                var sz = g.MeasureString(t, f);
                g.DrawString(t, f, new SolidBrush(Color.FromArgb(143, 180, 214)), (Width - sz.Width) / 2f, 196f);
            }
            // แถบโหลด (มุมมน)
            using (var bg = new SolidBrush(Color.FromArgb(20, 35, 64)))
            {
                g.FillRectangle(bg, new Rectangle(110, 236, 300, 8));
            }
            using (var fg = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(110, 236, 300, 8), Color.FromArgb(60, 180, 255), Color.FromArgb(30, 110, 220), 0.0f))
            {
                g.FillRectangle(fg, new Rectangle(110, 236, (int)Math.Round(300 * Math.Min(prog, 100) / 100.0d), 8));
            }
            using (var f = new Font("Segoe UI", 9f))
            {
                string t = "กำลังโหลด... " + Math.Min(prog, 100) + "%";
                var sz = g.MeasureString(t, f);
                g.DrawString(t, f, new SolidBrush(Color.FromArgb(150, 185, 220)), (Width - sz.Width) / 2f, 252f);
            }
            // กรอบเน้น
            using (var pen = new Pen(Color.FromArgb(45, 140, 255), 2f))
            {
                g.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            }
        }
    }
}
