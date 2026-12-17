# Vận hành

## Phạm vi kiểm thử nghiệp vụ

W07–W15 có bằng chứng ở tầng BUS/SQL và XML trong phạm vi từng ca; tra ma trận để xác định các bước cần quan sát trên WinForms. Xem [ma trận W01–W22](../Evidence/Windows/MaTran_Windows.csv).

## Chọn dữ liệu khi mở ứng dụng

Dùng profile trình diễn cho các thao tác trong buổi bảo vệ. Hai tài khoản Quản trị trình diễn (Admin) và Nhân viên trình diễn (Staff) thuộc bộ trình diễn. Profile vận hành dùng dữ liệu do người phụ trách nhập hoặc chuyển giao có phép. Thông tin công khai về Dương Gia HX dùng để tham khảo và xác nhận khi thiết lập.

Kiểm tra nhãn profile trước khi đặt sân, thanh toán, xuất XML hoặc sao lưu. Các bước vận hành dưới đây áp dụng theo quyền của tài khoản đang đăng nhập.

## Khai báo và nhập

Admin xác nhận thông tin cơ sở, giờ từng thứ hoặc ngoại lệ ngày, mã sân và giá cơ bản. Giá theo khung có mã riêng, áp dụng cho một sân, một thứ cụ thể hoặc mọi thứ, và khoảng hiệu lực tính cả hai ngày biên. Các dòng hiệu lực chồng lấn bị từ chối. Khoảng chưa có bảng giá dùng giá cơ bản do người dùng lưu.

Lấy mẫu trống trong **Nhập dữ liệu → Mẫu trống**. Excel XLSX đọc trang đầu, dùng tiêu đề cột ở dòng 1. Sao chép giá trị thay cho công thức, dùng dạng **Text** cho mã, số điện thoại và ngày giờ. CSV là UTF-8 cách dấu phẩy. XML dùng gốc DanhSach và schema tương ứng. Ngày dùng yyyy-MM-dd, giờ HH:mm, ngày giờ yyyy-MM-ddTHH:mm:ss, số nguyên VND không có dấu nhóm. Boolean true/false.

Nhập lần lượt sân, khách, nhân viên, giá, lịch, hóa đơn. Chọn tệp, xem trước, ánh xạ cột, nhập mã đối soát nội bộ, xác nhận nguồn. XSD chạy trước ghi; khóa chính, FK, mâu thuẫn giá và trùng lịch được kiểm tra khi ghi trong giao dịch. Lô lỗi được rollback. Mẫu hướng dẫn đi kèm không chứa dòng dữ liệu.

Lịch lịch sử phải có mã người thực hiện đã được khai báo. Phiếu lịch sử HoanThanh được đưa vào trạng thái đã kết thúc chờ chứng từ. Khi nhập hóa đơn hợp pháp tương ứng, phần mềm lưu tổng tiền từ chứng từ và chuyển phiếu sang HoanThanh. Đối soát nghiệp vụ trước khi nhập; ứng dụng không tự tính hay phát hành các hóa đơn lịch sử.

## Đặt và thanh toán

Lễ tân chọn khách, sân, ngày và giờ, xem dự tính, rồi lưu. Giờ hoạt động và bước lấy từ cơ sở. Bảng giá được cắt theo biên mỗi đoạn, lưu chi tiết trên phiếu. Nếu đổi sân/giờ dùng bảng giá tại lần đổi, còn sửa thông tin khách giữ giá cũ. Đặt liền kề hợp lệ. Chế độ LenBuoc kéo cuối phiếu lên mốc tiếp theo và kiểm tra lại trùng lịch; TheoPhut giữ số phút đã chọn.

Chọn nhận sân, xác nhận kết thúc, vào **Hóa đơn** rồi xác nhận thu tiền. HTML hóa đơn là chứng từ quản lý nội bộ. Dashboard lấy SQL nên có số 0 và trạng thái rỗng khi chưa có nghiệp vụ. Tỷ lệ đặt dùng số phút có lịch hợp lệ trên tổng phút khả dụng của sân đang hoạt động trong ngày. Sân và giờ phổ biến xét phiếu hoàn thành.

## XML

Màn hình **Quản lý XML** cho phép lấy dữ liệu SQL, kiểm tra XSD, lọc XPath và xuất HTML. Ba danh mục hỗ trợ sửa, thêm và xóa phần tử rồi đồng bộ có đối chiếu bản SQL ban đầu. Bảng giá và hồ sơ cơ sở được xuất qua XML, còn ghi giá/hồ sơ qua màn hình quản trị hoặc nhập bảng giá có kiểm tra. Không chia sẻ tệp nghiệp vụ chứa thông tin khách hàng bên ngoài phạm vi được phép.

## Khởi động và chuyển máy với bản Portable

F5 hoặc EXE mở màn hình tự kết nối và kiểm tra database. Đăng nhập bằng tài khoản đang có hoặc kích hoạt Admin để dùng với catalog mới. Sau kích hoạt, mở **Vận hành → Thông tin cơ sở**, rồi khai báo sân, giờ và giá đã xác nhận. Xem [cách chuyển gói XML và sao lưu](ChuyenDoiDuLieu.md).

## Màn hình Premium

- **Tổng quan** có KPI, các biểu đồ đổi bằng hộp chọn và thẻ sân mở phiếu hoặc đặt sân.
- **Lịch sử dụng sân** có nút đổi ngày, lọc sân hoặc trạng thái. Rê chuột lên phiếu để xem giờ và giá. Đường đỏ đánh dấu giờ hiện tại theo đồng hồ Windows.
- **Đặt sân** tìm khách bằng tên, mã hoặc điện thoại, kiểm tra các sân trống và mở giá từng đoạn. **Hóa đơn** hỗ trợ kết thúc sử dụng, kiểm tra chi tiết giá, xác nhận thanh toán, xuất XML và mở HTML để in.
- **Quản lý XML** giữ quy trình lấy SQL, chỉnh sửa nháp, kiểm tra XSD, XPath, xuất HTML và đồng bộ. Tab Nhật ký đọc các thao tác nhập hoặc đồng bộ.

## Quy tắc và báo cáo trong Verified

- Nhận sân theo giờ SQL trong khoảng từ đầu phiếu đến trước giờ kết thúc. Nếu đến sớm, có thể dời lịch nếu sân trống; nếu quá hạn, đối soát rồi hủy hoặc tạo phiếu mới.
- Timeline hiển thị khung cuối lẻ và đánh dấu khi có nhiều phiếu trong một ô. Nút mở ô cho chọn phiếu.
- Nút **HTML danh sách** dùng bộ lọc hiện hành và hiển thị tên thay mã khi có dữ liệu. Chứng từ lịch sử thiếu đoạn giá giữ số tiền đã xác nhận từ nguồn.

## Thao tác trong bản Submission

Khi mở lại phiếu sau khi đã lọc khách, màn hình khôi phục đúng khách và sân của phiếu trước khi cho sửa. Sau khi nhập một lô, tệp báo cáo văn bản là tùy chọn. Nếu đường dẫn không ghi được, ứng dụng thông báo riêng và giữ trạng thái lô đã ghi SQL.
