using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using QuanLySanCauLong.XML;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.DAL
{
    internal sealed class DatabaseEndpoint
    {
        internal readonly string Server;
        internal readonly string Catalog;
        internal string Identity;
        internal bool Exists;
        internal bool CanUse;
        internal bool CanCreate;

        internal DatabaseEndpoint(string server, string catalog)
        {
            Server = server;
            Catalog = catalog;
        }

        public override string ToString() => Server + " · " + Catalog;
    }

    internal static class DatabaseInitializer
    {
        internal const int Version = 1;
        private static readonly string[] Core = { "SanCauLong", "KhachHang", "NhanVien", "TaiKhoan", "DatSan", "HoaDon" };
        private static readonly string[] NewTables =
            { "ThongTinCoSo", "KhungGioHoatDong", "BangGiaSan", "ChiTietGiaDatSan", "NguonDuLieu", "NhatKyHeThong" };

        internal static DatabaseEndpoint DiscoverAndEnsure(IProgress<string> progress)
        {
            progress?.Report("Đang kiểm tra môi trường SQL Server và LocalDB…");
            var preferred = SqlConnectionSettings.PreferredConnections()
                .Select(item => new DatabaseEndpoint(item.DataSource, item.InitialCatalog)).ToArray();
            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var connected = new List<DatabaseEndpoint>();

            progress?.Report("Đang tìm cơ sở dữ liệu…");
            foreach (var endpoint in preferred.Concat(SqlConnectionSettings.LocalServers(true)
                .Select(server => new DatabaseEndpoint(server, SqlConnectionSettings.DefaultCatalog))))
            {
                if (!seen.Add(endpoint.ToString())) continue;
                try
                {
                    Probe(endpoint, progress);
                    if (endpoint.Exists && endpoint.CanUse && preferred.Contains(endpoint))
                    {
                        try
                        {
                            // Cấu hình đã chọn trước đó chỉ có ưu tiên khi cấu trúc đã sẵn sàng.
                            using (var cn = Open(endpoint, endpoint.Catalog))
                            {
                                if (HasCurrentVersion(cn))
                                {
                                    progress?.Report("Đang kiểm tra cấu trúc bảng…");
                                    Verify(cn);
                                    RequireUsage(cn);
                                    return endpoint;
                                }
                            }
                        }
                        catch (SqlException error) { errors.Add(endpoint + ": " + error.Message); }
                        catch (InvalidOperationException error) { errors.Add(endpoint + ": " + error.Message); }
                    }
                    connected.Add(endpoint);
                }
                catch (SqlException error) { errors.Add(endpoint.Server + ": " + error.Message); }
                catch (InvalidOperationException error) { errors.Add(endpoint.Server + ": " + error.Message); }
            }

            var existing = connected.Where(e => e.Exists)
                .GroupBy(e => e.Identity + "|" + e.Catalog, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToArray();
            if (existing.Length > 1)
                throw new InvalidOperationException("Có nhiều cơ sở dữ liệu. Hãy chọn máy chủ và catalog muốn sử dụng: " +
                    string.Join("; ", existing.Select(e => e.ToString())));
            if (existing.Length == 1)
            {
                var endpoint = existing[0];
                if (!endpoint.CanUse)
                    throw new InvalidOperationException("Đã tìm thấy " + endpoint + " nhưng tài khoản Windows hiện tại chưa được cấp quyền sử dụng.");
                Ensure(endpoint, progress);
                return endpoint;
            }

            var candidates = connected.Where(e => e.CanCreate)
                .GroupBy(e => e.Identity + "|" + e.Catalog, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToArray();
            foreach (var endpoint in candidates)
            {
                try
                {
                    Ensure(endpoint, progress);
                    return endpoint;
                }
                catch (Exception error) when (error is SqlException || error is InvalidOperationException)
                {
                    errors.Insert(0, endpoint + ": " + error.Message);
                    // Nếu đã tạo được catalog thì giữ đúng đích để xử lý lần sau.
                    Probe(endpoint, progress);
                    if (endpoint.Exists) throw;
                }
            }
            string failure = candidates.Length > 0
                ? "Không thể khởi tạo trên các máy chủ được phép tạo cơ sở dữ liệu."
                : connected.Count > 0
                ? "Đã kết nối được SQL nhưng tài khoản Windows không có quyền tạo cơ sở dữ liệu."
                : SqlConnectionSettings.HasLocalDb()
                  ? "Đã phát hiện LocalDB nhưng chưa mở được instance, và không kết nối được SQL Server khác."
                  : "Chưa phát hiện SQL Server hoạt động hoặc LocalDB đã cài. Chạy Setup.ps1 để kiểm tra thành phần.";
            if (errors.Count > 0) failure += " Chi tiết: " + errors[0];
            throw new InvalidOperationException(failure);
        }

        private static void Probe(DatabaseEndpoint endpoint, IProgress<string> progress)
        {
            progress?.Report("Đang kết nối SQL Server · " + endpoint.Server);
            using (var cn = Open(endpoint, "master"))
            {
                var row = Table(cn, null, @"SELECT COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('MachineName')),@@SERVERNAME)
                      + N'|' + COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'MSSQLSERVER')
                      + CASE WHEN SERVERPROPERTY('IsLocalDB')=1 THEN N'|LocalDB' ELSE N'' END AS EndpointIdentity,
                    CASE WHEN DB_ID(@db) IS NULL THEN 0 ELSE 1 END AS ExistsDb,
                    COALESCE(HAS_DBACCESS(@db),0) AS AccessDb,
                    CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','CREATE DATABASE')=1
                          OR HAS_PERMS_BY_NAME(NULL,NULL,'CREATE ANY DATABASE')=1
                          OR HAS_PERMS_BY_NAME(NULL,NULL,'ALTER ANY DATABASE')=1 THEN 1 ELSE 0 END AS CreateDb",
                    P("db", endpoint.Catalog)).Rows[0];
                endpoint.Identity = (string)row["EndpointIdentity"];
                endpoint.Exists = Convert.ToInt32(row["ExistsDb"]) == 1;
                endpoint.CanUse = Convert.ToInt32(row["AccessDb"]) == 1;
                endpoint.CanCreate = Convert.ToInt32(row["CreateDb"]) == 1;
            }
        }

        private static SqlConnection Open(DatabaseEndpoint endpoint, string catalog)
        {
            bool localDb = endpoint.Server.StartsWith("(localdb)\\", StringComparison.OrdinalIgnoreCase);
            int attempts = localDb && catalog == "master" ? 3 : 1;
            for (int attempt = 1; ; attempt++)
            {
                var cn = new SqlConnection(SqlConnectionSettings.ConnectionString(endpoint.Server, catalog, localDb ? 8 : 4, false));
                try { cn.Open(); return cn; }
                catch (SqlException error) when (attempt < attempts && error.Number != 18456 && error.Number != 18452)
                {
                    cn.Dispose();
                    Thread.Sleep(500 * attempt);
                }
                catch { cn.Dispose(); throw; }
            }
        }

        internal static void Ensure(DatabaseEndpoint endpoint, IProgress<string> progress)
        {
            if (!SqlConnectionSettings.CatalogIsAllowed(endpoint.Catalog))
                throw new InvalidOperationException("Tên catalog không thuộc profile đang chọn.");
            Probe(endpoint, progress);
            if (endpoint.Exists && !endpoint.CanUse)
                throw new InvalidOperationException("Tài khoản Windows không có quyền mở " + endpoint.Catalog + ".");
            if (!endpoint.Exists && !endpoint.CanCreate)
                throw new InvalidOperationException("Tài khoản Windows không có quyền tạo " + endpoint.Catalog + ".");

            // Đường đọc không cần khóa/backup và không ghi vào một catalog đã nâng cấp.
            if (endpoint.Exists)
            {
                using (var cn = Open(endpoint, endpoint.Catalog))
                    if (HasCurrentVersion(cn))
                    {
                        progress?.Report("Đang kiểm tra cấu trúc bảng…");
                        Verify(cn);
                        RequireUsage(cn);
                        return;
                    }
            }
            bool canCreateSchema = string.Equals(endpoint.Catalog, SqlConnectionSettings.DefaultCatalog, StringComparison.OrdinalIgnoreCase) ||
                Regex.IsMatch(endpoint.Catalog, @"\AQLSanCauLong_Test_[A-Za-z0-9]{8,32}\z");
            if (!endpoint.Exists && !canCreateSchema)
                throw new InvalidOperationException("Cài mới dùng tên " + SqlConnectionSettings.DefaultCatalog + ". Catalog tên riêng cần tồn tại sẵn.");

            using (var cn = Open(endpoint, "master"))
            {
                Execute(cn, null, @"DECLARE @r int;
                    EXEC @r=sys.sp_getapplock @Resource=N'QLSanCauLong:setup',@LockMode='Exclusive',@LockOwner='Session',@LockTimeout=15000;
                    IF @r<0 THROW 51002,N'Đang có lượt thiết lập khác.',1;");
                bool fresh = Convert.ToInt32(Scalar(cn, null,
                    "SELECT CASE WHEN DB_ID(@db) IS NULL THEN 1 ELSE 0 END", P("db", endpoint.Catalog))) == 1;
                if (fresh)
                {
                    if (!canCreateSchema) throw new InvalidOperationException("Catalog tên riêng không còn tồn tại.");
                    progress?.Report("Đang tạo cơ sở dữ liệu " + endpoint.Catalog + "…");
                    CreateDatabase(cn, endpoint.Catalog);
                }
                cn.ChangeDatabase(endpoint.Catalog);
                if (Convert.ToInt32(Scalar(cn, null,
                    "SELECT CASE WHEN OBJECT_ID(N'dbo.CauHinhDemo',N'U') IS NULL THEN 0 ELSE 1 END")) != 0)
                    throw new InvalidOperationException("Cơ sở có dấu hiệu phiên bản demo. Hãy chọn cơ sở vận hành khác; ứng dụng giữ nguyên dữ liệu.");
                VerifyProfile(cn);
                progress?.Report("Đang kiểm tra cấu trúc bảng…");
                int core = CountTables(cn, Core);
                int added = CountTables(cn, NewTables);
                if (core == 0 && added == 0)
                {
                    if (!canCreateSchema || Convert.ToInt32(Scalar(cn, null, "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0")) != 0)
                        throw new InvalidOperationException("Catalog có bảng của hệ thống khác. Hãy chọn cơ sở vận hành.");
                    Script(cn, "02_CreateTables.sql", endpoint.Catalog);
                }
                else if (core != Core.Length)
                    throw new InvalidOperationException("Thiếu bảng nghiệp vụ lõi. Cần đối chiếu bản sao lưu trước khi tiếp tục.");

                Script(cn, "06_KiemTraCauTruc.sql", endpoint.Catalog, coreOnly: true);
                if (added < NewTables.Length)
                {
                    if (!fresh) BackupBeforeMigration(cn, progress);
                    if (added == 0) Script(cn, "03_MigrationVanHanh.sql", endpoint.Catalog);
                    else Script(cn, "05_BoSungBangAnToan.sql", endpoint.Catalog);
                }

                progress?.Report("Đang cập nhật phiên bản dữ liệu…");
                Script(cn, "06_KiemTraCauTruc.sql", endpoint.Catalog);
                if (!HasCurrentVersion(cn)) Script(cn, "07_PhienBan.sql", endpoint.Catalog);
                Verify(cn);
                RequireUsage(cn);
            }
        }

        private static int CountTables(SqlConnection cn, IEnumerable<string> expected)
        {
            var tables = Table(cn, null, "SELECT name FROM sys.tables WHERE schema_id=SCHEMA_ID(N'dbo')");
            var found = new HashSet<string>(tables.Rows.Cast<System.Data.DataRow>().Select(r => (string)r[0]), StringComparer.Ordinal);
            return expected.Count(found.Contains);
        }

        private static bool HasCurrentVersion(SqlConnection cn)
        {
            if (CountTables(cn, new[] { "PhienBanCoSo" }) == 0) return false;
            int version = Convert.ToInt32(Scalar(cn, null, "SELECT PhienBan FROM dbo.PhienBanCoSo WHERE Id=1"));
            if (version != Version)
                throw new InvalidOperationException("Phiên bản cơ sở dữ liệu không phù hợp. Kiểm tra bản cập nhật ứng dụng.");
            return true;
        }

        private static void Verify(SqlConnection cn)
        {
            if (!HasCurrentVersion(cn))
                throw new InvalidOperationException("Cơ sở dữ liệu chưa có thông tin phiên bản.");
            Script(cn, "06_KiemTraCauTruc.sql", cn.Database);
            VerifyProfile(cn);
            if (CountTables(cn, new[] { "GoiChuyenDuLieu" }) != 1)
                throw new InvalidOperationException("Thiếu bảng nhật ký gói chuyển máy. Hãy kiểm tra bản sao lưu.");
        }

        private static void VerifyProfile(SqlConnection cn)
        {
            bool marked=CountTables(cn,new[] { "NguonDuLieu" })==1 && DemoBootstrap.HasDemoSource(cn);
            if (!SqlConnectionSettings.Demonstration && marked)
                throw new InvalidOperationException("Catalog có dữ liệu trình diễn. Hãy chọn profile trình diễn.");
            if (SqlConnectionSettings.Demonstration && !marked &&
                !string.Equals(cn.Database,SqlConnectionSettings.DemoDatabase,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Catalog tên riêng chỉ dùng trong profile trình diễn khi có dấu nguồn trình diễn.");
        }

        private static void RequireUsage(SqlConnection cn)
        {
            if (Convert.ToInt32(Scalar(cn, null, @"SELECT CASE WHEN
                HAS_PERMS_BY_NAME(N'dbo.TaiKhoan','OBJECT','SELECT')=1
                AND HAS_PERMS_BY_NAME(N'dbo.ThongTinCoSo','OBJECT','SELECT')=1
                AND HAS_PERMS_BY_NAME(N'dbo.DatSan','OBJECT','INSERT')=1
                AND HAS_PERMS_BY_NAME(N'dbo.HoaDon','OBJECT','INSERT')=1 THEN 1 ELSE 0 END")) != 1)
                throw new InvalidOperationException("Tài khoản Windows thiếu quyền đọc hoặc ghi các bảng nghiệp vụ.");
        }

        // LocalDB instances under one Windows account may share the default
        // physical file directory. A new catalog must never reuse an existing MDF/LDF.
        private static void CreateDatabase(SqlConnection cn, string catalog)
        {
            bool localDb = Convert.ToInt32(Scalar(cn, null,
                "SELECT CASE WHEN SERVERPROPERTY('IsLocalDB')=1 THEN 1 ELSE 0 END")) == 1;
            if (!localDb)
            {
                Script(cn, "01_CreateDatabase.sql", catalog);
                return;
            }

            // LocalDB runs as the current Windows user. Keep a unique storage
            // directory outside the project, separate from XML working data.
            string directory = Path.Combine(XmlHelper.WorkDir, "LocalDB", Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(directory); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                throw new InvalidOperationException("Không thể tạo thư mục lưu dữ liệu LocalDB: " + directory, error);
            }
            string dataFile = Path.Combine(directory, "QLSC.mdf");
            string logFile = Path.Combine(directory, "QLSC_log.ldf");
            // Do not attach, overwrite or delete existing files, even on failure.
            if (File.Exists(dataFile) || File.Exists(logFile))
                throw new InvalidOperationException("Tệp dữ liệu LocalDB đã tồn tại; chưa tạo cơ sở dữ liệu.");
            string sql = "CREATE DATABASE [" + catalog.Replace("]", "]]") + "]" +
                " ON PRIMARY (NAME=N'QLSC_Data', FILENAME=" + SqlStringLiteral(dataFile) + ")" +
                " LOG ON (NAME=N'QLSC_Log', FILENAME=" + SqlStringLiteral(logFile) + ")" +
                " COLLATE Latin1_General_100_CI_AS;";
            using (var command = new SqlCommand(sql, cn))
            {
                command.CommandTimeout = 120;
                command.ExecuteNonQuery();
            }
        }

        private static string SqlStringLiteral(string value) => "N'" + value.Replace("'", "''") + "'";

        private static void Script(SqlConnection cn, string name, string catalog, bool coreOnly = false)
        {
            var lines = File.ReadAllLines(XmlHelper.Asset("Database", name));
            if (name == "01_CreateDatabase.sql" || name == "02_CreateTables.sql")
                lines = lines.Select(line => line.Replace(SqlConnectionSettings.Database, catalog)).ToArray();
            if (coreOnly)
                lines = lines.Select(line => line.Replace("DECLARE @coreOnly bit = 0;", "DECLARE @coreOnly bit = 1;")).ToArray();
            SqlConnectionSettings.RunSqlScript(cn, lines);
        }

        private static void BackupBeforeMigration(SqlConnection cn, IProgress<string> progress)
        {
            progress?.Report("Đang sao lưu và xác minh trước migration…");
            var directory = Convert.ToString(Scalar(cn, null, @"SELECT COALESCE(
                CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath')),
                CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultDataPath')))"));
            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException("Không xác định được thư mục sao lưu SQL; chưa thực hiện migration.");
            string path = directory.TrimEnd('\\', '/') + (directory.Contains("\\") ? "\\" : "/") +
                "QLSanCauLong_PreMigration_" + Guid.NewGuid().ToString("N") + ".bak";
            using (var command = new SqlCommand(@"DECLARE @db sysname=DB_NAME();
                BACKUP DATABASE @db TO DISK=@path WITH COPY_ONLY,CHECKSUM;
                RESTORE VERIFYONLY FROM DISK=@path WITH CHECKSUM;", cn))
            {
                command.Parameters.Add(P("path", path));
                command.CommandTimeout = 300;
                command.ExecuteNonQuery();
            }
        }
    }
}
