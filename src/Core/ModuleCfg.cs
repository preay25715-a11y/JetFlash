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
}
