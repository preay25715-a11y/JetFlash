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
                cap.Text = Convert.ToString(m[1]);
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
                u.Text = Convert.ToString(m[2]);
                u.ForeColor = Color.FromArgb(120, 150, 185);
                u.SetBounds(356, y + 4, 60, 22);
                u.BackColor = Color.Transparent;
                Controls.Add(u);
                lbls[Convert.ToByte(m[0])] = v;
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
                    byte pid = Convert.ToByte(m[0]);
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
}
