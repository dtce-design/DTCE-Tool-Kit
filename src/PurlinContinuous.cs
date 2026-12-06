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
class PurlinRegion {public string Kind;public double M,Lb,Cb=1,Fe,Fc,Fb,Ratio;public bool Unchecked;public int Support=-1;}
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
}
