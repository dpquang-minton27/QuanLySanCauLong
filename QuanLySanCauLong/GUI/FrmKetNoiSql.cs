using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using QuanLySanCauLong.DAL;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmKetNoiSql : Form
    {
        private readonly ComboBox server;
        private readonly TextBox catalog;
        private readonly Button connect;
        private readonly Button setup;
        private readonly Label status;
        private bool busy;

        internal FrmKetNoiSql()
        {
            Text = "Kết nối SQL Server";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(570, 380);
            Font = Ui.Font();
            BackColor = Ui.Page;

            server = Ui.Combo(500);
            server.DropDownStyle = ComboBoxStyle.DropDown;
            server.MaxLength = 250;
            server.Items.AddRange(SqlConnectionSettings.LocalServers(true));
            if (SqlConnectionSettings.Server.Length > 0) server.Text = SqlConnectionSettings.Server;
            else if (server.Items.Count > 0) server.SelectedIndex = 0;

            catalog = Ui.Text(500);
            catalog.Text=SqlConnectionSettings.Catalog;
            catalog.MaxLength=128;
            catalog.ReadOnly = false;
            connect = Ui.Button("Kết nối", () => _ = ConnectAsync(false), true);
            setup = Ui.Button("Thử lại tìm tự động", () => _ = ConnectAsync(true));
            status = Ui.Label("");
            status.MaximumSize = new Size(515, 0);
            AcceptButton = connect;
            FormClosing += (sender, e) => { if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };

            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, Padding = new Padding(20, 16, 20, 10) };
            panel.Controls.Add(Ui.Label("Kết nối SQL Server", 18, true));
            var help = Ui.Label("Chọn máy chủ tìm được hoặc nhập tên máy chủ dùng trong SSMS. Ứng dụng dùng tài khoản Windows hiện tại để kết nối.");
            help.MaximumSize = new Size(515, 0);
            panel.Controls.Add(help);
            panel.Controls.Add(Ui.Field("Máy chủ SQL", server));
            panel.Controls.Add(Ui.Field("Cơ sở dữ liệu",catalog));
            var actions = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false, Margin = Padding.Empty };
            actions.Controls.AddRange(new Control[] { connect, setup });
            panel.Controls.Add(actions);
            panel.Controls.Add(status);
            Controls.Add(panel);
        }

        private async Task ConnectAsync(bool initialize)
        {
            string selected = server.Text.Trim();
            if (!initialize && selected.Length == 0)
            {
                status.Text = "Hãy chọn hoặc nhập tên máy chủ SQL.";
                return;
            }
            string database=catalog.Text.Trim();
            busy = true;
            server.Enabled = catalog.Enabled = connect.Enabled = setup.Enabled = false;
            status.ForeColor = Ui.Ink;
            status.Text = "Đang kiểm tra kết nối…";
            bool connected = false;
            try
            {
                var progress = new Progress<string>(message => status.Text = message);
                var endpoint = await Task.Run(() =>
                {
                    if (initialize) return DatabaseInitializer.DiscoverAndEnsure(progress);
                    var choice = new DatabaseEndpoint(selected, database);
                    DatabaseInitializer.Ensure(choice, progress);
                    return choice;
                });
                SqlConnectionSettings.Use(endpoint.Server, endpoint.Catalog, remember: !initialize);
                connected = true;
            }
            catch (Exception error)
            {
                status.ForeColor = Color.Firebrick;
                status.Text = error is SqlException ? SqlConnectionSettings.Describe((SqlException)error) : error.GetBaseException().Message;
            }
            finally
            {
                busy = false;
                server.Enabled = catalog.Enabled = connect.Enabled = setup.Enabled = true;
            }

            if (connected) DialogResult = DialogResult.OK;
        }
    }
}
