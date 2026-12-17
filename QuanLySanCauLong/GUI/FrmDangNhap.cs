using System;
using System.Drawing;
using System.IO;
using QuanLySanCauLong.XML;
using System.Windows.Forms;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.Helpers;

namespace QuanLySanCauLong.GUI
{
    internal partial class FrmDangNhap : Form
    {
        internal FrmDangNhap()
        {
            InitializeComponent();
            var user = Ui.Text(300);
            user.MaxLength = 50;
            var password = Ui.Text(300);
            password.MaxLength = 128;
            password.UseSystemPasswordChar = true;
            string remembered=Path.Combine(XmlHelper.WorkDir,SqlConnectionSettings.Demonstration ? "LoginTrinhDien.txt" : "LoginVanHanh.txt");
            var keep=new CheckBox { Text="Nhớ tên đăng nhập",AutoSize=true,Margin=new Padding(5,1,6,7) };
            var reveal=new CheckBox { Text="Hiện mật khẩu",AutoSize=true,Margin=new Padding(0,1,6,7) };
            reveal.CheckedChanged+=(s,e)=>password.UseSystemPasswordChar=!reveal.Checked;
            try
            {
                if (File.Exists(remembered))
                {
                    user.Text=File.ReadAllText(remembered).Trim();
                    keep.Checked=user.Text.Length>0;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            var error = Ui.Label("");
            error.ForeColor = Color.Firebrick;
            error.MaximumSize = new Size(300, 0);
            var sqlStatus = Ui.Label("Đang tìm SQL Server trên máy…", 9);
            sqlStatus.MaximumSize = new Size(300, 0);
            var button = Ui.Button("Đăng nhập", () =>
            {
                error.Text = "";
                if (!SessionManager.SignIn(user.Text, password.Text))
                {
                    error.Text = "Tên đăng nhập hoặc mật khẩu không đúng.";
                    password.SelectAll();
                    password.Focus();
                    return;
                }
                try
                {
                    if (keep.Checked)
                    {
                        Directory.CreateDirectory(XmlHelper.WorkDir);
                        File.WriteAllText(remembered,user.Text.Trim());
                    }
                    else if (File.Exists(remembered)) File.Delete(remembered);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                DialogResult = DialogResult.OK;
                Close();
            }, true);
            button.Dock = DockStyle.None;
            button.Width = 300;
            button.Enabled = false;
            var settings = Ui.Button("Kết nối SQL", () =>
            {
                using (var dialog = new FrmKetNoiSql())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    button.Enabled=false;
                    if (SqlConnectionSettings.Demonstration) QuanLySanCauLong.XML.DemoBootstrap.Ensure();
                    if (!FrmKhoiDong.FinishSetup(this)) { button.Enabled = false; return; }
                    sqlStatus.Text = SqlConnectionSettings.PreferenceWarning ??
                        (SqlConnectionSettings.Demonstration ? DemoBootstrap.LegacyAccountNotice : null) ??
                        ("SQL Server · " + SqlConnectionSettings.Server);
                    error.Text = "";
                    button.Enabled = true;
                    user.Focus();
                }
            });
            button.Enabled = SqlConnectionSettings.Current != null;
            sqlStatus.Text = SqlConnectionSettings.PreferenceWarning ??
                        (SqlConnectionSettings.Demonstration ? DemoBootstrap.LegacyAccountNotice : null) ??
                        ("SQL Server · " + SqlConnectionSettings.Server);
            AcceptButton = button;
            var body = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                BackColor = Color.White, Padding = new Padding(40, 41, 20, 22) };
            body.Controls.Add(Ui.Label("Đăng nhập", 25, true));
            var mode = Ui.Label(SqlConnectionSettings.ProfileLabel, 9, true);
            mode.ForeColor = SqlConnectionSettings.Demonstration ? Ui.Orange : Ui.Green;
            body.Controls.Add(mode);
            body.Controls.Add(Ui.Field("Tên đăng nhập", user));
            body.Controls.Add(Ui.Field("Mật khẩu", password));
            body.Controls.Add(Ui.Bar(reveal,keep));
            body.Controls.Add(button);
            body.Controls.Add(error);
            body.Controls.Add(Ui.Bar(settings,Ui.Button(SqlConnectionSettings.Demonstration ? "Chuyển sang vận hành" : "Chuyển sang trình diễn",
                () => { DialogResult=DialogResult.Retry; Close(); })));
            body.Controls.Add(sqlStatus);
            var banner = new Panel { Dock=DockStyle.Left,Width=304,BackColor=Ui.Dark,Padding=new Padding(28,36,22,24) };
            var brand = Ui.Label("Quản lý sân\ncầu lông", 28, true);
            brand.ForeColor = Color.White;
            brand.Dock = DockStyle.Top;
            var illustration=new CourtGlyph(Ui.Mint) { Height=160,Dock=DockStyle.Bottom };
            var tagline=Ui.Label("Lịch sân, thanh toán và báo cáo",10);
            tagline.ForeColor=Ui.SideText;
            tagline.Dock=DockStyle.Bottom;
            banner.Controls.Add(brand);
            banner.Controls.Add(tagline);
            banner.Controls.Add(illustration);
            Controls.Add(body);
            Controls.Add(banner);
        }
    }
}
