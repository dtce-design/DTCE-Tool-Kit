using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Torsional amplification factor Ax (owner, 26 November 2026: "add also automatic computation of torsional amplification factor. pero 1
   muna ang value, tapos after run papalitan"): from the STAAD joint displacements of the EQ cases, at each floor level the displacements
   in the load direction at the two extreme edges (perpendicular to the load) give dmax and davg = (d1 + d2) / 2; torsional irregularity
   when dmax > 1.2 davg; Ax = (dmax / 1.2 davg)^2, not less than 1.0 nor more than 3.0; the accidental torsion is 0.05 Ax. */
/* D1 / D2 signed edge displacements; Drift1 / Drift2 the storey drifts of the same plan lines (HasDrift: set by Compute, NaN = floor below
   not found) */
/* Flexible: the diaphragm of the level is flexible (UBC 1997 1630.6 definition, NSCP 2015 horizontal distribution of shear: its maximum lateral deformation, DiaDeform at
   joint DiaJoint, is more than 2 times the average storey drift DriftAvg of the storey) - Table 208-10 type 1 does not apply there and Ax is
   not used for it; FlexChecked: the check was made (no FLOOR DIAPHRAGM in the model and the storey drifts known) */
sealed class AxLevel {public double Level,D1,D2,DMax,DAvg,Ratio,Ax;public int Joints,Joint1,Joint2;public bool HasDrift;public double Drift1=double.NaN,Drift2=double.NaN;public bool FlexChecked,Flexible;public double DiaDeform=double.NaN,DriftAvg=double.NaN;public int DiaJoint;}
/* Accidental: the displacements of the case include the accidental torsion (ACC: the torsion check cases of sets A / C, the +E / -E cases of B) */
sealed class AxResult {public string Case,Axis;public List<AxLevel> Levels=new List<AxLevel>();public double Ax=1;public string Governing="";public List<string> Notes=new List<string>();public bool Accidental;}
static class TorsionAmplification {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static bool IsNum(string s){double v;return double.TryParse(s,NumberStyles.Float,Ci,out v);}
 static double N(string s){return double.Parse(s,NumberStyles.Float,Ci);}
 /* joint displacements: joint, load case -> X, Y, Z (STAAD table copy: Node, L/C, X, Y, Z ...; or the .ANL JOINT DISPLACEMENT block) */
 internal static Dictionary<string,double[]> ReadDisplacements(string text){var d=new Dictionary<string,double[]>();int joint=0,load=0;bool inBlock=false;/* in an .ANL only the JOINT DISPLACEMENT block counts (member end force rows look alike) */bool header=Regex.IsMatch(text??"",@"JOINT\s+DISPLACEMENT",RegexOptions.IgnoreCase);
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=raw.Trim();if(line=="")continue;
   if(raw.Contains("\t")){var c=raw.Split('\t').Select(x=>x.Trim()).ToArray();if(c.Length>=5){int jj;var lc=Regex.Match(c[1],@"^\d+");if(c[0]!=""&&int.TryParse(c[0],out jj))joint=jj;if(lc.Success&&IsNum(c[2])&&IsNum(c[3])&&IsNum(c[4])&&joint>0)d[joint+"|"+lc.Value]=new[]{N(c[2]),N(c[3]),N(c[4])};}continue;}
   if(Regex.IsMatch(line,@"JOINT\s+DISPLACEMENT",RegexOptions.IgnoreCase)){inBlock=true;continue;}
   if(Regex.IsMatch(line,@"MEMBER\s+END\s+FORCES|SUPPORT\s+REACTIONS",RegexOptions.IgnoreCase)){inBlock=false;continue;}
   var t=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);if(!t.All(IsNum))continue;var v=t.Select(N).ToArray();
   if(header&&!inBlock)continue;
   if(v.Length==8){joint=(int)v[0];load=(int)v[1];d[joint+"|"+load]=new[]{v[2],v[3],v[4]};}
   else if(v.Length==7&&joint>0){load=(int)v[0];d[joint+"|"+load]=new[]{v[1],v[2],v[3]};}}
  if(d.Count==0)throw new Exception("Paste the joint displacements of the EQ load cases (STAAD Node Displacements table, or the .ANL JOINT DISPLACEMENT).");
  return d;}
 /* Ax of one EQ load case, at each storey level (StructuralIrregularity.StoreyLevels: the floor levels / FLOOR DIAPHRAGM heights, joints
    within 20 mm of the level; not every joint height - mid-storey column joints and wall-mesh joints are not floors). The edges are the
    extreme lines of the lateral system at that level (joints of columns, braces and walls; a canopy or cantilever tip is not an edge),
    perpendicular to the load. The value of an edge is the SIGNED displacement in the load direction of its joint with the largest
    |displacement| (conservative where the diaphragm is not rigid; one value per line where it is). UBC 1630.7 / NSCP 2015 208.5.7.6:
    dmax = max(|d1|, |d2|), davg = |d1 + d2| / 2 - with the two edges moving opposite ways davg is small and the ratio large. The storey
    drifts at the two edges (Table 208-10 type 1) subtract the displacement of the same plan line at the storey level below. */
 internal static AxResult Compute(StaadModel m,Dictionary<string,double[]> disp,int load,string caseName,string axis){return Compute(m,disp,load,caseName,axis,m!=null&&m.Diaphragms.Count>0);}
 /* rigid: the model declares rigid floors (FLOOR DIAPHRAGM, or CONTROL / DEPENDENT lines) - no flexible diaphragm check; otherwise each level
    is checked: the deformation of a diaphragm joint = its displacement in the load direction minus the straight line between the two edge
    displacements (at its position across the load), the largest over the joints between the edges; flexible when it is more than 2 times
    the average storey drift of the storey, (|drift 1| + |drift 2|) / 2 of the two edges (UBC 1630.6). A rigid rotation gives no deformation.
    Two separate blocks at one level read as one (their gap looks like a deformation): give such models a FLOOR DIAPHRAGM per block. */
 internal static AxResult Compute(StaadModel m,Dictionary<string,double[]> disp,int load,string caseName,string axis,bool rigid){var r=new AxResult{Case=caseName,Axis=axis};bool x=axis!="Z";int comp=x?0:(m.ZUp?1:2);
  double baseH=m.Joints.Values.Min(j=>m.H(j)),tol=StructuralIrregularity.LevelTol(m);var floors=StructuralIrregularity.MergedLevels(m);var lateral=StructuralIrregularity.LateralJoints(m);
  Func<StaadJoint,bool> has=j=>disp.ContainsKey(j.No+"|"+load);Func<StaadJoint,double> D=j=>disp[j.No+"|"+load][comp];
  Func<StaadJoint,double> perp=j=>x?m.P2(j):m.P1(j);Func<StaadJoint,double> along=j=>x?m.P1(j):m.P2(j);
  for(int i=1;i<floors.Count;i++){double lvl=floors[i],below=floors[i-1];
   var all=m.Joints.Values.Where(j=>Math.Abs(m.H(j)-lvl)<=tol&&has(j)).ToList();var js=all.Where(j=>lateral.Contains(j.No)).ToList();
   if(js.Count<2||js.Max(perp)-js.Min(perp)<=tol){if(all.Count>=2&&all.Max(perp)-all.Min(perp)>tol){js=all;r.Notes.Add("level "+((lvl-baseH)*m.ToMetre).ToString("0.##",Ci)+" m: no columns / braces / walls with displacements at two edges, every joint of the level used");}else continue;}
   double lo=js.Min(perp),hi=js.Max(perp);
   Func<double,StaadJoint> pick=c=>js.Where(j=>Math.Abs(perp(j)-c)<=tol).OrderByDescending(j=>Math.Abs(D(j))).ThenBy(j=>j.No).First();
   var j1=pick(lo);var j2=pick(hi);double d1=D(j1),d2=D(j2);double dmax=Math.Max(Math.Abs(d1),Math.Abs(d2)),davg=Math.Abs((d1+d2)/2);if(dmax<=1e-12)continue;
   /* pure torsion: the edges move opposite ways by the same amount, davg = 0 - dmax / davg is infinite, torsionally irregular, Ax = 3.0 (the
      upper limit), not a level to skip */
   bool pure=StructuralIrregularity.PureTorsion(dmax,davg);double ratio=pure?double.PositiveInfinity:dmax/davg,ax=pure?3.0:Math.Max(1.0,Math.Min(3.0,Math.Pow(dmax/(1.2*davg),2)));
   if(pure)r.Notes.Add("level "+((lvl-baseH)*m.ToMetre).ToString("0.##",Ci)+" m: pure torsion (edges "+d1.ToString("0.####",Ci)+" / "+d2.ToString("0.####",Ci)+", davg = 0): torsionally irregular, Ax = 3.0");
   /* the floor below on the same plan line: the joint right under the edge joint, else the nearest lateral joint on that line; the base
      (supports without displacements) counts as 0 */
   var low=m.Joints.Values.Where(j=>Math.Abs(m.H(j)-below)<=tol).ToList();
   Func<StaadJoint,double,double> under=(jt,c)=>{var same=low.Where(j=>has(j)&&Math.Abs(m.P1(j)-m.P1(jt))<=tol&&Math.Abs(m.P2(j)-m.P2(jt))<=tol).ToList();if(same.Count>0)return D(same[0]);
    var line=low.Where(j=>has(j)&&lateral.Contains(j.No)&&Math.Abs(perp(j)-c)<=tol).OrderBy(j=>Math.Abs(along(j)-along(jt))).ToList();if(line.Count>0)return D(line[0]);
    return i-1==0?0:double.NaN;};
   double u1=under(j1,lo),u2=under(j2,hi);var lv=new AxLevel{Level=(lvl-baseH)*m.ToMetre,D1=d1,D2=d2,DMax=dmax,DAvg=davg,Ratio=ratio,Ax=ax,Joints=js.Count,Joint1=j1.No,Joint2=j2.No,HasDrift=true,Drift1=d1-u1,Drift2=d2-u2};
   if(double.IsNaN(u1)||double.IsNaN(u2))r.Notes.Add("storey to "+lv.Level.ToString("0.##",Ci)+" m: no displacement at the floor below on the edge line (joint "+(double.IsNaN(u1)?j1.No:j2.No)+"), its storey drift is not checked");
   if(!rigid&&!double.IsNaN(lv.Drift1)&&!double.IsNaN(lv.Drift2)&&hi-lo>tol){double dev=0;int dj=0;
    foreach(var j in all){double c=perp(j);if(c<lo-tol||c>hi+tol)continue;double lin=d1+(d2-d1)*(c-lo)/(hi-lo),e=Math.Abs(D(j)-lin);if(e>dev){dev=e;dj=j.No;}}
    double avgDrift=(Math.Abs(lv.Drift1)+Math.Abs(lv.Drift2))/2;lv.FlexChecked=true;lv.DiaDeform=dev;lv.DriftAvg=avgDrift;lv.DiaJoint=dj;
    lv.Flexible=dev>2*avgDrift&&dev>1e-6*Math.Max(dmax,1e-12);
    if(lv.Flexible)r.Notes.Add("level "+lv.Level.ToString("0.##",Ci)+" m: flexible diaphragm (deformation "+dev.ToString("0.####",Ci)+" at joint "+dj+" > 2 x average storey drift "+avgDrift.ToString("0.####",Ci)+"): Table 208-10 type 1 does not apply, Ax not used for this level");}
   r.Levels.Add(lv);}
  if(r.Levels.Count==0)throw new Exception("Load case "+load+": no floor level with displacements at two edges.");
  /* flexible diaphragm levels are left out of Ax (and of Table 208-10 type 1) */
  var rig=r.Levels.Where(l=>!l.Flexible).ToList();if(rig.Count==0){r.Ax=1;r.Governing="Ax = 1.0: every level has a flexible diaphragm (Table 208-10 type 1 does not apply, Ax not used)";return r;}
  var g=rig.OrderByDescending(l=>l.Ax).ThenByDescending(l=>l.Ratio).First();r.Ax=g.Ax;
  r.Governing="Ax = "+g.Ax.ToString("0.###",Ci)+" at "+g.Level.ToString("0.##",Ci)+" m (dmax / davg = "+StructuralIrregularity.Ratio(g.Ratio)+(g.Ratio>1.2?", torsionally irregular":", not over 1.2")+")";return r;}
 /* Ax of each level (the largest over the cases; flexible diaphragm levels marked) and the single Ax applied to all levels: NSCP 2015
    208.5.7.6 gives Ax per level; one value, the largest, is used for every level through ACC = 0.05 Ax (conservative) */
 internal static string PerLevel(List<AxResult> results){if(results==null||results.Count==0)return "";
  var lv=results.SelectMany(r=>r.Levels).GroupBy(l=>Math.Round(l.Level,2)).OrderBy(g=>g.Key).ToList();if(lv.Count==0)return "";
  var parts=lv.Select(g=>{var rg=g.Where(l=>!l.Flexible).ToList();return g.Key.ToString("0.##",Ci)+" m: "+(rg.Count==0?"flexible diaphragm, not used":"Ax = "+rg.Max(l=>l.Ax).ToString("0.###",Ci)+(g.Any(l=>l.Flexible)?" (flexible in some cases)":""));}).ToList();
  double max=results.Max(r=>r.Ax);
  return "Ax per level: "+string.Join("; ",parts)+". A single Ax, the largest ("+max.ToString("0.###",Ci)+"), is applied to all levels (conservative).";}
 /* the levels with a flexible diaphragm, in words ("" = none or not checked) */
 internal static string FlexibleNote(List<AxResult> results){if(results==null)return "";var f=results.SelectMany(r=>r.Levels.Where(l=>l.Flexible)).Select(l=>Math.Round(l.Level,2)).Distinct().OrderBy(x=>x).ToList();
  if(f.Count==0)return "";return "Flexible diaphragm at "+string.Join(", ",f.Select(x=>x.ToString("0.##",Ci)+" m"))+" (diaphragm deformation > 2 x average storey drift, UBC 1630.6): Table 208-10 type 1 does not apply and Ax is not used there.";}
 /* the model text declares rigid floors: FLOOR DIAPHRAGM, or CONTROL / DEPENDENT (SLAVE / MASTER) lines */
 internal static bool RigidFloors(string text){foreach(var raw in (text??"").Replace("\r","").Split('\n')){string u=Regex.Replace(raw.Trim(),@"^\d+\.\s+","").ToUpperInvariant();if(u.StartsWith("*"))continue;if(u.StartsWith("FLOOR DIAPH")||Regex.IsMatch(u,@"^(DEPENDENT|SLAVE)\s"))return true;}return false;}
 /* no rigid floor declared: the flexible diaphragm check was made at some level */
 internal static bool FlexChecked(List<AxResult> results){return results!=null&&results.Any(r=>r.Levels.Any(l=>l.FlexChecked));}
}
}
