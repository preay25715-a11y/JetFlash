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

    public class MainForm : Form
    {
        private J2534Device dev;
        private ComboBox cboIface;
        private Panel pnlLeft;
        private readonly List<Label> tabLbls = new List<Label>();
        private static readonly string UiFont = PickUiFont();
        private TextBox dtcBox;
        private readonly Dictionary<string, List<ModuleCfg>> catalog = new Dictionary<string, List<ModuleCfg>>();
        private PillLabel pillVolt;
        private PillLabel pillLic;
        private PillLabel pillConn;
        private Panel brandHost;
        private Panel cardHost;
        private Label lblFileStat;
        private string curBrand;
        private readonly List<string> brandOrder = new List<string>();
        private readonly List<BrandPill> brandPills = new List<BrandPill>();
        private readonly List<ModuleCard> cards = new List<ModuleCard>();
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
            Size = new Size(1120, 740);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(8, 13, 26);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            ResizeRedraw = true;
            MinimumSize = new Size(1020, 660);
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
            BackColor = Theme.Bg;

            // ===== หัวโปรแกรม: ป้ายโวลต์ / License / สถานะ (ขวาบน) =====
            pillConn = MakePill("● ยังไม่เชื่อมต่อ", 150, Theme.Warn, true, Color.White);
            pillLic = MakePill("License: -", 180, Theme.Line, false, Theme.Cyan);
            pillVolt = MakePill("⚡ โวลต์ --.- V", 140, Theme.Line, false, Theme.Cyan);

            int top = 78;
            int bottom = ClientSize.Height - 74;

            // ===== ซ้าย: ปุ่มยี่ห้อ =====
            brandHost = new Panel();
            brandHost.SetBounds(14, top, 106, bottom - top);
            brandHost.BackColor = Theme.Bg;
            brandHost.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            brandHost.AutoScroll = true;
            Controls.Add(brandHost);

            // ===== ซ้าย: การ์ดโมดูล =====
            var modFrame = new RoundPanel();
            modFrame.SetBounds(126, top, 214, bottom - top);
            modFrame.Fill = Color.FromArgb(9, 13, 25);
            modFrame.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            modFrame.Padding = new Padding(6);
            Controls.Add(modFrame);
            cardHost = new Panel();
            cardHost.Dock = DockStyle.Fill;
            cardHost.BackColor = modFrame.Fill;
            cardHost.AutoScroll = true;
            modFrame.Controls.Add(cardHost);
            cardHost.Resize += (se, ev) => LayoutCards();

            // ===== ขวา: แถบปุ่มหลัก =====
            int rx = 352;
            int rw = ClientSize.Width - rx - 14;
            var tools = MakeFlow(rx, top, rw, 84);
            FlowBtn(tools, "📂  เปิดไฟล์", 112, OnOpenFile, Theme.Blue);
            FlowBtn(tools, "💾  บันทึกไฟล์", 124, OnSaveFile, Theme.Blue);
            FlowBtn(tools, "🔍  ข้อมูล ECU", 126, OnEcuInfo, Theme.Blue);
            FlowBtn(tools, "⬇  อ่าน ECU", 112, OnReadFlash, Color.FromArgb(14, 155, 214));
            FlowBtn(tools, "⚡  เขียน ECU", 116, OnWriteFlash, Color.FromArgb(150, 62, 62));
            FlowBtn(tools, "🔎  อ่าน DTC", 112, OnReadDtc, Theme.Blue);
            FlowBtn(tools, "🗑  ลบ DTC", 100, OnClearDtc, Theme.Blue);

            // ===== ขวา: อุปกรณ์ + โปรไฟล์ =====
            var conn = MakeFlow(rx, top + 88, rw, 84);
            FlowLbl(conn, "Interface:", 70);
            cboIface = ThemeCombo(conn, 0, 0, 200);
            cboIface.Margin = new Padding(0, 3, 6, 8);
            FlowBtn(conn, "รีเฟรช", 70, OnRefresh, Color.FromArgb(44, 72, 120));
            FlowBtn(conn, "เชื่อมต่อ", 96, OnConnect, Theme.Blue);
            FlowBtn(conn, "ตัดการเชื่อมต่อ", 128, OnDisconnect, Color.FromArgb(64, 80, 116));
            conn.SetFlowBreak(conn.Controls[conn.Controls.Count - 1], true);
            FlowLbl(conn, "โปรไฟล์:", 70);
            cboProf = ThemeCombo(conn, 0, 0, 200);
            cboProf.Margin = new Padding(0, 3, 6, 8);
            cboProf.SelectedIndexChanged += OnProfChanged;
            FlowBtn(conn, "แก้ไขโปรไฟล์", 112, OnEditProfile, Color.FromArgb(44, 72, 120));
            lblProfState = FlowLbl(conn, "", 260);
            lblProfState.TextAlign = ContentAlignment.MiddleLeft;

            // ===== ขวา: เครื่องมือเสริม =====
            var extra = MakeFlow(rx, top + 176, rw, 42);
            FlowBtn(extra, "ค่าสด (Live)", 112, OnLive, Color.FromArgb(20, 140, 120));
            FlowBtn(extra, "ประวัติ", 84, OnHistory, Color.FromArgb(44, 72, 120));
            FlowBtn(extra, "ข้อมูลไฟล์", 100, OnFileInfo, Color.FromArgb(44, 72, 120));
            FlowBtn(extra, "ซ่อม Checksum", 124, OnFixChecksum, Color.FromArgb(44, 72, 120));
            FlowBtn(extra, "ปลดล็อคการดูด", 128, OnUnlockRead, Color.FromArgb(110, 80, 150));

            // ===== ขวา: หลอดความคืบหน้า + หน้าต่าง log =====
            pbar = new Panel();
            pbar.SetBounds(rx, top + 222, rw, 24);
            pbar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pbar.Paint += PaintProg;
            Controls.Add(pbar);
            var conFrame = new RoundPanel();
            conFrame.SetBounds(rx, top + 254, rw, bottom - (top + 254) - 26);
            conFrame.Fill = Theme.Console;
            conFrame.Padding = new Padding(10, 8, 4, 8);
            conFrame.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(conFrame);
            con = new TextBox();
            con.Multiline = true;
            con.ReadOnly = true;
            con.ScrollBars = ScrollBars.Vertical;
            con.WordWrap = true;
            con.Font = new Font(UiFont, 9.5f);
            con.BackColor = Theme.Console;
            con.ForeColor = Color.FromArgb(200, 225, 255);
            con.BorderStyle = BorderStyle.None;
            con.Dock = DockStyle.Fill;
            conFrame.Controls.Add(con);

            // ===== แถบสถานะใต้ log =====
            lblFileStat = new Label();
            lblFileStat.SetBounds(rx + 4, bottom - 22, rw - 8, 22);
            lblFileStat.ForeColor = Theme.Dim;
            lblFileStat.BackColor = Color.Transparent;
            lblFileStat.Font = new Font(UiFont, 9f);
            lblFileStat.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblFileStat.AutoEllipsis = true;
            Controls.Add(lblFileStat);

            // ===== ท้ายโปรแกรม =====
            lblStatus = new Label();
            lblStatus.SetBounds(20, ClientSize.Height - 46, 520, 26);
            lblStatus.ForeColor = Theme.Dim;
            lblStatus.BackColor = Color.Transparent;
            lblStatus.Font = new Font(UiFont, 9f);
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(lblStatus);
            var bUpd = NiceButton("ตรวจอัปเดต", ClientSize.Width - 278, ClientSize.Height - 50, 128, OnCheckUpdate, Color.FromArgb(44, 72, 120));
            bUpd.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            var bSet = NiceButton("ตั้งค่า", ClientSize.Width - 142, ClientSize.Height - 50, 128, OnSettings, Theme.Blue);
            bSet.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            BuildCatalog();
            BuildBrandPills();
            RefreshStatus();
            UpdateFileStatus();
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
            Log("เลือกยี่ห้อ → โมดูลทางซ้าย แล้วกดเชื่อมต่อ");
            if (brandOrder.Count > 0)
                SelectBrand(brandOrder[0]);
            OnRefresh(null, null);
        }

        // ---------- ตัวช่วยสร้าง UI ----------
        private PillLabel MakePill(string text, int w, Color border, bool solid, Color fore)
        {
            var p = new PillLabel();
            p.Text = text;
            p.Border = border;
            p.Solid = solid;
            p.ForeColor = fore;
            p.Font = new Font(UiFont, 9f, solid ? FontStyle.Bold : FontStyle.Regular);
            p.Size = new Size(w, 28);
            p.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(p);
            return p;
        }
        private FlowLayoutPanel MakeFlow(int x, int y, int w, int h)
        {
            var f = new FlowLayoutPanel();
            f.SetBounds(x, y, w, h);
            f.BackColor = Theme.Bg;
            f.WrapContents = true;
            f.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(f);
            return f;
        }
        private Button FlowBtn(FlowLayoutPanel f, string text, int w, EventHandler h, Color col)
        {
            var b = NiceBtnIn(f, text, 0, 0, w, h, col);
            b.Margin = new Padding(0, 0, 8, 8);
            return b;
        }
        private Label FlowLbl(FlowLayoutPanel f, string text, int w)
        {
            var l = new Label();
            l.Text = text;
            l.ForeColor = Theme.Dim;
            l.BackColor = Color.Transparent;
            l.Font = new Font(UiFont, 9.5f);
            l.Size = new Size(w, 34);
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Margin = new Padding(0, 0, 6, 8);
            f.Controls.Add(l);
            return l;
        }

        // ---------- ยี่ห้อ / โมดูล ----------
        private void BuildBrandPills()
        {
            brandHost.Controls.Clear();
            brandPills.Clear();
            int y = 0;
            foreach (var br in brandOrder)
            {
                var p = new BrandPill();
                p.Text = br;
                p.Font = new Font(UiFont, 8.5f, FontStyle.Bold);
                p.SetBounds(0, y, 100, 32);
                p.Click += (se, ev) => SelectBrand(((BrandPill)se).Text);
                brandHost.Controls.Add(p);
                brandPills.Add(p);
                y += 38;
            }
        }

        private void SelectBrand(string br)
        {
            if (busy || !catalog.ContainsKey(br))
                return;
            curBrand = br;
            foreach (var p in brandPills)
            {
                p.Active = p.Text == br;
                p.Invalidate();
            }
            cardHost.SuspendLayout();
            cardHost.Controls.Clear();
            cards.Clear();
            var list = catalog[br];
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                var c = new ModuleCard();
                c.Title = m.Label;
                c.Font = new Font(UiFont, 9f, FontStyle.Bold);
                c.ChipFont = new Font(UiFont, 8f);
                c.Chips.Add(m.Protocol == J2534Device.ISO15765 ? "CAN " + m.Baud / 1000 + "k" : "K-Line Pin 7");
                if (!string.IsNullOrEmpty(m.Chip))
                    c.Chips.Add(m.Chip);
                c.Tag = i;
                c.Click += (se, ev) => SelectModel((int)((ModuleCard)se).Tag);
                cardHost.Controls.Add(c);
                cards.Add(c);
            }
            cardHost.ResumeLayout();
            LayoutCards();
            if (list.Count > 0)
                SelectModel(0);
        }

        private void LayoutCards()
        {
            if (cardHost is null)
                return;
            int w = cardHost.ClientSize.Width - 2;
            if (w < 60)
                return;
            int y = cardHost.AutoScrollPosition.Y + 2;
            foreach (var c in cards)
            {
                int h = c.MeasureHeight(w);
                c.SetBounds(1, y, w, h);
                y += h + 8;
            }
        }

        private void SelectModel(int idx)
        {
            if (busy || curBrand is null || !catalog.ContainsKey(curBrand) || idx < 0 || idx >= catalog[curBrand].Count)
                return;
            curMod = catalog[curBrand][idx];
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Selected = i == idx;
                cards[i].Invalidate();
            }
            string pn = curMod.Protocol == J2534Device.ISO15765 ? "CAN 500k" : "K-Line 10400";
            Log("เลือกโมดูล: " + curMod.Label + "  [" + pn + " · " + curMod.Chip + "]");
            if (cboProf is not null)
                ReloadProfiles("");
            UpdateFileStatus();
        }

        // แถบสถานะใต้ log: ไฟล์ / ขนาด / CRC32 / โมดูล
        private void UpdateFileStatus()
        {
            if (lblFileStat is null)
                return;
            string f = fileBuf is null ? "—" : Path.GetFileName(fileName ?? "");
            string sz = fileBuf is null ? "—" : fileBuf.Length.ToString("N0") + " B";
            string crc = fileBuf is null ? "—" : BinTools.Crc32(fileBuf).ToString("X8");
            string md = curMod is null ? "—" : curMod.Label;
            lblFileStat.Text = "ไฟล์: " + f + "      ขนาด: " + sz + "      CRC32: " + crc + "      โมดูล: " + md;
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
            // ป้ายหัวโปรแกรม (ขวาบน ก่อนปุ่มย่อ/ขยาย/ปิด)
            if (pillConn is not null)
            {
                int px = btnMin.Left - 14;
                int py = 18;
                foreach (var pl in new[] { pillConn, pillLic, pillVolt })
                {
                    px -= pl.Width;
                    pl.Location = new Point(px, py);
                    px -= 10;
                }
            }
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
            allBtns.Add(b);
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
            bool en = b.Enabled;
            var top = en ? Shade(st.Base, st.Hover ? 1.35d : 1.12d) : Shade(st.Base, 0.55d);
            var bot = en ? Shade(st.Base, st.Hover ? 1.05d : 0.82d) : Shade(st.Base, 0.45d);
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
            TextRenderer.DrawText(g, st.Text, b.Font, b.ClientRectangle, en ? Color.White : Color.FromArgb(140, 160, 185), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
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
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(ClientRectangle, Color.FromArgb(13, 22, 40), Color.FromArgb(7, 12, 24), 90.0f))
            {
                g.FillRectangle(b, ClientRectangle);
            }
            // header (สเกลตาม uiScale)
            float u = uiScale;
            int hh = (int)Math.Round(62f * u);
            var hdr = new Rectangle(0, 0, ClientSize.Width, hh);
            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(hdr, Color.FromArgb(19, 35, 64), Color.FromArgb(13, 22, 40), 0.0f))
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
            // ชื่อ: JET (ฟ้าอ่อน) FLASH (ฟ้า) + ร้าน
            using (var f = new Font("Segoe UI", 19f * u, FontStyle.Bold))
            {
                float x0 = 72f * u, y0 = 10f * u;
                TextRenderer.DrawText(g, "JET", f, new Point((int)x0, (int)y0), Theme.Cyan, TextFormatFlags.NoPadding);
                int wj = TextRenderer.MeasureText(g, "JET ", f, Size.Empty, TextFormatFlags.NoPadding).Width;
                TextRenderer.DrawText(g, "FLASH", f, new Point((int)x0 + wj, (int)y0), Theme.Line, TextFormatFlags.NoPadding);
                int wf = TextRenderer.MeasureText(g, "FLASH", f, Size.Empty, TextFormatFlags.NoPadding).Width;
                using (var ft = new Font(UiFont, 9f * u, FontStyle.Bold))
                    TextRenderer.DrawText(g, AppInfo.SHOP + " · V" + AppInfo.VERSION, ft, new Point((int)x0 + wj + wf + 10, (int)(y0 + 12f * u)), Theme.Dim, TextFormatFlags.NoPadding);
            }
            // เส้นท้ายโปรแกรม + กรอบนอก
            using (var pen = new Pen(Color.FromArgb(70, 45, 140, 255)))
                g.DrawLine(pen, 0, ClientSize.Height - 56, ClientSize.Width, ClientSize.Height - 56);
            if (WindowState != FormWindowState.Maximized)
                using (var pen = new Pen(Theme.Line, 2f))
                    g.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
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
            if (con.InvokeRequired)
            {
                try { con.BeginInvoke(new Action(() => Log(s))); } catch (InvalidOperationException) { }
                return;
            }
            con.AppendText(s + "\r\n");
            con.SelectionStart = con.TextLength;
            con.ScrollToCaret();
        }

        // เมนูยี่ห้อ -> โมดูล (อิงรูป ASJ)
        private void AddCat(string brand, string label, uint proto, uint baud, string chip)
        {
            if (!catalog.ContainsKey(brand))
            {
                catalog[brand] = new List<ModuleCfg>();
                brandOrder.Add(brand);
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
            Log("\r\n" + "[อัปเดต] กำลังตรวจเวอร์ชันล่าสุด...");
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
            if (pbar.InvokeRequired)
            {
                try { pbar.BeginInvoke(new Action(() => SetProgress(label, pct))); } catch (InvalidOperationException) { }
                return;
            }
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
            pillLic.Text = "License: " + Lic.LicenseExpiry();
            pillLic.ForeColor = Lic.IsLicensed() ? Theme.Ok : Theme.Warn;
            pillLic.Border = Lic.IsLicensed() ? Theme.Line : Theme.Warn;
            pillLic.Invalidate();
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
            JfMsg.Show("ติดต่อ " + Config.GetVal("SHOP", AppInfo.SHOP) + "\r\n" + "\r\n" + "LINE: " + Config.GetVal("LINE", "Preawtuner") + "\r\n" + "โทร: " + Config.GetVal("PHONE", "0870656088") + "\r\n" + "\r\n" + "License: " + Lic.LicenseExpiry(), "ติดต่อร้าน", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnVTick(object s, EventArgs e)
        {
            bool conn = dev is not null && dev.IsConnected;
            if (pillConn is not null)
            {
                string t = conn ? "● เชื่อมต่อแล้ว" : "● ยังไม่เชื่อมต่อ";
                if (pillConn.Text != t)
                {
                    pillConn.Text = t;
                    pillConn.Border = conn ? Theme.Ok : Theme.Warn;
                    pillConn.Invalidate();
                }
            }
            if (busy) return;   // งานเบื้องหลังใช้สายอยู่ — ห้ามส่งคำสั่งซ้อน
            if (conn && dev.IsKLine)
                dev.KeepAliveK();   // K-line: กันกล่องตัดการเชื่อมต่อเมื่อเงียบ
            if (conn)
            {
                double v = dev.ReadVBatt();
                if (v >= 0d)
                    pillVolt.Text = "⚡ โวลต์ " + v.ToString("0.0") + " V";
                else
                    pillVolt.Text = "⚡ โวลต์ --.- V";
            }
            else
            {
                pillVolt.Text = "⚡ โวลต์ --.- V";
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
                    else
                    {
                        dev.KInit = curProf.KInit;
                        dev.KTarget = curProf.KTarget;
                        dev.KSource = curProf.KSource;
                        dev.K5Addr = curProf.K5Addr;
                    }
                }
                else
                {
                    dev.KInit = "FAST";
                    dev.KTarget = 0x11;
                    dev.KSource = 0xF1;
                    dev.K5Addr = 0x33;
                }
                dev.OpenConnect(proto, baud);
                connProf = curProf;
                string pn = proto == J2534Device.ISO15765 ? "CAN " + baud / 1000L + "k " + dev.TxId.ToString("X3") + "/" + dev.RxId.ToString("X3") : "K-Line " + baud;
                if (proto == J2534Device.ISO14230)
                    pn += " · " + dev.KTarget.ToString("X2") + "/" + dev.KSource.ToString("X2");
                Log("เชื่อมต่อ " + ifaceList[cboIface.SelectedIndex].Key + " สำเร็จ — " + curMod.Label + " [" + pn + "]" + (curProf is not null ? " · โปรไฟล์ " + curProf.Name : ""));
                if (proto == J2534Device.ISO14230)
                {
                    if (dev.KInitOk)
                    {
                        Log("  K-line: " + dev.KInitInfo);
                    }
                    else
                    {
                        Log("  ! K-line: " + dev.KInitInfo);
                        Log("    เช็ค: เปิดกุญแจ ON · สายขา 7 (K-line) · ลอง KInit=5BAUD หรือ KTarget อื่นในโปรไฟล์");
                    }
                }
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
                pillVolt.Text = "⚡ โวลต์ --.- V";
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
                    sb.Append((char)(c));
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
            RunJob("ecuinfo", () =>
            {
            try
            {
                Log("\r\n" + "[ข้อมูล ECU] กำลังอ่าน...");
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
            });
        }

        // ----- DTC -----
        private void OnReadDtc(object s, EventArgs e)
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return;
            }
            RunJob("readdtc", () =>
            {
            try
            {
                Log("\r\n" + "[อ่าน DTC]");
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
            });
        }

        private void OnClearDtc(object s, EventArgs e)
        {
            if (!dev.IsConnected)
            {
                Log("ยังไม่ได้เชื่อมต่อ");
                return;
            }
            RunJob("cleardtc", () =>
            {
            try
            {
                Log("\r\n" + "[ลบ DTC]");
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
            });
        }

        // ===================== ดูด/อัด ตาม Flash Profile =====================
        private const int UDS_BLK = 256;         // ขนาดบล็อก fallback ถ้ากล่องไม่บอก maxNumberOfBlockLength
        // ===================== งานเบื้องหลัง (หน้าต่างไม่ค้างระหว่างคุยกับกล่อง) =====================
        private volatile bool busy = false;
        private readonly List<Button> allBtns = new List<Button>();
        private static readonly HashSet<string> freeDuringJob = new HashSet<string> { "บันทึกไฟล์", "ข้อมูลไฟล์", "ประวัติ" };

        // รันงานคุยกับกล่องบนเธรดแยก · ระหว่างทำงานปิดปุ่มที่เกี่ยวกับกล่อง
        private bool RunJob(string name, Action work)
        {
            if (busy) { Log("กำลังทำงานอื่นกับกล่องอยู่ — รอให้เสร็จก่อน"); return false; }
            busy = true;
            SetUiBusy(true);
            var t = new Thread(() =>
            {
                try { work(); }
                catch (Exception ex) { Log("  ผิดพลาด: " + ex.Message); }
                finally
                {
                    busy = false;
                    OnUi(() => { SetUiBusy(false); SetProgress("พร้อม", 0); });
                }
            });
            t.IsBackground = true;
            t.Name = "JetFlash-" + name;
            t.Start();
            return true;
        }
        private void OnUi(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }
            else a();
        }
        private T OnUiWait<T>(Func<T> f)
        {
            if (InvokeRequired) return (T)Invoke(f);
            return f();
        }
        // กล่องข้อความจากเธรดงาน (รอคำตอบ)
        private DialogResult MsgUI(string text, string title, MessageBoxButtons b, MessageBoxIcon i)
        {
            return OnUiWait(() => JfMsg.Show(text, title, b, i));
        }
        private void SetUiBusy(bool on)
        {
            foreach (var b in allBtns)
            {
                var st = b.Tag as BtnState;
                if (st != null && freeDuringJob.Contains(st.Text)) continue;
                b.Enabled = !on;
                b.Invalidate();
            }
            foreach (var c in new Control[] { cboProf, cboIface })
                if (c != null) c.Enabled = !on;
            foreach (var bp in brandPills) bp.Enabled = !on;
            foreach (var cd in cards) cd.Enabled = !on;
            Cursor = on ? Cursors.AppStarting : Cursors.Default;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy && e.CloseReason == CloseReason.UserClosing)
            {
                if (JfMsg.Show("กำลังทำงานกับกล่องอยู่ (อาจกำลังอัดไฟล์)" + "\r\n" + "ปิดโปรแกรมตอนนี้อาจทำให้กล่องเสียหาย" + "\r\n\r\n" + "ปิดจริงหรือไม่?", "กำลังทำงาน", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
            base.OnFormClosing(e);
        }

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
        // K-line: ถ้ากล่องเงียบ (หลุด session) init ใหม่แล้วส่งซ้ำ 1 ครั้ง — เฉพาะคำสั่งที่ส่งซ้ำได้ปลอดภัย
        private byte[] Uds(byte[] req, int timeout)
        {
            var r = UdsOnce(req, timeout);
            if (r is null && lastNrc == 0 && dev.IsKLine && SafeToRepeat(req))
            {
                Log("  K-line ไม่ตอบ — ปลุกกล่องใหม่ (" + dev.KInit + ") แล้วส่งซ้ำ");
                if (dev.InitK())
                    r = UdsOnce(req, timeout);
                else
                    Log("  " + dev.KInitInfo);
            }
            return r;
        }
        private static bool SafeToRepeat(byte[] req)
        {
            if (req is null || req.Length == 0)
                return false;
            switch (req[0])
            {
                case 0x10: case 0x1A: case 0x21: case 0x22: case 0x23: case 0x3E:
                    return true;
                case 0x27:
                    return req.Length >= 2 && (req[1] & 1) == 1;   // ขอ seed ซ้ำได้ · ส่ง key ห้ามซ้ำ
                default:
                    return false;   // 31/34/35/36/37 ห้ามส่งซ้ำอัตโนมัติ
            }
        }
        private byte[] UdsOnce(byte[] req, int timeout)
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
            var got = new List<byte>((int)rg.Size);
            if (p.ReadMethod == "23")
            {
                while (got.Count < rg.Size)
                {
                    uint n = (uint)Math.Min(p.ReadBlock, rg.Size - got.Count);
                    if (dev.IsKLine && n > 254U)
                        n = 254U;   // K-line: ข้อความยาวได้ไม่เกิน 255 bytes
                    uint a = rg.Addr + (uint)got.Count;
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
                        if (got.Count < rg.Size)
                            got.Add(r[i]);
                    }
                    SetProgress(label, (int)((doneBefore + got.Count) * 100L / Math.Max(1L, total)));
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
                while (got.Count < rg.Size)
                {
                    byte[] r = Uds(new byte[] { 0x36, bsc }, 5000);
                    if (r is null || r.Length < 2)
                    {
                        Log("  TransferData หยุดที่ " + got.Count + " bytes: " + NrcText());
                        return null;
                    }
                    int start = p.IsKwp ? 1 : 2;
                    for (int i = start, loopTo1 = r.Length - 1; i <= loopTo1; i++)
                    {
                        if (got.Count < rg.Size)
                            got.Add(r[i]);
                    }
                    bsc = (byte)(bsc + 1 & 0xFF);
                    SetProgress(label, (int)((doneBefore + got.Count) * 100L / Math.Max(1L, total)));
                                    }
                Uds(new byte[] { 0x37 }, 3000);
            }
            return got.ToArray();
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
                    sb.Append((char)(r[i]));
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
            if (JfMsg.Show("โหมดทดลอง — ดูด/อัดไฟล์ถูกล็อก" + "\r\n" + "เปิดใช้งาน License ตอนนี้หรือไม่? (ตั้งค่า → License)", "License", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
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

        // รันคำสั่งล็อค/ปลดล็อคการดูดของโปรไฟล์ (เข้า session + ปลดล็อค security ก่อน)
        private bool RunLockCommand(FlashProfile p, bool lockOn)
        {
            if (!EnterSession(p.LockSession, lockOn ? "lock" : "unlock"))
                return false;
            if (!SecurityAccess(p))
                return false;
            var rg = p.Regions.Count > 0 ? p.Regions[0] : new FlashRegion();
            if (lockOn)
            {
                if (!string.IsNullOrEmpty(p.LockRaw))
                    return RunRaw(p.LockRaw, p, rg, "lock-read");
                return RunRoutine(p.LockRoutine, null, "lock-read");
            }
            if (!string.IsNullOrEmpty(p.UnlockRaw))
                return RunRaw(p.UnlockRaw, p, rg, "unlock-read");
            return RunRoutine(p.UnlockRoutine, null, "unlock-read");
        }

        private void OnUnlockRead(object s, EventArgs e)
        {
            if (busy)
                return;
            if (!RequireLicense())
                return;
            if (!ProfileReady(false) || !ConnectedForProfile())
                return;
            var p = curProf;
            if (!p.HasUnlockCommand)
            {
                string how = p.LockPatches.Count > 0
                    ? "รุ่นนี้ล็อคด้วยการแก้ไฟล์ (LockPatch)" + "\r\n" + "วิธีปลดล็อค: กด 'อัดไฟล์' แล้วตอบ 'ไม่' ตอนถามล็อค — ไฟล์ที่อัดทับจะไม่มี patch"
                    : "โปรไฟล์ '" + p.Name + "' ยังไม่มีคำสั่งปลดล็อค (UnlockRoutine / UnlockRaw)";
                JfMsg.Show(how, "ปลดล็อคการดูด", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (JfMsg.Show("ปลดล็อคการดูดไฟล์ของกล่องนี้?" + "\r\n" + "หลังปลดล็อค เครื่องมืออื่นจะดูดไฟล์ได้อีก", "ปลดล็อคการดูด", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            RunJob("unlock", () =>
            {
                Log("\r\n" + "[ปลดล็อคการดูด] " + p.Name);
                if (RunLockCommand(p, false))
                {
                    Log("  ✓ ปลดล็อคแล้ว");
                    Hist.Add("ปลดล็อคการดูด [" + p.Name + "]");
                }
                else
                {
                    Log("  ✗ ปลดล็อคไม่สำเร็จ");
                }
            });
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
            RunJob("read", () =>
            {
                Log("\r\n" + "[ดูดไฟล์] โปรไฟล์ " + p.Name + " · " + p.Dialect + " · " + p.Regions.Count + " region · " + p.ImageSize.ToString("N0") + " bytes");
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
                string suggested = FlashProfiles.SafeFileName(p.Name + (!string.IsNullOrEmpty(sw) ? "_" + sw : "") + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm")) + ".bin";
                // ถามที่บันทึกบนหน้าต่างหลัก (ไฟล์ที่ดูดมาเก็บในหน่วยความจำแล้ว ไม่หาย)
                OnUiWait(() =>
                {
                    using (var d = new SaveFileDialog())
                    {
                        d.Filter = "ECU bin (*.bin)|*.bin";
                        d.FileName = suggested;
                        if (d.ShowDialog(this) == DialogResult.OK)
                        {
                            File.WriteAllBytes(d.FileName, img);
                            fileBuf = img;
                            fileName = d.FileName;
                            UpdateFileStatus();
                            Log("  บันทึก -> " + d.FileName);
                            Hist.Add("ดูดไฟล์ [" + p.Name + "] " + img.Length + " bytes -> " + d.FileName);
                        }
                        else
                        {
                            fileBuf = img;
                            fileName = suggested;
                            UpdateFileStatus();
                            Log("  ยังไม่บันทึก — ไฟล์อยู่ในโปรแกรมแล้ว กด 'บันทึกไฟล์' ได้ภายหลัง");
                        }
                    }
                    return true;
                });
            });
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
            string srcName = od.FileName;
            RunJob("write", () =>
            {

            // ---- ตรวจก่อนอัด ----
            Log("\r\n" + "[ตรวจก่อนอัด] " + Path.GetFileName(srcName));
            long need = p.FileSize > 0L ? p.FileSize : p.ImageSize;
            if (data.Length != need)
            {
                Log("  ✗ ขนาดไฟล์ " + data.Length.ToString("N0") + " bytes ไม่ตรงกับโปรไฟล์ (" + need.ToString("N0") + " bytes) — หยุด");
                MsgUI("ขนาดไฟล์ไม่ตรงกับโปรไฟล์ของรุ่นนี้" + "\r\n" + "ไฟล์: " + data.Length.ToString("N0") + " bytes · ต้องเป็น: " + need.ToString("N0") + " bytes" + "\r\n" + "อาจเป็นไฟล์ผิดรุ่น — ไม่อัด", "ไฟล์ไม่ตรง", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                if (MsgUI("อ่านโวลต์จากสายไม่ได้" + "\r\n" + "ต่อชาร์จแบต/ตรวจโวลต์ด้วยมิเตอร์ให้ได้ ≥ " + p.MinVolt.ToString("0.0") + " V ก่อน — ทำต่อหรือไม่?", "โวลต์", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
                Log("  ! อ่านโวลต์ไม่ได้ (ผู้ใช้ยืนยันเอง)");
            }
            else if (v < p.MinVolt)
            {
                Log("  ✗ โวลต์ " + v.ToString("0.0") + " V ต่ำกว่า " + p.MinVolt.ToString("0.0") + " V — หยุด (ต่อเครื่องชาร์จก่อน)");
                MsgUI("โวลต์แบต " + v.ToString("0.0") + " V ต่ำเกินไป (ต้อง ≥ " + p.MinVolt.ToString("0.0") + " V)" + "\r\n" + "ต่อเครื่องชาร์จ/แหล่งจ่ายไฟก่อนอัด", "โวลต์ต่ำ", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            string msg = "อัดไฟล์ลงกล่องจริง" + "\r\n" + "\r\n" + "โปรไฟล์: " + p.Name + "\r\n" + "ไฟล์: " + Path.GetFileName(srcName) + " (" + data.Length.ToString("N0") + " bytes)" + "\r\n" + "Region: " + p.Regions.Count + (p.VerifyAfterWrite ? " · อ่านกลับเทียบหลังอัด" : "") + "\r\n";
            if (!string.IsNullOrEmpty(swNote))
                msg += "\r\n" + "⚠️ " + swNote + "\r\n";
            msg += "\r\n" + "ระหว่างอัด ห้ามดับสวิตช์/ถอดสาย · ยืนยันหรือไม่?";
            if (MsgUI(msg, "ยืนยันอัดไฟล์", MessageBoxButtons.YesNo, !string.IsNullOrEmpty(swNote) ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes)
            {
                Log("  ยกเลิก");
                return;
            }
            // ---- ล็อคการดูดไฟล์ (ถามทุกครั้งที่อัด) ----
            bool lockIt = false;
            if (p.HasLock)
            {
                lockIt = MsgUI("ล็อคการดูดไฟล์หลังอัดเสร็จหรือไม่?" + "\r\n" + "(กันคนอื่นดูดไฟล์จูนของร้านออกไป)" + "\r\n\r\n" +
                               "วิธีของรุ่นนี้: " + p.LockMethodText() + "\r\n" +
                               (p.HasUnlockCommand ? "ปลดล็อคภายหลังได้ด้วยปุ่ม 'ปลดล็อคการดูด'" : "ปลดล็อคภายหลัง = อัดไฟล์ทับแบบไม่ล็อค"),
                               "ล็อคการดูดไฟล์", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            }
            else
            {
                var ans = MsgUI("ล็อคการดูดไฟล์หลังอัดเสร็จหรือไม่?" + "\r\n\r\n" +
                                "⚠️ โปรไฟล์ '" + p.Name + "' ยังไม่มีวิธีล็อคของกล่องรุ่นนี้" + "\r\n" +
                                "(ตั้งได้ในโปรไฟล์: LockRoutine / LockRaw / LockPatch)" + "\r\n\r\n" +
                                "กด 'ใช่' = อัดต่อแบบไม่ล็อค · 'ไม่' = ยกเลิก",
                                "ล็อคการดูดไฟล์", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (ans != DialogResult.Yes) { Log("  ยกเลิก"); return; }
            }
            if (lockIt)
            {
                Log("  ล็อคการดูด: " + p.LockMethodText());
                if (p.LockPatches.Count > 0)
                {
                    data = p.ApplyLockPatches(data);
                    foreach (var lp in p.LockPatches)
                        Log("    patch ไฟล์ 0x" + lp.FileOff.ToString("X") + " (" + lp.Bytes.Length + " bytes)");
                }
            }
            else
            {
                Log("  ไม่ล็อคการดูด");
            }

            bool started = false;
            bool finished = false;
            try
            {
                Log("\r\n" + "[อัดไฟล์] " + p.Name);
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
                    chunk = Math.Min(chunk, dev.IsKLine ? 254 : 4000);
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
                finished = true;
                if (p.ResetAfter)
                    Uds(new byte[] { 0x11, 0x1 }, 3000);
                if (p.PreProg && !p.IsKwp)
                {
                    Uds(new byte[] { 0x28, 0x0, 0x1 }, 1500);
                    Uds(new byte[] { 0x85, 0x1 }, 1500);
                }
                Log("  อัดครบ " + done.ToString("N0") + " bytes");
                Hist.Add("อัดไฟล์ [" + p.Name + "] " + done + " bytes <- " + srcName);

                // ---- อ่านกลับเทียบ ----
                if (p.VerifyAfterWrite)
                {
                    Log("[ตรวจซ้ำ] อ่านกลับมาเทียบ...");
                    int t0 = Environment.TickCount;
                    while (Environment.TickCount - t0 < 3000)
                    {
                                                System.Threading.Thread.Sleep(100);
                    }
                    byte[] back = null;
                    if (EnterSession(p.ReadSession, "read") && (!p.ReadNeedsSec || SecurityAccess(p)))
                        back = ReadImage(p, "กำลังตรวจซ้ำ");
                    if (back is null)
                    {
                        if (lockIt && p.LockPatches.Count > 0)
                            Log("  อ่านกลับไม่ได้ — เป็นไปตามคาด เพราะไฟล์ถูกล็อคการดูดด้วย patch แล้ว");
                        else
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
                            MsgUI("อ่านกลับแล้วข้อมูลไม่ตรงกับไฟล์ " + bad.ToString("N0") + " bytes" + "\r\n" + "ห้ามดับสวิตช์ — อัดซ้ำอีกครั้งทันที", "ตรวจซ้ำไม่ผ่าน", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                // ---- ล็อคการดูด (ทำหลังตรวจซ้ำ เพราะล็อคแล้วจะอ่านกลับไม่ได้) ----
                if (lockIt && p.HasLockCommand)
                {
                    Log("[ล็อคการดูด]");
                    bool lockedOk = RunLockCommand(p, true);
                    if (lockedOk)
                    {
                        Log("  ✓ ล็อคการดูดแล้ว");
                        Hist.Add("ล็อคการดูด [" + p.Name + "] หลังอัด " + srcName);
                    }
                    else
                    {
                        Log("  ✗ ล็อคไม่สำเร็จ — ไฟล์อัดลงแล้วตามปกติ แต่กล่องยังดูดได้");
                        MsgUI("อัดไฟล์สำเร็จ แต่ล็อคการดูดไม่สำเร็จ" + "\r\n" + "ดูสาเหตุใน log (รหัส NRC)", "ล็อคไม่สำเร็จ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else if (lockIt)
                {
                    Hist.Add("ล็อคการดูด (patch) [" + p.Name + "] " + srcName);
                }
                SetProgress("อัดไฟล์เสร็จ", 100);
            }
            catch (Exception ex)
            {
                Log("  ✗ ผิดพลาด: " + ex.Message);
                if (started && !finished)
                {
                    Log("  !!! อัดค้างกลางทาง — ห้ามดับสวิตช์/ถอดสาย · กดอัดไฟล์ซ้ำทันที");
                    MsgUI("อัดไฟล์ไม่จบ: " + ex.Message + "\r\n" + "\r\n" + "ห้ามดับสวิตช์หรือถอดสาย" + "\r\n" + "ตรวจไฟ/สาย แล้วกด 'อัดไฟล์' ซ้ำทันที", "อัดค้าง", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                SetProgress("พร้อม", 0);
            }
            });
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
                string brand = curBrand ?? "";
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
            UpdateFileStatus();
            Log("\r\n" + "เปิดไฟล์: " + Path.GetFileName(fileName) + " (" + fileBuf.Length.ToString("N0") + " bytes)");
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
            Log("\r\n" + "===== ข้อมูลไฟล์ =====");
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
            Log("\r\n" + "[Checksum] Sum16 ปัจจุบัน = " + BinTools.Sum16(fileBuf).ToString("X4"));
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
