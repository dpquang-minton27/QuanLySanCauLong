# Chỉ mục kiểm định Nhóm 08

Lượt Windows 20261204-220234-10876f55: Debug và Release đều build 0 lỗi, 0 cảnh báo, mã thoát 0. Mỗi cấu hình đạt 62 phép tích hợp và 11 phép khởi tạo, tổng 146 lượt. Bộ ngoại tuyến đạt 49/49. E02 đã sửa; E01 vẫn mở (Fail riêng ngoài harness). Ma trận W01–W22 có 5 Pass, 15 Partial Pass và 2 Not Run.

Kết quả hiện hành nằm trong [kiểm định Nhóm 08](KiemDinh_BaoCao_Nhom08_Final.md) và [ma trận Nhóm 08](MaTran_NghiemThu_CapNhat.csv). Phần còn lại của tài liệu mô tả chứng cứ lịch sử LocalDBFix/Verified trước UIFix.

# Báo cáo kiểm định bản LocalDBFix

## Bằng chứng gắn với mã nguồn

Bản nguồn `QuanLySanCauLong_Submission_LocalDBFix.zip` có SHA-256 `bedbd9b1ff67c86e01b6a40b7de4f2946a7084ad75422e682392c0404b0587d1`. Lượt Windows `20261204-193105-0926f01d` đã được đối chiếu trực tiếp từ sáu tệp nguồn chứng cứ. Toàn bộ **129/129** SHA-256 trong `Source-SHA256.csv` khớp với ZIP nộp trước, ZIP LocalDBFix và mã nguồn nộp Verified. Xem [bản đối chiếu](../Evidence/Windows/DoiChieu_Source_SHA256.csv).

Windows `10.0.26300.0`, PowerShell `5.1.26100.10068`, Visual Studio 18 Insiders (2026 Insiders theo người kiểm thử), MSBuild `18.13.1-1.26561.2+ed0dd0e9b` cho .NET Framework và LocalDB `17.0.4025.3`. Harness dùng Windows Authentication và catalog thử riêng.

| Cấu hình | Build ứng dụng và harness | Lỗi | Cảnh báo | Nghiệp vụ | Demo riêng | Tổng lượt | Mã thoát |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Debug | Pass | 0 | 0 | 58 | 11 | 69 | 0 |
| Release | Pass | 0 | 0 | 58 | 11 | 69 | 0 |

Hai cấu hình chạy cùng bộ 69 mục (51 mã phân biệt, có lặp theo 7 thứ). Tổng cộng 138 lượt thực thi. [Chi tiết từng assertion và dòng log](../Evidence/Windows/ChiTiet_69_KiemTra.csv) và [tổng hợp build/harness](../Evidence/Windows/TongHop_Debug_Release.csv).

## Sự cố và các bản vá đã có

| Sự cố | Nguyên nhân được ghi nhận | Cách sửa trong mã nguồn chính thức | Bằng chứng |
| --- | --- | --- | --- |
| Dò MSBuild | Lượt 185806 dừng ở bước tìm MSBuild. Bản ghi này chỉ cho biết công cụ không được tìm thấy. | Ưu tiên VSINSTALLDIR, tìm ứng dụng trong PATH và dùng vswhere -prerelease cho Insiders. Kiểm tra tệp executable tồn tại. | Lượt 185806 ghi sự cố. Lượt 193105 nhận diện MSBuild Insiders và hoàn tất cả hai cấu hình. |
| Đường dẫn EXE | Lịch sử ToolFix mô tả Get-Command hoặc Resolve-Path trả nhiều ứng viên, làm toán tử gọi lệnh PowerShell nhận danh sách thay vì một đường dẫn. | Lọc tệp hợp lệ, Select-Object -First 1, trả một chuỗi đường dẫn và truyền tham số lệnh riêng. Kiểm tra tệp đầu ra bằng Join-Path. | Hai log của lượt 193105 ghi cả build ứng dụng và harness thành công, có bước kiểm tài nguyên. |
| SqlConnectionStringBuilder | Theo CHANGELOG, probe của PowerShell 5.1 đưa DataSource vào trình phân giải từ khóa, báo Keyword not supported trước khi kết nối. | Dùng indexer với Data Source, Initial Catalog, Integrated Security, Connect Timeout và Pooling. Lấy chuỗi bằng get_ConnectionString(). | Lượt 193105 probe LocalDB thành công trên PowerShell 5.1 và tiếp tục chạy SQL. |
| Tệp LocalDB MDF/LDF | Bản chép SQLProbeFix ghi SQL 5170 khi tạo catalog demo. Các instance LocalDB cùng người dùng có thể gặp tệp trùng ở thư mục mặc định. | Với catalog LocalDB mới, DatabaseInitializer chọn thư mục GUID trong LocalAppData, đặt FILENAME tường minh cho MDF và LDF. Catalog cũ giữ nguyên. | W04.05 Pass trong Debug và Release. W04.01–02 tiếp tục nạp và chạy lại không tăng số phiếu. |

