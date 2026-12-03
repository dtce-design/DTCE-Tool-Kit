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
  NumberField(pile,"Length","Pile length below the cut-off (m); blank = set by the app from the borehole","");NumberField(pile,"CutOff","Cut-off depth below the ground (m)","0");
  NumberField(pile,"WaterTable","Ground water depth below the ground (m); blank = none","");
  Toggle(pile,"FixedHead","Pile head fixed in the pile cap (lateral capacity)",true);NumberField(pile,"Eccentricity","Lateral load height above the ground, e (m)","0");
  /* pile diameters as a check list, all checked by default (owner, 2 December 2026: "pile diameters check list na lang siguro default naka check lahat") */
  BuildDiameters(pile);
  /* the lengths drawn and named on the pile tab (owner: "interactive diagram kung anong lengths itong tinutukoy niya"): the input in focus is highlighted */
  var wide=pile.Tag as FlowLayoutPanel;if(wide!=null){sketch.Width=520;sketch.Height=560;wide.Controls.Add(sketch);}
  foreach(var k in new[]{"Length","CutOff","WaterTable","Eccentricity"}){Control c;if(Inputs.TryGetValue(k,out c)){string key=k;c.Enter+=(s0,e0)=>{sketch.Focus=key;sketch.Invalidate();};c.Leave+=(s0,e0)=>{sketch.Focus="";sketch.Invalidate();};c.TextChanged+=(s0,e0)=>sketch.Invalidate();}}
  /* borehole layers as a table (owner's screenshot: the text box was collapsed with the headers run together) */
  BuildLayers();sketch.Data=SketchInput;
  var factors=Section("Factors and pile material","Factors of safety on the ultimate capacities, and the pile section for the structural limit and the yield moment of the lateral (Broms) check.");
  NumberField(factors,"FsCompression","Factor of safety, compression","2.5");NumberField(factors,"FsTension","Factor of safety, tension (uplift)","3.0");NumberField(factors,"FsLateral","Factor of safety, lateral","2.5");
  NumberField(factors,"Fc","Concrete fc' (MPa)","28");NumberField(factors,"Fy","Reinforcement fy (MPa)","414");NumberField(factors,"SteelRatio","Longitudinal steel ratio ρ (%), at least the Zone 4 minimum","1.0");Choice(factors,"BarDia","Main bar diameter (mm), a larger one when they do not fit",new[]{"16","20","25","28","32"});Choice(factors,"SpiralDia","Spiral bar diameter (mm)",new[]{"10","12","16"});NumberField(factors,"PileCover","Clear cover to the spiral (mm)","75");NumberField(factors,"Fpc","Effective prestress fpc (MPa), prestressed piles","");Toggle(factors,"Zone4","Seismic Zone 4 (minimum pile reinforcement)",true);NumberField(factors,"ConcreteUnit","Concrete unit weight (kN/m³)","24");
  /* results: the STAAD / RCDC pile capacity table */
  var page=new TabPage("Pile capacities");results.Columns.Add(new DataGridViewCheckBoxColumn{Name="Use",HeaderText="Use",FillWeight=30});
  foreach(var h in new[]{"Pile Diameter (Ø mm)","Pile length (m)","Main bars","Spiral","Compression Capacity (kN)","Tension Capacity (kN)","Shear Capacity (kN)","Compression governed by","Tip layer","NSCP checks"})results.Columns.Add(h,h);
  for(int i=1;i<results.ColumnCount;i++)results.Columns[i].ReadOnly=true;GridAppearance.Apply(results);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};var copy=new Button{Text="Copy checked rows for STAAD / RCDC",AutoSize=true};copy.Click+=(s,e)=>{var t=CheckedTable();if(t!="")Clipboard.SetText(t);};bar.Controls.Add(copy);
  page.Controls.Add(results);page.Controls.Add(bar);page.Controls.Add(note);AddResultPage(page);
  note.Text="Calculate to get the allowable capacities. Check the diameters to use, then copy them into the Pile Capacity table of STAAD Advanced Foundation or RCDC.";}
 readonly PileSketch sketch=new PileSketch();
 readonly TextBox diaText=new TextBox{Visible=false,Text="300, 350, 400, 450, 500, 600, 700, 750, 800, 900, 1000, 1100, 1200, 1500"},layerText=new TextBox{Visible=false,Multiline=true,MaxLength=0};
 readonly CheckedListBox diaList=new CheckedListBox{Width=260,Height=230,CheckOnClick=true,MultiColumn=true,ColumnWidth=84,BorderStyle=BorderStyle.FixedSingle};
 readonly DataGridView layerGrid=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=true,AllowUserToDeleteRows=true,RowHeadersVisible=true,RowHeadersWidth=28,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 bool syncing;
 internal static readonly double[] StandardDiameters={300,350,400,450,500,600,700,750,800,900,1000,1100,1200,1500};
 void BuildDiameters(FlowLayoutPanel pile){Inputs.Add("Diameters",diaText);pile.Controls.Add(diaText);
  var box=new Panel{Width=420,Height=300,BackColor=Color.White,Margin=new Padding(0,4,0,6)};box.Controls.Add(new Label{Text="Pile diameters (mm) - checked ones are calculated",Left=0,Top=0,Width=410,Height=18,ForeColor=PowTheme.Ink});
  diaList.Left=0;diaList.Top=20;box.Controls.Add(diaList);
  /* the other diameter and the buttons stacked in their own column, sized by the theme (owner's screenshot, 3 December 2026: overlapping buttons) */
  var side=new FlowLayoutPanel{Left=262,Top=20,Width=158,Height=270,FlowDirection=FlowDirection.TopDown,WrapContents=false,BackColor=Color.White,Padding=Padding.Empty,Margin=Padding.Empty};
  var other=new TextBox{Width=140,Margin=new Padding(0,0,0,6)};var add=new Button{Text="Add",Width=140,Margin=new Padding(0,0,0,12)};var all=new Button{Text="Check all",Width=140,Margin=new Padding(0,0,0,6)};var none=new Button{Text="Clear all",Width=140,Margin=new Padding(0,0,0,6)};
  side.Controls.Add(new Label{Text="Other diameter (mm):",AutoSize=true,ForeColor=PowTheme.Ink,Margin=new Padding(0,0,0,4)});foreach(Control c in new Control[]{other,add,all,none})side.Controls.Add(c);box.Controls.Add(side);pile.Controls.Add(box);
  add.Click+=(s,e)=>{double d;if(!double.TryParse(other.Text,NumberStyles.Float,Ci,out d)||d<=0)return;if(!Items().Contains(d))InsertDiameter(d);diaList.SetItemChecked(diaList.Items.IndexOf(Label(d)),true);other.Clear();};
  all.Click+=(s,e)=>{for(int i=0;i<diaList.Items.Count;i++)diaList.SetItemChecked(i,true);};none.Click+=(s,e)=>{for(int i=0;i<diaList.Items.Count;i++)diaList.SetItemChecked(i,false);};
  foreach(var d in StandardDiameters)diaList.Items.Add(Label(d),true);
  diaList.ItemCheck+=(s,e)=>BeginInvoke((Action)(()=>{if(syncing)return;syncing=true;try{diaText.Text=string.Join(", ",Checked().Select(x=>x.ToString("0.##",Ci)));}finally{syncing=false;}}));
  /* a saved sheet (or an older one with typed diameters) checks its own diameters */
  diaText.TextChanged+=(s,e)=>{if(syncing)return;syncing=true;try{var want=PileCapacity.ReadDiameters(diaText.Text);foreach(var d in want)if(!Items().Contains(d))InsertDiameter(d);for(int i=0;i<diaList.Items.Count;i++)diaList.SetItemChecked(i,want.Contains(DiaOf(diaList.Items[i])));}finally{syncing=false;}};}
 static string Label(double d){return "Ø "+d.ToString("0.##",Ci);}static double DiaOf(object item){double d;return double.TryParse(Convert.ToString(item).Replace("Ø","").Trim(),NumberStyles.Float,Ci,out d)?d:0;}
 List<double> Items(){return diaList.Items.Cast<object>().Select(DiaOf).ToList();}List<double> Checked(){return diaList.CheckedItems.Cast<object>().Select(DiaOf).OrderBy(x=>x).ToList();}
 void InsertDiameter(double d){int i=0;while(i<diaList.Items.Count&&DiaOf(diaList.Items[i])<d)i++;diaList.Items.Insert(i,Label(d));}
 void BuildLayers(){var page=new TabPage("Borehole layers"){BackColor=Color.White};Inputs.Add("Layers",layerText);page.Controls.Add(layerText);
  var soilCol=new DataGridViewComboBoxColumn{HeaderText="Soil",Name="Soil",FlatStyle=FlatStyle.Flat,DisplayStyleForCurrentCellOnly=true};soilCol.Items.AddRange("Clay","Silty clay","Sandy clay","Silt","Clayey silt","Sandy silt","Sand","Silty sand","Clayey sand","Gravel","Sandy gravel");
  layerGrid.Columns.Add("Top","Top (m)");layerGrid.Columns.Add("Bottom","Bottom (m)");layerGrid.Columns.Add(soilCol);layerGrid.Columns.Add("N","SPT N");layerGrid.Columns.Add("Gamma","γ (kN/m³)");layerGrid.Columns.Add("Cu","cu (kPa)");layerGrid.Columns.Add("Phi","φ (°)");
  layerGrid.Columns[2].FillWeight=160;GridAppearance.Apply(layerGrid);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};var add=new Button{Text="Add layer",AutoSize=true};var del=new Button{Text="Delete selected layers",AutoSize=true};var paste=new Button{Text="Paste from Excel",AutoSize=true};
  add.Click+=(s,e)=>{layerGrid.EndEdit();double top=0;var last=layerGrid.Rows.Cast<DataGridViewRow>().LastOrDefault(r=>!r.IsNewRow);if(last!=null)double.TryParse(Convert.ToString(last.Cells[1].Value),NumberStyles.Float,Ci,out top);int i=layerGrid.Rows.Add();layerGrid.Rows[i].Cells[0].Value=top.ToString("0.##",Ci);layerGrid.CurrentCell=layerGrid.Rows[i].Cells[1];layerGrid.BeginEdit(true);};
  del.Click+=(s,e)=>{layerGrid.EndEdit();var rows=layerGrid.SelectedCells.Cast<DataGridViewCell>().Select(c=>c.OwningRow).Distinct().Where(r=>!r.IsNewRow).ToList();foreach(var r in rows)layerGrid.Rows.Remove(r);SaveLayers();};
  paste.Click+=(s,e)=>{var t=Clipboard.GetText();if(string.IsNullOrWhiteSpace(t))return;layerText.Text=t.Replace("\r","").Replace("\n","\r\n");};
  foreach(var b in new[]{add,del,paste})bar.Controls.Add(b);
  var note=new Label{Dock=DockStyle.Top,Height=46,Padding=new Padding(8),ForeColor=PowTheme.Ink,Text="One layer per row, from the top down (depths below the ground of the borehole). γ blank = 18 clay / 19 sand; cu blank = 6 N (clay); φ blank = from N (sand). The layers must follow each other and reach below the pile tip."};
  page.Controls.Add(layerGrid);page.Controls.Add(bar);page.Controls.Add(note);
  /* the page replaces a section page in the input tabs, after "Pile" */
  int at=Math.Min(1,Pages.TabPages.Count);Pages.TabPages.Insert(at,page);
  layerGrid.CellValueChanged+=(s,e)=>SaveLayers();layerGrid.RowsRemoved+=(s,e)=>SaveLayers();layerGrid.DataError+=(s,e)=>{e.ThrowException=false;};
  layerText.TextChanged+=(s,e)=>{if(!syncing)LoadLayers();sketch.Invalidate();};}
 void SaveLayers(){if(syncing)return;syncing=true;try{var b=new StringBuilder("Top\tBottom\tSoil\tN\tγ\tcu\tφ");foreach(DataGridViewRow r in layerGrid.Rows){if(r.IsNewRow)continue;var cells=Enumerable.Range(0,7).Select(i=>Convert.ToString(r.Cells[i].Value).Trim()).ToArray();if(cells.All(c=>c==""))continue;b.Append("\r\n").Append(string.Join("\t",cells));}layerText.Text=b.ToString();}finally{syncing=false;}sketch.Invalidate();}
 void LoadLayers(){syncing=true;try{layerGrid.Rows.Clear();var soil=(DataGridViewComboBoxColumn)layerGrid.Columns[2];foreach(var raw in layerText.Text.Replace("\r","").Split('\n')){var t=raw.Split(new[]{'\t',',',';'}).Select(x=>x.Trim()).ToArray();double v;if(t.Length<3||!double.TryParse(t[0],NumberStyles.Float,Ci,out v))continue;
   if(t[2]!=""&&!soil.Items.Contains(t[2]))soil.Items.Add(t[2]);layerGrid.Rows.Add(Enumerable.Range(0,7).Select(i=>(object)(i<t.Length?t[i]:"")).ToArray());}}finally{syncing=false;}}
 /* the capacities go to the Pile Cap Design sheet (link "pile-capacity") */
 internal static void Publish(PileInput inp,List<PileResult> rs){var v=new Dictionary<string,string>{{"n",rs.Count.ToString(Ci)},{"cutoff",inp.CutOff.ToString("R",Ci)},{"type",inp.Type}};
  for(int i=0;i<rs.Count;i++){var r=rs[i];v["d"+i]=r.D.ToString("R",Ci);v["l"+i]=r.Length.ToString("R",Ci);v["c"+i]=r.Compression.ToString("R",Ci);v["t"+i]=r.Tension.ToString("R",Ci);v["s"+i]=r.Shear.ToString("R",Ci);v["b"+i]=r.MainBars;v["sp"+i]=r.Spiral;}DesignLoadsLink.Set("pile-capacity",v);}
 internal static List<PileOption> Linked(out double cutoff,out string type){cutoff=double.NaN;type="";var l=new List<PileOption>();var v=DesignLoadsLink.Get("pile-capacity");if(v==null)return l;
  Func<string,double> n=k=>{string s;double d;return v.TryGetValue(k,out s)&&double.TryParse(s,NumberStyles.Float,Ci,out d)?d:double.NaN;};cutoff=n("cutoff");string t;if(v.TryGetValue("type",out t))type=t;
  int c=(int)(double.IsNaN(n("n"))?0:n("n"));for(int i=0;i<c;i++){string bb,ss;l.Add(new PileOption{D=n("d"+i),L=n("l"+i),Compression=n("c"+i),Tension=n("t"+i),Shear=n("s"+i),Bars=v.TryGetValue("b"+i,out bb)?bb:"",Spiral=v.TryGetValue("sp"+i,out ss)?ss:""});}return l;}
 internal PileInput SketchInput(){var problems=new List<string>();var inp=Input(problems);/* with the length found by the app, the sketch shows the longest of the last calculation */if(inp.AutoLength&&latest.Count>0)inp=PileFigures.WithLength(inp,latest.Max(x=>x.Length));return inp;}
 PileInput Input(List<string> problems){var inp=new PileInput{Type=Value("PileType"),Diameters=PileCapacity.ReadDiameters(Value("Diameters")),FixedHead=On("FixedHead")};
  Func<string,double,double> num=(k,dflt)=>{double v;return double.TryParse(Value(k),NumberStyles.Float,Ci,out v)?v:dflt;};
  inp.Length=num("Length",double.NaN);inp.CutOff=num("CutOff",0);inp.WaterTable=num("WaterTable",double.NaN);inp.HeadEccentricity=num("Eccentricity",0);
  inp.FsCompression=num("FsCompression",2.5);inp.FsTension=num("FsTension",3.0);inp.FsLateral=num("FsLateral",2.5);inp.Fc=num("Fc",28);inp.Fy=num("Fy",414);inp.SteelRatio=num("SteelRatio",1.0)/100.0;inp.BarDia=num("BarDia",20);inp.SpiralDia=num("SpiralDia",10);inp.Cover=num("PileCover",75);inp.ConcreteUnit=num("ConcreteUnit",24);inp.Fpc=num("Fpc",0);inp.Zone4=On("Zone4");
  inp.Layers=PileCapacity.ReadLayers(Value("Layers"),problems);
  if(inp.Diameters.Count==0)problems.Add("Enter at least one pile diameter.");if(inp.Layers.Count==0)problems.Add("Enter the borehole layers.");
  else if(!double.IsNaN(inp.Length)&&inp.CutOff+inp.Length>inp.Layers.Last().Bottom+1e-6)problems.Add("The pile tip ("+PileCapacity.F(inp.CutOff+inp.Length)+" m) is below the last layer ("+PileCapacity.F(inp.Layers.Last().Bottom)+" m): extend the borehole layers.");
  if(inp.FsCompression<=0||inp.FsTension<=0||inp.FsLateral<=0)problems.Add("Factors of safety must be above zero.");return inp;}
 List<PileResult> latest=new List<PileResult>();
 internal List<PileResult> Results(){var p=new List<string>();var inp=Input(p);if(p.Count>0)throw new Exception(string.Join(" ",p));return PileCapacity.All(inp);}
 void Fill(List<PileResult> rs){var keep=new HashSet<string>(results.Rows.Cast<DataGridViewRow>().Where(r=>!Convert.ToBoolean(r.Cells[0].Value??true)).Select(r=>Convert.ToString(r.Cells[1].Value)));results.Rows.Clear();
  foreach(var r in rs){string d=PileCapacity.F(r.D);results.Rows.Add(!keep.Contains(d),d,PileCapacity.F(r.Length),r.MainBars,r.Spiral,r.Compression.ToString("0",Ci),r.Tension.ToString("0",Ci),r.Shear.ToString("0",Ci),r.Governing,r.TipLayer,r.Checks.Count==0?"OK":string.Join("; ",r.Checks));}}
 internal string CheckedTable(){var b=new StringBuilder("Pile Diameter (Ø)\tCompression Capacity (kN)\tTension Capacity (kN)\tShear Capacity (kN)\r\n");int n=0;
  foreach(DataGridViewRow r in results.Rows){if(!Convert.ToBoolean(r.Cells[0].Value??false))continue;n++;b.Append(r.Cells[1].Value).Append('\t').Append(r.Cells[5].Value).Append('\t').Append(r.Cells[6].Value).Append('\t').Append(r.Cells[7].Value).Append("\r\n");}return n==0?"":b.ToString();}
 protected override string BuildReport(){var p=new List<string>();var inp=Input(p);if(p.Count>0)return string.Join("\r\n",p);var b=new StringBuilder();foreach(var r in PileCapacity.All(inp))b.AppendLine(PileCapacity.F(r.D)+" mm: compression "+r.Compression+" kN, tension "+r.Tension+" kN, shear "+r.Shear+" kN");return b.ToString();}
 protected override CalculationDocument BuildDocument(){var problems=new List<string>();var inp=Input(problems);if(problems.Count>0){note.ForeColor=Color.Firebrick;note.Text=string.Join(" ",problems);throw new Exception(string.Join(" ",problems));}
  latest=PileCapacity.All(inp);Fill(latest);Publish(inp,latest);note.ForeColor=PowTheme.Teal;note.Text=latest.Count+" pile diameters, "+inp.Type.ToLowerInvariant()+", "+(inp.AutoLength?"length set from the borehole (bearing layer)":"L = "+PileCapacity.F(inp.Length)+" m")+" below the cut-off at "+PileCapacity.F(inp.CutOff)+" m. Allowable values rounded down to 5 kN; check the diameters to use and copy them into STAAD Advanced Foundation / RCDC.";
  Func<double,string> F=PileCapacity.F;var rep=new RichReport("Pile Capacity");
  rep.Heading("1  PILE CAPACITIES FOR STAAD ADVANCED FOUNDATION / RCDC").Paragraph("Allowable single-pile capacities, rounded down to 5 kN. Compression = min(Qult / FS, structural capacity); tension = Qs / FSt + effective pile weight; shear = lateral capacity Hu (Broms) / FS.")
   .Table(new[]{"Pile Diameter (Ø mm)","Length L (m)","Main bars","Spiral","Compression (kN)","Tension (kN)","Shear (kN)","Governed by"},latest.Select(r=>new[]{F(r.D),F(r.Length),r.MainBars,r.Spiral,r.Compression.ToString("0",Ci),r.Tension.ToString("0",Ci),r.Shear.ToString("0",Ci),r.Governing}),new float[]{11,8,10,23,11,9,8,20});
  if(inp.AutoLength)rep.Paragraph("Pile length set from the borehole: the tip goes into the first competent bearing layer below the cut-off (SPT N ≥ 50, refusal; else N ≥ 30), embedded max(3 D, 1.5 m), rounded to 0.5 m; "+string.Join("; ",latest.Select(r=>"Ø "+F(r.D)+": "+r.LengthBasis))+".",true);
  rep.Heading("2  INPUT").KeyValues(new[]{new[]{"Pile type",inp.Type},new[]{"Pile length below the cut-off",inp.AutoLength?"set per diameter from the borehole (bearing layer, see section 1)":F(inp.Length)+" m (tip at "+F(inp.CutOff+inp.Length)+" m)"},new[]{"Cut-off depth",F(inp.CutOff)+" m"},new[]{"Ground water",double.IsNaN(inp.WaterTable)?"none":F(inp.WaterTable)+" m"},new[]{"Factors of safety","compression "+F(inp.FsCompression)+", tension "+F(inp.FsTension)+", lateral "+F(inp.FsLateral)},new[]{"Pile material","fc' = "+F(inp.Fc)+" MPa, fy = "+F(inp.Fy)+" MPa, ρ = "+F(inp.SteelRatio*100)+" %, γc = "+F(inp.ConcreteUnit)+" kN/m³"},new[]{"Pile head",(inp.FixedHead?"fixed":"free")+", e = "+F(inp.HeadEccentricity)+" m"}});
  rep.Table(new[]{"Top (m)","Bottom (m)","Soil","SPT N","γ (kN/m³)","cu (kPa)","φ (°)"},inp.Layers.Select(l=>new[]{F(l.Top),F(l.Bottom),l.Name,F(l.N),F(l.Gamma),l.Clay?(double.IsNaN(l.Cu)?F(PileCapacity.CuOf(l))+" (6 N)":F(l.Cu)):"-",l.Clay?"-":(double.IsNaN(l.Phi)?"from N":F(l.Phi))}),new float[]{10,10,24,10,12,16,18});
  var figInp=inp.AutoLength&&latest.Count>0?PileFigures.WithLength(inp,latest.Max(x=>x.Length)):inp;rep.Figure(330,RichReport.Raster((g,rc)=>PileFigures.Profile(g,rc,figInp,9f)),"Figure 1 - Soil profile from the borehole layers, with the pile: cut-off, length L, tip depth and ground water.");
  rep.Heading("3  METHOD").Paragraph("Skin friction layer by layer. Clay: fs = α cu; bored α = 0.55 for cu / pa ≤ 1.5, 0.55 - 0.1 (cu / pa - 1.5) ≥ 0.45 above (FHWA-NHI-10-016 Eq. 13-7 / 13-8, after Reese & O'Neill 1999), no skin friction over the top 1.5 m of the shaft and the bottom 1 D above the base (FHWA-NHI-10-016 13.3.5.1); driven α by API RP 2A (α = 0.5 ψ^-0.5 for ψ ≤ 1, 0.5 ψ^-0.25 for ψ > 1, ψ = cu / σ'v, α ≤ 1.0); cu = 6 N when not given. Sand: bored β = 1.5 - 0.245 √z (0.25 to 1.2, × N/15 for N < 15), fs = β σ'v ≤ 200 kPa (Reese & O'Neill); driven fs = 2 N ≤ 100 kPa (Meyerhof 1976).").Paragraph("End bearing: clay qb = 9 cu (bored ≤ 3830 kPa); sand bored qb = 57.5 N ≤ 2900 kPa; sand driven qb = 40 N Lb/D ≤ 400 N kPa (Meyerhof 1976: Lb = embedment into the bearing layer, N = average from 10 D above to 4 D below the tip).").Paragraph("Structural capacity: allowable axial compressive strength of deep foundation members, NSCP 2015 Chapter 4 (ACI 318-14 Section 13.4, Table 13.4.1.1): uncased cast-in-place 0.30 fc' Ag + 0.4 fy As, precast nonprestressed 0.33 fc' Ag + 0.4 fy As, precast prestressed (0.33 fc' - 0.27 fpc) Ag.").Paragraph("NSCP 2015 Chapter 3 pile provisions (from UBC 1997 Chapter 18): uncased cast-in-place piles not longer than 30 D; Seismic Zone 4 minimum longitudinal steel 1 % (precast) and 0.5 % (cast-in-place, top half).").Paragraph("The NSCP accepts the allowable soil capacity from load tests or an approved static formula; the static methods below are those formulas.").Paragraph("Lateral: Broms (1964) for the soil at the pile head, short and long pile, with the yield moment My of the pile section. N is the field SPT N of the borehole log.");
  /* the pile length as a case: capacities for every length down the borehole (owner, 29 November 2026: "yung depth niya etc.") */
  {var lens=PileFigures.Lengths(inp);if(lens.Count>0){rep.Heading("4  ALLOWABLE COMPRESSION BY PILE LENGTH").Paragraph("Allowable compression Qa (kN, before rounding) for pile lengths below the cut-off in 1 m steps down the borehole; the design length is marked. Use it to choose the length for the capacity needed.");
    var rows=lens.Select(L=>new[]{F(L)+(Math.Abs(L-inp.Length)<1e-6?" (design)":""),F(inp.CutOff+L)}.Concat(inp.Diameters.Select(d=>PileCapacity.Single(PileFigures.WithLength(inp,L),d).Qa.ToString("0",Ci))).ToArray()).ToList();
    var head=new[]{"L (m)","Tip (m)"}.Concat(inp.Diameters.Select(d=>"Ø "+F(d))).ToArray();float w=76f/Math.Max(1,inp.Diameters.Count);rep.Table(head,rows,new[]{12f,12f}.Concat(inp.Diameters.Select(d=>w)).ToArray());
    rep.Figure(300,RichReport.Raster((g,rc)=>PileFigures.Curves(g,rc,inp,9f)),"Figure 2 - Allowable compression against the pile tip depth for every diameter.");}}
  /* calculation-sheet lines per diameter (owner, 1 December 2026: "lahat ayusin yung presentation ng calculation") */
  int k=5;foreach(var r in latest){rep.Heading(k+"  PILE Ø "+F(r.D)+" mm, L = "+F(r.Length)+" m");
   rep.SubTitle(k+".1  Section").Calc("1","Area","A = π D² / 4",F(r.Area)+" m²").Calc("2","Perimeter","p = π D",F(r.Perimeter)+" m");
   {var rr=r;rep.Space(8).Figure(230,RichReport.Raster((g,rc)=>PileFigures.Friction(g,rc,rr,9f)),"Skin friction along the Ø "+F(r.D)+" mm pile and the end bearing at the tip.");}
   /* the reinforcement of the pile (owner, 2 December 2026: "isama mo na din yung design ng rebar niya") */
   if(r.Bars>0){var rr2=r;rep.SubTitle(k+".2  Reinforcement").Figure(190,RichReport.Raster((g,rc)=>PileFigures.Section(g,rc,rr2,inp,9f)),"Section of the Ø "+F(r.D)+" mm pile: "+r.MainBars+" main bars, Ø"+F(r.SpiralDia)+" spiral, clear cover "+F(inp.Cover)+" mm.")
    .Calc("","Longitudinal bars",r.RebarBasis,r.MainBars).Calc("","Spiral, volumetric ratio","ρs,req = 0.12 fc'/fyt = "+F(r.RhoSReq*100)+" %; ρs = 4 Asp / (Dc s) = "+F(r.RhoS*100)+" %","Ø"+F(r.SpiralDia)+" @ "+F(r.PitchTop))
    .Calc("","Spiral pitch",(inp.Zone4?"top 3 D = "+F(r.TopZone)+" m below the cap: s ≤ min(6 db, 150, D/4) and the ρs pitch; below: ":"")+"s ≤ min(16 db, 300 mm)",F(r.PitchTop)+" / "+F(r.PitchRest)+" mm",true);}
   rep.SubTitle(k+".3  Skin friction by layer").Table(new[]{"Layer","From - to (m)","σ'v mid (kPa)","Basis","fs (kPa)","Δz effective (m)","Qs = fs p Δz (kN)"},r.Layers.Select(l=>new[]{l.Layer.Name,F(l.From)+" - "+F(l.To),F(l.SigmaV),l.Basis,F(l.Fs),l.Effective>0&&l.Effective<l.To-l.From-1e-9?F(l.Effective)+" ("+F(l.EffFrom)+" - "+F(l.EffTo)+")":F(l.Effective),F(l.Qs)}),new float[]{11,11,9,35,8,13,13});
   rep.Space(10).SubTitle(k+".4  Compression capacity");
   rep.Calc("1","Skin friction","Qs = Σ fs p Δz = "+string.Join(" + ",r.Layers.Select(l=>F(l.Fs)+" × "+F(r.Perimeter)+" × "+F(l.Effective))),F(r.Qs)+" kN").Calc("2","End bearing ("+r.TipLayer+")",r.BaseBasis+"\nQb = qb A = "+F(r.qb)+" × "+F(r.Area),F(r.Qb)+" kN")
    .Calc("3","Ultimate capacity","Qult = Qs + Qb",F(r.Qult)+" kN").Calc("4","Allowable (soil)","Qa = Qult / FS = "+F(r.Qult)+" / "+F(inp.FsCompression),F(r.QaSoil)+" kN")
    .Calc("5","Structural capacity (ACI 318-14 Table 13.4.1.1)","Pstr: "+r.StructuralBasis,F(r.QaStructural)+" kN").Calc("6","Compression capacity","Qc = min(Qa, Pstr), governed by "+r.Governing,r.Compression.ToString("0",Ci)+" kN",true);
   rep.Space(10).SubTitle(k+".5  Tension capacity").Calc("1","Tension capacity","Qt = Qs / FSt + W' = "+F(r.Qs)+" / "+F(inp.FsTension)+" + "+F(r.Weight),r.Tension.ToString("0",Ci)+" kN",true);
   rep.Space(10).SubTitle(k+".6  Lateral (shear) capacity").Calc("1","Lateral capacity",r.LateralBasis+"\nHa = Hu / FS = "+F(r.Hu)+" / "+F(inp.FsLateral),r.Shear.ToString("0",Ci)+" kN",true);
   rep.Paragraph("NSCP checks: "+(r.Checks.Count==0?"OK (length, minimum reinforcement)":string.Join("; ",r.Checks))+".",r.Checks.Count==0,r.Checks.Count>0);k++;}
  rep.Paragraph("The capacities are geotechnical estimates from the borehole log for design; confirm them with the geotechnical report and pile load tests where required.",true);
  return rep.Build();}
 protected override bool OptionalSavedInput(string key){return false;}
}
}
