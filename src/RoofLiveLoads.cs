using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;
namespace BeamScheduleFormatter {
/* the roof live load case LLR on the STAAD model (owner, 27 November 2026: "add roof live load based doon sa staad file, iload at mamili ng
   appropriate load value"): NSCP 2015 Section 205.4, Table 205-3 (Method 1), acting vertically on the horizontal projection.
   - slab roofs: every cell of a level that no higher level covers (WindEdgeLoads.Plans, as the wind roof loads) gets a FLOOR LOAD; its Lr is
     chosen from the cell's area - the panel between the beams, the tributary area of the beams around it - with the flat-roof row (row 1);
   - trussed roofs at any level (over the top floor, a lower wing, a canopy): the top chords of each truss plane get MEMBER LOAD UNI PY (projected on the horizontal) of
     w = Lr x truss spacing; Lr from the steepest top chord (row 1 below 4 in 12, row 2 below 12 in 12, row 3 above) and the truss's
     tributary area = horizontal span x spacing; the ceiling under the trusses takes none.
   Roof decks used as an occupancy (Table 205-1, 18), awnings (row 4) and greenhouses (row 5) cannot be told from the model: the note says so. */
static class RoofLiveLoads {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v){return Math.Round(v,3).ToString("0.###",Ci);}
 internal sealed class Region {public string Kind,Where,Basis;public double Area,Slope,Lr;public int Row;}
 /* Table 205-3: row (1 flat / < 4:12, 2 4:12 to < 12:12, 3 12:12 and over) and tributary area (0-20, 21-60, over 60 m2) */
 internal static double Lr(int row,double area){int col=area<=20?0:area<=60?1:2;return row==1?new[]{1.00,0.75,0.60}[col]:row==2?new[]{0.75,0.70,0.60}[col]:0.60;}
 internal static int RowOf(double slope){return slope<4.0/12-1e-9?1:slope<1-1e-9?2:3;}
 static string AreaBand(double a){return a<=20?"0 to 20 m²":a<=60?"21 to 60 m²":"over 60 m²";}
 /* what was loaded, for the plan figures: panels {level, x1, x2, z1, z2, Lr} and truss top chords {level, x1, z1, x2, z2, Lr} */
 internal static List<double[]> LastPanels=new List<double[]>(),LastChords=new List<double[]>();
 /* every slab roof panel with its tributary area, for the report (owner, 28 November 2026: "pano nagcome up sa tributary area"), and the
    openings left out {level, x1, x2, z1, z2} */
 internal sealed class PanelCalc {public double Y,X1,X2,Z1,Z2,Area,Lr,BeamArea=double.NaN,Governing;public string BeamSide="";public int Cells;public bool Closed;}
 internal static List<PanelCalc> LastCalcs=new List<PanelCalc>();internal static List<double[]> LastOpenings=new List<double[]>();internal static List<string> LastOpeningBy=new List<string>();
 internal static string Text(StaadModel m,out string note,out List<Region> regions){note="";regions=new List<Region>();LastPanels=new List<double[]>();LastChords=new List<double[]>();LastCalcs=new List<PanelCalc>();LastOpenings=new List<double[]>();LastOpeningBy=new List<string>();if(m==null||m.Joints.Count==0)return "";
  double k=m.ToMetre;/* the ground (tie / grade beams, slab on grade) is never a roof */double baseY=WindEdgeLoads.GroundLevel(m),topY=m.Joints.Values.Max(j=>m.H(j))*k;string n0;
  var main=WindEdgeLoads.Plans(m,baseY,topY,out n0).Where(p=>p.Y>baseY+1e-3).OrderBy(p=>p.Y).ToList();double topMain=main.Count>0?main[main.Count-1].Y:baseY;
  /* trussed roofs at every level of the model: over the top floor, a lower wing, a canopy or a setback; their ceilings take no roof load */
  string an;var ordered=WindEdgeLoads.Plans(m,baseY,1e9,out an,true).Where(p=>p.Y>baseY+1e-3&&p.Faces.Count>0).OrderBy(p=>p.Y).ToList();
  var covers=new List<double[]>();/* y, x1, x2, z1, z2 */var member=new StringBuilder();var chords=new List<WindEdgeLoads.TrussChord>();var done=new HashSet<double>();
  var levels=ordered.Select(p=>p.Y).Concat(new[]{topMain}).Distinct().OrderBy(y=>y).ToList();
  foreach(var y in levels){double[] cover;var found=WindEdgeLoads.TrussTopChords(m,y,ordered,out cover).Where(c=>!done.Contains(c.No)).ToList();if(found.Count==0)continue;
   foreach(var c in found)done.Add(c.No);chords.AddRange(found);if(cover!=null)covers.Add(new[]{y,cover[0],cover[1],cover[2],cover[3]});
   foreach(var g in found.GroupBy(c=>c.Plane).OrderBy(g=>g.Key)){var list=g.ToList();double span=list.Max(c=>Math.Max(c.U1,c.U2))-list.Min(c=>Math.Min(c.U1,c.U2)),trib=Math.Abs(list[0].Trib);
    double slope=list.Max(c=>Math.Abs(c.U2-c.U1)>1e-6?Math.Abs(c.Y2-c.Y1)/Math.Abs(c.U2-c.U1):0);double area=span*trib;int row=RowOf(slope);double lr=Lr(row,area);
    var r=new Region{Kind="Truss",Where="level "+F(y)+" m, truss "+(list[0].SpanX?"Z = ":"X = ")+F(g.Key)+" m",Area=area,Slope=slope,Row=row,Lr=lr,Basis="span "+F(span)+" m × spacing "+F(trib)+" m = "+F(area)+" m², slope "+F(slope*12)+" in 12"};regions.Add(r);
    member.Append("\n* ").Append(r.Where).Append(": ").Append(r.Basis).Append(", row ").Append(row).Append(", Lr = ").Append(F(lr)).Append(" kPa x ").Append(F(trib)).Append(" m");
    foreach(var c in list){member.Append("\n").Append(c.No).Append(" UNI PY ").Append(F(-lr*trib));LastChords.Add(c.SpanX?new[]{y,c.U1,c.Plane,c.U2,c.Plane,lr}:new[]{y,c.Plane,c.U1,c.Plane,c.U2,lr});}}}
  /* slab roofs: cells of every level not covered by a higher level (nor the ceiling under the trusses) */
  var floor=new StringBuilder();var skipped=new StringBuilder();int cells=0;
  for(int li=0;li<ordered.Count;li++){var p=ordered[li];var higher=ordered.Skip(li+1).ToList();
   /* the slab panels between the beams (WindEdgeLoads.Panels): Lr from the panel's own area, the tributary area of the beams around it;
      a panel is roof when most of it has no higher level (nor trusses) over it */
   var panels=WindEdgeLoads.Panels(p);var val=new double?[panels.Count];var roof=new bool[panels.Count];
   for(int q=0;q<panels.Count;q++){double roofA=0;foreach(var c in panels[q].Cells){int i=c[0],j=c[1];double cx=(p.Xs[i]+p.Xs[i+1])/2,cz=(p.Zs[j]+p.Zs[j+1])/2;if(higher.Any(h=>WindEdgeLoads.InsideAt(h,cx,cz)))continue;
     if(covers.Any(cv=>Math.Abs(p.Y-cv[0])<1e-3&&cx>cv[1]-1e-6&&cx<cv[2]+1e-6&&cz>cv[3]-1e-6&&cz<cv[4]+1e-6))continue;roofA+=(p.Xs[i+1]-p.Xs[i])*(p.Zs[j+1]-p.Zs[j]);}
    if(roofA<=0.5*panels[q].Area)continue;if(panels[q].Opening){LastOpenings.Add(new[]{p.Y,panels[q].X1,panels[q].X2,panels[q].Z1,panels[q].Z2});LastOpeningBy.Add(panels[q].OpeningBy);continue;}roof[q]=true;}
   /* NSCP 2015 Table 205-3: the tributary loaded area of each structural member (owner, 28 November 2026: "kung ano yung nasa code sa
      pagcompute ng tributary area yun ang gamitin"). The slab: the panel area. A beam: the roof area it carries from the panels on both
      sides, split at 45 degrees (a side of length a of a panel a x b takes a²/4 when a <= b, else (b/2)(a - b/2); an L-shaped panel shares its
      area in proportion to the side lengths). One FLOOR LOAD acts on the slab and on every beam around the panel, so the panel takes the
      Lr of the smallest of these areas (girders and columns with larger areas are not reduced: on the safe side). */
   var edgeLoad=new Dictionary<string,double>();var sides=new List<Dictionary<string,List<string>>>();
   for(int q=0;q<panels.Count;q++){var bySide=new Dictionary<string,List<string>>();sides.Add(bySide);if(!roof[q])continue;var pn=panels[q];var cellSet=new HashSet<long>(pn.Cells.Select(c=>c[0]*100000L+c[1]));
    double lx=pn.X2-pn.X1,lz=pn.Z2-pn.Z1;bool rect=Math.Abs(lx*lz-pn.Area)<1e-6;double perim=0;var edges=new List<Tuple<string,string,double,string>>();/* key, side, length, along */
    foreach(var c in pn.Cells){int i=c[0],j=c[1];double ex=p.Xs[i+1]-p.Xs[i],ez=p.Zs[j+1]-p.Zs[j];
     if(!cellSet.Contains((i-1)*100000L+j))edges.Add(Tuple.Create("V"+i+","+j,"X = "+F(p.Xs[i]),ez,"Z"));if(!cellSet.Contains((i+1)*100000L+j))edges.Add(Tuple.Create("V"+(i+1)+","+j,"X = "+F(p.Xs[i+1]),ez,"Z"));
     if(!cellSet.Contains(i*100000L+j-1))edges.Add(Tuple.Create("H"+i+","+j,"Z = "+F(p.Zs[j]),ex,"X"));if(!cellSet.Contains(i*100000L+j+1))edges.Add(Tuple.Create("H"+i+","+(j+1),"Z = "+F(p.Zs[j+1]),ex,"X"));}
    perim=edges.Sum(e=>e.Item3);
    foreach(var e in edges){double side=e.Item4=="X"?lx:lz,other=e.Item4=="X"?lz:lx;double share=rect?(side<=other?side*side/4:other/2*(side-other/2))*e.Item3/side:pn.Area*e.Item3/Math.Max(perim,1e-9);
     double v;edgeLoad.TryGetValue(e.Item1,out v);edgeLoad[e.Item1]=v+share;List<string> list;if(!bySide.TryGetValue(e.Item2,out list))bySide[e.Item2]=list=new List<string>();list.Add(e.Item1);}}
   for(int q=0;q<panels.Count;q++){if(!roof[q])continue;double area=panels[q].Area;double beam=double.NaN;string where="";
    foreach(var sd in sides[q]){double t=sd.Value.Sum(ek=>edgeLoad[ek]);if(double.IsNaN(beam)||t<beam-1e-9){beam=t;where=sd.Key;}}
    double gov=double.IsNaN(beam)?area:Math.Min(area,beam);val[q]=Lr(1,gov);if(panels[q].Closed)cells++;
    LastCalcs.Add(new PanelCalc{Y=p.Y,X1=panels[q].X1,X2=panels[q].X2,Z1=panels[q].Z1,Z2=panels[q].Z2,Area=area,BeamArea=beam,BeamSide=where,Governing=gov,Lr=val[q].Value,Cells=panels[q].Cells.Count,Closed=panels[q].Closed});
    var reg=regions.FirstOrDefault(x=>x.Kind=="Slab"&&Math.Abs(x.Slope-p.Y)<1e-6&&Math.Abs(x.Lr-val[q].Value)<1e-9);
    if(reg==null)regions.Add(new Region{Kind="Slab",Where="level "+F(p.Y)+" m",Slope=p.Y,Area=gov,Row=1,Lr=val[q].Value,Basis="smallest member tributary area "+AreaBand(gov)});else reg.Area=Math.Max(reg.Area,gov);}
   int open,clash;var boxes=WindEdgeLoads.PanelBoxes(p,panels,val,out open,out clash);
   foreach(var r in boxes)LastPanels.Add(new[]{p.Y,r[0],r[1],r[2],r[3],r[4]});
   skipped.Append(WindEdgeLoads.SkipNote(p.Y,open,clash));floor.Append(WindEdgeLoads.FloorLines(p.Y,boxes));}
  if(floor.Length==0&&member.Length==0){note="no roof found in the model";return "";}
  var b=new StringBuilder("* roof live load, NSCP 2015 Section 205.4, Table 205-3 (Method 1),\n* on the horizontal projection; Lr by slope and tributary area\nUNIT METER KN");
  b.Append(skipped);if(floor.Length>0)b.Append("\n* slab roofs: Lr by the smallest tributary area of the slab panel\n* and its beams (Table 205-3)\nFLOOR LOAD").Append(floor);
  if(member.Length>0)b.Append("\n* trusses: w = Lr x truss spacing, projected on the horizontal (PY)\nMEMBER LOAD").Append(member);
  note=(cells>0?cells+" slab roof panels":"")+(cells>0&&chords.Count>0?", ":"")+(chords.Count>0?chords.Count+" truss top chords in "+chords.Select(c=>c.Plane).Distinct().Count()+" trusses":"")+
   (LastOpenings.Count>0?", "+LastOpenings.Count+" opening(s) left out":"")+"; Lr "+string.Join(", ",regions.Select(r=>r.Lr).Distinct().OrderByDescending(x=>x).Select(F))+" kPa. Roof decks used as an occupancy take Table 205-1, 18 (as the area served) in a live load case instead.";
  return b.ToString();}
}
}
