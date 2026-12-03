using System;using System.Linq;using System.Drawing;using System.Collections.Generic;using BeamScheduleFormatter;
/* the 3D interaction surface checked against RCDC's own capacities (owner, 3 December 2026: "sure ka bang tama yung 3D diagram"); made-up sections */
static class ColumnSurfaceCheckTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 [STAThread]static void Main(){
  var s=ColumnReport.SectionData.From("400 X 700","4-Ø25 + 6-Ø20","Ø10 @ 100",null);double cap;var mer=ColumnInteraction.Surface(s,28,420,out cap);
  /* rows whose Mcap is this surface's own capacity agree; the Mx (lever along D = 700) capacity is larger than the My one */
  double cx=ColumnInteraction.CapacityAt(mer,cap,1000,1,0),cy=ColumnInteraction.CapacityAt(mer,cap,1000,0,1);Check(cx>cy*1.4&&cy>0,"strong axis Mx larger than My ("+cx+", "+cy+")");
  var rows=new List<double[]>();foreach(var pu in new[]{0.0,500,1500,2500})foreach(var a in new[]{0.0,0.4,1.2}){double mx=Math.Cos(a)*100,my=Math.Sin(a)*100;rows.Add(new[]{pu,mx,my,ColumnInteraction.CapacityAt(mer,cap,pu,mx,my)});}
  Check(Math.Abs(ColumnInteraction.Agreement(mer,cap,rows,false)-1)<1e-6,"own capacities agree");
  /* RCDC's Mux / Muy the other way round: the swapped reading agrees, the direct one does not */
  var sw=rows.Select(q=>new[]{q[0],q[2],q[1],q[3]}).ToList();Check(Math.Abs(ColumnInteraction.Agreement(mer,cap,sw,true)-1)<1e-6&&Math.Abs(ColumnInteraction.Agreement(mer,cap,sw,false)-1)>0.15,"swapped axes found");
  /* forces of a larger section: this surface gives about a third */
  var big=rows.Select(q=>new[]{q[0],q[1],q[2],q[3]*3}).ToList();Check(Math.Abs(ColumnInteraction.Agreement(mer,cap,big,false)-1/3.0)<0.01,"a third of RCDC's capacity");
  /* drawn without errors in all three cases */
  using(new ReportPaperScope())using(var bmp=new Bitmap(800,500))using(var g=Graphics.FromImage(bmp)){foreach(var d in new[]{rows,sw,big})ColumnInteraction.DrawSurface(g,new RectangleF(0,0,400,250),s,28,420,d,d[5],"3D");}
  Console.WriteLine("ColumnSurfaceCheckTests passed: "+checks+" checks");}
}
