using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Globalization;using System.Windows.Forms;using BeamScheduleFormatter;
/* OpenSTAAD results and write-back (owner, 5 December 2026: "Gawin mo yung dalawa"). OpenSTAAD itself needs STAAD.Pro on Windows: the results
   come from a fake IStaadResults, the write-back is checked on the merge of the .std text. Made-up model. */
static class OpenStaadWriteTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 sealed class Fake:IStaadResults {public bool Available{get{return true;}}public int calls;
  public int[] SupportNodes(){return new[]{1,2};}
  public double[] EndForces(int m,int e,int lc){calls++;return new[]{100.0*m+lc,(e==0?1:-1)*(10.0+lc),0,0,0,(e==0?1:-1)*(20.0+lc)};}
  public double[] Reaction(int n,int lc){calls++;return new[]{1.0,50.0*n+lc,2.0,3.0,0,4.0};}
  public double[] Displacement(int n,int lc){calls++;return new[]{0.001*n,0,-0.002*lc,0,0,0};}}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  string dir=Path.Combine(Path.GetTempPath(),"dtce-openstaad-w-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
  string std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 3 0; 4 6 3 0;\nMEMBER INCIDENCES\n1 1 3; 2 2 4; 3 3 4;\nUNIT MMS KN\nMEMBER PROPERTY\n1 2 PRIS YD 400 ZD 400\n3 PRIS YD 500 ZD 300\nUNIT METER KN\nSUPPORTS\n1 2 FIXED\n"+
   "DEFINE REFERENCE LOADS\nLOAD R1 LOADTYPE DEAD TITLE DL\nSELFWEIGHT Y -1\nLOAD R2 LOADTYPE LIVE TITLE LL\nMEMBER LOAD\n3 UNI GY -10\nEND DEFINE REFERENCE LOADS\n"+
   "LOAD 1 LOADTYPE DEAD TITLE DL\nREFERENCE LOAD\nR1 1.0\nLOAD 2 LOADTYPE LIVE TITLE LL\nREFERENCE LOAD\nR2 1.0\nLOAD COMBINATION 1001 1.2DL+1.6LL\n1 1.2 2 1.6\nPERFORM ANALYSIS\n"+
   "LOAD LIST 1001\nSTART CONCRETE DESIGN\nCODE ACI\nDESIGN BEAM 3\nEND CONCRETE DESIGN\nFINISH\n";
  /* ---------- results from STAAD (no PRINT in the .ANL) ---------- */
  string stdPath=Path.Combine(dir,"Frame.std");File.WriteAllText(stdPath,std);
  var fake=new Fake();OpenStaadLink.Source=()=>new StaadLive{StdPath=stdPath};OpenStaadLink.Results=()=>fake;
  var live=OpenStaadLink.Read();
  Check(live.Direct&&live.HasAnl&&File.Exists(live.AnlPath)&&live.Notes.Any(n=>n.Contains("Read from STAAD.Pro")),"no .ANL: results read from STAAD ("+string.Join(" | ",live.Notes)+")");
  Check(!live.Notes.Any(n=>n.Contains("No .ANL")),"the missing .ANL note is replaced");
  string note;var rx=OpenStaadLink.ReactionsTable(live.AnlText,new[]{2},out note).Trim().Split('\n');
  Check(note==""&&rx.Length==4&&rx[1].StartsWith("2\t1\t1\t101\t")&&rx.Any(l=>l.StartsWith("2\t1001\t1\t1101\t")),"reactions of node 2, every case, in kN ("+note+" / "+rx.Length+")");
  var ef=OpenStaadLink.EndForcesTable(live.AnlText,new[]{3},out note).Trim().Split('\n');
  Check(note==""&&ef.Length==5&&ef.Any(l=>l.StartsWith("3\t1\t3\t301\t11\t"))&&ef.Any(l=>l.StartsWith("3\t2\t4\t302\t-12\t")),"end forces at the member's own joints, primary cases only without a selection ("+note+")");
  Check(!ef.Any(l=>l.Split('\t')[1]=="1001")&&live.Notes.Any(n=>n.Contains("select members")),"combinations left out without a selection, and said so");
  var d=TorsionAmplification.ReadDisplacements(live.AnlText);Check(d.ContainsKey("4|2")&&Math.Abs(d["4|2"][0]-0.4)<1e-9&&Math.Abs(d["4|2"][2]+0.4)<1e-9,"displacements in cm (0.004 m = 0.4)");
  var rf=RedundancyFactor.ReadForces(live.AnlText,RedundancyFactor.ReadModel(std));Check(rf.ContainsKey("1|1|1")&&rf.ContainsKey("1|1|3")&&Math.Abs(rf["1|1|3"][5]+21)<1e-9,"the rho reader reads the forces");
  /* with a selection: the combinations too */
  OpenStaadLink.Source=()=>new StaadLive{StdPath=stdPath,Beams=new[]{3}};live=OpenStaadLink.Read();ef=OpenStaadLink.EndForcesTable(live.AnlText,new[]{3},out note).Trim().Split('\n');
  Check(ef.Any(l=>l.StartsWith("3\t1001\t3\t1301\t")),"selected member: combinations included");
  /* a current .ANL with reactions: only the missing blocks come from STAAD */
  string anlPath=Path.Combine(dir,"Frame.anl");File.WriteAllText(anlPath,"  SUPPORT REACTIONS -UNIT KN   METE      STRUCTURE TYPE = SPACE\n  JOINT  LOAD   FORCE-X   FORCE-Y   FORCE-Z     MOM-X     MOM-Y     MOM Z\n      1     1      7.00   777.00      0.00      0.00      0.00      0.00\n");
  File.SetLastWriteTimeUtc(stdPath,DateTime.UtcNow.AddMinutes(-5));File.SetLastWriteTimeUtc(anlPath,DateTime.UtcNow);
  OpenStaadLink.Source=()=>new StaadLive{StdPath=stdPath};live=OpenStaadLink.Read();
  rx=OpenStaadLink.ReactionsTable(live.AnlText,new[]{1},out note).Trim().Split('\n');
  Check(rx.Length==2&&rx[1].StartsWith("1\t1\t7\t777\t")&&OpenStaadLink.EndForcesTable(live.AnlText,null,out note)!="","reactions kept from the .ANL, forces added from STAAD");
  /* a stale .ANL is not used */
  File.SetLastWriteTimeUtc(anlPath,DateTime.UtcNow.AddMinutes(-10));live=OpenStaadLink.Read();rx=OpenStaadLink.ReactionsTable(live.AnlText,new[]{1},out note).Trim().Split('\n');
  Check(live.Stale&&rx.Any(l=>l.StartsWith("1\t1\t1\t51\t"))&&!rx.Any(l=>l.Contains("\t777\t"))&&live.Notes.Any(n=>n.Contains("not used")),"stale .ANL replaced by the results of STAAD");
  OpenStaadLink.Results=null;OpenStaadLink.Source=null;
  /* SUPPORTS of the .std when STAAD does not list them */
  var sp=OpenStaadResults.Supports("SUPPORTS\n1 TO 3 FIXED\n7 PINNED\n9 FIXED BUT FX MZ\nLOAD 1\n",null);Check(sp.SequenceEqual(new[]{1,2,3,7,9}),"SUPPORTS list read ("+string.Join(",",sp)+")");

  /* ---------- write-back: merge of the .std ---------- */
  string ubc="UNIT METER KN\nDEFINE UBC LOAD\nZONE 0.4 I 1 RWX 8.5 RWZ 8.5 STYP 4 NA 1 NV 1\nSELFWEIGHT 1\nREFERENCE LOAD Y\nR1 1.0\n* UNIT METER KN set above: restore the model's units (UNIT ...) after this block if the input uses other units";
  var r=OpenStaadWrite.Merge(std,StaadBlock.Ubc,ubc);var t=r.Text;
  Check(r.Added&&t.IndexOf("DEFINE UBC LOAD")>t.IndexOf("END DEFINE REFERENCE LOADS")&&t.IndexOf("DEFINE UBC LOAD")<t.IndexOf("LOAD 1 LOADTYPE"),"DEFINE UBC LOAD added after the reference loads, before LOAD 1");
  Check(!t.Contains("UNIT METER KN set above")&&t.Contains("<<< DTCE Tool Kit: DEFINE UBC LOAD")&&t.Contains(">>> DTCE Tool Kit: DEFINE UBC LOAD end"),"markers, no restore comment");
  var r2=OpenStaadWrite.Merge(t,StaadBlock.Ubc,ubc.Replace("ZONE 0.4","ZONE 0.2"));Check(!r2.Added&&Count(r2.Text,"DEFINE UBC LOAD\r\n")==1&&r2.Text.Contains("ZONE 0.2")&&!r2.Text.Contains("ZONE 0.4"),"second write replaces the marked block");
  string wind="* INT in kN/m2, HEIG in m: the STAAD input must be in METER KN\nDEFINE WIND LOAD\nTYPE 1 WIND WW+X\nINT 0.8 1.0 HEIG 3 6\n";
  t=OpenStaadWrite.Merge(r2.Text,StaadBlock.Wind,wind).Text;Check(t.IndexOf("DEFINE WIND LOAD")>t.IndexOf("DEFINE UBC LOAD")&&t.IndexOf("DEFINE WIND LOAD")<t.IndexOf("LOAD 1 LOADTYPE"),"DEFINE WIND LOAD after DEFINE UBC LOAD, before the loads");
  /* native blocks without markers are replaced */
  string native=std.Replace("LOAD 1 LOADTYPE DEAD","DEFINE WIND LOAD\nTYPE 1\nINT 0.5 0.5 HEIG 0 10\nTYPE 2\nINT 0.6 0.6 HEIG 0 10\n* my comment\nLOAD 1 LOADTYPE DEAD");
  r=OpenStaadWrite.Merge(native,StaadBlock.Wind,wind);Check(!r.Added&&r.Old.Contains("TYPE 2")&&!r.Old.Contains("my comment")&&r.Text.Contains("* my comment")&&!r.Text.Contains("INT 0.5"),"model's DEFINE WIND LOAD replaced, its next comment kept");
  /* FLOOR DIAPHRAGM after SUPPORTS, DEPENDENT lines removed */
  string fd="UNIT METER\nFLOOR DIAPHRAGM\nDIA 1 TYPE RIG HEI 3\nBASE 0\nCHECK SOFT STORY ASCE7\n* back to the model's length unit\nUNIT METER";
  string dep=std.Replace("1 2 FIXED\n","1 2 FIXED\nDEPENDENT ZX CONTROL 3 JOINT 4\n");
  r=OpenStaadWrite.Merge(dep,StaadBlock.FloorDiaphragm,fd);t=r.Text;Check(!t.Contains("DEPENDENT ZX")&&t.IndexOf("FLOOR DIAPHRAGM")>t.IndexOf("1 2 FIXED")&&t.IndexOf("FLOOR DIAPHRAGM")<t.IndexOf("DEFINE REFERENCE LOADS"),"FLOOR DIAPHRAGM in place of the DEPENDENT lines, after the supports");
  /* MEMBER OFFSET before SUPPORTS; the units restated */
  string off="UNIT METER\nMEMBER OFFSET\n3 START 0 -0.25 0\n3 END 0 -0.25 0";
  r=OpenStaadWrite.Merge(std,StaadBlock.MemberOffset,off);t=r.Text;int o=t.IndexOf("\nMEMBER OFFSET")+1;Check(r.Added&&o>t.IndexOf("3 PRIS YD")&&o<t.IndexOf("SUPPORTS"),"MEMBER OFFSET before SUPPORTS");
  Check(!t.Substring(o).Split('\n').Take(6).Any(x=>x.Trim().StartsWith("UNIT ")),"no UNIT restated when the units did not change");
  t=OpenStaadWrite.Merge(std.Replace("UNIT METER KN\nSUPPORTS","UNIT MMS KN\nSUPPORTS"),StaadBlock.MemberOffset,off).Text;o=t.IndexOf("\nMEMBER OFFSET")+1;
  Check(t.Substring(o).Split('\n').Take(6).Any(x=>x.Trim()=="UNIT MMS KN")&&t.IndexOf("UNIT MMS KN",o)<t.IndexOf("SUPPORTS"),"model units (MMS KN) restated after the offsets");
  try{OpenStaadWrite.Merge(std,StaadBlock.MemberOffset,"MEMBER OFFSET\n99 START 0 -0.2 0");Check(false,"offsets of another model refused");}catch(Exception ex){Check(ex.Message.Contains("99"),"offsets of another model refused");}
  /* the loads: from LOAD 1 to the design commands; LOAD LIST before the design kept */
  string loads="* ---- PRIMARY LOAD CASES ----\nLOAD 1 LOADTYPE DEAD TITLE DL\nREFERENCE LOAD\nR1 1.0\nLOAD 2 LOADTYPE LIVE TITLE LL1\nREFERENCE LOAD\nR2 1.0\nLOAD 3 LOADTYPE SEISMIC-H TITLE EQ+X\nUBC LOAD X 1\nLOAD COMBINATION 1001 1.2D+1.6L\n1 1.2 2 1.6\nPERFORM ANALYSIS\nPRINT SUPPORT REACTION ALL";
  r=OpenStaadWrite.Merge(std,StaadBlock.Loads,loads);t=r.Text;
  Check(!r.Added&&r.Old.Contains("LOAD COMBINATION 1001 1.2DL+1.6LL")&&!r.Old.Contains("LOAD LIST 1001")&&t.Contains("LOAD LIST 1001\r\nSTART CONCRETE DESIGN")&&t.Contains("TITLE LL1"),"loads replaced up to the design part, its LOAD LIST kept");
  Check(t.Contains("END DEFINE REFERENCE LOADS")&&Count(t,"LOAD R1")==1,"DEFINE REFERENCE LOADS kept");
  Check(r.Warnings.Any(w=>w.Contains("DEFINE UBC LOAD")),"warns: UBC LOAD without DEFINE UBC LOAD");
  var rb=OpenStaadWrite.Merge(OpenStaadWrite.Merge(std,StaadBlock.Ubc,ubc).Text,StaadBlock.Loads,loads);Check(!rb.Warnings.Any(),"no warning once DEFINE UBC LOAD is there ("+string.Join(" | ",rb.Warnings)+")");
  var rr=OpenStaadWrite.Merge(rb.Text,StaadBlock.Loads,loads.Replace("R2 1.0","R7 1.0"));Check(rr.Warnings.Any(w=>w.Contains("R7"))&&Count(rr.Text,"LOAD COMBINATION 1001")==1,"second write replaces the marked loads; undefined reference load R7 noted");
  try{OpenStaadWrite.Merge(std,StaadBlock.Loads,loads.Replace("REFERENCE LOAD\nR1 1.0","* add the dead loads here (self weight, floor / member dead loads)"));Check(false,"placeholder refused");}catch(Exception ex){Check(ex.Message.Contains("remove the loads"),"loads with a placeholder refused");}
  /* units: loads written where the model is in MMS */
  string mms=std.Replace("UNIT METER KN\nSUPPORTS","UNIT MMS KN\nSUPPORTS");t=OpenStaadWrite.Merge(mms,StaadBlock.Loads,loads).Text;
  int a=t.IndexOf("LOAD 1 LOADTYPE");Check(t.LastIndexOf("UNIT METER KN",a)>t.LastIndexOf("UNIT MMS KN",a)&&t.IndexOf("UNIT MMS KN",a)>a&&t.IndexOf("UNIT MMS KN",a)<t.IndexOf("START CONCRETE DESIGN"),"METER KN set for the loads, MMS KN restored before the design");
  /* nothing to write */
  try{OpenStaadWrite.Merge(std,StaadBlock.Wind,"  ");Check(false,"empty");}catch(Exception){Check(true,"empty block refused");}
  /* the preview text */
  var s=OpenStaadWrite.Summary(StaadBlock.Loads,stdPath,OpenStaadWrite.Merge(std,StaadBlock.Loads,loads),false);Check(s.Contains("did not save")&&s.Contains("---- REMOVED ----")&&s.Contains("backup"),"preview lists the change");
  }finally{try{Directory.Delete(dir,true);}catch(Exception){}}
  Console.WriteLine("OpenStaadWriteTests: "+checks+" checks passed");}
 static int Count(string s,string x){int n=0,i=0;while((i=s.IndexOf(x,i,StringComparison.Ordinal))>=0){n++;i+=x.Length;}return n;}
}
