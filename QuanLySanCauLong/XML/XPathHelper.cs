using System;
using System.Globalization;
using System.Linq;
using System.Xml;
using QuanLySanCauLong.Models;

namespace QuanLySanCauLong.XML
{
    internal static class XPathHelper
    {
        internal static string Literal(string text)
        {
            if (!text.Contains("'")) return "'" + text + "'";
            if (!text.Contains("\"")) return "\"" + text + "\"";
            return "concat(" + string.Join(", \"'\", ", text.Split('\'').Select(value => "'" + value + "'")) + ")";
        }

        internal static string ContainsText(string field, string text)
        {
            const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬĐÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴ";
            string lower = upper.ToLowerInvariant();
            return $"contains(translate({field},'{upper}','{lower}'),{Literal(text.ToLowerInvariant())})";
        }

        internal static string ContainsPhone(string text)
            => "(SoDienThoai!='0000000000' and contains(SoDienThoai,"+Literal(text)+"))";

        internal static string Day(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal static XmlNodeList Rows(Entity entity, XmlDocument doc, string predicate = "")
            => doc.SelectNodes("/" + entity.Root + "/" + entity.Name + (predicate.Length == 0 ? "" : "[" + predicate + "]"));
    }
}
