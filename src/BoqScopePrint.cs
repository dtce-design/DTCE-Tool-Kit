using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Print ▾ of the Bill of Quantities (owner, 8 December 2026: "print lang is lahat or ito lang"): the report of the works tab that is open, or of the
   whole Bill of Quantities, at the detail chosen on the Reports tab (Summary / Detailed / Extensive) */
partial class ProgramOfWorksForm {
 IEnumerable<KeyValuePair<string,Action>> BoqPrintItems(){string detail=Convert.ToString(reportDetail.SelectedItem??"Detailed");var list=new List<KeyValuePair<string,Action>>();
  string open=tabs.SelectedTab==null?"":tabs.SelectedTab.Text;int at=reportScope.Items.Cast<object>().Select(Convert.ToString).ToList().FindIndex(x=>string.Equals(x,open,StringComparison.OrdinalIgnoreCase));
  if(at>0)list.Add(ScopeBar.P("This works tab ("+open+") - "+detail+" report…",()=>PrintScope(at)));
  list.Add(ScopeBar.P("Whole Bill of Quantities - "+detail+" report…",()=>PrintScope(0)));
  list.Add(ScopeBar.Line);list.Add(ScopeBar.P("Choose the section and detail on the Reports tab",()=>{foreach(TabPage p in tabs.TabPages)if(p.Text=="Reports"){tabs.SelectedTab=p;break;}}));return list;}
 void PrintScope(int index){int keep=reportScope.SelectedIndex;try{reportScope.SelectedIndex=index;PreviewQuantityEngineeringReport();}finally{if(reportScope.SelectedIndex!=keep)reportScope.SelectedIndex=keep;}}
}
}
