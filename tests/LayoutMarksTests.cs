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
  /* 1b. v16.10.28 (owner: "gaya nung 0 to 5.10 e merge mo na"): sections drawn only in the top band run down to the lowest level */
  {var t=new ColumnSchedule();foreach(var l in new[]{new[]{0,1.5},new[]{1.5,3.0},new[]{3.0,5.1}})t.Levels.Add(new ColumnLevel{FromM=l[0],ToM=l[1]});t.Marks.Add("C1");t.Marks.Add("C2");
   var top1=Cell(20);var top2=Cell(16);t.Cells[ColumnSchedule.Key("C1",2)]=top1;t.Cells[ColumnSchedule.Key("C2",2)]=top2;ColumnScheduleReader.Continue(t);
   Check(t.Levels.Count==1&&t.Levels[0].FromM==0&&t.Levels[0].ToM==5.1&&t.Cell("C1",0)==top1&&t.Cell("C2",0)==top2,"0 to 5.10 one band with the top sections: "+string.Join(" | ",t.Levels.Select(l=>l.Text)));
   var u=new ColumnSchedule();foreach(var l in new[]{new[]{0,1.5},new[]{1.5,3.0},new[]{3.0,5.1}})u.Levels.Add(new ColumnLevel{FromM=l[0],ToM=l[1]});u.Marks.Add("C1");
   var lo=Cell(25);var hi=Cell(16);u.Cells[ColumnSchedule.Key("C1",1)]=lo;u.Cells[ColumnSchedule.Key("C1",2)]=hi;ColumnScheduleReader.Continue(u);
   Check(u.Levels.Count==2&&u.Levels[0].FromM==0&&u.Levels[0].ToM==3.0&&u.Cell("C1",0)==lo&&u.Cell("C1",1)==hi,"blank bottom band takes the section above it: "+string.Join(" | ",u.Levels.Select(l=>l.Text)));}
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
   /* v16.10.25: the schedule keeps its template size, the layout is scaled 1/k in place - no block */
   Check(res.LayoutBlock==null&&res.InBlock.Count==0&&!back.ModelEntities().Any(e=>e.Type=="INSERT"&&e.Get(2).StartsWith("DTCE_LAYOUT"))&&!back.Records.Any(e=>e.Type=="BLOCK"&&e.Get(2).StartsWith("DTCE_LAYOUT")),"the layout is not a block");
   var marks=back.ModelEntities().Where(e=>e.Type=="MTEXT"&&e.Get(8)=="Annotate").Select(e=>e.Num(40)).ToList();var orig=r.Drawing.ModelEntities().Where(e=>e.Type=="MTEXT").Select(e=>e.Num(40)).ToList();
   Check(marks.Count>0&&marks.Max()<=orig.Max()+1e-9,"schedule text at its template size: "+marks.Max()+" vs "+orig.Max());
   var lab=back.ModelEntities().Where(e=>e.Get(8)=="TxtLevel-0").ToList();var lab0=layout.ModelEntities().Where(e=>e.Get(8)=="TxtLevel-0").ToList();
   Check(lab.Count==lab0.Count&&lab.Count>0,"layout labels are loose in model space: "+lab.Count);
   Check(Math.Abs(lab[0].Num(40)-lab0[0].Num(40)/res.Scale)<1e-9,"label height scaled 1/k: "+lab[0].Get(40)+" k "+res.Scale);
   var sched=back.ModelEntities().Where(e=>e.Get(8)=="Annotate"&&e.P.Any(p=>p.Code==10)).Min(e=>e.Num(10));Check(lab.Max(e=>e.Num(10))<sched,"the layout sits left of the schedule");
   double w0=lab0.Max(e=>e.Num(10))-lab0.Min(e=>e.Num(10)),w1=lab.Max(e=>e.Num(10))-lab.Min(e=>e.Num(10));Check(Math.Abs(w1-w0/res.Scale)<1e-6,"spacing scaled 1/k: "+w1+" vs "+w0);}
  finally{try{Directory.Delete(dir,true);}catch(Exception){}}
  /* 4. the original template: one header per level (no joined bands), every level reads back */
  {var t=new ColumnSchedule();foreach(var l in new[]{new[]{0,4.0},new[]{4.0,8.0},new[]{8.0,11.0}})t.Levels.Add(new ColumnLevel{FromM=l[0],ToM=l[1]});t.Marks.Add("C1");t.Marks.Add("C2");
   var same=Cell(20);for(int l=0;l<3;l++)t.Cells[ColumnSchedule.Key("C1",l)]=same;t.Cells[ColumnSchedule.Key("C2",0)]=Cell(25);t.Cells[ColumnSchedule.Key("C2",1)]=Cell(20);t.Cells[ColumnSchedule.Key("C2",2)]=Cell(20);
   var tg=ColumnFormatter.Group(t,"C",true);var ts=ColumnFormatter.Layout(t,tg,"");var heads=ts.Items.Where(i=>i.Kind=="TEXT"&&i.Layer=="LEVEL").Select(i=>i.Text).ToList();
   Check(heads.Contains("0.00 TO 4.00")&&heads.Contains("4.00 TO 8.00")&&heads.Contains("8.00 TO 11.00")&&heads.Count==3,"one header per level (owner's original template): "+string.Join(" | ",heads));
   string tp=Path.Combine(Path.GetTempPath(),"LayoutBands-"+Guid.NewGuid().ToString("N")+".dxf");try{ColumnFormatter.ToDxf(ts,t,tg).Write(tp);var tb=ColumnScheduleReader.Read(File.ReadAllText(tp));
    Check(tb.Levels.Count==3&&Enumerable.Range(0,3).All(l=>tb.Cell("C1",l)!=null&&tb.Cell("C2",l)!=null),"every level reads back: "+tb.Levels.Count);}finally{File.Delete(tp);}}
  Console.WriteLine("LayoutMarksTests: "+checks+" checks passed");}}
