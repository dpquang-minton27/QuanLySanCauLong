# Nghiệm thu cài đặt và chuyển máy

Tài liệu mô tả giai đoạn trước. Kết quả nghiệm thu hiện hành của LocalDBFix ở lượt `20261204-193105-0926f01d` nằm trong [ma trận W01–W22](../Evidence/Windows/MaTran_Windows.csv).

Các mã dưới đây giữ cùng ý nghĩa với [ma trận W01–W22](../Documents/BAO_CAO_KIEM_DINH_CUOI.md). Xem [lệnh và bằng chứng cần lưu](HuongDanWindows.md).

| Mã | Thao tác |
| --- | --- |
| W01 | Build Debug, ghi mã trả về, log và các tài nguyên được kiểm tra. |
| W02 | Build Release và chạy EXE ngoài IDE. Lưu log build và ảnh EXE đã chạy. |
| W03 | Tạo schema của catalog thử. Đối chiếu 14 bảng cùng các CHECK cấp bảng; thử giá hoặc ngày bị đảo ngược. |
| W04 | Tự nạp dữ liệu trình diễn, ghi số dòng rồi chạy lại. Số dòng phải giữ nguyên. |
| W15 | Xuất/nhập gói mã hóa, thử mật khẩu sai, đảm bảo đích có dữ liệu giữ nguyên. |
| W18 | Chạy hai profile. Đối chiếu catalog, dữ liệu, tài khoản, XML/HTML và bảo vệ chống nhập nhầm loại. |
| W19 | Thử kết nối named instance, thiếu quyền, runtime thiếu hoặc schema dở dang trên môi trường thử. Kiểm tra chạy lại và thông báo. |
| W20 | Khôi phục thành catalog tên mới, thử hai lượt trùng tên và chọn sai profile. Số dòng catalog gốc phải giữ nguyên. |
| W21 | Đổi thư mục, ổ đĩa, tài khoản Windows và máy. Xác nhận F5/EXE tìm tài nguyên tương đối, không dùng nguồn của máy trước. |
