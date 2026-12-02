using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Pile Cap Design (owner, 2 December 2026: "another tab sa tabi niya design of pile cap, again mamili na lang ako ng support na idedesign niya tapos yung
   design ng piles kukunin sa pile capacity"; "gandahan mo ang presentation ... lagyan ng drawings illustrations etc. 3D or 2D").
   - Loads: the STAAD support reactions of the chosen node (.ANL SUPPORT REACTIONS or the pasted table); service combinations (dead factor 1.0 / 0.6,
     ASD) give the pile loads, factored ones (strength) the cap design.
   - Piles: the diameters, lengths and allowable compression / tension / shear of the Pile Capacity sheet (link "pile-capacity").
   - Number of piles and their layout chosen by the app: the fewest piles (standard groups 1 - 16) whose most loaded pile stays within the allowable
     compression, tension and shear; with "Automatic" diameter, the one with the least pile concrete. Spacing 3 D, edge distance max(D, D/2 + 150 mm).
   - Cap (NSCP 2015 Chapter 13 / 22): thickness from one-way shear at d from the column face, two-way shear around the column and around a corner pile
     (piles within D/2 of a section counted in part, 413.4.2.5 / ACI 318-14 13.4.2.5), flexure at the column faces, minimum steel 0.0018 b h. */
sealed class PileOption {public double D,L,Compression,Tension,Shear;public string Bars="",Spiral="";}
sealed class CapLoad {public string Case="",Title="";public bool Factored;public double P,Mx,Mz,Hx,Hz;public double H{get{return Math.Sqrt(Hx*Hx+Hz*Hz);}}}
sealed class CapPile {public int No;public double X,Z;}
sealed class PileCapInput {
 public string Node="";public double ColumnX=500,ColumnZ=500,Fc=28,Fy=420,Bar=20,Cover=75,Embed=75,GammaC=24,GammaSoil=18,CutOff=1.5,Diameter;/* Diameter 0 = automatic */
 public List<PileOption> Piles=new List<PileOption>();public List<CapLoad> Loads=new List<CapLoad>();
 /* unit costs for the most economical choice (owner, 2 December 2026: "piliin ang most economical"); 0 = relative weights (pile concrete 1.5, cap concrete 1.0, rebar 0.0125 per kg) */
 public double CostPile,CostCap,CostSteel;/* top and side bars (owner, 2 December 2026: "pati ba rebar ng pile cap?") */public double TopBar=16,SideBar=16;/* eccentric cap (owner, 2 December 2026: "if pwedeng eccentric"): the column centre from the cap / pile group centre (mm) */public double OffsetX,OffsetZ;public string PileBars="";public double PileBarDia;
}
sealed class PileCheck {public string Name,Clause,Demand,Capacity,Result;public double Ratio=double.NaN;}
sealed class PileCapResult {
 public PileOption Pile;public int N;/* column centre from the cap centre (m) */public double Ex,Ez;public List<CapPile> Layout=new List<CapPile>();public double S,Edge,Lx,Lz,H,D,Weight,SoilWeight;
 public CapLoad GovMax,GovMin,GovH,GovFactored;public double Pmax,Pmin,Hpile;public List<double[]> PileLoads=new List<double[]>();/* per service case: P per pile */
 public double MuX,MuZ,AsX,AsZ,AsMin,VuX,VuZ,PhiVcX,PhiVcZ,VuPunch,PhiVcPunch,B0,VuCorner,PhiVcCorner,B0Corner;public int BarsX,BarsZ;public double SpacingX,SpacingZ;
 public List<PileCheck> Checks=new List<PileCheck>();public List<string> Notes=new List<string>();public List<string[]> Tried=new List<string[]>();
 /* quantities and the cost used to choose the most economical design; the designs compared */
 /* top mat, side bars, development of the bottom bars and anchorage of the pile bars */
 public double MuTop,AsTop,SpacingTop,SideCount,SideSpacing,LdBottom,LdhBottom,AvailBottom,LdPile,AvailPile;public int BarsTop;public bool Hooked,SideBars;
 public double PileConcrete,CapConcrete,Steel,Cost;public bool Priced;public List<string[]> Compared=new List<string[]>();
 public bool Ok{get{return Checks.All(c=>c.Result=="OK");}}
}
static class PileCap {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal static string F(double v,string f="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(f,Ci);}
 internal static readonly int[] Groups={1,2,3,4,5,6,7,8,9,10,12,15,16};
 /* standard pile groups, centred on the column; s = spacing (m) */
 internal static List<CapPile> Layout(int n,double s){var p=new List<double[]>();double h=s*Math.Sqrt(3)/2;
  switch(n){case 1:p.Add(new[]{0.0,0});break;case 2:p.Add(new[]{-s/2,0});p.Add(new[]{s/2,0});break;
   case 3:p.Add(new[]{-s/2,-h/3});p.Add(new[]{s/2,-h/3});p.Add(new[]{0,2*h/3});break;
   case 4:foreach(var a in new[]{-1,1})foreach(var b in new[]{-1,1})p.Add(new[]{a*s/2,b*s/2});break;
   case 5:double q=s/Math.Sqrt(2);foreach(var a in new[]{-1,1})foreach(var b in new[]{-1,1})p.Add(new[]{a*q,b*q});p.Add(new[]{0.0,0});break;
   case 7:for(int i=0;i<6;i++){double t=i*Math.PI/3;p.Add(new[]{s*Math.Cos(t),s*Math.Sin(t)});}p.Add(new[]{0.0,0});break;
   default:{int cols=n==6?3:n==8?4:n==9?3:n==10?5:n==12?4:n==15?5:4,rows=n/cols;for(int i=0;i<cols;i++)for(int j=0;j<rows;j++)p.Add(new[]{(i-(cols-1)/2.0)*s,(j-(rows-1)/2.0)*s});break;}}
  return p.Select((x,i)=>new CapPile{No=i+1,X=Math.Round(x[0],4),Z=Math.Round(x[1],4)}).ToList();}
 /* pile load of the rigid cap: P/n ± Mx z / Σz² ± Mz x / Σx² (moment signs taken the worst way); x along global X, z along Z */
 /* pile reactions with the column at (ex, ez) from the group centre: P/n + P (ex x / Σx² + ez z / Σz²) ± |Mx| |z| / Σz² ± |Mz| |x| / Σx² (moments the worst way); max = the largest, else the smallest */
 internal static double[] PileForces(List<CapPile> pl,double P,double Mx,double Mz,double ex,double ez,bool max){double sx=pl.Sum(p=>p.X*p.X),sz=pl.Sum(p=>p.Z*p.Z);int n=pl.Count;double sg=max?1:-1;
  return pl.Select(p=>P/n+(sx>1e-9?P*ex*p.X/sx:0)+(sz>1e-9?P*ez*p.Z/sz:0)+sg*((sz>1e-9?Math.Abs(Mx)*Math.Abs(p.Z)/sz:0)+(sx>1e-9?Math.Abs(Mz)*Math.Abs(p.X)/sx:0))).ToArray();}
 internal static double[] PileForces(PileCapResult r,CapLoad l,double P,bool max){return PileForces(r.Layout,P,l.Mx,l.Mz,r.Ex,r.Ez,max);}
 static CapPile Rel(PileCapResult r,int i){var p=r.Layout[i];return new CapPile{No=p.No,X=p.X-r.Ex,Z=p.Z-r.Ez};}
 internal static double[] PileForces(List<CapPile> pl,double P,double Mx,double Mz){double sx=pl.Sum(p=>p.X*p.X),sz=pl.Sum(p=>p.Z*p.Z);int n=pl.Count;
  return pl.Select(p=>P/n+(sz>1e-9?Mx*p.Z/sz:0)+(sx>1e-9?Mz*p.X/sx:0)).ToArray();}
 static double Worst(List<CapPile> pl,double P,double Mx,double Mz,bool max){double sx=pl.Sum(p=>p.X*p.X),sz=pl.Sum(p=>p.Z*p.Z);int n=pl.Count;double best=max?double.MinValue:double.MaxValue;
  foreach(var p in pl){double v=P/n+(sz>1e-9?Math.Abs(Mx)*Math.Abs(p.Z)/sz:0)*(max?1:-1)+(sx>1e-9?Math.Abs(Mz)*Math.Abs(p.X)/sx:0)*(max?1:-1);best=max?Math.Max(best,v):Math.Min(best,v);}return best;}
 /* the fraction of a pile reaction outside a section (ACI 318-14 13.4.2.5): centre at least D/2 outside = all, at least D/2 inside = none, linear between */
 internal static double Outside(double dist,double D){if(dist>=D/2)return 1;if(dist<=-D/2)return 0;return (dist+D/2)/D;}
 internal static PileCapResult Design(PileCapInput inp){if(inp.Piles.Count==0)throw new Exception("No pile capacities: calculate the Pile Capacity sheet first (its diameters, lengths and capacities are taken here).");
  var service=inp.Loads.Where(l=>!l.Factored).ToList();var factored=inp.Loads.Where(l=>l.Factored).ToList();if(service.Count==0)throw new Exception("No service load combination of node "+inp.Node+" (dead load factor 1.0 or 0.6).");
  if(factored.Count==0)throw new Exception("No factored load combination of node "+inp.Node+" (strength design).");
  /* the pile bar size for the anchorage in the cap (from the Pile Capacity bars, "9-Ø20") */
  var options0=inp.Diameter>0?inp.Piles.Where(p=>Math.Abs(p.D-inp.Diameter)<1e-6).ToList():inp.Piles;
  var options=inp.Diameter>0?inp.Piles.Where(p=>Math.Abs(p.D-inp.Diameter)<1e-6).ToList():inp.Piles;if(options.Count==0)throw new Exception("Pile Ø "+F(inp.Diameter)+" is not in the Pile Capacity sheet.");
  /* every diameter: the fewest piles that carry the service loads, then the full cap design; the cheapest of these is chosen */
  var tried=new List<string[]>();var designs=new List<PileCapResult>();
  foreach(var pile in options){var bm=Regex.Match(pile.Bars??"",@"Ø\s*(\d+)");inp.PileBarDia=bm.Success?double.Parse(bm.Groups[1].Value,Ci):20;foreach(int n in Groups){var r=Group(inp,pile,n,service,factored);bool ok=Pass(r,pile);tried.Add(new[]{"Ø "+F(pile.D),F(pile.L),n.ToString(Ci),F(r.Pmax,"0")+" / "+F(pile.Compression,"0"),F(r.Pmin,"0")+" / -"+F(pile.Tension,"0"),F(r.Hpile,"0")+" / "+F(pile.Shear,"0"),ok?"OK":"-"});
    if(!ok)continue;Cap(inp,r,factored);Price(inp,r);designs.Add(r);break;}}
  PileCapResult best=designs.OrderBy(x=>x.Cost).FirstOrDefault();
  if(best==null){best=Group(inp,options.OrderByDescending(p=>p.Compression).First(),16,service,factored);Cap(inp,best,factored);Price(inp,best);best.Notes.Add("No pile group of up to 16 piles carries the loads: take a larger diameter or longer piles in the Pile Capacity sheet.");}
  best.Tried=tried;best.Compared=designs.OrderBy(x=>x.Cost).Select(x=>new[]{"Ø "+F(x.Pile.D),x.N.ToString(Ci),F(x.Lx*1000,"0")+" × "+F(x.Lz*1000,"0")+" × "+F(x.H*1000,"0"),F(x.PileConcrete,"0.00"),F(x.CapConcrete,"0.00"),F(x.Steel,"0"),(x.Priced?"PHP ":"")+F(x.Cost,x.Priced?"#,##0":"0.00"),x==best?"chosen":""}).ToList();return best;}
 /* cost: pile concrete n A L, cap concrete Lx Lz h, cap steel (bottom bars both ways at their lengths, 7850 kg/m³) */
 static void Price(PileCapInput inp,PileCapResult r){double A=Math.PI*r.Pile.D*r.Pile.D/4e6,ab=Math.PI*inp.Bar*inp.Bar/4e6;r.PileConcrete=r.N*A*r.Pile.L;r.CapConcrete=r.Lx*r.Lz*r.H;
  double at2=Math.PI*inp.TopBar*inp.TopBar/4e6,as2=Math.PI*inp.SideBar*inp.SideBar/4e6;r.Steel=(r.BarsX*(r.Lx-2*inp.Cover/1000+2*r.H*0.5)+r.BarsZ*(r.Lz-2*inp.Cover/1000+2*r.H*0.5))*ab*7850+2*r.BarsTop*Math.Max(r.Lx,r.Lz)*at2*7850+(r.SideBars?r.SideCount*2*(r.Lx+r.Lz)*as2*7850:0);
  r.Priced=inp.CostPile>0&&inp.CostCap>0&&inp.CostSteel>0;r.Cost=r.Priced?r.PileConcrete*inp.CostPile+r.CapConcrete*inp.CostCap+r.Steel*inp.CostSteel:1.5*r.PileConcrete+r.CapConcrete+0.0125*r.Steel;}
 static bool Pass(PileCapResult r,PileOption p){return r.Pmax<=p.Compression+1e-6&&-r.Pmin<=p.Tension+1e-6&&r.Hpile<=p.Shear+1e-6;}
 static PileCapResult Group(PileCapInput inp,PileOption pile,int n,List<CapLoad> service,List<CapLoad> factored){var r=new PileCapResult{Pile=pile,N=n};double D=pile.D/1000;
  r.S=3*D;r.Edge=Math.Max(D,D/2+0.15);r.Layout=Layout(n,r.S);
  double hx=n==1?0:r.Layout.Max(p=>Math.Abs(p.X)),hz=n==1?0:r.Layout.Max(p=>Math.Abs(p.Z));
  r.Ex=inp.OffsetX/1000;r.Ez=inp.OffsetZ/1000;r.Lx=Math.Max(2*(hx+r.Edge),2*(Math.Abs(r.Ex)+inp.ColumnX/2000+0.15));r.Lz=Math.Max(2*(hz+r.Edge),2*(Math.Abs(r.Ez)+inp.ColumnZ/2000+0.15));r.Lx=Math.Ceiling(r.Lx*20-1e-9)/20;r.Lz=Math.Ceiling(r.Lz*20-1e-9)/20;
  r.H=Math.Max(0.6,Math.Ceiling((D+0.3)*20)/20);if(n==1)r.H=Math.Max(0.6,Math.Ceiling(D*20)/20);Weights(inp,r);
  foreach(var l in service){double P=l.P+r.Weight+r.SoilWeight;/* the cap and soil weight act at the group centre, the column load at the column */double mx=PileForces(r.Layout,l.P,l.Mx,l.Mz,r.Ex,r.Ez,true).Max()+(r.Weight+r.SoilWeight)/r.N,mn=PileForces(r.Layout,l.P,l.Mx,l.Mz,r.Ex,r.Ez,false).Min()+(r.Weight+r.SoilWeight)/r.N;
   if(r.GovMax==null||mx>r.Pmax){r.Pmax=mx;r.GovMax=l;}if(r.GovMin==null||mn<r.Pmin){r.Pmin=mn;r.GovMin=l;}double h=l.H/n;if(r.GovH==null||h>r.Hpile){r.Hpile=h;r.GovH=l;}}
  return r;}
 static void Weights(PileCapInput inp,PileCapResult r){r.Weight=r.Lx*r.Lz*r.H*inp.GammaC;r.SoilWeight=r.Lx*r.Lz*Math.Max(0,inp.CutOff-r.H)*inp.GammaSoil;}
 /* the cap: thickness from shear, then flexure */
 static void Cap(PileCapInput inp,PileCapResult r,List<CapLoad> factored){double D=r.Pile.D/1000,cx=inp.ColumnX/1000,cz=inp.ColumnZ/1000,fc=inp.Fc,fy=inp.Fy,db=inp.Bar/1000;
  r.Checks.Clear();r.PileLoads.Clear();
  for(int iter=0;iter<60;iter++){r.D=r.H-(inp.Embed+inp.Cover)/1000-db;Weights(inp,r);ShearChecks(inp,r,factored,D,cx,cz,fc);
   bool ok=r.VuX<=r.PhiVcX&&r.VuZ<=r.PhiVcZ&&(r.N==1||r.VuPunch<=r.PhiVcPunch)&&(r.N<=1||r.VuCorner<=r.PhiVcCorner);if(ok)break;r.H=Math.Round(r.H+0.05,3);}
  /* flexure at the column faces */
  r.MuX=0;r.MuZ=0;foreach(var l in factored){var pf=PileForces(r,l,l.P,true);double mx=0,mz=0,mx2=0,mz2=0;
   for(int i=0;i<r.N;i++){var p=Rel(r,i);if(p.X>cx/2)mx+=pf[i]*(p.X-cx/2);if(-p.X>cx/2)mx2+=pf[i]*(-p.X-cx/2);if(p.Z>cz/2)mz+=pf[i]*(p.Z-cz/2);if(-p.Z>cz/2)mz2+=pf[i]*(-p.Z-cz/2);}
   double m1=Math.Max(mx,mx2),m2=Math.Max(mz,mz2);if(Math.Max(m1,m2)>Math.Max(r.MuX,r.MuZ)||r.GovFactored==null)r.GovFactored=l;r.MuX=Math.Max(r.MuX,m1);r.MuZ=Math.Max(r.MuZ,m2);}
  r.AsMin=0.0018*r.H*1e3;/* mm² per mm width */double d=r.D*1000;
  Func<double,double,double> AsReq=(mu,b)=>{if(mu<=0)return 0;double Rn=mu*1e6/(0.9*b*d*d),rho=0.85*fc/fy*(1-Math.Sqrt(Math.Max(0,1-2*Rn/(0.85*fc))));return rho*b*d;};
  double bz=r.Lz*1000,bx=r.Lx*1000;/* bars along X spread over the width Lz (moment MuX), bars along Z over Lx */
  r.AsX=Math.Max(AsReq(r.MuX,bz),r.AsMin*bz);r.AsZ=Math.Max(AsReq(r.MuZ,bx),r.AsMin*bx);double ab=Math.PI*inp.Bar*inp.Bar/4;
  r.BarsX=(int)Math.Ceiling(r.AsX/ab-1e-9);r.BarsZ=(int)Math.Ceiling(r.AsZ/ab-1e-9);/* spacing in 25 mm steps, at most 300 mm (owner, 2 December 2026: "by 25mm ang spacing"); the bar count follows the spacing */double cl=2*inp.Cover;
  r.SpacingX=Math.Min(300,Math.Floor((bz-cl)/Math.Max(1,r.BarsX-1)/25)*25);r.SpacingZ=Math.Min(300,Math.Floor((bx-cl)/Math.Max(1,r.BarsZ-1)/25)*25);if(r.SpacingX<25)r.SpacingX=25;if(r.SpacingZ<25)r.SpacingZ=25;
  r.BarsX=Math.Max(r.BarsX,(int)Math.Ceiling((bz-cl)/r.SpacingX-1e-9)+1);r.BarsZ=Math.Max(r.BarsZ,(int)Math.Ceiling((bx-cl)/r.SpacingZ-1e-9)+1);
  /* top bars: negative moment from piles in tension (factored) and the factored cap + soil weight on the overhang; at least 0.0009 b h (a nominal top mat) */
  {double wTop=1.2*(inp.GammaC*r.H+inp.GammaSoil*Math.Max(0,inp.CutOff-r.H));double ox=r.Lx/2+Math.Abs(r.Ex)-cx/2,oz=r.Lz/2+Math.Abs(r.Ez)-cz/2;double mt=Math.Max(wTop*r.Lz*ox*ox/2,wTop*r.Lx*oz*oz/2);
   foreach(var l in factored){var pf=PileForces(r,l,l.P,false);double a=0,b2=0,c2=0,d2=0;for(int i=0;i<r.N;i++){if(pf[i]>=0)continue;var p=Rel(r,i);double q=-pf[i];if(p.X>cx/2)a+=q*(p.X-cx/2);if(-p.X>cx/2)b2+=q*(-p.X-cx/2);if(p.Z>cz/2)c2+=q*(p.Z-cz/2);if(-p.Z>cz/2)d2+=q*(-p.Z-cz/2);}
    mt=Math.Max(mt,Math.Max(Math.Max(a,b2),Math.Max(c2,d2))+0);}
   r.MuTop=mt;double dtop=r.H*1000-inp.Cover-inp.TopBar/2;double bw=Math.Max(r.Lx,r.Lz)*1000;double Rn=mt*1e6/(0.9*bw*dtop*dtop);double rho=0.85*fc/fy*(1-Math.Sqrt(Math.Max(0,1-2*Rn/(0.85*fc))));
   r.AsTop=Math.Max(rho*bw*dtop,0.0009*r.H*1000*bw);double at=Math.PI*inp.TopBar*inp.TopBar/4;int n=(int)Math.Ceiling(r.AsTop/at-1e-9);r.SpacingTop=Math.Min(300,Math.Floor((bw-2*inp.Cover)/Math.Max(1,n-1)/25)*25);if(r.SpacingTop<25)r.SpacingTop=25;
   r.BarsTop=Math.Max(n,(int)Math.Ceiling((bw-2*inp.Cover)/r.SpacingTop-1e-9)+1);}
  /* side face bars for d > 900 mm (skin reinforcement), spacing <= 300 */
  r.SideBars=r.D*1000>900;if(r.SideBars){double clearH=r.H*1000-2*inp.Cover-inp.Bar-inp.TopBar;r.SideCount=Math.Max(1,Math.Ceiling(clearH/300)-1);r.SideSpacing=Math.Floor(clearH/(r.SideCount+1)/25)*25;}
  /* development of the bottom bars past the column face (ACI 318-14 25.4.2.2 / 25.4.3): straight when the overhang allows, else 90-degree hooks */
  {double bb=inp.Bar,sq=Math.Sqrt(fc);r.LdBottom=Math.Max(300,(bb<=19?fy/(2.1*sq):fy/(1.7*sq))*bb);r.LdhBottom=Math.Max(Math.Max(8*bb,150),0.24*fy/sq*bb);
   r.AvailBottom=Math.Min(r.Lx/2-Math.Abs(r.Ex)-cx/2,r.Lz/2-Math.Abs(r.Ez)-cz/2)*1000-inp.Cover;r.Hooked=r.AvailBottom<r.LdBottom;}
  /* pile bars into the cap: compression development ldc = max(0.24 fy/sqrt(fc'), 0.043 fy) db (25.4.9), tension ld when a pile is in tension */
  {double pb=inp.PileBarDia>0?inp.PileBarDia:20,sq=Math.Sqrt(fc);r.LdPile=Math.Max(Math.Max(0.24*fy/sq,0.043*fy)*pb,200);if(r.Pmin<0)r.LdPile=Math.Max(r.LdPile,(pb<=19?fy/(2.1*sq):fy/(1.7*sq))*pb);r.AvailPile=r.H*1000-inp.Cover-inp.Embed;}
  /* checks */
  var p0=r.Pile;Add(r,"Pile compression (most loaded pile, service)","Pile Capacity",r.Pmax,p0.Compression,"kN");
  r.Checks.Add(new PileCheck{Name="Pile tension (least loaded pile, service)",Clause="Pile Capacity",Demand=r.Pmin<0?F(-r.Pmin,"0")+" kN":"none (all in compression)",Capacity=F(p0.Tension,"0")+" kN",Ratio=r.Pmin<0?-r.Pmin/p0.Tension:0,Result=r.Pmin<0&&-r.Pmin>p0.Tension?"NOT OK":"OK"});
  Add(r,"Pile shear (lateral, service)","Pile Capacity",r.Hpile,p0.Shear,"kN");
  Add(r,"One-way shear along X (at d from the column face)","NSCP 422.5",r.VuX,r.PhiVcX,"kN");Add(r,"One-way shear along Z","NSCP 422.5",r.VuZ,r.PhiVcZ,"kN");
  if(r.N>1)Add(r,"Two-way shear around the column","NSCP 422.6",r.VuPunch,r.PhiVcPunch,"kN");if(r.N>1)Add(r,"Two-way shear around a corner pile","NSCP 422.6",r.VuCorner,r.PhiVcCorner,"kN");
  r.Checks.Add(new PileCheck{Name="Flexure, bars along X ("+r.BarsX+"-Ø"+F(inp.Bar)+" @ "+F(r.SpacingX,"0")+")",Clause="NSCP 413.2 / 407.6",Demand=F(r.AsX,"0")+" mm² req.",Capacity=F(r.BarsX*ab,"0")+" mm²",Ratio=r.AsX/(r.BarsX*ab),Result="OK"});
  r.Checks.Add(new PileCheck{Name="Flexure, bars along Z ("+r.BarsZ+"-Ø"+F(inp.Bar)+" @ "+F(r.SpacingZ,"0")+")",Clause="NSCP 413.2 / 407.6",Demand=F(r.AsZ,"0")+" mm² req.",Capacity=F(r.BarsZ*ab,"0")+" mm²",Ratio=r.AsZ/(r.BarsZ*ab),Result="OK"});
  r.Checks.Add(new PileCheck{Name="Top bars ("+r.BarsTop+"-Ø"+F(inp.TopBar)+" @ "+F(r.SpacingTop,"0")+" each way)",Clause="NSCP 413.2 / nominal 0.0009 b h",Demand=F(r.AsTop,"0")+" mm² req.",Capacity=F(r.BarsTop*Math.PI*inp.TopBar*inp.TopBar/4,"0")+" mm²",Ratio=r.AsTop/(r.BarsTop*Math.PI*inp.TopBar*inp.TopBar/4),Result="OK"});
  r.Checks.Add(new PileCheck{Name="Development of the bottom bars ("+(r.Hooked?"90° hooks":"straight")+")",Clause="NSCP 425.4",Demand=F(r.Hooked?r.LdhBottom:r.LdBottom,"0")+" mm",Capacity=F(r.AvailBottom,"0")+" mm available",Ratio=(r.Hooked?r.LdhBottom:r.LdBottom)/r.AvailBottom,Result=(r.Hooked?r.LdhBottom:r.LdBottom)<=r.AvailBottom+1e-6?"OK":"NOT OK"});
  r.Checks.Add(new PileCheck{Name="Pile bars into the cap ("+(r.Pmin<0?"tension":"compression")+" development)",Clause="NSCP 425.4",Demand=F(r.LdPile,"0")+" mm",Capacity=F(r.AvailPile,"0")+" mm (h - cover - embedment)",Ratio=r.LdPile/r.AvailPile,Result=r.LdPile<=r.AvailPile+1e-6?"OK":"hook the bars"});
  /* pile loads for the table (the largest of each pile) */foreach(var l in inp.Loads.Where(x=>!x.Factored))r.PileLoads.Add(PileForces(r,l,l.P,true).Select(v=>v+(r.Weight+r.SoilWeight)/r.N).ToArray());}
 static void Add(PileCapResult r,string name,string clause,double dem,double cap,string unit){r.Checks.Add(new PileCheck{Name=name,Clause=clause,Demand=F(dem,"0.0")+" "+unit,Capacity=F(cap,"0.0")+" "+unit,Ratio=cap>0?dem/cap:double.NaN,Result=dem<=cap+1e-6?"OK":"NOT OK"});}
 static void ShearChecks(PileCapInput inp,PileCapResult r,List<CapLoad> factored,double D,double cx,double cz,double fc){double d=r.D,phi=0.75,lam=1;
  r.VuX=0;r.VuZ=0;r.VuPunch=0;r.VuCorner=0;
  foreach(var l in factored){var pf=PileForces(r,l,l.P,true);double vx1=0,vx2=0,vz1=0,vz2=0,vp=0;
   for(int i=0;i<r.N;i++){var p=Rel(r,i);double q=pf[i];vx1+=q*Outside(p.X-(cx/2+d),D);vx2+=q*Outside(-p.X-(cx/2+d),D);vz1+=q*Outside(p.Z-(cz/2+d),D);vz2+=q*Outside(-p.Z-(cz/2+d),D);
    /* outside the column perimeter at d/2: the larger of the two distances */double ox=Math.Abs(p.X)-(cx/2+d/2),oz=Math.Abs(p.Z)-(cz/2+d/2);vp+=q*Outside(Math.Max(ox,oz),D);r.VuCorner=Math.Max(r.VuCorner,q);}
   r.VuX=Math.Max(r.VuX,Math.Max(vx1,vx2));r.VuZ=Math.Max(r.VuZ,Math.Max(vz1,vz2));r.VuPunch=Math.Max(r.VuPunch,vp);}
  double sq=Math.Sqrt(fc);r.PhiVcX=phi*0.17*lam*sq*r.Lz*1000*d*1000/1000;r.PhiVcZ=phi*0.17*lam*sq*r.Lx*1000*d*1000/1000;
  r.B0=2*(cx+d+cz+d);double beta=Math.Max(cx,cz)/Math.Min(cx,cz);double vc=Math.Min(0.33,Math.Min(0.17*(1+2/beta),0.083*(2+40*d/r.B0)))*lam*sq;r.PhiVcPunch=phi*vc*r.B0*1000*d*1000/1000;
  /* corner pile: perimeter at d/2 around the pile, cut by the two cap edges */double e=r.Edge;r.B0Corner=Math.Min(Math.PI*(D+d),2*e+Math.PI*(D+d)/4);double vc2=Math.Min(0.33,0.083*(2+20*d/r.B0Corner))*lam*sq;r.PhiVcCorner=phi*vc2*r.B0Corner*1000*d*1000/1000;}
 /* service or factored: by the dead load factor of the combination (1.0 / 0.6 service; 1.2, 1.4, 0.9, 1.53 ... factored); the combination numbers of the
    app's Load Combinations sheet (1000 / 3000 strength, 2000 / 4000 / 5000 service) when the factors are not known */
 internal static bool IsFactored(string caseId,Dictionary<string,Dictionary<string,double>> combos,HashSet<string> dead){Dictionary<string,double> f;
  if(combos!=null&&combos.TryGetValue(caseId,out f)){var df=f.Where(k=>dead.Contains(k.Key)).Select(k=>k.Value).DefaultIfEmpty(double.NaN).Max();if(!double.IsNaN(df))return !(Math.Abs(df-1)<1e-6||Math.Abs(df-0.6)<1e-6);if(f.Values.Any(v=>v>1.0+1e-6))return true;return false;}
  int n;if(int.TryParse(caseId,out n)){if(n>=1000&&n<2000||n>=3000&&n<4000)return true;if(n>=2000&&n<3000||n>=4000&&n<6000)return false;}return false;}
 /* LOAD COMBINATION n ... followed by "case factor" pairs */
 internal static Dictionary<string,Dictionary<string,double>> Combinations(string text,out HashSet<string> dead,out Dictionary<string,string> titles){var c=new Dictionary<string,Dictionary<string,double>>();dead=new HashSet<string>();titles=new Dictionary<string,string>();string cur=null;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=Regex.Replace(raw.Trim(),@"^\d+\.\s+","");var m=Regex.Match(line,@"^LOAD\s+COMB(?:INATION)?\s+(\d+)\s*(.*)$",RegexOptions.IgnoreCase);
   if(m.Success){cur=m.Groups[1].Value;c[cur]=new Dictionary<string,double>();titles[cur]=m.Groups[2].Value.Trim();continue;}
   var l=Regex.Match(line,@"^LOAD\s+(\d+)\b(.*)$",RegexOptions.IgnoreCase);if(l.Success){cur=null;titles[l.Groups[1].Value]=l.Groups[2].Value.Trim();string t=l.Groups[2].Value.ToUpperInvariant();if(Regex.IsMatch(t,@"LOADTYPE\s+DEAD")||Regex.IsMatch(t,@"\b(DL|DEAD|SDL|SIDL)\b"))dead.Add(l.Groups[1].Value);continue;}
   if(cur!=null){var nums=Regex.Matches(line,@"(\d+)\s+(-?\d*\.?\d+)");if(nums.Count==0||Regex.IsMatch(line,@"^[A-Za-z]")){cur=null;continue;}foreach(Match x in nums)c[cur][x.Groups[1].Value]=double.Parse(x.Groups[2].Value,Ci);}}
  return c;}
 /* .ANL SUPPORT REACTIONS: "JOINT LOAD FORCE-X FORCE-Y FORCE-Z MOM-X MOM-Y MOM Z" (joint only on its first row) */
 internal static List<SupportReaction> AnlReactions(string text){var list=new List<SupportReaction>();bool inBlock=false;string joint="";
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=raw.Trim();if(Regex.IsMatch(line,@"SUPPORT\s+REACTIONS",RegexOptions.IgnoreCase)&&!Regex.IsMatch(raw,@"^\s*\d+\.\s")){inBlock=true;continue;}
   if(!inBlock)continue;if(Regex.IsMatch(line,@"^\*+|MEMBER\s+END|JOINT\s+DISPLACEMENT|STORY|FINISH|^\d+\.\s+[A-Z]",RegexOptions.IgnoreCase)&&!Regex.IsMatch(line,@"^JOINT\s+LOAD",RegexOptions.IgnoreCase)){if(Regex.IsMatch(line,@"MEMBER|DISPLACEMENT|FINISH|^\d+\.\s"))inBlock=false;continue;}
   var t=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);double v;if(t.Length<7||!t.All(x=>double.TryParse(x,NumberStyles.Float,Ci,out v)))continue;var n=t.Select(x=>double.Parse(x,NumberStyles.Float,Ci)).ToArray();
   int k=0;if(n.Length==8){joint=t[0];k=1;}else if(n.Length!=7)continue;if(joint=="")continue;
   list.Add(new SupportReaction{Node=joint,Case=t[k],Fx=n[k+1],Fy=n[k+2],Fz=n[k+3],Mx=n[k+4],My=n[k+5],Mz=n[k+6]});}
  return list;}
 /* the loads on the cap from a reaction (Y up): P = Fy, Mx about X, Mz about Z, Hx, Hz; with Z up the plan axes are X and Y */
 internal static CapLoad Load(SupportReaction r,bool zUp,bool factored,string title){return zUp?new CapLoad{Case=r.Case,Title=title,Factored=factored,P=r.Fz,Mx=r.Mx,Mz=r.My,Hx=r.Fx,Hz=r.Fy}:new CapLoad{Case=r.Case,Title=title,Factored=factored,P=r.Fy,Mx=r.Mx,Mz=r.Mz,Hx=r.Fx,Hz=r.Fz};}
}
}
