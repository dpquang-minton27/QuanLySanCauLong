using System;
using System.Windows.Forms;
using System.Linq;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.GUI;
using QuanLySanCauLong.Helpers;

namespace QuanLySanCauLong
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            SqlConnectionSettings.Demonstration = !args.Contains("--van-hanh");
            bool importDemo = args.Contains("--nhap-trinh-dien");
            bool initialize = true;
            while (true)
            {
                if (initialize)
                {
                    using (var startup = new FrmKhoiDong(importDemo))
                        if (startup.ShowDialog() != DialogResult.OK) break;
                    initialize = false;
                }
                using (var login = new FrmDangNhap())
                {
                    var result = login.ShowDialog();
                    if (result == DialogResult.Retry)
                    {
                        SqlConnectionSettings.Demonstration = !SqlConnectionSettings.Demonstration;
                        initialize = true;
                        importDemo = false;
                        continue;
                    }
                    if (result != DialogResult.OK) break;
                }
                using (var main = new FrmMain())
                {
                    var result = main.ShowDialog();
                    SessionManager.SignOut();
                    if (result != DialogResult.Retry) break;
                }
            }
        }
    }
}
