using System;using System.IO;using System.Linq;using BeamScheduleFormatter;
/* Structural Report workspace, columns from the RCDC HTML reports (owner, 30 November 2026). The samples below copy the loose markup of RCDC
   (rows without </tr>, a table left open, entities) with made-up numbers; the owner's own files are not part of the repository. */
static class StructuralReportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static string Row(params string[] c){return "<tr>"+string.Concat(c.Select(x=>"<td class=\"QCompute\">"+x+"</td>"))+"</tr>";}
 static string Tab(params string[] rows){return "<table>"+string.Concat(rows)+"</table>";}
 const string Head="<html><head><style type=text/css>.x{WIDTH:20%}</style></head><body>";
 static string Header(string title){return Tab(Row(title),Row(),Row("Project Name",":","Unassigned"),Row("Design File",":","F:\\Job\\Structure1-Column-1.rcdx"),Row("Analysis File",":","F:\\Job\\Structure1.std"));}
 static readonly string Combos=Tab(Row("","L/C No","Analysis No","Load Definition"),Row("","1","1001","1.4 (LOAD 5: DL)"),Row("","2","1002","1.2 (LOAD 5: DL) +1.6 (LOAD 6: LL1)"));
 [STAThread]static void Main(){
  var p=new RcdcProject();
  /* design summary: a column group and a combined-wall element */
  string summary=Head+Header("COLUMN DESIGN SUMMARY")+Tab(Row("Design Code:","NSCP C101 - 2015","Load Combinations :"))+Combos+
   Tab(Row("Levels :","1.","FOUNDATION"),Row("","2.","0 m"),Row("","3.","5.1 m"))+
   Tab(Row("Column/Wall : C9 , C20"),Row("FrameType : Lateral"))+
   Tab(Row("Level","Size (mm)","Material","LC","Analysis LC No","P (kN)","Mx (kNm)","My (kNm)","Pt (%)","Interaction Ratio","Main Reinforcement","Links"),
    Row("1 TO 4","500 X 500","C35 : Fy420 : Fy420","83","1083","246.19","2.52","-83.42","1.15","0.3","4-#20 + 8-#16","#10 @ 75 + #10 @ 200"),
    Row("4 TO 14","500 X 500","C35 : Fy420 : Fy420","71","1071","-128.3","-0.18","-147.8","1.15","1.04","4-#20 + 8-#16","#10 @ 75 + #10 @ 200"))+
   Tab(Row("Combined Wall : CW1 &nbsp;&nbsp; Column/Wall : C2"),Row("FrameType : Ductile"))+
   Tab(Row("Level","Size (mm)","Material","LC","Analysis LC No","P (kN)","Mx (kNm)","My (kNm)","Pt (%)","Interaction Ratio","Main Reinforcement","Links"),
    Row("1 TO 4","175 X 7500","C35 : Fy420 : Fy420","96","1096","-525.05","7395.42","0.65","0.72","0.61","44-#10 + 40-#10 + 44-#10","#10 @ 200"))+"</body></html>";
  var f1=Rcdc.Read(p,summary,"DESIGN_SUMMARY.html");Check(f1.Kind==RcdcKind.Summary,"summary recognised by its title");
  Check(p.Combos.Count==2&&p.Combos[1].AnalysisNo=="1002","load combinations read");Check(p.Code=="NSCP C101 - 2015","design code read");
  Check(p.Groups.Count==2&&p.Groups[0].Columns=="C9,C20"&&p.Groups[0].Rows.Count==2&&Math.Abs(p.Groups[0].Rows[1].Ratio-1.04)<1e-9,"column group with two level ranges");
  Check(p.Groups[1].Wall=="CW1"&&p.Groups[1].Columns=="C2"&&p.Groups[1].FrameType=="Ductile","combined wall element with &nbsp; between the names");
  Check(p.Header["Analysis File"]=="F:\\Job\\Structure1.std","header values");
  /* design calculations: sway table, one column level with a malformed row (no </tr>) and a combined wall element */
  string calc=Head+Header("COLUMN DESIGN CALCULATIONS")+Tab(Row("Code References:"),Row("Sr.No","Element","","Clause / table"),Row("1","Minimum area of longitudinal reinforcement for column",":","418.7.4"))+
   Tab(Row("For Global-X Direction"))+Tab(Row("Level","Load Combination Analysis","Storey Height (m)","Gravity Load P (kN)","Relative Displacements (mm)","Storey Shear (kN)","Stability Index (Q)","Sway Condition"),Row("A","B","C","D","B x C / (A x D)"),
    Row("0 m to 5.1 m","1062","5.1","48891.77","2.78","2905.7","0.009","Non Sway"))+
   Tab(Row("General Data"),Row("Column No.",":","C9,C20"),Row("Level",":","0 m To 5.1 m",""),Row("Frame Type","=","Lateral",""),Row("Consider Ductile","=","Yes","Type of Frame","=","Special",""),Row("Column B","=","500","mm"),Row("Column D","=","500","mm"),Row("Clear Cover, Cc","=","40","mm"),Row("Clear Floor Height @ lux","=","4835","mm"))+
   Tab(Row("Flexural Design (Analysis Forces)",""),Row("Analysis Reference No.","=","211028",""),Row("Load Combination","=","[71] : 0.9 (LOAD 5: DL)",""),Row("Critical Location","=","Top Joint",""))+
   Tab(Row("Final Critical Design Forces",""),Row("Pu","=","-128.3","kN"),Row("Mux","=","-0.18","kNm"),Row("Muy","=","-147.8","kNm"))+
   Tab(Row("Φ Pn, Max Check",""),Row("Critical Analysis Load Combination","=","1061",""),Row("Pu","=","377.17","kN"),Row("Pt Calculated","=","1.15",""),Row("φ Pn, Max","=","4448.92","kN"),Row("","","Pu &lt; φ Pn, Max","Hence, OK"))+
   "<table><tr><td>Interaction Principle (Discrete Action)</td><tr><td>Reinforcement Provided</td><td>=</td><td>4-#20 + 8-#16</td><td></td><tr><td>Load Angle</td><td>=</td><td>Tan -1 (Muy/Mux)</td><td></td><tr><td></td><td>=</td><td>89.93</td><td>deg</td>"+
   "<tr><td>MRes</td><td>=</td><td>147.8</td><td>kNm</td><tr><td>( φ ) MCap</td><td>=</td><td>207.33</td><td>kNm</td><tr><td>Capacity Ratio</td><td>=</td><td>MRes/ MCap</td><td></td><tr><td></td><td>=</td><td>0.713 &lt; 1</td><td></td></table>"+
   Tab(Row("Beam Capacity At Joint:"),Row("Level","=","5.1 m","Analysis Reference Number","=","C9"))+
   Tab(Row("Design Of Links"),Row("No of bars along D","=","3",""),Row("No of bars along B","=","5",""),Row("AshD (Max (AshD1, AshD2))","=","247.5","sqmm"),Row("AshD Provided","=","314.16","sqmm"),Row("Provided Links","=","#10@75","c/c"),Row("Zone length","=","500","mm"))+
   Tab(Row("","Required","Provided"),Row("","Normal Design","Shear Design","Ductile Design","Normal Zone","Ductile Zone"),Row("Link Rebar Number","10","---","10","10","10"),Row("Spacing","200","---","75","200","75"))+
   Tab(Row("Combined Wall No.","=","CW1",""),Row("Elements","=","C1,C2",""),Row("Level",":","0 m To 5.1 m",""),Row(),Row("General Data"),Row("Column No.",":","C1"))+
   Tab(Row("Flexural Design (Analysis Forces)",""),Row("Analysis Reference No.","=","213001",""))+
   Tab(Row("General Data"),Row("Wall No.",":","C2"),Row("Wall B","=","175","mm"),Row("Wall D","=","7500","mm"))+
   Tab(Row("Flexural Design (Analysis Forces)",""),Row("Analysis Reference No.","=","SWREAR-2",""))+"</body></html>";
  var f2=Rcdc.Read(p,calc,"DESIGN_CALCULATIONS.html");Check(f2.Kind==RcdcKind.Calculations,"calculations recognised");
  Check(p.Sway.Count==1&&p.Sway[0].Rows.Count==1&&p.Sway[0].Rows[0][6]=="0.009","stability index storey read (the A-D row skipped)");
  Check(p.CodeReferences.Count==1&&p.CodeReferences[0][1]=="418.7.4","code references read");
  Check(p.Designs.Count==3,"three designs: column group, wall column C1, wall C2 ("+p.Designs.Count+")");
  var d=p.Designs[0];Check(d.Columns=="C9,C20"&&d.Level=="0 m To 5.1 m"&&d.Wall=="","the joint level 5.1 m does not replace the design level ("+d.Level+")");
  Check(d.Value("MRes")=="147.8 kNm"&&d.Value("Capacity Ratio value")=="0.713 < 1"&&d.Value("Load Angle value")=="89.93","capacity values read from rows without </tr>");
  Check(d.Value("Type of Frame")=="Special"&&d.Value("Reinforcement Provided")=="4-Ø20 + 8-Ø16","second pair on a row and the reinforcement");
  Check(p.Designs[1].Wall=="CW1"&&p.Designs[1].Columns=="C1"&&p.Designs[1].Level=="0 m To 5.1 m","wall element C1 takes the level of the combined wall");
  Check(p.Designs[2].Kind=="Wall"&&p.Designs[2].Columns=="C2"&&p.Designs[2].Wall=="CW1","wall C2");
  /* joint checks and joint flexure for every combination */
  Func<string,string> joint=title=>Head+Header(title)+Tab(Row("General Data:"))+Tab(Row("Column No.",":","C10",""),Row("Joint at Level",":","0 m",""))+
   Tab(Row("","Column Below","Column Above"),Row("Member Number","111005","211005"),Row("Column Size (mm)","500 X 500","500 X 500"))+
   Tab(Row("Beam Size","Beam angle w.r.t. column Ly","Moment Capacity for Top Reinforcement"),Row("(mm)","(deg)","Mu (kNm)"),
    Row("300 x 500","0","33.6","0.91","436.1","452.4","71.71","0","0.91","436.1","452.4","71.64","71.71","0","71.64","0"),Row("300 x 500","180","33.27","1.05","436.1","452.4","71.71","0","1.05","436.1","452.4","71.64","71.71","0","71.64","0"))+
   Tab(Row("Effective Moment for Beam"),Row("Mnb (kNm)","MAX(...)","MAX(...)"),Row("143.35","71.71"))+
   (title.Contains("FLEXURE")?"<table><tr><td>Load Combination</td><td>Top Column</td></tr><tr><td>60</td><td>656.68</td><td>736.36</td><td>633.8</td><td>644.28</b></td><td>1278.08</td><td>8.92</td><td>633.8</td><td>644.28</td><td>1278.08</td><td>17.82</td><tr><td>61</td><td>658.08</td><td>738.11</td><td>633.98</td><td>644.51</td><td>1278.49</td><td>8.92</td><td>633.98</td><td>644.51</td><td>1278.49</td><td>17.83</td></table>":
    Tab(Row("Check for Column Flexural Capacity"),Row("Critical Load Combination Top","[96] : 0.68 (LOAD 5: DL)","[96] : 0.68 (LOAD 5: DL)"),Row("Mnc (kNm)","1154.81","1154.81"))+Tab(Row("Beams Along D"),Row("Angle w.r.t Column Ly (deg)","Reference Location"),Row("0","Right","300","500","452.4","452.4"))+
    Tab(Row("Conditions","AST-Total (sqmm)"),Row("Right Top + Left Bottom","904.8","475.02","143.35","331.67","500","500","250000","1508.6","OK","Left Top + Right Bottom","904.8","475.02","143.35","331.67","500","500","250000","1508.6","OK")))+"</body></html>";
  var f3=Rcdc.Read(p,joint("COLUMN BEAM JOINT CHECKS"),"JOINT_DESIGN_CHECKS.html");var f4=Rcdc.Read(p,joint("JOINT FLEXURE CHECK - FOR ALL COMBINATIONS"),"JOINT_FLEXURE.html");
  Check(f3.Kind==RcdcKind.JointChecks&&f4.Kind==RcdcKind.JointFlexure,"joint reports recognised");
  var j=p.Joints.Single();Check(j.Column=="C10"&&j.Level=="0 m"&&j.Below=="111005"&&j.Above=="211005","one joint from both reports");
  Check(j.Beams.Count==2&&j.Beams[0].Location=="Right"&&Math.Abs(j.Beams[0].TopCap-71.71)<1e-9,"beams read once, side from Beams Along D");
  Check(Math.Abs(j.MnbD-143.35)<1e-9&&Math.Abs(j.MncD-1154.81)<1e-9&&Math.Abs(j.RatioD-1154.81/143.35)<1e-9,"Mnb and Mnc, ratio for 418.7.3.2");
  Check(j.Shear.Count==2&&Math.Abs(j.Shear[0].Vj-331.67)<1e-9&&j.Shear[1].Condition=="Left Top + Right Bottom","two shear conditions on one row");
  Check(j.Flexure.Count==2&&Math.Abs(j.Flexure[1].RatioB-17.83)<1e-9,"joint flexure rows without </tr>");
  /* design for all combinations, part 1 with the title, part 2 without */
  string comb1=Head+Header("DESIGN DATA FOR ALL LOAD COMBINATIONS")+Combos+Tab(Row("Column/Wall",":","C9,C20",""),Row("Level",":","0 m To 5.1 m",""),Row("Column B","=","500","mm"),Row("Column D","=","500","mm"),Row("Pt","=","1.15","%"))+
   Tab(Row("Member","LOC","L/C","Analysis L/C No","Pu","Analysis"),Row("Mx","My"),Row("","","","","(kN)"),Row("211028","BOT","1","1001","347.56","4.00","-7.77","-","-","4.00","-7.77","8.74","306.18","0.029"),Row("211028","TOP","2","1002","100","-13.34","21.51","-","-","-13.34","21.51","25.31","308.31","0.082"));
  string comb2=Head+Tab(Row("Combined Wall",":","CW1",""),Row("Level",":","0 m To 5.1 m",""),Row("Column B","=","175","mm"),Row("Column D","=","7500","mm"))+
   Tab(Row("Member","LOC","L/C","Analysis L/C No","Pu","Analysis"),Row("SWREAR-2","BOT","1","1001","216.19","-14.09","1.0","-","-","-14.09","1.0","14.12","9000","0.002"));
  var f5=Rcdc.Read(p,comb1,"PART_1.html");var f6=Rcdc.Read(p,comb2,"PART_2.html");Check(f5.Kind==RcdcKind.AllCombinations&&f6.Kind==RcdcKind.AllCombinations,"both parts recognised (part 2 has no title)");
  Check(p.CombSets.Count==2&&p.CombSets[0].Rows.Count==2&&Math.Abs(p.CombSets[0].Rows[1].Ratio-0.082)<1e-9,"all-combination rows");
  Check(p.CombSetFor(d)==p.CombSets[0],"column group matched by its columns and level");Check(p.CombSetFor(p.Designs[2])==p.CombSets[1],"wall element matched by its analysis member");
  /* bars, sections and the report */
  var bars=Rcdc.Bars("4-#20 + 8-#16");Check(bars.Count==2&&bars[0].Key==4&&bars[0].Value==20&&bars[1].Key==8,"bar groups");
  var sd=ColumnReport.SectionData.From("500 X 500","4-#20 + 8-#16","#10 @ 75",d);Check(sd.Bars.Count==12&&sd.AlongB==3&&sd.AlongD==5&&sd.Cover==40,"section data: the faces along D carry the RCDC \"along B\" bars");
  /* standard P-M diagram: phi Pn,max = 0.80 x 0.65 x Po (500 x 500, 4-#20 + 8-#16, f'c 35, fy 420: RCDC 4448.92 kN), pure tension -fy Ast */
  double cap;var curve=ColumnInteraction.Curve(sd,35,420,true,out cap);Check(Math.Abs(cap-4448.9)<1.0,"phi Pn,max "+cap);
  double ast=4*Math.PI*400/4+8*Math.PI*256/4;Check(curve.Count>100&&Math.Abs(curve.Min(q=>q.Pn)+420*ast/1000)<0.5&&curve.Any(q=>q.Mn>0)&&curve.Any(q=>q.Mn<0),"curve from pure tension to compression, both signs");
  double m0=ColumnInteraction.PhiMnAt(curve,cap,0,1);Check(m0>150&&m0<350,"phi Mn at P = 0 in a sensible range ("+m0+")");
  /* biaxial: the curve rotated to 0 degrees is the major-axis curve, to 90 degrees the minor one; at 45 degrees an independent fiber
     calculation of this section gives Mn 275 kNm against 255 kNm about one axis at P = 0 (the corner bar has the longest lever) */
  double cap3;var mer=ColumnInteraction.Surface(sd,35,420,out cap3);Check(mer.Count==72&&Math.Abs(cap3-cap)<0.5,"3D surface meridians");
  double a0=ColumnInteraction.PhiMnAt(ColumnInteraction.AtAngle(mer,0),cap,0,1);Check(Math.Abs(a0-m0)/m0<0.03,"resultant angle 0 = major axis ("+a0+" / "+m0+")");
  double my0=ColumnInteraction.PhiMnAt(ColumnInteraction.Curve(sd,35,420,false,out cap),cap,0,1),a90=ColumnInteraction.PhiMnAt(ColumnInteraction.AtAngle(mer,Math.PI/2),cap,0,1);Check(Math.Abs(a90-my0)/my0<0.03,"resultant angle 90 = minor axis ("+a90+" / "+my0+")");
  double a45=ColumnInteraction.PhiMnAt(ColumnInteraction.AtAngle(mer,Math.PI/4),cap,0,1);Check(Math.Abs(a45-0.9*275.07)/(0.9*275.07)<0.03,"resultant angle 45 = fiber check ("+a45+")");
  /* phi from the net tensile strain, NSCP 2015 Table 421.2.2: 0.65 at ety, 0.90 from 0.005 (not ety + 0.003 of ACI 318-19: for fy 275 that gave 0.90 at 0.0044) */
  {double ey=275/200000.0;Check(Math.Abs(ColumnInteraction.Phi(ey,ey)-0.65)<1e-12&&Math.Abs(ColumnInteraction.Phi(0.005,ey)-0.90)<1e-12&&ColumnInteraction.Phi(ey+0.003,ey)<0.88,"tension-controlled limit 0.005 (Table 421.2.2), phi("+(ey+0.003)+") = "+ColumnInteraction.Phi(ey+0.003,ey));
   Check(Math.Abs(ColumnInteraction.Phi(0.0035,0.0021)-(0.65+0.25*0.0014/0.0029))<1e-12,"transition phi linear between ety and 0.005");}
  var opt=new ColumnReportOptions();var doc=ColumnReport.Build(p,opt).Build();
  /* 2 December 2026: review / approval lines and an empty seal box, never filled in */
  {var rr=ColumnReport.Build(p,opt);Check(rr.HasReview()&&ColumnReport.ReviewNote.Contains("seal is affixed only after the review and approval"),"engineer's review and seal block");}
  {string tmp=PdfProtection.TempFile(".tmp");Check(Path.GetDirectoryName(tmp).TrimEnd(Path.DirectorySeparatorChar)==Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar),"PDF temp files in the local temp folder");File.WriteAllText(tmp,"x");PdfProtection.SafeDelete(tmp);Check(!File.Exists(tmp),"temp file removed");}Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");
  using(var bmp=new System.Drawing.Bitmap(600,850))using(var g=System.Drawing.Graphics.FromImage(bmp))for(int i=0;i<doc.Sheets.Count;i++)doc.Draw(g,i);
  var small=ColumnReport.Build(p,new ColumnReportOptions{Steps=false,Joints=false,Governing=false}).Build();Check(small.Sheets.Count<=doc.Sheets.Count,"shorter report without the steps");
  /* a group name the owner gave replaces CGn */
  if(p.Groups.Count>0){var g0=p.Groups[0];string key=ColumnReport.Key(g0.Wall,g0.Columns);ColumnReport.MakeMarks(p);string auto=ColumnReport.Mark(g0.Wall,g0.Columns);p.Names[key]="C-A1";ColumnReport.MakeMarks(p);
   Check(ColumnReport.Mark(g0.Wall,g0.Columns)=="C-A1","renamed column group ("+auto+" -> C-A1)");p.Names.Clear();ColumnReport.MakeMarks(p);Check(ColumnReport.Mark(g0.Wall,g0.Columns)==auto,"automatic name back");}
  /* sample pages for the CI artifact DTCE-Workspace-Previews, drawn with the Windows report font (Bahnschrift) - owner: "banschrift kasi ang imodel mo" */
  try{System.IO.Directory.CreateDirectory("test-results");for(int i=0;i<Math.Min(4,doc.Sheets.Count);i++)using(var bmp=new System.Drawing.Bitmap((int)(doc.WidthOf(i)*2),(int)(doc.HeightOf(i)*2))){bmp.SetResolution(144,144);using(var g=System.Drawing.Graphics.FromImage(bmp))doc.Draw(g,i);bmp.Save("test-results/ui-report-column-p"+(i+1)+".png",System.Drawing.Imaging.ImageFormat.Png);}}catch(Exception ex){Console.WriteLine("sample pages not saved: "+ex.Message);}
  var empty=ColumnReport.Build(new RcdcProject(),opt).Build();Check(empty.Sheets.Count>=1,"empty project still gives the basis page");
  /* 1 December 2026: the design forces are read inside "Final Critical Design Forces" (another block's Pu came first), Q along D and along B,
     "<" before a Greek letter is text, and the Design Summary row is the one of the design's level range (not the first) */
  {var q=new RcdcProject();string sum2=Head+Header("COLUMN DESIGN SUMMARY")+Tab(Row("Levels :","1.","FOUNDATION"),Row("","2.","-1 m"),Row("","3.","0 m"),Row("","4.","5.1 m"))+Tab(Row("Column/Wall : C7"),Row("FrameType : Lateral"))+
    Tab(Row("Level","Size (mm)","Material","LC","Analysis LC No","P (kN)","Mx (kNm)","My (kNm)","Pt (%)","Interaction Ratio","Main Reinforcement","Links"),
     Row("1 TO 3","600 X 600","C35 : Fy420 : Fy420","83","1083","246.19","2.52","-83.42","1.15","0.3","8-#25","#10 @ 75"),Row("3 TO 4","400 X 400","C35 : Fy420 : Fy420","71","1071","-128.3","-0.18","-147.8","1.15","0.7","8-#16","#10 @ 100"))+"</body></html>";
   Rcdc.Read(q,sum2,"DESIGN_SUMMARY.html");
   string calc2=Head+Header("COLUMN DESIGN CALCULATIONS")+Tab(Row("General Data"),Row("Column No.",":","C7"),Row("Level",":","0 m To 5.1 m",""),Row("Column B","=","400","mm"),Row("Column D","=","400","mm"))+
    Tab(Row("Flexural Design (Analysis Forces)",""),Row("Pu","=","999","kN"),Row("Mux","=","1","kNm"),Row("Muy","=","2","kNm"))+
    Tab(Row("Check For Stability Index"),Row("Along D","",""),Row("Q","=","0.01"),Row("","0.01"),Row("Along B","",""),Row("Q","=","0.07"),Row("","0.07"))+
    Tab(Row("Final Critical Design Forces",""),Row("Critical Case - Axial Load &amp; BiAxial Bending"),Row("Pu","=","246.19","kN"),Row("Mux","=","2.52","kNm"),Row("Muy","=","-83.42","kNm"))+
    Tab(Row("Φ Pn, Max Check",""),Row("Pu","=","448.8","kN"),Row("φ Pn, Max","=","4448.92","kN"),Row("","","Vu<φVc","Hence, OK"))+"</body></html>";
   Rcdc.Read(q,calc2,"DESIGN_CALCULATIONS.html");var dq=q.Designs.Single();
   Check(dq.Final("Pu")=="246.19 kN"&&dq.Final("Mux")=="2.52 kNm"&&dq.Final("Muy")=="-83.42 kNm"&&Math.Abs(dq.FinalNumber("Pu")-246.19)<1e-9,"final design forces from their own block ("+dq.Final("Pu")+", first Pu "+dq.Value("Pu")+")");
   Check(Math.Abs(dq.Q("D")-0.01)<1e-12&&Math.Abs(dq.Q("B")-0.07)<1e-12,"Q along D and along B ("+dq.Q("D")+", "+dq.Q("B")+")");
   Check(dq.Tables.Any(t=>t.Rows.Any(r=>r.Contains("Vu<φVc"))),"\"Vu<φVc\" kept as text");
   var gq=q.GroupFor("C7");var rq=ColumnReport.SummaryRow(q,gq,dq.Level);Check(rq!=null&&rq.Level=="3 TO 4"&&rq.Size=="400 X 400","summary row of the design level 0 m To 5.1 m (levels 3 to 4), not the first row ("+(rq==null?"none":rq.Level)+")");
   Check(ColumnReport.SummaryRow(q,gq,"9 m To 12 m")==null,"no summary row for an unknown level range (never another level's row)");
   var dqDoc=ColumnReport.Build(q,new ColumnReportOptions()).Build();Check(dqDoc.Sheets.Count>=2,"report with the scoped forces builds");}
  /* 1 December 2026 review: "<" starts a tag only before a known tag name ("Mu<Mn", "Vu<Vc" are text); the final forces block runs on over
     the next table and past location rows; a missing block is noted; Q over 0.05 is "Sway", not a failure; a group with an unread ratio is not OK */
  {var tt=Rcdc.Tables("<table><tr><td>Mu<Mn</td><td>Vu<Vc <b>Hence</b> OK</td><td>a<br>b</td></tr></table>");
   Check(tt.Count==1&&tt[0].Rows[0][0]=="Mu<Mn"&&tt[0].Rows[0][1]=="Vu<Vc Hence OK"&&tt[0].Rows[0][2]=="a b","\"Mu<Mn\" / \"Vu<Vc\" kept as text, real tags removed ("+string.Join(" | ",tt[0].Rows[0])+")");
   Check(Rcdc.TagAt("<TD class=x>",0)&&Rcdc.TagAt("</tr>",0)&&Rcdc.TagAt("<!-- x -->",0)&&Rcdc.TagAt("<?xml?>",0)&&!Rcdc.TagAt("<Mn",0)&&!Rcdc.TagAt("<Vc",0)&&!Rcdc.TagAt("<td2",0)&&Rcdc.TagAt("<h3>",0),"tag starts");
   var q2=new RcdcProject();string c3=Head+Header("COLUMN DESIGN CALCULATIONS")+Tab(Row("General Data"),Row("Column No.",":","C5"),Row("Level",":","0 m To 3 m",""),Row("Column B","=","400","mm"),Row("Column D","=","400","mm"))+
    Tab(Row("Flexural Design (Analysis Forces)",""),Row("Pu","=","999","kN"),Row("Mux","=","1","kNm"),Row("Muy","=","2","kNm"))+
    Tab(Row("Final Critical Design Forces",""))+Tab(Row("Top"),Row("Pu","=","321.5","kN"),Row("Mux","=","12.5","kNm"))+Tab(Row("Bottom",""),Row("Muy","=","-40.25","kNm"))+
    Tab(Row("Check For Stability Index"),Row("Along D","",""))+Tab(Row("Q","=","0.08"))+Tab(Row("Φ Pn, Max Check",""),Row("Pu","=","448.8","kN"))+"</body></html>";
   Rcdc.Read(q2,c3,"DESIGN_CALCULATIONS.html");var d3=q2.Designs.Single();
   Check(d3.HasFinal&&d3.Final("Pu")=="321.5 kN"&&d3.Final("Mux")=="12.5 kNm"&&d3.Final("Muy")=="-40.25 kNm","final forces across tables and past Top / Bottom rows ("+d3.Final("Pu")+", "+d3.Final("Mux")+", "+d3.Final("Muy")+")");
   Check(Math.Abs(d3.Q("D")-0.08)<1e-12,"Q along D across the next table ("+d3.Q("D")+")");
   var ck=ColumnReport.Checks(d3,double.NaN);var qc=ck.Single(c=>c.Sway);Check(ColumnReport.CheckResult(qc)=="Sway (designed as sway by RCDC)","Q 0.08 > 0.05: sway, not NOT OK ("+ColumnReport.CheckResult(qc)+")");
   Check(ColumnReport.CheckResult(new ColumnReport.CheckBar{Demand=0.03,Capacity=0.05,Sway=true})=="Non-sway"&&ColumnReport.CheckResult(new ColumnReport.CheckBar{Demand=2,Capacity=1})=="NOT OK","non-sway / ordinary check");
   Check(!ck.Where(c=>c.Sway).Any(c=>ColumnReport.CheckResult(c)=="NOT OK"),"a Q check never reads NOT OK");
   /* no final block: noted in the report */
   var q3=new RcdcProject();Rcdc.Read(q3,c3.Replace("Final Critical Design Forces","Other Forces"),"DESIGN_CALCULATIONS.html");var d4=q3.Designs.Single();Check(!d4.HasFinal&&d4.Final("Pu")=="999 kN","no final block: the first Pu");
   var rep4=ColumnReport.Build(q3,new ColumnReportOptions());var blocks=(System.Collections.IEnumerable)typeof(RichReport).GetField("blocks",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(rep4);
   bool noted=false;foreach(var bl in blocks){var tf=bl.GetType().GetField("Text",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);if(tf!=null&&(tf.GetValue(bl) as string)==ColumnReport.FinalNotFound)noted=true;}
   Check(noted,"the report notes that the final design forces were not found");
   /* summary status */
   var gN=new RcdcGroup();gN.Rows.Add(new RcdcSummaryRow{Ratio=0.5});gN.Rows.Add(new RcdcSummaryRow{Ratio=double.NaN});Check(ColumnReport.GroupStatus(gN)=="partly read","a group with an unread ratio is partly read, not OK");
   var gA=new RcdcGroup();gA.Rows.Add(new RcdcSummaryRow{Ratio=double.NaN});Check(ColumnReport.GroupStatus(gA)=="not read","no ratio read");
   var gB=new RcdcGroup();gB.Rows.Add(new RcdcSummaryRow{Ratio=1.2});gB.Rows.Add(new RcdcSummaryRow{Ratio=double.NaN});Check(ColumnReport.GroupStatus(gB)=="NOT OK","over 1 stays NOT OK");
   var gC=new RcdcGroup();gC.Rows.Add(new RcdcSummaryRow{Ratio=0.9});Check(ColumnReport.GroupStatus(gC)=="OK","all read under 1: OK");}
  Console.WriteLine("StructuralReportTests: "+checks+" checks passed");}
}
