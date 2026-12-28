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

    // ===================== หน้าต่างอัปเดต (UI) =====================
    public class UpdateForm : Form
    {
        private readonly string exeUrl;
        private readonly string dlPage;
        private readonly string newExe;
        private ProgressBar pbar;
        private Label lblPct;
        private Button btnNow, btnLater;
        private System.Net.WebClient wc;

        public UpdateForm(string latest, string current, string notes, string exeUrlIn, string dlPageIn)
        {
            exeUrl = exeUrlIn;
            dlPage = dlPageIn;
            newExe = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "JetFlash_new.exe");
            Text = "อัปเดต Jet Flash";
            Size = new Size(470, 350);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(13, 22, 40);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            try
            {
                Icon = LogoRes.AppIcon();
            }
            catch
            {
            }

            var lt = new Label();
            lt.Text = "มีเวอร์ชันใหม่!";
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            lt.Left = 20;
            lt.Top = 16;
            lt.Width = 430;
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);
            var lv = new Label();
            lv.Text = "เวอร์ชันใหม่  V" + latest + "          (ที่ใช้อยู่ V" + current + ")";
            lv.ForeColor = Color.White;
            lv.Font = new Font("Segoe UI", 10f);
            lv.Left = 20;
            lv.Top = 52;
            lv.Width = 430;
            lv.BackColor = Color.Transparent;
            Controls.Add(lv);

            var ln = new Label();
            ln.Text = "รายละเอียด:";
            ln.ForeColor = Color.FromArgb(150, 185, 220);
            ln.Left = 20;
            ln.Top = 80;
            ln.Width = 200;
            ln.BackColor = Color.Transparent;
            Controls.Add(ln);
            var txtNotes = new TextBox();
            txtNotes.Multiline = true;
            txtNotes.ReadOnly = true;
            txtNotes.ScrollBars = ScrollBars.Vertical;
            txtNotes.Left = 20;
            txtNotes.Top = 100;
            txtNotes.Width = 430;
            txtNotes.Height = 100;
            txtNotes.BackColor = Color.FromArgb(10, 16, 30);
            txtNotes.ForeColor = Color.FromArgb(200, 225, 255);
            txtNotes.BorderStyle = BorderStyle.FixedSingle;
            txtNotes.Text = string.IsNullOrEmpty(notes.Trim()) ? "มีอัปเดตใหม่พร้อมให้ติดตั้ง" : notes;
            Controls.Add(txtNotes);

            pbar = new ProgressBar();
            pbar.Left = 20;
            pbar.Top = 210;
            pbar.Width = 430;
            pbar.Height = 20;
            pbar.Visible = false;
            Controls.Add(pbar);
            lblPct = new Label();
            lblPct.Left = 20;
            lblPct.Top = 234;
            lblPct.Width = 430;
            lblPct.ForeColor = Color.FromArgb(120, 230, 160);
            lblPct.BackColor = Color.Transparent;
            lblPct.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(lblPct);

            btnNow = new Button();
            btnNow.Text = string.IsNullOrEmpty(exeUrl) ? "เปิดหน้าดาวน์โหลด" : "อัปเดตเลย";
            btnNow.SetBounds(20, 266, 205, 38);
            btnNow.FlatStyle = FlatStyle.Flat;
            btnNow.FlatAppearance.BorderSize = 0;
            btnNow.BackColor = Color.FromArgb(30, 111, 224);
            btnNow.ForeColor = Color.White;
            btnNow.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnNow.Click += OnNow;
            Controls.Add(btnNow);
            btnLater = new Button();
            btnLater.Text = "ภายหลัง";
            btnLater.SetBounds(245, 266, 205, 38);
            btnLater.FlatStyle = FlatStyle.Flat;
            btnLater.FlatAppearance.BorderSize = 0;
            btnLater.BackColor = Color.FromArgb(60, 70, 100);
            btnLater.ForeColor = Color.White;
            btnLater.Font = new Font("Segoe UI", 10f);
            btnLater.Click += (se, ev) => Close();
            Controls.Add(btnLater);
        }

        private void OnNow(object s, EventArgs e)
        {
            if (string.IsNullOrEmpty(exeUrl))
            {
                try
                {
                    Process.Start(dlPage);
                }
                catch
                {
                }
                Close();
                return;
            }
            btnNow.Enabled = false;
            btnLater.Enabled = false;
            pbar.Visible = true;
            lblPct.Text = "กำลังเริ่มดาวน์โหลด...";
            try
            {
                if (File.Exists(newExe))
                    File.Delete(newExe);
                System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
                wc = new System.Net.WebClient();
                wc.Headers.Add("User-Agent", "JetFlash");
                wc.DownloadProgressChanged += OnProgress;
                wc.DownloadFileCompleted += OnDone;
                wc.DownloadFileAsync(new Uri(exeUrl), newExe);
            }
            catch (Exception ex)
            {
                lblPct.Text = "ผิดพลาด: " + ex.Message;
                btnNow.Enabled = true;
                btnLater.Enabled = true;
            }
        }

        private void OnProgress(object s, System.Net.DownloadProgressChangedEventArgs e)
        {
            int p = e.ProgressPercentage;
            if (p < 0)
                p = 0;
            if (p > 100)
                p = 100;
            pbar.Value = p;
            lblPct.Text = "ดาวน์โหลด " + p + "%   (" + e.BytesReceived / 1024L + " / " + e.TotalBytesToReceive / 1024L + " KB)";
        }

        private void OnDone(object s, System.ComponentModel.AsyncCompletedEventArgs e)
        {
            if (e.Error is not null)
            {
                lblPct.Text = "ดาวน์โหลดไม่สำเร็จ: " + e.Error.Message;
                btnNow.Enabled = true;
                btnLater.Enabled = true;
                return;
            }
            try
            {
                if (new FileInfo(newExe).Length < 1000L)
                {
                    lblPct.Text = "ไฟล์อัปเดตไม่สมบูรณ์ (ยังไม่มีไฟล์ใน Releases?)";
                    btnNow.Enabled = true;
                    btnLater.Enabled = true;
                    return;
                }
                lblPct.Text = "ดาวน์โหลดเสร็จ กำลังติดตั้ง...";
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                string exeName = Path.GetFileName(Application.ExecutablePath);
                string bat = Path.Combine(dir, "jf_update.bat");
                var sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("cd /d \"" + dir + "\"");
                sb.AppendLine(":wait");
                sb.AppendLine("tasklist /fi \"imagename eq " + exeName + "\" | find /i \"" + exeName + "\" >nul");
                sb.AppendLine("if %errorlevel%==0 ( timeout /t 1 /nobreak >nul & goto wait )");
                sb.AppendLine("move /y \"JetFlash_new.exe\" \"" + exeName + "\" >nul");
                sb.AppendLine("start \"\" \"" + exeName + "\"");
                sb.AppendLine("del \"%~f0\"");
                File.WriteAllText(bat, sb.ToString());
                var psi = new ProcessStartInfo(bat);
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                Process.Start(psi);
                Application.Exit();
            }
            catch (Exception exr)
            {
                lblPct.Text = "ติดตั้งไม่สำเร็จ: " + exr.Message;
                btnNow.Enabled = true;
                btnLater.Enabled = true;
            }
        }
    }
}
