' ============================================================================
'  Jet Flash  V1.1.0   (By เปรียว จูนเนอร์)
'  Honda/Isuzu/Toyota/Nissan ECU tool over J2534 Pass-Thru
'
'  ทำงานได้จริง:
'    - เมนูยี่ห้อ -> โมดูล (TreeView) เลือกแล้วตั้งโปรโตคอล/ชิปอัตโนมัติ
'    - อ่านโวลต์แบตจากกล่องจริง (J2534 READ_VBATT)
'    - เชื่อมต่อ K-line (KWP2000) และ CAN (ISO15765)
'    - อ่าน DTC / ลบ DTC (K-line + CAN), ข้อมูล ECU
'    - เปิด/บันทึกไฟล์ .bin, checksum, อ่านรหัสกล่อง/หา Ori
'  วางโครงไว้ (ต้องมีโปรโตคอลกล่องก่อน):
'    - อ่าน flash / เขียน flash
'
'  สร้าง .exe: โปรเจกต์ VB (.NET Framework) -> ลบ Form1 -> ใส่ไฟล์นี้
'    -> ปิด Enable application framework, Startup object = MainForm -> F5
' ============================================================================
Imports System
Imports System.IO
Imports System.Text
Imports System.Runtime.InteropServices
Imports System.Security.Cryptography
Imports System.Collections.Generic
Imports System.Text.RegularExpressions
Imports Microsoft.Win32
Imports System.Drawing
Imports System.Windows.Forms

