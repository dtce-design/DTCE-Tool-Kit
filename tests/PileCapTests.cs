using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* Pile Cap Design (owner, 2 December 2026). Made-up STAAD output and pile capacities. */
static class PileCapTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  /* layouts */
  foreach(int n in PileCap.Groups){var l=PileCap.Layout(n,1.8);Check(l.Count==n&&Math.Abs(l.Sum(p=>p.X))<1e-6&&Math.Abs(l.Sum(p=>p.Z))<1e-6,"group of "+n+" centred");
   var minS=n==1?9:l.SelectMany(a=>l.Where(b=>b!=a).Select(b=>Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Z-b.Z,2)))).Min();Check(n==1||minS>=1.8-1e-3,"spacing >= s in the group of "+n+" ("+minS+")");}
  /* rigid cap pile forces */
  var four=PileCap.Layout(4,1.8);var f=PileCap.PileForces(four,1000,0,0);Check(f.All(x=>Math.Abs(x-250)<1e-9),"P/n");
  f=PileCap.PileForces(four,1000,0,180);Check(Math.Abs(f.Max()-300)<1e-9&&Math.Abs(f.Min()-200)<1e-9,"Mz x / Σx²: 180 × 0.9 / (4 × 0.81) = 50");
  Check(Math.Abs(PileCap.Outside(0.6,0.6)-1)<1e-9&&Math.Abs(PileCap.Outside(-0.3,0.6))<1e-9&&Math.Abs(PileCap.Outside(0,0.6)-0.5)<1e-9,"piles across a section counted in part");
  /* combination factors: service by the dead factor */
  string std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 0 3 0; 3 6 0 0; 4 6 3 0;\nMEMBER INCIDENCES\n1 1 2; 2 3 4; 3 2 4;\nMEMBER PROPERTY\n1 2 PRIS YD 0.5 ZD 0.6\n3 PRIS YD 0.5 ZD 0.3\nSUPPORTS\n1 3 FIXED\n"+
   "LOAD 1 LOADTYPE DEAD TITLE DL\nLOAD 2 LOADTYPE LIVE TITLE LL\nLOAD COMBINATION 1001 1.2DL+1.6LL\n1 1.2 2 1.6\nLOAD COMBINATION 2001 DL+LL\n1 1.0 2 1.0\nLOAD COMBINATION 2002 0.6DL\n1 0.6\nFINISH\n";
  HashSet<string> dead;Dictionary<string,string> titles;var combos=PileCap.Combinations(std,out dead,out titles);
  Check(combos.Count==3&&dead.Contains("1")&&PileCap.IsFactored("1001",combos,dead)&&!PileCap.IsFactored("2001",combos,dead)&&!PileCap.IsFactored("2002",combos,dead),"factored / service by the dead load factor");
  string anl="  SUPPORT REACTIONS -UNIT KN   METE      STRUCTURE TYPE = SPACE\n  -----------------\n  JOINT  LOAD   FORCE-X   FORCE-Y   FORCE-Z     MOM-X     MOM-Y     MOM Z\n\n"+
   "      1  1001     10.00   2400.00      5.00     20.00      0.00    150.00\n         2001      6.00   1700.00      3.00     12.00      0.00    100.00\n         2002      2.00    500.00      1.00      4.00      0.00     30.00\n"+
   "      3  1001      1.00    900.00      1.00      1.00      0.00      2.00\n         2001      1.00    600.00      1.00      1.00      0.00      2.00\n\n ************ END OF DATA FROM INTERNAL STORAGE ************\n";
  var rx=PileCap.AnlReactions(anl);Check(rx.Count==5&&rx[0].Node=="1"&&rx[0].Case=="1001"&&rx[1].Node=="1"&&rx[1].Case=="2001"&&rx[3].Node=="3"&&Math.Abs(rx[0].Fy-2400)<1e-9&&Math.Abs(rx[0].Mz-150)<1e-9,"SUPPORT REACTIONS read ("+rx.Count+")");
  /* design */
  var inp=new PileCapInput{Node="1",ColumnX=500,ColumnZ=600,Fc=28,Fy=420,Bar=20,CutOff=1.5,Piles=new List<PileOption>{new PileOption{D=600,L=12,Compression=700,Tension=200,Shear=60},new PileOption{D=800,L=12,Compression=1100,Tension=300,Shear=90}}};
  foreach(var r0 in rx.Where(x=>x.Node=="1"))inp.Loads.Add(PileCap.Load(r0,false,PileCap.IsFactored(r0.Case,combos,dead),titles[r0.Case]));
  var res=PileCap.Design(inp);Check(res.N>=2&&res.Pmax<=res.Pile.Compression&&res.Hpile<=res.Pile.Shear,"pile group carries the service loads: "+res.N+" × Ø"+res.Pile.D+", Pmax "+res.Pmax);
  Check(res.Tried.Count>0&&res.Lx>=res.Layout.Max(p=>p.X)*2+2*res.Edge-1e-6&&Math.Abs(res.S-3*res.Pile.D/1000)<1e-9,"cap size and spacing 3D");
  Check(res.VuX<=res.PhiVcX&&res.VuZ<=res.PhiVcZ&&res.VuPunch<=res.PhiVcPunch&&res.VuCorner<=res.PhiVcCorner,"thickness raised until the shear checks pass (h "+res.H+")");
  Check(res.AsX>=0.0018*res.H*1000*res.Lz*1000-1e-6&&res.BarsX*Math.PI*100>=res.AsX-1e-6,"bars >= As and >= 0.0018 b h");
  Check(res.SpacingX%25==0&&res.SpacingZ%25==0&&res.SpacingX<=300&&(res.BarsX-1)*res.SpacingX>=res.Lz*1000-2*75-1e-6,"bar spacing in 25 mm steps covering the cap ("+res.SpacingX+")");
  /* an independent check of the governing pile load: P = 1700 + weights, Mx 12 about X, Mz 100 about Z */
  double P=1700+res.Weight+res.SoilWeight,sx=res.Layout.Sum(p=>p.X*p.X),sz=res.Layout.Sum(p=>p.Z*p.Z);double exp=res.Layout.Max(p=>P/res.N+(sz>0?12*Math.Abs(p.Z)/sz:0)+(sx>0?100*Math.Abs(p.X)/sx:0));
  Check(Math.Abs(res.Pmax-exp)<1e-6,"governing pile load = P/n + Mx z/Σz² + Mz x/Σx² ("+res.Pmax+" vs "+exp+")");
  Check(res.Ok,"all checks OK: "+string.Join("; ",res.Checks.Where(c=>c.Result!="OK").Select(c=>c.Name)));
  /* most economical (owner: "piliin ang most economical"): every diameter designed in full, the cheapest chosen */
  Check(res.Compared.Count==2&&res.Compared[0][7]=="chosen"&&Rcdc.Num(res.Compared[0][6])<=Rcdc.Num(res.Compared[1][6]),"cheapest of the full designs chosen");
  Check(Math.Abs(res.Cost-(1.5*res.PileConcrete+res.CapConcrete+0.0125*res.Steel))<1e-9&&res.PileConcrete>0&&res.CapConcrete>0&&res.Steel>0,"relative cost from the quantities");
  {var pinp=new PileCapInput{Node="1",ColumnX=500,ColumnZ=600,Fc=28,Fy=420,Bar=20,CutOff=1.5,Piles=inp.Piles,Loads=inp.Loads,CostPile=20000,CostCap=8000,CostSteel=90};var pr=PileCap.Design(pinp);
   Check(pr.Priced&&Math.Abs(pr.Cost-(pr.PileConcrete*20000+pr.CapConcrete*8000+pr.Steel*90))<1e-6&&pr.Compared.All(x=>Rcdc.Num(x[6].Replace(",",""))>=pr.Cost-1),"priced comparison with the unit costs");}
  /* top and side bars, development (owner: "pati ba rebar ng pile cap?") */
  Check(res.BarsTop>0&&res.AsTop>=0.0009*res.H*1000*Math.Max(res.Lx,res.Lz)*1000-1e-6&&res.SpacingTop%25==0,"top mat >= 0.0009 b h, 25 mm spacing ("+res.BarsTop+" @ "+res.SpacingTop+")");
  Check(res.SideBars==(res.D>0.9)&&res.LdBottom>0&&res.AvailBottom>0&&res.LdPile>0,"side bars only for d > 900, development lengths computed");
  /* eccentric cap (owner: "if pwedeng eccentric"): column 300 mm off the cap centre along X */
  {var e=new PileCapInput{Node="1",ColumnX=500,ColumnZ=600,Fc=28,Fy=420,Bar=20,CutOff=1.5,Diameter=600,Piles=inp.Piles,Loads=inp.Loads,OffsetX=300};var er=PileCap.Design(e);
   var c0=PileCap.Design(new PileCapInput{Node="1",ColumnX=500,ColumnZ=600,Fc=28,Fy=420,Bar=20,CutOff=1.5,Diameter=600,Piles=inp.Piles,Loads=inp.Loads});
   Check(Math.Abs(er.Ex-0.3)<1e-9&&er.Lx>=2*(0.3+0.25+0.15)-1e-9,"eccentric: the cap holds the column");
   var l=inp.Loads.First(x=>!x.Factored&&x.Case=="2001");var pf=PileCap.PileForces(er.Layout,l.P,0,0,0.3,0,true);double esx=er.Layout.Sum(q=>q.X*q.X);
   Check(Math.Abs(pf.Max()-(l.P/er.N+l.P*0.3*er.Layout.Max(q=>q.X)/esx))<1e-6,"P e x / Σx² added to the pile loads");
   Check(er.Pmax>=c0.Pmax-1e-6||er.N>c0.N,"eccentricity raises the most loaded pile or the pile count");}
  var doc=PileCapReport.Build(inp,res).Build();Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");
  /* the form: STAAD files, node, link from Pile Capacity */
  PileCapacityForm.Publish(new PileInput{CutOff=1.5},new List<PileResult>{new PileResult{D=600,Length=12},new PileResult{D=800,Length=12}});
  double cut;string type;var linked=PileCapacityForm.Linked(out cut,out type);Check(linked.Count==2&&linked[0].D==600&&cut==1.5,"pile capacities linked from Pile Capacity");
  var form=new PileCapForm();{var pg=(TabControl)typeof(DesignSheetForm).GetField("Pages",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(form);form.CreateControl();var names=pg.TabPages.Cast<TabPage>().Select(x=>x.Text).ToList();Check(names.Count>0&&names[0]=="STAAD support"&&names[names.Count-1]=="Calculation report","the STAAD support tab is shown first ("+string.Join(" | ",names)+")");}form.ReadStaad(std,true);form.ReadStaad(std+anl,false);var loads=form.LoadsOf("1");Check(loads.Count==3&&loads.Count(l=>l.Factored)==1,"node 1: 2 service and 1 factored combinations ("+loads.Count+")");
  var bf=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;var inputs=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(form);inputs["Node"].Text="1";
  var fi=form.Input();Check(Math.Abs(fi.ColumnX-500)<1e-6&&Math.Abs(fi.ColumnZ-600)<1e-6,"column size of node 1 from the .std ("+fi.ColumnX+" × "+fi.ColumnZ+")");
  Check(ProgramAccess.ForSheet("Pile-Cap")==ProgramAccess.StrapFoundation,"Foundations access");
  form.Close();Console.WriteLine("PileCapTests passed: "+checks+" checks");Environment.Exit(0);}
}
