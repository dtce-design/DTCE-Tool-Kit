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
 static List<KeyValuePair<string,string>> Pairs(string[] r){var l=new List<KeyValuePair<string,string>>();foreach(var s in RcdcSheet.Split(r))if((s.Op==":"||s.Op=="=")&&s.Label!="")l.Add(new KeyValuePair<string,string>(s.Label,s.Value));return l;}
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
   rep.Figure(190,(g,r)=>Draw(g,r,f),"Plan with the bottom bars both ways and the column, and the section along L with the top and bottom mats, to scale");
   var ck=Checks(f);if(ck.Count>0)rep.Paragraph("Checks",false,true).Table(new[]{"Check","Basis","Demand","Capacity / limit","Ratio","Result"},ck.Select(c=>new[]{c.Name,c.Clause,c.Demand,c.Capacity,F(c.Ratio,"0.000"),c.Result}),new float[]{34,12,16,16,9,13},x=>x[5]!="OK"&&x[5]!=""?Bad:(Color?)null);
   if(f.Pressures.Count>0){var top=f.Pressures.OrderByDescending(x=>x.Ratio).Take(Math.Max(1,rowsPerFooting)).ToList();rep.Paragraph("Soil pressure - governing combinations of "+f.Pressures.Count+" (all load combinations, RCDC pressure check)",false,true)
     .Table(new[]{"Col.","L/C","STAAD L/C","P (kN)","Mx (kNm)","My (kNm)","qmax (kN/m²)","qmin (kN/m²)","SBC incr. %","Perm. (kN/m²)","qmax / perm."},top.Select(x=>new[]{x.Column,x.Lc,x.Analysis,F(x.P),F(x.Mx),F(x.My),F(x.Max),F(x.Min),F(x.Increase,"0"),F(x.Allow),F(x.Ratio,"0.000")}),new float[]{8,6,8,9,9,9,10,10,8,11,10},x=>Rcdc.Num(x[10])>1?Bad:(Color?)null);}
   if(steps&&f.Steps.Count>0){rep.Paragraph("Design calculation (RCDC)",false,true);RcdcSheet.Render(rep,f.Steps,RcdcFootings.Level);}}
  if(p.Combos.Count>0){rep.SideTab("APPENDIX A");rep.Heading("APPENDIX A  LOAD COMBINATIONS").Table(new[]{"L/C","Analysis","Load definition"},p.Combos,new float[]{7,10,83});}
  return rep;}
 static string Bar(RcdcFooting f,string key,string part){string v;if(f.Bars.TryGetValue(key,out v)&&v!=""&&v!="-")return v;var s=f.Find(null,part,"Ast Prv");return s==null?"-":Rcdc.Dia(Regex.Replace(s.Value,@"\s*c/c\s*$","",RegexOptions.IgnoreCase)).Replace(" - ","-");}
 static int Count(string bars){var m=Regex.Match(bars??"",@"(\d+)\s*-");return m.Success?int.Parse(m.Groups[1].Value,Ci):0;}
 static void Draw(Graphics g,RectangleF r,RcdcFooting f){double L=f.L,B=f.B,D=f.D;if(!(L>0&&B>0&&D>0)){T(g,"Footing size not read",r.X,r.Y,r.Width,12);return;}var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  /* plan */
  var pr=new RectangleF(r.X+20,r.Y+16,r.Width*0.46f-30,r.Height-52);float sc=(float)Math.Min(pr.Width/L,pr.Height/B);float w=(float)L*sc,h=(float)B*sc,ox=pr.X+(pr.Width-w)/2,oy=pr.Y+(pr.Height-h)/2;
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ox,oy,w,h);using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,ox,oy,w,h);
  string bl=Bar(f,"Bot @ L","Bottom Reinforcement Along L"),bb=Bar(f,"Bot @ B","Bottom Reinforcement Along B");int nl=Count(bl),nb=Count(bb);float c=(float)((double.IsNaN(f.Cover)?75:f.Cover)*sc);
  using(var bp=new Pen(Steel,0.8f)){/* bars along L lie across B: nl bars spread over B */for(int i=0;i<nl;i++){float y=oy+c+(h-2*c)*(nl==1?0.5f:i/(float)(nl-1));g.DrawLine(bp,ox+c,y,ox+w-c,y);}
   using(var bp2=new Pen(Color.FromArgb(150,150,40,40),0.8f){DashStyle=DashStyle.Dash})for(int i=0;i<nb;i++){float x=ox+c+(w-2*c)*(nb==1?0.5f:i/(float)(nb-1));g.DrawLine(bp2,x,oy+c,x,oy+h-c);}}
  double cx=double.IsNaN(f.Cx)?400:f.Cx,cy=double.IsNaN(f.Cy)?400:f.Cy;float cw=(float)cx*sc,ch=(float)cy*sc;using(var cb=new SolidBrush(Color.FromArgb(120,124,132)))g.FillRectangle(cb,ox+w/2-cw/2,oy+h/2-ch/2,cw,ch);
  T(g,"PLAN",pr.X-16,r.Y+1,80,10,7,true,Ink);T(g,"L = "+F(L,"0"),ox+w/2-40,oy+h+3,90,10,7,false,Ink);T(g,"Along L: "+bl,ox,oy+h+13,w+60,10,7,false,Steel);T(g,"Along B: "+bb+" (dashed)",ox,oy+h+22,w+60,10,7,false,Steel);
  var sv=g.Save();g.TranslateTransform(ox-12,oy+h/2+30);g.RotateTransform(-90);T(g,"B = "+F(B,"0"),0,0,80,10,7,false,Ink);g.Restore(sv);
  /* section along L */
  var sr=new RectangleF(r.X+r.Width*0.50f,r.Y+30,r.Width*0.48f,r.Height-60);double dfd=Rcdc.Num(f.Value("Dfd"))*1000;if(double.IsNaN(dfd)||dfd<D)dfd=D+600;
  float s2=(float)Math.Min(sr.Width/L,sr.Height/(dfd+200));float sw=(float)L*s2,sh=(float)D*s2,sx=sr.X+(sr.Width-sw)/2,sy=sr.Y+(float)(dfd-D)*s2;
  using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(200,190,170),Color.White))g.FillRectangle(hb,sr.X,sr.Y,sr.Width,(float)dfd*s2+6);
  using(var gp=new Pen(Color.FromArgb(150,120,90),1f))g.DrawLine(gp,sr.X,sr.Y,sr.Right,sr.Y);
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,sx,sy,sw,sh);float pw=(float)cx*s2;using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,sx+sw/2-pw/2,sr.Y-8,pw,sy-sr.Y+8);
  using(var pen=new Pen(Ink,0.9f)){g.DrawRectangle(pen,sx,sy,sw,sh);g.DrawLine(pen,sx+sw/2-pw/2,sr.Y-8,sx+sw/2-pw/2,sy);g.DrawLine(pen,sx+sw/2+pw/2,sr.Y-8,sx+sw/2+pw/2,sy);}
  float cv=(float)((double.IsNaN(f.Cover)?75:f.Cover)*s2);using(var bp=new Pen(Steel,1.3f)){g.DrawLine(bp,sx+cv,sy+sh-cv,sx+sw-cv,sy+sh-cv);g.DrawLine(bp,sx+cv,sy+sh-cv,sx+cv,sy+cv);g.DrawLine(bp,sx+sw-cv,sy+sh-cv,sx+sw-cv,sy+cv);g.DrawLine(bp,sx+cv,sy+cv,sx+sw-cv,sy+cv);}
  T(g,"SECTION ALONG L",sr.X,r.Y+1,160,10,7,true,Ink);T(g,"D = "+F(D,"0"),sx+sw+3,sy+sh/2-5,70,10,7,false,Ink);T(g,"Dfd = "+F(dfd/1000,"0.00")+" m",sr.X,sr.Y+2,90,10,7,false,Muted);
  T(g,"bottom "+bl,sx,sy+sh+3,sw+40,10,7,false,Steel);T(g,"top "+Bar(f,"Top @ L","Top Steel Along L"),sx,sy+sh+12,sw+40,10,7,false,Steel);
  g.Restore(st);}
}
}
