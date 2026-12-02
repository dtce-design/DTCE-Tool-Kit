using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the "Torsional amplification Ax" tab: Ax starts at 1.0; after the STAAD run the joint displacements of the EQ cases are pasted and Ax
   (and ACC = 0.05 Ax of case B) is replaced by the computed value; reported as its own section */
partial class LoadCombinationsForm {
 readonly DataGridView axGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label axStatus=new Label{Dock=DockStyle.Top,Height=78,Padding=new Padding(8),ForeColor=PowTheme.Ink,Font=ModernUi.Strong};readonly Timer axTimer=new Timer{Interval=700};List<string[]> axRows=new List<string[]>();internal List<AxResult> axResults=new List<AxResult>();
 void AddAxPage(){var sec=Section("Torsional amplification Ax","Ax = (dmax / 1.2 davg)^2, 1.0 to 3.0. Start with Ax = 1.0, run STAAD, then paste the joint displacements of the EQ cases here (sets A / C: the torsion check cases EQ+X ACC+ ... with the 5 % accidental eccentricity; set B: the +E / -E cases): Ax and ACC = 0.05 Ax are replaced.");var tab=sec.Parent.Parent as TabPage;
  var box=new TextBox{MaxLength=int.MaxValue,Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Font=new Font("Consolas",9f),AcceptsReturn=true};Inputs.Add("AxDisplacements",box);
  var cap=new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(4),ForeColor=PowTheme.Ink,Text="Paste the joint displacements of the EQ cases: Post-processing > Node > Displacements table, select all, copy (or the .ANL JOINT DISPLACEMENT). The joints and levels come from the STAAD input of the Redundancy factor ρ tab (or an .ANL pasted here)."};
  var paste=new Panel{Dock=DockStyle.Top,Height=230,Padding=new Padding(8)};paste.Controls.Add(box);var anl=new Button{Text="Open .ANL file…",AutoSize=true,Dock=DockStyle.Top};anl.Click+=(s9,e9)=>OpenAnl();paste.Controls.Add(anl);paste.Controls.Add(cap);
  foreach(var h in new[]{"Load case","Level (m)","d edge 1","d edge 2","dmax","davg","dmax / davg","Ax"})axGrid.Columns.Add(h,h);GridAppearance.Apply(axGrid);
  var body=new Panel{Dock=DockStyle.Fill};body.Controls.Add(axGrid);body.Controls.Add(axStatus);body.Controls.Add(paste);if(tab!=null){tab.Controls.Clear();tab.Controls.Add(body);}
  axStatus.Text="Ax = 1.0 until the joint displacements are pasted.";
  box.TextChanged+=(s,e)=>{if(Restoring)return;axTimer.Stop();axTimer.Start();};axTimer.Tick+=(s,e)=>{axTimer.Stop();if(!IsDisposed)ComputeAx();};Disposed+=(s,e)=>axTimer.Dispose();}
 internal void ComputeAx(){axGrid.Rows.Clear();if(Value("AxDisplacements")==""){axStatus.ForeColor=PowTheme.Ink;axStatus.Text="Ax = 1.0 until the joint displacements are pasted.";return;}
  string text;double ax=ComputeAx(out text);axStatus.ForeColor=double.IsNaN(ax)?Color.Firebrick:PowTheme.Teal;foreach(var r in axRows)axGrid.Rows.Add(r);
  if(!double.IsNaN(ax)){string v=ax.ToString("0.0##",CultureInfo.InvariantCulture);if(Value("Ax")!=v)Inputs["Ax"].Text=v;text+="\nAx = "+v+" is used: ACC = 0.05 x "+v+" = "+(0.05*ax).ToString("0.0###",CultureInfo.InvariantCulture)+" (Primary loads).";}
  /* Ax only enters the seismic load cases B (owner, 30 November 2026: "di naman need yung Ax kasi ortho ang ginamit") */if(!Value("Structure").StartsWith("B"))text="Not used by the combinations: Ax only scales the accidental torsion ACC of the seismic load cases B; the cases "+Value("Structure").Substring(0,1)+" have no ACC.\n"+text;axStatus.Text=text;}
 /* the governing Ax (NaN on error). The displacements must include the accidental torsion (UBC 1630.7: Ax from the displacements under the
    design forces with the 5 % eccentricity): set B - its +E / -E cases (ACC); sets A / C - the torsion check cases EQ+X ACC+ ... (TORSION
    CHECK) of the generated STAAD input; without them the EQ cases are used with a note (unconservative). axNatural: the EQ cases themselves
    (the natural torsion, for the A / B suggestion of the irregularity check) */
 internal List<AxResult> axNatural=new List<AxResult>();
 internal double ComputeAx(out string summary){summary="";axRows=new List<string[]>();axResults=new List<AxResult>();axNatural=new List<AxResult>();try{
   string dispText=Value("AxDisplacements");string modelText;if(RedundancyFactor.HasModel(dispText))modelText=dispText;else{string f;RhoTexts(out modelText,out f);}
   if(!RedundancyFactor.HasModel(modelText))throw new Exception("Paste the STAAD input in the Redundancy factor ρ tab (or an .ANL with the input here): the joints give the floor levels and edges.");
   var model=RedundancyFactor.ReadModel(modelText);var disp=TorsionAmplification.ReadDisplacements(dispText);bool rigid=model.Diaphragms.Count>0||TorsionAmplification.RigidFloors(modelText)||TorsionAmplification.RigidFloors(Value("StaadInput"));
   string set=Value("Structure");set=set==""?"C":set.Substring(0,1);
   var eq=RedundancyFactor.SeismicCases(modelText).Where(p=>p.Axis!="").ToList();bool fromModel=eq.Count>0;if(eq.Count==0)eq=StaadCombinations.Parse(Value("Primary")).Where(p=>p.Kind=="E"&&p.Axis!="").ToList();
   /* the torsion check cases: in the STAAD input, else (no LOAD lines in the model) the numbers the generated output gives them */
   var checks=set=="B"?new List<StaadPrimary>():StaadCombinations.TorsionCheckCases(modelText);
   if(set!="B"&&checks.Count==0&&!fromModel)checks=StaadCombinations.TorsionChecks(StaadCombinations.Parse(Value("Primary")),set).Where(p=>p.Axis!="").ToList();
   Func<StaadPrimary,bool> given=p=>disp.Keys.Any(k=>k.EndsWith("|"+p.No.ToString(CultureInfo.InvariantCulture)));
   foreach(var p in eq){if(!given(p))continue;var r=TorsionAmplification.Compute(model,disp,p.No,p.No+" "+p.Title,p.Axis,rigid);r.Accidental=set=="B";axNatural.Add(r);}
   var withAcc=new List<AxResult>();foreach(var p in checks){if(!given(p))continue;var r=TorsionAmplification.Compute(model,disp,p.No,p.No+" "+p.Title,p.Axis,rigid);r.Accidental=true;withAcc.Add(r);}
   var results=withAcc.Count>0?withAcc:axNatural;
   axResults=results;
   if(results.Count==0)throw new Exception("The pasted displacements have none of the EQ load cases ("+string.Join(", ",eq.Concat(checks).Select(p=>p.No+" "+p.Title))+").");
   Func<double,string> f3=v=>double.IsPositiveInfinity(v)?"∞ (pure torsion)":v.ToString("0.###",CultureInfo.InvariantCulture);
   axRows=results.SelectMany(r=>r.Levels.Select(l=>new[]{r.Case,l.Level.ToString("0.##",CultureInfo.InvariantCulture),f3(l.D1),f3(l.D2),f3(l.DMax),f3(l.DAvg),f3(l.Ratio),l.Flexible?"not used (flexible diaphragm)":f3(l.Ax)})).ToList();
   var g=results.OrderByDescending(r=>r.Ax).First();summary="Governing: load case "+g.Case+", "+g.Governing+". Signed displacements in the load direction at the two extreme edges (columns / walls) of each storey level (units as pasted).";
   if(withAcc.Count>0)summary+=" The displacements are those of the torsion check cases (accidental eccentricity ±5 %).";
   else if(set=="B")summary+=" The displacements are those of the +E / -E cases (with the accidental eccentricity ACC).";
   else summary+=" Note: no accidental torsion in the displacements - add the torsion check cases (EQ+X ACC+ / ACC- ... of the generated STAAD input) and run STAAD again; the EQ cases alone are unconservative.";
   string flex=TorsionAmplification.FlexibleNote(results);if(flex!="")summary+=" "+flex;else if(rigid)summary+=" Rigid floors in the model (FLOOR DIAPHRAGM / DEPENDENT): no flexible diaphragm check.";else if(TorsionAmplification.FlexChecked(results))summary+=" Diaphragms checked: none flexible (deformation ≤ 2 x average storey drift, UBC 1630.6).";
   var axNotes=results.SelectMany(r=>r.Notes).Distinct().ToList();if(axNotes.Count>0)summary+=" Note: "+string.Join("; ",axNotes.Take(4))+(axNotes.Count>4?" (+"+(axNotes.Count-4)+" more)":"")+".";
   /* Ax only where a torsional irregularity exists (owner, 28 November 2026: "if required ba talaga ... pati yung amplification factor"): NSCP
      2015 208.5.7.6 [UBC 1630.7] amplifies the accidental torsion only for a structure with the torsional irregularity of Table 208-10 type 1 -
      storey drift at one end over 1.2 times the average of the two ends */
   var dr=results.SelectMany(r=>StructuralIrregularity.TorsionDrifts(r).Select(d=>new{r,d})).OrderByDescending(x=>x.d[5]).FirstOrDefault();
   if(dr!=null&&dr.d[5]<=1.2){summary+=" No torsional irregularity (largest storey drift ratio "+f3(dr.d[5])+" ≤ 1.2 at "+dr.r.Case+"): Ax is not required, Ax = 1.0.";return 1.0;}
   if(dr==null&&results.All(r=>r.Levels.All(l=>l.Flexible))){summary+=" Every level has a flexible diaphragm: Ax is not used, Ax = 1.0.";return 1.0;}
   if(dr!=null)summary+=" Torsional irregularity (storey drift ratio "+f3(dr.d[5])+" > 1.2 at "+dr.r.Case+"): Ax applies.";
   summary+=" "+TorsionAmplification.PerLevel(results);
   return g.Ax;}
  catch(Exception ex){summary=ex.Message;return double.NaN;}}
 void AxReport(RichReport rep,int no){if(Value("AxDisplacements").Trim()=="")return;string text;double ax=ComputeAx(out text);
  rep.Heading(no+"  TORSIONAL AMPLIFICATION FACTOR Ax").Paragraph("Ax applies only where the torsional irregularity of Table 208-10 type 1 exists (storey drift at one end over 1.2 times the average of the two ends; NSCP 2015 208.5.7.6). Ax = (dmax / 1.2 davg)^2 from the floor displacements, not less than 1.0 nor more than 3.0; the accidental torsion of case B is applied as ACC = 0.05 Ax. dmax is the larger and davg the average of the displacements in the load direction at the two extreme edges of the level, from the STAAD analysis with Ax = 1.0 and the 5 % accidental eccentricity (the torsion check cases EQ+X ACC+ / ACC- ... of sets A and C, the +E / -E cases of set B). Ax is found per level; a single Ax, the largest, is applied to all levels (conservative). Levels with a flexible diaphragm (deformation more than 2 times the average storey drift, UBC 1630.6) are not checked for type 1 and get no Ax.");
  if(!Value("Structure").StartsWith("B"))rep.Paragraph("Not used by the combinations of this sheet: Ax only scales the accidental torsion ACC of the seismic load cases B; the cases "+Value("Structure").Substring(0,1)+" have no ACC. Shown for information.",false,true);
  rep.Paragraph(text);if(axRows.Count>0)rep.Table(new[]{"Load case","Level (m)","d edge 1","d edge 2","dmax","davg","dmax/davg","Ax"},axRows,new float[]{20,10,10,10,10,10,12,8});
  if(!double.IsNaN(ax)){string v=ax.ToString("0.0##",CultureInfo.InvariantCulture);
   rep.Calc("1","Torsional amplification factor (NSCP 2015 208.5.7.6)",text.Contains("Ax is not required")?"no torsional irregularity: Ax is not required":"Ax = (dmax / 1.2 davg)², largest level applied to all levels, 1.0 ≤ Ax ≤ 3.0","Ax = "+v);
   rep.Calc("2","Accidental torsion of case B","ACC = 0.05 Ax = 0.05 × "+v,"ACC = "+(0.05*ax).ToString("0.0###",CultureInfo.InvariantCulture),true);}}
}
}
