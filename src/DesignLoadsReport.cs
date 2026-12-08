using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Threading.Tasks;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* one calculation report for all the Design Loads (owner, 27 November 2026: "yung report sa design loads minsanan na lang"; "calculation report
   sa tabi ng load combo, nandon lahat ng design loads"): a contents page, then the full report of Dead Loads, Live Loads, Roof Live Load (LLR), Wind Load,
   Earthquake Load and Load Combinations in that order; every page keeps the title of its sheet. */
static class DesignLoadsReport {
 internal static async Task<CalculationDocument> Build(IList<KeyValuePair<string,DesignSheetForm>> sheets,List<string> problems,string title="Design Loads - NSCP 2015"){var all=new CalculationDocument(title);all.PageTitles=new List<string>();
  var parts=new List<KeyValuePair<string,CalculationDocument>>();
  foreach(var s in sheets){if(s.Value==null||s.Value.IsDisposed){problems.Add(s.Key+": not open (no access or not loaded)");continue;}
   try{var doc=await s.Value.ReportForBundle();if(doc==null||doc.Sheets.Count==0){problems.Add(s.Key+": nothing to report yet");continue;}parts.Add(new KeyValuePair<string,CalculationDocument>(s.Key,doc));}
   catch(Exception ex){problems.Add(s.Key+": "+ex.Message);}}
  /* the roof live load (LLR) is its own part, after the Live Loads (owner, 28 November 2026: "diba dapat separate na tab ang LLR?") */
  {var lc=sheets.Select(x=>x.Value as LoadCombinationsForm).FirstOrDefault(f=>f!=null&&!f.IsDisposed);if(lc!=null){/* also when the Load Combinations report itself could not be made */
    try{var roof=lc.RoofLiveDocument();if(roof!=null&&roof.Sheets.Count>0){int at=parts.FindIndex(x=>x.Key.StartsWith("Live Loads"));if(at<0)at=parts.FindIndex(x=>x.Value!=null&&x.Key==sheets.First(y=>y.Value==lc).Key)-1;if(at<-1)at=parts.Count-1;parts.Insert(at+1,new KeyValuePair<string,CalculationDocument>("Roof Live Load (LLR)",roof));}}
    catch(Exception ex){problems.Add("Roof Live Load (LLR): "+ex.Message);}}}
  /* contents: pages of each sheet */
  var rows=new List<string[]>();int pageNo=2,no=1;foreach(var p in parts){rows.Add(new[]{(no++).ToString(),p.Key,pageNo+(p.Value.Sheets.Count>1?" - "+(pageNo+p.Value.Sheets.Count-1):"")});pageNo+=p.Value.Sheets.Count;}
  var missing=problems.ToList();
  all.Sheets.Add(g=>{CalculationDocument.Section(g,title=="Design Loads - NSCP 2015"?"CONTENTS - DESIGN LOADS (NSCP 2015)":"CONTENTS - "+title.ToUpperInvariant(),130);CalculationDocument.Table(g,new[]{"No.","Design sheet","Pages"},rows,172,new float[]{40,330,110},30);
   if(missing.Count>0)CalculationDocument.Text(g,"Not included: "+string.Join("; ",missing)+".",CalculationDocument.L,172+30*(rows.Count+1)+16,CalculationDocument.CW,120);});all.PageTitles.Add(title);
  foreach(var p in parts){all.Own(p.Value);var part=string.IsNullOrEmpty(p.Value.Title)?p.Key:p.Value.Title;foreach(var sheet in p.Value.Sheets){all.Sheets.Add(sheet);all.PageTitles.Add(part);}}
  return all;}
}
}
