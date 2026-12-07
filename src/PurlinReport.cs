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
  rep.Heading("SUMMARY").KeyValues(new[]{new[]{"Purlin",i.Profile.Name+", "+(i.IsLine?"purlin line, "+PurlinLaps.SpanText(i.Line().X):i.Support.ToLowerInvariant()+", span "+N(i.Span,"0.##")+" m")+", spacing "+N(i.Spacing,"0.##")+" m, roof "+N(i.Angle,"0.#")+"°, "+i.SagRods+" sag rod(s)"},new[]{"Steel","Fy "+N(i.Fy,"0")+" MPa, E "+N(i.E,"0")+" MPa (ASD, AISI S100: Ma = Se Fy / 1.67)"},new[]{"Effective section","flange lambda "+N(r.FlangeLambda,"0.###")+", rho "+N(r.FlangeRho,"0.###")+"; web lambda "+N(r.WebLambda,"0.###")+", rho "+N(r.WebRho,"0.###")+"; Se "+N(r.Se,"0")+" mm³ (Se / Sx "+N(r.SeRatio,"0.###")+")"},
   new[]{"Loads","dead "+N(i.Dead)+" kPa + self weight, roof live Lr "+N(r.Lr)+" kPa ("+(i.LiveFromTable?"Table 205-3, At = "+N(r.LrArea,"0.##")+" m²":"typed")+", on the horizontal projection), wind pressure "+N(Math.Abs(i.WindPressure))+" / suction "+N(-Math.Abs(i.WindSuction))+" kPa"+(string.IsNullOrEmpty(i.WindBasis)?"":" (from the Wind Load sheet C&C)")},new[]{"Flexure","basic "+N(r.Basic,"0.00")+", alternate "+N(r.Alternate,"0.00")+"; governing case "+gov.Name+" "+N(gov.Ratio,"0.00")},
   new[]{"Deflection","live "+N(r.LiveDeflection,"0.0")+" / "+N(r.LiveLimit,"0.0")+" mm, total "+N(r.TotalDeflection,"0.0")+" / "+N(r.TotalLimit,"0.0")+" mm, wind "+N(r.WindDeflection,"0.0")+" / "+N(r.WindLimit,"0.0")+" mm (effective Ie; sag rods along the slope)"},new[]{"Uplift",r.RApplies?"R-factor method (AISI S100 D6.1.1), R = "+N(r.R,"0.00")+", sheeting through-fastened to the purlin":"R-factor method not applicable ("+string.Join("; ",r.RLimits)+")"},new[]{"Shear","support shear "+N(r.V,"0.##")+" / "+N(r.Va,"0.##")+" kN ("+N(r.ShearRatio,"0.00")+"), bending with shear "+N(r.CombinedRatio,"0.00")},new[]{"Support connection",r.Cleat==null?"not designed":r.Cleat.Describe()+" ("+r.Cleat.SupportName+", pinned); governing ratio "+N(r.Cleat.Worst,"0.00")+(r.Cleat.Ok?"":" - REVIEW")},new[]{"Laps",r.Lap==null?"single pieces (no laps)":r.Lap.Describe()+"; governing ratio "+(r.Lap.Problems.Count>0?"REVIEW":N(r.Lap.Worst,"0.00")+(r.Lap.Ok?"":" - REVIEW"))},new[]{"Result",PurlinDesigner.Disposition(r)},new[]{"Not checked",string.Join("; ",r.NotChecked)}});
  {var more=new List<string[]>();if(r.Lip!=null&&r.FlangeStiffened)more.Add(new[]{"Lip (B4)","k = "+N(r.FlangeK,"0.00")+", RI = "+N(r.Lip.RI,"0.00")+(r.Lip.RI<1?" (lip short: k and lip reduced)":" (lip adequate)")});
   if(r.Dist!=null)more.Add(new[]{"Distortional (C3.1.4)","Ma = "+N(r.Dist.Ma,"0.00")+" kN·m; braced flange "+N(r.Dist.RatioBraced,"0.00")+(r.Dist.CaseFree==""?"":", free flange "+N(r.Dist.RatioFree,"0.00"))});
   if(r.Crip!=null)more.Add(new[]{"Web crippling (C3.4)",r.Crip.Applies?"end "+N(r.Crip.RatioEnd,"0.00")+(r.Crip.Pint>0?", interior "+N(r.Crip.RatioInt,"0.00")+", with bending "+N(r.Crip.Combined,"0.00"):""):"not applicable (reaction through the cleat "+(i.Welded?"welds":"bolts")+")"});
   if(r.Rod!=null&&r.Rod.Rods>0)more.Add(new[]{"Sag rods","Ø"+N(r.Rod.Dia,"0")+" mm, T = "+N(r.Rod.T,"0.00")+" kN ("+r.Rod.Purlins+" purlins x "+N(r.Rod.F,"0.000")+" kN), ratio "+N(r.Rod.Ratio,"0.00")+"; web pull-over "+N(r.Rod.PovRatio,"0.00")});
   if(more.Count>0)rep.KeyValues(more.ToArray());}
  rep.Figure(165,(g,rc)=>SteelSectionPreview.Render(i.Profile,false,0,g,rc),"Figure 1 - purlin section, standard dimensions");
  rep.Figure(285,RichReport.Raster((g,rc)=>PurlinSectionLoads.Draw(g,rc,i,r,ReportPaperScope.Body)),"Figure 2 - the section on the sloping roof with its loads: D + Lr resolved into wx (normal to the roof, about the strong axis) and wy (along the slope, about the weak axis); wind acts normal to the roof");
  rep.Figure(250,RichReport.Raster((g,rc)=>Moments(g,rc,i,r,gov)),"Figure 3 - span, supports and sag rods; bending moment about each axis for "+gov.Name+" (Mx = Cx wx L², My = Cy wy L²)");
  rep.Figure(Math.Max(130,30+18*(r.Cases.Count+2)),RichReport.Raster((g,rc)=>Utilisation(g,rc,r)),"Figure 4 - utilisation of every load case (interaction ratio) and the live, total and wind deflections against their limits; 1.00 is the limit");
  if(r.Cleat!=null)rep.Figure(240,RichReport.Raster((g,rc)=>PurlinCleat.Draw(g,rc,i,r.Cleat,ReportPaperScope.Body)),"Figure 5 - support connection: "+r.Cleat.Describe()+"; drawn to scale");
  if(r.Lap!=null)rep.Figure(150,RichReport.Raster((g,rc)=>PurlinLaps.Draw(g,rc,i,r.Lap,ReportPaperScope.Body)),(r.Lap.Simple?"Figure 6 - purlin pieces and splices: ":r.Lap.Plate?"Figure 6 - splicing plan with splice plates in the span (splicing zone near the inflection point): ":r.Lap.Line?"Figure 6 - splicing plan of the purlin line (one size and one spacing for the whole line): ":"Figure 6 - purlin pieces and laps: ")+r.Lap.Describe());
  if(r.Lap!=null&&r.Lap.Plate&&r.Lap.PlateT>0)rep.Figure(240,RichReport.Raster((g,rc)=>PurlinPlateSplice.DrawDetail(g,rc,i,r.Lap,ReportPaperScope.Body)),"Figure 7 - splice plate in the span, drawn to scale: purlins butted with a 10 mm gap at the point of least moment, flat plate on the web bolted to both ends");
  if(r.Rod!=null&&r.Rod.Rods>0)rep.Figure(230,RichReport.Raster((g,rc)=>PurlinChecks.DrawSagRod(g,rc,i,r.Rod,ReportPaperScope.Body)),"Figure 8 - sag rod Ø"+N(r.Rod.Dia,"0")+" mm: connection at the purlin web and the rod line up the roof slope");
  else if(r.Lap!=null&&!r.Lap.Plate&&(!r.Lap.Line||r.Lap.Spliced.Any()))rep.Figure(260,RichReport.Raster((g,rc)=>PurlinLaps.DrawDetail(g,rc,i,r.Lap,r.Cleat,ReportPaperScope.Body)),(r.Lap.Simple?"Figure 7 - splice at an interior support, simple spans, drawn to scale: purlin ends butted over the cleat, each end bolted to the cleat on its own, no moment passed":r.Lap.Sleeved?"Figure 7 - splice (sleeve) detail at an interior support, drawn to scale: C purlins butted at the support, sleeve of the same C back to back, inner and outer bolt lines, end distance e":"Figure 7 - splice (lap) detail at an interior support, drawn to scale: Z purlins nested, lap-end bolts at a from the support, end distance e past them, cleat bolts through both webs"));
  CalcText.Add(rep,PurlinDesigner.Detailed(i,r),3);
  rep.Signatures("Prepared by","Checked by");return rep.Build();}
 static void Arrow(Graphics g,Color c,PointF a,PointF b,string label,Font f,bool labelAtStart=false){using(var p=new Pen(c,2.2f){EndCap=LineCap.ArrowAnchor})g.DrawLine(p,a,b);using(var br=new SolidBrush(c))g.DrawString(label,f,br,labelAtStart?a.X+4:b.X+4,labelAtStart?a.Y-14:b.Y-6);}
 /* moment along the span from the support (x in m) for w per m; continuous over the sag rods for the weak axis */
 static double M(double x,double L,int spans,bool cantilever,double w){if(cantilever)return -w*(L-x)*(L-x)/2;double a=L/spans;if(spans==1)return w*x*(L-x)/2;
  if(spans==2){double xs=x<=a?x:L-x;return 3*w*a/8*xs-w*xs*xs/2;}
  double xm=x<=a?x:x>=2*a?L-x:-1;if(xm>=0)return 0.4*w*a*xm-w*xm*xm/2;double u=x-a;return -0.1*w*a*a+0.5*w*a*u-w*u*u/2;}
 /* continuous: n spans of ls, each cut into k segments for the weak axis, uniform w on every span */
 static double Cont(double x,double ls,int n,int k,double w){int m=n*k;var ws=Enumerable.Repeat(w,m).ToArray();var ms=ContinuousBeam.SupportMoments(m,ls/k,ws);return ContinuousBeam.Moment(m,ls/k,ws,ms,x);}
 static void Moments(Graphics g,RectangleF rc,PurlinDesignInput i,PurlinDesignResult r,PurlinLoadCase c){g.SmoothingMode=SmoothingMode.AntiAlias;bool cant=i.Support=="Cantilever";int spans=i.SagRods+1,n=i.Spans;float x0=rc.X+60,x1=rc.Right-170;double L=i.Span*n,Ls=i.Span;
  /* beam model (continuous, unequal spans, overhangs): drawn from the purlin line itself */var line=i.BeamModel?i.Line():null;double xa=line!=null?line.Start:0,xb=line!=null?line.End:L;Func<double,float> X=x=>x0+(float)((x-xa)/(xb-xa))*(x1-x0);
  using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var fb=ReportPaperScope.MakeFont(8f,FontStyle.Bold))using(var ink=new SolidBrush(Ink))using(var beam=new Pen(Ink,3)){
   float by=rc.Y+34;g.DrawLine(beam,x0,by,x1,by);g.DrawString(i.IsLine&&n>1?PurlinLaps.SpanText(line.X)+" (continuous)":n>1?n+" spans x L = "+N(Ls,"0.##")+" m (continuous)":"span L = "+N(Ls,"0.##")+" m"+(i.Cl>0?" + overhang":""),f,ink,(x0+x1)/2-30,by-28);
   using(var ld=new Pen(Red,1))for(int k=0;k<=20;k++){float x=x0+(x1-x0)*k/20;g.DrawLine(ld,x,by-16,x,by-3);}using(var ld=new Pen(Red,1))g.DrawLine(ld,x0,by-16,x1,by-16);
   if(cant){using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.Gray,Color.White))g.FillRectangle(hb,x0-10,by-14,10,28);}else foreach(var x in (line!=null?line.X:Enumerable.Range(0,n+1).Select(q=>Ls*q).ToArray()).Select(X))g.FillPolygon(Brushes.DimGray,new[]{new PointF(x,by+2),new PointF(x-7,by+14),new PointF(x+7,by+14)});
   var rods=line!=null?line.Split(spans).X:Enumerable.Range(0,spans*n+1).Select(q=>Ls*q/spans).ToArray();for(int k=1;k<spans*n;k++){if(k%spans==0)continue;float x=X(rods[k]);using(var sr=new Pen(Orange,1.5f){DashStyle=DashStyle.Dash})g.DrawLine(sr,x,by-20,x,by+12);using(var ob=new SolidBrush(Orange))g.DrawString("sag rod",f,ob,x-18,by+14);}
   Action<string,double,bool,float,float,Color,double> diagram=(name,w,weak,top,h,col,peak)=>{var pts=new List<PointF>();double max=0;var vals=new List<double>();BeamLine bl=null;double[] wl=null,ms=null;
    if(line!=null){bl=weak?line.Split(spans):line;wl=line.Loads(w,0,Enumerable.Repeat(false,line.N+(line.Overhangs?2:0)).ToArray());if(weak)wl=BeamLine.SplitLoads(wl,line.N,spans);ms=bl.SupportMoments(wl);}
    for(int k=0;k<=200;k++){double x=xa+(xb-xa)*k/200;double m=bl!=null?bl.Moment(wl,ms,x):M(x,L,weak?spans:1,cant,w);vals.Add(m);max=Math.Max(max,Math.Abs(m));}if(max<=0)max=1;
    float mid=top+h/2;using(var axis=new Pen(Grid,1))g.DrawLine(axis,x0,mid,x1,mid);for(int k=0;k<=200;k++)pts.Add(new PointF(X(xa+(xb-xa)*k/200),mid+(float)(vals[k]/max)*h/2));
    using(var fill=new SolidBrush(Color.FromArgb(50,col))){var poly=new List<PointF>{new PointF(x0,mid)};poly.AddRange(pts);poly.Add(new PointF(x1,mid));g.FillPolygon(fill,poly.ToArray());}using(var p=new Pen(col,1.8f))g.DrawLines(p,pts.ToArray());
    int at=vals.Select((v,k)=>new{v,k}).OrderByDescending(q=>Math.Abs(q.v)).First().k;var pk=pts[at];using(var b=new SolidBrush(col))g.DrawString(N(vals[at],"0.###")+" kN·m",fb,b,pk.X+8,pk.Y+(vals[at]>0?2:-16));
    using(var b=new SolidBrush(col))g.DrawString(name,fb,b,x1+12,mid-14);g.DrawString(weak?"Cy = "+N(r.Cy,"0.#####")+" ("+i.SagRods+" sag rod(s))":"Cx = "+N(r.Cx,"0.###"),f,ink,x1+12,mid+2);g.DrawString((n>1?"design max (live patterns) ":"workbook max ")+N(peak,"0.###"),f,ink,x1+12,mid+14);};
   float band=(rc.Bottom-by-62)/2;diagram("Mx (strong axis), wx = "+N(c.Normal,"0.###"),c.Normal,false,by+30,band-22,Blue,c.Mx);diagram("My (weak axis), wy = "+N(c.Tangential,"0.###"),c.Tangential,true,by+44+band,band-22,Orange,c.My);
   g.DrawString("Sagging drawn below the axis; the weak-axis moment is continuous over the sag rods (support moment = Cy wy L²).",f,ink,new RectangleF(rc.X+10,rc.Bottom-24,rc.Width-20,24));}}
 static void Utilisation(Graphics g,RectangleF rc,PurlinDesignResult r){g.SmoothingMode=SmoothingMode.AntiAlias;var items=r.Cases.Select(c=>new{N=c.Name+(c.Alternate?" (alternate)":"")+(c.Unchecked?" - NOT CHECKED (free flange)":""),V=c.Ratio}).ToList();items.Add(new{N="Live-load deflection",V=r.LiveDeflection/r.LiveLimit});items.Add(new{N="Total-load deflection",V=r.TotalDeflection/r.TotalLimit});items.Add(new{N="Wind deflection (0.42 C&C)",V=r.WindLimit>0?r.WindDeflection/r.WindLimit:0});
  float label=rc.Width*0.38f,x0=rc.X+label,w=rc.Width-label-60,y=rc.Y+12;double max=Math.Max(1.2,items.Max(q=>q.V));
  using(var f=ReportPaperScope.MakeFont(ReportPaperScope.Body))using(var ink=new SolidBrush(Ink))using(var ok=new SolidBrush(Green))using(var ng=new SolidBrush(Red)){foreach(var q in items){g.DrawString(q.N,f,ink,new RectangleF(rc.X+8,y,label-12,16));g.FillRectangle(q.V<=1?ok:ng,x0,y+3,(float)(w*Math.Min(q.V,max)/max),10);g.DrawString(N(q.V,"0.00"),f,ink,x0+(float)(w*Math.Min(q.V,max)/max)+4,y);y+=18;}
   float one=x0+(float)(w/max);using(var lim=new Pen(Ink,1.2f){DashStyle=DashStyle.Dash})g.DrawLine(lim,one,rc.Y+6,one,y+2);g.DrawString("1.00",f,ink,one-10,y+2);}}
}
}
