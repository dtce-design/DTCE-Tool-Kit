using System;using System.Collections.Generic;using System.Linq;
namespace BeamScheduleFormatter {
/* Continuous purlins over equal spans (owner, 6 December 2026: "walang option na continuous yung design ng purlin?"): an elastic continuous
   beam of n equal spans with a uniform load per span, solved by the three-moment equation (EI constant). Support moments are negative
   (hogging), sagging positive, deflection downward positive. Used for the strong axis over the rafters, and for the weak axis over the
   sag rods (segments). */
static class ContinuousBeam {
 /* support moments M[0..n] (M[0] = M[n] = 0) for n equal spans of length l with uniform loads w[j] on span j:
    M(i-1) + 4 M(i) + M(i+1) = -(w(i-1) + w(i)) l^2 / 4 (equal spans, constant EI), solved as a tridiagonal system */
 internal static double[] SupportMoments(int n,double l,double[] w){var m=new double[n+1];if(n<2)return m;int k=n-1;var a=new double[k];var d=new double[k];
  for(int i=0;i<k;i++){a[i]=4;d[i]=-(w[i]+w[i+1])*l*l/4;}
  for(int i=1;i<k;i++){double f=1/a[i-1];a[i]-=f;d[i]-=f*d[i-1];}
  for(int i=k-1;i>=0;i--){double next=i+1<k?m[i+2]:0;m[i+1]=(d[i]-next)/a[i];}return m;}
 /* moment at x (0 .. n l) */
 internal static double Moment(int n,double l,double[] w,double[] ms,double x){int j=Math.Min(n-1,Math.Max(0,(int)Math.Floor(x/l)));double u=x-j*l;return ms[j]*(1-u/l)+ms[j+1]*u/l+w[j]*u*(l-u)/2;}
 /* shear just right of x (positive up on the left face) */
 internal static double Shear(int n,double l,double[] w,double[] ms,double x){int j=Math.Min(n-1,Math.Max(0,(int)Math.Floor(x/l)));double u=x-j*l;return w[j]*(l/2-u)+(ms[j+1]-ms[j])/l;}
 /* support reactions R[0..n] */
 internal static double[] Reactions(int n,double l,double[] w,double[] ms){var r=new double[n+1];for(int j=0;j<n;j++){double left=w[j]*l/2+(ms[j+1]-ms[j])/l,right=w[j]*l/2-(ms[j+1]-ms[j])/l;r[j]+=left;r[j+1]+=right;}return r;}
 /* deflection x EI at x (simply supported span with its end moments) */
 internal static double DeflectionEI(int n,double l,double[] w,double[] ms,double x){int j=Math.Min(n-1,Math.Max(0,(int)Math.Floor(x/l)));double u=x-j*l;
  return w[j]*u*(l*l*l-2*l*u*u+u*u*u)/24+ms[j]*(l-u)*u*(2*l-u)/(6*l)+ms[j+1]*u*(l*l-u*u)/(6*l);}
 internal static double MaxDeflectionEI(int n,double l,double[] w){var ms=SupportMoments(n,l,w);double best=0;for(int k=0;k<=60*n;k++){double v=DeflectionEI(n,l,w,ms,l*n*k/(60.0*n));if(Math.Abs(v)>Math.Abs(best))best=v;}return best;}
 /* every live-load pattern of n spans (bit j = span j loaded), the full pattern first */
 internal static IEnumerable<bool[]> Patterns(int n){int full=(1<<n)-1;yield return Enumerable.Repeat(true,n).ToArray();for(int b=1;b<full;b++)yield return Enumerable.Range(0,n).Select(j=>((b>>j)&1)==1).ToArray();}
 internal static double[] Loads(int n,double permanent,double live,bool[] pattern){return Enumerable.Range(0,n).Select(j=>permanent+(pattern[j]?live:0)).ToArray();}
 /* the purlin span pattern spread over its sag-rod segments (k segments per span) */
 internal static double[] SegmentLoads(int spans,int k,double permanent,double live,bool[] pattern){return Enumerable.Range(0,spans*k).Select(s=>permanent+(pattern[s/k]?live:0)).ToArray();}
}
/* one flexural region of a continuous purlin for a load case */
class PurlinRegion {public string Kind;public double M,Lb,Cb=1,Fe,Fc,Fb,Ratio;public bool Unchecked;public int Support=-1;/* lapped support: the full hogging moment, and the demand on one section (half inside the lap, full beyond its end) */public double MFull;public bool Lapped;}
static class PurlinLtb {
 internal const double G=77200;
 /* AISI S100 C3.1.2.1 lateral-torsional buckling of the unbraced (free) flange in compression between a support and the inflection point:
    C-section (bending about the symmetry axis) Fe = Cb r0 A sqrt(sigma_ey sigma_t) / Sf; Z-section (point-symmetric)
    Fe = Cb pi^2 E d Iyc / (2 Sf (Ky Ly)^2), Iyc = Iy / 2; Fc = Fy (Fe >= 2.78 Fy), 10/9 Fy (1 - 10 Fy / (36 Fe)) (0.56 Fy < Fe < 2.78 Fy),
    Fe (Fe <= 0.56 Fy); K = 1 */
 internal static double Fe(PurlinDesignInput i,double lb,double cb,out string detail){var pr=i.Profile;var p=i.Properties;double e=i.E,lmm=Math.Max(1,lb*1000);bool z=pr.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase);
  if(z){double fe=cb*Math.PI*Math.PI*e*pr.H*(p.Iy/2)/(2*p.Sx*lmm*lmm);detail="Z section: Fe = Cb pi^2 E d Iyc / (2 Sf (Ly)^2), Iyc = Iy / 2 = "+N(p.Iy/2)+" mm4";return fe;}
  double a,ix,iy,x0,j,cw;Channel(pr,out a,out ix,out iy,out x0,out j,out cw);double rx=Math.Sqrt(ix/a),ry=Math.Sqrt(iy/a),r0=Math.Sqrt(rx*rx+ry*ry+x0*x0);
  double sey=Math.PI*Math.PI*e/Math.Pow(lmm/ry,2),st=(G*j+Math.PI*Math.PI*e*cw/(lmm*lmm))/(a*r0*r0);double fe2=cb*r0*a*Math.Sqrt(sey*st)/p.Sx;
  detail="C section (centreline): J = "+N(j)+" mm4, Cw = "+N(cw)+" mm6, x0 = "+N(x0)+" mm, r0 = "+N(r0)+" mm; sigma_ey = pi^2 E / (Ly / ry)^2 = "+N(sey)+" MPa; sigma_t = (G J + pi^2 E Cw / Lt^2) / (A r0^2) = "+N(st)+" MPa; Fe = Cb r0 A sqrt(sigma_ey sigma_t) / Sf";return fe2;}
 internal static double Fc(double fe,double fy){return fe>=2.78*fy?fy:fe>.56*fy?10.0/9*fy*(1-10*fy/(36*fe)):fe;}
 /* lipped channel on the centreline (AISI Design Manual): a = web, b = flange, c = lip; centroid, shear centre, J, Cw */
 internal static void Channel(SteelProfile pr,out double area,out double ix,out double iy,out double x0,out double j,out double cw){double t=pr.T,a=pr.H-t,b=pr.B-t,c=pr.Lip>t?pr.Lip-t/2:0;
  area=t*(a+2*b+2*c);ix=t*(a*a*a/12+b*a*a/2+(c>0?c*c*c/6+c*(a-c)*(a-c)/2:0));double xbar=t*(b*b+2*b*c)/area;
  iy=t*(2*b*b*b/12+2*b*(b/2-xbar)*(b/2-xbar)+a*xbar*xbar+2*c*(b-xbar)*(b-xbar));
  double m=b*t*(6*c*a*a+3*b*a*a-8*c*c*c)/(12*ix);x0=-(xbar+m);j=t*t*t*(a+2*b+2*c)/3;
  double den=6*a*a*b+Math.Pow(a+2*c,3)-24*a*c*c;cw=a*a*b*b*t/12*(2*a*a*a*b+3*a*a*b*b+48*c*c*c*c+112*b*c*c*c+8*a*c*c*c+48*a*b*c*c+12*a*a*c*c+12*a*a*b*c+6*a*a*a*c)/den;}
 /* Cb = 12.5 Mmax / (2.5 Mmax + 3 MA + 4 MB + 3 MC) over the unbraced segment */
 internal static double Cb(Func<double,double> m,double x0,double x1){double mx=0;for(int k=0;k<=40;k++)mx=Math.Max(mx,Math.Abs(m(x0+(x1-x0)*k/40)));if(mx<=0)return 1;
  double ma=Math.Abs(m(x0+(x1-x0)*.25)),mb=Math.Abs(m(x0+(x1-x0)*.5)),mc=Math.Abs(m(x0+(x1-x0)*.75));return Math.Min(3,12.5*mx/(2.5*mx+3*ma+4*mb+3*mc));}
 /* AISI S100 C3.2.1 shear, unreinforced web, kv = 5.34: h = flat web depth */
 internal static double ShearVn(PurlinDesignInput i,out string detail){double t=i.Profile.T,h=i.Profile.H-2*t,e=i.E,fy=i.Fy,kv=5.34,lim=Math.Sqrt(e*kv/fy),ht=h/t,vn;
  if(ht<=lim){vn=.6*fy*h*t;detail="h / t = "+N(ht)+" <= sqrt(E kv / Fy) = "+N(lim)+": Vn = 0.60 Fy h t";}
  else if(ht<=1.51*lim){vn=.6*t*t*Math.Sqrt(kv*fy*e);detail="sqrt(E kv / Fy) < h / t = "+N(ht)+" <= 1.51 sqrt(E kv / Fy): Vn = 0.60 t^2 sqrt(kv Fy E)";}
  else{vn=.904*e*kv*t*t*t/h;detail="h / t = "+N(ht)+" > 1.51 sqrt(E kv / Fy) = "+N(1.51*lim)+": Vn = 0.904 E kv t^3 / h";}return vn/1000;}
 static string N(double v){return v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);}
}
/* laps of a continuous purlin (v16.3.10, owner: "If tuloy tuloy dapat chineck mo yung splicing ng purlins at location niya"): the purlin pieces
   lap over every interior support, a = LapLength each side of the support centreline, bolted together at both lap ends and at the support. Inside the
   lap the two sections share the moment (half each, equal stiffness); beyond the lap end one section carries it all - so the hogging check uses
   max(M / 2 inside the lap, M beyond the lap end) with the free-flange buckling of the support region (PurlinDesigner.ContinuousCase). The tail of the
   ending piece carries M_support / 2 at the support and nothing at its end: the lap-end bolts take P = M_support / (2 a) (purlin to purlin, single
   shear). The pieces (end L + a, interior L + 2a) must come out of the purlin stock length. */
