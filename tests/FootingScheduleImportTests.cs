using System;using System.Globalization;using System.IO;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* Foundation schedule DXF in the Bill of Quantities (owner, 13 December 2026). A made-up RCDC footing schedule (the owner's files are
   project data), written by the Foundation Formatter and read back for the estimate. */
static class FootingScheduleImportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static void Text(StringBuilder sb,string layer,double x,double y,double h,string t){Func<double,string> f=v=>v.ToString("R",CultureInfo.InvariantCulture);
  sb.Append("0\nTEXT\n8\n"+layer+"\n10\n"+f(x-t.Length*h*0.3)+"\n20\n"+f(y-h/2)+"\n40\n"+f(h)+"\n1\n"+t+"\n72\n1\n11\n"+f(x)+"\n21\n"+f(y)+"\n");}
 internal static string Schedule(){var sb=new StringBuilder("0\nSECTION\n2\nENTITIES\n");Text(sb,"Labels",3000,700,325,"%%uFOOTING SCHEDULE (C28:Fy420)");
  var heads=new[]{new object[]{1250,-900,"FOOTING"},new object[]{1250,-1500,"NUMBERS"},new object[]{4000,-900,"COLUMN"},new object[]{4000,-1500,"NUMBERS"},new object[]{7000,-900,"FOOTING"},new object[]{7000,-1500,"TYPE"},
   new object[]{12250,-550,"FOOTING DIMENSION"},new object[]{9250,-1500,"STEP"},new object[]{10750,-1500,"L"},new object[]{12250,-1500,"B"},new object[]{13750,-1500,"D1"},new object[]{15250,-1500,"D2"},
   new object[]{23000,-550,"FOOTING REINFORCEMENT"},new object[]{19500,-1150,"BOTTOM"},new object[]{26500,-1150,"TOP"},new object[]{17750,-1750,"ALONG B"},new object[]{21250,-1750,"ALONG L"},new object[]{24750,-1750,"ALONG B"},new object[]{28250,-1750,"ALONG L"},
   new object[]{33500,-550,"STIRRUPS"},new object[]{31750,-1500,"ALONG B"},new object[]{35250,-1500,"ALONG L"},new object[]{38750,-900,"SFR"},new object[]{42250,-900,"REMARKS"}};
  foreach(var h in heads)Text(sb,"Schedule Header",Convert.ToDouble(h[0]),Convert.ToDouble(h[1]),275,(string)h[2]);
  var rows=new[]{new[]{"FC1","C1,C2","Pad","-","2300","2300","300","-","#20@300 C/C","#20@250 C/C","#16@300 C/C","#16@300 C/C","-","-","-","-"},
   new[]{"FC2","C3","Pad","-","2300","2300","300","-","#20@300 C/C","#20@250 C/C","#16@300 C/C","#16@300 C/C","-","-","-","-"},
   new[]{"FC3","C4,C5","Combined","-","5800","3500","450","350","#20@300 C/C","#20@200 C/C","-","-","-","-","-","-"}};
  var xs=new[]{1250,4000,7000,9250,10750,12250,13750,15250,17750,21250,24750,28250,31750,35250,38750,42250};
  for(int r=0;r<rows.Length;r++)for(int c=0;c<16;c++)Text(sb,"Text",xs[c],-2350-700*r,225,rows[r][c]);
  return sb.Append("0\nENDSEC\n0\nEOF\n").ToString();}
 static T Get<T>(object o,string name){return (T)o.GetType().GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(o);}
 [STAThread]static void Main(){string raw=Schedule();
  var direct=FootingScheduleImport.Read(raw,75);Check(direct.Count==2&&direct[0].Mark=="F-001"&&direct[0].Quantity==3,"RCDC schedule read and grouped: F-001 = FC1 + FC2, columns C1, C2, C3 -> 3 footings");
  var f1=direct[0];Check(Math.Abs(f1.L-2.3)<1e-9&&Math.Abs(f1.B-2.3)<1e-9&&Math.Abs(f1.D-0.3)<1e-9,"size in m");
  /* bars parallel to B (along B) are spread over L: ceil((2300 - 150) / 300) + 1 = 9; parallel to L at 250: 10 */
  Check(f1.Bars[1].Diameter==20&&f1.Bars[1].Count==9&&f1.Bars[0].Count==10&&f1.Bars[2].Diameter==16&&f1.Bars[3].Count==9,"bottom / top bars by direction: "+string.Join(",",f1.Bars.Select(b=>b.Diameter+"x"+b.Count)));
  var f2=direct[1];Check(f2.Quantity==1&&f2.Type.Contains("COMBINED")&&!f2.Bars[2].Used&&!f2.Bars[3].Used,"combined footing: one per RCDC footing, no top bars");
  Check(f2.Notes.Any(n=>n.Contains("D2")),"sloped footing (D2) noted, estimated flat at D1");
  var res=FootingFormatter.Build(raw,"IF",true,75,false);var path=Path.Combine(Path.GetTempPath(),"ftg-boq-"+Guid.NewGuid().ToString("N")+".dxf");
  try{FootingFormatter.Export(res,path);var back=FootingScheduleImport.Read(File.ReadAllText(path),75);
   Check(back.Count==2&&back[0].Mark=="IF-001"&&back[0].Quantity==3&&back[0].Reference=="FC1, FC2: C1,C2,C3","formatter output read with its RCDC footing / columns: "+back[0].Reference);
   Check(back[0].Bars[1].Spacing==300&&back[0].Bars[1].Count==0&&back[0].Bars[0].Spacing==250,"spacing form read back");}
  finally{if(File.Exists(path))File.Delete(path);}
  /* a schedule without the RCDC footing / columns (owner, 18 December 2026: every mark "quantity 1"): the layout labels count the footings */
  var lay=new StringBuilder("0\nSECTION\n2\nENTITIES\n");for(int i=0;i<4;i++)Text(lay,"Footing Nos",1000*i,0,200,"IF-001");Text(lay,"Footing Nos",0,3000,200,"IF - 002");Text(lay,"Grid",0,5000,200,"A");lay.Append("0\nENDSEC\n0\nEOF\n");
  var bare=FootingScheduleImport.Read(raw,75);foreach(var f in bare){f.Reference="";f.Notes.Clear();}bare[0].Mark="IF-001";bare[1].Mark="IF-002";bare[1].Type="ISOLATED";
  var mat=new FootingImport{Mark="MF-001",Type="MAT FOUNDATION"};bare.Add(mat);var third=new FootingImport{Mark="IF-003",Type="ISOLATED"};bare.Add(third);
  FootingScheduleImport.QuantitiesFromLayout(bare,FootingScheduleImport.LabelCounts(Dxf.Parse(lay.ToString()),null),"the layout");
  Check(bare[0].Quantity==4&&bare[1].Quantity==1&&mat.Quantity==1&&third.Quantity==1,"layout labels counted: IF-001 x4, IF-002 x1, mat 1: "+string.Join(",",bare.Select(f=>f.Quantity)));
  Check(bare[0].Notes.Count==2&&bare[0].Notes[0].Contains("IF-001 4")&&bare[0].Notes[1].StartsWith("IF-003: no RCDC"),"one note for the counted marks, one for the marks left at 1: "+string.Join(" | ",bare[0].Notes));
  var none=FootingScheduleImport.Read(raw,75);foreach(var f in none){f.Reference="";f.Notes.Clear();}FootingScheduleImport.QuantitiesFromLayout(none,null,"this DXF");
  Check(none[0].Notes.Count==1&&none[0].Notes[0].Contains("Ctrl+click")&&none.Skip(1).All(f=>f.Notes.Count==0),"without a layout: one note naming the marks");
  var bar=FootingScheduleImport.Bar("9 - %%C20mm C/C","x");Check(bar.Count==9&&bar.Diameter==20,"bars per footing");bar=FootingScheduleImport.Bar("%%C16mm @ 150mm C/C","x");Check(bar.Spacing==150&&bar.Diameter==16,"spacing");Check(!FootingScheduleImport.Bar("--","x").Used,"blank group");
  Check(FootingScheduleImport.Quantity("ISOLATED CONCENTRIC","FC13: C13,C22,C55")==3&&FootingScheduleImport.Quantity("STRAP","FC1, FC2: C1,C2,C3,C4")==2,"quantity: isolated per column, strap / combined per footing");
  /* the bars across the width carry the extension; the bars along do not */
  var cfg=CalculationStore.Resolve(21,40,275,60,420);var q=FootingTakeoff.Calculate("WF","Wall",10,0.4,0.25,1,0.7,75,true,new[]{new FootingBarSpec{Diameter=10,Count=3},new FootingBarSpec{Diameter=10,Spacing=300},new FootingBarSpec(),new FootingBarSpec()},0,cfg,20,10,100,0.6);
  Check(Math.Abs(q.Steel.Result.Lines[1].CutLength-(0.4-0.15+0.6))<1e-9&&Math.Abs(q.Steel.Result.Lines[0].CutLength-(10-0.15))<1e-9,"extension only on the bars across: "+q.Steel.Result.Lines[1].CutLength);
  /* earthwork of the thickened slab and the CHB height from the footing top (owner: excavation, embankment, gravel; CHB from footing top + additional height) */
  Check(Math.Abs(ProgramOfWorksForm.ThickenedCut(0.3,0.1,0.1)-(0.3+0.2*(Math.Sqrt(2)-1)+0.1)*0.1)<1e-12&&Math.Abs(ProgramOfWorksForm.ThickenedGravel(0.3,0.1,0.1)-ProgramOfWorksForm.ThickenedCut(0.3,0.1,0.1))<1e-12&&Math.Abs(ProgramOfWorksForm.ThickenedGravel(0.3,0.2,0.1)-(ProgramOfWorksForm.ThickenedCut(0.3,0.2,0.1)-0.4*0.1))<1e-12,"thickened slab cut / gravel");
  Check(Math.Abs(ProgramOfWorksForm.BelowGradeHeight(0.7,0.1,0,0.25,0.3)-0.65)<1e-12&&ProgramOfWorksForm.BelowGradeHeight(0.3,0.1,0,0.25)==0,"CHB height = depth - gravel - lean - footing + additional");
  bool refused=false;try{FootingScheduleImport.Read("0\nSECTION\n2\nENTITIES\n0\nENDSEC\n0\nEOF\n",75);}catch(Exception){refused=true;}Check(refused,"a DXF without a schedule is refused");
  /* in the Bill of Quantities (Windows) */
  System.Windows.Forms.Application.EnableVisualStyles();AccessCodes.Granted=true;
  using(var f=new ProgramOfWorksForm()){var list=FootingScheduleImport.Read(Schedule(),75);var notes=f.LoadFootingSchedule(list,1.5);
   var g=Get<System.Windows.Forms.DataGridView>(f,"footings");var rows=g.Rows.Cast<System.Windows.Forms.DataGridViewRow>().Where(r=>!r.IsNewRow).ToList();
   Check(rows.Count==2,"one Footing Estimate row per mark: "+rows.Count);var r1=rows.First(r=>Convert.ToString(r.Cells[0].Value)=="F-001");
   Check(Convert.ToString(r1.Cells[5].Value)=="3"&&Convert.ToString(r1.Cells[6].Value)=="1.5","quantity and excavation depth");
   Check(Convert.ToString(r1.Cells[2].Value)=="2.3"&&Convert.ToString(r1.Cells[4].Value)=="0.3"&&Convert.ToString(r1.Cells[11].Value)=="20"&&Convert.ToString(r1.Cells[13].Value)=="9","size and bars from the schedule mark: "+Convert.ToString(r1.Cells[13].Value));
   Check(r1.Tag!=null&&Convert.ToString(r1.Cells[g.Columns["ScheduleMark"].Index].Value)=="F-001","row estimated and linked to its schedule mark");
   /* owner (21 December 2026, "yung footing ID gawin F-XXX huwag IF MF"): IF / MF schedule marks stay in Schedule mark, the Entry ID is automatic */
   var named=FootingScheduleImport.Read(Schedule(),75);named[0].Mark="IF-001";named[1].Mark="MF-001";f.LoadFootingSchedule(named,1.5);
   var nrows=g.Rows.Cast<System.Windows.Forms.DataGridViewRow>().Where(r=>!r.IsNewRow).ToList();int sm=g.Columns["ScheduleMark"].Index;
   Check(nrows.Count==4&&nrows.All(r=>System.Text.RegularExpressions.Regex.IsMatch(Convert.ToString(r.Cells[0].Value),"^F-\\d{3}$"))&&nrows.Any(r=>Convert.ToString(r.Cells[sm].Value)=="IF-001")&&nrows.Any(r=>Convert.ToString(r.Cells[sm].Value)=="MF-001"),"Entry IDs F-nnn, IF / MF only as schedule marks: "+string.Join(",",nrows.Select(r=>Convert.ToString(r.Cells[0].Value)+"/"+Convert.ToString(r.Cells[sm].Value))));
   var wall=f.WallFootingSchedule;Check(wall!=null&&wall.Rows.Cast<System.Windows.Forms.DataGridViewRow>().Where(r=>!r.IsNewRow).Select(r=>Convert.ToString(r.Cells[0].Value)).SequenceEqual(new[]{"WF-1","WF-2"}),"standard wall footing types");
   Check(Convert.ToString(wall.Rows[1].Cells[7].Value)=="5"&&Convert.ToString(wall.Rows[1].Cells[2].Value)=="0.30"&&Convert.ToString(wall.Rows[1].Cells[3].Value)=="200"&&Convert.ToString(wall.Rows[1].Cells[16].Value)=="100"&&Convert.ToString(wall.Rows[0].Cells[10].Value)=="300","WF-2 300 bottom, 200 from FFL, slab 100, 5-Ø10 along, Ø10 @ 300 across");
   Check(Convert.ToString(wall.Rows[1].Cells[15].Value)=="300"&&Convert.ToString(wall.Rows[0].Cells[15].Value)=="100"&&Convert.ToString(wall.Rows[1].Cells[14].Value)==WallFootingFigure.Thickened,"interior bars run 300 into the slab each side; exterior bars hooked 100 (T - 2c) each end");}
  Console.WriteLine("FootingScheduleImportTests: "+checks+" checks passed");}
}
