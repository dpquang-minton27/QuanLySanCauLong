using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using QuanLySanCauLong.BUS;
using QuanLySanCauLong.Models;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmNhapDuLieu : PageView
    {
        private readonly ComboBox kind=Ui.Combo(220);
        private readonly DataGridView grid=Ui.Grid();
        private readonly TextBox reference=Ui.Text(350);
        private DataTable pending;
        private Entity EntityType => (Entity)kind.SelectedItem;

        internal FrmNhapDuLieu() : base("Nhập dữ liệu thực tế")
        {
            kind.Items.AddRange(NhapDuLieuBUS.Entities);
            kind.SelectedIndex=0;
            kind.SelectedIndexChanged+=(s,e)=> { pending=null; grid.DataSource=null; Results.Text="Chọn tệp để xem trước."; };
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Field("Loại dữ liệu",kind),Ui.Field("Mã đối soát nội bộ",reference)));
            Ui.AddRow(PageLayout,Ui.Bar(Ui.Button("Chọn tệp",Open,true),Ui.Button("Ánh xạ và nhập",Commit),
                Ui.Button("Mẫu trống",Templates)));
            Ui.AddRow(PageLayout,Results);
            Ui.AddRow(PageLayout,grid,true);
        }

        private void Templates()
        {
            string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Templates");
            if(!Directory.Exists(dir)) throw new InvalidOperationException("Thiếu thư mục Templates của bản cài.");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir){UseShellExecute=true});
        }

        private void Open()
        {
            using(var dialog=new OpenFileDialog{Filter="Excel, CSV hoặc XML|*.xlsx;*.csv;*.xml"})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                pending=null;
                grid.DataSource=null;
                Results.Text="Đang đọc tệp dữ liệu.";
                try
                {
                    pending=NhapDuLieuBUS.ReadFile(dialog.FileName,EntityType);
                    Ui.Bind(grid,pending);
                    Count(pending);
                }
                catch
                {
                    pending=null;
                    grid.DataSource=null;
                    Results.Text="Chưa có dữ liệu xem trước. Chọn lại tệp.";
                    throw;
                }
            }
        }

        private void Commit()
        {
            if(pending==null) throw new InvalidOperationException("Chọn tệp trước.");
            string source=reference.Text.Trim();
            if(source.Length<1 || source.Length>250) throw new InvalidOperationException("Nhập mã đối soát (không chứa thông tin cá nhân).");
            var e=EntityType;
            using(var d=new RecordDialog{Text="Ánh xạ cột và kiểm tra",Height=660})
            {
                var choices=e.Fields.Select(field=>
                {
                    var box=Ui.Choices(300,pending.Columns.Cast<DataColumn>().Select(x=>x.ColumnName).ToArray());
                    Ui.Select(box,field);
                    d.Add(field,box);
                    return box;
                }).ToArray();
                d.Actions(()=>
                {
                    var xml=NhapDuLieuBUS.Validate(e,pending,choices.Select(Ui.ChoiceValue).ToArray());
                    NhapDuLieuBUS.Import(e,xml,source,validateOnly:true);
                    if(!Ui.Confirm("XSD và kiểm tra SQL đạt. Xác nhận quyền sử dụng dữ liệu và nhập " + pending.Rows.Count + " dòng?")) return;
                    int count=NhapDuLieuBUS.Import(e,xml,source);
                    Results.Text="Đã ghi " + count + " dòng. Mã đối soát " + source;
                    pending=null;
                    d.DialogResult=DialogResult.OK;
                });
                if (d.ShowDialog(this)!=DialogResult.OK) return;
            }
            OfferResultFile();
        }

        private void OfferResultFile()
        {
            try
            {
                using(var save=new SaveFileDialog{Filter="Báo cáo văn bản|*.txt",FileName="KetQuaNhap.txt"})
                    if(save.ShowDialog(this)==DialogResult.OK) File.WriteAllText(save.FileName,Results.Text);
            }
            catch(Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Ui.Info(Results.Text + Environment.NewLine + "Không lưu được báo cáo văn bản. Dữ liệu đã được ghi vào SQL. " + error.Message);
            }
        }
    }
}
