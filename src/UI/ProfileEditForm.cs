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

    // ===================== หน้าแก้ไขโปรไฟล์แฟลช =====================
    public class ProfileEditForm : Form
    {
        private readonly string path;
        private TextBox txt;
        private TextBox chk;
        public bool Saved = false;

        public ProfileEditForm(string filePath, string initialText)
        {
            path = filePath;
            Text = "โปรไฟล์แฟลช — " + Path.GetFileName(filePath);
            Size = new Size(820, 720);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(13, 22, 40);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(700, 560);
            try
            {
                Icon = LogoRes.AppIcon();
            }
            catch
            {
            }
            var lt = new Label();
            lt.Text = "โปรไฟล์แฟลช: " + Path.GetFileName(filePath);
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Tahoma", 12f, FontStyle.Bold);
            lt.SetBounds(16, 10, 760, 26);
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);
            var lw = new Label();
            lw.Text = "⚠️ ใส่เฉพาะค่าจากข้อมูลจริงของกล่อง — ค่าผิดทำให้กล่องพังได้ · ตั้ง Ready=1 เมื่อตรวจครบแล้วเท่านั้น";
            lw.ForeColor = Color.FromArgb(230, 170, 70);
            lw.Font = new Font("Tahoma", 9f);
            lw.SetBounds(18, 38, 760, 18);
            lw.BackColor = Color.Transparent;
            Controls.Add(lw);
            txt = new TextBox();
            txt.Multiline = true;
            txt.ScrollBars = ScrollBars.Both;
            txt.WordWrap = false;
            txt.AcceptsTab = true;
            txt.SetBounds(16, 62, 772, 430);
            txt.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txt.BackColor = Color.FromArgb(10, 16, 30);
            txt.ForeColor = Color.FromArgb(200, 225, 255);
            txt.BorderStyle = BorderStyle.FixedSingle;
            txt.Font = new Font("Consolas", 10f);
            txt.Text = initialText;
            Controls.Add(txt);
            int y = 500;
            AddBtn("ตรวจความพร้อม", 16, y, 150, Color.FromArgb(14, 155, 214), OnCheck);
            AddBtn("เลือก Seed/Key DLL", 172, y, 170, Color.FromArgb(44, 72, 120), OnPickDll);
            AddBtn("บันทึก", 520, y, 130, Color.FromArgb(30, 111, 224), OnSave);
            AddBtn("ปิด", 656, y, 132, Color.FromArgb(64, 80, 116), (o, ev) => Close());
            chk = new TextBox();
            chk.Multiline = true;
            chk.ReadOnly = true;
            chk.ScrollBars = ScrollBars.Vertical;
            chk.SetBounds(16, y + 44, 772, 120);
            chk.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            chk.BackColor = Color.FromArgb(8, 14, 26);
            chk.ForeColor = Color.FromArgb(120, 230, 160);
            chk.BorderStyle = BorderStyle.FixedSingle;
            chk.Font = new Font("Tahoma", 9f);
            Controls.Add(chk);
        }

        private void AddBtn(string cap, int x, int y, int w, Color col, EventHandler h)
        {
            var b = new Button();
            b.Text = cap;
            b.SetBounds(x, y, w, 36);
            b.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            if (x > 400)
                b.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = col;
            b.ForeColor = Color.White;
            b.Font = new Font("Tahoma", 9.5f, FontStyle.Bold);
            b.Click += h;
            Controls.Add(b);
        }

        private void OnSave(object s, EventArgs e)
        {
            try
            {
                File.WriteAllText(path, txt.Text, new UTF8Encoding(false));
                Saved = true;
                OnCheck(null, null);
                chk.Text = "บันทึกแล้ว: " + path + "\r\n" + chk.Text;
            }
            catch (Exception ex)
            {
                chk.Text = "บันทึกไม่ได้: " + ex.Message;
            }
        }

        private void OnCheck(object s, EventArgs e)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "jf_check.jfp");
            try
            {
                File.WriteAllText(tmp, txt.Text, new UTF8Encoding(false));
                var p = FlashProfile.Load(tmp);
                p.FilePath = path;
                var er = new List<string>();
                var wr = new List<string>();
                p.Check(true, er, wr);
                var sb = new StringBuilder();
                if (er.Count == 0)
                {
                    sb.AppendLine("✓ พร้อมใช้งาน — " + p.Regions.Count + " region · ไฟล์ " + p.ImageSize.ToString("N0") + " bytes");
                }
                else
                {
                    sb.AppendLine("✗ ยังใช้ไม่ได้:");
                    foreach (var x in er)
                        sb.AppendLine("   • " + x);
                }
                if (wr.Count > 0)
                {
                    sb.AppendLine("คำเตือน:");
                    foreach (var x in wr)
                        sb.AppendLine("   • " + x);
                }
                chk.ForeColor = er.Count == 0 ? Color.FromArgb(120, 230, 160) : Color.FromArgb(255, 150, 120);
                chk.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                chk.Text = "ตรวจไม่ได้: " + ex.Message;
            }
            finally
            {
                try
                {
                    File.Delete(tmp);
                }
                catch
                {
                }
            }
        }

        private void OnPickDll(object s, EventArgs e)
        {
            var d = new OpenFileDialog();
            d.Filter = "Seed/Key DLL (*.dll)|*.dll";
            if (d.ShowDialog() != DialogResult.OK)
                return;
            var lines = new List<string>(txt.Text.Replace("\r\n", "\n").Split('\n'));
            bool done = false;
            for (int i = 0, loopTo = lines.Count - 1; i <= loopTo; i++)
            {
                if (lines[i].Trim().ToLower().StartsWith("seedkeydll"))
                {
                    lines[i] = "SeedKeyDll=" + d.FileName;
                    done = true;
                    break;
                }
            }
            if (!done)
                lines.Add("SeedKeyDll=" + d.FileName);
            txt.Text = string.Join("\r\n", lines);
            OnCheck(null, null);
        }
    }
}
