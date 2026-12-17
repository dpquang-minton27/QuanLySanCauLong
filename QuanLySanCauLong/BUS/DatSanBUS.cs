using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Xml;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.BUS
{
    internal static class DatSanBUS
    {
        internal static DataTable Search(DateTime? date = null, string court = "", string customer = "", string status = "", string id = "")
        {
            var doc = DataSyncService.Snapshot(Entity.Bookings);
            var filters = new List<string>();
            if (date.HasValue) filters.Add("starts-with(ThoiGianBatDau," + XPathHelper.Literal(XPathHelper.Day(date.Value)) + ")");
            if (court != "") filters.Add("MaSan=" + XPathHelper.Literal(court));
            if (customer != "") filters.Add("MaKH=" + XPathHelper.Literal(customer));
            if (status != "") filters.Add("TrangThai=" + XPathHelper.Literal(status));
            if (id != "") filters.Add("MaDatSan=" + XPathHelper.Literal(id));
            return XmlHelper.ToTable(Entity.Bookings, doc, XPathHelper.Rows(Entity.Bookings, doc, string.Join(" and ", filters)));
        }

        internal static DataTable WithDisplayDetails(DataTable data) => Read(cn =>
        {
            SessionManager.Require(cn,null);
            foreach (string name in new[]{"TenKhach","TenSan","TenNhanVien","TrangThaiHienThi"}) data.Columns.Add(name);
            data.Columns.Add("TongTien",typeof(decimal));
            if(data.Rows.Count==0) return data;
            var lookup=Table(cn,null,@"SELECT d.MaDatSan,k.HoTen TenKhach,s.TenSan,n.HoTen TenNhanVien,
                CASE WHEN d.TrangThai=N'DangSuDung' AND d.KetThucSuDung IS NOT NULL THEN N'Chờ thanh toán'
                    ELSE d.TrangThai END TrangThaiHienThi,
                CAST(COALESCE(h.TongTien,p.TongTien,ROUND(DATEDIFF(minute,d.ThoiGianBatDau,d.ThoiGianKetThuc)*d.DonGiaApDung/60.0,0)) AS decimal(18,0)) TongTien
                FROM @keys.nodes('/ids/id') requested(KeyNode)
                JOIN dbo.DatSan d ON d.MaDatSan=requested.KeyNode.value('(text())[1]','varchar(10)')
                JOIN dbo.KhachHang k ON k.MaKH=d.MaKH JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan
                JOIN dbo.NhanVien n ON n.MaNV=d.MaNV LEFT JOIN dbo.HoaDon h ON h.MaDatSan=d.MaDatSan
                OUTER APPLY (SELECT ROUND(SUM(DATEDIFF(minute,BatDau,KetThuc)*DonGia)/60.0,0) TongTien
                    FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=d.MaDatSan) p",
                Ids(data.AsEnumerable().Select(row=>row.Field<string>("MaDatSan"))))
                .AsEnumerable().ToDictionary(row=>row.Field<string>("MaDatSan"),StringComparer.OrdinalIgnoreCase);
            foreach(DataRow row in data.Rows)
            {
                DataRow found;
                if(!lookup.TryGetValue((string)row["MaDatSan"],out found)) continue;
                foreach(string field in new[]{"TenKhach","TenSan","TenNhanVien","TrangThaiHienThi","TongTien"}) row[field]=found[field];
            }
            return data;
        });

        internal static DateTime ServerNow() => Read(cn =>
        {
            SessionManager.Require(cn,null);
            return Clock(cn);
        });

        private static DateTime Clock(SqlConnection cn) => (DateTime)Scalar(cn,null,"SELECT SYSDATETIME()");

        internal static DataTable Timeline(DateTime day) => Read(cn =>
        {
            SessionManager.Require(cn,null);
            return Table(cn,null,@"SELECT d.MaDatSan,d.MaSan,k.HoTen TenKhach,d.ThoiGianBatDau,d.ThoiGianKetThuc,
                d.TrangThai,d.KetThucSuDung,COALESCE(h.TongTien,p.TongTien,ROUND(
                DATEDIFF(minute,d.ThoiGianBatDau,d.ThoiGianKetThuc)*d.DonGiaApDung/60.0,0)) TongTien
                FROM dbo.DatSan d JOIN dbo.KhachHang k ON k.MaKH=d.MaKH
                LEFT JOIN dbo.HoaDon h ON h.MaDatSan=d.MaDatSan
                OUTER APPLY(SELECT ROUND(SUM(DATEDIFF(minute,BatDau,KetThuc)*DonGia)/60.0,0) TongTien
                    FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=d.MaDatSan) p
                WHERE d.ThoiGianBatDau>=@day AND d.ThoiGianBatDau<DATEADD(day,1,@day)
                ORDER BY d.MaSan,d.ThoiGianBatDau,d.MaDatSan",P("day",day.Date));
        });

        internal static DataTable Available(DateTime start, DateTime end, string except)
        {
            return Read(cn =>
            {
                SessionManager.Require(cn, null);
                var hours = VanHanhBUS.Hours(cn,null,start);
                var now = Clock(cn);
                BookingRules.ValidateInterval(start,end,now,true,hours);
                end = BookingRules.BillableEnd(start,end,hours);
                return Table(cn, null, @"SELECT s.MaSan,s.TenSan,s.DonGia FROM dbo.SanCauLong s
                    WHERE s.TrangThai=N'HoatDong' AND NOT EXISTS (
                      SELECT 1 FROM dbo.DatSan d WHERE d.MaSan=s.MaSan AND d.TrangThai<>N'DaHuy'
                      AND d.MaDatSan<>@except AND @start<d.ThoiGianKetThuc AND @end>d.ThoiGianBatDau)
                    ORDER BY s.MaSan", P("except", except ?? ""), P("start", start), P("end", end));
            });
        }

        internal static CommitResult Save(BookingDraft draft)
        {
            string id = Write((cn, tx) =>
            {
                var session = SessionManager.Require(cn, tx);
                DateTime now = (DateTime)Scalar(cn, tx, "SELECT SYSDATETIME()");
                var prior = draft.Id == null ? null : Get(cn, tx, draft.Id);
                if (prior != null && ((string)prior["TrangThai"] != "DaDat" || HasInvoice(cn, tx, draft.Id)))
                    throw new InvalidOperationException("Chỉ sửa lịch đang ở trạng thái Đã đặt và chưa thanh toán.");
                bool rescheduled = prior == null || draft.Start != (DateTime)prior["ThoiGianBatDau"] ||
                    draft.End != (DateTime)prior["ThoiGianKetThuc"] || draft.Court != (string)prior["MaSan"];
                if (rescheduled)
                {
                    var hours = VanHanhBUS.Hours(cn,tx,draft.Start);
                    BookingRules.ValidateInterval(draft.Start,draft.End,now,true,hours);
                    draft.End = BookingRules.BillableEnd(draft.Start,draft.End,hours);
                }

                var courts = Table(cn, tx, "SELECT DonGia,TrangThai FROM dbo.SanCauLong WHERE MaSan=@court", P("court", draft.Court));
                if (courts.Rows.Count != 1 || (string)courts.Rows[0]["TrangThai"] != "HoatDong")
                    throw new InvalidOperationException("Sân không tồn tại hoặc đang bảo trì.");
                var rate = rescheduled ? (decimal)courts.Rows[0]["DonGia"] : (decimal)prior["DonGiaApDung"];
                var segments = rescheduled ? VanHanhBUS.Quote(cn,tx,draft.Court,draft.Start,draft.End,rate) : null;
                if (segments != null) RequirePayableTotal(segments);
                var key = draft.Id ?? NextCode(cn, tx, false);
                var employee = prior == null ? session.Employee : (string)prior["MaNV"];

                var xml = XmlHelper.Create(Entity.Bookings);
                var row = XmlHelper.Element(xml, Entity.Bookings, key, draft.Court, draft.Customer, employee,
                    draft.Start, draft.End, rate, "DaDat");
                xml.DocumentElement.AppendChild(row);
                XsdValidator.Validate(Entity.Bookings, xml);

                // Kiểm tra trên SQL sau khi giữ khóa ghi chung, dùng khoảng nửa mở [bắt đầu, kết thúc).
                if (Scalar(cn, tx, @"SELECT TOP (1) MaDatSan FROM dbo.DatSan WITH (UPDLOCK,HOLDLOCK)
                    WHERE MaSan=@court AND TrangThai<>N'DaHuy' AND MaDatSan<>@id
                    AND @start<ThoiGianKetThuc AND @end>ThoiGianBatDau",
                    P("court", row["MaSan"].InnerText), P("id", key), P("start", draft.Start), P("end", draft.End)) != null)
                    throw new InvalidOperationException("Khung giờ bị trùng với một phiếu khác trên cùng sân.");

                var parameters = new[] { P("id", row["MaDatSan"].InnerText), P("court", row["MaSan"].InnerText),
                    P("customer", row["MaKH"].InnerText), P("employee", row["MaNV"].InnerText),
                    P("start", XmlConvert.ToDateTime(row["ThoiGianBatDau"].InnerText, XmlDateTimeSerializationMode.Unspecified)),
                    P("end", XmlConvert.ToDateTime(row["ThoiGianKetThuc"].InnerText, XmlDateTimeSerializationMode.Unspecified)),
                    P("rate", XmlConvert.ToDecimal(row["DonGiaApDung"].InnerText)) };
                if (prior == null)
                    Execute(cn, tx, @"INSERT dbo.DatSan(MaDatSan,MaSan,MaKH,MaNV,ThoiGianBatDau,ThoiGianKetThuc,DonGiaApDung)
                        VALUES(@id,@court,@customer,@employee,@start,@end,@rate)", parameters);
                else
                    Execute(cn, tx, @"UPDATE dbo.DatSan SET MaSan=@court,MaKH=@customer,ThoiGianBatDau=@start,
                        ThoiGianKetThuc=@end,DonGiaApDung=@rate WHERE MaDatSan=@id", parameters);
                if (segments != null)
                {
                    Execute(cn,tx,"DELETE dbo.ChiTietGiaDatSan WHERE MaDatSan=@id",P("id",key));
                    foreach (var segment in segments)
                        Execute(cn,tx,@"INSERT dbo.ChiTietGiaDatSan(MaDatSan,BatDau,KetThuc,DonGia,MaGia)
                            VALUES(@id,@a,@b,@rate,@code)",P("id",key),P("a",segment.Start),P("b",segment.End),
                            P("rate",segment.Rate),P("code",segment.Code));
                }
                VanHanhBUS.Audit(cn,tx,prior == null ? "Đặt sân" : "Sửa lịch",key,session.User);
                return key;
            });
            return DataSyncService.Refresh(Entity.Bookings, id);
        }

        internal static CommitResult Transition(string id, bool cancel)
        {
            Write((cn, tx) =>
            {
                var actor = SessionManager.Require(cn, tx);
                var row = Get(cn, tx, id);
                if ((string)row["TrangThai"] != "DaDat" || HasInvoice(cn, tx, id))
                    throw new InvalidOperationException("Chỉ được hủy hoặc nhận sân đối với lịch Đã đặt chưa thanh toán.");
                if (!cancel)
                {
                    var now = (DateTime)Scalar(cn, tx, "SELECT SYSDATETIME()");
                    BookingRules.ValidateCheckIn((DateTime)row["ThoiGianBatDau"],(DateTime)row["ThoiGianKetThuc"],now);
                    if (Scalar(cn,tx,"SELECT 1 FROM dbo.SanCauLong WHERE MaSan=@court AND TrangThai=N'HoatDong'",
                        P("court",row["MaSan"]))==null)
                        throw new InvalidOperationException("Sân đang bảo trì.");
                    if (Scalar(cn,tx,@"SELECT TOP (1) 1 FROM dbo.DatSan
                        WHERE MaSan=@court AND TrangThai=N'DangSuDung' AND KetThucSuDung IS NULL",
                        P("court",row["MaSan"])) != null)
                        throw new InvalidOperationException("Sân còn một lượt sử dụng chưa kết thúc.");
                }
                Execute(cn, tx, "UPDATE dbo.DatSan SET TrangThai=@state WHERE MaDatSan=@id",
                    P("state", cancel ? "DaHuy" : "DangSuDung"), P("id", id));
                VanHanhBUS.Audit(cn,tx,cancel ? "Hủy lịch" : "Nhận sân",id,actor.User);
                return 0;
            });
            return DataSyncService.Refresh(Entity.Bookings, id);
        }

        internal static CommitResult Finish(string id)
        {
            Write((cn,tx) =>
            {
                var actor = SessionManager.Require(cn,tx);
                if (Execute(cn,tx,@"UPDATE dbo.DatSan SET KetThucSuDung=SYSDATETIME()
                    WHERE MaDatSan=@id AND TrangThai=N'DangSuDung' AND KetThucSuDung IS NULL",P("id",id)) != 1)
                    throw new InvalidOperationException("Chỉ xác nhận kết thúc một lần sau khi nhận sân.");
                VanHanhBUS.Audit(cn,tx,"Kết thúc sử dụng",id,actor.User);
                return 0;
            });
            return DataSyncService.Refresh(Entity.Bookings,id);
        }

        internal static decimal Preview(string id, string court, DateTime start, DateTime end) => Read(cn =>
        {
            SessionManager.Require(cn,null);
            if (id != null)
            {
                var old = Get(cn,null,id);
                if ((string)old["MaSan"] == court && (DateTime)old["ThoiGianBatDau"] == start &&
                    (DateTime)old["ThoiGianKetThuc"] == end)
                    return VanHanhBUS.Total(cn,null,id,start,end,(decimal)old["DonGiaApDung"]);
            }
            var hours = VanHanhBUS.Hours(cn,null,start);
            BookingRules.ValidateInterval(start,end,DateTime.MinValue,false,hours);
            end = BookingRules.BillableEnd(start,end,hours);
            var rate = Convert.ToDecimal(Scalar(cn,null,"SELECT DonGia FROM dbo.SanCauLong WHERE MaSan=@id",P("id",court)));
            return RequirePayableTotal(VanHanhBUS.Quote(cn,null,court,start,end,rate));
        });

        internal static DataTable PreviewDetails(string id,string court,DateTime start,DateTime end)
        {
            return Read(cn =>
            {
                SessionManager.Require(cn,null);
                if (id!=null)
                {
                    var old=Get(cn,null,id);
                    if ((string)old["MaSan"]==court && start==(DateTime)old["ThoiGianBatDau"] &&
                        end==(DateTime)old["ThoiGianKetThuc"])
                        return Table(cn,null,@"SELECT BatDau AS ThoiGianBatDau,KetThuc AS ThoiGianKetThuc,DonGia AS DonGiaApDung,
                            DATEDIFF(minute,BatDau,KetThuc)*DonGia/60.0 AS TongTien FROM dbo.ChiTietGiaDatSan
                            WHERE MaDatSan=@id ORDER BY BatDau",P("id",id));
                }
                var hours=VanHanhBUS.Hours(cn,null,start);
                BookingRules.ValidateInterval(start,end,DateTime.MinValue,false,hours);
                end=BookingRules.BillableEnd(start,end,hours);
                var raw=Scalar(cn,null,"SELECT DonGia FROM dbo.SanCauLong WHERE MaSan=@id AND TrangThai=N'HoatDong'",P("id",court));
                if (raw==null) throw new InvalidOperationException("Sân không tồn tại hoặc đang bảo trì.");
                var items=VanHanhBUS.Quote(cn,null,court,start,end,Convert.ToDecimal(raw));
                var table=new DataTable();
                table.Columns.Add("ThoiGianBatDau",typeof(DateTime));
                table.Columns.Add("ThoiGianKetThuc",typeof(DateTime));
                table.Columns.Add("DonGiaApDung",typeof(decimal));
                table.Columns.Add("TongTien",typeof(decimal));
                foreach (var item in items)
                    table.Rows.Add(item.Start,item.End,item.Rate,BookingRules.Hours(item.Start,item.End)*item.Rate);
                return table;
            });
        }

        internal static DataTable PriceDetails(string id) => Read(cn =>
        {
            SessionManager.Require(cn,null);
            return Table(cn,null,@"SELECT BatDau AS ThoiGianBatDau,KetThuc AS ThoiGianKetThuc,DonGia AS DonGiaApDung,MaGia
                FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=@id ORDER BY BatDau",P("id",id));
        });

        internal static decimal RequirePayableTotal(IEnumerable<PriceSegment> segments)
        {
            decimal weightedMinutes = System.Linq.Enumerable.Sum(segments,
                segment => (segment.End - segment.Start).Ticks / (decimal)TimeSpan.TicksPerMinute * segment.Rate);
            decimal result = decimal.Round(weightedMinutes / 60m,0,MidpointRounding.AwayFromZero);
            if (result < 1m)
                throw new InvalidOperationException("Tổng tiền sau làm tròn phải từ 1 VND. Kiểm tra giá hoặc thời lượng.");
            return result;
        }

        internal static DataRow Get(SqlConnection cn, SqlTransaction tx, string id)
        {
            var rows = Table(cn, tx, "SELECT * FROM dbo.DatSan WHERE MaDatSan=@id", P("id", id)).Rows;
            if (rows.Count != 1) throw new InvalidOperationException("Không tìm thấy phiếu đặt sân.");
            return rows[0];
        }

        internal static bool HasInvoice(SqlConnection cn, SqlTransaction tx, string id)
            => Scalar(cn, tx, "SELECT MaHD FROM dbo.HoaDon WHERE MaDatSan=@id", P("id", id)) != null;

        internal static string NextCode(SqlConnection cn, SqlTransaction tx, bool invoice)
        {
            while (true)
            {
                var number = (int)Scalar(cn, tx, invoice ? "SELECT NEXT VALUE FOR dbo.SeqHoaDon" : "SELECT NEXT VALUE FOR dbo.SeqDatSan");
                var code = (invoice ? "HD" : "DS") + number.ToString("D8",CultureInfo.InvariantCulture);
                if(Scalar(cn,tx,invoice ? "SELECT 1 FROM dbo.HoaDon WHERE MaHD=@id" :
                    "SELECT 1 FROM dbo.DatSan WHERE MaDatSan=@id",P("id",code))==null) return code;
            }
        }
    }
}
