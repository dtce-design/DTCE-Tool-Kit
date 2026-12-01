using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;
namespace BeamScheduleFormatter {
/* Floor diaphragms and their control (master) nodes from the STAAD model (owner, 29 November 2026: "pano kapag sa floor diaphragm mamimili ng
   control node? ... nalilito ako sa openings"; "pwede na ikaw magbibigay ng control node? based sa std file ko"): the centre of mass of each level
   from the seismic weight the app reads from the model (StoreyWeights: dead reference loads, self weight, floor / member / joint loads, 0.25 LL3),
   the control node = the joint of that floor nearest to it. Openings carry no floor load, so the centre of mass already follows them. */
sealed class DiaphragmLevel {public double Level,W,Cx,Cz,Distance;public int Control;public List<int> Joints=new List<int>();public int Parts=1;
 /* the closed beam panels of the level and its openings (owner, 30 November 2026: "pano magseselect ng mga opening sa diaphragm") */
 public WindPlanLevel Plan;public List<WindEdgeLoads.SlabPanel> Panels=new List<WindEdgeLoads.SlabPanel>();public double FloorArea,OpeningArea;
 /* the block of the level (1 when the level is one block) */public int Block=1;public string Name{get{return "level "+Level.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" m"+(Parts>1?" block "+Block+" of "+Parts:"");}}
 public List<WindEdgeLoads.SlabPanel> Openings{get{return Panels.Where(p=>p.Closed&&p.Opening).ToList();}}
 public double OpeningShare{get{return FloorArea>0?OpeningArea/FloorArea:0;}}}
static class FloorDiaphragm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v){return Math.Abs(v)<5e-7?"0":v.ToString("0.###",Ci);}
 internal static List<DiaphragmLevel> Levels(StaadModel m,List<StoreyWeight> weights){var list=new List<DiaphragmLevel>();if(m==null||m.ZUp||weights==null)return list;double k=m.ToMetre;/* from the lowest joint: basement levels below Y = 0 too */var plans=StoreyWeights.AllPlans(m);
  foreach(var w in weights){if(w.W<=0||double.IsNaN(w.Cx))continue;
   /* the floor joints: ends of the horizontal members at this level */
   var js=new HashSet<int>();var adj=new Dictionary<int,List<int>>();
   foreach(var mb in m.Members.Values){StaadJoint a,b;if(!m.Joints.TryGetValue(mb.A,out a)||!m.Joints.TryGetValue(mb.B,out b))continue;
    if(Math.Abs(m.H(a)*k-w.Level)>0.01||Math.Abs(m.H(b)*k-w.Level)>0.01)continue;js.Add(mb.A);js.Add(mb.B);
    List<int> l;if(!adj.TryGetValue(mb.A,out l))adj[mb.A]=l=new List<int>();l.Add(mb.B);if(!adj.TryGetValue(mb.B,out l))adj[mb.B]=l=new List<int>();l.Add(mb.A);}
   if(js.Count==0)continue;
   /* separate blocks at the level (beams not connected; owner, 30 November 2026: "pano if ganito?" - two blocks with the centre of mass in the
      empty space between them): each block is its own diaphragm with its own weight, centre of mass and control node */
   var blocks=new List<List<int>>();var seen=new HashSet<int>();foreach(var j0 in js.OrderBy(x=>x)){if(seen.Contains(j0))continue;var part=new List<int>();var st=new Stack<int>();st.Push(j0);seen.Add(j0);while(st.Count>0){int c=st.Pop();part.Add(c);foreach(var n in adj[c])if(seen.Add(n))st.Push(n);}blocks.Add(part);}
   Func<int,double> X=jn=>m.P1(m.Joints[jn])*k,Z=jn=>m.P2(m.Joints[jn])*k;
   var boxes=blocks.Select(b=>new[]{b.Min(X),b.Max(X),b.Min(Z),b.Max(Z)}).ToList();
   Func<double[],double,double,double> gap=(bx,x,z)=>{double dx=Math.Max(0,Math.Max(bx[0]-x,x-bx[1])),dz=Math.Max(0,Math.Max(bx[2]-z,z-bx[3]));return Math.Sqrt(dx*dx+dz*dz);};
   var bw=new double[blocks.Count];var bx2=new double[blocks.Count];var bz2=new double[blocks.Count];
   if(blocks.Count==1){bw[0]=w.W;bx2[0]=w.Cx*w.W;bz2[0]=w.Cz*w.W;}
   else foreach(var pt in w.Parts){int best=0;double bd=double.MaxValue;for(int q=0;q<blocks.Count;q++){double d=gap(boxes[q],pt[0],pt[1]);if(d<bd){bd=d;best=q;}}bw[best]+=pt[2];bx2[best]+=pt[2]*pt[0];bz2[best]+=pt[2]*pt[1];}
   var p=plans.OrderBy(q=>Math.Abs(q.Y-w.Level)).FirstOrDefault();if(p!=null&&Math.Abs(p.Y-w.Level)>0.05)p=null;var panels=p==null?new List<WindEdgeLoads.SlabPanel>():WindEdgeLoads.Panels(p);
   for(int q=0;q<blocks.Count;q++){if(bw[q]<=0)continue;var d=new DiaphragmLevel{Level=w.Level,W=bw[q],Cx=bx2[q]/bw[q],Cz=bz2[q]/bw[q],Joints=blocks[q].OrderBy(x=>x).ToList(),Parts=blocks.Count,Block=q+1};
    var best=d.Joints.OrderBy(jn=>Math.Pow(X(jn)-d.Cx,2)+Math.Pow(Z(jn)-d.Cz,2)).First();d.Control=best;d.Distance=Math.Sqrt(Math.Pow(X(best)-d.Cx,2)+Math.Pow(Z(best)-d.Cz,2));
    /* openings: panels of an OPEN member group of the .std or picked on the plan; they carry no floor load, so the CM already leaves them out */
    if(p!=null){var bx=boxes[q];d.Plan=p;d.Panels=panels.Where(pn=>blocks.Count==1||gap(bx,(pn.X1+pn.X2)/2,(pn.Z1+pn.Z2)/2)<1e-6).ToList();d.FloorArea=d.Panels.Where(x=>x.Closed).Sum(x=>x.Area);d.OpeningArea=d.Openings.Sum(x=>x.Area);}
    list.Add(d);}}
  return list;}
 /* "1 TO 5 7 9 TO 12" */
 internal static string Ranges(IEnumerable<int> nos){var l=nos.OrderBy(x=>x).ToList();var parts=new List<string>();for(int i=0;i<l.Count;){int j=i;while(j+1<l.Count&&l[j+1]==l[j]+1)j++;parts.Add(j>i+1?l[i]+" TO "+l[j]:j==i+1?l[i]+" "+l[j]:l[i].ToString(Ci));i=j+1;}return string.Join(" ",parts);}
 internal static string Staad(StaadModel m,List<DiaphragmLevel> levels){return Staad(m,levels,false);}
 /* dependent: CONTROL / DEPENDENT lines instead of FLOOR DIAPHRAGM - never both in one STAAD input */
 internal static string Staad(StaadModel m,List<DiaphragmLevel> levels,bool dependent){return Staad(m,levels,dependent,null);}
 /* text: the model input, for its units (no UNIT line / the length unit in effect at the end of MEMBER PROPERTY); without it the block
    returns to the JOINT COORDINATES unit */
 internal static string Staad(StaadModel m,List<DiaphragmLevel> levels,bool dependent,string text){if(levels.Count==0)return "";double k=m.ToMetre;var b=new StringBuilder();
  b.AppendLine("* floor diaphragms from the model: centre of mass (CM) of the seismic weight W of each level");b.AppendLine("* (dead reference loads + 0.25 storage live LL3); control node = floor joint nearest to the CM");
  foreach(var d in levels){var j=m.Joints[d.Control];b.AppendLine("* "+d.Name+": W = "+d.W.ToString("0.0",Ci)+" kN, CM x = "+F(d.Cx)+" z = "+F(d.Cz)+" m; control node "+d.Control+" ("+F(m.P1(j)*k)+", "+F(m.P2(j)*k)+"), "+F(d.Distance)+" m from the CM");
   if(d.Parts>1&&d.Block==1)b.AppendLine("*   level "+F(d.Level)+" m has "+d.Parts+" separate blocks (no beams between them): each is its own diaphragm");
   var op=d.Openings;if(op.Count>0){b.AppendLine("* "+d.Name+": "+op.Count+" opening(s), "+d.OpeningArea.ToString("0.0",Ci)+" m2 = "+(100*d.OpeningShare).ToString("0.#",Ci)+" % of the floor "+d.FloorArea.ToString("0.0",Ci)+" m2: "+string.Join(", ",op.Select(o=>"x "+F(o.X1)+" to "+F(o.X2)+" z "+F(o.Z1)+" to "+F(o.Z2))));
    b.AppendLine("*   no floor load on the openings: leave them out of the FLOOR LOAD ranges of the model (STAAD loads every closed panel in a range)");
    if(d.OpeningShare>0.5)b.AppendLine("*   openings over 50 % of the floor area: diaphragm discontinuity (NSCP Table 208-10, type 3) - check whether a rigid diaphragm still applies");}}
  /* one of the two only (owner's STAAD run, 30 November 2026: "DEPENDENT-CONTROL CANNOT BE DEFINED ALONG WITH FLOOR DIAPHRAGM") */
  /* HEI / BASE are in metres: the block sets the length unit alone (STAAD keeps the force unit) and ends with a real UNIT line back to the
     model's length unit */
  if(!dependent){StaadUnits units=text==null?null:BeamOffsets.Units(text);bool none=units!=null&&!units.BeforeCoordinates;
   if(none)b.AppendLine("* the model has no UNIT line before JOINT COORDINATES: the coordinates were taken as metres (STAAD's default units are not metres)");
   b.AppendLine("UNIT METER");b.AppendLine("FLOOR DIAPHRAGM");int n=0;foreach(var d in levels)b.AppendLine("DIA "+(++n)+" TYPE RIG HEI "+F(d.Level)+(d.Parts>1?" JOINT "+Ranges(d.Joints):""));
   /* the base level of the block (owner's STAAD run, 30 November 2026: a "BASE 0" left after other lines was "NOT RECOGNIZED"): the lowest joint level */
   b.AppendLine("BASE "+F(m.Joints.Values.Min(j=>m.H(j))*k));
   /* STAAD's soft storey check needs this FLOOR DIAPHRAGM (owner's run, 30 November 2026: with DEPENDENT lines "RIGID DIAPHRAGMS ARE NOT DEFINED. THERE WILL BE NO SOFT STORY CHECKING"; "gusto ko walang warning") */b.AppendLine("CHECK SOFT STORY ASCE7");
   string back=units!=null&&units.AfterProperties!=null?units.AfterProperties:none?null:BeamOffsets.UnitName(k);
   if(back!=null){b.AppendLine("* back to the model's length unit");b.AppendLine("UNIT "+back);}
   else b.AppendLine(none?"* no model UNIT line to restore: UNIT METER stays in effect after this block":"* the JOINT COORDINATES unit has no STAAD name: restate the model's UNIT line after this block");}
  /* STAAD.Pro 2026 replaced MASTER / SLAVE with CONTROL / DEPENDENT (owner's STAAD message, 30 November 2026; TR28.1; older STAAD: SLAVE ZX MASTER n JOINT ...) */
  else{b.AppendLine("* CONTROL / DEPENDENT: no BASE and no CHECK SOFT STORY (they need FLOOR DIAPHRAGM); the Load Combinations output then leaves out");b.AppendLine("* CHECK IRREGULARITIES and PRINT DIAPHRAGM CR when this model is on its Primary loads tab");
   foreach(var d in levels)b.AppendLine("DEPENDENT ZX CONTROL "+d.Control+" JOINT "+Ranges(d.Joints.Where(x=>x!=d.Control)));}
  /* the same line breaks on every system (Windows AppendLine writes \r\n; the window converts for display) */return StaadLines.Wrap(b.ToString().Replace("\r\n","\n").TrimEnd());}
}
}
