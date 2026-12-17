# Thành phần chạy

- `Setup.ps1` kiểm tra .NET Framework 4.8, dấu hiệu cài LocalDB, thư mục ghi và tài nguyên cùng EXE.
- Nếu máy đã có SQL Server dùng được thì LocalDB là tùy chọn. Trên máy chỉ dùng LocalDB, cài **SQL Server Express LocalDB** qua Visual Studio Installer hoặc lấy `SqlLocalDB.msi` từ bộ cài Microsoft: https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb
- Để dùng MSI đã tải, mở PowerShell bằng quyền quản trị rồi chạy `.\Setup.ps1 -InstallLocalDb -LocalDbInstaller 'C:\TaiVe\SqlLocalDB.msi'`. Script kiểm chữ ký và hỏi trước khi chạy. .NET Framework 4.8 tải tại https://dotnet.microsoft.com/download/dotnet-framework/net48.
