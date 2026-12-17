# Danh mục ca kiểm thử

## Đối chiếu LocalDBFix

Danh sách [69 lượt kiểm tự động mỗi cấu hình](../Evidence/Windows/ChiTiet_69_KiemTra.csv) và [ma trận W01–W22](../Evidence/Windows/MaTran_Windows.csv) thống nhất với harness. Giữ riêng kết quả Windows, kiểm thử C#/SQL, kiểm tra WinForms thủ công và kiểm tra ngoại tuyến.

Kết quả Windows được ghi theo W01–W22 tại [báo cáo kiểm định](../Documents/BAO_CAO_KIEM_DINH_CUOI.md).
Xem [cách thực hiện](HuongDanWindows.md). Phần tự động đã chạy trên LocalDBFix ở lượt `20261204-193105-0926f01d`. Ma trận hiện hành có 4 Pass, 13 Partial Pass, 5 Not Run, 0 Fail. Các bước dưới đây gồm cả phần thủ công còn lại.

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

Chạy các bộ ngoại tuyến bằng `python Tests/verify_artifacts.py`, `python Tests/verify_demo.py`, `python Tests/verify_audit.py`, `python Tests/verify_verified.py` và `python Tests/verify_submission.py`. Các bộ này độc lập với Windows.
