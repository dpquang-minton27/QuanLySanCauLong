from pathlib import Path
from zipfile import ZipFile
import csv
import re
import sqlite3
from hashlib import sha256
import unittest
from lxml import etree as ET

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "QuanLySanCauLong"


class Artifacts(unittest.TestCase):
    def test_01_xml_empty_and_xsd_valid(self):
        files = list((APP / "Data").glob("*.xml"))
        self.assertEqual(len(files), 10)
        for xml in files:
            with self.subTest(xml=xml.name):
                document = ET.parse(str(xml))
                self.assertEqual(len(document.getroot()), 0)
                self.assertEqual(document.xpath("count(/*/*)"), 0.0)
                ET.XMLSchema(ET.parse(str(APP/"Schema"/(xml.stem+".xsd")))).assertValid(document)

    def test_02_runtime_assets(self):
        proj = ET.parse(str(APP/"QuanLySanCauLong.csproj"))
        ns = {"p":"http://schemas.microsoft.com/developer/msbuild/2003"}
        references = proj.xpath("//p:Reference/@Include", namespaces=ns)
        self.assertIn("Microsoft.VisualBasic", references)
        self.assertIn("System.IO.Compression", references)
        self.assertEqual(len(references), len(set(references)))
        units = set(proj.xpath("//p:Compile/@Include",namespaces=ns))
        self.assertEqual(units,{str(p.relative_to(APP)).replace("/","\\") for p in APP.rglob("*.cs")})
        for p in proj.xpath("//p:Content[p:Link]/@Include",namespaces=ns):
            self.assertTrue((APP/p.replace("\\","/")).is_file())
        self.assertFalse((ROOT/"Database"/"03_SeedData.sql").exists())
        self.assertFalse(list((APP/"Reports").glob("*.html")))
        for part in (ROOT/"Database").glob("0[123]*.sql"):
            text=part.read_text(encoding="utf-8-sig")
            self.assertNotIn("INSERT dbo.",text)
            self.assertNotIn("DROP DATABASE",text.upper())
            self.assertNotIn("TRUNCATE TABLE",text.upper())

    def test_03_xslt_empty_reporting(self):
        for sheet in (APP/"XSLT").glob("*.xslt"):
            with self.subTest(xsl=sheet.name):
                xml=ET.parse(str(APP/"Data"/(sheet.stem+".xml")))
                result=ET.XSLT(ET.parse(str(sheet)))(xml,CoSo=ET.XSLT.strparam("KIỂM THỬ"),
                    LapLuc=ET.XSLT.strparam("THỜI ĐIỂM"))
                self.assertFalse(result.xpath("//tbody/tr"))
                self.assertIn("KIỂM THỬ",str(result))
                self.assertIn("THỜI ĐIỂM",str(result))

    def test_04_import_templates(self):
        for p in (APP/"Templates").glob("*.csv"):
            with self.subTest(template=p.stem):
                with p.open(encoding="utf-8-sig") as stream:
                    rows=list(csv.reader(stream))
                self.assertEqual(len(rows),1)
                self.assertGreater(len(rows[0]),3)
                with ZipFile(p.with_suffix(".xlsx")) as book:
                    self.assertIsNone(book.testzip())
                    self.assertIn("xl/workbook.xml",book.namelist())
                root=ET.parse(str(p.with_suffix(".xml")))
                self.assertEqual(len(root.getroot()),0)
                ET.XMLSchema(ET.parse(str(APP/"Schema"/(p.stem+".xsd")))).assertValid(root)
        self.assertEqual(len(list((APP/"Templates").glob("*.xlsx"))),6)


    def test_05_research_package_and_workbook(self):
        research = APP / "Research"
        xml = ET.parse(str(research / "DuongGiaHX.xml"))
        ET.XMLSchema(ET.parse(str(research / "DuongGiaHX.xsd"))).assertValid(xml)
        self.assertEqual([child.tag for child in xml.getroot()], ["Ten","DiaChi","Nguon","Nguon"])
        self.assertNotIn("DonGia",ET.tostring(xml).decode())
        with ZipFile(ROOT / "Documents" / "NguonDuLieuThucTe.xlsx") as book:
            self.assertIsNone(book.testzip())
            self.assertIn("xl/worksheets/sheet1.xml", book.namelist())

    def test_06_xsd_rejects_duplicate_and_type(self):
        schema = ET.XMLSchema(ET.parse(str(APP/"Schema"/"SanCauLong.xsd")))
        row = "<SanCauLong><MaSan>TEST1</MaSan><TenSan>T</TenSan><DonGia>1</DonGia><TrangThai>HoatDong</TrangThai></SanCauLong>"
        def wrap(content):
            return ET.fromstring(("<DanhSachSanCauLong>"+content+"</DanhSachSanCauLong>").encode())
        self.assertTrue(schema.validate(wrap(row)))
        self.assertFalse(schema.validate(wrap(row+row)))
        self.assertFalse(schema.validate(wrap(row.replace(">1<",">sai<"))))
        self.assertFalse(schema.validate(wrap(row.replace("<TenSan>T</TenSan>",""))))

    def test_07_xpath_filters_and_quoted_literal(self):
        doc=ET.XML("<DanhSach><Phi><MaSan>TEST1</MaSan><Ten>A'B&amp;quot;C</Ten><Ngay>2099-05-01T19:00:00</Ngay></Phi></DanhSach>")
        self.assertEqual(doc.xpath("/DanhSach/Phi[MaSan=$court]/MaSan/text()",court="TEST1"),["TEST1"])
        self.assertEqual(doc.xpath("/DanhSach/Phi[starts-with(Ngay,$day)]/Ngay/text()",day="2099-05-01"),["2099-05-01T19:00:00"])
        doc.find(".//Ten").text = "A" + chr(39) + "B" + chr(34) + "C"
        self.assertTrue(doc.xpath("""boolean(/DanhSach/Phi[Ten=concat('A', "'", 'B"C')])"""))
        self.assertFalse(doc.xpath("/DanhSach/Phi[MaSan=$court]",court="' or 1=1 or '"))

    def test_08_xslt_escapes_and_filters(self):
        doc=ET.fromstring(b"""<DanhSachSanCauLong><SanCauLong><MaSan>TEST1</MaSan>
        <TenSan>&lt;script&gt;TEST&lt;/script&gt;</TenSan><DonGia>100000</DonGia><TrangThai>HoatDong</TrangThai>
        </SanCauLong></DanhSachSanCauLong>""")
        style=ET.XSLT(ET.parse(str(APP/"XSLT"/"SanCauLong.xslt")))
        result=style(doc,Ma=ET.XSLT.strparam("TEST1"),CoSo=ET.XSLT.strparam("<img>"))
        self.assertIn("<script>TEST</script>",result.xpath("string(//tbody)"))
        self.assertFalse(result.xpath("//script|//img"))
        self.assertEqual(len(result.xpath("//tbody/tr")),1)
        self.assertFalse(style(doc,Ma=ET.XSLT.strparam("OTHER")).xpath("//tbody/tr"))

    def test_09_windows_runner_scoped_and_links_present(self):
        runner=(ROOT/"Tests"/"WindowsIntegration.cs").read_text()
        self.assertIn('QLSanCauLong_Test_" + Guid.NewGuid()',runner)
        self.assertIn("remember:false",runner)
        self.assertIn("cn.Database,catalog",runner)
        self.assertNotIn("DROP DATABASE",runner.upper())
        project = ET.parse(str(APP/"QuanLySanCauLong.csproj"))
        ns = {"p":"http://schemas.microsoft.com/developer/msbuild/2003"}
        includes=project.xpath("//p:Content/@Include",namespaces=ns)
        for item in includes:
            parts=item.replace("\\","/")
            if "*" in parts:
                directory,pattern=parts.rsplit("/",1)
                self.assertTrue(list((APP/directory).glob(pattern)),item)
            else:
                self.assertTrue((APP/parts).is_file(),item)


    def test_10_bootstrap_manifest_hashes_and_empty_xml(self):
        folder = APP / "BootstrapData"
        manifest = ET.parse(str(folder / "Manifest.xml"))
        ET.XMLSchema(ET.parse(str(APP / "Schema" / "Bootstrap_Manifest.xsd"))).assertValid(manifest)
        self.assertEqual(manifest.getroot().get("Version"), "1")
        files = {entry.get("Ten") for entry in manifest.getroot()}
        self.assertEqual(len(files), 9)
        self.assertEqual(files | {"Manifest.xml"}, {p.name for p in folder.glob("*.xml")})
        for entry in manifest.getroot():
            file = folder / entry.get("Ten")
            contents = file.read_bytes()
            self.assertEqual(entry.get("SHA256"), sha256(contents).hexdigest())
            self.assertNotEqual(entry.get("SHA256"), sha256(contents + b" ").hexdigest())
            xml = ET.fromstring(contents)
            ET.XMLSchema(ET.parse(str(APP / "Schema" / ("Bootstrap_" + file.stem + ".xsd")))).assertValid(xml)
            self.assertEqual(len(xml), int(entry.get("SoDong")))
            self.assertEqual(len(xml), 0)

    def test_11_bootstrap_rejects_manifest_duplicates_and_history_types(self):
        xsd = APP / "Schema"
        manifest = ET.parse(str(APP / "BootstrapData" / "Manifest.xml")).getroot()
        schema = ET.XMLSchema(ET.parse(str(xsd / "Bootstrap_Manifest.xsd")))
        manifest[1].set("Ten", manifest[0].get("Ten"))
        self.assertFalse(schema.validate(manifest))
        history = ET.XML(b"""<DanhSachHoaDon><HoaDon><MaHD>TESTHD</MaHD><MaDatSan>TESTDS</MaDatSan>
          <NgayThanhToan>2099-02-01T08:00:47</NgayThanhToan><TongTien>120000</TongTien>
          </HoaDon></DanhSachHoaDon>""")
        schema = ET.XMLSchema(ET.parse(str(xsd / "Bootstrap_HoaDon.xsd")))
        self.assertTrue(schema.validate(history))
        history.find(".//NgayThanhToan").text = "2099-02-01T08:00:79"
        self.assertFalse(schema.validate(history))

    def test_12_bootstrap_sql_and_resource_contract(self):
        files = (ROOT / "Database")
        sql = "\n".join((files / f).read_text(encoding="utf-8-sig") for f in
            ["01_CreateDatabase.sql", "02_CreateTables.sql", "03_MigrationVanHanh.sql",
             "05_BoSungBangAnToan.sql", "06_KiemTraCauTruc.sql", "07_PhienBan.sql"])
        self.assertNotRegex(sql.upper(), r"(DROP\s+DATABASE|TRUNCATE\s+TABLE|DELETE\s+FROM)")
        self.assertIn("DECLARE @coreOnly bit = 0;", sql)
        self.assertIn("CREATE TABLE dbo.GoiChuyenDuLieu", sql)
        self.assertIn("SEQHOADON", sql.upper())
        config = ET.parse(str(APP / "App.config"))
        self.assertEqual(config.xpath("string(/configuration/connectionStrings/add/@connectionString)"), "")
        setup = (ROOT / "Setup.ps1").read_text()
        self.assertIn("Get-AuthenticodeSignature", setup)
        self.assertIn("Read-Host", setup)


    def test_13_migration_cross_column_checks(self):
        tables = {
            "BangGiaSan": {
                "CK_BangGiaSan_KhungGio": "TuGio < DenGio",
                "CK_BangGiaSan_HieuLuc": "HieuLucDen IS NULL OR HieuLucDen >= HieuLucTu",
            },
            "ChiTietGiaDatSan": {
                "CK_ChiTietGiaDatSan_KhungGio": "BatDau < KetThuc",
            },
        }
        for script in ("03_MigrationVanHanh.sql", "05_BoSungBangAnToan.sql"):
            sql = (ROOT / "Database" / script).read_text(encoding="utf-8-sig")
            for table, checks in tables.items():
                with self.subTest(script=script, table=table):
                    ddl = sql.split(f"CREATE TABLE dbo.{table}(", 1)[1].split("\n);", 1)[0]
                    for name, expression in checks.items():
                        self.assertRegex(ddl, r",\s*CONSTRAINT " + name +
                                         r" CHECK \(" + re.escape(expression) + r"\)")
                    self.assertNotRegex(ddl, r"(?:DenGio|HieuLucDen|KetThuc)\s+(?:time\(0\)|datetime2\(0\)|date)\s+(?:NOT )?NULL\s+CHECK")

        # Đánh giá điều kiện với dữ liệu biên trong SQLite độc lập.
        # Kiểm tra SQL Server thực tế nằm trong WindowsIntegration.cs.
        with sqlite3.connect(":memory:") as db:
            for rule, expression in {k: v for checks in tables.values() for k, v in checks.items()}.items():
                cases = {
                    "CK_BangGiaSan_KhungGio": ("TuGio, DenGio", ("17:00", "18:00"), ("18:00", "18:00")),
                    "CK_BangGiaSan_HieuLuc": ("HieuLucTu, HieuLucDen", ("2099-01-01", None), ("2099-02-01", "2099-01-01")),
                    "CK_ChiTietGiaDatSan_KhungGio": ("BatDau, KetThuc", ("17:00", "18:00"), ("18:00", "17:00")),
                }
                columns, valid, invalid = cases[rule]
                db.execute(f"CREATE TABLE {rule} ({columns}, CHECK ({expression}))")
                db.execute(f"INSERT INTO {rule} VALUES (?, ?)", valid)
                with self.assertRaises(sqlite3.IntegrityError):
                    db.execute(f"INSERT INTO {rule} VALUES (?, ?)", invalid)


if __name__=="__main__":
    unittest.main(verbosity=2)
