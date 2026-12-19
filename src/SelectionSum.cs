using System;using System.Drawing;using System.Globalization;using System.Linq;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Sum of the selected numbers, as on Excel's status bar (owner, 19 December 2026: "kapag nagselect ako ng no. sana makita ko yung sum").
   With two or more cells holding numbers selected, a small box at the bottom right of the table shows Sum, Count and Average;
   text cells, blanks and hidden cells are left out. It never changes the cells. */
static class SelectionSum {
 static readonly ConditionalWeakTable<DataGridView,Label> boxes=new ConditionalWeakTable<DataGridView,Label>();
 internal static void Attach(DataGridView g){if(g==null)return;Label seen;if(boxes.TryGetValue(g,out seen))return;
  var box=new Label{AutoSize=true,Visible=false,Padding=new Padding(8,4,8,4),BackColor=DesktopAppearance.Palette.Surface,ForeColor=DesktopAppearance.Palette.Ink,BorderStyle=BorderStyle.FixedSingle,Font=UiScale.Regular(UiScale.Small),Cursor=Cursors.Default};
  boxes.Add(g,box);g.Controls.Add(box);
  Timer timer=null;
  Action update=()=>{if(g.IsDisposed)return;string text=Text(g);if(text==null){box.Visible=false;return;}box.Text=text;Place(g,box);box.Visible=true;box.BringToFront();};
  g.SelectionChanged+=(s,e)=>{if(timer==null){timer=new Timer{Interval=120};timer.Tick+=(o,a)=>{timer.Stop();update();};g.Disposed+=(o,a)=>timer.Dispose();}timer.Stop();timer.Start();};
  g.CellValueChanged+=(s,e)=>{if(box.Visible)update();};
  g.SizeChanged+=(s,e)=>{if(box.Visible)Place(g,box);};g.Scroll+=(s,e)=>{if(box.Visible)Place(g,box);};}
 static void Place(DataGridView g,Label box){int bottom=g.ClientSize.Height,right=g.ClientSize.Width;foreach(Control c in g.Controls){if(c is HScrollBar&&c.Visible)bottom=Math.Min(bottom,c.Top);if(c is VScrollBar&&c.Visible)right=Math.Min(right,c.Left);}
  box.Location=new Point(Math.Max(0,right-box.Width-DisplayScale.Px(6)),Math.Max(0,bottom-box.Height-DisplayScale.Px(6)));}
 internal static string Text(DataGridView g){var cells=g.SelectedCells;if(cells.Count<2)return null;double sum=0;int n=0;
  foreach(DataGridViewCell cell in cells){if(!cell.Visible||cell.OwningRow.IsNewRow)continue;double v;if(Number(cell.Value,out v)||Number(cell.FormattedValue,out v)){sum+=v;n++;}}
  if(n<2)return null;return Format(sum,n);}
 internal static string Format(double sum,int n){return "Sum: "+Show(sum)+"     Count: "+n+"     Average: "+Show(sum/n);}
 static string Show(double v){return Math.Abs(v)>=1e9?v.ToString("G6",CultureInfo.InvariantCulture):v.ToString("#,##0.####",CultureInfo.InvariantCulture);}
 internal static bool Number(object value,out double v){v=0;if(value==null||value is bool)return false;if(value is double||value is float||value is decimal||value is int||value is long||value is short){v=Convert.ToDouble(value,CultureInfo.InvariantCulture);return !double.IsNaN(v)&&!double.IsInfinity(v);}
  var s=Convert.ToString(value,CultureInfo.InvariantCulture);if(s==null)return false;s=s.Trim();if(s.EndsWith(" (auto)"))s=s.Substring(0,s.Length-7).Trim();s=s.Replace(",","");if(s.StartsWith("PHP ",StringComparison.OrdinalIgnoreCase))s=s.Substring(4);if(s.StartsWith("₱"))s=s.Substring(1);if(s.EndsWith("%"))return false;
  return s.Length>0&&double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&!double.IsNaN(v)&&!double.IsInfinity(v);}
}
}
