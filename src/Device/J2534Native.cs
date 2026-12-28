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

    // ----- โครงสร้าง IOCTL ของ J2534 (ใช้กับ K-line) -----
    [StructLayout(LayoutKind.Sequential)]
    public struct SCONFIG
    {
        public uint Parameter;
        public uint Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SCONFIG_LIST
    {
        public uint NumOfParams;
        public IntPtr ConfigPtr;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SBYTE_ARRAY
    {
        public uint NumOfBytes;
        public IntPtr BytePtr;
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
}
