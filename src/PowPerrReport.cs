using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* PERR equipment rental rate computation (owner, 4 December 2026: "Printable din yung PERR LALABAS LAHAT NG CALCULATION NG EQUIPMENT RATE"):
   a printable report of the PERR sheet with every step of the rate - the fuel / lubricant prices from CMPD, the ACEL check (diesel x 1.12
   over PHP 90), fuel consumption 0.08777 x HP x LF, fuel cost, lubricant 0.0015 x HP, lubricant cost, rate with fuel = dry rate + fuel +
   lubricant + operator, the rate used - for all equipment in one table, then step by step for the equipment the POW uses, the lowbed
   trailers from the equipment hauling, and the FRONT PAGE signatories. Values are the workbook's own (the formulas of PERR). */
sealed partial class PowWorkbookForm {
 static string P2(object v){return v is double?((double)v).ToString("#,##0.00",CultureInfo.InvariantCulture):WbCalc.Text(v);}
 static string P4(object v){return v is double?((double)v).ToString("0.####",CultureInfo.InvariantCulture):WbCalc.Text(v);}
 static string Code(object v){return v is double?((double)v).ToString("0.##",CultureInfo.InvariantCulture):WbCalc.Text(v).Trim();}
 static double D(object v){return v is double?(double)v:0;}
 internal CalculationDocument PerrDocument(){return PerrDocument(book,Val,render,templateName);}
 internal static CalculationDocument PerrDocument(WbBook book,Func<WbSheet,int,int,object> Val,WbRender render,string templateName){var s=book==null?null:book.Sheet("PERR");if(s==null)throw new Exception("This POW workbook has no PERR sheet.");
  var front=book.Sheet("FRONT PAGE");Func<int,string> fp=r=>front==null?"":WbCalc.Text(Val(front,r,12)).Trim();
  var rep=new RichReport("Equipment rental rates (PERR)",true);
  rep.Heading("1  Project");
  rep.KeyValues(new[]{new[]{"Project",string.Join(" ",new[]{8,9,10,11}.Select(fp).Where(x=>x!=""))},new[]{"Location",fp(12)},new[]{"Implementing office",fp(6)},new[]{"Source","PERR sheet of the POW ("+templateName+")"}});
  /* basis */
  object diesel=Val(s,6,2),oil=Val(s,7,2),acel=Val(s,5,2);string dName=WbCalc.Text(Val(s,6,1)),oName=WbCalc.Text(Val(s,7,1));bool yes="YES".Equals(Convert.ToString(acel),StringComparison.OrdinalIgnoreCase);
  rep.Heading("2  Basis of the rates");
  rep.Calc("","Fuel price ("+(dName==""?"diesel":dName)+")","from CMPD",P2(diesel)+" /L");
  rep.Calc("","Lubricant price ("+(oName==""?"lubricant":oName)+")","from CMPD",P2(oil)+" /L");
  rep.Calc("","ACEL condition","diesel x 1.12 = "+P2(diesel)+" x 1.12 = "+P2(Math.Round(D(diesel)*1.12,2))+(yes?" > 90.00":" not over 90.00"),yes?"YES":"NO",true);
  rep.Paragraph(yes?"The diesel price with VAT is over PHP 90.00 per litre: each equipment with a dry rental rate, horsepower, load factor and fuel consumption is rated at the dry rental rate plus fuel, lubricant and operator; equipment without these data keeps the ACEL operated rental rate."
   :"The diesel price with VAT is not over PHP 90.00 per litre: every equipment is rated at the ACEL operated rental rate (column G).",true);
  rep.Heading("3  Formulas");
  rep.Calc("","Fuel consumption","K = 0.08777 x HP x LF","L/hr");
  rep.Calc("","Fuel cost","M = K x fuel price","PHP/hr");
  rep.Calc("","Lubricant consumption","N = 0.0015 x HP","L/hr");
  rep.Calc("","Lubricant cost","P = N x lubricant price","PHP/hr");
  rep.Calc("","Rental rate operated with fuel","R = H (dry rate) + M + P + Q (operator)","PHP/hr");
  rep.Calc("","Rental rate to be used","S = R when ACEL condition is YES and H, HP, LF, K are given; otherwise G (operated rate)","PHP/hr",true);
  /* all equipment */
  var rows=new List<int>();for(int r=3;r<=s.MaxRow;r++){if(WbCalc.Text(Val(s,r,6)).Trim()!="")rows.Add(r);}
  rep.Heading("4  Rental rates of all equipment");
  var heads=new[]{"Code","Equipment","Operated rate G","Dry rate H","HP","LF","Fuel L/hr K","Fuel /L","Fuel cost M","Lube L/hr N","Lube /L","Lube cost P","Operator Q","With fuel R","Rate used S","Units"};
  var widths=new float[]{4,26,6,6,4,3.5f,5,5,5.5f,5,5,5,5,6,6.5f,3.5f};
  Func<int,bool> used=r=>D(Val(s,r,26))>0;
  rep.Table(heads,rows.Select(r=>new[]{Code(Val(s,r,5)),WbCalc.Text(Val(s,r,6)),P2(Val(s,r,7)),P2(Val(s,r,8)),P4(Val(s,r,9)),P4(Val(s,r,10)),P4(Val(s,r,11)),P2(Val(s,r,12)),P2(Val(s,r,13)),P4(Val(s,r,14)),P2(Val(s,r,15)),P2(Val(s,r,16)),P2(Val(s,r,17)),P2(Val(s,r,18)),P2(Val(s,r,19)),D(Val(s,r,26))>0?P4(Val(s,r,26)):""}),widths,
   x=>x[15]!=""?(Color?)Color.FromArgb(234,243,237):null);
  rep.Paragraph("Shaded rows: equipment used by the pay items of this POW (Units = the largest number of units a DUPA with a quantity needs).",true);
  /* step by step for the equipment used */
  var usedRows=rows.Where(used).ToList();
  rep.Heading("5  Step-by-step rates of the equipment used ("+usedRows.Count+")");
  if(usedRows.Count==0)rep.Paragraph("No equipment is used by a pay item with a quantity yet.",true);
  foreach(var r in usedRows){string code=Code(Val(s,r,5)),name=WbCalc.Text(Val(s,r,6));double hp=D(Val(s,r,9)),lf=D(Val(s,r,10)),h=D(Val(s,r,8));bool full=yes&&h!=0&&hp!=0&&lf!=0&&D(Val(s,r,11))!=0;
   rep.SubTitle(code+"  "+name+(r>=124?"":"  ·  "+P4(Val(s,r,26))+" unit(s)"));
   if(r>=124){rep.Calc("","Lowbed rental per trip","from Hauling - Equipment",P2(Val(s,r,7)));rep.Calc("","Hours","no. of hours from Hauling - Equipment x number of equipment hauled",P4(Val(s,r,23))+" hr");rep.Calc("","Total","units x rate x hours = "+P4(Val(s,r,22))+" x "+P2(Val(s,r,19))+" x "+P4(Val(s,r,23)),P2(Val(s,r,25)),true);continue;}
   if(hp!=0&&lf!=0){rep.Calc("","Fuel consumption K","0.08777 x "+P4(hp)+" x "+P4(lf),P4(Val(s,r,11))+" L/hr");rep.Calc("","Fuel cost M",P4(Val(s,r,11))+" x "+P2(Val(s,r,12)),P2(Val(s,r,13)));
    rep.Calc("","Lubricant N","0.0015 x "+P4(hp),P4(Val(s,r,14))+" L/hr");rep.Calc("","Lubricant cost P",P4(Val(s,r,14))+" x "+P2(Val(s,r,15)),P2(Val(s,r,16)));
    rep.Calc("","Rate with fuel R",P2(h)+" + "+P2(Val(s,r,13))+" + "+P2(Val(s,r,16))+" + "+P2(D(Val(s,r,17))),P2(Val(s,r,18)));}
   rep.Calc("","Rental rate used S",full?"R (ACEL condition YES, dry rate and fuel data given)":"G, ACEL operated rental rate"+(yes?" (dry rate / fuel data not given)":" (ACEL condition NO)"),P2(Val(s,r,19))+" /hr",true);}
  /* signatories as on the FRONT PAGE */
  /* owner, 4 December 2026: "perr hanggang kay maam marianne lang signatory. tanggalin ang border" - Prepared by and Checked and Submitted by only, no frame */
  var sign=new WbPrintJob(render,new List<WbSheet>()).SignatoryData().Take(2).Where(x=>x.Any(t=>t!="")).ToList();
  if(sign.Count>0){rep.Space(30);rep.Bare(96,(g,rc)=>{float w=rc.Width/4;using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var b=ReportPaperScope.MakeFont(ReportPaperScope.Body,FontStyle.Bold))using(var pen=new Pen(Color.Black,0.6f)){
    var mid=new StringFormat{Alignment=StringAlignment.Center};for(int i=0;i<sign.Count;i++){var d=sign[i];float x=rc.X+i*w;g.DrawString(d[0],f,Brushes.Black,x+4,rc.Y+2);float ny=rc.Y+46;
     g.DrawString(d[1],b,Brushes.Black,new RectangleF(x+6,ny,w-12,16),mid);g.DrawLine(pen,x+10,ny+15,x+w-10,ny+15);g.DrawString(d[2],f,Brushes.Black,new RectangleF(x+6,ny+18,w-12,14),mid);g.DrawString(d[3],f,Brushes.Black,new RectangleF(x+6,ny+31,w-12,14),mid);}}});}
  return rep.Build();}
 void PrintPerrSafe(){if(book==null)return;try{using(var doc=PerrDocument())CalculationReportView.ShowReport(this,doc);}catch(Exception ex){AppMessage.Show(ex.Message,"PERR equipment rates");}}
}
}
