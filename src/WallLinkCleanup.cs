using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
// Owner (18 November 2026, "kapag nag-delete ako ng previous rows, bakit ganito" - "Wall ID W013 has no CHB row; not
// deducted"; then "yung lumang opening na naka-save sa wall ID, dapat yung deleted rows naalis na unless nag-undo"):
// when a wall row is deleted, the openings assigned to it are removed with it. They come back only with Undo, i.e.
// when the same wall row returns with the same inputs - not when a new wall later receives the same automatic ID.
partial class ProgramOfWorksForm {
 sealed class ParkedWallOpenings {internal string Wall,Fingerprint;internal readonly List<OpeningLink> Links=new List<OpeningLink>();internal readonly List<object[]> Manual=new List<object[]>();}
 readonly List<ParkedWallOpenings> parkedWallOpenings=new List<ParkedWallOpenings>();
 readonly Dictionary<string,string> wallFingerprints=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 /* a wall left out of the totals (RowInclusion.cs) is still present with its held ID and inputs: its openings stay assigned and are saved */
 static string WallFingerprint(DataGridViewRow row){return string.Join("\u001f",new[]{1,2,3,4,18,19}.Where(c=>c<row.Cells.Count).Select(c=>HeldCell(row,c)).ToArray());}
 /* IDs held only by rows left out of the totals (an ID also used by an included row is not listed) */
 static HashSet<string> ExcludedRowIds(IEnumerable<DataGridView> grids,int column){var held=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var live=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var g in grids){if(g==null)continue;foreach(DataGridViewRow r in g.Rows){if(r.IsNewRow)continue;string id=HeldCell(r,column);if(id=="")continue;if(RowExclusion.Is(r))held.Add(id);else live.Add(id);}}held.ExceptWith(live);return held;}
 HashSet<string> excludedWallIds=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 /* Openings on a wall left out of the totals, and assignments of an opening row left out of the totals, are kept (and saved) but not
    resolved: no deduction and no "not found" issue (an error in one link used to drop the deductions of every wall). */
 List<OpeningLink> ActiveOpeningLinks(){excludedWallIds=ExcludedRowIds(MasonryGrids(),0);var schedules=ExcludedRowIds(new[]{wood,aluminum,manualOpeningsGrid},0);
  return openingAssignments.Where(l=>!excludedWallIds.Contains((l.Wall??"").Trim())&&!schedules.Contains((l.Schedule??"").Trim())).ToList();}
 bool OnExcludedWall(OpeningItem o){return o!=null&&o.Wall!=null&&excludedWallIds.Contains(o.Wall.Trim());}
 void PruneDeletedWallLinks(){if(manualOpeningsGrid==null)return;
  var rows=MasonryGrids().Where(g=>g!=null).SelectMany(g=>g.Rows.Cast<DataGridViewRow>()).Where(r=>!r.IsNewRow&&HeldCell(r,0)!="").ToList();
  var present=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var r in rows)if(!present.ContainsKey(HeldCell(r,0)))present[HeldCell(r,0)]=WallFingerprint(r);
  /* Undo: the deleted wall is back with the same inputs */
  foreach(var p in parkedWallOpenings.ToList()){string now;if(!present.TryGetValue(p.Wall,out now)||now!=p.Fingerprint)continue;parkedWallOpenings.Remove(p);
   foreach(var link in p.Links)if(!openingAssignments.Any(x=>string.Equals(x.Wall,link.Wall,StringComparison.OrdinalIgnoreCase)&&string.Equals(x.Schedule,link.Schedule,StringComparison.OrdinalIgnoreCase)))openingAssignments.Add(link);
   foreach(var values in p.Manual){var row=manualOpeningsGrid.Rows[manualOpeningsGrid.Rows.Add()];for(int c=0;c<values.Length&&c<row.Cells.Count;c++)if(!(row.Cells[c] is DataGridViewButtonCell))row.Cells[c].Value=values[c];}}
  /* a wall ID that no longer exists, or now belongs to a different (new) wall: its old openings are removed */
  var gone=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var link in openingAssignments)if(!present.ContainsKey(link.Wall))gone.Add(link.Wall);
  foreach(DataGridViewRow row in manualOpeningsGrid.Rows)if(!row.IsNewRow&&Cell(row,2)!=""&&!present.ContainsKey(Cell(row,2)))gone.Add(Cell(row,2));
  foreach(string wall in gone){string fingerprint;wallFingerprints.TryGetValue(wall,out fingerprint);var parked=new ParkedWallOpenings{Wall=wall,Fingerprint=fingerprint??"\u0000"};
   foreach(var link in openingAssignments.Where(l=>string.Equals(l.Wall,wall,StringComparison.OrdinalIgnoreCase)).ToList()){openingAssignments.Remove(link);parked.Links.Add(link);}
   foreach(var row in manualOpeningsGrid.Rows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow&&string.Equals(Cell(r,2),wall,StringComparison.OrdinalIgnoreCase)).ToList()){parked.Manual.Add(row.Cells.Cast<DataGridViewCell>().Select(c=>c.Value).ToArray());manualOpeningsGrid.Rows.Remove(row);}
   parkedWallOpenings.Add(parked);}
  /* a new wall that later reuses a deleted wall's ID has different inputs, so it does not inherit the parked openings */
  wallFingerprints.Clear();foreach(var pair in present)wallFingerprints[pair.Key]=pair.Value;}
 void ClearParkedWallOpenings(){parkedWallOpenings.Clear();wallFingerprints.Clear();}
}
}
