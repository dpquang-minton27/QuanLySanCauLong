using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Helpers;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmLichDatSan : PageView
    {
        private readonly DateTimePicker date=Ui.Date(DateTime.Today);
        private readonly ComboBox courtFilter=Ui.Combo(157);
        private readonly ComboBox stateFilter=Ui.Choices(151,"","DaDat","DangSuDung","ChoThanhToan","HoanThanh","DaHuy");
        private readonly DataGridView grid=Ui.Grid();
        private readonly Action<string,string,DateTime?> open;
        private static readonly Color Free=ColorTranslator.FromHtml("#DCFCE7");
        private static readonly Color Booked=ColorTranslator.FromHtml("#DBEAFE");
        private static readonly Color Occupied=ColorTranslator.FromHtml("#FFEDD5");
        private static readonly Color Muted=ColorTranslator.FromHtml("#E2E8F0");
        private static readonly Color Cancelled=ColorTranslator.FromHtml("#FEE2E2");
        private OperatingHours hours;
        private DateTime clockAtLoad;
        private readonly System.Diagnostics.Stopwatch elapsedClock=new System.Diagnostics.Stopwatch();
        private DateTime CurrentTime => clockAtLoad+elapsedClock.Elapsed;
        private static readonly Color Pending=ColorTranslator.FromHtml("#FEF3C7");

        internal FrmLichDatSan(Action<string,string,DateTime?> open) : base("Lịch sử dụng sân")
        {
            this.open=open;
            clockAtLoad=DatSanBUS.ServerNow();
            elapsedClock.Restart();
            date.Value=clockAtLoad.Date;
            stateFilter.Items[0]=new Ui.Choice("","Đang hiển thị");
            stateFilter.SelectedIndex=0;
            Ui.Fill(courtFilter,SanCauLongBUS.Search("","",null,null),"MaSan","TenSan","Tất cả sân");
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Button("‹",()=>ChangeDay(-1)),Ui.Field("Ngày chơi",date),
                Ui.Button("›",()=>ChangeDay(1)),Ui.Button("Hôm nay",()=>date.Value=DatSanBUS.ServerNow().Date),
                Ui.Field("Sân",courtFilter),Ui.Field("Trạng thái",stateFilter)));
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Button("Đặt sân mới",()=>open(null,
                string.IsNullOrEmpty(Ui.ChoiceValue(courtFilter)) ? null : Ui.ChoiceValue(courtFilter),
                EarliestSlot()),true),
                Ui.Button("Làm mới",LoadData),Ui.Button("Mở ô đã chọn",OpenCell)));
            Ui.AddRow(PageLayout,Ui.Bar(Key("Còn trống",Free),Key("Đã đặt",Booked),Key("Đang sử dụng",Occupied),
                Key("Chờ thanh toán",Pending),Key("Hoàn thành / Bảo trì",Muted),Key("Đã hủy",Cancelled)));
            Ui.AddRow(PageLayout,Results);
            grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;
            grid.SelectionMode=DataGridViewSelectionMode.CellSelect;
            grid.RowTemplate.Height=56;
            grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            Ui.AddRow(PageLayout,grid,true);
            grid.CellDoubleClick+=(s,e)=>{ if(e.RowIndex>=0 && e.ColumnIndex>0) Ui.Guard(OpenCell); };
            grid.CellPainting+=PaintTimeMarker;
            date.ValueChanged+=(s,e)=>Ui.Guard(LoadData);
            courtFilter.SelectionChangeCommitted+=(s,e)=>Ui.Guard(LoadData);
            stateFilter.SelectionChangeCommitted+=(s,e)=>Ui.Guard(LoadData);
            var timer=new Timer { Interval=60000 };
            timer.Tick+=(s,e)=>RefreshClockMarker();
            timer.Start();
            Disposed+=(s,e)=>timer.Dispose();
            LoadData();
        }

        private void ChangeDay(int offset)
        {
            DateTime next=date.Value.Date.AddDays(offset);
            if(next>=date.MinDate && next<=date.MaxDate) date.Value=next;
        }

        private static Label Key(string title,Color color)
        {
            var badge=Ui.Badge(title,Ui.Ink);
            badge.BackColor=color;
            return badge;
        }

        private void LoadData()
        {
            var day=date.Value.Date;
            clockAtLoad=DatSanBUS.ServerNow();
            elapsedClock.Restart();
            hours=VanHanhBUS.Hours(day);
            grid.SuspendLayout();
            try
            {
                grid.Rows.Clear();
                grid.Columns.Clear();
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText="Sân",Width=154,Frozen=true,
                    SortMode=DataGridViewColumnSortMode.NotSortable });
                if (hours.Closed) { Results.Text="Cơ sở chưa mở cửa ngày đã chọn."; return; }
                for(var t=hours.Open;t<hours.Close;t+=hours.Step)
                {
                    var end=t+hours.Step<hours.Close ? t+hours.Step : hours.Close;
                    grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText=t.ToString(@"hh\:mm"),
                        Width=Math.Max(64,(int)(114*(end-t).TotalMinutes/hours.Step.TotalMinutes)),Tag=day+t,
                        SortMode=DataGridViewColumnSortMode.NotSortable });
                }
                var rows=DatSanBUS.Timeline(day).AsEnumerable().ToLookup(row=>row.Field<string>("MaSan"));
                var courts=SanCauLongBUS.Search("","",null,null).AsEnumerable()
                    .Where(row=>Ui.ChoiceValue(courtFilter)=="" || row.Field<string>("MaSan")==Ui.ChoiceValue(courtFilter)).ToArray();
                foreach (var row in courts)
                {
                    string court=row.Field<string>("MaSan");
                    bool repair=row.Field<string>("TrangThai")=="BaoTri";
                    var line=grid.Rows[grid.Rows.Add(court+" · "+row["TenSan"])];
                    line.Tag=court;
                    string previous=null;
                    for(int col=1;col<grid.Columns.Count;col++)
                    {
                        var begin=(DateTime)grid.Columns[col].Tag;
                        var cell=line.Cells[col];
                        var matches=rows[court].Where(r=>BookingRules.Overlaps(begin,EndOfCell(begin),
                            r.Field<DateTime>("ThoiGianBatDau"),r.Field<DateTime>("ThoiGianKetThuc"))).ToArray();
                        string filter=Ui.ChoiceValue(stateFilter);
                        var visible=matches.Where(r=>filter.Length==0 ? DisplayState(r)!="DaHuy" : DisplayState(r)==filter).ToArray();
                        var hit=visible.FirstOrDefault();
                        bool blocked=matches.Any(r=>r.Field<string>("TrangThai")!="DaHuy");
                        if(hit==null)
                        {
                            bool elapsed=begin<CurrentTime;
                            bool shortSlot=EndOfCell(begin)-begin<hours.Step;
                            cell.Value=repair ? "Bảo trì" : blocked ? "Đã có lịch" : elapsed ? "Đã qua" : shortSlot ? "Khung lẻ" : "";
                            cell.Tag=!repair && !blocked && !elapsed && !shortSlot;
                            SetColor(cell,repair || blocked || elapsed || shortSlot ? Muted : Free);
                            previous=null;
                            continue;
                        }
                        string state=hit.Field<string>("TrangThai"), id=hit.Field<string>("MaDatSan");
                        cell.Tag=visible.Length>1 ? (object)visible : id;
                        if(previous!=id) cell.Value=Convert.ToString(hit["TenKhach"])+"\n"+id;
                        previous=id;
                        cell.ToolTipText=id+" · "+hit["TenKhach"]+"\n"+hit.Field<DateTime>("ThoiGianBatDau").ToString("HH:mm")+
                            " – "+hit.Field<DateTime>("ThoiGianKetThuc").ToString("HH:mm")+" · "+Models.Labels.Display(state)+
                            "\n"+Convert.ToDecimal(hit["TongTien"]).ToString("N0",Ui.Vi)+" đ";
                        bool waiting=state=="DangSuDung" && !hit.IsNull("KetThucSuDung");
                        if (waiting) cell.ToolTipText+=" · Chờ thanh toán";
                        if(visible.Length>1)
                        {
                            cell.Value=visible.Length+" phiếu";
                            cell.ToolTipText=string.Join(Environment.NewLine,visible.Select(r=>r["TenKhach"]+" · "+
                                r.Field<DateTime>("ThoiGianBatDau").ToString("HH:mm")+"–"+r.Field<DateTime>("ThoiGianKetThuc").ToString("HH:mm")));
                        }
                        SetColor(cell,state=="DaHuy" ? Cancelled : waiting ? Pending : state=="DangSuDung" ? Occupied : state=="DaDat" ? Booked : Muted);
                    }
                }
                grid.CurrentCell=null;
                Results.Text=courts.Length==0 ? "Không có sân phù hợp." : courts.Length+" sân · Nhấp đúp để mở lịch hoặc đặt khung trống.";
            }
            finally { grid.ResumeLayout(); }
        }

        private static void SetColor(DataGridViewCell cell,Color color)
        {
            cell.Style.BackColor=color;
            cell.Style.SelectionBackColor=ControlPaint.Dark(color,.06f);
        }

        private void PaintTimeMarker(object sender,DataGridViewCellPaintingEventArgs e)
        {
            if(e.ColumnIndex<=0 || !(grid.Columns[e.ColumnIndex].Tag is DateTime begin)) return;
            var now=CurrentTime;
            var end=EndOfCell(begin);
            if(now<begin || now>=end) return;
            e.Paint(e.ClipBounds,DataGridViewPaintParts.All);
            float x=e.CellBounds.X+(float)((now-begin).TotalMinutes/(end-begin).TotalMinutes)*e.CellBounds.Width;
            using(var pen=new Pen(Color.Firebrick,2)) e.Graphics.DrawLine(pen,x,e.CellBounds.Top,x,e.CellBounds.Bottom);
            e.Handled=true;
        }

        private static string DisplayState(DataRow row)
            => row.Field<string>("TrangThai")=="DangSuDung" && !row.IsNull("KetThucSuDung") ?
                "ChoThanhToan" : row.Field<string>("TrangThai");

        private DateTime EndOfCell(DateTime begin)
        {
            DateTime close=begin.Date+hours.Close;
            return begin+hours.Step<close ? begin+hours.Step : close;
        }

        private DateTime EarliestSlot()
        {
            var now=DatSanBUS.ServerNow();
            var day=date.Value.Date;
            var configuration=VanHanhBUS.Hours(day);
            if(configuration.Closed || day<now.Date)
                throw new InvalidOperationException("Chọn ngày mở cửa và chưa qua.");
            var start=day+configuration.Open;
            while(start<now) start+=configuration.Step;
            if(start+configuration.Step>day+configuration.Close)
                throw new InvalidOperationException("Hôm nay không còn khung đủ thời lượng.");
            return start;
        }

        private void RefreshClockMarker()
        {
            var now=CurrentTime;
            if (date.Value.Date==now.Date)
                foreach(DataGridViewRow row in grid.Rows)
                    for(int i=1;i<row.Cells.Count;i++)
                    {
                        var cell=row.Cells[i];
                        if(Equals(cell.Tag,true) && (DateTime)grid.Columns[i].Tag<now)
                        {
                            cell.Tag=false;
                            cell.Value="Đã qua";
                            SetColor(cell,Muted);
                        }
                    }
            grid.Invalidate();
        }

        private void OpenCell()
        {
            var cell=grid.CurrentCell;
            if(cell==null || cell.ColumnIndex==0) throw new InvalidOperationException("Chọn một ô thời gian.");
            string court=(string)grid.Rows[cell.RowIndex].Tag;
            if(cell.Tag is string id) open(id,court,null);
            else if(cell.Tag is DataRow[] choices)
            {
                var menu=new ContextMenuStrip();
                foreach(var row in choices)
                    menu.Items.Add(row["TenKhach"]+" · "+row.Field<DateTime>("ThoiGianBatDau").ToString("HH:mm"),null,
                        (s,e)=>open(row.Field<string>("MaDatSan"),court,null));
                menu.Closed+=(s,e)=>menu.Dispose();
                var bounds=grid.GetCellDisplayRectangle(cell.ColumnIndex,cell.RowIndex,true);
                menu.Show(grid,new Point(bounds.Left,bounds.Bottom));
            }
            else if(Equals(cell.Tag,true))
            {
                var begin=(DateTime)grid.Columns[cell.ColumnIndex].Tag;
                if(begin<DatSanBUS.ServerNow())
                    throw new InvalidOperationException("Khung giờ đã qua theo giờ cơ sở dữ liệu.");
                open(null,court,begin);
            }
            else throw new InvalidOperationException("Khung giờ này không khả dụng.");
        }
    }
}
