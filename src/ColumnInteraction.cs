using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* the standard P-M interaction diagram of a column section (owner, 30 November 2026: "DAPAT YUNG P-M DIAGRAM DAPAT PARANG YUNG STANDARD"):
   computed here from the section, the bars as placed and f'c / fy by strain compatibility (NSCP 2015 422.2: ecu = 0.003, rectangular stress
   block 0.85 f'c over a = beta1 c, steel elastic-plastic Es = 200 000 MPa), phi from the net tensile strain (Table 421.2.2, tied: 0.65 at
   ety to 0.90 at 0.005), phi Pn capped at 0.80 phi Po (422.4.2.1, tied). One curve per axis, both signs of moment; the demand points
   are RCDC's (Pu, Mux) and (Pu, Muy) of every load combination. */
sealed class InteractionPoint {public double Pn,Mn,Phi;public double PhiPn{get{return Phi*Pn;}}public double PhiMn{get{return Phi*Mn;}}}
static class ColumnInteraction {
 const double Es=200000,Ecu=0.003;
 /* strength reduction factor of a tied column from the net tensile strain et (NSCP 2015 Table 421.2.2 = ACI 318-14 Table 21.2.2): compression
    controlled et <= ety (0.65), tension controlled et >= 0.005 (0.90), linear between - not ety + 0.003 of ACI 318-19, which reaches 0.90
    too early when fy < 420 MPa */
 internal static double Phi(double et,double ey){return et<=ey?0.65:et>=0.005?0.90:0.65+0.25*(et-ey)/(0.005-ey);}
 internal static double Beta1(double fc){return fc<=28?0.85:Math.Max(0.65,0.85-0.05*(fc-28)/7);}
 /* bars as (position along the bending depth from the face at 0, area) for bending "along D" (major: depth D) or "along B" (minor: depth B) */
 internal static List<double[]> Bars(ColumnReport.SectionData s,bool major){var list=new List<double[]>();bool wall;var pts=ColumnReport.BarPoints(s,out wall);
  for(int i=0;i<pts.Count;i++){double d=ColumnReport.BarDia(s,i,wall);list.Add(new[]{major?pts[i].Y:pts[i].X,Math.PI*d*d/4});}return list;}
 /* nominal and design points of the curve, compression on the face at 0 and then on the opposite face (moments negative), in kN and kNm */
 internal static List<InteractionPoint> Curve(ColumnReport.SectionData s,double fc,double fy,bool major,out double phiPnMax){var pts=new List<InteractionPoint>();phiPnMax=0;
  if(double.IsNaN(s.B)||double.IsNaN(s.D)||s.Bars.Count==0||!(fc>0)||!(fy>0))return pts;
  double h=major?s.D:s.B,b=major?s.B:s.D;var bars=Bars(s,major);double ast=bars.Sum(x=>x[1]),ag=b*h,b1=Beta1(fc),ey=fy/Es;
  double po=0.85*fc*(ag-ast)+fy*ast;phiPnMax=0.80*0.65*po/1000;
  foreach(int side in new[]{1,-1}){var one=new List<InteractionPoint>();
   /* depths measured from the compression face */
   var d=bars.Select(x=>new[]{side==1?x[0]:h-x[0],x[1]}).ToList();double dt=d.Max(x=>x[0]);
   one.Add(new InteractionPoint{Pn=-fy*ast/1000,Mn=0,Phi=0.90});
   for(int k=0;k<=160;k++){double c=h*0.02*Math.Pow(60/0.02,k/160.0);double a=Math.Min(b1*c,h);double cc=0.85*fc*a*b,p=cc,m=cc*(h/2-a/2);
    foreach(var x in d){double es=Ecu*(c-x[0])/c;double fs=Math.Max(-fy,Math.Min(fy,Es*es));double f=(x[0]<a?fs-0.85*fc:fs)*x[1];p+=f;m+=f*(h/2-x[0]);}
    double et=Ecu*(dt-c)/c;double phi=Phi(et,ey);
    one.Add(new InteractionPoint{Pn=p/1000,Mn=side*m/1e6,Phi=phi});}
   one.Add(new InteractionPoint{Pn=po/1000,Mn=0,Phi=0.65});pts.AddRange(side==1?one:Enumerable.Reverse(one));}
  return pts;}
 /* phi Mn of the design curve at an axial force (the smaller side), for the check of a demand point */
 internal static double PhiMnAt(List<InteractionPoint> curve,double phiPnMax,double pu,int sign){var side=curve.Where(q=>Math.Sign(q.Mn)==sign||q.Mn==0).ToList();double best=double.NaN;
  for(int i=0;i+1<side.Count;i++){double p1=Math.Min(side[i].PhiPn,phiPnMax),p2=Math.Min(side[i+1].PhiPn,phiPnMax);if((pu-p1)*(pu-p2)<=0&&p1!=p2){double t=(pu-p1)/(p2-p1);double m=side[i].PhiMn+t*(side[i+1].PhiMn-side[i].PhiMn);if(double.IsNaN(best)||Math.Abs(m)>Math.Abs(best))best=m;}}return best;}
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v){return v.ToString("0",Ci);}
 /* the diagram: design curve filled, nominal curve dashed, phi Pn,max line, demand points (governing in red) */
 internal static void Draw(Graphics g,RectangleF r,ColumnReport.SectionData s,double fc,double fy,bool major,List<KeyValuePair<double,double>> demand,KeyValuePair<double,double>? governing,string title){
  double cap;var c=Curve(s,fc,fy,major,out cap);DrawCurve(g,r,c,cap,demand,governing,title,"φMn"+(major?"x":"y")+" (kNm)");}
 internal static void DrawCurve(Graphics g,RectangleF r,List<InteractionPoint> c,double cap,List<KeyValuePair<double,double>> demand,KeyValuePair<double,double>? governing,string title,string xLabel){
  var ink=Color.FromArgb(34,40,49);
  CalculationDocument.Text(g,title,r.X,r.Y,r.Width,10,7,true,ink);if(c.Count==0){CalculationDocument.Text(g,"Section, bars or f'c / fy not read.",r.X,r.Y+14,r.Width,10);return;}
  double mmax=Math.Max(c.Max(q=>Math.Abs(q.Mn)),demand.Count>0?demand.Max(q=>Math.Abs(q.Value)):0)*1.08,pmax=c.Max(q=>q.Pn)*1.05,pmin=c.Min(q=>q.Pn)*1.1;if(demand.Count>0){pmax=Math.Max(pmax,demand.Max(q=>q.Key)*1.05);pmin=Math.Min(pmin,demand.Min(q=>q.Key)*1.1);}
  var plot=new RectangleF(r.X+34,r.Y+22,r.Width-42,r.Height-48);Func<double,double,PointF> P=(m,p)=>new PointF(plot.X+(float)((m+mmax)/(2*mmax))*plot.Width,plot.Bottom-(float)((p-pmin)/(pmax-pmin))*plot.Height);
  var grid=Color.FromArgb(214,220,228);using(var pen=new Pen(grid,0.6f)){for(int i=0;i<=4;i++){float x=plot.X+plot.Width*i/4;g.DrawLine(pen,x,plot.Y,x,plot.Bottom);TextC(g,F(-mmax+2*mmax*i/4),x,plot.Bottom+1,40,10,7,false,ink);}
   for(int i=0;i<=4;i++){double pv=pmin+(pmax-pmin)*i/4;float y=P(0,pv).Y;g.DrawLine(pen,plot.X,y,plot.Right,y);TextR(g,F(pv),plot.X-2,y-5,40,10,7,ink);}}
  using(var axis=new Pen(Color.Gray,0.8f)){var o=P(0,0);g.DrawLine(axis,plot.X,o.Y,plot.Right,o.Y);g.DrawLine(axis,o.X,plot.Y,o.X,plot.Bottom);}
  var design=c.Select(q=>P(q.PhiMn,Math.Min(q.PhiPn,cap))).ToArray();var nominal=c.Select(q=>P(q.Mn,q.Pn)).ToArray();
  using(var f=new SolidBrush(Color.FromArgb(60,32,128,96)))g.FillPolygon(f,design);using(var pen=new Pen(Color.FromArgb(32,128,96),1.3f))g.DrawPolygon(pen,design);
  using(var pen=new Pen(Color.FromArgb(120,128,140),0.8f){DashStyle=DashStyle.Dash})g.DrawPolygon(pen,nominal);
  using(var dem=new SolidBrush(Color.FromArgb(190,40,110,160)))foreach(var q in demand){var pt=P(q.Value,q.Key);g.FillEllipse(dem,pt.X-1.3f,pt.Y-1.3f,2.6f,2.6f);}
  if(governing.HasValue){var pt=P(governing.Value.Value,governing.Value.Key);using(var b=new SolidBrush(Color.FromArgb(192,48,40)))g.FillEllipse(b,pt.X-3,pt.Y-3,6,6);}
  using(var pen=new Pen(ink,0.8f))g.DrawRectangle(pen,plot.X,plot.Y,plot.Width,plot.Height);
  CalculationDocument.Text(g,xLabel,plot.X,r.Bottom-12,plot.Width,11,7,true,ink);}

 /* biaxial bending (owner, 30 November 2026: "YUNG SA P-M DIAGRAM WALA NG IBANG VIEW YUN OR ROTATION"; chose the 3D P-Mx-My surface and the P-M
    diagram at the resultant angle): the same strain compatibility with the neutral axis at any angle t. The depth of a point below the extreme
    compression corner is measured along n = (cos t, sin t); the stress block is the part of the section within a = beta1 c of that corner
    (polygon clipped by the line), bars by their strains. Mx is about the axis of the major diagram (lever along D), My about the minor one. */
 internal sealed class Point3 {public double Pn,Mx,My,Phi;public double M{get{return Math.Sqrt(Mx*Mx+My*My);}}}
 static List<double[]> Bars2(ColumnReport.SectionData s){var list=new List<double[]>();bool wall;var pts=ColumnReport.BarPoints(s,out wall);
  for(int i=0;i<pts.Count;i++){double d=ColumnReport.BarDia(s,i,wall);list.Add(new[]{pts[i].X,pts[i].Y,Math.PI*d*d/4});}return list;}
 /* area and centroid of the rectangle part with depth <= a along n */
 static void Block(double B,double D,double nx,double ny,double dmin,double a,out double area,out double cx,out double cy){
  var poly=new List<double[]>{new[]{0.0,0.0},new[]{B,0.0},new[]{B,D},new[]{0.0,D}};var cut=new List<double[]>();
  Func<double[],double> dep=q=>q[0]*nx+q[1]*ny-dmin;
  for(int i=0;i<poly.Count;i++){var p=poly[i];var q=poly[(i+1)%poly.Count];double dp=dep(p)-a,dq=dep(q)-a;if(dp<=0)cut.Add(p);if(dp*dq<0){double t=dp/(dp-dq);cut.Add(new[]{p[0]+t*(q[0]-p[0]),p[1]+t*(q[1]-p[1])});}}
  area=0;cx=0;cy=0;for(int i=0;i<cut.Count;i++){var p=cut[i];var q=cut[(i+1)%cut.Count];double cr=p[0]*q[1]-q[0]*p[1];area+=cr;cx+=(p[0]+q[0])*cr;cy+=(p[1]+q[1])*cr;}
  area/=2;if(Math.Abs(area)<1e-9){area=0;cx=B/2;cy=D/2;return;}cx/=6*area;cy/=6*area;area=Math.Abs(area);}
 static Point3 At(List<double[]> bars,double B,double D,double fc,double fy,double t,double c){double nx=Math.Cos(t),ny=Math.Sin(t);
  double dmin=Math.Min(Math.Min(0,B*nx),Math.Min(D*ny,B*nx+D*ny)),h=Math.Max(Math.Max(0,B*nx),Math.Max(D*ny,B*nx+D*ny))-dmin;double b1=Beta1(fc),ey=fy/Es;
  double a=Math.Min(b1*c,h),area,cx,cy;Block(B,D,nx,ny,dmin,a,out area,out cx,out cy);double cc=0.85*fc*area,p=cc,mx=cc*(D/2-cy),my=cc*(B/2-cx),dt=0;
  foreach(var x in bars){double dd=x[0]*nx+x[1]*ny-dmin;dt=Math.Max(dt,dd);double es=Ecu*(c-dd)/c;double fs=Math.Max(-fy,Math.Min(fy,Es*es));double f=(dd<a?fs-0.85*fc:fs)*x[2];p+=f;mx+=f*(D/2-x[1]);my+=f*(B/2-x[0]);}
  double et=Ecu*(dt-c)/c;double phi=Phi(et,ey);return new Point3{Pn=p/1000,Mx=mx/1e6,My=my/1e6,Phi=phi};}
 /* meridians of the nominal surface, one per neutral-axis angle (5 degrees), each from pure tension to Po */
 internal static List<List<Point3>> Surface(ColumnReport.SectionData s,double fc,double fy,out double phiPnMax){var mer=new List<List<Point3>>();phiPnMax=0;
  if(double.IsNaN(s.B)||double.IsNaN(s.D)||s.Bars.Count==0||!(fc>0)||!(fy>0))return mer;var bars=Bars2(s);double ast=bars.Sum(x=>x[2]),po=0.85*fc*(s.B*s.D-ast)+fy*ast;phiPnMax=0.80*0.65*po/1000;
  double hmax=Math.Sqrt(s.B*s.B+s.D*s.D);
  /* slender sections (walls) need a finer neutral-axis step: a small turn of the neutral axis swings the moment far (1 degree when D/B or B/D > 2.5) */
  int na=Math.Max(s.B,s.D)>2.5*Math.Min(s.B,s.D)?360:72;
  for(int k=0;k<na;k++){double t=k*2*Math.PI/na;var one=new List<Point3>{new Point3{Pn=-fy*ast/1000,Phi=0.90}};
   for(int j=0;j<=90;j++){double c=hmax*0.02*Math.Pow(60/0.02,j/90.0);one.Add(At(bars,s.B,s.D,fc,fy,t,c));}
   one.Add(new Point3{Pn=po/1000,Phi=0.65});mer.Add(one);}
  return mer;}
 static double Wrap(double x){while(x>Math.PI)x-=2*Math.PI;while(x<=-Math.PI)x+=2*Math.PI;return x;}
 /* the P-M curve in the plane of the resultant moment at angle beta = atan2(My, Mx): at every depth c the neutral-axis angle whose moment points
    along beta (interpolated between the 5-degree meridians); beta + 180 degrees gives the negative side. Same layout as Curve. */
 internal static List<InteractionPoint> AtAngle(List<List<Point3>> mer,double beta){var pts=new List<InteractionPoint>();if(mer.Count==0)return pts;
  foreach(int side in new[]{1,-1}){var one=Side(mer,side==1?beta:beta+Math.PI).Select(q=>new InteractionPoint{Pn=q.Pn,Mn=side*q.M,Phi=q.Phi}).ToList();pts.AddRange(side==1?one:Enumerable.Reverse(one));}
  return pts;}
 /* one side: the points (Pn, Mx, My, phi) whose moment points along angle b, from pure tension to Po */
 internal static List<Point3> Side(List<List<Point3>> mer,double b){int n=mer[0].Count;var one=new List<Point3>{new Point3{Pn=mer[0][0].Pn,Phi=0.90}};
  for(int j=1;j<n-1;j++){Point3 best=null;double bestM=-1;
   for(int k=0;k<mer.Count;k++){var p=mer[k][j];var q=mer[(k+1)%mer.Count][j];if(p.M<1e-9||q.M<1e-9)continue;double dp=Wrap(Math.Atan2(p.My,p.Mx)-b),dq=Wrap(Math.Atan2(q.My,q.Mx)-b);
    if(Math.Abs(dp)>Math.PI/2||Math.Abs(dq)>Math.PI/2||dp*dq>0)continue;double t=dp==dq?0:dp/(dp-dq);var x=new Point3{Pn=p.Pn+t*(q.Pn-p.Pn),Mx=p.Mx+t*(q.Mx-p.Mx),My=p.My+t*(q.My-p.My),Phi=p.Phi+t*(q.Phi-p.Phi)};
    if(x.M>bestM){bestM=x.M;best=x;}}
   if(best!=null)one.Add(best);}
  one.Add(new Point3{Pn=mer[0][n-1].Pn,Phi=0.65});return one;}
 /* design values (phi Mx, phi My, phi Pn) of one side, cut exactly at phi Pn,max: the point where the curve reaches the cap is interpolated, the rest
    of the curve lies on the cap */
 static List<double[]> Capped(List<Point3> side,double cap){var o=new List<double[]>();double[] prev=null;bool over=false;
  foreach(var q in side){var d=new[]{q.Phi*q.Mx,q.Phi*q.My,q.Phi*q.Pn};
   if(!over&&d[2]>=cap){if(prev!=null&&prev[2]<cap){double t=(cap-prev[2])/(d[2]-prev[2]);o.Add(new[]{prev[0]+t*(d[0]-prev[0]),prev[1]+t*(d[1]-prev[1]),cap});}over=true;}
   if(over){o.Add(new[]{0.0,0.0,cap});break;}o.Add(d);prev=d;}
  return o;}
 static void TextC(Graphics g,string text,float cx,float y,float w,float h,float size,bool bold,Color color){using(var font=ReportPaperScope.MakeFont(Math.Max(7,size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point))using(var brush=new SolidBrush(color))using(var f=new StringFormat{Alignment=StringAlignment.Center})g.DrawString(text,font,brush,new RectangleF(cx-w/2,y,w,h),f);}
 static void TextR(Graphics g,string text,float right,float y,float w,float h,float size,Color color){using(var font=ReportPaperScope.MakeFont(Math.Max(7,size),FontStyle.Regular,GraphicsUnit.Point))using(var brush=new SolidBrush(color))using(var f=new StringFormat{Alignment=StringAlignment.Far})g.DrawString(text,font,brush,new RectangleF(right-w,y,w,h),f);}
 /* phi Mn of the surface along the moment direction (mx, my) at the axial force pu (the larger moment where the curve crosses pu twice); 0 above
    phi Pn,max, NaN when the direction or force is outside the curves */
 internal static double CapacityAt(List<List<Point3>> mer,double cap,double pu,double mx,double my){if(mer.Count==0)return double.NaN;if(pu>=cap)return 0;
  var side=Capped(Side(mer,Math.Atan2(my,mx)),cap);double best=double.NaN;
  for(int i=0;i+1<side.Count;i++){var a=side[i];var b=side[i+1];if((pu-a[2])*(pu-b[2])<=0&&a[2]!=b[2]){double t=(pu-a[2])/(b[2]-a[2]);double m=Math.Sqrt(Math.Pow(a[0]+t*(b[0]-a[0]),2)+Math.Pow(a[1]+t*(b[1]-a[1]),2));if(double.IsNaN(best)||m>best)best=m;}}
  return best;}
 /* how far the surface is from RCDC's own capacities: the median of (this surface / RCDC Mcap) over the combinations with a moment, for the axes as
    read and swapped (owner, 3 December 2026: "sure ka bang tama yung 3D diagram" - dots far outside a surface that RCDC passes) */
 internal static double Agreement(List<List<Point3>> mer,double cap,List<double[]> demand,bool swap){var r=new List<double>();double mmax=demand.Count>0?demand.Max(q=>Math.Sqrt(q[1]*q[1]+q[2]*q[2])):0;
  foreach(var q in demand){if(q.Length<4||!(q[3]>0))continue;double mx=swap?q[2]:q[1],my=swap?q[1]:q[2];if(Math.Sqrt(mx*mx+my*my)<0.02*mmax)continue;double c=CapacityAt(mer,cap,q[0],mx,my);if(c>0)r.Add(c/q[3]);}
  if(r.Count==0)return double.NaN;r.Sort();return r[r.Count/2];}
 /* the 3D design surface (phi, capped at phi Pn,max) as a wire frame in isometric view: meridians every 15 degrees, rings at equal phi Pn steps,
    the demand (Pu, Mux, Muy) of every combination, the governing one in red */
 internal static void DrawSurface(Graphics g,RectangleF r,ColumnReport.SectionData s,double fc,double fy,List<double[]> demand,double[] governing,string title){
  double cap;var mer=Surface(s,fc,fy,out cap);var ink=Color.FromArgb(34,40,49);CalculationDocument.Text(g,title,r.X,r.Y,r.Width,10,7,true,ink);
  if(mer.Count==0){CalculationDocument.Text(g,"Section, bars or f'c / fy not read.",r.X,r.Y+14,r.Width,10);return;}
  /* checked against RCDC: each combination row carries RCDC's capacity Mcap. When Mux / Muy read the other way round fit RCDC clearly better, the
     demand is plotted swapped; when neither fits within 15 %, the figure says so - the dots are then not checked against this surface (e.g. forces of a
     combined wall drawn on one of its elements) and RCDC's ratios govern */
  string warn=null;{double a0=Agreement(mer,cap,demand,false),a1=Agreement(mer,cap,demand,true);Func<double,double> off=x=>double.IsNaN(x)?double.MaxValue:Math.Abs(Math.Log(x));
   if(off(a1)<off(a0)&&off(a1)<Math.Log(1.15)&&off(a0)>Math.Log(1.15)){demand=demand.Select(q=>{var c=(double[])q.Clone();c[1]=q[2];c[2]=q[1];return c;}).ToList();if(governing!=null){governing=(double[])governing.Clone();var t=governing[1];governing[1]=governing[2];governing[2]=t;}warn="Mux / Muy of RCDC taken about the other section axes (they match RCDC's capacities that way).";}
   else if(!double.IsNaN(a0)&&off(a0)>Math.Log(1.15))warn="This surface (section and bars as read) gives "+F(a0*100)+" % of RCDC's capacity at the same Pu: the dots are not checked against it - RCDC's ratios govern"+(a0<1?" (forces of a combined wall drawn on one element?).":".");}
  /* the surface as curves at constant moment angle (5 degrees apart), design values capped at phi Pn,max */
  /* the curves are spaced evenly in the drawn (per-axis scaled) view, so a wall's curves do not crowd at one axis */
  double axm=mer.SelectMany(m=>m).Max(q=>Math.Abs(q.Phi*q.Mx)),aym=mer.SelectMany(m=>m).Max(q=>Math.Abs(q.Phi*q.My));if(!(axm>0))axm=1;if(!(aym>0))aym=1;
  var sides=new List<List<double[]>>();for(int k=0;k<72;k++){double bn=k*Math.PI/36,b=Math.Atan2(Math.Sin(bn)*aym,Math.Cos(bn)*axm);sides.Add(Capped(Side(mer,b),cap));}
  var all=sides.SelectMany(x=>x).ToList();
  /* each moment axis on its own scale (owner, 2 December 2026: "yung diagram ayusin" - a wall 8000 x 250 has phi Mnx about 30 times phi Mny, and one
     common scale flattened the surface into a thin fin); the axis ends give the scale of each */
  double mmx=Math.Max(all.Max(q=>Math.Abs(q[0])),demand.Count>0?demand.Max(q=>Math.Abs(q[1])):0)*1.12,mmy=Math.Max(all.Max(q=>Math.Abs(q[1])),demand.Count>0?demand.Max(q=>Math.Abs(q[2])):0)*1.12;double mm=Math.Max(mmx,mmy);
  double pbot=all.Min(q=>q[2]),pmin=Math.Min(pbot,demand.Count>0?demand.Min(q=>q[0]):0),pmax=Math.Max(cap,demand.Count>0?demand.Max(q=>q[0]):0)*1.12;if(!(mmx>0)||!(mmy>0)||pmax<=pmin)return;
  const double c30=0.866,s30=0.28,vh=1.1;Func<double,double,double,PointF> raw=(mx,my,p)=>new PointF((float)((mx/mmx-my/mmy)*c30),(float)(-(p-pmin)/(pmax-pmin)*vh+(mx/mmx+my/mmy)*s30));
  var plot=new RectangleF(r.X+44,r.Y+14,r.Width-54,r.Height-20);float rx0=(float)(-c30*1.02),rx1=(float)(c30*1.02),ry0=(float)(-vh-0.04),ry1=(float)(s30*1.08);
  float sc=Math.Min(plot.Width/(rx1-rx0),plot.Height/(ry1-ry0));float ox=plot.X+(plot.Width-(rx1-rx0)*sc)/2-rx0*sc,oy=plot.Y+(plot.Height-(ry1-ry0)*sc)/2-ry0*sc;
  Func<double,double,double,PointF> P=(mx,my,p)=>{var q=raw(mx,my,p);return new PointF(ox+q.X*sc,oy+q.Y*sc);};
  var grey=Color.FromArgb(90,98,110);var green=Color.FromArgb(32,128,96);
  /* phi Pn scale at the left with the ring levels */
  int rings=5;var levels=Enumerable.Range(1,rings).Select(i=>pbot+(cap-pbot)*i/rings).ToList();if(pbot<0){levels.RemoveAll(l=>Math.Abs(l)<(cap-pbot)*0.1);levels.Add(0);}levels.Sort();
  float sx=plot.X-4;using(var sp=new Pen(grey,0.6f)){g.DrawLine(sp,sx,P(0,0,pmin).Y,sx,P(0,0,pmax).Y);foreach(var l in levels){float y=P(0,0,l).Y;g.DrawLine(sp,sx-2,y,sx,y);TextR(g,F(l),sx-3,y-5,40,10,6,grey);}}
  CalculationDocument.Text(g,"φPn (kN)",sx+4,P(0,0,pmax).Y-4,60,10,6,true,ink);
  /* back half (away from the viewer, moment angle 135..315 degrees) light, front half dark */
  Func<int,bool> front=k=>Math.Cos(k*Math.PI/36-Math.PI/4)>-0.02;
  using(var back=new Pen(Color.FromArgb(70,32,128,96),0.45f))for(int k=0;k<72;k+=3)if(!front(k))g.DrawLines(back,sides[k].Select(q=>P(q[0],q[1],q[2])).ToArray());
  using(var ax=new Pen(Color.FromArgb(150,128,128,128),0.6f)){g.DrawLine(ax,P(-mmx,0,0),P(mmx,0,0));g.DrawLine(ax,P(0,-mmy,0),P(0,mmy,0));g.DrawLine(ax,P(0,0,pmin),P(0,0,pmax));}
  double sxm=all.Max(q=>Math.Abs(q[0])),sym=all.Max(q=>Math.Abs(q[1]));
  var ex=P(mmx,0,0);float exX=Math.Min(ex.X-58,r.Right-62);CalculationDocument.Text(g,"φMnx (kNm)",exX,ex.Y+2,64,10,6,true,ink);CalculationDocument.Text(g,"max "+F(sxm),exX,ex.Y+11,64,10,6,false,grey);
  var ey=P(0,mmy,0);float eyX=Math.Max(ey.X-10,r.X+2);CalculationDocument.Text(g,"φMny (kNm)",eyX,ey.Y+2,64,10,6,true,ink);CalculationDocument.Text(g,"max "+F(sym),eyX,ey.Y+11,64,10,6,false,grey);
  /* tick at the surface's largest moment on each axis */using(var tp=new Pen(grey,0.6f)){foreach(var t in new[]{P(sxm,0,0),P(-sxm,0,0),P(0,sym,0),P(0,-sym,0)})g.DrawLine(tp,t.X,t.Y-2,t.X,t.Y+2);}
  /* rings at the scale levels */
  foreach(var l in levels){var ring=new List<PointF>();var fr=new List<bool>();for(int k=0;k<72;k++){var d=sides[k];for(int j=0;j+1<d.Count;j++){if((d[j][2]-l)*(d[j+1][2]-l)<=0&&d[j][2]!=d[j+1][2]){double t=(l-d[j][2])/(d[j+1][2]-d[j][2]);ring.Add(P(d[j][0]+t*(d[j+1][0]-d[j][0]),d[j][1]+t*(d[j+1][1]-d[j][1]),l));fr.Add(front(k));break;}}}
   if(ring.Count<3)continue;bool top=Math.Abs(l-cap)<1e-6,zero=Math.Abs(l)<1e-6;
   using(var bp=new Pen(Color.FromArgb(60,32,128,96),0.4f))using(var fp=new Pen(Color.FromArgb(top||zero?220:150,32,128,96),top||zero?0.9f:0.5f))for(int i=0;i<ring.Count;i++)g.DrawLine(fr[i]&&fr[(i+1)%ring.Count]?fp:bp,ring[i],ring[(i+1)%ring.Count]);}
  using(var mp=new Pen(green,0.8f))for(int k=0;k<72;k+=3)if(front(k))g.DrawLines(mp,sides[k].Select(q=>P(q[0],q[1],q[2])).ToArray());
  using(var dem=new SolidBrush(Color.FromArgb(190,40,110,160)))foreach(var q in demand){var pt=P(q[1],q[2],q[0]);g.FillEllipse(dem,pt.X-1.2f,pt.Y-1.2f,2.4f,2.4f);}
  if(governing!=null){var pt=P(governing[1],governing[2],governing[0]);using(var gp=new Pen(Color.FromArgb(192,48,40),0.6f){DashStyle=DashStyle.Dot}){var b=P(governing[1],governing[2],0);g.DrawLine(gp,b,pt);g.DrawLine(gp,P(0,0,0),b);}
   using(var b=new SolidBrush(Color.FromArgb(192,48,40)))g.FillEllipse(b,pt.X-3,pt.Y-3,6,6);}
  if(warn!=null)CalculationDocument.Text(g,warn,r.X,r.Y+11,r.Width,20,6,false,Color.FromArgb(192,48,40));}
}
}
