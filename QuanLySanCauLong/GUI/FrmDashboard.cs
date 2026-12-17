using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Helpers;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmDashboard : PageView
    {
        private readonly FlowLayoutPanel metrics = Strip();
        private readonly FlowLayoutPanel courts = Strip();
        private readonly Panel plot = new Panel { Height=292 };
        private readonly DataGridView recent = Ui.Grid();
        private readonly Label subtitle = Ui.Label("");
        private readonly ComboBox chart = Ui.Choices(226,"Doanh thu 7 ngày","Doanh thu 30 ngày","Lượt đặt 7 ngày",
            "Trạng thái sân","Doanh thu theo sân","Sân được thuê nhiều nhất","Khung giờ đông khách");
        private readonly Action<string,string,DateTime?> open;
        private Dashboard data;

        internal FrmDashboard(Action<string,string,DateTime?> open) : base("Tổng quan")
        {
            this.open=open;
            subtitle.ForeColor=Ui.Muted;
            Ui.AddRow(PageLayout,Ui.Bar(subtitle));
            Ui.AddRow(PageLayout,metrics);
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Label("Phân tích hoạt động",15,true),chart));
            Ui.AddRow(PageLayout,plot);
            Ui.AddRow(PageLayout,Ui.Label("Tình trạng sân",15,true));
            Ui.AddRow(PageLayout,courts);
            Ui.AddRow(PageLayout,Ui.Label("Lịch đặt gần nhất",15,true));
            recent.Height=342;
            Ui.AddRow(PageLayout,recent);
            var scroll=new Panel { Dock=DockStyle.Fill,AutoScroll=true,BackColor=Ui.Page };
            Controls.Remove(PageLayout);
            PageLayout.AutoSize=true;
            PageLayout.AutoSizeMode=AutoSizeMode.GrowAndShrink;
            PageLayout.Dock=DockStyle.Top;
            scroll.Controls.Add(PageLayout);
            Controls.Add(scroll);
            chart.SelectedIndexChanged+=(s,e)=>Ui.Guard(ChartChanged);
            recent.CellDoubleClick+=(s,e)=>{
                if (e.RowIndex>=0) Ui.Guard(()=>open(Convert.ToString(Ui.Selected(recent)["MaDatSan"]),null,null));
            };
            LoadData();
        }

        private static FlowLayoutPanel Strip() => new FlowLayoutPanel { AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink,
            WrapContents=true, Margin=new Padding(0,0,0,14), FlowDirection=FlowDirection.LeftToRight };

        private void LoadData()
        {
            data=ThongKeBUS.Home();
            subtitle.Text="Xin chào, "+SessionManager.Current.Name+" · "+data.Today.ToString("dddd, dd/MM/yyyy",Ui.Vi);
            var prior=Number("PriorDayRevenue");
            Tile("Doanh thu hôm nay",Money("DayRevenue"),prior>0 ? ((Number("DayRevenue")-prior)/prior).ToString("+0.0%;-0.0%;0.0%",Ui.Vi)+" so với hôm qua" : "Theo chứng từ",Ui.Green);
            Tile("Doanh thu tháng",Money("MonthRevenue"),"Tháng "+data.Today.ToString("MM/yyyy"),Ui.Green);
            Tile("Lượt đặt hôm nay",TextValue("Booked"),TextValue("Cancelled")+" phiếu hủy",Ui.Blue);
            Tile("Tổng số sân",TextValue("Total"),TextValue("Maintenance")+" sân bảo trì",Ui.Blue);
            Tile("Đang sử dụng",TextValue("Occupied"),"Chưa kết thúc",Ui.Orange);
            Tile("Sân còn trống",data.Courts.Select("TrangThai = 'Còn trống'").Length.ToString(),"Theo thời điểm hiện tại",Ui.Green);
            Tile("Khách hàng",TextValue("Customers"),"Hồ sơ đã lưu",Ui.Blue);
            Tile("Tỷ lệ đặt sân",data.Utilization,"Theo phút mở cửa hôm nay",Ui.Green);
            Tile("Chờ thanh toán",TextValue("Pending"),"Đã kết thúc sử dụng",Ui.Orange);
            foreach (DataRow court in data.Courts.Rows) courts.Controls.Add(Court(court));
            if (data.Courts.Rows.Count==0) courts.Controls.Add(Ui.Label("Chưa có sân. Thêm sân trong danh mục để bắt đầu."));
            Ui.Bind(recent,data.Recent);
            if (data.Recent.Rows.Count==0) Ui.AddRow(PageLayout,Ui.Label("Chưa có lịch đặt."));
            ChartChanged();
        }

        private decimal Number(string key) => Convert.ToDecimal(data.Metrics[key]);
        private string TextValue(string key) => Number(key).ToString("N0",Ui.Vi);
        private string Money(string key) => TextValue(key)+" đ";

        private void Tile(string title,string value,string hint,Color accent)
        {
            var tile=new FlowLayoutPanel { FlowDirection=FlowDirection.TopDown,WrapContents=false,Size=new Size(200,116),
                BackColor=Color.White,Margin=new Padding(0,0,9,9),Padding=new Padding(12,9,8,5) };
            var number=Ui.Label(value,value.Length>15 ? 15 : 19,true);
            number.ForeColor=accent;
            var note=Ui.Label(hint,8);
            note.ForeColor=Ui.Muted;
            tile.Controls.AddRange(new Control[] { Ui.Label(title,9,true),number,note });
            metrics.Controls.Add(tile);
        }

        private Control Court(DataRow row)
        {
            string code=Convert.ToString(row["MaSan"]);
            string state=Convert.ToString(row["TrangThai"]);
            Color accent=Ui.StatusColor(state);
            var tile=new FlowLayoutPanel { FlowDirection=FlowDirection.TopDown,WrapContents=false,
                Width=225,Height=235,BackColor=Color.White,Margin=new Padding(0,0,9,9),Padding=new Padding(12,8,8,0) };
            var logo=new CourtGlyph(accent) { Size=new Size(180,50) };
            var rate=Ui.Label(Convert.ToDecimal(row["DonGia"]).ToString("N0",Ui.Vi)+" đ/giờ",10,true);
            string next=row.IsNull("BatDau") ? "Chưa có lịch tiếp theo" : "Lượt sau "+((DateTime)row["BatDau"]).ToString("dd/MM HH:mm");
            if (!row.IsNull("KetThuc")) next="Đến "+((DateTime)row["KetThuc"]).ToString("HH:mm")+" · "+Convert.ToString(row["Khach"]);
            var caption=Ui.Label(next,8);
            caption.MaximumSize=new Size(190,0);
            tile.Controls.AddRange(new Control[] { logo,Ui.Label(code+" · "+row["TenSan"],10,true),Ui.Badge(state,accent),rate,caption });
            if (state!="Bảo trì") tile.Controls.Add(Ui.Button(row.IsNull("MaDatSan") ? "Đặt sân" : "Xem phiếu",
                ()=>open(row.IsNull("MaDatSan") ? null : (string)row["MaDatSan"],code,null)));
            return tile;
        }

        private void ChartChanged()
        {
            if (data==null) return;
            string option=Ui.ChoiceValue(chart);
            string value=option.StartsWith("Doanh thu",StringComparison.Ordinal) ? "DoanhThu" : "LuotDat";
            DataTable table;
            var style=SeriesChartType.Column;
            switch (option)
            {
                case "Lượt đặt 7 ngày": table=data.Visits; break;
                case "Doanh thu theo sân": table=data.CourtRevenue; break;
                case "Sân được thuê nhiều nhất": table=data.CourtBookings; break;
                case "Khung giờ đông khách": table=data.PeakHours; break;
                case "Trạng thái sân":
                    table=new DataTable();
                    table.Columns.Add("Ky");
                    table.Columns.Add("LuotDat",typeof(int));
                    foreach (var group in data.Courts.AsEnumerable().GroupBy(row=>row.Field<string>("TrangThai")))
                        table.Rows.Add(group.Key,group.Count());
                    style=SeriesChartType.Doughnut;
                    break;
                default:
                    table=data.Revenue.Clone();
                    foreach (var row in data.Revenue.AsEnumerable().Skip(option=="Doanh thu 7 ngày" ? 23 : 0))
                        table.ImportRow(row);
                    style=SeriesChartType.Line;
                    break;
            }
            var empty=Ui.Label("Chưa có dữ liệu trong kỳ.");
            empty.Padding=new Padding(12);
            if (table.Rows.Count==0 || table.AsEnumerable().All(row=>Convert.ToDecimal(row[value])==0m))
                Ui.Replace(plot,empty);
            else
            {
                empty.Dispose();
                Ui.Replace(plot,Ui.Chart(table,value,option+(value=="DoanhThu" ? " (đ)" : ""),Ui.Green,style));
            }
        }
    }
}
