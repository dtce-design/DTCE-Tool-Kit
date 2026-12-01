using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Section across the truss and the anchor bolt detail (owner, 19 November 2026: "Imodel mo din naman yung itsura ng angle bar",
   "yung dimension itsura ng anchor bolt with the embedment depth everything"). Both are drawn at a standard scale for the screen
   or for paper and carry their dimensions. */
static class TrussSupportDetail {
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 static string F(double v){return v.ToString("0",Inv);}
 static int Ratio(double fit,double unitsPerMm){foreach(int n in new[]{1,2,5,10,15,20,25,30,40,50,75,100})if(unitsPerMm/n<=fit)return n;return 200;}
 sealed class Ctx {public Graphics G;public Font Font,Bold;public float K,Ox,Oy,Lh;public RectangleF Area;public PointF P(double x,double y){return new PointF(Ox+(float)(x*K),Oy-(float)(y*K));}}
 /* labels kept off the geometry (owner, 1 December 2026: texts with lines running through them, as in the staircase): every label sits on a light
    box so hatching or a line under it never crosses the text, stays inside its drawing area and wraps to maxWidth; y is the vertical centre */
 static SizeF Measure(Ctx c,string text,float maxWidth){var sz=c.G.MeasureString(text,c.Font);return maxWidth>0&&sz.Width>maxWidth?c.G.MeasureString(text,c.Font,(int)Math.Max(20,maxWidth)):sz;}
 static RectangleF Label(Ctx c,string text,float x,float y,StringAlignment align,Brush brush=null,float maxWidth=0){var sz=Measure(c,text,maxWidth);float left=align==StringAlignment.Far?x-sz.Width:align==StringAlignment.Near?x:x-sz.Width/2;left=Math.Max(c.Area.Left+2,Math.Min(left,c.Area.Right-2-sz.Width));var r=new RectangleF(left,y-sz.Height/2,sz.Width,sz.Height);
  using(var bg=new SolidBrush(Color.FromArgb(235,255,255,255)))c.G.FillRectangle(bg,r.X,r.Y+1,r.Width,r.Height-2);if(brush!=null)c.G.DrawString(text,c.Font,brush,new RectangleF(r.X,r.Y,r.Width+1,r.Height+1));else using(var ink=new SolidBrush(PowTheme.Ink))c.G.DrawString(text,c.Font,ink,new RectangleF(r.X,r.Y,r.Width+1,r.Height+1));return r;}
 /* dimension lines with ticks (the caller places the texts beside them) */
 static void LineH(Ctx c,double x0,double x1,float y){float a=c.P(x0,0).X,b=c.P(x1,0).X;using(var p=new Pen(PowTheme.Muted,.8f)){c.G.DrawLine(p,a,y,b,y);c.G.DrawLine(p,a,y-3,a,y+3);c.G.DrawLine(p,b,y-3,b,y+3);}}
 static void LineV(Ctx c,float x,params double[] ys){using(var p=new Pen(PowTheme.Muted,.8f)){c.G.DrawLine(p,x,c.P(0,ys.Max()).Y,x,c.P(0,ys.Min()).Y);foreach(double y in ys){float v=c.P(0,y).Y;c.G.DrawLine(p,x-3,v,x+3,v);}}}
 /* horizontal dimension with its text centred above (off < 0) or below (off > 0) the line, clear of the ticks */
 static void DimH(Ctx c,double x0,double x1,double y,string text,float off){float ly=c.P(0,y).Y+off;LineH(c,x0,x1,ly);Label(c,text,(c.P(x0,0).X+c.P(x1,0).X)/2,off<0?ly-4-c.Lh/2:ly+4+c.Lh/2,StringAlignment.Center);}
 static void Box(Ctx c,double x0,double y0,double x1,double y1,Brush fill,Pen edge){var a=c.P(Math.Min(x0,x1),Math.Max(y0,y1));float w=(float)(Math.Abs(x1-x0)*c.K),h=(float)(Math.Abs(y1-y0)*c.K);if(fill!=null)c.G.FillRectangle(fill,a.X,a.Y,Math.Max(.6f,w),Math.Max(.6f,h));if(edge!=null)c.G.DrawRectangle(edge,a.X,a.Y,Math.Max(.6f,w),Math.Max(.6f,h));}
 /* unitsPerPaperMm: drawing units (pixels or points) per millimetre of the screen or paper */
 public static void Draw(Graphics g,RectangleF area,TrussSupportInput i,double gussetH,double unitsPerPaperMm,float fontPt,string scaleNote){
  using(var font=ReportPaperScope.MakeFont(fontPt,FontStyle.Regular,GraphicsUnit.Point))using(var bold=ReportPaperScope.MakeFont(fontPt+1,FontStyle.Bold,GraphicsUnit.Point)){
   var left=new RectangleF(area.Left,area.Top,area.Width*.56f,area.Height);var right=new RectangleF(area.Left+area.Width*.56f,area.Top,area.Width*.44f,area.Height);
   using(var line=new Pen(PowTheme.Line))g.DrawLine(line,right.Left,area.Top+6,right.Left,area.Bottom-6);
   Section(g,left,i,gussetH,unitsPerPaperMm,font,bold,scaleNote);Bolt(g,right,i,unitsPerPaperMm,font,bold,scaleNote);}}
 static void Section(Graphics g,RectangleF area,TrussSupportInput i,double gussetH,double upm,Font font,Font bold,string note){
  double grout=i.GroutPad?25:0,t=i.PlateT,top=grout+t;double chordH=i.ChordOnPlate&&i.Chord!=null?i.Chord.H:0;double above=top+Math.Max(chordH,0)+Math.Min(gussetH,Math.Max(80,chordH+60));if(chordH<=0)above=Math.Max(above,top+Math.Min(gussetH,160)+10);/* a gusset on the plate reaches 160 mm */double below=i.Hef+140;
  /* room above the gusset for the anchor gauge and plate width dimensions */float lh=g.MeasureString("Ag",font).Height,extra=2*lh+22;
  double wid=Math.Max(i.SupportB,i.PlateB)+360,hei=above+below+110;double fit=Math.Min((area.Width-20)/wid,(area.Height-50-extra)/hei);int n=Ratio(fit,upm);float k=(float)(upm/n);
  var c=new Ctx{G=g,Font=font,Bold=bold,K=k,Lh=lh,Area=area,Ox=area.Left+area.Width*.45f,Oy=area.Top+44+extra+(float)(above*k)+10};
  using(var ink=new SolidBrush(PowTheme.Ink)){g.DrawString("SECTION A-A",bold,ink,area.Left+6,area.Top+4);using(var m=new SolidBrush(PowTheme.Muted))g.DrawString("across the truss, at the anchors - scale 1:"+n+" "+note,font,m,area.Left+6,area.Top+18);}
  /* concrete with a break line */
  using(var conc=new HatchBrush(HatchStyle.Percent10,Color.Gray,Color.FromArgb(242,242,238)))using(var edge=new Pen(PowTheme.Muted,.8f)){Box(c,-i.SupportB/2,0,i.SupportB/2,-below+20,conc,null);var a=c.P(-i.SupportB/2,0);var b=c.P(i.SupportB/2,0);g.DrawLine(edge,a,b);g.DrawLine(edge,a,c.P(-i.SupportB/2,-below+20));g.DrawLine(edge,b,c.P(i.SupportB/2,-below+20));var z0=c.P(-i.SupportB/2,-below+20);var z1=c.P(i.SupportB/2,-below+20);float mid=(z0.X+z1.X)/2;g.DrawLines(edge,new[]{z0,new PointF(mid-6,z0.Y),new PointF(mid-2,z0.Y-6),new PointF(mid+2,z0.Y+6),new PointF(mid+6,z0.Y),z1});}
  using(var steel=new SolidBrush(Color.FromArgb(120,140,170)))using(var dark=new SolidBrush(Color.FromArgb(70,85,110)))using(var edge=new Pen(PowTheme.Ink,.8f)){
   if(grout>0)using(var gr=new HatchBrush(HatchStyle.DottedGrid,Color.Gray,Color.FromArgb(225,225,220)))Box(c,-i.PlateB/2-15,0,i.PlateB/2+15,grout,gr,edge);
   Box(c,-i.PlateB/2,grout,i.PlateB/2,top,steel,edge);
   /* chord angles: horizontal legs on the plate, vertical legs up, back to back on the gusset */
   double gTop,heelR=0,B=0,H=0,tl=0,w=i.ChordWeld;bool chord=i.ChordOnPlate&&i.Chord!=null;
   if(chord){B=i.Chord.B;H=i.Chord.H;tl=i.Chord.T;heelR=i.ChordAngles==2?i.GussetT/2:0;foreach(int side in i.ChordAngles==2?new[]{-1,1}:new[]{1}){double heel=i.ChordAngles==2?side*i.GussetT/2:0;double toe=heel+side*B;var pts=new[]{c.P(heel,top),c.P(toe,top),c.P(toe,top+tl),c.P(heel+side*tl,top+tl),c.P(heel+side*tl,top+H),c.P(heel,top+H)};g.FillPolygon(dark,pts);g.DrawPolygon(edge,pts);
     var tri=new[]{c.P(toe,top),c.P(toe+side*w,top),c.P(toe,top+w)};using(var weld=new SolidBrush(Color.FromArgb(200,60,60)))g.FillPolygon(weld,tri);}
    gTop=top+Math.Min(gussetH,H+60);Box(c,-i.GussetT/2,top,i.GussetT/2,gTop,steel,edge);}
   else{gTop=top+Math.Min(gussetH,160);Box(c,-i.GussetT/2,top,i.GussetT/2,gTop,steel,edge);}
   /* anchors */
   double d=i.BoltDia,nut=AnchorBolts.NutFlats(d),wash=Math.Max(3,.15*d);foreach(int side in new[]{-1,1}){double x=side*i.BoltS2/2;var shank=new[]{c.P(x-d/2,top+wash+d+6),c.P(x+d/2,top+wash+d+6),c.P(x+d/2,-i.Hef),c.P(x-d/2,-i.Hef)};using(var bolt=new SolidBrush(Color.FromArgb(55,55,60)))g.FillPolygon(bolt,shank);
    if(i.Headed)Box(c,x-nut/2,-i.Hef-d,x+nut/2,-i.Hef,Brushes.DimGray,edge);else{double hx=x-side*i.HookEh;Box(c,Math.Min(x+side*d/2,hx),-i.Hef-d,Math.Max(x+side*d/2,hx),-i.Hef,Brushes.DimGray,null);}
    Box(c,x-1.1*nut/2*1.4,top,x+1.1*nut/2*1.4,top+wash,Brushes.Silver,edge);Box(c,x-nut/2,top+wash,x+nut/2,top+wash+d,Brushes.Gray,edge);}
   /* dimensions and labels kept off the drawing: anchor gauge and plate width stacked above the gusset, chord footprint left of it, chord and
      weld labels in a column right of the support with leaders, plate / grout / hef as one chain left of the support */
   double outerX=Math.Max(i.SupportB/2,i.PlateB/2+(grout>0?15:0));float xr=c.P(outerX,0).X+10,xl=c.P(-outerX,0).X-10,x0=c.P(0,0).X;float yFoot=c.P(0,top+H).Y-10;
   float yG=Math.Min(c.P(0,gTop).Y-8,chord?yFoot-lh-8:float.MaxValue);LineH(c,-i.BoltS2/2,i.BoltS2/2,yG);Label(c,"anchor gauge "+F(i.BoltS2),x0,yG-4-lh/2,StringAlignment.Center);
   float yP=yG-lh-10;LineH(c,-i.PlateB/2,i.PlateB/2,yP);Label(c,"plate "+F(i.PlateB),x0,yP-4-lh/2,StringAlignment.Center);
   if(chord){LineH(c,-i.Footprint/2,i.Footprint/2,yFoot);Label(c,F(i.Footprint),c.P(-i.Footprint/2,0).X-5,yFoot,StringAlignment.Far);
    string chordText=(i.ChordAngles==2?"2":"1")+i.Chord.Name.Split(' ')[0]+" bottom chord",weldText=F(w)+" mm fillet weld (typ.)";float avail=area.Right-xr-4;float hc=Measure(c,chordText,avail).Height,hw=Measure(c,weldText,avail).Height;
    var pc=c.P(heelR+tl,top+H);var pw=c.P(heelR+B+w*.5,top+w*.5);float shankY=c.P(0,top+wash+d+6).Y-3;float rowC=pc.Y-lh*.6f,rowW=rowC+(hc+hw)/2+lh*.25f;if(rowW>shankY){rowC-=rowW-shankY;rowW=shankY;}
    using(var lead=new Pen(PowTheme.Muted,.6f)){g.DrawLine(lead,pc,new PointF(xr-2,rowC));g.DrawLine(lead,pw.X,pw.Y,pw.X,rowW);g.DrawLine(lead,pw.X,rowW,xr-2,rowW);}
    Label(c,chordText,xr,rowC,StringAlignment.Near,null,avail);Label(c,weldText,xr,rowW,StringAlignment.Near,null,avail);}
   LineV(c,xl,grout>0?new[]{top,grout,0,-i.Hef}:new[]{top,0,-i.Hef});Label(c,"hef "+F(i.Hef),xl-5,c.P(0,-i.Hef/2).Y,StringAlignment.Far);
   if(grout>0){Label(c,"tp "+F(t),xl-5,c.P(0,top).Y-lh/2-1,StringAlignment.Far);Label(c,"grout "+F(grout),xl-5,Math.Max(c.P(0,grout/2).Y,c.P(0,top).Y+lh/2+1),StringAlignment.Far);}
   else Label(c,"tp "+F(t),xl-5,c.P(0,t/2).Y,StringAlignment.Far);
   /* below the break mark of the support */
   using(var mut=new SolidBrush(PowTheme.Muted)){var p=c.P(-i.SupportB/2,-below+20);Label(c,"RC support "+F(i.SupportB)+" mm wide, fc' "+i.Fc.ToString("0.#",Inv)+" MPa",p.X,p.Y+10+lh/2,StringAlignment.Near,mut);}}}
 static void Bolt(Graphics g,RectangleF area,TrussSupportInput i,double upm,Font font,Font bold,string note){
  double d=i.BoltDia,grout=i.GroutPad?25:0,t=i.PlateT,wash=Math.Max(3,.15*d),nut=AnchorBolts.NutFlats(d),proj=AnchorBolts.Projection(d,t,i.GroutPad);double total=proj+i.Hef+d,hook=i.Headed?0:i.HookEh;double thread=i.ThreadLength>0?i.ThreadLength:AnchorBolts.ThreadNeeded(d,t);
  float lh=g.MeasureString("Ag",font).Height;
  double wid=Math.Max(hook,nut*2)+420,hei=total+150;double fit=Math.Min((area.Width-20)/wid,(area.Height-60-lh)/hei);int n=Ratio(fit,upm);float k=(float)(upm/n);
  var c=new Ctx{G=g,Font=font,Bold=bold,K=k,Lh=lh,Area=area,Ox=area.Left+area.Width*.52f,Oy=area.Top+44+lh+(float)(proj*k)+6};
  using(var ink=new SolidBrush(PowTheme.Ink)){g.DrawString("ANCHOR BOLT DETAIL",bold,ink,area.Left+8,area.Top+4);using(var m=new SolidBrush(PowTheme.Muted))g.DrawString("scale 1:"+n+" "+note,font,m,area.Left+8,area.Top+18);}
  using(var edge=new Pen(PowTheme.Ink,.8f))using(var steel=new SolidBrush(Color.FromArgb(120,140,170))){
   using(var conc=new HatchBrush(HatchStyle.Percent10,Color.Gray,Color.FromArgb(242,242,238)))Box(c,-90,0,90+hook,-(i.Hef+d+50),conc,null);using(var pen=new Pen(PowTheme.Muted,.8f))g.DrawLine(pen,c.P(-90,0),c.P(90+hook,0));
   if(grout>0)using(var gr=new HatchBrush(HatchStyle.DottedGrid,Color.Gray,Color.FromArgb(225,225,220)))Box(c,-80,0,80,grout,gr,edge);Box(c,-70,grout,70,grout+t,steel,edge);
   /* bolt: threaded top (hatched), shank, hook */
   using(var bolt=new SolidBrush(Color.FromArgb(55,55,60)))Box(c,-d/2,proj,d/2,-i.Hef,bolt,null);using(var thr=new HatchBrush(HatchStyle.DarkDownwardDiagonal,Color.White,Color.FromArgb(55,55,60)))Box(c,-d/2,proj,d/2,proj-thread,thr,edge);
   if(i.Headed)Box(c,-nut/2,-i.Hef-d,nut/2,-i.Hef,Brushes.DimGray,edge);else using(var bolt=new SolidBrush(Color.FromArgb(55,55,60)))Box(c,-d/2,-i.Hef-d,hook,-i.Hef,bolt,edge);
   Box(c,-1.4*nut/2,grout+t,1.4*nut/2,grout+t+wash,Brushes.Silver,edge);Box(c,-nut/2,grout+t+wash,nut/2,grout+t+wash+d,Brushes.Gray,edge);}
  /* dimensions beside the drawing (owner, 1 December 2026): projection and hef left, thread above the bolt end, B right of the concrete
     (left when it does not fit), hook below its bar - every text clear of the plate, grout and dimension lines */
  float xl=c.P(-90,0).X-4;LineV(c,xl,proj,0,-i.Hef);var rp=Label(c,"projection "+F(proj),xl-5,c.P(0,proj/2).Y,StringAlignment.Far);var rh=Label(c,"hef "+F(i.Hef),xl-5,c.P(0,-i.Hef/2).Y,StringAlignment.Far);
  float xt=c.P(grout>0?80:70,0).X+6;LineV(c,xt,proj,proj-thread);var rt=Label(c,"thread "+F(thread),xt,c.P(0,proj).Y-4-lh/2,StringAlignment.Center);
  string bt="B "+F(total);float bw=g.MeasureString(bt,font).Width;float xb=Math.Max(c.P(90+hook,0).X+10,rt.Right+6);bool rightB=xb+5+bw<=area.Right-2;if(!rightB)xb=Math.Min(rp.Left,rh.Left)-8;
  LineV(c,xb,proj,-i.Hef-d);Label(c,bt,rightB?xb+5:xb-5,c.P(0,(proj-i.Hef-d)/2).Y,rightB?StringAlignment.Near:StringAlignment.Far);
  if(!i.Headed)DimH(c,-d/2,hook,-i.Hef-d,"hook eh = "+F(hook),24);
  using(var ink=new SolidBrush(PowTheme.Ink)){string spec=(i.BoltName!=""?i.BoltName:AnchorBolts.Short(d)+" anchor")+(i.Headed?", headed":", L-bolt")+"\r\nØ "+d.ToString("0.0",Inv)+" mm, Ase "+AnchorBolts.StressArea(d).ToString("0.0",Inv)+" mm²\r\nwasher + heavy hex nut, plate "+F(t)+(grout>0?", grout "+F(grout):"")+" mm";g.DrawString(spec,font,ink,new RectangleF(area.Left+8,area.Bottom-44,area.Width-16,44));}}
}
class TrussSupportDetailView:Control {
 TrussSupportInput input;double gussetH=250;
 public TrussSupportDetailView(){DoubleBuffered=true;ResizeRedraw=true;Width=1000;Height=460;Tag="FullWidth";BackColor=Color.White;}
 public void Show(TrussSupportInput i,double h){input=i;gussetH=h;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){/* drawings stay paper-white with dark ink in dark mode (owner, 21 November 2026: "pangit ng dark mode") */if(DesktopAppearance.Palette.Dark)e.Graphics.Clear(Color.White);using(new ReportPaperScope())PaintPaper(e);}
 void PaintPaper(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;if(input==null){using(var b=new SolidBrush(PowTheme.Muted))e.Graphics.DrawString("Enter the plate, anchor and chord sizes to see the section and the anchor bolt detail.",Font,b,12,12);return;}
  try{TrussSupportDetail.Draw(e.Graphics,new RectangleF(0,0,Width,Height),input,gussetH,e.Graphics.DpiX/25.4,8.5f,"(on screen)");}catch(Exception ex){using(var b=new SolidBrush(Color.Firebrick))e.Graphics.DrawString(ex.Message,Font,b,12,12);}}
}
}
