using System;
using System.Data;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal class FrmDanhMuc : PageView
    {
        private readonly Entity entity;
        private readonly TextBox find = Ui.Text(185);
        private readonly ComboBox status;
        private readonly TextBox minimum;
        private readonly TextBox maximum;
        private readonly DataGridView grid = Ui.Grid();

        protected FrmDanhMuc(string title, Entity entity) : base(title)
        {
            this.entity = entity;
            var filters = Ui.Bar(Ui.Field("Tìm theo mã hoặc tên", find));
            if (entity == Entity.Courts)
            {
                status = Ui.Choices(132, "", "HoatDong", "BaoTri");
                status.Items[0] = new Ui.Choice("", "Tất cả");
                status.SelectedIndex = 0;
                minimum = Ui.Text(110);
                maximum = Ui.Text(110);
                filters.Controls.Add(Ui.Field("Trạng thái", status));
                filters.Controls.Add(Ui.Field("Giá từ (đ)", minimum));
                filters.Controls.Add(Ui.Field("Giá đến (đ)", maximum));
            }
            else
            {
                ((Label)filters.Controls[0].Controls[0]).Text = "Tìm theo mã, tên hoặc điện thoại";
            }
            Ui.AddRow(PageLayout, filters);
            var actions = Ui.Bar(Ui.Button("Tìm kiếm", LoadData, true), Ui.Button("Làm mới", Clear),
                Ui.Button("Xuất XML", () => Ui.Info("Đã lưu XML tại\n" + DataSyncService.Export(entity, DataSyncService.Snapshot(entity)))),
                Ui.Button("Kiểm tra XSD", ValidateCatalogXml), Ui.Button("HTML kết quả", Render));
            bool editable = entity != Entity.Courts || SessionManager.Current.IsAdmin;
            if (editable)
            {
                actions.Controls.Add(Ui.Button("Thêm", () => Edit(null)));
                actions.Controls.Add(Ui.Button("Sửa", () => Edit(Ui.Selected(grid))));
                actions.Controls.Add(Ui.Button("Xóa", Delete));
                grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Ui.Guard(() => Edit(Ui.Selected(grid))); };
            }
            if (entity == Entity.Customers) actions.Controls.Add(Ui.Button("Lịch sử đặt sân", History));
            Ui.AddRow(PageLayout, actions);
            Ui.AddRow(PageLayout, Results);
            Ui.AddRow(PageLayout, grid, true);
            find.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Ui.Guard(LoadData); };
            LoadData();
        }

        private void ValidateCatalogXml()
        {
            XsdValidator.Validate(entity, DataSyncService.Snapshot(entity));
            Ui.Info("Dữ liệu hợp lệ theo XSD.");
        }

        private void Render()
        {
            var table = Filtered();
            var doc = XmlHelper.FromTable(entity, table);
            XsltHelper.Open(XsltHelper.Transform(entity, doc));
        }

        private static decimal? PriceFilter(string text)
        {
            decimal value;
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (!decimal.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value > 1000000000m)
                throw new InvalidOperationException("Mức giá cần là số nguyên từ 0 đến 1.000.000.000.");
            return value;
        }

        private DataTable Filtered()
        {
            string term = find.Text.Trim();
            if (entity == Entity.Customers) return KhachHangBUS.Search(term);
            if (entity == Entity.Employees) return NhanVienBUS.Search(term);
            var lo = PriceFilter(minimum.Text);
            var hi = PriceFilter(maximum.Text);
            if (lo > hi) throw new InvalidOperationException("Giá từ phải nhỏ hơn hoặc bằng giá đến.");
            return SanCauLongBUS.Search(term, Ui.ChoiceValue(status), lo, hi);
        }

        private void LoadData()
        {
            var data=Filtered();
            if(entity==Entity.Customers)
            {
                var activity=KhachHangBUS.Activity().AsEnumerable().ToDictionary(r=>r.Field<string>("MaKH"));
                data.Columns.Add("LuotDat",typeof(int));
                data.Columns.Add("TongTien",typeof(decimal));
                data.Columns.Add("GanNhat",typeof(DateTime));
                foreach(DataRow row in data.Rows)
                {
                    DataRow found;
                    if(activity.TryGetValue(row.Field<string>("MaKH"),out found))
                    {
                        row["LuotDat"]=found["LuotDat"];
                        row["TongTien"]=found["TongTien"];
                        row["GanNhat"]=found["GanNhat"];
                    }
                    else { row["LuotDat"]=0; row["TongTien"]=0m; }
                }
            }
            if(entity==Entity.Employees)
            {
                var accounts=NhanVienBUS.AccountStates().AsEnumerable().ToDictionary(r=>r.Field<string>("MaNV"));
                data.Columns.Add("TaiKhoan");
                data.Columns.Add("QuyenHan");
                foreach(DataRow row in data.Rows)
                {
                    DataRow account;
                    if (!accounts.TryGetValue(row.Field<string>("MaNV"),out account)) continue;
                    row["TaiKhoan"]=account["TaiKhoan"];
                    row["QuyenHan"]=account["QuyenHan"];
                }
            }
            Ui.Bind(grid,data);
            Count(data);
            if(entity==Entity.Courts)
                Results.Text=data.Rows.Count+" sân phù hợp · "+data.Select("TrangThai = 'HoatDong'").Length+
                    " hoạt động · "+data.Select("TrangThai = 'BaoTri'").Length+" bảo trì";
        }

        private void Clear()
        {
            find.Clear();
            if (status != null)
            {
                status.SelectedIndex = 0;
                minimum.Clear();
                maximum.Clear();
            }
            LoadData();
        }

        private void Edit(DataRow row)
        {
            using (var dialog = new RecordDialog())
            {
                dialog.Text = row == null ? "Thêm bản ghi" : "Sửa bản ghi";
                var code = dialog.Input("Mã", row == null ? "" : (string)row[entity.Key], 10);
                code.ReadOnly = row != null;
                var title = dialog.Input(entity == Entity.Courts ? "Tên sân" : "Họ tên",
                    row == null ? "" : (string)row[entity.Fields[1]], 100);
                TextBox phone = null;
                TextBox last;
                ComboBox state = null;
                if (entity == Entity.Courts)
                {
                    last = dialog.Input("Đơn giá (đ / giờ)", row == null ? "" : (string)row["DonGia"], 10);
                    state = Ui.Choices(310, "HoatDong", "BaoTri");
                    if (row != null) Ui.Select(state, (string)row["TrangThai"]);
                    dialog.Add("Trạng thái", state);
                }
                else
                {
                    var phoneValue=row==null ? "" : (string)row["SoDienThoai"];
                    phone=dialog.Input(DAL.SqlConnectionSettings.Demonstration ? "Điện thoại (có thể bỏ trống)" : "Số điện thoại",
                        phoneValue=="0000000000" ? "" : phoneValue,11);
                    last = dialog.Input(entity == Entity.Customers ? "Địa chỉ" : "Chức vụ",
                        row == null ? "" : (string)row[entity.Fields[3]], entity == Entity.Customers ? 200 : 50);
                }

                dialog.Actions(() =>
                {
                    string previous = row == null ? null : (string)row[entity.Key];
                    CommitResult result;
                    if (entity == Entity.Courts)
                    {
                        var price = PriceFilter(last.Text);
                        if (!price.HasValue) throw new InvalidOperationException("Nhập đơn giá.");
                        result = SanCauLongBUS.Save(previous, code.Text, title.Text, price.Value, Ui.ChoiceValue(state));
                    }
                    else if (entity == Entity.Customers)
                        result = KhachHangBUS.Save(previous, code.Text, title.Text, phone.Text, last.Text);
                    else
                        result = NhanVienBUS.Save(previous, code.Text, title.Text, phone.Text, last.Text);
                    dialog.DialogResult = DialogResult.OK;
                    Ui.Done(result, "Đã lưu.");
                });
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadData();
            }
        }

        private void Delete()
        {
            string id = (string)Ui.Selected(grid)[entity.Key];
            if (!Ui.Confirm("Xóa bản ghi " + id + "?")) return;
            var result = entity == Entity.Courts ? SanCauLongBUS.Delete(id) :
                entity == Entity.Customers ? KhachHangBUS.Delete(id) : NhanVienBUS.Delete(id);
            Ui.Done(result, "Đã xóa");
            LoadData();
        }

        private void History()
        {
            var row = Ui.Selected(grid);
            using (var dialog = new Form { Text = "Lịch sử · " + row["HoTen"], Width = 960, Height = 500,
                StartPosition = FormStartPosition.CenterParent, Font = Ui.Font() })
            {
                var panel = Ui.Stack();
                dialog.Controls.Add(panel);
                var data = DatSanBUS.Search(customer: (string)row["MaKH"]);
                Ui.AddRow(panel, Ui.Label(data.Rows.Count == 0 ? "Khách hàng chưa có lịch đặt." : data.Rows.Count + " phiếu đặt"));
                var history = Ui.Grid();
                Ui.AddRow(panel, history, true);
                Ui.Bind(history, DatSanBUS.WithDisplayDetails(data));
                foreach (string field in new[]{"MaSan","MaKH","MaNV","TrangThai"}) history.Columns[field].Visible=false;
                dialog.ShowDialog(this);
            }
        }
    }

    internal sealed class FrmSanCauLong : FrmDanhMuc { internal FrmSanCauLong() : base("Sân cầu lông", Entity.Courts) { } }
    internal sealed class FrmKhachHang : FrmDanhMuc { internal FrmKhachHang() : base("Khách hàng", Entity.Customers) { } }
    internal sealed class FrmNhanVien : FrmDanhMuc { internal FrmNhanVien() : base("Nhân viên", Entity.Employees) { } }

    internal sealed class RecordDialog : Form
    {
        private readonly FlowLayoutPanel fields = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(20, 14, 20, 4) };

        internal RecordDialog()
        {
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ClientSize = new System.Drawing.Size(380, 390);
            BackColor = Ui.Page;
            Font = Ui.Font();
            Controls.Add(fields);
        }

        internal void Add(string title, Control input) => fields.Controls.Add(Ui.Field(title, input));

        internal TextBox Input(string title, string value, int length)
        {
            var text = Ui.Text(320);
            text.Text = value;
            text.MaxLength = length;
            Add(title, text);
            return text;
        }

        internal void Actions(Action save)
        {
            var ok = Ui.Button("Lưu", save, true);
            var cancel = Ui.Button("Đóng", () => { DialogResult = DialogResult.Cancel; Close(); });
            fields.Controls.Add(Ui.Bar(ok, cancel));
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
