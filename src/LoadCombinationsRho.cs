using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Text;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the "Redundancy factor ρ" tab of the Load Combinations sheet: paste the STAAD input and the member end forces of the EQ cases; ρ per
   direction from Eq. 208-20 (RedundancyFactor). Owner (26 November 2026, "ikaw na bahala sa redundancy basta paste ko na lang yung required"):
   everything else is automatic - the EQ cases and directions, the lateral system, A_B, the column pairs - and ρ goes into Factors */
partial class LoadCombinationsForm {
 readonly DataGridView rhoGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label rhoStatus=new Label{Dock=DockStyle.Top,Height=150,Padding=new Padding(8),ForeColor=PowTheme.Teal,Font=ModernUi.Body};
 readonly Timer rhoTimer=new Timer{Interval=700};double rhoFound=double.NaN;List<string[]> rhoRows=new List<string[]>();
 /* the last computation, for the step-by-step calculation (owner, 30 November 2026: "clear and detailed computation explanation visualization ng computation ng redundancy factor") */
 List<RhoResult> rhoResults=new List<RhoResult>();double rhoArea=double.NaN;string rhoKind="";/* dual check (owner, 2 December 2026: "lagyan mo ng check yung 25%"): the smallest share of the base story shear taken by the frames */double rhoFrameShare=double.NaN;string rhoFrameCase="";bool rhoDualDropped;/* the basis of the dual choice (box "frames checked to resist 25 % of V on their own") and the load cases not computed */string rhoDualBasis="";List<string> rhoSkipped=new List<string>();bool rhoZone2,rhoAreaTyped;readonly CalculationReportView rhoCalcView=new CalculationReportView{Dock=DockStyle.Fill};
 internal static readonly string[] RhoSystems={"Automatic (braces: braced; walls: dual; else SMRF in Zone 4)","Moment-resisting frame","Special moment-resisting frame (SMRF, ρ ≤ 1.25)","Braced frame","Dual system (80 % of r_i)","Shear walls (typed below)"};
 bool splitSet;
 void AddRhoPage(){var sec=Section("Redundancy factor ρ","NSCP 2015 Eq. 208-20: ρ = 2 − 6.1 / (r_max √A_B). Paste the STAAD input and the member end forces; the rest is automatic and ρ goes into Factors.");var tab=sec.Parent.Parent as TabPage;
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(8),WrapContents=true};Func<string,Control,Control> pair=(t,c)=>{var p=new FlowLayoutPanel{AutoSize=true,Margin=new Padding(0,0,18,6)};p.Controls.Add(new Label{Text=t,AutoSize=true,Padding=new Padding(0,6,4,0),Font=ModernUi.Strong});p.Controls.Add(c);return p;};
  var system=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=470};system.Items.AddRange(RhoSystems);system.SelectedIndex=0;var zone=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=90};zone.Items.AddRange(new object[]{"Zone 4","Zone 2"});zone.SelectedIndex=0;
  var area=new TextBox{Width=110};var go=new Button{Text="Recompute ρ",AutoSize=true};
  bar.Controls.Add(pair("Lateral system",system));bar.Controls.Add(pair("Seismic zone",zone));bar.Controls.Add(pair("A_B (m²), blank = from the base joints",area));/* the dual system's frames must resist 25 % of V on their own (NSCP 2015 208.4.6.4): that needs a separate frame-only analysis - the
     share of the full model's story shear is only an indication; the box records the user's confirmation */var frames25=new CheckBox{Text="Frames checked to resist 25 % of V on their own (separate frame-only analysis)",AutoSize=true,Checked=false,Margin=new Padding(0,6,18,6)};Inputs.Add("RhoFrames25",frames25);bar.Controls.Add(frames25);frames25.CheckedChanged+=(s6,e6)=>{if(Restoring)return;rhoTimer.Stop();rhoTimer.Start();};
  bar.Controls.Add(go);var anl=new Button{Text="Open .ANL file…",AutoSize=true};anl.Click+=(s9,e9)=>OpenAnl();bar.Controls.Add(anl);
  Func<string,string,TextBox> box=(key,hint)=>{var t=new TextBox{MaxLength=int.MaxValue,Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Font=new Font("Consolas",9f),AcceptsReturn=true};Inputs.Add(key,t);return t;};
  var model=box("RhoModel","");var forces=box("RhoForces","");var walls=box("RhoWalls","");/* the plate corner forces of the .ANL (walls), kept with the sheet, not shown */var plateBox=new TextBox{MaxLength=int.MaxValue,Multiline=true};Inputs.Add("RhoElements",plateBox);Inputs.Add("RhoSystem",system);Inputs.Add("RhoZone",zone);Inputs.Add("RhoArea",area);
  Func<string,Control,Control> titled=(t,c)=>{var p=new Panel{Dock=DockStyle.Fill,Padding=new Padding(4)};p.Controls.Add(c);p.Controls.Add(new Label{Text=t,Dock=DockStyle.Top,Height=34,ForeColor=PowTheme.Ink});return p;};
  /* inputs on the left, the calculation on the right (owner, 1 December 2026: "yung calculation pwede sa isang side?"): the paste boxes stack */var pastes=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};for(int k=0;k<3;k++)pastes.RowStyles.Add(new RowStyle(SizeType.Percent,k==2?25:40));
  /* one model for the whole sheet (owner, 27 November 2026: "bat kailangan kong magpaste ng multiple std file?"): the model of the Primary
     loads tab; this box stays hidden unless an older sheet has its own STAAD input in it */
  var modelPanel=titled("STAAD input of an older sheet (the model now comes from the Primary loads tab)",model);pastes.Controls.Add(modelPanel,0,0);pastes.Controls.Add(titled("Paste the member end forces after the run: Post-processing > Beam > End Forces table, select all, copy (or the .ANL output). The model is the one on the Primary loads tab.",forces),0,1);
  Action showModel=()=>{bool on=model.Text.Trim()!="";modelPanel.Visible=on;pastes.RowStyles[0].Height=on?40:0;pastes.RowStyles[1].Height=on?40:75;};model.TextChanged+=(s0,e0)=>showModel();showModel();
  pastes.Controls.Add(titled("Shear walls only (lateral system Shear walls): bottom m; story shear kN; wall shear kN; lw m",walls),0,2);
  foreach(var h in new[]{"Load case","Story from (m)","to (m)","Story shear","Governing element","Element shear","r_i","≤ 2/3 h"})rhoGrid.Columns.Add(h,h);rhoGrid.Columns[4].FillWeight=330;GridAppearance.Apply(rhoGrid);
  var rhoTabs=new NavigationTabs{Dock=DockStyle.Fill};var tTable=new TabPage("Table"){BackColor=Color.White};tTable.Controls.Add(rhoGrid);var tCalc=new TabPage("Step-by-step calculation"){BackColor=Color.White};tCalc.Controls.Add(rhoCalcView);rhoTabs.TabPages.Add(tCalc);rhoTabs.TabPages.Add(tTable);
  tCalc.VisibleChanged+=(s9,e9)=>{if(tCalc.Visible)ShowRhoCalc();};
  var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Vertical,SplitterWidth=6,FixedPanel=FixedPanel.None};split.Panel1.Controls.Add(pastes);split.Panel1.Controls.Add(rhoStatus);split.Panel1.Controls.Add(bar);split.Panel2.Controls.Add(rhoTabs);
  /* the result box grows to its text, so every line shows (the "not computed" reason and what to do) */Action fitStatus=()=>{if(rhoStatus.IsDisposed||rhoStatus.Width<50)return;var sz=TextRenderer.MeasureText(rhoStatus.Text??"",rhoStatus.Font,new Size(rhoStatus.Width-rhoStatus.Padding.Horizontal,0),TextFormatFlags.WordBreak);rhoStatus.Height=Math.Max(40,sz.Height+rhoStatus.Padding.Vertical+6);};rhoStatus.TextChanged+=(s7,e7)=>fitStatus();rhoStatus.SizeChanged+=(s7,e7)=>{if(rhoStatus.Height<40)fitStatus();};split.Panel1.SizeChanged+=(s7,e7)=>fitStatus();
  split.SizeChanged+=(s8,e8)=>{if(!split.IsDisposed&&split.Width>200&&!splitSet){splitSet=true;try{split.SplitterDistance=(int)(split.Width*0.42);}catch(Exception){}}};
  var body=new Panel{Dock=DockStyle.Fill};body.Controls.Add(split);if(tab!=null){tab.Controls.Clear();tab.Controls.Add(body);}
  go.Click+=(s,e)=>ComputeRho();rhoTimer.Tick+=(s,e)=>{rhoTimer.Stop();if(!IsDisposed)ComputeRho();};
  foreach(Control c in new Control[]{model,forces,walls,system,zone,area})c.TextChanged+=(s,e)=>{if(Restoring)return;rhoTimer.Stop();rhoTimer.Start();};Disposed+=(s,e)=>rhoTimer.Dispose();
  /* automatic also from the model of the Primary loads tab and whenever the ρ tab is shown (owner, 28 November 2026: "automatic ba ito?" -
     before, only the boxes of this tab started it) */
  HandleCreated+=(s,e)=>{foreach(var key in new[]{"StaadInput","StaadBeams"}){Control pasted;if(Inputs.TryGetValue(key,out pasted))pasted.TextChanged+=(s1,e1)=>{if(Restoring)return;rhoTimer.Stop();rhoTimer.Start();};}};
  if(tab!=null)tab.VisibleChanged+=(s,e)=>{if(tab.Visible&&!Restoring&&!IsDisposed)ComputeRho();};}
 /* the STAAD output file instead of copy and paste (owner, 28 November 2026: "i open ko na lang yung ANL file tapos bahala na yung app";
    "para di ko na copy paste"): its JOINT DISPLACEMENT blocks go to the Ax tab and its MEMBER END FORCES blocks to the ρ tab */
 internal void OpenAnl(){using(var d=new OpenFileDialog{Title="STAAD output file (after the run)",Filter="STAAD output (*.anl)|*.anl|All files (*.*)|*.*"}){if(d.ShowDialog(this)!=DialogResult.OK)return;OpenAnlPath(d.FileName);}}
 /* reads a STAAD output file (also from the one "Open STAAD files" button of the Primary loads tab) */
 internal void OpenAnlPath(string path){var d=new{FileName=path};{
   try{string disp,forces,elems,all=StaadAnl.Read(d.FileName);StaadAnl.Split(all,out disp,out forces,out elems);Inputs["RhoElements"].Text=elems;string period=StaadPeriod.Keep(all);if(period!="")Inputs["AnlPeriod"].Text=period;ComputePeriod();
    if(disp==""&&forces==""&&period=="")throw new Exception("The file has no JOINT DISPLACEMENT or MEMBER END FORCES output. Keep the PRINT JOINT DISPLACEMENTS / PRINT MEMBER FORCES commands of the generated STAAD input (ANALYSIS AND REPORTS) and run STAAD again.");
    if(forces!="")Inputs["RhoForces"].Text=forces;if(disp!="")Inputs["AxDisplacements"].Text=disp;
    ComputeRho();ComputeAx();
    /* what was really computed (owner, 1 December 2026: the message said "ρ computed" while the tab said the wall shears were missing) */
    bool rhoOk=!double.IsNaN(rhoFound);string why=rhoOk?"":(rhoStatus.Text??"").Split('\n')[0].Trim();
    string fix="";if(!rhoOk&&elems==""&&why.IndexOf("wall shears",StringComparison.OrdinalIgnoreCase)>=0){string mt,ft;RhoTexts(out mt,out ft);var eqNos=RedundancyFactor.SeismicCases(mt).Select(p=>p.No).Distinct().OrderBy(x=>x).ToList();
     fix="\r\n\r\nAdd these lines after PERFORM ANALYSIS in the STAAD input, run it again, then open the new .ANL:\r\n   LOAD LIST "+(eqNos.Count>0?string.Join(" ",eqNos):"<EQ load cases>")+"\r\n   PRINT ELEMENT FORCE\r\n(The Load Combinations STAAD output already has them.)";}
    AppMessage.Show(this,System.IO.Path.GetFileName(d.FileName)+" read:\r\n- member end forces: "+(forces!=""?"yes":"not in the file")+"\r\n- joint displacements: "+(disp!=""?"yes - Ax computed":"not in the file")+"\r\n- plate (wall) forces: "+(elems!=""?"yes":"not in the file")+"\r\n- period: "+(period!=""?"yes":"not in the file")+"\r\n\r\nRedundancy factor ρ: "+(rhoOk?"computed, ρ = "+Fr(rhoFound,"0.0##"):"not computed - "+why)+fix,"Open .ANL file",MessageBoxButtons.OK,rhoOk?MessageBoxIcon.Information:MessageBoxIcon.Warning);}
   catch(Exception ex){AppMessage.Show(this,ex.Message,"Open .ANL file",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}}
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string Fr(double v,string f="0.###"){return v.ToString(f,Ci);}
 internal void ComputeRho(){rhoGrid.Rows.Clear();rhoFound=double.NaN;bool walls=Value("RhoSystem").StartsWith("Shear");if(walls?Value("RhoWalls").Trim()=="":Value("RhoForces").Trim()==""){rhoStatus.ForeColor=PowTheme.Ink;rhoStatus.Text="After the STAAD run, paste the member end forces; ρ is computed with the model of the Primary loads tab and put into Factors automatically (ρ = 1.0 until then).";return;}
  /* the primary loads follow the pasted model while they are still the example (or empty) */string mt,ft;RhoTexts(out mt,out ft);var heads=PrimaryLines(mt);string prim=Value("Primary").Replace("\r","").Trim();if(heads!=""&&(prim==""||prim==StaadCombinations.Example.Trim()))Inputs["Primary"].Text=heads.Replace("\n","\r\n");
  string text;rhoFound=ComputeRho(out text,true);rhoStatus.ForeColor=double.IsNaN(rhoFound)?Color.Firebrick:PowTheme.Teal;
  /* the computed ρ goes straight into the combinations */if(!double.IsNaN(rhoFound)){string v=Fr(rhoFound,"0.0##");if(Value("Rho")!=v)Inputs["Rho"].Text=v;}rhoStatus.Text=text;if(rhoCalcView.Visible&&IsHandleCreated)BeginInvoke((Action)ShowRhoCalc);}
 /* the LOAD n ... lines (primary load cases) of a STAAD input */
 internal static string PrimaryLines(string text){var lines=new List<string>();foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=System.Text.RegularExpressions.Regex.Replace(raw.Trim(),@"^\d+\.\s+","");if(System.Text.RegularExpressions.Regex.IsMatch(line,@"^LOAD\s+\d+",System.Text.RegularExpressions.RegexOptions.IgnoreCase)&&!System.Text.RegularExpressions.Regex.IsMatch(line,@"\bCOMB",System.Text.RegularExpressions.RegexOptions.IgnoreCase))lines.Add(line);}return string.Join("\n",lines);}
 /* which box holds the model and which the end forces, whatever the order they were pasted in (an .ANL holds both) */
 void RhoTexts(out string modelText,out string forceText){string a=Value("RhoModel"),b=Value("RhoForces");bool am=RedundancyFactor.HasModel(a),bm=RedundancyFactor.HasModel(b);
  if(!am&&bm){modelText=b;forceText=a.Trim()!=""?a:b;}else{modelText=a;forceText=b.Trim()!=""?b:a;}
  /* the model of the Primary loads tab when no other is given */if(!RedundancyFactor.HasModel(modelText)){string pm=PrimaryModelText();if(pm!="")modelText=pm;}}
 /* the Primary loads tab's model as STAAD input text: the .std as given, or the Nodes / Beams tables written as JOINT COORDINATES and MEMBER
    INCIDENCES with the primary LOAD lines (the EQ cases) */
 string PrimaryModelText(){string nodes=Value("StaadInput");if(RedundancyFactor.HasModel(nodes))return nodes;string err;var m=InputModel(out err);if(m==null)return "";var ci=System.Globalization.CultureInfo.InvariantCulture;
  var b=new System.Text.StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");foreach(var j in m.Joints.Values.OrderBy(j=>j.No))b.Append(j.No).Append(" ").Append(j.X.ToString("R",ci)).Append(" ").Append(j.Y.ToString("R",ci)).Append(" ").Append(j.Z.ToString("R",ci)).Append(";\n");
  b.Append("MEMBER INCIDENCES\n");foreach(var mm in m.Members.Values.OrderBy(x=>x.No))b.Append(mm.No).Append(" ").Append(mm.A).Append(" ").Append(mm.B).Append(";\n");b.Append(Value("Primary").Replace("\r","")).Append("\nFINISH\n");return b.ToString();}
 /* the governing ρ (NaN on error); fills the grid when asked */
 internal double ComputeRho(out string summary,bool fill){summary="";rhoRows=new List<string[]>();rhoResults=new List<RhoResult>();rhoArea=double.NaN;rhoSkipped=new List<string>();rhoDualBasis="";try{
   string sys=Value("RhoSystem");string kind=sys.StartsWith("Automatic")?"Auto":sys.StartsWith("Special")?"Moment SMRF":sys.StartsWith("Moment")?"Moment":sys.StartsWith("Braced")?"Braced":sys.StartsWith("Dual")?"Dual":"Walls";bool zone2=Value("RhoZone")=="Zone 2";
   /* the zone of the Earthquake Load sheet wins (Zone 2: Palawan, Sulu, Tawi-Tawi; Zone 4 elsewhere) */var eqz=EarthquakeLink.Load();if(eqz!=null&&(eqz.Zone==2||eqz.Zone==4))zone2=eqz.Zone==2;
   var results=new List<RhoResult>();double area=double.NaN,typed;
   if(kind=="Walls"){/* typed: bottom; V; Vwall; lw */var r=new RhoResult{Case="Shear walls (typed)",Axis=""};
    foreach(var line in Value("RhoWalls").Split('\n')){var t=line.Split(new[]{';',',','\t'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).ToArray();double b,v,vw,lw;if(t.Length<4||!double.TryParse(t[0],NumberStyles.Float,Ci,out b)||!double.TryParse(t[1],NumberStyles.Float,Ci,out v)||!double.TryParse(t[2],NumberStyles.Float,Ci,out vw)||!double.TryParse(t[3],NumberStyles.Float,Ci,out lw)||v<=0||lw<=0)continue;
     r.Stories.Add(new RhoStory{Bottom=b,Top=double.NaN,Shear=v,Element=vw*3.05/lw,Element0="wall "+Fr(vw)+" kN x 3.05 / "+Fr(lw)+" m",Ratio=vw*3.05/lw/v,Counted=true});}
    if(r.Stories.Count==0)throw new Exception("Shear walls: type one line per story (bottom m; story shear kN; wall shear kN; lw m), for the stories at or below two-thirds of the height.");
    var g=r.Stories.OrderByDescending(x=>x.Ratio).First();r.RMax=g.Ratio;r.Governing="r_max = "+Fr(g.Ratio)+" at "+Fr(g.Bottom,"0.##")+" m";results.Add(r);}
   else{string modelText,forceText;RhoTexts(out modelText,out forceText);var model=RedundancyFactor.ReadModel(modelText);var forces=RedundancyFactor.ReadForces(forceText,model);var plates=RedundancyFactor.ReadElementForces(Value("RhoElements"));area=RedundancyFactor.BaseArea(model);
    /* the lateral system from the model (owner, 28 November 2026: "di ba madetermine yung frame type based sa inputs?"; "SMRF lang naman ang
       tinatanggap sa ph e zone 4"): braces -> braced frame; plate walls with the frames -> dual (80 %); otherwise a moment frame, special (SMRF,
       rho <= 1.25) in Zone 4 where only SMRF is accepted for concrete moment frames, ordinary in Zone 2 */
    if(kind=="Auto"){bool br=RedundancyFactor.HasBraces(model);kind=br?"Braced":model.Plates?"Dual":zone2?"Moment":"Moment SMRF";
     /* short lines (owner, 1 December 2026: "AYUSIN" - the long run-on notes were hard to read) */summary+="Lateral system: "+(br?"braced frame (the model has braces)":model.Plates?"dual - "+model.WallPlates+" wall plates with the moment frames; r_i at 80 %":zone2?"moment-resisting frame":"special moment-resisting frame (SMRF), ρ ≤ 1.25")+" - Seismic Zone "+(zone2?"2":"4")+(model.SlabPlates>0?" ("+model.SlabPlates+" slab plates are not walls)":"")+".\n";}
    /* walls without their shears would give a ρ that is too low: not computed until the plate forces are read */
    if(kind=="Dual"&&model.Plates&&plates.Count==0)throw new Exception("ρ not computed yet - the wall shears are missing.\nThe model has "+model.WallPlates+" wall plates, but the .ANL has no ELEMENT FORCE output.\nRun STAAD with the generated input (it prints the element forces of the EQ cases), then Open .ANL file again.\nOr choose Lateral system = Shear walls and type them on the right.");
    /* the EQ cases and their directions: the LOAD cases of the STAAD input, else the Primary loads, else the titles of the force table */
    var eq=RedundancyFactor.SeismicCases(modelText).Where(p=>p.Axis!="").ToList();if(eq.Count==0)eq=StaadCombinations.Parse(Value("Primary")).Where(p=>p.Kind=="E"&&p.Axis!="").ToList();if(eq.Count==0)eq=RedundancyFactor.TableCases(forceText).Where(p=>p.Axis!="").ToList();
    if(eq.Count==0)throw new Exception("No seismic load case with an X or Z direction was found (LOAD n LOADTYPE SEISMIC TITLE EQ+X, or UBC / IBC LOAD X): paste the whole STAAD input.");
    /* each case on its own: a case without the end forces of every column / brace of a counted story is not computed (its reason shown),
       the other cases still are */
    var skipped=new List<string>();var tried=new HashSet<string>();
    Func<string,List<RhoResult>> run=k=>{var list=new List<RhoResult>();skipped.Clear();tried.Clear();foreach(var p in eq){if(!forces.Keys.Any(x=>x.Split('|')[1]==p.No.ToString(Ci)))continue;tried.Add(p.Axis);
      try{list.Add(RedundancyFactor.Compute(model,forces,p.No,p.No+" "+p.Title,p.Axis,k,plates));}catch(Exception ex){skipped.Add(ex.Message);}}return list;};
    results.AddRange(run(kind));
    if(results.Count==0&&skipped.Count>0)throw new Exception("ρ not computed:\n"+string.Join("\n",skipped));
    if(results.Count==0)throw new Exception("The pasted end forces have none of the EQ load cases ("+string.Join(", ",eq.Select(p=>p.No+" "+p.Title))+").");
    /* a direction whose every case failed has no ρ: the larger of the directions would be unknown */
    var lost=tried.Where(a=>!results.Any(r=>r.Axis==a)).ToList();if(lost.Count>0)throw new Exception("ρ not computed - no load case of direction "+string.Join(", ",lost)+" could be computed:\n"+string.Join("\n",skipped));
    /* dual system (NSCP 208.4.6.4 / Table 208-11 note): the moment frames must be able to resist at least 25 % of the base shear on their own.
       Check from the analysis: the frames' (columns + braces) share of the shear of the lowest story; under 25 % the automatic choice is a
       building frame / shear wall system (no 80 %), a chosen Dual stays but is flagged */
    rhoFrameShare=double.NaN;rhoFrameCase="";rhoDualDropped=false;rhoDualBasis="";bool frames25=On("RhoFrames25");
    if(kind=="Dual"){foreach(var r in results){var b=r.Stories.Where(x=>x.Shear>1e-9).OrderBy(x=>x.Bottom).FirstOrDefault();if(b==null)continue;double share=b.FrameShear/b.Shear;if(double.IsNaN(rhoFrameShare)||share<rhoFrameShare){rhoFrameShare=share;rhoFrameCase=r.Case;}}
     if(!double.IsNaN(rhoFrameShare)){
      string sh=Fr(100*rhoFrameShare,"0.#")+" % of the base story shear in the analysis ("+rhoFrameCase+")";
      if(rhoFrameShare<0.25&&!frames25&&sys.StartsWith("Automatic")){kind="Wall frame";rhoDualDropped=true;results.Clear();results.AddRange(run(kind));
       rhoDualBasis="the frames take only "+sh+" - under 25 % and not checked on their own: shear walls (building frame), r_i without the 80 %";}
      else if(frames25)rhoDualBasis="dual - the frames are checked to resist 25 % of V on their own (separate frame-only analysis, user's confirmation); the analysis share is "+sh;
      else if(rhoFrameShare<0.25)rhoDualBasis="the frames take only "+sh+" - under 25 %. Dual is kept as chosen; the frames must be shown to resist 25 % of V on their own (separate frame-only analysis), then tick the box";
      else rhoDualBasis="the frames take "+sh+" - an indication only: dual (80 % of r_i) to be confirmed - the code asks the frames to resist 25 % of V on their own (separate frame-only analysis); tick the box once checked";
      summary+="Dual check: "+rhoDualBasis+".\n";}}
    rhoSkipped=new List<string>(skipped);if(skipped.Count>0)summary+="Not computed: "+string.Join("\n",skipped)+"\n";
    if(model.Notes.Count>0)summary+=string.Join(" ",model.Notes.Distinct())+"\n";}
   if(double.TryParse(Value("RhoArea"),NumberStyles.Float,Ci,out typed)&&typed>0)area=typed;if(!(area>0))throw new Exception("Enter the ground floor area A_B (m²).");
   rhoRows=results.SelectMany(r=>r.Stories.Select(st=>new[]{r.Case,Fr(st.Bottom,"0.##"),double.IsNaN(st.Top)?"":Fr(st.Top,"0.##"),Fr(st.Shear,"0.##"),st.Element0,Fr(st.Element,"0.##"),Fr(st.Ratio),st.Counted?"yes":"no"})).ToList();
   rhoResults=results;rhoArea=area;rhoKind=kind;rhoZone2=zone2;rhoAreaTyped=typed>0;
   if(fill)foreach(var row in rhoRows)rhoGrid.Rows.Add(row);
   var lines=new List<string>();double governing=1;
   foreach(var g in results.GroupBy(r=>r.Axis)){var worst=g.OrderByDescending(r=>r.RMax).First();double raw;string note;double rho=RedundancyFactor.Rho(worst.RMax,area,kind,zone2,out raw,out note);governing=Math.Max(governing,rho);
    string gov=worst.Governing;int cut=gov.IndexOf("The model has plate");if(cut>=0)gov=gov.Substring(0,cut).Trim();
    lines.Add((g.Key==""?"":g.Key+" ("+worst.Case+"): ")+gov.TrimEnd('.',' ')+"  →  ρ = "+Fr(raw)+(note!=""?" → "+Fr(rho):"")+(rho!=raw?" (limit)":""));}
   summary+=string.Join("\n",lines)+"\nA_B = "+Fr(area,"0.#")+" m²"+(typed>0?" (typed)":" (ground floor)")+"  ·  ρ used = "+Fr(governing,"0.0##")+" (larger direction; 1.0 for drift)";
   return governing;}
  catch(Exception ex){summary=ex.Message;return double.NaN;}}
 /* report: section "Redundancy factor" when the STAAD model / forces (or the typed walls) were given */
 void RhoReport(RichReport rep,int no,double rhoUsed){bool walls=Value("RhoSystem").StartsWith("Shear");if(walls?Value("RhoWalls").Trim()=="":Value("RhoForces").Trim()==""&&Value("RhoModel").Trim()=="")return;string text;double rho=ComputeRho(out text,false);
  RhoSteps(rep,no,text,rho);
  if(!double.IsNaN(rho)&&Math.Abs(rho-rhoUsed)>0.0005)rep.Paragraph("Note: the combinations use ρ = "+Fr(rhoUsed,"0.0##")+" (Factors), not the computed "+Fr(rho,"0.0##")+".");}
 void ShowRhoCalc(){try{string text;double rho=ComputeRho(out text,false);var rep=new RichReport("Redundancy Factor - NSCP 2015");RhoSteps(rep,1,text,rho);rhoCalcView.SetDocument(rep.Build());}catch(Exception){}}
 /* the calculation step by step, with a story diagram per direction */
 void RhoSteps(RichReport rep,int no,string text,double rho){
  rep.Heading(no+"  REDUNDANCY FACTOR ρ (NSCP 2015 Section 208.5.1.1)");
  rep.Paragraph("ρ = 2 − 6.1 / (r_max √A_B)   (Eq. 208-20),   1.0 ≤ ρ ≤ 1.5;   SMRF: ρ ≤ 1.25;   ρ = 1.0 for drift and in Seismic Zone 2.",false,true);
  rep.Paragraph("r_i = the share of the story shear carried by the single element that carries the most: moment frame - the two columns of one bay joined by beams with moment connections (beams with pinned ends, MEMBER RELEASE MZ / TRUSS, are no bay; 70 % of a column with bays on both sides); bays along the building axis nearest the loading direction (rotated grids); column shears along the loading direction (local shears turned by BETA); the story shear is the algebraic sum of the element shears along the loading direction (the sum of absolute values where a direction is not known); braced frame - the horizontal component along the loading direction of the most loaded brace; shear wall - per wall pier (openings split a wall): V_pier × 3.05 / l_w (l_w of the pier, in m). A load case without the end forces of every column / brace is not computed. r_max = the largest r_i of the stories in the lower two-thirds of the height. A dual system takes 80 % of r_i. A_B = ground floor area (m²).");
  if(double.IsNaN(rho)||rhoResults.Count==0){foreach(var line in text.Split('\n'))if(line.Trim()!="")rep.Paragraph(line);return;}
  bool dual=rhoKind=="Dual";int step=1;
  rep.Calc(no+"."+step++,"Lateral system",rhoKind=="Auto"?"automatic":rhoKind=="Moment SMRF"?"special moment-resisting frame (SMRF), Zone 4":rhoKind=="Moment"?"moment-resisting frame":rhoKind=="Braced"?"braced frame":rhoKind=="Dual"?"dual system: walls / braces with moment frames - 80 % of r_i":rhoKind=="Wall frame"?"shear walls with frames (building frame): the frames take under 25 % of the base shear, no 80 %":"shear walls (typed)",dual?"× 0.8":"× 1.0");
  if(!double.IsNaN(rhoFrameShare))rep.Calc(no+"."+step++,"Dual check (25 %)","frames (columns + braces) / story shear of the lowest story, smallest of the EQ cases ("+rhoFrameCase+"); a dual system needs moment frames able to resist at least 25 % of the base shear on their own (separate frame-only analysis) - basis: "+rhoDualBasis,Fr(100*rhoFrameShare,"0.#")+" % "+(On("RhoFrames25")?"frames checked: dual":rhoFrameShare>=0.25?"≥ 25 %: dual, to be confirmed":rhoDualDropped?"< 25 %: shear walls":"< 25 %: check the frames for 25 % V"));
  foreach(var sk in rhoSkipped)rep.Paragraph("Not computed: "+sk,true);
  rep.Calc(no+"."+step++,"Ground floor area A_B",rhoAreaTyped?"typed":"ground floor plan of the model",Fr(rhoArea,"0.#")+" m²   √A_B = "+Fr(Math.Sqrt(rhoArea),"0.##"));
  double governing=1;
  foreach(var g in rhoResults.GroupBy(x=>x.Axis)){var worst=g.OrderByDescending(x=>x.RMax).First();string dir=g.Key==""?"":"direction "+g.Key+", ";
   rep.SubTitle(no+"."+step+"  "+(g.Key==""?"Shear walls":"Direction "+g.Key)+" - governing load case "+worst.Case);int sub=1;
   var stories=worst.Stories.Where(x=>x.Shear>1e-9).ToList();
   /* the table of every load case and story (owner, 2 December 2026: "iattached mo siguro yung table sa redundancy factor sa report. diko magets yung bar chart") */
   var cases=g.ToList();var trows=cases.SelectMany(r=>r.Stories.Select(st=>new[]{r.Case,Fr(st.Bottom,"0.##"),double.IsNaN(st.Top)?"":Fr(st.Top,"0.##"),Fr(st.Shear,"0.##"),st.Element0,Fr(st.Element,"0.##"),Fr(st.Ratio),st.Counted?"yes":"no"})).ToList();
   string gov=Fr(worst.RMax);
   rep.Table(new[]{"Load case","Story from (m)","to (m)","Story shear (kN)","Governing element","Element shear (kN)","r_i","≤ 2/3 h"},trows,new float[]{14,8,7,10,33,10,7,7},
    row=>row[0]==worst.Case&&row[6]==gov&&row[7]=="yes"?(Color?)Color.FromArgb(255,243,205):null);
   rep.Paragraph("Highlighted: the governing r_max of direction "+(g.Key==""?"":g.Key)+". Stories above two-thirds of the height (\u2264 2/3 h = no) are listed but not counted.",true);
   foreach(var st in stories){string label="Story "+Fr(st.Bottom,"0.##")+(double.IsNaN(st.Top)?"":" – "+Fr(st.Top,"0.##"))+" m"+(st.Counted?"":" (above 2/3 h, not counted)");
    bool wall=st.Element0.StartsWith("wall");double raw=dual?st.Ratio/0.8:st.Ratio;
    string formula=wall?"r_i = V_wall × 3.05 / l_w / V_story = ("+st.Element0.Substring(st.Element0.IndexOf(':')+1).Trim()+") / "+Fr(st.Shear,"0.##")+" kN":"r_i = V_element / V_story = "+Fr(st.Element,"0.##")+" / "+Fr(st.Shear,"0.##")+" kN";
    rep.Calc((sub++).ToString(),label,(wall?"":st.Element0+": ")+formula+(dual?" = "+Fr(raw)+" × 0.8":""),"r_i = "+Fr(st.Ratio));}
   rep.Calc((sub++).ToString(),"r_max","largest r_i at or below two-thirds of the height: "+worst.Governing.Substring(Math.Max(0,worst.Governing.IndexOf("r_max"))),"r_max = "+Fr(worst.RMax),true);
   double rawRho;string note;double rd=RedundancyFactor.Rho(worst.RMax,rhoArea,rhoKind,rhoZone2,out rawRho,out note);governing=Math.Max(governing,rd);
   rep.Calc((sub++).ToString(),"ρ "+(g.Key==""?"":"("+g.Key+")"),"2 − 6.1 / ("+Fr(worst.RMax)+" × "+Fr(Math.Sqrt(rhoArea),"0.##")+") = 2 − "+Fr(6.1/(worst.RMax*Math.Sqrt(rhoArea)))+" = "+Fr(rawRho)+(note!=""?";  "+note:""),"ρ = "+Fr(rd),true);step++;}
  rep.Calc(no+"."+step,"ρ used","the larger of the directions (ρ = 1.0 for drift)","ρ = "+Fr(governing,"0.0##"),true);}
 /* storys as bands: total story shear (grey), the governing element's share (teal), r_i at the right; the 2/3 height line dashed */
 static void DrawRhoStories(Graphics g,RectangleF rc,List<RhoStory> stories,RhoResult res){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  double top=stories.Max(s=>s.Top),bot=stories.Min(s=>s.Bottom);if(top<=bot)return;double vmax=stories.Max(s=>s.Shear);float left=rc.Left+70,right=rc.Right-150,y0=rc.Bottom-18,y1=rc.Top+8;
  Func<double,float> Y=h=>(float)(y0-(h-bot)/(top-bot)*(y0-y1));Func<double,float> X=v=>(float)(left+v/vmax*(right-left));
  using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var fb=ReportPaperScope.MakeFont(ReportPaperScope.Body,FontStyle.Bold))using(var grey=new SolidBrush(Color.FromArgb(214,221,228)))using(var teal=new SolidBrush(Color.FromArgb(28,128,118)))using(var red=new SolidBrush(Color.FromArgb(190,50,40)))using(var line=new Pen(Color.FromArgb(120,130,140),1f)){
   var gov=stories.Where(s=>s.Counted).OrderByDescending(s=>s.Ratio).FirstOrDefault();
   foreach(var s in stories){float ya=Y(s.Top)+3,yb=Y(s.Bottom)-3;if(yb-ya<6){ya-=2;yb+=2;}g.FillRectangle(grey,left,ya,X(s.Shear)-left,yb-ya);g.FillRectangle(teal,left,ya,Math.Max(1,X(Math.Min(s.Shear,s.Element))-left),yb-ya);
    if(s==gov)using(var pg=new Pen(Color.FromArgb(190,50,40),2f))g.DrawRectangle(pg,left,ya,X(s.Shear)-left,yb-ya);
    g.DrawString("V = "+s.Shear.ToString("0.#",Ci)+" kN",f,Brushes.Black,X(s.Shear)+4,(ya+yb)/2-12);g.DrawString("r_i = "+s.Ratio.ToString("0.000",Ci)+(s.Counted?"":" (not counted)"),s==gov?fb:f,s==gov?(Brush)red:Brushes.Black,X(s.Shear)+4,(ya+yb)/2);}
   foreach(var h in stories.Select(s=>s.Bottom).Concat(new[]{top}).Distinct()){float y=Y(h);g.DrawLine(line,left-6,y,right,y);g.DrawString(h.ToString("0.##",Ci)+" m",f,Brushes.Black,rc.Left,y-6);}
   float yl=Y(bot+2.0/3*(top-bot));using(var dash=new Pen(Color.FromArgb(190,50,40),1.2f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash})g.DrawLine(dash,left-6,yl,right+140,yl);g.DrawString("2/3 h",f,red,rc.Left+30,yl-12);
   g.FillRectangle(grey,left,rc.Bottom-12,10,8);g.DrawString("story shear",f,Brushes.Black,left+12,rc.Bottom-14);g.FillRectangle(teal,left+90,rc.Bottom-12,10,8);g.DrawString("governing element",f,Brushes.Black,left+102,rc.Bottom-14);}}
}
}
