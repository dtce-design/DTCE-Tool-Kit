using System;using System.Linq;using BeamScheduleFormatter;
/* Purlin limit states computed from AISI S100 (owner, 7 December 2026: "ituloy mo lahat"; "compute mo based sa code hindi based sa excel"):
   B4 lip, C3.1.4 distortional buckling, C3.4 web crippling, sag rod size and connection. */
class PurlinCodeChecksTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Near(double a,double b,double tol,string why){Check(Math.Abs(a-b)<=tol,why+" ("+a+" vs "+b+")");}
 [STAThread]static void Main(){
  var c150=new SteelProfile{Name="C test fixture",Kind="Purlin",H=150,B=50,Lip=20,T=2,KgM=4.38};
  /* B4 by hand: w = 46, w/t = 23, S = 1.28 sqrt(200000/248) = 36.35; 0.328 S = 11.92 < 23 */
  var l=PurlinChecks.Lip(c150,248,200000);double S=1.28*Math.Sqrt(200000/248.0);Near(l.S,S,1e-9,"S");
  double ia=Math.Min(399*Math.Pow(2,4)*Math.Pow(23/S-.328,3),Math.Pow(2,4)*(115*23/S+5));Near(l.Ia,ia,1e-6,"Ia");Near(l.Is,18*18*18*2/12.0,1e-9,"Is = d^3 t / 12");
  double ri=Math.Min(1,l.Is/ia),n=Math.Max(1/3.0,.582-23/(4*S));Near(l.K,Math.Min(4,(4.82-5*20/46.0)*Math.Pow(ri,n)+.43),1e-9,"k (D/w > 0.25)");
  Check(l.K<=4&&l.K>.43,"k between 0.43 and 4");
  var input=new PurlinDesignInput{Profile=c150,Properties=PurlinProperties.Calculate(c150),Span=6,Spacing=.6,Angle=10,SagRods=1,Dead=.2,Live=.6,WindPressure=.6,WindSuction=-1.2,SagRodPurlins=8};
  var r=PurlinDesigner.Calculate(input);
  /* C3.1.4: kd = 0.6 (50 x 20 / (150 x 2))^0.7 */
  var d=r.Dist;Check(d!=null,"distortional computed");Near(d.Kd,Math.Max(.5,Math.Min(8,.6*Math.Pow(50*20/(150*2.0),.7))),1e-9,"kd");
  Near(d.Fd,d.Kd*Math.PI*Math.PI*200000/(12*.91)*Math.Pow(2/50.0,2),1e-6,"Fd");Check(d.Mnd<=d.My+1e-12&&d.Ma>0,"Mnd <= My");Check(d.RatioBraced>0,"gravity sagging checked");
  /* web crippling does not apply to a web-bolted cleat, but is computed */
  Check(r.Crip!=null&&!r.Crip.Applies&&r.Crip.PnEnd>0,"web crippling: computed, not applicable with the cleat");
  /* sag rod: F = 1.25 wt L/2 per purlin, T = 8 F, smallest rod passing */
  var s=r.Rod;Check(s.Rods==1&&s.F>0&&Math.Abs(s.T-8*s.F)<1e-9,"rod tension n F");Check(s.Ta>=s.T,"rod size passes ("+s.Dia+")");
  Check(PurlinChecks.RodSizes.Where(q=>q<s.Dia).All(q=>.75*400*Math.PI*q*q/4/2/1000<s.T),"smallest rod that passes");
  /* alternate holes: one rod piece per hole, staggered >= 3 holes / 50 mm; web pull-over for the ridge piece T, not F */
  Check(s.Stagger>=Math.Max(3*s.Hole,50)-1e-9,"holes staggered ("+s.Stagger+" mm)");Check(Math.Abs(s.PovRatio-s.T/s.Pova)<1e-9,"pull-over checked with T");
  Check(s.Pova>=s.T||s.Washer>=Math.Max(25,2*s.FromTop-10)-1e-9,"washer sized for the ridge piece");
  Check(new PurlinDesignInput().SpliceType==PurlinDesignInput.SpliceTypes[0],"engine default: laps at the supports (older inputs)");
  var rep=PurlinDesigner.Report(input,r);Check(rep.Contains("staggered")&&rep.Contains("never one hole"),"report: alternate holes");foreach(var h in new[]{"05B  EDGE STIFFENER","05C  DISTORTIONAL","05D  WEB CRIPPLING","06C  SAG RODS","CODE BASIS"})Check(rep.Contains(h),"report has "+h);
  Check(!rep.Contains("xlsm")&&!rep.Contains("SOURCE / ADJUSTMENTS")&&!rep.Contains("workbook"),"no spreadsheet basis in the report");
  /* no sag rods: none designed, listed */
  var n0=input.Copy();n0.SagRods=0;var r0=PurlinDesigner.Calculate(n0);Check(r0.Rod.Rods==0&&r0.NotChecked.Any(q=>q.StartsWith("Sag rods")),"no sag rods listed");
  /* overhang None */
  var oh=input.Copy();oh.Overhang=1;oh.OverhangAt="None";Check(oh.Cl==0&&oh.Cr==0,"overhang None");
  string dir=Environment.GetEnvironmentVariable("DTCE_FIG_DIR");if(string.IsNullOrEmpty(dir))dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"dtce-sagrod");System.IO.Directory.CreateDirectory(dir);
  using(var bmp=new System.Drawing.Bitmap(900,300))using(var g=System.Drawing.Graphics.FromImage(bmp)){PurlinChecks.DrawSagRod(g,new System.Drawing.RectangleF(0,0,900,300),input,r.Rod,8);bmp.Save(System.IO.Path.Combine(dir,"sagrod.png"));}
  var doc=PurlinReport.Build(input,r);Check(doc!=null,"rich report builds");
  Console.WriteLine("PurlinCodeChecksTests: "+checks+" checks passed");}
}
