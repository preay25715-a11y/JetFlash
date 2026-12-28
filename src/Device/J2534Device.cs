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

    public class J2534Device
    {
        public const uint ISO14230 = 3U;
        public const uint ISO9141 = 2U;
        public const uint ISO15765 = 6U;
        private const uint FILTER_PASS = 1U;
        private const uint FILTER_FLOW = 3U;   // FLOW_CONTROL_FILTER
        private const uint TX_PAD = 64U;     // ISO15765_FRAME_PAD
        private const uint READ_VBATT = 3U;

        private IntPtr hDll = IntPtr.Zero;
        private uint devID;
        private uint chanID;
        private uint curProto;
        private bool connected = false;
        public uint TxId = 0x7E0U;
        public uint RxId = 0x7E8U;
        public bool Can29 = false;

        public dPassThruOpen fOpen;
        public dPassThruClose fClose;
        public dPassThruConnect fConnect;
        public dPassThruDisconnect fDisconnect;
        public dPassThruReadMsgs fRead;
        public dPassThruWriteMsgs fWrite;
        public dPassThruStartMsgFilter fFilter;
        public dPassThruIoctl fIoctl;
        public dPassThruGetLastError fErr;

        public bool IsConnected
        {
            get
            {
                return connected;
            }
        }

        public static List<KeyValuePair<string, string>> ListInstalled()
        {
            var res = new List<KeyValuePair<string, string>>();
            string[] roots = new string[] { @"SOFTWARE\PassThruSupport.04.04", @"SOFTWARE\WOW6432Node\PassThruSupport.04.04" };
            foreach (var rp in roots)
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(rp))
                    {
                        if (k is null)
                            continue;
                        foreach (var sub1 in k.GetSubKeyNames())
                        {
                            using (var d = k.OpenSubKey(sub1))
                            {
                                string nm = Convert.ToString(d.GetValue("Name", sub1));
                                string fn = Convert.ToString(d.GetValue("FunctionLibrary", ""));
                                if (!string.IsNullOrEmpty(fn) && !res.Exists(x => (x.Value ?? "") == (fn ?? "")))
                                {
                                    res.Add(new KeyValuePair<string, string>(nm, fn));
                                }
                            }
                        }
                    }
                }
                catch
                {
                }
            }
            return res;
        }

        private T Bind<T>(string name)
        {
            var p = Native.GetProcAddress(hDll, name);
            if (p == IntPtr.Zero)
                throw new Exception("J2534 DLL ไม่มีฟังก์ชัน " + name);
            return (T)(object)(Marshal.GetDelegateForFunctionPointer(p, typeof(T)));
        }

        public void LoadDll(string path)
        {
            hDll = Native.LoadLibrary(path);
            if (hDll == IntPtr.Zero)
                throw new Exception("โหลด DLL ไม่ได้: " + path);
            fOpen = Bind<dPassThruOpen>("PassThruOpen");
            fClose = Bind<dPassThruClose>("PassThruClose");
            fConnect = Bind<dPassThruConnect>("PassThruConnect");
            fDisconnect = Bind<dPassThruDisconnect>("PassThruDisconnect");
            fRead = Bind<dPassThruReadMsgs>("PassThruReadMsgs");
            fWrite = Bind<dPassThruWriteMsgs>("PassThruWriteMsgs");
            fFilter = Bind<dPassThruStartMsgFilter>("PassThruStartMsgFilter");
            fIoctl = Bind<dPassThruIoctl>("PassThruIoctl");
            try
            {
                fErr = Bind<dPassThruGetLastError>("PassThruGetLastError");
            }
            catch
            {
            }
        }

        public string LastError()
        {
            if (fErr is null)
                return "";
            var sb = new StringBuilder(256);
            fErr(sb);
            return sb.ToString();
        }

        private PASSTHRU_MSG MakeMsg(uint proto, byte[] payload, uint txFlags)
        {
            var m = new PASSTHRU_MSG();
            m.ProtocolID = proto;
            m.TxFlags = txFlags;
            m.Data = new byte[4128];
            if (payload is not null)
            {
                Array.Copy(payload, m.Data, payload.Length);
                m.DataSize = (uint)payload.Length;
            }
            return m;
        }

        private IntPtr Ptr(PASSTHRU_MSG m)
        {
            var p = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(PASSTHRU_MSG)));
            Marshal.StructureToPtr(m, p, false);
            return p;
        }

        public void OpenConnect(uint protocol, uint baud)
        {
            curProto = protocol;
            int r = fOpen(IntPtr.Zero, ref devID);
            if (r != 0)
                throw new Exception("PassThruOpen ล้มเหลว (" + r + ") " + LastError());
            r = fConnect(devID, protocol, protocol == ISO15765 && Can29 ? 0x100U : 0U, baud, ref chanID);
            if (r != 0)
                throw new Exception("PassThruConnect ล้มเหลว (" + r + ") " + LastError());
            if (protocol == ISO15765)
                SetupCanFilter();
            else
                SetupPassFilter(protocol);
            connected = true;
        }

        private void SetupPassFilter(uint proto)
        {
            var mask = MakeMsg(proto, new byte[] { 0 }, 0U);
            var patt = MakeMsg(proto, new byte[] { 0 }, 0U);
            var pm = Ptr(mask);
            var pp = Ptr(patt);
            var fid = default(uint);
            try
            {
                fFilter(chanID, FILTER_PASS, pm, pp, IntPtr.Zero, ref fid);
            }
            finally
            {
                Marshal.FreeHGlobal(pm);
                Marshal.FreeHGlobal(pp);
            }
        }

        private static byte[] IdBytes(uint id)
        {
            return new byte[] { (byte)(id >> 24 & 0xFFL), (byte)(id >> 16 & 0xFFL), (byte)(id >> 8 & 0xFFL), (byte)(id & 0xFFL) };
        }
        private uint CanFlags()
        {
            return Can29 ? 0x100U : 0U;
        }
        // CAN: ส่งด้วย TxId รับจาก RxId (ค่าเริ่มต้น 7E0/7E8 · โปรไฟล์กำหนดได้)
        private void SetupCanFilter()
        {
            var mask = MakeMsg(ISO15765, new byte[] { 0xFF, 0xFF, 0xFF, 0xFF }, 0U);
            var patt = MakeMsg(ISO15765, IdBytes(RxId), CanFlags());
            var flow = MakeMsg(ISO15765, IdBytes(TxId), TX_PAD | CanFlags());
            var pm = Ptr(mask);
            var pp = Ptr(patt);
            var pf = Ptr(flow);
            var fid = default(uint);
            try
            {
                fFilter(chanID, FILTER_FLOW, pm, pp, pf, ref fid);
            }
            finally
            {
                Marshal.FreeHGlobal(pm);
                Marshal.FreeHGlobal(pp);
                Marshal.FreeHGlobal(pf);
            }
        }

        // ส่งคำสั่ง UDS/OBD: CAN เติม header 7E0 ให้อัตโนมัติ, K-line ส่งดิบ
        public void SendCmd(byte[] payload)
        {
            PASSTHRU_MSG m;
            if (curProto == ISO15765)
            {
                var full = new byte[payload.Length + 3 + 1];
                Array.Copy(IdBytes(TxId), 0, full, 0, 4);
                Array.Copy(payload, 0, full, 4, payload.Length);
                m = MakeMsg(ISO15765, full, TX_PAD | CanFlags());
            }
            else
            {
                m = MakeMsg(curProto, payload, 0U);
            }
            var p = Ptr(m);
            uint n = 1U;
            try
            {
                int r = fWrite(chanID, p, ref n, 1000U);
                if (r != 0)
                    throw new Exception("WriteMsgs ล้มเหลว (" + r + ") " + LastError());
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        public byte[] ReadResp(uint timeoutMs)
        {
            var m = new PASSTHRU_MSG();
            m.Data = new byte[4128];
            var p = Ptr(m);
            uint n = 1U;
            try
            {
                int r = fRead(chanID, p, ref n, timeoutMs);
                if (r != 0 || n == 0L)
                    return null;
                PASSTHRU_MSG o = (PASSTHRU_MSG)Marshal.PtrToStructure(p, typeof(PASSTHRU_MSG));
                int sz = (int)o.DataSize;
                if (sz <= 0)
                    return new byte[] { };
                // CAN: ตัด 4 byte header ออก
                int start = curProto == ISO15765 && sz >= 4 ? 4 : 0;
                var b = new byte[(sz - start)];
                Array.Copy(o.Data, start, b, 0, sz - start);
                return b;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        // อ่านโวลต์แบตจากกล่องจริง (คืนเป็นโวลต์ หรือ -1 ถ้าอ่านไม่ได้)
        public double ReadVBatt()
        {
            if (!connected || fIoctl is null)
                return -1;
            var p = Marshal.AllocHGlobal(4);
            try
            {
                int r = fIoctl(devID, READ_VBATT, IntPtr.Zero, p);
                if (r != 0)
                    return -1;
                return Marshal.ReadInt32(p) / 1000.0d;
            }
            catch
            {
                return -1;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        public void CloseAll()
        {
            try
            {
                if (connected)
                    fDisconnect(chanID);
            }
            catch
            {
            }
            try
            {
                fClose(devID);
            }
            catch
            {
            }
            try
            {
                if (hDll != IntPtr.Zero)
                    Native.FreeLibrary(hDll);
            }
            catch
            {
            }
            connected = false;
            hDll = IntPtr.Zero;
        }
    }
}