Mã tạo LocalDB dùng `%LOCALAPPDATA%/QuanLySanCauLong/LocalDB/<GUID>/` cho từng catalog mới. `QLSC.mdf` và `QLSC_log.ldf` được chỉ định bằng đường dẫn đầy đủ. Cơ chế này chỉ chạy trên catalog mới khi `SERVERPROPERTY('IsLocalDB')=1`. SQL Server thông thường tiếp tục dùng script 01. Catalog đã tồn tại được kiểm cấu trúc và phiên bản theo luồng ứng dụng.


## Kết quả theo nghiệp vụ

- **Khởi tạo và quyền.** W03.01–06 kiểm catalog mới, đăng nhập Admin thử, chặn khởi tạo lần hai và thử ràng buộc SQL. W04.01–05 kiểm nạp cơ sở trình diễn, tránh nạp lặp, XML theo 7 thứ và hai tệp vật lý. W07.01–02 đăng nhập Quản trị trình diễn (Admin) và Nhân viên trình diễn (Staff) ở SessionManager, rồi kiểm Staff bị chặn ở BUS. W05–W06 kiểm các trường hợp có mật khẩu đã đổi, bị khóa, hồ sơ sửa, nhật ký và tên trùng.
- **Đặt sân và tính tiền.** W08.01–07 kiểm ngoại lệ ngày nghỉ, giá chồng lấn, hai đoạn giá, lịch trùng/liền kề và dữ liệu hiển thị tên khách. W09.01 gọi đặt sân đồng thời hai lần, chỉ một lần nhận mã phiếu. W10 và W12 kiểm từ chối nhận sân không đúng lúc, chuyển trạng thái trước thanh toán, từ chối thu sớm hoặc thu trùng, từ chối chứng từ sai giá và lưu tổng 120.000 đồng theo dữ liệu thử.
- **Nhập dữ liệu.** W11.01–04 chạy thử CSV khách và XML phiếu do harness tạo, kiểm rollback khi dry-run, xác nhận nhập và giữ hai đoạn giá. W15.01–05 thử gói giữa catalog, kiểm mật khẩu và bảo toàn chứng từ. Đây là dữ liệu thử tách khỏi dữ liệu vận hành.
- **XML/XSD/XPath/XSLT.** W14.01 kiểm từ chối đồng bộ bản XML cũ. W14.02 kiểm tạo được tệp HTML chi tiết hóa đơn bằng .NET XSLT. Kiểm XSD được gọi trong luồng nhập có dữ liệu hợp lệ; W12.04 và W13.02 đọc tổng tiền và lọc theo sân bằng XPath trong harness. Bộ ngoại tuyến chạy thêm XML/XSD sai, XPath có tham số và kiểm chuyển HTML. Tương tác trên WinForms, hiển thị HTML và các tình huống XSD/XPath trên giao diện còn chờ nghiệm thu riêng.

## Ma trận Windows W01–W22

