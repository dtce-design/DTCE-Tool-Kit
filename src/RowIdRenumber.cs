using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Owner (19 December 2026, "dapat if nag add row ako anywhere in between dapat nag aauto renumber yung id"): automatic IDs follow the row
   order. The automatic IDs of a table (its own prefix-nnn form) are numbered 1, 2, 3 ... from the top, IDs typed in another form are kept as
   typed; a row inserted in between therefore takes its place and the rows below move up one number.
   A row left out of the totals keeps its place in the numbering. Every renamed ID is also renamed where other tables refer to it
   (Structure ID, Finish ID ...), all at once, so references never point at the wrong row. */
static class RowIdRenumber {
 internal static Regex Auto(string prefix){return new Regex("^"+Regex.Escape(prefix)+"-(\\d{3,})$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);}
 /* rows in order; id(row) = the ID the row holds; needs(row) = a blank-ID row that should get one; prefixOf(row) = the prefix of its new ID
    (usually the table prefix; Cut & Fill keeps the row's own kind). Returns old -> new for the IDs that changed. */
 internal static Dictionary<string,string> Renumber(IEnumerable<DataGridViewRow> rows,Func<DataGridViewRow,string> id,Action<DataGridViewRow,string> set,Func<DataGridViewRow,bool> needs,Regex auto,Func<DataGridViewRow,string> prefixOf,bool numberRepeats=false){
  var list=rows.Where(r=>!r.IsNewRow).ToList();var renames=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  var kept=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var targets=new List<DataGridViewRow>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var row in list){string current=id(row);if(current==""){if(needs(row))targets.Add(row);}else if(auto.IsMatch(current))targets.Add(row);else if(!kept.Add(current)&&numberRepeats)targets.Add(row);/* a repeated typed ID gets a number only where asked (Beam / Slab estimates); BOQ tables keep it, the overlap checks read repeats */}
  int counter=0;
  foreach(var row in targets){string old=id(row),prefix=prefixOf(row);string next;do{counter++;next=prefix+"-"+counter.ToString("000",CultureInfo.InvariantCulture);}while(kept.Contains(next));
   if(!string.Equals(old,next,StringComparison.Ordinal)){set(row,next);if(old!=""&&seen.Add(old)&&!renames.ContainsKey(old))renames[old]=next;}}
  return renames;}
 /* only the columns that name another row by its ID (Structure ID, Finish ID, Footing ID ...); a schedule mark such as F-001 is a type, not a
    row, and is never renamed */
 static bool IsReference(DataGridViewColumn column){string h=column.HeaderText??"";return column.Name!=ProgramOfWorksForm.ScheduleMarkColumn&&Regex.IsMatch(h,@"\bID\b");}
 /* rename the references in every other column of the given tables, all at once (A -> B and B -> C never chain) */
 internal static void RenameReferences(IEnumerable<DataGridView> grids,Dictionary<string,string> renames){if(renames==null||renames.Count==0)return;
  foreach(var grid in grids.Where(g=>g!=null).Distinct())foreach(DataGridViewRow row in grid.Rows){if(row.IsNewRow)continue;
   for(int c=1;c<row.Cells.Count;c++){if(!IsReference(grid.Columns[c]))continue;string text=RowExclusion.HeldText(row,c);string to;if(text==""||!renames.TryGetValue(text,out to))continue;
    var combo=row.Cells[c] as DataGridViewComboBoxCell;if(combo!=null&&!combo.Items.Cast<object>().Any(i=>string.Equals(Convert.ToString(i),to,StringComparison.OrdinalIgnoreCase)))combo.Items.Add(to);
    RowExclusion.SetHeld(row,c,to);}}}
}
}
