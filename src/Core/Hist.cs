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
                File.AppendAllText(HistFile(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + "\r\n", Encoding.UTF8);
            }
            catch
            {
            }
        }
    }
}
