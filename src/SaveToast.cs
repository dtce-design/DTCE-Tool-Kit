using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace BeamScheduleFormatter {
sealed class SaveToast:Form {
 static SaveToast last;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000/* WS_EX_NOACTIVATE */;return p;}}
 /* a small card in the middle of the window (owner, 1 December 2026: "pag ctrl s ko may animation na sana nag sasave, tapos confirmation,
    pangit yung nagpapakita sa baba ang haba haba ng text"): a large spinner with "Saving…", then a check mark with "Saved" and one short
    line - the file name and the time; never the long list of workspaces. Drawn by the card itself so the app theme cannot restyle it */
 string head,detail;Color back;bool busy,ok;
 readonly Font headFont=ReportPaperScope.MakeFont(13f,FontStyle.Bold),detailFont=ReportPaperScope.MakeFont(9f);
 readonly Timer anim=new Timer{Interval=30};Timer life,hold;DateTime started=DateTime.Now,finished;float spin;Form owner;bool fadingOut;
 static readonly Color Busy=Color.FromArgb(34,58,84),Good=Color.FromArgb(22,92,80),Bad=Color.FromArgb(160,36,30);
 const int Icon=46,W=300,H=158;
 SaveToast(bool busy,bool ok,string head,string detail){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;Opacity=0;ClientSize=new Size(W,H);
  using(var path=Rounded(new Rectangle(0,0,W,H),18))Region=new Region(path);
  Set(busy,ok,head,detail);anim.Tick+=(s,e)=>Step();Click+=(s,e)=>{if(!this.busy)fadingOut=true;};}
 static GraphicsPath Rounded(Rectangle r,int radius){var g=new GraphicsPath();int d=radius*2;g.AddArc(r.X,r.Y,d,d,180,90);g.AddArc(r.Right-d,r.Y,d,d,270,90);g.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);g.AddArc(r.X,r.Bottom-d,d,d,90,90);g.CloseFigure();return g;}
 void Set(bool busy,bool ok,string head,string detail){this.busy=busy;this.ok=ok;this.head=head;this.detail=detail??"";back=busy?Busy:ok?Good:Bad;BackColor=back;finished=DateTime.Now;if(busy)started=DateTime.Now;
  if(life!=null){life.Stop();life.Dispose();life=null;}
  if(!busy){life=new Timer{Interval=ok?2200:6000};life.Tick+=(s,e)=>{life.Stop();fadingOut=true;};life.Start();}
  Place();Invalidate();}
 void Place(){if(owner==null||owner.IsDisposed)return;var b=owner.RectangleToScreen(owner.ClientRectangle);Location=new Point(b.Left+(b.Width-Width)/2,b.Top+(b.Height-Height)/2);}
 void Step(){if(IsDisposed)return;spin=(spin+11)%360;
  if(fadingOut){Opacity=Math.Max(0,Opacity-0.08);if(Opacity<=0){anim.Stop();Close();return;}}else if(Opacity<0.96)Opacity=Math.Min(0.96,Opacity+0.16);
  Invalidate();}
 protected override void OnShown(EventArgs e){base.OnShown(e);anim.Start();}
 protected override void OnPaintBackground(PaintEventArgs e){using(var br=new SolidBrush(back))e.Graphics.FillRectangle(br,ClientRectangle);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;var r=new RectangleF((W-Icon)/2f,20,Icon,Icon);
  if(busy){using(var track=new Pen(Color.FromArgb(60,255,255,255),4f))g.DrawEllipse(track,r);using(var arc=new Pen(Color.White,4f){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(arc,r,spin,110);}
  else{float t=(float)Math.Min(1,(DateTime.Now-finished).TotalMilliseconds/520.0);float ring=Math.Min(1,t*2f);
   using(var circle=new Pen(Color.White,3.4f))g.DrawArc(circle,r,-90,360*ring);
   if(t>0.4f){float k=(t-0.4f)/0.6f;using(var mark=new Pen(Color.White,4.2f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
     if(ok){var a=new PointF(r.X+r.Width*0.28f,r.Y+r.Height*0.53f);var m=new PointF(r.X+r.Width*0.45f,r.Y+r.Height*0.70f);var z=new PointF(r.X+r.Width*0.74f,r.Y+r.Height*0.34f);
      float first=Math.Min(1,k*2.4f);g.DrawLine(mark,a,Lerp(a,m,first));if(k>0.42f)g.DrawLine(mark,m,Lerp(m,z,Math.Min(1,(k-0.42f)/0.58f)));}
     else{float q=Math.Min(1,k);var p1=new PointF(r.X+r.Width*0.33f,r.Y+r.Height*0.33f);var p2=new PointF(r.X+r.Width*0.67f,r.Y+r.Height*0.67f);var p3=new PointF(r.X+r.Width*0.67f,r.Y+r.Height*0.33f);var p4=new PointF(r.X+r.Width*0.33f,r.Y+r.Height*0.67f);
      g.DrawLine(mark,p1,Lerp(p1,p2,q));g.DrawLine(mark,p3,Lerp(p3,p4,q));}}}}
  var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine;
  TextRenderer.DrawText(g,head,headFont,new Rectangle(10,(int)r.Bottom+10,W-20,26),Color.White,back,flags);
  if(detail.Length>0)TextRenderer.DrawText(g,detail,detailFont,new Rectangle(14,(int)r.Bottom+38,W-28,36),Color.FromArgb(225,236,240),back,TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);}
 static PointF Lerp(PointF a,PointF b,float t){return new PointF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);}
 protected override void OnBackColorChanged(EventArgs e){if(BackColor!=back&&back!=Color.Empty){BackColor=back;return;}base.OnBackColorChanged(e);}
 protected override void Dispose(bool disposing){if(disposing){anim.Stop();anim.Dispose();if(life!=null)life.Dispose();if(hold!=null)hold.Dispose();headFont.Dispose();detailFont.Dispose();}base.Dispose(disposing);}
 static Form TopOf(Control near){var f=near==null?null:near.FindForm();while(f!=null&&!f.TopLevel&&f.Parent!=null)f=f.Parent.FindForm()??f;return f==null||f.IsDisposed||!f.Visible?null:f;}
 /* the short form of a save message: "Saved" + the file and the time, or "Not saved" + the first reason */
 internal static void Summarize(string text,bool ok,out string head,out string detail){text=(text??"").Trim();
  var time=System.Text.RegularExpressions.Regex.Match(text,@"\s+\d{1,2}:\d{2}\s*[AP]M$");if(time.Success)text=text.Substring(0,time.Index).Trim();string now=DateTime.Now.ToString("h:mm tt");
  if(ok){head="Saved";string file=null;var m=System.Text.RegularExpressions.Regex.Match(text,@"saved in (.+?\.dtce)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);if(m.Success)file=m.Groups[1].Value;
   else{m=System.Text.RegularExpressions.Regex.Match(text,@":\s*(.+?)\s*(\(|$)");if(m.Success)file=m.Groups[1].Value;}
   if(file!=null){try{file=System.IO.Path.GetFileName(file.Trim());}catch(Exception){}}
   bool same=text.IndexOf("no changes",StringComparison.OrdinalIgnoreCase)>=0;detail=(string.IsNullOrEmpty(file)?"":file+"  ·  ")+(same?"no changes  ·  ":"")+now;return;}
  head=text.IndexOf("cancel",StringComparison.OrdinalIgnoreCase)>=0?"Not saved (cancelled)":"Not saved";string why=text;int i=why.IndexOf("Not saved",StringComparison.OrdinalIgnoreCase);if(i>=0)why=why.Substring(i+9).TrimStart(' ',':','-','(');if(why.StartsWith("cancelled",StringComparison.OrdinalIgnoreCase))why="";if(why.EndsWith(")"))why=why.TrimEnd(')');if(why.EndsWith("."))why=why.TrimEnd('.');
  detail=why.Length>90?why.Substring(0,90)+"…":why;}
 /* "Saving…" with a turning spinner while the project file is written; Show replaces it with the result */
 internal static void Begin(IWin32Window near,string text="Saving…"){try{var owner=TopOf(near as Control);if(owner==null)return;
   if(last!=null&&!last.IsDisposed&&last.busy&&last.owner==owner)return;
   if(last!=null&&!last.IsDisposed)last.Close();var t=new SaveToast(true,true,text,"Saving the project file"){owner=owner};t.Place();last=t;t.Show(owner);t.Refresh();}catch(Exception){}}
 /* after a save: a spinner nobody replaced with a result (a caller that shows no notice) fades out by itself */
 internal static void EndBusy(){try{var t=last;if(t==null||t.IsDisposed||!t.busy)return;var w=new Timer{Interval=1500};w.Tick+=(s,e)=>{w.Stop();w.Dispose();if(!t.IsDisposed&&t.busy)t.fadingOut=true;};w.Start();}catch(Exception){}}
 internal static void Show(Control near,string text,bool ok){try{var owner=TopOf(near);if(owner==null)return;string head,detail;Summarize(text,ok,out head,out detail);
   /* the spinner of Begin turns into the result in place, after it has turned long enough to be seen */
   if(last!=null&&!last.IsDisposed&&last.busy&&last.owner==owner){var t0=last;t0.fadingOut=false;int wait=700-(int)(DateTime.Now-t0.started).TotalMilliseconds;
    if(wait<=30){t0.Set(false,ok,head,detail);return;}if(t0.hold!=null)t0.hold.Dispose();t0.hold=new Timer{Interval=wait};t0.hold.Tick+=(s,e)=>{t0.hold.Stop();if(!t0.IsDisposed)t0.Set(false,ok,head,detail);};t0.hold.Start();return;}
   if(last!=null&&!last.IsDisposed)last.Close();var t=new SaveToast(false,ok,head,detail){owner=owner};t.Place();last=t;t.Show(owner);}catch(Exception){}}
 /* the short status line for a workspace after a save */
 internal static string Short(string text,bool ok){string head,detail;Summarize(text,ok,out head,out detail);return head+(detail.Length>0?"  ·  "+detail:"");}
}
}
