using System;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Schema;
using QuanLySanCauLong.Models;

namespace QuanLySanCauLong.XML
{
    internal static class XsdValidator
    {
        internal static void Validate(Entity entity, XmlDocument doc)
        {
            if (doc.DocumentElement == null || doc.DocumentElement.Name != entity.Root ||
                doc.DocumentElement.NamespaceURI.Length != 0)
                throw new InvalidOperationException("Phần tử gốc phải là " + entity.Root + " và không dùng namespace.");
            var schemas = new XmlSchemaSet { XmlResolver = null };
            using (var reader = XmlReader.Create(XmlHelper.Asset("Schema", entity.Name + ".xsd"), XmlHelper.SafeReader()))
                schemas.Add(null, reader);
            doc.Schemas = schemas;
            var errors = new List<string>();
            doc.Validate((sender, e) =>
            {
                if (errors.Count>=12) return;
                var source=(e.Exception as XmlSchemaValidationException)?.SourceObject as XmlNode;
                string where=source==null ? "" : " <"+source.Name+">";
                errors.Add(where.Length==0 ? e.Message : where+" · "+e.Message);
            });
            if (errors.Count > 0)
                throw new InvalidOperationException("XML không hợp lệ theo lược đồ " + entity.Name + ":\n" + string.Join("\n", errors));
        }
    }
}
