using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Reflection;using System.Text;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* The analysis results read straight from STAAD.Pro through OpenSTAAD (owner, 5 December 2026: "Gawin mo yung dalawa" - results without the
   PRINT commands, and the generated input written back). OpenSTAAD returns them in the model's base unit (Metric: kN and m; English: kip and
   inch; Root.GetBaseUnit 1 = English, 2 = Metric). They are written out as the .ANL blocks the app already reads (JOINT DISPLACEMENT in cm,
   SUPPORT REACTIONS and MEMBER END FORCES in kN / m, local member axes), so every workspace keeps one tested reader. */
interface IStaadResults {
 bool Available{get;}
 /* the support joints of the model, or null when STAAD does not give them */
 int[] SupportNodes();
 /* kN, kN·m in the member's local axes; end 0 = start, 1 = end; null when there is no result */
 double[] EndForces(int member,int end,int loadCase);
 double[] Reaction(int node,int loadCase);
 /* m and radians, global */
 double[] Displacement(int node,int loadCase);
}
static class OpenStaadResults {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 /* the blocks taken from STAAD: what the .ANL lacks, or all three when the .ANL is missing or older than the model */
 internal sealed class Need {public bool Forces,Reactions,Displacements;public bool Any{get{return Forces||Reactions||Displacements;}}}
 internal static Need Missing(string anl,bool stale){var n=new Need();if(stale||string.IsNullOrWhiteSpace(anl)){n.Forces=n.Reactions=n.Displacements=true;return n;}
  string d,f;StaadAnl.Split(anl,out d,out f);n.Forces=f.Trim()=="";n.Displacements=d.Trim()=="";n.Reactions=PileCap.AnlReactions(anl).Count==0;return n;}
 /* the load cases of the model: primary (LOAD n) and combinations (LOAD COMBINATION n), from the .std */
 internal static void Cases(string std,out List<int> primary,out List<int> combos){HashSet<string> dead;Dictionary<string,string> titles;var c=PileCap.Combinations(std??"",out dead,out titles);
  combos=c.Keys.Select(k=>int.Parse(k,Ci)).OrderBy(k=>k).ToList();var cs=new HashSet<int>(combos);primary=titles.Keys.Select(k=>int.Parse(k,Ci)).Where(k=>!cs.Contains(k)).OrderBy(k=>k).ToList();}
 /* the SUPPORTS joints of the .std (when STAAD does not list them) */
 internal static List<int> Supports(string std,StaadModel m){var l=new List<int>();bool on=false;
  foreach(var raw in (std??"").Replace("\r","").Split('\n')){string u=Regex.Replace(raw.Trim(),@"^\d+\.\s+","").ToUpperInvariant();if(u==""||u.StartsWith("*"))continue;
   if(Regex.IsMatch(u,@"^SUPPORTS?\b")){on=true;continue;}if(!on)continue;
   var mm=Regex.Match(u,@"^([\d\sTOBY\-]+?)\s+(FIXED|PINNED|ENFORCED|FOOTING|ELASTIC|PLATE|INCLINED)\b");if(mm.Success){l.AddRange(RedundancyFactor.MemberList(mm.Groups[1].Value));continue;}
   if(Regex.IsMatch(u,@"^[\d\s]")&&Regex.IsMatch(u,@"\b(KFX|KFY|KFZ|KMX|KMY|KMZ|FX|FY|FZ|MX|MY|MZ|BUT)\b"))continue;on=false;}
  return l.Where(j=>m==null||m.Joints.ContainsKey(j)).Distinct().OrderBy(j=>j).ToList();}
 /* .ANL text of the blocks needed. Members / nodes: the ones selected in STAAD (all load cases); with none selected, every member / joint for
    the primary load cases only (one COM call per member end per case - the combinations of a whole model would take minutes); reactions of
    every support for every case. Notes say what was left out. */
 internal static string Text(IStaadResults r,string std,Need need,ICollection<int> beams,ICollection<int> nodes,List<string> notes){
  if(r==null||!r.Available||need==null||!need.Any)return "";StaadModel m;try{m=RedundancyFactor.ReadModel(std??"");}catch(Exception){m=new StaadModel();}
  List<int> primary,combos;Cases(std,out primary,out combos);var all=primary.Concat(combos).OrderBy(x=>x).ToList();if(all.Count==0){notes.Add("No load cases were found in the model.");return "";}
  var b=new StringBuilder("* results read from STAAD.Pro (OpenSTAAD)\r\n");
  if(need.Displacements){bool sel=nodes!=null&&nodes.Count>0;var js=sel?nodes.OrderBy(x=>x).ToList():m.Joints.Keys.OrderBy(x=>x).ToList();var cs=sel?all:primary;int rows=0;
   b.Append(" ALL UNITS ARE -- KN  METE\r\n JOINT DISPLACEMENT (CM   RADIANS)    STRUCTURE TYPE = SPACE\r\n JOINT  LOAD   X-TRANS   Y-TRANS   Z-TRANS   X-ROTAN   Y-ROTAN   Z-ROTAN\r\n");
   foreach(int j in js)foreach(int lc in cs){var v=r.Displacement(j,lc);if(v==null||v.Length<6)continue;rows++;b.Append(Row(new double[]{j,lc},new[]{v[0]*100,v[1]*100,v[2]*100,v[3],v[4],v[5]}));}
   if(rows==0)notes.Add("STAAD.Pro gave no joint displacements.");else if(!sel&&combos.Count>0)notes.Add("Joint displacements from STAAD.Pro for the primary load cases (select joints in STAAD for the combinations too).");}
  if(need.Reactions){int[] sup=null;try{sup=r.SupportNodes();}catch(Exception){}var ss=sup!=null&&sup.Length>0?sup.ToList():Supports(std,m);if(nodes!=null&&nodes.Count>0&&ss.Any(nodes.Contains))ss=ss.Where(nodes.Contains).ToList();int rows=0;
   b.Append(" SUPPORT REACTIONS -UNIT KN  METE    STRUCTURE TYPE = SPACE\r\n JOINT  LOAD   FORCE-X   FORCE-Y   FORCE-Z     MOM-X     MOM-Y     MOM Z\r\n");
   foreach(int j in ss.OrderBy(x=>x))foreach(int lc in all){var v=r.Reaction(j,lc);if(v==null||v.Length<6)continue;rows++;b.Append(Row(new double[]{j,lc},v.Take(6).ToArray()));}
   if(rows==0)notes.Add("STAAD.Pro gave no support reactions.");}
  if(need.Forces){bool sel=beams!=null&&beams.Count>0;var ms=sel?beams.OrderBy(x=>x).ToList():m.Members.Keys.OrderBy(x=>x).ToList();var cs=sel?all:primary;int rows=0;
   b.Append(" ALL UNITS ARE -- KN  METE\r\n MEMBER END FORCES    STRUCTURE TYPE = SPACE\r\n MEMBER  LOAD  JT     AXIAL   SHEAR-Y   SHEAR-Z   TORSION     MOM-Y     MOM-Z\r\n");
   foreach(int mb in ms){StaadMember me;bool known=m.Members.TryGetValue(mb,out me);foreach(int lc in cs)for(int e=0;e<2;e++){var v=r.EndForces(mb,e,lc);if(v==null||v.Length<6)continue;rows++;int jt=known?(e==0?me.A:me.B):e+1;b.Append(Row(new double[]{mb,lc,jt},v.Take(6).ToArray()));}}
   if(rows==0)notes.Add("STAAD.Pro gave no member end forces.");else if(!sel&&combos.Count>0)notes.Add("Member end forces from STAAD.Pro for the primary load cases (select members in STAAD for the load combinations too).");}
  return b.ToString();}
 static string Row(double[] ids,double[] v){return string.Join(" ",ids.Select(x=>((long)x).ToString(Ci).PadLeft(7)))+" "+string.Join(" ",v.Select(x=>(Math.Abs(x)<1e-12?0:x).ToString("0.000000E+00",Ci).PadLeft(14)))+"\r\n";}
}
/* OpenSTAAD late bound: Root.Output (GetMemberEndForces, GetSupportReactions, GetNodeDisplacements, AreResultsAvailable), Root.Support
   (GetSupportCount / GetSupportNodes), Root.GetBaseUnit */
