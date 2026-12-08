using System;
using System.Drawing;
using System.Windows.Forms;

namespace BeamScheduleFormatter {
/* one type scale and one spacing scale for the app's windows (owner, 8 December 2026, /ux-audit "Ayusin"):
   - sizes that differ by less than 10 % look like a mistake: same size or clearly different;
   - a heading is at least 1.5 x the body;
   - three or four text levels only: Small 8, Body 9, Heading 13.5, Title 20 (pt);
   - spacing is equal or double: 1, 2, 4, 6, 8, 12, 16, 24, 32, 48 px.
   Applied by PowTheme.Apply to every themed control (fonts snapped to the nearest level, ties to the smaller; padding and
   margins snapped down, so a control never needs more room than before). Report paper, drawings and fixed-width
   (monospace) text keep their own sizes. The owner's earlier tab-row behaviour (rows swapping when a tab is chosen) stays. */
static class UiScale {
 internal const float Small=8f,Body=9f,Heading=13.5f,Title=20f;
 static readonly float[] levels={Small,Body,Heading,Title};
 static readonly int[] steps={0,1,2,4,6,8,12,16,24,32,48};
 internal static float Font(float size){float best=levels[0];foreach(var l in levels)if(Math.Abs(size-l)<Math.Abs(size-best)-0.001f)best=l;return best;}
 internal static int Space(int v){if(v<=0||v>48)return v;int r=0;foreach(var s in steps)if(s<=v)r=s;return r;}
 internal static Padding Space(Padding p){var q=new Padding(Space(p.Left),Space(p.Top),Space(p.Right),Space(p.Bottom));return q;}
 static bool Fixed(Font f){string n=f.FontFamily.Name;return n.IndexOf("Consolas",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Courier",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Mono",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Lucida Console",StringComparison.OrdinalIgnoreCase)>=0;}
 internal static Font Snap(Font f){if(f==null||f.Unit!=GraphicsUnit.Point||Fixed(f))return f;float n=Font(f.SizeInPoints);return Math.Abs(n-f.SizeInPoints)<0.01f?f:new Font(f.FontFamily,n,f.Style,GraphicsUnit.Point);}
 internal static void Apply(Control c){
  if(c==null||c.IsDisposed)return;
  /* a container that rescales its children by its font keeps its own font */
  var cc=c as ContainerControl;bool scales=cc!=null&&cc.AutoScaleMode==AutoScaleMode.Font;
  var f=c.Font;var parent=c.Parent;
  if(!scales&&f!=null&&(parent==null||!f.Equals(parent.Font))){var n=Snap(f);if(!ReferenceEquals(n,f))c.Font=n;}
  var grid=c as DataGridView;
  if(grid!=null){grid.DefaultCellStyle.Font=Snap(grid.DefaultCellStyle.Font);grid.ColumnHeadersDefaultCellStyle.Font=Snap(grid.ColumnHeadersDefaultCellStyle.Font);
   grid.DefaultCellStyle.Padding=Space(grid.DefaultCellStyle.Padding);grid.ColumnHeadersDefaultCellStyle.Padding=Space(grid.ColumnHeadersDefaultCellStyle.Padding);
   foreach(DataGridViewColumn col in grid.Columns){if(col.HasDefaultCellStyle&&col.DefaultCellStyle.Font!=null)col.DefaultCellStyle.Font=Snap(col.DefaultCellStyle.Font);if(col.HeaderCell.HasStyle&&col.HeaderCell.Style.Font!=null)col.HeaderCell.Style.Font=Snap(col.HeaderCell.Style.Font);}}
  if(!(c is Form))c.Margin=Space(c.Margin);
  c.Padding=Space(c.Padding);
 }
}
}
