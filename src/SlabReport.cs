using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.IO;using System.Linq;using System.Net;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Structural Report workspace, slabs (owner, 30 November 2026: "ANOTHER TAB FOR SLAB DESIGN REPORT"): the RCDC "SLAB DESIGN CALCULATIONS" HTML is
   read row by row in document order (its tables are nested and loose, like the column reports) and set out as an illustrated slab report: basis,
   summary of every slab, then each slab with its data, a plan and a section of the reinforcement, the moment distribution (two-way: RCDC's direct
   design method table; one-way: coefficients), RCDC's calculation as a calculation sheet and a table of checks. Values are RCDC's. */
sealed class SlabLine {public string Label="",Op="=",Value="",Unit="";public readonly List<string> More=new List<string>();
 public string Text{get{var t=(Value+(Unit!=""?" "+Unit:"")).Trim();foreach(var m in More)t=(t+" "+m).Trim();return t;}}}
sealed class SlabBlock {public string Title="";public int Level=2;public readonly List<SlabLine> Lines=new List<SlabLine>();}
sealed class RcdcSlab {
 /* the slab group the owner put it in (e.g. 2S-001); empty = not grouped */public string Group="";
 public string Mark="";public readonly List<KeyValuePair<string,string>> Data=new List<KeyValuePair<string,string>>();
 public readonly List<string[]> Grid=new List<string[]>();public readonly List<SlabBlock> Blocks=new List<SlabBlock>();
 public string Value(string label){foreach(var kv in Data)if(kv.Key.StartsWith(label,StringComparison.OrdinalIgnoreCase))return kv.Value;return "";}
 public double Num(string label){return Rcdc.Num(Value(label));}
 public double Lx{get{return Num("Short Span");}}public double Ly{get{return Num("Long Span");}}public double H{get{return Num("Slab Thickness");}}
 public bool TwoWay{get{return Value("Span").StartsWith("2");}}
 /* the reinforcement of a design block: required and provided areas, the bars as written */
 public static string Bars(SlabBlock b){var l=b.Lines.FirstOrDefault(x=>x.Label.StartsWith("Reinforcement Provided"));return l==null?"":l.Value;}
 public static double AsProv(SlabBlock b){var l=b.Lines.FirstOrDefault(x=>x.Label.StartsWith("Reinforcement Provided"));return l==null||l.More.Count==0?double.NaN:Rcdc.Num(l.More.Last());}
 public static double AsReq(SlabBlock b){var l=b.Lines.FirstOrDefault(x=>x.Label.StartsWith("Area Of Reinforcement Required"));return l==null?double.NaN:Rcdc.Num(l.Value);}
 public SlabBlock Find(string start){return Blocks.FirstOrDefault(b=>b.Title.StartsWith(start,StringComparison.OrdinalIgnoreCase));}
 public IEnumerable<SlabBlock> Steel{get{return Blocks.Where(b=>b.Lines.Any(l=>l.Label.StartsWith("Reinforcement Provided")));}}
 public IEnumerable<SlabBlock> Shear{get{return Blocks.Where(b=>b.Lines.Any(l=>l.Label.StartsWith("Nominal Shear")));}}
 public static double Vu(SlabBlock b){var l=b.Lines.FirstOrDefault(x=>x.Label.StartsWith("Vs"));return l==null?double.NaN:Rcdc.Num(l.Value);}
 public static double PhiVc(SlabBlock b){var l=b.Lines.FirstOrDefault(x=>x.Label.StartsWith("Nominal Shear"));return l==null?double.NaN:Rcdc.Num(l.Value);}
 public double SteelRatio{get{var r=Steel.Select(b=>AsReq(b)/AsProv(b)).Where(x=>!double.IsNaN(x)&&!double.IsInfinity(x)).ToList();return r.Count>0?r.Max():double.NaN;}}
 public double ShearRatio{get{var r=Shear.Select(b=>Vu(b)/PhiVc(b)).Where(x=>!double.IsNaN(x)&&!double.IsInfinity(x)).ToList();return r.Count>0?r.Max():double.NaN;}}
}
sealed class SlabProject {
 public readonly Dictionary<string,string> Header=new Dictionary<string,string>();public readonly List<string> Notes=new List<string>();
 public readonly List<string[]> Terms=new List<string[]>(),CodeReferences=new List<string[]>();public readonly List<RcdcSlab> Slabs=new List<RcdcSlab>();
 public readonly List<RcdcFile> Files=new List<RcdcFile>();public string Code="";public bool Empty{get{return Slabs.Count==0;}}
}
static class RcdcSlabs {
 static string Clean(string s){s=Regex.Replace(s??"",@"<sup>\s*(\d)\s*</sup>",m=>"⁰¹²³⁴⁵⁶⁷⁸⁹"[m.Groups[1].Value[0]-'0'].ToString(),RegexOptions.IgnoreCase);s=Regex.Replace(s,"&nbsp;?"," ",RegexOptions.IgnoreCase);
  /* only a known HTML tag starts a tag (Rcdc.TagRx): "Vu<φVc", "Mu<Mn", "Vu<Vc" are text */s=WebUtility.HtmlDecode(WebUtility.HtmlDecode(Rcdc.TagRx.Replace(s," "))).Replace('\u00a0',' ');s=Regex.Replace(s,@"\s*x10⁶"," ×10⁶");return Rcdc.Dia(Regex.Replace(s,@"\s+"," ").Trim());}
 /* every <tr> in document order with the text of its own cells (a nested table's rows follow as their own rows) */
 internal static List<string[]> Rows(string html){var t=Regex.Replace(html??"",@"<(style|script)\b.*?</\1>","",RegexOptions.Singleline|RegexOptions.IgnoreCase);var rows=new List<string[]>();
  var chunks=Regex.Split(t,@"<tr\b[^>]*>",RegexOptions.IgnoreCase);for(int i=1;i<chunks.Length;i++){var cells=Regex.Split(chunks[i],@"<t[dh]\b[^>]*>",RegexOptions.IgnoreCase).Skip(1).Select(Clean).ToArray();if(cells.Any(c=>c!=""))rows.Add(cells);}
  return rows;}
 internal static bool IsSlab(string html){return html!=null&&html.IndexOf("SLAB DESIGN CALCULATIONS",StringComparison.OrdinalIgnoreCase)>=0;}
 internal static void Read(SlabProject p,string path){var html=File.ReadAllText(path);Parse(p,html);p.Files.Add(new RcdcFile{Path=path,Name=Path.GetFileName(path),Title="Slab design calculations",Size=new FileInfo(path).Length,Tables=0});}
 static bool Op(string c){return c=="="||c==">"||c=="<"||c==">="||c=="<=";}
 /* statements of a calculation row: "label = value unit" (a row may hold two); a row without its own label continues the line above */
 static List<SlabLine> Statements(string[] r){var list=new List<SlabLine>();var ops=new List<int>();for(int i=0;i<r.Length;i++)if(Op(r[i]))ops.Add(i);
  for(int k=0;k<ops.Count;k++){int o=ops[k],next=k+1<ops.Count?ops[k+1]:r.Length+1;string label=o>0?r[o-1]:"";if(k>0&&o-1<=ops[k-1]+1)label="";
   string val=o+1<r.Length?r[o+1]:"";string unit=o+2<r.Length&&o+2<next-1?r[o+2]:"";if(ops.Count==1&&o+2<r.Length)unit=string.Join(" ",r.Skip(o+2).Where(c=>c!=""));
   list.Add(new SlabLine{Label=label,Op=r[o],Value=val,Unit=unit});}
  return list;}
 internal static void Parse(SlabProject p,string html){var rows=Rows(html);RcdcSlab slab=null;SlabBlock block=null;string mode="";bool grid=false;
  foreach(var r0 in rows){var r=r0.ToArray();var filled=r.Where(c=>c!="").ToList();string c0=r[0];
   if(c0.StartsWith("Slab No",StringComparison.OrdinalIgnoreCase)){slab=new RcdcSlab{Mark=filled.Count>1?filled[1]:"S"+(p.Slabs.Count+1)};p.Slabs.Add(slab);block=null;grid=false;mode="slab";continue;}
   if(slab==null){/* the report head: project data, notes, definitions, code references */
    if(r.Length>=3&&r[1]==":"&&!Regex.IsMatch(c0,@"^\d+\.$")){p.Header[c0]=r[2];continue;}
    if(c0.StartsWith("NOTES",StringComparison.OrdinalIgnoreCase)){mode="notes";continue;}if(c0.StartsWith("Definitions",StringComparison.OrdinalIgnoreCase)){mode="terms";continue;}
    if(c0.StartsWith("Code References",StringComparison.OrdinalIgnoreCase)){mode="code";continue;}
    if(mode=="code"&&filled.Count==1&&p.Code==""&&!Regex.IsMatch(c0,@"^\d+\.$")){p.Code=filled[0];continue;}
    if(mode=="notes"&&Regex.IsMatch(c0,@"^\d+\.$")&&filled.Count>=2){p.Notes.Add(filled[1]);continue;}
    if(mode=="terms"&&Regex.IsMatch(c0,@"^\d+\.$")&&r.Length>=4){p.Terms.Add(new[]{r[1],r[3]});continue;}
    if(mode=="code"&&Regex.IsMatch(c0,@"^\d+\.$")&&r.Length>=4){p.CodeReferences.Add(new[]{r[1],r[3]});continue;}
    continue;}
   /* the slab data (label = value unit) up to the moment table or the design */
   if(block==null&&!grid&&r.Length>=3&&r[1]=="="&&c0!=""){slab.Data.Add(new KeyValuePair<string,string>(c0,(r[2]+(r.Length>3&&r[3]!=""?" "+r[3]:"")).Trim()));continue;}
   if(block==null&&c0==""&&filled.Contains("Short Span")){grid=true;continue;}
   bool title=filled.Count==1&&c0!=""&&!Op(c0);
   if(title&&(c0.StartsWith("Design Moments")||c0=="Design")){grid=false;block=new SlabBlock{Title="Design moments",Level=1};slab.Blocks.Add(block);continue;}
   if(title&&c0=="Moments:"&&block!=null&&block.Level==1)continue;
   if(title&&c0.StartsWith("Shear Check")){grid=false;block=new SlabBlock{Title="Shear check",Level=1};slab.Blocks.Add(block);continue;}
   if(grid){slab.Grid.Add(r);continue;}
   if(title){string t=c0.Trim();/* a title split over two rows ("... at" + "Continuous Support -") */
    if(block!=null&&block.Level==2&&block.Lines.Count==0){block.Title=(block.Title+" "+t).Trim();continue;}
    if(t=="-"&&block!=null&&block.Lines.Count==0)continue;
    block=new SlabBlock{Title=t,Level=2};slab.Blocks.Add(block);continue;}
   if(block==null){block=new SlabBlock{Title="Design",Level=2};slab.Blocks.Add(block);}
   foreach(var s in Statements(r)){var last=block.Lines.LastOrDefault();if(s.Label==""&&last!=null){last.More.Add((s.Op+" "+s.Value+(s.Unit!=""?" "+s.Unit:"")).Trim());continue;}block.Lines.Add(s);}}
  foreach(var s in p.Slabs)foreach(var b in s.Blocks)b.Title=Regex.Replace(b.Title,@"\s*[-:]\s*$","").Trim();}
}
static class SlabReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(fmt,Ci);}
 static readonly Color Ink=Color.FromArgb(34,40,49),Muted=Color.FromArgb(90,98,110),Steel=Color.FromArgb(40,110,160),Top=Color.FromArgb(192,72,40),Bad=Color.FromArgb(255,230,226);
 static void T(Graphics g,string s,float x,float y,float w,float h,float size=7,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,h,size,bold,c);}
 /* which part of the slab a design block is */
 internal static string Part(SlabBlock b){string t=b.Title.ToLowerInvariant();if(t.Contains("short span")&&t.Contains("positive"))return "SB";if(t.Contains("short span")&&t.Contains("negative"))return "ST";
  if(t.Contains("long span")&&t.Contains("positive"))return "LB";if(t.Contains("long span")&&t.Contains("negative"))return "LT";if(t.Contains("distribution")||t.Contains("other sections"))return "D";return "";}
 static string PartName(string k){switch(k){case "SB":return "Short span, bottom (midspan)";case "ST":return "Short span, top (support)";case "LB":return "Long span, bottom (midspan)";case "LT":return "Long span, top (support)";case "D":return "Distribution / minimum steel";}return "";}
 static string BarsOf(RcdcSlab s,string k){var b=s.Steel.FirstOrDefault(x=>Part(x)==k);return b==null?"-":Short(RcdcSlab.Bars(b));}
 static string Short(string bars){return Regex.Replace(bars??"",@"\s*C/C\s*$","",RegexOptions.IgnoreCase).Replace(" @ ","@");}
 static string Describe(RcdcSlab s){return "Level "+s.Value("Level")+"  ·  "+(s.TwoWay?"two-way":"one-way")+(s.Value("End Conditions")!=""?" ("+s.Value("End Conditions").ToLowerInvariant()+")":"")+"  ·  "+F(s.H,"0")+" mm thick  ·  Lx "+F(s.Lx,"0.000")+" m × Ly "+F(s.Ly,"0.000")+" m";}
 internal static RichReport Build(SlabProject p){var rep=new RichReport("SLAB DESIGN REPORT (STAAD / RCDC)"){Compact=true,GroupRoom=450};/* a slab starts on the page only with room for its title, data and plan */int sec=0;
  var contents=new List<string[]>{new[]{"1","Project and basis","design code, sources, method, terms"},new[]{"2","Summary of results","every slab: spans, thickness, reinforcement, steel and shear ratios"},
   new[]{"3","Design calculations","by slab group, then slab: data, plan and section of the reinforcement, moments, RCDC calculation, checks"}};
  rep.Table(new[]{"No.","Contents","Covers"},contents,new float[]{6,34,60});
  /* 1 basis */
  rep.SideTab("BASIS");rep.Heading(++sec+"  PROJECT AND BASIS").Paragraph("This report sets out the design of the reinforced concrete slabs of the structure from the STAAD.Pro analysis and the RCDC slab design to "+(p.Code!=""?p.Code:"NSCP 2015")+". Every load, moment, area of steel and shear value is the value RCDC reported in its slab design calculations; the plans and sections illustrate them.");
  var basis=new List<string[]>();foreach(var k in new[]{"Project Name","Client Name","Engineer Name","Design File","Analysis File","Analysis Last Modified"}){string v;if(p.Header.TryGetValue(k,out v))basis.Add(new[]{k,v});}
  basis.Add(new[]{"Design code",p.Code!=""?p.Code:(p.Slabs.Select(s=>s.Value("Design Code")).FirstOrDefault(v=>v!="")??"-")});basis.Add(new[]{"Slabs",p.Slabs.Count.ToString(Ci)});
  basis.Add(new[]{"Two-way / one-way",p.Slabs.Count(s=>s.TwoWay)+" / "+p.Slabs.Count(s=>!s.TwoWay)});ColumnReport.Pairs(rep,basis);
  rep.Paragraph("Method: strength design (NSCP 2015 Chapter 4). Two-way slabs on beams are designed by the direct design method of 408.10: the total static moment of each span is distributed to the negative and positive sections and to the column and middle strips with the beam stiffness ratio αf; one-way slabs use the moment and shear coefficients of 406.5. The steel of each section is checked against the required area and the minimum of 407.6.1 / 408.6.1, and the one-way shear of each span against φVc (422.5).");
  if(p.Notes.Count>0){rep.Paragraph("1.1  Notes",false,true);rep.Table(new[]{"No.","Note"},p.Notes.Select((n,i)=>new[]{(i+1).ToString(Ci),n}),new float[]{6,94});}
  if(p.Terms.Count>0){rep.Paragraph("1.2  Definitions of terms",false,true);var rows=new List<string[]>();for(int i=0;i<p.Terms.Count;i+=2)rows.Add(new[]{p.Terms[i][0],p.Terms[i][1],i+1<p.Terms.Count?p.Terms[i+1][0]:"",i+1<p.Terms.Count?p.Terms[i+1][1]:""});
   rep.Table(new[]{"Term","Meaning","Term","Meaning"},rows,new float[]{10,40,10,40});}
  if(p.CodeReferences.Count>0){rep.Paragraph("1.3  Code references",false,true);rep.Table(new[]{"Item","Definition","NSCP 2015 clause / table"},CodeTerms.Rows(p.CodeReferences),new float[]{38,44,18});}
  /* 2 summary */
  /* no forced page breaks before the summary and the design calculations: each heading keeps with what follows it (owner, 7 December 2026, "sayang yung space") */rep.SideTab("SUMMARY");rep.Heading(++sec+"  SUMMARY OF RESULTS");
  bool grouped=p.Slabs.Any(x=>x.Group!="");var ordered=SlabGroups.Ordered(p).SelectMany(x=>x.Value).ToList();
  var sum=ordered.Select(s=>{double sr=s.SteelRatio,vr=s.ShearRatio;bool bad=sr>1||vr>1,unread=double.IsNaN(sr)||double.IsNaN(vr);return new[]{s.Group,s.Mark,s.Value("Level"),F(s.Lx,"0.00")+" × "+F(s.Ly,"0.00"),F(s.H,"0"),s.TwoWay?"2-way":"1-way",
    BarsOf(s,"SB"),BarsOf(s,"ST"),s.TwoWay?BarsOf(s,"LB"):"-",s.TwoWay?BarsOf(s,"LT"):"-",BarsOf(s,"D"),F(sr,"0.00"),F(vr,"0.00"),bad?"NOT OK":unread?"not read":"OK"};}).ToList();
  var heads=new[]{"Group","Slab","Level","Lx × Ly (m)","h (mm)","Span","Short bot.","Short top","Long bot.","Long top","Distrib.","As req / prov","Vu / φVc","Status"};var ws=new float[]{8,6,8,10,6,6,9,9,9,9,9,7,7,6};
  if(!grouped){sum=sum.Select(x=>x.Skip(1).ToArray()).ToList();heads=heads.Skip(1).ToArray();ws=ws.Skip(1).ToArray();}
  rep.Table(heads,sum,ws,x=>x[x.Length-1]!="OK"?Bad:(Color?)null);
  /* 11 pt a slab so the marks never touch, in parts of up to 50 slabs so a figure never runs past the page footer (owner, 8 December 2026:
     "paki check lahat ng reports if may ganiyan cases") */
  {const int per=50;int parts=(p.Slabs.Count+per-1)/per;for(int pi=0;pi<parts;pi++){var part=p.Slabs.Skip(pi*per).Take(per).ToList();
    rep.Figure(Math.Max(90,30+part.Count*11f),(g,r)=>DrawOverview(g,r,part),"Largest As required / As provided and Vu / φVc of each slab (1.00 = capacity)"+(parts>1?" ("+(pi+1)+" of "+parts+")":""));}}
  /* 3 design: the section on a new page, then the groups run on with a clear space before each (owner, 30 November 2026: "huwag mong istart sa new
     page per group ... lagyan mo ng enough space"); a title with too little room left starts the next page. Slabs the owner grouped (owner: "i group yung
     slabs like 2S-001 tapos iseselect ko lahat ng slabs na under dito"; "iarrange ni app") come group by group, sorted by group name, each slab a numbered
     sub title under its group; slabs not grouped follow, each as its own group */
  bool first=true;int gi=0;foreach(var grp in SlabGroups.Ordered(p)){gi++;var list=grp.Value;string head=grp.Key!=""?grp.Key:list[0].Mark;
   if(first){rep.SideTab(head).Heading(++sec+"  DESIGN CALCULATIONS");first=false;}else rep.Space().SideTab(head);
   if(grp.Key==""){rep.GroupTitle(sec+"."+gi+"  "+list[0].Mark+"\n"+Describe(list[0]));inGroup=false;Body(rep,list[0]);continue;}
   var gov=SlabGroups.Governing(list);rep.GroupTitle(sec+"."+gi+"  "+grp.Key+"\n"+DescribeGroup(list,gov));
   if(list.Count>1)rep.Table(new[]{"Slab","Level","Lx × Ly (m)","h (mm)","Short bot.","Short top","Long bot.","Long top","Distrib.","As req / prov","Vu / φVc","Note"},
    list.Select(x=>new[]{x.Mark,x.Value("Level"),F(x.Lx,"0.00")+" × "+F(x.Ly,"0.00"),F(x.H,"0"),BarsOf(x,"SB"),BarsOf(x,"ST"),x.TwoWay?BarsOf(x,"LB"):"-",x.TwoWay?BarsOf(x,"LT"):"-",BarsOf(x,"D"),F(x.SteelRatio,"0.00"),F(x.ShearRatio,"0.00"),x==gov?"governing":""}).ToList(),
    new float[]{7,7,11,6,9,9,9,9,9,7,7,10},x=>x[11]=="governing"?Color.FromArgb(232,242,238):(Color?)null);
   int li=0;inGroup=true;foreach(var x in list){li++;if(li>1)rep.Space(14);rep.SubTitle(sec+"."+gi+"."+li+"  "+x.Mark+"  ·  "+Describe(x));Body(rep,x);}inGroup=false;}
  return rep;}
 /* one slab: data, plan and section, checks, moments, RCDC calculation */
 static void Body(RichReport rep,RcdcSlab s){ColumnReport.Pairs(rep,s.Data.Where(kv=>kv.Key!="Design Code").Select(kv=>new[]{kv.Key,kv.Value}).ToList());
  rep.Figure(215,(g,r)=>{DrawPlan(g,new RectangleF(r.X,r.Y,r.Width*0.56f,r.Height),s);DrawSection(g,new RectangleF(r.X+r.Width*0.58f,r.Y,r.Width*0.42f,r.Height),s);},
   "Plan of "+s.Mark+" with the reinforcement of each section (bottom bars solid, top bars at the supports dashed; CS column strips shaded) and a section at a support, to scale");
  Checks(rep,s);Moments(rep,s);Calculation(rep,s);}
 /* part titles: light-band sub titles for a slab on its own; under a slab of a group (already a sub title) bold lines, one level lower */
 static bool inGroup;static void PartTitle(RichReport rep,string t){if(inGroup)rep.Paragraph(t,false,true);else rep.SubTitle(t);}
 static string DescribeGroup(List<RcdcSlab> list,RcdcSlab gov){var levels=list.Select(x=>x.Value("Level")).Where(v=>v!="").Distinct().ToList();var hs=list.Select(x=>F(x.H,"0")).Distinct().ToList();
  return (list.Count==1?"Slab ":"Slabs ")+string.Join(", ",list.Select(x=>x.Mark))+"  ·  "+(levels.Count==1?"Level "+levels[0]:"Levels "+string.Join(", ",levels))+"  ·  "+string.Join(" / ",hs)+" mm thick"+(list.Count>1?"  ·  governing "+gov.Mark:"");}
 /* the RCDC moment distribution table of a two-way slab: per side (beams, adjacent slabs) and per span */
 static void Moments(RichReport rep,RcdcSlab s){if(s.Grid.Count==0)return;var sides=new List<string[]>();var spans=new List<string[]>();string group="";string[] ratioHead=null;
  foreach(var r in s.Grid){var f=r.Where(c=>c!="").ToList();if(f.Count==0)continue;
   if(r.Length==1||f.Count==1&&r[0]!=""){group=r[0];continue;}if(r[0]==""&&f.Contains("Side1"))continue;
   if(r[0]==""&&ratioHead==null&&f.Count==2&&!Regex.IsMatch(f[0],@"^-?\d")){ratioHead=f.ToArray();continue;}
   if(r[0]==""&&ratioHead!=null){spans.Add(new[]{ratioHead[0]+" (short), "+ratioHead[1]+" (long)",f[0],f.Count>1?f[1]:""});ratioHead=null;continue;}
   string name=Regex.Replace(r[0],@"mm\s*4\s*\)\s*x10\s*6","mm⁴) ×10⁶");
   if(r.Length>=5)spans.Add(new[]{(group!=""?group+": ":"")+name+" (side 1 / side 2)",r[1]+" / "+r[2],r[3]+" / "+r[4]});
   else spans.Add(new[]{(group=="Bottom"||group=="Top"?group+": ":"")+name,r.Length>1?r[1]:"",r.Length>2?r[2]:""});}
  PartTitle(rep,"Moment distribution (direct design method, NSCP 408.10)");
  if(spans.Count>0)rep.Table(new[]{"Item","Short span","Long span"},spans,new float[]{50,25,25});}
 /* RCDC's calculation as a calculation sheet: lettered blocks, two items a row, long ones on a full row */
 static void Calculation(RichReport rep,RcdcSlab s){var kv=new List<string[]>();string[] half=null;int h1=0,h2=0;
  foreach(var b in s.Blocks){if(b.Level==1){kv.Add(new[]{"\u0001"+(char)('A'+h1++)+".  "+b.Title});h2=0;half=null;}
   else{kv.Add(new[]{"\u0002"+(h1>0?(char)('A'+h1-1)+"."+(++h2)+"  ":"")+b.Title});half=null;}
   foreach(var l in b.Lines){string text=(l.Op!="="?l.Op+" ":"")+l.Text;if(l.Op=="="&&l.More.Count>0&&!Regex.IsMatch(l.Value,@"^-?\d"))text=l.Text;
    if(l.Label.Length>40||text.Length>34||l.Label==""){kv.Add(new[]{"\t"+l.Label+" "+(l.Op)+" "+text});half=null;continue;}
    if(half!=null){half[2]=l.Label;half[3]=text;half=null;}else{half=new[]{l.Label,text,"",""};kv.Add(half);}}}
  if(kv.Count>0){PartTitle(rep,"Design calculation (RCDC)");rep.Sheet(kv,new float[]{30,20,30,20});}}
 static void Checks(RichReport rep,RcdcSlab s){var rows=new List<string[]>();
  foreach(var b in s.Steel){double req=RcdcSlab.AsReq(b),prov=RcdcSlab.AsProv(b);double q=req/prov;string k=Part(b);rows.Add(new[]{"Steel: "+(k!=""?PartName(k):b.Title)+", "+Short(RcdcSlab.Bars(b)),F(req,"0.0")+" mm²/m",F(prov,"0.0")+" mm²/m",F(q,"0.000"),q<=1?"OK":"NOT OK"});}
  foreach(var b in s.Shear){double vu=RcdcSlab.Vu(b),pv=RcdcSlab.PhiVc(b);double q=vu/pv;rows.Add(new[]{"One-way shear"+(b.Title!=""&&b.Title!="Shear check"?", "+b.Title.ToLowerInvariant():""),F(vu,"0.00")+" kN",F(pv,"0.00")+" kN",F(q,"0.000"),q<=1?"OK":"NOT OK"});}
  if(rows.Count>0){PartTitle(rep,"Checks");rep.Table(new[]{"Check","Demand","Capacity","Ratio","Result"},rows,new float[]{46,14,14,12,14},x=>x[4]!="OK"?Bad:(Color?)null);}}
 /* summary bars: largest steel and shear ratios of each slab */
 static void DrawOverview(Graphics g,RectangleF r,List<RcdcSlab> slabs){if(slabs.Count==0)return;float row=Math.Min(11,(r.Height-20)/slabs.Count),x0=r.X+40,w=(r.Width-90)/2-10;
  T(g,"As required / As provided",x0,r.Y,w,10,7,true,Ink);T(g,"Vu / φVc",x0+w+30,r.Y,w,10,7,true,Ink);
  for(int i=0;i<slabs.Count;i++){var s=slabs[i];float y=r.Y+14+i*row;T(g,s.Mark,r.X,y-1,38,row,7,false,Ink);
   foreach(var part in new[]{0,1}){double v=part==0?s.SteelRatio:s.ShearRatio;float bx=x0+part*(w+30);using(var bg=new SolidBrush(Color.FromArgb(234,237,241)))g.FillRectangle(bg,bx,y+1,w,row-3);
    if(!double.IsNaN(v)){float bw=(float)Math.Min(1.2,v)/1.2f*w;using(var b=new SolidBrush(v>1?Color.FromArgb(192,48,40):v>0.9?Color.FromArgb(214,140,24):Color.FromArgb(32,128,96)))g.FillRectangle(b,bx,y+1,bw,row-3);T(g,F(v,"0.00"),bx+w+2,y-1,30,row,7,false,Ink);}
    using(var pen=new Pen(Ink,0.6f){DashStyle=DashStyle.Dot}){float cx=bx+w/1.2f;g.DrawLine(pen,cx,y,cx,y+row);}}}}
 /* plan of the panel to scale: long span across, beams on the four sides at their widths, column strips shaded, bottom bars (solid) in the middle
    of each span, top bars (dashed) from each supported edge over 0.3 Ln (the usual cut-off of top bars), bar marks with RCDC's bars */
 static void DrawPlan(Graphics g,RectangleF r,RcdcSlab s){double lx=s.Lx*1000,ly=s.Ly*1000;if(!(lx>0)||!(ly>0)){T(g,"Spans not read",r.X,r.Y,r.Width,12);return;}
  var sides=SideValues(s,"B (mm)");var adj=SideValues(s,"Thk (mm)");
  float pad=46;float sc=(float)Math.Min((r.Width-2*pad)/ly,(r.Height-2*pad-6)/lx);float W=(float)(ly*sc),H=(float)(lx*sc);float ox=r.X+(r.Width-W)/2,oy=r.Y+pad-6+(r.Height-2*pad-H)/2;
  using(var fill=new SolidBrush(Color.FromArgb(240,242,245)))g.FillRectangle(fill,ox,oy,W,H);
  if(s.TwoWay){float cs=(float)(Math.Min(lx,ly)/4*sc);using(var b=new SolidBrush(Color.FromArgb(70,200,210,222))){g.FillRectangle(b,ox,oy,W,cs);g.FillRectangle(b,ox,oy+H-cs,W,cs);g.FillRectangle(b,ox,oy,cs,H);g.FillRectangle(b,ox+W-cs,oy,cs,H);}
   T(g,"CS",ox+W-18,oy+H-11,20,9,6,false,Muted);}
  /* beams: short span sides 1 / 2 carry the long edges (top / bottom here), long span sides 1 / 2 the short edges (left / right) */
  using(var beam=new SolidBrush(Color.FromArgb(200,206,214))){Action<int,RectangleF> draw=(i,rr)=>{g.FillRectangle(beam,rr);};
   float b0=Bw(sides,0,sc),b1=Bw(sides,1,sc),b2=Bw(sides,2,sc),b3=Bw(sides,3,sc);
   draw(0,new RectangleF(ox-b2,oy-b0,W+b2+b3,b0));draw(1,new RectangleF(ox-b2,oy+H,W+b2+b3,b1));draw(2,new RectangleF(ox-b2,oy,b2,H));draw(3,new RectangleF(ox+W,oy,b3,H));}
  using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,ox,oy,W,H);
  string[] adjText=new string[4];for(int i=0;i<4;i++)adjText[i]=adj!=null&&i<adj.Length&&Rcdc.Num(adj[i])>0?"adjacent slab "+adj[i]+" mm":"edge";
  T(g,adjText[0],ox,oy-22,W,9,6,false,Muted);T(g,adjText[1],ox,oy+H+12,W,9,6,false,Muted);
  /* bars */
  var sb=s.Steel.FirstOrDefault(b=>Part(b)=="SB");var st=s.Steel.FirstOrDefault(b=>Part(b)=="ST");var lb=s.Steel.FirstOrDefault(b=>Part(b)=="LB");var lt=s.Steel.FirstOrDefault(b=>Part(b)=="LT");var d=s.Steel.FirstOrDefault(b=>Part(b)=="D");
  using(var bot=new Pen(Steel,1.1f))using(var top=new Pen(Top,1.1f){DashStyle=DashStyle.Dash}){
   /* short span bars run across the short span (vertical here) */
   if(sb!=null)for(int i=-2;i<=2;i++){float x=ox+W/2+i*7;g.DrawLine(bot,x,oy+2,x,oy+H-2);}
   if(lb!=null||(!s.TwoWay&&d!=null))for(int i=-2;i<=2;i++){float y=oy+H/2+i*7;g.DrawLine(bot,ox+2,y,ox+W-2,y);}
   float ts=(float)(0.3*lx*sc);if(st!=null)foreach(float x in new[]{ox+W*0.3f,ox+W*0.3f+7,ox+W*0.7f,ox+W*0.7f+7}){g.DrawLine(top,x,oy-2,x,oy+ts);g.DrawLine(top,x,oy+H+2,x,oy+H-ts);}
   float tl=(float)(0.3*ly*sc);if(lt!=null)foreach(float y in new[]{oy+H*0.3f,oy+H*0.3f+7,oy+H*0.7f,oy+H*0.7f+7}){g.DrawLine(top,ox-2,y,ox+tl,y);g.DrawLine(top,ox+W+2,y,ox+W-tl,y);}}
  /* short marks on the plan; the bars themselves are listed in the legend beside it */
  if(sb!=null)Tag(g,"B1",ox+W/2+18,oy+H*0.66f,24,Steel);
  if(lb!=null)Tag(g,"B2",ox+W*0.12f,oy+H/2+16,24,Steel);else if(!s.TwoWay&&d!=null)Tag(g,"D",ox+W*0.12f,oy+H/2+16,24,Steel);
  if(st!=null)Tag(g,"T1",ox+W*0.3f+11,oy+5,24,Top);
  if(lt!=null)Tag(g,"T2",ox+5,oy+H*0.3f-11,24,Top);
  /* dimensions */
  using(var dim=new Pen(Muted,0.6f)){float yd=oy+H+(float)(Bw(sides,1,sc))+22;g.DrawLine(dim,ox,yd,ox+W,yd);g.DrawLine(dim,ox,yd-3,ox,yd+3);g.DrawLine(dim,ox+W,yd-3,ox+W,yd+3);
   float xd=ox-(float)Bw(sides,2,sc)-10;g.DrawLine(dim,xd,oy,xd,oy+H);g.DrawLine(dim,xd-3,oy,xd+3,oy);g.DrawLine(dim,xd-3,oy+H,xd+3,oy+H);
   T(g,"Ly = "+F(s.Ly,"0.000")+" m (long span)",ox,yd+2,W,9,6,false,Ink);
   var st2=g.Save();g.TranslateTransform(xd-12,oy+H/2+40);g.RotateTransform(-90);T(g,"Lx = "+F(s.Lx,"0.000")+" m",0,0,90,9,6,false,Ink);g.Restore(st2);}
  T(g,"Plan "+s.Mark+(s.TwoWay?"":" (one-way: main bars across the short span)"),r.X,r.Y,r.Width,10,7,true,Ink);}
 static void Tag(Graphics g,string text,float x,float y,float w,Color c){using(var f=ReportPaperScope.MakeFont(6f,FontStyle.Bold,GraphicsUnit.Point)){var size=g.MeasureString(text,f);using(var b=new SolidBrush(Color.FromArgb(235,255,255,255)))g.FillRectangle(b,x-1,y,Math.Min(w,size.Width)+2,size.Height);}
  T(g,text,x,y,w+20,10,6,true,c);}
 static float Bw(string[] v,int i,float sc){double b=v!=null&&i<v.Length?Rcdc.Num(v[i]):double.NaN;return double.IsNaN(b)||b<=0?2f:(float)Math.Max(2,b*sc);}
 /* the four side values of a row of the moment table (short side 1, short side 2, long side 1, long side 2) */
 static string[] SideValues(RcdcSlab s,string name){var r=s.Grid.FirstOrDefault(x=>x.Length>=5&&x[0].StartsWith(name));return r==null?null:new[]{r[1],r[2],r[3],r[4]};}
 /* a section across the short span at a support, to scale: the supporting beam, the slab, the top bars over 0.3 Ln with a hook into the beam,
    the bottom bars into the support, the bars of the other direction as dots, the cover */
 static void DrawSection(Graphics g,RectangleF r,RcdcSlab s){double h=s.H,cover=s.Num("Clear Cover");if(double.IsNaN(cover))cover=20;if(!(h>0)){T(g,"Thickness not read",r.X,r.Y,r.Width,12);return;}
  var bw=SideValues(s,"B (mm)");var bd=SideValues(s,"D (mm)");double B=bw!=null?Rcdc.Num(bw[0]):300,D=bd!=null?Rcdc.Num(bd[0]):Math.Max(450,3*h);if(double.IsNaN(B)||B<=0)B=300;if(double.IsNaN(D)||D<=h)D=Math.Max(h+200,450);
  double lx=s.Lx*1000,len=Math.Min(lx*0.45,B/2+0.3*lx+300);if(!(len>0))len=1500;double topLen=0.3*(lx>0?lx:3000);
  float pad=24;float sc=(float)Math.Min((r.Width-pad*2)/len,(r.Height-60)/D);float ox=r.X+pad,oy=r.Y+30;
  Func<double,double,PointF> P=(x,y)=>new PointF(ox+(float)(x*sc),oy+(float)(y*sc));
  using(var conc=new SolidBrush(Color.FromArgb(236,238,241))){g.FillRectangle(conc,ox,oy,(float)(len*sc),(float)(h*sc));g.FillRectangle(conc,ox,oy,(float)(B*sc),(float)(D*sc));}
  using(var pen=new Pen(Ink,0.9f)){var pts=new[]{P(0,0),P(len,0),P(len,h),P(B,h),P(B,D),P(0,D),P(0,0)};g.DrawLines(pen,pts);}
  using(var brk=new Pen(Muted,0.7f)){var a=P(len,0);var b=P(len,h);g.DrawLines(brk,new[]{new PointF(a.X,a.Y-3),new PointF(a.X,a.Y+(b.Y-a.Y)*0.4f),new PointF(a.X-3,a.Y+(b.Y-a.Y)*0.5f),new PointF(a.X+3,a.Y+(b.Y-a.Y)*0.6f),new PointF(b.X,b.Y+3)});}
  var st=s.Steel.FirstOrDefault(b=>Part(b)=="ST");var sb=s.Steel.FirstOrDefault(b=>Part(b)=="SB");var other=s.Steel.FirstOrDefault(b=>Part(b)==(s.TwoWay?"LB":"D"));
  double dia=BarDia(st!=null?RcdcSlab.Bars(st):sb!=null?RcdcSlab.Bars(sb):"",10);float bwid=Math.Max(1.2f,(float)(dia*sc));
  double yt=cover+dia/2,yb=h-cover-dia/2;
  using(var tp=new Pen(Top,bwid){StartCap=LineCap.Round,EndCap=LineCap.Round})using(var bp=new Pen(Steel,bwid){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   if(st!=null){double x0=cover+dia;g.DrawLines(tp,new[]{P(x0,Math.Min(D-cover,h+12*dia)),P(x0,yt),P(Math.Min(len-20,B+topLen),yt)});}
   if(sb!=null){double x0=Math.Max(cover+dia,B-150);g.DrawLine(bp,P(x0,yb),P(len-10,yb));}}
  double sp=Spacing(other!=null?RcdcSlab.Bars(other):"");if(double.IsNaN(sp)||sp<50)sp=200;double od=BarDia(other!=null?RcdcSlab.Bars(other):"",10);float rr=Math.Max(1.1f,(float)(od*sc/2));
  using(var dot=new SolidBrush(Color.FromArgb(150,40,40)))for(double x=B+sp/2;x<len-20;x+=sp){var q=P(x,yb-dia/2-od/2);g.FillEllipse(dot,q.X-rr,q.Y-rr,2*rr,2*rr);if(st!=null&&x<B+topLen){var t=P(x,yt+dia/2+od/2);g.FillEllipse(dot,t.X-rr,t.Y-rr,2*rr,2*rr);}}
  T(g,"Section at a support (short span)",r.X,r.Y,r.Width,10,7,true,Ink);
  if(st!=null)T(g,"T1 "+Short(RcdcSlab.Bars(st))+", 0.3 Ln = "+F(topLen,"0")+" mm",P(B,0).X+4,oy-12,r.Width-(float)(B*sc)-10,10,6,true,Top);
  if(sb!=null)T(g,"B1 "+Short(RcdcSlab.Bars(sb))+" into the support",P(B,0).X+4,P(0,h).Y+3,r.Width-(float)(B*sc)-10,10,6,true,Steel);
  if(other!=null)T(g,(s.TwoWay?"B2 ":"D ")+Short(RcdcSlab.Bars(other))+" (other direction)",P(B,0).X+4,P(0,h).Y+13,r.Width-(float)(B*sc)-10,10,6,false,Color.FromArgb(150,40,40));
  T(g,"h = "+F(h,"0")+" mm, clear cover "+F(cover,"0")+" mm",P(B,0).X+4,P(0,h).Y+25,r.Width-(float)(B*sc)-10,10,6,false,Ink);
  T(g,"beam "+F(B,"0")+" × "+F(D,"0"),ox,P(0,D).Y+3,(float)(B*sc)+60,10,6,false,Muted);
  /* legend of the bars of the plan */
  var items=new List<Tuple<string,string,Color,bool>>();Action<string,string,bool,Color> add=(k,mark,dashed,c)=>{var b=s.Steel.FirstOrDefault(x=>Part(x)==k);if(b!=null)items.Add(Tuple.Create(mark,Short(RcdcSlab.Bars(b))+"  "+Legend(k),c,dashed));};
  add("SB","B1",false,Steel);add("LB","B2",false,Steel);add("D",s.TwoWay?"D":"D",false,Steel);add("ST","T1",true,Top);add("LT","T2",true,Top);
  float ly0=Math.Max(P(0,D).Y+18,r.Y+r.Height*0.55f);for(int i=0;i<items.Count;i++){float y=ly0+i*12;using(var pen=new Pen(items[i].Item3,1.3f){DashStyle=items[i].Item4?DashStyle.Dash:DashStyle.Solid})g.DrawLine(pen,r.X+4,y+5,r.X+22,y+5);
   T(g,items[i].Item1,r.X+26,y,20,10,6,true,items[i].Item3);T(g,items[i].Item2,r.X+44,y,r.Width-48,10,6,false,Ink);}
  if(s.TwoWay)T(g,"CS = column strips (shaded), 0.25 × min(Lx, Ly) at each edge; top bars drawn over 0.3 Ln",r.X+4,ly0+items.Count*12+2,r.Width-8,20,6,false,Muted);}
 static string Legend(string k){switch(k){case "SB":return "short span bottom (M1)";case "ST":return "short span top (M2)";case "LB":return "long span bottom (M3)";case "LT":return "long span top (M4)";case "D":return "distribution / minimum";}return "";}
 static string Moment(string k){switch(k){case "SB":return "M1";case "ST":return "M2";case "LB":return "M3";case "LT":return "M4";}return "";}
 static double BarDia(string bars,double fallback){var m=Regex.Match(bars??"",@"[#Ø](\d+)");return m.Success?double.Parse(m.Groups[1].Value,Ci):fallback;}
 static double Spacing(string bars){var m=Regex.Match(bars??"",@"@\s*(\d+(?:\.\d+)?)");return m.Success?double.Parse(m.Groups[1].Value,Ci):double.NaN;}
}
/* slab groups (owner, 30 November 2026: "i group yung slabs like 2S-001 tapos iseselect ko lahat ng slabs na under dito"; "iarrange ni app") */
static class SlabGroups {
 static readonly System.Globalization.CultureInfo Ci=System.Globalization.CultureInfo.InvariantCulture;
 internal static double Ratio(RcdcSlab s){double a=s.SteelRatio,b=s.ShearRatio;if(double.IsNaN(a))a=0;if(double.IsNaN(b))b=0;return Math.Max(a,b);}
 internal static RcdcSlab Governing(List<RcdcSlab> list){return list.OrderByDescending(Ratio).First();}
 /* natural order: 2S-002 before 2S-010, 2S before 10S */
 internal static string SortKey(string name){return Regex.Replace(name??"",@"\d+",m=>m.Value.PadLeft(8,'0')).ToUpperInvariant();}
 /* named groups sorted by name, their slabs in the order read; then the slabs not grouped, one each (key "") */
 internal static List<KeyValuePair<string,List<RcdcSlab>>> Ordered(SlabProject p){var r=new List<KeyValuePair<string,List<RcdcSlab>>>();
  foreach(var g in p.Slabs.Where(x=>x.Group!="").GroupBy(x=>x.Group,StringComparer.OrdinalIgnoreCase).OrderBy(g=>SortKey(g.Key),StringComparer.Ordinal))r.Add(new KeyValuePair<string,List<RcdcSlab>>(g.First().Group,g.ToList()));
  foreach(var x in p.Slabs.Where(x=>x.Group==""))r.Add(new KeyValuePair<string,List<RcdcSlab>>("",new List<RcdcSlab>{x}));return r;}
 static double Level(RcdcSlab s){double v;return double.TryParse(Regex.Match(s.Value("Level"),@"-?\d+(\.\d+)?").Value,System.Globalization.NumberStyles.Float,Ci,out v)?v:0;}
 /* floor number of each slab level: the slab levels from the bottom; the lowest is floor 2 when it is above the ground (> 0.5 m), else floor 1 */
 static Dictionary<double,int> Floors(IEnumerable<RcdcSlab> slabs){var lv=slabs.Select(Level).Select(v=>Math.Round(v,2)).Distinct().OrderBy(v=>v).ToList();var d=new Dictionary<double,int>();int b=lv.Count>0&&lv[0]>0.5?2:1;for(int i=0;i<lv.Count;i++)d[lv[i]]=b+i;return d;}
 /* next free name on the floor of these slabs: <floor>S-<nnn> */
 internal static string NextName(SlabProject p,IEnumerable<RcdcSlab> slabs){var f=Floors(p.Slabs);var first=slabs.FirstOrDefault();int fl=first==null?1:f[Math.Round(Level(first),2)];
  for(int n=1;;n++){string name=fl+"S-"+n.ToString("000",Ci);if(!p.Slabs.Any(x=>string.Equals(x.Group,name,StringComparison.OrdinalIgnoreCase)))return name;}}
 static string Bars(RcdcSlab s,string k){var b=s.Steel.FirstOrDefault(x=>SlabReport.Part(x)==k);return b==null?"":RcdcSlab.Bars(b).Replace(" ","").ToUpperInvariant();}
 /* the app's own arrangement: slabs on one level with the same thickness, span type and reinforcement form one group, named per floor in the order
    read; groups the owner made are kept unless "all" */
 internal static int Auto(SlabProject p,bool all){if(all)foreach(var x in p.Slabs)x.Group="";var f=Floors(p.Slabs);int made=0;
  foreach(var g in p.Slabs.Where(x=>x.Group=="").GroupBy(x=>Math.Round(Level(x),2)+"|"+Math.Round(x.H)+"|"+x.TwoWay+"|"+Bars(x,"SB")+"|"+Bars(x,"ST")+"|"+Bars(x,"LB")+"|"+Bars(x,"LT")+"|"+Bars(x,"D")).ToList()){
   string name=NextName(p,g);foreach(var x in g)x.Group=name;made++;}return made;}
}
}