class PurlinLapDesign {
 public double Each,Stock,Bolt,Hole,Pitch,FirstBolt,P,Msup,MaxPiece;public int Bolts,Spans;public bool Auto;public string PCase="",Choice="";
 public readonly List<double[]> Pieces=new List<double[]>();
 public readonly List<PurlinCleatCheck> Checks=new List<PurlinCleatCheck>();public readonly List<string> Problems=new List<string>();public readonly List<string> Notes=new List<string>();
 public bool Ok{get{return Problems.Count==0&&Checks.All(c=>c.Ok);}}
 public double Worst{get{return Problems.Count>0?double.PositiveInfinity:Checks.Count==0?0:Checks.Max(c=>c.Ratio);}}
 public IEnumerable<string> Failures{get{foreach(var p in Problems)yield return p;foreach(var c in Checks.Where(c=>!c.Ok))yield return c.Name+": "+c.Demand.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" > "+c.Capacity.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" "+c.Unit;}}
 public string Describe(){var f=System.Globalization.CultureInfo.InvariantCulture;return "laps "+Each.ToString("0",f)+" mm each side of every interior support (total "+(2*Each).ToString("0",f)+" mm), "+Bolts+"-"+PurlinCleat.BoltName(Bolt)+" A307 bolts at each lap end; longest piece "+MaxPiece.ToString("0.###",f)+" m of "+Stock.ToString("0.###",f)+" m stock";}
}
static class PurlinLaps {
 /* lap lengths tried by the automatic design: 7.5 / 10 / 12.5 / 15 % of the span each side, at least 300 mm, rounded up to 50 mm */
 internal static double[] Candidates(double span){return new[]{.075,.1,.125,.15}.Select(q=>Math.Max(300,Math.Ceiling(q*span*1000/50-1e-9)*50)).Distinct().ToArray();}
 internal static PurlinLapDesign Design(PurlinDesignInput i,PurlinDesignResult r){int n=i.Spans;double L=i.Span,a=i.LapLength/1000;var lap=new PurlinLapDesign{Each=i.LapLength,Stock=i.StockLength,Spans=n,P=r.LapP,PCase=r.LapPCase,Msup=r.LapMsup};
  /* pieces along the purlin (4 or more spans: 4 drawn, the interior pieces repeat) */
  for(int k=0;k<n;k++){double x0=k==0?0:k*L-a,x1=k==n-1?n*L:(k+1)*L+a;lap.Pieces.Add(new[]{x0,x1});}lap.MaxPiece=lap.Pieces.Max(q=>q[1]-q[0]);
  if(lap.MaxPiece>i.StockLength+1e-9)lap.Problems.Add("purlin pieces of "+N(lap.MaxPiece)+" m (span "+N(L)+" m + "+(n>2?"2 laps":"1 lap")+" of "+N(a)+" m) are longer than the "+N(i.StockLength)+" m stock: order longer purlins, shorten the spans or lap less - otherwise design as simply supported");
  if(2*a>.5*L+1e-9)lap.Problems.Add("lap "+N(2*a)+" m total is more than half the span");
  double tp=i.Profile.T,hp=i.Profile.H,fu=i.PurlinFu;
  var sizes=!i.Welded&&i.CleatBolt>0?new[]{i.CleatBolt}:PurlinCleat.BoltSizes.Where(d=>d>=12).ToArray();var counts=i.LapBolts>0?new[]{i.LapBolts}:new[]{2,3,4};
  PurlinLapDesign best=null;
  foreach(var d in sizes)foreach(var nb in counts){var t=Try(lap,d,nb,tp,hp,fu,a);if(t.Ok){best=t;goto done;}if(best==null||t.Worst<best.Worst)best=t;}
  done:
  best.Choice=i.LapBolts>0?"":"bolts automatic";
  best.Notes.Add("Laps centred on every interior support, from "+N(a)+" m before to "+N(a)+" m past it; bolts at both lap ends and at the support through both webs ("+(i.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase)?"Z purlins nested":"C purlins lapped back to back, webs together")+").");
  best.Notes.Add("Inside the lap the two sections share the moment equally (same section, equal stiffness); the analysis keeps a constant EI (the stiffer lap draws a little more support moment - covered by the free-flange check with the full lap length) and neglects the load on the lap.");
  return best;}
 static PurlinLapDesign Try(PurlinLapDesign src,double d,int nb,double tp,double hp,double fu,double a){var l=new PurlinLapDesign{Each=src.Each,Stock=src.Stock,Spans=src.Spans,P=src.P,PCase=src.PCase,Msup=src.Msup,MaxPiece=src.MaxPiece,Bolt=d,Bolts=nb};
  l.Pieces.AddRange(src.Pieces);l.Problems.AddRange(src.Problems);
  l.Hole=d+2;l.Pitch=PurlinCleat.Up5(3*d);l.FirstBolt=PurlinCleat.Up5(3*tp+d);double top=l.FirstBolt+(nb-1)*l.Pitch,webTop=hp-3*tp-d;
  if(top>webTop+1e-6)l.Problems.Add(nb+" "+PurlinCleat.BoltName(d)+" lap bolts at "+N(l.Pitch*1)+" mm do not fit in the purlin web (top bolt "+N(top)+" mm > "+N(webTop)+" mm)");
  double ab=Math.PI*d*d/4,per=l.P/nb;
  l.Checks.Add(new PurlinCleatCheck{Name="Lap bolt shear (purlin to purlin)",Clause="NSCP 510.3.6 (A307)",Formula="P = M_support / (2 a) = "+N(l.Msup)+" / (2 x "+N(a)+") = "+N(l.P)+" kN ("+l.PCase+"); per bolt P / "+nb+"; Va = Fnv Ab / 2.00 = 188 x "+N(ab)+" / 2.00",Demand=per,Capacity=PurlinCleat.Fnv*ab/PurlinCleat.OmegaBolt/1000,Unit="kN/bolt"});
  double dt=d/tp,cb=dt<10?3:dt<=22?4-.1*dt:1.8;
  l.Checks.Add(new PurlinCleatCheck{Name="Lap bolt bearing on the purlin web",Clause="AISI S100 E3.3.1",Formula="C = "+N(cb)+", mf = 1.00; Pa = C mf d t Fu / 2.50 = "+N(cb)+" x "+N(d)+" x "+N(tp)+" x "+N(fu)+" / 2.50",Demand=per,Capacity=cb*d*tp*fu/2.5/1000,Unit="kN/bolt"});
  return l;}
 static string N(double v){return v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);}
 /* the purlin pieces and the laps along the roof (to scale along the purlin) */
 internal static void Draw(System.Drawing.Graphics g,System.Drawing.RectangleF rc,PurlinDesignInput i,PurlinLapDesign lap,float fontSize){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.FillRectangle(System.Drawing.Brushes.White,rc);if(lap==null)return;
  var ink=System.Drawing.Color.FromArgb(40,52,66);var c1=System.Drawing.Color.FromArgb(39,110,160);var c2=System.Drawing.Color.FromArgb(205,120,20);
  int n=lap.Spans;double L=i.Span,tot=n*L;float x0=rc.X+20,w=rc.Width-40;Func<double,float> X=x=>x0+(float)(x/tot*w);float yb=rc.Y+rc.Height*0.62f;
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var br=new System.Drawing.SolidBrush(ink))using(var pen=new System.Drawing.Pen(ink,1f)){
   g.DrawString("PURLIN PIECES AND LAPS (elevation along the purlin, "+n+(i.Spans==4?" or more":"")+" spans of "+N(L)+" m)",ReportPaperScope.MakeFont(fontSize,System.Drawing.FontStyle.Bold),br,rc.X+4,rc.Y+2);
   for(int k=0;k<=n;k++){float x=X(k*L);g.FillPolygon(br,new[]{new System.Drawing.PointF(x,yb+4),new System.Drawing.PointF(x-6,yb+14),new System.Drawing.PointF(x+6,yb+14)});var t=k==0||k==n?"end":"S"+k;var sz=g.MeasureString(t,f);g.DrawString(t,f,br,x-sz.Width/2,yb+15);}
   for(int k=0;k<lap.Pieces.Count;k++){var pc=lap.Pieces[k];float y=yb-(k%2==0?10:20);using(var pp=new System.Drawing.Pen(k%2==0?c1:c2,4f))g.DrawLine(pp,X(pc[0]),y,X(pc[1]),y);var t="piece "+(k+1)+": "+N(pc[1]-pc[0])+" m";var sz=g.MeasureString(t,f);g.DrawString(t,f,br,(X(pc[0])+X(pc[1]))/2-sz.Width/2,y-sz.Height-(k%2==0?2:4)-(k%2==0?0:10));}
   using(var lb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(50,190,45,45)))for(int k=1;k<n;k++){float a=X(k*L-lap.Each/1000),b=X(k*L+lap.Each/1000);g.FillRectangle(lb,a,yb-26,b-a,22);var t="lap "+N(2*lap.Each/1000)+" m";var sz=g.MeasureString(t,f);g.DrawString(t,f,br,(a+b)/2-sz.Width/2,yb+28);}
   using(var bb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(190,45,45)))for(int k=1;k<n;k++)foreach(var x in new[]{k*L-lap.Each/1000,k*L,k*L+lap.Each/1000}){float px=X(x);g.FillEllipse(bb,px-2.5f,yb-17.5f,5,5);}
   var note="bolts ● at each lap end and at the support; longest piece "+N(lap.MaxPiece)+" m, stock "+N(lap.Stock)+" m";g.DrawString(note,f,br,rc.X+4,rc.Bottom-g.MeasureString(note,f).Height-2);}}
}
}