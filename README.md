# Quản lý sân cầu lông ứng dụng công nghệ XML

Đồ án Nhóm 08, học phần Công nghệ XML (126CNX03). Ứng dụng C# WinForms trên .NET Framework 4.8 dùng SQL Server, XML, XSD, XPath và XSLT.

## Cài đặt và chạy trên Windows

1. Cài Visual Studio với workload **.NET desktop development**, .NET Framework 4.8 Developer Pack và SQL Server Express LocalDB hoặc SQL Server dùng Windows Authentication. [Setup/README.md](Setup/README.md) mô tả bước kiểm tra môi trường.
2. Giải nén ZIP vào thư mục có quyền ghi. Mở `QuanLySanCauLong.sln`, chọn **Build Solution** và nhấn **F5**. Có thể chạy `Start.cmd` sau khi build.
3. Chọn hoặc xác nhận kết nối dành riêng cho dữ liệu trình diễn. Tên catalog mặc định là `QLSanCauLong_TrinhDien`. Lần đầu trên catalog mới, đặt và xác nhận hai mật khẩu riêng biệt, mỗi mật khẩu từ 12 đến 128 ký tự. Giữ chúng trong trình quản lý mật khẩu của bạn.
4. Đăng nhập `duongphuocquang` với vai trò Admin hoặc `truongngocquy` với vai trò Staff. Ba tài khoản phụ khi tạo mới ở trạng thái khóa. Mật khẩu được băm PBKDF2-SHA256 với salt riêng và 600.000 vòng. Catalog đã sử dụng tiếp tục dùng mật khẩu đang có. Tên demo cũ có thể được nâng cấp nếu mã nhân viên, vai trò, hồ sơ gốc và định dạng hash còn khớp. Tài khoản bị khóa, hồ sơ đã sửa hoặc tên bị trùng được giữ nguyên.
5. Để dùng profile vận hành, chọn **Chuyển sang vận hành** hoặc `Start.cmd --van-hanh`. Chỉ kích hoạt Admin đầu tiên trên catalog vận hành mới và chỉ nhập dữ liệu đã được phép sử dụng. Giữ nguyên MDF/LDF của catalog hiện có.

## Trình diễn XML

- Mở **Quản lý XML**, chọn danh mục sân và lấy XML từ SQL.
- Kiểm tra hợp lệ bằng XSD. Dùng bản nháp XML riêng để thử giá âm và khôi phục bản hợp lệ trước bước đồng bộ.
- Chạy XPath `/DanhSachSanCauLong/SanCauLong[DonGia >= 60000]` và xem đầu ra HTML được kết xuất bằng XSLT.
- Chỉ đồng bộ và thử sao lưu/khôi phục trong catalog trình diễn hoặc bản sao riêng. Luôn đối chiếu bản ghi sau khi đồng bộ.

[Cài đặt](Documents/HuongDanCaiDat.md) · [Sử dụng](Documents/HuongDanSuDung.md) · [Chuyển máy](Documents/HuongDanChuyenMay.md)

## Kiểm thử

Chạy `KiemThuTuDong.cmd` từ thư mục gốc để build Debug, Release và kiểm tra tích hợp trên LocalDB thử nghiệm. Kết quả ghi tại `TestResults/`. Các bài kiểm phụ thuộc tài liệu nội bộ hoặc ảnh minh chứng cần hồ sơ gốc. Ứng dụng và bộ demo XML đi kèm đủ để build và chạy riêng.

Hồ sơ gốc ghi nhận 146 lượt kiểm thử tự động. E02 đã được xử lý. E01 còn mở, W21 và W22 chưa được nghiệm thu.
