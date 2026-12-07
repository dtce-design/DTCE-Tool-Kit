using System;using System.Collections.Generic;using System.Linq;
namespace BeamScheduleFormatter {
/* Continuous purlins over equal spans (owner, 6 December 2026: "walang option na continuous yung design ng purlin?"): an elastic continuous
   beam of n equal spans with a uniform load per span, solved by the three-moment equation (EI constant). Support moments are negative
   (hogging), sagging positive, deflection downward positive. Used for the strong axis over the rafters, and for the weak axis over the
   sag rods (segments). */
static class ContinuousBeam {
 /* support moments M[0..n] (M[0] = M[n] = 0) for n equal spans of length l with uniform loads w[j] on span j:
    M(i-1) + 4 M(i) + M(i+1) = -(w(i-1) + w(i)) l^2 / 4 (equal spans, constant EI), solved as a tridiagonal system */
 internal static double[] SupportMoments(int n,double l,double[] w){return SupportMoments(n,l,w,0.0,0.0,0.0);}
 /* end overhangs (owner, 6 December 2026: "pwede din magka cantilever yung purlins ... at simple span"): cl / cr past the end supports, their
    uniform loads in w[n] (left) and w[n + 1] (right); the end support moments are known, -w c^2 / 2 */
 internal static double Wl(double[] w,int n){return w.Length>n?w[n]:0;}internal static double Wr(double[] w,int n){return w.Length>n+1?w[n+1]:0;}
 internal static double[] SupportMoments(int n,double l,double[] w,double unused,double cl,double cr){var m=new double[n+1];m[0]=-Wl(w,n)*cl*cl/2;m[n]=-Wr(w,n)*cr*cr/2;if(n<2)return m;int k=n-1;var a=new double[k];var d=new double[k];
  for(int i=0;i<k;i++){a[i]=4;d[i]=-(w[i]+w[i+1])*l*l/4;}d[0]-=m[0];d[k-1]-=m[n];
  for(int i=1;i<k;i++){double f=1/a[i-1];a[i]-=f;d[i]-=f*d[i-1];}
  for(int i=k-1;i>=0;i--){double next=i+1<k?m[i+2]:0;m[i+1]=(d[i]-next)/a[i];}return m;}
 /* moment at x (0 .. n l) */
 /* support moments of n equal spans lapped over every interior support (owner, 6 December 2026: "yung tama and standard na way"): the lapped
    length (a each side of the support, between the lap-end bolt lines) has both sections, EI doubled (AISI / Murray lapped purlin model).
    Flexibility method on the simple spans: sum_j X_j f_ij + d_i = 0, f_ij = integral m_i m_j / EI, d_i = integral M0 m_i / EI (midpoint rule). */
 internal static double[] SupportMoments(int n,double l,double[] w,double lap,double inner=0,double cl=0,double cr=0){if(lap<=0||n<2)return SupportMoments(n,l,w,0.0,cl,cr);int k=n-1,steps=400;var f=new double[k,k];var d=new double[k];double e0=-Wl(w,n)*cl*cl/2,e1=-Wr(w,n)*cr*cr/2;
  for(int j=0;j<n;j++)for(int q=0;q<steps;q++){double u=(q+.5)*l/steps,x=j*l+u,dx=l/steps;double xs=Math.Round(x/l)*l;bool two=xs>1e-9&&xs<n*l-1e-9&&Math.Abs(x-xs)<=lap&&Math.Abs(x-xs)>=inner;double ei=two?2:1;
   double m0=w[j]*u*(l-u)/2+(j==0?e0*(1-u/l):0)+(j==n-1?e1*u/l:0);var unit=new double[k];if(j>=1)unit[j-1]=1-u/l;if(j<=k-1)unit[j]=u/l;
   for(int a=0;a<k;a++){if(unit[a]==0)continue;d[a]+=m0*unit[a]/ei*dx;for(int b=0;b<k;b++)if(unit[b]!=0)f[a,b]+=unit[a]*unit[b]/ei*dx;}}
  var xsol=Solve(f,d.Select(v=>-v).ToArray());var m=new double[n+1];m[0]=e0;m[n]=e1;for(int a=0;a<k;a++)m[a+1]=xsol[a];return m;}
 static double[] Solve(double[,] a,double[] b){int n=b.Length;var m=(double[,])a.Clone();var r=(double[])b.Clone();
  for(int c=0;c<n;c++){int p=c;for(int q=c+1;q<n;q++)if(Math.Abs(m[q,c])>Math.Abs(m[p,c]))p=q;if(p!=c){for(int q=0;q<n;q++){var t=m[c,q];m[c,q]=m[p,q];m[p,q]=t;}var t2=r[c];r[c]=r[p];r[p]=t2;}
   for(int q=c+1;q<n;q++){double f=m[q,c]/m[c,c];for(int z=c;z<n;z++)m[q,z]-=f*m[c,z];r[q]-=f*r[c];}}
  var x=new double[n];for(int c=n-1;c>=0;c--){double s=r[c];for(int z=c+1;z<n;z++)s-=m[c,z]*x[z];x[c]=s/m[c,c];}return x;}
 internal static double Moment(int n,double l,double[] w,double[] ms,double x,double cl=0,double cr=0){if(x<0)return cl>0?-Wl(w,n)*Math.Pow(Math.Max(0,x+cl),2)/2:0;if(x>n*l)return cr>0?-Wr(w,n)*Math.Pow(Math.Max(0,n*l+cr-x),2)/2:0;int j=Math.Min(n-1,Math.Max(0,(int)Math.Floor(x/l)));double u=x-j*l;return ms[j]*(1-u/l)+ms[j+1]*u/l+w[j]*u*(l-u)/2;}
 /* shear just right of x (positive up on the left face) */
 internal static double Shear(int n,double l,double[] w,double[] ms,double x,double cl=0,double cr=0){if(x<0)return cl>0&&x>-cl?-Wl(w,n)*(x+cl):0;if(x>n*l)return cr>0&&x<n*l+cr?Wr(w,n)*(n*l+cr-x):0;int j=Math.Min(n-1,Math.Max(0,(int)Math.Floor(x/l)));double u=x-j*l;return w[j]*(l/2-u)+(ms[j+1]-ms[j])/l;}
 /* support reactions R[0..n] */
 internal static double[] Reactions(int n,double l,double[] w,double[] ms,double cl=0,double cr=0){var r=new double[n+1];for(int j=0;j<n;j++){double left=w[j]*l/2+(ms[j+1]-ms[j])/l,right=w[j]*l/2-(ms[j+1]-ms[j])/l;r[j]+=left;r[j+1]+=right;}r[0]+=Wl(w,n)*cl;r[n]+=Wr(w,n)*cr;return r;}
 /* deflection x EI at x (simply supported span with its end moments) */
 internal static double DeflectionEI(int n,double l,double[] w,double[] ms,double x,double cl=0,double cr=0){
  /* overhang: the end slope of the span carried out, plus the cantilever under its own load w s^2 (6c^2 - 4cs + s^2) / 24 */
  if(x<0&&cl>0){double s0=Math.Min(cl,-x),th=w[0]*l*l*l/24+ms[0]*l/3+ms[1]*l/6,wl=Wl(w,n);return -th*s0+wl*s0*s0*(6*cl*cl-4*cl*s0+s0*s0)/24;}
  if(x>n*l&&cr>0){double s0=Math.Min(cr,x-n*l),th=-(w[n-1]*l*l*l/24+ms[n-1]*l/6+ms[n]*l/3),wr=Wr(w,n);return th*s0+wr*s0*s0*(6*cr*cr-4*cr*s0+s0*s0)/24;}
  int j=Math.Min(n-1,Math.Max(0,(int)Math.Floor(x/l)));double u=x-j*l;
  return w[j]*u*(l*l*l-2*l*u*u+u*u*u)/24+ms[j]*(l-u)*u*(2*l-u)/(6*l)+ms[j+1]*u*(l*l-u*u)/(6*l);}
 internal static double MaxDeflectionEI(int n,double l,double[] w){return MaxDeflectionEI(n,l,w,0,0,0);}
 /* with overhangs the tip deflection is scaled by limitSpan / (2 c): a cantilever is held to the limit of a span twice its length, so the
    result compares with the span limit limitSpan / ratio */
 internal static double MaxDeflectionEI(int n,double l,double[] w,double cl,double cr,double limitSpan){var ms=SupportMoments(n,l,w,0.0,cl,cr);double best=0;for(int k=0;k<=60*n;k++){double v=DeflectionEI(n,l,w,ms,l*n*k/(60.0*n));if(Math.Abs(v)>Math.Abs(best))best=v;}
  if(cl>0){double v=DeflectionEI(n,l,w,ms,-cl,cl,cr)*limitSpan/(2*cl);if(Math.Abs(v)>Math.Abs(best))best=v;}if(cr>0){double v=DeflectionEI(n,l,w,ms,n*l+cr,cl,cr)*limitSpan/(2*cr);if(Math.Abs(v)>Math.Abs(best))best=v;}return best;}
 /* every live-load pattern of n spans (bit j = span j loaded), the full pattern first */
 internal static IEnumerable<bool[]> Patterns(int n){int full=(1<<n)-1;yield return Enumerable.Repeat(true,n).ToArray();for(int b=1;b<full;b++)yield return Enumerable.Range(0,n).Select(j=>((b>>j)&1)==1).ToArray();}
 /* with overhangs: n + 2 members (span 0 .. n-1, left overhang, right overhang); an absent overhang is never toggled */
 internal static IEnumerable<bool[]> Patterns(int n,double cl,double cr){if(cl<=0&&cr<=0){foreach(var p in Patterns(n))yield return p;yield break;}
  foreach(var p in Patterns(n+2))if((cl>0||p[n])&&(cr>0||p[n+1]))yield return p;}
 internal static double[] Loads(int n,double permanent,double live,bool[] pattern){return Enumerable.Range(0,pattern.Length).Select(j=>permanent+(pattern[j]?live:0)).ToArray();}
 /* the purlin span pattern spread over its sag-rod segments (k segments per span) */
 internal static double[] SegmentLoads(int spans,int k,double permanent,double live,bool[] pattern){var w=Enumerable.Range(0,spans*k).Select(s=>permanent+(pattern[s/k]?live:0)).ToList();if(pattern.Length>spans){w.Add(permanent+(pattern[spans]?live:0));w.Add(permanent+(pattern[spans+1]?live:0));}return w.ToArray();}
}
/* one flexural region of a continuous purlin for a load case */
class PurlinRegion {public string Kind;public double M,Lb,Cb=1,Fe,Fc,Fb,Ratio;public bool Unchecked;public int Support=-1;/* lapped support: the full hogging moment, and the demand on one section (half inside the lap, full beyond its end) */public double MFull;public bool Lapped;/* hogging segment on an end overhang (free tip) */public bool Overhang;}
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
 public double Each,Stock,Bolt,Hole,Pitch,FirstBolt,P,Msup,MaxPiece,EndDist,EndM,EndV,EndRatio,Depth;public string EndCase="";public bool Nested,Sleeved,Simple;public double Inner,SleeveLength,Gap,CleatLength,Cl,Cr;public bool CleatBolted;public int Bolts,Spans;public bool Auto;public string PCase="",Choice="";
 public readonly List<double[]> Pieces=new List<double[]>();
 /* support positions (m) and the supports with a splice (lap / sleeve); why each splice is there (purlin line) */
 public double[] X;public bool[] At;public string[] Why;public bool Line;
 /* splice plates in the span (PurlinPlateSplice): splice points, envelope demands there, plate and bolt group */
 public bool Plate;public double[] SpliceX=new double[0];public double SpliceM,SpliceV,SpliceMy,PlateT,PlateH,PlateLength,PlateEnd,PlateFy,PlateFu,LineGap;public int Lines=1;public readonly List<PurlinSpliceRow> Rows=new List<PurlinSpliceRow>();
 public IEnumerable<int> Spliced{get{if(At!=null)for(int s=1;s+1<At.Length;s++)if(At[s])yield return s;}}
 public readonly List<PurlinCleatCheck> Checks=new List<PurlinCleatCheck>();public readonly List<string> Problems=new List<string>();public readonly List<string> Notes=new List<string>();
 public bool Ok{get{return Problems.Count==0&&Checks.All(c=>c.Ok);}}
 public double Worst{get{return Problems.Count>0?double.PositiveInfinity:Checks.Count==0?0:Checks.Max(c=>c.Ratio);}}
 public IEnumerable<string> Failures{get{foreach(var p in Problems)yield return p;foreach(var c in Checks.Where(c=>!c.Ok))yield return c.Name+": "+c.Demand.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" > "+c.Capacity.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" "+c.Unit;}}
 public string Describe(){var f=System.Globalization.CultureInfo.InvariantCulture;
  if(Plate)return SpliceX.Length==0?"one piece, no splice":SpliceX.Length+" splice"+(SpliceX.Length>1?"s":"")+" in the span (splicing zone near the inflection point), each a plate "+PlateT.ToString("0.#",f)+" x "+PlateH.ToString("0",f)+" x "+PlateLength.ToString("0",f)+" mm with "+Lines+" x "+Bolts+"-"+PurlinCleat.BoltName(Bolt)+" A307 bolts each side; longest piece "+MaxPiece.ToString("0.###",f)+" m of "+Stock.ToString("0.###",f)+" m stock";
  if(Simple)return "simple spans: purlins butted at every interior support ("+Gap.ToString("0",f)+" mm gap), each end "+(Bolt>0?Bolts+"-"+PurlinCleat.BoltName(Bolt)+" A307 bolts to the cleat":"fixed to the cleat on its own")+", no moment passed; longest piece "+MaxPiece.ToString("0.###",f)+" m of "+Stock.ToString("0.###",f)+" m stock";if(Sleeved)return "C purlins butted at every interior support with sleeves "+SleeveLength.ToString("0",f)+" mm long ("+Each.ToString("0",f)+" mm each side to the outer bolts), "+Bolts+"-"+PurlinCleat.BoltName(Bolt)+" A307 bolts at each sleeve bolt line; longest piece "+MaxPiece.ToString("0.###",f)+" m of "+Stock.ToString("0.###",f)+" m stock";return "laps "+Each.ToString("0",f)+" mm each side of every interior support (total "+(2*Each).ToString("0",f)+" mm), "+Bolts+"-"+PurlinCleat.BoltName(Bolt)+" A307 bolts at each lap end; longest piece "+MaxPiece.ToString("0.###",f)+" m of "+Stock.ToString("0.###",f)+" m stock";}
}
static class PurlinLaps {
 /* sleeved C purlins: butt gap at the support (mm) and the nominal inner bolt line used in the analysis (m from the support) */
 internal const double SleeveGap=10,SleeveInner=.05;
 /* lap lengths tried by the automatic design: 7.5 / 10 / 12.5 / 15 % of the span each side, at least 300 mm, rounded up to 50 mm */
 internal static double[] Candidates(double span){return new[]{.075,.1,.125,.15}.Select(q=>Math.Max(300,Math.Ceiling(q*span*1000/50-1e-9)*50)).Distinct().ToArray();}
 /* purlin pieces between the splices: a lapped piece runs e past the lap-end bolts of each splice (a + e beyond the support); a sleeved piece
    stops at the butt gap; the end pieces carry the overhangs; between two splices the purlin runs continuous over the other supports */
 internal static List<double[]> PiecesFor(double[] x,bool[] at,double cl,double cr,bool sleeved,double a,double e){int n=x.Length-1;double g2=SleeveGap/2000;var r=new List<double[]>();double start=-cl;
  for(int s=1;s<n;s++)if(at[s]){r.Add(new[]{start,sleeved?x[s]-g2:x[s]+a+e});start=sleeved?x[s]+g2:x[s]-a-e;}r.Add(new[]{start,x[n]+cr});return r;}
 /* splicing plan of a purlin line (owner, 6 December 2026: "ikaw na bahala, gawan mo ng splicing plan"): splices only at supports; the fewest
    splices that keep every piece within the stock length (each piece as long as the stock allows, from the left end), plus the supports in
    force (a support whose hogging needs the lap). A support whose next span alone does not fit is spliced anyway (the piece is flagged). */
 internal static bool[] Plan(double[] x,double cl,double cr,double stock,bool sleeved,double a,double e,bool[] force){int n=x.Length-1;var at=new bool[n+1];double g2=SleeveGap/2000;
  Func<int,double> endAt=q=>sleeved?x[q]-g2:x[q]+a+e;Func<int,double> startAt=q=>sleeved?x[q]+g2:x[q]-a-e;double start=-cl;int last=0;
  while(true){int forced=-1;for(int q=last+1;q<n;q++)if(force!=null&&force[q]){forced=q;break;}
   if(forced<0&&x[n]+cr-start<=stock+1e-9)break;int best=-1;for(int q=last+1;q<n;q++){if(endAt(q)-start<=stock+1e-9)best=q;if(q==forced)break;}
   int pick=best>=0?best:last+1;if(pick>=n)break;at[pick]=true;start=startAt(pick);last=pick;}
  return at;}

