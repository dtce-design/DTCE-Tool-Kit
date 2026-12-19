using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Text;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* One set of sub tabs on every RC estimate (owner, 19 December 2026: "iba iba yung laman ng 3rd level tabs sa rc works"; chose the tabs
   under the table, three on every estimate): Measurements, Selected <member> details, Report preview, Rebar by grade and diameter -
   Beam, Column, Slab, Footing, Wall Footing and RC Wall alike. The details and the preview are built from the row's own calculation
   (row.Tag: FootingTakeoff, RCWallTakeoff, MiscStructureQuantity) with every rebar line and its formula. */
static class RcRowText {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string N(double v,string f="0.000"){return v.ToString(f,Ci);}
 internal static string Detail(object tag){var b=new StringBuilder();
  var f=tag as FootingTakeoff;var w=tag as RCWallTakeoff;var m=tag as MiscStructureQuantity;
  if(f!=null){b.AppendLine(f.Id+" - "+f.Description);b.AppendLine("Size L x B x T = "+N(f.Length)+" x "+N(f.Width)+" x "+N(f.Thickness)+" m   Quantity = "+f.Quantity+"   Depth = "+N(f.Depth)+" m");
   b.AppendLine("Concrete = "+N(f.Concrete)+" m3   Forms = "+N(f.Forms)+" m2");b.AppendLine("Excavation = "+N(f.Excavation)+" m3   Gravel = "+N(f.Gravel)+" m3   Backfill = "+N(f.Backfill)+" m3");Steel(b,f.Steel);}
  else if(w!=null){b.AppendLine(w.Id+" - "+w.Description);b.AppendLine("Size L x H x T = "+N(w.Length)+" x "+N(w.Height)+" x "+N(w.Thickness)+" m   Quantity = "+w.Quantity+"   Layers = "+w.Layers);
   b.AppendLine("Concrete = "+N(w.Concrete)+" m3   Forms = "+N(w.Forms)+" m2");Steel(b,w.Steel);}
  else if(m!=null){b.AppendLine(m.Id+" - "+m.Description+"   ("+m.Kind+")");b.AppendLine("Quantity = "+m.Quantity+"   Concrete = "+N(m.Concrete)+" m3   Forms = "+N(m.Forms)+" m2");Steel(b,m.Steel);}
  else return null;
  return b.ToString().Replace("%%C","\u00D8").Replace("%%c","\u00D8");}
 static void Steel(StringBuilder b,EstimateInput s){if(s==null||s.Result==null)return;b.AppendLine("Reinforcement:");double kg=0;
  foreach(var l in s.Result.Lines){b.AppendLine("  "+EstimatorEngine.DisplayPart(l.Part??"")+" \u00D8"+l.Diameter+" (G"+l.Grade+"): "+l.Formula+" = "+N(l.Kg,"0.00")+" kg");kg+=l.Kg;}
  if(s.Result.Lines.Count==0)b.AppendLine("  none");else b.AppendLine("  Net rebar = "+N(kg,"0.00")+" kg (laps / offcuts / purchase in the Rebar by grade and diameter tab)");
  foreach(var n in s.Result.Notes)b.AppendLine("NOTE: "+n);}
 internal static string Report(string sheet,IEnumerable<DataGridViewRow> rows,IEnumerable<StockAllocation> plan){var b=new StringBuilder();b.AppendLine(sheet.ToUpperInvariant()+" | REPORT PREVIEW");b.AppendLine(new string('-',92));b.AppendLine("Prepared "+DateTime.Now.ToString("yyyy-MM-dd HH:mm",Ci));b.AppendLine();
  int count=0,skipped=0;foreach(var r in rows){if(r.IsNewRow)continue;var text=Detail(r.Tag);if(text==null){if(r.Cells.Cast<DataGridViewCell>().Any(c=>!string.IsNullOrWhiteSpace(Convert.ToString(c.Value))))skipped++;continue;}count++;b.Append(text);b.AppendLine();}
  if(count==0)b.AppendLine("No calculated rows on this sheet yet.");if(skipped>0)b.AppendLine(skipped+" row(s) not calculated: complete their inputs (see the status column).");
  var p=(plan??Enumerable.Empty<StockAllocation>()).ToList();if(p.Count>0){b.AppendLine();b.AppendLine("REBAR TO BUY");foreach(var g in p.GroupBy(a=>new{a.Demand.Grade,a.Demand.Diameter}).OrderBy(g=>g.Key.Grade).ThenBy(g=>g.Key.Diameter))b.AppendLine("  G"+g.Key.Grade+" \u00D8"+g.Key.Diameter+": net "+N(g.Sum(a=>a.Net),"0.00")+" kg, buy "+N(g.Sum(a=>a.Purchase),"0.00")+" kg");b.AppendLine("  TOTAL BUY = "+N(p.Sum(a=>a.Purchase),"0.00")+" kg");}
  return b.ToString();}
 internal static TextBox Box(){return new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9),MaxLength=0};}
 internal static string Noun(string sheet){switch(sheet){case "Column Estimate":return "column";case "Footing Estimate":return "footing";case "Wall Footing Estimate":return "wall footing";case "RC Wall Estimate":return "RC wall";default:return "row";}}
}
}
