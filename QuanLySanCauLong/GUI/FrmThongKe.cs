using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmThongKe : PageView
    {
        private readonly DateTimePicker from;
        private readonly DateTimePicker to;
        private readonly ComboBox group = Ui.Choices(113, "Ngày", "Tháng", "Sân");
        private readonly DataGridView grid = Ui.Grid();
        private readonly ComboBox court = Ui.Combo(160);
        private readonly Panel revenue = new Panel();
        private readonly Panel bookings = new Panel();
        private XmlDocument report;

        internal FrmThongKe() : base("Thống kê")
        {
            var day=DatSanBUS.ServerNow().Date;
            from=Ui.Date(day.AddDays(-29));
            to=Ui.Date(day);
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Button("Hôm nay",()=>Period(0)),Ui.Button("7 ngày",()=>Period(6)),
                Ui.Button("30 ngày",()=>Period(29)),Ui.Button("Tháng này",()=>Month(0)),Ui.Button("Tháng trước",()=>Month(-1))));
            Ui.Fill(court,SanCauLongBUS.Search("","",null,null),"MaSan","TenSan","Tất cả sân");
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Field("Từ ngày", from), Ui.Field("Đến ngày", to), Ui.Field("Nhóm theo", group),Ui.Field("Sân",court)));
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Button("Tổng hợp / làm mới", LoadData, true), Ui.Button("Xuất XML", Export),
                Ui.Button("Mở báo cáo HTML", Html)));
            Ui.AddRow(PageLayout, Results);
            var body = Ui.Stack(2);
            body.RowCount = 2;
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 51));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 49));
            revenue.Dock = bookings.Dock = DockStyle.Fill;
            body.Controls.Add(revenue, 0, 0);
            body.Controls.Add(bookings, 1, 0);
            body.Controls.Add(grid, 0, 1);
            body.SetColumnSpan(grid, 2);
            Ui.AddRow(PageLayout, body, true);
            LoadData();
        }

        private void Period(int days)
        {
            var day=DatSanBUS.ServerNow().Date;
            from.Value=day.AddDays(-days);
            to.Value=day;
            LoadData();
        }

        private void Month(int offset)
        {
            var now=DatSanBUS.ServerNow().Date;
            var first=new DateTime(now.Year,now.Month,1).AddMonths(offset);
            from.Value=first;
            to.Value=offset==0 ? now : first.AddMonths(1).AddDays(-1);
            LoadData();
        }

        private void LoadData()
        {
            var start = from.Value.Date;
            var end = to.Value.Date;
            string grouping = Ui.ChoiceValue(group);
            string selectedCourt=Ui.ChoiceValue(court);
            report = ThongKeBUS.Report(start, end, grouping,selectedCourt);
            var data = XmlHelper.ToTable(Entity.Revenue, report);
            var courts = grouping == "Sân" ? data : XmlHelper.ToTable(Entity.Revenue, ThongKeBUS.Report(start, end, "Sân",selectedCourt));
            var top = courts.AsEnumerable().OrderByDescending(r => XmlConvert.ToInt32((string)r["LuotDat"]))
                .ThenBy(r => (string)r["Ky"]).FirstOrDefault();
            int most = top == null ? 0 : XmlConvert.ToInt32((string)top["LuotDat"]);
            decimal total = data.AsEnumerable().Sum(r => XmlConvert.ToDecimal((string)r["DoanhThu"]));
            int paid=data.AsEnumerable().Sum(r=>XmlConvert.ToInt32((string)r["SoHoaDon"]));
            int booked=data.AsEnumerable().Sum(r=>XmlConvert.ToInt32((string)r["LuotDat"]));
            int canceled=data.AsEnumerable().Sum(r=>XmlConvert.ToInt32((string)r["LuotHuy"]));
            var highest=courts.AsEnumerable().OrderByDescending(r=>XmlConvert.ToDecimal((string)r["DoanhThu"])).FirstOrDefault();
            Results.Text = data.Rows.Count == 0 ? "Không có dữ liệu trong khoảng đã chọn." :
                start.ToString("dd/MM/yyyy") + " – " + end.ToString("dd/MM/yyyy") + " · Doanh thu " +
                total.ToString("N0",Ui.Vi)+" đ · "+paid+" hóa đơn · "+booked+" đặt · "+canceled+" hủy"+
                (paid>0 ? " · TB "+(total/paid).ToString("N0",Ui.Vi)+" đ/hóa đơn · Sân doanh thu cao nhất "+highest["Ky"] : "")+
                Environment.NewLine+(most == 0 ? "Chưa có lượt đặt" :
                "Sân có nhiều lượt đặt nhất " + top["Ky"] + " (" + most + " lượt)");
            var context=ThongKeBUS.ReportContext(start,end,selectedCourt);
            var capacity=context.IsNull("AvailableMinutes") ? 0m : Convert.ToDecimal(context["AvailableMinutes"]);
            if(data.Rows.Count>0)
                Results.Text+=Environment.NewLine+"Tỷ lệ đặt theo giờ và sân hoạt động cấu hình hiện tại "+
                    (capacity>0 ? (Convert.ToDecimal(context["BookedMinutes"])/capacity).ToString("P1",Ui.Vi) : "—")+
                    " · Giờ bắt đầu phổ biến "+(context.IsNull("PeakHour") ? "—" : Convert.ToInt32(context["PeakHour"]).ToString("D2")+":00");
            var plots = new DataTable();
            plots.Columns.Add("Ky");
            plots.Columns.Add("DoanhThu", typeof(decimal));
            plots.Columns.Add("LuotDat", typeof(int));
            foreach (DataRow row in data.Rows.Cast<DataRow>().Skip(Math.Max(0, data.Rows.Count - 30)))
                plots.Rows.Add(row["Ky"], XmlConvert.ToDecimal((string)row["DoanhThu"]), XmlConvert.ToInt32((string)row["LuotDat"]));
            string suffix = data.Rows.Count > 30 ? " · 30 nhóm cuối" : "";
            Ui.Replace(revenue, Ui.Chart(plots, "DoanhThu", "Doanh thu (đ)" + suffix, Ui.Green,System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Line));
            Ui.Replace(bookings, Ui.Chart(plots, "LuotDat", "Lượt đặt hợp lệ" + suffix, Ui.Blue));
            Ui.Bind(grid, data);
        }

        private void Export()
        {
            LoadData();
            Ui.Info("Đã lưu báo cáo XML tại\n" + ThongKeBUS.Export(report));
        }

        private void Html()
        {
            LoadData();
            XsltHelper.Open(XsltHelper.Transform(Entity.Revenue, report, filter: from.Value.ToString("dd/MM/yyyy")+" – "+to.Value.ToString("dd/MM/yyyy")+" · Nhóm "+Ui.ChoiceValue(group)+" · "+(Ui.ChoiceValue(court)=="" ? "Tất cả sân" : court.Text)));
        }
    }
}
