using System;using System.Collections.Generic;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* Redundancy factor (NSCP 2015 208.5.1.1, Eq. 208-20) from a STAAD model and the member end forces of the EQ cases */
class RedundancyFactorTests {
 static StaadModel wm0;
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Main(){
  /* 2 bays along X (0, 6, 12 m) x 1 bay along Z (0, 5 m), 2 storeys of 3.5 m, Y up; joints 1-6 base, 7-12 level 1, 13-18 level 2 */
  var std=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");int n=1;foreach(var y in new[]{0.0,3.5,7.0})foreach(var z in new[]{0.0,5.0})foreach(var x in new[]{0.0,6.0,12.0})std.AppendLine(n++ +" "+x+" "+y+" "+z+";");
  std.AppendLine("MEMBER INCIDENCES");int m=1;
  for(int k=1;k<=12;k++)std.AppendLine(m++ +" "+k+" "+(k+6)+";");/* columns 1-12 */
  foreach(var lvl in new[]{6,12})foreach(var row in new[]{0,3}){std.AppendLine(m++ +" "+(lvl+row+1)+" "+(lvl+row+2)+";");std.AppendLine(m++ +" "+(lvl+row+2)+" "+(lvl+row+3)+";");}/* X beams 13-20 */
  foreach(var lvl in new[]{6,12})for(int c=1;c<=3;c++)std.AppendLine(m++ +" "+(lvl+c)+" "+(lvl+c+3)+";");/* Z beams 21-26 */
  std.AppendLine("DEFINE MATERIAL START\nFINISH");
  var model=RedundancyFactor.ReadModel(std.ToString());Check(model.Joints.Count==18&&model.Members.Count==26,"model read: "+model.Joints.Count+" joints, "+model.Members.Count+" members");
  Check(Math.Abs(RedundancyFactor.BaseArea(model)-60)<1e-6,"A_B = 12 x 5 = 60 m2: "+RedundancyFactor.BaseArea(model));
  /* load 5 EQ+X: exterior columns 10 kN, interior 20 kN in storey 1; 6 / 12 kN in storey 2 (local Fy) - .ANL rows member load joint fx fy fz mx my mz */
  var anl=new StringBuilder();for(int c=1;c<=12;c++){bool interior=(c-1)%3==1;double v=c<=6?(interior?20:10):(interior?12:6);int a=c,b=c+6;anl.AppendLine(c+" 5 "+a+" 100 "+v+" 0 0 0 0");anl.AppendLine("  "+b+" -100 "+(-v)+" 0 0 0 0");}
  var f=RedundancyFactor.ReadForces(anl.ToString());Check(f.Count==24&&f["2|5|2"][1]==20,"end forces read: "+f.Count);
  var r=RedundancyFactor.Compute(model,f,5,"5 EQ+X","X","Moment");
  Check(r.Stories.Count==2&&Math.Abs(r.Stories[0].Shear-80)<1e-9,"storey 1 shear = 2 x (10 + 20 + 10) = 80: "+r.Stories[0].Shear);
  /* bay: exterior 10 + 70 % of the interior 20 = 24; r = 24 / 80 = 0.30 */
  Check(Math.Abs(r.Stories[0].Element-24)<1e-9&&Math.Abs(r.Stories[0].Ratio-0.3)<1e-9&&r.Stories[0].Element0.Contains("70 %"),"70 % of an interior column: "+r.Stories[0].Element+" "+r.Stories[0].Element0);
  Check(r.Stories[0].Counted&&r.Stories[1].Counted&&Math.Abs(r.Stories[1].Shear-48)<1e-9&&Math.Abs(r.RMax-0.3)<1e-9,"storeys starting at or below 2/3 h = 4.67 m count (0 and 3.5 m): "+r.RMax);
  /* along Z the beams join one column of each frame line: no 70 % (one beam each side only along X) */
  /* EQ+Z: the same shears as local Fz (BETA 0: local z = global Z) */
  var anlZ=new StringBuilder();for(int c=1;c<=12;c++){bool interior=(c-1)%3==1;double v=c<=6?(interior?20:10):(interior?12:6);anlZ.AppendLine(c+" 5 "+c+" 100 0 "+v+" 0 0 0");anlZ.AppendLine("  "+(c+6)+" -100 0 "+(-v)+" 0 0 0");}
  var fZ=RedundancyFactor.ReadForces(anlZ.ToString());
  var rz=RedundancyFactor.Compute(model,fZ,5,"5 EQ+X","Z","Moment");Check(Math.Abs(rz.Stories[0].Element-40)<1e-9&&Math.Abs(rz.RMax-0.5)<1e-9,"Z frames: 20 + 20 = 40, r = 0.5: "+rz.RMax);
  /* only the shear along the loading direction counts: a cross shear Fz of 50 kN in every column changes nothing along X */
  var anlX=new StringBuilder();for(int c=1;c<=12;c++){bool interior=(c-1)%3==1;double v=c<=6?(interior?20:10):(interior?12:6);anlX.AppendLine(c+" 5 "+c+" 100 "+v+" 50 0 0 0");anlX.AppendLine("  "+(c+6)+" -100 "+(-v)+" -50 0 0 0");}
  var rx=RedundancyFactor.Compute(model,RedundancyFactor.ReadForces(anlX.ToString()),5,"5","X","Moment");Check(Math.Abs(rx.Stories[0].Shear-80)<1e-9&&Math.Abs(rx.RMax-0.3)<1e-9,"shear along X only: "+rx.Stories[0].Shear);
  /* BETA 90: local z along global X - the X shear is the local Fz */
  var mb=RedundancyFactor.ReadModel(std.ToString().Replace("DEFINE MATERIAL","CONSTANTS\nBETA 90 MEMB 1 TO -\n12\nDEFINE MATERIAL"));Check(mb.Beta.Count==12&&mb.Beta[7]==90,"BETA read: "+mb.Beta.Count);
  var rb=RedundancyFactor.Compute(mb,fZ,5,"5","X","Moment");Check(Math.Abs(rb.Stories[0].Shear-80)<1e-9&&Math.Abs(rb.RMax-0.3)<1e-9,"BETA 90 swaps the local shears: "+rb.Stories[0].Shear);
  /* pinned X beams 13 and 14 (storey 1 level, front frame): that frame has no moment bay at the floor above storey 1 - the other frame governs */
  var mp=RedundancyFactor.ReadModel(std.ToString().Replace("DEFINE MATERIAL","MEMBER RELEASE\n13 14 START MZ\nDEFINE MATERIAL"));Check(mp.Pins.Count==2,"releases read: "+mp.Pins.Count);
  var fp=new Dictionary<string,double[]>(f);foreach(var k in fp.Keys.ToList()){var p=k.Split('|');int mem=int.Parse(p[0]);if(mem>=1&&mem<=3)fp[k]=new[]{fp[k][0],fp[k][1]*3,0.0};}
  var rpin=RedundancyFactor.Compute(mp,fp,5,"5","X","Moment");var rfix=RedundancyFactor.Compute(model,fp,5,"5","X","Moment");
  Check(rfix.Stories[0].Element0.Contains("columns 1 + 2")||rfix.Stories[0].Element0.Contains("columns 2 + 3"),"without releases the heavy front frame governs: "+rfix.Stories[0].Element0);
  Check(!rpin.Stories[0].Element0.Contains("columns 1 ")&&!rpin.Stories[0].Element0.Contains(" 2 +")&&rpin.Governing.Contains("2 beam(s) along X have pinned ends"),"pinned front beams: not a bay: "+rpin.Stories[0].Element0+" / "+rpin.Governing);
  Check(rpin.Stories[0].Element<rfix.Stories[0].Element,"pinned bays leave the heavy columns out: "+rpin.Stories[0].Element+" < "+rfix.Stories[0].Element);
  /* table copy (tab separated: Beam, L/C, Node, Fx, Fy, Fz, Mx, My, Mz) gives the same */
  var tab=new StringBuilder();for(int c=1;c<=12;c++){bool interior=(c-1)%3==1;double v=c<=6?(interior?20:10):(interior?12:6);tab.AppendLine(c+"\t5 EQ+X\t"+c+"\t100\t"+v+"\t0\t0\t0\t0");tab.AppendLine("\t\t"+(c+6)+"\t-100\t"+(-v)+"\t0\t0\t0\t0");}
  var r2=RedundancyFactor.Compute(model,RedundancyFactor.ReadForces(tab.ToString()),5,"5 EQ+X","X","Moment");Check(Math.Abs(r2.RMax-0.3)<1e-9,"STAAD table copy: "+r2.RMax);
  /* Eq. 208-20 and the limits */
  double raw;string note;Check(RedundancyFactor.Rho(0.3,60,"Moment",false,out raw,out note)==1.0&&raw<1&&note.Contains("1.0"),"rho below 1.0 -> 1.0: "+raw);
  Check(Math.Abs(RedundancyFactor.Rho(0.8,100,"Moment",false,out raw,out note)-(2-6.1/8.0))<1e-9,"rho = 2 - 6.1 / (0.8 x 10) = 1.2375");
  Check(RedundancyFactor.Rho(1.0,400,"Moment",false,out raw,out note)==1.5&&note.Contains("1.5"),"rho need not exceed 1.5");
  Check(RedundancyFactor.Rho(1.0,100,"Moment SMRF",false,out raw,out note)>1.25&&note.Contains("NG"),"SMRF: rho above 1.25 is NG");
  Check(RedundancyFactor.Rho(1.0,100,"Moment",true,out raw,out note)==1.0,"Zone 2: rho = 1.0");
  /* a missing member: reported, not silently zero */
  /* review (2 December 2026): a column without end forces for the case - the case is not computed (never a rho from part of the story) */
  var part=RedundancyFactor.ReadForces(string.Join("\n",anl.ToString().Split('\n').Skip(2)));string miss="";try{RedundancyFactor.Compute(model,part,5,"5 EQ+X","X","Moment");}catch(Exception ex){miss=ex.Message;}
  Check(miss.Contains("not computed - no end forces for member 1 ")&&miss.Contains("5 EQ+X"),"missing end forces: case not computed: "+miss);
  /* automatic (owner, 26 November 2026, "ikaw na bahala sa redundancy basta paste ko na lang"): EQ cases and directions from the STAAD input */
  var loads="LOAD 1 LOADTYPE DEAD TITLE DL\nSELFWEIGHT Y -1\nLOAD 5 LOADTYPE SEISMIC TITLE EQ+X\n1893 LOAD X 1\nLOAD 6 LOADTYPE SEISMIC TITLE EQUAKE 2\nJOINT LOAD\n7 FZ 50\nLOAD 7 LOADTYPE SEISMIC TITLE SEISMIC Y\nLOAD COMB 100 1.2DL\n1 1.2\nPERFORM ANALYSIS\nFINISH";
  var eqs=RedundancyFactor.SeismicCases(std+"\n"+loads);Check(eqs.Count==3&&eqs[0].No==5&&eqs[0].Axis=="X"&&eqs[1].No==6&&eqs[1].Axis=="Z"&&eqs[2].Axis=="","seismic cases and directions from the input: "+string.Join(",",eqs.Select(e=>e.No+e.Axis)));
  Check(RedundancyFactor.TableCases("1\t5 EQ+X\t1\t100\t10\t0\t0\t0\t0\n\t6 EQ+Z\t1\t1\t1\t1\t0\t0\t0").Select(e=>e.Axis).SequenceEqual(new[]{"X","Z"}),"seismic cases from the table titles");
  /* the .ANL echoes the input with line numbers */var echo=string.Join("\n",std.ToString().Replace("\r","").Split('\n').Select((l,i)=>"   "+(i+1)+". "+l));var m2=RedundancyFactor.ReadModel(echo);Check(m2.Joints.Count==18&&m2.Members.Count==26&&RedundancyFactor.HasModel(echo),"model from the .ANL echo");
  /* a gable rafter is not a brace; a floor-to-floor diagonal is */
  var gable=std.ToString().Replace("DEFINE MATERIAL START","JOINT COORDINATES\n19 6 9 0\nMEMBER INCIDENCES\n27 13 19\n28 19 15\nDEFINE MATERIAL START");var mg=RedundancyFactor.ReadModel(gable);Check(!RedundancyFactor.HasBraces(mg),"rafters to a ridge are not braces");
  var rg=RedundancyFactor.Compute(mg,f,5,"5","X","Moment");Check(Math.Abs(rg.RMax-0.3)<1e-9,"rafters change nothing: "+rg.RMax);
  var braced=std.ToString().Replace("DEFINE MATERIAL START","MEMBER INCIDENCES\n29 1 8\nDEFINE MATERIAL START");Check(RedundancyFactor.HasBraces(RedundancyFactor.ReadModel(braced)),"a diagonal from the base to level 1 is a brace");
  /* review: an X-brace split at the crossing joint (members 29-32, crossing joint 19 at mid-storey) is a brace in rho (Braced) - the old
     floor-to-floor test skipped both halves as "stairs"; a stair flight to a mid landing (member 33 to landing joint 20, the next flight 34 turning back) is not */
  {var xb=std.ToString().Replace("DEFINE MATERIAL START","JOINT COORDINATES\n19 3 1.75 0;20 8 1.75 5;\nMEMBER INCIDENCES\n29 1 19;30 19 8;31 2 19;32 19 7;33 5 20;34 20 11;\nDEFINE MATERIAL START");
   var mx=RedundancyFactor.ReadModel(xb);Check(mx.Joints.Count==20&&mx.Members.Count==32,"X-brace model read: "+mx.Members.Count);Check(RedundancyFactor.HasBraces(mx),"an X-brace split at the crossing is a brace");
   var bs=StructuralIrregularity.Braces(mx,StructuralIrregularity.StoreyLevels(mx),0.05);Check(bs.SetEquals(new[]{29,30,31,32}),"brace chains 29-32, not the stair flight 33: "+string.Join(",",bs));
   var fx=new StringBuilder(anl.ToString());foreach(var b0 in new[]{new[]{29,1,19},new[]{30,19,8},new[]{31,2,19},new[]{32,19,7},new[]{33,5,20}}){/* signed so that every brace resists in the direction of the columns (bottom-end force along -X) */double ax=b0[0]==33?100:b0[0]==29||b0[0]==30?-50:50;fx.AppendLine(b0[0]+" 5 "+b0[1]+" "+ax+" 0 0 0 0 0");fx.AppendLine("  "+b0[2]+" "+(-ax)+" 0 0 0 0 0");}
   var rbx=RedundancyFactor.Compute(mx,RedundancyFactor.ReadForces(fx.ToString()),5,"5","X","Braced");double hx=50*3/Math.Sqrt(9+1.75*1.75);
   Check(Math.Abs(rbx.Stories[0].Shear-(80+2*hx))<1e-6&&Math.Abs(rbx.Stories[0].Element-hx)<1e-6&&(rbx.Stories[0].Element0.StartsWith("brace 29")||rbx.Stories[0].Element0.StartsWith("brace 31")),"X-brace halves in the story shear and r_i: "+rbx.Stories[0].Shear+" "+rbx.Stories[0].Element0);
   Check(Math.Abs(rbx.RMax-hx/(80+2*hx))<1e-9&&rbx.Governing.Contains("not braces"),"stair flight left out of rho: "+rbx.Governing);
   /* a K-brace from the floor to a column joint at mid-height and a two-storey brace are braces */
   var kb=std.ToString().Replace("\n3 3 9;","\n3 3 19;").Replace("DEFINE MATERIAL START","JOINT COORDINATES\n19 12 1.75 0;\nMEMBER INCIDENCES\n29 19 9;30 2 19;31 19 8;32 4 17;\nDEFINE MATERIAL START");var mk=RedundancyFactor.ReadModel(kb);
   var kbs=StructuralIrregularity.Braces(mk,StructuralIrregularity.StoreyLevels(mk),0.05);Check(kbs.SetEquals(new[]{30,31,32}),"K-brace to a column mid-height and a two-storey brace: "+string.Join(",",kbs));}
  /* review: a column top 1 mm off its base in plan is vertical (coordinate rounding), not leaning: the shear along X only */
  {var ml=RedundancyFactor.ReadModel(std.ToString().Replace("\n7 0 3.5 0;","\n7 0.001 3.5 0;"));Check(Math.Abs(ml.Joints[7].X-0.001)<1e-12,"joint 7 moved 1 mm");
   var rl=RedundancyFactor.Compute(ml,RedundancyFactor.ReadForces(anlX.ToString()),5,"5","X","Moment");Check(Math.Abs(rl.Stories[0].Shear-80)<1e-9&&!rl.Governing.Contains("resultant"),"1 mm offset is not leaning: "+rl.Stories[0].Shear);
   var ml2=RedundancyFactor.ReadModel(std.ToString().Replace("\n7 0 3.5 0;","\n7 0.05 3.5 0;"));var rl2=RedundancyFactor.Compute(ml2,RedundancyFactor.ReadForces(anlX.ToString()),5,"5","X","Moment");
   Check(rl2.Stories[0].Shear>80+1&&rl2.Governing.Contains("resultant"),"a column leaning 50 mm uses the resultant: "+rl2.Stories[0].Shear);
   /* BETA ANGLE / RANGLE: local axes set by STAAD - resultant, noted */
   var ma=RedundancyFactor.ReadModel(std.ToString().Replace("DEFINE MATERIAL","CONSTANTS\nBETA ANGLE MEMB 1 TO 6\nBETA RANGLE MEMB 7\nDEFINE MATERIAL"));Check(ma.Beta.Count==7&&double.IsNaN(ma.Beta[1])&&double.IsNaN(ma.Beta[7]),"BETA ANGLE / RANGLE read as unknown: "+ma.Beta.Count);
   var ra=RedundancyFactor.Compute(ma,RedundancyFactor.ReadForces(anlX.ToString()),5,"5","X","Moment");Check(ra.Stories[0].Shear>80+1&&ra.Governing.Contains("BETA ANGLE"),"BETA ANGLE members: resultant shear, noted: "+ra.Stories[0].Shear+" / "+ra.Governing);}
  /* the .ANL opened directly (owner: "i open ko na lang yung ANL file"): only the JOINT DISPLACEMENT and MEMBER END FORCES blocks are kept */
  {string anlOut="   STAAD SPACE                                          -- PAGE NO.    9\n\n    65. PRINT JOINT DISPLACEMENTS ALL\n\n   JOINT DISPLACEMENT (CM   RADIANS)    STRUCTURE TYPE = SPACE\n   ------------------\n\n JOINT  LOAD   X-TRANS   Y-TRANS   Z-TRANS   X-ROTAN   Y-ROTAN   Z-ROTAN\n\n      1    5    0.0000    0.0000    0.0000    0.0000    0.0000    0.0000\n           6    0.0000    0.0000    0.0000    0.0000    0.0000    0.0000\n      7    5    1.2000    0.0010    0.0200    0.0001    0.0002    0.0003\n           6    0.0100    0.0010    1.1000    0.0001    0.0002    0.0003\n\n   STAAD SPACE                                          -- PAGE NO.   10\n\n    66. PRINT MEMBER FORCES ALL\n\n   MEMBER END FORCES    STRUCTURE TYPE = SPACE\n   -----------------\n   ALL UNITS ARE -- KN   METE  (LOCAL )\n\n  MEMBER  LOAD  JT     AXIAL   SHEAR-Y  SHEAR-Z   TORSION     MOM-Y      MOM-Z\n\n      1    5     1     12.34      3.50      0.20      0.00      0.10      7.00\n                 7    -12.34     -3.50     -0.20      0.00      0.30      3.50\n           6     1      2.00      0.10      4.00      0.00      8.00      0.20\n                 7     -2.00     -0.10     -4.00      0.00      4.00      0.10\n\n    67. PRINT SUPPORT REACTION ALL\n\n  SUPPORT REACTIONS -UNIT KN   METE      STRUCTURE TYPE = SPACE\n  -----------------\n\n  JOINT  LOAD   FORCE-X   FORCE-Y   FORCE-Z     MOM-X     MOM-Y     MOM Z\n\n      1    5    -3.50     12.34     0.20      0.10      0.00      7.00\n\n    68. FINISH\n";
   string disp,forces;StaadAnl.Split(anlOut,out disp,out forces);var fd=RedundancyFactor.ReadForces(forces);var dd=TorsionAmplification.ReadDisplacements(disp);
   Check(fd.Count==4&&Math.Abs(fd["1|5|1"][1]-3.5)<1e-9&&Math.Abs(fd["1|6|7"][2]+4)<1e-9&&!forces.Contains("SUPPORT")&&!forces.Contains("X-TRANS"),".ANL member end forces block: "+fd.Count);
   Check(dd.Count==4&&Math.Abs(dd["7|5"][0]-1.2)<1e-9&&Math.Abs(dd["7|6"][2]-1.1)<1e-9&&!disp.Contains("AXIAL"),".ANL joint displacement block: "+dd.Count);
   var whole=RedundancyFactor.ReadForces(anlOut);Check(whole.Count==4&&!whole.ContainsKey("5|0.0000|0"),"the whole .ANL in the forces box reads only MEMBER END FORCES: "+whole.Count);}
  /* owner (28 November 2026, "paki make sure tama yung computation ng redundancy factor"): pedestals below the ground beams, a column split at
     mid-storey (wall mesh) and beams split between the columns give one story with one bay pair, not thin false stories */
  {var t=new StringBuilder("UNIT METER KN\nJOINT COORDINATES\n");int jn=0;var id=new Dictionary<string,int>();Func<double,double,int> J=(x,y)=>{string k=x+","+y;int v;if(id.TryGetValue(k,out v))return v;id[k]=++jn;t.Append(jn+" "+x+" "+y+" 0;\n");return jn;};
   var mem=new List<int[]>();foreach(var x in new[]{0.0,6,12}){mem.Add(new[]{J(x,-1.5),J(x,0)});}mem.Add(new[]{J(0,0),J(0,1.75)});mem.Add(new[]{J(0,1.75),J(0,3.5)});mem.Add(new[]{J(6,0),J(6,3.5)});mem.Add(new[]{J(12,0),J(12,3.5)});
   foreach(var y in new[]{0.0,3.5})foreach(var x in new[]{0.0,3,6,9}){mem.Add(new[]{J(x,y),J(x+3,y)});}
   t.Append("MEMBER INCIDENCES\n");for(int q=0;q<mem.Count;q++)t.Append((q+1)+" "+mem[q][0]+" "+mem[q][1]+";\n");var md=RedundancyFactor.ReadModel(t.ToString());
   var fs=new StringBuilder();for(int q=0;q<mem.Count;q++){var a2=md.Joints[mem[q][0]];var b2=md.Joints[mem[q][1]];if(Math.Abs(a2.Y-b2.Y)<1e-9)continue;fs.AppendLine((q+1)+" 1 "+mem[q][0]+" 50 20 0 0 0 0");fs.AppendLine("  "+mem[q][1]+" -50 -20 0 0 0 0");}
   var rr=RedundancyFactor.Compute(md,RedundancyFactor.ReadForces(fs.ToString()),1,"1 EQ+X","X","Moment");var st=rr.Stories.Where(x=>x.Shear>0).ToList();
   Check(st.Count==1&&Math.Abs(st[0].Shear-60)<1e-6&&Math.Abs(st[0].Element-34)<1e-6&&Math.Abs(rr.RMax-34.0/60)<1e-9,"one story from the ground beams, bay found through split beams (20 + 0.7 x 20 = 34 of 60): "+string.Join(" | ",rr.Stories.Select(x=>x.Bottom+"-"+x.Top+" V "+x.Shear+" "+x.Element0)));}
  /* .ANL with 6-digit joints: LOAD and JT run together ("1200001" = load 1, joint 200001), owner 30 November 2026 */
  {var m6=RedundancyFactor.ReadModel("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n100000 0 0 0; 200001 0 3 0;\nMEMBER INCIDENCES\n111001 100000 200001;\nFINISH\n");
   string anl6="MEMBER END FORCES    STRUCTURE TYPE = SPACE\n ALL UNITS ARE -- KN  METE\n MEMBER  LOAD  JT     AXIAL   SHEAR-Y  SHEAR-Z   TORSION     MOM-Y      MOM-Z\n\n 111001    1200001    -26.61      4.44     16.94     -2.49     34.40     -6.61\n            100000     26.61     -4.44    -16.94      2.49    -59.81     13.27\n          2200001     26.61     -4.44    -16.94      2.49    -34.40      6.61\n            100000    -26.61      4.44     16.94     -2.49     59.81    -13.27\n";
   var f6=RedundancyFactor.ReadForces(anl6,m6);Check(f6.Count==4&&f6.ContainsKey("111001|1|200001")&&f6.ContainsKey("111001|1|100000")&&f6.ContainsKey("111001|2|200001")&&f6.ContainsKey("111001|2|100000"),"run-together LOAD / JT read: "+string.Join(",",f6.Keys));
   Check(Math.Abs(f6["111001|2|200001"][2]+16.94)<1e-9,"forces of the split row");}
  /* plate elements: slab plates are floors, only vertical plates are walls (owner's rho, 30 November 2026: "dual system" from slab plates) */
  {string pb="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 6; 4 6 0 6; 11 0 4 0; 12 6 4 0; 13 0 4 6; 14 6 4 6;\nMEMBER INCIDENCES\n1 11 12; 2 13 14; 3 11 13; 4 12 14; 11 1 11; 12 2 12; 13 3 13; 14 4 14;\n";
   var slab=RedundancyFactor.ReadModel(pb+"ELEMENT INCIDENCES SHELL\n101 11 12 14 13;\nFINISH\n");Check(!slab.Plates&&slab.SlabPlates==1&&slab.WallPlates==0,"a slab plate is not a wall");
   var wall=RedundancyFactor.ReadModel(pb+"ELEMENT INCIDENCES SHELL\n201 1 2 12 11;\nFINISH\n");Check(wall.Plates&&wall.WallPlates==1,"a vertical plate is a wall");}
  /* wall shears from PRINT ELEMENT FORCE (owner, 30 November 2026: "Mula sa STAAD plate forces"): a 6 m wall (plate 201) and four columns; columns
     10 kN each, the wall 60 kN at its bottom joints: story shear 100 kN, wall r = 60 x 3.05 / 6 / 100 = 0.305 (columns 20 / 100 = 0.2) */
  {string wb="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 6; 4 6 0 6; 11 0 4 0; 12 6 4 0; 13 0 4 6; 14 6 4 6;\nMEMBER INCIDENCES\n1 11 12; 2 13 14; 3 11 13; 4 12 14; 11 1 11; 12 2 12; 13 3 13; 14 4 14;\nELEMENT INCIDENCES SHELL\n201 1 2 12 11;\nFINISH\n";
   var wm=RedundancyFactor.ReadModel(wb);wm0=wm;Check(RedundancyFactor.Walls(wm).Count==1&&Math.Abs(RedundancyFactor.Walls(wm)[0].Lw-6)<1e-9,"one wall, lw = 6 m");
   var wf=RedundancyFactor.ReadForces("11 1 1 0 10 0 0 0 0\n1 11 0 -10 0 0 0 0\n12 1 2 0 10 0 0 0 0\n1 12 0 -10 0 0 0 0\n13 1 3 0 10 0 0 0 0\n1 13 0 -10 0 0 0 0\n14 1 4 0 10 0 0 0 0\n1 14 0 -10 0 0 0 0\n",wm);
   string ef="ELEMENT FORCES   FORCE,LENGTH UNITS= KN  METE\nGLOBAL CORNER FORCES\nJOINT  FX  FY  FZ  MX  MY  MZ\nELE.NO.   201 FOR LOAD CASE   1\n1 -30 0 0 0 0 0\n2 -30 0 0 0 0 0\n12 30 0 0 0 0 0\n11 30 0 0 0 0 0\n";
   string dd,ff,ee;StaadAnl.Split("   12. PRINT ELEMENT FORCE\n"+ef+"\n  SUPPORT REACTIONS\n",out dd,out ff,out ee);Check(ee.Contains("ELE.NO.")&&ee.Contains("30"),"the .ANL ELEMENT FORCES block is kept");
   var pf=RedundancyFactor.ReadElementForces(ee);Check(pf.Count==4&&pf.ContainsKey("201|1|1"),"plate corner forces read");
   var wr=RedundancyFactor.Compute(wm,wf,1,"1 EQ+X","X","Moment SMRF",pf);var ws=wr.Stories[0];
   /* dual check (25 %): FrameShear = columns + braces only; "Wall frame" takes r_i without the 80 %, "Dual" with it */
   Check(ws.FrameShear>0&&ws.FrameShear<ws.Shear-1e-6,"frame shear excludes the walls: "+ws.FrameShear+" of "+ws.Shear);
   var wd=RedundancyFactor.Compute(wm,wf,1,"1","X","Dual",pf);var wfr=RedundancyFactor.Compute(wm,wf,1,"1","X","Wall frame",pf);
   Check(Math.Abs(wd.Stories[0].Ratio-0.8*wfr.Stories[0].Ratio)<1e-9&&Math.Abs(wfr.Stories[0].Ratio-ws.Ratio)<1e-9,"dual 80 %, wall frame 100 %: "+wd.Stories[0].Ratio+" / "+wfr.Stories[0].Ratio);
   Check(Math.Abs(ws.Shear-100)<1e-6,"story shear with the wall: "+ws.Shear);Check(Math.Abs(ws.Ratio-0.305)<1e-6&&ws.Element0.StartsWith("wall"),"the wall governs r_i = 0.305: "+ws.Ratio+" "+ws.Element0);
   var nw=RedundancyFactor.Compute(wm,wf,1,"1 EQ+X","X","Moment SMRF");Check(Math.Abs(nw.Stories[0].Shear-40)<1e-6,"without the plate forces: columns only");
   var sw=new StaadCombinationSettings{Structure="A",WallPlates=true};var lst=StaadCombinations.Parse("1 EQ+X\n2 EQ-X\n3 EQ+Z\n4 EQ-Z\n5 DL\n6 LL");Check(StaadCombinations.Staad(StaadCombinations.Build(lst,sw),lst,sw).Contains("PRINT MEMBER FORCES ALL\nPRINT ELEMENT FORCE"),"PRINT ELEMENT FORCE of the EQ cases when the model has walls");}
  /* review (2 December 2026): the story shear is the algebraic sum along the loading direction. Column 1 carries its shear the other way
     (Fy -10): story shear |-70 + 10| = 60, not 80; the bay share stays absolute: 10 + 0.7 x 20 = 24, r = 24 / 60 = 0.4. Column 2 defined top to
     bottom (8 -> 2): local y = +X, its end A is the top - the same physical shear gives Fy +20 at joint 8 and -20 at joint 2 */
  {var rev=RedundancyFactor.ReadModel(std.ToString().Replace("\n2 2 8;","\n2 8 2;"));Check(rev.Members[2].A==8,"column 2 reversed");
   var fo=new StringBuilder();for(int c=1;c<=12;c++){bool interior=(c-1)%3==1;double v=c<=6?(interior?20:10):(interior?12:6);if(c==1)v=-10;if(c==2){fo.AppendLine("2 5 8 -100 20 0 0 0 0");fo.AppendLine("  2 100 -20 0 0 0 0");continue;}fo.AppendLine(c+" 5 "+c+" 100 "+v+" 0 0 0 0");fo.AppendLine("  "+(c+6)+" -100 "+(-v)+" 0 0 0 0");}
   var ro=RedundancyFactor.Compute(rev,RedundancyFactor.ReadForces(fo.ToString()),5,"5 EQ+X","X","Moment");var s0=ro.Stories[0];
   Check(s0.Signed&&Math.Abs(s0.Shear-60)<1e-9&&Math.Abs(s0.AbsShear-80)<1e-9,"algebraic story shear with an opposite column: "+s0.Shear+" (abs "+s0.AbsShear+")");
   Check(Math.Abs(s0.Element-24)<1e-9&&Math.Abs(s0.Ratio-0.4)<1e-9,"shares absolute, r = 24 / 60: "+s0.Element+" "+s0.Ratio);
   /* the same with all columns one way and column 2 reversed: 80 (the top-end force is turned round) */
   var fs2=new StringBuilder(fo.ToString().Replace("1 5 1 100 -10","1 5 1 100 10").Replace("  7 -100 10 ","  7 -100 -10 "));var rs2=RedundancyFactor.Compute(rev,RedundancyFactor.ReadForces(fs2.ToString()),5,"5","X","Moment");
   Check(Math.Abs(rs2.Stories[0].Shear-80)<1e-9,"top-to-bottom column, force at the top end: "+rs2.Stories[0].Shear);
   /* signs not known (BETA ANGLE): the absolute sum, said so */
   var ma2=RedundancyFactor.ReadModel(std.ToString().Replace("DEFINE MATERIAL","CONSTANTS\nBETA ANGLE MEMB 1\nDEFINE MATERIAL"));var ra2=RedundancyFactor.Compute(ma2,RedundancyFactor.ReadForces(fo.ToString().Replace("2 5 8 -100 20","2 5 2 -100 20").Replace("  2 100 -20","  8 100 -20")),5,"5","X","Moment");
   Check(!ra2.Stories[0].Signed&&Math.Abs(ra2.Stories[0].Shear-80)<1e-9&&ra2.Governing.Contains("sum of the absolute"),"unknown signs: absolute sum, noted: "+ra2.Stories[0].Shear+" / "+ra2.Governing);}
  /* review: a grid turned 30 degrees on plan - the bays run along the building axis; the column shears stay along global X */
  {double cs=Math.Cos(Math.PI/6),sn=Math.Sin(Math.PI/6);var rot=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");int q=1;foreach(var y in new[]{0.0,3.5,7.0})foreach(var z in new[]{0.0,5.0})foreach(var x in new[]{0.0,6.0,12.0}){rot.AppendLine(q++ +" "+(x*cs-z*sn).ToString("R")+" "+y+" "+(x*sn+z*cs).ToString("R")+";");}
   var rs=std.ToString();rot.Append(rs.Substring(rs.IndexOf("MEMBER INCIDENCES")));var mr=RedundancyFactor.ReadModel(rot.ToString());
   var rr2=RedundancyFactor.Compute(mr,f,5,"5 EQ+X","X","Moment");
   Check(Math.Abs(rr2.Stories[0].Shear-80)<1e-9&&Math.Abs(rr2.Stories[0].Element-24)<1e-9&&Math.Abs(rr2.RMax-0.3)<1e-9,"rotated grid: bays along the 30 degree axis: "+rr2.Stories[0].Element0+" "+rr2.RMax);
   Check(rr2.Governing.Contains("rotated grid")&&rr2.Governing.Contains("30"),"rotated grid noted: "+rr2.Governing);
   var rr3=RedundancyFactor.Compute(mr,fZ,5,"5","Z","Moment");Check(Math.Abs(rr3.Stories[0].Element-40)<1e-9,"rotated grid, Z: bays along 120 degrees: "+rr3.Stories[0].Element0);
   Check(!r.Governing.Contains("rotated"),"a grid along X / Z is not noted");}
  /* review: walls with an opening - r_i per pier. A 6 m wall (z = 0) of 1.5 m x 2 m plates in two rows; a door in the second bay of the lower
     row (plate 302 left out, the spandrel 312 above it stays): piers 0-1.5 m (plates 301, 311) and 3-6 m (303, 304, 313, 314). Columns 4 x 10 kN
     (global -X), wall bottom corner forces -12 / -12 (pier 1) and -10 x 4 (pier 2): V = 40 + 64 = 104 kN; pier 1 r = 24 x 3.05 / 1.5 / 104 =
     0.469 (the whole wall would give 64 x 3.05 / 6 / 104 = 0.313) */
  {string pw="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 6; 4 6 0 6; 11 0 4 0; 12 6 4 0; 13 0 4 6; 14 6 4 6;\n21 1.5 0 0; 22 3 0 0; 23 4.5 0 0; 31 0 2 0; 32 1.5 2 0; 33 3 2 0; 34 4.5 2 0; 35 6 2 0; 41 1.5 4 0; 42 3 4 0; 43 4.5 4 0;\n"+
     "MEMBER INCIDENCES\n1 11 12; 2 13 14; 3 11 13; 4 12 14; 11 1 11; 12 2 12; 13 3 13; 14 4 14;\nELEMENT INCIDENCES SHELL\n301 1 21 32 31; 303 22 23 34 33; 304 23 2 35 34; 311 31 32 41 11; 312 32 33 42 41; 313 33 34 43 42; 314 34 35 12 43;\nFINISH\n";
   var pm=RedundancyFactor.ReadModel(pw);var pws=RedundancyFactor.Walls(pm);Check(pws.Count==1&&Math.Abs(pws[0].Lw-6)<1e-9,"one wall with a door, lw 6: "+pws.Count);
   var lv=StructuralIrregularity.StoreyLevels(pm);var piers=RedundancyFactor.Piers(pm,pws[0],lv[0],lv[1],null,1,0).OrderBy(x=>x.Lw).ToList();
   Check(lv.Count==2&&piers.Count==2&&Math.Abs(piers[0].Lw-1.5)<1e-9&&Math.Abs(piers[1].Lw-3)<1e-9,"two piers 1.5 m and 3 m: "+string.Join(" | ",piers.Select(x=>x.Name))+" levels "+lv.Count);
   var pfc=RedundancyFactor.ReadForces("11 1 1 0 10 0 0 0 0\n1 11 0 -10 0 0 0 0\n12 1 2 0 10 0 0 0 0\n1 12 0 -10 0 0 0 0\n13 1 3 0 10 0 0 0 0\n1 13 0 -10 0 0 0 0\n14 1 4 0 10 0 0 0 0\n1 14 0 -10 0 0 0 0\n",pm);
   var pe=RedundancyFactor.ReadElementForces("ELE.NO.   301 FOR LOAD CASE   1\n1 -12 0 0 0 0 0\n21 -12 0 0 0 0 0\nELE.NO.   303 FOR LOAD CASE   1\n22 -10 0 0 0 0 0\n23 -10 0 0 0 0 0\nELE.NO.   304 FOR LOAD CASE   1\n23 -10 0 0 0 0 0\n2 -10 0 0 0 0 0\n");
   var pr=RedundancyFactor.Compute(pm,pfc,1,"1 EQ+X","X","Moment SMRF",pe);var p0=pr.Stories[0];
   Check(Math.Abs(p0.Shear-104)<1e-6,"story shear with the wall: "+p0.Shear);
   Check(p0.Element0.StartsWith("wall pier (plates 301 to 311")&&Math.Abs(p0.Ratio-24*3.05/1.5/104)<1e-9,"pier 1 governs: "+p0.Ratio+" "+p0.Element0);
   /* no opening: one pier = the whole wall, named "wall (" as before */
   var whole=RedundancyFactor.Piers(wm0,RedundancyFactor.Walls(wm0)[0],0,4,null,1,0);Check(whole.Count==1&&whole[0].Name.StartsWith("wall (plates 201"),"a wall without openings is one pier: "+whole[0].Name);}
  Console.WriteLine("RedundancyFactorTests passed: "+checks+" checks");}
}
