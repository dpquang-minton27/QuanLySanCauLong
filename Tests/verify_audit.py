"""Additional independent XML/data checks and static source contracts; not Windows runtime tests."""
from collections import Counter, defaultdict
from datetime import datetime, date, timedelta
from pathlib import Path
import unittest
from lxml import etree
ROOT=Path(__file__).resolve().parents[1]
APP=ROOT/'QuanLySanCauLong'
BASE=date(2000,6,5)

def rows(table):
    return [{c.tag:c.text for c in n} for n in etree.parse(str(APP/'DemoData'/f'{table}.xml')).getroot()]

class Audit(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.b=rows('DatSan');cls.i=rows('HoaDon');cls.g=rows('ChiTietGiaDatSan')
        cls.employees=rows('NhanVien')
    def test_personalized_accounts(self):
        names={r['MaNV']:r['HoTen'] for r in self.employees}
        self.assertEqual(names['NV0001'],'Quản trị trình diễn')
        self.assertEqual(names['NV0002'],'Nhân viên trình diễn')
        text=(APP/'XML/DemoBootstrap.cs').read_text()
        self.assertIn('"duongphuocquang", "truongngocquy"',text)
        for old, new, employee in (
            ("demo_admin", "duongphuocquang", "NV0001"),
            ("demo_staff", "truongngocquy", "NV0002"),
            ("demo_admin_01", "duongphuocquang", "NV0001"),
            ("demo_staff_01", "truongngocquy", "NV0002"),
        ):
            self.assertIn(f'RenameLegacy(cn, tx, "{old}", "{new}", "{employee}"', text)
        self.assertIn('AND t.QuyenHan=@role AND n.HoTen=@oldName',text)
        self.assertNotIn('SET MatKhauHash=',text)
        self.assertIn('if (!HasDemoSource(cn,tx)) return 0;',text)
    def test_runtime_rebase_model(self):
        # Independent model of Prepare; seven weekdays and six clock times, including payment boundary.
        for weekday in range(7):
            for hour,minute in [(0,0),(5,0),(8,2),(12,34),(18,0),(23,59)]:
                now=datetime(2026,12,7,hour,minute)+timedelta(days=weekday)
                shift=now.date()-(BASE+timedelta(days=weekday))
                def move(s): return datetime.fromisoformat(s)+shift
                states={}; active=Counter(); unpaid=0
                for b in self.b:
                    start,end=map(move,(b['ThoiGianBatDau'],b['ThoiGianKetThuc']))
                    if not now.date()-timedelta(days=90)<=start.date()<=now.date()+timedelta(days=14):continue
                    status=b['TrangThai']; finished=None
                    if status!='DaHuy':
                        if start>now: status='DaDat'
                        elif end>now or end+timedelta(minutes=4)>now: status='DangSuDung'
                        elif start.date()==now.date():
                            if unpaid==0:status='DangSuDung'
                            unpaid+=1
                        if end<=now:finished=move(b['KetThucSuDung'])
                    if status=='DangSuDung' and finished is None:active[b['MaSan']]+=1
                    states[b['MaDatSan']]=(status,finished,start,end)
                self.assertTrue(1800<=len(states)<=2500)
                self.assertTrue(all(n<=1 for n in active.values()))
                invoices={r['MaDatSan']:move(r['NgayThanhToan']) for r in self.i if r['MaDatSan'] in states and states[r['MaDatSan']][0]=='HoanThanh'}
                self.assertEqual(set(invoices),{k for k,v in states.items() if v[0]=='HoanThanh'})
                for k,v in states.items():
                    if k in invoices:self.assertLessEqual(v[1],invoices[k]);self.assertLessEqual(invoices[k],now)
                    if v[0]=='DaDat':self.assertGreater(v[2],now)
    def test_all_booking_segments_and_totals(self):
        seg=defaultdict(list)
        for row in self.g:seg[row['MaDatSan']].append(row)
        self.assertEqual(set(seg),{b['MaDatSan'] for b in self.b})
        for b in self.b:
            g=sorted(seg[b['MaDatSan']],key=lambda r:r['BatDau'])
            self.assertEqual(g[0]['BatDau'],b['ThoiGianBatDau']);self.assertEqual(g[-1]['KetThuc'],b['ThoiGianKetThuc'])
            for l,r in zip(g,g[1:]):self.assertEqual(l['KetThuc'],r['BatDau'])
    def test_future_import_price_contract(self):
        source=(APP/'BUS/NhapDuLieuBUS.cs').read_text()
        self.assertIn('segments=VanHanhBUS.Quote(cn,tx,v[1],start,end,appliedRate)',source)
        self.assertIn('DatSanBUS.RequirePayableTotal(segments)',source)
        self.assertIn('INSERT dbo.ChiTietGiaDatSan(MaDatSan,BatDau,KetThuc,DonGia,MaGia)',source)
        self.assertIn('if (segments!=null)',source)
    def test_status_and_chart_contract(self):
        source=(APP/'BUS/ThongKeBUS.cs').read_text()
        self.assertIn("TrangThai=N'DangSuDung' AND KetThucSuDung IS NOT NULL) AS Pending",source)
        self.assertIn('date=today.AddDays(-6);date<=today;',source)
        self.assertIn('row==null ? 0 : row.Field<int>("LuotDat")',source)
        timeline=(APP/'GUI/FrmLichDatSan.cs').read_text()
        self.assertIn('!hit.IsNull("KetThucSuDung")',timeline)
        self.assertIn('!repair && !blocked && !elapsed',timeline)
    def test_report_filter_and_display_contract(self):
        source=(APP/'BUS/ThongKeBUS.cs').read_text()
        self.assertGreaterEqual(source.count("(@court='' OR"),5)
        self.assertIn('P("court",court ?? "")',source)
        self.assertIn('DatSanBUS.WithDisplayDetails(data)',(APP/'GUI/FrmDatSan.cs').read_text())
        self.assertIn('HoaDonBUS.SearchDisplay(search.Text.Trim())',(APP/'GUI/FrmHoaDon.cs').read_text())
        transform=etree.XSLT(etree.parse(str(APP/'XSLT/BaoCaoDoanhThu.xslt')))
        result=transform(etree.fromstring(b'<DanhSachBaoCaoDoanhThu/>'),BoLoc=etree.XSLT.strparam('01/12/2026 - 04/12/2026 · S01'))
        self.assertIn('S01',result.xpath('string(//header)'))
    def test_updated_html_names(self):
        report=(ROOT/'Documents/BaoCaoHTML/NhanVien.html').read_text()
        self.assertIn('Quản trị trình diễn',report)
        self.assertIn('Nhân viên trình diễn',report)
        self.assertNotIn('Nguyễn Khánh Nguyên',report)
        self.assertIn('Dữ liệu tổng hợp',report)
    def test_new_windows_cases_present(self):
        source=(ROOT/'Tests/WindowsIntegration.cs').read_text()
        self.assertIn('AUDIT imported future booking stores price segments',source)
        self.assertIn('AUDIT dashboard fills missing dates',source)
        self.assertIn('AUDIT personalized employee names',source)

if __name__=='__main__':unittest.main(verbosity=2)
