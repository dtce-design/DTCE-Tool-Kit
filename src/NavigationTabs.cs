using System;using System.Drawing;using System.Linq;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
class NavigationTabs:TabControl {
 bool sizing,measurePending,stripHidden;
 // Owner (17 November 2026): a section with only one sheet shows it directly, without a single sub tab.
 internal bool StripHidden{get{return stripHidden;}set{stripHidden=value;if(value){Appearance=TabAppearance.FlatButtons;SizeMode=TabSizeMode.Fixed;ItemSize=new Size(0,1);}}}
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wparam,IntPtr lparam);
 protected override bool ShowFocusCues{get{return false;}}
 internal static bool KeyboardFocusVisible(TabControl tabs){return false;}
 public NavigationTabs(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,false);SetStyle(ControlStyles.ResizeRedraw,true);Appearance=TabAppearance.Normal;Alignment=TabAlignment.Top;Multiline=true;SizeMode=TabSizeMode.Normal;}
 void HideNativeFocus(){if(IsHandleCreated)SendMessage(Handle,0x128,new IntPtr(0x10001),IntPtr.Zero);}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);HideNativeFocus();ScheduleCaptionMeasure();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);HideNativeFocus();}
 protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);HideNativeFocus();ScheduleCaptionMeasure();Invalidate();}
 protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);ScheduleCaptionMeasure();}
 protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ScheduleCaptionMeasure();}
 // Padding can recreate the native handle. Never change it inside handle creation,
 // layout or tab-selection notifications; wait until that native operation returns.
 void ScheduleCaptionMeasure(){if(sizing||measurePending||!IsHandleCreated||IsDisposed||Disposing)return;measurePending=true;try{BeginInvoke((Action)(()=>{measurePending=false;if(!IsDisposed&&!Disposing&&IsHandleCreated)EnsureCaptionRoom();}));}catch(InvalidOperationException){measurePending=false;}}
 void EnsureCaptionRoom(){if(stripHidden||sizing||!IsHandleCreated||TabCount==0||Width<200)return;sizing=true;try{for(int pass=0;pass<3;pass++){int deficit=0;for(int i=0;i<TabCount;i++){int needed=TextRenderer.MeasureText(TabPages[i].Text,Font,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width+20;deficit=Math.Max(deficit,needed-GetTabRect(i).Width);}if(deficit<=0||Padding.X>=80)break;Padding=new Point(Math.Min(80,Padding.X+(deficit+1)/2+4),Padding.Y);}}finally{sizing=false;}}
 protected override void WndProc(ref Message m){if(!stripHidden&&FolderTabPainter.Mouse(this,ref m))return;base.WndProc(ref m);if(m.Msg==0x129)m.Result=new IntPtr(m.Result.ToInt64()|1);if(IsDisposed||!IsHandleCreated)return;if(stripHidden)return;if(m.Msg==0xF)using(var graphics=Graphics.FromHwnd(Handle))FolderTabPainter.Strip(this,graphics);else if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero)try{using(var graphics=Graphics.FromHdc(m.WParam))FolderTabPainter.Strip(this,graphics);}catch(Exception){}/* WM_PRINT: screenshots too */else if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero)using(var graphics=Graphics.FromHdc(m.WParam))FolderTabPainter.Strip(this,graphics);}
}
/* TabPages.Insert does nothing on Windows before the tab control has its handle (the Beam Design "STAAD beams" and Pile Cap "STAAD support"
   tabs never showed, owner, 5 December 2026: "asan diyan?"): the pages are put back in order with Add only. */
static class TabOrder {
 internal static void Insert(TabControl tabs,int at,TabPage page){var list=tabs.TabPages.Cast<TabPage>().Where(p=>p!=page).ToList();at=Math.Max(0,Math.Min(at,list.Count));list.Insert(at,page);
  var keep=tabs.SelectedTab;tabs.SuspendLayout();try{tabs.TabPages.Clear();foreach(var p in list)tabs.TabPages.Add(p);if(keep!=null&&list.Contains(keep))tabs.SelectedTab=keep;}finally{tabs.ResumeLayout();}}
}
}
