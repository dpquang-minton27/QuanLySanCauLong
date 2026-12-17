using System;
using System.Data.SqlClient;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Models;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.Helpers
{
    internal static class SessionManager
    {
        internal static Session Current { get; private set; }

        internal static bool SignIn(string user, string password)
        {
            Current = null;
            var table = Read(cn => Table(cn, null, @"SELECT t.TenDangNhap,t.MaNV,t.QuyenHan,t.MatKhauHash,n.HoTen
                FROM dbo.TaiKhoan t JOIN dbo.NhanVien n ON n.MaNV=t.MaNV
                WHERE t.TenDangNhap=@user AND t.TrangThai=1", P("user", user.Trim().ToLowerInvariant())));
            if (table.Rows.Count == 0 || !PasswordHelper.Verify(password, (string)table.Rows[0]["MatKhauHash"])) return false;
            var row = table.Rows[0];
            Current = new Session((string)row["TenDangNhap"], (string)row["MaNV"], (string)row["HoTen"], (string)row["QuyenHan"] == "Admin");
            return true;
        }

        internal static void SignOut() => Current = null;

        internal static Session Require(SqlConnection cn, SqlTransaction tx, bool admin = false)
        {
            var session = Current;
            if (session == null) throw new InvalidOperationException("Cần đăng nhập để tiếp tục.");
            var table = Table(cn, tx, @"SELECT t.MaNV,t.QuyenHan,n.HoTen FROM dbo.TaiKhoan t
                JOIN dbo.NhanVien n ON n.MaNV=t.MaNV WHERE t.TenDangNhap=@user AND t.TrangThai=1", P("user", session.User));
            if (table.Rows.Count != 1 || (string)table.Rows[0]["MaNV"] != session.Employee ||
                ((string)table.Rows[0]["QuyenHan"] == "Admin") != session.IsAdmin)
                throw new InvalidOperationException("Quyền của phiên đã thay đổi. Hãy đăng xuất và đăng nhập lại.");
            if (admin && !session.IsAdmin) throw new InvalidOperationException("Chức năng này yêu cầu quyền Admin.");
            return session;
        }
    }
}
