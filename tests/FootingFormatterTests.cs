using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text;using System.Text.RegularExpressions;using BeamScheduleFormatter;
/* Foundation Schedule Formatter (owner, 11 December 2026). A made-up RCDC footing schedule in the layout RCDC writes (centred TEXT, header
   captions, one row per footing) - the owner's files are project data. */
static class FootingFormatterTests {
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
   new[]{"FC3","C4,C5","Combined","-","5800","3500","350","-","#20@300 C/C","#20@200 C/C","-","-","#12@150 C/C","-","-","Strap side"}};
  var xs=new[]{1250,4000,7000,9250,10750,12250,13750,15250,17750,21250,24750,28250,31750,35250,38750,42250};
  for(int r=0;r<rows.Length;r++)for(int c=0;c<16;c++)Text(sb,"Text",xs[c],-2350-700*r,225,rows[r][c]);
  return sb.Append("0\nENDSEC\n0\nEOF\n").ToString();}
 static void Main(){string raw=Schedule(),material;var rows=FootingScheduleReader.Read(raw,out material);
  Check(material=="C28:Fy420"&&rows.Count==3,"title material and three rows: "+material+" "+rows.Count);
  Check(rows[0].Mark=="FC1"&&rows[0].Columns=="C1,C2"&&rows[0].L=="2300"&&rows[0].D1=="300"&&rows[0].BotB=="#20@300 C/C"&&rows[0].BotL=="#20@250 C/C"&&rows[0].TopL=="#16@300 C/C","cells by their header");
  Check(rows[2].Type=="Combined"&&rows[2].StirB=="#12@150 C/C"&&rows[2].Remarks=="Strap side"&&rows[2].B=="3500","stirrups and remarks");
  Check(FootingFormatter.BarText("#20@300 C/C",2300,75,true)=="9 - %%C20mm C/C","count ceil((2300-150)/300)+1 = 9");Check(FootingFormatter.BarText("#20@250",3500,75,false)=="%%C20mm @ 250mm C/C","spacing form");
  Check(FootingFormatter.TypeText("Pad")=="ISOLATED CONCENTRIC"&&FootingFormatter.TypeText("Combined")=="COMBINED RECTANGULAR","template type words");
  var res=FootingFormatter.Build(raw,"F",true,75,true);Check(res.Groups.Count==2&&res.Groups[0].Originals=="FC1, FC2"&&res.Groups[0].Columns=="C1,C2,C3"&&res.Groups[0].Mark=="F-001","identical footings merged");
  var g=res.Groups[1];Check(g.Cells[1]=="COMBINED RECTANGULAR"&&g.Cells[3]=="3500"&&g.Cells[4]=="5800"&&g.Cells[7]=="20 - %%C20mm C/C"&&g.Cells[8]=="18 - %%C20mm C/C"&&g.Cells[9]=="--","combined footing cells: "+string.Join(" | ",g.Cells));
  Check(res.Notes.Count(n=>n.Contains("stirrups")&&n.Contains("FC3"))==1,"stirrups noted (the template has no stirrup column)");
  Check(res.Notes.Count(n=>n.StartsWith("Square footings")&&n.Contains("FC1, FC2")&&!n.Contains("FC3"))==1&&res.Groups[0].Cells[7]=="9 - %%C20mm C/C"&&res.Groups[0].Cells[8]=="10 - %%C20mm C/C","v16.10.26: square footings with different bars B / L only noted, bars kept: "+string.Join(" / ",res.Notes));
  Check(FootingFormatter.Build(raw,"F",false,75,true).Groups.Count==3,"one row per footing without merging");
  Check(res.Drawing.ModelEntities().Where(e=>e.Type=="MTEXT"&&Regex.IsMatch(e.Get(1),@"^F-\d{3}$")).Select(e=>e.Get(7)+"|"+e.Num(40)).Distinct().SingleOrDefault()=="A 2.00B|2","footing marks plain, text style A 2.00B, 2.0 high");
  var path=Path.Combine(Path.GetTempPath(),"ftg-"+Guid.NewGuid().ToString("N")+".dxf");try{FootingFormatter.Export(res,path);var back=FootingFormatter.ReadRevised(Dxf.Read(path));
   Check(back.Count==2&&back[0][0]=="F-001"&&back[1][4]=="5800"&&back[1][7]=="20 - %%C20mm C/C","written schedule read back");
   var texts=Dxf.Read(path).ModelEntities().Where(e=>e.Type=="MTEXT").Select(SlabFormatter.Plain).ToList();Check(texts.Contains("SCHEDULE OF FOUNDATION")&&texts.Contains("FC1, FC2: C1,C2,C3")&&!texts.Contains("ISOLATED CONCENTRIC ")&&texts.Any(t=>t.Contains("C28:FY420")),"template header kept, sample rows left out, references and materials");}
  finally{if(File.Exists(path))File.Delete(path);}
  /* v16.10.22: the RCDC foundation layout (made-up: footing marks on "Footing Nos", column numbers on "Column Nos") gets the new marks */
  var lsb=new StringBuilder("0\nSECTION\n2\nENTITIES\n");foreach(var t in new[]{new object[]{0,0,"FC1"},new object[]{6000,0,"FC2"},new object[]{12000,0,"FC3"},new object[]{20000,0,"FC9"}})Text(lsb,"Footing Nos",Convert.ToDouble(t[0]),Convert.ToDouble(t[1]),225,(string)t[2]);
  Text(lsb,"Column Nos",0,600,200,"C1");Text(lsb,"Grid Line",0,3000,300,"1");lsb.Append("0\nLINE\n8\n0\n10\n0\n20\n0\n11\n20000\n21\n0\n0\nENDSEC\n0\nEOF\n");
  string lay=Path.Combine(Path.GetTempPath(),"ftgl-"+Guid.NewGuid().ToString("N")+".dxf"),lay2=lay+".2.dxf";File.WriteAllText(lay,lsb.ToString());File.WriteAllText(lay2,raw);
  try{string sch,lo;FootingFormatterForm.Split(new[]{lay,lay2},out sch,out lo);Check(sch==lay2&&lo==lay,"one pick: the schedule and the layout told apart");
   var c=FootingFormatterForm.CombineWithLayout(res,lay);var labels=c.Drawing.Records.Where(e=>e.Type=="TEXT"&&(e.Get(8)=="Footing Nos"||e.Get(8)=="Column Nos"||e.Get(8)=="Grid Line")).Select(e=>e.Get(1)).ToList();
   Check(c.Replaced==3&&labels.Count(t=>t=="F-001")==2&&labels.Contains("F-002")&&labels.Contains("FC9")&&labels.Contains("C1")&&labels.Contains("1")&&c.Unmatched.Contains("FC9"),"layout footing marks replaced (FC1, FC2 -> F-001; FC3 -> F-002), FC9 / columns / grid kept: "+string.Join(",",labels));
   bool two=false;try{FootingFormatterForm.Split(new[]{lay2,lay2},out sch,out lo);}catch(Exception){two=true;}Check(two,"two schedules refused");}
  finally{if(File.Exists(lay))File.Delete(lay);if(File.Exists(lay2))File.Delete(lay2);}
  bool refused=false;try{FootingScheduleReader.Read("0\nSECTION\n2\nENTITIES\n0\nENDSEC\n0\nEOF\n",out material);}catch(Exception){refused=true;}Check(refused,"a DXF without the footing schedule is refused");
  Console.WriteLine("FootingFormatterTests: "+checks+" checks passed");}
}
