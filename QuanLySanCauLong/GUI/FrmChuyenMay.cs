using System;
using System.IO;
using System.Windows.Forms;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal static class FrmChuyenMay
    {
        internal static void Export(IWin32Window owner)
        {
            using (var file = new SaveFileDialog { Filter="Gói XML mã hóa (*.qlsc)|*.qlsc",
                FileName="ChuyenMay.qlsc", DefaultExt="qlsc", AddExtension=true })
            {
                if (file.ShowDialog(owner) != DialogResult.OK) return;
                if (File.Exists(file.FileName)) throw new InvalidOperationException("Chọn tên tệp mới để bảo toàn gói cũ.");
                using (var dialog = new RecordDialog { Text="Bảo vệ gói chuyển máy" })
                {
                    var password = dialog.Input("Mật khẩu gói (ít nhất 12 ký tự)","",128);
                    var repeat = dialog.Input("Xác nhận mật khẩu","",128);
                    password.UseSystemPasswordChar = repeat.UseSystemPasswordChar = true;
                    dialog.Actions(() =>
                    {
                        if (!string.Equals(password.Text, repeat.Text, StringComparison.Ordinal) || password.Text.Length < 12)
                            throw new InvalidOperationException("Kiểm tra độ dài và xác nhận mật khẩu.");
                        if (!Ui.Confirm("Gói chứa dữ liệu cá nhân. Xác nhận quyền xuất và chỉ chuyển cho người được cấp phép?")) return;
                        BootstrapPackage.Export(file.FileName,password.Text);
                        Ui.Info("Đã tạo gói mã hóa. Bản sao SQL được dùng khi cần giữ tài khoản.");
                        dialog.DialogResult = DialogResult.OK;
                    });
                    dialog.ShowDialog(owner);
                }
            }
        }

        internal static void Import(IWin32Window owner, string placedFile = null)
        {
            if (!BootstrapPackage.CanImport()) throw new InvalidOperationException("Chỉ nhập gói trên cơ sở đích trống.");
            string path = placedFile;
            if (path == null)
            {
                using (var file = new OpenFileDialog { Filter="Gói XML mã hóa (*.qlsc)|*.qlsc",
                    InitialDirectory=Path.GetDirectoryName(BootstrapPackage.DefaultPackage) })
                {
                    if (file.ShowDialog(owner) != DialogResult.OK) return;
                    path = file.FileName;
                }
            }
            using (var dialog = new RecordDialog { Text="Mở gói XML chuyển máy" })
            {
                var password = dialog.Input("Mật khẩu gói","",128);
                password.UseSystemPasswordChar = true;
                dialog.Actions(() =>
                {
                    var data = BootstrapPackage.Read(path,password.Text);
                    if (!Ui.Confirm(data.Summary + Environment.NewLine + "Xác nhận nguồn và quyền sử dụng gói này?")) return;
                    Ui.Info("Đã nhập " + BootstrapPackage.Import(data) + " dòng.");
                    dialog.DialogResult = DialogResult.OK;
                });
                dialog.ShowDialog(owner);
            }
        }
    }
}