| Mã | Phạm vi | Trạng thái | Assertion đạt mỗi cấu hình | Bằng chứng | Phạm vi còn lại |
| --- | --- | --- | ---: | --- | --- |
| W01 | Build Debug | Pass | 0 | Build ứng dụng và harness 0 lỗi, 0 cảnh báo; kiểm tài nguyên đầu ra; mã 0. | Đủ tiêu chí build. |
| W02 | Build Release và EXE ngoài IDE | Partial Pass | 0 | Build ứng dụng và harness 0 lỗi, 0 cảnh báo; kiểm tài nguyên đầu ra; mã 0. | Mở EXE từ thư mục phát hành ngoài IDE. |
| W03 | SQL và cấu trúc | Pass | 6 | W03.01–06 tạo catalog thử, kiểm schema trong Ensure, từ chối khởi tạo lại, xác nhận ba CHECK cấp bảng và từ chối dữ liệu đảo ngược. | Đủ tiêu chí schema của ca khởi tạo mới. |
| W04 | Nạp dữ liệu trình diễn | Pass | 17 | W04.01–05 nạp demo SQL, kiểm số phiếu và giữ nguyên số khi chạy lần hai; dữ liệu qua 7 thứ; hai tệp LocalDB ở thư mục GUID. | Đủ tiêu chí nạp lặp và kiểm lưu trữ. |
| W05 | Tài khoản cũ | Partial Pass | 3 | W05.01–03 đăng nhập Admin bằng mật khẩu đã đổi, giữ Staff bị khóa và giữ tên nhân viên đã sửa. | Đối chiếu trực tiếp hash, liên kết mã nhân viên và quyền của cả hai tài khoản trước/sau. |
| W06 | Trùng tên và nhật ký | Partial Pass | 2 | W06.01–02 giữ một dòng nhật ký và số phiếu, từ chối ghi đè tên trùng, kiểm có nội dung cảnh báo trong BUS. | Quan sát cảnh báo và luồng xử lý trên giao diện. |
| W07 | Phân quyền Admin/Staff | Partial Pass | 2 | W07.01–02 đăng nhập cả hai vai trò trong SessionManager; Staff bị chặn khi gọi nghiệp vụ quản lý nhân viên. | Thử nút/menu và phiên đang mở khi đổi quyền hoặc khóa tài khoản. |
| W08 | Đặt sân | Partial Pass | 7 | W08.01–07 kiểm ngày nghỉ, giá chồng lấn, hai đoạn giá, lịch chồng lấn/liền kề và dữ liệu tên khách cho lưới. | Tạo, mở, đổi khách, đổi giờ/sân và hủy rồi đặt lại qua WinForms. |
| W09 | Đặt đồng thời | Partial Pass | 1 | W09.01 thực hiện hai lời gọi BUS đồng thời cùng sân và giờ. Một lời gọi trả mã phiếu. | Đối chiếu phản hồi của hai phiên người dùng trên giao diện. |
| W10 | Nhận và kết thúc | Partial Pass | 2 | W10.01–02 chặn nhận sớm, hết khung và phiếu tương lai. Luồng thanh toán đi qua nhận và kết thúc ở tầng nghiệp vụ. | Thử sai ngày, lượt trước còn chạy và thao tác nhận/kết thúc trên giao diện. |
| W11 | Nhập dữ liệu | Partial Pass | 4 | W11.01–04 thử CSV và XML nghiệp vụ tạo trong harness: dry-run không lưu, nhập xác nhận và lưu hai đoạn giá. | Thử tệp XLSX/XML từ hộp chọn, ánh xạ, hàng sai giữa lô, ngày nghỉ và thư mục báo cáo chỉ đọc. |
| W12 | Thanh toán và hóa đơn | Partial Pass | 5 | W12.01–05 chặn thu sớm, từ chối giá sai, chặn thu trùng, xác nhận 120.000 đồng thử nghiệm và tra cứu hóa đơn theo khách. | Thử thanh toán hai phiên và đối chiếu hiển thị chứng từ. |
| W13 | Dashboard và thống kê | Partial Pass | 2 | W13.01–02 kiểm chuỗi 7/30 ngày và bộ lọc theo sân bằng dữ liệu từ BUS/XPath. | Đối chiếu KPI, biểu đồ, công suất và ngày 0 trên GUI. |
| W14 | XML/XSD/XPath/XSLT | Partial Pass | 2 | W14.01 từ chối bản XML cũ, W14.02 tạo HTML qua .NET XSLT; luồng nhập gọi XSD, W12.04/W13.02 dùng XPath. | Kiểm trên WinForms với XSD sai, XPath có tham số, HTML, bản nháp và hai phiên đồng bộ. |
| W15 | Gói chuyển dữ liệu | Pass | 5 | W15.01–05 thử mật khẩu sai, xem trước và loại bảng tài khoản, từ chối đích có dữ liệu, nhập đích thử và giữ ID/hóa đơn, chặn lần nhập trùng. | Đủ tiêu chí chuyển gói giữa các catalog thử. Chuyển sang máy khác thuộc W21. |
| W16 | Timeline | Not Run | 0 | Log không có thao tác Timeline. | Thử lọc ngày/sân/trạng thái, khung lẻ, nhiều phiếu và lệch giờ SQL. |
| W17 | WinForms và DPI | Not Run | 0 | Log không chứa ca tương tác WinForms hoặc ảnh giao diện. | Kiểm font, độ phân giải, DPI, biểu đồ, DataGridView, nút và cuộn. |
| W18 | Hai profile | Partial Pass | 10 | W18.01–04 chặn dữ liệu/catalog demo ở vận hành; bộ vận hành đi kèm không tự nạp giao dịch. | Mở hai profile qua F5/EXE và đối chiếu cấu hình, log, XML/HTML. |
| W19 | Kết nối và migration | Partial Pass | 1 | Runner dò và khởi động LocalDB, probe kết nối; W19.01 chạy Ensure lần hai và kiểm còn chứng từ. | Named instance khác, thiếu quyền hoặc runtime, schema dở dang và thông báo. |
| W20 | Sao lưu và khôi phục | Not Run | 0 | Log không có ca thực hiện backup hoặc restore. | Thử khôi phục tên mới, trùng tên, sai profile; đếm lại catalog gốc. |
| W21 | Chuyển máy | Not Run | 0 | Các gói dữ liệu chỉ được thử giữa catalog trong cùng lượt Windows. | Đổi thư mục, ổ đĩa, tài khoản Windows hoặc máy; thử ứng dụng ở đích. |
| W22 | Hiệu năng | Not Run | 0 | Có thời lượng build, chưa có phép đo hiệu năng của ứng dụng. | Đo Dashboard, Timeline, hóa đơn và XML lớn với cỡ dữ liệu ghi kèm. |

