"""Independent fixture checks and source contract checks. Does not execute C# or SQL Server."""
from collections import Counter
from datetime import date, datetime, timedelta
from pathlib import Path
import re
import unittest
from lxml import etree as E

ROOT=Path(__file__).resolve().parents[1]
APP=ROOT/"QuanLySanCauLong"
SEED=date(2000,6,5)

def source(path):
    return (APP/path).read_text(encoding="utf-8-sig")

def items(table):
    return E.parse(str(APP/"DemoData"/f"{table}.xml")).getroot()

def stamp(value):
    return datetime.fromisoformat(value)

class Verified(unittest.TestCase):
    def test_v01_booking_half_open_boundaries(self):
        def overlaps(a,b,c,d): return a<d and b>c
        self.assertEqual([overlaps(a,b,10,20) for a,b in [(10,20),(9,11),(19,22),(12,14),(5,21),(1,10),(20,23)]],
                         [True,True,True,True,True,False,False])
        self.assertIn("start < otherEnd && end > otherStart",source("Helpers/BookingRules.cs"))
        self.assertIn("@start<ThoiGianKetThuc AND @end>ThoiGianBatDau",source("BUS/DatSanBUS.cs"))
        self.assertIn("LockOwner='Transaction'",source("DAL/DatabaseHelper.cs"))

    def test_v02_checkin_and_import_use_sql_clock(self):
        rules=source("Helpers/BookingRules.cs")
        self.assertIn("now<start",rules)
        self.assertIn("now>=end",rules)
        booking=source("BUS/DatSanBUS.cs")
        self.assertIn('BookingRules.ValidateCheckIn((DateTime)row["ThoiGianBatDau"]',booking)
        self.assertIn('var now = Clock(cn);',booking)
        imported=source("BUS/NhapDuLieuBUS.cs")
        self.assertIn("start>now",imported)
        self.assertEqual(imported.count("SELECT SYSDATETIME()"),1)

    def test_v03_money_consistency_preserves_legacy_receipts(self):
        imported=source("BUS/NhapDuLieuBUS.cs")
        self.assertIn("SELECT 1 FROM dbo.ChiTietGiaDatSan WHERE MaDatSan=@id",imported)
        self.assertIn("total!=VanHanhBUS.Total",imported)
        bundle=source("XML/BootstrapPackage.cs")
        self.assertIn("g.Tong<>h.TongTien",bundle)
        self.assertNotIn("g.Tong IS NULL OR g.Tong<>h.TongTien",bundle)
        self.assertIn("h.NgayThanhToan>CONVERT(datetime2(0),SYSDATETIME())",bundle)

    def test_v04_seed_calendar_boundaries(self):
        bookings=[(r.findtext("MaDatSan"),r.findtext("MaSan"),stamp(r.findtext("ThoiGianBatDau")),
                   stamp(r.findtext("ThoiGianKetThuc")),r.findtext("TrangThai")) for r in items("DatSan")]
        invoices={r.findtext("MaDatSan"):stamp(r.findtext("NgayThanhToan")) for r in items("HoaDon")}
        for day in (date(2027,1,1),date(2027,12,31),date(2028,2,29),date(2028,3,1),date(2028,6,30)):
            for hour,minute in ((0,0),(4,59),(5,0),(17,30),(22,59),(23,59)):
                with self.subTest(day=day,clock=(hour,minute)):
                    now=datetime.combine(day,datetime.min.time()).replace(hour=hour,minute=minute)
                    delta=day-(SEED+timedelta(days=day.weekday()))
                    self.assertEqual(delta.days%7,0)
                    active=Counter()
                    included=0
                    for key,court,ref_start,ref_end,state in bookings:
                        start,end=ref_start+delta,ref_end+delta
                        if not day-timedelta(days=90)<=start.date()<=day+timedelta(days=14): continue
                        included+=1
                        if state=="DaHuy":
                            self.assertNotIn(key,invoices)
                        elif start<=now<end:
                            active[court]+=1
                        elif key in invoices and end+timedelta(minutes=4)<=now:
                            self.assertLessEqual(invoices[key]+delta,now)
                    self.assertTrue(1800<=included<=2500)
                    self.assertTrue(all(count<=1 for count in active.values()))

    def test_v05_legacy_migration_does_not_override_disabled_or_edited(self):
        migration=source("XML/DemoBootstrap.cs")
        self.assertIn("AND t.TrangThai=1 AND n.ChucVu=@title",migration)
        self.assertIn("IS NOT NULL",migration.upper().replace("!= NULL","IS NOT NULL"))
        self.assertIn('P("source",Source))==null',migration)
        self.assertIn("LegacyAccountNotice=pending>0",migration)
        self.assertNotIn("SET MatKhauHash=",migration)
        self.assertIn("SELECT 1 FROM dbo.TaiKhoan WHERE TenDangNhap=@user",migration)

    def test_v06_phone_absence_in_demo_and_search(self):
        for name in ("KhachHangBUS","NhanVienBUS"):
            code=source(f"BUS/{name}.cs")
            self.assertIn("XPathHelper.ContainsPhone(term)",code)
            self.assertIn('Demonstration && string.IsNullOrWhiteSpace(phone)',code)
        expr="//*[SoDienThoai!='0000000000' and contains(SoDienThoai,$term)]"
        self.assertFalse(items("KhachHang").xpath(expr,term="000"))
        self.assertIn('SoDienThoai!=\'0000000000\'',source("XML/XPathHelper.cs"))
        self.assertIn('!DAL.SqlConnectionSettings.Demonstration && value == "0000000000"',source("XML/DataSyncService.cs"))

    def test_v07_report_schema_render_and_escaping(self):
        for original,node_key in (("DatSan","MaDatSan"),("HoaDon","MaHD")):
            old=E.fromstring(E.tostring(items(original)[1]))
            if original=="DatSan":
                for tag in ("KetThucSuDung",):
                    extra=old.find(tag)
                    if extra is not None: old.remove(extra)
            old.tag="BaoCao"+original
            root=E.Element("DanhSachBaoCao"+original)
            root.append(old)
            for tag,name in (("TenKhach","Khách <b>abc</b>"),("TenSan","Sân thủ công"),("TenNhanVien","Quản trị trình diễn")):
                E.SubElement(old,tag).text=name
            if original=="DatSan":
                E.SubElement(old,"TrangThaiHienThi").text="Chờ thanh toán"
                E.SubElement(old,"TongTien").text="120000"
            validator=E.XMLSchema(E.parse(str(APP/"Schema"/f"BaoCao{original}.xsd")))
            validator.assertValid(root)
            xsl=E.XSLT(E.parse(str(APP/"XSLT"/f"{original}.xslt")))
            render=xsl(root,Ma=E.XSLT.strparam(old.findtext(node_key)),BoLoc=E.XSLT.strparam("S01"))
            self.assertEqual(len(render.xpath("//tbody/tr")),1)
            self.assertIn("Khách <b>abc</b>",render.xpath("string(//tbody)"))
            self.assertFalse(render.xpath("//tbody//b"))
            self.assertIn("S01",render.xpath("string(//header)"))
            old.find("TenKhach").text="a"*101
            self.assertFalse(validator.validate(root))

    def test_v08_unsafe_xml_and_bad_xsd_order(self):
        for entity in ("SanCauLong","NhanVien","DatSan"):
            schema=E.XMLSchema(E.parse(str(APP/"Schema"/f"Bootstrap_{entity}.xsd")))
            sheet=E.fromstring(E.tostring(items(entity)[:1][0]))
            root=E.Element("DanhSach"+entity)
            root.append(sheet)
            schema.assertValid(root)
            leaf=sheet[0]
            sheet.remove(leaf)
            sheet.append(leaf)
            self.assertFalse(schema.validate(root))
        self.assertIn("DtdProcessing = DtdProcessing.Prohibit",source("XML/XmlHelper.cs"))
        self.assertIn("XsltSettings.Default, null",source("XML/XsltHelper.cs"))

    def test_v09_timeline_short_slot_and_isolated_harness_contract(self):
        t=source("GUI/FrmLichDatSan.cs")
        self.assertNotIn("DateTime.Now",t)
        self.assertIn("EndOfCell(begin)-begin<hours.Step",t)
        self.assertIn("cell.Tag=visible.Length>1",t)
        self.assertIn("if(begin<DatSanBUS.ServerNow())",t)
        windows=(ROOT/"Tests"/"Check-Windows.ps1").read_text()
        self.assertIn("QLSCVerify_",windows)
        self.assertIn("--demo-isolated",windows)
        self.assertIn("database_id>4",(ROOT/"Tests"/"WindowsIntegration.cs").read_text())

    def test_v10_operating_catalog_isolation_and_enrichment_parameter(self):
        init=source("DAL/DatabaseInitializer.cs")
        self.assertGreaterEqual(init.count("VerifyProfile(cn)"),2)
        self.assertIn("!SqlConnectionSettings.Demonstration && marked",init)
        self.assertIn('!string.Equals(cn.Database,SqlConnectionSettings.DemoDatabase',init)
        self.assertIn('SqlDbType.Xml',source("DAL/DatabaseHelper.cs"))
        for item in ("DatSan","HoaDon"):
            self.assertIn("@keys.nodes",source(f"BUS/{item}BUS.cs"))
        self.assertNotIn("var all=Search(",source("BUS/HoaDonBUS.cs"))

if __name__=="__main__":
    unittest.main(verbosity=2)
