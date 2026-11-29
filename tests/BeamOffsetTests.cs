using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* Beam Offsets (STAAD) workspace (owner, 29 November 2026) */
static class BeamOffsetTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 const string Std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 8; 4 6 0 8;\n5 0 4 0; 6 6 4 0; 7 0 4 8; 8 6 4 8;\nMEMBER INCIDENCES\n1 5 6; 2 7 8; 3 5 7; 4 6 8;\n5 1 5; 6 2 6; 7 3 7; 8 4 8;\nMEMBER PROPERTY AMERICAN\n1 TO 4 PRIS YD 0.5 ZD 0.3\n5 TO 8 PRIS YD 0.4 ZD 0.4\nFINISH\n";
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  StaadModel m;List<string> notes;var beams=BeamOffsets.Beams(Std,out m,out notes);Check(beams.Count==4&&notes.Count==0,"four beams, sections read");
  var b1=beams.First(b=>b.No==1);Check(Math.Abs(b1.Yd-0.5)<1e-9&&Math.Abs(b1.StartCol-0.2)<1e-9&&Math.Abs(b1.EndCol-0.2)<1e-9,"beam 1: depth 0.5, column half 0.2 at both ends");
  BeamOffsets.Compute(beams,m,new OffsetOptions());
  /* top of beam at the floor: y -0.25; rigid ends: +0.2 at START, -0.2 at END along X */
  Check(BeamOffsets.F(b1.Start[0])=="0.2"&&BeamOffsets.F(b1.Start[1])=="-0.25"&&BeamOffsets.F(b1.End[0])=="-0.2"&&BeamOffsets.F(b1.End[1])=="-0.25","beam 1 offsets ("+string.Join(" ",b1.Start)+" / "+string.Join(" ",b1.End)+")");
  var b3=beams.First(b=>b.No==3);Check(BeamOffsets.F(b3.Start[2])=="0.2"&&BeamOffsets.F(b3.End[2])=="-0.2","beam 3 along Z: rigid ends along Z");
  /* eccentric, automatic side: beam 1 (z = 0) moves to -Z by 0.2 - 0.15 = 0.05, flush with the column outer face */
  b1.Eccentric=true;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b1.Start[2])=="-0.05"&&BeamOffsets.F(b1.End[2])=="-0.05","eccentric edge beam moves outside by 0.05 ("+BeamOffsets.F(b1.Start[2])+")");
  var b2=beams.First(b=>b.No==2);b2.Eccentric=true;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b2.Start[2])=="0.05","the opposite edge beam moves to +Z");
  string t=BeamOffsets.Staad(beams);Check(t.Contains("MEMBER OFFSET")&&t.Contains(" START 0.2 -0.25 0")&&t.Contains("1 START 0.2 -0.25 -0.05"),"MEMBER OFFSET lines ("+t.Replace("\n"," | ")+")");
  var off=BeamOffsets.Beams(Std,out m,out notes);BeamOffsets.Compute(off,m,new OffsetOptions{TopFlush=false,RigidEnds=false});Check(BeamOffsets.Staad(off).Split('\n').Count(l=>l.Contains("START")||l.Contains("END"))==0,"both options off: no offsets");
  /* both sides (owner: "pwede kasi sa magkabilang side"): beam 1 along +X, side +1 = +Z side, side -1 = -Z side */
  Check(BeamOffsets.SideName(m,b1,1)=="+Z side"&&BeamOffsets.SideName(m,b1,-1)=="-Z side"&&BeamOffsets.SideName(m,b3,1)=="-X side","sides named by the axis");
  b1.Side=1;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b1.Start[2])=="0.05","beam 1 made eccentric to the +Z side (inside face)");
  /* the window */
  var f=new BeamOffsetForm();f.Show();for(int i=0;i<10;i++)Application.DoEvents();f.ModelBox.Text=Std;f.Read();f.SetEccentric(new[]{1,2},0);Check(f.OutputText.Contains("MEMBER OFFSET")&&f.OutputText.Contains("-0.05"),"window: read, eccentric beams, MEMBER OFFSET text");f.Close();
  Console.WriteLine("BeamOffsetTests passed: "+checks+" checks");Environment.Exit(0);}
}
