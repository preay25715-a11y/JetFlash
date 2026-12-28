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
                string notes = mnotes.Success ? mnotes.Groups[1].Value.Replace(@"\r", "").Replace(@"\n", "\r\n").Replace(@"\""", "\"").Replace(@"\\", @"\") : "";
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
}
