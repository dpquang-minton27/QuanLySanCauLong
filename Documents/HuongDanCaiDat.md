# Hướng dẫn cài đặt bản Portable

## Cài đặt và build

Lượt xác minh có build Debug/Release. Nếu kiểm mở EXE ngoài IDE, ghi lại kết quả W02 từ thư mục phát hành. Xem [ma trận W01–W22](../Evidence/Windows/MaTran_Windows.csv).

## Cài từ bộ nộp LocalDBFix

Giải nén toàn bộ thư mục, mở `QuanLySanCauLong.sln` bằng Visual Studio trên Windows và cài .NET Framework 4.8 Targeting Pack. Với bản Insiders, runner có dò `vswhere -prerelease`. Nếu thiếu MSBuild, mở Developer PowerShell từ bản Visual Studio đã cài workload hoặc dùng Build Tools rồi chạy lại `KiemThuTuDong.cmd`. Runner ghi môi trường và bước dừng vào `TestResults`.

LocalDB phải có quyền ghi trong hồ sơ người dùng hiện tại. Catalog LocalDB mới dùng thư mục riêng dưới `%LOCALAPPDATA%/QuanLySanCauLong/LocalDB/`. Giữ nguyên catalog hiện có khi cài lại. Xem [hướng dẫn nghiệm thu Windows](../Tests/HuongDanWindows.md) để kiểm tra bằng database riêng.

## Chuẩn bị

- **Mở Solution** cần Visual Studio trên Windows, workload **.NET desktop development** và .NET Framework 4.8 Developer Pack hoặc Targeting Pack.
- **Chạy EXE đã build** cần .NET Framework 4.8 trở lên. Chép nguyên thư mục chứa EXE và các thư mục tài nguyên.
- Cần một SQL Server đã cấp quyền Windows Authentication hoặc SQL Server Express LocalDB. LocalDB mặc định chạy theo tài khoản Windows hiện tại. Các tài khoản Windows khác nhau có thể có các cơ sở LocalDB riêng.
- Mở PowerShell tại thư mục giải nén và chạy `.\Setup.ps1` để kiểm tra runtime và quyền ghi `%LOCALAPPDATA%\QuanLySanCauLong`. Thêm `-OpenDownloadPages` nếu cần mở trang tải chính thức. Xem [cách dùng trình cài có xác nhận](../Setup/README.md).

## Khởi động

1. Mở Solution rồi nhấn **F5**, hoặc mở `Start.cmd` trong bản Release đã build.
2. Màn hình khởi động báo từng bước. Phiên LocalDB mới có thể cần thêm thời gian. Ứng dụng thử lại kết nối có giới hạn.
3. Nếu đã có cấu hình hợp lệ đã nhớ thì dùng kết nối đó. Nếu không, ứng dụng dò SQL cục bộ, theo thứ tự tạo mới LocalDB, Express, default và named instances tìm thấy trong Registry. Kết quả dò ưu tiên catalog vận hành đã tồn tại hơn tạo mới. Có nhiều catalog tìm thấy thì màn hình chọn kết nối hiển thị tên máy chủ và catalog trong thông báo.
4. Với cơ sở mới, nhận gói chuyển máy được phép dùng nếu có, hoặc tiếp tục kích hoạt Admin. Mật khẩu Admin do người dùng đặt và có ít nhất 10 ký tự.
5. Đăng nhập và cấu hình thông tin cơ sở, giờ mở cửa, sân và giá. Thiết lập kết nối không tự tạo dữ liệu nghiệp vụ.

| Tình huống | Cách xử lý |
| --- | --- |
| Chưa phát hiện LocalDB hoặc SQL Server | Dùng `Setup.ps1` và cài LocalDB nếu muốn chạy độc lập, hoặc kết nối SQL Server do quản trị viên cung cấp. |
| SQL Server hiện có nhưng Windows không có quyền | Áp dụng quyền cho tài khoản Windows theo chính sách quản trị SQL. Tạo catalog và migration cần quyền bổ sung. |
| Thiếu bảng cấu trúc hoặc lỗi sao lưu | Giữ nguyên catalog và liên hệ người quản trị để kiểm tra bản sao. Luồng khởi động nêu cụ thể lớp lỗi và tên catalog trong các tình huống có thể xác định. |
| Có nhiều catalog | Dùng đúng máy chủ và catalog đã được chủ dữ liệu xác nhận. Lựa chọn thủ công được lưu cho tài khoản Windows hiện tại. |
| Không có bản EXE | Chạy `.\Build-Release.ps1` trên Windows rồi mở `Release-Portable\Start.cmd`. |

Tài liệu chính thức của Microsoft về [LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb) và [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48).

## Profile trong bản Premium

Bản Premium mở profile trình diễn theo mặc định. Đăng nhập bằng tài khoản trong README sau khi quá trình nạp XML hoàn tất. Có thể dùng nút **Chuyển sang vận hành** tại màn hình đăng nhập để dùng cơ sở vận hành đã có. Tham số `--van-hanh` mở thẳng profile vận hành. Cả hai profile dùng riêng tệp lựa chọn điểm kết nối SQL.

## Kiểm tra bản Verified

Dùng README để lấy hai tài khoản trình diễn hiện hành. Với bản sao trình diễn có tên khác, nhập tên catalog đã khôi phục trong profile trình diễn. Ứng dụng kiểm tra dấu nguồn trước khi kết nối.

## Bản nộp Submission

Để xác minh cài đặt, nhấp đúp `KiemThuTuDong.cmd`. Xem Debug.log, Release.log và TongHop.txt trong TestResults. Sau khi xác nhận có bản build, mở Solution hoặc ứng dụng để thực hiện W02, W16, W17 và các nhóm cần thao tác. Chưa có EXE trong gói nộp.