sealed class ComStaadResults:IStaadResults {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 readonly object root,output,support;readonly double force=1,length=1;
 public bool Available{get;private set;}
 public ComStaadResults(object os){root=os;try{output=Prop(os,"Output");}catch(Exception){}try{support=Prop(os,"Support");}catch(Exception){}
  try{if(Convert.ToInt32(Call(os,"GetBaseUnit",new object[0],-1),Ci)==1){force=4.4482216152605;length=0.0254;}}catch(Exception){}
  if(output!=null)try{Available=Convert.ToBoolean(Call(output,"AreResultsAvailable",new object[0],-1),Ci);}catch(Exception){Available=true;}}
 public int[] SupportNodes(){if(support==null)return null;int n=Convert.ToInt32(Call(support,"GetSupportCount",new object[0],-1),Ci);if(n<=0)return new int[0];
  var a=new object[]{new int[n]};Call(support,"GetSupportNodes",a,0);var arr=a[0] as Array;return arr==null?null:arr.Cast<object>().Select(x=>Convert.ToInt32(x,Ci)).ToArray();}
 public double[] EndForces(int member,int end,int lc){var v=Get("GetMemberEndForces",new object[]{member,end,lc,new double[6],0},3)??Get("GetMemberEndForces",new object[]{member,end,lc,new double[6]},3);return Scale(v,true);}
 public double[] Reaction(int node,int lc){return Scale(Get("GetSupportReactions",new object[]{node,lc,new double[6]},2),true);}
 public double[] Displacement(int node,int lc){var v=Get("GetNodeDisplacements",new object[]{node,lc,new double[6]},2);if(v==null)return null;return new[]{v[0]*length,v[1]*length,v[2]*length,v[3],v[4],v[5]};}
 double[] Scale(double[] v,bool moments){if(v==null)return null;return new[]{v[0]*force,v[1]*force,v[2]*force,v[3]*force*length,v[4]*force*length,v[5]*force*length};}
 double[] Get(string name,object[] args,int byRef){if(output==null)return null;try{Call(output,name,args,byRef);}catch(Exception){return null;}var a=args[byRef] as Array;if(a==null||a.Length<6)return null;
  var v=new double[6];for(int i=0;i<6;i++)v[i]=Convert.ToDouble(a.GetValue(i),Ci);return v;}
 static object Prop(object o,string name){return o.GetType().InvokeMember(name,BindingFlags.GetProperty,null,o,null,Ci);}
 static object Call(object target,string name,object[] args,int byRef){ParameterModifier[] mods=null;if(byRef>=0&&byRef<args.Length){var m=new ParameterModifier(args.Length);m[byRef]=true;mods=new[]{m};}
  return target.GetType().InvokeMember(name,BindingFlags.InvokeMethod,null,target,args,mods,Ci,null);}
}
}