 /* simple spans (owner, 6 December 2026: "bolted splice for simple span at continuous"): the standard joint is at the support - the two purlin
    ends butt over the cleat with a gap and each end has its own bolt line to the cleat; no moment passes, so each piece is one span long */
 internal static PurlinLapDesign Simple(PurlinDesignInput i,PurlinDesignResult r){double L=i.Span,g2=SleeveGap/2000;var cl=r.Cleat;
  var l=new PurlinLapDesign{Simple=true,Stock=i.StockLength,Spans=3,Depth=i.Profile.H,Gap=SleeveGap,Nested=i.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase),Choice=""};
  if(cl!=null&&!cl.Welded){l.Bolt=cl.Bolt;l.Bolts=cl.Bolts;l.Hole=cl.Hole;l.Pitch=cl.Pitch;l.FirstBolt=cl.FirstBolt;l.EndDist=PurlinCleat.Up5(1.5*cl.Bolt);l.Inner=(SleeveGap/2+l.EndDist)/1000;l.CleatBolted=true;l.CleatLength=cl.Length;}
  l.Cl=i.Cl;l.Cr=i.Cr;l.Pieces.Add(new[]{-l.Cl,L-g2});l.Pieces.Add(new[]{L+g2,2*L-g2});l.Pieces.Add(new[]{2*L+g2,3*L+l.Cr});l.MaxPiece=l.Pieces.Max(q=>q[1]-q[0]);
  if(l.MaxPiece>i.StockLength+1e-9)l.Problems.Add("simple span purlins of "+N(l.MaxPiece)+" m"+(l.Cl>0?" (with the overhang)":"")+" are longer than the "+N(i.StockLength)+" m stock: splices are made only at the supports (a splice in the span is not standard) - order longer purlins, add a support or use a continuous purlin with laps / sleeves");
  l.Notes.Add("Standard simple-span joint: the purlins butt over every interior support with a "+N(SleeveGap)+" mm gap; "+(l.Bolt>0?"each end has its own line of "+l.Bolts+"-"+PurlinCleat.BoltName(l.Bolt)+" A307 bolts through the cleat, "+N(l.EndDist)+" mm (>= 1.5 d) from the purlin end":"each end is welded to the cleat on its own")+"; no bolts join the two purlins, so no moment passes and each span is simply supported (as designed). The cleat checks cover the bolts.");
  l.Notes.Add("Splices only at supports, never in the span; holes d + 2 mm, spacing >= 3 d, end distance >= 1.5 d (AISI S100 E3.1).");
  return l;}
 internal static PurlinLapDesign Design(PurlinDesignInput i,PurlinDesignResult r){int n=i.Spans;double L=i.Span,a=i.LapLength/1000;
  var lap=new PurlinLapDesign{Each=i.LapLength,Stock=i.StockLength,Spans=n,P=r.LapP,PCase=r.LapPCase,Msup=r.LapMsup,EndM=r.LapEndM,EndV=r.LapEndV,EndRatio=r.LapEndRatio,EndCase=r.LapEndCase,Depth=i.Profile.H,Nested=i.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase),Sleeved=i.Sleeved,Gap=i.Sleeved?SleeveGap:0,Cl=i.Cl,Cr=i.Cr,CleatBolted=r.Cleat!=null&&!r.Cleat.Welded,CleatLength=r.Cleat!=null?r.Cleat.Length:0,X=i.Line().X,At=i.LappedSupports(),Why=i.SpliceWhy,Line=i.IsLine};
  double tp=i.Profile.T,hp=i.Profile.H,fu=i.PurlinFu;
  var sizes=!i.Welded&&i.CleatBolt>0?new[]{i.CleatBolt}:PurlinCleat.BoltSizes.Where(d=>d>=12).ToArray();var counts=i.LapBolts>0?new[]{i.LapBolts}:new[]{2,3,4};
  PurlinLapDesign best=null;
  foreach(var d in sizes)foreach(var nb in counts){var t=Try(lap,d,nb,tp,hp,fu,a,L);if(t.Ok){best=t;goto done;}if(best==null||t.Worst<best.Worst)best=t;}
  done:
  best.Choice=i.LapBolts>0?"":"bolts automatic";
  if(best.Line&&best.MaxPiece>i.StockLength+1e-9)best.Problems.Insert(0,"a purlin piece of "+N(best.MaxPiece)+" m is longer than the "+N(i.StockLength)+" m stock: a span"+(best.Sleeved?"":" with its laps")+" is too long for the stock - order longer purlins or add a support");
  else if(best.Sleeved&&best.MaxPiece>i.StockLength+1e-9)best.Problems.Insert(0,"purlin pieces of "+N(best.MaxPiece)+" m (one span less the butt gap) are longer than the "+N(i.StockLength)+" m stock: order longer purlins or shorten the spans");
  else if(best.MaxPiece>i.StockLength+1e-9)best.Problems.Insert(0,"purlin pieces of "+N(best.MaxPiece)+" m (span "+N(L)+" m + "+(n>2?"2 laps":"1 lap")+" of "+N(a)+" m + "+N(best.EndDist)+" mm end distance) are longer than the "+N(i.StockLength)+" m stock: order longer purlins, shorten the spans or lap less - otherwise design as simply supported");
  /* sleeved, bolted cleat: each butted purlin end bolts to the cleat through its inner bolt line, so the cleat runs past both inner lines */
  if(best.Sleeved&&cleatShort(best)){double need=PurlinCleat.Up5(2*(best.Inner*1000+1.5*best.Bolt));
   if(i.CleatLength<=0&&r.Cleat!=null){r.Cleat.Length=need;best.CleatLength=need;best.Notes.Add("Cleat lengthened to "+N(need)+" mm so that both butted purlin ends bolt to it through the inner sleeve bolt lines.");}
   else best.Problems.Add("the bolted cleat ("+N(best.CleatLength)+" mm) does not reach the inner sleeve bolts: make the cleat at least "+N(need)+" mm long, or weld the cleat");}
  double lmin=L;foreach(var s in best.Spliced)lmin=Math.Min(lmin,Math.Min(best.X[s]-best.X[s-1],best.X[s+1]-best.X[s]));
  if(best.Line&&!best.Spliced.Any()){best.Checks.Clear();best.Problems.Clear();best.Notes.Add("The whole purlin line is one piece of "+N(best.MaxPiece)+" m (within the "+N(i.StockLength)+" m stock): no splice is needed; the purlin runs continuous over every support.");return best;}
  if(2*a>.5*lmin+1e-9)best.Problems.Add((best.Sleeved?"sleeve ":"lap ")+N(2*a)+" m total is more than half the span");
  best.Checks.Add(new PurlinCleatCheck{Name=best.Sleeved?"Bending and shear at the outer sleeve bolts (purlin alone)":"Bending and shear at the lap end (one section)",Clause="AISI S100 C3.3.1",Formula="sqrt((M / Ma)^2 + (V / Va)^2) with M = "+N(best.EndM)+" kN.m, V = "+N(best.EndV)+" kN ("+best.EndCase+"); limit",Demand=best.EndRatio,Capacity=1,Unit=""});
  if(best.Sleeved){
   best.Notes.Add("Standard sleeved C purlin (C sections cannot nest): the purlins butt over every interior support with a "+N(SleeveGap)+" mm gap; a sleeve of the same C section, "+N(best.SleeveLength)+" mm long, is bolted back to back to both webs - inner bolts "+N(best.Inner*1000)+" mm and outer bolts a = "+N(a*1000)+" mm from the support, each "+N(best.EndDist)+" mm or more from the ends of the purlin and the sleeve; the purlin ends bolt to the cleat through the inner bolt lines"+(i.Welded?" (welded cleat: the inner bolts hold the purlin and the sleeve, each purlin end is welded / bolted to the cleat)":"")+".");
   best.Notes.Add("Analysis: EI doubled between the inner and the outer bolt lines (purlin + sleeve), single over the butt (sleeve alone) and beyond the sleeve; the sleeve alone carries the full support moment and shear at the butt (bending with shear checked there); at the outer bolts the purlin alone carries M and V; each purlin end transfers M_support to the sleeve by a bolt couple P = M_support / (a - inner) (support moment used, conservative).");}
  else{
   best.Notes.Add("Standard lapped purlin: laps centred on every interior support, a = "+N(a*1000)+" mm each side measured from the support to the lap-end bolt line; each piece runs "+N(best.EndDist)+" mm past its lap-end bolts; "+(best.Nested?"Z purlins nested (one inside the other), webs together":"C purlins lapped back to back, webs together")+"; the cleat bolts pass through the cleat and both webs.");
   best.Notes.Add("Analysis: the lapped length has both sections, EI doubled (lapped purlin model); inside the lap the two sections share the moment and shear equally; at each lap end one section carries the full moment and shear (bending with shear checked there); the lap-end bolts take P = M_support / (2 a) from the ending piece.");
  }
  best.Notes.Add((best.Sleeved?"Sleeves":"Laps")+" only at supports, never in the span; bolts snug tight in round holes d + 2 mm; spacing >= 3 d, end distance >= 1.5 d (AISI S100 E3.1).");
  return best;}
 static bool cleatShort(PurlinLapDesign l){return l.CleatBolted&&l.CleatLength<2*(l.Inner*1000+1.5*l.Bolt)-1e-6;}
 static PurlinLapDesign Try(PurlinLapDesign src,double d,int nb,double tp,double hp,double fu,double a,double L){var l=new PurlinLapDesign{Each=src.Each,Stock=src.Stock,Spans=src.Spans,P=src.P,PCase=src.PCase,Msup=src.Msup,Bolt=d,Bolts=nb,EndM=src.EndM,EndV=src.EndV,EndRatio=src.EndRatio,EndCase=src.EndCase,Depth=src.Depth,Nested=src.Nested,Sleeved=src.Sleeved,Cl=src.Cl,Cr=src.Cr,Gap=src.Gap,CleatBolted=src.CleatBolted,CleatLength=src.CleatLength,X=src.X,At=src.At,Why=src.Why,Line=src.Line};
  /* end distance past the lap-end bolts: 1.5 d (AISI S100 E3.1) or the shear tear-out need t e Fu / 2.00 >= P per bolt */
  double perBolt=src.P/nb;l.EndDist=Math.Max(PurlinCleat.Up5(1.5*d),PurlinCleat.Up5(perBolt*1000*2.0/(tp*fu)));
  /* sleeve: inner bolts e past the butted purlin end; the bolt couple arm a - inner sets P, which sets e again (a few passes) */
  if(l.Sleeved)for(int it=0;it<6;it++){l.Inner=(l.Gap/2+l.EndDist)/1000;l.P=l.Msup/Math.Max(.01,a-l.Inner);l.EndDist=Math.Max(PurlinCleat.Up5(1.5*d),PurlinCleat.Up5(l.P/nb*1000*2.0/(tp*fu)));}
  int n=src.Spans;double e=l.EndDist/1000;
  /* pieces along the purlin (4 or more spans: 4 drawn, the interior pieces repeat): each runs e past its lap-end bolt line */
  l.Pieces.AddRange(PiecesFor(l.X,l.At,l.Cl,l.Cr,l.Sleeved,a,e));if(l.Sleeved)l.SleeveLength=2*(a*1000+l.EndDist);
  l.MaxPiece=l.Pieces.Max(q=>q[1]-q[0]);if(l.Sleeved&&a<l.Inner+Math.Max(3*d,l.EndDist)/1000*2-1e-9)l.Problems.Add("sleeve too short: a = "+N(a*1000)+" mm leaves too little between the inner bolts ("+N(l.Inner*1000)+" mm) and the outer bolts");
  l.Hole=d+2;l.Pitch=PurlinCleat.Up5(3*d);l.FirstBolt=PurlinCleat.Up5(3*tp+d);double top=l.FirstBolt+(nb-1)*l.Pitch,webTop=hp-3*tp-d;
  if(top>webTop+1e-6)l.Problems.Add(nb+" "+PurlinCleat.BoltName(d)+" lap bolts at "+N(l.Pitch*1)+" mm do not fit in the purlin web (top bolt "+N(top)+" mm > "+N(webTop)+" mm)");
  double ab=Math.PI*d*d/4,per=l.P/nb;
  l.Checks.Add(new PurlinCleatCheck{Name=l.Sleeved?"Sleeve bolt shear (purlin to sleeve)":"Lap bolt shear (purlin to purlin)",Clause="NSCP 510.3.6 (A307)",Formula=(l.Sleeved?"P = M_support / (a - inner) = "+N(l.Msup)+" / ("+N(a)+" - "+N(l.Inner)+") = ":"P = M_support / (2 a) = "+N(l.Msup)+" / (2 x "+N(a)+") = ")+N(l.P)+" kN ("+l.PCase+"); per bolt P / "+nb+"; Va = Fnv Ab / 2.00 = 188 x "+N(ab)+" / 2.00",Demand=per,Capacity=PurlinCleat.Fnv*ab/PurlinCleat.OmegaBolt/1000,Unit="kN/bolt"});
  if(l.Pitch<3*d-1e-9)l.Problems.Add("lap bolt spacing below 3 d");
  l.Checks.Add(new PurlinCleatCheck{Name="Lap bolt end distance / shear tear-out of the purlin web",Clause="AISI S100 E3.1",Formula="e = "+N(l.EndDist)+" mm (>= 1.5 d = "+N(1.5*d)+"); Pa = t e Fu / 2.00 = "+N(tp)+" x "+N(l.EndDist)+" x "+N(fu)+" / 2.00",Demand=per,Capacity=tp*l.EndDist*fu/2.0/1000,Unit="kN/bolt"});
  double dt=d/tp,cb=dt<10?3:dt<=22?4-.1*dt:1.8;
  l.Checks.Add(new PurlinCleatCheck{Name="Lap bolt bearing on the purlin web",Clause="AISI S100 E3.3.1",Formula="C = "+N(cb)+", mf = 1.00; Pa = C mf d t Fu / 2.50 = "+N(cb)+" x "+N(d)+" x "+N(tp)+" x "+N(fu)+" / 2.50",Demand=per,Capacity=cb*d*tp*fu/2.5/1000,Unit="kN/bolt"});
  return l;}
 static string N(double v){return v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);}
 /* splice detail at an interior support, to scale: elevation of the lap (both pieces, lap-end bolts, cleat bolts, dimensions) and the section
    through the lap (C back to back or Z nested on the cleat) */
 internal static void DrawDetail(System.Drawing.Graphics g,System.Drawing.RectangleF rc,PurlinDesignInput i,PurlinLapDesign lap,PurlinCleatDesign cl,float fontSize){
  if(lap!=null&&lap.Plate){PurlinPlateSplice.DrawDetail(g,rc,i,lap,fontSize);return;}
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.FillRectangle(System.Drawing.Brushes.White,rc);if(lap==null)return;
  var ink=System.Drawing.Color.FromArgb(40,52,66);var c1=System.Drawing.Color.FromArgb(39,110,160);var c2=System.Drawing.Color.FromArgb(205,120,20);var red=System.Drawing.Color.FromArgb(190,45,45);
  double a=lap.Each,e=lap.EndDist,h=lap.Depth,half=lap.Simple?Math.Max(260,(cl!=null?cl.Length/2:0)+120):a+e+60;float ew=rc.Width*0.68f,top=rc.Y+22,avail=rc.Height-(lap.Sleeved?112:80);float sc=(float)Math.Min((ew-30)/(2*half),avail/(h+40));float cx=rc.X+ew/2,yb=top+(float)(h*sc)+6;
  Func<double,float> X=x=>cx+(float)(x*sc);Func<double,float> Y=y=>yb-(float)(y*sc);
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,System.Drawing.FontStyle.Bold))using(var br=new System.Drawing.SolidBrush(ink))using(var pen=new System.Drawing.Pen(ink,1f)){
   g.DrawString(lap.Simple?"SPLICE AT AN INTERIOR SUPPORT, SIMPLE SPANS (butt joint) - elevation on the web":lap.Sleeved?"SPLICE (SLEEVE) DETAIL AT AN INTERIOR SUPPORT - elevation on the web":"SPLICE (LAP) DETAIL AT AN INTERIOR SUPPORT - elevation on the web",fb,br,rc.X+4,rc.Y+2);
   /* support member and cleat */
   using(var sb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(225,230,236)))g.FillRectangle(sb,X(-70),yb,X(70)-X(-70),14);g.DrawRectangle(pen,X(-70),yb,X(70)-X(-70),14);
   if(cl!=null){float lc=(float)(cl.Length*sc),ch=(float)(cl.Angle.H*sc);using(var cb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(242,216,186)))g.FillRectangle(cb,cx-lc/2,yb-ch,lc,ch);g.DrawRectangle(pen,cx-lc/2,yb-ch,lc,ch);}
   if(lap.Simple){
    /* simple spans: two purlin ends butted over the cleat, each with its own bolt line; nothing joins the purlins to each other */
    double gp=lap.Gap/2,inn=lap.Inner*1000;
    using(var p1=new System.Drawing.Pen(c1,1.8f))g.DrawRectangle(p1,rc.X+8,Y(h),X(-gp)-rc.X-8,(float)(h*sc));
    using(var p2=new System.Drawing.Pen(c2,1.8f))g.DrawRectangle(p2,X(gp),Y(h),rc.X+ew-8-X(gp),(float)(h*sc));
    g.DrawString("purlin span 1",f,new System.Drawing.SolidBrush(c1),rc.X+10,Y(h)-14);var tq="purlin span 2";g.DrawString(tq,f,new System.Drawing.SolidBrush(c2),rc.X+ew-10-g.MeasureString(tq,f).Width,Y(h)-14);
    if(lap.Bolt>0){float r1=Math.Max(2.5f,(float)(lap.Hole/2*sc));using(var bb=new System.Drawing.SolidBrush(red))foreach(var x in new[]{-inn,inn})for(int k=0;k<lap.Bolts;k++){float y=Y(lap.FirstBolt+k*lap.Pitch);g.FillEllipse(bb,X(x)-r1,y-r1,2*r1,2*r1);}}
    else if(cl!=null)using(var wp=new System.Drawing.Pen(red,2.2f))foreach(var x in new[]{-gp-4,gp+4})g.DrawLine(wp,X(x),Y(Math.Min(cl.Angle.H,h)-5),X(x),yb-2);
    g.DrawLine(pen,cx,Y(h)-6,cx,yb+18);g.DrawString("support centreline, butt gap "+N(lap.Gap)+" mm",f,br,cx+3,yb+16);
    if(lap.Bolt>0){float yd=yb+34;g.DrawLine(pen,X(-inn),yd,X(inn),yd);foreach(var m in new[]{-inn,-gp,gp,inn})g.DrawLine(pen,X(m),yd-4,X(m),yd+4);var et="e "+N(e)+" past each purlin end";var esz=g.MeasureString(et,f);g.DrawString(et,f,br,X(inn)+6,yd-esz.Height/2);}
    var st3=(lap.Bolt>0?lap.Bolts+"-"+PurlinCleat.BoltName(lap.Bolt)+" A307 bolts per purlin end through the cleat, pitch "+N(lap.Pitch)+", first bolt "+N(lap.FirstBolt)+" mm above the bottom":"each purlin end welded to the cleat")+"; the two purlins are not joined to each other (no moment passes - simple spans)";
    g.DrawString(st3,f,br,new System.Drawing.RectangleF(rc.X+4,yb+52,ew-8,30));}
   else if(lap.Sleeved){
    /* sleeved C: purlins butt at the support (gap), the sleeve spans both; inner and outer bolt lines each side */
    double gp=lap.Gap/2,inn=lap.Inner*1000;
    using(var p1=new System.Drawing.Pen(c1,1.8f)){g.DrawRectangle(p1,rc.X+8,Y(h),X(-gp)-rc.X-8,(float)(h*sc));g.DrawRectangle(p1,X(gp),Y(h),rc.X+ew-8-X(gp),(float)(h*sc));}
    using(var p2=new System.Drawing.Pen(c2,1.8f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash})g.DrawRectangle(p2,X(-a-e),Y(h)+2,X(a+e)-X(-a-e),(float)(h*sc)-4);
    using(var lb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(22,205,120,20)))g.FillRectangle(lb,X(-a-e),Y(h),X(a+e)-X(-a-e),(float)(h*sc));
    g.DrawString("purlin",f,new System.Drawing.SolidBrush(c1),rc.X+10,Y(h)-14);var tq="purlin";g.DrawString(tq,f,new System.Drawing.SolidBrush(c1),rc.X+ew-10-g.MeasureString(tq,f).Width,Y(h)-14);
    var sl="sleeve (same C, back to back)";var ssz=g.MeasureString(sl,f);g.DrawString(sl,f,new System.Drawing.SolidBrush(c2),(X(-a-e)+X(a+e))/2-ssz.Width/2,Y(h)-14);
    float r1=Math.Max(2.5f,(float)(lap.Hole/2*sc));using(var bb=new System.Drawing.SolidBrush(red))foreach(var x in new[]{-a,-inn,inn,a})for(int k=0;k<lap.Bolts;k++){float y=Y(lap.FirstBolt+k*lap.Pitch);g.FillEllipse(bb,X(x)-r1,y-r1,2*r1,2*r1);}
    g.DrawLine(pen,cx,Y(h)-6,cx,yb+18);g.DrawString("support centreline, butt gap "+N(lap.Gap)+" mm",f,br,cx+3,yb+16);
    float yd1=yb+34,yd2=yb+50;g.DrawLine(pen,X(-a-e),yd1,X(a+e),yd1);foreach(var m in new[]{-a-e,-a,a,a+e})g.DrawLine(pen,X(m),yd1-4,X(m),yd1+4);
    g.DrawLine(pen,X(-a),yd2,X(a),yd2);foreach(var m in new[]{-a,-inn,0.0,inn,a})g.DrawLine(pen,X(m),yd2-4,X(m),yd2+4);
    Action<double,double,float,string> dm=(x0,x1,yy,tx)=>{var sz=g.MeasureString(tx,f);g.DrawString(tx,f,br,(X(x0)+X(x1))/2-sz.Width/2,yy+2);};
    var et="e "+N(e);var esz=g.MeasureString(et,f);g.DrawString(et,f,br,X(-a-e)-esz.Width-2,yd1-esz.Height/2);g.DrawString(et,f,br,X(a+e)+2,yd1-esz.Height/2);dm(-a,a,yd1,"2a = "+N(2*a)+" (outer bolt lines)");dm(-a,-inn,yd2,N(a-inn));dm(inn,a,yd2,N(a-inn));dm(-inn,inn,yd2+12,"inner bolts i = "+N(inn)+" each side");
    var st2="sleeve "+N(lap.SleeveLength)+" mm; "+lap.Bolts+"-"+PurlinCleat.BoltName(lap.Bolt)+" at each bolt line (outer at a, inner i from the support), pitch "+N(lap.Pitch)+", first bolt "+N(lap.FirstBolt)+" mm above the bottom"+(cl!=null&&!cl.Welded?"; the inner bolts also pass through the cleat":"");
    g.DrawString(st2,f,br,new System.Drawing.RectangleF(rc.X+4,yd2+28,ew-8,30));}
   else{
   /* the two pieces (ending piece left, continuing piece right), webs drawn as outlines */
   using(var p1=new System.Drawing.Pen(c1,1.8f))g.DrawRectangle(p1,rc.X+8,Y(h),X(a+e)-rc.X-8,(float)(h*sc));
   using(var p2=new System.Drawing.Pen(c2,1.8f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash})g.DrawRectangle(p2,X(-a-e),Y(h)+2,rc.X+ew-8-X(-a-e),(float)(h*sc)-2);
   g.DrawString("piece 1",f,new System.Drawing.SolidBrush(c1),rc.X+10,Y(h)-14);var tp2="piece 2";g.DrawString(tp2,f,new System.Drawing.SolidBrush(c2),rc.X+ew-10-g.MeasureString(tp2,f).Width,Y(h)-14);
   using(var lb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(28,190,45,45)))g.FillRectangle(lb,X(-a),Y(h),X(a)-X(-a),(float)(h*sc));
   /* bolts */
   float r0=Math.Max(2.5f,(float)(lap.Hole/2*sc));using(var bb=new System.Drawing.SolidBrush(red)){foreach(var x in new[]{-a,a})for(int k=0;k<lap.Bolts;k++){float y=Y(lap.FirstBolt+k*lap.Pitch);g.FillEllipse(bb,X(x)-r0,y-r0,2*r0,2*r0);}
    if(cl!=null&&!cl.Welded)for(int k=0;k<cl.Bolts;k++){float y=Y(cl.FirstBolt+k*cl.Pitch);g.FillEllipse(bb,cx-r0,y-r0,2*r0,2*r0);}}
   g.DrawLine(pen,cx,Y(h)-6,cx,yb+18);g.DrawString("support centreline",f,br,cx+3,yb+16);
   /* dimension chain under the support */
   float yd=yb+34;var marks=new[]{-a-e,-a,0,a,a+e};g.DrawLine(pen,X(-a-e),yd,X(a+e),yd);foreach(var m in marks)g.DrawLine(pen,X(m),yd-4,X(m),yd+4);
   Action<double,double,string> dim=(x0,x1,tx)=>{var sz=g.MeasureString(tx,f);g.DrawString(tx,f,br,(X(x0)+X(x1))/2-sz.Width/2,yd+3);};
   dim(-a-e,-a,"e "+N(e));dim(-a,0,"a "+N(a));dim(0,a,"a "+N(a));dim(a,a+e,"e "+N(e));
   var lt="lap 2a = "+N(2*a)+" mm between the lap-end bolts; "+lap.Bolts+"-"+PurlinCleat.BoltName(lap.Bolt)+" at each lap end, pitch "+N(lap.Pitch)+", first bolt "+N(lap.FirstBolt)+" mm above the bottom";
   g.DrawString(lt,f,br,new System.Drawing.RectangleF(rc.X+4,yd+18,ew-8,30));
   }
   /* section through the lap */
   float sx=rc.X+ew+10,sw=rc.Width-ew-14;g.DrawString(lap.Simple?"SECTION AT THE SUPPORT":lap.Sleeved?"SECTION THROUGH THE SLEEVE":"SECTION THROUGH THE LAP",fb,br,sx,rc.Y+2);double b=i.Profile.B,t=Math.Max(i.Profile.T,1);float s2=(float)Math.Min((sw-20)/(2*b+40),avail/(h+40));float mx=sx+sw/2,by=top+(float)(h*s2)+6;
   Func<double,double,System.Drawing.PointF> P=(x,y)=>new System.Drawing.PointF(mx+(float)(x*s2),by-(float)(y*s2));
   using(var pa=new System.Drawing.Pen(c1,2f))using(var pb=new System.Drawing.Pen(c2,2f)){
    if(lap.Simple){if(lap.Nested)g.DrawLines(pa,new[]{P(-b,h),P(0,h),P(0,0),P(b,0)});else g.DrawLines(pa,new[]{P(-b,h),P(-t,h),P(-t,0),P(-b,0)});}
    else if(lap.Nested){g.DrawLines(pa,new[]{P(-b,h),P(0,h),P(0,0),P(b,0)});g.DrawLines(pb,new[]{P(-b,h+t*2),P(t*2,h+t*2),P(t*2,-0.0),P(b+t*2,0)});}
    else{g.DrawLines(pa,new[]{P(-b,h),P(-t,h),P(-t,0),P(-b,0)});g.DrawLines(pb,new[]{P(b,h),P(t,h),P(t,0),P(b,0)});}}
   if(cl!=null){using(var cb=new System.Drawing.Pen(System.Drawing.Color.FromArgb(160,110,40),2.4f)){var leg=cl.Angle.H;var x0=lap.Nested?-t*2:-t*3;g.DrawLines(cb,new[]{P(x0,leg),P(x0,-t),P(x0-cl.Angle.B,-t)});}}
   using(var sb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(225,230,236))){var q0=P(-b-10,-t*2);g.FillRectangle(sb,q0.X,q0.Y,(float)((2*b+20)*s2),10);}
   using(var bb=new System.Drawing.Pen(red,1.6f))for(int k=0;k<(lap.Simple&&lap.Bolt<=0?0:lap.Bolts);k++){var y=lap.FirstBolt+k*lap.Pitch;g.DrawLine(bb,P(-30,y),P(30,y));}
   var st=lap.Simple?(lap.Nested?"Z":"C")+" purlin on the cleat":lap.Nested?"Z purlins nested, webs together":lap.Sleeved?"C purlin (blue) and C sleeve (orange) back to back":"C purlins back to back, webs together";g.DrawString(st+(lap.Simple?(lap.Bolt>0?"; bolts through the web and the cleat":"; welded to the cleat"):"; bolts through both webs"+(cl!=null&&!cl.Welded?" and the cleat":"")),f,br,new System.Drawing.RectangleF(sx,by+16,sw,40));}}
 /* the purlin pieces and the laps along the roof (to scale along the purlin) */
 internal static void Draw(System.Drawing.Graphics g,System.Drawing.RectangleF rc,PurlinDesignInput i,PurlinLapDesign lap,float fontSize){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.FillRectangle(System.Drawing.Brushes.White,rc);if(lap==null)return;
  var ink=System.Drawing.Color.FromArgb(40,52,66);var c1=System.Drawing.Color.FromArgb(39,110,160);var c2=System.Drawing.Color.FromArgb(205,120,20);
  double L=i.Span;var xs=lap.X??Enumerable.Range(0,(lap.Simple?3:lap.Spans)+1).Select(k=>k*L).ToArray();int n=xs.Length-1;var at=lap.At??Enumerable.Range(0,n+1).Select(k=>k>0&&k<n).ToArray();
  double tot=xs[n]+lap.Cl+lap.Cr;float x0=rc.X+20,w=rc.Width-40;Func<double,float> X=x=>x0+(float)((x+lap.Cl)/tot*w);
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,System.Drawing.FontStyle.Bold))using(var br=new System.Drawing.SolidBrush(ink))using(var pen=new System.Drawing.Pen(ink,1f)){
   string spans=lap.Line?SpanText(xs):n+(i.Spans==4&&!lap.Simple?" or more":"")+" spans of "+N(L)+" m";float lh=g.MeasureString("Ag",f).Height;
   g.DrawString(lap.Simple?"PURLIN PIECES (simple spans, 3 of "+N(L)+" m shown)":"SPLICING PLAN ("+spans+")",fb,br,rc.X+4,rc.Y+2);
   /* legend (owner, 7 December 2026: "hindi ko gets ito") */
   float lx=rc.X+4,ly=rc.Y+4+lh*1.3f;Action<System.Drawing.Color,string,int> leg=(col,t,kind)=>{using(var lb=new System.Drawing.SolidBrush(col))using(var lp=new System.Drawing.Pen(col,4f)){if(kind==0)g.DrawLine(lp,lx,ly+lh/2,lx+18,ly+lh/2);else if(kind==1)g.FillRectangle(lb,lx,ly+1,18,lh-2);else if(kind==2)g.FillEllipse(lb,lx+6,ly+lh/2-3,6,6);else g.FillPolygon(lb,new[]{new System.Drawing.PointF(lx+9,ly+1),new System.Drawing.PointF(lx+3,ly+lh-1),new System.Drawing.PointF(lx+15,ly+lh-1)});}
    g.DrawString(t,f,br,lx+21,ly);lx+=21+g.MeasureString(t,f).Width+12;};
   leg(c1,"purlin pieces P1, P2 ... (alternate colours)",0);if(!lap.Simple)leg(lap.Plate?System.Drawing.Color.FromArgb(120,205,120,20):System.Drawing.Color.FromArgb(90,190,45,45),lap.Plate?"splice plate":lap.Sleeved?"sleeve (splice)":"lap (splice)",1);if(!(lap.Simple&&lap.Bolt<=0))leg(System.Drawing.Color.FromArgb(190,45,45),"bolt",2);leg(ink,"support (S0, S1 ...)",3);
   float yb=Math.Max(ly+lh*3.2f,rc.Y+rc.Height*0.48f),yd=yb+16+lh*1.6f;
   using(var gp=new System.Drawing.Pen(System.Drawing.Color.FromArgb(180,188,196),1f))g.DrawLine(gp,X(-lap.Cl),yb,X(xs[n]+lap.Cr),yb);
   /* pieces: alternate rows so the joints show */
   for(int k=0;k<lap.Pieces.Count;k++){var pc=lap.Pieces[k];float y=yb-(k%2==0?6:14);using(var pp=new System.Drawing.Pen(k%2==0?c1:c2,4f))g.DrawLine(pp,X(pc[0]),y,X(pc[1]),y);
    var t="P"+(k+1);var sz=g.MeasureString(t,f);g.DrawString(t,f,br,(X(pc[0])+X(pc[1]))/2-sz.Width/2,yb-14-sz.Height-(k%2==0?2:lh));}
   using(var lb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(50,190,45,45)))for(int k=1;k<n&&!lap.Simple&&!lap.Plate;k++)if(at[k]){float a=X(xs[k]-lap.Each/1000),b=X(xs[k]+lap.Each/1000);g.FillRectangle(lb,a,yb-20,b-a,22);}
   using(var bb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(190,45,45)))for(int k=1;k<n;k++)if(lap.Simple||at[k]&&!lap.Plate){double xk=xs[k];foreach(var x in lap.Simple?(lap.Bolt>0?new[]{xk-lap.Inner,xk+lap.Inner}:new double[0]):lap.Sleeved?new[]{xk-lap.Each/1000,xk-lap.Inner,xk+lap.Inner,xk+lap.Each/1000}:new[]{xk-lap.Each/1000,xk,xk+lap.Each/1000}){float px=X(x);g.FillEllipse(bb,px-2.5f,yb-12.5f,5,5);}}
   if(lap.Plate)using(var pb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(70,205,120,20)))using(var bb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(190,45,45)))foreach(var sx in lap.SpliceX){float a=X(sx-lap.PlateLength/2000),b=X(sx+lap.PlateLength/2000);if(b-a<6){a-=3;b+=3;}g.FillRectangle(pb,a,yb-20,b-a,22);g.FillEllipse(bb,X(sx)-2.5f,yb-12.5f,5,5);}
   float lastLabel=-1e9f;
   for(int k=0;k<=n;k++){float x=X(xs[k]);g.FillPolygon(br,new[]{new System.Drawing.PointF(x,yb+3),new System.Drawing.PointF(x-5,yb+12),new System.Drawing.PointF(x+5,yb+12)});var t="S"+k;var sz=g.MeasureString(t,f);if(x-sz.Width/2>lastLabel+2||k==n){g.DrawString(t,f,br,x-sz.Width/2,yb+13);lastLabel=x+sz.Width/2;}}
   /* dimension line: spans and overhangs (m) */
   var marks=new List<double>();if(lap.Cl>0)marks.Add(-lap.Cl);marks.AddRange(xs);if(lap.Cr>0)marks.Add(xs[n]+lap.Cr);
   g.DrawLine(pen,X(marks[0]),yd,X(marks[marks.Count-1]),yd);float lastS=-1e9f;
   for(int k=0;k<marks.Count;k++){float x=X(marks[k]);g.DrawLine(pen,x-3,yd+3,x+3,yd-3);g.DrawLine(pen,x,yd-4,x,yd+4);
    if(k+1<marks.Count){var t=N(marks[k+1]-marks[k]);var sz=g.MeasureString(t,f);float cx=(x+X(marks[k+1]))/2;if(cx-sz.Width/2>lastS+2&&sz.Width<X(marks[k+1])-x+8){g.DrawString(t,f,br,cx-sz.Width/2,yd-sz.Height-1);lastS=cx+sz.Width/2;}}}
   /* plain notes */
   var lines=new List<string>();
   lines.Add("Pieces (m): "+string.Join(",  ",lap.Pieces.Select((pc,k)=>"P"+(k+1)+" "+N(pc[1]-pc[0])))+"   (stock "+N(lap.Stock)+" m)");
   if(lap.Simple)lines.Add("Each piece spans one bay; the ends meet at the support, each bolted to its own cleat.");
   else if(lap.Plate)lines.Add(lap.SpliceX.Length>0?"Splice plates at "+string.Join(", ",lap.Rows.Select(q=>N(q.Dist)+" m from "+q.From))+"; the purlin is continuous over all supports.":"One piece, no splice.");
   else{var sp=lap.Line?lap.Spliced.Select(q=>"S"+q).ToList():Enumerable.Range(1,Math.Max(n-1,0)).Where(k=>at[k]).Select(k=>"S"+k).ToList();
    lines.Add(sp.Count>0?(lap.Sleeved?"Sleeve ":"Lap ")+N(lap.Sleeved?lap.SleeveLength/1000:2*lap.Each/1000)+" m centred on "+string.Join(", ",sp)+"; continuous over the other supports.":"One piece, no splice.");}
   float ny=rc.Bottom-2-lines.Count*lh;foreach(var t in lines){g.DrawString(t,f,br,new System.Drawing.RectangleF(rc.X+4,ny,rc.Width-8,lh*1.2f));ny+=lh;}}}
 internal static string SpanText(double[] xs){var parts=new List<string>();int k=0,n=xs.Length-1;while(k<n){double l=xs[k+1]-xs[k];int c=1;while(k+c<n&&Math.Abs(xs[k+c+1]-xs[k+c]-l)<1e-9)c++;parts.Add(c>1?c+"@"+N(l):N(l));k+=c;}return "spans "+string.Join(", ",parts)+" m";}
}
}