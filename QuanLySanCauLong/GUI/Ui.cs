using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal static class Ui
    {
        internal static readonly Color Ink = ColorTranslator.FromHtml("#1E293B");
        internal static readonly Color Muted = ColorTranslator.FromHtml("#64748B");
        internal static readonly Color Dark = ColorTranslator.FromHtml("#0F172A");
        internal static readonly Color SideHover = ColorTranslator.FromHtml("#1E293B");
        internal static readonly Color SideActive = ColorTranslator.FromHtml("#064E3B");
        internal static readonly Color SideText = ColorTranslator.FromHtml("#CBD5E1");
        internal static readonly Color Green = ColorTranslator.FromHtml("#065F46");
        internal static readonly Color Mint = ColorTranslator.FromHtml("#10B981");
        internal static readonly Color Page = ColorTranslator.FromHtml("#F1F5F9");
        internal static readonly Color Line = ColorTranslator.FromHtml("#E2E8F0");
        internal static readonly Color Blue = ColorTranslator.FromHtml("#2563EB");
        internal static readonly Color Orange = ColorTranslator.FromHtml("#92400E");
        internal static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        internal static Font Font(float size = 10, FontStyle style = FontStyle.Regular) => new Font("Segoe UI", size, style);

        internal static void Guard(Action action)
        {
            try { action(); }
            catch (SqlException e)
            {
                string message;
                switch (e.Number)
                {
                    case 2601:
                    case 2627: message = "Mã hoặc liên kết duy nhất đã tồn tại."; break;
                    case 547: message = "Dữ liệu vi phạm ràng buộc hoặc đang được bản ghi khác sử dụng."; break;
                    case 51001:
                    case 51002:
                    case 51003: message = e.Message; break;
                    default: message = "SQL Server trả lỗi " + e.Number + ". Kiểm tra dịch vụ, cấu hình kết nối và quyền truy cập."; break;
                }
                MessageBox.Show(message, "Thao tác chưa hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception e)
            {
                MessageBox.Show(e.GetBaseException().Message, "Thao tác chưa hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal static void Info(string message) => MessageBox.Show(message, "Quản lý sân cầu lông", MessageBoxButtons.OK, MessageBoxIcon.Information);
        internal static bool Confirm(string text) => MessageBox.Show(text, "Xác nhận", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        internal static void Done(CommitResult result, string text)
            => Info(text + (string.IsNullOrEmpty(result.Id) ? "" : " " + result.Id) + (result.Warning == null ? "" : "\n" + result.Warning));

        internal static Button Button(string caption, Action action, bool primary = false)
        {
            var button = new Button { Text = caption, AutoSize = true, Height = 36, Padding = new Padding(10, 1, 10, 1),
                FlatStyle = FlatStyle.Flat, BackColor = primary ? Green : Color.White, ForeColor = primary ? Color.White : Ink,
                Margin = new Padding(0, 0, 7, 7), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderColor = primary ? Green : Line;
            button.Click += (s, e) => Guard(action);
            return button;
        }

        internal static Label Label(string text, float size = 10, bool bold = false)
            => new Label { Text = text, AutoSize = true, Font = Font(size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = Ink, Margin = new Padding(0, 2, 0, 6) };

        internal static Label Badge(string text,Color accent)
        {
            var label=Label(text,9,true);
            label.ForeColor=accent;
            label.BackColor=Color.FromArgb((accent.R+255*5)/6,(accent.G+255*5)/6,(accent.B+255*5)/6);
            label.Padding=new Padding(8,5,8,5);
            label.Margin=new Padding(0,2,2,2);
            return label;
        }

        internal static Color StatusColor(string status)
        {
            switch (status)
            {
                case "DaDat": case "Đã đặt": return Blue;
                case "DangSuDung": case "Đang sử dụng": case "Chờ thanh toán": return Orange;
                case "DaHuy": return Color.Firebrick;
                case "BaoTri": case "Bảo trì": case "HoanThanh": return Muted;
                default: return Green;
            }
        }

        internal static TextBox Text(int width = 180) => new TextBox { Width = width, Font = Font(), Margin = new Padding(0, 0, 8, 7) };
        internal static ComboBox Combo(int width = 170) => new ComboBox { Width = width, DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Font(), Margin = new Padding(0, 0, 8, 7), DropDownWidth = Math.Max(width, 220) };

        internal static ComboBox Choices(int width, params string[] values)
        {
            var control = Combo(width);
            foreach (var value in values) control.Items.Add(new Choice(value, Models.Labels.Display(value)));
            if (values.Length > 0) control.SelectedIndex = 0;
            return control;
        }

        internal static string ChoiceValue(ComboBox combo) => combo.SelectedItem is Choice ? ((Choice)combo.SelectedItem).Value : "";
        internal static void Select(ComboBox control, string value)
        {
            for (var i = 0; i < control.Items.Count; i++)
            {
                if (((Choice)control.Items[i]).Value != value) continue;
                control.SelectedIndex = i;
                return;
            }
        }

        internal static void Fill(ComboBox control, DataTable table, string key, string title, string first = null)
        {
            control.Items.Clear();
            if (first != null) control.Items.Add(new Choice("", first));
            foreach (DataRow row in table.Rows)
            {
                string code = Convert.ToString(row[key]);
                control.Items.Add(new Choice(code, code + " · " + Convert.ToString(row[title])));
            }
            if (control.Items.Count > 0) control.SelectedIndex = 0;
        }

        internal static DateTimePicker Date(DateTime value)
        {
            var control = new DateTimePicker { Value = value, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
                Width = 120, Font = Font(), MinDate = new DateTime(2000, 1, 1), MaxDate = new DateTime(2099, 12, 31),
                Margin = new Padding(0, 0, 8, 7) };
            return control;
        }

        internal static FlowLayoutPanel Bar(params Control[] controls)
        {
            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true, Padding = new Padding(0, 1, 0, 4), Margin = Padding.Empty };
            panel.Controls.AddRange(controls);
            return panel;
        }

        internal static Control Field(string name, Control input)
        {
            var panel = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 0, 4, 0) };
            panel.Controls.Add(Label(name));
            panel.Controls.Add(input);
            return panel;
        }

        internal static DataGridView Grid()
        {
            var grid = new DataGridView { BindingContext = new BindingContext(), Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
                GridColor = Line, ReadOnly = true, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false, EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 44, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal };
            grid.RowTemplate.Height = 40;
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Dark, ForeColor = Color.White,
                Font = Font(9, FontStyle.Bold), Padding = new Padding(5, 0, 5, 0) };
            grid.DefaultCellStyle = new DataGridViewCellStyle { ForeColor = Ink, BackColor = Color.White, Font = Font(9),
                SelectionBackColor = Color.FromArgb(210, 238, 224), SelectionForeColor = Ink, Padding = new Padding(4, 0, 4, 0) };
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 250);
            grid.CellFormatting += (s, e) =>
            {
                if (e.Value == null || e.ColumnIndex < 0) return;
                if (grid.Columns[e.ColumnIndex].Name == "TrangThai" || grid.Columns[e.ColumnIndex].Name == "TrangThaiHienThi")
                {
                    string state = Convert.ToString(e.Value);
                    if (state == "true") e.Value = "Có";
                    else if (state == "false") e.Value = "Không";
                    else e.Value = Models.Labels.Display(e.Value);
                    e.CellStyle.ForeColor = StatusColor(state);
                    e.FormattingApplied = true;
                }
                var field = grid.Columns[e.ColumnIndex].Name;
                if (field=="SoDienThoai" && DAL.SqlConnectionSettings.Demonstration && Equals(e.Value,"0000000000"))
                {
                    e.Value="—";
                    e.FormattingApplied=true;
                }
                DateTime date;
                if (e.Value is DateTime || ((field == "ThoiGianBatDau" || field == "ThoiGianKetThuc" || field == "NgayThanhToan") &&
                    DateTime.TryParseExact(Convert.ToString(e.Value), "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out date)))
                {
                    e.Value = Convert.ToDateTime(e.Value, CultureInfo.InvariantCulture).ToString("dd/MM/yyyy HH:mm");
                    e.FormattingApplied = true;
                }
                decimal amount;
                if ((field == "DonGia" || field == "DonGiaApDung" || field == "TongTien" || field == "DoanhThu") &&
                    decimal.TryParse(Convert.ToString(e.Value, CultureInfo.InvariantCulture), NumberStyles.Number,
                        CultureInfo.InvariantCulture, out amount))
                {
                    e.Value = amount.ToString("N0", Vi) + " đ";
                    e.CellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
                    e.FormattingApplied = true;
                }
            };
            return grid;
        }

        internal static void Bind(DataGridView grid, DataTable data)
        {
            grid.DataSource = data;
            foreach (DataGridViewColumn column in grid.Columns)
            {
                string title;
                if (Models.Labels.Columns.TryGetValue(column.Name, out title)) column.HeaderText = title;
                if (column.Name == "TrangThai") column.HeaderText = "Trạng thái";
            }
            grid.ClearSelection();
            grid.CurrentCell = null;
        }

        internal static DataRow Selected(DataGridView grid)
        {
            var row = grid.CurrentRow?.DataBoundItem as DataRowView;
            if (row == null) throw new InvalidOperationException("Hãy chọn một dòng trong danh sách.");
            return row.Row;
        }

        internal static TableLayoutPanel Stack(int columns = 1)
            => new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = 0, Padding = Padding.Empty,
                Margin = Padding.Empty, BackColor = Page };

        internal static void AddRow(TableLayoutPanel panel, Control control, bool fill = false)
        {
            int row = panel.RowCount++;
            panel.RowStyles.Add(fill ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            control.Dock = fill ? DockStyle.Fill : DockStyle.Top;
            panel.Controls.Add(control, 0, row);
        }

        internal static Chart Chart(DataTable data, string value, string title, Color color,
            SeriesChartType style=SeriesChartType.Column)
        {
            var chart = new Chart { Dock = DockStyle.Fill, BackColor = Color.White };
            var area = new ChartArea { BackColor = Color.White };
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisX.LabelStyle.Font = Font(8);
            area.AxisY.LabelStyle.Font = Font(8);
            area.AxisY.LabelStyle.Format = "#,##0";
            area.AxisY.MajorGrid.LineColor = Line;
            chart.ChartAreas.Add(area);
            chart.Titles.Add(new Title(title, Docking.Top, Font(10, FontStyle.Bold), Ink));
            var series = new Series { ChartType=style, Color=color, IsXValueIndexed=true, BorderWidth=2 };
            foreach (DataRow row in data.Rows)
            {
                double number=Convert.ToDouble(row[value],CultureInfo.InvariantCulture);
                int index=series.Points.AddXY(row["Ky"],number);
                var point=series.Points[index];
                point.ToolTip=row["Ky"]+" · "+number.ToString("N0",Vi)+(value=="DoanhThu" ? " đ" : "");
                if (style==SeriesChartType.Doughnut)
                {
                    point.LegendText=Convert.ToString(row["Ky"]);
                    point.Color=StatusColor(point.LegendText);
                }
            }
            if (style==SeriesChartType.Doughnut) chart.Legends.Add(new Legend { Docking=Docking.Bottom });
            chart.Series.Add(series);
            return chart;
        }

        internal static void Replace(Control host, Control control)
        {
            while (host.Controls.Count > 0) host.Controls[0].Dispose();
            host.Controls.Add(control);
        }

        internal sealed class Choice
        {
            internal readonly string Value;
            private readonly string title;
            internal Choice(string value, string title) { Value = value; this.title = title; }
            public override string ToString() => title;
        }
    }

    internal class PageView : UserControl
    {
        protected readonly TableLayoutPanel PageLayout = Ui.Stack();
        protected readonly Label Results = Ui.Label("");

        protected PageView(string title)
        {
            Dock = DockStyle.Fill;
            Font = Ui.Font();
            BackColor = Ui.Page;
            Padding = new Padding(23, 15, 23, 16);
            Controls.Add(PageLayout);
            Ui.AddRow(PageLayout, Ui.Label(title, 23, true));
        }

        protected void Count(DataTable table)
            => Results.Text = table.Rows.Count == 0 ? "Không có dữ liệu phù hợp." : table.Rows.Count + " bản ghi";
    }
}
