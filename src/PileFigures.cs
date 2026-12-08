using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;
namespace BeamScheduleFormatter {
/* figures of the Pile Capacity report (owner, 29 November 2026: "complete design report, and yung mga cases na dapat mafigure isama na, yung depth
   niya etc."): the soil profile with the pile, the water table and the depths; and the allowable compression against the pile length (tip depth)
   for every diameter */
static class PileFigures {
 static string F(double v){return PileCapacity.F(v);}
 /* the same pile with another length */
 internal static PileInput WithLength(PileInput inp,double length){return new PileInput{Type=inp.Type,Diameters=inp.Diameters,Length=length,CutOff=inp.CutOff,WaterTable=inp.WaterTable,Layers=inp.Layers,FsCompression=inp.FsCompression,FsTension=inp.FsTension,FsLateral=inp.FsLateral,Fc=inp.Fc,Fy=inp.Fy,SteelRatio=inp.SteelRatio,ConcreteUnit=inp.ConcreteUnit,Fpc=inp.Fpc,Zone4=inp.Zone4,FixedHead=inp.FixedHead,HeadEccentricity=inp.HeadEccentricity};}
 /* pile lengths for the "capacity by length" table and curves: 1 m steps from 3 m (or less) to the bottom of the borehole */
 internal static List<double> Lengths(PileInput inp){var list=new List<double>();if(inp.Layers.Count==0)return list;double max=inp.Layers.Last().Bottom-inp.CutOff;for(double L=Math.Min(3,Math.Floor(max));L<=max+1e-9;L+=1)if(L>0)list.Add(Math.Round(L,3));
  if(inp.Length>0&&!list.Any(x=>Math.Abs(x-inp.Length)<1e-6))list.Add(inp.Length);list.Sort();return list;}
 /* section of a pile with its bars and spiral (owner, 2 December 2026: rebar of the pile) */
 internal static void Section(Graphics g,RectangleF r,PileResult res,PileInput inp,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;double Dm=res.D;float sc=(float)(Math.Min(r.Width*0.45,r.Height-30)/Dm);float cx=r.X+r.Width*0.27f,cy=r.Y+r.Height/2,R=(float)(Dm/2*sc);
  using(var b=new SolidBrush(Color.FromArgb(226,229,233)))g.FillEllipse(b,cx-R,cy-R,2*R,2*R);using(var p=new Pen(Color.FromArgb(34,40,49),1.2f))g.DrawEllipse(p,cx-R,cy-R,2*R,2*R);
  float c=(float)(inp.Cover*sc),dt=(float)Math.Max(1.2,res.SpiralDia*sc);float rs=R-c-dt/2;using(var p=new Pen(Color.FromArgb(40,110,160),dt))g.DrawEllipse(p,cx-rs,cy-rs,2*rs,2*rs);
  float db=(float)Math.Max(2,res.BarDia*sc),rb=R-c-dt-db/2;using(var b=new SolidBrush(Color.FromArgb(150,40,40)))for(int i=0;i<res.Bars;i++){double t=2*Math.PI*i/res.Bars-Math.PI/2;g.FillEllipse(b,cx+(float)(rb*Math.Cos(t))-db/2,cy+(float)(rb*Math.Sin(t))-db/2,db,db);}
  using(var p=new Pen(Color.Gray,0.8f)){g.DrawLine(p,cx-R,cy+R+8,cx+R,cy+R+8);g.DrawLine(p,cx-R,cy+R+4,cx-R,cy+R+12);g.DrawLine(p,cx+R,cy+R+4,cx+R,cy+R+12);}
  using(var f=ReportPaperScope.MakeFont(fs,FontStyle.Regular,GraphicsUnit.Point))using(var fb=ReportPaperScope.MakeFont(fs,FontStyle.Bold,GraphicsUnit.Point)){var sz=g.MeasureString("Ø "+F(Dm),f);g.DrawString("Ø "+F(Dm),f,Brushes.Black,cx-sz.Width/2,cy+R+10);
   float tx=r.X+r.Width*0.55f,ty=r.Y+10;g.DrawString("Main bars: "+res.MainBars+" (ρ = "+F(res.RhoL*100)+" %)",fb,new SolidBrush(Color.FromArgb(150,40,40)),tx,ty);
   g.DrawString("Spiral Ø"+F(res.SpiralDia)+" @ "+F(res.PitchTop)+(res.TopZone>0?" over the top "+F(res.TopZone)+" m":""),fb,new SolidBrush(Color.FromArgb(40,110,160)),tx,ty+18);
   g.DrawString("Spiral Ø"+F(res.SpiralDia)+" @ "+F(res.PitchRest)+" below",f,new SolidBrush(Color.FromArgb(40,110,160)),tx,ty+34);g.DrawString("Clear cover "+F(inp.Cover)+" mm; bars full length,",f,Brushes.Black,tx,ty+52);g.DrawString("developed into the pile cap",f,Brushes.Black,tx,ty+66);}}
 static Color SoilColor(PileLayer l,int i){return l.Clay?(i%2==0?Color.FromArgb(214,190,160):Color.FromArgb(200,172,140)):(i%2==0?Color.FromArgb(240,226,170):Color.FromArgb(232,214,150));}
 internal static void Profile(Graphics g,RectangleF r,PileInput inp,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;if(inp.Layers.Count==0)return;double bottom=inp.Layers.Last().Bottom;
  using(var font=ReportPaperScope.MakeFont(fs))using(var small=ReportPaperScope.MakeFont(fs*0.9f))using(var bold=ReportPaperScope.MakeFont(fs,FontStyle.Bold))using(var ink=new SolidBrush(Color.FromArgb(32,40,48)))using(var pen=new Pen(Color.FromArgb(90,90,90),1f)){
   float top=r.Top+fs*3.6f,h=r.Bottom-top-fs*1.8f,left=r.Left+fs*4.5f,colW=r.Width*0.40f;Func<double,float> y=z=>top+(float)(z/bottom)*h;
   g.DrawString("Soil profile and pile (not to horizontal scale)",bold,ink,r.Left,r.Top);g.DrawString("Depth (m)",small,ink,r.Left,r.Top+fs*1.8f);
   /* thin layers: a label is left out when it would touch the one above (owner, 8 December 2026) */
   float lastTxt=float.MinValue;for(int i=0;i<inp.Layers.Count;i++){var l=inp.Layers[i];var band=new RectangleF(left,y(l.Top),colW,y(l.Bottom)-y(l.Top));using(var b=new SolidBrush(SoilColor(l,i)))g.FillRectangle(b,band);g.DrawRectangle(pen,band.X,band.Y,band.Width,band.Height);
    string txt=l.Name+"  N = "+F(l.N)+"  γ = "+F(l.Gamma)+(l.Clay?"  cu = "+F(PileCapacity.CuOf(l))+" kPa":(double.IsNaN(l.Phi)?"":"  φ = "+F(l.Phi)+"°"));float ty=band.Top+Math.Max(0,band.Height/2-fs);if(ty-lastTxt>=fs*1.3f){g.DrawString(txt,small,ink,left+colW+fs,ty);lastTxt=ty;}}
   /* depth ticks */
   double step=bottom<=12?1:bottom<=30?2:5;for(double z=0;z<=bottom+1e-9;z+=step){float yy=y(z);g.DrawLine(pen,left-fs*0.6f,yy,left,yy);var s=F(z);var sz=g.MeasureString(s,small);g.DrawString(s,small,ink,left-fs*0.8f-sz.Width,yy-sz.Height/2);}
   /* ground water */
   if(!double.IsNaN(inp.WaterTable)&&inp.WaterTable<bottom){float yw=y(inp.WaterTable);using(var wp=new Pen(Color.FromArgb(30,110,200),1.6f){DashStyle=DashStyle.Dash})g.DrawLine(wp,left-fs,yw,left+colW,yw);using(var wb=new SolidBrush(Color.FromArgb(30,110,200)))g.DrawString("▽ GWT "+F(inp.WaterTable)+" m",small,wb,left+colW*0.62f,yw-fs*1.5f);}
   /* the pile */
   float pw=colW*0.16f,px=left+colW*0.30f;float y0=y(inp.CutOff),y1=y(Math.Min(bottom,inp.CutOff+inp.Length));using(var pb=new SolidBrush(Color.FromArgb(170,175,180)))g.FillRectangle(pb,px,y0,pw,y1-y0);using(var pp=new Pen(Color.FromArgb(40,40,40),1.4f))g.DrawRectangle(pp,px,y0,pw,y1-y0);
   using(var dp=new Pen(Color.FromArgb(150,30,30),1f)){float dx=px+pw+fs*0.8f;g.DrawLine(dp,dx,y0,dx,y1);g.DrawLine(dp,dx-fs*0.4f,y0,dx+fs*0.4f,y0);g.DrawLine(dp,dx-fs*0.4f,y1,dx+fs*0.4f,y1);
    using(var rb=new SolidBrush(Color.FromArgb(150,30,30))){g.DrawString("L = "+F(inp.Length)+" m",bold,rb,dx+fs*0.3f,(y0+y1)/2-fs);g.DrawString("cut-off "+F(inp.CutOff)+" m",small,rb,px-fs*0.2f-g.MeasureString("cut-off "+F(inp.CutOff)+" m",small).Width,y0-fs*0.6f);g.DrawString("tip "+F(inp.CutOff+inp.Length)+" m",small,rb,px-fs*0.2f-g.MeasureString("tip "+F(inp.CutOff+inp.Length)+" m",small).Width,y1-fs*0.6f);}}
   g.DrawString(inp.Type+", Ø "+string.Join(" / ",inp.Diameters.Select(d=>F(d)))+" mm",small,ink,left,r.Bottom-fs*1.4f);}}
 /* allowable compression against the tip depth, one curve per diameter */
 static readonly Color[] Palette={Color.FromArgb(31,119,180),Color.FromArgb(255,127,14),Color.FromArgb(44,160,44),Color.FromArgb(214,39,40),Color.FromArgb(148,103,189),Color.FromArgb(140,86,75),Color.FromArgb(227,119,194),Color.FromArgb(127,127,127),Color.FromArgb(188,189,34),Color.FromArgb(23,190,207)};
 internal static void Curves(Graphics g,RectangleF r,PileInput inp,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;var lengths=Lengths(inp);if(lengths.Count==0||inp.Diameters.Count==0)return;
  var data=inp.Diameters.Select(d=>lengths.Select(L=>PileCapacity.Single(WithLength(inp,L),d).Qa).ToList()).ToList();double qmax=Math.Max(1,data.SelectMany(x=>x).Max());double top=inp.CutOff+lengths.First(),bot=inp.CutOff+lengths.Last();
  using(var font=ReportPaperScope.MakeFont(fs))using(var small=ReportPaperScope.MakeFont(fs*0.9f))using(var bold=ReportPaperScope.MakeFont(fs,FontStyle.Bold))using(var ink=new SolidBrush(Color.FromArgb(32,40,48)))using(var grid=new Pen(Color.FromArgb(220,224,228),1f))using(var axis=new Pen(Color.FromArgb(90,90,90),1f)){
   float L0=r.Left+fs*4.5f,T0=r.Top+fs*2.4f,W=r.Width-fs*4.5f-fs*9,H=r.Bottom-T0-fs*2.6f;double niceMax=Nice(qmax);Func<double,float> x=q=>L0+(float)(q/niceMax)*W;Func<double,float> y=z=>T0+(float)((z-top)/Math.Max(1e-6,bot-top))*H;
   g.DrawString("Allowable compression Qa (kN) against the pile tip depth (m)",bold,ink,L0,r.Top);
   for(int i=0;i<=5;i++){double q=niceMax*i/5;g.DrawLine(grid,x(q),T0,x(q),T0+H);var s=F(q);var sz=g.MeasureString(s,small);g.DrawString(s,small,ink,x(q)-sz.Width/2,T0+H+fs*0.2f);}
   double step=(bot-top)<=12?1:(bot-top)<=30?2:5;for(double z=Math.Ceiling(top);z<=bot+1e-9;z+=step){g.DrawLine(grid,L0,y(z),L0+W,y(z));var s=F(z);var sz=g.MeasureString(s,small);g.DrawString(s,small,ink,L0-sz.Width-fs*0.3f,y(z)-sz.Height/2);}
   g.DrawRectangle(axis,L0,T0,W,H);g.DrawString("Qa (kN)",small,ink,L0+W/2-fs*2,T0+H+fs*1.3f);
   /* design tip */
   if(inp.Length>0){float yd=y(inp.CutOff+inp.Length);using(var dp=new Pen(Color.FromArgb(150,30,30),1.2f){DashStyle=DashStyle.Dash})g.DrawLine(dp,L0,yd,L0+W,yd);using(var rb=new SolidBrush(Color.FromArgb(150,30,30)))g.DrawString("design tip "+F(inp.CutOff+inp.Length)+" m",small,rb,L0+fs*0.3f,yd-fs*1.4f);}
   for(int k=0;k<data.Count;k++){var c=Palette[k%Palette.Length];using(var p=new Pen(c,1.8f)){var pts=lengths.Select((L,i)=>new PointF(x(data[k][i]),y(inp.CutOff+L))).ToArray();if(pts.Length>1)g.DrawLines(p,pts);}
    float ly=T0+k*fs*1.5f;using(var p=new Pen(c,2.4f))g.DrawLine(p,L0+W+fs*0.8f,ly+fs*0.6f,L0+W+fs*2.4f,ly+fs*0.6f);g.DrawString("Ø "+F(inp.Diameters[k])+" mm",small,ink,L0+W+fs*2.7f,ly);}}}
 /* one pile: unit skin friction per layer along the shaft and the end bearing at the tip */
 internal static void Friction(Graphics g,RectangleF r,PileResult res,float fs){g.SmoothingMode=SmoothingMode.AntiAlias;if(res.Layers.Count==0)return;double top=res.Layers.First().From,bot=res.Layers.Last().To,fmax=Nice(Math.Max(1,res.Layers.Max(l=>l.Fs))*1.15);
  using(var small=ReportPaperScope.MakeFont(fs*0.9f))using(var bold=ReportPaperScope.MakeFont(fs,FontStyle.Bold))using(var ink=new SolidBrush(Color.FromArgb(32,40,48)))using(var grid=new Pen(Color.FromArgb(220,224,228),1f))using(var axis=new Pen(Color.FromArgb(90,90,90),1f)){
   float L0=r.Left+fs*4.5f,T0=r.Top+fs*2.2f,W=r.Width*0.5f,H=r.Bottom-T0-fs*4.4f;Func<double,float> x=q=>L0+(float)(q/fmax)*W;Func<double,float> y=z=>T0+(float)((z-top)/Math.Max(1e-6,bot-top))*H;
   g.DrawString("Ø "+F(res.D)+" mm: unit skin friction fs (kPa) along the pile and the end bearing",bold,ink,L0,r.Top);
   for(int i=0;i<=4;i++){double q=fmax*i/4;g.DrawLine(grid,x(q),T0,x(q),T0+H);var s=F(q);var sz=g.MeasureString(s,small);g.DrawString(s,small,ink,x(q)-sz.Width/2,T0+H+fs*0.2f);}
   float lastL=float.MinValue,lastD=float.MinValue;foreach(var l in res.Layers){var b=new RectangleF(L0,y(l.From),x(l.Fs)-L0,y(l.To)-y(l.From));
    /* fs only over the length that carries it (bored clay: not the top 1.5 m / bottom 1 D); the rest of the layer drawn as an outline */
    var eff=l.Effective>0?new RectangleF(L0,y(l.EffFrom),b.Width,y(l.EffTo)-y(l.EffFrom)):RectangleF.Empty;
    if(eff.Height>0)using(var br=new SolidBrush(l.Layer.Clay?Color.FromArgb(200,172,140):Color.FromArgb(232,214,150)))g.FillRectangle(br,eff);
    using(var dash=new Pen(Color.FromArgb(150,150,150),1f){DashStyle=DashStyle.Dot})g.DrawRectangle(dash,b.X,b.Y,Math.Max(1,b.Width),b.Height);if(eff.Height>0)g.DrawRectangle(axis,eff.X,eff.Y,Math.Max(1,eff.Width),eff.Height);
    bool part=l.Effective<l.To-l.From-1e-9;float ly=(b.Top+b.Bottom)/2-fs*0.6f;if(ly-lastL>=fs*1.3f){g.DrawString(F(l.Fs)+" kPa"+(part?" over "+F(l.Effective)+" m":"")+", Qs = "+F(l.Qs)+" kN ("+l.Layer.Name+")",small,ink,x(l.Fs)+fs*0.4f,ly);lastL=ly;}if(b.Top-lastD>=fs*1.2f&&T0+H-b.Top>=fs*1.2f){var d=F(l.From);var sz=g.MeasureString(d,small);g.DrawString(d,small,ink,L0-sz.Width-fs*0.3f,b.Top-sz.Height/2);lastD=b.Top;}}
   {var d=F(bot);var sz=g.MeasureString(d,small);g.DrawString(d,small,ink,L0-sz.Width-fs*0.3f,T0+H-sz.Height/2);}
   g.DrawRectangle(axis,L0,T0,W,H);{var lbl="fs (kPa)";var lsz=g.MeasureString(lbl,small);g.DrawString(lbl,small,ink,L0+W-lsz.Width,T0+H+fs*1.25f);}
   using(var ep=new Pen(Color.FromArgb(150,30,30),2f)){float xm=L0+W*0.15f,yb=T0+H+fs*1.2f;g.DrawLine(ep,xm,yb+fs*2.4f,xm,yb+fs*0.4f);g.DrawLine(ep,xm-fs*0.4f,yb+fs*1.0f,xm,yb+fs*0.4f);g.DrawLine(ep,xm+fs*0.4f,yb+fs*1.0f,xm,yb+fs*0.4f);}
   using(var rb=new SolidBrush(Color.FromArgb(150,30,30)))g.DrawString("qb = "+F(res.qb)+" kPa, Qb = "+F(res.Qb)+" kN   |   Qs = "+F(res.Qs)+" kN, Qult = "+F(res.Qult)+" kN",small,rb,L0+W*0.2f,T0+H+fs*2.6f);}}
 static double Nice(double v){double p=Math.Pow(10,Math.Floor(Math.Log10(v)));foreach(var m in new[]{1,1.5,2,2.5,3,4,5,6,8,10})if(m*p>=v)return m*p;return 10*p;}
}
}
namespace BeamScheduleFormatter {
/* the pile tab's sketch (owner, 2 December 2026: "interactive diagram kung anong lengths itong tinutukoy niya"): ground, borehole layers, ground water,
   cut-off depth, pile length below the cut-off, the tip and the lateral load height e, each named with its value; the input in focus is drawn in colour */
sealed class PileSketch:System.Windows.Forms.Panel {
 public string Focus="";public System.Func<PileInput> Data;
 public PileSketch(){DoubleBuffered=true;ResizeRedraw=true;BackColor=System.Drawing.Color.White;}
 static readonly System.Drawing.Color Ink=System.Drawing.Color.FromArgb(34,40,49),Hot=System.Drawing.Color.FromArgb(214,96,24),Water=System.Drawing.Color.FromArgb(40,110,160);
 protected override void OnPaint(System.Windows.Forms.PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;PileInput inp=null;try{inp=Data==null?null:Data();}catch(System.Exception){}
  if(inp==null)return;double cut=inp.CutOff>0?inp.CutOff:0,len=inp.Length>0?inp.Length:0,tip=cut+len,bottom=System.Math.Max(tip+1,inp.Layers.Count>0?inp.Layers[inp.Layers.Count-1].Bottom:tip+2);double ecc=inp.HeadEccentricity>0?inp.HeadEccentricity:0;
  float top=40+(float)System.Math.Min(60,ecc*20),h=Height-top-30,x0=120,w=Width-150;float sc=(float)(h/bottom);System.Func<double,float> Y=z=>top+(float)z*sc;
  using(var f=ReportPaperScope.MakeFont(8.5f,System.Drawing.FontStyle.Regular,System.Drawing.GraphicsUnit.Point))using(var fb=ReportPaperScope.MakeFont(8.5f,System.Drawing.FontStyle.Bold,System.Drawing.GraphicsUnit.Point)){
   /* layers */
   var shades=new[]{System.Drawing.Color.FromArgb(232,220,200),System.Drawing.Color.FromArgb(214,200,176),System.Drawing.Color.FromArgb(226,214,190),System.Drawing.Color.FromArgb(206,192,168)};int k=0;
   if(inp.Layers.Count==0)using(var b=new System.Drawing.SolidBrush(shades[0]))g.FillRectangle(b,x0,Y(0),w,Y(bottom)-Y(0));
   foreach(var l in inp.Layers){using(var b=new System.Drawing.SolidBrush(shades[k++%shades.Length]))g.FillRectangle(b,x0,Y(l.Top),w,Y(l.Bottom)-Y(l.Top));using(var p=new System.Drawing.Pen(System.Drawing.Color.FromArgb(160,140,110),0.8f))g.DrawLine(p,x0,Y(l.Bottom),x0+w,Y(l.Bottom));
    g.DrawString(l.Name+"  N "+PileCapacity.F(l.N),f,System.Drawing.Brushes.DimGray,x0+w-150,Y(l.Top)+2);}
   using(var p=new System.Drawing.Pen(System.Drawing.Color.FromArgb(110,80,50),2f))g.DrawLine(p,x0-10,Y(0),x0+w+10,Y(0));g.DrawString("Ground (0.00)",fb,System.Drawing.Brushes.Black,x0+4,Y(0)-16);
   /* water */
   if(!double.IsNaN(inp.WaterTable)&&inp.WaterTable>=0){var c=Focus=="WaterTable"?Hot:Water;using(var p=new System.Drawing.Pen(c,Focus=="WaterTable"?2.2f:1.2f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash})g.DrawLine(p,x0,Y(inp.WaterTable),x0+w,Y(inp.WaterTable));
    using(var b=new System.Drawing.SolidBrush(c))g.DrawString("▽ Ground water "+PileCapacity.F(inp.WaterTable)+" m",Focus=="WaterTable"?fb:f,b,x0+w*0.42f,Y(inp.WaterTable)-15);}
   /* pile */
   float px=x0+w*0.3f,pw=28;using(var b=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(200,204,210)))g.FillRectangle(b,px-pw/2,Y(cut),pw,Y(tip)-Y(cut));using(var p=new System.Drawing.Pen(Ink,1.2f))g.DrawRectangle(p,px-pw/2,Y(cut),pw,Y(tip)-Y(cut));
   /* pile cap at the cut-off */using(var b=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(160,164,170)))g.FillRectangle(b,px-48,Y(cut)-14,96,14);
   /* dimensions on the left of the pile */
   System.Action<string,double,double,float,string> dim=(key,z1,z2,x,text)=>{var c=Focus==key?Hot:Ink;using(var p=new System.Drawing.Pen(c,Focus==key?2f:1f)){g.DrawLine(p,x,Y(z1),x,Y(z2));g.DrawLine(p,x-5,Y(z1),x+5,Y(z1));g.DrawLine(p,x-5,Y(z2),x+5,Y(z2));}
    var ft=Focus==key?fb:f;var sz=g.MeasureString(text,ft);using(var b=new System.Drawing.SolidBrush(c)){if(Y(z2)-Y(z1)<sz.Width+10){/* short: the label horizontal, left of the line */g.DrawString(text,ft,b,x-sz.Width-6,(Y(z1)+Y(z2))/2-sz.Height/2);}
     else{var st=g.Save();g.TranslateTransform(x-4,(Y(z1)+Y(z2))/2);g.RotateTransform(-90);g.DrawString(text,ft,b,-sz.Width/2,-sz.Height);g.Restore(st);}}};
   if(cut>0)dim("CutOff",0,cut,x0-8,"Cut-off depth "+PileCapacity.F(cut)+" m");
   if(len>0)dim("Length",cut,tip,x0-8,"Pile length "+PileCapacity.F(len)+" m");
   using(var b=new System.Drawing.SolidBrush(Ink))g.DrawString("Tip "+PileCapacity.F(tip)+" m",f,b,px+pw/2+6,Y(tip)-8);
   /* lateral load at e above the ground */
   {var c=Focus=="Eccentricity"?Hot:Ink;float ye=Y(0)-(float)ecc*20;using(var sp=new System.Drawing.Pen(System.Drawing.Color.Gray,1f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dot})g.DrawLine(sp,px,Y(cut)-14,px,ye);using(var p=new System.Drawing.Pen(c,Focus=="Eccentricity"?2.2f:1.4f){EndCap=System.Drawing.Drawing2D.LineCap.ArrowAnchor})g.DrawLine(p,px+80,ye,px+1,ye);
    using(var b=new System.Drawing.SolidBrush(c))g.DrawString("H at e = "+PileCapacity.F(ecc)+" m above the ground",Focus=="Eccentricity"?fb:f,b,px+84,ye-16);}
   using(var b=new System.Drawing.SolidBrush(System.Drawing.Color.Gray))g.DrawString("Click a length box on the left: its dimension is highlighted here.",f,b,8,8);}}
}
}
