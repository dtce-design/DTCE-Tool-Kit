using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* Pile Capacity sheet: allowable compression / tension / shear per diameter for STAAD Advanced Foundation and RCDC (owner, 29 November 2026) */
static class PileCapacityTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static void Near(double a,double b,double tol,string what){Check(Math.Abs(a-b)<=tol,what+" ("+a+" vs "+b+")");}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  var problems=new List<string>();var layers=PileCapacity.ReadLayers("Top\tBottom\tSoil\tN\tg\tcu\tphi\n0\t4\tclay\t5\t18\t50\t\n4\t20\tsand\t30\t19\t\t\n",problems);
  Check(problems.Count==0&&layers.Count==2&&layers[0].Clay&&!layers[1].Clay,"layers read, header skipped");
  /* σ'v with water at 2 m: 18 x 2 + (18 - 9.81) x 2 = 52.38 at 4 m */
  Near(PileCapacity.SigmaV(layers,4,2),18*2+(18-9.81)*2,1e-9,"effective stress below the water table");
  var inp=new PileInput{Type="Bored cast-in-place",Diameters=new List<double>{600},Length=12,CutOff=1,WaterTable=2,Layers=layers};var r=PileCapacity.Single(inp,600);
  /* clay 1-4 m: fs = 0.55 x 50 = 27.5 kPa (cu / pa <= 1.5); the top 1.5 m of the shaft (1 - 2.5 m) carries none (FHWA-NHI-10-016): Qs = 27.5 x π 0.6 x 1.5 */
  Near(r.Layers[0].Fs,27.5,1e-9,"bored clay fs = 0.55 cu");Near(r.Layers[0].Qs,27.5*Math.PI*0.6*1.5,1e-6,"clay skin friction without the top 1.5 m");Near(r.Layers[0].Effective,1.5,1e-9,"effective clay length");
  /* FHWA alpha for stiff clay: cu 200 -> cu / pa 1.974 -> 0.55 - 0.1 x 0.474; cu 300 -> 0.45 floor */
  Near(PileCapacity.AlphaBored(100),0.55,1e-12,"alpha 0.55 up to cu / pa 1.5");Near(PileCapacity.AlphaBored(200),0.55-0.1*(200/101.3-1.5),1e-12,"alpha reduced above cu / pa 1.5");Near(PileCapacity.AlphaBored(400),0.45,1e-12,"alpha 0.45 at least");
  /* bored pile ending in clay: the bottom 1 D above the base carries no skin friction */
  {var cl=PileCapacity.ReadLayers("0\t20\tclay\t8\t18\t60\t\n",new List<string>());var rc=PileCapacity.Single(new PileInput{Type="Bored cast-in-place",Length=10,CutOff=0,Layers=cl},800);Near(rc.Layers[0].Effective,10-1.5-0.8,1e-9,"clay shaft: top 1.5 m and bottom 1 D left out");Near(rc.Qs,0.55*60*Math.PI*0.8*(10-1.5-0.8),1e-6,"clay shaft skin friction");}
  /* tip at 13 m in sand N 30: qb = 57.5 x 30 = 1725 kPa */
  Near(r.qb,1725,1e-9,"bored sand qb = 57.5 N");Near(r.Qb,1725*Math.PI*0.36/4,1e-6,"end bearing");
  Near(r.QaSoil,(r.Qs+r.Qb)/2.5,1e-9,"Qa = Qult / 2.5");Check(r.Compression%5==0&&r.Compression<=Math.Min(r.QaSoil,r.QaStructural),"compression rounded down to 5 kN and limited by the structure");
  Check(r.Tension>0&&r.Tension<r.Compression&&r.Shear>0,"tension and shear capacities ("+r.Compression+" / "+r.Tension+" / "+r.Shear+")");
  var d=new PileInput{Type="Driven precast concrete",Diameters=new List<double>{400},Length=12,CutOff=1,WaterTable=2,Layers=layers};var rd=PileCapacity.Single(d,400);
  /* Meyerhof: Lb = embedment into the sand (tip 13 m, sand from 4 m: 9 m), N averaged 10 D above to 4 D below the tip (all sand, 30) */
  Near(rd.qb,Math.Min(400*30,40*30*9/0.4),1e-9,"driven sand qb = 40 N Lb/D <= 400 N");Near(rd.Lb,9,1e-9,"Lb into the bearing layer");
  {var sh=PileCapacity.Single(new PileInput{Type="Driven precast concrete",Length=5,CutOff=1,Layers=layers},400);double nav=(2*5+3.6*30)/5.6;
   Near(sh.Lb,2,1e-9,"short embedment into the sand: Lb = 2 m, not the pile length 5 m");Near(sh.Nbase,nav,1e-9,"N averaged from 10 D above (in the clay) to 4 D below the tip");Near(sh.qb,Math.Min(400*nav,40*nav*2/0.4),1e-9,"qb = 40 N Lb/D with the average N");
   Check(sh.qb<40*30*5/0.4,"Lb and the average N reduce qb below 40 N L/D with the total length");}Check(rd.Layers[1].Fs==60,"driven sand fs = 2 N");
  /* NSCP 2015 Chapter 3 (UBC 1997 Ch. 18): concrete piles 0.33 fc' Ag; prestressed 0.33 fc' - 0.27 fpc; uncased CIP <= 30 D; Zone 4 minimum steel */
  Near(r.QaStructural,(0.30*28*Math.PI*0.36/4+0.4*414*r.AsProvided/1e6)*1000,1e-6,"uncased cast-in-place 0.30 fc' Ag + 0.4 fy As (ACI 318-14 Table 13.4.1.1)");
  Near(rd.QaStructural,(0.33*28*Math.PI*0.16/4+0.4*414*rd.AsProvided/1e6)*1000,1e-6,"precast 0.33 fc' Ag + 0.4 fy As");
  {var ps=new PileInput{Type="Driven precast prestressed concrete",Diameters=new List<double>{400},Length=12,CutOff=1,Layers=layers,Fc=40,Fpc=5};var rp=PileCapacity.Single(ps,400);Near(rp.QaStructural,(0.33*40-0.27*5)*Math.PI*0.16/4*1000,1e-6,"prestressed 0.33 fc' - 0.27 fpc");}
  {var thin=new PileInput{Type="Bored cast-in-place",Length=19,CutOff=0,Layers=layers,SteelRatio=0.004};var rt=PileCapacity.Single(thin,600);Check(rt.Checks.Any(c=>c.Contains("30 D"))&&rt.RhoL>=0.005-1e-9,"length check, and the bars give at least the Zone 4 minimum 0.5 % ("+rt.RhoL+")");}
  {var pc=new PileInput{Type="Driven precast concrete",Length=12,CutOff=1,Layers=layers,SteelRatio=0.008};Check(PileCapacity.Single(pc,400).RhoL>=0.01-1e-9,"precast Zone 4 minimum 1 % provided by the bars");}
  /* a tip on a layer boundary bears on the layer below (clay 0-4 / sand 4-20, tip at 4.000 m) */
  {var bt=PileCapacity.Single(new PileInput{Type="Bored cast-in-place",Length=4,CutOff=0,Layers=layers},600);Check(bt.TipLayer=="sand"&&Math.Abs(bt.qb-1725)<1e-9,"tip at the boundary: sand below, qb = 57.5 N ("+bt.TipLayer+", "+bt.qb+")");
   var dt=PileCapacity.Single(new PileInput{Type="Driven precast concrete",Length=4,CutOff=0,Layers=layers},400);Check(dt.TipLayer=="sand"&&Math.Abs(dt.Lb)<1e-9,"driven tip at the top of the sand: Lb = 0");
   var bt2=PileCapacity.Single(new PileInput{Type="Bored cast-in-place",Length=3.9995,CutOff=0,Layers=layers},600);Check(bt2.TipLayer=="sand","within 1 mm of the boundary: the layer below");
   var bt3=PileCapacity.Single(new PileInput{Type="Bored cast-in-place",Length=3.95,CutOff=0,Layers=layers},600);Check(bt3.TipLayer=="clay","50 mm above the boundary: the clay");}
  /* Lb through consecutive sand layers: sand 4-8 and 8-20 are one bearing stratum (tip 13 m: Lb = 9 m, as for one sand layer) */
  {var two=PileCapacity.ReadLayers("0\t4\tclay\t5\t18\t50\t\n4\t8\tsand\t30\t19\t\t\n8\t20\tsand\t30\t19\t\t\n",new List<string>());var r2=PileCapacity.Single(new PileInput{Type="Driven precast concrete",Length=12,CutOff=1,WaterTable=2,Layers=two},400);
   Near(r2.Lb,9,1e-9,"Lb through two sand layers");Near(r2.qb,rd.qb,1e-9,"same qb as one sand layer");}
  /* the effective length per layer is reported: Qs = fs p Δz */
  {var cl=PileCapacity.ReadLayers("0\t20\tclay\t8\t18\t60\t\n",new List<string>());var rc=PileCapacity.Single(new PileInput{Type="Bored cast-in-place",Length=10,CutOff=0,Layers=cl},800);var l0=rc.Layers[0];
   Near(l0.EffFrom,1.5,1e-9,"effective from 1.5 m");Near(l0.EffTo,10-0.8,1e-9,"effective to 1 D above the base");Near(l0.Qs,l0.Fs*rc.Perimeter*l0.Effective,1e-9,"Qs = fs p Δz");
   Near(r.Layers[1].EffFrom,4,1e-9,"sand: the whole layer");}
  var big=PileCapacity.All(new PileInput{Type="Bored cast-in-place",Diameters=PileCapacity.ReadDiameters("600, 750, 900"),Length=12,CutOff=1,WaterTable=2,Layers=layers});
  Check(big.Count==3&&big[1].Compression>big[0].Compression&&big[2].Compression>big[1].Compression,"capacity grows with the diameter");
  /* the sheet: Calculate fills the STAAD / RCDC table and the copy text */
  var bf=BindingFlags.Instance|BindingFlags.NonPublic;var f=new PileCapacityForm();{var pg=(TabControl)typeof(DesignSheetForm).GetField("Pages",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);var names=pg.TabPages.Cast<TabPage>().Select(x=>x.Text).ToList();Check(names.Contains("Borehole layers")&&names.IndexOf("Borehole layers")==1,"the Borehole layers tab is shown after Pile ("+string.Join(" | ",names)+")");}f.Show();for(int i=0;i<10;i++)Application.DoEvents();var inputs=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(f);
  inputs["Diameters"].Text="600, 750";inputs["Length"].Text="12";inputs["CutOff"].Text="1";inputs["WaterTable"].Text="2";inputs["Layers"].Text="0\t4\tclay\t5\t18\t50\t\r\n4\t20\tsand\t30\t19\t\t";
  var doc=(CalculationDocument)typeof(PileCapacityForm).GetMethod("BuildDocument",bf).Invoke(f,null);Check(doc.Sheets.Count>0,"calculation report built");
  string table=f.CheckedTable();Check(table.StartsWith("Pile Diameter (Ø)\tCompression Capacity (kN)\tTension Capacity (kN)\tShear Capacity (kN)")&&table.Contains("\r\n600\t")&&table.Contains("\r\n750\t"),"STAAD / RCDC table to copy");
  Check(ProgramAccess.ForSheet("Pile-Capacity")==ProgramAccess.StrapFoundation,"Pile Capacity opens with the Foundations (Strap Foundation) access");
  /* 2 December 2026, pile reinforcement: Ø600 bored, ρ 1 %: As >= 2827 mm² -> 9-Ø20 (2827.4); spiral ρs >= max(0.12 fc'/fyt, 0.45 (Ag/Ach - 1) fc'/fyt) */
  {var ri=new PileInput{Type="Bored cast-in-place",Length=12,CutOff=1,Layers=layers,SteelRatio=0.01,Fc=28,Fy=414,BarDia=20,SpiralDia=10,Cover=75};var rr=PileCapacity.Single(ri,600);
   Check(rr.Bars==9&&rr.BarDia==20&&Math.Abs(rr.AsProvided-9*Math.PI*100)<1e-6,"9-Ø20 for 1 % of a Ø600 pile ("+rr.MainBars+")");
   double Ag=Math.PI*360000/4,Ach=Math.PI*450*450/4,req=0.12*28/414.0;Check(Math.Abs(rr.RhoSReq-req)<1e-12&&rr.RhoS>=req-1e-9&&rr.PitchTop<=Math.Min(6*20,150)&&rr.PitchTop-rr.SpiralDia>=25,"spiral: ρs "+rr.RhoS+" >= "+req+", pitch "+rr.PitchTop);
   Check(Math.Abs(rr.TopZone-1.8)<1e-9&&rr.PitchRest==300&&rr.PitchTop%25==0&&rr.ClearSpacing>=40,"top 3 D confinement zone, 16 db below, bar clear spacing");}
  /* 2 December 2026: no length -> set from the borehole (tip into the first N >= 50 layer, embedded max(3D, 1.5 m), 0.5 m steps) */
  {var pr=new System.Collections.Generic.List<string>();var ai=new PileInput{CutOff=1.5,Layers=PileCapacity.ReadLayers("0\t3\tClay\t6\r\n3\t9\tSand\t18\r\n9\t25\tSand\t55",pr),Diameters=new System.Collections.Generic.List<double>{600,1000}};
   Check(ai.AutoLength,"blank length is automatic");var rs=PileCapacity.All(ai);Check(Math.Abs(rs[0].Length-9.5)<1e-9&&Math.Abs(rs[1].Length-10.5)<1e-9,"tip into the N 55 sand: 600 -> L 9.5 m, 1000 -> L 10.5 m ("+rs[0].Length+", "+rs[1].Length+")");
   Check(rs.All(q=>q.Compression>0&&q.Tension>0&&q.Shear>0&&q.LengthBasis.Contains("N 55")),"capacities for every diameter with the bearing layer named");
   var weak=new PileInput{CutOff=0,Layers=PileCapacity.ReadLayers("0\t12\tClay\t8",pr),Diameters=new System.Collections.Generic.List<double>{500}};Check(Math.Abs(PileCapacity.All(weak)[0].Length-11)<1e-9,"no N >= 30 layer: bottom of the borehole less 1 m");}
  f.Close();Console.WriteLine("PileCapacityTests passed: "+checks+" checks");Environment.Exit(0);}
}
