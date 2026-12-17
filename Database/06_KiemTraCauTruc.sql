-- Kiểm tra contract vật lý của schema vận hành, không ghi dữ liệu.
DECLARE @coreOnly bit = 0;
DECLARE @core table(T sysname);
INSERT @core VALUES(N'SanCauLong'),(N'KhachHang'),(N'NhanVien'),(N'TaiKhoan'),(N'DatSan'),(N'HoaDon');
DECLARE @columns table (T sysname,C sysname,Ty sysname,L int,P int,S int,N bit);
INSERT @columns VALUES
 (N'SanCauLong', N'MaSan', N'varchar', 10, -1, -1, 0),
 (N'SanCauLong', N'TenSan', N'nvarchar', 200, -1, -1, 0),
 (N'SanCauLong', N'DonGia', N'decimal', -2, 18, 0, 0),
 (N'SanCauLong', N'TrangThai', N'nvarchar', 60, -1, -1, 0),
 (N'KhachHang', N'MaKH', N'varchar', 10, -1, -1, 0),
 (N'KhachHang', N'HoTen', N'nvarchar', 200, -1, -1, 0),
 (N'KhachHang', N'SoDienThoai', N'varchar', 15, -1, -1, 0),
 (N'KhachHang', N'DiaChi', N'nvarchar', 400, -1, -1, 0),
 (N'NhanVien', N'MaNV', N'varchar', 10, -1, -1, 0),
 (N'NhanVien', N'HoTen', N'nvarchar', 200, -1, -1, 0),
 (N'NhanVien', N'SoDienThoai', N'varchar', 15, -1, -1, 0),
 (N'NhanVien', N'ChucVu', N'nvarchar', 100, -1, -1, 0),
 (N'TaiKhoan', N'TenDangNhap', N'varchar', 50, -1, -1, 0),
 (N'TaiKhoan', N'MatKhauHash', N'varchar', 255, -1, -1, 0),
 (N'TaiKhoan', N'MaNV', N'varchar', 10, -1, -1, 0),
 (N'TaiKhoan', N'QuyenHan', N'varchar', 20, -1, -1, 0),
 (N'TaiKhoan', N'TrangThai', N'bit', -2, -1, -1, 0),
 (N'DatSan', N'MaDatSan', N'varchar', 10, -1, -1, 0),
 (N'DatSan', N'MaSan', N'varchar', 10, -1, -1, 0),
 (N'DatSan', N'MaKH', N'varchar', 10, -1, -1, 0),
 (N'DatSan', N'MaNV', N'varchar', 10, -1, -1, 0),
 (N'DatSan', N'ThoiGianBatDau', N'datetime2', -2, -1, 0, 0),
 (N'DatSan', N'ThoiGianKetThuc', N'datetime2', -2, -1, 0, 0),
 (N'DatSan', N'DonGiaApDung', N'decimal', -2, 18, 0, 0),
 (N'DatSan', N'TrangThai', N'nvarchar', 60, -1, -1, 0),
 (N'HoaDon', N'MaHD', N'varchar', 10, -1, -1, 0),
 (N'HoaDon', N'MaDatSan', N'varchar', 10, -1, -1, 0),
 (N'HoaDon', N'NgayThanhToan', N'datetime2', -2, -1, 0, 0),
 (N'HoaDon', N'TongTien', N'decimal', -2, 18, 0, 0),
 (N'ThongTinCoSo', N'Id', N'int', -2, -1, -1, 0),
 (N'ThongTinCoSo', N'Ten', N'nvarchar', 300, -1, -1, 0),
 (N'ThongTinCoSo', N'DiaChi', N'nvarchar', 500, -1, -1, 0),
 (N'ThongTinCoSo', N'DienThoai', N'nvarchar', 60, -1, -1, 0),
 (N'ThongTinCoSo', N'Email', N'nvarchar', 300, -1, -1, 0),
 (N'ThongTinCoSo', N'Logo', N'varbinary', -1, -1, -1, 1),
 (N'ThongTinCoSo', N'BuocPhut', N'int', -2, -1, -1, 0),
 (N'ThongTinCoSo', N'LamTron', N'varchar', 15, -1, -1, 0),
 (N'ThongTinCoSo', N'TieuDeHoaDon', N'nvarchar', 200, -1, -1, 0),
 (N'ThongTinCoSo', N'TienTe', N'char', 3, -1, -1, 0),
 (N'KhungGioHoatDong', N'Id', N'int', -2, -1, -1, 0),
 (N'KhungGioHoatDong', N'Thu', N'tinyint', -2, -1, -1, 1),
 (N'KhungGioHoatDong', N'Ngay', N'date', -2, -1, -1, 1),
 (N'KhungGioHoatDong', N'Mo', N'time', -2, -1, 0, 0),
 (N'KhungGioHoatDong', N'Dong', N'time', -2, -1, 0, 0),
 (N'KhungGioHoatDong', N'Nghi', N'bit', -2, -1, -1, 0),
 (N'BangGiaSan', N'MaGia', N'varchar', 20, -1, -1, 0),
 (N'BangGiaSan', N'MaSan', N'varchar', 10, -1, -1, 0),
 (N'BangGiaSan', N'Thu', N'tinyint', -2, -1, -1, 1),
 (N'BangGiaSan', N'TuGio', N'time', -2, -1, 0, 0),
 (N'BangGiaSan', N'DenGio', N'time', -2, -1, 0, 0),
 (N'BangGiaSan', N'DonGia', N'decimal', -2, 18, 0, 0),
 (N'BangGiaSan', N'HieuLucTu', N'date', -2, -1, -1, 0),
 (N'BangGiaSan', N'HieuLucDen', N'date', -2, -1, -1, 1),
 (N'BangGiaSan', N'ApDung', N'bit', -2, -1, -1, 0),
 (N'ChiTietGiaDatSan', N'MaDatSan', N'varchar', 10, -1, -1, 0),
 (N'ChiTietGiaDatSan', N'BatDau', N'datetime2', -2, -1, 0, 0),
 (N'ChiTietGiaDatSan', N'KetThuc', N'datetime2', -2, -1, 0, 0),
 (N'ChiTietGiaDatSan', N'DonGia', N'decimal', -2, 18, 0, 0),
 (N'ChiTietGiaDatSan', N'MaGia', N'varchar', 20, -1, -1, 1),
 (N'NguonDuLieu', N'Id', N'bigint', -2, -1, -1, 0),
 (N'NguonDuLieu', N'Loai', N'nvarchar', 60, -1, -1, 0),
 (N'NguonDuLieu', N'ThamChieu', N'nvarchar', 500, -1, -1, 0),
 (N'NguonDuLieu', N'TrangThai', N'nvarchar', 80, -1, -1, 0),
 (N'NguonDuLieu', N'TaoLuc', N'datetime2', -2, -1, 0, 0),
 (N'NhatKyHeThong', N'Id', N'bigint', -2, -1, -1, 0),
 (N'NhatKyHeThong', N'HanhDong', N'nvarchar', 120, -1, -1, 0),
 (N'NhatKyHeThong', N'DoiTuong', N'nvarchar', 160, -1, -1, 0),
 (N'NhatKyHeThong', N'TaiKhoan', N'varchar', 50, -1, -1, 1),
 (N'NhatKyHeThong', N'TaoLuc', N'datetime2', -2, -1, 0, 0),
 (N'DatSan', N'KetThucSuDung', N'datetime2', -2, -1, 0, 1);
