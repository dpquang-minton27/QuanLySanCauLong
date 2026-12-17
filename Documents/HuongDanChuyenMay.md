# Chuyển máy và tách profile

## Phân biệt chuyển gói và chuyển máy

W15 xác nhận chuyển gói giữa các catalog thử. W21 vẫn để Not Run cho chuyển thư mục, tài khoản hoặc máy với bản đã build. Xem [ma trận W01–W22](../Evidence/Windows/MaTran_Windows.csv).

## Dấu vết nghiệm thu trên máy đích

Mở Solution đã giải nén trên máy đích, chạy F5 hoặc build Release và mở EXE ngoài IDE. Ghi bản Windows, phiên bản SQL, cấu hình đã chọn và kết quả W21. Dùng riêng [quy trình thử Windows](../Tests/HuongDanWindows.md) trên máy đích để lưu log theo đúng mã bản.

LocalDB tạo tệp vật lý cho mỗi catalog mới ngoài thư mục mã nguồn. Dùng gói chuyển dữ liệu hoặc sao lưu SQL trong các bước dưới đây để di chuyển dữ liệu; giữ nguyên tệp của catalog đang hoạt động.

## Khởi tạo một bộ trình diễn mới

Chép cả Solution sang Windows có thành phần cần thiết, mở Solution và nhấn F5. Bộ XML đi kèm được gắn ngày theo đồng hồ SQL tại lần cài. Dữ liệu đã nhập trên máy cũ nằm trong cơ sở dữ liệu của máy cũ.

## Chuyển bộ dữ liệu đã chỉnh sửa

- Gói mã hóa `.qlsc` từ **Cơ sở và bảng giá → Xuất gói XML** giữ danh mục, lịch, chi tiết giá và chứng từ. Gói mang dấu profile trình diễn nếu xuất từ môi trường trình diễn. Profile vận hành chỉ nhận gói thuộc nhóm vận hành.
- Với vận hành, chọn đúng profile, dùng hộp nhập gói ở màn hình kích hoạt trước khi tạo Admin. Với trình diễn, khởi động lần đầu bằng `Start.cmd --nhap-trinh-dien` sau khi build, nhấn nhập gói mã hóa rồi kích hoạt Admin. Chế độ này yêu cầu đích còn trống. Nếu bản trình diễn mặc định đã nạp xong, dùng SQL instance riêng với catalog mới.
- Dùng SQL Backup khi cần giữ tài khoản và nhật ký. Chọn một catalog đích chưa tồn tại và máy chủ có phiên bản SQL tương thích. Với trình diễn cần khôi phục thành `QLSanCauLong_TrinhDien` trên máy chủ đích trước khi khởi động bình thường. Với vận hành dùng `QLSanCauLong_VanHanh` hoặc chọn catalog bản sao riêng qua **Kết nối SQL**. Kiểm tra quyền Windows Authentication sau khôi phục.

Xem [sao lưu, migration và đối chiếu](ChuyenDoiDuLieu.md).

## Catalog đã sao lưu với tên riêng

Chọn profile đúng và mở **Kết nối SQL**. Catalog demo tên khác phải tồn tại sẵn, có dấu nguồn ghi khi khởi tạo hoặc nhập gói chuyển máy. Catalog đã mang dấu trình diễn bị từ chối ở profile vận hành. Kiểm tra đối chiếu tài khoản sau khôi phục; chương trình giữ nguyên tên trên bản sao demo có tên riêng.

## Xác minh bản chạy trên máy mới

Chạy `KiemThuTuDong.cmd` để build và lấy log. Kiểm tra tiếp W15 (gói chuyển máy), W18 (hai profile), W20 (khôi phục) và W21 (chạy trên máy khác). TestResults không phải bản sao dữ liệu.
