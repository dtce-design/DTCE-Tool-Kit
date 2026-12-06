using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* interactive views of the staircase design sheet: mouse wheel zooms, dragging pans (rotates in 3D), double-click fits */
abstract class StairZoomView:Control {
 internal StairInput Input;internal StairResult Result;protected float Zoom=1;protected PointF Pan;Point last;bool drag;
 protected StairZoomView(){DoubleBuffered=true;BackColor=Color.White;Dock=DockStyle.Fill;ResizeRedraw=true;Font=ReportPaperScope.MakeFont(8.5f);}
 protected override void OnMouseWheel(MouseEventArgs e){float k=e.Delta>0?1.15f:1/1.15f;Pan=new PointF(e.X-(e.X-Pan.X)*k,e.Y-(e.Y-Pan.Y)*k);Zoom*=k;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){Focus();drag=true;last=e.Location;}
 protected override void OnMouseUp(MouseEventArgs e){drag=false;}
 protected override void OnMouseMove(MouseEventArgs e){if(!drag)return;Dragged(e.X-last.X,e.Y-last.Y,e.Button);last=e.Location;Invalidate();}
 protected virtual void Dragged(int dx,int dy,MouseButtons b){Pan=new PointF(Pan.X+dx,Pan.Y+dy);}
 protected override void OnDoubleClick(EventArgs e){Zoom=1;Pan=PointF.Empty;Reset();Invalidate();}
 protected virtual void Reset(){}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.White);if(Input==null){g.DrawString("Enter the stair inputs.",Font,Brushes.Gray,12,12);return;}
  try{var st=g.Save();g.TranslateTransform(Pan.X,Pan.Y);g.ScaleTransform(Zoom,Zoom);Draw(g,new RectangleF(0,0,Width,Height));g.Restore(st);}catch(Exception ex){g.DrawString(ex.Message,Font,Brushes.Firebrick,12,12);}
  using(var f=ReportPaperScope.MakeFont(8f))g.DrawString(Hint,f,Brushes.Gray,8,Height-18);}
 protected virtual string Hint{get{return "Wheel: zoom   Drag: pan   Double-click: fit";}}
 protected abstract void Draw(Graphics g,RectangleF r);
 /* for the report: the view at its fitted scale */
 internal void RenderTo(Graphics g,RectangleF r){float z=Zoom;var p=Pan;Zoom=1;Pan=PointF.Empty;g.SmoothingMode=SmoothingMode.AntiAlias;try{Draw(g,r);}finally{Zoom=z;Pan=p;}}
 internal static readonly Color Ink=Color.FromArgb(35,40,48),Concrete=Color.FromArgb(232,232,228),Steel=Color.FromArgb(190,40,40),Dim=Color.FromArgb(90,100,115);
 /* a label on a light box, so no line of the drawing runs through it (owner, 1 December 2026: the beam notes were crossed by the floor line) */
 protected static void Boxed(Graphics g,string t,float x,float y,float size,StringAlignment al){using(var f=ReportPaperScope.MakeFont(size,FontStyle.Regular)){var sz=g.MeasureString(t,f);float left=al==StringAlignment.Far?x-sz.Width:al==StringAlignment.Near?x:x-sz.Width/2;
   using(var bg=new SolidBrush(Color.FromArgb(235,255,255,255)))g.FillRectangle(bg,left,y-sz.Height/2,sz.Width,sz.Height);}Text(g,t,x,y,size,false,null,al);}
 /* the same labels on the recording graphics (CadExport): recorded as AutoCAD text, drawn as before */
 protected static void Boxed(CadG g,string t,float x,float y,float size,StringAlignment al){g.AddText(t,ReportPaperScope.Ratio*size,Color.Black,x,y,al);Boxed(g.G,t,x,y,size,al);}
 protected static void Text(CadG g,string t,float x,float y,float size=8.5f,bool bold=false,Brush b=null,StringAlignment al=StringAlignment.Center){var sb=b as SolidBrush;g.AddText(t,ReportPaperScope.Ratio*size,sb!=null?sb.Color:Color.Black,x,y,al);Text(g.G,t,x,y,size,bold,b,al);}
 protected static void Text(Graphics g,string t,float x,float y,float size=8.5f,bool bold=false,Brush b=null,StringAlignment al=StringAlignment.Center){using(var f=ReportPaperScope.MakeFont(size,bold?FontStyle.Bold:FontStyle.Regular))using(var fmt=new StringFormat{Alignment=al,LineAlignment=StringAlignment.Center})g.DrawString(t,f,b??Brushes.Black,x,y,fmt);}
}
/* the longitudinal section of a flight (waist / slabless types) or the cross-section of a step (the others), with the bars */
class StairSectionView:StairZoomView {
 static double c0(StairInput i){return i.Cover+i.MainDia/2;}
 internal int Member;
 internal CadRecorder Rec;/* set while the section is recorded for AutoCAD / DXF */
 /* the section of the chosen flight drawn once more while recording; millimetres, lowest-left corner at 0,0. Only the longitudinal section
    (waist-slab types) is exported; the cross-sections of the other types return nothing */
 internal List<CadEntity> Cad(){var i=Input;if(i==null||i.Cantilever||i.Transverse||i.Stringer||i.Spiral)return new List<CadEntity>();var rec=new CadRecorder();Rec=rec;
  try{using(var bmp=new Bitmap(1400,900))using(var g=Graphics.FromImage(bmp))RenderTo(g,new RectangleF(0,0,1400,900));}finally{Rec=null;}return rec.Drawing();}
 protected override void Draw(Graphics gs,RectangleF r){var g=new CadG(gs,Rec);var i=Input;if(i.Cantilever||i.Transverse||i.Stringer||i.Spiral){Across(gs,r);return;}
  int n=Member==1?i.N2:Member==2?i.N3:i.N1;if(i.Flights==1)n=i.N1;double R=i.Riser,T=i.Tread,t=i.Waist,tl=i.LandingT;double before=Member==0?i.BottomLanding:(i.Flights==3&&Member==2?i.W(2):i.Flights==3?i.W(1)*.5:i.Landing.StartsWith("Landing spans")?i.MidLanding:0);
  double after=Member==0&&i.Flights>1?(i.Flights==3?i.W(2):i.Landing.StartsWith("Landing spans")?i.MidLanding:0):Member==1&&i.Flights==3?i.W(3)*.5:i.TopLanding;if(i.Flights==1)after=i.TopLanding;
  double going=(n-1)*T,L=before+going+after,H=n*R;bool fitBeams=!i.Slabless;double supW=i.OnBeams?i.BeamB:i.WallT;double padL=fitBeams?(before<=0?supW+Math.Max(650,Staircase.DevLength(i)+150):0):0,padR=fitBeams?(after<=0?supW+Math.Max(350,Staircase.DevLength(i)+150):0):0,padZ=fitBeams?(i.OnBeams?i.BeamH:650):0;
  /* a ground end below the first flight: the band or the stem wall and its footing in view, with room for their notes */
  {char k0=Member==0&&i.EndsChosen&&!i.Slabless&&before<=0?i.End(false):' ';var g0=Result!=null?Result.Ground:null;if(k0=='F'){padZ=Math.Max(padZ,(g0!=null&&g0.Depth>0?g0.Depth:i.FootDepth)+700);padL=Math.Max(padL,(g0!=null?g0.B/2:400)+850);}else if(k0=='L'){padZ=Math.Max(padZ,750);padL=Math.Max(padL,900);}else if(k0=='G'){double hh0=g0!=null?g0.H:300,b0=g0!=null&&g0.B>0?g0.B:600;padZ=Math.Max(padZ,hh0+650);padL=Math.Max(padL,b0/6+hh0+900);}}
  float s=(float)Math.Min((r.Width-140)/Math.Max(L+600+padL+padR,1),(r.Height-175)/Math.Max(H+t+300+padZ,1));float ox=70+(float)(padL*s),oy=r.Height-125-(float)(padZ*s)+(float)(300*s);if(Rec!=null)Rec.Scale=s;
  /* a flight that goes back the other way on plan (dog-legged flight 2, open-well flight 3) is drawn mirrored, as seen from the same side
     as flight 1 (owner, 24 November 2026: "hindi ba dapat yung flight 2 naka mirror?") */bool mirror=(i.Flights==2&&Member==1)||(i.Flights==3&&Member==2);
  float mirrorSum=2*ox+(float)((600-padL+L+padR)*s);/* left + right edge of the drawing: mirrored about its own centre */
  Func<double,double,PointF> P=(px,pz)=>{float sx=ox+(float)((px+300)*s);return new PointF(mirror?mirrorSum-sx:sx,oy-(float)((pz+300)*s));};
  /* top bars: L/4 from the supports and past the kinks by default, as Philippine practice (owner, 24 November 2026: "if ano ang practce sa
     ph"), or full length when chosen */bool topFull=i.TopFull&&!i.Slabless;
  double k=Math.Sqrt(R*R+T*T)/T,ts=i.Slabless?0:t*k;Func<double,double> ext0=gg=>gg*0.25+300;var outline=new List<PointF>();/* top profile */outline.Add(P(0,0));outline.Add(P(before,0));double x=before;for(int j=0;j<n-1;j++){outline.Add(P(x,(j+1)*R));x+=T;outline.Add(P(x,(j+1)*R));}outline.Add(P(x,H));outline.Add(P(L,H));
  /* soffit: the waist runs straight at the slope until it meets the underside of each landing (owner, 23 November 2026: "di pa maayos
     yung section ng stairs rebar") - no wedge under the landing */
  Func<double,double> slope=xx=>(xx-before)*R/T-ts;Func<double,double> bot=xx=>{double z=slope(xx);if(before>0&&z<-tl)z=-tl;if(after>0&&z>H-tl)z=H-tl;return z;};
  double xTop=before+(H-tl+ts)*T/R,xBot=before+(ts-tl)*T/R;
  var soff=new List<PointF>();if(i.Slabless){/* the underside of the folded plate: every tread and riser plate t thick */if(after>0){soff.Add(P(L,H-tl));soff.Add(P(before+going+t,H-tl));}else soff.Add(P(L+t,H));
   for(int j=n-1;j>=0;j--){double xj=before+j*T;if(j<n-1)soff.Add(P(xj+T+t,(j+1)*R-t));soff.Add(P(xj+t,(j+1)*R-t));soff.Add(P(xj+t,Math.Max(j*R-t,before>0||j>0?j*R-t:-tl)));}
   soff.Add(P(before+t,-tl));soff.Add(P(0,-tl));}
  else{foreach(var xx in new[]{L,xTop,xBot,0.0}.Where(v=>v>=0&&v<=L).Distinct().OrderByDescending(v=>v))soff.Add(P(xx,bot(xx)));}
  /* support beams where they are (owner, 23 November 2026: "pwede mag assign ng beam as support tapos sa location niya sa landing"):
     a landing beam at its distance from the flight, a floor beam (with the floor slab) where the flight has no landing */
  double xs0=before>0?before-i.LandingSpan(before):0,xe0=after>0?before+going+i.LandingSpan(after):L;bool beams=i.OnBeams&&!i.Slabless;
  var poly=outline.Concat(soff).ToArray();using(var b=new SolidBrush(Concrete))g.FillPolygon(b,poly);using(var p=new Pen(Ink,1.4f/Zoom))g.DrawPolygon(p,poly);
  /* the supports (owner, 24 November 2026: "paki ayos din yung beam, tapos if wall yung supports"): each entry is x0, x1, the top of the
     support (z), 1 for a floor support beyond a flight end, and 1 where the slab ends on it (bars anchored, not continuous). A beam is cast
     with the slab (its top is the slab top, the slab bars pass inside its stirrup); a wall carries the slab on its top, below the slab. */
  bool walls=!i.OnBeams&&!i.Slabless;double ldhB=Staircase.HookLength(i);
  bool endBefore=before>0&&!(i.LandingBeamAt>0&&i.LandingBeamAt<before),endAfter=after>0&&!(i.LandingBeamAt>0&&i.LandingBeamAt<after);
  /* the support of each end (owner, 2 December 2026): the bottom of flight 1 and the top of the last flight on the chosen support, the ends at the
     landings on the Supports choice. B beam, S floor slab continuous over its beam, W wall, G grade beam / footing on the ground */
  bool lastFlight=i.Flights==1||Member==i.Flights-1;char kDef=beams?'B':'W',kS=Member==0&&i.EndsChosen?i.End(false):kDef,kE=lastFlight&&i.EndsChosen?i.End(true):kDef;
  var gd=Result!=null?Result.Ground:null;var sbm=Result!=null?Result.SupBeam:null;Func<char,double> wOf=kd=>kd=='W'?i.WallT:kd=='G'?(gd!=null&&gd.B>0?gd.B:600):kd=='F'?(gd!=null&&gd.WallT>0?gd.WallT:200):kd=='L'?150:i.BeamB;double fb=gd!=null&&gd.Dia>0?gd.Dia:12;/* the designed ground-end bar */bool onFill=Member==0&&before<=0&&kS=='L';Func<char,bool> onTop=kd=>kd=='B'||kd=='S';/* the first step stands on the bottom support (stem wall always; beam / floor slab when chosen) */bool on0=Member==0&&before<=0&&i.EndsChosen&&i.FirstStepOn;
  if(!i.Slabless){var list=new List<double[]>();
   {double w=wOf(kS);if(before>0){double c0=endBefore?w/2:xs0;list.Add(new[]{c0-w/2,c0+w/2,onTop(kS)?0:-tl,0,endBefore&&kS!='S'?1:0,kS});}else if(kS=='G'||kS=='L')list.Add(new[]{0,w,0,1,1,kS});else if(kS=='F')list.Add(new[]{0,w,-ts,1,1,kS});else if(on0)list.Add(new[]{0,w,0,1,kS!='S'?1:0,kS});else list.Add(new[]{-w,0,onTop(kS)?0:-tl,1,kS!='S'?1:0,kS});}
   {double w=wOf(kE);if(after>0){double c1=endAfter?L-w/2:xe0;list.Add(new[]{c1-w/2,c1+w/2,onTop(kE)?H:H-tl,0,endAfter&&kE!='S'?1:0,kE});}else list.Add(new[]{L,L+w,onTop(kE)?H:H-tl,1,kE!='S'?1:0,kE});}
   using(var bb=new SolidBrush(Color.FromArgb(214,216,212)))using(var bp=new Pen(Ink,1.2f/Zoom)){
   /* drawn before the supports so the beam, its stirrup and bars show over it (owner, 2 December 2026: "bat napuputol yung reinf ng beam") */
   /* the floor slab beyond a flight end without a landing */
   using(var dp=new Pen(Ink,1f/Zoom){DashStyle=DashStyle.Dash}){if(after<=0){var f0=P(L,H);var f1=P(L+wOf(kE)+Math.Max(350,Staircase.DevLength(i)+150),H-tl);var fr=new RectangleF(f0.X,f0.Y,f1.X-f0.X,f1.Y-f0.Y);fr=RectangleF.FromLTRB(Math.Min(fr.Left,fr.Right),fr.Top,Math.Max(fr.Left,fr.Right),fr.Bottom);g.FillRectangle(bb,fr);g.DrawRectangle(dp,fr.X,fr.Y,fr.Width,fr.Height);Text(g,"floor",fr.X+fr.Width/2,fr.Y-8,7.5f);}
    if(before<=0&&kS!='G'&&kS!='F'&&kS!='L'){var f0=P((on0?0:-wOf(kS))-Math.Max(350,Staircase.DevLength(i)+150),0);var f1=P(0,-tl);var fr=new RectangleF(f0.X,f0.Y,f1.X-f0.X,f1.Y-f0.Y);fr=RectangleF.FromLTRB(Math.Min(fr.Left,fr.Right),fr.Top,Math.Max(fr.Left,fr.Right),fr.Bottom);g.FillRectangle(bb,fr);g.DrawRectangle(dp,fr.X,fr.Y,fr.Width,fr.Height);Text(g,"floor",fr.X+fr.Width/2,fr.Y-8,7.5f);}}
   foreach(var bm in list){bool floorSup=bm[3]==1,endSup=bm[4]==1;char kd=(char)bm[5];
    if(kd=='L'){/* stair on fill (DPWH detail): the first riser turned down 150 x 300 below the natural grade, the steps on a 100 mm well-compacted gravel
       fill over compacted fill, the natural grade at the foot of the stair */
     Color gb2=Color.FromArgb(120,95,60);double eB=bm[1]-bm[0],eH=300,gv2=100;
     /* the downturned edge under the first riser, 150 wide, 300 below the natural grade; the natural grade on the floor side */
     var edge=new[]{P(0,0),P(0,-eH),P(eB,-eH),P(eB,slope(eB))};using(var cb=new SolidBrush(Concrete))g.FillPolygon(cb,edge);using(var op=new Pen(Ink,1.2f/Zoom))g.DrawLines(op,edge);
     using(var gp=new Pen(gb2,1.2f/Zoom)){var n0=P(-700,0);var n1=P(0,0);g.DrawLine(gp,n0,n1);for(float u=n0.X+3;u<n1.X;u+=7)g.DrawLine(gp,u,n0.Y,u-5,n0.Y+5);
      /* 100 mm well-compacted gravel under the slab of the steps, from the edge up the flight */
      double xg1=Math.Max(eB+50,before+going-50);var gl=new PointF[41];for(int q=0;q<=40;q++){double xx=eB+(xg1-eB)*q/40;gl[q]=P(xx,slope(xx)-gv2);}if(gl.Length>1){g.DrawLines(gp,gl);for(int q=0;q<gl.Length-1;q+=2)g.DrawLine(gp,gl[q].X,gl[q].Y,gl[q].X-4,gl[q].Y+4);}}
     Text(g,"N.G.L.",P(-350,0).X,P(0,0).Y-8,7f,false,Brushes.DimGray);
     /* the chair bars of the first step run down into the edge with a 90° hook */
     using(var stp=new Pen(Steel,Math.Max(1.2f/Zoom,(float)(i.MainDia*s)))){double cc=i.Cover+i.MainDia/2;g.DrawLines(stp,new[]{P(eB-cc,R-cc),P(eB-cc,-eH+cc),P(cc+100,-eH+cc)});}
     using(var dmp=new Pen(Dim,0.9f/Zoom)){float xv=P(-120,0).X;var v0=new PointF(xv,P(0,0).Y);var v1=new PointF(xv,P(0,-eH).Y);g.DrawLine(dmp,v0,v1);foreach(var a2 in new[]{v0,v1})g.DrawLine(dmp,a2.X-3,a2.Y+3,a2.X+3,a2.Y-3);
      var st=g.Save();g.TranslateTransform(xv-7,(v0.Y+v1.Y)/2);g.RotateTransform(-90);Text(g,"300",0,0,7f,false,Brushes.DimGray);g.Restore(st);
      float yd=P(0,-eH).Y+14;g.DrawLine(dmp,P(0,0).X,yd,P(eB,0).X,yd);Text(g,Staircase.F(eB,"0"),(P(0,0).X+P(eB,0).X)/2,yd+8,7f,false,Brushes.DimGray);}
     var eR=P(-700,-eH);Boxed(g,"Stair on fill: slab "+Staircase.F(i.Waist,"0")+" on 100 well-compacted gravel fill; first riser turned down 300 below N.G.L.",eR.X,eR.Y+52,7.5f,StringAlignment.Near);
     Boxed(g,"compacted fill under the steps, placed and compacted in layers; one layer of bars at the middle of the slab",eR.X,eR.Y+64,7f,StringAlignment.Near);continue;}
    if(kd=='G'||kd=='F'){/* the ground end (owner, 2 December 2026): a thickened band of the ground slab, or an RC stem wall on a wall footing, with the
       designed sizes and bars and the grade line */Color gb=Color.FromArgb(120,95,60);double fd=gd!=null&&gd.Depth>0?gd.Depth:i.FootDepth;
     Func<double,double,double,double,RectangleF> R2=(x0,z0,x1,z1)=>{var q0=P(x0,z0);var q1=P(x1,z1);return RectangleF.FromLTRB(Math.Min(q0.X,q1.X),Math.Min(q0.Y,q1.Y),Math.Max(q0.X,q1.X),Math.Max(q0.Y,q1.Y));};
     using(var stp=new Pen(Steel,Math.Max(1.2f/Zoom,(float)(fb*s))))using(var dot=new SolidBrush(Steel)){float rd=Math.Max(1.6f/Zoom,(float)(fb*s/2));
     if(kd=='G'){/* stair on fill, as the DPWH-DepEd main stair (S-11, owner's plans of 6 December 2026): the slab on grade thickened into a key under the
       first riser - a flat bottom B wide (the designed bearing width, a sixth of it on the floor side of the riser), sides at 1:1 up to the slab bottom - with
       bars across bent to the key and longitudinal bars at its bottom; the slab runs on both sides on a 100 mm well-compacted gravel fill */
      double B=bm[1]-bm[0],hh=gd!=null&&gd.H>0?gd.H:300,gr=100,gv=100,sd=Math.Max(0,hh-gr);double xb0=-Math.Round(B/6/25)*25,xb1=xb0+B,xt0=xb0-sd,xt1=xb1+sd,ext=700;
      double xf=Math.Max(xt1+300,before+(ts-gr)*T/R);var key=new[]{P(xt0-ext,0),P(xf,0),P(xf,-gr),P(xt1,-gr),P(xb1,-hh),P(xb0,-hh),P(xt0,-gr),P(xt0-ext,-gr)};
      using(var cb=new SolidBrush(Concrete))g.FillPolygon(cb,key);using(var op=new Pen(Ink,1.2f/Zoom)){g.DrawLine(op,P(xt0-ext,0),P(0,0));g.DrawLines(op,new[]{P(xt0-ext,-gr),P(xt0,-gr),P(xb0,-hh),P(xb1,-hh),P(xt1,-gr),P(xf,-gr)});}
      using(var dp2=new Pen(Ink,1f/Zoom){DashStyle=DashStyle.Dash}){g.DrawLine(dp2,P(xt0-ext,0),P(xt0-ext,-gr));g.DrawLine(dp2,P(xf,0),P(xf,-gr));}
      Text(g,"ground floor slab on grade",P(xt0-ext/2,0).X,P(0,0).Y-8,7f);
      /* bars across the band (along the flight) bent to the key, at about 50 mm inside; the longitudinal bars along its bottom */
      double ci=50,o=ci*Math.Tan(Math.PI/8);var kb=new[]{P(xt0-ext+50,-gr/2),P(xt0+Math.Sqrt(2)*ci-gr/2,-gr/2),P(xb0+o,-hh+ci),P(xb1-o,-hh+ci),P(xt1-Math.Sqrt(2)*ci+gr/2,-gr/2),P(xf-50,-gr/2)};g.DrawLines(stp,kb);
      int nl=gd!=null?Math.Max(3,Math.Min(8,gd.LongN)):3;for(int q=0;q<nl;q++){var pt=P(xb0+o+fb+(B-2*o-2*fb)*q/Math.Max(1,nl-1),-hh+ci+fb);g.FillEllipse(dot,pt.X-rd,pt.Y-rd,2*rd,2*rd);}
      /* the gravel fill under the slab and the key, hatched along its bottom; compacted fill under the steps */
      var sg=new[]{P(xt0-ext,-gr-gv),P(xt0-gv*0.41,-gr-gv),P(xb0-gv*0.41,-hh-gv),P(xb1+gv*0.41,-hh-gv),P(xt1+gv*0.41,-gr-gv),P(xf,-gr-gv)};
      using(var gp=new Pen(gb,1.2f/Zoom)){g.DrawLines(gp,sg);for(int q=0;q<sg.Length-1;q++){float dx=sg[q+1].X-sg[q].X,dy=sg[q+1].Y-sg[q].Y;float len=(float)Math.Sqrt(dx*dx+dy*dy);if(len<1)continue;for(float u=4;u<len;u+=7){float hx=sg[q].X+dx*u/len,hy=sg[q].Y+dy*u/len;g.DrawLine(gp,hx,hy,hx-5,hy+5);}}}
      Text(g,"100 well-compacted gravel fill",P(xt0-ext/2,0).X,P(0,-gr-gv).Y+12,7f);
      Text(g,"compacted fill under the steps",P(xt1+150,0).X,P(0,0).Y-8,7f,false,Brushes.DimGray,StringAlignment.Near);
      /* dimensions of the key: top, flat bottom and depth */using(var dmp=new Pen(Dim,0.9f/Zoom)){float yd=P(0,-hh-gv).Y+26;Action<double,double,string> dh=(a,b2,tx)=>{var a0=new PointF(P(a,0).X,yd);var a1=new PointF(P(b2,0).X,yd);g.DrawLine(dmp,a0,a1);foreach(var a2 in new[]{a0,a1})g.DrawLine(dmp,a2.X-3,a2.Y+3,a2.X+3,a2.Y-3);Text(g,tx,(a0.X+a1.X)/2,yd-6,7f,false,Brushes.DimGray);};
       dh(xt0,xb0,Staircase.F(sd,"0"));dh(xb0,xb1,Staircase.F(B,"0"));dh(xb1,xt1,Staircase.F(sd,"0"));
       float xv=P(xt0-190,0).X;var v0=new PointF(xv,P(0,0).Y);var v1=new PointF(xv,P(0,-hh).Y);g.DrawLine(dmp,v0,v1);foreach(var a2 in new[]{v0,v1})g.DrawLine(dmp,a2.X-3,a2.Y+3,a2.X+3,a2.Y-3);using(var hp=new Pen(Color.Silver,0.7f/Zoom){DashStyle=DashStyle.Dot})g.DrawLine(hp,v1,P(xb0,-hh));
       var st=g.Save();g.TranslateTransform(xv-7,(v0.Y+v1.Y)/2);g.RotateTransform(-90);Text(g,"h = "+Staircase.F(hh,"0"),0,0,7f,false,Brushes.DimGray);g.Restore(st);}
      var band=R2(xt0,0,xt1,-hh-gv);
      Boxed(g,"Thickened slab: key "+Staircase.F(B,"0")+" wide at the bottom, h = "+Staircase.F(hh,"0")+", sides 1:1"+(gd!=null?"; Ø"+Staircase.F(gd.Dia,"0")+" @ "+Staircase.F(gd.Spacing,"0")+" across (bent to the key), "+gd.LongN+"-Ø"+Staircase.F(gd.Dia,"0")+" along":""),band.Left,band.Bottom+40,7.5f,StringAlignment.Near);
      Boxed(g,"A: bent down into the key, B: ld into it",band.Left,band.Bottom+52,7f,StringAlignment.Near);continue;}
     {/* F: RC stem wall from the footing to the slab end, the wall footing below the grade */double tw=wOf('F'),hf=gd!=null&&gd.H>0?gd.H:250,Bf=gd!=null&&gd.B>0?gd.B:Math.Max(600,tw+400);double zTop=-ts,zFt=-fd+hf,zFb=-fd;
     /* the whole wall under the flight, the first riser flush with its outer face (owner, 5 December 2026: "Riser flush sa wall face"); its top follows the soffit */
     var wp=new[]{P(0,zFt),P(tw,zFt),P(tw,slope(tw)),P(0,zTop)};using(var cb=new SolidBrush(Color.FromArgb(214,216,212)))g.FillPolygon(cb,wp);g.DrawPolygon(bp,wp);
     var ft=R2(tw/2-Bf/2,zFb,tw/2+Bf/2,zFt);using(var cb=new SolidBrush(Color.FromArgb(214,216,212)))g.FillRectangle(cb,ft);g.DrawRectangle(bp,ft.X,ft.Y,ft.Width,ft.Height);
     /* footing bars across with hooks up, bars along as dots; wall verticals dowelled into the footing with 90° hooks on its bars, up into the waist with a hook along it */double cz=zFb+75+fb/2;g.DrawLines(stp,new[]{P(tw/2-Bf/2+75,cz+hf*0.6),P(tw/2-Bf/2+75,cz),P(tw/2+Bf/2-75,cz),P(tw/2+Bf/2-75,cz+hf*0.6)});
     int nl=gd!=null?Math.Max(3,Math.Min(8,gd.LongN)):3;for(int q=0;q<nl;q++){var pt=P(tw/2-Bf/2+75+fb*1.5+(Bf-150-3*fb)*q/Math.Max(1,nl-1),cz+fb);g.FillEllipse(dot,pt.X-rd,pt.Y-rd,2*rd,2*rd);}
     bool two=gd!=null&&gd.TwoLayers;double cosA=T/Math.Sqrt(R*R+T*T),sinA=R/Math.Sqrt(R*R+T*T);var vxs=two?new[]{50.0,tw-50}:new[]{tw/2};
     foreach(double vx in vxs){double side=vx<tw/2?-1:1;double hook=side*Math.Min(300,Bf/2-100);double zt=slope(vx)+ts-c0(i);double dir=vx<=tw/2?1:-1;
      g.DrawLines(stp,new[]{P(vx+hook,cz+fb),P(vx,cz+fb),P(vx,zt),P(vx+dir*150*cosA,zt+dir*150*sinA)});}
     double sh=gd!=null&&gd.WallHz>0?gd.WallHz:300;foreach(double vx in vxs)for(double hz=zFt+sh/2;hz<slope(vx)-50;hz+=sh){var pt=P(vx+(vx<tw/2?15:-15),hz);g.FillEllipse(dot,pt.X-rd*0.8f,pt.Y-rd*0.8f,1.6f*rd,1.6f*rd);}
     /* the natural grade at the foot of the stair (z = 0, the depth of the footing is taken from it), broken where the wall and the buried part of the flight are */double xg=Math.Max(tw,ts*T/R+before);
     var gl0=P(tw/2-Bf/2-500,0);var gl1=P(tw/2+Bf/2+700,0);var gw0=P(0,0);var gw1=P(xg,0);float wl=Math.Min(gw0.X,gw1.X),wr=Math.Max(gw0.X,gw1.X);
     using(var gp=new Pen(gb,1.2f/Zoom)){float a0=Math.Min(gl0.X,gl1.X),a1=Math.Max(gl0.X,gl1.X);if(wl>a0)g.DrawLine(gp,a0,gl0.Y,wl,gl0.Y);if(a1>wr)g.DrawLine(gp,wr,gl0.Y,a1,gl0.Y);for(float hx=a0+5;hx<a1;hx+=7)if(hx<wl||hx-5>wr)g.DrawLine(gp,hx,gl0.Y,hx-5,gl0.Y+5);}
     Text(g,"grade",Math.Min(gl0.X,gl1.X)+18,gl0.Y-8,7f);
     /* the designed sizes dimensioned (owner, 6 December 2026: "isama mo i-calculate yung stem wall reinforcement niya, yung wall footing, dimensions and
        reinforcement"): footing width and thickness, wall thickness and height, depth below the grade */
     using(var dmp=new Pen(Dim,0.9f/Zoom)){Action<PointF,PointF> tk=(a0,a1)=>{g.DrawLine(dmp,a0,a1);foreach(var a2 in new[]{a0,a1})g.DrawLine(dmp,a2.X-3,a2.Y+3,a2.X+3,a2.Y-3);};
      Action<double,double,double,string> dV=(xx,z0,z1,tx)=>{var a0=P(xx,z0);var a1=P(xx,z1);tk(a0,a1);var st=g.Save();g.TranslateTransform(a0.X-7,(a0.Y+a1.Y)/2);g.RotateTransform(-90);Text(g,tx,0,0,7f,false,Brushes.DimGray);g.Restore(st);};
      double fl=tw/2-Bf/2,fr2=tw/2+Bf/2;float yb=ft.Bottom+12;tk(new PointF(P(fl,0).X,yb),new PointF(P(fr2,0).X,yb));Text(g,"B = "+Staircase.F(Bf,"0"),(P(fl,0).X+P(fr2,0).X)/2,yb+9,7f,false,Brushes.DimGray);
      using(var hp=new Pen(Color.Silver,0.7f/Zoom){DashStyle=DashStyle.Dot}){g.DrawLine(hp,P(fl,zFb),new PointF(P(fl,0).X,yb));g.DrawLine(hp,P(fr2,zFb),new PointF(P(fr2,0).X,yb));}
      dV(fl-120,zFb,zFt,"hf = "+Staircase.F(hf,"0"));dV(fl-330,zFb,0,"D = "+Staircase.F(fd,"0")+" below grade");dV(-140,zFt,0,"hw = "+Staircase.F(-zFt,"0"));
      double zm=zFt+40;tk(P(-260,zm),P(0,zm));tk(P(tw,zm),P(tw+260,zm));Text(g,"t = "+Staircase.F(tw,"0"),P(tw+270,zm).X,P(0,zm).Y,7f,false,Brushes.DimGray,StringAlignment.Near);}
     ft=RectangleF.FromLTRB(ft.Left,ft.Top,ft.Right,ft.Bottom+24);
     Boxed(g,"Stem wall "+Staircase.F(tw,"0")+(gd!=null?": Ø"+Staircase.F(gd.Dia,"0")+" @ "+Staircase.F(gd.WallV,"0")+" vert., Ø10 @ "+Staircase.F(gd.WallHz,"0")+" hor.":""),ft.Left,ft.Bottom+9,7.5f,StringAlignment.Near);
     Boxed(g,"Wall footing "+Staircase.F(Bf,"0")+" x "+Staircase.F(hf,"0")+(gd!=null?": Ø"+Staircase.F(gd.Dia,"0")+" @ "+Staircase.F(gd.Spacing,"0")+" across, "+gd.LongN+"-Ø"+Staircase.F(gd.Dia,"0")+" along":""),ft.Left,ft.Bottom+21,7f,StringAlignment.Near);
     Boxed(g,"A: ≥ 150 onto the wall, B: hooked down into it",ft.Left,ft.Bottom+32,7f,StringAlignment.Near);}}continue;}
    if(kd=='B'||kd=='S'){var r0=P(bm[0],bm[2]);var r1=P(bm[1],bm[2]-i.BeamH);var rect=new RectangleF(Math.Min(r0.X,r1.X),Math.Min(r0.Y,r1.Y),Math.Abs(r1.X-r0.X),Math.Abs(r1.Y-r0.Y));g.FillRectangle(bb,rect);g.DrawRectangle(bp,rect.X,rect.Y,rect.Width,rect.Height);
     /* the beam's stirrup and corner bars: the stair bars anchor inside the stirrup - bottom bars past the face, top bars hooked down */
     {float cv=(float)(40*s),bd=Math.Max(2.2f/Zoom,(float)(16*s/2));var core=RectangleF.Inflate(rect,-cv,-cv);if(core.Width>4&&core.Height>4){using(var sp=new Pen(Color.FromArgb(150,45,45),Math.Max(1f/Zoom,(float)(10*s))))g.DrawRectangle(sp,core.X,core.Y,core.Width,core.Height);
       /* the bars of the support beam design (owner, 2 December 2026: "yung support reinf ng stair ayusin"): the beam is cut, its bars show as dots */
       int nb=sbm!=null?sbm.Bot:2,nt=sbm!=null?sbm.Top:2;bd=Math.Max(2.2f/Zoom,(float)(i.StringerDia*s/2));
       using(var cb=new SolidBrush(Steel)){Action<int,float> rowOf=(nn,yy)=>{for(int q=0;q<nn;q++){float xx=nn==1?(core.Left+core.Right)/2:core.Left+bd+(core.Width-2*bd)*q/(nn-1);g.FillEllipse(cb,xx-bd,yy-bd,2*bd,2*bd);}};rowOf(nt,core.Top+bd);rowOf(nb,core.Bottom-bd);}}}
     /* notes under the beam, ending at its right face so they run away from the flight, on a light box */
     bool atTop=bm[0]>=L-1&&!mirror;float nx=atTop?rect.Left:rect.Right;var na=atTop?StringAlignment.Near:StringAlignment.Far;
     Boxed(g,"Beam "+Staircase.F(i.BeamB,"0")+" x "+Staircase.F(i.BeamH,"0")+(sbm!=null?": "+sbm.Bot+"-Ø"+Staircase.F(sbm.Dia,"0")+" B, "+sbm.Top+"-Ø"+Staircase.F(sbm.Dia,"0")+" T, Ø"+Staircase.F(sbm.Stirrup,"0")+" @ "+Staircase.F(sbm.Spacing,"0"):""),nx,rect.Bottom+9,7.5f,na);
     if(endSup){Boxed(g,"B: 90° hook into the beam, ldh "+Staircase.F(ldhB,"0"),nx,rect.Bottom+21,7f,na);Boxed(g,"A: ≥ 150 into the beam",nx,rect.Bottom+32,7f,na);}
     else Text(g,kd=='S'?"B over the beam, ld and L/4 into the floor slab; A lapped into it":"A, B continuous over the beam to the overhang",rect.X+rect.Width/2,rect.Bottom+21,7f);}
    else{/* a wall (CHB / concrete) under the slab, cut off below with a break line */double wallH=550;var r0=P(bm[0],bm[2]);var r1=P(bm[1],bm[2]-wallH);var rect=new RectangleF(Math.Min(r0.X,r1.X),Math.Min(r0.Y,r1.Y),Math.Abs(r1.X-r0.X),Math.Abs(r1.Y-r0.Y));
     using(var wb=new SolidBrush(Color.FromArgb(226,220,208)))g.FillRectangle(wb,rect);var st0=g.Save();g.SetClip(rect);using(var hp=new Pen(Color.FromArgb(150,140,125),0.8f/Zoom))for(float hx=rect.Left-rect.Height;hx<rect.Right;hx+=Math.Max(4f,(float)(60*s)))g.DrawLine(hp,hx,rect.Bottom,hx+rect.Height,rect.Top);g.Restore(st0);
     using(var wp=new Pen(Ink,1.2f/Zoom)){g.DrawLine(wp,rect.Left,rect.Top,rect.Left,rect.Bottom);g.DrawLine(wp,rect.Right,rect.Top,rect.Right,rect.Bottom);g.DrawLine(wp,rect.Left,rect.Top,rect.Right,rect.Top);
      /* break line */float zx=rect.Width/4,yb=rect.Bottom;g.DrawLines(wp,new[]{new PointF(rect.Left-3,yb),new PointF(rect.Left+zx,yb),new PointF(rect.Left+zx*1.5f,yb-5),new PointF(rect.Left+zx*2.5f,yb+5),new PointF(rect.Left+zx*3,yb),new PointF(rect.Right+3,yb)});}
     Text(g,"Wall "+Staircase.F(i.WallT,"0"),rect.X+rect.Width/2,rect.Bottom+11,7.5f);
     Text(g,endSup?"A: ≥ 150 onto the wall, B: hooked down at the end":"A, B continuous over the wall to the overhang",rect.X+rect.Width/2,rect.Bottom+23,7f);}}
   }}
  /* supports of the slabless stair (simple supports) */if(i.Slabless)foreach(var sx in new[]{xs0,xe0}){var a0=P(sx,sx==xs0?(before>0?-tl:bot(0)):H-tl);g.FillPolygon(Brushes.DimGray,new[]{a0,new PointF(a0.X-8,a0.Y+14),new PointF(a0.X+8,a0.Y+14)});}
  /* bars following the slab: bottom bars along the soffit, top bars over the supports and through the kinks (sampled along the profile) */
  double c=i.Cover+i.MainDia/2,tsl=i.Slabless?t:ts;Func<double,double> topLine=xx=>i.Slabless?(xx<before?-c:xx>before+going?H-c:(xx-before)*R/T-c):Math.Min(H-c,Math.Max(-c,(xx-before)*R/T-c));/* the top face of the waist runs on at the slope until it meets the landing top (no step up the last riser) */Func<double,double> botLine=xx=>i.Slabless?(xx<before?-tl+c:xx>before+going?H-tl+c:(xx-before)*R/T-tsl+c):bot(xx)+c;
  /* where the top bars stop: L/4 of the span from each support (xs0 / xe0), and at least ld past a landing kink */
  /* L/4 along the slab (owner, 6 December 2026: "hindi ba inclined yung reckoning ng L/4?"): L is the length of the slab between the supports, the flight
     inclined and the landings level; each cut-off is L/4 along the slab from its support, as in the design (rounded up to 25 mm) */
  double cosF=T/Math.Sqrt(R*R+T*T);Func<double,double,double> along=(a,b2)=>{if(b2<a){var tq=a;a=b2;b2=tq;}double fl=Math.Max(0,Math.Min(b2,before+going)-Math.Max(a,before));return (b2-a-fl)+fl/cosF;};
  Func<double,double,double,double> walk=(x0,sLen,dir)=>{double lo=0,hi=Math.Max(1,sLen*1.0001);for(int q=0;q<60;q++){double mid=(lo+hi)/2;if(along(x0,x0+dir*mid)<sLen)lo=mid;else hi=mid;}return x0+dir*hi;};
  double topLd=Staircase.DevLength(i)*T/Math.Sqrt(R*R+T*T);/* from the face of each support (owner, 6 December 2026: "tama ba yung L/4 sa taas?"), as the design (StairMember.Face0 / Face1): a landing support
     inside the landing edge, a stem wall or a beam carrying the first step under the flight; a thickened slab key has its face at the first riser */
  double face0x=before>0?(endBefore?wOf(kS):xs0+wOf(kS)/2):(kS=='F'||on0&&kS!='G'&&kS!='L'&&kS!='W')?wOf(kS):0;
  double face1x=after>0?(endAfter?L-wOf(kE):xe0-wOf(kE)/2):L;
  double slabL=along(face0x,face1x),topCut=Math.Ceiling(slabL/4/25)*25;double cutL=walk(face0x,topCut,1),cutR=walk(face1x,topCut,-1);
  double topLeftEnd=topFull?L-c:Math.Min(L-c,Math.Max(cutL,before>0?before+topLd:0)),topRightStart=topFull?c:Math.Max(c,Math.Min(cutR,after>0?before+going-topLd:L));
  Func<double,double,Func<double,double>,PointF[]> run=(a,b2,fz)=>{var pts=new List<PointF>();int nn=60;for(int q=0;q<=nn;q++){double xx=a+(b2-a)*q/nn;pts.Add(P(xx,fz(xx)));}return pts.ToArray();};
  /* drawn to scale (owner, 23 November 2026: "di pa naka drawn to scale"): bar lines and dots are their real diameters at the drawing
     scale (never thinner than a hairline), the same scale across and up */
  float barW=Math.Max(1.2f/Zoom,(float)(i.MainDia*s)),distR=Math.Max(1.6f/Zoom,(float)(i.DistDia*s/2));double dOff=(i.MainDia+i.DistDia)/2;
  Action<Brush,PointF,float> dotAt=(br,q,rad)=>g.FillEllipse(br,q.X-rad,q.Y-rad,2*rad,2*rad);
  using(var bar=new Pen(Steel,barW){LineJoin=LineJoin.Round}){
   if(i.Slabless){/* folded plate (owner, 23 November 2026: "fix"): both bar layers follow the treads and risers - the top layer at the cover
       below each tread / inside each riser, the bottom layer at the cover above the soffit - with distribution bars at every fold */
    Func<double,List<PointF>> zig=o=>{var pts=new List<PointF>();if(before>0)pts.Add(P(c,o==c?-c:-tl+c));for(int j=0;j<n;j++){double xj=before+j*T;pts.Add(P(xj+o,j*R-(o==c?c:t-c)));pts.Add(P(xj+o,(j+1)*R-(o==c?c:t-c)));}
     if(after>0)pts.Add(P(L-c,o==c?H-c:H-tl+c));return pts;};
    g.DrawLines(bar,zig(c).ToArray());g.DrawLines(bar,zig(t-c).ToArray());
    using(var dot=new SolidBrush(Steel))for(int j=0;j<n-1;j++){double xm=before+j*T+T/2;foreach(var q in new[]{P(xm,(j+1)*R-c-dOff),P(xm+t-2*c,(j+1)*R-t+c+dOff)})dotAt(dot,q,distR);}}
   else{/* bottom bars: the flight bar bends round the lower (convex) corner; at the upper landing, where the soffit turns inward, the
           flight bar runs straight on into the landing to its top cover and the landing bar runs on into the flight - the bars cross */
    Func<double,double> flight=xx=>{double z=slope(xx);if(before>0&&z<-tl)z=-tl;return z+(onFill?ts/2:c);};
    double xEnd=after>0?Math.Min(L-c,before+(H-2*c+ts)*T/R):L-c;if(onFill){/* on fill: one layer at the middle of the slab, up the flight and on along the landing */Func<double,double> mid=xx=>Math.Min(slope(xx)+ts/2,H-tl/2);xEnd=L-c;flight=mid;}g.DrawLines(bar,run(c,xEnd,flight));
    /* at a flight end on a floor beam the bottom bars run on into the beam */double ldS=Staircase.DevLength(i);/* a floor slab end (S): the bars run on into the floor slab - top bars ld past the beam, bottom bars lapped into its bottom mat (owner, 2 December 2026: "ayusin yung connection niya sa support") */
    if(!i.Slabless&&after<=0)g.DrawLines(bar,kE=='S'?new[]{P(L-c,flight(L-c)),P(L+wOf(kE)/2,H-tl+c),P(L+wOf(kE)+300,H-tl+c)}:new[]{P(L-c,flight(L-c)),P(L+wOf(kE)-c,flight(L-c))});if(!i.Slabless&&before<=0)g.DrawLines(bar,onFill?new[]{P(c,flight(c)),P(c,-250),P(c+100,-250)}:kS=='G'?new[]{P(c,flight(c)),P(c,-(gd!=null&&gd.H>0?gd.H:300)+75+2*fb),P(c+250,-(gd!=null&&gd.H>0?gd.H:300)+75+2*fb)}:kS=='F'?new[]{P(c+2*i.MainDia,flight(c+2*i.MainDia)),P(c+2*i.MainDia,flight(c+2*i.MainDia)-ldhB)}:kS=='S'&&on0?new[]{P(c,flight(c)),P(0,-tl+c),P(-300,-tl+c)}:kS=='S'?new[]{P(c,flight(c)),P(-wOf(kS)/2,-tl+c),P(-wOf(kS)-300,-tl+c)}:on0?new[]{P(c+2*i.MainDia,flight(c+2*i.MainDia)),P(c+2*i.MainDia,flight(c+2*i.MainDia)-Math.Min(i.BeamH*0.6,ldhB))}:new[]{P(c,flight(c)),P(-wOf(kS)+c,flight(c))});
    if(after>0&&!onFill){double xCross=Math.Max(c,before+(H-tl+2*c)*T/R);g.DrawLines(bar,new[]{P(L-c,H-tl+c),P(xCross,H-tl+c)});
     /* standard detail at a re-entrant corner (ACI SP-66 / NSCP 425): each crossing bar runs ld past the crossing; where the concrete is
        shorter the bar is bent along the opposite face for the rest of ld */
     double ldm=Staircase.DevLength(i),kk=Math.Sqrt(R*R+T*T)/T,xi=before+(H-tl+ts)*T/R;double rem1=ldm-(xEnd-xi)*kk;if(rem1>1)g.DrawLines(bar,new[]{P(xEnd,H-c),P(Math.Min(L-c,xEnd+rem1),H-c)});
     double rem2=ldm-(xi-xCross);if(rem2>1){double xl=Math.Max(c,xCross-rem2/kk);g.DrawLines(bar,new[]{P(xCross,H-tl+c),P(xl,(xl-before)*R/T-c)});}
     var lp=P(xi,H-tl+c);Text(g,"ld "+Staircase.F(ldm,"0"),lp.X+28,lp.Y+12,7f,false,Brushes.DimGray);}}
   /* top bars: the end legs always bend down into the support; where a lower landing meets the flight the top face turns inward, so
      the landing top bar runs straight on into the flight to its bottom cover and the flight top bar runs on into the landing - they
      cross (as the bottom bars at the upper landing) */
   if(!i.Slabless&&before>0){double xa=Math.Min(L-c,before+(ts-2*c)*T/R);g.DrawLines(bar,new[]{P(c,-c-(beams&&endBefore?Math.Min(i.BeamH-2*c,ldhB):tl*0.6)),P(c,-c),P(Math.Max(c,xa),-c)});
    double xb=Math.Max(c,before+(2*c-tl)*T/R);g.DrawLines(bar,run(xb,topLeftEnd,xx=>(xx-before)*R/T-c));
    /* ld past the crossing at the lower re-entrant corner (top face), bent along the opposite face where needed */
    double ldm=Staircase.DevLength(i),kk=Math.Sqrt(R*R+T*T)/T;double rem1=ldm-(xa-before);if(rem1>1){double xe=Math.Min(L-c,xa+rem1/kk);g.DrawLines(bar,new[]{P(xa,-c),P(xe,slope(xe)+c)});}
    double rem2=ldm-(before-xb)*kk;if(rem2>1)g.DrawLines(bar,new[]{P(xb,-tl+c),P(Math.Max(c,xb-rem2),-tl+c)});
    var lp=P(before,-c);Text(g,"ld "+Staircase.F(ldm,"0"),lp.X-30,lp.Y-12,7f,false,Brushes.DimGray);}
   else if(!i.Slabless&&!onFill){var left=onFill?null:before<=0&&kS=='G'?new List<PointF>{P(2*c+i.MainDia+12*i.MainDia,-(gd!=null&&gd.H>0?gd.H:300)+75+3*fb),P(2*c+i.MainDia,-(gd!=null&&gd.H>0?gd.H:300)+75+3*fb),P(2*c+i.MainDia,topLine(c))}:before<=0&&kS=='F'?new List<PointF>{P(c,topLine(c)-Math.Max(ldhB,ts+150)),P(c,topLine(c))}:before<=0&&kS=='S'?new List<PointF>{P((on0?0:-wOf(kS))-Staircase.DevLength(i),topLine(c))}:before<=0&&on0?new List<PointF>{P(c,topLine(c)-Math.Min(i.BeamH*0.6,ldhB)),P(c,topLine(c))}:before<=0?new List<PointF>{P(-wOf(kS)+c,topLine(c)-(onTop(kS)?Math.Min(i.BeamH*0.6,ldhB):tl*0.6)),P(-wOf(kS)+c,topLine(c))}:new List<PointF>{P(c,topLine(c)-tl*0.6)};left.AddRange(run(c,topLeftEnd,topLine));g.DrawLines(bar,left.ToArray());}
   if(!i.Slabless&&!onFill){var right=run(topFull?(before>0?Math.Max(c,before+(2*c-tl)*T/R):c):topRightStart,L-c,topLine).ToList();if(after<=0&&kE=='S'){right.Add(P(L+wOf(kE)/2,H-c));right.Add(P(L+wOf(kE)+Staircase.DevLength(i),H-c));}else if(after<=0){/* into the floor support, hooked down at its far face */right.Add(P(L+wOf(kE)-c,topLine(L-c)));right.Add(P(L+wOf(kE)-c,topLine(L-c)-(onTop(kE)?Math.Min(i.BeamH*0.6,ldhB):tl*0.6)));}else right.Add(P(L-c,topLine(L-c)-(beams&&endAfter?Math.Min(i.BeamH-2*c,ldhB):tl*0.6)));g.DrawLines(bar,right.ToArray());}}
  /* the cut-off of the top bars, dimensioned from the support */if(!topFull&&!i.Slabless&&!onFill){
   /* the bar ends are marked by the dimensions below (the separate "B: L/4" labels repeated them) */
   /* where L/4 is reckoned from (owner, 5 December 2026: "ilagay yung reckoning ng L/4"; 6 December: inclined): L = the length of the slab between the
      supports (xs0 to xe0), measured along it; each cut-off is dimensioned along the slab from its support - both parallel to the step nosings above the steps
      (to the landings level) */
   using(var dp=new Pen(Dim,0.9f/Zoom))using(var ep=new Pen(Color.Silver,0.7f/Zoom){DashStyle=DashStyle.Dot}){
    Action<double,double,Func<double,double>,string,bool> dimA=(x0,x1,fz,txt,up)=>{var pts=new List<PointF>();int nn=40;for(int q=0;q<=nn;q++){double xx=x0+(x1-x0)*q/nn;pts.Add(P(xx,fz(xx)));}g.DrawLines(dp,pts.ToArray());
      foreach(var a in new[]{pts[0],pts[pts.Count-1]})g.DrawLine(dp,a.X-3,a.Y+3,a.X+3,a.Y-3);
      /* the text on the longest straight run, turned to it */int k0=0,k1=0,best=-1;for(int q=0;q<nn;q++){int e=q;while(e<nn&&Math.Abs((pts[e+1].Y-pts[e].Y)*(pts[q+1].X-pts[q].X)-(pts[q+1].Y-pts[q].Y)*(pts[e+1].X-pts[e].X))<0.5f)e++;if(e-q>best){best=e-q;k0=q;k1=e;}q=e;}
      var m0=pts[k0];var m1=pts[Math.Min(nn,k1+1)];float ang=(float)(Math.Atan2(m1.Y-m0.Y,m1.X-m0.X)*180/Math.PI);if(ang>90)ang-=180;else if(ang<-90)ang+=180;
      var st=g.Save();g.TranslateTransform((m0.X+m1.X)/2,(m0.Y+m1.Y)/2);g.RotateTransform(ang);Text(g,txt,0,up?-6:9,7f,false,Brushes.DimGray);g.Restore(st);};
    /* parallel to the nosings, bent where the slab is bent in the design (the first riser x = before and the landing edge x = before + going,
       as StairMember.Face0 / Face1 and the L of the design; owner, 6 December 2026: "yung L/4 ko sa landing di maayos") - level over each landing */
    Func<double,double> nose=xx=>Math.Min(H,Math.Max(0,(xx-before)*R/T)+R)+230;
    dimA(face0x,cutL,nose,"L/4 = "+Staircase.F(topCut,"0"),true);
    g.DrawLine(ep,P(face0x,nose(face0x)),P(face0x,bot(face0x)));if(topLeftEnd>cutL+1)g.DrawLine(ep,P(cutL,nose(cutL)),P(cutL,topLine(cutL)));
    if(topRightStart<L-c-1){dimA(cutR,face1x,nose,"L/4 = "+Staircase.F(topCut,"0"),true);g.DrawLine(ep,P(face1x,nose(face1x)),P(face1x,bot(face1x)));g.DrawLine(ep,P(cutR,nose(cutR)),P(cutR,topLine(cutR)));}
}}
  /* distribution bars under the top bars too */if(!i.Slabless&&!onFill)using(var dot=new SolidBrush(Steel)){double sp=Math.Max(150,i.DistDia*20)*1.5;foreach(var seg in topFull?new[]{new[]{c+100,L-c-100}}:new[]{new[]{c+100,topLeftEnd},new[]{topRightStart,L-c-100}})for(double xx=seg[0];xx<seg[1];xx+=sp){var q=P(xx,topLine(xx)-dOff);dotAt(dot,q,distR);}}
  if(!i.Slabless)using(var dot=new SolidBrush(Steel)){double sp=Math.Max(150,i.DistDia*20);for(double xx=200;xx<L-100;xx+=sp*1.5){var q=P(xx,botLine(xx)+dOff);dotAt(dot,q,distR);}}
  /* step bars and nosing bars (owner, 23 November 2026: "proper anchoring ... walang detail ng chair bar and nosing bar") */
  PointF noseAt=PointF.Empty,chairAt=PointF.Empty;
  if(!i.Slabless){/* step bars (the "chair bars" of a stair, owner, 23 November 2026: "reinforcement ng steps kako"): in every step a bar
      bent to the step - up the riser at the cover, round the nosing, along the tread at the cover - with both legs lapped onto the waist
      top bars; a nosing bar runs the full width in its bend. Drawn to scale. */
   double cn=i.Cover+i.DistDia/2,leg=12*i.DistDia,hook=Math.Max(60,6*i.DistDia);float sw=Math.Max(1.2f/Zoom,(float)(i.DistDia*s));
   using(var sb=new Pen(Color.FromArgb(160,30,30),sw){LineJoin=LineJoin.Round})using(var dot=new SolidBrush(Steel))for(int j=0;j<n-1;j++){
     double xr=before+j*T+cn,zt=(j+1)*R-cn,xb=before+(j+1)*T-cn;if(xb-xr<50)continue;
     /* standard chair bar (owner's detail, 24 November 2026: "di ba ganyan ang chair bar"): from the nosing the riser leg runs straight down
        through the waist and the tread leg runs back along the tread into the waist; where each leg reaches the bottom bars it is bent
        along them and lapped (300 mm or 30db) - a nosing bar sits in the bend */
     double hyp=Math.Sqrt(R*R+T*T),lap=Math.Max(300,30*i.DistDia),lapX=lap*T/hyp;Func<double,double> low=xx=>(onFill?Math.Min(slope(xx)+ts/2,H-tl/2)+i.MainDia/2+i.DistDia/2:botLine(xx)+dOff+i.DistDia/2);
     double xt=xr;while(xt<L-c&&low(xt)<zt)xt+=5;xt=Math.Min(xt,L-c);
     var pts=new List<PointF>();for(int q2=6;q2>=1;q2--){double xx=Math.Max(c,xr-lapX*q2/6);pts.Add(P(xx,low(xx)));}
     pts.Add(P(xr,low(xr)));pts.Add(P(xr,zt));pts.Add(P(xt,zt));for(int q2=1;q2<=6;q2++){double xx=Math.Min(L-c,xt+lapX*q2/6);pts.Add(P(xx,low(xx)));}
     g.DrawLines(sb,pts.ToArray());
     var q=P(xr+dOff,zt-dOff);dotAt(dot,q,distR);if(j==Math.Min(n-2,Math.Max(1,n/2))){noseAt=q;chairAt=P((xr+xb)/2,zt);}}
   /* the top step at the landing / floor (owner, 5 December 2026: "chair bar at nosing sa pinakataas na step sa landing"): the riser leg down through
      the waist lapped along the bottom bars, the leg along the landing top lapped onto its top bars, a nosing bar in the bend */
   using(var sb=new Pen(Color.FromArgb(160,30,30),sw){LineJoin=LineJoin.Round})using(var dot=new SolidBrush(Steel)){
     double xr=before+(n-1)*T+cn,zt=H-cn,hyp=Math.Sqrt(R*R+T*T),lap=Math.Max(300,30*i.DistDia),lapX=lap*T/hyp;Func<double,double> low=xx=>(onFill?Math.Min(slope(xx)+ts/2,H-tl/2)+i.MainDia/2+i.DistDia/2:botLine(xx)+dOff+i.DistDia/2);
     if(xr<L-c-50&&low(xr)<zt-50){var pts=new List<PointF>();for(int q2=6;q2>=1;q2--){double xx=Math.Max(c,xr-lapX*q2/6);pts.Add(P(xx,low(xx)));}
      pts.Add(P(xr,low(xr)));pts.Add(P(xr,zt));pts.Add(P(Math.Min(L+(after>0?0:wOf(kE))-c,xr+lap),zt));g.DrawLines(sb,pts.ToArray());dotAt(dot,P(xr+dOff,zt-dOff),distR);}}}
  /* bar callouts A / B / C, the same marks as the reinforcement table (owner, 23 November 2026: "sa reports yung section plus yung
     reinforcement kung saan yung tinutukoy") */
  if(Result!=null&&!i.Slabless){string name=Result.Members.Count>0?Result.Members[Math.Min(Member,Result.Members.Count-1)].Name:"";
   Func<string,string> provide=key=>{var row=Result.Steel.FirstOrDefault(q=>q[0]==name&&q[1].StartsWith(key,StringComparison.OrdinalIgnoreCase));return row==null?"":row[2];};
   /* leaders never cross: the label rows follow the height of their anchors (owner, 24 November 2026: "pakicheck yung bar A and C");
      A points at the main bottom bar, C at a distribution bar dot of the bottom mat, well apart */
   var marks=new List<Tuple<string,PointF,string>>();Action<string,PointF,string> mark=(m,anchor,text)=>{if(text!="")marks.Add(Tuple.Create(m,anchor,text));};
   double xa=before+going*0.32;mark("A",P(xa,slope(xa)+c),provide("Main bottom"));
   double spd=Math.Max(150,i.DistDia*20)*1.5,xd=200;while(xd<before+going*0.7&&xd+spd<L-100)xd+=spd;mark("C",P(xd,botLine(xd)+dOff),provide("Distribution"));
   if(!chairAt.IsEmpty){string st=provide("Step bars");int cs=st.IndexOf(", at the cover",StringComparison.Ordinal);mark("D",chairAt,"Step bars (chair bars) "+(cs>0?st.Substring(0,cs):st));}
   if(!noseAt.IsEmpty){string nb=provide("Nosing");int cut=nb.IndexOf(", full width",StringComparison.Ordinal);mark("E",noseAt,"Nosing bars "+(cut>0?nb.Substring(0,cut):nb)+", in the bend");}
   float colX=P(before+going*0.82,0).X,rowY=P(0,H*0.2).Y;int lineNo=0;
   foreach(var mk in marks.OrderBy(q=>q.Item2.Y)){var at=new PointF(colX,rowY+18*lineNo++);using(var lp=new Pen(Dim,1/Zoom))g.DrawLine(lp,mk.Item2,at);using(var dot=new SolidBrush(Ink))g.FillEllipse(dot,mk.Item2.X-2.5f,mk.Item2.Y-2.5f,5,5);
    Text(g,mk.Item1+"  "+mk.Item3,at.X+(mirror?-3:3),at.Y,8f,true,null,mirror?StringAlignment.Far:StringAlignment.Near);}
   double xt=before+Math.Min(going*0.18,ext0(going));var topAt=P(xt,topLine(xt));string tb=provide("Top bars");if(tb!=""){float dx=mirror?18:-18;var at=new PointF(topAt.X+dx,topAt.Y-46);/* above the L/4 dimension line, never across it */if(!topFull&&!i.Slabless&&!onFill)at.Y=Math.Min(at.Y,P(xt,Math.Min(H,Math.Max(0,(xt-before)*R/T)+R)+230).Y-22);using(var lp=new Pen(Dim,1/Zoom))g.DrawLine(lp,topAt,at);using(var dot=new SolidBrush(Ink))g.FillEllipse(dot,topAt.X-2.5f,topAt.Y-2.5f,5,5);Text(g,"B  "+tb,at.X+(dx>=0?3:-3),at.Y,8f,true,null,dx>=0?StringAlignment.Near:StringAlignment.Far);}}
  /* dimensions: spaced on the screen, not in mm, so the two lines never overlap at a small scale (owner screenshot, 23 November 2026) */
  using(var dp=new Pen(Dim,1/Zoom)){float y0=P(0,-tl).Y+20;var c1=new PointF(P(before,0).X,y0);var c2=new PointF(P(before+going,0).X,y0);g.DrawLine(dp,c1,c2);g.DrawLine(dp,c1.X,y0-4,c1.X,y0+4);g.DrawLine(dp,c2.X,y0-4,c2.X,y0+4);Text(g,(n-1)+" treads x "+Staircase.F(T,"0")+" = "+Staircase.F(going,"0"),(c1.X+c2.X)/2,y0+10);
   float y1=y0+26;var a=new PointF(P(0,0).X,y1);var b=new PointF(P(L,0).X,y1);g.DrawLine(dp,a,b);g.DrawLine(dp,a.X,y1-4,a.X,y1+4);g.DrawLine(dp,b.X,y1-4,b.X,y1+4);Text(g,"L = "+Staircase.F(L,"0")+" mm (plan)",(a.X+b.X)/2,y1+10,8.5f,true);}
  /* graphic scale: true at any zoom or print size */
  using(var sp=new Pen(Ink,1/Zoom))using(var fill=new SolidBrush(Ink)){float sx0=Math.Min(P(0,0).X,P(L,0).X),sy=14,unit=(float)(500*s);for(int q=0;q<2;q++){var cell=new RectangleF(sx0+q*unit,sy,unit,4);if(q==0)g.FillRectangle(fill,cell);g.DrawRectangle(sp,cell.X,cell.Y,cell.Width,cell.Height);}
   Text(g,"0",sx0,sy+12,7f);Text(g,"500",sx0+unit,sy+12,7f);Text(g,"1000 mm",sx0+2*unit,sy+12,7f);Text(g,"Drawn to scale, horizontal = vertical; bars at their diameters",sx0+2*unit+40,sy+2,7f,false,Brushes.DimGray,StringAlignment.Near);}
  Text(g,"Riser "+Staircase.F(R,"0")+" / tread "+Staircase.F(T,"0")+" / "+(i.Slabless?"plate ":"waist ")+Staircase.F(t,"0")+" mm",P(L/2,H).X,P(0,H+250).Y,9,true);
  if(!topFull&&!i.Slabless&&!onFill)Text(g,"Top bars B: L/4 = "+Staircase.F(topCut,"0")+" mm along the slab from each support face (L = "+Staircase.F(slabL,"0")+" mm, clear span along the inclined slab)",P(L/2,H).X,44,7f,false,Brushes.DimGray);}
 /* across the width: one step between walls / on stringers / cantilever, or a spiral tread */
 void Across(Graphics g,RectangleF r){var i=Input;double W=i.Spiral?i.OuterRadius-i.ColumnDia/2:i.Width,h=i.Waist+i.Riser;float s=(float)Math.Min((r.Width-200)/(W+800),(r.Height-140)/(h+900));float ox=120,oy=r.Height/2+40;Func<double,double,PointF> P=(x,z)=>new PointF(ox+(float)(x*s),oy-(float)(z*s));
  var rect=new[]{P(0,0),P(W,0),P(W,h),P(0,h)};using(var b=new SolidBrush(Concrete))g.FillPolygon(b,rect);using(var p=new Pen(Ink,1.4f/Zoom))g.DrawPolygon(p,rect);
  /* side / spine beams (owner, 2 December 2026): a beam b x h with its top at the step top, drawn with its closed stirrup */
  Action<double> beamAt=bx=>{double bb=i.SideBeamB,bh=i.SideBeamH;var st=new[]{P(bx,h-bh),P(bx+bb,h-bh),P(bx+bb,h),P(bx,h)};using(var br=new SolidBrush(Color.FromArgb(215,215,210)))g.FillPolygon(br,st);g.DrawPolygon(Pens.Black,st);
   using(var sp=new Pen(Color.FromArgb(150,45,45),1.2f/Zoom)){var a0=P(bx+40,h-40);var a1=P(bx+bb-40,h-bh+40);g.DrawRectangle(sp,Math.Min(a0.X,a1.X),Math.Min(a0.Y,a1.Y),Math.Abs(a1.X-a0.X),Math.Abs(a1.Y-a0.Y));}
   Text(g,(i.Spine?"SPINE BEAM ":"BEAM ")+Staircase.F(bb,"0")+" x "+Staircase.F(bh,"0"),P(bx+bb/2,0).X,P(0,h-bh-120).Y,8f,true);};
  bool spine=i.Spine,sideBeam=i.SideBeamCantilever;
  if(spine){beamAt(W/2-i.SideBeamB/2);}
  else if(sideBeam){beamAt(-i.SideBeamB);}
  else if(i.Transverse&&i.SideBeams){if(i.BothSideBeams)beamAt(-i.SideBeamB);else{var wl=new[]{P(-250,-500),P(0,-500),P(0,h+300),P(-250,h+300)};using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.Gray,Color.White))g.FillPolygon(hb,wl);g.DrawPolygon(Pens.Black,wl);}beamAt(W);}
  else if(i.Cantilever||i.Spiral){var wall=new[]{P(-300,-400),P(0,-400),P(0,h+400),P(-300,h+400)};using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.Gray,Color.White))g.FillPolygon(hb,wall);g.DrawPolygon(Pens.Black,wall);Text(g,i.Spiral?"COLUMN":"RC WALL",P(-150,0).X,P(0,h+520).Y,8.5f,true);}
  else if(i.Stringer){foreach(var sx in new[]{-i.StringerB,W}){var st=new[]{P(sx,h-i.StringerH),P(sx+i.StringerB,h-i.StringerH),P(sx+i.StringerB,h),P(sx,h)};using(var b=new SolidBrush(Color.FromArgb(215,215,210)))g.FillPolygon(b,st);g.DrawPolygon(Pens.Black,st);}Text(g,"STRINGER",P(-i.StringerB/2,0).X,P(0,h-i.StringerH-120).Y);Text(g,"STRINGER",P(W+i.StringerB/2,0).X,P(0,h-i.StringerH-120).Y);}
  else foreach(var sx in new[]{-250.0,W}){var wl=new[]{P(sx,-500),P(sx+250,-500),P(sx+250,h+300),P(sx,h+300)};using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.Gray,Color.White))g.FillPolygon(hb,wl);g.DrawPolygon(Pens.Black,wl);}
  double c=i.Cover+i.MainDia/2;using(var bar=new Pen(Steel,2.4f/Zoom)){if(spine)g.DrawLines(bar,new[]{P(c,h-c-120),P(c,h-c),P(W-c,h-c),P(W-c,h-c-120)});else if(sideBeam)g.DrawLines(bar,new[]{P(-i.SideBeamB+60,h-c-200),P(-i.SideBeamB+60,h-c),P(W-c,h-c),P(W-c,h-c-120)});else if(i.Cantilever||i.Spiral)g.DrawLines(bar,new[]{P(-260,h-c-200),P(-260,h-c),P(W-c,h-c),P(W-c,h-c-120)});else g.DrawLine(bar,P(-100,c),P(W+100,c));}
  using(var dot=new SolidBrush(Steel))for(double xx=150;xx<W;xx+=200){var q=P(xx,(i.Cantilever||i.Spiral)?h-c-i.MainDia:c+i.MainDia);g.FillEllipse(dot,q.X-2.2f,q.Y-2.2f,4.4f,4.4f);}
  using(var dp=new Pen(Dim,1/Zoom)){var a=P(0,-180);var b=P(W,-180);g.DrawLine(dp,a,b);Text(g,spine?"cantilever "+Staircase.F(W/2,"0")+" mm each side of the spine":(i.Cantilever||i.Spiral?"cantilever ":"span ")+Staircase.F(W,"0")+" mm",(a.X+b.X)/2,a.Y+10,8.5f,true);}
  Text(g,i.Cantilever?(spine?"STEPS CANTILEVER FROM THE SPINE BEAM - SECTION ACROSS":sideBeam?"CANTILEVER STEP FROM THE SIDE BEAM - SECTION ACROSS":"CANTILEVER STEP FROM THE RC WALL - SECTION ACROSS"):i.Spiral?"SPIRAL TREAD - SECTION ALONG THE TREAD":i.Stringer?"WAIST BETWEEN THE STRINGERS - SECTION ACROSS":"STEP SPANNING ACROSS - SECTION",P(W/2,0).X,P(0,h+700).Y,9.5f,true);}
}
/* the plan of the stair with the flights, landings, tread lines and the UP arrow */
class StairPlanView:StairZoomView {
 protected override void Draw(Graphics g,RectangleF r){var i=Input;var boxes=Plan(i);if(i.Spiral){Spiral(g,r);return;}var sups=Supports(i,Result);double minX=Math.Min(boxes.Min(b=>b.X0),sups.Select(q=>q.X0).DefaultIfEmpty(double.MaxValue).Min()),maxX=Math.Max(boxes.Max(b=>b.X1),sups.Select(q=>q.X1).DefaultIfEmpty(double.MinValue).Max()),minY=Math.Min(boxes.Min(b=>b.Y0),sups.Select(q=>q.Y0).DefaultIfEmpty(double.MaxValue).Min()),maxY=Math.Max(boxes.Max(b=>b.Y1),sups.Select(q=>q.Y1).DefaultIfEmpty(double.MinValue).Max());float s=(float)Math.Min((r.Width-150)/(maxX-minX),(r.Height-150)/(maxY-minY));
  Func<double,double,PointF> P=(x,y)=>new PointF(100+(float)((x-minX)*s),r.Height-95-(float)((y-minY)*s));
  foreach(var b in boxes){var a=P(b.X0,b.Y1);var c=P(b.X1,b.Y0);var rc=new RectangleF(a.X,a.Y,c.X-a.X,c.Y-a.Y);using(var br=new SolidBrush(b.Landing?Color.FromArgb(240,240,236):Color.FromArgb(226,232,238)))g.FillRectangle(br,rc);g.DrawRectangle(Pens.Black,rc.X,rc.Y,rc.Width,rc.Height);
   if(!b.Landing){for(int k=1;k<b.Treads;k++){double f=(double)k/b.Treads;if(b.Dx!=0){double x=b.Dx>0?b.X0+(b.X1-b.X0)*f:b.X1-(b.X1-b.X0)*f;g.DrawLine(Pens.Gray,P(x,b.Y0),P(x,b.Y1));}else{double y=b.Dy>0?b.Y0+(b.Y1-b.Y0)*f:b.Y1-(b.Y1-b.Y0)*f;g.DrawLine(Pens.Gray,P(b.X0,y),P(b.X1,y));}}
    PointF from=b.Dx!=0?P(b.Dx>0?b.X0:b.X1,(b.Y0+b.Y1)/2):P((b.X0+b.X1)/2,b.Dy>0?b.Y0:b.Y1),to=b.Dx!=0?P(b.Dx>0?b.X1:b.X0,(b.Y0+b.Y1)/2):P((b.X0+b.X1)/2,b.Dy>0?b.Y1:b.Y0);using(var ar=new Pen(Color.FromArgb(28,100,160),1.6f/Zoom){CustomEndCap=new AdjustableArrowCap(4,5)})g.DrawLine(ar,from,to);Text(g,"UP",from.X+(to.X-from.X)*.15f,from.Y+(to.Y-from.Y)*.15f-10,8,true,Brushes.SteelBlue);
    Text(g,b.Name,(rc.Left+rc.Right)/2,(rc.Top+rc.Bottom)/2+12,8);}else Text(g,b.Name,(rc.Left+rc.Right)/2,(rc.Top+rc.Bottom)/2,8,false,Brushes.DimGray);}
  /* the supports where they stand: walls hatched, beams / bands / footings dashed (under the slab), each named */
  {var named=new HashSet<string>();foreach(var q in sups){var a=P(q.X0,q.Y1);var c=P(q.X1,q.Y0);var rc=RectangleF.FromLTRB(Math.Min(a.X,c.X),Math.Min(a.Y,c.Y),Math.Max(a.X,c.X),Math.Max(a.Y,c.Y));
    if(q.Kind=='W'||q.Kind=='F'){using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(150,140,125),Color.FromArgb(226,220,208)))g.FillRectangle(hb,rc);g.DrawRectangle(Pens.Black,rc.X,rc.Y,rc.Width,rc.Height);
     if(q.Kind=='F'&&Result!=null&&Result.Ground!=null&&Result.Ground.B>0){double half=Result.Ground.B/2;bool alongY=q.Y1-q.Y0>q.X1-q.X0;var fa=alongY?P((q.X0+q.X1)/2-half,q.Y1):P(q.X0,(q.Y0+q.Y1)/2+half);var fc=alongY?P((q.X0+q.X1)/2+half,q.Y0):P(q.X1,(q.Y0+q.Y1)/2-half);using(var dp=new Pen(Color.FromArgb(120,95,60),1f/Zoom){DashStyle=DashStyle.Dash})g.DrawRectangle(dp,Math.Min(fa.X,fc.X),Math.Min(fa.Y,fc.Y),Math.Abs(fc.X-fa.X),Math.Abs(fc.Y-fa.Y));}}
    else{using(var fb=new SolidBrush(Color.FromArgb(70,150,160,170)))g.FillRectangle(fb,rc);using(var dp=new Pen(Color.FromArgb(60,70,80),1.1f/Zoom){DashStyle=DashStyle.Dash})g.DrawRectangle(dp,rc.X,rc.Y,rc.Width,rc.Height);}
    string nm=SupName(i,Result,q.Kind);bool tall=rc.Height>rc.Width;var center=new PointF((rc.Left+rc.Right)/2,(rc.Top+rc.Bottom)/2);
    if(tall){var st=g.Save();g.TranslateTransform(q.Ox<0?rc.Left-8:rc.Right+8,center.Y);g.RotateTransform(-90);Text(g,nm,0,0,7f,false,Brushes.DimGray);g.Restore(st);}else Text(g,nm,center.X,q.Oy>0?rc.Top-8:rc.Bottom+8,7f,false,Brushes.DimGray);}}
  /* dimensions (owner, 23 November 2026: "reflect din yung dimensions"): a chain of the flights, landings and gap along the bottom and the
     left side, and the overall length and width, in mm */
  using(var dp=new Pen(Dim,1f/Zoom)){Func<IEnumerable<double>,List<double>> marks=v=>v.Select(q=>Math.Round(q,3)).Distinct().OrderBy(q=>q).ToList();var xs=marks(boxes.SelectMany(b=>new[]{b.X0,b.X1}));var ys=marks(boxes.SelectMany(b=>new[]{b.Y0,b.Y1}));
   Action<double,double,float,bool,bool> along=(a0,a1,off,horizontal,bold)=>{if(a1-a0<1)return;PointF p0,p1;if(horizontal){float y=P(0,minY).Y+off;p0=new PointF(P(a0,0).X,y);p1=new PointF(P(a1,0).X,y);g.DrawLine(dp,p0,p1);foreach(var q in new[]{p0,p1})g.DrawLine(dp,q.X,q.Y-4,q.X,q.Y+4);Text(g,Staircase.F(a1-a0,"0"),(p0.X+p1.X)/2,y+9,bold?8.5f:7.5f,bold);}
    else{float x=P(minX,0).X-off;p0=new PointF(x,P(0,a0).Y);p1=new PointF(x,P(0,a1).Y);g.DrawLine(dp,p0,p1);foreach(var q in new[]{p0,p1})g.DrawLine(dp,q.X-4,q.Y,q.X+4,q.Y);var st=g.Save();g.TranslateTransform(x-10,(p0.Y+p1.Y)/2);g.RotateTransform(-90);Text(g,Staircase.F(a1-a0,"0"),0,0,bold?8.5f:7.5f,bold);g.Restore(st);}};
   for(int k=0;k+1<xs.Count;k++)along(xs[k],xs[k+1],22,true,false);along(minX,maxX,48,true,true);
   for(int k=0;k+1<ys.Count;k++)along(ys[k],ys[k+1],22,false,false);along(minY,maxY,48,false,true);
   /* tread count and going on each flight */foreach(var b in boxes.Where(q=>!q.Landing)){var c0=P((b.X0+b.X1)/2,(b.Y0+b.Y1)/2);Text(g,b.Treads+" treads x "+Staircase.F(i.Tread,"0")+" = "+Staircase.F(b.Treads*i.Tread,"0"),c0.X,c0.Y+26,7.5f,false,Brushes.DimGray);}}
  Text(g,"PLAN - "+i.Type,r.Width/2,14,9.5f,true);}
 void Spiral(Graphics g,RectangleF r){var i=Input;float s=(float)((Math.Min(r.Width,r.Height)-80)/(2*i.OuterRadius));var c=new PointF(r.Width/2,r.Height/2);float Ro=(float)(i.OuterRadius*s),rc=(float)(i.ColumnDia/2*s);int n=(int)i.TreadsPerTurn;
  using(var br=new SolidBrush(Color.FromArgb(226,232,238)))g.FillEllipse(br,c.X-Ro,c.Y-Ro,2*Ro,2*Ro);g.DrawEllipse(Pens.Black,c.X-Ro,c.Y-Ro,2*Ro,2*Ro);for(int k=0;k<n;k++){double a=2*Math.PI*k/n;g.DrawLine(Pens.Gray,c.X+(float)(rc*Math.Cos(a)),c.Y-(float)(rc*Math.Sin(a)),c.X+(float)(Ro*Math.Cos(a)),c.Y-(float)(Ro*Math.Sin(a)));if(k<n)Text(g,(k+1).ToString(),c.X+(float)(Ro*.8*Math.Cos(a+Math.PI/n)),c.Y-(float)(Ro*.8*Math.Sin(a+Math.PI/n)),7.5f);}
  g.FillEllipse(Brushes.DimGray,c.X-rc,c.Y-rc,2*rc,2*rc);Text(g,"PLAN - SPIRAL STAIR ("+n+" TREADS PER TURN), UP COUNTER-CLOCKWISE",r.Width/2,14,9.5f,true);}
 /* where each support stands on plan (owner, 3 December 2026: "ayusin yung supports pati location niya"): the bottom of the first flight and the top of the last
    on the chosen end supports, the landings on the Supports choice at their distance from the flight (LandingBeamAt), a half landing "on its own beams /
    walls" on its two long edges with a support under each flight end; kind B beam, S floor slab continuous over its beam, W wall, G thickened slab, F stem
    wall on a wall footing. Ox / Oy point away from the stair (where a floor slab continues). */
 internal class Sup {public double X0,X1,Y0,Y1,Z;public char Kind;public int Ox,Oy;}
 internal static double SupW(StairInput i,StairResult r,char k){return k=='W'?i.WallT:k=='G'?(r!=null&&r.Ground!=null&&r.Ground.B>0?r.Ground.B:600):k=='F'?(r!=null&&r.Ground!=null&&r.Ground.WallT>0?r.Ground.WallT:i.FootWallT>0?i.FootWallT:200):k=='L'?150:i.BeamB;}
 internal static List<Sup> Supports(StairInput i,StairResult r){var list=new List<Sup>();if(i.Slabless||i.Cantilever||i.Transverse||i.Stringer||i.Spiral)return list;var boxes=Plan(i);
  var flights=boxes.Where(b=>!b.Landing).ToList();if(flights.Count==0)return list;var first=flights[0];var last=flights[flights.Count-1];char def=i.OnBeams?'B':'W';
  char kb=i.EndsChosen?i.End(false):def,kt=i.EndsChosen?i.End(true):def;bool spans=i.Flights!=2||(i.Landing??"").StartsWith("Landing spans");
  /* across an x-run at position x (beyond = which side of x the support stands: +1 to larger x, -1 to smaller, 0 centred) */
  Action<double,int,double,double,double,char,int> acrossX=(x,beyond,y0,y1,z,k,ox)=>{double w=SupW(i,r,k);bool centre=beyond==0;double a=centre?x-w/2:beyond>0?x:x-w;list.Add(new Sup{X0=a,X1=a+w,Y0=y0,Y1=y1,Z=z,Kind=k,Ox=ox});};
  Action<double,int,double,double,double,char,int> acrossY=(y,beyond,x0,x1,z,k,oy)=>{double w=SupW(i,r,k);bool centre=beyond==0;double a=centre?y-w/2:beyond>0?y:y-w;list.Add(new Sup{X0=x0,X1=x1,Y0=a,Y1=a+w,Z=z,Kind=k,Oy=oy});};
  foreach(var b in boxes.Where(q=>q.Landing)){
   bool bottomLanding=b.X1<=first.X0+1&&b.Z<1&&first.Dx>0&&Math.Abs(b.X1-first.X0)<1,topLanding=b==boxes[boxes.Count-1]&&b.Landing&&b!=boxes.FirstOrDefault(q=>q.Name.StartsWith("HALF"))&&b.Name=="LANDING"&&!bottomLanding;
   if(!spans&&b.Name=="HALF LANDING"){/* spans across between its beams / walls on the long edges *//* inside the landing, under its slab, flush with its edges (owner, 3 December 2026: "sa labas ba yung beam ng landing slab o sa loob") */double w=SupW(i,r,def);list.Add(new Sup{X0=b.X0,X1=b.X1,Y0=b.Y0,Y1=b.Y0+w,Z=b.Z,Kind=def,Oy=-1});list.Add(new Sup{X0=b.X0,X1=b.X1,Y0=b.Y1-w,Y1=b.Y1,Z=b.Z,Kind=def,Oy=1});
    /* each flight ends on a beam / wall along the landing edge */acrossX(b.X0,1,b.Y0,b.Y1,b.Z,def,0);continue;}
   char k=bottomLanding?kb:topLanding?kt:def;
   /* the flight meets the landing on one x side (or a y side in an open-well); the support stands on the far side, or LandingBeamAt from the flight */
   /* a flight lying against the landing's x0 edge (on its left) or its x1 edge (on its right), whichever way it climbs */
   var meetX0=flights.Any(o=>o.Dx!=0&&o.Y0<b.Y1-1&&o.Y1>b.Y0+1&&Math.Abs(o.X1-b.X0)<1);
   var meetX1=flights.Any(o=>o.Dx!=0&&o.Y0<b.Y1-1&&o.Y1>b.Y0+1&&Math.Abs(o.X0-b.X1)<1);
   double depth=b.X1-b.X0,span=i.LandingSpan(depth);bool inner=span<depth-1;
   /* the landing support stands under the landing slab, flush with its far edge (inside, as in the section) */
   if(meetX0&&!meetX1){if(inner)acrossX(b.X0+span,0,b.Y0,b.Y1,b.Z,k,1);else acrossX(b.X1,k=='G'||k=='F'?0:-1,b.Y0,b.Y1,b.Z,k,1);}
   else if(meetX1&&!meetX0){if(inner)acrossX(b.X1-span,0,b.Y0,b.Y1,b.Z,k,-1);else acrossX(b.X0,k=='G'||k=='F'?0:1,b.Y0,b.Y1,b.Z,k,-1);}
   else{/* open-well landings and the half landing that spans with both flights: the far x edge */double ex=meetX0?b.X1:b.X0;acrossX(ex,meetX0?-1:1,b.Y0,b.Y1,b.Z,k,meetX0?1:-1);}}
  foreach(var b in flights){double zTop=b.Z+(b.Treads+1)*i.Riser;
   if(b.Dx!=0){double xs=b.Dx>0?b.X0:b.X1,xe=b.Dx>0?b.X1:b.X0;
    bool startOk=boxes.Any(o=>o.Landing&&o.Y0<b.Y1&&o.Y1>b.Y0&&(Math.Abs(o.X0-xs)<1||Math.Abs(o.X1-xs)<1)&&Math.Abs(o.Z-b.Z)<1),endOk=boxes.Any(o=>o.Landing&&o.Y0<b.Y1&&o.Y1>b.Y0&&(Math.Abs(o.X0-xe)<1||Math.Abs(o.X1-xe)<1)&&Math.Abs(o.Z-zTop)<1);
    if(!startOk){char k=b==first?kb:def;/* the stem wall (and a beam / floor slab the first step stands on) lies under the flight, flush with the first riser */bool under=b==first&&i.EndsChosen&&i.FirstStepOn;acrossX(xs,k=='G'||k=='L'||under?b.Dx:-b.Dx,b.Y0,b.Y1,b.Z,k,-b.Dx);}
    if(!endOk){char k=b==last?kt:def;acrossX(xe,k=='G'||k=='F'?0:b.Dx,b.Y0,b.Y1,zTop,k,b.Dx);}}
   else{double ys=b.Dy>0?b.Y0:b.Y1,ye=b.Dy>0?b.Y1:b.Y0;bool startOk=boxes.Any(o=>o.Landing&&o.X0<b.X1&&o.X1>b.X0&&(Math.Abs(o.Y0-ys)<1||Math.Abs(o.Y1-ys)<1)),endOk=boxes.Any(o=>o.Landing&&o.X0<b.X1&&o.X1>b.X0&&(Math.Abs(o.Y0-ye)<1||Math.Abs(o.Y1-ye)<1));
    if(!startOk)acrossY(ys,-b.Dy,b.X0,b.X1,b.Z,def,-b.Dy);if(!endOk)acrossY(ye,b.Dy,b.X0,b.X1,zTop,def,b.Dy);}}
  return list;}
 internal static string SupName(StairInput i,StairResult r,char k){var gd=r!=null?r.Ground:null;return k=='B'?"Beam "+Staircase.F(i.BeamB,"0")+"x"+Staircase.F(i.BeamH,"0"):k=='S'?"Beam "+Staircase.F(i.BeamB,"0")+"x"+Staircase.F(i.BeamH,"0")+" + floor slab":k=='W'?"Wall "+Staircase.F(i.WallT,"0"):k=='G'?"Thickened slab "+Staircase.F(SupW(i,r,k),"0")+(gd!=null?"x"+Staircase.F(gd.H,"0"):""):k=='L'?"Stair on fill: edge 150 x 300 below grade":"Stem wall "+Staircase.F(SupW(i,r,'F'),"0")+(gd!=null&&gd.B>0?" on footing "+Staircase.F(gd.B,"0"):"");}
 internal class Box {public double X0,X1,Y0,Y1,Z;public bool Landing;public int Treads;public int Dx,Dy;public string Name;}
 /* plan rectangles in mm: flights with their direction, landings */
 internal static List<Box> Plan(StairInput i){var list=new List<Box>();double W=i.W(1),W2=i.W(2),W3=i.W(3),T=i.Tread,R=i.Riser;double g1=(i.N1-1)*T;double x=i.BottomLanding;
  /* each flight at its own width (owner, 24 November 2026: "what if magkaiba yung stair width ng flight?") */
  if(i.BottomLanding>0)list.Add(new Box{X0=0,X1=i.BottomLanding,Y0=0,Y1=W,Landing=true,Name="LANDING",Z=0});
  list.Add(new Box{X0=x,X1=x+g1,Y0=0,Y1=W,Treads=i.N1-1,Dx=1,Name="FLIGHT 1",Z=0});x+=g1;
  if(i.Flights==1||i.Cantilever||i.Transverse||i.Stringer||i.Slabless&&i.Flights==1){if(i.TopLanding>0)list.Add(new Box{X0=x,X1=x+i.TopLanding,Y0=0,Y1=W,Landing=true,Name="LANDING",Z=i.N1*R});return list;}
  if(i.Flights==2){list.Add(new Box{X0=x,X1=x+i.MidLanding,Y0=0,Y1=W+i.Gap+W2,Landing=true,Name="HALF LANDING",Z=i.N1*R});double g2=(i.N2-1)*T;list.Add(new Box{X0=x-g2,X1=x,Y0=W+i.Gap,Y1=W+i.Gap+W2,Treads=i.N2-1,Dx=-1,Name="FLIGHT 2",Z=i.N1*R});if(i.TopLanding>0)list.Add(new Box{X0=x-g2-i.TopLanding,X1=x-g2,Y0=W+i.Gap,Y1=W+i.Gap+W2,Landing=true,Name="LANDING",Z=(i.N1+i.N2)*R});return list;}
  list.Add(new Box{X0=x,X1=x+W2,Y0=0,Y1=W,Landing=true,Name="LANDING 1",Z=i.N1*R});double g2b=(i.N2-1)*T;list.Add(new Box{X0=x,X1=x+W2,Y0=W,Y1=W+g2b,Treads=i.N2-1,Dy=1,Name="FLIGHT 2",Z=i.N1*R});list.Add(new Box{X0=x,X1=x+W2,Y0=W+g2b,Y1=W+g2b+W3,Landing=true,Name="LANDING 2",Z=(i.N1+i.N2)*R});
  double g3=(i.N3-1)*T;list.Add(new Box{X0=x-g3,X1=x,Y0=W+g2b,Y1=W+g2b+W3,Treads=i.N3-1,Dx=-1,Name="FLIGHT 3",Z=(i.N1+i.N2)*R});if(i.TopLanding>0)list.Add(new Box{X0=x-g3-i.TopLanding,X1=x-g3,Y0=W+g2b,Y1=W+g2b+W3,Landing=true,Name="LANDING",Z=(i.N1+i.N2+i.N3)*R});return list;}
}
/* a shaded 3D model: drag rotates, wheel zooms */
class Stair3DView:StairZoomView {
 /* a view that shows the flights side by side (owner, 24 November 2026: "paki ayos lahat ng model") */double yaw=0.6,pitch=0.5;
 protected override string Hint{get{return "Drag: rotate   Wheel: zoom   Double-click: reset";}}
 protected override void Dragged(int dx,int dy,MouseButtons b){if(b==MouseButtons.Right){base.Dragged(dx,dy,b);return;}yaw+=dx*0.01;pitch=Math.Max(-1.4,Math.Min(1.4,pitch+dy*0.01));}
 protected override void Reset(){yaw=0.6;pitch=0.5;}
 class Face {public double[][] P;public Color C;}
 static void Prism(List<Face> f,double[][] bottom,double h,Color c){int n=bottom.Length;var top=bottom.Select(p=>new[]{p[0],p[1],p[2]+h}).ToArray();f.Add(new Face{P=bottom.Reverse().ToArray(),C=c});f.Add(new Face{P=top,C=c});for(int k=0;k<n;k++){var a=bottom[k];var b=bottom[(k+1)%n];f.Add(new Face{P=new[]{a,b,new[]{b[0],b[1],b[2]+h},new[]{a[0],a[1],a[2]+h}},C=c});}}
 static void Box(List<Face> f,double x0,double x1,double y0,double y1,double z0,double z1,Color c){Prism(f,new[]{new[]{x0,y0,z0},new[]{x1,y0,z0},new[]{x1,y1,z0},new[]{x0,y1,z0}},z1-z0,c);}
 List<Face> Model(){var i=Input;var f=new List<Face>();Color step=Color.FromArgb(205,208,212),land=Color.FromArgb(188,196,204),wall=Color.FromArgb(214,206,196),col=Color.FromArgb(150,150,160);double R=i.Riser,T=i.Tread,t=i.Waist,tl=i.LandingT;
  if(i.Spiral){int n=(int)i.TreadsPerTurn*Math.Max(1,(int)Math.Ceiling(i.N1/(double)i.TreadsPerTurn));double rc=i.ColumnDia/2,Ro=i.OuterRadius;for(int k=0;k<Math.Max(i.N1,4);k++){double a0=2*Math.PI*k/i.TreadsPerTurn,a1=a0+2*Math.PI/i.TreadsPerTurn;double z=(k+1)*R;Prism(f,new[]{new[]{rc*Math.Cos(a0),rc*Math.Sin(a0),z-t},new[]{Ro*Math.Cos(a0),Ro*Math.Sin(a0),z-t},new[]{Ro*Math.Cos(a1),Ro*Math.Sin(a1),z-t},new[]{rc*Math.Cos(a1),rc*Math.Sin(a1),z-t}},t,step);}
   var ring=Enumerable.Range(0,12).Select(k=>new[]{rc*Math.Cos(k*Math.PI/6),rc*Math.Sin(k*Math.PI/6),0.0}).ToArray();Prism(f,ring,(Math.Max(i.N1,4)+2)*R,col);return f;}
  foreach(var b in StairPlanView.Plan(i)){if(b.Landing){Box(f,b.X0,b.X1,b.Y0,b.Y1,b.Z-tl,b.Z,land);continue;}
   int n=b.Treads+1;double k=Math.Sqrt(R*R+T*T)/T,ts=i.Slabless?t:t*k;
   /* waist-slab flights: one solid with the steps on top and a straight sloped underside (owner, 23 November 2026: "yung 3d view
      dapat deretso lang yung underside") */
   if(!i.Slabless&&!i.Cantilever&&!i.Transverse&&!i.Spiral){
    /* one convex block per step - tread on top, the straight sloped soffit underneath - so the faces sort correctly (owner, 23 November
       2026, open-well view: "ayusin") */
    Func<double,double,double,double[]> at=(sAlong,across,z)=>b.Dx!=0?new[]{b.Dx>0?b.X0+sAlong:b.X1-sAlong,b.Y0+across,z}:new[]{b.X0+across,b.Dy>0?b.Y0+sAlong:b.Y1-sAlong,z};
    double wid=b.Dx!=0?b.Y1-b.Y0:b.X1-b.X0;Func<double,double> soffit=sAlong=>b.Z+sAlong*R/T-ts;
    for(int j=0;j<b.Treads;j++){double s0=j*T,s1=(j+1)*T,zt=b.Z+(j+1)*R;var q=new[]{new[]{s0,soffit(s0)},new[]{s0,zt},new[]{s1,zt},new[]{s1,soffit(s1)}};
     f.Add(new Face{P=q.Select(p=>at(p[0],0,p[1])).ToArray(),C=step});f.Add(new Face{P=q.Select(p=>at(p[0],wid,p[1])).Reverse().ToArray(),C=step});
     for(int e=0;e<4;e++){var p0=q[e];var p1=q[(e+1)%4];bool tread=p0[1]==zt&&p1[1]==zt;f.Add(new Face{P=new[]{at(p0[0],0,p0[1]),at(p1[0],0,p1[1]),at(p1[0],wid,p1[1]),at(p0[0],wid,p0[1])},C=tread?step:Color.FromArgb(178,182,188)});}}}
   else
   for(int j=0;j<b.Treads;j++){double s0=j*T,s1=(j+1)*T,z=b.Z+(j+1)*R;double xa,xb,ya,yb;if(b.Dx!=0){xa=b.Dx>0?b.X0+s0:b.X1-s1;xb=b.Dx>0?b.X0+s1:b.X1-s0;ya=b.Y0;yb=b.Y1;}else{ya=b.Dy>0?b.Y0+s0:b.Y1-s1;yb=b.Dy>0?b.Y0+s1:b.Y1-s0;xa=b.X0;xb=b.X1;}
    double zb=i.Slabless?z-R-t:b.Z+(j*T)*R/T-ts;if(i.Cantilever||i.Transverse)zb=z-R-t*0.6;Box(f,xa,xb,ya,yb,zb,z,step);}
   if(i.Stringer||i.Transverse||i.Cantilever){double len=b.Treads*T;if(i.Stringer)foreach(var yy in new[]{b.Y0-i.StringerB,b.Y1}){/* stringer along the flight */double x0=b.X0,x1=b.X1;f.Add(new Face{P=new[]{new[]{x0,yy,b.Z-i.StringerH},new[]{x1,yy,b.Z+b.Treads*R-i.StringerH},new[]{x1,yy,b.Z+b.Treads*R+R},new[]{x0,yy,b.Z+R}},C=col});f.Add(new Face{P=new[]{new[]{x0,yy+i.StringerB,b.Z-i.StringerH},new[]{x1,yy+i.StringerB,b.Z+b.Treads*R-i.StringerH},new[]{x1,yy+i.StringerB,b.Z+b.Treads*R+R},new[]{x0,yy+i.StringerB,b.Z+R}},C=col});}
    else if(i.Spine||i.SideBeamCantilever||i.SideBeams){/* side / spine beams along the flight, under the step ends (owner, 2 December 2026) */double hi=b.Treads*R;Color bc=Color.FromArgb(170,176,184);
     var ys=i.Spine?new[]{(b.Y0+b.Y1)/2-i.SideBeamB/2,(b.Y0+b.Y1)/2+i.SideBeamB/2}:i.SideBeamCantilever?new[]{b.Y0-i.SideBeamB,b.Y0}:i.BothSideBeams?new[]{b.Y0-i.SideBeamB,b.Y0,b.Y1,b.Y1+i.SideBeamB}:new[]{b.Y1,b.Y1+i.SideBeamB};
     for(int q=0;q+1<ys.Length;q+=2)foreach(var yy in new[]{ys[q],ys[q+1]}){double tz=b.Z-0.6*i.Waist;int ns=Math.Max(1,b.Treads);for(int q2=0;q2<ns;q2++){/* one piece per tread, so the faces sort with the steps */double xa=b.X0+(b.X1-b.X0)*q2/ns,xb=b.X0+(b.X1-b.X0)*(q2+1)/ns,za=tz+hi*q2/ns,zb2=tz+hi*(q2+1)/ns;
       f.Add(new Face{P=new[]{new[]{xa,yy,za-i.SideBeamH},new[]{xb,yy,zb2-i.SideBeamH},new[]{xb,yy,zb2},new[]{xa,yy,za}},C=bc});}}
     if(i.Transverse&&!i.BothSideBeams)f.Add(new Face{P=new[]{new[]{b.X0,b.Y0-1,b.Z-400},new[]{b.X1,b.Y0-1,b.Z+hi-400},new[]{b.X1,b.Y0-1,b.Z+hi+R+500},new[]{b.X0,b.Y0-1,b.Z+R+500}},C=wall});}
    else{/* the wall(s) along the flight, following its slope */double hi=b.Treads*R;foreach(var yy in i.Cantilever?new[]{b.Y0}:new[]{b.Y0-1,b.Y1+1})f.Add(new Face{P=new[]{new[]{b.X0,yy,b.Z-400},new[]{b.X1,yy,b.Z+hi-400},new[]{b.X1,yy,b.Z+hi+R+500},new[]{b.X0,yy,b.Z+R+500}},C=wall});}}}
  /* the support beams: under the outer edge of each landing, and at a flight end that has no landing (floor beam) */
  /* the supports where they stand, each of its own kind (StairPlanView.Supports; owner, 3 December 2026: "ayusin yung supports pati location niya") */
  {var gd=Result!=null?Result.Ground:null;Color beamC=Color.FromArgb(170,176,184),slabC=Color.FromArgb(200,204,208);
   foreach(var q in StairPlanView.Supports(i,Result)){double z=q.Z;
    if(q.Kind=='B'||q.Kind=='S'){Box(f,q.X0,q.X1,q.Y0,q.Y1,z-i.BeamH,z,beamC);if(q.Kind=='S'){double ex=800;Box(f,q.Ox>0?q.X1:q.Ox<0?q.X0-ex:q.X0,q.Ox>0?q.X1+ex:q.Ox<0?q.X0:q.X1,q.Oy>0?q.Y1:q.Oy<0?q.Y0-ex:q.Y0,q.Oy>0?q.Y1+ex:q.Oy<0?q.Y0:q.Y1,z-tl,z,slabC);}}
    else if(q.Kind=='W')Box(f,q.X0,q.X1,q.Y0,q.Y1,z-tl-1200,z-tl,wall);
    else if(q.Kind=='L')Box(f,q.X0,q.X1,q.Y0,q.Y1,z-300,z,slabC);
    else if(q.Kind=='G'){double hh=gd!=null&&gd.H>0?gd.H:300;Box(f,q.X0,q.X1,q.Y0,q.Y1,z-hh,z,slabC);double ex=900;Box(f,q.Ox>0?q.X1:q.Ox<0?q.X0-ex:q.X0,q.Ox>0?q.X1+ex:q.Ox<0?q.X0:q.X1,q.Oy>0?q.Y1:q.Oy<0?q.Y0-ex:q.Y0,q.Oy>0?q.Y1+ex:q.Oy<0?q.Y0:q.Y1,z-100,z,slabC);}
    else{/* F: stem wall on its footing */double fd=gd!=null&&gd.Depth>0?gd.Depth:i.FootDepth,hf=gd!=null&&gd.H>0?gd.H:250,bf=gd!=null&&gd.B>0?gd.B:600;bool alongY=q.Y1-q.Y0>q.X1-q.X0;
     Box(f,q.X0,q.X1,q.Y0,q.Y1,z-fd+hf,z-t,wall);double cx=(q.X0+q.X1)/2,cy=(q.Y0+q.Y1)/2;if(alongY)Box(f,cx-bf/2,cx+bf/2,q.Y0,q.Y1,z-fd,z-fd+hf,slabC);else Box(f,q.X0,q.X1,cy-bf/2,cy+bf/2,z-fd,z-fd+hf,slabC);}}}
  return f;}
 protected override void Draw(Graphics g,RectangleF r){var faces=Model();if(faces.Count==0)return;var all=faces.SelectMany(q=>q.P).ToList();double cx=(all.Min(p=>p[0])+all.Max(p=>p[0]))/2,cy=(all.Min(p=>p[1])+all.Max(p=>p[1]))/2,cz=(all.Min(p=>p[2])+all.Max(p=>p[2]))/2;
  double cyw=Math.Cos(yaw),syw=Math.Sin(yaw),cp=Math.Cos(pitch),sp=Math.Sin(pitch);Func<double[],double[]> rot=p=>{double x=p[0]-cx,y=p[1]-cy,z=p[2]-cz;double x1=x*cyw-y*syw,y1=x*syw+y*cyw;return new[]{x1,y1*cp-z*sp,y1*sp+z*cp};};
  var pr=faces.Select(q=>new{F=q,R=q.P.Select(rot).ToArray()}).ToList();double ext=pr.SelectMany(q=>q.R).Max(p=>Math.Max(Math.Abs(p[0]),Math.Abs(p[2])));float s=(float)(Math.Min(r.Width,r.Height)*0.45/Math.Max(ext,1));float ox=r.Width/2,oy=r.Height/2;
  var light=new[]{-0.4,-0.5,0.77};foreach(var q in pr.OrderByDescending(q=>q.R.Average(p=>p[1]))){var p=q.R;if(p.Length<3)continue;double ax=p[1][0]-p[0][0],ay=p[1][1]-p[0][1],az=p[1][2]-p[0][2],bx=p[2][0]-p[0][0],by=p[2][1]-p[0][1],bz=p[2][2]-p[0][2];double nx=ay*bz-az*by,ny=az*bx-ax*bz,nz=ax*by-ay*bx,nl=Math.Sqrt(nx*nx+ny*ny+nz*nz);if(nl<1e-9)continue;
   double lam=Math.Abs((nx*light[0]+ny*light[1]+nz*light[2])/nl);float k=(float)(0.55+0.45*lam);var c=Color.FromArgb((int)Math.Min(255,q.F.C.R*k),(int)Math.Min(255,q.F.C.G*k),(int)Math.Min(255,q.F.C.B*k));var pts=p.Select(v=>new PointF(ox+(float)(v[0]*s),oy-(float)(v[2]*s))).ToArray();
   using(var b=new SolidBrush(c))g.FillPolygon(b,pts);using(var pen=new Pen(Color.FromArgb(90,95,105),0.7f/Zoom))g.DrawPolygon(pen,pts);}
  Text(g,"3D MODEL - "+Input.Type,r.Width/2,14,9.5f,true);}
}
/* factored load, shear and moment along the selected member */
class StairDiagramView:StairZoomView {
 internal int Member;
 protected override void Draw(Graphics g,RectangleF r){if(Result==null||Result.Members.Count==0){Text(g,"Results appear when the inputs are complete.",r.Width/2,r.Height/2);return;}var m=Result.Members[Math.Min(Member,Result.Members.Count-1)];double[][] d;if(!Result.Diagrams.TryGetValue(m,out d))return;var xs=d[0];double L=xs[xs.Length-1];float left=70,w=r.Width-120;float band=(r.Height-60)/3;
  /* two lines so the title fits the narrower view beside the inputs */Text(g,m.Name,r.Width/2,8,9f,true);Text(g,"factored 1.2D + 1.6L, span "+Staircase.F(L,"0.00")+" m"+(m.Support=="Cantilever"?", cantilever from x = 0":", "+m.Support.ToLowerInvariant()),r.Width/2,21,8f);
  /* loads */float y0=30;g.DrawLine(Pens.Black,left,y0+band*.7f,left+w,y0+band*.7f);double wmax=m.Segs.Max(s=>1.2*s.Wd+1.6*s.Wl);if(wmax<=0)wmax=1;
  foreach(var s in m.Segs){double a=m.X0(s);float xa=left+(float)(a/L*w),xb=left+(float)((a+s.Length)/L*w);double q=1.2*s.Wd+1.6*s.Wl;float hgt=(float)(band*.5*q/wmax);using(var br=new SolidBrush(Color.FromArgb(s.Flight?70:40,30,100,170)))g.FillRectangle(br,xa,y0+band*.7f-hgt,xb-xa,hgt);g.DrawRectangle(Pens.SteelBlue,xa,y0+band*.7f-hgt,xb-xa,hgt);Text(g,Staircase.F(q,"0.00")+" kN/m",(xa+xb)/2,y0+band*.7f-hgt-8,8);Text(g,s.Name,(xa+xb)/2,y0+band*.7f+10,7.5f,false,Brushes.DimGray);}
  var joints=m.Segs.Select(q=>m.X0(q)).Where(q=>q>1e-6).ToList();
  Curve(g,xs,d[1],left,w,y0+band,band,"V (kN"+(Input.Cantilever||Input.Spiral||Input.Transverse||Input.Stringer?"":"/m")+")",Color.FromArgb(28,122,84),true,joints.ToArray());Curve(g,xs,d[2],left,w,y0+2*band,band,"M (kN·m"+(Input.Cantilever||Input.Spiral||Input.Transverse||Input.Stringer?"":"/m")+")",Color.FromArgb(190,60,40),false,joints.ToArray(),d.Length>3?d[3]:null);
  Text(g,"V: + above the axis   ·   M: drawn on the tension side (sagging below, hogging above)",left+w/2,y0+3*band+8,7f,false,Brushes.DimGray);}
 /* sign: positive shear is drawn above the axis (owner, 23 November 2026: "sure ka dito na drawn correctly?" - it was drawn below);
    the moment is drawn on the tension side (sagging below, hogging above) */
 static void Curve(Graphics g,double[] xs,double[] ys,float left,float w,float top,float band,string name,Color c,bool positiveUp=false,double[] marks=null,double[] env=null){double L=xs[xs.Length-1],m=Math.Max(1e-9,ys.Max(v=>Math.Abs(v)));if(env!=null&&env.Length==xs.Length)m=Math.Max(m,env.Max());float mid=top+band/2;g.DrawLine(Pens.Black,left,mid,left+w,mid);float sg=positiveUp?-1f:1f;
  var pts=new List<PointF>{new PointF(left,mid)};for(int k=0;k<xs.Length;k++)pts.Add(new PointF(left+(float)(xs[k]/L*w),mid+sg*(float)(ys[k]/m*band*.42)));pts.Add(new PointF(left+w,mid));using(var b=new SolidBrush(Color.FromArgb(55,c)))g.FillPolygon(b,pts.ToArray());using(var p=new Pen(c,1.6f))g.DrawLines(p,pts.ToArray());
  int imax=Array.IndexOf(ys,ys.Max()),imin=Array.IndexOf(ys,ys.Min());foreach(int k in new[]{imax,imin}.Distinct()){if(Math.Abs(ys[k])<1e-6)continue;var p=new PointF(left+(float)(xs[k]/L*w)+(k==0?48:k==xs.Length-1?-48:0),mid+sg*(float)(ys[k]/m*band*.42));bool end=k==0||k==xs.Length-1;Text(g,Staircase.F(ys[k],"0.00")+" @ "+Staircase.F(xs[k],"0.00")+" m",p.X,end?p.Y:p.Y+(sg*ys[k]>0?10:-10),8,true);}
  /* values at the segment ends (landing / flight junctions) and where the shear is zero */
  if(marks!=null)foreach(var xm in marks){if(xm<=1e-6||xm>=L-1e-6)continue;int k=0;while(k<xs.Length-1&&xs[k]<xm)k++;var p=new PointF(left+(float)(xs[k]/L*w),mid+sg*(float)(ys[k]/m*band*.42));using(var dot=new SolidBrush(c))g.FillEllipse(dot,p.X-2.5f,p.Y-2.5f,5,5);Text(g,Staircase.F(ys[k],"0.00")+" @ "+Staircase.F(xs[k],"0.00")+" m",p.X+4,p.Y+(sg*ys[k]>=0?11:-11),7.5f,false,null,StringAlignment.Near);}
  /* the design sagging envelope (Mu+ used for the bottom bars: coefficients, overhang relief from 0.9D), dashed, where it is above the curve */
  if(env!=null&&env.Length==xs.Length&&env.Max()>ys.Max()+1e-6){var ep=new PointF[xs.Length];for(int k=0;k<xs.Length;k++)ep[k]=new PointF(left+(float)(xs[k]/L*w),mid+sg*(float)(env[k]/m*band*.42));using(var p=new Pen(c,1.3f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash})g.DrawLines(p,ep);
   int ke=Array.IndexOf(env,env.Max());using(var eb=new SolidBrush(c))Text(g,"design Mu+ "+Staircase.F(env[ke],"0.00")+" (envelope)",ep[ke].X,ep[ke].Y+sg*11,7.5f,false,eb);}
  Text(g,name,left-36,mid,8.5f,true);}
}
}
