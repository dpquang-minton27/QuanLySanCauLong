using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.XML
{
    internal sealed class CommitResult
    {
        internal readonly string Id;
        internal readonly string Warning;

        internal CommitResult(string id, string warning)
        {
            Id = id;
            Warning = warning;
        }
    }

    internal static class DataSyncService
    {
        internal static XmlDocument Snapshot(Entity entity)
        {
            if (!Entity.Workspace.Contains(entity)) throw new InvalidOperationException("Bảng không được hỗ trợ.");
            return Read(cn =>
            {
                SessionManager.Require(cn, null, entity.AdminOnly);
                return Snapshot(cn, null, entity);
            });
        }

        internal static XmlDocument Snapshot(SqlConnection cn, SqlTransaction tx, Entity entity)
            => XmlHelper.FromTable(entity, Table(cn, tx, entity.Query));

        internal static string Export(Entity entity, XmlDocument doc)
        {
            if (!Entity.Workspace.Contains(entity) || entity == Entity.Accounts)
                throw new InvalidOperationException("Bảng này không được xuất XML.");
            Read(cn => SessionManager.Require(cn, null, entity.AdminOnly));
            XsdValidator.Validate(entity, doc);
            var path = Path.Combine(XmlHelper.DataWorkDir, "Data", entity.Name + "_" + Guid.NewGuid().ToString("N") + ".xml");
            XmlHelper.Save(doc, path);
            return path;
        }

        internal static CommitResult Change(Entity entity, string originalKey, object[] values)
        {
            RequireEditable(entity);
            Write((cn, tx) =>
            {
                SessionManager.Require(cn, tx, entity != Entity.Customers);
                var original = Snapshot(cn, tx, entity);
                var draft = (XmlDocument)original.CloneNode(true);
                var root = draft.DocumentElement;
                var previous = originalKey == null ? null : XPathHelper.Rows(entity, draft,
                    entity.Key + "=" + XPathHelper.Literal(originalKey)).Cast<XmlElement>().SingleOrDefault();
                if (originalKey != null && previous == null)
                    throw new InvalidOperationException("Bản ghi đã được xóa. Hãy làm mới danh sách.");

                if (values == null) root.RemoveChild(previous);
                else
                {
                    var replacement = XmlHelper.Element(draft, entity, values);
                    if (previous == null) root.AppendChild(replacement);
                    else
                    {
                        if (replacement[entity.Key].InnerText != originalKey)
                            throw new InvalidOperationException("Mã bản ghi không thể đổi.");
                        root.ReplaceChild(replacement, previous);
                    }
                }
                Apply(cn, tx, entity, original, draft);
                return 0;
            });
            return Refresh(entity, originalKey);
        }

        internal static CommitResult Synchronize(Entity entity, XmlDocument baseline, XmlDocument draft)
        {
            RequireEditable(entity);
            if (baseline == null) throw new InvalidOperationException("Cần lấy XML gốc từ SQL trước khi đồng bộ.");
            XsdValidator.Validate(entity, draft);
            Write((cn, tx) =>
            {
                var actor = SessionManager.Require(cn, tx, true);
                var current = Snapshot(cn, tx, entity);
                if (current.DocumentElement.OuterXml != baseline.DocumentElement.OuterXml)
                    throw new InvalidOperationException("SQL đã thay đổi từ lúc mở XML. Hãy làm mới rồi áp dụng lại bản chỉnh sửa.");
                Apply(cn, tx, entity, current, draft);
                QuanLySanCauLong.BUS.VanHanhBUS.Audit(cn,tx,"Đồng bộ XML",entity.Name,actor.User);
                return 0;
            });
            return Refresh(entity, null);
        }

        private static void RequireEditable(Entity entity)
        {
            if (!Entity.Workspace.Contains(entity) || !entity.Editable)
                throw new InvalidOperationException("Chỉ đồng bộ danh mục sân, khách hàng và nhân viên.");
        }

        private static Dictionary<string, XmlElement> Index(Entity entity, XmlDocument doc)
            => XPathHelper.Rows(entity, doc).Cast<XmlElement>()
                .ToDictionary(node => node[entity.Key].InnerText, StringComparer.Ordinal);

        internal static void Apply(SqlConnection cn, SqlTransaction tx, Entity entity, XmlDocument before, XmlDocument draft)
        {
            XsdValidator.Validate(entity, draft);
            var oldRows = Index(entity, before);
            var newRows = Index(entity, draft);

            foreach (var item in newRows)
            {
                var node = item.Value;
                XmlElement prior;
                if (oldRows.TryGetValue(item.Key, out prior) &&
                    entity.Fields.All(field => prior[field].InnerText == node[field].InnerText)) continue;

                foreach (var field in entity.Fields)
                {
                    string value = node[field].InnerText;
                    if ((field == entity.Key && !Regex.IsMatch(value, @"\A[A-Z0-9_-]{1,10}\z")) ||
                        (field == "SoDienThoai" && (!Regex.IsMatch(value, @"\A0[0-9]{9,10}\z") ||
                            (!DAL.SqlConnectionSettings.Demonstration && value == "0000000000"))) ||
                        (field != "DiaChi" && string.IsNullOrWhiteSpace(value)))
                        throw new InvalidOperationException("Giá trị không hợp lệ tại trường " + field + ".");
                }
                if (entity == Entity.Courts && node["TrangThai"].InnerText == "BaoTri" &&
                    Convert.ToInt32(Scalar(cn, tx, @"SELECT COUNT(*) FROM dbo.DatSan WHERE MaSan=@id
                        AND (TrangThai=N'DangSuDung' OR (TrangThai=N'DaDat' AND ThoiGianKetThuc>SYSDATETIME()))",
                        P("id", item.Key))) != 0)
                    throw new InvalidOperationException("Sân " + item.Key + " còn lịch đặt hoặc đang sử dụng.");

                var parameters = entity.Fields.Select(field => P(field, Parse(node, field))).ToArray();
                // Tên bảng/cột chỉ lấy từ Entity được định nghĩa trong mã nguồn.
                var fields = entity.Fields.Select(field => "[" + field + "]");
                if (prior == null)
                    Execute(cn, tx, "INSERT dbo." + entity.Name + " (" + string.Join(",", fields) + ") VALUES (" +
                        string.Join(",", entity.Fields.Select(field => "@" + field)) + ")", parameters);
                else
                    Execute(cn, tx, "UPDATE dbo." + entity.Name + " SET " +
                        string.Join(",", entity.Fields.Skip(1).Select(field => "[" + field + "]=@" + field)) +
                        " WHERE [" + entity.Key + "]=@" + entity.Key, parameters);
            }

            foreach (string id in oldRows.Keys.Except(newRows.Keys))
                Execute(cn, tx, "DELETE dbo." + entity.Name + " WHERE [" + entity.Key + "]=@id", P("id", id));
        }

        private static object Parse(XmlElement row, string field)
            => field == "DonGia" ? (object)XmlConvert.ToDecimal(row[field].InnerText) : row[field].InnerText;

        internal static CommitResult Refresh(Entity entity, string id)
        {
            if (entity == Entity.Accounts) return new CommitResult(id, null);
            try
            {
                Write((cn, tx) =>
                {
                    SessionManager.Require(cn, tx, entity.AdminOnly);
                    XmlHelper.Save(Snapshot(cn, tx, entity),
                        Path.Combine(XmlHelper.DataWorkDir, "Data", entity.Name + ".xml"));
                    return 0;
                });
                return new CommitResult(id, null);
            }
            catch (SystemException)
            {
                return new CommitResult(id, "SQL đã ghi thành công, nhưng chưa làm mới được tệp XML. Hãy xuất lại từ SQL.");
            }
        }
    }
}
