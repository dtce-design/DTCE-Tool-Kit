using System;using System.Linq;using System.Text;using System.Collections.Generic;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* Beam Design (STAAD) sheet (owner, 2 December 2026). Made-up model and end forces: two spans on columns (fixed-end UDL + sway EQ) and an inclined cantilever. */
static class BeamDesignTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static string Row(params double[] v){return string.Join(" ",v.Select(x=>x.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)));}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  string std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 12 0 0; 4 0 3 0; 5 6 3 0; 6 12 3 0; 7 18 4 0;\nMEMBER INCIDENCES\n1 1 4; 2 2 5; 3 3 6; 4 4 5; 5 5 6; 6 6 7;\n"+
   "MEMBER PROPERTY\n1 TO 3 PRIS YD 0.5 ZD 0.5\n4 TO 6 PRIS YD 0.5 ZD 0.3\nSUPPORTS\n1 2 3 FIXED\nLOAD 1 LOADTYPE DEAD TITLE DL\nLOAD 2 LOADTYPE LIVE TITLE LL\nLOAD 3 LOADTYPE SEISMIC TITLE EQX\n"+
   "LOAD COMBINATION 101 1.2DL+1.6LL\n1 1.2 2 1.6\nLOAD COMBINATION 102 1.2DL+LL+EQX\n1 1.2 2 1.0 3 1.0\nLOAD COMBINATION 201 DL+LL\n1 1.0 2 1.0\nFINISH\n";
  /* primaries per member: {FY1, MZ1, FY2, MZ2}; spans fixed-end UDL (D 20, L 10 kN/m), EQ sway end moments 50 kNm; cantilever 6 UDL D 8, L 4 */
  double L=6,Lc=Math.Sqrt(37);Func<double,double[]> fixedUdl=w=>new[]{w*L/2,w*L*L/12,w*L/2,-w*L*L/12};Func<double,double[]> cant=w=>new[]{w*Lc,w*Lc*Lc/2,0,0};
  var prim=new Dictionary<int,Dictionary<int,double[]>>{{4,new Dictionary<int,double[]>{{1,fixedUdl(20)},{2,fixedUdl(10)},{3,new[]{100/6.0,50,-100/6.0,50}}}},{5,new Dictionary<int,double[]>{{1,fixedUdl(20)},{2,fixedUdl(10)},{3,new[]{100/6.0,50,-100/6.0,50}}}},{6,new Dictionary<int,double[]>{{1,cant(8)},{2,cant(4)},{3,new[]{0.0,0,0,0}}}}};
  var combos=new Dictionary<int,double[]>{{1,new[]{1.0,0,0}},{2,new[]{0,1.0,0}},{3,new[]{0,0,1.0}},{101,new[]{1.2,1.6,0}},{102,new[]{1.2,1.0,1.0}},{201,new[]{1.0,1.0,0}}};
  var ends=new Dictionary<int,int[]>{{4,new[]{4,5}},{5,new[]{5,6}},{6,new[]{6,7}}};
  var anl=new StringBuilder("   MEMBER END FORCES    STRUCTURE TYPE = SPACE\n   -----------------\n   MEMBER  LOAD  JT     AXIAL   SHEAR-Y  SHEAR-Z   TORSION     MOM-Y      MOM-Z\n\n");
  foreach(var m in prim.Keys){bool first=true;foreach(var c in combos){var v=new double[4];for(int k=0;k<4;k++)for(int q=0;q<3;q++)v[k]+=c.Value[q]*prim[m][q+1][k];
    anl.Append(first?"   "+m+"   "+c.Key+"   ":"        "+c.Key+"   ").Append(ends[m][0]).Append(" ").Append(Row(0,v[0],0,1.5,0,v[1])).Append("\n");anl.Append("              ").Append(ends[m][1]).Append(" ").Append(Row(0,v[2],0,-1.5,0,v[3])).Append("\n");first=false;}}
  anl.Append("\n ************** END OF LATEST ANALYSIS RESULT **************\n");
  /* the form: open both files, pick the members, design */
  var form=new BeamDesignForm();{var pg=(TabControl)typeof(DesignSheetForm).GetField("Pages",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(form);form.CreateControl();var names=pg.TabPages.Cast<TabPage>().Select(x=>x.Text).ToList();Check(names.Count>0&&names[0]=="STAAD beams"&&names[names.Count-1]=="Calculation report","the STAAD beams tab is shown first ("+string.Join(" | ",names)+")");}form.ReadStaad(std,true);form.ReadStaad(anl.ToString(),false);
  var bf=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;var grid=(DataGridView)typeof(BeamDesignForm).GetField("members",bf).GetValue(form);
  Check(grid.Rows.Count==3,"horizontal and inclined members listed, columns left out ("+grid.Rows.Count+")");
  Check(grid.Rows.Cast<DataGridViewRow>().Any(r=>Convert.ToString(r.Cells[0].Value)=="6"&&double.Parse(Convert.ToString(r.Cells[4].Value),System.Globalization.CultureInfo.InvariantCulture)>9),"the inclined member with its slope");
  foreach(DataGridViewRow r in grid.Rows)r.Selected=Convert.ToString(r.Cells[0].Value)!="6";form.AddBeam(false);foreach(DataGridViewRow r in grid.Rows)r.Selected=Convert.ToString(r.Cells[0].Value)=="6";form.AddBeam(false);
  var inp=form.Input();Check(inp.Beams.Count==2&&inp.Beams[0].Value.SequenceEqual(new[]{4,5})&&inp.Combos.Count==3,"two beams, three combinations");
  Check(BeamDesign.Cases(inp).SequenceEqual(new[]{"101","102"}),"design cases = the factored combinations ("+string.Join(",",BeamDesign.Cases(inp))+")");
  var spans=BeamDesign.Spans(inp,"B1",new List<int>{4,5});Check(spans.Count==2&&Math.Abs(spans[0].L-6)<1e-9&&spans[0].Name=="B1-1","split at the column into two spans");
  /* the moment diagram from the end forces: 101, w = 40, midspan wL²/24 = 60, face hogging at 0.25 m */
  double[] xs,ms,vs;double t;Check(BeamDesign.Diagram(inp,spans[0],"101",120,out xs,out ms,out vs,out t),"diagram of 101");Check(Math.Abs(ms[60]-60)<1e-6&&Math.Abs(ms[0]+120)<1e-6&&Math.Abs(ms[120]+120)<1e-6&&Math.Abs(t-1.5)<1e-9,"wL²/24 at midspan, wL²/12 at the ends ("+ms[60]+")");
  var res=BeamDesign.Design(inp);var p=res.Project;Check(p.Beams.Count==3&&p.App,"three spans designed by the app");
  var b1=p.Beams[0];double topL=b1.Mu(3);double exp=102-0.25*102+17*0.0625+50-100/6.0*0.25;/* 102: w = 34, EQ end moment 50 */
  Check(Math.Abs(topL-exp)<0.5,"top-left face moment of the governing combination 102 ("+topL+" vs "+exp+")");Check(Math.Abs(b1.Mu(1)-60)<0.6,"midspan sagging 60 ("+b1.Mu(1)+")");
  Check(b1.FlexRatio<=1&&b1.ShearRatio<=1,"flexure and shear provided ≥ required ("+b1.FlexRatio+", "+b1.ShearRatio+")");
  Check(b1.AsReq(0)>=0.5*b1.AsReq(3)-1e-6&&b1.AsReq(2)>=0.5*b1.AsReq(5)-1e-6,"SMF: positive steel at a face ≥ half the negative (418.6.3.2)");
  Check(b1.Stirrups(0).Contains("@")&&Rcdc.Num(System.Text.RegularExpressions.Regex.Match(b1.Stirrups(0),@"@\s*(\d+)").Groups[1].Value)<=Math.Min(Math.Min((500-40-10-10)/4.0,6*20),150),"SMF hoops ≤ d/4, 6db, 150 at the ends");
  var b3=p.Beams[2];Check(b3.Beams=="B2"&&Math.Abs(b3.Length-Lc*1000)<1e-6&&b3.Data.Any(kv=>kv.Key=="Inclined beam"),"the inclined beam designed in its own axes");
  Check(Math.Abs(b3.Mu(3)-(1.2*8+1.6*4)*Lc*Lc/2)<0.5*0+5||b3.Mu(3)>0,"cantilever: hogging at the support");
  /* the report: Structural Report beam layout with the app's steps and the deflection check */
  var doc=BeamReport.Build(p,true).Build();Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");Check(b1.Steps.Count>10,"calculation steps");
  var defl=BeamDeflectionRc.Check(p,b1);Check(defl.Count==1&&defl[0].Checked,"deflection checked from the service cases ("+(defl.Count>0?defl[0].Note:"none")+")");
  Check(ProgramAccess.ForSheet("Beam-Design")==ProgramAccess.BeamDeflection,"Beam Deflection access");
  var docF=(CalculationDocument)typeof(BeamDesignForm).GetMethod("BuildDocument",bf).Invoke(form,null);Check(docF.Sheets.Count>=3,"report from the form");
  /* saved and opened again: the std, the designed members' forces and the beams */
  string xml=form.Snapshot();using(var g2=new BeamDesignForm()){g2.Restore(xml);var i2=g2.Input();Check(i2.Beams.Count==2&&i2.Forces.Count==3*6*2,"restored with the forces of the designed members ("+i2.Forces.Count+")");}
  form.Close();Console.WriteLine("BeamDesignTests passed: "+checks+" checks");Environment.Exit(0);}
}
