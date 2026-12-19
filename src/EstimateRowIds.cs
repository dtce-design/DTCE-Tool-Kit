using System;using System.Collections.Generic;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Entry IDs of the Beam and Slab estimates (owner, 18 December 2026: "sa rc estimate, pwede mo lagyan ng id para malaman ko kung anong row
   yung kinuha yung estimate"; "kagaya nung may automatic id"): an "Entry ID (auto)" column shown first, filled as the other RC estimates
   (BM-001 / SL-001; lowest free number) once a row has input. A typed or existing ID is kept; a repeated ID (a copied row) gets a new one.
   Reports and source lines name the row by its ID. */
static class EstimateRowIds {
 internal const string Column="EntryId";
 internal static void Add(DataGridView grid){if(grid==null||grid.Columns.Contains(Column))return;
  var c=new DataGridViewTextBoxColumn{Name=Column,HeaderText="Entry ID (auto)",Width=95,SortMode=DataGridViewColumnSortMode.NotSortable,
   ToolTipText="Left blank, an ID is assigned automatically once the row has input. An ID you typed or an existing ID is never changed."};
  grid.Columns.Add(c);
  /* a frozen first column (the description) may not have an unfrozen column moved before it: unfreeze, move the ID to the front, freeze again
     (freezing a column freezes every column before it, so the ID stays in view with it) */
  var frozen=new System.Collections.Generic.List<DataGridViewColumn>();foreach(DataGridViewColumn col in grid.Columns)if(col.Frozen&&col!=c)frozen.Add(col);
  foreach(var col in frozen)col.Frozen=false;c.DisplayIndex=0;foreach(var col in frozen)col.Frozen=true;}
 internal static string Of(DataGridViewRow row){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(Column))return "";
  return Convert.ToString(row.Cells[row.DataGridView.Columns[Column].Index].Value).Trim();}
 internal static void Set(DataGridViewRow row,string id){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(Column))return;row.Cells[row.DataGridView.Columns[Column].Index].Value=id??"";}
 internal static void Assign(DataGridView grid,string prefix,Func<DataGridViewRow,bool> hasInput){if(grid==null||!grid.Columns.Contains(Column))return;
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var need=new List<DataGridViewRow>();
  foreach(DataGridViewRow row in grid.Rows){if(row.IsNewRow)continue;string id=Of(row);if(id==""){if(hasInput(row))need.Add(row);}else if(!used.Add(id))need.Add(row);}
  int counter=0;foreach(var row in need)Set(row,StructuralSteelIds.Next(prefix,used,ref counter));}
 internal static string Label(string id,string text){return string.IsNullOrEmpty(id)?text:id+" | "+text;}
}
}
