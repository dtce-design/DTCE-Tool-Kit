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
 internal static IEnumerable<SteelProfile> Angles(){return SteelCatalog.Profiles.Where(p=>p.Kind=="Angle bar"&&Math.Abs(p.H-p.B)<.01&&p.H>=50&&p.H<=150&&p.T>=4).OrderBy(p=>p.KgM);}
 internal static string BoltName(double d){return "M"+d.ToString("0",CultureInfo.InvariantCulture);}
 static double Edge(double d){return d<=10?16:d<=12?18:d<=16?22:d<=20?26:1.5*d;}
 static double Up5(double v){return Math.Ceiling(v/5-1e-9)*5;}
 /* forces at the supports of every load case: rn normal to the roof (toward the rafter positive), rt along the slope (magnitude) */
 internal static PurlinCleatDesign Design(PurlinDesignInput i,PurlinDesignResult r){
  var ends=r.SupportForces;var cleats=r.CleatForces;var best=(PurlinCleatDesign)null;
  var angles=i.CleatAngle=="Automatic"||string.IsNullOrEmpty(i.CleatAngle)?Angles().ToList():new List<SteelProfile>{SteelCatalog.Find(i.CleatAngle)};
  var bolts=i.CleatBolt>0?new[]{i.CleatBolt}:BoltSizes.Where(d=>d>=12).ToArray();var counts=i.CleatBolts>0?new[]{i.CleatBolts}:new[]{2,3,4};var lengths=i.CleatLength>0?new[]{i.CleatLength}:Lengths;
  bool auto=i.CleatAngle=="Automatic"&&i.CleatBolt<=0&&i.CleatBolts<=0&&i.CleatLength<=0;
  foreach(var a in angles)foreach(var len in lengths)foreach(var d in bolts)foreach(var n in counts){var c=Check(i,r,a,len,d,n);c.Automatic=auto;
   if(c.Ok){c.Choice=Choice(i);return c;}if(best==null||c.Worst<best.Worst)best=c;}
  if(best!=null){best.Choice=Choice(i);best.Problems.Insert(0,"No "+(auto?"":"chosen ")+"combination passes; the closest is shown.");}return best;}
 static string Choice(PurlinDesignInput i){var s=new List<string>();if(i.CleatAngle!="Automatic")s.Add("angle");if(i.CleatBolt>0)s.Add("bolt size");if(i.CleatBolts>0)s.Add("number of bolts");if(i.CleatLength>0)s.Add("cleat length");return s.Count==0?"all automatic":"chosen: "+string.Join(", ",s)+"; the rest automatic";}
 internal static PurlinCleatDesign Check(PurlinDesignInput i,PurlinDesignResult r,SteelProfile angle,double len,double d,int n){var c=new PurlinCleatDesign{Angle=angle,Length=len,Bolt=d,Bolts=n};
  double tp=i.Profile.T,hp=i.Profile.H,ta=angle.T,leg=angle.H,fu=i.PurlinFu,afy=i.CleatFy,afu=i.CleatFu;
  c.Hole=d+2;c.Edge=Edge(d);c.Pitch=Up5(3*d);c.FirstBolt=Up5(Math.Max(ta+d,3*tp+d));c.Columns=i.Spans>1||i.Support=="Cantilever"?1:2;
  c.Support=c.Columns==2?"interior rafter: two purlin ends on one cleat (one bolt line each)":i.Support=="Cantilever"?"rafter at the cantilever root":"interior rafter of the continuous purlin";
  double top=c.FirstBolt+(n-1)*c.Pitch,webTop=hp-3*tp-d,topEdge=leg-top;
  if(top>webTop+1e-6)c.Problems.Add(n+" "+BoltName(d)+" bolts at "+c.Pitch.ToString("0")+" mm do not fit in the purlin web (top bolt "+top.ToString("0")+" mm > "+webTop.ToString("0")+" mm)");
  if(topEdge<c.Edge-1e-6)c.Problems.Add("cleat leg "+leg.ToString("0.#")+" mm too short: top bolt "+top.ToString("0")+" mm + edge "+c.Edge.ToString("0")+" mm (NSCP Table 510.3.4)");
  double lmin=c.Columns==2?2*(5+1.5*d)+2*c.Edge:2*c.Edge;if(len<lmin-1e-6)c.Problems.Add("cleat length "+len.ToString("0")+" mm < "+lmin.ToString("0")+" mm ("+(c.Columns==2?"two bolt lines, purlin end distance 1.5d, gap 10 mm":"edge distances")+")");
  var end=Gov(r.SupportForces);var cl=Gov(r.CleatForces);c.EndForce=end;c.CleatForce=cl;double vMax=r.SupportForces.Max(f=>Math.Abs(f.Rn)),tMax=r.SupportForces.Max(f=>Math.Abs(f.Rt)),up=Math.Max(0,-r.SupportForces.Min(f=>f.Rn));
  double ab=Math.PI*d*d/4;
  /* bolt shear and combined tension (per bolt, worst case of the support forces) */
  double fvMax=0,ratioT=0;PurlinSupportForce tGov=r.SupportForces[0];double tAllow=0,tDem=0;
  foreach(var f in r.SupportForces){double fv=Math.Abs(f.Rn)*1000/n/ab,ft=Math.Abs(f.Rt)*1000/n;double fnt2=Math.Min(Fnt,1.3*Fnt-OmegaBolt*Fnt/Fnv*fv);double cap=Math.Max(0,fnt2)*ab/OmegaBolt/1000;double q=cap>0?ft/1000/cap:double.PositiveInfinity;fvMax=Math.Max(fvMax,fv);if(q>=ratioT){ratioT=q;tGov=f;tAllow=cap;tDem=ft/1000;}}
  c.Checks.Add(new PurlinCleatCheck{Name="Bolt shear",Clause="NSCP 510.3.6 (A307)",Formula="V / n = "+N(vMax)+" / "+n+"; Va = Fnv Ab / 2.00 = 188 x "+N(ab)+" / 2.00",Demand=vMax/n,Capacity=Fnv*ab/OmegaBolt/1000,Unit="kN/bolt"});
  c.Checks.Add(new PurlinCleatCheck{Name="Bolt tension with shear",Clause="NSCP 510.3.7",Formula="T / n = "+N(Math.Abs(tGov.Rt))+" / "+n+" ("+tGov.Case+"); F'nt = 1.3 Fnt - 2.00 Fnt / Fnv frv <= Fnt; Ta = F'nt Ab / 2.00",Demand=tDem,Capacity=tAllow,Unit="kN/bolt"});
  /* AISI S100 E3.3.1: Pn = C mf d t Fu, Omega 2.50; washers under head and nut, single shear: mf = 1.00 */
  double dt=d/tp,cb=dt<10?3:dt<=22?4-.1*dt:1.8;
  c.Checks.Add(new PurlinCleatCheck{Name="Bearing on the purlin web",Clause="AISI S100 E3.3.1",Formula="C = "+N(cb)+" (d / t = "+N(dt)+"), mf = 1.00; Pa = C mf d t Fu / 2.50 = "+N(cb)+" x "+N(d)+" x "+N(tp)+" x "+N(fu)+" / 2.50",Demand=vMax/n,Capacity=cb*d*tp*fu/2.5/1000,Unit="kN/bolt"});
  double dw=Math.Min(2*d,19+d);/* washer outside diameter taken as 2d */
  c.Checks.Add(new PurlinCleatCheck{Name="Pull-over of the purlin web",Clause="AISI S100 E6.2",Formula="Pa = 1.5 t d'w Fu / 3.00, d'w = washer = "+N(dw)+" mm",Demand=tMax/n,Capacity=1.5*tp*dw*fu/3/1000,Unit="kN/bolt"});
  /* bearing / tear-out on the cleat (510.3.10): uplift pulls the bolts toward the top edge of the leg */
  double lc=Math.Max(0,topEdge-c.Hole/2),beargrav=2.4*d*ta*afu,bearup=Math.Min(2.4*d*ta*afu,1.2*lc*ta*afu);double cleatPerBolt=cl==null?0:Math.Abs(cl.Rn)*1000/(n*c.Columns);
  c.Checks.Add(new PurlinCleatCheck{Name="Bearing on the cleat",Clause="NSCP 510.3.10",Formula="Rn = 2.4 d t Fu = "+N(beargrav/1000)+" kN"+(up>0?"; uplift toward the top edge: 1.2 lc t Fu, lc = "+N(lc)+" mm":"")+"; Ra = Rn / 2.00",Demand=vMax/n,Capacity=(up>0?bearup:beargrav)/2/1000,Unit="kN/bolt"});
  /* upstanding leg in flexure about its heel: M = Rt (bolt-group height - t), Ma = Fy Lc t^2 / 4 / 1.67 */
  double zc=c.FirstBolt+(n-1)*c.Pitch/2,rtC=r.CleatForces.Max(f=>Math.Abs(f.Rt)),mLeg=rtC*Math.Max(0,zc-ta)/1000,ma=afy*len*ta*ta/4/1.67/1e6;
  c.Checks.Add(new PurlinCleatCheck{Name="Cleat leg flexure",Clause="NSCP 506.11 (plate, Mn = Fy Z)",Formula="M = Rt (z - t) = "+N(rtC)+" x ("+N(zc)+" - "+N(ta)+") / 1000; Ma = Fy Lc t^2 / 4 / 1.67",Demand=mLeg,Capacity=ma,Unit="kN·m"});
  double rnC=r.CleatForces.Max(f=>Math.Abs(f.Rn));
  c.Checks.Add(new PurlinCleatCheck{Name="Cleat leg axial",Clause="NSCP 504.2 / 505.3",Formula="Ra = Fy Lc t / 1.67 = "+N(afy)+" x "+N(len)+" x "+N(ta)+" / 1.67",Demand=rnC,Capacity=afy*len*ta/1.67/1000,Unit="kN"});
  /* fillet welds along both ends of the horizontal leg (two lines, length = leg), elastic method: f = sqrt((Rn / 2L + M / S)^2 + (Rt / 2L)^2),
     S = 2 L^2 / 6; allowable 0.6 FEXX 0.707 w / 2.00 per mm */
  c.WeldMin=ta<=6?3:ta<=13?5:ta<=19?6:8;c.WeldMax=ta<6?ta:ta-2;double lw=angle.B,best=double.MaxValue;double fr=0;
  foreach(var f in r.CleatForces){double m=Math.Abs(f.Rt)*Math.Max(0,zc)*1;/* N.mm per kN x mm */double v=Math.Abs(f.Rn)*1000/(2*lw)+Math.Abs(f.Rt)*Math.Max(0,zc)*1000/(2*lw*lw/6),h=Math.Abs(f.Rt)*1000/(2*lw);fr=Math.Max(fr,Math.Sqrt(v*v+h*h));}
  double per=.6*Fexx*.707/2;c.Weld=c.WeldMin;foreach(var w in new double[]{3,4,5,6,8,10})if(w>=c.WeldMin&&w<=c.WeldMax+1e-9){c.Weld=w;if(fr<=per*w)break;}
  c.Checks.Add(new PurlinCleatCheck{Name="Fillet weld to the rafter ("+N(c.Weld)+" mm, both ends of the leg)",Clause="NSCP 510.2.4 (E70)",Formula="fr = sqrt((Rn / 2L + Rt z / (2 L^2 / 6))^2 + (Rt / 2L)^2), L = "+N(lw)+" mm; Ra = 0.6 FEXX 0.707 w / 2.00",Demand=fr,Capacity=per*c.Weld,Unit="N/mm"});
  c.Notes.Add("Bolt holes standard (d + 2 mm), washers under the head and the nut; pitch "+N(c.Pitch)+" mm (3d), first bolt "+N(c.FirstBolt)+" mm above the rafter, top edge "+N(topEdge)+" mm.");
  c.Notes.Add("The force along the slope is taken as bolt tension whichever side the cleat is on (prying neglected); the rafter flange is taken thicker than the cleat (minimum weld by the cleat, rafter base metal to be checked with the rafter).");
  return c;}
 static PurlinSupportForce Gov(List<PurlinSupportForce> f){return f==null||f.Count==0?new PurlinSupportForce{Case="-"}:f.OrderByDescending(q=>Math.Sqrt(q.Rn*q.Rn+q.Rt*q.Rt)).First();}
 static string N(double v){return v.ToString("0.###",CultureInfo.InvariantCulture);}
 /* the connection drawn to scale: elevation across the purlin (the section with the cleat, bolts and weld) and a side view along the purlin */
 internal static void Draw(Graphics g,RectangleF rc,PurlinDesignInput i,PurlinCleatDesign c,float fontSize){g.SmoothingMode=SmoothingMode.AntiAlias;g.FillRectangle(Brushes.White,rc);if(c==null||c.Angle==null)return;
  var ink=Color.FromArgb(40,52,66);var steel=Color.FromArgb(225,230,236);var cleatC=Color.FromArgb(205,120,20);var boltC=Color.FromArgb(190,45,45);
  double hp=i.Profile.H,bp=i.Profile.B,tp=Math.Max(1,i.Profile.T),lip=i.Profile.Lip,leg=c.Angle.H,ta=c.Angle.T,raf=Math.Max(bp+leg+60,160);
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,FontStyle.Bold))using(var br=new SolidBrush(ink)){
   float half=rc.Width/2-10;var left=new RectangleF(rc.X+6,rc.Y+18,half,rc.Height-40);var right=new RectangleF(rc.X+rc.Width/2+4,rc.Y+18,half,rc.Height-40);
   g.DrawString("SECTION ACROSS THE PURLIN",fb,br,left.X,rc.Y);g.DrawString("VIEW ALONG THE PURLIN (on the cleat leg)",fb,br,right.X,rc.Y);
   /* section: rafter top flange at the bottom, the purlin channel to the right of the cleat leg */
   double w=raf,h=hp+40;float s=(float)Math.Min(left.Width/w,left.Height/h);float ox=left.X+(float)(left.Width-w*s)/2,oy=left.Bottom-(float)(20*s);Func<double,double,PointF> P=(x,y)=>new PointF(ox+(float)(x*s),oy-(float)(y*s));
   using(var fill=new SolidBrush(steel))using(var pen=new Pen(ink,1.2f)){var flange=new RectangleF(P(0,0).X,P(0,0).Y,(float)(raf*s),(float)(12*s));g.FillRectangle(fill,flange);g.DrawRectangle(pen,flange.X,flange.Y,flange.Width,flange.Height);g.DrawString("rafter top flange",f,br,flange.X+2,flange.Bottom+1);
    double cx=30+leg;/* cleat heel at x = cx, horizontal leg to the left */
    using(var cf=new SolidBrush(Color.FromArgb(70,cleatC)))using(var cp=new Pen(cleatC,1.5f)){var pts=new[]{P(cx-leg,0),P(cx,0),P(cx,leg),P(cx-ta,leg),P(cx-ta,ta),P(cx-leg,ta)};g.FillPolygon(cf,pts);g.DrawPolygon(cp,pts);}
    /* weld triangles at both toes */
    using(var wb=new SolidBrush(ink)){float wl=(float)(c.Weld*s);var t0=P(cx-leg,0);g.FillPolygon(wb,new[]{t0,new PointF(t0.X-wl,t0.Y),new PointF(t0.X,t0.Y-wl)});var t1=P(cx,0);g.FillPolygon(wb,new[]{t1,new PointF(t1.X+wl,t1.Y),new PointF(t1.X,t1.Y-wl)});}
    /* purlin C: web against the leg face */
    double wx=cx;var cpts=new List<PointF>{P(wx+bp,lip),P(wx+bp,0),P(wx,0),P(wx,hp),P(wx+bp,hp),P(wx+bp,hp-lip)};using(var pp=new Pen(Color.FromArgb(39,110,160),Math.Max(1.5f,(float)(tp*s))))g.DrawLines(pp,cpts.ToArray());
    for(int k=0;k<c.Bolts;k++){double z=c.FirstBolt+k*c.Pitch;var a=P(cx-ta-8,z);var b=P(wx+tp+8,z);using(var bp2=new Pen(boltC,(float)Math.Max(2,c.Bolt*s))){g.DrawLine(bp2,a,b);}}
    var tag=P(wx+bp*0.45,hp*0.55);g.DrawString(i.Profile.Name,f,br,tag.X,tag.Y);string ctext=c.Angle.Name.Replace(" (PNS)","")+" x "+N(c.Length)+" long";var csz=g.MeasureString(ctext,f);var ct=P(cx-ta,leg*0.7);using(var cb=new SolidBrush(cleatC))g.DrawString(ctext,f,cb,ct.X-csz.Width-6,ct.Y-csz.Height/2);
    string wtext=N(c.Weld)+" mm fillet, both ends";var wsz=g.MeasureString(wtext,f);var wt=P(cx-leg,ta);g.DrawString(wtext,f,br,Math.Max(left.X,wt.X),wt.Y-wsz.Height-3);
    var bt=P(wx+bp+6,c.FirstBolt);g.DrawString(c.Bolts+"-"+BoltName(c.Bolt)+" machine bolts",f,new SolidBrush(boltC),bt.X,bt.Y-6);}
   /* view along the purlin: the cleat leg Lc wide with the bolt column(s) */
   double w2=Math.Max(c.Length+80,200),h2=leg+40;float s2=(float)Math.Min(right.Width/w2,right.Height/h2);float ox2=right.X+(float)(right.Width-w2*s2)/2,oy2=right.Bottom-(float)(20*s2);Func<double,double,PointF> Q=(x,y)=>new PointF(ox2+(float)(x*s2),oy2-(float)(y*s2));
   using(var fill=new SolidBrush(steel))using(var pen=new Pen(ink,1.2f)){var fl=new RectangleF(Q(0,0).X,Q(0,0).Y,(float)(w2*s2),(float)(12*s2));g.FillRectangle(fill,fl);g.DrawRectangle(pen,fl.X,fl.Y,fl.Width,fl.Height);}
   double x0=(w2-c.Length)/2;using(var cf=new SolidBrush(Color.FromArgb(70,cleatC)))using(var cp=new Pen(cleatC,1.5f)){var a=Q(x0,leg);g.FillRectangle(cf,a.X,a.Y,(float)(c.Length*s2),(float)(leg*s2));g.DrawRectangle(cp,a.X,a.Y,(float)(c.Length*s2),(float)(leg*s2));}
   var cols=c.Columns==2?new[]{c.Length/2-5-1.5*c.Bolt,c.Length/2+5+1.5*c.Bolt}:new[]{c.Length/2};
   if(c.Columns==2)using(var jp=new Pen(ink,1){DashStyle=DashStyle.Dash}){var a=Q(x0+c.Length/2,0);g.DrawLine(jp,a,Q(x0+c.Length/2,Math.Min(i.Profile.H,leg+30)));g.DrawString("purlin ends, 10 mm gap",f,br,a.X+3,Q(0,leg+28).Y);}
   using(var bb=new SolidBrush(boltC))foreach(var cx2 in cols)for(int k=0;k<c.Bolts;k++){var p=Q(x0+cx2,c.FirstBolt+k*c.Pitch);float r=(float)Math.Max(2.5,c.Hole*s2/2);g.FillEllipse(bb,p.X-r,p.Y-r,2*r,2*r);}
   /* dimensions: Lc, first bolt, pitch, top edge */
   using(var dp=new Pen(ink,.8f)){var a=Q(x0,-6);var b=Q(x0+c.Length,-6);g.DrawLine(dp,a.X,a.Y+(float)(18*s2),b.X,b.Y+(float)(18*s2));}
   var lt=Q(x0+c.Length/2,0);g.DrawString("Lc = "+N(c.Length),f,br,lt.X-20,lt.Y+(float)(12*s2)+2);
   float dx=Q(x0+c.Length+12,0).X;double prev=0;var marks=new List<double>{c.FirstBolt};for(int k=1;k<c.Bolts;k++)marks.Add(c.FirstBolt+k*c.Pitch);marks.Add(leg);
   using(var dp=new Pen(ink,.8f))foreach(var m in marks){var a=Q(0,prev);var b=Q(0,m);g.DrawLine(dp,dx,a.Y,dx,b.Y);g.DrawLine(dp,dx-3,b.Y,dx+3,b.Y);g.DrawString(N(m-prev),f,br,dx+3,(a.Y+b.Y)/2-6);prev=m;}}}
}
}
