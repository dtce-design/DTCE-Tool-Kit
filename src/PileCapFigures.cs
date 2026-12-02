using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;
namespace BeamScheduleFormatter {
/* drawings of the Pile Cap Design sheet (owner, 2 December 2026: "lagyan ng drawings illustrations etc. 3D or 2D"): plan with the piles, bars and
   critical sections; section along X; a 3D view (drag to turn); the pile loads of the governing combination against the capacity */
static class PileCapFigures {
 static readonly Color Ink=Color.FromArgb(34,40,49),Muted=Color.FromArgb(100,108,120),Concrete=Color.FromArgb(226,229,233),PileFill=Color.FromArgb(196,200,206),Steel=Color.FromArgb(170,40,40),Crit=Color.FromArgb(214,96,24),ColumnFill=Color.FromArgb(120,126,136),Soil=Color.FromArgb(232,220,200);
 static Font Fnt(float s,bool b=false){return ReportPaperScope.MakeFont(s,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
 static string F(double v,string f="0"){return PileCap.F(v,f);}
 static void Dim(Graphics g,PointF a,PointF b,string text,float fs,bool vertical,Color? c=null){using(var p=new Pen(c??Muted,0.8f))using(var f=Fnt(fs))using(var br=new SolidBrush(c??Ink)){g.DrawLine(p,a,b);
   foreach(var q in new[]{a,b})g.DrawLine(p,q.X-3,q.Y+3,q.X+3,q.Y-3);var sz=g.MeasureString(text,f);
   if(vertical){var st=g.Save();g.TranslateTransform(a.X-3,(a.Y+b.Y)/2);g.RotateTransform(-90);g.DrawString(text,f,br,-sz.Width/2,-sz.Height);g.Restore(st);}else g.DrawString(text,f,br,(a.X+b.X)/2-sz.Width/2,a.Y-sz.Height-1);}}
 /* plan: X to the right, Z down the page */
 internal static void Plan(Graphics g,RectangleF r,PileCapInput inp,PileCapResult res,float fs,int hot=-1){g.SmoothingMode=SmoothingMode.AntiAlias;if(res==null)return;
  float sc=(float)Math.Min((r.Width-70)/res.Lx,(r.Height-92)/res.Lz);float w=(float)res.Lx*sc,h=(float)res.Lz*sc,cx=r.X+40+(r.Width-70)/2,cy=r.Y+30+(r.Height-92)/2;
  Func<double,double,PointF> P=(x,z)=>new PointF(cx+(float)x*sc,cy+(float)z*sc);
  using(var b=new SolidBrush(Concrete))g.FillRectangle(b,cx-w/2,cy-h/2,w,h);using(var p=new Pen(Ink,1.2f))g.DrawRectangle(p,cx-w/2,cy-h/2,w,h);
  /* bottom bars: along X (solid) and along Z (dashed) */
  float cv=(float)(inp.Cover/1000*sc);using(var bp=new Pen(Color.FromArgb(90,Steel),0.6f))for(int i=0;i<res.BarsX;i++){float y=cy-h/2+cv+(h-2*cv)*(res.BarsX==1?0.5f:i/(float)(res.BarsX-1));g.DrawLine(bp,cx-w/2+cv,y,cx+w/2-cv,y);}
  using(var bp=new Pen(Color.FromArgb(90,Steel),0.6f){DashStyle=DashStyle.Dash})for(int i=0;i<res.BarsZ;i++){float x=cx-w/2+cv+(w-2*cv)*(res.BarsZ==1?0.5f:i/(float)(res.BarsZ-1));g.DrawLine(bp,x,cy-h/2+cv,x,cy+h/2-cv);}
  /* critical sections: one-way at d from the column face, two-way at d/2 */
  float ccx=(float)(inp.ColumnX/1000*sc),ccz=(float)(inp.ColumnZ/1000*sc),d=(float)(res.D*sc);
  float ex=(float)(res.Ex*sc),ez=(float)(res.Ez*sc);using(var cp=new Pen(Crit,1f){DashStyle=DashStyle.DashDot}){g.DrawLine(cp,cx+ex+ccx/2+d,cy-h/2,cx+ex+ccx/2+d,cy+h/2);g.DrawLine(cp,cx-w/2,cy+ez+ccz/2+d,cx+w/2,cy+ez+ccz/2+d);if(res.N>1)g.DrawRectangle(cp,cx+ex-ccx/2-d/2,cy+ez-ccz/2-d/2,ccx+d,ccz+d);}
  /* piles */
  float pd=(float)(res.Pile.D/1000*sc);using(var f=Fnt(fs,true)){foreach(var q in res.Layout){var c=P(q.X,q.Z);using(var b=new SolidBrush(q.No-1==hot?Color.FromArgb(250,210,170):PileFill))g.FillEllipse(b,c.X-pd/2,c.Y-pd/2,pd,pd);using(var p=new Pen(Ink,1f))g.DrawEllipse(p,c.X-pd/2,c.Y-pd/2,pd,pd);
    var t="P"+q.No;var sz=g.MeasureString(t,f);g.DrawString(t,f,Brushes.Black,c.X-sz.Width/2,c.Y-sz.Height/2);}}
  /* the column over the piles, see-through so a pile under it shows */using(var b=new SolidBrush(Color.FromArgb(110,ColumnFill)))g.FillRectangle(b,cx+ex-ccx/2,cy+ez-ccz/2,ccx,ccz);using(var p=new Pen(Ink,1.4f))g.DrawRectangle(p,cx+ex-ccx/2,cy+ez-ccz/2,ccx,ccz);
  if(Math.Abs(res.Ex)+Math.Abs(res.Ez)>1e-6)using(var f=Fnt(fs))using(var b=new SolidBrush(Crit))g.DrawString("eccentric: column at ex = "+F(res.Ex*1000)+", ez = "+F(res.Ez*1000)+" mm from the cap centre",f,b,r.X+60,r.Bottom-30);
  using(var f=Fnt(fs,true))foreach(var q in res.Layout){var c=P(q.X,q.Z);var t="P"+q.No;var sz=g.MeasureString(t,f);g.DrawString(t,f,Brushes.Black,c.X-sz.Width/2,c.Y-sz.Height/2);}
  /* dimensions */
  Dim(g,new PointF(cx-w/2,cy-h/2-14),new PointF(cx+w/2,cy-h/2-14),"Lx = "+F(res.Lx*1000),fs,false);Dim(g,new PointF(cx-w/2-14,cy-h/2),new PointF(cx-w/2-14,cy+h/2),"Lz = "+F(res.Lz*1000),fs,true);
  if(res.N>1){var xs=res.Layout.Select(q=>q.X).Distinct().OrderBy(v=>v).ToList();if(xs.Count>1)Dim(g,new PointF(P(xs[0],0).X,cy+h/2+16),new PointF(P(xs[1],0).X,cy+h/2+16),F((xs[1]-xs[0])*1000),fs,false);
   Dim(g,new PointF(cx+w/2-(float)(res.Edge*sc),cy+h/2+16),new PointF(cx+w/2,cy+h/2+16),"e = "+F(res.Edge*1000),fs,false);}
  /* axes */using(var ap=new Pen(Ink,1.2f){EndCap=LineCap.ArrowAnchor})using(var f=Fnt(fs,true)){float ax=r.X+12,ay=r.Bottom-14;g.DrawLine(ap,ax,ay,ax+28,ay);g.DrawLine(ap,ax,ay,ax,ay-28);g.DrawString("X",f,Brushes.Black,ax+30,ay-8);g.DrawString("Z",f,Brushes.Black,ax-4,ay-44);}
  using(var f=Fnt(fs))using(var b=new SolidBrush(Crit))g.DrawString("- · -  critical sections (one-way at d, two-way at d/2)    pile spacing s = "+F(res.S*1000)+" (3 D)",f,b,r.X+60,r.Bottom-14);}
 /* section along X through the column */
 internal static void Section(Graphics g,RectangleF r,PileCapInput inp,PileCapResult res,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;if(res==null)return;
  double show=Math.Min(res.Pile.L,Math.Max(2.5,res.H*3));double cover=Math.Max(0,inp.CutOff-res.H);double tot=cover+0.5+res.H+show;float sc=(float)Math.Min((r.Width-80)/res.Lx,(r.Height-40)/tot);float w=(float)res.Lx*sc,x0=r.X+50+(r.Width-80-w)/2,top=r.Y+22+(float)((cover+0.3)*sc);
  float hh=(float)(res.H*sc),gl=top-(float)(Math.Max(0,inp.CutOff-res.H)*sc);using(var b=new SolidBrush(Soil))g.FillRectangle(b,r.X,gl,r.Width,r.Bottom-gl);using(var p=new Pen(Color.FromArgb(120,90,60),1.6f))g.DrawLine(p,r.X,gl,r.Right,gl);
  using(var f=Fnt(fs))g.DrawString("Ground",f,Brushes.SaddleBrown,r.X+2,gl-14);
  float cc=(float)(inp.ColumnX/1000*sc),cex=(float)(res.Ex*sc);using(var b=new SolidBrush(ColumnFill))g.FillRectangle(b,x0+w/2+cex-cc/2,r.Y,cc,top-r.Y);
  using(var b=new SolidBrush(Concrete))g.FillRectangle(b,x0,top,w,hh);using(var p=new Pen(Ink,1.2f))g.DrawRectangle(p,x0,top,w,hh);
  float pd=(float)(res.Pile.D/1000*sc),emb=(float)(inp.Embed/1000*sc);float bot=top+hh+(float)(show*sc);
  foreach(var q in res.Layout.GroupBy(q=>Math.Round(q.X,3)).Select(gq=>gq.First())){float px=x0+w/2+(float)(q.X*sc);
   using(var b=new SolidBrush(PileFill))g.FillRectangle(b,px-pd/2,top+hh-emb,pd,bot-(top+hh-emb));using(var p=new Pen(Ink,1f)){g.DrawLine(p,px-pd/2,top+hh-emb,px-pd/2,bot);g.DrawLine(p,px+pd/2,top+hh-emb,px+pd/2,bot);}
   /* break line */using(var p=new Pen(Ink,1f))g.DrawLines(p,new[]{new PointF(px-pd/2-3,bot),new PointF(px-pd/6,bot-4),new PointF(px+pd/6,bot+4),new PointF(px+pd/2+3,bot)});}
  float cv=(float)((inp.Cover+inp.Embed)/1000*sc);using(var bp=new Pen(Steel,1.6f)){g.DrawLine(bp,x0+(float)(inp.Cover/1000*sc),top+hh-cv,x0+w-(float)(inp.Cover/1000*sc),top+hh-cv);g.DrawLine(bp,x0+(float)(inp.Cover/1000*sc),top+hh-cv,x0+(float)(inp.Cover/1000*sc),top+(float)(inp.Cover/1000*sc));g.DrawLine(bp,x0+w-(float)(inp.Cover/1000*sc),top+hh-cv,x0+w-(float)(inp.Cover/1000*sc),top+(float)(inp.Cover/1000*sc));}
  /* top mat, side bars, hooks of the bottom bars */float ct=(float)(inp.Cover/1000*sc);using(var tp=new Pen(Color.FromArgb(200,Steel),1.2f)){g.DrawLine(tp,x0+ct,top+ct,x0+w-ct,top+ct);if(res.Hooked){}}
  if(res.SideBars)using(var b=new SolidBrush(Steel))for(int i=1;i<=res.SideCount;i++){float y=top+ct+(hh-2*ct)*i/(float)(res.SideCount+1);g.FillEllipse(b,x0+ct-2,y-2,4,4);g.FillEllipse(b,x0+w-ct-2,y-2,4,4);}
  using(var f=Fnt(fs))g.DrawString(res.BarsTop+"-Ø"+F(inp.TopBar)+" @ "+F(res.SpacingTop)+" top, each way"+(res.SideBars?"; side bars "+F(res.SideCount,"0")+"-Ø"+F(inp.SideBar)+" each face":"")+(res.Hooked?"; bottom bars with 90° hooks":""),f,new SolidBrush(Steel),x0+ct+4,top+ct+2);
  Dim(g,new PointF(x0+w+16,top),new PointF(x0+w+16,top+hh),"h = "+F(res.H*1000),fs,true);Dim(g,new PointF(x0+w+34,top),new PointF(x0+w+34,top+hh-cv),"d = "+F(res.D*1000),fs,true,Steel);
  using(var f=Fnt(fs))using(var br=new SolidBrush(Ink)){g.DrawString("Pile Ø"+F(res.Pile.D)+", L = "+F(res.Pile.L,"0.0")+" m, embedded "+F(inp.Embed)+" mm"+(res.Pile.Bars!=""?"; "+res.Pile.Bars+", "+res.Pile.Spiral:""),f,br,x0,bot+4);g.DrawString(res.BarsX+"-Ø"+F(inp.Bar)+" @ "+F(res.SpacingX)+" bottom (along X)",f,new SolidBrush(Steel),x0+(float)(inp.Cover/1000*sc)+4,top+hh-cv-g.MeasureString("X",f).Height-2);}}
 /* 3D: cap, piles and column, yaw / pitch in degrees (drag to turn in the app) */
 internal static void Iso(Graphics g,RectangleF r,PileCapInput inp,PileCapResult res,double yaw,double pitch,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;if(res==null)return;
  double cy=Math.Cos(yaw*Math.PI/180),sy=Math.Sin(yaw*Math.PI/180),cp=Math.Cos(pitch*Math.PI/180),sp=Math.Sin(pitch*Math.PI/180);double show=Math.Min(res.Pile.L,Math.Max(2,res.H*3));
  double ext=Math.Max(res.Lx,res.Lz)*0.9+show*0.6;float sc=(float)(Math.Min(r.Width/(Math.Max(res.Lx,res.Lz)*1.9),r.Height/(Math.Max(res.Lx,res.Lz)*0.9+show+Math.Max(1,res.H)+0.6)));float ox=r.X+r.Width/2,oy=r.Y+(float)((Math.Max(1,res.H)+Math.Max(res.Lx,res.Lz)*0.35+0.3)*sc);
  Func<double,double,double,PointF> P=(x,y,z)=>{double X=x*cy-z*sy,Z=x*sy+z*cy;return new PointF(ox+(float)(X*sc),oy-(float)((y*cp-Z*sp)*sc));};
  Func<double,double,double,double> Depth=(x,y,z)=>{double Z=x*sy+z*cy;return Z*cp+y*sp;};
  var faces=new List<Tuple<double,PointF[],Color>>();
  Action<double,double,double,double,double,double,Color> Box=(x0,x1,y0,y1,z0,z1,c)=>{var v=new[]{new[]{x0,y0,z0},new[]{x1,y0,z0},new[]{x1,y0,z1},new[]{x0,y0,z1},new[]{x0,y1,z0},new[]{x1,y1,z0},new[]{x1,y1,z1},new[]{x0,y1,z1}};
   int[][] fc={new[]{0,1,2,3},new[]{4,5,6,7},new[]{0,1,5,4},new[]{1,2,6,5},new[]{2,3,7,6},new[]{3,0,4,7}};double[] shade={0.75,1.0,0.85,0.7,0.8,0.9};
   for(int i=0;i<6;i++){var pts=fc[i].Select(k=>P(v[k][0],v[k][1],v[k][2])).ToArray();double dep=fc[i].Average(k=>Depth(v[k][0],v[k][1],v[k][2]));var cc=Color.FromArgb((int)(c.R*shade[i]),(int)(c.G*shade[i]),(int)(c.B*shade[i]));faces.Add(Tuple.Create(dep,pts,cc));}};
  double H=res.H;Box(-res.Lx/2,res.Lx/2,-H,0,-res.Lz/2,res.Lz/2,Color.FromArgb(214,218,224));
  double cxm=inp.ColumnX/1000,czm=inp.ColumnZ/1000;Box(res.Ex-cxm/2,res.Ex+cxm/2,0,Math.Max(1,H),res.Ez-czm/2,res.Ez+czm/2,Color.FromArgb(150,156,166));
  double R=res.Pile.D/2000;foreach(var q in res.Layout){int seg=14;for(int i=0;i<seg;i++){double a0=2*Math.PI*i/seg,a1=2*Math.PI*(i+1)/seg;var pts=new[]{P(q.X+R*Math.Cos(a0),-H+inp.Embed/1000,q.Z+R*Math.Sin(a0)),P(q.X+R*Math.Cos(a1),-H+inp.Embed/1000,q.Z+R*Math.Sin(a1)),P(q.X+R*Math.Cos(a1),-H-show,q.Z+R*Math.Sin(a1)),P(q.X+R*Math.Cos(a0),-H-show,q.Z+R*Math.Sin(a0))};
    double am=(a0+a1)/2;double dep=Depth(q.X+R*Math.Cos(am),-H-show/2,q.Z+R*Math.Sin(am));double lit=0.7+0.3*Math.Cos(am-yaw*Math.PI/180);faces.Add(Tuple.Create(dep-0.0001,pts,Color.FromArgb((int)(180*lit),(int)(184*lit),(int)(190*lit))));}}
  foreach(var fce in faces.OrderBy(t=>t.Item1)){using(var b=new SolidBrush(fce.Item3))g.FillPolygon(b,fce.Item2);using(var p=new Pen(Color.FromArgb(90,34,40,49),0.6f))g.DrawPolygon(p,fce.Item2);}
  using(var f=Fnt(fs,true)){foreach(var q in res.Layout){var c=P(q.X,-H-show,q.Z);g.DrawString("P"+q.No,f,Brushes.Black,c.X-8,c.Y+2);}
   var o=P(0,0,0);using(var ap=new Pen(Steel,1.4f){EndCap=LineCap.ArrowAnchor}){var xa=P(res.Lx/2+0.5,0,0);var za=P(0,0,res.Lz/2+0.5);g.DrawLine(ap,P(res.Lx/2,0,0),xa);g.DrawLine(ap,P(0,0,res.Lz/2),za);g.DrawString("X",f,Brushes.DarkRed,xa);g.DrawString("Z",f,Brushes.DarkRed,za);}}}
 /* pile loads of the governing service combination (bars) with the allowable compression / tension */
 internal static void Loads(Graphics g,RectangleF r,PileCapInput inp,PileCapResult res,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;if(res==null||res.PileLoads.Count==0)return;
  var svc=inp.Loads.Where(l=>!l.Factored).ToList();int gi=svc.IndexOf(res.GovMax);if(gi<0)gi=0;var v=res.PileLoads[gi];double top=Math.Max(res.Pile.Compression,v.Max())*1.1,bot=Math.Min(0,Math.Min(-res.Pile.Tension,v.Min())*1.1);
  float x0=r.X+50,w=r.Width-70,y0=r.Y+16,hgt=r.Height-40;Func<double,float> Y=q=>y0+(float)((top-q)/(top-bot))*hgt;float bw=w/v.Length*0.6f;
  using(var f=Fnt(fs))using(var fb=Fnt(fs,true)){g.DrawString("Pile loads, "+res.GovMax.Case+" "+res.GovMax.Title,fb,Brushes.Black,r.X,r.Y);
   using(var p=new Pen(Muted,0.8f))g.DrawLine(p,x0,Y(0),x0+w,Y(0));using(var p=new Pen(Crit,1.2f){DashStyle=DashStyle.Dash}){g.DrawLine(p,x0,Y(res.Pile.Compression),x0+w,Y(res.Pile.Compression));g.DrawString("allowable "+F(res.Pile.Compression)+" kN",f,new SolidBrush(Crit),x0+w-130,Y(res.Pile.Compression)-14);
    if(bot<0){g.DrawLine(p,x0,Y(-res.Pile.Tension),x0+w,Y(-res.Pile.Tension));g.DrawString("tension "+F(res.Pile.Tension)+" kN",f,new SolidBrush(Crit),x0+w-130,Y(-res.Pile.Tension)+2);}}
   for(int i=0;i<v.Length;i++){float x=x0+w*(i+0.5f)/v.Length-bw/2;float ya=Y(Math.Max(0,v[i])),yb=Y(Math.Min(0,v[i]));using(var b=new SolidBrush(v[i]>res.Pile.Compression||-v[i]>res.Pile.Tension?Color.FromArgb(220,90,70):Color.FromArgb(70,130,170)))g.FillRectangle(b,x,ya,bw,Math.Max(1,yb-ya));
    g.DrawString("P"+(i+1),fb,Brushes.Black,x,r.Bottom-20);g.DrawString(F(v[i]),f,Brushes.Black,x,ya-13);}}}
}
}
