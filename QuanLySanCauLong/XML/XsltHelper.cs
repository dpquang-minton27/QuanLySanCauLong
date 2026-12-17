using System;
using System.Diagnostics;
using System.IO;
using System.Xml;
using System.Xml.Xsl;
using QuanLySanCauLong.Models;

namespace QuanLySanCauLong.XML
{
    internal static class XsltHelper
    {
        internal static string Transform(Entity entity, XmlDocument input, string id = "", string filter = "")
        {
            if (entity == Entity.Accounts) throw new InvalidOperationException("Tài khoản chỉ xem trong ứng dụng.");
            XsdValidator.Validate(entity, input);
            if (entity==Entity.Bookings)
            {
                input=XmlHelper.FromTable(Entity.BookingReport,BUS.DatSanBUS.WithDisplayDetails(XmlHelper.ToTable(entity,input)));
                entity=Entity.BookingReport;
            }
            else if (entity==Entity.Invoices)
            {
                input=XmlHelper.FromTable(Entity.InvoiceListReport,BUS.HoaDonBUS.WithDisplayDetails(XmlHelper.ToTable(entity,input)));
                entity=Entity.InvoiceListReport;
            }
            string sheet=entity==Entity.BookingReport ? "DatSan" : entity==Entity.InvoiceListReport ? "HoaDon" : entity.Name;
            var transform = new XslCompiledTransform();
            using (var reader = XmlReader.Create(XmlHelper.Asset("XSLT",sheet+".xslt"), XmlHelper.SafeReader()))
                transform.Load(reader, XsltSettings.Default, null);

            var args = new XsltArgumentList();
            var profile = QuanLySanCauLong.BUS.VanHanhBUS.Profile();
            args.AddParam("TrinhDien","",DAL.SqlConnectionSettings.Demonstration);
            args.AddParam("Ma", "", id ?? "");
            if (entity==Entity.Revenue || entity==Entity.BookingReport || entity==Entity.InvoiceListReport)
                args.AddParam("BoLoc","",filter ?? "");
            args.AddParam("CoSo", "", (string)profile["Ten"]);
            args.AddParam("LapLuc", "", DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            args.AddParam("TieuDe", "", (string)profile["TieuDeHoaDon"]);
            if (entity == Entity.InvoiceDetail)
            {
                var booking = input.SelectSingleNode("/DanhSachChiTietHoaDon/ChiTietHoaDon/MaDatSan")?.InnerText;
                if (!string.IsNullOrEmpty(booking))
                {
                    var lines = new System.Collections.Generic.List<string>();
                    foreach (System.Data.DataRow row in QuanLySanCauLong.BUS.DatSanBUS.PriceDetails(booking).Rows)
                    {
                        lines.Add(((DateTime)row["ThoiGianBatDau"]).ToString("HH:mm") + "–" +
                            ((DateTime)row["ThoiGianKetThuc"]).ToString("HH:mm") + " · " +
                            ((decimal)row["DonGiaApDung"]).ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " đ/giờ");
                    }
                    args.AddParam("ChiTietGia","",string.Join(Environment.NewLine,lines));
                }
            }
            string dir = Path.Combine(XmlHelper.DataWorkDir, "Reports");
            Directory.CreateDirectory(dir);
            string destination = Path.Combine(dir, entity.Name + "_" + Guid.NewGuid().ToString("N") + ".html");
            using (var writer = XmlWriter.Create(destination, transform.OutputSettings))
                transform.Transform(input, args, writer);
            return destination;
        }

        internal static void Open(string path) => Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
