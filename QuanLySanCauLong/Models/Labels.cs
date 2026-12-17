using System.Collections.Generic;

namespace QuanLySanCauLong.Models
{
    internal static class Labels
    {
        internal static readonly Dictionary<string, string> Columns = new Dictionary<string, string>
        {
            { "MaSan", "Mã sân" },
            { "TenSan", "Sân" },
            { "DonGia", "Đơn giá / giờ" },
            { "TrangThai", "Trạng thái" },
            { "MaKH", "Mã khách" },
            { "HoTen", "Họ tên" },
            { "SoDienThoai", "Điện thoại" },
            { "DiaChi", "Địa chỉ" },
            { "MaNV", "Mã nhân viên" },
            { "ChucVu", "Chức vụ" },
            { "TenDangNhap", "Tên đăng nhập" },
            { "QuyenHan", "Quyền hạn" },
            { "MaDatSan", "Mã đặt sân" },
            { "ThoiGianBatDau", "Bắt đầu" },
            { "ThoiGianKetThuc", "Kết thúc" },
            { "DonGiaApDung", "Đơn giá / giờ" },
            { "MaHD", "Mã hóa đơn" },
            { "NgayThanhToan", "Ngày thanh toán" },
            { "TongTien", "Tổng tiền" },
            { "GanNhat", "Lượt gần nhất" },
            { "TaoLuc", "Thời điểm" },
            { "HanhDong", "Thao tác" },
            { "DoiTuong", "Đối tượng" },
            { "TaiKhoan", "Tài khoản" },
            { "MaGia", "Mã giá" },
            { "TenKhach", "Khách hàng" },
            { "TenNhanVien", "Nhân viên" },
            { "TrangThaiHienThi", "Trạng thái" },
            { "SoGio", "Số giờ" },
            { "Ky", "Kỳ thống kê" },
            { "LuotDat", "Lượt đặt hợp lệ" },
            { "LuotHuy", "Lượt hủy" },
            { "SoHoaDon", "Hóa đơn" },
            { "DoanhThu", "Doanh thu" },
        };

        internal static string Display(object value)
        {
            switch (System.Convert.ToString(value))
            {
                case "HoatDong": return "Hoạt động";
                case "BaoTri": return "Bảo trì";
                case "DaDat": return "Đã đặt";
                case "DangSuDung": return "Đang sử dụng";
                case "HoanThanh": return "Hoàn thành";
                case "ChoThanhToan": return "Chờ thanh toán";
                case "DaHuy": return "Đã hủy";
                default: return System.Convert.ToString(value);
            }
        }
    }
}
