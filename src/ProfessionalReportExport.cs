using System.Linq;using System;using System.IO;using System.Text;using System.Diagnostics;using System.Windows.Forms;using System.Drawing.Imaging;
namespace BeamScheduleFormatter {
static class ProfessionalReportExport {
 public static void Show(IWin32Window owner,EngineeringReport report){using(var dialog=new SaveFileDialog{Filter="Engineering report (*.html)|*.html",FileName="DTCE-Engineering-Report.html",OverwritePrompt=true})if(dialog.ShowDialog(owner)==DialogResult.OK){File.WriteAllText(dialog.FileName,report.Html(),new UTF8Encoding(false));Process.Start(new ProcessStartInfo(dialog.FileName){UseShellExecute=true});}}
 public static EngineeringReport FromText(string text){var p=ProjectInfoStore.Read();return ProfessionalReport.FromText(text,EstimatePdf.Heading(text),p.Name,p.Location,p.Office);}
}
partial class WindDesignForm {
 protected override EngineeringReport BuildEngineeringReport(){BuildReport();var p=ProjectInfoStore.Read();string image;using(var snapshot=siteMap.Snapshot())using(var output=new MemoryStream()){snapshot.Save(output,ImageFormat.Png);image=Convert.ToBase64String(output.ToArray());}return WindReportFile.Create(Number("Latitude"),Number("Longitude"),Category(),Number("Height"),Number("Kd"),terrain,((CheckBox)Inputs["Reviewed"]).Checked,BuildingEnabled?Building():null,p.Name,p.Location,p.Office,image);}
}
partial class ProgramOfWorksForm {
 void ExportEngineeringReport(){ProfessionalReportExport.Show(this,BuildQuantityEngineeringReport());}
 string QuantityReportScope(){string scope=tabs.SelectedTab==null?"Bill of Quantities Summary":tabs.SelectedTab.Text;return scope=="Reports"?reportScope.Text:scope=="Bill of Quantities"?"Bill of Quantities Summary":scope;}
 bool MatchesQuantityScope(string scope,string section){if(scope=="Bill of Quantities Summary")return true;if(scope=="Reinforced Concrete Works")return section==scope||section=="Miscellaneous Structures";if(scope=="Earthworks")return section==scope||section=="Gravel";if(scope=="Structural Steel Works")return section==scope||section=="Steel purchase by profile"||section=="Sag Rods";if(scope=="Finishing Works")return section==scope||section=="Finish material breakdown"||section=="Railing";if(scope=="Doors & Windows")return section==scope||section=="Door / window schedule";return section==scope;}
 bool GridMatchesQuantityScope(string scope,Control grid){if(scope=="Bill of Quantities Summary")return true;for(Control c=grid;c!=null;c=c.Parent)if(c.Parent==tabs)return c.Text==scope;return false;}
 EngineeringReport BuildQuantityEngineeringReport(){
  Guard();Commit();Recalculate();var issues=WorksValidationIssues();UpdateDashboard();string scope=QuantityReportScope();bool overall=scope=="Bill of Quantities Summary",detailed=reportDetail.SelectedIndex>0,extensive=reportDetail.SelectedIndex==2;var p=ProjectInfoStore.Read();var report=ProfessionalReport.Create("Quantity take-off report",p.Name,p.Location,p.Office);report.Subtitle=scope+" · "+(extensive?"Extensive calculation record (with full calculation trace)":detailed?"Detailed calculation record":"Quantity summary");if(issues.Count>0){report.Status="Partial — "+issues.Count+" input issues";var review=report.Section("Input issues / omitted entries");review.Note("Valid quantities are included. Entries with invalid inputs are omitted from computed totals and retained in the POW file.");review.Table(new[]{"No.","Input issue"},issues.Select((issue,n)=>new[]{(n+1).ToString(),issue}));}
  if(overall){var summary=report.Section("Bill of Quantities");summary.Note("Source and measurement records explain the quantities below. They are supporting breakdowns, not additional quantities to add to the BOQ.");var values=new System.Collections.Generic.List<string[]>();foreach(DataGridViewRow row in boqGrid.Rows){if(row.IsNewRow||string.IsNullOrWhiteSpace(Convert.ToString(row.Cells[2].Value)))continue;if(row.Tag==null&&Convert.ToString(row.Cells[1].Value).StartsWith("    "))continue;values.Add(new[]{Convert.ToString(row.Cells[0].Value),Convert.ToString(row.Cells[1].Value),Convert.ToString(row.Cells[2].FormattedValue),Convert.ToString(row.Cells[3].Value)});}if(values.Count>0)summary.Table(new[]{"Pay item","Description","Quantity","Unit"},values);else summary.Note("No quantified items have been entered. Enter measurements or explicit BOQ quantities to generate the calculation record.");}
  var listed=new System.Collections.Generic.HashSet<string>();
  /* RC works member by member (owner, 21 December 2026: "paki ayos yung reports din na as a whole, parang mas okay yung calculations doon sa
     RC Works na individual"): in the Detailed / Extensive report every RC member (by its Entry ID) is one block - concrete, forms, earthwork
     and each bar with its calculation - as the RC estimate's own report, instead of being spread over the sources of each total */
  bool perMember=detailed&&(overall||scope=="Reinforced Concrete Works");var ciM=System.Globalization.CultureInfo.InvariantCulture;
  Func<string,string> memberId=d=>{var id=QuantityReportLayout.IdOf(QuantityReportLayout.Clean(d));if(id==null)return null;int cut=id.IndexOf(" / ");return cut<0?id:id.Substring(0,cut);};
  var bill=BillOfQuantities().Where(q=>MatchesQuantityScope(scope,q.Section)&&(Math.Abs(q.Quantity)>1e-10||q.Sources.Any(source=>Math.Abs(source.Quantity)>1e-10))).ToList();
  var rcIds=new System.Collections.Generic.HashSet<string>();
  if(perMember){foreach(var q in bill.Where(q=>q.Section=="Reinforced Concrete Works"||q.Section=="Miscellaneous Structures"))foreach(var src in q.Sources){var id=memberId(src.Description);if(id!=null)rcIds.Add(id);}
   foreach(var a in projectRebarPlan.Where(a=>a.Choice!=null&&!slopePlan.Contains(a))){var id=memberId(RebarSource(a));if(id!=null)rcIds.Add(id);}}
  var memberOrder=new System.Collections.Generic.List<string>();var memberTitle=new System.Collections.Generic.Dictionary<string,string>();var memberRows=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<string[]>>();var memberSeen=new System.Collections.Generic.HashSet<string>();
  Action<string,string> addMember=(id,title)=>{if(memberRows.ContainsKey(id))return;memberOrder.Add(id);memberRows[id]=new System.Collections.Generic.List<string[]>();memberTitle[id]=title;};
  foreach(var group in bill.GroupBy(q=>q.Section)){
   var section=report.Section(group.Key);/* every level shows where each total comes from (owner, 23 November 2026: "ilagay lahat ng calculation") */section.Table(new[]{"Material / work","Quantity","Unit","Basis"},group.Select(q=>new[]{q.Description,q.Quantity.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture),q.Unit,QuantityBasis(q)}));
   if(detailed)foreach(var quantity in group){var sources=quantity.Sources.Where(source=>Math.Abs(source.Quantity)>1e-10).ToList();if(sources.Count==0)continue;
    /* a total made of rows already listed is not listed again (owner, 24 November 2026: "masmaayos na presentation ng boq report") */
    var keys=sources.Select(x=>x.Description+"\u0001"+x.Quantity.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"\u0001"+x.Unit).ToList();/* the rebar bought is calculated bar by bar in the reinforcing steel record below; it is not written twice (owner, 19 December 2026:
       "ayusin mo din yung presentation ng calculation sa reports lalo na sa Reinforced concrete works") */
    if((overall||scope=="Reinforced Concrete Works")&&(quantity.Description=="Grade 40 rebar TOTAL TO BUY"||quantity.Description=="Grade 60 rebar TOTAL TO BUY")&&projectRebarPlan.Count>0&&projectRebarPlan.All(a=>a.Choice!=null)){section.Paragraph(quantity.Description+" = "+quantity.Quantity.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" "+quantity.Unit+": calculated bar by bar, member by member, in "+(perMember?"Reinforced concrete — calculation per member":"the reinforcing steel calculation record")+".");continue;}
    /* only the member's own works: project totals and the earthwork balance (embankment, surplus, borrow, allowance) stay with their sections */
    if(perMember&&quantity.Unit!="kg"&&(group.Key=="Reinforced Concrete Works"||group.Key=="Miscellaneous Structures"||!System.Text.RegularExpressions.Regex.IsMatch(quantity.Description,"TOTAL|Embankment|surplus|Required space|borrow|disposal|reference",System.Text.RegularExpressions.RegexOptions.IgnoreCase))){var mine=sources.Where(x=>{var id=memberId(x.Description);return id!=null&&rcIds.Contains(id);}).ToList();
     foreach(var x in mine){var id=memberId(x.Description);addMember(id,QuantityReportLayout.Clean(x.Description).Replace(" | "," / "));string seen=id+"\u0001"+x.Description+"\u0001"+x.Quantity.ToString("R",ciM)+"\u0001"+x.Unit;if(!memberSeen.Add(seen))continue;
      memberRows[id].Add(new[]{"",quantity.Description,x.Computation??"",x.Quantity.ToString("0.###",ciM)+" "+x.Unit});}
     if(mine.Count>0){sources=sources.Except(mine).ToList();keys=sources.Select(x=>x.Description+"\u0001"+x.Quantity.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"\u0001"+x.Unit).ToList();
      if(sources.Count==0){section.Paragraph(quantity.Description+" = "+quantity.Quantity.ToString("0.###",ciM)+" "+quantity.Unit+": calculated member by member in Reinforced concrete — calculation per member.");continue;}}}
    if(sources.Count>1&&keys.All(listed.Contains)){section.Paragraph(quantity.Description+" = "+quantity.Quantity.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" "+quantity.Unit+": the sum of the "+sources.Count+" source lines already listed above.");continue;}foreach(var key in keys)listed.Add(key);section.Paragraph(quantity.Description+" — source breakdown");section.Table(new[]{"Source / member","Quantity","Unit","Calculation / basis"},sources.Select(source=>new[]{source.Description,source.Quantity.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture),source.Unit,source.Computation??""}));}
  }
  if(detailed){
  var reinforcement=(overall?projectRebarPlan.Concat(slopePlan).Distinct():scope=="Slope Protection Works"?slopePlan:projectRebarPlan.AsEnumerable()).Where(a=>a.Choice!=null).ToList();
  var recordBars=reinforcement;
  if(perMember){Func<double,string> k3=v=>v.ToString("0.000",ciM);var placed=new System.Collections.Generic.HashSet<StockAllocation>();var memberBars=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<StockAllocation>>();
   foreach(var a in reinforcement.Where(a=>!slopePlan.Contains(a))){var id=memberId(RebarSource(a));if(id==null||!rcIds.Contains(id))continue;addMember(id,QuantityReportLayout.Clean(RebarSource(a)));placed.Add(a);System.Collections.Generic.List<StockAllocation> own;if(!memberBars.TryGetValue(id,out own))memberBars[id]=own=new System.Collections.Generic.List<StockAllocation>();own.Add(a);}
   /* the RC estimate's own report format (owner, 21 December 2026: "mas gusto ko itong format sa reports lalo na sa reinforced concrete works na
      part" - the Beam Estimate Report preview): purchase summary and commercial bars, then each member numbered with its works, REINFORCEMENT
      TAKEOFF by position and, in the Extensive report, the CALCULATION TRACE of every bar - set in fixed-width text as in the preview */
   if(memberOrder.Count>0){var per=report.Section("Reinforced concrete — calculation per member");per.Note("Each member by its Entry ID, as in the Report preview of its RC estimate. These lines explain the totals of the Reinforced Concrete Works section; they are not added again.");
    /* report type, not fixed-width text (owner, 21 December 2026: "huwag naman sana ganon na style na monospaced"): the same parts as the
       preview - purchase summary, commercial bars, each member with its works, takeoff table, total and trace - as tables and calc lines */
    var ci=System.Globalization.CultureInfo.InvariantCulture;Func<double,string> k2=v=>v.ToString("0.00",ci);
    var rcPlan=memberBars.Values.SelectMany(x=>x).ToList();var bought=rcPlan.Where(a=>a.Choice!=null).ToList();
    if(bought.Count>0){per.Paragraph("REBAR PURCHASE SUMMARY");var sum=new System.Collections.Generic.List<string[]>();
     foreach(int grade in new[]{40,60}){var steel=bought.Where(a=>a.Demand.Grade==grade).ToList();if(steel.Count==0)continue;
      foreach(var g in steel.GroupBy(a=>a.Demand.Diameter).OrderBy(g=>g.Key))sum.Add(new[]{"G"+grade,"Ø"+g.Key,k2(g.Sum(a=>a.Net)),k2(g.Sum(a=>a.Splice)),k2(g.Sum(a=>a.Waste)),k2(g.Sum(a=>a.Purchase))});
      sum.Add(new[]{"Grade "+grade+" total","","","","",k2(steel.Sum(a=>a.Purchase))});}
     sum.Add(new[]{"TOTAL","","","","",k2(bought.Sum(a=>a.Purchase))});per.Table(new[]{"Grade","Diameter","Cut steel kg","Added lap kg","Offcut kg","Buy kg"},sum);
     var orders=bought.SelectMany(a=>a.Stocks).Distinct().GroupBy(x=>new{x.Grade,x.Diameter,x.Length}).OrderBy(g=>g.Key.Grade).ThenBy(g=>g.Key.Diameter).ThenBy(g=>g.Key.Length)
      .Select(g=>new[]{"G"+g.Key.Grade,"Ø"+g.Key.Diameter,k2(g.Key.Length),g.Sum(x=>x.Count).ToString(ci),k2(g.Sum(x=>x.Length*x.Count*EstimatorEngine.UnitMass(x.Diameter)))}).ToList();
     if(orders.Count>0){per.Paragraph("SELECTED COMMERCIAL BARS TO ORDER");per.Table(new[]{"Grade","Diameter","Length m","Whole bars","Buy kg"},orders);}}
    per.Paragraph("QUANTITIES PER MEMBER");int no=0;string[] rc={"RC","Item","Calculation","Result"};
    foreach(var id in memberOrder.OrderBy(x=>System.Text.RegularExpressions.Regex.Replace(x,@"\d+",d=>d.Value.PadLeft(9,'0')))){no++;System.Collections.Generic.List<StockAllocation> own;memberBars.TryGetValue(id,out own);
     string qty=own!=null&&own.Count>0&&own[0].Entry!=null?own[0].Entry.Quantity:null;
     var head=new System.Collections.Generic.List<string[]>{new[]{"head",no.ToString("00")+"  "+memberTitle[id]+(string.IsNullOrWhiteSpace(qty)?"":"   |   Qty "+qty),"",""}};
     foreach(var r in memberRows[id])head.Add(new[]{"work",r[1],r[2],r[3]});per.Table(rc,head);
     if(own==null||own.Count==0)continue;int q=1,parsed;if(int.TryParse(qty??"1",System.Globalization.NumberStyles.Integer,ci,out parsed)&&parsed>0)q=parsed;
     var take=new System.Collections.Generic.List<string[]>();
     foreach(var grp in own.GroupBy(a=>a.Line!=null?PurchaseReports.Group(a):"BARS")){take.Add(new[]{"▸ "+grp.Key,"","","","",""});
      foreach(var a in grp){string part=a.Line!=null?PurchaseReports.Part(a):"Bar";string note=a.Choice==null?" (review: commercial cut unresolved, not bought)":a.Choice.Segments>1?" (split: "+a.Choice.Segments+" × "+k2(a.Choice.SegmentCut)+" m, "+(a.Choice.Segments-1)+" lap(s) × "+k2(a.Choice.Lap)+" m)":"";
       take.Add(new[]{part+note,"G"+a.Demand.Grade+" / Ø"+a.Demand.Diameter,(a.Demand.Pieces/q).ToString(ci),a.Demand.Pieces.ToString(ci),k2(a.Demand.Cut*1000),k2(a.Purchase)});}}
     per.Paragraph("REINFORCEMENT TAKEOFF");per.Table(new[]{"Bar / position","Gr / dia","Pcs / unit","Total pcs","Cut mm / pc","Buy kg"},take);
     var tail=new System.Collections.Generic.List<string[]>{new[]{"total","Total to buy","",k2(own.Where(a=>a.Choice!=null).Sum(a=>a.Purchase))+" kg"}};
     if(extensive){tail.Add(new[]{"label","Calculation trace","",""});
      foreach(var a in own){string name=(a.Line!=null?PurchaseReports.Part(a):"Bar")+"  (G"+a.Demand.Grade+" / Ø"+a.Demand.Diameter+")";
       tail.Add(new[]{"trace",name,a.Line!=null&&!string.IsNullOrWhiteSpace(a.Line.Formula)?a.Line.Formula.Replace(" x "," × "):"",""});
       tail.Add(new[]{"part","",a.Demand.Pieces.ToString(ci)+" pcs × "+k2(a.Demand.Cut*1000)+" mm / 1000 × "+EstimatorEngine.UnitMass(a.Demand.Diameter).ToString("0.000",ci)+" kg/m",k2(a.Net)+" kg cut steel"});
       if(a.Splice>0||a.Waste>0)tail.Add(new[]{"part","","Added lap "+k2(a.Splice)+" kg + offcut "+k2(a.Waste)+" kg",k2(a.Purchase)+" kg to buy"});}}
     per.Table(rc,tail);}
    per.Table(rc,new[]{new[]{"total","TOTAL REBAR TO PURCHASE","",k2(bought.Sum(a=>a.Purchase))+" kg"}});}
   recordBars=reinforcement.Where(a=>!placed.Contains(a)).ToList();}
  if((overall||scope=="Reinforced Concrete Works"||scope=="Slope Protection Works")&&recordBars.Count>0){var steel=report.Section("Reinforcing steel — calculation record");steel.Note("Quantities are purchased stock weights. Compatible offcuts are shared internally; source allocations explain the purchase total and must not be added a second time.");var ci=System.Globalization.CultureInfo.InvariantCulture;Func<double,string> k=v=>v.ToString("0.000",ci);var rows=new System.Collections.Generic.List<string[]>();
   /* one shaded title row per member, then each bar with its cut length and weight written out (owner, 24 November 2026: "palitan yung presentation ng calculation ng BOQ REPORT") */
   if(recordBars.Count<reinforcement.Count)steel.Note("The bars of the RC members are in Reinforced concrete — calculation per member; the other bars follow.");
   foreach(var member in recordBars.GroupBy(RebarSource)){rows.Add(new[]{"▸ "+member.Key,"","","",""});foreach(var a in member){string bar="G"+a.Demand.Grade+" "+RebarDiameterText.Format(a.Demand.Diameter)+(a.Line==null||string.IsNullOrWhiteSpace(a.Line.Part)?"":", "+a.Line.Part.Trim());
     rows.Add(new[]{bar,a.Line==null||string.IsNullOrWhiteSpace(a.Line.Formula)?"cut "+k(a.Demand.Cut)+" m":a.Line.Formula.Replace(" x "," × "),a.Demand.Pieces.ToString(ci)+" pcs × "+k(a.Demand.Cut)+" m × "+k(a.UnitMass)+" kg/m = "+k(a.Net)+" kg",k(a.Splice)+" + "+k(a.Waste),k(a.Purchase)});}
    if(member.Count()>1)rows.Add(new[]{"","","Member total","",k(member.Sum(a=>a.Purchase))});}
   rows.Add(new[]{"TOTAL"+(recordBars.Count<reinforcement.Count?" (with the bars of the RC members)":""),"","","",k(reinforcement.Sum(a=>a.Purchase))});
   steel.Table(new[]{"Bar","How the bar is cut","Net weight = pieces × cut × kg/m","Laps + offcut (kg)","Purchase (kg)"},rows);}
  AddOffcutReuse(report,scope,overall,reinforcement); /* where reused offcuts come from (owner, 23 November 2026) */
  /* Extensive (owner, 19 November 2026: "wala naman pinagbago ang detailed at extensive"): the full bar-by-bar calculation trace and
     the commercial bars to order, after the Detailed calculation record */
  if(extensive&&(overall||scope=="Reinforced Concrete Works"||scope=="Slope Protection Works")&&reinforcement.Count>0){TakeoffEngineeringReports.Trace(report,"Reinforcing steel — calculation trace (Extensive)",reinforcement);
   var stocks=reinforcement.SelectMany(a=>a.Stocks).Distinct().ToList();if(stocks.Count>0)report.Section("Commercial bars to order (Extensive)").Table(new[]{"Grade / diameter / commercial length","Whole bars","Purchase kg"},stocks.GroupBy(x=>new{x.Grade,x.Diameter,x.Length}).OrderBy(g=>g.Key.Grade).ThenBy(g=>g.Key.Diameter).ThenBy(g=>g.Key.Length).Select(g=>new[]{"G"+g.Key.Grade+" / "+RebarDiameterText.Format(g.Key.Diameter)+" / "+g.Key.Length.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" m",g.Sum(x=>x.Count).ToString(System.Globalization.CultureInfo.InvariantCulture),g.Sum(x=>x.Length*x.Count*EstimatorEngine.UnitMass(x.Diameter)).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)}));}
  var grids=Tables().Concat(extraGrids.Select(pair=>new System.Collections.Generic.KeyValuePair<string,DataGridView>(pair.Value.Kind,pair.Value.Grid))).Concat(new[]{new System.Collections.Generic.KeyValuePair<string,DataGridView>("Beam estimate",beam.WorksInputGrid),new System.Collections.Generic.KeyValuePair<string,DataGridView>("Slab estimate",slab.WorksInputGrid)});
  foreach(var table in grids){
   if(new[]{"RoofProfiles","InsulationRolls","FinishSchedule","PlumbingLS"}.Contains(table.Key))continue;var grid=table.Value;if(grid==null||grid.ReadOnly||!GridMatchesQuantityScope(scope,grid))continue;var rows=grid.Rows.Cast<DataGridViewRow>().Where(row=>!row.IsNewRow&&!Empty(row)).ToList();if(rows.Count==0)continue;
   var fields=grid.Columns.Cast<DataGridViewColumn>().Where(column=>column.Visible&&!column.ReadOnly).ToList();if(fields.Count==0)continue;var section=report.Section(System.Text.RegularExpressions.Regex.Replace(table.Key,"([a-z])([A-Z])","$1 $2")+" — measurement inputs");/* Compact (owner, 17 November 2026): one table per sheet, one line per record, instead of a heading and a two-column table per record. */var headers=grid.Columns.Cast<DataGridViewColumn>().Select(c=>c.HeaderText).ToArray();Func<DataGridViewRow,DataGridViewColumn,string> value=(row,column)=>RebarDiameterText.IsColumn(headers,column.Index)?RebarDiameterText.Format(row.Cells[column.Index].Value):Convert.ToString(row.Cells[column.Index].Value);var idColumn=grid.Columns[0];var descColumn=grid.Columns.Count>1?grid.Columns[1]:null;
   section.Table(new[]{"ID","Description","Inputs"},rows.Select(row=>new[]{Convert.ToString(row.Cells[idColumn.Index].Value),descColumn==null?"":Convert.ToString(row.Cells[descColumn.Index].Value),string.Join("; ",fields.Where(column=>column!=idColumn&&column!=descColumn&&!string.IsNullOrWhiteSpace(Convert.ToString(row.Cells[column.Index].Value))).Select(column=>column.HeaderText.Replace("\r"," ").Replace("\n"," ").Replace(" (auto)","")+" = "+value(row,column)))}));
  }
  }
  if(report.Sections.Count==0)report.Section(scope).Note("No measured quantities have been entered for this scope.");
  return report;
 }
 /* the basis of a total: its own formula, or the sum of its sources with their values */
 static string QuantityBasis(BillQuantity q){var ci=System.Globalization.CultureInfo.InvariantCulture;if(!string.IsNullOrWhiteSpace(q.Computation))return q.Computation;var src=q.Sources.Where(x=>Math.Abs(x.Quantity)>1e-10).ToList();if(src.Count==0)return "";
  if(src.Count==1)return string.IsNullOrWhiteSpace(src[0].Computation)?src[0].Description:src[0].Computation;
  return "sum of "+src.Count+" sources: "+string.Join(" + ",src.Take(12).Select(x=>x.Quantity.ToString("0.###",ci)))+(src.Count>12?" + … ("+(src.Count-12)+" more)":"")+" = "+q.Quantity.ToString("0.###",ci)+" "+q.Unit+" (each source with its calculation in the Detailed report)";}
 /* the report in the layout of the design-sheet reports (owner, 24 November 2026: "masmaayos na presentation ng boq report") */
 void PreviewQuantityEngineeringReport(){using(var doc=QuantityReportLayout.Build(BuildQuantityEngineeringReport()))CalculationReportView.ShowReport(this,doc);}
 void SaveQuantityEngineeringPdf(){var report=BuildQuantityEngineeringReport();using(var dialog=new SaveFileDialog{Filter="PDF report (*.pdf)|*.pdf",FileName="DTCE-Quantity-Report.pdf",OverwritePrompt=true})if(dialog.ShowDialog(this)==DialogResult.OK){using(var doc=QuantityReportLayout.Build(report))doc.WritePdf(dialog.FileName);}}
}
}
