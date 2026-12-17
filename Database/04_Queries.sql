USE QLSanCauLong_VanHanh;
GO
SELECT MaSan,TenSan,TrangThai FROM dbo.SanCauLong;
SELECT COUNT(*) AS SoKhach FROM dbo.KhachHang;
SELECT COUNT(*) AS SoPhieu FROM dbo.DatSan;
SELECT COUNT(*) AS SoHoaDon, COALESCE(SUM(TongTien),0) AS DoanhThu FROM dbo.HoaDon;
SELECT a.MaDatSan,b.MaDatSan FROM dbo.DatSan a JOIN dbo.DatSan b ON a.MaSan=b.MaSan AND a.MaDatSan<b.MaDatSan
 WHERE a.TrangThai<>N'DaHuy' AND b.TrangThai<>N'DaHuy' AND a.ThoiGianBatDau<b.ThoiGianKetThuc AND b.ThoiGianBatDau<a.ThoiGianKetThuc;
GO
