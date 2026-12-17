USE master;
GO
IF DB_ID(N'QLSanCauLong_VanHanh') IS NULL
    EXEC(N'CREATE DATABASE QLSanCauLong_VanHanh COLLATE Latin1_General_100_CI_AS');
GO