Tổng: **4 Pass, 13 Partial Pass, 5 Not Run, 0 Fail**. `Pass` có đủ bằng chứng cho tiêu chí nhóm. `Partial Pass` có bước tự động đạt và còn bước riêng chưa được xác minh. `Not Run` chưa có ca chạy tương ứng. `Fail` dùng khi có lỗi thực tế chưa được xử lý. W01/W02 có bằng chứng build riêng nên không tính vào 69 assertion. CSV gốc `WindowsEvidence.csv` trong ZIP là mẫu runner; bảng trên được chốt theo log và tiêu chí từng nhóm.

## Kiểm tra độc lập và giới hạn

49 phép ngoại tuyến thuộc 7 bộ được chạy lại sau giải nén. [Nhật ký ngoại tuyến](../Evidence/Windows/KiemTraNgoaiTuyen.txt). WinForms, DPI, Timeline, hiệu năng, sao lưu/khôi phục, chạy EXE ngoài IDE và chuyển máy còn cần bằng chứng riêng. Bằng chứng mới xác nhận bản build Release nhưng ZIP nộp chưa kèm bản EXE đã build hoặc ảnh WinForms mới. Catalog đã có dữ liệu và cơ chế Portable giữ nguyên.

## Dữ liệu và phạm vi vận hành

Hồ sơ Dương Gia HX ghi nguồn công khai và mức xác minh theo từng trường. Bộ tổng hợp thuộc profile trình diễn. Profile vận hành lưu dữ liệu người phụ trách có quyền đưa vào hệ thống. Các chứng từ thử nghiệm trong các catalog riêng dùng để kiểm tra nghiệp vụ và không đại diện doanh thu cơ sở.

## Lịch sử bản Submission trước LocalDBFix

Các kết quả trong mục này mô tả giai đoạn trước lượt xác minh LocalDBFix.

Những kết luận sau thuộc giai đoạn trước, đối chiếu theo tên phiên bản và đầu vào từng thời điểm.