Namespace Jet

    Public Module AppInfo
        Public Const VERSION As String = "__VERSION__"
        Public Const APP_NAME As String = "Jet Flash"
        Public Const SHOP As String = "By เปรียว จูนเนอร์"
    End Module

    Public Module LogoRes
        Private cached As System.Drawing.Image
        Public Const B64 As String = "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"
        Public Function Img() As System.Drawing.Image
            If cached Is Nothing Then
                Try
                    Dim bytes = System.Convert.FromBase64String(B64)
                    cached = System.Drawing.Image.FromStream(New System.IO.MemoryStream(bytes))
                Catch
                    cached = Nothing
                End Try
            End If
            Return cached
        End Function
        Private cachedIco As System.Drawing.Icon
        Public Function AppIcon() As System.Drawing.Icon
            If cachedIco Is Nothing Then
                Dim im = Img()
                If im IsNot Nothing Then
                    Try
                        Using bmp As New System.Drawing.Bitmap(im, 64, 64)
                            cachedIco = System.Drawing.Icon.FromHandle(bmp.GetHicon())
                        End Using
                    Catch
                        cachedIco = Nothing
                    End Try
                End If
            End If
            Return cachedIco
        End Function
    End Module

    ' ===================== ระบบตรวจอัปเดต =====================
    Public Module Updater
        ' เปลี่ยนเป็น repo ของร้าน: ไฟล์ version.json บน GitHub (raw)
        '   ตัวอย่างเนื้อไฟล์: {"version":"1.2.0","url":"https://github.com/.../releases"}
        Public Const UPDATE_URL As String = "https://raw.githubusercontent.com/preay25715-a11y/JetFlash/main/version.json"
        Public Const DEFAULT_DL As String = "https://github.com/preay25715-a11y/JetFlash/releases"

        Public Sub Check(owner As Form, silent As Boolean)
            Try
                System.Net.ServicePointManager.SecurityProtocol = CType(3072, System.Net.SecurityProtocolType) ' TLS1.2
                Dim req = CType(System.Net.WebRequest.Create(UPDATE_URL & "?t=" & Environment.TickCount), System.Net.HttpWebRequest)
                req.UserAgent = "JetFlash" : req.Timeout = 5000
                Dim txt As String
                Using resp = req.GetResponse()
                    Using sr As New IO.StreamReader(resp.GetResponseStream())
                        txt = sr.ReadToEnd()
                    End Using
                End Using
                Dim mv = Regex.Match(txt, """version""\s*:\s*""([^""]+)""")
                Dim mu = Regex.Match(txt, """url""\s*:\s*""([^""]+)""")
                Dim mex = Regex.Match(txt, """exe""\s*:\s*""([^""]+)""")
                Dim mnotes = Regex.Match(txt, """notes""\s*:\s*""([^""]*)""")
                If Not mv.Success Then
                    If Not silent Then JfMsg.Show("ตรวจอัปเดตไม่สำเร็จ (อ่านเวอร์ชันไม่ได้)")
                    Return
                End If
                Dim latest = mv.Groups(1).Value.Trim()
                Dim dl = If(mu.Success, mu.Groups(1).Value.Trim(), DEFAULT_DL)
                Dim exeUrl = If(mex.Success, mex.Groups(1).Value.Trim(), "")
                Dim notes = If(mnotes.Success, mnotes.Groups(1).Value.Replace("\r", "").Replace("\n", vbCrLf).Replace("\""", """").Replace("\\", "\"), "")
                If IsNewer(latest, AppInfo.VERSION) Then
                    Using f As New UpdateForm(latest, AppInfo.VERSION, notes, exeUrl, dl)
                        f.ShowDialog()
                    End Using
                Else
                    If Not silent Then JfMsg.Show("ใช้เวอร์ชันล่าสุดอยู่แล้ว (V" & AppInfo.VERSION & ")", "Jet Flash", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Catch ex As Exception
                If Not silent Then JfMsg.Show("ตรวจอัปเดตไม่สำเร็จ: " & ex.Message)
            End Try
        End Sub

        Public Function IsNewer(a As String, b As String) As Boolean
            Dim pa = a.Split("."c) : Dim pb = b.Split("."c)
            Dim n = Math.Max(pa.Length, pb.Length)
            For i = 0 To n - 1
                Dim va = If(i < pa.Length, NumOf(pa(i)), 0)
                Dim vb = If(i < pb.Length, NumOf(pb(i)), 0)
                If va <> vb Then Return va > vb
            Next
            Return False
        End Function
        Private Function NumOf(s As String) As Integer
            Dim sb As New StringBuilder()
            For Each c In s : If Char.IsDigit(c) Then sb.Append(c)
            Next
            Dim r As Integer : Integer.TryParse(sb.ToString(), r) : Return r
        End Function
    End Module

    ' ===================== หน้าต่างอัปเดต (UI) =====================
    Public Class UpdateForm
        Inherits Form
        Private ReadOnly exeUrl As String
        Private ReadOnly dlPage As String
        Private ReadOnly newExe As String
        Private pbar As ProgressBar
        Private lblPct As Label
        Private btnNow, btnLater As Button
        Private wc As System.Net.WebClient

        Public Sub New(latest As String, current As String, notes As String, exeUrlIn As String, dlPageIn As String)
            exeUrl = exeUrlIn : dlPage = dlPageIn
            newExe = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "JetFlash_new.exe")
            Me.Text = "อัปเดต Jet Flash" : Me.Size = New Size(470, 350)
            Me.StartPosition = FormStartPosition.CenterScreen : Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog : Me.MaximizeBox = False : Me.MinimizeBox = False
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try

            Dim lt As New Label() : lt.Text = "มีเวอร์ชันใหม่!" : lt.ForeColor = Color.FromArgb(120, 200, 255) : lt.Font = New Font("Segoe UI", 15, FontStyle.Bold) : lt.Left = 20 : lt.Top = 16 : lt.Width = 430 : lt.BackColor = Color.Transparent : Me.Controls.Add(lt)
            Dim lv As New Label() : lv.Text = "เวอร์ชันใหม่  V" & latest & "          (ที่ใช้อยู่ V" & current & ")" : lv.ForeColor = Color.White : lv.Font = New Font("Segoe UI", 10) : lv.Left = 20 : lv.Top = 52 : lv.Width = 430 : lv.BackColor = Color.Transparent : Me.Controls.Add(lv)

            Dim ln As New Label() : ln.Text = "รายละเอียด:" : ln.ForeColor = Color.FromArgb(150, 185, 220) : ln.Left = 20 : ln.Top = 80 : ln.Width = 200 : ln.BackColor = Color.Transparent : Me.Controls.Add(ln)
            Dim txtNotes As New TextBox() : txtNotes.Multiline = True : txtNotes.ReadOnly = True : txtNotes.ScrollBars = ScrollBars.Vertical
            txtNotes.Left = 20 : txtNotes.Top = 100 : txtNotes.Width = 430 : txtNotes.Height = 100
            txtNotes.BackColor = Color.FromArgb(10, 16, 30) : txtNotes.ForeColor = Color.FromArgb(200, 225, 255) : txtNotes.BorderStyle = BorderStyle.FixedSingle
            txtNotes.Text = If(notes.Trim() = "", "มีอัปเดตใหม่พร้อมให้ติดตั้ง", notes)
            Me.Controls.Add(txtNotes)

            pbar = New ProgressBar() : pbar.Left = 20 : pbar.Top = 210 : pbar.Width = 430 : pbar.Height = 20 : pbar.Visible = False : Me.Controls.Add(pbar)
            lblPct = New Label() : lblPct.Left = 20 : lblPct.Top = 234 : lblPct.Width = 430 : lblPct.ForeColor = Color.FromArgb(120, 230, 160) : lblPct.BackColor = Color.Transparent : lblPct.TextAlign = ContentAlignment.MiddleCenter : Me.Controls.Add(lblPct)

            btnNow = New Button() : btnNow.Text = If(exeUrl = "", "เปิดหน้าดาวน์โหลด", "อัปเดตเลย") : btnNow.SetBounds(20, 266, 205, 38)
            btnNow.FlatStyle = FlatStyle.Flat : btnNow.FlatAppearance.BorderSize = 0 : btnNow.BackColor = Color.FromArgb(30, 111, 224) : btnNow.ForeColor = Color.White : btnNow.Font = New Font("Segoe UI", 10, FontStyle.Bold)
            AddHandler btnNow.Click, AddressOf OnNow : Me.Controls.Add(btnNow)
            btnLater = New Button() : btnLater.Text = "ภายหลัง" : btnLater.SetBounds(245, 266, 205, 38)
            btnLater.FlatStyle = FlatStyle.Flat : btnLater.FlatAppearance.BorderSize = 0 : btnLater.BackColor = Color.FromArgb(60, 70, 100) : btnLater.ForeColor = Color.White : btnLater.Font = New Font("Segoe UI", 10)
            AddHandler btnLater.Click, Sub(se As Object, ev As EventArgs) Me.Close()
            Me.Controls.Add(btnLater)
        End Sub

        Private Sub OnNow(s As Object, e As EventArgs)
            If exeUrl = "" Then
                Try : System.Diagnostics.Process.Start(dlPage) : Catch : End Try
                Me.Close() : Return
            End If
            btnNow.Enabled = False : btnLater.Enabled = False
            pbar.Visible = True : lblPct.Text = "กำลังเริ่มดาวน์โหลด..."
            Try
                If File.Exists(newExe) Then File.Delete(newExe)
                System.Net.ServicePointManager.SecurityProtocol = CType(3072, System.Net.SecurityProtocolType)
                wc = New System.Net.WebClient() : wc.Headers.Add("User-Agent", "JetFlash")
                AddHandler wc.DownloadProgressChanged, AddressOf OnProgress
                AddHandler wc.DownloadFileCompleted, AddressOf OnDone
                wc.DownloadFileAsync(New Uri(exeUrl), newExe)
            Catch ex As Exception
                lblPct.Text = "ผิดพลาด: " & ex.Message : btnNow.Enabled = True : btnLater.Enabled = True
            End Try
        End Sub

        Private Sub OnProgress(s As Object, e As System.Net.DownloadProgressChangedEventArgs)
            Dim p = e.ProgressPercentage : If p < 0 Then p = 0
            If p > 100 Then p = 100
            pbar.Value = p
            lblPct.Text = "ดาวน์โหลด " & p & "%   (" & (e.BytesReceived \ 1024) & " / " & (e.TotalBytesToReceive \ 1024) & " KB)"
        End Sub

        Private Sub OnDone(s As Object, e As System.ComponentModel.AsyncCompletedEventArgs)
            If e.Error IsNot Nothing Then
                lblPct.Text = "ดาวน์โหลดไม่สำเร็จ: " & e.Error.Message : btnNow.Enabled = True : btnLater.Enabled = True : Return
            End If
            Try
                If (New IO.FileInfo(newExe)).Length < 1000 Then
                    lblPct.Text = "ไฟล์อัปเดตไม่สมบูรณ์ (ยังไม่มีไฟล์ใน Releases?)" : btnNow.Enabled = True : btnLater.Enabled = True : Return
                End If
                lblPct.Text = "ดาวน์โหลดเสร็จ กำลังติดตั้ง..."
                Dim dir = Path.GetDirectoryName(Application.ExecutablePath)
                Dim exeName = Path.GetFileName(Application.ExecutablePath)
                Dim bat = Path.Combine(dir, "jf_update.bat")
                Dim sb As New StringBuilder()
                sb.AppendLine("@echo off")
                sb.AppendLine("cd /d """ & dir & """")
                sb.AppendLine(":wait")
                sb.AppendLine("tasklist /fi ""imagename eq " & exeName & """ | find /i """ & exeName & """ >nul")
                sb.AppendLine("if %errorlevel%==0 ( timeout /t 1 /nobreak >nul & goto wait )")
                sb.AppendLine("move /y ""JetFlash_new.exe"" """ & exeName & """ >nul")
                sb.AppendLine("start """" """ & exeName & """")
                sb.AppendLine("del ""%~f0""")
                File.WriteAllText(bat, sb.ToString())
                Dim psi As New System.Diagnostics.ProcessStartInfo(bat)
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden : psi.CreateNoWindow = True
                System.Diagnostics.Process.Start(psi)
                Application.Exit()
            Catch exr As Exception
                lblPct.Text = "ติดตั้งไม่สำเร็จ: " & exr.Message : btnNow.Enabled = True : btnLater.Enabled = True
            End Try
        End Sub
    End Class

    ' ===================== กล่องข้อความ UI (แทน MessageBox) =====================
    Public Class JfMsg
        Inherits Form
        Private result As DialogResult = DialogResult.Cancel

        Public Overloads Shared Function Show(text As String) As DialogResult
            Return Core(text, "Jet Flash", MessageBoxButtons.OK, MessageBoxIcon.None)
        End Function
        Public Overloads Shared Function Show(text As String, title As String) As DialogResult
            Return Core(text, title, MessageBoxButtons.OK, MessageBoxIcon.None)
        End Function
        Public Overloads Shared Function Show(text As String, title As String, buttons As MessageBoxButtons, icon As MessageBoxIcon) As DialogResult
            Return Core(text, title, buttons, icon)
        End Function

        Private Shared Function Core(text As String, title As String, buttons As MessageBoxButtons, icon As MessageBoxIcon) As DialogResult
            Using f As New JfMsg(text, title, buttons, icon)
                f.ShowDialog()
                Return f.result
            End Using
        End Function

        Private Sub New(text As String, title As String, buttons As MessageBoxButtons, icon As MessageBoxIcon)
            Me.Text = title : Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog : Me.StartPosition = FormStartPosition.CenterScreen
            Me.MaximizeBox = False : Me.MinimizeBox = False : Me.ShowInTaskbar = False
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try

            Dim accent = Color.FromArgb(30, 111, 224) : Dim glyph = "i"
            Select Case icon
                Case MessageBoxIcon.Warning : accent = Color.FromArgb(220, 160, 40) : glyph = "!"
                Case MessageBoxIcon.[Error] : accent = Color.FromArgb(214, 70, 70) : glyph = "x"
                Case MessageBoxIcon.Question : accent = Color.FromArgb(30, 111, 224) : glyph = "?"
                Case MessageBoxIcon.Information : accent = Color.FromArgb(14, 155, 214) : glyph = "i"
            End Select

            Dim fnt As New Font("Segoe UI", 10)
            Dim maxW = 360
            Dim sz = TextRenderer.MeasureText(text, fnt, New Size(maxW, 1000), TextFormatFlags.WordBreak)
            Dim leftPad = If(icon = MessageBoxIcon.None, 22, 72)
            Dim lbl As New Label() : lbl.Text = text : lbl.Font = fnt : lbl.ForeColor = Color.White
            lbl.Left = leftPad : lbl.Top = 24 : lbl.Width = maxW : lbl.Height = sz.Height + 6 : lbl.BackColor = Color.Transparent
            Me.Controls.Add(lbl)

            If icon <> MessageBoxIcon.None Then
                Dim ic As New Label() : ic.Text = glyph : ic.Font = New Font("Segoe UI", 20, FontStyle.Bold) : ic.ForeColor = accent
                ic.Left = 18 : ic.Top = 20 : ic.Width = 46 : ic.Height = 46 : ic.TextAlign = ContentAlignment.MiddleCenter : ic.BackColor = Color.Transparent
                Me.Controls.Add(ic)
            End If

            Dim btnTop = lbl.Top + lbl.Height + 22
            Dim fw = Math.Max(300, leftPad + maxW + 22)
            Me.ClientSize = New Size(fw, btnTop + 50)
            Dim rightEdge = fw - 20

            Select Case buttons
                Case MessageBoxButtons.YesNo
                    MkBtn("ไม่", DialogResult.No, rightEdge - 100, btnTop, Color.FromArgb(60, 70, 100))
                    MkBtn("ใช่", DialogResult.Yes, rightEdge - 210, btnTop, accent)
                Case MessageBoxButtons.OKCancel
                    MkBtn("ยกเลิก", DialogResult.Cancel, rightEdge - 100, btnTop, Color.FromArgb(60, 70, 100))
                    MkBtn("ตกลง", DialogResult.OK, rightEdge - 210, btnTop, accent)
                Case MessageBoxButtons.YesNoCancel
                    MkBtn("ยกเลิก", DialogResult.Cancel, rightEdge - 100, btnTop, Color.FromArgb(60, 70, 100))
                    MkBtn("ไม่", DialogResult.No, rightEdge - 210, btnTop, Color.FromArgb(60, 70, 100))
                    MkBtn("ใช่", DialogResult.Yes, rightEdge - 320, btnTop, accent)
                Case Else
                    MkBtn("ตกลง", DialogResult.OK, rightEdge - 100, btnTop, accent)
            End Select
        End Sub

        Private Sub MkBtn(cap As String, dr As DialogResult, bx As Integer, by As Integer, col As Color)
            Dim b As New Button() : b.Text = cap : b.SetBounds(bx, by, 100, 34)
            b.FlatStyle = FlatStyle.Flat : b.FlatAppearance.BorderSize = 0 : b.BackColor = col : b.ForeColor = Color.White
            b.Font = New Font("Segoe UI", 9, FontStyle.Bold)
            AddHandler b.Click, Sub(se As Object, ev As EventArgs)
                                    result = dr : Me.Close()
                                End Sub
            Me.Controls.Add(b)
        End Sub
    End Class

    ' ===================== บันทึกประวัติ ดูด/อัด =====================
    Public Module Hist
        Public Function HistFile() As String
            Dim d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash")
            Directory.CreateDirectory(d)
            Return Path.Combine(d, "history.log")
        End Function
        Public Sub Add(line As String)
            Try : File.AppendAllText(HistFile(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & "  " & line & vbCrLf, Encoding.UTF8)
            Catch
            End Try
        End Sub
    End Module

    ' ===================== หน้าประวัติ ดูด/อัด =====================
    Public Class LogForm
        Inherits Form
        Public Sub New()
            Me.Text = "ประวัติการดูด/อัดไฟล์" : Me.Size = New Size(640, 460)
            Me.StartPosition = FormStartPosition.CenterParent : Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog : Me.MaximizeBox = False : Me.MinimizeBox = False
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try
            Dim lt As New Label() : lt.Text = "ประวัติการทำงาน" : lt.ForeColor = Color.FromArgb(120, 200, 255) : lt.Font = New Font("Segoe UI", 14, FontStyle.Bold) : lt.SetBounds(18, 12, 400, 28) : lt.BackColor = Color.Transparent : Me.Controls.Add(lt)
            Dim box As New TextBox() : box.Multiline = True : box.ReadOnly = True : box.ScrollBars = ScrollBars.Both : box.WordWrap = False
            box.SetBounds(18, 48, 600, 330) : box.BackColor = Color.FromArgb(10, 16, 30) : box.ForeColor = Color.FromArgb(200, 225, 255) : box.BorderStyle = BorderStyle.FixedSingle : box.Font = New Font("Consolas", 9)
            Try
                If File.Exists(Hist.HistFile()) Then box.Text = File.ReadAllText(Hist.HistFile(), Encoding.UTF8) Else box.Text = "(ยังไม่มีประวัติ)"
            Catch : box.Text = "(อ่านประวัติไม่ได้)"
            End Try
            box.Select(box.TextLength, 0) : box.ScrollToCaret() : Me.Controls.Add(box)
            Dim bClr As New Button() : bClr.Text = "ล้างประวัติ" : bClr.SetBounds(18, 388, 150, 36) : bClr.FlatStyle = FlatStyle.Flat : bClr.FlatAppearance.BorderSize = 0 : bClr.BackColor = Color.FromArgb(150, 62, 62) : bClr.ForeColor = Color.White : Me.Controls.Add(bClr)
            AddHandler bClr.Click, Sub(se As Object, ev As EventArgs)
                                       If JfMsg.Show("ล้างประวัติทั้งหมด?", "ยืนยัน", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes Then
                                           Try : File.Delete(Hist.HistFile()) : Catch : End Try
                                           box.Text = "(ยังไม่มีประวัติ)"
                                       End If
                                   End Sub
            Dim bCl As New Button() : bCl.Text = "ปิด" : bCl.SetBounds(468, 388, 150, 36) : bCl.FlatStyle = FlatStyle.Flat : bCl.FlatAppearance.BorderSize = 0 : bCl.BackColor = Color.FromArgb(44, 52, 72) : bCl.ForeColor = Color.White : Me.Controls.Add(bCl)
            AddHandler bCl.Click, Sub(se As Object, ev As EventArgs) Me.Close()
        End Sub
    End Class

    ' ===================== หน้าค่าสด (Live data / OBD Mode 01) =====================
    Public Class LiveForm
        Inherits Form
        Private ReadOnly dev As J2534Device
        Private running As Boolean = False
        Private worker As System.Threading.Thread
        Private lbls As New Dictionary(Of Byte, Label)()
        ' pid, ชื่อ, หน่วย
        Private ReadOnly metrics As Object()() = New Object()() {
            New Object() {CByte(&HC), "รอบเครื่อง (RPM)", "rpm"},
            New Object() {CByte(&HD), "ความเร็ว", "กม./ชม."},
            New Object() {CByte(&H5), "อุณหภูมิน้ำ", "°C"},
            New Object() {CByte(&HF), "อุณหภูมิไอดี", "°C"},
            New Object() {CByte(&H4), "ภาระเครื่อง (Load)", "%"},
            New Object() {CByte(&H11), "ลิ้นปีกผีเสื้อ", "%"},
            New Object() {CByte(&HB), "แมนิโฟลด์ (MAP)", "kPa"},
            New Object() {CByte(&HE), "องศาไฟจุดระเบิด", "°"},
            New Object() {CByte(&H10), "อากาศ (MAF)", "g/s"}
        }

        Public Sub New(device As J2534Device)
            dev = device
            Me.Text = "ค่าสด (Live Data)" : Me.Size = New Size(440, 440)
            Me.StartPosition = FormStartPosition.CenterParent : Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog : Me.MaximizeBox = False : Me.MinimizeBox = False
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try
            Dim lt As New Label() : lt.Text = "ค่าสดจากกล่อง (OBD)" : lt.ForeColor = Color.FromArgb(120, 200, 255) : lt.Font = New Font("Segoe UI", 14, FontStyle.Bold) : lt.SetBounds(18, 12, 400, 28) : lt.BackColor = Color.Transparent : Me.Controls.Add(lt)
            Dim y = 50
            For Each m In metrics
                Dim cap As New Label() : cap.Text = CStr(m(1)) : cap.ForeColor = Color.FromArgb(150, 185, 220) : cap.SetBounds(22, y + 4, 200, 22) : cap.BackColor = Color.Transparent : Me.Controls.Add(cap)
                Dim v As New Label() : v.Text = "--" : v.ForeColor = Color.FromArgb(120, 230, 160) : v.Font = New Font("Consolas", 14, FontStyle.Bold) : v.TextAlign = ContentAlignment.MiddleRight : v.SetBounds(230, y, 120, 28) : v.BackColor = Color.Transparent : Me.Controls.Add(v)
                Dim u As New Label() : u.Text = CStr(m(2)) : u.ForeColor = Color.FromArgb(120, 150, 185) : u.SetBounds(356, y + 4, 60, 22) : u.BackColor = Color.Transparent : Me.Controls.Add(u)
                lbls(CByte(m(0))) = v
                y += 34
            Next
            AddHandler Me.Shown, Sub(se As Object, ev As EventArgs) StartPoll()
            AddHandler Me.FormClosing, Sub(se As Object, ev As FormClosingEventArgs) StopPoll()
        End Sub

        Private Sub StartPoll()
            If Not dev.IsConnected Then Return
            running = True
            worker = New System.Threading.Thread(AddressOf Loop1) : worker.IsBackground = True : worker.Start()
        End Sub
        Private Sub StopPoll()
            running = False
            Try : If worker IsNot Nothing AndAlso worker.IsAlive Then worker.Join(600)
            Catch
            End Try
        End Sub

        Private Function Ask41(pid As Byte, timeout As Integer) As Byte()
            dev.SendCmd(New Byte() {&H1, pid})
            Dim deadline = Environment.TickCount + timeout
            While Environment.TickCount < deadline
                Dim b = dev.ReadResp(120UI)
                If b IsNot Nothing AndAlso b.Length >= 3 AndAlso b(0) = &H41 AndAlso b(1) = pid Then Return b
            End While
            Return Nothing
        End Function

        Private Sub Loop1()
            While running
                For Each m In metrics
                    If Not running Then Exit While
                    Dim pid = CByte(m(0))
                    Dim txt As String = "--"
                    Try
                        Dim r = Ask41(pid, 200)
                        If r IsNot Nothing Then txt = Fmt(pid, r)
                    Catch
                    End Try
                    SetVal(pid, txt)
                Next
                System.Threading.Thread.Sleep(120)
            End While
        End Sub

        Private Function Fmt(pid As Byte, r As Byte()) As String
            Dim a = CInt(r(2)) : Dim b = If(r.Length > 3, CInt(r(3)), 0)
            Select Case pid
                Case &HC : Return CStr(CInt(((a * 256) + b) / 4))
                Case &HD : Return CStr(a)
                Case &H5, &HF : Return CStr(a - 40)
                Case &H4, &H11 : Return CStr(CInt(a * 100 / 255))
                Case &HB : Return CStr(a)
                Case &HE : Return (a / 2.0 - 64).ToString("0.0")
                Case &H10 : Return (((a * 256) + b) / 100.0).ToString("0.0")
                Case Else : Return CStr(a)
            End Select
        End Function

        Private Sub SetVal(pid As Byte, txt As String)
            Try
                If Not Me.IsHandleCreated OrElse Me.IsDisposed Then Return
                Me.BeginInvoke(Sub()
                                   Dim lb As Label = Nothing
                                   If lbls.TryGetValue(pid, lb) Then lb.Text = txt
                               End Sub)
            Catch
            End Try
        End Sub
    End Class


    ' ค่าตั้งของโมดูล (ผูกกับ node ใน TreeView)
    Public Class ModuleCfg
        Public Label As String
        Public Protocol As UInteger
        Public Baud As UInteger
        Public Chip As String
        Public Sub New(l As String, p As UInteger, b As UInteger, c As String)
            Label = l : Protocol = p : Baud = b : Chip = c
        End Sub
    End Class

    <StructLayout(LayoutKind.Sequential)>
    Public Structure PASSTHRU_MSG
        Public ProtocolID As UInteger
        Public RxStatus As UInteger
        Public TxFlags As UInteger
        Public Timestamp As UInteger
        Public DataSize As UInteger
        Public ExtraDataIndex As UInteger
        <MarshalAs(UnmanagedType.ByValArray, SizeConst:=4128)>
        Public Data As Byte()
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Public Structure POINTL
        Public x As Integer
        Public y As Integer
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Public Structure MINMAXINFO
        Public ptReserved As POINTL
        Public ptMaxSize As POINTL
        Public ptMaxPosition As POINTL
        Public ptMinTrackSize As POINTL
        Public ptMaxTrackSize As POINTL
    End Structure

    Public Module Native
        <DllImport("kernel32.dll", CharSet:=CharSet.Ansi, SetLastError:=True)>
        Public Function LoadLibrary(path As String) As IntPtr
        End Function
        <DllImport("kernel32.dll", CharSet:=CharSet.Ansi, SetLastError:=True)>
        Public Function GetProcAddress(hModule As IntPtr, name As String) As IntPtr
        End Function
        <DllImport("kernel32.dll", SetLastError:=True)>
        Public Function FreeLibrary(hModule As IntPtr) As Boolean
        End Function
    End Module

    Public Delegate Function dPassThruOpen(ByVal name As IntPtr, ByRef deviceID As UInteger) As Integer
    Public Delegate Function dPassThruClose(ByVal deviceID As UInteger) As Integer
    Public Delegate Function dPassThruConnect(ByVal deviceID As UInteger, ByVal protocolID As UInteger, ByVal flags As UInteger, ByVal baud As UInteger, ByRef channelID As UInteger) As Integer
    Public Delegate Function dPassThruDisconnect(ByVal channelID As UInteger) As Integer
    Public Delegate Function dPassThruReadMsgs(ByVal channelID As UInteger, ByVal pMsg As IntPtr, ByRef numMsgs As UInteger, ByVal timeout As UInteger) As Integer
    Public Delegate Function dPassThruWriteMsgs(ByVal channelID As UInteger, ByVal pMsg As IntPtr, ByRef numMsgs As UInteger, ByVal timeout As UInteger) As Integer
    Public Delegate Function dPassThruStartMsgFilter(ByVal channelID As UInteger, ByVal filterType As UInteger, ByVal pMask As IntPtr, ByVal pPattern As IntPtr, ByVal pFlow As IntPtr, ByRef filterID As UInteger) As Integer
    Public Delegate Function dPassThruIoctl(ByVal channelID As UInteger, ByVal ioctlID As UInteger, ByVal pInput As IntPtr, ByVal pOutput As IntPtr) As Integer
    Public Delegate Function dPassThruGetLastError(ByVal sb As StringBuilder) As Integer

    Public Class J2534Device
        Public Const ISO14230 As UInteger = 3
        Public Const ISO9141 As UInteger = 2
        Public Const ISO15765 As UInteger = 6
        Private Const FILTER_PASS As UInteger = 1
        Private Const FILTER_FLOW As UInteger = 3   ' FLOW_CONTROL_FILTER
        Private Const TX_PAD As UInteger = &H40     ' ISO15765_FRAME_PAD
        Private Const READ_VBATT As UInteger = 3

        Private hDll As IntPtr = IntPtr.Zero
        Private devID As UInteger
        Private chanID As UInteger
        Private curProto As UInteger
        Private connected As Boolean = False
        Public TxId As UInteger = &H7E0UI
        Public RxId As UInteger = &H7E8UI
        Public Can29 As Boolean = False

        Public fOpen As dPassThruOpen
        Public fClose As dPassThruClose
        Public fConnect As dPassThruConnect
        Public fDisconnect As dPassThruDisconnect
        Public fRead As dPassThruReadMsgs
        Public fWrite As dPassThruWriteMsgs
        Public fFilter As dPassThruStartMsgFilter
        Public fIoctl As dPassThruIoctl
        Public fErr As dPassThruGetLastError

        Public ReadOnly Property IsConnected As Boolean
            Get
                Return connected
            End Get
        End Property

        Public Shared Function ListInstalled() As List(Of KeyValuePair(Of String, String))
            Dim res As New List(Of KeyValuePair(Of String, String))()
            Dim roots() As String = {"SOFTWARE\PassThruSupport.04.04", "SOFTWARE\WOW6432Node\PassThruSupport.04.04"}
            For Each rp In roots
                Try
                    Using k = Registry.LocalMachine.OpenSubKey(rp)
                        If k Is Nothing Then Continue For
                        For Each sub1 In k.GetSubKeyNames()
                            Using d = k.OpenSubKey(sub1)
                                Dim nm = Convert.ToString(d.GetValue("Name", sub1))
                                Dim fn = Convert.ToString(d.GetValue("FunctionLibrary", ""))
                                If fn <> "" AndAlso Not res.Exists(Function(x) x.Value = fn) Then
                                    res.Add(New KeyValuePair(Of String, String)(nm, fn))
                                End If
                            End Using
                        Next
                    End Using
                Catch
                End Try
            Next
            Return res
        End Function

        Private Function Bind(Of T)(name As String) As T
            Dim p = Native.GetProcAddress(hDll, name)
            If p = IntPtr.Zero Then Throw New Exception("J2534 DLL ไม่มีฟังก์ชัน " & name)
            Return CType(CObj(Marshal.GetDelegateForFunctionPointer(p, GetType(T))), T)
        End Function

        Public Sub LoadDll(path As String)
            hDll = Native.LoadLibrary(path)
            If hDll = IntPtr.Zero Then Throw New Exception("โหลด DLL ไม่ได้: " & path)
            fOpen = Bind(Of dPassThruOpen)("PassThruOpen")
            fClose = Bind(Of dPassThruClose)("PassThruClose")
            fConnect = Bind(Of dPassThruConnect)("PassThruConnect")
            fDisconnect = Bind(Of dPassThruDisconnect)("PassThruDisconnect")
            fRead = Bind(Of dPassThruReadMsgs)("PassThruReadMsgs")
            fWrite = Bind(Of dPassThruWriteMsgs)("PassThruWriteMsgs")
            fFilter = Bind(Of dPassThruStartMsgFilter)("PassThruStartMsgFilter")
            fIoctl = Bind(Of dPassThruIoctl)("PassThruIoctl")
            Try : fErr = Bind(Of dPassThruGetLastError)("PassThruGetLastError") : Catch : End Try
        End Sub

        Public Function LastError() As String
            If fErr Is Nothing Then Return ""
            Dim sb As New StringBuilder(256) : fErr(sb) : Return sb.ToString()
        End Function

        Private Function MakeMsg(proto As UInteger, payload As Byte(), txFlags As UInteger) As PASSTHRU_MSG
            Dim m As New PASSTHRU_MSG()
            m.ProtocolID = proto : m.TxFlags = txFlags
            m.Data = New Byte(4127) {}
            If payload IsNot Nothing Then
                Array.Copy(payload, m.Data, payload.Length)
                m.DataSize = CUInt(payload.Length)
            End If
            Return m
        End Function

        Private Function Ptr(m As PASSTHRU_MSG) As IntPtr
            Dim p = Marshal.AllocHGlobal(Marshal.SizeOf(GetType(PASSTHRU_MSG)))
            Marshal.StructureToPtr(m, p, False)
            Return p
        End Function

        Public Sub OpenConnect(protocol As UInteger, baud As UInteger)
            curProto = protocol
            Dim r = fOpen(IntPtr.Zero, devID)
            If r <> 0 Then Throw New Exception("PassThruOpen ล้มเหลว (" & r & ") " & LastError())
            r = fConnect(devID, protocol, If(protocol = ISO15765 AndAlso Can29, &H100UI, 0UI), baud, chanID)
            If r <> 0 Then Throw New Exception("PassThruConnect ล้มเหลว (" & r & ") " & LastError())
            If protocol = ISO15765 Then SetupCanFilter() Else SetupPassFilter(protocol)
            connected = True
        End Sub

        Private Sub SetupPassFilter(proto As UInteger)
            Dim mask = MakeMsg(proto, New Byte() {0}, 0)
            Dim patt = MakeMsg(proto, New Byte() {0}, 0)
            Dim pm = Ptr(mask) : Dim pp = Ptr(patt) : Dim fid As UInteger
            Try : fFilter(chanID, FILTER_PASS, pm, pp, IntPtr.Zero, fid)
            Finally : Marshal.FreeHGlobal(pm) : Marshal.FreeHGlobal(pp)
            End Try
        End Sub

        Private Shared Function IdBytes(id As UInteger) As Byte()
            Return New Byte() {CByte((id >> 24) And &HFF), CByte((id >> 16) And &HFF), CByte((id >> 8) And &HFF), CByte(id And &HFF)}
        End Function
        Private Function CanFlags() As UInteger
            Return If(Can29, &H100UI, 0UI)
        End Function
        ' CAN: ส่งด้วย TxId รับจาก RxId (ค่าเริ่มต้น 7E0/7E8 · โปรไฟล์กำหนดได้)
        Private Sub SetupCanFilter()
            Dim mask = MakeMsg(ISO15765, New Byte() {&HFF, &HFF, &HFF, &HFF}, 0)
            Dim patt = MakeMsg(ISO15765, IdBytes(RxId), CanFlags())
            Dim flow = MakeMsg(ISO15765, IdBytes(TxId), TX_PAD Or CanFlags())
            Dim pm = Ptr(mask) : Dim pp = Ptr(patt) : Dim pf = Ptr(flow) : Dim fid As UInteger
            Try : fFilter(chanID, FILTER_FLOW, pm, pp, pf, fid)
            Finally : Marshal.FreeHGlobal(pm) : Marshal.FreeHGlobal(pp) : Marshal.FreeHGlobal(pf)
            End Try
        End Sub

        ' ส่งคำสั่ง UDS/OBD: CAN เติม header 7E0 ให้อัตโนมัติ, K-line ส่งดิบ
        Public Sub SendCmd(payload As Byte())
            Dim m As PASSTHRU_MSG
            If curProto = ISO15765 Then
                Dim full(payload.Length + 3) As Byte
                Array.Copy(IdBytes(TxId), 0, full, 0, 4)
                Array.Copy(payload, 0, full, 4, payload.Length)
                m = MakeMsg(ISO15765, full, TX_PAD Or CanFlags())
            Else
                m = MakeMsg(curProto, payload, 0)
            End If
            Dim p = Ptr(m) : Dim n As UInteger = 1
            Try
                Dim r = fWrite(chanID, p, n, 1000)
                If r <> 0 Then Throw New Exception("WriteMsgs ล้มเหลว (" & r & ") " & LastError())
            Finally : Marshal.FreeHGlobal(p)
            End Try
        End Sub

        Public Function ReadResp(timeoutMs As UInteger) As Byte()
            Dim m As New PASSTHRU_MSG() : m.Data = New Byte(4127) {}
            Dim p = Ptr(m) : Dim n As UInteger = 1
            Try
                Dim r = fRead(chanID, p, n, timeoutMs)
                If r <> 0 OrElse n = 0 Then Return Nothing
                Dim o = CType(Marshal.PtrToStructure(p, GetType(PASSTHRU_MSG)), PASSTHRU_MSG)
                Dim sz = CInt(o.DataSize)
                If sz <= 0 Then Return New Byte() {}
                ' CAN: ตัด 4 byte header ออก
                Dim start = If(curProto = ISO15765 AndAlso sz >= 4, 4, 0)
                Dim b(sz - start - 1) As Byte
                Array.Copy(o.Data, start, b, 0, sz - start)
                Return b
            Finally : Marshal.FreeHGlobal(p)
            End Try
        End Function

        ' อ่านโวลต์แบตจากกล่องจริง (คืนเป็นโวลต์ หรือ -1 ถ้าอ่านไม่ได้)
        Public Function ReadVBatt() As Double
            If Not connected OrElse fIoctl Is Nothing Then Return -1
            Dim p = Marshal.AllocHGlobal(4)
            Try
                Dim r = fIoctl(devID, READ_VBATT, IntPtr.Zero, p)
                If r <> 0 Then Return -1
                Return Marshal.ReadInt32(p) / 1000.0
            Catch : Return -1
            Finally : Marshal.FreeHGlobal(p)
            End Try
        End Function

        Public Sub CloseAll()
            Try
                If connected Then fDisconnect(chanID)
            Catch
            End Try
            Try
                fClose(devID)
            Catch
            End Try
            Try
                If hDll <> IntPtr.Zero Then Native.FreeLibrary(hDll)
            Catch
            End Try
            connected = False
            hDll = IntPtr.Zero
        End Sub
    End Class

    Public Module BinTools
        Private ReadOnly Patterns As (Pat As Regex, Label As String)() = {
            (New Regex("[0-9]{2}[A-Z]{2}[0-9]{3}"), "Denso cal ID"),
            (New Regex("896[0-9]{2}-[0-9A-Z]{5}"), "Toyota part no"),
            (New Regex("[0-9]{12}"), "12-digit cal/sw"),
            (New Regex("[0-9]{8}"), "8-digit sw")
        }
        Public Function Crc32(d() As Byte) As UInteger
            Static tbl() As UInteger = Nothing
            If tbl Is Nothing Then
                tbl = New UInteger(255) {}
                For i As UInteger = 0 To 255
                    Dim c = i
                    For k = 0 To 7
                        c = If((c And 1UI) <> 0, &HEDB88320UI Xor (c >> 1), c >> 1)
                    Next
                    tbl(CInt(i)) = c
                Next
            End If
            Dim crc = &HFFFFFFFFUI
            For Each b In d : crc = tbl(CInt((crc Xor b) And &HFFUI)) Xor (crc >> 8) : Next
            Return crc Xor &HFFFFFFFFUI
        End Function
        Public Function Sum16(d() As Byte) As UShort
            Dim s As UInteger = 0
            For Each b In d : s += b : Next
            Return CUShort(s And &HFFFF)
        End Function
        Public Function Md5Hex(d() As Byte) As String
            Using m = MD5.Create()
                Dim b = m.ComputeHash(d) : Dim sb As New StringBuilder()
                For Each x In b : sb.Append(x.ToString("x2")) : Next
                Return sb.ToString()
            End Using
        End Function
        Public Function ExtractIds(d() As Byte) As List(Of String)
            Dim chars(d.Length - 1) As Char
            For i = 0 To d.Length - 1
                chars(i) = If(d(i) >= 32 AndAlso d(i) <= 126, ChrW(d(i)), ChrW(1))
            Next
            Dim text As New String(chars)
            Dim outp As New List(Of String)() : Dim seen As New HashSet(Of String)()
            For Each p In Patterns
                For Each mm As Match In p.Pat.Matches(text)
                    Dim s = mm.Value
                    If (New HashSet(Of Char)(s)).Count <= 2 Then Continue For
                    If seen.Add(mm.Index & "|" & s) Then outp.Add("0x" & mm.Index.ToString("X6") & "  " & s.PadRight(16) & " " & p.Label)
                Next
            Next
            Return outp
        End Function
    End Module

    Public Class SplashForm
        Inherits Form
        Private tmr As Timer
        Private prog As Integer = 0
        Public Sub New()
            Me.FormBorderStyle = FormBorderStyle.None : Me.StartPosition = FormStartPosition.CenterScreen
            Me.Size = New Size(520, 300) : Me.BackColor = Color.FromArgb(6, 11, 24) : Me.TopMost = True
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try
            Me.DoubleBuffered = True
            tmr = New Timer() : tmr.Interval = 40 : AddHandler tmr.Tick, AddressOf OnTick : tmr.Start()
        End Sub
        Private Sub OnTick(s As Object, e As EventArgs)
            prog += 2 : Me.Invalidate()
            If prog >= 100 Then tmr.Stop() : Me.DialogResult = DialogResult.OK : Me.Close()
        End Sub
        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics : g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            Using b As New Drawing2D.LinearGradientBrush(Me.ClientRectangle, Color.FromArgb(15, 37, 80), Color.FromArgb(4, 7, 15), 90.0F)
                g.FillRectangle(b, Me.ClientRectangle)
            End Using
            Dim lg = LogoRes.Img()
            If lg IsNot Nothing Then g.DrawImage(lg, (Me.Width - 120) \ 2, 24, 120, 120)
            Using f As New Font("Segoe UI", 26, FontStyle.Bold)
                Dim sz = g.MeasureString("JET FLASH", f)
                g.DrawString("JET FLASH", f, Brushes.White, (Me.Width - sz.Width) / 2, 150)
            End Using
            Using f As New Font("Segoe UI", 10)
                Dim t = AppInfo.SHOP & "   ·   V" & AppInfo.VERSION
                Dim sz = g.MeasureString(t, f)
                g.DrawString(t, f, New SolidBrush(Color.FromArgb(143, 180, 214)), (Me.Width - sz.Width) / 2, 196)
            End Using
            ' แถบโหลด (มุมมน)
            Using bg As New SolidBrush(Color.FromArgb(20, 35, 64))
                g.FillRectangle(bg, New Rectangle(110, 236, 300, 8))
            End Using
            Using fg As New Drawing2D.LinearGradientBrush(New Rectangle(110, 236, 300, 8), Color.FromArgb(60, 180, 255), Color.FromArgb(30, 110, 220), 0.0F)
                g.FillRectangle(fg, New Rectangle(110, 236, CInt(300 * Math.Min(prog, 100) / 100.0), 8))
            End Using
            Using f As New Font("Segoe UI", 9)
                Dim t = "กำลังโหลด... " & Math.Min(prog, 100) & "%"
                Dim sz = g.MeasureString(t, f)
                g.DrawString(t, f, New SolidBrush(Color.FromArgb(150, 185, 220)), (Me.Width - sz.Width) / 2, 252)
            End Using
            ' กรอบเน้น
            Using pen As New Pen(Color.FromArgb(45, 140, 255), 2)
                g.DrawRectangle(pen, 1, 1, Me.Width - 3, Me.Height - 3)
            End Using
        End Sub
    End Class

    ' ===================== ระบบ License (ECDSA P-256 ผูกกับเครื่อง ออฟไลน์) =====================
    ' ลูกค้าเปิดหน้า License -> ส่ง "รหัสเครื่อง" ให้ร้าน -> ร้านออกคีย์ด้วย LicenseMaker (เก็บ private key)
    ' -> ลูกค้าวางคีย์ -> เปิดใช้งาน  | แอปฝังแค่ public key จึงปลอมคีย์ไม่ได้
    ' คีย์: JET1-<base64url(payload)>.<base64url(sig)>  payload = machineId|PLAN|expiryYYYYMMDD(0=ถาวร)|name
    Public Module Lic
        ' public key (P-256) เฉพาะ Jet Flash — คู่กับ JetFlash LicenseMaker (private key อยู่ที่ร้าน)
        Private Const PubX As String = "0KF7bRMBwEpP+Z7CzORa1aLoMaZq0sO/AtdSkGgj6uU="
        Private Const PubY As String = "WvEXqUxoT6TOpJ5KA4FQbHhaEzgGu+mUu19NciEMjAA="

        ' รหัสเครื่อง (จาก MachineGuid ของ Windows) -> XXXX-XXXX-XXXX-XXXX
        Public Function MachineKey() As String
            Dim g As String = ""
            Try
                Using bk = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)
                    Using k = bk.OpenSubKey("SOFTWARE\Microsoft\Cryptography")
                        If k IsNot Nothing Then g = CStr(k.GetValue("MachineGuid", ""))
                    End Using
                End Using
            Catch
            End Try
            If String.IsNullOrEmpty(g) Then g = Environment.MachineName & Environment.UserName
            Using sha = SHA256.Create()
                Dim h = sha.ComputeHash(Encoding.UTF8.GetBytes("JETFLASH|" & g))
                Dim hex As New StringBuilder()
                For i = 0 To 7 : hex.Append(h(i).ToString("X2")) : Next
                Dim s = hex.ToString()
                Return s.Substring(0, 4) & "-" & s.Substring(4, 4) & "-" & s.Substring(8, 4) & "-" & s.Substring(12, 4)
            End Using
        End Function

        Private Function AppDataDir() As String
            Dim d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash")
            Directory.CreateDirectory(d)
            Return d
        End Function
        Public Function LicFile() As String
            Return Path.Combine(AppDataDir(), "license.dat")
        End Function
        Private Function SeenFile() As String
            Return Path.Combine(AppDataDir(), "seen.dat")
        End Function

        Private Function B64UrlDecode(s As String) As Byte()
            s = s.Replace("-", "+").Replace("_", "/")
            Select Case s.Length Mod 4
                Case 2 : s &= "=="
                Case 3 : s &= "="
            End Select
            Return Convert.FromBase64String(s)
        End Function

        Private Function StripWs(s As String) As String
            Dim sb As New StringBuilder()
            For Each ch In s
                If Not Char.IsWhiteSpace(ch) Then sb.Append(ch)
            Next
            Return sb.ToString()
        End Function

        ' ตรวจคีย์: คืน True ถ้าลายเซ็นผ่าน + ตรงเครื่อง + ยังไม่หมดอายุ (คืนวันหมดอายุ/ชื่อผ่าน ByRef)
        Private Function ParseKey(key As String, ByRef expiry As Date, ByRef custName As String) As Boolean
            expiry = Date.MinValue : custName = ""
            Try
                key = StripWs(key)
                If Not key.StartsWith("JET1-") Then Return False
                key = key.Substring(5)
                Dim parts = key.Split("."c)
                If parts.Length <> 2 Then Return False
                Dim payload = B64UrlDecode(parts(0))
                Dim sig = B64UrlDecode(parts(1))
                Dim pr As New ECParameters()
                pr.Curve = ECCurve.NamedCurves.nistP256
                pr.Q = New ECPoint()
                pr.Q.X = Convert.FromBase64String(PubX)
                pr.Q.Y = Convert.FromBase64String(PubY)
                Using ec = ECDsa.Create()
                    ec.ImportParameters(pr)
                    If Not ec.VerifyData(payload, sig, HashAlgorithmName.SHA256) Then Return False
                End Using
                Dim f = Encoding.UTF8.GetString(payload).Split("|"c)
                If f.Length < 4 Then Return False
                If f(1) <> "Jet Flash" Then Return False   ' คีย์ต้องเป็นของโปรแกรม Jet Flash เท่านั้น
                If f(0) <> MachineKey().Replace("-", "") Then Return False
                If f(2) <> "0" Then expiry = Date.ParseExact(f(2), "yyyyMMdd", Globalization.CultureInfo.InvariantCulture)
                custName = f(3)
                If expiry <> Date.MinValue Then
                    If Date.Today > expiry Then Return False
                    If ClockRolledBack() Then Return False
                End If
                Return True
            Catch
                Return False
            End Try
        End Function

        ' กันย้อนวันที่เครื่องเพื่อใช้ต่อหลังหมดอายุ
        Private Function ClockRolledBack() As Boolean
            Try
                Dim today = Date.Today
                Dim sf = SeenFile()
                If File.Exists(sf) Then
                    Dim last = Date.ParseExact(File.ReadAllText(sf).Trim(), "yyyyMMdd", Globalization.CultureInfo.InvariantCulture)
                    If today < last.AddDays(-1) Then Return True
                    If today > last Then File.WriteAllText(sf, today.ToString("yyyyMMdd"))
                Else
                    File.WriteAllText(sf, today.ToString("yyyyMMdd"))
                End If
            Catch
            End Try
            Return False
        End Function

        Public Function Validate(key As String) As Boolean
            Dim e As Date : Dim c As String = ""
            Return ParseKey(key, e, c)
        End Function

        ' ตรวจแล้วบันทึกคีย์ลงเครื่อง (เปิดใช้งาน)
        Public Function Activate(key As String) As Boolean
            If Not Validate(key) Then Return False
            Try : File.WriteAllText(LicFile(), StripWs(key)) : Catch : Return False
            End Try
            Return True
        End Function

        Public Sub RemoveLicense()
            Try : If File.Exists(LicFile()) Then File.Delete(LicFile())
            Catch
            End Try
        End Sub

        Public Function IsLicensed() As Boolean
            Try
                If Not File.Exists(LicFile()) Then Return False
                Return Validate(File.ReadAllText(LicFile()).Trim())
            Catch : Return False
            End Try
        End Function

        ' ข้อความสถานะ License ปัจจุบัน
        Public Function LicenseExpiry() As String
            Try
                If Not File.Exists(LicFile()) Then Return "โหมดทดลอง (ยังไม่เปิดใช้งาน)"
                Dim e As Date : Dim c As String = ""
                If Not ParseKey(File.ReadAllText(LicFile()).Trim(), e, c) Then Return "โหมดทดลอง (คีย์ไม่ถูกต้อง/หมดอายุ)"
                If e = Date.MinValue Then Return "ถาวร" & If(c = "", "", " · " & c)
                Dim days = CInt(Math.Floor((e - Date.Today).TotalDays))
                Return "ถึง " & e.ToString("dd/MM/yyyy") & " (เหลือ " & days & " วัน)"
            Catch
                Return "-"
            End Try
        End Function
    End Module


    ' ===================== ค่าตั้งค่าร้าน (บันทึกลงไฟล์) =====================
    Public Module Config
        Private ReadOnly cfgPath As String = Path.Combine(Application.StartupPath, "jetflash.cfg")
        Private data As New Dictionary(Of String, String)()
        Public Sub Load()
            data.Clear()
            Try
                If File.Exists(cfgPath) Then
                    For Each ln In File.ReadAllLines(cfgPath)
                        Dim i = ln.IndexOf("="c)
                        If i > 0 Then data(ln.Substring(0, i).Trim()) = ln.Substring(i + 1)
                    Next
                End If
            Catch
            End Try
        End Sub
        Public Function GetVal(key As String, def As String) As String
            Return If(data.ContainsKey(key), data(key), def)
        End Function
        Public Sub SetVal(key As String, val As String)
            data(key) = val
        End Sub
        Public Sub Save()
            Try
                Dim sb As New StringBuilder()
                For Each kv In data : sb.AppendLine(kv.Key & "=" & kv.Value) : Next
                File.WriteAllText(cfgPath, sb.ToString())
            Catch
            End Try
        End Sub
    End Module


    ' ===================== หน้าต่าง License (จัดการ/เปิดใช้งาน) =====================
    Public Class LicenseForm
        Inherits Form
        Private txtKey As TextBox
        Private lblStat As Label
        Public Sub New()
            Me.Text = "Jet Flash — License" : Me.Size = New Size(560, 420)
            Me.StartPosition = FormStartPosition.CenterScreen : Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog : Me.MaximizeBox = False : Me.MinimizeBox = False
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try

            Dim lt As New Label() : lt.Text = "License" : lt.ForeColor = Color.FromArgb(120, 200, 255) : lt.Font = New Font("Segoe UI", 15, FontStyle.Bold) : lt.Left = 20 : lt.Top = 14 : lt.Width = 500 : lt.BackColor = Color.Transparent : Me.Controls.Add(lt)

            Dim l1 As New Label() : l1.ForeColor = Color.FromArgb(150, 185, 220) : l1.Text = "1) ส่ง ""รหัสเครื่อง"" นี้ให้ร้าน (เปรียว จูนเนอร์)   2) ร้านออกคีย์ให้เฉพาะเครื่องนี้" : l1.Left = 20 : l1.Top = 52 : l1.Width = 520 : l1.BackColor = Color.Transparent : Me.Controls.Add(l1)

            Dim idBox As New TextBox() : idBox.Text = Lic.MachineKey() : idBox.ReadOnly = True : idBox.Left = 20 : idBox.Top = 78 : idBox.Width = 400 : idBox.Font = New Font("Consolas", 15, FontStyle.Bold)
            idBox.BackColor = Color.FromArgb(10, 16, 30) : idBox.ForeColor = Color.FromArgb(14, 200, 230) : idBox.BorderStyle = BorderStyle.FixedSingle : idBox.TextAlign = HorizontalAlignment.Center : Me.Controls.Add(idBox)
            Dim bCopy As New Button() : bCopy.Text = "คัดลอกรหัสเครื่อง" : bCopy.SetBounds(428, 78, 110, 32) : bCopy.FlatStyle = FlatStyle.Flat : bCopy.FlatAppearance.BorderSize = 0 : bCopy.BackColor = Color.FromArgb(44, 72, 120) : bCopy.ForeColor = Color.White : Me.Controls.Add(bCopy)
            AddHandler bCopy.Click, Sub(se As Object, ev As EventArgs)
                                        Try : Clipboard.SetText(idBox.Text) : Catch : End Try
                                    End Sub

            Dim l3 As New Label() : l3.ForeColor = Color.White : l3.Text = "3) วางคีย์ที่ร้านส่งให้ แล้วกด ""เปิดใช้งาน""" : l3.Left = 20 : l3.Top = 124 : l3.Width = 520 : l3.BackColor = Color.Transparent : Me.Controls.Add(l3)
            txtKey = New TextBox() : txtKey.Multiline = True : txtKey.ScrollBars = ScrollBars.Vertical : txtKey.Left = 20 : txtKey.Top = 148 : txtKey.Width = 518 : txtKey.Height = 110
            txtKey.BackColor = Color.FromArgb(10, 16, 30) : txtKey.ForeColor = Color.FromArgb(200, 225, 255) : txtKey.BorderStyle = BorderStyle.FixedSingle : txtKey.Font = New Font("Consolas", 10) : Me.Controls.Add(txtKey)

            Dim bPaste As New Button() : bPaste.Text = "วางคีย์" : bPaste.SetBounds(20, 268, 110, 36) : bPaste.FlatStyle = FlatStyle.Flat : bPaste.FlatAppearance.BorderSize = 0 : bPaste.BackColor = Color.FromArgb(60, 70, 100) : bPaste.ForeColor = Color.White : Me.Controls.Add(bPaste)
            AddHandler bPaste.Click, Sub(se As Object, ev As EventArgs)
                                         Try
                                             If Clipboard.ContainsText() Then txtKey.Text = Clipboard.GetText()
                                         Catch
                                         End Try
                                     End Sub
            Dim bGo As New Button() : bGo.Text = "เปิดใช้งาน" : bGo.SetBounds(140, 268, 160, 36) : bGo.FlatStyle = FlatStyle.Flat : bGo.FlatAppearance.BorderSize = 0 : bGo.BackColor = Color.FromArgb(30, 111, 224) : bGo.ForeColor = Color.White : bGo.Font = New Font("Segoe UI", 10, FontStyle.Bold) : Me.Controls.Add(bGo)
            AddHandler bGo.Click, AddressOf OnActivate
            Dim bClose As New Button() : bClose.Text = "ปิด" : bClose.SetBounds(428, 268, 110, 36) : bClose.FlatStyle = FlatStyle.Flat : bClose.FlatAppearance.BorderSize = 0 : bClose.BackColor = Color.FromArgb(44, 52, 72) : bClose.ForeColor = Color.White : Me.Controls.Add(bClose)
            AddHandler bClose.Click, Sub(se As Object, ev As EventArgs) Me.Close()

            lblStat = New Label() : lblStat.Left = 20 : lblStat.Top = 318 : lblStat.Width = 518 : lblStat.Height = 48 : lblStat.BackColor = Color.Transparent : lblStat.Font = New Font("Segoe UI", 10, FontStyle.Bold)
            Me.Controls.Add(lblStat)
            RefreshStat()
        End Sub

        Private Sub RefreshStat()
            If Lic.IsLicensed() Then
                lblStat.ForeColor = Color.FromArgb(120, 230, 160) : lblStat.Text = "สถานะ: เปิดใช้งานแล้ว · " & Lic.LicenseExpiry()
            Else
                lblStat.ForeColor = Color.FromArgb(230, 180, 80) : lblStat.Text = "สถานะ: โหมดทดลอง (ดูด/อัดไฟล์ถูกล็อก)"
            End If
        End Sub

        Private Sub OnActivate(s As Object, e As EventArgs)
            If Lic.Activate(txtKey.Text) Then
                JfMsg.Show("เปิดใช้งานสำเร็จ" & vbCrLf & Lic.LicenseExpiry(), "License", MessageBoxButtons.OK, MessageBoxIcon.Information)
                RefreshStat()
            Else
                JfMsg.Show("คีย์ไม่ถูกต้อง / ไม่ใช่ของเครื่องนี้ / หมดอายุ", "License", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End Sub
    End Class

    ' ===================== หน้าหลัก =====================
    ' ===================== Flash Profile (ค่าดูด/อัดแยกตามรุ่น — ร้านกำหนดเองจากข้อมูลจริง) =====================
    Public Class FlashRegion
        Public Addr As UInteger
        Public Size As UInteger
        Public FileOff As UInteger
    End Class

    Public Class FlashProfile
        Public Name As String = ""
        Public FilePath As String = ""
        Public Models As New List(Of String)()
        Public Bus As String = "CAN"            ' CAN | KLINE
        Public Baud As UInteger = 500000UI
        Public TxId As UInteger = &H7E0UI
        Public RxId As UInteger = &H7E8UI
        Public Can29 As Boolean = False
        Public Dialect As String = "UDS"        ' UDS | KWP
        Public ReadSession As Byte = &H3
        Public ProgSession As Byte = &H2
        Public SecLevel As Byte = &H1           ' 0 = ไม่ต้องปลดล็อก
        Public ReadNeedsSec As Boolean = True
        Public SeedKeyDll As String = ""
        Public SeedKeyConv As String = "cdecl"
        Public SeedKeyOpt As String = ""
        Public ReadMethod As String = "35"      ' 35 = RequestUpload, 23 = ReadMemoryByAddress
        Public ReadBlock As Integer = 0
        Public Alfid As Byte = &H44
        Public Dfi As Byte = &H0
        Public Regions As New List(Of FlashRegion)()
        Public EraseRoutine As Integer = 0
        Public EraseWithRange As Boolean = True
        Public EraseRaw As String = ""
        Public CheckRoutine As Integer = 0
        Public CheckRaw As String = ""
        Public LockRoutine As Integer = 0
        Public PreProg As Boolean = True
        Public ResetAfter As Boolean = True
        Public VerifyAfterWrite As Boolean = True
        Public FileSize As Long = 0
        Public SwDid As Integer = &HF188
        Public MinVolt As Double = 12.5
        Public Ready As Boolean = False
        Public ParseErrors As New List(Of String)()

        Public ReadOnly Property IsCan As Boolean
            Get
                Return Bus.ToUpper() <> "KLINE"
            End Get
        End Property
        Public ReadOnly Property IsKwp As Boolean
            Get
                Return Dialect.ToUpper() = "KWP"
            End Get
        End Property
        ' ขนาดไฟล์ภาพรวม = ตำแหน่งท้ายสุดของทุก region ในไฟล์
        Public ReadOnly Property ImageSize As Long
            Get
                Dim m As Long = 0
                For Each r In Regions
                    m = Math.Max(m, CLng(r.FileOff) + CLng(r.Size))
                Next
                Return m
            End Get
        End Property

        Private Shared Function HexVal(t As String, ByRef v As UInteger) As Boolean
            t = t.Trim().Replace("0x", "").Replace("0X", "").Replace(" ", "").Replace("_", "")
            If t = "" Then Return False
            Return UInteger.TryParse(t, Globalization.NumberStyles.HexNumber, Nothing, v)
        End Function
        Private Shared Function YesNo(t As String) As Boolean
            Dim x = t.Trim().ToLower()
            Return x = "1" OrElse x = "yes" OrElse x = "true" OrElse x = "on" OrElse x = "y"
        End Function

        Public Shared Function Load(path As String) As FlashProfile
            Dim p As New FlashProfile() : p.FilePath = path
            p.Name = IO.Path.GetFileNameWithoutExtension(path)
            Dim nextOff As UInteger = 0
            Dim ln = 0
            For Each raw In File.ReadAllLines(path, Encoding.UTF8)
                ln += 1
                Dim line = raw.Trim()
                If line = "" OrElse line.StartsWith("#") OrElse line.StartsWith(";") Then Continue For
                Dim eq = line.IndexOf("="c)
                If eq <= 0 Then p.ParseErrors.Add("บรรทัด " & ln & ": ไม่มี '='") : Continue For
                Dim k = line.Substring(0, eq).Trim().ToLower()
                Dim v = line.Substring(eq + 1).Trim()
                Dim hc = v.IndexOf(" #")
                If hc >= 0 Then v = v.Substring(0, hc).Trim()
                If v.StartsWith("#") Then v = ""
                If v = "" Then Continue For
                Dim u As UInteger
                Try
                    Select Case k
                        Case "name" : p.Name = v
                        Case "models"
                            For Each m In v.Split("|"c)
                                If m.Trim() <> "" Then p.Models.Add(m.Trim())
                            Next
                        Case "bus" : p.Bus = v.ToUpper()
                        Case "baud" : p.Baud = CUInt(v)
                        Case "txid" : If HexVal(v, u) Then p.TxId = u Else p.ParseErrors.Add("TxId ไม่ใช่ hex")
                        Case "rxid" : If HexVal(v, u) Then p.RxId = u Else p.ParseErrors.Add("RxId ไม่ใช่ hex")
                        Case "can29" : p.Can29 = YesNo(v)
                        Case "dialect" : p.Dialect = v.ToUpper()
                        Case "readsession" : If HexVal(v, u) Then p.ReadSession = CByte(u And &HFF)
                        Case "progsession" : If HexVal(v, u) Then p.ProgSession = CByte(u And &HFF)
                        Case "seclevel" : If HexVal(v, u) Then p.SecLevel = CByte(u And &HFF)
                        Case "readneedssec" : p.ReadNeedsSec = YesNo(v)
                        Case "seedkeydll" : p.SeedKeyDll = v
                        Case "seedkeyconv" : p.SeedKeyConv = v.ToLower()
                        Case "seedkeyoption" : p.SeedKeyOpt = v
                        Case "readmethod" : p.ReadMethod = v
                        Case "readblock" : If HexVal(v, u) Then p.ReadBlock = CInt(u)
                        Case "alfid" : If HexVal(v, u) Then p.Alfid = CByte(u And &HFF)
                        Case "dfi" : If HexVal(v, u) Then p.Dfi = CByte(u And &HFF)
                        Case "region"
                            Dim f = v.Split(","c)
                            Dim r As New FlashRegion()
                            Dim a As UInteger, s As UInteger
                            If f.Length < 2 OrElse Not HexVal(f(0), a) OrElse Not HexVal(f(1), s) OrElse s = 0 Then
                                p.ParseErrors.Add("บรรทัด " & ln & ": Region ต้องเป็น addr,size[,fileOffset] (hex)")
                                Continue For
                            End If
                            r.Addr = a : r.Size = s
                            Dim o As UInteger
                            If f.Length >= 3 AndAlso HexVal(f(2), o) Then r.FileOff = o Else r.FileOff = nextOff
                            nextOff = r.FileOff + r.Size
                            p.Regions.Add(r)
                        Case "eraseroutine" : If HexVal(v, u) Then p.EraseRoutine = CInt(u)
                        Case "erasewithrange" : p.EraseWithRange = YesNo(v)
                        Case "eraseraw" : p.EraseRaw = v
                        Case "checkroutine" : If HexVal(v, u) Then p.CheckRoutine = CInt(u)
                        Case "checkraw" : p.CheckRaw = v
                        Case "lockroutine" : If HexVal(v, u) Then p.LockRoutine = CInt(u)
                        Case "preprog" : p.PreProg = YesNo(v)
                        Case "resetafter" : p.ResetAfter = YesNo(v)
                        Case "verifyafterwrite" : p.VerifyAfterWrite = YesNo(v)
                        Case "filesize" : If HexVal(v, u) Then p.FileSize = u
                        Case "swdid" : If HexVal(v, u) Then p.SwDid = CInt(u)
                        Case "minvolt" : p.MinVolt = Double.Parse(v, Globalization.CultureInfo.InvariantCulture)
                        Case "ready" : p.Ready = YesNo(v)
                        Case Else : p.ParseErrors.Add("บรรทัด " & ln & ": ไม่รู้จักคีย์ '" & k & "'")
                    End Select
                Catch ex As Exception
                    p.ParseErrors.Add("บรรทัด " & ln & ": " & ex.Message)
                End Try
            Next
            Return p
        End Function

        ' รายการที่ขาด: errors = ห้ามทำงาน, warns = เตือน
        Public Sub Check(forWrite As Boolean, errors As List(Of String), warns As List(Of String))
            errors.AddRange(ParseErrors)
            If Not Ready Then errors.Add("ยังไม่ได้ยืนยันโปรไฟล์ (Ready=1) — ตรวจทุกค่ากับข้อมูลจริงของกล่องก่อน")
            If Regions.Count = 0 Then errors.Add("ยังไม่มี Region (address,size ของหน่วยความจำ)")
            Dim na = Alfid And &HF : Dim ns = (Alfid >> 4) And &HF
            If Not IsKwp AndAlso (na < 1 OrElse na > 4 OrElse ns < 1 OrElse ns > 4) Then errors.Add("ALFID ผิด (แต่ละหลักต้อง 1-4 เช่น 44)")
            If ReadMethod <> "35" AndAlso ReadMethod <> "23" Then errors.Add("ReadMethod ต้องเป็น 35 หรือ 23")
            If ReadMethod = "23" AndAlso ReadBlock <= 0 Then errors.Add("ReadMethod=23 ต้องกำหนด ReadBlock (bytes ต่อครั้ง)")
            If Bus <> "CAN" AndAlso Bus <> "KLINE" Then errors.Add("Bus ต้องเป็น CAN หรือ KLINE")
            If SecLevel <> 0 Then
                If SeedKeyDll = "" Then
                    warns.Add("ไม่มี Seed/Key DLL — ใช้ได้เฉพาะกล่องที่ไม่ล็อก (seed = 0)")
                ElseIf Not File.Exists(SeedKeyPath()) Then
                    errors.Add("หาไฟล์ Seed/Key DLL ไม่เจอ: " & SeedKeyPath())
                End If
            End If
            If forWrite Then
                If EraseRoutine = 0 AndAlso EraseRaw = "" Then warns.Add("ไม่ได้ตั้งคำสั่ง erase — กล่องส่วนใหญ่ต้องลบก่อนเขียน")
                If FileSize = 0 Then warns.Add("ไม่ได้ตั้ง FileSize — ใช้ขนาดจาก Region (" & ImageSize.ToString("N0") & " bytes)")
                If Not VerifyAfterWrite Then warns.Add("ปิดการอ่านกลับเทียบหลังอัด (VerifyAfterWrite=0)")
            End If
        End Sub

        Public Function SeedKeyPath() As String
            If SeedKeyDll = "" Then Return ""
            If IO.Path.IsPathRooted(SeedKeyDll) Then Return SeedKeyDll
            Dim baseDir = If(FilePath <> "", IO.Path.GetDirectoryName(FilePath), FlashProfiles.UserDir())
            Return IO.Path.Combine(baseDir, SeedKeyDll)
        End Function

        Public Function MatchesModel(label As String) As Boolean
            For Each m In Models
                If String.Equals(m, label, StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            Return False
        End Function
    End Class

    Public Module FlashProfiles
        Public Function UserDir() As String
            Dim d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JetFlash", "profiles")
            Try : Directory.CreateDirectory(d) : Catch : End Try
            Return d
        End Function
        Public Function LoadAll() As List(Of FlashProfile)
            Dim list As New List(Of FlashProfile)()
            Dim dirs As New List(Of String)() From {UserDir(), Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "profiles")}
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each d In dirs
                If Not Directory.Exists(d) Then Continue For
                For Each f In Directory.GetFiles(d, "*.jfp")
                    If Not seen.Add(Path.GetFileName(f)) Then Continue For
                    Try : list.Add(FlashProfile.Load(f)) : Catch : End Try
                Next
            Next
            list.Sort(Function(a, b) String.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase))
            Return list
        End Function

        Public Function SafeFileName(s As String) As String
            Dim sb As New StringBuilder()
            For Each c In s
                If Char.IsLetterOrDigit(c) OrElse c = "-"c OrElse c = "_"c OrElse c = "."c Then sb.Append(c) Else sb.Append("_"c)
            Next
            Dim r = sb.ToString().Trim("_"c)
            While r.Contains("__") : r = r.Replace("__", "_") : End While
            Return If(r = "", "profile", r)
        End Function

        ' แม่แบบโปรไฟล์ — ทุกค่าที่เป็นข้อมูลของกล่องเว้นว่างไว้ ต้องใส่จากข้อมูลจริงเท่านั้น
        Public Function Template(name As String, model As String, isCan As Boolean) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("# ===== Jet Flash — Flash Profile =====")
            sb.AppendLine("# ใส่ค่าจากข้อมูลจริงของกล่องรุ่นนี้เท่านั้น (เอกสารผู้ผลิต/เครื่องมือที่มีลิขสิทธิ์) — ห้ามเดา")
            sb.AppendLine("# ค่าตัวเลขเป็น hex ทั้งหมด (ยกเว้น Baud และ MinVolt)")
            sb.AppendLine("Name=" & name)
            sb.AppendLine("Models=" & model & "        # หลายรุ่นคั่นด้วย |")
            sb.AppendLine()
            sb.AppendLine("# --- การสื่อสาร ---")
            sb.AppendLine("Bus=" & If(isCan, "CAN", "KLINE") & "            # CAN | KLINE")
            sb.AppendLine("Baud=" & If(isCan, "500000", "10400"))
            sb.AppendLine("TxId=7E0             # CAN ID ที่ส่งไปกล่อง")
            sb.AppendLine("RxId=7E8             # CAN ID ที่กล่องตอบ")
            sb.AppendLine("Can29=0              # 1 = CAN ID 29 บิต")
            sb.AppendLine("Dialect=UDS          # UDS (ISO 14229) | KWP (KWP2000)")
            sb.AppendLine()
            sb.AppendLine("# --- session / ปลดล็อก ---")
            sb.AppendLine("ReadSession=03       # UDS 03 = extended · KWP มักใช้ 86 หรือ 85")
            sb.AppendLine("ProgSession=02       # UDS 02 = programming · KWP มักใช้ 85")
            sb.AppendLine("SecLevel=01          # ระดับ 27 xx (0 = ไม่ต้องปลดล็อก)")
            sb.AppendLine("ReadNeedsSec=1")
            sb.AppendLine("SeedKeyDll=          # ไฟล์ DLL มาตรฐาน GenerateKeyEx (วางในโฟลเดอร์ profiles หรือใส่ path เต็ม)")
            sb.AppendLine("SeedKeyConv=cdecl    # cdecl | stdcall")
            sb.AppendLine("SeedKeyOption=       # ค่า variant ที่ส่งให้ DLL (ถ้ามี)")
            sb.AppendLine()
            sb.AppendLine("# --- หน่วยความจำ ---")
            sb.AppendLine("ReadMethod=35        # 35 = RequestUpload · 23 = ReadMemoryByAddress")
            sb.AppendLine("ReadBlock=           # ใช้กับ 23: จำนวน bytes ต่อครั้ง (hex)")
            sb.AppendLine("ALFID=44             # UDS: หลักซ้าย = ไบต์ของ size, หลักขวา = ไบต์ของ address")
            sb.AppendLine("DFI=00               # 00 = ไม่บีบอัด/ไม่เข้ารหัส")
            sb.AppendLine("# Region=address,size[,fileOffset]   (ใส่ได้หลายบรรทัด · ไม่ใส่ fileOffset = ต่อท้ายกันในไฟล์)")
            sb.AppendLine("# Region=")
            sb.AppendLine("FileSize=            # ขนาดไฟล์ที่ถูกต้อง (hex) — กันอัดไฟล์ผิดรุ่น")
            sb.AppendLine()
            sb.AppendLine("# --- ขั้นตอนเขียน ---")
            sb.AppendLine("PreProg=1            # 85 02 + 28 03 01 ก่อนเข้า programming")
            sb.AppendLine("EraseRoutine=        # UDS RoutineControl id (เช่นจากเอกสาร) · ว่าง = ไม่ใช้")
            sb.AppendLine("EraseWithRange=1     # ต่อท้าย ALFID+address+size ของแต่ละ region")
            sb.AppendLine("EraseRaw=            # หรือคำสั่งดิบ hex เช่น 31 01 xx xx {ALFID} {ADDR} {SIZE}")
            sb.AppendLine("CheckRoutine=        # routine ตรวจหลังเขียน · ว่าง = ข้าม")
            sb.AppendLine("CheckRaw=")
            sb.AppendLine("LockRoutine=         # routine ล็อคการอ่าน (ถ้ามี)")
            sb.AppendLine("ResetAfter=1")
            sb.AppendLine("VerifyAfterWrite=1   # อ่านกลับมาเทียบหลังอัด")
            sb.AppendLine()
            sb.AppendLine("# --- ความปลอดภัย ---")
            sb.AppendLine("SwDid=F188           # DID ของ Software Number ที่ใช้เทียบกับไฟล์")
            sb.AppendLine("MinVolt=12.5")
            sb.AppendLine("Ready=0              # ตั้งเป็น 1 หลังตรวจทุกค่ากับข้อมูลจริงแล้วเท่านั้น")
            Return sb.ToString()
        End Function
    End Module

    ' ===================== Seed/Key DLL (มาตรฐาน GenerateKeyEx) =====================
    <UnmanagedFunctionPointer(CallingConvention.Cdecl)>
    Public Delegate Function dGenKeyExC(<[In]> seed As Byte(), seedLen As UInteger, secLevel As UInteger, <MarshalAs(UnmanagedType.LPStr)> opt As String, <[In], Out> key As Byte(), maxKeyLen As UInteger, ByRef actualLen As UInteger) As Integer
    <UnmanagedFunctionPointer(CallingConvention.StdCall)>
    Public Delegate Function dGenKeyExS(<[In]> seed As Byte(), seedLen As UInteger, secLevel As UInteger, <MarshalAs(UnmanagedType.LPStr)> opt As String, <[In], Out> key As Byte(), maxKeyLen As UInteger, ByRef actualLen As UInteger) As Integer

    Public Module SeedKey
        ' คืน key หรือ Nothing (err บอกเหตุผล)
        Public Function Compute(dllPath As String, conv As String, seed As Byte(), level As Byte, opt As String, ByRef err As String) As Byte()
            err = ""
            If Not File.Exists(dllPath) Then err = "ไม่พบไฟล์ " & dllPath : Return Nothing
            Dim h = Native.LoadLibrary(dllPath)
            If h = IntPtr.Zero Then
                err = "โหลด DLL ไม่ได้ (โปรแกรมนี้เป็น " & If(Environment.Is64BitProcess, "64", "32") & "-bit — DLL ต้องตรงกัน)"
                Return Nothing
            End If
            Try
                Dim fp = Native.GetProcAddress(h, "GenerateKeyEx")
                If fp = IntPtr.Zero Then err = "DLL ไม่มีฟังก์ชัน GenerateKeyEx" : Return Nothing
                Dim key(63) As Byte : Dim n As UInteger = 0 : Dim r As Integer
                If conv = "stdcall" Then
                    Dim f = CType(Marshal.GetDelegateForFunctionPointer(fp, GetType(dGenKeyExS)), dGenKeyExS)
                    r = f(seed, CUInt(seed.Length), level, If(opt, ""), key, CUInt(key.Length), n)
                Else
                    Dim f = CType(Marshal.GetDelegateForFunctionPointer(fp, GetType(dGenKeyExC)), dGenKeyExC)
                    r = f(seed, CUInt(seed.Length), level, If(opt, ""), key, CUInt(key.Length), n)
                End If
                If r <> 0 Then err = "DLL คืนค่าผิดพลาด (" & r & ")" : Return Nothing
                If n = 0 OrElse n > key.Length Then err = "DLL คืนความยาว key ผิด (" & n & ")" : Return Nothing
                Dim outKey(CInt(n) - 1) As Byte
                Array.Copy(key, outKey, CInt(n))
                Return outKey
            Catch ex As Exception
                err = "เรียก DLL ผิดพลาด: " & ex.Message
                Return Nothing
            Finally
                Native.FreeLibrary(h)
            End Try
        End Function
    End Module

    ' ===================== หน้าแก้ไขโปรไฟล์แฟลช =====================
    Public Class ProfileEditForm
        Inherits Form
        Private ReadOnly path As String
        Private txt As TextBox
        Private chk As TextBox
        Public Saved As Boolean = False

        Public Sub New(filePath As String, initialText As String)
            path = filePath
            Me.Text = "โปรไฟล์แฟลช — " & IO.Path.GetFileName(filePath) : Me.Size = New Size(820, 720)
            Me.StartPosition = FormStartPosition.CenterParent : Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.Sizable : Me.MinimumSize = New Size(700, 560)
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try
            Dim lt As New Label() : lt.Text = "โปรไฟล์แฟลช: " & IO.Path.GetFileName(filePath) : lt.ForeColor = Color.FromArgb(120, 200, 255) : lt.Font = New Font("Tahoma", 12, FontStyle.Bold) : lt.SetBounds(16, 10, 760, 26) : lt.BackColor = Color.Transparent : Me.Controls.Add(lt)
            Dim lw As New Label() : lw.Text = "⚠️ ใส่เฉพาะค่าจากข้อมูลจริงของกล่อง — ค่าผิดทำให้กล่องพังได้ · ตั้ง Ready=1 เมื่อตรวจครบแล้วเท่านั้น" : lw.ForeColor = Color.FromArgb(230, 170, 70) : lw.Font = New Font("Tahoma", 9) : lw.SetBounds(18, 38, 760, 18) : lw.BackColor = Color.Transparent : Me.Controls.Add(lw)
            txt = New TextBox() : txt.Multiline = True : txt.ScrollBars = ScrollBars.Both : txt.WordWrap = False : txt.AcceptsTab = True
            txt.SetBounds(16, 62, 772, 430) : txt.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
            txt.BackColor = Color.FromArgb(10, 16, 30) : txt.ForeColor = Color.FromArgb(200, 225, 255) : txt.BorderStyle = BorderStyle.FixedSingle : txt.Font = New Font("Consolas", 10)
            txt.Text = initialText : Me.Controls.Add(txt)
            Dim y = 500
            AddBtn("ตรวจความพร้อม", 16, y, 150, Color.FromArgb(14, 155, 214), AddressOf OnCheck)
            AddBtn("เลือก Seed/Key DLL", 172, y, 170, Color.FromArgb(44, 72, 120), AddressOf OnPickDll)
            AddBtn("บันทึก", 520, y, 130, Color.FromArgb(30, 111, 224), AddressOf OnSave)
            AddBtn("ปิด", 656, y, 132, Color.FromArgb(64, 80, 116), Sub(o As Object, ev As EventArgs) Me.Close())
            chk = New TextBox() : chk.Multiline = True : chk.ReadOnly = True : chk.ScrollBars = ScrollBars.Vertical
            chk.SetBounds(16, y + 44, 772, 120) : chk.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
            chk.BackColor = Color.FromArgb(8, 14, 26) : chk.ForeColor = Color.FromArgb(120, 230, 160) : chk.BorderStyle = BorderStyle.FixedSingle : chk.Font = New Font("Tahoma", 9)
            Me.Controls.Add(chk)
        End Sub

        Private Sub AddBtn(cap As String, x As Integer, y As Integer, w As Integer, col As Color, h As EventHandler)
            Dim b As New Button() : b.Text = cap : b.SetBounds(x, y, w, 36) : b.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left
            If x > 400 Then b.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
            b.FlatStyle = FlatStyle.Flat : b.FlatAppearance.BorderSize = 0 : b.BackColor = col : b.ForeColor = Color.White : b.Font = New Font("Tahoma", 9.5F, FontStyle.Bold)
            AddHandler b.Click, h : Me.Controls.Add(b)
        End Sub

        Private Sub OnSave(s As Object, e As EventArgs)
            Try
                File.WriteAllText(path, txt.Text, New UTF8Encoding(False))
                Saved = True
                OnCheck(Nothing, Nothing)
                chk.Text = "บันทึกแล้ว: " & path & vbCrLf & chk.Text
            Catch ex As Exception
                chk.Text = "บันทึกไม่ได้: " & ex.Message
            End Try
        End Sub

        Private Sub OnCheck(s As Object, e As EventArgs)
            Dim tmp = IO.Path.Combine(IO.Path.GetTempPath(), "jf_check.jfp")
            Try
                File.WriteAllText(tmp, txt.Text, New UTF8Encoding(False))
                Dim p = FlashProfile.Load(tmp) : p.FilePath = path
                Dim er As New List(Of String)() : Dim wr As New List(Of String)()
                p.Check(True, er, wr)
                Dim sb As New StringBuilder()
                If er.Count = 0 Then
                    sb.AppendLine("✓ พร้อมใช้งาน — " & p.Regions.Count & " region · ไฟล์ " & p.ImageSize.ToString("N0") & " bytes")
                Else
                    sb.AppendLine("✗ ยังใช้ไม่ได้:")
                    For Each x In er : sb.AppendLine("   • " & x) : Next
                End If
                If wr.Count > 0 Then
                    sb.AppendLine("คำเตือน:")
                    For Each x In wr : sb.AppendLine("   • " & x) : Next
                End If
                chk.ForeColor = If(er.Count = 0, Color.FromArgb(120, 230, 160), Color.FromArgb(255, 150, 120))
                chk.Text = sb.ToString()
            Catch ex As Exception
                chk.Text = "ตรวจไม่ได้: " & ex.Message
            Finally
                Try : File.Delete(tmp) : Catch : End Try
            End Try
        End Sub

        Private Sub OnPickDll(s As Object, e As EventArgs)
            Dim d As New OpenFileDialog() : d.Filter = "Seed/Key DLL (*.dll)|*.dll"
            If d.ShowDialog() <> DialogResult.OK Then Return
            Dim lines As New List(Of String)(txt.Text.Replace(vbCrLf, vbLf).Split(CChar(vbLf)))
            Dim done = False
            For i = 0 To lines.Count - 1
                If lines(i).Trim().ToLower().StartsWith("seedkeydll") Then lines(i) = "SeedKeyDll=" & d.FileName : done = True : Exit For
            Next
            If Not done Then lines.Add("SeedKeyDll=" & d.FileName)
            txt.Text = String.Join(vbCrLf, lines)
            OnCheck(Nothing, Nothing)
        End Sub
    End Class

    ' ===================== ComboBox ธีมมืด (วาดทั้งกล่องเอง — Windows วาดช่องปิดเป็นสีขาวเสมอ) =====================
    Public Class DarkCombo
        Inherits ComboBox
        Private hover As Boolean = False
        Public Sub New()
            DropDownStyle = ComboBoxStyle.DropDownList : DrawMode = DrawMode.OwnerDrawFixed : FlatStyle = FlatStyle.Flat
            BackColor = Color.FromArgb(18, 28, 48) : ForeColor = Color.White
        End Sub
        Protected Overrides Sub WndProc(ByRef m As Message)
            MyBase.WndProc(m)
            If m.Msg = &HF OrElse m.Msg = &H14 Then PaintBox()   ' WM_PAINT / WM_ERASEBKGND
        End Sub
        Private Sub PaintBox()
            If Not IsHandleCreated OrElse Width <= 0 OrElse Height <= 0 Then Return
            Using g = Graphics.FromHwnd(Handle)
                Dim r = ClientRectangle
                Using bg As New SolidBrush(BackColor) : g.FillRectangle(bg, r) : End Using
                Dim t = If(SelectedIndex >= 0, GetItemText(SelectedItem), "")
                Dim tr As New Rectangle(8, 0, Math.Max(0, r.Width - 38), r.Height)
                TextRenderer.DrawText(g, t, Font, tr, If(Enabled, ForeColor, Color.Gray), TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
                Dim ar As New Rectangle(r.Width - 28, 1, 27, r.Height - 2)
                Using ab As New SolidBrush(If(hover OrElse DroppedDown, Color.FromArgb(30, 111, 224), Color.FromArgb(30, 46, 78))) : g.FillRectangle(ab, ar) : End Using
                Dim cx = ar.X + ar.Width \ 2 : Dim cy = r.Height \ 2
                g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                Using tb As New SolidBrush(Color.White)
                    g.FillPolygon(tb, New Point() {New Point(cx - 5, cy - 2), New Point(cx + 5, cy - 2), New Point(cx, cy + 4)})
                End Using
                g.SmoothingMode = Drawing2D.SmoothingMode.None
                Using pn As New Pen(If(Focused OrElse DroppedDown, Color.FromArgb(45, 140, 255), Color.FromArgb(48, 84, 148)))
                    g.DrawRectangle(pn, 0, 0, r.Width - 1, r.Height - 1)
                End Using
            End Using
        End Sub
        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e) : hover = True : Invalidate()
        End Sub
        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e) : hover = False : Invalidate()
        End Sub
        Protected Overrides Sub OnSelectedIndexChanged(e As EventArgs)
            MyBase.OnSelectedIndexChanged(e) : Invalidate()
        End Sub
        Protected Overrides Sub OnDropDownClosed(e As EventArgs)
            MyBase.OnDropDownClosed(e) : Invalidate()
        End Sub
        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e) : Invalidate()
        End Sub
        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e) : Invalidate()
        End Sub
    End Class

    Public Class MainForm
        Inherits Form
        Private dev As J2534Device
        Private cboIface As ComboBox
        Private cboBrand As ComboBox
        Private cboModel As ComboBox
        Private pnlLeft As Panel
        Private pages As Panel()
        Private ReadOnly tabLbls As New List(Of Label)()
        Private Shared ReadOnly UiFont As String = PickUiFont()
        Private lblEcuType As Label
        Private lblConn As Label
        Private dtcBox As TextBox
        Private ReadOnly catalog As New Dictionary(Of String, List(Of ModuleCfg))()
        Private lblV As Label
        Private vtmr As Timer
        Private utmr As Timer
        Private ifaceList As List(Of KeyValuePair(Of String, String))
        Private con As TextBox
        Private lblStatus As Label
        Private pbar As Panel
        Private progVal As Integer = 0
        Private progLabel As String = "พร้อม"
        Private uiScale As Single = 1.0F
        Private origSize As Size
        Private ReadOnly origBounds As New Dictionary(Of Control, Rectangle)()
        Private ReadOnly origFont As New Dictionary(Of Control, Single)()
        Private lblLic As Label
        Private curMod As ModuleCfg
        Private curProf As FlashProfile
        Private connProf As FlashProfile
        Private profList As New List(Of FlashProfile)()
        Private cboProf As ComboBox
        Private lblProfState As Label
        Private fileBuf() As Byte
        Private fileName As String = ""
        Private btnMin, btnMax, btnClose As Button   ' ปุ่มหัวหน้าต่าง UI เอง

        Private Class BtnState
            Public Text As String
            Public Base As Color
            Public Hover As Boolean
        End Class

        Public Sub New()
            Me.Text = AppInfo.APP_NAME & "  V" & AppInfo.VERSION
            Me.Size = New Size(980, 700) : Me.StartPosition = FormStartPosition.CenterScreen
            Me.BackColor = Color.FromArgb(8, 13, 26)
            Me.AutoScaleMode = AutoScaleMode.None
            Me.DoubleBuffered = True : Me.ResizeRedraw = True
            Me.MinimumSize = New Size(900, 580)
            Me.FormBorderStyle = FormBorderStyle.None          ' ใช้หัวหน้าต่าง UI ของเราเอง
            Try : Me.Icon = LogoRes.AppIcon() : Catch : End Try

            ' ----- ปุ่มหัวหน้าต่าง (ย่อ/ขยาย/ปิด) มุมบนขวา -----
            btnMin = MakeCapBtn("0", Color.FromArgb(40, 70, 120))
            AddHandler btnMin.Click, Sub(se As Object, ev As EventArgs) Me.WindowState = FormWindowState.Minimized
            btnMax = MakeCapBtn("1", Color.FromArgb(40, 70, 120))
            AddHandler btnMax.Click, AddressOf OnToggleMax
            btnClose = MakeCapBtn("r", Color.FromArgb(200, 55, 55))
            AddHandler btnClose.Click, Sub(se As Object, ev As EventArgs) Me.Close()
            Me.Controls.Add(btnMin) : Me.Controls.Add(btnMax) : Me.Controls.Add(btnClose)
            PositionCaption()

            dev = New J2534Device()
            Config.Load()

            ' ===== แผงซ้าย: การเชื่อมต่อ + DTC =====
            pnlLeft = New Panel() : pnlLeft.SetBounds(14, 72, 300, Me.ClientSize.Height - 72 - 50)
            pnlLeft.BackColor = Color.FromArgb(14, 22, 40) : pnlLeft.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left
            AddHandler pnlLeft.Paint, Sub(se As Object, pe As PaintEventArgs)
                                          Using pen As New Pen(Color.FromArgb(48, 84, 148)) : pe.Graphics.DrawRectangle(pen, 0, 0, pnlLeft.Width - 1, pnlLeft.Height - 1) : End Using
                                          Using pen As New Pen(Color.FromArgb(45, 140, 255), 2) : pe.Graphics.DrawLine(pen, 1, 1, pnlLeft.Width - 2, 1) : End Using
                                      End Sub
            Me.Controls.Add(pnlLeft)

            CapLbl(pnlLeft, "การเชื่อมต่อ", 12, 10, Color.FromArgb(120, 200, 255))
            SubLbl(pnlLeft, "ยี่ห้อรถ", 12, 38)
            cboBrand = ThemeCombo(pnlLeft, 12, 58, 276) : AddHandler cboBrand.SelectedIndexChanged, AddressOf OnBrandChanged
            SubLbl(pnlLeft, "รุ่นรถ", 12, 92)
            cboModel = ThemeCombo(pnlLeft, 12, 112, 276) : AddHandler cboModel.SelectedIndexChanged, AddressOf OnModelChanged
            SubLbl(pnlLeft, "โปรไฟล์แฟลช (ดูด/อัด)", 12, 146)
            cboProf = ThemeCombo(pnlLeft, 12, 166, 188) : AddHandler cboProf.SelectedIndexChanged, AddressOf OnProfChanged
            NiceBtnIn(pnlLeft, "แก้ไข", 206, 163, 80, AddressOf OnEditProfile, Color.FromArgb(44, 72, 120))
            lblProfState = SubLbl(pnlLeft, "", 12, 198) : lblProfState.Width = 276
            SubLbl(pnlLeft, "อุปกรณ์ (J2534)", 12, 226)
            cboIface = ThemeCombo(pnlLeft, 12, 246, 188)
            NiceBtnIn(pnlLeft, "รีเฟรช", 206, 243, 80, AddressOf OnRefresh, Color.FromArgb(44, 72, 120))
            NiceBtnIn(pnlLeft, "เชื่อมต่อ", 12, 286, 134, AddressOf OnConnect, Color.FromArgb(30, 111, 224))
            NiceBtnIn(pnlLeft, "ตัดการเชื่อมต่อ", 152, 286, 134, AddressOf OnDisconnect, Color.FromArgb(64, 80, 116))
            lblConn = SubLbl(pnlLeft, "สถานะ: ยังไม่ได้เชื่อมต่อ", 12, 330) : lblConn.Width = 276
            lblV = New Label() : lblV.Text = "โวลต์  --.- V" : lblV.ForeColor = Color.FromArgb(120, 230, 160) : lblV.Font = New Font(UiFont, 14, FontStyle.Bold) : lblV.SetBounds(12, 352, 276, 28) : lblV.BackColor = Color.Transparent : pnlLeft.Controls.Add(lblV)

            CapLbl(pnlLeft, "รหัสข้อผิดพลาด (DTC)", 12, 392, Color.FromArgb(230, 170, 70))
            NiceBtnIn(pnlLeft, "อ่าน DTC", 12, 418, 134, AddressOf OnReadDtc, Color.FromArgb(14, 155, 214))
            NiceBtnIn(pnlLeft, "ลบ DTC", 152, 418, 134, AddressOf OnClearDtc, Color.FromArgb(64, 80, 116))
            SubLbl(pnlLeft, "ผลลัพธ์ DTC/การทำงาน แสดงที่ log ด้านขวา", 12, 460).Width = 276

            ' ===== แท็บขวา =====
            Dim tabHost As New Panel() : tabHost.SetBounds(328, 72, Me.ClientSize.Width - 328 - 14, Me.ClientSize.Height - 72 - 50)
            tabHost.BackColor = Color.FromArgb(12, 19, 36) : tabHost.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right : Me.Controls.Add(tabHost)
            AddHandler tabHost.Paint, Sub(se As Object, pe As PaintEventArgs)
                                          Using pen As New Pen(Color.FromArgb(48, 84, 148))
                                              pe.Graphics.DrawRectangle(pen, 0, 0, tabHost.Width - 1, tabHost.Height - 1)
                                              pe.Graphics.DrawLine(pen, 0, 44, tabHost.Width, 44)
                                          End Using
                                          Using pen As New Pen(Color.FromArgb(45, 140, 255), 2) : pe.Graphics.DrawLine(pen, 1, 1, tabHost.Width - 2, 1) : End Using
                                      End Sub
            Dim tFlash As New Panel() : tFlash.SetBounds(1, 45, tabHost.Width - 2, tabHost.Height - 46) : tFlash.BackColor = Color.FromArgb(12, 19, 36) : tFlash.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right : tabHost.Controls.Add(tFlash)
            Dim tLive As New Panel() : tLive.SetBounds(1, 45, tabHost.Width - 2, tabHost.Height - 46) : tLive.BackColor = Color.FromArgb(12, 19, 36) : tLive.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right : tabHost.Controls.Add(tLive)
            pages = New Panel() {tFlash, tLive}
            MkTab(tabHost, "อ่าน / เขียน Flash ECU", 0, 10, 200)
            MkTab(tabHost, "ข้อมูลสด / DTC", 1, 216, 160)
            SelectTab(0)

            lblEcuType = New Label() : lblEcuType.Text = "ประเภท ECU: (เลือกยี่ห้อ/รุ่น)" : lblEcuType.ForeColor = Color.White : lblEcuType.Font = New Font(UiFont, 11.5F, FontStyle.Bold) : lblEcuType.SetBounds(14, 10, 620, 28) : lblEcuType.BackColor = Color.Transparent : lblEcuType.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right : tFlash.Controls.Add(lblEcuType)
            NiceBtnIn(tFlash, "เช็ค Identity ECU", 14, 44, 160, AddressOf OnEcuInfo, Color.FromArgb(14, 155, 214))
            NiceBtnIn(tFlash, "ดูดไฟล์", 182, 44, 120, AddressOf OnReadFlash, Color.FromArgb(44, 62, 100))
            NiceBtnIn(tFlash, "อัดไฟล์", 310, 44, 120, AddressOf OnWriteFlash, Color.FromArgb(150, 62, 62))
            NiceBtnIn(tFlash, "เปิดไฟล์", 14, 86, 108, AddressOf OnOpenFile, Color.FromArgb(44, 72, 120))
            NiceBtnIn(tFlash, "บันทึกไฟล์", 130, 86, 108, AddressOf OnSaveFile, Color.FromArgb(44, 72, 120))
            NiceBtnIn(tFlash, "ข้อมูลไฟล์", 246, 86, 108, AddressOf OnFileInfo, Color.FromArgb(44, 72, 120))
            NiceBtnIn(tFlash, "ซ่อม Checksum", 362, 86, 130, AddressOf OnFixChecksum, Color.FromArgb(44, 72, 120))
            pbar = New Panel() : pbar.SetBounds(14, 130, tFlash.Width - 28, 24) : pbar.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            AddHandler pbar.Paint, AddressOf PaintProg : tFlash.Controls.Add(pbar)
            con = New TextBox() : con.Multiline = True : con.ScrollBars = ScrollBars.Both : con.WordWrap = False
            con.Font = New Font(UiFont, 9.5F) : con.BackColor = Color.FromArgb(10, 16, 30) : con.ForeColor = Color.FromArgb(200, 225, 255) : con.BorderStyle = BorderStyle.FixedSingle
            con.SetBounds(14, 162, tFlash.Width - 28, tFlash.Height - 162 - 12) : con.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right : tFlash.Controls.Add(con)

            NiceBtnIn(tLive, "ค่าสด (Live)", 14, 16, 150, AddressOf OnLive, Color.FromArgb(20, 140, 120))
            NiceBtnIn(tLive, "ประวัติ", 172, 16, 120, AddressOf OnHistory, Color.FromArgb(44, 72, 120))
            SubLbl(tLive, "กด 'ค่าสด' เพื่อดูค่าเรียลไทม์จากกล่อง · รหัส DTC ดูที่แผงซ้าย", 16, 60).Width = 580

            ' ===== แถบล่าง =====
            lblStatus = New Label() : lblStatus.SetBounds(20, Me.ClientSize.Height - 40, 420, 24) : lblStatus.ForeColor = Color.FromArgb(150, 185, 220) : lblStatus.BackColor = Color.Transparent : lblStatus.Font = New Font(UiFont, 9) : lblStatus.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left : Me.Controls.Add(lblStatus)
            lblLic = New Label() : lblLic.SetBounds(Me.ClientSize.Width - 560, Me.ClientSize.Height - 42, 270, 26) : lblLic.ForeColor = Color.FromArgb(120, 230, 160) : lblLic.BackColor = Color.Transparent : lblLic.Font = New Font(UiFont, 9, FontStyle.Bold) : lblLic.TextAlign = ContentAlignment.MiddleRight : lblLic.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right : Me.Controls.Add(lblLic)
            Dim bUpd = NiceButton("ตรวจอัปเดต", Me.ClientSize.Width - 278, Me.ClientSize.Height - 44, 128, AddressOf OnCheckUpdate, Color.FromArgb(44, 72, 120)) : bUpd.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
            Dim bSet = NiceButton("ตั้งค่า", Me.ClientSize.Width - 142, Me.ClientSize.Height - 44, 128, AddressOf OnSettings, Color.FromArgb(30, 111, 224)) : bSet.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right

            BuildCatalog()
            RefreshStatus()
            vtmr = New Timer() : vtmr.Interval = 2000 : AddHandler vtmr.Tick, AddressOf OnVTick : vtmr.Start()
            utmr = New Timer() : utmr.Interval = 1500 : AddHandler utmr.Tick, AddressOf OnUpdTick : utmr.Start()
            AddHandler Me.Resize, AddressOf OnFormResize

            Log(AppInfo.APP_NAME & " V" & AppInfo.VERSION & " พร้อมใช้งาน")
            Log("เลือกยี่ห้อ/รุ่น ทางซ้าย แล้วกดเชื่อมต่อ")
            If cboBrand.Items.Count > 0 Then cboBrand.SelectedIndex = 0
            OnRefresh(Nothing, Nothing)
        End Sub

        Private Sub OnFormResize(s As Object, e As EventArgs)
            PositionCaption()
        End Sub
        Private Function CapLbl(cont As Control, text As String, x As Integer, y As Integer, col As Color) As Label
            Dim l As New Label() : l.Text = text : l.ForeColor = col : l.Font = New Font(UiFont, 11, FontStyle.Bold) : l.SetBounds(x, y, 276, 24) : l.BackColor = Color.Transparent : cont.Controls.Add(l) : Return l
        End Function
        Private Function SubLbl(cont As Control, text As String, x As Integer, y As Integer) As Label
            Dim l As New Label() : l.Text = text : l.ForeColor = Color.FromArgb(150, 185, 220) : l.Font = New Font(UiFont, 9.5F) : l.SetBounds(x, y, 276, 22) : l.BackColor = Color.Transparent : cont.Controls.Add(l) : Return l
        End Function
        Private Function ThemeCombo(cont As Control, x As Integer, y As Integer, w As Integer) As ComboBox
            Dim c As New DarkCombo()
            c.ItemHeight = 22 : c.Font = New Font(UiFont, 9.5F)
            c.BackColor = Color.FromArgb(18, 28, 48) : c.ForeColor = Color.White : c.SetBounds(x, y, w, 28)
            AddHandler c.DrawItem, AddressOf DrawComboItem
            cont.Controls.Add(c) : Return c
        End Function
        ' วาด combobox ธีมมืด (ทั้งช่องที่เลือกและรายการ dropdown)
        Private Sub DrawComboItem(s As Object, e As DrawItemEventArgs)
            Dim c = CType(s, ComboBox)
            Dim sel = (e.State And DrawItemState.Selected) <> 0 AndAlso (e.State And DrawItemState.ComboBoxEdit) = 0
            Using bg As New SolidBrush(If(sel, Color.FromArgb(30, 111, 224), Color.FromArgb(18, 28, 48)))
                e.Graphics.FillRectangle(bg, e.Bounds)
            End Using
            If e.Index >= 0 Then
                Dim r As New Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height)
                TextRenderer.DrawText(e.Graphics, c.GetItemText(c.Items(e.Index)), c.Font, r, Color.White, TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End If
        End Sub
        Private Sub MkTab(host As Control, text As String, idx As Integer, x As Integer, w As Integer)
            Dim l As New Label() : l.Text = text : l.Tag = idx : l.TextAlign = ContentAlignment.MiddleCenter
            l.Font = New Font(UiFont, 10, FontStyle.Bold) : l.SetBounds(x, 8, w, 36) : l.Cursor = Cursors.Hand
            AddHandler l.Click, Sub(o As Object, ev As EventArgs) SelectTab(CInt(CType(o, Label).Tag))
            host.Controls.Add(l) : tabLbls.Add(l)
        End Sub
        Private Sub SelectTab(i As Integer)
            For k = 0 To pages.Length - 1
                pages(k).Visible = (k = i)
            Next
            For Each l In tabLbls
                Dim isSel = (CInt(l.Tag) = i)
                l.BackColor = If(isSel, Color.FromArgb(30, 111, 224), Color.FromArgb(22, 34, 58))
                l.ForeColor = If(isSel, Color.White, Color.FromArgb(150, 185, 220))
            Next
        End Sub
        ' ฟอนต์ที่มีอักษรไทยในตัว (กันไทยตัวเล็ก/เพี้ยนเวลาปนอังกฤษ)
        Private Shared Function PickUiFont() As String
            Try
                Using f As New Font("Leelawadee UI", 9)
                    If f.Name = "Leelawadee UI" Then Return "Leelawadee UI"
                End Using
            Catch
            End Try
            Return "Tahoma"
        End Function

        ' ---------- สเกลทุกอย่างให้สมส่วนตามขนาดจอ ----------
        ' ---------- หัวหน้าต่าง UI เอง (ปุ่ม + ลาก + ปรับขนาด) ----------
        Private Function MakeCapBtn(glyph As String, hoverCol As Color) As Button
            Dim b As New Button()
            b.Text = glyph : b.Font = New Font("Marlett", 9)
            b.FlatStyle = FlatStyle.Flat : b.FlatAppearance.BorderSize = 0
            b.BackColor = Color.FromArgb(15, 30, 60)
            b.FlatAppearance.MouseOverBackColor = hoverCol
            b.FlatAppearance.MouseDownBackColor = hoverCol
            b.ForeColor = Color.White : b.TabStop = False
            Return b
        End Function

        Private Sub OnToggleMax(s As Object, e As EventArgs)
            If Me.WindowState = FormWindowState.Maximized Then
                Me.WindowState = FormWindowState.Normal : btnMax.Text = "1"
            Else
                Me.WindowState = FormWindowState.Maximized : btnMax.Text = "2"
            End If
        End Sub

        Private Sub PositionCaption()
            If btnClose Is Nothing Then Return
            Dim u = uiScale
            Dim bw = CInt(44 * u) : Dim bh = CInt(30 * u) : Dim ty = CInt(6 * u) : Dim gap = CInt(2 * u)
            Dim f As New Font("Marlett", Math.Max(7.0F, 9 * u))
            Dim rightX = Me.ClientSize.Width - CInt(6 * u)
            btnClose.SetBounds(rightX - bw, ty, bw, bh) : btnClose.Font = f
            btnMax.SetBounds(btnClose.Left - gap - bw, ty, bw, bh) : btnMax.Font = f
            btnMin.SetBounds(btnMax.Left - gap - bw, ty, bw, bh) : btnMin.Font = f
            btnMin.BringToFront() : btnMax.BringToFront() : btnClose.BringToFront()
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            Const WM_NCHITTEST As Integer = &H84
            Const WM_GETMINMAXINFO As Integer = &H24
            If m.Msg = WM_GETMINMAXINFO Then
                Try
                    Dim mmi = CType(Marshal.PtrToStructure(m.LParam, GetType(MINMAXINFO)), MINMAXINFO)
                    Dim scr = Screen.FromHandle(Me.Handle)
                    mmi.ptMaxPosition.x = scr.WorkingArea.Left - scr.Bounds.Left
                    mmi.ptMaxPosition.y = scr.WorkingArea.Top - scr.Bounds.Top
                    mmi.ptMaxSize.x = scr.WorkingArea.Width
                    mmi.ptMaxSize.y = scr.WorkingArea.Height
                    mmi.ptMinTrackSize.x = Me.MinimumSize.Width
                    mmi.ptMinTrackSize.y = Me.MinimumSize.Height
                    Marshal.StructureToPtr(mmi, m.LParam, True)
                Catch
                End Try
                Return
            End If
            If m.Msg = WM_NCHITTEST AndAlso Me.WindowState = FormWindowState.Normal Then
                Dim lp = m.LParam.ToInt32()
                Dim gx = lp And &HFFFF : If gx > 32767 Then gx -= 65536
                Dim gy = (lp >> 16) And &HFFFF : If gy > 32767 Then gy -= 65536
                Dim p = Me.PointToClient(New Point(gx, gy))
                Dim b = 6 : Dim w = Me.ClientSize.Width : Dim h = Me.ClientSize.Height
                Dim lft = p.X <= b : Dim rgt = p.X >= w - b : Dim tp = p.Y <= b : Dim bt = p.Y >= h - b
                If tp AndAlso lft Then m.Result = New IntPtr(13) : Return
                If tp AndAlso rgt Then m.Result = New IntPtr(14) : Return
                If bt AndAlso lft Then m.Result = New IntPtr(16) : Return
                If bt AndAlso rgt Then m.Result = New IntPtr(17) : Return
                If lft Then m.Result = New IntPtr(10) : Return
                If rgt Then m.Result = New IntPtr(11) : Return
                If tp Then m.Result = New IntPtr(12) : Return
                If bt Then m.Result = New IntPtr(15) : Return
                If p.Y <= CInt(62 * uiScale) Then m.Result = New IntPtr(2) : Return   ' HTCAPTION = ลากย้าย
                m.Result = New IntPtr(1) : Return                                      ' HTCLIENT
            End If
            MyBase.WndProc(m)
        End Sub

        ' ให้หน้าต่าง borderless มีความสามารถ พับ/ขยาย/คืนค่า + ปุ่มใน taskbar (กันหายตอนกดพับ)
        Protected Overrides ReadOnly Property CreateParams As CreateParams
            Get
                Dim cp = MyBase.CreateParams
                cp.Style = cp.Style Or &H80000 Or &H20000 Or &H10000   ' WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX
                Return cp
            End Get
        End Property

        Private Sub InitScaling()
            origSize = Me.ClientSize
            For Each c As Control In Me.Controls
                If c Is btnMin OrElse c Is btnMax OrElse c Is btnClose Then Continue For
                c.Anchor = AnchorStyles.Top Or AnchorStyles.Left
                origBounds(c) = c.Bounds
                origFont(c) = c.Font.Size
            Next
            AddHandler Me.Resize, AddressOf OnResizeScale
        End Sub

        Private Sub OnResizeScale(s As Object, e As EventArgs)
            If Me.WindowState = FormWindowState.Minimized Then Return
            If origSize.Width = 0 OrElse origSize.Height = 0 Then Return
            Dim sx = Me.ClientSize.Width / CSng(origSize.Width)
            Dim sy = Me.ClientSize.Height / CSng(origSize.Height)
            uiScale = Math.Min(sx, sy)
            For Each kv In origBounds
                Dim c = kv.Key : Dim r = kv.Value
                c.SetBounds(CInt(r.Left * sx), CInt(r.Top * sy), CInt(r.Width * sx), CInt(r.Height * sy))
                Try
                    c.Font = New Font(c.Font.FontFamily, Math.Max(6.0F, origFont(c) * uiScale), c.Font.Style)
                Catch
                End Try
                If TypeOf c Is Button AndAlso TypeOf c.Tag Is BtnState Then
                    c.Region = RoundRegion(c.Width, c.Height, CInt(9 * uiScale))
                End If
            Next
            PositionCaption()
            Me.Invalidate()
        End Sub

        ' ---------- ปุ่มสวยมีมิติ ----------
        Private Function NiceButton(text As String, x As Integer, y As Integer, w As Integer, handler As EventHandler, baseCol As Color) As Button
            Return NiceBtnIn(Me, text, x, y, w, handler, baseCol)
        End Function
        Private Function NiceBtnIn(cont As Control, text As String, x As Integer, y As Integer, w As Integer, handler As EventHandler, baseCol As Color) As Button
            Dim b As New Button()
            b.SetBounds(x, y, w, 34) : b.Text = "" : b.FlatStyle = FlatStyle.Flat
            b.FlatAppearance.BorderSize = 0 : b.BackColor = Color.FromArgb(8, 13, 26)
            b.Font = New Font(UiFont, 9.5F, FontStyle.Bold)
            b.Region = RoundRegion(w, 34, 9)
            Dim st As New BtnState() : st.Text = text : st.Base = baseCol : st.Hover = False
            b.Tag = st
            AddHandler b.Paint, AddressOf PaintButton
            AddHandler b.MouseEnter, AddressOf BtnEnter
            AddHandler b.MouseLeave, AddressOf BtnLeave
            AddHandler b.Click, handler
            cont.Controls.Add(b)
            Return b
        End Function

        Private Sub BtnEnter(s As Object, e As EventArgs)
            Dim b = DirectCast(s, Button) : DirectCast(b.Tag, BtnState).Hover = True : b.Invalidate()
        End Sub
        Private Sub BtnLeave(s As Object, e As EventArgs)
            Dim b = DirectCast(s, Button) : DirectCast(b.Tag, BtnState).Hover = False : b.Invalidate()
        End Sub

        Private Shared Function Shade(c As Color, f As Double) As Color
            Dim r = CInt(Math.Max(0, Math.Min(255, c.R * f)))
            Dim g = CInt(Math.Max(0, Math.Min(255, c.G * f)))
            Dim bb = CInt(Math.Max(0, Math.Min(255, c.B * f)))
            Return Color.FromArgb(r, g, bb)
        End Function

        Private Sub PaintButton(s As Object, e As PaintEventArgs)
            Dim b = DirectCast(s, Button) : Dim st = DirectCast(b.Tag, BtnState)
            Dim g = e.Graphics : g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            Dim top = Shade(st.Base, If(st.Hover, 1.35, 1.12))
            Dim bot = Shade(st.Base, If(st.Hover, 1.05, 0.82))
            Using br As New Drawing2D.LinearGradientBrush(b.ClientRectangle, top, bot, 90.0F)
                g.FillRectangle(br, b.ClientRectangle)
            End Using
            Using pen As New Pen(Color.FromArgb(90, 255, 255, 255))
                g.DrawLine(pen, 3, 1, b.Width - 4, 1)
            End Using
            Using pen As New Pen(Shade(st.Base, 0.6))
                g.DrawLine(pen, 3, b.Height - 2, b.Width - 4, b.Height - 2)
            End Using
            TextRenderer.DrawText(g, st.Text, b.Font, b.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        End Sub

        Private Shared Function RoundRegion(w As Integer, h As Integer, r As Integer) As Region
            Return New Region(RoundPath(New Rectangle(0, 0, w, h), r))
        End Function
        Private Shared Function RoundPath(rc As Rectangle, r As Integer) As Drawing2D.GraphicsPath
            Dim gp As New Drawing2D.GraphicsPath()
            gp.AddArc(rc.X, rc.Y, r, r, 180, 90)
            gp.AddArc(rc.Right - r, rc.Y, r, r, 270, 90)
            gp.AddArc(rc.Right - r, rc.Bottom - r, r, r, 0, 90)
            gp.AddArc(rc.X, rc.Bottom - r, r, r, 90, 90)
            gp.CloseFigure()
            Return gp
        End Function

        ' ---------- พื้นหลัง + header + การ์ด ----------
        Protected Overrides Sub OnPaintBackground(e As PaintEventArgs)
            Dim g = e.Graphics : g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            Using b As New Drawing2D.LinearGradientBrush(Me.ClientRectangle, Color.FromArgb(12, 19, 36), Color.FromArgb(5, 9, 18), 90.0F)
                g.FillRectangle(b, Me.ClientRectangle)
            End Using
            ' header (สเกลตาม uiScale)
            Dim u = uiScale
            Dim hh = CInt(62 * u)
            Dim hdr As New Rectangle(0, 0, Me.ClientSize.Width, hh)
            Using b As New Drawing2D.LinearGradientBrush(hdr, Color.FromArgb(20, 44, 92), Color.FromArgb(10, 22, 48), 90.0F)
                g.FillRectangle(b, hdr)
            End Using
            Using pen As New Pen(Color.FromArgb(45, 140, 255), 2)
                g.DrawLine(pen, 0, hh, Me.ClientSize.Width, hh)
            End Using
            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            Dim lg = LogoRes.Img()
            If lg IsNot Nothing Then
                g.DrawImage(lg, CInt(12 * u), CInt(6 * u), CInt(50 * u), CInt(50 * u))
            Else
                Using lb As New Drawing2D.LinearGradientBrush(New Rectangle(CInt(20 * u), CInt(16 * u), CInt(30 * u), CInt(30 * u)), Color.FromArgb(80, 180, 255), Color.FromArgb(30, 90, 200), 45.0F)
                    g.FillEllipse(lb, CInt(20 * u), CInt(16 * u), CInt(30 * u), CInt(30 * u))
                End Using
            End If
            Using f As New Font("Segoe UI", 17 * u, FontStyle.Bold)
                g.DrawString("JET FLASH", f, Brushes.White, 70 * u, 10 * u)
            End Using
            Using f As New Font("Segoe UI", 9 * u)
                g.DrawString("V" & AppInfo.VERSION & "   " & AppInfo.SHOP, f, New SolidBrush(Color.FromArgb(150, 185, 220)), 72 * u, 38 * u)
            End Using
        End Sub

        Private Sub DrawCard(g As Graphics, ctrl As Control)
            If ctrl Is Nothing Then Return
            Dim r = ctrl.Bounds : r.Inflate(9, 9)
            Using sh As New SolidBrush(Color.FromArgb(55, 0, 0, 0))
                Using p = RoundPath(New Rectangle(r.X + 3, r.Y + 5, r.Width, r.Height), 12) : g.FillPath(sh, p) : End Using
            End Using
            Using b As New SolidBrush(Color.FromArgb(14, 22, 40))
                Using p = RoundPath(r, 12) : g.FillPath(b, p) : End Using
            End Using
            Using pen As New Pen(Color.FromArgb(48, 84, 148))
                Using p = RoundPath(r, 12) : g.DrawPath(pen, p) : End Using
            End Using
            Using pen As New Pen(Color.FromArgb(45, 140, 255), 2)
                g.DrawLine(pen, r.X + 12, r.Y + 1, r.X + r.Width - 12, r.Y + 1)
            End Using
        End Sub

        Private Sub Log(s As String)
            con.AppendText(s & vbCrLf) : con.SelectionStart = con.TextLength : con.ScrollToCaret()
        End Sub

        ' เมนูยี่ห้อ -> โมดูล (อิงรูป ASJ)
        Private Sub AddCat(brand As String, label As String, proto As UInteger, baud As UInteger, chip As String)
            If Not catalog.ContainsKey(brand) Then catalog(brand) = New List(Of ModuleCfg)() : cboBrand.Items.Add(brand)
            catalog(brand).Add(New ModuleCfg(label, proto, baud, chip))
        End Sub

        Private Sub BuildCatalog()
            Dim CAN As UInteger = J2534Device.ISO15765
            Dim KL As UInteger = J2534Device.ISO14230

            AddCat("ISUZU", "D-Max 1.9 RZ4E 2019+ (Transtron CAN)", CAN, 500000, "RZ4E 2048K")
            AddCat("ISUZU", "D-Max 3.0 4JJ3 2020+ (Denso CAN)", CAN, 500000, "4JJ3")
            AddCat("ISUZU", "D-Max 2.5/3.0 4JK1/4JJ1 2012-19 (CAN)", CAN, 500000, "4JK1/4JJ1")
            AddCat("ISUZU", "D-Max/Colorado 2005-07 (Delphi MPC562 K-Line)", KL, 10400, "MPC562")
            AddCat("ISUZU", "MU-X 1.9/3.0 (Transtron CAN)", CAN, 500000, "Transtron")

            AddCat("TOYOTA", "Hilux Revo 2.4/2.8 GD 2015+ (Denso CAN)", CAN, 500000, "2GD/1GD")
            AddCat("TOYOTA", "Fortuner 2.4/2.8 (Denso CAN)", CAN, 500000, "1GD")
            AddCat("TOYOTA", "Hilux Vigo 2.5/3.0 KD 2004-15 (Denso)", CAN, 500000, "2KD/1KD")
            AddCat("TOYOTA", "Vios / Yaris / Yaris Ativ (Denso CAN)", CAN, 500000, "petrol")
            AddCat("TOYOTA", "Corolla Altis / Camry (Denso CAN)", CAN, 500000, "petrol")
            AddCat("TOYOTA", "Vios/Yaris 2007-13 (K-Line)", KL, 10400, "petrol")

            AddCat("HONDA", "City / Jazz 2014+ (Keihin CAN)", CAN, 500000, "Keihin")
            AddCat("HONDA", "Civic / Accord 2012+ (Keihin CAN)", CAN, 500000, "Keihin")
            AddCat("HONDA", "CR-V / HR-V (Keihin CAN)", CAN, 500000, "Keihin")
            AddCat("HONDA", "City/Jazz/Civic 2004-11 (K-Line)", KL, 10400, "Keihin KL")

            AddCat("NISSAN", "Navara 2.3/2.5 YS23/YD25 (CAN)", CAN, 500000, "Hitachi")
            AddCat("NISSAN", "Terra (CAN)", CAN, 500000, "Hitachi")
            AddCat("NISSAN", "Almera / Note (CAN)", CAN, 500000, "Hitachi")
            AddCat("NISSAN", "Sylphy / Teana (CAN)", CAN, 500000, "Hitachi")
            AddCat("NISSAN", "Tiida/March 2006-12 (K-Line)", KL, 10400, "Hitachi KL")

            AddCat("MITSUBISHI", "Triton 2.4 4N15 2015+ (Denso CAN)", CAN, 500000, "4N15")
            AddCat("MITSUBISHI", "Pajero Sport 2.4 (Denso CAN)", CAN, 500000, "4N15")
            AddCat("MITSUBISHI", "Triton 2.5 4D56 2005-14 (CAN)", CAN, 500000, "4D56")
            AddCat("MITSUBISHI", "Attrage / Mirage (CAN)", CAN, 500000, "petrol")

            AddCat("FORD", "Ranger 2.0 Bi-Turbo 2018+ (CAN)", CAN, 500000, "EcoBlue")
            AddCat("FORD", "Ranger 2.2/3.2 2012-18 (CAN)", CAN, 500000, "Duratorq")
            AddCat("FORD", "Everest (CAN)", CAN, 500000, "Duratorq")

            AddCat("MAZDA", "BT-50 2.2/3.0 (CAN)", CAN, 500000, "Denso")
            AddCat("MAZDA", "Mazda2 / Mazda3 SkyActiv (CAN)", CAN, 500000, "SkyActiv")

            AddCat("CHEVROLET", "Colorado 2.5/2.8 Duramax 2012+ (CAN)", CAN, 500000, "Delphi MT80")
            AddCat("CHEVROLET", "Trailblazer (CAN)", CAN, 500000, "Delphi MT80")
        End Sub

        Private Sub OnBrandChanged(s As Object, e As EventArgs)
            cboModel.Items.Clear()
            Dim br = CStr(cboBrand.SelectedItem)
            If br IsNot Nothing AndAlso catalog.ContainsKey(br) Then
                For Each m In catalog(br) : cboModel.Items.Add(m.Label) : Next
                If cboModel.Items.Count > 0 Then cboModel.SelectedIndex = 0
            End If
        End Sub

        Private Sub OnModelChanged(s As Object, e As EventArgs)
            Dim br = CStr(cboBrand.SelectedItem) : Dim idx = cboModel.SelectedIndex
            If br Is Nothing OrElse idx < 0 OrElse Not catalog.ContainsKey(br) OrElse idx >= catalog(br).Count Then Return
            curMod = catalog(br)(idx)
            Dim pn = If(curMod.Protocol = J2534Device.ISO15765, "CAN 500k", "K-Line 10400")
            If lblEcuType IsNot Nothing Then lblEcuType.Text = "ประเภท ECU: " & curMod.Label & "  [" & pn & " · " & curMod.Chip & "]"
            Log("เลือกโมดูล: " & curMod.Label & "  [" & pn & " · " & curMod.Chip & "]")
            If cboProf IsNot Nothing Then ReloadProfiles("")
        End Sub

        ' ----- interface / โวลต์ -----
        Private Sub OnRefresh(s As Object, e As EventArgs)
            ifaceList = J2534Device.ListInstalled()
            cboIface.Items.Clear()
            For Each kv In ifaceList : cboIface.Items.Add(kv.Key) : Next
            If cboIface.Items.Count > 0 Then cboIface.SelectedIndex = 0 : Log("พบ interface J2534 " & ifaceList.Count & " ตัว") Else Log("ไม่พบ interface J2534 (ติดตั้งไดรเวอร์ก่อน)")
        End Sub

        Private Sub OnUpdTick(s As Object, e As EventArgs)
            utmr.Stop()
            Updater.Check(Me, True)   ' ตรวจเงียบๆ ตอนเปิดโปรแกรม
        End Sub

        Private Sub OnCheckUpdate(s As Object, e As EventArgs)
            Log(vbCrLf & "[อัปเดต] กำลังตรวจเวอร์ชันล่าสุด...")
            Updater.Check(Me, False)
        End Sub

        Private Sub PaintProg(s As Object, e As PaintEventArgs)
            Dim g = e.Graphics : g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            Dim w = pbar.Width, h = pbar.Height
            Using b As New SolidBrush(Color.FromArgb(16, 24, 42)) : g.FillRectangle(b, 0, 0, w, h) : End Using
            Dim fw = CInt((w - 2) * progVal / 100.0)
            If fw > 0 Then
                Using b As New Drawing2D.LinearGradientBrush(New Rectangle(1, 1, Math.Max(1, fw), h - 2), Color.FromArgb(53, 208, 127), Color.FromArgb(24, 150, 90), 0.0F)
                    g.FillRectangle(b, 1, 1, fw, h - 2)
                End Using
            End If
            Using pen As New Pen(Color.FromArgb(48, 84, 148)) : g.DrawRectangle(pen, 0, 0, w - 1, h - 1) : End Using
            Using f As New Font(UiFont, 9.5F, FontStyle.Bold)
                TextRenderer.DrawText(g, progLabel & "   " & progVal & "%", f, pbar.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            End Using
        End Sub

        Private Sub SetProgress(label As String, pct As Integer)
            progLabel = label : progVal = Math.Max(0, Math.Min(100, pct))
            pbar.Invalidate() : pbar.Update()
        End Sub

        ' จำลองความคืบหน้า (ใช้แทนจนกว่าจะใส่โปรโตคอลอ่าน/เขียนจริง)
        Private Sub DemoProgress(label As String)
            For p = 0 To 100 Step 2
                SetProgress(label, p)
                System.Threading.Thread.Sleep(25)
            Next
        End Sub

        Private Sub RefreshStatus()
            lblStatus.Text = AppInfo.APP_NAME & "  V" & AppInfo.VERSION & "   ·   " & Config.GetVal("SHOP", AppInfo.SHOP)
            lblLic.Text = "License: " & Lic.LicenseExpiry()
        End Sub

        ' ----- เมนูตั้งค่า (ติดต่อร้าน / License) -----
        Private Sub OnSettings(s As Object, e As EventArgs)
            Dim choice As String = ""
            Dim f As New Form() : f.Text = "ตั้งค่า" : f.Size = New Size(300, 250)
            f.StartPosition = FormStartPosition.CenterParent : f.BackColor = Color.FromArgb(13, 22, 40)
            f.FormBorderStyle = FormBorderStyle.FixedDialog : f.MaximizeBox = False : f.MinimizeBox = False
            Try : f.Icon = LogoRes.AppIcon() : Catch : End Try
            Dim addB = Sub(cap As String, by As Integer, col As Color, id As String)
                           Dim b As New Button() : b.Text = cap : b.SetBounds(30, by, 230, 42)
                           b.FlatStyle = FlatStyle.Flat : b.FlatAppearance.BorderSize = 0 : b.BackColor = col : b.ForeColor = Color.White
                           b.Font = New Font("Segoe UI", 10, FontStyle.Bold)
                           AddHandler b.Click, Sub(se As Object, ev As EventArgs)
                                                   choice = id : f.Close()
                                               End Sub
                           f.Controls.Add(b)
                       End Sub
            addB("ติดต่อร้าน", 22, Color.FromArgb(30, 111, 224), "contact")
            addB("License", 74, Color.FromArgb(53, 160, 95), "license")
            addB("ปิด", 144, Color.FromArgb(44, 52, 72), "")
            f.ShowDialog()
            Select Case choice
                Case "contact" : OnContact(Nothing, EventArgs.Empty)
                Case "license"
                    Using lf As New LicenseForm() : lf.ShowDialog() : End Using
                    RefreshStatus()
            End Select
        End Sub

        Private Sub OnContact(s As Object, e As EventArgs)
            JfMsg.Show("ติดต่อ " & Config.GetVal("SHOP", AppInfo.SHOP) & vbCrLf & vbCrLf &
                "LINE: " & Config.GetVal("LINE", "Preawtuner") & vbCrLf &
                "โทร: " & Config.GetVal("PHONE", "0870656088") & vbCrLf & vbCrLf &
                "License: " & Lic.LicenseExpiry(), "ติดต่อร้าน", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Sub

        Private Sub OnVTick(s As Object, e As EventArgs)
            Dim conn = (dev IsNot Nothing AndAlso dev.IsConnected)
            If lblConn IsNot Nothing Then lblConn.Text = If(conn, "สถานะ: เชื่อมต่อแล้ว", "สถานะ: ยังไม่ได้เชื่อมต่อ") : lblConn.ForeColor = If(conn, Color.FromArgb(120, 230, 160), Color.FromArgb(150, 185, 220))
            If conn Then
                Dim v = dev.ReadVBatt()
                If v >= 0 Then lblV.Text = "โวลต์: " & v.ToString("0.0") & " V" Else lblV.Text = "โวลต์: --.- V"
            Else
                lblV.Text = "โวลต์: --.- V"
            End If
        End Sub

        Private Sub OnConnect(s As Object, e As EventArgs)
            If cboIface.SelectedIndex < 0 Then Log("เลือก interface ก่อน") : Return
            If curMod Is Nothing Then Log("เลือกโมดูลทางซ้ายก่อน") : Return
            Try
                dev.LoadDll(ifaceList(cboIface.SelectedIndex).Value)
                Dim proto = curMod.Protocol : Dim baud = curMod.Baud
                dev.TxId = &H7E0UI : dev.RxId = &H7E8UI : dev.Can29 = False
                If curProf IsNot Nothing Then
                    proto = If(curProf.IsCan, J2534Device.ISO15765, J2534Device.ISO14230)
                    baud = curProf.Baud
                    If curProf.IsCan Then dev.TxId = curProf.TxId : dev.RxId = curProf.RxId : dev.Can29 = curProf.Can29
                End If
                dev.OpenConnect(proto, baud)
                connProf = curProf
                Dim pn = If(proto = J2534Device.ISO15765, "CAN " & (baud \ 1000) & "k " & dev.TxId.ToString("X3") & "/" & dev.RxId.ToString("X3"), "K-Line " & baud)
                Log("เชื่อมต่อ " & ifaceList(cboIface.SelectedIndex).Key & " สำเร็จ — " & curMod.Label & " [" & pn & "]" & If(curProf IsNot Nothing, " · โปรไฟล์ " & curProf.Name, ""))
            Catch ex As Exception
                Log("เชื่อมต่อล้มเหลว: " & ex.Message)
            End Try
        End Sub

        Private Sub OnDisconnect(s As Object, e As EventArgs)
            Try : dev.CloseAll() : lblV.Text = "โวลต์: --.- V" : Log("ตัดการเชื่อมต่อแล้ว") : Catch ex As Exception : Log(ex.Message) : End Try
        End Sub

        Private Function ReadReplies(timeoutMs As Integer) As Boolean
            Dim any = False : Dim deadline = Environment.TickCount + timeoutMs
            While Environment.TickCount < deadline
                Dim b = dev.ReadResp(150)
                If b IsNot Nothing AndAlso b.Length > 0 Then
                    any = True
                    Dim sb As New StringBuilder("  RX: ")
                    For Each x In b : sb.Append(x.ToString("X2") & " ") : Next
                    Log(sb.ToString())
                End If
            End While
            Return any
        End Function

        Private Function IsCan() As Boolean
            Return curMod IsNot Nothing AndAlso curMod.Protocol = J2534Device.ISO15765
        End Function

        ' ----- ค่าสด / ประวัติ -----
        Private Sub OnLive(s As Object, e As EventArgs)
            If Not dev.IsConnected Then Log("ยังไม่ได้เชื่อมต่อ") : Return
            Using f As New LiveForm(dev) : f.ShowDialog() : End Using
        End Sub
        Private Sub OnHistory(s As Object, e As EventArgs)
            Using f As New LogForm() : f.ShowDialog() : End Using
        End Sub

        ' ----- ECU info -----
        ' ส่งคำขอ แล้วรอจน byte แรกของผลตรงกับ posByte (จัดการ 0x78 responsePending); คืน Nothing ถ้า negative/timeout
        Private Function Ask(req As Byte(), posByte As Byte, timeout As Integer) As Byte()
            dev.SendCmd(req)
            Dim deadline = Environment.TickCount + timeout
            While Environment.TickCount < deadline
                Dim b = dev.ReadResp(200)
                If b Is Nothing OrElse b.Length = 0 Then Continue While
                If b(0) = posByte Then Return b
                If b(0) = &H7F Then
                    If b.Length >= 3 AndAlso b(2) = &H78 Then deadline = Environment.TickCount + timeout : Continue While
                    Return Nothing
                End If
            End While
            Return Nothing
        End Function

        ' แปลง byte -> ข้อความอ่านได้ (เฉพาะตัวพิมพ์ได้)
        Private Function AsciiClean(b As Byte(), startIdx As Integer) As String
            If b Is Nothing OrElse startIdx >= b.Length Then Return ""
            Dim sb As New StringBuilder()
            For i = startIdx To b.Length - 1
                Dim c = b(i)
                If c >= 32 AndAlso c < 127 Then
                    sb.Append(Chr(c))
                ElseIf c <> 0 Then
                    sb.Append("."c)
                End If
            Next
            Return sb.ToString().Trim()
        End Function

        ' แปลง byte -> hex
        Private Function HexOf(b As Byte(), startIdx As Integer) As String
            If b Is Nothing OrElse startIdx >= b.Length Then Return ""
            Dim sb As New StringBuilder()
            For i = startIdx To b.Length - 1 : sb.Append(b(i).ToString("X2") & " ") : Next
            Return sb.ToString().Trim()
        End Function

        ' อ่าน 1 DID ผ่าน UDS 0x22 แล้ว log เป็นบรรทัดถ้ามีผล (best-effort — กล่องไหนไม่รองรับก็ข้าม)
        Private Sub TryDid(label As String, hi As Byte, lo As Byte, asText As Boolean)
            Dim r = Ask(New Byte() {&H22, hi, lo}, &H62, 1000)
            If r IsNot Nothing AndAlso r.Length > 3 Then
                Log("  " & label.PadRight(16) & ": " & If(asText, AsciiClean(r, 3), HexOf(r, 3)))
            End If
        End Sub

        Private Sub OnEcuInfo(s As Object, e As EventArgs)
            If Not dev.IsConnected Then Log("ยังไม่ได้เชื่อมต่อ") : Return
            Try
                Log(vbCrLf & "[ข้อมูล ECU] กำลังอ่าน...")
                If IsCan() Then
                    ' --- OBD mode 09 (ใช้ได้ทุกกล่อง OBD ไม่ต้องปลดล็อก) ---
                    Dim rv = Ask(New Byte() {&H9, &H2}, &H49, 1200)   ' VIN
                    If rv IsNot Nothing Then Log("  VIN             : " & AsciiClean(rv, 3)) Else Log("  VIN             : -")
                    Dim rc = Ask(New Byte() {&H9, &H4}, &H49, 1200)   ' Calibration ID
                    If rc IsNot Nothing Then Log("  Calibration ID  : " & AsciiClean(rc, 3))
                    Dim rn = Ask(New Byte() {&H9, &H6}, &H49, 1200)   ' CVN (checksum คาลิเบรชัน)
                    If rn IsNot Nothing Then Log("  CVN             : " & HexOf(rn, 3))
                    Dim re = Ask(New Byte() {&H9, &HA}, &H49, 1200)   ' ECU name
                    If re IsNot Nothing Then Log("  ECU name        : " & AsciiClean(re, 3))
                    ' --- UDS 0x22 DID มาตรฐาน (best-effort) ---
                    TryDid("VIN (F190)", &HF1, &H90, True)
                    TryDid("SW version", &HF1, &H95, True)
                    TryDid("HW number", &HF1, &H91, True)
                    TryDid("Spare part", &HF1, &H87, True)
                    TryDid("ECU serial", &HF1, &H8C, True)
                    TryDid("Supplier", &HF1, &H8A, True)
                Else
                    ' --- K-line KWP2000: ReadEcuId (0x1A) หลาย identifier ---
                    dev.SendCmd(New Byte() {&H10, &H81}) : ReadReplies(300)   ' StartComm
                    Dim ids = New Byte() {&H80, &H9B, &H91, &H92, &H94, &H97}
                    Dim gotAny = False
                    For Each idb In ids
                        Dim r = Ask(New Byte() {&H1A, idb}, &H5A, 900)
                        If r IsNot Nothing AndAlso r.Length > 2 Then
                            gotAny = True
                            Log("  ID " & idb.ToString("X2") & "          : " & AsciiClean(r, 2) & "   [" & HexOf(r, 2) & "]")
                        End If
                    Next
                    If Not gotAny Then Log("  ไม่มีการตอบกลับ (เช็คสาย/การ init ของรุ่นนี้)")
                End If
                Log("  -- อ่านข้อมูลเสร็จ --")
            Catch ex As Exception : Log("  ผิดพลาด: " & ex.Message)
            End Try
        End Sub

        ' ----- DTC -----
        Private Sub OnReadDtc(s As Object, e As EventArgs)
            If Not dev.IsConnected Then Log("ยังไม่ได้เชื่อมต่อ") : Return
            Try
                Log(vbCrLf & "[อ่าน DTC]")
                If IsCan() Then
                    dev.SendCmd(New Byte() {&H3})              ' OBD mode 03 = read DTC
                Else
                    dev.SendCmd(New Byte() {&H10, &H81}) : ReadReplies(300)
                    dev.SendCmd(New Byte() {&H18, &H0, &HFF, &H0})   ' KWP ReadDTCByStatus
                End If
                If Not ReadReplies(900) Then Log("ไม่มีการตอบกลับ (เช็คสาย/การ init ของรุ่นนี้)")
            Catch ex As Exception : Log("ผิดพลาด: " & ex.Message)
            End Try
        End Sub

        Private Sub OnClearDtc(s As Object, e As EventArgs)
            If Not dev.IsConnected Then Log("ยังไม่ได้เชื่อมต่อ") : Return
            Try
                Log(vbCrLf & "[ลบ DTC]")
                If IsCan() Then
                    dev.SendCmd(New Byte() {&H4})              ' OBD mode 04 = clear DTC
                Else
                    dev.SendCmd(New Byte() {&H14, &HFF, &H0})  ' KWP ClearDiag
                End If
                If ReadReplies(700) Then Log("ส่งคำสั่งลบแล้ว") Else Log("ไม่มีการตอบกลับ")
            Catch ex As Exception : Log("ผิดพลาด: " & ex.Message)
            End Try
        End Sub

        ' ===================== ดูด/อัด ตาม Flash Profile =====================
        Private Const UDS_BLK As Integer = 256         ' ขนาดบล็อก fallback ถ้ากล่องไม่บอก maxNumberOfBlockLength
        Private busy As Boolean = False

        ' แปลงค่าเป็น N ไบต์ big-endian (N = 1..4)
        Private Function AddrN(v As UInteger, nbytes As Integer) As Byte()
            If nbytes < 1 Then nbytes = 1
            If nbytes > 4 Then nbytes = 4
            Dim b(nbytes - 1) As Byte
            For i = 0 To nbytes - 1
                b(nbytes - 1 - i) = CByte((v >> (i * 8)) And &HFF)
            Next
            Return b
        End Function

        ' maxNumberOfBlockLength จากผล 74/75 (UDS: รวม SID+BSC) · KWP: ไบต์เดียวหลัง SID
        Private Function ParseMaxBlock(resp As Byte(), kwp As Boolean) As Integer
            If resp Is Nothing OrElse resp.Length < 2 Then Return 0
            If kwp Then Return resp(1)
            If resp.Length < 3 Then Return 0
            Dim nbytes = (resp(1) >> 4) And &HF
            If nbytes <= 0 OrElse resp.Length < 2 + nbytes Then Return 0
            Dim v As Long = 0
            For i = 0 To nbytes - 1 : v = (v << 8) Or resp(2 + i) : Next
            Return CInt(Math.Min(v, Integer.MaxValue))
        End Function

        ' ส่ง UDS/KWP แล้วรอผลบวก (จัดการ responsePending 0x78); คืน Nothing ถ้า negative/timeout
        Private lastNrc As Byte = 0
        Private Function Uds(req As Byte(), timeout As Integer) As Byte()
            lastNrc = 0
            dev.SendCmd(req)
            Dim deadline = Environment.TickCount + timeout
            While Environment.TickCount < deadline
                Dim b = dev.ReadResp(200)
                If b Is Nothing OrElse b.Length = 0 Then Continue While
                If b(0) = &H7F Then
                    If b.Length >= 3 AndAlso b(2) = &H78 Then
                        deadline = Environment.TickCount + timeout
                        Continue While
                    End If
                    If b.Length >= 3 Then lastNrc = b(2)
                    Return Nothing
                End If
                If b(0) = CByte((req(0) + &H40) And &HFF) Then Return b
            End While
            Return Nothing
        End Function
        Private Function NrcText() As String
            If lastNrc = 0 Then Return "ไม่มีการตอบ (timeout)"
            Select Case lastNrc
                Case &H11 : Return "NRC 11 ไม่รองรับคำสั่งนี้"
                Case &H12 : Return "NRC 12 ไม่รองรับ sub-function"
                Case &H13 : Return "NRC 13 ความยาว/รูปแบบผิด"
                Case &H22 : Return "NRC 22 เงื่อนไขไม่พร้อม"
                Case &H31 : Return "NRC 31 ค่าอยู่นอกช่วง (address/size?)"
                Case &H33 : Return "NRC 33 ยังไม่ได้ปลดล็อก (security)"
                Case &H35 : Return "NRC 35 key ผิด"
                Case &H36 : Return "NRC 36 ใส่ key ผิดเกินจำนวนครั้ง"
                Case &H37 : Return "NRC 37 ต้องรอก่อนขอ seed ใหม่"
                Case &H70 : Return "NRC 70 ไม่อนุญาตให้ upload/download"
                Case &H72 : Return "NRC 72 เขียน/ลบหน่วยความจำล้มเหลว"
                Case &H73 : Return "NRC 73 ลำดับบล็อกผิด"
                Case &H7E, &H7F : Return "NRC " & lastNrc.ToString("X2") & " ไม่รองรับใน session นี้"
                Case Else : Return "NRC " & lastNrc.ToString("X2")
            End Select
        End Function

        ' แปลงข้อความ hex + ตัวแทน {ALFID}{ADDR}{SIZE}{ADDR3}{SIZE3} เป็น bytes
        Private Function BuildRaw(tpl As String, p As FlashProfile, r As FlashRegion) As Byte()
            Dim na = p.Alfid And &HF : Dim ns = (p.Alfid >> 4) And &HF
            Dim t = tpl.ToUpper()
            Dim parts As New List(Of Byte)()
            Dim i = 0
            While i < t.Length
                If t(i) = "{"c Then
                    Dim j = t.IndexOf("}"c, i)
                    If j < 0 Then Throw New Exception("ตัวแทน {...} ไม่ปิด")
                    Dim tok = t.Substring(i + 1, j - i - 1)
                    Select Case tok
                        Case "ALFID" : parts.Add(p.Alfid)
                        Case "ADDR" : parts.AddRange(AddrN(r.Addr, na))
                        Case "SIZE" : parts.AddRange(AddrN(r.Size, ns))
                        Case "ADDR3" : parts.AddRange(AddrN(r.Addr, 3))
                        Case "SIZE3" : parts.AddRange(AddrN(r.Size, 3))
                        Case "ADDR4" : parts.AddRange(AddrN(r.Addr, 4))
                        Case "SIZE4" : parts.AddRange(AddrN(r.Size, 4))
                        Case Else : Throw New Exception("ไม่รู้จักตัวแทน {" & tok & "}")
                    End Select
                    i = j + 1
                ElseIf Uri.IsHexDigit(t(i)) Then
                    If i + 1 >= t.Length OrElse Not Uri.IsHexDigit(t(i + 1)) Then Throw New Exception("hex ต้องเป็นคู่ เช่น 31 01")
                    parts.Add(Convert.ToByte(t.Substring(i, 2), 16))
                    i += 2
                Else
                    i += 1
                End If
            End While
            If parts.Count = 0 Then Throw New Exception("คำสั่งดิบว่าง")
            Return parts.ToArray()
        End Function

        ' RoutineControl (UDS 31 01 rid [params]) แล้ว poll ผล (31 03 rid)
        Private Function RunRoutine(rid As Integer, prm As Byte(), label As String) As Boolean
            If rid = 0 Then Return True
            Dim hi = CByte((rid >> 8) And &HFF) : Dim lo = CByte(rid And &HFF)
            Dim req As New List(Of Byte)() From {&H31, &H1, hi, lo}
            If prm IsNot Nothing Then req.AddRange(prm)
            Log("  routine " & label & " (31 01 " & hi.ToString("X2") & lo.ToString("X2") & ")")
            Dim r = Uds(req.ToArray(), 30000)
            If r Is Nothing Then Log("    " & label & " ไม่ผ่าน: " & NrcText()) : Return False
            Dim deadline = Environment.TickCount + 60000
            While Environment.TickCount < deadline
                Dim rp = Uds(New Byte() {&H31, &H3, hi, lo}, 3000)
                If rp Is Nothing Then Return True
                If rp.Length < 5 OrElse rp(4) = 0 Then Return True
                Application.DoEvents()
                System.Threading.Thread.Sleep(200)
            End While
            Return True
        End Function

        Private Function RunRaw(tpl As String, p As FlashProfile, r As FlashRegion, label As String) As Boolean
            Dim req = BuildRaw(tpl, p, r)
            Log("  " & label & " (" & BitConverter.ToString(req).Replace("-", " ") & ")")
            Dim resp = Uds(req, 30000)
            If resp Is Nothing Then Log("    " & label & " ไม่ผ่าน: " & NrcText()) : Return False
            Return True
        End Function

        Private Function SecurityAccess(p As FlashProfile) As Boolean
            If p.SecLevel = 0 Then Return True
            Dim lvl = p.SecLevel
            Log("  ขอ seed (27 " & lvl.ToString("X2") & ")")
            Dim r = Uds(New Byte() {&H27, lvl}, 3000)
            If r Is Nothing OrElse r.Length < 2 Then Log("  ขอ seed ไม่ผ่าน: " & NrcText()) : Return False
            Dim seed(r.Length - 3) As Byte
            If seed.Length > 0 Then Array.Copy(r, 2, seed, 0, seed.Length)
            Dim allZero = True
            For Each x In seed
                If x <> 0 Then allZero = False
            Next
            If allZero Then Log("  seed = 0 (กล่องปลดล็อกอยู่แล้ว)") : Return True
            If p.SeedKeyDll = "" Then
                Log("  กล่องล็อกอยู่ แต่โปรไฟล์ไม่มี Seed/Key DLL — หยุด (ไม่ส่ง key เดา กันกล่องล็อกถาวร)")
                Return False
            End If
            Dim err As String = ""
            Dim key = SeedKey.Compute(p.SeedKeyPath(), p.SeedKeyConv, seed, lvl, p.SeedKeyOpt, err)
            If key Is Nothing Then Log("  Seed/Key DLL: " & err) : Return False
            Dim sk As New List(Of Byte)() From {&H27, CByte((lvl + 1) And &HFF)}
            sk.AddRange(key)
            Log("  ส่ง key (27 " & CByte((lvl + 1) And &HFF).ToString("X2") & ")")
            Dim r2 = Uds(sk.ToArray(), 3000)
            If r2 Is Nothing Then Log("  key ไม่ผ่าน: " & NrcText()) : Return False
            Log("  ปลดล็อกสำเร็จ")
            Return True
        End Function

        Private Function EnterSession(sess As Byte, label As String) As Boolean
            If sess = 0 Then Return True
            If Uds(New Byte() {&H10, sess}, 3000) Is Nothing Then Log("  เข้า " & label & " session (10 " & sess.ToString("X2") & ") ไม่ได้: " & NrcText()) : Return False
            Return True
        End Function

        ' อ่าน 1 region -> bytes (Nothing ถ้าล้มเหลว)
        Private Function ReadRegion(p As FlashProfile, rg As FlashRegion, doneBefore As Long, total As Long, label As String) As Byte()
            Dim na = p.Alfid And &HF : Dim ns = (p.Alfid >> 4) And &HF
            Dim out As New List(Of Byte)(CInt(rg.Size))
            If p.ReadMethod = "23" Then
                While out.Count < rg.Size
                    Dim n = CUInt(Math.Min(p.ReadBlock, CLng(rg.Size) - out.Count))
                    Dim a = rg.Addr + CUInt(out.Count)
                    Dim req As New List(Of Byte)() From {&H23}
                    If p.IsKwp Then
                        req.AddRange(AddrN(a, 3)) : req.Add(CByte(Math.Min(n, 255UI)))
                    Else
                        req.Add(p.Alfid) : req.AddRange(AddrN(a, na)) : req.AddRange(AddrN(n, ns))
                    End If
                    Dim r = Uds(req.ToArray(), 3000)
                    If r Is Nothing OrElse r.Length < 2 Then Log("  อ่านหยุดที่ 0x" & a.ToString("X") & ": " & NrcText()) : Return Nothing
                    For i = 1 To r.Length - 1
                        If out.Count < rg.Size Then out.Add(r(i))
                    Next
                    SetProgress(label, CInt((doneBefore + out.Count) * 100L \ Math.Max(1L, total)))
                    Application.DoEvents()
                End While
            Else
                Dim req As New List(Of Byte)() From {&H35}
                If p.IsKwp Then
                    req.AddRange(AddrN(rg.Addr, 3)) : req.Add(p.Dfi) : req.AddRange(AddrN(rg.Size, 3))
                Else
                    req.Add(p.Dfi) : req.Add(p.Alfid) : req.AddRange(AddrN(rg.Addr, na)) : req.AddRange(AddrN(rg.Size, ns))
                End If
                Dim ru = Uds(req.ToArray(), 5000)
                If ru Is Nothing Then Log("  RequestUpload (35) ไม่ผ่าน: " & NrcText()) : Return Nothing
                Dim bsc As Byte = 1
                While out.Count < rg.Size
                    Dim r = Uds(New Byte() {&H36, bsc}, 5000)
                    If r Is Nothing OrElse r.Length < 2 Then Log("  TransferData หยุดที่ " & out.Count & " bytes: " & NrcText()) : Return Nothing
                    Dim start = If(p.IsKwp, 1, 2)
                    For i = start To r.Length - 1
                        If out.Count < rg.Size Then out.Add(r(i))
                    Next
                    bsc = CByte((CInt(bsc) + 1) And &HFF)
                    SetProgress(label, CInt((doneBefore + out.Count) * 100L \ Math.Max(1L, total)))
                    Application.DoEvents()
                End While
                Uds(New Byte() {&H37}, 3000)
            End If
            Return out.ToArray()
        End Function

        ' อ่านทุก region เป็นภาพไฟล์เดียว (ช่องว่างเติม FF)
        Private Function ReadImage(p As FlashProfile, label As String) As Byte()
            Dim img(CInt(p.ImageSize) - 1) As Byte
            For i = 0 To img.Length - 1 : img(i) = &HFF : Next
            Dim total As Long = 0
            For Each rg In p.Regions : total += rg.Size : Next
            Dim done As Long = 0
            For Each rg In p.Regions
                Log("  region 0x" & rg.Addr.ToString("X") & " ขนาด 0x" & rg.Size.ToString("X") & " -> ตำแหน่งไฟล์ 0x" & rg.FileOff.ToString("X"))
                Dim d = ReadRegion(p, rg, done, total, label)
                If d Is Nothing Then Return Nothing
                Array.Copy(d, 0, img, CInt(rg.FileOff), d.Length)
                done += rg.Size
            Next
            Return img
        End Function

        ' Software Number ในกล่อง (UDS 22 DID) — "" ถ้าอ่านไม่ได้
        Private Function ReadSwNumber(p As FlashProfile) As String
            If p.IsKwp OrElse p.SwDid = 0 Then Return ""
            Dim r = Uds(New Byte() {&H22, CByte((p.SwDid >> 8) And &HFF), CByte(p.SwDid And &HFF)}, 1500)
            If r Is Nothing OrElse r.Length <= 3 Then Return ""
            Dim sb As New StringBuilder()
            For i = 3 To r.Length - 1
                If r(i) >= 32 AndAlso r(i) < 127 Then sb.Append(ChrW(r(i)))
            Next
            Return sb.ToString().Trim()
        End Function

        Private Shared Function ContainsAscii(data As Byte(), s As String) As Boolean
            If s Is Nothing OrElse s.Length < 4 Then Return False
            Dim pat = Encoding.ASCII.GetBytes(s)
            For i = 0 To data.Length - pat.Length
                Dim ok = True
                For j = 0 To pat.Length - 1
                    If data(i + j) <> pat(j) Then ok = False : Exit For
                Next
                If ok Then Return True
            Next
            Return False
        End Function

        ' ถ้ายังไม่เปิดใช้งาน License -> เตือนและเปิดหน้า License (คืน False ให้หยุด)
        Private Function RequireLicense() As Boolean
            If Lic.IsLicensed() Then Return True
            If JfMsg.Show("โหมดทดลอง — ดูด/อัดไฟล์ถูกล็อก" & vbCrLf & "เปิดใช้งาน License ตอนนี้หรือไม่? (ตั้งค่า → License)", "License", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes Then
                Using lf As New LicenseForm() : lf.ShowDialog() : End Using
                RefreshStatus()
            End If
            Return Lic.IsLicensed()
        End Function

        ' ต้องเลือกโปรไฟล์ที่พร้อม ก่อนดูด/อัด
        Private Function ProfileReady(forWrite As Boolean) As Boolean
            If curProf Is Nothing Then
                Log("ยังไม่มีโปรไฟล์แฟลชของรุ่นนี้ — กด 'แก้ไข' ข้างช่องโปรไฟล์เพื่อสร้าง (ใส่ค่าจากข้อมูลจริงของกล่อง)")
                Return False
            End If
            Dim er As New List(Of String)() : Dim wr As New List(Of String)()
            curProf.Check(forWrite, er, wr)
            If er.Count > 0 Then
                Log("โปรไฟล์ '" & curProf.Name & "' ยังใช้ไม่ได้:")
                For Each x In er : Log("  • " & x) : Next
                Return False
            End If
            For Each x In wr : Log("  เตือน: " & x) : Next
            Return True
        End Function

        Private Function ConnectedForProfile() As Boolean
            If Not dev.IsConnected Then Log("ยังไม่ได้เชื่อมต่อ") : Return False
            If connProf IsNot curProf Then Log("เปลี่ยนโปรไฟล์หลังเชื่อมต่อ — กดตัดการเชื่อมต่อแล้วเชื่อมต่อใหม่ก่อน") : Return False
            Return True
        End Function

        Private Sub OnReadFlash(s As Object, e As EventArgs)
            If busy Then Return
            If Not RequireLicense() Then Return
            If Not ProfileReady(False) OrElse Not ConnectedForProfile() Then Return
            Dim p = curProf
            busy = True
            Try
                Log(vbCrLf & "[ดูดไฟล์] โปรไฟล์ " & p.Name & " · " & p.Dialect & " · " & p.Regions.Count & " region · " & p.ImageSize.ToString("N0") & " bytes")
                If Not EnterSession(p.ReadSession, "read") Then Return
                If p.ReadNeedsSec AndAlso Not SecurityAccess(p) Then Return
                Dim sw = ReadSwNumber(p)
                If sw <> "" Then Log("  Software Number: " & sw)
                Dim img = ReadImage(p, "กำลังดูดไฟล์")
                If img Is Nothing Then Log("  ดูดไฟล์ไม่สำเร็จ") : Return
                SetProgress("ดูดไฟล์เสร็จ", 100)
                Log("  ดูดครบ " & img.Length.ToString("N0") & " bytes · CRC32 " & BinTools.Crc32(img).ToString("X8"))
                Dim d As New SaveFileDialog() : d.Filter = "ECU bin (*.bin)|*.bin"
                d.FileName = FlashProfiles.SafeFileName(p.Name & If(sw <> "", "_" & sw, "") & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")) & ".bin"
                If d.ShowDialog() = DialogResult.OK Then
                    File.WriteAllBytes(d.FileName, img)
                    fileBuf = img : fileName = d.FileName
                    Log("  บันทึก -> " & d.FileName)
                    Hist.Add("ดูดไฟล์ [" & p.Name & "] " & img.Length & " bytes -> " & d.FileName)
                End If
            Catch ex As Exception
                Log("  ผิดพลาด: " & ex.Message)
            Finally
                busy = False
                SetProgress("พร้อม", 0)
            End Try
        End Sub

        Private Sub OnWriteFlash(s As Object, e As EventArgs)
            If busy Then Return
            If Not RequireLicense() Then Return
            If Not ProfileReady(True) OrElse Not ConnectedForProfile() Then Return
            Dim p = curProf
            Dim od As New OpenFileDialog() : od.Filter = "ECU bin (*.bin;*.ori)|*.bin;*.ori|ทุกไฟล์|*.*"
            If od.ShowDialog() <> DialogResult.OK Then Return
            Dim data = File.ReadAllBytes(od.FileName)

            ' ---- ตรวจก่อนอัด ----
            Log(vbCrLf & "[ตรวจก่อนอัด] " & Path.GetFileName(od.FileName))
            Dim need = If(p.FileSize > 0, p.FileSize, p.ImageSize)
            If data.Length <> need Then
                Log("  ✗ ขนาดไฟล์ " & data.Length.ToString("N0") & " bytes ไม่ตรงกับโปรไฟล์ (" & need.ToString("N0") & " bytes) — หยุด")
                JfMsg.Show("ขนาดไฟล์ไม่ตรงกับโปรไฟล์ของรุ่นนี้" & vbCrLf & "ไฟล์: " & data.Length.ToString("N0") & " bytes · ต้องเป็น: " & need.ToString("N0") & " bytes" & vbCrLf & "อาจเป็นไฟล์ผิดรุ่น — ไม่อัด", "ไฟล์ไม่ตรง", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End If
            Log("  ✓ ขนาดไฟล์ตรง")
            If data.Length < p.ImageSize Then Log("  ✗ ไฟล์สั้นกว่า region ในโปรไฟล์ — หยุด") : Return
            Dim v = dev.ReadVBatt()
            If v < 0 Then
                If JfMsg.Show("อ่านโวลต์จากสายไม่ได้" & vbCrLf & "ต่อชาร์จแบต/ตรวจโวลต์ด้วยมิเตอร์ให้ได้ ≥ " & p.MinVolt.ToString("0.0") & " V ก่อน — ทำต่อหรือไม่?", "โวลต์", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then Return
                Log("  ! อ่านโวลต์ไม่ได้ (ผู้ใช้ยืนยันเอง)")
            ElseIf v < p.MinVolt Then
                Log("  ✗ โวลต์ " & v.ToString("0.0") & " V ต่ำกว่า " & p.MinVolt.ToString("0.0") & " V — หยุด (ต่อเครื่องชาร์จก่อน)")
                JfMsg.Show("โวลต์แบต " & v.ToString("0.0") & " V ต่ำเกินไป (ต้อง ≥ " & p.MinVolt.ToString("0.0") & " V)" & vbCrLf & "ต่อเครื่องชาร์จ/แหล่งจ่ายไฟก่อนอัด", "โวลต์ต่ำ", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            Else
                Log("  ✓ โวลต์ " & v.ToString("0.0") & " V")
            End If
            Dim swEcu = ""
            Try
                If EnterSession(p.ReadSession, "read") Then swEcu = ReadSwNumber(p)
            Catch
            End Try
            Dim swNote = ""
            If swEcu = "" Then
                swNote = "อ่าน Software Number จากกล่องไม่ได้"
                Log("  ! " & swNote)
            ElseIf ContainsAscii(data, swEcu) Then
                Log("  ✓ Software Number ตรง: " & swEcu)
            Else
                swNote = "Software Number กล่อง (" & swEcu & ") ไม่พบในไฟล์ — อาจเป็นไฟล์ของ SW อื่น"
                Log("  ! " & swNote)
            End If
            Dim msg = "อัดไฟล์ลงกล่องจริง" & vbCrLf & vbCrLf &
                      "โปรไฟล์: " & p.Name & vbCrLf &
                      "ไฟล์: " & Path.GetFileName(od.FileName) & " (" & data.Length.ToString("N0") & " bytes)" & vbCrLf &
                      "Region: " & p.Regions.Count & If(p.VerifyAfterWrite, " · อ่านกลับเทียบหลังอัด", "") & vbCrLf
            If swNote <> "" Then msg &= vbCrLf & "⚠️ " & swNote & vbCrLf
            msg &= vbCrLf & "ระหว่างอัด ห้ามดับสวิตช์/ถอดสาย · ยืนยันหรือไม่?"
            If JfMsg.Show(msg, "ยืนยันอัดไฟล์", MessageBoxButtons.YesNo, If(swNote <> "", MessageBoxIcon.Warning, MessageBoxIcon.Question)) <> DialogResult.Yes Then Log("  ยกเลิก") : Return
            Dim lockIt = False
            If p.LockRoutine <> 0 Then
                lockIt = (JfMsg.Show("ล็อคการอ่าน ECU หลังอัดเสร็จหรือไม่?" & vbCrLf & "(กันคนอื่นดูดไฟล์จูนออกไป)", "ล็อคการอ่าน", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes)
            End If

            busy = True
            Dim started = False : Dim finished = False
            Try
                Log(vbCrLf & "[อัดไฟล์] " & p.Name)
                If p.PreProg AndAlso Not p.IsKwp Then
                    Uds(New Byte() {&H10, &H3}, 2000)
                    Uds(New Byte() {&H85, &H2}, 1500)
                    Uds(New Byte() {&H28, &H3, &H1}, 1500)
                End If
                If Not EnterSession(p.ProgSession, "programming") Then Return
                If Not SecurityAccess(p) Then Log("  ปลดล็อกไม่ผ่าน — หยุดก่อนแตะหน่วยความจำ (กล่องยังปลอดภัย)") : Return
                Dim na = p.Alfid And &HF : Dim ns = (p.Alfid >> 4) And &HF
                Dim total As Long = 0
                For Each rg In p.Regions : total += rg.Size : Next
                Dim done As Long = 0
                For Each rg In p.Regions
                    Log("  region 0x" & rg.Addr.ToString("X") & " ขนาด 0x" & rg.Size.ToString("X"))
                    ' erase
                    SetProgress("กำลังลบหน่วยความจำ", CInt(done * 100L \ total))
                    started = True
                    Dim eraseOk = True
                    If p.EraseRaw <> "" Then
                        eraseOk = RunRaw(p.EraseRaw, p, rg, "erase")
                    ElseIf p.EraseRoutine <> 0 Then
                        Dim prm As Byte() = Nothing
                        If p.EraseWithRange Then
                            Dim l As New List(Of Byte)() From {p.Alfid}
                            l.AddRange(AddrN(rg.Addr, na)) : l.AddRange(AddrN(rg.Size, ns))
                            prm = l.ToArray()
                        End If
                        eraseOk = RunRoutine(p.EraseRoutine, prm, "erase")
                    End If
                    If Not eraseOk Then Throw New Exception("ลบหน่วยความจำไม่ผ่าน")
                    ' download
                    Dim req As New List(Of Byte)() From {&H34}
                    If p.IsKwp Then
                        req.AddRange(AddrN(rg.Addr, 3)) : req.Add(p.Dfi) : req.AddRange(AddrN(rg.Size, 3))
                    Else
                        req.Add(p.Dfi) : req.Add(p.Alfid) : req.AddRange(AddrN(rg.Addr, na)) : req.AddRange(AddrN(rg.Size, ns))
                    End If
                    Dim rd = Uds(req.ToArray(), 5000)
                    If rd Is Nothing Then Throw New Exception("RequestDownload (34) ไม่ผ่าน: " & NrcText())
                    Dim maxBlk = ParseMaxBlock(rd, p.IsKwp)
                    Dim chunk = If(p.IsKwp, If(maxBlk > 1, maxBlk - 1, UDS_BLK), If(maxBlk > 2, maxBlk - 2, UDS_BLK))
                    chunk = Math.Min(chunk, 4000)
                    Log("    บล็อกละ " & chunk & " bytes")
                    Dim bsc As Byte = 1 : Dim off = 0
                    While off < rg.Size
                        Dim n = CInt(Math.Min(CLng(chunk), CLng(rg.Size) - off))
                        Dim m As New List(Of Byte)(n + 2)
                        m.Add(&H36)
                        If Not p.IsKwp Then m.Add(bsc)
                        For i = 0 To n - 1 : m.Add(data(CInt(rg.FileOff) + off + i)) : Next
                        Dim r = Uds(m.ToArray(), 8000)
                        If r Is Nothing Then Throw New Exception("TransferData หยุดที่ 0x" & (rg.Addr + CUInt(off)).ToString("X") & ": " & NrcText())
                        off += n : bsc = CByte((CInt(bsc) + 1) And &HFF)
                        SetProgress("กำลังอัดไฟล์", CInt((done + off) * 100L \ total))
                        Application.DoEvents()
                    End While
                    If Uds(New Byte() {&H37}, 5000) Is Nothing Then Throw New Exception("RequestTransferExit (37) ไม่ผ่าน: " & NrcText())
                    done += rg.Size
                Next
                ' check
                SetProgress("กำลังตรวจสอบ", 100)
                If p.CheckRaw <> "" Then
                    If Not RunRaw(p.CheckRaw, p, p.Regions(0), "check") Then Throw New Exception("ตรวจหลังเขียน (check) ไม่ผ่าน")
                ElseIf p.CheckRoutine <> 0 Then
                    If Not RunRoutine(p.CheckRoutine, Nothing, "check") Then Throw New Exception("ตรวจหลังเขียน (check) ไม่ผ่าน")
                End If
                If lockIt Then RunRoutine(p.LockRoutine, Nothing, "lock-read")
                finished = True
                If p.ResetAfter Then Uds(New Byte() {&H11, &H1}, 3000)
                If p.PreProg AndAlso Not p.IsKwp Then
                    Uds(New Byte() {&H28, &H0, &H1}, 1500)
                    Uds(New Byte() {&H85, &H1}, 1500)
                End If
                Log("  อัดครบ " & done.ToString("N0") & " bytes")
                Hist.Add("อัดไฟล์ [" & p.Name & "] " & done & " bytes <- " & od.FileName)

                ' ---- อ่านกลับเทียบ ----
                If p.VerifyAfterWrite Then
                    Log("[ตรวจซ้ำ] อ่านกลับมาเทียบ...")
                    Dim t0 = Environment.TickCount
                    While Environment.TickCount - t0 < 3000 : Application.DoEvents() : System.Threading.Thread.Sleep(100) : End While
                    Dim back As Byte() = Nothing
                    If EnterSession(p.ReadSession, "read") AndAlso (Not p.ReadNeedsSec OrElse SecurityAccess(p)) Then back = ReadImage(p, "กำลังตรวจซ้ำ")
                    If back Is Nothing Then
                        Log("  ! อ่านกลับไม่ได้ — ตรวจซ้ำไม่ได้ (การอัดจบแล้ว ลองดูดไฟล์เทียบเองอีกครั้ง)")
                    Else
                        Dim bad = 0 : Dim firstBad As Long = -1
                        For Each rg In p.Regions
                            For i = 0 To CInt(rg.Size) - 1
                                If back(CInt(rg.FileOff) + i) <> data(CInt(rg.FileOff) + i) Then
                                    bad += 1
                                    If firstBad < 0 Then firstBad = rg.Addr + i
                                End If
                            Next
                        Next
                        If bad = 0 Then
                            Log("  ✓ ตรงทุกไบต์")
                        Else
                            Log("  ✗ ไม่ตรง " & bad.ToString("N0") & " bytes (แรกสุด 0x" & firstBad.ToString("X") & ")")
                            JfMsg.Show("อ่านกลับแล้วข้อมูลไม่ตรงกับไฟล์ " & bad.ToString("N0") & " bytes" & vbCrLf & "ห้ามดับสวิตช์ — อัดซ้ำอีกครั้งทันที", "ตรวจซ้ำไม่ผ่าน", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        End If
                    End If
                End If
                SetProgress("อัดไฟล์เสร็จ", 100)
            Catch ex As Exception
                Log("  ✗ ผิดพลาด: " & ex.Message)
                If started AndAlso Not finished Then
                    Log("  !!! อัดค้างกลางทาง — ห้ามดับสวิตช์/ถอดสาย · กดอัดไฟล์ซ้ำทันที")
                    JfMsg.Show("อัดไฟล์ไม่จบ: " & ex.Message & vbCrLf & vbCrLf & "ห้ามดับสวิตช์หรือถอดสาย" & vbCrLf & "ตรวจไฟ/สาย แล้วกด 'อัดไฟล์' ซ้ำทันที", "อัดค้าง", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Finally
                busy = False
                SetProgress("พร้อม", 0)
            End Try
        End Sub

        ' ----- โปรไฟล์: เลือก / แก้ไข -----
        Private Sub ReloadProfiles(selectName As String)
            profList = FlashProfiles.LoadAll()
            cboProf.Items.Clear()
            cboProf.Items.Add("(ไม่มีโปรไฟล์)")
            For Each p In profList : cboProf.Items.Add(p.Name) : Next
            Dim idx = 0
            If selectName <> "" Then
                For i = 0 To profList.Count - 1
                    If String.Equals(profList(i).Name, selectName, StringComparison.OrdinalIgnoreCase) Then idx = i + 1 : Exit For
                Next
            ElseIf curMod IsNot Nothing Then
                For i = 0 To profList.Count - 1
                    If profList(i).MatchesModel(curMod.Label) Then idx = i + 1 : Exit For
                Next
            End If
            cboProf.SelectedIndex = idx
        End Sub

        Private Sub OnProfChanged(s As Object, e As EventArgs)
            Dim i = cboProf.SelectedIndex
            curProf = If(i >= 1 AndAlso i <= profList.Count, profList(i - 1), Nothing)
            If curProf Is Nothing Then
                lblProfState.Text = "ยังไม่มีโปรไฟล์ — ดูด/อัดไม่ได้" : lblProfState.ForeColor = Color.FromArgb(230, 170, 70)
                Return
            End If
            Dim er As New List(Of String)() : Dim wr As New List(Of String)()
            curProf.Check(True, er, wr)
            If er.Count = 0 Then
                lblProfState.Text = "✓ พร้อม · " & curProf.Regions.Count & " region · " & curProf.ImageSize.ToString("N0") & " B"
                lblProfState.ForeColor = Color.FromArgb(120, 230, 160)
            Else
                lblProfState.Text = "✗ ยังไม่พร้อม (" & er.Count & " ข้อ) — กดแก้ไข"
                lblProfState.ForeColor = Color.FromArgb(255, 150, 120)
            End If
        End Sub

        Private Sub OnEditProfile(s As Object, e As EventArgs)
            Dim pth As String
            Dim text As String
            If curProf IsNot Nothing Then
                pth = curProf.FilePath
                text = File.ReadAllText(pth, Encoding.UTF8)
            Else
                Dim model = If(curMod IsNot Nothing, curMod.Label, "รุ่นใหม่")
                Dim brand = If(cboBrand.SelectedItem IsNot Nothing, CStr(cboBrand.SelectedItem), "")
                Dim nm = (brand & " " & model).Trim()
                pth = IO.Path.Combine(FlashProfiles.UserDir(), FlashProfiles.SafeFileName(nm) & ".jfp")
                If File.Exists(pth) Then
                    text = File.ReadAllText(pth, Encoding.UTF8)
                Else
                    text = FlashProfiles.Template(nm, model, curMod Is Nothing OrElse curMod.Protocol = J2534Device.ISO15765)
                End If
            End If
            Using f As New ProfileEditForm(pth, text)
                f.ShowDialog()
                If f.Saved Then
                    Dim p = FlashProfile.Load(pth)
                    ReloadProfiles(p.Name)
                    Log("บันทึกโปรไฟล์: " & p.Name)
                End If
            End Using
        End Sub

        ' ----- ไฟล์ -----
        Private Sub OnOpenFile(s As Object, e As EventArgs)
            Dim d As New OpenFileDialog() : d.Filter = "ECU bin (*.bin;*.ori;*.*)|*.bin;*.ori;*.*"
            If d.ShowDialog() <> DialogResult.OK Then Return
            fileName = d.FileName : fileBuf = File.ReadAllBytes(fileName)
            Log(vbCrLf & "เปิดไฟล์: " & Path.GetFileName(fileName) & " (" & fileBuf.Length.ToString("N0") & " bytes)")
        End Sub
        Private Sub OnSaveFile(s As Object, e As EventArgs)
            If fileBuf Is Nothing Then Log("ยังไม่ได้เปิดไฟล์") : Return
            Dim d As New SaveFileDialog() : d.Filter = "ECU bin (*.bin)|*.bin" : d.FileName = "out.bin"
            If d.ShowDialog() <> DialogResult.OK Then Return
            File.WriteAllBytes(d.FileName, fileBuf) : Log("บันทึก: " & d.FileName)
        End Sub
        Private Sub OnFileInfo(s As Object, e As EventArgs)
            If fileBuf Is Nothing Then Log("ยังไม่ได้เปิดไฟล์") : Return
            Log(vbCrLf & "===== ข้อมูลไฟล์ =====")
            Log("ขนาด : " & fileBuf.Length.ToString("N0") & " bytes")
            Log("CRC32: " & BinTools.Crc32(fileBuf).ToString("X8") & "   Sum16: " & BinTools.Sum16(fileBuf).ToString("X4"))
            Log("MD5  : " & BinTools.Md5Hex(fileBuf))
            Dim ids = BinTools.ExtractIds(fileBuf)
            Log("รหัสที่พบ (" & ids.Count & "):")
            Dim n = 0
            For Each line In ids : Log("  " & line) : n += 1 : If n >= 30 Then Exit For
            Next
        End Sub
        Private Sub OnFixChecksum(s As Object, e As EventArgs)
            If fileBuf Is Nothing Then Log("ยังไม่ได้เปิดไฟล์") : Return
            Log(vbCrLf & "[Checksum] Sum16 ปัจจุบัน = " & BinTools.Sum16(fileBuf).ToString("X4"))
            Log("สูตร checksum ต่างตามรุ่นกล่อง บอกตำแหน่ง + ช่วงคำนวณ ผมใส่สูตรให้ตรงรุ่น")
        End Sub

        ' ===================== Entry point (อยู่ใน MainForm) =====================
        <STAThread()>
        Public Shared Sub Main()
            Try
                Application.EnableVisualStyles()
                Using sp As New SplashForm() : sp.ShowDialog() : End Using
                ' ไม่ล็อกการเปิดโปรแกรม: เข้าได้ในโหมดทดลอง (ดูด/อัดถูกล็อกจนกว่าจะเปิด License ที่ ตั้งค่า -> License)
                Application.Run(New MainForm())
            Catch ex As Exception
                JfMsg.Show(ex.ToString(), "Jet Flash — Error")
            End Try
        End Sub
    End Class

End Namespace
