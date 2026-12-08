using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.IO;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Structural Report main tab Beams (RCDC) (owner, 2 December 2026: "sa structural reports for beam ito, pero ang kulang kasi nito walang beam deflection
   check kaya gusto ko idagdag mo iyon"). The RCDC "BEAM DESIGN CALCULATION" (and / or "BEAM DESIGN SUMMARY") HTML is read into one design per RCDC row
   (a group of beams with one design); RCDC has no deflection check, so the app adds the NSCP 2015 424.2 check from the STAAD service load cases
   (MEMBER END FORCES of the dead and live cases in the .ANL). Values of the design are RCDC's; the deflection is the app's calculation. */
sealed class RcdcBeam {
 public string Group="",Beams="",Members="",Level="",Type="";public double Length=double.NaN,B=double.NaN,D=double.NaN,Eff=double.NaN,Fc=double.NaN,Fy=double.NaN,Cover=double.NaN;
 public readonly List<KeyValuePair<string,string>> Data=new List<KeyValuePair<string,string>>();
 /* the flexure grid: label -> 6 values (bottom left, mid, right, top left, mid, right); the shear grid: label -> 3 values (left, mid, right) */
 public readonly List<KeyValuePair<string,string[]>> Flexure=new List<KeyValuePair<string,string[]>>(),Shear=new List<KeyValuePair<string,string[]>>();
 /* every other row of the RCDC calculation, in order, for the calculation sheet */
 public readonly List<string[]> Steps=new List<string[]>();
 public string Value(string key){var kv=Data.FirstOrDefault(x=>x.Key.StartsWith(key,StringComparison.OrdinalIgnoreCase));return kv.Value??"";}
 public string[] Flex(string label){var kv=Flexure.FirstOrDefault(x=>x.Key.StartsWith(label,StringComparison.OrdinalIgnoreCase));return kv.Value;}
 public string[] Shr(string label){var kv=Shear.FirstOrDefault(x=>x.Key.StartsWith(label,StringComparison.OrdinalIgnoreCase));return kv.Value;}
 /* one design per level, group and beams: the same group / beam names come back on every floor (owner, 2 December 2026: "pwede magdagdag ng multiple design calcs para sa ibat ibang floor") */
 public string Key{get{return (Level+"|"+Group+"|"+Beams).ToUpperInvariant();}}
 public List<int> MemberIds(){var list=new List<int>();var text=Regex.Replace(Members??"",@"\([^()]*[A-Za-z][^()]*\)\s*$","");
  foreach(Match m in Regex.Matches(text,@"(\d+)\s*TO\s*(\d+)|(\d+)",RegexOptions.IgnoreCase)){if(m.Groups[1].Success){int a=int.Parse(m.Groups[1].Value),b=int.Parse(m.Groups[2].Value);for(int i=Math.Min(a,b);i<=Math.Max(a,b)&&list.Count<5000;i++)list.Add(i);}else list.Add(int.Parse(m.Groups[3].Value));}
  return list.Distinct().ToList();}
 public List<string> BeamNames(){return Beams.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(x=>x!="").ToList();}
 /* steel areas provided (mm²): index 0..2 bottom left / mid / right, 3..5 top left / mid / right */
 public double AsPrv(int i){var v=Flex("AstPrv")??Flex("Ast Prv");return v!=null&&i<v.Length?Rcdc.Num(v[i]):double.NaN;}
 public double AsReq(int i){var v=Flex("AstFinal")??Flex("AstCalc")??Flex("Ast (sqmm)");return v!=null&&i<v.Length?Rcdc.Num(v[i]):double.NaN;}
 public string Bars(int i){var v=Flex("Reinforcement");return v!=null&&i<v.Length?Rcdc.Dia(v[i]):"";}
 public double Mu(int i){var v=Flex("Mu");return v!=null&&i<v.Length?Rcdc.Num(v[i]):double.NaN;}
 public string Stirrups(int i){var r=Shr("Reinforcement");if(r!=null&&i<r.Length&&r[i]!="")return Rcdc.Dia(r[i]);var legs=Shr("Legs");var dia=Shr("Stirrup Rebar");var s=Shr("SPrv");
  if(legs==null||dia==null||s==null||i>=s.Length)return "";return legs[i]+"L-Ø"+dia[i]+" @ "+s[i];}
 public double AvReq(int i){var v=Shr("Asv Reqd Final")??Shr("Asv Reqd");return v!=null&&i<v.Length?Rcdc.Num(v[i]):double.NaN;}
 public double AvPrv(int i){var v=Shr("Av Total Prv")??Shr("Asv Prv");return v!=null&&i<v.Length?Rcdc.Num(v[i]):double.NaN;}
 public double Vu(int i){var a=Shr("Vu-Sway");var b=Shr("Vu (kN)");double x=a!=null&&i<a.Length?Rcdc.Num(a[i]):double.NaN,y=b!=null&&i<b.Length?Rcdc.Num(b[i]):double.NaN;return double.IsNaN(x)?y:double.IsNaN(y)?x:Math.Max(x,y);}
 public double FlexRatio{get{double m=double.NaN;for(int i=0;i<6;i++){double q=AsReq(i)/AsPrv(i);if(!double.IsNaN(q)&&!double.IsInfinity(q))m=double.IsNaN(m)?q:Math.Max(m,q);}return m;}}
 public double ShearRatio{get{double m=double.NaN;for(int i=0;i<3;i++){double q=AvReq(i)/AvPrv(i);if(!double.IsNaN(q)&&!double.IsInfinity(q))m=double.IsNaN(m)?q:Math.Max(m,q);}return m;}}
}
sealed class BeamProject {
 public readonly List<RcdcFile> Files=new List<RcdcFile>();public readonly List<RcdcBeam> Beams=new List<RcdcBeam>();
 public readonly Dictionary<string,string> Header=new Dictionary<string,string>();public readonly List<string[]> CodeRefs=new List<string[]>(),Notation=new List<string[]>();
 public bool Empty{get{return Beams.Count==0;}}
 /* "" = the RCDC design read from its files; "app" = designed by the Beam Design (STAAD) sheet from the STAAD forces */public string Source="";public bool App{get{return Source=="app";}}
 /* STAAD service loads for the deflection check */
 public StaadModel Model;public Dictionary<string,double[]> Forces;public readonly Dictionary<string,string> Titles=new Dictionary<string,string>();public readonly List<string> StaadFiles=new List<string>();
 public BeamDeflectionSettings Settings=new BeamDeflectionSettings();
}
sealed class BeamDeflectionSettings {
 /* NSCP 2015 Table 424.2.2: member type (row 1 flat roof / row 2 floor) and the nonstructural elements (rows 3 / 4, or none attached) */
 public string Member="Floor",Elements="Not likely to be damaged",Distribution="Uniform",DeadCases="",LiveCases="";public double Xi=2.0,SustainedLive=0;
 /* owner (7 December 2026, "automatic na din yung sustained live load"): the sustained part of each live case from its title - storage 100 %, roof live 0 %,
    other floor live 25 % (an assumption of the app: NSCP 2015 gives no value); a typed % (SustainedAuto off) replaces it */
 public bool SustainedAuto=true;
 internal static readonly string[] SustainedChoices={"Automatic (by live case)","0 %","10 %","25 %","50 %","75 %","100 %"};
 internal static double SustainedFraction(string title,out string why){string t=(title??"").ToUpperInvariant();
  if(System.Text.RegularExpressions.Regex.IsMatch(t,@"\b(LL3|STORAGE|WAREHOUSE|STACKS?|ARCHIVES?)\b")){why="storage, 100 %";return 1;}
  if(System.Text.RegularExpressions.Regex.IsMatch(t,@"\b(LLR|LR|RLL|ROOF)\b|LOADTYPE\s+ROOF")){why="roof live, 0 %";return 0;}
  why="floor live, 25 %";return 0.25;}
 /* owner (7 December 2026, "lahat ng sustained load duration icheck or isama"): every duration of 424.2.4.1 is checked; 5 years or more governs */
 internal static readonly double[] XiAll={1.0,1.2,1.4,2.0};internal static readonly string[] XiNames={"3 months","6 months","12 months","5 years or more"};
 internal static readonly string[] Members={"Floor","Flat roof"},ElementChoices={"Likely to be damaged","Not likely to be damaged","None attached"},Distributions={"Uniform","Triangular / trapezoidal (two-way slab)","Central point load"};
 internal double K0{get{return Distribution.StartsWith("Tri")?6:Distribution.StartsWith("Central")?4:8;}}
}
static class RcdcBeams {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal static bool IsBeam(string html){return html!=null&&(html.IndexOf("BEAM DESIGN CALCULATION",StringComparison.OrdinalIgnoreCase)>=0||html.IndexOf("BEAM DESIGN SUMMARY",StringComparison.OrdinalIgnoreCase)>=0);}
 internal static void Read(BeamProject p,string path){var html=File.ReadAllText(path);string title=Parse(p,html);p.Files.Add(new RcdcFile{Path=path,Name=Path.GetFileName(path),Title=title,Size=new FileInfo(path).Length});}
 /* "label : value unit" statements of a row (several in one row are split at each ":") */
 static List<KeyValuePair<string,string>> Pairs(string[] r){var list=new List<KeyValuePair<string,string>>();var idx=new List<int>();for(int i=0;i<r.Length;i++)if(r[i]==":")idx.Add(i);
  for(int k=0;k<idx.Count;k++){int c=idx[k];int li=c-1;while(li>=0&&r[li]=="")li--;if(li<0)continue;int end=k+1<idx.Count?idx[k+1]-1:r.Length;int nl=end-1;if(k+1<idx.Count){while(nl>c&&r[nl]=="")nl--;end=nl;}
   var vals=new List<string>();for(int j=c+1;j<end;j++)if(r[j]!="")vals.Add(r[j]);list.Add(new KeyValuePair<string,string>(r[li],string.Join(" ",vals)));}
  return list;}
 static double Grade(string s){var m=Regex.Match(s??"",@"\d+(\.\d+)?");return m.Success?double.Parse(m.Value,Ci):double.NaN;}
 internal static string Parse(BeamProject p,string html){var rows=RcdcSlabs.Rows(html);bool calc=html.IndexOf("BEAM DESIGN CALCULATION",StringComparison.OrdinalIgnoreCase)>=0;string title=calc?"Beam design calculation":"Beam design summary";
  RcdcBeam b=null;string mode="";bool codes=false;var made=new List<RcdcBeam>();
  string fileLevel=null;foreach(var r0 in rows.Take(60)){var kvs=Pairs(r0.Select(c=>(c??"").Trim()).ToArray());var lv=kvs.FirstOrDefault(k=>k.Key=="Level Designed");if(lv.Key!=null){fileLevel=lv.Value;break;}}
  Action<RcdcBeam> finish=x=>{if(x==null)return;if(x.Level==""&&fileLevel!=null)x.Level=fileLevel;x.B=Rcdc.Num(x.Value("Breadth"));x.D=Rcdc.Num(x.Value("Depth"));x.Eff=Rcdc.Num(x.Value("Effective Depth"));x.Length=Rcdc.Num(x.Value("Beam Length"));
   x.Fc=Grade(x.Value("Grade Of Concrete"));if(double.IsNaN(x.Fc))x.Fc=Grade(x.Value("Concrete Grade"));x.Fy=Grade(x.Value("Grade Of Steel (Main)"));x.Cover=Rcdc.Num(x.Value("Top/Bottom Clear Cover"));x.Type=x.Value("Beam Type");
   if(double.IsNaN(x.Eff)&&x.D>0){double bar=20;var m=Regex.Match(x.Bars(1),@"Ø(\d+)");if(m.Success)bar=double.Parse(m.Groups[1].Value,Ci);x.Eff=x.D-(double.IsNaN(x.Cover)?40:x.Cover)-10-bar/2;}
   /* the same design from the summary and the calculation file is one design (the calculation fills it) */
   var old=p.Beams.FirstOrDefault(y=>y.Key==x.Key);if(old==null){p.Beams.Add(x);return;}
   if(calc){int i=p.Beams.IndexOf(old);foreach(var s in old.Shear.Where(s=>x.Shr(s.Key)==null))x.Shear.Add(s);p.Beams[i]=x;}else{foreach(var s in x.Shear.Where(s=>old.Shr(s.Key)==null))old.Shear.Add(s);}};
  foreach(var r0 in rows){var r=r0.Select(c=>(c??"").Trim()).ToArray();var f=r.Where(c=>c!="").ToList();if(f.Count==0)continue;
   if(f.Count==1&&(f[0]=="BEAM DESIGN CALCULATION"||f[0]=="BEAM DESIGN SUMMARY"))continue;
   if(f[0]=="Code References"){codes=true;continue;}
   bool startCalc=calc&&r[0]=="Group"&&r.Contains(":");bool startSum=!calc&&r[0]=="Beam No"&&r.Contains(":");
   if(startCalc||startSum){finish(b);b=new RcdcBeam();mode="data";codes=false;}
   if(b==null){/* the file header and the code references */
    /* RCDC's notation list ("1 | α | = | Angle formed ...") */if(!codes&&f.Count>=4&&Regex.IsMatch(f[0],@"^\d+$")&&f[2]=="="){if(!p.Notation.Any(n=>n[0]==f[1]))p.Notation.Add(new[]{f[1],string.Join(" ",f.Skip(3))});continue;}
    if(codes){if(r.Length>=4&&Regex.IsMatch(r[0],@"^\d+\.$"))p.CodeRefs.Add(new[]{r[1],r[r.Length-1]==""?r[r.Length-2]:r[r.Length-1]});continue;}
    foreach(var kv in Pairs(r))if(!p.Header.ContainsKey(kv.Key))p.Header[kv.Key]=kv.Value;continue;}
   /* the RCDC tables stay in the calculation where RCDC prints them (owner, 7 December 2026: "isama mo lahat ng nasa rcdc design ng beam") */if(f[0]=="For Longitudinal Reinf"||f[0]=="Flexure Design"){mode="flex";if(calc)b.Steps.Add(new[]{"\u0005FLEX"});continue;}
   if(f[0]=="For Transverse Reinf"||f[0]=="Shear Design"){mode="shear";if(calc)b.Steps.Add(new[]{"\u0005SHEAR"});continue;}
   /* "Analysis Reference(Member) | 9.6 m | : | 321001,321012" (summary): the level sits before the ":" */
   if(mode=="data"&&r[0].StartsWith("Analysis Reference")&&r.Length>3&&r[2]==":"&&r[1]!=""){b.Members=string.Join(" ",r.Skip(3).Where(c=>c!=""));if(b.Level=="")b.Level=r[1];b.Data.Add(new KeyValuePair<string,string>("Analysis Reference (Member)",b.Members+" ("+r[1]+")"));continue;}
   if(mode=="data"){var kvs=Pairs(r);if(kvs.Count>0){foreach(var kv in kvs){if(kv.Key=="Group No"||kv.Key=="Group")b.Group=kv.Value;else if(kv.Key=="Beam No")b.Beams=kv.Value;else if(kv.Key.StartsWith("Analysis Reference"))b.Members=kv.Value;else if(kv.Key=="Level Designed")b.Level=kv.Value;b.Data.Add(kv);}
     /* the level is the last bracket ("((322041,322040),322044,322043) (9.6 m)": a beam of several members is bracketed) */var lv=Regex.Match(b.Members,@"\(([^()]*)\)\s*$");if(lv.Success&&b.Level=="")b.Level=lv.Groups[1].Value.Trim();continue;}
    /* "Analysis Reference(Member) | 9.6 m | : | 321001,321012" (summary) */
    continue;}
   if(mode=="flex"){if(r[0]==""){continue;}var vals=r.Skip(1).Where(c=>c!="").ToArray();if(vals.Length>=6&&!f[0].StartsWith("Note")){b.Flexure.Add(new KeyValuePair<string,string[]>(r[0],vals.Take(6).ToArray()));/* a second row printed on the same line ("AstDuctile ... | AstFinal (Max(Ast, AstDuctile)) ...") */var rest=vals.Skip(6).ToArray();if(rest.Length>=2&&Regex.IsMatch(rest[0],@"^[A-Za-z]"))b.Flexure.Add(new KeyValuePair<string,string[]>(rest[0],rest.Skip(1).Concat(Enumerable.Repeat("-",6)).Take(6).ToArray()));continue;}mode="steps";}
   if(mode=="shear"){if(r[0]==""){continue;}var vals=r.Skip(1).Where(c=>c!="").ToArray();/* every row of RCDC's table, also those with a value missing ("Aoh | 148400 | - 148400") and the sway block */if(vals.Length>=2&&!r.Contains("=")&&!r.Contains(":")){b.Shear.Add(new KeyValuePair<string,string[]>(r[0],vals.Concat(Enumerable.Repeat("-",3)).Take(3).ToArray()));continue;}
    if(r[0]=="For Sway Shear"){b.Shear.Add(new KeyValuePair<string,string[]>(r[0],new[]{"","",""}));continue;}mode="steps";}
   if(mode=="steps"){if(r[0]=="SFR"&&r.Contains(":")){b.Data.Add(new KeyValuePair<string,string>("SFR",string.Join(" ",r.Skip(2).Where(c=>c!=""))));continue;}b.Steps.Add(r);}}
  finish(b);
  /* the level from the file header when the rows do not name it */
  string lev;if(p.Header.TryGetValue("Level Designed",out lev))foreach(var x in p.Beams.Where(x=>x.Level==""))x.Level=lev;
  return title;}
}
/* one physical beam (a chain of STAAD members) and its service-load deflections */
sealed class BeamDeflectionRow {
 public string Beam="",Members="",Note="";public bool Cantilever,Ok,Checked;public double SusFrac;public string SusBasis="",LiveUsed="",LiveLeft="";public double[] LongBy=new double[4],RatioBy=new double[4],LambdaBy=new double[4];public double L,Wd,Wl,M1d,M2d,M1l,M2l,Mmd,Mml,Mcr,Ig,Icr,IeD,IeDL,Ec,DeltaD,DeltaDL,DeltaL,DeltaSus,Lambda,RhoP,LongTerm,LimLive,LimAfter,RatioLive,RatioAfter;
 public double As,AsC,Dt,Dc,Cr;public int RowLive,RowAfter,MidJoint;public bool Roof;
}
static class BeamDeflectionRc {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal const double Es=200000;
 /* minimum depth without the STAAD service forces (owner, 3 December 2026: "bat kailangan pa naka connect yung ANL sa deflection, di ba niya pwede
    kunin parameters na nasa report na?"): NSCP 2015 Table 409.3.1.1 from the RCDC data alone - span L, depth h, fy, cantilever from the beam type.
    The end continuity is not in the RCDC report, so a span takes "one end continuous" (L / 18.5), safe for interior spans; a cantilever L / 8.
    fy other than 420 MPa: x (0.4 + fy / 700) (Table 409.3.1.1 note). h >= hmin: deflections need not be computed (beams not supporting or
    attached to partitions or other construction likely to be damaged by large deflections); otherwise the computed check needs the .ANL */
 internal static bool MinDepth(RcdcBeam x,out double hmin,out string divisor,out double fyFactor){hmin=double.NaN;fyFactor=1;bool cant=(x.Type??"").IndexOf("cantilever",StringComparison.OrdinalIgnoreCase)>=0;
  divisor=cant?"8":"18.5";if(!(x.Length>0)||!(x.D>0))return false;double fy=x.Fy>0?x.Fy:420;if(Math.Abs(fy-420)>0.5)fyFactor=0.4+fy/700;hmin=x.Length/(cant?8:18.5)*fyFactor;return true;}
 /* 409.3.1.1: h >= hmin of Table 409.3.1.1 - the deflection need not be computed */
 internal static bool Exempt(RcdcBeam x){double h,f;string d;return MinDepth(x,out h,out d,out f)&&x.D>=h;}
 internal static double Ec(double fc){return 4700*Math.Sqrt(fc);}
 internal static double Fr(double fc){return 0.62*Math.Sqrt(fc);}
 /* cracked transformed section (mm⁴) with tension steel As at depth d and compression steel As' at d': neutral axis c from the first moment */
 internal static double Icr(double b,double d,double As,double AsC,double dc,double n,out double c){double a=b/2,bb=n*As+(n-1)*AsC,cc=-(n*As*d+(n-1)*AsC*dc);c=(-bb+Math.Sqrt(bb*bb-4*a*cc))/(2*a);
  return b*c*c*c/3+(n-1)*AsC*Math.Pow(c-dc,2)+n*As*Math.Pow(d-c,2);}
 /* NSCP 2015 Eq. 424.2.3.5a: Ie = (Mcr/Ma)³ Ig + [1 - (Mcr/Ma)³] Icr <= Ig */
 internal static double Ie(double mcr,double ma,double ig,double icr){if(!(ma>mcr))return ig;double r=Math.Pow(mcr/ma,3);return Math.Min(ig,r*ig+(1-r)*icr);}
 /* immediate deflection (mm): span between supports Δ = 5 L² / (48 Ec Ie) [Mm - 0.1 (M1 + M2)]; cantilever Δ = Ms L² / (4 Ec Ie) */
 internal static double Delta(double Lmm,double ec,double ie,double mm,double m1,double m2,bool cant){if(!(ie>0))return 0;if(cant)return Math.Max(0,mm)*1e6*Lmm*Lmm/(4*ec*ie);return Math.Max(0,(mm-0.1*(m1+m2)))*1e6*5*Lmm*Lmm/(48*ec*ie);}
 static List<string> Cases(string text){return (text??"").Split(new[]{',',';',' ','+'},StringSplitOptions.RemoveEmptyEntries).Select(t=>Regex.Match(t,@"^\d+").Value).Where(t=>t!="").Distinct().ToList();}
 /* dead and live service cases from the STAAD load titles: LOADTYPE DEAD / LIVE / ROOF LIVE, else by title (DL, SDL, LL, LLR ...); combinations, EQ and wind never */
 /* a STAAD file: the .std gives the model and the load titles; the .ANL the MEMBER END FORCES (and, from its input echo, the model when no .std is open) */
 internal static void ReadStaad(BeamProject target,string path,string text){var titles=new Dictionary<string,string>();var combos=new HashSet<string>();BeamDeflection.LoadTitles(text,titles,combos);
  bool std=Path.GetExtension(path).ToLowerInvariant()==".std";StaadModel model=null;Dictionary<string,double[]> forces=null;
  if(std)model=RedundancyFactor.ReadModel(text);else{string disp,f;StaadAnl.Split(text,out disp,out f);if(target.Model==null||target.Model.Members.Count==0)model=RedundancyFactor.ReadModel(text);
   if(f.Trim()=="")throw new Exception("no MEMBER END FORCES in this output. Add PRINT MEMBER FORCES for the dead and live load cases (LOAD LIST <cases> / PRINT MEMBER FORCES) and run STAAD again.");
   forces=RedundancyFactor.ReadForces(f,model??target.Model);}
  lock(target){foreach(var kv in titles)target.Titles[kv.Key]=kv.Value;foreach(var c in combos)target.Titles.Remove(c);if(model!=null&&model.Members.Count>0)target.Model=model;if(forces!=null)target.Forces=forces;
   if(!target.StaadFiles.Contains(path))target.StaadFiles.Add(path);
   if(target.Settings.DeadCases==""&&target.Settings.LiveCases==""){string dd,ll;Suggest(target.Titles,combos,out dd,out ll);target.Settings.DeadCases=dd;target.Settings.LiveCases=ll;}}}
 internal static void Suggest(Dictionary<string,string> titles,HashSet<string> combos,out string dead,out string live){var d=new List<string>();var l=new List<string>();
  foreach(var kv in titles.OrderBy(k=>{int n;return int.TryParse(k.Key,out n)?n:0;})){if(combos.Contains(kv.Key))continue;string t=kv.Value.ToUpperInvariant();
   if(Regex.IsMatch(t,@"LOADTYPE\s+(SEISMIC|WIND|NONE|MASS|TEMP|NOTIONAL|SNOW|RAIN)")||Regex.IsMatch(t,@"\b(EQ|EARTHQUAKE|SEISMIC|WL|WIND|WW|LW|SW|MASS|TORSION)\b"))continue;
   if(Regex.IsMatch(t,@"LOADTYPE\s+DEAD")||Regex.IsMatch(t,@"\b(DL|SDL|SIDL|DEAD|SUPERIMPOSED|WALLS?|FINISH(ES)?)\b"))d.Add(kv.Key);
   else if(Regex.IsMatch(t,@"LOADTYPE\s+(ROOF\s+)?LIVE")||Regex.IsMatch(t,@"\b(LL\d*|LLR|LR|LIVE)\b"))l.Add(kv.Key);}
  dead=string.Join(", ",d);live=string.Join(", ",l);}
 static double[] Force(BeamProject p,int member,string load,int joint){double[] f;return p.Forces!=null&&p.Forces.TryGetValue(member+"|"+load+"|"+joint,out f)?f:null;}
 /* chains of connected, collinear members among the listed ones (in the listed order); without the model each member is its own beam */
 internal static List<List<int>> Chains(StaadModel m,List<int> members){var chains=new List<List<int>>();var left=new List<int>(members);
  if(m==null)return members.Select(x=>new List<int>{x}).ToList();
  Func<int,int,bool> joined=(a,b)=>{StaadMember x,y;if(!m.Members.TryGetValue(a,out x)||!m.Members.TryGetValue(b,out y))return false;int j=x.A==y.A||x.A==y.B?x.A:x.B==y.A||x.B==y.B?x.B:-1;if(j<0)return false;
   var u=Dir(m,x);var v=Dir(m,y);return u!=null&&v!=null&&Math.Abs(u[0]*v[0]+u[1]*v[1]+u[2]*v[2])>0.995;};
  while(left.Count>0){var c=new List<int>{left[0]};left.RemoveAt(0);bool grew=true;while(grew){grew=false;foreach(int x in left.ToList()){if(joined(c[0],x)){c.Insert(0,x);left.Remove(x);grew=true;}else if(joined(c[c.Count-1],x)){c.Add(x);left.Remove(x);grew=true;}}}chains.Add(c);}
  return chains;}
 static double[] Dir(StaadModel m,StaadMember x){StaadJoint a,b;if(!m.Joints.TryGetValue(x.A,out a)||!m.Joints.TryGetValue(x.B,out b))return null;double dx=b.X-a.X,dy=b.Y-a.Y,dz=b.Z-a.Z,l=Math.Sqrt(dx*dx+dy*dy+dz*dz);return l>0?new[]{dx/l,dy/l,dz/l}:null;}
 static double Len(StaadModel m,int member){StaadMember x;StaadJoint a,b;if(m==null||!m.Members.TryGetValue(member,out x)||!m.Joints.TryGetValue(x.A,out a)||!m.Joints.TryGetValue(x.B,out b))return double.NaN;return Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2)+Math.Pow(b.Z-a.Z,2))*m.ToMetre;}
 /* the end joints of a chain: the joint of the first / last member not shared with its neighbour */
 static void Ends(StaadModel m,List<int> c,out int j1,out int m1,out int j2,out int m2){m1=c[0];m2=c[c.Count-1];j1=-1;j2=-1;StaadMember a,b;
  if(m==null||!m.Members.TryGetValue(m1,out a)||!m.Members.TryGetValue(m2,out b))return;
  if(c.Count==1){j1=a.A;j2=a.B;return;}StaadMember n1,n2;m.Members.TryGetValue(c[1],out n1);m.Members.TryGetValue(c[c.Count-2],out n2);
  j1=n1!=null&&(a.A==n1.A||a.A==n1.B)?a.B:a.A;j2=n2!=null&&(b.A==n2.A||b.A==n2.B)?b.B:b.A;}
 /* the end joints of a member from the forces (without the model): the two joints printed for it */
 static int[] JointsOf(BeamProject p,int member){return p.Forces==null?new int[0]:p.Forces.Keys.Select(k=>k.Split('|')).Where(k=>k.Length==3&&k[0]==member.ToString(Ci)).Select(k=>int.Parse(k[2],Ci)).Distinct().ToArray();}
 /* hogging moment at a member end (kNm, positive = hogging): STAAD prints the end moments acting on the member in local axes - at the start
    MZ > 0 is hogging, at the end MZ < 0 is hogging */
 static double Hog(StaadModel m,int member,int joint,double mz){StaadMember x;bool start=m!=null&&m.Members.TryGetValue(member,out x)?joint==x.A:true;return start?mz:-mz;}
 /* roof: the beam's height is the highest level of the horizontal members of the model (without the model: the highest level among the RCDC designs) */
 internal static bool IsRoof(BeamProject p,RcdcBeam beam,List<int> chain){var m=p.Model;
  if(m!=null&&m.Joints.Count>0){double top=double.MinValue,own=double.NaN;foreach(var x in m.Members.Values){StaadJoint a,b;if(!m.Joints.TryGetValue(x.A,out a)||!m.Joints.TryGetValue(x.B,out b))continue;if(Math.Abs(m.H(a)-m.H(b))>0.01)continue;top=Math.Max(top,m.H(a));if(chain.Contains(x.No))own=m.H(a);}
   if(!double.IsNaN(own))return own>=top-0.05;}
  double lv=Rcdc.Num(beam.Level);var all=p.Beams.Select(x=>Rcdc.Num(x.Level)).Where(v=>!double.IsNaN(v)).ToList();return !double.IsNaN(lv)&&all.Count>0&&lv>=all.Max()-0.01;}
 /* owner's screenshot (7 December 2026): "end forces missing for some dead / live cases" did not say which - name the cases and what to print in STAAD */
 internal static string MissingNote(BeamProject p,IEnumerable<string> lost,IList<int> members){var l=lost.Distinct().OrderBy(x=>{double v;return double.TryParse(x,NumberStyles.Float,Ci,out v)?v:1e9;}).ToList();
  var inFile=new HashSet<string>(p.Forces==null?new string[0]:p.Forces.Keys.Select(k=>k.Split('|')).Where(k=>k.Length==3).Select(k=>k[1]));
  var none=l.Where(x=>!inFile.Contains(x)).ToList();var some=l.Where(x=>inFile.Contains(x)).ToList();var parts=new List<string>();
  if(none.Count>0)parts.Add("the .ANL has no MEMBER END FORCES of load case"+(none.Count>1?"s ":" ")+string.Join(", ",none)+" - in STAAD add LOAD LIST "+string.Join(" ",none)+" and PRINT MEMBER FORCES before FINISH, run again and reopen the .ANL");
  if(some.Count>0)parts.Add("load case"+(some.Count>1?"s ":" ")+string.Join(", ",some)+" printed without member"+(members.Count>1?"s ":" ")+string.Join(", ",members)+" - print the member forces of all members");
  return parts.Count==0?"end forces missing":string.Join("; ",parts);}
 internal static List<BeamDeflectionRow> Check(BeamProject p,RcdcBeam beam){var rows=new List<BeamDeflectionRow>();var s=p.Settings;var dead=Cases(s.DeadCases);var live=Cases(s.LiveCases);
  if(p.Forces==null||p.Forces.Count==0||dead.Count+live.Count==0)return rows;
  var members=beam.MemberIds();var chains=Chains(p.Model,members);var names=beam.BeamNames();
  double b=beam.B,h=beam.D,d=beam.Eff,fc=beam.Fc;if(!(b>0&&h>0&&d>0&&fc>0))return rows;double dc=h-d;
  for(int ci=0;ci<chains.Count;ci++){var c=chains[ci];var r=new BeamDeflectionRow{Beam=chains.Count==names.Count?names[ci]:string.Join(", ",names),Members=string.Join(", ",c)};
   int j1,m1,j2,m2;Ends(p.Model,c,out j1,out m1,out j2,out m2);
   if(p.Model==null){var js=JointsOf(p,c[0]);if(js.Length==2){j1=js[0];j2=js[1];}}
   if(j1<0||j2<0){r.Note=MissingNote(p,dead.Concat(live).Select(q=>q.ToString()),c);rows.Add(r);continue;}
   double L=c.Sum(x=>Len(p.Model,x));if(double.IsNaN(L)||!(L>0))L=beam.Length/1000*(chains.Count==names.Count||chains.Count==1?1:1);r.L=L;if(!(L>0)){r.Note="span not found";rows.Add(r);continue;}
   bool missing=false;var lost=new SortedSet<string>(StringComparer.Ordinal);Func<List<string>,int,int,int,double> hog=(cases,mem,jt,_)=>{double sum=0;foreach(var lc in cases){var f=Force(p,mem,lc,jt);if(f==null||f.Length<6){missing=true;lost.Add(lc);continue;}sum+=Hog(p.Model,mem,jt,f[5]);}return sum;};
   Func<List<string>,double> load=cases=>{double w=0;foreach(var mem in c){int[] js;StaadMember x;if(p.Model!=null&&p.Model.Members.TryGetValue(mem,out x))js=new[]{x.A,x.B};else js=JointsOf(p,mem);
     foreach(var lc in cases)foreach(int jt in js){var f=Force(p,mem,lc,jt);if(f==null||f.Length<2){missing=true;lost.Add(lc);continue;}w+=f[1];}}return w;};
   r.Wd=load(dead);r.Wl=load(live);r.M1d=hog(dead,m1,j1,0);r.M2d=hog(dead,m2,j2,0);r.M1l=hog(live,m1,j1,0);r.M2l=hog(live,m2,j2,0);
   if(missing){r.Note=MissingNote(p,lost,c);rows.Add(r);continue;}
   /* owner, 7 December 2026 (B7 - B10: a girder of two members carrying beams at the joint between them read 0 mm): with an interior joint at midspan, the midspan moment is the end moment at that joint (a load applied at the joint cancels out of the summed end shears, so W L / k0 missed it) */int jm=-1,km=-1;if(c.Count>1&&p.Model!=null){double mjRun=0,mjBest=double.MaxValue;for(int mk=0;mk<c.Count-1;mk++){mjRun+=Len(p.Model,c[mk]);StaadMember u0,u1;if(!p.Model.Members.TryGetValue(c[mk],out u0)||!p.Model.Members.TryGetValue(c[mk+1],out u1))continue;int sj=u0.A==u1.A||u0.A==u1.B?u0.A:u0.B==u1.A||u0.B==u1.B?u0.B:-1;if(sj<0)continue;double mjD=Math.Abs(mjRun-L/2);if(mjD<mjBest){mjBest=mjD;jm=sj;km=c[mk];}}if(mjBest>0.15*L){jm=-1;km=-1;}}Func<List<string>,double> midM=cases=>{double sum=0;foreach(var lc in cases){var f=Force(p,km,lc,jm);if(f==null||f.Length<6){missing=true;lost.Add(lc);continue;}sum-=Hog(p.Model,km,jm,f[5]);}return sum;};
   /* a cantilever: one end carries no shear and no moment */
   Func<int,int,double> endShear=(mem,jt)=>{double v=0;foreach(var lc in dead.Concat(live)){var f=Force(p,mem,lc,jt);if(f!=null)v+=Math.Abs(f[1])+Math.Abs(f[5]);}return v;};
   double e1=endShear(m1,j1),e2=endShear(m2,j2),tot=e1+e2;bool freeEnd2=tot>0&&e2<0.01*tot,freeEnd1=tot>0&&e1<0.01*tot;r.Cantilever=freeEnd1||freeEnd2;
   double k0=s.K0;bool atJoint=jm>=0&&!r.Cantilever;r.Mmd=r.Cantilever?Math.Abs(freeEnd2?r.M1d:r.M2d):atJoint?midM(dead):r.Wd*L/k0-(r.M1d+r.M2d)/2;r.Mml=r.Cantilever?Math.Abs(freeEnd2?r.M1l:r.M2l):atJoint?midM(live):r.Wl*L/k0-(r.M1l+r.M2l)/2;r.MidJoint=atJoint?jm:0;
   /* owner (7 December 2026, "pano yun multiple load cases ang liveload ko?"; "kung ano ang tama yun ang gawin"): only the live cases that increase this beam's
      deflection are taken (their own deflection term Mm - 0.1 (M1 + M2), at the support for a cantilever, is positive); a case that lifts it (pattern load on the
      next span) is left out - right for occupancy cases on different areas and for pattern cases alike */
   var liveC=live;{var used=new List<string>();var off=new List<string>();foreach(var lc in live){var one=new List<string>{lc};double w1=load(one),a1=hog(one,m1,j1,0),a2=hog(one,m2,j2,0);
     double t=r.Cantilever?(freeEnd2?a1:a2):(atJoint?midM(one):w1*L/k0-(a1+a2)/2)-0.1*(a1+a2);if(t>1e-9)used.Add(lc);else off.Add(lc);}
    if(off.Count>0&&used.Count>0){liveC=used;r.Wl=load(liveC);r.M1l=hog(liveC,m1,j1,0);r.M2l=hog(liveC,m2,j2,0);r.Mml=r.Cantilever?Math.Abs(freeEnd2?r.M1l:r.M2l):atJoint?midM(liveC):r.Wl*L/k0-(r.M1l+r.M2l)/2;}
    r.LiveUsed=string.Join(", ",liveC);r.LiveLeft=used.Count>0?string.Join(", ",off):"";}
   /* section at midspan (cantilever: at the support, top steel in tension) */
   int ti=r.Cantilever?(freeEnd2?3:5):1,ci2=r.Cantilever?(freeEnd2?0:2):4;r.As=beam.AsPrv(ti);r.AsC=beam.AsPrv(ci2);if(double.IsNaN(r.AsC))r.AsC=0;
   if(!(r.As>0)){r.Note="steel provided not read";rows.Add(r);continue;}
   r.Ec=Ec(fc);double n=Es/r.Ec;r.Ig=b*h*h*h/12;r.Mcr=Fr(fc)*r.Ig/(h/2)/1e6;double cr;r.Icr=Icr(b,d,r.As,r.AsC,dc,n,out cr);r.Cr=cr;r.Dt=d;r.Dc=dc;
   double mDL=r.Mmd+r.Mml;r.IeD=Ie(r.Mcr,r.Mmd,r.Ig,r.Icr);r.IeDL=Ie(r.Mcr,mDL,r.Ig,r.Icr);double Lmm=L*1000;
   r.DeltaD=Delta(Lmm,r.Ec,r.IeD,r.Mmd,r.Cantilever?0:r.M1d,r.Cantilever?0:r.M2d,r.Cantilever);
   r.DeltaDL=Delta(Lmm,r.Ec,r.IeDL,mDL,r.Cantilever?0:r.M1d+r.M1l,r.Cantilever?0:r.M2d+r.M2l,r.Cantilever);r.DeltaL=Math.Max(0,r.DeltaDL-r.DeltaD);
   if(s.SustainedAuto){double num=0,den=0,avg=0;var parts=new List<string>();foreach(var lc in liveC){string tt;p.Titles.TryGetValue(lc,out tt);string why;double fr=BeamDeflectionSettings.SustainedFraction(tt,out why);avg+=fr;parts.Add(lc+" "+why);
     var one=new List<string>{lc};double w1=load(one),a1=hog(one,m1,j1,0),a2=hog(one,m2,j2,0);double mm=r.Cantilever?Math.Abs(freeEnd2?a1:a2):w1*L/k0-(a1+a2)/2;mm=Math.Max(0,mm);num+=fr*mm;den+=mm;}
    r.SusFrac=den>1e-9?num/den:liveC.Count>0?avg/liveC.Count:0;r.SusBasis="automatic: "+(parts.Count==0?"no live case":string.Join("; ",parts))+(liveC.Count>1?" (weighted by the midspan moment of each case)":"");}
   else{r.SusFrac=s.SustainedLive;r.SusBasis="typed";}
   r.RhoP=r.AsC/(b*d);r.DeltaSus=r.DeltaD+r.SusFrac*r.DeltaL;
   for(int q=0;q<4;q++){r.LambdaBy[q]=BeamDeflectionSettings.XiAll[q]/(1+50*r.RhoP);r.LongBy[q]=r.LambdaBy[q]*r.DeltaSus+r.DeltaL;}
   r.Lambda=r.LambdaBy[3];r.LongTerm=r.LongBy[3];
   /* the allowable deflection is chosen by itself (owner, 2 December 2026: "automatic na yung allow deflection"): a beam at the roof (the highest beam level)
      takes rows 1 and 4 (L/180, L/240); a floor beam rows 2 and 3 (L/360, L/480 - partitions and finishes likely to be damaged, the stricter) */
   bool roof=IsRoof(p,beam,c);r.Roof=roof;r.RowLive=roof?1:2;r.LimLive=Lmm/(roof?180:360);r.RatioLive=r.DeltaL/r.LimLive;
   r.RowAfter=roof?4:3;r.LimAfter=Lmm/(roof?240:480);r.RatioAfter=r.LongTerm/r.LimAfter;for(int q=0;q<4;q++)r.RatioBy[q]=r.LongBy[q]/r.LimAfter;
   r.Checked=true;r.Ok=r.RatioLive<=1&&(double.IsNaN(r.RatioAfter)||r.RatioAfter<=1);rows.Add(r);}
  return rows;}
}
static class BeamReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(fmt,Ci);}
 static readonly Color Ink=Color.FromArgb(34,40,49),Muted=Color.FromArgb(90,98,110),Steel=Color.FromArgb(150,40,40),Tie=Color.FromArgb(40,110,160),Bad=Color.FromArgb(255,230,226),Concrete=Color.FromArgb(236,238,241);
 static void T(Graphics g,string s,float x,float y,float w,float h,float size=7,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,h,size,bold,c);}
 internal static string Describe(RcdcBeam x){return (x.BeamNames().Count>1?"Beams ":"Beam ")+x.Beams+"  ·  "+F(x.B,"0")+" × "+F(x.D,"0")+" mm  ·  L "+F(x.Length/1000,"0.00")+" m"+(x.Level!=""?"  ·  level "+x.Level:"")+(x.Type!=""?"  ·  "+x.Type.ToLowerInvariant():"");}
 internal static string Status(RcdcBeam x,List<BeamDeflectionRow> d){double q=Math.Max(Z(x.FlexRatio),Z(x.ShearRatio));bool defl=d!=null&&d.Any(r=>r.Checked&&!r.Ok);return q>1||defl?"NOT OK":"OK";}
 static double Z(double v){return double.IsNaN(v)?0:v;}
 internal static RichReport Build(BeamProject p,bool steps){var rep=new RichReport(p.App?"BEAM DESIGN REPORT (STAAD / NSCP 2015)":"BEAM DESIGN REPORT (STAAD / RCDC)"){Compact=true,GroupRoom=320};int sec=0;var Sx=p.Settings;
  var defl=p.Beams.ToDictionary(x=>x,x=>BeamDeflectionRc.Check(p,x));
  var contents=new List<string[]>{new[]{"1","Project and basis","design code, sources, method"},new[]{"2","Summary of results","every beam design: flexure, shear and deflection ratios"},
   new[]{"3","Design calculations","by group, then beam: data, elevation and sections, flexure, shear"+(steps?(p.App?", calculation steps":", RCDC steps"):"")},new[]{"4","Deflection check (NSCP 2015 424.2)","limits, service-load deflections of every beam from the STAAD analysis, calculation of each beam"}};
  rep.Table(new[]{"No.","Contents","Covers"},contents,new float[]{6,34,60});
  rep.SideTab("BASIS");if(p.App)rep.Heading(++sec+"  PROJECT AND BASIS").Paragraph("This report sets out the design of reinforced concrete beams from the STAAD.Pro analysis to NSCP 2015 (ACI 318-14). The forces are the STAAD member end forces of the design load combinations (.ANL), taken in each member's own axes, so inclined beams are designed the same way; between the end forces the load on each member is taken as uniform. Each beam is split into spans at the columns and designed at the left face, midspan and right face for flexure, by zone for shear (capacity design of 418.6.5 for a special moment frame) and for torsion; the deflection check of section 4 uses the STAAD service load cases (NSCP 2015 424.2).");
  else rep.Heading(++sec+"  PROJECT AND BASIS").Paragraph("This report sets out the design of the reinforced concrete beams of the structure from the STAAD.Pro analysis and the RCDC beam design to NSCP 2015. Every moment, area of steel and shear value of the design is the value RCDC reported in its beam design calculations. RCDC does not check deflection: the deflection check of section 4 is computed here from the STAAD service load cases (NSCP 2015 424.2), with the section and reinforcement of the RCDC design.");
  var basis=new List<string[]>();foreach(var k in new[]{"Project Name","Client Name","Engineer Name","Design File","Analysis File","Analysis Last Modified","Level Designed"}){string v;if(p.Header.TryGetValue(k,out v))basis.Add(new[]{k,v});}
  basis.Add(new[]{"Beam designs",p.Beams.Count.ToString(Ci)});basis.Add(new[]{"Beams",p.Beams.Sum(x=>x.BeamNames().Count).ToString(Ci)});ColumnReport.Pairs(rep,basis);
  if(p.CodeRefs.Count>0)rep.Table(new[]{"Item","Definition","NSCP 2015 clause / table"},CodeTerms.Rows(p.CodeRefs),new float[]{28,42,30});
  if(p.Notation.Count>0){rep.Part("Notation (RCDC)");rep.Table(new[]{"Symbol","Definition","Symbol","Definition"},Enumerable.Range(0,(p.Notation.Count+1)/2).Select(i=>new[]{p.Notation[2*i][0],p.Notation[2*i][1],2*i+1<p.Notation.Count?p.Notation[2*i+1][0]:"",2*i+1<p.Notation.Count?p.Notation[2*i+1][1]:""}),new float[]{11,39,11,39});}
  /* 2 summary */
  rep.SideTab("SUMMARY");rep.Heading(++sec+"  SUMMARY OF RESULTS");
  var sum=Ordered(p).Select(x=>{var dl=BeamDeflectionRc.Exempt(x)?new List<BeamDeflectionRow>():defl[x].Where(r=>r.Checked).ToList();double dq=dl.Count==0?double.NaN:dl.Max(r=>Math.Max(r.RatioLive,Z(r.RatioAfter)));double hm,ff;string dv0;if(dl.Count==0&&BeamDeflectionRc.MinDepth(x,out hm,out dv0,out ff))dq=hm/x.D;
   return new[]{x.Group,x.Beams,x.Level,F(x.B,"0")+"×"+F(x.D,"0"),F(x.Length/1000,"0.00"),x.Bars(1)+" / "+x.Bars(3),x.Stirrups(0),F(x.FlexRatio,"0.000"),F(x.ShearRatio,"0.000"),F(dq,"0.000"),Status(x,BeamDeflectionRc.Exempt(x)?null:defl[x])};}).ToList();
  rep.Paragraph("Ratios: As,req / As,prv, Av,req / Av,prv, δ / δallow (or hmin / h).",true);
  rep.Table(new[]{"Group","Beams","Level","b×h (mm)","L (m)","Bottom mid / top left","Stirrups at supports","Flexure","Shear","Deflection","Status"},sum,new float[]{7,11,7,9,6,18,13,8,7,9,7},x=>x[10]!="OK"?Bad:(Color?)null);
  /* 3 design (the deflection has its own chapter after it: owner, 8 December 2026, "ihiwalay mo yung deflection check ibang Chapter") */
  rep.SideTab("DESIGN");rep.Heading(++sec+"  DESIGN CALCULATIONS");
  int gi=0;foreach(var grp in p.Beams.GroupBy(x=>new{x.Level,x.Group}).OrderBy(g=>Rcdc.Num(g.Key.Level)).ThenBy(g=>SlabGroups.SortKey(g.Key.Group))){gi++;var list=grp.ToList();if(gi>1)rep.Space();string gname=(grp.Key.Group==""?"Beams":"Group "+grp.Key.Group)+(grp.Key.Level!=""?"  ·  level "+grp.Key.Level:"");rep.SideTab((grp.Key.Group==""?"BEAMS":grp.Key.Group)+(grp.Key.Level!=""?" "+grp.Key.Level:""));
   rep.GroupTitle(sec+"."+gi+"  "+gname).Paragraph(list.Count+" design(s): "+string.Join("; ",list.Select(x=>x.Beams)),true);
   int bi=0;foreach(var x in list){bi++;if(bi>1)rep.Space(14);rep.SubTitle(sec+"."+gi+"."+bi+"  "+Describe(x));Body(rep,p,x,defl[x],steps);}}
  /* 4 deflection: limits, the table of every beam, then the calculation sheet of each beam by group */
  rep.SideTab("DEFLECTION");rep.Heading(++sec+"  DEFLECTION CHECK (NSCP 2015 409.3.1.1 / 424.2)");
  /* NSCP 2015 409.3.1.1: a beam at least as deep as Table 409.3.1.1 needs no computed deflection (owner, 8 December 2026: "lahat ba kailangan ilagay
     ng computation sa deflection?"); only the beams below hmin get the computed 424.2 check and their calculation sheet */
  rep.Part("Step 1 - minimum depth, Table 409.3.1.1 (every beam)");
  rep.Paragraph("hmin = L / 18.5 (one end continuous), L / 8 (cantilever), × (0.4 + fy / 700) when fy ≠ 420 MPa. h ≥ hmin: deflection need not be computed (409.3.1.1, beams not supporting or attached to partitions or other construction likely to be damaged by large deflections). h < hmin: computed in Step 2.",true);
  var mrows=new List<string[]>();foreach(var x in Ordered(p)){double hmin,fyf;string dv;bool ok=BeamDeflectionRc.MinDepth(x,out hmin,out dv,out fyf);bool comp=defl[x].Any(r=>r.Checked);
   mrows.Add(new[]{x.Group,x.Level,x.Beams,F(x.Length,"0"),"L / "+dv+(fyf!=1?" × "+F(fyf,"0.000"):""),ok?F(hmin,"0"):"-",F(x.D,"0"),ok?F(hmin/x.D,"0.000"):"-",!ok?(comp?"computed (Step 2)":"not read"):x.D>=hmin?"OK, not computed":comp?"computed (Step 2)":"open the .ANL"});}
  rep.Table(new[]{"Group","Level","Beams","L (mm)","hmin","hmin (mm)","h (mm)","hmin / h","Result"},mrows,new float[]{9,8,17,9,14,10,9,9,15},r=>r[8]=="open the .ANL"||r[8]=="not read"?Bad:(Color?)null);
  var need=Ordered(p).Where(x=>!BeamDeflectionRc.Exempt(x)).ToList();
  if(need.Count==0)rep.Paragraph("Every beam meets the minimum depth: no computed deflection is needed.",true);
  else{rep.Part("Step 2 - computed deflection, 424.2 (beams with h < hmin)");
  rep.Paragraph("Ie = Eq. 424.2.3.5a at midspan (support for a cantilever); Ec = 4700 √f'c; fr = 0.62 √f'c; cracked section of the "+(p.App?"designed":"RCDC")+" bars.",true);
  rep.Paragraph("Mm = W L / "+F(Sx.K0,"0")+" - (M1 + M2) / 2 (girder of several members: STAAD end moment at the midspan joint);  Δ = 5 L² / (48 Ec Ie) [Mm - 0.1 (M1 + M2)];  cantilever Δ = Ms L² / (4 Ec Ie).",true);
  rep.Paragraph("Live load: only the cases that increase Δ.  Long term: λΔ = ξ / (1 + 50 ρ'), ξ = 2.0 (5 years) governs.  Sustained live: "+(Sx.SustainedAuto?"storage 100 %, roof 0 %, floor 25 % (assumed)":F(Sx.SustainedLive*100,"0")+" %")+".",true);
  rep.Paragraph("Definitions: W = span load (Σ FY), M1, M2 = end moments (hogging +), Mm = midspan moment, Ms = support moment, ΔD / ΔL = dead / live deflection, ρ' = compression steel ratio.",true);
  /* the allowable deflections (owner, 2 December 2026: "allowable deflection as per NSCP 2015") */
  rep.Paragraph("Maximum permissible computed deflections, NSCP 2015 Table 424.2.2 ",false,true);
  var lim=new List<string[]>{new[]{"1","Flat roof, finishes not likely damaged","ΔL (Lr, S, R)","L / 180","roof beams"},
   new[]{"2","Floor, finishes not likely damaged","ΔL","L / 360","floor beams"},
   new[]{"3","Roof / floor, finishes likely damaged","λΔ ΔD + ΔL","L / 480","floor beams"},
   new[]{"4","Roof / floor, finishes not likely damaged","λΔ ΔD + ΔL","L / 240","roof beams"}};
  rep.Table(new[]{"No.","Member","Deflection","Limit","Used for"},lim,new float[]{6,44,22,12,16});
  rep.Paragraph("Dead load cases: "+(Sx.DeadCases==""?"-":Sx.DeadCases)+Titles(p,Sx.DeadCases)+".   Live load cases: "+(Sx.LiveCases==""?"-":Sx.LiveCases)+Titles(p,Sx.LiveCases)+".",true);
   if(!need.Any(x=>defl[x].Any(r=>r.Checked)))rep.Paragraph(p.Forces==null?"Not computed: open the STAAD analysis output (.ANL with MEMBER END FORCES of the dead and live load cases, and the .std)"+(p.App?"":" on the RCDC files tab")+".":"Not computed: name the dead and live service load cases on the Deflection tab.",false,true);
   else{var drows=new List<string[]>();foreach(var x in need)foreach(var r in defl[x])drows.Add(r.Checked?new[]{x.Group,x.Level,r.Beam,r.Members,F(r.L,"0.00")+(r.Cantilever?" (cant.)":""),F(r.Mmd,"0.0")+" / "+F(r.Mml,"0.0"),F(r.Mcr,"0.0"),F(r.DeltaL,"0.00")+" ≤ "+F(r.LimLive,"0.0"),r.RowAfter==0?"-":F(r.LongTerm,"0.00")+" ≤ "+F(r.LimAfter,"0.0"),F(Math.Max(r.RatioLive,Z(r.RatioAfter)),"0.000"),r.Ok?"OK":"NOT OK"}:new[]{x.Group,x.Level,r.Beam,r.Members,"-","-","-","-","-","-","not checked: "+r.Note});
    rep.Table(new[]{"Group","Level","Beam","Members","L (m)","Mm D / L (kNm)","Mcr (kNm)","ΔL (mm)","λΔ ΔD + ΔL (mm)","Ratio","Result"},drows,new float[]{8,7,7,10,6,11,7,11,13,7,13},x=>x[10]!="OK"?Bad:(Color?)null);}
   rep.Part("Calculation of each beam with h < hmin");int dg=0;foreach(var grp in need.GroupBy(x=>new{x.Level,x.Group}).OrderBy(g=>Rcdc.Num(g.Key.Level)).ThenBy(g=>SlabGroups.SortKey(g.Key.Group))){dg++;if(dg>1)rep.Space();
    rep.GroupTitle(sec+"."+dg+"  "+(grp.Key.Group==""?"Beams":"Group "+grp.Key.Group)+(grp.Key.Level!=""?"  ·  level "+grp.Key.Level:""));
    int db=0;foreach(var x in grp){db++;if(db>1)rep.Space(14);rep.SubTitle(sec+"."+dg+"."+db+"  "+Describe(x));Deflection(rep,p,x,defl[x]);}}}
  return rep;}
 internal static List<RcdcBeam> Ordered(BeamProject p){return p.Beams.OrderBy(x=>{double v=Rcdc.Num(x.Level);return double.IsNaN(v)?0:v;}).ThenBy(x=>SlabGroups.SortKey(x.Group)).ThenBy(x=>SlabGroups.SortKey(x.Beams)).ToList();}
 static string Titles(BeamProject p,string cases){var l=(cases??"").Split(new[]{',',';',' ','+'},StringSplitOptions.RemoveEmptyEntries).Select(t=>{string v;var id=Regex.Match(t,@"^\d+").Value;return p.Titles.TryGetValue(id,out v)?id+" "+Regex.Replace(Regex.Replace(v,@"LOADTYPE\s+\S+(\s+REDUCIBLE)?\s*","",RegexOptions.IgnoreCase),@"^TITLE\s+","",RegexOptions.IgnoreCase).Trim():"";}).Where(t=>t!="").ToList();return l.Count==0?"":" ("+string.Join("; ",l)+")";}
 static void Body(RichReport rep,BeamProject p,RcdcBeam x,List<BeamDeflectionRow> defl,bool steps){
  ColumnReport.Pairs(rep,x.Data.Where(kv=>!kv.Key.StartsWith("Design Code")&&kv.Value!="").Select(kv=>new[]{kv.Key,kv.Value}).ToList());
  rep.Figure(170,(g,r)=>Draw(g,r,x),"Elevation with the top and bottom bars and the stirrup spacing of each zone, and the sections at the left support, midspan and right support, to scale");
  var fl=new List<string[]>();string[] names={"Bottom, left","Bottom, mid","Bottom, right","Top, left","Top, mid","Top, right"};
  for(int i=0;i<6;i++){double q=x.AsReq(i)/x.AsPrv(i);fl.Add(new[]{names[i],F(x.Mu(i)),F(x.AsReq(i),"0.0"),x.Bars(i),F(x.AsPrv(i),"0.0"),F(q,"0.000"),double.IsNaN(q)?"-":q<=1?"OK":"NOT OK"});}
  rep.Part("Flexure").Table(new[]{"Section","Mu (kNm)","As,req (mm²)","Bars","As,prv (mm²)","Ratio","Result"},fl,new float[]{18,12,14,16,14,12,14},r=>r[6]=="NOT OK"?Bad:(Color?)null);
  var sh=new List<string[]>();string[] zn={"Left","Mid","Right"};for(int i=0;i<3;i++){double q=x.AvReq(i)/x.AvPrv(i);sh.Add(new[]{zn[i],F(x.Vu(i)),F(x.AvReq(i),"0.0"),x.Stirrups(i),F(x.AvPrv(i),"0.0"),F(q,"0.000"),double.IsNaN(q)?"-":q<=1?"OK":"NOT OK"});}
  rep.Part("Shear and torsion (stirrups)").Table(new[]{"Zone","Vu (kN)","Av,req (mm²/m)","Stirrups","Av,prv (mm²/m)","Ratio","Result"},sh,new float[]{12,12,16,20,16,12,12},r=>r[6]=="NOT OK"?Bad:(Color?)null);
  if(steps)Calculation(rep,x,p.App);}
 /* the deflection of each beam as a calculation sheet */
 static void Deflection(RichReport rep,BeamProject p,RcdcBeam x,List<BeamDeflectionRow> defl){
  if(defl.Count==0||defl.All(r=>!r.Checked)){
   /* no computed check (no .ANL, no dead / live cases in it, or none read for this beam): the minimum depth of Table 409.3.1.1 from the data */
   string why=p.Forces==null?"the STAAD analysis output (.ANL) is not open":defl.Count==0?"no dead / live load cases in the analysis output":defl[0].Note;
   double hmin,fyf;string dv;if(!BeamDeflectionRc.MinDepth(x,out hmin,out dv,out fyf)){rep.Paragraph("Not checked - "+why+"; span or depth not read.",true);return;}
   bool cant=dv=="8";rep.Paragraph("Minimum depth, NSCP 2015 Table 409.3.1.1 (the computed deflection of 424.2 is not available: "+why+"):",true);
   rep.Calc("","Support condition",cant?"cantilever":"one end continuous (end continuity not in the RCDC report; safe for interior spans)","L / "+dv);
   if(fyf!=1)rep.Calc("","fy factor","0.4 + fy / 700 = 0.4 + "+F(x.Fy,"0")+" / 700",F(fyf,"0.000"));
   rep.Calc("","Minimum depth","hmin = L / "+dv+(fyf!=1?" × "+F(fyf,"0.000"):"")+" = "+F(x.Length,"0")+" / "+dv+(fyf!=1?" × "+F(fyf,"0.000"):""),F(hmin,"0")+" mm");
   rep.Calc("","Depth provided","h = "+F(x.D,"0")+" mm "+(x.D>=hmin?"≥":"<")+" hmin = "+F(hmin,"0")+" mm",x.D>=hmin?"OK":"compute");
   rep.Paragraph(x.D>=hmin?"Deflections need not be computed (409.3.1.1), as the beam does not support or attach to partitions or other construction likely to be damaged by large deflections; otherwise the computed check of 424.2 needs the member forces of the dead and live load cases (.ANL).":"h is less than the minimum depth: the computed deflection check of 424.2 needs the member forces of the dead and live load cases in the STAAD analysis output (.ANL).",true);return;}
  var s=p.Settings;foreach(var r in defl){if(defl.Count>1||true)rep.Paragraph("Beam "+r.Beam+"  (STAAD member"+(r.Members.Contains(",")?"s ":" ")+r.Members+")",true);
   if(!r.Checked){rep.Paragraph("Not checked: "+r.Note+".",true);continue;}
   double fc=x.Fc;rep.Calc("","Modulus of elasticity","Ec = 4700 √f'c = 4700 √"+F(fc,"0.#"),F(r.Ec,"0")+" MPa").Calc("","Modulus of rupture","fr = 0.62 √f'c = 0.62 √"+F(fc,"0.#"),F(BeamDeflectionRc.Fr(fc),"0.00")+" MPa")
    .Calc("","Gross moment of inertia","Ig = b h³ / 12 = "+F(x.B,"0")+" × "+F(x.D,"0")+"³ / 12",F(r.Ig/1e6,"0")+" ×10⁶ mm⁴").Calc("","Cracking moment","Mcr = fr Ig / yt = "+F(BeamDeflectionRc.Fr(fc),"0.00")+" × "+F(r.Ig/1e6,"0")+"×10⁶ / "+F(x.D/2,"0"),F(r.Mcr,"0.0")+" kNm")
    .Calc("","Cracked section ("+(r.Cantilever?"support":"midspan")+")","n = Es / Ec = "+F(BeamDeflectionRc.Es/r.Ec,"0.00")+", As = "+F(r.As,"0")+" mm², As' = "+F(r.AsC,"0")+" mm², d = "+F(r.Dt,"0")+", d' = "+F(r.Dc,"0")+" → c = "+F(r.Cr,"0.0")+" mm",F(r.Icr/1e6,"0")+" ×10⁶ mm⁴")
    .Calc("","Span and service loads","L = "+F(r.L,"0.000")+" m"+(r.Cantilever?" (cantilever)":"")+"; live cases "+(r.LiveUsed==""?"-":r.LiveUsed)+(r.LiveLeft!=""?" (left out, they reduce this beam's deflection: "+r.LiveLeft+")":"")+"; WD = Σ FY = "+F(r.Wd,"0.0")+" kN, WL = "+F(r.Wl,"0.0")+" kN; M1 / M2 (D) = "+F(r.M1d,"0.0")+" / "+F(r.M2d,"0.0")+", (L) = "+F(r.M1l,"0.0")+" / "+F(r.M2l,"0.0")+" kNm","")
    .Calc("","Service moment "+(r.Cantilever?"at the support":"at midspan"),r.Cantilever?"Ms (D) = "+F(r.Mmd,"0.0")+", Ms (L) = "+F(r.Mml,"0.0"):r.MidJoint>0?"Mm = STAAD end moment at the midspan joint "+r.MidJoint+" (beams framing in there): D "+F(r.Mmd,"0.0")+", L "+F(r.Mml,"0.0"):"Mm = W L / "+F(s.K0,"0")+" - (M1 + M2) / 2: D "+F(r.Mmd,"0.0")+", L "+F(r.Mml,"0.0"),F(r.Mmd+r.Mml,"0.0")+" kNm (D + L)")
    .Calc("","Effective moment of inertia","Ie = (Mcr/Ma)³ Ig + [1 - (Mcr/Ma)³] Icr ≤ Ig: Ie,D = "+F(r.IeD/1e6,"0")+"×10⁶, Ie,D+L",F(r.IeDL/1e6,"0")+" ×10⁶ mm⁴")
    .Calc("","Immediate deflection",(r.Cantilever?"Δ = Ms L² / (4 Ec Ie)":"Δ = 5 L² / (48 Ec Ie) [Mm - 0.1 (M1 + M2)]")+": ΔD = "+F(r.DeltaD,"0.00")+", ΔD+L = "+F(r.DeltaDL,"0.00")+", ΔL = ΔD+L - ΔD",F(r.DeltaL,"0.00")+" mm")
    .Calc("","Live load limit (Table 424.2.2 row "+r.RowLive+")","ΔL ≤ L / "+(r.RowLive==1?"180":"360")+" = "+F(r.LimLive,"0.0")+" mm; ratio "+F(r.RatioLive,"0.000"),r.RatioLive<=1?"OK":"NOT OK",true);
   if(r.RowAfter>0){rep.Calc("","Sustained live load ("+r.SusBasis+")","Δsus = ΔD + "+F(r.SusFrac,"0.00")+" ΔL = "+F(r.DeltaD,"0.00")+" + "+F(r.SusFrac,"0.00")+" × "+F(r.DeltaL,"0.00"),F(r.DeltaSus,"0.00")+" mm")
     .Calc("","Compression steel ratio","ρ' = As' / (b d) = "+F(r.AsC,"0")+" / ("+F(x.B,"0")+" × "+F(r.Dt,"0")+")",F(r.RhoP,"0.0000"));
    for(int q=0;q<4;q++)rep.Calc("","After attachment, "+BeamDeflectionSettings.XiNames[q]+" (row "+r.RowAfter+")","λΔ = "+F(BeamDeflectionSettings.XiAll[q],"0.0")+" / (1 + 50 ρ') = "+F(r.LambdaBy[q],"0.000")+"; λΔ Δsus + ΔL = "+F(r.LongBy[q],"0.00")+" ≤ L / "+(r.RowAfter==3?"480":"240")+" = "+F(r.LimAfter,"0.0")+" mm; ratio "+F(r.RatioBy[q],"0.000"),r.RatioBy[q]<=1?"OK":"NOT OK",q==3);}}}
 /* RCDC's calculation as a calculation sheet: titles as lettered blocks, statements two to a row, grids as tables */
 static void Calculation(RichReport rep,RcdcBeam x,bool app=false){if(x.Steps.Count==0)return;rep.Part(app?"Design calculation":"Design calculation (RCDC)");var kv=new List<string[]>();string[] half=null;int h1=0,h2=0,h3=0;var grid=new List<string[]>();
  Action flushKv=()=>{if(kv.Count>0)rep.Sheet(kv.ToList(),new float[]{30,20,30,20});kv.Clear();half=null;};
  Action flushGrid=()=>{if(grid.Count>1){int n=grid.Max(r=>r.Length);var all=grid.Select(r=>r.Concat(Enumerable.Repeat("",n)).Take(n).ToArray()).ToList();/* RCDC grids (Left / Mid / Right): empty columns out and taller rows (owner, 7 December 2026: "masyadong magkakadikit dikit") */var keep=Enumerable.Range(0,n).Where(i=>i==0||all.Any(r=>r[i].Trim()!="")).ToArray();var rows=all.Select(r=>keep.Select(i=>r[i]).ToArray()).ToList();rep.Table(rows[0],rows.Skip(1),keep.Select(i=>i==0?1.6f:1f).ToArray(),-1,15f,null);}else if(grid.Count==1)kv.Add(new[]{"\t"+string.Join("  ",grid[0].Where(c=>c!=""))});grid.Clear();};
  foreach(var r in x.Steps){var f=r.Where(c=>c!="").ToList();if(f.Count==0)continue;
   if(f.Count==1&&(f[0]=="\u0005FLEX"||f[0]=="\u0005SHEAR")){flushGrid();flushKv();bool fl=f[0]=="\u0005FLEX";var src=fl?x.Flexure:x.Shear;if(src.Count==0)continue;rep.Paragraph(fl?"For longitudinal reinforcement (RCDC table)":"For transverse reinforcement (RCDC table)",false,true);rep.Table(fl?new[]{"","Bottom left","Bottom mid","Bottom right","Top left","Top mid","Top right"}:new[]{"","Left","Mid","Right"},src.Select(e=>new[]{e.Key}.Concat(e.Value).ToArray()),fl?new float[]{2.6f,1,1,1,1,1,1}:new float[]{2.6f,1,1,1},-1,15f,null);continue;}
   int eq=Array.FindIndex(r,c=>c=="="||c==":");
   if(f.Count==1&&eq<0){flushGrid();string t=f[0];int lv=Level(t);/* forced levels of the app's own steps */if(t.StartsWith("\u0002")){lv=2;t=t.Substring(1);}else if(t.StartsWith("\u0003")){lv=3;t=t.Substring(1);}
    /* RCDC's parts and their sub parts (owner, 2 December 2026: "baka may sub ang D maximum spacing"): Maximum Spacing Criteria > Basic / For Torsion /
       For Ductility > Left Section, Right Section / Mid Section; Note: Calculation of Ast > Where; Skin reinforcement > Spacing Criteria */
    if(lv==1){kv.Add(new[]{"\u0001"+(char)('A'+Math.Min(25,h1++))+".  "+t});h2=0;h3=0;half=null;}
    else if(lv==2&&h1>0){kv.Add(new[]{"\u0002"+(char)('A'+h1-1)+"."+(++h2)+"  "+t});h3=0;half=null;}
    else if(lv==3&&h1>0&&h2>0){kv.Add(new[]{"\u0003"+(char)('A'+h1-1)+"."+h2+"."+(++h3)+"  "+t});half=null;}
    else kv.Add(new[]{"\t"+t});continue;}
   if(eq>0){flushGrid();string label=string.Join(" ",r.Take(eq).Where(c=>c!=""));string val=string.Join(" ",r.Skip(eq+1).Where(c=>c!=""));if(label==""){kv.Add(new[]{"\t   "+r[eq]+" "+val});half=null;continue;}
    if(label.Length>34||val.Length>30){kv.Add(new[]{"\t"+label+" "+r[eq]+" "+val});half=null;continue;}
    if(half!=null){half[2]=label;half[3]=val;half=null;}else{half=new[]{label,val,"",""};kv.Add(half);}continue;}
   if(grid.Count==0)flushKv();grid.Add(r);}
  flushGrid();flushKv();}
 static int Level(string t){t=t.Trim();if(t.Length>60||Regex.IsMatch(t,@"Hence|^\(|[<>]|,\s*$"))return 0;
  if(Regex.IsMatch(t,@"^(Basic|For Torsion|For Ductility.*|Where,?|Spacing Criteria|For Sway Shear)$",RegexOptions.IgnoreCase))return 2;
  if(Regex.IsMatch(t,@"^(Left Section.*|Right Section.*|Mid Section)$",RegexOptions.IgnoreCase))return 3;return 1;}
 static List<double[]> BarsOf(string text){var l=new List<double[]>();foreach(Match m in Regex.Matches(text??"",@"(\d+)\s*-\s*[#Ø]?\s*(\d+)"))l.Add(new[]{double.Parse(m.Groups[1].Value,Ci),double.Parse(m.Groups[2].Value,Ci)});return l;}
 /* elevation (bars and stirrup zones) and the three sections */
 static void Draw(Graphics g,RectangleF r,RcdcBeam x){double b=x.B,h=x.D,L=x.Length;if(!(b>0&&h>0)){T(g,"Section not read",r.X,r.Y,r.Width,12);return;}if(!(L>0))L=6000;
  var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  /* elevation: 58 % of the width */
  var e=new RectangleF(r.X+4,r.Y+16,r.Width*0.56f,r.Height-44);float ex=e.X+14,ew=e.Width-28;float eh=Math.Min(e.Height*0.55f,(float)(ew*h/L*3));if(eh<34)eh=34;float ey=e.Y+(e.Height-eh)/2;
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ex,ey,ew,eh);using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,ex,ey,ew,eh);
  /* supports (columns) at both ends, hatched */
  using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(168,176,186),Color.FromArgb(226,230,235)))foreach(float sx in new[]{ex-12,ex+ew}){g.FillRectangle(hb,sx,ey-14,12,eh+28);}
  float cov=eh*(float)((double.IsNaN(x.Cover)?40:x.Cover)+15)/(float)h;
  /* stirrups by zone: support zones 2h each (418.6.4.1), the middle between */
  float zl=(float)Math.Min(0.33,2*h/L)*ew;string[] lab={x.Stirrups(0),x.Stirrups(1),x.Stirrups(2)};double[] sp=lab.Select(t=>Rcdc.Num(Regex.Match(t??"",@"@\s*(\d+)").Groups[1].Value)).ToArray();
  float[][] zones={new[]{ex,ex+zl},new[]{ex+zl,ex+ew-zl},new[]{ex+ew-zl,ex+ew}};
  using(var tp=new Pen(Tie,0.6f))for(int z=0;z<3;z++){double s=sp[z];if(double.IsNaN(s)||s<=0)continue;float step=(float)(s/L)*ew;if(step<1.6f)step=1.6f;for(float xx=zones[z][0]+step/2;xx<zones[z][1];xx+=step)g.DrawLine(tp,xx,ey+2,xx,ey+eh-2);}
  using(var dp=new Pen(Muted,0.5f){DashStyle=DashStyle.Dash}){g.DrawLine(dp,ex+zl,ey-4,ex+zl,ey+eh+4);g.DrawLine(dp,ex+ew-zl,ey-4,ex+ew-zl,ey+eh+4);}
  /* bars: top and bottom continuous through the supports */
  using(var bp=new Pen(Steel,1.4f)){g.DrawLine(bp,ex-8,ey+cov,ex+ew+8,ey+cov);g.DrawLine(bp,ex-8,ey+eh-cov,ex+ew+8,ey+eh-cov);
   /* the added bars of each zone (the groups after the first: "3-Ø20 2-Ø20" = 3 continuous + 2 added) in a second layer over their own
      length - at the supports from the column face to about 0.3 L, at midspan the bottom bars to about 0.15 L from each support, the top bars
      over the middle half - with a tick at each cut end (owner, 3 December 2026: elevation drew only the continuous bars) */
   float lay=Math.Max(4f,eh*(float)(25+20)/(float)h);
   float[][] reach={new[]{ex-8,ex+ew*0.3f},null,new[]{ex+ew*0.7f,ex+ew+8}};
   for(int z=0;z<3;z++)foreach(bool top in new[]{true,false}){var groups=BarsOf(x.Bars(top?3+z:z));if(groups.Count<2)continue;
    var span=reach[z]??(top?new[]{ex+ew*0.25f,ex+ew*0.75f}:new[]{ex+ew*0.15f,ex+ew*0.85f});
    for(int k=1;k<groups.Count;k++){float y=top?ey+cov+k*lay:ey+eh-cov-k*lay;g.DrawLine(bp,span[0],y,span[1],y);
     using(var tick=new Pen(Steel,0.9f))foreach(float xx in span)if(xx>ex&&xx<ex+ew)g.DrawLine(tick,xx,y-2.5f,xx,y+2.5f);}}}
  /* bar and stirrup texts start clear of the hatched supports */
  float lw=ew/3,tx=ex+4,tw=lw-6;T(g,"Top: "+x.Bars(3),tx,ey-12,tw,10,7,false,Steel);T(g,x.Bars(4),tx+lw,ey-12,tw,10,7,false,Steel);T(g,x.Bars(5),tx+2*lw,ey-12,tw,10,7,false,Steel);
  T(g,"Bot.: "+x.Bars(0),tx,ey+eh+2,tw,10,7,false,Steel);T(g,x.Bars(1),tx+lw,ey+eh+2,tw,10,7,false,Steel);T(g,x.Bars(2),tx+2*lw,ey+eh+2,tw,10,7,false,Steel);
  /* stirrups of each zone under the bottom bar text, one third of the width each (left, mid, right) */for(int z=0;z<3;z++)T(g,lab[z],tx+z*lw,ey+eh+12,tw,10,7,false,Tie);
  /* span dimension right under the texts (it stood far below with an empty band) */
  using(var dp=new Pen(Muted,0.6f)){float dy=Math.Min(e.Bottom+6,ey+eh+30);g.DrawLine(dp,ex,dy,ex+ew,dy);foreach(float xx in new[]{ex,ex+ew}){g.DrawLine(dp,xx,dy-3,xx,dy+3);g.DrawLine(dp,xx-2.2f,dy+2.2f,xx+2.2f,dy-2.2f);}}
  T(g,"L = "+F(L,"0")+"   (2h zones = "+F(2*h,"0")+")",ex+ew/2-60,Math.Min(e.Bottom+6,ey+eh+30)+2,180,10,7,false,Ink);T(g,"ELEVATION",e.X,r.Y+2,120,10,7,true,Ink);
  /* sections at left / mid / right */
  float sx0=r.X+r.Width*0.60f,sw=(r.Right-sx0)/3;string[] zn={"LEFT","MID","RIGHT"};/* titles: LEFT / MID / RIGHT (a narrow box cut "SECTION L…") */
  for(int z=0;z<3;z++){var box=new RectangleF(sx0+z*sw,r.Y+16,sw-6,r.Height-30);Section(g,box,x,z);T(g,zn[z],box.X,r.Y+2,box.Width,10,7,true,Ink);}
  g.Restore(st);}
 static void Section(Graphics g,RectangleF box,RcdcBeam x,int z){double b=x.B,h=x.D,cover=double.IsNaN(x.Cover)?40:x.Cover;float sc=(float)Math.Min((box.Width-14)/b,(box.Height-34)/h);float w=(float)b*sc,hh=(float)h*sc;float ox=box.X+(box.Width-w)/2,oy=box.Y+4;
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ox,oy,w,hh);using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,ox,oy,w,hh);
  float c=(float)(cover*sc),td=(float)(10*sc);using(var tp=new Pen(Tie,1.0f))g.DrawRectangle(tp,ox+c,oy+c,w-2*c,hh-2*c);
  Action<string,bool> row=(text,top)=>{var bars=BarsOf(text);if(bars.Count==0)return;int layer=0;foreach(var bb in bars){int n=(int)bb[0];float dia=(float)Math.Max(1.6,bb[1]*sc);float y=top?oy+c+td+dia/2+layer*(dia+Math.Max(2.5f,25*sc)):oy+hh-c-td-dia/2-layer*(dia+Math.Max(2.5f,25*sc));
     float x0=ox+c+td+dia/2,x1=ox+w-c-td-dia/2;using(var br=new SolidBrush(Steel))for(int i=0;i<n;i++){float xx=n==1?(x0+x1)/2:x0+(x1-x0)*i/(n-1);g.FillEllipse(br,xx-dia/2,y-dia/2,dia,dia);}layer++;}};
  row(x.Bars(3+z),true);row(x.Bars(z),false);
  T(g,F(b,"0")+" × "+F(h,"0"),box.X,oy+hh+3,box.Width,10,7,false,Ink);T(g,"T "+x.Bars(3+z),box.X,oy+hh+12,box.Width,10,7,false,Steel);T(g,"B "+x.Bars(z),box.X,oy+hh+21,box.Width,10,7,false,Steel);}
}
}
