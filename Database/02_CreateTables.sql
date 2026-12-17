USE QLSanCauLong_VanHanh;
GO
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.SanCauLong',N'U') IS NOT NULL RETURN;
BEGIN TRANSACTION;

CREATE TABLE dbo.SanCauLong (
    MaSan varchar(10) NOT NULL CONSTRAINT PK_San PRIMARY KEY,
    TenSan nvarchar(100) NOT NULL,
    DonGia decimal(18,0) NOT NULL CONSTRAINT CK_San_Gia CHECK (DonGia BETWEEN 1 AND 1000000000),
    TrangThai nvarchar(30) NOT NULL CONSTRAINT DF_San_TrangThai DEFAULT N'HoatDong'
        CONSTRAINT CK_San_TrangThai CHECK (TrangThai COLLATE Latin1_General_100_BIN2 IN (N'HoatDong',N'BaoTri'))
);

CREATE TABLE dbo.KhachHang (
    MaKH varchar(10) NOT NULL CONSTRAINT PK_Khach PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
    SoDienThoai varchar(15) NOT NULL CONSTRAINT CK_Khach_Phone CHECK (
        LEN(SoDienThoai) BETWEEN 10 AND 11 AND SoDienThoai LIKE '0%' AND SoDienThoai NOT LIKE '%[^0-9]%'),
    DiaChi nvarchar(200) NOT NULL CONSTRAINT DF_Khach_DiaChi DEFAULT N''
);

CREATE TABLE dbo.NhanVien (
    MaNV varchar(10) NOT NULL CONSTRAINT PK_NhanVien PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
    SoDienThoai varchar(15) NOT NULL CONSTRAINT CK_NV_Phone CHECK (
        LEN(SoDienThoai) BETWEEN 10 AND 11 AND SoDienThoai LIKE '0%' AND SoDienThoai NOT LIKE '%[^0-9]%'),
    ChucVu nvarchar(50) NOT NULL
);

CREATE TABLE dbo.TaiKhoan (
    TenDangNhap varchar(50) NOT NULL CONSTRAINT PK_TaiKhoan PRIMARY KEY,
    MatKhauHash varchar(255) NOT NULL,
    MaNV varchar(10) NOT NULL CONSTRAINT FK_TaiKhoan_NV REFERENCES dbo.NhanVien(MaNV)
        CONSTRAINT UQ_TaiKhoan_NV UNIQUE,
    QuyenHan varchar(20) NOT NULL CONSTRAINT CK_TaiKhoan_Quyen CHECK (QuyenHan COLLATE Latin1_General_100_BIN2 IN ('Admin','Staff')),
    TrangThai bit NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT 1
);

CREATE TABLE dbo.DatSan (
    MaDatSan varchar(10) NOT NULL CONSTRAINT PK_DatSan PRIMARY KEY,
    MaSan varchar(10) NOT NULL CONSTRAINT FK_DatSan_San REFERENCES dbo.SanCauLong(MaSan),
    MaKH varchar(10) NOT NULL CONSTRAINT FK_DatSan_Khach REFERENCES dbo.KhachHang(MaKH),
    MaNV varchar(10) NOT NULL CONSTRAINT FK_DatSan_NV REFERENCES dbo.NhanVien(MaNV),
    ThoiGianBatDau datetime2(0) NOT NULL,
    ThoiGianKetThuc datetime2(0) NOT NULL,
    DonGiaApDung decimal(18,0) NOT NULL CONSTRAINT CK_DatSan_Gia CHECK (DonGiaApDung BETWEEN 1 AND 1000000000),
    TrangThai nvarchar(30) NOT NULL CONSTRAINT DF_DatSan_TrangThai DEFAULT N'DaDat'
        CONSTRAINT CK_DatSan_TrangThai CHECK (TrangThai COLLATE Latin1_General_100_BIN2 IN (N'DaDat',N'DangSuDung',N'HoanThanh',N'DaHuy')),
    CONSTRAINT CK_DatSan_Gio CHECK (
        ThoiGianKetThuc > ThoiGianBatDau
        AND CAST(ThoiGianBatDau AS date)=CAST(ThoiGianKetThuc AS date)
        AND DATEPART(second,ThoiGianBatDau)=0 AND DATEPART(second,ThoiGianKetThuc)=0)
);

CREATE TABLE dbo.HoaDon (
    MaHD varchar(10) NOT NULL CONSTRAINT PK_HoaDon PRIMARY KEY,
    MaDatSan varchar(10) NOT NULL CONSTRAINT UQ_HoaDon_Phieu UNIQUE
        CONSTRAINT FK_HoaDon_DatSan REFERENCES dbo.DatSan(MaDatSan),
    NgayThanhToan datetime2(0) NOT NULL CONSTRAINT DF_HoaDon_Ngay DEFAULT SYSDATETIME(),
    TongTien decimal(18,0) NOT NULL CONSTRAINT CK_HoaDon_Tien CHECK (TongTien > 0)
);

CREATE INDEX IX_DatSan_SanGio ON dbo.DatSan(MaSan,ThoiGianBatDau)
    INCLUDE(ThoiGianKetThuc,TrangThai);
CREATE INDEX IX_DatSan_KhachGio ON dbo.DatSan(MaKH,ThoiGianBatDau);
CREATE INDEX IX_HoaDon_Ngay ON dbo.HoaDon(NgayThanhToan) INCLUDE(TongTien,MaDatSan);
CREATE SEQUENCE dbo.SeqDatSan AS int START WITH 1001 INCREMENT BY 1 MAXVALUE 99999999 NO CYCLE;
CREATE SEQUENCE dbo.SeqHoaDon AS int START WITH 1001 INCREMENT BY 1 MAXVALUE 99999999 NO CYCLE;
COMMIT;
GO
