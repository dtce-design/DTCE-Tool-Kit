using System;using System.Linq;using System.Collections.Generic;using System.Globalization;using System.Text;
namespace BeamScheduleFormatter {
class PurlinProperties {
 public double Area,Ix,Iy,Ixy,Sx,Sy,Xbar,Ybar;public bool Verified;public readonly List<double[]> Points=new List<double[]>();
 public static PurlinProperties Calculate(SteelProfile p){if(p==null||p.Kind!="Purlin")throw new Exception("Choose a purlin profile.");double h=p.H,b=p.B,c=p.Lip,t=p.T;SteelWeight.Positive(h,b,c,t);if(h<=2*c||b<=2*t||c<=t)throw new Exception("Section dimensions do not fit.");bool z=p.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase);var rectangles=new List<double[]>();if(!z){rectangles.Add(new[]{0.0,0.0,t,h});rectangles.Add(new[]{t,0.0,b-t,t});rectangles.Add(new[]{t,h-t,b-t,t});rectangles.Add(new[]{b-t,t,t,c-t});rectangles.Add(new[]{b-t,h-c,t,c-t});}else{rectangles.Add(new[]{-t/2,0.0,t,h});rectangles.Add(new[]{t/2,h-t,b-t,t});rectangles.Add(new[]{-b+t/2,0.0,b-t,t});rectangles.Add(new[]{b-1.5*t,h-c,t,c-t});rectangles.Add(new[]{-b+t/2,t,t,c-t});}
  var result=new PurlinProperties();result.Area=rectangles.Sum(r=>r[2]*r[3]);result.Xbar=rectangles.Sum(r=>r[2]*r[3]*(r[0]+r[2]/2))/result.Area;result.Ybar=rectangles.Sum(r=>r[2]*r[3]*(r[1]+r[3]/2))/result.Area;
  foreach(var r in rectangles){double a=r[2]*r[3],x=r[0]+r[2]/2-result.Xbar,y=r[1]+r[3]/2-result.Ybar;result.Ix+=r[2]*Math.Pow(r[3],3)/12+a*y*y;result.Iy+=r[3]*Math.Pow(r[2],3)/12+a*x*x;result.Ixy+=a*x*y;foreach(double px in new[]{r[0],r[0]+r[2]})foreach(double py in new[]{r[1],r[1]+r[3]})result.Points.Add(new[]{px-result.Xbar,py-result.Ybar});}
  result.Sx=result.Ix/result.Points.Max(a=>Math.Abs(a[1]));result.Sy=result.Iy/result.Points.Max(a=>Math.Abs(a[0]));return result;
 }
 public void Validate(){SteelWeight.Positive(Area,Ix,Iy,Sx,Sy);if(double.IsNaN(Ixy)||double.IsInfinity(Ixy)||Ix*Iy-Ixy*Ixy<=0)throw new Exception("Section inertia matrix must be positive definite.");}
}
class PurlinDesignInput {
 public SteelProfile Profile;public PurlinProperties Properties;public string Name="Purlin",Support="Simply supported",Ceiling="Not supporting ceiling";public int SagRods;public double Span=5,Spacing=.4,Angle=13,Fy=248,E=200000,Dead=.35,Live=1,WindPressure=0,WindSuction=0;/* how the linked wind values were found (label|calculation per line), empty when typed */public string WindBasis="";public bool AlternateIncrease=true;
 /* roof live load Lr from NSCP 2015 Table 205-3 (roof slope row, tributary area span x spacing on the horizontal projection) instead of the typed Live (owner, 4 December 2026: "Lr from Table 205-3") */
 public bool LiveFromTable;
 /* roof sheeting through-fastened to the top flange (R-factor method for uplift, AISI S100 D6.1.1); false = uplift flexure not checked */
 public bool ThroughFastened=true;
 /* support connection (owner, 6 December 2026): angle cleat on the rafter, purlin web bolted with A307 machine bolts; designed automatically,
    each choice may be fixed ("Automatic" / 0 = chosen by the app) */
 public bool DesignCleat=true;public string CleatAngle="Automatic";public double CleatBolt,CleatLength,CleatFy=248,CleatFu=400,PurlinFu=360;public int CleatBolts;
 /* v16.3.10 (owner: "Design if bolts or weld"; "edi bolt, as standard. Pero lagay mo pa din option"): purlin web to the cleat with machine bolts
    (standard, default) or fillet welds - a simple (pinned) support either way, it carries Rn and Rt only. The cleat sits on a rafter or on a
    truss top chord ("yung top chord pwedeng rafter or truss"): width / thickness / Fu of the flange or legs it is welded to (0 = not given) */
 internal static readonly string[] Connections={"Machine bolts (A307, standard)","Fillet welds"};internal static readonly string[] SupportMembers={"Rafter (steel beam)","Truss top chord (single member)","Truss top chord (double angle bar)"};
 public string Connection=Connections[0],SupportMember=SupportMembers[0];public double SupportWidth,SupportT,SupportFu=400;
 public bool Welded{get{return Connection==Connections[1];}}public bool OnTruss{get{return SupportMember!=SupportMembers[0];}}public bool OnDoubleAngle{get{return SupportMember==SupportMembers[2];}}
 /* double angle top chord ("pwedeng double angle bar din ang top chord"): the angles back to back with the gusset gap between them; the cleat sits on
    their horizontal legs, its end welds on the legs */
 public string ChordAngle="";public double ChordGap=10;
 internal SteelProfile ChordProfile{get{return OnDoubleAngle&&!string.IsNullOrEmpty(ChordAngle)?SteelCatalog.Find(ChordAngle):null;}}
 /* width across the purlin available for the cleat and the thickness / Fu the cleat is welded to (0 = not given) */
 internal double SeatWidth{get{var a=ChordProfile;return a!=null?2*a.B+ChordGap:SupportWidth;}}
 internal double SeatT{get{var a=ChordProfile;return a!=null?a.T:SupportT;}}
 /* laps of a continuous purlin (owner: "If tuloy tuloy dapat chineck mo yung splicing ng purlins at location niya"): the pieces lap over every interior
    support, LapLength each side of the support (mm, 0 = automatic), LapBolts per lap end (0 = automatic), purlin stock length in m */
 public double LapLength,StockLength=6;public int LapBolts;
 internal PurlinDesignInput Copy(){return (PurlinDesignInput)MemberwiseClone();}
 /* sag rods (or bridging) fixed so that they also hold the bottom (free) flange laterally: brace points for the free flange in compression */
 public bool SagRodsBraceFreeFlange;
 /* sag rod design (owner, 7 December 2026: "may design ka din ba ng size ng sagrod? tapos detail connection niya?"): purlins on one roof side served by
    one rod line, rod steel */
 public int SagRodPurlins=8;public double SagRodFy=248,SagRodFu=400;
 /* overhang (cantilever) past the end support of a simple or continuous purlin (m, 0 = none), at both ends or one end (owner, 6 December 2026:
    "pwede din magka cantilever yung purlins, kasama sa continuous ... at simple span") */
 public double Overhang;public string OverhangAt="Both ends";internal static readonly string[] OverhangSides={"None","Both ends","One end"};
 public double Cl{get{return Support!="Cantilever"&&OverhangAt!=OverhangSides[0]&&Overhang>0?Overhang:0;}}public double Cr{get{return OverhangAt==OverhangSides[1]?Cl:0;}}
 /* analysed as a beam over its supports (continuous spans or a span with overhangs) */
 public bool BeamModel{get{return Continuous||Cl>0;}}
 internal static readonly string[] Supports={"Simply supported","Continuous - 2 equal spans","Continuous - 3 equal spans","Continuous - 4 or more equal spans","Cantilever","Continuous - purlin line (spans typed)"};
 /* purlin line (owner, 6 December 2026: "section na may maraming support ... ikaw na bahala, gawan mo ng splicing plan"): spans typed in order
    ("6, 6, 5.5" or "3@6, 5.5"); splices Automatic (fewest splices the stock allows, added where a support needs the lap) or at every interior support */
 public string SpanList="";public string Splices="Automatic";internal static readonly string[] SpliceModes={"Automatic","At every interior support"};
 /* supports with a splice (lap / sleeve), planned by PurlinLaps.Plan; null = every interior support */
 internal bool[] SpliceAt;internal string[] SpliceWhy;
 /* splice type of a continuous purlin: standard (Z lapped / C sleeved at the supports) or splice plates in the span, in the splicing zone near
    the inflection point (owner, 6 December 2026: "Edi hindi sa support ang splicing"; "Parang sa beam splicing zone?") */
 public string SpliceType="Lap / sleeve at the supports (standard)";internal static readonly string[] SpliceTypes={"Lap / sleeve at the supports (standard)","Splice plates in the span (splicing zone)"};
 public bool PlateSplice{get{return Continuous&&SpliceType==SpliceTypes[1];}}
 public bool IsLine{get{return Support==Supports[5];}}
 public double[] SpanLengths{get{if(IsLine){var l=BeamLine.ParseSpans(SpanList);if(l.Count>0)return l.ToArray();}return Enumerable.Repeat(Span,Spans).ToArray();}}
 internal BeamLine Line(){return BeamLine.FromSpans(SpanLengths,Cl,Cr);}
 internal bool[] LappedSupports(){int n=Spans;var r=new bool[n+1];if(!Continuous||PlateSplice)return r;for(int q=1;q<n;q++)r[q]=SpliceAt==null||SpliceAt.Length!=n+1||SpliceAt[q];return r;}
 /* number of equal spans of a continuous purlin (4 or more analysed as 4: the end spans and first interior supports govern); 1 otherwise */
 public int Spans{get{if(IsLine){var l=BeamLine.ParseSpans(SpanList);return Math.Max(1,l.Count);}return Support==Supports[1]?2:Support==Supports[2]?3:Support==Supports[3]?4:1;}}
 public bool Continuous{get{return Spans>1;}}
 /* standard continuity: Z purlins lapped (nested) over the supports, C purlins sleeved (butted at the support, a short sleeve of the same C bolted back to back) */
 public bool Sleeved{get{return Continuous&&!PlateSplice&&Profile!=null&&!Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase);}}
 public void Validate(){if(IsLine){var l=BeamLine.ParseSpans(SpanList);if(l.Count<1||l.Count>60||l.Any(v=>!(v>0)||v>30))throw new Exception("Type the spans of the purlin line in order, e.g. 6, 6, 5.5 or 3@6 (1 to 60 spans, each up to 30 m).");Span=l.Max();}if(!SpliceModes.Contains(Splices))Splices=SpliceModes[0];if(!SpliceTypes.Contains(SpliceType))SpliceType=SpliceTypes[0];if(Profile==null||Profile.Kind!="Purlin"||Properties==null)throw new Exception("Choose a profile and section properties.");Properties.Validate();SteelWeight.Positive(Span,Spacing,Fy,E);if(Span>100||Spacing>20||Fy>1000||E<10000||E>500000||double.IsNaN(Angle)||double.IsInfinity(Angle)||Angle<0||Angle>=90||SagRods<0||SagRods>2)throw new Exception("Check span, spacing, material, roof angle and sag rods (0-2).");foreach(double v in new[]{Dead,Live,WindPressure,WindSuction})if(double.IsNaN(v)||double.IsInfinity(v)||Math.Abs(v)>1000)throw new Exception("Check finite loads in kPa.");if(Dead<0||Live<0)throw new Exception("Dead and live area loads must be nonnegative.");if(!Supports.Contains(Support)||!new[]{"Not supporting ceiling","Supporting nonplaster ceiling","Supporting plaster ceiling"}.Contains(Ceiling))throw new Exception("Choose support and ceiling type.");if(DesignCleat&&(PurlinFu<=0||CleatFy<=0||CleatFu<=0||PurlinFu>2000||CleatFu>2000||CleatLength<0||CleatBolts<0||CleatBolts>6))throw new Exception("Check the cleat inputs (Fu, Fy, length, bolts).");if(SupportWidth<0||SupportT<0||SupportFu<0||SupportT>100||LapLength<0||LapBolts<0||LapBolts>6||ChordGap<0||ChordGap>60||(OnDoubleAngle&&ChordProfile==null)||!(StockLength>0)||StockLength>30||!Connections.Contains(Connection)||!SupportMembers.Contains(SupportMember))throw new Exception("Check the support member, the laps and the purlin stock length.");if(double.IsNaN(Overhang)||Overhang<0||Overhang>Span||!OverhangSides.Contains(OverhangAt))throw new Exception("Check the overhang (0 to the span length).");}
}
class PurlinLoadCase {public string Name;public bool Alternate,Uplift,Unchecked;public double Normal,Tangential,Mx,My,Ratio,Fbx,Fby;/* roof live part of Normal / Tangential (patterned on continuous spans) */public double Xl,Yl;public readonly List<PurlinRegion> Regions=new List<PurlinRegion>();}
class PurlinDesignResult {
 public readonly List<PurlinLoadCase> Cases=new List<PurlinLoadCase>();public double Dx,Dy,Lx,Ly,Fbx,Fby,Cx,Cy,Basic,Alternate,LiveDeflection,TotalDeflection,LiveLimit,TotalLimit;
 /* v16.1.20: Lr used (Table 205-3 or typed), its row and tributary area; wind line loads as used (pressure toward the roof >= 0, suction away <= 0);
    wind deflection (0.42 x C&C, Table 107-1 S or W column); effective / gross strong-axis inertia at the service stress of each deflection check;
    weak-axis deflection coefficient and span between the sag rods */
 public double Lr,LrArea,Wp,Ws,WindDeflection,WindLimit,IeLive=1,IeTotal=1,IeWind=1,Kn,Kt,TangentialSpan;public int LrRow;public bool SuctionSignFixed,PressureSignFixed;
 /* AISI S100 ASD: Omega_b; R of the uplift R-factor method (through-fastened sheeting) and the allowable stress it gives; why the method does not apply */
 public double Omega=1.67,R,FbUplift;public bool RApplies;public readonly List<string> RLimits=new List<string>();
 /* AISI S100 B2.1 / B2.3 / B3.1 effective section for strong-axis bending (stress f = Fy at the compression flange): slenderness lambda,
    effective width factor rho of the compression flange and the web, approximate Se and Se / S (applied to Ma = Se Fy / Omega_b) */
 public double FlangeK,FlangeW,FlangeLambda,FlangeRho=1,WebK=24,WebW,WebF,WebLambda,WebRho=1,WebBe1,WebBe2,WebIneffective,Se,SeRatio=1;public bool FlangeStiffened=true;
 /* limit states the sheet does not compute (always listed in the report) */
 public readonly List<string> NotChecked=new List<string>();
 /* continuous spans: coefficients under the full uniform load (sagging, support hogging) and the deflection coefficients of each check */
 public int Spans=1;public double CposFull,CnegFull,KnLive,KnTotal,KnWind,KtLive,KtTotal,KtWind,RContinuous;
 /* shear (AISI S100 C3.2.1) and bending with shear at the supports (C3.3.1) */
 public double V,Vn,Va,ShearRatio,CombinedRatio,CombinedM,CombinedV;public string ShearDetail="",ShearCase="",CombinedCase="";
 /* forces at the supports: per purlin end (bolts) and per cleat (cleat leg, weld) of every load case */
 public readonly List<PurlinSupportForce> SupportForces=new List<PurlinSupportForce>(),CleatForces=new List<PurlinSupportForce>();
 public PurlinCleatDesign Cleat;
 /* B4 lip, C3.1.4 distortional buckling, C3.4 web crippling, sag rods (PurlinChecks) */
 public PurlinLipCheck Lip;public PurlinDistortional Dist;public PurlinCrippling Crip;public PurlinSagRod Rod;
 /* laps of a continuous purlin: lap-end bolt force (ASD, already divided by the 1/3 increase where it applies), governing support moment */
 public double[] SupportRatio=new double[0];public PurlinLapDesign Lap;public double LapP,LapMsup,LapEndM,LapEndV,LapEndRatio;public string LapPCase="",LapEndCase="";
 public bool ShearOk{get{return ShearRatio<=1+1e-9&&CombinedRatio<=1+1e-9;}}
 /* listed flexure / deflection checks within their limits; this is not a complete member design (see NotChecked) */
 public bool WithinWorkbookChecks{get{return Basic<=1&&Alternate<=1&&LiveDeflection<=LiveLimit&&TotalDeflection<=TotalLimit&&WindDeflection<=WindLimit;}}
 /* every load case had a flexural strength the sheet can compute (no unbraced compression flange outside the R-factor method) */
 public bool FlexureComplete{get{return Cases.All(c=>!c.Unchecked);}}
 /* what may be shown as a pass (on screen and in the report): listed checks within their limits AND every case's flexure computed */
 public bool Passes{get{return WithinWorkbookChecks&&FlexureComplete&&ShearOk&&(Cleat==null||Cleat.Ok)&&(Lap==null||Lap.Ok)&&(Dist==null||Dist.Ok)&&(Rod==null||Rod.Ok)&&(Crip==null||!Crip.Applies||Crip.RatioEnd<=1+1e-9&&Crip.RatioInt<=1+1e-9&&Crip.Combined<=1+1e-9);}}
}
class PurlinRecommendation {public SteelProfile Profile;public double Spacing;public bool Found,Reduced;
 public string Text(double typed){if(!Found)return "No "+(typed>0?"catalogue size passes even at half the spacing: add supports or shorten the spans":"size passes");
  return "Recommended for the whole purlin line: "+Profile.Name+" at "+Spacing.ToString("0.###",CultureInfo.InvariantCulture)+" m spacing (one size, one spacing; cleat and splices designed for it)"+(Reduced?" - no size passes at "+typed.ToString("0.###",CultureInfo.InvariantCulture)+" m":"");}}
