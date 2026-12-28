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

    // ===================== หน้าหลัก =====================
    // ===================== Flash Profile (ค่าดูด/อัดแยกตามรุ่น — ร้านกำหนดเองจากข้อมูลจริง) =====================
    public class FlashRegion
    {
        public uint Addr;
        public uint Size;
        public uint FileOff;
    }

    public class FlashProfile
    {
        public string Name = "";
        public string FilePath = "";
        public List<string> Models = new List<string>();
        public string Bus = "CAN";            // CAN | KLINE
        public uint Baud = 500000U;
        public uint TxId = 0x7E0U;
        public uint RxId = 0x7E8U;
        public bool Can29 = false;
        public string Dialect = "UDS";        // UDS | KWP
        public byte ReadSession = 0x3;
        public byte ProgSession = 0x2;
        public byte SecLevel = 0x1;           // 0 = ไม่ต้องปลดล็อก
        public bool ReadNeedsSec = true;
        public string SeedKeyDll = "";
        public string SeedKeyConv = "cdecl";
        public string SeedKeyOpt = "";
        public string ReadMethod = "35";      // 35 = RequestUpload, 23 = ReadMemoryByAddress
        public int ReadBlock = 0;
        public byte Alfid = 0x44;
        public byte Dfi = 0x0;
        public List<FlashRegion> Regions = new List<FlashRegion>();
        public int EraseRoutine = 0;
        public bool EraseWithRange = true;
        public string EraseRaw = "";
        public int CheckRoutine = 0;
        public string CheckRaw = "";
        public int LockRoutine = 0;
        // ----- ล็อคการดูดไฟล์ -----
        public string LockRaw = "";
        // ----- K-line -----
        public string KInit = "FAST";   // FAST | 5BAUD | NONE
        public byte KTarget = 0x11;
        public byte KSource = 0xF1;
        public byte K5Addr = 0x33;
        public byte LockSession = 0x3;
        public int UnlockRoutine = 0;
        public string UnlockRaw = "";
        public List<LockPatch> LockPatches = new List<LockPatch>();

        public class LockPatch
        {
            public uint FileOff;
            public byte[] Bytes;
        }

        // มีวิธีล็อคการดูดที่ร้านกำหนดไว้หรือไม่
        public bool HasLock => LockRoutine != 0 || !string.IsNullOrEmpty(LockRaw) || LockPatches.Count > 0;
        public bool HasLockCommand => LockRoutine != 0 || !string.IsNullOrEmpty(LockRaw);
        public bool HasUnlockCommand => UnlockRoutine != 0 || !string.IsNullOrEmpty(UnlockRaw);
        public string LockMethodText()
        {
            var parts = new List<string>();
            if (LockRoutine != 0) parts.Add("routine " + LockRoutine.ToString("X4") + " ในกล่อง");
            if (!string.IsNullOrEmpty(LockRaw)) parts.Add("คำสั่ง " + LockRaw);
            if (LockPatches.Count > 0) parts.Add("แก้ไฟล์ " + LockPatches.Count + " จุดก่อนอัด");
            return parts.Count == 0 ? "-" : string.Join(" + ", parts);
        }
        // คืนสำเนาไฟล์ที่ใส่ patch ล็อคแล้ว (ไฟล์ต้นฉบับไม่ถูกแก้)
        public byte[] ApplyLockPatches(byte[] data)
        {
            var copy = (byte[])data.Clone();
            foreach (var lp in LockPatches)
                Array.Copy(lp.Bytes, 0, copy, (int)lp.FileOff, lp.Bytes.Length);
            return copy;
        }
        public bool PreProg = true;
        public bool ResetAfter = true;
        public bool VerifyAfterWrite = true;
        public long FileSize = 0L;
        public int SwDid = 0xF188;
        public double MinVolt = 12.5d;
        public bool Ready = false;
        public List<string> ParseErrors = new List<string>();

        public bool IsCan
        {
            get
            {
                return Bus.ToUpper() != "KLINE";
            }
        }
        public bool IsKwp
        {
            get
            {
                return Dialect.ToUpper() == "KWP";
            }
        }
        // ขนาดไฟล์ภาพรวม = ตำแหน่งท้ายสุดของทุก region ในไฟล์
        public long ImageSize
        {
            get
            {
                long m = 0L;
                foreach (var r in Regions)
                    m = Math.Max(m, r.FileOff + (long)r.Size);
                return m;
            }
        }

        private static bool HexVal(string t, ref uint v)
        {
            t = t.Trim().Replace("0x", "").Replace("0X", "").Replace(" ", "").Replace("_", "");
            if (string.IsNullOrEmpty(t))
                return false;
            return uint.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out v);
        }
        private static bool YesNo(string t)
        {
            string x = t.Trim().ToLower();
            return x == "1" || x == "yes" || x == "true" || x == "on" || x == "y";
        }

        public static FlashProfile Load(string path)
        {
            var p = new FlashProfile();
            p.FilePath = path;
            p.Name = Path.GetFileNameWithoutExtension(path);
            uint nextOff = 0U;
            int ln = 0;
            var u = default(uint);
            var a = default(uint);
            var s = default(uint);
            var o = default(uint);
            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                ln += 1;
                string line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith(";"))
                    continue;
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    p.ParseErrors.Add("บรรทัด " + ln + ": ไม่มี '='");
                    continue;
                }
                string k = line.Substring(0, eq).Trim().ToLower();
                string v = line.Substring(eq + 1).Trim();
                int hc = v.IndexOf(" #");
                if (hc >= 0)
                    v = v.Substring(0, hc).Trim();
                if (v.StartsWith("#"))
                    v = "";
                if (string.IsNullOrEmpty(v))
                    continue;
                try
                {
                    switch (k ?? "")
                    {
                        case "name":
                            p.Name = v;
                            break;
                        case "models":
                            foreach (var m in v.Split('|'))
                            {
                                if (!string.IsNullOrEmpty(m.Trim()))
                                    p.Models.Add(m.Trim());
                            }

                            break;
                        case "bus":
                            p.Bus = v.ToUpper();
                            break;
                        case "baud":
                            p.Baud = uint.Parse(v.Trim(), System.Globalization.CultureInfo.InvariantCulture);
                            break;
                        case "txid":
                            if (HexVal(v, ref u))
                                p.TxId = u;
                            else
                                p.ParseErrors.Add("TxId ไม่ใช่ hex");
                            break;
                        case "rxid":
                            if (HexVal(v, ref u))
                                p.RxId = u;
                            else
                                p.ParseErrors.Add("RxId ไม่ใช่ hex");
                            break;
                        case "can29":
                            p.Can29 = YesNo(v);
                            break;
                        case "dialect":
                            p.Dialect = v.ToUpper();
                            break;
                        case "readsession":
                            if (HexVal(v, ref u))
                                p.ReadSession = (byte)(u & 0xFFL);
                            break;
                        case "progsession":
                            if (HexVal(v, ref u))
                                p.ProgSession = (byte)(u & 0xFFL);
                            break;
                        case "seclevel":
                            if (HexVal(v, ref u))
                                p.SecLevel = (byte)(u & 0xFFL);
                            break;
                        case "readneedssec":
                            p.ReadNeedsSec = YesNo(v);
                            break;
                        case "seedkeydll":
                            p.SeedKeyDll = v;
                            break;
                        case "seedkeyconv":
                            p.SeedKeyConv = v.ToLower();
                            break;
                        case "seedkeyoption":
                            p.SeedKeyOpt = v;
                            break;
                        case "readmethod":
                            p.ReadMethod = v;
                            break;
                        case "readblock":
                            if (HexVal(v, ref u))
                                p.ReadBlock = (int)u;
                            break;
                        case "alfid":
                            if (HexVal(v, ref u))
                                p.Alfid = (byte)(u & 0xFFL);
                            break;
                        case "dfi":
                            if (HexVal(v, ref u))
                                p.Dfi = (byte)(u & 0xFFL);
                            break;
                        case "region":
                            {
                                string[] f = v.Split(',');
                                var r = new FlashRegion();
                                if (f.Length < 2 || !HexVal(f[0], ref a) || !HexVal(f[1], ref s) || s == 0L)
                                {
                                    p.ParseErrors.Add("บรรทัด " + ln + ": Region ต้องเป็น addr,size[,fileOffset] (hex)");
                                    continue;
                                }
                                r.Addr = a;
                                r.Size = s;
                                if (f.Length >= 3 && HexVal(f[2], ref o))
                                    r.FileOff = o;
                                else
                                    r.FileOff = nextOff;
                                nextOff = r.FileOff + r.Size;
                                p.Regions.Add(r);
                                break;
                            }
                        case "eraseroutine":
                            if (HexVal(v, ref u))
                                p.EraseRoutine = (int)u;
                            break;
                        case "erasewithrange":
                            p.EraseWithRange = YesNo(v);
                            break;
                        case "eraseraw":
                            p.EraseRaw = v;
                            break;
                        case "checkroutine":
                            if (HexVal(v, ref u))
                                p.CheckRoutine = (int)u;
                            break;
                        case "checkraw":
                            p.CheckRaw = v;
                            break;
                        case "kinit":
                            p.KInit = v.ToUpperInvariant();
                            break;
                        case "ktarget":
                            if (HexVal(v, ref u))
                                p.KTarget = (byte)(u & 0xFF);
                            break;
                        case "ksource":
                            if (HexVal(v, ref u))
                                p.KSource = (byte)(u & 0xFF);
                            break;
                        case "k5baudaddr":
                            if (HexVal(v, ref u))
                                p.K5Addr = (byte)(u & 0xFF);
                            break;
                        case "lockraw":
                            p.LockRaw = v;
                            break;
                        case "locksession":
                            if (HexVal(v, ref u))
                                p.LockSession = (byte)(u & 0xFF);
                            break;
                        case "unlockroutine":
                            if (HexVal(v, ref u))
                                p.UnlockRoutine = (int)u;
                            break;
                        case "unlockraw":
                            p.UnlockRaw = v;
                            break;
                        case "lockpatch":
                            {
                                int comma = v.IndexOf(',');
                                uint off = 0;
                                if (comma <= 0 || !HexVal(v.Substring(0, comma), ref off))
                                {
                                    p.ParseErrors.Add("บรรทัด " + ln + ": LockPatch ต้องเป็น fileOffset,ไบต์ hex เช่น 1F000,00 01");
                                    break;
                                }
                                string hx = v.Substring(comma + 1).Replace(" ", "").Replace("-", "");
                                if (hx.Length == 0 || hx.Length % 2 != 0)
                                {
                                    p.ParseErrors.Add("บรรทัด " + ln + ": LockPatch ไบต์ต้องเป็น hex คู่");
                                    break;
                                }
                                var bytes = new byte[hx.Length / 2];
                                bool okHex = true;
                                for (int bi = 0; bi < bytes.Length; bi++)
                                {
                                    if (!byte.TryParse(hx.Substring(bi * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out bytes[bi])) { okHex = false; break; }
                                }
                                if (!okHex) { p.ParseErrors.Add("บรรทัด " + ln + ": LockPatch มีตัวอักษรที่ไม่ใช่ hex"); break; }
                                p.LockPatches.Add(new LockPatch { FileOff = off, Bytes = bytes });
                                break;
                            }
                        case "lockroutine":
                            if (HexVal(v, ref u))
                                p.LockRoutine = (int)u;
                            break;
                        case "preprog":
                            p.PreProg = YesNo(v);
                            break;
                        case "resetafter":
                            p.ResetAfter = YesNo(v);
                            break;
                        case "verifyafterwrite":
                            p.VerifyAfterWrite = YesNo(v);
                            break;
                        case "filesize":
                            if (HexVal(v, ref u))
                                p.FileSize = u;
                            break;
                        case "swdid":
                            if (HexVal(v, ref u))
                                p.SwDid = (int)u;
                            break;
                        case "minvolt":
                            p.MinVolt = double.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                            break;
                        case "ready":
                            p.Ready = YesNo(v);
                            break;
                        default:
                            p.ParseErrors.Add("บรรทัด " + ln + ": ไม่รู้จักคีย์ '" + k + "'");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    p.ParseErrors.Add("บรรทัด " + ln + ": " + ex.Message);
                }
            }
            return p;
        }

        // รายการที่ขาด: errors = ห้ามทำงาน, warns = เตือน
        public void Check(bool forWrite, List<string> errors, List<string> warns)
        {
            errors.AddRange(ParseErrors);
            if (!Ready)
                errors.Add("ยังไม่ได้ยืนยันโปรไฟล์ (Ready=1) — ตรวจทุกค่ากับข้อมูลจริงของกล่องก่อน");
            if (Regions.Count == 0)
                errors.Add("ยังไม่มี Region (address,size ของหน่วยความจำ)");
            int na = Alfid & 0xF;
            int ns = Alfid >> 4 & 0xF;
            if (!IsKwp && (na < 1 || na > 4 || ns < 1 || ns > 4))
                errors.Add("ALFID ผิด (แต่ละหลักต้อง 1-4 เช่น 44)");
            if (ReadMethod != "35" && ReadMethod != "23")
                errors.Add("ReadMethod ต้องเป็น 35 หรือ 23");
            if (ReadMethod == "23" && ReadBlock <= 0)
                errors.Add("ReadMethod=23 ต้องกำหนด ReadBlock (bytes ต่อครั้ง)");
            if (Bus != "CAN" && Bus != "KLINE")
                errors.Add("Bus ต้องเป็น CAN หรือ KLINE");
            if (SecLevel != 0)
            {
                if (string.IsNullOrEmpty(SeedKeyDll))
                {
                    warns.Add("ไม่มี Seed/Key DLL — ใช้ได้เฉพาะกล่องที่ไม่ล็อก (seed = 0)");
                }
                else if (!File.Exists(SeedKeyPath()))
                {
                    errors.Add("หาไฟล์ Seed/Key DLL ไม่เจอ: " + SeedKeyPath());
                }
            }
            if (!IsCan)
            {
                if (KInit != "FAST" && KInit != "5BAUD" && KInit != "NONE")
                    errors.Add("KInit ต้องเป็น FAST, 5BAUD หรือ NONE");
                if (ReadMethod == "23" && ReadBlock > 254)
                    errors.Add("K-line: ReadBlock ต้องไม่เกิน FE (254 bytes ต่อครั้ง)");
            }
            foreach (var lp in LockPatches)
            {
                if ((long)lp.FileOff + lp.Bytes.Length > ImageSize)
                    errors.Add("LockPatch ที่ 0x" + lp.FileOff.ToString("X") + " เกินขนาดไฟล์ในโปรไฟล์");
            }
            if (forWrite)
            {
                if (EraseRoutine == 0 && string.IsNullOrEmpty(EraseRaw))
                    warns.Add("ไม่ได้ตั้งคำสั่ง erase — กล่องส่วนใหญ่ต้องลบก่อนเขียน");
                if (FileSize == 0L)
                    warns.Add("ไม่ได้ตั้ง FileSize — ใช้ขนาดจาก Region (" + ImageSize.ToString("N0") + " bytes)");
                if (!VerifyAfterWrite)
                    warns.Add("ปิดการอ่านกลับเทียบหลังอัด (VerifyAfterWrite=0)");
            }
        }

        public string SeedKeyPath()
        {
            if (string.IsNullOrEmpty(SeedKeyDll))
                return "";
            if (Path.IsPathRooted(SeedKeyDll))
                return SeedKeyDll;
            string baseDir = !string.IsNullOrEmpty(FilePath) ? Path.GetDirectoryName(FilePath) : FlashProfiles.UserDir();
            return Path.Combine(baseDir, SeedKeyDll);
        }

        public bool MatchesModel(string label)
        {
            foreach (var m in Models)
            {
                if (string.Equals(m, label, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

    public static class FlashProfiles
    {
        public static string UserDir()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash", "profiles");
            try
            {
                Directory.CreateDirectory(d);
            }
            catch
            {
            }
            return d;
        }
        public static List<FlashProfile> LoadAll()
        {
            var list = new List<FlashProfile>();
            var dirs = new List<string>() { UserDir(), Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "profiles") };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in dirs)
            {
                if (!Directory.Exists(d))
                    continue;
                foreach (var f in Directory.GetFiles(d, "*.jfp"))
                {
                    if (!seen.Add(Path.GetFileName(f)))
                        continue;
                    try
                    {
                        list.Add(FlashProfile.Load(f));
                    }
                    catch
                    {
                    }
                }
            }
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return list;
        }

        public static string SafeFileName(string s)
        {
            var sb = new StringBuilder();
            foreach (var c in s)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.')
                    sb.Append(c);
                else
                    sb.Append('_');
            }
            string r = sb.ToString().Trim('_');
            while (r.Contains("__"))
                r = r.Replace("__", "_");
            return string.IsNullOrEmpty(r) ? "profile" : r;
        }

        // แม่แบบโปรไฟล์ — ทุกค่าที่เป็นข้อมูลของกล่องเว้นว่างไว้ ต้องใส่จากข้อมูลจริงเท่านั้น
        public static string Template(string name, string model, bool isCan)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# ===== Jet Flash — Flash Profile =====");
            sb.AppendLine("# ใส่ค่าจากข้อมูลจริงของกล่องรุ่นนี้เท่านั้น (เอกสารผู้ผลิต/เครื่องมือที่มีลิขสิทธิ์) — ห้ามเดา");
            sb.AppendLine("# ค่าตัวเลขเป็น hex ทั้งหมด (ยกเว้น Baud และ MinVolt)");
            sb.AppendLine("Name=" + name);
            sb.AppendLine("Models=" + model + "        # หลายรุ่นคั่นด้วย |");
            sb.AppendLine();
            sb.AppendLine("# --- การสื่อสาร ---");
            sb.AppendLine("Bus=" + (isCan ? "CAN" : "KLINE") + "            # CAN | KLINE");
            sb.AppendLine("Baud=" + (isCan ? "500000" : "10400"));
            if (isCan)
            {
                sb.AppendLine("TxId=7E0             # CAN ID ที่ส่งไปกล่อง");
                sb.AppendLine("RxId=7E8             # CAN ID ที่กล่องตอบ");
                sb.AppendLine("Can29=0              # 1 = CAN ID 29 บิต");
                sb.AppendLine("Dialect=UDS          # UDS (ISO 14229) | KWP (KWP2000)");
            }
            else
            {
                sb.AppendLine("Dialect=KWP          # K-line ใช้ KWP2000");
                sb.AppendLine("KInit=FAST           # FAST (fast init) | 5BAUD | NONE");
                sb.AppendLine("KTarget=11           # ที่อยู่กล่อง · 11 = ค่ามาตรฐาน ISO 14230 ของเครื่องยนต์ (ถ้าไม่ตอบให้ยืนยันกับข้อมูลรุ่น)");
                sb.AppendLine("KSource=F1           # ที่อยู่ tester (มาตรฐาน F1)");
                sb.AppendLine("K5BaudAddr=33        # ใช้เมื่อ KInit=5BAUD");
                sb.AppendLine("# ความเร็ว K-line 10400 baud ≈ 1 KB/วินาที (ไฟล์ 512 KB ใช้ราว 9-10 นาที)");
            }
            sb.AppendLine();
            sb.AppendLine("# --- session / ปลดล็อก ---");
            sb.AppendLine(isCan ? "ReadSession=03       # UDS 03 = extended" : "ReadSession=85       # KWP2000: 85 = programming · 86/87 = extended (ยืนยันกับกล่อง)");
            sb.AppendLine(isCan ? "ProgSession=02       # UDS 02 = programming" : "ProgSession=85       # KWP2000: 85 = programming");
            sb.AppendLine("SecLevel=01          # ระดับ 27 xx (0 = ไม่ต้องปลดล็อก)");
            sb.AppendLine("ReadNeedsSec=1");
            sb.AppendLine("SeedKeyDll=          # ไฟล์ DLL มาตรฐาน GenerateKeyEx (วางในโฟลเดอร์ profiles หรือใส่ path เต็ม)");
            sb.AppendLine("SeedKeyConv=cdecl    # cdecl | stdcall");
            sb.AppendLine("SeedKeyOption=       # ค่า variant ที่ส่งให้ DLL (ถ้ามี)");
            sb.AppendLine();
            sb.AppendLine("# --- หน่วยความจำ ---");
            sb.AppendLine("ReadMethod=35        # 35 = RequestUpload · 23 = ReadMemoryByAddress");
            sb.AppendLine(isCan ? "ReadBlock=           # ใช้กับ 23: จำนวน bytes ต่อครั้ง (hex)" : "ReadBlock=           # ใช้กับ 23: bytes ต่อครั้ง (hex) · K-line สูงสุด FE");
            sb.AppendLine("ALFID=44             # UDS: หลักซ้าย = ไบต์ของ size, หลักขวา = ไบต์ของ address");
            sb.AppendLine("DFI=00               # 00 = ไม่บีบอัด/ไม่เข้ารหัส");
            sb.AppendLine("# Region=address,size[,fileOffset]   (ใส่ได้หลายบรรทัด · ไม่ใส่ fileOffset = ต่อท้ายกันในไฟล์)");
            sb.AppendLine("# Region=");
            sb.AppendLine("FileSize=            # ขนาดไฟล์ที่ถูกต้อง (hex) — กันอัดไฟล์ผิดรุ่น");
            sb.AppendLine();
            sb.AppendLine("# --- ขั้นตอนเขียน ---");
            sb.AppendLine("PreProg=1            # 85 02 + 28 03 01 ก่อนเข้า programming");
            sb.AppendLine("EraseRoutine=        # UDS RoutineControl id (เช่นจากเอกสาร) · ว่าง = ไม่ใช้");
            sb.AppendLine("EraseWithRange=1     # ต่อท้าย ALFID+address+size ของแต่ละ region");
            sb.AppendLine("EraseRaw=            # หรือคำสั่งดิบ hex เช่น 31 01 xx xx {ALFID} {ADDR} {SIZE}");
            sb.AppendLine("CheckRoutine=        # routine ตรวจหลังเขียน · ว่าง = ข้าม");
            sb.AppendLine("CheckRaw=");
            sb.AppendLine();
            sb.AppendLine("# --- ล็อคการดูดไฟล์ (กันคนอื่นดูดไฟล์จูนของร้าน) ---");
            sb.AppendLine("# ใส่ได้เฉพาะเมื่อรู้วิธีของกล่องรุ่นนี้จากข้อมูลจริง · ไม่ใส่ = ถามแล้วอัดแบบไม่ล็อค");
            sb.AppendLine("LockRoutine=         # วิธี 1: routine ล็อคในตัวกล่อง (31 01 xxxx) — รันหลังอัดและตรวจซ้ำเสร็จ");
            sb.AppendLine("LockRaw=             #   หรือคำสั่งดิบ hex เช่น 2E xx xx 01");
            sb.AppendLine("LockSession=03       # session ที่ใช้ตอนล็อค/ปลดล็อค");
            sb.AppendLine("UnlockRoutine=       # routine ปลดล็อค (ถ้ามี) ใช้กับปุ่ม 'ปลดล็อคการดูด'");
            sb.AppendLine("UnlockRaw=");
            sb.AppendLine("# วิธี 2: แก้ไบต์ในไฟล์ก่อนอัด (ปิดคำสั่งดูดในเฟิร์มแวร์) — ไฟล์ต้นฉบับไม่ถูกแก้");
            sb.AppendLine("# patch ต้องออกแบบให้ checksum ของกล่องยังถูกต้อง ไม่งั้นรถสตาร์ทไม่ติด");
            sb.AppendLine("# LockPatch=fileOffset,ไบต์ hex   (ใส่ได้หลายบรรทัด)");
            sb.AppendLine("ResetAfter=1");
            sb.AppendLine("VerifyAfterWrite=1   # อ่านกลับมาเทียบหลังอัด");
            sb.AppendLine();
            sb.AppendLine("# --- ความปลอดภัย ---");
            sb.AppendLine("SwDid=F188           # DID ของ Software Number ที่ใช้เทียบกับไฟล์");
            sb.AppendLine("MinVolt=12.5");
            sb.AppendLine("Ready=0              # ตั้งเป็น 1 หลังตรวจทุกค่ากับข้อมูลจริงแล้วเท่านั้น");
            return sb.ToString();
        }
    }
}
