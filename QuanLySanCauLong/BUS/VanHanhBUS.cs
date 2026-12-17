using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.BUS
{
    internal sealed class OperatingHours
    {
        internal TimeSpan Open, Close, Step;
        internal bool Closed, RoundUp;
    }

    internal sealed class PriceSegment
    {
        internal DateTime Start, End;
        internal decimal Rate;
        internal string Code;
    }

    internal static class VanHanhBUS
    {
        internal static DataRow Profile() => Read(cn =>
        {
            SessionManager.Require(cn, null);
            var profiles = Table(cn, null, "SELECT * FROM dbo.ThongTinCoSo WHERE Id=1");
            if (profiles.Rows.Count != 0) return profiles.Rows[0];
            // Dòng này chỉ dùng để hiển thị trạng thái trống; hồ sơ cần Admin xác nhận mới ghi SQL.
            var empty = profiles.NewRow();
            empty["Ten"] = "Chưa thiết lập cơ sở";
            empty["DiaChi"] = empty["DienThoai"] = empty["Email"] = "";
            empty["BuocPhut"] = 0;
            empty["LamTron"] = "TheoPhut";
            empty["TieuDeHoaDon"] = "Chứng từ nội bộ";
            return empty;
        });

        internal static void Setup(string server, string[] profile, string[] administrator, string publicSource = null, string catalog = SqlConnectionSettings.Database, bool remember = true)
        {
            string code = administrator[0].Trim().ToUpperInvariant();
            string username = administrator[3].Trim().ToLowerInvariant();
            if (!Regex.IsMatch(code, @"\A[A-Z0-9_-]{1,10}\z") || !Regex.IsMatch(username, @"\A[a-z0-9_.-]{3,50}\z") ||
                !Regex.IsMatch(administrator[2].Trim(), @"\A0[0-9]{9,10}\z") || string.IsNullOrWhiteSpace(administrator[1]))
                throw new InvalidOperationException("Kiểm tra mã, họ tên, điện thoại và tên đăng nhập.");
            if (administrator[4] != administrator[5])
                throw new InvalidOperationException("Hai mật khẩu không khớp.");
            var open = ParseTime(profile[7]);
            var close = ParseTime(profile[8]);
            int step = ValidateProfile(profile);
            if (close-open<TimeSpan.FromMinutes(step))
                throw new InvalidOperationException("Khoảng mở cửa phải đủ ít nhất một bước đặt.");
            string hash = PasswordHelper.Hash(administrator[4]);
            SqlConnectionSettings.PrepareDatabase(server, catalog);
            SqlConnectionSettings.CompleteSetup(server, catalog, remember, (cn, tx) =>
            {
                SaveProfile(cn, tx, profile);
                for (int day = 0; day < 7; day++) SaveHours(cn, tx, day, null, open, close, false);
                Execute(cn, tx, @"INSERT dbo.NhanVien(MaNV,HoTen,SoDienThoai,ChucVu)
                    VALUES(@code,@name,@phone,N'Quản trị');
                    INSERT dbo.TaiKhoan(TenDangNhap,MatKhauHash,MaNV,QuyenHan,TrangThai)
                    VALUES(@user,@hash,@code,'Admin',1);", P("code", code), P("name", administrator[1].Trim()),
                    P("phone", administrator[2].Trim()), P("user", username), P("hash", hash));
                SavePublicSource(cn, tx, publicSource);
                Audit(cn, tx, "Thiết lập", "ThongTinCoSo", username);
            });
        }

        internal static bool HasAccounts() => Read(cn =>
            Convert.ToInt32(Scalar(cn, null, "SELECT COUNT(*) FROM dbo.TaiKhoan")) > 0);

        internal static void ActivateFirstAdmin(string employee, string name, string phone, string login, string password)
        {
            employee = employee.Trim().ToUpperInvariant();
            login = login.Trim().ToLowerInvariant();
            if (!Regex.IsMatch(employee, @"\A[A-Z0-9_-]{1,10}\z") ||
                !Regex.IsMatch(login, @"\A[a-z0-9_.-]{3,50}\z"))
                throw new InvalidOperationException("Kiểm tra mã nhân viên và tên đăng nhập (3–50 ký tự).");
            string hash = PasswordHelper.Hash(password);
            Write((cn, tx) =>
            {
                if (Convert.ToInt32(Scalar(cn, tx, "SELECT COUNT(*) FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK)")) != 0)
                    throw new InvalidOperationException("Cơ sở đã có tài khoản. Hãy đăng nhập hoặc liên hệ quản trị viên.");
                if (Scalar(cn, tx, "SELECT 1 FROM dbo.NhanVien WHERE MaNV=@code", P("code", employee)) == null)
                {
                    if (string.IsNullOrWhiteSpace(name) || !Regex.IsMatch(phone.Trim(), @"\A0[0-9]{9,10}\z"))
                        throw new InvalidOperationException("Nhân viên mới cần họ tên và số điện thoại thực tế.");
                    Execute(cn, tx, @"INSERT dbo.NhanVien(MaNV,HoTen,SoDienThoai,ChucVu)
                        VALUES(@code,@name,@phone,N'Quản trị');", P("code", employee), P("name", name.Trim()), P("phone", phone.Trim()));
                }
                Execute(cn, tx, @"INSERT dbo.TaiKhoan(TenDangNhap,MatKhauHash,MaNV,QuyenHan,TrangThai)
                    VALUES(@user,@hash,@code,'Admin',1);", P("user", login), P("hash", hash), P("code", employee));
                Audit(cn, tx, "Kích hoạt Admin", "TaiKhoan", login);
                return 0;
            });
        }

        internal static void UpdateProfile(string[] profile, string publicSource = null) => Write((cn, tx) =>
        {
            var actor = SessionManager.Require(cn, tx, true);
            SaveProfile(cn, tx, profile);
            SavePublicSource(cn, tx, publicSource);
            Audit(cn, tx, "Cấu hình", "ThongTinCoSo", actor.User);
            return 0;
        });

        private static void SavePublicSource(SqlConnection cn, SqlTransaction tx, string source)
        {
            if (source != null)
                Execute(cn, tx, @"INSERT dbo.NguonDuLieu(Loai,ThamChieu,TrangThai)
                    VALUES(N'Khảo sát công khai',@source,N'Tên và địa chỉ đã xác nhận')",P("source",source));
        }

        private static int ValidateProfile(string[] value)
        {
            int step;
            if (new[] {0,1,2,6}.Any(i => string.IsNullOrWhiteSpace(value[i])) ||
                !int.TryParse(value[4], out step) || step < 5 || step > 120 || 1440 % step != 0)
                throw new InvalidOperationException("Nhập tên cơ sở, địa chỉ, liên hệ, tiêu đề chứng từ và bước phút hợp lệ (5–120, chia hết 1440).");
            if (value[5] != "TheoPhut" && value[5] != "LenBuoc")
                throw new InvalidOperationException("Chọn cách làm tròn.");
            return step;
        }

        private static void SaveProfile(SqlConnection cn, SqlTransaction tx, string[] value)
        {
            int step = ValidateProfile(value);
            Execute(cn, tx, @"UPDATE dbo.ThongTinCoSo SET Ten=@name,DiaChi=@address,DienThoai=@phone,Email=@email,
                BuocPhut=@step,LamTron=@round,TieuDeHoaDon=@title WHERE Id=1;
                IF @@ROWCOUNT=0 INSERT dbo.ThongTinCoSo(Id,Ten,DiaChi,DienThoai,Email,BuocPhut,LamTron,TieuDeHoaDon)
                VALUES(1,@name,@address,@phone,@email,@step,@round,@title);",
                P("name",value[0].Trim()), P("address",value[1].Trim()), P("phone",value[2].Trim()),
                P("email",value[3].Trim()), P("step",step), P("round",value[5]), P("title",value[6].Trim()));
        }

        internal static TimeSpan ParseTime(string value)
        {
            TimeSpan t;
            if (!TimeSpan.TryParseExact(value.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out t))
                throw new InvalidOperationException("Giờ phải có dạng HH:mm.");
            return t;
        }

        internal static OperatingHours Hours(DateTime date) => Read(cn =>
        {
            SessionManager.Require(cn, null);
            return Hours(cn, null, date);
        });

        internal static OperatingHours Hours(SqlConnection cn, SqlTransaction tx, DateTime date)
        {
            var rows = Table(cn, tx, @"SELECT TOP(1) c.BuocPhut,c.LamTron,k.Mo,k.Dong,k.Nghi
                FROM dbo.ThongTinCoSo c LEFT JOIN dbo.KhungGioHoatDong k ON k.Ngay=@date OR k.Thu=@day
                WHERE c.Id=1 ORDER BY CASE WHEN k.Ngay IS NOT NULL THEN 0 ELSE 1 END",
                P("date",date.Date), P("day",(int)date.DayOfWeek)).Rows;
            if (rows.Count == 0) return new OperatingHours { Closed = true };
            var r = rows[0];
            return new OperatingHours {
                Closed = r.IsNull("Nghi") || (bool)r["Nghi"],
                Open = r.IsNull("Mo") ? TimeSpan.Zero : (TimeSpan)r["Mo"],
                Close = r.IsNull("Dong") ? TimeSpan.Zero : (TimeSpan)r["Dong"],
                Step = TimeSpan.FromMinutes((int)r["BuocPhut"]), RoundUp = (string)r["LamTron"] == "LenBuoc" };
        }

        internal static void SetHours(int? day, DateTime? date, TimeSpan open, TimeSpan close, bool closed)
        {
            Write((cn, tx) =>
            {
                var actor = SessionManager.Require(cn, tx, true);
                SaveHours(cn, tx, day, date, open, close, closed);
                Audit(cn, tx, "Giờ hoạt động", "KhungGioHoatDong", actor.User);
                return 0;
            });
        }

        private static void SaveHours(SqlConnection cn, SqlTransaction tx, int? day, DateTime? date, TimeSpan open, TimeSpan close, bool closed)
        {
            if (!closed && open >= close) throw new InvalidOperationException("Giờ đóng phải sau giờ mở.");
            Execute(cn, tx, @"UPDATE dbo.KhungGioHoatDong SET Mo=@open,Dong=@close,Nghi=@closed WHERE Thu=@day OR Ngay=@date;
                IF @@ROWCOUNT=0 INSERT dbo.KhungGioHoatDong(Thu,Ngay,Mo,Dong,Nghi) VALUES(@day,@date,@open,@close,@closed);",
                P("day",day), P("date",date?.Date), P("open",open), P("close",close), P("closed",closed));
        }

        internal static DataTable Schedule() => Read(cn =>
        {
            SessionManager.Require(cn, null, true);
            return Table(cn, null, "SELECT Thu,Ngay,Mo,Dong,Nghi FROM dbo.KhungGioHoatDong ORDER BY Ngay,Thu");
        });

        internal static DataTable Prices() => Read(cn =>
        {
            SessionManager.Require(cn, null, true);
            return Table(cn, null, "SELECT MaGia,MaSan,Thu,TuGio,DenGio,DonGia,HieuLucTu,HieuLucDen,ApDung FROM dbo.BangGiaSan ORDER BY MaSan,TuGio");
        });

        internal static void SetPrice(SqlConnection cn, SqlTransaction tx, string[] v, bool insertOnly)
        {
            if (!Regex.IsMatch(v[0], @"\A[A-Z0-9_-]{1,20}\z")) throw new InvalidOperationException("Mã giá không hợp lệ.");
            int? day = v[2].Length == 0 ? (int?)null : int.Parse(v[2], CultureInfo.InvariantCulture);
            DateTime start = DateTime.ParseExact(v[6], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            DateTime? end = v[7].Length == 0 ? (DateTime?)null : DateTime.ParseExact(v[7], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var open = ParseTime(v[3]); var close = ParseTime(v[4]);
            decimal price = decimal.Parse(v[5], CultureInfo.InvariantCulture);
            bool active = System.Xml.XmlConvert.ToBoolean(v[8]);
            if ((day.HasValue && (day.Value<0 || day.Value>6)) || open>=close ||
                (end.HasValue && start>end.Value) || price<1m || price>1000000000m || price!=decimal.Truncate(price))
                throw new InvalidOperationException("Kiểm tra thứ, khung giờ, ngày hiệu lực và đơn giá nguyên VND.");
            if (active && Scalar(cn, tx, @"SELECT TOP(1) MaGia FROM dbo.BangGiaSan WHERE ApDung=1 AND MaSan=@court
                AND MaGia<>@id AND (Thu IS NULL OR @day IS NULL OR Thu=@day)
                AND TuGio<@close AND DenGio>@open
                AND HieuLucTu<=COALESCE(CONVERT(date,@end),CONVERT(date,'99991231')) AND ISNULL(HieuLucDen,CONVERT(date,'99991231'))>=@start",
                P("court",v[1]),P("id",v[0]),P("day",day),P("close",close),P("open",open),P("end",end),P("start",start)) != null)
                throw new InvalidOperationException("Bảng giá áp dụng bị chồng lên một khung hiện có.");
            string update = insertOnly ? "" : @"UPDATE dbo.BangGiaSan SET MaSan=@court,Thu=@day,TuGio=@open,DenGio=@close,
                DonGia=@price,HieuLucTu=@start,HieuLucDen=@end,ApDung=@active WHERE MaGia=@id; IF @@ROWCOUNT=0 ";
            Execute(cn, tx, update + @"INSERT dbo.BangGiaSan(MaGia,MaSan,Thu,TuGio,DenGio,DonGia,HieuLucTu,HieuLucDen,ApDung)
                VALUES(@id,@court,@day,@open,@close,@price,@start,@end,@active)",
                P("id",v[0]),P("court",v[1]),P("day",day),P("open",open),P("close",close),P("price",price),
                P("start",start),P("end",end),P("active",active));
        }

        internal static List<PriceSegment> Quote(SqlConnection cn, SqlTransaction tx, string court, DateTime start, DateTime end, decimal baseRate)
        {
            var rates = Table(cn, tx, @"SELECT MaGia,TuGio,DenGio,DonGia FROM dbo.BangGiaSan
                WHERE MaSan=@court AND ApDung=1 AND (Thu IS NULL OR Thu=@day)
                AND HieuLucTu<=@date AND (HieuLucDen IS NULL OR HieuLucDen>=@date)",
                P("court",court),P("day",(int)start.DayOfWeek),P("date",start.Date));
            var items = new List<PriceSegment>();
            for (DateTime t = start; t < end;)
            {
                DateTime next = end;
                DataRow current = null;
                foreach (DataRow r in rates.Rows)
                {
                    DateTime lo = start.Date + (TimeSpan)r["TuGio"], hi = start.Date + (TimeSpan)r["DenGio"];
                    if (t >= lo && t < hi)
                    {
                        if (current != null) throw new InvalidOperationException("Có hai giá đang áp dụng cùng khung.");
                        current = r;
                        if (hi < next) next = hi;
                    }
                    if (lo > t && lo < next) next = lo;
                }
                items.Add(new PriceSegment { Start=t, End=next, Rate=current == null ? baseRate : (decimal)current["DonGia"],
                    Code=current == null ? null : (string)current["MaGia"] });
                t = next;
            }
            return items;
        }

        internal static decimal Total(SqlConnection cn, SqlTransaction tx, string id, DateTime start, DateTime end, decimal rate)
        {
            var amount = Scalar(cn, tx, @"SELECT SUM(DATEDIFF(minute,BatDau,KetThuc)*DonGia)/60.0
                FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=@id", P("id",id));
            return amount == DBNull.Value ? BookingRules.Total(start,end,rate) :
                decimal.Round(Convert.ToDecimal(amount),0,MidpointRounding.AwayFromZero);
        }

        internal static void RestoreCopy(string backup, string target, int position)
        {
            if (!Regex.IsMatch(target, @"\A[A-Za-z][A-Za-z0-9_]{0,59}\z") || position<1)
                throw new InvalidOperationException("Tên bản sao dùng chữ/số/gạch dưới, phải bắt đầu bằng chữ. Vị trí bản sao từ 1.");
            if (string.IsNullOrWhiteSpace(backup) || !backup.EndsWith(".bak",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chọn tệp sao lưu .bak trên máy chủ.");
            Read(cn =>
            {
                SessionManager.Require(cn,null,true);
                cn.ChangeDatabase("master");
                string resource = "QLSanCauLong:restore:" + target.ToUpperInvariant();
                Execute(cn,null,@"DECLARE @result int;
                    EXEC @result=sys.sp_getapplock @Resource=@resource,@LockMode='Exclusive',@LockOwner='Session',@LockTimeout=0;
                    IF @result<0 THROW 51002,N'Đang có lượt khôi phục cùng tên đích.',1;",P("resource",resource));
                try
                {
                    if (Scalar(cn,null,"SELECT DB_ID(@name)",P("name",target)) != DBNull.Value)
                        throw new InvalidOperationException("Tên cơ sở dữ liệu đích đã tồn tại.");
                    var headers = Table(cn,null,"RESTORE HEADERONLY FROM DISK=@path WITH FILE=@position",
                        P("path",backup),P("position",position));
                    var header = headers.Rows.Cast<DataRow>().SingleOrDefault(row => Convert.ToInt32(row["Position"]) == position);
                    if (header == null || Convert.ToInt32(header["BackupType"]) != 1)
                        throw new InvalidOperationException("Vị trí đã chọn phải chứa một bản sao lưu toàn bộ cơ sở dữ liệu.");
                    var targetMajor = Convert.ToInt32(Scalar(cn,null,"SELECT SERVERPROPERTY('ProductMajorVersion')"));
                    if (Convert.ToInt32(header["SoftwareVersionMajor"]) > targetMajor)
                        throw new InvalidOperationException("Máy chủ đích cũ hơn SQL Server đã tạo bản sao. Hãy nâng cấp máy chủ đích hoặc dùng gói XML.");
                    using (var verify = cn.CreateCommand())
                    {
                        verify.CommandText = "RESTORE VERIFYONLY FROM DISK=@path WITH FILE=@position";
                        verify.CommandTimeout = 600;
                        verify.Parameters.Add(P("path",backup));
                        verify.Parameters.Add(P("position",position));
                        verify.ExecuteNonQuery();
                    }
                    var files=Table(cn,null,"RESTORE FILELISTONLY FROM DISK=@path WITH FILE=@position",
                        P("path",backup),P("position",position));
                    var data=files.Rows.Cast<DataRow>().Where(r=>(string)r["Type"]=="D").ToArray();
                    var logs=files.Rows.Cast<DataRow>().Where(r=>(string)r["Type"]=="L").ToArray();
                    if (files.Rows.Count!=2 || data.Length!=1 || logs.Length!=1)
                        throw new InvalidOperationException("Bản sao này cần khôi phục trong SSMS để cấu hình đường dẫn cho từng tệp.");
                    string token=target+"_"+Guid.NewGuid().ToString("N");
                    var dataPath=Convert.ToString(Scalar(cn,null,"SELECT SERVERPROPERTY('InstanceDefaultDataPath')"));
                    var logPath=Convert.ToString(Scalar(cn,null,"SELECT SERVERPROPERTY('InstanceDefaultLogPath')"));
                    string dataFile=RestorePath(dataPath,token+".mdf");
                    string logFile=RestorePath(logPath,token+".ldf");
                    using(var command=cn.CreateCommand())
                    {
                        // Tên catalog chỉ gồm ký tự đã xác thực. Các literal MOVE được thoát theo cú pháp SQL.
                        command.CommandText="RESTORE DATABASE ["+target+"] FROM DISK=@path WITH FILE=@position, MOVE " +
                            SqlLiteral((string)data[0]["LogicalName"])+" TO "+SqlLiteral(dataFile)+", MOVE "+
                            SqlLiteral((string)logs[0]["LogicalName"])+" TO "+SqlLiteral(logFile)+", RECOVERY";
                        command.CommandTimeout=600;
                        command.Parameters.Add(P("path",backup));
                        command.Parameters.Add(P("position",position));
                        command.ExecuteNonQuery();
                    }
                }
                finally
                {
                    Execute(cn,null,"EXEC sys.sp_releaseapplock @Resource=@resource,@LockOwner='Session';",P("resource",resource));
                }
                return 0;
            });
        }

        private static string SqlLiteral(string value) => "N'"+value.Replace("'","''")+"'";

        private static string RestorePath(string directory,string filename)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new InvalidOperationException("SQL Server chưa trả về thư mục tệp mặc định.");
            char separator=directory.IndexOf('\\')>=0 ? '\\' : '/';
            return directory.TrimEnd('\\','/')+separator+filename;
        }

        internal static void Audit(SqlConnection cn, SqlTransaction tx, string action, string target, string actor)
            => Execute(cn, tx,"INSERT dbo.NhatKyHeThong(HanhDong,DoiTuong,TaiKhoan) VALUES(@a,@t,@u)",
                P("a",action),P("t",target),P("u",actor));
    }
}
