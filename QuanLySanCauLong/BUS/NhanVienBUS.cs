using System.Data;
using QuanLySanCauLong.Helpers;
using static QuanLySanCauLong.DAL.DatabaseHelper;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.BUS
{
    internal static class NhanVienBUS
    {
        internal static DataTable AccountStates() => Read(cn =>
        {
            SessionManager.Require(cn,null,true);
            return Table(cn,null,@"SELECT n.MaNV,t.QuyenHan,
                CASE WHEN t.TrangThai=1 THEN N'Hoạt động' WHEN t.TrangThai=0 THEN N'Đã khóa' ELSE N'Chưa có' END TaiKhoan
                FROM dbo.NhanVien n LEFT JOIN dbo.TaiKhoan t ON t.MaNV=n.MaNV");
        });

        internal static DataTable Search(string term)
        {
            var doc = DataSyncService.Snapshot(Entity.Employees);
            string filter = XPathHelper.ContainsText("MaNV", term) + " or " + XPathHelper.ContainsText("HoTen", term) +
                " or " + XPathHelper.ContainsPhone(term);
            return XmlHelper.ToTable(Entity.Employees, doc, XPathHelper.Rows(Entity.Employees, doc, filter));
        }

        internal static CommitResult Save(string previous, string code, string name, string phone, string title)
            => DataSyncService.Change(Entity.Employees, previous, new object[] { code.Trim().ToUpperInvariant(), name.Trim(), DAL.SqlConnectionSettings.Demonstration && string.IsNullOrWhiteSpace(phone) ? "0000000000" : phone.Trim(), title.Trim() });

        internal static CommitResult Delete(string code) => DataSyncService.Change(Entity.Employees, code, null);
    }
}
