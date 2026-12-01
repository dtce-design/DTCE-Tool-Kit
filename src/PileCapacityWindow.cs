using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Text;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Pile Capacity design sheet (owner, 29 November 2026: "sa design sheets maglagay ng bagong tab Foundations ... gumawa ng bagong design sheet for pile
   capacity. bored driven precast etc."; "lahat ng pile capacity na gagamitin sa staad advanced foundation at sa rcdc ... ibigay mo options for
   different diameters"): the borehole layers and the pile give, for every diameter, the allowable compression, tension and shear capacity in kN -
   the "Pile Capacity" table of STAAD Advanced Foundation / RCDC (Pile Diameter, Compression, Tension, Shear). */
sealed class PileCapacityForm:DesignSheetForm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 readonly DataGridView results=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label note=new Label{Dock=DockStyle.Top,Height=52,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink};
 public PileCapacityForm():base("Pile Capacity - allowable compression, tension and shear per pile diameter (STAAD Advanced Foundation / RCDC)","Pile-Capacity"){
  var pile=Section("Pile","Pile type, the diameters to give capacities for, and the pile length below the cut-off. Depths are measured from the ground surface of the borehole.");
  Choice(pile,"PileType","Pile type",PileCapacity.Types);
  NumberField(pile,"Diameters","Pile diameters (mm), separated by commas","400, 500, 600, 750, 800, 900, 1000, 1200");
  NumberField(pile,"Length","Pile length below the cut-off (m)","");NumberField(pile,"CutOff","Cut-off depth below the ground (m)","0");
  NumberField(pile,"WaterTable","Ground water depth below the ground (m); blank = none","");
  Toggle(pile,"FixedHead","Pile head fixed in the pile cap (lateral capacity)",true);NumberField(pile,"Eccentricity","Lateral load height above the ground, e (m)","0");
  var soil=Section("Borehole layers","One layer per line, from the top down: top (m), bottom (m), soil (clay / sand / silt …), SPT N, unit weight γ (kN/m³, blank = 18 clay / 19 sand), cu (kPa, clay; blank = 6 N), φ (°, sand; blank = from N). Columns separated by tabs (paste from Excel) or commas. The layers must reach below the pile tip.");
  var layers=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Width=1000,Height=220,Tag="FullWidth",Font=new Font("Consolas",9.5f),MaxLength=0};Field(soil,"Layers","Top\tBottom\tSoil\tN\tγ\tcu\tφ",layers);
  var factors=Section("Factors and pile material","Factors of safety on the ultimate capacities, and the pile section for the structural limit and the yield moment of the lateral (Broms) check.");
  NumberField(factors,"FsCompression","Factor of safety, compression","2.5");NumberField(factors,"FsTension","Factor of safety, tension (uplift)","3.0");NumberField(factors,"FsLateral","Factor of safety, lateral","2.5");
  NumberField(factors,"Fc","Concrete fc' (MPa)","28");NumberField(factors,"Fy","Reinforcement fy (MPa)","414");NumberField(factors,"SteelRatio","Longitudinal steel ratio ρ (%)","1.0");NumberField(factors,"Fpc","Effective prestress fpc (MPa), prestressed piles","");Toggle(factors,"Zone4","Seismic Zone 4 (minimum pile reinforcement)",true);NumberField(factors,"ConcreteUnit","Concrete unit weight (kN/m³)","24");
  /* results: the STAAD / RCDC pile capacity table */
  var page=new TabPage("Pile capacities");results.Columns.Add(new DataGridViewCheckBoxColumn{Name="Use",HeaderText="Use",FillWeight=30});
  foreach(var h in new[]{"Pile Diameter (Ø mm)","Compression Capacity (kN)","Tension Capacity (kN)","Shear Capacity (kN)","Compression governed by","Tip layer","NSCP checks"})results.Columns.Add(h,h);
  for(int i=1;i<results.ColumnCount;i++)results.Columns[i].ReadOnly=true;GridAppearance.Apply(results);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};var copy=new Button{Text="Copy checked rows for STAAD / RCDC",AutoSize=true};copy.Click+=(s,e)=>{var t=CheckedTable();if(t!="")Clipboard.SetText(t);};bar.Controls.Add(copy);
  page.Controls.Add(results);page.Controls.Add(bar);page.Controls.Add(note);AddResultPage(page);
  note.Text="Calculate to get the allowable capacities. Check the diameters to use, then copy them into the Pile Capacity table of STAAD Advanced Foundation or RCDC.";}
 PileInput Input(List<string> problems){var inp=new PileInput{Type=Value("PileType"),Diameters=PileCapacity.ReadDiameters(Value("Diameters")),FixedHead=On("FixedHead")};
  Func<string,double,double> num=(k,dflt)=>{double v;return double.TryParse(Value(k),NumberStyles.Float,Ci,out v)?v:dflt;};
  inp.Length=num("Length",double.NaN);inp.CutOff=num("CutOff",0);inp.WaterTable=num("WaterTable",double.NaN);inp.HeadEccentricity=num("Eccentricity",0);
  inp.FsCompression=num("FsCompression",2.5);inp.FsTension=num("FsTension",3.0);inp.FsLateral=num("FsLateral",2.5);inp.Fc=num("Fc",28);inp.Fy=num("Fy",414);inp.SteelRatio=num("SteelRatio",1.0)/100.0;inp.ConcreteUnit=num("ConcreteUnit",24);inp.Fpc=num("Fpc",0);inp.Zone4=On("Zone4");
  inp.Layers=PileCapacity.ReadLayers(Value("Layers"),problems);
  if(inp.Diameters.Count==0)problems.Add("Enter at least one pile diameter.");if(double.IsNaN(inp.Length)||inp.Length<=0)problems.Add("Enter the pile length below the cut-off.");if(inp.Layers.Count==0)problems.Add("Enter the borehole layers.");
  else if(!double.IsNaN(inp.Length)&&inp.CutOff+inp.Length>inp.Layers.Last().Bottom+1e-6)problems.Add("The pile tip ("+PileCapacity.F(inp.CutOff+inp.Length)+" m) is below the last layer ("+PileCapacity.F(inp.Layers.Last().Bottom)+" m): extend the borehole layers.");
  if(inp.FsCompression<=0||inp.FsTension<=0||inp.FsLateral<=0)problems.Add("Factors of safety must be above zero.");return inp;}
 List<PileResult> latest=new List<PileResult>();
 internal List<PileResult> Results(){var p=new List<string>();var inp=Input(p);if(p.Count>0)throw new Exception(string.Join(" ",p));return PileCapacity.All(inp);}
 void Fill(List<PileResult> rs){var keep=new HashSet<string>(results.Rows.Cast<DataGridViewRow>().Where(r=>!Convert.ToBoolean(r.Cells[0].Value??true)).Select(r=>Convert.ToString(r.Cells[1].Value)));results.Rows.Clear();
  foreach(var r in rs){string d=PileCapacity.F(r.D);results.Rows.Add(!keep.Contains(d),d,r.Compression.ToString("0",Ci),r.Tension.ToString("0",Ci),r.Shear.ToString("0",Ci),r.Governing,r.TipLayer,r.Checks.Count==0?"OK":string.Join("; ",r.Checks));}}
 internal string CheckedTable(){var b=new StringBuilder("Pile Diameter (Ø)\tCompression Capacity (kN)\tTension Capacity (kN)\tShear Capacity (kN)\r\n");int n=0;
  foreach(DataGridViewRow r in results.Rows){if(!Convert.ToBoolean(r.Cells[0].Value??false))continue;n++;b.Append(r.Cells[1].Value).Append('\t').Append(r.Cells[2].Value).Append('\t').Append(r.Cells[3].Value).Append('\t').Append(r.Cells[4].Value).Append("\r\n");}return n==0?"":b.ToString();}
 protected override string BuildReport(){var p=new List<string>();var inp=Input(p);if(p.Count>0)return string.Join("\r\n",p);var b=new StringBuilder();foreach(var r in PileCapacity.All(inp))b.AppendLine(PileCapacity.F(r.D)+" mm: compression "+r.Compression+" kN, tension "+r.Tension+" kN, shear "+r.Shear+" kN");return b.ToString();}
 protected override CalculationDocument BuildDocument(){var problems=new List<string>();var inp=Input(problems);if(problems.Count>0){note.ForeColor=Color.Firebrick;note.Text=string.Join(" ",problems);throw new Exception(string.Join(" ",problems));}
  latest=PileCapacity.All(inp);Fill(latest);note.ForeColor=PowTheme.Teal;note.Text=latest.Count+" pile diameters, "+inp.Type.ToLowerInvariant()+", L = "+PileCapacity.F(inp.Length)+" m below the cut-off at "+PileCapacity.F(inp.CutOff)+" m. Allowable values rounded down to 5 kN; check the diameters to use and copy them into STAAD Advanced Foundation / RCDC.";
  Func<double,string> F=PileCapacity.F;var rep=new RichReport("Pile Capacity");
  rep.Heading("1  PILE CAPACITIES FOR STAAD ADVANCED FOUNDATION / RCDC").Paragraph("Allowable single-pile capacities, rounded down to 5 kN. Compression = min(Qult / FS, structural capacity); tension = Qs / FSt + effective pile weight; shear = lateral capacity Hu (Broms) / FS.")
   .Table(new[]{"Pile Diameter (Ø mm)","Compression (kN)","Tension (kN)","Shear (kN)","Governed by"},latest.Select(r=>new[]{F(r.D),r.Compression.ToString("0",Ci),r.Tension.ToString("0",Ci),r.Shear.ToString("0",Ci),r.Governing}),new float[]{18,18,18,18,28});
  rep.Heading("2  INPUT").KeyValues(new[]{new[]{"Pile type",inp.Type},new[]{"Pile length below the cut-off",F(inp.Length)+" m (tip at "+F(inp.CutOff+inp.Length)+" m)"},new[]{"Cut-off depth",F(inp.CutOff)+" m"},new[]{"Ground water",double.IsNaN(inp.WaterTable)?"none":F(inp.WaterTable)+" m"},new[]{"Factors of safety","compression "+F(inp.FsCompression)+", tension "+F(inp.FsTension)+", lateral "+F(inp.FsLateral)},new[]{"Pile material","fc' = "+F(inp.Fc)+" MPa, fy = "+F(inp.Fy)+" MPa, ρ = "+F(inp.SteelRatio*100)+" %, γc = "+F(inp.ConcreteUnit)+" kN/m³"},new[]{"Pile head",(inp.FixedHead?"fixed":"free")+", e = "+F(inp.HeadEccentricity)+" m"}});
  rep.Table(new[]{"Top (m)","Bottom (m)","Soil","SPT N","γ (kN/m³)","cu (kPa)","φ (°)"},inp.Layers.Select(l=>new[]{F(l.Top),F(l.Bottom),l.Name,F(l.N),F(l.Gamma),l.Clay?(double.IsNaN(l.Cu)?F(PileCapacity.CuOf(l))+" (6 N)":F(l.Cu)):"-",l.Clay?"-":(double.IsNaN(l.Phi)?"from N":F(l.Phi))}),new float[]{10,10,24,10,12,16,18});
  rep.Figure(330,RichReport.Raster((g,rc)=>PileFigures.Profile(g,rc,inp,9f)),"Figure 1 - Soil profile from the borehole layers, with the pile: cut-off, length L, tip depth and ground water.");
  rep.Heading("3  METHOD").Paragraph("Skin friction layer by layer. Clay: fs = α cu; bored α = 0.55 for cu / pa ≤ 1.5, 0.55 - 0.1 (cu / pa - 1.5) ≥ 0.45 above (FHWA-NHI-10-016 Eq. 13-7 / 13-8, after Reese & O'Neill 1999), no skin friction over the top 1.5 m of the shaft and the bottom 1 D above the base (FHWA-NHI-10-016 13.3.5.1); driven α by API RP 2A (α = 0.5 ψ^-0.5 for ψ ≤ 1, 0.5 ψ^-0.25 for ψ > 1, ψ = cu / σ'v, α ≤ 1.0); cu = 6 N when not given. Sand: bored β = 1.5 - 0.245 √z (0.25 to 1.2, × N/15 for N < 15), fs = β σ'v ≤ 200 kPa (Reese & O'Neill); driven fs = 2 N ≤ 100 kPa (Meyerhof 1976).").Paragraph("End bearing: clay qb = 9 cu (bored ≤ 3830 kPa); sand bored qb = 57.5 N ≤ 2900 kPa; sand driven qb = 40 N Lb/D ≤ 400 N kPa (Meyerhof 1976: Lb = embedment into the bearing layer, N = average from 10 D above to 4 D below the tip).").Paragraph("Structural capacity: allowable axial compressive strength of deep foundation members, NSCP 2015 Chapter 4 (ACI 318-14 Section 13.4, Table 13.4.1.1): uncased cast-in-place 0.30 fc' Ag + 0.4 fy As, precast nonprestressed 0.33 fc' Ag + 0.4 fy As, precast prestressed (0.33 fc' - 0.27 fpc) Ag.").Paragraph("NSCP 2015 Chapter 3 pile provisions (from UBC 1997 Chapter 18): uncased cast-in-place piles not longer than 30 D; Seismic Zone 4 minimum longitudinal steel 1 % (precast) and 0.5 % (cast-in-place, top half).").Paragraph("The NSCP accepts the allowable soil capacity from load tests or an approved static formula; the static methods below are those formulas.").Paragraph("Lateral: Broms (1964) for the soil at the pile head, short and long pile, with the yield moment My of the pile section. N is the field SPT N of the borehole log.");
  /* the pile length as a case: capacities for every length down the borehole (owner, 29 November 2026: "yung depth niya etc.") */
  {var lens=PileFigures.Lengths(inp);if(lens.Count>0){rep.Heading("4  ALLOWABLE COMPRESSION BY PILE LENGTH").Paragraph("Allowable compression Qa (kN, before rounding) for pile lengths below the cut-off in 1 m steps down the borehole; the design length is marked. Use it to choose the length for the capacity needed.");
    var rows=lens.Select(L=>new[]{F(L)+(Math.Abs(L-inp.Length)<1e-6?" (design)":""),F(inp.CutOff+L)}.Concat(inp.Diameters.Select(d=>PileCapacity.Single(PileFigures.WithLength(inp,L),d).Qa.ToString("0",Ci))).ToArray()).ToList();
    var head=new[]{"L (m)","Tip (m)"}.Concat(inp.Diameters.Select(d=>"Ø "+F(d))).ToArray();float w=76f/Math.Max(1,inp.Diameters.Count);rep.Table(head,rows,new[]{12f,12f}.Concat(inp.Diameters.Select(d=>w)).ToArray());
    rep.Figure(300,RichReport.Raster((g,rc)=>PileFigures.Curves(g,rc,inp,9f)),"Figure 2 - Allowable compression against the pile tip depth for every diameter.");}}
  /* calculation-sheet lines per diameter (owner, 1 December 2026: "lahat ayusin yung presentation ng calculation") */
  int k=5;foreach(var r in latest){rep.Heading(k+"  PILE Ø "+F(r.D)+" mm");
   rep.SubTitle(k+".1  Section").Calc("1","Area","A = π D² / 4",F(r.Area)+" m²").Calc("2","Perimeter","p = π D",F(r.Perimeter)+" m");
   {var rr=r;rep.Space(8).Figure(230,RichReport.Raster((g,rc)=>PileFigures.Friction(g,rc,rr,9f)),"Skin friction along the Ø "+F(r.D)+" mm pile and the end bearing at the tip.");}
   rep.SubTitle(k+".2  Skin friction by layer").Table(new[]{"Layer","From - to (m)","σ'v mid (kPa)","Basis","fs (kPa)","Qs (kN)"},r.Layers.Select(l=>new[]{l.Layer.Name,F(l.From)+" - "+F(l.To),F(l.SigmaV),l.Basis,F(l.Fs),F(l.Qs)}),new float[]{12,12,10,42,10,10});
   rep.Space(10).SubTitle(k+".3  Compression capacity");
   rep.Calc("1","Skin friction","Qs = Σ fs p Δz",F(r.Qs)+" kN").Calc("2","End bearing ("+r.TipLayer+")",r.BaseBasis+"\nQb = qb A = "+F(r.qb)+" × "+F(r.Area),F(r.Qb)+" kN")
    .Calc("3","Ultimate capacity","Qult = Qs + Qb",F(r.Qult)+" kN").Calc("4","Allowable (soil)","Qa = Qult / FS = "+F(r.Qult)+" / "+F(inp.FsCompression),F(r.QaSoil)+" kN")
    .Calc("5","Structural capacity (ACI 318-14 Table 13.4.1.1)","Pstr: "+r.StructuralBasis,F(r.QaStructural)+" kN").Calc("6","Compression capacity","Qc = min(Qa, Pstr), governed by "+r.Governing,r.Compression.ToString("0",Ci)+" kN",true);
   rep.Space(10).SubTitle(k+".4  Tension capacity").Calc("1","Tension capacity","Qt = Qs / FSt + W' = "+F(r.Qs)+" / "+F(inp.FsTension)+" + "+F(r.Weight),r.Tension.ToString("0",Ci)+" kN",true);
   rep.Space(10).SubTitle(k+".5  Lateral (shear) capacity").Calc("1","Lateral capacity",r.LateralBasis+"\nHa = Hu / FS = "+F(r.Hu)+" / "+F(inp.FsLateral),r.Shear.ToString("0",Ci)+" kN",true);
   rep.Paragraph("NSCP checks: "+(r.Checks.Count==0?"OK (length, minimum reinforcement)":string.Join("; ",r.Checks))+".",r.Checks.Count==0,r.Checks.Count>0);k++;}
  rep.Paragraph("The capacities are geotechnical estimates from the borehole log for design; confirm them with the geotechnical report and pile load tests where required.",true);
  return rep.Build();}
 protected override bool OptionalSavedInput(string key){return false;}
}
}
