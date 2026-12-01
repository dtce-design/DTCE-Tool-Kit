using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Orthogonal effects required? (owner, 1 December 2026: "pwede gumawa ka rin ng check if kailangan ang ortho? OA naman na ang design if both
   isasama"). A check and a suggestion only - the combinations and the A / B / C choice are not changed.
   NSCP 2015 208 (orthogonal effects, from UBC 1633.1): in Seismic Zones 2 and 4 the orthogonal effects (100 % of one direction + 30 % of the other)
   are considered when (1) the structure has plan irregularity Type 5 (nonparallel systems), or (2) a column forms part of two or more intersecting
   lateral-force-resisting systems - except a column whose axial load due to the seismic forces acting in either direction is less than 20 % of its
   axial load capacity. Here: a column (vertical member) is in two systems when beams (or vertical plate walls) frame in along X and along Z at its
   ends; P_EQ,dir = max |axial| over the EQ primary cases of that direction (member end forces); Po = 0.85 f'c (Ag - Ast) + fy Ast, Ast = ρg Ag. */
sealed class OrthoColumn {public double Fc=double.NaN,Fy=double.NaN;public int Member,Bottom,Top;public double Z0,Z1,B,H;public bool Round,HasSize,HasForce,TwoSystems;public string Systems="";
 public double Ag,Ast,Po,PX=double.NaN,PZ=double.NaN;public string Result="";
 public double Peq{get{return Math.Max(double.IsNaN(PX)?0:PX,double.IsNaN(PZ)?0:PZ);}}public double Ratio{get{return Po>0&&HasForce?Peq/Po:double.NaN;}}}
sealed class OrthoResult {public int PinnedBeams;public string Result=OrthogonalEffects.NotChecked,Value="",Why="",Suggest="";public int NonParallel=-1;public double Fc=double.NaN,Fy=double.NaN,RhoG=0.01;public string FcFrom="",FyFrom="",ForceUnit="kN";
 public List<OrthoColumn> Columns=new List<OrthoColumn>();public OrthoColumn Governing;public List<string[]> Calcs=new List<string[]>();
 public bool IsRequired{get{return Result==OrthogonalEffects.Required;}}}
static class OrthogonalEffects {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string f="0.###"){return double.IsNaN(v)?"-":v.ToString(f,Ci);}
 internal const string Required="Required",NotRequired="Not required",NotChecked="Not checked";
 internal const string Basis="NSCP 2015 208 (orthogonal effects, from UBC 1633.1)";
 internal const string Criterion="orthogonal effects (100 % + 30 %) when there are nonparallel systems (Table 208-10 type 5) or a column in two intersecting lateral systems carries a seismic axial load P_EQ ≥ 0.20 Po in either direction";
 /* f'c and fy (MPa) from the STAAD input: DEFINE MATERIAL ... FCU, concrete design FC / FYMAIN, in the units of the UNIT line in force; the smallest
    found is used (smaller Po, on the safe side) */
 /* the beam ends that carry no moment (owner, 1 December 2026: "pwede mo naman icheck yung mga releases for pinned beams"): MEMBER RELEASE with MZ
    (bending in the frame plane) or MP 0.99 or more, START / END / BOTH, and MEMBER TRUSS / CABLE members (both ends); bit 1 = start, bit 2 = end */
 internal static Dictionary<int,int> PinnedEnds(string text,StaadModel m){var res=new Dictionary<int,int>();string block="";
  Action<List<int>,int> put=(list,bits)=>{foreach(var n in list){int o;res.TryGetValue(n,out o);res[n]=o|bits;}};
  Func<string,List<int>> members=t=>{var u=t.ToUpperInvariant();if(Regex.IsMatch(u,@"\bALL\b"))return m.Members.Keys.ToList();return RedundancyFactor.MemberList(Regex.Replace(u,@"\b(MEMBER|MEMB)\b",""));};
  foreach(var raw in BeamOffsets.Joined(text??"")){string line=Regex.Replace(raw.Trim(),@"^\d+\.\s+","");string u=line.ToUpperInvariant();if(u==""||u.StartsWith("*"))continue;
   if(u.StartsWith("MEMBER RELEASE")){block="R";continue;}if(u.StartsWith("MEMBER TRUSS")||u.StartsWith("MEMBER CABLE")){block="T";string rest=Regex.Replace(u,@"^MEMBER\s+(TRUSS|CABLE)","").Trim();if(rest!="")put(members(rest),3);continue;}
   bool listLine=Regex.IsMatch(u,@"^(\d|ALL\b|MEMB)");if(!listLine){block="";continue;}
   if(block=="T"){put(members(Regex.Replace(u,@"\bTENSION\b.*$","")),3);continue;}
   if(block!="R")continue;var mm=Regex.Match(u,@"^(.*?)\s+(START|END|BOTH)\b(.*)$");if(!mm.Success)continue;string flags=mm.Groups[3].Value;
   var mp=Regex.Match(flags,@"\bMP\s+([\d.]+)");double mpv;bool pinned=Regex.IsMatch(flags,@"\bMZ\b")||(mp.Success&&double.TryParse(mp.Groups[1].Value,NumberStyles.Float,Ci,out mpv)&&mpv>=0.99);if(!pinned)continue;
   string end=mm.Groups[2].Value;put(members(mm.Groups[1].Value),end=="START"?1:end=="END"?2:3);}
  return res;}
 /* the concrete / steel strengths given per member (FC / FCU / FYMAIN ... MEMB list, or ALL), in MPa */
 internal static void MaterialsPerMember(string text,StaadModel m,Dictionary<int,double> fc,Dictionary<int,double> fy){double len=1,force=1;
  foreach(var raw in BeamOffsets.Joined(text??"")){string u=raw.Trim().ToUpperInvariant();if(u==""||u.StartsWith("*"))continue;if(u.StartsWith("UNIT")){len=StoreyWeights.LengthOf(u,len);force=StoreyWeights.ForceOf(u,force);continue;}
   var a=Regex.Match(u,@"^(FCU|FC|FYMAIN)\s+([\d.Ee+-]+)\s+(.*)$");if(!a.Success)continue;double v;if(!double.TryParse(a.Groups[2].Value,NumberStyles.Float,Ci,out v))continue;v=v*force/(len*len)/1000;
   string rest=a.Groups[3].Value;List<int> list=Regex.IsMatch(rest,@"\bALL\b")?m.Members.Keys.ToList():Regex.IsMatch(rest,@"\bMEMB")?RedundancyFactor.MemberList(Regex.Replace(rest,@"\bMEMB\w*","")):new List<int>();
   bool isFy=a.Groups[1].Value=="FYMAIN";if(isFy?(v<150||v>1000):(v<5||v>150))continue;foreach(var n in list)(isFy?fy:fc)[n]=v;}}
 internal static void ReadMaterials(string text,out double fc,out double fy){fc=double.NaN;fy=double.NaN;double len=1,force=1;
  foreach(var raw in BeamOffsets.Joined(text??"")){string u=raw.Trim().ToUpperInvariant();if(u==""||u.StartsWith("*"))continue;
   if(u.StartsWith("UNIT")){len=StoreyWeights.LengthOf(u,len);force=StoreyWeights.ForceOf(u,force);continue;}
   Func<string,double> mpa=s=>{double v;return double.TryParse(s,NumberStyles.Float,Ci,out v)?v*force/(len*len)/1000:double.NaN;};
   var a=Regex.Match(u,@"\bFCU\s+([\d.Ee+-]+)");if(!a.Success)a=Regex.Match(u,@"^FC\s+([\d.Ee+-]+)");
   if(a.Success){double v=mpa(a.Groups[1].Value);if(v>=5&&v<=150)fc=double.IsNaN(fc)?v:Math.Min(fc,v);}
   var b=Regex.Match(u,@"^FYMAIN\s+([\d.Ee+-]+)");if(b.Success){double v=mpa(b.Groups[1].Value);if(v>=150&&v<=1000)fy=double.IsNaN(fy)?v:Math.Min(fy,v);}}}
 /* kN of one force unit of the member end forces: the .ANL "ALL UNITS ARE - KN METE" header, a table header "Fx kN", else the last UNIT line of the
    model, else kN */
 internal static double ForceUnit(string forceText,string modelText,out string name){name="kN";
  var a=Regex.Match(forceText??"",@"ALL\s+UNITS\s+ARE\s*-*\s*([A-Za-z]+)",RegexOptions.IgnoreCase);if(!a.Success)a=Regex.Match(forceText??"",@"\bFx\s*\(?\s*(kN|N|kip|kips|MTON|KG|lb)\b",RegexOptions.IgnoreCase);
  if(a.Success){string w=a.Groups[1].Value.ToUpperInvariant();/* .ANL abbreviations: NEWT, POUN, KILO */if(w.StartsWith("NEWT"))w="NEWTON";else if(w.StartsWith("POUN"))w="POUNDS";else if(w=="KG"||w.StartsWith("KILOG"))w="KGS";double k=StoreyWeights.ForceOf(" "+w+" ",double.NaN);if(!double.IsNaN(k)){name=a.Groups[1].Value;return k;}}
  double f=1;foreach(var raw in BeamOffsets.Joined(modelText??"")){string u=raw.Trim().ToUpperInvariant();if(u.StartsWith("PERFORM ANALYSIS")||u.StartsWith("FINISH"))break;if(u.StartsWith("UNIT"))f=StoreyWeights.ForceOf(u,f);}
  name=f==1?"kN":"kN (converted)";return f;}
 /* the check. sectionTexts / materialTexts: STAAD texts searched in turn for MEMBER PROPERTY and the material strengths; fcTyped / fyTyped (MPa,
    0 = from STAAD) override; forceToKn: kN of one force unit of the end forces */
 internal static OrthoResult Check(StaadModel m,IEnumerable<string> texts,Dictionary<string,double[]> forces,List<StaadPrimary> eq,double fcTyped,double fyTyped,double rhoG,double forceToKn){
  var r=new OrthoResult{RhoG=rhoG>0&&rhoG<0.1?rhoG:0.01};
  if(m==null||m.Members.Count==0){r.Value="needs the STAAD input (Primary loads tab)";r.Why="no STAAD model";r.Suggest="";return r;}
  r.NonParallel=StructuralIrregularity.NonParallel(m);double k=m.ToMetre;var textList=(texts??new string[0]).Where(t=>!string.IsNullOrEmpty(t)).ToList();
  /* the columns and the directions of the beams / walls at each joint */
  var pins=new Dictionary<int,int>();foreach(var t in textList){var pe=PinnedEnds(t,m);if(pe.Count>0){pins=pe;break;}}r.PinnedBeams=0;
  var dirs=new Dictionary<int,int>();var wallAt=new HashSet<int>();Action<int,int> mark=(j,f)=>{int o;dirs.TryGetValue(j,out o);dirs[j]=o|f;};var cols=new List<OrthoColumn>();
  foreach(var mm in m.Members.Values){StaadJoint a,b;if(!m.Joints.TryGetValue(mm.A,out a)||!m.Joints.TryGetValue(mm.B,out b))continue;double dh=Math.Abs(m.H(a)-m.H(b)),dx=Math.Abs(m.P1(a)-m.P1(b)),dz=Math.Abs(m.P2(a)-m.P2(b)),dp=Math.Sqrt(dx*dx+dz*dz);
   if(dh>1e-3&&dp<=1e-3){var lo=m.H(a)<m.H(b)?a:b;var hi=lo==a?b:a;cols.Add(new OrthoColumn{Member=mm.No,Bottom=lo.No,Top=hi.No,Z0=m.H(lo)*k,Z1=m.H(hi)*k});continue;}
   if(dh<=1e-3&&dp>1e-6){int f=(dx>0.1*dp?1:0)|(dz>0.1*dp?2:0);int pin;pins.TryGetValue(mm.No,out pin);if(pin!=0)r.PinnedBeams++;
    /* a pinned beam end does not make the column part of a moment frame in that direction */if((pin&1)==0)mark(mm.A,f);if((pin&2)==0)mark(mm.B,f);}}
  foreach(var pj in m.PlateJoints){var js=pj.Where(m.Joints.ContainsKey).Select(j=>m.Joints[j]).ToList();if(js.Count<3)continue;if(js.Max(j=>m.H(j))-js.Min(j=>m.H(j))<=0.05/k)continue;
   double ex=js.Max(j=>m.P1(j))-js.Min(j=>m.P1(j)),ez=js.Max(j=>m.P2(j))-js.Min(j=>m.P2(j)),e=Math.Max(ex,ez);if(e<=1e-9)continue;int f=(ex>0.1*e?1:0)|(ez>0.1*e?2:0);foreach(var j in js){mark(j.No,f);wallAt.Add(j.No);}}
  foreach(var c in cols){int f0,f1;dirs.TryGetValue(c.Bottom,out f0);dirs.TryGetValue(c.Top,out f1);int f=f0|f1;c.TwoSystems=f==3;bool wall=wallAt.Contains(c.Bottom)||wallAt.Contains(c.Top);
   c.Systems=f==3?"X and Z"+(wall?" (walls)":""):f==1?"X only":f==2?"Z only":"none";}
  /* sizes */
  var sec=new Dictionary<int,double[]>();var round=new HashSet<int>();foreach(var t in textList){var s=new Dictionary<int,double[]>();var rd=new HashSet<int>();try{BeamOffsets.ReadSections(t,m,s,new Dictionary<int,double>(),rd);}catch(Exception){continue;}if(cols.Any(c=>s.ContainsKey(c.Member))){sec=s;round=rd;break;}}
  /* materials: typed values win */
  double fcS=double.NaN,fyS=double.NaN;foreach(var t in textList){double a,b;ReadMaterials(t,out a,out b);if(double.IsNaN(fcS))fcS=a;if(double.IsNaN(fyS))fyS=b;}
  if(fcTyped>0){r.Fc=fcTyped;r.FcFrom="typed";}else if(!double.IsNaN(fcS)){r.Fc=fcS;r.FcFrom="STAAD input";}
  if(fyTyped>0){r.Fy=fyTyped;r.FyFrom="typed";}else if(!double.IsNaN(fyS)){r.Fy=fyS;r.FyFrom="STAAD input";}
  var fcM=new Dictionary<int,double>();var fyM=new Dictionary<int,double>();foreach(var t in textList){MaterialsPerMember(t,m,fcM,fyM);if(fcM.Count>0||fyM.Count>0)break;}
  if(fcTyped<=0&&double.IsNaN(r.Fc)&&fcM.Count>0){r.Fc=fcM.Values.Min();r.FcFrom="STAAD input";}if(fyTyped<=0&&double.IsNaN(r.Fy)&&fyM.Count>0){r.Fy=fyM.Values.Min();r.FyFrom="STAAD input";}
  bool mat=!double.IsNaN(r.Fc)&&!double.IsNaN(r.Fy);
  /* seismic axial loads */
  var xs=new HashSet<int>((eq??new List<StaadPrimary>()).Where(p=>p.Axis=="X").Select(p=>p.No));var zs=new HashSet<int>((eq??new List<StaadPrimary>()).Where(p=>p.Axis=="Z").Select(p=>p.No));
  var px=new Dictionary<int,double>();var pz=new Dictionary<int,double>();
  if(forces!=null)foreach(var kv in forces){var p=kv.Key.Split('|');int mem,ld;if(p.Length<3||!int.TryParse(p[0],out mem)||!int.TryParse(p[1],out ld))continue;double v=Math.Abs(kv.Value[0])*forceToKn;
   if(xs.Contains(ld)){double o;px[mem]=px.TryGetValue(mem,out o)?Math.Max(o,v):v;}if(zs.Contains(ld)){double o;pz[mem]=pz.TryGetValue(mem,out o)?Math.Max(o,v):v;}}
  foreach(var c in cols){double[] s;if(sec.TryGetValue(c.Member,out s)){c.HasSize=true;c.Round=round.Contains(c.Member);c.B=s[0]*k*1000;c.H=s[1]*k*1000;c.Ag=c.Round?Math.PI*c.B*c.B/4:c.B*c.H;c.Ast=r.RhoG*c.Ag;
    /* the column's own f'c / fy when STAAD gives them per member (typed values still win) */double cf,cy;c.Fc=fcTyped<=0&&fcM.TryGetValue(c.Member,out cf)?cf:r.Fc;c.Fy=fyTyped<=0&&fyM.TryGetValue(c.Member,out cy)?cy:r.Fy;
    if(mat)c.Po=(0.85*c.Fc*(c.Ag-c.Ast)+c.Fy*c.Ast)/1000;}
   double v;if(px.TryGetValue(c.Member,out v))c.PX=v;if(pz.TryGetValue(c.Member,out v))c.PZ=v;c.HasForce=!double.IsNaN(c.PX)||!double.IsNaN(c.PZ);
   c.Result=!c.TwoSystems?"one system":!c.HasForce?"no EQ forces":!c.HasSize?"no size":!mat?"enter f'c and fy":c.Ratio>=0.2?"Orthogonal required":"Exempt (< 0.20 Po)";}
  r.Columns=cols.OrderByDescending(c=>c.TwoSystems).ThenByDescending(c=>double.IsNaN(c.Ratio)?-1:c.Ratio).ThenBy(c=>c.Z0).ThenBy(c=>c.Member).ToList();
  var two=cols.Where(c=>c.TwoSystems).ToList();var valid=two.Where(c=>!double.IsNaN(c.Ratio)).ToList();r.Governing=valid.OrderByDescending(c=>c.Ratio).FirstOrDefault();
  int over=valid.Count(c=>c.Ratio>=0.2);
  /* the calculation lines */
  r.Calcs.Add(new[]{"Nonparallel systems (Table 208-10 type 5)","horizontal members off the X / Z axes",r.NonParallel+(r.NonParallel>0?" - present":" - none")});
  r.Calcs.Add(new[]{"Columns in two intersecting systems","beams with moment ends / walls along X and along Z at the column ends"+(r.PinnedBeams>0?"; "+r.PinnedBeams+" beams with pinned ends (MEMBER RELEASE MZ / TRUSS) not counted at those ends":""),two.Count+" of "+cols.Count+" columns"});
  if(two.Count>0){bool perM=cols.Any(c=>!double.IsNaN(c.Fc)&&Math.Abs(c.Fc-r.Fc)>1e-6||!double.IsNaN(c.Fy)&&Math.Abs(c.Fy-r.Fy)>1e-6);r.Calcs.Add(new[]{"Concrete and steel","f'c ("+(r.FcFrom==""?"not given":r.FcFrom)+"), fy ("+(r.FyFrom==""?"not given":r.FyFrom)+")"+(perM?" - per column where STAAD gives them per member; the lowest shown":"")+", ρg = minimum steel ratio (Ast = ρg Ag)",F(r.Fc,"0.#")+" MPa, "+F(r.Fy,"0.#")+" MPa, "+F(r.RhoG,"0.###")});
   var g=r.Governing;if(g!=null){string id="Column "+g.Member+" (joints "+g.Bottom+" - "+g.Top+", "+F(g.Z0,"0.##")+" - "+F(g.Z1,"0.##")+" m)";
    r.Calcs.Add(new[]{"Governing: "+id,g.Round?"Ag = π d² / 4 = π × "+F(g.B,"0")+"² / 4":"Ag = b × h = "+F(g.B,"0")+" × "+F(g.H,"0"),F(g.Ag,"#,##0")+" mm²"});
    r.Calcs.Add(new[]{"","Ast = ρg Ag = "+F(r.RhoG,"0.###")+" × "+F(g.Ag,"#,##0"),F(g.Ast,"#,##0")+" mm²"});
    r.Calcs.Add(new[]{"","Po = 0.85 f'c (Ag − Ast) + fy Ast = [0.85 × "+F(g.Fc,"0.#")+" × ("+F(g.Ag,"#,##0")+" − "+F(g.Ast,"#,##0")+") + "+F(g.Fy,"0.#")+" × "+F(g.Ast,"#,##0")+"] / 1000",F(g.Po,"#,##0.#")+" kN"});
    r.Calcs.Add(new[]{"","0.20 Po = 0.20 × "+F(g.Po,"#,##0.#"),F(0.2*g.Po,"#,##0.#")+" kN"});
    r.Calcs.Add(new[]{"","P_EQ = max(P_EQX, P_EQZ) = max("+F(g.PX,"0.#")+", "+F(g.PZ,"0.#")+")",F(g.Peq,"0.#")+" kN"});
    r.Calcs.Add(new[]{"","P_EQ / Po = "+F(g.Peq,"0.#")+" / "+F(g.Po,"#,##0.#"),F(g.Ratio,"0.000")+(g.Ratio>=0.2?" ≥ 0.20":" < 0.20")});
    if(over>0)r.Calcs.Add(new[]{"Columns with P_EQ ≥ 0.20 Po","exception does not apply",over+" of "+two.Count});}}
  /* the result */
  var missing=two.Where(c=>double.IsNaN(c.Ratio)).ToList();
  if(r.NonParallel>0||over>0){r.Result=Required;r.Value=(r.NonParallel>0?r.NonParallel+" member(s) off the X / Z axes (Table 208-10 type 5)":"")+(r.NonParallel>0&&over>0?"; ":"")+(over>0?over+" column(s) in two systems with P_EQ ≥ 0.20 Po (max "+F(r.Governing.Ratio,"0.000")+", column "+r.Governing.Member+")":"");
   r.Why=r.NonParallel>0?"nonparallel systems":"a column in two intersecting systems carries P_EQ ≥ 0.20 Po";}
  else if(two.Count==0){r.Result=NotRequired;r.Value="no nonparallel systems; no column is part of two intersecting systems ("+cols.Count+" columns)";r.Why="no column in two systems";}
  else if(missing.Count>0){r.Result=NotChecked;string why=forces==null||forces.Count==0?"paste or open the EQ member end forces (ρ tab / Open STAAD files)":xs.Count+zs.Count==0?"no EQ cases with a direction (X / Z) in the STAAD input":
    missing.Any(c=>!c.HasForce)?missing.Count(c=>!c.HasForce)+" column(s) in two systems have no EQ end forces":missing.Any(c=>!c.HasSize)?missing.Count(c=>!c.HasSize)+" column(s) have no PRIS size in MEMBER PROPERTY":"enter f'c and fy";
   r.Value=why+(valid.Count>0?" (checked so far: max P_EQ / Po = "+F(r.Governing.Ratio,"0.000")+")":"");r.Why=why;}
  else{r.Result=NotRequired;r.Value="exception applies to every column in two systems: max P_EQ / Po = "+F(r.Governing.Ratio,"0.000")+" < 0.20 (column "+r.Governing.Member+"); no nonparallel systems";r.Why="exception applies to every column; no nonparallel systems";}
  r.Suggest=r.Result==Required?"Orthogonal effects AND accidental torsion are both required; set C has the orthogonal effects but no accidental torsion - check the design for both (nothing is changed here).":
   r.Result==NotRequired?"Use seismic load cases B (accidental torsion ±E, no orthogonal effects).":"";
  return r;}
}
}
