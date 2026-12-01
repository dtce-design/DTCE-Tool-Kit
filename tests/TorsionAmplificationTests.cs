using System;using System.Linq;using System.Text;using BeamScheduleFormatter;
class TorsionAmplificationTests{static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 [STAThread]static void Main(){
 /* 2 bays x 1 bay, 2 storeys; joints 1-6 base, 7-12 level 1, 13-18 level 2 (Y up); EQ+X: edge Z=0 moves 10/20, edge Z=5 moves 14/28 */
 var std=new StringBuilder("UNIT METER KN\nJOINT COORDINATES\n");int n=1;foreach(var y in new[]{0.0,3.5,7.0})foreach(var z in new[]{0.0,5.0})foreach(var x in new[]{0.0,6.0,12.0})std.AppendLine(n++ +" "+x+" "+y+" "+z+";");
 std.AppendLine("MEMBER INCIDENCES");int m=1;for(int k=1;k<=12;k++)std.AppendLine(m++ +" "+k+" "+(k+6)+";");std.AppendLine("LOAD 1 LOADTYPE SEISMIC-H TITLE EQ+X+E\nUBC LOAD X 1 ACC 0.05\nLOAD 5 LOADTYPE SEISMIC-H TITLE EQ+Z+E\nUBC LOAD Z 1\nFINISH");
 var model=RedundancyFactor.ReadModel(std.ToString());var t=new StringBuilder();
 for(int j=7;j<=18;j++){var jt=model.Joints[j];bool lvl2=jt.Y>5;double dx=(jt.Z>1?14:10)*(lvl2?2:1);double dz=(jt.X>7?6:jt.X>1?5:4)*(lvl2?2:1);t.AppendLine(j+"\t1 EQ+X+E\t"+dx+"\t0\t0\t"+dx+"\t0\t0\t0");t.AppendLine("\t5 EQ+Z+E\t0\t0\t"+dz+"\t"+dz+"\t0\t0\t0");}
 var d=TorsionAmplification.ReadDisplacements(t.ToString());var rx=TorsionAmplification.Compute(model,d,1,"1","X");var rz=TorsionAmplification.Compute(model,d,5,"5","Z");
 /* X: d1=10, d2=14, dmax=14, davg=12, ratio 1.1667 -> (14/14.4)^2 <1 -> Ax 1.0 ; Z: edges X=0 (4) and X=12 (6): dmax 6 davg 5 ratio 1.2 -> 1.0 */
 Check(Math.Abs(rx.Ax-1)<1e-9&&Math.Abs(rx.Levels[0].Ratio-14/12.0)<1e-9&&Math.Abs(rz.Levels[0].Ratio-1.2)<1e-9,"edges and ratios; Ax not below 1.0");
 var t2=new StringBuilder();for(int j=7;j<=18;j++){var jt=model.Joints[j];double dx=(jt.Z>1?30:10);t2.AppendLine(j+"\t1 EQ+X+E\t"+dx+"\t0\t0\t0\t0\t0\t0");}
 var r2=TorsionAmplification.Compute(model,TorsionAmplification.ReadDisplacements(t2.ToString()),1,"1","X");Check(Math.Abs(r2.Ax-Math.Pow(30/24.0,2))<1e-9&&r2.Governing.Contains("torsionally irregular"),"Ax = (dmax / 1.2 davg)^2");
 var anl="JOINT DISPLACEMENT (CM   RADIANS)\n   7    1   1.0000   0.0000   0.0000   0.0000   0.0000   0.0000\n        5   0.0000   0.0000   1.0000   0.0000   0.0000   0.0000\nMEMBER END FORCES\n 1 1 1 1 2 3 4 5 6\n   2 7 1 2 3 4 5 6";
 var d3=TorsionAmplification.ReadDisplacements(anl);Check(d3.Count==2&&d3["7|5"][2]==1,"the .ANL displacement block only (member end forces skipped)");
 var big=new StringBuilder();for(int j=7;j<=18;j++)big.AppendLine(j+"\t1 EQ+X+E\t"+(model.Joints[j].Z>1?50:0)+"\t0\t0\t0\t0\t0\t0");Check(TorsionAmplification.Compute(model,TorsionAmplification.ReadDisplacements(big.ToString()),1,"1","X").Ax-Math.Pow(2/1.2,2)<1e-9,"one edge still: dmax / davg = 2, Ax = (2 / 1.2)^2 = 2.78 (limit 3.0)");
 /* storey levels only (not every joint height), joints within 20 mm one level, signed edge displacements, canopy tips not edges:
    columns split at 1.75 m (joints 19 / 20), a column top modelled at 7.01 m (joint 18), a cantilever canopy tip (joint 21, z = -3) */
 {var s2=new StringBuilder("UNIT METER KN\nJOINT COORDINATES\n");int q=1;foreach(var y in new[]{0.0,3.5,7.0})foreach(var z in new[]{0.0,5.0})foreach(var x in new[]{0.0,6.0,12.0}){double yy=q==18?7.01:y;s2.AppendLine(q++ +" "+x+" "+yy+" "+z+";");}
  s2.AppendLine("19 0 1.75 0;20 0 1.75 5;21 6 7 -3;\nMEMBER INCIDENCES\n1 1 19;2 19 7;3 2 8;4 3 9;5 4 20;6 20 10;7 5 11;8 6 12;9 7 13;10 8 14;11 9 15;12 10 16;13 11 17;14 12 18;");
  s2.AppendLine("15 7 8;16 8 9;17 10 11;18 11 12;19 7 10;20 8 11;21 9 12;22 13 14;23 14 15;24 16 17;25 17 18;26 13 16;27 14 17;28 15 18;29 14 21;\nLOAD 1 LOADTYPE SEISMIC-H TITLE EQ+X\nUBC LOAD X 1\nFINISH");
  var m2=RedundancyFactor.ReadModel(s2.ToString());var t3=new StringBuilder();
  foreach(var jt in m2.Joints.Values){if(jt.Y<0.1)continue;double v;if(jt.No==19)v=0;else if(jt.No==20)v=50;else if(jt.No==21)v=100;else{bool up=jt.Y>5;v=jt.Z>1?(up?20:10):(up?-4:-2);}t3.AppendLine(jt.No+"\t1 EQ+X\t"+v+"\t0\t0\t0\t0\t0\t0");}
  var r3=TorsionAmplification.Compute(m2,TorsionAmplification.ReadDisplacements(t3.ToString()),1,"1","X");
  Check(r3.Levels.Count==2&&Math.Abs(r3.Levels[0].Level-3.5)<1e-9&&Math.Abs(r3.Levels[1].Level-7)<1e-9,"storey levels 3.5 / 7 only (no level at 1.75 or 7.01): "+string.Join(", ",r3.Levels.Select(l=>l.Level)));
  Check(r3.Levels[1].Joints==6,"the 7.01 m column top is on the 7 m level, the canopy tip is no edge joint: "+r3.Levels[1].Joints);
  /* edges -2 and +10 move opposite ways: dmax 10, davg |(-2 + 10) / 2| = 4, ratio 2.5 (absolute values gave 10 / 6 = 1.67) */
  Check(r3.Levels[0].D1==-2&&r3.Levels[0].D2==10&&Math.Abs(r3.Levels[0].DAvg-4)<1e-9&&Math.Abs(r3.Levels[0].Ratio-2.5)<1e-9&&Math.Abs(r3.Ax-3)<1e-9,"signed davg: "+r3.Levels[0].Ratio);
  var td=StructuralIrregularity.TorsionDrifts(r3);Check(td.Count==2&&Math.Abs(td[1][1]+2)<1e-9&&Math.Abs(td[1][2]-10)<1e-9&&Math.Abs(td[1][5]-2.5)<1e-9,"signed storey drifts of the same plan lines: "+string.Join(" | ",td.Select(x=>x[1]+"/"+x[2])));}
 /* review: pure torsion - edges -10 / +10 (and -20 / +20): davg = 0, ratio infinite, Ax = 3.0, torsionally irregular; the level is kept */
 {var tp=new StringBuilder();for(int j=7;j<=18;j++){var jt=model.Joints[j];double v=(jt.Z>1?10:-10)*(jt.Y>5?2:1);tp.AppendLine(j+"\t1 EQ+X+E\t"+v+"\t0\t0\t0\t0\t0\t0");}
  var rp=TorsionAmplification.Compute(model,TorsionAmplification.ReadDisplacements(tp.ToString()),1,"1","X");
  Check(rp.Levels.Count==2&&rp.Levels.All(l=>double.IsPositiveInfinity(l.Ratio)&&l.Ax==3.0)&&rp.Ax==3.0&&rp.Governing.Contains("pure torsion")&&rp.Governing.Contains("torsionally irregular")&&rp.Notes.Any(x=>x.Contains("pure torsion")),"pure torsion: "+rp.Governing);
  var tdp=StructuralIrregularity.TorsionDrifts(rp);Check(tdp.Count==2&&tdp.All(x=>double.IsPositiveInfinity(x[5])),"pure torsion storey drifts: infinite ratio");}
 Console.WriteLine("TorsionAmplificationTests passed: "+checks+" checks");}}
