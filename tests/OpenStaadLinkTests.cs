using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* "From open STAAD" (owner, 5 December 2026). OpenSTAAD itself needs STAAD.Pro on Windows; the test feeds the model paths and the selection
   through OpenStaadLink.Source and checks that the saved .std / .ANL are read, converted and filtered. Made-up model and results. */
static class OpenStaadLinkTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  string dir=Path.Combine(Path.GetTempPath(),"dtce-openstaad-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
  string std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 3 0; 4 6 3 0;\nMEMBER INCIDENCES\n1 1 3; 2 2 4; 3 3 4;\nMEMBER PROPERTY\n1 2 PRIS YD 0.4 ZD 0.4\n3 PRIS YD 0.5 ZD 0.3\nSUPPORTS\n1 2 FIXED\n"+
   "LOAD 1 LOADTYPE DEAD TITLE DL\nLOAD 2 LOADTYPE LIVE TITLE LL\nLOAD COMBINATION 1001 1.2DL+1.6LL\n1 1.2 2 1.6\nLOAD COMBINATION 2001 DL+LL\n1 1.0 2 1.0\nFINISH\n";
  string anl="  SUPPORT REACTIONS -UNIT KN   METE      STRUCTURE TYPE = SPACE\n  -----------------\n  JOINT  LOAD   FORCE-X   FORCE-Y   FORCE-Z     MOM-X     MOM-Y     MOM Z\n\n"+
   "      1  1001     10.00   240.00      5.00     20.00      0.00     15.00\n         2001      6.00   170.00      3.00     12.00      0.00     10.00\n"+
   "      2  1001      1.00    90.00      1.00      1.00      0.00      2.00\n         2001      1.00    60.00      1.00      1.00      0.00      2.00\n\n"+
   "   MEMBER END FORCES    STRUCTURE TYPE = SPACE\n   -----------------\n   ALL UNITS ARE -- KN   METE\n\n   MEMBER  LOAD  JT     AXIAL   SHEAR-Y  SHEAR-Z   TORSION     MOM-Y      MOM-Z\n\n"+
   "      3  1001     3      0.00     80.00      0.00      0.00      0.00     60.00\n                  4      0.00    -80.00      0.00      0.00      0.00    -60.00\n"+
   "         2001     3      0.00     55.00      0.00      0.00      0.00     40.00\n                  4      0.00    -55.00      0.00      0.00      0.00    -40.00\n"+
   "      1  1001     1    300.00      5.00      0.00      0.00      0.00     10.00\n                  3   -300.00     -5.00      0.00      0.00      0.00      5.00\n"+
   "\n ************** END OF LATEST ANALYSIS RESULT **************\n";
  string stdPath=Path.Combine(dir,"Frame.std"),anlPath=Path.Combine(dir,"Frame.anl");File.WriteAllText(stdPath,std);File.WriteAllText(anlPath,anl);
  File.SetLastWriteTimeUtc(stdPath,DateTime.UtcNow.AddMinutes(-5));File.SetLastWriteTimeUtc(anlPath,DateTime.UtcNow);
  OpenStaadLink.Source=()=>new StaadLive{StdPath=stdPath,Beams=new[]{3},Nodes=new[]{1}};
  var live=OpenStaadLink.Read();
  Check(live.StdText.Contains("JOINT COORDINATES")&&live.HasAnl&&live.AnlPath==anlPath&&live.Notes.Count==0,"saved .std and the .ANL beside it read, no notes ("+string.Join(" | ",live.Notes)+")");
  string note;var rx=OpenStaadLink.ReactionsTable(live.AnlText,live.Nodes,out note);var rl=rx.Trim().Split('\n');
  Check(note==""&&rl.Length==3&&rl[1].StartsWith("1\t1001\t10\t240\t")&&rl[2].StartsWith("1\t2001\t"),"reactions of the selected node only, kN ("+note+")");
  var all=OpenStaadLink.ReactionsTable(live.AnlText,null,out note);Check(all.Trim().Split('\n').Length==5,"all supports when none selected");
  var fac=OpenStaadLink.FactoredCases(live.StdText);Check(fac.SetEquals(new[]{"1001"}),"factored = 1001 ("+string.Join(",",fac)+")");
  var only=OpenStaadLink.OnlyCases(all,1,fac).Trim().Split('\n');Check(only.Length==3&&only.Skip(1).All(l=>l.Split('\t')[1]=="1001"),"only the factored cases kept");
  var ef=OpenStaadLink.EndForcesTable(live.AnlText,live.Beams,out note);var el=ef.Trim().Split('\n');
  Check(note==""&&el.Length==5&&el.Skip(1).All(l=>l.StartsWith("3\t")),"end forces of the selected member only ("+note+" / "+el.Length+")");
  Check(el.Any(l=>l.StartsWith("3\t1001\t3\t")&&l.Contains("\t80\t")&&l.TrimEnd().EndsWith("\t60")),"member 3 end at joint 3: Fy 80, Mz 60");
  /* units */
  double f,ln;Check(OpenStaadLink.Units("   ALL UNITS ARE -- KIP  FEET\n",0,out f,out ln)&&Math.Abs(f-4.4482216152605)<1e-9&&Math.Abs(ln-0.3048)<1e-12,"KIP FEET");
  Check(OpenStaadLink.Units("  SUPPORT REACTIONS -UNIT KN   MMS \n",3,out f,out ln)&&f==1&&ln==0.001,"-UNIT KN MMS header");
  Check(!OpenStaadLink.Units("no units here",0,out f,out ln),"no units found");
  string kipAnl=anl.Replace("-UNIT KN   METE","-UNIT KIP  FEET");var kt=OpenStaadLink.ReactionsTable(kipAnl,new[]{2},out note).Trim().Split('\n');
  Check(kt.Length==3&&Math.Abs(double.Parse(kt[1].Split('\t')[3],System.Globalization.CultureInfo.InvariantCulture)-90*4.4482216152605)<1e-3&&
   Math.Abs(double.Parse(kt[1].Split('\t')[7],System.Globalization.CultureInfo.InvariantCulture)-2*4.4482216152605*0.3048)<1e-3,"KIP / FEET reactions converted to kN, kN·m");
  /* notes */
  File.SetLastWriteTimeUtc(anlPath,DateTime.UtcNow.AddMinutes(-10));live=OpenStaadLink.Read();Check(live.Notes.Any(n=>n.Contains("older")),"stale .ANL noted");
  File.Delete(anlPath);live=OpenStaadLink.Read();Check(!live.HasAnl&&live.Notes.Any(n=>n.Contains("No .ANL")),"missing .ANL noted");
  Check(OpenStaadLink.ReactionsTable("nothing",null,out note)==""&&note.Contains("SUPPORT REACTIONS"),"no reactions block explained");
  Check(OpenStaadLink.EndForcesTable("nothing",null,out note)==""&&note.Contains("MEMBER END FORCES"),"no end forces block explained");
  OpenStaadLink.Source=()=>new StaadLive{StdPath=Path.Combine(dir,"Missing.std")};bool threw=false;try{OpenStaadLink.Read();}catch(Exception ex){threw=ex.Message.Contains("not found");}Check(threw,"unsaved model reported");
  Check(!OpenStaadLink.ZUp(std),"Y up model");
  }finally{OpenStaadLink.Source=null;try{Directory.Delete(dir,true);}catch(Exception){}}
  Console.WriteLine("OpenStaadLinkTests: "+checks+" checks passed");}
}
