using System;using System.Collections.Generic;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Allowable single-pile capacities for STAAD Advanced Foundation / RCDC (owner, 29 November 2026: "lahat ng pile capacity na gagamitin sa staad
   advanced foundation at sa rcdc ... ibigay mo options for different diameters"): compression, tension and lateral (shear) capacity in kN for each
   pile diameter, from the borehole layers.
   Axial (static method, layer by layer):
   - Clay (undrained): unit skin friction fs = alpha cu; bored (FHWA-NHI-10-016, Brown et al. 2010, Eq. 13-7 / 13-8, after Reese & O'Neill
     1999): alpha = 0.55 for cu / pa <= 1.5, 0.55 - 0.1 (cu / pa - 1.5) for 1.5 < cu / pa <= 2.5 (0.45 beyond), pa = 101.3 kPa; no skin friction
     over the top 1.5 m of the shaft and the bottom 1 D above the base (Section 13.3.5.1); driven alpha by API RP 2A:
     alpha = 0.5 psi^-0.5 (psi <= 1) or 0.5 psi^-0.25 (psi > 1), psi = cu / sigma'v, alpha <= 1.0. End bearing qb = 9 cu (bored <= 3830 kPa).
   - Sand (drained): bored beta = 1.5 - 0.245 sqrt(z) (0.25 <= beta <= 1.2; N < 15: times N/15), fs = beta sigma'v <= 200 kPa, qb = 57.5 N
     <= 2900 kPa (Reese & O'Neill); driven (Meyerhof 1976, SPT): fs = 2 N kPa <= 100 kPa, qb = 40 N Lb/D <= 400 N kPa,
     Lb = embedment into the bearing (tip) stratum, N = the average over 10 D above to 4 D below the tip.
   - cu from SPT when not given: cu = 6 N kPa (Stroud). N is the field SPT N (N60 when the borehole log gives it).
   Qult = Qs + Qb; Qa compression = Qult / FS (default 2.5), limited by the structural capacity of the pile.
   Tension: Qt = Qs / FSt (default 3.0) + effective weight of the pile.
   Lateral (shear): Broms (1964) for the soil at the pile head (first 1.5D for clay is ignored), free or fixed head, short or long pile with the
   yield moment My of the pile section; Ha = Hu / FS (default 2.5). STAAD and RCDC take these three values per pile diameter. */
sealed class PileLayer {public double Top,Bottom,N,Gamma,Cu,Phi;public bool Clay;public string Name="";public double Thickness{get{return Bottom-Top;}}}
sealed class PileInput {
 public string Type="Bored cast-in-place";public List<double> Diameters=new List<double>();public double Length,CutOff,WaterTable=double.NaN;public List<PileLayer> Layers=new List<PileLayer>();
 public double FsCompression=2.5,FsTension=3.0,FsLateral=2.5,Fc=28,Fy=414,SteelRatio=0.01,ConcreteUnit=24,Fpc;/* pile reinforcement (owner, 2 December 2026: "isama mo na din yung design ng rebar niya") */public double BarDia=20,SpiralDia=10,Cover=75;/* no length given: the app sets it from the borehole (owner, 2 December 2026: "hindi ba yung pile depth siya ang magdedetermine?"; no required loads to type: "ay joke ako maglalagay ng required compression / tension?") */public bool AutoLength{get{return !(Length>0);}}public bool Zone4=true;public bool FixedHead=true;public double HeadEccentricity;
 public bool Bored{get{return Type.StartsWith("Bored");}}public bool Prestressed{get{return Type.Contains("prestressed");}}}
sealed class PileLayerResult {public PileLayer Layer;public double From,To,SigmaV,Fs,Qs,Alpha=double.NaN,Beta=double.NaN,Cu;public string Basis="";
 /* the length that carries skin friction (bored piles in clay: less the top 1.5 m and the bottom 1 D), from EffFrom to EffTo; Qs = fs p Effective */public double Effective,EffFrom,EffTo;}
sealed class PileResult {
 /* the pile length below the cut-off used for this diameter (set by the app from the borehole, or the one given) */public double Length;public bool Found=true;public string LengthBasis="";
 /* the pile reinforcement: n bars of BarDia (mm) on a circle, spiral SpiralDia at PitchTop over the top TopZone (m) and PitchRest below; RhoS = volumetric spiral ratio needed */
 public int Bars;public double BarDia,SpiralDia,PitchTop,PitchRest,TopZone,RhoS,RhoSReq,AsProvided,RhoL,ClearSpacing;public string RebarBasis="";public string MainBars{get{return Bars>0?Bars+"-Ø"+PileCapacity.F(BarDia):"-";}}public string Spiral{get{return Bars>0?"Ø"+PileCapacity.F(SpiralDia)+" spiral @ "+PileCapacity.F(PitchTop)+(TopZone>0?" (top "+PileCapacity.F(TopZone)+" m), @ "+PileCapacity.F(PitchRest)+" below":""):"-";}}
 public double D,Area,Perimeter,Qs,Qb,qb,Nbase=double.NaN,Lb=double.NaN,Qult,QaSoil,QaStructural,Qa,Weight,Qt,Hu,Ha,My;public string TipLayer="",BaseBasis="",LateralBasis="",Governing="";
 public List<PileLayerResult> Layers=new List<PileLayerResult>();public string StructuralBasis="";public List<string> Checks=new List<string>();
 /* STAAD / RCDC take whole kN: rounded down to 5 kN */
 public double Compression{get{return Floor5(Qa);}}public double Tension{get{return Floor5(Qt);}}public double Shear{get{return Floor5(Ha);}}
 static double Floor5(double v){return double.IsNaN(v)||v<0?0:Math.Floor(v/5.0)*5.0;}}
static class PileCapacity {
 internal static readonly string[] Types={"Bored cast-in-place","Driven precast concrete","Driven precast prestressed concrete"};
 internal static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 const double GammaW=9.81;
 /* the layers as typed: one per line "top bottom soil N gamma cu phi" (soil = clay / sand; blank cu / phi = from N) */
 internal static List<PileLayer> ReadLayers(string text,List<string> problems){var list=new List<PileLayer>();int row=0;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){row++;var t=raw.Split(new[]{'\t',',',';'},StringSplitOptions.None).Select(x=>x.Trim()).ToArray();if(t.All(x=>x==""))continue;if(t.Length<4){problems.Add("Layer row "+row+": top, bottom, soil and N are needed.");continue;}
   double top,bottom,n;if(!double.TryParse(t[0],NumberStyles.Float,Ci,out top)||!double.TryParse(t[1],NumberStyles.Float,Ci,out bottom)||!double.TryParse(t[3],NumberStyles.Float,Ci,out n)){if(row==1&&!double.TryParse(t[0],NumberStyles.Float,Ci,out top))continue;problems.Add("Layer row "+row+": top, bottom and N must be numbers.");continue;}
   if(bottom<=top){problems.Add("Layer row "+row+": the bottom must be below the top.");continue;}
   string soil=t[2].ToLowerInvariant();bool clay=soil.StartsWith("c")||soil.StartsWith("silt")&&soil.Contains("clay")||soil.Contains("clay");
   Func<int,double> num=i=>{double v;return t.Length>i&&double.TryParse(t[i],NumberStyles.Float,Ci,out v)?v:double.NaN;};
   double g=num(4);list.Add(new PileLayer{Top=top,Bottom=bottom,N=Math.Max(0,n),Gamma=double.IsNaN(g)||g<=0?(clay?18:19):g,Cu=num(5),Phi=num(6),Clay=clay,Name=t[2]});}
  list.Sort((a,b)=>a.Top.CompareTo(b.Top));for(int i=0;i+1<list.Count;i++)if(Math.Abs(list[i].Bottom-list[i+1].Top)>1e-6)problems.Add("Layers "+(i+1)+" and "+(i+2)+": the layers must follow each other without gaps ("+F(list[i].Bottom)+" m / "+F(list[i+1].Top)+" m).");
  return list;}
 internal static List<double> ReadDiameters(string text){var list=new List<double>();foreach(var p in (text??"").Split(new[]{',',';',' ','\t','\n','\r'},StringSplitOptions.RemoveEmptyEntries)){double d;if(double.TryParse(p,NumberStyles.Float,Ci,out d)&&d>0)list.Add(d);}return list.Distinct().OrderBy(x=>x).ToList();}
 internal static string F(double v){return double.IsNaN(v)?"-":v.ToString("0.##",Ci);}
 /* effective vertical stress at depth z below the ground (kPa) */
 internal static double SigmaV(List<PileLayer> layers,double z,double gwt){double s=0;foreach(var l in layers){if(z<=l.Top)break;double a=l.Top,b=Math.Min(z,l.Bottom);
   if(double.IsNaN(gwt)||b<=gwt)s+=l.Gamma*(b-a);else if(a>=gwt)s+=(l.Gamma-GammaW)*(b-a);else s+=l.Gamma*(gwt-a)+(l.Gamma-GammaW)*(b-gwt);}
  if(z>(layers.Count>0?layers.Last().Bottom:0)){var last=layers.Count>0?layers.Last():null;double g=last==null?18:last.Gamma;double a=layers.Count>0?last.Bottom:0;s+=(double.IsNaN(gwt)||z<=gwt?g:g-GammaW)*(z-a);}return s;}
 const double Pa=101.3;
 /* bored shafts in clay, FHWA-NHI-10-016 Eq. 13-7 / 13-8 */
 internal static double AlphaBored(double cu){double r=cu/Pa;return r<=1.5?0.55:Math.Max(0.45,0.55-0.1*(r-1.5));}
 /* the average SPT N from 10 D above to 4 D below the tip, by the thickness of each layer in that zone (Meyerhof 1976) */
 internal static double AverageN(List<PileLayer> layers,double tip,double D,double from){double a=Math.Max(from,tip-10*D),b=tip+4*D,sum=0,len=0;
  foreach(var l in layers){double x=Math.Max(a,l.Top),y=Math.Min(b,l.Bottom);if(y>x){sum+=l.N*(y-x);len+=y-x;}}
  if(layers.Count>0&&b>layers.Last().Bottom){double x=Math.Max(a,layers.Last().Bottom);if(b>x){sum+=layers.Last().N*(b-x);len+=b-x;}}return len>0?sum/len:double.NaN;}
 internal static double CuOf(PileLayer l){return !double.IsNaN(l.Cu)&&l.Cu>0?l.Cu:6.0*l.N;}
 static double PhiOf(PileLayer l){return !double.IsNaN(l.Phi)&&l.Phi>0?l.Phi:Math.Min(45,27.1+0.3*l.N-0.00054*l.N*l.N);/* Peck, Hanson & Thornburn */}
 internal static PileResult Single(PileInput inp,double dMm){var r=new PileResult{D=dMm};double D=dMm/1000.0;r.Area=Math.PI*D*D/4;r.Perimeter=Math.PI*D;
  double top=inp.CutOff,tip=inp.CutOff+inp.Length;
  foreach(var l in inp.Layers){double a=Math.Max(l.Top,top),b=Math.Min(l.Bottom,tip);if(b<=a+1e-9)continue;var lr=new PileLayerResult{Layer=l,From=a,To=b};double zm=(a+b)/2;lr.SigmaV=SigmaV(inp.Layers,zm,inp.WaterTable);
   lr.Effective=b-a;lr.EffFrom=a;lr.EffTo=b;
   if(l.Clay){double cu=CuOf(l);lr.Cu=cu;double alpha;if(inp.Bored){alpha=AlphaBored(cu);double ea=Math.Max(a,top+1.5),eb=Math.Min(b,tip-D);lr.Effective=Math.Max(0,eb-ea);if(lr.Effective>0){lr.EffFrom=ea;lr.EffTo=eb;}else lr.EffFrom=lr.EffTo=a;
     lr.Basis="clay, bored: α = "+(cu/Pa<=1.5?"0.55 (cu / pa = "+F(cu/Pa)+" <= 1.5)":"0.55 - 0.1 (cu / pa - 1.5) = "+F(alpha)+" (cu / pa = "+F(cu/Pa)+")")+", fs = α cu; "+(lr.Effective<b-a-1e-9?"skin friction over "+F(lr.Effective)+" m of "+F(b-a)+" m (not the top 1.5 m / bottom 1 D)":"full layer")+" (FHWA-NHI-10-016)";}else{double psi=lr.SigmaV>0?cu/lr.SigmaV:1;alpha=psi<=1?0.5/Math.Sqrt(psi):0.5/Math.Pow(psi,0.25);alpha=Math.Min(1.0,alpha);lr.Basis="clay, driven: alpha = "+(psi<=1?"0.5 psi^-0.5":"0.5 psi^-0.25")+", psi = cu / sigma'v = "+F(psi)+" (API)";}
    lr.Alpha=alpha;lr.Fs=alpha*cu;}
   else{if(inp.Bored){double beta=1.5-0.245*Math.Sqrt(zm);beta=Math.Max(0.25,Math.Min(1.2,beta));if(l.N<15)beta*=l.N/15.0;lr.Beta=beta;lr.Fs=Math.Min(200,beta*lr.SigmaV);lr.Basis="sand, bored: beta = 1.5 - 0.245 sqrt(z)"+(l.N<15?" x N/15":"")+", fs = beta sigma'v <= 200 kPa (Reese & O'Neill)";}
    else{lr.Fs=Math.Min(100,2.0*l.N);lr.Basis="sand, driven: fs = 2 N <= 100 kPa (Meyerhof)";}}
   lr.Qs=lr.Fs*r.Perimeter*lr.Effective;r.Layers.Add(lr);}
  r.Qs=r.Layers.Sum(x=>x.Qs);
  /* end bearing at the tip */
  /* the layer below the tip: a tip on a layer boundary (within 1 mm) bears on the lower layer */
  const double tol=0.001;int ti=inp.Layers.FindIndex(l=>l.Top<=tip+tol&&l.Bottom>tip+tol);if(ti<0)ti=inp.Layers.FindIndex(l=>tip>=l.Top-tol&&tip<=l.Bottom+tol);if(ti<0)ti=inp.Layers.Count-1;var tl=ti>=0?inp.Layers[ti]:null;
  if(tl!=null){r.TipLayer=tl.Name;
   if(tl.Clay){double cu=CuOf(tl);r.qb=9*cu;if(inp.Bored)r.qb=Math.Min(r.qb,3830);r.BaseBasis="clay: qb = 9 cu = 9 x "+F(cu)+(inp.Bored?" <= 3830 kPa":"")+" kPa";}
   else if(inp.Bored){r.qb=Math.Min(2900,57.5*Math.Min(50,tl.N));r.BaseBasis="sand, bored: qb = 57.5 N <= 2900 kPa (Reese & O'Neill), N = "+F(tl.N);}
   else{/* Meyerhof: Lb = embedment into the bearing stratum, N averaged near the tip *//* the bearing stratum: consecutive layers of the same soil type down to the tip (two sand layers are one stratum) */int si=ti;while(si>0&&inp.Layers[si-1].Clay==tl.Clay&&Math.Abs(inp.Layers[si-1].Bottom-inp.Layers[si].Top)<tol)si--;
    double Lb=Math.Max(0,tip-Math.Max(inp.Layers[si].Top,top)),N=AverageN(inp.Layers,tip,D,top);if(double.IsNaN(N))N=tl.N;r.Lb=Lb;r.Nbase=N;
    double lim=400*N;r.qb=Math.Min(lim,40*N*Lb/D);r.BaseBasis="sand, driven: qb = 40 N Lb/D = 40 x "+F(N)+" x "+F(Lb)+" / "+F(D)+" <= 400 N = "+F(lim)+" kPa (Meyerhof 1976; Lb = embedment into the bearing layer, N = average from 10 D above to 4 D below the tip)";}}
  r.Qb=r.qb*r.Area;r.Qult=r.Qs+r.Qb;r.QaSoil=r.Qult/inp.FsCompression;
  /* structural: allowable axial compressive strength of deep foundation members, NSCP 2015 Chapter 4 = ACI 318-14 Section 13.4, Table 13.4.1.1
     (owner, 29 November 2026: "ACI 318"): uncased cast-in-place 0.30 fc' Ag + 0.4 fy As; precast nonprestressed 0.33 fc' Ag + 0.4 fy As; precast
     prestressed (0.33 fc' - 0.27 fpc) Ag (the same values as the UBC 1997 Chapter 18 pile provisions of NSCP Chapter 3) */
  if(!inp.Prestressed)Rebar(inp,r,D);double As=inp.Prestressed?inp.SteelRatio*r.Area:r.AsProvided/1e6;
  if(inp.Prestressed){double fc=Math.Max(0,0.33*inp.Fc-0.27*inp.Fpc);r.QaStructural=fc*r.Area*1000;r.StructuralBasis="precast prestressed (ACI 318-14 Table 13.4.1.1): (0.33 fc' - 0.27 fpc) Ag = (0.33 x "+F(inp.Fc)+" - 0.27 x "+F(inp.Fpc)+") x "+F(r.Area)+" m²";}
  else{double k=inp.Bored?0.30:0.33;r.QaStructural=(k*inp.Fc*r.Area+0.4*inp.Fy*As)*1000;r.StructuralBasis=(inp.Bored?"uncased cast-in-place":"precast nonprestressed")+" (ACI 318-14 Table 13.4.1.1): "+F(k)+" fc' Ag + 0.4 fy As = "+F(k)+" x "+F(inp.Fc)+" x "+F(r.Area)+" + 0.4 x "+F(inp.Fy)+" x "+F(As)+" (m², MPa)";}
  /* minimum requirements of the same provisions (Seismic Zone 4); the Zone 4 minimum steel is now provided by the bars chosen (Rebar) */
  if(inp.Bored&&inp.Length>30*D)r.Checks.Add("uncased cast-in-place pile longer than 30 D ("+F(inp.Length)+" m > "+F(30*D)+" m)");
  if(inp.Prestressed&&inp.Fpc<=0)r.Checks.Add("enter the effective prestress fpc");
  r.Qa=Math.Min(r.QaSoil,r.QaStructural);r.Governing=r.QaSoil<=r.QaStructural?"soil":"pile structure";
  /* tension: skin friction / FSt + effective pile weight */
  double wetLen=double.IsNaN(inp.WaterTable)?0:Math.Max(0,tip-Math.Max(top,inp.WaterTable)),dry=inp.Length-wetLen;r.Weight=r.Area*(dry*inp.ConcreteUnit+wetLen*(inp.ConcreteUnit-GammaW));r.Qt=r.Qs/inp.FsTension+r.Weight;
  /* lateral: Broms with the soil at the pile head */
  r.My=MyOf(inp,D,As);var head=inp.Layers.FirstOrDefault(l=>top+1e-9>=l.Top&&top<l.Bottom)??inp.Layers.FirstOrDefault();
  if(head!=null){double e=inp.HeadEccentricity,Lp=inp.Length;
   if(head.Clay){double cu=CuOf(head),f9=9*cu*D;/* short pile *//* short pile: fixed head Hu = 9 cu D (L - 1.5D); free head from the moment balance */double hShort=inp.FixedHead?f9*Math.Max(0,Lp-1.5*D):BromsFreeShortClay(cu,D,Lp,e);
     double hLong=BromsLongClay(cu,D,r.My,e,inp.FixedHead);r.Hu=Math.Max(0,Math.Min(hShort,hLong));r.LateralBasis="Broms, cohesive (cu = "+F(cu)+" kPa), "+(inp.FixedHead?"fixed":"free")+" head: short pile "+F(hShort)+" kN, long pile (My = "+F(r.My)+" kN·m) "+F(hLong)+" kN";}
   else{double phi=PhiOf(head),kp=Math.Pow(Math.Tan((45+phi/2)*Math.PI/180),2),g=SigmaV(inp.Layers,top+1,inp.WaterTable)-SigmaV(inp.Layers,top,inp.WaterTable);if(g<=0)g=head.Gamma;
     double hShort=inp.FixedHead?1.5*g*D*Lp*Lp*kp:0.5*g*D*Lp*Lp*Lp*kp/(e+Lp);double hLong=BromsLongSand(g,D,kp,r.My,e,inp.FixedHead);r.Hu=Math.Max(0,Math.Min(hShort,hLong));
     r.LateralBasis="Broms, cohesionless (phi = "+F(phi)+"°, Kp = "+F(kp)+", gamma' = "+F(g)+" kN/m³), "+(inp.FixedHead?"fixed":"free")+" head: short pile "+F(hShort)+" kN, long pile (My = "+F(r.My)+" kN·m) "+F(hLong)+" kN";}}
  r.Ha=r.Hu/inp.FsLateral;return r;}
 /* free-head short pile in clay: H (e + 1.5D + 0.5 f) = 2.25 D g² cu ... solved with f = H / (9 cu D), g = L - 1.5D - f */
 static double BromsFreeShortClay(double cu,double D,double L,double e){double lo=0,hi=9*cu*D*Math.Max(0.01,L);for(int i=0;i<80;i++){double h=(lo+hi)/2,f=h/(9*cu*D),g=L-1.5*D-f;if(g<0){hi=h;continue;}double mmax=h*(e+1.5*D+0.5*f),mres=2.25*D*g*g*cu;if(mmax<mres)lo=h;else hi=h;}return lo;}
 static double BromsLongClay(double cu,double D,double My,double e,bool fixedHead){/* fixed: 2 My = H (1.5D + 0.5 f); free: My = H (e + 1.5D + 0.5 f), f = H / (9 cu D) */double lo=0,hi=1e7;for(int i=0;i<100;i++){double h=(lo+hi)/2,f=h/(9*cu*D),m=fixedHead?h*(1.5*D+0.5*f)/2:h*(e+1.5*D+0.5*f);if(m<My)lo=h;else hi=h;}return lo;}
 static double BromsLongSand(double g,double D,double kp,double My,double e,bool fixedHead){/* f = 0.82 sqrt(H / (D kp g)); fixed: 2 My = H (e + 0.67 f); free: My = H (e + 0.67 f) */double lo=0,hi=1e7;for(int i=0;i<100;i++){double h=(lo+hi)/2,f=0.82*Math.Sqrt(h/(D*kp*g)),m=fixedHead?h*(e+0.67*f)/2:h*(e+0.67*f);if(m<My)lo=h;else hi=h;}return lo;}
 /* yield moment of a circular RC pile, steel ratio rho spread around the perimeter: My ~ As fy (0.8 x 0.75 D) ... the bars about 0.375 D from the centre, half in tension */
 internal static double MyOf(PileInput inp,double D){return MyOf(inp,D,inp.SteelRatio*Math.PI*D*D/4);}
 internal static double MyOf(PileInput inp,double D,double As){return 0.5*As*inp.Fy*1000*0.75*D*0.9;}
 /* pile reinforcement (NSCP 2015 / ACI 318-14): longitudinal ρ = max(the input ρ, Zone 4 minimum 0.5 % cast-in-place / 1 % precast (418.13.4)), at least 6 bars
    (spiral, 410.7.3.1), clear spacing >= max(1.5 db, 40 mm) (425.2.3) - a larger bar when they do not fit; spiral: volumetric ratio
    ρs >= 0.12 fc'/fyt (pile spirals, UBC 1997 1809.5 as carried by the NSCP pile provisions; the column formula 0.45 (Ag/Ach - 1) is not used for piles), pitch <= min(6 db, 150 mm, D/4) and >= 25 mm clear over the top 3 D below the cap
    (Zone 4, 418.13.4); below it pitch <= min(16 db, 300 mm). The longitudinal bars run the full length and are developed into the cap. */
 internal static readonly double[] BarSizes={16,20,25,28,32,36};
 internal static void Rebar(PileInput inp,PileResult r,double D){double Dm=D*1000,Ag=r.Area*1e6,need=inp.Zone4?(inp.Bored?0.005:0.01):0.005;double rho=Math.Max(inp.SteelRatio,need);
  double cover=inp.Cover>0?inp.Cover:75,dt=inp.SpiralDia>0?inp.SpiralDia:10;var sizes=BarSizes.Where(b=>b>=inp.BarDia-1e-9).DefaultIfEmpty(inp.BarDia).ToList();
  foreach(var db in sizes){double ab=Math.PI*db*db/4;int n=Math.Max(6,(int)Math.Ceiling(rho*Ag/ab-1e-9));double rc=Dm/2-cover-dt-db/2;double clear=2*Math.PI*rc/n-db;r.Bars=n;r.BarDia=db;r.AsProvided=n*ab;r.ClearSpacing=clear;if(clear>=Math.Max(1.5*db,40))break;}
  r.RhoL=r.AsProvided/Ag;double Dc=Dm-2*cover,Ach=Math.PI*Dc*Dc/4,fyt=inp.Fy;
  for(int k=0;k<3;k++){double asp=Math.PI*dt*dt/4;r.RhoSReq=0.12*inp.Fc/fyt;double sReq=4*asp/(Dc*r.RhoSReq);
   /* spacings in 25 mm steps (owner, 2 December 2026: "by 25mm ang spacing") */double sTop=Math.Floor(Math.Min(sReq,Math.Min(6*r.BarDia,Math.Min(150,Dm/4)))/25)*25;if(sTop-dt>=25||k==2){r.SpiralDia=dt;r.PitchTop=sTop;r.RhoS=4*asp/(Dc*sTop);break;}dt=dt<12?12:16;}
  r.PitchRest=Math.Floor(Math.Min(16*r.BarDia,300)/25)*25;r.TopZone=inp.Zone4?3*D:0;if(!inp.Zone4)r.PitchTop=r.PitchRest;
  r.RebarBasis="ρ = max(input "+F(inp.SteelRatio*100)+" %, minimum "+F(need*100)+" %) = "+F(rho*100)+" %: As ≥ "+F(rho*Ag)+" mm² → "+r.Bars+"-Ø"+F(r.BarDia)+" = "+F(r.AsProvided)+" mm² (ρ = "+F(r.RhoL*100)+" %), clear spacing "+F(r.ClearSpacing)+" mm";}
 internal static List<PileResult> All(PileInput inp){return inp.Diameters.Select(d=>inp.AutoLength?Required(inp,d):Tag(Single(inp,d),inp.Length)).ToList();}
 static PileResult Tag(PileResult r,double L){r.Length=L;return r;}
 /* the length from the borehole: the tip goes into the first competent bearing layer below the cut-off - SPT N >= 50 (refusal), else N >= 30 - embedded
    max(3 D, 1.5 m) into it (kept inside the layers given); with no such layer the pile goes to the bottom of the borehole less 1 m. The bearing layer and
    the reason are reported. */
 internal static PileResult Required(PileInput inp,double d){double D=d/1000,cut=inp.CutOff,max=inp.Layers.Count==0?0:inp.Layers.Last().Bottom;string why;double tip=BearingTip(inp,D,out why);
  double L=Math.Max(0.5,Math.Round((tip-cut)*2,MidpointRounding.AwayFromZero)/2);if(cut+L>max)L=Math.Floor((max-cut)*2)/2;var r=Single(PileFigures.WithLength(inp,L),d);r.Length=L;r.LengthBasis=why;return r;}
 internal static double BearingTip(PileInput inp,double D,out string why){double cut=inp.CutOff,max=inp.Layers.Count==0?cut+1:inp.Layers.Last().Bottom;double emb=Math.Max(3*D,1.5);
  foreach(double n in new[]{50.0,30.0}){var l=inp.Layers.FirstOrDefault(x=>x.Bottom>cut+0.5&&x.N>=n);if(l==null)continue;double start=Math.Max(l.Top,cut+0.5);
   why="tip in "+l.Name+" (N "+F(l.N)+(n>=50?", refusal":"")+") from "+F(start)+" m, embedded max(3 D, 1.5 m) = "+F(emb)+" m";return Math.Min(start+emb,max);}
  why="no layer with N >= 30 in the borehole: tip at the bottom of the borehole less 1 m";return Math.Max(cut+0.5,max-1);}
}
}
