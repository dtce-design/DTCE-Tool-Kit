using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Entry IDs of the Beam and Slab estimates (owner, 18 December 2026: "sa rc estimate, pwede mo lagyan ng id para malaman ko kung anong row
   yung kinuha yung estimate"; "kagaya nung may automatic id"): an "Entry ID (auto)" column shown first, filled as the other RC estimates
   (BM-001 / SL-001; lowest free number) once a row has input. Automatic IDs follow the row order (RowIdRenumber); an ID typed in another form is kept; a repeated ID gets a number.
   Reports and source lines name the row by its ID. */
static class EstimateRowIds {
 internal const string Column="EntryId";
 internal static void Add(DataGridView grid){if(grid==null||grid.Columns.Contains(Column))return;
  var c=new DataGridViewTextBoxColumn{Name=Column,HeaderText="Entry ID (auto)",Width=95,SortMode=DataGridViewColumnSortMode.NotSortable,
   ToolTipText="Left blank, an ID is assigned automatically once the row has input. Automatic IDs follow the row order: a row inserted in between renumbers the rows below. An ID typed in another form is kept."};
  grid.Columns.Add(c);
  /* a frozen first column (the description) may not have an unfrozen column moved before it: unfreeze, move the ID to the front, freeze again
     (freezing a column freezes every column before it, so the ID stays in view with it) */
  var frozen=new System.Collections.Generic.List<DataGridViewColumn>();foreach(DataGridViewColumn col in grid.Columns)if(col.Frozen&&col!=c)frozen.Add(col);
  foreach(var col in frozen)col.Frozen=false;c.DisplayIndex=0;foreach(var col in frozen)col.Frozen=true;}
 internal static string Of(DataGridViewRow row){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(Column))return "";
  return Convert.ToString(row.Cells[row.DataGridView.Columns[Column].Index].Value).Trim();}
 internal static void Set(DataGridViewRow row,string id){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(Column))return;row.Cells[row.DataGridView.Columns[Column].Index].Value=id??"";}
 internal static void Assign(DataGridView grid,string prefix,Func<DataGridViewRow,bool> hasInput){if(grid==null||!grid.Columns.Contains(Column))return;
  /* automatic IDs follow the row order (owner, 19 December 2026: "dapat if nag add row ako anywhere in between dapat nag aauto renumber yung id") */
  RowIdRenumber.Renumber(grid.Rows.Cast<DataGridViewRow>(),Of,Set,hasInput,RowIdRenumber.Auto(prefix),r=>prefix,true);}
 internal static string Label(string id,string text){return string.IsNullOrEmpty(id)?text:id+" | "+text;}
}
}
