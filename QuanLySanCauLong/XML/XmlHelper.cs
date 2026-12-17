using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using QuanLySanCauLong.Models;

namespace QuanLySanCauLong.XML
{
    internal static class XmlHelper
    {
        internal static readonly string WorkDir = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "QuanLySanCauLong");
        internal static string DataWorkDir
        {
            get
            {
                var endpoint = DAL.SqlConnectionSettings.Server.ToUpperInvariant() + "|" + DAL.SqlConnectionSettings.Catalog.ToUpperInvariant();
                using (var hash = System.Security.Cryptography.SHA256.Create())
                {
                    var key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(endpoint))).Replace("-", "");
                    return Path.Combine(WorkDir, "Connections", key);
                }
            }
        }

        internal static string Asset(string directory, string name) => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, directory, name);

        internal static XmlReaderSettings SafeReader() => new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 16 * 1024 * 1024,
            IgnoreWhitespace = true
        };

        internal static XmlDocument Read(string text)
        {
            var doc = new XmlDocument { XmlResolver = null };
            using (var input = new StringReader(text))
            using (var reader = XmlReader.Create(input, SafeReader())) doc.Load(reader);
            return doc;
        }

        internal static string Format(object value)
        {
            if (value is DateTime) return XmlConvert.ToString((DateTime)value, "yyyy-MM-dd'T'HH:mm:ss");
            if (value is bool) return XmlConvert.ToString((bool)value);
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        internal static XmlDocument Create(Entity entity)
        {
            var doc = new XmlDocument { XmlResolver = null };
            doc.AppendChild(doc.CreateXmlDeclaration("1.0", "utf-8", null));
            doc.AppendChild(doc.CreateElement(entity.Root));
            return doc;
        }

        internal static XmlElement Element(XmlDocument doc, Entity entity, params object[] values)
        {
            if (values.Length != entity.Fields.Length) throw new ArgumentException("Số trường không khớp.");
            var row = doc.CreateElement(entity.Name);
            for (int i = 0; i < values.Length; i++)
            {
                var item = doc.CreateElement(entity.Fields[i]);
                item.InnerText = Format(values[i]);
                row.AppendChild(item);
            }
            return row;
        }

        internal static XmlDocument FromTable(Entity entity, DataTable table)
        {
            var doc = Create(entity);
            foreach (DataRow row in table.Rows)
                doc.DocumentElement.AppendChild(Element(doc, entity, entity.Fields.Select(field => row[field]).ToArray()));
            XsdValidator.Validate(entity, doc);
            return doc;
        }

        internal static DataTable ToTable(Entity entity, XmlDocument doc, XmlNodeList matches = null)
        {
            var result = new DataTable(entity.Name);
            foreach (string field in entity.Fields) result.Columns.Add(field);
            foreach (XmlNode row in matches ?? doc.SelectNodes("/" + entity.Root + "/" + entity.Name))
                result.Rows.Add(entity.Fields.Select(field => (object)(row[field]?.InnerText ?? "")).ToArray());
            return result;
        }

        internal static XmlDocument Subset(Entity entity, XmlDocument source, XmlNodeList matches)
        {
            var result = Create(entity);
            foreach (XmlNode row in matches)
            {
                if (row.ParentNode != source.DocumentElement || row.Name != entity.Name || row.NodeType != XmlNodeType.Element)
                    throw new InvalidOperationException("Hãy chọn các phần tử bản ghi để xuất HTML.");
                result.DocumentElement.AppendChild(result.ImportNode(row, true));
            }
            return result;
        }

        internal static string Text(XmlDocument doc)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true }))
                    doc.Save(writer);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        internal static void Save(XmlDocument doc, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, Text(doc), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
