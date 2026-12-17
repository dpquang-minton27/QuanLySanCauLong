using System.Data;
using QuanLySanCauLong.Helpers;
using static QuanLySanCauLong.DAL.DatabaseHelper;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.BUS
{
    internal static class KhachHangBUS
    {
        internal static DataTable Activity() => Read(cn =>
        {
            SessionManager.Require(cn,null);
            return Table(cn,null,@"SELECT d.MaKH,COUNT(*) LuotDat,MAX(CASE WHEN d.TrangThai=N'HoanThanh' OR
                (d.TrangThai=N'DangSuDung' AND d.KetThucSuDung IS NOT NULL) THEN d.ThoiGianBatDau END) GanNhat,
                COALESCE(SUM(h.TongTien),0) TongTien FROM dbo.DatSan d
                LEFT JOIN dbo.HoaDon h ON h.MaDatSan=d.MaDatSan WHERE d.TrangThai<>N'DaHuy'
                GROUP BY d.MaKH");
        });

        internal static DataTable Search(string term)
        {
            var doc = DataSyncService.Snapshot(Entity.Customers);
            string filter = XPathHelper.ContainsText("MaKH", term) + " or " + XPathHelper.ContainsText("HoTen", term) +
                " or " + XPathHelper.ContainsPhone(term);
            return XmlHelper.ToTable(Entity.Customers, doc, XPathHelper.Rows(Entity.Customers, doc, filter));
        }

        internal static CommitResult Save(string previous, string code, string name, string phone, string address)
            => DataSyncService.Change(Entity.Customers, previous, new object[] { code.Trim().ToUpperInvariant(), name.Trim(), DAL.SqlConnectionSettings.Demonstration && string.IsNullOrWhiteSpace(phone) ? "0000000000" : phone.Trim(), address.Trim() });

        internal static CommitResult Delete(string code) => DataSyncService.Change(Entity.Customers, code, null);
    }
}
