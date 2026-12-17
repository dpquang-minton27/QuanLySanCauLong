using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Xml;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.BUS
{
    internal static class HoaDonBUS
    {
        private static XmlNodeList Find(XmlDocument doc,string term)
            => XPathHelper.Rows(Entity.Invoices,doc,XPathHelper.ContainsText("MaHD",term)+
                " or "+XPathHelper.ContainsText("MaDatSan",term));

        internal static DataTable Search(string term)
        {
            var doc=DataSyncService.Snapshot(Entity.Invoices);
            return XmlHelper.ToTable(Entity.Invoices,doc,Find(doc,term));
        }

        internal static DataTable SearchDisplay(string term)
        {
            var doc=DataSyncService.Snapshot(Entity.Invoices);
            var all=WithDisplayDetails(XmlHelper.ToTable(Entity.Invoices,doc));
            var matches=new System.Collections.Generic.HashSet<string>(Find(doc,term).Cast<XmlNode>()
                .Select(node=>node["MaHD"].InnerText),StringComparer.Ordinal);
            foreach(DataRow row in all.Rows.Cast<DataRow>().ToArray())
                if(!matches.Contains((string)row["MaHD"]) &&
                    Convert.ToString(row["TenKhach"]).IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0 &&
                    Convert.ToString(row["TenSan"]).IndexOf(term,StringComparison.CurrentCultureIgnoreCase)<0)
                    all.Rows.Remove(row);
            return all;
        }

        internal static DataTable WithDisplayDetails(DataTable data) => Read(cn=>
        {
            SessionManager.Require(cn,null);
            data.Columns.Add("TenKhach");
            data.Columns.Add("TenSan");
            data.Columns.Add("TenNhanVien");
            if(data.Rows.Count==0) return data;
            var details=Table(cn,null,@"SELECT h.MaHD,k.HoTen TenKhach,s.TenSan,n.HoTen TenNhanVien
                FROM @keys.nodes('/ids/id') requested(KeyNode)
                JOIN dbo.HoaDon h ON h.MaHD=requested.KeyNode.value('(text())[1]','varchar(10)')
                JOIN dbo.DatSan d ON d.MaDatSan=h.MaDatSan JOIN dbo.KhachHang k ON k.MaKH=d.MaKH
                JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan JOIN dbo.NhanVien n ON n.MaNV=d.MaNV",
                Ids(data.AsEnumerable().Select(row=>row.Field<string>("MaHD"))))
                .AsEnumerable().ToDictionary(row=>row.Field<string>("MaHD"),StringComparer.OrdinalIgnoreCase);
            foreach(DataRow row in data.Rows)
            {
                DataRow found;
                if(!details.TryGetValue((string)row["MaHD"],out found)) continue;
                foreach(string field in new[]{"TenKhach","TenSan","TenNhanVien"}) row[field]=found[field];
            }
            return data;
        });

        internal static DataTable Payable()
        {
            return Read(cn =>
            {
                SessionManager.Require(cn, null);
                return Table(cn, null, @"SELECT d.MaDatSan,k.HoTen AS TenKhach,s.TenSan,d.ThoiGianBatDau,d.ThoiGianKetThuc,
                    d.DonGiaApDung,CASE WHEN d.KetThucSuDung IS NULL THEN N'Đang sử dụng' ELSE N'Chờ thanh toán' END TrangThai,CAST(DATEDIFF(minute,d.ThoiGianBatDau,d.ThoiGianKetThuc)/60.0 AS decimal(8,2)) AS SoGio,
                    CAST(ROUND(COALESCE((SELECT SUM(DATEDIFF(minute,g.BatDau,g.KetThuc)*g.DonGia)/60.0 FROM dbo.ChiTietGiaDatSan g WHERE g.MaDatSan=d.MaDatSan),DATEDIFF(minute,d.ThoiGianBatDau,d.ThoiGianKetThuc)*d.DonGiaApDung/60.0),0) AS decimal(18,0)) AS TongTien
                    FROM dbo.DatSan d JOIN dbo.KhachHang k ON k.MaKH=d.MaKH JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan
                    WHERE d.TrangThai=N'DangSuDung' AND NOT EXISTS (SELECT 1 FROM dbo.HoaDon h WHERE h.MaDatSan=d.MaDatSan)
                    ORDER BY d.ThoiGianBatDau DESC");
            });
        }

        internal static CommitResult Pay(string booking)
        {
            string id = Write((cn, tx) =>
            {
                var actor = SessionManager.Require(cn, tx);
                var row = DatSanBUS.Get(cn, tx, booking);
                if (DatSanBUS.HasInvoice(cn, tx, booking)) throw new InvalidOperationException("Phiếu đã được thanh toán.");
                if ((string)row["TrangThai"] != "DangSuDung" || row.IsNull("KetThucSuDung"))
                    throw new InvalidOperationException("Cần xác nhận kết thúc sử dụng sân trước khi thanh toán.");
                decimal total = VanHanhBUS.Total(cn,tx,booking,(DateTime)row["ThoiGianBatDau"], (DateTime)row["ThoiGianKetThuc"], (decimal)row["DonGiaApDung"]);
                string code = DatSanBUS.NextCode(cn, tx, true);
                var rawTime = (DateTime)Scalar(cn, tx, "SELECT SYSDATETIME()");
                var now = new DateTime(rawTime.Ticks - rawTime.Ticks % TimeSpan.TicksPerSecond);
                var finished=(DateTime)row["KetThucSuDung"];
                if (now<finished) now=finished;
                var xml = XmlHelper.Create(Entity.Invoices);
                var node = XmlHelper.Element(xml, Entity.Invoices, code, booking, now, total);
                xml.DocumentElement.AppendChild(node);
                XsdValidator.Validate(Entity.Invoices, xml);

                Execute(cn, tx, @"INSERT dbo.HoaDon(MaHD,MaDatSan,NgayThanhToan,TongTien) VALUES(@id,@booking,@when,@total);
                    UPDATE dbo.DatSan SET TrangThai=N'HoanThanh' WHERE MaDatSan=@booking",
                    P("id", node["MaHD"].InnerText), P("booking", node["MaDatSan"].InnerText),
                    P("when", XmlConvert.ToDateTime(node["NgayThanhToan"].InnerText, XmlDateTimeSerializationMode.Unspecified)),
                    P("total", XmlConvert.ToDecimal(node["TongTien"].InnerText)));
                VanHanhBUS.Audit(cn,tx,"Thanh toán",booking,actor.User);
                return code;
            });
            var invoice = DataSyncService.Refresh(Entity.Invoices, id);
            var reservation = DataSyncService.Refresh(Entity.Bookings, id);
            return new CommitResult(id, invoice.Warning ?? reservation.Warning);
        }

        internal static XmlDocument Detail(string id) => Read(cn =>
        {
            SessionManager.Require(cn, null);
            var table = Table(cn, null, Entity.InvoiceDetail.Query, P("id", id));
            if (table.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy hóa đơn.");
            return XmlHelper.FromTable(Entity.InvoiceDetail, table);
        });

        internal static string ExportDetail(string id)
        {
            var doc = Detail(id);
            var path = Path.Combine(XmlHelper.DataWorkDir, "Data", id + "_" + Guid.NewGuid().ToString("N") + ".xml");
            XmlHelper.Save(doc, path);
            return path;
        }
    }
}
