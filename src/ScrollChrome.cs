using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* v16.8.4 (owner, 12 December 2026: "yung scroll bar ang pangit"): every scroll bar is drawn as a thin rounded thumb on the control's own
   background, without arrows or a grey track (iOS look). Windows keeps the scroll bar itself - its size, hit testing, dragging and
   keyboard - only the picture is ours. Window scroll bars (panels, text boxes, lists) are painted over after the non-client paint;
   ScrollBar controls (the grid's) are painted whole in their WM_PAINT. */
static class ScrollChrome {
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control,object> done=new System.Runtime.CompilerServices.ConditionalWeakTable<Control,object>();
 static bool off;
 internal static void Attach(Control c){if(off||c==null||c.IsDisposed)return;object o;if(done.TryGetValue(c,out o))return;
  bool bar=c is ScrollBar,win=c is ScrollableControl&&!(c is ToolStrip)||c is TextBoxBase||c is ListBox||c is ListView||c is TreeView;
  if(!bar&&!win)return;done.Add(c,new Painter(c,bar));
  var grid=c as DataGridView;if(grid!=null)foreach(var s in grid.Controls.OfType<ScrollBar>())Attach(s);}
 internal static void Grid(DataGridView grid){if(grid==null)return;foreach(var s in grid.Controls.OfType<ScrollBar>())Attach(s);grid.ControlAdded+=(s,e)=>{var b=e.Control as ScrollBar;if(b!=null)Attach(b);};}

 [StructLayout(LayoutKind.Sequential)]struct RECT{public int Left,Top,Right,Bottom;}
 [StructLayout(LayoutKind.Sequential)]struct SCROLLBARINFO{public int cbSize;public RECT rcScrollBar;public int dxyLineButton,xyThumbTop,xyThumbBottom,reserved;
  [MarshalAs(UnmanagedType.ByValArray,SizeConst=6)]public int[] rgstate;}
 [StructLayout(LayoutKind.Sequential)]struct PAINTSTRUCT{public IntPtr hdc;public int fErase;public RECT rcPaint;public int fRestore,fIncUpdate;[MarshalAs(UnmanagedType.ByValArray,SizeConst=32)]public byte[] rgbReserved;}
 [DllImport("user32.dll")]static extern bool GetScrollBarInfo(IntPtr h,int id,ref SCROLLBARINFO i);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,ref RECT r);
 [DllImport("user32.dll")]static extern IntPtr GetWindowDC(IntPtr h);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")]static extern IntPtr BeginPaint(IntPtr h,ref PAINTSTRUCT p);
 [DllImport("user32.dll")]static extern bool EndPaint(IntPtr h,ref PAINTSTRUCT p);
 [StructLayout(LayoutKind.Sequential)]struct SCROLLINFO{public int cbSize,fMask,nMin,nMax,nPage,nPos,nTrackPos;}
 [DllImport("user32.dll")]static extern bool GetScrollInfo(IntPtr h,int bar,ref SCROLLINFO i);
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int SetWindowTheme(IntPtr h,string app,string idList);
 const int OBJID_HSCROLL=-6,OBJID_VSCROLL=-5,OBJID_CLIENT=-4,WS_HSCROLL=0x00100000,WS_VSCROLL=0x00200000,INVISIBLE=0x8000,UNAVAILABLE=0x1,SBS_VERT=0x1;

 sealed class Painter:NativeWindow {
  readonly Control owner;readonly bool control;bool hot,drag;Timer leave,fade;DateTime shown=DateTime.Now;
  /* v16.8.5 (owner: "Yung scroll parang di ios"): an iOS scroll indicator - thin, dark and see-through, at the edge of the bar, shown while
     scrolling, while the pointer is on the bar or dragging, and for 1.2 s after; otherwise only the background */
  const int Linger=1200;
  void Show(){shown=DateTime.Now;if(fade==null){fade=new Timer{Interval=Linger+50};fade.Tick+=(s,e)=>{fade.Stop();if(!owner.IsDisposed&&owner.IsHandleCreated)Repaint();};}fade.Stop();fade.Start();}
  /* v16.10.67 (owner, 21 December 2026: "bat walang scroll doon sa report ng RC Works"): a text box (reports, calculation previews) keeps
     its scroll indicator visible, so a long report shows that it scrolls; other controls keep the iOS fade */
  bool Showing{get{return owner is TextBoxBase||hot||drag||(DateTime.Now-shown).TotalMilliseconds<Linger;}}
  internal Painter(Control c,bool bar){owner=c;control=bar;c.HandleCreated+=(s,e)=>Hook();if(c.IsHandleCreated)Hook();c.Disposed+=(s,e)=>{if(leave!=null)leave.Dispose();if(fade!=null)fade.Dispose();};Show();}
  void Hook(){if(off||owner.IsDisposed)return;try{if(Handle!=owner.Handle){if(Handle!=IntPtr.Zero)ReleaseHandle();AssignHandle(owner.Handle);}
    /* the classic scroll bar control has no hover animations drawn outside WM_PAINT */if(control)SetWindowTheme(owner.Handle,"","");}
   catch(DllNotFoundException){off=true;}catch(EntryPointNotFoundException){off=true;}}
  /* v16.10.75 (owner's video, 21 December 2026: "pansinin mo yung scroll bar, pakicheck na din sa iba"): a click or drag on a scroll bar ran
     Windows' own tracking loop, which drew the old light scroll bar (whole track, arrow box) over ours until the button came up. The
     app now does the tracking itself - arrows, paging with repeat, thumb drag - and sends the same scroll notifications, so Windows never
     draws: grid scroll bar controls (ScrollBar.OnScroll as in its own scroll handling), panels (AutoScrollPosition) and text boxes
     (WM_VSCROLL / WM_HSCROLL). List boxes, list views and tree views keep Windows' tracking. */
  static readonly MethodInfo onScroll=typeof(ScrollBar).GetMethod("OnScroll",BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(ScrollEventArgs)},null);
  int part,tid,grab,lastPos=-1;bool tv;Timer rep;
  bool Owns{get{return control?owner is ScrollBar&&onScroll!=null:owner is ScrollableControl||owner is TextBoxBase;}}
  bool Vertical(int id){return id==OBJID_VSCROLL||id==OBJID_CLIENT&&(GetWindowLong(owner.Handle,-16)&SBS_VERT)!=0;}
  int At(SCROLLBARINFO s,Point screen){return tv?screen.Y-s.rcScrollBar.Top:screen.X-s.rcScrollBar.Left;}
  int Len(SCROLLBARINFO s){return tv?s.rcScrollBar.Bottom-s.rcScrollBar.Top:s.rcScrollBar.Right-s.rcScrollBar.Left;}
  bool Begin(int id,Point screen){var i=Info(id);if(!i.HasValue)return false;var s=i.Value;if((s.rgstate[0]&(INVISIBLE|UNAVAILABLE))!=0||s.xyThumbBottom<=s.xyThumbTop)return false;
   tid=id;tv=Vertical(id);int at=At(s,screen),len=Len(s);
   if(at<s.dxyLineButton)part=1;else if(at>=len-s.dxyLineButton)part=2;else if(at<s.xyThumbTop)part=3;else if(at>=s.xyThumbBottom)part=4;else{part=5;grab=at-s.xyThumbTop;dragTop=s.xyThumbTop;lastPos=-1;}
   drag=true;owner.Capture=true;
   if(part!=5){Step();if(rep==null){rep=new Timer();rep.Tick+=(o,e)=>{rep.Interval=50;if(part>=1&&part<=4)Step();else rep.Stop();};}rep.Interval=350;rep.Start();}
   Show();Repaint();return true;}
  void Step(){var i=Info(tid);if(!i.HasValue)return;var s=i.Value;int at=At(s,Control.MousePosition),len=Len(s);
   /* paging stops when the thumb reaches the pointer, arrows when the pointer leaves them */
   if(part==3&&at>=s.xyThumbTop||part==4&&at<s.xyThumbBottom)return;if(part==1&&(at<0||at>=s.dxyLineButton)||part==2&&(at>=len||at<len-s.dxyLineButton))return;
   Send(part-1,0);Show();Repaint();}
  void Track(){var i=Info(tid);if(!i.HasValue)return;var s=i.Value;int len=Len(s),arrow=s.dxyLineButton,thumb=s.xyThumbBottom-s.xyThumbTop,room=len-2*arrow-thumb;if(room<=0)return;
   int min,max;Range(out min,out max);if(max<=min)return;double f=Math.Max(0,Math.Min(1,(At(s,Control.MousePosition)-grab-arrow)/(double)room));
   int pos=min+(int)Math.Round(f*(max-min));dragTop=arrow+(int)Math.Round(f*room);if(pos!=lastPos){lastPos=pos;Send(5,pos);}Show();Repaint();}
  int dragTop;
  void Track2(){if(part==5)Track();}
  void Range(out int min,out int max){var sb=owner as ScrollBar;if(control&&sb!=null){min=sb.Minimum;max=Math.Max(min,sb.Maximum-sb.LargeChange+1);return;}
   var si=new SCROLLINFO{cbSize=Marshal.SizeOf(typeof(SCROLLINFO)),fMask=7};GetScrollInfo(owner.Handle,tv?1:0,ref si);min=si.nMin;max=Math.Max(min,si.nMax-Math.Max(si.nPage-1,0));}
  void End(){if(part==0)return;int was=part;part=0;if(rep!=null)rep.Stop();if(was==5&&lastPos>=0)Send(4,lastPos);Send(8,0);drag=false;if(owner.Capture)owner.Capture=false;Show();Repaint();}
  /* type = ScrollEventType / SB_ code: 0-3 line / page, 4 thumb position, 5 thumb track, 8 end */
  void Send(int type,int pos){try{
    var sb=owner as ScrollBar;
    if(control&&sb!=null){int min=sb.Minimum,max=Math.Max(min,sb.Maximum-sb.LargeChange+1),old=sb.Value,nv=old;
     switch(type){case 0:nv=old-sb.SmallChange;break;case 1:nv=old+sb.SmallChange;break;case 2:nv=old-sb.LargeChange;break;case 3:nv=old+sb.LargeChange;break;case 4:case 5:nv=pos;break;}
     nv=Math.Max(min,Math.Min(max,nv));var e=new ScrollEventArgs((ScrollEventType)type,old,nv,tv?ScrollOrientation.VerticalScroll:ScrollOrientation.HorizontalScroll);
     onScroll.Invoke(sb,new object[]{e});int fin=Math.Max(min,Math.Min(max,e.NewValue));if(sb.Value!=fin)sb.Value=fin;return;}
    int msg=tv?0x115:0x114;var sc=owner as ScrollableControl;
    if((type==4||type==5)&&sc!=null){var p=sc.AutoScrollPosition;sc.AutoScrollPosition=tv?new Point(-p.X,pos):new Point(pos,-p.Y);return;}
    if(type==4||type==5){SendMessage(owner.Handle,msg,(IntPtr)(type|(Math.Max(0,Math.Min(0xFFFF,pos))<<16)),IntPtr.Zero);return;}
    SendMessage(owner.Handle,msg,(IntPtr)type,IntPtr.Zero);}
   catch(Exception){}}
  protected override void WndProc(ref Message m){
   if(off){base.WndProc(ref m);return;}
   if(part!=0){if(m.Msg==0x200){Track2();m.Result=IntPtr.Zero;return;}if(m.Msg==0x202){End();m.Result=IntPtr.Zero;return;}if(m.Msg==0x215){End();base.WndProc(ref m);return;}if(m.Msg==0x201||m.Msg==0x203){m.Result=IntPtr.Zero;return;}}
   if(Owns){
    if(control&&(m.Msg==0x201||m.Msg==0x203)&&Begin(OBJID_CLIENT,Control.MousePosition)){m.Result=IntPtr.Zero;return;}
    if(!control&&(m.Msg==0xA1||m.Msg==0xA3)){int ht=(int)m.WParam;int id=ht==7?OBJID_VSCROLL:ht==6?OBJID_HSCROLL:0;if(id!=0&&Begin(id,Control.MousePosition)){m.Result=IntPtr.Zero;return;}}
    /* no Windows hover picture on the bar */if(!control&&m.Msg==0xA0&&((int)m.WParam==6||(int)m.WParam==7)){if(!hot){hot=true;Watch();}Repaint();m.Result=IntPtr.Zero;return;}}
   if(control){
    if(m.Msg==0x14){m.Result=(IntPtr)1;return;}/* WM_ERASEBKGND */
    if(m.Msg==0xF){var ps=new PAINTSTRUCT();var dc=BeginPaint(m.HWnd,ref ps);try{Draw(dc);}finally{EndPaint(m.HWnd,ref ps);}m.Result=IntPtr.Zero;return;}
    if(m.Msg==0x201||m.Msg==0x203)drag=true;
    base.WndProc(ref m);
    if(m.Msg==0x202||m.Msg==0x201)drag=false;/* the drag loop has ended when WM_LBUTTONDOWN returns */
    if(m.Msg==0x200&&!hot){hot=true;Watch();}
    switch(m.Msg){case 0xE0:case 0xE2:case 0xE4:case 0xE6:case 0xE9:case 0x114:case 0x115:Show();break;}
    switch(m.Msg){case 0x200:case 0x201:case 0x202:case 0x2A3:case 0x0A:case 0xE0:case 0xE2:case 0xE4:case 0xE6:case 0xE9:case 0x05:case 0x47:Repaint();break;}
    return;}
   base.WndProc(ref m);
   switch(m.Msg){case 0x114:case 0x115:case 0x20A:case 0x20E:case 0x2A2:case 0x100:Show();break;}
   switch(m.Msg){
    case 0x85:case 0x0F:case 0x114:case 0x115:case 0x20A:case 0x20E:case 0x05:case 0x47:case 0x100:case 0x101:case 0x0A1:case 0x0A2:case 0x2A2:case 0x86:Repaint();break;
    case 0xA0:if(!hot){hot=true;Watch();}Repaint();break;}}
  /* hover ends when the pointer leaves the scroll bar (polled: non-client leave messages are not always sent) */
  void Watch(){if(leave==null){leave=new Timer{Interval=250};leave.Tick+=(s,e)=>{if(owner.IsDisposed||!owner.IsHandleCreated){leave.Stop();return;}
    if(!Over(Control.MousePosition)&&(Control.MouseButtons&MouseButtons.Left)==0){hot=false;leave.Stop();Repaint();}};}leave.Start();}
  bool Over(Point screen){foreach(var id in Ids()){var i=Info(id);if(i.HasValue&&(i.Value.rgstate[0]&INVISIBLE)==0){var r=i.Value.rcScrollBar;if(screen.X>=r.Left&&screen.X<r.Right&&screen.Y>=r.Top&&screen.Y<r.Bottom)return true;}}return false;}
  int[] Ids(){if(control)return new[]{OBJID_CLIENT};int st=GetWindowLong(owner.Handle,-16);if((st&(WS_HSCROLL|WS_VSCROLL))==0)return new int[0];
   return new[]{(st&WS_VSCROLL)!=0?OBJID_VSCROLL:0,(st&WS_HSCROLL)!=0?OBJID_HSCROLL:0}.Where(q=>q!=0).ToArray();}
  SCROLLBARINFO? Info(int id){var i=new SCROLLBARINFO{cbSize=Marshal.SizeOf(typeof(SCROLLBARINFO)),rgstate=new int[6]};return GetScrollBarInfo(owner.Handle,id,ref i)?i:(SCROLLBARINFO?)null;}
  void Repaint(){if(owner.IsDisposed||!owner.IsHandleCreated)return;var ids=Ids();if(ids.Length==0)return;var dc=GetWindowDC(owner.Handle);if(dc==IntPtr.Zero)return;try{Draw(dc);}finally{ReleaseDC(owner.Handle,dc);}}
  Color Back(){var grid=owner.Parent as DataGridView;if(control&&grid!=null)return grid.BackgroundColor;var c=control&&owner.Parent!=null?owner.Parent.BackColor:owner.BackColor;
   if(c.IsEmpty||c.A<255)c=ModernUi.Surface;return c;}
  void Draw(IntPtr dc){try{var win=new RECT();GetWindowRect(owner.Handle,ref win);var ids=Ids();if(ids.Length==0)return;
    using(var g=Graphics.FromHdc(dc)){var back=Back();Rectangle? vbar=null,hbar=null;
     foreach(var id in ids){var i=Info(id);if(!i.HasValue||(i.Value.rgstate[0]&INVISIBLE)!=0)continue;var s=i.Value;
      if(part==5&&id==tid){int t=s.xyThumbBottom-s.xyThumbTop;s.xyThumbTop=dragTop;s.xyThumbBottom=dragTop+t;}
      var r=Rectangle.FromLTRB(s.rcScrollBar.Left-win.Left,s.rcScrollBar.Top-win.Top,s.rcScrollBar.Right-win.Left,s.rcScrollBar.Bottom-win.Top);if(r.Width<=0||r.Height<=0)continue;
      bool vertical=id==OBJID_VSCROLL||id==OBJID_CLIENT&&(GetWindowLong(owner.Handle,-16)&SBS_VERT)!=0;if(vertical)vbar=r;else hbar=r;
      Bar(g,r,vertical,s,back);}
     /* the square where both bars meet */if(vbar.HasValue&&hbar.HasValue&&!control)using(var b=new SolidBrush(back))g.FillRectangle(b,vbar.Value.Left,hbar.Value.Top,vbar.Value.Width,hbar.Value.Height);}}
   catch(Exception){}}
  void Bar(Graphics g,Rectangle r,bool vertical,SCROLLBARINFO s,Color back){
   using(var buffer=new Bitmap(r.Width,r.Height))using(var bg=Graphics.FromImage(buffer)){
    using(var b=new SolidBrush(back))bg.FillRectangle(b,0,0,r.Width,r.Height);
    bool usable=(s.rgstate[0]&UNAVAILABLE)==0&&s.xyThumbBottom>s.xyThumbTop;
    if(usable&&owner.Enabled&&Showing){bg.SmoothingMode=SmoothingMode.AntiAlias;bool big=hot||drag;float thick=DisplayScale.Px(big?7f:3.5f),pad=DisplayScale.Px(3),edge=DisplayScale.Px(3);
     float a=s.xyThumbTop+pad,z=s.xyThumbBottom-pad;if(z-a<DisplayScale.Px(30))z=Math.Min(vertical?r.Height-pad:r.Width-pad,a+DisplayScale.Px(30));
     var thumb=vertical?new RectangleF(r.Width-edge-thick,a,thick,z-a):new RectangleF(a,r.Height-edge-thick,z-a,thick);
     /* iOS indicator: black at 35 % (50 % while held), white in dark backgrounds */
     bool darkBack=back.GetBrightness()<.45f;var ink=Color.FromArgb(big?128:90,darkBack?Color.White:Color.Black);
     using(var path=Capsule(thumb))using(var b=new SolidBrush(ink))bg.FillPath(b,path);}
    g.DrawImageUnscaled(buffer,r.Left,r.Top);}}
  static GraphicsPath Capsule(RectangleF r){var p=new GraphicsPath();float d=Math.Min(r.Width,r.Height);if(d<=0){p.AddRectangle(r);return p;}
   if(r.Height>=r.Width){p.AddArc(r.Left,r.Top,d,d,180,180);p.AddArc(r.Left,r.Bottom-d,d,d,0,180);}else{p.AddArc(r.Left,r.Top,d,d,90,180);p.AddArc(r.Right-d,r.Top,d,d,270,180);}
   p.CloseFigure();return p;}
 }
}
}
