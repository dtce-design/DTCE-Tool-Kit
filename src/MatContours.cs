using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Settlement and base pressure contours of the mat from the node displacements SFA printed (owner, 11 December 2026: "wala kang diagram ng
   deflection base pressure etc?"). Each node carries its X / Z and DY per combination; the plan is shaded from the nodes (inverse-distance between
   the nearest nodes, banded), the base pressure is SFA's soil spring q = ks x settlement where the node presses on the soil and zero where it lifts. */
static class MatContours {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static readonly Color Ink=Color.FromArgb(34,40,49),Muted=Color.FromArgb(90,98,110);
 static readonly Color[] Stops={Color.FromArgb(49,54,149),Color.FromArgb(69,117,180),Color.FromArgb(116,173,209),Color.FromArgb(224,243,248),Color.FromArgb(254,224,144),Color.FromArgb(244,109,67),Color.FromArgb(165,0,38)};
 const int Bands=12;
 static string F(double v,string f="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(f,Ci);}
 static void T(Graphics g,string s,float x,float y,float w,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,14,7,bold,c);}
 /* the subgrade modulus (kN/m3): the soil support value, else SFA's peak pressure over its peak settlement */
 internal static double Ks(SfaMat m){if(m.Ks>0)return m.Ks;var s=m.Service.Where(x=>x.Q>0&&x.Settle>0).OrderByDescending(x=>x.Q).FirstOrDefault();return s==null?double.NaN:s.Q/(s.Settle/1000);}
 internal static double Value(SfaMat m,double dy,bool pressure){double s=-dy;return pressure?(s>0?Ks(m)*s/1000:0):s;}
 static Color Ramp(double t){if(double.IsNaN(t))return Color.White;t=Math.Max(0,Math.Min(1,t));t=Math.Min(Bands-1,Math.Floor(t*Bands))/(Bands-1);double p=t*(Stops.Length-1);int i=Math.Min(Stops.Length-2,(int)p);double f=p-i;var a=Stops[i];var b=Stops[i+1];
  return Color.FromArgb((int)(a.R+(b.R-a.R)*f),(int)(a.G+(b.G-a.G)*f),(int)(a.B+(b.B-a.B)*f));}
 /* value at a plan point from the nearest nodes (inverse distance squared); NaN outside the meshed area */
 sealed class Grid {readonly SfaField fd;readonly Dictionary<int,double> v;readonly Dictionary<long,List<int>> bins=new Dictionary<long,List<int>>();const double B=1.0;
  internal Grid(SfaField f,Dictionary<int,double> values){fd=f;v=values;foreach(var i in values.Keys){long k=Key(Math.Floor(f.X[i]/B),Math.Floor(f.Z[i]/B));List<int> l;if(!bins.TryGetValue(k,out l)){l=new List<int>();bins[k]=l;}l.Add(i);}}
  static long Key(double a,double b){return ((long)a+100000)*1000003L+((long)b+100000);}
  internal double At(double x,double z){double bx=Math.Floor(x/B),bz=Math.Floor(z/B);double sw=0,sv=0,best=double.MaxValue;
   for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){List<int> l;if(!bins.TryGetValue(Key(bx+i,bz+j),out l))continue;foreach(var n in l){double dx=fd.X[n]-x,dz=fd.Z[n]-z,d2=dx*dx+dz*dz;if(d2<1e-10)return v[n];if(d2>1.0)continue;best=Math.Min(best,d2);double w=1/(d2*d2);sw+=w;sv+=w*v[n];}}
   return sw>0?sv/sw:double.NaN;}}
 static Dictionary<int,double> Values(SfaMat m,string lc,bool pressure){var o=new Dictionary<int,double>();foreach(var kv in m.Field.Dy[lc])o[kv.Key]=Value(m,kv.Value,pressure);return o;}
 /* plan of the mat shaded by settlement (mm) or base pressure (kPa) under one combination, with the columns, the peak and a colour scale */
 internal static void Plan(Graphics g,RectangleF r,SfaMat m,string lc,bool pressure){if(!m.Field.Has(lc)||!(m.Lx>0&&m.Lz>0))return;var st=g.Save();
  var vals=Values(m,lc,pressure);var grid=new Grid(m.Field,vals);double vmax=vals.Values.Max(),vmin=pressure?0:vals.Values.Min();if(vmax-vmin<1e-9)vmax=vmin+1;
  float sc=(float)Math.Min((r.Width-150)/m.Lx,(r.Height-46)/m.Lz);float w=(float)(m.Lx*sc),h=(float)(m.Lz*sc),ox=r.X+34,oy=r.Y+20;
  int nx=Math.Max(40,Math.Min(320,(int)(w*2))),nz=Math.Max(40,Math.Min(330,(int)(h*2)));
  using(var bmp=new Bitmap(nx,nz,PixelFormat.Format32bppArgb)){for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){double x=m.X0+(i+0.5)*m.Lx/nx,z=m.Z1-(j+0.5)*m.Lz/nz;double val=grid.At(x,z);Color c;
     if(double.IsNaN(val))c=Color.FromArgb(240,240,240);else if(pressure&&val<=1e-6)c=((i+j)%6<2)?Color.FromArgb(170,176,184):Color.FromArgb(232,234,237);else c=Ramp((val-vmin)/(vmax-vmin));bmp.SetPixel(i,j,c);}
   g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(bmp,new RectangleF(ox,oy,w,h));}
  g.SmoothingMode=SmoothingMode.AntiAlias;Func<double,double,PointF> P=(x,z)=>new PointF(ox+(float)((x-m.X0)*sc),oy+(float)((m.Z1-z)*sc));
  using(var pen=new Pen(Ink,1f))g.DrawRectangle(pen,ox,oy,w,h);
  foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){var cp=P(c.X,c.Z);float cw=(float)(c.Bx/1000*sc),ch=(float)(c.Bz/1000*sc);using(var cb=new SolidBrush(Color.FromArgb(90,94,102)))g.FillRectangle(cb,cp.X-cw/2,cp.Y-ch/2,cw,ch);
   using(var o=new Pen(Color.White,0.8f))g.DrawRectangle(o,cp.X-cw/2,cp.Y-ch/2,cw,ch);using(var pl=new SolidBrush(Color.FromArgb(215,255,255,255)))g.FillRectangle(pl,cp.X+cw/2+1,cp.Y-ch/2-11,22,10);T(g,c.Name,cp.X+cw/2+1,cp.Y-ch/2-12.5f,30,true,Ink);}
  /* the peak */
  int pk=vals.OrderByDescending(kv=>kv.Value).First().Key;var pp=P(m.Field.X[pk],m.Field.Z[pk]);using(var b=new SolidBrush(Color.Black))g.FillEllipse(b,pp.X-2.5f,pp.Y-2.5f,5,5);
  string pt="max "+F(vals[pk])+(pressure?" kPa":" mm")+" (node "+m.Field.Ids[pk]+")";float tw=150;float tx=pp.X+5>ox+w-tw?pp.X-tw-4:pp.X+5,ty=pp.Y-14<oy?pp.Y+3:pp.Y-14;
  using(var pl=new SolidBrush(Color.FromArgb(225,255,255,255)))g.FillRectangle(pl,tx,ty+1,Measure(g,pt)+4,11);T(g,pt,tx+2,ty-0.5f,tw,true,Ink);
  /* colour scale */
  float bx=ox+w+22,by=oy+4,bh=h-8;for(int k=0;k<Bands;k++){float y0=by+bh*(Bands-1-k)/Bands;using(var b=new SolidBrush(Ramp((k+0.5)/Bands)))g.FillRectangle(b,bx,y0,12,bh/Bands+0.5f);}
  using(var pen=new Pen(Muted,0.5f))g.DrawRectangle(pen,bx,by,12,bh);
  for(int k=0;k<=4;k++){double v=vmin+(vmax-vmin)*k/4;float y=by+bh-bh*k/4;T(g,F(v,vmax-vmin<5?"0.00":"0.#"),bx+15,y-7,50);}
  T(g,pressure?"q (kPa)":"settlement (mm)",bx-4,by-16,90,true,Ink);
  if(pressure&&vals.Values.Any(x=>x<=1e-6)){using(var b=new SolidBrush(Color.FromArgb(200,205,212)))g.FillRectangle(b,bx,by+bh+8,12,8);T(g,"no contact",bx+15,by+bh+5,70,false,Muted);}
  T(g,(pressure?"BASE PRESSURE":"SETTLEMENT")+" - "+lc,r.X+2,r.Y+1,240,true,Ink);
  T(g,"X "+F(m.X0),ox-10,oy+h+3,40,false,Muted);T(g,"X "+F(m.X1),ox+w-20,oy+h+3,40,false,Muted);T(g,"Z "+F(m.Z1),r.X+2,oy-2,32,false,Muted);T(g,"Z "+F(m.Z0),r.X+2,oy+h-12,32,false,Muted);
  g.Restore(st);}
 static float Measure(Graphics g,string s){using(var f=ReportPaperScope.MakeFont(7f,FontStyle.Bold,GraphicsUnit.Point))return g.MeasureString(ReportPaperScope.Shown(s),f).Width;}
 /* the deflected mat in 3D (settlement exaggerated), coloured by settlement, with the columns standing on it */
 internal static void Surface(Graphics g,RectangleF r,SfaMat m,string lc){if(!m.Field.Has(lc)||!(m.Lx>0&&m.Lz>0))return;var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  var vals=Values(m,lc,false);var grid=new Grid(m.Field,vals);double vmax=vals.Values.Max(),vmin=vals.Values.Min();if(vmax-vmin<1e-9)vmax=vmin+1;
  int nu=40,nv=40;var s=new double[nu+1,nv+1];for(int i=0;i<=nu;i++)for(int j=0;j<=nv;j++){double v=grid.At(m.X0+m.Lx*i/nu,m.Z0+m.Lz*j/nv);
   if(double.IsNaN(v))v=grid.At(m.X0+m.Lx*Math.Min(nu-0.5,Math.Max(0.5,i))/nu,m.Z0+m.Lz*Math.Min(nv-0.5,Math.Max(0.5,j))/nv);s[i,j]=double.IsNaN(v)?0:v;}
  const double ca=0.866,sa=0.5;double span=(m.Lx+m.Lz)*ca,depth=(m.Lx+m.Lz)*sa;float k=(float)Math.Min((r.Width-130)/span,(r.Height-60)/(depth*1.25));
  double ex=Math.Max(Math.Abs(vmax),Math.Abs(vmin))>0?depth*0.22/Math.Max(Math.Abs(vmax),Math.Abs(vmin)):0;/* settlement drawn at depth*0.22 for the largest */
  /* plan X to the lower right, Z to the upper right; settlement drawn downward */
  float cx=r.X+30,cy=r.Y+40;
  Func<double,double,double,PointF> P=(u,v,d)=>new PointF(cx+(float)((u+v)*ca*k),cy+(float)((u-v+m.Lz)*sa*k+d*ex*k));
  /* undeformed outline */
  using(var dp=new Pen(Color.FromArgb(150,Muted),0.6f){DashStyle=DashStyle.Dash}){var a=P(0,0,0);var b=P(m.Lx,0,0);var c=P(m.Lx,m.Lz,0);var d=P(0,m.Lz,0);g.DrawPolygon(dp,new[]{a,b,c,d});}
  /* cells far to near: far = small u, large v */
  var cells=new List<Tuple<double,int,int>>();for(int i=0;i<nu;i++)for(int j=0;j<nv;j++)cells.Add(Tuple.Create(m.Lx*(i+0.5)/nu-m.Lz*(j+0.5)/nv,i,j));
  foreach(var c in cells.OrderBy(t=>t.Item1)){int i=c.Item2,j=c.Item3;double u0=m.Lx*i/nu,u1=m.Lx*(i+1)/nu,v0=m.Lz*j/nv,v1=m.Lz*(j+1)/nv;
   var poly=new[]{P(u0,v0,s[i,j]),P(u1,v0,s[i+1,j]),P(u1,v1,s[i+1,j+1]),P(u0,v1,s[i,j+1])};double avg=(s[i,j]+s[i+1,j]+s[i+1,j+1]+s[i,j+1])/4;
   using(var b=new SolidBrush(Ramp((avg-vmin)/(vmax-vmin))))g.FillPolygon(b,poly);using(var pn=new Pen(Color.FromArgb(40,255,255,255),0.3f))g.DrawPolygon(pn,poly);}
  using(var pen=new Pen(Ink,0.8f)){for(int i=0;i<nu;i++){g.DrawLine(pen,P(m.Lx*i/nu,0,s[i,0]),P(m.Lx*(i+1)/nu,0,s[i+1,0]));g.DrawLine(pen,P(m.Lx*i/nu,m.Lz,s[i,nv]),P(m.Lx*(i+1)/nu,m.Lz,s[i+1,nv]));}
   for(int j=0;j<nv;j++){g.DrawLine(pen,P(0,m.Lz*j/nv,s[0,j]),P(0,m.Lz*(j+1)/nv,s[0,j+1]));g.DrawLine(pen,P(m.Lx,m.Lz*j/nv,s[nu,j]),P(m.Lx,m.Lz*(j+1)/nv,s[nu,j+1]));}}
  /* columns standing on the deflected mat */
  foreach(var col in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){double u=col.X-m.X0,v=col.Z-m.Z0;double d=grid.At(col.X,col.Z);if(double.IsNaN(d))d=0;var b0=P(u,v,d);float hgt=(float)(depth*0.16*k),cw=(float)(col.Bx/1000*k*1.4);
   using(var cb=new SolidBrush(Color.FromArgb(160,168,178)))g.FillRectangle(cb,b0.X-cw/2,b0.Y-hgt,cw,hgt);using(var pen=new Pen(Ink,0.6f))g.DrawRectangle(pen,b0.X-cw/2,b0.Y-hgt,cw,hgt);T(g,col.Name,b0.X-12,b0.Y-hgt-13,40,true,Ink);}
  /* peak and scale */
  int pk=vals.OrderByDescending(kv=>kv.Value).First().Key;double pu=m.Field.X[pk]-m.X0,pv=m.Field.Z[pk]-m.Z0;var pp=P(pu,pv,vals[pk]);
  using(var b=new SolidBrush(Color.Black))g.FillEllipse(b,pp.X-2.5f,pp.Y-2.5f,5,5);T(g,"max "+F(vals[pk])+" mm",pp.X+5,pp.Y,90,true,Ink);
  float bx=r.Right-90,by=r.Y+30,bh=Math.Min(130,r.Height-60);for(int q=0;q<Bands;q++){float y0=by+bh*(Bands-1-q)/Bands;using(var b=new SolidBrush(Ramp((q+0.5)/Bands)))g.FillRectangle(b,bx,y0,12,bh/Bands+0.5f);}
  for(int q=0;q<=4;q++){double v=vmin+(vmax-vmin)*q/4;T(g,F(v,"0.00"),bx+15,by+bh-bh*q/4-7,50);}T(g,"settlement (mm)",bx-6,by-16,90,true,Ink);
  T(g,"DEFLECTED MAT - "+lc+" (settlement exaggerated)",r.X+2,r.Y+1,320,true,Ink);T(g,"X",P(m.Lx/2,0,0).X-10,P(m.Lx/2,0,0).Y+8,40,true,Muted);T(g,"Z",P(0,m.Lz/2,0).X-14,P(0,m.Lz/2,0).Y-6,40,true,Muted);
  g.Restore(st);}
}
}
