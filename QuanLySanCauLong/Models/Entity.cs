using System;

namespace QuanLySanCauLong.Models
{
    internal sealed class Entity
    {
        internal readonly string Name;
        internal readonly string[] Fields;
        internal readonly string Query;
        internal readonly bool Editable;
        internal readonly bool AdminOnly;

        private Entity(string name, string fields, bool editable = false, bool admin = false, string query = null)
        {
            Name = name;
            Fields = fields.Split(' ');
            Editable = editable;
            AdminOnly = admin;
            Query = query ?? "SELECT " + string.Join(",", Fields) + " FROM dbo." + Name + " ORDER BY " + Fields[0];
        }

        internal string Key => Fields[0];
        internal string Root => "DanhSach" + Name;

        internal static readonly Entity Courts = new Entity("SanCauLong", "MaSan TenSan DonGia TrangThai", true);
        internal static readonly Entity Customers = new Entity("KhachHang", "MaKH HoTen SoDienThoai DiaChi", true);
        internal static readonly Entity Employees = new Entity("NhanVien", "MaNV HoTen SoDienThoai ChucVu", true, true);
        internal static readonly Entity Accounts = new Entity("TaiKhoan", "TenDangNhap MaNV QuyenHan TrangThai", false, true);
        internal static readonly Entity Bookings = new Entity("DatSan", "MaDatSan MaSan MaKH MaNV ThoiGianBatDau ThoiGianKetThuc DonGiaApDung TrangThai");
        internal static readonly Entity Invoices = new Entity("HoaDon", "MaHD MaDatSan NgayThanhToan TongTien");
        internal static readonly Entity BookingReport = new Entity("BaoCaoDatSan",
            "MaDatSan MaSan MaKH MaNV ThoiGianBatDau ThoiGianKetThuc DonGiaApDung TrangThai TenKhach TenSan TenNhanVien TrangThaiHienThi TongTien");
        internal static readonly Entity InvoiceListReport = new Entity("BaoCaoHoaDon",
            "MaHD MaDatSan NgayThanhToan TongTien TenKhach TenSan TenNhanVien");
        internal static readonly Entity InvoiceDetail = new Entity("ChiTietHoaDon",
            "MaHD MaDatSan NgayThanhToan TenKhach TenSan ThoiGianBatDau ThoiGianKetThuc SoGio DonGiaApDung TongTien",
            query: @"SELECT h.MaHD,h.MaDatSan,h.NgayThanhToan,k.HoTen AS TenKhach,s.TenSan,d.ThoiGianBatDau,
                d.ThoiGianKetThuc,CAST(DATEDIFF(minute,d.ThoiGianBatDau,d.ThoiGianKetThuc)/60.0 AS decimal(8,2)) AS SoGio,
                d.DonGiaApDung,h.TongTien FROM dbo.HoaDon h JOIN dbo.DatSan d ON h.MaDatSan=d.MaDatSan
                JOIN dbo.KhachHang k ON k.MaKH=d.MaKH JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan WHERE h.MaHD=@id");
        internal static readonly Entity Revenue = new Entity("BaoCaoDoanhThu", "Ky LuotDat LuotHuy SoHoaDon DoanhThu", false, true);

        internal static readonly Entity Prices = new Entity("BangGiaSan","MaGia MaSan Thu TuGio DenGio DonGia HieuLucTu HieuLucDen ApDung", false, true,
            @"SELECT MaGia,MaSan,COALESCE(CONVERT(varchar(1),Thu),'') Thu,CONVERT(varchar(5),TuGio,108) TuGio,
                CONVERT(varchar(5),DenGio,108) DenGio,DonGia,CONVERT(varchar(10),HieuLucTu,23) HieuLucTu,
                COALESCE(CONVERT(varchar(10),HieuLucDen,23),'') HieuLucDen,ApDung FROM dbo.BangGiaSan ORDER BY MaGia");

        internal static readonly Entity Facility = new Entity("ThongTinCoSo","Ten DiaChi DienThoai Email BuocPhut LamTron TieuDeHoaDon TienTe",
            false,true,"SELECT Ten,DiaChi,DienThoai,Email,BuocPhut,LamTron,TieuDeHoaDon,TienTe FROM dbo.ThongTinCoSo WHERE Id=1");

        internal static readonly Entity[] Workspace = { Courts, Customers, Employees, Accounts, Bookings, Invoices, Prices, Facility };

        public override string ToString() => Name;
    }

    internal sealed class Session
    {
        internal readonly string User;
        internal readonly string Employee;
        internal readonly string Name;
        internal readonly bool IsAdmin;

        internal Session(string user, string employee, string name, bool isAdmin)
        {
            User = user;
            Employee = employee;
            Name = name;
            IsAdmin = isAdmin;
        }
    }

    internal sealed class BookingDraft
    {
        internal string Id;
        internal string Court;
        internal string Customer;
        internal DateTime Start;
        internal DateTime End;
    }
}
