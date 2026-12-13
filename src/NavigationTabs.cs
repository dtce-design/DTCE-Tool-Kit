using System;using System.Drawing;using System.Linq;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
class NavigationTabs:TabControl {
 bool sizing,measurePending,stripHidden;
 // Owner (17 November 2026): a section with only one sheet shows it directly, without a single sub tab.
 internal bool StripHidden{get{return stripHidden;}set{stripHidden=value;if(value){Appearance=TabAppearance.FlatButtons;SizeMode=TabSizeMode.Fixed;ItemSize=new Size(0,1);}}}
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wparam,IntPtr lparam);
 protected override bool ShowFocusCues{get{return false;}}
 internal static bool KeyboardFocusVisible(TabControl tabs){return false;}
 /* v16.10.1 (owner, 13 December 2026: "mabagal lumipat sa kabilang tabs, super bagal din iload yung laman"): the theme values are set here, before
    the window exists - set later (PowTheme.StyleTabs / ModernUi.Navigation on the first visit of a page), DrawMode, ShowToolTips and Padding each
    recreated the tab control with every control under it (about 60 % of a first open on the Windows CI probe). Keep them equal to StyleTabs. */
 public NavigationTabs(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,false);SetStyle(ControlStyles.ResizeRedraw,true);Appearance=TabAppearance.Normal;Alignment=TabAlignment.Top;Multiline=true;SizeMode=TabSizeMode.Normal;
  DrawMode=TabDrawMode.OwnerDrawFixed;ShowToolTips=true;ItemSize=new Size(0,30);Padding=new Point(12,3);try{Font=UiScale.Medium(UiScale.Body);}catch(Exception){}}
 void HideNativeFocus(){if(IsHandleCreated)SendMessage(Handle,0x128,new IntPtr(0x10001),IntPtr.Zero);}
 protected override void OnHandleCreated(EventArgs e){nativePadX=Padding.X;base.OnHandleCreated(e);HideNativeFocus();ScheduleCaptionMeasure();TabWarm.Add(this);}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);HideNativeFocus();}
 /* owner's video (12 December 2026: "bat ganon nagloload?"): the window is frozen from the click until the new page has been built and laid
    out, then drawn once - no grey half-built page in between */
 bool frozen;Timer thawTimer;
 /* owner (12 December 2026: "Antagal ng 1.5sec"): the safety thaw is 0.3 s (was 1.5 s), the page is drawn right after the selection
    handlers return (one posted message, was two), and a click on the tab already chosen never freezes */
 void Freeze(){if(frozen||stripHidden||!IsHandleCreated||!Visible)return;frozen=true;SendMessage(Handle,0x0B,IntPtr.Zero,IntPtr.Zero);if(thawTimer==null){thawTimer=new Timer{Interval=300};thawTimer.Tick+=(a,b)=>Thaw();}thawTimer.Stop();thawTimer.Start();}
 /* v16.8.6 (owner, 13 December 2026: "ayusin mo din yung mabagal na pag-load ng tabs"; video: pages painted as grey / white blocks): before
    the strip is thawed, the new page gets its pending display scaling, every child window and its layout, so it is drawn once, whole */
 void Ready(){var page=SelectedTab;if(page==null||page.IsDisposed)return;try{DisplayScale.Flush();TabWarm.Handles(page,int.MaxValue);page.PerformLayout();}catch(Exception){}}
 void Thaw(){if(thawTimer!=null)thawTimer.Stop();if(!frozen)return;if(!IsDisposed&&IsHandleCreated)Ready();frozen=false;if(IsDisposed||!IsHandleCreated)return;SendMessage(Handle,0x0B,(IntPtr)1,IntPtr.Zero);try{RedrawWindow(Handle,IntPtr.Zero,IntPtr.Zero,0x0001|0x0004|0x0080|0x0100);}catch(Exception){Refresh();}}
 [DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr h,IntPtr rect,IntPtr region,uint flags);
 protected override void OnSelecting(TabControlCancelEventArgs e){base.OnSelecting(e);if(!e.Cancel&&e.TabPageIndex!=SelectedIndex)Freeze();}
 protected override void OnSelectedIndexChanged(EventArgs e){try{base.OnSelectedIndexChanged(e);}finally{if(frozen)try{BeginInvoke((Action)Thaw);}catch(InvalidOperationException){Thaw();}}HideNativeFocus();ScheduleCaptionMeasure();Invalidate();}
 protected override void OnHandleDestroyed(EventArgs e){frozen=false;if(thawTimer!=null)thawTimer.Stop();base.OnHandleDestroyed(e);}
 protected override void Dispose(bool disposing){if(disposing&&thawTimer!=null){thawTimer.Dispose();thawTimer=null;}base.Dispose(disposing);}
 protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);ScheduleCaptionMeasure();}
 protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ScheduleCaptionMeasure();}
 // Padding can recreate the native handle. Never change it inside handle creation,
 // layout or tab-selection notifications; wait until that native operation returns.
 void ScheduleCaptionMeasure(){if(sizing||measurePending||!IsHandleCreated||IsDisposed||Disposing)return;measurePending=true;try{BeginInvoke((Action)(()=>{measurePending=false;if(!IsDisposed&&!Disposing&&IsHandleCreated)EnsureCaptionRoom();}));}catch(InvalidOperationException){measurePending=false;}}
 void EnsureCaptionRoom(){if(stripHidden||sizing||!IsHandleCreated||TabCount==0||Width<200)return;sizing=true;try{for(int pass=0;pass<3;pass++){int deficit=0;for(int i=0;i<TabCount;i++){int needed=TextRenderer.MeasureText(TabPages[i].Text,Font,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width+20;deficit=Math.Max(deficit,needed-GetTabRect(i).Width);}if(deficit<=0||nativePadX>=80)break;if(OpenTimings.On){int worst=0,wd=int.MinValue;for(int i=0;i<TabCount;i++){int d=TextRenderer.MeasureText(TabPages[i].Text,Font,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width+20-GetTabRect(i).Width;if(d>wd){wd=d;worst=i;}}OpenTimings.Add("caption room: \""+TabPages[worst].Text+"\" font "+Font.Name+" "+Font.SizeInPoints+" measured "+TextRenderer.MeasureText(TabPages[worst].Text,Font,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width+" tab "+GetTabRect(worst).Width+" padding "+nativePadX+" deficit "+deficit+" visible "+Visible+" draw "+DrawMode);}int before=GetTabRect(0).Width,x=Math.Min(80,nativePadX+(deficit+1)/2+4);SetNativePadding(x);/* the native control did not measure again: the Padding property (recreates the window) */if(GetTabRect(0).Width<=before){Padding=new Point(x,Padding.Y);nativePadX=x;}}}finally{sizing=false;}}
 /* v16.10.1: the caption room goes to the native control (TCM_SETPADDING + WM_SETFONT to measure again); the Padding property recreated the
    tab control and every control under it on each step (Windows CI probe: about a quarter of a first open) */
 int nativePadX;
 void SetNativePadding(int x){nativePadX=x;SendMessage(Handle,0x132B,IntPtr.Zero,(IntPtr)((x&0xFFFF)|((Padding.Y&0xFFFF)<<16)));if(ItemSize.Height>0)SendMessage(Handle,0x1329,IntPtr.Zero,(IntPtr)((ItemSize.Width&0xFFFF)|((ItemSize.Height&0xFFFF)<<16)));SendMessage(Handle,0x30,SendMessage(Handle,0x31,IntPtr.Zero,IntPtr.Zero),(IntPtr)1);PerformLayout();Invalidate();}
 [StructLayout(LayoutKind.Sequential)]struct PAINTSTRUCT{public IntPtr hdc;public int fErase;public int l,t,r,b;public int fRestore,fIncUpdate;[MarshalAs(UnmanagedType.ByValArray,SizeConst=32)]public byte[] rgb;}
 [DllImport("user32.dll")]static extern IntPtr BeginPaint(IntPtr h,out PAINTSTRUCT ps);
 [DllImport("user32.dll")]static extern bool EndPaint(IntPtr h,ref PAINTSTRUCT ps);
 /* rows wrap in their own order with their natural widths (no stretching): the laid-out rows of FolderTabPainter.Rows then fit */
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.Style|=0x0800;/* TCS_RAGGEDRIGHT */return cp;}}
 /* owner (12 December 2026: "yung active tab bumababa ba yun pa din ang mechanism?"): the native control is painted into a bitmap and our strip
    over it before anything reaches the screen, so the Windows row swap (chosen row moved to the bottom) never flashes */
 bool BufferedPaint(ref Message m){if(stripHidden||!IsHandleCreated||ClientSize.Width<1||ClientSize.Height<1||!PowTheme.IsPrepared(this))return false;
  PAINTSTRUCT ps;IntPtr hdc;try{hdc=BeginPaint(Handle,out ps);}catch(Exception){return false;}
  try{using(var bmp=new Bitmap(ClientSize.Width,ClientSize.Height))using(var g=Graphics.FromImage(bmp)){
    using(var back=new SolidBrush(DesktopAppearance.Palette.Background))g.FillRectangle(back,0,0,bmp.Width,bmp.Height);
    IntPtr mdc=g.GetHdc();try{/* PRF_CLIENT only (v16.10.1): PRF_CHILDREN printed the whole page into the bitmap on every repaint, the children paint themselves */var print=Message.Create(Handle,0x318,mdc,(IntPtr)0x4);base.WndProc(ref print);}finally{g.ReleaseHdc(mdc);}
    FolderTabPainter.Strip(this,g);
    using(var screen=Graphics.FromHdc(hdc))screen.DrawImageUnscaled(bmp,0,0);}}
  catch(Exception){}finally{EndPaint(Handle,ref ps);}
  m.Result=IntPtr.Zero;return true;}
 protected override void WndProc(ref Message m){if(!stripHidden&&FolderTabPainter.Mouse(this,ref m))return;if(m.Msg==0xF&&BufferedPaint(ref m))return;if(m.Msg==0x14&&!stripHidden&&PowTheme.IsPrepared(this)){m.Result=(IntPtr)1;return;}base.WndProc(ref m);if(m.Msg==0x129)m.Result=new IntPtr(m.Result.ToInt64()|1);if(IsDisposed||!IsHandleCreated)return;if(stripHidden)return;if(m.Msg==0xF)using(var graphics=Graphics.FromHwnd(Handle))FolderTabPainter.Strip(this,graphics);else if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero)try{using(var graphics=Graphics.FromHdc(m.WParam))FolderTabPainter.Strip(this,graphics);}catch(Exception){}/* WM_PRINT: screenshots too */else if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero)using(var graphics=Graphics.FromHdc(m.WParam))FolderTabPainter.Strip(this,graphics);}
}
/* v16.8.6: the pages not shown get their child windows ahead of time, a few at a time while the app is idle (at most 25 ms per tick), so the
   first click on a large tab (Foundations, Staircase, Beam Design) no longer builds hundreds of windows while the page paints */
