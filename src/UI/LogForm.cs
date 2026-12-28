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

    // ===================== หน้าประวัติ ดูด/อัด =====================
    public class LogForm : Form
    {
        public LogForm()
        {
            Text = "ประวัติการดูด/อัดไฟล์";
            Size = new Size(640, 460);
            StartPosition = FormStartPosition.CenterParent;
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
            lt.Text = "ประวัติการทำงาน";
            lt.ForeColor = Color.FromArgb(120, 200, 255);
            lt.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lt.SetBounds(18, 12, 400, 28);
            lt.BackColor = Color.Transparent;
            Controls.Add(lt);
            var box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Both;
            box.WordWrap = false;
            box.SetBounds(18, 48, 600, 330);
            box.BackColor = Color.FromArgb(10, 16, 30);
            box.ForeColor = Color.FromArgb(200, 225, 255);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Font = new Font("Consolas", 9f);
            try
            {
                if (File.Exists(Hist.HistFile()))
                    box.Text = File.ReadAllText(Hist.HistFile(), Encoding.UTF8);
                else
                    box.Text = "(ยังไม่มีประวัติ)";
            }
            catch
            {
                box.Text = "(อ่านประวัติไม่ได้)";
            }
            box.Select(box.TextLength, 0);
            box.ScrollToCaret();
            Controls.Add(box);
            var bClr = new Button();
            bClr.Text = "ล้างประวัติ";
            bClr.SetBounds(18, 388, 150, 36);
            bClr.FlatStyle = FlatStyle.Flat;
            bClr.FlatAppearance.BorderSize = 0;
            bClr.BackColor = Color.FromArgb(150, 62, 62);
            bClr.ForeColor = Color.White;
            Controls.Add(bClr);
            bClr.Click += (se, ev) =>
            {
                if (JfMsg.Show("ล้างประวัติทั้งหมด?", "ยืนยัน", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        File.Delete(Hist.HistFile());
                    }
                    catch
                    {
                    }
                    box.Text = "(ยังไม่มีประวัติ)";
                }
            };
            var bCl = new Button();
            bCl.Text = "ปิด";
            bCl.SetBounds(468, 388, 150, 36);
            bCl.FlatStyle = FlatStyle.Flat;
            bCl.FlatAppearance.BorderSize = 0;
            bCl.BackColor = Color.FromArgb(44, 52, 72);
            bCl.ForeColor = Color.White;
            Controls.Add(bCl);
            bCl.Click += (se, ev) => Close();
        }
    }
}
