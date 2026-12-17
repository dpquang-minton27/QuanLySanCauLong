"""Independent checks of the shipped XML and the date-window rules."""
from collections import Counter, defaultdict
from datetime import date, datetime, timedelta
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from lxml import etree as ET

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "QuanLySanCauLong"
BASE = date(2000, 6, 5)


def data():
    return {p.stem: ET.parse(str(p)) for p in sorted((APP / "DemoData").glob("*.xml"))}


def fields(node):
    return {field.tag:field.text for field in node}


class DemoData(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.documents = data()
        cls.tables = {name: [fields(row) for row in tree.getroot()] for name,tree in cls.documents.items()}

    def test_schemas_and_counts(self):
        expected = {"ThongTinCoSo":1,"SanCauLong":6,"KhungGioHoatDong":7,"BangGiaSan":168,
                    "KhachHang":270,"NhanVien":9,"DatSan":2267,"ChiTietGiaDatSan":2680,"HoaDon":2117}
        self.assertEqual({name:len(rows) for name,rows in self.tables.items()},expected)
        for name,doc in self.documents.items():
            with self.subTest(table=name):
                ET.XMLSchema(ET.parse(str(APP/"Schema"/f"Bootstrap_{name}.xsd"))).assertValid(doc)

    def test_generator_reproducible(self):
        program = ROOT / "DataGenerator" / "generate.py"
        with tempfile.TemporaryDirectory(dir=ROOT) as directory:
            tmp = Path(directory)
            cmd = f"import runpy; from pathlib import Path; runpy.run_path({str(program)!r})['generate'](Path({str(tmp)!r}))"
            subprocess.run([sys.executable,"-c",cmd],check=True)
            self.assertEqual({p.name:p.read_bytes() for p in tmp.glob("*.xml")},
                             {p.name:p.read_bytes() for p in (APP/"DemoData").glob("*.xml")})

    def test_customer_and_employee_privacy(self):
        for table in ("KhachHang","NhanVien"):
            names = [row["HoTen"] for row in self.tables[table]]
            self.assertEqual(len(set(names)),len(names))
            for row in self.tables[table]:
                self.assertGreaterEqual(len(row["HoTen"].split()),3)
                self.assertTrue(any(ord(letter)>127 for letter in row["HoTen"]))
                self.assertEqual(row["SoDienThoai"],"0000000000")
        self.assertTrue(all("," in row["DiaChi"] and not any(c.isdigit() for c in row["DiaChi"])
                            for row in self.tables["KhachHang"]))

    def test_demand_and_booking_integrity(self):
        courts = {r["MaSan"] for r in self.tables["SanCauLong"]}
        clients = {r["MaKH"] for r in self.tables["KhachHang"]}
        staff = {r["MaNV"] for r in self.tables["NhanVien"]}
        starts = Counter()
        minutes = defaultdict(list)
        for row in self.tables["DatSan"]:
            self.assertIn(row["MaSan"],courts)
            self.assertIn(row["MaKH"],clients)
            self.assertIn(row["MaNV"],staff)
            begin,end = map(datetime.fromisoformat,(row["ThoiGianBatDau"],row["ThoiGianKetThuc"]))
            self.assertEqual(begin.date(),end.date())
            self.assertTrue(5<=begin.hour<23 and end.time()<=datetime.strptime("23:00","%H:%M").time())
            self.assertTrue(begin.minute in (0,30) and end.minute in (0,30))
            self.assertIn((end-begin).total_seconds()/60,(30,60,90,120,150,180))
            starts[begin.hour]+=1
            for key in (row["MaSan"],row["MaKH"]):
                minutes[key].append((begin,end))
        for periods in minutes.values():
            ordered=sorted(periods)
            for left,right in zip(ordered,ordered[1:]):
                self.assertLessEqual(left[1],right[0])
        self.assertGreater(sum(starts[h] for h in range(17,20)),sum(starts[h] for h in range(8,11)))

    def test_rates_segments_and_payments(self):
        bookings={r["MaDatSan"]:r for r in self.tables["DatSan"]}
        prices={r["MaGia"]:r for r in self.tables["BangGiaSan"]}
        invoices={r["MaDatSan"]:r for r in self.tables["HoaDon"]}
        details=defaultdict(list)
        self.assertEqual(len(invoices),len(self.tables["HoaDon"]))
        for row in self.tables["ChiTietGiaDatSan"]:
            detail_start=datetime.fromisoformat(row["BatDau"])
            detail_end=datetime.fromisoformat(row["KetThuc"])
            price=prices[row["MaGia"]]
            self.assertEqual(bookings[row["MaDatSan"]]["MaSan"],price["MaSan"])
            self.assertEqual(str((detail_start.weekday()+1)%7),price["Thu"])
            self.assertEqual(row["DonGia"],price["DonGia"])
            self.assertTrue(price["TuGio"]<=detail_start.time().isoformat()<detail_end.time().isoformat()<=price["DenGio"])
            details[row["MaDatSan"]].append((row["BatDau"],row["KetThuc"],int(row["DonGia"])))
        for key,booking in bookings.items():
            segments=sorted(details[key])
            self.assertEqual(segments[0][0],booking["ThoiGianBatDau"])
            self.assertEqual(segments[-1][1],booking["ThoiGianKetThuc"])
            for left,right in zip(segments,segments[1:]):
                self.assertEqual(left[1],right[0])
            if booking["TrangThai"]=="DaHuy":
                self.assertNotIn(key,invoices)
                continue
            payment=invoices[key]
            self.assertGreaterEqual(payment["NgayThanhToan"],booking["KetThucSuDung"])
            amount=sum(int((datetime.fromisoformat(b)-datetime.fromisoformat(a)).total_seconds())*price
                       for a,b,price in segments)//3600
            self.assertEqual(amount,int(payment["TongTien"]))

    def test_all_7_start_weekdays(self):
        dates = [datetime.fromisoformat(row["ThoiGianBatDau"]).date() for row in self.tables["DatSan"]]
        for weekday in range(7):
            with self.subTest(weekday=weekday):
                now = date(2026,12,7)+timedelta(days=weekday)
                shift = now-(BASE+timedelta(days=now.weekday()))
                self.assertEqual(shift.days%7,0)
                included=[d+shift for d in dates if now-timedelta(days=90)<=d+shift<=now+timedelta(days=14)]
                self.assertEqual(len(set(included)),105)
                self.assertTrue(1800<=len(included)<=2500)

    def test_html_provenance_and_mask(self):
        xml=self.documents["KhachHang"]
        transform=ET.XSLT(ET.parse(str(APP/"XSLT"/"KhachHang.xslt")))
        result=transform(xml,TrinhDien="true()")
        self.assertEqual(len(result.xpath("//tbody/tr")),270)
        self.assertIn("Dữ liệu tổng hợp",result.xpath("string(//p[@class='profile'])"))
        self.assertNotIn("0000000000",result.xpath("string(//tbody)"))
        self.assertFalse(transform(xml,TrinhDien="false()").xpath("//p[@class='profile']"))

    def test_profile_routes_and_scripts(self):
        settings=(APP/"DAL"/"SqlConnectionSettings.cs").read_text()
        self.assertIn('"QLSanCauLong_TrinhDien"',settings)
        self.assertIn('"SqlServerTrinhDien.txt" : "SqlServerVanHanh.txt"',settings)
        boot=(APP/"XML"/"DemoBootstrap.cs").read_text()
        package=(APP/"XML"/"BootstrapPackage.cs").read_text()
        self.assertIn('SqlConnectionSettings.DemoDatabase',boot)
        self.assertIn('PasswordHelper.Hash(',boot)
        self.assertIn('demoSource != SqlConnectionSettings.Demonstration',package)
        self.assertIn('finish?.Invoke(cn,tx)',package)
        self.assertNotIn('INSERT dbo.TaiKhoan',(ROOT/"Database"/"03_MigrationVanHanh.sql").read_text())


if __name__=="__main__":
    unittest.main(verbosity=2)
