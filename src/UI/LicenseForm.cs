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

    // ===================== หน้าต่าง License (จัดการ/เปิดใช้งาน) =====================
    public class LicenseForm : Form
    {
        private TextBox txtKey;
        private Label lblStat;
        public LicenseForm()
        {
            Text = "Jet Flash — License";
            Size = new Size(560, 420);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(13, 22, 40);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            try
            {
                Icon = LogoRes.AppIcon();
            }
            catch
            {
            }

            var lt = new Label();
            lt.Text = "License";
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            lt.Left = 20;
            lt.Top = 14;
            lt.Width = 500;
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);

            var l1 = new Label();
            l1.ForeColor = Color.FromArgb(150, 185, 220);
            l1.Text = "1) ส่ง \"รหัสเครื่อง\" นี้ให้ร้าน (เปรียว จูนเนอร์)   2) ร้านออกคีย์ให้เฉพาะเครื่องนี้";
            l1.Left = 20;
            l1.Top = 52;
            l1.Width = 520;
            l1.BackColor = Color.Transparent;
            Controls.Add(l1);

            var idBox = new TextBox();
            idBox.Text = Lic.MachineKey();
            idBox.ReadOnly = true;
            idBox.Left = 20;
            idBox.Top = 78;
            idBox.Width = 400;
            idBox.Font = new Font("Consolas", 15f, FontStyle.Bold);
            idBox.BackColor = Color.FromArgb(10, 16, 30);
            idBox.ForeColor = Color.FromArgb(14, 200, 230);
            idBox.BorderStyle = BorderStyle.FixedSingle;
            idBox.TextAlign = HorizontalAlignment.Center;
            Controls.Add(idBox);
            var bCopy = new Button();
            bCopy.Text = "คัดลอกรหัสเครื่อง";
            bCopy.SetBounds(428, 78, 110, 32);
            bCopy.FlatStyle = FlatStyle.Flat;
            bCopy.FlatAppearance.BorderSize = 0;
            bCopy.BackColor = Color.FromArgb(44, 72, 120);
            bCopy.ForeColor = Color.White;
            Controls.Add(bCopy);
            bCopy.Click += (se, ev) =>
            {
                try
                {
                    Clipboard.SetText(idBox.Text);
                }
                catch
                {
                }
            };

            var l3 = new Label();
            l3.ForeColor = Color.White;
            l3.Text = "3) วางคีย์ที่ร้านส่งให้ แล้วกด \"เปิดใช้งาน\"";
            l3.Left = 20;
            l3.Top = 124;
            l3.Width = 520;
            l3.BackColor = Color.Transparent;
            Controls.Add(l3);
            txtKey = new TextBox();
            txtKey.Multiline = true;
            txtKey.ScrollBars = ScrollBars.Vertical;
            txtKey.Left = 20;
            txtKey.Top = 148;
            txtKey.Width = 518;
            txtKey.Height = 110;
            txtKey.BackColor = Color.FromArgb(10, 16, 30);
            txtKey.ForeColor = Color.FromArgb(200, 225, 255);
            txtKey.BorderStyle = BorderStyle.FixedSingle;
            txtKey.Font = new Font("Consolas", 10f);
            Controls.Add(txtKey);

            var bPaste = new Button();
            bPaste.Text = "วางคีย์";
            bPaste.SetBounds(20, 268, 110, 36);
            bPaste.FlatStyle = FlatStyle.Flat;
            bPaste.FlatAppearance.BorderSize = 0;
            bPaste.BackColor = Color.FromArgb(60, 70, 100);
            bPaste.ForeColor = Color.White;
            Controls.Add(bPaste);
            bPaste.Click += (se, ev) =>
            {
                try
                {
                    if (Clipboard.ContainsText())
                        txtKey.Text = Clipboard.GetText();
                }
                catch
                {
                }
            };
            var bGo = new Button();
            bGo.Text = "เปิดใช้งาน";
            bGo.SetBounds(140, 268, 160, 36);
            bGo.FlatStyle = FlatStyle.Flat;
            bGo.FlatAppearance.BorderSize = 0;
            bGo.BackColor = Color.FromArgb(30, 111, 224);
            bGo.ForeColor = Color.White;
            bGo.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            Controls.Add(bGo);
            bGo.Click += OnActivate;
            var bClose = new Button();
            bClose.Text = "ปิด";
            bClose.SetBounds(428, 268, 110, 36);
            bClose.FlatStyle = FlatStyle.Flat;
            bClose.FlatAppearance.BorderSize = 0;
            bClose.BackColor = Color.FromArgb(44, 52, 72);
            bClose.ForeColor = Color.White;
            Controls.Add(bClose);
            bClose.Click += (se, ev) => Close();

            lblStat = new Label();
            lblStat.Left = 20;
            lblStat.Top = 318;
            lblStat.Width = 518;
            lblStat.Height = 48;
            lblStat.BackColor = Color.Transparent;
            lblStat.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            Controls.Add(lblStat);
            RefreshStat();
        }

        private void RefreshStat()
        {
            if (Lic.IsLicensed())
            {
                lblStat.ForeColor = Color.FromArgb(120, 230, 160);
                lblStat.Text = "สถานะ: เปิดใช้งานแล้ว · " + Lic.LicenseExpiry();
            }
            else
            {
                lblStat.ForeColor = Color.FromArgb(230, 180, 80);
                lblStat.Text = "สถานะ: โหมดทดลอง (ดูด/อัดไฟล์ถูกล็อก)";
            }
        }

        private void OnActivate(object s, EventArgs e)
        {
            if (Lic.Activate(txtKey.Text))
            {
                JfMsg.Show("เปิดใช้งานสำเร็จ" + "\r\n" + Lic.LicenseExpiry(), "License", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshStat();
            }
            else
            {
                JfMsg.Show("คีย์ไม่ถูกต้อง / ไม่ใช่ของเครื่องนี้ / หมดอายุ", "License", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
