# Nghiệm thu trên Windows

## Hồ sơ nộp UIFix · Nhóm 08

Lượt Windows 20261204-220234-10876f55: Debug và Release đều build 0 lỗi, 0 cảnh báo, mã thoát 0. Mỗi cấu hình đạt 62 phép tích hợp và 11 phép khởi tạo, tổng 146 lượt. Bộ ngoại tuyến đạt 49/49. E02 đã sửa; E01 vẫn mở (Fail riêng ngoài harness). Ma trận W01–W22 có 5 Pass, 15 Partial Pass và 2 Not Run. [Ma trận Nhóm 08](../Documents/MaTran_NghiemThu_CapNhat.csv). Log gốc ở TestResults; Evidence/Windows lưu kết quả lịch sử.

Giải nén trọn ZIP. Cần Visual Studio hoặc Build Tools có MSBuild và .NET Framework 4.8 Targeting Pack. Kiểm thử SQL cần Windows Authentication và quyền tạo database thử. Cấu hình ứng dụng đã lưu và catalog nghiệp vụ hiện có được giữ nguyên.

## Chạy tự động bằng một lần nhấp đúp

Mở **KiemThuTuDong.cmd** ở thư mục Solution. Tệp dò MSBuild trong PATH hoặc qua vswhere. Tệp ưu tiên tạo LocalDB riêng; nếu chưa tìm được LocalDB phù hợp, dò các SQL Server cục bộ và kiểm tra quyền tạo catalog thử. Harness chỉ ghi vào catalog mới. Không tự khởi động dịch vụ SQL Server, xóa catalog hoặc dùng cấu hình SQL lưu của ứng dụng.

- **TestResults/<lượt chạy>/TongHop.txt** ghi môi trường, nơi thử, mã dừng và các phần không chạy.
- **Debug.log** và **Release.log** ghi build, kiểm tra tài nguyên và các lời xác nhận của harness.
- **Source-SHA256.csv** gắn kết quả với tập tệp đã dùng. **WindowsEvidence.csv** dùng để lưu kết quả từng nhóm. Mã `W08.03` là một phép kiểm trong nhóm `W08`. Một phép kiểm đạt chưa đủ kết luận cả nhóm đạt.
- Mã trả về `0` là các lệnh đã thực hiện hoàn tất, `1` là một lệnh lỗi, `2` là thiếu MSBuild hoặc SQL để hoàn tất kiểm thử. Khi thiếu SQL, script vẫn thử build cả hai cấu hình.
- Nếu dùng SQL Server cục bộ mà không tạo được LocalDB riêng, phần seed đầy đủ và nâng cấp hai tài khoản cũ được ghi chưa chạy. Ứng dụng và binary test được build nhưng tệp tự động không mở các màn hình để xác minh WinForms/DPI.

Muốn chạy từng phần trong Developer PowerShell, thay tên máy chủ bằng instance SQL được phép thử:

```powershell
.\Tests\Check-Windows.ps1 -TestServer '(localdb)\MSSQLLocalDB' -Configuration Debug -IncludeDemo
.\Tests\Check-Windows.ps1 -TestServer '(localdb)\MSSQLLocalDB' -Configuration Release -IncludeDemo
.\Build-Release.ps1
```