static class TabWarm {
 static readonly System.Collections.Generic.List<WeakReference> queue=new System.Collections.Generic.List<WeakReference>();static Timer timer;
 internal static void Add(TabControl tabs){if(tabs==null)return;foreach(TabPage p in tabs.TabPages)queue.Add(new WeakReference(p));
  if(timer==null){timer=new Timer{Interval=60};timer.Tick+=(a,b)=>Step();}if(!timer.Enabled)timer.Start();}
 static void Step(){var watch=System.Diagnostics.Stopwatch.StartNew();
  while(queue.Count>0&&watch.ElapsedMilliseconds<25){var page=queue[0].Target as TabPage;
   if(page==null||page.IsDisposed||page.Parent==null||!page.Parent.IsHandleCreated){queue.RemoveAt(0);continue;}
   if(Handles(page,25-(int)watch.ElapsedMilliseconds))queue.RemoveAt(0);}
  if(queue.Count==0&&timer!=null)timer.Stop();}
 /* true when every control under the page has its window */
 internal static bool Handles(Control c,int budgetMs){var watch=System.Diagnostics.Stopwatch.StartNew();var stack=new System.Collections.Generic.Stack<Control>();stack.Push(c);
  while(stack.Count>0){var x=stack.Pop();if(x.IsDisposed||x.Disposing)continue;
   if(!x.IsHandleCreated){if(watch.ElapsedMilliseconds>=budgetMs)return false;try{var h=x.Handle;}catch(Exception){continue;}}
   foreach(Control child in x.Controls)stack.Push(child);}
  return true;}
}
/* TabPages.Insert does nothing on Windows before the tab control has its handle (the Beam Design "STAAD beams" and Pile Cap "STAAD support"
   tabs never showed, owner, 5 December 2026: "asan diyan?"): the pages are put back in order with Add only. */
static class TabOrder {
 internal static void Insert(TabControl tabs,int at,TabPage page){var list=tabs.TabPages.Cast<TabPage>().Where(p=>p!=page).ToList();at=Math.Max(0,Math.Min(at,list.Count));list.Insert(at,page);
  var keep=tabs.SelectedTab;tabs.SuspendLayout();try{tabs.TabPages.Clear();foreach(var p in list)tabs.TabPages.Add(p);if(keep!=null&&list.Contains(keep))tabs.SelectedTab=keep;}finally{tabs.ResumeLayout();}}
}
}
