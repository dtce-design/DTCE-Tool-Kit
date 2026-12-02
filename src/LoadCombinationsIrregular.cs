using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the "Structural irregularities" tab: NSCP 2015 Table 208-9 / 208-10 from the pasted STAAD data and a few inputs, with the suggested structure
   class (owner, 26 November 2026: "for structural irregularities check") */
partial class LoadCombinationsForm {
 readonly DataGridView irrGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label irrStatus=new Label{Dock=DockStyle.Top,Height=60,Padding=new Padding(8),Font=ModernUi.Strong,ForeColor=PowTheme.Ink};string irrSuggested="";Button irrUse;List<IrregularityRow> irrRows=new List<IrregularityRow>();
 /* one sub tab per irregularity (owner, 26 November 2026: "isang sub tab per irregularity"; "yung inputs na needed para autocompute na lang sana
    from staad"): a Summary with the table and the suggested class, then each check with its criterion, how the value was found, the result
    and only its own inputs (most come from the STAAD input of the Primary loads tab and the ρ / Ax tabs) */
 static readonly string[] IrrTitles={"Soft storey","Weight (mass)","Vertical geometry","In-plane discontinuity","Weak storey","Torsion","Re-entrant corners","Diaphragm","Out-of-plane offsets","Nonparallel systems"};
 static readonly string[] IrrHow={
  "Storey stiffness k = storey shear / storey drift of each EQ case, from the STAAD input, the EQ member end forces (ρ tab) and the joint displacements (Ax tab). A storey is soft when k < 70 % of the storey above or < 80 % of the average of the three storeys above.",
  "Seismic weight W of each storey from the STAAD model: dead load (selfweight of the PRIS members and plates, and the Dead reference loads / load cases) + 0.25 x the storage live load LL3 when LL3 is on (NSCP 2015 208.5.1.1); each part to the nearest storey level, columns split between their ends. Without a model, the Earthquake Load sheet's levels (height @ weight). Irregular when a storey's weight is more than 150 % of an adjacent storey; a lighter roof is excepted.",
  "Plan size of the lateral system (columns) of each storey from the STAAD input. Irregular when a storey is more than 130 % of an adjacent storey; a one-storey rooftop structure (penthouse) is not counted.",
  "An in-plane offset of a lateral-force-resisting element greater than its length. The columns that start on a beam (from the STAAD input) are listed below; mark it present when one of them is offset in the plane of its frame.",
  "Storey strength (the lateral strength of the columns, walls and braces of the storey) below 80 % of the storey above. Not available from the STAAD input: mark it present when the design shows it.",
  "Storey drifts at the two ends of each storey (edge displacement of the floor minus the floor below) from the joint displacements of the EQ cases (Ax tab). Irregular when the larger drift exceeds 1.2 times their average. (Ax uses the floor displacements themselves.)",
  "The recesses of each floor plan found from the beams of the STAAD input: a corner recess projects by its own size, a recess in a side by its depth and the narrower wing beside it. Irregular when both projections exceed 15 % of the plan dimension. Typed values override.",
  "Floor area from the STAAD plan; type the openings (stairs, shafts, voids) - the beams alone do not show where the slab is open. Irregular when the openings exceed 50 % of the floor area.",
  "Columns that start on a beam instead of a column below (from the STAAD input) break the lateral force path: listed below.",
  "Horizontal members of the STAAD input that do not run along X or Z."};
 /* orthogonal effects (owner, 1 December 2026: "pwede gumawa ka rin ng check if kailangan ang ortho?"): a check and a suggestion only */
 OrthoResult irrOrtho;readonly DataGridView orthoGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};Label orthoHead,orthoResult,orthoValue;TextBox orthoDetail;
 readonly Label[] irrResult=new Label[10],irrValue=new Label[10],irrHead=new Label[10];readonly TextBox[] irrDetail=new TextBox[10];readonly Timer irrTimer=new Timer{Interval=600};
 void AddIrregularPage(){var sec=Section("Structural irregularities","NSCP 2015 Table 208-9 (vertical) and Table 208-10 (plan): one tab per irregularity. Computed from the STAAD input (Primary loads tab), the EQ member end forces (ρ tab) and the joint displacements (Ax tab); typed values override the automatic ones.");var tab=sec.Parent.Parent as TabPage;
  Func<string,string,int,TextBox> num=(key,text,w)=>{var t=new TextBox{Width=w,Text=text,TextAlign=HorizontalAlignment.Right};Inputs.Add(key,t);return t;};
  var weights=new TextBox{MaxLength=int.MaxValue,Multiline=true,ScrollBars=ScrollBars.Vertical,Width=300,Height=110,Font=new Font("Consolas",9f),AcceptsReturn=true};Inputs.Add("RegWeights",weights);
  var px=num("RegProjX","0",70);var lx=num("RegPlanX","0",70);var pz=num("RegProjZ","0",70);var lz=num("RegPlanZ","0",70);var op=num("RegOpening","0",80);var fa=num("RegFloorArea","0",80);
  var inPlane=new CheckBox{Text="Mark as present (judged from the drawings)",AutoSize=true};var weak=new CheckBox{Text="Mark as present: storey strength < 80 % of the storey above",AutoSize=true};var outPlane=new CheckBox{Text="Mark as present (judged from the drawings)",AutoSize=true};
  Inputs.Add("RegInPlane",inPlane);Inputs.Add("RegWeakStory",weak);Inputs.Add("RegOutOfPlane",outPlane);
  weightLabel=null;Func<string,Control> lab=t=>new Label{Text=t,AutoSize=true,Margin=new Padding(0,6,6,0)};
  var subs=new NavigationTabs{Dock=DockStyle.Fill};
  /* summary */
  var check=new Button{Text="Check now",AutoSize=true};var use=new Button{Text="Use these seismic load cases",AutoSize=true,Enabled=false};irrUse=use;var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(6,4,6,0)};bar.Controls.Add(check);bar.Controls.Add(use);
  foreach(var h in new[]{"Table","Irregularity type","Criterion","Value","Result"})irrGrid.Columns.Add(h,h);irrGrid.Columns[0].FillWeight=30;irrGrid.Columns[1].FillWeight=110;irrGrid.Columns[2].FillWeight=150;irrGrid.Columns[3].FillWeight=150;irrGrid.Columns[4].FillWeight=80;GridAppearance.Apply(irrGrid);
  var summary=new TabPage("Summary"){BackColor=Color.White};summary.Controls.Add(irrGrid);summary.Controls.Add(irrStatus);summary.Controls.Add(bar);subs.TabPages.Add(summary);
  irrGrid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0&&e.RowIndex<11)subs.SelectedIndex=e.RowIndex+1;};
  /* one page per check */
  Control[][] own={new Control[0],new Control[]{(weightLabel=(Label)lab("Storey weights, one per line: level (m)  weight (kN) - from the STAAD model (DL + 0.25 LL3); you may type your own")),weights},new Control[0],new Control[]{inPlane},new Control[]{weak},new Control[0],
   new Control[]{lab("Override (0 = from the STAAD plan):  projection X (m)"),px,lab("of plan X (m)"),lx,lab("projection Z (m)"),pz,lab("of plan Z (m)"),lz},new Control[]{lab("Openings: stairs, shafts, voids (m²)"),op,lab("Floor area (m²; 0 = from the STAAD plan)"),fa},new Control[]{outPlane},new Control[0]};
  for(int k=0;k<10;k++){var page=new TabPage(IrrTitles[k]){BackColor=Color.White,Padding=new Padding(16,12,16,12)};
   irrHead[k]=new Label{Dock=DockStyle.Top,Height=50,Font=new Font("Segoe UI Semibold",11f),ForeColor=PowTheme.Ink,UseMnemonic=false};
   irrResult[k]=new Label{Dock=DockStyle.Top,Height=34,Font=ModernUi.Strong,UseMnemonic=false};irrValue[k]=new Label{Dock=DockStyle.Top,Height=56,ForeColor=PowTheme.Ink,UseMnemonic=false};
   var inputs=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(0,6,0,6),WrapContents=true};foreach(var c in own[k])inputs.Controls.Add(c);
   irrDetail[k]=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.FixedSingle,BackColor=Color.White,Font=new Font("Consolas",9.5f)};
   page.Controls.Add(irrDetail[k]);if(own[k].Length>0)page.Controls.Add(inputs);page.Controls.Add(irrValue[k]);page.Controls.Add(irrResult[k]);page.Controls.Add(irrHead[k]);subs.TabPages.Add(page);}
  /* orthogonal effects: its own sub tab with the column table */
  var fc=num("RegFc","",70);var fy=num("RegFy","",70);var rg=num("RegRhoG","0.01",60);
  {var page=new TabPage("Orthogonal effects"){BackColor=Color.White,Padding=new Padding(16,12,16,12)};
   orthoHead=new Label{Dock=DockStyle.Top,Height=50,Font=new Font("Segoe UI Semibold",11f),ForeColor=PowTheme.Ink,UseMnemonic=false,Text=OrthogonalEffects.Basis+"  ·  Orthogonal effects required?\n"+OrthogonalEffects.Criterion};
   orthoResult=new Label{Dock=DockStyle.Top,Height=34,Font=ModernUi.Strong,UseMnemonic=false};orthoValue=new Label{Dock=DockStyle.Top,Height=56,ForeColor=PowTheme.Ink,UseMnemonic=false};
   var inputs=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(0,6,0,6),WrapContents=true};
   foreach(var c in new Control[]{lab("f'c (MPa; blank = from the STAAD input)"),fc,lab("fy (MPa; blank = from the STAAD input)"),fy,lab("Minimum steel ratio ρg = Ast / Ag (0.01 = NSCP minimum)"),rg})inputs.Controls.Add(c);
   foreach(var h in new[]{"Column","Joints","Level (m)","Size (mm)","Ag (mm²)","Po (kN)","0.20 Po (kN)","P_EQX (kN)","P_EQZ (kN)","P_EQ / Po","Two systems","Result"})orthoGrid.Columns.Add(h,h);{var fw=new float[]{6,8,8,9,9,9,9,8,8,7,11,15};for(int i=0;i<fw.Length;i++)orthoGrid.Columns[i].FillWeight=fw[i];}GridAppearance.Apply(orthoGrid);
   orthoDetail=new TextBox{Dock=DockStyle.Bottom,Height=190,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.FixedSingle,BackColor=Color.White,Font=new Font("Consolas",9.5f)};
   page.Controls.Add(orthoGrid);page.Controls.Add(orthoDetail);page.Controls.Add(inputs);page.Controls.Add(orthoValue);page.Controls.Add(orthoResult);page.Controls.Add(orthoHead);subs.TabPages.Add(page);}
  var body=new Panel{Dock=DockStyle.Fill};body.Controls.Add(subs);if(tab!=null){tab.Controls.Clear();tab.Controls.Add(body);}
  irrStatus.Text="Paste the STAAD input (Primary loads tab), the EQ member end forces (ρ tab) and the joint displacements (Ax tab).";
  check.Click+=(s,e)=>CheckIrregularities();
  use.Click+=(s,e)=>{var combo=(ComboBox)Inputs["Structure"];for(int i=0;i<combo.Items.Count;i++)if(Convert.ToString(combo.Items[i]).StartsWith(irrSuggested+" "))combo.SelectedIndex=i;};
  /* rechecked by itself when the tab opens and when one of its inputs changes */
  irrTimer.Tick+=(s,e)=>{irrTimer.Stop();if(!IsDisposed&&IsHandleCreated)CheckIrregularities();};Disposed+=(s,e)=>irrTimer.Dispose();
  foreach(Control c in new Control[]{weights,px,lx,pz,lz,op,fa,inPlane,weak,outPlane,fc,fy,rg}){c.TextChanged+=(s,e)=>{if(Restoring)return;irrTimer.Stop();irrTimer.Start();};var cb=c as CheckBox;if(cb!=null)cb.CheckedChanged+=(s,e)=>{if(Restoring)return;irrTimer.Stop();irrTimer.Start();};}
  tab.VisibleChanged+=(s,e)=>{if(tab.Visible&&!Restoring)CheckIrregularities();};}
 IrregularityInput IrrInput(){Func<string,double> d=k=>{double v;return double.TryParse(Value(k),NumberStyles.Float,CultureInfo.InvariantCulture,out v)?v:0;};
  return new IrregularityInput{Weights=Value("RegWeights"),ProjX=d("RegProjX"),PlanX=d("RegPlanX"),ProjZ=d("RegProjZ"),PlanZ=d("RegPlanZ"),Opening=d("RegOpening"),FloorArea=d("RegFloorArea"),InPlane=On("RegInPlane"),WeakStory=On("RegWeakStory"),OutOfPlane=On("RegOutOfPlane")};}
 /* the rows and the suggestion (also used by the report) */
 internal List<IrregularityRow> Irregularities(out string summary){summary="";irrSuggested="";StaadModel model=null;Dictionary<string,double[]> forces=null,disp=null;var eq=new List<StaadPrimary>();
  try{string mt,ft;RhoTexts(out mt,out ft);if(RedundancyFactor.HasModel(Value("AxDisplacements")))mt=Value("AxDisplacements");/* the model pasted before the run (a .std file or the Nodes / Beams tables) */if(!RedundancyFactor.HasModel(mt)&&RedundancyFactor.HasModel(Value("StaadInput")))mt=Value("StaadInput");if(RedundancyFactor.HasModel(mt)){model=RedundancyFactor.ReadModel(mt);eq=RedundancyFactor.SeismicCases(mt).Where(p=>p.Axis!="").ToList();}else{string err;model=InputModel(out err);}
   if(eq.Count==0)eq=StaadCombinations.Parse(Value("Primary")).Where(p=>p.Kind=="E"&&p.Axis!="").ToList();
   try{if(ft.Trim()!="")forces=RedundancyFactor.ReadForces(ft,model);}catch(Exception){}try{if(Value("AxDisplacements")!="")disp=TorsionAmplification.ReadDisplacements(Value("AxDisplacements"));}catch(Exception){}}catch(Exception){}
  string ax;ComputeAx(out ax);/* openings picked on the plans count in the diaphragm check */try{model=WithOpenings(model);}catch(Exception){}var rows=StructuralIrregularity.Check(model,forces,disp,eq,axResults,IrrInput());
  try{string mt2,ft2;RhoTexts(out mt2,out ft2);string unit;double toKn=OrthogonalEffects.ForceUnit(ft2,mt2,out unit);Func<string,double> d=k=>{double v;return double.TryParse(Value(k),NumberStyles.Float,CultureInfo.InvariantCulture,out v)?v:0;};
   irrOrtho=OrthogonalEffects.Check(model,new[]{mt2,Value("StaadInput"),Value("AxDisplacements"),ft2,Value("RhoModel"),Value("RhoForces")},forces,eq,d("RegFc"),d("RegFy"),Value("RegRhoG").Trim()==""?0.01:d("RegRhoG"),toKn);irrOrtho.ForceUnit=unit;}
  catch(Exception e){irrOrtho=new OrthoResult{Value="could not be checked: "+e.Message,Why=e.Message};}string why;/* symmetrical / unsymmetrical from the natural torsion (the EQ cases without the accidental eccentricity) */irrSuggested=StructuralIrregularity.Suggest(rows,axNatural.Count>0?axNatural:axResults,out why);
  /* the class only picks the seismic primary cases of the combinations (owner, 26 November 2026: "bat ano yung structure C sa summary? e for load
     combo lang naman yun para madetermine yung primary cases") */
  summary=(irrSuggested==""?"Result: not complete - ":"Result: ")+why+"."+(irrSuggested==""?"":" Seismic load cases for the combinations: "+CaseSet(irrSuggested)+".")+OrthoSentence();
  /* flexible diaphragms (UBC 1630.6) and displacements without the accidental torsion, in the summary too */string flex=TorsionAmplification.FlexibleNote(axResults);if(flex!="")summary+=" "+flex;if(axResults.Count>0&&!axResults.Any(r=>r.Accidental))summary+=" Torsion check: no accidental torsion in the displacements - add the torsion check cases of the generated STAAD input.";return rows;}
 /* the orthogonal effects check in one sentence for the summary */
 string OrthoSentence(){var o=irrOrtho;if(o==null)return "";return " Orthogonal effects: "+o.Result+" ("+o.Why+")"+"."+(o.Suggest==""?"":" "+o.Suggest);}
 string[] OrthoRow(){var o=irrOrtho;return new[]{"208","Orthogonal effects required? (from UBC 1633.1)",OrthogonalEffects.Criterion,o.Value,o.Result};}
 static string[] OrthoCells(OrthoColumn c){Func<double,string,string> f=(v,fm)=>double.IsNaN(v)||v==0&&fm!="0.000"?"-":v.ToString(fm,CultureInfo.InvariantCulture);
  return new[]{c.Member.ToString(),c.Bottom+" - "+c.Top,c.Z0.ToString("0.##",CultureInfo.InvariantCulture)+" - "+c.Z1.ToString("0.##",CultureInfo.InvariantCulture),!c.HasSize?"-":c.Round?"Ø"+c.B.ToString("0",CultureInfo.InvariantCulture):c.B.ToString("0",CultureInfo.InvariantCulture)+" x "+c.H.ToString("0",CultureInfo.InvariantCulture),
   c.HasSize?c.Ag.ToString("#,##0",CultureInfo.InvariantCulture):"-",f(c.Po,"#,##0.#"),f(0.2*c.Po,"#,##0.#"),f(c.PX,"0.#"),f(c.PZ,"0.#"),double.IsNaN(c.Ratio)?"-":c.Ratio.ToString("0.000",CultureInfo.InvariantCulture),c.TwoSystems?"yes ("+c.Systems+")":"no ("+c.Systems+")",c.Result};}
 void ShowOrtho(){var o=irrOrtho;if(o==null||orthoResult==null)return;PowTheme.Apply(orthoGrid);orthoGrid.Rows.Clear();bool req=o.IsRequired,open=o.Result==OrthogonalEffects.NotChecked;
  orthoResult.Text="Result: orthogonal effects "+o.Result.ToLowerInvariant()+(o.Suggest==""?"":"  -  "+(req?"warning":"suggestion"));orthoResult.ForeColor=req?Color.Firebrick:open?PowTheme.Muted:PowTheme.Teal;orthoValue.Text=o.Value;
  foreach(var c in o.Columns){int i=orthoGrid.Rows.Add(OrthoCells(c));if(c==o.Governing)orthoGrid.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,240,214);if(c.Result=="Orthogonal required")orthoGrid.Rows[i].DefaultCellStyle.ForeColor=Color.Firebrick;else if(!c.TwoSystems)orthoGrid.Rows[i].DefaultCellStyle.ForeColor=PowTheme.Muted;}
  var t=new System.Text.StringBuilder("How it is found: "+OrthogonalEffects.Basis+". In Seismic Zones 2 and 4 the orthogonal effects (100 % of one direction + 30 % of the other) are considered when the structure has nonparallel systems (Table 208-10 type 5) or a column is part of two or more intersecting lateral-force-resisting systems - except columns whose axial load due to the seismic forces acting in either direction is less than 20 % of the column axial load capacity. A column is in two systems when beams (or vertical plate walls) frame in along X and along Z at its ends; P_EQ = max |axial| over the EQ primary cases of each direction (member end forces, ρ tab); Po = 0.85 f'c (Ag - Ast) + fy Ast with Ast = ρg Ag and the PRIS size of MEMBER PROPERTY. The governing column is highlighted.\n\n");
  foreach(var c in o.Calcs)t.Append((c[0]==""?"    ":c[0]+":  ")+c[1]+" = "+c[2]+"\n");
  if(o.Suggest!="")t.Append("\n"+(req?"Warning: ":"Suggestion: ")+o.Suggest+" This is a check only: the seismic load cases (A / B / C) and the combinations are not changed.");
  orthoDetail.Text=t.ToString().Replace("\n","\r\n");var page=orthoGrid.Parent as TabPage;if(page!=null)page.Text="Orthogonal effects"+(req?" ✕":open?"":" ✓");}
 static string CaseSet(string c){return c=="C"?"C, orthogonal 100 % + 30 % (irregular)":c=="B"?"B, accidental torsion ±E (regular, unsymmetrical)":c=="A"?"A, EQ ±X, ±Z (regular, symmetrical)":"-";}
 void CheckIrregularities(){/* the app's grid style for a grid filled after it is shown */PowTheme.Apply(irrGrid);irrGrid.Rows.Clear();string text;irrRows=Irregularities(out text);foreach(var r in irrRows){int i=irrGrid.Rows.Add(r.Table,r.Type,r.Criterion,r.Value,r.Result);if(r.Result.StartsWith(StructuralIrregularity.Irregular))irrGrid.Rows[i].DefaultCellStyle.ForeColor=Color.Firebrick;}
  if(irrOrtho!=null){int i=irrGrid.Rows.Add(OrthoRow());if(irrOrtho.IsRequired)irrGrid.Rows[i].DefaultCellStyle.ForeColor=Color.Firebrick;}ShowOrtho();
  /* each check on its own tab */
  for(int k=0;k<10&&k<irrRows.Count;k++){var r=irrRows[k];if(irrHead[k]==null)continue;bool bad=r.Result.StartsWith(StructuralIrregularity.Irregular),open=r.Result==StructuralIrregularity.NotChecked;
   irrHead[k].Text="Table "+r.Table+"  ·  "+r.Type+"\n"+r.Criterion;irrResult[k].Text="Result: "+r.Result;irrResult[k].ForeColor=bad?Color.Firebrick:open?PowTheme.Muted:PowTheme.Teal;irrValue[k].Text=r.Value;
   irrDetail[k].Text=("How it is found: "+IrrHow[k]+(string.IsNullOrEmpty(r.Detail)?"":"\n\n"+r.Detail)+(r.Recommend==""?"":"\n\nRecommendation: "+r.Recommend)).Replace("\n","\r\n");var page=irrHead[k].Parent as TabPage;if(page!=null)page.Text=IrrTitles[k]+(bad?" ✕":open?"":" ✓");}
  /* the class is the owner's choice on the Primary loads tab; the check only suggests it (owner, 28 November 2026: "yung sa eq ako magseselect if
     anong case sa primary cases"; supersedes the v10.0.63 automatic class) */if(eqHint!=null)eqHint.Text=irrSuggested==""?"Irregularity check: "+text:"Suggested by the irregularity check: "+CaseSet(irrSuggested)+". "+text;
  irrStatus.ForeColor=irrSuggested=="C"?Color.Firebrick:PowTheme.Teal;irrStatus.Text=text+"  Now used: "+CaseSet(Value("Structure").Substring(0,1))+".";if(irrUse!=null){irrUse.Enabled=irrSuggested!="";irrUse.Text=irrSuggested==""?"Use these seismic load cases":"Use "+CaseSet(irrSuggested);}}
 bool IrregularReport(RichReport rep,int no){string text;var rows=Irregularities(out text);if(rows.All(r=>r.Result==StructuralIrregularity.NotChecked||r.Value.StartsWith("marked absent"))&&(irrOrtho==null||irrOrtho.Result==OrthogonalEffects.NotChecked))return false;
  rep.Heading(no+"  STRUCTURAL IRREGULARITIES (Tables 208-9 and 208-10)").Paragraph("Vertical irregularities of Table 208-9 and plan irregularities of Table 208-10, from the STAAD model, the member end forces and the joint displacements of the EQ cases (storey stiffness k = storey shear / storey drift), and the designer's inputs where marked. A structure with any irregularity is taken as irregular (structure C: orthogonal effects); a regular structure with dmax / davg over 1.05 as unsymmetrical (structure B: natural and accidental torsion).");
  rep.Table(new[]{"Table","Irregularity","Criterion","Value","Result"},rows.Select(r=>new[]{r.Table,r.Type,r.Criterion,r.Value,r.Result}).Concat(irrOrtho!=null?new[]{OrthoRow()}:new string[0][]),new float[]{8,22,26,28,16});
  rep.Paragraph(text+" Used in the combinations: "+CaseSet(Value("Structure").Substring(0,1))+".");
  /* the full check of each irregularity: criterion, data table, calculations, figure, result (owner, 28 November 2026: "yung sa irregularities sana
     full check naman with tables diagrams calculations") */
  int sub=1;foreach(var r in rows){string id=no+"."+(sub++);rep.SubTitle(id+"  Table "+r.Table+" type "+r.Type).Paragraph("Criterion: "+r.Criterion+".",true);int step=1;
   if(r.Head!=null&&r.Rows.Count>0)rep.Table(r.Head,r.Rows,r.Widths??r.Head.Select(h=>1f).ToArray(),x=>x.Length>0&&x[x.Length-1]==StructuralIrregularity.Irregular?(System.Drawing.Color?)System.Drawing.Color.FromArgb(255,235,232):null);
   foreach(var c in r.Calcs)rep.Calc((step++).ToString(),c[0],c[1],c[2]);
   if(r.Figure!=null)rep.Figure(r.FigureH,RichReport.Raster(r.Figure),r.Caption);
   rep.Calc((step++).ToString(),"Result",r.Head==null&&r.Calcs.Count==0?r.Value:"",r.Result,true);if(r.Recommend!="")rep.Paragraph("Recommendation: "+r.Recommend);}
  if(irrOrtho!=null)OrthoReport(rep,no+"."+sub);
  if(rows.Any(r=>r.Result.StartsWith(StructuralIrregularity.Irregular))&&!Value("Structure").StartsWith("C"))rep.Paragraph("Recommendation: the structure has an irregularity - choose the orthogonal seismic load cases (C) under EQ primary cases on the Primary loads tab; the cases now used are "+CaseSet(Value("Structure").Substring(0,1))+".",false,true);
  return true;}
 /* the orthogonal effects check: criterion, calculation lines, the column table (columns in two systems, highest ratio first), result */
 void OrthoReport(RichReport rep,string id){var o=irrOrtho;rep.SubTitle(id+"  Orthogonal effects required? (NSCP 2015 208, from UBC 1633.1)").Paragraph("Criterion: in Seismic Zones 2 and 4 the orthogonal effects (100 % of the forces in one direction + 30 % in the perpendicular direction) are considered when the structure has nonparallel systems (Table 208-10 type 5) or a column is part of two or more intersecting lateral-force-resisting systems, except columns whose axial load due to the seismic forces acting in either direction is less than 20 % of the column axial load capacity Po = 0.85 f'c (Ag - Ast) + fy Ast.",true);
  foreach(var c in o.Calcs)rep.Calc("",c[0],c[1],c[2]);
  var two=o.Columns.Where(c=>c.TwoSystems).ToList();if(two.Count>0){const int max=30;
   /* compact for the page: no joints column, short system / result words */
   rep.Table(new[]{"Member","Level (m)","Size (mm)","Ag (mm²)","Po (kN)","0.20 Po (kN)","P_EQX (kN)","P_EQZ (kN)","P_EQ / Po","Systems","Result"},two.Take(max).Select(c=>{var x=OrthoCells(c);return new[]{x[0],x[2],x[3],x[4],x[5],x[6],x[7],x[8],x[9],c.Systems.Replace("X and Z","X + Z"),x[11]=="Orthogonal required"?"Required":x[11].StartsWith("Exempt")?"Exempt":x[11]};}),new float[]{8,8,11,10,9,9,8,8,8,9,12},x=>x[x.Length-1]=="Required"?(Color?)Color.FromArgb(255,235,232):null);
   if(two.Count>max)rep.Paragraph((two.Count-max)+" more columns in two systems with a lower P_EQ / Po are not listed.",true);}
  rep.Calc("","Result: orthogonal effects",o.Value,o.Result,true);
  if(o.Suggest!="")rep.Paragraph((o.IsRequired?"Warning: ":"Suggestion: ")+o.Suggest+" This is a check only; the seismic load cases now used are "+CaseSet(Value("Structure").Substring(0,1))+".",false,o.IsRequired);}
}
}
