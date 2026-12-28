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
                            g = Convert.ToString(k.GetValue("MachineGuid", ""));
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
}
