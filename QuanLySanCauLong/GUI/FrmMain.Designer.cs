using System.Drawing;
using System.Windows.Forms;

namespace QuanLySanCauLong.GUI
{
    partial class FrmMain
    {
        private FlowLayoutPanel nav;
        private FlowLayoutPanel header;
        private Panel content;
        private Label pageTitle;
        private Label facilityLabel;
        private Label identity;
        private Panel logoHost;

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.Font;
            Font = Ui.Font();
            ClientSize = new Size(1230, 680);
            MinimumSize = new Size(830, 600);
            StartPosition = FormStartPosition.CenterScreen;
            var sidebar = new Panel { Dock=DockStyle.Left, Width=224, BackColor=Ui.Dark };
            var brand = new Panel { Dock=DockStyle.Top, Height=104, Padding=new Padding(16,12,9,8) };
            logoHost=new Panel { Width=38,Dock=DockStyle.Left };
            logoHost.Controls.Add(new CourtGlyph(Ui.Mint) { Dock=DockStyle.Fill });
            var brandText = new Panel { Dock=DockStyle.Fill, Padding=new Padding(10,9,0,0) };
            var name = Ui.Label("Quản lý sân",16,true);
            name.Dock=DockStyle.Top;
            name.ForeColor=Color.White;
            facilityLabel = Ui.Label("",9);
            facilityLabel.Dock=DockStyle.Fill;
            facilityLabel.ForeColor=Ui.SideText;
            facilityLabel.AutoSize=false;
            facilityLabel.AutoEllipsis=true;
            brandText.Controls.Add(facilityLabel);
            brandText.Controls.Add(name);
            brand.Controls.Add(brandText);
            brand.Controls.Add(logoHost);
            nav = new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.TopDown,
                WrapContents=false, AutoScroll=true, Padding=new Padding(12,0,4,6) };
            identity = Ui.Label("",9,true);
            identity.AutoSize=false;
            identity.Dock=DockStyle.Bottom;
            identity.Height=50;
            identity.TextAlign=ContentAlignment.MiddleLeft;
            identity.Padding=new Padding(15,0,8,0);
            identity.ForeColor=Ui.SideText;
            sidebar.Controls.Add(nav);
            sidebar.Controls.Add(identity);
            sidebar.Controls.Add(brand);

            var top = new TableLayoutPanel { Dock=DockStyle.Top, Height=59, ColumnCount=2, RowCount=1,
                BackColor=Color.White, Padding=new Padding(22,7,14,4) };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pageTitle=Ui.Label("",12,true);
            pageTitle.Anchor=AnchorStyles.Left;
            top.Controls.Add(pageTitle,0,0);
            header=new FlowLayoutPanel { AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink,
                FlowDirection=FlowDirection.LeftToRight, WrapContents=false, Anchor=AnchorStyles.Right };
            top.Controls.Add(header,1,0);
            content=new Panel { Dock=DockStyle.Fill, BackColor=Ui.Page };
            Controls.Add(content);
            Controls.Add(top);
            Controls.Add(sidebar);
            ResumeLayout(false);
        }
    }
}
