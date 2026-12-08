using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BeamScheduleFormatter {
/* Sharp text at every display scale (owner, 8 December 2026: "sa lahat ng scale gawin UHD"; "hindi basta readable yung text sa kahit anong
   screen monitor scale"). The process is made system DPI aware before the first window, so Windows no longer stretches a 96 DPI bitmap:
   text, report pages and drawings are drawn at the real resolution. Fonts are in points and grow by themselves; the pixel layouts (sizes,
   positions, margins, grid columns, tab strips) are multiplied by the scale factor once per control (Scale), on the idle pass after the code that
   builds a window or adds controls has run. At 100 % nothing changes. "Compatible" in Workspace settings keeps the earlier stretched mode
   (with GDI scaling) for a window that does not look right. */
static class DisplayScale {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);
 [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
 [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
 [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc,int index);
 /* the multiplier for pixel layouts: system DPI / 96, 1 when the process is not DPI aware */
 internal static float Factor=1f;
 internal static bool Aware;
 internal static bool Compatible;
 static readonly ConditionalWeakTable<Control,object> done=new ConditionalWeakTable<Control,object>();
 static readonly List<Control> pending=new List<Control>();
 /* first thing in Main, before any window exists */
 internal static void Init(){
  try{Compatible=AppearancePreferences.ReadFlag(DesktopAppearance.StoragePath,"compatibleScaling");}catch(Exception){Compatible=false;}
  string test=Environment.GetEnvironmentVariable("DTCE_UI_SCALE");float forced;
  if(!string.IsNullOrEmpty(test)&&float.TryParse(test,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out forced)&&forced>=1f&&forced<=4f){Factor=forced;Aware=forced>1.01f;return;}
  if(Compatible||Environment.OSVersion.Platform!=PlatformID.Win32NT)return;
  try{try{Aware=SetProcessDpiAwareness(1)==0;}catch(EntryPointNotFoundException){Aware=SetProcessDPIAware();}catch(DllNotFoundException){Aware=SetProcessDPIAware();}}catch(Exception){Aware=false;}
  if(!Aware)return;
  try{var dc=GetDC(IntPtr.Zero);try{int dpi=GetDeviceCaps(dc,88);if(dpi>0)Factor=dpi/96f;}finally{ReleaseDC(IntPtr.Zero,dc);}}catch(Exception){Factor=1f;}
  if(Factor<1.01f)Factor=1f;}
 internal static int Px(int v){return (int)Math.Round(v*Factor);}
 internal static float Px(float v){return v*Factor;}
 internal static Size Px(Size s){return new Size(Px(s.Width),Px(s.Height));}
 internal static bool Active{get{return Factor>1.01f;}}
 /* a new window, after PowTheme.Apply on the idle pass */
 internal static void Window(Form form){if(!Active||form==null||form.IsDisposed)return;object seen;if(done.TryGetValue(form,out seen))return;
  if(!form.TopLevel){ScaleTree(form);Watch(form);return;}
  var screen=Screen.FromControl(form).WorkingArea;bool centered=form.StartPosition==FormStartPosition.CenterScreen||form.StartPosition==FormStartPosition.CenterParent;
  var min=form.MinimumSize;form.MinimumSize=Size.Empty;
  bool max=form.WindowState==FormWindowState.Maximized;
  ScaleTree(form);
  if(!min.IsEmpty)form.MinimumSize=new Size(Math.Min(Px(min.Width),screen.Width),Math.Min(Px(min.Height),screen.Height));
  if(!max&&form.WindowState==FormWindowState.Normal){var b=form.Bounds;int w=Math.Min(b.Width,screen.Width),h=Math.Min(b.Height,screen.Height);int x=b.X,y=b.Y;
   if(centered&&form.Owner!=null){var o=form.Owner.Bounds;x=o.X+(o.Width-w)/2;y=o.Y+(o.Height-h)/2;}else if(centered){x=screen.X+(screen.Width-w)/2;y=screen.Y+(screen.Height-h)/2;}
   x=Math.Max(screen.X,Math.Min(x,screen.Right-w));y=Math.Max(screen.Y,Math.Min(y,screen.Bottom-h));form.Bounds=new Rectangle(x,y,w,h);}
  Watch(form);}
 /* controls added later (rebuilt pages, report tabs, rows of inputs) are scaled on the next idle pass, after their own sizes are set */
 static void Watch(Control c){c.ControlAdded+=Added;foreach(Control child in c.Controls)Watch(child);}
 static void Added(object sender,ControlEventArgs e){if(!Active||e.Control==null)return;object seen;if(done.TryGetValue(e.Control,out seen))return;if(!pending.Contains(e.Control))pending.Add(e.Control);}
 internal static void Flush(){if(!Active||pending.Count==0)return;var list=pending.ToArray();pending.Clear();
  foreach(var c in list){if(c.IsDisposed||c.Parent==null)continue;object seen;if(done.TryGetValue(c,out seen))continue;bool parentPending=false;for(var p=c.Parent;p!=null;p=p.Parent)if(Array.IndexOf(list,p)>=0){parentPending=true;break;}if(parentPending)continue;
   if(c.Parent!=null){object ps;if(!done.TryGetValue(c.Parent,out ps))continue;}
   ScaleTree(c);Watch(c);}}
 /* Control.Scale multiplies the location, size, margin and padding of the control and its children; the rest is done here */
 static void ScaleTree(Control root){var k=new SizeF(Factor,Factor);var all=new List<Control>();Collect(root,all);
  root.SuspendLayout();try{
   foreach(var c in all){var tl=c as TableLayoutPanel;if(tl!=null){foreach(ColumnStyle s in tl.ColumnStyles)if(s.SizeType==SizeType.Absolute)s.Width=s.Width*Factor;foreach(RowStyle s in tl.RowStyles)if(s.SizeType==SizeType.Absolute)s.Height=s.Height*Factor;}
    var tc=c as TabControl;if(tc!=null){if(tc.ItemSize.Height>0)tc.ItemSize=new Size(Px(tc.ItemSize.Width),Px(tc.ItemSize.Height));tc.Padding=new Point(Px(tc.Padding.X),Px(tc.Padding.Y));}
    var ts=c as ToolStrip;if(ts!=null)ts.ImageScalingSize=Px(ts.ImageScalingSize);
    var lv=c as ListView;if(lv!=null)foreach(ColumnHeader h in lv.Columns)h.Width=Px(h.Width);
    var gv=c as DataGridView;if(gv!=null)Grid(gv);
    var sc=c as SplitContainer;if(sc!=null){try{sc.Panel1MinSize=Px(sc.Panel1MinSize);sc.Panel2MinSize=Px(sc.Panel2MinSize);}catch(Exception){}}}
   var split=new List<KeyValuePair<SplitContainer,int>>();foreach(var c in all){var sc=c as SplitContainer;if(sc!=null)split.Add(new KeyValuePair<SplitContainer,int>(sc,sc.SplitterDistance));}
   root.Scale(k);
   foreach(var s in split){try{int want=Px(s.Value);int room=(s.Key.Orientation==Orientation.Vertical?s.Key.Width:s.Key.Height)-s.Key.Panel2MinSize-s.Key.SplitterWidth;if(want>s.Key.Panel1MinSize&&want<room)s.Key.SplitterDistance=want;}catch(Exception){}}
   foreach(var c in all){if(!done.TryGetValue(c,out _o))done.Add(c,new object());var lb=c as Label;if(lb!=null&&!lb.MaximumSize.IsEmpty)lb.MaximumSize=new Size(Px(lb.MaximumSize.Width),Px(lb.MaximumSize.Height));}
  }finally{root.ResumeLayout(true);}}
 static object _o;
 static void Collect(Control c,List<Control> all){all.Add(c);foreach(Control child in c.Controls){object seen;if(done.TryGetValue(child,out seen))continue;Collect(child,all);}}
 static void Grid(DataGridView g){
  try{if(g.ColumnHeadersHeightSizeMode!=DataGridViewColumnHeadersHeightSizeMode.AutoSize)g.ColumnHeadersHeight=Math.Min(32768,Px(g.ColumnHeadersHeight));}catch(Exception){}
  try{g.RowTemplate.Height=Px(g.RowTemplate.Height);g.RowHeadersWidth=Math.Max(4,Px(g.RowHeadersWidth));}catch(Exception){}
  foreach(DataGridViewColumn col in g.Columns){try{col.MinimumWidth=Math.Max(2,Px(col.MinimumWidth));if(col.AutoSizeMode!=DataGridViewAutoSizeColumnMode.Fill)col.Width=Math.Min(65535,Px(col.Width));}catch(Exception){}}
  if(g.AutoSizeRowsMode==DataGridViewAutoSizeRowsMode.None)foreach(DataGridViewRow row in g.Rows){try{row.Height=Math.Min(65535,Px(row.Height));}catch(Exception){}}}
}
}
