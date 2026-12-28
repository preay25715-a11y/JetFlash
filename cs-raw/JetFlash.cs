// ============================================================================
// Jet Flash  V1.1.0   (By เปรียว จูนเนอร์)
// Honda/Isuzu/Toyota/Nissan ECU tool over J2534 Pass-Thru
// 
// ทำงานได้จริง:
// - เมนูยี่ห้อ -> โมดูล (TreeView) เลือกแล้วตั้งโปรโตคอล/ชิปอัตโนมัติ
// - อ่านโวลต์แบตจากกล่องจริง (J2534 READ_VBATT)
// - เชื่อมต่อ K-line (KWP2000) และ CAN (ISO15765)
// - อ่าน DTC / ลบ DTC (K-line + CAN), ข้อมูล ECU
// - เปิด/บันทึกไฟล์ .bin, checksum, อ่านรหัสกล่อง/หา Ori
// วางโครงไว้ (ต้องมีโปรโตคอลกล่องก่อน):
// - อ่าน flash / เขียน flash
// 
// สร้าง .exe: โปรเจกต์ VB (.NET Framework) -> ลบ Form1 -> ใส่ไฟล์นี้
// -> ปิด Enable application framework, Startup object = MainForm -> F5
// ============================================================================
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
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Microsoft.Win32;

namespace JetFlash.Jet
{

    public static class AppInfo
    {
        public const string VERSION = "__VERSION__";
        public const string APP_NAME = "Jet Flash";
        public const string SHOP = "By เปรียว จูนเนอร์";
    }