static class PurlinDesigner {
 internal const double Omega=1.67,Omega13=1.3;
 /* Table 107-1 note: the wind load for the deflection limits may be taken as 0.42 times the components and cladding loads (strength-level wind) */
 internal const double WindDeflectionFactor=0.42;
 /* NSCP 2015 Chapter 5 (cold-formed steel: AISI S100) ASD flexure; NSCP 2015 203.4.1 basic ASD combinations carry no allowable stress
    increase; only the alternate basic combinations of 203.4.2 with wind (D + L + 0.6 omega W, omega = 1.3; 2/3 D where dead load counteracts wind)
    may take the one-third increase (AlternateIncrease) */
 public static PurlinDesignResult Calculate(PurlinDesignInput input){input.Validate();
  if(!input.Continuous||input.LapLength>0||input.PlateSplice)return Planned(input);
  /* automatic lap: the shortest of the candidate laps that passes the hogging check and the lap bolts; else the one closest to passing */
  PurlinDesignResult best=null;double bestScore=double.MaxValue;
  foreach(var a in PurlinLaps.Candidates(input.Span)){var c=input.Copy();c.LapLength=a;var r=Planned(c);r.Lap.Auto=true;r.Lap.Choice="lap length automatic"+(r.Lap.Choice.Length>0?"; "+r.Lap.Choice:"");double score=Math.Max(r.Lap.Worst,r.Cases.SelectMany(q=>q.Regions).Where(q=>q.Kind=="support").Select(q=>q.Ratio).DefaultIfEmpty(0).Max());
   if(score<=1+1e-9)return r;if(score<bestScore||best==null){best=r;bestScore=score;}}
  return best;}
 /* purlin line: the splicing plan (PurlinLaps.Plan) - fewest splices the stock length allows, then a splice added at each support whose hogging
    fails without the lap (worst first, analysis repeated); "At every interior support" splices them all. The end distance of the lap bolts is
    estimated first (1.5 x M16) and the plan repeated with the designed one. */
 /* one size and one spacing for the whole purlin line (owner, 6 December 2026: "ang reco isang size at spacing lang ng purlin"): the lightest
    catalogue purlin of the same shape (C or Z) that passes every check of every span at the typed spacing; when none does, the largest spacing
    (50 mm steps, down to half) at which one passes, with the lightest that does. A suggestion: the sheet still checks the chosen profile. */
 public static PurlinRecommendation Recommend(PurlinDesignInput input){input.Validate();bool z=input.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase);
  var list=SteelCatalog.Profiles.Where(q=>q.Kind=="Purlin"&&q.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase)==z).OrderBy(q=>q.KgM).ThenBy(q=>q.H).ToList();
  Func<SteelProfile,double,bool> passes=(q,sp)=>{try{var c=input.Copy();c.Profile=q;c.Properties=PurlinProperties.Calculate(q);c.Spacing=sp;c.SpliceAt=null;c.SpliceWhy=null;/* the connection and splices follow the size: automatic */c.CleatAngle="Automatic";c.CleatBolt=0;c.CleatBolts=0;c.CleatLength=0;c.LapLength=0;c.LapBolts=0;return Calculate(c).Passes;}catch{return false;}};
  foreach(var q in list)if(passes(q,input.Spacing))return new PurlinRecommendation{Profile=q,Spacing=input.Spacing,Found=true};
  var heavy=list.Last();
  for(double sp=Math.Floor(input.Spacing*20-1e-9)/20;sp>=Math.Max(.1,input.Spacing/2)-1e-9;sp-=.05){if(!passes(heavy,sp))continue;foreach(var q in list)if(passes(q,sp))return new PurlinRecommendation{Profile=q,Spacing=Math.Round(sp,3),Found=true,Reduced=true};}
  return new PurlinRecommendation{Spacing=input.Spacing};}
 static PurlinDesignResult Planned(PurlinDesignInput input){if(!input.IsLine||!input.Continuous||input.PlateSplice){input.SpliceAt=null;input.SpliceWhy=null;return Core(input);}
  int n=input.Spans;var x=input.Line().X;double a=input.LapLength/1000,e=PurlinCleat.Up5(1.5*16)/1000;bool every=input.Splices==PurlinDesignInput.SpliceModes[1];
  var force=new bool[n+1];var reason=new string[n+1];if(every)for(int q=1;q<n;q++){force[q]=true;reason[q]="every interior support (chosen)";}
  PurlinDesignResult r=null;
  for(int it=0;it<n+4;it++){var at=every?(bool[])force.Clone():PurlinLaps.Plan(x,input.Cl,input.Cr,input.StockLength,input.Sleeved,a,e,force);
   var why=new string[n+1];for(int q=1;q<n;q++)why[q]=!at[q]?"":force[q]?reason[q]:"stock length "+input.StockLength.ToString("0.###",CultureInfo.InvariantCulture)+" m (the piece cannot run further)";
   input.SpliceAt=at;input.SpliceWhy=why;r=Core(input);if(every)break;bool changed=false;
   if(r.Lap!=null&&r.Lap.EndDist/1000>e+1e-9){e=r.Lap.EndDist/1000;changed=true;}
   int worst=-1;double wr=1+1e-9;for(int q=1;q<n;q++)if(!at[q]&&r.SupportRatio[q]>wr){wr=r.SupportRatio[q];worst=q;}
   if(worst>0){force[worst]=true;reason[worst]="hogging at the support (ratio "+wr.ToString("0.00",CultureInfo.InvariantCulture)+" without a splice) needs the "+(input.Sleeved?"sleeve":"lap");changed=true;}
   if(!changed)break;}
  return r;}
 static PurlinDesignResult Core(PurlinDesignInput input){var p=input.Properties;double angle=input.Angle*Math.PI/180;var r=new PurlinDesignResult();r.SupportRatio=new double[input.Spans+1];
  double cos=Math.Cos(angle),sin=Math.Sin(angle);double dead=input.Dead*input.Spacing+input.Profile.KgM*9.81/1000;r.Dx=dead*cos;r.Dy=dead*sin;
  /* roof live load Lr acts on the HORIZONTAL PROJECTION (NSCP 2015 205.4 / Table 205-3): per metre of purlin Lr s cos(theta), so
     normal Lr s cos^2(theta) and along the slope Lr s cos(theta) sin(theta) (the spacing s is measured along the slope). Lr from Table 205-3:
     row by the slope (flat / < 4:12, 4:12 to < 12:12, >= 12:12), tributary area = span x spacing on the horizontal projection */
  r.Lr=input.Live;if(input.LiveFromTable){r.LrArea=(input.IsLine?input.SpanLengths.Min():input.Span)*input.Spacing*cos;/* purlin line: the shortest span (smallest area, largest Lr) governs */r.LrRow=RoofLiveLoads.RowOf(Math.Tan(angle));r.Lr=RoofLiveLoads.Lr(r.LrRow,r.LrArea);}
  r.Lx=r.Lr*input.Spacing*cos*cos;r.Ly=r.Lr*input.Spacing*cos*sin;
  /* wind normal to the roof: the pressure case always pushes toward the roof and the suction case always pulls away (uplift), whatever sign was
     typed - a suction typed as a positive magnitude was a downward load before v16.1.20 and the uplift cases were never checked */
  r.PressureSignFixed=input.WindPressure<0;r.SuctionSignFixed=input.WindSuction>0;double wp=Math.Abs(input.WindPressure)*input.Spacing,ws=-Math.Abs(input.WindSuction)*input.Spacing;r.Wp=wp;r.Ws=ws;bool cant=input.Support=="Cantilever";
  r.Cx=cant?.5:.125;
  /* tangential (weak-axis) moment coefficients M = Cy wy L^2 with the sag rods as lateral supports:
     simply supported - 0 rods 1/8; 1 rod at midspan = two-span continuous, support moment w(L/2)^2/8 = wL^2/32; 2 rods at thirds = three
     spans, 0.1 w(L/3)^2 = wL^2/90.
     cantilever - the tip is FREE tangentially (nothing at the tip holds the purlin along the slope), so the last segment cantilevers past the
     outer sag rod: 0 rods wL^2/2; 1 rod at L/2: w(L/2)^2/2 = wL^2/8 = 0.125; 2 rods at L/3, 2L/3: w(L/3)^2/2 = wL^2/18 = 0.0556 (these govern
     over the fixed-end and inner-rod moments - checked with a beam model). Coefficients for a tip restrained along
     the slope (eave strut / tie to the next purlin) are not used. */
  r.Cy=input.BeamModel?0:(cant?new[]{.5,.125,1.0/18}:new[]{.125,.03125,1.0/90})[input.SagRods];
  /* AISI S100 C3.1.1 (ASD): Ma = Se Fy / Omega_b, Omega_b = 1.67, for a compression flange braced by the through-fastened sheeting; Se from the
     effective widths of the compression flange and the web (B2.1, B2.3, B3.1; EffectiveSection), applied as Se / S on the strong axis */
  r.Omega=Omega;r.Fbx=input.Fy/Omega;r.Fby=input.Fy/Omega;EffectiveSection(input,r);
  /* uplift with through-fastened sheeting: R-factor method (AISI S100-12 D6.1.1, Table D6.1.1-1), Ma = R Se Fy / Omega_b. Simple span:
     depth <= 165 mm (6.5 in) C or Z 0.70; 165 < d <= 216 mm (8.5 in) C or Z 0.65; 216 < d <= 292 mm (11.5 in) Z 0.50, C 0.40.
     Continuous span: C 0.60, Z 0.70 - not used (the sheet has simple spans and cantilevers only) */
  bool z=input.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase);
  double d=input.Profile.H,t=input.Profile.T,bf=input.Profile.B,flat=bf-2*t;r.R=input.Continuous?(z?.7:.6):SimpleSpanR(d,z);r.RContinuous=input.Continuous?r.R:0;r.Spans=input.Spans;
  if(cant)r.RLimits.Add("cantilever: the R-factor method covers simple and continuous spans only");
  if(!input.ThroughFastened)r.RLimits.Add("the sheeting is not through-fastened to the top flange");
  if(d>292)r.RLimits.Add("depth "+N(d)+" mm > 292 mm (11.5 in)");
  if(input.Span>10)r.RLimits.Add("span "+N(input.Span)+" m > 10 m (33 ft)");
  if(d/t<60||d/t>170)r.RLimits.Add("depth / thickness "+N(d/t)+" outside 60 to 170");
  if(d/bf<2.8||d/bf>4.5)r.RLimits.Add("depth / flange width "+N(d/bf)+" outside 2.8 to 4.5");
  if(flat/t<16||flat/t>43)r.RLimits.Add("flange flat width / thickness "+N(flat/t)+" outside 16 to 43");
  if(input.Profile.Lip<=t)r.RLimits.Add("flanges without edge-stiffening lips");
  if(input.Fy>414)r.RLimits.Add("Fy "+N(input.Fy)+" MPa > 414 MPa (60 ksi)");
  r.RApplies=r.RLimits.Count==0;r.FbUplift=r.RApplies?r.R*r.Fbx:0;
  Action<string,double,double,bool,double,double> add=(name,x,y,alternate,xl,yl)=>{if(input.BeamModel){var cc=new PurlinLoadCase{Name=name,Normal=x,Tangential=y,Alternate=alternate,Xl=xl,Yl=yl};ContinuousCase(input,r,cc,alternate&&input.AlternateIncrease?4.0/3:1);r.Cases.Add(cc);return;}double mx=r.Cx*x*input.Span*input.Span,my=r.Cy*y*input.Span*input.Span;double factor=alternate&&input.AlternateIncrease?4.0/3:1;
   /* the free (bottom) flange is in compression: simple span under uplift, cantilever under gravity (hogging) */
   bool free=Math.Abs(mx)>1e-12&&(cant?x>0:x<0);bool unchecked_=free&&!r.RApplies;double fbx=(free&&r.RApplies?r.FbUplift:r.Fbx)*r.SeRatio*factor,fby=r.Fby*factor;
   r.Cases.Add(new PurlinLoadCase{Name=name,Normal=x,Tangential=y,Mx=mx,My=my,Alternate=alternate,Uplift=free,Unchecked=unchecked_,Fbx=fbx,Fby=fby,Xl=xl,Yl=yl,Ratio=Interaction(p,mx,my,fbx,fby)});};
  /* 203.4.1 basic ASD (no increase); the sheet's live load is the roof live load Lr (203-11 combines it with wind at 0.75) */
  add("D + Lr",r.Dx+r.Lx,r.Dy+r.Ly,false,r.Lx,r.Ly);add("D + 0.6Wp",r.Dx+.6*wp,r.Dy,false,0,0);add("D + 0.6Ws",r.Dx+.6*ws,r.Dy,false,0,0);add("D + 0.75(Lr + 0.6Wp)",r.Dx+.75*(r.Lx+.6*wp),r.Dy+.75*r.Ly,false,.75*r.Lx,.75*r.Ly);add("D + 0.75(Lr + 0.6Ws)",r.Dx+.75*(r.Lx+.6*ws),r.Dy+.75*r.Ly,false,.75*r.Lx,.75*r.Ly);add("0.6D + 0.6Wp",.6*r.Dx+.6*wp,.6*r.Dy,false,0,0);add("0.6D + 0.6Ws",.6*r.Dx+.6*ws,.6*r.Dy,false,0,0);
  /* 203.4.2 alternate basic ASD with wind, omega = 1.3: D + L + 0.6 omega W, where L is the floor live load - the roof live load is not
     combined with wind there (D + L + Lr is its own combination, the basic D + Lr above, without increase); 2/3 D where dead load counteracts wind */
  double ow=.6*Omega13;add("D + 0.6(1.3)Wp",r.Dx+ow*wp,r.Dy,true,0,0);add("D + 0.6(1.3)Ws",r.Dx+ow*ws,r.Dy,true,0,0);add("2/3D + 0.6(1.3)Ws",2.0/3*r.Dx+ow*ws,2.0/3*r.Dy,true,0,0);
  /* governing load case of each set: every case's interaction already takes its own Mx and My together (v16.1.20; before, the largest Mx
     of one case was added to the largest My of another - a combination that never occurs, over-conservative) */
  r.Basic=r.Cases.Where(c=>!c.Alternate).Select(c=>c.Ratio).DefaultIfEmpty(0).Max();r.Alternate=r.Cases.Where(c=>c.Alternate).Select(c=>c.Ratio).DefaultIfEmpty(0).Max();
  /* deflection (NSCP 2015 Table 107-1): normal to the roof over the full span; along the slope the sag rods support the purlin, so the weak-axis
     deflection is that of the spans between them (simple: 1 rod two-span 1/185, 2 rods three-span 0.0069; cantilever: the tip segment past the outer
     rod with the rotation at the rod, 1 rod 1/4, 2 rods 7/24) - v16.1.20, before the full span was used for both axes. The strong-axis inertia
     is the effective Ie at the service stress of each check (AISI S100 B2.1 procedure I, iterated), not the gross Ix. */
  r.Kn=cant?1.0/8:5.0/384;r.TangentialSpan=input.Span/(input.SagRods+1);r.Kt=(cant?new[]{1.0/8,0.25,7.0/24}:new[]{5.0/384,1.0/185,0.0069})[input.SagRods];
  int ceiling=input.Ceiling=="Supporting plaster ceiling"?0:input.Ceiling=="Supporting nonplaster ceiling"?1:2;int[] liveLimits={360,240,180},totalLimits={240,180,120};r.LiveLimit=input.Span*1000/liveLimits[ceiling];r.TotalLimit=input.Span*1000/totalLimits[ceiling];r.WindLimit=r.LiveLimit;
  r.IeTotal=EffectiveInertia(input,r.Cx*Math.Abs(r.Dx+r.Lx)*input.Span*input.Span);r.IeLive=r.IeTotal;/* the live part sits on top of the dead load: Ie at the D + Lr stress */
  if(input.BeamModel){int n=input.Spans,k=input.SagRods+1;var bl=input.Line();r.KnLive=Kd(bl,0,r.Lx);r.KnTotal=Kd(bl,r.Dx,r.Lx);r.KtLive=Kd(bl,0,r.Ly,k);r.KtTotal=Kd(bl,r.Dy,r.Ly,k);r.Kn=r.KnTotal;r.Kt=r.KtTotal;
   var full=Envelope(bl,1);r.CposFull=full[0];r.CnegFull=full[1];r.Cx=Math.Max(r.CposFull,r.CnegFull);
   double mpos=r.Cases.Count>0?r.Cases[0].Regions.Where(q=>q.Kind=="span").Select(q=>q.M).DefaultIfEmpty(0).Max():0;r.IeTotal=EffectiveInertia(input,Math.Abs(mpos));r.IeLive=r.IeTotal;
   r.LiveDeflection=Deflection(p,r.Lx,r.Ly,input.Span,input.E,r.KnLive,r.TangentialSpan,r.KtLive,r.IeLive);r.TotalDeflection=Deflection(p,r.Dx+r.Lx,r.Dy+r.Ly,input.Span,input.E,r.KnTotal,r.TangentialSpan,r.KtTotal,r.IeTotal);}
  else{
  r.LiveDeflection=Deflection(p,r.Lx,r.Ly,input.Span,input.E,r.Kn,r.TangentialSpan,r.Kt,r.IeLive);r.TotalDeflection=Deflection(p,r.Dx+r.Lx,r.Dy+r.Ly,input.Span,input.E,r.Kn,r.TangentialSpan,r.Kt,r.IeTotal);}
  /* wind (S or W column of Table 107-1, same limit as Lr): W = 0.42 x the components and cladding pressure, normal to the roof */
  double ww=WindDeflectionFactor*Math.Max(Math.Abs(wp),Math.Abs(ws));
  if(input.BeamModel){r.KnWind=Kd(input.Line(),ww,0);r.IeWind=EffectiveInertia(input,r.CposFull*ww*input.Span*input.Span);r.WindDeflection=ww>0?Deflection(p,ww,0,input.Span,input.E,r.KnWind,r.TangentialSpan,r.Kt,r.IeWind):0;}
  else{r.IeWind=EffectiveInertia(input,r.Cx*ww*input.Span*input.Span);r.WindDeflection=ww>0?Deflection(p,ww,0,input.Span,input.E,r.Kn,r.TangentialSpan,r.Kt,r.IeWind):0;}
  Supports(input,r);if(input.DesignCleat)r.Cleat=PurlinCleat.Design(input,r);if(input.Continuous)r.Lap=input.PlateSplice?PurlinPlateSplice.Design(input,r):PurlinLaps.Design(input,r);else if(input.Support==PurlinDesignInput.Supports[0])r.Lap=PurlinLaps.Simple(input,r);
  var unchecked2=r.Cases.Where(c=>c.Unchecked).Select(c=>c.Name).ToList();
  if(unchecked2.Count>0)r.NotChecked.Add("Flexure with the unbraced (free) flange in compression for "+string.Join(", ",unchecked2)+" - lateral-torsional / distortional buckling (AISI S100 C3.1.2, C3.1.4); the R-factor method does not apply ("+string.Join("; ",r.RLimits)+")");
  r.Dist=PurlinChecks.Distortional(input,r);r.Crip=PurlinChecks.Crippling(input,r);r.Rod=PurlinChecks.SagRod(input,r);
  if(r.Dist==null)r.NotChecked.Add("Distortional buckling (C3.1.4): flanges without lips - not covered by the simplified method");
  if(input.SagRods==0)r.NotChecked.Add("Sag rods: none (0 effective sag rods) - the purlin spans the full length along the slope");
  if(input.Continuous)r.NotChecked.Add("Deflection taken with a constant EI (the stiffer laps / splices reduce it)");
  return r;}
 /* continuous purlin (equal spans): every roof live load pattern; sagging regions with the braced (top) flange in compression; hogging over an
    interior support = the free (bottom) flange in compression between the support and the inflection point (lateral-torsional buckling,
    AISI S100 C3.1.2.1, Lb = support to inflection point, Cb from the moment over that length); hogging inside a span (uplift) = free flange
    by the R-factor method for continuous spans (C 0.60, Z 0.70). The weak-axis moment is the continuous beam over the sag rods; the largest
    My is combined with each Mx (conservative). */
 static void ContinuousCase(PurlinDesignInput i,PurlinDesignResult r,PurlinLoadCase c,double factor){var p=i.Properties;int n=i.Spans,k=i.SagRods+1;var line=i.Line();var seg=line.Split(k);double L=i.Span,fbTop=r.Fbx*r.SeRatio*factor,fby=r.Fby*factor;
  double my=0;PurlinRegion pos=null,sup=null,spanUp=null,ohr=null;bool pattern=Math.Abs(c.Xl)>1e-12||Math.Abs(c.Yl)>1e-12;double la=i.LapLength/1000,inner=i.Sleeved?PurlinLaps.SleeveInner:0;var lapped=i.LappedSupports();
  foreach(var pat in line.Patterns()){
   var wy=BeamLine.SplitLoads(line.Loads(c.Tangential-c.Yl,c.Yl,pat),n,k);var msy=seg.SupportMoments(wy);for(int q=0;q<=40*n*k;q++)my=Math.Max(my,Math.Abs(seg.Moment(wy,msy,line.X[n]*q/(40.0*n*k))));my=Math.Max(my,Math.Max(Math.Abs(msy[0]),Math.Abs(msy[n*k])));
   var w=line.Loads(c.Normal-c.Xl,c.Xl,pat);var ms=line.SupportMoments(w,lapped,la,inner);Func<double,double> m=x=>line.Moment(w,ms,x);
   if(la>0)for(int s1=1;s1<n;s1++)if(lapped[s1]){double ms1=Math.Abs(ms[s1]),pp=(i.Sleeved?ms1/Math.Max(.01,la-PurlinLaps.SleeveInner):ms1/(2*la))/factor;if(pp>r.LapP){r.LapP=pp;r.LapMsup=ms1/factor;r.LapPCase=c.Name+", support S"+s1+(factor>1?" (alternate: / 1.33)":"");}}
   double tot=line.End-line.Start;int samples=(int)Math.Ceiling(80*tot/Math.Max(.1,line.Parent.Min()));double[] xs=new double[samples+1],mv=new double[samples+1];
   for(int q=0;q<=samples;q++){xs[q]=line.Start+tot*q/samples;mv[q]=m(xs[q]);}
   for(int q=0;q<=samples;q++)if(mv[q]>0&&(pos==null||mv[q]>pos.M))pos=new PurlinRegion{Kind="span",M=mv[q],Fb=fbTop};
   /* hogging regions */
   int a=0;while(a<=samples){if(mv[a]>=-1e-9){a++;continue;}int b=a;while(b+1<=samples&&mv[b+1]<-1e-9)b++;double xa=xs[Math.Max(0,a-1)],xb=xs[Math.Min(samples,b+1)];
    /* the free flange is held laterally at every support (web bolted to the cleat): the hogging region is cut at the supports inside it */
    var cuts=new List<double>{xa};int support=-1;for(int s0=0;s0<=n;s0++)if((s0>0&&s0<n||s0==0&&line.Cl>0||s0==n&&line.Cr>0)&&line.X[s0]>xa+1e-9&&line.X[s0]<xb-1e-9){cuts.Add(line.X[s0]);support=s0;}
    if(support>=0&&i.SagRodsBraceFreeFlange)for(int s0=0;s0<n*k;s0++)if(s0%k!=0&&seg.X[s0]>xa+1e-9&&seg.X[s0]<xb-1e-9)cuts.Add(seg.X[s0]);cuts.Sort();cuts.Add(xb);
    if(support>=0){for(int q=0;q+1<cuts.Count;q++){double s0x=cuts[q],s1x=cuts[q+1],lb=s1x-s0x;if(lb<1e-6)continue;bool tip=s0x<-1e-9||s1x>line.X[n]+1e-9;double mseg=0;
      int near=line.Nearest(line.Nearest(s0x)==line.Nearest(s1x)?s0x:(Math.Abs(s0x-line.X[line.Nearest(s0x)])<1e-9?s0x:s1x));for(int t2=0;t2<=40;t2++)mseg=Math.Max(mseg,-m(s0x+lb*t2/40));
      /* overhang segment (free tip): Cb = 1 (AISI S100 C3.1.2.1, cantilevers) */double cb=tip?1:PurlinLtb.Cb(m,s0x,s1x);string det;double fe=PurlinLtb.Fe(i,lb,cb,out det),fc=PurlinLtb.Fc(fe,i.Fy);var tmp=new PurlinDesignResult();EffectiveAt(i,tmp,Math.Max(1e-6,fc));double fb=fc/Omega*tmp.SeRatio*factor;
      /* lapped support: inside the lap (|x - support| <= a) the two sections share the moment, beyond the lap end one section carries it */
      double dem=0;var pts=Enumerable.Range(0,41).Select(t2=>s0x+lb*t2/40).ToList();for(int s1=1;s1<n;s1++)if(lapped[s1])foreach(var xe in new[]{line.X[s1]-la,line.X[s1]+la})if(xe>s0x&&xe<s1x)pts.Add(xe);
      foreach(var x in pts){double v=-m(x);if(v<=0)continue;int sn=line.Nearest(x);bool two=la>0&&sn>0&&sn<n&&lapped[sn]&&Math.Abs(x-line.X[sn])<=la+1e-9&&(!i.Sleeved||Math.Abs(x-line.X[sn])>=PurlinLaps.SleeveInner);dem=Math.Max(dem,two?v/2:v);}
      bool lapHere=la>0&&near>0&&near<n&&lapped[near];
      var reg=new PurlinRegion{Kind="support",M=-dem,MFull=-mseg,Lapped=lapHere,Lb=lb,Cb=cb,Fe=fe,Fc=fc,Fb=fb,Support=near,Overhang=tip};reg.Ratio=Interaction(p,reg.M,my,fb,fby);
      if(tip){if(ohr==null||reg.Ratio>ohr.Ratio)ohr=reg;}else if(sup==null||reg.Ratio>sup.Ratio)sup=reg;
      if(!tip&&near>0&&near<n){double rr=reg.Ratio;if(rr>r.SupportRatio[near])r.SupportRatio[near]=rr;}}}
    else{double mm=0;for(int q=a;q<=b;q++)mm=Math.Max(mm,-mv[q]);var reg=new PurlinRegion{Kind="uplift",M=-mm,Fb=r.RApplies?r.FbUplift*r.SeRatio*factor:fbTop,Unchecked=!r.RApplies};if(spanUp==null||mm>-spanUp.M)spanUp=reg;}
    a=b+1;}
   if(!pattern)break;}
  foreach(var reg in new[]{pos,sup,ohr,spanUp})if(reg!=null){reg.Ratio=Interaction(p,reg.M,my,reg.Fb,fby);c.Regions.Add(reg);}
  var gov=c.Regions.Where(q=>!q.Unchecked).OrderByDescending(q=>q.Ratio).FirstOrDefault()??c.Regions.OrderByDescending(q=>q.Ratio).FirstOrDefault();
  c.My=my;c.Fby=fby;c.Uplift=spanUp!=null;c.Unchecked=spanUp!=null&&spanUp.Unchecked;if(gov!=null){c.Mx=gov.M;c.Fbx=gov.Fb;}c.Ratio=c.Regions.Count==0?0:c.Regions.Max(q=>q.Ratio);
  {double l2=L*L;r.Cy=Math.Max(r.Cy,Math.Abs(c.Tangential)>1e-12?my/(Math.Abs(c.Tangential)*l2):0);}}
 /* deflection coefficient delta E I / (w L^4) of n equal continuous spans, permanent load on all spans plus the live load in the worst pattern;
    k > 1: the spans are sag-rod segments and the live pattern follows the purlin spans */
 internal static double Kd(int n,double l,double perm,double live,int k=1,double cl=0,double cr=0){return Kd(BeamLine.Equal(n/Math.Max(1,k),l*Math.Max(1,k),cl,cr),perm,live,k);}
 /* deflection coefficient delta E I / (w Lref^4) of the purlin line (Lref = the longest span): permanent load on every member plus the live load in
    the worst pattern; k > 1: along the slope, the spans split at the sag rods (normalized by (Lref / k)^4). Each span's deflection is scaled by
    Lref / its span and each overhang tip by Lref / (2 c), so the result compares with the limit Lref / ratio. */
 internal static double Kd(BeamLine line,double perm,double live,int k=1){double lref=line.Parent.Max(),best=0;double tot=Math.Abs(perm+live);if(tot<1e-12){perm=1;live=0;tot=1;}
  var mm=new BeamLine{X=line.X.Select(v=>v*1000).ToArray(),Cl=line.Cl*1000,Cr=line.Cr*1000,Parent=line.Parent.Select(v=>v*1000).ToArray()};var seg=k>1?mm.Split(k):mm;
  foreach(var pat in mm.Patterns()){var w=mm.Loads(perm,live,pat);if(k>1)w=BeamLine.SplitLoads(w,mm.N,k);best=Math.Max(best,Math.Abs(seg.MaxDeflectionEI(w,lref*1000)));if(Math.Abs(live)<1e-12)break;}
  return best/(tot*Math.Pow(lref*1000/k,4));}
 /* full uniform load: largest sagging and hogging moment coefficients (w Lref^2) */
 internal static double[] Envelope(int n,double l,double w,double live,double cl=0,double cr=0){return Envelope(BeamLine.Equal(n,l,cl,cr),w);}
 internal static double[] Envelope(BeamLine line,double w){var ws=line.Loads(w,0,Enumerable.Repeat(false,line.N+(line.Overhangs?2:0)).ToArray());var ms=line.SupportMoments(ws);double pos=0,neg=0,l=line.Parent.Max();
  for(int q=0;q<=400;q++){double m=line.Moment(ws,ms,line.Start+(line.End-line.Start)*q/400);pos=Math.Max(pos,m);neg=Math.Max(neg,-m);}return new[]{pos/(w*l*l),neg/(w*l*l)};}
 /* reactions at the supports, shear (AISI S100 C3.2.1, Omega_v 1.60) and bending with shear (C3.3.1: sqrt((M / Ma)^2 + (V / Va)^2) <= 1, Ma = Se Fy / Omega_b) */
 static void Supports(PurlinDesignInput i,PurlinDesignResult r){int n=i.Spans,k=i.SagRods+1;double L=i.Span;bool cant=i.Support=="Cantilever";string det;r.Vn=PurlinLtb.ShearVn(i,out det);r.ShearDetail=det;r.Va=r.Vn/1.6;double ma0=r.Se*i.Fy/Omega/1e6;
  Func<int,double[]> segEnd=kk=>{var w=Enumerable.Repeat(1.0,kk).ToArray();var ms=ContinuousBeam.SupportMoments(kk,1.0/kk,w);return ContinuousBeam.Reactions(kk,1.0/kk,w,ms);};
  r.SupportForces.Clear();r.CleatForces.Clear();r.V=0;r.ShearRatio=0;r.CombinedRatio=0;r.LapEndRatio=0;
  foreach(var c in r.Cases){double factor=c.Alternate&&i.AlternateIncrease?4.0/3:1;Action<double,double,string> shear=(v,m,where)=>{double sr=Math.Abs(v)/(r.Va*factor);if(sr>r.ShearRatio){r.ShearRatio=sr;r.V=Math.Abs(v);r.ShearCase=c.Name+", "+where;}double cr=Math.Sqrt(Math.Pow(Math.Abs(m)/(ma0*factor),2)+Math.Pow(Math.Abs(v)/(r.Va*factor),2));if(cr>r.CombinedRatio){r.CombinedRatio=cr;r.CombinedM=Math.Abs(m);r.CombinedV=Math.Abs(v);r.CombinedCase=c.Name+", "+where;}};
   if(!i.BeamModel){double rt;if(cant){double rn=c.Normal*L;rt=c.Tangential*L/k;r.SupportForces.Add(new PurlinSupportForce{Case=c.Name,Rn=rn,Rt=rt});r.CleatForces.Add(new PurlinSupportForce{Case=c.Name,Rn=rn,Rt=rt});shear(rn,c.Normal*L*L/2,"cantilever root");}
    else{double rn=c.Normal*L/2;rt=c.Tangential*L/k*segEnd(k)[0];r.SupportForces.Add(new PurlinSupportForce{Case=c.Name,Rn=rn,Rt=rt});r.CleatForces.Add(new PurlinSupportForce{Case=c.Name+" (two purlin ends)",Rn=2*rn,Rt=2*rt});shear(rn,0,"end");}continue;}
   bool pattern=Math.Abs(c.Xl)>1e-12||Math.Abs(c.Yl)>1e-12;PurlinSupportForce endF=null,intF=null;
   double la=i.LapLength/1000;var line=i.Line();var seg=line.Split(k);var lapped=i.LappedSupports();
   foreach(var pat in line.Patterns()){var w=line.Loads(c.Normal-c.Xl,c.Xl,pat);var ms=line.SupportMoments(w,lapped,la,i.Sleeved?PurlinLaps.SleeveInner:0);var re=line.Reactions(w,ms);
    var wy=BeamLine.SplitLoads(line.Loads(c.Tangential-c.Yl,c.Yl,pat),n,k);var msy=seg.SupportMoments(wy);var rey=seg.Reactions(wy,msy);
    for(int s0=0;s0<=n;s0++){var f=new PurlinSupportForce{Case=c.Name+(s0==0||s0==n?", end support":", interior support "+s0),Rn=re[s0],Rt=rey[s0*k]};if(s0==0||s0==n){if(endF==null||Math.Abs(f.Rn)+Math.Abs(f.Rt)>Math.Abs(endF.Rn)+Math.Abs(endF.Rt))endF=f;}else if(intF==null||Math.Abs(f.Rn)+Math.Abs(f.Rt)>Math.Abs(intF.Rn)+Math.Abs(intF.Rt))intF=f;
     double x=line.X[s0];double vl=s0>0||line.Cl>0?line.Shear(w,ms,x-1e-7):0,vr=s0<n||line.Cr>0?line.Shear(w,ms,x+1e-7):0;bool lp=la>0&&s0>0&&s0<n&&lapped[s0],share=lp&&!i.Sleeved;
     /* lapped support: two sections share M and V; at each lap end one section takes M and V (AISI C3.3.1 at the end of the lap) */
     shear(Math.Max(Math.Abs(vl),Math.Abs(vr))/(share?2:1),ms[s0]/(share?2:1),s0==0&&line.Cl>0||s0==n&&line.Cr>0?"end support with overhang":s0==0||s0==n?"end support":share?"interior support "+s0+" (lapped, two sections)":lp?"interior support "+s0+" (sleeve alone at the butt)":"interior support "+s0+(la>0?" (no splice, purlin continuous)":""));
     if(s0>0&&s0<n){double ma=ma0*factor,cr0=Math.Sqrt(Math.Pow(Math.Abs(ms[s0])/(share?2:1)/ma,2)+Math.Pow(Math.Max(Math.Abs(vl),Math.Abs(vr))/(share?2:1)/(r.Va*factor),2));if(cr0>r.SupportRatio[s0])r.SupportRatio[s0]=cr0;}
     if(lp)foreach(var xe in new[]{x-la,x+la}){double me=line.Moment(w,ms,xe),ve=line.Shear(w,ms,xe);double fct=factor;double cr=Math.Sqrt(Math.Pow(Math.Abs(me)/(ma0*fct),2)+Math.Pow(Math.Abs(ve)/(r.Va*fct),2));
      shear(ve,me,"lap end "+(xe<x?"before":"past")+" support "+s0);if(cr>r.LapEndRatio){r.LapEndRatio=cr;r.LapEndM=Math.Abs(me);r.LapEndV=Math.Abs(ve);r.LapEndCase=c.Name+", "+(xe<x?"before":"past")+" S"+s0;}}}
    if(!pattern)break;}
   foreach(var f in new[]{endF,intF})if(f!=null){r.SupportForces.Add(f);r.CleatForces.Add(f);}}}
 /* AISI S100-12 Table D6.1.1-1, simple span */
 internal static double SimpleSpanR(double depth,bool z){return depth<=165?.7:depth<=216?.65:z?.5:.4;}
 /* AISI S100 B2.1 effective width factor: lambda = (1.052 / sqrt k)(w / t) sqrt(f / E); rho = 1 for lambda <= 0.673, else (1 - 0.22 / lambda) / lambda */
 internal static double Lambda(double k,double w,double t,double f,double e){return 1.052/Math.Sqrt(k)*(w/t)*Math.Sqrt(f/e);}
 internal static double Rho(double lambda){return lambda<=.673?1:Math.Min(1,(1-.22/lambda)/lambda);}
 /* approximate effective section modulus for strong-axis bending, compression flange at f = Fy (C3.1.1 procedure I): the ineffective width
    of the compression flange (B2.1 stiffened k = 4 with lips / B3.1 unstiffened k = 0.43 without) and of the web (B2.3, k = 24 for
    psi = 1, f1 at the web flat edge from the gross neutral axis, be1 / be2 by ho / bo) are taken out, the neutral axis and Ie found again and
    Se = Ie / distance to the compression fibre. The ratio Se / S (rectangle model, bends neglected) scales the strong-axis allowable moment. */
 internal static void EffectiveSection(PurlinDesignInput input,PurlinDesignResult r){EffectiveAt(input,r,input.Fy);}
 /* effective strong-axis inertia Ie / Ix for deflection at the service moment m (kN.m): the compression stress f = M / Se is found by
    iteration (AISI S100 B2.1 procedure I); 1 when the section is fully effective at that stress */
 internal static double EffectiveInertia(PurlinDesignInput input,double m){if(m<=0)return 1;double sx=input.Properties.Sx,f=m*1e6/sx,ratio=1;
  for(int k=0;k<6;k++){var t=new PurlinDesignResult();ratio=EffectiveAt(input,t,Math.Min(input.Fy,Math.Max(f,1e-6)));double f2=m*1e6/(sx*t.SeRatio);if(Math.Abs(f2-f)<1e-3*f){f=f2;break;}f=f2;}return ratio;}
 /* the effective section at the compression flange stress fy (Fy for strength); returns Ie / Ig */
 static double EffectiveAt(PurlinDesignInput input,PurlinDesignResult r,double fy){var pr=input.Profile;double h=pr.H,b=pr.B,t=pr.T,e=input.E;
  var g=PurlinProperties.Calculate(pr);double ag=g.Area,yg=g.Ybar,ig=g.Ix,sg=ig/Math.Max(yg,h-yg);
  r.FlangeStiffened=pr.Lip>t;var lip=PurlinChecks.Lip(pr,fy,e);r.Lip=lip;r.FlangeK=r.FlangeStiffened?lip.K:.43;r.FlangeW=r.FlangeStiffened?b-2*t:b-t;
  r.FlangeLambda=Lambda(r.FlangeK,r.FlangeW,t,fy,e);r.FlangeRho=Rho(r.FlangeLambda);
  var strips=new List<double[]>();/* removed strips: area, centroid y, own inertia */
  if(r.FlangeRho<1){double lost=(1-r.FlangeRho)*r.FlangeW;strips.Add(new[]{lost*t,h-t/2,lost*t*t*t/12});}
  /* B4 / B3.2: the compression lip counts with ds = ds' RI only - the tip part removed */
  if(r.FlangeStiffened){double dl=pr.Lip-t,gone=Math.Max(0,dl-lip.Ds);if(gone>1e-9)strips.Add(new[]{gone*t,h-pr.Lip+gone/2,t*gone*gone*gone/12});}
  r.WebW=h-2*t;double comp=h-t-yg;/* compression part of the web flat, from the gross neutral axis */
  r.WebF=fy*comp/(h-yg);r.WebK=24;r.WebLambda=Lambda(r.WebK,r.WebW,t,r.WebF,e);r.WebRho=Rho(r.WebLambda);
  if(r.WebRho<1&&comp>0){const double psi=1;double be=r.WebRho*r.WebW;r.WebBe1=be/(3+psi);r.WebBe2=h/b<=4?(psi>.236?be/(1+psi):be/2):be/(1+psi)-r.WebBe1;
   r.WebIneffective=Math.Max(0,comp-r.WebBe1-r.WebBe2);if(r.WebIneffective>0){double top=h-t-r.WebBe1,y=top-r.WebIneffective/2;strips.Add(new[]{r.WebIneffective*t,y,t*Math.Pow(r.WebIneffective,3)/12});}}
  double ae=ag-strips.Sum(q=>q[0]),ye=(ag*yg-strips.Sum(q=>q[0]*q[1]))/ae,ie=ig+ag*(yg-ye)*(yg-ye)-strips.Sum(q=>q[2]+q[0]*(q[1]-ye)*(q[1]-ye));
  double se=ie/Math.Max(h-ye,ye);r.SeRatio=strips.Count==0?1:Math.Min(1,se/sg);r.Se=input.Properties.Sx*r.SeRatio;return strips.Count==0?1:Math.Min(1,ie/ig);}
 static string N(double v){return v.ToString("0.###",CultureInfo.InvariantCulture);}
 static string N6(double v){return v.ToString("0.######",CultureInfo.InvariantCulture);}
 internal static double Interaction(PurlinProperties p,double mx,double my,double fbx,double fby){if(Math.Abs(p.Ixy)<1e-8)return Math.Abs(mx)*1e6/p.Sx/fbx+Math.Abs(my)*1e6/p.Sy/fby;double determinant=p.Ix*p.Iy-p.Ixy*p.Ixy;return p.Points.Max(point=>Math.Abs(mx*1e6*(-p.Ixy*point[0]+p.Iy*point[1])/determinant)/fbx+Math.Abs(my*1e6*(p.Ix*point[0]-p.Ixy*point[1])/determinant)/fby);}
 internal static double Deflection(PurlinProperties p,double normal,double tangential,double span,double e,double coefficient){return Deflection(p,normal,tangential,span,e,coefficient,span,coefficient,1);}
 /* normal load over the full span (kn), tangential load over the span between the sag rods (kt, spanT); the strong-axis inertia scaled to the
    effective Ie (ieRatio; Ixy by its square root so the inertia matrix stays positive definite) */
 internal static double Deflection(PurlinProperties p,double normal,double tangential,double span,double e,double kn,double spanT,double kt,double ieRatio){double ix=p.Ix*ieRatio,ixy=p.Ixy*Math.Sqrt(ieRatio),determinant=ix*p.Iy-ixy*ixy,fn=kn*Math.Pow(span*1000,4)/e,ft=kt*Math.Pow(spanT*1000,4)/e;
  double x=(ix*tangential*ft-ixy*normal*fn)/determinant,y=(p.Iy*normal*fn-ixy*tangential*ft)/determinant;return Math.Sqrt(x*x+y*y);}
 public static string Report(PurlinDesignInput input,PurlinDesignResult r){return Detailed(input,r);}
 /* what the listed checks may be called: never "satisfied" while limit states are not computed */
 internal static string Disposition(PurlinDesignResult r){if(!r.WithinWorkbookChecks)return "REVIEW: a listed flexure or deflection check is exceeded.";if(!r.ShearOk)return "REVIEW: the shear or bending with shear at a support is exceeded.";if(r.Cleat!=null&&!r.Cleat.Ok)return "REVIEW: the support connection does not pass ("+string.Join("; ",r.Cleat.Failures.Take(3))+").";if(r.Lap!=null&&!r.Lap.Ok)return "REVIEW: the laps of the continuous purlin do not pass ("+string.Join("; ",r.Lap.Failures.Take(3))+").";if(r.Dist!=null&&!r.Dist.Ok)return "REVIEW: distortional buckling (C3.1.4) is exceeded.";if(r.Rod!=null&&!r.Rod.Ok)return "REVIEW: the sag rod or its connection is exceeded.";if(r.Crip!=null&&r.Crip.Applies&&(r.Crip.RatioEnd>1+1e-9||r.Crip.RatioInt>1+1e-9||r.Crip.Combined>1+1e-9))return "REVIEW: web crippling at a support is exceeded.";if(!r.FlexureComplete)return "NOT VERIFIED: the flexure of the cases with the unbraced flange in compression is not checked; the listed checks are within their limits.";return r.NotChecked.Count==0?"All checks of this report are within their limits.":"Checks of this report within their limits; the items listed below are not covered.";}
 static void Heading(StringBuilder b,string title){b.AppendLine();b.AppendLine("## "+title);b.AppendLine(new string('-',Math.Min(96,title.Length)));}
 static void Line(StringBuilder b,string label,string formula){b.AppendLine(label);b.AppendLine("  "+formula);}
 static string Status(bool pass){return pass?"PASS (listed check)":"REVIEW / EXCEEDED";}
 /* the step-by-step calculation (AISI S100 ASD; replaces the workbook-stress text) */
 internal static string Detailed(PurlinDesignInput i,PurlinDesignResult r){var b=new StringBuilder();var p=i.Properties;bool z0=i.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase);double self=i.Profile.KgM*9.81/1000,dead=i.Dead*i.Spacing+self,l=i.Span*1000,det=p.Ix*p.Iy-p.Ixy*p.Ixy;
  b.AppendLine("DTCE | DETAILED PURLIN CALCULATION REPORT");b.AppendLine(i.Name+" | "+i.Profile.Name+" | ASD (AISI S100) | "+i.Support);
  b.AppendLine("Units: dimensions mm; spans m; area loads kPa = kN/m2; line loads kN/m = N/mm.");b.AppendLine("Moments kN.m are multiplied by 1,000,000 for stress calculations in N.mm and MPa.");
  Heading(b,"01  DESIGN INPUTS AND SECTION BASIS");Line(b,"Geometry","L="+N6(i.Span)+" m; tributary spacing="+N6(i.Spacing)+" m; roof slope="+N6(i.Angle)+" deg.");Line(b,"Section","h="+N6(i.Profile.H)+"; b="+N6(i.Profile.B)+"; lip="+N6(i.Profile.Lip)+"; t="+N6(i.Profile.T)+" mm; mass="+N6(i.Profile.KgM)+" kg/m.");Line(b,"Materials / restraint","Fy="+N6(i.Fy)+" MPa; E="+N6(i.E)+" MPa; effective sag rods="+i.SagRods+"; "+i.Ceiling+".");
  b.AppendLine(p.Verified?"Ix/Iy/Ixy/Sx/Sy are user-verified inputs; area/centroid reference is nominal geometry.":"Gross-section properties use nonoverlapping rectangular plates; bend radii are neglected.");
  Line(b,"Adopted properties","A="+N6(p.Area)+" mm2; xbar="+N6(p.Xbar)+" mm; ybar="+N6(p.Ybar)+" mm.");Line(b,"Inertia","Ix="+N6(p.Ix)+"; Iy="+N6(p.Iy)+"; Ixy="+N6(p.Ixy)+" mm4.");Line(b,"Section moduli","Sx="+N6(p.Sx)+"; Sy="+N6(p.Sy)+" mm3.");
  Heading(b,"02  SELF-WEIGHT AND RESOLVED LINE LOADS");Line(b,"Self-weight = mass * g / 1000",N6(i.Profile.KgM)+" * 9.81 / 1000 = "+N6(self)+" kN/m.");Line(b,"D = superimposed D * spacing + self-weight",N6(i.Dead)+" * "+N6(i.Spacing)+" + "+N6(self)+" = "+N6(dead)+" kN/m.");
  Line(b,"Dx = D*cos(theta); Dy = D*sin(theta)","Dx="+N6(r.Dx)+"; Dy="+N6(r.Dy)+" kN/m.");if(i.LiveFromTable)Line(b,"Roof live load Lr (NSCP 2015 Table 205-3)","row "+r.LrRow+" (slope tan(theta) = "+N6(Math.Tan(i.Angle*Math.PI/180))+"); tributary area At = L * s * cos(theta) = "+N6(i.Span)+" * "+N6(i.Spacing)+" * "+N6(Math.Cos(i.Angle*Math.PI/180))+" = "+N6(r.LrArea)+" m2; Lr = "+N6(r.Lr)+" kPa.");else Line(b,"Roof live load Lr (typed)","Lr = "+N6(r.Lr)+" kPa.");
  Line(b,"Lr acts on the horizontal projection: Lx = Lr*s*cos^2(theta); Ly = Lr*s*cos(theta)*sin(theta)","Lx="+N6(r.Lx)+"; Ly="+N6(r.Ly)+" kN/m.");
  if(!string.IsNullOrEmpty(i.WindBasis))foreach(var ln in i.WindBasis.Split('\n')){int k=ln.IndexOf('|');if(k>0)Line(b,ln.Substring(0,k),ln.Substring(k+1));}
  Line(b,"Wind normal to the roof: pressure toward the roof, suction away from it (uplift)","Wp = |p| * s = "+N6(r.Wp)+"; Ws = -|q| * s = "+N6(r.Ws)+" kN/m.");
  if(r.SuctionSignFixed||r.PressureSignFixed)b.AppendLine("NOTE: "+(r.SuctionSignFixed?"the suction was typed as a positive value; it is taken as uplift. ":"")+(r.PressureSignFixed?"the pressure was typed as a negative value; it is taken toward the roof.":""));
  Heading(b,"03  ALLOWABLE MOMENTS (AISI S100 ASD) AND MOMENT COEFFICIENTS");
  b.AppendLine("NSCP 2015 Chapter 5 / AISI S100 C3.1.1: Ma = Se Fy / Omega_b, Omega_b = 1.67.");
  b.AppendLine("Effective section (AISI S100 B2.1 / B2.3"+(r.FlangeStiffened?"":" / B3.1")+"), compression flange at f = Fy; lambda = (1.052 / sqrt k)(w / t) sqrt(f / E), rho = (1 - 0.22 / lambda) / lambda when lambda > 0.673:");
  Line(b,"Compression flange ("+(r.FlangeStiffened?"edge-stiffened, k = "+N6(r.FlangeK)+" from B4":"unstiffened, k = 0.43")+")","w = "+N6(r.FlangeW)+" mm; w / t = "+N6(r.FlangeW/i.Profile.T)+"; lambda = "+N6(r.FlangeLambda)+"; rho = "+N6(r.FlangeRho)+"; b = rho w = "+N6(r.FlangeRho*r.FlangeW)+" mm.");
  Line(b,"Web (k = 24, bending psi = 1)","w = "+N6(r.WebW)+" mm; w / t = "+N6(r.WebW/i.Profile.T)+"; f1 = "+N6(r.WebF)+" MPa; lambda = "+N6(r.WebLambda)+"; rho = "+N6(r.WebRho)+(r.WebRho<1?"; be1 = "+N6(r.WebBe1)+", be2 = "+N6(r.WebBe2)+" mm; ineffective "+N6(r.WebIneffective)+" mm":"")+".");
  Line(b,"Effective section modulus (approximate: ineffective strips removed, neutral axis found again)","Se = "+N6(r.Se)+" mm3; Se / Sx = "+N6(r.SeRatio)+(r.SeRatio<1?" (applied to the strong-axis allowable moment)":" (fully effective)")+".");
  b.AppendLine("ASSUMPTION: the top flange is fully braced by through-fastened roof sheeting (no lateral-torsional buckling under gravity on a simple span).");
  Line(b,"Allowable stress Fb = Fy / Omega_b",N6(i.Fy)+" / 1.67 = "+N6(r.Fbx)+" MPa.");
  Line(b,"Strong axis Ma,x = Se Fy / Omega_b",N6(r.Se)+" * "+N6(r.Fbx)+" / 1e6 = "+N6(r.Se*r.Fbx/1e6)+" kN.m.");Line(b,"Weak axis Ma,y = Sy Fy / Omega_b",N6(p.Sy)+" * "+N6(r.Fby)+" / 1e6 = "+N6(p.Sy*r.Fby/1e6)+" kN.m.");
  if(r.RApplies){Line(b,"Uplift, R-factor method (AISI S100 D6.1.1): Ma = R Se Fy / Omega_b","R = "+N6(r.R)+" (Table D6.1.1-1, "+(i.Continuous?"continuous":"simple")+" span "+(z0?"Z":"C")+", depth "+N6(i.Profile.H)+" mm); R Fy / Omega_b = "+N6(r.R)+" * "+N6(r.Fbx)+" = "+N6(r.FbUplift)+" MPa.");
   b.AppendLine("  Ma,x(uplift) = "+N6(r.Se*r.FbUplift/1e6)+" kN.m. Limits met: depth <= 292 mm, span <= 10 m, 60 <= d/t <= 170, 2.8 <= d/b <= 4.5, 16 <= flange flat width/t <= 43, lipped flanges, Fy <= 414 MPa.");
   b.AppendLine("  The method also needs: sheeting through-fastened to the top flange (assumed), both flanges restrained laterally at the supports, steel roof panels per D6.1.1 (rib height / spacing, fastener spacing) - verify on the drawings.");}
  else b.AppendLine("R-factor method NOT applicable ("+string.Join("; ",r.RLimits)+"): load cases that put the unbraced flange in compression are NOT CHECKED for flexure.");
  if(i.BeamModel){Line(b,(i.IsLine&&i.Continuous?"Continuous purlin line, "+i.Spans+" spans ("+PurlinLaps.SpanText(i.Line().X)+"; L = the longest, "+N6(i.Span)+" m, for the coefficients and the deflection limits; each span checked for deflection against its own length)":i.Continuous?"Continuous purlin, "+i.Spans+(i.Spans==4?" or more":"")+" equal spans L = "+N6(i.Span)+" m":"Simple span L = "+N6(i.Span)+" m")+(i.Cl>0?", overhang "+N6(i.Cl)+" m "+(i.Cr>0?"at both ends":"at one end"):"")+" (three-moment equation"+(i.Cl>0?", end support moments -w c^2 / 2":"")+(i.Spans==4&&!i.IsLine?"; 4 spans analysed, their end spans and first interior supports govern":"")+(i.IsLine?"; unequal spans; supports with a splice have EI doubled over the lap / sleeve":"")+")","full uniform load: sagging "+N6(r.CposFull)+" w L^2, support "+N6(-r.CnegFull)+" w L^2; the roof live load is placed on every pattern of spans and the worst is used.");
   b.AppendLine("Sagging: top flange (sheeted) in compression, Ma = Se Fy / 1.67. Hogging over an interior support: the free bottom flange is in compression from the support to the inflection point - lateral-torsional buckling (AISI S100 C3.1.2.1) with Lb = that length and Cb = 12.5 Mmax / (2.5 Mmax + 3 MA + 4 MB + 3 MC); Fc = Fy, 10/9 Fy (1 - 10 Fy / 36 Fe) or Fe; Ma = Sc Fc / 1.67. Hogging inside a span (uplift): R-factor method, "+(i.Continuous?"continuous":"simple")+" span."+(i.Cl>0?" Overhang: the free flange is in compression from the free tip to the inflection point past the support - Lb = that length, Cb = 1 on the overhang (cantilever); the tip is free along the slope (weak-axis cantilever past the end rafter); tip deflection held to 2 c / ratio (cantilever).":""));
   Line(b,"Weak axis over the sag rods: continuous over "+(i.Spans*(i.SagRods+1))+" segments of "+N6(i.Span/(i.SagRods+1))+" m","My = largest |M| over the live patterns (Cy = "+N6(r.Cy)+" for the full load), combined with each Mx.");}
  else Line(b,"Mx=Cx*wx*L^2; My=Cy*wy*L^2","Cx="+N6(r.Cx)+"; Cy="+N6(r.Cy)+"; L^2="+N6(i.Span*i.Span)+" m2.");
  if(!i.BeamModel)b.AppendLine(i.Support=="Cantilever"?"Cantilever: the tip is taken as free along the slope; Cy is the moment of the last segment cantilevering past the outer sag rod (1 rod: 1/8, 2 rods: 1/18).":"Sag rods are lateral supports for the tangential moment and deflection (1 rod: two spans, 1/32; 2 rods: three spans, 1/90); the normal-axis span uses the full span.");
  Heading(b,"04  LOAD CASES, SUBSTITUTIONS AND INTERACTION");
  b.AppendLine("Basic ASD combinations NSCP 2015 203.4.1: no allowable stress increase. Lr = roof live load.");b.AppendLine("Alternate basic combinations 203.4.2 with wind, omega = 1.3 (0.6 omega = 0.78), 2/3 D where dead load counteracts wind; the roof live load is not combined with wind there (D + Lr is the basic case): allowable increase "+(i.AlternateIncrease?"4/3.":"not used."));
  bool coupled=Math.Abs(p.Ixy)>=1e-8;b.AppendLine(coupled?"Coupled section: Delta=Ix*Iy-Ixy^2="+N6(det)+" mm8; at each corner sx=Mx*1e6*(Iy*y-Ixy*x)/Delta, sy=My*1e6*(Ix*x-Ixy*y)/Delta; ratio=max(abs(sx)/Fbx* + abs(sy)/Fby*).":"Uncoupled section: ratio=abs(Mx)*1e6/(Sx*Fbx*) + abs(My)*1e6/(Sy*Fby*).");
  foreach(var c in r.Cases){Heading(b,"CASE: "+c.Name+(c.Alternate?" (alternate)":""));Line(b,"Resolved design line loads","wx="+N6(c.Normal)+"; wy="+N6(c.Tangential)+" kN/m"+(i.BeamModel&&Math.Abs(c.Xl)>1e-12?" (roof live part "+N6(c.Xl)+" / "+N6(c.Yl)+" kN/m on the worst span pattern)":"")+".");
   if(i.BeamModel){b.AppendLine("  My (weak axis, continuous over the sag rods) = "+N6(c.My)+" kN.m; Fby* = "+N6(c.Fby)+" MPa.");
    foreach(var g in c.Regions){string what=g.Kind=="span"?"Sagging in the span (top flange braced)":g.Kind=="support"?(g.Overhang?"Hogging on the overhang at end support "+g.Support+" (free flange, free tip)":g.Support==0||g.Support==i.Spans?"Hogging at end support "+g.Support+" with overhang (free flange)":"Hogging at interior support "+g.Support+" (free flange)"):"Hogging in the span from uplift (free flange)";
     if(g.Kind=="support"){string fed;PurlinLtb.Fe(i,g.Lb,g.Cb,out fed);Line(b,what+": Mx = "+N6(g.M)+" kN.m","Lb = "+N6(g.Lb)+" m (free flange unbraced between the support and the inflection point"+(i.SagRodsBraceFreeFlange?", a sag rod":"")+" or the next support); Cb = "+N6(g.Cb)+"; "+fed+" = "+N6(g.Fe)+" MPa; Fc = "+N6(g.Fc)+" MPa; Fb* = Fc / 1.67 x Sc / Sf"+(c.Alternate&&i.AlternateIncrease?" x 4/3":"")+" = "+N6(g.Fb)+" MPa.");}
     else Line(b,what+": Mx = "+N6(g.M)+" kN.m",g.Unchecked?"R-factor method not applicable: NOT CHECKED (shown with the braced-flange strength).":"Fb* = "+N6(g.Fb)+" MPa"+(g.Kind=="uplift"?" (R = "+N6(r.R)+(i.Continuous?" continuous)":" simple span)"):"")+".");
     b.AppendLine("  Interaction = "+N6(g.Ratio)+(g.Unchecked?" : NOT CHECKED":" <= 1.0 : "+Status(g.Ratio<=1)));}
    continue;}
   Line(b,"Moment substitutions","Mx="+N6(r.Cx)+" * "+N6(c.Normal)+" * "+N6(i.Span)+"^2 = "+N6(c.Mx)+" kN.m.");b.AppendLine("  My="+N6(r.Cy)+" * "+N6(c.Tangential)+" * "+N6(i.Span)+"^2 = "+N6(c.My)+" kN.m.");
   Line(b,"Allowable stresses (x Se / Sx = "+N6(r.SeRatio)+" on the strong axis)"+(c.Uplift?" (free flange in compression"+(r.RApplies?", R-factor method)":", not covered)"):""),"Fbx*="+N6(c.Fbx)+"; Fby*="+N6(c.Fby)+" MPa.");
   b.AppendLine(c.Unchecked?"  Interaction="+N6(c.Ratio)+" with the braced-flange strength only : NOT CHECKED (unbraced compression flange)":"  Interaction="+N6(c.Ratio)+" <= 1.0 : "+Status(c.Ratio<=1));}
  Heading(b,"05  GOVERNING LOAD CASES");
  b.AppendLine("Each load case is checked with its own Mx and My together; the governing ratio of each set is the largest case ratio.");
  foreach(bool alternate in new[]{false,true}){var cases=r.Cases.Where(c=>c.Alternate==alternate).ToList();if(cases.Count==0)continue;var g=cases.OrderByDescending(c=>c.Ratio).First();double ratio=alternate?r.Alternate:r.Basic;b.AppendLine((alternate?"Alternate":"Basic")+" set: governing "+g.Name+".");b.AppendLine("  Interaction="+N6(ratio)+" <= 1.0 : "+Status(ratio<=1));}
  Heading(b,"05A  SHEAR AND BENDING WITH SHEAR AT THE SUPPORTS (AISI S100 C3.2.1, C3.3.1)");
  Line(b,"Web shear, unreinforced web kv = 5.34, h = d - 2t = "+N6(i.Profile.H-2*i.Profile.T)+" mm",r.ShearDetail+" = "+N6(r.Vn)+" kN; Va = Vn / 1.60 = "+N6(r.Va)+" kN.");
  Line(b,"Largest support shear V = "+N6(r.V)+" kN ("+r.ShearCase+")","V / Va = "+N6(r.ShearRatio)+" : "+Status(r.ShearRatio<=1));
  Line(b,"Bending with shear: sqrt((M / Ma)^2 + (V / Va)^2), Ma = Se Fy / 1.67 = "+N6(r.Se*i.Fy/Omega/1e6)+" kN.m","M = "+N6(r.CombinedM)+" kN.m, V = "+N6(r.CombinedV)+" kN ("+r.CombinedCase+"): "+N6(r.CombinedRatio)+" : "+Status(r.CombinedRatio<=1));
  Checks(b,i,r);
  Heading(b,"06  SERVICEABILITY / VECTOR DEFLECTION (NSCP 2015 TABLE 107-1)");
  if(i.BeamModel)b.AppendLine((i.Cl>0?"Overhang tips: deflection x L / (2 c) is compared with the span limit (cantilever limit 2 c / ratio). ":"")+"Continuous spans: Kn = max deflection x E I / (w L^4) over the live patterns - live "+N6(r.KnLive)+", D + Lr "+N6(r.KnTotal)+", wind "+N6(r.KnWind)+"; along the slope Kt over the sag-rod segments - live "+N6(r.KtLive)+", D + Lr "+N6(r.KtTotal)+".");
  else b.AppendLine("Normal to the roof: Kn = "+N6(r.Kn)+" over the full span "+N6(l)+" mm. Along the slope: Kt = "+N6(r.Kt)+" over the span between the sag rods "+N6(r.TangentialSpan*1000)+" mm"+(i.SagRods==0?" (no sag rods).":(i.Support=="Cantilever"?" (tip segment past the outer rod, with the rotation at the rod).":(i.SagRods==1?" (two-span continuous, 1/185).":" (three-span continuous, 0.0069)."))));
  b.AppendLine("delta_x=(Ie*wy*Kt*Lt^4 - Ixy'*wx*Kn*L^4)/(E*Delta'); delta_y=(Iy*wx*Kn*L^4 - Ixy'*wy*Kt*Lt^4)/(E*Delta'); Ixy' = Ixy*sqrt(Ie/Ix); resultant=sqrt(delta_x^2+delta_y^2).");
  b.AppendLine("Ie = effective strong-axis inertia at the service stress of each check (AISI S100 B2.1, procedure I, iterated).");
  foreach(int k in new[]{0,1,2}){double value=k==0?r.LiveDeflection:k==1?r.TotalDeflection:r.WindDeflection,limit=k==0?r.LiveLimit:k==1?r.TotalLimit:r.WindLimit,ie=k==0?r.IeLive:k==1?r.IeTotal:r.IeWind;
   string name=k==0?"Roof live Lr only":k==1?"D + Lr":"Wind W = 0.42 x C&C, normal to the roof ("+N6(WindDeflectionFactor)+" * "+N6(Math.Max(Math.Abs(r.Wp),Math.Abs(r.Ws)))+" kN/m)";
   b.AppendLine(name+": Ie / Ix = "+N6(ie)+"; resultant="+N6(value)+" mm.");b.AppendLine("  Limit = "+N6(l)+" / "+N6(limit>0?l/limit:0)+" = "+N6(limit)+" mm; DCR="+N6(limit>0?value/limit:0)+" : "+Status(value<=limit));}
  if(r.Cleat!=null)Connection(b,i,r);if(r.Lap!=null)Laps(b,i,r);
  Heading(b,"07  DESIGN DISPOSITION");b.AppendLine(Disposition(r));foreach(var n in r.NotChecked)b.AppendLine("NOT COVERED: "+n+".");
  Heading(b,"APPENDIX  INPUT AUDIT, METHOD SCOPE AND SOURCE ADJUSTMENTS");b.Append(ReferenceSummary(i,r));return b.ToString();}
 static void Connection(StringBuilder b,PurlinDesignInput i,PurlinDesignResult r){var c=r.Cleat;Heading(b,"06A  SUPPORT CONNECTION - ANGLE CLEAT AND "+(c.Welded?"FILLET WELDS":"MACHINE BOLTS")+" (PINNED)");
  Line(b,"Connection ("+c.Choice+")",c.Describe()+(c.Welded?"":"; bolts in one line, pitch "+N6(c.Pitch)+" mm, first bolt "+N6(c.FirstBolt)+" mm above the seat")+"; support member: "+c.SupportName+". The cleat is a simple (pinned) support either way; the continuity comes from the laps.");
  b.AppendLine("Support: "+c.Support+". Materials: purlin Fu = "+N6(i.PurlinFu)+" MPa; cleat Fy = "+N6(i.CleatFy)+", Fu = "+N6(i.CleatFu)+" MPa; bolts A307 Fnt = 310, Fnv = 188 MPa; welds E70, FEXX = 482 MPa.");
  foreach(var f in r.SupportForces)Line(b,"Support force, "+f.Case,"Rn (normal to the roof, + toward the rafter) = "+N6(f.Rn)+" kN; Rt (along the slope) = "+N6(f.Rt)+" kN.");
  if(c.Columns==2)foreach(var f in r.CleatForces)Line(b,"Cleat force, "+f.Case,"Rn = "+N6(f.Rn)+" kN; Rt = "+N6(f.Rt)+" kN.");
  foreach(var k in c.Checks)Line(b,k.Name+" ("+k.Clause+")",k.Formula+" = "+N6(k.Capacity)+" "+k.Unit+"; demand "+N6(k.Demand)+" "+k.Unit+"; ratio "+N6(k.Ratio)+" : "+Status(k.Ok));
  foreach(var pr in c.Problems)b.AppendLine("REVIEW: "+pr+".");foreach(var n in c.Notes)b.AppendLine("NOTE: "+n);}
 static void Laps(StringBuilder b,PurlinDesignInput i,PurlinDesignResult r){var l=r.Lap;
  if(l.Plate){Heading(b,"06B  SPLICING PLAN - SPLICE PLATES IN THE SPAN (SPLICING ZONE)");Line(b,"Splices ("+l.Choice+")",l.Describe()+".");
   Line(b,"Splicing zone","between 0.1 L and 0.35 L from a support, near the inflection point; in each zone the point of least |M| from every load case and live load pattern; the fewest splices that keep each piece within the "+N6(i.StockLength)+" m stock.");
   foreach(var q in l.Rows)Line(b,"Splice at x = "+N6(q.X)+" m (span "+(q.Span+1)+", "+N6(q.Dist)+" m = "+N6(q.Ratio)+" L from "+q.From+")","envelope |M| = "+N6(q.M)+" kN.m ("+q.Case+"), |V| = "+N6(q.V)+" kN, |My| = "+N6(q.My)+" kN.m.");
   if(l.Rows.Count>0)Line(b,"Design demands (largest at any splice)","M = "+N6(l.SpliceM)+" kN.m, V = "+N6(l.SpliceV)+" kN, My = "+N6(l.SpliceMy)+" kN.m.");
   if(l.PlateT>0)Line(b,"Splice plate","t = "+N6(l.PlateT)+" mm, h = "+N6(l.PlateH)+" mm (web less 6 t + 6, rounded down to 5 mm), length "+N6(l.PlateLength)+" mm; Fy = "+N6(l.PlateFy)+" MPa, Fu = "+N6(l.PlateFu)+" MPa; "+l.Lines+" line(s) x "+l.Bolts+"-"+PurlinCleat.BoltName(l.Bolt)+" A307 bolts each side, pitch "+N6(l.Pitch)+" mm, e = "+N6(l.EndDist)+" mm from each purlin end, plate edge "+N6(l.PlateEnd)+" mm.");
   for(int k=0;k<l.Pieces.Count;k++)Line(b,"Piece "+(k+1),"from "+N6(l.Pieces[k][0])+" m to "+N6(l.Pieces[k][1])+" m along the purlin, length "+N6(l.Pieces[k][1]-l.Pieces[k][0])+" m.");
   foreach(var k in l.Checks)Line(b,k.Name+" ("+k.Clause+")",k.Formula+" = "+N6(k.Capacity)+" "+k.Unit+"; demand "+N6(k.Demand)+" "+k.Unit+"; ratio "+N6(k.Ratio)+" : "+Status(k.Ok));
   foreach(var pr in l.Problems)b.AppendLine("REVIEW: "+pr+".");foreach(var n in l.Notes)b.AppendLine("NOTE: "+n);return;}
  Heading(b,r.Lap.Simple?"06B  SPLICES AT THE SUPPORTS (SIMPLE SPANS)":l.Line?"06B  SPLICING PLAN OF THE PURLIN LINE":i.Sleeved?"06B  SLEEVED SPLICES OF THE CONTINUOUS PURLIN":"06B  LAPS / SPLICES OF THE CONTINUOUS PURLIN");
  Line(b,(l.Simple?"Splices":i.Sleeved?"Sleeves":"Laps")+(l.Choice.Length>0?" ("+l.Choice+")":""),l.Describe()+".");
  if(l.Line){Line(b,"Splicing plan ("+i.Splices.ToLowerInvariant()+")",i.Splices==PurlinDesignInput.SpliceModes[0]?"splices only at supports; the fewest splices that keep every piece within the "+N6(i.StockLength)+" m stock (each piece as long as the stock allows from the left end), then a splice added at any support whose hogging fails without the "+(i.Sleeved?"sleeve":"lap")+"; between splices the purlin runs continuous over the supports.":"a splice at every interior support.");
   if(!l.Spliced.Any())Line(b,"Splices","none - the whole line is one piece.");foreach(var s in l.Spliced)Line(b,"Splice at S"+s+" (x = "+N6(l.X[s])+" m)",(l.Why!=null&&s<l.Why.Length&&l.Why[s]!=""?l.Why[s]:"planned")+".");
   var free=Enumerable.Range(1,Math.Max(0,l.X.Length-2)).Where(s=>!l.At[s]).ToList();if(free.Count>0)Line(b,"Supports without a splice",string.Join(", ",free.Select(s=>"S"+s))+" - the purlin is continuous over them (single section, hogging checked as unspliced).");}
  for(int k=0;k<l.Pieces.Count;k++)Line(b,"Piece "+(k+1),"from "+N6(l.Pieces[k][0])+" m to "+N6(l.Pieces[k][1])+" m along the purlin, length "+N6(l.Pieces[k][1]-l.Pieces[k][0])+" m.");
  foreach(var c in r.Cases)foreach(var g in c.Regions.Where(q=>q.Kind=="support"&&q.Lapped))Line(b,"Hogging at S"+g.Support+", "+c.Name,"M support = "+N6(-g.MFull)+" kN.m; "+(i.Sleeved?"the sleeve alone at the butt, purlin + sleeve between the bolt lines (M / 2), the purlin alone past the sleeve: governing ":"one section carries max(M / 2 inside the lap, M beyond the lap end) = ")+N6(-g.M)+" kN.m.");
  foreach(var k in l.Checks)Line(b,k.Name+" ("+k.Clause+")",k.Formula+" = "+N6(k.Capacity)+" "+k.Unit+"; demand "+N6(k.Demand)+" "+k.Unit+"; ratio "+N6(k.Ratio)+" : "+Status(k.Ok));
  foreach(var pr in l.Problems)b.AppendLine("REVIEW: "+pr+".");foreach(var n in l.Notes)b.AppendLine("NOTE: "+n);}
 /* B4 lip, C3.1.4 distortional, C3.4 web crippling, sag rods - computed from the code (v16.3.21) */
 static void Checks(StringBuilder b,PurlinDesignInput i,PurlinDesignResult r){var l=r.Lip;double t=i.Profile.T;
  if(l!=null&&r.FlangeStiffened){Heading(b,"05B  EDGE STIFFENER (LIP) OF THE COMPRESSION FLANGE (AISI S100 B4, B3.2)");
   Line(b,"S = 1.28 sqrt(E / f)","1.28 sqrt("+N6(i.E)+" / "+N6(i.Fy)+") = "+N6(l.S)+"; w / t = "+N6(l.WOverT)+"; 0.328 S = "+N6(.328*l.S)+".");
   if(l.Full)Line(b,"w / t <= 0.328 S","flange fully effective without a lip check; k = 4.");
   else{Line(b,"Ia = 399 t^4 ((w/t)/S - 0.328)^3 <= t^4 (115 (w/t)/S + 5)","Ia = "+N6(l.Ia)+" mm4.");Line(b,"Is = d^3 t / 12 (lip flat d = "+N6(i.Profile.Lip-t)+" mm)","Is = "+N6(l.Is)+" mm4.");
    Line(b,"RI = Is / Ia <= 1","RI = "+N6(l.RI)+(l.RI<1?" (lip smaller than needed: k and the lip are reduced)":" (lip adequate)")+".");
    Line(b,"n = 0.582 - (w/t) / (4 S) >= 1/3","n = "+N6(l.N)+"; D / w = "+N6(l.Dw)+".");
    Line(b,l.Dw<=.25?"k = 3.57 RI^n + 0.43 <= 4":"k = (4.82 - 5 D/w) RI^n + 0.43 <= 4","k = "+N6(l.K)+(l.InRange?"":" (D / w > 0.8: outside B4, taken at 0.8)")+".");}
   Line(b,"Lip effective width (B3.2, k = 0.43): ds' ; ds = ds' RI","ds' = "+N6(l.DsPrime)+" mm; ds = "+N6(l.Ds)+" mm (used in Se).");}
  var d=r.Dist;if(d!=null){Heading(b,"05C  DISTORTIONAL BUCKLING (AISI S100 C3.1.4, SIMPLIFIED METHOD FOR C AND Z)");
   Line(b,"kd = 0.6 (bo D / (ho t))^0.7, 0.5 <= kd <= 8","bo = "+N6(d.Bo)+", D = "+N6(d.D)+", ho = "+N6(d.Ho)+" mm; kd = "+N6(d.Kd)+".");
   Line(b,"Fd = beta kd pi^2 E / (12 (1 - mu^2)) (t / bo)^2, beta = 1","Fd = "+N6(d.Fd)+" MPa.");
   Line(b,"My = Sf Fy; Mcrd = Sf Fd","Sf = "+N6(d.Sf)+" mm3; My = "+N6(d.My)+" kN.m; Mcrd = "+N6(d.Mcrd)+" kN.m.");
   Line(b,"lambda_d = sqrt(My / Mcrd)","lambda_d = "+N6(d.LambdaD)+(d.LambdaD<=.673?" <= 0.673: Mnd = My":" > 0.673: Mnd = (1 - 0.22 (Mcrd/My)^0.5)(Mcrd/My)^0.5 My")+" = "+N6(d.Mnd)+" kN.m.");
   Line(b,"Ma = Mnd / 1.67","Ma = "+N6(d.Ma)+" kN.m (x 4/3 for the alternate wind cases).");
   Line(b,"Braced (top) flange in compression","M = "+N6(d.Mbraced)+" kN.m ("+(d.CaseBraced==""?"-":d.CaseBraced)+"); ratio "+N6(d.RatioBraced)+" : "+Status(d.RatioBraced<=1));
   Line(b,"Free (bottom) flange in compression"+(r.RApplies?" (spans under uplift by the R-factor method)":""),d.CaseFree==""?"none":"M = "+N6(d.Mfree)+" kN.m ("+d.CaseFree+"); ratio "+N6(d.RatioFree)+" : "+Status(d.RatioFree<=1));
   if(d.Range.Count>0)b.AppendLine("NOTE: outside the range of the simplified method ("+string.Join("; ",d.Range)+"); the formula is applied as given.");
   b.AppendLine("NOTE: no rotational restraint from the sheeting is taken (k_phi = 0, conservative).");}
  var c=r.Crip;if(c!=null){Heading(b,"05D  WEB CRIPPLING AT THE SUPPORTS (AISI S100 C3.4.1, C3.5.1)");b.AppendLine((c.Applies?"":"NOT APPLICABLE: ")+c.Why);
   Line(b,"Pn = C t^2 Fy (1 - CR sqrt(R/t))(1 + CN sqrt(N/t))(1 - Ch sqrt(h/t))","R = "+N6(c.R)+", N = "+N6(c.N)+", h = "+N6(c.H)+" mm; end (C 4, CR 0.14, CN 0.35, Ch 0.02): Pn = "+N6(c.PnEnd)+" kN, Pa = Pn / 1.75 = "+N6(c.PaEnd)+" kN; interior (C 13, CR 0.23, CN 0.14, Ch 0.01): Pn = "+N6(c.PnInt)+" kN, Pa = Pn / 1.65 = "+N6(c.PaInt)+" kN.");
   if(c.Pend>0)Line(b,"End reaction","P = "+N6(c.Pend)+" kN; ratio "+N6(c.RatioEnd)+(c.Applies?" : "+Status(c.RatioEnd<=1):""));
   if(c.Pint>0){Line(b,"Interior reaction","P = "+N6(c.Pint)+" kN; ratio "+N6(c.RatioInt)+(c.Applies?" : "+Status(c.RatioInt<=1):""));Line(b,"C3.5.1: (0.91 P / Pn + M / Mnlo) / (1.33 / 1.70)","= "+N6(c.Combined)+(c.Applies?" : "+Status(c.Combined<=1):""));}}
  var s=r.Rod;if(s!=null&&s.Rods>0){Heading(b,"06C  SAG RODS AND SHEETING RESTRAINT (ROD SIZE AND CONNECTION)");
   Line(b,"Slope component per purlin, governing case","wt = "+N6(s.Wt)+(s.Wlat>0?" + Z lateral thrust wn Ixy / Ix "+N6(s.Wlat):"")+" kN/m ("+s.Case+").");
   Line(b,"Force into one rod per purlin, F = "+(s.Rods==1?"1.25 wt (L/2)":"1.1 wt (L/3)"),"F = "+N6(s.Coef)+" x "+N6(s.Wt+s.Wlat)+" x "+N6(i.Span)+" = "+N6(s.F)+" kN.");
   Line(b,"Rod tension at the ridge, T = n F","n = "+s.Purlins+" purlins on one roof side; T = "+N6(s.T)+" kN (rods tied across the ridge; both sides balance).");
   Line(b,"Threaded rod: Ta = 0.75 Fu Ab / 2.00 (NSCP 510.3.6)","rod "+N6(s.Dia)+" mm, Ab = "+N6(s.Ab)+" mm2, Fu = "+N6(s.Fu)+" MPa: Ta = "+N6(s.Ta)+" kN; ratio "+N6(s.Ratio)+" : "+Status(s.Ratio<=1));
   Line(b,"Connection","separate rod pieces from purlin to purlin, each in its own "+N6(s.Hole)+" mm hole "+N6(s.FromTop)+" mm below the top flange; the holes of the pieces from below and from above are staggered "+N6(s.Stagger)+" mm along the purlin (never one hole); washer "+N6(s.Washer)+" mm and nut on both sides of the web at every rod end.");
   Line(b,"Rod piece forces","piece below purlin k: (k - 1) F, above: k F; most loaded piece (ridge tie) T = "+N6(s.T)+" kN.");
   Line(b,"Web pull-over at the washer: Pa = 1.5 t dw Fu / 3.0","1.5 x "+N6(t)+" x "+N6(s.Washer)+" x "+N6(i.PurlinFu)+" / 3.0 = "+N6(s.Pova)+" kN >= T "+N6(s.T)+" kN (ridge piece); ratio "+N6(s.PovRatio)+" : "+Status(s.PovRatio<=1));}}
 internal static string ReferenceSummary(PurlinDesignInput input,PurlinDesignResult r){var b=new StringBuilder();b.AppendLine("PURLIN DESIGN | AISI S100 ASD FLEXURE & DEFLECTION");b.AppendLine(input.Name+" | "+input.Profile.Name+" | "+input.Support);b.AppendLine(input.Profile.Source);
  b.AppendLine("METHOD SCOPE: flexure Ma = Se Fy / 1.67 with an approximate effective Se (compression flange and web effective widths), uplift by the R-factor method where it applies, and deflection. Not checked: "+string.Join("; ",r.NotChecked)+".");
  b.AppendLine("Section properties: "+(input.Properties.Verified?"user-supplied verified inputs":"calculated nonoverlapping rectangular plates; bends/radii neglected, NOT manufacturer-certified"));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"L={0:0.###}m; spacing={1:0.###}m; angle={2:0.###}deg; sag rods={3}; Fy={4:0.###}MPa; E={5:0.###}MPa",input.Span,input.Spacing,input.Angle,input.SagRods,input.Fy,input.E));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"Area={0:0.###}mm2; Ix={1:0.###}mm4; Iy={2:0.###}mm4; Ixy={3:0.###}mm4; Sx={4:0.###}mm3; Sy={5:0.###}mm3",input.Properties.Area,input.Properties.Ix,input.Properties.Iy,input.Properties.Ixy,input.Properties.Sx,input.Properties.Sy));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"Loads kPa: superimposed D={0:0.###}, Lr={1:0.###} ({4}, on the horizontal projection), Wp={2:0.###}, Ws={3:0.###}. Wind pressure toward the roof, suction taken as uplift whatever its typed sign.",input.Dead,r.Lr,input.WindPressure,input.WindSuction,input.LiveFromTable?"Table 205-3":"typed"));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"Effective section: flange lambda={0:0.###}, rho={1:0.###}; web lambda={2:0.###}, rho={3:0.###}; Se={4:0.###}mm3 (Se/Sx={5:0.###})",r.FlangeLambda,r.FlangeRho,r.WebLambda,r.WebRho,r.Se,r.SeRatio));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"Fb = Fy/1.67 = {0:0.###}MPa; uplift R = {1:0.##} ({2}); Cx={3:0.######}; Cy={4:0.######}",r.Fbx,r.R,r.RApplies?"R Fy/1.67 = "+N(r.FbUplift)+" MPa":"not applicable: "+string.Join("; ",r.RLimits),r.Cx,r.Cy));
  b.AppendLine("LOAD COMBINATIONS | kN/m, kN.m, ratio");foreach(var c in r.Cases)b.AppendLine(string.Format(CultureInfo.InvariantCulture,"{0,-26} Wx={1,10:0.######} Wy={2,10:0.######} Mx={3,10:0.######} My={4,10:0.######} interaction={5:0.######}{6}",c.Name,c.Normal,c.Tangential,c.Mx,c.My,c.Ratio,c.Unchecked?" NOT CHECKED (free flange)":""));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"Governing load cases: basic={0:0.######}; alternate={1:0.######}; limit <=1",r.Basic,r.Alternate));
  b.AppendLine("Allowable stress increase: none for the basic combinations (NSCP 2015 203.4.1); "+(input.AlternateIncrease?"4/3 only for the alternate basic combinations with wind (203.4.2)":"not used for the alternate combinations"));
  b.AppendLine(string.Format(CultureInfo.InvariantCulture,"Live deflection={0:0.###}mm / limit {1:0.###}mm; D+L deflection={2:0.###}mm / limit {3:0.###}mm; wind deflection={4:0.###}mm / limit {5:0.###}mm",r.LiveDeflection,r.LiveLimit,r.TotalDeflection,r.TotalLimit,r.WindDeflection,r.WindLimit));
  b.AppendLine(Disposition(r));
  b.AppendLine("CODE BASIS");
  b.AppendLine("NSCP 2015 Chapter 5 (AISI S100, ASD): flexure C3.1.1 with the effective section (B2.1, B2.3, B3.2, B4), distortional buckling C3.1.4, uplift R-factor D6.1.1, shear C3.2.1, bending and shear C3.3.1, web crippling C3.4.1 / C3.5.1; bolts and rods NSCP 510.3; load combinations NSCP 2015 203.4; deflection limits Table 107-1 (wind at 0.42 x C&C).");
  b.AppendLine("Mechanics: normal-axis Cx 1/8 (simple), 1/2 (cantilever), beam analysis for continuous spans and overhangs; along the slope the purlin spans between the sag rods (free tip of a cantilever). Z sections: unsymmetric bending with Ixy.");
  return b.ToString();}
}
}
