using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Net;using System.Text;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Structural Report workspace, columns (owner, 30 November 2026: "ANOTHER WORKSPACE STRUCTURAL REPORT. THIS IS FOR COLUMN REPORT GENERATOR ALL ARE
   INPUTS FROM STAAD. BASED DITO SA MGA FILES GUMAWA NG REPORT NA MAAYOS DETAILED, MAY ILLUSTRATIONS"): the HTML reports that RCDC (STAAD's RC design)
   writes for a column design are read here - Design Summary, Design Calculations, Column Beam Joint Checks, Joint Flexure Check for all
   combinations and Design for all load combinations (also split into parts). The HTML of these files is loose (rows without </tr>, tables
   left open), so the reader keeps a stack of open tables and starts a row at every <tr>. */
sealed class RcdcTable {public readonly List<string[]> Rows=new List<string[]>();}
enum RcdcKind {Unknown,Summary,Calculations,JointChecks,JointFlexure,AllCombinations}
sealed class RcdcFile {public string Path="",Name="",Title="";public RcdcKind Kind;public long Size;public int Tables;}
sealed class RcdcCombo {public string No="",AnalysisNo="",Definition="";}
sealed class RcdcSummaryRow {public string Level="",Size="",Material="",Lc="",AnalysisLc="",Main="",Links="";public double P,Mx,My,Pt,Ratio;}
sealed class RcdcGroup {public string Columns="",Wall="",FrameType="";public readonly List<RcdcSummaryRow> Rows=new List<RcdcSummaryRow>();
 public string Name{get{return Wall!=""?Wall+" / "+Columns:Columns;}}}
/* one column group (or wall) at one level of the Design Calculations: every RCDC table row in order, and the "label = value unit" rows by label */
sealed class RcdcDesign {public string Columns="",Wall="",Level="",Kind="Column";public readonly List<RcdcTable> Tables=new List<RcdcTable>();
 public readonly Dictionary<string,string> Values=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 public string Value(string label){string v;return Values.TryGetValue(label,out v)?v:"";}
 /* the design forces of the "Final Critical Design Forces" block (Pu, Mux, Muy after the slenderness moments); the first Pu / Mux / Muy of the
    report may be another block's (analysis forces, the φPn,max check) */
 public string Final(string label){string v;return Values.TryGetValue("Final "+label,out v)?v:Value(label);}
 public double FinalNumber(string label){return Rcdc.Num(Final(label));}
 /* the "Final Critical Design Forces" block was read (else Final gives the first Pu / Mux / Muy of the report, and the report says so) */
 public bool HasFinal{get{return Values.ContainsKey("Final Pu")||Values.ContainsKey("Final Mux")||Values.ContainsKey("Final Muy");}}
 /* the stability index Q per direction ("D" / "B") of "Check For Stability Index"; NaN when not read */
 public double Q(string dir){string v;return Values.TryGetValue("Q along "+dir,out v)?Rcdc.Num(v):double.NaN;}
 public double Number(string label){return Rcdc.Num(Value(label));}
 public string Name{get{return (Wall!=""?Wall+" / ":"")+Columns;}}}
sealed class RcdcSway {public string Direction="";public readonly List<string[]> Rows=new List<string[]>();}
sealed class RcdcJointBeam {public string Size="",Location="";public double Angle,TopCap,BotCap;}
sealed class RcdcJointShear {public string Direction="",Condition="";public double Ast,VReinf,Vcol,Vj,Bp,Dp,Aj,PhiVn;public string Check="";}
sealed class RcdcJointFlex {public string Lc="";public double PuTop,PuBot,MncTopD,MncBotD,MncD,RatioD,MncTopB,MncBotB,MncB,RatioB;}
sealed class RcdcJoint {public string Column="",Level="",Below="",Above="",SizeBelow="",SizeAbove="",GoverningD="",GoverningB="";
 public double MnbD,MnbB,MncD,MncB;public readonly List<RcdcJointBeam> Beams=new List<RcdcJointBeam>();public readonly List<RcdcJointShear> Shear=new List<RcdcJointShear>();
 public readonly List<RcdcJointFlex> Flexure=new List<RcdcJointFlex>();
 public string Key{get{return Column+"@"+Level;}}
 /* NSCP 2015 418.7.3.2: sum Mnc >= (6/5) sum Mnb; the ratio per direction (no beams: no check) */
 public double RatioD{get{return MnbD>0?MncD/MnbD:double.NaN;}}public double RatioB{get{return MnbB>0?MncB/MnbB:double.NaN;}}}
sealed class RcdcCombRow {public string Member="",Loc="",Lc="",AnalysisLc="";public double Pu,Mx,My,Mux,Muy,MuRes,Mcap,Ratio;}
sealed class RcdcCombSet {public string Columns="",Wall="",Level="",FrameType="";public double Fc,Fy,B,D,Cover,Pt;public readonly List<RcdcCombRow> Rows=new List<RcdcCombRow>();
 public string Name{get{return (Wall!=""?Wall+" / ":"")+Columns;}}}
sealed class RcdcProject {
 /* names the owner gave column groups, by ColumnReport.Key */public readonly Dictionary<string,string> Names=new Dictionary<string,string>();
 public readonly List<RcdcFile> Files=new List<RcdcFile>();public readonly Dictionary<string,string> Header=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 public string Code="";public readonly List<RcdcCombo> Combos=new List<RcdcCombo>();public readonly List<string> Levels=new List<string>();
 public readonly List<RcdcGroup> Groups=new List<RcdcGroup>();public readonly List<RcdcDesign> Designs=new List<RcdcDesign>();public readonly List<RcdcSway> Sway=new List<RcdcSway>();
 public readonly List<RcdcTable> Definitions=new List<RcdcTable>();public readonly List<string[]> CodeReferences=new List<string[]>();
 public readonly List<RcdcJoint> Joints=new List<RcdcJoint>();public readonly List<RcdcCombSet> CombSets=new List<RcdcCombSet>();
 public bool Empty{get{return Groups.Count==0&&Designs.Count==0&&Joints.Count==0&&CombSets.Count==0;}}
 public RcdcJoint Joint(string column,string level,bool create=true){var j=Joints.FirstOrDefault(x=>x.Column==column&&x.Level==level);if(j==null&&create){j=new RcdcJoint{Column=column,Level=level};Joints.Add(j);}return j;}
 /* the rows of all combinations of a column group at a level (Design for all load combinations) */
 public RcdcCombSet CombSetFor(RcdcDesign d){var cols=Rcdc.Ids(d.Columns);string member=d.Value("Analysis Reference No.");
  /* by the column list, else (combined wall elements) by the member RCDC named for the critical case */
  return CombSets.FirstOrDefault(s=>Rcdc.SameLevel(s.Level,d.Level)&&s.Columns!=""&&Rcdc.Ids(s.Columns).SetEquals(cols))??(member==""?null:CombSets.FirstOrDefault(s=>Rcdc.SameLevel(s.Level,d.Level)&&s.Rows.Any(r=>r.Member==member)));}
 public RcdcGroup GroupFor(string columns){var cols=Rcdc.Ids(columns);return Groups.FirstOrDefault(g=>Rcdc.Ids(g.Columns).SetEquals(cols));}
}
static class Rcdc {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal static double Num(string s){if(string.IsNullOrWhiteSpace(s))return double.NaN;var m=Regex.Match(s,@"-?\d+(?:\.\d+)?(?:[Ee][+-]?\d+)?");double v;return m.Success&&double.TryParse(m.Value,NumberStyles.Float,Ci,out v)?v:double.NaN;}
 internal static HashSet<string> Ids(string list){return new HashSet<string>((list??"").Split(new[]{',',' '},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim().ToUpperInvariant()),StringComparer.OrdinalIgnoreCase);}
 internal static bool SameLevel(string a,string b){return Norm(a)==Norm(b);}
 static string Norm(string s){return Regex.Replace((s??"").ToUpperInvariant(),@"\s+","");}
 /* the tables of an HTML text in document order; the text of each cell with tags removed and entities decoded */
 internal static List<RcdcTable> Tables(string html){var tables=new List<RcdcTable>();var open=new Stack<RcdcTable>();List<string> row=null;StringBuilder cell=null;
  Action endCell=()=>{if(cell!=null&&row!=null)row.Add(Clean(cell.ToString()));cell=null;};
  Action endRow=()=>{endCell();if(row!=null&&open.Count>0)open.Peek().Rows.Add(row.ToArray());row=null;};
  int i=0,n=html.Length;
  while(i<n){int lt=html.IndexOf('<',i);if(lt<0){if(cell!=null)cell.Append(html,i,n-i);break;}
   if(cell!=null&&lt>i)cell.Append(html,i,lt-i);
   /* RCDC writes comparisons as plain "<" ("0.01< 0.05", "Pu < φ Pn, Max", "Mu<Mn", "Vu<Vc"): only a known HTML tag name (or "/" + one, "!", "?")
      starts a tag; any other "<" is text */if(!TagAt(html,lt)){if(cell!=null)cell.Append('<');i=lt+1;continue;}
   int gt=html.IndexOf('>',lt);if(gt<0)break;
   string tag=html.Substring(lt+1,Math.Min(gt-lt-1,12)).ToLowerInvariant();bool close=tag.StartsWith("/");string name=Regex.Match(close?tag.Substring(1):tag,@"^[a-z0-9!]+").Value;
   if(!close&&(name=="style"||name=="script")){int e=html.IndexOf("</"+name,gt,StringComparison.OrdinalIgnoreCase);i=e<0?n:e;continue;}
   if(name=="table"){if(close){endRow();if(open.Count>0)open.Pop();}else{endRow();var t=new RcdcTable();tables.Add(t);open.Push(t);}}
   else if(name=="tr"){if(close)endRow();else{endRow();row=new List<string>();}}
   else if(name=="td"||name=="th"){if(close)endCell();else{endCell();if(row==null)row=new List<string>();cell=new StringBuilder();}}
   else if(name=="br"||name=="p"||name=="div"){if(cell!=null)cell.Append(' ');}
   i=gt+1;}
  endRow();return tables;}
 /* bar sizes are shown with the diameter sign: RCDC "#20" becomes "Ø20" (owner: "YUNG DIAMETER SYMBOL PALITAN MO") */
 internal static string Dia(string s){return Regex.Replace(s??"",@"#(?=\d)","Ø");}
 static string Clean(string s){s=WebUtility.HtmlDecode(s).Replace(' ',' ');return Dia(Regex.Replace(s,@"\s+"," ").Trim());}
 static string Text(string html){var t=Regex.Replace(html,@"<(style|script)\b.*?</\1>","",RegexOptions.Singleline|RegexOptions.IgnoreCase);t=TagRx.Replace(t," ");return Clean(t);}
 /* the HTML tags RCDC writes; "<" before anything else ("Mu<Mn", "Vu<Vc", "Pu < φPn") is text */
 const string TagNames="td|tr|th|table|tbody|thead|tfoot|br|b|i|u|p|div|span|font|sup|sub|img|hr|strong|em|caption|col|colgroup|center|a|h[1-6]|html|body|head|title|meta|style|script|link";
 internal static readonly Regex TagRx=new Regex(@"<(?:/?(?:"+TagNames+@")(?![A-Za-z0-9])|[!?])[^>]*>",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 static readonly Regex TagStart=new Regex(@"\G<(?:/?(?:"+TagNames+@")(?![A-Za-z0-9])|[!?])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 /* a tag starts at html[lt] ("<" + a known tag name, "/" + one, "!" or "?") */
 internal static bool TagAt(string html,int lt){return TagStart.IsMatch(html,lt);}
 internal static RcdcKind KindOf(string title){var t=(title??"").ToUpperInvariant();
  if(t.Contains("DESIGN DATA FOR ALL LOAD COMBINATIONS"))return RcdcKind.AllCombinations;if(t.Contains("JOINT FLEXURE CHECK"))return RcdcKind.JointFlexure;
  if(t.Contains("COLUMN BEAM JOINT CHECKS"))return RcdcKind.JointChecks;if(t.Contains("DESIGN CALCULATIONS"))return RcdcKind.Calculations;if(t.Contains("DESIGN SUMMARY"))return RcdcKind.Summary;return RcdcKind.Unknown;}
 static bool IsOp(string s){return s=="="||s==":"||s==">="||s=="<="||s=="<"||s==">";}
 static string Cell(string[] r,int i){return r!=null&&i>=0&&i<r.Length?r[i]:"";}
 /* reads one RCDC HTML report into the project (kind from its title) */
 internal static RcdcFile Read(RcdcProject p,string path){var html=File.ReadAllText(path);var f=Read(p,html,Path.GetFileName(path));f.Path=path;f.Size=new FileInfo(path).Length;return f;}
 internal static RcdcFile Read(RcdcProject p,string html,string name){var tables=Tables(html);var f=new RcdcFile{Name=name,Tables=tables.Count};
  /* the title: the first table cell in capitals, else the page text */
  foreach(var t in tables.Take(3))foreach(var r in t.Rows)foreach(var c in r)if(f.Title==""&&KindOf(c)!=RcdcKind.Unknown)f.Title=c;
  if(f.Title==""){var head=Text(html.Substring(0,Math.Min(html.Length,200000)));f.Title=head.Length>120?head.Substring(0,120):head;}
  f.Kind=KindOf(f.Title);if(f.Kind==RcdcKind.Unknown)f.Kind=KindOf(Text(html.Substring(0,Math.Min(html.Length,200000))));
  /* a later part of a split "Design for all load combinations" report has no title: its design tables tell */
  if(f.Kind==RcdcKind.Unknown&&tables.Any(t=>t.Rows.Count>0&&Cell(t.Rows[0],0)=="Member"&&Cell(t.Rows[0],1)=="LOC")){f.Kind=RcdcKind.AllCombinations;f.Title="DESIGN DATA FOR ALL LOAD COMBINATIONS (continued)";}
  foreach(var t in tables.Take(4))foreach(var r in t.Rows)if(r.Length>=3&&r[1]==":"&&r[0].Length>0&&r[0].Length<40&&!p.Header.ContainsKey(r[0]))p.Header[r[0]]=r[2];
  ReadCombos(p,tables);
  switch(f.Kind){case RcdcKind.Summary:ReadSummary(p,tables);break;case RcdcKind.Calculations:ReadCalculations(p,tables);break;
   case RcdcKind.JointChecks:ReadJoints(p,tables,false);break;case RcdcKind.JointFlexure:ReadJoints(p,tables,true);break;case RcdcKind.AllCombinations:ReadAllCombinations(p,tables);break;}
  p.Files.Add(f);return f;}
 static void ReadCombos(RcdcProject p,List<RcdcTable> tables){if(p.Combos.Count>0)return;
  foreach(var t in tables){if(t.Rows.Count<2||!t.Rows.Any(r=>r.Contains("L/C No")&&r.Contains("Load Definition")))continue;
   foreach(var r in t.Rows){var c=r.Where(x=>x!="").ToArray();if(c.Length>=3&&Regex.IsMatch(c[0],@"^\d+$")&&Regex.IsMatch(c[1],@"^\d+$"))p.Combos.Add(new RcdcCombo{No=c[0],AnalysisNo=c[1],Definition=c[2]});}
   if(p.Combos.Count>0)return;}}
 static void ReadSummary(RcdcProject p,List<RcdcTable> tables){RcdcGroup g=null;
  foreach(var t in tables)foreach(var r in t.Rows){string c0=Cell(r,0);
   if(c0.StartsWith("Design Code:")&&r.Length>1&&p.Code=="")p.Code=Cell(r,1);
   if(c0=="Levels :"||(c0==""&&Regex.IsMatch(Cell(r,1),@"^\d+\.$"))){var lv=Cell(r,2);if(lv!=""&&!p.Levels.Contains(lv))p.Levels.Add(lv);continue;}
   var m=Regex.Match(c0,@"^(?:Combined Wall\s*:\s*(\S+)\s+)?Column/Wall\s*:\s*(.+)$");
   if(m.Success){g=new RcdcGroup{Wall=m.Groups[1].Value,Columns=Regex.Replace(m.Groups[2].Value,@"\s*,\s*",",").Trim()};p.Groups.Add(g);continue;}
   if(g!=null&&c0.StartsWith("FrameType")){g.FrameType=c0.Substring(c0.IndexOf(':')+1).Trim();continue;}
   if(g!=null&&r.Length>=12&&Regex.IsMatch(c0,@"\d+\s*TO\s*\d+",RegexOptions.IgnoreCase))g.Rows.Add(new RcdcSummaryRow{Level=c0,Size=r[1],Material=r[2],Lc=r[3],AnalysisLc=r[4],P=Num(r[5]),Mx=Num(r[6]),My=Num(r[7]),Pt=Num(r[8]),Ratio=Num(r[9]),Main=r[10],Links=r[11]});}}
 static void ReadCalculations(RcdcProject p,List<RcdcTable> tables){RcdcDesign d=null;string wall="",wallLevel="";var wallElements=new HashSet<string>(StringComparer.OrdinalIgnoreCase);bool started=false;string swayDir="";
  foreach(var t in tables){
   string first=t.Rows.Count>0?Cell(t.Rows[0],0):"";
   if(!started){if(first=="Definitions Of Terms:"){p.Definitions.Add(t);continue;}
    if(first=="Code References:"){foreach(var r in t.Rows)if(r.Length>=4&&Regex.IsMatch(r[0],@"^\d+$"))p.CodeReferences.Add(new[]{r[1],r[3]});continue;}
    if(first.StartsWith("For Global-")){swayDir=first;continue;}
    if(t.Rows.Count>0&&first=="Level"&&t.Rows[0].Contains("Stability Index (Q)")){var s=new RcdcSway{Direction=swayDir};foreach(var r in t.Rows.Skip(2))if(r.Length>=8)s.Rows.Add(r);p.Sway.Add(s);continue;}}
   /* a combined wall header holds the level of its elements and may hold the first element's General Data */
   var cur=new RcdcTable();
   foreach(var r in t.Rows){string c0=Cell(r,0);
    if(c0=="Combined Wall No."){if(d!=null&&cur.Rows.Count>0)d.Tables.Add(cur);wall=Cell(r,2);wallLevel="";wallElements.Clear();d=null;cur=new RcdcTable();continue;}
    if(c0=="Elements"&&d==null&&wall!=""){wallElements=Ids(Cell(r,2));continue;}
    if(c0=="Level"&&d==null&&wall!=""&&IsOp(Cell(r,1))){wallLevel=Cell(r,2);continue;}
    if(c0=="General Data"){started=true;if(d!=null&&cur.Rows.Count>0)d.Tables.Add(cur);cur=new RcdcTable();d=new RcdcDesign{Wall=wall,Level=wallLevel};p.Designs.Add(d);}
    if(d==null)continue;
    if((c0=="Column No."||c0=="Wall No.")&&IsOp(Cell(r,1))){d.Columns=Cell(r,2).Replace(" ","");if(c0=="Wall No.")d.Kind="Wall";if(wall!=""&&!wallElements.Contains(d.Columns)){wall="";wallLevel="";d.Wall="";}}
    if(c0=="Level"&&IsOp(Cell(r,1))&&Cell(r,2)!=""&&(d.Level==""||Regex.IsMatch(Cell(r,2),@"\bTo\b",RegexOptions.IgnoreCase)&&!Regex.IsMatch(d.Level,@"\bTo\b",RegexOptions.IgnoreCase)))d.Level=Cell(r,2);
    if(r.Length>=3&&c0!=""&&IsOp(Cell(r,1))&&!d.Values.ContainsKey(c0))d.Values[c0]=(Cell(r,2)+" "+Cell(r,3)).Trim();
    if(r.Length>=6&&c0=="Consider Ductile"&&IsOp(Cell(r,4))&&!d.Values.ContainsKey(Cell(r,3)))d.Values[Cell(r,3)]=Cell(r,5);
    if(r.Length>=6&&c0=="Frame Type"&&IsOp(Cell(r,4)))d.Values[Cell(r,3)]=Cell(r,5);
    cur.Rows.Add(r);}
   if(d!=null&&cur.Rows.Count>0)d.Tables.Add(cur);}
  foreach(var x in p.Designs){if(x.Kind=="Column"&&x.Value("Wall B")!="")x.Kind="Wall";
   /* the capacity ratio is on the row after "Capacity Ratio = MRes / MCap" */
   if(!x.Values.ContainsKey("Capacity Ratio value"))foreach(var t in x.Tables)for(int i=0;i+1<t.Rows.Count;i++)if(Cell(t.Rows[i],0)=="Capacity Ratio"&&Cell(t.Rows[i+1],0)==""){x.Values["Capacity Ratio value"]=Cell(t.Rows[i+1],2);break;}
   foreach(var t in x.Tables)for(int i=0;i+1<t.Rows.Count;i++)if(Cell(t.Rows[i],0)=="Load Angle"&&Cell(t.Rows[i+1],0)==""&&!x.Values.ContainsKey("Load Angle value"))x.Values["Load Angle value"]=Cell(t.Rows[i+1],2);
   Scoped(x);}}
 /* values read inside their own block, as PhiRow scopes the φPn,max check: the final design forces (the block's own Pu / Mux / Muy, until the
    φPn,max check or another heading), the stability index Q along D and along B, and the reinforcement of the moment capacity check */
 static void Scoped(RcdcDesign x){string block="",dir="";
  /* a block runs on over the following tables (RCDC splits one block over several) until the next heading row; location rows ("Top",
     "Bottom", "At Top" ...) are not headings */
  foreach(var t in x.Tables){foreach(var r in t.Rows){string c0=Cell(r,0);bool op=IsOp(Cell(r,1));
   if(c0=="Final Critical Design Forces"){block="final";continue;}if(c0.StartsWith("Check For Stability Index",StringComparison.OrdinalIgnoreCase)){block="q";dir="";continue;}
   if(c0.StartsWith("Interaction Principle",StringComparison.OrdinalIgnoreCase)||c0=="Moment Capacity Check"){block="cap";continue;}
   if(!op&&c0!=""){/* a heading row */if(block=="q"&&Regex.IsMatch(c0,@"^Along\s+[DB]$",RegexOptions.IgnoreCase)){dir=c0.Substring(c0.Length-1).ToUpperInvariant();continue;}
    if(block=="final"&&c0.StartsWith("Critical Case",StringComparison.OrdinalIgnoreCase))continue;if(Location(c0))continue;block="";continue;}
   if(!op||c0=="")continue;string v=(Cell(r,2)+" "+Cell(r,3)).Trim();
   if(block=="final"&&(c0=="Pu"||c0=="Mux"||c0=="Muy")&&!x.Values.ContainsKey("Final "+c0))x.Values["Final "+c0]=v;
   else if(block=="q"&&c0=="Q"&&dir!=""&&!x.Values.ContainsKey("Q along "+dir))x.Values["Q along "+dir]=Cell(r,2);
   else if(block=="cap"&&c0=="Reinforcement Provided")x.Values["Reinforcement Provided"]=v;}}}
 /* a location row inside a block (the end of the column the values belong to), not a new heading */
 internal static bool Location(string c0){return Regex.IsMatch((c0??"").Trim(),@"^(?:at\s+)?(?:the\s+)?(?:top|bottom|mid(?:dle)?|mid[- ]height|start|end)(?:\s+(?:of\s+(?:the\s+)?)?(?:column|wall|member|joint|end|node|section))?\s*:?$",RegexOptions.IgnoreCase);}
 static void ReadJoints(RcdcProject p,List<RcdcTable> tables,bool flexure){RcdcJoint j=null;string column="";string dir="";bool mnbNext=false;
  foreach(var t in tables)foreach(var r in t.Rows){string c0=Cell(r,0);
   if(c0=="Column No."&&r.Length>=3){column=r[2];j=null;continue;}
   if(c0=="Joint at Level"&&r.Length>=3){j=p.Joint(column,r[2]);continue;}
   if(j==null)continue;
   if(c0=="Member Number"){j.Below=Cell(r,1);j.Above=Cell(r,2);continue;}
   if(c0=="Column Size (mm)"){j.SizeBelow=Cell(r,1);j.SizeAbove=Cell(r,2);continue;}
   /* beam capacities: size, angle w.r.t. column Ly, top: Mu Tu AstReq AstPro MuCap, bottom: the same */
   if(Regex.IsMatch(c0,@"^\d+\s*[xX]\s*\d+$")&&r.Length>=12){double ang=Num(r[1]);if(!flexure&&j.Beams.Any(b=>b.Angle==ang&&b.Size==c0))continue;if(flexure&&j.Beams.Count>0&&j.Beams.Any(b=>b.Angle==ang&&b.Size==c0))continue;j.Beams.Add(new RcdcJointBeam{Size=c0,Angle=ang,TopCap=Num(r[6]),BotCap=Num(r[11])});continue;}
   if(c0=="Mnb (kNm)"){mnbNext=true;continue;}
   if(mnbNext){mnbNext=false;if(r.Length>=2){j.MnbD=Num(r[0]);j.MnbB=Num(r[1]);}continue;}
   if(c0=="Mnc (kNm)"&&r.Length>=3){j.MncD=Num(r[1]);j.MncB=Num(r[2]);continue;}
   if(c0=="Critical Load Combination Top"&&r.Length>=3){j.GoverningD=r[1];j.GoverningB=r[2];continue;}
   if(c0=="Beams Along D"){dir="D";continue;}if(c0=="Beams Along B"){dir="B";continue;}
   if(dir!=""&&r.Length>=3&&Regex.IsMatch(Cell(r,0),@"^\d+(\.\d+)?$")&&(Cell(r,1)=="Left"||Cell(r,1)=="Right")){var b=j.Beams.FirstOrDefault(x=>x.Angle==Num(r[0])&&x.Location=="");if(b!=null)b.Location=r[1];continue;}
   /* joint shear: each condition is 10 cells, two conditions may share one row */
   if(c0.Contains(" + ")&&(c0.Contains("Top")||c0.Contains("Bottom"))){for(int k=0;k+9<r.Length;k+=10){if(!r[k].Contains("+"))break;
     if(j.Shear.Any(s=>s.Direction==dir&&s.Condition==r[k]))continue;j.Shear.Add(new RcdcJointShear{Direction=dir,Condition=r[k],Ast=Num(r[k+1]),VReinf=Num(r[k+2]),Vcol=Num(r[k+3]),Vj=Num(r[k+4]),Bp=Num(r[k+5]),Dp=Num(r[k+6]),Aj=Num(r[k+7]),PhiVn=Num(r[k+8]),Check=r[k+9]});}continue;}
   if(flexure&&r.Length>=11&&Regex.IsMatch(c0,@"^\d+$")){if(j.Flexure.Any(x=>x.Lc==c0))continue;j.Flexure.Add(new RcdcJointFlex{Lc=c0,PuTop=Num(r[1]),PuBot=Num(r[2]),MncTopD=Num(r[3]),MncBotD=Num(r[4]),MncD=Num(r[5]),RatioD=Num(r[6]),MncTopB=Num(r[7]),MncBotB=Num(r[8]),MncB=Num(r[9]),RatioB=Num(r[10])});}}}
 static void ReadAllCombinations(RcdcProject p,List<RcdcTable> tables){RcdcCombSet s=null;
  foreach(var t in tables)foreach(var r in t.Rows){string c0=Cell(r,0);
   if((c0=="Column/Wall"||c0=="Combined Wall")&&IsOp(Cell(r,1))){s=new RcdcCombSet();if(c0=="Combined Wall")s.Wall=Cell(r,2);else s.Columns=Cell(r,2).Replace(" ","");p.CombSets.Add(s);continue;}
   if(s==null)continue;
   if(IsOp(Cell(r,1))){switch(c0){case "Level":s.Level=Cell(r,2);break;case "Frame Type":s.FrameType=Cell(r,2);break;case "Grade Of Concrete (f'c)":s.Fc=Num(r[2]);break;case "Grade Of Steel (Main)":s.Fy=Num(r[2]);break;
     case "Column B":s.B=Num(r[2]);break;case "Column D":s.D=Num(r[2]);break;case "Clear Cover":s.Cover=Num(r[2]);break;case "Pt":s.Pt=Num(r[2]);break;}continue;}
   if(r.Length>=14&&Regex.IsMatch(c0,@"^[A-Za-z0-9\-_]+$")&&(r[1]=="TOP"||r[1]=="BOT"||r[1]=="MID")&&!double.IsNaN(Num(r[4])))
    s.Rows.Add(new RcdcCombRow{Member=c0,Loc=r[1],Lc=r[2],AnalysisLc=r[3],Pu=Num(r[4]),Mx=Num(r[5]),My=Num(r[6]),Mux=Num(r[9]),Muy=Num(r[10]),MuRes=Num(r[11]),Mcap=Num(r[12]),Ratio=Num(r[13])});}
  p.CombSets.RemoveAll(x=>x.Rows.Count==0&&x.Level=="");}
 /* reinforcement text "4-#20 + 8-#16" or "12-#32": the bar count and the bar sizes in mm (#n = n mm in the metric RCDC bar names) */
 internal static List<KeyValuePair<int,double>> Bars(string main){var list=new List<KeyValuePair<int,double>>();foreach(Match m in Regex.Matches(main??"",@"(\d+)\s*-\s*[#Ø]?(\d+)")){list.Add(new KeyValuePair<int,double>(int.Parse(m.Groups[1].Value,Ci),double.Parse(m.Groups[2].Value,Ci)));}return list;}
 internal static double Size(string size,int index){var m=Regex.Matches(size??"",@"\d+(?:\.\d+)?");return m.Count>index?double.Parse(m[index].Value,Ci):double.NaN;}
}
}
