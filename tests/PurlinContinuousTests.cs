using System;using System.Linq;using BeamScheduleFormatter;
/* Continuous purlins (equal spans, roof live load patterns, lateral-torsional buckling of the free flange at the supports, R-factor for
   continuous spans) and the support connection (angle cleat welded to the rafter, A307 machine bolts) - owner, 6 December 2026. */
class PurlinContinuousTests {
 static string Fig(string name){string d=Environment.GetEnvironmentVariable("DTCE_FIG_DIR");if(string.IsNullOrEmpty(d))d=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"dtce-lapfig");System.IO.Directory.CreateDirectory(d);return System.IO.Path.Combine(d,name);}
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Near(double a,double b,double tol,string why){Check(Math.Abs(a-b)<=tol,why+" ("+a+" vs "+b+")");}
 [STAThread]static void Main(){
  /* three-moment equation against the standard coefficients */
  var w2=new[]{1.0,1.0};var m2=ContinuousBeam.SupportMoments(2,1,w2);Near(m2[1],-.125,1e-12,"2 spans: support -wL²/8");var r2=ContinuousBeam.Reactions(2,1,w2,m2);Near(r2[0],.375,1e-12,"2 spans: end 0.375 wL");Near(r2[1],1.25,1e-12,"2 spans: interior 1.25 wL");
  Near(ContinuousBeam.MaxDeflectionEI(2,1,w2),1/185.0,2e-5,"2 spans: max deflection wL^4/185EI");
  var m3=ContinuousBeam.SupportMoments(3,1,new[]{1.0,1,1});Near(m3[1],-.1,1e-12,"3 spans: support -0.100 wL²");Near(m3[2],-.1,1e-12,"3 spans: symmetric");
  var m4=ContinuousBeam.SupportMoments(4,1,new[]{1.0,1,1,1});Near(m4[1],-3.0/28,1e-12,"4 spans: first interior -0.1071 wL²");Near(m4[2],-1.0/14,1e-12,"4 spans: middle -0.0714 wL²");
  /* one span loaded of two: positive moment 0.0957 wL² (pattern) */
  var wp=new[]{1.0,0};var mp=ContinuousBeam.SupportMoments(2,1,wp);double best=0;for(int k=0;k<=1000;k++)best=Math.Max(best,ContinuousBeam.Moment(2,1,wp,mp,k/1000.0));Near(best,.0957,2e-4,"pattern: one span loaded");
  /* lipped channel centreline properties against a numerical sectorial-area calculation (shear centre and Cw) */
  var c150=new SteelProfile{Name="C test fixture",Kind="Purlin",H=150,B=50,Lip=20,T=2,KgM=4.38};double a,ix,iy,x0,j,cw;PurlinLtb.Channel(c150,out a,out ix,out iy,out x0,out j,out cw);
  Near(cw,984247807.7,984247807.7*1e-4,"Cw of C150x50x20x2");Near(x0,-(14.6383+23.4383),0.05,"x0 = -(xbar + m)");Near(j,2*2*2*(148+2*48+2*19)/3.0,1e-6,"J = t^3 sum(b) / 3");
  /* Fc by AISI S100 C3.1.2.1 */
  Near(PurlinLtb.Fc(3*248,248),248,1e-9,"Fe >= 2.78 Fy: Fc = Fy");Near(PurlinLtb.Fc(100,248),100,1e-9,"Fe <= 0.56 Fy: Fc = Fe");Near(PurlinLtb.Fc(300,248),10.0/9*248*(1-10*248/(36*300.0)),1e-9,"inelastic");
  /* continuous design: 2 spans of 6 m */
  var input=new PurlinDesignInput{Profile=c150,Properties=PurlinProperties.Calculate(c150),Support=PurlinDesignInput.Supports[1],Span=6,Spacing=.6,Angle=10,SagRods=1,Dead=.2,Live=.6,WindPressure=.6,WindSuction=-1.2};
  Check(input.Continuous&&input.Spans==2,"2-span continuous input");
  var r=PurlinDesigner.Calculate(input);Near(r.CposFull,.0703,2e-4,"full load sagging 0.0703 wL²");Near(r.CnegFull,.125,1e-6,"full load support 0.125 wL²");Near(r.RContinuous,.6,1e-12,"R-factor continuous C = 0.60");
  var dl=r.Cases.Single(c=>c.Name=="D + Lr");var sup=dl.Regions.Single(q=>q.Kind=="support");Check(sup.Lb>.2*6&&sup.Lb<.6*6,"Lb = support to inflection point, live patterns ("+sup.Lb+")");Check(sup.Cb>=1.6&&sup.Cb<=2.4,"Cb of a moment falling to zero ("+sup.Cb+")");Check(sup.Fc<=248+1e-9&&sup.Fb>0,"LTB stress");
  var span=dl.Regions.Single(q=>q.Kind=="span");Check(span.M>.0703*dl.Normal*36-1e-9,"pattern raises the span moment");
  var up=r.Cases.Single(c=>c.Name=="0.6D + 0.6Ws");Check(up.Regions.Any(q=>q.Kind=="uplift"&&!q.Unchecked),"uplift in the span by the continuous R-factor");
  Check(r.SupportForces.Any(f=>f.Case.Contains("interior"))&&r.SupportForces.Any(f=>f.Case.Contains("end")),"end and interior support forces");
  var intDl=r.SupportForces.First(f=>f.Case.StartsWith("D + Lr")&&f.Case.Contains("interior"));Check(intDl.Rn>=1.25*dl.Normal*6-1e-6&&intDl.Rn<1.35*dl.Normal*6,"interior reaction 1.25 wL, a little more with the stiffer sleeve ("+intDl.Rn/(dl.Normal*6)+" wL)");
  Check(r.ShearRatio>0&&r.CombinedRatio>=r.ShearRatio,"shear and bending with shear computed");
  Check(r.LiveDeflection>0&&r.KnTotal>0&&r.KnTotal<5.0/384,"continuous deflection smaller than simple span");
  /* automatic cleat */
  Check(r.Cleat!=null&&r.Cleat.Ok,"automatic cleat passes: "+(r.Cleat==null?"":string.Join("; ",r.Cleat.Failures)));Check(r.Cleat.Bolt>=12,"machine bolt M12 or larger by default");Check(r.Cleat.Checks.Count>=8,"all cleat checks listed");
  var text=PurlinDesigner.Report(input,r);Check(text.Contains("SUPPORT CONNECTION - ANGLE CLEAT AND MACHINE BOLTS")&&text.Contains("Hogging at interior support"),"report sections");
  /* standard splice by section (v16.3.11): C purlins are sleeved (butted at the support, sleeve of the same C back to back), Z purlins lapped (nested) */
  Check(input.Sleeved&&r.Lap!=null&&r.Lap.Sleeved&&!r.Lap.Nested,"C purlin continuous: sleeved");
  Check(r.Lap.Pieces.Count==2&&Math.Abs(r.Lap.MaxPiece-(6-PurlinLaps.SleeveGap/2000))<1e-9&&!r.Lap.Problems.Any(q=>q.Contains("stock")),"sleeved: pieces are one span less half the butt gap, they fit 6 m stock");
  Check(r.Lap.Inner>0&&r.Lap.Inner<r.Lap.Each/1000&&Math.Abs(r.Lap.SleeveLength-2*(r.Lap.Each+r.Lap.EndDist))<1e-9,"sleeve: inner bolts inside a, sleeve 2 (a + e)");
  Near(r.Lap.P,r.Lap.Msup/(r.Lap.Each/1000-r.Lap.Inner),1e-9,"sleeve bolt couple P = M / (a - inner)");Check(r.Lap.EndDist>=1.5*r.Lap.Bolt-1e-9,"end distance >= 1.5 d");
  Check(r.Lap.Checks.Any(q=>q.Name.Contains("outer sleeve bolts"))&&r.Lap.Checks.Any(q=>q.Name.Contains("tear-out")),"sleeve: purlin-alone and tear-out checks");
  Check(r.SupportForces.Count>=0&&r.Cases.SelectMany(c=>c.Regions).Any(q=>q.Kind=="support"),"support regions");
  Check(r.Cleat.Welded||r.Cleat.Length>=2*(r.Lap.Inner*1000+1.5*r.Lap.Bolt)-1e-6,"bolted cleat reaches the inner sleeve bolts");
  Check(PurlinDesigner.Report(input,r).Contains("SLEEVED SPLICES"),"sleeve report section");
  /* lapped supports: doubled EI attracts more support moment than a constant EI */
  var mlap=ContinuousBeam.SupportMoments(2,6,new[]{1.0,1},.6);Check(-mlap[1]>4.5+1e-6,"lapped support moment above wL²/8 ("+mlap[1]+")");
  var mslv=ContinuousBeam.SupportMoments(2,6,new[]{1.0,1},.6,.05);Check(-mslv[1]<-mlap[1]&&-mslv[1]>4.5,"sleeve (single over the butt) between");
  using(var bmp=new System.Drawing.Bitmap(1000,360))using(var g=System.Drawing.Graphics.FromImage(bmp))PurlinLaps.DrawDetail(g,new System.Drawing.RectangleF(0,0,1000,360),input,r.Lap,r.Cleat,8f);
  /* laps (v16.3.10, Z purlins): 6 m spans from 6 m stock cannot be lapped */
  var z150=new SteelProfile{Name="Z test fixture",Kind="Purlin",H=150,B=50,Lip=20,T=2,KgM=4.38};input=input.Copy();input.Profile=z150;input.Properties=PurlinProperties.Calculate(z150);r=PurlinDesigner.Calculate(input);
  Check(!input.Sleeved&&r.Lap.Nested,"Z purlin continuous: lapped, nested");sup=r.Cases.Single(c=>c.Name=="D + Lr").Regions.Single(q=>q.Kind=="support");text=PurlinDesigner.Report(input,r);
  Check(r.Lap.Checks.Any(q=>q.Name.Contains("lap end")),"lap end bending + shear check");
  Check(r.Lap!=null&&r.Lap.Problems.Any(q=>q.Contains("stock")),"6 m spans + lap longer than 6 m stock reported");Check(!r.Passes,"a lap that cannot be cut fails the sheet");Check(sup.Lapped&&-sup.MFull>=-sup.M-1e-9,"lapped support: one section carries at most the full moment");
  Check(text.Contains("LAPS / SPLICES OF THE CONTINUOUS PURLIN")&&text.Contains("Lap bolt shear"),"lap report section");
  var lapIn=input.Copy();lapIn.StockLength=7.5;var rl=PurlinDesigner.Calculate(lapIn);Check(rl.Lap!=null&&rl.Lap.Auto&&rl.Lap.Problems.Count==0,"7.5 m stock: automatic lap fits ("+(rl.Lap==null?"":string.Join("; ",rl.Lap.Failures))+")");
  Check(rl.Lap.Each>=300&&rl.Lap.Pieces.Count==2&&Math.Abs(rl.Lap.MaxPiece-(6+(rl.Lap.Each+rl.Lap.EndDist)/1000))<1e-9,"2 spans: two pieces of L + a + e");Near(rl.Lap.P,rl.Lap.Msup/(2*rl.Lap.Each/1000),1e-9,"lap end bolt force P = M / 2a");
  var fixedLap=input.Copy();fixedLap.StockLength=7.5;fixedLap.LapLength=600;var rf=PurlinDesigner.Calculate(fixedLap);Check(rf.Lap.Each==600&&!rf.Lap.Auto,"chosen lap kept");
  var three=input.Copy();three.Support=PurlinDesignInput.Supports[2];three.StockLength=12;three.LapLength=500;var r3=PurlinDesigner.Calculate(three);Check(r3.Lap.Pieces.Count==3&&Math.Abs(r3.Lap.MaxPiece-(7+2*r3.Lap.EndDist/1000))<1e-9,"3 spans: interior piece L + 2a + 2e");
  /* weld option, truss top chords */
  var wi=lapIn.Copy();wi.Connection=PurlinDesignInput.Connections[1];var rw=PurlinDesigner.Calculate(wi);Check(rw.Cleat.Welded&&rw.Cleat.WebWeld>0&&rw.Cleat.Checks.Any(q=>q.Name.ToLowerInvariant().Contains("weld")),"welded purlin web designed");
  Check(PurlinDesigner.Report(wi,rw).Contains("FILLET WELDS (PINNED)"),"welded connection reported as pinned");
  var da=lapIn.Copy();da.SupportMember=PurlinDesignInput.SupportMembers[2];da.ChordAngle=SteelCatalog.Profiles.First(q=>q.Kind=="Angle bar"&&q.H>=50).Name;var rd=PurlinDesigner.Calculate(da);Check(rd.Cleat!=null&&rd.Cleat.SupportName.Contains("double"),"double angle top chord seat ("+(rd.Cleat==null?"":rd.Cleat.SupportName)+")");
  Check(PurlinCleat.Angles().Any(q=>q.H>q.B+1),"unequal angles offered as cleats");
  using(var bmp=new System.Drawing.Bitmap(800,300))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinLaps.Draw(g,new System.Drawing.RectangleF(0,0,800,300),lapIn,rl.Lap,8f);PurlinCleat.Draw(g,new System.Drawing.RectangleF(0,0,800,300),da,rd.Cleat,8f);PurlinCleat.Draw(g,new System.Drawing.RectangleF(0,0,800,300),wi,rw.Cleat,8f);}
  /* user choices are checked as given and the failures say why */
  input.CleatBolt=10;input.CleatBolts=2;input.Dead=2;input.Live=3;var bad=PurlinDesigner.Calculate(input);
  Check(bad.Cleat!=null&&!bad.Cleat.Ok&&bad.Cleat.Failures.Any(),"chosen M10 x 2 under a heavy load fails with reasons");Check(!bad.Passes,"a failing cleat fails the purlin sheet");Check(PurlinDesigner.Disposition(bad).Contains("REVIEW"),"disposition names the review");
  input.CleatAngle=PurlinCleat.Angles().First(q=>q.H<60).Name;input.CleatBolt=0;input.CleatBolts=4;var geo=PurlinDesigner.Calculate(input);Check(geo.Cleat.Problems.Any(q=>q.Contains("too short")||q.Contains("do not fit")||q.Contains("No")),"4 bolts on a 50 mm leg: geometry reported");
  /* simple span: two purlin ends on one cleat, reaction wL/2 per end */
  var s=new PurlinDesignInput{Profile=c150,Properties=PurlinProperties.Calculate(c150),Span=5,Spacing=.6,Angle=10,SagRods=1,Dead=.2,Live=.6};var rs=PurlinDesigner.Calculate(s);
  var e=rs.SupportForces.First(f=>f.Case=="D + Lr");Near(e.Rn,rs.Cases.First(c=>c.Name=="D + Lr").Normal*2.5,1e-9,"simple span end reaction wL/2");Check(rs.Cleat.Columns==2,"simple span: two bolt lines on the interior cleat");
  Check(rs.Cleat.Ok,"simple span cleat passes");
  /* simple spans (v16.3.12): butt joints at the supports, each end bolted to the cleat, pieces one span long */
  Check(rs.Lap!=null&&rs.Lap.Simple&&rs.Lap.Ok&&Math.Abs(rs.Lap.MaxPiece-(5-PurlinLaps.SleeveGap/2000))<1e-9,"simple spans: pieces one span less half the gap, fit 6 m stock");
  Check(rs.Lap.Bolt==rs.Cleat.Bolt&&rs.Lap.Bolts==rs.Cleat.Bolts&&rs.Lap.EndDist>=1.5*rs.Lap.Bolt-1e-9,"simple splice uses the cleat bolts, e >= 1.5 d");
  Check(PurlinDesigner.Report(s,rs).Contains("SPLICES AT THE SUPPORTS (SIMPLE SPANS)"),"simple splice report section");
  var longS=s.Copy();longS.Span=7;var rls=PurlinDesigner.Calculate(longS);Check(rls.Lap.Problems.Any(q=>q.Contains("stock"))&&!rls.Passes,"7 m simple span from 6 m stock: REVIEW, no splice in the span");
  var cant=s.Copy();cant.Support="Cantilever";Check(PurlinDesigner.Calculate(cant).Lap==null,"cantilever: no splice");
  using(var bmp=new System.Drawing.Bitmap(1000,360))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinLaps.DrawDetail(g,new System.Drawing.RectangleF(0,0,1000,360),s,rs.Lap,rs.Cleat,8f);PurlinLaps.Draw(g,new System.Drawing.RectangleF(0,0,1000,360),s,rs.Lap,8f);bmp.Save(Fig("simple.png"));}
  /* overhangs past the end supports (v16.3.13): simple and continuous purlins */
  var wo=new[]{1.0,1.0,1.0};var mo=ContinuousBeam.SupportMoments(1,6,wo,0.0,1.5,1.5);Near(mo[0],-1.125,1e-12,"overhang end moment -w c²/2");Near(ContinuousBeam.Moment(1,6,wo,mo,3,1.5,1.5),4.5-1.125,1e-12,"midspan wL²/8 - w c²/2");
  var ro=ContinuousBeam.Reactions(1,6,wo,mo,1.5,1.5);Near(ro[0],4.5,1e-12,"reaction w(L/2 + c)");Near(ContinuousBeam.Moment(1,6,wo,mo,-1.5,1.5,1.5),0,1e-12,"free tip M = 0");Near(ContinuousBeam.Shear(1,6,wo,mo,-1e-9,1.5,1.5),-1.5,1e-6,"overhang shear -w c");
  var m2o=ContinuousBeam.SupportMoments(2,1,new[]{1.0,1,1,0},0.0,.5,0);Near(m2o[1],(-.5+.125)/4,1e-12,"2 spans, left overhang: three-moment with M0 known");
  var wt=new[]{0.0,1.0,0};var mt=ContinuousBeam.SupportMoments(1,4,wt,0.0,1,0);Near(ContinuousBeam.DeflectionEI(1,4,wt,mt,-1,1,0),1*(4*4+3*1)/24.0,1e-12,"tip deflection w c³(4L + 3c)/24EI");
  var lapped=ContinuousBeam.SupportMoments(2,6,new[]{1.0,1,1,1},.6,0,1,1);Check(Math.Abs(lapped[0]+.5)<1e-12&&lapped[1]<0,"lapped analysis keeps the end moments");
  var so=new PurlinDesignInput{Profile=c150,Properties=PurlinProperties.Calculate(c150),Span=5,Spacing=.6,Angle=10,SagRods=1,Dead=.2,Live=.6,Overhang=1};var rso=PurlinDesigner.Calculate(so);
  Check(so.BeamModel&&!so.Continuous&&rso.Cases.Any(c=>c.Regions.Any(q=>q.Overhang&&q.Cb==1)),"simple span with overhang: free-flange check on the overhang, Cb = 1");
  Check(rso.Lap.Simple&&Math.Abs(rso.Lap.MaxPiece-(6-PurlinLaps.SleeveGap/2000))<1e-9,"simple span pieces carry the overhang");
  Check(rso.SupportForces.Any(f=>f.Case.Contains("end support"))&&rso.ShearCase.Length>0,"end support forces with overhang");
  Check(PurlinDesigner.Report(so,rso).Contains("overhang 1 m at both ends"),"overhang in the report");
  var oneEnd=so.Copy();oneEnd.OverhangAt="One end";Check(oneEnd.Cl==1&&oneEnd.Cr==0,"one end only");var co=input.Copy();co.Overhang=.8;co.OverhangAt="One end";co.StockLength=12;var rco=PurlinDesigner.Calculate(co);
  Check(rco.Lap.Pieces[0][0]==-.8&&rco.Lap.Pieces.Last()[1]==12,"continuous: first piece starts at the overhang tip");
  Check(rco.LiveDeflection>0&&rco.Cases.Any(c=>c.Regions.Any(q=>q.Overhang)),"continuous with overhang: overhang region and deflection");
  var cantO=so.Copy();cantO.Support="Cantilever";Check(!cantO.BeamModel,"cantilever support ignores the overhang input");
  using(var bmp=new System.Drawing.Bitmap(900,220))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinLaps.Draw(g,new System.Drawing.RectangleF(0,0,900,220),co,rco.Lap,8f);bmp.Save(Fig("overhang.png"));}
  /* purlin line (owner, 6 December 2026: many supports, the app makes the splicing plan; one size and one spacing for the whole line) */
  var ul=BeamLine.FromSpans(new[]{4.0,6.0},0,0);var um=ul.SupportMoments(new[]{1.0,1.0});Near(um[1],-(64+216)/(8.0*10),1e-12,"unequal spans 4 + 6: M1 = -(w L1^3 + w L2^3) / (8 (L1 + L2))");
  var ur=ul.Reactions(new[]{1.0,1.0},um);Near(ur.Sum(),10,1e-12,"unequal spans: reactions add up to the load");
  var sp=BeamLine.ParseSpans("3@6, 5.5");Check(sp.Count==4&&sp[0]==6&&sp[3]==5.5,"spans typed as 3@6, 5.5");Check(BeamLine.ParseSpans("6 + 6").Count==2,"spans typed with +");
  Check(PurlinLaps.SpanText(BeamLine.FromSpans(sp,0,0).X)=="spans 3@6, 5.5 m","span text");
  var px=BeamLine.FromSpans(Enumerable.Repeat(2.5,10).ToList(),0,0).X;var plan=PurlinLaps.Plan(px,0,0,6,false,.3,.025,null);var pcs=PurlinLaps.PiecesFor(px,plan,0,0,false,.3,.025);
  Check(pcs.All(q=>q[1]-q[0]<=6+1e-9),"plan: every piece within the 6 m stock");Check(plan.Count(v=>v)<9,"plan: not every support spliced ("+plan.Count(v=>v)+")");
  for(int q=1;q<10;q++)if(plan[q]){var less=(bool[])plan.Clone();less[q]=false;Check(PurlinLaps.PiecesFor(px,less,0,0,false,.3,.025).Any(z=>z[1]-z[0]>6+1e-9),"plan: the splice at S"+q+" is needed");}
  var frc=new bool[11];frc[3]=true;Check(PurlinLaps.Plan(px,0,0,6,false,.3,.025,frc)[3],"plan: a support in force is spliced");
  var sl=PurlinLaps.PiecesFor(px,plan,.5,0,true,.3,.025);Check(Math.Abs(sl[0][0]+.5)<1e-12&&Math.Abs(sl[1][0]-(px[Array.IndexOf(plan,true)]+.005))<1e-12,"sleeved pieces start past the butt gap, the first carries the overhang");
  /* the line with equal spans gives the 2-span design */
  var two=input.Copy();two.Support=PurlinDesignInput.Supports[5];two.SpanList="6, 6";var rtwo=PurlinDesigner.Calculate(two);var eq2=input.Copy();eq2.Support=PurlinDesignInput.Supports[1];var req2=PurlinDesigner.Calculate(eq2);Near(rtwo.CnegFull,req2.CnegFull,1e-9,"line of 6, 6 = 2 equal spans (support coefficient)");Near(rtwo.Basic,req2.Basic,1e-6,"line of 6, 6 = 2 equal spans (flexure)");Near(rtwo.TotalDeflection,req2.TotalDeflection,1e-6,"line of 6, 6 = 2 equal spans (deflection)");Near(rtwo.Lap.P,req2.Lap.P,1e-6,"line of 6, 6 = 2 equal spans (lap force)");
  Check(rtwo.Lap.Line&&rtwo.Lap.Spliced.SequenceEqual(new[]{1}),"line 6, 6: spliced at S1 (12 m > 6 m stock)");
  var ln=input.Copy();ln.Support=PurlinDesignInput.Supports[5];ln.SpanList="4@2.5, 3, 2";ln.Overhang=.4;ln.OverhangAt="One end";ln.Spacing=.3;var rline=PurlinDesigner.Calculate(ln);
  Check(ln.Spans==6&&Math.Abs(ln.Span-3)<1e-12,"line: 6 spans, Span = the longest");Check(rline.Lap.Pieces.Count==rline.Lap.Spliced.Count()+1,"line: pieces between the splices");
  Check(rline.Lap.Pieces.All(q=>q[1]-q[0]<=6+1e-9),"line: pieces within the stock ("+string.Join(", ",rline.Lap.Pieces.Select(q=>(q[1]-q[0]).ToString("0.###")))+")");Check(rline.Lap.Spliced.Count()<5,"line: fewer splices than supports ("+string.Join("; ",rline.Lap.Spliced.Select(q=>"S"+q+" "+rline.Lap.Why[q]))+") ratios "+string.Join(",",rline.SupportRatio.Select(v=>v.ToString("0.00")))+" pass "+rline.Passes);
  Check(rline.Lap.Spliced.All(q=>rline.Lap.Why[q].Length>0),"line: each splice has its reason");Check(Math.Abs(rline.Lap.Pieces[0][0]+.4)<1e-12,"line: overhang on the first piece");
  var every=ln.Copy();every.Splices=PurlinDesignInput.SpliceModes[1];Check(PurlinDesigner.Calculate(every).Lap.Spliced.Count()==5,"line: a splice at every interior support when chosen");
  var txt=PurlinDesigner.Detailed(ln,rline);Check(txt.Contains("SPLICING PLAN OF THE PURLIN LINE")&&txt.Contains("Splice at S"),"report: splicing plan");
  var sw=System.Diagnostics.Stopwatch.StartNew();var reco=PurlinDesigner.Recommend(ln);sw.Stop();Console.WriteLine("recommend "+sw.ElapsedMilliseconds+" ms: "+reco.Text(ln.Spacing));
  var fam=ln.Profile.Name.Substring(0,1);Check(reco.Found&&reco.Profile.Name.StartsWith(fam),"recommendation: same shape as the line ("+fam+", "+reco.Text(ln.Spacing)+")");var rc2=ln.Copy();rc2.CleatAngle="Automatic";rc2.CleatBolt=0;rc2.CleatBolts=0;rc2.CleatLength=0;rc2.LapLength=0;rc2.LapBolts=0;rc2.Profile=reco.Profile;rc2.Properties=PurlinProperties.Calculate(reco.Profile);rc2.Spacing=reco.Spacing;Check(PurlinDesigner.Calculate(rc2).Passes,"recommendation passes");
  var lighter=SteelCatalog.Profiles.Where(q=>q.Kind=="Purlin"&&q.Name.StartsWith(fam)&&q.KgM<reco.Profile.KgM).ToList();foreach(var q in lighter){var t2=rc2.Copy();t2.Profile=q;t2.Properties=PurlinProperties.Calculate(q);Check(!PurlinDesigner.Calculate(t2).Passes,"no lighter size passes ("+q.Name+")");}
  using(var bmp=new System.Drawing.Bitmap(900,220))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinLaps.Draw(g,new System.Drawing.RectangleF(0,0,900,220),ln,rline.Lap,8f);bmp.Save(Fig("line.png"));}
  /* splice plates in the span, in the splicing zone near the inflection point (owner, 6 December 2026) */
  var pl=input.Copy();pl.Support=PurlinDesignInput.Supports[5];pl.SpanList="4@4.5";pl.SpliceType=PurlinDesignInput.SpliceTypes[1];pl.Overhang=0;pl.Spacing=.3;pl.CleatAngle="Automatic";pl.CleatBolt=0;pl.CleatBolts=0;pl.CleatLength=0;
  Check(pl.PlateSplice&&!pl.Sleeved&&!pl.LappedSupports().Any(v=>v),"plate splices: no laps / sleeves at the supports");
  var rp=PurlinDesigner.Calculate(pl);var lp2=rp.Lap;Check(lp2!=null&&lp2.Plate&&lp2.SpliceX.Length>0,"plate splices: planned ("+lp2.Describe()+")");
  var lineP=pl.Line();foreach(var x in lp2.SpliceX){int jz=lineP.SpanAt(x);double u=(x-lineP.X[jz])/lineP.Len(jz);Check(u>=.1-1e-9&&u<=.35+1e-9||u>=.65-1e-9&&u<=.9+1e-9,"splice in the splicing zone ("+u.ToString("0.00")+" L)");}
  Check(lp2.Pieces.All(q=>q[1]-q[0]<=6+1e-9)&&lp2.Pieces.Count==lp2.SpliceX.Length+1,"plate splices: pieces within the stock ("+string.Join(", ",lp2.Pieces.Select(q=>(q[1]-q[0]).ToString("0.###")))+")");
  var envP=PurlinPlateSplice.Envelope(pl,rp);double msup=0;for(int q=0;q<envP.X.Length;q++)if(Math.Abs(envP.X[q]-4.5)<1e-9)msup=Math.Max(msup,envP.M[q]);
  Check(lp2.SpliceM<.5*msup,"splice moment well below the support moment ("+lp2.SpliceM.ToString("0.###")+" vs "+msup.ToString("0.###")+")");Check(lp2.SpliceM>0&&lp2.SpliceV>0,"splice designed for the envelope, not zero moment");
  var dl4=rp.Cases.Single(c=>c.Name=="D + Lr");Check(msup>=.1*dl4.Normal*4.5*4.5-1e-9,"envelope at the support at least the full-load support moment");
  Check(lp2.PlateT>0&&lp2.Checks.Count>=7&&lp2.Checks.All(k=>k.Ok),"plate and bolts designed and pass ("+string.Join("; ",lp2.Failures)+")");
  Check(lp2.PlateLength>2*(lp2.EndDist+lp2.PlateEnd),"plate length covers both bolt groups");
  var txtP=PurlinDesigner.Detailed(pl,rp);Check(txtP.Contains("SPLICE PLATES IN THE SPAN")&&txtP.Contains("Splice at x ="),"report: splice plate section");
  using(var bmp=new System.Drawing.Bitmap(900,220))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinLaps.Draw(g,new System.Drawing.RectangleF(0,0,900,220),pl,lp2,8f);bmp.Save(Fig("plateplan.png"));}
  using(var bmp=new System.Drawing.Bitmap(900,330))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinLaps.DrawDetail(g,new System.Drawing.RectangleF(0,0,900,330),pl,lp2,rp.Cleat,8f);bmp.Save(Fig("platedetail.png"));}
  Console.WriteLine("PASS: "+checks+" continuous purlin and cleat checks");}
}
