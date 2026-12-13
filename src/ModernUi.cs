using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace BeamScheduleFormatter {
// Shared desktop presentation only. No calculation, persistence or access decisions.
static class ModernUi {
 /* one step smaller everywhere (owner, 20 November 2026: "bawasan mo yung font sizes ... para sa lahat") */internal static readonly Font Body = ReportPaperScope.MakeFont(UiScale.Body);
 internal static readonly Font Strong = ReportPaperScope.MakeFont(UiScale.Body, FontStyle.Bold);
 internal static readonly Font Heading = ReportPaperScope.MakeFont(UiScale.Title, FontStyle.Bold);
 internal static Color Surface {get{return DesktopAppearance.Palette.Surface;}}
 internal static Color Input {get{return DesktopAppearance.Palette.Input;}}
 internal static Color Field {get{return DesktopAppearance.Palette.Field;}}
 internal static Color Selection {get{return DesktopAppearance.Palette.Selected;}}
 internal static Color Soft {get{return DesktopAppearance.Palette.Soft;}}
 static readonly ConditionalWeakTable<Form, object> windows = new ConditionalWeakTable<Form, object>();
 static bool installed, applying;static int ownerThread;
 internal static void Install() {
  if(installed)return; installed=true;ownerThread=System.Threading.Thread.CurrentThread.ManagedThreadId;DesktopAppearance.Initialize();
  // Includes modal dialogs and embedded tools which do not call AppBrand.Apply.
  // Only new forms are traversed; do not walk every table on every idle event.
  Application.Idle += delegate {
   if(System.Threading.Thread.CurrentThread.ManagedThreadId!=ownerThread||applying)return; applying=true;
   try { foreach(Form form in Application.OpenForms) {
    UserCapturePolicy.Attach(form);object seen; if(windows.TryGetValue(form,out seen))continue;
    windows.Add(form,new object()); PowTheme.Apply(form); DisplayScale.Window(form); RoundCorners(form);
   } DisplayScale.Flush(); } finally { applying=false; }
  };
 }
 /* rounded window corners (owner, 11 December 2026: "rounded yung windows", mock-up 07): Windows 11 DWM corner preference; older Windows ignore it */
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 static int Ref(Color c){return c.R|(c.G<<8)|(c.B<<16);}
 internal static void RoundCorners(Form form){if(form==null||form.FormBorderStyle==FormBorderStyle.None||!form.TopLevel)return;Action set=()=>{try{int round=2;DwmSetWindowAttribute(form.Handle,33,ref round,4);/* a light title bar like the mock-ups: white caption, dark title text, hairline border (Windows 11) */var pal=DesktopAppearance.Palette;int cap=Ref(pal.Surface),txt=Ref(pal.Ink),edge=Ref(pal.Line);DwmSetWindowAttribute(form.Handle,35,ref cap,4);DwmSetWindowAttribute(form.Handle,36,ref txt,4);DwmSetWindowAttribute(form.Handle,34,ref edge,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}catch(Exception){}};if(form.IsHandleCreated)set();form.HandleCreated+=(s,e)=>set();}
 internal static GraphicsPath Rounded(RectangleF bounds, float radius) {
  var path=new GraphicsPath(); float d=Math.Min(radius*2,Math.Min(bounds.Width,bounds.Height));
  path.AddArc(bounds.Left,bounds.Top,d,d,180,90);path.AddArc(bounds.Right-d,bounds.Top,d,d,270,90);
  path.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);path.AddArc(bounds.Left,bounds.Bottom-d,d,d,90,90);path.CloseFigure();return path;
 }
 internal static void Navigation(TabControl tabs) {
  var nav=tabs as NavigationTabs;if(nav!=null&&nav.StripHidden)return;FolderTabPainter.Attach(tabs);
  tabs.Alignment=TabAlignment.Top;tabs.Multiline=true;tabs.SizeMode=TabSizeMode.Normal;
  /* the mock-up tabs (owner, 11 December 2026: "masyadong nangangain ng space"; "Gayahin yung mockup to the dot"): 4 x 11 px padding around a 13 px caption, scaled to the 9 pt body *//* v16.8.6 (owner, 13 December 2026: "huwag gawin compact"; "ayusin based doon sa apple interface guidelines"): 30 px tabs, 12 px side padding; owner: "HUWAG MASYADONG MALUWAG NA PADDING YUNG SAKTO LANG" */tabs.ItemSize=new Size(0,30);/* 14 (v16.10.1): the native tab is text + 2 x padding - 7 px wide; at 12 every tab was 3 px short of EnsureCaptionRoom and the control was recreated on its first show */tabs.Padding=new Point(14,3);
  tabs.AccessibleName="Bill of Quantities sections";
 }
 internal static bool Primary(string text) {
  return text=="Add entry" || text=="Apply" || text=="Apply deductions" || text=="Build preview" ||
   text=="Save project information" || text=="Save footing" || text=="Open / Link Excel" ||
   text=="Save Bill of Quantities" || text=="Calculate" ||
   // Main action of each dialog (owner, 18 November 2026: button formatting).
   text=="Open selected copy" || text=="Select" || text=="Apply mapping" || text=="Add schedule";
 }
 static readonly Dictionary<string,int> headerWords=new Dictionary<string,int>(StringComparer.Ordinal);
 internal static int HeaderMinimum(string header){int width=60;foreach(string word in (header??"").Split(new[]{' ','\r','\n'},StringSplitOptions.RemoveEmptyEntries)){int measured;if(!headerWords.TryGetValue(word,out measured)){measured=TextRenderer.MeasureText(word,Strong).Width;headerWords.Add(word,measured);}width=Math.Max(width,measured);}return Math.Min(180,width+24);}
 internal static void Buffer(Control control) {
  if(SystemInformation.TerminalServerSession)return;
  var property=typeof(Control).GetProperty("DoubleBuffered",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  if(property!=null)property.SetValue(control,true,null);
 }
}
}
