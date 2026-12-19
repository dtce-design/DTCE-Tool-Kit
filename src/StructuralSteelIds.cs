using System;using System.Linq;using System.Collections.Generic;using System.Globalization;using System.Windows.Forms;
namespace BeamScheduleFormatter {
static class StructuralSteelIds {
 internal static string Next(string prefix,HashSet<string> used,ref int counter){string id;do{id=prefix+"-"+(++counter).ToString("000",CultureInfo.InvariantCulture);}while(used.Contains(id));used.Add(id);return id;}
 internal static bool HasInputs(DataGridViewRow row){if(row.IsNewRow)return false;for(int c=1;c<row.Cells.Count;c++){var cell=row.Cells[c];if(cell.ReadOnly||cell is DataGridViewCheckBoxCell)continue;string header=cell.OwningColumn.HeaderText.ToLowerInvariant(),value=Convert.ToString(cell.Value).Trim();if(value==""||header.Contains("grade")||header.Contains("finish")||header.Contains("type")||header.Contains("method")||header.Contains("material"))continue;return true;}return false;}
}
partial class ProgramOfWorksForm {
 void AssignStructuralSteelIds(){var tables=SteelTables();var prefixes=new Dictionary<string,string>{{"SteelPurlins","PUR"},{"SteelAngles","ANG"},{"MachineBolts","MB"},{"AnchorBolts","AB"},{"SteelPlates","PL"},{"CrossBracing","BR"},{"FasciaFrame","MF"}};var renames=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var table in tables){string prefix=prefixes[table.Key];/* no gaps; automatic IDs follow the row order (owner, 19 December 2026, RowIdRenumber) */foreach(var pair in RowIdRenumber.Renumber(table.Value.Rows.Cast<DataGridViewRow>(),r=>HeldCell(r,0),(r,v)=>RowExclusion.SetHeld(r,0,v),r=>!RowExclusion.Is(r)&&StructuralSteelIds.HasInputs(r),RowIdRenumber.Auto(prefix),r=>prefix))renames[pair.Key]=pair.Value;table.Value.Columns[0].HeaderText="ID (auto)";table.Value.Columns[0].ToolTipText="Blank IDs are assigned automatically when a row has input. IDs follow the row order: a row inserted in between renumbers the rows below. An ID typed in another form is kept.";}RowIdRenumber.RenameReferences(IdReferenceGrids(),renames);}
}
}
