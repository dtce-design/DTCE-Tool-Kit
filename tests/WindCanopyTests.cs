using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* canopies take the roof overhang wind load (owner, 3 December 2026: "yung sa wind load bakit wala sa mga canopies?") */
static class WindCanopyTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 /* a 12 x 6 m two-storey frame (levels 0, 4, 8), columns at the corners and at X = 6 */
 static StringBuilder J=new StringBuilder(),M=new StringBuilder();static Dictionary<string,int> ids=new Dictionary<string,int>();static int jn,mn;
 static int P(double x,double y,double z){string k=x.ToString(Ci)+" "+y.ToString(Ci)+" "+z.ToString(Ci);int v;if(!ids.TryGetValue(k,out v)){v=++jn;ids[k]=v;J.Append(v+" "+k+";\n");}return v;}
 static int Mem(int a,int b){M.Append(++mn+" "+a+" "+b+";\n");return mn;}
 static void Frame(){foreach(var y in new[]{4.0,8}){foreach(var z in new[]{0.0,6}){Mem(P(0,y,z),P(6,y,z));Mem(P(6,y,z),P(12,y,z));}foreach(var x in new[]{0.0,6,12})Mem(P(x,y,0),P(x,y,6));}
  foreach(var x in new[]{0.0,6,12})foreach(var z in new[]{0.0,6}){Mem(P(x,0,z),P(x,4,z));Mem(P(x,4,z),P(x,8,z));}}
 static WindFaceTypes T(string travel){var t=new WindFaceTypes{Travel=travel,Ww=1,Lw=2,Sw=3,Top=8,Leeward=1,Side=2,HasRoof=true,OhUnder=0.9};t.WwInt.Add(3);t.WwHeig.Add(8);
  t.Zones.Add(new[]{0,2.0,-2,0.2,-1.5,-0.1});t.Zones.Add(new[]{2,1e6,-1,0.1,-0.6,-0.1});return t;}
 static string Roof(StaadModel m,string travel,bool uplift,out string note){var plans=WindEdgeLoads.Plans(m,0,8,out note);return WindEdgeLoads.RoofText(m,plans,T(travel),uplift,0,out note);}
 static void Main(){
  Frame();
  /* sloped canopy on the +Z face at the first floor: rafters from Y 4 at Z 6 down to Y 3.7 at Z 8, edge beam at the tips */
  var raf=new List<int>();foreach(var x in new[]{0.0,6,12})raf.Add(Mem(P(x,4,6),P(x,3.7,8)));int e1=Mem(P(0,3.7,8),P(6,3.7,8)),e2=Mem(P(6,3.7,8),P(12,3.7,8));
  /* knee brace under the middle rafter, from the wall line up to the tip */int knee=Mem(P(6,1.5,6),P(6,3.7,8));
  /* an outside stair landing at +X with a flight down to the ground: not a canopy */int land=Mem(P(12,2,0),P(14,2,0)),land2=Mem(P(14,2,0),P(14,2,2)),flight=Mem(P(14,2,2),P(14,0,5));
  string std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n"+J+"MEMBER INCIDENCES\n"+M+"SUPPORTS\n";var m=RedundancyFactor.ReadModel(std);
  string n;string ww=Roof(m,"-Z",true,out n);
  /* wind toward -Z: the canopy is on the windward face; external zone 1 -1.5 minus the underside 0.9 = -2.4 kPa (up), rafters 3 / 6 / 3 m apart */
  Check(ww.Contains("* canopies outside the building outline"),"canopy block written: "+ww.Replace("\n"," / "));
  Check(ww.Contains("\n"+raf[0]+" UNI Y 7.2")&&ww.Contains("\n"+raf[1]+" UNI Y 14.4")&&ww.Contains("\n"+raf[2]+" UNI Y 7.2"),"rafters: w = 2.4 x spacing upward: "+ww.Replace("\n"," / "));
  Check(!ww.Contains("\n"+e1+" UNI")&&!ww.Contains("\n"+e2+" UNI")&&!ww.Contains("\n"+knee+" UNI"),"edge beams and the knee brace not loaded");
  Check(!ww.Contains("\n"+land+" UNI")&&!ww.Contains("\n"+land2+" UNI")&&!ww.Contains("\n"+flight+" UNI"),"the outside stair landing is not a canopy");
  Check(n.Contains("1 canopy (+Z side"),"note names the canopy: "+n);
  /* wind toward +Z: the canopy is at the leeward face (6 m from the windward edge, zone 2): external -0.6, no underside */
  string lw=Roof(m,"+Z",true,out n);Check(lw.Contains("\n"+raf[1]+" UNI Y 3.6")&&lw.Contains("\n"+raf[0]+" UNI Y 1.8"),"leeward canopy: zone 2 top surface only: "+lw.Replace("\n"," / "));
  /* -GCpi case (Cp branch 2): downward top pressure -0.1 -> 0.6 down on the middle rafter at the leeward face */
  string dn=Roof(m,"+Z",false,out n);Check(dn.Contains("\n"+raf[1]+" UNI Y 0.6"),"branch 2: "+dn.Replace("\n"," / "));
  /* the wind case figure counts the canopy lines */
  Check(System.Text.RegularExpressions.Regex.Matches(ww,@"\bUNI G?Y\b").Count>=3,"member load lines countable");
  /* the calculation for the report: the same numbers, per Case 1 load case */
  {var link=new Dictionary<string,string>{{"-Z",T("-Z").Pack()},{"+Z",T("+Z").Pack()}};var calcs=WindEdgeLoads.OverhangCalcs(link,m);
   var cases=calcs.Where(c=>c.Kind=="case").Select(c=>c.Label).ToList();Check(cases.Count==4&&cases.Any(c=>c.Contains("toward -Z (+GCpi")),"four Case 1 headings: "+string.Join(" | ",cases));
   var mid=calcs.FirstOrDefault(c=>c.Kind=="canopy"&&c.Text=="w = -(p_top - 0.8 qh G) x s = -(-1.5 - 0.9) x 6 m");Check(mid!=null&&mid.Result=="14.4 kN/m up"&&mid.Label.Contains("+Z side")&&mid.Label.Contains("rafter "+raf[1]),"windward canopy calculation line: "+string.Join(" | ",calcs.Select(c=>c.Label+" :: "+c.Text+" = "+c.Result)));
   /* the report pages draw them (calculation-sheet lines under each Case 1 heading) */
   var bf=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var form=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(WindDesignForm));
   typeof(WindDesignForm).GetField("caseEdges",bf).SetValue(form,calcs);var doc=new CalculationDocument("t");typeof(WindDesignForm).GetMethod("AddOverhangPages",bf).Invoke(form,new object[]{doc});
   Check(doc.Sheets.Count==1,"one report page for the canopy calculation ("+doc.Sheets.Count+")");
   for(int k=0;k<doc.Sheets.Count;k++)using(var pb=new System.Drawing.Bitmap(1190,1684)){using(var g=System.Drawing.Graphics.FromImage(pb)){g.Clear(System.Drawing.Color.White);g.ScaleTransform(2,2);doc.Sheets[k](g);}if(Environment.GetEnvironmentVariable("WC_SHOT")!=null)pb.Save(Environment.GetEnvironmentVariable("WC_SHOT")+"/overhang"+k+".png");}
   var edge=calcs.FirstOrDefault(c=>c.Kind=="canopy"&&c.Text.EndsWith("x 3 m")&&c.Text.Contains("0.8 qh G"));Check(edge!=null&&edge.Label.Contains("rafters "+raf[0]+", "+raf[2]),"edge rafters merged in one line: "+(edge==null?"none":edge.Label));}
  /* a flat canopy (same level as the floor, closed panels) stays a slab overhang - not loaded twice */
  {J.Clear();M.Clear();ids.Clear();jn=mn=0;Frame();var r2=new List<int>();foreach(var x in new[]{0.0,6,12})r2.Add(Mem(P(x,4,6),P(x,4,8)));Mem(P(0,4,8),P(6,4,8));Mem(P(6,4,8),P(12,4,8));
   var m2=RedundancyFactor.ReadModel("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n"+J+"MEMBER INCIDENCES\n"+M+"SUPPORTS\n");string n2;string r=Roof(m2,"-Z",true,out n2);
   Check(r.Contains("YRANGE 3.95 4.05 FLOAD")&&!r.Contains("* canopies"),"closed flat canopy: FLOOR LOAD overhang only: "+r.Replace("\n"," / "));
   var calcs=WindEdgeLoads.OverhangCalcs(new Dictionary<string,string>{{"-Z",T("-Z").Pack()}},m2);var sl=calcs.FirstOrDefault(c=>c.Kind=="slab"&&c.Label.Contains("level 4 m, +Z edge"));
   Check(sl!=null&&sl.Text.Contains("-1.5 - 0.9")&&sl.Result=="2.4 kPa up"&&sl.Label.Contains("X 0-12, Z 6-8 m"),"slab overhang calculation, cells merged: "+string.Join(" | ",calcs.Select(c=>c.Label+" :: "+c.Text+" = "+c.Result)));}
  Console.WriteLine("WindCanopyTests passed: "+checks+" checks");}
}
