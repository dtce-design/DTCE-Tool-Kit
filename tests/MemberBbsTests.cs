using System;using System.Linq;using System.Collections.Generic;using BeamScheduleFormatter;
class MemberBbsTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 [STAThread]static void Main(){var cfg=CalculationStore.All().First(c=>c.Name.Contains("FC28")&&c.Name.Contains("G40/G60"));
  var col=MiscStructureTakeoff.Member("Column Estimate","C1","Corner column",3.0,400,400,4,40,20,8,0,0,10,"Spacing (mm)",150,50,0,false,0,cfg);
  var footBars=new[]{new FootingBarSpec{Diameter=16,Spacing=150},new FootingBarSpec{Diameter=16,Spacing=150},new FootingBarSpec(),new FootingBarSpec()};var ft=FootingTakeoff.Calculate("F1","Isolated footing",2,1.5,.4,2,.5,75,true,footBars,0,cfg,20,10,100);
  var sources=new List<BbsMemberSource>{new BbsMemberSource{Kind="Column",Id="C1",Quantity=4,WidthMm=400,DepthMm=400,Steel=col.Steel},new BbsMemberSource{Kind="Footing",Id="F1",Quantity=2,Steel=ft.Steel}};
  var notes=new List<string>();var pieces=MemberBbs.Pieces(sources,notes);
  var main=pieces.Where(p=>p.Group=="Column"&&p.Location.StartsWith("Column longitudinal")).ToList();Check(main.Count==1&&main[0].PerLine==8&&main[0].Lines==4&&main[0].Diameter==20,"column main bars: 8 per column x 4 columns");
  var hoops=pieces.Where(p=>p.Group=="Column"&&p.Shape.StartsWith("Hoop")).ToList();var line=col.Steel.Result.Lines.First(l=>l.Part=="Stirrups");Check(hoops.Count==1&&hoops[0].PerLine==line.TieSetsPerBeam&&Math.Abs(hoops[0].Length-line.MainHoopCut)<1e-9&&hoops[0].SecB==400,"column hoops: sets and cut from the take-off");
  Check(pieces.Count(p=>p.Group=="Footing")==2&&pieces.Where(p=>p.Group=="Footing").All(p=>p.Lines==2&&p.Shape=="Straight"),"footing bars both ways x 2 footings");
  Check(pieces.Select(p=>p.BarMark).Distinct().Count()==pieces.Count&&pieces.All(p=>p.BarMark.StartsWith("C:C1-")||p.BarMark.StartsWith("F:F1-")),"unique marks per member");
  /* kg in the schedule equals the take-off */
  double take=col.Steel.Result.Lines.Sum(l=>l.Kg)+ft.Steel.Result.Lines.Sum(l=>l.Kg),bbs=pieces.Sum(p=>p.Kg);Check(Math.Abs(take-bbs)<.02*take,"schedule weight matches the take-off ("+bbs.ToString("0.0")+" vs "+take.ToString("0.0")+" kg)");
  /* into a schedule without beams */
  var s=new CutSettings{Config=cfg};var r=new CutResult();BeamCutting.AddMembers(r,pieces,s);Check(r.Pieces.Count==pieces.Count&&r.Patterns.Count>0&&r.Pieces.First(p=>p.Shape.StartsWith("Hoop")).ShapeCode=="HOOP","members join the schedule with shapes and cutting patterns");
  using(var doc=BbsReport.Build(r,s,new BbsInfo{Number="BBS-02"}))Check(doc.Sheets.Count>=3,"schedule with columns and footings prints");
  /* RCDC-style schedule per element (v6.0.4): bend radius per NSCP 2015 Table 425.3.1 / 425.3.2 */
  Check(BbsReport.BendRadius(new CutPiece{ShapeCode="STRAIGHT",Diameter=20})==0&&BbsReport.BendRadius(new CutPiece{ShapeCode="HOOK1",Diameter=20})==60&&BbsReport.BendRadius(new CutPiece{ShapeCode="HOOP",Diameter=10})==20&&BbsReport.BendRadius(new CutPiece{ShapeCode="HOOK2",Diameter=28})==112,"bend radius 3db hooks up to 25 mm, 2db ties, 4db 28-36 mm");
  var crank=r.Pieces.First(p=>p.Location.StartsWith("Column longitudinal"));Check(crank.ShapeCode=="CRANK"&&crank.DimA==600&&crank.DimB==122&&crank.DimC==20&&Math.Abs(crank.DimA+crank.DimB+crank.DimD-crank.Length*1000)<=1&&BbsReport.Code("CRANK")=="K4","column main bars cranked at the lap: A 600 (0.071 fy db), B 122 (1:6), C 20 (db), D the rest ("+crank.DimA+"/"+crank.DimB+"/"+crank.DimC+"/"+crank.DimD+")");
  /* cut lengths rounded up to 25 mm (v6.0.8) */
  foreach(double step in new[]{5.0,25.0}){var s25=new CutSettings{Config=cfg,CutRounding=step};var r25=new CutResult();BeamCutting.AddMembers(r25,MemberBbs.Pieces(sources,new List<string>()),s25);
   Check(r25.Pieces.All(p=>Math.Abs(Math.Round(p.Length*1000/step)*step-p.Length*1000)<1e-6)&&r25.Pieces.Zip(r.Pieces,(x,y)=>x.Length>=y.Length-1e-9&&x.Length-y.Length<step/1000+1e-9).All(ok=>ok),"cut lengths rounded up to "+step+" mm");}
  var rep=new RichReport("BBS",true);BbsReport.AddElementSchedules(rep,r,s,"4");using(var d2=rep.Build())Check(d2.Sheets.Count>=1,"element schedules print for columns and footings");
  /* 1 December 2026: open ties of a 300 x 500 column - parallel to the Depth they span the 500 depth, parallel to the Width the 300 width (A was
     swapped); the shape is named by its real hooks */
  foreach(string hk in new[]{"90° / 135°","135° / 135°"}){var rc=MiscStructureTakeoff.Member("Column Estimate","C2","Rect column",3.0,300,500,1,40,20,8,0,0,10,"Spacing (mm)",150,50,0,false,0,cfg);ColumnOpenTies.Add(rc,300,500,40,10,1,1,hk,cfg);
   var op=MemberBbs.Pieces(new[]{new BbsMemberSource{Kind="Column",Id="C2",WidthMm=300,DepthMm=500,Steel=rc.Steel}},new List<string>()).Where(p=>p.Location.StartsWith("Column open ties")).ToList();
   var sOpen=new CutSettings{Config=cfg};var ro=new CutResult();BeamCutting.AddMembers(ro,op,sOpen);var pd=ro.Pieces.Single(p=>p.Location.EndsWith("Depth"));var pw=ro.Pieces.Single(p=>p.Location.EndsWith("Width"));
   Check(pd.DimA==500-2*sOpen.Cover&&pw.DimA==300-2*sOpen.Cover&&pd.Length>pw.Length,"open tie parallel to the depth spans the depth (A "+pd.DimA+"), to the width the width (A "+pw.DimA+")");
   bool both=hk=="135° / 135°";Check(pd.Shape==(both?"Crosstie 135° / 135°":"Crosstie 135° / 90°")&&pd.ShapeCode=="CROSSTIE"&&(both?pd.DimC==pd.DimB:pd.DimC!=pd.DimB),"open tie shape named by its hooks ("+pd.Shape+", B "+pd.DimB+", C "+pd.DimC+")");}
  Console.WriteLine("PASS: "+checks+" member bar bending schedule checks");}
}
