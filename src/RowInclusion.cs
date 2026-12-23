using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;using System.Xml;
namespace BeamScheduleFormatter {
// Include / exclude a row from the totals (owner, 18 November 2026: "lagyan ng additional check box sa pinaka left after
// X to include or exclude from totals"). The box is drawn in the row header next to the delete x, so no data column
// index changes. An excluded row keeps its inputs: they are held aside and the row's cells are blank while it is
// excluded, so every calculation, total, BOQ line and Excel output treats it as an empty row. The held values are
// still shown (grey) and are saved with the project (entry attribute x="1").
sealed class RowExclusion {internal object[] Values;
 /* the value the row holds: the held value while the row is excluded (IDs, marks and links still name the row) */
 internal static object Held(DataGridViewRow row,int column){if(row==null||column<0||column>=row.Cells.Count)return null;var x=row.HeaderCell.Tag as RowExclusion;if(x!=null)return column<x.Values.Length?x.Values[column]:null;return row.Cells[column].Value;}
 internal static string HeldText(DataGridViewRow row,int column){return Convert.ToString(Held(row,column),System.Globalization.CultureInfo.InvariantCulture).Trim();}
 internal static bool Is(DataGridViewRow row){return row!=null&&row.HeaderCell.Tag is RowExclusion;}
 /* an update for an excluded row (e.g. a wall length from a DXF) goes to its held value, so the row stays blank and left out */
 internal static void SetHeld(DataGridViewRow row,int column,object value){var x=row.HeaderCell.Tag as RowExclusion;if(x!=null&&column<x.Values.Length)x.Values[column]=value;else row.Cells[column].Value=value;}}
partial class ProgramOfWorksForm {
 static readonly HashSet<string> NoInclusionTables=new HashSet<string>(StringComparer.Ordinal){"RoofProfiles","FinishSchedule","InsulationRolls"};
 readonly List<DataGridView> inclusionGrids=new List<DataGridView>();
 static bool IsExcludedRow(DataGridViewRow row){return row!=null&&row.HeaderCell.Tag is RowExclusion;}
 IEnumerable<DataGridView> InclusionCandidates(){foreach(var item in Tables())if(item.Value!=null&&!NoInclusionTables.Contains(item.Key))yield return item.Value;foreach(var item in extraGrids.Values)if(item.Grid!=null)yield return item.Grid;}
 void InstallRowInclusion(){foreach(var grid in InclusionCandidates().Distinct().ToList()){if(inclusionGrids.Contains(grid))continue;inclusionGrids.Add(grid);var g=grid;
   RowDeleteAffordance.EnableInclude(g,row=>!IsExcludedRow(row),row=>SetRowIncluded(row,IsExcludedRow(row)));
   g.CellBeginEdit+=(s,e)=>{if(e.RowIndex>=0&&e.RowIndex<g.Rows.Count&&IsExcludedRow(g.Rows[e.RowIndex]))e.Cancel=true;};
   g.CellFormatting+=(s,e)=>{if(e.RowIndex<0||e.ColumnIndex<0||e.RowIndex>=g.Rows.Count)return;var x=g.Rows[e.RowIndex].HeaderCell.Tag as RowExclusion;if(x==null)return;e.CellStyle.ForeColor=Color.FromArgb(150,150,150);if(g.Columns[e.ColumnIndex].HeaderText=="Status"){e.Value="Excluded from totals";e.FormattingApplied=true;return;}
    if(e.ColumnIndex<x.Values.Length&&x.Values[e.ColumnIndex]!=null&&!(g.Rows[e.RowIndex].Cells[e.ColumnIndex] is DataGridViewCheckBoxCell)){e.Value=ExcludedShown(g.Columns[e.ColumnIndex],x.Values[e.ColumnIndex]);e.FormattingApplied=true;}};}}
 /* Owner (4 December 2026, "bat kapag naguncheck or excluded di nagzezero qty"): an excluded row shows its typed inputs (grey) but its
    computed quantities (read-only columns) as 0 - it is left out of every total, so it must not show its old quantity. Text such as
    the automatic ID still shows. */
 /* computed quantities (read-only) and a typed pay-item Quantity; not properties such as kg/m or a size in mm */
 internal static bool IsExcludedQuantity(DataGridViewColumn column){if(column==null)return false;string h=(column.HeaderText??"").Trim();if(h=="Quantity")return true;if(!column.ReadOnly)return false;
  return h.IndexOf("kg/m",StringComparison.OrdinalIgnoreCase)<0&&!h.EndsWith(" mm",StringComparison.OrdinalIgnoreCase)&&!h.EndsWith("mm*",StringComparison.OrdinalIgnoreCase);}
 internal static string ExcludedShown(DataGridViewColumn column,object held){string text=Convert.ToString(held,System.Globalization.CultureInfo.InvariantCulture);if(!IsExcludedQuantity(column))return text;
  string t=text.Trim().Replace(",","");double v;if(t==""||!double.TryParse(t,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v))return text;
  int dot=t.IndexOf('.');int decimals=dot<0||t.IndexOfAny(new[]{'e','E'})>=0?0:t.Length-dot-1;return 0.0.ToString(decimals==0?"0":"0."+new string('0',decimals),System.Globalization.CultureInfo.InvariantCulture);}
 void SetRowIncluded(DataGridViewRow row,bool include){if(row==null||row.IsNewRow||row.DataGridView==null)return;if(include==!IsExcludedRow(row))return;
  bool before=filling;filling=true;GridEditHistory.Quiet++;try{if(include)IncludeRow(row);else ExcludeRow(row);}finally{GridEditHistory.Quiet--;filling=before;}
  if(!filling){Recalculate();dashboardDirty=reportPreviewDirty=true;}}
 /* the cells keep their formulas (GridFormulas.Quiet): blanking or restoring a value is not an edit that replaces the formula */
 static string HeldCell(DataGridViewRow row,int column){return RowExclusion.HeldText(row,column);}
 static void ExcludeRow(DataGridViewRow row){var values=new object[row.Cells.Count];GridFormulas.Quiet++;try{for(int c=0;c<row.Cells.Count;c++){var cell=row.Cells[c];if(cell is DataGridViewButtonCell)continue;values[c]=cell.Value;cell.Value=null;}}finally{GridFormulas.Quiet--;}row.HeaderCell.Tag=new RowExclusion{Values=values};row.DataGridView.InvalidateRow(row.Index);}
 static void IncludeRow(DataGridViewRow row){var x=row.HeaderCell.Tag as RowExclusion;row.HeaderCell.Tag=null;GridFormulas.Quiet++;try{if(x!=null)for(int c=0;c<x.Values.Length&&c<row.Cells.Count;c++)if(!(row.Cells[c] is DataGridViewButtonCell)&&x.Values[c]!=null)row.Cells[c].Value=x.Values[c];}finally{GridFormulas.Quiet--;}row.DataGridView.InvalidateRow(row.Index);}
 /* Saving: the held values are put back for the moment the project data is written, then the rows are blank again. */
 T WithExcludedValues<T>(Func<T> work){var rows=inclusionGrids.SelectMany(g=>g.Rows.Cast<DataGridViewRow>()).Where(IsExcludedRow).ToList();if(rows.Count==0)return work();
  bool before=filling;filling=true;GridEditHistory.Quiet++;GridFormulas.Quiet++;try{foreach(var row in rows){var x=(RowExclusion)row.HeaderCell.Tag;for(int c=0;c<x.Values.Length&&c<row.Cells.Count;c++)if(!(row.Cells[c] is DataGridViewButtonCell))row.Cells[c].Value=x.Values[c];}
   try{return work();}finally{foreach(var row in rows){var x=(RowExclusion)row.HeaderCell.Tag;for(int c=0;c<x.Values.Length&&c<row.Cells.Count;c++)if(!(row.Cells[c] is DataGridViewButtonCell))row.Cells[c].Value=null;}}}
  finally{GridFormulas.Quiet--;GridEditHistory.Quiet--;filling=before;}}
 static void WriteRowExcluded(DataGridViewRow row,XmlElement entry){WriteRowMark(row,entry);string rg=RowGrade.Of(row);if(rg!="")entry.SetAttribute("grade",rg);WriteRowLocation(row,entry);if(IsExcludedRow(row))entry.SetAttribute("x","1");}
 static void ReadRowExcluded(DataGridViewRow row,XmlElement entry){ReadRowMark(row,entry);if(entry.HasAttribute("grade"))RowGrade.Set(row,entry.GetAttribute("grade"));ReadRowLocation(row,entry);if(entry.GetAttribute("x")=="1"&&!IsExcludedRow(row)){GridEditHistory.Quiet++;try{ExcludeRow(row);}finally{GridEditHistory.Quiet--;}}}
}
}
