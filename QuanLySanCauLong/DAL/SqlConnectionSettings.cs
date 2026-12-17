using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security;
using Microsoft.Win32;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.DAL
{
    internal static class SqlConnectionSettings
    {
        internal const string Database = "QLSanCauLong_VanHanh";
        internal const string DemoDatabase = "QLSanCauLong_TrinhDien";
        private static bool demonstration;
        internal static bool Demonstration
        {
            get => demonstration;
            set
            {
                if (demonstration==value) return;
                demonstration=value;
                Current=null;
                PreferenceWarning=null;
            }
        }
        internal static string DefaultCatalog => Demonstration ? DemoDatabase : Database;
        internal static string ProfileLabel => Demonstration ? "Dữ liệu trình diễn" : "Dữ liệu vận hành";
        private static string SettingsFile => Path.Combine(XmlHelper.WorkDir,
            Demonstration ? "SqlServerTrinhDien.txt" : "SqlServerVanHanh.txt");

        internal static bool CatalogIsAllowed(string catalog) =>
            Demonstration ? !string.Equals(catalog,Database,StringComparison.OrdinalIgnoreCase) :
                !string.Equals(catalog,DemoDatabase,StringComparison.OrdinalIgnoreCase);

        internal static string Current { get; private set; }
        internal static string Catalog => Current == null ? DefaultCatalog : new SqlConnectionStringBuilder(Current).InitialCatalog;
        internal static string Server => Current == null ? "" : new SqlConnectionStringBuilder(Current).DataSource;

        internal static IEnumerable<SqlConnectionStringBuilder> PreferredConnections()
        {
            string[] saved = Array.Empty<string>();
            try { if (File.Exists(SettingsFile)) saved = File.ReadAllLines(SettingsFile); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            if (saved.Length > 0)
            {
                SqlConnectionStringBuilder prior = null;
                try { prior = new SqlConnectionStringBuilder(ConnectionString(saved[0], saved.Length > 1 ? saved[1] : DefaultCatalog)); }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { }
                if (prior != null && CatalogIsAllowed(prior.InitialCatalog)) yield return prior;
            }
            string configured = ConfigurationManager.ConnectionStrings["QLSanCauLong"]?.ConnectionString;
            SqlConnectionStringBuilder admin = null;
            if (!string.IsNullOrWhiteSpace(configured))
            {
                try { admin = new SqlConnectionStringBuilder(configured); }
                catch (ArgumentException) { }
            }
            if (admin != null && admin.IntegratedSecurity && !string.IsNullOrWhiteSpace(admin.DataSource)
                && !string.IsNullOrWhiteSpace(admin.InitialCatalog) && CatalogIsAllowed(admin.InitialCatalog)) yield return admin;
        }

        internal static string[] LocalServers(bool includeLocalDb)
        {
            var servers = new List<string>();
            if (includeLocalDb && HasLocalDb()) servers.Add(@"(localdb)\MSSQLLocalDB");
            servers.Add(@".\SQLEXPRESS");
            servers.Add(".");
            var views = Environment.Is64BitOperatingSystem
                ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new[] { RegistryView.Registry32 };
            foreach (var view in views)
            {
                try
                {
                    using (var registry = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var sql = registry.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL"))
                    {
                        foreach (string instance in sql?.GetValueNames() ?? Array.Empty<string>())
                        {
                            if (instance.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase)) servers.Add(".");
                            else if (instance.Length > 0) servers.Add(@".\" + instance);
                        }


                    }
                }
                catch (Exception error) when (error is SecurityException || error is UnauthorizedAccessException || error is IOException)
                {
                    // Registry có thể bị giới hạn. Vẫn cho phép thử các tên mặc định hoặc nhập tên máy chủ.
                }
            }
            return servers.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal static bool HasLocalDb()
        {
            var views = Environment.Is64BitOperatingSystem
                ? new[] { RegistryView.Registry64, RegistryView.Registry32 }
                : new[] { RegistryView.Registry32 };
            foreach (var view in views)
            {
                try
                {
                    using (var registry = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var installed = registry.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions"))
                        if (installed != null && installed.SubKeyCount > 0) return true;
                }
                catch (Exception e) when (e is SecurityException || e is UnauthorizedAccessException || e is IOException) { }
            }
            return false;
        }

        internal static void Use(string server, string catalog, bool remember = true)
        {
            if (!CatalogIsAllowed(catalog)) throw new InvalidOperationException("Tên catalog không thuộc profile đang chọn.");
            Current = ConnectionString(server, catalog);
            PreferenceWarning = null;
            if (remember) StoreSelection(server, catalog);
        }

        internal static string PreferenceWarning { get; private set; }

        private static void StoreSelection(string server, string catalog)
        {
            PreferenceWarning = null;
            try { SaveServer(server.Trim(), catalog.Trim()); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                PreferenceWarning = "Đã kết nối. Chưa lưu được lựa chọn cho lần mở sau.";
            }
        }

        private static void SaveServer(string server,string catalog)
        {
            Directory.CreateDirectory(XmlHelper.WorkDir);
            string temp = SettingsFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, new[] { server,catalog });
                if (File.Exists(SettingsFile)) File.Replace(temp, SettingsFile, null);
                else File.Move(temp, SettingsFile);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        internal static string ConnectionString(string server, string catalog = Database, int timeout = 12, bool pooling = true)
        {
            server = server.Trim();
            catalog = catalog.Trim();
            if (catalog.Length<1 || catalog.Length>128 || catalog.Any(char.IsControl))
                throw new InvalidOperationException("Tên cơ sở dữ liệu không hợp lệ.");
            if (server.Length == 0 || server.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
                throw new InvalidOperationException("Hãy chọn hoặc nhập tên máy chủ SQL.");
            return new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = catalog,
                IntegratedSecurity = true,
                ConnectTimeout = timeout,
                Pooling = pooling,
                ApplicationName = Database
            }.ConnectionString;
        }

        internal static void PrepareDatabase(string server, string catalog)
        {
            if (catalog != Database && !System.Text.RegularExpressions.Regex.IsMatch(catalog, @"\AQLSanCauLong_Test_[A-Za-z0-9]{8,32}\z"))
                throw new InvalidOperationException("Tên cơ sở dữ liệu khởi tạo không hợp lệ.");
            DatabaseInitializer.Ensure(new DatabaseEndpoint(server, catalog), null);
        }

        internal static void CompleteSetup(string server, string catalog, bool remember, Action<SqlConnection, SqlTransaction> initialize)
        {
            using (var cn = new SqlConnection(ConnectionString(server,catalog)))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    if (Convert.ToInt32(DatabaseHelper.Scalar(cn, tx, "SELECT COUNT(*) FROM dbo.TaiKhoan WITH (UPDLOCK,HOLDLOCK)")) != 0)
                        throw new InvalidOperationException("Hệ thống đã có tài khoản. Hãy kết nối và đăng nhập.");
                    initialize(cn, tx);
                    tx.Commit();
                }
            }
            if (remember)
            {
                // SQL đã commit. Cho phép tiếp tục phiên nếu hồ sơ Windows không ghi được.
                Current = ConnectionString(server,catalog);
                StoreSelection(server,catalog);
            }
            else Current = ConnectionString(server,catalog);
        }

        internal static void RunSqlScript(SqlConnection cn, string[] lines)
        {
            var batch = new System.Text.StringBuilder();
            for (int i = 0; i <= lines.Length; i++)
            {
                // Bộ script cài đặt chỉ dùng GO đứng riêng để phân cách batch.
                if (i != lines.Length && !lines[i].Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
                {
                    batch.AppendLine(lines[i]);
                    continue;
                }
                string sql = batch.ToString();
                batch.Clear();
                if (!string.IsNullOrWhiteSpace(sql))
                {
                    using (var command = new SqlCommand(sql, cn))
                    {
                        command.CommandTimeout = 90;
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        internal static string Describe(SqlException error)
        {
            switch (error.Number)
            {
                case 208:
                case 911:
                case 4060:
                    return "Chưa truy cập được QLSanCauLong hoặc cơ sở dữ liệu chưa được thiết lập (SQL " + error.Number + ").";
                case 229:
                case 262:
                case 916:
                case 15247:
                case 18456:
                    return "Tài khoản Windows hiện tại chưa có quyền kết nối, sử dụng hoặc tạo cơ sở dữ liệu (SQL " + error.Number + ").";
                case 51001:
                case 51002:
                case 51003:
                    return error.Message;
                default:
                    return "Không kết nối hoặc thiết lập được SQL Server (SQL " + error.Number + "). Kiểm tra tên máy chủ và dịch vụ SQL Server.";
            }
        }
    }
}
