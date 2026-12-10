using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.IO;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Structural Report main tab Foundations (RCDC) (owner, 2 December 2026: "isama din ito sa foundation RCDC"): the RCDC "FOOTING DESIGN SUMMARY",
   "FOOTING DESIGN CALCULATIONS" and "PRESSURE CHECK FOR ALL LOAD COMBINATIONS" HTML are read into one footing each and set out as one illustrated
   report (summary of checks, plan and section to scale, soil pressure of every combination, RCDC's calculation as a calculation sheet). Values are
   RCDC's. */
sealed class RcdcStatement {public string H1="",H2="",Label="",Op="=",Value="",Final="";}
sealed class FootingPressure {public string Column="",Lc="",Analysis="";public double P,Mx,My,Max,Min,Increase,Allow,Loss;public double Ratio{get{return Allow>0?Max/Allow:double.NaN;}}}
sealed class RcdcFooting {
 public string Mark="",Columns="",ColumnSize="",Analysis="",Type="";public double L=double.NaN,B=double.NaN,D=double.NaN,Fc=double.NaN,Fy=double.NaN,Cover=double.NaN,Cx=double.NaN,Cy=double.NaN;
 public readonly List<KeyValuePair<string,string>> Data=new List<KeyValuePair<string,string>>();public readonly List<string[]> Steps=new List<string[]>();public readonly List<RcdcStatement> Statements=new List<RcdcStatement>();
 public readonly Dictionary<string,string> Bars=new Dictionary<string,string>();public readonly List<FootingPressure> Pressures=new List<FootingPressure>();
 public string Value(string key){var kv=Data.FirstOrDefault(x=>x.Key.StartsWith(key,StringComparison.OrdinalIgnoreCase));return kv.Value??"";}
 static string Norm(string s){return Regex.Replace((s??"").Replace("Φ","").Replace("φ","").Replace("?",""),@"\s+"," ").Trim();}
 /* the final value of the last "=" statement under the given part / sub part whose label starts with the given text */
 public RcdcStatement Find(string h1,string h2,string label){return Statements.LastOrDefault(s=>s.Op=="="&&(h1==null||s.H1.IndexOf(h1,StringComparison.OrdinalIgnoreCase)>=0)&&(h2==null||s.H2.IndexOf(h2,StringComparison.OrdinalIgnoreCase)>=0)&&Norm(s.Label).StartsWith(label,StringComparison.OrdinalIgnoreCase));}
 public double Exact(string h1,string h2,string label){var s=Statements.LastOrDefault(x=>x.Op=="="&&(h1==null||x.H1.IndexOf(h1,StringComparison.OrdinalIgnoreCase)>=0)&&(h2==null||x.H2.IndexOf(h2,StringComparison.OrdinalIgnoreCase)>=0)&&Norm(x.Label).Equals(label,StringComparison.OrdinalIgnoreCase));return s==null?double.NaN:Rcdc.Num(s.Final);}
 public double Num(string h1,string h2,string label){var s=Find(h1,h2,label);return s==null?double.NaN:Rcdc.Num(s.Final);}
}
sealed class FootingProject {
 public readonly List<RcdcFile> Files=new List<RcdcFile>();public readonly List<RcdcFooting> Footings=new List<RcdcFooting>();
 public readonly Dictionary<string,string> Header=new Dictionary<string,string>();public readonly List<string[]> CodeRefs=new List<string[]>(),Combos=new List<string[]>();
 public bool Empty{get{return Footings.Count==0;}}
 public RcdcFooting Get(string mark){var f=Footings.FirstOrDefault(x=>x.Mark.Equals(mark,StringComparison.OrdinalIgnoreCase));if(f==null){f=new RcdcFooting{Mark=mark};Footings.Add(f);}return f;}
}
/* RCDC calculation rows as statements: "label = value unit", several in one row, a row starting with "=" continues the statement above */
static class RcdcSheet {
 static bool Op(string c){return c=="="||c==":"||c=="<"||c==">"||c=="<="||c==">=";}
 internal static List<RcdcStatement> Split(string[] r){var f=r.Select(c=>(c??"").Trim()).Where(c=>c!="").ToList();var ops=new List<int>();for(int i=0;i<f.Count;i++)if(Op(f[i]))ops.Add(i);var list=new List<RcdcStatement>();
  for(int k=0;k<ops.Count;k++){int o=ops[k];int start=k==0?0:ops[k-1]+1;
   /* the label is the token just before the op, unless it is the only token after the previous op (then it is that statement's value) */
   string label="";if(o-1>=start&&!(k>0&&o-1==start))label=string.Join(" ",f.Skip(start==0?0:o-1).Take(start==0?o:1));if(k>0&&o-1==start)label="";
   int end=k+1<ops.Count?(ops[k+1]-1==o+1?ops[k+1]:ops[k+1]-1):f.Count;var val=string.Join(" ",f.Skip(o+1).Take(Math.Max(0,end-o-1)));
   list.Add(new RcdcStatement{Label=label,Op=f[o],Value=val,Final=val});}
  return list;}
 /* the steps as a calculation sheet: parts lettered (A.), sub parts A.1, statements two to a row, grids as tables */
 internal static void Render(RichReport rep,List<string[]> steps,Func<string,int> level){var kv=new List<string[]>();string[] half=null;int h1=0,h2=0;var grid=new List<string[]>();
  Action flushKv=()=>{if(kv.Count>0)rep.Sheet(kv.ToList(),new float[]{30,20,30,20});kv.Clear();half=null;};
  Action flushGrid=()=>{if(grid.Count>1){int n=grid.Max(x=>x.Length);rep.Table(grid[0].Concat(Enumerable.Repeat("",n)).Take(n).ToArray(),grid.Skip(1).Select(x=>x.Concat(Enumerable.Repeat("",n)).Take(n).ToArray()),Enumerable.Range(0,n).Select(i=>i==0?2.4f:1f).ToArray());}
   else if(grid.Count==1)kv.Add(new[]{"\t"+string.Join("  ",grid[0].Where(c=>c!=""))});grid.Clear();};
  foreach(var r in steps){var f=r.Where(c=>c!="").ToList();if(f.Count==0)continue;var st=Split(r);
   if(st.Count==0&&f.Count==1){flushGrid();int lv=level(f[0]);string t=f[0].TrimEnd(':').Trim();
    if(lv==1){kv.Add(new[]{"\u0001"+(char)('A'+Math.Min(25,h1++))+".  "+t});h2=0;half=null;}else if(lv==2&&h1>0){kv.Add(new[]{"\u0002"+(char)('A'+h1-1)+"."+(++h2)+"  "+t});half=null;}else kv.Add(new[]{"\t"+t});continue;}
   if(st.Count>0){flushGrid();foreach(var s in st){string val=(s.Op!="="&&s.Op!=":"?s.Op+" ":"")+s.Value;
     if(s.Label==""){kv.Add(new[]{"\t   "+s.Op+" "+s.Value});half=null;continue;}
     if(s.Label.Length>34||val.Length>30){kv.Add(new[]{"\t"+s.Label+" "+s.Op+" "+s.Value});half=null;continue;}
     if(half!=null){half[2]=s.Label;half[3]=val;half=null;}else{half=new[]{s.Label,val,"",""};kv.Add(half);}}continue;}
   if(grid.Count==0)flushKv();grid.Add(r.Select(c=>c??"").ToArray());}
  flushGrid();flushKv();}
}
static class RcdcFootings {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal static bool IsFooting(string html){return html!=null&&(html.IndexOf("FOOTING DESIGN",StringComparison.OrdinalIgnoreCase)>=0||html.IndexOf("PRESSURE CHECK FOR ALL LOAD COMBINATIONS",StringComparison.OrdinalIgnoreCase)>=0);}
 internal static void Read(FootingProject p,string path){var html=File.ReadAllText(path);string t=Parse(p,html);p.Files.Add(new RcdcFile{Path=path,Name=Path.GetFileName(path),Title=t,Size=new FileInfo(path).Length});}
 static double Grade(string s){var m=Regex.Match(s??"",@"\d+(\.\d+)?");return m.Success?double.Parse(m.Value,Ci):double.NaN;}
 static void Finish(RcdcFooting f){f.Fc=Grade(f.Value("Concrete Grade"));f.Fy=Grade(f.Value("Steel Grade"));f.Cover=Rcdc.Num(f.Value("Clear Cover"));if(f.Type=="")f.Type=f.Value("Footing Type");
  var size=Regex.Match(f.Value("Footing Size")+" "+f.Value("Size"),@"(\d+(?:\.\d+)?)\s*(?:mm)?\s*[xX×]\s*(\d+(?:\.\d+)?)\s*(?:mm)?\s*[xX×]\s*(\d+(?:\.\d+)?)");
  if(size.Success){f.L=double.Parse(size.Groups[1].Value,Ci);f.B=double.Parse(size.Groups[2].Value,Ci);f.D=double.Parse(size.Groups[3].Value,Ci);}
  var c=Regex.Match(f.ColumnSize,@"(\d+(?:\.\d+)?)\s*mm\s*[xX×]\s*(\d+(?:\.\d+)?)");if(c.Success){f.Cx=double.Parse(c.Groups[1].Value,Ci);f.Cy=double.Parse(c.Groups[2].Value,Ci);}}
 internal static string Parse(FootingProject p,string html){var rows=RcdcSlabs.Rows(html);string head=html.Substring(0,Math.Min(html.Length,4000)).ToUpperInvariant();
  string kind=head.Contains("PRESSURE CHECK")?"pressure":head.Contains("FOOTING DESIGN SUMMARY")?"summary":"calc";RcdcFooting f=null;string h1="",h2="";bool codes=false,combos=false;string column="";
  foreach(var r0 in rows){var r=r0.Select(c=>(c??"").Trim()).ToArray();var t=r.Where(c=>c!="").ToList();if(t.Count==0)continue;
   if(kind=="summary"){if(r[0]=="Footing No:"){f=p.Get(t.Count>1?t[1]:"");continue;}if(f==null){foreach(var kv in Pairs(r))if(!p.Header.ContainsKey(kv.Key))p.Header[kv.Key]=kv.Value;continue;}
    if(r[0]=="Column No:"&&t.Count>1){var m=Regex.Match(t[1],@"^(.*?)\s*\((.*)\)\s*$");f.Columns=m.Success?m.Groups[1].Value.Trim():t[1];if(m.Success)f.ColumnSize=m.Groups[2].Value;continue;}
    if(r[0].EndsWith(":")&&t.Count>1){string k=r[0].TrimEnd(':');if(k=="Footing Type")f.Type=t[1];if(!f.Data.Any(x=>x.Key==k))f.Data.Add(new KeyValuePair<string,string>(k,t[1]));continue;}
    if(r[0].StartsWith("Size")){continue;}
    if(Regex.IsMatch(r[0],@"^\d+\s*[xX]\s*\d+")){string[] keys={"Size","Bot @ L","Bot @ B","Top @ L","Top @ B","Shear @ L","Shear @ B","SFR"};for(int i=0;i<keys.Length&&i<r.Length;i++){if(i==0){if(!f.Data.Any(x=>x.Key=="Size"))f.Data.Add(new KeyValuePair<string,string>("Size",r[0]));}else f.Bars[keys[i]]=Rcdc.Dia(r[i]);}Finish(f);}
    continue;}
   if(kind=="pressure"){
    if(t[0].StartsWith("Load Combinations")){combos=true;continue;}
    if(combos&&r.Length>=4&&Regex.IsMatch(t[0],@"^\d+$")&&t.Count>=3){if(!p.Combos.Any(x=>x[0]==t[0]))p.Combos.Add(new[]{t[0],t[1],string.Join(" ",t.Skip(2))});continue;}
    if(r[0]=="Footing No"&&r.Contains("=")){combos=false;f=p.Get(t.Last());column="";continue;}
    if(f==null){foreach(var kv in Pairs(r))if(!p.Header.ContainsKey(kv.Key))p.Header[kv.Key]=kv.Value;continue;}
    var tab=Regex.Match(t[0],@"Soil Pressure Checks Table\s*\((.*?)\)",RegexOptions.IgnoreCase);if(tab.Success){column=tab.Groups[1].Value;continue;}
    if(column!=""&&t.Count>=10&&t.All(x=>Rcdc.Num(x).ToString()!="NaN")&&Regex.IsMatch(t[0],@"^\d+$")){Func<int,double> n=i=>Rcdc.Num(t[i]);
     f.Pressures.Add(new FootingPressure{Column=column,Lc=t[0],Analysis=t[1],P=n(2),Mx=n(3),My=n(4),Max=n(5),Min=n(6),Increase=n(7),Allow=n(8),Loss=n(9)});continue;}
    /* the pressure check repeats the soil data of the calculation; only the size is kept when the calculation is not open */
    if(column==""&&f.L.ToString()=="NaN")foreach(var kv in Pairs(r))if(kv.Key.StartsWith("Footing Size")){f.Data.Add(kv);Finish(f);}
    continue;}
   /* calculation */
   if(t[0].StartsWith("Code References")){codes=true;continue;}
   if(r[0]=="Footing No"&&r.Contains(":")){if(f!=null)Finish(f);f=p.Get(t[2]);codes=false;h1="";h2="";f.Steps.Clear();f.Statements.Clear();continue;}
   if(f==null){if(codes&&r.Length>=4&&Regex.IsMatch(r[0],@"^\d+\.$"))p.CodeRefs.Add(new[]{r[1],r[r.Length-1]==""?r.Where(c=>c!="").Last():r[r.Length-1]});else if(!codes)foreach(var kv in Pairs(r))if(!p.Header.ContainsKey(kv.Key))p.Header[kv.Key]=kv.Value;continue;}
   if(r.Contains("Design Code")&&f.Steps.Count>0)continue;
   if(f.Steps.Count==0&&!(t.Count==1)){/* the data block before the first step title */
    if(r[0]=="Column No"&&t.Count>=3){f.Columns=t[2];var m=Regex.Match(string.Join(" ",t.Skip(3)),@"\((.*)\)");if(m.Success)f.ColumnSize=m.Groups[1].Value.Trim();f.Data.Add(new KeyValuePair<string,string>("Column No",t[2]+(f.ColumnSize!=""?" ("+f.ColumnSize+")":"")));continue;}
    if(r[0]=="Analysis No"&&t.Count>=3)f.Analysis=t[2];
    var kvs=Pairs(r);if(kvs.Count>0){foreach(var kv in kvs)if(!f.Data.Any(x=>x.Key==kv.Key))f.Data.Add(kv);continue;}}
   f.Steps.Add(r);if(t.Count==1&&!RcdcSheet.Split(r).Any()){int lv=Level(t[0]);if(lv==1){h1=t[0];h2="";}else if(lv==2)h2=t[0];continue;}
   foreach(var s in RcdcSheet.Split(r)){s.H1=h1;s.H2=h2;if(s.Label==""){var prev=f.Statements.LastOrDefault();if(prev!=null&&s.Op=="="&&prev.Op=="=")prev.Final=s.Value;continue;}f.Statements.Add(s);}}
  if(f!=null)Finish(f);
  return kind=="pressure"?"Pressure check for all load combinations":kind=="summary"?"Footing design summary":"Footing design calculations";}
 static List<KeyValuePair<string,string>> Pairs(string[] r){var l=new List<KeyValuePair<string,string>>();foreach(var s in RcdcSheet.Split(r))if((s.Op==":"||s.Op=="=")&&s.Label!="")l.Add(new KeyValuePair<string,string>(/* RCDC runs the next line into this label */Regex.Replace(s.Label,@"^(Design cross section by)\s+Consider overburden pressure$","$1",RegexOptions.IgnoreCase),s.Value));return l;}
 internal static int Level(string t){t=t.Trim();if(Regex.IsMatch(t,@"^(Check For|Design For|Load Transfer)",RegexOptions.IgnoreCase))return 1;if(t.EndsWith(":"))return 2;return 0;}
}
sealed class FootingCheck {public string Name,Clause,Demand,Capacity;public double Ratio=double.NaN;public string Result="";}
static class FootingReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(fmt,Ci);}
 static readonly Color Ink=Color.FromArgb(34,40,49),Muted=Color.FromArgb(90,98,110),Steel=Color.FromArgb(150,40,40),Bad=Color.FromArgb(255,230,226),Concrete=Color.FromArgb(236,238,241);
 static void T(Graphics g,string s,float x,float y,float w,float h,float size=7,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,h,size,bold,c);}
 static FootingCheck Ratio(string name,string clause,double demand,double cap,string unit,bool lower=false){var c=new FootingCheck{Name=name,Clause=clause,Demand=F(demand)+" "+unit,Capacity=F(cap)+" "+unit};
  if(!double.IsNaN(demand)&&!double.IsNaN(cap)&&cap!=0){c.Ratio=lower?cap/demand:demand/cap;c.Result=c.Ratio<=1+1e-9?"OK":"NOT OK";}return c;}
 internal static List<FootingCheck> Checks(RcdcFooting f){var l=new List<FootingCheck>();
  double qmax=f.Num("Maximum Soil","","Maximum Soil Pressure"),qall=f.Num("Maximum Soil","","Allowable Soil Pressure");if(!double.IsNaN(qmax))l.Add(Ratio("Maximum soil pressure (critical combination)","SBC",qmax,qall,"kN/m²"));
  if(f.Pressures.Count>0){var g=f.Pressures.OrderByDescending(x=>x.Ratio).First();l.Add(Ratio("Soil pressure, all "+f.Pressures.Count+" combinations (governing L/C "+g.Lc+", "+g.Column+")","permissible net SBC",g.Max,g.Allow,"kN/m²"));
   var m=f.Pressures.OrderBy(x=>x.Min).First();var loss=f.Pressures.Max(x=>x.Loss);double perm=Rcdc.Num(f.Value("Permissible area of loss of contact"));
   l.Add(new FootingCheck{Name="Minimum soil pressure / loss of contact (L/C "+m.Lc+")",Clause="contact",Demand=F(m.Min)+" kN/m²; loss "+F(loss)+" %",Capacity=double.IsNaN(perm)?"≥ 0":"loss ≤ "+F(perm)+" %",Result=m.Min>=0||(!double.IsNaN(perm)&&loss<=perm)?"OK":"NOT OK"});}
  else{double qmin=f.Num("Minimum Soil","","Minimum Soil Pressure");if(!double.IsNaN(qmin))l.Add(new FootingCheck{Name="Minimum soil pressure",Clause="contact",Demand=F(qmin)+" kN/m²",Capacity="≥ 0",Result=qmin>=0?"OK":"loss of contact"});}
  double fs=f.Num("Sliding","","Factor of safety available"),fsr=f.Exact("Sliding","","Factor of safety");if(!double.IsNaN(fs))l.Add(Ratio("Sliding, factor of safety","FS",fsr,fs,"",false).With(fs,fsr));
  foreach(var dir in new[]{"Width","Length"}){double fo=f.Num("Overturning",dir,"Overturning Factor of safety"),fr=f.Exact("Overturning",dir,"Factor of safety");if(!double.IsNaN(fo))l.Add(Ratio("Overturning along "+dir.ToLowerInvariant()+", factor of safety","FS",fr,fo,"").With(fo,fr));}
  foreach(var dir in new[]{"L","B"}){var prv=f.Find("Bending","Bottom Reinforcement Along "+dir,"Ast Prv");double req=f.Num("Bending","Bottom Reinforcement Along "+dir,"Ast Rqd");
   if(prv!=null){var c=Ratio("Flexure, bottom along "+dir+" ("+Rcdc.Dia(prv.Value)+")","NSCP 413.3 / 407.6",req,Rcdc.Num(prv.Final),"mm²");l.Add(c);}}
  foreach(var dir in new[]{"L","B"}){double vu=f.Num("Shear","One Way Shear Along "+dir,"Vu"),vc=f.Num("Shear","One Way Shear Along "+dir,"Vc");if(!double.IsNaN(vu))l.Add(Ratio("One-way shear along "+dir,"NSCP 422.5",vu,vc,"kN"));}
  {double vu=f.Num("Punching",null,"Vu"),vc=f.Num("Punching",null,"Vc");if(!double.IsNaN(vu))l.Add(Ratio("Punching (two-way) shear","NSCP 422.6",vu,vc,"kN"));}
  {double pu=f.Num("Load Transfer",null,"Pu"),pn=f.Num("Load Transfer",null,"1 Pnb");if(!double.IsNaN(pu))l.Add(Ratio("Bearing, column on footing","NSCP 422.8",pu,pn,"kN"));}
  return l;}
 static FootingCheck With(this FootingCheck c,double have,double need){c.Demand="FS "+F(have,"0.00");c.Capacity="≥ "+F(need,"0.00");c.Ratio=have>0?need/have:double.NaN;c.Result=have>=need-1e-9?"OK":"NOT OK";return c;}
 internal static double Governing(RcdcFooting f){var r=Checks(f).Select(c=>c.Ratio).Where(x=>!double.IsNaN(x)).ToList();return r.Count==0?double.NaN:r.Max();}
 internal static string Status(RcdcFooting f){return Checks(f).Any(c=>c.Result=="NOT OK"||c.Result=="loss of contact")?"NOT OK":"OK";}
 internal static List<RcdcFooting> Ordered(FootingProject p){return p.Footings.OrderBy(x=>SlabGroups.SortKey(x.Mark)).ToList();}
 internal static RichReport Build(FootingProject p,bool steps,int rowsPerFooting){var rep=new RichReport("FOOTING DESIGN REPORT (STAAD / RCDC)"){Compact=true,GroupRoom=360};int sec=0;var list=Ordered(p);
  var contents=new List<string[]>{new[]{"1","Project and basis","design code, sources, soil data, method"},new[]{"2","Summary of results","every footing: size, reinforcement, governing check"},
   new[]{"3","Design calculations","each footing: data, plan and section, checks, soil pressure of every combination"+(steps?", RCDC steps":"")}};
  if(p.Combos.Count>0)contents.Add(new[]{"A","Load combinations","the service and factored combinations used"});rep.Table(new[]{"No.","Contents","Covers"},contents,new float[]{6,34,60});
  rep.SideTab("BASIS");rep.Heading(++sec+"  PROJECT AND BASIS").Paragraph("This report sets out the design of the isolated footings from the STAAD.Pro support reactions and the RCDC footing design to NSCP 2015. Every pressure, moment, area of steel and shear value is the value RCDC reported in its footing design calculations and pressure checks; the plans and sections illustrate them.");
  var basis=new List<string[]>();foreach(var k in new[]{"Project Name","Client Name","Engineer Name","Design File","Analysis File","Analysis Last Modified"}){string v;if(p.Header.TryGetValue(k,out v))basis.Add(new[]{k,v});}basis.Add(new[]{"Footings",list.Count.ToString(Ci)});ColumnReport.Pairs(rep,basis);
  var first=list.FirstOrDefault(x=>x.Data.Count>0);if(first!=null){var soil=new List<string[]>();foreach(var k in new[]{"Dfd","Dw","Density of Soil","Soil Bearing Capacity","Permissible SBC Increase for EQ","Permissible SBC Increase for Wind","Live Load Reduction","Permissible area of loss of contact","Clear Cover","Design cross section by"}){var v=first.Value(k);if(v!="")soil.Add(new[]{k,v});}
   if(soil.Count>0){rep.Paragraph("Soil and design data (as in RCDC)",false,true);ColumnReport.Pairs(rep,soil);}}
  if(p.CodeRefs.Count>0)rep.Table(new[]{"Item","Definition","NSCP 2015 clause / table"},CodeTerms.Rows(p.CodeRefs),new float[]{28,42,30});
  rep.SideTab("SUMMARY");rep.Heading(++sec+"  SUMMARY OF RESULTS");
  rep.Table(new[]{"Footing","Columns","Size L×B×D (mm)","Bottom along L","Bottom along B","Top L / B","Governing check","Ratio","Status"},list.Select(f=>{var ck=Checks(f).Where(c=>!double.IsNaN(c.Ratio)).OrderByDescending(c=>c.Ratio).FirstOrDefault();
    return new[]{f.Mark,f.Columns,F(f.L,"0")+"×"+F(f.B,"0")+"×"+F(f.D,"0"),Bar(f,"Bot @ L","Bottom Reinforcement Along L"),Bar(f,"Bot @ B","Bottom Reinforcement Along B"),Bar(f,"Top @ L","Top Steel Along L")+" / "+Bar(f,"Top @ B","Top Steel Along B"),ck==null?"-":ck.Name,ck==null?"-":F(ck.Ratio,"0.000"),Status(f)};}),
   new float[]{8,10,12,12,12,15,17,7,7},x=>x[8]!="OK"?Bad:(Color?)null);
  rep.SideTab("DESIGN");rep.Heading(++sec+"  DESIGN CALCULATIONS");int fi=0;
  foreach(var f in list){fi++;if(fi>1)rep.Space();rep.SideTab(f.Mark);rep.GroupTitle(sec+"."+fi+"  Footing "+f.Mark).Paragraph("Columns "+f.Columns+(f.ColumnSize!=""?" ("+f.ColumnSize+")":"")+"  ·  "+(f.Type!=""?f.Type.ToLowerInvariant()+" footing":"footing")+"  ·  "+F(f.L,"0")+" × "+F(f.B,"0")+" × "+F(f.D,"0")+" mm",true);
   ColumnReport.Pairs(rep,f.Data.Where(kv=>kv.Value!=""&&!kv.Key.StartsWith("Design Code")&&!(kv.Key=="Size"&&f.Data.Any(x=>x.Key.StartsWith("Footing Size")))&&!(kv.Key=="Column No"&&f.Data.Count(x=>x.Key=="Column No")>1&&!kv.Value.Contains("("))).Select(kv=>new[]{kv.Key,kv.Value}).Take(24).ToList());
   rep.Figure(230,(g,r)=>Draw(g,r,f),"Plan with the bottom bars both ways and the columns, and the section along L with the top and bottom mats, to scale");
   var loads=GoverningLoads(f);if(loads.Count>0){rep.Paragraph("Governing loads (RCDC critical combinations; service loads for soil pressure, sliding and overturning, factored loads for the design)",false,true)
     .Table(new[]{"Check","Col.","L/C / STAAD","Combination","P (kN)","Mx (kNm)","My (kNm)","Vx (kN)","Vy (kN)"},loads.Select(x=>new[]{x.Check+(x.Factored?" (factored)":""),x.Column,Lc(x),ComboText(x),F(x.P),F(x.Mx),F(x.My),F(x.Vx),F(x.Vy)}),new float[]{19,6,9,30,8,7,7,7,7});
    for(int k=0;k<loads.Count;k+=3){var part=loads.Skip(k).Take(3).ToList();var ts=part.Select(x=>x.Check+(x.Factored?" (factored)":" (service)")).ToArray();
     rep.Figure(225,(g,r)=>DrawLoads(g,r,f,part,ts,3),k==0?"Each check in 3D with its governing load (red: P down, moments as curved arrows about their axes, shears along x (L) and z (B)) and what it checks (orange: critical section, punching perimeter, toe, friction, bearing area A1; blue: soil pressure on the loaded part of the base). Values as RCDC reports them; footing to scale":null);}}
   var gov=Governing3D(f);if(gov!=null)rep.Figure(240,(g,r)=>Draw3D(g,r,f,gov),"3D view of the footing with the base pressure of the governing combination (L/C "+gov.Lc+", column "+gov.Column+"), and the pressure along each edge: corner pressures from the RCDC qmax and qmin, shared by Mx and My, no tension");
   var ck=Checks(f);if(ck.Count>0)rep.Paragraph("Checks",false,true).Table(new[]{"Check","Basis","Demand","Capacity / limit","Ratio","Result"},ck.Select(c=>new[]{c.Name,c.Clause,c.Demand,c.Capacity,F(c.Ratio,"0.000"),c.Result}),new float[]{34,12,16,16,9,13},x=>x[5]!="OK"&&x[5]!=""?Bad:(Color?)null);
   if(f.Pressures.Count>0){var top=f.Pressures.OrderByDescending(x=>x.Ratio).Take(Math.Max(1,rowsPerFooting)).ToList();rep.Paragraph("Soil pressure - governing combinations of "+f.Pressures.Count+" (all load combinations, RCDC pressure check)",false,true)
     .Table(new[]{"Col.","L/C","STAAD L/C","P (kN)","Mx (kNm)","My (kNm)","qmax (kN/m²)","qmin (kN/m²)","SBC incr. %","Perm. (kN/m²)","qmax / perm."},top.Select(x=>new[]{x.Column,x.Lc,x.Analysis,F(x.P),F(x.Mx),F(x.My),F(x.Max),F(x.Min),F(x.Increase,"0"),F(x.Allow),F(x.Ratio,"0.000")}),new float[]{8,6,8,9,9,9,10,10,8,11,10},x=>Rcdc.Num(x[10])>1?Bad:(Color?)null);}
   if(steps&&f.Steps.Count>0){rep.Paragraph("Design calculation (RCDC)",false,true);RcdcSheet.Render(rep,f.Steps,RcdcFootings.Level);}}
  if(p.Combos.Count>0){rep.SideTab("APPENDIX A");rep.Heading("APPENDIX A  LOAD COMBINATIONS").Table(new[]{"L/C","Analysis","Load definition"},p.Combos,new float[]{7,10,83});}
  return rep;}
 static string Bar(RcdcFooting f,string key,string part){string v;if(f.Bars.TryGetValue(key,out v)&&v!=""&&v!="-")return v;var s=f.Find(null,part,"Ast Prv");return s==null?"-":Rcdc.Dia(Regex.Replace(s.Value,@"\s*c/c\s*$","",RegexOptions.IgnoreCase)).Replace(" - ","-");}
 static int Count(string bars){var m=Regex.Match(bars??"",@"(\d+)\s*-");return m.Success?int.Parse(m.Groups[1].Value,Ci):0;}
 /* plan and section of one footing (owner, 10 December 2026, RCDC footing files: "for structural report for foundation report"): to scale, with the
    L / B / D / Dfd dimension lines, the columns named on the plan and each mat called out with its bars */
 static void DimH(Graphics g,float x1,float x2,float y,string t,float tick=3){using(var p=new Pen(Muted,0.5f)){g.DrawLine(p,x1,y,x2,y);g.DrawLine(p,x1,y-tick,x1,y+tick);g.DrawLine(p,x2,y-tick,x2,y+tick);}
  using(var f=ReportPaperScope.MakeFont(7,FontStyle.Regular,GraphicsUnit.Point))using(var b=new SolidBrush(Ink))using(var sf=new StringFormat{Alignment=StringAlignment.Center}){var w=g.MeasureString(ReportPaperScope.Shown(t),f).Width+4;using(var wb=new SolidBrush(Color.White))g.FillRectangle(wb,(x1+x2)/2-w/2,y-5,w,10);ReportPaperScope.Draw(g,t,f,b,new RectangleF((x1+x2)/2-w/2-20,y-5.5f,w+40,13),sf);}}
 static void DimV(Graphics g,float x,float y1,float y2,string t,bool left){using(var p=new Pen(Muted,0.5f)){g.DrawLine(p,x,y1,x,y2);g.DrawLine(p,x-3,y1,x+3,y1);g.DrawLine(p,x-3,y2,x+3,y2);}
  using(var f=ReportPaperScope.MakeFont(7,FontStyle.Regular,GraphicsUnit.Point))using(var b=new SolidBrush(Ink))using(var sf=new StringFormat{Alignment=left?StringAlignment.Far:StringAlignment.Near}){ReportPaperScope.Draw(g,t,f,b,new RectangleF(left?x-124:x+4,(y1+y2)/2-6,120,13),sf);}}
 /* one legend row: a short sample of the line (solid, dashed or dots) and its bars */
 static void Legend(Graphics g,float x,float y,int kind,string t){using(var p=new Pen(Steel,kind==0?1f:0.8f){DashStyle=kind==1?DashStyle.Dash:DashStyle.Solid}){if(kind==2){using(var sb=new SolidBrush(Steel))for(int i=0;i<4;i++)g.FillEllipse(sb,x+1+i*5,y-1.1f,2.2f,2.2f);}else g.DrawLine(p,x,y,x+18,y);}
  using(var f=ReportPaperScope.MakeFont(7,FontStyle.Regular,GraphicsUnit.Point))using(var b=new SolidBrush(Ink))using(var sf=new StringFormat{FormatFlags=StringFormatFlags.NoWrap})ReportPaperScope.Draw(g,t,f,b,new RectangleF(x+24,y-6.5f,260,13),sf);}
 /* the governing load of each check as RCDC gives it (owner, 10 December 2026: "isama mo din yung governing loads"; "governing loads sa 3D") */
 internal sealed class GovLoad{public string Check="",Column="",Analysis="",Combo="",H1,H2;public bool Factored;public double P=double.NaN,Mx=double.NaN,My=double.NaN,Vx=double.NaN,Vy=double.NaN;
  public string Key{get{return Analysis+"|"+Column+"|"+P+"|"+Mx+"|"+My+"|"+Vx+"|"+Vy;}}}
 internal static List<GovLoad> GoverningLoads(RcdcFooting f){var l=new List<GovLoad>();
  Action<string,string,string,bool,string,string,string,string,string> add=(name,h1,h2,fac,pk,mxk,myk,vxk,vyk)=>{var c=f.Find(h1,h2,"Critical Load Combination");var an=f.Find(h1,h2,"Critical Analysis Load Combination");if(c==null&&an==null)return;
   var col=f.Find(h1,h2,"Critical Column No");Func<string,double> n=k=>k==null?double.NaN:f.Exact(h1,h2,k);
   l.Add(new GovLoad{H1=h1,H2=h2,Check=name,Column=col==null?"":col.Final,Analysis=an==null?"":an.Final,Combo=c==null?"":c.Final,Factored=fac,P=n(pk),Mx=n(mxk),My=n(myk),Vx=n(vxk),Vy=n(vyk)});};
  add("Maximum soil pressure","Maximum Soil",null,false,"Pcomb","Mx","My",null,null);
  add("Minimum soil pressure","Minimum Soil",null,false,"Pcomb","Mx","My",null,null);
  add("Sliding","Sliding",null,false,"Pcomb",null,null,"Shear Vx","shear Vy");
  add("Overturning along width","Overturning","Along Width",false,"Pcomb","Moment Mx",null,null,null);
  add("Overturning along length","Overturning","Along Length",false,"Pcomb",null,"Moment My",null,null);
  add("Flexure along L","Bending","Bottom Reinforcement Along L",true,"Pu","Mux","Muy",null,null);
  add("Flexure along B","Bending","Bottom Reinforcement Along B",true,"Pu","Mux","Muy",null,null);
  add("One-way shear along L","Shear","Along L",true,"Pu","Mux","Muy",null,null);
  add("One-way shear along B","Shear","Along B",true,"Pu","Mux","Muy",null,null);
  add("Punching shear","Punching",null,true,"Pu","Mux","Muy",null,null);
  add("Load transfer (bearing)","Load Transfer",null,true,"Pu","Mux","Muy",null,null);
  /* one row and one drawing per check, never merged (owner, 10 December 2026: "yung drawing per check sana huwag pagsamsamahin") */
  var m=l;
  /* RCDC leaves the factored Pu out of some parts: take it from another part with the same combination */
  foreach(var g in m.Where(x=>x.Factored&&double.IsNaN(x.P))){var o=l.FirstOrDefault(x=>x.Factored&&x.Analysis==g.Analysis&&!double.IsNaN(x.P));if(o!=null)g.P=o.P;}
  return m;}
 static string Lc(GovLoad g){var m=Regex.Match(g.Combo??"",@"^\[(\d+)\]");return (m.Success?m.Groups[1].Value:"")+(g.Analysis!=""?(m.Success?" / ":"")+g.Analysis:"");}
 static string ComboText(GovLoad g){return Regex.Replace(g.Combo??"",@"^\[\d+\]\s*:\s*","");}
 /* one 3D view of the footing with the loads at the top of the column: P down, the moments as double-headed vectors, the shears along the axes */
 /* a value of the check's own RCDC part (exact label first, else the last statement starting with it) */
 static double Val(RcdcFooting f,GovLoad ld,string label){var v=f.Exact(ld.H1,ld.H2,label);if(!double.IsNaN(v))return v;var st=f.Find(ld.H1,ld.H2,label);return st==null?double.NaN:Rcdc.Num(st.Final);}
 static readonly Color LoadRed=Color.FromArgb(190,50,40),PressBlue=Color.FromArgb(40,110,160),SectionOrange=Color.FromArgb(225,120,20);
 /* one 3D view of the footing for one check (owner, 10 December 2026: "ivisualize mo naman yung mga 3d diagrams na may load like sa base shear
    one way shear etc."): the loads at the top of the column (P down, moments as curved arrows, shears along the axes) and what the check looks at -
    the base pressure block (soil pressure), the friction at the base (sliding), the pivot edge (overturning), the critical section at the column
    face with the loaded part of the base and its factored pressure (flexure), the section at d from the face (one-way shear), the punching
    perimeter at d/2 (punching) and the loaded area A1 under the column (bearing); every value is RCDC's */
 static void LoadView(Graphics g,RectangleF r,RcdcFooting f,string title,GovLoad ld){double L=f.L,B=f.B,D=f.D;double cx=double.IsNaN(f.Cx)?400:f.Cx,cy=double.IsNaN(f.Cy)?400:f.Cy,hc=Math.Max(D*1.6,Math.Min(L,B)*0.40),hp=Math.Max(L,B)*(ld.Check.EndsWith("soil pressure")?0.26:0.16);
  string k=ld.Check;bool soil=k.EndsWith("soil pressure"),slide=k=="Sliding",otW=k=="Overturning along width",otL=k=="Overturning along length",flL=k=="Flexure along L",flB=k=="Flexure along B",
   shL=k=="One-way shear along L",shB=k=="One-way shear along B",punch=k=="Punching shear",bear=k.StartsWith("Load transfer");
  float cos=(float)Math.Cos(Math.PI/6),sin=0.5f;T(g,title,r.X,r.Y,r.Width,14,7,true,Ink);T(g,"L/C "+Lc(ld)+(ld.Column!=""?"  ·  "+ld.Column:""),r.X,r.Y+11,r.Width,14,7,false,Muted);
  var vals=new List<string>();Action<string,double,string> val=(n0,v,u)=>{if(!double.IsNaN(v))vals.Add(n0+" = "+F(v)+" "+u);};
  val(ld.Factored?"Pu":"P",ld.P,"kN");val(ld.Factored?"Mux":"Mx",ld.Mx,"kNm");val(ld.Factored?"Muy":"My",ld.My,"kNm");val("Vx",ld.Vx,"kN");val("Vy",ld.Vy,"kN");
  T(g,string.Join("   ",vals),r.X,r.Y+22,r.Width,14,7,true,LoadRed);
  /* what the check computes, in one line */
  var res=new List<string>();Action<string,string,string> rv=(n0,lab,u)=>{var v=Val(f,ld,lab);if(!double.IsNaN(v))res.Add(n0+" = "+F(v)+(u==""?"":" "+u));};
  if(soil){rv("P/A","P/A","kN/m²");rv(k.StartsWith("Maximum")?"qmax":"qmin",k.StartsWith("Maximum")?"Maximum Soil Pressure":"Minimum Soil Pressure","kN/m²");}
  else if(slide){rv("μ","Coefficient Of Friction","");rv("N","Net downward force","kN");rv("μN","Force resisting sliding","kN");rv("FS","Factor of safety available","");}
  else if(otW||otL){rv("Mstab","Stabilizing Moment for P","kNm");rv("Mover","DeStabilizing Moment","kNm");rv("FS","Overturning Factor of safety","");}
  else if(flL||flB){rv("qu","SPu","kN/m²");rv("Mu","Mu","kNm");rv("d","Deff","mm");}
  else if(shL||shB){rv("qu","SPu","kN/m²");rv("d","Deff","mm");rv("Vu","Vu","kN");rv("φVc","Vc","kN");}
  else if(punch){rv("qu","SPu","kN/m²");rv("d","Deff","mm");rv("b0","Punching Perimeter","mm");rv("Vu","Vu","kN");rv("φVc","Vc","kN");}
  else if(bear){rv("A1","A1","m²");rv("A2","A2","m²");}
  T(g,string.Join("   ",res),r.X,r.Y+33,r.Width,26,7,true,SectionOrange);
  var area=new RectangleF(r.X+16,r.Y+96,r.Width-32,r.Height-132);
  Func<double,double,double,PointF> U=(x,y,z)=>new PointF((float)((x-z)*cos),(float)((x+z)*sin-y));
  var pts0=new[]{U(0,0,0),U(L,-D-hp,0),U(0,-D-hp,B),U(L,-D-hp,B),U(L/2,hc,B/2)};float minX=pts0.Min(t=>t.X),maxX=pts0.Max(t=>t.X),minY=pts0.Min(t=>t.Y),maxY=pts0.Max(t=>t.Y);
  float s=Math.Min(area.Width/(maxX-minX),area.Height/(maxY-minY));float ox=area.X+(area.Width-(maxX-minX)*s)/2-minX*s,oy=area.Y+(area.Height-(maxY-minY)*s)/2-minY*s;
  Func<double,double,double,PointF> P=(x,y,z)=>{var u=U(x,y,z);return new PointF(ox+u.X*s,oy+u.Y*s);};
  double d=Val(f,ld,"Deff");if(double.IsNaN(d))d=Math.Max(50,D-(double.IsNaN(f.Cover)?75:f.Cover)-20);
  /* the loaded part of the base with upward pressure arrows (drawn before the footing, which hides what lies behind it) */
  Action<double,double,double,double,Func<double,double,double>> Under=(x0,x1,z0,z1,q)=>{double qm=0;for(int i=0;i<=6;i++)for(int j=0;j<=6;j++)qm=Math.Max(qm,q(x0+(x1-x0)*i/6,z0+(z1-z0)*j/6));if(qm<=0)return;
    Func<double,double,double> H=(x,z)=>-D-Math.Max(0,q(x,z))/qm*hp;
    using(var pf=new SolidBrush(Color.FromArgb(60,40,110,160)))using(var ab=new SolidBrush(PressBlue))using(var pl=new Pen(PressBlue,0.7f)){
     var top=new[]{P(x0,H(x0,z0),z0),P(x1,H(x1,z0),z0),P(x1,H(x1,z1),z1),P(x0,H(x0,z1),z1)};
     g.FillPolygon(pf,new[]{P(x1,-D,z0),P(x1,-D,z1),top[2],top[1]});g.FillPolygon(pf,new[]{P(x0,-D,z1),P(x1,-D,z1),top[2],top[3]});
     g.DrawPolygon(pl,top);g.DrawLine(pl,P(x1,-D,z0),top[1]);g.DrawLine(pl,P(x1,-D,z1),top[2]);g.DrawLine(pl,P(x0,-D,z1),top[3]);
     int nx=Math.Max(2,(int)Math.Round(5*(x1-x0)/L)),nz=Math.Max(2,(int)Math.Round(5*(z1-z0)/B));
     for(int i=0;i<=nx;i++)for(int j=0;j<=nz;j++){double x=x0+(x1-x0)*i/nx,z=z0+(z1-z0)*j/nz;if(!(i==nx||j==nz))continue;/* the visible front rows */var a=P(x,H(x,z),z);var b=P(x,-D,z);if(a.Y-b.Y<4)continue;g.DrawLine(pl,a,b);
      g.FillPolygon(ab,new[]{b,new PointF(b.X-1.6f,b.Y+3.2f),new PointF(b.X+1.6f,b.Y+3.2f)});}}};
  double qu=Val(f,ld,"SPu");Func<double,double,double> flat=(x,z)=>double.IsNaN(qu)?1:qu;
  if(soil){double pa=Val(f,ld,"P/A"),mxz=Math.Abs(Val(f,ld,"Mx/Zx")),myz=Math.Abs(Val(f,ld,"My/Zy"));if(double.IsNaN(mxz))mxz=0;if(double.IsNaN(myz))myz=0;
   if(!double.IsNaN(pa)){double sy=double.IsNaN(ld.My)||ld.My>=0?1:-1,sz=double.IsNaN(ld.Mx)||ld.Mx>=0?1:-1;Func<double,double,double> q=(x,z)=>pa+myz*(2*x/L-1)*sy+mxz*(2*z/B-1)*sz;
    Under(0,L,0,B,q);/* corner values (the back corner is hidden) */var qq=new[]{q(L,0),q(L,B),q(0,B)};var cs=new[]{new[]{L,0},new[]{L,B},new[]{0,B}};double qm=Math.Max(1e-6,new[]{q(0,0),qq[0],qq[1],qq[2]}.Max());
    for(int i=0;i<3;i++){var a=P(cs[i][0],-D-Math.Max(0,qq[i])/qm*hp,cs[i][1]);T(g,F(qq[i],"0.0"),Math.Max(r.X,Math.Min(r.Right-38,i==2?a.X-34:a.X+3)),a.Y-4,38,14,7,true,PressBlue);}}}
  else if(flL)Under(L/2+cx/2,L,0,B,flat);else if(flB)Under(0,L,B/2+cy/2,B,flat);
  else if(shL)Under(Math.Min(L,L/2+cx/2+d),L,0,B,flat);else if(shB)Under(0,L,Math.Min(B,B/2+cy/2+d),B,flat);
  else if(punch){double lp=Val(f,ld,"Leff"),bp=Val(f,ld,"Beff");if(double.IsNaN(lp))lp=cx+d;if(double.IsNaN(bp))bp=cy+d;double qa=Val(f,ld,"SPu");if(double.IsNaN(qa))qa=1;
   Func<double,double,double> outside=(x,z)=>Math.Abs(x-L/2)<=lp/2&&Math.Abs(z-B/2)<=bp/2?0:qa;Under(0,L,0,B,outside);}
  /* footing and column */
  using(var top=new SolidBrush(Color.FromArgb(238,240,243)))using(var left=new SolidBrush(Color.FromArgb(214,218,224)))using(var right=new SolidBrush(Color.FromArgb(196,201,209)))using(var pen=new Pen(Ink,0.7f)){
   Action<double,double,double,double,double,double> Box=(x0,x1,y0,y1,z0,z1)=>{var t=new[]{P(x0,y1,z0),P(x1,y1,z0),P(x1,y1,z1),P(x0,y1,z1)};var fr=new[]{P(x0,y0,z1),P(x1,y0,z1),P(x1,y1,z1),P(x0,y1,z1)};var sd=new[]{P(x1,y0,z0),P(x1,y0,z1),P(x1,y1,z1),P(x1,y1,z0)};
    g.FillPolygon(left,fr);g.FillPolygon(right,sd);g.FillPolygon(top,t);g.DrawPolygon(pen,fr);g.DrawPolygon(pen,sd);g.DrawPolygon(pen,t);};
   Box(0,L,-D,0,0,B);
   /* what the check looks at, on and through the footing */
   using(var sec=new SolidBrush(Color.FromArgb(110,225,120,20)))using(var sp=new Pen(SectionOrange,1.1f)){
    Action<double> planeX=x=>{var pl=new[]{P(x,0,0),P(x,0,B),P(x,-D,B),P(x,-D,0)};g.FillPolygon(sec,pl);g.DrawPolygon(sp,pl);};
    Action<double> planeZ=z=>{var pl=new[]{P(0,0,z),P(L,0,z),P(L,-D,z),P(0,-D,z)};g.FillPolygon(sec,pl);g.DrawPolygon(sp,pl);};
    if(flL)planeX(L/2+cx/2);else if(flB)planeZ(B/2+cy/2);else if(shL)planeX(Math.Min(L,L/2+cx/2+d));else if(shB)planeZ(Math.Min(B,B/2+cy/2+d));
    else if(punch){double lp=Val(f,ld,"Leff"),bp=Val(f,ld,"Beff");if(double.IsNaN(lp))lp=cx+d;if(double.IsNaN(bp))bp=cy+d;double x0=L/2-lp/2,x1=L/2+lp/2,z0=B/2-bp/2,z1=B/2+bp/2;
     using(var dp=new Pen(SectionOrange,1.1f){DashStyle=DashStyle.Dash}){g.DrawPolygon(dp,new[]{P(x0,0,z0),P(x1,0,z0),P(x1,0,z1),P(x0,0,z1)});}
     g.FillPolygon(sec,new[]{P(x0,0,z1),P(x1,0,z1),P(x1,-d,z1),P(x0,-d,z1)});g.FillPolygon(sec,new[]{P(x1,0,z0),P(x1,0,z1),P(x1,-d,z1),P(x1,-d,z0)});
     g.DrawPolygon(sp,new[]{P(x0,0,z1),P(x1,0,z1),P(x1,-d,z1),P(x0,-d,z1)});g.DrawPolygon(sp,new[]{P(x1,0,z0),P(x1,0,z1),P(x1,-d,z1),P(x1,-d,z0)});}
    else if(bear){double a1=Val(f,ld,"A1");double side=double.IsNaN(a1)?Math.Min(L,B):Math.Min(Math.Min(L,B),Math.Sqrt(a1)*1000);double x0=L/2-side/2,x1=L/2+side/2,z0=B/2-side/2,z1=B/2+side/2;
     /* A1 on the top of the footing, the 1 : 2 frustum lines from the column corners */
     g.FillPolygon(sec,new[]{P(x0,0,z0),P(x1,0,z0),P(x1,0,z1),P(x0,0,z1)});g.DrawPolygon(sp,new[]{P(x0,0,z0),P(x1,0,z0),P(x1,0,z1),P(x0,0,z1)});}
    else if(otW||otL){/* the toe the footing would turn about */double sgn=otW?(double.IsNaN(ld.Mx)||ld.Mx>=0?1:-1):(double.IsNaN(ld.My)||ld.My>=0?1:-1);
     using(var tp=new Pen(SectionOrange,3f)){if(otW){double z=sgn>0?B:0;g.DrawLine(tp,P(0,-D,z),P(L,-D,z));var m=P(L/2,-D,z);T(g,"toe",m.X-12,m.Y+2,30,14,7,true,SectionOrange);}
      else{double x=sgn>0?L:0;g.DrawLine(tp,P(x,-D,0),P(x,-D,B));var m=P(x,-D,B/2);T(g,"toe",m.X+3,m.Y,30,14,7,true,SectionOrange);}}}
    else if(slide){/* friction at the base against the resultant of Vx and Vy */double vx=double.IsNaN(ld.Vx)?0:ld.Vx,vy=double.IsNaN(ld.Vy)?0:ld.Vy;double vr=Math.Sqrt(vx*vx+vy*vy);if(vr>0){
      var c0=P(L/2,-D,B);var dir=new PointF((float)(-(vx/vr)*cos+(vy/vr)*cos),(float)(-(vx/vr)*sin-(vy/vr)*sin));float ln=Math.Min(40,r.Width*0.16f);
      using(var fp=new Pen(SectionOrange,1.6f))Arrow(g,fp,new PointF(c0.X-dir.X*4,c0.Y-dir.Y*4),new PointF(c0.X+dir.X*ln,c0.Y+dir.Y*ln),false);
      T(g,"μN",c0.X+dir.X*ln+(dir.X>=0?2:-20),c0.Y+dir.Y*ln-2,24,14,7,true,SectionOrange);}}}
   Box(L/2-cx/2,L/2+cx/2,0,hc,B/2-cy/2,B/2+cy/2);
   if(bear){double a1=Val(f,ld,"A1");double side=double.IsNaN(a1)?Math.Min(L,B):Math.Min(Math.Min(L,B),Math.Sqrt(a1)*1000);using(var dp=new Pen(SectionOrange,0.8f){DashStyle=DashStyle.Dash}){
     foreach(var sgx in new[]{-1,1})foreach(var sgz in new[]{-1,1})if(!(sgx<0&&sgz<0))g.DrawLine(dp,P(L/2+sgx*cx/2,0,B/2+sgz*cy/2),P(L/2+sgx*side/2,0,B/2+sgz*side/2));}
    var a=P(L/2+side/2,0,B/2+side/2);T(g,"A1",a.X+2,a.Y-2,24,14,7,true,SectionOrange);var c2=P(L/2+cx/2,hc*0.5,B/2+cy/2);T(g,"A2",c2.X+3,c2.Y,24,14,7,true,SectionOrange);}}
  if(flL||flB||shL||shB){var m=flL||shL?P(flL?L/2+cx/2:Math.Min(L,L/2+cx/2+d),0,0):P(L,0,flB?B/2+cy/2:Math.Min(B,B/2+cy/2+d));T(g,flL||flB?"face":"d from face",m.X-(flL||shL?0:60),m.Y-14,70,14,7,true,SectionOrange);}
  if(punch){double lp=Val(f,ld,"Leff"),bp=Val(f,ld,"Beff");if(double.IsNaN(lp))lp=cx+d;if(double.IsNaN(bp))bp=cy+d;var m=P(L/2+lp/2,-d,B/2+bp/2);T(g,"b0 at d/2",m.X+4,m.Y-2,70,14,7,true,SectionOrange);}
  /* loads at the top of the column */
  var c=P(L/2,hc,B/2);var dx=new PointF(cos,sin);var dz=new PointF(-cos,sin);float len=Math.Min(60,r.Width*0.22f);
  /* axes at the top right, between the values and the drawing */var o0=new PointF(r.Right-30,r.Y+80);using(var ap=new Pen(Muted,0.6f)){Arrow(g,ap,o0,new PointF(o0.X+dx.X*16,o0.Y+dx.Y*16),false);Arrow(g,ap,o0,new PointF(o0.X+dz.X*16,o0.Y+dz.Y*16),false);Arrow(g,ap,o0,new PointF(o0.X,o0.Y-14),false);}
  T(g,"x (L)",o0.X+dx.X*16+2,o0.Y+dx.Y*16-6,40,14,7,false,Muted);T(g,"z (B)",o0.X+dz.X*16-8,o0.Y+dz.Y*16+2,40,14,7,false,Muted);T(g,"y",o0.X+3,o0.Y-18,20,14,7,false,Muted);
  var red=LoadRed;using(var lp=new Pen(red,1.2f)){
   if(!double.IsNaN(ld.P)){var a0=new PointF(c.X,c.Y-36);Arrow(g,lp,a0,new PointF(c.X,c.Y-2),false);T(g,ld.Factored?"Pu":"P",c.X+3,a0.Y-2,30,14,7,true,red);}
   Action<double,PointF,string> Vec=(v,dv,name)=>{if(double.IsNaN(v)||Math.Abs(v)<1e-9)return;float sg=v>=0?1:-1;var e=new PointF(c.X+dv.X*len*sg,c.Y+dv.Y*len*sg);bool mom=name.StartsWith("M");bool rt=e.X>=c.X;
    if(!mom){Arrow(g,lp,c,e,false);T(g,name,rt?e.X+2:e.X-24,e.Y-6,30,14,7,true,red);return;}
    /* the moment symbol: a curved arrow turning about the moment axis (right-hand rule), the axis dashed */
    using(var thin=new Pen(red,0.6f){DashStyle=DashStyle.Dash})g.DrawLine(thin,c,e);
    var other=dv.X>0?new PointF(-cos,sin):new PointF(cos,sin);var m=new PointF(c.X+(e.X-c.X)*0.72f,c.Y+(e.Y-c.Y)*0.72f);float R=9;var arc=new List<PointF>();
    for(int kk=0;kk<=28;kk++){double t=(0.15+1.55*kk/28.0)*Math.PI*sg;arc.Add(new PointF(m.X+R*(float)(Math.Sin(t)*other.X),m.Y+R*(float)(-Math.Cos(t)+Math.Sin(t)*other.Y)));}
    using(var ap=new Pen(red,1.2f))g.DrawLines(ap,arc.ToArray());var a1=arc[arc.Count-2];var a2=arc[arc.Count-1];float ang=(float)Math.Atan2(a2.Y-a1.Y,a2.X-a1.X);
    using(var br=new SolidBrush(red))g.FillPolygon(br,new[]{new PointF(a2.X+(float)Math.Cos(ang)*3,a2.Y+(float)Math.Sin(ang)*3),new PointF(a2.X-(float)Math.Cos(ang-0.5)*5,a2.Y-(float)Math.Sin(ang-0.5)*5),new PointF(a2.X-(float)Math.Cos(ang+0.5)*5,a2.Y-(float)Math.Sin(ang+0.5)*5)});
    T(g,name,rt?m.X+11:m.X-32,m.Y-16,30,14,7,true,red);};
   Vec(ld.Mx,dx,ld.Factored?"Mux":"Mx");Vec(ld.My,dz,ld.Factored?"Muy":"My");Vec(ld.Vx,dx,"Vx");Vec(ld.Vy,dz,"Vy");}
  using(var fnt=ReportPaperScope.MakeFont(7,FontStyle.Regular,GraphicsUnit.Point))using(var b=new SolidBrush(Muted))ReportPaperScope.Draw(g,ComboText(ld),fnt,b,new RectangleF(r.X,r.Bottom-30,r.Width,30));}
 static void Arrow(Graphics g,Pen p,PointF a,PointF b,bool twin){g.DrawLine(p,a,b);float ang=(float)Math.Atan2(b.Y-a.Y,b.X-a.X);Action<float> head=back=>{var t=new PointF(b.X-(float)Math.Cos(ang)*back,b.Y-(float)Math.Sin(ang)*back);
   using(var br=new SolidBrush(p.Color))g.FillPolygon(br,new[]{t,new PointF(t.X-(float)Math.Cos(ang-0.4)*5,t.Y-(float)Math.Sin(ang-0.4)*5),new PointF(t.X-(float)Math.Cos(ang+0.4)*5,t.Y-(float)Math.Sin(ang+0.4)*5)});};
  head(0);if(twin)head(4.5f);}
 static void DrawLoads(Graphics g,RectangleF r,RcdcFooting f,List<GovLoad> views,string[] titles,int per){float w=r.Width/per;for(int i=0;i<views.Count;i++){var rr=new RectangleF(r.X+i*w+6,r.Y+4,w-12,r.Height-8);LoadView(g,rr,f,titles[i],views[i]);
   if(i>0)using(var sp=new Pen(PowTheme.Line,0.5f))g.DrawLine(sp,r.X+i*w,r.Y+8,r.X+i*w,r.Bottom-8);}}
 /* the base pressure of one combination at the four corners (owner, 10 December 2026: "with diagrams 3d, base preassures"): RCDC gives qmax and qmin;
    the difference is shared by the moments in proportion to Mx / Zx and My / Zy (Mx varies the pressure along B, My along L); below zero the base
    has lost contact and the drawing shows 0 there */
 internal static FootingPressure Governing3D(RcdcFooting f){return f.Pressures.Where(x=>!double.IsNaN(x.Max)&&!double.IsNaN(x.Min)).OrderByDescending(x=>x.Ratio).ThenByDescending(x=>x.Max).FirstOrDefault();}
 internal static double[] Corners(RcdcFooting f,FootingPressure p){double L=f.L,B=f.B,q0=(p.Max+p.Min)/2,d=(p.Max-p.Min)/2;
  double kx=L>0&&B>0?Math.Abs(p.Mx)*6/(L*B*B):0,ky=L>0&&B>0?Math.Abs(p.My)*6/(B*L*L):0,sum=kx+ky;double ex=sum>0?d*kx/sum:d/2,ey=sum>0?d*ky/sum:d/2;
  double sx=p.My>=0?1:-1,sz=p.Mx>=0?1:-1;
  /* corners in order (x, z) = (0,0), (L,0), (L,B), (0,B) */
  return new[]{q0-sx*ey-sz*ex,q0+sx*ey-sz*ex,q0+sx*ey+sz*ex,q0-sx*ey+sz*ex};}
 static void Draw3D(Graphics g,RectangleF r,RcdcFooting f,FootingPressure p){double L=f.L,B=f.B,D=f.D;if(!(L>0&&B>0&&D>0))return;var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  var q=Corners(f,p);double qmax=Math.Max(1e-6,q.Max());
  double cx=double.IsNaN(f.Cx)?400:f.Cx,cy=double.IsNaN(f.Cy)?400:f.Cy,hc=Math.Max(D*1.6,Math.Min(L,B)*0.35),hp=Math.Max(L,B)*0.22;
  /* isometric: x along L to the right and down, z along B to the left and down, y up */
  float cos=(float)Math.Cos(Math.PI/6),sin=0.5f;var area=new RectangleF(r.X+60,r.Y+22,r.Width*0.56f-110,r.Height-50);
  /* fit the whole drawing (column top to the pressure block bottom) in the area */
  Func<double,double,double,PointF> U=(x,y,z)=>new PointF((float)((x-z)*cos),(float)((x+z)*sin-y));
  var pts0=new[]{U(0,0,0),U(L,0,0),U(0,0,B),U(L,-D-hp,B),U(L,-D-hp,0),U(0,-D-hp,B),U(L/2-cx/2,hc,B/2-cy/2)};float minX=pts0.Min(t=>t.X),maxX=pts0.Max(t=>t.X),minY=pts0.Min(t=>t.Y),maxY=pts0.Max(t=>t.Y);
  float s=Math.Min(area.Width/(maxX-minX),area.Height/(maxY-minY));float ox=area.X+(area.Width-(maxX-minX)*s)/2-minX*s,oy=area.Y+(area.Height-(maxY-minY)*s)/2-minY*s;
  Func<double,double,double,PointF> P=(x,y,z)=>new PointF(ox+(float)((x-z)*cos*s),oy+(float)((x+z)*sin*s-y*s));
  Func<double,double,double> Q=(x,z)=>{double u=x/L,v=z/B;return (1-u)*(1-v)*q[0]+u*(1-v)*q[1]+u*v*q[2]+(1-u)*v*q[3];};
  Func<double,double> H=v=>-D-Math.Max(0,v)/qmax*hp;
  T(g,"3D VIEW AND BASE PRESSURE",r.X+2,r.Y+1,240,14,7,true,Ink);
  /* pressure block under the base: the far faces first */
  using(var pf=new SolidBrush(Color.FromArgb(70,40,110,160)))using(var ab=new SolidBrush(Color.FromArgb(40,110,160)))using(var pl=new Pen(Color.FromArgb(40,110,160),0.8f)){
   var top=new[]{P(0,H(q[0]),0),P(L,H(q[1]),0),P(L,H(q[2]),B),P(0,H(q[3]),B)};
   g.FillPolygon(pf,new[]{P(0,-D,0),P(L,-D,0),P(L,-D,B),P(0,-D,B)});
   g.FillPolygon(pf,new[]{P(L,-D,0),P(L,-D,B),top[2],top[1]});g.FillPolygon(pf,new[]{P(0,-D,B),P(L,-D,B),top[2],top[3]});
   g.DrawPolygon(pl,top);g.DrawLine(pl,P(L,-D,0),top[1]);g.DrawLine(pl,P(L,-D,B),top[2]);g.DrawLine(pl,P(0,-D,B),top[3]);g.DrawLine(pl,P(0,-D,0),top[0]);
   /* soil reaction arrows up to the base */
   for(int i=0;i<=4;i++)for(int k=0;k<=4;k++){double x=L*i/4,z=B*k/4,v=Q(x,z);if(v<=0)continue;var a=P(x,H(v),z);var b=P(x,-D,z);if(a.Y-b.Y<4)continue;g.DrawLine(pl,a,b);
    g.FillPolygon(ab,new[]{b,new PointF(b.X-1.6f,b.Y+3.2f),new PointF(b.X+1.6f,b.Y+3.2f)});}}
  /* footing box and column */
  using(var top=new SolidBrush(Color.FromArgb(238,240,243)))using(var left=new SolidBrush(Color.FromArgb(214,218,224)))using(var right=new SolidBrush(Color.FromArgb(196,201,209)))using(var pen=new Pen(Ink,0.8f)){
   Action<double,double,double,double,double,double> Box=(x0,x1,y0,y1,z0,z1)=>{var t=new[]{P(x0,y1,z0),P(x1,y1,z0),P(x1,y1,z1),P(x0,y1,z1)};var fr=new[]{P(x0,y0,z1),P(x1,y0,z1),P(x1,y1,z1),P(x0,y1,z1)};var sd=new[]{P(x1,y0,z0),P(x1,y0,z1),P(x1,y1,z1),P(x1,y1,z0)};
    g.FillPolygon(left,fr);g.FillPolygon(right,sd);g.FillPolygon(top,t);g.DrawPolygon(pen,fr);g.DrawPolygon(pen,sd);g.DrawPolygon(pen,t);};
   Box(0,L,-D,0,0,B);Box(L/2-cx/2,L/2+cx/2,0,hc,B/2-cy/2,B/2+cy/2);}
  /* corner values and axes */
  for(int i=1;i<4;i++){/* the back corner is hidden behind the footing */double x=i==1||i==2?L:0,z=i>=2?B:0;var a=P(x,H(q[i]),z);bool rt=i==1||i==2;T(g,F(q[i],"0.0"),rt?a.X+3:a.X-40,a.Y-4,38,14,7,true,Color.FromArgb(40,110,160));}
  var l0=P(0,0,0);var l1=P(L,0,0);T(g,"L = "+F(L,"0"),(l0.X+l1.X)/2-10,(l0.Y+l1.Y)/2-16,90,14,7,false,Ink);var b1=P(0,0,B);T(g,"B = "+F(B,"0"),(l0.X+b1.X)/2-64,(l0.Y+b1.Y)/2-16,90,14,7,false,Ink);
  /* pressure along each edge (2D) */
  var dr=new RectangleF(r.X+r.Width*0.58f,r.Y+18,r.Width*0.42f-14,r.Height-26);float half=(dr.Height-10)/2;
  int zi=Math.Max(q[0]+q[1],q[3]+q[2])==q[0]+q[1]?0:1;/* the edge along L carrying the larger pressure */double a0=zi==0?q[0]:q[3],a1=zi==0?q[1]:q[2];
  int xi=Math.Max(q[0]+q[3],q[1]+q[2])==q[0]+q[3]?0:1;double c0=xi==0?q[0]:q[1],c1=xi==0?q[3]:q[2];
  Edge(g,new RectangleF(dr.X,dr.Y,dr.Width,half),"Along L, at the edge with the larger pressure",L,a0,a1,qmax,p.Allow);
  Edge(g,new RectangleF(dr.X,dr.Y+half+10,dr.Width,half),"Along B, at the edge with the larger pressure",B,c0,c1,qmax,p.Allow);
  T(g,"P = "+F(p.P)+" kN,  Mx = "+F(p.Mx)+",  My = "+F(p.My)+" kNm;  qmax / qmin = "+F(p.Max)+" / "+F(p.Min)+" kN/m²",r.X+2,r.Bottom-13,r.Width*0.58f,14,7,false,Muted);
  g.Restore(st);}
 /* one edge: the footing as a bar, the pressure trapezoid under it (no tension), the permissible pressure dashed */
 static void Edge(Graphics g,RectangleF r,string title,double len,double q0,double q1,double qmax,double allow){T(g,title,r.X,r.Y,r.Width,14,7,true,Ink);
  double top=Math.Max(qmax,double.IsNaN(allow)?0:allow);float x0=r.X+44,x1=r.Right-44,by=r.Y+22,fh=7,depth=r.Height-46;float k=(float)(depth/Math.Max(1e-6,top));
  using(var fb=new SolidBrush(Color.FromArgb(214,218,224)))g.FillRectangle(fb,x0,by,x1-x0,fh);using(var pen=new Pen(Ink,0.8f))g.DrawRectangle(pen,x0,by,x1-x0,fh);
  float y0=by+fh;Func<double,float> Y=v=>y0+(float)(Math.Max(0,v)*k);var pts=new List<PointF>{new PointF(x0,y0)};
  if(q0*q1<0){double t=q0/(q0-q1);float xc=x0+(float)(t*(x1-x0));pts.Add(new PointF(x0,Y(q0)));pts.Add(new PointF(xc,y0));pts.Add(new PointF(x1,Y(q1)));}else{pts.Add(new PointF(x0,Y(q0)));pts.Add(new PointF(x1,Y(q1)));}
  pts.Add(new PointF(x1,y0));using(var pb=new SolidBrush(Color.FromArgb(70,40,110,160)))g.FillPolygon(pb,pts.ToArray());using(var pl=new Pen(Color.FromArgb(40,110,160),0.9f))g.DrawPolygon(pl,pts.ToArray());
  if(!double.IsNaN(allow)&&allow>0)using(var ap=new Pen(Color.FromArgb(180,60,50),0.7f){DashStyle=DashStyle.Dash}){float ya=Y(allow);g.DrawLine(ap,x0,ya,x1,ya);T(g,"perm. "+F(allow,"0.##"),x1-80,ya+1,80,14,7,false,Color.FromArgb(180,60,50));}
  T(g,F(q0,"0.0"),r.X,Y(q0)-6,42,14,7,true,Color.FromArgb(40,110,160));T(g,F(q1,"0.0"),x1+3,Y(q1)-6,42,14,7,true,Color.FromArgb(40,110,160));
  T(g,F(len,"0")+" mm",(x0+x1)/2-30,by-12,80,14,7,false,Muted);}
 static void Draw(Graphics g,RectangleF r,RcdcFooting f){double L=f.L,B=f.B,D=f.D;if(!(L>0&&B>0&&D>0)){T(g,"Footing size not read",r.X,r.Y,r.Width,14);return;}var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  string bl=Bar(f,"Bot @ L","Bottom Reinforcement Along L"),bb=Bar(f,"Bot @ B","Bottom Reinforcement Along B"),tl=Bar(f,"Top @ L","Top Steel Along L"),tb=Bar(f,"Top @ B","Top Steel Along B");
  int nl=Math.Min(60,Count(bl)),nb=Math.Min(60,Count(bb)),ntl=Math.Min(60,Count(tl)),ntb=Math.Min(60,Count(tb));double cover=double.IsNaN(f.Cover)?75:f.Cover;
  double cx=double.IsNaN(f.Cx)?400:f.Cx,cy=double.IsNaN(f.Cy)?400:f.Cy;
  /* plan: room on the left for B, below for L and the callouts */
  var pr=new RectangleF(r.X+44,r.Y+18,r.Width*0.44f-56,r.Height-70);float sc=(float)Math.Min(pr.Width/L,pr.Height/B);float w=(float)L*sc,h=(float)B*sc,ox=pr.X+(pr.Width-w)/2,oy=pr.Y+(pr.Height-h)/2;
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ox,oy,w,h);
  float c=(float)(cover*sc);
  using(var bp=new Pen(Steel,0.7f)){/* bars along L lie across B: nl bars spread over B */for(int i=0;i<nl;i++){float y=oy+c+(h-2*c)*(nl==1?0.5f:i/(float)(nl-1));g.DrawLine(bp,ox+c,y,ox+w-c,y);}}
  using(var bp2=new Pen(Color.FromArgb(170,150,40,40),0.7f){DashStyle=DashStyle.Dash})for(int i=0;i<nb;i++){float x=ox+c+(w-2*c)*(nb==1?0.5f:i/(float)(nb-1));g.DrawLine(bp2,x,oy+c,x,oy+h-c);}
  using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,ox,oy,w,h);
  float cw=(float)cx*sc,ch=(float)cy*sc;var col=new RectangleF(ox+w/2-cw/2,oy+h/2-ch/2,cw,ch);using(var cb=new SolidBrush(Color.FromArgb(120,124,132)))g.FillRectangle(cb,col);using(var pen=new Pen(Ink,0.7f))g.DrawRectangle(pen,col.X,col.Y,col.Width,col.Height);
  using(var cl=new Pen(Muted,0.4f){DashStyle=DashStyle.DashDot}){g.DrawLine(cl,ox-6,oy+h/2,ox+w+6,oy+h/2);g.DrawLine(cl,ox+w/2,oy-6,ox+w/2,oy+h+6);}
  T(g,"PLAN",r.X+2,r.Y+1,80,14,7,true,Ink);T(g,f.Columns+(f.ColumnSize!=""?"  "+f.ColumnSize:""),ox,oy-15,Math.Max(w,160),14,7,false,Muted);
  DimH(g,ox,ox+w,oy+h+12,"L = "+F(L,"0"));DimV(g,ox-12,oy,oy+h,"B = "+F(B,"0"),true);
  float ly=oy+h+30;Legend(g,ox,ly,0,"bottom bars along L   "+bl);Legend(g,ox,ly+12,1,"bottom bars along B   "+bb);
  /* section along L */
  var sr=new RectangleF(r.X+r.Width*0.50f,r.Y+26,r.Width*0.50f-96,r.Height-70);double dfd=Rcdc.Num(f.Value("Dfd"))*1000;if(double.IsNaN(dfd)||dfd<D)dfd=D+600;
  float s2=(float)Math.Min(sr.Width/L,sr.Height/(dfd+150));float sw=(float)L*s2,sh=(float)D*s2,sx=sr.X+(sr.Width-sw)/2,gy=sr.Y+8,sy=gy+(float)(dfd-D)*s2;
  float soilL=sx-24,soilR=sx+sw+24;using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(205,195,175),Color.White))g.FillRectangle(hb,soilL,gy,soilR-soilL,sy+sh+10-gy);
  using(var gp=new Pen(Color.FromArgb(150,120,90),1f))g.DrawLine(gp,soilL,gy,soilR,gy);T(g,"NGL",soilR+2,gy-6,40,14,7,false,Muted);
  float pw=(float)cx*s2;using(var fill=new SolidBrush(Concrete)){g.FillRectangle(fill,sx,sy,sw,sh);g.FillRectangle(fill,sx+sw/2-pw/2,sr.Y-10,pw,sy-sr.Y+10);}
  using(var pen=new Pen(Ink,0.9f)){g.DrawRectangle(pen,sx,sy,sw,sh);g.DrawLine(pen,sx+sw/2-pw/2,sr.Y-10,sx+sw/2-pw/2,sy);g.DrawLine(pen,sx+sw/2+pw/2,sr.Y-10,sx+sw/2+pw/2,sy);}
  float cv=Math.Max(2f,(float)(cover*s2)),dot=Math.Max(1.4f,Math.Min(2.2f,sh*0.05f));
  using(var bp=new Pen(Steel,1.2f)){g.DrawLine(bp,sx+cv,sy+sh-cv-dot,sx+sw-cv,sy+sh-cv-dot);g.DrawLine(bp,sx+cv,sy+sh-cv-dot,sx+cv,sy+cv+dot);g.DrawLine(bp,sx+sw-cv,sy+sh-cv-dot,sx+sw-cv,sy+cv+dot);
   if(ntl>0)g.DrawLine(bp,sx+cv,sy+cv+dot,sx+sw-cv,sy+cv+dot);}
  using(var db=new SolidBrush(Steel)){for(int i=0;i<nb;i++){float x=sx+cv+dot+(sw-2*cv-2*dot)*(nb==1?0.5f:i/(float)(nb-1));g.FillEllipse(db,x-dot/2,sy+sh-cv-dot*1.5f-dot/2,dot,dot);}
   for(int i=0;i<ntb;i++){float x=sx+cv+dot+(sw-2*cv-2*dot)*(ntb==1?0.5f:i/(float)(ntb-1));g.FillEllipse(db,x-dot/2,sy+cv+dot*1.5f-dot/2,dot,dot);}}
  T(g,"SECTION ALONG L",sr.X,r.Y+1,160,14,7,true,Ink);
  DimV(g,sx+sw+14,sy,sy+sh,"D = "+F(D,"0"),false);DimV(g,soilL-8,gy,sy+sh,"Dfd = "+F(dfd,"0"),true);DimH(g,sx,sx+sw,sy+sh+18,"L = "+F(L,"0"));
  float cy2=sy+sh+34;Legend(g,sx,cy2,0,"bars along L (bottom "+bl+(ntl>0?",  top "+tl:"")+")");Legend(g,sx,cy2+12,2,"bars along B (bottom "+bb+(ntb>0?",  top "+tb:"")+")");
  g.Restore(st);}
}
}
