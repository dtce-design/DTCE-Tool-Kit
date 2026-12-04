using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
// Owner (4 December 2026, "Iredraw din yung section niya with the loads sa purlin"): the purlin section drawn to scale, turned to the
// roof angle under the sheeting, with its x-x / y-y axes and the loads acting on it - D + Lr (gravity), its components wx (normal to the
// roof, about x-x) and wy (along the slope, about y-y), and the wind pressure / suction normal to the roof. Used by the report (Figure 2)
// and the Section card of the Purlin Design sheet.
static class PurlinSectionLoads {
 static readonly Color Ink=Color.FromArgb(40,52,66),Muted=Color.FromArgb(110,120,132),Steel=Color.FromArgb(200,214,230),Sheet=Color.FromArgb(150,160,172),
  Gravity=Color.FromArgb(190,45,45),Normal=Color.FromArgb(39,110,160),Slope=Color.FromArgb(205,120,20),Wind=Color.FromArgb(60,150,110),Suction=Color.FromArgb(130,80,170);
 static string N(double v,string f){return v.ToString(f,CultureInfo.InvariantCulture);}
 /* r may be null (inputs not complete yet): the section and the directions are drawn without values. The arrows carry short tags
    (w, wx, wy, wp, ws); their values are listed in the legend on the right, so no label sits on another. */
 internal static void Draw(Graphics g,RectangleF rc,PurlinDesignInput i,PurlinDesignResult r,float fontSize){
  if(i==null||i.Profile==null||rc.Width<40||rc.Height<40)return;
  List<double[]> plates;try{plates=SteelSectionGeometry.Plates(i.Profile,false);}catch(ArgumentException){return;}
  g.SmoothingMode=SmoothingMode.AntiAlias;double th=Math.Max(0,Math.Min(89,i.Angle))*Math.PI/180;double ct=Math.Cos(th),st=Math.Sin(th);
  double minX=plates.Min(p=>p[0]),maxX=plates.Max(p=>p[0]+p[2]),minY=plates.Min(p=>p[1]),maxY=plates.Max(p=>p[1]+p[3]);double mx=(minX+maxX)/2,my=(minY+maxY)/2;double bw=maxX-minX,bh=maxY-minY;
  float legendW=Math.Max(150,Math.Min(rc.Width*0.42f,300));var draw=new RectangleF(rc.X,rc.Y,rc.Width-legendW-8,rc.Height);var legend=new RectangleF(draw.Right+8,rc.Y+4,legendW,rc.Height-8);
  double turnedW=bw*ct+bh*st,turnedH=bw*st+bh*ct;float s=(float)Math.Min(draw.Width*0.26/turnedW,draw.Height*0.44/turnedH);
  float cx=draw.X+draw.Width*0.5f,cy=draw.Y+draw.Height*0.6f;
  /* local x (along the flanges) runs up the slope, local y (along the web) normal to the roof; screen y points down */
  Func<double,double,PointF> P=(x,y)=>{double u=(x-mx)*s,v=(y-my)*s;return new PointF(cx+(float)(u*ct-v*st),cy-(float)(u*st+v*ct));};
  Func<double,double,PointF> Dir=(u,v)=>new PointF((float)(u*ct-v*st),-(float)(u*st+v*ct));
  Func<PointF,PointF,float,PointF> At=(o,d,k)=>new PointF(o.X+d.X*k,o.Y+d.Y*k);
  bool hasWind=i.WindPressure!=0||i.WindSuction!=0;
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,FontStyle.Bold))using(var ink=new SolidBrush(Ink))using(var muted=new SolidBrush(Muted)){
   var up=Dir(1,0);var nU=Dir(0,1);var into=Dir(0,-1);var down=Dir(-1,0);
   float sheetT=Math.Max(3f,(float)(i.Profile.T*s*1.4));var top=P(mx,maxY);var onSheet=At(top,nU,sheetT);
   float half=Math.Min(draw.Width*0.5f/(float)ct-6,(float)(Math.Max(bw,bh)*s*2.2));var a=At(top,up,-half);var b=At(top,up,half);
   /* roof sheeting on the top flange, the horizontal and the roof angle */
   using(var sp=new Pen(Sheet,sheetT))g.DrawLine(sp,At(a,nU,sheetT/2),At(b,nU,sheetT/2));
   var sheetLabel=At(At(top,up,half*0.6f),nU,-5);g.DrawString("sheeting",f,muted,sheetLabel.X,sheetLabel.Y);
   using(var dash=new Pen(Color.FromArgb(200,205,212),1){DashStyle=DashStyle.Dash})g.DrawLine(dash,a,new PointF(a.X+half*0.9f,a.Y));
   if(th>0.001){float rad=Math.Min(42,half*0.45f);using(var ap=new Pen(Ink,1))g.DrawArc(ap,a.X-rad,a.Y-rad,2*rad,2*rad,-(float)(th*180/Math.PI),(float)(th*180/Math.PI));g.DrawString("θ",fb,ink,a.X+rad+3,a.Y-fontSize*1.7f);}
   /* the section to scale; a thin gauge gets a heavier outline so it stays visible */
   float outline=Math.Max(1.1f,Math.Min(2.4f,2.6f-(float)(i.Profile.T*s)));
   using(var fill=new SolidBrush(Steel))foreach(var p in plates)g.FillPolygon(fill,Corners(P,p));
   using(var pen=new Pen(Ink,outline){LineJoin=LineJoin.Miter})foreach(var p in plates)g.DrawPolygon(pen,Corners(P,p));
   /* axes through the centroid of the plates (a C section's y-y axis sits near the web, not at the middle of the box) */
   double area=plates.Sum(p=>p[2]*p[3]),gx=area>0?plates.Sum(p=>p[2]*p[3]*(p[0]+p[2]/2))/area:mx,gy=area>0?plates.Sum(p=>p[2]*p[3]*(p[1]+p[3]/2))/area:my;
   double ex=Math.Max(bw,bh)*0.75;using(var ax=new Pen(Muted,1){DashStyle=DashStyle.DashDot}){var x1=P(gx+ex,gy);var x0=P(gx-ex,gy);var y0=P(gx,gy-bh*0.72);g.DrawLine(ax,x0,x1);g.DrawLine(ax,y0,P(gx,gy+bh*0.62));
    /* x at the down-slope end: wy runs along the up-slope half */g.DrawString("x",fb,muted,x0.X-fontSize*1.2f,x0.Y-fontSize*0.6f);g.DrawString("y",fb,muted,y0.X+3,y0.Y-fontSize*0.4f);}
   /* loads (owner: "yung w, wx, wy sa centroid mo ilagay"): w, wx and wy act at the centroid, where x-x and y-y cross - w straight down,
      wx normal to the roof (about x-x), wy down the slope (about y-y); the tails start clear of the section, the tags at the tails */
   var c0=P(gx,gy);float L=(float)Math.Max(34,Math.Min(draw.Height*0.26,bh*s*0.85));float reach=(float)(Math.Max(bw,bh)*s*0.6);
   Arrow(g,Gravity,new PointF(c0.X,c0.Y-reach-L),c0,"w",fb,false);
   Arrow(g,Normal,At(c0,into,-(reach+L*0.8f)),c0,"wx",fb,false);
   float wyL=(float)(Math.Max(bw,bh)*s*0.55+Math.Max(30,L*0.7f));Arrow(g,Slope,At(c0,down,-wyL),c0,"wy",fb,false);
   if(hasWind){float wl=L*0.8f;
    if(i.WindPressure!=0){var wq=At(onSheet,up,-half*0.55f);Arrow(g,Wind,At(wq,into,-wl),wq,"wp "+N(Math.Abs(i.WindPressure),"0.##")+" kPa",fb,false);}
    if(i.WindSuction!=0){var sq=At(onSheet,up,half*0.8f);Arrow(g,Suction,sq,At(sq,into,-wl),"ws "+N(Math.Abs(i.WindSuction),"0.##")+" kPa",fb,true);}}
   /* legend */
   float y=legend.Y;Func<string,Font,Brush,float> line=(text,font,brush)=>{var size=g.MeasureString(text,font,(int)legend.Width-16);g.DrawString(text,font,brush,new RectangleF(legend.X+16,y,legend.Width-16,size.Height+2));return size.Height+fontSize*0.35f;};
   Action<Color,string> key=(c,text)=>{using(var kp=new Pen(c,2.4f))g.DrawLine(kp,legend.X,y+fontSize*0.75f,legend.X+11,y+fontSize*0.75f);using(var kb=new SolidBrush(c))y+=line(text,f,kb);};
   string kN=" kN/m";y+=line(i.Profile.Name,fb,ink);y+=line("roof θ = "+N(i.Angle,"0.#")+"°, spacing s = "+N(i.Spacing,"0.##")+" m",f,muted);y+=fontSize*0.4f;
   double w=r==null?double.NaN:Math.Sqrt(Math.Pow(r.Dx+r.Lx,2)+Math.Pow(r.Dy+r.Ly,2));
   /* owner (4 December 2026, "lagyan mo ng kPa sa figure"): each load as the roof area load in kPa and the line load it gives on the purlin */
   string spc=N(i.Spacing,"0.##")+" m",cosT=N(Math.Cos(th),"0.###");double self=i.Profile.KgM*9.81/1000,lr=r==null?i.Live:r.Lr;
   y+=line("Area loads on the roof (kPa) × spacing s = line loads (kN/m):",f,ink);
   key(Gravity,"D = "+N(i.Dead,"0.##")+" kPa × "+spc+" + self-weight "+N(self,"0.###")+" = "+N(i.Dead*i.Spacing+self,"0.###")+kN);
   key(Gravity,"Lr = "+N(lr,"0.##")+" kPa"+(i.LiveFromTable?" (Table 205-3)":"")+" × "+spc+" × cos θ "+cosT+" = "+N(lr*i.Spacing*Math.Cos(th),"0.###")+kN+" (horizontal projection)");
   key(Gravity,"w = D + Lr = "+(r==null?"—":N(w,"0.###")+kN));
   key(Normal,"wx = w cos θ = "+(r==null?"—":N(r.Dx+r.Lx,"0.###")+kN)+" (normal to the roof, about x-x)");
   key(Slope,"wy = w sin θ = "+(r==null?"—":N(r.Dy+r.Ly,"0.###")+kN)+" (along the slope, about y-y)");
   if(i.WindPressure!=0)key(Wind,"wp = "+N(Math.Abs(i.WindPressure),"0.##")+" kPa × "+spc+" = "+N(r==null?Math.Abs(i.WindPressure)*i.Spacing:Math.Abs(r.Wp),"0.###")+kN+" (toward the roof)");
   if(i.WindSuction!=0)key(Suction,"ws = "+N(Math.Abs(i.WindSuction),"0.##")+" kPa × "+spc+" = "+N(r==null?Math.Abs(i.WindSuction)*i.Spacing:Math.Abs(r.Ws),"0.###")+kN+" (uplift, away from the roof)");
   if(r!=null){y+=fontSize*0.4f;y+=line("D: Dx = "+N(r.Dx,"0.###")+", Dy = "+N(r.Dy,"0.###")+kN,f,muted);y+=line("Lr: Lx = "+N(r.Lx,"0.###")+", Ly = "+N(r.Ly,"0.###")+kN,f,muted);}}}
 static PointF[] Corners(Func<double,double,PointF> P,double[] p){return new[]{P(p[0],p[1]),P(p[0]+p[2],p[1]),P(p[0]+p[2],p[1]+p[3]),P(p[0],p[1]+p[3])};}
 /* arrow from a to b (head at b) with its short tag beside the tail (or the head) */
 static void Arrow(Graphics g,Color c,PointF a,PointF b,string tag,Font f,bool tagAtHead){using(var p=new Pen(c,2.2f){CustomEndCap=new AdjustableArrowCap(4.5f,5.5f)})g.DrawLine(p,a,b);
  var at=tagAtHead?b:a;float dx=b.X-a.X,dy=b.Y-a.Y,len=(float)Math.Max(1,Math.Sqrt(dx*dx+dy*dy));/* beside the line, on its right-hand side */
  var size=g.MeasureString(tag,f);float px=at.X-dy/len*(size.Width*0.5f+5)-size.Width/2,py=at.Y+dx/len*(size.Height*0.5f+3)-size.Height/2;if(!tagAtHead){px-=dx/len*size.Height*0.6f;py-=dy/len*size.Height*0.6f;}
  var clip=g.VisibleClipBounds;px=Math.Max(clip.Left+2,Math.Min(px,clip.Right-size.Width-2));py=Math.Max(clip.Top+2,py);
  using(var br=new SolidBrush(c))g.DrawString(tag,f,br,px,py);}
}
/* the Section card of the Purlin Design sheet: the section with its loads, redrawn whenever the profile or an input changes */
sealed class PurlinLoadsCanvas:System.Windows.Forms.Control {readonly Func<PurlinDesignInput> input;
 internal PurlinLoadsCanvas(Func<PurlinDesignInput> input,params System.Windows.Forms.Control[] watch){this.input=input;SetStyle(System.Windows.Forms.ControlStyles.OptimizedDoubleBuffer|System.Windows.Forms.ControlStyles.AllPaintingInWmPaint|System.Windows.Forms.ControlStyles.UserPaint|System.Windows.Forms.ControlStyles.ResizeRedraw,true);BackColor=Color.White;
  foreach(var c in watch){c.TextChanged+=(s,e)=>Invalidate();var combo=c as System.Windows.Forms.ComboBox;if(combo!=null)combo.SelectedIndexChanged+=(s,e)=>Invalidate();var check=c as System.Windows.Forms.CheckBox;if(check!=null)check.CheckedChanged+=(s,e)=>Invalidate();}}
 internal SteelProfile CurrentProfile{get{var i=Current();return i==null?null:i.Profile;}}
 PurlinDesignInput Current(){try{return input();}catch(Exception){return null;}}
 protected override void OnPaint(System.Windows.Forms.PaintEventArgs e){var g=e.Graphics;g.Clear(Color.White);var i=Current();
  if(i==null||i.Profile==null){using(var f=new Font("Segoe UI",9f))using(var b=new SolidBrush(Color.FromArgb(110,120,132)))g.DrawString("Choose a purlin profile and complete the inputs to show the section with its loads.",f,b,new RectangleF(8,8,Math.Max(10,Width-16),Math.Max(10,Height-16)));return;}
  PurlinDesignResult r=null;try{r=PurlinDesigner.Calculate(i);}catch(Exception){r=null;}
  using(new ReportPaperScope())PurlinSectionLoads.Draw(g,new RectangleF(0,0,Width,Height),i,r,8.5f);}}
}
