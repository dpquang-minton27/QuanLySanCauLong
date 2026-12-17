using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.DAL;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmKhoiDong : Form
    {
        private readonly Label status = Ui.Label("Đang kiểm tra môi trường…", 11);

        private readonly bool importDemo;

        internal FrmKhoiDong(bool importDemo)
        {
            this.importDemo = importDemo;
            Text = "Khởi động quản lý sân cầu lông";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false;
            ClientSize = new Size(550, 180);
            Font = Ui.Font();
            BackColor = Ui.Page;
            var panel = new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.TopDown,
                Padding=new Padding(24), WrapContents=false };
            panel.Controls.Add(Ui.Label("Chuẩn bị cơ sở dữ liệu", 20, true));
            status.MaximumSize = new Size(490, 0);
            panel.Controls.Add(status);
            panel.Controls.Add(new ProgressBar { Width=485, Style=ProgressBarStyle.Marquee });
            Controls.Add(panel);
            Shown += async (sender, args) => await StartAsync();
        }

        private async Task StartAsync()
        {
            var progress = new Progress<string>(value => status.Text = value);
            try
            {
                var endpoint = await Task.Run(() => DatabaseInitializer.DiscoverAndEnsure(progress));
                SqlConnectionSettings.Use(endpoint.Server, endpoint.Catalog, remember: false);
            }
            catch (Exception error)
            {
                MessageBox.Show(error.GetBaseException().Message, "Kết nối SQL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                using (var picker = new FrmKetNoiSql())
                    if (picker.ShowDialog(this) != DialogResult.OK) { DialogResult=DialogResult.Cancel; return; }
            }

            status.Text = "Đang kiểm tra dữ liệu XML…";
            if (SqlConnectionSettings.Demonstration && !importDemo)
            {
                status.Text = "Đang kiểm tra và nạp dữ liệu trình diễn nếu cần…";
                await PrepareDemoAsync();
                return;
            }
            try
            {
                if (SqlConnectionSettings.Demonstration && !await Task.Run(BootstrapPackage.CanImport) &&
                    !await Task.Run(()=>DatabaseHelper.Read(cn=>DemoBootstrap.HasDemoSource(cn))))
                    throw new InvalidOperationException("Catalog đã có dữ liệu chưa được phân loại là trình diễn.");
                bool hasAccounts = await Task.Run(VanHanhBUS.HasAccounts);
                if (!hasAccounts)
                {
                    if (await Task.Run(BootstrapPackage.CanImport))
                    {
                        try
                        {
                            if (File.Exists(BootstrapPackage.DefaultPackage))
                            {
                                if (Ui.Confirm("Có gói ChuyenMay.qlsc. Mở và xem trước dữ liệu trước khi kích hoạt?"))
                                    FrmChuyenMay.Import(this, BootstrapPackage.DefaultPackage);
                            }
                            else
                            {
                                var batch = await Task.Run(BootstrapPackage.ReadShippedManifest);
                                if (batch.Count > 0 && Ui.Confirm(batch.Summary + Environment.NewLine +
                                    "Xác nhận nguồn và cấu hình giờ/giá này đã được chủ cơ sở cho phép?"))
                                {
                                    int count = await Task.Run(() => BootstrapPackage.Import(batch));
                                    Ui.Info("Đã nhập " + count + " dòng.");
                                }
                            }
                        }
                        catch (Exception error)
                        {
                            MessageBox.Show(error.GetBaseException().Message, "Gói dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    if (!ActivateOrImport(this)) { DialogResult=DialogResult.Cancel; return; }
                }
                status.Text = "Hệ thống sẵn sàng.";
                DialogResult = DialogResult.OK;
            }
            catch (Exception error)
            {
                MessageBox.Show(error.GetBaseException().Message,"Khởi động",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                DialogResult = DialogResult.Cancel;
            }
        }

        private async Task PrepareDemoAsync()
        {
            try
            {
                await Task.Run(DemoBootstrap.Ensure);
                bool hasAccounts=await Task.Run(VanHanhBUS.HasAccounts);
                DialogResult=hasAccounts || ActivateOrImport(this) ? DialogResult.OK : DialogResult.Cancel;
            }
            catch (Exception error)
            {
                MessageBox.Show(error.GetBaseException().Message,"Dữ liệu trình diễn",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                DialogResult = DialogResult.Cancel;
            }
        }

        internal static bool FinishSetup(IWin32Window owner) => VanHanhBUS.HasAccounts() || ActivateOrImport(owner);

        private static bool ActivateOrImport(IWin32Window owner)
        {
            using (var dialog = new RecordDialog { Text="Kích hoạt quản trị viên",Height=660 })
            {
                if (BootstrapPackage.CanImport())
                    dialog.Add("Dữ liệu chuyển máy", Ui.Button("Nhập gói XML được phép sử dụng", () => FrmChuyenMay.Import(dialog)));
                var employee = dialog.Input("Mã nhân viên mới hoặc mã đã có trong gói","",10);
                var name = dialog.Input("Họ tên (nếu tạo nhân viên mới)","",100);
                var phone = dialog.Input("Điện thoại (nếu tạo nhân viên mới)","",11);
                var login = dialog.Input("Tên đăng nhập","",50);
                var password = dialog.Input("Mật khẩu tự chọn, từ 10 ký tự","",128);
                var confirm = dialog.Input("Xác nhận mật khẩu","",128);
                password.UseSystemPasswordChar = confirm.UseSystemPasswordChar = true;
                dialog.Actions(() =>
                {
                    if (!string.Equals(password.Text,confirm.Text,StringComparison.Ordinal))
                        throw new InvalidOperationException("Hai mật khẩu không khớp.");
                    VanHanhBUS.ActivateFirstAdmin(employee.Text,name.Text,phone.Text,login.Text,password.Text);
                    dialog.DialogResult = DialogResult.OK;
                });
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }
    }
}
