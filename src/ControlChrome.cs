using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Check boxes, radio buttons, number spinners and field borders drawn in the app's own style (owner, 8 December 2026:
   "Ang pangit ng design ng checkbox, dropdown, arrows text"): a 16 px rounded box filled with the accent and a white tick,
   a ring with a dot, thin chevrons for the spinner and dropdown arrows, and 1 px field borders in the palette line colour
   (accent while focused). Only the look changes: values, events and keyboard handling stay native. */
static class ControlChrome {
 static readonly ConditionalWeakTable<Control,object> done=new ConditionalWeakTable<Control,object>();
 static bool Mark(Control c){object seen;if(done.TryGetValue(c,out seen))return false;done.Add(c,new object());return true;}
 internal const int Box=18,Gap=8,Radius=8;
 /* a text box that sits in its own drawn frame (the BOQ search): no second frame from the chrome (owner's BOQ screenshot, 12 December 2026) */
 static readonly ConditionalWeakTable<Control,object> plain=new ConditionalWeakTable<Control,object>();
 internal static void MarkPlain(Control c){object seen;if(!plain.TryGetValue(c,out seen))plain.Add(c,new object());}
 internal static bool Plain(Control c){object seen;return c!=null&&plain.TryGetValue(c,out seen);}

 /* ---- check boxes and radio buttons ---- */
 internal static void Check(ButtonBase control){var check=control as CheckBox;var radio=control as RadioButton;
  if(check==null&&radio==null)return;if(check!=null&&check.Appearance!=Appearance.Normal||radio!=null&&radio.Appearance!=Appearance.Normal)return;
  if(!Mark(control))return;
  /* flat: Windows animates the themed glyph on hover straight to the screen, outside Paint, so the native box showed beside ours (owner's
     screenshot, 8 December 2026: "bat ganon yung check box"); flat boxes are drawn only in OnPaint, which ours covers. The control is at least
     as tall as our box, never clipped */
  if(control.FlatStyle!=FlatStyle.Flat)control.FlatStyle=FlatStyle.Flat;control.FlatAppearance.BorderSize=0;
  int high=check!=null?SwitchH:Box;if(control.MinimumSize.Height<high+4)control.MinimumSize=new Size(control.MinimumSize.Width,high+4);
  /* room for our glyph: the native one is 13 px; a check box is an iOS switch (owner, 11 December 2026: "Gayahin yung mockup to the dot") */
  var p=control.Padding;control.Padding=new Padding(Math.Max(p.Left,check!=null?SwitchW+Gap-13:10),p.Top,p.Right,p.Bottom);
  bool hover=false;control.MouseEnter+=(s,e)=>{hover=true;control.Invalidate();};control.MouseLeave+=(s,e)=>{hover=false;control.Invalidate();};
  control.EnabledChanged+=(s,e)=>control.Invalidate();control.GotFocus+=(s,e)=>control.Invalidate();control.LostFocus+=(s,e)=>control.Invalidate();
  control.Paint+=(s,e)=>Draw(control,check,radio,e.Graphics,hover);}
 static Color Back(Control c){var x=c;while(x!=null&&(x.BackColor.A<255))x=x.Parent;return x==null?SystemColors.Control:x.BackColor;}
 static void Draw(ButtonBase c,CheckBox check,RadioButton radio,Graphics g,bool hover){
  var pal=DesktopAppearance.Palette;var r=c.ClientRectangle;using(var b=new SolidBrush(Back(c)))g.FillRectangle(b,r);
  var align=check!=null?check.CheckAlign:radio.CheckAlign;bool right=align==ContentAlignment.MiddleRight||align==ContentAlignment.TopRight||align==ContentAlignment.BottomRight;
  bool top=align==ContentAlignment.TopLeft||align==ContentAlignment.TopRight;
  int bw=check!=null?SwitchW:Box,bh=check!=null?SwitchH:Box;
  int by=top?Math.Max(0,(c.Font.Height-bh)/2+2):(r.Height-bh)/2;int bx=right?r.Width-bw-1:1;var box=new Rectangle(bx,by,bw,bh);
  bool on=check!=null?check.CheckState!=CheckState.Unchecked:radio.Checked;bool enabled=c.Enabled;
  Color accent=pal.Accent,border=!enabled?pal.Line:(hover||c.Focused?accent:pal.Muted);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  if(radio!=null){
   using(var fill=new SolidBrush(enabled?pal.Input:pal.Soft))g.FillEllipse(fill,box);
   using(var pen=new Pen(on&&enabled?accent:border,on?2f:1.2f))g.DrawEllipse(pen,RectangleF.Inflate(box,on?-1f:-0.6f,on?-1f:-0.6f));
   if(on)using(var dot=new SolidBrush(enabled?accent:pal.Muted))g.FillEllipse(dot,RectangleF.Inflate(box,-5f,-5f));}
  else Switch(g,box,check.CheckState,enabled,hover);
  if(c.Focused)using(var ring=new Pen(Color.FromArgb(90,accent),2f)){var f=RectangleF.Inflate(box,2.5f,2.5f);if(radio!=null)g.DrawEllipse(ring,f);else using(var rp=Round(f,f.Height/2f))g.DrawPath(ring,rp);}
  g.SmoothingMode=SmoothingMode.Default;
  string text=c.Text??"";if(text.Length==0)return;
  int tx=right?0:bw+Gap+1;var area=new Rectangle(tx,0,Math.Max(0,r.Width-bw-Gap-1),r.Height);
  var flags=TextFormatFlags.NoPrefix|TextFormatFlags.Left|(c.AutoSize?TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter:TextFormatFlags.WordBreak|(top?TextFormatFlags.Top:TextFormatFlags.VerticalCenter));
  if(right)flags|=TextFormatFlags.Right;
  if(top)area=new Rectangle(area.X,Math.Max(0,by-2),area.Width,area.Height-Math.Max(0,by-2));
  TextRenderer.DrawText(g,text,c.Font,area,enabled?c.ForeColor:pal.Muted,flags);}
 /* the iOS switch of the mock-up: a 51 x 31 track scaled to the 9 pt body (38 x 23), system green #34C759 when on, #E9E9EA off,
    a white knob with a soft shadow */
 internal const int SwitchW=38,SwitchH=23;
 internal static void Switch(Graphics g,Rectangle box,CheckState state,bool enabled,bool hover){var pal=DesktopAppearance.Palette;bool on=state!=CheckState.Unchecked;
  var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;var track=new RectangleF(box.X+.5f,box.Y+.5f,box.Width-1,box.Height-1);
  Color green=pal.Dark?Color.FromArgb(48,209,88):Color.FromArgb(52,199,89),off=pal.Dark?Color.FromArgb(57,57,61):Color.FromArgb(233,233,234);
  Color fill=on?(enabled?green:Blend(green,pal.Surface)):(hover&&enabled?Blend(off,pal.Line):off);
  using(var path=Round(track,track.Height/2f))using(var b=new SolidBrush(fill))g.FillPath(b,path);
  float k=track.Height-4f;float kx=on?track.Right-2f-k:track.X+2f;var knob=new RectangleF(kx,track.Y+2f,k,k);
  using(var sh=new SolidBrush(Color.FromArgb(enabled?40:20,0,0,0)))g.FillEllipse(sh,new RectangleF(knob.X,knob.Y+1.5f,knob.Width,knob.Height));
  using(var b=new SolidBrush(enabled?Color.White:Color.FromArgb(245,245,245)))g.FillEllipse(b,knob);
  if(state==CheckState.Indeterminate)using(var pen=new Pen(Color.White,2f){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(pen,track.X+6f,track.Y+track.Height/2f,track.X+track.Width/2f-4f,track.Y+track.Height/2f);
  g.SmoothingMode=old;}
 static GraphicsPath Circle(RectangleF r){var path=new GraphicsPath();path.AddEllipse(r);return path;}
 internal static GraphicsPath Round(RectangleF r,float radius){var path=new GraphicsPath();float d=radius*2;
  path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;}

 /* ---- thin chevrons (dropdowns, spinners, menu buttons) ---- */
 internal static void Chevron(Graphics g,float cx,float cy,float half,bool up,Color color,float width=1.6f){var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
  float h=half*0.95f;/* a proper chevron, about as tall as half its width (owner: "ayusin yung arrow ng drop downs") */using(var pen=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
   if(up)g.DrawLines(pen,new[]{new PointF(cx-half,cy+h/2),new PointF(cx,cy-h/2),new PointF(cx+half,cy+h/2)});
   else g.DrawLines(pen,new[]{new PointF(cx-half,cy-h/2),new PointF(cx,cy+h/2),new PointF(cx+half,cy-h/2)});}g.SmoothingMode=old;}

 /* ---- number spinners: flat arrows on the field colour ---- */
 internal static void Spin(NumericUpDown numeric){if(numeric.Controls.Count==0)return;var buttons=numeric.Controls[0];if(buttons is TextBoxBase||!Mark(buttons))return;
  /* the field behind the text part is repainted whenever the text part moves or the box changes size, so no stale text is left above it
     (owner's Splice screenshot, 12 December 2026: faint ghost text over the numbers) */
  numeric.Paint+=(s,e)=>{using(var b=new SolidBrush(numeric.BackColor))e.Graphics.FillRectangle(b,numeric.ClientRectangle);};
  numeric.SizeChanged+=(s,e)=>numeric.Invalidate();numeric.BackColorChanged+=(s,e)=>numeric.Invalidate();
  foreach(Control part in numeric.Controls){part.LocationChanged+=(s,e)=>numeric.Invalidate();part.SizeChanged+=(s,e)=>numeric.Invalidate();}
  int hot=-1;buttons.MouseMove+=(s,e)=>{int h=e.Y<buttons.Height/2?0:1;if(h!=hot){hot=h;buttons.Invalidate();}};buttons.MouseLeave+=(s,e)=>{hot=-1;buttons.Invalidate();};
  buttons.Paint+=(s,e)=>{var pal=DesktopAppearance.Palette;var g=e.Graphics;var r=buttons.ClientRectangle;using(var b=new SolidBrush(numeric.Enabled?pal.Field:pal.Soft))g.FillRectangle(b,r);
   if(hot>=0&&numeric.Enabled)using(var b=new SolidBrush(pal.Selected))g.FillRectangle(b,new Rectangle(r.X,hot==0?r.Y:r.Y+r.Height/2,r.Width,r.Height/2));
   using(var pen=new Pen(ControlChrome.Blend(pal.Field,pal.Line)))g.DrawLine(pen,r.X,r.Y+5,r.X,r.Bottom-5);
   Color ink=numeric.Enabled?pal.Ink:pal.Muted;float cx=r.X+r.Width/2f+0.5f,q=r.Height/4f;float hv=DisplayScale.Px(3.2f),pw=DisplayScale.Px(1.4f);Chevron(g,cx,r.Y+q+0.5f,hv,true,ink,pw);Chevron(g,cx,r.Y+3*q-0.5f,hv,false,ink,pw);};}

 /* ---- soft rounded fields (owner, 8 December 2026, chose "C Soft rounded"): the control is clipped to a 6 px rounded
    rectangle, filled with the soft field colour, no visible border until it has the focus (accent outline); read-only
    boxes keep a thin line border on the surface colour ---- */
 [DllImport("user32.dll")]static extern IntPtr GetWindowDC(IntPtr hwnd);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr hwnd,IntPtr hdc);
 [DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr hwnd,IntPtr rect,IntPtr region,uint flags);
 static bool noNative;
 internal static void Rounded(Control c,int radius){if(c.Width<2*radius+2||c.Height<2*radius+2){c.Region=null;return;}
  using(var path=Round(new RectangleF(0,0,c.Width,c.Height),radius)){var old=c.Region;c.Region=new Region(path);if(old!=null)old.Dispose();}}
 /* owner, 21 December 2026 ("wala pa din scroll bar sa reports ng RC WORKS"): our WM_NCCALCSIZE gave the whole window to the client,
    so a multiline box with scroll bars lost them - such boxes (report previews) keep the native frame and scroll bars */
 static bool KeepsScrollBars(Control c){var tb=c as TextBox;return tb!=null&&tb.Multiline&&tb.ScrollBars!=ScrollBars.None;}
 internal static void Border(Control field){if(KeepsScrollBars(field)||!Mark(field))return;EventHandler shape=(s,e)=>Rounded(field,DisplayScale.Px(Radius));field.SizeChanged+=shape;field.HandleCreated+=shape;shape(null,null);
  if(!noNative&&Environment.OSVersion.Platform==PlatformID.Win32NT){Borderless(field);drawn.Add(field,new object());new BorderWindow(field);}}
 /* owner's Formatters screenshot (9 December 2026, v16.4.5): an inner rectangle still showed inside the rounded border - the text box
    keeps no Windows border style at all; its height stays as it was with the border, and our frame pads and draws it */
 static readonly ConditionalWeakTable<Control,object> drawn=new ConditionalWeakTable<Control,object>();
 internal static bool Drawn(Control c){object seen;return drawn.TryGetValue(c,out seen);}
 static void Borderless(Control field){var tb=field as TextBox;if(tb==null||tb.BorderStyle==BorderStyle.None)return;
  int h=tb.Height;if(!tb.Multiline)tb.AutoSize=false;tb.BorderStyle=BorderStyle.None;if(tb.Height!=h)tb.Height=h;}
 internal static Color FieldBorder(Control c){var pal=DesktopAppearance.Palette;var tb=c as TextBoxBase;bool readOnly=tb!=null&&tb.ReadOnly;
  /* a visible 1 px border always (owner, 8 December 2026: "mas okay if may border yung dropdown at yung isa"); accent while focused */
  /* the iOS mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"; supersedes the always-visible border of 8 December): filled
     fields with no outline, a 2 px accent ring while focused; read-only boxes read as plain text on their panel */
  return c.Enabled&&!readOnly&&c.ContainsFocus?pal.Accent:c.BackColor;}
 /* The native border is taken off the window (owner's Purlin screenshot, 8 December 2026: "di pa din maayos yung text box" - the
    Windows 1 px border still showed as dark lines and a bar at each side, cut by the rounded corners). WS_BORDER / WS_EX_CLIENTEDGE are
    removed and kept off (WM_STYLECHANGING), the client area is inset by our own frame (WM_NCCALCSIZE: side padding, single-line text
    centred), the frame is painted in WM_NCPAINT with the field colour and the rounded outline, and clicks on the frame reach the field. */
 sealed class BorderWindow:NativeWindow {
  readonly Control owner;
  [StructLayout(LayoutKind.Sequential)]struct RECT{public int Left,Top,Right,Bottom;}
  [DllImport("user32.dll",EntryPoint="GetWindowLong")]static extern int GetWindowLong(IntPtr h,int i);
  [DllImport("user32.dll",EntryPoint="SetWindowLong")]static extern int SetWindowLong(IntPtr h,int i,int v);
  [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,ref RECT r);
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,ref RECT r);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
  const int WS_BORDER=0x00800000,WS_EX_CLIENTEDGE=0x200,GWL_STYLE=-16,GWL_EXSTYLE=-20;
  internal BorderWindow(Control c){owner=c;c.HandleCreated+=(s,e)=>Attach();c.HandleDestroyed+=(s,e)=>ReleaseHandle();if(c.IsHandleCreated)Attach();
   c.FontChanged+=(s,e)=>Frame();
   EventHandler redraw=(s,e)=>Paint();c.GotFocus+=redraw;c.LostFocus+=redraw;c.EnabledChanged+=redraw;c.BackColorChanged+=redraw;foreach(Control inner in c.Controls){inner.GotFocus+=redraw;inner.LostFocus+=redraw;}}
  void Attach(){if(noNative||owner.IsDisposed)return;if(Handle!=owner.Handle){if(Handle!=IntPtr.Zero)ReleaseHandle();AssignHandle(owner.Handle);}
   try{var h=owner.Handle;int st=GetWindowLong(h,GWL_STYLE),ex=GetWindowLong(h,GWL_EXSTYLE);
    if((st&WS_BORDER)!=0)SetWindowLong(h,GWL_STYLE,st&~WS_BORDER);if((ex&WS_EX_CLIENTEDGE)!=0)SetWindowLong(h,GWL_EXSTYLE,ex&~WS_EX_CLIENTEDGE);}
   catch(DllNotFoundException){noNative=true;return;}catch(EntryPointNotFoundException){noNative=true;return;}
   Frame();}
  /* recompute the frame (SWP_FRAMECHANGED) and repaint it */
  void Frame(){if(noNative||owner.IsDisposed||!owner.IsHandleCreated)return;
   try{SetWindowPos(owner.Handle,IntPtr.Zero,0,0,0,0,0x0001|0x0002|0x0004|0x0010|0x0020|0x0200);RedrawWindow(owner.Handle,IntPtr.Zero,IntPtr.Zero,0x0400|0x0001|0x0100);}
   catch(DllNotFoundException){noNative=true;}catch(EntryPointNotFoundException){noNative=true;}}
  /* a text box taken over by the chrome has no native border (Borderless) but still gets our frame */
  bool Native{get{var tb=owner as TextBox;var nu=owner as NumericUpDown;return tb!=null&&(Drawn(tb)||tb.BorderStyle!=BorderStyle.None)||nu!=null&&nu.BorderStyle!=BorderStyle.None;}}
  /* frame thickness: left, top, right, bottom */
  void Insets(int height,out int l,out int t,out int r,out int b){int line=Math.Max(1,DisplayScale.Px(1));
   var tb=owner as TextBox;if(tb==null||tb.Multiline&&tb.ScrollBars!=ScrollBars.None){l=t=r=b=line;return;}/* scroll bars stay at the window edge */
   l=r=DisplayScale.Px(tb.Multiline?6:7);
   if(tb.Multiline){t=b=DisplayScale.Px(4);return;}
   int text=owner.Font.Height+1;int room=height-text;t=Math.Max(line,room/2);b=Math.Max(line,room-t);if(t+b>=height-4){t=b=line;}}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x007C&&Native){/* WM_STYLECHANGING: keep the native border off */
    int which=(int)(long)m.WParam;int off=Marshal.SizeOf(typeof(int));int nv=Marshal.ReadInt32(m.LParam,off);
    if(which==GWL_STYLE)Marshal.WriteInt32(m.LParam,off,nv&~WS_BORDER);else if(which==GWL_EXSTYLE)Marshal.WriteInt32(m.LParam,off,nv&~WS_EX_CLIENTEDGE);}
   /* WM_NCCALCSIZE: the client rect is the window rect less our frame only - never a native edge left inside it */
   RECT win=new RECT();bool calc=m.Msg==0x0083&&Native;if(calc)win=(RECT)Marshal.PtrToStructure(m.LParam,typeof(RECT));
   base.WndProc(ref m);
   if(!Native)return;
   if(calc){var rc=win;int l,t,r,b;Insets(rc.Bottom-rc.Top,out l,out t,out r,out b);
    if(rc.Right-rc.Left>l+r+8&&rc.Bottom-rc.Top>t+b+4){rc.Left+=l;rc.Right-=r;rc.Top+=t;rc.Bottom-=b;}
    else{int line=Math.Max(1,DisplayScale.Px(1));rc.Left+=line;rc.Right-=line;rc.Top+=line;rc.Bottom-=line;}
    Marshal.StructureToPtr(rc,m.LParam,false);if(m.WParam!=IntPtr.Zero)m.Result=IntPtr.Zero;}
   else if(m.Msg==0x0084){int hit=(int)(long)m.Result;if(hit==0||hit==18)m.Result=(IntPtr)1;}/* WM_NCHITTEST: frame = client */
   else if(m.Msg==0x85||m.Msg==0x0F||m.Msg==0x07||m.Msg==0x08||m.Msg==0x2A3)Paint();}/* NC paint, paint, focus, mouse leave: the themed edit redraws its own edge then */
  void Paint(){if(noNative||owner.IsDisposed||!owner.IsHandleCreated||!Native)return;
   try{IntPtr dc=GetWindowDC(owner.Handle);if(dc==IntPtr.Zero)return;try{using(var g=Graphics.FromHdc(dc)){
     int w=owner.Width,h=owner.Height,l,t,r,b;Insets(h,out l,out t,out r,out b);var color=FieldBorder(owner);
     /* the frame strips in the field colour, then the rounded outline */
     /* the whole frame outside the real client rect, so no native edge can show through */
     var cr=new RECT();var cp=new Point(0,0);if(GetClientRect(owner.Handle,ref cr)){cp=owner.PointToScreen(Point.Empty);var wr=new RECT();if(GetWindowRect(owner.Handle,ref wr)){l=cp.X-wr.Left;t=cp.Y-wr.Top;r=w-l-(cr.Right-cr.Left);b=h-t-(cr.Bottom-cr.Top);}}
     using(var fill=new SolidBrush(owner.BackColor)){g.FillRectangle(fill,0,0,w,t);g.FillRectangle(fill,0,h-b,w,b);g.FillRectangle(fill,0,0,l,h);g.FillRectangle(fill,w-r,0,r,h);}
     bool focus=color==DesktopAppearance.Palette.Accent;g.SmoothingMode=SmoothingMode.AntiAlias;float pw=focus?DisplayScale.Px(2f):Math.Max(1f,DisplayScale.Px(1f));
     using(var pen=new Pen(color,pw))using(var path=Round(new RectangleF(pw/2f,pw/2f,w-pw,h-pw),DisplayScale.Px((float)Radius)))g.DrawPath(pen,path);}}finally{ReleaseDC(owner.Handle,dc);}}
   catch(DllNotFoundException){noNative=true;}catch(EntryPointNotFoundException){noNative=true;}}
 }
 internal static Color Blend(Color a,Color b){return Color.FromArgb((a.R+b.R)/2,(a.G+b.G)/2,(a.B+b.B)/2);}
}
}
