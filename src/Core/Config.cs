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
}
