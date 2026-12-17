using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.GUI;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;
using static QuanLySanCauLong.DAL.DatabaseHelper;

namespace QuanLySanCauLong.Tests
{
    internal static class WindowsIntegration
    {
        private static int passed;
        private static void Assert(bool ok, string id)
        {
            if (!ok) throw new InvalidOperationException("FAIL " + id);
            passed++;
            Console.WriteLine("PASS " + id);
        }

        private static bool Reject(Action test)
        {
            try { test(); return false; }
            catch (InvalidOperationException) { return true; }
        }

        private static bool RejectSqlCheck(string sql, string constraint)
        {
            try { Read(cn => Execute(cn, null, sql)); return false; }
            catch (SqlException error)
            {
                return error.Number == 547 && error.Message.Contains(constraint);
            }
        }

        private static long DemoRows() => Convert.ToInt64(Read(cn=>Scalar(cn,null,
            "SELECT CONVERT(bigint,COUNT(*)) FROM dbo.DatSan")));

        private static void TestDemo(string server)
        {
            if (!Regex.IsMatch(server,@"\A\(localdb\)\\QLSCVerify_[0-9a-f]{32}\z",RegexOptions.IgnoreCase))
                throw new ArgumentException("Tạo LocalDB riêng qua Check-Windows.ps1 -IncludeDemo.");
            using (var cn=new SqlConnection(SqlConnectionSettings.ConnectionString(server,"master")))
            {
                cn.Open();
                if(Convert.ToInt32(Scalar(cn,null,@"SELECT CASE WHEN SERVERPROPERTY('IsLocalDB')=1
                    AND NOT EXISTS(SELECT 1 FROM sys.databases WHERE database_id>4) THEN 1 ELSE 0 END"))!=1)
                    throw new InvalidOperationException("Ca demo chỉ chạy trên LocalDB thử nghiệm mới, chưa có catalog người dùng.");
            }
            SqlConnectionSettings.Demonstration=true;
            string catalog=SqlConnectionSettings.DemoDatabase;
            DatabaseInitializer.Ensure(new DatabaseEndpoint(server,catalog),null);
            using (var cn=new SqlConnection(SqlConnectionSettings.ConnectionString(server,catalog)))
            {
                cn.Open();
                var files=Table(cn,null,"SELECT physical_name FROM sys.database_files WHERE type IN (0,1)");
                var paths=files.Rows.Cast<DataRow>().Select(row=>Convert.ToString(row[0])).ToArray();
                var storageRoot=Path.GetFullPath(Path.Combine(XmlHelper.WorkDir,"LocalDB"))+Path.DirectorySeparatorChar;
                Assert(paths.Length==2 && paths.All(path=>Path.GetFullPath(path).StartsWith(storageRoot,StringComparison.OrdinalIgnoreCase)) &&
                    paths.Select(Path.GetDirectoryName).Distinct(StringComparer.OrdinalIgnoreCase).Count()==1 &&
                    Regex.IsMatch(Path.GetFileName(Path.GetDirectoryName(paths[0])),@"\A[0-9a-f]{32}\z"),
                    "W04.05 isolated physical LocalDB files");
            }
            SqlConnectionSettings.Use(server,catalog,remember:false);
            string adminPassword = Guid.NewGuid().ToString("N");
            string staffPassword = Guid.NewGuid().ToString("N");
            try
            {
                DemoBootstrap.Ensure();
                throw new InvalidOperationException("Bootstrap unexpectedly accepted missing passwords.");
            }
            catch (OperationCanceledException)
            {
                Assert(DemoRows() == 0, "SEC.01 missing setup does not seed bookings");
            }
            DemoBootstrap.Ensure(() => new[] { adminPassword, staffPassword });
            long count=DemoRows();
            var credentials = Read(cn => Table(cn, null, "SELECT MatKhauHash FROM dbo.TaiKhoan")).Rows.Cast<DataRow>()
                .Select(row => ((string)row["MatKhauHash"]).Split(':')).ToArray();
            Assert(credentials.Length == 5 && credentials.All(parts => parts[0] == "600000") &&
                credentials.Select(parts => parts[1]).Distinct().Count() == credentials.Length,
                "SEC.02 600000 rounds and unique salts for five accounts");
            Assert(Convert.ToInt32(Read(cn => Scalar(cn, null,
                "SELECT COUNT(*) FROM dbo.TaiKhoan WHERE TrangThai=0")))==3,
                "SEC.03 auxiliary accounts start disabled");
            Assert(count>=1800 && count<=2500,"W04.01 full SQL DemoBootstrap.Ensure");
            Assert(SessionManager.SignIn("duongphuocquang",adminPassword) && SessionManager.Current.IsAdmin,
                "W07.01 configured Admin");
            MeasureW22("Dashboard", count, () => ShowPage(new FrmDashboard((id, court, date) => { })));
            MeasureW22("Timeline", count, () => ShowPage(new FrmLichDatSan((id, court, date) => { })));
            var invoices = HoaDonBUS.SearchDisplay("");
            string invoiceId = (string)invoices.Rows[0]["MaHD"];
            Assert(invoices.Rows.Count >= 1000, "W22 invoice dataset contains at least 1000 rows");
            MeasureW22("Invoice search one result", invoices.Rows.Count, () =>
            {
                if (HoaDonBUS.SearchDisplay(invoiceId).Rows.Count != 1)
                    throw new InvalidOperationException("Unexpected invoice search result.");
            });
            MeasureW22("Invoice search all results", invoices.Rows.Count, () =>
            {
                if (HoaDonBUS.SearchDisplay("").Rows.Count != invoices.Rows.Count)
                    throw new InvalidOperationException("Invoice search count changed.");
            });
            var largeXml = XmlHelper.Create(Entity.Customers);
            for (int i = 0; i < 10000; i++)
                largeXml.DocumentElement.AppendChild(XmlHelper.Element(largeXml, Entity.Customers,
                    "P" + i.ToString("D8", CultureInfo.InvariantCulture), "Khách hiệu năng", "0000000000", ""));
            int xmlBytes = System.Text.Encoding.UTF8.GetByteCount(largeXml.OuterXml);
            MeasureW22("XML 10000 rows XSD, XPath, XSLT", xmlBytes, () =>
            {
                XsdValidator.Validate(Entity.Customers, largeXml);
                if (XPathHelper.Rows(Entity.Customers, largeXml, "MaKH='P00005000'").Count != 1)
                    throw new InvalidOperationException("Unexpected XPath search result.");
                var html = XsltHelper.Transform(Entity.Customers, largeXml, "W22_KhachHang_" + Guid.NewGuid().ToString("N"));
                if (!File.Exists(html)) throw new InvalidOperationException("Missing W22 HTML output.");
                File.Delete(html);
            });
            Assert(SessionManager.SignIn("truongngocquy",staffPassword) && !SessionManager.Current.IsAdmin &&
                Reject(()=>NhanVienBUS.Search("")),"W07.02 configured Staff and BUS denial");
            SessionManager.SignOut();
            DemoBootstrap.Ensure(() => throw new InvalidOperationException("Existing database must not request passwords."));
            Assert(count==DemoRows(),"W04.02 second Ensure preserves bookings");
            string custom=Guid.NewGuid().ToString("N")+"!";
            string hash=PasswordHelper.Hash(custom);
            Write((cn,tx)=>
            {
                Execute(cn,tx,@"UPDATE dbo.NhanVien SET HoTen=N'Nguyễn Khánh Nguyên' WHERE MaNV='NV0001';
                    UPDATE dbo.NhanVien SET HoTen=N'Trần Ngọc Minh Châu' WHERE MaNV='NV0002';
                    UPDATE dbo.TaiKhoan SET TenDangNhap='demo_admin',MatKhauHash=@hash WHERE MaNV='NV0001';
                    UPDATE dbo.TaiKhoan SET TenDangNhap='demo_staff',TrangThai=0 WHERE MaNV='NV0002';
                    INSERT dbo.NhatKyHeThong(HanhDong,DoiTuong,TaiKhoan) VALUES(N'Test history',N'VERIFIED','demo_admin');",P("hash",hash));
                return 0;
            });
            DemoBootstrap.Ensure();
            Assert(SessionManager.SignIn("duongphuocquang",custom) && SessionManager.Current.IsAdmin,
                "W05.01 migration preserves a changed password");
            Assert(Read(cn=>Scalar(cn,null,"SELECT 1 FROM dbo.TaiKhoan WHERE MaNV='NV0002' AND TenDangNhap='demo_staff' AND TrangThai=0"))!=null &&
                DemoBootstrap.LegacyAccountNotice!=null,"W05.02 disabled Staff stays unchanged with notice");
            Assert(Read(cn=>Scalar(cn,null,"SELECT 1 FROM dbo.NhatKyHeThong WHERE DoiTuong=N'VERIFIED' AND TaiKhoan='demo_admin'"))!=null &&
                count==DemoRows(),"W06.01 existing history preserved");
            SessionManager.SignOut();
            Write((cn,tx)=>
            {
                Execute(cn,tx,@"UPDATE dbo.TaiKhoan SET TrangThai=1 WHERE MaNV='NV0002';
                    UPDATE dbo.NhanVien SET HoTen=N'Tên đã sửa' WHERE MaNV='NV0002';");
                return 0;
            });
            DemoBootstrap.Ensure();
            Assert(Read(cn=>Scalar(cn,null,"SELECT HoTen FROM dbo.NhanVien WHERE MaNV='NV0002'")).ToString()=="Tên đã sửa",
                "W05.03 edited employee not overwritten");
            Write((cn,tx)=>
            {
                Execute(cn,tx,@"UPDATE dbo.NhanVien SET HoTen=N'Trần Ngọc Minh Châu' WHERE MaNV='NV0002';
                    INSERT dbo.TaiKhoan(TenDangNhap,MatKhauHash,MaNV,QuyenHan,TrangThai)
                    VALUES('truongngocquy',@hash,'NV0006','Staff',1);",P("hash",hash));
                return 0;
            });
            DemoBootstrap.Ensure();
            Assert(Read(cn=>Scalar(cn,null,"SELECT MaNV FROM dbo.TaiKhoan WHERE TenDangNhap='truongngocquy'")).ToString()=="NV0006" &&
                DemoBootstrap.LegacyAccountNotice!=null,"W06.02 colliding user not overwritten");
            Write((cn, tx) =>
            {
                Execute(cn, tx, @"DELETE dbo.TaiKhoan WHERE MaNV='NV0006' AND TenDangNhap='truongngocquy';
                    UPDATE dbo.NhanVien SET HoTen=N'Quản trị trình diễn' WHERE MaNV='NV0001';
                    UPDATE dbo.NhanVien SET HoTen=N'Nhân viên trình diễn' WHERE MaNV='NV0002';
                    UPDATE dbo.TaiKhoan SET TenDangNhap='demo_admin_01' WHERE MaNV='NV0001';
                    UPDATE dbo.TaiKhoan SET TenDangNhap='demo_staff_01',MatKhauHash=@invalid WHERE MaNV='NV0002';",
                    P("invalid", "invalid-test-fixture"));
                return 0;
            });
            DemoBootstrap.Ensure();
            Assert(SessionManager.SignIn("duongphuocquang",custom) && SessionManager.Current.IsAdmin,
                "SEC.04 suffixed Admin migrates while preserving the actual password");
            Assert(Read(cn => Scalar(cn, null, @"SELECT 1 FROM dbo.TaiKhoan WHERE MaNV='NV0002'
                AND TenDangNhap='demo_staff_01' AND MatKhauHash=@invalid",P("invalid","invalid-test-fixture"))) != null &&
                DemoBootstrap.LegacyAccountNotice != null,"SEC.05 malformed hash preserved for manual recovery");
            Write((cn, tx) =>
            {
                Execute(cn, tx, "UPDATE dbo.TaiKhoan SET MatKhauHash=@hash WHERE TenDangNhap='demo_staff_01'",
                    P("hash", PasswordHelper.Hash(staffPassword)));
                return 0;
            });
            DemoBootstrap.Ensure();
            Assert(SessionManager.SignIn("truongngocquy",staffPassword) && !SessionManager.Current.IsAdmin,
                "SEC.06 suffixed Staff migrates with the original privilege and credential");
            Assert(SessionManager.SignIn("duongphuocquang",custom),"SEC.07 Admin reauthentication");
            var replacement = Guid.NewGuid().ToString("N");
            TaiKhoanBUS.Save(true,"truongngocquy","NV0002","Staff",true,replacement);
            SessionManager.SignOut();
            Assert(!SessionManager.SignIn("truongngocquy",staffPassword) &&
                SessionManager.SignIn("truongngocquy",replacement) && !SessionManager.Current.IsAdmin,
                "SEC.08 authorized password change rejects old password and keeps role");
            SessionManager.SignOut();
            SqlConnectionSettings.Demonstration=false;
            Assert(Reject(()=>DatabaseInitializer.Ensure(new DatabaseEndpoint(server,catalog),null)),
                "W18.01 refuses demo catalog in operations");
        }

        private static void MeasureW22(string operation, long datasetSize, Action action)
        {
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                action();
                timer.Stop();
                Console.WriteLine("METRIC W22 | " + operation + " | " + datasetSize + " | " + attempt +
                    " | " + timer.Elapsed.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture) + " ms");
            }
        }

        private static void ShowPage(Control page)
        {
            using (page)
            using (var window = new Form { Width = 1280, Height = 760, ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-1400, 0) })
            {
                page.Dock = DockStyle.Fill;
                window.Controls.Add(page);
                window.Show();
                window.Update();
                page.Update();
                window.Close();
            }
        }

        private static void TestXmlEditorLineEndings()
        {
            using (var editor = new TextBox { Multiline = true, WordWrap = false, ReadOnly = true })
            {
                foreach (var ending in new[] { new { Name = "LF", Value = "\n" },
                    new { Name = "CRLF", Value = "\r\n" }, new { Name = "CR", Value = "\r" } })
                {
                    string input = string.Join(ending.Value, "Đầu", "", "Cuối");
                    FrmQuanLyXML.ShowEditorText(editor, input);
                    Assert(editor.Text == "Đầu\r\n\r\nCuối" && editor.GetLineFromCharIndex(7) == 2,
                        "UIFix.E02 " + ending.Name + " displayed on three lines");
                }
                FrmQuanLyXML.ShowEditorText(editor, "a\r\nb\nc\rd\n");
                Assert(editor.Text == "a\r\nb\r\nc\r\nd\r\n" && editor.GetLineFromCharIndex(9) == 3,
                    "UIFix.E02 mixed separators and trailing line");
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                if(args.Length==2 && args[1]=="--demo-isolated")
                {
                    TestDemo(args[0]);
                    Console.WriteLine("Completed demo checks: "+passed);
                    return 0;
                }
                if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
                    throw new ArgumentException("Chỉ định SQL Server thử nghiệm.");
                TestXmlEditorLineEndings();
                string catalog = "QLSanCauLong_Test_" + Guid.NewGuid().ToString("N");
                string password = Guid.NewGuid().ToString("N") + "!";
                string[] facility = { "TEST", "TEST", "TEST", "", "30", "TheoPhut", "Chứng từ TEST", "05:00", "23:00" };
                string[] firstAdmin = { "TESTADM", "Quản trị TEST", "0000000001", "test_admin", password, password };
                Console.WriteLine("Catalog thử nghiệm: " + catalog);
                VanHanhBUS.Setup(args[0],facility,firstAdmin,catalog:catalog,remember:false);
                Assert(SqlConnectionSettings.Catalog==catalog && SessionManager.SignIn("test_admin",password),"W03.01 bootstrap and login");
                Assert(Reject(()=>VanHanhBUS.Setup(args[0],facility,firstAdmin,catalog:catalog,remember:false)),"W03.02 refuse second bootstrap");

                var courtXml=DataSyncService.Snapshot(Entity.Courts);
                Assert(courtXml.DocumentElement.ChildNodes.Count==0,"W18.02 no operating fixture");
                SanCauLongBUS.Save(null,"TEST1","Sân TEST",90000m,"HoatDong");
                SanCauLongBUS.Save(null,"TEST2","Sân TEST 2",90000m,"HoatDong");
                KhachHangBUS.Save(null,"TESTKH","Khách TEST","0000000002","");
                Assert(Convert.ToInt32(Read(cn => Scalar(cn,null,@"SELECT COUNT(*) FROM sys.check_constraints
                    WHERE parent_column_id=0 AND is_not_trusted=0 AND is_disabled=0 AND name IN
                    ('CK_BangGiaSan_KhungGio','CK_BangGiaSan_HieuLuc','CK_ChiTietGiaDatSan_KhungGio')")))==3,
                    "W03.03 multi-column checks installed at table level");
                Assert(RejectSqlCheck(@"INSERT dbo.BangGiaSan(MaGia,MaSan,TuGio,DenGio,DonGia,HieuLucTu,ApDung)
                    VALUES('TESTGI','TEST1','18:00','17:00',90000,'20990101',1);","CK_BangGiaSan_KhungGio"),
                    "W03.04 reversed pricing hours rejected");
                Assert(RejectSqlCheck(@"INSERT dbo.BangGiaSan(MaGia,MaSan,TuGio,DenGio,DonGia,HieuLucTu,HieuLucDen,ApDung)
                    VALUES('TESTHI','TEST1','17:00','18:00',90000,'20990201','20990101',1);","CK_BangGiaSan_HieuLuc"),
                    "W03.05 reversed effective dates rejected");
                DateTime today = Read(cn => ((DateTime)Scalar(cn,null,"SELECT SYSDATETIME()")).Date);
                var tomorrow=today.AddDays(1);
                VanHanhBUS.SetHours(null,today.AddDays(2),TimeSpan.Zero,TimeSpan.Zero,true);
                Assert(VanHanhBUS.Hours(today.AddDays(2)).Closed && !VanHanhBUS.Hours(tomorrow).Closed,"W08.01 date exception");

                string effective = today.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
                Write((cn,tx) =>
                {
                    VanHanhBUS.SetPrice(cn,tx,new[] {"TESTG","TEST1","","17:00","22:00","150000",effective,"","true"},true);
                    return 0;
                });
                Assert(Reject(()=>Write((cn,tx)=>
                {
                    VanHanhBUS.SetPrice(cn,tx,new[]{"TESTOV","TEST1","","17:30","19:00","160000",effective,"","true"},true);
                    return 0;
                })),"W08.02 overlapping rates");
                DateTime start=tomorrow.AddHours(16.5), end=tomorrow.AddHours(17.5);
                Assert(DatSanBUS.Preview(null,"TEST1",start,end)==120000m,"W08.03 split price");
                var booking=DatSanBUS.Save(new BookingDraft{Court="TEST1",Customer="TESTKH",Start=start,End=end});
                Assert(DatSanBUS.PriceDetails(booking.Id).Rows.Count==2,"W08.04 applied price rows");
                Assert(RejectSqlCheck(@"INSERT dbo.ChiTietGiaDatSan(MaDatSan,BatDau,KetThuc,DonGia)
                    SELECT TOP(1) MaDatSan,'2099-01-02T18:00:00','2099-01-02T17:00:00',90000 FROM dbo.DatSan;",
                    "CK_ChiTietGiaDatSan_KhungGio"),"W03.06 reversed price segment rejected");
                Assert(Reject(()=>DatSanBUS.Save(new BookingDraft{Court="TEST1",Customer="TESTKH",Start=start,End=end})),
                    "W08.05 overlapping booking");
                Assert(Reject(()=>BookingRules.ValidateCheckIn(start,end,start.AddSeconds(-1))) &&
                    Reject(()=>BookingRules.ValidateCheckIn(start,end,end)),"W10.01 early and expired check-in");
                BookingRules.ValidateCheckIn(start,end,start);
                var next=DatSanBUS.Save(new BookingDraft{Court="TEST1",Customer="TESTKH",Start=end,End=end.AddMinutes(30)});
                Assert(!string.IsNullOrEmpty(next.Id),"W08.06 adjacent half-open windows");
                Assert(Reject(()=>DatSanBUS.Transition(booking.Id,false)),"W10.02 future check-in blocked");
                Assert(Reject(()=>HoaDonBUS.Pay(booking.Id)),"W12.01 premature payment");

                var csv=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".csv");
                try
                {
                    File.WriteAllText(csv,"MaKH,HoTen,SoDienThoai,DiaChi\nTESTNEW,Khach TEST,0000000003,\n");
                    var staged=NhapDuLieuBUS.Validate(Entity.Customers,NhapDuLieuBUS.ReadFile(csv,Entity.Customers),Entity.Customers.Fields);
                    Assert(NhapDuLieuBUS.Import(Entity.Customers,staged,"TEST",validateOnly:true)==1 &&
                        KhachHangBUS.Search("TESTNEW").Rows.Count==0,"W11.01 dry run rollback");
                    Assert(NhapDuLieuBUS.Import(Entity.Customers,staged,"TEST")==1 &&
                        KhachHangBUS.Search("TESTNEW").Rows.Count==1,"W11.02 confirmed CSV");
                }
                finally { if (File.Exists(csv)) File.Delete(csv); }

                // Import một phiếu tương lai qua hai mức giá và xác minh các đoạn giá được chốt.
                var importedStart=today.AddDays(3).AddHours(16.5);
                var importedEnd=importedStart.AddHours(1);
                var importedXml=XmlHelper.Create(Entity.Bookings);
                importedXml.DocumentElement.AppendChild(XmlHelper.Element(importedXml,Entity.Bookings,
                    "TESTIMP","TEST1","TESTKH","TESTADM",importedStart,importedEnd,90000m,"DaDat"));
                Assert(NhapDuLieuBUS.Import(Entity.Bookings,importedXml,"TEST",validateOnly:true)==1 &&
                    DatSanBUS.Search(id:"TESTIMP").Rows.Count==0,"W11.03 AUDIT import dry run does not persist");
                Assert(NhapDuLieuBUS.Import(Entity.Bookings,importedXml,"TEST")==1 &&
                    DatSanBUS.PriceDetails("TESTIMP").Rows.Count==2,"W11.04 AUDIT imported future booking stores price segments");
                var later=tomorrow.AddDays(4).AddHours(9);
                Func<string> compete=()=>{
                    try { return DatSanBUS.Save(new BookingDraft { Court="TEST2",Customer="TESTKH",
                        Start=later,End=later.AddHours(1) }).Id; }
                    catch (InvalidOperationException error) when (error.Message.Contains("trùng")) { return null; }
                };
                var races=Task.WhenAll(Task.Run(compete),Task.Run(compete)).GetAwaiter().GetResult();
                Assert(races.Count(result=>result!=null)==1,"W09.01 concurrent booking accepts one write");
                var dashboard=ThongKeBUS.Home();
                Assert(dashboard.Visits.Rows.Count==7 && dashboard.Revenue.Rows.Count==30,"W13.01 AUDIT dashboard fills missing dates");

                var snapshot = DataSyncService.Snapshot(Entity.Customers);
                KhachHangBUS.Save(null,"TESTLATE","Khác TEST","0000000004","");
                Assert(Reject(()=>DataSyncService.Synchronize(Entity.Customers,snapshot,snapshot)),"W14.01 stale XML rejected");
                var baseline = DataSyncService.Snapshot(Entity.Customers);
                XsdValidator.Validate(Entity.Customers, baseline);
                var draft = (XmlDocument)baseline.CloneNode(true);
                var customer = draft.SelectSingleNode("/*/*[MaKH='TESTLATE']");
                Assert(customer != null, "REG.01 XPath finds the new customer in SQL snapshot");
                var invalid = (XmlDocument)draft.CloneNode(true);
                invalid.SelectSingleNode("/*/*[MaKH='TESTLATE']/MaKH").ParentNode
                    .RemoveChild(invalid.SelectSingleNode("/*/*[MaKH='TESTLATE']/MaKH"));
                Assert(Reject(()=>XsdValidator.Validate(Entity.Customers, invalid)),
                    "REG.02 XSD rejects a customer without its required key");
                customer["HoTen"].InnerText = "Đã đồng bộ TEST";
                DataSyncService.Synchronize(Entity.Customers, baseline, draft);
                Assert(DataSyncService.Snapshot(Entity.Customers)
                    .SelectSingleNode("/*/*[MaKH='TESTLATE']/HoTen")?.InnerText=="Đã đồng bộ TEST",
                    "REG.03 valid XML synchronizes back into SQL");

                // Dịch phiếu thử tới giờ SQL hiện tại, bảo toàn hai đoạn và số tiền.
                DateTime current=DatSanBUS.ServerNow();
                if (current.TimeOfDay>=new TimeSpan(23,58,0))
                {
                    Thread.Sleep(current.Date.AddDays(1)-current+TimeSpan.FromSeconds(1));
                    current=DatSanBUS.ServerNow();
                }
                today=current.Date;
                int startMinute=Math.Max(0,Math.Min(1379,(int)current.TimeOfDay.TotalMinutes-20));
                int shift=(int)(today.AddMinutes(startMinute)-start).TotalMinutes;
                Write((cn,tx) =>
                {
                    if (!string.Equals(cn.Database,catalog,StringComparison.Ordinal))
                        throw new InvalidOperationException("Fixture chỉ chạy trên đúng catalog thử nghiệm vừa tạo.");
                    Execute(cn,tx,@"UPDATE dbo.DatSan SET ThoiGianBatDau=DATEADD(minute,@shift,ThoiGianBatDau),
                        ThoiGianKetThuc=DATEADD(minute,@shift,ThoiGianKetThuc) WHERE MaDatSan=@id;
                        UPDATE dbo.ChiTietGiaDatSan SET BatDau=DATEADD(minute,@shift,BatDau),KetThuc=DATEADD(minute,@shift,KetThuc)
                        WHERE MaDatSan=@id;",P("id",booking.Id),P("shift",shift));
                    return 0;
                });
                DatSanBUS.Transition(booking.Id,false);
                Assert(Read(cn=>Scalar(cn,null,@"SELECT 1 FROM dbo.DatSan WHERE MaDatSan=@id
                    AND TrangThai=N'DangSuDung' AND KetThucSuDung IS NULL",P("id",booking.Id)))!=null,
                    "REG.04 check-in persists the active booking");
                DatSanBUS.Finish(booking.Id);
                Assert(Read(cn=>Scalar(cn,null,@"SELECT 1 FROM dbo.DatSan WHERE MaDatSan=@id
                    AND TrangThai=N'DangSuDung' AND KetThucSuDung IS NOT NULL",P("id",booking.Id)))!=null,
                    "REG.05 ending use persists the payment-ready booking");
                var badInvoice=XmlHelper.Create(Entity.Invoices);
                var paid=(DateTime)Read(cn=>Scalar(cn,null,"SELECT KetThucSuDung FROM dbo.DatSan WHERE MaDatSan=@id",P("id",booking.Id)));
                while(DatSanBUS.ServerNow()<paid) Thread.Sleep(200);
                badInvoice.DocumentElement.AppendChild(XmlHelper.Element(badInvoice,Entity.Invoices,"WRONGINV",booking.Id,paid,1m));
                Assert(Reject(()=>NhapDuLieuBUS.Import(Entity.Invoices,badInvoice,"TEST")) &&
                    !Read(cn=>DatSanBUS.HasInvoice(cn,null,booking.Id)),"W12.02 import rejects mismatched locked price");
                var invoice=HoaDonBUS.Pay(booking.Id);
                Assert(!string.IsNullOrEmpty(invoice.Id) && Reject(()=>HoaDonBUS.Pay(booking.Id)),"W12.03 payment and duplicate");
                var detail=HoaDonBUS.Detail(invoice.Id);
                Assert(detail.SelectSingleNode("/*/*/TongTien").InnerText=="120000","W12.04 proven saved amount");
                Assert(File.Exists(XsltHelper.Transform(Entity.InvoiceDetail,detail,invoice.Id)),"W14.02 .NET XSLT export");
                Assert(HoaDonBUS.SearchDisplay("Khách TEST").Rows.Count==1,"W12.05 AUDIT invoice lookup by customer name");
                Assert(DatSanBUS.WithDisplayDetails(DatSanBUS.Search(id:booking.Id)).Rows[0]["TenKhach"].ToString()=="Khách TEST",
                    "W08.07 AUDIT booking grid includes customer name");
                Assert(ThongKeBUS.Report(today,today,"Sân","TEST1").SelectNodes("/*/*[Ky='TEST1']").Count==1 &&
                    ThongKeBUS.Report(today,today,"Sân","TEST2").SelectNodes("/*/*").Count==0,"W13.02 AUDIT court filter separates reports");
                Assert(BootstrapPackage.ReadShippedManifest().Count==0,"W18.03 shipped bundle remains empty");
                for (int day=0;day<7;day++)
                {
                    var now=new DateTime(2030,5,6,18,0,0).AddDays(day);
                    var staged=DemoBootstrap.Prepare(now);
                    Assert((string)staged.Tables["NhanVien"].Select("MaNV='NV0001'")[0]["HoTen"]=="Quản trị trình diễn" &&
                        (string)staged.Tables["NhanVien"].Select("MaNV='NV0002'")[0]["HoTen"]=="Nhân viên trình diễn", "W04.03 AUDIT personalized employee names");
                    int bookings=staged.Tables["DatSan"].Rows.Count;
                    Assert(bookings>=1800 && bookings<=2500 && staged.Tables["SanCauLong"].Rows.Count==6,
                        "W04.04 PREMIUM demo XML prepared for weekday "+day);
                    Assert(Reject(()=>BootstrapPackage.Import(staged)),"W18.04 PREMIUM rejects demo in operating profile");
                }
                var source = new DatabaseEndpoint(args[0],catalog);
                DatabaseInitializer.Ensure(source,null);
                Assert(SqlConnectionSettings.Catalog==catalog && detail.SelectSingleNode("/*/*/TongTien").InnerText=="120000" &&
                    Convert.ToInt32(Read(cn => Scalar(cn,null,"SELECT COUNT(*) FROM dbo.HoaDon")))==1,
                    "W19.01 ensure twice keeps existing rows");
                string backup = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".bak");
                string restored = "QLSanCauLong_Test_Restore_" + Guid.NewGuid().ToString("N");
                try
                {
                    Read(cn =>
                    {
                        if (!string.Equals(cn.Database, catalog, StringComparison.Ordinal))
                            throw new InvalidOperationException("Backup fixture requires the isolated catalog.");
                        Execute(cn, null, "BACKUP DATABASE ["+catalog+"] TO DISK=@path WITH COPY_ONLY, CHECKSUM", P("path",backup));
                        return 0;
                    });
                    VanHanhBUS.RestoreCopy(backup, restored, 1);
                    Assert(File.Exists(backup) && Read(cn =>
                    {
                        cn.ChangeDatabase(restored);
                        return Scalar(cn,null,"SELECT TongTien FROM dbo.HoaDon WHERE MaHD=@id",P("id",invoice.Id));
                    }) is decimal restoredTotal && restoredTotal==120000m,
                        "REG.06 SQL full backup restores the invoice into a separate catalog");
                }
                finally { if (File.Exists(backup)) File.Delete(backup); }
                string package = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".qlsc");
                try
                {
                    BootstrapPackage.Export(package,password);
                    Assert(Reject(()=>BootstrapPackage.Read(package,password+"wrong")),"W15.01 wrong password rejected");
                    var transfer = BootstrapPackage.Read(package,password);
                    Assert(transfer.Count>0 && !transfer.Tables.ContainsKey("TaiKhoan"),"W15.02 preview and no credential table");
                    Assert(Reject(()=>BootstrapPackage.Import(transfer)),"W15.03 refuses nonempty source as target");
                    string destination = "QLSanCauLong_Test_" + Guid.NewGuid().ToString("N");
                    Console.WriteLine("Catalog đích thử nghiệm: " + destination);
                    DatabaseInitializer.Ensure(new DatabaseEndpoint(args[0],destination),null);
                    SessionManager.SignOut();
                    SqlConnectionSettings.Use(args[0],destination,remember:false);
                    Assert(BootstrapPackage.CanImport() && BootstrapPackage.Import(transfer)==transfer.Count &&
                        !VanHanhBUS.HasAccounts() && Convert.ToInt32(Read(cn=>Scalar(cn,null,
                        "SELECT COUNT(*) FROM dbo.HoaDon WHERE MaHD=@id",P("id",invoice.Id))))==1,
                        "W15.04 transfer preserves historical ID and payment");
                    Assert(Reject(()=>BootstrapPackage.Import(transfer)),"W15.05 duplicate transfer refused");
                }
                finally { if (File.Exists(package)) File.Delete(package); }
                Console.WriteLine("Completed checks: " + passed);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
            finally { SessionManager.SignOut(); }
        }
    }
}
