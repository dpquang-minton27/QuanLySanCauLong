# Nghiệm thu nghiệp vụ và WinForms

Tài liệu mô tả giai đoạn trước. Kết quả nghiệm thu hiện hành của LocalDBFix ở lượt `20261204-193105-0926f01d` nằm trong [ma trận W01–W22](../Evidence/Windows/MaTran_Windows.csv).

Các mã dưới đây giữ cùng ý nghĩa với [ma trận W01–W22](../Documents/BAO_CAO_KIEM_DINH_CUOI.md). Xem [lệnh và bằng chứng cần lưu](HuongDanWindows.md).

| Mã | Thao tác |
| --- | --- |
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
| W16 | Đổi ngày, lọc sân/trạng thái, thử khung cuối lẻ, ô có nhiều phiếu và máy khách lệch giờ SQL. |
| W17 | Mở các màn hình ở 1366×768, 1600×900, 1920×1080, 2560×1440 và DPI 100%, 125%, 150%. Kiểm font, cột, nút, cuộn và trạng thái rỗng. |
| W22 | Đo mở Dashboard, Timeline, tìm hóa đơn một dòng và hàng nghìn dòng, xử lý XML lớn. Ghi thời gian và cỡ dữ liệu. |
