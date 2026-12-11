using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Threading;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Structural Report, main tab "Foundations (SFA)" (owner, 11 December 2026: "yung kayang basahin yung pdf igenerate ng app"): open the STAAD Foundation
   Advanced calculation report PDF (any size; the node-result pages are skipped), see what was read, and build the mat foundation report (MatReport).
   The PDF is kept by path in the Structural Report file, like the RCDC files - never copied. */
partial class StructuralReportForm {
 SfaMat sfa;string sfaPath;bool sfaBuilt;CancellationTokenSource sfaCancel;
 readonly CalculationReportView sfaView=new CalculationReportView{Dock=DockStyle.Fill};readonly DataGridView sfaGrid=Grid(),sfaChecks=Grid();
 readonly Label sfaStatus=new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink,Text=SfaHint};
 const string SfaHint="Open the STAAD Foundation Advanced calculation report (PDF). Pages of detailed node results are skipped, so a large report reads in about a minute.";
 void AddSfaTab(){var sub=new NavigationTabs{Dock=DockStyle.Fill};var page=new TabPage("Foundations (SFA)"){BackColor=Color.White};page.Controls.Add(sub);main.TabPages.Add(page);
  var s1=new TabPage("SFA report (PDF)"){BackColor=Color.White};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(bar,"Open SFA report (PDF)…",()=>{using(var d=new OpenFileDialog{Filter="STAAD Foundation Advanced report (*.pdf)|*.pdf|All files|*.*"})if(d.ShowDialog(this)==DialogResult.OK)OpenSfa(d.FileName);});
  Command(bar,"Stop reading",()=>{if(sfaCancel!=null)sfaCancel.Cancel();});Command(bar,"Clear",()=>{if(sfaCancel!=null)sfaCancel.Cancel();sfa=null;sfaPath=null;RefillSfa();});
  Columns(sfaGrid,"Item","Value");s1.Controls.Add(sfaGrid);s1.Controls.Add(sfaStatus);s1.Controls.Add(bar);
  var s2=new TabPage("Checks"){BackColor=Color.White};Columns(sfaChecks,"Check","L/C","Demand / capacity","Ratio","Status");s2.Controls.Add(sfaChecks);
  var s3=new TabPage("Calculation report"){BackColor=Color.White};var rb=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(rb,"Build report",BuildSfaReport);ExportMenu(rb,()=>{if(!sfaBuilt)BuildSfaReport();return sfaView.Document;},"Mat-Foundation-Report.pdf",sfaStatus);
  s3.Controls.Add(sfaView);s3.Controls.Add(rb);s3.VisibleChanged+=(s,e)=>{if(s3.Visible&&!sfaBuilt&&sfa!=null)BuildSfaReport();};
  foreach(var q in new[]{s1,s2,s3})sub.TabPages.Add(q);}
 static bool IsPdf(string f){return Path.GetExtension(f).ToLowerInvariant()==".pdf";}
 internal void OpenSfa(string path){if(sfaCancel!=null)sfaCancel.Cancel();var cancel=new CancellationTokenSource();sfaCancel=cancel;sfaPath=path;sfa=null;sfaBuilt=false;RefillSfa();
  sfaStatus.Text="Reading "+Path.GetFileName(path)+" …";var last=DateTime.MinValue;
  new Thread(()=>{SfaMat m=null;string err=null;
   try{m=SfaPdf.Read(path,(i,n)=>{if((DateTime.Now-last).TotalMilliseconds<250&&i<n)return;last=DateTime.Now;Ui(()=>{if(sfaCancel==cancel)sfaStatus.Text="Reading "+Path.GetFileName(path)+": page "+i.ToString("#,0")+" of "+n.ToString("#,0")+" …";});},cancel.Token);}
   catch(OperationCanceledException){err="Stopped.";}catch(Exception ex){err=ex.Message;}
   Ui(()=>{if(sfaCancel!=cancel)return;sfaCancel=null;if(m!=null){m.Source=Path.GetFileName(path);sfa=m;}RefillSfa();if(err!=null)sfaStatus.Text=Path.GetFileName(path)+": "+err;else main.SelectedIndex=main.TabPages.Count-1;});}){IsBackground=true}.Start();}
 void RefillSfa(){sfaGrid.Rows.Clear();sfaChecks.Rows.Clear();sfaBuilt=false;sfaView.SetDocument(null);if(sfa==null){sfaStatus.Text=sfaPath==null?SfaHint:sfaStatus.Text;return;}var m=sfa;
  Func<double,string,string> f=(v,u)=>double.IsNaN(v)?"-":v.ToString("0.###",Ci)+(u==""?"":" "+u);
  var rows=new List<string[]>{new[]{"Mat",m.Name},new[]{"Plan (X × Z)",double.IsNaN(m.Lx)?"-":f(m.Lx,"m")+" × "+f(m.Lz,"m")},new[]{"Thickness",f(m.T,"mm")},new[]{"T.O.C. / soil level / water",f(m.Toc,"m")+" / "+f(m.SoilLevel,"m")+" / "+f(m.Water,"m")},
   new[]{"Bearing capacity (SLS)",f(m.Qa,"kPa")},new[]{"Subgrade modulus",f(m.Ks,"kN/m²/m")},new[]{"Friction μ / passive Kp",f(m.Mu,"")+" / "+f(m.Kp,"")},new[]{"f'c / fy",f(m.Fc,"MPa")+" / "+f(m.Fy,"MPa")},
   new[]{"Load cases / combinations",m.Cases.Count+" / "+m.Combos.Count},new[]{"Design pages read",m.Pages.Count.ToString(Ci)},new[]{"Node result pages skipped",m.SkippedPages.ToString("#,0",Ci)+" of "+m.TotalPages.ToString("#,0",Ci)}};
  foreach(var r in rows)sfaGrid.Rows.Add(r[0],r[1]);
  foreach(var c in MatReport.Checks(m)){int i=sfaChecks.Rows.Add(c.Name,c.Lc,c.Text,double.IsNaN(c.Ratio)?"-":c.Ratio.ToString("0.00",Ci),c.Result);if(c.Result=="FAIL")sfaChecks.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  var missing=new List<string>();if(m.Flexure.Count==0)missing.Add("flexure");if(m.Punching.Count==0)missing.Add("punching");if(m.Bearing.Count==0)missing.Add("bearing");
  sfaStatus.Text=m.Source+": "+m.TotalPages.ToString("#,0",Ci)+" pages, "+m.Pages.Count+" result / design pages kept."+(missing.Count>0?" Not found in this PDF: "+string.Join(", ",missing)+" (the report prints the SFA pages that were found).":"");}
 void BuildSfaReport(){if(sfa==null){AppMessage.Show(this,"Open the SFA report (PDF) first.","Structural Report");return;}
  Cursor=Cursors.WaitCursor;try{sfaView.SetDocument(MatReport.Build(sfa).Build());sfaBuilt=true;}catch(Exception ex){AppMessage.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
}
}
