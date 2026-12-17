using System.Data;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.BUS
{
    internal static class SanCauLongBUS
    {
        internal static DataTable Search(string term, string status, decimal? minimum, decimal? maximum)
        {
            var doc = DataSyncService.Snapshot(Entity.Courts);
            var filter = "(" + XPathHelper.ContainsText("MaSan", term) + " or " + XPathHelper.ContainsText("TenSan", term) + ")";
            if (status != "") filter += " and TrangThai=" + XPathHelper.Literal(status);
            if (minimum.HasValue) filter += " and number(DonGia)>=" + XmlHelper.Format(minimum.Value);
            if (maximum.HasValue) filter += " and number(DonGia)<=" + XmlHelper.Format(maximum.Value);
            return XmlHelper.ToTable(Entity.Courts, doc, XPathHelper.Rows(Entity.Courts, doc, filter));
        }

        internal static CommitResult Save(string previous, string code, string name, decimal price, string status)
            => DataSyncService.Change(Entity.Courts, previous, new object[] { code.Trim().ToUpperInvariant(), name.Trim(), price, status });

        internal static CommitResult Delete(string code) => DataSyncService.Change(Entity.Courts, code, null);
    }
}