# Nghiệm thu bản Submission trên nền Premium Verified

Đầu vào là `QuanLySanCauLong_Premium_Audited(1).zip`. Bản gốc đạt 29 phép kiểm ngoại tuyến. Bản Verified bổ sung 10 ca sau 29 ca ban đầu. Bản Submission giữ nguyên bốn bộ thử và đồng nhất mã nhóm trong báo cáo, hướng dẫn và harness Windows. Môi trường hiện tại không có Windows, MSBuild hoặc SQL Server. Các thay đổi quanh C#, SQL và giao diện được đọc tĩnh, kết quả chạy Windows được ghi riêng.

## Lỗi phát hiện và vá

| Mã | Chức năng, độ nghiêm trọng | File liên quan | Nguyên nhân và điều kiện tái hiện | Sửa và kết quả kiểm tra | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| F01 | Nhận sân, P1 | `BookingRules.cs`, `DatSanBUS.cs` | Kiểm theo ngày nên phiếu có thể nhận sân trước giờ hoặc sau khi hết khung. Tra cứu sân trống cũng dùng đồng hồ tối thiểu, cho cả khung quá khứ. | Dùng giờ SQL và khoảng nửa mở, kiểm tra sân hoạt động và lượt đang chạy. VS01–VS02 đạt ngoại tuyến. | Đã vá, Windows W08–W10 Not Run |
| F02 | Nhập phiếu đang sử dụng, P1 | `NhapDuLieuBUS.cs` | Phiếu bắt đầu sau giờ hiện tại hoặc sân bảo trì vẫn có thể được nhập là đang sử dụng. | Dùng một mốc SQL cho cả lô và kiểm tra thêm giờ bắt đầu, trạng thái sân. VS02 đạt ngoại tuyến. | Đã vá, W11 Not Run |
| F03 | Tiền chứng từ, P1 | `NhapDuLieuBUS.cs`, `BootstrapPackage.cs` | Nhập trực tiếp hoặc gói chuyển máy có thể chứa hóa đơn sai tổng đã chốt. | Đối chiếu tổng theo đoạn giá khi có đoạn. Lịch sử thiếu đoạn giữ chứng từ nguồn. Từ chối chứng từ tương lai trong gói. VS03 đạt ngoại tuyến. | Đã vá, W12–W15 Not Run |
| F04 | Timeline, P1 | `FrmLichDatSan.cs`, `FrmDatSan.cs`, `FrmThongKe.cs` | Giờ máy khách sai làm khung rảnh sai. Khung cuối lẻ bị bỏ, hai phiếu trong một ô có thể chỉ hiện một. | Lấy giờ SQL, dùng đồng hồ trôi để vẽ, kiểm lại khi bấm; hiện khung lẻ, lọc chờ thanh toán, chọn từng phiếu khi ô có nhiều phiếu. VS09 đạt ngoại tuyến. | Đã vá, W16–W17 Not Run |
| F05 | Hai profile và khôi phục, P1 | `DatabaseInitializer.cs`, `SqlConnectionSettings.cs`, `DemoBootstrap.cs`, `FrmKetNoiSql.cs` | Catalog demo khôi phục với tên riêng bị chặn ngay bởi tên. Dấu nguồn cũng có thể trùng với tham chiếu lô nhập nghiệp vụ. | Kiểm tra dấu nguồn đúng loại trước khi dùng bản sao. Catalog vận hành mang dấu trình diễn bị từ chối. Catalog trình diễn tên khác phải đã tồn tại, có dấu nguồn. VS10 đạt ngoại tuyến. | Đã vá, W18–W20 Not Run |
| F06 | Tài khoản cũ, P1 | `DemoBootstrap.cs`, `FrmDangNhap.cs` | Tài khoản vô hiệu hóa hoặc đổi chức vụ vẫn đủ điều kiện đổi tên trong bản Audited. | Chỉ nâng cấp bản seed gốc còn hoạt động, đúng chức vụ và không xung đột tên. Giữ hash, mã nhân viên, quyền và nhật ký; cảnh báo trường hợp cần đối soát. VS05 đạt ngoại tuyến. | Đã vá, W04–W06 Not Run |
| F07 | Liên hệ, P2 | `KhachHangBUS.cs`, `NhanVienBUS.cs`, `XPathHelper.cs`, `CatalogPages.cs` | Giá trị quy ước được che ở lưới, nhưng còn lộ ở hộp sửa và có thể trúng tìm số. | Chặn so khớp sentinel, hiển thị trống và cho phép bỏ trống riêng ở profile demo. Vận hành giữ quy tắc số điện thoại. VS06 đạt ngoại tuyến. | Đã vá, W17 Not Run |
| F08 | Hiệu năng tìm và lọc, P2 | `HoaDonBUS.cs`, `DatSanBUS.cs`, `DatabaseHelper.cs` | Lọc lịch nhỏ vẫn truy vấn toàn bộ giá, tìm hóa đơn tải XML hai lần. | Chỉ bổ sung thông tin các khóa đã lọc bằng tham số XML định kiểu. Tìm hóa đơn dùng một ảnh XML. VS10 đạt ngoại tuyến; chưa đo thời gian Windows. | Đã vá, W22 Not Run |
| F09 | HTML danh sách, P2 | `XsltHelper.cs`, `Entity.cs`, `BaoCaoDatSan.xsd`, `BaoCaoHoaDon.xsd`, các stylesheet và Form | XML nghiệp vụ chỉ lưu khóa nên danh sách HTML thiếu tên và tiền. | XML báo cáo riêng có tên khách, sân, nhân viên; thêm HTML theo bộ lọc và định dạng ngày. XML trao đổi giữ schema cũ. VS07–VS08 đạt ngoại tuyến. | Đã vá, W14 Not Run |
| F10 | Thông báo XSD và SQL, P3 | `XsdValidator.cs`, `Ui.cs`, `SqlConnectionSettings.cs` | XSD nhiều dòng khó tìm nút. Lỗi SQL nghiệp vụ hiện thông báo chung. | Hiển thị tên nút nguồn khi trình xác thực cung cấp. Giữ thông báo SQL nghiệp vụ có mã riêng. VS08 kiểm độc lập lỗi cấu trúc. | Đã vá, W14 Not Run |

