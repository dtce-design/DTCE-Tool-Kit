using System;using System.Collections.Generic;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* NSCP 2015 Table 208-9 / 208-10 checks from the STAAD data */
class StructuralIrregularityTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 [STAThread]static void Main(){
  var std=new StringBuilder("UNIT METER KN\nJOINT COORDINATES\n");int n=1;foreach(var y in new[]{0.0,3.5,7.0,10.5})foreach(var z in new[]{0.0,5.0})foreach(var x in new[]{0.0,6.0,12.0})std.AppendLine(n++ +" "+x+" "+y+" "+z+";");
  std.AppendLine("MEMBER INCIDENCES");int m=1;for(int q=1;q<=18;q++)std.AppendLine(m++ +" "+q+" "+(q+6)+";");foreach(var lvl in new[]{6,12,18})foreach(var row in new[]{0,3}){std.AppendLine(m++ +" "+(lvl+row+1)+" "+(lvl+row+2)+";");std.AppendLine(m++ +" "+(lvl+row+2)+" "+(lvl+row+3)+";");}
  var model=RedundancyFactor.ReadModel(std.ToString());
  /* storey shears 140 / 98 / 56 kN (columns 20 / 14 / 8, interior 1.5x); drifts 10 / 3 / 2 mm: storey 1 soft (k1 = 14 vs k2 = 32.7) */
  var f=new StringBuilder();for(int c=1;c<=18;c++){int st=(c-1)/6;double v=(st==0?20:st==1?14:8)*(((c-1)%3==1)?1.5:1);f.AppendLine(c+" 1 "+c+" 100 "+v+" 0 0 0 0");f.AppendLine("  "+(c+6)+" -100 "+(-v)+" 0 0 0 0");}
  var forces=RedundancyFactor.ReadForces(f.ToString());var d=new StringBuilder();foreach(var j in model.Joints.Values.Where(j=>j.Y>0)){double lv=j.Y==3.5?10:j.Y==7?13:15;d.AppendLine(j.No+"\t1 EQ+X\t"+lv+"\t0\t0\t0\t0\t0\t0");}
  var disp=TorsionAmplification.ReadDisplacements(d.ToString());var k=StructuralIrregularity.Stiffness(model,forces,disp,1,"X");
  Check(k.Count==3&&Math.Abs(k[0][2]-140)<1e-6&&Math.Abs(k[0][3]-10)<1e-9&&Math.Abs(k[1][3]-3)<1e-9,"storey shear and drift: "+string.Join(" | ",k.Select(x=>x[2]+"/"+x[3])));
  var eq=new List<StaadPrimary>{new StaadPrimary{No=1,Title="EQ+X",Kind="E",Axis="X",Sign=1}};
  /* owner's model (28 November 2026, "bakit fail sa soft storey sa computation pero pasado sa staad"): pedestals below the ground beams and a column
     split by a wall mesh (a joint at mid-storey) give the same three storeys; equal stiffness 20 / 20 / 20 is regular */
  {var s2=new StringBuilder("UNIT METER KN\nJOINT COORDINATES\n1 0 -1.5 0;2 6 -1.5 0;3 0 0 0;4 6 0 0;5 0 3.5 0;6 6 3.5 0;7 0 7 0;8 6 7 0;9 0 10.5 0;10 6 10.5 0;11 0 1.75 0;12 0 0.875 0;\nMEMBER INCIDENCES\n");
   s2.Append("1 1 3;2 2 4;3 3 12;4 12 11;5 11 5;6 4 6;7 5 7;8 6 8;9 7 9;10 8 10;11 3 4;12 5 6;13 7 8;14 9 10;\n");var m2=RedundancyFactor.ReadModel(s2.ToString());
   var f2=new StringBuilder();foreach(var c in new[]{new[]{1,1,3,30},new[]{2,2,4,30},new[]{3,3,12,30},new[]{4,12,11,30},new[]{5,11,5,30},new[]{6,4,6,30},new[]{7,5,7,20},new[]{8,6,8,20},new[]{9,7,9,10},new[]{10,8,10,10}}){f2.AppendLine(c[0]+" 1 "+c[1]+" 100 "+c[3]+" 0 0 0 0");f2.AppendLine("  "+c[2]+" -100 "+(-c[3])+" 0 0 0 0");}
   var d2=new StringBuilder();foreach(var j in new[]{new[]{5.0,3.0},new[]{6.0,3.0},new[]{7.0,5.0},new[]{8.0,5.0},new[]{9.0,6.0},new[]{10.0,6.0},new[]{3.0,0.0},new[]{4.0,0.0}})d2.AppendLine((int)j[0]+"\t1 EQ+X\t"+j[1]+"\t0\t0\t0\t0\t0\t0");
   var k2=StructuralIrregularity.Stiffness(m2,RedundancyFactor.ReadForces(f2.ToString()),TorsionAmplification.ReadDisplacements(d2.ToString()),1,"X");
   /* with FLOOR DIAPHRAGM the diaphragm heights are the storeys (owner: "may defined diaphragm naman ako") */
   {var m3=RedundancyFactor.ReadModel(s2.ToString()+"FLOOR DIAPHRAGM\nDIA 1 TYPE RIG HEI 3.5\nDIA 2 TYPE RIG HEI 7\nDIA 3 TYPE RIG HEI 10.5\nBASE 0\nCHECK SOFT STORY ASCE7\n");
    var k3=StructuralIrregularity.Stiffness(m3,RedundancyFactor.ReadForces(f2.ToString()),TorsionAmplification.ReadDisplacements(d2.ToString()),1,"X");
    Check(m3.Diaphragms.Count==3&&m3.DiaphragmBase==0&&k3.Count==3&&k3.All(x=>Math.Abs(x[4]-20)<1e-6),"FLOOR DIAPHRAGM heights read and used as the storeys: "+m3.Diaphragms.Count+" / "+k3.Count);}
   Check(k2.Count==3&&Math.Abs(k2[0][2]-60)<1e-6&&Math.Abs(k2[0][4]-20)<1e-6&&Math.Abs(k2[1][4]-20)<1e-6&&Math.Abs(k2[2][4]-20)<1e-6,"three storeys from the ground up, the split column cut once: "+string.Join(" | ",k2.Select(x=>x[0]+"-"+x[1]+" V "+x[2]+" k "+x[4])));}
  var rows=StructuralIrregularity.Check(model,forces,disp,eq,null,new IrregularityInput{Weights="3.5;900\n7;880\n10.5;400"});
  Check(rows.Count==10,"5 vertical + 5 plan rows");
  /* recommendations (owner: "ano recommendation if may irregularities") */Check(rows[0].Recommend.Contains("soft storey")&&rows[0].Recommend.Contains("dynamic")&&rows.Where(r=>!r.Result.StartsWith("Irregular")).All(r=>r.Recommend==""),"a recommendation for each irregularity found, none for the regular ones");
  /* Table 208-10 type 1 uses storey drifts at the two ends: displacements 10 / 10 then 16 / 12 (16 / 14 = 1.14) but drifts 6 / 2 (6 / 4 = 1.5) */
  {var axr=new AxResult{Case="1 EQ+X",Axis="X"};axr.Levels.Add(new AxLevel{Level=3.5,D1=10,D2=10});axr.Levels.Add(new AxLevel{Level=7,D1=16,D2=12});var td=StructuralIrregularity.TorsionDrifts(axr);
   var rt=StructuralIrregularity.Check(model,forces,disp,eq,new List<AxResult>{axr},new IrregularityInput()).First(r=>r.Type.StartsWith("1 Torsional"));
   Check(td.Count==2&&Math.Abs(td[1][5]-1.5)<1e-9&&rt.Result=="Irregular"&&rt.Recommend.Contains("Ax"),"torsional irregularity from the storey drifts at the two ends: "+rt.Value);}Check(rows[0].Result.StartsWith("Irregular")&&rows[0].Result.Contains("0 m"),"soft storey at the ground storey: "+rows[0].Value);
  Check(rows[1].Result=="Regular","a lighter roof is excepted (880 vs 400)");Check(rows[2].Result=="Regular","same plan every storey");Check(rows[9].Result=="Regular","beams along X / Z");
  var heavy=StructuralIrregularity.Check(model,null,null,eq,null,new IrregularityInput{Weights="3.5;500\n7;900\n10.5;400"});Check(heavy[1].Result.StartsWith("Irregular"),"900 > 150 % of 500");
  /* a setback: the top storey half as wide; a skewed beam */
  var ms=RedundancyFactor.ReadModel(std.ToString().Replace("MEMBER INCIDENCES","99 3 3.5 2.5;\nMEMBER INCIDENCES")+"99 8 99;\n");
  /* Table 208-10 type 5 counts lateral elements only: a skewed beam to a joint without a column is none; a skewed frame line (column to column) is */
  Check(StructuralIrregularity.NonParallel(ms)==0,"a skewed secondary beam is no nonparallel system");
  {var mk=RedundancyFactor.ReadModel(std.ToString().Replace("MEMBER INCIDENCES","99 9 0 9;100 9 3.5 9;\nMEMBER INCIDENCES")+"99 99 100;100 12 100;\n");Check(StructuralIrregularity.NonParallel(mk)==1,"a skewed frame line between two columns: "+StructuralIrregularity.NonParallel(mk));
   /* the whole building turned 30 degrees against the global axes: still parallel to its own major axes */
   var mr=RedundancyFactor.ReadModel(std.ToString());double c30=Math.Cos(Math.PI/6),s30=Math.Sin(Math.PI/6);foreach(var j in mr.Joints.Values){double x=j.X,z=j.Z;j.X=x*c30-z*s30;j.Z=x*s30+z*c30;}
   List<string> off;double axis;Check(StructuralIrregularity.NonParallel(mr,out off,out axis)==0&&Math.Abs(axis-30)<0.01,"a rotated building is not nonparallel: axis "+axis+", "+off.Count);}
  /* storey drift when the floor below has no displacements: skipped with a note, never the full displacement */
  {var dPart=new StringBuilder();foreach(var j in model.Joints.Values.Where(j=>j.Y>5)){double lv=j.Y==7?13:15;dPart.AppendLine(j.No+"\t1 EQ+X\t"+lv+"\t0\t0\t0\t0\t0\t0");}List<string> notes;
   var kp=StructuralIrregularity.Stiffness(model,forces,TorsionAmplification.ReadDisplacements(dPart.ToString()),1,"X",out notes);
   Check(kp.Count==1&&Math.Abs(kp[0][3]-2)<1e-9&&notes.Count==2,"storeys without the floor below skipped: "+kp.Count+" / "+notes.Count);
   /* only the shear along the load direction: a large local z shear does not count for EQ X */
   var fz=new StringBuilder();for(int c=1;c<=18;c++){int st=(c-1)/6;double v=(st==0?20:st==1?14:8)*(((c-1)%3==1)?1.5:1);fz.AppendLine(c+" 1 "+c+" 100 "+v+" 500 0 0 0");fz.AppendLine("  "+(c+6)+" -100 "+(-v)+" -500 0 0 0");}
   var kz=StructuralIrregularity.Stiffness(model,RedundancyFactor.ReadForces(fz.ToString()),disp,1,"X");Check(Math.Abs(kz[0][2]-140)<1e-6,"storey shear along X only: "+kz[0][2]);}
  /* review: an X-brace split at the crossing joint counts in the storey shear (soft storey); a stair flight to a mid landing does not */
  {var xs=RedundancyFactor.ReadModel(std.ToString().Replace("MEMBER INCIDENCES","25 3 1.75 0;26 8 1.75 5;\nMEMBER INCIDENCES")+"31 1 25;32 25 8;33 2 25;34 25 7;35 5 26;36 26 11;\n");/* flight 35 to the landing joint 26, flight 36 turning back */
   var fx=new StringBuilder(f.ToString());foreach(var b0 in new[]{new[]{31,1,25},new[]{32,25,8},new[]{33,2,25},new[]{34,25,7},new[]{35,5,26}}){double ax=b0[0]==35?100:50;fx.AppendLine(b0[0]+" 1 "+b0[1]+" "+ax+" 0 0 0 0 0");fx.AppendLine("  "+b0[2]+" "+(-ax)+" 0 0 0 0 0");}
   var kx=StructuralIrregularity.Stiffness(xs,RedundancyFactor.ReadForces(fx.ToString()),disp,1,"X");double hx=50*3/Math.Sqrt(9+1.75*1.75);
   Check(kx.Count==3&&Math.Abs(kx[0][2]-(140+2*hx))<1e-6&&Math.Abs(kx[1][2]-98)<1e-6,"X-brace halves in the storey 1 shear, the stair flight not: "+string.Join(" | ",kx.Select(x=>x[2])));
   var bs=StructuralIrregularity.Braces(xs,StructuralIrregularity.MergedLevels(xs),0.05);Check(bs.SetEquals(new[]{31,32,33,34}),"brace chains: "+string.Join(",",bs));}
  /* review: pure torsion - the ends drift opposite ways by the same amount: infinite ratio, torsionally irregular (not skipped) */
  {var axp=new AxResult{Case="1 EQ+X",Axis="X"};axp.Levels.Add(new AxLevel{Level=3.5,D1=-5,D2=5});var tp=StructuralIrregularity.TorsionDrifts(axp);
   var rp=StructuralIrregularity.Check(model,forces,disp,eq,new List<AxResult>{axp},new IrregularityInput()).First(r=>r.Type.StartsWith("1 Torsional"));
   Check(tp.Count==1&&double.IsPositiveInfinity(tp[0][5])&&rp.Result==StructuralIrregularity.Irregular&&rp.Value.Contains("pure torsion")&&rp.Rows.Any(x=>x[6].Contains("pure torsion")),"pure torsion is torsionally irregular: "+rp.Value);}
  /* diaphragm openings against the floor of the same level: level 3.5 m is 24 x 5 = 120 m², level 7 m 12 x 5 = 60 m² */
  {var pts=new Dictionary<string,int>();var sd=new StringBuilder("UNIT METER KN\nJOINT COORDINATES\n");var mem=new StringBuilder("MEMBER INCIDENCES\n");int no=1,mn=1;
   Func<double,double,double,int> J=(x,y,z)=>{string key=x+","+y+","+z;int v;if(!pts.TryGetValue(key,out v)){v=no++;pts[key]=v;sd.AppendLine(v+" "+x+" "+y+" "+z+";");}return v;};
   Action<int,int> M=(a,b)=>mem.AppendLine(mn++ +" "+a+" "+b+";");var open=new List<int>();
   foreach(var lv in new[]{new{y=3.5,xs=new[]{0.0,8,12,18,24}},new{y=7.0,xs=new[]{0.0,8,12}}}){foreach(var x in lv.xs)foreach(var z in new[]{0.0,5}){M(J(x,lv.y-3.5,z),J(x,lv.y,z));}
    for(int i=0;i+1<lv.xs.Length;i++)foreach(var z in new[]{0.0,5}){if(lv.y==7&&i==0)open.Add(mn);M(J(lv.xs[i],lv.y,z),J(lv.xs[i+1],lv.y,z));}
    foreach(var x in lv.xs){if(lv.y==7&&x<=8)open.Add(mn);M(J(x,lv.y,0),J(x,lv.y,5));}}
   string body=sd.ToString()+mem.ToString();var dm=RedundancyFactor.ReadModel(body);var da=StructuralIrregularity.DiaphragmAreas(dm);
   Check(da.Count==2&&Math.Abs(da[0][1]-120)<1e-6&&Math.Abs(da[1][1]-60)<1e-6&&da.All(q=>q[2]==0),"gross area per level: "+string.Join(" | ",da.Select(q=>q[0]+": "+q[1]+" / "+q[2])));
   Check(StructuralIrregularity.DiscontinuedColumns(dm).Count==0,"upper columns stand on columns");
   var typed=StructuralIrregularity.Check(dm,null,null,eq,null,new IrregularityInput{Opening=35}).First(r=>r.Type.StartsWith("3 Diaphragm"));
   Check(typed.Result==StructuralIrregularity.Irregular&&typed.Value.Contains("58 %"),"35 m² against the 60 m² floor of its level (not the 120 m² floor): "+typed.Value);
   var dg=RedundancyFactor.ReadModel(body+"START GROUP DEFINITION\nMEMBER\n_OPENING "+string.Join(" ",open)+"\nEND GROUP DEFINITION\n");var da2=StructuralIrregularity.DiaphragmAreas(dg);
   var grp=StructuralIrregularity.Check(dg,null,null,eq,null,new IrregularityInput()).First(r=>r.Type.StartsWith("3 Diaphragm"));
   Check(Math.Abs(da2[1][2]-40)<1e-6&&grp.Result==StructuralIrregularity.Irregular&&grp.Value.Contains("67 %"),"the OPEN group panel 8 x 5 = 40 m² of 60 m²: "+grp.Value+" / "+string.Join(" | ",da2.Select(q=>q[0]+": "+q[2])));
   var none=StructuralIrregularity.Check(dm,null,null,eq,null,new IrregularityInput()).First(r=>r.Type.StartsWith("3 Diaphragm"));Check(none.Result==StructuralIrregularity.NotChecked&&none.Value.Contains("effective diaphragm stiffness")&&none.Detail.Contains("Roof plans"),"no openings: the stiffness half is not checked: "+none.Value);
   Check(none.Calcs.Any(c=>c[0]=="Openings"&&c[1].Contains("Roof plans"))&&none.Calcs.Any(c=>c[0]=="Stiffness"&&c[2]=="not checked"),"the report states the roof openings and the unchecked stiffness half");
   var small=StructuralIrregularity.Check(dm,null,null,eq,null,new IrregularityInput{Opening=10}).First(r=>r.Type.StartsWith("3 Diaphragm"));Check(small.Result==StructuralIrregularity.NotChecked&&small.Value.Contains("17 %"),"openings under 50 %: still Not checked (stiffness half): "+small.Value);}
  /* checks the app does not compute show Not checked, not Regular */
  Check(rows[4].Result==StructuralIrregularity.NotChecked&&rows[3].Result==StructuralIrregularity.Regular,"weak storey not checked; in-plane regular when every column continues to the base: "+rows[3].Result+" / "+rows[4].Result);
  var re=StructuralIrregularity.Check(null,null,null,eq,null,new IrregularityInput{ProjX=4,PlanX=20,ProjZ=4,PlanZ=20,Opening=60,FloorArea=100,OutOfPlane=true});
  Check(re[6].Result.StartsWith("Irregular")&&re[7].Result.StartsWith("Irregular")&&re[8].Result.StartsWith("Irregular"),"re-entrant (20 %), diaphragm (60 %), out-of-plane");
  string why;Check(StructuralIrregularity.Suggest(rows,null,out why)=="C","any irregularity: structure C");
  var reg=StructuralIrregularity.Check(null,null,null,eq,null,new IrregularityInput());var axB=new List<AxResult>{new AxResult{Levels=new List<AxLevel>{new AxLevel{Ratio=1.12}}}};var axA=new List<AxResult>{new AxResult{Levels=new List<AxLevel>{new AxLevel{Ratio=1.02}}}};
  Check(StructuralIrregularity.Suggest(reg,axB,out why)=="B"&&StructuralIrregularity.Suggest(reg,axA,out why)=="A"&&StructuralIrregularity.Suggest(reg,null,out why)=="","regular: B when dmax / davg > 1.05, A otherwise, none without displacements");
  Console.WriteLine("StructuralIrregularityTests passed: "+checks+" checks");}
}
