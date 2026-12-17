using System.Drawing;
using System.Windows.Forms;

namespace QuanLySanCauLong.GUI
{
    partial class FrmDangNhap
    {
        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(790, 490);
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Đăng nhập · Quản lý sân cầu lông";
            ResumeLayout(false);
        }
    }
}
