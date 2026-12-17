using System;
using System.Data;
using System.Collections.Generic;
using System.Xml;
using System.Data.SqlClient;

namespace QuanLySanCauLong.DAL
{
    internal static class DatabaseHelper
    {
        internal static SqlParameter P(string name, object value)
        {
            return new SqlParameter("@" + name, value ?? DBNull.Value);
        }

        internal static SqlParameter Ids(IEnumerable<string> keys)
        {
            var xml=new XmlDocument { XmlResolver=null };
            var root=xml.CreateElement("ids");
            xml.AppendChild(root);
            foreach(var key in keys)
            {
                var element=xml.CreateElement("id");
                element.InnerText=key;
                root.AppendChild(element);
            }
            return new SqlParameter("@keys",SqlDbType.Xml) { Value=xml.OuterXml };
        }

        private static SqlConnection Open()
        {
            string configured = SqlConnectionSettings.Current;
            if (configured == null) throw new InvalidOperationException("Chưa chọn kết nối SQL Server.");
            // Chỉ sử dụng endpoint đã qua kiểm tra phiên bản ở bước khởi động.
            var connection = new SqlConnection(configured);
            try { connection.Open(); return connection; }
            catch { connection.Dispose(); throw; }
        }

        internal static T Read<T>(Func<SqlConnection, T> action)
        {
            using (var connection = Open()) return action(connection);
        }

        internal static T Write<T>(Func<SqlConnection, SqlTransaction, T> action, bool commit = true)
        {
            using (var connection = Open())
            using (var transaction = connection.BeginTransaction())
            {
                // Mọi lượt ghi BUS dùng cùng khóa. Lần đọc kiểm tra luôn diễn ra sau khi lấy khóa.
                Execute(connection, transaction, @"DECLARE @result int;
                    EXEC @result = sys.sp_getapplock @Resource=N'QLSanCauLong:write',
                         @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=8000;
                    IF @result < 0 THROW 51002, N'Ứng dụng đang có thao tác ghi khác. Vui lòng thử lại.', 1;");
                T result = action(connection, transaction);
                if (commit) transaction.Commit();
                else transaction.Rollback();
                return result;
            }
        }

        private static SqlCommand Command(SqlConnection cn, SqlTransaction tx, string sql, SqlParameter[] args)
        {
            var command = new SqlCommand(sql, cn, tx);
            command.Parameters.AddRange(args);
            return command;
        }

        internal static DataTable Table(SqlConnection cn, SqlTransaction tx, string sql, params SqlParameter[] args)
        {
            using (var command = Command(cn, tx, sql, args))
            using (var reader = command.ExecuteReader())
            {
                var table = new DataTable();
                table.Load(reader);
                return table;
            }
        }

        internal static object Scalar(SqlConnection cn, SqlTransaction tx, string sql, params SqlParameter[] args)
        {
            using (var command = Command(cn, tx, sql, args)) return command.ExecuteScalar();
        }

        internal static int Execute(SqlConnection cn, SqlTransaction tx, string sql, params SqlParameter[] args)
        {
            using (var command = Command(cn, tx, sql, args)) return command.ExecuteNonQuery();
        }
    }
}
