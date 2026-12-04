using System;using System.Collections.Generic;using System.Diagnostics;using System.IO;using System.Linq;using BeamScheduleFormatter;
/* v16.1.15: DUPA prices follow CMPD / PERR / Labor only, the labor classification rates follow the labor rate computation, and Goal Seek
   (owner, 3 December 2026). */
static class PowRateLinksTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static double N(object v){return v is double?(double)v:double.NaN;}
 static int Main(){
  var bytes=PowWorkbookForm.BuiltInTemplate();Check(bytes!=null,"built-in template");
  var before=WbBook.Load(new MemoryStream(bytes));var bc=new WbCalc(before);WbCalc.RunWithLargeStack(()=>bc.CalculateAll());
  var pow=WbBook.Load(new MemoryStream(bytes));var rep=PowRateLinks.Apply(pow);var pc=new WbCalc(pow);var sw=Stopwatch.StartNew();WbCalc.RunWithLargeStack(()=>pc.CalculateAll());long ms=sw.ElapsedMilliseconds;
  Console.WriteLine("linked: "+rep.Labor+" labor rate cells, "+rep.Rates+" DUPA rates, "+rep.Amounts+" DUPA amounts; not found "+rep.NotFound.Count+"; full recalculation "+ms+" ms");foreach(var x in rep.NotFound)Console.WriteLine("  not found: "+x);
  Func<WbBook,WbCalc,string,int,int,object> V=(b,c,s,r,col)=>c.CellValue(b.Sheet(s),r,col);
  /* BEFF EAO rate 0.5 % by default (owner, 4 December 2026) */
  Check(Math.Abs(Convert.ToDouble(V(pow,pc,"Indirect Cost",20,3))-0.005)<1e-12&&pow.Sheet("Indirect Cost").Get(20,3).Formula==null,"BEFF EAO 0.5 %, typed (editable)");
  /* labor classifications from the computation */
  var lab=pow.Sheet("Labor");Check(lab.Get(6,3).Formula!=null&&lab.Get(6,3).Formula.Contains("Table1[Rate per Hour]"),"Labor C6 (Foreman hourly) is computed");
  Check(N(V(pow,pc,"Labor",6,3))==N(V(pow,pc,"Labor",4,20)),"Foreman hourly = rate per hour of the computation ("+V(pow,pc,"Labor",6,3)+")");
  Check(N(V(pow,pc,"Labor",14,3))==N(pc.CellValue(lab,lab.Cells.Values.First(x=>x.Col==9&&"Unskilled Laborer".Equals(x.Cached as string)).Row,20)),"Unskilled hourly from the computation ("+V(pow,pc,"Labor",14,3)+")");
  /* the typed DUPA amounts are formulas now */
  var d=pow.Sheet("900(1)c");Check(d.Get(34,9).Formula!=null&&d.Get(35,9).Formula!=null,"900(1)c I34 / I35 amounts are formulas");
  Check(Math.Abs(N(V(pow,pc,"900(1)c",35,9))-Math.Round(N(V(pow,pc,"900(1)c",35,6))*N(V(pow,pc,"900(1)c",35,7))*N(V(pow,pc,"900(1)c",35,8)),2))<1e-9,"I35 = F x G x H");
  /* every DUPA rate / amount row is a formula or reported */
  int typed=0;foreach(var s in pow.Sheets.Where(x=>{var v=x.Get(4,1);return v!=null&&"DETAILED UNIT PRICE ANALYSIS".Equals(v.Cached as string);}))for(int r=20;r<=s.MaxRow;r++)if(PowRateLinks.Locked(s,r,8)){var h=s.Get(r,8);if(h!=null&&h.Formula==null&&h.Cached!=null&&!rep.NotFound.Any(n=>n.StartsWith(s.Name+"!H"+r+" ")))typed++;}
  Check(typed==0,"no typed DUPA rate left unreported ("+typed+")");
  /* locks */
  Check(PowRateLinks.Locked(d,53,8)&&PowRateLinks.Locked(d,53,9)&&PowRateLinks.Locked(d,23,8),"DUPA unit cost / amount / labor rate locked");Check(!PowRateLinks.Locked(d,18,5)&&!PowRateLinks.Locked(d,53,7)&&!PowRateLinks.Locked(pow.Sheet("CMPD"),10,8),"output per hour, quantity and CMPD stay editable");
  /* a CMPD price flows to the DUPA */
  var cm=pow.Tables["Table1237823"];var cs=pow.Sheet(cm.Sheet);int mc=cm.ColumnIndex("MATERIAL"),pcol=cm.ColumnIndex("VAT NEW");int cr=Enumerable.Range(cm.R1+1,cm.R2-cm.R1).First(r=>cs.Get(r,mc)!=null&&"Portland Cement, 40kg/bag".Equals(cs.Get(r,mc).Cached as string));
  var price=cs.Get(cr,pcol);Check(price.Formula==null,"CMPD price is an input");price.Cached=280.0;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});Check(N(V(pow,pc,"900(1)c",53,8))==250&&N(V(pow,pc,"900(1)c",53,9))==Math.Round(11.5*250,2),"CMPD cement VAT NEW 280 (250 ex-VAT) reaches 900(1)c H53 / I53");
  /* ACEL rates: diesel x 1.12 over 90 -> dry rate + fuel + oil (PERR R), else the operated rate (PERR G) */
  int dr=Enumerable.Range(cm.R1+1,cm.R2-cm.R1).First(r=>cs.Get(r,mc)!=null&&"Fuel Diesel".Equals(cs.Get(r,mc).Cached as string));var diesel=cs.Get(dr,pcol);object dk=diesel.Cached;var perr=pow.Sheet("PERR");int er=perr.Cells.Values.First(x=>x.Col==6&&"Transit Mixer, All Models, 5 cu.ft/min, 175FWHP".Equals(x.Cached as string)).Row;
  diesel.Cached=80.0;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});Check("NO".Equals(V(pow,pc,"PERR",5,2))&&N(V(pow,pc,"900(1)c",33,8))==N(V(pow,pc,"PERR",er,7)),"diesel 80 (71.43 x 1.12 = 80, not over 90): DUPA uses the ACEL operated rate "+V(pow,pc,"PERR",er,7));
  diesel.Cached=110.0;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});double fuelRate=N(V(pow,pc,"900(1)c",33,8));Check("YES".Equals(V(pow,pc,"PERR",5,2))&&fuelRate==N(V(pow,pc,"PERR",er,18))&&N(V(pow,pc,"PERR",er,13))==Math.Round(N(V(pow,pc,"PERR",er,11))*Math.Round(110/1.12,2),2),"diesel 110: DUPA uses dry rate + fuel + oil "+fuelRate);
  diesel.Cached=dk;
  /* the minimum wage flows through the labor computation to the DUPA */
  double h23=N(V(pow,pc,"900(1)c",23,8));lab.Get(1,10).Cached=600.0;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});double h23b=N(V(pow,pc,"900(1)c",23,8));Check(h23b>h23*1.15,"minimum wage 500 -> 600 raises the DUPA foreman rate ("+h23+" -> "+h23b+")");
  lab.Get(1,10).Cached=500.0;price.Cached=before.Sheet(cm.Sheet).Get(cr,pcol).Cached;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});
  Console.WriteLine("Foreman hourly "+V(before,bc,"Labor",6,3)+" -> "+V(pow,pc,"Labor",6,3)+"; 900(1)c unit cost "+V(before,bc,"900(1)c",19,12)+" -> "+V(pow,pc,"900(1)c",19,12));
  /* CMPD: PRICE TYPED per row, groups, DUPA prices moved into CMPD */
  Console.WriteLine("same source as other DUPAs (hauling sheets ...): "+rep.Hauling);Console.WriteLine("CMPD: "+rep.Added+" DUPA price(s) added in "+rep.Groups+" group(s); PERR: "+rep.PerrColumns+" Z cell(s) counted from every DUPA, "+rep.PerrRows+" equipment row(s) added");foreach(var x in rep.PerrNotes)Console.WriteLine("  "+x);
  var vat=cs.Get(cr,PowRateLinks.VatCol);Check(vat!=null&&PowRateLinks.VatIn.Equals(vat.Cached)&&"PRICE TYPED".Equals(cs.Get(cm.R1,PowRateLinks.VatCol).Cached),"PRICE TYPED column, VAT inclusive by default");
  price.Cached=280.0;vat.Cached=PowRateLinks.VatEx;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});Check(N(V(pow,pc,"900(1)c",53,8))==280,"VAT exclusive: 280 taken as it is");vat.Cached=PowRateLinks.VatIn;price.Cached=before.Sheet(cm.Sheet).Get(cr,pcol).Cached;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});
  var grp=PowRateLinks.CmpdGroups(pow);Console.WriteLine("CMPD groups: "+grp.Count+" ("+string.Join(", ",grp.Take(20).Select(x=>x.Name))+" ...)");Check(grp.Count>=17&&grp.Any(x=>x.Name=="BOARDS")&&grp.Any(x=>x.Name.StartsWith("1201(9)")),"CMPD groups with the headings and the DUPA groups");
  Check(rep.Added>300&&rep.NotFound.Count==0,"DUPA prices without CMPD rows moved to CMPD (left: "+rep.NotFound.Count+")");
  var h56=pow.Sheet("1201(9)").Get(56,8);Check(h56.Formula!=null&&h56.Formula.StartsWith("CMPD!"),"1201(9) H56 from CMPD ("+h56.Formula+")");
  /* PERR: every DUPA with equipment is counted */
  var pr2=pow.Sheet("PERR");Func<string,int> colOf=n=>Enumerable.Range(27,139).FirstOrDefault(c=>pr2.Get(3,c)!=null&&pr2.Get(3,c).Formula!=null&&pr2.Get(3,c).Formula.Contains("'"+n+"'!"));
  { var pb=before.Sheet("PERR");int up=0,down=0;for(int r=3;r<=123;r++){var zb=pb.Get(r,26);var za=pr2.Get(r,26);if(zb==null||za==null)continue;double vb=N(bc.CellValue(pb,zb)),va=N(pc.CellValue(pr2,za));if(va>vb){up++;Console.WriteLine("  units "+Convert.ToString(pr2.Get(r,6).Cached)+": "+vb+" -> "+va);}else if(va<vb){down++;Console.WriteLine("  FEWER units "+Convert.ToString(pr2.Get(r,6).Cached)+": "+vb+" -> "+va);}}
    Check(down==0,"no. of units from every DUPA is never below the PERR columns ("+up+" raised)");Check(pr2.Get(3,26).Formula.StartsWith("DTCE.UNITS"),"PERR Z counts all DUPAs internally"); }
  var perrNames=new HashSet<string>(pr2.Cells.Values.Where(x=>x.Col==6&&x.Row>=3&&x.Cached is string).Select(x=>((string)x.Cached).Trim()),StringComparer.OrdinalIgnoreCase);int missing=0;
  foreach(var s2 in pow.Sheets.Where(x=>{var v=x.Get(4,1);return v!=null&&"DETAILED UNIT PRICE ANALYSIS".Equals(v.Cached as string);})){bool eq=false;for(int r=20;r<=s2.MaxRow;r++){var bt=Convert.ToString(s2.Get(r,2)==null?null:s2.Get(r,2).Cached).Trim().ToUpperInvariant();if(bt=="EQUIPMENT")eq=true;else if(bt=="MATERIAL"||bt.StartsWith("SUB TOTAL"))eq=false;else if(eq&&s2.Get(r,3)!=null&&s2.Get(r,3).Cached is string){var n=((string)s2.Get(r,3).Cached).Trim();var h9=s2.Get(r,8);bool priced=h9!=null&&(h9.Formula==null?h9.Cached is double:h9.Formula.Contains("PERR"));if(priced&&n!=""&&!n.StartsWith("Minor Tools")&&!perrNames.Contains(n)){missing++;Console.WriteLine("  not in PERR: "+s2.Name+" "+n);}}}}
  Check(missing==0,"every DUPA equipment is a PERR row");
  int xb=before.Sheet("PERR").Cells.Values.Count(x=>x.Col==3&&"x".Equals(bc.CellValue(before.Sheet("PERR"),x) as string)),xa=pr2.Cells.Values.Count(x=>x.Col==3&&"x".Equals(pc.CellValue(pr2,x) as string));Console.WriteLine("minimum equipment of this POW: "+xb+" -> "+xa+" PERR rows; B.9(1) "+V(before,bc,"B.9(1)",19,12)+" -> "+V(pow,pc,"B.9(1)",19,12)+"; SUM total "+V(before,bc,"SUM",40,11)+" -> "+V(pow,pc,"SUM",40,11));
  foreach(var s3 in pow.Sheets.Where(PowRateLinks.IsDupa)){var s0=before.Sheet(s3.Name);for(int rr=16;rr<=19;rr++){double x0=N(bc.CellValue(s0,rr,12)),x1=N(pc.CellValue(s3,rr,12));if(!double.IsNaN(x0)&&Math.Abs(x1-x0)>Math.Max(1,Math.Abs(x0)*0.001))Console.WriteLine("  DIFF "+s3.Name+" L"+rr+": "+x0+" -> "+x1);}}
  { pow.SourceBytes=bytes;int fitted=PowRateLinks.FitDupaPrint(pow);var l9=pow.Layout(pow.Sheet("1049(1)b"));Console.WriteLine("DUPA print areas extended to the last row: "+fitted);Check(fitted>=3&&l9.PrintR2==92,"1049(1)b prints to its K.2 total (row 92)");Check(pow.Layout(pow.Sheet("900(1)c")).PrintR2==89,"900(1)c print area kept"); }
  { /* POW settings package: rates + workbook round trip */ string dir=Path.Combine(Path.GetTempPath(),"powpack-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);string wbf=Path.Combine(dir,"own.xlsx");File.WriteAllBytes(wbf,PowWorkbookForm.BuiltInTemplate());
    var vals=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase){{"Labor!J1",600.0},{"CMPD!F54",260.0}};string pack=Path.Combine(dir,"x.powsettings");PowWorkbookForm.WritePack(pack,PowWorkbookForm.ProjectXml(vals,"rate settings"),wbf);
    byte[] wbb;string ext;var back=PowWorkbookForm.ReadPack(pack,out wbb,out ext);Check(back.Count==2&&(double)back["Labor!J1"]==600&&wbb!=null&&wbb.Length==new FileInfo(wbf).Length&&ext==".xlsx","POW settings file keeps the rate settings and the workbook");
    var fresh=WbBook.Load(new MemoryStream(PowWorkbookForm.BuiltInTemplate()));PowRateLinks.Apply(fresh);int ap=PowWorkbookForm.ApplyRateSettings(fresh,back);var fc=new WbCalc(fresh);WbCalc.RunWithLargeStack(()=>fc.CalculateAll());
    Check(ap==2&&N(V(fresh,fc,"Labor",1,10))==600,"imported rate settings laid over the template ("+ap+")");try{Directory.Delete(dir,true);}catch(IOException){} }
  /* plumbing fittings: one % per system, typed in the DUPA quantity; template slips fixed */
  { WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});Console.WriteLine("fittings lines: "+rep.Fittings+"; template formula fixes: "+rep.Fixed);
    foreach(var kv in new[]{Tuple.Create("1002(2)a3",10.0),Tuple.Create("1002(2)h3",10.0),Tuple.Create("1002(3)a",20.0),Tuple.Create("1001(1)b3",30.0),Tuple.Create("1001(1)a1",35.0),Tuple.Create("1602(4)",10.0)}){
     double i51=N(V(pow,pc,kv.Item1,51,9)),i52=N(V(pow,pc,kv.Item1,52,9));string lbl=Convert.ToString(V(pow,pc,kv.Item1,52,3));
     Console.WriteLine("  "+kv.Item1+": "+lbl+" = "+i52+" of pipes "+i51);
     Check(N(V(pow,pc,kv.Item1,52,7))==kv.Item2&&"%".Equals(V(pow,pc,kv.Item1,52,6))&&Math.Abs(i52-Math.Round(i51*kv.Item2/100,2))<=0.011,kv.Item1+" fittings "+kv.Item2+" %");
     if(kv.Item1!="1602(4)")Check(lbl.StartsWith("Fittings ("+kv.Item2+"% "),kv.Item1+" label follows the %");}
    var ppr=pow.Sheet("1002(24) - PPR");double sum=0;string fl=null;for(int r=51;r<=75;r++){var x=V(pow,pc,"1002(24) - PPR",r,9);if(x is double)sum+=(double)x;var c=Convert.ToString(V(pow,pc,"1002(24) - PPR",r,3));if(c.StartsWith("Fittings"))fl=c+" = "+x;}
    Console.WriteLine("  1002(24) - PPR: "+fl+"; material "+V(pow,pc,"1002(24) - PPR",76,9));
    Check(fl!=null&&fl.StartsWith("Fittings (10% "),"1002(24) - PPR has a fittings line");Check(Math.Abs(N(V(pow,pc,"1002(24) - PPR",76,9))-Math.Round(sum,2))<0.011,"1002(24) - PPR material subtotal includes its first line");
    foreach(var n in new[]{"1100(10)","1101(33)"})Check(N(V(pow,pc,n,76,9))>=N(V(pow,pc,n,51,9)),n+" material subtotal includes its first line ("+V(pow,pc,n,51,9)+" / "+V(pow,pc,n,76,9)+")");
    var ga=pow.Sheet("1002(2)a3").Get(52,7);ga.Cached=15.0;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});
    Check(Math.Abs(N(V(pow,pc,"1002(2)a3",52,9))-Math.Round(N(V(pow,pc,"1002(2)a3",51,9))*0.15,2))<=0.011&&Convert.ToString(V(pow,pc,"1002(2)a3",52,3)).StartsWith("Fittings (15% "),"fittings % is an input");
    ga.Cached=10.0;WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});
    var again=PowRateLinks.Apply(pow);Check(again.Fittings==0&&again.Fixed==0,"a second load changes nothing"); }
  /* Pick rate (owner, 4 December 2026): a name picked for a DUPA row links its unit cost to that name */
  { Check(PowRateLinks.PartOf(d,53)==3&&PowRateLinks.PartOf(d,23)==1&&PowRateLinks.PartOf(d,18)==0,"row parts: material / labor / none");
    var c53=d.Get(53,3);object old=c53.Cached;c53.Cached="Fuel Diesel";Check(PowRateLinks.Relink(pow,d,53),"picked material relinked");WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});
    int pcl=cm.ColumnIndex("PRICE");Check(N(V(pow,pc,"900(1)c",53,8))==N(pc.CellValue(cs,dr,pcl))&&Math.Abs(N(V(pow,pc,"900(1)c",53,9))-N(V(pow,pc,"900(1)c",53,7))*N(V(pow,pc,"900(1)c",53,8)))<=0.011,"unit cost follows the picked CMPD material ("+V(pow,pc,"900(1)c",53,8)+" / CMPD row "+dr+" "+pc.CellValue(cs,dr,pcl)+", H53 "+d.Get(53,8).Formula+")");
    int fr=PowRateLinks.FirstFreeRow(d,3);Check(fr>53&&PowRateLinks.BlockOf(d,fr)==3&&PowRateLinks.IsFreeRow(d,fr)&&!PowRateLinks.IsFreeRow(d,53),"first empty material row of 900(1)c ("+fr+")");
    var h0=d.GetOrAdd(fr,8);var i0=d.GetOrAdd(fr,9);string hf=h0.Formula,iF=i0.Formula;object hc=h0.Cached,ic=i0.Cached;d.GetOrAdd(fr,3).Cached="Fuel Diesel";d.GetOrAdd(fr,7).Cached=2.0;Check(PowRateLinks.Relink(pow,d,fr),"added material linked");WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();});Check(Math.Abs(N(V(pow,pc,"900(1)c",fr,9))-2*N(pc.CellValue(cs,dr,pcl)))<=0.011,"added material amount = qty x CMPD price");
    d.GetOrAdd(fr,3).Cached=null;d.GetOrAdd(fr,7).Cached=null;h0.Formula=hf;h0.Ast=null;h0.State=0;h0.Value=null;h0.Cached=hc;i0.Formula=iF;i0.Ast=null;i0.State=0;i0.Value=null;i0.Cached=ic;
    c53.Cached="No such material";Check(!PowRateLinks.Relink(pow,d,53),"a name not in CMPD is not linked");c53.Cached=old;PowRateLinks.Relink(pow,d,53);WbCalc.RunWithLargeStack(()=>{pc.Reset();pc.CalculateAll();}); }
  /* Goal Seek */
  var g=GoalSeek.Seek(x=>3*x+2,1,20);Check(g.Found&&Math.Abs(g.X-6)<1e-3,"linear goal seek");
  g=GoalSeek.Seek(x=>x*x,1,2);Check(g.Found&&Math.Abs(g.Value-2)<=0.001,"quadratic goal seek ("+g.X+")");
  g=GoalSeek.Seek(x=>Math.Round(x*1.12,2),100,500);Check(g.Found&&Math.Abs(g.Value-500)<=0.001,"rounded formula ("+g.X+", "+g.Value+")");
  g=GoalSeek.Seek(x=>x*x,1,-4);Check(!g.Found,"no solution reported for x^2 = -4");
  WbSheet ps;int pr,pcc;Check(GoalSeek.ParseRef(pow,null,"'900(1)c'!$E$18",out ps,out pr,out pcc)&&ps==d&&pr==18&&pcc==5,"quoted sheet reference");Check(GoalSeek.ParseRef(pow,d,"l19",out ps,out pr,out pcc)&&ps==d&&pcc==12,"A1 on the current sheet");Check(!GoalSeek.ParseRef(pow,d,"Nope!A1",out ps,out pr,out pcc),"unknown sheet refused");
  var e18=d.Get(18,5);object keep=e18.Cached;int calls=0;sw.Restart();GoalSeekResult res=null;
  WbCalc.RunWithLargeStack(()=>{res=GoalSeek.Seek(x=>{calls++;e18.Cached=x;pc.Reset();pc.CalculateAll();return N(pc.CellValue(d,19,12));},N(keep),7000);});e18.Cached=keep;
  Check(res.Found&&Math.Abs(res.Value-7000)<=0.001,"900(1)c unit cost 7000 by changing the output per hour: E18 = "+res.X+" ("+calls+" recalculations, "+sw.ElapsedMilliseconds+" ms)");
  Console.WriteLine("PowRateLinksTests: "+checks+" checks passed");return 0;}
}
