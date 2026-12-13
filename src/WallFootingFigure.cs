using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the section of a wall footing type, drawn from the values being edited (owner, 13 December 2026: "lagyan mo ng figure na kagaya niyan
   para iedit yung standard"; "mamimili kung ano ang kamukha niyan thickened slab or yan nakabaon na wall footing"; "bat tatlo yung
   thickened slab"): the embedded CHB wall footing (exterior), or the thickened slab (interior) - the slab thickened down to a flat bottom
   with 45° sides on a gravel bed, the bars across bent up the sides and run on into the slab */
class WallFootingFigure:Control {
 internal const string Embedded="Embedded wall footing (exterior)",Thickened="Thickened slab (interior)";
 internal static readonly string[] Styles={Embedded,Thickened};
 public string Style=Embedded,XMode="Number of bars",YMode="Spacing (mm)";public double WidthMm=400,ThickMm=250,XValue=3,YValue=300,ExtMm=0,SlabMm=100;public int XDia=10,YDia=10;
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 public WallFootingFigure(){DoubleBuffered=true;SetStyle(ControlStyles.ResizeRedraw,true);BackColor=Color.White;MinimumSize=new Size(260,300);}
 internal string AlongText{get{return XDia<=0?"":XMode=="Number of bars"?XValue.ToString("0",Ci)+"-Ø"+XDia+(Style==Thickened?" BARS (AS SHOWN)":" BOTT. BARS"):"Ø"+XDia+" BARS @ "+XValue.ToString("0",Ci)+" (ALONG)";}}
 internal string AcrossText{get{return YDia<=0?"":YMode=="Number of bars"?YValue.ToString("0",Ci)+"-Ø"+YDia+" BARS ACROSS / m":"Ø"+YDia+" BOTT. BARS @ "+YValue.ToString("0",Ci)+" O.C.";}}
 static void Dim(Graphics g,Pen p,Font f,Brush b,float x1,float x2,float y,string text){g.DrawLine(p,x1,y,x2,y);g.DrawLine(p,x1,y-4,x1,y+4);g.DrawLine(p,x2,y-4,x2,y+4);g.DrawString(text,f,b,(x1+x2)/2,y+2,new StringFormat{Alignment=StringAlignment.Center});}
 static void VDim(Graphics g,Pen p,Font f,Brush b,float x,float y1,float y2,string text){g.DrawLine(p,x,y1,x,y2);g.DrawLine(p,x-4,y1,x+4,y1);g.DrawLine(p,x-4,y2,x+4,y2);var st=g.Save();g.TranslateTransform(x-14,(y1+y2)/2);g.RotateTransform(-90);g.DrawString(text,f,b,0,0,new StringFormat{Alignment=StringAlignment.Center});g.Restore(st);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  using(var font=new Font("Segoe UI",8f))using(var bold=new Font("Segoe UI",8f,FontStyle.Bold))using(var ink=new Pen(Color.FromArgb(40,40,40),1.4f))using(var thin=new Pen(Color.FromArgb(120,120,120),1f))using(var bar=new Pen(Color.FromArgb(200,40,40),1.8f))using(var hatch=new HatchBrush(HatchStyle.LargeGrid,Color.FromArgb(185,185,185),Color.White))using(var text=new SolidBrush(Color.FromArgb(30,30,30))){
   bool thick=Style==Thickened;float W=Width,H=Height;double w=Math.Max(100,WidthMm),t=Math.Max(100,ThickMm),ts=thick?Math.Max(50,Math.Min(SlabMm,t-25)):0,d=t-ts,ext=Math.Max(0,ExtMm);
   double span=thick?w+2*d+2*ext+200:w;float s=(float)Math.Min(W*(thick?0.92:0.5)/span,H*(thick?0.3:0.42)/t);
   float fw=(float)(w*s),ft=(float)(t*s),cx=W*(thick?0.5f:0.32f),bottom=H*(thick?0.62f:0.74f),top=bottom-ft,cov=(float)(75*s),chb=Math.Max(10,(float)(150*s));
   g.DrawString(Style.ToUpperInvariant(),bold,text,W-6,6,new StringFormat{Alignment=StringAlignment.Far});
   /* gravel bed under the bottom width */float gb=(float)(100*s);g.FillRectangle(hatch,cx-fw/2,bottom,fw,gb);g.DrawRectangle(thin,cx-fw/2,bottom,fw,gb);
   float lx;var pts=new PointF[0];
   if(thick){float sb=top+(float)(ts*s),run=(float)(d*s),left=6,right=W-6;lx=W*0.62f;
    pts=new[]{new PointF(left,top),new PointF(right,top),new PointF(right,sb),new PointF(cx+fw/2+run,sb),new PointF(cx+fw/2,bottom),new PointF(cx-fw/2,bottom),new PointF(cx-fw/2-run,sb),new PointF(left,sb)};
    g.FillPolygon(Brushes.Gainsboro,pts);g.DrawPolygon(ink,pts);g.DrawString("FIN. FLR. LVL.",font,text,left,top-16);
    /* bars across: bottom, up the 45° sides, then the extension in the slab */float by=bottom-cov,slabBar=sb-cov*0.6f,ex=(float)(ext*s);
    float up=by-slabBar;var path=new[]{new PointF(cx-fw/2-up-ex,slabBar),new PointF(cx-fw/2-up,slabBar),new PointF(cx-fw/2+cov*0.4f,by),new PointF(cx+fw/2-cov*0.4f,by),new PointF(cx+fw/2+up,slabBar),new PointF(cx+fw/2+up+ex,slabBar)};g.DrawLines(bar,path);
    /* slab bars run on through the thickening */using(var sl=new Pen(Color.Firebrick,1.2f))g.DrawLine(sl,cx-fw/2-up-ex-20,slabBar,cx+fw/2+up+ex+20,slabBar);
    /* bars along, as shown: top row in the upper bends and under the wall, bottom row in the lower bends and the middle */int n=XMode=="Number of bars"?Math.Max(1,Math.Min(12,(int)Math.Round(XValue))):6;
    int nt=(n+1)/2,nb=n-nt;float tx0=cx-fw/2-up+3,tx1=cx+fw/2+up-3,bx0=cx-fw/2+cov*0.4f+3,bx1=cx+fw/2-cov*0.4f-3;PointF lead=new PointF(bx1,by-4);
    for(int i=0;i<nt;i++){float x=nt==1?cx:tx0+i*(tx1-tx0)/(nt-1);g.FillEllipse(Brushes.Firebrick,x-3,slabBar+1,6,6);}
    for(int i=0;i<nb;i++){float x=nb==1?cx:bx0+i*(bx1-bx0)/(nb-1);g.FillEllipse(Brushes.Firebrick,x-3,by-7,6,6);if(i==0)lead=new PointF(x,by-4);}
    /* the extension, dimensioned above the slab */if(ext>0)Dim(g,thin,font,text,cx-fw/2-up-ex,cx-fw/2-up,top-30,ext.ToString("0",Ci)+" (TYP.)");
    VDim(g,thin,font,text,Math.Max(30,cx-fw/2-run-16),top,bottom,t.ToString("0",Ci));
    float ly=bottom+gb+40;g.DrawLine(thin,cx+fw/4,by,cx+fw/2+40,ly+6);g.DrawString(AcrossText,font,text,new RectangleF(cx+fw/2+44,ly,W-cx-fw/2-48,32));
    g.DrawLine(thin,lead.X,lead.Y,cx-fw/2-60,ly+6);g.DrawString(AlongText,font,text,new RectangleF(6,ly,cx-fw/2-66,32),new StringFormat{Alignment=StringAlignment.Far});}
   else{lx=Math.Max(W*0.64f,cx+fw/2+20);g.FillRectangle(Brushes.Gainsboro,cx-fw/2,top,fw,ft);g.DrawRectangle(ink,cx-fw/2,top,fw,ft);float ngl=top-Math.Max(24,(float)(350*s));
    using(var dash=new Pen(Color.FromArgb(120,120,120),1f){DashStyle=DashStyle.Dash})g.DrawLine(dash,6,ngl,lx-10,ngl);g.DrawString("NAT. GRD. LVL.",font,text,8,ngl-16);
    float by=bottom-cov;g.DrawLine(bar,cx-fw/2+cov*0.5f,by,cx+fw/2-cov*0.5f,by);
    int n=XMode=="Number of bars"?Math.Max(1,Math.Min(12,(int)Math.Round(XValue))):Math.Max(2,Math.Min(12,(int)Math.Floor((w-150)/Math.Max(50,XValue))+1));
    for(int i=0;i<n;i++){float x=n==1?cx:cx-fw/2+cov*0.6f+i*(fw-cov*1.2f)/(n-1);g.FillEllipse(Brushes.Firebrick,x-3,by-8,6,6);}
    VDim(g,thin,font,text,Math.Max(30,cx-fw/2-16),top,bottom,t.ToString("0",Ci));
    g.DrawLine(thin,cx+fw/2-6,by,lx-4,by+14);g.DrawString(AcrossText,font,text,new RectangleF(lx,by+6,W-lx-4,32));
    g.DrawLine(thin,cx+fw/2-10,by-5,lx-4,by-26);g.DrawString(AlongText,font,text,new RectangleF(lx,by-38,W-lx-4,32));}
   /* CHB wall and its dowel, hooked into the footing */float wb=thick?top:top;g.FillRectangle(Brushes.WhiteSmoke,cx-chb/2,8,chb,wb-8);g.DrawRectangle(ink,cx-chb/2,8,chb,wb-8);
   float hy=bottom-cov-4;g.DrawLine(bar,cx,24,cx,hy);g.DrawLine(bar,cx,hy,cx+fw*0.3f,hy);
   g.DrawString("DOWEL TO MATCH CHB VERT. BARS",font,text,new RectangleF(lx,top-110,W-lx-4,32));g.DrawLine(thin,cx+2,top-90,lx-4,top-100);
   Dim(g,thin,font,text,cx-fw/2,cx+fw/2,bottom+gb+14,w.ToString("0",Ci));}}
}
}
