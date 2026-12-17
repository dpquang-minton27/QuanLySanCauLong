using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.XML;
using System.Xml;
using System.Xml.Schema;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmVanHanh : PageView
    {
        private readonly DataGridView hours = Ui.Grid();
        private readonly DataGridView prices = Ui.Grid();

        internal FrmVanHanh() : base("Cơ sở và bảng giá")
        {
            var profile = VanHanhBUS.Profile();
            Ui.AddRow(PageLayout, Ui.Label(profile["Ten"] + " · " + profile["DiaChi"], 11, true));
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Button("Thông tin cơ sở", () => EditProfile(this, null)),
                Ui.Button("Logo", Logo), Ui.Button("Giờ tuần / ngoại lệ", EditHours),
                Ui.Button("Thêm giá", () => EditPrice(null)), Ui.Button("Sửa dòng giá", () => EditPrice(Ui.Selected(prices))),
                Ui.Button("Xuất gói XML", () => FrmChuyenMay.Export(this)), Ui.Button("Sao lưu SQL", Backup), Ui.Button("Khôi phục thành bản sao", Restore), Ui.Button("Làm mới", Reload)));
            var tabs = new TabControl();
            var week = new TabPage("Giờ hoạt động");
            var rates = new TabPage("Bảng giá theo khung");
            week.Controls.Add(hours);
            rates.Controls.Add(prices);
            tabs.TabPages.Add(week);
            tabs.TabPages.Add(rates);
            Ui.AddRow(PageLayout, tabs, true);
            Reload();
        }

        private void Reload()
        {
            Ui.Bind(hours, VanHanhBUS.Schedule());
            Ui.Bind(prices, VanHanhBUS.Prices());
        }

        internal static bool EditProfile(IWin32Window owner, string setupServer)
        {
            bool setup = setupServer != null;
            var data = setup ? null : VanHanhBUS.Profile();
            using (var dialog = new RecordDialog { Text = setup ? "Thiết lập cơ sở và quản trị viên" : "Thông tin cơ sở",
                Height = 710 })
            {
                string[] names = { "Tên cơ sở", "Địa chỉ", "Điện thoại liên hệ", "Email", "Bước đặt tối thiểu (phút)",
                    "Làm tròn", "Tiêu đề chứng từ nội bộ" };
                string[] keys = { "Ten","DiaChi","DienThoai","Email","BuocPhut","LamTron","TieuDeHoaDon" };
                int[] limits = {150,250,30,150,3,15,100};
                var inputs = new TextBox[7];
                var rounding = Ui.Choices(300,"TheoPhut","LenBuoc");
                XmlElement applied = null;
                if (setup || data.RowState == DataRowState.Detached)
                {
                    dialog.Add("Hồ sơ khảo sát", Ui.Button("Xem trước thông tin Dương Gia HX", () =>
                    {
                        var proposal = ReadResearch();
                        string name = proposal["Ten"].InnerText;
                        string address = proposal["DiaChi"].InnerText;
                        string sources = string.Join(Environment.NewLine,
                            proposal.SelectNodes("Nguon").Cast<XmlNode>().Select(node => node.InnerText));
                        if (!Ui.Confirm(name + Environment.NewLine + address + Environment.NewLine +
                            "Đối chiếu công khai ngày " + proposal.GetAttribute("ngay") + Environment.NewLine + sources +
                            Environment.NewLine + "Dùng tên và địa chỉ trong hồ sơ cơ sở?")) return;
                        inputs[0].Text = name;
                        inputs[1].Text = address;
                        applied = proposal;
                    }));
                }
                for (int i=0;i<keys.Length;i++)
                {
                    if (i == 5)
                    {
                        dialog.Add(names[i],rounding);
                        if (data != null) Ui.Select(rounding,(string)data[keys[i]]);
                    }
                    else inputs[i]=dialog.Input(names[i],data == null || (i == 4 && Convert.ToInt32(data[keys[i]]) == 0) ||
                        (i == 0 && data.RowState == DataRowState.Detached) ? "" : Convert.ToString(data[keys[i]]),limits[i]);
                }
                var open = setup ? dialog.Input("Giờ mở ban đầu (HH:mm)","",5) : null;
                var close = setup ? dialog.Input("Giờ đóng ban đầu (HH:mm)","",5) : null;
                TextBox[] admin = null;
                if (setup)
                {
                    admin = new[] { dialog.Input("Mã nhân viên","",10),dialog.Input("Họ tên","",100),
                        dialog.Input("Điện thoại nhân viên","",11),dialog.Input("Tên đăng nhập","",50),
                        dialog.Input("Mật khẩu","",128),dialog.Input("Xác nhận mật khẩu","",128) };
                    admin[4].UseSystemPasswordChar = admin[5].UseSystemPasswordChar = true;
                }
                dialog.Actions(() =>
                {
                    string[] profile = inputs.Select((input,i) => i == 5 ? Ui.ChoiceValue(rounding) : input.Text.Trim())
                        .Concat(setup ? new[] {open.Text,close.Text} : Array.Empty<string>()).ToArray();
                    var source = applied != null && applied["Ten"].InnerText == profile[0] &&
                        applied["DiaChi"].InnerText == profile[1] ? applied["Nguon"].InnerText : null;
                    if (setup)
                    {
                        if (!Ui.Confirm("Xác nhận thông tin vận hành, giờ đã nhập và quyền tạo tài khoản quản trị?")) return;
                        VanHanhBUS.Setup(setupServer,profile,admin.Select(x => x.Text).ToArray(),source);
                    }
                    else VanHanhBUS.UpdateProfile(profile,source);
                    dialog.DialogResult = DialogResult.OK;
                });
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        private static XmlElement ReadResearch()
        {
            var doc = XmlHelper.Read(File.ReadAllText(XmlHelper.Asset("Research", "DuongGiaHX.xml")));
            var schemas = new XmlSchemaSet { XmlResolver = null };
            using (var reader = XmlReader.Create(XmlHelper.Asset("Research", "DuongGiaHX.xsd"), XmlHelper.SafeReader()))
                schemas.Add(null, reader);
            doc.Schemas = schemas;
            doc.Validate(null);
            return doc.DocumentElement;
        }

        private void EditHours()
        {
            using (var d = new RecordDialog { Text="Giờ hoạt động theo tuần hoặc ngoại lệ" })
            {
                var key=d.Input("0=Chủ nhật … 6=Thứ bảy hoặc yyyy-MM-dd","",10);
                var open=d.Input("Mở cửa (HH:mm)","",5);
                var close=d.Input("Đóng cửa (HH:mm)","",5);
                var off=new CheckBox { Text="Nghỉ",AutoSize=true };
                d.Add("Trạng thái",off);
                d.Actions(() =>
                {
                    int day;
                    bool weekly = int.TryParse(key.Text,out day) && day>=0 && day<=6;
                    VanHanhBUS.SetHours(weekly ? (int?)day : null, weekly ? null : (DateTime?)DateTime.ParseExact(key.Text,"yyyy-MM-dd",
                        System.Globalization.CultureInfo.InvariantCulture),off.Checked ? TimeSpan.Zero : VanHanhBUS.ParseTime(open.Text),
                        off.Checked ? TimeSpan.Zero : VanHanhBUS.ParseTime(close.Text),off.Checked);
                    d.DialogResult=DialogResult.OK;
                });
                if (d.ShowDialog(this)==DialogResult.OK) Reload();
            }
        }

        private void EditPrice(DataRow row)
        {
            using (var d = new RecordDialog { Text="Bảng giá theo khung",Height=650 })
            {
                string[] keys={"MaGia","MaSan","Thu","TuGio","DenGio","DonGia","HieuLucTu","HieuLucDen","ApDung"};
                string[] labels={"Mã giá","Mã sân","Thứ (0–6 hoặc trống)","Giờ bắt đầu HH:mm","Giờ kết thúc HH:mm","VND/giờ",
                    "Hiệu lực từ yyyy-MM-dd","Hiệu lực đến (hoặc trống)","Áp dụng (true/false)"};
                var inputs=keys.Select((key,i)=>d.Input(labels[i],row==null ? (i==8 ? "true" : "") : PriceText(row[key]),30)).ToArray();
                inputs[0].ReadOnly=row!=null;
                d.Actions(() =>
                {
                    if (!Ui.Confirm("Xác nhận giá và thời hạn áp dụng đã được người quản trị kiểm tra?")) return;
                    Write((cn,tx)=>
                    {
                        var actor=SessionManager.Require(cn,tx,true);
                        VanHanhBUS.SetPrice(cn,tx,inputs.Select(x=>x.Text.Trim()).ToArray(),row==null);
                        VanHanhBUS.Audit(cn,tx,"Bảng giá",inputs[0].Text,actor.User);
                        return 0;
                    });
                    d.DialogResult=DialogResult.OK;
                });
                if(d.ShowDialog(this)==DialogResult.OK) Reload();
            }
        }

        private static string PriceText(object value)
        {
            if (value is DateTime) return ((DateTime)value).ToString("yyyy-MM-dd");
            if (value is TimeSpan) return ((TimeSpan)value).ToString(@"hh\:mm");
            if (value is bool) return (bool)value ? "true" : "false";
            return Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture);
        }

        private void Logo()
        {
            using(var pick=new OpenFileDialog { Filter="Ảnh PNG hoặc JPEG|*.png;*.jpg;*.jpeg" })
            {
                if(pick.ShowDialog(this)!=DialogResult.OK) return;
                if(new FileInfo(pick.FileName).Length>2*1024*1024) throw new InvalidOperationException("Logo tối đa 2 MiB.");
                byte[] bytes=File.ReadAllBytes(pick.FileName);
                using(var stream=new MemoryStream(bytes))
                using(var image=Image.FromStream(stream)) { }
                Write((cn,tx)=>
                {
                    var actor=SessionManager.Require(cn,tx,true);
                    Execute(cn,tx,"UPDATE dbo.ThongTinCoSo SET Logo=@logo WHERE Id=1",P("logo",bytes));
                    VanHanhBUS.Audit(cn,tx,"Đổi logo","ThongTinCoSo",actor.User);
                    return 0;
                });
                Ui.Info("Đã lưu logo. Mở lại phiên để thấy logo ở thanh điều hướng.");
            }
        }

        private void Restore()
        {
            using(var dialog=new RecordDialog{Text="Khôi phục thành cơ sở dữ liệu mới"})
            {
                var path=dialog.Input("Tệp .bak trên máy chủ SQL","",240);
                var name=dialog.Input("Tên cơ sở dữ liệu mới","",60);
                var position=dialog.Input("Vị trí bản sao trong tệp","1",5);
                dialog.Actions(() =>
                {
                    if(!Ui.Confirm("Khôi phục vào cơ sở dữ liệu mới " + name.Text + "?")) return;
                    VanHanhBUS.RestoreCopy(path.Text.Trim(),name.Text.Trim(),int.Parse(position.Text));
                    dialog.DialogResult=DialogResult.OK;
                    Ui.Info("Đã khôi phục bản sao. Xác minh dữ liệu trước khi đổi cơ sở kết nối.");
                });
                dialog.ShowDialog(this);
            }
        }

        private void Backup()
        {
            using(var d=new RecordDialog{Text="Sao lưu SQL Server"})
            {
                var path=d.Input("Đường dẫn .bak trên máy chủ SQL","",240);
                d.Actions(()=>
                {
                    if (string.IsNullOrWhiteSpace(path.Text) || !path.Text.EndsWith(".bak",StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Nhập đường dẫn tệp .bak trên máy chủ.");
                    Read(cn=>
                    {
                        SessionManager.Require(cn,null,true);
                        using(var command=cn.CreateCommand())
                        {
                            command.CommandText="DECLARE @db sysname=DB_NAME(); BACKUP DATABASE @db TO DISK=@path WITH COPY_ONLY,CHECKSUM; RESTORE VERIFYONLY FROM DISK=@path WITH CHECKSUM;";
                            command.CommandTimeout=300;
                            command.Parameters.Add(P("path",path.Text.Trim()));
                            command.ExecuteNonQuery();
                        }
                        return 0;
                    });
                    Ui.Info("Đã sao lưu và kiểm tra tệp.");
                    d.DialogResult=DialogResult.OK;
                });
                d.ShowDialog(this);
            }
        }
    }
}
