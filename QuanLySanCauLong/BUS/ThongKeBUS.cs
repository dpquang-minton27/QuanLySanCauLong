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
    internal sealed class Dashboard
    {
        internal DataRow Metrics;
        internal DataTable Recent;
        internal DataTable Courts;
        internal DataTable Revenue;
        internal DataTable Visits;
        internal DataTable CourtRevenue;
        internal DataTable CourtBookings;
        internal DataTable PeakHours;
        internal DateTime Today;
        internal string Utilization;
    }

    internal static class ThongKeBUS
    {
        internal static Dashboard Home()
        {
            return Read(cn =>
            {
                SessionManager.Require(cn, null);
                DateTime now = (DateTime)Scalar(cn, null, "SELECT SYSDATETIME()");
                DateTime today = now.Date;
                DateTime month = new DateTime(today.Year, today.Month, 1);
                var metrics = Table(cn, null, @"SELECT
                  (SELECT COUNT(*) FROM dbo.SanCauLong) AS Total,
                  (SELECT COUNT(*) FROM dbo.KhachHang) AS Customers,
                  (SELECT COUNT(*) FROM dbo.DatSan WHERE TrangThai=N'DaHuy' AND ThoiGianBatDau>=@day AND ThoiGianBatDau<DATEADD(day,1,@day)) AS Cancelled,
                  (SELECT COUNT(*) FROM dbo.DatSan WHERE TrangThai=N'DaDat' AND ThoiGianBatDau>=SYSDATETIME()) AS Upcoming,
                  (SELECT TOP(1) MaSan FROM dbo.DatSan WHERE TrangThai=N'HoanThanh' GROUP BY MaSan ORDER BY COUNT(*) DESC,MaSan) AS TopCourt,
                  (SELECT TOP(1) DATEPART(hour,ThoiGianBatDau) FROM dbo.DatSan WHERE TrangThai=N'HoanThanh'
                     GROUP BY DATEPART(hour,ThoiGianBatDau) ORDER BY COUNT(*) DESC,DATEPART(hour,ThoiGianBatDau)) AS TopHour,
                  (SELECT COUNT(*) FROM dbo.SanCauLong WHERE TrangThai=N'HoatDong') AS Active,
                  (SELECT COUNT(*) FROM dbo.SanCauLong WHERE TrangThai=N'BaoTri') AS Maintenance,
                  (SELECT COUNT(DISTINCT MaSan) FROM dbo.DatSan WHERE TrangThai=N'DangSuDung' AND KetThucSuDung IS NULL) AS Occupied,
                  (SELECT COUNT(*) FROM dbo.DatSan WHERE ThoiGianBatDau>=@day AND ThoiGianBatDau<DATEADD(day,1,@day)
                       AND TrangThai<>N'DaHuy') AS Booked,
                  (SELECT COUNT(*) FROM dbo.DatSan WHERE TrangThai=N'DangSuDung' AND KetThucSuDung IS NOT NULL) AS Pending,
                  COALESCE((SELECT SUM(TongTien) FROM dbo.HoaDon WHERE NgayThanhToan>=@day AND NgayThanhToan<DATEADD(day,1,@day)),0) AS DayRevenue,
                  COALESCE((SELECT SUM(TongTien) FROM dbo.HoaDon WHERE NgayThanhToan>=DATEADD(day,-1,@day) AND NgayThanhToan<@day),0) AS PriorDayRevenue,
                  COALESCE((SELECT SUM(TongTien) FROM dbo.HoaDon WHERE NgayThanhToan>=@month AND NgayThanhToan<DATEADD(month,1,@month)),0) AS MonthRevenue",
                  P("day", today), P("month", month)).Rows[0];
                var courts = Table(cn, null, @"SELECT s.MaSan,s.TenSan,
                    COALESCE(g.DonGia,s.DonGia) DonGia, cur.MaDatSan, cur.Khach, cur.KetThuc, nxt.BatDau,
                    CASE WHEN s.TrangThai=N'BaoTri' THEN N'Bảo trì'
                         WHEN cur.TrangThai=N'DangSuDung' THEN N'Đang sử dụng'
                         WHEN cur.MaDatSan IS NOT NULL THEN N'Đã đặt' ELSE N'Còn trống' END AS TrangThai
                    FROM dbo.SanCauLong s
                    OUTER APPLY (SELECT TOP(1) d.MaDatSan,d.TrangThai,k.HoTen Khach,d.ThoiGianKetThuc KetThuc
                       FROM dbo.DatSan d JOIN dbo.KhachHang k ON k.MaKH=d.MaKH WHERE d.MaSan=s.MaSan AND
                       ((d.TrangThai=N'DangSuDung' AND d.KetThucSuDung IS NULL) OR
                        (d.TrangThai=N'DaDat' AND d.ThoiGianBatDau<=@now AND d.ThoiGianKetThuc>@now))
                       ORDER BY CASE WHEN d.TrangThai=N'DangSuDung' THEN 0 ELSE 1 END,d.ThoiGianBatDau) cur
                    OUTER APPLY (SELECT MIN(d.ThoiGianBatDau) BatDau FROM dbo.DatSan d
                       WHERE d.MaSan=s.MaSan AND d.TrangThai=N'DaDat' AND d.ThoiGianBatDau>@now) nxt
                    OUTER APPLY (SELECT TOP(1) p.DonGia FROM dbo.BangGiaSan p WHERE p.MaSan=s.MaSan AND p.ApDung=1
                       AND (p.Thu IS NULL OR p.Thu=DATEDIFF(day,CONVERT(date,'19000107'),@day)%7)
                       AND p.HieuLucTu<=@day AND (p.HieuLucDen IS NULL OR p.HieuLucDen>=@day)
                       AND p.TuGio<=CAST(@now AS time(0)) AND p.DenGio>CAST(@now AS time(0)) ORDER BY p.MaGia) g
                    ORDER BY s.MaSan",P("now",now),P("day",today));
                var recent = Table(cn,null,@"SELECT TOP (15) d.MaDatSan,k.HoTen AS TenKhach,s.TenSan,
                    d.ThoiGianBatDau,d.ThoiGianKetThuc,COALESCE(h.TongTien,price.Preview,
                    ROUND(DATEDIFF(minute,d.ThoiGianBatDau,d.ThoiGianKetThuc)*d.DonGiaApDung/60.0,0)) TongTien,d.TrangThai
                    FROM dbo.DatSan d JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan JOIN dbo.KhachHang k ON k.MaKH=d.MaKH
                    LEFT JOIN dbo.HoaDon h ON h.MaDatSan=d.MaDatSan
                    OUTER APPLY (SELECT ROUND(SUM(DATEDIFF(minute,BatDau,KetThuc)*DonGia)/60.0,0) Preview
                      FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=d.MaDatSan) price
                    WHERE d.ThoiGianBatDau<DATEADD(day,1,@day) ORDER BY d.ThoiGianBatDau DESC,d.MaDatSan DESC",P("day",today));
                var revenue = Table(cn, null, @"SELECT CAST(NgayThanhToan AS date) AS Ngay, SUM(TongTien) AS DoanhThu FROM dbo.HoaDon
                    WHERE NgayThanhToan>=DATEADD(day,-29,@day) AND NgayThanhToan<DATEADD(day,1,@day)
                    GROUP BY CAST(NgayThanhToan AS date)", P("day", today));
                var filled = new DataTable();
                filled.Columns.Add("Ky");
                filled.Columns.Add("DoanhThu", typeof(decimal));
                for (var date = today.AddDays(-29); date <= today; date = date.AddDays(1))
                {
                    var row = revenue.AsEnumerable().SingleOrDefault(item => item.Field<DateTime>("Ngay") == date);
                    filled.Rows.Add(date.ToString("dd/MM"), row == null ? 0m : (decimal)row["DoanhThu"]);
                }
                var visitRows = Table(cn,null,@"SELECT CAST(ThoiGianBatDau AS date) Ngay,COUNT(*) LuotDat
                    FROM dbo.DatSan WHERE ThoiGianBatDau>=DATEADD(day,-6,@day) AND ThoiGianBatDau<DATEADD(day,1,@day)
                    AND TrangThai<>N'DaHuy' GROUP BY CAST(ThoiGianBatDau AS date)
                    ORDER BY CAST(ThoiGianBatDau AS date)",P("day",today));
                var visits=new DataTable();
                visits.Columns.Add("Ky");
                visits.Columns.Add("LuotDat",typeof(int));
                for (var date=today.AddDays(-6);date<=today;date=date.AddDays(1))
                {
                    var row=visitRows.AsEnumerable().SingleOrDefault(item=>item.Field<DateTime>("Ngay")==date);
                    visits.Rows.Add(date.ToString("dd/MM"),row==null ? 0 : row.Field<int>("LuotDat"));
                }
                var courtRevenue=Table(cn,null,@"SELECT d.MaSan Ky,SUM(h.TongTien) DoanhThu FROM dbo.HoaDon h
                  JOIN dbo.DatSan d ON h.MaDatSan=d.MaDatSan WHERE h.NgayThanhToan>=DATEADD(day,-29,@day) AND h.NgayThanhToan<DATEADD(day,1,@day)
                  GROUP BY d.MaSan ORDER BY SUM(h.TongTien) DESC,d.MaSan",P("day",today));
                var courtBookings=Table(cn,null,@"SELECT MaSan Ky,COUNT(*) LuotDat FROM dbo.DatSan WHERE TrangThai=N'HoanThanh'
                  AND ThoiGianBatDau>=DATEADD(day,-29,@day) AND ThoiGianBatDau<DATEADD(day,1,@day)
                  GROUP BY MaSan ORDER BY COUNT(*) DESC,MaSan",P("day",today));
                var peakHours=Table(cn,null,@"SELECT RIGHT('0'+CONVERT(varchar(2),DATEPART(hour,ThoiGianBatDau)),2)+':00' Ky,COUNT(*) LuotDat
                  FROM dbo.DatSan WHERE TrangThai<>N'DaHuy' AND ThoiGianBatDau>=DATEADD(day,-29,@day) AND ThoiGianBatDau<DATEADD(day,1,@day)
                  GROUP BY DATEPART(hour,ThoiGianBatDau) ORDER BY DATEPART(hour,ThoiGianBatDau)",P("day",today));
                var hours=VanHanhBUS.Hours(cn,null,today);
                string utilization="Chưa đủ dữ liệu";
                if (!hours.Closed && Convert.ToInt32(metrics["Active"])>0)
                {
                    var occupied = Scalar(cn,null,@"SELECT COALESCE(SUM(DATEDIFF(minute,
                        CASE WHEN d.ThoiGianBatDau<@a THEN @a ELSE d.ThoiGianBatDau END,
                        CASE WHEN d.ThoiGianKetThuc>@b THEN @b ELSE d.ThoiGianKetThuc END)),0)
                        FROM dbo.DatSan d JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan
                        WHERE s.TrangThai=N'HoatDong' AND d.TrangThai<>N'DaHuy'
                        AND d.ThoiGianBatDau<@b AND d.ThoiGianKetThuc>@a",P("a",today+hours.Open),P("b",today+hours.Close));
                    utilization=(Convert.ToDecimal(occupied)/((decimal)(hours.Close-hours.Open).TotalMinutes*
                        Convert.ToInt32(metrics["Active"]))).ToString("P1",System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
                }
                return new Dashboard { Metrics=metrics,Courts=courts,Recent=recent,Revenue=filled,Visits=visits,Utilization=utilization,
                    CourtRevenue=courtRevenue,CourtBookings=courtBookings,PeakHours=peakHours,Today=today };
            });
        }

        internal static DataRow ReportContext(DateTime start,DateTime end,string court="") => Read(cn =>
        {
            SessionManager.Require(cn,null,true);
            return Table(cn,null,@"WITH Days(d) AS (
                SELECT CAST(@start AS date)
                UNION ALL SELECT DATEADD(day,1,d) FROM Days WHERE d<CAST(@end AS date)
            ), Hours AS (
                SELECT d, h.Mo,h.Dong FROM Days
                OUTER APPLY(SELECT TOP(1) k.Mo,k.Dong,k.Nghi FROM dbo.KhungGioHoatDong k
                    WHERE k.Ngay=d OR k.Thu=DATEDIFF(day,CONVERT(date,'19000107'),d)%7
                    ORDER BY CASE WHEN k.Ngay IS NOT NULL THEN 0 ELSE 1 END) h
                WHERE h.Nghi=0
            ), Span AS (
                SELECT DATEADD(minute,DATEDIFF(minute,CAST('00:00' AS time),Mo),CAST(d AS datetime2)) a,
                       DATEADD(minute,DATEDIFF(minute,CAST('00:00' AS time),Dong),CAST(d AS datetime2)) b FROM Hours
            )
            SELECT (SELECT SUM(DATEDIFF(minute,a,b)) FROM Span) *
                    (SELECT COUNT(*) FROM dbo.SanCauLong WHERE TrangThai=N'HoatDong' AND (@court='' OR MaSan=@court)) AvailableMinutes,
                   COALESCE((SELECT SUM(DATEDIFF(minute,CASE WHEN d.ThoiGianBatDau<a THEN a ELSE d.ThoiGianBatDau END,
                    CASE WHEN d.ThoiGianKetThuc>b THEN b ELSE d.ThoiGianKetThuc END))
                    FROM Span JOIN dbo.DatSan d ON d.ThoiGianBatDau<b AND d.ThoiGianKetThuc>a
                    JOIN dbo.SanCauLong s ON s.MaSan=d.MaSan WHERE d.TrangThai<>N'DaHuy' AND s.TrangThai=N'HoatDong' AND (@court='' OR d.MaSan=@court)),0) BookedMinutes,
                   (SELECT TOP(1) DATEPART(hour,ThoiGianBatDau) FROM dbo.DatSan WHERE TrangThai<>N'DaHuy'
                    AND ThoiGianBatDau>=@start AND ThoiGianBatDau<DATEADD(day,1,@end) AND (@court='' OR MaSan=@court)
                    GROUP BY DATEPART(hour,ThoiGianBatDau) ORDER BY COUNT(*) DESC,DATEPART(hour,ThoiGianBatDau)) PeakHour
            OPTION(MAXRECURSION 367);",P("start",start.Date),P("end",end.Date),P("court",court ?? "")).Rows[0];
        });

        internal static XmlDocument Report(DateTime start, DateTime end, string grouping, string court="")
        {
            if (start.Date > end.Date || (end.Date - start.Date).TotalDays > 366)
                throw new InvalidOperationException("Chọn khoảng từ 1 đến 367 ngày.");
            if (grouping != "Ngày" && grouping != "Tháng" && grouping != "Sân")
                throw new InvalidOperationException("Kiểu phân nhóm không hợp lệ.");
            return Read(cn =>
            {
                SessionManager.Require(cn, null, true);
                string period = Group(grouping, "d.ThoiGianBatDau");
                string payment = Group(grouping, "h.NgayThanhToan");
                string sql = @"WITH Events AS (
                  SELECT " + period + @" AS Ky,
                    CASE WHEN d.TrangThai<>N'DaHuy' THEN 1 ELSE 0 END AS LuotDat,
                    CASE WHEN d.TrangThai=N'DaHuy' THEN 1 ELSE 0 END AS LuotHuy,
                    0 AS SoHoaDon, CAST(0 AS decimal(18,0)) AS DoanhThu
                  FROM dbo.DatSan d WHERE d.ThoiGianBatDau>=@start AND d.ThoiGianBatDau<@end AND (@court='' OR d.MaSan=@court)
                  UNION ALL
                  SELECT " + payment + @", 0,0,1,h.TongTien
                  FROM dbo.HoaDon h JOIN dbo.DatSan d ON h.MaDatSan=d.MaDatSan
                  WHERE h.NgayThanhToan>=@start AND h.NgayThanhToan<@end AND (@court='' OR d.MaSan=@court)
                )
                SELECT Ky,SUM(LuotDat) AS LuotDat,SUM(LuotHuy) AS LuotHuy,SUM(SoHoaDon) AS SoHoaDon,SUM(DoanhThu) AS DoanhThu
                FROM Events GROUP BY Ky ORDER BY Ky";
                return XmlHelper.FromTable(Entity.Revenue, Table(cn, null, sql, P("start", start.Date), P("end", end.Date.AddDays(1)), P("court",court ?? "")));
            });
        }

        private static string Group(string grouping, string date)
        {
            if (grouping == "Sân") return "d.MaSan";
            if (grouping == "Tháng") return "CONVERT(varchar(7)," + date + ",126)";
            return "CONVERT(varchar(10)," + date + ",23)";
        }

        internal static string Export(XmlDocument doc)
        {
            Read(cn => SessionManager.Require(cn, null, true));
            XsdValidator.Validate(Entity.Revenue, doc);
            string path = Path.Combine(XmlHelper.DataWorkDir, "Data", "BaoCaoDoanhThu_" + Guid.NewGuid().ToString("N") + ".xml");
            XmlHelper.Save(doc, path);
            return path;
        }
    }
}
