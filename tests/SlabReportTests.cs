using System;using System.Linq;using BeamScheduleFormatter;
/* Structural Report workspace, slabs from the RCDC "SLAB DESIGN CALCULATIONS" HTML (owner, 30 November 2026). The sample copies RCDC's loose markup
   (upper-case tags, rows without </tr>, nested tables, "&nbsp" without its semicolon, <sup>) with made-up numbers; no project file is in the repository. */
static class SlabReportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static string R(params string[] c){return "<TR>"+string.Concat(c.Select(x=>"<TD class=style4>"+x))+"\n";}
 [STAThread]static void Main(){
  string html="<html><head><style>.x{}</style></head><body><TABLE>"+R("SLAB DESIGN CALCULATIONS")+R("Project Name",":","Test Project")+R("Analysis File",":","C:\\job\\model.std")+
   R("NOTES:")+R("1.","Density of concrete assumed as 25 kN/cum.")+R("Definitions Of Terms: :")+R("1.","&alpha;f","=","Ratio of flexural stiffness of beam section to flexural stiffness of slab.")+
   R("Code References :")+R("NSCP C101 - 2015")+R("","Item","","CLAUSE / TABLE")+R("1.","Vc",":","422.6.5")+"</TABLE>"+
   /* a two-way slab */
   "<TABLE>"+R("<STRONG>Slab No</STRONG>. :","<STRONG>S1</STRONG>")+R("Level","=","3.5 m","")+R("Grade Of Concrete","=","C28")+R("Long Span, Ly","=","6.000","m")+R("Short Span, Lx","=","4.000","m")+
   R("Slab Thickness","=","150.000","mm")+R("Clear Cover","=","20.000","mm")+R("Total Load, TL (ultimate)","=","10.000","kN/sqm")+R("Span","=","2-Way","")+R("Load Combination","=","1.2 DL + 1.6 LL")+
   "<TR><TD colspan=5><TABLE>"+R("","Short Span","Long Span")+R("","Side1","Side2","Side1","Side2")+R("Beam")+R("B (mm)","300","300","250","250")+R("D (mm)","600","600","500","500")+
   R("Ib (mm<sup>4</sup>) &nbsp;&nbspx10<sup>6</sup>","5400","5400","2604","2604")+R("Ln (mm)","3700","5750")+R("","Ly/Lx","Lx/Ly")+R("","1.5","0.67")+R("Bottom")+R("Design Moment M1, M3 (kNm)","10.5","8.2")+"</TABLE>"+
   R("Design Moments:")+R("Short Span Positive Moment At Midspan -")+R("","M1","=","10.500","kNm")+R("","Area Of Reinforcement Required (BM)","=","250.000","sqmm/m")+R("","Reinforcement Provided","=","#10 @ 300 C/C")+R("","","=","262.000","sqmm/m")+
   R("Short Span Negative Moment At Continuous")+R("Support -")+R("","M2","=","14.000","kNm","","M2 (per m)","=","M2/Effective Width","")+R("","Area Of Reinforcement Required (BM)","=","330.000","sqmm/m")+R("","Reinforcement Provided","=","#10 @ 200 C/C")+R("","","=","393.000","sqmm/m")+
   R("Shear Check :")+R("Along Short Span")+R("","Vsx (TL(ultimate) x Lx / 4)","=","10.000","kN")+R("","Nominal Shear, &Phi;Vc","=","80.000","kN")+R("","","&gt;","10.000","Slab Is Safe In Shear")+"</TABLE>"+
   /* a one-way slab */
   "<TABLE>"+R("Slab No . :","S2")+R("Long Span, Ly","=","5.000","m")+R("Short Span, Lx","=","1.800","m")+R("Slab Thickness","=","100.000","mm")+R("Span","=","1-Way","")+R("End Conditions","=","End Span")+
   R("Design")+R("Moments:")+R("Short Span Positive Moment at Mid Span")+R("-")+R("","Moment Coefficient, M1","=","0.0710","")+R("","Area Of Reinforcement Required (BM)","=","80.000","sqmm/m")+R("","Reinforcement Provided","=","#10 @ 150 C/C")+R("","","=","524.000","sqmm/m")+
   R("All Other Sections provide Minimum Steel @ 0.18% -")+R("","Area Of Reinforcement Required","=","180.000","sqmm/m")+R("","Reinforcement Provided","=","#10 @ 150 C/C")+R("","","=","524.000","sqmm/m")+
   R("Shear Check :")+R("","Vsx (SF1 x TL(ultimate) x Lx)","=","90.000","kN")+R("","Nominal Shear, &Phi;Vc","=","60.000","kN")+"</TABLE></body></html>";
  Check(RcdcSlabs.IsSlab(html),"recognised as a slab design calculation");
  var p=new SlabProject();RcdcSlabs.Parse(p,html);
  Check(p.Header["Project Name"]=="Test Project"&&p.Notes.Count==1&&p.Terms.Count==1&&p.Terms[0][0]=="αf"&&p.CodeReferences.Count==1&&p.Code=="NSCP C101 - 2015","report head");
  Check(p.Slabs.Count==2&&p.Slabs[0].Mark=="S1"&&p.Slabs[1].Mark=="S2","two slabs");
  var s=p.Slabs[0];Check(s.TwoWay&&Math.Abs(s.Lx-4)<1e-9&&Math.Abs(s.Ly-6)<1e-9&&Math.Abs(s.H-150)<1e-9,"spans and thickness");
  Check(s.Grid.Any(r=>r[0]=="Ib (mm⁴) ×10⁶"),"superscripts and the semicolon-less &nbsp in the moment table");
  var neg=s.Find("Short Span Negative");Check(neg!=null&&neg.Title=="Short Span Negative Moment At Continuous Support","title split over two rows joined ("+(neg==null?"":neg.Title)+")");
  Check(neg.Lines.Any(l=>l.Label=="M2 (per m)"&&l.Value=="M2/Effective Width"),"two statements on one row");
  Check(RcdcSlab.Bars(s.Find("Short Span Positive"))=="Ø10 @ 300 C/C"&&Math.Abs(RcdcSlab.AsProv(s.Find("Short Span Positive"))-262)<1e-9&&Math.Abs(RcdcSlab.AsReq(s.Find("Short Span Positive"))-250)<1e-9,"bars with the diameter sign, required and provided steel");
  Check(Math.Abs(s.SteelRatio-250/262.0)<1e-9&&Math.Abs(s.ShearRatio-0.125)<1e-9,"largest steel and shear ratios");
  Check(SlabReport.Part(s.Find("Short Span Positive"))=="SB"&&SlabReport.Part(neg)=="ST","parts of the slab");
  var o=p.Slabs[1];Check(!o.TwoWay&&o.Find("Short Span Positive Moment at Mid Span")!=null&&SlabReport.Part(o.Find("All Other Sections"))=="D","one-way slab blocks");
  Check(o.ShearRatio>1,"a shear ratio over 1 is reported ("+o.ShearRatio+")");
  var doc=SlabReport.Build(p).Build();Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");
  using(var bmp=new System.Drawing.Bitmap(600,850))using(var g=System.Drawing.Graphics.FromImage(bmp))for(int i=0;i<doc.Sheets.Count;i++)doc.Draw(g,i);
  /* slab groups: automatic arrangement, a group the owner made, report group by group */
  int made=SlabGroups.Auto(p,true);Check(made==2&&p.Slabs.All(x=>System.Text.RegularExpressions.Regex.IsMatch(x.Group,@"^\d+S-00[12]$")),"automatic groups ("+string.Join(",",p.Slabs.Select(x=>x.Group))+")");
  foreach(var x in p.Slabs)x.Group="2S-010";p.Slabs[1].Group="2S-002";var ord=SlabGroups.Ordered(p);Check(ord.Count==2&&ord[0].Key=="2S-002"&&ord[1].Key=="2S-010","groups in natural name order");
  foreach(var x in p.Slabs)x.Group="2S-001";ord=SlabGroups.Ordered(p);Check(ord.Count==1&&ord[0].Value.Count==2&&SlabGroups.Governing(ord[0].Value)==p.Slabs[1],"one group of two slabs, governing slab");
  var gdoc=SlabReport.Build(p).Build();using(var bmp=new System.Drawing.Bitmap(600,850))using(var g=System.Drawing.Graphics.FromImage(bmp))for(int i=0;i<gdoc.Sheets.Count;i++)gdoc.Draw(g,i);Check(gdoc.Sheets.Count>=3,"grouped report");
  /* sample pages for the CI artifact DTCE-Workspace-Previews, drawn with the Windows report font (Bahnschrift) - owner: "banschrift kasi ang imodel mo" */
  try{System.IO.Directory.CreateDirectory("test-results");for(int i=0;i<Math.Min(4,gdoc.Sheets.Count);i++)using(var bmp=new System.Drawing.Bitmap((int)(gdoc.WidthOf(i)*2),(int)(gdoc.HeightOf(i)*2))){bmp.SetResolution(144,144);using(var g=System.Drawing.Graphics.FromImage(bmp))gdoc.Draw(g,i);bmp.Save("test-results/ui-report-slab-p"+(i+1)+".png",System.Drawing.Imaging.ImageFormat.Png);}}catch(Exception ex){Console.WriteLine("sample pages not saved: "+ex.Message);}
  var empty=SlabReport.Build(new SlabProject()).Build();Check(empty.Sheets.Count>=1,"empty project still gives the basis page");
  /* 1 December 2026: "<" before a Greek letter is text, not a tag ("Vu<φVc" was lost with the rest of the cell) */
  {var p2=new SlabProject();RcdcSlabs.Parse(p2,"<html><body><TABLE>"+R("SLAB DESIGN CALCULATIONS")+"</TABLE><TABLE>"+R("Slab No . :","S9")+R("Short Span, Lx","=","2.000","m")+"<TR><TD>Check</TD><TD>=</TD><TD>Vu<φVc, Hence OK</TD></TR>\n"+R("Span","=","1-Way","")+"</TABLE></body></html>");
   Check(p2.Slabs.Count==1&&p2.Slabs[0].Value("Check")=="Vu<φVc, Hence OK"&&Math.Abs(p2.Slabs[0].Lx-2)<1e-9,"Vu<φVc kept as text ("+(p2.Slabs.Count>0?p2.Slabs[0].Value("Check"):"no slab")+")");}
  /* 1 December 2026: "<" starts a tag only before a known tag name - "Mu<Mn", "Vu<Vc" stay as text */
  {var rr=RcdcSlabs.Rows("<TABLE><TR><TD>Mu<Mn<TD>Vu<Vc, <B>Hence</B> OK<TD>x<sup>2</sup></TABLE>");Check(rr.Count==1&&rr[0][0]=="Mu<Mn"&&rr[0][1]=="Vu<Vc, Hence OK"&&rr[0][2]=="x²","slab cells keep \"Mu<Mn\" / \"Vu<Vc\" ("+(rr.Count>0?string.Join(" | ",rr[0]):"none")+")");}
  /* v16.3.31 (owner, 8 December 2026): the Structural Report saves its files, groups and options (*.structural.xml) and opens them again */
  {string dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"dtce-sr-"+Guid.NewGuid().ToString("N"));System.IO.Directory.CreateDirectory(dir);string shtml=System.IO.Path.Combine(dir,"slab.html");
   System.IO.File.WriteAllText(shtml,"<html><body><TABLE>"+R("SLAB DESIGN CALCULATIONS")+"</TABLE><TABLE>"+R("Slab No . :","S9")+R("Short Span, Lx","=","2.000","m")+R("Span","=","1-Way","")+"</TABLE></body></html>");
   string xml=System.IO.Path.Combine(dir,"r.structural.xml");System.IO.File.WriteAllText(xml,"<StructuralReport><File path=\""+System.Security.SecurityElement.Escape(shtml)+"\"/><SlabGroup slab=\"S9\" group=\"2S-001\"/><GroupName key=\"k1\" name=\"CG-A\"/><Options steps=\"0\" footRows=\"7\"/></StructuralReport>");
   ProjectFiles.Suspended=true;/* no entry in the saved-file list of the current project */using(var f=new StructuralReportForm()){f.OpenFile(xml);string back=f.Xml();
    Check(f.ProjectKind=="structural"&&f.CanSaveToProject&&!f.ProjectDirty,"Structural Report part of the project, opened = not dirty");
    Check(back.Contains("slab.html")&&back.Contains("slab=\"S9\" group=\"2S-001\"")&&back.Contains("key=\"k1\" name=\"CG-A\"")&&back.Contains("steps=\"0\"")&&back.Contains("footRows=\"7\""),"files, slab group, group name and options back: "+back);
    string again=System.IO.Path.Combine(dir,"again.structural.xml");f.SaveToProject(again).Wait();Check(System.IO.File.ReadAllText(again).Contains("2S-001"),"saved again");}
   System.IO.Directory.Delete(dir,true);}
  Console.WriteLine("SlabReportTests: "+checks+" checks passed");}
}
