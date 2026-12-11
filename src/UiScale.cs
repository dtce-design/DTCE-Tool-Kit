using System;
using System.Drawing;
using System.Windows.Forms;

namespace BeamScheduleFormatter {
/* one type scale and one spacing scale for the app's windows (owner, 8 December 2026, /ux-audit "Ayusin"):
   - sizes that differ by less than 10 % look like a mistake: same size or clearly different;
   - a heading is at least 1.5 x the body;
   - three or four text levels only: Small 8, Body 9, Heading 13.5, Title 20 (pt);
   - spacing: three values between things, 8 (tight: inside a group), 16 (default) and 32 (section: between groups), with 1, 2, 4
     only for borders and inner nudges (owner, 8 December 2026, spacing video "One scale / Group with space / Three values"; 6 -> 4,
     12 -> 8, 24 -> 16, 48 -> 32 when snapped down).
   Applied by PowTheme.Apply to every themed control (fonts snapped to the nearest level, ties to the smaller; padding and
   margins snapped down, so a control never needs more room than before). Report paper, drawings and fixed-width
   (monospace) text keep their own sizes. The owner's earlier tab-row behaviour (rows swapping when a tab is chosen) stays. */
static class UiScale {
 internal const float Small=8f,Body=9f,Heading=13.5f,Title=20f;
 static readonly float[] levels={Small,Body,Heading,Title};
 static readonly int[] steps={0,1,2,4,8,16,32};
 internal const int Tight=8,Default=16,Section=32;
 internal static float Font(float size){float best=levels[0];foreach(var l in levels)if(Math.Abs(size-l)<Math.Abs(size-best)-0.001f)best=l;return best;}
 internal static int Space(int v){if(v<=0||v>48)return v;int r=0;foreach(var s in steps)if(s<=v)r=s;return r;}
 internal static Padding Space(Padding p){var q=new Padding(Space(p.Left),Space(p.Top),Space(p.Right),Space(p.Bottom));return q;}
 static bool Fixed(Font f){string n=f.FontFamily.Name;return n.IndexOf("Consolas",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Courier",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Mono",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Lucida Console",StringComparison.OrdinalIgnoreCase)>=0;}
 /* the app font (owner, 8 December 2026: "Palitan mo yung App font", chose Bahnschrift; Segoe UI where it is missing) */
 internal static string Family{get{return ReportPaperScope.UiFamily;}}
 internal static Font Regular(float size,FontStyle style=FontStyle.Regular){return AppFonts.Make(ReportPaperScope.UiFamily,size,style);}
 internal static Font Medium(float size){return AppFonts.Available?AppFonts.Make(AppFonts.Medium,size):Regular(size);}
 internal static Font Semibold(float size,FontStyle style=FontStyle.Regular){return AppFonts.Make(ReportPaperScope.UiSemibold,size,style);}
 static string Mapped(string name){
  if(ReportPaperScope.Active)return name;
  if(name=="Segoe UI Semibold"||name=="Segoe UI Bold"||name=="Bahnschrift SemiBold")return ReportPaperScope.UiSemibold;
  if(name=="Segoe UI"||name=="Microsoft Sans Serif"||name=="Tahoma"||name=="Arial"||name=="Segoe UI Variable"||name=="Bahnschrift")return ReportPaperScope.UiFamily;
  return name;}
 internal static Font Snap(Font f){if(f==null||f.Unit!=GraphicsUnit.Point||Fixed(f))return f;float n=Font(f.SizeInPoints);string fam=Mapped(f.FontFamily.Name);
  if(Math.Abs(n-f.SizeInPoints)<0.01f&&fam==f.FontFamily.Name)return f;
  try{return AppFonts.Make(fam,n,f.Style);}catch(ArgumentException){return new Font(f.FontFamily,n,f.Style,GraphicsUnit.Point);}}
 internal static void Apply(Control c){
  if(c==null||c.IsDisposed)return;
  /* a container that rescales its children by its font keeps its own font */
  var cc=c as ContainerControl;bool scales=cc!=null&&cc.AutoScaleMode==AutoScaleMode.Font;
  var f=c.Font;var parent=c.Parent;
  if(f!=null&&(parent==null||!f.Equals(parent.Font))){
   if(scales){/* keep its size (no rescale of the layout); only the family follows the app font */
    string fam=Mapped(f.FontFamily.Name);if(f.Unit==GraphicsUnit.Point&&!Fixed(f)&&fam!=f.FontFamily.Name){try{var nf=AppFonts.Make(fam,f.SizeInPoints,f.Style);cc.AutoScaleMode=AutoScaleMode.None;c.Font=nf;}catch(ArgumentException){}}}
   else{var n=Snap(f);if(!ReferenceEquals(n,f))c.Font=n;}}
  var grid=c as DataGridView;
  if(grid!=null){grid.DefaultCellStyle.Font=Snap(grid.DefaultCellStyle.Font);grid.ColumnHeadersDefaultCellStyle.Font=Snap(grid.ColumnHeadersDefaultCellStyle.Font);
   grid.DefaultCellStyle.Padding=Space(grid.DefaultCellStyle.Padding);grid.ColumnHeadersDefaultCellStyle.Padding=Space(grid.ColumnHeadersDefaultCellStyle.Padding);
   foreach(DataGridViewColumn col in grid.Columns){if(col.HasDefaultCellStyle&&col.DefaultCellStyle.Font!=null)col.DefaultCellStyle.Font=Snap(col.DefaultCellStyle.Font);if(col.HeaderCell.HasStyle&&col.HeaderCell.Style.Font!=null)col.HeaderCell.Style.Font=Snap(col.HeaderCell.Style.Font);}}
  if(!(c is Form))c.Margin=Space(c.Margin);
  c.Padding=Space(c.Padding);
 }
}
}
