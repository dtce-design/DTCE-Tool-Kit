using System;using System.Collections.Generic;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* Orthogonal effects required? NSCP 2015 208 (orthogonal effects, from UBC 1633.1): made-up 2 x 2 bay frames */
class OrthogonalEffectsTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 /* one storey, 3 x 3 columns (6 m in X, 5 m in Z, 3.5 m high), beams along X and Z at the top; materials / extra lines optional */
 static string Model(bool materials,string extraJoints="",string extraMembers="",string props="MEMBER PROPERTY\n1 TO 9 PRIS YD 0.4 ZD 0.4\n10 TO 21 PRIS YD 0.5 ZD 0.3\n"){
  var s=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");int n=1;foreach(var y in new[]{0.0,3.5})foreach(var z in new[]{0.0,5.0,10.0})foreach(var x in new[]{0.0,6.0,12.0})s.AppendLine(n++ +" "+x+" "+y+" "+z+";");s.Append(extraJoints);
  s.AppendLine("MEMBER INCIDENCES");int m=1;for(int j=1;j<=9;j++)s.AppendLine(m++ +" "+j+" "+(j+9)+";");
  foreach(var row in new[]{10,13,16}){s.AppendLine(m++ +" "+row+" "+(row+1)+";");s.AppendLine(m++ +" "+(row+1)+" "+(row+2)+";");}
  foreach(var col in new[]{10,11,12}){s.AppendLine(m++ +" "+col+" "+(col+3)+";");s.AppendLine(m++ +" "+(col+3)+" "+(col+6)+";");}s.Append(extraMembers);
  s.Append(props);if(materials)s.Append("START CONCRETE DESIGN\nCODE ACI\nFC 28000 ALL\nFYMAIN 415000 ALL\nEND CONCRETE DESIGN\n");s.Append("FINISH\n");return s.ToString();}
 /* EQ end forces: column axial PX in case 1 (EQ+X), PZ in case 2 (EQ+Z); column 5 (the interior one) takes big */
 static Dictionary<string,double[]> Forces(double big,double other){var f=new StringBuilder();for(int c=1;c<=9;c++){double p=c==5?big:other;
   f.AppendLine(c+" 1 "+c+" "+p+" 10 0 0 0 0");f.AppendLine("  "+(c+9)+" "+(-p)+" -10 0 0 0 0");f.AppendLine(c+" 2 "+c+" "+(p*0.5)+" 0 10 0 0 0");f.AppendLine("  "+(c+9)+" "+(-p*0.5)+" 0 -10 0 0 0");}
  return RedundancyFactor.ReadForces(f.ToString());}
 [STAThread]static void Main(){
  var eq=new List<StaadPrimary>{new StaadPrimary{No=1,Title="EQ+X",Kind="E",Axis="X",Sign=1},new StaadPrimary{No=2,Title="EQ+Z",Kind="E",Axis="Z",Sign=1}};
  /* material strengths from the STAAD input: kN/m² and N/mm² */
  double fc,fy;OrthogonalEffects.ReadMaterials(Model(true),out fc,out fy);Check(Math.Abs(fc-28)<1e-9&&Math.Abs(fy-415)<1e-9,"FC / FYMAIN in kN/m²: "+fc+" / "+fy);
  OrthogonalEffects.ReadMaterials("UNIT MMS NEWTON\nDEFINE MATERIAL START\nISOTROPIC CONCRETE\nE 21700\nSTRENGTH FCU 27.6\nEND DEFINE MATERIAL\n",out fc,out fy);Check(Math.Abs(fc-27.6)<1e-9&&double.IsNaN(fy),"FCU in N/mm²: "+fc);
  string unit;Check(OrthogonalEffects.ForceUnit("  ALL UNITS ARE -- KN  METE\n",Model(true),out unit)==1&&Math.Abs(OrthogonalEffects.ForceUnit("ALL UNITS ARE -- NEWT MMS","",out unit)-0.001)<1e-12,"force units of the end forces");
  /* Po of a 400 x 400 column, f'c 28, fy 415, ρg 0.01: Ag 160 000, Ast 1 600, Po = (0.85 x 28 x 158 400 + 415 x 1 600) / 1000 = 4 433.92 kN */
  var model=RedundancyFactor.ReadModel(Model(true));
  var req=OrthogonalEffects.Check(model,new[]{Model(true)},Forces(1000,300),eq,0,0,0.01,1);var g=req.Governing;
  Check(req.Columns.Count==9&&req.Columns.All(c=>c.TwoSystems),"every column of the 2 x 2 bay frame is in the X and the Z frames: "+string.Join(",",req.Columns.Select(c=>c.Member+" "+c.Systems)));
  Check(g!=null&&g.Member==5&&Math.Abs(g.Ag-160000)<1e-6&&Math.Abs(g.Po-4433.92)<1e-6&&Math.Abs(g.PX-1000)<1e-9&&Math.Abs(g.PZ-500)<1e-9,"governing column 5: Po "+(g==null?0:g.Po)+", P "+(g==null?0:g.PX));
  Check(req.Result==OrthogonalEffects.Required&&Math.Abs(g.Ratio-1000/4433.92)<1e-9&&req.Suggest.Contains("accidental torsion")&&req.Suggest.Contains("set C"),"1000 / 4433.9 = 0.226 ≥ 0.20: required - "+req.Value);
  Check(req.Calcs.Any(c=>c[1].StartsWith("Po = 0.85 f'c")&&c[2].StartsWith("4,433.9"))&&req.Calcs.Any(c=>c[1].StartsWith("P_EQ / Po")&&c[2].EndsWith("≥ 0.20")),"calculation lines of the governing column");
  var not=OrthogonalEffects.Check(model,new[]{Model(true)},Forces(800,300),eq,0,0,0.01,1);
  Check(not.Result==OrthogonalEffects.NotRequired&&not.Governing.Member==5&&not.Governing.Ratio<0.2&&not.Suggest.Contains("seismic load cases B")&&not.Columns.All(c=>c.Result.StartsWith("Exempt")),"800 / 4433.9 = 0.180 < 0.20 for every column: not required - "+not.Value);
  /* forces in N with the .ANL unit (the caller passes kN per unit): 1 000 000 N = 1000 kN, required again */
  var inN=OrthogonalEffects.Check(model,new[]{Model(true)},Forces(1000000,300000),eq,0,0,0.01,0.001);Check(inN.Result==OrthogonalEffects.Required,"end forces in N converted to kN");
  /* a skewed beam: nonparallel systems, required whatever the forces */
  var skew=RedundancyFactor.ReadModel(Model(true,"19 3 3.5 13;\n20 3 0 13;\n","22 18 19;\n23 20 19;\n"));var ns=OrthogonalEffects.Check(skew,new[]{Model(true)},null,eq,0,0,0.01,1);
  Check(ns.NonParallel==1&&ns.Result==OrthogonalEffects.Required&&ns.Value.Contains("type 5"),"nonparallel system (Table 208-10 type 5): required - "+ns.Value);
  /* no f'c / fy: not checked until they are typed; typed values then check it */
  var noMat=OrthogonalEffects.Check(model,new[]{Model(false)},Forces(1000,300),eq,0,0,0.01,1);Check(noMat.Result==OrthogonalEffects.NotChecked&&noMat.Why.Contains("f'c"),"no f'c / fy: not checked - "+noMat.Value);
  var typed=OrthogonalEffects.Check(model,new[]{Model(false)},Forces(1000,300),eq,28,415,0.01,1);Check(typed.Result==OrthogonalEffects.Required&&typed.FcFrom=="typed","typed f'c / fy");
  /* no end forces: not checked */
  var noF=OrthogonalEffects.Check(model,new[]{Model(true)},null,eq,0,0,0.01,1);Check(noF.Result==OrthogonalEffects.NotChecked&&noF.Why.Contains("end forces"),"no EQ end forces: not checked - "+noF.Value);
  /* a plane frame in X only (beams along Z removed): no column is in two systems - not required without forces */
  var plane=Model(true);plane=plane.Substring(0,plane.IndexOf("16 10 13;"))+plane.Substring(plane.IndexOf("MEMBER PROPERTY"));var pl=OrthogonalEffects.Check(RedundancyFactor.ReadModel(plane),new[]{plane},null,eq,0,0,0.01,1);
  Check(pl.Result==OrthogonalEffects.NotRequired&&pl.Columns.All(c=>!c.TwoSystems),"X frames only: no column in two systems - "+pl.Value);
  /* a circular column (PRIS YD alone): Ag = π d² / 4 */
  var round=Model(true,"","","MEMBER PROPERTY\n1 TO 4 6 TO 9 PRIS YD 0.4 ZD 0.4\n5 PRIS YD 0.5\n10 TO 21 PRIS YD 0.5 ZD 0.3\n");var rc=OrthogonalEffects.Check(RedundancyFactor.ReadModel(round),new[]{round},Forces(1000,300),eq,0,0,0.01,1).Columns.First(c=>c.Member==5);
  Check(rc.Round&&Math.Abs(rc.Ag-Math.PI*500*500/4)<1e-6,"circular column: Ag "+rc.Ag);
  /* pinned beams (owner, 1 December 2026: "icheck yung mga releases for pinned beams"): the Z beams at column 5's top released in MZ - column 5 is
     only in the X frame; MEMBER TRUSS counts the same */
  string rel=Model(true).Replace("FINISH\n","MEMBER RELEASE\n18 END MZ\n19 START MY MZ\nFINISH\n");var pr=OrthogonalEffects.Check(RedundancyFactor.ReadModel(rel),new[]{rel},Forces(1000,300),eq,0,0,0.01,1);var c5=pr.Columns.First(c=>c.Member==5);
  Check(!c5.TwoSystems&&c5.Systems=="X only"&&pr.PinnedBeams==2&&pr.Result==OrthogonalEffects.NotRequired,"pinned Z beams at column 5: X only, not required - "+c5.Systems+" / "+pr.Result+" / "+pr.PinnedBeams);
  Check(OrthogonalEffects.PinnedEnds("MEMBER TRUSS\n18 19\n",RedundancyFactor.ReadModel(Model(true)))[18]==3,"MEMBER TRUSS: both ends pinned");
  Check(!OrthogonalEffects.PinnedEnds("MEMBER RELEASE\n18 END MX\n",RedundancyFactor.ReadModel(Model(true))).ContainsKey(18),"a torsion-only release (MX) is not a pinned beam");
  /* f'c per member from the .std: column 5 has its own (lower) f'c */
  string perM=Model(true).Replace("FC 28000 ALL\n","FC 28000 ALL\nFC 21000 MEMB 5\n");var pm=OrthogonalEffects.Check(RedundancyFactor.ReadModel(perM),new[]{perM},Forces(800,300),eq,0,0,0.01,1).Columns.First(c=>c.Member==5);
  Check(Math.Abs(pm.Fc-21)<1e-9&&Math.Abs(pm.Po-(0.85*21*(160000-1600)+415*1600)/1000)<1e-6,"column 5 uses its own f'c 21 MPa: Po "+pm.Po);
  Console.WriteLine("OrthogonalEffectsTests passed: "+checks+" checks");}
}
