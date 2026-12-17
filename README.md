# Quản lý sân cầu lông – Công nghệ XML (Nhóm 08)

Đồ án C# WinForms, .NET Framework 4.8, SQL Server/Express LocalDB, XML, XSD, XPath, XSLT. Bản source công khai dựa trên UIFix ngày 17/12/2026; biệt danh và mật khẩu khởi tạo **chỉ dành cho catalog trình diễn**, không phải tài khoản vận hành.

## Cài đặt trên Windows
1. Cài Visual Studio có workload **.NET desktop development** và .NET Framework 4.8 Developer/Targeting Pack.
2. Cài SQL Server Express LocalDB hoặc SQL Server có Windows Authentication, quyền tạo database và thực hiện migration. LocalDB chạy theo Windows user hiện tại. Không cần sửa tên máy trong App.config. Không đặt mật khẩu SQL vào repo.
3. Mở Developer PowerShell tại thư mục repository, chạy ` .\Setup.ps1 ` để kiểm tra môi trường (có thể dùng `-OpenDownloadPages`). Xem `Setup/README.md`.
4. Mở `QuanLySanCauLong.sln` bằng Visual Studio, chọn Debug hoặc Release, **Build > Build Solution**, nhấn F5. Ứng dụng tự dò SQL/LocalDB, tạo/migrate catalog nếu có quyền. Khi cần, chọn instance thủ công; không xóa database, MDF/LDF đã có.
5. Profile trình diễn mặc định tự nạp dữ liệu tổng hợp trên catalog mới. Bản công khai sử dụng tài khoản **demo_admin_01** / **DemoAdmin!Only2026** hoặc **demo_staff_01** / **DemoStaff!Only2026** (chỉ dùng với cơ sở trình diễn mới của bản công khai). Nếu đã có catalog trình diễn từ gói nộp, dùng tài khoản gốc đang có; không ghi đè mật khẩu hoặc xóa dữ liệu. Profile vận hành tách riêng, yêu cầu tự kích hoạt Admin an toàn và nhập dữ liệu được phép sử dụng.
6. Để tạo bản Release, chạy `.\Build-Release.ps1`, sau đó mở `Release-Portable\Start.cmd` nếu build thành công.

Tham khảo [LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb), [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48). Hướng dẫn chi tiết: Documents/HuongDanCaiDat.md, Documents/HuongDanSuDung.md, Documents/HuongDanChuyenMay.md.

## Dữ liệu và nghiệp vụ
Dữ liệu trình diễn là tổng hợp; không phải khách hàng, nhân viên, giao dịch hoặc doanh thu thật của Dương Gia HX. SQL là nguồn chính. XML hỗ trợ kiểm tra XSD, truy vấn XPath, XSLT sang HTML, xuất/nhập và đồng bộ có kiểm tra. Công nghệ, giao diện và thuật toán nghiệp vụ UIFix được giữ nguyên. Không sử dụng mật khẩu demo cho hệ thống thực tế.

## Kiểm thử
`KiemThuTuDong.cmd` build Debug/Release và chạy kiểm tra tích hợp trên catalog riêng; log vào TestResults. Xem Tests/HuongDanWindows.md. Bộ hồ sơ gốc UIFix đã có bằng chứng 73 mục x 2 cấu hình (146 lượt) và 49/49 ngoại tuyến. E02 đã sửa; E01 còn mở; W21/W22 Not Run. Bản public có thay đổi dữ liệu danh tính demo và các giá trị test tương ứng; không tuyên bố kết quả Windows cũ là build của bản public. Một số kiểm tra ngoại tuyến cần tài liệu/hồ sơ đầy đủ không có trong repository; dùng gói nộp riêng để đối chiếu. Không kèm EXE, log Windows, báo cáo cá nhân, ảnh hoặc backup dữ liệu.

## Lịch sử
Nhánh backup-pre-submission-20261217 giữ phiên bản Java cũ của repository; không viết lại lịch sử. Gói nộp chính thức giữ nguyên tài khoản và chứng cứ kiểm thử gốc.
