using System;using System.Linq;using BeamScheduleFormatter;
/* STAAD period vs Method A and the PRINT STORY DRIFT factors (owner, 30 November 2026: "kapag nagload ako ng analysis icheck din yung period
   calculated ng staad icompare sa computation natin, icheck din yung allowable drift factor natin ... pati yung wind 0.0025 or 0.0020") */
static class StaadPeriodTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Near(double a,double b,string why){Check(Math.Abs(a-b)<1e-4,why+" ("+a+" vs "+b+")");}
 static void Main(){
  string anl="   78. PRINT STORY DRIFT\n   *********************************************************\n   *  TIME PERIOD FOR X 1997 UBC LOADING =    0.82107 SEC  *\n   *  SA/G PER 1997 UBC=   0.611, LOAD FACTOR= 1.000       *\n   *********************************************************\n"+
   "   *  TIME PERIOD FOR Z 1997 UBC LOADING =    0.61000 SEC  *\n";
  var lines=StaadPeriod.Read(anl);Check(lines.Count==2&&lines[0].Dir=="X"&&lines[1].Dir=="Z","two UBC period lines read");Near(lines[0].T,0.82107,"T in X");Check(lines[0].Kind=="UBC","UBC kind");
  /* Method A Ta = 0.55 s in Zone 4: limit 1.30 x 0.55 = 0.715 s; X is over it, Z is not */
  var rows=StaadPeriod.Check(lines,0.55,4);Check(rows.Count==2,"one row per direction");Near(rows[0].Limit,0.715,"Zone 4 limit 1.30 Ta");Check(rows[0].OverLimit&&!rows[1].OverLimit,"X over the limit, Z within");Near(rows[0].TUsed,0.715,"X uses the limit");Near(rows[1].TUsed,0.61,"Z uses STAAD's period");
  Near(StaadPeriod.CapFactor(2),1.40,"Zone 2: 1.40 Ta");
  /* modal analysis: the first modes */
  var modal=StaadPeriod.Read("            CALCULATED FREQUENCIES FOR LOAD CASE       1\n   MODE            FREQUENCY(CYCLES/SEC)         PERIOD(SEC)\n      1                       1.234                 0.81037\n      2                       1.500                 0.66667\n\n   MODE  ACCURACY\n");
  Check(modal.Count==2&&modal[0].Kind=="modal","modal periods read");Near(modal[0].T,0.81037,"first mode period");
  /* drift: 208.6.4.2 - 0.025 h below 0.7 s, 0.020 h from 0.7 s; STAAD's dS limit = limit / (0.7 R) */
  Near(StaadPeriod.SeismicFactor(0.5,8.5),0.025/(0.7*8.5),"T < 0.7 s: 0.025 / (0.7 R)");Near(StaadPeriod.SeismicFactor(0.8,8.5),0.020/(0.7*8.5),"T >= 0.7 s: 0.020 / (0.7 R)");Check(double.IsNaN(StaadPeriod.SeismicFactor(0.5,0)),"no R: no factor");
  /* PRINT STORY DRIFT with the factors */
  var prim=StaadCombinations.Parse("1 EQ+X\n2 EQ-X\n3 EQ+Z\n4 EQ-Z\n5 DL\n6 LL\n7 WL+X\n8 WL+Z");var s=new StaadCombinationSettings{Structure="A",SeismicDriftFactor=0.025/(0.7*8.5),SeismicDriftNote="T = 0.5 s",WindDriftFactor=0.002};
  var t=StaadCombinations.Staad(StaadCombinations.Build(prim,s),prim,s);
  Check(System.Text.RegularExpressions.Regex.IsMatch(t,@"LOAD LIST 1 TO 4\nPRINT STORY DRIFT 0\.0042\b"),"EQ cases: PRINT STORY DRIFT 0.0042\n"+t);
  Check(System.Text.RegularExpressions.Regex.IsMatch(t,@"allowable h/500\nLOAD LIST 5\d\d\d.*\nPRINT STORY DRIFT 0\.002\b"),"wind drift combinations: PRINT STORY DRIFT 0.002");
  Console.WriteLine("StaadPeriodTests passed: "+checks+" checks");}
}
