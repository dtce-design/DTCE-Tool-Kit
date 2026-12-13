using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the section of a wall footing type, drawn from the values being edited (owner, 13 December 2026: "lagyan mo ng figure na kagaya niyan
   para iedit yung standard"; "mamimili kung ano ang kamukha niyan thickened slab or yan nakabaon na wall footing"; "bat tatlo yung
   thickened slab"): the embedded CHB wall footing (exterior), or the thickened slab (interior) - the slab thickened down to a flat bottom
   with 45° sides on a gravel bed, the bars across bent up the sides and run on into the slab */
class WallFootingFigure:Control {
 internal const string Embedded="Embedded wall footing (exterior)",Thickened="Thickened slab (interior)";
 internal static readonly string[] Styles={Embedded,Thickened};
 public string Style=Embedded,XMode="Number of bars",YMode="Spacing (mm)";public double WidthMm=400,ThickMm=250,XValue=3,YValue=300,ExtMm=0,SlabMm=100,CoverMm=75,ChbMm=150,ChbExtraMm=0,EmbedMm=600;public bool ChbBelow;public int XDia=10,YDia=10;
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 public WallFootingFigure(){DoubleBuffered=true;SetStyle(ControlStyles.ResizeRedraw,true);BackColor=Color.White;MinimumSize=new Size(260,300);}
 internal string AlongText{get{return XDia<=0?"":XMode=="Number of bars"?XValue.ToString("0",Ci)+"-Ø"+XDia+(Style==Thickened?" BARS (AS SHOWN)":" BOTT. BARS"):"Ø"+XDia+" BARS @ "+XValue.ToString("0",Ci)+" (ALONG)";}}
 internal string AcrossText{get{return YDia<=0?"":YMode=="Number of bars"?YValue.ToString("0",Ci)+"-Ø"+YDia+" BARS ACROSS / m":"Ø"+YDia+" BOTT. BARS @ "+YValue.ToString("0",Ci)+" O.C.";}}
 static void Dim(Graphics g,Pen p,Font f,Brush b,float x1,float x2,float y,string text){g.DrawLine(p,x1,y,x2,y);g.DrawLine(p,x1,y-4,x1,y+4);g.DrawLine(p,x2,y-4,x2,y+4);g.DrawString(text,f,b,(x1+x2)/2,y+2,new StringFormat{Alignment=StringAlignment.Center});}
 static void VDim(Graphics g,Pen p,Font f,Brush b,float x,float y1,float y2,string text){g.DrawLine(p,x,y1,x,y2);g.DrawLine(p,x-4,y1,x+4,y1);g.DrawLine(p,x-4,y2,x+4,y2);var st=g.Save();g.TranslateTransform(x-14,(y1+y2)/2);g.RotateTransform(-90);g.DrawString(text,f,b,0,0,new StringFormat{Alignment=StringAlignment.Center});g.Restore(st);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  using(var font=new Font("Segoe UI",8f))using(var bold=new Font("Segoe UI",8f,FontStyle.Bold))using(var ink=new Pen(Color.FromArgb(40,40,40),1.4f))using(var thin=new Pen(Color.FromArgb(120,120,120),1f))using(var bar=new Pen(Color.FromArgb(200,40,40),1.8f))using(var hatch=new HatchBrush(HatchStyle.LargeGrid,Color.FromArgb(185,185,185),Color.White))using(var text=new SolidBrush(Color.FromArgb(30,30,30))){
   bool thick=Style==Thickened;float W=Width,H=Height;double w=Math.Max(100,WidthMm),t=Math.Max(100,ThickMm),ts=thick?Math.Max(50,Math.Min(SlabMm,t-25)):0,d=t-ts,ext=Math.Max(0,ExtMm);
   double span=thick?w+2*d+2*ext+260:w;float s=thick?(float)Math.Min(W*0.66/span,H*0.36/t):(float)Math.Min(W*0.42/span,(H*0.74-56)/(Math.Max(EmbedMm,t+50)+(ChbBelow?Math.Max(0,ChbExtraMm):0)+120));
   float fw=(float)(w*s),ft=(float)(t*s),cx=W*(thick?0.4f:0.36f),bottom=H*(thick?0.62f:0.74f),top=bottom-ft,cov=(float)(75*s),chb=Math.Max(8,(float)((thick?100:ChbMm)*s));
   g.DrawString(Style.ToUpperInvariant(),bold,text,W-6,6,new StringFormat{Alignment=StringAlignment.Far});
   float gb=(float)(100*s);if(!thick){/* gravel bed under the bottom width */g.FillRectangle(hatch,cx-fw/2,bottom,fw,gb);g.DrawRectangle(thin,cx-fw/2,bottom,fw,gb);}
   float lx;var pts=new PointF[0];
   if(thick){/* the owner's detail (13 December 2026): slab on fill thickened under the wall, 45° sides, 100 well-compacted gravel fill following
      the shape, bars across bent to the thickening, bars along as shown, dowel 200 above the floor */
    float sb=top+(float)(ts*s),run=(float)(d*s),ex0=(float)(ext*s),left=Math.Max(40,cx-fw/2-run-ex0-24),right=cx+fw/2+run+ex0+24;lx=right+10;
    pts=new[]{new PointF(left,top),new PointF(right,top),new PointF(right,sb),new PointF(cx+fw/2+run,sb),new PointF(cx+fw/2,bottom),new PointF(cx-fw/2,bottom),new PointF(cx-fw/2-run,sb),new PointF(left,sb)};
    var fill=new[]{new PointF(left,sb),new PointF(cx-fw/2-run,sb),new PointF(cx-fw/2,bottom),new PointF(cx+fw/2,bottom),new PointF(cx+fw/2+run,sb),new PointF(right,sb),new PointF(right,sb+gb),new PointF(cx+fw/2+run+gb*0.414f,sb+gb),new PointF(cx+fw/2+gb*0.414f,bottom+gb),new PointF(cx-fw/2-gb*0.414f,bottom+gb),new PointF(cx-fw/2-run-gb*0.414f,sb+gb),new PointF(left,sb+gb)};
    using(var gr=new HatchBrush(HatchStyle.Sphere,Color.FromArgb(170,170,170),Color.White))g.FillPolygon(gr,fill);g.DrawLines(thin,new[]{fill[11],fill[10],fill[9],fill[8],fill[7],fill[6]});
    g.FillPolygon(Brushes.Gainsboro,pts);g.DrawPolygon(ink,pts);g.DrawString("FFL",font,text,left-30,top-16);
    /* bars across: bottom, up the 45° sides, then the extension in the slab */float c=Math.Min(cov,(float)(d*s)*0.35f),by=bottom-c,slabBar=sb-Math.Min(cov*0.6f,(float)(ts*s)*0.45f),ex=(float)(ext*s);
    float up=by-slabBar;var path=new[]{new PointF(cx-fw/2-up-ex,slabBar),new PointF(cx-fw/2-up,slabBar),new PointF(cx-fw/2+c*0.4f,by),new PointF(cx+fw/2-c*0.4f,by),new PointF(cx+fw/2+up,slabBar),new PointF(cx+fw/2+up+ex,slabBar)};g.DrawLines(bar,path);
    /* slab bars (owner: not in the footing computation; they belong to the slab estimate) drawn dashed */using(var sl=new Pen(Color.FromArgb(210,150,150),1f){DashStyle=DashStyle.Dash})g.DrawLine(sl,left+4,top+(sb-top)*0.35f,right-4,top+(sb-top)*0.35f);g.DrawString("slab bars (slab estimate)",font,Brushes.Gray,left+2,top-15+0f,new StringFormat());
    /* bars along, as shown: top row in the upper bends and under the wall, bottom row in the lower bends */int n=XMode=="Number of bars"?Math.Max(1,Math.Min(12,(int)Math.Round(XValue))):5;
    int nt=(n+1)/2,nb=n-nt;float tx0=cx-fw/2-up+3,tx1=cx+fw/2+up-3,bx0=cx-fw/2+c*0.4f+3,bx1=cx+fw/2-c*0.4f-3;PointF lead=new PointF(cx,slabBar+4);
    for(int i=0;i<nt;i++){float x=nt==1?cx:tx0+i*(tx1-tx0)/(nt-1);g.FillEllipse(Brushes.Firebrick,x-3,slabBar+1,6,6);}
    for(int i=0;i<nb;i++){float x=nb==1?cx:bx0+i*(bx1-bx0)/(nb-1);g.FillEllipse(Brushes.Firebrick,x-3,by-7,6,6);}
    /* the extension, dimensioned above the slab */if(ext>0)Dim(g,thin,font,text,cx+fw/2+up,cx+fw/2+up+ex,top-14,ext.ToString("0",Ci)+" (TYP.)");
    float vx=left-14;VDim(g,thin,font,text,vx,top,sb,ts.ToString("0",Ci));VDim(g,thin,font,text,vx,sb,bottom,d.ToString("0",Ci));VDim(g,thin,font,text,vx,bottom,bottom+gb,"100");
    using(var ext2=new Pen(Color.FromArgb(170,170,170),0.8f)){g.DrawLine(ext2,vx-4,sb,cx-fw/2-run,sb);g.DrawLine(ext2,vx-4,bottom,cx-fw/2,bottom);g.DrawLine(ext2,vx-4,bottom+gb,cx-fw/2-gb*0.414f,bottom+gb);}
    float dy=bottom+gb+16;Dim(g,thin,font,text,cx-fw/2-run,cx-fw/2,dy,d.ToString("0",Ci));Dim(g,thin,font,text,cx-fw/2,cx+fw/2,dy,w.ToString("0",Ci));Dim(g,thin,font,text,cx+fw/2,cx+fw/2+run,dy,d.ToString("0",Ci));
    float rx=right+12,tw=W-rx-4;
    g.DrawLine(thin,cx+fw/2+up*0.5f,(by+slabBar)/2,rx-4,sb+6);g.DrawString(AcrossText,font,text,new RectangleF(rx,sb,tw,44));
    g.DrawLine(thin,cx+fw/2,bottom+gb*0.6f,rx-4,bottom+gb+4);g.DrawString("100 THK. WELL-COMPACTED GRAVEL FILL",font,text,new RectangleF(rx,bottom+gb-4,tw,44));
    /* cut length of the bars across: it follows the slab thickness, the thickening depth, the bottom width and the 300 extension */
    double cut=w-2*CoverMm+2*Math.Sqrt(2)*d+2*ext;g.DrawString("Cut length of the bars across = b - 2c + 2√2·d + 2×ext\n= "+w.ToString("0",Ci)+" - 2×"+CoverMm.ToString("0",Ci)+" + 2√2×"+d.ToString("0",Ci)+" + 2×"+ext.ToString("0",Ci)+" = "+cut.ToString("0",Ci)+" mm   (d = "+t.ToString("0",Ci)+" - slab "+ts.ToString("0",Ci)+")",font,text,new RectangleF(6,dy+22,W-12,40));
    g.DrawLine(thin,lead.X,lead.Y,rx-4,top-40);g.DrawString(AlongText,font,text,new RectangleF(rx,top-48,tw,44));}
   else{lx=Math.Max(W*0.64f,cx+fw/2+20);g.FillRectangle(Brushes.Gainsboro,cx-fw/2,top,fw,ft);g.DrawRectangle(ink,cx-fw/2,top,fw,ft);float ngl=Math.Max(40+(ChbBelow&&ChbExtraMm>0?(float)(ChbExtraMm*s):0),bottom-(float)(Math.Max(EmbedMm,t+50)*s));
    using(var dash=new Pen(Color.FromArgb(120,120,120),1f){DashStyle=DashStyle.Dash})g.DrawLine(dash,6,ngl,lx-10,ngl);g.DrawString("NAT. GRD. LVL.",font,text,8,ngl-16);VDim(g,thin,font,text,Math.Max(24,cx-fw/2-48),ngl,bottom,EmbedMm.ToString("0",Ci)+" (MIN.)");
    /* CHB from the footing top: excavation depth - gravel - lean - footing + additional height (the depth is on each row) */
    if(ChbBelow){VDim(g,thin,font,text,cx+chb/2+16,ngl,top,(EmbedMm-t).ToString("0",Ci));if(ChbExtraMm>0){float ffl=ngl-(float)(ChbExtraMm*s);using(var dash=new Pen(Color.FromArgb(120,120,120),1f){DashStyle=DashStyle.Dash})g.DrawLine(dash,6,ffl,lx-10,ffl);g.DrawString("FFL (ADDITIONAL HEIGHT)",font,text,8,ffl-16);VDim(g,thin,font,text,cx+chb/2+16,ffl,ngl,ChbExtraMm.ToString("0",Ci));}g.DrawString("CHB "+ChbMm.ToString("0",Ci)+" INCLUDED: FOOTING TOP TO GROUND"+(ChbExtraMm>0?" + "+ChbExtraMm.ToString("0",Ci)+" ADDITIONAL":""),font,text,new RectangleF(lx,ngl-40,W-lx-4,32));}
    float by=bottom-cov,hx0=cx-fw/2+cov*0.5f,hx1=cx+fw/2-cov*0.5f,hkMm=(float)Math.Max(0,Math.Min(ext,t-2*CoverMm)),hk=(float)(hkMm*s);
    /* bars across with 90° hooks up at both ends (leg = the hook input, 12db by default) */if(hk>0)g.DrawLines(bar,new[]{new PointF(hx0,by-hk),new PointF(hx0,by),new PointF(hx1,by),new PointF(hx1,by-hk)});else g.DrawLine(bar,hx0,by,hx1,by);
    if(hkMm>0){VDim(g,thin,font,text,hx1-10,by-hk,by,hkMm.ToString("0",Ci));}
    double cutE=w-2*CoverMm+2*hkMm;g.DrawString("Cut length of the bars across = b - 2c + 2×hook\n= "+w.ToString("0",Ci)+" - 2×"+CoverMm.ToString("0",Ci)+" + 2×"+hkMm.ToString("0",Ci)+" = "+cutE.ToString("0",Ci)+" mm"+(ext>hkMm+0.5?"   (hook "+ext.ToString("0",Ci)+" does not fit: T - 2c = "+hkMm.ToString("0",Ci)+")":""),font,text,new RectangleF(6,bottom+gb+34,W-12,40));
    int n=XMode=="Number of bars"?Math.Max(1,Math.Min(12,(int)Math.Round(XValue))):Math.Max(2,Math.Min(12,(int)Math.Floor((w-150)/Math.Max(50,XValue))+1));
    for(int i=0;i<n;i++){float x=n==1?cx:cx-fw/2+cov*0.6f+i*(fw-cov*1.2f)/(n-1);g.FillEllipse(Brushes.Firebrick,x-3,by-8,6,6);}
    VDim(g,thin,font,text,Math.Max(30,cx-fw/2-16),top,bottom,t.ToString("0",Ci));
    g.DrawLine(thin,cx+fw/2-6,by,lx-4,by+14);g.DrawString(AcrossText,font,text,new RectangleF(lx,by+6,W-lx-4,32));
    g.DrawLine(thin,cx+fw/2-10,by-5,lx-4,by-26);g.DrawString(AlongText,font,text,new RectangleF(lx,by-38,W-lx-4,32));}
   /* CHB wall and its dowel, hooked into the footing */float wb=thick?top:top;g.FillRectangle(Brushes.WhiteSmoke,cx-chb/2,8,chb,wb-8);g.DrawRectangle(ink,cx-chb/2,8,chb,wb-8);
   if(thick){float c=Math.Min(cov,(float)(d*s)*0.35f),hy=bottom-c-4,dt=top-(float)(200*s);g.DrawLine(bar,cx,dt,cx,hy);g.DrawLine(bar,cx,hy,cx+fw*0.3f,hy);
    VDim(g,thin,font,text,cx-chb/2-12,dt,top,"200");g.DrawString("DOWEL TO MATCH CHB VERT. BARS",font,text,new RectangleF(lx,dt-40,W-lx-4,32));g.DrawLine(thin,cx+1,dt+6,lx-4,dt-30);}
   else{float hy=bottom-cov-4;g.DrawLine(bar,cx,24,cx,hy);g.DrawLine(bar,cx,hy,cx+fw*0.3f,hy);
    g.DrawString("DOWEL TO MATCH CHB VERT. BARS",font,text,new RectangleF(lx,top-46,W-lx-4,32));g.DrawLine(thin,cx+2,top-24,lx-4,top-38);
    Dim(g,thin,font,text,cx-fw/2,cx+fw/2,bottom+gb+14,w.ToString("0",Ci));}}}
}
}
