using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Wall finishes without a Wall ID (owner, 20 November 2026: "iminus na lang sa plaster at paint yung mga wall tiles and finishes?";
   "check mo if ano ang maganda. sa lumang set up pwede kasing madaming wall ID sa isang wall finish"). Since v5.1.3 a wall finish
   row is not tied to one wall, so its area cannot be taken off a particular wall face. It is taken off the project totals instead:
   every wall finish (tiles or other) comes off both the net plaster and the masonry paint; paint rows (1 December 2026) only the masonry paint (owner, 20 November 2026:
   "agad na lang idededuct sa plaster at paint lahat ng nasa wall finishes").
   The deduction is shared over the walls in proportion to their plaster / paint area, so every wall source in the BOQ stays
   positive and the totals are right. Rows that still carry a Wall ID (older projects) keep their per-wall deduction. */
partial class ProgramOfWorksForm {
 internal double UnlinkedPlasterDeduction,UnlinkedPaintDeduction;
 void ApplyUnlinkedFinishDeductions(List<string> errors){UnlinkedPlasterDeduction=UnlinkedPaintDeduction=0;
  foreach(var f in finishItems.Where(x=>x.Category=="Wall"&&string.IsNullOrWhiteSpace(x.Wall))){double area;try{area=f.Total(null,wallOpenings,finishItems);}catch(Exception){continue;}if(area<=0)continue;
   /* owner, 20 November 2026: "agad na lang idededuct sa plaster at paint lahat ng nasa wall finishes"; owner, 1 December 2026: "sa masonry paint lang ibawas" - a paint row lies on plaster, so it comes off the masonry paint only */string grp=(f.MaterialName??"").ToUpperInvariant();
   /* plaster finish rows (cement plaster paper / float finish) are the plaster itself: off the plaster only, never off the paint that lies on it */
   if(grp.Contains("PLASTER")){UnlinkedPlasterDeduction+=area;continue;}
   if(f.Kind=="Paint"){/* only coatings that replace the masonry paint on CHB / concrete (masonry or concrete painting, textured finish) come off it;
      wood, metal, automotive, Ducco and varnish coats are not on the CHB faces and leave the masonry paint as it is */
    if(grp==""||grp.Contains("MASON")||grp.Contains("CONCRETE")||grp.Contains("TEXTURED"))UnlinkedPaintDeduction+=area;continue;}
   UnlinkedPlasterDeduction+=area;UnlinkedPaintDeduction+=area;}
  Share(plasterResults,UnlinkedPlasterDeduction,"net plaster",errors,15);Share(paintResults,UnlinkedPaintDeduction,"masonry paint",errors,17);}
 void Share(Dictionary<string,PlasterTakeoff> results,double deduction,string what,List<string> errors,int column){if(deduction<=0||results.Count==0)return;double total=results.Values.Sum(p=>p.Net);if(total<=0)return;
  if(deduction>total+1e-9)errors.Add("Wall finishes without a Wall ID ("+deduction.ToString("0.00",CultureInfo.InvariantCulture)+" m2) exceed the "+what+" ("+total.ToString("0.00",CultureInfo.InvariantCulture)+" m2); "+what+" counted as 0.");
  double keep=Math.Max(0,total-deduction)/total;
  foreach(var pair in results){var p=pair.Value;double before=p.Net;p.Net=Math.Round(before*keep,6);if(column==15)p.TileDeduction+=before-p.Net;
   foreach(var row in MasonryGrids().SelectMany(g=>g.Rows.Cast<DataGridViewRow>()).Where(r=>!r.IsNewRow&&string.Equals(Cell(r,0),pair.Key,StringComparison.OrdinalIgnoreCase))){
    row.Cells[column].Value=p.Net.ToString("0.00",CultureInfo.InvariantCulture);if(column==15)row.Cells[14].Value=p.TileDeduction.ToString("0.00",CultureInfo.InvariantCulture);
    row.Cells[column].ToolTipText="Includes a share of the wall finishes without a Wall ID ("+(before-p.Net).ToString("0.00",CultureInfo.InvariantCulture)+" m2)";}}}
}
}