F01 chọn quy tắc của đồ án. Giờ nhận thuộc `[bắt đầu, kết thúc)` theo SQL. Đến sớm có thể dời lịch nếu sân trống. Hết giờ thì nhân viên xử lý khách không đến bằng đối soát và hủy hoặc tạo phiếu mới. Ứng dụng giữ phiếu quá hạn để tra cứu, chưa tự chuyển trạng thái. Đây không phải chính sách đã được Dương Gia HX xác nhận.

## Hai lỗi bổ sung qua rà soát mã nguồn

| Mã | Nhóm | Nguyên nhân, tái hiện và cách sửa | Xác minh |
| --- | --- | --- | --- |
| SUB-F01 | W08 | Hộp chọn khách từng chỉ chứa kết quả tìm gần nhất. Mở phiếu của khách B sau khi lọc A có thể giữ sai lựa chọn. Khôi phục danh sách khi thiếu khóa gốc, đối chiếu khóa khách/sân rồi mới cho lưu. | Hồi quy tĩnh SUB01 đạt. Chuỗi thao tác WinForms W08 chưa chạy. |
| SUB-F02 | W11 | Hộp lưu báo cáo chạy chung với thao tác nhập. Nếu ổ đĩa không ghi được sau commit, thông báo chung khiến người dùng dễ hiểu nhầm lô chưa ghi. Tách lưu tệp sang bước tùy chọn và báo rõ SQL đã ghi. | Hồi quy tĩnh SUB02 đạt. Ca ghi vào thư mục chỉ đọc và đối chiếu SQL chưa chạy. |

## Kết quả kiểm tra đã chạy