IF EXISTS (
 SELECT 1 FROM @columns e
 WHERE (@coreOnly=0 OR (e.T IN (SELECT T FROM @core) AND e.C<>N'KetThucSuDung'))
   AND NOT EXISTS(SELECT 1 FROM sys.columns c WHERE c.object_id=OBJECT_ID(N'dbo.'+e.T,N'U')
   AND c.name=e.C AND TYPE_NAME(c.system_type_id)=e.Ty AND c.is_nullable=e.N
   AND (e.L=-2 OR c.max_length=e.L) AND (e.P=-1 OR c.precision=e.P) AND (e.S=-1 OR c.scale=e.S)))
 THROW 51003,N'Schema không khớp: thiếu bảng, thiếu cột hoặc sai kiểu/NULL. Hãy đối chiếu bản sao lưu.',1;

DECLARE @pk table (T sysname,C sysname,N int);
INSERT @pk VALUES
 (N'SanCauLong', N'MaSan', 1),
 (N'KhachHang', N'MaKH', 1),
 (N'NhanVien', N'MaNV', 1),
 (N'TaiKhoan', N'TenDangNhap', 1),
 (N'DatSan', N'MaDatSan', 1),
 (N'HoaDon', N'MaHD', 1),
 (N'ThongTinCoSo', N'Id', 1),
 (N'KhungGioHoatDong', N'Id', 1),
 (N'BangGiaSan', N'MaGia', 1),
 (N'ChiTietGiaDatSan', N'MaDatSan', 1),
 (N'ChiTietGiaDatSan', N'BatDau', 2),
 (N'NguonDuLieu', N'Id', 1),
 (N'NhatKyHeThong', N'Id', 1);
