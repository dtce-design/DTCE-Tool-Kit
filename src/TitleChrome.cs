using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the window's own title bar (owner, 11 December 2026: "yung shape ng windows, tittle bar status, ganyan na ganyan"; "DTCE logo, dtce toolkit -
   project name on center"): the DTCE logo at the left, "DTCE Tool Kit - <project>" centred, minimize / maximize / close at the right. The window keeps
   its caption style, so dragging, double-click to maximize, the system menu, snapping and the resize edges still come from Windows. */
sealed class TitleBar:Control {
 readonly Form form;int hover=-1,down=-1;Font font,bold;
 internal static int Tall{get{return DisplayScale.Px(40);}}
 internal TitleBar(Form f){form=f;Dock=DockStyle.Top;Height=Tall;TabStop=false;
  SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);SetStyle(ControlStyles.Selectable,false);
  f.TextChanged+=(s,e)=>Invalidate();f.Resize+=(s,e)=>Invalidate();f.Activated+=(s,e)=>Invalidate();f.Deactivate+=(s,e)=>Invalidate();}
 int BW{get{return DisplayScale.Px(34);}}int RightPad{get{return DisplayScale.Px(8);}}
 bool Has(int i){return i==2||(i==1?form.MaximizeBox:form.MinimizeBox);}
 int Count{get{int n=0;for(int i=0;i<3;i++)if(Has(i))n++;return n;}}
 /* 0 minimize, 1 maximize / restore, 2 close; a box the window turns off is not drawn */
 internal Rectangle Button(int i){if(!Has(i))return Rectangle.Empty;int slot=0;for(int k=i+1;k<3;k++)if(Has(k))slot++;return new Rectangle(Width-RightPad-BW*(slot+1),0,BW,Height);}
 internal int HitButton(Point p){for(int i=0;i<3;i++)if(Has(i)&&Button(i).Contains(p))return i;return -1;}
 internal static string Caption(){return ProjectCaption.ProjectName??"";}
 /* v16.8.5 (owner: "Yung title bar di din mukhang ios"): an iOS navigation bar - bar grey with a hairline separator, the title centred in
    semibold, the app name small in the secondary colour beside a rounded app icon, and round window buttons (grey fill, red close on hover) */
 static Color BarColor(DesktopPalette pal){return pal.Dark?Color.FromArgb(28,28,30):Color.FromArgb(246,246,248);}
 internal static string WindowName(Form f){string t=f.Text??"";int k=t.IndexOf('|');if(k<0)k=t.IndexOf(" - ",StringComparison.Ordinal);return (k>0?t.Substring(0,k):t).Trim();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;var pal=DesktopAppearance.Palette;bool active=Form.ActiveForm==form;g.Clear(BarColor(pal));
  if(font==null)font=UiScale.Regular(UiScale.Small);if(bold==null)bold=UiScale.Semibold(UiScale.Body+1f);
  using(var pen=new Pen(pal.Dark?Color.FromArgb(90,84,84,88):Color.FromArgb(74,60,60,67)))g.DrawLine(pen,0,Height-1,Width,Height-1);
  int pad=DisplayScale.Px(12),icon=DisplayScale.Px(20);var at=new Rectangle(pad,(Height-icon)/2,icon,icon);bool drawn=false;
  g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  try{var logo=AppBrand.Logo;if(logo!=null){var st=g.Save();using(var clip=Rounded(at,icon*.23f)){g.SetClip(clip);using(var w=new SolidBrush(Color.White))g.FillRectangle(w,at);
     float k=Math.Min((float)icon/logo.Width,(float)icon/logo.Height)*.86f;float lw=logo.Width*k,lh=logo.Height*k;g.DrawImage(logo,at.X+(icon-lw)/2,at.Y+(icon-lh)/2,lw,lh);}g.Restore(st);
    using(var clip=Rounded(at,icon*.23f))using(var edge=new Pen(Color.FromArgb(40,0,0,0)))g.DrawPath(edge,clip);drawn=true;}}catch(Exception){}
  if(!drawn)try{if(form.Icon!=null)using(var ic=new Icon(form.Icon,icon,icon))g.DrawIcon(ic,at);}catch(Exception){}
  int left=at.Right+DisplayScale.Px(8),right=Width-RightPad-Count*BW;
  var ink=active?(pal.Dark?Color.White:Color.Black):Color.FromArgb(pal.Dark?150:120,pal.Dark?235:60,pal.Dark?235:60,pal.Dark?245:67);
  var second=pal.Dark?Color.FromArgb(152,152,159):Color.FromArgb(138,138,142);
  const TextFormatFlags L=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
  const TextFormatFlags F=L|TextFormatFlags.EndEllipsis|TextFormatFlags.HorizontalCenter;
  const string app="DTCE Tool Kit";int aw=TextRenderer.MeasureText(g,app,font,Size.Empty,L).Width;
  TextRenderer.DrawText(g,app,font,new Rectangle(left,0,aw+2,Height-1),second,L);
  /* the title: the project, else the window's own name */
  string text=Caption();if(text.Length==0)text=WindowName(form);if(text.Length>0){int lo=left+aw+DisplayScale.Px(16),hi=right-DisplayScale.Px(8);
   int tw=TextRenderer.MeasureText(g,text,bold).Width,cx=Width/2,x0=Math.Max(lo,cx-tw/2),x1=Math.Min(hi,x0+tw);if(x1-x0<tw)x0=Math.Max(lo,x1-tw);
   if(x1>x0)TextRenderer.DrawText(g,text,bold,new Rectangle(x0,0,x1-x0,Height-1),ink,F);}
  for(int i=0;i<3;i++){if(!Has(i))continue;var r=Button(i);bool hot=hover==i,press=down==i&&hot;float d=DisplayScale.Px(24f),cxb=r.X+r.Width/2f,cy=r.Y+r.Height/2f;
   var circle=new RectangleF(cxb-d/2,cy-d/2,d,d);
   Color fill=hot&&i==2?Color.FromArgb(press?215:255,press?40:59,press?32:48):Color.FromArgb(hot?(press?72:52):(pal.Dark?40:28),118,118,128);
   using(var b=new SolidBrush(fill))g.FillEllipse(b,circle);
   var glyph=hot&&i==2?Color.White:active?(pal.Dark?Color.FromArgb(235,235,245):Color.FromArgb(60,60,67)):second;float s=DisplayScale.Px(8f);
   using(var pen=new Pen(glyph,Math.Max(1.2f,DisplayScale.Px(1.5f))){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
    if(i==0)g.DrawLine(pen,cxb-s/2,cy,cxb+s/2,cy);
    else if(i==1){if(form.WindowState==FormWindowState.Maximized){/* restore: two chevrons pointing in */float q=s*.45f;g.DrawLines(pen,new[]{new PointF(cxb-q,cy-s/2),new PointF(cxb-q,cy-q),new PointF(cxb-s/2,cy-q)});g.DrawLines(pen,new[]{new PointF(cxb+q,cy+s/2),new PointF(cxb+q,cy+q),new PointF(cxb+s/2,cy+q)});}
     else{/* maximize: two corners pointing out */float q=s*.45f;g.DrawLines(pen,new[]{new PointF(cxb-s/2,cy-s/2+q),new PointF(cxb-s/2,cy-s/2),new PointF(cxb-s/2+q,cy-s/2)});g.DrawLines(pen,new[]{new PointF(cxb+s/2,cy+s/2-q),new PointF(cxb+s/2,cy+s/2),new PointF(cxb+s/2-q,cy+s/2)});}}
    else{g.DrawLine(pen,cxb-s/2,cy-s/2,cxb+s/2,cy+s/2);g.DrawLine(pen,cxb+s/2,cy-s/2,cxb-s/2,cy+s/2);}}}
  g.SmoothingMode=SmoothingMode.Default;}
 static GraphicsPath Rounded(Rectangle r,float rad){var p=new GraphicsPath();float d=rad*2;p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 /* outside the buttons the bar is see-through for hit testing, so the window answers it as its caption (drag, double-click, snap, system menu) */
 protected override void WndProc(ref Message m){if(m.Msg==0x0084){long lp=m.LParam.ToInt64();var pt=PointToClient(new Point((short)(lp&0xFFFF),(short)((lp>>16)&0xFFFF)));if(HitButton(pt)<0){m.Result=(IntPtr)(-1);return;}}base.WndProc(ref m);}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);int h=HitButton(e.Location);if(h!=hover){hover=h;Invalidate();}}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(hover!=-1){hover=-1;Invalidate();}}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){down=HitButton(e.Location);Invalidate();}}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);int was=down;down=-1;Invalidate();if(e.Button!=MouseButtons.Left||was<0||HitButton(e.Location)!=was)return;
  if(was==0)form.WindowState=FormWindowState.Minimized;else if(was==1)form.WindowState=form.WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;else form.Close();}
 protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);if(HitButton(e.Location)<0)form.WindowState=form.WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;}
}
static class TitleChrome {
 [StructLayout(LayoutKind.Sequential)] struct RECT{public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
 [DllImport("dwmapi.dll")] static extern int DwmIsCompositionEnabled(out bool enabled);
 [DllImport("user32.dll")] static extern IntPtr GetWindowDC(IntPtr hWnd);[DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd,IntPtr hDC);
 static bool Composed(){try{bool on;return DwmIsCompositionEnabled(out on)==0&&on;}catch(Exception){return false;}}
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
 static readonly bool mono=Type.GetType("Mono.Runtime")!=null;
 internal static TitleBar Attach(Form form){var bar=new TitleBar(form);form.Controls.Add(bar);Front(form);form.ControlAdded+=(s,e)=>{if(e.Control!=bar)Front(form);};
  if(!mono)new Hook(form,bar);return bar;}
 /* the title bar docks first, above every other top-docked control */
 internal static void Front(Form form){foreach(Control c in form.Controls)if(c is TitleBar){if(form.Controls.GetChildIndex(c)!=form.Controls.Count-1)form.Controls.SetChildIndex(c,form.Controls.Count-1);return;}}
 sealed class Hook:NativeWindow {
  readonly Form form;readonly TitleBar bar;
  internal Hook(Form f,TitleBar b){form=f;bar=b;f.HandleCreated+=(s,e)=>{AssignHandle(f.Handle);Frame();};f.HandleDestroyed+=(s,e)=>ReleaseHandle();if(f.IsHandleCreated){AssignHandle(f.Handle);Frame();}}
  void Frame(){try{SetWindowPos(form.Handle,IntPtr.Zero,0,0,0,0,0x0001|0x0002|0x0004|0x0010|0x0020|0x0200);}catch(Exception){}}
  void PaintFrame(){IntPtr dc=GetWindowDC(form.Handle);if(dc==IntPtr.Zero)return;try{using(var g=Graphics.FromHdc(dc)){var win=form.Bounds;var client=form.RectangleToScreen(form.ClientRectangle);client.Offset(-win.X,-win.Y);
    var outside=new Region(new Rectangle(0,0,win.Width,win.Height));outside.Exclude(client);using(outside)using(var b=new SolidBrush(DesktopAppearance.Palette.Line))g.FillRegion(b,outside);}}catch(Exception){}finally{ReleaseDC(form.Handle,dc);}}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x0083&&m.WParam!=IntPtr.Zero){/* WM_NCCALCSIZE: no native caption; the side and bottom edges stay */var r=(RECT)Marshal.PtrToStructure(m.LParam,typeof(RECT));int top=r.Top;base.WndProc(ref m);
    var n=(RECT)Marshal.PtrToStructure(m.LParam,typeof(RECT));n.Top=top;if(form.WindowState==FormWindowState.Maximized){try{n.Top+=GetSystemMetrics(33)+GetSystemMetrics(92);}catch(Exception){}}Marshal.StructureToPtr(n,m.LParam,false);m.Result=IntPtr.Zero;return;}
   /* WM_PRINT (DrawToBitmap, screenshots): the native frame and caption would be printed over the bar - print the client only */
   if(m.Msg==0x0317){m.LParam=(IntPtr)(m.LParam.ToInt64()&~2L);base.WndProc(ref m);return;}
   /* without desktop composition Windows paints the caption itself over the client: keep it from repainting, paint the thin frame here */
   if(!Composed()){if(m.Msg==0x0086){m.LParam=(IntPtr)(-1);base.WndProc(ref m);m.Result=(IntPtr)1;bar.Invalidate();return;}
    if(m.Msg==0x0085){PaintFrame();m.Result=IntPtr.Zero;return;}}
   base.WndProc(ref m);
   if(m.Msg==0x0084&&(int)(long)m.Result==1){/* WM_NCHITTEST in the client: top resize edge, then the title bar (outside its buttons) is the caption */
    long lp=m.LParam.ToInt64();var pt=form.PointToClient(new Point((short)(lp&0xFFFF),(short)((lp>>16)&0xFFFF)));
    if(form.WindowState!=FormWindowState.Maximized&&pt.Y>=0&&pt.Y<DisplayScale.Px(5)&&form.FormBorderStyle==FormBorderStyle.Sizable){m.Result=(IntPtr)12;return;}
    if(bar.Visible&&bar.Bounds.Contains(pt)&&bar.HitButton(new Point(pt.X-bar.Left,pt.Y-bar.Top))<0)m.Result=(IntPtr)2;}
   else if(m.Msg==0x0086||m.Msg==0x0005)bar.Invalidate();}
 }
}
}
