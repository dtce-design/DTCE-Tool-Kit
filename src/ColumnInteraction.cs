using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* the standard P-M interaction diagram of a column section (owner, 30 November 2026: "DAPAT YUNG P-M DIAGRAM DAPAT PARANG YUNG STANDARD"):
   computed here from the section, the bars as placed and f'c / fy by strain compatibility (NSCP 2015 422.2: ecu = 0.003, rectangular stress
   block 0.85 f'c over a = beta1 c, steel elastic-plastic Es = 200 000 MPa), phi from the net tensile strain (421.2.2, tied: 0.65 to 0.90
   between ety and ety + 0.003), phi Pn capped at 0.80 phi Po (422.4.2.1, tied). One curve per axis, both signs of moment; the demand points
   are RCDC's (Pu, Mux) and (Pu, Muy) of every load combination. */
sealed class InteractionPoint {public double Pn,Mn,Phi;public double PhiPn{get{return Phi*Pn;}}public double PhiMn{get{return Phi*Mn;}}}
static class ColumnInteraction {
 const double Es=200000,Ecu=0.003;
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
    double et=Ecu*(dt-c)/c;double phi=et<=ey?0.65:et>=ey+0.003?0.90:0.65+0.25*(et-ey)/0.003;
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
  double cap;var c=Curve(s,fc,fy,major,out cap);var ink=Color.FromArgb(34,40,49);
  CalculationDocument.Text(g,title,r.X,r.Y,r.Width,10,7,true,ink);if(c.Count==0){CalculationDocument.Text(g,"Section, bars or f'c / fy not read.",r.X,r.Y+14,r.Width,10);return;}
  double mmax=Math.Max(c.Max(q=>Math.Abs(q.Mn)),demand.Count>0?demand.Max(q=>Math.Abs(q.Value)):0)*1.08,pmax=c.Max(q=>q.Pn)*1.05,pmin=c.Min(q=>q.Pn)*1.1;if(demand.Count>0){pmax=Math.Max(pmax,demand.Max(q=>q.Key)*1.05);pmin=Math.Min(pmin,demand.Min(q=>q.Key)*1.1);}
  var plot=new RectangleF(r.X+34,r.Y+22,r.Width-42,r.Height-48);Func<double,double,PointF> P=(m,p)=>new PointF(plot.X+(float)((m+mmax)/(2*mmax))*plot.Width,plot.Bottom-(float)((p-pmin)/(pmax-pmin))*plot.Height);
  var grid=Color.FromArgb(214,220,228);using(var pen=new Pen(grid,0.6f)){for(int i=0;i<=4;i++){float x=plot.X+plot.Width*i/4;g.DrawLine(pen,x,plot.Y,x,plot.Bottom);CalculationDocument.Text(g,F(-mmax+2*mmax*i/4),x-16,plot.Bottom+1,32,10);}
   for(int i=0;i<=4;i++){double pv=pmin+(pmax-pmin)*i/4;float y=P(0,pv).Y;g.DrawLine(pen,plot.X,y,plot.Right,y);CalculationDocument.Text(g,F(pv),r.X,y-9,32,9);}}
  using(var axis=new Pen(Color.Gray,0.8f)){var o=P(0,0);g.DrawLine(axis,plot.X,o.Y,plot.Right,o.Y);g.DrawLine(axis,o.X,plot.Y,o.X,plot.Bottom);}
  var design=c.Select(q=>P(q.PhiMn,Math.Min(q.PhiPn,cap))).ToArray();var nominal=c.Select(q=>P(q.Mn,q.Pn)).ToArray();
  using(var f=new SolidBrush(Color.FromArgb(60,32,128,96)))g.FillPolygon(f,design);using(var pen=new Pen(Color.FromArgb(32,128,96),1.3f))g.DrawPolygon(pen,design);
  using(var pen=new Pen(Color.FromArgb(120,128,140),0.8f){DashStyle=DashStyle.Dash})g.DrawPolygon(pen,nominal);
  using(var dem=new SolidBrush(Color.FromArgb(190,40,110,160)))foreach(var q in demand){var pt=P(q.Value,q.Key);g.FillEllipse(dem,pt.X-1.3f,pt.Y-1.3f,2.6f,2.6f);}
  if(governing.HasValue){var pt=P(governing.Value.Value,governing.Value.Key);using(var b=new SolidBrush(Color.FromArgb(192,48,40)))g.FillEllipse(b,pt.X-3,pt.Y-3,6,6);}
  using(var pen=new Pen(ink,0.8f))g.DrawRectangle(pen,plot.X,plot.Y,plot.Width,plot.Height);
  CalculationDocument.Text(g,"φMn"+(major?"x":"y")+" (kNm)",plot.X,r.Bottom-12,plot.Width,11,7,true,ink);}
}
}
