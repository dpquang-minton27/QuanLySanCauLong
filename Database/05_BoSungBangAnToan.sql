SET XACT_ABORT ON;
BEGIN TRANSACTION;
-- Chỉ hoàn tất migration gián đoạn trên catalog chưa có hồ sơ hoặc giao dịch.
IF EXISTS(SELECT 1 FROM dbo.DatSan) OR EXISTS(SELECT 1 FROM dbo.HoaDon)
 THROW 51003,N'Catalog đã có giao dịch và thiếu bảng migration. Hãy phục hồi trên bản sao để bảo toàn lịch sử.',1;
IF OBJECT_ID(N'dbo.ThongTinCoSo',N'U') IS NOT NULL
 EXEC sys.sp_executesql N'IF EXISTS(SELECT 1 FROM dbo.ThongTinCoSo)
   THROW 51003,N''Đã có hồ sơ vận hành nhưng thiếu bảng. Hãy kiểm tra bản sao lưu.'',1;';
IF OBJECT_ID(N'dbo.ThongTinCoSo',N'U') IS NULL
BEGIN
CREATE TABLE dbo.ThongTinCoSo(
 Id int PRIMARY KEY CHECK(Id=1), Ten nvarchar(150) NOT NULL, DiaChi nvarchar(250) NOT NULL,
 DienThoai nvarchar(30) NOT NULL, Email nvarchar(150) NOT NULL, Logo varbinary(max) NULL,
 BuocPhut int NOT NULL CHECK(BuocPhut BETWEEN 5 AND 120 AND 1440%BuocPhut=0),
 LamTron varchar(15) NOT NULL CHECK(LamTron IN ('TheoPhut','LenBuoc')),
 TieuDeHoaDon nvarchar(100) NOT NULL, TienTe char(3) NOT NULL DEFAULT 'VND' CHECK(TienTe='VND')
);
END;
IF OBJECT_ID(N'dbo.KhungGioHoatDong',N'U') IS NULL
BEGIN
CREATE TABLE dbo.KhungGioHoatDong(
 Id int IDENTITY PRIMARY KEY, Thu tinyint NULL CHECK(Thu BETWEEN 0 AND 6), Ngay date NULL,
 Mo time(0) NOT NULL, Dong time(0) NOT NULL, Nghi bit NOT NULL,
 CHECK((Thu IS NULL AND Ngay IS NOT NULL) OR (Thu IS NOT NULL AND Ngay IS NULL)),
 CHECK(Nghi=1 OR Mo<Dong)
);
CREATE UNIQUE INDEX UX_Gio_Thu ON dbo.KhungGioHoatDong(Thu) WHERE Thu IS NOT NULL;
CREATE UNIQUE INDEX UX_Gio_Ngay ON dbo.KhungGioHoatDong(Ngay) WHERE Ngay IS NOT NULL;
END;
IF OBJECT_ID(N'dbo.BangGiaSan',N'U') IS NULL
BEGIN
CREATE TABLE dbo.BangGiaSan(
 MaGia varchar(20) PRIMARY KEY, MaSan varchar(10) NOT NULL REFERENCES dbo.SanCauLong(MaSan),
 Thu tinyint NULL CHECK(Thu BETWEEN 0 AND 6),
 TuGio time(0) NOT NULL, DenGio time(0) NOT NULL,
 DonGia decimal(18,0) NOT NULL CHECK(DonGia BETWEEN 1 AND 1000000000),
 HieuLucTu date NOT NULL, HieuLucDen date NULL,
 ApDung bit NOT NULL,
 CONSTRAINT CK_BangGiaSan_KhungGio CHECK (TuGio < DenGio),
 CONSTRAINT CK_BangGiaSan_HieuLuc CHECK (HieuLucDen IS NULL OR HieuLucDen >= HieuLucTu)
);
CREATE INDEX IX_BangGia_San ON dbo.BangGiaSan(MaSan,ApDung,Thu,HieuLucTu);
END;
IF OBJECT_ID(N'dbo.ChiTietGiaDatSan',N'U') IS NULL
BEGIN
CREATE TABLE dbo.ChiTietGiaDatSan(
 MaDatSan varchar(10) NOT NULL REFERENCES dbo.DatSan(MaDatSan),
 BatDau datetime2(0) NOT NULL, KetThuc datetime2(0) NOT NULL,
 DonGia decimal(18,0) NOT NULL, MaGia varchar(20) NULL,
 PRIMARY KEY(MaDatSan,BatDau),
 CONSTRAINT CK_ChiTietGiaDatSan_KhungGio CHECK (BatDau < KetThuc)
);
END;
IF OBJECT_ID(N'dbo.NguonDuLieu',N'U') IS NULL
BEGIN
CREATE TABLE dbo.NguonDuLieu(
 Id bigint IDENTITY PRIMARY KEY, Loai nvarchar(30) NOT NULL, ThamChieu nvarchar(250) NOT NULL,
 TrangThai nvarchar(40) NOT NULL, TaoLuc datetime2(0) NOT NULL DEFAULT SYSDATETIME()
);
END;
IF OBJECT_ID(N'dbo.NhatKyHeThong',N'U') IS NULL
BEGIN
CREATE TABLE dbo.NhatKyHeThong(
 Id bigint IDENTITY PRIMARY KEY, HanhDong nvarchar(60) NOT NULL, DoiTuong nvarchar(80) NOT NULL,
 TaiKhoan varchar(50) NULL, TaoLuc datetime2(0) NOT NULL DEFAULT SYSDATETIME()
);
END;
IF COL_LENGTH(N'dbo.DatSan',N'KetThucSuDung') IS NULL ALTER TABLE dbo.DatSan ADD KetThucSuDung datetime2(0) NULL;
COMMIT;
GO
