using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Linq;using BeamScheduleFormatter;
/* v16.1.17: the PERR equipment rental rate computation prints (owner, 4 December 2026: "Printable din yung PERR LALABAS LAHAT NG
   CALCULATION NG EQUIPMENT RATE"). */
static class PowPerrReportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static double N(object v){return v is double?(double)v:0;}
 static int Main(string[] args){
  var bytes=PowWorkbookForm.BuiltInTemplate();var pow=WbBook.Load(new MemoryStream(bytes));pow.SourceBytes=bytes;PowRateLinks.Apply(pow);var pc=new WbCalc(pow);WbCalc.RunWithLargeStack(()=>pc.CalculateAll());
  var render=new WbRender(pow,pc);Func<WbSheet,int,int,object> val=(s,r,c)=>pc.CellValue(s,r,c);var perr=pow.Sheet("PERR");
  /* the PERR formulas the report sets out */
  double fuel=N(val(perr,6,2)),oil=N(val(perr,7,2));Check(fuel>0&&oil>0,"fuel "+fuel+" and lubricant "+oil+" prices from CMPD");
  int rows=0;for(int r=3;r<=123;r++){if(WbCalc.Text(val(perr,r,6)).Trim()=="")continue;rows++;double hp=N(val(perr,r,9)),lf=N(val(perr,r,10));
   Check(Math.Abs(N(val(perr,r,11))-Math.Round(0.08777*hp*lf,4))<1.1e-4,"K row "+r);Check(Math.Abs(N(val(perr,r,14))-Math.Round(hp*0.0015,4))<1.1e-4,"N row "+r);
   Check(Math.Abs(N(val(perr,r,18))-Math.Round(N(val(perr,r,8))+N(val(perr,r,13))+N(val(perr,r,16))+N(val(perr,r,17)),2))<0.0101,"R row "+r);}
  Check(rows>100,"PERR equipment rows "+rows);
  int pages;using(var doc=PowWorkbookForm.PerrDocument(pow,val,render,"built-in")){pages=doc.Sheets.Count;Check(pages>=3,"report pages "+pages);
   if(args.Length>0){Directory.CreateDirectory(args[0]);for(int i=0;i<pages;i++){float w=doc.WidthOf(i),h=doc.HeightOf(i);using(var bmp=new Bitmap((int)(w*2),(int)(h*2)))using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);g.PageUnit=GraphicsUnit.Pixel;g.ScaleTransform(2,2);doc.Draw(g,i);bmp.Save(Path.Combine(args[0],"perr-"+(i+1)+".png"),ImageFormat.Png);}}}}
  Console.WriteLine("PERR report: "+pages+" page(s), "+rows+" equipment rows; "+checks+" checks passed");return 0;}
}