    public static class LogoRes
    {
        private static Image cached;
        public const string B64 = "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";
        public static Image Img()
        {
            if (cached is null)
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(B64);
                    cached = Image.FromStream(new MemoryStream(bytes));
                }
                catch
                {
                    cached = null;
                }
            }
            return cached;
        }
        private static Icon cachedIco;
        public static Icon AppIcon()
        {
            if (cachedIco is null)
            {
                var im = Img();
                if (im is not null)
                {
                    try
                    {
                        using (var bmp = new Bitmap(im, 64, 64))
                        {
                            cachedIco = Icon.FromHandle(bmp.GetHicon());
                        }
                    }
                    catch
                    {
                        cachedIco = null;
                    }
                }
            }
            return cachedIco;
        }
    }

    // ===================== ระบบตรวจอัปเดต =====================
    public static class Updater
    {
        // เปลี่ยนเป็น repo ของร้าน: ไฟล์ version.json บน GitHub (raw)
        // ตัวอย่างเนื้อไฟล์: {"version":"1.2.0","url":"https://github.com/.../releases"}
        public const string UPDATE_URL = "https://raw.githubusercontent.com/preay25715-a11y/JetFlash/main/version.json";
        public const string DEFAULT_DL = "https://github.com/preay25715-a11y/JetFlash/releases";

        public static void Check(Form owner, bool silent)
        {
            try
            {
                System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS1.2
                System.Net.HttpWebRequest req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(UPDATE_URL + "?t=" + Environment.TickCount);
                req.UserAgent = "JetFlash";
                req.Timeout = 5000;
                string txt;
                using (var resp = req.GetResponse())
                {
                    using (var sr = new StreamReader(resp.GetResponseStream()))
                    {
                        txt = sr.ReadToEnd();
                    }
                }
                var mv = Regex.Match(txt, @"""version""\s*:\s*""([^""]+)""");
                var mu = Regex.Match(txt, @"""url""\s*:\s*""([^""]+)""");
                var mex = Regex.Match(txt, @"""exe""\s*:\s*""([^""]+)""");
                var mnotes = Regex.Match(txt, @"""notes""\s*:\s*""([^""]*)""");
                if (!mv.Success)
                {
                    if (!silent)
                        JfMsg.Show("ตรวจอัปเดตไม่สำเร็จ (อ่านเวอร์ชันไม่ได้)");
                    return;
                }
                string latest = mv.Groups[1].Value.Trim();
                string dl = mu.Success ? mu.Groups[1].Value.Trim() : DEFAULT_DL;
                string exeUrl = mex.Success ? mex.Groups[1].Value.Trim() : "";
                string notes = mnotes.Success ? mnotes.Groups[1].Value.Replace(@"\r", "").Replace(@"\n", Constants.vbCrLf).Replace(@"\""", "\"").Replace(@"\\", @"\") : "";
                if (IsNewer(latest, AppInfo.VERSION))
                {
                    using (var f = new UpdateForm(latest, AppInfo.VERSION, notes, exeUrl, dl))
                    {
                        f.ShowDialog();
                    }
                }
                else if (!silent)
                    JfMsg.Show("ใช้เวอร์ชันล่าสุดอยู่แล้ว (V" + AppInfo.VERSION + ")", "Jet Flash", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (!silent)
                    JfMsg.Show("ตรวจอัปเดตไม่สำเร็จ: " + ex.Message);
            }
        }

        public static bool IsNewer(string a, string b)
        {
            string[] pa = a.Split('.');
            string[] pb = b.Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0, loopTo = n - 1; i <= loopTo; i++)
            {
                int va = i < pa.Length ? NumOf(pa[i]) : 0;
                int vb = i < pb.Length ? NumOf(pb[i]) : 0;
                if (va != vb)
                    return va > vb;
            }
            return false;
        }
        private static int NumOf(string s)
        {
            var sb = new StringBuilder();
            foreach (var c in s)
            {
                if (char.IsDigit(c))
                    sb.Append(c);
            }
            int r;
            int.TryParse(sb.ToString(), out r);
            return r;
        }
    }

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

    // ===================== บันทึกประวัติ ดูด/อัด =====================
    public static class Hist
    {
        public static string HistFile()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash");
            Directory.CreateDirectory(d);
            return Path.Combine(d, "history.log");
        }
        public static void Add(string line)
        {
            try
            {
                File.AppendAllText(HistFile(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Constants.vbCrLf, Encoding.UTF8);
            }
            catch
            {
            }
        }
    }

    // ===================== หน้าประวัติ ดูด/อัด =====================
    public class LogForm : Form
    {
        public LogForm()
        {
            Text = "ประวัติการดูด/อัดไฟล์";
            Size = new Size(640, 460);
            StartPosition = FormStartPosition.CenterParent;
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
            lt.Text = "ประวัติการทำงาน";
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lt.SetBounds(18, 12, 400, 28);
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);
            var box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Both;
            box.WordWrap = false;
            box.SetBounds(18, 48, 600, 330);
            box.BackColor = Color.FromArgb(10, 16, 30);
            box.ForeColor = Color.FromArgb(200, 225, 255);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = new Font("Consolas", 9f);
            try
            {
                if (File.Exists(Hist.HistFile()))
                    box.Text = File.ReadAllText(Hist.HistFile(), Encoding.UTF8);
                else
                    box.Text = "(ยังไม่มีประวัติ)";
            }
            catch
            {
                box.Text = "(อ่านประวัติไม่ได้)";
            }
            box.Select(box.TextLength, 0);
            box.ScrollToCaret();
            Controls.Add(box);
            var bClr = new Button();
            bClr.Text = "ล้างประวัติ";
            bClr.SetBounds(18, 388, 150, 36);
            bClr.FlatStyle = FlatStyle.Flat;
            bClr.FlatAppearance.BorderSize = 0;
            bClr.BackColor = Color.FromArgb(150, 62, 62);
            bClr.ForeColor = Color.White;
            Controls.Add(bClr);
            bClr.Click += (se, ev) =>
            {
                if (JfMsg.Show("ล้างประวัติทั้งหมด?", "ยืนยัน", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        File.Delete(Hist.HistFile());
                    }
                    catch
                    {
                    }
                    box.Text = "(ยังไม่มีประวัติ)";
                }
            };
            var bCl = new Button();
            bCl.Text = "ปิด";
            bCl.SetBounds(468, 388, 150, 36);
            bCl.FlatStyle = FlatStyle.Flat;
            bCl.FlatAppearance.BorderSize = 0;
            bCl.BackColor = Color.FromArgb(44, 52, 72);
            bCl.ForeColor = Color.White;
            Controls.Add(bCl);
            bCl.Click += (se, ev) => Close();
        }
    }

    // ===================== หน้าค่าสด (Live data / OBD Mode 01) =====================
    public class LiveForm : Form
    {
        private readonly J2534Device dev;
        private bool running = false;
        private System.Threading.Thread worker;
        private Dictionary<byte, Label> lbls = new Dictionary<byte, Label>();
        // pid, ชื่อ, หน่วย
        private readonly object[][] metrics = new object[][] { new object[] { (byte)0xC, "รอบเครื่อง (RPM)", "rpm" }, new object[] { (byte)0xD, "ความเร็ว", "กม./ชม." }, new object[] { (byte)0x5, "อุณหภูมิน้ำ", "°C" }, new object[] { (byte)0xF, "อุณหภูมิไอดี", "°C" }, new object[] { (byte)0x4, "ภาระเครื่อง (Load)", "%" }, new object[] { (byte)0x11, "ลิ้นปีกผีเสื้อ", "%" }, new object[] { (byte)0xB, "แมนิโฟลด์ (MAP)", "kPa" }, new object[] { (byte)0xE, "องศาไฟจุดระเบิด", "°" }, new object[] { (byte)0x10, "อากาศ (MAF)", "g/s" } };

        public LiveForm(J2534Device device)
        {
            dev = device;
            Text = "ค่าสด (Live Data)";
            Size = new Size(440, 440);
            StartPosition = FormStartPosition.CenterParent;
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
            lt.Text = "ค่าสดจากกล่อง (OBD)";
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lt.SetBounds(18, 12, 400, 28);
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);
            int y = 50;
            foreach (var m in metrics)
            {
                var cap = new Label();
                cap.Text = Conversions.ToString(m[1]);
                cap.ForeColor = Color.FromArgb(150, 185, 220);
                cap.SetBounds(22, y + 4, 200, 22);
                cap.BackColor = Color.Transparent;
                Controls.Add(cap);
                var v = new Label();
                v.Text = "--";
                v.ForeColor = Color.FromArgb(120, 230, 160);
                v.Font = new Font("Consolas", 14f, FontStyle.Bold);
                v.TextAlign = ContentAlignment.MiddleRight;
                v.SetBounds(230, y, 120, 28);
                v.BackColor = Color.Transparent;
                Controls.Add(v);
                var u = new Label();
                u.Text = Conversions.ToString(m[2]);
                u.ForeColor = Color.FromArgb(120, 150, 185);
                u.SetBounds(356, y + 4, 60, 22);
                u.BackColor = Color.Transparent;
                Controls.Add(u);
                lbls[Conversions.ToByte(m[0])] = v;
                y += 34;
            }
            Shown += (se, ev) => StartPoll();
            FormClosing += (se, ev) => StopPoll();
        }

        private void StartPoll()
        {
            if (!dev.IsConnected)
                return;
            running = true;
            worker = new System.Threading.Thread(Loop1);
            worker.IsBackground = true;
            worker.Start();
        }
        private void StopPoll()
        {
            running = false;
            try
            {
                if (worker is not null && worker.IsAlive)
                    worker.Join(600);
            }
            catch
            {
            }
        }

        private byte[] Ask41(byte pid, int timeout)
        {
            dev.SendCmd(new byte[] { 0x1, pid });
            int deadline = Environment.TickCount + timeout;
            while (Environment.TickCount < deadline)
            {
                byte[] b = dev.ReadResp(120U);
                if (b is not null && b.Length >= 3 && b[0] == 0x41 && b[1] == pid)
                    return b;
            }
            return null;
        }

        private void Loop1()
        {
            while (running)
            {
                bool exitWhile = false;
                foreach (var m in metrics)
                {
                    if (!running)
                    {
                        exitWhile = true;
                        break;
                    }
                    byte pid = Conversions.ToByte(m[0]);
                    string txt = "--";
                    try
                    {
                        byte[] r = Ask41(pid, 200);
                        if (r is not null)
                            txt = Fmt(pid, r);
                    }
                    catch
                    {
                    }
                    SetVal(pid, txt);
                }

                if (exitWhile)
                {
                    break;
                }
                System.Threading.Thread.Sleep(120);
            }
        }

        private string Fmt(byte pid, byte[] r)
        {
            int a = r[2];
            int b = r.Length > 3 ? r[3] : 0;
            switch (pid)
            {
                case 0xC:
                    return ((int)Math.Round((a * 256 + b) / 4d)).ToString();
                case 0xD:
                    return a.ToString();
                case 0x5:
                case 0xF:
                    return (a - 40).ToString();
                case 0x4:
                case 0x11:
                    return ((int)Math.Round(a * 100 / 255d)).ToString();
                case 0xB:
                    return a.ToString();
                case 0xE:
                    return (a / 2.0d - 64d).ToString("0.0");
                case 0x10:
                    return ((a * 256 + b) / 100.0d).ToString("0.0");
                default:
                    return a.ToString();
            }
        }

        private void SetVal(byte pid, string txt)
        {
            try
            {
                if (!IsHandleCreated || IsDisposed)
                    return;
                BeginInvoke(new Action(() =>
                {
                    Label lb = null;
                    if (lbls.TryGetValue(pid, out lb))
                        lb.Text = txt;
                }));
            }
            catch
            {
            }
        }
    }


    // ค่าตั้งของโมดูล (ผูกกับ node ใน TreeView)
    public class ModuleCfg
    {
        public string Label;
        public uint Protocol;
        public uint Baud;
        public string Chip;
        public ModuleCfg(string l, uint p, uint b, string c)
        {
            Label = l;
            Protocol = p;
            Baud = b;
            Chip = c;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PASSTHRU_MSG
    {
        public uint ProtocolID;
        public uint RxStatus;
        public uint TxFlags;
        public uint Timestamp;
        public uint DataSize;
        public uint ExtraDataIndex;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4128)]
        public byte[] Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINTL
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MINMAXINFO
    {
        public POINTL ptReserved;
        public POINTL ptMaxSize;
        public POINTL ptMaxPosition;
        public POINTL ptMinTrackSize;
        public POINTL ptMaxTrackSize;
    }

    public static class Native
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        public static extern IntPtr LoadLibrary(string path);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        public static extern IntPtr GetProcAddress(IntPtr hModule, string name);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool FreeLibrary(IntPtr hModule);
    }

    public delegate int dPassThruOpen(IntPtr name, ref uint deviceID);
    public delegate int dPassThruClose(uint deviceID);
    public delegate int dPassThruConnect(uint deviceID, uint protocolID, uint flags, uint baud, ref uint channelID);
    public delegate int dPassThruDisconnect(uint channelID);
    public delegate int dPassThruReadMsgs(uint channelID, IntPtr pMsg, ref uint numMsgs, uint timeout);
    public delegate int dPassThruWriteMsgs(uint channelID, IntPtr pMsg, ref uint numMsgs, uint timeout);
    public delegate int dPassThruStartMsgFilter(uint channelID, uint filterType, IntPtr pMask, IntPtr pPattern, IntPtr pFlow, ref uint filterID);
    public delegate int dPassThruIoctl(uint channelID, uint ioctlID, IntPtr pInput, IntPtr pOutput);
    public delegate int dPassThruGetLastError(StringBuilder sb);

    public class J2534Device
    {
        public const uint ISO14230 = 3U;
        public const uint ISO9141 = 2U;
        public const uint ISO15765 = 6U;
        private const uint FILTER_PASS = 1U;
        private const uint FILTER_FLOW = 3U;   // FLOW_CONTROL_FILTER
        private const uint TX_PAD = 64U;     // ISO15765_FRAME_PAD
        private const uint READ_VBATT = 3U;

        private IntPtr hDll = IntPtr.Zero;
        private uint devID;
        private uint chanID;
        private uint curProto;
        private bool connected = false;
        public uint TxId = 0x7E0U;
        public uint RxId = 0x7E8U;
        public bool Can29 = false;

        public dPassThruOpen fOpen;
        public dPassThruClose fClose;
        public dPassThruConnect fConnect;
        public dPassThruDisconnect fDisconnect;
        public dPassThruReadMsgs fRead;
        public dPassThruWriteMsgs fWrite;
        public dPassThruStartMsgFilter fFilter;
        public dPassThruIoctl fIoctl;
        public dPassThruGetLastError fErr;

        public bool IsConnected
        {
            get
            {
                return connected;
            }
        }

        public static List<KeyValuePair<string, string>> ListInstalled()
        {
            var res = new List<KeyValuePair<string, string>>();
            string[] roots = new string[] { @"SOFTWARE\PassThruSupport.04.04", @"SOFTWARE\WOW6432Node\PassThruSupport.04.04" };
            foreach (var rp in roots)
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(rp))
                    {
                        if (k is null)
                            continue;
                        foreach (var sub1 in k.GetSubKeyNames())
                        {
                            using (var d = k.OpenSubKey(sub1))
                            {
                                string nm = Convert.ToString(d.GetValue("Name", sub1));
                                string fn = Convert.ToString(d.GetValue("FunctionLibrary", ""));
                                if (!string.IsNullOrEmpty(fn) && !res.Exists(x => (x.Value ?? "") == (fn ?? "")))
                                {
                                    res.Add(new KeyValuePair<string, string>(nm, fn));
                                }
                            }
                        }
                    }
                }
                catch
                {
                }
            }
            return res;
        }

        private T Bind<T>(string name)
        {
            var p = Native.GetProcAddress(hDll, name);
            if (p == IntPtr.Zero)
                throw new Exception("J2534 DLL ไม่มีฟังก์ชัน " + name);
            return Conversions.ToGenericParameter<T>(Marshal.GetDelegateForFunctionPointer(p, typeof(T)));
        }

        public void LoadDll(string path)
        {
            hDll = Native.LoadLibrary(path);
            if (hDll == IntPtr.Zero)
                throw new Exception("โหลด DLL ไม่ได้: " + path);
            fOpen = Bind<dPassThruOpen>("PassThruOpen");
            fClose = Bind<dPassThruClose>("PassThruClose");
            fConnect = Bind<dPassThruConnect>("PassThruConnect");
            fDisconnect = Bind<dPassThruDisconnect>("PassThruDisconnect");
            fRead = Bind<dPassThruReadMsgs>("PassThruReadMsgs");
            fWrite = Bind<dPassThruWriteMsgs>("PassThruWriteMsgs");
            fFilter = Bind<dPassThruStartMsgFilter>("PassThruStartMsgFilter");
            fIoctl = Bind<dPassThruIoctl>("PassThruIoctl");
            try
            {
                fErr = Bind<dPassThruGetLastError>("PassThruGetLastError");
            }
            catch
            {
            }
        }

        public string LastError()
        {
            if (fErr is null)
                return "";
            var sb = new StringBuilder(256);
            fErr(sb);
            return sb.ToString();
        }

        private PASSTHRU_MSG MakeMsg(uint proto, byte[] payload, uint txFlags)
        {
            var m = new PASSTHRU_MSG();
            m.ProtocolID = proto;
            m.TxFlags = txFlags;
            m.Data = new byte[4128];
            if (payload is not null)
            {
                Array.Copy(payload, m.Data, payload.Length);
                m.DataSize = (uint)payload.Length;
            }
            return m;
        }

        private IntPtr Ptr(PASSTHRU_MSG m)
        {
            var p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(PASSTHRU_MSG)));
            Marshal.StructureToPtr(m, p, false);
            return p;
        }

        public void OpenConnect(uint protocol, uint baud)
        {
            curProto = protocol;
            int r = fOpen(IntPtr.Zero, ref devID);
            if (r != 0)
                throw new Exception("PassThruOpen ล้มเหลว (" + r + ") " + LastError());
            r = fConnect(devID, protocol, protocol == ISO15765 && Can29 ? 0x100U : 0U, baud, ref chanID);
            if (r != 0)
                throw new Exception("PassThruConnect ล้มเหลว (" + r + ") " + LastError());
            if (protocol == ISO15765)
                SetupCanFilter();
            else
                SetupPassFilter(protocol);
            connected = true;
        }

        private void SetupPassFilter(uint proto)
        {
            var mask = MakeMsg(proto, new byte[] { 0 }, 0U);
            var patt = MakeMsg(proto, new byte[] { 0 }, 0U);
            var pm = Ptr(mask);
            var pp = Ptr(patt);
            var fid = default(uint);
            try
            {
                fFilter(chanID, FILTER_PASS, pm, pp, IntPtr.Zero, ref fid);
            }
            finally
            {
                Marshal.FreeHGlobal(pm);
                Marshal.FreeHGlobal(pp);
            }
        }

        private static byte[] IdBytes(uint id)
        {
            return new byte[] { (byte)(id >> 24 & 0xFFL), (byte)(id >> 16 & 0xFFL), (byte)(id >> 8 & 0xFFL), (byte)(id & 0xFFL) };
        }
        private uint CanFlags()
        {
            return Can29 ? 0x100U : 0U;
        }
        // CAN: ส่งด้วย TxId รับจาก RxId (ค่าเริ่มต้น 7E0/7E8 · โปรไฟล์กำหนดได้)
        private void SetupCanFilter()
        {
            var mask = MakeMsg(ISO15765, new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }, 0U);
            var patt = MakeMsg(ISO15765, IdBytes(RxId), CanFlags());
            var flow = MakeMsg(ISO15765, IdBytes(TxId), TX_PAD | CanFlags());
            var pm = Ptr(mask);
            var pp = Ptr(patt);
            var pf = Ptr(flow);
            var fid = default(uint);
            try
            {
                fFilter(chanID, FILTER_FLOW, pm, pp, pf, ref fid);
            }
            finally
            {
                Marshal.FreeHGlobal(pm);
                Marshal.FreeHGlobal(pp);
                Marshal.FreeHGlobal(pf);
            }
        }

        // ส่งคำสั่ง UDS/OBD: CAN เติม header 7E0 ให้อัตโนมัติ, K-line ส่งดิบ
        public void SendCmd(byte[] payload)
        {
            PASSTHRU_MSG m;
            if (curProto == ISO15765)
            {
                var full = new byte[payload.Length + 3 + 1];
                Array.Copy(IdBytes(TxId), 0, full, 0, 4);
                Array.Copy(payload, 0, full, 4, payload.Length);
                m = MakeMsg(ISO15765, full, TX_PAD | CanFlags());
            }
            else
            {
                m = MakeMsg(curProto, payload, 0U);
            }
            var p = Ptr(m);
            uint n = 1U;
            try
            {
                int r = fWrite(chanID, p, ref n, 1000U);
                if (r != 0)
                    throw new Exception("WriteMsgs ล้มเหลว (" + r + ") " + LastError());
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        public byte[] ReadResp(uint timeoutMs)
        {
            var m = new PASSTHRU_MSG();
            m.Data = new byte[4128];
            var p = Ptr(m);
            uint n = 1U;
            try
            {
                int r = fRead(chanID, p, ref n, timeoutMs);
                if (r != 0 || n == 0L)
                    return null;
                PASSTHRU_MSG o = (PASSTHRU_MSG)Marshal.PtrToStructure(p, typeof(PASSTHRU_MSG));
                int sz = (int)o.DataSize;
                if (sz <= 0)
                    return new byte[] { };
                // CAN: ตัด 4 byte header ออก
                int start = curProto == ISO15765 && sz >= 4 ? 4 : 0;
                var b = new byte[(sz - start)];
                Array.Copy(o.Data, start, b, 0, sz - start);
                return b;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        // อ่านโวลต์แบตจากกล่องจริง (คืนเป็นโวลต์ หรือ -1 ถ้าอ่านไม่ได้)
        public double ReadVBatt()
        {
            if (!connected || fIoctl is null)
                return -1;
            var p = Marshal.AllocHGlobal(4);
            try
            {
                int r = fIoctl(devID, READ_VBATT, IntPtr.Zero, p);
                if (r != 0)
                    return -1;
                return Marshal.ReadInt32(p) / 1000.0d;
            }
            catch
            {
                return -1;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        public void CloseAll()
        {
            try
            {
                if (connected)
                    fDisconnect(chanID);
            }
            catch
            {
            }
            try
            {
                fClose(devID);
            }
            catch
            {
            }
            try
            {
                if (hDll != IntPtr.Zero)
                    Native.FreeLibrary(hDll);
            }
            catch
            {
            }
            connected = false;
            hDll = IntPtr.Zero;
        }
    }

    public static class BinTools
    {
        private readonly static (Regex Pat, string Label)[] Patterns = new[] { (new Regex("[0-9]{2}[A-Z]{2}[0-9]{3}"), "Denso cal ID"), (new Regex("896[0-9]{2}-[0-9A-Z]{5}"), "Toyota part no"), (new Regex("[0-9]{12}"), "12-digit cal/sw"), (new Regex("[0-9]{8}"), "8-digit sw") };
        private static uint[] _Crc32_tbl = null;
        public static uint Crc32(byte[] d)
        {
            if (_Crc32_tbl is null)
            {
                _Crc32_tbl = new uint[256];
                for (uint i = 0U; i <= 255U; i++)
                {
                    uint c = i;
                    for (int k = 0; k <= 7; k++)
                        c = (c & 1U) != 0L ? 0xEDB88320U ^ c >> 1 : c >> 1;
                    _Crc32_tbl[(int)i] = c;
                }
            }
            uint crc = 0xFFFFFFFFU;
            foreach (var b in d)
                crc = _Crc32_tbl[(int)((crc ^ b) & 0xFFU)] ^ crc >> 8;
            return crc ^ 0xFFFFFFFFU;
        }
        public static ushort Sum16(byte[] d)
        {
            uint s = 0U;
            foreach (var b in d)
                s += b;
            return (ushort)(s & 0xFFFFL);
        }
        public static string Md5Hex(byte[] d)
        {
            using (var m = MD5.Create())
            {
                byte[] b = m.ComputeHash(d);
                var sb = new StringBuilder();
                foreach (var x in b)
                    sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }
        public static List<string> ExtractIds(byte[] d)
        {
            var chars = new char[d.Length];
            for (int i = 0, loopTo = d.Length - 1; i <= loopTo; i++)
                chars[i] = d[i] >= 32 && d[i] <= 126 ? Strings.ChrW(d[i]) : '\u0001';
            string text = new string(chars);
            var outp = new List<string>();
            var seen = new HashSet<string>();
            foreach (var p in Patterns)
            {
                foreach (Match mm in p.Pat.Matches(text))
                {
                    string s = mm.Value;
                    if (new HashSet<char>(s).Count <= 2)
                        continue;
                    if (seen.Add(mm.Index + "|" + s))
                        outp.Add("0x" + mm.Index.ToString("X6") + "  " + s.PadRight(16) + " " + p.Label);
                }
            }
            return outp;
        }
    }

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

    // ===================== ระบบ License (ECDSA P-256 ผูกกับเครื่อง ออฟไลน์) =====================
    // ลูกค้าเปิดหน้า License -> ส่ง "รหัสเครื่อง" ให้ร้าน -> ร้านออกคีย์ด้วย LicenseMaker (เก็บ private key)
    // -> ลูกค้าวางคีย์ -> เปิดใช้งาน  | แอปฝังแค่ public key จึงปลอมคีย์ไม่ได้
    // คีย์: JET1-<base64url(payload)>.<base64url(sig)>  payload = machineId|PLAN|expiryYYYYMMDD(0=ถาวร)|name
    public static class Lic
    {
        // public key (P-256) เฉพาะ Jet Flash — คู่กับ JetFlash LicenseMaker (private key อยู่ที่ร้าน)
        private const string PubX = "0KF7bRMBwEpP+Z7CzORa1aLoMaZq0sO/AtdSkGgj6uU=";
        private const string PubY = "WvEXqUxoT6TOpJ5KA4FQbHhaEzgGu+mUu19NciEMjAA=";

        // รหัสเครื่อง (จาก MachineGuid ของ Windows) -> XXXX-XXXX-XXXX-XXXX
        public static string MachineKey()
        {
            string g = "";
            try
            {
                using (var bk = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                {
                    using (var k = bk.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                    {
                        if (k is not null)
                            g = Conversions.ToString(k.GetValue("MachineGuid", ""));
                    }
                }
            }
            catch
            {
            }
            if (string.IsNullOrEmpty(g))
                g = Environment.MachineName + Environment.UserName;
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes("JETFLASH|" + g));
                var hex = new StringBuilder();
                for (int i = 0; i <= 7; i++)
                    hex.Append(h[i].ToString("X2"));
                string s = hex.ToString();
                return s.Substring(0, 4) + "-" + s.Substring(4, 4) + "-" + s.Substring(8, 4) + "-" + s.Substring(12, 4);
            }
        }

        private static string AppDataDir()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash");
            Directory.CreateDirectory(d);
            return d;
        }
        public static string LicFile()
        {
            return Path.Combine(AppDataDir(), "license.dat");
        }
        private static string SeenFile()
        {
            return Path.Combine(AppDataDir(), "seen.dat");
        }

        private static byte[] B64UrlDecode(string s)
        {
            s = s.Replace("-", "+").Replace("_", "/");
            switch (s.Length % 4)
            {
                case 2:
                    s += "==";
                    break;
                case 3:
                    s += "=";
                    break;
            }
            return Convert.FromBase64String(s);
        }

        private static string StripWs(string s)
        {
            var sb = new StringBuilder();
            foreach (var ch in s)
            {
                if (!char.IsWhiteSpace(ch))
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        // ตรวจคีย์: คืน True ถ้าลายเซ็นผ่าน + ตรงเครื่อง + ยังไม่หมดอายุ (คืนวันหมดอายุ/ชื่อผ่าน ByRef)
        private static bool ParseKey(string key, ref DateTime expiry, ref string custName)
        {
            expiry = DateTime.MinValue;
            custName = "";
            try
            {
                key = StripWs(key);
                if (!key.StartsWith("JET1-"))
                    return false;
                key = key.Substring(5);
                string[] parts = key.Split('.');
                if (parts.Length != 2)
                    return false;
                byte[] payload = B64UrlDecode(parts[0]);
                byte[] sig = B64UrlDecode(parts[1]);
                var pr = new ECParameters();
                pr.Curve = ECCurve.NamedCurves.nistP256;
                pr.Q = new ECPoint();
                pr.Q.X = Convert.FromBase64String(PubX);
                pr.Q.Y = Convert.FromBase64String(PubY);
                using (var ec = ECDsa.Create())
                {
                    ec.ImportParameters(pr);
                    if (!ec.VerifyData(payload, sig, HashAlgorithmName.SHA256))
                        return false;
                }
                string[] f = Encoding.UTF8.GetString(payload).Split('|');
                if (f.Length < 4)
                    return false;
                if (f[1] != "Jet Flash")
                    return false;   // คีย์ต้องเป็นของโปรแกรม Jet Flash เท่านั้น
                if ((f[0] ?? "") != (MachineKey().Replace("-", "") ?? ""))
                    return false;
                if (f[2] != "0")
                    expiry = DateTime.ParseExact(f[2], "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
                custName = f[3];
                if (expiry != DateTime.MinValue)
                {
                    if (DateTime.Today > expiry)
                        return false;
                    if (ClockRolledBack())
                        return false;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        // กันย้อนวันที่เครื่องเพื่อใช้ต่อหลังหมดอายุ
        private static bool ClockRolledBack()
        {
            try
            {
                var today = DateTime.Today;
                string sf = SeenFile();
                if (File.Exists(sf))
                {
                    var last = DateTime.ParseExact(File.ReadAllText(sf).Trim(), "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
                    if (today < last.AddDays(-1))
                        return true;
                    if (today > last)
                        File.WriteAllText(sf, today.ToString("yyyyMMdd"));
                }
                else
                {
                    File.WriteAllText(sf, today.ToString("yyyyMMdd"));
                }
            }
            catch
            {
            }
            return false;
        }

        public static bool Validate(string key)
        {
            var e = default(DateTime);
            string c = "";
            return ParseKey(key, ref e, ref c);
        }

        // ตรวจแล้วบันทึกคีย์ลงเครื่อง (เปิดใช้งาน)
        public static bool Activate(string key)
        {
            if (!Validate(key))
                return false;
            try
            {
                File.WriteAllText(LicFile(), StripWs(key));
            }
            catch
            {
                return false;
            }
            return true;
        }

        public static void RemoveLicense()
        {
            try
            {
                if (File.Exists(LicFile()))
                    File.Delete(LicFile());
            }
            catch
            {
            }
        }

        public static bool IsLicensed()
        {
            try
            {
                if (!File.Exists(LicFile()))
                    return false;
                return Validate(File.ReadAllText(LicFile()).Trim());
            }
            catch
            {
                return false;
            }
        }

        // ข้อความสถานะ License ปัจจุบัน
        public static string LicenseExpiry()
        {
            try
            {
                if (!File.Exists(LicFile()))
                    return "โหมดทดลอง (ยังไม่เปิดใช้งาน)";
                var e = default(DateTime);
                string c = "";
                if (!ParseKey(File.ReadAllText(LicFile()).Trim(), ref e, ref c))
                    return "โหมดทดลอง (คีย์ไม่ถูกต้อง/หมดอายุ)";
                if (e == DateTime.MinValue)
                    return "ถาวร" + (string.IsNullOrEmpty(c) ? "" : " · " + c);
                int days = (int)Math.Round(Math.Floor((e - DateTime.Today).TotalDays));
                return "ถึง " + e.ToString("dd/MM/yyyy") + " (เหลือ " + days + " วัน)";
            }
            catch
            {
                return "-";
            }
        }
    }


    // ===================== ค่าตั้งค่าร้าน (บันทึกลงไฟล์) =====================
    public static class Config
    {
        private readonly static string cfgPath = Path.Combine(Application.StartupPath, "jetflash.cfg");
        private static Dictionary<string, string> data = new Dictionary<string, string>();
        public static void Load()
        {
            data.Clear();
            try
            {
                if (File.Exists(cfgPath))
                {
                    foreach (var ln in File.ReadAllLines(cfgPath))
                    {
                        int i = ln.IndexOf('=');
                        if (i > 0)
                            data[ln.Substring(0, i).Trim()] = ln.Substring(i + 1);
                    }
                }
            }
            catch
            {
            }
        }
        public static string GetVal(string key, string def)
        {
            return data.ContainsKey(key) ? data[key] : def;
        }
        public static void SetVal(string key, string val)
        {
            data[key] = val;
        }
        public static void Save()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var kv in data)
                    sb.AppendLine(kv.Key + "=" + kv.Value);
                File.WriteAllText(cfgPath, sb.ToString());
            }
            catch
            {
            }
        }
    }


    // ===================== หน้าต่าง License (จัดการ/เปิดใช้งาน) =====================
    public class LicenseForm : Form
    {
        private TextBox txtKey;
        private Label lblStat;
        public LicenseForm()
        {
            Text = "Jet Flash — License";
            Size = new Size(560, 420);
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
            lt.Text = "License";
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            lt.Left = 20;
            lt.Top = 14;
            lt.Width = 500;
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);

            var l1 = new Label();
            l1.ForeColor = Color.FromArgb(150, 185, 220);
            l1.Text = "1) ส่ง \"รหัสเครื่อง\" นี้ให้ร้าน (เปรียว จูนเนอร์)   2) ร้านออกคีย์ให้เฉพาะเครื่องนี้";
            l1.Left = 20;
            l1.Top = 52;
            l1.Width = 520;
            l1.BackColor = Color.Transparent;
            Controls.Add(l1);

            var idBox = new TextBox();
            idBox.Text = Lic.MachineKey();
            idBox.ReadOnly = true;
            idBox.Left = 20;
            idBox.Top = 78;
            idBox.Width = 400;
            idBox.Font = new Font("Consolas", 15f, FontStyle.Bold);
            idBox.BackColor = Color.FromArgb(10, 16, 30);
            idBox.ForeColor = Color.FromArgb(14, 200, 230);
            idBox.BorderStyle = BorderStyle.FixedSingle;
            idBox.TextAlign = HorizontalAlignment.Center;
            Controls.Add(idBox);
            var bCopy = new Button();
            bCopy.Text = "คัดลอกรหัสเครื่อง";
            bCopy.SetBounds(428, 78, 110, 32);
            bCopy.FlatStyle = FlatStyle.Flat;
            bCopy.FlatAppearance.BorderSize = 0;
            bCopy.BackColor = Color.FromArgb(44, 72, 120);
            bCopy.ForeColor = Color.White;
            Controls.Add(bCopy);
            bCopy.Click += (se, ev) =>
            {
                try
                {
                    Clipboard.SetText(idBox.Text);
                }
                catch
                {
                }
            };

            var l3 = new Label();
            l3.ForeColor = Color.White;
            l3.Text = "3) วางคีย์ที่ร้านส่งให้ แล้วกด \"เปิดใช้งาน\"";
            l3.Left = 20;
            l3.Top = 124;
            l3.Width = 520;
            l3.BackColor = Color.Transparent;
            Controls.Add(l3);
            txtKey = new TextBox();
            txtKey.Multiline = true;
            txtKey.ScrollBars = ScrollBars.Vertical;
            txtKey.Left = 20;
            txtKey.Top = 148;
            txtKey.Width = 518;
            txtKey.Height = 110;
            txtKey.BackColor = Color.FromArgb(10, 16, 30);
            txtKey.ForeColor = Color.FromArgb(200, 225, 255);
            txtKey.BorderStyle = BorderStyle.FixedSingle;
            txtKey.Font = new Font("Consolas", 10f);
            Controls.Add(txtKey);

            var bPaste = new Button();
            bPaste.Text = "วางคีย์";
            bPaste.SetBounds(20, 268, 110, 36);
            bPaste.FlatStyle = FlatStyle.Flat;
            bPaste.FlatAppearance.BorderSize = 0;
            bPaste.BackColor = Color.FromArgb(60, 70, 100);
            bPaste.ForeColor = Color.White;
            Controls.Add(bPaste);
            bPaste.Click += (se, ev) =>
            {
                try
                {
                    if (Clipboard.ContainsText())
                        txtKey.Text = Clipboard.GetText();
                }
                catch
                {
                }
            };
            var bGo = new Button();
            bGo.Text = "เปิดใช้งาน";
            bGo.SetBounds(140, 268, 160, 36);
            bGo.FlatStyle = FlatStyle.Flat;
            bGo.FlatAppearance.BorderSize = 0;
            bGo.BackColor = Color.FromArgb(30, 111, 224);
            bGo.ForeColor = Color.White;
            bGo.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            Controls.Add(bGo);
            bGo.Click += OnActivate;
            var bClose = new Button();
            bClose.Text = "ปิด";
            bClose.SetBounds(428, 268, 110, 36);
            bClose.FlatStyle = FlatStyle.Flat;
            bClose.FlatAppearance.BorderSize = 0;
            bClose.BackColor = Color.FromArgb(44, 52, 72);
            bClose.ForeColor = Color.White;
            Controls.Add(bClose);
            bClose.Click += (se, ev) => Close();

            lblStat = new Label();
            lblStat.Left = 20;
            lblStat.Top = 318;
            lblStat.Width = 518;
            lblStat.Height = 48;
            lblStat.BackColor = Color.Transparent;
            lblStat.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            Controls.Add(lblStat);
            RefreshStat();
        }

        private void RefreshStat()
        {
            if (Lic.IsLicensed())
            {
                lblStat.ForeColor = Color.FromArgb(120, 230, 160);
                lblStat.Text = "สถานะ: เปิดใช้งานแล้ว · " + Lic.LicenseExpiry();
            }
            else
            {
                lblStat.ForeColor = Color.FromArgb(230, 180, 80);
                lblStat.Text = "สถานะ: โหมดทดลอง (ดูด/อัดไฟล์ถูกล็อก)";
            }
        }

        private void OnActivate(object s, EventArgs e)
        {
            if (Lic.Activate(txtKey.Text))
            {
                JfMsg.Show("เปิดใช้งานสำเร็จ" + Constants.vbCrLf + Lic.LicenseExpiry(), "License", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshStat();
            }
            else
            {
                JfMsg.Show("คีย์ไม่ถูกต้อง / ไม่ใช่ของเครื่องนี้ / หมดอายุ", "License", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // ===================== หน้าหลัก =====================
    // ===================== Flash Profile (ค่าดูด/อัดแยกตามรุ่น — ร้านกำหนดเองจากข้อมูลจริง) =====================
    public class FlashRegion
    {
        public uint Addr;
        public uint Size;
        public uint FileOff;
    }

    public class FlashProfile
    {
        public string Name = "";
        public string FilePath = "";
        public List<string> Models = new List<string>();
        public string Bus = "CAN";            // CAN | KLINE
        public uint Baud = 500000U;
        public uint TxId = 0x7E0U;
        public uint RxId = 0x7E8U;
        public bool Can29 = false;
        public string Dialect = "UDS";        // UDS | KWP
        public byte ReadSession = 0x3;
        public byte ProgSession = 0x2;
        public byte SecLevel = 0x1;           // 0 = ไม่ต้องปลดล็อก
        public bool ReadNeedsSec = true;
        public string SeedKeyDll = "";
        public string SeedKeyConv = "cdecl";
        public string SeedKeyOpt = "";
        public string ReadMethod = "35";      // 35 = RequestUpload, 23 = ReadMemoryByAddress
        public int ReadBlock = 0;
        public byte Alfid = 0x44;
        public byte Dfi = 0x0;
        public List<FlashRegion> Regions = new List<FlashRegion>();
        public int EraseRoutine = 0;
        public bool EraseWithRange = true;
        public string EraseRaw = "";
        public int CheckRoutine = 0;
        public string CheckRaw = "";
        public int LockRoutine = 0;
        public bool PreProg = true;
        public bool ResetAfter = true;
        public bool VerifyAfterWrite = true;
        public long FileSize = 0L;
        public int SwDid = 0xF188;
        public double MinVolt = 12.5d;
        public bool Ready = false;
        public List<string> ParseErrors = new List<string>();

        public bool IsCan
        {
            get
            {
                return Bus.ToUpper() != "KLINE";
            }
        }
        public bool IsKwp
        {
            get
            {
                return Dialect.ToUpper() == "KWP";
            }
        }
        // ขนาดไฟล์ภาพรวม = ตำแหน่งท้ายสุดของทุก region ในไฟล์
        public long ImageSize
        {
            get
            {
                long m = 0L;
                foreach (var r in Regions)
                    m = Math.Max(m, r.FileOff + (long)r.Size);
                return m;
            }
        }

        private static bool HexVal(string t, ref uint v)
        {
            t = t.Trim().Replace("0x", "").Replace("0X", "").Replace(" ", "").Replace("_", "");
            if (string.IsNullOrEmpty(t))
                return false;
            return uint.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out v);
        }
        private static bool YesNo(string t)
        {
            string x = t.Trim().ToLower();
            return x == "1" || x == "yes" || x == "true" || x == "on" || x == "y";
        }

        public static FlashProfile Load(string path)
        {
            var p = new FlashProfile();
            p.FilePath = path;
            p.Name = Path.GetFileNameWithoutExtension(path);
            uint nextOff = 0U;
            int ln = 0;
            var u = default(uint);
            var a = default(uint);
            var s = default(uint);
            var o = default(uint);
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                ln += 1;
                string line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith(";"))
                    continue;
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    p.ParseErrors.Add("บรรทัด " + ln + ": ไม่มี '='");
                    continue;
                }
                string k = line.Substring(0, eq).Trim().ToLower();
                string v = line.Substring(eq + 1).Trim();
                int hc = v.IndexOf(" #");
                if (hc >= 0)
                    v = v.Substring(0, hc).Trim();
                if (v.StartsWith("#"))
                    v = "";
                if (string.IsNullOrEmpty(v))
                    continue;
                try
                {
                    switch (k ?? "")
                    {
                        case "name":
                            p.Name = v;
                            break;
                        case "models":
                            foreach (var m in v.Split('|'))
                            {
                                if (!string.IsNullOrEmpty(m.Trim()))
                                    p.Models.Add(m.Trim());
                            }

                            break;
                        case "bus":
                            p.Bus = v.ToUpper();
                            break;
                        case "baud":
                            p.Baud = Conversions.ToUInteger(v);
                            break;
                        case "txid":
                            if (HexVal(v, ref u))
                                p.TxId = u;
                            else
                                p.ParseErrors.Add("TxId ไม่ใช่ hex");
                            break;
                        case "rxid":
                            if (HexVal(v, ref u))
                                p.RxId = u;
                            else
                                p.ParseErrors.Add("RxId ไม่ใช่ hex");
                            break;
                        case "can29":
                            p.Can29 = YesNo(v);
                            break;
                        case "dialect":
                            p.Dialect = v.ToUpper();
                            break;
                        case "readsession":
                            if (HexVal(v, ref u))
                                p.ReadSession = (byte)(u & 0xFFL);
                            break;
                        case "progsession":
                            if (HexVal(v, ref u))
                                p.ProgSession = (byte)(u & 0xFFL);
                            break;
                        case "seclevel":
                            if (HexVal(v, ref u))
                                p.SecLevel = (byte)(u & 0xFFL);
                            break;
                        case "readneedssec":
                            p.ReadNeedsSec = YesNo(v);
                            break;
                        case "seedkeydll":
                            p.SeedKeyDll = v;
                            break;
                        case "seedkeyconv":
                            p.SeedKeyConv = v.ToLower();
                            break;
                        case "seedkeyoption":
                            p.SeedKeyOpt = v;
                            break;
                        case "readmethod":
                            p.ReadMethod = v;
                            break;
                        case "readblock":
                            if (HexVal(v, ref u))
                                p.ReadBlock = (int)u;
                            break;
                        case "alfid":
                            if (HexVal(v, ref u))
                                p.Alfid = (byte)(u & 0xFFL);
                            break;
                        case "dfi":
                            if (HexVal(v, ref u))
                                p.Dfi = (byte)(u & 0xFFL);
                            break;
                        case "region":
                            {
                                string[] f = v.Split(',');
                                var r = new FlashRegion();
                                if (f.Length < 2 || !HexVal(f[0], ref a) || !HexVal(f[1], ref s) || s == 0L)
                                {
                                    p.ParseErrors.Add("บรรทัด " + ln + ": Region ต้องเป็น addr,size[,fileOffset] (hex)");
                                    continue;
                                }
                                r.Addr = a;
                                r.Size = s;
                                if (f.Length >= 3 && HexVal(f[2], ref o))
                                    r.FileOff = o;
                                else
                                    r.FileOff = nextOff;
                                nextOff = r.FileOff + r.Size;
                                p.Regions.Add(r);
                                break;
                            }
                        case "eraseroutine":
                            if (HexVal(v, ref u))
                                p.EraseRoutine = (int)u;
                            break;
                        case "erasewithrange":
                            p.EraseWithRange = YesNo(v);
                            break;
                        case "eraseraw":
                            p.EraseRaw = v;
                            break;
                        case "checkroutine":
                            if (HexVal(v, ref u))
                                p.CheckRoutine = (int)u;
                            break;
                        case "checkraw":
                            p.CheckRaw = v;
                            break;
                        case "lockroutine":
                            if (HexVal(v, ref u))
                                p.LockRoutine = (int)u;
                            break;
                        case "preprog":
                            p.PreProg = YesNo(v);
                            break;
                        case "resetafter":
                            p.ResetAfter = YesNo(v);
                            break;
                        case "verifyafterwrite":
                            p.VerifyAfterWrite = YesNo(v);
                            break;
                        case "filesize":
                            if (HexVal(v, ref u))
                                p.FileSize = u;
                            break;
                        case "swdid":
                            if (HexVal(v, ref u))
                                p.SwDid = (int)u;
                            break;
                        case "minvolt":
                            p.MinVolt = double.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                            break;
                        case "ready":
                            p.Ready = YesNo(v);
                            break;
                        default:
                            p.ParseErrors.Add("บรรทัด " + ln + ": ไม่รู้จักคีย์ '" + k + "'");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    p.ParseErrors.Add("บรรทัด " + ln + ": " + ex.Message);
                }
            }
            return p;
        }

        // รายการที่ขาด: errors = ห้ามทำงาน, warns = เตือน
        public void Check(bool forWrite, List<string> errors, List<string> warns)
        {
            errors.AddRange(ParseErrors);
            if (!Ready)
                errors.Add("ยังไม่ได้ยืนยันโปรไฟล์ (Ready=1) — ตรวจทุกค่ากับข้อมูลจริงของกล่องก่อน");
            if (Regions.Count == 0)
                errors.Add("ยังไม่มี Region (address,size ของหน่วยความจำ)");
            int na = Alfid & 0xF;
            int ns = Alfid >> 4 & 0xF;
            if (!IsKwp && (na < 1 || na > 4 || ns < 1 || ns > 4))
                errors.Add("ALFID ผิด (แต่ละหลักต้อง 1-4 เช่น 44)");
            if (ReadMethod != "35" && ReadMethod != "23")
                errors.Add("ReadMethod ต้องเป็น 35 หรือ 23");
            if (ReadMethod == "23" && ReadBlock <= 0)
                errors.Add("ReadMethod=23 ต้องกำหนด ReadBlock (bytes ต่อครั้ง)");
            if (Bus != "CAN" && Bus != "KLINE")
                errors.Add("Bus ต้องเป็น CAN หรือ KLINE");
            if (SecLevel != 0)
            {
                if (string.IsNullOrEmpty(SeedKeyDll))
                {
                    warns.Add("ไม่มี Seed/Key DLL — ใช้ได้เฉพาะกล่องที่ไม่ล็อก (seed = 0)");
                }
                else if (!File.Exists(SeedKeyPath()))
                {
                    errors.Add("หาไฟล์ Seed/Key DLL ไม่เจอ: " + SeedKeyPath());
                }
            }
            if (forWrite)
            {
                if (EraseRoutine == 0 && string.IsNullOrEmpty(EraseRaw))
                    warns.Add("ไม่ได้ตั้งคำสั่ง erase — กล่องส่วนใหญ่ต้องลบก่อนเขียน");
                if (FileSize == 0L)
                    warns.Add("ไม่ได้ตั้ง FileSize — ใช้ขนาดจาก Region (" + ImageSize.ToString("N0") + " bytes)");
                if (!VerifyAfterWrite)
                    warns.Add("ปิดการอ่านกลับเทียบหลังอัด (VerifyAfterWrite=0)");
            }
        }

        public string SeedKeyPath()
        {
            if (string.IsNullOrEmpty(SeedKeyDll))
                return "";
            if (Path.IsPathRooted(SeedKeyDll))
                return SeedKeyDll;
            string baseDir = !string.IsNullOrEmpty(FilePath) ? Path.GetDirectoryName(FilePath) : FlashProfiles.UserDir();
            return Path.Combine(baseDir, SeedKeyDll);
        }

        public bool MatchesModel(string label)
        {
            foreach (var m in Models)
            {
                if (string.Equals(m, label, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

    public static class FlashProfiles
    {
        public static string UserDir()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash", "profiles");
            try
            {
                Directory.CreateDirectory(d);
            }
            catch
            {
            }
            return d;
        }
        public static List<FlashProfile> LoadAll()
        {
            var list = new List<FlashProfile>();
            var dirs = new List<string>() { UserDir(), Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "profiles") };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d))
                    continue;
                foreach (var f in Directory.GetFiles(d, "*.jfp"))
                {
                    if (!seen.Add(Path.GetFileName(f)))
                        continue;
                    try
                    {
                        list.Add(FlashProfile.Load(f));
                    }
                    catch
                    {
                    }
                }
            }
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return list;
        }

        public static string SafeFileName(string s)
        {
            var sb = new StringBuilder();
            foreach (var c in s)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.')
                    sb.Append(c);
                else
                    sb.Append('_');
            }
            string r = sb.ToString().Trim('_');
            while (r.Contains("__"))
                r = r.Replace("__", "_");
            return string.IsNullOrEmpty(r) ? "profile" : r;
        }

        // แม่แบบโปรไฟล์ — ทุกค่าที่เป็นข้อมูลของกล่องเว้นว่างไว้ ต้องใส่จากข้อมูลจริงเท่านั้น
        public static string Template(string name, string model, bool isCan)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# ===== Jet Flash — Flash Profile =====");
            sb.AppendLine("# ใส่ค่าจากข้อมูลจริงของกล่องรุ่นนี้เท่านั้น (เอกสารผู้ผลิต/เครื่องมือที่มีลิขสิทธิ์) — ห้ามเดา");
            sb.AppendLine("# ค่าตัวเลขเป็น hex ทั้งหมด (ยกเว้น Baud และ MinVolt)");
            sb.AppendLine("Name=" + name);
            sb.AppendLine("Models=" + model + "        # หลายรุ่นคั่นด้วย |");
            sb.AppendLine();
            sb.AppendLine("# --- การสื่อสาร ---");
            sb.AppendLine("Bus=" + (isCan ? "CAN" : "KLINE") + "            # CAN | KLINE");
            sb.AppendLine("Baud=" + (isCan ? "500000" : "10400"));
            sb.AppendLine("TxId=7E0             # CAN ID ที่ส่งไปกล่อง");
            sb.AppendLine("RxId=7E8             # CAN ID ที่กล่องตอบ");
            sb.AppendLine("Can29=0              # 1 = CAN ID 29 บิต");
            sb.AppendLine("Dialect=UDS          # UDS (ISO 14229) | KWP (KWP2000)");
            sb.AppendLine();
            sb.AppendLine("# --- session / ปลดล็อก ---");
            sb.AppendLine("ReadSession=03       # UDS 03 = extended · KWP มักใช้ 86 หรือ 85");
            sb.AppendLine("ProgSession=02       # UDS 02 = programming · KWP มักใช้ 85");
            sb.AppendLine("SecLevel=01          # ระดับ 27 xx (0 = ไม่ต้องปลดล็อก)");
            sb.AppendLine("ReadNeedsSec=1");
            sb.AppendLine("SeedKeyDll=          # ไฟล์ DLL มาตรฐาน GenerateKeyEx (วางในโฟลเดอร์ profiles หรือใส่ path เต็ม)");
            sb.AppendLine("SeedKeyConv=cdecl    # cdecl | stdcall");
            sb.AppendLine("SeedKeyOption=       # ค่า variant ที่ส่งให้ DLL (ถ้ามี)");
            sb.AppendLine();
            sb.AppendLine("# --- หน่วยความจำ ---");
            sb.AppendLine("ReadMethod=35        # 35 = RequestUpload · 23 = ReadMemoryByAddress");
            sb.AppendLine("ReadBlock=           # ใช้กับ 23: จำนวน bytes ต่อครั้ง (hex)");
            sb.AppendLine("ALFID=44             # UDS: หลักซ้าย = ไบต์ของ size, หลักขวา = ไบต์ของ address");
            sb.AppendLine("DFI=00               # 00 = ไม่บีบอัด/ไม่เข้ารหัส");
            sb.AppendLine("# Region=address,size[,fileOffset]   (ใส่ได้หลายบรรทัด · ไม่ใส่ fileOffset = ต่อท้ายกันในไฟล์)");
            sb.AppendLine("# Region=");
            sb.AppendLine("FileSize=            # ขนาดไฟล์ที่ถูกต้อง (hex) — กันอัดไฟล์ผิดรุ่น");
            sb.AppendLine();
            sb.AppendLine("# --- ขั้นตอนเขียน ---");
            sb.AppendLine("PreProg=1            # 85 02 + 28 03 01 ก่อนเข้า programming");
            sb.AppendLine("EraseRoutine=        # UDS RoutineControl id (เช่นจากเอกสาร) · ว่าง = ไม่ใช้");
            sb.AppendLine("EraseWithRange=1     # ต่อท้าย ALFID+address+size ของแต่ละ region");
            sb.AppendLine("EraseRaw=            # หรือคำสั่งดิบ hex เช่น 31 01 xx xx {ALFID} {ADDR} {SIZE}");
            sb.AppendLine("CheckRoutine=        # routine ตรวจหลังเขียน · ว่าง = ข้าม");
            sb.AppendLine("CheckRaw=");
            sb.AppendLine("LockRoutine=         # routine ล็อคการอ่าน (ถ้ามี)");
            sb.AppendLine("ResetAfter=1");
            sb.AppendLine("VerifyAfterWrite=1   # อ่านกลับมาเทียบหลังอัด");
            sb.AppendLine();
            sb.AppendLine("# --- ความปลอดภัย ---");
            sb.AppendLine("SwDid=F188           # DID ของ Software Number ที่ใช้เทียบกับไฟล์");
            sb.AppendLine("MinVolt=12.5");
            sb.AppendLine("Ready=0              # ตั้งเป็น 1 หลังตรวจทุกค่ากับข้อมูลจริงแล้วเท่านั้น");
            return sb.ToString();
        }
    }

    // ===================== Seed/Key DLL (มาตรฐาน GenerateKeyEx) =====================
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int dGenKeyExC([In] byte[] seed, uint seedLen, uint secLevel, [MarshalAs(UnmanagedType.LPStr)] string opt, [In] byte[] key, uint maxKeyLen, ref uint actualLen);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate int dGenKeyExS([In] byte[] seed, uint seedLen, uint secLevel, [MarshalAs(UnmanagedType.LPStr)] string opt, [In] byte[] key, uint maxKeyLen, ref uint actualLen);

    public static class SeedKey
    {
        // คืน key หรือ Nothing (err บอกเหตุผล)
        public static byte[] Compute(string dllPath, string conv, byte[] seed, byte level, string opt, ref string err)
        {
            err = "";
            if (!File.Exists(dllPath))
            {
                err = "ไม่พบไฟล์ " + dllPath;
                return null;
            }
            var h = Native.LoadLibrary(dllPath);
            if (h == IntPtr.Zero)
            {
                err = "โหลด DLL ไม่ได้ (โปรแกรมนี้เป็น " + (Environment.Is64BitProcess ? "64" : "32") + "-bit — DLL ต้องตรงกัน)";
                return null;
            }
            try
            {
                var fp = Native.GetProcAddress(h, "GenerateKeyEx");
                if (fp == IntPtr.Zero)
                {
                    err = "DLL ไม่มีฟังก์ชัน GenerateKeyEx";
                    return null;
                }
                var key = new byte[64];
                uint n = 0U;
                int r;
                if (conv == "stdcall")
                {
                    dGenKeyExS f = (dGenKeyExS)Marshal.GetDelegateForFunctionPointer(fp, typeof(dGenKeyExS));
                    r = f(seed, (uint)seed.Length, level, opt ?? "", key, (uint)key.Length, ref n);
                }
                else
                {
                    dGenKeyExC f = (dGenKeyExC)Marshal.GetDelegateForFunctionPointer(fp, typeof(dGenKeyExC));
                    r = f(seed, (uint)seed.Length, level, opt ?? "", key, (uint)key.Length, ref n);
                }
                if (r != 0)
                {
                    err = "DLL คืนค่าผิดพลาด (" + r + ")";
                    return null;
                }
                if (n == 0L || n > key.Length)
                {
                    err = "DLL คืนความยาว key ผิด (" + n + ")";
                    return null;
                }
                var outKey = new byte[((int)n)];
                Array.Copy(key, outKey, (int)n);
                return outKey;
            }
            catch (Exception ex)
            {
                err = "เรียก DLL ผิดพลาด: " + ex.Message;
                return null;
            }
            finally
            {
                Native.FreeLibrary(h);
            }
        }
    }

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
                chk.Text = "บันทึกแล้ว: " + path + Constants.vbCrLf + chk.Text;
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
            var lines = new List<string>(txt.Text.Replace(Constants.vbCrLf, Constants.vbLf).Split(Conversions.ToChar(Constants.vbLf)));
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
            txt.Text = string.Join(Constants.vbCrLf, lines);
            OnCheck(null, null);
        }
    }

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

    public class MainForm : Form
    {
        private J2534Device dev;
        private ComboBox cboIface;
        private ComboBox cboBrand;
        private ComboBox cboModel;
        private Panel pnlLeft;
        private Panel[] pages;
        private readonly List<Label> tabLbls = new List<Label>();
        private static readonly string UiFont = PickUiFont();
        private Label lblEcuType;
        private Label lblConn;
        private TextBox dtcBox;
        private readonly Dictionary<string, List<ModuleCfg>> catalog = new Dictionary<string, List<ModuleCfg>>();
        private Label lblV;
        private Timer vtmr;
        private Timer utmr;
        private List<KeyValuePair<string, string>> ifaceList;
        private TextBox con;
        private Label lblStatus;
        private Panel pbar;
        private int progVal = 0;
        private string progLabel = "พร้อม";
        private float uiScale = 1.0f;
        private Size origSize;
        private readonly Dictionary<Control, Rectangle> origBounds = new Dictionary<Control, Rectangle>();
        private readonly Dictionary<Control, float> origFont = new Dictionary<Control, float>();
        private Label lblLic;
        private ModuleCfg curMod;
        private FlashProfile curProf;
        private FlashProfile connProf;
        private List<FlashProfile> profList = new List<FlashProfile>();
        private ComboBox cboProf;
        private Label lblProfState;
        private byte[] fileBuf;
        private string fileName = "";
        private Button btnMin, btnMax, btnClose;   // ปุ่มหัวหน้าต่าง UI เอง

        private class BtnState
        {
            public string Text;
            public Color Base;
            public bool Hover;
        }

        public MainForm()
        {
            Text = AppInfo.APP_NAME + "  V" + AppInfo.VERSION;
            Size = new Size(980, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(8, 13, 26);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            ResizeRedraw = true;
            MinimumSize = new Size(900, 580);
            FormBorderStyle = FormBorderStyle.None;          // ใช้หัวหน้าต่าง UI ของเราเอง
            try
            {
                Icon = LogoRes.AppIcon();
            }
            catch
            {
            }

            // ----- ปุ่มหัวหน้าต่าง (ย่อ/ขยาย/ปิด) มุมบนขวา -----
            btnMin = MakeCapBtn("0", Color.FromArgb(40, 70, 120));
            btnMin.Click += (se, ev) => WindowState = FormWindowState.Minimized;
            btnMax = MakeCapBtn("1", Color.FromArgb(40, 70, 120));
            btnMax.Click += OnToggleMax;
            btnClose = MakeCapBtn("r", Color.FromArgb(200, 55, 55));
            btnClose.Click += (se, ev) => Close();
            Controls.Add(btnMin);
            Controls.Add(btnMax);
            Controls.Add(btnClose);
            PositionCaption();

            dev = new J2534Device();
            Config.Load();

            // ===== แผงซ้าย: การเชื่อมต่อ + DTC =====
            pnlLeft = new Panel();
            pnlLeft.SetBounds(14, 72, 300, ClientSize.Height - 72 - 50);
            pnlLeft.BackColor = Color.FromArgb(14, 22, 40);
            pnlLeft.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            pnlLeft.Paint += (se, pe) =>
            {
                using (var pen = new Pen(Color.FromArgb(48, 84, 148)))
                {
                    pe.Graphics.DrawRectangle(pen, 0, 0, pnlLeft.Width - 1, pnlLeft.Height - 1);
                }
                using (var pen = new Pen(Color.FromArgb(45, 140, 255), 2f))
                {
                    pe.Graphics.DrawLine(pen, 1, 1, pnlLeft.Width - 2, 1);
                }
            };
            Controls.Add(pnlLeft);

            CapLbl(pnlLeft, "การเชื่อมต่อ", 12, 10, Color.FromArgb(120, 200, 255));
            SubLbl(pnlLeft, "ยี่ห้อรถ", 12, 38);
            cboBrand = ThemeCombo(pnlLeft, 12, 58, 276);
            cboBrand.SelectedIndexChanged += OnBrandChanged;
            SubLbl(pnlLeft, "รุ่นรถ", 12, 92);
            cboModel = ThemeCombo(pnlLeft, 12, 112, 276);
            cboModel.SelectedIndexChanged += OnModelChanged;
            SubLbl(pnlLeft, "โปรไฟล์แฟลช (ดูด/อัด)", 12, 146);
            cboProf = ThemeCombo(pnlLeft, 12, 166, 188);
            cboProf.SelectedIndexChanged += OnProfChanged;
            NiceBtnIn(pnlLeft, "แก้ไข", 206, 163, 80, OnEditProfile, Color.FromArgb(44, 72, 120));
            lblProfState = SubLbl(pnlLeft, "", 12, 198);
            lblProfState.Width = 276;
            SubLbl(pnlLeft, "อุปกรณ์ (J2534)", 12, 226);
            cboIface = ThemeCombo(pnlLeft, 12, 246, 188);
            NiceBtnIn(pnlLeft, "รีเฟรช", 206, 243, 80, OnRefresh, Color.FromArgb(44, 72, 120));
            NiceBtnIn(pnlLeft, "เชื่อมต่อ", 12, 286, 134, OnConnect, Color.FromArgb(30, 111, 224));
            NiceBtnIn(pnlLeft, "ตัดการเชื่อมต่อ", 152, 286, 134, OnDisconnect, Color.FromArgb(64, 80, 116));
            lblConn = SubLbl(pnlLeft, "สถานะ: ยังไม่ได้เชื่อมต่อ", 12, 330);
            lblConn.Width = 276;
            lblV = new Label();
            lblV.Text = "โวลต์  --.- V";
            lblV.ForeColor = Color.FromArgb(120, 230, 160);
            lblV.Font = new Font(UiFont, 14f, FontStyle.Bold);
            lblV.SetBounds(12, 352, 276, 28);
            lblV.BackColor = Color.Transparent;
            pnlLeft.Controls.Add(lblV);

            CapLbl(pnlLeft, "รหัสข้อผิดพลาด (DTC)", 12, 392, Color.FromArgb(230, 170, 70));
            NiceBtnIn(pnlLeft, "อ่าน DTC", 12, 418, 134, OnReadDtc, Color.FromArgb(14, 155, 214));
            NiceBtnIn(pnlLeft, "ลบ DTC", 152, 418, 134, OnClearDtc, Color.FromArgb(64, 80, 116));
            SubLbl(pnlLeft, "ผลลัพธ์ DTC/การทำงาน แสดงที่ log ด้านขวา", 12, 460).Width = 276;

            // ===== แท็บขวา =====
            var tabHost = new Panel();
            tabHost.SetBounds(328, 72, ClientSize.Width - 328 - 14, ClientSize.Height - 72 - 50);
            tabHost.BackColor = Color.FromArgb(12, 19, 36);
            tabHost.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(tabHost);
            tabHost.Paint += (se, pe) =>
            {
                using (var pen = new Pen(Color.FromArgb(48, 84, 148)))
                {
                    pe.Graphics.DrawRectangle(pen, 0, 0, tabHost.Width - 1, tabHost.Height - 1);
                    pe.Graphics.DrawLine(pen, 0, 44, tabHost.Width, 44);
                }
                using (var pen = new Pen(Color.FromArgb(45, 140, 255), 2f))
                {
                    pe.Graphics.DrawLine(pen, 1, 1, tabHost.Width - 2, 1);
                }
            };
            var tFlash = new Panel();
            tFlash.SetBounds(1, 45, tabHost.Width - 2, tabHost.Height - 46);
            tFlash.BackColor = Color.FromArgb(12, 19, 36);
            tFlash.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabHost.Controls.Add(tFlash);
            var tLive = new Panel();
            tLive.SetBounds(1, 45, tabHost.Width - 2, tabHost.Height - 46);
            tLive.BackColor = Color.FromArgb(12, 19, 36);
            tLive.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabHost.Controls.Add(tLive);
            pages = new Panel[] { tFlash, tLive };
            MkTab(tabHost, "อ่าน / เขียน Flash ECU", 0, 10, 200);
            MkTab(tabHost, "ข้อมูลสด / DTC", 1, 216, 160);
            SelectTab(0);

            lblEcuType = new Label();
            lblEcuType.Text = "ประเภท ECU: (เลือกยี่ห้อ/รุ่น)";
            lblEcuType.ForeColor = Color.White;
            lblEcuType.Font = new Font(UiFont, 11.5f, FontStyle.Bold);
            lblEcuType.SetBounds(14, 10, 620, 28);
            lblEcuType.BackColor = Color.Transparent;
            lblEcuType.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            tFlash.Controls.Add(lblEcuType);
            NiceBtnIn(tFlash, "เช็ค Identity ECU", 14, 44, 160, OnEcuInfo, Color.FromArgb(14, 155, 214));
            NiceBtnIn(tFlash, "ดูดไฟล์", 182, 44, 120, OnReadFlash, Color.FromArgb(44, 62, 100));
            NiceBtnIn(tFlash, "อัดไฟล์", 310, 44, 120, OnWriteFlash, Color.FromArgb(150, 62, 62));
            NiceBtnIn(tFlash, "เปิดไฟล์", 14, 86, 108, OnOpenFile, Color.FromArgb(44, 72, 120));
            NiceBtnIn(tFlash, "บันทึกไฟล์", 130, 86, 108, OnSaveFile, Color.FromArgb(44, 72, 120));
            NiceBtnIn(tFlash, "ข้อมูลไฟล์", 246, 86, 108, OnFileInfo, Color.FromArgb(44, 72, 120));
            NiceBtnIn(tFlash, "ซ่อม Checksum", 362, 86, 130, OnFixChecksum, Color.FromArgb(44, 72, 120));
            pbar = new Panel();
            pbar.SetBounds(14, 130, tFlash.Width - 28, 24);
            pbar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pbar.Paint += PaintProg;
            tFlash.Controls.Add(pbar);
            con = new TextBox();
            con.Multiline = true;
            con.ScrollBars = ScrollBars.Both;
            con.WordWrap = false;
            con.Font = new Font(UiFont, 9.5f);
            con.BackColor = Color.FromArgb(10, 16, 30);
            con.ForeColor = Color.FromArgb(200, 225, 255);
            con.BorderStyle = BorderStyle.FixedSingle;
            con.SetBounds(14, 162, tFlash.Width - 28, tFlash.Height - 162 - 12);
            con.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tFlash.Controls.Add(con);

            NiceBtnIn(tLive, "ค่าสด (Live)", 14, 16, 150, OnLive, Color.FromArgb(20, 140, 120));
            NiceBtnIn(tLive, "ประวัติ", 172, 16, 120, OnHistory, Color.FromArgb(44, 72, 120));
            SubLbl(tLive, "กด 'ค่าสด' เพื่อดูค่าเรียลไทม์จากกล่อง · รหัส DTC ดูที่แผงซ้าย", 16, 60).Width = 580;

            // ===== แถบล่าง =====
            lblStatus = new Label();
            lblStatus.SetBounds(20, ClientSize.Height - 40, 420, 24);
            lblStatus.ForeColor = Color.FromArgb(150, 185, 220);
            lblStatus.BackColor = Color.Transparent;
            lblStatus.Font = new Font(UiFont, 9f);
            lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(lblStatus);
            lblLic = new Label();
            lblLic.SetBounds(ClientSize.Width - 560, ClientSize.Height - 42, 270, 26);
            lblLic.ForeColor = Color.FromArgb(120, 230, 160);
            lblLic.BackColor = Color.Transparent;
            lblLic.Font = new Font(UiFont, 9f, FontStyle.Bold);
            lblLic.TextAlign = ContentAlignment.MiddleRight;
            lblLic.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            Controls.Add(lblLic);
            var bUpd = NiceButton("ตรวจอัปเดต", ClientSize.Width - 278, ClientSize.Height - 44, 128, OnCheckUpdate, Color.FromArgb(44, 72, 120));
            bUpd.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            var bSet = NiceButton("ตั้งค่า", ClientSize.Width - 142, ClientSize.Height - 44, 128, OnSettings, Color.FromArgb(30, 111, 224));
            bSet.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            BuildCatalog();
            RefreshStatus();
            vtmr = new Timer();
            vtmr.Interval = 2000;
            vtmr.Tick += OnVTick;
            vtmr.Start();
            utmr = new Timer();
            utmr.Interval = 1500;
            utmr.Tick += OnUpdTick;
            utmr.Start();
            Resize += OnFormResize;

            Log(AppInfo.APP_NAME + " V" + AppInfo.VERSION + " พร้อมใช้งาน");
            Log("เลือกยี่ห้อ/รุ่น ทางซ้าย แล้วกดเชื่อมต่อ");
            if (cboBrand.Items.Count > 0)
                cboBrand.SelectedIndex = 0;
            OnRefresh(null, null);
        }

        private void OnFormResize(object s, EventArgs e)
        {
            PositionCaption();
        }
        private Label CapLbl(Control cont, string text, int x, int y, Color col)
        {
            var l = new Label();
            l.Text = text;
            l.ForeColor = col;
            l.Font = new Font(UiFont, 11f, FontStyle.Bold);
            l.SetBounds(x, y, 276, 24);
            l.BackColor = Color.Transparent;
            cont.Controls.Add(l);
            return l;
        }
        private Label SubLbl(Control cont, string text, int x, int y)
        {
            var l = new Label();
            l.Text = text;
            l.ForeColor = Color.FromArgb(150, 185, 220);
            l.Font = new Font(UiFont, 9.5f);
            l.SetBounds(x, y, 276, 22);
            l.BackColor = Color.Transparent;
            cont.Controls.Add(l);
            return l;
        }
        private ComboBox ThemeCombo(Control cont, int x, int y, int w)
        {
            var c = new DarkCombo();
            c.ItemHeight = 22;
            c.Font = new Font(UiFont, 9.5f);
            c.BackColor = Color.FromArgb(18, 28, 48);
            c.ForeColor = Color.White;
            c.SetBounds(x, y, w, 28);
            c.DrawItem += DrawComboItem;
            cont.Controls.Add(c);
            return c;
        }
        // วาด combobox ธีมมืด (ทั้งช่องที่เลือกและรายการ dropdown)
        private void DrawComboItem(object s, DrawItemEventArgs e)
        {
            ComboBox c = (ComboBox)s;
            bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var bg = new SolidBrush(sel ? Color.FromArgb(30, 111, 224) : Color.FromArgb(18, 28, 48)))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }
            if (e.Index >= 0)
            {
                var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, c.GetItemText(c.Items[e.Index]), c.Font, r, Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
        private void MkTab(Control host, string text, int idx, int x, int w)
        {
            var l = new Label();
            l.Text = text;
            l.Tag = idx;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Font = new Font(UiFont, 10f, FontStyle.Bold);
            l.SetBounds(x, 8, w, 36);
            l.Cursor = Cursors.Hand;
            l.Click += (o, ev) => SelectTab(Conversions.ToInteger(((Label)o).Tag));
            host.Controls.Add(l);
            tabLbls.Add(l);
        }
        private void SelectTab(int i)
        {
            for (int k = 0, loopTo = pages.Length - 1; k <= loopTo; k++)
                pages[k].Visible = k == i;
            foreach (var l in tabLbls)
            {
                bool isSel = Conversions.ToInteger(l.Tag) == i;
                l.BackColor = isSel ? Color.FromArgb(30, 111, 224) : Color.FromArgb(22, 34, 58);
                l.ForeColor = isSel ? Color.White : Color.FromArgb(150, 185, 220);
            }
        }
        // ฟอนต์ที่มีอักษรไทยในตัว (กันไทยตัวเล็ก/เพี้ยนเวลาปนอังกฤษ)
        private static string PickUiFont()
        {
            try
            {
                using (var f = new Font("Leelawadee UI", 9f))
                {
                    if (f.Name == "Leelawadee UI")
                        return "Leelawadee UI";
                }
            }
            catch
            {
            }
            return "Tahoma";
        }

        // ---------- สเกลทุกอย่างให้สมส่วนตามขนาดจอ ----------
        // ---------- หัวหน้าต่าง UI เอง (ปุ่ม + ลาก + ปรับขนาด) ----------
        private Button MakeCapBtn(string glyph, Color hoverCol)
        {
            var b = new Button();
            b.Text = glyph;
            b.Font = new Font("Marlett", 9f);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Color.FromArgb(15, 30, 60);
            b.FlatAppearance.MouseOverBackColor = hoverCol;
            b.FlatAppearance.MouseDownBackColor = hoverCol;
            b.ForeColor = Color.White;
            b.TabStop = false;
            return b;
        }

        private void OnToggleMax(object s, EventArgs e)
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                btnMax.Text = "1";
            }
            else
            {
                WindowState = FormWindowState.Maximized;
                btnMax.Text = "2";
            }
        }

        private void PositionCaption()
        {
            if (btnClose is null)
                return;
            float u = uiScale;
            int bw = (int)Math.Round(44f * u);
            int bh = (int)Math.Round(30f * u);
            int ty = (int)Math.Round(6f * u);
            int gap = (int)Math.Round(2f * u);
            var f = new Font("Marlett", Math.Max(7.0f, 9f * u));
            int rightX = ClientSize.Width - (int)Math.Round(6f * u);
            btnClose.SetBounds(rightX - bw, ty, bw, bh);
            btnClose.Font = f;
            btnMax.SetBounds(btnClose.Left - gap - bw, ty, bw, bh);
            btnMax.Font = f;
            btnMin.SetBounds(btnMax.Left - gap - bw, ty, bw, bh);
            btnMin.Font = f;
            btnMin.BringToFront();
            btnMax.BringToFront();
            btnClose.BringToFront();
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84;
            const int WM_GETMINMAXINFO = 0x24;
            if (m.Msg == WM_GETMINMAXINFO)
            {
                try
                {
                    MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                    var scr = Screen.FromHandle(Handle);
                    mmi.ptMaxPosition.x = scr.WorkingArea.Left - scr.Bounds.Left;
                    mmi.ptMaxPosition.y = scr.WorkingArea.Top - scr.Bounds.Top;
                    mmi.ptMaxSize.x = scr.WorkingArea.Width;
                    mmi.ptMaxSize.y = scr.WorkingArea.Height;
                    mmi.ptMinTrackSize.x = MinimumSize.Width;
                    mmi.ptMinTrackSize.y = MinimumSize.Height;
                    Marshal.StructureToPtr(mmi, m.LParam, true);
                }
                catch
                {
                }
                return;
            }
            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                int lp = m.LParam.ToInt32();
                int gx = lp & 0xFFFF;
                if (gx > 32767)
                    gx -= 65536;
                int gy = lp >> 16 & 0xFFFF;
                if (gy > 32767)
                    gy -= 65536;
                var p = PointToClient(new Point(gx, gy));
                int b = 6;
                int w = ClientSize.Width;
                int h = ClientSize.Height;
                bool lft = p.X <= b;
                bool rgt = p.X >= w - b;
                bool tp = p.Y <= b;
                bool bt = p.Y >= h - b;
                if (tp && lft)
                {
                    m.Result = new IntPtr(13);
                    return;
                }
                if (tp && rgt)
                {
                    m.Result = new IntPtr(14);
                    return;
                }
                if (bt && lft)
                {
                    m.Result = new IntPtr(16);
                    return;
                }
                if (bt && rgt)
                {
                    m.Result = new IntPtr(17);
                    return;
                }
                if (lft)
                {
                    m.Result = new IntPtr(10);
                    return;
                }
                if (rgt)
                {
                    m.Result = new IntPtr(11);
                    return;
                }
                if (tp)
                {
                    m.Result = new IntPtr(12);
                    return;
                }
                if (bt)
                {
                    m.Result = new IntPtr(15);
                    return;
                }
                if (p.Y <= (int)Math.Round(62f * uiScale))
                {
                    m.Result = new IntPtr(2);
                    return;
                }   // HTCAPTION = ลากย้าย
                m.Result = new IntPtr(1);
                return;                                      // HTCLIENT
            }
            base.WndProc(ref m);
        }

        // ให้หน้าต่าง borderless มีความสามารถ พับ/ขยาย/คืนค่า + ปุ่มใน taskbar (กันหายตอนกดพับ)
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style = cp.Style | 0x80000 | 0x20000 | 0x10000;   // WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX
                return cp;
            }
        }

        private void InitScaling()
        {
            origSize = ClientSize;
            foreach (Control c in Controls)
            {
                if (ReferenceEquals(c, btnMin) || ReferenceEquals(c, btnMax) || ReferenceEquals(c, btnClose))
                    continue;
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                origBounds[c] = c.Bounds;
                origFont[c] = c.Font.Size;
            }
            Resize += OnResizeScale;
        }

        private void OnResizeScale(object s, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
                return;
            if (origSize.Width == 0 || origSize.Height == 0)
                return;
            float sx = ClientSize.Width / (float)origSize.Width;
            float sy = ClientSize.Height / (float)origSize.Height;
            uiScale = Math.Min(sx, sy);
            foreach (var kv in origBounds)
            {
                var c = kv.Key;
                var r = kv.Value;
                c.SetBounds((int)Math.Round(r.Left * sx), (int)Math.Round(r.Top * sy), (int)Math.Round(r.Width * sx), (int)Math.Round(r.Height * sy));
                try
                {
                    c.Font = new Font(c.Font.FontFamily, Math.Max(6.0f, origFont[c] * uiScale), c.Font.Style);
                }
                catch
                {
                }
                if (c is Button && c.Tag is BtnState)
                {
                    c.Region = RoundRegion(c.Width, c.Height, (int)Math.Round(9f * uiScale));
                }
            }
            PositionCaption();
            Invalidate();
        }

        // ---------- ปุ่มสวยมีมิติ ----------
        private Button NiceButton(string text, int x, int y, int w, EventHandler handler, Color baseCol)
        {
            return NiceBtnIn(this, text, x, y, w, handler, baseCol);
        }
        private Button NiceBtnIn(Control cont, string text, int x, int y, int w, EventHandler handler, Color baseCol)
        {
            var b = new Button();
            b.SetBounds(x, y, w, 34);
            b.Text = "";
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Color.FromArgb(8, 13, 26);
            b.Font = new Font(UiFont, 9.5f, FontStyle.Bold);
            b.Region = RoundRegion(w, 34, 9);
            var st = new BtnState();
            st.Text = text;
            st.Base = baseCol;
            st.Hover = false;
            b.Tag = st;
            b.Paint += PaintButton;
            b.MouseEnter += BtnEnter;
            b.MouseLeave += BtnLeave;
            b.Click += handler;
            cont.Controls.Add(b);
            return b;
        }

        private void BtnEnter(object s, EventArgs e)
        {
            Button b = (Button)s;
            ((BtnState)b.Tag).Hover = true;
            b.Invalidate();
        }
        private void BtnLeave(object s, EventArgs e)
        {
            Button b = (Button)s;
            ((BtnState)b.Tag).Hover = false;
            b.Invalidate();
        }

        private static Color Shade(Color c, double f)
        {
            int r = (int)Math.Round(Math.Max(0d, Math.Min(255d, c.R * f)));
            int g = (int)Math.Round(Math.Max(0d, Math.Min(255d, c.G * f)));
            int bb = (int)Math.Round(Math.Max(0d, Math.Min(255d, c.B * f)));
            return Color.FromArgb(r, g, bb);
        }

        private void PaintButton(object s, PaintEventArgs e)
        {
            Button b = (Button)s;
            BtnState st = (BtnState)b.Tag;
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var top = Shade(st.Base, st.Hover ? 1.35d : 1.12d);
            var bot = Shade(st.Base, st.Hover ? 1.05d : 0.82d);
            using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(b.ClientRectangle, top, bot, 90.0f))
            {
                g.FillRectangle(br, b.ClientRectangle);
            }
            using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255)))
            {
                g.DrawLine(pen, 3, 1, b.Width - 4, 1);
            }
            using (var pen = new Pen(Shade(st.Base, 0.6d)))
            {
                g.DrawLine(pen, 3, b.Height - 2, b.Width - 4, b.Height - 2);
            }
            TextRenderer.DrawText(g, st.Text, b.Font, b.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static Region RoundRegion(int w, int h, int r)
        {
            return new Region(RoundPath(new Rectangle(0, 0, w, h), r));
        }
        private static System.Drawing.Drawing2D.GraphicsPath RoundPath(Rectangle rc, int r)
        {
            var gp = new System.Drawing.Drawing2D.GraphicsPath();
            gp.AddArc(rc.X, rc.Y, r, r, 180f, 90f);
            gp.AddArc(rc.Right - r, rc.Y, r, r, 270f, 90f);
            gp.AddArc(rc.Right - r, rc.Bottom - r, r, r, 0f, 90f);
            gp.AddArc(rc.X, rc.Bottom - r, r, r, 90f, 90f);
            gp.CloseFigure();
            return gp;
        }

        // ---------- พื้นหลัง + header + การ์ด ----------
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle, Color.FromArgb(12, 19, 36), Color.FromArgb(5, 9, 18), 90.0f))
            {
                g.FillRectangle(b, ClientRectangle);
            }
            // header (สเกลตาม uiScale)
            float u = uiScale;
            int hh = (int)Math.Round(62f * u);
            var hdr = new Rectangle(0, 0, ClientSize.Width, hh);
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(hdr, Color.FromArgb(20, 44, 92), Color.FromArgb(10, 22, 48), 90.0f))
            {
                g.FillRectangle(b, hdr);
            }
            using (var pen = new Pen(Color.FromArgb(45, 140, 255), 2f))
            {
                g.DrawLine(pen, 0, hh, ClientSize.Width, hh);
            }
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            var lg = LogoRes.Img();
            if (lg is not null)
            {
                g.DrawImage(lg, (int)Math.Round(12f * u), (int)Math.Round(6f * u), (int)Math.Round(50f * u), (int)Math.Round(50f * u));
            }
            else
            {
                using (var lb = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle((int)Math.Round(20f * u), (int)Math.Round(16f * u), (int)Math.Round(30f * u), (int)Math.Round(30f * u)), Color.FromArgb(80, 180, 255), Color.FromArgb(30, 90, 200), 45.0f))
                {
                    g.FillEllipse(lb, (int)Math.Round(20f * u), (int)Math.Round(16f * u), (int)Math.Round(30f * u), (int)Math.Round(30f * u));
                }
            }
            using (var f = new Font("Segoe UI", 17f * u, FontStyle.Bold))
            {
                g.DrawString("JET FLASH", f, Brushes.White, 70f * u, 10f * u);
            }
            using (var f = new Font("Segoe UI", 9f * u))
            {
                g.DrawString("V" + AppInfo.VERSION + "   " + AppInfo.SHOP, f, new SolidBrush(Color.FromArgb(150, 185, 220)), 72f * u, 38f * u);
            }
        }

        private void DrawCard(Graphics g, Control ctrl)
        {
            if (ctrl is null)
                return;
            var r = ctrl.Bounds;
            r.Inflate(9, 9);
            using (var sh = new SolidBrush(Color.FromArgb(55, 0, 0, 0)))
            {
                using (var p = RoundPath(new Rectangle(r.X + 3, r.Y + 5, r.Width, r.Height), 12))
                {
                    g.FillPath(sh, p);
                }
            }
            using (var b = new SolidBrush(Color.FromArgb(14, 22, 40)))
            {
                using (var p = RoundPath(r, 12))
                {
                    g.FillPath(b, p);
                }
            }
            using (var pen = new Pen(Color.FromArgb(48, 84, 148)))
            {
                using (var p = RoundPath(r, 12))
                {
                    g.DrawPath(pen, p);
                }
            }
            using (var pen = new Pen(Color.FromArgb(45, 140, 255), 2f))
            {
                g.DrawLine(pen, r.X + 12, r.Y + 1, r.X + r.Width - 12, r.Y + 1);
            }
        }

        private void Log(string s)
        {
            con.AppendText(s + Constants.vbCrLf);
            con.SelectionStart = con.TextLength;
            con.ScrollToCaret();
        }

        // เมนูยี่ห้อ -> โมดูล (อิงรูป ASJ)
        private void AddCat(string brand, string label, uint proto, uint baud, string chip)
        {
            if (!catalog.ContainsKey(brand))
            {
                catalog[brand] = new List<ModuleCfg>();
                cboBrand.Items.Add(brand);
            }
            catalog[brand].Add(new ModuleCfg(label, proto, baud, chip));
        }

        private void BuildCatalog()
        {
            uint CAN = J2534Device.ISO15765;
            uint KL = J2534Device.ISO14230;

            AddCat("ISUZU", "D-Max 1.9 RZ4E 2019+ (Transtron CAN)", CAN, 500000U, "RZ4E 2048K");
            AddCat("ISUZU", "D-Max 3.0 4JJ3 2020+ (Denso CAN)", CAN, 500000U, "4JJ3");
            AddCat("ISUZU", "D-Max 2.5/3.0 4JK1/4JJ1 2012-19 (CAN)", CAN, 500000U, "4JK1/4JJ1");
            AddCat("ISUZU", "D-Max/Colorado 2005-07 (Delphi MPC562 K-Line)", KL, 10400U, "MPC562");
            AddCat("ISUZU", "MU-X 1.9/3.0 (Transtron CAN)", CAN, 500000U, "Transtron");

            AddCat("TOYOTA", "Hilux Revo 2.4/2.8 GD 2015+ (Denso CAN)", CAN, 500000U, "2GD/1GD");
            AddCat("TOYOTA", "Fortuner 2.4/2.8 (Denso CAN)", CAN, 500000U, "1GD");
            AddCat("TOYOTA", "Hilux Vigo 2.5/3.0 KD 2004-15 (Denso)", CAN, 500000U, "2KD/1KD");
            AddCat("TOYOTA", "Vios / Yaris / Yaris Ativ (Denso CAN)", CAN, 500000U, "petrol");
            AddCat("TOYOTA", "Corolla Altis / Camry (Denso CAN)", CAN, 500000U, "petrol");
            AddCat("TOYOTA", "Vios/Yaris 2007-13 (K-Line)", KL, 10400U, "petrol");

            AddCat("HONDA", "City / Jazz 2014+ (Keihin CAN)", CAN, 500000U, "Keihin");
            AddCat("HONDA", "Civic / Accord 2012+ (Keihin CAN)", CAN, 500000U, "Keihin");
            AddCat("HONDA", "CR-V / HR-V (Keihin CAN)", CAN, 500000U, "Keihin");
            AddCat("HONDA", "City/Jazz/Civic 2004-11 (K-Line)", KL, 10400U, "Keihin KL");

            AddCat("NISSAN", "Navara 2.3/2.5 YS23/YD25 (CAN)", CAN, 500000U, "Hitachi");
            AddCat("NISSAN", "Terra (CAN)", CAN, 500000U, "Hitachi");
            AddCat("NISSAN", "Almera / Note (CAN)", CAN, 500000U, "Hitachi");
            AddCat("NISSAN", "Sylphy / Teana (CAN)", CAN, 500000U, "Hitachi");
            AddCat("NISSAN", "Tiida/March 2006-12 (K-Line)", KL, 10400U, "Hitachi KL");

            AddCat("MITSUBISHI", "Triton 2.4 4N15 2015+ (Denso CAN)", CAN, 500000U, "4N15");
            AddCat("MITSUBISHI", "Pajero Sport 2.4 (Denso CAN)", CAN, 500000U, "4N15");
            AddCat("MITSUBISHI", "Triton 2.5 4D56 2005-14 (CAN)", CAN, 500000U, "4D56");
            AddCat("MITSUBISHI", "Attrage / Mirage (CAN)", CAN, 500000U, "petrol");

            AddCat("FORD", "Ranger 2.0 Bi-Turbo 2018+ (CAN)", CAN, 500000U, "EcoBlue");
            AddCat("FORD", "Ranger 2.2/3.2 2012-18 (CAN)", CAN, 500000U, "Duratorq");
            AddCat("FORD", "Everest (CAN)", CAN, 500000U, "Duratorq");

            AddCat("MAZDA", "BT-50 2.2/3.0 (CAN)", CAN, 500000U, "Denso");
            AddCat("MAZDA", "Mazda2 / Mazda3 SkyActiv (CAN)", CAN, 500000U, "SkyActiv");

            AddCat("CHEVROLET", "Colorado 2.5/2.8 Duramax 2012+ (CAN)", CAN, 500000U, "Delphi MT80");
            AddCat("CHEVROLET", "Trailblazer (CAN)", CAN, 500000U, "Delphi MT80");
        }

        private void OnBrandChanged(object s, EventArgs e)
        {
            cboModel.Items.Clear();
            string br = Conversions.ToString(cboBrand.SelectedItem);
            if (br is not null && catalog.ContainsKey(br))
            {
                foreach (var m in catalog[br])
                    cboModel.Items.Add(m.Label);
                if (cboModel.Items.Count > 0)
                    cboModel.SelectedIndex = 0;
            }
        }

        private void OnModelChanged(object s, EventArgs e)
        {
            string br = Conversions.ToString(cboBrand.SelectedItem);
            int idx = cboModel.SelectedIndex;
            if (br is null || idx < 0 || !catalog.ContainsKey(br) || idx >= catalog[br].Count)
                return;
            curMod = catalog[br][idx];
            string pn = curMod.Protocol == J2534Device.ISO15765 ? "CAN 500k" : "K-Line 10400";
            if (lblEcuType is not null)
                lblEcuType.Text = "ประเภท ECU: " + curMod.Label + "  [" + pn + " · " + curMod.Chip + "]";
            Log("เลือกโมดูล: " + curMod.Label + "  [" + pn + " · " + curMod.Chip + "]");
            if (cboProf is not null)
                ReloadProfiles("");
        }

        // ----- interface / โวลต์ -----
        private void OnRefresh(object s, EventArgs e)
        {
            ifaceList = J2534Device.ListInstalled();
            cboIface.Items.Clear();
            foreach (var kv in ifaceList)
                cboIface.Items.Add(kv.Key);
            if (cboIface.Items.Count > 0)
            {
                cboIface.SelectedIndex = 0;
                Log("พบ interface J2534 " + ifaceList.Count + " ตัว");
            }
            else
                Log("ไม่พบ interface J2534 (ติดตั้งไดรเวอร์ก่อน)");
        }

        private void OnUpdTick(object s, EventArgs e)
        {
            utmr.Stop();
            Updater.Check(this, true);   // ตรวจเงียบๆ ตอนเปิดโปรแกรม
        }

        private void OnCheckUpdate(object s, EventArgs e)
        {
            Log(Constants.vbCrLf + "[อัปเดต] กำลังตรวจเวอร์ชันล่าสุด...");
            Updater.Check(this, false);
        }

        private void PaintProg(object s, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int w = pbar.Width;
            int h = pbar.Height;
            using (var b = new SolidBrush(Color.FromArgb(16, 24, 42)))
            {
                g.FillRectangle(b, 0, 0, w, h);
            }
            int fw = (int)Math.Round((w - 2) * progVal / 100.0d);
            if (fw > 0)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(1, 1, Math.Max(1, fw), h - 2), Color.FromArgb(53, 208, 127), Color.FromArgb(24, 150, 90), 0.0f))
                {
                    g.FillRectangle(b, 1, 1, fw, h - 2);
                }
            }
            using (var pen = new Pen(Color.FromArgb(48, 84, 148)))
            {
                g.DrawRectangle(pen, 0, 0, w - 1, h - 1);
            }
            using (var f = new Font(UiFont, 9.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, progLabel + "   " + progVal + "%", f, pbar.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private void SetProgress(string label, int pct)
        {
            progLabel = label;
            progVal = Math.Max(0, Math.Min(100, pct));
            pbar.Invalidate();
            pbar.Update();
        }

        // จำลองความคืบหน้า (ใช้แทนจนกว่าจะใส่โปรโตคอลอ่าน/เขียนจริง)
        private void DemoProgress(string label)
        {
            for (int p = 0; p <= 100; p += 2)
            {
                SetProgress(label, p);
                System.Threading.Thread.Sleep(25);
            }
        }

        private void RefreshStatus()
        {
            lblStatus.Text = AppInfo.APP_NAME + "  V" + AppInfo.VERSION + "   ·   " + Config.GetVal("SHOP", AppInfo.SHOP);
            lblLic.Text = "License: " + Lic.LicenseExpiry();
        }

        // ----- เมนูตั้งค่า (ติดต่อร้าน / License) -----
        private void OnSettings(object s, EventArgs e)
        {
            string choice = "";
            var f = new Form();
            f.Text = "ตั้งค่า";
            f.Size = new Size(300, 250);
            f.StartPosition = FormStartPosition.CenterParent;
            f.BackColor = Color.FromArgb(13, 22, 40);
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            try
            {
                f.Icon = LogoRes.AppIcon();
            }
            catch
            {
            }
            void addB(string cap, int by, Color col, string id)
            {
                var b = new Button();
                b.Text = cap;
                b.SetBounds(30, by, 230, 42);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.BackColor = col;
                b.ForeColor = Color.White;
                b.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                b.Click += (se, ev) =>
     {
         choice = id;
         f.Close();
     };
                f.Controls.Add(b);
            };
            addB("ติดต่อร้าน", 22, Color.FromArgb(30, 111, 224), "contact");
            addB("License", 74, Color.FromArgb(53, 160, 95), "license");
            addB("ปิด", 144, Color.FromArgb(44, 52, 72), "");
            f.ShowDialog();
            switch (choice ?? "")
            {
                case "contact":
                    OnContact(null, EventArgs.Empty);
                    break;
                case "license":
                    using (var lf = new LicenseForm())
                    {
                        lf.ShowDialog();
                    }
                    RefreshStatus();
                    break;
            }
        }

        private void OnContact(object s, EventArgs e)
        {
            JfMsg.Show("ติดต่อ " + Config.GetVal("SHOP", AppInfo.SHOP) + Constants.vbCrLf + Constants.vbCrLf + "LINE: " + Config.GetVal("LINE", "Preawtuner") + Constants.vbCrLf + "โทร: " + Config.GetVal("PHONE", "0870656088") + Constants.vbCrLf + Constants.vbCrLf + "License: " + Lic.LicenseExpiry(), "ติดต่อร้าน", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnVTick(object s, EventArgs e)
        {
            bool conn = dev is not null && dev.IsConnected;
            if (lblConn is not null)
            {
                lblConn.Text = conn ? "สถานะ: เชื่อมต่อแล้ว" : "สถานะ: ยังไม่ได้เชื่อมต่อ";
                lblConn.ForeColor = conn ? Color.FromArgb(120, 230, 160) : Color.FromArgb(150, 185, 220);
            }
            if (conn)
            {
                double v = dev.ReadVBatt();
                if (v >= 0d)
                    lblV.Text = "โวลต์: " + v.ToString("0.0") + " V";
                else
                    lblV.Text = "โวลต์: --.- V";
            }
            else
            {
                lblV.Text = "โวลต์: --.- V";
            }
        }

        private void OnConnect(object s, EventArgs e)
        {
            if (cboIface.SelectedIndex < 0)
            {
                Log("เลือก interface ก่อน");
                return;
            }
            if (curMod is null)
            {
                Log("เลือกโมดูลทางซ้ายก่อน");
                return;
            }
            try
            {
                dev.LoadDll(ifaceList[cboIface.SelectedIndex].Value);
                uint proto = curMod.Protocol;
                uint baud = curMod.Baud;
                dev.TxId = 0x7E0U;
                dev.RxId = 0x7E8U;
                dev.Can29 = false;
                if (curProf is not null)
                {
                    proto = curProf.IsCan ? J2534Device.ISO15765 : J2534Device.ISO14230;
                    baud = curProf.Baud;
                    if (curProf.IsCan)
                    {
                        dev.TxId = curProf.TxId;
                        dev.RxId = curProf.RxId;
                        dev.Can29 = curProf.Can29;
                    }
                }
                dev.OpenConnect(proto, baud);
                connProf = curProf;
                string pn = proto == J2534Device.ISO15765 ? "CAN " + baud / 1000L + "k " + dev.TxId.ToString("X3") + "/" + dev.RxId.ToString("X3") : "K-Line " + baud;
                Log("เชื่อมต่อ " + ifaceList[cboIface.SelectedIndex].Key + " สำเร็จ — " + curMod.Label + " [" + pn + "]" + (curProf is not null ? " · โปรไฟล์ " + curProf.Name : ""));
            }
            catch (Exception ex)
            {
                Log("เชื่อมต่อล้มเหลว: " + ex.Message);
            }
        }

        private void OnDisconnect(object s, EventArgs e)
        {
            try
            {
                dev.CloseAll();
                lblV.Text = "โวลต์: --.- V";
                Log("ตัดการเชื่อมต่อแล้ว");
            }
            catch (Exception ex)
            {
                Log(ex.Message);
            }
        }

        private bool ReadReplies(int timeoutMs)
        {
            bool any = false;
            int deadline = Environment.TickCount + timeoutMs;
            while (Environment.TickCount < deadline)
            {
                byte[] b = dev.ReadResp(150U);
                if (b is not null && b.Length > 0)
                {
                    any = true;
                    var sb = new StringBuilder("  RX: ");
                    foreach (var x in b)
                        sb.Append(x.ToString("X2") + " ");
                    Log(sb.ToString());
                }
            }
            return any;
        }

        private bool IsCan()
        {
            return curMod is not null && curMod.Protocol == J2534Device.ISO15765;
        }

        // ----- ค่าสด / ประวัติ -----
        private void OnLive(object s, EventArgs e)
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return;
            }
            using (var f = new LiveForm(dev))
            {
                f.ShowDialog();
            }
        }
        private void OnHistory(object s, EventArgs e)
        {
            using (var f = new LogForm())
            {
                f.ShowDialog();
            }
        }

        // ----- ECU info -----
        // ส่งคำขอ แล้วรอจน byte แรกของผลตรงกับ posByte (จัดการ 0x78 responsePending); คืน Nothing ถ้า negative/timeout
        private byte[] Ask(byte[] req, byte posByte, int timeout)
        {
            dev.SendCmd(req);
            int deadline = Environment.TickCount + timeout;
            while (Environment.TickCount < deadline)
            {
                byte[] b = dev.ReadResp(200U);
                if (b is null || b.Length == 0)
                    continue;
                if (b[0] == posByte)
                    return b;
                if (b[0] == 0x7F)
                {
                    if (b.Length >= 3 && b[2] == 0x78)
                    {
                        deadline = Environment.TickCount + timeout;
                        continue;
                    }
                    return null;
                }
            }
            return null;
        }

        // แปลง byte -> ข้อความอ่านได้ (เฉพาะตัวพิมพ์ได้)
        private string AsciiClean(byte[] b, int startIdx)
        {
            if (b is null || startIdx >= b.Length)
                return "";
            var sb = new StringBuilder();
            for (int i = startIdx, loopTo = b.Length - 1; i <= loopTo; i++)
            {
                byte c = b[i];
                if (c >= 32 && c < 127)
                {
                    sb.Append(Strings.Chr(c));
                }
                else if (c != 0)
                {
                    sb.Append('.');
                }
            }
            return sb.ToString().Trim();
        }

        // แปลง byte -> hex
        private string HexOf(byte[] b, int startIdx)
        {
            if (b is null || startIdx >= b.Length)
                return "";
            var sb = new StringBuilder();
            for (int i = startIdx, loopTo = b.Length - 1; i <= loopTo; i++)
                sb.Append(b[i].ToString("X2") + " ");
            return sb.ToString().Trim();
        }

        // อ่าน 1 DID ผ่าน UDS 0x22 แล้ว log เป็นบรรทัดถ้ามีผล (best-effort — กล่องไหนไม่รองรับก็ข้าม)
        private void TryDid(string label, byte hi, byte lo, bool asText)
        {
            byte[] r = Ask(new byte[] { 0x22, hi, lo }, 0x62, 1000);
            if (r is not null && r.Length > 3)
            {
                Log("  " + label.PadRight(16) + ": " + (asText ? AsciiClean(r, 3) : HexOf(r, 3)));
            }
        }

        private void OnEcuInfo(object s, EventArgs e)
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return;
            }
            try
            {
                Log(Constants.vbCrLf + "[ข้อมูล ECU] กำลังอ่าน...");
                if (IsCan())
                {
                    // --- OBD mode 09 (ใช้ได้ทุกกล่อง OBD ไม่ต้องปลดล็อก) ---
                    byte[] rv = Ask(new byte[] { 0x9, 0x2 }, 0x49, 1200);   // VIN
                    if (rv is not null)
                        Log("  VIN             : " + AsciiClean(rv, 3));
                    else
                        Log("  VIN             : -");
                    byte[] rc = Ask(new byte[] { 0x9, 0x4 }, 0x49, 1200);   // Calibration ID
                    if (rc is not null)
                        Log("  Calibration ID  : " + AsciiClean(rc, 3));
                    byte[] rn = Ask(new byte[] { 0x9, 0x6 }, 0x49, 1200);   // CVN (checksum คาลิเบรชัน)
                    if (rn is not null)
                        Log("  CVN             : " + HexOf(rn, 3));
                    byte[] re = Ask(new byte[] { 0x9, 0xA }, 0x49, 1200);   // ECU name
                    if (re is not null)
                        Log("  ECU name        : " + AsciiClean(re, 3));
                    // --- UDS 0x22 DID มาตรฐาน (best-effort) ---
                    TryDid("VIN (F190)", 0xF1, 0x90, true);
                    TryDid("SW version", 0xF1, 0x95, true);
                    TryDid("HW number", 0xF1, 0x91, true);
                    TryDid("Spare part", 0xF1, 0x87, true);
                    TryDid("ECU serial", 0xF1, 0x8C, true);
                    TryDid("Supplier", 0xF1, 0x8A, true);
                }
                else
                {
                    // --- K-line KWP2000: ReadEcuId (0x1A) หลาย identifier ---
                    dev.SendCmd(new byte[] { 0x10, 0x81 });
                    ReadReplies(300);   // StartComm
                    byte[] ids = new byte[] { 0x80, 0x9B, 0x91, 0x92, 0x94, 0x97 };
                    bool gotAny = false;
                    foreach (var idb in ids)
                    {
                        byte[] r = Ask(new byte[] { 0x1A, idb }, 0x5A, 900);
                        if (r is not null && r.Length > 2)
                        {
                            gotAny = true;
                            Log("  ID " + idb.ToString("X2") + "          : " + AsciiClean(r, 2) + "   [" + HexOf(r, 2) + "]");
                        }
                    }
                    if (!gotAny)
                        Log("  ไม่มีการตอบกลับ (เช็คสาย/การ init ของรุ่นนี้)");
                }
                Log("  -- อ่านข้อมูลเสร็จ --");
            }
            catch (Exception ex)
            {
                Log("  ผิดพลาด: " + ex.Message);
            }
        }

        // ----- DTC -----
        private void OnReadDtc(object s, EventArgs e)
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return;
            }
            try
            {
                Log(Constants.vbCrLf + "[อ่าน DTC]");
                if (IsCan())
                {
                    dev.SendCmd(new byte[] { 0x3 });              // OBD mode 03 = read DTC
                }
                else
                {
                    dev.SendCmd(new byte[] { 0x10, 0x81 });
                    ReadReplies(300);
                    dev.SendCmd(new byte[] { 0x18, 0x0, 0xFF, 0x0 });
                }   // KWP ReadDTCByStatus
                if (!ReadReplies(900))
                    Log("ไม่มีการตอบกลับ (เช็คสาย/การ init ของรุ่นนี้)");
            }
            catch (Exception ex)
            {
                Log("ผิดพลาด: " + ex.Message);
            }
        }

        private void OnClearDtc(object s, EventArgs e)
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return;
            }
            try
            {
                Log(Constants.vbCrLf + "[ลบ DTC]");
                if (IsCan())
                {
                    dev.SendCmd(new byte[] { 0x4 });              // OBD mode 04 = clear DTC
                }
                else
                {
                    dev.SendCmd(new byte[] { 0x14, 0xFF, 0x0 });
                }  // KWP ClearDiag
                if (ReadReplies(700))
                    Log("ส่งคำสั่งลบแล้ว");
                else
                    Log("ไม่มีการตอบกลับ");
            }
            catch (Exception ex)
            {
                Log("ผิดพลาด: " + ex.Message);
            }
        }

        // ===================== ดูด/อัด ตาม Flash Profile =====================
        private const int UDS_BLK = 256;         // ขนาดบล็อก fallback ถ้ากล่องไม่บอก maxNumberOfBlockLength
        private bool busy = false;

        // แปลงค่าเป็น N ไบต์ big-endian (N = 1..4)
        private byte[] AddrN(uint v, int nbytes)
        {
            if (nbytes < 1)
                nbytes = 1;
            if (nbytes > 4)
                nbytes = 4;
            var b = new byte[nbytes];
            for (int i = 0, loopTo = nbytes - 1; i <= loopTo; i++)
                b[nbytes - 1 - i] = (byte)(v >> i * 8 & 0xFFL);
            return b;
        }

        // maxNumberOfBlockLength จากผล 74/75 (UDS: รวม SID+BSC) · KWP: ไบต์เดียวหลัง SID
        private int ParseMaxBlock(byte[] resp, bool kwp)
        {
            if (resp is null || resp.Length < 2)
                return 0;
            if (kwp)
                return resp[1];
            if (resp.Length < 3)
                return 0;
            int nbytes = resp[1] >> 4 & 0xF;
            if (nbytes <= 0 || resp.Length < 2 + nbytes)
                return 0;
            long v = 0L;
            for (int i = 0, loopTo = nbytes - 1; i <= loopTo; i++)
                v = v << 8 | resp[2 + i];
            return (int)Math.Min(v, int.MaxValue);
        }

        // ส่ง UDS/KWP แล้วรอผลบวก (จัดการ responsePending 0x78); คืน Nothing ถ้า negative/timeout
        private byte lastNrc = 0;
        private byte[] Uds(byte[] req, int timeout)
        {
            lastNrc = 0;
            dev.SendCmd(req);
            int deadline = Environment.TickCount + timeout;
            while (Environment.TickCount < deadline)
            {
                byte[] b = dev.ReadResp(200U);
                if (b is null || b.Length == 0)
                    continue;
                if (b[0] == 0x7F)
                {
                    if (b.Length >= 3 && b[2] == 0x78)
                    {
                        deadline = Environment.TickCount + timeout;
                        continue;
                    }
                    if (b.Length >= 3)
                        lastNrc = b[2];
                    return null;
                }
                if (b[0] == (byte)(req[0] + 0x40 & 0xFF))
                    return b;
            }
            return null;
        }
        private string NrcText()
        {
            if (lastNrc == 0)
                return "ไม่มีการตอบ (timeout)";
            switch (lastNrc)
            {
                case 0x11:
                    return "NRC 11 ไม่รองรับคำสั่งนี้";
                case 0x12:
                    return "NRC 12 ไม่รองรับ sub-function";
                case 0x13:
                    return "NRC 13 ความยาว/รูปแบบผิด";
                case 0x22:
                    return "NRC 22 เงื่อนไขไม่พร้อม";
                case 0x31:
                    return "NRC 31 ค่าอยู่นอกช่วง (address/size?)";
                case 0x33:
                    return "NRC 33 ยังไม่ได้ปลดล็อก (security)";
                case 0x35:
                    return "NRC 35 key ผิด";
                case 0x36:
                    return "NRC 36 ใส่ key ผิดเกินจำนวนครั้ง";
                case 0x37:
                    return "NRC 37 ต้องรอก่อนขอ seed ใหม่";
                case 0x70:
                    return "NRC 70 ไม่อนุญาตให้ upload/download";
                case 0x72:
                    return "NRC 72 เขียน/ลบหน่วยความจำล้มเหลว";
                case 0x73:
                    return "NRC 73 ลำดับบล็อกผิด";
                case 0x7E:
                case 0x7F:
                    return "NRC " + lastNrc.ToString("X2") + " ไม่รองรับใน session นี้";
                default:
                    return "NRC " + lastNrc.ToString("X2");
            }
        }

        // แปลงข้อความ hex + ตัวแทน {ALFID}{ADDR}{SIZE}{ADDR3}{SIZE3} เป็น bytes
        private byte[] BuildRaw(string tpl, FlashProfile p, FlashRegion r)
        {
            int na = p.Alfid & 0xF;
            int ns = p.Alfid >> 4 & 0xF;
            string t = tpl.ToUpper();
            var parts = new List<byte>();
            int i = 0;
            while (i < t.Length)
            {
                if (t[i] == '{')
                {
                    int j = t.IndexOf('}', i);
                    if (j < 0)
                        throw new Exception("ตัวแทน {...} ไม่ปิด");
                    string tok = t.Substring(i + 1, j - i - 1);
                    switch (tok ?? "")
                    {
                        case "ALFID":
                            parts.Add(p.Alfid);
                            break;
                        case "ADDR":
                            parts.AddRange(AddrN(r.Addr, na));
                            break;
                        case "SIZE":
                            parts.AddRange(AddrN(r.Size, ns));
                            break;
                        case "ADDR3":
                            parts.AddRange(AddrN(r.Addr, 3));
                            break;
                        case "SIZE3":
                            parts.AddRange(AddrN(r.Size, 3));
                            break;
                        case "ADDR4":
                            parts.AddRange(AddrN(r.Addr, 4));
                            break;
                        case "SIZE4":
                            parts.AddRange(AddrN(r.Size, 4));
                            break;
                        default:
                            throw new Exception("ไม่รู้จักตัวแทน {" + tok + "}");
                    }
                    i = j + 1;
                }
                else if (Uri.IsHexDigit(t[i]))
                {
                    if (i + 1 >= t.Length || !Uri.IsHexDigit(t[i + 1]))
                        throw new Exception("hex ต้องเป็นคู่ เช่น 31 01");
                    parts.Add(Convert.ToByte(t.Substring(i, 2), 16));
                    i += 2;
                }
                else
                {
                    i += 1;
                }
            }
            if (parts.Count == 0)
                throw new Exception("คำสั่งดิบว่าง");
            return parts.ToArray();
        }

        // RoutineControl (UDS 31 01 rid [params]) แล้ว poll ผล (31 03 rid)
        private bool RunRoutine(int rid, byte[] prm, string label)
        {
            if (rid == 0)
                return true;
            byte hi = (byte)(rid >> 8 & 0xFF);
            byte lo = (byte)(rid & 0xFF);
            var req = new List<byte>() { 0x31, 0x1, hi, lo };
            if (prm is not null)
                req.AddRange(prm);
            Log("  routine " + label + " (31 01 " + hi.ToString("X2") + lo.ToString("X2") + ")");
            byte[] r = Uds(req.ToArray(), 30000);
            if (r is null)
            {
                Log("    " + label + " ไม่ผ่าน: " + NrcText());
                return false;
            }
            int deadline = Environment.TickCount + 60000;
            while (Environment.TickCount < deadline)
            {
                byte[] rp = Uds(new byte[] { 0x31, 0x3, hi, lo }, 3000);
                if (rp is null)
                    return true;
                if (rp.Length < 5 || rp[4] == 0)
                    return true;
                Application.DoEvents();
                System.Threading.Thread.Sleep(200);
            }
            return true;
        }

        private bool RunRaw(string tpl, FlashProfile p, FlashRegion r, string label)
        {
            byte[] req = BuildRaw(tpl, p, r);
            Log("  " + label + " (" + BitConverter.ToString(req).Replace("-", " ") + ")");
            byte[] resp = Uds(req, 30000);
            if (resp is null)
            {
                Log("    " + label + " ไม่ผ่าน: " + NrcText());
                return false;
            }
            return true;
        }

        private bool SecurityAccess(FlashProfile p)
        {
            if (p.SecLevel == 0)
                return true;
            byte lvl = p.SecLevel;
            Log("  ขอ seed (27 " + lvl.ToString("X2") + ")");
            byte[] r = Uds(new byte[] { 0x27, lvl }, 3000);
            if (r is null || r.Length < 2)
            {
                Log("  ขอ seed ไม่ผ่าน: " + NrcText());
                return false;
            }
            var seed = new byte[r.Length - 3 + 1];
            if (seed.Length > 0)
                Array.Copy(r, 2, seed, 0, seed.Length);
            bool allZero = true;
            foreach (var x in seed)
            {
                if (x != 0)
                    allZero = false;
            }
            if (allZero)
            {
                Log("  seed = 0 (กล่องปลดล็อกอยู่แล้ว)");
                return true;
            }
            if (string.IsNullOrEmpty(p.SeedKeyDll))
            {
                Log("  กล่องล็อกอยู่ แต่โปรไฟล์ไม่มี Seed/Key DLL — หยุด (ไม่ส่ง key เดา กันกล่องล็อกถาวร)");
                return false;
            }
            string err = "";
            byte[] key = SeedKey.Compute(p.SeedKeyPath(), p.SeedKeyConv, seed, lvl, p.SeedKeyOpt, ref err);
            if (key is null)
            {
                Log("  Seed/Key DLL: " + err);
                return false;
            }
            var sk = new List<byte>() { 0x27, (byte)(lvl + 1 & 0xFF) };
            sk.AddRange(key);
            Log("  ส่ง key (27 " + ((byte)(lvl + 1 & 0xFF)).ToString("X2") + ")");
            byte[] r2 = Uds(sk.ToArray(), 3000);
            if (r2 is null)
            {
                Log("  key ไม่ผ่าน: " + NrcText());
                return false;
            }
            Log("  ปลดล็อกสำเร็จ");
            return true;
        }

        private bool EnterSession(byte sess, string label)
        {
            if (sess == 0)
                return true;
            if (Uds(new byte[] { 0x10, sess }, 3000) is null)
            {
                Log("  เข้า " + label + " session (10 " + sess.ToString("X2") + ") ไม่ได้: " + NrcText());
                return false;
            }
            return true;
        }

        // อ่าน 1 region -> bytes (Nothing ถ้าล้มเหลว)
        private byte[] ReadRegion(FlashProfile p, FlashRegion rg, long doneBefore, long total, string label)
        {
            int na = p.Alfid & 0xF;
            int ns = p.Alfid >> 4 & 0xF;
            var @out = new List<byte>((int)rg.Size);
            if (p.ReadMethod == "23")
            {
                while (out.Count < rg.Size)
                {
                    uint n = (uint)Math.Min(p.ReadBlock, rg.Size - out.Count);
                    uint a = rg.Addr + (uint)out.Count;
                    var req = new List<byte>() { 0x23 };
                    if (p.IsKwp)
                    {
                        req.AddRange(AddrN(a, 3));
                        req.Add((byte)Math.Min(n, 255U));
                    }
                    else
                    {
                        req.Add(p.Alfid);
                        req.AddRange(AddrN(a, na));
                        req.AddRange(AddrN(n, ns));
                    }
                    byte[] r = Uds(req.ToArray(), 3000);
                    if (r is null || r.Length < 2)
                    {
                        Log("  อ่านหยุดที่ 0x" + a.ToString("X") + ": " + NrcText());
                        return null;
                    }
                    for (int i = 1, loopTo = r.Length - 1; i <= loopTo; i++)
                    {
                        if (out.Count < rg.Size)
                            out.Add(r[i]);
                    }
                    SetProgress(label, (int)((doneBefore + out.Count) * 100L / Math.Max(1L, total)));
                    Application.DoEvents();
                }
            }
            else
            {
                var req = new List<byte>() { 0x35 };
                if (p.IsKwp)
                {
                    req.AddRange(AddrN(rg.Addr, 3));
                    req.Add(p.Dfi);
                    req.AddRange(AddrN(rg.Size, 3));
                }
                else
                {
                    req.Add(p.Dfi);
                    req.Add(p.Alfid);
                    req.AddRange(AddrN(rg.Addr, na));
                    req.AddRange(AddrN(rg.Size, ns));
                }
                byte[] ru = Uds(req.ToArray(), 5000);
                if (ru is null)
                {
                    Log("  RequestUpload (35) ไม่ผ่าน: " + NrcText());
                    return null;
                }
                byte bsc = 1;
                while (out.Count < rg.Size)
                {
                    byte[] r = Uds(new byte[] { 0x36, bsc }, 5000);
                    if (r is null || r.Length < 2)
                    {
                        Log("  TransferData หยุดที่ " + out.Count + " bytes: " + NrcText());
                        return null;
                    }
                    int start = p.IsKwp ? 1 : 2;
                    for (int i = start, loopTo1 = r.Length - 1; i <= loopTo1; i++)
                    {
                        if (out.Count < rg.Size)
                            out.Add(r[i]);
                    }
                    bsc = (byte)(bsc + 1 & 0xFF);
                    SetProgress(label, (int)((doneBefore + out.Count) * 100L / Math.Max(1L, total)));
                    Application.DoEvents();
                }
                Uds(new byte[] { 0x37 }, 3000);
            }
            return out.ToArray();
        }

        // อ่านทุก region เป็นภาพไฟล์เดียว (ช่องว่างเติม FF)
        private byte[] ReadImage(FlashProfile p, string label)
        {
            var img = new byte[((int)p.ImageSize)];
            for (int i = 0, loopTo = img.Length - 1; i <= loopTo; i++)
                img[i] = 0xFF;
            long total = 0L;
            foreach (var rg in p.Regions)
                total += rg.Size;
            long done = 0L;
            foreach (var rg in p.Regions)
            {
                Log("  region 0x" + rg.Addr.ToString("X") + " ขนาด 0x" + rg.Size.ToString("X") + " -> ตำแหน่งไฟล์ 0x" + rg.FileOff.ToString("X"));
                byte[] d = ReadRegion(p, rg, done, total, label);
                if (d is null)
                    return null;
                Array.Copy(d, 0, img, (int)rg.FileOff, d.Length);
                done += rg.Size;
            }
            return img;
        }

        // Software Number ในกล่อง (UDS 22 DID) — "" ถ้าอ่านไม่ได้
        private string ReadSwNumber(FlashProfile p)
        {
            if (p.IsKwp || p.SwDid == 0)
                return "";
            byte[] r = Uds(new byte[] { 0x22, (byte)(p.SwDid >> 8 & 0xFF), (byte)(p.SwDid & 0xFF) }, 1500);
            if (r is null || r.Length <= 3)
                return "";
            var sb = new StringBuilder();
            for (int i = 3, loopTo = r.Length - 1; i <= loopTo; i++)
            {
                if (r[i] >= 32 && r[i] < 127)
                    sb.Append(Strings.ChrW(r[i]));
            }
            return sb.ToString().Trim();
        }

        private static bool ContainsAscii(byte[] data, string s)
        {
            if (s is null || s.Length < 4)
                return false;
            byte[] pat = Encoding.ASCII.GetBytes(s);
            for (int i = 0, loopTo = data.Length - pat.Length; i <= loopTo; i++)
            {
                bool ok = true;
                for (int j = 0, loopTo1 = pat.Length - 1; j <= loopTo1; j++)
                {
                    if (data[i + j] != pat[j])
                    {
                        ok = false;
                        break;
                    }
                }
                if (ok)
                    return true;
            }
            return false;
        }

        // ถ้ายังไม่เปิดใช้งาน License -> เตือนและเปิดหน้า License (คืน False ให้หยุด)
        private bool RequireLicense()
        {
            if (Lic.IsLicensed())
                return true;
            if (JfMsg.Show("โหมดทดลอง — ดูด/อัดไฟล์ถูกล็อก" + Constants.vbCrLf + "เปิดใช้งาน License ตอนนี้หรือไม่? (ตั้งค่า → License)", "License", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                using (var lf = new LicenseForm())
                {
                    lf.ShowDialog();
                }
                RefreshStatus();
            }
            return Lic.IsLicensed();
        }

        // ต้องเลือกโปรไฟล์ที่พร้อม ก่อนดูด/อัด
        private bool ProfileReady(bool forWrite)
        {
            if (curProf is null)
            {
                Log("ยังไม่มีโปรไฟล์แฟลชของรุ่นนี้ — กด 'แก้ไข' ข้างช่องโปรไฟล์เพื่อสร้าง (ใส่ค่าจากข้อมูลจริงของกล่อง)");
                return false;
            }
            var er = new List<string>();
            var wr = new List<string>();
            curProf.Check(forWrite, er, wr);
            if (er.Count > 0)
            {
                Log("โปรไฟล์ '" + curProf.Name + "' ยังใช้ไม่ได้:");
                foreach (var x in er)
                    Log("  • " + x);
                return false;
            }
            foreach (var x in wr)
                Log("  เตือน: " + x);
            return true;
        }

        private bool ConnectedForProfile()
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return false;
            }
            if (!ReferenceEquals(connProf, curProf))
            {
                Log("เปลี่ยนโปรไฟล์หลังเชื่อมต่อ — กดตัดการเชื่อมต่อแล้วเชื่อมต่อใหม่ก่อน");
                return false;
            }
            return true;
        }

        private void OnReadFlash(object s, EventArgs e)
        {
            if (busy)
                return;
            if (!RequireLicense())
                return;
            if (!ProfileReady(false) || !ConnectedForProfile())
                return;
            var p = curProf;
            busy = true;
            try
            {
                Log(Constants.vbCrLf + "[ดูดไฟล์] โปรไฟล์ " + p.Name + " · " + p.Dialect + " · " + p.Regions.Count + " region · " + p.ImageSize.ToString("N0") + " bytes");
                if (!EnterSession(p.ReadSession, "read"))
                    return;
                if (p.ReadNeedsSec && !SecurityAccess(p))
                    return;
                string sw = ReadSwNumber(p);
                if (!string.IsNullOrEmpty(sw))
                    Log("  Software Number: " + sw);
                byte[] img = ReadImage(p, "กำลังดูดไฟล์");
                if (img is null)
                {
                    Log("  ดูดไฟล์ไม่สำเร็จ");
                    return;
                }
                SetProgress("ดูดไฟล์เสร็จ", 100);
                Log("  ดูดครบ " + img.Length.ToString("N0") + " bytes · CRC32 " + BinTools.Crc32(img).ToString("X8"));
                var d = new SaveFileDialog();
                d.Filter = "ECU bin (*.bin)|*.bin";
                d.FileName = FlashProfiles.SafeFileName(p.Name + (!string.IsNullOrEmpty(sw) ? "_" + sw : "") + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm")) + ".bin";
                if (d.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllBytes(d.FileName, img);
                    fileBuf = img;
                    fileName = d.FileName;
                    Log("  บันทึก -> " + d.FileName);
                    Hist.Add("ดูดไฟล์ [" + p.Name + "] " + img.Length + " bytes -> " + d.FileName);
                }
            }
            catch (Exception ex)
            {
                Log("  ผิดพลาด: " + ex.Message);
            }
            finally
            {
                busy = false;
                SetProgress("พร้อม", 0);
            }
        }

        private void OnWriteFlash(object s, EventArgs e)
        {
            if (busy)
                return;
            if (!RequireLicense())
                return;
            if (!ProfileReady(true) || !ConnectedForProfile())
                return;
            var p = curProf;
            var od = new OpenFileDialog();
            od.Filter = "ECU bin (*.bin;*.ori)|*.bin;*.ori|ทุกไฟล์|*.*";
            if (od.ShowDialog() != DialogResult.OK)
                return;
            byte[] data = File.ReadAllBytes(od.FileName);

            // ---- ตรวจก่อนอัด ----
            Log(Constants.vbCrLf + "[ตรวจก่อนอัด] " + Path.GetFileName(od.FileName));
            long need = p.FileSize > 0L ? p.FileSize : p.ImageSize;
            if (data.Length != need)
            {
                Log("  ✗ ขนาดไฟล์ " + data.Length.ToString("N0") + " bytes ไม่ตรงกับโปรไฟล์ (" + need.ToString("N0") + " bytes) — หยุด");
                JfMsg.Show("ขนาดไฟล์ไม่ตรงกับโปรไฟล์ของรุ่นนี้" + Constants.vbCrLf + "ไฟล์: " + data.Length.ToString("N0") + " bytes · ต้องเป็น: " + need.ToString("N0") + " bytes" + Constants.vbCrLf + "อาจเป็นไฟล์ผิดรุ่น — ไม่อัด", "ไฟล์ไม่ตรง", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Log("  ✓ ขนาดไฟล์ตรง");
            if (data.Length < p.ImageSize)
            {
                Log("  ✗ ไฟล์สั้นกว่า region ในโปรไฟล์ — หยุด");
                return;
            }
            double v = dev.ReadVBatt();
            if (v < 0d)
            {
                if (JfMsg.Show("อ่านโวลต์จากสายไม่ได้" + Constants.vbCrLf + "ต่อชาร์จแบต/ตรวจโวลต์ด้วยมิเตอร์ให้ได้ ≥ " + p.MinVolt.ToString("0.0") + " V ก่อน — ทำต่อหรือไม่?", "โวลต์", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
                Log("  ! อ่านโวลต์ไม่ได้ (ผู้ใช้ยืนยันเอง)");
            }
            else if (v < p.MinVolt)
            {
                Log("  ✗ โวลต์ " + v.ToString("0.0") + " V ต่ำกว่า " + p.MinVolt.ToString("0.0") + " V — หยุด (ต่อเครื่องชาร์จก่อน)");
                JfMsg.Show("โวลต์แบต " + v.ToString("0.0") + " V ต่ำเกินไป (ต้อง ≥ " + p.MinVolt.ToString("0.0") + " V)" + Constants.vbCrLf + "ต่อเครื่องชาร์จ/แหล่งจ่ายไฟก่อนอัด", "โวลต์ต่ำ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            else
            {
                Log("  ✓ โวลต์ " + v.ToString("0.0") + " V");
            }
            string swEcu = "";
            try
            {
                if (EnterSession(p.ReadSession, "read"))
                    swEcu = ReadSwNumber(p);
            }
            catch
            {
            }
            string swNote = "";
            if (string.IsNullOrEmpty(swEcu))
            {
                swNote = "อ่าน Software Number จากกล่องไม่ได้";
                Log("  ! " + swNote);
            }
            else if (ContainsAscii(data, swEcu))
            {
                Log("  ✓ Software Number ตรง: " + swEcu);
            }
            else
            {
                swNote = "Software Number กล่อง (" + swEcu + ") ไม่พบในไฟล์ — อาจเป็นไฟล์ของ SW อื่น";
                Log("  ! " + swNote);
            }
            string msg = "อัดไฟล์ลงกล่องจริง" + Constants.vbCrLf + Constants.vbCrLf + "โปรไฟล์: " + p.Name + Constants.vbCrLf + "ไฟล์: " + Path.GetFileName(od.FileName) + " (" + data.Length.ToString("N0") + " bytes)" + Constants.vbCrLf + "Region: " + p.Regions.Count + (p.VerifyAfterWrite ? " · อ่านกลับเทียบหลังอัด" : "") + Constants.vbCrLf;
            if (!string.IsNullOrEmpty(swNote))
                msg += Constants.vbCrLf + "⚠️ " + swNote + Constants.vbCrLf;
            msg += Constants.vbCrLf + "ระหว่างอัด ห้ามดับสวิตช์/ถอดสาย · ยืนยันหรือไม่?";
            if (JfMsg.Show(msg, "ยืนยันอัดไฟล์", MessageBoxButtons.YesNo, !string.IsNullOrEmpty(swNote) ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes)
            {
                Log("  ยกเลิก");
                return;
            }
            bool lockIt = false;
            if (p.LockRoutine != 0)
            {
                lockIt = JfMsg.Show("ล็อคการอ่าน ECU หลังอัดเสร็จหรือไม่?" + Constants.vbCrLf + "(กันคนอื่นดูดไฟล์จูนออกไป)", "ล็อคการอ่าน", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            }

            busy = true;
            bool started = false;
            bool finished = false;
            try
            {
                Log(Constants.vbCrLf + "[อัดไฟล์] " + p.Name);
                if (p.PreProg && !p.IsKwp)
                {
                    Uds(new byte[] { 0x10, 0x3 }, 2000);
                    Uds(new byte[] { 0x85, 0x2 }, 1500);
                    Uds(new byte[] { 0x28, 0x3, 0x1 }, 1500);
                }
                if (!EnterSession(p.ProgSession, "programming"))
                    return;
                if (!SecurityAccess(p))
                {
                    Log("  ปลดล็อกไม่ผ่าน — หยุดก่อนแตะหน่วยความจำ (กล่องยังปลอดภัย)");
                    return;
                }
                int na = p.Alfid & 0xF;
                int ns = p.Alfid >> 4 & 0xF;
                long total = 0L;
                foreach (var rg in p.Regions)
                    total += rg.Size;
                long done = 0L;
                foreach (var rg in p.Regions)
                {
                    Log("  region 0x" + rg.Addr.ToString("X") + " ขนาด 0x" + rg.Size.ToString("X"));
                    // erase
                    SetProgress("กำลังลบหน่วยความจำ", (int)(done * 100L / total));
                    started = true;
                    bool eraseOk = true;
                    if (!string.IsNullOrEmpty(p.EraseRaw))
                    {
                        eraseOk = RunRaw(p.EraseRaw, p, rg, "erase");
                    }
                    else if (p.EraseRoutine != 0)
                    {
                        byte[] prm = null;
                        if (p.EraseWithRange)
                        {
                            var l = new List<byte>() { p.Alfid };
                            l.AddRange(AddrN(rg.Addr, na));
                            l.AddRange(AddrN(rg.Size, ns));
                            prm = l.ToArray();
                        }
                        eraseOk = RunRoutine(p.EraseRoutine, prm, "erase");
                    }
                    if (!eraseOk)
                        throw new Exception("ลบหน่วยความจำไม่ผ่าน");
                    // download
                    var req = new List<byte>() { 0x34 };
                    if (p.IsKwp)
                    {
                        req.AddRange(AddrN(rg.Addr, 3));
                        req.Add(p.Dfi);
                        req.AddRange(AddrN(rg.Size, 3));
                    }
                    else
                    {
                        req.Add(p.Dfi);
                        req.Add(p.Alfid);
                        req.AddRange(AddrN(rg.Addr, na));
                        req.AddRange(AddrN(rg.Size, ns));
                    }
                    byte[] rd = Uds(req.ToArray(), 5000);
                    if (rd is null)
                        throw new Exception("RequestDownload (34) ไม่ผ่าน: " + NrcText());
                    int maxBlk = ParseMaxBlock(rd, p.IsKwp);
                    int chunk = p.IsKwp ? maxBlk > 1 ? maxBlk - 1 : UDS_BLK : maxBlk > 2 ? maxBlk - 2 : UDS_BLK;
                    chunk = Math.Min(chunk, 4000);
                    Log("    บล็อกละ " + chunk + " bytes");
                    byte bsc = 1;
                    int off = 0;
                    while (off < rg.Size)
                    {
                        int n = (int)Math.Min(chunk, rg.Size - off);
                        var m = new List<byte>(n + 2);
                        m.Add(0x36);
                        if (!p.IsKwp)
                            m.Add(bsc);
                        for (int i = 0, loopTo = n - 1; i <= loopTo; i++)
                            m.Add(data[(int)rg.FileOff + off + i]);
                        byte[] r = Uds(m.ToArray(), 8000);
                        if (r is null)
                            throw new Exception("TransferData หยุดที่ 0x" + (rg.Addr + (uint)off).ToString("X") + ": " + NrcText());
                        off += n;
                        bsc = (byte)(bsc + 1 & 0xFF);
                        SetProgress("กำลังอัดไฟล์", (int)((done + off) * 100L / total));
                        Application.DoEvents();
                    }
                    if (Uds(new byte[] { 0x37 }, 5000) is null)
                        throw new Exception("RequestTransferExit (37) ไม่ผ่าน: " + NrcText());
                    done += rg.Size;
                }
                // check
                SetProgress("กำลังตรวจสอบ", 100);
                if (!string.IsNullOrEmpty(p.CheckRaw))
                {
                    if (!RunRaw(p.CheckRaw, p, p.Regions[0], "check"))
                        throw new Exception("ตรวจหลังเขียน (check) ไม่ผ่าน");
                }
                else if (p.CheckRoutine != 0)
                {
                    if (!RunRoutine(p.CheckRoutine, null, "check"))
                        throw new Exception("ตรวจหลังเขียน (check) ไม่ผ่าน");
                }
                if (lockIt)
                    RunRoutine(p.LockRoutine, null, "lock-read");
                finished = true;
                if (p.ResetAfter)
                    Uds(new byte[] { 0x11, 0x1 }, 3000);
                if (p.PreProg && !p.IsKwp)
                {
                    Uds(new byte[] { 0x28, 0x0, 0x1 }, 1500);
                    Uds(new byte[] { 0x85, 0x1 }, 1500);
                }
                Log("  อัดครบ " + done.ToString("N0") + " bytes");
                Hist.Add("อัดไฟล์ [" + p.Name + "] " + done + " bytes <- " + od.FileName);

                // ---- อ่านกลับเทียบ ----
                if (p.VerifyAfterWrite)
                {
                    Log("[ตรวจซ้ำ] อ่านกลับมาเทียบ...");
                    int t0 = Environment.TickCount;
                    while (Environment.TickCount - t0 < 3000)
                    {
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(100);
                    }
                    byte[] back = null;
                    if (EnterSession(p.ReadSession, "read") && (!p.ReadNeedsSec || SecurityAccess(p)))
                        back = ReadImage(p, "กำลังตรวจซ้ำ");
                    if (back is null)
                    {
                        Log("  ! อ่านกลับไม่ได้ — ตรวจซ้ำไม่ได้ (การอัดจบแล้ว ลองดูดไฟล์เทียบเองอีกครั้ง)");
                    }
                    else
                    {
                        int bad = 0;
                        long firstBad = -1;
                        foreach (var rg in p.Regions)
                        {
                            for (int i = 0, loopTo1 = (int)rg.Size - 1; i <= loopTo1; i++)
                            {
                                if (back[(int)rg.FileOff + i] != data[(int)rg.FileOff + i])
                                {
                                    bad += 1;
                                    if (firstBad < 0L)
                                        firstBad = rg.Addr + i;
                                }
                            }
                        }
                        if (bad == 0)
                        {
                            Log("  ✓ ตรงทุกไบต์");
                        }
                        else
                        {
                            Log("  ✗ ไม่ตรง " + bad.ToString("N0") + " bytes (แรกสุด 0x" + firstBad.ToString("X") + ")");
                            JfMsg.Show("อ่านกลับแล้วข้อมูลไม่ตรงกับไฟล์ " + bad.ToString("N0") + " bytes" + Constants.vbCrLf + "ห้ามดับสวิตช์ — อัดซ้ำอีกครั้งทันที", "ตรวจซ้ำไม่ผ่าน", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                SetProgress("อัดไฟล์เสร็จ", 100);
            }
            catch (Exception ex)
            {
                Log("  ✗ ผิดพลาด: " + ex.Message);
                if (started && !finished)
                {
                    Log("  !!! อัดค้างกลางทาง — ห้ามดับสวิตช์/ถอดสาย · กดอัดไฟล์ซ้ำทันที");
                    JfMsg.Show("อัดไฟล์ไม่จบ: " + ex.Message + Constants.vbCrLf + Constants.vbCrLf + "ห้ามดับสวิตช์หรือถอดสาย" + Constants.vbCrLf + "ตรวจไฟ/สาย แล้วกด 'อัดไฟล์' ซ้ำทันที", "อัดค้าง", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                busy = false;
                SetProgress("พร้อม", 0);
            }
        }

        // ----- โปรไฟล์: เลือก / แก้ไข -----
        private void ReloadProfiles(string selectName)
        {
            profList = FlashProfiles.LoadAll();
            cboProf.Items.Clear();
            cboProf.Items.Add("(ไม่มีโปรไฟล์)");
            foreach (var p in profList)
                cboProf.Items.Add(p.Name);
            int idx = 0;
            if (!string.IsNullOrEmpty(selectName))
            {
                for (int i = 0, loopTo = profList.Count - 1; i <= loopTo; i++)
                {
                    if (string.Equals(profList[i].Name, selectName, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i + 1;
                        break;
                    }
                }
            }
            else if (curMod is not null)
            {
                for (int i = 0, loopTo1 = profList.Count - 1; i <= loopTo1; i++)
                {
                    if (profList[i].MatchesModel(curMod.Label))
                    {
                        idx = i + 1;
                        break;
                    }
                }
            }
            cboProf.SelectedIndex = idx;
        }

        private void OnProfChanged(object s, EventArgs e)
        {
            int i = cboProf.SelectedIndex;
            curProf = i >= 1 && i <= profList.Count ? profList[i - 1] : null;
            if (curProf is null)
            {
                lblProfState.Text = "ยังไม่มีโปรไฟล์ — ดูด/อัดไม่ได้";
                lblProfState.ForeColor = Color.FromArgb(230, 170, 70);
                return;
            }
            var er = new List<string>();
            var wr = new List<string>();
            curProf.Check(true, er, wr);
            if (er.Count == 0)
            {
                lblProfState.Text = "✓ พร้อม · " + curProf.Regions.Count + " region · " + curProf.ImageSize.ToString("N0") + " B";
                lblProfState.ForeColor = Color.FromArgb(120, 230, 160);
            }
            else
            {
                lblProfState.Text = "✗ ยังไม่พร้อม (" + er.Count + " ข้อ) — กดแก้ไข";
                lblProfState.ForeColor = Color.FromArgb(255, 150, 120);
            }
        }

        private void OnEditProfile(object s, EventArgs e)
        {
            string pth;
            string text;
            if (curProf is not null)
            {
                pth = curProf.FilePath;
                text = File.ReadAllText(pth, Encoding.UTF8);
            }
            else
            {
                string model = curMod is not null ? curMod.Label : "รุ่นใหม่";
                string brand = cboBrand.SelectedItem is not null ? Conversions.ToString(cboBrand.SelectedItem) : "";
                string nm = (brand + " " + model).Trim();
                pth = Path.Combine(FlashProfiles.UserDir(), FlashProfiles.SafeFileName(nm) + ".jfp");
                if (File.Exists(pth))
                {
                    text = File.ReadAllText(pth, Encoding.UTF8);
                }
                else
                {
                    text = FlashProfiles.Template(nm, model, curMod is null || curMod.Protocol == J2534Device.ISO15765);
                }
            }
            using (var f = new ProfileEditForm(pth, text))
            {
                f.ShowDialog();
                if (f.Saved)
                {
                    var p = FlashProfile.Load(pth);
                    ReloadProfiles(p.Name);
                    Log("บันทึกโปรไฟล์: " + p.Name);
                }
            }
        }

        // ----- ไฟล์ -----
        private void OnOpenFile(object s, EventArgs e)
        {
            var d = new OpenFileDialog();
            d.Filter = "ECU bin (*.bin;*.ori;*.*)|*.bin;*.ori;*.*";
            if (d.ShowDialog() != DialogResult.OK)
                return;
            fileName = d.FileName;
            fileBuf = File.ReadAllBytes(fileName);
            Log(Constants.vbCrLf + "เปิดไฟล์: " + Path.GetFileName(fileName) + " (" + fileBuf.Length.ToString("N0") + " bytes)");
        }
        private void OnSaveFile(object s, EventArgs e)
        {
            if (fileBuf is null)
            {
                Log("ยังไม่ได้เปิดไฟล์");
                return;
            }
            var d = new SaveFileDialog();
            d.Filter = "ECU bin (*.bin)|*.bin";
            d.FileName = "out.bin";
            if (d.ShowDialog() != DialogResult.OK)
                return;
            File.WriteAllBytes(d.FileName, fileBuf);
            Log("บันทึก: " + d.FileName);
        }
        private void OnFileInfo(object s, EventArgs e)
        {
            if (fileBuf is null)
            {
                Log("ยังไม่ได้เปิดไฟล์");
                return;
            }
            Log(Constants.vbCrLf + "===== ข้อมูลไฟล์ =====");
            Log("ขนาด : " + fileBuf.Length.ToString("N0") + " bytes");
            Log("CRC32: " + BinTools.Crc32(fileBuf).ToString("X8") + "   Sum16: " + BinTools.Sum16(fileBuf).ToString("X4"));
            Log("MD5  : " + BinTools.Md5Hex(fileBuf));
            var ids = BinTools.ExtractIds(fileBuf);
            Log("รหัสที่พบ (" + ids.Count + "):");
            int n = 0;
            foreach (var line in ids)
            {
                Log("  " + line);
                n += 1;
                if (n >= 30)
                    break;
            }
        }
        private void OnFixChecksum(object s, EventArgs e)
        {
            if (fileBuf is null)
            {
                Log("ยังไม่ได้เปิดไฟล์");
                return;
            }
            Log(Constants.vbCrLf + "[Checksum] Sum16 ปัจจุบัน = " + BinTools.Sum16(fileBuf).ToString("X4"));
            Log("สูตร checksum ต่างตามรุ่นกล่อง บอกตำแหน่ง + ช่วงคำนวณ ผมใส่สูตรให้ตรงรุ่น");
        }

        // ===================== Entry point (อยู่ใน MainForm) =====================
        [STAThread()]
        public static void Main()
        {
            try
            {
                Application.EnableVisualStyles();
                using (var sp = new SplashForm())
                {
                    sp.ShowDialog();
                }
                // ไม่ล็อกการเปิดโปรแกรม: เข้าได้ในโหมดทดลอง (ดูด/อัดถูกล็อกจนกว่าจะเปิด License ที่ ตั้งค่า -> License)
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                JfMsg.Show(ex.ToString(), "Jet Flash — Error");
            }
        }
    }

}