using System;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* Structural Report, Beams (RCDC) with the NSCP 2015 424.2 deflection check (owner, 2 December 2026). Made-up RCDC rows and STAAD results; the owner's
   files are project data and are not part of the repository. */
static class BeamReportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static string Row(params string[] c){return "<tr>"+string.Join("",c.Select(x=>"<td>"+x+"</td>"))+"</tr>";}
 static string Calc(string level,string group,string beams,string members,string length,string bars,string top){var b=new StringBuilder("<html><body><table>"+Row("BEAM DESIGN CALCULATION")+Row("Project Name",":","Sample")+Row("Level Designed",":",level)+"</table><table>");
  b.Append(Row("Group","",":",group)).Append(Row("Beam No","",":",beams)).Append(Row("Analysis Reference (Member)","",":",members+" ("+level+")")).Append(Row("Beam Length","",":",length,"mm"))
   .Append(Row("Breadth (B)","",":","350","mm")).Append(Row("Depth (D)","",":","600","mm")).Append(Row("Effective Depth (d)","",":","530","mm")).Append(Row("Grade Of Concrete (f'c)","",":","C35","N/sqmm"))
   .Append(Row("Grade Of Steel (Main)","",":","Fy420","N/sqmm")).Append(Row("Top/Bottom Clear Cover (Cmin)","",":","40","mm")).Append(Row("Beam Type","",":","Ductile Beam (Special Frame)"));
  b.Append(Row("For Longitudinal Reinf")).Append(Row("","Beam Bottom","Beam Top")).Append(Row("","Left","Mid","Right","Left","Mid","Right"))
   .Append(Row("Mu (kNm)","10","120","10","150","5","150")).Append(Row("AstFinal (Max(Ast, AstDuctile)) (sqmm)","471.24","700","471.24","800","241.15","800"))
   .Append(Row("AstPrv (sqmm)","942.48","942.48","942.48",top,top,top)).Append(Row("Reinforcement Provided",bars,bars,bars,"3-#20","3-#20","3-#20"))
   .Append(Row("Note: Calculation of Ast")).Append(Row("Ast","=","Max {B, C+D, A+D}"))
   .Append(Row("For Transverse Reinf")).Append(Row("","Left","Mid","Right")).Append(Row("Vu (kN)","120","60","120")).Append(Row("Asv Reqd Final = max (Asv Reqd , Asv Reqd Sway ) (sqmm/m)","900","500","900"))
   .Append(Row("Legs","2","2","2")).Append(Row("Stirrup Rebar","10","10","10")).Append(Row("SPrv (mm)","100","150","100")).Append(Row("Av Total Prv (sqmm/m)","1570.8","1047.2","1570.8"))
   .Append(Row("Maximum Spacing Criteria")).Append(Row("0.33 Sqrt(f'c)Bd","=","362.15","kN")).Append(Row("Spc3","=","300","mm"));
  return b.Append("</table></body></html>").ToString();}
 static void Main(){
  var p=new BeamProject();RcdcBeams.Parse(p,Calc("9.6 m","G1","B1,B28","321001,321012","6000","3-#20","942.48"));
  /* a second floor with the same group and beam names stays its own design (owner: "multiple design calcs para sa ibat ibang floor") */
  RcdcBeams.Parse(p,Calc("6.4 m","G1","B1,B28","221001,221012","6000","3-#20","942.48"));
  Check(p.Beams.Count==2&&p.Beams.Select(y=>y.Level).Distinct().Count()==2,"one design per floor ("+p.Beams.Count+")");
  var x=p.Beams.First(y=>y.Level=="9.6 m");Check(x.B==350&&x.D==600&&x.Eff==530&&x.Fc==35&&x.Fy==420&&x.Length==6000,"section and materials read");
  Check(x.MemberIds().SequenceEqual(new[]{321001,321012})&&x.BeamNames().SequenceEqual(new[]{"B1","B28"}),"members and beams");
  Check(Math.Abs(x.AsPrv(1)-942.48)<1e-9&&x.Bars(1)=="3-Ø20"&&x.Stirrups(0)=="2L-Ø10 @ 100","steel provided, bars, stirrups");
  Check(Math.Abs(x.FlexRatio-800/942.48)<1e-9&&Math.Abs(x.ShearRatio-900/1570.8)<1e-9,"flexure and shear ratios");
  Check(BeamReport.Ordered(p)[0].Level=="6.4 m","report ordered by level");
  /* STAAD: 321001 simply supported (dead 20 kN/m, live 10 kN/m), 321012 fixed-fixed (same loads) */
  string std="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 9.6 0; 2 6 9.6 0; 3 0 9.6 8; 4 6 9.6 8;\nMEMBER INCIDENCES\n321001 1 2; 321012 3 4;\nLOAD 1 LOADTYPE DEAD TITLE DL\nLOAD 2 LOADTYPE LIVE REDUCIBLE TITLE LL\nLOAD 3 LOADTYPE SEISMIC-H TITLE EQ+X\nLOAD COMBINATION 101 1.2DL+1.6LL\n1 1.2 2 1.6\nFINISH\n";
  string anl="   MEMBER END FORCES    STRUCTURE TYPE = SPACE\n   ALL UNITS ARE -- KN   METE\n"+
   "321001  1  1  0.00  60.00  0.00  0.00  0.00  0.00\n           2  0.00  60.00  0.00  0.00  0.00  0.00\n        2  1  0.00  30.00  0.00  0.00  0.00  0.00\n           2  0.00  30.00  0.00  0.00  0.00  0.00\n"+
   "321012  1  3  0.00  60.00  0.00  0.00  0.00  60.00\n           4  0.00  60.00  0.00  0.00  0.00  -60.00\n        2  3  0.00  30.00  0.00  0.00  0.00  30.00\n           4  0.00  30.00  0.00  0.00  0.00  -30.00\n";
  BeamDeflectionRc.ReadStaad(p,"model.std",std);BeamDeflectionRc.ReadStaad(p,"model.anl",anl);
  Check(p.Settings.DeadCases=="1"&&p.Settings.LiveCases=="2","dead / live cases from LOADTYPE (EQ and combinations left out): "+p.Settings.DeadCases+" / "+p.Settings.LiveCases);
  Check(p.Forces["321012|1|3"].Length==6&&p.Forces["321012|1|3"][5]==60,"all six end forces kept (MZ)");
  var rows=BeamDeflectionRc.Check(p,x);Check(rows.Count==2&&rows.All(r=>r.Checked),"two beams checked: "+string.Join("; ",rows.Select(r=>r.Note)));
  var ss=rows[0];var ff=rows[1];Check(ss.Beam=="B1"&&ff.Beam=="B28","beams named in order");Check(Math.Abs(ss.L-6)<1e-9&&Math.Abs(ss.Wd-120)<1e-9&&Math.Abs(ss.Wl-60)<1e-9,"span and loads");
  Check(Math.Abs(ss.Mmd-90)<1e-9&&Math.Abs(ss.Mml-45)<1e-9,"simple span midspan moments wL²/8");
  Check(Math.Abs(ff.M1d-60)<1e-9&&Math.Abs(ff.M2d-60)<1e-9&&Math.Abs(ff.Mmd-30)<1e-9,"fixed ends: hogging 60, midspan 30 kNm");
  double ec=4700*Math.Sqrt(35),ig=350*Math.Pow(600,3)/12;Check(Math.Abs(ss.Ec-ec)<1e-6&&Math.Abs(ss.Ig-ig)<1,"Ec and Ig");
  Check(Math.Abs(ss.Mcr-0.62*Math.Sqrt(35)*ig/300/1e6)<1e-9,"Mcr = fr Ig / yt");
  /* Icr from the first moment: b c²/2 + (n-1) As' (c - d') = n As (d - c) */
  double n=200000/ec,c=ss.Cr;Check(Math.Abs(350*c*c/2+(n-1)*942.48*(c-70)-n*942.48*(530-c))<1e-3,"neutral axis of the cracked section");
  /* uniform load, simply supported: Δ = 5 w L⁴ / (384 Ec Ie) */
  double w=20,L=6000;Check(Math.Abs(ss.DeltaD-5*w*Math.Pow(L,4)/(384*ec*ss.IeD))<1e-6,"simple span deflection = 5wL⁴/384EIe");
  /* fixed-fixed: Δ = w L⁴ / (384 Ec Ie) (the 0.1 (M1 + M2) form is exact here) */
  Check(Math.Abs(ff.DeltaD-w*Math.Pow(L,4)/(384*ec*ff.IeD))<1e-6,"fixed span deflection = wL⁴/384EIe");
  Check(ss.IeD<=ig&&ss.IeD>=ss.Icr&&ss.IeDL<=ss.IeD,"Ie between Icr and Ig, lower under more load");
  Check(Math.Abs(ss.DeltaL-(ss.DeltaDL-ss.DeltaD))<1e-12,"ΔL = ΔD+L - ΔD");
  Check(Math.Abs(ss.Lambda-2/(1+50*942.48/(350*530)))<1e-12&&Math.Abs(ss.SusFrac-0.25)<1e-12&&Math.Abs(ss.LongTerm-(ss.Lambda*(ss.DeltaD+0.25*ss.DeltaL)+ss.DeltaL))<1e-12,"λΔ and the after-attachment deflection (automatic sustained live: floor live 25 %)");
  for(int qd=0;qd<4;qd++)Check(Math.Abs(ss.LambdaBy[qd]-new[]{1.0,1.2,1.4,2.0}[qd]/(1+50*942.48/(350*530)))<1e-12&&Math.Abs(ss.RatioBy[qd]-ss.LongBy[qd]/ss.LimAfter)<1e-12,"every sustained load duration checked ("+qd+")");
  Check(ss.LongBy[3]==ss.LongTerm&&ss.LongBy[0]<ss.LongBy[1]&&ss.LongBy[2]<ss.LongBy[3],"5 years or more governs");
  string why;Check(BeamDeflectionSettings.SustainedFraction("LOADTYPE LIVE TITLE LL3 STORAGE",out why)==1&&BeamDeflectionSettings.SustainedFraction("LOADTYPE ROOF LIVE TITLE LLR",out why)==0&&BeamDeflectionSettings.SustainedFraction("LOADTYPE LIVE TITLE LL",out why)==0.25,"sustained part by live case");
  /* several live cases: a case that lifts the beam (pattern load on another span) is left out, one that adds is taken */
  p.Forces["321001|4|1"]=new double[]{0,-5,0,0,0,0};p.Forces["321001|4|2"]=new double[]{0,-5,0,0,0,0};p.Forces["321001|5|1"]=new double[]{0,15,0,0,0,0};p.Forces["321001|5|2"]=new double[]{0,15,0,0,0,0};
  p.Settings.LiveCases="2, 4, 5";var pr=BeamDeflectionRc.Check(p,x)[0];Check(pr.LiveUsed=="2, 5"&&pr.LiveLeft=="4"&&Math.Abs(pr.Wl-90)<1e-9&&Math.Abs(pr.Mml-67.5)<1e-9,"adverse live cases only: "+pr.LiveUsed+" / "+pr.LiveLeft+" W "+pr.Wl);
  p.Settings.LiveCases="2";Check(BeamDeflectionRc.Check(p,x)[0].LiveLeft=="","one live case: nothing left out");
  p.Settings.SustainedAuto=false;p.Settings.SustainedLive=0.5;Check(Math.Abs(BeamDeflectionRc.Check(p,x)[0].SusFrac-0.5)<1e-12,"typed sustained % replaces the automatic one");p.Settings.SustainedAuto=true;
  /* automatic limits (owner: "automatic na yung allow deflection"): every beam of this model is at the top level -> roof L/180, L/240 */
  Check(ss.Roof&&ss.RowLive==1&&Math.Abs(ss.LimLive-6000/180.0)<1e-9&&ss.RowAfter==4&&Math.Abs(ss.LimAfter-25)<1e-9,"roof beams: L/180 and L/240");
  p.Model.Joints[5]=new StaadJoint{No=5,X=0,Y=12.8,Z=0};p.Model.Joints[6]=new StaadJoint{No=6,X=6,Y=12.8,Z=0};p.Model.Members[999]=new StaadMember{No=999,A=5,B=6};
  var rr=BeamDeflectionRc.Check(p,x)[0];Check(!rr.Roof&&rr.RowLive==2&&Math.Abs(rr.LimLive-6000/360.0)<1e-9&&rr.RowAfter==3&&Math.Abs(rr.LimAfter-12.5)<1e-9,"floor beams below a higher level: L/360 and L/480");
  p.Settings.Distribution="Triangular / trapezoidal (two-way slab)";rr=BeamDeflectionRc.Check(p,x)[0];Check(Math.Abs(rr.Mmd-120)<1e-9,"triangular: W L / 6");
  p.Settings=new BeamDeflectionSettings{DeadCases="1",LiveCases="2"};
  /* the other floor's members have no STAAD forces: not checked, said so */
  var other=BeamDeflectionRc.Check(p,p.Beams.First(y=>y.Level=="6.4 m"));Check(other.Count==2&&other.All(r=>!r.Checked&&r.Note!=""),"beams without STAAD results are reported as not checked");
  /* cantilever: end 2 free */
  string anl2="   MEMBER END FORCES\n321001  1  1  0.00  60.00  0.00  0.00  0.00  180.00\n           2  0.00  0.00  0.00  0.00  0.00  0.00\n        2  1  0.00  30.00  0.00  0.00  0.00  90.00\n           2  0.00  0.00  0.00  0.00  0.00  0.00\n";
  var q=new BeamProject();RcdcBeams.Parse(q,Calc("9.6 m","G2","B5","321001","3000","3-#20","942.48"));BeamDeflectionRc.ReadStaad(q,"m.std",std);BeamDeflectionRc.ReadStaad(q,"m.anl",anl2);
  var cr=BeamDeflectionRc.Check(q,q.Beams[0])[0];Check(cr.Cantilever&&Math.Abs(cr.Mmd-180)<1e-9&&Math.Abs(cr.DeltaD-180e6*36e6/(4*cr.Ec*cr.IeD))<1e-6,"cantilever: Ms L² / (4 Ec Ie) with the support moment");
  /* report builds with the deflection section */
  var doc=BeamReport.Build(p,true).Build();Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");
  var none=BeamReport.Build(new BeamProject{},false).Build();Check(none.Sheets.Count>=1,"empty project still builds");
  Console.WriteLine("BeamReportTests: "+checks+" checks passed");}
}
