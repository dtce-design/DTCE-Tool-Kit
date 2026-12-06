using System;using System.Collections.Generic;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Staircase design sheet (owner, 22 November 2026: "staircase design, lahat ng possible stairs design option. gawin interactive my
   diagrams models etc"). NSCP 2015 (ACI 318-14) reinforced concrete stairs of every usual arrangement:
   - waist-slab stairs spanning along the flight: straight flight, dog-legged (two flights and a half landing), open-well (three
     flights and two landings) - each flight with its landings is a one-way slab on its supports (simply supported, one end or both ends
     continuous), loads per plan area;
   - stairs spanning across the flight: between walls / beams (each step spans the stair width), on two stringer beams (the waist spans
     across, the stringers span along the flight), cantilever steps from a wall or a spine beam;
   - slabless (folded plate / sawtooth) stairs spanning along the flight;
   - spiral stairs of cantilever treads from a central column.
   Loads: self weight (waist on the slope, steps, landings, unit weight 23.6 kN/m3), finishes on the treads and risers, live load per
   NSCP Table 205-1 (stairs and exitways 4.8 kPa) and the 1.33 kN concentrated tread load; U = 1.2D + 1.6L (405.3.1). Design per metre
   width or per step: flexure (422.2, 409.5), minimum steel ρmin bh (Table 424.4.3.2: 0.0020 for fy < 420, 0.0018 × 420 / fy) and spacing 3h / 450 (407.7.2.3), one-way shear
   without stirrups (422.5.5), minimum thickness for deflection (Table 407.3.1.1), distribution bars 5h / 450; geometry (riser,
   tread, 2R + T, width, headroom) against the limits the user sets (PD 1096 / RA 9514 practice). */
class StairInput {
 public string Type="Dog-legged (two flights, half landing)",Support="Simply supported",Landing="Landing spans with the flight";
 public double Riser=175,Tread=275,Width=1200,Waist=175,LandingT=150,BottomLanding=0,TopLanding=0,MidLanding=1300,Gap=100,Nosing=0;
 public int N1=9,N2=9,N3=6;
 public double LL=4.8,Finish=1.1,Gamma=23.6,Point=1.33,Rail=0.5;
 public double Fc=21,Fy=414,Fyt=275,Cover=20,MainDia=12,DistDia=10;
 public double StringerB=250,StringerH=450,StringerDia=16,StirrupDia=10;
 public double ColumnDia=300,OuterRadius=1200,TreadsPerTurn=16;
 /* supports (owner, 23 November 2026: "pwede mag assign ng beam as support tapos sa location niya sa landing"): beams b x h, and the
    landing beam at a distance from the flight (0 = at the landing end); the part of a landing beyond its beam is an overhang */
 /* top bars at the supports and kinks, L/4 of the span into it and at least ld past a kink - the Philippine practice and the default (owner,
    24 November 2026: "if ano ang practce sa ph") - or along the whole flight */public string TopBars=TopBarChoices[0];public static readonly string[] TopBarChoices={"At the supports and kinks, L/4 (Philippine practice)","Full length"};public bool TopFull{get{return !(TopBars??"").StartsWith("At the supports");}}
 public string Supports="Beams";public double BeamB=250,BeamH=400,LandingBeamAt=0,WallT=150;
 /* each flight at its own width (owner, 24 November 2026: "what if magkaiba yung stair width ng flight?"); 0 = the width of flight 1 */
 public double Width2,Width3;public double W(int flight){return flight==2&&Width2>0?Width2:flight==3&&Width3>0?Width3:Width;}
 public double MinFlightWidth{get{double w=Width;if(Flights>=2)w=Math.Min(w,W(2));if(Flights>=3)w=Math.Min(w,W(3));return w;}}
 public bool OnBeams{get{return (Supports??"").StartsWith("Beams");}}
 /* the support of each end and of the sides (owner, 2 December 2026: "isama yung ibang options if beam or wall ang support niya tapos yung support
    sa gilid naka cantilever may support sa isang side na wall"; "proper support ng any kinds of staircase na concrete"): the bottom and the top end
    of a flight on a beam, a wall, the floor slab it runs on into, or the ground (grade beam / footing); "Same as the supports" keeps the Supports
    choice and the Support of the flight (sheets saved before open that way). Steps spanning across rest on walls, beams or one of each; cantilever
    steps from a side wall, a side beam (torsion) or a central spine beam (steps on both sides). */
 public string BottomEnd=EndChoices[0],TopEnd=EndChoices[0],SideSupports=SideChoices[0],CantileverFrom=CantileverChoices[0];public double SideBeamB=300,SideBeamH=500;
 /* where the first step stands on a beam / floor slab bottom support (owner, 5 December 2026: "option first step nakapatong sa beam"); a stem wall on a
    wall footing always carries the first riser at its outer face (owner chose "Riser flush sa wall face") */
 public string FirstStep=FirstStepChoices[0];public static readonly string[] FirstStepChoices={"Beside the support (the flight starts at its face)","On the support (the first riser over its outer face)"};
 public bool FirstStepOn{get{char k=End(false);return k=='F'||(k=='B'||k=='S')&&(FirstStep??"").StartsWith("On");}}
 public static readonly string[] EndChoices={"Same as the supports","Beam","Wall","Floor slab (continuous over the support)","Ground - thickened slab on grade","Ground - wall on a wall footing","Ground - stair on fill (steps on compacted fill)"};
 /* the stair on fill rests on the ground along its whole length - a bottom-end choice only (owner, 6 December 2026: "isama mo na yung stair on fill") */
 public static readonly string[] TopEndChoices=EndChoices.Take(6).ToArray();
 /* the ground end and the support beams are designed (owner, 2 December 2026: "kapag yung support naman ng lower flight is nasa ground ... i design if
    thickened slab or wall footing. Idesign yung wall at foundation niya"; "yung support reinf ng stair ayusin"): allowable soil pressure, depth of the
    footing bottom below the grade, the stem wall thickness, the span of the support beams (0 = the width they carry) */
 public double Qa=100,FootDepth=800,FootWallT=0,SupportSpan=0,FootBar=0,GammaSoil=18;/* FootWallT / FootBar 0 = designed */
 public static readonly string[] SideChoices={"Walls on both sides","Beams on both sides","Wall on one side, beam on the other"};
 public static readonly string[] CantileverChoices={"Side wall (RC)","Side beam (takes the torsion)","Central spine beam (steps on both sides)"};
 public bool EndsChosen{get{return !(BottomEnd??"Same").StartsWith("Same")||!(TopEnd??"Same").StartsWith("Same");}}
 /* B beam, W wall, S floor slab continuous, G ground */
 public char End(bool top){string e=(top?TopEnd:BottomEnd)??"Same";return e.StartsWith("Beam")?'B':e.StartsWith("Wall")?'W':e.StartsWith("Floor")?'S':e.StartsWith("Ground")?(e.IndexOf("wall footing",StringComparison.OrdinalIgnoreCase)>=0?'F':e.IndexOf("on fill",StringComparison.OrdinalIgnoreCase)>=0&&!top?'L':'G'):OnBeams?'B':'W';}
 public static string EndName(char k){return k=='B'?"beam":k=='W'?"wall":k=='S'?"floor slab, continuous over its beam":k=='F'?"ground, on a wall on a wall footing":k=='L'?"ground, a stair on fill (the steps on compacted fill)":"ground, on a thickened slab on grade";}
 public bool SideBeams{get{return Transverse&&!(SideSupports??"Walls").StartsWith("Walls");}}public bool BothSideBeams{get{return (SideSupports??"").StartsWith("Beams");}}
 public bool Spine{get{return Cantilever&&(CantileverFrom??"").StartsWith("Central");}}public bool SideBeamCantilever{get{return Cantilever&&(CantileverFrom??"").StartsWith("Side beam");}}
 /* the cantilever length of a step: half the width from a spine beam, else the width */public double CantileverLength{get{return Spine?Width/2:Width;}}
 /* the span part of a landing of the given depth (mm) and its overhang beyond the beam */
 public double LandingSpan(double depth){return LandingBeamAt>0&&LandingBeamAt<depth?LandingBeamAt:depth;}public double LandingOver(double depth){return depth-LandingSpan(depth);}
 public double MaxRiser=190,MinTread=250,MinWidth=1100,Min2RT=550,Max2RT=700,Headroom=2100;
 public bool Spiral{get{return Type.StartsWith("Spiral");}}
 public bool Cantilever{get{return Type.StartsWith("Cantilever");}}
 public bool Transverse{get{return Type.StartsWith("Spanning across");}}
 public bool Stringer{get{return Type.StartsWith("Stringer");}}
 public bool Slabless{get{return Type.StartsWith("Slabless");}}
 public int Flights{get{return Type.StartsWith("Open-well")?3:Type.StartsWith("Dog-legged")?2:1;}}
 public double Theta{get{return Math.Atan2(Riser,Tread);}}
 public static readonly string[] Types={"Straight flight (waist slab)","Dog-legged (two flights, half landing)","Open-well (three flights, two landings)","Spanning across (each step between walls / beams)","Stringer beams (waist spans between two stringers)","Cantilever steps (from a wall / spine beam)","Slabless / folded plate (sawtooth)","Spiral (cantilever treads from a central column)"};
}
/* one span along the flight: plan segments with their factored and service loads */
class StairSegment {public string Name;public double Length,Wd,Wl;/* kN/m per metre width (dead, live) */public bool Flight;}
class StairMember {public string Name;public double Width;/* mm across, for the bar counts */public List<StairSegment> Segs=new List<StairSegment>();public string Support;/* the discontinuous end is integral with its support (beam), for the moment coefficients */public bool Integral;/* the continuous end is the start (bottom) */public bool ContStart;/* distance along the slab from each end of the member to the face of its support (mm), for the L/4 of the top bars */public double Face0,Face1;/* the whole member rests on compacted fill (stair on fill) */public bool OnFill;/* overhangs beyond the end beams (m) and their loads (kN/m dead, live) */public double OverStart,OverEnd,OverWd,OverWl;public double Length{get{return Segs.Sum(s=>s.Length);}}
 public double X0(StairSegment s){double x=0;foreach(var q in Segs){if(q==s)return x;x+=q.Length;}return x;}}
class StairSupportBeam {public string Name="";public double B,H,L,Wu,Mu,Mneg,Vu,Dia,Stirrup,Spacing;public int Bot,Top;}
class StairGround {public char Kind;public double Rs,Ru,B,H,WallT,WallH,Spacing,Dia,LongDia,WallV,WallHz,Qe,Depth;public int LongN;public bool TwoLayers;}
class StairCheck {public string Name,Clause,Member,Unit,Detail="";public double Demand,Capacity;public bool Ok{get{return Demand<=Capacity*1.0000001;}}public double Ratio{get{return Capacity<=0?99:Demand/Capacity;}}}
class StairResult {
 public StairInput In;public List<StairMember> Members=new List<StairMember>();public List<StairCheck> Checks=new List<StairCheck>();public List<string> Notes=new List<string>();
 public List<string[]> Steel=new List<string[]>();/* member, location, bars */
 public double Wd,Wl,WdLanding,WlLanding;/* kPa on plan */
 public Dictionary<StairMember,double[][]> Diagrams=new Dictionary<StairMember,double[][]>();
 /* the designed supports: the support beam and the ground end (thickened slab or wall on a wall footing), for the drawings */public StairSupportBeam SupBeam;public StairGround Ground;
 /* the step-by-step calculation of each member for the report: member, step, formula with values, result */public List<string[]> Calc=new List<string[]>();/* x, V, M (factored) */
}
static class Staircase {
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 internal static string F(double v,string f){return v.ToString(f,Inv);}
 internal static double Ab(double d){return Math.PI*d*d/4;}
 internal static double Beta1(double fc){return fc<=28?0.85:Math.Max(0.65,0.85-0.05*(fc-28)/7);}
 /* flight dead load per plan area: waist on the slope, half the step, finishes on the tread and riser */
 internal static void Loads(StairInput i,out double wd,out double wl,out double wdL,out double wlL){double R=i.Riser/1000,T=i.Tread/1000,t=i.Waist/1000,k=Math.Sqrt(R*R+T*T)/T;
  wd=i.Gamma*(t*k+R/2)+i.Finish*(R+T)/T;wl=i.LL;wdL=i.Gamma*i.LandingT/1000+i.Finish;wlL=i.LL;}
 internal static void Validate(StairInput i){if(i.Riser<=0||i.Tread<=0||i.Width<=0)throw new Exception("Enter the riser, tread and width.");if(i.Waist<=0||i.LandingT<=0)throw new Exception("Enter the waist and landing thicknesses.");
  if(i.N1<2||(i.Flights>1&&i.N2<2)||(i.Flights>2&&i.N3<2))throw new Exception("Each flight needs at least 2 risers.");if(i.Fc<=0||i.Fy<=0)throw new Exception("Enter f'c and fy.");if(i.MainDia<=0||i.DistDia<=0)throw new Exception("Enter the bar diameters.");
  if(i.Spiral&&(i.OuterRadius<=i.ColumnDia/2||i.TreadsPerTurn<4))throw new Exception("Spiral: the outer radius must exceed the column radius; at least 4 treads per turn.");}
 static double MinThickness(string support,double L){double div=support.StartsWith("Both")?28:support.StartsWith("One")?24:20;return L*1000/div;}
 /* moments by the ACI moment coefficients (NSCP 2015 406.5.2), w = the mean factored load of the span, L = the span:
    - simply supported: statics only (wL²/8);
    - one end continuous: wL²/9 hogging at the continuous end (exterior face of the first interior support, two spans - the sheet does not
      know the number of spans, so the larger two-span value; wL²/10 would hold only for more than two spans); at least wL²/14 sagging when the discontinuous end is integral with its support
      (stair on beams, with wL²/24 hogging there) or wL²/11 when it is unrestrained (on a wall);
    - both ends continuous (interior span): wL²/11 hogging at each support face, at least wL²/16 sagging.
    The diagram is the statics of the loads with those end moments (piecewise loads, landing overhangs); the sagging envelope also takes the
    same statics with the continuity moments reduced until the sagging peak reaches the coefficient value, so a part of the span (landing or
    flight) gets the sagging moment it may see. */
 internal sealed class StairMoments {public double[] X,V,M,Pos;public double PosMax,NegStart,NegEnd,Vmax,VStart,VEnd,Wavg,CPos,CNegStart,CNegEnd;public string Basis="";}
 internal static void Coefficients(StairMember m,out double cPos,out double cNegStart,out double cNegEnd,out string basis){string sup=m.Support??"";
  if(sup.StartsWith("Both")){cPos=1/16.0;cNegStart=cNegEnd=1/11.0;basis="both ends continuous (interior span): Mu- = wL²/11 at each support face, Mu+ >= wL²/16 (406.5.2)";}
  else if(sup.StartsWith("One")){cNegEnd=1/9.0;const string first="Mu- = wL²/9 at the continuous end (exterior face of the first interior support, two spans; wL²/10 only for more than two spans)";if(m.Integral){cPos=1/14.0;cNegStart=1/24.0;basis="one end continuous, discontinuous end integral with its support beam: "+first+", wL²/24 at the discontinuous end, Mu+ >= wL²/14 (406.5.2)";}
   else{cPos=1/11.0;cNegStart=0;basis="one end continuous, discontinuous end unrestrained (wall): "+first+", Mu+ >= wL²/11 (406.5.2)";}}
  else{cPos=1/8.0;cNegStart=cNegEnd=0;basis="simply supported: statics, Mu+ = wL²/8 for a uniform load";}
  if(m.ContStart&&sup.StartsWith("One")){double t=cNegStart;cNegStart=cNegEnd;cNegEnd=t;basis=basis.Replace("continuous end","continuous (bottom) end");}}
 /* statics of the member with its end moments: the continuity moments times scale, an overhang moment where it is larger; relief = the
    overhang carries its dead load only (0.9D factored, D service), so the overhang does not lower the sagging moment more than it can */
 static double[][] Statics(StairMember m,bool factored,double cStart,double cEnd,double scale,out double vo,bool relief=false){double L=m.Length;int n=Math.Max(60,(int)(L*100));Func<StairSegment,double> w=s=>factored?1.2*s.Wd+1.6*s.Wl:s.Wd+s.Wl;
  double W=0,Mo=0;foreach(var s in m.Segs){double a=m.X0(s);W+=w(s)*s.Length;Mo+=w(s)*s.Length*(a+s.Length/2);}double Rb=Mo/L,Ra=W-Rb;double wavg=W/L;
  double Ml=-scale*cStart*wavg*L*L,Mr=-scale*cEnd*wavg*L*L;
  /* a landing overhang beyond its beam hogs the end: the larger of the continuity and the overhang moment */double wo=relief?(factored?0.9*m.OverWd:m.OverWd):factored?1.2*m.OverWd+1.6*m.OverWl:m.OverWd+m.OverWl;if(m.OverStart>0)Ml=Math.Min(Ml,-wo*m.OverStart*m.OverStart/2);if(m.OverEnd>0)Mr=Math.Min(Mr,-wo*m.OverEnd*m.OverEnd/2);double dV=(Mr-Ml)/L;vo=wo*Math.Max(m.OverStart,m.OverEnd);
  var xs=new double[n+1];var vs=new double[n+1];var ms=new double[n+1];
  for(int k=0;k<=n;k++){double x=L*k/n,V=Ra+dV,M=Ra*x+Ml+dV*x;/* end moments vary linearly from Ml at x = 0 to Mr at x = L */foreach(var s in m.Segs){double a=m.X0(s),b=a+s.Length;if(x<=a)continue;double len=Math.Min(x,b)-a;V-=w(s)*len;M-=w(s)*len*(x-a-len/2);}xs[k]=x;vs[k]=V;ms[k]=M;}
  return new[]{xs,vs,ms};}
 internal static StairMoments Moments(StairMember m,bool factored){double cP,cS,cE;string basis;Coefficients(m,out cP,out cS,out cE,out basis);double vo;var d1=Statics(m,factored,cS,cE,1,out vo);
  Func<StairSegment,double> w=s=>factored?1.2*s.Wd+1.6*s.Wl:s.Wd+s.Wl;double L=m.Length,wavg=m.Segs.Sum(q=>w(q)*q.Length)/L,target=cP*wavg*L*L;
  var r=new StairMoments{X=d1[0],V=d1[1],M=d1[2],Wavg=wavg,CPos=cP,CNegStart=cS,CNegEnd=cE,Basis=basis};int n=d1[0].Length;r.Pos=new double[n];for(int k=0;k<n;k++)r.Pos[k]=Math.Max(0,d1[2][k]);
  double vmax=Math.Max(d1[1].Select(Math.Abs).Max(),vo);
  /* sagging with a landing overhang: the overhang relief from its dead load only (0.9D), the span fully loaded */
  bool over=m.OverStart>0||m.OverEnd>0;if(over){double vr;var dr=Statics(m,factored,cS,cE,1,out vr,true);for(int k=0;k<n;k++)r.Pos[k]=Math.Max(r.Pos[k],dr[2][k]);vmax=Math.Max(vmax,dr[1].Select(Math.Abs).Max());}
  if((cS>0||cE>0)&&r.Pos.Max()<target){double lo=0,hi=1;double[][] dl=null;
   for(int it=0;it<50;it++){double mid=(lo+hi)/2;double v2;var dm=Statics(m,factored,cS,cE,mid,out v2,over);if(dm[2].Max()>=target){lo=mid;dl=dm;}else hi=mid;}
   if(dl==null){double v3;dl=Statics(m,factored,cS,cE,0,out v3,over);}for(int k=0;k<n;k++)r.Pos[k]=Math.Max(r.Pos[k],dl[2][k]);vmax=Math.Max(vmax,dl[1].Select(Math.Abs).Max());
   double pm=r.Pos.Max();if(pm>0&&pm<target)for(int k=0;k<n;k++)r.Pos[k]*=target/pm;}
  r.PosMax=r.Pos.Max();r.NegStart=Math.Max(0,-d1[2][0]);r.NegEnd=Math.Max(0,-d1[2][n-1]);r.Vmax=vmax;r.VStart=Math.Abs(d1[1][0]);r.VEnd=Math.Abs(d1[1][n-1]);if(m.OverStart>0)r.VStart=Math.Max(r.VStart,vo);if(m.OverEnd>0)r.VEnd=Math.Max(r.VEnd,vo);
  /* shear by 406.5.4: 1.15 wu ln / 2 at the face of the first interior support (the continuous end of an end span), wu ln / 2 at the others */
  string sup=m.Support??"";if(sup.StartsWith("One")){if(m.ContStart){r.VStart=Math.Max(r.VStart,1.15*wavg*L/2);r.VEnd=Math.Max(r.VEnd,wavg*L/2);}else{r.VEnd=Math.Max(r.VEnd,1.15*wavg*L/2);r.VStart=Math.Max(r.VStart,wavg*L/2);}r.Basis+="; Vu >= 1.15 wL/2 at the continuous end, wL/2 at the other (406.5.4)";}
  else if(sup.StartsWith("Both")){r.VStart=Math.Max(r.VStart,wavg*L/2);r.VEnd=Math.Max(r.VEnd,wavg*L/2);r.Basis+="; Vu >= wL/2 at each support (406.5.4)";}
  r.Vmax=Math.Max(r.Vmax,Math.Max(r.VStart,r.VEnd));return r;}
 /* the diagram (x, V, M) and the design moments: mpos from the sagging envelope, mneg the larger end moment */
 internal static double[][] Analyse(StairMember m,bool factored,out double mpos,out double mneg,out double vmax){var a=Moments(m,factored);mpos=a.PosMax;mneg=Math.Max(a.NegStart,a.NegEnd);vmax=a.Vmax;return new[]{a.X,a.V,a.M};}
 /* the steel of a slab strip b wide and h thick for Mu (kN·m) */
 internal static double AsRequired(double Mu,double b,double d,double fc,double fy,out double rho){double Rn=Mu*1e6/(0.9*b*d*d);double q=1-2*Rn/(0.85*fc);if(q<0){rho=double.NaN;return double.NaN;}rho=0.85*fc/fy*(1-Math.Sqrt(q));return rho*b*d;}
 internal static double PhiMn(double As,double b,double d,double fc,double fy){double a=As*fy/(0.85*fc*b);double c=a/Beta1(fc);double et=0.003*(d-c)/Math.Max(c,1e-9);double phi=et>=0.005?0.9:et<=fy/200000?0.65:0.65+0.25*(et-fy/200000)/(0.005-fy/200000);return phi*As*fy*(d-a/2)/1e6;}
 /* 90° standard hook (NSCP 425.4.3.1): ldh = 0.24 fy / (λ √f'c) db, at least 8 db and 150 mm; straight bars (425.4.2.3, db <= 19 mm):
    ld = fy / (2.1 λ √f'c) db (2.1 -> 1.7 above 19 mm), at least 300 mm; rounded up to 25 mm */
 internal static double HookLength(StairInput i){double v=Math.Max(Math.Max(0.24*i.Fy/Math.Sqrt(i.Fc)*i.MainDia,8*i.MainDia),150);return Math.Ceiling(v/25)*25;}
 internal static double DevLength(StairInput i){double v=Math.Max(i.Fy/((i.MainDia<=19?2.1:1.7)*Math.Sqrt(i.Fc))*i.MainDia,300);return Math.Ceiling(v/25)*25;}
 static double Spacing(double As,double dia,double h){double s=Ab(dia)*1000/Math.Max(As,1);s=Math.Min(s,Math.Min(3*h,450));return Math.Max(75,Math.Floor(s/25)*25);}
 static double MinSteel(StairInput i,double b,double h){return RhoMin(i)*b*h;}
 /* shrinkage and temperature steel, NSCP 2015 Table 424.4.3.2: 0.0020 for fy < 420, 0.0018 x 420 / fy >= 0.0014 */
 internal static double RhoMin(StairInput i){return i.Fy<420?0.0020:Math.Max(0.0014,0.0018*420/i.Fy);}
 static string RhoMinText(StairInput i){return i.Fy<420?"0.0020":"0.0018 × 420 / fy = "+F(RhoMin(i),"0.00000");}
 /* the railing (kN/m along the slope) as a dead load per plan metre of the flight, spread over the flight width (kPa) */
 internal static double RailPlan(StairInput i){return Math.Max(0,i.Rail)/Math.Cos(i.Theta);}
 internal static double RailKpa(StairInput i,double widthMm){return widthMm>0?RailPlan(i)/(widthMm/1000):0;}
 public static StairResult Design(StairInput i){Validate(i);var r=new StairResult{In=i};double wd,wl,wdL,wlL;Loads(i,out wd,out wl,out wdL,out wlL);r.Wd=wd;r.Wl=wl;r.WdLanding=wdL;r.WlLanding=wlL;
  Geometry(i,r);
  if(i.Cantilever)DesignCantilever(i,r);else if(i.Transverse)DesignTransverse(i,r,false);else if(i.Stringer)DesignTransverse(i,r,true);else if(i.Spiral)DesignSpiral(i,r);else DesignAlong(i,r);
  return r;}
 static void Geometry(StairInput i,StairResult r){double R=i.Riser,T=i.Tread;r.Checks.Add(new StairCheck{Name="Riser height",Clause="Geometry (PD 1096 / RA 9514)",Member="All flights",Demand=R,Capacity=i.MaxRiser,Unit="mm"});
  r.Checks.Add(new StairCheck{Name="Tread (going) - minimum",Clause="Geometry (PD 1096 / RA 9514)",Member="All flights",Demand=i.MinTread,Capacity=T,Unit="mm",Detail="tread "+F(T,"0")+" >= "+F(i.MinTread,"0")});
  r.Checks.Add(new StairCheck{Name="Comfort 2R + T - lower limit",Clause="Blondel rule",Member="All flights",Demand=i.Min2RT,Capacity=2*R+T,Unit="mm",Detail="2R + T = "+F(2*R+T,"0")});
  r.Checks.Add(new StairCheck{Name="Comfort 2R + T - upper limit",Clause="Blondel rule",Member="All flights",Demand=2*R+T,Capacity=i.Max2RT,Unit="mm"});
  bool along=!(i.Cantilever||i.Transverse||i.Stringer||i.Spiral);int fl=along?i.Flights:1;
  for(int k=1;k<=fl;k++)r.Checks.Add(new StairCheck{Name="Stair width - minimum",Clause="Geometry (RA 9514 exits)",Member=fl==1?"All flights":"Flight "+k,Demand=i.MinWidth,Capacity=i.W(k),Unit="mm",Detail="width "+F(i.W(k),"0")});
  /* a landing is at least as deep (in the direction of travel) as the flights it serves */
  if(along&&fl==2){double need=Math.Max(i.W(1),i.W(2));r.Checks.Add(new StairCheck{Name="Half landing depth - at least the flight width",Clause="Geometry (PD 1096 / RA 9514)",Member="Half landing",Demand=need,Capacity=i.MidLanding,Unit="mm",Detail="depth "+F(i.MidLanding,"0")+", widest flight "+F(need,"0")});}
  if(i.Flights>=2&&!i.Spiral){/* headroom under the upper flight of a dog-leg / open-well stair: the floor-to-floor rise less the flight above */double storey=(i.N1+i.N2+(i.Flights>2?i.N3:0))*R,clear=storey-i.Waist/Math.Cos(i.Theta);r.Checks.Add(new StairCheck{Name="Headroom under the flight above",Clause="Geometry",Member="Flight 1 under the next storey",Demand=i.Headroom,Capacity=clear,Unit="mm",Detail="storey rise "+F(storey,"0")+" less the waist on the slope"});}}
 static List<StairSegment> FlightSegs(StairInput i,int risers,double before,double after,double wd,double wl,double wdL,double wlL){var list=new List<StairSegment>();double going=(risers-1)*i.Tread/1000;
  if(before>0)list.Add(new StairSegment{Name="Landing",Length=i.LandingSpan(before)/1000,Wd=wdL,Wl=wlL});list.Add(new StairSegment{Name="Flight ("+risers+" risers)",Length=going,Wd=wd,Wl=wl,Flight=true});if(after>0)list.Add(new StairSegment{Name="Landing",Length=i.LandingSpan(after)/1000,Wd=wdL,Wl=wlL});return list;}
 /* a member along the flight with the landing beams where they are */
 static StairMember Along(StairInput i,string name,int risers,double before,double after,double wd,double wl,double wdL,double wlL,double width){var m=new StairMember{Name=name,Width=width,Support=i.Support,Integral=i.OnBeams||i.Slabless,Segs=FlightSegs(i,risers,before,after,wd+RailKpa(i,width),wl,wdL,wlL)};
  if(before>0)m.OverStart=i.LandingOver(before)/1000;if(after>0)m.OverEnd=i.LandingOver(after)/1000;m.OverWd=wdL;m.OverWl=wlL;return m;}
 /* waist-slab and slabless stairs spanning along the flight */
 static void DesignAlong(StairInput i,StairResult r){double wd=r.Wd,wl=r.Wl,wdL=r.WdLanding,wlL=r.WlLanding;bool spans=i.Landing.StartsWith("Landing spans");
  if(i.Slabless){double R=i.Riser/1000,T=i.Tread/1000,t=i.Waist/1000;wd=i.Gamma*t*(R+T)/T+i.Finish*(R+T)/T;r.Wd=wd;r.Notes.Add("Slabless stair: the folded plate (riser and tread plates "+F(i.Waist,"0")+" mm thick) spans along the flight; the effective depth is the plate thickness less the cover; bars follow the profile with closed links at the inner corners.");}
  var members=new List<StairMember>();
  if(i.Flights==1)members.Add(Along(i,"Flight 1",i.N1,i.BottomLanding,i.TopLanding,wd,wl,wdL,wlL,i.W(1)));
  else if(i.Flights==2){members.Add(Along(i,"Flight 1 with the half landing",i.N1,i.BottomLanding,spans?i.MidLanding:0,wd,wl,wdL,wlL,i.W(1)));members.Add(Along(i,"Flight 2 with the half landing",i.N2,spans?i.MidLanding:0,i.TopLanding,wd,wl,wdL,wlL,i.W(2)));
   if(!spans){double wdr=wd+RailKpa(i,i.W(1));members.Add(new StairMember{Name="Half landing (on its beams / walls)",Support=i.Support,Integral=i.OnBeams,Width=i.MidLanding,Segs=new List<StairSegment>{new StairSegment{Name="Landing",Length=(i.W(1)+i.W(2)+i.Gap)/1000,Wd=wdL+wdr*(i.N1-1)*i.Tread/2000/(i.MidLanding/1000),Wl=wlL+wl*(i.N1-1)*i.Tread/2000/(i.MidLanding/1000)}}});r.Notes.Add("The half landing spans across between its own beams or walls and carries the reaction of the flights (half the flight load, spread over the landing depth and added to its design load).");}}
  else{members.Add(Along(i,"Flight 1 with landing 1",i.N1,i.BottomLanding,i.W(2),wd,wl,wdL,wlL,i.W(1)));members.Add(Along(i,"Flight 2 between the landings",i.N2,i.W(1)*0.5,i.W(3)*0.5,wd,wl,wdL,wlL,i.W(2)));members.Add(Along(i,"Flight 3 with landing 2",i.N3,i.W(2),i.TopLanding,wd,wl,wdL,wlL,i.W(3)));
   r.Notes.Add("Open-well stair: each flight spans along its line with the landing it meets (half of the landing width where two flights share it, the middle flight between the two landings).");}
  if(!i.Slabless&&!i.OnBeams)r.Notes.Add("Supports: walls "+F(i.WallT,"0")+" mm thick (CHB / concrete) under the slab"+(i.LandingBeamAt>0?"; each landing wall "+F(i.LandingBeamAt,"0")+" mm from the flight, the landing beyond it an overhang (top bars)":" at the landing ends")+". The slab bears at least 100 mm on each wall; spans are measured to the wall lines.");
  if(!i.Slabless&&i.OnBeams)r.Notes.Add("Supports: beams "+F(i.BeamB,"0")+" x "+F(i.BeamH,"0")+" mm"+(i.LandingBeamAt>0?"; each landing beam "+F(i.LandingBeamAt,"0")+" mm from the flight - the landing beyond it is an overhang that hogs the end over the beam (top bars)":" at the landing ends")+". Spans are measured to the beam lines.");
  if(i.Rail>0)r.Notes.Add("Railing "+F(i.Rail,"0.00")+" kN/m along the slope ("+F(RailPlan(i),"0.00")+" kN/m on plan) is a dead load on each flight, spread over the flight width (1.2D).");
  if(!i.Slabless&&i.EndsChosen){var flights=members.Where(q=>q.Name.StartsWith("Flight")).ToList();if(flights.Count>0){foreach(var q in flights)SetEnds(i,q,q==flights[0],q==flights[flights.Count-1]);EndNotes(i,r);}}
  /* the supports are designed first (the stem wall thickness sets the face of the support), their calculation is reported after the flights */
  var sup=new StairResult{In=i};if(!i.Slabless)DesignSupports(i,sup,members);r.Ground=sup.Ground;r.SupBeam=sup.SupBeam;
  SetFaces(i,r,members);
  foreach(var m in members){if(m.OnFill)DesignOnFill(i,r,m);else DesignStrip(i,r,m);}
  r.Calc.AddRange(sup.Calc);r.Checks.AddRange(sup.Checks);r.Steel.AddRange(sup.Steel);r.Notes.AddRange(sup.Notes);}
 /* the faces of the supports at the ends of each member, measured along the slab (owner, 6 December 2026: "tama ba yung L/4 sa taas?" - L/4 is taken
    from the support face over the clear span): a landing end on its beam / wall at the landing edge (the full width inside) or at LandingBeamAt (half
    the width); the bottom of the first flight on a stem wall (its thickness) or with the first step on the beam (the beam width), both under the
    sloping flight; a beam / wall / floor beside the flight end and a thickened slab under the first riser have their face at the flight end */
 static void SetFaces(StairInput i,StairResult r,List<StairMember> members){double wDef=i.OnBeams?i.BeamB:i.WallT,cos=Math.Max(0.2,Math.Cos(i.Theta));var flights=members.Where(q=>q.Segs.Any(g=>g.Flight)).ToList();
  foreach(var m in flights){bool first=m==flights[0];var s0=m.Segs[0];var s1=m.Segs[m.Segs.Count-1];
   if(!s0.Flight)m.Face0=m.OverStart>0?wDef/2:wDef;
   else if(first&&i.EndsChosen){char k=i.End(false);if(k=='L')m.OnFill=true;else if(k=='F')m.Face0=(r.Ground!=null&&r.Ground.WallT>0?r.Ground.WallT:200)/cos;else if((k=='B'||k=='S')&&i.FirstStepOn)m.Face0=i.BeamB/cos;}
   if(!s1.Flight)m.Face1=m.OverEnd>0?wDef/2:wDef;}}
 /* a stair on fill (DPWH detail "stair on fill"): the flight and its landing are a slab on compacted fill - no span, so the bars are the shrinkage and
    temperature steel (424.4.3.2) one layer at the middle, the steps with their chair and nosing bars, and the first riser turned down into the ground
    as an edge 300 mm below the natural grade so the fill under the steps is not undermined */
 static void DesignOnFill(StairInput i,StairResult r,StairMember m){r.Members.Add(m);int nX=11;var x=new double[nX];var z=new double[nX];for(int k=0;k<nX;k++)x[k]=m.Length*k/(nX-1);r.Diagrams[m]=new[]{x,z,z,z};
  double h=i.Waist,As=Math.Max(0.0018*1000*h,0.0018*1000*100);double sp=Math.Min(Math.Floor(Ab(i.MainDia)*1000/As/25)*25,Math.Min(5*h,450));double spd=Math.Min(Math.Floor(Ab(i.DistDia)*1000/As/25)*25,Math.Min(5*h,450));
  double q=r.Wd+r.Wl;
  r.Calc.Add(new[]{m.Name,"Slab on fill","the flight rests on compacted fill along its length (no span); h = "+F(h,"0")+" mm ≥ 100 mm","-"});
  r.Calc.Add(new[]{m.Name,"Bars along the flight (shrinkage and temperature, 424.4.3.2)","As = 0.0018 b h = 0.0018 × 1000 × "+F(h,"0")+" = "+F(As,"0")+" mm²/m; s ≤ 5h and 450 mm","Ø"+F(i.MainDia,"0")+" @ "+F(sp,"0")+" mm"});
  r.Calc.Add(new[]{m.Name,"Bars across","As = "+F(As,"0")+" mm²/m","Ø"+F(i.DistDia,"0")+" @ "+F(spd,"0")+" mm"});
  r.Calc.Add(new[]{m.Name,"Bearing on the fill","q = wD + wL = "+F(r.Wd,"0.00")+" + "+F(r.Wl,"0.00")+" (service, on plan)",F(q,"0.00")+" kPa"});
  r.Checks.Add(new StairCheck{Name="Stair on fill - thickness",Clause="DPWH detail",Member=m.Name,Demand=100,Capacity=h,Unit="mm"});
  if(i.Qa>0)r.Checks.Add(new StairCheck{Name="Stair on fill - bearing",Clause="413.3.1.1",Member=m.Name,Demand=q,Capacity=i.Qa,Unit="kPa",Detail="on well-compacted fill"});
  r.Steel.Add(new[]{m.Name,"Main bars along the flight (one layer at the middle)","Ø"+F(i.MainDia,"0")+" @ "+F(sp,"0")+" mm"});
  r.Steel.Add(new[]{m.Name,"Distribution bars","Ø"+F(i.DistDia,"0")+" @ "+F(spd,"0")+" mm"});
  r.Steel.Add(new[]{m.Name,"Downturned edge at the first riser","300 mm below the natural grade; the chair bars of the first step run down into it with a 90° hook"});
  r.Notes.Add("Stair on fill: the steps are cast on well-compacted fill over a 100 mm gravel bed; the first riser is turned down 300 mm below the natural grade. The fill under the steps must be compacted in layers - the slab does not span.");} /* the continuity of a flight from the support of each end: a floor slab continuing over its beam is a continuous end; a beam or a grade beam
    is integral with the slab (wL²/24 at a discontinuous end, 406.5.2); a wall is an unrestrained end. Ends between flights (landings) stay on
    the Supports choice. */
 static void SetEnds(StairInput i,StairMember m,bool bottom,bool top){char k0=bottom?i.End(false):i.OnBeams?'B':'W',k1=top?i.End(true):i.OnBeams?'B':'W';bool c0=k0=='S',c1=k1=='S';
  m.Support=c0&&c1?"Both ends continuous":c0||c1?"One end continuous":"Simply supported";m.ContStart=c0&&!c1;char disc=c0?k1:k0;m.Integral=c0&&c1||disc=='B'||disc=='G';/* a wall on a wall footing ('F') is a wall end */
  m.Name+=" ("+(bottom?"bottom on the "+StairInput.EndName(k0):"")+(bottom&&top?", ":"")+(top?"top on the "+StairInput.EndName(k1):"")+")";if(!bottom&&!top)m.Name=m.Name.Replace(" ()","");}
 /* the supports of the flights (owner, 2 December 2026): the support beam carrying the largest flight reaction across its span, and a ground end on a
    thickened slab on grade or on a wall on a wall footing - each designed and drawn with its bars. Reactions per metre width from the flight strips. */
 static void DesignSupports(StairInput i,StairResult r,List<StairMember> members){var flights=members.Where(q=>q.Segs.Any(g=>g.Flight)).ToList();if(flights.Count==0)return;
  var first=flights[0];var last=flights[flights.Count-1];var moF0=Moments(first,true);var moS0=Moments(first,false);var moF1=Moments(last,true);
  char kb=i.EndsChosen?i.End(false):i.OnBeams?'B':'W',kt=i.EndsChosen?i.End(true):i.OnBeams?'B':'W';
  /* the support beam: the largest factored reaction among the ends on beams (landings on beams count when Supports = Beams) */
  double ru=0,width=0;string where="";
  Action<double,double,string> take=(v,w,at)=>{if(v>ru){ru=v;width=w;where=at;}};
  if(kb=='B'||kb=='S')take(moF0.VStart,first.Width,"bottom end of "+first.Name.Split('(')[0].Trim().ToLowerInvariant());
  if(kt=='B'||kt=='S')take(moF1.VEnd,last.Width,"top end of "+last.Name.Split('(')[0].Trim().ToLowerInvariant());
  if(i.OnBeams)foreach(var m in members){var mo=Moments(m,true);bool f0=m==first,f1=m==last;double w=m.Width>0?m.Width:i.Width;
    if(!f0)take(mo.VStart,i.Flights>1?i.W(1)+i.W(2)+i.Gap:w,"landing beam ("+m.Name.Split('(')[0].Trim().ToLowerInvariant()+")");if(!f1)take(mo.VEnd,i.Flights>1?i.W(1)+i.W(2)+i.Gap:w,"landing beam ("+m.Name.Split('(')[0].Trim().ToLowerInvariant()+")");}
  if(ru>0)SupportBeamAcross(i,r,ru,width,where);
  /* the ground end */
  if(kb=='G'||kb=='F')GroundEnd(i,r,kb,moS0.VStart,moF0.VStart,first.Width);else if(kb=='L')r.Ground=new StairGround{Kind='L',B=150,H=300,Depth=300};}
 /* a support beam across the stair: simply supported span (or the given span), the flight reaction as a uniform load, its own weight; top bars for
    the restraint at its supports (wL²/24, 406.5.2) and closed stirrups (the slab twists it: compatibility torsion, 422.7.3.2) */
 static void SupportBeamAcross(StairInput i,StairResult r,double ruKnm,double widthMm,string where){var sb=new StairSupportBeam{Name="Support beam",B=i.BeamB,H=i.BeamH,Dia=i.StringerDia,Stirrup=i.StirrupDia};double rho;
  sb.L=(i.SupportSpan>0?i.SupportSpan:widthMm+i.BeamB)/1000;double self=1.2*i.Gamma*i.BeamB*i.BeamH/1e6;sb.Wu=ruKnm+self;sb.Mu=sb.Wu*sb.L*sb.L/8;sb.Mneg=sb.Wu*sb.L*sb.L/24;sb.Vu=sb.Wu*sb.L/2;
  double d=i.BeamH-40-i.StirrupDia-i.StringerDia/2,amin=Math.Max(0.25*Math.Sqrt(i.Fc)/i.Fy,1.4/i.Fy)*i.BeamB*d;
  double As=AsRequired(sb.Mu,i.BeamB,d,i.Fc,i.Fy,out rho),At=AsRequired(sb.Mneg,i.BeamB,d,i.Fc,i.Fy,out rho);
  sb.Bot=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(As)?1e9:As,amin)/Ab(i.StringerDia)));sb.Top=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(At)?1e9:At,amin)/Ab(i.StringerDia)));
  double Vc=0.17*Math.Sqrt(i.Fc)*i.BeamB*d/1000,Vs=Math.Max(0,sb.Vu/0.75-Vc),Av=2*Ab(i.StirrupDia);double s0=Vs<=0?Math.Min(d/2,600):Math.Min(Av*i.Fyt*d/(Vs*1000),Math.Min(d/2,600));
  s0=Math.Min(s0,Av*i.Fyt/Math.Max(0.062*Math.Sqrt(i.Fc)*i.BeamB,0.35*i.BeamB));sb.Spacing=Math.Max(75,Math.Floor(s0/25)*25);r.SupBeam=sb;string n=sb.Name;
  r.Calc.Add(new[]{n,"Load","wu = flight reaction ("+where+") "+F(ruKnm,"0.00")+" + 1.2 γc b h = "+F(ruKnm,"0.00")+" + 1.2 × "+F(i.Gamma,"0.0")+" × "+F(i.BeamB/1000,"0.000")+" × "+F(i.BeamH/1000,"0.000"),F(sb.Wu,"0.00")+" kN/m"});
  r.Calc.Add(new[]{n,"Span and moments","L = "+(i.SupportSpan>0?"given span":"stair width "+F(widthMm,"0")+" + b")+" = "+F(sb.L,"0.000")+" m; Mu+ = wu L² / 8, Mu- = wu L² / 24 at the supports (integral), Vu = wu L / 2","Mu+ = "+F(sb.Mu,"0.00")+", Mu- = "+F(sb.Mneg,"0.00")+" kN·m, Vu = "+F(sb.Vu,"0.00")+" kN"});
  double capB=PhiMn(sb.Bot*Ab(i.StringerDia),i.BeamB,d,i.Fc,i.Fy),capT=PhiMn(sb.Top*Ab(i.StringerDia),i.BeamB,d,i.Fc,i.Fy),capV=0.75*(Vc+Av*i.Fyt*d/sb.Spacing/1000);
  r.Calc.Add(new[]{n,"Bottom bars","As = "+(double.IsNaN(As)?"(section too small)":F(As,"0"))+" mm², As,min = "+F(amin,"0")+" mm² (409.6.1.2), d = "+F(d,"0")+" mm",sb.Bot+" - Ø"+F(i.StringerDia,"0")+", φMn = "+F(capB,"0.00")+" kN·m"});
  r.Calc.Add(new[]{n,"Top bars","As = "+(double.IsNaN(At)?"(section too small)":F(At,"0"))+" mm², at least As,min",sb.Top+" - Ø"+F(i.StringerDia,"0")+", φMn = "+F(capT,"0.00")+" kN·m"});
  r.Calc.Add(new[]{n,"Closed stirrups","Vc = 0.17 √f'c b d = "+F(Vc,"0.0")+" kN; Vs = Vu / φ - Vc = "+F(Vs,"0.0")+" kN; s ≤ Av fyt d / Vs, d / 2, Av fyt / (0.062 √f'c b) (409.6.3.3)","Ø"+F(i.StirrupDia,"0")+" @ "+F(sb.Spacing,"0")+" mm, φVn = "+F(capV,"0.0")+" kN"});
  r.Checks.Add(new StairCheck{Name="Support beam flexure",Clause="409.5 / 422.2",Member=n,Demand=sb.Mu,Capacity=capB,Unit="kN·m",Detail=F(i.BeamB,"0")+" x "+F(i.BeamH,"0")+", L = "+F(sb.L,"0.00")+" m, "+sb.Bot+" - Ø"+F(i.StringerDia,"0")+" bottom"});
  r.Checks.Add(new StairCheck{Name="Support beam flexure - supports (top bars)",Clause="409.5 / 422.2",Member=n,Demand=sb.Mneg,Capacity=capT,Unit="kN·m",Detail=sb.Top+" - Ø"+F(i.StringerDia,"0")+" top"});
  r.Checks.Add(new StairCheck{Name="Support beam shear",Clause="422.5",Member=n,Demand=sb.Vu,Capacity=capV,Unit="kN",Detail="Ø"+F(i.StirrupDia,"0")+" closed stirrups @ "+F(sb.Spacing,"0")});
  r.Steel.Add(new[]{n,"Bottom bars (full length, into the columns / walls)",sb.Bot+" - Ø"+F(i.StringerDia,"0")});r.Steel.Add(new[]{n,"Top bars (full length, hooked at the ends)",sb.Top+" - Ø"+F(i.StringerDia,"0")});
  r.Steel.Add(new[]{n,"Closed stirrups, 135° hooks (the stair slab is cast with the beam and twists it)","Ø"+F(i.StirrupDia,"0")+" @ "+F(sb.Spacing,"0")+" mm"});
  r.Notes.Add("Support beam "+F(i.BeamB,"0")+" x "+F(i.BeamH,"0")+" mm designed for the largest flight reaction ("+where+") over L = "+F(sb.L,"0.00")+" m"+(i.SupportSpan>0?"":" (the stair width plus the beam width; enter the span when the beam runs further)")+". The stair bars pass inside its stirrups: bottom bars at least 150 mm past the beam face, top bars hooked down into the beam with ldh = "+F(HookLength(i),"0")+" mm.");}
 /* the ground end of the lowest flight: a thickened slab on grade (the ground slab thickened into a key under the first riser, cast with the flight)
    or an RC stem wall on a wall footing (NSCP 2015 Chapter 413 footings, 411 walls). Per metre along the support (across the stair). Sizes and bars are
    chosen by the design (owner, 6 December 2026: "gusto ko automatic mo silang ibibigay based sa calculation"): the bar size is the smallest of 10 / 12 /
    16 / 20 mm whose spacing stays at 150 mm or more, the stem wall the thinnest from 200 mm (25 mm steps) that carries the flight; a typed bar size /
    wall thickness (not 0) is kept. The depth below the grade stays an input (the bearing layer of the geotechnical report). */
 internal static readonly double[] GroundBars={10,12,16,20};
 static void GroundEnd(StairInput i,StairResult r,char kind,double rs,double ru,double flightWidth){var gr=new StairGround{Kind=kind,Rs=rs,Ru=ru,Depth=i.FootDepth};double rho;double qa=i.Qa,gc=i.Gamma,gs=i.GammaSoil;
  string n=kind=='F'?"Wall footing":"Thickened slab";bool autoBar=!(i.FootBar>0),autoT=!(i.FootWallT>0);
  r.Calc.Add(new[]{n,"Reaction of the flight","service Rs and factored Ru at the bottom end, per metre of stair width","Rs = "+F(rs,"0.00")+" kN/m, Ru = "+F(ru,"0.00")+" kN/m"});
  if(qa<=0){r.Notes.Add("Enter the allowable soil pressure (geotechnical report) to design the "+n.ToLowerInvariant()+".");return;}
  double ldh=HookLength(i);
  if(kind=='G'){/* the key: bottom width from the bearing, depth from the one-way shear of its projection and the hook of the flight top bars B
     (they drop into the key with a 90° hook: h >= ldh + 75 cover + 3 db, owner, 6 December 2026: "tama ba yung reinforcement anchoring mo") */
   double hMin=Math.Max(Math.Max(200,Math.Ceiling((i.Waist+75)/25)*25),Math.Ceiling((ldh+75+3*i.MainDia)/25)*25);
   double db=0,h=0,B=0,sp=0,dd=0,qu2=0,Mu=0,As=0,Amin=0;
   foreach(var cand in autoBar?GroundBars:new[]{i.FootBar}){db=cand;h=hMin;B=0;for(int it=0;it<40;it++){double qe=qa-gc*h/1000;B=Math.Max(450,Math.Ceiling(rs/Math.Max(qe,1)*1000/50)*50);double qu=ru/(B/1000),c=B/2000,d=h-75-db/2;
      double Vu=qu*Math.Max(0,c-d/1000),phiVc=0.75*0.17*Math.Sqrt(i.Fc)*1000*d/1000;if(Vu<=phiVc)break;h+=25;}
    dd=h-75-db/2;qu2=ru/(B/1000);double cc=B/2000;Mu=qu2*cc*cc/2;As=AsRequired(Mu,1000,dd,i.Fc,i.Fy,out rho);Amin=0.0018*1000*h;sp=Spacing(Math.Max(double.IsNaN(As)?1e9:As,Amin),db,h);if(sp>=150)break;}
   gr.B=B;gr.H=h;gr.Spacing=sp;gr.Dia=db;gr.LongDia=db;gr.Qe=qa-gc*h/1000;gr.LongN=Math.Max(3,(int)Math.Ceiling(0.0018*B*h/Ab(db)));
   r.Calc.Add(new[]{n,"Width of the key (bearing)","B = Rs / (qa - γc h) = "+F(rs,"0.00")+" / ("+F(qa,"0")+" - "+F(gc,"0.0")+" × "+F(h/1000,"0.000")+"), at least 450 mm, 50 mm steps",F(B,"0")+" mm"});
   r.Calc.Add(new[]{n,"Depth of the key","h ≥ ldh + 75 + 3 db = "+F(ldh,"0")+" + 75 + "+F(3*i.MainDia,"0")+" (90° hook of the top bars B), ≥ waist + 75; qu = Ru / B = "+F(qu2,"0.0")+" kPa, Vu = qu (B/2 - d) ≤ φVc = 0.75 × 0.17 √f'c b d (422.5.5.1), d = "+F(dd,"0")+" mm","h = "+F(h,"0")+" mm"});
   r.Calc.Add(new[]{n,"Bars across the key","Mu = qu (B/2)² / 2 = "+F(Mu,"0.00")+" kN·m/m; As = "+(double.IsNaN(As)?"-":F(As,"0"))+" mm²/m, As,min = 0.0018 b h = "+F(Amin,"0")+" mm²/m; "+(autoBar?"bar size chosen: the smallest with s ≥ 150 mm":"bar size as typed"),"Ø"+F(db,"0")+" @ "+F(sp,"0")+" mm"});
   r.Checks.Add(new StairCheck{Name="Thickened slab - soil bearing",Clause="413.3.1.1",Member=n,Demand=rs/(B/1000)+gc*h/1000,Capacity=qa,Unit="kPa",Detail="B = "+F(B,"0")+" mm, h = "+F(h,"0")+" mm"});
   r.Checks.Add(new StairCheck{Name="Thickened slab - flexure",Clause="413.2.7 / 422.2",Member=n,Demand=Mu,Capacity=PhiMn(Ab(db)*1000/sp,1000,dd,i.Fc,i.Fy),Unit="kN·m/m",Detail="Ø"+F(db,"0")+" @ "+F(sp,"0")});
   r.Checks.Add(new StairCheck{Name="Thickened slab - hook of the top bars",Clause="425.4.3",Member=n,Demand=ldh,Capacity=h-75-3*i.MainDia,Unit="mm",Detail="B drops into the key with a 90° hook (12 db tail) along its bottom bars"});
   r.Steel.Add(new[]{n,"Bars across the key, bent to its sides and bottom","Ø"+F(db,"0")+" @ "+F(sp,"0")+" mm"});r.Steel.Add(new[]{n,"Longitudinal bars at the bottom of the key",gr.LongN+" - Ø"+F(db,"0")});
   r.Steel.Add(new[]{n,"Flight bars into the key","A (bottom) bent down to the key bottom and on 250 mm; B (top) down into the key with a 90° hook, ldh = "+F(ldh,"0")+" mm, 12 db tail"});
   r.Notes.Add("Bottom end on a thickened slab on grade: the ground slab thickened into a key "+F(B,"0")+" mm wide at the bottom and "+F(h,"0")+" mm deep, sides 1:1, under the first riser, cast with the flight and the ground slab, on 100 mm well-compacted gravel fill. Soil allowable pressure qa = "+F(qa,"0")+" kPa (from the geotechnical report).");}
  else{/* RC stem wall from the footing up to the slab end, on a wall footing at FootDepth below the grade */
   double db=0,t=0,hf=0,B=0,hw=0,qu=0,dd=0,cc=0,Mu=0,As=0,Amin=0,sp=0,WwS=0,Pu=0,phiPn=0,sv=0,sh=0;bool two=false;const double k=0.8;
   foreach(var cand in autoBar?GroundBars:new[]{i.FootBar}){db=cand;
    for(t=autoT?200:i.FootWallT;;t+=25){hf=250;for(int it=0;it<60;it++){hw=Math.Max(0,i.FootDepth-hf);double Ww=gc*t/1000*hw/1000;double qe=qa-gc*hf/1000-gs*hw/1000;B=Math.Max(600,Math.Ceiling((rs+Ww)/Math.Max(qe,1)*1000/50)*50);B=Math.Max(B,t+200);
       qu=(ru+1.2*Ww)/(B/1000);double c=(B-t)/2000,d=hf-75-db/2,Vu=qu*Math.Max(0,c-d/1000),phiVc=0.75*0.17*Math.Sqrt(i.Fc)*1000*d/1000;if(Vu<=phiVc&&hf>=250)break;hf+=25;}
     WwS=gc*t/1000*hw/1000;Pu=ru+1.2*WwS;phiPn=0.65*0.55*i.Fc*1000*t*(1-Math.Pow(k*hw/(32*t),2))/1000;if(!autoT||phiPn>=Pu||t>=600)break;}
    dd=hf-75-db/2;cc=(B-t)/2000;Mu=qu*cc*cc/2;As=AsRequired(Mu,1000,dd,i.Fc,i.Fy,out rho);Amin=0.0018*1000*hf;sp=Spacing(Math.Max(double.IsNaN(As)?1e9:As,Amin),db,hf);
    two=t>250;double Av=0.0012*1000*t,Ah=0.0020*1000*t;sv=Math.Min(Math.Min(3*t,450),Math.Floor(Ab(db)*1000*(two?2:1)/Av/25)*25);sh=Math.Min(Math.Min(3*t,450),Math.Floor(Ab(10)*1000*(two?2:1)/Ah/25)*25);
    if(sp>=150&&sv>=150)break;}
   gr.B=B;gr.H=hf;gr.Spacing=sp;gr.Dia=db;gr.LongDia=db;gr.WallT=t;gr.WallH=hw;gr.WallV=sv;gr.WallHz=sh;gr.TwoLayers=two;gr.Qe=qa-gc*hf/1000-gs*hw/1000;gr.LongN=Math.Max(3,(int)Math.Ceiling(0.0018*B*hf/Ab(db)));
   r.Calc.Add(new[]{n,"Stem wall","RC wall from the footing to the slab end, "+(autoT?"t chosen: the thinnest from 200 mm (25 mm steps, ≥ 190 mm by 411.3.1.1) with φPn ≥ Pu":"t as typed")+"; height hw = depth "+F(i.FootDepth,"0")+" - footing "+F(hf,"0")+"; weight Ww = γc t hw","t = "+F(t,"0")+" mm, hw = "+F(hw,"0")+" mm, Ww = "+F(WwS,"0.00")+" kN/m"});
   r.Calc.Add(new[]{n,"Footing width (bearing)","qe = qa - γc hf - γs hw = "+F(qa,"0")+" - "+F(gc,"0.0")+" × "+F(hf/1000,"0.000")+" - "+F(gs,"0.0")+" × "+F(hw/1000,"0.000")+" = "+F(gr.Qe,"0.0")+" kPa; B = (Rs + Ww) / qe, at least 600 mm and t + 200",F(B,"0")+" mm"});
   r.Calc.Add(new[]{n,"Footing depth (one-way shear)","qu = (Ru + 1.2 Ww) / B = "+F(qu,"0.0")+" kPa; Vu = qu ((B - t)/2 - d) ≤ φVc = 0.75 × 0.17 √f'c b d; at least 250 mm","hf = "+F(hf,"0")+" mm, d = "+F(dd,"0")+" mm"});
   r.Calc.Add(new[]{n,"Footing bars across","Mu = qu ((B - t)/2)² / 2 = "+F(Mu,"0.00")+" kN·m/m; As = "+(double.IsNaN(As)?"-":F(As,"0"))+" mm²/m, As,min = 0.0018 b h = "+F(Amin,"0")+" mm²/m; "+(autoBar?"bar size chosen: the smallest with s ≥ 150 mm":"bar size as typed"),"Ø"+F(db,"0")+" @ "+F(sp,"0")+" mm"});
   r.Calc.Add(new[]{n,"Footing bars along the wall","As = 0.0018 B hf = "+F(0.0018*B*hf,"0")+" mm²",gr.LongN+" - Ø"+F(db,"0")});
   r.Calc.Add(new[]{n,"Wall axial strength (411.5.3.1)","φPn = 0.65 × 0.55 f'c Ag [1 - (k lc / 32 t)²], k = 0.8, lc = "+F(hw,"0")+" mm; Pu = Ru + 1.2 Ww = "+F(Pu,"0.00")+" kN/m","φPn = "+F(phiPn,"0.0")+" kN/m"});
   r.Calc.Add(new[]{n,"Wall bars (411.6.1)","vertical ρ ≥ 0.0012: As = "+F(0.0012*1000*t,"0")+" mm²/m, horizontal ρ ≥ 0.0020: As = "+F(0.0020*1000*t,"0")+" mm²/m, s ≤ 3t and 450 mm; "+(two?"two layers (t > 250 mm, 411.7.2.3)":"one layer at the middle"),"vertical Ø"+F(db,"0")+" @ "+F(sv,"0")+", horizontal Ø10 @ "+F(sh,"0")+" mm"});
   r.Calc.Add(new[]{n,"Anchorage","wall verticals: 90° hooks on the footing bottom bars (ldh = "+F(Math.Ceiling(Math.Max(Math.Max(0.24*i.Fy/Math.Sqrt(i.Fc)*db,8*db),150)/25)*25,"0")+" mm ≤ hf - 75 = "+F(hf-75,"0")+" mm), up into the waist with a 150 mm leg along it; flight A ≥ 150 mm onto the wall, B down into the wall ldh = "+F(ldh,"0")+" mm","-"});
   r.Checks.Add(new StairCheck{Name="Wall footing - soil bearing",Clause="413.3.1.1",Member=n,Demand=(rs+WwS)/(B/1000)+gc*hf/1000+gs*hw/1000,Capacity=qa,Unit="kPa",Detail="B = "+F(B,"0")+" mm, hf = "+F(hf,"0")+" mm at "+F(i.FootDepth,"0")+" mm below grade"});
   r.Checks.Add(new StairCheck{Name="Wall footing - flexure",Clause="413.2.7 / 422.2",Member=n,Demand=Mu,Capacity=PhiMn(Ab(db)*1000/sp,1000,dd,i.Fc,i.Fy),Unit="kN·m/m",Detail="Ø"+F(db,"0")+" @ "+F(sp,"0")});
   r.Checks.Add(new StairCheck{Name="Wall footing - one-way shear",Clause="422.5.5.1",Member=n,Demand=qu*Math.Max(0,cc-dd/1000),Capacity=0.75*0.17*Math.Sqrt(i.Fc)*dd,Unit="kN/m"});
   r.Checks.Add(new StairCheck{Name="Stem wall - minimum thickness",Clause="411.3.1.1",Member=n,Demand=190,Capacity=t,Unit="mm",Detail="foundation walls at least 190 mm; t = "+F(t,"0")+" mm"+(autoT?" (designed)":" (input)")});
   r.Checks.Add(new StairCheck{Name="Stem wall - axial",Clause="411.5.3.1",Member=n,Demand=Pu,Capacity=phiPn,Unit="kN/m",Detail="t = "+F(t,"0")+" mm, hw = "+F(hw,"0")+" mm"});
   r.Checks.Add(new StairCheck{Name="Stem wall - hook of the flight top bars",Clause="425.4.3",Member=n,Demand=ldh,Capacity=hw+hf-75,Unit="mm",Detail="B hooked down into the wall"});
   r.Steel.Add(new[]{n,"Footing bars across (bottom, 90° hooks up)","Ø"+F(db,"0")+" @ "+F(sp,"0")+" mm"});r.Steel.Add(new[]{n,"Footing bars along the wall",gr.LongN+" - Ø"+F(db,"0")});
   r.Steel.Add(new[]{n,"Stem wall vertical bars (dowelled into the footing with 90° hooks on its bottom bars)",(two?"2 layers ":"")+"Ø"+F(db,"0")+" @ "+F(sv,"0")+" mm"});r.Steel.Add(new[]{n,"Stem wall horizontal bars",(two?"2 layers ":"")+"Ø10 @ "+F(sh,"0")+" mm"});
   r.Steel.Add(new[]{n,"Flight bars into the wall","A (bottom) at least 150 mm onto the wall; B (top) hooked down into the wall, ldh = "+F(ldh,"0")+" mm; wall verticals hooked into the slab end"});
   r.Notes.Add("Bottom end on an RC stem wall "+F(t,"0")+" mm on a wall footing "+F(B,"0")+" x "+F(hf,"0")+" mm, footing bottom "+F(i.FootDepth,"0")+" mm below the grade; soil allowable pressure qa = "+F(qa,"0")+" kPa (from the geotechnical report).");}
  r.Ground=gr;}
 static void EndNotes(StairInput i,StairResult r){foreach(var top in new[]{false,true}){char k=i.End(top);string at=top?"Top end":"Bottom end";
   r.Notes.Add(at+" on the "+StairInput.EndName(k)+": "+(k=='B'?"the slab is cast with the beam "+F(i.BeamB,"0")+" x "+F(i.BeamH,"0")+" mm (partial fixity); bottom bars at least 150 mm past the beam face, top bars hooked down into the beam (ldh "+F(HookLength(i),"0")+" mm)."
    :k=='W'?"the slab bears at least 100 mm on the "+F(i.WallT,"0")+" mm wall (no restraint); bottom bars at least 150 mm onto the wall, top bars hooked down at the slab end. A CHB wall takes the bearing only - concrete walls where the reaction is large."
    :k=='S'?"the flight runs on into the floor slab over its beam (continuous end): top bars over the support run ld = "+F(DevLength(i),"0")+" mm and L/4 into the floor slab, bottom bars lap into the floor slab bottom mat."
    :k=='L'?"the steps are cast on well-compacted fill (stair on fill): no span; the first riser is turned down 300 mm below the natural grade."
    :k=='F'?"the flight ends on an RC stem wall on a wall footing below the grade (a wall end, no restraint); bottom bars at least 150 mm onto the wall, top bars hooked down into it; the wall and its footing are designed below."
    :"the flight starts on a thickened band of the ground slab on grade, cast with it (taken as integral with the slab); bottom bars bent down into the band, top bars ld into it; the band is designed below."));}}
 static void DesignStrip(StairInput i,StairResult r,StairMember m){var mo=Moments(m,true);double mp=mo.PosMax,mn=Math.Max(mo.NegStart,mo.NegEnd),v=mo.Vmax;r.Members.Add(m);r.Diagrams[m]=new[]{mo.X,mo.V,mo.M,mo.Pos};/* with the design sagging envelope */double L=m.Length;
  /* each part at its own thickness (flight: waist, landing: landing slab); the main thickness (deflection, nominal steel) is the waist when the
     member has a flight */
  Func<StairSegment,double> hOf=sg=>sg.Flight?i.Waist:i.LandingT;Func<double,double> dOf=hh=>hh-i.Cover-i.MainDia/2;
  double h=m.Segs.Any(q=>q.Flight)?i.Waist:i.LandingT,b=1000,d=dOf(h);double rho;double Amin=MinSteel(i,b,h);
  /* bottom bars: the sagging envelope in each part against that part's depth; one spacing along the member, the closest needed */
  StairSegment gov=null;double govM=0,govD=d,govH=h,govRatio=-1,As=0,AminG=Amin;double sp=double.MaxValue;bool small=false;
  foreach(var sg in m.Segs){double a=m.X0(sg),e=a+sg.Length,ms=0;for(int k=0;k<mo.X.Length;k++)if(mo.X[k]>=a-1e-9&&mo.X[k]<=e+1e-9)ms=Math.Max(ms,mo.Pos[k]);double hs=hOf(sg),ds=dOf(hs),amin=MinSteel(i,b,hs);
   double asg=ms>0?AsRequired(ms,b,ds,i.Fc,i.Fy,out rho):0;if(double.IsNaN(asg)){small=true;gov=sg;govM=ms;govH=hs;break;}double ss=Spacing(Math.Max(asg,amin),i.MainDia,hs);sp=Math.Min(sp,ss);
   double ratio=ms<=0?0:ms/Math.Max(1e-9,PhiMn(Ab(i.MainDia)*1000/ss,b,ds,i.Fc,i.Fy));if(gov==null||ratio>govRatio||ratio==govRatio&&ms>govM){gov=sg;govRatio=ratio;govM=ms;govD=ds;govH=hs;As=asg;AminG=amin;}}
  if(small){r.Checks.Add(new StairCheck{Name="Flexure - positive (section too small)",Clause="422.2",Member=m.Name,Demand=govM,Capacity=0,Unit="kN·m/m",Detail=(gov.Flight?"increase the waist":"increase the landing thickness")+" ("+gov.Name.ToLowerInvariant()+", h = "+F(govH,"0")+" mm)"});return;}
  double Aprov=Ab(i.MainDia)*1000/sp;double phiMn=PhiMn(Aprov,b,govD,i.Fc,i.Fy);string govWhere=m.Segs.Count>1?gov.Name.ToLowerInvariant()+", h = "+F(govH,"0")+" mm, ":"";
  r.Checks.Add(new StairCheck{Name="Flexure - midspan (bottom bars)",Clause="422.2 / 407.5",Member=m.Name,Demand=govM,Capacity=phiMn,Unit="kN·m/m",Detail=govWhere+"d = "+F(govD,"0")+" mm, As req = "+F(Math.Max(As,AminG),"0")+" mm²/m, Ø"+F(i.MainDia,"0")+" @ "+F(sp,"0")+" = "+F(Aprov,"0")+" mm²/m"});
  Func<double,string> across=spc=>m.Width>0?" ("+(int)(Math.Floor((m.Width-2*i.Cover)/spc)+1)+" bars across "+F(m.Width,"0")+" mm)":"";
  /* where the top bars stop: L/4 of the span from each support, measured along the slab - the flight inclined (owner, 6 December 2026: "hindi ba
     inclined yung reckoning ng L/4?") - not less than ld past a landing kink */double Linc=m.Segs.Sum(sg=>sg.Flight?sg.Length/Math.Max(0.2,Math.Cos(i.Theta)):sg.Length)-(m.Face0+m.Face1)/1000;double topCut=Math.Ceiling(Linc*1000/4/25)*25;bool full=i.TopFull||i.Slabless;
  string topWhere=full?"Top bars, full length":"Top bars at the supports and kinks, L/4 = "+F(topCut,"0")+" mm along the slab from each support face (L = "+F(Linc*1000,"0")+" mm, the clear span along the inclined slab, face to face; not less than ld = "+F(DevLength(i),"0")+" mm past a kink)";
  r.Steel.Add(new[]{m.Name,"Main bottom bars along the flight","Ø"+F(i.MainDia,"0")+" @ "+F(sp,"0")+" mm"+across(sp)});
  /* top bars: each support end at the thickness of the part that sits on it (a landing on its beam: the landing slab) */
  var ends=new List<double[]>();/* moment, h */if(mo.NegStart>0)ends.Add(new[]{mo.NegStart,hOf(m.Segs[0])});if(mo.NegEnd>0)ends.Add(new[]{mo.NegEnd,hOf(m.Segs[m.Segs.Count-1])});
  double sn=0,topM=0,topH=h,topD=d,An=0,pn=0;
  if(ends.Count>0){sn=double.MaxValue;double worst=-1;foreach(var en in ends){double he=en[1],de=dOf(he),ae=AsRequired(en[0],b,de,i.Fc,i.Fy,out rho);double se=Spacing(Math.Max(double.IsNaN(ae)?1e9:ae,MinSteel(i,b,he)),i.MainDia,he);sn=Math.Min(sn,se);}
   foreach(var en in ends){double de=dOf(en[1]),cap=PhiMn(Ab(i.MainDia)*1000/sn,b,de,i.Fc,i.Fy),ratio=en[0]/Math.Max(cap,1e-9);if(ratio>worst){worst=ratio;topM=en[0];topH=en[1];topD=de;pn=cap;An=AsRequired(en[0],b,de,i.Fc,i.Fy,out rho);}}
   r.Checks.Add(new StairCheck{Name="Flexure - support (top bars)",Clause="422.2 / 407.5",Member=m.Name,Demand=topM,Capacity=pn,Unit="kN·m/m",Detail="Ø"+F(i.MainDia,"0")+" @ "+F(sn,"0")+" top, h = "+F(topH,"0")+" mm, d = "+F(topD,"0")+" mm at the support, extend L/4 past the support face"});r.Steel.Add(new[]{m.Name,topWhere,"Ø"+F(i.MainDia,"0")+" @ "+F(sn,"0")+" mm"+across(sn)});}
  else r.Steel.Add(new[]{m.Name,topWhere+" (nominal, minimum steel)","Ø"+F(i.MainDia,"0")+" @ "+F(Spacing(Amin,i.MainDia,h),"0")+" mm"+across(Spacing(Amin,i.MainDia,h))});
  /* anchorage, nosing bars and chair bars (owner, 23 November 2026: "proper anchoring ... walang detail ng chair bar and nosing bar") */
  r.Steel.Add(new[]{m.Name,"Anchorage of the bottom bars",i.OnBeams||i.Slabless?"into the support beam / landing at least 150 mm past the support face (407.7.3.8.1)":"at least 150 mm onto the support wall (407.7.3.8.1)"});
  r.Steel.Add(new[]{m.Name,"Anchorage of the top bars",(i.OnBeams||i.Slabless?"90° hook into the support beam":"90° hook down at the slab end over the wall")+", ldh = "+F(HookLength(i),"0")+" mm with a 12db = "+F(12*i.MainDia,"0")+" mm leg (425.4.3); straight ld = "+F(DevLength(i),"0")+" mm where there is no hook (425.4.2)"});
  if(!i.Slabless&&m.Segs.Any(q=>q.Flight)){r.Steel.Add(new[]{m.Name,"Step bars (chair bars), bent to the riser and tread of every step","Ø"+F(i.DistDia,"0")+" @ 300 mm across the width, at the cover inside the riser and under the tread; both legs run down through the waist and are bent along the bottom bars, lapped "+F(Math.Max(300,30*i.DistDia),"0")+" mm"});
   r.Steel.Add(new[]{m.Name,"Nosing bars, one at each step nosing","1 - Ø"+F(i.DistDia,"0")+" per step, full width, in the bend of the step bars"});}
  r.Steel.Add(new[]{m.Name,"Bar supports (spacers) under the top bars","Ø"+F(i.MainDia,"0")+" @ 1000 mm each way"});
  /* one-way shear at each support with the depth there */
  double dS=dOf(hOf(m.Segs[0])),dE=dOf(hOf(m.Segs[m.Segs.Count-1]));Func<double,double> vc=dd=>0.75*0.17*Math.Sqrt(i.Fc)*b*dd/1000;bool startGov=mo.VStart/vc(dS)>=mo.VEnd/vc(dE);double vD=startGov?dS:dE,vU=startGov?mo.VStart:mo.VEnd;
  /* a larger shear from the reduced-continuity case: with the thinner end */if(v>Math.Max(mo.VStart,mo.VEnd)+1e-9){vU=v;vD=Math.Min(dS,dE);}double phiVc=vc(vD);
  r.Checks.Add(new StairCheck{Name="One-way shear",Clause="422.5.5.1",Member=m.Name,Demand=vU,Capacity=phiVc,Unit="kN/m",Detail="φVc = 0.75 × 0.17 √f'c b d, d = "+F(vD,"0")+" mm at the support"});
  double hmin=MinThickness(m.Support,L)*(0.4+i.Fy/700);r.Checks.Add(new StairCheck{Name="Minimum thickness (deflection)",Clause="Table 407.3.1.1",Member=m.Name,Demand=hmin,Capacity=h,Unit="mm",Detail="L = "+F(L*1000,"0")+" mm, "+m.Support.ToLowerInvariant()+(i.Fy!=420?", × (0.4 + fy/700)":"")});
  /* distribution bars at the thickness of each part (a landing thicker than the waist needs more) */
  Func<double,double> sdOf=hh=>Math.Min(Math.Floor(Math.Min(Ab(i.DistDia)*1000/MinSteel(i,b,hh),Math.Min(5*hh,450))/25)*25,450);double sd=sdOf(h);
  var parts=m.Segs.Select(q=>hOf(q)).Distinct().ToList();bool twoParts=parts.Count>1;
  r.Steel.Add(new[]{m.Name,"Distribution bars across the flight"+(twoParts?" (waist h = "+F(i.Waist,"0")+" mm)":""),"Ø"+F(i.DistDia,"0")+" @ "+F(sd,"0")+" mm"});
  if(twoParts)r.Steel.Add(new[]{m.Name,"Distribution bars across the landing (h = "+F(i.LandingT,"0")+" mm)","Ø"+F(i.DistDia,"0")+" @ "+F(sdOf(i.LandingT),"0")+" mm"});
  r.Checks.Add(new StairCheck{Name="Main bar spacing",Clause="407.7.2.3",Member=m.Name,Demand=sp,Capacity=Math.Min(3*h,450),Unit="mm"});
  /* complete calculation for the report (owner, 23 November 2026: "complete detailed calculation report") */
  Action<string,string,string> c=(step,formula,result)=>r.Calc.Add(new[]{m.Name,step,formula,result});
  foreach(var sg in m.Segs)c("Load - "+sg.Name.ToLowerInvariant(),"wu = 1.2 wD + 1.6 wL = 1.2 × "+F(sg.Wd,"0.00")+" + 1.6 × "+F(sg.Wl,"0.00")+" (length "+F(sg.Length,"0.000")+" m"+(sg.Flight&&i.Rail>0?"; wD includes the railing "+F(RailPlan(i),"0.00")+" kN/m / "+F(m.Width/1000,"0.00")+" m = "+F(RailKpa(i,m.Width),"0.00")+" kPa":"")+")",F(1.2*sg.Wd+1.6*sg.Wl,"0.00")+" kN/m per m width");
  if(m.OverStart>0||m.OverEnd>0){double oa=Math.Max(m.OverStart,m.OverEnd);c("Landing overhang beyond the beam","Mu,over = wu a² / 2, a = "+F(oa,"0.000")+" m (hogging, 1.2D + 1.6L); for the sagging of the span the overhang carries 0.9D only: 0.9 × "+F(m.OverWd,"0.00")+" × a² / 2 = "+F(0.9*m.OverWd*oa*oa/2,"0.00")+" kN·m/m",F((1.2*m.OverWd+1.6*m.OverWl)*oa*oa/2,"0.00")+" kN·m/m");}
  {double W=m.Segs.Sum(q=>(1.2*q.Wd+1.6*q.Wl)*q.Length),Mo=0;foreach(var q in m.Segs)Mo+=(1.2*q.Wd+1.6*q.Wl)*q.Length*(m.X0(q)+q.Length/2);c("Reactions (simple span)","W = Σ wu l = "+F(W,"0.00")+" kN; Rb = Σ wu l x / L = "+F(Mo,"0.00")+" / "+F(L,"0.000"),"Ra = "+F(W-Mo/L,"0.00")+", Rb = "+F(Mo/L,"0.00")+" kN/m");}
  if(mo.CNegStart>0||mo.CNegEnd>0){double ld=m.Segs.Max(q=>q.Wd>0?q.Wl/q.Wd:99);c("Moment coefficients - conditions (406.5.1)","(a) members prismatic - the flight and landing are taken as one slab"+(i.Waist!=i.LandingT?" (waist "+F(i.Waist,"0")+", landing "+F(i.LandingT,"0")+" mm)":"")+"; (b) loads uniformly distributed - the statics of the piecewise loads is used with the coefficient moments; (c) L ≤ 3D: L / D = "+F(ld,"0.00")+"; (d) at least two spans and (e) adjacent spans within 20 % - the adjoining span is not part of this sheet, check them on the drawings",ld<=3?"L / D ≤ 3 OK":"L / D > 3 - coefficients not valid, analyse the frame");}
  c("Moment coefficients",mo.Basis+"; w = mean wu = "+F(mo.Wavg,"0.00")+" kN/m, wL² = "+F(mo.Wavg*L*L,"0.00")+" kN·m/m","Mu+ >= "+F(mo.CPos*mo.Wavg*L*L,"0.00")+(mo.CNegStart>0||mo.CNegEnd>0?", Mu- = "+F(Math.Max(mo.CNegStart,mo.CNegEnd)*mo.Wavg*L*L,"0.00"):"")+" kN·m/m");
  c("Design moments and shear","from the load, shear and moment diagram (span "+F(L,"0.000")+" m, "+m.Support.ToLowerInvariant()+") with the sagging envelope of the coefficients","Mu+ = "+F(mp,"0.00")+" kN·m/m, Mu- = "+F(mn,"0.00")+" kN·m/m, Vu = "+F(v,"0.00")+" kN/m");
  c("Effective depth","d = h - cover - db/2 = "+F(govH,"0")+" - "+F(i.Cover,"0")+" - "+F(i.MainDia/2,"0.#")+(m.Segs.Count>1?" ("+gov.Name.ToLowerInvariant()+", governing bottom bars; waist "+F(i.Waist,"0")+", landing "+F(i.LandingT,"0")+" mm)":""),F(govD,"0")+" mm");
  {double Rn=govM*1e6/(0.9*b*govD*govD);c("Bottom bars - Rn","Rn = Mu / (φ b d²) = "+F(govM,"0.00")+"×10⁶ / (0.9 × 1000 × "+F(govD,"0")+"²)",F(Rn,"0.000")+" MPa");
   c("Bottom bars - ρ","ρ = 0.85 f'c / fy [1 - √(1 - 2Rn / (0.85 f'c))]",F(rho0(i,Rn),"0.00000"));}
  c("Bottom bars - As required","As = ρ b d = "+F(As,"0")+" mm²/m; As,min = "+RhoMinText(i)+" b h = "+F(AminG,"0")+" mm²/m (Table 424.4.3.2)",F(Math.Max(As,AminG),"0")+" mm²/m");
  c("Bottom bars - spacing","s = Ab × 1000 / As = "+F(Ab(i.MainDia),"0.0")+" × 1000 / "+F(Math.Max(As,AminG),"0")+", ≤ 3h and 450 mm, rounded down to 25 mm (closest of the parts)","Ø"+F(i.MainDia,"0")+" @ "+F(sp,"0")+" mm, As,prov = "+F(Aprov,"0")+" mm²/m");
  {double a=Aprov*i.Fy/(0.85*i.Fc*b);c("Bottom bars - capacity","a = As fy / (0.85 f'c b) = "+F(a,"0.0")+" mm; φMn = φ As fy (d - a/2), φ from εt (Table 421.2.2)","φMn = "+F(phiMn,"0.00")+" ≥ Mu+ = "+F(govM,"0.00")+" kN·m/m "+(phiMn>=govM?"OK":"NG"));}
  if(ends.Count>0)c(full?"Top bars (full length)":"Top bars (L/4 = "+F(Linc*1000,"0")+" / 4 = "+F(topCut,"0")+" mm from each support face, L = clear span along the inclined slab)","Mu- = "+F(topM,"0.00")+" kN·m/m at the support, h = "+F(topH,"0")+" mm, d = "+F(topD,"0")+" mm; As = "+(double.IsNaN(An)?"(section too small)":F(An,"0"))+" mm²/m, As,min = "+F(MinSteel(i,b,topH),"0"),"Ø"+F(i.MainDia,"0")+" @ "+F(sn,"0")+" mm, φMn = "+F(pn,"0.00")+" kN·m/m "+(pn>=topM?"OK":"NG"));
  else c("Top bars (nominal)","no hogging moment: As,min = "+F(Amin,"0")+" mm²/m","Ø"+F(i.MainDia,"0")+" @ "+F(Spacing(Amin,i.MainDia,h),"0")+" mm");
  c("One-way shear","φVc = 0.75 × 0.17 √f'c b d = 0.75 × 0.17 × √"+F(i.Fc,"0.#")+" × 1000 × "+F(vD,"0")+" / 1000","φVc = "+F(phiVc,"0.00")+" ≥ Vu = "+F(vU,"0.00")+" kN/m "+(phiVc>=vU?"OK":"NG"));
  c("Minimum thickness","h,min = L / "+(m.Support.StartsWith("Both")?"28":m.Support.StartsWith("One")?"24":"20")+(i.Fy!=420?" × (0.4 + fy/700)":"")+" = "+F(L*1000,"0")+" / ...",F(hmin,"0")+" mm ≤ h = "+F(h,"0")+" mm "+(h>=hmin?"OK":"NG"));
  c("Distribution bars"+(twoParts?" - flight":""),"As = ρmin b h = "+RhoMinText(i)+" × 1000 × "+F(h,"0")+" = "+F(MinSteel(i,b,h),"0")+" mm²/m (Table 424.4.3.2); s ≤ 5h and 450 mm","Ø"+F(i.DistDia,"0")+" @ "+F(sd,"0")+" mm");
  if(twoParts)c("Distribution bars - landing","As = ρmin b h = "+RhoMinText(i)+" × 1000 × "+F(i.LandingT,"0")+" = "+F(MinSteel(i,b,i.LandingT),"0")+" mm²/m; s ≤ 5h and 450 mm","Ø"+F(i.DistDia,"0")+" @ "+F(sdOf(i.LandingT),"0")+" mm");
  c("Anchorage of the top bars","ldh = 0.24 fy / √f'c × db = 0.24 × "+F(i.Fy,"0")+" / √"+F(i.Fc,"0.#")+" × "+F(i.MainDia,"0")+" (≥ 8db, 150 mm); ld = fy / (2.1 √f'c) db",F(HookLength(i),"0")+" mm hook, "+F(DevLength(i),"0")+" mm straight");}
 static double rho0(StairInput i,double Rn){double q=1-2*Rn/(0.85*i.Fc);return q<0?double.NaN:0.85*i.Fc/i.Fy*(1-Math.Sqrt(q));}
 /* each step spans the width between walls / beams, or the waist spans between two stringer beams */
 static void DesignTransverse(StairInput i,StairResult r,bool stringer){double R=i.Riser,T=i.Tread,L=i.Width/1000;double heff=i.Waist+R/2;/* step and waist acting together (mean depth) */
  double w=(r.Wd*1.2+r.Wl*1.6)*T/1000;/* kN/m along the step (per step) */double Mu=Math.Max(w*L*L/8,(r.Wd*1.2*T/1000)*L*L/8+1.6*i.Point*L/4),Vu=Math.Max(w*L/2,(r.Wd*1.2*T/1000)*L/2+1.6*i.Point);
  var m=new StairMember{Name=stringer?"Waist across the stringers (per step)":"Step across the width (per step)",Support="Simply supported",Segs=new List<StairSegment>{new StairSegment{Name="Step",Length=L,Wd=r.Wd*T/1000,Wl=r.Wl*T/1000}}};double mp,mn,v;r.Diagrams[m]=Analyse(m,true,out mp,out mn,out v);r.Members.Add(m);
  double b=T,d=heff-i.Cover-i.MainDia/2,rho;double As=AsRequired(Mu,b,d,i.Fc,i.Fy,out rho),Amin=MinSteel(i,b,heff);int n=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(As)?1e9:As,Amin)/Ab(i.MainDia)));double Ap=n*Ab(i.MainDia);
  r.Checks.Add(new StairCheck{Name="Flexure of the step (bottom bars)",Clause="422.2",Member=m.Name,Demand=Mu,Capacity=PhiMn(Ap,b,d,i.Fc,i.Fy),Unit="kN·m",Detail="b = tread "+F(T,"0")+", mean depth "+F(heff,"0")+" mm; governing of the uniform load and the 1.33 kN tread load"});
  r.Checks.Add(new StairCheck{Name="Shear of the step",Clause="422.5.5.1",Member=m.Name,Demand=Vu,Capacity=0.75*0.17*Math.Sqrt(i.Fc)*b*d/1000,Unit="kN"});
  r.Steel.Add(new[]{m.Name,"Bottom bars per step, across the width",n+" - Ø"+F(i.MainDia,"0")});r.Steel.Add(new[]{m.Name,"Bars along the flight (distribution)","Ø"+F(i.DistDia,"0")+" @ "+F(Math.Min(5*i.Waist,450),"0")+" mm"});
  if(!stringer&&!i.SideBeams){r.Notes.Add("Steps spanning across bear on the walls on both sides (bearing at least 100 mm, concrete or grouted CHB under the step ends); the waist carries no flexure along the flight.");return;}
  if(!stringer)r.Notes.Add("Steps spanning across rest on "+(i.BothSideBeams?"a beam on each side":"a wall on one side and a beam on the other")+" (bearing at least 100 mm on the wall); the waist carries no flexure along the flight. The side beam"+(i.BothSideBeams?"s span":" spans")+" along the flight between the floor / landing supports and carr"+(i.BothSideBeams?"y":"ies")+" half the flight load.");
  /* the stringer beams: half the flight load each, inclined span on plan; the stringer's own weight b h γ is on the slope (/ cos θ per plan metre)
     and the railing it carries is a dead load too (the same section is used on both sides) */
  double bB=stringer?i.StringerB:i.SideBeamB,bH=stringer?i.StringerH:i.SideBeamH;
  SupportBeam(i,r,stringer?"Stringer beam (each side)":i.BothSideBeams?"Side beam (each side)":"Side beam",stringer?"Stringer":"Side beam",bB,bH,r.Wd*i.Width/2000,r.Wl*i.Width/2000,0,0,null);}
 /* a beam along the flight carrying the steps (stringer, side beam, spine beam): the flight load on plan, its own weight on the slope and the
    railing; flexure, shear and - for cantilever steps - the torsion of the steps (NSCP 422.7, ACI 318-14 22.7). tuD / tuL: torsion per metre
    along the beam from the dead / live load (kN·m/m, unfactored). */
 static void SupportBeam(StairInput i,StairResult r,string name,string word,double bB,double bH,double wD,double wL,double tuD,double tuL,string torsionWhy){double T=i.Tread,rho;
  double going=(i.N1-1)*T/1000,cosT=Math.Cos(i.Theta),selfW=24*bB*bH/1e6/cosT;var sm=new StairMember{Name=name,Support=i.Support,Integral=i.OnBeams,Segs=new List<StairSegment>{new StairSegment{Name=word,Length=going,Wd=wD+selfW+RailPlan(i),Wl=wL,Flight=true}}};
  r.Calc.Add(new[]{name,"Load on plan","wD = "+(wD>0?"flight load "+F(wD,"0.00")+" + ":"")+"self weight 24 b h / cos θ = 24 × "+F(bB/1000,"0.000")+" × "+F(bH/1000,"0.000")+" / "+F(cosT,"0.000")+" + railing "+F(RailPlan(i),"0.00"),F(sm.Segs[0].Wd,"0.00")+" kN/m dead, "+F(sm.Segs[0].Wl,"0.00")+" kN/m live"});
  var smo=Moments(sm,true);double smp=smo.PosMax,smn=Math.Max(smo.NegStart,smo.NegEnd),sv=smo.Vmax;r.Diagrams[sm]=new[]{smo.X,smo.V,smo.M,smo.Pos};r.Members.Add(sm);
  r.Calc.Add(new[]{sm.Name,"Moment coefficients",smo.Basis+"; w = "+F(smo.Wavg,"0.00")+" kN/m, L = "+F(going,"0.000")+" m","Mu+ = "+F(smp,"0.00")+" kN·m, Mu- = "+F(smn,"0.00")+" kN·m, Vu = "+F(sv,"0.00")+" kN"});double sd=bH-40-i.StirrupDia-i.StringerDia/2;double sAs=AsRequired(smp,bB,sd,i.Fc,i.Fy,out rho);double sAmin=Math.Max(0.25*Math.Sqrt(i.Fc)/i.Fy,1.4/i.Fy)*bB*sd;
  /* torsion: the steps hang on the beam, so the torsion is needed for equilibrium (422.7.3.1); Tu at the support face = tu × going / 2 */
  double tu=1.2*tuD+1.6*tuL,Tu=tu*going/2,Al=0,AtS=0;bool tors=tu>0;
  if(tors){double Acp=bB*bH,pcp=2*(bB+bH),Tth=0.083*Math.Sqrt(i.Fc)*Acp*Acp/pcp/1e6,c=40+i.StirrupDia/2,x1=bB-2*c,y1=bH-2*c,Aoh=x1*y1,ph=2*(x1+y1),Ao=0.85*Aoh;
   r.Calc.Add(new[]{name,"Torsion from the steps",torsionWhy+"; tu = 1.2 × "+F(tuD,"0.00")+" + 1.6 × "+F(tuL,"0.00")+" = "+F(tu,"0.00")+" kN·m/m; Tu = tu × going / 2 = "+F(tu,"0.00")+" × "+F(going,"0.000")+" / 2","Tu = "+F(Tu,"0.00")+" kN·m"});
   r.Calc.Add(new[]{name,"Threshold torsion (422.7.4.1)","φTth = 0.75 × 0.083 √f'c Acp² / pcp = 0.75 × 0.083 × √"+F(i.Fc,"0")+" × "+F(Acp,"0")+"² / "+F(pcp,"0"),"φTth = "+F(0.75*Tth,"0.00")+" kN·m "+(Tu<0.75*Tth?"> Tu: torsion may be neglected":"≤ Tu: design for torsion")});
   if(Tu>=0.75*Tth){AtS=Tu*1e6/(0.75*2*Ao*i.Fyt);Al=Math.Max(AtS*ph,0.42*Math.Sqrt(i.Fc)*Acp/i.Fy-Math.Max(AtS,0.175*bB/i.Fyt)*ph*i.Fyt/i.Fy);
    double lhs=Math.Sqrt(Math.Pow(sv*1000/(bB*sd),2)+Math.Pow(Tu*1e6*ph/(1.7*Aoh*Aoh),2)),rhs=0.75*(0.17*Math.Sqrt(i.Fc)+0.66*Math.Sqrt(i.Fc));
    r.Checks.Add(new StairCheck{Name=word+" section for shear + torsion",Clause="422.7.7.1",Member=name,Demand=lhs,Capacity=rhs,Unit="MPa",Detail="√((Vu/bw d)² + (Tu ph / 1.7 Aoh²)²) ≤ φ(Vc/bw d + 0.66 √f'c); Aoh = "+F(Aoh,"0")+" mm², ph = "+F(ph,"0")+" mm"});
    r.Calc.Add(new[]{name,"Closed stirrups for torsion (422.7.6.1)","At/s = Tu / (φ 2 Ao fyt) = "+F(Tu,"0.00")+"e6 / (0.75 × 2 × "+F(Ao,"0")+" × "+F(i.Fyt,"0")+"), Ao = 0.85 Aoh","At/s = "+F(AtS,"0.000")+" mm²/mm per leg"});
    r.Calc.Add(new[]{name,"Longitudinal torsion bars (422.7.6.1, 409.6.4.3)","Al = At/s ph fyt/fy, at least 0.42 √f'c Acp / fy - (At/s) ph fyt/fy","Al = "+F(Al,"0")+" mm², spread around the perimeter (at most 300 mm apart, one bar in each corner)"});}
   else tors=false;}
  int sn=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(sAs)?1e9:sAs,sAmin)/Ab(i.StringerDia)));r.Checks.Add(new StairCheck{Name=word+" flexure",Clause="409.5 / 422.2",Member=sm.Name,Demand=smp,Capacity=PhiMn(sn*Ab(i.StringerDia),bB,sd,i.Fc,i.Fy),Unit="kN·m",Detail=F(bB,"0")+" x "+F(bH,"0")+", "+sn+" - Ø"+F(i.StringerDia,"0")+" bottom"+(tors?" (plus the torsion bars)":"")});
  double Vc=0.17*Math.Sqrt(i.Fc)*bB*sd/1000,Vs=Math.Max(0,sv/0.75-Vc);double Av=2*Ab(i.StirrupDia);double ss=Vs<=0?Math.Min(sd/2,600):Math.Min(Av*i.Fyt*sd/(Vs*1000),Math.Min(sd/2,600));
  if(tors){/* one closed stirrup carries both: Av/s + 2 At/s <= 2 Ab / s, s <= ph / 8 and 300 mm (422.7.6.1, 409.7.6.3.3), at least the minimum (409.6.4.2) */double c=40+i.StirrupDia/2,ph=2*(bB-2*c+bH-2*c);double need=Vs*1000/(i.Fyt*sd)+2*AtS;need=Math.Max(need,Math.Max(0.062*Math.Sqrt(i.Fc)*bB/i.Fyt,0.35*bB/i.Fyt));ss=Math.Min(Math.Min(Av/need,ph/8),Math.Min(300,ss));}
  ss=Math.Max(75,Math.Floor(ss/25)*25);
  r.Checks.Add(new StairCheck{Name=word+" shear"+(tors?" and torsion":""),Clause=tors?"422.5 / 422.7":"422.5",Member=sm.Name,Demand=sv,Capacity=0.75*(Vc+Math.Max(0,Av-(tors?2*AtS*ss:0))*i.Fyt*sd/ss/1000),Unit="kN",Detail="Ø"+F(i.StirrupDia,"0")+" closed stirrups @ "+F(ss,"0")+(tors?"; the legs carry At = "+F(AtS*ss,"0")+" mm² each for the torsion":"")});
  r.Steel.Add(new[]{sm.Name,"Bottom bars",sn+" - Ø"+F(i.StringerDia,"0")});
  if(tors){int nl=Math.Max(4,(int)Math.Ceiling(Al/Ab(i.StringerDia)));nl+=nl%2;r.Steel.Add(new[]{sm.Name,"Longitudinal torsion bars, around the perimeter, ≤ 300 mm apart (added to the flexure bars)",nl+" - Ø"+F(i.StringerDia,"0")+" (Al = "+F(Al,"0")+" mm²)"});}
  /* hogging at continuous / integral supports: top bars like the slab strips (the hangers otherwise) */
  if(smn>1e-9){double tAs=AsRequired(smn,bB,sd,i.Fc,i.Fy,out rho);int tn=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(tAs)?1e9:tAs,sAmin)/Ab(i.StringerDia)));double tCap=PhiMn(tn*Ab(i.StringerDia),bB,sd,i.Fc,i.Fy);
   r.Checks.Add(new StairCheck{Name=word+" flexure - support (top bars)",Clause="409.5 / 422.2",Member=sm.Name,Demand=smn,Capacity=tCap,Unit="kN·m",Detail=F(bB,"0")+" x "+F(bH,"0")+", "+tn+" - Ø"+F(i.StringerDia,"0")+" top, extend L/4 past the support face"});
   r.Calc.Add(new[]{sm.Name,"Top bars at the supports","Mu- = "+F(smn,"0.00")+" kN·m; As = "+(double.IsNaN(tAs)?"(section too small)":F(tAs,"0"))+" mm², As,min = "+F(sAmin,"0")+" mm² (409.6.1.2)",tn+" - Ø"+F(i.StringerDia,"0")+", φMn = "+F(tCap,"0.00")+" kN·m "+(tCap>=smn?"OK":"NG")});
   r.Steel.Add(new[]{sm.Name,"Top bars over the supports, L/4 into the span",tn+" - Ø"+F(i.StringerDia,"0")});}
  else r.Steel.Add(new[]{sm.Name,"Top bars (hangers)","2 - Ø"+F(i.StringerDia,"0")});r.Steel.Add(new[]{sm.Name,tors?"Closed stirrups, 135° hooks (torsion)":"Stirrups","Ø"+F(i.StirrupDia,"0")+" @ "+F(ss,"0")+" mm"});
  r.Checks.Add(new StairCheck{Name=word+" minimum depth (deflection)",Clause="Table 409.3.1.1",Member=sm.Name,Demand=going*1000/(i.Support.StartsWith("Both")?21:i.Support.StartsWith("One")?18.5:16)*(0.4+i.Fy/700),Capacity=bH,Unit="mm"});}
 /* each step cantilevers from the wall / spine beam: top bars, the uniform load or the 1.33 kN tread load at the tip */
 static void DesignCantilever(StairInput i,StairResult r){double T=i.Tread,L=i.CantileverLength/1000,heff=i.Waist+i.Riser/2;double wD=r.Wd*T/1000,wL=r.Wl*T/1000+0;/* per step */
  /* the railing at the free end: a dead load (1.2D) of its length per step on the slope */double Pr=Math.Max(0,i.Rail)*Math.Sqrt(i.Riser*i.Riser+T*T)/1000;
  double Mu=Math.Max(1.2*wD*L*L/2+1.6*wL*L*L/2,1.2*wD*L*L/2+1.6*i.Point*L)+1.2*Pr*L,Vu=Math.Max(1.2*wD*L+1.6*wL*L,1.2*wD*L+1.6*i.Point)+1.2*Pr;
  var m=new StairMember{Name=i.Spine?"Cantilever step (each side of the spine beam)":"Cantilever step",Support="Cantilever",Segs=new List<StairSegment>{new StairSegment{Name="Step",Length=L,Wd=wD,Wl=wL}}};r.Members.Add(m);int n0=60;var xs=new double[n0+1];var vs=new double[n0+1];var ms=new double[n0+1];
  for(int k=0;k<=n0;k++){double x=L*k/n0,a=L-x;xs[k]=x;vs[k]=(1.2*wD+1.6*wL)*a+1.2*Pr;ms[k]=-(1.2*wD+1.6*wL)*a*a/2-1.2*Pr*a;}r.Diagrams[m]=new[]{xs,vs,ms};
  double b=T,d=heff-i.Cover-i.MainDia/2,rho;double As=AsRequired(Mu,b,d,i.Fc,i.Fy,out rho),Amin=MinSteel(i,b,heff);int n=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(As)?1e9:As,Amin)/Ab(i.MainDia)));
  r.Checks.Add(new StairCheck{Name="Flexure at the support (top bars)",Clause="422.2",Member=m.Name,Demand=Mu,Capacity=PhiMn(n*Ab(i.MainDia),b,d,i.Fc,i.Fy),Unit="kN·m",Detail="per step, b = "+F(T,"0")+", mean depth "+F(heff,"0")+" mm; the larger of the uniform load and the 1.33 kN tread load at the tip, plus the railing 1.2 × "+F(Pr,"0.000")+" kN at the tip"});
  r.Checks.Add(new StairCheck{Name="Shear at the support",Clause="422.5.5.1",Member=m.Name,Demand=Vu,Capacity=0.75*0.17*Math.Sqrt(i.Fc)*b*d/1000,Unit="kN"});
  r.Checks.Add(new StairCheck{Name="Minimum depth of the cantilever",Clause="Table 407.3.1.1",Member=m.Name,Demand=L*1000/10*(0.4+i.Fy/700),Capacity=heff,Unit="mm",Detail="L/10 (one-way cantilever) against the mean depth"});
  r.Steel.Add(new[]{m.Name,"Top bars per step, anchored Ld + 90° hook into the wall / spine beam",n+" - Ø"+F(i.MainDia,"0")});r.Steel.Add(new[]{m.Name,"Bottom bars per step (nominal)","2 - Ø"+F(i.DistDia,"0")});r.Steel.Add(new[]{m.Name,"Links / distribution","Ø"+F(i.DistDia,"0")+" @ 200 mm"});
  /* the support of the steps: an RC side wall, a side beam or a central spine beam, both taking the moment of the steps (owner, 2 December 2026) */
  double rp=RailPlan(i),mD=r.Wd*L*L/2+rp*L,mL=r.Wl*L*L/2;
  if(i.Spine){r.Notes.Add("Each step cantilevers "+F(L*1000,"0")+" mm on both sides of the central spine beam (stair width "+F(i.Width,"0")+" mm); the top bars run through the spine beam from one free end to the other. The dead load balances; live load on one side only twists the spine beam (equilibrium torsion, 422.7.3.1).");
   SupportBeam(i,r,"Spine beam","Spine beam",i.SideBeamB,i.SideBeamH,r.Wd*i.Width/1000+rp,r.Wl*i.Width/1000,0,mL,"live load on one side of the spine only, tu = wL L² / 2 = "+F(r.Wl,"0.00")+" × "+F(L,"0.000")+"² / 2 per metre");}
  else if(i.SideBeamCantilever){r.Notes.Add("Each step cantilevers "+F(L*1000,"0")+" mm from the side beam; the beam takes the moment of the steps as torsion (equilibrium torsion, 422.7.3.1) and spans along the flight between the floor / landing supports. Anchor the step top bars a full development length into the beam, inside its closed stirrups.");
   SupportBeam(i,r,"Side beam (torsion from the steps)","Side beam",i.SideBeamB,i.SideBeamH,r.Wd*L,r.Wl*L,mD,mL,"the step moment per metre along the beam, tD = wD L² / 2 + railing × L, tL = wL L² / 2");}
  else{double mu=1.2*mD+1.6*mL;r.Notes.Add("Each step cantilevers "+F(L*1000,"0")+" mm from an RC side wall (not CHB: masonry cannot fix a cantilever step). Anchor the step top bars a full development length into the wall with a 90° hook beyond its far face bars.");
   r.Calc.Add(new[]{"Side wall","Moment from the steps","mu = 1.2 (wD L² / 2 + railing × L) + 1.6 wL L² / 2 = 1.2 × "+F(mD,"0.00")+" + 1.6 × "+F(mL,"0.00"),F(mu,"0.00")+" kN·m per metre along the wall"});
   r.Steel.Add(new[]{"Side wall","Design the RC wall for the step moment (vertical bars at the stair face, plus its own loads)","mu = "+F(mu,"0.00")+" kN·m/m, Vu = "+F(1.2*(r.Wd*L+rp)+1.6*r.Wl*L,"0.00")+" kN/m along the flight"});}}
 /* spiral stair: tapered treads cantilever from the central column */
 static void DesignSpiral(StairInput i,StairResult r){double rc=i.ColumnDia/2000,Ro=i.OuterRadius/1000,ang=2*Math.PI/i.TreadsPerTurn,L=Ro-rc;double q=1.2*(i.Gamma*(i.Waist+i.Riser/2)/1000+i.Finish)+1.6*i.LL;/* kPa */
  /* tread width grows with the radius: w(x) = q × ang × (rc + x) per metre of the cantilever */double Mu=0,Vu=0;int n0=60;var xs=new double[n0+1];var vs=new double[n0+1];var ms=new double[n0+1];
  /* the railing at the outer edge: a dead load (1.2D) over the outer arc of one tread, at the tip */double Pr=Math.Max(0,i.Rail)*Math.Sqrt(Math.Pow(ang*Ro,2)+Math.Pow(i.Riser/1000,2));/* the railing length of one tread on the slope: arc and rise */
  for(int k=0;k<=n0;k++){double x=L*k/n0;double V=0,M=0;for(int j=0;j<200;j++){double u=x+(L-x)*(j+0.5)/200,dx=(L-x)/200;double ww=q*ang*(rc+u);V+=ww*dx;M+=ww*dx*(u-x);}xs[k]=x;vs[k]=V+1.2*Pr;ms[k]=-M-1.2*Pr*(L-x);}
  double Mpt=Math.Max(-ms[0],1.2*(i.Gamma*(i.Waist+i.Riser/2)/1000+i.Finish)*ang*(rc*L*L/2+L*L*L/3)+1.6*i.Point*L+1.2*Pr*L);Mu=Mpt;Vu=Math.Max(vs[0],1.6*i.Point+vs[0]*0.6);
  double band=ang*(rc+L/2);var mem=new StairMember{Name="Spiral tread (cantilever from the column)",Support="Cantilever",Segs=new List<StairSegment>{new StairSegment{Name="Tread (mean width)",Length=L,Wd=(i.Gamma*(i.Waist+i.Riser/2)/1000+i.Finish)*band,Wl=i.LL*band}}};r.Members.Add(mem);r.Diagrams[mem]=new[]{xs,vs,ms};
  double b=ang*(rc+0.05)*1000,heff=i.Waist+i.Riser/2,d=heff-i.Cover-i.MainDia/2,rho;b=Math.Max(b,150);double As=AsRequired(Mu,b,d,i.Fc,i.Fy,out rho),Amin=MinSteel(i,b,heff);int n=Math.Max(2,(int)Math.Ceiling(Math.Max(double.IsNaN(As)?1e9:As,Amin)/Ab(i.MainDia)));
  r.Checks.Add(new StairCheck{Name="Tread flexure at the column face (top bars)",Clause="422.2",Member=mem.Name,Demand=Mu,Capacity=PhiMn(n*Ab(i.MainDia),b,d,i.Fc,i.Fy),Unit="kN·m",Detail="tread angle "+F(360/i.TreadsPerTurn,"0.0")+"°, root width "+F(b,"0")+" mm, depth "+F(heff,"0")+" mm"});
  r.Checks.Add(new StairCheck{Name="Tread shear at the column face",Clause="422.5.5.1",Member=mem.Name,Demand=Vu,Capacity=0.75*0.17*Math.Sqrt(i.Fc)*b*d/1000,Unit="kN"});
  double turn=i.TreadsPerTurn*i.Riser/1000,Pu=q*Math.PI*(Ro*Ro-rc*rc)*Math.Max(1,(i.N1*i.Riser/1000)/turn),Ag=Math.PI*i.ColumnDia*i.ColumnDia/4;double phiPn=0.65*0.8*(0.85*i.Fc*(Ag*0.99)+i.Fy*Ag*0.01)/1000;
  r.Checks.Add(new StairCheck{Name="Central column axial (1% steel, tied)",Clause="422.4.2",Member="Central column",Demand=Pu,Capacity=phiPn,Unit="kN",Detail="Ø"+F(i.ColumnDia,"0")+" column, the stair load of the storey"});
  r.Steel.Add(new[]{mem.Name,"Top bars per tread into the column",n+" - Ø"+F(i.MainDia,"0")});r.Steel.Add(new[]{mem.Name,"Bottom bars per tread","2 - Ø"+F(i.DistDia,"0")});r.Steel.Add(new[]{"Central column","Vertical bars / ties","1% of Ag (min. 6 - Ø16), Ø10 ties @ 150"});
  r.Notes.Add("Spiral stair: the treads are cantilevers from the central column; the column takes the out-of-balance moment and torsion of a partly loaded stair (check with the structural model).");}
}
}
