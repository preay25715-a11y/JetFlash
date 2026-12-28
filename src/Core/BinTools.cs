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
                chars[i] = d[i] >= 32 && d[i] <= 126 ? (char)(d[i]) : '\u0001';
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
}
