using System;using System.Drawing;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* a short notice at the bottom of the window after Ctrl+S (owner, 28 November 2026: "bat kapag nag ctrl s ako walang nagsasave or di ko
   man lang nakikita nagsave or hindi nagsave"): saved (teal) or not saved (red), whichever tab is open; it goes away by itself */
sealed class SaveToast:Form {
 static SaveToast last;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000/* WS_EX_NOACTIVATE */;return p;}}
 /* drawn by the toast itself, not by a Label: the app theme restyled the label and the notice came out white on light grey (owner,
    30 November 2026: "di mabasa") */
 readonly string message;readonly Color back;readonly Font font=new Font(ReportPaperScope.Font,10f,FontStyle.Bold);
 SaveToast(string text,bool ok){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;
  back=ok?Color.FromArgb(22,92,80):Color.FromArgb(160,36,30);BackColor=back;message=(ok?"\u2714  ":"\u2716  ")+text;
  Size size;using(var g=CreateGraphics())size=TextRenderer.MeasureText(g,message,font,new Size(760,0),TextFormatFlags.WordBreak);ClientSize=new Size(Math.Min(800,size.Width+34),size.Height+22);
  var timer=new Timer{Interval=ok?3500:7000};timer.Tick+=(s,e)=>{timer.Stop();timer.Dispose();Close();};Shown+=(s,e)=>timer.Start();Click+=(s,e)=>Close();}
 protected override void OnPaintBackground(PaintEventArgs e){using(var br=new SolidBrush(back))e.Graphics.FillRectangle(br,ClientRectangle);}
 protected override void OnPaint(PaintEventArgs e){TextRenderer.DrawText(e.Graphics,message,font,new Rectangle(16,11,ClientSize.Width-32,ClientSize.Height-22),Color.White,back,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);}
 /* the app theme must leave the toast's colours alone */
 protected override void OnBackColorChanged(EventArgs e){if(BackColor!=back&&back!=Color.Empty){BackColor=back;return;}base.OnBackColorChanged(e);}
 protected override void Dispose(bool disposing){if(disposing)font.Dispose();base.Dispose(disposing);}
 internal static void Show(Control near,string text,bool ok){try{var owner=near==null?null:near.FindForm();while(owner!=null&&!owner.TopLevel&&owner.Parent!=null)owner=owner.Parent.FindForm()??owner;if(owner==null||owner.IsDisposed||!owner.Visible)return;
   if(last!=null&&!last.IsDisposed)last.Close();var t=new SaveToast(text,ok);var b=owner.RectangleToScreen(owner.ClientRectangle);t.Location=new Point(b.Left+(b.Width-t.Width)/2,b.Bottom-t.Height-28);last=t;t.Show(owner);}catch(Exception){}}
}
}
