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

    // ===================== กล่องข้อความ UI (แทน MessageBox) =====================
    public class JfMsg : Form
    {
        private DialogResult result = DialogResult.Cancel;

        public static DialogResult Show(string text)
        {
            return Core(text, "Jet Flash", MessageBoxButtons.OK, MessageBoxIcon.None);
        }
        public static DialogResult Show(string text, string title)
        {
            return Core(text, title, MessageBoxButtons.OK, MessageBoxIcon.None);
        }
        public static DialogResult Show(string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Core(text, title, buttons, icon);
        }

        private static DialogResult Core(string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            using (var f = new JfMsg(text, title, buttons, icon))
            {
                f.ShowDialog();
                return f.result;
            }
        }

        private JfMsg(string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            Text = title;
            BackColor = Color.FromArgb(13, 22, 40);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            try
            {
                Icon = LogoRes.AppIcon();
            }
            catch
            {
            }

            var accent = Color.FromArgb(30, 111, 224);
            string glyph = "i";
            switch (icon)
            {
                case MessageBoxIcon.Warning:
                    accent = Color.FromArgb(220, 160, 40);
                    glyph = "!";
                    break;
                case MessageBoxIcon.Error:
                    accent = Color.FromArgb(214, 70, 70);
                    glyph = "x";
                    break;
                case MessageBoxIcon.Question:
                    accent = Color.FromArgb(30, 111, 224);
                    glyph = "?";
                    break;
                case MessageBoxIcon.Information:
                    accent = Color.FromArgb(14, 155, 214);
                    glyph = "i";
                    break;
            }

            var fnt = new Font("Segoe UI", 10f);
            int maxW = 360;
            var sz = TextRenderer.MeasureText(text, fnt, new Size(maxW, 1000), TextFormatFlags.WordBreak);
            int leftPad = icon == MessageBoxIcon.None ? 22 : 72;
            var lbl = new Label();
            lbl.Text = text;
            lbl.Font = fnt;
            lbl.ForeColor = Color.White;
            lbl.Left = leftPad;
            lbl.Top = 24;
            lbl.Width = maxW;
            lbl.Height = sz.Height + 6;
            lbl.BackColor = Color.Transparent;
            Controls.Add(lbl);

            if (icon != MessageBoxIcon.None)
            {
                var ic = new Label();
                ic.Text = glyph;
                ic.Font = new Font("Segoe UI", 20f, FontStyle.Bold);
                ic.ForeColor = accent;
                ic.Left = 18;
                ic.Top = 20;
                ic.Width = 46;
                ic.Height = 46;
                ic.TextAlign = ContentAlignment.MiddleCenter;
                ic.BackColor = Color.Transparent;
                Controls.Add(ic);
            }

            int btnTop = lbl.Top + lbl.Height + 22;
            int fw = Math.Max(300, leftPad + maxW + 22);
            ClientSize = new Size(fw, btnTop + 50);
            int rightEdge = fw - 20;

            switch (buttons)
            {
                case MessageBoxButtons.YesNo:
                    MkBtn("ไม่", DialogResult.No, rightEdge - 100, btnTop, Color.FromArgb(60, 70, 100));
                    MkBtn("ใช่", DialogResult.Yes, rightEdge - 210, btnTop, accent);
                    break;
                case MessageBoxButtons.OKCancel:
                    MkBtn("ยกเลิก", DialogResult.Cancel, rightEdge - 100, btnTop, Color.FromArgb(60, 70, 100));
                    MkBtn("ตกลง", DialogResult.OK, rightEdge - 210, btnTop, accent);
                    break;
                case MessageBoxButtons.YesNoCancel:
                    MkBtn("ยกเลิก", DialogResult.Cancel, rightEdge - 100, btnTop, Color.FromArgb(60, 70, 100));
                    MkBtn("ไม่", DialogResult.No, rightEdge - 210, btnTop, Color.FromArgb(60, 70, 100));
                    MkBtn("ใช่", DialogResult.Yes, rightEdge - 320, btnTop, accent);
                    break;
                default:
                    MkBtn("ตกลง", DialogResult.OK, rightEdge - 100, btnTop, accent);
                    break;
            }
        }

        private void MkBtn(string cap, DialogResult dr, int bx, int @by, Color col)
        {
            var b = new Button();
            b.Text = cap;
            b.SetBounds(bx, by, 100, 34);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = col;
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            b.Click += (se, ev) =>
            {
                result = dr;
                Close();
            };
            Controls.Add(b);
        }
    }
}
