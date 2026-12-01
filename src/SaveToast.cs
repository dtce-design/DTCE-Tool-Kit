using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* a short notice at the bottom of the window after Ctrl+S (owner, 28 November 2026: "bat kapag nag ctrl s ako walang nagsasave or di ko
   man lang nakikita nagsave or hindi nagsave"): saved (teal) or not saved (red), whichever tab is open; it goes away by itself.
   Animated (owner, 1 December 2026: "lagyan naman ng animation na nagsasave na tapos successful"): while the project is being written a
   spinner turns beside "Saving…" (Begin); the same notice then turns into the result - a check mark drawn stroke by stroke for saved, a cross
   for not saved - fades in when it appears and fades out when it goes */
sealed class SaveToast:Form {
 static SaveToast last;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000/* WS_EX_NOACTIVATE */;return p;}}
 /* drawn by the toast itself, not by a Label: the app theme restyled the label and the notice came out white on light grey (owner,
    30 November 2026: "di mabasa") */
 string message;Color back;bool busy,ok;readonly Font font=ReportPaperScope.MakeFont(10f,FontStyle.Bold);
 readonly Timer anim=new Timer{Interval=30};Timer life;DateTime started=DateTime.Now,finished;float spin;Form owner;
 static readonly Color Busy=Color.FromArgb(34,58,84),Good=Color.FromArgb(22,92,80),Bad=Color.FromArgb(160,36,30);
 const int Icon=22,Pad=14;
 SaveToast(string text,bool busy,bool ok){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;Opacity=0;
  Set(text,busy,ok);anim.Tick+=(s,e)=>Step();Click+=(s,e)=>{if(!this.busy)Close();};}
 void Set(string text,bool busy,bool ok){this.busy=busy;this.ok=ok;message=text;back=busy?Busy:ok?Good:Bad;BackColor=back;finished=DateTime.Now;
  Size size;using(var g=CreateGraphics())size=TextRenderer.MeasureText(g,message,font,new Size(720,0),TextFormatFlags.WordBreak);
  ClientSize=new Size(Math.Min(800,size.Width+Pad*3+Icon+4),Math.Max(Icon+20,size.Height+22));
  if(life!=null){life.Stop();life.Dispose();life=null;}
  if(!busy){life=new Timer{Interval=ok?3500:7000};life.Tick+=(s,e)=>{life.Stop();fadingOut=true;};life.Start();}
  Place();Invalidate();}
 bool fadingOut;
 void Place(){if(owner==null||owner.IsDisposed)return;var b=owner.RectangleToScreen(owner.ClientRectangle);Location=new Point(b.Left+(b.Width-Width)/2,b.Bottom-Height-28);}
 void Step(){if(IsDisposed)return;spin=(spin+12)%360;
  if(fadingOut){Opacity=Math.Max(0,Opacity-0.08);if(Opacity<=0){anim.Stop();Close();return;}}else if(Opacity<1)Opacity=Math.Min(1,Opacity+0.15);
  Invalidate();}
 protected override void OnShown(EventArgs e){base.OnShown(e);anim.Start();}
 protected override void OnPaintBackground(PaintEventArgs e){using(var br=new SolidBrush(back))e.Graphics.FillRectangle(br,ClientRectangle);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var r=new RectangleF(Pad,(ClientSize.Height-Icon)/2f,Icon,Icon);
  if(busy){using(var track=new Pen(Color.FromArgb(70,255,255,255),2.6f))g.DrawEllipse(track,r);using(var arc=new Pen(Color.White,2.6f){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(arc,r,spin,100);}
  else{float t=(float)Math.Min(1,(DateTime.Now-finished).TotalMilliseconds/420.0);float ring=Math.Min(1,t*2f);
   using(var circle=new Pen(Color.White,2.2f))g.DrawArc(circle,r,-90,360*ring);
   if(t>0.4f){float k=(t-0.4f)/0.6f;using(var mark=new Pen(Color.White,2.6f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
     if(ok){var a=new PointF(r.X+r.Width*0.28f,r.Y+r.Height*0.53f);var m=new PointF(r.X+r.Width*0.45f,r.Y+r.Height*0.70f);var z=new PointF(r.X+r.Width*0.74f,r.Y+r.Height*0.34f);
      float first=Math.Min(1,k*2.4f);g.DrawLine(mark,a,Lerp(a,m,first));if(k>0.42f)g.DrawLine(mark,m,Lerp(m,z,Math.Min(1,(k-0.42f)/0.58f)));}
     else{float q=Math.Min(1,k);var p1=new PointF(r.X+r.Width*0.32f,r.Y+r.Height*0.32f);var p2=new PointF(r.X+r.Width*0.68f,r.Y+r.Height*0.68f);var p3=new PointF(r.X+r.Width*0.68f,r.Y+r.Height*0.32f);var p4=new PointF(r.X+r.Width*0.32f,r.Y+r.Height*0.68f);
      g.DrawLine(mark,p1,Lerp(p1,p2,q));g.DrawLine(mark,p3,Lerp(p3,p4,q));}}}}
  TextRenderer.DrawText(g,message,font,new Rectangle(Pad*2+Icon,11,ClientSize.Width-Pad*3-Icon,ClientSize.Height-22),Color.White,back,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter);}
 static PointF Lerp(PointF a,PointF b,float t){return new PointF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);}
 /* the app theme must leave the toast's colours alone */
 protected override void OnBackColorChanged(EventArgs e){if(BackColor!=back&&back!=Color.Empty){BackColor=back;return;}base.OnBackColorChanged(e);}
 protected override void Dispose(bool disposing){if(disposing){anim.Stop();anim.Dispose();if(life!=null)life.Dispose();font.Dispose();}base.Dispose(disposing);}
 static Form TopOf(Control near){var f=near==null?null:near.FindForm();while(f!=null&&!f.TopLevel&&f.Parent!=null)f=f.Parent.FindForm()??f;return f==null||f.IsDisposed||!f.Visible?null:f;}
 /* "Saving…" with a turning spinner while the project file is written; Show replaces it with the result */
 internal static void Begin(IWin32Window near,string text="Saving project…"){try{var owner=TopOf(near as Control);if(owner==null)return;
   if(last!=null&&!last.IsDisposed&&last.busy&&last.owner==owner){last.Set(text,true,true);return;}
   if(last!=null&&!last.IsDisposed)last.Close();var t=new SaveToast(text,true,true){owner=owner};t.Place();last=t;t.Show(owner);t.Refresh();}catch(Exception){}}
 /* after a save: a spinner nobody replaced with a result (a caller that shows no notice) fades out by itself */
 internal static void EndBusy(){try{var t=last;if(t==null||t.IsDisposed||!t.busy)return;var w=new Timer{Interval=1500};w.Tick+=(s,e)=>{w.Stop();w.Dispose();if(!t.IsDisposed&&t.busy)t.fadingOut=true;};w.Start();}catch(Exception){}}
 internal static void Show(Control near,string text,bool ok){try{var owner=TopOf(near);if(owner==null)return;
   /* the spinner of Begin turns into the result in place */
   if(last!=null&&!last.IsDisposed&&last.busy&&last.owner==owner){last.fadingOut=false;last.Set(text,false,ok);return;}
   if(last!=null&&!last.IsDisposed)last.Close();var t=new SaveToast(text,false,ok){owner=owner};t.Place();last=t;t.Show(owner);}catch(Exception){}}
}
}