IF EXISTS (
 SELECT 1 FROM @pk e WHERE (@coreOnly=0 OR e.T IN (SELECT T FROM @core)) AND NOT EXISTS(
  SELECT 1 FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
  JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
  WHERE i.object_id=OBJECT_ID(N'dbo.'+e.T) AND i.is_primary_key=1 AND i.is_disabled=0 AND c.name=e.C
    AND ic.key_ordinal=e.N AND (SELECT COUNT(*) FROM sys.index_columns z
      WHERE z.object_id=i.object_id AND z.index_id=i.index_id AND z.key_ordinal>0)=(SELECT COUNT(*) FROM @pk p WHERE p.T=e.T)))
 THROW 51003,N'Schema thiếu khóa chính bắt buộc.',1;

DECLARE @fk table (T sysname,C sysname,RT sysname,RC sysname);
INSERT @fk VALUES
 (N'TaiKhoan', N'MaNV', N'NhanVien', N'MaNV'),
 (N'DatSan', N'MaSan', N'SanCauLong', N'MaSan'),
 (N'DatSan', N'MaKH', N'KhachHang', N'MaKH'),
 (N'DatSan', N'MaNV', N'NhanVien', N'MaNV'),
 (N'HoaDon', N'MaDatSan', N'DatSan', N'MaDatSan'),
 (N'BangGiaSan', N'MaSan', N'SanCauLong', N'MaSan'),
 (N'ChiTietGiaDatSan', N'MaDatSan', N'DatSan', N'MaDatSan');
IF EXISTS (
 SELECT 1 FROM @fk e WHERE (@coreOnly=0 OR e.T IN (SELECT T FROM @core)) AND NOT EXISTS(
  SELECT 1 FROM sys.foreign_keys k JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=k.object_id
  WHERE k.parent_object_id=OBJECT_ID(N'dbo.'+e.T) AND k.referenced_object_id=OBJECT_ID(N'dbo.'+e.RT)
   AND COL_NAME(fc.parent_object_id,fc.parent_column_id)=e.C
   AND COL_NAME(fc.referenced_object_id,fc.referenced_column_id)=e.RC
   AND k.is_disabled=0 AND k.is_not_trusted=0))
 THROW 51003,N'Schema thiếu khóa ngoại hoạt động.',1;

DECLARE @checks table(T sysname,N int);
INSERT @checks VALUES
 (N'SanCauLong', 2),
 (N'KhachHang', 1),
 (N'NhanVien', 1),
 (N'TaiKhoan', 1),
 (N'DatSan', 3),
 (N'HoaDon', 1),
 (N'ThongTinCoSo', 4),
 (N'KhungGioHoatDong', 3),
 (N'BangGiaSan', 4),
 (N'ChiTietGiaDatSan', 1);
IF EXISTS (
 SELECT 1 FROM @checks e WHERE (@coreOnly=0 OR e.T IN (SELECT T FROM @core)) AND (SELECT COUNT(*) FROM sys.check_constraints c
  WHERE c.parent_object_id=OBJECT_ID(N'dbo.'+e.T) AND c.is_disabled=0 AND c.is_not_trusted=0)<e.N)
 THROW 51003,N'Schema thiếu ràng buộc CHECK hoạt động.',1;

DECLARE @unique table(T sysname,C sysname,F bit);
INSERT @unique VALUES(N'TaiKhoan',N'MaNV',0),(N'HoaDon',N'MaDatSan',0),
 (N'KhungGioHoatDong',N'Thu',1),(N'KhungGioHoatDong',N'Ngay',1);
IF EXISTS (
 SELECT 1 FROM @unique e WHERE (@coreOnly=0 OR e.T IN (SELECT T FROM @core)) AND NOT EXISTS(
  SELECT 1 FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
  WHERE i.object_id=OBJECT_ID(N'dbo.'+e.T) AND i.is_unique=1 AND i.is_disabled=0 AND i.has_filter=e.F
   AND COL_NAME(ic.object_id,ic.column_id)=e.C AND ic.key_ordinal=1
   AND NOT EXISTS(SELECT 1 FROM sys.index_columns z WHERE z.object_id=i.object_id AND z.index_id=i.index_id AND z.key_ordinal>1)))
 THROW 51003,N'Schema thiếu ràng buộc duy nhất cần thiết.',1;
IF OBJECT_ID(N'dbo.SeqDatSan',N'SO') IS NULL OR OBJECT_ID(N'dbo.SeqHoaDon',N'SO') IS NULL
 THROW 51003,N'Schema thiếu bộ cấp mã phiếu hoặc mã hóa đơn.',1;
GO
