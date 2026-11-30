using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;
namespace BeamScheduleFormatter {
/* Floor diaphragms and their control (master) nodes from the STAAD model (owner, 29 November 2026: "pano kapag sa floor diaphragm mamimili ng
   control node? ... nalilito ako sa openings"; "pwede na ikaw magbibigay ng control node? based sa std file ko"): the centre of mass of each level
   from the seismic weight the app reads from the model (StoreyWeights: dead reference loads, self weight, floor / member / joint loads, 0.25 LL3),
   the control node = the joint of that floor nearest to it. Openings carry no floor load, so the centre of mass already follows them. */
sealed class DiaphragmLevel {public double Level,W,Cx,Cz,Distance;public int Control;public List<int> Joints=new List<int>();public int Parts=1;
 /* the closed beam panels of the level and its openings (owner, 30 November 2026: "pano magseselect ng mga opening sa diaphragm") */
 public WindPlanLevel Plan;public List<WindEdgeLoads.SlabPanel> Panels=new List<WindEdgeLoads.SlabPanel>();public double FloorArea,OpeningArea;
 public List<WindEdgeLoads.SlabPanel> Openings{get{return Panels.Where(p=>p.Closed&&p.Opening).ToList();}}
 public double OpeningShare{get{return FloorArea>0?OpeningArea/FloorArea:0;}}}
static class FloorDiaphragm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v){return Math.Abs(v)<5e-7?"0":v.ToString("0.###",Ci);}
 internal static List<DiaphragmLevel> Levels(StaadModel m,List<StoreyWeight> weights){var list=new List<DiaphragmLevel>();if(m==null||m.ZUp||weights==null)return list;double k=m.ToMetre;string pnote;var plans=WindEdgeLoads.Plans(m,0,1e9,out pnote,true);
  foreach(var w in weights){if(w.W<=0||double.IsNaN(w.Cx))continue;var d=new DiaphragmLevel{Level=w.Level,W=w.W,Cx=w.Cx,Cz=w.Cz};
   /* the floor joints: ends of the horizontal members at this level */
   var js=new HashSet<int>();var adj=new Dictionary<int,List<int>>();
   foreach(var mb in m.Members.Values){StaadJoint a,b;if(!m.Joints.TryGetValue(mb.A,out a)||!m.Joints.TryGetValue(mb.B,out b))continue;
    if(Math.Abs(m.H(a)*k-w.Level)>0.01||Math.Abs(m.H(b)*k-w.Level)>0.01)continue;js.Add(mb.A);js.Add(mb.B);
    List<int> l;if(!adj.TryGetValue(mb.A,out l))adj[mb.A]=l=new List<int>();l.Add(mb.B);if(!adj.TryGetValue(mb.B,out l))adj[mb.B]=l=new List<int>();l.Add(mb.A);}
   if(js.Count==0)continue;d.Joints=js.OrderBy(x=>x).ToList();
   /* separate blocks at the level (beams not connected): a rigid diaphragm over them would tie them together */
   var seen=new HashSet<int>();int parts=0;foreach(var j0 in d.Joints){if(seen.Contains(j0))continue;parts++;var st=new Stack<int>();st.Push(j0);seen.Add(j0);while(st.Count>0){int c=st.Pop();foreach(var n in adj[c])if(seen.Add(n))st.Push(n);}}d.Parts=parts;
   var best=d.Joints.OrderBy(j=>Math.Pow(m.P1(m.Joints[j])*k-d.Cx,2)+Math.Pow(m.P2(m.Joints[j])*k-d.Cz,2)).First();d.Control=best;
   d.Distance=Math.Sqrt(Math.Pow(m.P1(m.Joints[best])*k-d.Cx,2)+Math.Pow(m.P2(m.Joints[best])*k-d.Cz,2));
   /* openings: panels of an OPEN member group of the .std or picked on the plan; they carry no floor load, so the CM already leaves them out */
   var p=plans.OrderBy(q=>Math.Abs(q.Y-w.Level)).FirstOrDefault();if(p!=null&&Math.Abs(p.Y-w.Level)<=0.05){d.Plan=p;d.Panels=WindEdgeLoads.Panels(p);d.FloorArea=d.Panels.Where(x=>x.Closed).Sum(x=>x.Area);d.OpeningArea=d.Openings.Sum(x=>x.Area);}
   list.Add(d);}
  return list;}
 /* "1 TO 5 7 9 TO 12" */
 internal static string Ranges(IEnumerable<int> nos){var l=nos.OrderBy(x=>x).ToList();var parts=new List<string>();for(int i=0;i<l.Count;){int j=i;while(j+1<l.Count&&l[j+1]==l[j]+1)j++;parts.Add(j>i+1?l[i]+" TO "+l[j]:j==i+1?l[i]+" "+l[j]:l[i].ToString(Ci));i=j+1;}return string.Join(" ",parts);}
 internal static string Staad(StaadModel m,List<DiaphragmLevel> levels){if(levels.Count==0)return "";double k=m.ToMetre;var b=new StringBuilder();
  b.AppendLine("* floor diaphragms from the model: centre of mass (CM) of the seismic weight W of each level");b.AppendLine("* (dead reference loads + 0.25 storage live LL3); control node = floor joint nearest to the CM");
  foreach(var d in levels){var j=m.Joints[d.Control];b.AppendLine("* level "+F(d.Level)+" m: W = "+d.W.ToString("0.0",Ci)+" kN, CM x = "+F(d.Cx)+" z = "+F(d.Cz)+" m; control node "+d.Control+" ("+F(m.P1(j)*k)+", "+F(m.P2(j)*k)+"), "+F(d.Distance)+" m from the CM");
   if(d.Parts>1)b.AppendLine("* level "+F(d.Level)+" m: the beams form "+d.Parts+" separate blocks - give each block its own diaphragm (split the joint list)");
   var op=d.Openings;if(op.Count>0){b.AppendLine("* level "+F(d.Level)+" m: "+op.Count+" opening(s), "+d.OpeningArea.ToString("0.0",Ci)+" m2 = "+(100*d.OpeningShare).ToString("0.#",Ci)+" % of the floor "+d.FloorArea.ToString("0.0",Ci)+" m2: "+string.Join(", ",op.Select(o=>"x "+F(o.X1)+" to "+F(o.X2)+" z "+F(o.Z1)+" to "+F(o.Z2))));
    b.AppendLine("*   no floor load on the openings: leave them out of the FLOOR LOAD ranges of the model (STAAD loads every closed panel in a range)");
    if(d.OpeningShare>0.5)b.AppendLine("*   openings over 50 % of the floor area: diaphragm discontinuity (NSCP Table 208-10, type 3) - check whether a rigid diaphragm still applies");}}
  b.AppendLine("UNIT METER KN");b.AppendLine("FLOOR DIAPHRAGM");int n=0;foreach(var d in levels)b.AppendLine("DIA "+(++n)+" TYPE RIG HEI "+F(d.Level));
  b.AppendLine("*");b.AppendLine("* or, with the control node as the master joint (use one of the two, not both):");
  foreach(var d in levels)b.AppendLine("SLAVE ZX MASTER "+d.Control+" JOINT "+Ranges(d.Joints.Where(x=>x!=d.Control)));
  return StaadLines.Wrap(b.ToString().TrimEnd());}
}
}