| Mã | Loại | Đầu vào và bước | Mong đợi | Thực tế | Kết quả |
| --- | --- | --- | --- | --- | --- |
| BASE01–13 | Ngoại tuyến, XML và kiểm tra tĩnh | Chạy `verify_artifacts.py` từ ZIP giải nén | XML/XSD/XPath/XSLT, cấu trúc build, ba CHECK cấp bảng hợp lệ | 13 ca đạt | Pass |
| BASE14–21 | Ngoại tuyến, đối chiếu dữ liệu | Chạy `verify_demo.py`, kiểm seed, khóa, lịch, chi tiết và hóa đơn | Không có lịch giao nhau; tiền và khóa khớp | 8 ca đạt | Pass |
| BASE22–29 | Ngoại tuyến và mô hình độc lập | Chạy `verify_audit.py`, kiểm 7 thứ × 6 giờ, tài khoản, nhập và thống kê | Dữ liệu và điều kiện phía mã phù hợp | 8 ca đạt | Pass |
| VS01–10 | Ngoại tuyến, mô hình và kiểm tra tĩnh | Chạy `verify_verified.py`: biên thời gian, phép giao, tiền chứng từ, cuối tháng/năm, qua năm nhuận, tài khoản, sentinel, XML/XSD/HTML, Timeline và profile | Bộ hợp đồng đã cập nhật đạt, dữ liệu mẫu giữ nguyên | 10 ca đạt | Pass |
| SUB01–05 | Ngoại tuyến, hợp đồng mã và XML | Chạy `verify_submission.py`, đối chiếu hai sửa đổi, mã nhóm, tệp runner và kiểm XML/XSD/XSLT | Hợp đồng khớp và tài nguyên hợp lệ | 5 ca đạt | Pass |

Bản Submission giữ 39 ca Verified, bổ sung 5 ca. Lần chạy cuối có 44 ca đạt và 0 thất bại. Xem `Tests/KetQuaSubmission.txt` cho lần giải nén ZIP Submission. Log Verified được giữ để đối chiếu. Những ca trên không thực thi WinForms, câu lệnh SQL Server hoặc thuật toán C#.

Ma trận Windows ở đầu tài liệu áp dụng cho lượt xác minh LocalDBFix.

## Bằng chứng nhận được

- Nguồn chuẩn `QuanLySanCauLong_Premium_Verified.zip`, SHA-256 `1d68feb87781b78c60f005f533bcf8317cc4ce466b0f38642c2936fd9bb518b0`.
- Đã đọc mẫu báo cáo của giảng viên và đối chiếu bố cục A4, thông tin bìa, lời mở đầu, mục lục, các chương và mục kỹ thuật XML. Giữ các trường chưa được cung cấp trên trang bìa.
- Các ảnh lịch sử E01–E03 minh họa lỗi bản trước và hộp kích hoạt. Sự hiện diện của mục tham chiếu hoặc câu lệnh đã sửa được đối chiếu tĩnh. Nhật ký chi tiết nằm ở `Screenshots/README.md`.
- Ở giai đoạn Submission trước LocalDBFix, hồ sơ khi đó chưa có log build, log tích hợp hoặc ảnh WinForms. Không phát hiện lỗi runtime mới qua bằng chứng hiện có. Chỉ sửa hai hành vi giao diện nêu dưới đây. SQL schema, tài khoản và dữ liệu khởi tạo giữ nguyên từ Verified.
- `Tests/WindowsEvidence.csv` có 22 dòng để ghi kết quả thực tế. Chỉ kết luận Pass cho một nhóm khi các bước bắt buộc đã chạy và có bằng chứng tương ứng. Dòng Pass của một phép kiểm tự động không chuyển trạng thái cả nhóm.

## Giới hạn còn lại

- Dữ liệu tham chiếu đã kiểm gồm 6 sân, 270 khách, 9 nhân viên, 2.267 phiếu (150 hủy), 2.680 đoạn giá, 2.117 chứng từ và 168 khung giá. Số dòng đưa vào SQL phụ thuộc ngày/giờ lần khởi tạo. Chưa có dữ liệu khách, giao dịch, giá chính thức hay lịch sử vận hành từ cơ sở.
- Công suất quá khứ dùng giờ hoạt động và tình trạng sân hiện tại. Chưa có bảng phiên bản hóa cấu hình công suất. Tỷ lệ đặt khác số đo sử dụng thực tế.
- Giới hạn nghiệm thu hiện hành nằm trong ma trận LocalDBFix ở đầu tài liệu. Bộ kiểm định kèm lệnh để thực hiện các bước còn lại.
