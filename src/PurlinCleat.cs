using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Purlin support: angle cleat welded to the rafter top flange and the purlin web bolted to its upstanding leg with machine bolts (ASTM A307)
   (owner, 6 December 2026: "isama mo na rin yung design ng support niya yung angle cleat at machine bolt"; "automatic design ... pero pwede
   paimodify ibigay realtime yung error"). Designed automatically (lightest cleat, then the fewest / smallest bolts that pass); any of the
   angle, bolt size, number of bolts or cleat length may be chosen and the checks then say which one fails.
   Bolts: one vertical line per purlin end in the web, single shear. The force normal to the roof (in the plane of the web) is bolt shear and
   bearing; the force along the slope (perpendicular to the web) is taken as bolt tension (cleat on either side, prying not counted) and bends
   the upstanding leg about its heel. NSCP 2015 Chapter 5 ASD: bolts 510.3 (A307 Fnt 310, Fnv 188 MPa, Omega 2.00), bearing on the cleat
   510.3.10, fillet welds 510.2 (E70); the cold-formed purlin web AISI S100 E3.3.1 bearing and E6.2 pull-over. */
class PurlinSupportForce {public string Case;public double Rn,Rt;}
class PurlinCleatCheck {public string Name,Clause,Formula;public double Demand,Capacity;public string Unit;public double Ratio{get{return Capacity>0?Demand/Capacity:double.PositiveInfinity;}}public bool Ok{get{return Ratio<=1+1e-9;}}}
class PurlinCleatDesign {
 public SteelProfile Angle;public double Length,Bolt,Hole,Edge,Pitch,FirstBolt,Weld,WeldMin,WeldMax;public int Bolts,Columns=1;public bool Automatic;
 public string Choice="";/* what was chosen by the app / by the user */
 /* welded purlin (v16.3.10): fillet weld size on the web, vertical length per line, lines per purlin end, length along the top of the leg */
 public bool Welded;public double WebWeld,WebWeldV,WebWeldTop;public int WebWeldLines;public string SupportName="";
 /* one line: the cleat, its fasteners and the weld to the support */
 public string Describe(){var f=CultureInfo.InvariantCulture;return PurlinCleat.Short(Angle)+" x "+Length.ToString("0",f)+" mm cleat, "+(Welded?WebWeld.ToString("0",f)+" mm fillet welds to the purlin web":Bolts+"-"+PurlinCleat.BoltName(Bolt)+" A307 machine bolts per purlin end")+", "+Weld.ToString("0",f)+" mm fillet welds to the "+(SupportName.StartsWith("Truss")?"top chord":"rafter");}
 public readonly List<PurlinCleatCheck> Checks=new List<PurlinCleatCheck>();public readonly List<string> Problems=new List<string>();public readonly List<string> Notes=new List<string>();
 /* governing demands: per purlin end (bolts) and per cleat (cleat, weld) */
 public PurlinSupportForce EndForce,CleatForce;public string Support="";
 public bool Ok{get{return Problems.Count==0&&Checks.Count>0&&Checks.All(c=>c.Ok);}}
 public double Worst{get{return Problems.Count>0?double.PositiveInfinity:Checks.Count==0?0:Checks.Max(c=>c.Ratio);}}
 public IEnumerable<string> Failures{get{foreach(var p in Problems)yield return p;foreach(var c in Checks.Where(c=>!c.Ok))yield return c.Name+": "+c.Demand.ToString("0.##",CultureInfo.InvariantCulture)+" > "+c.Capacity.ToString("0.##",CultureInfo.InvariantCulture)+" "+c.Unit+" ("+c.Ratio.ToString("0.00",CultureInfo.InvariantCulture)+")";}}
}
static class PurlinCleat {
 internal const double Fnt=310,Fnv=188,OmegaBolt=2.0,Fexx=482;
 internal static readonly double[] BoltSizes={10,12,16,20};internal static readonly double[] Lengths={75,100,125,150,200};

 /* equal and unequal angles (owner: "Sure yung angle cleat mo equal angle talaga?" - no: unequal angles stand with the LONG leg up for the web
    bolts / welds and the short leg on the rafter or the top chord); 40 to 150 mm legs, t >= 3 mm; the lightest that passes */
 internal static IEnumerable<SteelProfile> Angles(){return SteelCatalog.Profiles.Where(p=>p.Kind=="Angle bar"&&p.H>=p.B-.01&&p.B>=40&&p.H<=150&&p.T>=3).OrderBy(p=>p.KgM).ThenBy(p=>p.H);}
 internal static string BoltName(double d){return "M"+d.ToString("0",CultureInfo.InvariantCulture);}
 internal static double Edge(double d){return d<=10?16:d<=12?18:d<=16?22:d<=20?26:1.5*d;}
 internal static double Up5(double v){return Math.Ceiling(v/5-1e-9)*5;}
 internal static string Short(SteelProfile a){return a==null?"-":a.Name.Replace(" (PNS)","").Replace(" (JIS unequal)","");}
 /* forces at the supports of every load case: rn normal to the roof (toward the rafter positive), rt along the slope (magnitude) */
 internal static PurlinCleatDesign Design(PurlinDesignInput i,PurlinDesignResult r){
  var best=(PurlinCleatDesign)null;bool weld=i.Welded;
  var angles=i.CleatAngle=="Automatic"||string.IsNullOrEmpty(i.CleatAngle)?Angles().ToList():new List<SteelProfile>{SteelCatalog.Find(i.CleatAngle)};
  var bolts=weld?new[]{0.0}:i.CleatBolt>0?new[]{i.CleatBolt}:BoltSizes.Where(d=>d>=12).ToArray();var counts=weld?new[]{0}:i.CleatBolts>0?new[]{i.CleatBolts}:new[]{2,3,4,1};var lengths=i.CleatLength>0?new[]{i.CleatLength}:Lengths;
  bool auto=(i.CleatAngle=="Automatic"||string.IsNullOrEmpty(i.CleatAngle))&&(weld||i.CleatBolt<=0&&i.CleatBolts<=0)&&i.CleatLength<=0;
  /* the lightest cleat that passes (owner, 7 December 2026: "yung cleat leg yung lowest kg ang gagamitin"): least steel weight kg/m x length,
     then the smaller bolts / fewer bolts */
  PurlinCleatDesign light=null;double lightKg=double.MaxValue;
  double minLen=lengths.Min();
  foreach(var a in angles){if(light!=null&&a.KgM*minLen/1000>=lightKg-1e-9)break;foreach(var len in lengths){if(light!=null&&a.KgM*len/1000>=lightKg-1e-9)continue;bool found=false;foreach(var d in bolts){foreach(var n in counts){var c=Check(i,r,a,len,d,n);c.Automatic=auto;
   if(c.Ok){found=true;double kg=a.KgM*len/1000;if(kg<lightKg-1e-9){light=c;lightKg=kg;}break;}if(best==null||c.Worst<best.Worst)best=c;}if(found)break;}}}
  if(light!=null){light.Choice=Choice(i);return light;}
  if(best!=null){best.Choice=Choice(i);best.Problems.Insert(0,"No "+(auto?"":"chosen ")+"combination passes; the closest is shown.");}return best;}
 static string Choice(PurlinDesignInput i){var s=new List<string>();if(i.CleatAngle!="Automatic"&&!string.IsNullOrEmpty(i.CleatAngle))s.Add("angle");if(!i.Welded&&i.CleatBolt>0)s.Add("bolt size");if(!i.Welded&&i.CleatBolts>0)s.Add("number of bolts");if(i.CleatLength>0)s.Add("cleat length");return s.Count==0?"all automatic":"chosen: "+string.Join(", ",s)+"; the rest automatic";}
 internal static PurlinCleatCheck Add(PurlinCleatDesign c,string name,string clause,string formula,double demand,double capacity,string unit){var k=new PurlinCleatCheck{Name=name,Clause=clause,Formula=formula,Demand=demand,Capacity=capacity,Unit=unit};c.Checks.Add(k);return k;}
 internal static PurlinCleatDesign Check(PurlinDesignInput i,PurlinDesignResult r,SteelProfile angle,double len,double d,int n){var c=new PurlinCleatDesign{Angle=angle,Length=len,Bolt=d,Bolts=n,Welded=i.Welded,SupportName=i.SupportMember};
  double tp=i.Profile.T,hp=i.Profile.H,ta=angle.T,leg=angle.H,flat=angle.B,fu=i.PurlinFu,afy=i.CleatFy,afu=i.CleatFu;
  c.Columns=i.Spans>1||i.Support=="Cantilever"?1:2;
  c.Support=(c.Columns==2?"two purlin ends on one cleat ("+(c.Welded?"each end welded separately":"one bolt line each")+")":i.Support=="Cantilever"?"cantilever root":"continuous purlin over the support")+", on the "+(i.OnDoubleAngle?"double angle top chord "+Short(i.ChordProfile)+" (gap "+N(i.ChordGap)+" mm)":i.OnTruss?"truss top chord":"rafter");
  /* the seat: rafter flange or top chord; the cleat length runs along the purlin, across the rafter / chord */
  double seat=i.SeatWidth,ts=i.SeatT;
  /* the cleat stays within the purlin depth (owner, 11 December 2026: "bakit yung purlin cleat masmalaki kesa sa purlin"): its upstanding leg ends
     below the purlin top flange, so it never stands above the purlin into the roofing; a shallow purlin takes one bolt per end when two do not fit */
  if(leg>hp-tp+1e-6)c.Problems.Add("cleat leg "+N(leg)+" mm taller than the purlin ("+N(hp)+" mm): the cleat must end below the purlin top flange ("+N(hp-tp)+" mm)");
  if(seat>0&&len>seat+1e-6)c.Problems.Add("cleat length "+N(len)+" mm > "+(i.OnTruss?"top chord":"rafter flange")+" width "+N(seat)+" mm (the end welds must sit on the "+(i.OnTruss?"chord":"flange")+")");
  if(i.OnDoubleAngle&&len<i.ChordGap+2*20-1e-6)c.Problems.Add("cleat length "+N(len)+" mm too short for the gap of "+N(i.ChordGap)+" mm: each end weld must sit on an angle leg (at least 20 mm on each)");
  var end=Gov(r.SupportForces);var cl=Gov(r.CleatForces);c.EndForce=end;c.CleatForce=cl;double vMax=r.SupportForces.Max(f=>Math.Abs(f.Rn)),tMax=r.SupportForces.Max(f=>Math.Abs(f.Rt)),up=Math.Max(0,-r.SupportForces.Min(f=>f.Rn));
  double zc,topEdge=0;
  if(c.Welded){
   /* fillet welds on the purlin web (AISI S100 E2.4, sheet t <= 4.76 mm, ASD): per purlin end, vertical lines along the cleat end(s) - longitudinal to Rn -
      and the top edge of the leg - transverse; Rt (normal to the web) is taken with Rn as one resultant on the welds (conservative) */
   c.WebWeld=Math.Max(3,Math.Ceiling(tp-1e-9));double hv=Math.Floor(Math.Min(leg,hp-2*tp)-ta-5);c.WebWeldV=Math.Max(0,hv);c.WebWeldLines=c.Columns==2?1:2;c.WebWeldTop=c.Columns==2?len/2-10:len;
   if(hv<40)c.Problems.Add("cleat leg "+N(leg)+" mm leaves "+N(hv)+" mm of vertical weld on the purlin web (< 40 mm)");
   double lv=c.WebWeldV,lt=Math.Max(0,c.WebWeldTop),tw=.707*c.WebWeld;
   double pLong=lv/tp<25?(1-.01*lv/tp)*tp*lv*fu:.75*tp*lv*fu,pTr=tp*lt*fu;double sheet=c.WebWeldLines*pLong/2.55+pTr/2.35;
   double metal=tp>2.54?.75*tw*(c.WebWeldLines*lv+lt)*Fexx/2.55:double.PositiveInfinity;double cap=Math.Min(sheet,metal)/1000;
   double res=r.SupportForces.Max(f=>Math.Sqrt(f.Rn*f.Rn+f.Rt*f.Rt));
   Add(c,"Fillet welds, purlin web to the cleat ("+N(c.WebWeld)+" mm)","AISI S100 E2.4","per purlin end "+c.WebWeldLines+" x "+N(lv)+" mm vertical (L / t = "+N(lv/tp)+": Pn = "+(lv/tp<25?"(1 - 0.01 L / t) t L Fu":"0.75 t L Fu")+", Omega 2.55) + "+N(lt)+" mm along the top of the leg (Pn = t L Fu, Omega 2.35)"+(tp>2.54?"; weld metal 0.75 tw L FEXX / 2.55":"")+"; demand = resultant sqrt(Rn^2 + Rt^2)",res,cap,"kN");
   zc=ta+lv/2;}
  else{
   c.Hole=d+2;c.Edge=Edge(d);c.Pitch=Up5(3*d);c.FirstBolt=Up5(Math.Max(ta+d,3*tp+d));
   double top=c.FirstBolt+(n-1)*c.Pitch,webTop=hp-3*tp-d;topEdge=leg-top;
   if(top>webTop+1e-6)c.Problems.Add(n+" "+BoltName(d)+" bolts at "+c.Pitch.ToString("0")+" mm do not fit in the purlin web (top bolt "+top.ToString("0")+" mm > "+webTop.ToString("0")+" mm)");
   if(topEdge<c.Edge-1e-6)c.Problems.Add("cleat leg "+leg.ToString("0.#")+" mm too short: top bolt "+top.ToString("0")+" mm + edge "+c.Edge.ToString("0")+" mm (NSCP Table 510.3.4)");
   double lmin=c.Columns==2?2*(5+1.5*d)+2*c.Edge:2*c.Edge;if(len<lmin-1e-6)c.Problems.Add("cleat length "+len.ToString("0")+" mm < "+lmin.ToString("0")+" mm ("+(c.Columns==2?"two bolt lines, purlin end distance 1.5d, gap 10 mm":"edge distances")+")");
   double ab=Math.PI*d*d/4;
   /* bolt shear and combined tension (per bolt, worst case of the support forces) */
   double ratioT=0;PurlinSupportForce tGov=r.SupportForces[0];double tAllow=0,tDem=0;
   foreach(var f in r.SupportForces){double fv=Math.Abs(f.Rn)*1000/n/ab,ft=Math.Abs(f.Rt)*1000/n;double fnt2=Math.Min(Fnt,1.3*Fnt-OmegaBolt*Fnt/Fnv*fv);double cap=Math.Max(0,fnt2)*ab/OmegaBolt/1000;double q=cap>0?ft/1000/cap:double.PositiveInfinity;if(q>=ratioT){ratioT=q;tGov=f;tAllow=cap;tDem=ft/1000;}}
   Add(c,"Bolt shear","NSCP 510.3.6 (A307)","V / n = "+N(vMax)+" / "+n+"; Va = Fnv Ab / 2.00 = 188 x "+N(ab)+" / 2.00",vMax/n,Fnv*ab/OmegaBolt/1000,"kN/bolt");
   Add(c,"Bolt tension with shear","NSCP 510.3.7","T / n = "+N(Math.Abs(tGov.Rt))+" / "+n+" ("+tGov.Case+"); F'nt = 1.3 Fnt - 2.00 Fnt / Fnv frv <= Fnt; Ta = F'nt Ab / 2.00",tDem,tAllow,"kN/bolt");
   /* AISI S100 E3.3.1: Pn = C mf d t Fu, Omega 2.50; washers under head and nut, single shear: mf = 1.00 */
   double dt=d/tp,cb=dt<10?3:dt<=22?4-.1*dt:1.8;
   Add(c,"Bearing on the purlin web","AISI S100 E3.3.1","C = "+N(cb)+" (d / t = "+N(dt)+"), mf = 1.00; Pa = C mf d t Fu / 2.50 = "+N(cb)+" x "+N(d)+" x "+N(tp)+" x "+N(fu)+" / 2.50",vMax/n,cb*d*tp*fu/2.5/1000,"kN/bolt");
   double dw=Math.Min(2*d,19+d);/* washer outside diameter taken as 2d */
   Add(c,"Pull-over of the purlin web","AISI S100 E6.2","Pa = 1.5 t d'w Fu / 3.00, d'w = washer = "+N(dw)+" mm",tMax/n,1.5*tp*dw*fu/3/1000,"kN/bolt");
   /* bearing / tear-out on the cleat (510.3.10): uplift pulls the bolts toward the top edge of the leg */
   double lc=Math.Max(0,topEdge-c.Hole/2),beargrav=2.4*d*ta*afu,bearup=Math.Min(2.4*d*ta*afu,1.2*lc*ta*afu);
   Add(c,"Bearing on the cleat","NSCP 510.3.10","Rn = 2.4 d t Fu = "+N(beargrav/1000)+" kN"+(up>0?"; uplift toward the top edge: 1.2 lc t Fu, lc = "+N(lc)+" mm":"")+"; Ra = Rn / 2.00",vMax/n,(up>0?bearup:beargrav)/2/1000,"kN/bolt");
   zc=c.FirstBolt+(n-1)*c.Pitch/2;}
  /* upstanding leg in flexure about its heel: M = Rt (z - t), Ma = Fy Lc t^2 / 4 / 1.67 */
  double rtC=r.CleatForces.Max(f=>Math.Abs(f.Rt)),mLeg=rtC*Math.Max(0,zc-ta)/1000,ma=afy*len*ta*ta/4/1.67/1e6;
  Add(c,"Cleat leg flexure","NSCP 506.11 (plate, Mn = Fy Z)","M = Rt (z - t) = "+N(rtC)+" x ("+N(zc)+" - "+N(ta)+") / 1000; Ma = Fy Lc t^2 / 4 / 1.67",mLeg,ma,"kN·m");
  double rnC=r.CleatForces.Max(f=>Math.Abs(f.Rn));
  Add(c,"Cleat leg axial","NSCP 504.2 / 505.3","Ra = Fy Lc t / 1.67 = "+N(afy)+" x "+N(len)+" x "+N(ta)+" / 1.67",rnC,afy*len*ta/1.67/1000,"kN");
  /* fillet welds along both ends of the horizontal leg (two lines, length = horizontal leg), elastic method: f = sqrt((Rn / 2L + M / S)^2 + (Rt / 2L)^2),
     S = 2 L^2 / 6; allowable 0.6 FEXX 0.707 w / 2.00 per mm. Minimum size by the thinner part joined (cleat or rafter / chord), maximum by the thinner */
  double thin=ts>0?Math.Min(ta,ts):ta;c.WeldMin=thin<=6?3:thin<=13?5:thin<=19?6:8;c.WeldMax=thin<6?thin:thin-2;if(c.WeldMax<c.WeldMin)c.WeldMax=c.WeldMin;double lw=flat;double fr=0;
  foreach(var f in r.CleatForces){double v=Math.Abs(f.Rn)*1000/(2*lw)+Math.Abs(f.Rt)*Math.Max(0,zc)*1000/(2*lw*lw/6),h=Math.Abs(f.Rt)*1000/(2*lw);fr=Math.Max(fr,Math.Sqrt(v*v+h*h));}
  double per=.6*Fexx*.707/2;c.Weld=c.WeldMin;foreach(var w in new double[]{3,4,5,6,8,10})if(w>=c.WeldMin&&w<=c.WeldMax+1e-9){c.Weld=w;if(fr<=per*w)break;}
  string seatName=i.OnDoubleAngle?"the chord angle legs":i.OnTruss?"the top chord":"the rafter";
  Add(c,"Fillet weld to "+seatName+" ("+N(c.Weld)+" mm, both ends of the leg)","NSCP 510.2.4 (E70)","fr = sqrt((Rn / 2L + Rt z / (2 L^2 / 6))^2 + (Rt / 2L)^2), L = "+N(lw)+" mm, z = "+N(zc)+" mm; Ra = 0.6 FEXX 0.707 w / 2.00",fr,per*c.Weld,"N/mm");
  /* base metal of the rafter flange / chord leg along the weld: shear rupture 0.6 Fu t / 2.00 per mm (NSCP 510.4.2) */
  if(ts>0)Add(c,"Base metal of "+seatName+" (t = "+N(ts)+" mm)","NSCP 510.4.2","Ra = 0.6 Fu t / 2.00 = 0.6 x "+N(i.SupportFu)+" x "+N(ts)+" / 2.00 per mm",fr,.6*i.SupportFu*ts/2,"N/mm");
  else c.Notes.Add("The thickness of "+seatName+" was not given: the weld size uses the cleat thickness and the base metal of "+seatName+" is not checked.");
  if(c.Welded){c.Notes.Add("Welded purlin: "+N(c.WebWeld)+" mm fillet welds (not less than the purlin thickness) along the cleat end"+(c.WebWeldLines>1?"s":"")+" and the top of the leg; galvanized purlins - remove the coating at the weld or ventilate, and touch up with zinc-rich paint. Bolts remain the standard detail (adjustable, no site welding at height).");}
  else c.Notes.Add("Bolt holes standard (d + 2 mm), washers under the head and the nut; pitch "+N(c.Pitch)+" mm (3d), first bolt "+N(c.FirstBolt)+" mm above the "+(i.OnTruss?"chord":"rafter")+", top edge "+N(topEdge)+" mm.");
  c.Notes.Add("The connection is a simple (pinned) support of the purlin, "+(c.Welded?"welded":"bolted")+" alike: it carries Rn and Rt only - a short cleat on the web has little moment stiffness; continuity over the supports comes from the laps, not from the cleat.");
  if(!c.Welded)c.Notes.Add("The force along the slope is taken as bolt tension whichever side the cleat is on (prying neglected).");
  if(i.OnTruss)c.Notes.Add("On a truss: the purlin sits at a panel point of the top chord; a purlin between panel points bends the chord - check the chord for it in the truss design."+(i.OnDoubleAngle?" On the double angle the cleat bridges the gusset gap; its two end welds are on the two angle legs.":""));
  return c;}
 static PurlinSupportForce Gov(List<PurlinSupportForce> f){return f==null||f.Count==0?new PurlinSupportForce{Case="-"}:f.OrderByDescending(q=>Math.Sqrt(q.Rn*q.Rn+q.Rt*q.Rt)).First();}
 static string N(double v){return v.ToString("0.###",CultureInfo.InvariantCulture);}
 /* the connection drawn to scale: elevation across the purlin (the section with the cleat, bolts / welds and the weld to the support) and a view
    along the purlin (the cleat leg on the rafter flange or on the top chord in section) */
 internal static void Draw(Graphics g,RectangleF rc,PurlinDesignInput i,PurlinCleatDesign c,float fontSize){g.SmoothingMode=SmoothingMode.AntiAlias;g.FillRectangle(Brushes.White,rc);if(c==null||c.Angle==null)return;
  var ink=Color.FromArgb(40,52,66);var steel=Color.FromArgb(225,230,236);var cleatC=Color.FromArgb(205,120,20);var boltC=Color.FromArgb(190,45,45);
  double hp=i.Profile.H,bp=i.Profile.B,tp=Math.Max(1,i.Profile.T),lip=i.Profile.Lip,leg=c.Angle.H,flat=c.Angle.B,ta=c.Angle.T,raf=Math.Max(bp+flat+60,160);
  string seatLabel=i.OnDoubleAngle?"top chord "+Short(i.ChordProfile)+" (2 angles)":i.OnTruss?"truss top chord":"rafter top flange";
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,FontStyle.Bold))using(var br=new SolidBrush(ink))using(var bb=new SolidBrush(boltC)){
   /* labels as one coloured legend at the bottom of the card (no text over the drawing); the views side by side when wide, one above the other in a narrow card */
   var legend=new List<KeyValuePair<string,Color>>();float lh=f.GetHeight(g)+1;
   legend.Add(new KeyValuePair<string,Color>("Purlin "+i.Profile.Name,Color.FromArgb(39,110,160)));legend.Add(new KeyValuePair<string,Color>("Cleat "+Short(c.Angle)+" x "+N(c.Length)+" long",cleatC));legend.Add(new KeyValuePair<string,Color>(N(c.Weld)+" mm fillet weld to the "+seatLabel+", both ends",ink));
   legend.Add(new KeyValuePair<string,Color>(c.Welded?N(c.WebWeld)+" mm fillet welds to the web":c.Bolts+"-"+BoltName(c.Bolt)+" machine bolts",boltC));
   if(c.Columns==2)legend.Add(new KeyValuePair<string,Color>("Purlin ends at the dashed line, 10 mm gap",ink));
   float lw=Math.Max(40,rc.Width-24),need=0;var sizes=new List<float>();foreach(var it in legend){float hgt=g.MeasureString(it.Key,f,(int)lw).Height;sizes.Add(hgt);need+=hgt;}
   {float y=rc.Bottom-need-2;for(int k=0;k<legend.Count;k++){using(var lb=new SolidBrush(legend[k].Value)){g.FillRectangle(lb,rc.X+6,y+lh/2-2,8,4);g.DrawString(legend[k].Key,f,lb,new RectangleF(rc.X+18,y,lw,sizes[k]+2));}y+=sizes[k];}}
   var area=new RectangleF(rc.X,rc.Y,rc.Width,Math.Max(40,rc.Height-need-8));
   bool stack=area.Width<460&&area.Height>area.Width*0.7f;string ttl1="SECTION ACROSS THE PURLIN",ttl2="VIEW ALONG THE PURLIN (on the cleat leg)";RectangleF left,right;
   if(stack){float t1h=g.MeasureString(ttl1,fb,(int)(area.Width-12)).Height+2,t2h=g.MeasureString(ttl2,fb,(int)(area.Width-12)).Height+2,hh=(area.Height-t1h-t2h-8)/2;
    g.DrawString(ttl1,fb,br,new RectangleF(area.X+6,area.Y,area.Width-12,t1h));left=new RectangleF(area.X+6,area.Y+t1h,area.Width-12,hh);
    g.DrawString(ttl2,fb,br,new RectangleF(area.X+6,left.Bottom+8,area.Width-12,t2h));right=new RectangleF(area.X+6,left.Bottom+8+t2h,area.Width-12,hh);}
   else{float half=area.Width/2-10;float th=Math.Max(g.MeasureString(ttl1,fb,(int)half).Height,g.MeasureString(ttl2,fb,(int)half).Height)+4;left=new RectangleF(area.X+6,area.Y+th,half,area.Height-th);right=new RectangleF(area.X+area.Width/2+4,area.Y+th,half,area.Height-th);g.DrawString(ttl1,fb,br,new RectangleF(left.X,area.Y,half,th));g.DrawString(ttl2,fb,br,new RectangleF(right.X,area.Y,half,th));}
   /* section: support at the bottom, the purlin channel to the right of the cleat leg */
   double w=raf,h=hp+40;float s=(float)Math.Min(left.Width/w,left.Height/h);float ox=left.X+(float)(left.Width-w*s)/2,oy=left.Bottom-(float)(20*s);Func<double,double,PointF> P=(x,y)=>new PointF(ox+(float)(x*s),oy-(float)(y*s));
   using(var fill=new SolidBrush(steel))using(var pen=new Pen(ink,1.2f)){double st=Math.Max(6,i.SeatT>0?i.SeatT:12);var flange=new RectangleF(P(0,0).X,P(0,0).Y,(float)(raf*s),(float)(st*s));g.FillRectangle(fill,flange);g.DrawRectangle(pen,flange.X,flange.Y,flange.Width,flange.Height);
    double cx=30+flat;/* cleat heel at x = cx, horizontal leg to the left */
    using(var cf=new SolidBrush(Color.FromArgb(70,cleatC)))using(var cp=new Pen(cleatC,1.5f)){var pts=new[]{P(cx-flat,0),P(cx,0),P(cx,leg),P(cx-ta,leg),P(cx-ta,ta),P(cx-flat,ta)};g.FillPolygon(cf,pts);g.DrawPolygon(cp,pts);}
    /* weld triangles at both toes */
    using(var wb=new SolidBrush(ink)){float wl=(float)(Math.Max(3,c.Weld)*s);var t0=P(cx-flat,0);g.FillPolygon(wb,new[]{t0,new PointF(t0.X-wl,t0.Y),new PointF(t0.X,t0.Y-wl)});var t1=P(cx,0);g.FillPolygon(wb,new[]{t1,new PointF(t1.X+wl,t1.Y),new PointF(t1.X,t1.Y-wl)});}
    /* purlin C: web against the leg face */
    double wx=cx;var cpts=new List<PointF>{P(wx+bp,lip),P(wx+bp,0),P(wx,0),P(wx,hp),P(wx+bp,hp),P(wx+bp,hp-lip)};using(var pp=new Pen(Color.FromArgb(39,110,160),Math.Max(1.5f,(float)(tp*s))))g.DrawLines(pp,cpts.ToArray());
    if(c.Welded){var a0=P(cx,leg);using(var wp=new Pen(boltC,Math.Max(2.5f,(float)(c.WebWeld*s)))){var q0=P(cx+tp/2,ta);g.DrawLine(wp,q0,new PointF(q0.X,P(0,ta+c.WebWeldV).Y));var q1=P(cx-ta,leg);g.DrawLine(wp,q1,P(cx,leg+c.WebWeld));}
}
    else{for(int k=0;k<c.Bolts;k++){double z=c.FirstBolt+k*c.Pitch;var a=P(cx-ta-8,z);var b=P(wx+tp+8,z);using(var bp2=new Pen(boltC,(float)Math.Max(2,c.Bolt*s))){g.DrawLine(bp2,a,b);}}
}}
   /* view along the purlin: the cleat leg Lc wide on the support in section */
   var ch=i.ChordProfile;double seatW=i.SeatWidth,chordD=ch!=null?ch.H:12;
   double w2=Math.Max(Math.Max(c.Length+80,seatW+60),200),h2=leg+30+chordD;float s2=(float)Math.Min(right.Width/w2,right.Height/h2);float ox2=right.X+(float)(right.Width-w2*s2)/2,oy2=right.Y+(float)((right.Height-h2*s2)/2+(leg+20)*s2);Func<double,double,PointF> Q=(x,y)=>new PointF(ox2+(float)(x*s2),oy2-(float)(y*s2));
   double mid=w2/2;
   using(var fill=new SolidBrush(steel))using(var pen=new Pen(ink,1.2f)){
    if(ch!=null){double gap=i.ChordGap,t=ch.T;foreach(int sd in new[]{-1,1}){double heel=mid+sd*gap/2,toe=heel+sd*ch.B;var pts=new[]{Q(heel,0),Q(toe,0),Q(toe,-t),Q(heel+sd*t,-t),Q(heel+sd*t,-ch.H),Q(heel,-ch.H)};g.FillPolygon(fill,pts);g.DrawPolygon(pen,pts);}
     using(var gp=new SolidBrush(Color.FromArgb(200,205,212))){var a=Q(mid-gap/2,-6);g.FillRectangle(gp,a.X,a.Y,(float)(gap*s2),(float)((ch.H-6)*s2));}
     var lt2=Q(mid+gap/2+ch.B+4,-ch.H/2);var gt="gusset gap "+N(gap);var gs=g.MeasureString(gt,f);g.DrawString(gt,f,br,Math.Min(lt2.X,right.Right-gs.Width-2),lt2.Y);}
    else{double fw=seatW>0?seatW:w2;var fl=new RectangleF(Q(mid-fw/2,0).X,Q(0,0).Y,(float)(fw*s2),(float)(12*s2));g.FillRectangle(fill,fl);g.DrawRectangle(pen,fl.X,fl.Y,fl.Width,fl.Height);}}
   double x0=mid-c.Length/2;using(var cf=new SolidBrush(Color.FromArgb(70,cleatC)))using(var cp=new Pen(cleatC,1.5f)){var a=Q(x0,leg);g.FillRectangle(cf,a.X,a.Y,(float)(c.Length*s2),(float)(leg*s2));g.DrawRectangle(cp,a.X,a.Y,(float)(c.Length*s2),(float)(leg*s2));}
   using(var wb=new SolidBrush(ink)){float wl=(float)Math.Max(3,c.Weld*s2);foreach(var ex in new[]{x0,x0+c.Length}){var t0=Q(ex,0);float dir=ex<mid?-1:1;g.FillPolygon(wb,new[]{t0,new PointF(t0.X+dir*wl,t0.Y),new PointF(t0.X,t0.Y-wl)});}}
   if(c.Columns==2)using(var jp=new Pen(ink,1){DashStyle=DashStyle.Dash}){var a=Q(mid,0);g.DrawLine(jp,a,Q(mid,Math.Min(i.Profile.H,leg+15)));}
   if(c.Welded)using(var wp=new Pen(boltC,Math.Max(2.5f,(float)(c.WebWeld*s2)))){var ends=c.Columns==2?new[]{x0,x0+c.Length}:new[]{x0,x0+c.Length};foreach(var ex in ends)g.DrawLine(wp,Q(ex,ta),Q(ex,ta+c.WebWeldV));if(c.Columns==2){g.DrawLine(wp,Q(x0,leg),Q(mid-5,leg));g.DrawLine(wp,Q(mid+5,leg),Q(x0+c.Length,leg));}else g.DrawLine(wp,Q(x0,leg),Q(x0+c.Length,leg));}
   else{var cols=c.Columns==2?new[]{c.Length/2-5-1.5*c.Bolt,c.Length/2+5+1.5*c.Bolt}:new[]{c.Length/2};
    foreach(var cx2 in cols)for(int k=0;k<c.Bolts;k++){var p=Q(x0+cx2,c.FirstBolt+k*c.Pitch);float r=(float)Math.Max(2.5,c.Hole*s2/2);g.FillEllipse(bb,p.X-r,p.Y-r,2*r,2*r);}}
   /* dimensions: Lc, first bolt, pitch, top edge (or the weld length) */
   var lt=Q(x0+c.Length/2,leg);var lsz=g.MeasureString("Lc = "+N(c.Length),f);g.DrawString("Lc = "+N(c.Length),f,br,lt.X-lsz.Width/2,lt.Y-lsz.Height-2);
   float dx=Q(x0+c.Length+12,0).X;double prev=0;var marks=new List<double>();if(c.Welded){marks.Add(ta);marks.Add(ta+c.WebWeldV);}else{marks.Add(c.FirstBolt);for(int k=1;k<c.Bolts;k++)marks.Add(c.FirstBolt+k*c.Pitch);}marks.Add(leg);
   using(var dp=new Pen(ink,.8f))foreach(var m in marks){if(m<=prev+1e-6)continue;var a=Q(0,prev);var b=Q(0,m);g.DrawLine(dp,dx,a.Y,dx,b.Y);g.DrawLine(dp,dx-3,b.Y,dx+3,b.Y);g.DrawString(N(m-prev),f,br,dx+3,(a.Y+b.Y)/2-6);prev=m;}
   if(seatW>0){var sl=Q(mid,-chordD-4);var ssz=g.MeasureString("seat width "+N(seatW),f);g.DrawString("seat width "+N(seatW),f,br,sl.X-ssz.Width/2,Math.Min(sl.Y,right.Bottom-ssz.Height));}}}
}
}
