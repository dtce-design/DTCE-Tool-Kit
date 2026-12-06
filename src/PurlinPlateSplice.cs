using System;using System.Collections.Generic;using System.Linq;
namespace BeamScheduleFormatter {
/* Continuous purlin spliced in the span, in the splicing zone near the inflection point (owner, 6 December 2026: "Yung splicing di ba pwedeng
   steel plate na lang yun?"; "Edi hindi sa support ang splicing"; "Parang sa beam splicing zone?"; "Sige gawin mo na").
   The purlins butt with a 10 mm gap at a point of low moment, about 0.1-0.35 L from a support, and a flat steel plate on the web is bolted to
   both ends (A307). The splice point is where the envelope of |M| (every load case and live load pattern) is least inside each zone; the plan
   uses the fewest splices that keep each piece within the stock length. The inflection point moves with the live load patterns and reverses
   under wind uplift, so the plate and bolts are designed for the envelope of M, V and the weak-axis My at the splice, not for zero moment.
   The plate alone carries M, V and My at the joint (the flanges are cut); the bolt group on each side takes V and M + V e by the elastic
   method; EI is taken continuous across the splice (the plate stiffness is reported). Not the usual lapped / sleeved purlin detail - offered
   as an option, checked in full. ASD: bolts NSCP 510.3 (Fnv 188 MPa, Omega 2.00), bearing on the thin purlin web AISI S100 E3.3.1, tear-out
   E3.1, bearing / tear-out on the plate NSCP 510.3.10, plate flexure Fy S / 1.67, shear 0.6 Fy A / 1.50. */
static class PurlinPlateSplice {
 internal const double Gap=10,PlateFu=400;
 internal static readonly double[] Thicknesses={3,4,5,6,8,10,12};
 static string N(double v){return v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);}
 internal class Env{public double[] X,M,V,My;public string[] Case;public int[] Span;}
 /* envelope of |M|, |V| and |My| along the purlin (alternate cases divided by 4/3 when the increase applies) */
 internal static Env Envelope(PurlinDesignInput i,PurlinDesignResult r){var line=i.Line();int n=line.N,k=i.SagRods+1;var seg=line.Split(k);const int per=60;
  var xs=new List<double>();var sp=new List<int>();int ol=line.Cl>0?12:0,orr=line.Cr>0?12:0;
  for(int q=0;q<ol;q++){xs.Add(-line.Cl+line.Cl*q/ol);sp.Add(-1);}for(int j=0;j<n;j++)for(int q=0;q<=per;q++){xs.Add(line.X[j]+line.Len(j)*q/per);sp.Add(j);}for(int q=1;q<=orr;q++){xs.Add(line.X[n]+line.Cr*q/orr);sp.Add(n);}
  int s=xs.Count;var e=new Env{X=xs.ToArray(),Span=sp.ToArray(),M=new double[s],V=new double[s],My=new double[s],Case=new string[s]};
  foreach(var c in r.Cases){double f=c.Alternate&&i.AlternateIncrease?4.0/3:1;
   foreach(var pat in line.Patterns()){var w=line.Loads(c.Normal-c.Xl,c.Xl,pat);var ms=line.SupportMoments(w);var wy=BeamLine.SplitLoads(line.Loads(c.Tangential-c.Yl,c.Yl,pat),n,k);var msy=seg.SupportMoments(wy);
    for(int q=0;q<s;q++){double x=xs[q];int j=sp[q];double m,v;
     if(j<0||j>=n){m=line.Moment(w,ms,x);v=line.Shear(w,ms,x);}else{double l=line.Len(j),u=x-line.X[j];m=ms[j]*(1-u/l)+ms[j+1]*u/l+w[j]*u*(l-u)/2;v=w[j]*(l/2-u)+(ms[j+1]-ms[j])/l;}
     double my;if(j<0||j>=n)my=seg.Moment(wy,msy,x);else{double l=line.Len(j)/k;int g=Math.Min(k-1,(int)Math.Floor((x-line.X[j])/l+1e-12));int jj=j*k+g;double u=x-seg.X[jj];my=msy[jj]*(1-u/l)+msy[jj+1]*u/l+wy[jj]*u*(l-u)/2;}
     m=Math.Abs(m)/f;v=Math.Abs(v)/f;my=Math.Abs(my)/f;if(m>e.M[q]){e.M[q]=m;e.Case[q]=c.Name;}if(v>e.V[q])e.V[q]=v;if(my>e.My[q])e.My[q]=my;}}}
  return e;}
 /* splice points: in each span, the point of least envelope |M| within 0.1-0.35 L of each support */
 internal static List<double> Candidates(BeamLine line,Env e){var r=new List<double>();
  for(int j=0;j<line.N;j++){double l=line.Len(j);foreach(var z in new[]{new[]{.1,.35},new[]{.65,.9}}){int best=-1;for(int q=0;q<e.X.Length;q++){if(e.Span[q]!=j)continue;double u=(e.X[q]-line.X[j])/l;if(u<z[0]-1e-9||u>z[1]+1e-9)continue;if(best<0||e.M[q]<e.M[best]-1e-12)best=q;}if(best>=0)r.Add(e.X[best]);}}
  return r.Distinct().OrderBy(v=>v).ToList();}
 /* fewest splices: each piece runs to the farthest splice point the stock reaches */
 internal static List<double> Plan(BeamLine line,List<double> cands,double stock){double g2=Gap/2000,start=line.Start,end=line.End;var r=new List<double>();
  while(end-start>stock+1e-9){double best=double.NaN;foreach(var c in cands){if(c<=start+.3)continue;if(c-g2-start<=stock+1e-9)best=c;}
   if(double.IsNaN(best)){var next=cands.Where(c=>c>start+.3).ToList();if(next.Count==0)break;best=next[0];}r.Add(best);start=best+g2;}
  return r;}
 internal static PurlinLapDesign Design(PurlinDesignInput i,PurlinDesignResult r){var line=i.Line();double g2=Gap/2000;
  var l=new PurlinLapDesign{Plate=true,Stock=i.StockLength,Spans=line.N,Depth=i.Profile.H,Nested=i.Profile.Name.StartsWith("Z",StringComparison.OrdinalIgnoreCase),Gap=Gap,Cl=i.Cl,Cr=i.Cr,X=line.X,At=new bool[line.N+1],Line=i.IsLine,Choice="plates and bolts automatic"};
  var env=Envelope(i,r);var cands=Candidates(line,env);var at=Plan(line,cands,i.StockLength);l.SpliceX=at.ToArray();
  double start=line.Start;foreach(var x in at){l.Pieces.Add(new[]{start,x-g2});start=x+g2;}l.Pieces.Add(new[]{start,line.End});l.MaxPiece=l.Pieces.Max(q=>q[1]-q[0]);
  if(l.MaxPiece>i.StockLength+1e-9)l.Problems.Add("a purlin piece of "+N(l.MaxPiece)+" m is longer than the "+N(i.StockLength)+" m stock: no splicing zone reaches - order longer purlins or add a support");
  if(at.Count==0){l.Notes.Add("The whole purlin is one piece of "+N(l.MaxPiece)+" m (within the "+N(i.StockLength)+" m stock): no splice is needed.");return l;}
  /* demands: the largest at any splice point */
  foreach(var x in at){int q=Nearest(env,x);var row=new PurlinSpliceRow{X=x,M=env.M[q],V=env.V[q],My=env.My[q],Case=env.Case[q]??"",Span=line.SpanAt(x)};double u=x-line.X[row.Span],lj=line.Len(row.Span);row.From=u<=lj/2?"S"+row.Span:"S"+(row.Span+1);row.Dist=u<=lj/2?u:lj-u;row.Ratio=row.Dist/lj;l.Rows.Add(row);}
  l.SpliceM=l.Rows.Max(q=>q.M);l.SpliceV=l.Rows.Max(q=>q.V);l.SpliceMy=l.Rows.Max(q=>q.My);
  double tp=i.Profile.T,hp=i.Profile.H,fu=i.PurlinFu,fyp=i.CleatFy>0?i.CleatFy:248,fup=i.CleatFu>0?i.CleatFu:PlateFu;l.PlateFy=fyp;l.PlateFu=fup;l.PlateH=Math.Floor((hp-6*tp-6)/5+1e-9)*5;
  if(l.PlateH<60){l.Problems.Add("the purlin web ("+N(hp)+" mm) is too shallow for a splice plate");return l;}
  var sizes=PurlinCleat.BoltSizes.Where(d=>d>=12).ToArray();PurlinLapDesign best=null;
  foreach(var t in Thicknesses)foreach(var d in sizes)foreach(var lines in new[]{1,2}){double p=PurlinCleat.Up5(3*d),ev=PurlinCleat.Edge(d);int nmax=(int)Math.Floor((l.PlateH-2*ev)/p+1e-9)+1;
    for(int nb=2;nb<=Math.Min(6,nmax);nb++){var c=Try(l,i,r,t,d,lines,nb,tp,fu,fyp,fup);if(c.Checks.All(k=>k.Ok)){best=c;goto done;}if(best==null||c.Worst<best.Worst)best=c;}}
  done:
  if(best==null){l.Problems.Add("no bolt layout fits in the "+N(l.PlateH)+" mm splice plate");return l;}
  best.Notes.Add("Splicing zone (like the splice zone of a continuous beam): the purlins butt with a "+N(Gap)+" mm gap at the point of least moment between 0.1 L and 0.35 L from a support, near the inflection point, never at a support or at midspan; one flat plate "+N(best.PlateT)+" x "+N(best.PlateH)+" x "+N(best.PlateLength)+" mm on the "+(best.Nested?"web":"inner face of the web, between the flanges")+", bolted to both purlin ends.");
  best.Notes.Add("The inflection point moves with the live load patterns and reverses under wind uplift: the plate and the bolts are designed for the largest |M|, |V| and |My| at the splice points from every load case and pattern (alternate cases / 1.33), not for zero moment. The plate alone carries them at the joint; each bolt group takes V and M + V e (elastic method).");
  best.Notes.Add("Analysis: EI continuous across the splice; plate I = "+N(best.PlateT*Math.Pow(best.PlateH,3)/12)+" mm4 = "+N(best.PlateT*Math.Pow(best.PlateH,3)/12/i.Properties.Ix*100)+" % of the purlin Ix (local flexibility at a point of low moment, small effect on the support moments).");
  best.Notes.Add("A splice plate in the span is not the usual cold-formed purlin detail (Z purlins are lapped, C purlins sleeved at the supports); it is checked here in full. Bolts snug tight in holes d + 2 mm; spacing >= 3 d; bolt tension from the weak-axis moment not counted (small at these points).");
  return best;}
 static int Nearest(Env e,double x){int b=0;for(int q=1;q<e.X.Length;q++)if(Math.Abs(e.X[q]-x)<Math.Abs(e.X[b]-x))b=q;return b;}
 static PurlinLapDesign Try(PurlinLapDesign src,PurlinDesignInput i,PurlinDesignResult r,double t,double d,int lines,int nb,double tp,double fu,double fyp,double fup){
  var l=new PurlinLapDesign{Plate=true,Stock=src.Stock,Spans=src.Spans,Depth=src.Depth,Nested=src.Nested,Gap=src.Gap,Cl=src.Cl,Cr=src.Cr,X=src.X,At=src.At,Line=src.Line,Choice=src.Choice,SpliceX=src.SpliceX,MaxPiece=src.MaxPiece,
   SpliceM=src.SpliceM,SpliceV=src.SpliceV,SpliceMy=src.SpliceMy,PlateH=src.PlateH,PlateFy=fyp,PlateFu=fup,PlateT=t,Bolt=d,Bolts=nb,Lines=lines};
  l.Pieces.AddRange(src.Pieces);l.Rows.AddRange(src.Rows);l.Problems.AddRange(src.Problems);
  double p=PurlinCleat.Up5(3*d),ev=PurlinCleat.Edge(d),hole=d+2,ab=Math.PI*d*d/4;l.Pitch=p;l.LineGap=p;l.Hole=hole;l.FirstBolt=(i.Profile.H-(nb-1)*p)/2;
  double M=src.SpliceM*1e6,V=src.SpliceV*1e3,My=src.SpliceMy*1e6;int n=lines*nb;
  /* bolt group on one side: elastic method about its centroid; the end distance on the purlin grows for tear-out */
  double eEnd=PurlinCleat.Up5(1.5*d),R=0,Rv=0,Rh=0,xc=0;
  for(int it=0;it<5;it++){double x1=Gap/2+eEnd;xc=x1+(lines-1)*p/2;double mg=M+V*xc,J=0,dxm=(lines-1)*p/2,dym=(nb-1)*p/2;
   for(int a=0;a<lines;a++)for(int b=0;b<nb;b++){double dx=(a-(lines-1)/2.0)*p,dy=(b-(nb-1)/2.0)*p;J+=dx*dx+dy*dy;}
   Rv=V/n+mg*dxm/J;Rh=mg*dym/J;R=Math.Sqrt(Rv*Rv+Rh*Rh);double need=PurlinCleat.Up5(R*2.0/(tp*fu));if(need<=eEnd+1e-9)break;eEnd=need;}
  l.EndDist=eEnd;l.Inner=(Gap/2+eEnd)/1000;double ep=Math.Max(PurlinCleat.Up5(1.5*d),PurlinCleat.Edge(d));l.PlateEnd=ep;l.PlateLength=2*(Gap/2+eEnd+(lines-1)*p+ep);
  l.Checks.Add(new PurlinCleatCheck{Name="Splice bolt shear (single shear)",Clause="NSCP 510.3.6 (A307)",Formula="M = "+N(src.SpliceM)+" kN.m, V = "+N(src.SpliceV)+" kN at the splice; bolt group "+lines+" x "+nb+" each side, e = "+N(xc)+" mm; R = sqrt((V / n + (M + V e) x / J)^2 + ((M + V e) y / J)^2); Va = Fnv Ab / 2.00 = 188 x "+N(ab)+" / 2.00",Demand=R/1000,Capacity=PurlinCleat.Fnv*ab/PurlinCleat.OmegaBolt/1000,Unit="kN/bolt"});
  double dt=d/tp,cb=dt<10?3:dt<=22?4-.1*dt:1.8;
  l.Checks.Add(new PurlinCleatCheck{Name="Bolt bearing on the purlin web",Clause="AISI S100 E3.3.1",Formula="C = "+N(cb)+", mf = 1.00; Pa = C mf d t Fu / 2.50 = "+N(cb)+" x "+N(d)+" x "+N(tp)+" x "+N(fu)+" / 2.50",Demand=R/1000,Capacity=cb*d*tp*fu/2.5/1000,Unit="kN/bolt"});
  l.Checks.Add(new PurlinCleatCheck{Name="Purlin end distance / tear-out",Clause="AISI S100 E3.1",Formula="e = "+N(eEnd)+" mm from the purlin end; Pa = t e Fu / 2.00 = "+N(tp)+" x "+N(eEnd)+" x "+N(fu)+" / 2.00",Demand=R/1000,Capacity=tp*eEnd*fu/2.0/1000,Unit="kN/bolt"});
  double lc=ep-hole/2,rnp=Math.Min(1.2*lc*t*fup,2.4*d*t*fup)/2.0;
  l.Checks.Add(new PurlinCleatCheck{Name="Bolt bearing / tear-out on the plate",Clause="NSCP 510.3.10",Formula="lc = "+N(ep)+" - "+N(hole)+" / 2 = "+N(lc)+" mm; Ra = min(1.2 lc t Fu, 2.4 d t Fu) / 2.00, t = "+N(t)+", Fu = "+N(fup),Demand=R/1000,Capacity=rnp/1000,Unit="kN/bolt"});
  double S=t*l.PlateH*l.PlateH/6,Sy=l.PlateH*t*t/6,Ma=fyp*S/1.67,May=fyp*Sy/1.67,Va=.6*fyp*l.PlateH*t/1.5;
  l.Checks.Add(new PurlinCleatCheck{Name="Plate bending (both axes) at the joint",Clause="NSCP 506 / 509 (ASD)",Formula="M / (Fy S / 1.67) + My / (Fy Sy / 1.67) = "+N(src.SpliceM)+" / "+N(Ma/1e6)+" + "+N(src.SpliceMy)+" / "+N(May/1e6)+" (S = t h^2 / 6 = "+N(S)+", Sy = h t^2 / 6 = "+N(Sy)+" mm3)",Demand=M/Ma+My/May,Capacity=1,Unit=""});
  l.Checks.Add(new PurlinCleatCheck{Name="Plate shear at the joint",Clause="NSCP 507 (ASD)",Formula="Va = 0.6 Fy h t / 1.50 = 0.6 x "+N(fyp)+" x "+N(l.PlateH)+" x "+N(t)+" / 1.50",Demand=src.SpliceV,Capacity=Va/1000,Unit="kN"});
  /* plate net section at the inner bolt line */
  double x1b=Gap/2+eEnd,mline=M+V*x1b,inet=t*Math.Pow(l.PlateH,3)/12;for(int b=0;b<nb;b++){double dy=(b-(nb-1)/2.0)*p;inet-=t*hole*dy*dy+t*hole*hole*hole/12;}double snet=inet/(l.PlateH/2);
  l.Checks.Add(new PurlinCleatCheck{Name="Plate net section at the inner bolt line",Clause="NSCP 509 (ASD)",Formula="M + V x1 = "+N(mline/1e6)+" kN.m; Snet = "+N(snet)+" mm3 (holes d + 2); Ma = Fy Snet / 1.67",Demand=mline/1e6,Capacity=fyp*snet/1.67/1e6,Unit="kN.m"});
  /* the purlin itself at the splice bolts: one section, M + V x1 and My */
  double fbx=r.Fbx*r.SeRatio,max=fbx*i.Properties.Sx/1e6,may=r.Fby*i.Properties.Sy/1e6;
  if(max>0&&may>0)l.Checks.Add(new PurlinCleatCheck{Name="Purlin at the splice bolts",Clause="AISI S100 (ASD)",Formula="(M + V x1) / Max + My / May = "+N(mline/1e6)+" / "+N(max)+" + "+N(src.SpliceMy)+" / "+N(may),Demand=mline/1e6/max+src.SpliceMy/may,Capacity=1,Unit=""});
  if(l.PlateLength>0)l.SleeveLength=l.PlateLength;
  return l;}
 /* elevation and section of the splice plate, to scale */
 internal static void DrawDetail(System.Drawing.Graphics g,System.Drawing.RectangleF rc,PurlinDesignInput i,PurlinLapDesign lap,float fontSize){
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.FillRectangle(System.Drawing.Brushes.White,rc);if(lap==null||lap.PlateT<=0)return;
  var ink=System.Drawing.Color.FromArgb(40,52,66);var c1=System.Drawing.Color.FromArgb(39,110,160);var c2=System.Drawing.Color.FromArgb(205,120,20);var red=System.Drawing.Color.FromArgb(190,45,45);
  double h=lap.Depth,half=lap.PlateLength/2+90,p=lap.Pitch,e=lap.EndDist,ep=lap.PlateEnd,gp=lap.Gap/2;float ew=rc.Width*0.68f,top=rc.Y+38,avail=rc.Height-96;float sc=(float)Math.Min((ew-30)/(2*half),avail/(h+40));float cx=rc.X+ew/2,yb=top+(float)(h*sc)+6;
  Func<double,float> X=x=>cx+(float)(x*sc);Func<double,float> Y=y=>yb-(float)(y*sc);
  using(var f=ReportPaperScope.MakeFont(fontSize))using(var fb=ReportPaperScope.MakeFont(fontSize,System.Drawing.FontStyle.Bold))using(var br=new System.Drawing.SolidBrush(ink))using(var pen=new System.Drawing.Pen(ink,1f)){
   g.DrawString("SPLICE PLATE IN THE SPAN (splicing zone near the inflection point) - elevation on the web",fb,br,rc.X+4,rc.Y+2);
   using(var p1=new System.Drawing.Pen(c1,1.8f)){g.DrawRectangle(p1,rc.X+8,Y(h),X(-gp)-rc.X-8,(float)(h*sc));g.DrawRectangle(p1,X(gp),Y(h),rc.X+ew-8-X(gp),(float)(h*sc));}
   double y0=(h-lap.PlateH)/2,L2=lap.PlateLength/2;
   using(var pb=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(40,205,120,20)))g.FillRectangle(pb,X(-L2),Y(y0+lap.PlateH),X(L2)-X(-L2),(float)(lap.PlateH*sc));
   using(var p2=new System.Drawing.Pen(c2,1.8f))g.DrawRectangle(p2,X(-L2),Y(y0+lap.PlateH),X(L2)-X(-L2),(float)(lap.PlateH*sc));
   g.DrawString("purlin",f,new System.Drawing.SolidBrush(c1),rc.X+10,Y(h)-14);var tq="purlin";g.DrawString(tq,f,new System.Drawing.SolidBrush(c1),rc.X+ew-10-g.MeasureString(tq,f).Width,Y(h)-14);
   var pl="splice plate "+N(lap.PlateT)+" x "+N(lap.PlateH)+" x "+N(lap.PlateLength);var psz=g.MeasureString(pl,f);g.DrawString(pl,f,new System.Drawing.SolidBrush(c2),X(L2)+4,Y(y0+lap.PlateH)-psz.Height-1);
   float r0=Math.Max(2.5f,(float)(lap.Hole/2*sc));var lineX=new List<double>();for(int a=0;a<lap.Lines;a++){double x=gp+e+a*p;lineX.Add(x);lineX.Add(-x);}
   using(var bb=new System.Drawing.SolidBrush(red))foreach(var x in lineX)for(int k=0;k<lap.Bolts;k++){float y=Y(lap.FirstBolt+k*p);g.FillEllipse(bb,X(x)-r0,y-r0,2*r0,2*r0);}
   g.DrawLine(pen,cx,Y(h)-6,cx,yb+18);g.DrawString("joint (butt gap "+N(lap.Gap)+" mm)",f,br,cx+3,yb+16);
   float yd=yb+34;double xo=gp+e+(lap.Lines-1)*p;var marks=new List<double>{-L2,-xo,-gp,gp,xo,L2};if(lap.Lines>1){marks.Add(-gp-e);marks.Add(gp+e);}marks.Sort();g.DrawLine(pen,X(-L2),yd,X(L2),yd);foreach(var m in marks)g.DrawLine(pen,X(m),yd-4,X(m),yd+4);
   Action<double,double,string> dim=(x0,x1,tx)=>{var sz=g.MeasureString(tx,f);g.DrawString(tx,f,br,(X(x0)+X(x1))/2-sz.Width/2,yd+3);};
   dim(gp,gp+e,"e "+N(e));dim(xo,L2,N(ep));dim(-L2,-xo,N(ep));if(lap.Lines>1)dim(gp+e,xo,N(p));
   var st=lap.Lines+" x "+lap.Bolts+"-"+PurlinCleat.BoltName(lap.Bolt)+" A307 bolts each side, pitch "+N(p)+" mm, e = "+N(e)+" mm from each purlin end; plate edge "+N(ep)+" mm";g.DrawString(st,f,br,new System.Drawing.RectangleF(rc.X+4,yd+20,ew-8,30));
   float sx=rc.X+ew+10,sw=rc.Width-ew-14;g.DrawString("SECTION AT THE SPLICE",fb,br,sx,rc.Y+2);double b=i.Profile.B,t=Math.Max(i.Profile.T,1);float s2=(float)Math.Min((sw-20)/(2*b+40),avail/(h+40));float mx=sx+sw/2,by=top+(float)(h*s2)+6;
   Func<double,double,System.Drawing.PointF> P=(x,y)=>new System.Drawing.PointF(mx+(float)(x*s2),by-(float)(y*s2));
   using(var pa=new System.Drawing.Pen(c1,2f)){if(lap.Nested)g.DrawLines(pa,new[]{P(-b,h),P(0,h),P(0,0),P(b,0)});else g.DrawLines(pa,new[]{P(b,h),P(0,h),P(0,0),P(b,0)});}
   using(var pp=new System.Drawing.SolidBrush(c2)){double xp=lap.Nested?-lap.PlateT-1:1;var q0=P(xp,y0+lap.PlateH);g.FillRectangle(pp,q0.X,q0.Y,(float)(lap.PlateT*s2),(float)(lap.PlateH*s2));}
   using(var bp=new System.Drawing.Pen(red,1.6f))for(int k=0;k<lap.Bolts;k++){var y=lap.FirstBolt+k*p;g.DrawLine(bp,P(-25,y),P(25,y));}
   g.DrawString((lap.Nested?"Z purlin, plate on the web":"C purlin, plate on the inner face of the web")+"; bolts through the web and the plate",f,br,new System.Drawing.RectangleF(sx,by+16,sw,40));}}
}
class PurlinSpliceRow {public double X,M,V,My,Dist,Ratio;public int Span;public string Case="",From="";}
}
