using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.VisualBasic.FileIO;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.BUS
{
    internal static class NhapDuLieuBUS
    {
        internal static readonly Entity[] Entities = {Entity.Courts,Entity.Customers,Entity.Employees,Entity.Prices,Entity.Bookings,Entity.Invoices};

        internal static DataTable ReadFile(string path, Entity entity)
        {
            if (new FileInfo(path).Length > 8*1024*1024) throw new InvalidOperationException("Tệp tối đa 8 MiB.");
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".xml":
                    var xml = XmlHelper.Read(File.ReadAllText(path));
                    XsdValidator.Validate(entity,xml);
                    return XmlHelper.ToTable(entity,xml);
                case ".csv":
                    using (var parser = new TextFieldParser(path,System.Text.Encoding.UTF8,true))
                    {
                        parser.SetDelimiters(",");
                        parser.HasFieldsEnclosedInQuotes = true;
                        var rows = new List<string[]>();
                        while (!parser.EndOfData)
                        {
                            if (rows.Count >= 5001) throw new InvalidOperationException("Tối đa 5.000 dòng mỗi lô.");
                            rows.Add(parser.ReadFields());
                        }
                        return MakeTable(rows);
                    }
                case ".xlsx": return ReadExcel(path);
                default: throw new InvalidOperationException("Chọn tệp .xlsx, .csv hoặc .xml.");
            }
        }

        private static DataTable MakeTable(List<string[]> rows)
        {
            if(rows.Count == 0) throw new InvalidOperationException("Tệp thiếu dòng tiêu đề.");
            var table = new DataTable();
            foreach(string col in rows[0])
            {
                if (string.IsNullOrWhiteSpace(col)) throw new InvalidOperationException("Có cột thiếu tiêu đề.");
                table.Columns.Add(col.Trim());
            }
            foreach(var row in rows.Skip(1))
            {
                if (row.All(string.IsNullOrWhiteSpace)) continue;
                if (row.Length!=table.Columns.Count) throw new InvalidOperationException("Số ô khác số tiêu đề.");
                table.Rows.Add(row.Cast<object>().ToArray());
            }
            return table;
        }

        private static XmlDocument ExcelPart(ZipArchive zip, string path, bool required)
        {
            var entry = zip.GetEntry(path);
            if(entry == null && !required) return null;
            if(entry == null || entry.Length > 12*1024*1024) throw new InvalidOperationException("Thành phần Excel thiếu hoặc quá lớn.");
            using(var stream=entry.Open())
            using(var reader=XmlReader.Create(stream,XmlHelper.SafeReader()))
            {
                var xml=new XmlDocument { XmlResolver=null };
                xml.Load(reader);
                return xml;
            }
        }

        private static DataTable ReadExcel(string path)
        {
            using(var stream=File.OpenRead(path))
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
            {
                var book=ExcelPart(zip,"xl/workbook.xml",true);
                var relation=ExcelPart(zip,"xl/_rels/workbook.xml.rels",true);
                var first=book.SelectSingleNode("/*/*[local-name()='sheets']/*[local-name()='sheet']") as XmlElement;
                if (first==null) throw new InvalidOperationException("Excel không có trang tính.");
                string id=first.GetAttribute("id","http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                var link=relation.SelectNodes("/*/*").Cast<XmlElement>().SingleOrDefault(node=>node.GetAttribute("Id")==id);
                string target=link?.GetAttribute("Target");
                if (string.IsNullOrEmpty(target) || link.GetAttribute("TargetMode")=="External")
                    throw new InvalidOperationException("Trang tính Excel không hợp lệ.");
                var page=ExcelPart(zip,target.StartsWith("/") ? target.TrimStart('/') : "xl/"+target,true);
                var strings=ExcelPart(zip,"xl/sharedStrings.xml",false);
                var shared=strings==null ? Array.Empty<string>() :
                    strings.SelectNodes("/*/*[local-name()='si']").Cast<XmlElement>().Select(n=>n.InnerText).ToArray();
                var rows=new List<string[]>();
                int width=0;
                foreach(XmlElement r in page.SelectNodes("/*/*[local-name()='sheetData']/*[local-name()='row']"))
                {
                    if(rows.Count>=5001) throw new InvalidOperationException("Tối đa 5.000 dòng mỗi lô.");
                    var slots=new SortedDictionary<int,string>();
                    foreach(XmlElement cell in r.SelectNodes("*[local-name()='c']"))
                    {
                        if(cell.SelectSingleNode("*[local-name()='f']")!=null)
                            throw new InvalidOperationException("Chuyển công thức Excel thành giá trị trước khi nhập.");
                        int col=0;
                        foreach(char ch in cell.GetAttribute("r").TakeWhile(c=>c>='A'&&c<='Z'))
                            col=checked(col*26+ch-'A'+1);
                        string value=cell.SelectSingleNode("*[local-name()='v']")?.InnerText ?? "";
                        switch(cell.GetAttribute("t"))
                        {
                            case "s": value=shared[int.Parse(value,CultureInfo.InvariantCulture)]; break;
                            case "inlineStr": value=cell.SelectSingleNode("*[local-name()='is']")?.InnerText ?? ""; break;
                            case "e": throw new InvalidOperationException("Excel có ô lỗi.");
                        }
                        if(col<1 || col>80) throw new InvalidOperationException("Tệp nhập tối đa 80 cột.");
                        if(value.Length>0) slots.Add(col,value);
                    }
                    if(rows.Count==0) width=slots.Count==0 ? 0 : slots.Keys.Max();
                    if(width==0 || slots.Keys.Any(col=>col>width)) throw new InvalidOperationException("Kiểm tra dòng tiêu đề Excel.");
                    rows.Add(Enumerable.Range(1,width).Select(col=>slots.ContainsKey(col)?slots[col]:"").ToArray());
                }
                return MakeTable(rows);
            }
        }

        internal static XmlDocument Validate(Entity e, DataTable data, string[] columns)
        {
            if(!Entities.Contains(e) || data.Rows.Count<1 || data.Rows.Count>5000)
                throw new InvalidOperationException("Chọn lô có từ 1 đến 5.000 dòng.");
            if(columns.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=e.Fields.Length)
                throw new InvalidOperationException("Mỗi trường phải ánh xạ đến một cột riêng.");
            var doc=XmlHelper.Create(e);
            foreach(DataRow r in data.Rows)
            {
                object[] values=columns.Select(col=>(object)Convert.ToString(r[col]).Trim()).ToArray();
                doc.DocumentElement.AppendChild(XmlHelper.Element(doc,e,values));
            }
            XsdValidator.Validate(e,doc);
            return doc;
        }

        internal static int Import(Entity e, XmlDocument doc, string reference, bool validateOnly = false)
        {
            if (!Entities.Contains(e)) throw new InvalidOperationException("Loại dữ liệu chưa hỗ trợ.");
            XsdValidator.Validate(e,doc);
            return Write((cn,tx) =>
            {
                var actor=SessionManager.Require(cn,tx,true);
                var table=XmlHelper.ToTable(e,doc);
                var now=(DateTime)Scalar(cn,tx,"SELECT SYSDATETIME()");
                if (e.Editable)
                {
                    var baseline=DataSyncService.Snapshot(cn,tx,e);
                    var desired=(XmlDocument)baseline.CloneNode(true);
                    foreach(XmlNode row in doc.DocumentElement.ChildNodes)
                        if(row is XmlElement) desired.DocumentElement.AppendChild(desired.ImportNode(row,true));
                    DataSyncService.Apply(cn,tx,e,baseline,desired);
                }
                else foreach (DataRow r in table.Rows)
                {
                    var v=e.Fields.Select(f=>(string)r[f]).ToArray();
                    if(e==Entity.Prices) VanHanhBUS.SetPrice(cn,tx,v,true);
                    else if(e==Entity.Bookings)
                    {
                        DateTime start=Date(v[4]),end=Date(v[5]);
                        if (start>=end || start.Date!=end.Date)
                            throw new InvalidOperationException("Khoảng giờ phiếu nhập không hợp lệ.");
                        if (v[7]!="DaHuy" && Scalar(cn,tx,@"SELECT TOP(1) 1 FROM dbo.DatSan WITH(UPDLOCK,HOLDLOCK)
                            WHERE MaSan=@court AND TrangThai<>N'DaHuy' AND ThoiGianBatDau<@end AND ThoiGianKetThuc>@start",
                            P("court",v[1]),P("end",end),P("start",start))!=null)
                            throw new InvalidOperationException("Trùng lịch ở phiếu "+v[0]);
                        if(v[7]=="HoanThanh" && end>now)
                            throw new InvalidOperationException("Phiếu lịch sử đã kết thúc không thể nằm trong tương lai.");
                        if (v[7]=="DangSuDung" && (start.Date!=now.Date || start>now ||
                            Scalar(cn,tx,"SELECT 1 FROM dbo.SanCauLong WHERE MaSan=@court AND TrangThai=N'HoatDong'",
                                P("court",v[1]))==null ||
                            Scalar(cn,tx,@"SELECT TOP (1) 1 FROM dbo.DatSan WHERE MaSan=@court
                                AND TrangThai=N'DangSuDung' AND KetThucSuDung IS NULL",P("court",v[1]))!=null))
                            throw new InvalidOperationException("Lượt đang sử dụng phải đã đến giờ, thuộc hôm nay và ở sân hoạt động chưa có lượt chưa kết thúc.");
                        decimal appliedRate=XmlConvert.ToDecimal(v[6]);
                        System.Collections.Generic.List<PriceSegment> segments=null;
                        if (v[7]=="DaDat" && end>=now)
                        {
                            var hours = VanHanhBUS.Hours(cn,tx,start);
                            BookingRules.ValidateInterval(start,end,now,true,hours);
                            if (BookingRules.BillableEnd(start,end,hours)!=end)
                                throw new InvalidOperationException("Giờ kết thúc của phiếu nhập chưa khớp quy tắc làm tròn.");
                            var basePrice=Scalar(cn,tx,"SELECT DonGia FROM dbo.SanCauLong WHERE MaSan=@id AND TrangThai=N'HoatDong'",P("id",v[1]));
                            if (basePrice==null || basePrice==DBNull.Value)
                                throw new InvalidOperationException("Phiếu đặt hiện tại cần một sân đang hoạt động.");
                            appliedRate=Convert.ToDecimal(basePrice);
                            if (XmlConvert.ToDecimal(v[6])!=appliedRate)
                                throw new InvalidOperationException("Đơn giá cơ bản của phiếu nhập không khớp danh mục sân: "+v[0]);
                            segments=VanHanhBUS.Quote(cn,tx,v[1],start,end,appliedRate);
                            DatSanBUS.RequirePayableTotal(segments);
                        }
                        // Phiếu đã kết thúc chờ đối soát thanh toán từ tệp độc lập.
                        Execute(cn,tx,@"INSERT dbo.DatSan(MaDatSan,MaSan,MaKH,MaNV,ThoiGianBatDau,ThoiGianKetThuc,DonGiaApDung,TrangThai,KetThucSuDung)
                            VALUES(@id,@court,@customer,@employee,@start,@end,@rate,@state,CASE WHEN @finished=1 THEN @end ELSE NULL END)",
                            P("id",v[0]),P("court",v[1]),P("customer",v[2]),P("employee",v[3]),P("start",start),P("end",end),
                            P("rate",appliedRate),P("state",v[7]=="HoanThanh"?"DangSuDung":v[7]),P("finished",v[7]=="HoanThanh"));
                        if (segments!=null)
                            foreach (var segment in segments)
                                Execute(cn,tx,@"INSERT dbo.ChiTietGiaDatSan(MaDatSan,BatDau,KetThuc,DonGia,MaGia)
                                    VALUES(@id,@a,@b,@rate,@code)",P("id",v[0]),P("a",segment.Start),P("b",segment.End),
                                    P("rate",segment.Rate),P("code",segment.Code));
                    }
                    else
                    {
                        var booking=DatSanBUS.Get(cn,tx,v[1]);
                        DateTime paid=Date(v[2]);
                        if (booking.IsNull("KetThucSuDung") || (string)booking["TrangThai"]!="DangSuDung" ||
                            paid < (DateTime)booking["KetThucSuDung"] || DatSanBUS.HasInvoice(cn,tx,v[1]) ||
                            paid > now)
                            throw new InvalidOperationException("Đối soát lại thời điểm hoặc trạng thái phiếu " + v[1]);
                        decimal total=XmlConvert.ToDecimal(v[3]);
                        if (Scalar(cn,tx,"SELECT 1 FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=@id",P("id",v[1]))!=null &&
                            total!=VanHanhBUS.Total(cn,tx,v[1],(DateTime)booking["ThoiGianBatDau"],
                                (DateTime)booking["ThoiGianKetThuc"],(decimal)booking["DonGiaApDung"]))
                            throw new InvalidOperationException("Tổng tiền chứng từ không khớp giá đã chốt của phiếu "+v[1]+".");
                        Execute(cn,tx,@"INSERT dbo.HoaDon(MaHD,MaDatSan,NgayThanhToan,TongTien) VALUES(@id,@booking,@paid,@total);
                            UPDATE dbo.DatSan SET TrangThai=N'HoanThanh' WHERE MaDatSan=@booking;",
                            P("id",v[0]),P("booking",v[1]),P("paid",paid),P("total",total));
                    }
                }
                Execute(cn,tx,@"INSERT dbo.NguonDuLieu(Loai,ThamChieu,TrangThai)
                    VALUES(N'Nhập nghiệp vụ',@ref,N'Người nhập xác nhận')",P("ref",reference));
                VanHanhBUS.Audit(cn,tx,"Nhập dữ liệu",e.Name,actor.User);
                return table.Rows.Count;
            }, commit: !validateOnly);
        }

        private static DateTime Date(string text)
            => DateTime.ParseExact(text,"yyyy-MM-dd'T'HH:mm:ss",CultureInfo.InvariantCulture);
    }
}
