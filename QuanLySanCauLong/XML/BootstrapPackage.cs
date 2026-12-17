using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.XML
{
    internal static class BootstrapPackage
    {
        private const int MaxXml = 12 * 1024 * 1024;
        private const int MaxRows = 100000;
        private const string Manifest = "Manifest.xml";

        // Các định danh SQL chỉ đến từ danh sách này, theo thứ tự khóa ngoại.
        private static readonly DataSpec[] Specs =
        {
            new DataSpec("ThongTinCoSo", "Id:i Ten:s DiaChi:s DienThoai:s Email:s Logo:x BuocPhut:i LamTron:s TieuDeHoaDon:s TienTe:s"),
            new DataSpec("SanCauLong", "MaSan:s TenSan:s DonGia:m TrangThai:s"),
            new DataSpec("KhungGioHoatDong", "Id:i Thu:y Ngay:d Mo:t Dong:t Nghi:b"),
            new DataSpec("BangGiaSan", "MaGia:s MaSan:s Thu:y TuGio:t DenGio:t DonGia:m HieuLucTu:d HieuLucDen:d ApDung:b"),
            new DataSpec("KhachHang", "MaKH:s HoTen:s SoDienThoai:s DiaChi:s"),
            new DataSpec("NhanVien", "MaNV:s HoTen:s SoDienThoai:s ChucVu:s"),
            new DataSpec("DatSan", "MaDatSan:s MaSan:s MaKH:s MaNV:s ThoiGianBatDau:z ThoiGianKetThuc:z DonGiaApDung:m TrangThai:s KetThucSuDung:z"),
            new DataSpec("ChiTietGiaDatSan", "MaDatSan:s BatDau:z KetThuc:z DonGia:m MaGia:s"),
            new DataSpec("HoaDon", "MaHD:s MaDatSan:s NgayThanhToan:z TongTien:m")
        };

        internal sealed class Batch
        {
            internal Guid Id;
            internal string Source;
            internal string Checksum;
            internal Dictionary<string, DataTable> Tables;
            internal int Count => Tables.Values.Sum(t => t.Rows.Count);
            internal string Summary => Source + Environment.NewLine +
                string.Join(Environment.NewLine, Tables.Select(t => t.Key + ": " + t.Value.Rows.Count));
        }

        private sealed class DataSpec
        {
            internal readonly string Name;
            internal readonly string[] Fields;
            internal readonly char[] Codes;

            internal DataSpec(string name, string values)
            {
                Name = name;
                var fields = values.Split(' ');
                Fields = fields.Select(f => f.Split(':')[0]).ToArray();
                Codes = fields.Select(f => f[f.Length - 1]).ToArray();
            }
        }

        internal static string DefaultPackage => XmlHelper.Asset("BootstrapData", "ChuyenMay.qlsc");

        internal static bool CanImport() => DatabaseHelper.Read(cn => IsEmpty(cn, null));

        internal static Batch ReadShippedManifest()
        {
            var batch = Parse(name => ReadBounded(XmlHelper.Asset("BootstrapData", name), MaxXml));
            // Thành phần cá nhân chỉ nhận từ gói mã hóa. XML rời chỉ dành cho cấu hình đã được xác nhận.
            if (batch.Tables.Where(t => Specs.Skip(4).Any(s => s.Name == t.Key))
                .Any(t => t.Value.Rows.Count > 0))
                throw new InvalidOperationException("XML rời chứa dữ liệu cá nhân hoặc lịch sử. Hãy dùng gói .qlsc đã mã hóa.");
            return batch;
        }

        internal static Batch Read(string path, string password)
        {
            byte[] bytes = PackageCipher.Open(ReadBounded(path, PackageCipher.MaxBytes), password);
            using (var stream = new MemoryStream(bytes, false))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                if (zip.Entries.Count != Specs.Length + 1 ||
                    zip.Entries.Select(entry => entry.FullName).Distinct(StringComparer.Ordinal).Count() != zip.Entries.Count ||
                    zip.Entries.Sum(entry => entry.Length) > PackageCipher.MaxBytes)
                    throw new InvalidOperationException("Gói XML có tệp trùng, sai cấu trúc hoặc quá lớn.");
                return Parse(name =>
                {
                    var entry = zip.GetEntry(name);
                    if (entry == null || entry.Length > MaxXml) throw new InvalidOperationException("Thiếu hoặc quá lớn: " + name);
                    using (var input = entry.Open())
                    using (var buffer = new MemoryStream())
                    {
                        var chunk = new byte[8192];
                        int read;
                        while ((read = input.Read(chunk,0,chunk.Length)) > 0)
                        {
                            if (buffer.Length + read > MaxXml) throw new InvalidOperationException("Tệp XML giải nén vượt giới hạn.");
                            buffer.Write(chunk,0,read);
                        }
                        if (buffer.Length != entry.Length) throw new InvalidOperationException("Kích thước tệp không khớp.");
                        return buffer.ToArray();
                    }
                });
            }
        }

        private static Batch Parse(Func<string, byte[]> get)
        {
            byte[] manifestBytes = get(Manifest);
            var root = CheckedXml(manifestBytes, "Manifest").DocumentElement;
            if (root.GetAttribute("Version") != DatabaseInitializer.Version.ToString(CultureInfo.InvariantCulture))
                throw new InvalidOperationException("Phiên bản định dạng gói XML không tương thích.");
            Guid id;
            string source = root.GetAttribute("Source").Trim();
            if (!Guid.TryParseExact(root.GetAttribute("Id"), "D", out id) || source.Length == 0 || source.Length > 150)
                throw new InvalidOperationException("Manifest cần mã gói và tên nguồn hợp lệ.");
            var files = root.SelectNodes("Tep").Cast<XmlElement>().ToArray();
            if (!new HashSet<string>(files.Select(n => n.GetAttribute("Ten")), StringComparer.Ordinal)
                .SetEquals(Specs.Select(s => s.Name + ".xml")))
                throw new InvalidOperationException("Manifest thiếu, trùng hoặc thừa tên tệp.");
            var batch = new Batch { Id=id, Source=source, Checksum=Sha(manifestBytes),
                Tables=new Dictionary<string, DataTable>(StringComparer.Ordinal) };
            foreach (var spec in Specs)
            {
                string name = spec.Name + ".xml";
                var info = files.Single(n => n.GetAttribute("Ten") == name);
                byte[] payload = get(name);
                if (!Sha(payload).Equals(info.GetAttribute("SHA256"), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Checksum không khớp: " + name);
                var xml = CheckedXml(payload, spec.Name);
                var rows = Decode(spec, xml);
                if (rows.Rows.Count != XmlConvert.ToInt32(info.GetAttribute("SoDong")))
                    throw new InvalidOperationException("Số dòng không khớp: " + name);
                batch.Tables.Add(spec.Name, rows);
                if (batch.Count > MaxRows) throw new InvalidOperationException("Gói vượt quá " + MaxRows + " dòng.");
            }
            if (batch.Count > 0 && batch.Id == Guid.Empty)
                throw new InvalidOperationException("Gói có dữ liệu phải dùng ID riêng.");
            return batch;
        }

        private static XmlDocument CheckedXml(byte[] bytes, string kind)
        {
            if (bytes.Length > MaxXml) throw new InvalidOperationException("Tệp XML quá lớn.");
            var document = new XmlDocument { XmlResolver=null };
            using (var stream = new MemoryStream(bytes, false))
            using (var reader = XmlReader.Create(stream, XmlHelper.SafeReader())) document.Load(reader);
            string root = kind == "Manifest" ? "Manifest" : "DanhSach" + kind;
            if (document.DocumentElement == null || document.DocumentElement.Name != root || document.DocumentElement.NamespaceURI.Length != 0)
                throw new InvalidOperationException("Không đúng phần tử gốc: " + kind);
            var set = new XmlSchemaSet { XmlResolver=null };
            using (var xsd = XmlReader.Create(XmlHelper.Asset("Schema", "Bootstrap_" + kind + ".xsd"), XmlHelper.SafeReader()))
                set.Add(null, xsd);
            document.Schemas = set;
            document.Validate(null);
            return document;
        }

        internal static Batch FromDocuments(Dictionary<string,XmlDocument> documents, string source)
        {
            var bytes = new Dictionary<string,byte[]>(StringComparer.Ordinal);
            var manifest = new XmlDocument();
            var root = manifest.CreateElement("Manifest");
            manifest.AppendChild(root);
            root.SetAttribute("Version", DatabaseInitializer.Version.ToString(CultureInfo.InvariantCulture));
            root.SetAttribute("Id", Guid.NewGuid().ToString("D"));
            root.SetAttribute("Source", source);
            foreach (var spec in Specs)
            {
                string name = spec.Name+".xml";
                var document = documents[spec.Name];
                bytes[name] = Utf8(document);
                var file = manifest.CreateElement("Tep");
                file.SetAttribute("Ten",name);
                file.SetAttribute("SoDong",XmlConvert.ToString(document.DocumentElement.ChildNodes.OfType<XmlElement>().Count()));
                file.SetAttribute("SHA256",Sha(bytes[name]));
                root.AppendChild(file);
            }
            bytes[Manifest] = Utf8(manifest);
            return Parse(name => bytes[name]);
        }

        internal static void Export(string path, string password)
        {
            var payload = Write((cn, tx) =>
            {
                SessionManager.Require(cn, tx, true);
                var bytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                var manifest = new XmlDocument();
                var root = manifest.CreateElement("Manifest");
                manifest.AppendChild(root);
                root.SetAttribute("Version",DatabaseInitializer.Version.ToString(CultureInfo.InvariantCulture));
                root.SetAttribute("Id",Guid.NewGuid().ToString("D"));
                string facility = Convert.ToString(Scalar(cn,tx,
                    "SELECT COALESCE((SELECT Ten FROM dbo.ThongTinCoSo WHERE Id=1),N'Chưa thiết lập cơ sở')"));
                root.SetAttribute("Source",SqlConnectionSettings.Demonstration ? "[TRINH_DIEN] " + facility : facility);
                int remaining = MaxRows;
                long outputBytes = 0;
                foreach (var spec in Specs)
                {
                    var data = Table(cn,tx,"SELECT TOP (@limit) " + string.Join(",",spec.Fields) + " FROM dbo." + spec.Name,
                        P("limit",remaining+1));
                    remaining -= data.Rows.Count;
                    if (remaining < 0) throw new InvalidOperationException("Cơ sở vượt giới hạn gói XML. Dùng sao lưu SQL.");
                    string name = spec.Name + ".xml";
                    var xmlBytes = Encode(spec,data);
                    outputBytes += xmlBytes.Length;
                    if (xmlBytes.Length > MaxXml || outputBytes > PackageCipher.MaxBytes)
                        throw new InvalidOperationException("Dữ liệu vượt giới hạn gói XML. Dùng sao lưu SQL.");
                    bytes.Add(name, xmlBytes);
                    var file = manifest.CreateElement("Tep");
                    file.SetAttribute("Ten",name);
                    file.SetAttribute("SoDong",XmlConvert.ToString(data.Rows.Count));
                    file.SetAttribute("SHA256",Sha(bytes[name]));
                    root.AppendChild(file);
                }
                bytes.Add(Manifest, Utf8(manifest));
                if (bytes.Values.Sum(b => (long)b.Length) > PackageCipher.MaxBytes)
                    throw new InvalidOperationException("Dữ liệu vượt giới hạn gói XML. Dùng sao lưu SQL.");
                Parse(name => bytes[name]);
                using (var stream = new MemoryStream())
                {
                    using (var zip = new ZipArchive(stream,ZipArchiveMode.Create,true))
                    {
                        foreach (var item in bytes)
                            using (var entry = zip.CreateEntry(item.Key).Open()) entry.Write(item.Value,0,item.Value.Length);
                    }
                    return stream.ToArray();
                }
            });
            byte[] secured = PackageCipher.Seal(payload, password);
            using (var file = new FileStream(path,FileMode.CreateNew,FileAccess.Write))
                file.Write(secured,0,secured.Length);
        }

        internal static int Import(Batch batch) => Import(batch,null);

        internal static int ImportDemo(Batch batch, Action<SqlConnection,SqlTransaction> finish)
        {
            if (!SqlConnectionSettings.Demonstration)
                throw new InvalidOperationException("Đích phải là profile trình diễn.");
            return Import(batch,finish);
        }

        private static int Import(Batch batch, Action<SqlConnection,SqlTransaction> finish)
        {
            if (batch.Count == 0) return 0;
            bool demoSource = batch.Source.StartsWith("[TRINH_DIEN] ", StringComparison.Ordinal);
            if (demoSource != SqlConnectionSettings.Demonstration)
                throw new InvalidOperationException("Nguồn XML không thuộc profile đang dùng.");
            if (!demoSource && new[] { "KhachHang","NhanVien" }.Any(name => batch.Tables[name].AsEnumerable()
                .Any(row => row.Field<string>("SoDienThoai")=="0000000000")))
                throw new InvalidOperationException("Gói chứa số điện thoại rỗng quy ước của dữ liệu trình diễn.");
            return Write((cn, tx) =>
            {
                if (!IsEmpty(cn, tx))
                {
                    if (finish != null && DemoBootstrap.HasDemoSource(cn,tx)) return 0;
                    throw new InvalidOperationException("Cơ sở đích đã có hồ sơ, tài khoản hoặc dữ liệu. Chọn cơ sở mới.");
                }
                foreach (var spec in Specs)
                {
                    using (var bulk = new SqlBulkCopy(cn, SqlBulkCopyOptions.CheckConstraints | SqlBulkCopyOptions.KeepIdentity |
                        SqlBulkCopyOptions.KeepNulls, tx))
                    {
                        bulk.DestinationTableName = "dbo." + spec.Name;
                        bulk.BulkCopyTimeout = 120;
                        foreach (string field in spec.Fields) bulk.ColumnMappings.Add(field, field);
                        bulk.WriteToServer(batch.Tables[spec.Name]);
                    }
                    int count = Convert.ToInt32(Scalar(cn,tx,"SELECT COUNT(*) FROM dbo." + spec.Name));
                    if (count != batch.Tables[spec.Name].Rows.Count)
                        throw new InvalidOperationException("Số dòng sau khi ghi không khớp: " + spec.Name);
                }
                ValidateBusiness(cn, tx);
                Execute(cn,tx,@"INSERT dbo.GoiChuyenDuLieu(Id,SoDong,Checksum) VALUES(@id,@count,@checksum);
                    INSERT dbo.NguonDuLieu(Loai,ThamChieu,TrangThai) VALUES(N'Gói chuyển máy',@source,N'Đã xác nhận nhập');",
                    P("id",batch.Id),P("count",batch.Count),P("checksum",batch.Checksum),P("source",batch.Source));
                VanHanhBUS.Audit(cn,tx,finish == null ? "Nhập gói chuyển máy" : "Khởi tạo trình diễn",batch.Id.ToString("D"),null);
                finish?.Invoke(cn,tx);
                return batch.Count;
            });
        }

        private static bool IsEmpty(SqlConnection cn, SqlTransaction tx)
        {
            // Tất cả đích được import cùng transaction, kể cả ledger để cấm nhập lặp.
            var targets = Specs.Select(s => s.Name).Concat(new[] {"TaiKhoan","GoiChuyenDuLieu","NguonDuLieu","NhatKyHeThong"});
            var predicates = targets.Select(t => "EXISTS(SELECT 1 FROM dbo." + t + ")");
            return Convert.ToInt32(Scalar(cn,tx,"SELECT CASE WHEN " + string.Join(" OR ",predicates) + " THEN 0 ELSE 1 END")) == 1;
        }

        private static void ValidateBusiness(SqlConnection cn, SqlTransaction tx)
        {
            Execute(cn,tx,@"IF EXISTS (SELECT 1 FROM dbo.DatSan a JOIN dbo.DatSan b
                    ON a.MaSan=b.MaSan AND a.MaDatSan<b.MaDatSan AND a.ThoiGianBatDau<b.ThoiGianKetThuc
                    AND b.ThoiGianBatDau<a.ThoiGianKetThuc WHERE a.TrangThai<>N'DaHuy' AND b.TrangThai<>N'DaHuy')
                THROW 51003,N'Gói chứa lịch đặt giao nhau.',1;
                IF EXISTS (SELECT 1 FROM dbo.DatSan WHERE TrangThai=N'DangSuDung' AND KetThucSuDung IS NULL
                    GROUP BY MaSan HAVING COUNT(*)>1)
                THROW 51003,N'Gói có nhiều lượt đang dùng cùng sân.',1;
                IF EXISTS (SELECT 1 FROM dbo.BangGiaSan a JOIN dbo.BangGiaSan b ON a.MaSan=b.MaSan AND a.MaGia<b.MaGia
                    AND (a.Thu=b.Thu OR a.Thu IS NULL OR b.Thu IS NULL) AND a.TuGio<b.DenGio AND b.TuGio<a.DenGio
                    WHERE a.ApDung=1 AND b.ApDung=1 AND a.HieuLucTu<=COALESCE(b.HieuLucDen,CONVERT(date,'99991231'))
                    AND b.HieuLucTu<=COALESCE(a.HieuLucDen,CONVERT(date,'99991231')))
                THROW 51003,N'Gói chứa khung giá chồng lấn.',1;
                IF EXISTS (SELECT 1 FROM dbo.DatSan d LEFT JOIN dbo.HoaDon h ON h.MaDatSan=d.MaDatSan
                    WHERE (d.TrangThai=N'HoanThanh' AND h.MaHD IS NULL) OR
                    (h.MaHD IS NOT NULL AND (d.TrangThai<>N'HoanThanh' OR h.NgayThanhToan>CONVERT(datetime2(0),SYSDATETIME()) OR
                    (d.KetThucSuDung IS NOT NULL AND h.NgayThanhToan<d.KetThucSuDung))))
                THROW 51003,N'Trạng thái phiếu và chứng từ không tương thích.',1;
                IF EXISTS (SELECT 1 FROM dbo.ChiTietGiaDatSan g JOIN dbo.DatSan d ON d.MaDatSan=g.MaDatSan
                    WHERE g.BatDau<d.ThoiGianBatDau OR g.KetThuc>d.ThoiGianKetThuc OR DATEPART(second,g.BatDau)<>0
                    OR DATEPART(second,g.KetThuc)<>0 OR g.DonGia NOT BETWEEN 1 AND 1000000000)
                THROW 51003,N'Chi tiết giá vượt phạm vi hoặc không hợp lệ.',1;
                IF EXISTS (SELECT g.MaDatSan FROM dbo.ChiTietGiaDatSan g JOIN dbo.DatSan d ON d.MaDatSan=g.MaDatSan
                    GROUP BY g.MaDatSan,d.ThoiGianBatDau,d.ThoiGianKetThuc
                    HAVING MIN(g.BatDau)<>d.ThoiGianBatDau OR MAX(g.KetThuc)<>d.ThoiGianKetThuc)
                THROW 51003,N'Chi tiết giá không bao phủ toàn bộ phiếu.',1;
                IF EXISTS (SELECT 1 FROM (SELECT BatDau,LAG(KetThuc) OVER(PARTITION BY MaDatSan ORDER BY BatDau) AS Truoc
                    FROM dbo.ChiTietGiaDatSan) r WHERE Truoc IS NOT NULL AND Truoc<>BatDau)
                THROW 51003,N'Chi tiết giá có đoạn trống hoặc chồng lấn.',1;
                IF EXISTS (SELECT 1 FROM dbo.HoaDon h CROSS APPLY
                    (SELECT ROUND(SUM(DATEDIFF(minute,BatDau,KetThuc)*DonGia)/60.0,0) Tong
                     FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=h.MaDatSan) g WHERE g.Tong<>h.TongTien)
                THROW 51003,N'Gói chứa chứng từ sai tổng tiền theo giá đã chốt.',1;");
        }

        private static byte[] Encode(DataSpec spec, DataTable table)
        {
            var doc = new XmlDocument();
            var root = doc.CreateElement("DanhSach"+spec.Name);
            doc.AppendChild(root);
            foreach (DataRow row in table.Rows)
            {
                var item = doc.CreateElement(spec.Name);
                root.AppendChild(item);
                for (int i = 0; i < spec.Fields.Length; i++)
                {
                    var value = row[spec.Fields[i]];
                    if (value == DBNull.Value) continue;
                    var field = doc.CreateElement(spec.Fields[i]);
                    switch (spec.Codes[i])
                    {
                        case 'x': field.InnerText=Convert.ToBase64String((byte[])value); break;
                        case 'd': field.InnerText=((DateTime)value).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture); break;
                        case 't': field.InnerText=((TimeSpan)value).ToString(@"hh\:mm\:ss",CultureInfo.InvariantCulture); break;
                        case 'z': field.InnerText=((DateTime)value).ToString("yyyy-MM-dd'T'HH:mm:ss",CultureInfo.InvariantCulture); break;
                        case 'b': field.InnerText=XmlConvert.ToString((bool)value); break;
                        default: field.InnerText=Convert.ToString(value,CultureInfo.InvariantCulture); break;
                    }
                    item.AppendChild(field);
                }
            }
            return Utf8(doc);
        }

        private static DataTable Decode(DataSpec spec, XmlDocument doc)
        {
            var data = new DataTable(spec.Name) { Locale=CultureInfo.InvariantCulture };
            for (int i = 0; i < spec.Fields.Length; i++)
            {
                var code = spec.Codes[i];
                Type type;
                switch (code)
                {
                    case 'i': type=typeof(int); break;
                    case 'y': type=typeof(byte); break;
                    case 'b': type=typeof(bool); break;
                    case 'd': case 'z': type=typeof(DateTime); break;
                    case 't': type=typeof(TimeSpan); break;
                    case 'm': type=typeof(decimal); break;
                    case 'x': type=typeof(byte[]); break;
                    default: type=typeof(string); break;
                }
                data.Columns.Add(spec.Fields[i],type);
            }
            foreach (XmlElement item in doc.DocumentElement.SelectNodes(spec.Name))
            {
                var values = new object[spec.Fields.Length];
                for (int i = 0; i < values.Length; i++)
                {
                    var token = item[spec.Fields[i]];
                    if (token == null) { values[i]=DBNull.Value; continue; }
                    string value = token.InnerText;
                    switch (spec.Codes[i])
                    {
                        case 'i': values[i]=XmlConvert.ToInt32(value); break;
                        case 'y': values[i]=XmlConvert.ToByte(value); break;
                        case 'b': values[i]=XmlConvert.ToBoolean(value); break;
                        case 'd': values[i]=DateTime.ParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture); break;
                        case 'z': values[i]=DateTime.ParseExact(value,"yyyy-MM-dd'T'HH:mm:ss",CultureInfo.InvariantCulture); break;
                        case 't': values[i]=TimeSpan.ParseExact(value,@"hh\:mm\:ss",CultureInfo.InvariantCulture); break;
                        case 'm': values[i]=XmlConvert.ToDecimal(value); break;
                        case 'x': values[i]=Convert.FromBase64String(value); break;
                        default: values[i]=value; break;
                    }
                }
                data.Rows.Add(values);
            }
            return data;
        }

        private static byte[] ReadBounded(string path, int limit)
        {
            if (new FileInfo(path).Length > limit) throw new InvalidOperationException("Tệp vượt giới hạn kích thước.");
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length > limit) throw new InvalidOperationException("Tệp vượt giới hạn kích thước.");
            return bytes;
        }

        private static byte[] Utf8(XmlDocument doc)
        {
            using (var buffer = new MemoryStream())
            {
                using (var writer = XmlWriter.Create(buffer,new XmlWriterSettings { Encoding=new UTF8Encoding(false),Indent=true }))
                    doc.Save(writer);
                return buffer.ToArray();
            }
        }

        private static string Sha(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
    }
}
