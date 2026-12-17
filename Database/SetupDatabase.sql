:ON ERROR EXIT
:r .\01_CreateDatabase.sql
:r .\02_CreateTables.sql
USE QLSanCauLong_VanHanh;
GO
:r .\03_MigrationVanHanh.sql
:r .\06_KiemTraCauTruc.sql
:r .\07_PhienBan.sql
:r .\04_Queries.sql
