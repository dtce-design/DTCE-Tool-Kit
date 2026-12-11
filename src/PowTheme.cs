using System.Drawing;using System.Windows.Forms;
namespace BeamScheduleFormatter {
class PowCard:Panel {
 public PowCard(){DoubleBuffered=true;ResizeRedraw=true;BackColor=ModernUi.Surface;Padding=new Padding(16);Margin=new Padding(0,0,16,16);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  if(Width<3||Height<3)return;
  /* mock-up card: white, 14 px corners, no outline, on the grey page */var back=Parent==null?PowTheme.Background:Parent.BackColor;using(var b=new SolidBrush(back))e.Graphics.FillRectangle(b,ClientRectangle);using(var path=ModernUi.Rounded(new RectangleF(0,0,Width,Height),14))using(var f=new SolidBrush(ModernUi.Surface))e.Graphics.FillPath(f,path);
 }
}
}
