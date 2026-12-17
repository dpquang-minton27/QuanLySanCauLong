using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using System.Xml;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Helpers;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmDatSan : PageView
    {
        private readonly DateTimePicker date;
        private readonly ComboBox court = Ui.Combo(130);
        private readonly ComboBox customer = Ui.Combo(220);
        private readonly ComboBox from = Ui.Combo(70);
        private readonly ComboBox to = Ui.Combo(70);
        private readonly CheckBox filterDate = new CheckBox { Text = "Lọc theo ngày", AutoSize = true };
        private readonly ComboBox filterCourt = Ui.Combo(145);
        private readonly ComboBox filterCustomer = Ui.Combo(200);
        private readonly ComboBox filterStatus = Ui.Choices(135, "", "DaDat", "DangSuDung", "HoanThanh", "DaHuy");
        private readonly DateTimePicker historyDate;
        private readonly DataGridView grid = Ui.Grid();
        private readonly Label summary = Ui.Label("", 10, true);
        private readonly Label formTitle = Ui.Label("Phiếu đặt mới", 12, true);
        private DataTable courts;
        private string editing;
        private OperatingHours hours;
        private Button save;
        private Button findAvailable;

        internal FrmDatSan(string id = null, string courtCode = null, DateTime? start = null) : base("Đặt sân")
        {
            var serverDay=DatSanBUS.ServerNow().Date;
            historyDate=Ui.Date(serverDay);
            date=Ui.Date(start?.Date ?? serverDay.AddDays(1));
            Ui.AddRow(PageLayout,formTitle);
            var customerSearch=Ui.Text(220);
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Field("Tìm khách theo tên, mã hoặc điện thoại",customerSearch),
                Ui.Button("Tìm khách",()=>{
                    var selected=Ui.ChoiceValue(customer);
                    Ui.Fill(customer,KhachHangBUS.Search(customerSearch.Text.Trim()),"MaKH","HoTen","Chọn khách");
                    Ui.Select(customer,selected);
                })));
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Field("Ngày chơi", date), Ui.Field("Khách hàng", customer), Ui.Field("Sân", court),
                Ui.Field("Bắt đầu", from), Ui.Field("Kết thúc", to)));
            save = Ui.Button("Lưu phiếu", Save, true);
            findAvailable = Ui.Button("Sân còn trống", Available);
            Ui.AddRow(PageLayout, Ui.Bar(save, findAvailable, Ui.Button("Phiếu mới", New),Ui.Button("Xem giá từng đoạn", PreviewBreakdown), summary));
            Ui.AddRow(PageLayout, Ui.Label("Tra cứu phiếu đặt", 12, true));
            filterStatus.Items[0] = new Ui.Choice("", "Tất cả");
            filterStatus.SelectedIndex = 0;
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Field("Ngày", historyDate), Ui.Field("Sân", filterCourt), Ui.Field("Khách hàng", filterCustomer),
                Ui.Field("Trạng thái", filterStatus), Ui.Field("Bật lọc ngày", filterDate)));
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Button("Tìm / làm mới", LoadHistory), Ui.Button("Mở phiếu", () => Open(Ui.Selected(grid))),
                Ui.Button("Xác nhận khách đến", () => Transition(false)), Ui.Button("Hủy phiếu", () => Transition(true)), Ui.Button("Kết thúc sử dụng", Finish), Ui.Button("Chi tiết giá", ShowPriceDetails),Ui.Button("HTML danh sách",HtmlHistory)));
            Ui.AddRow(PageLayout, Results);
            Ui.AddRow(PageLayout, grid, true);
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Ui.Guard(() => Open(Ui.Selected(grid))); };
            SetTimes();
            date.ValueChanged += (s,e) => Ui.Guard(SetTimes);
            ReloadLists();
            LoadHistory();
            foreach (var editor in new[] { court, from, to }) editor.SelectedIndexChanged += (s, e) => Preview();
            if (start.HasValue)
            {
                SetTime(from, start.Value.TimeOfDay);
                SetTime(to, start.Value.TimeOfDay + hours.Step);
            }
            if (courtCode != null) Ui.Select(court, courtCode);
            if (id != null)
            {
                var matches = DatSanBUS.Search(id: id);
                if (matches.Rows.Count == 0) throw new InvalidOperationException("Không tìm thấy phiếu đặt sân.");
                Open(matches.Rows[0]);
            }
            Preview();
        }

        private void ReloadLists()
        {
            courts = SanCauLongBUS.Search("", "", null, null);
            var customers = KhachHangBUS.Search("");
            Ui.Fill(court, courts, "MaSan", "TenSan", "Chọn sân");
            Ui.Fill(customer, customers, "MaKH", "HoTen", "Chọn khách");
            Ui.Fill(filterCourt, courts, "MaSan", "TenSan", "Tất cả");
            Ui.Fill(filterCustomer, customers, "MaKH", "HoTen", "Tất cả");
        }

        private void SetTimes()
        {
            hours = VanHanhBUS.Hours(date.Value.Date);
            from.Items.Clear();
            to.Items.Clear();
            if (hours.Closed) { summary.Text="Cơ sở nghỉ ngày đã chọn."; return; }
            for (var time = hours.Open; time + hours.Step <= hours.Close; time += hours.Step)
            {
                string value = time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                from.Items.Add(new Ui.Choice(value, value));
            }
            for (var time = hours.Open+hours.Step; time <= hours.Close; time += TimeSpan.FromMinutes(1))
            {
                string value = time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                to.Items.Add(new Ui.Choice(value,value));
            }
            if (from.Items.Count>0 && to.Items.Count>0) from.SelectedIndex=to.SelectedIndex=0;
        }

        private static void SetTime(ComboBox box, TimeSpan value) => Ui.Select(box, value.ToString(@"hh\:mm", CultureInfo.InvariantCulture));
        private DateTime At(ComboBox box)
        {
            if (box.SelectedIndex<0) throw new InvalidOperationException("Chọn lại giờ bắt đầu và kết thúc khả dụng.");
            return date.Value.Date + VanHanhBUS.ParseTime(Ui.ChoiceValue(box));
        }

        private void Preview()
        {
            var row = courts?.Select("MaSan = '" + Ui.ChoiceValue(court).Replace("'", "''") + "'");
            if (row == null || row.Length == 0 || from.SelectedIndex < 0 || to.SelectedIndex < 0 || At(from) >= At(to))
            {
                summary.Text = hours != null && hours.Closed ? "Cơ sở nghỉ ngày đã chọn." : "";
                return;
            }
            try
            {
                summary.Text = DatSanBUS.Preview(editing,Ui.ChoiceValue(court),At(from),At(to)).ToString("N0",Ui.Vi) + " đ dự kiến";
            }
            catch (InvalidOperationException error) { summary.Text = error.Message; }
            catch (System.Data.SqlClient.SqlException error) { summary.Text = DAL.SqlConnectionSettings.Describe(error); }
        }

        private void Available()
        {
            var available=DatSanBUS.Available(At(from),At(to),editing);
            if (available.Rows.Count==0) { Ui.Info("Không có sân trống trong khung giờ đã chọn."); return; }
            using (var dialog=new Form { Text="Sân còn trống",Width=630,Height=430,Font=Ui.Font(),
                StartPosition=FormStartPosition.CenterParent,BackColor=Ui.Page })
            {
                var list=new FlowLayoutPanel { Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(14) };
                foreach (DataRow item in available.Rows)
                {
                    var button=Ui.Button(item["TenSan"]+"\n"+Convert.ToDecimal(item["DonGia"]).ToString("N0",Ui.Vi)+" đ/giờ cơ bản",()=>{
                        Ui.Select(court,(string)item["MaSan"]);
                        dialog.DialogResult=DialogResult.OK;
                    });
                    button.AutoSize=false;
                    button.Size=new System.Drawing.Size(180,70);
                    list.Controls.Add(button);
                }
                dialog.Controls.Add(list);
                dialog.ShowDialog(this);
            }
        }

        private void PreviewBreakdown()
        {
            if (Ui.ChoiceValue(court)=="") throw new InvalidOperationException("Chọn sân trước khi kiểm tra giá.");
            var data=DatSanBUS.PreviewDetails(editing,Ui.ChoiceValue(court),At(from),At(to));
            using (var dialog=new Form { Text="Giá theo từng khung giờ",Width=650,Height=350,
                StartPosition=FormStartPosition.CenterParent,Font=Ui.Font() })
            {
                var layout=Ui.Stack();
                Ui.AddRow(layout,Ui.Label(summary.Text,13,true));
                var grid=Ui.Grid();
                Ui.AddRow(layout,grid,true);
                Ui.Bind(grid,data);
                dialog.Controls.Add(layout);
                dialog.ShowDialog(this);
            }
        }

        private void Save()
        {
            if (Ui.ChoiceValue(court) == "" || Ui.ChoiceValue(customer) == "")
                throw new InvalidOperationException("Chọn sân và khách hàng.");
            var result = DatSanBUS.Save(new BookingDraft { Id = editing, Court = Ui.ChoiceValue(court),
                Customer = Ui.ChoiceValue(customer), Start = At(from), End = At(to) });
            Ui.Done(result, "Đã lưu phiếu");
            filterDate.Checked = false;
            filterCourt.SelectedIndex = filterCustomer.SelectedIndex = filterStatus.SelectedIndex = 0;
            var saved = DatSanBUS.Search(id: result.Id);
            if (saved.Rows.Count > 0) Open(saved.Rows[0]);
            LoadHistory();
        }

        private DataTable FilteredHistory() => DatSanBUS.Search(filterDate.Checked ? (DateTime?)historyDate.Value : null,
            Ui.ChoiceValue(filterCourt),Ui.ChoiceValue(filterCustomer),Ui.ChoiceValue(filterStatus));

        private void HtmlHistory()
        {
            string filter=string.Join(" · ",new[]{
                filterDate.Checked ? historyDate.Value.ToString("dd/MM/yyyy") : "Mọi ngày",
                filterCourt.Text,filterCustomer.Text,filterStatus.Text });
            var xml=XmlHelper.FromTable(Entity.BookingReport,DatSanBUS.WithDisplayDetails(FilteredHistory()));
            XsltHelper.Open(XsltHelper.Transform(Entity.BookingReport,xml,filter:filter));
        }

        private void LoadHistory()
        {
            grid.DataSource = null;
            var data=FilteredHistory();
            Ui.Bind(grid, DatSanBUS.WithDisplayDetails(data));
            foreach (string name in new[]{"MaSan","MaKH","MaNV","TrangThai"}) grid.Columns[name].Visible=false;
            Count(data);
        }

        private void New()
        {
            editing = null;
            SetEditingEnabled(true);
            formTitle.Text = "Phiếu đặt mới";
            date.Value=DatSanBUS.ServerNow().Date.AddDays(1);
            SetTimes();
            ReloadLists();
            Preview();
        }

        private void Open(DataRow row)
        {
            string bookingId = (string)row["MaDatSan"];
            string originalCourt = (string)row["MaSan"];
            string originalCustomer = (string)row["MaKH"];
            Ui.Select(customer, originalCustomer);
            if (Ui.ChoiceValue(customer) != originalCustomer)
            {
                Ui.Fill(customer, KhachHangBUS.Search(""), "MaKH", "HoTen", "Chọn khách");
                Ui.Select(customer, originalCustomer);
            }
            Ui.Select(court, originalCourt);
            if (Ui.ChoiceValue(customer) != originalCustomer || Ui.ChoiceValue(court) != originalCourt)
            {
                editing = null;
                SetEditingEnabled(false);
                throw new InvalidOperationException("Không tìm thấy khách hoặc sân của phiếu. Làm mới trang trước khi sửa.");
            }
            editing = bookingId;
            var begin = XmlConvert.ToDateTime((string)row["ThoiGianBatDau"], XmlDateTimeSerializationMode.Unspecified);
            var end = XmlConvert.ToDateTime((string)row["ThoiGianKetThuc"], XmlDateTimeSerializationMode.Unspecified);
            date.Value = begin.Date;
            bool timesAvailable = !hours.Closed && begin.TimeOfDay >= hours.Open && end.TimeOfDay <= hours.Close &&
                (begin.TimeOfDay-hours.Open).Ticks % hours.Step.Ticks == 0 && end-begin >= hours.Step;
            if (timesAvailable)
            {
                SetTime(from, begin.TimeOfDay);
                SetTime(to, end.TimeOfDay);
            }
            else from.SelectedIndex = to.SelectedIndex = -1;
            SetEditingEnabled((string)row["TrangThai"] == "DaDat");
            formTitle.Text = "Phiếu " + editing + " · " + Labels.Display(row["TrangThai"]) +
                (timesAvailable ? "" : " · " + begin.ToString("HH:mm") + "–" + end.ToString("HH:mm") + " ngoài cấu hình hiện tại");
            Preview();

        }

        private void SetEditingEnabled(bool enabled)
        {
            foreach (var control in new Control[] { date, court, customer, from, to, save, findAvailable })
                control.Enabled = enabled;
        }

        private void ShowPriceDetails()
        {
            string id = (string)Ui.Selected(grid)["MaDatSan"];
            var rows = DatSanBUS.PriceDetails(id);
            if (rows.Rows.Count==0) { Ui.Info("Phiếu này lưu đơn giá gốc, chưa có chi tiết phân đoạn."); return; }
            using (var dialog = new Form { Text="Chi tiết giá · "+id, Width=730,Height=390,StartPosition=FormStartPosition.CenterParent })
            {
                var details = Ui.Grid();
                dialog.Controls.Add(details);
                Ui.Bind(details,rows);
                dialog.ShowDialog(this);
            }
        }

        private void Finish()
        {
            string id = (string)Ui.Selected(grid)["MaDatSan"];
            if (!Ui.Confirm("Xác nhận lượt này đã kết thúc sử dụng?")) return;
            Ui.Done(DatSanBUS.Finish(id), "Đã xác nhận kết thúc");
            LoadHistory();
        }

        private void Transition(bool cancel)
        {
            string id = (string)Ui.Selected(grid)["MaDatSan"];
            if (!Ui.Confirm((cancel ? "Hủy phiếu " : "Xác nhận khách đến sử dụng cho phiếu ") + id + "?")) return;
            Ui.Done(DatSanBUS.Transition(id, cancel), cancel ? "Đã hủy phiếu" : "Đã nhận sân cho phiếu");
            if (editing == id) New();
            LoadHistory();
        }
    }
}
