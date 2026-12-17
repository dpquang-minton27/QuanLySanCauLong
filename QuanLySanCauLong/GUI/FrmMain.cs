using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;

namespace QuanLySanCauLong.GUI
{
    internal partial class FrmMain : Form
    {
        private readonly Dictionary<string,Button> buttons = new Dictionary<string,Button>();
        private string current;
        private Func<Control> createCurrent;

        internal FrmMain()
        {
            InitializeComponent();
            var user=SessionManager.Current;
            if (user==null) return;
            var facility=VanHanhBUS.Profile();
            Text=facilityLabel.Text=(string)facility["Ten"];
            if(facility["Logo"] is byte[] bytes)
            {
                try
                {
                    using(var stream=new MemoryStream(bytes))
                    using(var source=Image.FromStream(stream))
                    {
                        var logo=new PictureBox { Image=new Bitmap(source),SizeMode=PictureBoxSizeMode.Zoom,Dock=DockStyle.Fill };
                        logo.Disposed+=(s,e)=>logo.Image.Dispose();
                        Ui.Replace(logoHost,logo);
                    }
                }
                catch(ArgumentException) { }
            }
            identity.Text=user.Name+" · "+(user.IsAdmin ? "Admin" : "Staff");
            var mode=Ui.Badge(SqlConnectionSettings.ProfileLabel,SqlConnectionSettings.Demonstration ? Ui.Orange : Ui.Green);
            var clock=Ui.Label(DateTime.Now.ToString("dd/MM HH:mm"),9);
            clock.Margin=new Padding(8,8,8,0);
            var timer=new Timer { Interval=15000 };
            timer.Tick+=(s,e)=>clock.Text=DateTime.Now.ToString("dd/MM HH:mm");
            timer.Start();
            Disposed+=(s,e)=>timer.Dispose();
            header.Controls.AddRange(new Control[] { mode,clock,
                Ui.Button("Làm mới",()=>ShowPage(current,createCurrent)),
                Ui.Button("Đặt sân mới",()=>OpenBooking(null,null,null),true) });

            Group("TỔNG QUAN");
            Nav("Tổng quan","▦",()=>new FrmDashboard(OpenBooking));
            Nav("Lịch sử dụng sân","◫",()=>new FrmLichDatSan(OpenBooking));
            Group("VẬN HÀNH");
            Nav("Đặt sân","＋",()=>new FrmDatSan());
            Nav("Hóa đơn","▤",()=>new FrmHoaDon());
            Nav("Sân cầu lông","◇",()=>new FrmSanCauLong());
            Nav("Khách hàng","○",()=>new FrmKhachHang());
            if (user.IsAdmin)
            {
                Group("QUẢN TRỊ");
                Nav("Cơ sở và bảng giá","⌂",()=>new FrmVanHanh());
                Nav("Nhập dữ liệu","↓",()=>new FrmNhapDuLieu());
                Nav("Nhân viên","○",()=>new FrmNhanVien());
                Nav("Tài khoản","◈",()=>new FrmTaiKhoan());
                Group("BÁO CÁO");
                Nav("Thống kê","▥",()=>new FrmThongKe());
                Nav("Quản lý XML","‹›",()=>new FrmQuanLyXML());
            }
            Group("HỆ THỐNG");
            ActionButton("Đăng xuất","↪",()=>{
                if (!CanLeavePage()) return;
                DialogResult=DialogResult.Retry;
                Close();
            });
            FormClosing+=(s,e)=>{ if (DialogResult!=DialogResult.Retry && !CanLeavePage()) e.Cancel=true; };
            Shown+=(s,e)=>Ui.Guard(()=>ShowPage("Tổng quan",()=>new FrmDashboard(OpenBooking)));
        }

        private void Group(string caption)
        {
            var label=Ui.Label(caption,8,true);
            label.ForeColor=Ui.SideText;
            label.Margin=new Padding(8,12,0,4);
            nav.Controls.Add(label);
        }

        private Button ActionButton(string title,string icon,Action open)
        {
            var button=Ui.Button(icon+"    "+title,open);
            button.AutoSize=false;
            button.Size=new Size(184,34);
            button.AccessibleName=title;
            button.TextAlign=ContentAlignment.MiddleLeft;
            button.ForeColor=Color.White;
            button.BackColor=Ui.Dark;
            button.FlatAppearance.BorderSize=0;
            button.FlatAppearance.MouseOverBackColor=Ui.SideHover;
            button.Margin=new Padding(0,0,0,2);
            nav.Controls.Add(button);
            return button;
        }

        private void Nav(string title,string icon,Func<Control> create)
            => buttons.Add(title,ActionButton(title,icon,()=>ShowPage(title,create)));

        private bool CanLeavePage() => content.Controls.Count==0 ||
            !(content.Controls[0] is FrmQuanLyXML workspace) || workspace.ConfirmDiscard();

        private void ShowPage(string title,Func<Control> create)
        {
            if (create==null || !CanLeavePage()) return;
            var page=create();
            Ui.Replace(content,page);
            pageTitle.Text=current=title;
            facilityLabel.Text=(string)VanHanhBUS.Profile()["Ten"];
            createCurrent=create;
            foreach (var pair in buttons)
                pair.Value.BackColor=pair.Key==title ? Ui.SideActive : Ui.Dark;
        }

        private void OpenBooking(string id,string court,DateTime? start)
            => ShowPage("Đặt sân",()=>new FrmDatSan(id,court,start));
    }
}
