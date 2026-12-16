Option Explicit On
Option Strict Off
Option Infer On

Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Text
Imports System.Windows.Forms
Imports System.Security.Cryptography

' ============================================================
'  Jet Flash — License Maker  (เครื่องมือร้าน: ออกคีย์ให้ลูกค้า)
'  *** เก็บไว้ในเครื่องร้านเท่านั้น ห้ามส่งให้ลูกค้า/ห้ามอัปขึ้นเว็บ ***
'  (ไฟล์นี้มี private key สำหรับเซ็นคีย์)
' ============================================================
Namespace JetFlashLM

    ' คีย์คู่ ECDSA P-256 ของ Jet Flash (public ฝังในแอป Jet Flash, private อยู่ที่นี่)
    Module LicKeys
        Public Const PubX As String = "0KF7bRMBwEpP+Z7CzORa1aLoMaZq0sO/AtdSkGgj6uU="
        Public Const PubY As String = "WvEXqUxoT6TOpJ5KA4FQbHhaEzgGu+mUu19NciEMjAA="
        Public Const PrivD As String = "0KF7bRMBwEpP+Z7CzORa1aLoMaZq0sO/AtdSkGgj6uU="

        Private Function B64Url(b() As Byte) As String
            Return Convert.ToBase64String(b).Replace("+", "-").Replace("/", "_").TrimEnd("="c)
        End Function

        ' ทำความสะอาดรหัสเครื่อง -> ตัวพิมพ์ใหญ่ เฉพาะ 0-9 A-F (ตรงกับฝั่ง Jet Flash)
        Public Function CleanMid(s As String) As String
            Dim sb As New StringBuilder()
            For Each c In s.ToUpper()
                If (c >= "0"c AndAlso c <= "9"c) OrElse (c >= "A"c AndAlso c <= "F"c) Then sb.Append(c)
            Next
            Return sb.ToString()
        End Function

        ' payload = machineId|package|expiry(0=ถาวร)|name  -> JET1-<payload>.<sig>
        Public Function MakeKey(machineId As String, pkg As String, expiry As String, custName As String) As String
            Dim payload = machineId & "|" & pkg & "|" & expiry & "|" & custName
            Dim pb = Encoding.UTF8.GetBytes(payload)
            Dim pr As New ECParameters()
            pr.Curve = ECCurve.NamedCurves.nistP256
            pr.Q = New ECPoint()
            pr.Q.X = Convert.FromBase64String(PubX)
            pr.Q.Y = Convert.FromBase64String(PubY)
            pr.D = Convert.FromBase64String(PrivD)
            Dim sig() As Byte
            Using ec = ECDsa.Create()
                ec.ImportParameters(pr)
                sig = ec.SignData(pb, HashAlgorithmName.SHA256)   ' IEEE P1363 (r||s) ตรงกับ VerifyData ฝั่ง Jet Flash
            End Using
            Return "JET1-" & B64Url(pb) & "." & B64Url(sig)
        End Function
    End Module

    Public Class MainForm
        Inherits Form

        <STAThread>
        Public Shared Sub Main()
            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)
            Application.Run(New MainForm())
        End Sub

        Private txtMid As TextBox
        Private cboPkg As ComboBox
        Private cboDur As ComboBox
        Private txtName As TextBox
        Private txtOut As TextBox
        Private btnMin, btnClose As Button

        Public Sub New()
            Me.Text = "Jet Flash — License Maker"
            Me.ClientSize = New Size(560, 470)
            Me.BackColor = Color.FromArgb(13, 22, 40)
            Me.FormBorderStyle = FormBorderStyle.None
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.DoubleBuffered = True
            Try : Me.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) : Catch : End Try

            ' ----- ปุ่มหัวหน้าต่าง (พับ/ปิด) -----
            btnMin = CapBtn("0", Color.FromArgb(40, 70, 120))
            AddHandler btnMin.Click, Sub(se As Object, ev As EventArgs) Me.WindowState = FormWindowState.Minimized
            btnClose = CapBtn("r", Color.FromArgb(200, 55, 55))
            AddHandler btnClose.Click, Sub(se As Object, ev As EventArgs) Me.Close()
            btnClose.Location = New Point(Me.ClientSize.Width - 46, 6)
            btnMin.Location = New Point(Me.ClientSize.Width - 92, 6)
            Me.Controls.Add(btnMin) : Me.Controls.Add(btnClose)

            Dim lt As New Label() : lt.Text = "Jet Flash — License Maker" : lt.ForeColor = Color.FromArgb(120, 200, 255) : lt.Font = New Font("Segoe UI", 13, FontStyle.Bold) : lt.SetBounds(16, 12, 420, 30) : lt.BackColor = Color.Transparent : Me.Controls.Add(lt)
            Dim lw As New Label() : lw.Text = "เครื่องมือร้าน — ห้ามส่งให้ลูกค้า / ห้ามอัปขึ้นเว็บ (มี private key)" : lw.ForeColor = Color.FromArgb(230, 170, 70) : lw.SetBounds(18, 48, 520, 20) : lw.BackColor = Color.Transparent : Me.Controls.Add(lw)

            AddRow("รหัสเครื่องลูกค้า:", 84)
            txtMid = Field(18, 108, 524) : txtMid.Font = New Font("Consolas", 12) : Me.Controls.Add(txtMid)

            AddRow("เลือกโปรแกรม (แพ็คเกจ):", 150)
            cboPkg = New ComboBox() : cboPkg.DropDownStyle = ComboBoxStyle.DropDownList : cboPkg.SetBounds(18, 174, 250, 28)
            cboPkg.FlatStyle = FlatStyle.Flat : cboPkg.BackColor = Color.FromArgb(10, 16, 30) : cboPkg.ForeColor = Color.White
            cboPkg.Items.AddRange(New Object() {"Jet ECU Remap", "Jet Flash", "Jet Honda App"})
            cboPkg.SelectedIndex = 1 : Me.Controls.Add(cboPkg)

            AddRow("จำนวนวัน:", 210)
            cboDur = New ComboBox() : cboDur.DropDownStyle = ComboBoxStyle.DropDownList : cboDur.SetBounds(18, 234, 250, 28)
            cboDur.FlatStyle = FlatStyle.Flat : cboDur.BackColor = Color.FromArgb(10, 16, 30) : cboDur.ForeColor = Color.White
            cboDur.Items.AddRange(New Object() {"30 วัน", "60 วัน", "90 วัน", "ถาวร"})
            cboDur.SelectedIndex = 3 : Me.Controls.Add(cboDur)

            AddRow("ชื่อลูกค้า (ไม่บังคับ):", 270)
            txtName = Field(18, 294, 524) : Me.Controls.Add(txtName)

            Dim bGen As New Button() : bGen.Text = "สร้างคีย์" : bGen.SetBounds(18, 334, 250, 40) : Style(bGen, Color.FromArgb(30, 111, 224)) : bGen.Font = New Font("Segoe UI", 11, FontStyle.Bold)
            AddHandler bGen.Click, AddressOf OnGen : Me.Controls.Add(bGen)
            Dim bCopy As New Button() : bCopy.Text = "คัดลอกคีย์" : bCopy.SetBounds(292, 334, 250, 40) : Style(bCopy, Color.FromArgb(44, 72, 120))
            AddHandler bCopy.Click, Sub(se As Object, ev As EventArgs)
                                        Try
                                            If txtOut.Text.Trim() <> "" Then Clipboard.SetText(txtOut.Text.Trim())
                                        Catch
                                        End Try
                                    End Sub
            Me.Controls.Add(bCopy)

            txtOut = New TextBox() : txtOut.Multiline = True : txtOut.ReadOnly = True : txtOut.ScrollBars = ScrollBars.Vertical : txtOut.SetBounds(18, 386, 524, 70)
            txtOut.BackColor = Color.FromArgb(10, 16, 30) : txtOut.ForeColor = Color.FromArgb(120, 230, 160) : txtOut.BorderStyle = BorderStyle.FixedSingle : txtOut.Font = New Font("Consolas", 10) : Me.Controls.Add(txtOut)
        End Sub

        Private Function CapBtn(glyph As String, hoverCol As Color) As Button
            Dim b As New Button() : b.Text = glyph : b.Font = New Font("Marlett", 9) : b.Size = New Size(40, 28)
            b.FlatStyle = FlatStyle.Flat : b.FlatAppearance.BorderSize = 0 : b.BackColor = Color.FromArgb(15, 30, 60)
            b.FlatAppearance.MouseOverBackColor = hoverCol : b.ForeColor = Color.White : b.TabStop = False
            Return b
        End Function

        Private Sub Style(b As Button, col As Color)
            b.FlatStyle = FlatStyle.Flat : b.FlatAppearance.BorderSize = 0 : b.BackColor = col : b.ForeColor = Color.White
        End Sub

        Private Sub AddRow(cap As String, y As Integer)
            Dim l As New Label() : l.Text = cap : l.ForeColor = Color.FromArgb(150, 185, 220) : l.SetBounds(18, y, 300, 20) : l.BackColor = Color.Transparent : Me.Controls.Add(l)
        End Sub

        Private Function Field(x As Integer, y As Integer, w As Integer) As TextBox
            Dim t As New TextBox() : t.SetBounds(x, y, w, 26) : t.BackColor = Color.FromArgb(10, 16, 30) : t.ForeColor = Color.White : t.BorderStyle = BorderStyle.FixedSingle
            Return t
        End Function

        Private Sub OnGen(s As Object, e As EventArgs)
            Dim mid = LicKeys.CleanMid(txtMid.Text)
            If mid.Length < 8 Then
                MessageBox.Show("กรุณาใส่รหัสเครื่องของลูกค้าให้ถูกต้อง")
                Return
            End If
            Dim expiry As String
            Select Case cboDur.SelectedIndex
                Case 0 : expiry = Date.Today.AddDays(30).ToString("yyyyMMdd")
                Case 1 : expiry = Date.Today.AddDays(60).ToString("yyyyMMdd")
                Case 2 : expiry = Date.Today.AddDays(90).ToString("yyyyMMdd")
                Case Else : expiry = "0"
            End Select
            Dim nm = txtName.Text.Trim().Replace("|", " ")
            If nm = "" Then nm = "-"
            Try
                txtOut.Text = LicKeys.MakeKey(mid, CStr(cboPkg.SelectedItem), expiry, nm)
            Catch ex As Exception
                txtOut.Text = "ผิดพลาด: " & ex.Message
            End Try
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Using p As New Pen(Color.FromArgb(45, 140, 255), 1)
                e.Graphics.DrawRectangle(p, 0, 0, Me.ClientSize.Width - 1, Me.ClientSize.Height - 1)
            End Using
        End Sub

        Protected Overrides Sub WndProc(ByRef m As Message)
            Const WM_NCHITTEST As Integer = &H84
            If m.Msg = WM_NCHITTEST Then
                MyBase.WndProc(m)
                If m.Result.ToInt32() = 1 Then
                    Dim lp = m.LParam.ToInt32()
                    Dim gy = (lp >> 16) And &HFFFF : If gy > 32767 Then gy -= 65536
                    Dim gx = lp And &HFFFF : If gx > 32767 Then gx -= 65536
                    Dim pt = Me.PointToClient(New Point(gx, gy))
                    If pt.Y <= 46 Then m.Result = New IntPtr(2)   ' HTCAPTION = ลากย้าย
                End If
                Return
            End If
            MyBase.WndProc(m)
        End Sub
    End Class

End Namespace
