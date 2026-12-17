using System;
using System.Data;
using System.Windows.Forms;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmHoaDon : PageView
    {
        private readonly DataGridView payable = Ui.Grid();
        private readonly DataGridView invoices = Ui.Grid();
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        private readonly TextBox search = Ui.Text(220);
        private readonly Label paymentSummary=Ui.Label("",17,true);
        private readonly Label pendingCount = Ui.Label("");

        internal FrmHoaDon() : base("Hóa đơn")
        {
            var pending = Ui.Stack();
            Ui.AddRow(pending,Ui.Bar(Ui.Button("Xác nhận kết thúc",Finish),Ui.Button("Xác nhận thanh toán",Pay,true),
                Ui.Button("Chi tiết giá",PriceDetails),Ui.Button("Làm mới",RefreshPending)));
            paymentSummary.ForeColor=Ui.Green;
            Ui.AddRow(pending,paymentSummary);
            Ui.AddRow(pending, pendingCount);
            Ui.AddRow(pending, payable, true);
            var paid = Ui.Stack();
            Ui.AddRow(paid, Ui.Bar(Ui.Field("Tìm mã, khách hàng hoặc sân", search)));
            Ui.AddRow(paid, Ui.Bar(Ui.Button("Tìm / làm mới", RefreshInvoices, true), Ui.Button("Xem chi tiết", ShowDetail),
                Ui.Button("Xuất XML hóa đơn", Export), Ui.Button("Mở HTML / In", Html),Ui.Button("HTML danh sách",HtmlList)));
            Ui.AddRow(paid, Results);
            Ui.AddRow(paid, invoices, true);
            var waitTab = new TabPage("Chờ thanh toán");
            waitTab.Controls.Add(pending);
            tabs.TabPages.Add(waitTab);
            var paidTab = new TabPage("Đã thanh toán");
            paidTab.Controls.Add(paid);
            tabs.TabPages.Add(paidTab);
            Ui.AddRow(PageLayout, tabs, true);
            invoices.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Ui.Guard(ShowDetail); };
            payable.SelectionChanged+=(s,e)=>{
                var row=payable.CurrentRow?.DataBoundItem as DataRowView;
                paymentSummary.Text=row==null ? "" : Convert.ToDecimal(row["TongTien"]).ToString("N0",Ui.Vi)+" đ · "+row["TenKhach"];
            };
            RefreshPending();
            RefreshInvoices();
        }

        private void RefreshPending()
        {
            var table = HoaDonBUS.Payable();
            Ui.Bind(payable, table);
            pendingCount.Text = table.Rows.Count == 0 ? "Chưa có phiếu chờ thanh toán." : table.Rows.Count+" phiếu đang sử dụng hoặc chờ thanh toán";
        }

        private void RefreshInvoices()
        {
            var table = HoaDonBUS.SearchDisplay(search.Text.Trim());
            Ui.Bind(invoices, table);
            Count(table);
        }

        private void Pay()
        {
            var row = Ui.Selected(payable);
            string id = (string)row["MaDatSan"];
            if ((string)row["TrangThai"]!="Chờ thanh toán")
                throw new InvalidOperationException("Xác nhận kết thúc sử dụng trước khi thanh toán.");
            string total = Convert.ToDecimal(row["TongTien"]).ToString("N0", Ui.Vi);
            if (!Ui.Confirm("Xác nhận đã thu " + total + " đ của " + row["TenKhach"] + " cho phiếu " + id + "?")) return;
            var result = HoaDonBUS.Pay(id);
            Ui.Done(result, "Đã lập hóa đơn");
            RefreshPending();
            search.Text = result.Id;
            tabs.SelectedIndex = 1;
            RefreshInvoices();
        }

        private void Finish()
        {
            string id=(string)Ui.Selected(payable)["MaDatSan"];
            if (!Ui.Confirm("Xác nhận kết thúc sử dụng sân cho phiếu "+id+"?")) return;
            Ui.Done(DatSanBUS.Finish(id),"Đã kết thúc sử dụng.");
            RefreshPending();
        }

        private void PriceDetails()
        {
            string id=(string)Ui.Selected(payable)["MaDatSan"];
            using (var dialog=new Form { Text="Chi tiết giá · "+id,Width=650,Height=320,StartPosition=FormStartPosition.CenterParent })
            {
                var grid=Ui.Grid();
                dialog.Controls.Add(grid);
                Ui.Bind(grid,DatSanBUS.PriceDetails(id));
                dialog.ShowDialog(this);
            }
        }

        private string SelectedId() => (string)Ui.Selected(invoices)["MaHD"];

        private void Export() => Ui.Info("Đã lưu hóa đơn XML tại\n" + HoaDonBUS.ExportDetail(SelectedId()));

        private void HtmlList()
        {
            string filter=search.Text.Trim();
            var data=HoaDonBUS.SearchDisplay(filter);
            var xml=XmlHelper.FromTable(Entity.InvoiceListReport,data);
            XsltHelper.Open(XsltHelper.Transform(Entity.InvoiceListReport,xml,filter:filter));
        }

        private void Html()
        {
            string id = SelectedId();
            XsltHelper.Open(XsltHelper.Transform(Entity.InvoiceDetail, HoaDonBUS.Detail(id), id));
        }

        private void ShowDetail()
        {
            string id = SelectedId();
            var table = XmlHelper.ToTable(Entity.InvoiceDetail, HoaDonBUS.Detail(id));
            using (var dialog = new RecordDialog { Text = "Hóa đơn " + id, Height = 560 })
            {
                foreach (string field in Entity.InvoiceDetail.Fields)
                    dialog.Add(Labels.Columns[field], Ui.Label(Convert.ToString(table.Rows[0][field]), 10, true));
                dialog.ShowDialog(this);
            }
        }
    }
}
