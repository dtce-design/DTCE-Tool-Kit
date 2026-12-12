using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the wind load cases on the STAAD model, in the Wind Load sheet (owner, 27 November 2026: "move the tab and yung report doon sa windload na
   section ilagay"): the design wind load cases of Figure 207B.4-8 and a plan of every wind case, with the torsion of each level. The model
   and the LOAD numbers come from Load Combinations (link wind-model: the Nodes / Beams tables or the .std of its Primary loads tab). */
partial class WindDesignForm {
 readonly FlowLayoutPanel windCasePanel=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,BackColor=Color.White,Padding=new Padding(10)};
 readonly Label windCaseNote=new Label{Dock=DockStyle.Top,Height=46,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink};
 List<WindCaseFigure> caseFigs=new List<WindCaseFigure>();List<WindLoadCaseFigure> loadFigs=new List<WindLoadCaseFigure>();List<string[]> caseTorsion=new List<string[]>();List<WindEdgeLoads.EdgeCalc> caseEdges=new List<WindEdgeLoads.EdgeCalc>();string caseKey="";
 void AddWindCasesPage(){var page=new TabPage("Wind load cases");page.Controls.Add(windCasePanel);page.Controls.Add(windCaseNote);AddResultPage(page);windCaseNote.Text="Calculate with building pressures and paste the STAAD model on the Primary loads tab of Load Combinations to see the wind load cases.";
  /* the model opened in Load Combinations after the Wind sheet was calculated shows up when the tab is opened again (owner, 28 November 2026:
     "bat naginsert na ako ng .std file pero walang nagpapakita sa wind load load cases") */
  page.VisibleChanged+=(s,e)=>{if(page.Visible)RefreshWindCases();};Activated+=(s,e)=>{if(page.Visible)RefreshWindCases();};}
 List<WindFaceTypes> lastCaseTypes;
 void RefreshWindCases(){ApplyModelGeometry();try{/* building pressures off (older sheets only): no cases, whatever was calculated before */if(!On("BuildingEnabled")){foreach(Control c in windCasePanel.Controls.Cast<Control>().ToList()){var pb=c as PictureBox;if(pb!=null&&pb.Image!=null)pb.Image.Dispose();c.Dispose();}windCasePanel.Controls.Clear();/* v16.8.4: the figures are gone, so the same cases must be drawn again later */caseKey="";windCaseNote.Text="Turn building pressures on to draw the wind load cases.";return;}if(lastCaseTypes==null){/* a sheet opened from a file has its face types in the wind-staad link already (owner, 29 November 2026: "bat wala pa din laman yung wind load cases ko?") - no Calculate needed */
   var wl=DesignLoadsLink.Get("wind-staad");if(wl!=null&&On("BuildingEnabled")){var ft=wl.Where(k=>k.Key.Length==2).Select(k=>WindFaceTypes.Unpack(k.Key,k.Value)).Where(t=>t!=null).ToList();if(ft.Count>0){UpdateWindCases(ft);return;}}}
  if(lastCaseTypes!=null)UpdateWindCases(lastCaseTypes);else{Dictionary<string,string> t;bool a,x;var m=LinkedModel(out t,out a,out x);windCaseNote.Text=m==null?"Open the .std file (or paste the Nodes and Beams tables) on the Primary loads tab, then Calculate this Wind Load sheet with building pressures on.":"STAAD model found ("+m.Joints.Count+" joints, "+m.Members.Count+" members). Calculate this Wind Load sheet with building pressures on (Building pressures tab) to draw the wind load cases.";}}catch(Exception){}}
 /* the model, the LOAD titles and the case settings from Load Combinations */
 /* why the model was not found, shown on the tab (owner, 29 November 2026: "wala padin lumalabas sa load cases ng wind") */
 internal static string ModelProblem="";
 internal static StaadModel LinkedModel(out Dictionary<string,string> titles,out bool all,out bool exempt){titles=new Dictionary<string,string>();all=true;exempt=false;ModelProblem="";var l=DesignLoadsLink.Get("wind-model");
  /* the open Load Combinations sheet first: it holds the model as typed now, also when the link file could not be written */
  var lc=LoadCombinationsForm.Current;if(lc!=null){try{var d=lc.WindModelValues();if(!string.IsNullOrWhiteSpace(d["nodes"])){d["titles"]=lc.LastWindTitles!=""||l==null||!l.ContainsKey("titles")?lc.LastWindTitles:l["titles"];l=d;}else ModelProblem="the Primary loads tab of Load Combinations has no .std / Nodes table";}catch(Exception ex){ModelProblem="Load Combinations: "+ex.Message;}}
  else ModelProblem="the Load Combinations sheet is not open";
  if(l==null)return null;
  string v;all=!l.TryGetValue("all",out v)||v!="0";exempt=l.TryGetValue("exempt",out v)&&v=="1";
  if(l.TryGetValue("titles",out v))foreach(var line in v.Split('\n')){int i=line.IndexOf('=');if(i>0)titles[line.Substring(0,i)]=line.Substring(i+1);}
  string nodes,beams;l.TryGetValue("nodes",out nodes);l.TryGetValue("beams",out beams);string op;l.TryGetValue("openings",out op);try{StaadModel mm=null;if(RedundancyFactor.HasModel(nodes))mm=RedundancyFactor.ReadModel(nodes);else if(!string.IsNullOrWhiteSpace(nodes)&&!string.IsNullOrWhiteSpace(beams))mm=RedundancyFactor.ReadTables(nodes,beams);if(mm!=null)mm.OpeningPoints=LoadCombinationsForm.ParseOpenings(op);else if(!string.IsNullOrWhiteSpace(nodes))ModelProblem="the Nodes box has no JOINT COORDINATES / MEMBER INCIDENCES and the Beams box is empty";return mm;}catch(Exception ex){ModelProblem="the STAAD model could not be read: "+ex.Message;}return null;}
 void UpdateWindCases(List<WindFaceTypes> types){lastCaseTypes=types;Dictionary<string,string> titles;bool all,exempt;StaadModel model;try{model=LinkedModel(out titles,out all,out exempt);}catch(Exception){model=null;titles=null;all=true;exempt=false;}
  var link=types.ToDictionary(t=>t.Travel,t=>t.Pack());string key=string.Join(";",link.Select(k=>k.Key+k.Value))+"#"+(model==null?0:model.Joints.Count+model.Members.Count*7)+"#"+(model==null?0:model.OpeningPoints.Count+model.OpeningMembers.Count*31)+"#"+(titles==null?"":string.Join(";",titles.Select(k=>k.Key+k.Value)))+all+exempt;
  if(key==caseKey)return;caseKey=key;caseFigs=new List<WindCaseFigure>();loadFigs=new List<WindLoadCaseFigure>();caseTorsion=new List<string[]>();caseEdges=new List<WindEdgeLoads.EdgeCalc>();
  foreach(Control c in windCasePanel.Controls.Cast<Control>().ToList()){var pb=c as PictureBox;if(pb!=null&&pb.Image!=null)pb.Image.Dispose();c.Dispose();}windCasePanel.Controls.Clear();
  if(types.Count==0){caseKey="";windCaseNote.Text="No wind faces yet: enter the building in Building inputs, then Calculate.";return;}if(model==null){caseKey="";windCaseNote.Text="Open the .std file (or paste the Nodes and Beams tables) on the Primary loads tab of Design Loads to see the wind load cases on the building."+(ModelProblem!=""?" Not found: "+ModelProblem+".":"");return;}
  try{/* one figure per wind load case (owner: "isa isahin mo based din kung ilan wind load cases"), drawn from the case's own STAAD text;
    the per-level outlines are added only when the levels differ (Case 1 figures of WindCaseFigure) */
   string cn;var texts=WindEdgeLoads.CaseTexts(link,model,out cn,all,!exempt);loadFigs=WindLoadCaseFigure.Build(model,texts,titles,types.Max(t=>t.Top));
   try{caseEdges=WindEdgeLoads.OverhangCalcs(link,model);}catch(Exception){caseEdges=new List<WindEdgeLoads.EdgeCalc>();}caseFigs=WindCaseFigure.Build(model,link,titles);if(caseFigs.Select(f=>f.Types.Travel).Distinct().Count()==caseFigs.Count)caseFigs.Clear();
   if(all&&!exempt){var tp=types.ToDictionary(t=>t.Travel);string nn;var plans=WindEdgeLoads.Plans(model,0,types.Max(t=>t.Top),out nn);
    foreach(var t in types)foreach(var l in WindEdgeLoads.Torsion(model,plans,new List<WindFaceTypes>{t},0.75,0))caseTorsion.Add(new[]{"Case 2, "+t.Travel,F(l.Y),F(l.H),string.Join("; ",l.Parts),F(l.Mt),(l.Edge.Count>=3?l.Edge.Count+" outline joints, Σr² = "+F(l.SumR2)+" m²":l.J2+" / "+l.J1+", d = "+F(l.D))});
    foreach(var x in new[]{"+X","-X"})foreach(var z in new[]{"+Z","-Z"}){if(!tp.ContainsKey(x)||!tp.ContainsKey(z))continue;foreach(var l in WindEdgeLoads.Torsion(model,plans,new List<WindFaceTypes>{tp[x],tp[z]},0.563,0))caseTorsion.Add(new[]{"Case 4, "+x+z,F(l.Y),F(l.H),string.Join("; ",l.Parts),F(l.Mt),(l.Edge.Count>=3?l.Edge.Count+" outline joints, Σr² = "+F(l.SumR2)+" m²":l.J2+" / "+l.J1+", d = "+F(l.D))});}}}
  catch(Exception ex){caseKey="";windCaseNote.Text="Wind load cases: "+ex.Message;return;}
  windCaseNote.Text=loadFigs.Count+" wind load cases (NSCP 2015 Figure 207B.4-8), one plan each on the STAAD model (top view: X to the right, Z down). The STAAD text of the cases is in Load Combinations > STAAD load combinations."+(caseEdges.Count>0?" Roof overhangs and canopies (207B.4.4): "+caseEdges.Count(c=>c.Kind=="canopy")+" canopy, "+caseEdges.Count(c=>c.Kind=="slab")+" slab overhang and "+caseEdges.Count(c=>c.Kind=="truss")+" truss overhang calculations in the report (Case 1).":"");
  Action<Action<Graphics,RectangleF>,Func<float,float,float>> add=(draw,height)=>{float w=1250,fs=13,h=height(w,fs);var bmp=new Bitmap((int)w+20,(int)h+20);using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;draw(g,new RectangleF(10,10,w,h));}windCasePanel.Controls.Add(new PictureBox{Image=bmp,SizeMode=PictureBoxSizeMode.AutoSize,Margin=new Padding(0,0,0,14),BorderStyle=BorderStyle.FixedSingle});};
  foreach(var f in loadFigs){var fig=f;add((g,r)=>fig.Draw(g,r,13),(w,fs)=>{using(var b0=new Bitmap(1,1))using(var g0=Graphics.FromImage(b0))return fig.Height(g0,w,fs);});}
  foreach(var f in caseFigs){var fig=f;add((g,r)=>fig.Draw(g,r,13),(w,fs)=>{using(var b0=new Bitmap(1,1))using(var g0=Graphics.FromImage(b0))return fig.Height(g0,w,fs);});}}
 /* report pages: the case figures flow down the pages, each narrowed until it fits one page */
 void AddWindCasePages(CalculationDocument doc){if(loadFigs.Count==0&&caseFigs.Count==0)return;const float fs=7.7f,top=172,bottom=780;
  /* the cases flow down the pages, as many per page as fit */
  foreach(var f in loadFigs)f.MaxPlan=125;
  var items=loadFigs.Select(f=>new{Draw=(Action<Graphics,RectangleF>)((g,r)=>f.Draw(g,r,fs)),H=(Func<float,float>)(w=>f.ReportHeight(w,fs)),Caption=""}).ToList();
  foreach(var f in caseFigs){var fig=f;items.Add(new{Draw=(Action<Graphics,RectangleF>)((g,r)=>fig.Draw(g,r,fs)),H=(Func<float,float>)(w=>fig.ReportHeight(w,fs)),Caption="Outline of levels "+string.Join(", ",fig.Levels.Select(l=>F(l.Y)))+" m, wind toward "+fig.Types.Travel+"."});}
  var cur=new List<Tuple<Action<Graphics,RectangleF>,RectangleF,string>>();float y=top;bool first=true;
  Action flush=()=>{if(cur.Count==0)return;var parts=cur.ToList();bool f1=first;first=false;doc.Sheets.Add(g=>{CalculationDocument.Section(g,f1?"WIND LOAD CASES (NSCP 2015 FIG. 207B.4-8)":"WIND LOAD CASES (CONTINUED)",130);
   foreach(var q in parts){RichReport.Raster(q.Item1)(g,q.Item2);if(q.Item3!="")CalculationDocument.Text(g,q.Item3,CalculationDocument.L,q.Item2.Bottom+2,CalculationDocument.CW,20);}});cur.Clear();y=top;};
  /* a figure still taller than the page once narrowed (many levels in the legend) is drawn smaller as a whole, never past the page footer
     (owner, 8 December 2026: "paki check lahat ng reports if may ganiyan cases"); narrowing stops at 60 % of the width, where the legend rows
     start to wrap and grow the figure instead */
  float room=bottom-top-30;
  foreach(var it in items){float w=CalculationDocument.CW,h=it.H(w);while(h>room&&w>CalculationDocument.CW*0.6f){float w2=w*0.92f,h2=it.H(w2);if(h2>=h)break;w=w2;h=h2;}
   var draw=it.Draw;if(h>room){float k=room/h,fw=w,fh=h;var inner=it.Draw;draw=(g,r)=>{var st=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/fw,r.Height/fh);inner(g,new RectangleF(0,0,fw,fh));g.Restore(st);};w*=k;h=room;}
   if(y+h>bottom)flush();
   cur.Add(Tuple.Create(draw,new RectangleF(CalculationDocument.L+(CalculationDocument.CW-w)/2,y,w,h),it.Caption));y+=h+(it.Caption!=""?24:14);}flush();
  for(int k=0;k<caseTorsion.Count;k+=18){var rows=caseTorsion.Skip(k).Take(18).ToList();doc.Sheets.Add(g=>{CalculationDocument.Section(g,"WIND LOAD CASES - TORSION OF EACH LEVEL (CASES 2 AND 4)",130);
   CalculationDocument.Table(g,new[]{"Case","Level m","h m","MT = f (PW + PL) B h × 0.15 B (kN·m)","MT kN·m","Joints (F = MT r / Σr²)"},rows,172,new float[]{55,38,28,262,58,80},30);});}
  AddOverhangPages(doc);}
 /* roof overhangs and canopies (owner, 3 December 2026: "isama ang canopies at overhangs, pati sa calculation dapat meron yun"): the same
    numbers as the Case 1 MEMBER LOAD / FLOOR LOAD lines, as calculation-sheet lines; cases 2-4 carry no roof (Fig. 207B.4-8) */
 void AddOverhangPages(CalculationDocument doc){if(caseEdges==null||caseEdges.Count==0)return;
  const string intro="NSCP 2015 207B.4.4: roof overhangs and canopies take the external roof pressure on the top surface (no internal pressure; the space under them is open) and, at the windward face, the positive pressure of the windward wall on the underside, 0.8 qh G, pushing up. p is + toward the surface (down), - away (up). Slab overhangs are written as FLOOR LOAD on their panels; truss overhang parts and canopies as MEMBER LOAD on the chords / rafters, w = p x spacing. Only Case 1 carries roof loads (Fig. 207B.4-8: Cases 2 to 4 load the walls).";
  var pages=new List<List<WindEdgeLoads.EdgeCalc>>();var cur=new List<WindEdgeLoads.EdgeCalc>();float y=172+64,bottom=790;
  foreach(var c in caseEdges){float h=c.Kind=="case"?22:(c.Label.Length>95?40:30);if(c.Kind=="case"&&y+h+30>bottom||y+h>bottom){pages.Add(cur);cur=new List<WindEdgeLoads.EdgeCalc>();y=172;}cur.Add(c);y+=h;}
  if(cur.Count>0)pages.Add(cur);
  for(int k=0;k<pages.Count;k++){var part=pages[k];bool first=k==0;doc.Sheets.Add(g=>{CalculationDocument.Section(g,first?"WIND LOAD CASES - ROOF OVERHANGS AND CANOPIES (207B.4.4)":"ROOF OVERHANGS AND CANOPIES (CONTINUED)",130);
    float yy=172;if(first){CalculationDocument.Text(g,intro,CalculationDocument.L,yy,CalculationDocument.CW,62);yy+=64;}
    foreach(var c in part){if(c.Kind=="case"){yy+=4;CalculationDocument.Text(g,c.Label,CalculationDocument.L,yy,CalculationDocument.CW,14,7.5f,true,PowTheme.Teal);yy+=16;continue;}
     yy=WindAuditPages.CalcLine(g,yy,null,c.Label,c.Text,c.Result)+2;}});}}
}
}
