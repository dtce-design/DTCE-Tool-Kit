using System;using System.Linq;using System.Collections.Generic;using System.Globalization;
namespace BeamScheduleFormatter {
/* Purlin limit states that were listed as "not checked" (owner, 7 December 2026: "ituloy mo lahat"; "compute mo based sa code hindi based sa
   excel"). NSCP 2015 Chapter 5 = AISI S100 (ASD):
   - B4 edge stiffener (lip): Ia, RI, n, k of the compression flange; lip effective width ds = ds' RI (B3.2, k = 0.43)
   - C3.1.4 distortional buckling, simplified method (a) for C and Z with simple lips: kd, Fd, Mcrd, Mnd; Omega = 1.67
   - C3.4.1 / C3.5.1 web crippling (one-flange loading, fastened to the support) - applies only when the purlin bears on its flange
   - sag rods: rod tension from the slope component (reactions of the purlin spanning between the rods, Z lateral thrust Ixy / Ix added),
     accumulated over the purlins of one roof side; threaded rod Fnt = 0.75 Fu, Omega = 2.00 (NSCP 510.3.6 / AISC J3.6); web pull-over at the
     washer (AISI E4.4.2 form, Omega = 3.0) */
class PurlinLipCheck {public double S,WOverT,Ia,Is,RI=1,N,K=4,Dw,DsPrime,Ds,D;public bool Full=true,InRange=true;}
class PurlinDistortional {public double Ho,Bo,D,Kd,Fd,Sf,My,Mcrd,LambdaD,Mnd,Ma,Mbraced,Mfree,RatioBraced,RatioFree;public string CaseBraced="",CaseFree="";public readonly List<string> Range=new List<string>();public bool Ok{get{return RatioBraced<=1+1e-9&&RatioFree<=1+1e-9;}}}
class PurlinCrippling {public bool Applies;public double C,Cr,Cn,Ch,Omega,R,N,H,PnEnd,PnInt,PaEnd,PaInt,Pend,Pint,RatioEnd,RatioInt,Combined;public string Why="";}
class PurlinSagRod {public int Rods,Purlins;public double Coef,Wt,Wlat,F,T,Dia,Ab,Fu=400,Fy=248,Ta,Ratio,Washer,Pov,Pova,PovRatio,Hole,FromTop,Stagger;public string Case="";public bool Ok{get{return Rods==0||Ratio<=1+1e-9&&PovRatio<=1+1e-9;}}}
static class PurlinChecks {
 internal static readonly double[] RodSizes={10,12,16,20,25};
 static double Lambda(double k,double w,double t,double f,double e){return 1.052/Math.Sqrt(k)*(w/t)*Math.Sqrt(Math.Max(f,1e-9)/e);}
 static double Rho(double l){return l<=.673?1:Math.Min(1,(1-.22/l)/l);}
 /* B4: compression flange with a simple lip (theta = 90 deg) at stress f */
 internal static PurlinLipCheck Lip(SteelProfile p,double f,double e){var c=new PurlinLipCheck();double t=p.T,w=p.B-2*t;c.D=p.Lip;c.Dw=c.D/w;double d=c.D-t;
  c.S=1.28*Math.Sqrt(e/Math.Max(f,1e-9));c.WOverT=w/t;if(c.D<=t){c.Full=false;c.K=.43;c.RI=0;return c;}
  c.DsPrime=Rho(Lambda(.43,d,t,f,e))*d;
  if(c.WOverT<=.328*c.S){c.K=4;c.RI=1;c.Ds=c.DsPrime;return c;}
  c.Full=false;c.Ia=Math.Min(399*Math.Pow(t,4)*Math.Pow(c.WOverT/c.S-.328,3),Math.Pow(t,4)*(115*c.WOverT/c.S+5));c.Is=Math.Pow(d,3)*t/12;
  c.RI=c.Ia>0?Math.Min(1,c.Is/c.Ia):1;c.N=Math.Max(1.0/3,.582-c.WOverT/(4*c.S));
  if(c.Dw<=.25)c.K=Math.Min(4,3.57*Math.Pow(c.RI,c.N)+.43);else{c.K=Math.Min(4,(4.82-5*Math.Min(c.Dw,.8))*Math.Pow(c.RI,c.N)+.43);if(c.Dw>.8)c.InRange=false;}
  c.Ds=c.DsPrime*c.RI;return c;}
 /* C3.1.4(a): simplified distortional buckling of C and Z sections with simple lips (beta = 1, k_phi = 0: no sheeting restraint taken) */
 internal static PurlinDistortional Distortional(PurlinDesignInput i,PurlinDesignResult r){var p=i.Profile;var c=new PurlinDistortional();double t=p.T;
  c.Ho=p.H;c.Bo=p.B;c.D=p.Lip;if(c.D<=t)return null;
  double ho=c.Ho/t,bo=c.Bo/t,dt=c.D/t,hb=c.Ho/c.Bo,db=c.D/c.Bo;
  if(ho<50||ho>200)c.Range.Add("ho/t "+N(ho)+" outside 50-200");if(bo<25||bo>100)c.Range.Add("bo/t "+N(bo)+" outside 25-100");if(dt<=6.25||dt>50)c.Range.Add("D/t "+N(dt)+" outside 6.25-50");
  if(hb<2||hb>8)c.Range.Add("ho/bo "+N(hb)+" outside 2-8");if(db<.04||db>.5)c.Range.Add("D/bo "+N(db)+" outside 0.04-0.5");
  c.Kd=Math.Max(.5,Math.Min(8,.6*Math.Pow(c.Bo*c.D/(c.Ho*t),.7)));c.Fd=c.Kd*Math.PI*Math.PI*i.E/(12*(1-.09))*Math.Pow(t/c.Bo,2);
  c.Sf=i.Properties.Sx;c.My=c.Sf*i.Fy/1e6;c.Mcrd=c.Sf*c.Fd/1e6;c.LambdaD=Math.Sqrt(c.My/c.Mcrd);
  double q=Math.Sqrt(c.Mcrd/c.My);c.Mnd=c.LambdaD<=.673?c.My:(1-.22*q)*q*c.My;c.Ma=c.Mnd/1.67;
  bool cant=i.Support=="Cantilever"&&!i.BeamModel;
  foreach(var lc in r.Cases){double fac=lc.Alternate&&i.AlternateIncrease?4.0/3:1;
   /* m > 0 puts the braced (top) flange in compression; a free flange in compression over a span under uplift is covered by the R-factor
      method where it applies (D6.1.1) */
   Action<double,string,bool> take=(m,where,span)=>{if(Math.Abs(m)<1e-12)return;double ratio=Math.Abs(m)/(c.Ma*fac);
    if(m>0){if(ratio>c.RatioBraced){c.RatioBraced=ratio;c.Mbraced=m;c.CaseBraced=lc.Name+where;}}
    else if(!(span&&r.RApplies)&&ratio>c.RatioFree){c.RatioFree=ratio;c.Mfree=-m;c.CaseFree=lc.Name+where;}};
   if(i.BeamModel)foreach(var g in lc.Regions)take(g.M,g.Kind=="support"?" (support S"+g.Support+")":" (span)",g.Kind!="support");
   else take(cant?-lc.Mx:lc.Mx,cant?" (root)":"",!cant);}
  return c;}
 /* C3.4.1 Table C3.4.1-3/-4 (C and Z, fastened to the support, one-flange loading): end C 4, CR 0.14, CN 0.35, Ch 0.02, Omega 1.75;
    interior C 13, CR 0.23, CN 0.14, Ch 0.01, Omega 1.65; Pn = C t^2 Fy (1 - CR sqrt(R/t))(1 + CN sqrt(N/t))(1 - Ch sqrt(h/t)) (theta 90);
    C3.5.1 interior support: 0.91 (P / Pn) + (M / Mnlo) <= 1.33 / Omega, Omega = 1.70 */
 internal static PurlinCrippling Crippling(PurlinDesignInput i,PurlinDesignResult r){var c=new PurlinCrippling();var p=i.Profile;double t=p.T;
  c.Applies=!i.DesignCleat;c.Why=i.DesignCleat?(i.Welded?"the purlin web is welded to the cleat":"the purlin web is bolted to the cleat")+": the reaction enters the web through the "+(i.Welded?"welds":"bolts")+", not by bearing on the flange - web crippling (C3.4) does not apply. Values below for a purlin seated on its flange.":"the purlin bears on its flange at the supports";
  c.R=t;c.N=i.SeatWidth>0?Math.Min(i.SeatWidth,p.B):Math.Max(50,p.B);c.H=p.H-2*t;
  Func<double,double,double,double,double> pn=(C,cr,cn,ch)=>C*t*t*i.Fy*(1-cr*Math.Sqrt(c.R/t))*(1+cn*Math.Sqrt(c.N/t))*(1-ch*Math.Sqrt(c.H/t))/1000;
  c.PnEnd=pn(4,.14,.35,.02);c.PnInt=pn(13,.23,.14,.01);c.PaEnd=c.PnEnd/1.75;c.PaInt=c.PnInt/1.65;
  foreach(var f in r.SupportForces){double v=Math.Abs(f.Rn);bool interior=i.Continuous||i.Support=="Cantilever";if(!interior){if(v>c.Pend)c.Pend=v;}else if(v>c.Pint)c.Pint=v;}
  if(!i.Continuous&&i.Support!="Cantilever")c.Pend=r.SupportForces.Select(f=>Math.Abs(f.Rn)).DefaultIfEmpty(0).Max();
  c.RatioEnd=c.Pend/c.PaEnd;c.RatioInt=c.Pint/c.PaInt;
  if(c.Pint>0){double mn=r.Se*i.Fy/1e6;double m=r.Cases.SelectMany(q=>q.Regions).Where(q=>q.Kind=="support").Select(q=>Math.Abs(q.MFull!=0?q.MFull:q.M)).DefaultIfEmpty(i.Support=="Cantilever"?r.Cases.Select(q=>Math.Abs(q.Mx)).DefaultIfEmpty(0).Max():0).Max();c.Combined=(.91*c.Pint/c.PnInt+m/mn)/(1.33/1.70);}
  return c;}
 /* sag rods: per purlin, the purlin spans between the rods along the slope - interior reaction of 2 equal spans 1.25 w (L/2), of 3 equal spans
    1.1 w (L/3); the rod line collects it from every purlin of one roof side (tied across the ridge so both sides balance) */
 internal static PurlinSagRod SagRod(PurlinDesignInput i,PurlinDesignResult r){var s=new PurlinSagRod{Rods=i.SagRods,Purlins=Math.Max(1,i.SagRodPurlins),Fy=i.SagRodFy,Fu=i.SagRodFu};if(s.Rods==0)return s;
  s.Coef=s.Rods==1?1.25/2:1.1/3;var p=i.Properties;bool z=Math.Abs(p.Ixy)>1e-6;
  foreach(var c in r.Cases){double wl=z?Math.Abs(c.Normal)*Math.Abs(p.Ixy)/p.Ix:0;double wt=Math.Abs(c.Tangential)+wl;double fac=c.Alternate&&i.AlternateIncrease?4.0/3:1;double f=s.Coef*wt*i.Span/fac;
   if(f>s.F){s.F=f;s.Wt=Math.Abs(c.Tangential);s.Wlat=wl;s.Case=c.Name+(fac>1?" (/ 4/3)":"");}}
  s.T=s.F*s.Purlins;
  foreach(var d in RodSizes){s.Dia=d;s.Ab=Math.PI*d*d/4;s.Ta=.75*s.Fu*s.Ab/2.0/1000;if(s.T<=s.Ta)break;}s.Ratio=s.T/s.Ta;
  /* owner, 7 December 2026 ("hindi ba alternate yung connection ng sagrod, hindi sa iisang butas lang"): the rod line is separate rod pieces from
     purlin to purlin, each in its own hole; the holes of the piece from below and the piece from above are staggered along the purlin, washer + nut
     on both sides of the web at every rod end. The piece below purlin k carries (k - 1) F, the one above k F; the top piece (ridge tie) T = n F. */
  s.Hole=s.Dia+2;s.Stagger=Math.Ceiling(Math.Max(3*s.Hole,50)/5)*5;s.FromTop=Math.Max(40,Math.Min(i.Profile.H/3,75));
  /* pull-over of the purlin web at the washer (E4.4.2 form): Pnov = 1.5 t dw Fu, Omega = 3.0; each hole takes its own rod piece, the most loaded
     one is the ridge piece T - the washer is sized for it (5 mm steps, at most 2 x the distance to the flange) */
  double need=s.T*1000*3.0/(1.5*i.Profile.T*i.PurlinFu);double cap=Math.Max(25,2*s.FromTop-10);s.Washer=Math.Min(cap,Math.Max(Math.Max(2*s.Dia,25),Math.Ceiling(need/5)*5));
  s.Pov=1.5*i.Profile.T*s.Washer*i.PurlinFu/1000;s.Pova=s.Pov/3.0;s.PovRatio=s.T/s.Pova;return s;}
 /* left: section through the purlin web at the rod (to scale); right: rod line up the slope, purlins and the ridge tie */
 internal static void DrawSagRod(System.Drawing.Graphics g,System.Drawing.RectangleF rc,PurlinDesignInput i,PurlinSagRod s,float fontSize){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.FillRectangle(System.Drawing.Brushes.White,rc);if(s==null||s.Rods==0)return;
  var ink=System.Drawing.Color.FromArgb(40,52,66);var blue=System.Drawing.Color.FromArgb(39,110,160);var red=System.Drawing.Color.FromArgb(190,45,45);var p=i.Profile;double h=p.H,b=p.B,t=Math.Max(p.T,1.2),lip=p.Lip;
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,System.Drawing.FontStyle.Bold))using(var br=new System.Drawing.SolidBrush(ink))using(var pen=new System.Drawing.Pen(ink,1f)){
   float lh=g.MeasureString("Ag",f).Height,lw=rc.Width*.42f;
   g.DrawString("SAG ROD CONNECTION (ALTERNATE HOLES)",fb,br,rc.X+4,rc.Y+2);
   /* elevation of the web (looking at it): two holes staggered along the purlin, one rod piece each */
   g.DrawString("purlin web seen from the side, at the sag rod line",f,br,rc.X+4,rc.Y+2+lh*1.1f);
   float ex=rc.X+14,ey=rc.Y+lh*3.4f,ew=lw-28,eh=(float)Math.Min(rc.Height-lh*9,ew*h/(s.Stagger*3));double esc=Math.Min(ew/(s.Stagger*3),eh/h);eh=(float)(h*esc);
   using(var pp=new System.Drawing.Pen(blue,1.5f)){g.DrawRectangle(pp,ex,ey,ew,eh);}
   float hy=ey+(float)(s.FromTop*esc),cx=ex+ew/2,dx=(float)(s.Stagger*esc/2),hr=Math.Max(2.5f,(float)(s.Hole*esc/2)),wr=Math.Max(hr+2,(float)(s.Washer*esc/2));
   /* the rods pass through the web, so in this view each rod piece is its hole */
   foreach(var x in new[]{cx-dx,cx+dx}){using(var wb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(160,160,160)))g.FillEllipse(wb,x-wr,hy-wr,2*wr,2*wr);g.FillEllipse(br,x-hr,hy-hr,2*hr,2*hr);}
   {string at=s.Rods==1?"midspan of the purlin (L/2)":"third point of the purlin (L/3)";using(var cl=new System.Drawing.Pen(ink,1f){DashStyle=System.Drawing.Drawing2D.DashStyle.DashDot})g.DrawLine(cl,cx,ey-lh*.4f,cx,ey+eh+lh*.4f);
    var ma=g.MeasureString(at,f);g.DrawString(at,f,br,cx-ma.Width/2,ey-lh*1.4f);
    string l1="rod to the lower purlin (eave side)",l2="rod to the upper purlin (ridge side)";var m1=g.MeasureString(l1,f);g.DrawString(l1,f,br,Math.Max(ex+2,cx-dx-m1.Width+wr),hy+wr+2);var m2=g.MeasureString(l2,f);g.DrawString(l2,f,br,Math.Min(cx+dx-wr,ex+ew-m2.Width-2),hy+wr+2+lh);}
   var dy=ey+eh+lh*.9f;g.DrawLine(pen,cx-dx,dy,cx+dx,dy);g.DrawLine(pen,cx-dx,dy-3,cx-dx,dy+3);g.DrawLine(pen,cx+dx,dy-3,cx+dx,dy+3);var st=N(s.Stagger)+" stagger";var sz=g.MeasureString(st,f);g.DrawString(st,f,br,cx-sz.Width/2,dy+1);
   var d0=new System.Drawing.PointF(ex-6,ey);var d1=new System.Drawing.PointF(ex-6,hy);g.DrawLine(pen,d0,d1);g.DrawLine(pen,d0.X-3,d0.Y,d0.X+3,d0.Y);g.DrawLine(pen,d1.X-3,d1.Y,d1.X+3,d1.Y);
   g.DrawString(N(s.FromTop)+" from top",f,br,ex+3,(ey+hy)/2-lh/2);
   g.DrawString("Ø"+N(s.Dia)+" rod pieces, holes Ø"+N(s.Hole),f,br,ex,dy+lh*1.1f);g.DrawString("washer "+N(s.Washer)+" + nut both sides of the web",f,br,ex,dy+lh*2.1f);
   g.DrawString(p.Name+", web "+N(h)+" mm",f,br,ex,dy+lh*3.1f);
   /* rod line up the slope */
   float rx=rc.X+lw+20,rw=rc.Right-rx-8;g.DrawString("ROD LINE UP THE SLOPE ("+s.Purlins+" purlins, one rod piece per bay, tied across the ridge)",fb,br,rx,rc.Y+2);
   float y0=rc.Bottom-lh*2.5f,y1=rc.Y+lh*4f;var e=new System.Drawing.PointF(rx+10,y0);var rg=new System.Drawing.PointF(rx+rw*.62f,y1);
   using(var rf=new System.Drawing.Pen(System.Drawing.Color.FromArgb(150,160,170),3f))g.DrawLine(rf,e,rg);var rg2=new System.Drawing.PointF(rg.X+(rg.X-e.X)*.5f,rg.Y+(y0-y1)*.5f);using(var rf=new System.Drawing.Pen(System.Drawing.Color.FromArgb(200,205,210),3f))g.DrawLine(rf,rg,rg2);
   int n=Math.Min(s.Purlins,14);for(int k=0;k<n;k++){float q=n==1?1:(float)k/(n-1);var pt=new System.Drawing.PointF(e.X+(rg.X-e.X)*q,e.Y+(rg.Y-e.Y)*q);using(var pb=new System.Drawing.SolidBrush(blue))g.FillRectangle(pb,pt.X-3,pt.Y-9,6,8);}
   using(var rp=new System.Drawing.Pen(red,2f)){for(int k=0;k+1<n;k++){float q0=(float)k/(n-1),q1=(float)(k+1)/(n-1);float gx=(rg.X-e.X)/(n-1)*.12f,gy=(rg.Y-e.Y)/(n-1)*.12f;g.DrawLine(rp,e.X+(rg.X-e.X)*q0+gx,e.Y+(rg.Y-e.Y)*q0-6+gy,e.X+(rg.X-e.X)*q1-gx,e.Y+(rg.Y-e.Y)*q1-6-gy);}if(n<2)g.DrawLine(rp,e.X,e.Y-6,rg.X,rg.Y-6);g.DrawLine(rp,rg.X,rg.Y-6,rg2.X-(rg2.X-rg.X)*.5f,rg.Y-6+(rg2.Y-rg.Y)*.5f);}
   g.DrawString("eave",f,br,e.X-4,e.Y+4);g.DrawString("ridge: T = n F = "+N(s.T)+" kN",f,br,rg.X+8,rg.Y-6-lh*1.2f);
   var mid=new System.Drawing.PointF((e.X+rg.X)/2,(e.Y+rg.Y)/2);g.DrawString("F = "+N(s.F)+" kN per purlin",f,br,mid.X+10,mid.Y);
   g.DrawString((s.Rods==1?"1 rod line at midspan":"2 rod lines at the third points")+"; ratio "+N(s.Ratio)+", web pull-over "+N(s.PovRatio),f,br,rx,rc.Bottom-lh-2);}}
 static string N(double v){return v.ToString("0.##",CultureInfo.InvariantCulture);}
}
}
