using System;
using QuanLySanCauLong.Helpers;
using static QuanLySanCauLong.DAL.DatabaseHelper;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using QuanLySanCauLong.Models;
using QuanLySanCauLong.XML;

namespace QuanLySanCauLong.GUI
{
    internal sealed class FrmQuanLyXML : PageView
    {
        private readonly ComboBox entityBox = Ui.Combo(147);
        private readonly TextBox expression = Ui.Text(575);
        private readonly TextBox xml = Editor(false);
        private readonly TextBox xsd = Editor(true);
        private readonly TextBox output = Editor(true);
        private readonly Button sync;
        private readonly Button html;
        private readonly Button export;
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        private XmlDocument baseline;

        internal FrmQuanLyXML() : base("Quản lý XML")
        {
            entityBox.Items.AddRange(Entity.Workspace);
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Field("Bảng dữ liệu", entityBox),
                Ui.Button("Lấy từ SQL / Làm mới", () => { if (Discard()) Reload(); }, true),
                Ui.Button("Mở XML để kiểm tra", Import), Ui.Button("Kiểm tra XSD", ValidateCurrentXml)));
            sync = Ui.Button("Đồng bộ vào SQL", Sync, true);
            html = Ui.Button("HTML kết quả XPath", Html);
            export = Ui.Button("Lưu XML", Export);
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Field("Biểu thức XPath 1.0", expression)));
            Ui.AddRow(PageLayout, Ui.Bar(Ui.Button("Chạy XPath", Query), html, sync, export));
            Ui.AddRow(PageLayout, Results);
            AddTab("Nội dung XML", xml);
            AddTab("Lược đồ XSD", xsd);
            AddTab("Kết quả / Lỗi", output);
            var audit=Ui.Grid();
            var panel=Ui.Stack();
            Ui.AddRow(panel,Ui.Bar(Ui.Button("Đọc nhật ký đồng bộ",()=>Ui.Bind(audit,Read(cn=>{
                SessionManager.Require(cn,null,true);
                return Table(cn,null,@"SELECT TOP(100) TaoLuc,HanhDong,DoiTuong,TaiKhoan FROM dbo.NhatKyHeThong
                    WHERE HanhDong LIKE N'%đồng bộ%' OR HanhDong LIKE N'%nhập%' ORDER BY TaoLuc DESC,Id DESC");
            })))));
            Ui.AddRow(panel,audit,true);
            AddTab("Nhật ký",panel);
            Ui.AddRow(PageLayout, tabs, true);
            entityBox.SelectedIndex = 0;
            entityBox.SelectionChangeCommitted += (s, e) =>
            {
                Ui.Guard(() =>
                {
                    if (Discard()) Reload();
                    else entityBox.SelectedItem = loaded;
                });
            };
            Reload();
        }

        private Entity loaded;
        private Entity Current => (Entity)entityBox.SelectedItem;

        private static TextBox Editor(bool readOnly)
        {
            return new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = readOnly, WordWrap = false,
                ScrollBars = ScrollBars.Both, Font = new System.Drawing.Font("Consolas", 10), MaxLength = 16 * 1024 * 1024,
                AcceptsReturn = true, AcceptsTab = true };
        }

        internal static void ShowEditorText(TextBox editor, string text)
        {
            // Native multiline edit controls require CRLF to display a line break.
            editor.Text = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
        }

        private void AddTab(string title, Control editor)
        {
            var tab = new TabPage(title);
            tab.Controls.Add(editor);
            tabs.TabPages.Add(tab);
        }

        internal bool ConfirmDiscard() => Discard();

        private bool Discard()
            => !xml.Modified || Ui.Confirm("Bỏ các thay đổi XML đang hiển thị?");

        private void Reload()
        {
            var entity = Current;
            XmlDocument snapshot;
            string schema;
            try
            {
                snapshot = DataSyncService.Snapshot(entity);
                schema = File.ReadAllText(XmlHelper.Asset("Schema", entity.Name + ".xsd"));
            }
            catch
            {
                if (loaded != null) entityBox.SelectedItem = loaded;
                throw;
            }
            baseline = snapshot;
            loaded = entity;
            xml.Text = XmlHelper.Text(baseline);
            xml.Modified = false;
            xml.ReadOnly = !entity.Editable;
            sync.Enabled = entity.Editable;
            html.Enabled = export.Enabled = entity != Entity.Accounts;
            ShowEditorText(xsd, schema);
            expression.Text = "/" + entity.Root + "/" + entity.Name;
            output.Clear();
            Results.Text = entity.Editable ? "Có thể chỉnh sửa XML và đồng bộ; xóa phần tử để xóa bản ghi." :
                "Bảng chỉ đọc. Thực hiện nghiệp vụ tại màn hình tương ứng.";
            tabs.SelectedIndex = 0;
        }

        private void Import()
        {
            if (!Discard()) return;
            using (var dialog = new OpenFileDialog { Filter = "Tệp XML (*.xml)|*.xml", CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (new FileInfo(dialog.FileName).Length > 16 * 1024 * 1024)
                    throw new InvalidOperationException("Tệp quá lớn. Giới hạn 16 MiB.");
                ShowEditorText(xml, File.ReadAllText(dialog.FileName));
                xml.Modified = true;
                baseline = null;
                sync.Enabled = false;
                Results.Text = "Đã mở bản kiểm tra. Để đồng bộ, hãy lấy XML từ SQL rồi sửa trực tiếp trên bản đó.";
                tabs.SelectedIndex = 0;
            }
        }

        private XmlDocument ReadValidatedXml()
        {
            try
            {
                var doc = XmlHelper.Read(xml.Text);
                XsdValidator.Validate(Current, doc);
                return doc;
            }
            catch (Exception error)
            {
                ShowEditorText(output, error.Message);
                tabs.SelectedIndex = 2;
                Results.Text = "XML không hợp lệ.";
                throw;
            }
        }

        private void ValidateCurrentXml()
        {
            ReadValidatedXml();
            output.Text = "XML hợp lệ theo " + Current.Name + ".xsd.";
            Results.Text = output.Text;
            tabs.SelectedIndex = 2;
        }

        private XmlNodeList Select(XmlDocument doc)
        {
            try { return doc.SelectNodes(expression.Text.Trim()); }
            catch (System.Xml.XPath.XPathException error)
            {
                ShowEditorText(output, error.Message);
                tabs.SelectedIndex = 2;
                Results.Text = "XPath không hợp lệ hoặc không trả về tập nút.";
                throw;
            }
        }

        private void Query()
        {
            var matches = Select(ReadValidatedXml());
            ShowEditorText(output, string.Join(Environment.NewLine + Environment.NewLine,
                matches.Cast<XmlNode>().Select(n => n.OuterXml)));
            Results.Text = matches.Count + " nút phù hợp";
            if (matches.Count == 0) output.Text = "Không tìm thấy nút phù hợp.";
            tabs.SelectedIndex = 2;
        }

        private void Html()
        {
            var doc = ReadValidatedXml();
            var subset = XmlHelper.Subset(Current, doc, Select(doc));
            XsltHelper.Open(XsltHelper.Transform(Current, subset));
        }

        private void Export() => Ui.Info("Đã lưu XML tại\n" + DataSyncService.Export(Current, ReadValidatedXml()));

        private void Sync()
        {
            var draft = ReadValidatedXml();
            if (!Ui.Confirm("Đồng bộ danh mục này vào SQL? Các bản ghi đã bỏ khỏi bản XML sẽ bị yêu cầu xóa.")) return;
            Ui.Done(DataSyncService.Synchronize(Current, baseline, draft), "Đã đồng bộ.");
            Reload();
        }
    }
}
