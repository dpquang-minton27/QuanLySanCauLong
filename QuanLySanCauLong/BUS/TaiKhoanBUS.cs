using System;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.BUS
{
    internal static class TaiKhoanBUS
    {
        internal static DataTable List(string search)
        {
            var doc = DataSyncService.Snapshot(Entity.Accounts);
            var result = XPathHelper.Rows(Entity.Accounts, doc, XPathHelper.ContainsText("TenDangNhap", search) +
                " or " + XPathHelper.ContainsText("MaNV", search));
            return XmlHelper.ToTable(Entity.Accounts, doc, result);
        }

        internal static void Save(bool edit, string username, string employee, string role, bool enabled, string password)
        {
            username = username.Trim().ToLowerInvariant();
            if (!Regex.IsMatch(username, @"\A[a-z0-9_.-]{3,50}\z"))
                throw new InvalidOperationException("Tên đăng nhập dùng 3–50 ký tự a–z, số, dấu chấm, gạch ngang hoặc gạch dưới.");
            if (role != "Admin" && role != "Staff") throw new InvalidOperationException("Quyền không hợp lệ.");
            Read(cn => SessionManager.Require(cn, null, true));
            string hash = !edit || password != "" ? PasswordHelper.Hash(password) : null;
            Write((cn, tx) =>
            {
                var actor = SessionManager.Require(cn, tx, true);
                var existing = Find(cn, tx, username);
                if (edit && existing == null) throw new InvalidOperationException("Tài khoản đã bị xóa.");
                if (!edit && existing != null) throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");
                if (edit && username == actor.User && (!enabled || role != "Admin" || employee != actor.Employee))
                    throw new InvalidOperationException("Không thể đổi quyền, nhân viên hoặc vô hiệu hóa tài khoản đang đăng nhập.");
                if (edit && (!enabled || role != "Admin")) KeepAdmin(cn, tx, existing);
                if (edit)
                    Execute(cn, tx, @"UPDATE dbo.TaiKhoan SET MaNV=@employee,QuyenHan=@role,TrangThai=@active,
                        MatKhauHash=COALESCE(@hash,MatKhauHash) WHERE TenDangNhap=@user",
                        P("employee", employee), P("role", role), P("active", enabled),
                        new SqlParameter("@hash", SqlDbType.VarChar, 255) { Value = (object)hash ?? DBNull.Value }, P("user", username));
                else
                    Execute(cn, tx, @"INSERT dbo.TaiKhoan(TenDangNhap,MaNV,QuyenHan,TrangThai,MatKhauHash)
                        VALUES(@user,@employee,@role,@active,@hash)",
                        P("user", username), P("employee", employee), P("role", role), P("active", enabled), P("hash", hash));
                VanHanhBUS.Audit(cn,tx,"Cập nhật tài khoản",username,actor.User);
                return 0;
            });
        }

        internal static void Delete(string username)
        {
            Write((cn, tx) =>
            {
                var actor = SessionManager.Require(cn, tx, true);
                var row = Find(cn, tx, username);
                if (row == null) throw new InvalidOperationException("Tài khoản đã bị xóa.");
                if ((string)row["TenDangNhap"] == actor.User)
                    throw new InvalidOperationException("Không thể xóa tài khoản đang đăng nhập.");
                KeepAdmin(cn, tx, row);
                Execute(cn, tx, "DELETE dbo.TaiKhoan WHERE TenDangNhap=@user", P("user", username));
                VanHanhBUS.Audit(cn,tx,"Xóa tài khoản",username,actor.User);
                return 0;
            });
        }

        private static DataRow Find(SqlConnection cn, SqlTransaction tx, string username)
        {
            var rows = Table(cn, tx, "SELECT TenDangNhap,QuyenHan,TrangThai FROM dbo.TaiKhoan WHERE TenDangNhap=@user",
                P("user", username)).Rows;
            return rows.Count == 0 ? null : rows[0];
        }

        private static void KeepAdmin(SqlConnection cn, SqlTransaction tx, DataRow row)
        {
            if ((string)row["QuyenHan"] == "Admin" && (bool)row["TrangThai"] &&
                Convert.ToInt32(Scalar(cn, tx, "SELECT COUNT(*) FROM dbo.TaiKhoan WHERE QuyenHan='Admin' AND TrangThai=1")) <= 1)
                throw new InvalidOperationException("Hệ thống cần ít nhất một Admin đang hoạt động.");
        }
    }
}
