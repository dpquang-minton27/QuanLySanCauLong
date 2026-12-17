using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Xml;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.XML
{
    internal static class DemoBootstrap
    {
        internal const string Source = "[TRINH_DIEN] Bộ dữ liệu tổng hợp đồ án v1";
        private static readonly DateTime ReferenceMonday = new DateTime(2000, 6, 5);
        private const string DayFormat = "yyyy-MM-dd";
        private const string StampFormat = "yyyy-MM-dd'T'HH:mm:ss";

        internal static string LegacyAccountNotice { get; private set; }

        internal static void Ensure(Func<string[]> requestPasswords = null)
        {
            LegacyAccountNotice=null;
            if (!SqlConnectionSettings.Demonstration)
                throw new InvalidOperationException("Chỉ khởi tạo dữ liệu tổng hợp trong profile trình diễn.");
            if (!string.Equals(SqlConnectionSettings.Catalog,SqlConnectionSettings.DemoDatabase,StringComparison.OrdinalIgnoreCase))
            {
                if (!DatabaseHelper.Read(cn=>HasDemoSource(cn)))
                    throw new InvalidOperationException("Catalog bản sao chưa có dấu nguồn trình diễn.");
                return;
            }
            if (!BootstrapPackage.CanImport())
            {
                if (!DatabaseHelper.Read(cn => HasDemoSource(cn)))
                    throw new InvalidOperationException("Catalog trình diễn đã có dữ liệu chưa được phân loại. Hãy dùng cơ sở dữ liệu khác.");
                UpgradeLegacyAccounts();
                return;
            }

            var passwords = requestPasswords?.Invoke();
            if (passwords == null)
                throw new OperationCanceledException("Chưa thiết lập mật khẩu trình diễn.");
            string[] hashes;
            try
            {
                if (passwords.Length != 2 || passwords.Any(p => string.IsNullOrWhiteSpace(p) || p.Length < 12 || p.Length > 128)
                    || string.Equals(passwords[0], passwords[1], StringComparison.Ordinal))
                    throw new InvalidOperationException("Dùng hai mật khẩu riêng biệt, từ 12 đến 128 ký tự.");

                hashes = new[] {
                    PasswordHelper.Hash(passwords[0]),
                    PasswordHelper.Hash(passwords[1]),
                    PasswordHelper.Hash(NewPrivatePassword()),
                    PasswordHelper.Hash(NewPrivatePassword()),
                    PasswordHelper.Hash(NewPrivatePassword())
                };
            }
            finally { Array.Clear(passwords, 0, passwords.Length); }

            var now = DatabaseHelper.Read(cn => (DateTime)Scalar(cn, null, "SELECT SYSDATETIME()"));
            var batch = Prepare(now);
            BootstrapPackage.ImportDemo(batch, (cn, tx) =>
            {
                string[] users = { "duongphuocquang", "truongngocquy", "demo_thungan", "demo_trucsang", "demo_trucchieu" };
                for (int index = 0; index < users.Length; index++)
                {
                    Execute(cn, tx, @"INSERT dbo.TaiKhoan(TenDangNhap,MatKhauHash,MaNV,QuyenHan,TrangThai)
                        VALUES(@user,@hash,@employee,@role,@enabled);", P("user",users[index]), P("hash",hashes[index]),
                        P("employee","NV" + (index+1).ToString("D4",CultureInfo.InvariantCulture)),
                        P("role",index==0 ? "Admin" : "Staff"), P("enabled", index<2));
                }
                Execute(cn, tx, @"INSERT dbo.NhatKyHeThong(HanhDong,DoiTuong,TaiKhoan,TaoLuc)
                    SELECT N'Đặt sân · mô phỏng',MaDatSan,NULL,DATEADD(day,-2,ThoiGianBatDau)
                    FROM dbo.DatSan WHERE DATEADD(day,-2,ThoiGianBatDau)<=SYSDATETIME();
                    INSERT dbo.NhatKyHeThong(HanhDong,DoiTuong,TaiKhoan,TaoLuc)
                    SELECT N'Thanh toán · mô phỏng',MaHD,NULL,NgayThanhToan FROM dbo.HoaDon;");
                Execute(cn,tx,@"IF EXISTS(SELECT 1 FROM dbo.DatSan d WHERE NOT EXISTS
                    (SELECT 1 FROM dbo.ChiTietGiaDatSan g WHERE g.MaDatSan=d.MaDatSan))
                    THROW 51003,N'Phiếu trình diễn thiếu chi tiết giá.',1;
                    IF EXISTS(SELECT 1 FROM dbo.HoaDon h OUTER APPLY
                    (SELECT ROUND(SUM(DATEDIFF(minute,BatDau,KetThuc)*DonGia)/60.0,0) AS Tong
                     FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=h.MaDatSan) g
                    WHERE g.Tong IS NULL OR g.Tong<>h.TongTien OR h.NgayThanhToan>SYSDATETIME())
                    THROW 51003,N'Hóa đơn trình diễn không khớp chi tiết giá hoặc thời điểm.',1;");
                if (Convert.ToInt32(Scalar(cn,tx,"SELECT COUNT(*) FROM dbo.TaiKhoan")) != users.Length)
                    throw new InvalidOperationException("Số tài khoản trình diễn đã ghi không khớp.");
            });
        }

        private static string NewPrivatePassword()
        {
            var bytes = new byte[32];
            using (var random = System.Security.Cryptography.RandomNumberGenerator.Create())
                random.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        // Chỉ đổi hai tài khoản gốc nếu còn đúng danh tính ban đầu; không đổi mật khẩu hoặc dữ liệu nghiệp vụ.
        internal static void UpgradeLegacyAccounts()
        {
            if (!SqlConnectionSettings.Demonstration ||
                !string.Equals(SqlConnectionSettings.Catalog, SqlConnectionSettings.DemoDatabase, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ đổi tài khoản gốc trong catalog trình diễn.");
            int pending=DatabaseHelper.Write((cn,tx) =>
            {
                if (!HasDemoSource(cn,tx)) return 0;
                if (Scalar(cn,tx,"SELECT 1 FROM dbo.NguonDuLieu WHERE ThamChieu=@source",P("source",Source))==null) return 0;
                RenameLegacy(cn, tx, "demo_admin", "duongphuocquang", "NV0001", "Admin", "Nguyễn Khánh Nguyên", "Quản trị trình diễn");
                RenameLegacy(cn, tx, "demo_staff", "truongngocquy", "NV0002", "Staff", "Trần Ngọc Minh Châu", "Nhân viên trình diễn");
                RenameLegacy(cn, tx, "demo_admin_01", "duongphuocquang", "NV0001", "Admin", "Quản trị trình diễn", "Quản trị trình diễn");
                RenameLegacy(cn, tx, "demo_staff_01", "truongngocquy", "NV0002", "Staff", "Nhân viên trình diễn", "Nhân viên trình diễn");
                return Convert.ToInt32(Scalar(cn, tx, @"SELECT COUNT(*) FROM dbo.TaiKhoan
                    WHERE TenDangNhap IN ('demo_admin','demo_staff','demo_admin_01','demo_staff_01')"));
            });
            LegacyAccountNotice=pending>0 ? "Một số tài khoản cũ được giữ nguyên vì hồ sơ, trạng thái hoặc hash không phù hợp, hoặc tên bị trùng. Dùng tài khoản hiện có để đăng nhập." : null;
        }

        private static void RenameLegacy(SqlConnection cn, SqlTransaction tx, string oldUser, string newUser,
            string employee, string role, string oldName, string newName)
        {
            if (Scalar(cn,tx,"SELECT 1 FROM dbo.TaiKhoan WHERE TenDangNhap=@user",P("user",newUser)) != null) return;
            string expectedTitle=role=="Admin" ? "Quản lý cơ sở" : "Trưởng ca";
            var current = Scalar(cn, tx, @"SELECT t.MatKhauHash FROM dbo.TaiKhoan t
                JOIN dbo.NhanVien n ON n.MaNV=t.MaNV WHERE t.TenDangNhap=@oldUser AND t.MaNV=@employee
                AND t.QuyenHan=@role AND n.HoTen=@oldName AND n.SoDienThoai='0000000000'
                AND t.TrangThai=1 AND n.ChucVu=@title;",
                P("oldUser", oldUser), P("employee", employee), P("role", role), P("oldName", oldName), P("title", expectedTitle)) as string;
            if (!PasswordHelper.HasSupportedHash(current)) return;

            int changed = Execute(cn, tx, @"UPDATE dbo.TaiKhoan SET TenDangNhap=@newUser
                WHERE TenDangNhap=@oldUser AND MatKhauHash=@hash;",
                P("newUser", newUser), P("oldUser", oldUser), P("hash", current));
            if (changed==1)
            {
                if (!string.Equals(oldName, newName, StringComparison.Ordinal))
                    Execute(cn, tx, "UPDATE dbo.NhanVien SET HoTen=@name WHERE MaNV=@employee",
                        P("name", newName), P("employee", employee));
                VanHanhBUS.Audit(cn,tx,"Đổi tài khoản trình diễn",oldUser+" → "+newUser,null);
            }
        }

        internal static bool HasDemoSource(SqlConnection cn, SqlTransaction tx = null)
            => Scalar(cn,tx,"SELECT TOP(1) 1 FROM dbo.NguonDuLieu WHERE Loai=N'Gói chuyển máy' AND LEFT(ThamChieu,12)=N'[TRINH_DIEN]'") != null;

        internal static BootstrapPackage.Batch Prepare(DateTime now)
        {
            string[] names = { "ThongTinCoSo", "SanCauLong", "KhungGioHoatDong", "BangGiaSan", "KhachHang",
                "NhanVien", "DatSan", "ChiTietGiaDatSan", "HoaDon" };
            var documents = names.ToDictionary(name => name, name => Load(name));
            int days = ((int)now.DayOfWeek+6)%7;
            var shift = now.Date - ReferenceMonday.AddDays(days);

            foreach (XmlElement price in Rows(documents["BangGiaSan"]))
                price["HieuLucTu"].InnerText = now.Date.AddDays(-90).ToString(DayFormat,CultureInfo.InvariantCulture);

            var states = new System.Collections.Generic.Dictionary<string,string>(StringComparer.Ordinal);
            var bookingRoot = documents["DatSan"].DocumentElement;
            int endedUnpaid = 0;
            foreach (var booking in Rows(documents["DatSan"]))
            {
                var begin = Move(booking["ThoiGianBatDau"],shift);
                var end = Move(booking["ThoiGianKetThuc"],shift);
                if (begin.Date < now.Date.AddDays(-90) || begin.Date > now.Date.AddDays(14))
                {
                    bookingRoot.RemoveChild(booking);
                    continue;
                }
                var state = booking["TrangThai"];
                var finished = booking["KetThucSuDung"];
                if (state.InnerText != "DaHuy")
                {
                    if (begin > now)
                        state.InnerText = "DaDat";
                    else if (end > now || end.AddMinutes(4) > now || (begin.Date == now.Date && endedUnpaid++ == 0))
                        state.InnerText = "DangSuDung";
                    if (end <= now && finished != null) Move(finished,shift);
                    else if (finished != null) booking.RemoveChild(finished);
                }
                states.Add(booking["MaDatSan"].InnerText,state.InnerText);
            }
            foreach (var detail in Rows(documents["ChiTietGiaDatSan"]))
            {
                if (!states.ContainsKey(detail["MaDatSan"].InnerText))
                    detail.ParentNode.RemoveChild(detail);
                else
                {
                    Move(detail["BatDau"],shift);
                    Move(detail["KetThuc"],shift);
                }
            }
            foreach (var invoice in Rows(documents["HoaDon"]))
            {
                string state;
                if (!states.TryGetValue(invoice["MaDatSan"].InnerText,out state) || state != "HoanThanh")
                    invoice.ParentNode.RemoveChild(invoice);
                else
                    Move(invoice["NgayThanhToan"],shift);
            }

            return BootstrapPackage.FromDocuments(documents,Source);
        }

        private static XmlDocument Load(string name)
        {
            var document = new XmlDocument { XmlResolver=null };
            using (var reader = XmlReader.Create(XmlHelper.Asset("DemoData",name+".xml"),XmlHelper.SafeReader()))
                document.Load(reader);
            return document;
        }

        private static XmlElement[] Rows(XmlDocument document) => document.DocumentElement.ChildNodes.OfType<XmlElement>().ToArray();

        private static DateTime Move(XmlElement element, TimeSpan shift)
        {
            var moved = DateTime.ParseExact(element.InnerText,StampFormat,CultureInfo.InvariantCulture) + shift;
            element.InnerText = moved.ToString(StampFormat,CultureInfo.InvariantCulture);
            return moved;
        }
    }
}
