using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* Beam Offsets (STAAD) workspace (owner, 29 November 2026) */
static class BeamOffsetTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 const string Std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 8; 4 6 0 8;\n5 0 4 0; 6 6 4 0; 7 0 4 8; 8 6 4 8;\nMEMBER INCIDENCES\n1 5 6; 2 7 8; 3 5 7; 4 6 8;\n5 1 5; 6 2 6; 7 3 7; 8 4 8;\nMEMBER PROPERTY AMERICAN\n1 TO 4 PRIS YD 0.5 ZD 0.3\n5 TO 8 PRIS YD 0.4 ZD 0.4\nFINISH\n";
 static System.Drawing.PointF Mid(BeamOffsetPlan p,OffsetBeam b){System.Drawing.PointF n1,n2;var o=p.Outline(b,out n1,out n2);return new System.Drawing.PointF((o[0].X+o[2].X)/2,(o[0].Y+o[2].Y)/2);}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  StaadModel m;List<string> notes;var beams=BeamOffsets.Beams(Std,out m,out notes);Check(beams.Count==4&&notes.Count==0,"four beams, sections read");
  var b1=beams.First(b=>b.No==1);Check(Math.Abs(b1.Yd-0.5)<1e-9&&Math.Abs(b1.StartCol-0.2)<1e-9&&Math.Abs(b1.EndCol-0.2)<1e-9,"beam 1: depth 0.5, column half 0.2 at both ends");
  BeamOffsets.Compute(beams,m,new OffsetOptions());
  /* top of beam at the floor: y -0.25; rigid ends: +0.2 at START, -0.2 at END along X */
  Check(BeamOffsets.F(b1.Start[0])=="0.2"&&BeamOffsets.F(b1.Start[1])=="-0.25"&&BeamOffsets.F(b1.End[0])=="-0.2"&&BeamOffsets.F(b1.End[1])=="-0.25","beam 1 offsets ("+string.Join(" ",b1.Start)+" / "+string.Join(" ",b1.End)+")");
  var b3=beams.First(b=>b.No==3);Check(BeamOffsets.F(b3.Start[2])=="0.2"&&BeamOffsets.F(b3.End[2])=="-0.2","beam 3 along Z: rigid ends along Z");
  /* eccentric to the chosen -Z side: beam 1 (z = 0) moves to -Z by 0.2 - 0.15 = 0.05, flush with the column outer face */
  b1.Eccentric=true;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b1.Start[2])=="0"&&b1.Note.Contains("choose the side"),"eccentric without a side: no offset, the note asks for the side");b1.Side=-1;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b1.Start[2])=="-0.05"&&BeamOffsets.F(b1.End[2])=="-0.05","eccentric edge beam moves outside by 0.05 ("+BeamOffsets.F(b1.Start[2])+")");
  var b2=beams.First(b=>b.No==2);b2.Eccentric=true;b2.Side=1;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b2.Start[2])=="0.05","the opposite edge beam moves to +Z");
  string t=BeamOffsets.Staad(beams);Check(t.Contains("MEMBER OFFSET")&&t.Contains(" START 0.2 -0.25 0")&&t.Contains("1 START 0.2 -0.25 -0.05"),"MEMBER OFFSET lines ("+t.Replace("\n"," | ")+")");
  /* 1 December 2026: the block states the coordinate unit of the model (the offsets are in it) and asks to restore the model's units after it */
  {string tu=BeamOffsets.Staad(beams,m);Check(tu.Contains("UNIT METER\nMEMBER OFFSET\n")&&!tu.Contains(" KN")&&tu.TrimEnd().Split('\n').Last()=="UNIT METER","MEMBER OFFSET block with its length unit and a real UNIT line at the end ("+tu.Replace("\n"," | ")+")");
   string mms=Std.Replace("UNIT METER KN\nJOINT","UNIT MMS KN\nJOINT").Replace("1 0 0 0; 2 6 0 0; 3 0 0 8; 4 6 0 8;\n5 0 4 0; 6 6 4 0; 7 0 4 8; 8 6 4 8;","1 0 0 0; 2 6000 0 0; 3 0 0 8000; 4 6000 0 8000;\n5 0 4000 0; 6 6000 4000 0; 7 0 4000 8000; 8 6000 4000 8000;").Replace("MEMBER PROPERTY AMERICAN","UNIT METER KN\nMEMBER PROPERTY AMERICAN");
   StaadModel mm;List<string> mn;var mb=BeamOffsets.Beams(mms,out mm,out mn);BeamOffsets.Compute(mb,mm,new OffsetOptions());string tm=BeamOffsets.Staad(mb,mm,mms);
   Check(Math.Abs(mm.ToMetre-0.001)<1e-12&&tm.Contains("UNIT MMS\nMEMBER OFFSET\n")&&tm.Contains(" START 200 -250 0"),"a model in MMS: UNIT MMS KN and the offsets in mm, sections given in METER ("+tm.Replace("\n"," | ")+")");
   Check(!BeamOffsets.Staad(beams).Contains("\nUNIT ")&&BeamOffsets.Staad(beams).Contains("add its UNIT line first"),"without the model: no UNIT line, a note to add it");
   /* 1 December 2026: the end restores the length unit in effect at the end of MEMBER PROPERTY (METER here, the coordinates in MMS) */
   Check(tm.TrimEnd().Split('\n').Last()=="UNIT METER"&&BeamOffsets.Units(mms).AfterProperties=="METER"&&BeamOffsets.Units(mms).BeforeCoordinates,"MMS coordinates, METER properties: UNIT MMS before, UNIT METER after ("+tm.Replace("\n"," | ")+")");
   string inProp=mms.Replace("UNIT METER KN\nMEMBER PROPERTY AMERICAN","MEMBER PROPERTY AMERICAN\nUNIT CM KN");Check(BeamOffsets.Units(inProp).AfterProperties=="CM","a UNIT line inside MEMBER PROPERTY counts");
   /* no UNIT line in the model: taken as metres and said so, no invented restore */
   string noUnit=Std.Replace("UNIT METER KN\n","");StaadModel nm;List<string> nn;var nb=BeamOffsets.Beams(noUnit,out nm,out nn);BeamOffsets.Compute(nb,nm,new OffsetOptions());string tn=BeamOffsets.Staad(nb,nm,noUnit);
   Check(!BeamOffsets.Units(noUnit).BeforeCoordinates&&tn.Contains("taken as metres")&&tn.Contains("UNIT METER\nMEMBER OFFSET\n")&&tn.Contains("no model UNIT line to restore")&&tn.Split('\n').Count(l=>l.StartsWith("UNIT"))==1,"no UNIT line: UNIT METER with the metres comment ("+tn.Replace("\n"," | ")+")");}
  var off=BeamOffsets.Beams(Std,out m,out notes);BeamOffsets.Compute(off,m,new OffsetOptions{TopFlush=false,RigidEnds=false});Check(BeamOffsets.Staad(off).Split('\n').Count(l=>l.Contains("START")||l.Contains("END"))==0,"both options off: no offsets");
  /* both sides (owner: "pwede kasi sa magkabilang side"): beam 1 along +X, side +1 = +Z side, side -1 = -Z side */
  Check(BeamOffsets.SideName(m,b1,1)=="+Z side"&&BeamOffsets.SideName(m,b1,-1)=="-Z side"&&BeamOffsets.SideName(m,b3,1)=="-X side","sides named by the axis");
  b1.Side=1;BeamOffsets.Compute(beams,m,new OffsetOptions());Check(BeamOffsets.F(b1.Start[2])=="0.05","beam 1 made eccentric to the +Z side (inside face)");
  /* crossing at a joint with no column, both lines running through (owner, 30 November 2026: "mali yung rigid end zones ng ibang beam"): the
     girders along Z (columns at z = 0 and 8) carry the secondary line along X at z = 4; the secondary is cut at the girder faces on both sides */
  {string xs="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 12 0 0; 4 0 0 8; 5 6 0 8; 6 12 0 8;\n11 0 4 0; 12 6 4 0; 13 12 4 0; 14 0 4 8; 15 6 4 8; 16 12 4 8; 21 0 4 4; 22 6 4 4; 23 12 4 4;\n"+
    "MEMBER INCIDENCES\n101 11 21; 102 21 14; 103 12 22; 104 22 15; 105 13 23; 106 23 16; 201 21 22; 202 22 23;\n1 1 11; 2 2 12; 3 3 13; 4 4 14; 5 5 15; 6 6 16;\n"+
    "MEMBER PROPERTY\n101 TO 106 PRIS YD 0.6 ZD 0.3\n201 202 PRIS YD 0.4 ZD 0.25\n1 TO 6 PRIS YD 0.4 ZD 0.4\nFINISH\n";
   StaadModel xm;List<string> xn;var xb=BeamOffsets.Beams(xs,out xm,out xn);BeamOffsets.Compute(xb,xm,new OffsetOptions());Func<int,OffsetBeam> B=no=>xb.First(x=>x.No==no);
   Check(BeamOffsets.F(B(201).End[0])=="-0.15"&&BeamOffsets.F(B(202).Start[0])=="0.15","secondary cut at the face of the girder it crosses ("+BeamOffsets.F(B(201).End[0])+", "+BeamOffsets.F(B(202).Start[0])+")");
   Check(BeamOffsets.F(B(201).Start[0])=="0.15"&&BeamOffsets.F(B(202).End[0])=="-0.15","and at the end girders");
   Check(BeamOffsets.F(B(103).End[2])=="0"&&BeamOffsets.F(B(104).Start[2])=="0","the girder through the crossing is not cut");
   Check(BeamOffsets.F(B(103).Start[2])=="0.2"&&BeamOffsets.F(B(104).End[2])=="-0.2","girder rigid ends at the column faces");}
  /* an L corner with no column (owner's plan, 30 November 2026): the cantilever 201 (from the column line) carries the edge beam 301 at joint 31;
     only the edge beam is cut at the cantilever face, the cantilever runs on to the joint */
  {string ls="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 11 0 4 0; 12 6 4 0; 31 -2 4 0; 32 -2 4 4; 3 0 0 4; 13 0 4 4;\n"+
    "MEMBER INCIDENCES\n101 11 12; 201 31 11; 301 31 32; 202 32 13; 102 11 13;\n1 1 11; 2 2 12; 3 3 13;\n"+
    "MEMBER PROPERTY\n101 102 PRIS YD 0.6 ZD 0.3\n201 202 PRIS YD 0.5 ZD 0.25\n301 PRIS YD 0.4 ZD 0.2\n1 TO 3 PRIS YD 0.4 ZD 0.4\nFINISH\n";
   StaadModel lm;List<string> ln;var lb=BeamOffsets.Beams(ls,out lm,out ln);BeamOffsets.Compute(lb,lm,new OffsetOptions());Func<int,OffsetBeam> L=no=>lb.First(x=>x.No==no);
   Check(BeamOffsets.F(L(201).Start[0])=="0"&&BeamOffsets.F(L(201).Start[2])=="0","the cantilever is not cut at the L corner ("+BeamOffsets.F(L(201).Start[0])+", "+BeamOffsets.F(L(201).Start[2])+")");
   Check(BeamOffsets.F(L(301).Start[2])=="0.125","the edge beam starts at the cantilever face (half of 0.25)");}
  /* eccentric straight runs (owner, 30 November 2026): two spans of one line with columns 0.50 and 0.40 at their outer ends, joined at a beam joint
     with no column; both eccentric to the same side - one offset for the run: smallest column (default), largest, each, or a chosen column */
  {string rs="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 0 0 8; 11 0 4 0; 12 0 4 8; 21 0 4 4; 22 6 4 4;\n"+
    "MEMBER INCIDENCES\n101 11 21; 102 21 12; 201 21 22;\n1 1 11; 2 2 12;\nMEMBER PROPERTY\n101 102 PRIS YD 0.6 ZD 0.3\n201 PRIS YD 0.4 ZD 0.25\n1 PRIS YD 0.5 ZD 0.5\n2 PRIS YD 0.4 ZD 0.4\nFINISH\n";
   StaadModel rm;List<string> rn;var rb=BeamOffsets.Beams(rs,out rm,out rn);Func<int,OffsetBeam> R=no=>rb.First(x=>x.No==no);
   R(101).Eccentric=true;R(101).Side=1;R(102).Eccentric=true;R(102).Side=1;
   BeamOffsets.Compute(rb,rm,new OffsetOptions());Check(Math.Abs(Math.Abs(R(101).Sx)-0.05)<1e-9&&Math.Abs(R(101).Sx-R(102).Sx)<1e-9,"run flush with the smallest column: both 0.20 - 0.15 = 0.05 ("+R(101).Sx+", "+R(102).Sx+")");
   BeamOffsets.Compute(rb,rm,new OffsetOptions{Run="Largest"});Check(Math.Abs(Math.Abs(R(101).Sx)-0.10)<1e-9&&Math.Abs(R(101).Sx-R(102).Sx)<1e-9,"run flush with the largest column: 0.10");
   BeamOffsets.Compute(rb,rm,new OffsetOptions{Run="Each"});Check(Math.Abs(Math.Abs(R(101).Sx)-0.10)<1e-9&&Math.Abs(Math.Abs(R(102).Sx)-0.05)<1e-9,"each span with its own column");
   R(101).FlushColumn=2;R(102).FlushColumn=2;BeamOffsets.Compute(rb,rm,new OffsetOptions{Run="Largest"});Check(Math.Abs(Math.Abs(R(101).Sx)-0.05)<1e-9&&Math.Abs(R(102).Sx-R(101).Sx)<1e-9&&R(101).Note.Contains("column 2"),"run flushed with the chosen column 2 (0.40)");
   Check(BeamOffsets.Runs(rb,rm).Count==1,"one straight run");}
  /* the window */
  var f=new BeamOffsetForm();f.Show();for(int i=0;i<10;i++)Application.DoEvents();{Func<Control,IEnumerable<Control>> all=null;all=c=>new[]{c}.Concat(c.Controls.Cast<Control>().SelectMany(x=>all(x)));var sides=all(f).OfType<Button>().Where(b=>b.Text=="+X"||b.Text=="-Z").ToList();Check(sides.Count==4,"the side buttons sit on the Plan layout and Beams tabs ("+sides.Count+")");Check(!all(f).OfType<Button>().Any(b=>b.Text.StartsWith("Selected →")),"no side buttons left in the top bar");}f.ModelBox.Text=Std;f.Read();f.SetEccentric(new[]{1,2},-1);Check(f.OutputText.Contains("MEMBER OFFSET")&&f.OutputText.Contains("-0.05")&&f.OutputText.Contains("UNIT METER\r\nMEMBER OFFSET"),"window: read, eccentric beams, MEMBER OFFSET text with its UNIT line");
  /* plan layout (owner: "mas okay if naka diagram or naka layout"): the top level drawn, a box selects its beams, the side buttons use the plan selection */
  var pl=f.Plan;Check(Math.Abs(pl.Level-4)<1e-9&&pl.OnLevel().Count==4,"plan: level 4 with its 4 beams");for(int i=0;i<10;i++)Application.DoEvents();
  pl.SelectBox(new System.Drawing.Rectangle(0,0,pl.Width,pl.Height),false);Check(pl.Selected.Count==4,"plan: a box over the plan selects all 4 beams ("+pl.Selected.Count+")");
  /* v13.0.2: a window selects only the beams it covers whole; Ctrl adds */
  {pl.Hit(new System.Drawing.Point(0,0));var b0=pl.OnLevel()[0];System.Drawing.PointF q1,q2;var poly0=pl.Outline(b0,out q1,out q2);var xs=new[]{q1.X,q2.X}.Concat(poly0.Select(q=>q.X)).ToList();var ys=new[]{q1.Y,q2.Y}.Concat(poly0.Select(q=>q.Y)).ToList();
   int mx=(int)((q1.X+q2.X)/2),my=(int)((q1.Y+q2.Y)/2);pl.SelectBox(new System.Drawing.Rectangle(mx-4,my-4,8,8),false);Check(pl.Selected.Count==0,"plan: a window over part of a beam selects nothing ("+pl.Selected.Count+")");
   pl.SelectBox(System.Drawing.Rectangle.FromLTRB((int)Math.Floor(xs.Min())-2,(int)Math.Floor(ys.Min())-2,(int)Math.Ceiling(xs.Max())+2,(int)Math.Ceiling(ys.Max())+2),false);Check(pl.Selected.Contains(b0.No)&&pl.Selected.Count<4,"plan: a window around one whole beam selects it only ("+pl.Selected.Count+")");
   pl.SelectBox(new System.Drawing.Rectangle(0,0,pl.Width,pl.Height),true);Check(pl.Selected.Count==4,"plan: Ctrl + window adds to the selection");}
  var hit=pl.Hit(System.Drawing.Point.Round(Mid(pl,pl.Beams.First(b=>b.No==3))));Check(hit!=null&&hit.No==3,"plan: clicking beam 3 finds it");
  pl.Selected.Clear();pl.Selected.Add(3);pl.Selected.Add(4);f.SetEccentricSide("+X side");Check(pl.Beams.First(b=>b.No==3).Eccentric&&pl.Beams.First(b=>b.No==4).Eccentric,"plan selection drives the side buttons");
  var bf=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var at=System.Drawing.Point.Round(Mid(pl,pl.Beams.First(b=>b.No==3)));
  typeof(BeamOffsetPlan).GetMethod("OnMouseWheel",bf).Invoke(pl,new object[]{new MouseEventArgs(MouseButtons.None,0,at.X,at.Y,120)});pl.Hit(System.Drawing.Point.Empty);var at2=Mid(pl,pl.Beams.First(b=>b.No==3));
  Check(pl.Zoom>1.2f&&Math.Abs(at2.X-at.X)<2,"wheel zooms in at the cursor ("+pl.Zoom+", "+at.X+" -> "+at2.X+")");Check(pl.TipText(pl.Beams.First(b=>b.No==3)).Contains("START offset x y z:  0.05"),"hover text gives the offsets");pl.FitAll();Check(pl.Zoom==1,"Fit");
  Check(BeamOffsets.F(pl.Beams.First(b=>b.No==3).Start[0])=="0.05"&&BeamOffsets.F(pl.Beams.First(b=>b.No==4).Start[0])=="0.05","beams 3 and 4 moved to +X by 0.05");f.Close();
  /* a beam framing into a girder follows the girder's eccentricity (owner: "kapag nag offset yung girder susunod yung beam dito") */
  {const string G="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 8; 4 6 0 8;\n5 0 4 0; 6 6 4 0; 7 0 4 8; 8 6 4 8; 9 3 4 0; 10 3 4 8;\nMEMBER INCIDENCES\n1 5 9; 11 9 6; 2 7 10; 12 10 8; 3 5 7; 4 6 8; 13 9 10;\n5 1 5; 6 2 6; 7 3 7; 8 4 8;\nMEMBER PROPERTY AMERICAN\n1 TO 4 11 TO 13 PRIS YD 0.5 ZD 0.3\n5 TO 8 PRIS YD 0.4 ZD 0.4\nFINISH\n";
   StaadModel gm;var gb=BeamOffsets.Beams(G,out gm,out notes);foreach(var x in gb.Where(x=>x.No==1||x.No==11)){x.Eccentric=true;x.Side=-1;}BeamOffsets.Compute(gb,gm,new OffsetOptions());var b13=gb.First(x=>x.No==13);
   /* girder 1 / 11 (ZD 0.3) moved -0.05: its inner face is at z = -0.05 + 0.15 = 0.1; girder 2 / 12 not eccentric: face at z = 8 - 0.15 */
   Check(BeamOffsets.F(gb.First(x=>x.No==1).Start[2])=="-0.05"&&BeamOffsets.F(b13.Start[2])=="0.1"&&BeamOffsets.F(b13.End[2])=="-0.15"&&b13.Note.Contains("girder 1")&&b13.Note.Contains("(offset)"),"beam 13 rigid ends at the girder faces, START following the eccentric girder ("+BeamOffsets.F(b13.Start[2])+" / "+BeamOffsets.F(b13.End[2])+", "+b13.Note+")");
   Check(BeamOffsets.F(gb.First(x=>x.No==1).End[0])=="0"&&BeamOffsets.F(gb.First(x=>x.No==11).Start[0])=="0","the girder running through joint 9 is not cut at beam 13");BeamOffsets.Compute(gb,gm,new OffsetOptions{RigidEnds=false});Check(BeamOffsets.F(gb.First(x=>x.No==13).Start[2])=="-0.05"&&BeamOffsets.F(gb.First(x=>x.No==13).End[2])=="0","rigid ends off: the beam end meets the girder centre line, shifted");
   foreach(var x in gb)x.Eccentric=false;BeamOffsets.Compute(gb,gm,new OffsetOptions());Check(BeamOffsets.F(gb.First(x=>x.No==13).Start[2])=="0.15","girder not eccentric: rigid end at its face 0.15");}
  /* member lists continued with " -" before PRIS (owner: "bat di nakikita yung columns") */
  {string cont=Std.Replace("5 TO 8 PRIS YD 0.4 ZD 0.4","5 6 -\n7 8 PRIS YD 0.4 ZD 0.4");StaadModel cm;var cb=BeamOffsets.Beams(cont,out cm,out notes);
   Check(cb.All(x=>x.StartCol>0&&x.EndCol>0)&&notes.Count==0,"continued member list: all four columns read ("+string.Join(" ",notes)+")");
   var nocol=BeamOffsets.Beams(Std.Replace("5 TO 8 PRIS YD 0.4 ZD 0.4","5 TO 7 PRIS YD 0.4 ZD 0.4"),out cm,out notes);Check(notes.Any(n=>n.Contains("1 columns have no PRIS")&&n.Contains("8")),"a column without a section is named");}
  Console.WriteLine("BeamOffsetTests passed: "+checks+" checks");Environment.Exit(0);}
}
