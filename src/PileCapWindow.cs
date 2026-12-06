using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.IO;using System.Linq;using System.Text;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Pile Cap Design sheet (owner, 2 December 2026): pick the STAAD support, the piles come from the Pile Capacity sheet, the app chooses the number of piles,
   the layout, the cap size and thickness and the bars, with drawings (plan, section, 3D, pile loads) on the screen and in the report. */
sealed class PileCapForm:DesignSheetForm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 readonly TextBox reactText=Hidden(),coordText=Hidden(),comboText=Hidden();readonly DataGridView supports=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly DataGridView piles=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly DataGridView checks=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label staadNote=new Label{Dock=DockStyle.Top,Height=48,Padding=new Padding(8),ForeColor=PowTheme.Ink},capNote=new Label{Dock=DockStyle.Top,Height=58,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink};
 readonly View3 view=new View3{Dock=DockStyle.Fill};PileCapResult last;PileCapInput lastInput;
 static TextBox Hidden(){return new TextBox{Visible=false,Multiline=true,MaxLength=0};}
 /* the drawing panel of the result page: Plan / Section / 3D / Pile loads; drag turns the 3D view */
 sealed class View3:Panel {public string Mode="3D";public double Yaw=35,Pitch=28;public PileCapInput Inp;public PileCapResult Res;Point down;bool drag;
  public View3(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;MouseDown+=(s,e)=>{down=e.Location;drag=true;};MouseUp+=(s,e)=>drag=false;MouseMove+=(s,e)=>{if(!drag||Mode!="3D")return;Yaw+=(e.X-down.X)*0.5;Pitch=Math.Max(5,Math.Min(80,Pitch+(e.Y-down.Y)*0.3));down=e.Location;Invalidate();};}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Res==null){using(var f=ReportPaperScope.MakeFont(10f))e.Graphics.DrawString("Calculate to see the pile cap.",f,Brushes.Gray,20,20);return;}var r=new RectangleF(10,10,Width-20,Height-20);
   if(Mode=="Plan")PileCapFigures.Plan(e.Graphics,r,Inp,Res,9f);else if(Mode=="Section")PileCapFigures.Section(e.Graphics,r,Inp,Res,9f);else if(Mode=="Pile loads")PileCapFigures.Loads(e.Graphics,r,Inp,Res,9f);else PileCapFigures.Iso(e.Graphics,r,Inp,Res,Yaw,Pitch,9f);
   if(Mode=="3D")using(var f=ReportPaperScope.MakeFont(8.5f))e.Graphics.DrawString("Drag to turn the 3D view.",f,Brushes.Gray,10,Height-22);}}
 public PileCapForm():base("Pile Cap Design - piles from Pile Capacity, loads from the STAAD support reactions (NSCP 2015)","Pile-Cap"){
  /* support tab */
  var sp=new TabPage("STAAD support"){BackColor=Color.White};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(6)};
  Action<string,Action> btn=(t,a)=>{var b=new Button{Text=t,AutoSize=true};b.Click+=(s,e)=>{try{a();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Pile Cap Design");}};bar.Controls.Add(b);};
  btn("Open STAAD files (.std and / or .ANL)…",OpenStaad);btn(OpenStaadLink.Command,FromStaad);btn("Paste Support Reactions table",()=>{if(!Clipboard.ContainsText())throw new Exception("Copy the STAAD Support Reactions table first.");LoadTable(Clipboard.GetText());});
  foreach(var h in new[]{"Node","X (m)","Y (m)","Z (m)","Service combinations","Factored combinations","Max P service (kN)","Max P factored (kN)"})supports.Columns.Add(h,h);GridAppearance.Apply(supports);
  staadNote.Text="Open the STAAD .ANL (SUPPORT REACTIONS of the load combinations) and the .std, then click the support to design. Service combinations (dead load 1.0 / 0.6) give the pile loads, factored ones the cap design.";
  sp.Controls.Add(supports);sp.Controls.Add(staadNote);sp.Controls.Add(bar);foreach(var t in new[]{reactText,coordText,comboText})sp.Controls.Add(t);
  supports.SelectionChanged+=(s,e)=>{if(Restoring||supports.CurrentRow==null)return;Inputs["Node"].Text=Convert.ToString(supports.CurrentRow.Cells[0].Value);};
  TabOrder.Insert(Pages,0,sp);
  var cap=Section("Column and cap","The node to design, the column on it (from the .std when found), materials and bars. The number of piles, the layout, the cap size and thickness are set by the app.");
  NumberField(cap,"Node","STAAD support node","");NumberField(cap,"ColumnX","Column size along X (mm)","");NumberField(cap,"ColumnZ","Column size along Z (mm)","");
  Choice(cap,"PileDia","Pile diameter",new[]{"Automatic (most economical)"});NumberField(cap,"OffsetX","Eccentric cap: column centre from the cap centre along X (mm), 0 = concentric","0");NumberField(cap,"OffsetZ","Eccentric cap: column centre from the cap centre along Z (mm)","0");Toggle(cap,"ZUp","STAAD model with Z up (SET Z UP)",false);
  NumberField(cap,"Fc","Concrete fc' (MPa)","28");NumberField(cap,"Fy","Reinforcement fy (MPa)","420");Choice(cap,"Bar","Bottom bar diameter (mm)",new[]{"16","20","25","28","32"});Choice(cap,"TopBar","Top and side bar diameter (mm)",new[]{"12","16","20","25"});
  NumberField(cap,"Cover","Clear cover above the pile heads (mm)","75");NumberField(cap,"Embed","Pile embedment into the cap (mm)","75");NumberField(cap,"GammaSoil","Soil unit weight over the cap (kN/m³)","18");
  NumberField(cap,"CostPile","Unit cost, pile concrete in place (per m³), optional","");NumberField(cap,"CostCap","Unit cost, cap concrete in place (per m³), optional","");NumberField(cap,"CostSteel","Unit cost, reinforcing steel (per kg), optional","");
  Inputs.Add("Reactions",reactText);Inputs.Add("Coords",coordText);Inputs.Add("Combos",comboText);((ComboBox)Inputs["Bar"]).SelectedItem="20";((ComboBox)Inputs["TopBar"]).SelectedItem="16";
  /* piles from Pile Capacity */
  var pp=new TabPage("Piles (from Pile Capacity)"){BackColor=Color.White};foreach(var h in new[]{"Pile Ø (mm)","Length L (m)","Main bars","Spiral","Compression (kN)","Tension (kN)","Shear (kN)"})piles.Columns.Add(h,h);GridAppearance.Apply(piles);
  var pbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(6)};var refresh=new Button{Text="Refresh from Pile Capacity",AutoSize=true};refresh.Click+=(s,e)=>FillPiles();pbar.Controls.Add(refresh);
  pp.Controls.Add(piles);pp.Controls.Add(new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(8),Text="The pile diameters, lengths and allowable capacities of the Pile Capacity sheet (calculate it first). They are read again on every calculation.",ForeColor=PowTheme.Ink});pp.Controls.Add(pbar);
  TabOrder.Insert(Pages,Pages.TabPages.Count-1,pp);
  /* result: drawing + checks */
  var rp=new TabPage("Pile cap");var vbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};foreach(var m in new[]{"3D","Plan","Section","Pile loads"}){var b=new Button{Text=m,AutoSize=true};string mm=m;b.Click+=(s,e)=>{view.Mode=mm;view.Invalidate();};vbar.Controls.Add(b);}
  var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Vertical,SplitterDistance=640};split.Panel1.Controls.Add(view);split.Panel1.Controls.Add(vbar);
  foreach(var h in new[]{"Check","Basis","Demand","Capacity","Ratio","Result"})checks.Columns.Add(h,h);checks.Columns[0].FillWeight=220;GridAppearance.Apply(checks);split.Panel2.Controls.Add(checks);split.Panel2.Controls.Add(capNote);
  rp.Controls.Add(split);AddResultPage(rp);capNote.Text="Calculate to design the pile cap of the chosen support.";
  coordText.TextChanged+=(s,e)=>{if(!Restoring)FillSupports();};FillPiles();}
 protected override void AfterRestore(){FillSupports();FillPiles();}
 void FillPiles(){double cut;string type;var l=PileCapacityForm.Linked(out cut,out type);piles.Rows.Clear();foreach(var p in l)piles.Rows.Add(PileCap.F(p.D),PileCap.F(p.L),p.Bars,p.Spiral,PileCap.F(p.Compression),PileCap.F(p.Tension),PileCap.F(p.Shear));
  var c=(ComboBox)Inputs["PileDia"];string was=c.Text;c.Items.Clear();c.Items.Add("Automatic (most economical)");foreach(var p in l)c.Items.Add("Ø "+PileCap.F(p.D)+" mm");c.SelectedItem=c.Items.Contains(was)?was:c.Items[0];}
 /* STAAD files: the .std gives the coordinates, supports, column sizes and the combination factors; the .ANL the support reactions (and its input echo the rest) */
 void OpenStaad(){using(var d=new OpenFileDialog{Filter="STAAD input / output (*.std;*.anl)|*.std;*.anl|All files (*.*)|*.*",Multiselect=true,Title="Open the STAAD .std and .ANL"}){if(d.ShowDialog(this)!=DialogResult.OK)return;
   Cursor=Cursors.WaitCursor;try{foreach(var f in d.FileNames.OrderBy(x=>Path.GetExtension(x).ToLowerInvariant()==".std"?0:1))ReadStaad(File.ReadAllText(f),Path.GetExtension(f).ToLowerInvariant()==".std");}finally{Cursor=Cursors.Default;}}}
 /* the model open in STAAD.Pro (OpenSTAAD, owner 5 December 2026): the saved .std and .ANL; a support node selected in STAAD is the node to design */
 internal void FromStaad(){var live=OpenStaadLink.Fetch(this,"Pile Cap Design");if(live==null)return;string note="";
  Cursor=Cursors.WaitCursor;try{ReadStaad(live.StdText,true);if(live.HasAnl)try{ReadStaad(live.AnlText,false);}catch(Exception ex){note=ex.Message;}}finally{Cursor=Cursors.Default;}
  if(live.Nodes.Length>0){var ids=new HashSet<string>(live.Nodes.Select(n=>n.ToString(Ci)));DataGridViewRow hit=null;foreach(DataGridViewRow r in supports.Rows)if(ids.Contains(Convert.ToString(r.Cells[0].Value))){hit=r;break;}
   if(hit!=null){supports.ClearSelection();hit.Selected=true;supports.CurrentCell=hit.Cells[0];Inputs["Node"].Text=Convert.ToString(hit.Cells[0].Value);if(live.Nodes.Length>1)note=(note==""?"":note+"\n")+"Several nodes are selected in STAAD: node "+Inputs["Node"].Text+" is designed.";}
   else note=(note==""?"":note+"\n")+"The node selected in STAAD is not a support: choose the support node in the list.";}
  OpenStaadLink.Tell(this,"Pile Cap Design",live,note);}
 internal void ReadStaad(string text,bool std){HashSet<string> dead;Dictionary<string,string> titles;var combos=PileCap.Combinations(text,out dead,out titles);
  if(combos.Count>0||titles.Count>0){var b=new StringBuilder();foreach(var t in titles){bool isC=combos.ContainsKey(t.Key);b.Append(t.Key).Append('\t').Append(isC?(PileCap.IsFactored(t.Key,combos,dead)?"F":"S"):"P").Append('\t').Append(t.Value.Replace('\t',' ')).Append("\r\n");}comboText.Text=b.ToString();}
  var m=RedundancyFactor.ReadModel(text);if(m.Joints.Count>0){var sup=Supports(text);var b=new StringBuilder();var secs=new Dictionary<int,double[]>();try{BeamOffsets.ReadSections(text,m,secs,new Dictionary<int,double>());}catch(Exception){}
   foreach(var j in m.Joints.Values.Where(j=>sup.Count==0||sup.Contains(j.No))){/* the column on the joint: a vertical member */var col=m.Members.Values.FirstOrDefault(x=>(x.A==j.No||x.B==j.No)&&IsVertical(m,x));double cx=double.NaN,cz=double.NaN;double[] sz;if(col!=null&&secs.TryGetValue(col.No,out sz)){cx=sz[0]*m.ToMetre*1000;cz=sz[1]*m.ToMetre*1000;}
    b.Append(j.No).Append('\t').Append(j.X*m.ToMetre).Append('\t').Append(j.Y*m.ToMetre).Append('\t').Append(j.Z*m.ToMetre).Append('\t').Append(double.IsNaN(cx)?"":cx.ToString("0",Ci)).Append('\t').Append(double.IsNaN(cz)?"":cz.ToString("0",Ci)).Append("\r\n");}
   if(m.ZUp)((CheckBox)Inputs["ZUp"]).Checked=true;if(sup.Count>0||!std)coordText.Text=b.ToString();}
  if(!std){var rx=PileCap.AnlReactions(text);if(rx.Count==0)throw new Exception("No SUPPORT REACTIONS in this output. Add PRINT SUPPORT REACTION for the load combinations in STAAD and run it again.");SetReactions(rx);}
  FillSupports();}
 static bool IsVertical(StaadModel m,StaadMember x){StaadJoint a,b;if(!m.Joints.TryGetValue(x.A,out a)||!m.Joints.TryGetValue(x.B,out b))return false;double dh=Math.Abs(m.H(b)-m.H(a)),dl=Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2)+Math.Pow(b.Z-a.Z,2));return dl>0&&dh/dl>0.99;}
 /* SUPPORTS block: "1 TO 5 7 FIXED" */
 static HashSet<int> Supports(string text){var s=new HashSet<int>();bool inB=false;foreach(var raw in text.Replace("\r","").Split('\n')){string l=System.Text.RegularExpressions.Regex.Replace(raw.Trim(),@"^\d+\.\s+","").ToUpperInvariant();
   if(l.StartsWith("SUPPORT")&&!l.StartsWith("SUPPORT REACTION")){inB=true;continue;}if(!inB)continue;if(!System.Text.RegularExpressions.Regex.IsMatch(l,@"^\d")){if(l!="")inB=false;continue;}
   var body=System.Text.RegularExpressions.Regex.Replace(l,@"\b(FIXED|PINNED|BUT|FX|FY|FZ|MX|MY|MZ|ENFORCED|KFX|KFY|KFZ|KMX|KMY|KMZ).*$","");var t=body.Split(new[]{' ',';'},StringSplitOptions.RemoveEmptyEntries);
   for(int i=0;i<t.Length;i++){int a,b;if(t[i]=="TO"&&i>0&&i+1<t.Length&&int.TryParse(t[i-1],out a)&&int.TryParse(t[i+1],out b)){for(int k=a+1;k<b&&s.Count<100000;k++)s.Add(k);continue;}if(int.TryParse(t[i],out a))s.Add(a);}}
  return s;}
 void LoadTable(string text){string unit;var rx=TrussSupport.Reactions(text,out unit);SetReactions(rx);if(coordText.Text.Trim()==""){var b=new StringBuilder();foreach(var n in rx.Select(r=>r.Node.Split(' ')[0]).Distinct())b.Append(n).Append("\t\t\t\t\t\r\n");coordText.Text=b.ToString();}FillSupports();}
 void SetReactions(List<SupportReaction> rx){var b=new StringBuilder();foreach(var r in rx)b.Append(r.Node.Split(' ')[0]).Append('\t').Append(System.Text.RegularExpressions.Regex.Match(r.Case,@"^\d+").Value).Append('\t').Append(string.Join("\t",new[]{r.Fx,r.Fy,r.Fz,r.Mx,r.My,r.Mz}.Select(v=>v.ToString("R",Ci)))).Append("\r\n");reactText.Text=b.ToString();}
 Dictionary<string,string[]> Combos(){var d=new Dictionary<string,string[]>();foreach(var l in comboText.Text.Replace("\r","").Split('\n')){var t=l.Split('\t');if(t.Length>=2&&t[0]!="")d[t[0]]=t;}return d;}
 List<SupportReaction> Reactions(){var l=new List<SupportReaction>();foreach(var line in reactText.Text.Replace("\r","").Split('\n')){var t=line.Split('\t');if(t.Length<8)continue;Func<int,double> n=i=>{double v;return double.TryParse(t[i],NumberStyles.Float,Ci,out v)?v:0;};l.Add(new SupportReaction{Node=t[0],Case=t[1],Fx=n(2),Fy=n(3),Fz=n(4),Mx=n(5),My=n(6),Mz=n(7)});}return l;}
 /* factored or service: from the .std combination factors; without them, the app's numbering (1000 / 3000 strength) */
 bool? Kind(string lc,Dictionary<string,string[]> combos){string[] c;if(combos.TryGetValue(lc,out c))return c[1]=="F"?true:c[1]=="S"?(bool?)false:null;int n;if(!int.TryParse(lc,out n))return null;
  if(n>=1000&&n<2000||n>=3000&&n<4000)return true;if(n>=2000&&n<3000||n>=4000&&n<6000)return false;return null;}
 internal List<CapLoad> LoadsOf(string node){var combos=Combos();var list=new List<CapLoad>();bool z=On("ZUp");foreach(var r in Reactions().Where(x=>x.Node==node)){var k=Kind(r.Case,combos);if(k==null)continue;string[] c;string title=combos.TryGetValue(r.Case,out c)&&c.Length>2?c[2]:"";list.Add(PileCap.Load(r,z,k.Value,title));}return list;}
 void FillSupports(){supports.Rows.Clear();var rx=Reactions();var nodes=coordText.Text.Replace("\r","").Split('\n').Select(l=>l.Split('\t')).Where(t=>t.Length>=1&&t[0]!="").ToList();
  foreach(var t in nodes){var loads=LoadsOf(t[0]);if(loads.Count==0&&rx.Count>0)continue;Func<int,string> cell=i=>t.Length>i&&t[i]!=""?double.Parse(t[i],Ci).ToString("0.###",Ci):"";
   supports.Rows.Add(t[0],cell(1),cell(2),cell(3),loads.Count(l=>!l.Factored),loads.Count(l=>l.Factored),loads.Where(l=>!l.Factored).Select(l=>l.P).DefaultIfEmpty(double.NaN).Max().ToString("0",Ci),loads.Where(l=>l.Factored).Select(l=>l.P).DefaultIfEmpty(double.NaN).Max().ToString("0",Ci));}
  staadNote.Text=supports.Rows.Count==0?"Open the STAAD .ANL (SUPPORT REACTIONS of the load combinations) and the .std, then click the support to design.":supports.Rows.Count+" supports with reactions; click one (the node is set on the Column and cap tab), then Calculate.";
  /* column size of the chosen node from the .std */}
 internal PileCapInput Input(){var inp=new PileCapInput{Node=Value("Node").Trim()};Func<string,double,double> num=(k,dflt)=>{double v;return double.TryParse(Value(k),NumberStyles.Float,Ci,out v)?v:dflt;};
  if(inp.Node=="")throw new Exception("Choose the STAAD support node (STAAD support tab).");
  var row=coordText.Text.Replace("\r","").Split('\n').Select(l=>l.Split('\t')).FirstOrDefault(t=>t[0]==inp.Node);double cx=double.NaN,cz=double.NaN;if(row!=null&&row.Length>5){double.TryParse(row[4],NumberStyles.Float,Ci,out cx);double.TryParse(row[5],NumberStyles.Float,Ci,out cz);}
  inp.ColumnX=num("ColumnX",double.IsNaN(cx)||cx<=0?double.NaN:cx);inp.ColumnZ=num("ColumnZ",double.IsNaN(cz)||cz<=0?double.NaN:cz);if(double.IsNaN(inp.ColumnX)||double.IsNaN(inp.ColumnZ))throw new Exception("Enter the column size of node "+inp.Node+" (not found in the .std).");
  inp.Fc=num("Fc",28);inp.Fy=num("Fy",420);inp.Bar=num("Bar",20);inp.Cover=num("Cover",75);inp.Embed=num("Embed",75);inp.GammaSoil=num("GammaSoil",18);inp.OffsetX=num("OffsetX",0);inp.OffsetZ=num("OffsetZ",0);inp.TopBar=num("TopBar",16);inp.SideBar=inp.TopBar;inp.CostPile=num("CostPile",0);inp.CostCap=num("CostCap",0);inp.CostSteel=num("CostSteel",0);
  double cut;string type;inp.Piles=PileCapacityForm.Linked(out cut,out type);if(!double.IsNaN(cut))inp.CutOff=cut;var pd=Value("PileDia");inp.Diameter=pd.StartsWith("Ø")?Rcdc.Num(pd):0;
  inp.Loads=LoadsOf(inp.Node);if(inp.Loads.Count==0)throw new Exception("No load combination reactions for node "+inp.Node+".");return inp;}
 protected override string BuildReport(){var inp=Input();var r=PileCap.Design(inp);return r.N+" piles Ø"+PileCap.F(r.Pile.D)+", cap "+PileCap.F(r.Lx)+" x "+PileCap.F(r.Lz)+" x "+PileCap.F(r.H)+" m";}
 protected override CalculationDocument BuildDocument(){var inp=Input();var r=PileCap.Design(inp);last=r;lastInput=inp;view.Inp=inp;view.Res=r;view.Invalidate();
  checks.Rows.Clear();foreach(var c in r.Checks){int i=checks.Rows.Add(c.Name,c.Clause,c.Demand,c.Capacity,PileCap.F(c.Ratio,"0.000"),c.Result);if(c.Result!="OK")checks.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  capNote.ForeColor=r.Ok?PowTheme.Teal:Color.Firebrick;capNote.Text="Node "+inp.Node+": "+r.N+" piles Ø"+PileCap.F(r.Pile.D)+" mm, L = "+PileCap.F(r.Pile.L,"0.0")+" m; cap "+PileCap.F(r.Lx*1000,"0")+" × "+PileCap.F(r.Lz*1000,"0")+" × "+PileCap.F(r.H*1000,"0")+" mm; bottom bars "+r.BarsX+"-Ø"+PileCap.F(inp.Bar)+" along X, "+r.BarsZ+"-Ø"+PileCap.F(inp.Bar)+" along Z."+(r.Notes.Count>0?" "+string.Join(" ",r.Notes):"");
  return PileCapReport.Build(inp,r).Build();}
}
}
