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
        private const uint IOCTL_SET_CONFIG = 2U;
        private const uint IOCTL_FIVE_BAUD_INIT = 4U;
        private const uint IOCTL_FAST_INIT = 5U;
        private const uint IOCTL_CLEAR_RX_BUFFER = 8U;
        private const uint CFG_LOOPBACK = 3U;
        private const uint RX_TX_MSG_TYPE = 1U;      // ข้อความสะท้อนของที่เราส่งเอง

        // ----- K-line (ISO 14230 / KWP2000) -----
        public byte KTarget = 0x11;    // ที่อยู่กล่อง (ค่ามาตรฐานเครื่องยนต์ = 11)
        public byte KSource = 0xF1;    // ที่อยู่ tester (มาตรฐาน = F1)
        public byte K5Addr = 0x33;     // ที่อยู่สำหรับ 5-baud init
        public string KInit = "FAST";  // FAST | 5BAUD | NONE
        public bool KInitOk = false;
        public string KInitInfo = "";
        public bool IsKLine => connected && curProto == ISO14230;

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
            if (protocol == ISO14230)
            {
                SetConfig(CFG_LOOPBACK, 0U);
                InitK();
            }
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
            else if (curProto == ISO14230)
            {
                m = MakeMsg(curProto, KwpFrame(payload), 0U);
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
                if (curProto == ISO14230)
                {
                    if ((o.RxStatus & RX_TX_MSG_TYPE) != 0)
                        return new byte[] { };   // ข้อความสะท้อนของเราเอง
                    return KwpUnframe(o.Data, sz) ?? new byte[] { };
                }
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

        // ===== K-line helpers =====
        // ห่อ payload ด้วย header KWP2000: [fmt][target][source]([len]) — checksum สายเติมเอง
        public byte[] KwpFrame(byte[] payload)
        {
            int n = payload.Length;
            if (n > 255)
                throw new Exception("ข้อความ K-line ยาวเกิน 255 bytes");
            var l = new List<byte>(n + 4);
            if (n <= 63)
            {
                l.Add((byte)(0x80 | n));
                l.Add(KTarget);
                l.Add(KSource);
            }
            else
            {
                l.Add(0x80);
                l.Add(KTarget);
                l.Add(KSource);
                l.Add((byte)n);
            }
            l.AddRange(payload);
            return l.ToArray();
        }

        // แกะ header KWP2000 คืนเฉพาะ payload · ข้อความที่ไม่ได้ส่งถึง tester คืน null
        public byte[] KwpUnframe(byte[] d, int sz)
        {
            if (sz < 2)
                return null;
            byte fmt = d[0];
            int hdr = 1;
            if ((fmt & 0xC0) != 0)
            {
                if (sz < 3)
                    return null;
                if (d[1] != KSource)
                    return null;   // ไม่ได้ส่งถึงเรา
                hdr = 3;
            }
            int len = fmt & 0x3F;
            if (len == 0)
            {
                if (sz <= hdr)
                    return null;
                len = d[hdr];
                hdr += 1;
            }
            if (hdr + len > sz)
                len = sz - hdr;   // ตัดส่วนเกิน (บางสายแถม checksum มาท้าย)
            if (len <= 0)
                return null;
            var b = new byte[len];
            Array.Copy(d, hdr, b, 0, len);
            return b;
        }

        private void SetConfig(uint param, uint value)
        {
            if (fIoctl is null)
                return;
            var cfg = new SCONFIG { Parameter = param, Value = value };
            IntPtr pc = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SCONFIG)));
            IntPtr pl = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SCONFIG_LIST)));
            try
            {
                Marshal.StructureToPtr(cfg, pc, false);
                Marshal.StructureToPtr(new SCONFIG_LIST { NumOfParams = 1, ConfigPtr = pc }, pl, false);
                fIoctl(chanID, IOCTL_SET_CONFIG, pl, IntPtr.Zero);
            }
            catch
            {
            }
            finally
            {
                Marshal.FreeHGlobal(pl);
                Marshal.FreeHGlobal(pc);
            }
        }

        // ปลุกกล่อง K-line (fast init + StartCommunication หรือ 5-baud) — ผลเก็บไว้ใน KInitOk / KInitInfo
        public bool InitK()
        {
            KInitOk = false;
            KInitInfo = "";
            if (fIoctl is null)
            {
                KInitInfo = "DLL ไม่มี PassThruIoctl";
                return false;
            }
            string mode = (KInit ?? "FAST").ToUpperInvariant();
            if (mode == "NONE")
            {
                KInitOk = true;
                KInitInfo = "ไม่ init (KInit=NONE)";
                return true;
            }
            try { fIoctl(chanID, IOCTL_CLEAR_RX_BUFFER, IntPtr.Zero, IntPtr.Zero); } catch { }
            if (mode == "5BAUD")
            {
                IntPtr addr = Marshal.AllocHGlobal(1);
                IntPtr keys = Marshal.AllocHGlobal(8);
                IntPtr pin = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SBYTE_ARRAY)));
                IntPtr pout = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SBYTE_ARRAY)));
                try
                {
                    Marshal.WriteByte(addr, K5Addr);
                    Marshal.StructureToPtr(new SBYTE_ARRAY { NumOfBytes = 1, BytePtr = addr }, pin, false);
                    Marshal.StructureToPtr(new SBYTE_ARRAY { NumOfBytes = 2, BytePtr = keys }, pout, false);
                    int r = fIoctl(chanID, IOCTL_FIVE_BAUD_INIT, pin, pout);
                    if (r != 0)
                    {
                        KInitInfo = "5-baud init ไม่ผ่าน (" + r + ") " + LastError();
                        return false;
                    }
                    KInitOk = true;
                    KInitInfo = "5-baud init สำเร็จ · keybytes " + Marshal.ReadByte(keys).ToString("X2") + " " + Marshal.ReadByte(keys, 1).ToString("X2");
                    return true;
                }
                finally
                {
                    Marshal.FreeHGlobal(pout);
                    Marshal.FreeHGlobal(pin);
                    Marshal.FreeHGlobal(keys);
                    Marshal.FreeHGlobal(addr);
                }
            }
            // FAST INIT: ส่ง StartCommunication (81) ระหว่าง wake-up pattern
            var req = MakeMsg(ISO14230, KwpFrame(new byte[] { 0x81 }), 0U);
            var resp = new PASSTHRU_MSG { Data = new byte[4128] };
            IntPtr pi = Ptr(req);
            IntPtr po = Ptr(resp);
            try
            {
                int r = fIoctl(chanID, IOCTL_FAST_INIT, pi, po);
                if (r != 0)
                {
                    KInitInfo = "fast init ไม่ผ่าน (" + r + ") " + LastError();
                    return false;
                }
                var o = (PASSTHRU_MSG)Marshal.PtrToStructure(po, typeof(PASSTHRU_MSG));
                var pl = KwpUnframe(o.Data, (int)o.DataSize);
                if (pl is null || pl.Length == 0 || pl[0] != 0xC1)
                {
                    KInitInfo = "fast init: กล่องไม่ตอบ StartCommunication" + (pl is null ? "" : " (" + BitConverter.ToString(pl) + ")");
                    return false;
                }
                KInitOk = true;
                KInitInfo = "fast init สำเร็จ · keybytes " + (pl.Length >= 3 ? pl[1].ToString("X2") + " " + pl[2].ToString("X2") : "-");
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(pi);
                Marshal.FreeHGlobal(po);
            }
        }

        // คงการเชื่อมต่อ K-line (กล่องตัดเองถ้าเงียบเกิน ~5 วินาที)
        public bool KeepAliveK()
        {
            if (!IsKLine)
                return false;
            try
            {
                SendCmd(new byte[] { 0x3E, 0x01 });
                int until = Environment.TickCount + 300;
                while (Environment.TickCount < until)
                {
                    var b = ReadResp(100);
                    if (b is null)
                        continue;
                    if (b.Length > 0 && (b[0] == 0x7E || b[0] == 0x7F))
                        return b[0] == 0x7E;
                }
            }
            catch
            {
            }
            return false;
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
