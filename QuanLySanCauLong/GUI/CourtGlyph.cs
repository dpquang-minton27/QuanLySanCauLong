using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuanLySanCauLong.GUI
{
    internal sealed class CourtGlyph : Control
    {
        private readonly Color line;

        internal CourtGlyph(Color line)
        {
            this.line=line;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|
                ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (ClientSize.Width<10 || ClientSize.Height<10) return;
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float w=Math.Min(ClientSize.Width-6, (ClientSize.Height-10)*1.8f);
            float h=w/1.8f;
            float x=(ClientSize.Width-w)/2, y=(ClientSize.Height-h)/2;
            using (var pen=new Pen(line,Math.Max(1.2f,w/42)))
            {
                g.DrawRectangle(pen,x,y,w,h);
                g.DrawLine(pen,x+w/2,y,x+w/2,y+h);
                g.DrawLine(pen,x+w*.31f,y,x+w*.31f,y+h);
                g.DrawLine(pen,x+w*.69f,y,x+w*.69f,y+h);
                g.DrawLine(pen,x,y+h/2,x+w*.31f,y+h/2);
                g.DrawLine(pen,x+w*.69f,y+h/2,x+w,y+h/2);
                g.DrawLine(pen,x,y+h*.14f,x+w,y+h*.14f);
                g.DrawLine(pen,x,y+h*.86f,x+w,y+h*.86f);
            }
        }
    }
}
