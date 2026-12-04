using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Purlin Design report with its figures (owner, 23 November 2026: "complete calculation lahat sa design sheets reports, including
   diagrams, illustrations, everything"): the section, how the loads resolve on the roof slope, the span with the sag rods and the
   moment diagrams about both axes, and the utilisation of every load case and deflection; the complete step-by-step calculation follows
   the figures section by section. */
/* A step-by-step text calculation (the "## NN  TITLE" detailed reports) set out as calculation-sheet lines (owner, 1 December 2026:
   "lahat ayusin yung presentation ng calculation"): a step label with its indented substitutions becomes a numbered RichReport.Calc
   step - the label in bold, each substitution on its own line with the value it gives in the result column (an adopted "USE" value
   too), a check verdict (PASS / REVIEW ...) in the result column; a one-line "x = ... = value" statement is a step of
   its own; fixed-width column blocks become tables; other lines stay paragraphs. Every line of the text is kept. */
static class CalcText {
 const int Fit=20;
 /* a continuation line of a step lines up with the step's first formula line (RichReport.Calc indents the formula under a label by 12 pt) */
 internal const string Indent="\u00A0\u00A0\u00A0\u00A0\u00A0";
 static readonly System.Text.RegularExpressions.Regex Value=new System.Text.RegularExpressions.Regex(@"^[-+]?\d[\d,]*(\.\d+)?([eE][-+]?\d+)?\s*[A-Za-z%°²³⁴/.·^0-9]{0,10}$");
 static readonly System.Text.RegularExpressions.Regex Use=new System.Text.RegularExpressions.Regex(@"^(?<t>.*?)\s*->\s*(?<v>(USE|ADOPT)\s+[-+]?\d[\d.,]*\s*[A-Za-z%°²³]{0,6})\.?$");
 static readonly System.Text.RegularExpressions.Regex Verdict=new System.Text.RegularExpressions.Regex(@"^(?<t>.*?)\s+:\s+(?<v>(PASS|REVIEW|WITHIN|EXCEEDED|NOT OK|OK|NG)[^:]{0,24})$");
 /* a statement split into its working and its result: "a = b = 1.23 kN." -> ("a = b", "1.23 kN"); null when it has no single result */
 internal static string[] Split(string line){string t=line.Trim();if(t.Length==0||t.Contains("  ")||t.Contains(" | "))return null;
  var m=Use.Match(t);if(m.Success&&m.Groups["t"].Value.Contains("="))return new[]{m.Groups["t"].Value.Trim(),m.Groups["v"].Value.Trim()};
  m=Verdict.Match(t);if(m.Success&&m.Groups["t"].Value.Contains("="))return new[]{m.Groups["t"].Value.Trim(),m.Groups["v"].Value.Trim()};
  int k=-1;for(int j=t.Length-1;j>=0;j--)if(t[j]=='='&&(j==0||"<>!=".IndexOf(t[j-1])<0)&&(j+1>=t.Length||t[j+1]!='=')){k=j;break;}if(k<0)return null;
  string head=t.Substring(0,k).Trim(),tail=t.Substring(k+1).Trim().TrimEnd('.').Trim();if(tail.Length==0||tail.Length>Fit||!Value.IsMatch(tail))return null;
  if(head.Length==0&&t.StartsWith("="))head="=";if(head.Length==0||head.Contains(";")||System.Text.RegularExpressions.Regex.IsMatch(head,@"=\s*[-+]?\d[\d.]*\s*[^\s=;,]*\s*,\s"))return null;return new[]{head,tail};}
 /* one calculation line; a result too long for the result column is set out on lines of its own */
 internal static void Put(RichReport rep,string no,string label,string text,string result,bool total=false){result=(result??"").Trim();
  string verdict=null;if(result.Length>12)foreach(var v in new[]{" NOT OK"," OK"," NG"})if(result.EndsWith(v)){verdict=v.Trim();result=result.Substring(0,result.Length-v.Length).Trim();break;}
  if(verdict!=null){rep.Calc(no,label,(string.IsNullOrEmpty(text)?"":text+"\n")+result,verdict,total);return;}
  if(result.Length<=Fit){rep.Calc(no,label,text,result,total);return;}
  /* "13.25 kN/m per m width": the value in the result column, the words after it with the step name */
  var vm=System.Text.RegularExpressions.Regex.Match(result,@"^(?<v>[-+]?\d[\d.,]*\s*[^\s,;]+)\s+(?<w>[A-Za-z][A-Za-z ]*)$");
  if(vm.Success&&vm.Groups["v"].Value.Length<=Fit){string w=vm.Groups["w"].Value;if(!string.IsNullOrEmpty(label))rep.Calc(no,label+" ("+w+")",text,vm.Groups["v"].Value,total);else rep.Calc(no,label,text+" ("+w+")",vm.Groups["v"].Value,total);return;}
  var parts=result.Split(new[]{", "},StringSplitOptions.None).Select(x=>x.Trim()).ToList();
  if(verdict==null&&parts.Count>1&&parts.All(x=>x.Length<=Fit+8)){/* a first part without a name ("Ø12 @ 225 mm") is the step's own result */bool own=!parts[0].Contains(" = ")&&parts[0].Length<=Fit;rep.Calc(no,label,text,own?parts[0]:"",false);if(own)parts.RemoveAt(0);string unit="";var last=parts[parts.Count-1];int eq=last.LastIndexOf(" = ");var um=System.Text.RegularExpressions.Regex.Match(eq>=0?last.Substring(eq+3):last,@"^[-+]?\d[\d.,]*\s+(?<u>\S.*)$");if(um.Success)unit=" "+um.Groups["u"].Value;
   for(int k=0;k<parts.Count;k++){var q=parts[k];int e=q.LastIndexOf(" = ");if(e>0){string v=q.Substring(e+3).Trim();if(System.Text.RegularExpressions.Regex.IsMatch(v,@"^[-+]?\d[\d.,]*$"))v+=unit;rep.Calc("","",Indent+q.Substring(0,e).Trim(),v,total&&k==parts.Count-1);}else rep.Calc("","",Indent,q,total&&k==parts.Count-1);}return;}
  rep.Calc(no,label,(string.IsNullOrEmpty(text)?"":text+"\n")+result,"",total);}
 static bool Ruler(string t){return t.Length>0&&t.Trim('-','=').Length==0;}
 static string[] Cells(string t){return System.Text.RegularExpressions.Regex.Split(t.Trim(),@"\s{2,}");}
 static bool Numeric(string c){return System.Text.RegularExpressions.Regex.IsMatch(c,@"^[-+]?\d[\d.,]*$");}
 /* subHeadings: the "## NN" titles become sub titles numbered under the given section (e.g. "8") instead of headings */
 internal static void Add(RichReport rep,string text,int skipTitleLines=0,string subHeadings=null){
  var lines=(text??"").Replace("\r","").Split('\n').ToList();int no=0,sub=0;
  for(int k=0;k<lines.Count;k++){if(k<skipTitleLines)continue;string line=lines[k];string t=line.Trim();
   if(line.StartsWith("\f")){rep.PageBreak();t=t.TrimStart('\f').Trim();}
   if(t.Length==0||Ruler(t))continue;
   if(t.StartsWith("## ")){string h=t.Substring(3).Trim();no=0;
    if(subHeadings!=null){sub++;h=System.Text.RegularExpressions.Regex.Replace(h,@"^\d{2}\s+","");rep.Space(8).SubTitle(subHeadings+"."+sub+"  "+h);}
    else if(h.StartsWith("CASE:",StringComparison.OrdinalIgnoreCase))rep.Space(8).SubTitle("Load case "+h.Substring(5).Trim());else rep.Heading(h);continue;}
   /* a fixed-width column block: header row, ruler, rows of numbers */
   if(TableAt(lines,k)){var head=Cells(t);int j=k+1;while(j<lines.Count&&Ruler(lines[j].Trim()))j++;var rows=new List<string[]>();
    while(j<lines.Count&&lines[j].Trim().Length>0&&Cells(lines[j]).Length==head.Length){rows.Add(Cells(lines[j]));j++;}
    rep.Table(head,rows,head.Select(x=>1f).ToArray());k=j-1;continue;}
   bool step=!TableAt(lines,k+1)&&!line.StartsWith("  ")&&k+1<lines.Count&&lines[k+1].StartsWith("  ")&&lines[k+1].Trim().Length>0;
   if(step){var formula=new List<string>();int j=k+1;while(j<lines.Count&&lines[j].StartsWith("  ")&&lines[j].Trim().Length>0){formula.Add(lines[j].Trim());j++;}k=j-1;
    var own=Split(t);bool first=true;no++;
    if(own!=null){Put(rep,no.ToString(),"",own[0],own[1],own.Length>2);first=false;}
    for(int q=0;q<formula.Count;q++){var f=Split(formula[q]);string body=f==null?formula[q]:f[0],res=f==null?"":f[1];bool tot=f!=null&&f.Length>2;
     if(first){Put(rep,no.ToString(),t,body,res,tot);first=false;}else Put(rep,"","",Indent+body,res,tot);}
    continue;}
   var one=Split(t);if(one!=null){no++;Put(rep,no.ToString(),"",one[0],one[1],one.Length>2);continue;}
   bool strong=t.Length<90&&t==t.ToUpperInvariant()&&t.Any(char.IsLetter);rep.Paragraph(t,false,strong);}}
 static bool TableAt(List<string> lines,int k){if(k>=lines.Count)return false;var head=Cells(lines[k]);int j=k+1;while(j<lines.Count&&Ruler(lines[j].Trim()))j++;
  return head.Length>=4&&!head.Any(Numeric)&&j<lines.Count&&Cells(lines[j]).Length==head.Length&&Cells(lines[j]).Count(Numeric)>=head.Length-1;}
}
static class PurlinReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;static string N(double v,string f="0.###"){return v.ToString(f,Ci);}
 static readonly Color Ink=Color.FromArgb(40,52,66),Grid=Color.FromArgb(220,225,230),Blue=Color.FromArgb(39,110,160),Red=Color.FromArgb(190,45,45),Orange=Color.FromArgb(205,120,20),Green=Color.FromArgb(60,150,110);
 internal static CalculationDocument Build(PurlinDesignInput i,PurlinDesignResult r){var rep=new RichReport("Purlin Design - "+i.Name+" ("+i.Profile.Name+")");
  var gov=r.Cases.OrderByDescending(c=>c.Ratio).First();
  rep.Heading("SUMMARY").KeyValues(new[]{new[]{"Purlin",i.Profile.Name+", "+i.Support.ToLowerInvariant()+", span "+N(i.Span,"0.##")+" m, spacing "+N(i.Spacing,"0.##")+" m, roof "+N(i.Angle,"0.#")+"°, "+i.SagRods+" sag rod(s)"},new[]{"Steel","Fy "+N(i.Fy,"0")+" MPa, E "+N(i.E,"0")+" MPa (ASD, AISI S100: Ma = Se Fy / 1.67)"},new[]{"Effective section","flange lambda "+N(r.FlangeLambda,"0.###")+", rho "+N(r.FlangeRho,"0.###")+"; web lambda "+N(r.WebLambda,"0.###")+", rho "+N(r.WebRho,"0.###")+"; Se "+N(r.Se,"0")+" mm³ (Se / Sx "+N(r.SeRatio,"0.###")+")"},
   new[]{"Loads","dead "+N(i.Dead)+" kPa + self weight, roof live Lr "+N(r.Lr)+" kPa ("+(i.LiveFromTable?"Table 205-3, At = "+N(r.LrArea,"0.##")+" m²":"typed")+", on the horizontal projection), wind pressure "+N(Math.Abs(i.WindPressure))+" / suction "+N(-Math.Abs(i.WindSuction))+" kPa"+(string.IsNullOrEmpty(i.WindBasis)?"":" (from the Wind Load sheet C&C)")},new[]{"Flexure","basic "+N(r.Basic,"0.00")+", alternate "+N(r.Alternate,"0.00")+"; governing case "+gov.Name+" "+N(gov.Ratio,"0.00")},
   new[]{"Deflection","live "+N(r.LiveDeflection,"0.0")+" / "+N(r.LiveLimit,"0.0")+" mm, total "+N(r.TotalDeflection,"0.0")+" / "+N(r.TotalLimit,"0.0")+" mm, wind "+N(r.WindDeflection,"0.0")+" / "+N(r.WindLimit,"0.0")+" mm (effective Ie; sag rods along the slope)"},new[]{"Uplift",r.RApplies?"R-factor method (AISI S100 D6.1.1), R = "+N(r.R,"0.00")+", sheeting through-fastened to the purlin":"R-factor method not applicable ("+string.Join("; ",r.RLimits)+")"},new[]{"Result",PurlinDesigner.Disposition(r)},new[]{"Not checked",string.Join("; ",r.NotChecked)}});
  rep.Figure(165,(g,rc)=>SteelSectionPreview.Render(i.Profile,false,0,g,rc),"Figure 1 - purlin section, standard dimensions");
  rep.Figure(190,RichReport.Raster((g,rc)=>Resolution(g,rc,i,r)),"Figure 2 - loads on the sloping roof resolved into wx (normal to the roof, about the strong axis) and wy (along the slope, about the weak axis); wind acts normal to the roof");
  rep.Figure(250,RichReport.Raster((g,rc)=>Moments(g,rc,i,r,gov)),"Figure 3 - span, supports and sag rods; bending moment about each axis for "+gov.Name+" (Mx = Cx wx L², My = Cy wy L²)");
  rep.Figure(Math.Max(130,30+18*(r.Cases.Count+2)),RichReport.Raster((g,rc)=>Utilisation(g,rc,r)),"Figure 4 - utilisation of every load case (interaction ratio) and the live, total and wind deflections against their limits; 1.00 is the limit");
  CalcText.Add(rep,PurlinDesigner.Detailed(i,r),3);
  rep.Signatures("Prepared by","Checked by");return rep.Build();}
 static void Arrow(Graphics g,Color c,PointF a,PointF b,string label,Font f,bool labelAtStart=false){using(var p=new Pen(c,2.2f){EndCap=LineCap.ArrowAnchor})g.DrawLine(p,a,b);using(var br=new SolidBrush(c))g.DrawString(label,f,br,labelAtStart?a.X+4:b.X+4,labelAtStart?a.Y-14:b.Y-6);}
 static void Resolution(Graphics g,RectangleF rc,PurlinDesignInput i,PurlinDesignResult r){g.SmoothingMode=SmoothingMode.AntiAlias;double th=i.Angle*Math.PI/180;float cx=rc.X+rc.Width*0.34f,cy=rc.Y+rc.Height*0.58f,len=rc.Width*0.3f;
  using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var fb=ReportPaperScope.MakeFont(8f,FontStyle.Bold))using(var ink=new SolidBrush(Ink))using(var roof=new Pen(Ink,2.4f)){
   var a=new PointF(cx-len*(float)Math.Cos(th),cy+len*(float)Math.Sin(th));var b=new PointF(cx+len*(float)Math.Cos(th),cy-len*(float)Math.Sin(th));g.DrawLine(roof,a,b);g.DrawString("roof sheeting at "+N(i.Angle,"0.#")+"°",f,ink,b.X-90,b.Y-18);
   using(var dash=new Pen(Grid,1){DashStyle=DashStyle.Dash})g.DrawLine(dash,a.X,a.Y,b.X,a.Y);
   /* purlin glyph under the roof at the centre */var st=g.Save();g.TranslateTransform(cx,cy);g.RotateTransform(-(float)i.Angle);using(var pb=new SolidBrush(Color.FromArgb(200,214,230)))using(var pp=new Pen(Ink,1.2f)){var box=new RectangleF(-10,0,20,34);g.FillRectangle(pb,box);g.DrawRectangle(pp,box.X,box.Y,box.Width,box.Height);}g.Restore(st);
   float L=70;double w=Math.Sqrt(Math.Pow(r.Dx+r.Lx,2)+Math.Pow(r.Dy+r.Ly,2));
   Arrow(g,Red,new PointF(cx,cy-L-18),new PointF(cx,cy-18),"w = D + Lr = "+N(w,"0.###")+" kN/m",fb,true);
   var nrm=new PointF((float)Math.Sin(th),(float)Math.Cos(th));/* into the roof, normal */var tan=new PointF(-(float)Math.Cos(th),(float)Math.Sin(th));/* down the slope */
   float lx=L*(float)Math.Cos(th),ly=L*(float)Math.Sin(th);var o=new PointF(cx+rc.Width*0.25f,cy-10);
   Arrow(g,Blue,new PointF(o.X-nrm.X*lx,o.Y-nrm.Y*lx),o,"wx = w cos θ = "+N(r.Dx+r.Lx,"0.###")+" kN/m",fb,true);{var e=new PointF(o.X+tan.X*Math.Max(ly*1.6f,30),o.Y+tan.Y*Math.Max(ly*1.6f,30));using(var p=new Pen(Orange,2.2f){EndCap=LineCap.ArrowAnchor})g.DrawLine(p,o,e);using(var br=new SolidBrush(Orange))g.DrawString("wy = w sin θ = "+N(r.Dy+r.Ly,"0.###")+" kN/m",fb,br,e.X-20,e.Y+6);}
   if(i.WindSuction!=0||i.WindPressure!=0){var wq=new PointF(rc.X+rc.Width*0.08f,rc.Y+rc.Height*0.12f);Arrow(g,Green,wq,new PointF(wq.X+nrm.X*40,wq.Y+nrm.Y*40),"wind normal to the roof: "+N(Math.Abs(i.WindPressure),"0.##")+" / "+N(-Math.Abs(i.WindSuction),"0.##")+" kPa × "+N(i.Spacing,"0.##")+" m",f);}
   g.DrawString("D: Dx = "+N(r.Dx,"0.###")+", Dy = "+N(r.Dy,"0.###")+" kN/m     Lr: Lx = "+N(r.Lx,"0.###")+", Ly = "+N(r.Ly,"0.###")+" kN/m",f,ink,rc.X+10,rc.Bottom-20);}}
 /* moment along the span from the support (x in m) for w per m; continuous over the sag rods for the weak axis */
 static double M(double x,double L,int spans,bool cantilever,double w){if(cantilever)return -w*(L-x)*(L-x)/2;double a=L/spans;if(spans==1)return w*x*(L-x)/2;
  if(spans==2){double xs=x<=a?x:L-x;return 3*w*a/8*xs-w*xs*xs/2;}
  double xm=x<=a?x:x>=2*a?L-x:-1;if(xm>=0)return 0.4*w*a*xm-w*xm*xm/2;double u=x-a;return -0.1*w*a*a+0.5*w*a*u-w*u*u/2;}
 static void Moments(Graphics g,RectangleF rc,PurlinDesignInput i,PurlinDesignResult r,PurlinLoadCase c){g.SmoothingMode=SmoothingMode.AntiAlias;bool cant=i.Support=="Cantilever";int spans=i.SagRods+1;float x0=rc.X+60,x1=rc.Right-170;double L=i.Span;Func<double,float> X=x=>x0+(float)(x/L)*(x1-x0);
  using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var fb=ReportPaperScope.MakeFont(8f,FontStyle.Bold))using(var ink=new SolidBrush(Ink))using(var beam=new Pen(Ink,3)){
   float by=rc.Y+34;g.DrawLine(beam,x0,by,x1,by);g.DrawString("span L = "+N(L,"0.##")+" m",f,ink,(x0+x1)/2-30,by-28);
   using(var ld=new Pen(Red,1))for(int k=0;k<=20;k++){float x=x0+(x1-x0)*k/20;g.DrawLine(ld,x,by-16,x,by-3);}using(var ld=new Pen(Red,1))g.DrawLine(ld,x0,by-16,x1,by-16);
   if(cant){using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.Gray,Color.White))g.FillRectangle(hb,x0-10,by-14,10,28);}else foreach(var x in new[]{x0,x1})g.FillPolygon(Brushes.DimGray,new[]{new PointF(x,by+2),new PointF(x-7,by+14),new PointF(x+7,by+14)});
   for(int k=1;k<spans;k++){float x=X(L*k/spans);using(var sr=new Pen(Orange,1.5f){DashStyle=DashStyle.Dash})g.DrawLine(sr,x,by-20,x,by+12);using(var ob=new SolidBrush(Orange))g.DrawString("sag rod",f,ob,x-18,by+14);}
   Action<string,double,bool,float,float,Color,double> diagram=(name,w,weak,top,h,col,peak)=>{var pts=new List<PointF>();double max=0;var vals=new List<double>();for(int k=0;k<=200;k++){double x=L*k/200;double m=M(x,L,weak?spans:1,cant,w);vals.Add(m);max=Math.Max(max,Math.Abs(m));}if(max<=0)max=1;
    float mid=top+h/2;using(var axis=new Pen(Grid,1))g.DrawLine(axis,x0,mid,x1,mid);for(int k=0;k<=200;k++)pts.Add(new PointF(X(L*k/200),mid+(float)(vals[k]/max)*h/2));
    using(var fill=new SolidBrush(Color.FromArgb(50,col))){var poly=new List<PointF>{new PointF(x0,mid)};poly.AddRange(pts);poly.Add(new PointF(x1,mid));g.FillPolygon(fill,poly.ToArray());}using(var p=new Pen(col,1.8f))g.DrawLines(p,pts.ToArray());
    int at=vals.Select((v,k)=>new{v,k}).OrderByDescending(q=>Math.Abs(q.v)).First().k;var pk=pts[at];using(var b=new SolidBrush(col))g.DrawString(N(vals[at],"0.###")+" kN·m",fb,b,pk.X+8,pk.Y+(vals[at]>0?2:-16));
    using(var b=new SolidBrush(col))g.DrawString(name,fb,b,x1+12,mid-14);g.DrawString(weak?"Cy = "+N(r.Cy,"0.#####")+" ("+i.SagRods+" sag rod(s))":"Cx = "+N(r.Cx,"0.###"),f,ink,x1+12,mid+2);g.DrawString("workbook max "+N(peak,"0.###"),f,ink,x1+12,mid+14);};
   float band=(rc.Bottom-by-62)/2;diagram("Mx (strong axis), wx = "+N(c.Normal,"0.###"),c.Normal,false,by+30,band-22,Blue,c.Mx);diagram("My (weak axis), wy = "+N(c.Tangential,"0.###"),c.Tangential,true,by+44+band,band-22,Orange,c.My);
   g.DrawString("Sagging drawn below the axis; the weak-axis moment is continuous over the sag rods (support moment = Cy wy L²).",f,ink,new RectangleF(rc.X+10,rc.Bottom-24,rc.Width-20,24));}}
 static void Utilisation(Graphics g,RectangleF rc,PurlinDesignResult r){g.SmoothingMode=SmoothingMode.AntiAlias;var items=r.Cases.Select(c=>new{N=c.Name+(c.Alternate?" (alternate)":"")+(c.Unchecked?" - NOT CHECKED (free flange)":""),V=c.Ratio}).ToList();items.Add(new{N="Live-load deflection",V=r.LiveDeflection/r.LiveLimit});items.Add(new{N="Total-load deflection",V=r.TotalDeflection/r.TotalLimit});items.Add(new{N="Wind deflection (0.42 C&C)",V=r.WindLimit>0?r.WindDeflection/r.WindLimit:0});
  float label=rc.Width*0.38f,x0=rc.X+label,w=rc.Width-label-60,y=rc.Y+12;double max=Math.Max(1.2,items.Max(q=>q.V));
  using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var ink=new SolidBrush(Ink))using(var ok=new SolidBrush(Green))using(var ng=new SolidBrush(Red)){foreach(var q in items){g.DrawString(q.N,f,ink,new RectangleF(rc.X+8,y,label-12,16));g.FillRectangle(q.V<=1?ok:ng,x0,y+3,(float)(w*Math.Min(q.V,max)/max),10);g.DrawString(N(q.V,"0.00"),f,ink,x0+(float)(w*Math.Min(q.V,max)/max)+4,y);y+=18;}
   float one=x0+(float)(w/max);using(var lim=new Pen(Ink,1.2f){DashStyle=DashStyle.Dash})g.DrawLine(lim,one,rc.Y+6,one,y+2);g.DrawString("1.00",f,ink,one-10,y+2);}}
}
}
