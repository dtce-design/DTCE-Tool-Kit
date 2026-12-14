using System;using System.IO;using System.Linq;using System.Collections.Generic;using BeamScheduleFormatter;
/* v16.9.0: the RCDC layout and the schedule in one DXF (Beam and Column Schedule Formatters), RCDC column rows that leave levels blank
   run on with the section above and same bands merge, and the old column numbers are written under each new mark. Made-up samples only. */
class LayoutMarksTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static ColumnCell Cell(int dia){var c=new ColumnCell{B=400,H=400,TieDia=10,S1Main=100,S1Other=100,S2=200,Lo=500,Cover=40,Concrete="C28",Fy=414};
  foreach(var p in new[]{new[]{60.0,60},new[]{340.0,60},new[]{60.0,340},new[]{340.0,340}})c.Bars.Add(new ColumnBar{X=p[0],Y=p[1],Dia=dia});c.Links.Add(new ColumnLink{X0=40,Y0=40,X1=360,Y1=360});return c;}
 static void Main(){
  /* 1. blank RCDC bands: C1 / C2 / C3 drawn at 0-0.5 and 4.5-5; 0.5-4.5 is blank for both */
  var s=new ColumnSchedule();foreach(var l in new[]{new[]{0,0.5},new[]{0.5,4.5},new[]{4.5,5.0}})s.Levels.Add(new ColumnLevel{FromM=l[0],ToM=l[1]});foreach(var m in new[]{"C1","C2","C3"})s.Marks.Add(m);
  var a=Cell(20);var b=Cell(16);s.Cells[ColumnSchedule.Key("C1",0)]=a;s.Cells[ColumnSchedule.Key("C1",2)]=b;s.Cells[ColumnSchedule.Key("C2",0)]=a;s.Cells[ColumnSchedule.Key("C2",2)]=Cell(16);var c3=Cell(25);s.Cells[ColumnSchedule.Key("C3",0)]=c3;s.Cells[ColumnSchedule.Key("C3",2)]=c3;
  ColumnScheduleReader.Continue(s);
  Check(s.Levels.Count==2&&s.Levels[1].FromM==0.5&&s.Levels[1].ToM==5.0,"the blank band joins the band above: "+string.Join(" | ",s.Levels.Select(l=>l.Text)));
  Check(s.Cell("C1",1)!=null&&s.Cell("C1",1).Signature()==b.Signature(),"the column runs on with the section above");Check(s.Cell("C3",0)==c3&&s.Cell("C3",1)==c3,"C3 the same from 0 to 5 m");
  /* 2. old marks under the new mark */
  var groups=ColumnFormatter.Group(s,"K",true);Check(groups.Count==2&&groups[0].Originals=="C1, C2"&&groups[1].Originals=="C3","groups: "+string.Join(" | ",groups.Select(g=>g.Mark+" "+g.Originals)));
  var sheet=ColumnFormatter.Layout(s,groups,"TEST");Check(sheet.Items.Any(i=>i.Kind=="TEXT"&&i.Layer=="ORIGINALS"&&i.Text=="(C1, C2)"),"old column marks shown under the new mark");
  var aci=ColumnFormatter.Layout(s,groups,"TEST",true);Check(aci.Items.Any(i=>i.Kind=="TEXT"&&i.Layer=="ORIGINALS"&&i.Text=="(C1, C2)"),"old column marks in the ACI schedule");
  var r=new ColumnFormatResult{Schedule=s,Groups=groups,Sheet=sheet,Drawing=ColumnFormatter.ToDxf(sheet,s,groups)};
  /* 3. a made-up layout: the same drawing with its MARK texts turned into plan labels C1 / C3 / C9 on an RCDC level layer */
  var layout=ColumnFormatter.ToDxf(sheet,s,groups);var labels=layout.ModelEntities().Where(e=>e.Type=="MTEXT"&&e.Get(8)=="MARK").ToList();Check(labels.Count>=2,"sample labels");
  string[] names={"C1","C3"};for(int i=0;i<labels.Count;i++){labels[i].Set(8,"TxtLevel-0");labels[i].P.RemoveAll(p=>p.Code==3);labels[i].Set(1,names[i%2]);}
  var extra=labels[0].Copy(true);extra.Set(5,"FFFFF0");extra.Set(1,"C9");layout.Records.Insert(layout.Records.IndexOf(labels[0])+1,extra);
  string dir=Path.Combine(Path.GetTempPath(),"LayoutMarksTests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{string lp=Path.Combine(dir,"layout.dxf");layout.Write(lp);
   var map=ColumnFormatterForm.LayoutMap(r);Check(map["C1"]=="K1"&&map["C2"]=="K1"&&map["C3"]=="K2","each old column number maps to its new mark");
   var res=ColumnFormatterForm.CombineWithLayout(r,lp);Check(res.Replaced>=2,"labels replaced: "+res.Replaced);
   string op=Path.Combine(dir,"combined.dxf");res.Drawing.Write(op);var back=Dxf.Read(op);var texts=back.Records.Where(e=>e.Get(8)=="TxtLevel-0").Select(e=>e.Get(1)).ToList();
   Check(texts.Contains("K1")&&texts.Contains("K2")&&!texts.Contains("C1")&&!texts.Contains("C3"),"layout labels now carry the new marks: "+string.Join(",",texts));
   Check(texts.Contains("C9")&&res.Unmatched.Contains("C9"),"a number not in the schedule is left and listed");
   Check(back.ModelEntities().Count(e=>e.Type=="MTEXT"&&e.Get(8)=="Annotate")>=2&&back.ModelEntities().Any(e=>e.Type=="CIRCLE"||e.Type=="LWPOLYLINE"),"the schedule is in the same file");
   var handles=back.Records.Where(e=>e.Type!="DIMSTYLE").Select(e=>e.Get(5)).Where(h=>!string.IsNullOrEmpty(h)).ToList();Check(handles.Count==handles.Distinct().Count(),"unique handles");
   /* v16.10.14: the schedule keeps its template size, the layout is one block inserted at 1/k */
   var ins=back.ModelEntities().Where(e=>e.Type=="INSERT"&&e.Get(2)==res.LayoutBlock).ToList();Check(res.LayoutBlock!=null&&ins.Count==1,"the layout is one block reference");
   Check(Math.Abs(ins[0].Num(41)-1/res.Scale)<1e-9&&Math.Abs(ins[0].Num(42)-1/res.Scale)<1e-9,"layout scale 1/k: "+ins[0].Get(41)+" k "+res.Scale);
   Check(back.Records.Any(e=>e.Type=="BLOCK"&&e.Get(2)==res.LayoutBlock)&&back.Records.Any(e=>e.Type=="BLOCK_RECORD"&&e.Get(2)==res.LayoutBlock),"block and block record written");
   var marks=back.ModelEntities().Where(e=>e.Type=="MTEXT"&&e.Get(8)=="Annotate").Select(e=>e.Num(40)).ToList();var orig=r.Drawing.ModelEntities().Where(e=>e.Type=="MTEXT").Select(e=>e.Num(40)).ToList();
   Check(marks.Count>0&&marks.Max()<=orig.Max()+1e-9,"schedule text at its template size: "+marks.Max()+" vs "+orig.Max());
   Check(!back.ModelEntities().Any(e=>e.Get(8)=="TxtLevel-0"),"layout labels are inside the block");
   var sx=back.ModelEntities().Where(e=>e.Type!="INSERT"&&e.P.Any(p=>p.Code==10)).Min(e=>e.Num(10));Check(ins[0].Num(10)<sx,"the layout sits left of the schedule");
   var blk=back.Records.First(e=>e.Type=="BLOCK"&&e.Get(2)==res.LayoutBlock);var lx=layout.ModelEntities().Where(e=>e.Type=="LINE").Max(e=>Math.Max(e.Num(10),e.Num(11)));
   Check(blk.Num(10)>=lx-1e-6&&blk.Num(10)<lx+50,"block base point at the layout's right edge: "+blk.Get(10)+" vs "+lx);}
  finally{try{Directory.Delete(dir,true);}catch(Exception){}}
  /* 4. the original template: one header per level (no joined bands), every level reads back */
  {var t=new ColumnSchedule();foreach(var l in new[]{new[]{0,4.0},new[]{4.0,8.0},new[]{8.0,11.0}})t.Levels.Add(new ColumnLevel{FromM=l[0],ToM=l[1]});t.Marks.Add("C1");t.Marks.Add("C2");
   var same=Cell(20);for(int l=0;l<3;l++)t.Cells[ColumnSchedule.Key("C1",l)]=same;t.Cells[ColumnSchedule.Key("C2",0)]=Cell(25);t.Cells[ColumnSchedule.Key("C2",1)]=Cell(20);t.Cells[ColumnSchedule.Key("C2",2)]=Cell(20);
   var tg=ColumnFormatter.Group(t,"C",true);var ts=ColumnFormatter.Layout(t,tg,"");var heads=ts.Items.Where(i=>i.Kind=="TEXT"&&i.Layer=="LEVEL").Select(i=>i.Text).ToList();
   Check(heads.Contains("0.00 TO 4.00")&&heads.Contains("4.00 TO 8.00")&&heads.Contains("8.00 TO 11.00")&&heads.Count==3,"one header per level (owner's original template): "+string.Join(" | ",heads));
   string tp=Path.Combine(Path.GetTempPath(),"LayoutBands-"+Guid.NewGuid().ToString("N")+".dxf");try{ColumnFormatter.ToDxf(ts,t,tg).Write(tp);var tb=ColumnScheduleReader.Read(File.ReadAllText(tp));
    Check(tb.Levels.Count==3&&Enumerable.Range(0,3).All(l=>tb.Cell("C1",l)!=null&&tb.Cell("C2",l)!=null),"every level reads back: "+tb.Levels.Count);}finally{File.Delete(tp);}}
  Console.WriteLine("LayoutMarksTests: "+checks+" checks passed");}}