`-IncludeDemo` tạo thêm instance tên duy nhất `QLSCVerify_...` dành cho seed và kiểm tra nâng cấp. Instance do script tạo được dừng sau kiểm thử và giữ lại để đối chiếu. Tham khảo [công cụ SqlLocalDB](https://learn.microsoft.com/sql/tools/sqllocaldb-utility).

## 22 nhóm dùng chung

| Mã | Thao tác và bằng chứng |
| --- | --- |
| W01 | Build Debug, ghi mã trả về, log và các tài nguyên được kiểm tra. |
| W02 | Build Release và chạy EXE ngoài IDE. Lưu log build và ảnh EXE đã chạy. |
| W03 | Tạo schema của catalog thử. Đối chiếu 14 bảng cùng các CHECK cấp bảng; thử giá hoặc ngày bị đảo ngược. |
| W04 | Tự nạp dữ liệu trình diễn, ghi số dòng rồi chạy lại. Số dòng phải giữ nguyên. |
| W05 | Thử bản cũ có mật khẩu đổi, tài khoản bị khóa hoặc hồ sơ đã chỉnh; giữ nguyên hash, mã nhân viên và quyền. |
| W06 | Thử tên đích đã tồn tại. Hai tài khoản, lịch sử và nhật ký phải được giữ, có cảnh báo trong trường hợp cần đối soát. |
| W07 | Đăng nhập Admin và Staff. Kiểm tra menu, thao tác BUS yêu cầu Admin và phiên cũ sau khi quyền hoặc trạng thái thay đổi. |
| W08 | Tạo, mở, đổi khách, đổi giờ, đổi sân, hủy rồi đặt lại. Thử lịch liền kề, chồng lấn, giá nhiều đoạn, đóng cửa ngày ngoại lệ. Thử tìm khách A rồi mở và lưu phiếu của B; khách B phải được giữ. |
| W09 | Cho hai phiên thao tác trên cùng một sân và khoảng giờ. Chỉ một giao dịch được ghi. |
| W10 | Nhận quá sớm, đúng giờ, hết giờ, sai ngày và khi lượt trước còn chạy. Sau khi nhận đúng, xác nhận kết thúc. |
| W11 | Xem trước, ánh xạ, thử nhập XLSX/CSV/XML, dữ liệu sai giữa lô và ngày nghỉ. Sau một lần nhập thành công, thử lưu báo cáo vào thư mục chỉ đọc và kiểm tra SQL vẫn lưu đúng một lô. |
| W12 | Thử thu trước giờ kết thúc, thu hai lần hoặc nhập tiền khác giá đã chốt. Đối chiếu ID và tổng trong HoaDon. |
| W13 | Đối chiếu KPI, biểu đồ và thống kê lọc từng sân với SQL, gồm ngày có giá trị 0. |
| W14 | Thử XSD sai, XPath trả dữ liệu, chuyển HTML thật bằng XSLT, chỉnh XML ở hai phiên và mở cảnh báo bản nháp chưa lưu. |
| W15 | Xuất/nhập gói mã hóa, thử mật khẩu sai, đảm bảo đích có dữ liệu giữ nguyên. |
| W16 | Đổi ngày, lọc sân/trạng thái, thử khung cuối lẻ, ô có nhiều phiếu và máy khách lệch giờ SQL. |
| W17 | Mở các màn hình ở 1366×768, 1600×900, 1920×1080, 2560×1440 và DPI 100%, 125%, 150%. Kiểm font, cột, nút, cuộn và trạng thái rỗng. |
| W18 | Chạy hai profile. Đối chiếu catalog, dữ liệu, tài khoản, XML/HTML và bảo vệ chống nhập nhầm loại. |
| W19 | Thử kết nối named instance, thiếu quyền, runtime thiếu hoặc schema dở dang trên môi trường thử. Kiểm tra chạy lại và thông báo. |
| W20 | Khôi phục thành catalog tên mới, thử hai lượt trùng tên và chọn sai profile. Số dòng catalog gốc phải giữ nguyên. |
| W21 | Đổi thư mục, ổ đĩa, tài khoản Windows và máy. Xác nhận F5/EXE tìm tài nguyên tương đối, không dùng nguồn của máy trước. |
| W22 | Đo mở Dashboard, Timeline, tìm hóa đơn một dòng và hàng nghìn dòng, xử lý XML lớn. Ghi thời gian và cỡ dữ liệu. |

Ma trận kết quả chính thức nằm trong [báo cáo kiểm định](../Documents/BAO_CAO_KIEM_DINH_CUOI.md). Xem [hướng dẫn chụp ảnh](../Screenshots/HuongDanChupAnh.md) và xóa thông tin cá nhân, mật khẩu hoặc tên máy chủ nhạy cảm trước khi chia sẻ log.
