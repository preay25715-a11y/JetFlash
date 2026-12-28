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

    // ===================== Seed/Key DLL (มาตรฐาน GenerateKeyEx) =====================
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int dGenKeyExC([In] byte[] seed, uint seedLen, uint secLevel, [MarshalAs(UnmanagedType.LPStr)] string opt, [In, Out] byte[] key, uint maxKeyLen, ref uint actualLen);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate int dGenKeyExS([In] byte[] seed, uint seedLen, uint secLevel, [MarshalAs(UnmanagedType.LPStr)] string opt, [In, Out] byte[] key, uint maxKeyLen, ref uint actualLen);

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
}
