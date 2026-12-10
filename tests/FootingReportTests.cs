using System;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* Structural Report, Foundations (RCDC) (owner, 2 December 2026). Made-up RCDC rows; the owner's files are project data and are not in the repository. */
static class FootingReportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static string Row(params string[] c){return "<tr>"+string.Join("",c.Select(x=>"<td>"+x+"</td>"))+"</tr>";}
 static string Html(string title,string body){return "<html><body><table>"+Row(title)+Row("Project Name",":","Sample")+Row("Analysis File",":","model.std")+"</table><table>"+body+"</table></body></html>";}
 static void Main(){
  var sum=Html("FOOTING DESIGN SUMMARY",Row("Footing No:","F1")+Row("Column No:","C1,C2 (500 mm X 600 mm)")+Row("Footing Type:","Pad")+Row("Concrete Grade:","C28")+Row("Steel Grade:","Fy420")
   +Row("Size (LxBxD)","Bot @ L","Bot @ B","Top @ L","Top @ B","Shear @ L","Shear @ B","SFR")+Row("2000x1800x400","10-#16 @ 200","9-#16 @ 200","8-#12 @ 250","8-#12 @ 250","-","-","-"));
  var calc=Html("FOOTING DESIGN CALCULATIONS",Row("Code References:")+Row("Sr.No.","Item","","Clause / Table")+Row("1.","Vc",":","422.6.5")
   +Row("Footing No",":","F1","")+Row("Column No",":","C1,C2","( 500 mm X 600 mm)")+Row("Concrete Grade",":","C28","")+Row("Steel Grade",":","Fy420","")+Row("Clear Cover",":","75 mm","")+Row("Dfd",":","1.5 m","")
   +Row("Soil Bearing Capacity","=","150","kN/sqm")+Row("Permissible area of loss of contact","=","50","%")+Row("Footing Size (L x B x D)",":","2000mm X 1800mm X 400mm")
   +Row("Check For Maximum Soil Pressure:")+Row("Critical Column No","=","C2")+Row("Critical Analysis Load Combination","=","2001")+Row("Critical Load Combination","=","[7] : (LOAD 1: DL) +(LOAD 2: LL)")+Row("Pcomb","=","300","kN")+Row("Mx","=","-12","kNm")+Row("My","=","20","kNm")+Row("Maximum Soil Pressure","=","140","kN/sqm")+Row("Allowable Soil Pressure","=","1.25x150","kN/sqm")+Row("","=","187.5","kN/sqm")
   +Row("Check For Sliding:")+Row("Factor of safety","=","1.5","")+Row("Factor of safety available","=","Resisting Force / Sliding Force")+Row("","=","2.4","")
   +Row("Check For Overturning:")+Row("Along Width:")+Row("Factor of safety","=","1.50","")+Row("Overturning Factor of safety","=","5.2","")
   +Row("Design For Bending:")+Row("Bottom Reinforcement Along L:")+Row("Ast Rqd","=","1200","sqmm")+Row("Ast Prv (Distributed Across Total Width)","=","10 - #16 @ 200","")+Row("","=","2010.62","sqmm")
   +Row("Design For Shear:")+Row("One Way Shear Along L:")+Row("Vu","=","SPu X (Loff - d) X B")+Row("","=","180","kN")+Row("ΦVc","=","300","kN")+Row("Vu","<","ΦVc")
   +Row("Design For Punching Shear:")+Row("Vu","=","{ SPu [ (L x B)- (Leff x Beff)]}","","=","500","kN","ΦVn","=","1200","kN","ΦVc","=","800","kN")+Row("Vu","<","ΦVc","No Shear Reinforcement Required")
   +Row("Load Transfer Check For Load Transfer From Column To Footing")+Row("Pu","=","900","kN")+Row("Φ 1 Pnb","=","Φ 1 X 0.85 X Fck X Modification Factor X Column Area","","=","9000","kN"));
  var press=Html("PRESSURE CHECK FOR ALL LOAD COMBINATIONS",Row("Load Combinations (L / C):")+Row("","L/C No","Analysis No","Load Definition")+Row("","1","2001","(LOAD 1: DL) +(LOAD 2: LL)")+Row("","2","2002","0.6 (LOAD 1: DL) +0.7 (LOAD 3: EQ+X)")
   +Row("Footing No","=","F1","")+Row("Column No","=","C1,C2","")+Row("Soil Pressure Checks Table (C1):")+Row("L / C","Analysis L/C No","Analysis Forces","Max","Min","SBC Increase (%)","Permissible Net SBC (kN/sqm)","Loss of Contact (%)")
   +Row("1","2001","400","5","6","120","80","0","150","0")+Row("2","2002","200","10","30","160","-5","25","187.5","8"));
  var p=new FootingProject();RcdcFootings.Parse(p,sum);RcdcFootings.Parse(p,calc);RcdcFootings.Parse(p,press);
  Check(p.Footings.Count==1,"one footing from the three files");var f=p.Footings[0];
  Check(f.Mark=="F1"&&f.Columns=="C1,C2"&&f.Cx==500&&f.Cy==600&&f.L==2000&&f.B==1800&&f.D==400&&f.Fc==28&&f.Fy==420&&f.Cover==75,"data: "+f.L+"x"+f.B+"x"+f.D+" col "+f.Cx+"x"+f.Cy);
  Check(f.Bars["Bot @ L"]=="10-Ø16 @ 200"&&p.Combos.Count==2&&p.CodeRefs.Count==1,"bars, combinations, code references");
  Check(f.Pressures.Count==2&&f.Pressures[1].Max==160&&f.Pressures[1].Allow==187.5&&f.Pressures[1].Loss==8,"pressure rows");
  Check(f.Num("Maximum Soil",null,"Allowable Soil Pressure")==187.5,"a continued statement takes its final value");
  Check(f.Exact("Sliding",null,"Factor of safety")==1.5&&f.Num("Sliding",null,"Factor of safety available")==2.4,"sliding: required vs available");
  Check(f.Num("Punching",null,"Vu")==500&&f.Num("Punching",null,"Vc")==800,"several statements in one row");
  var ck=FootingReport.Checks(f);Func<string,FootingCheck> c=n=>ck.First(x=>x.Name.StartsWith(n));
  Check(Math.Abs(c("Maximum soil").Ratio-140/187.5)<1e-9,"max pressure ratio");Check(Math.Abs(c("Soil pressure, all").Ratio-160/187.5)<1e-9,"governing pressure of all combinations (L/C 2: 160/187.5)");
  Check(c("Minimum soil").Result=="OK","loss of contact 8 % within the permitted 50 %: "+c("Minimum soil").Result+" "+c("Minimum soil").Capacity);
  Check(Math.Abs(c("Sliding").Ratio-1.5/2.4)<1e-9&&c("Sliding").Result=="OK","sliding FS 2.4 >= 1.5");Check(c("Overturning along width").Result=="OK","overturning");
  Check(Math.Abs(c("Flexure, bottom along L").Ratio-1200/2010.62)<1e-9,"flexure ratio");Check(Math.Abs(c("One-way shear along L").Ratio-0.6)<1e-9,"one-way shear 180/300");
  Check(Math.Abs(c("Punching").Ratio-500/800.0)<1e-9&&Math.Abs(c("Bearing").Ratio-0.1)<1e-9,"punching and bearing");
  /* base pressure corners: the RCDC qmax / qmin at the corners, the difference shared by Mx / Zx and My / Zy */
  var gp=FootingReport.Governing3D(f);Check(gp==f.Pressures[1],"governing pressure row for the 3D view");
  var qc=FootingReport.Corners(f,new FootingPressure{Max=150,Min=50,Mx=0,My=10});Check(Math.Abs(qc.Max()-150)<1e-9&&Math.Abs(qc.Min()-50)<1e-9&&Math.Abs(qc[0]-qc[3])<1e-9&&qc[1]>qc[0],"My alone varies the pressure along L: "+string.Join(", ",qc));
  qc=FootingReport.Corners(f,new FootingPressure{Max=150,Min=50,Mx=-5,My=5});Check(Math.Abs(qc.Max()-150)<1e-9&&Math.Abs(qc.Min()-50)<1e-9,"both moments: corners reach qmax and qmin");
  var gl=FootingReport.GoverningLoads(f);var gm=gl.FirstOrDefault(x=>x.Check=="Maximum soil pressure");
  Check(gm!=null&&gm.Column=="C2"&&gm.Analysis=="2001"&&gm.P==300&&gm.Mx==-12&&gm.My==20&&!gm.Factored&&gm.Combo.StartsWith("[7]"),"governing load of the maximum soil pressure");
  var doc=FootingReport.Build(p,true,5).Build();Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");
  Check(RcdcFootings.IsFooting(calc)&&RcdcFootings.IsFooting(press)&&!RcdcBeams.IsBeam(calc),"files told apart by title");
  Console.WriteLine("FootingReportTests: "+checks+" checks passed");}
}
