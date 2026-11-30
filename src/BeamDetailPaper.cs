using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Beam elevation and sections for the printed bar bending schedule (owner, 19 November 2026: "Hindi mo sinama yung section ng
   beam at elevation sa report? Para ma visualize clearly? Gamit ng A3 para ok"). Drawn in points on A3: the elevation of a beam
   line with supports, every bar on its own lane with its mark, hooks, laps, allowed splice zones, hoop zones and spacing, cut-off
   and span dimensions; then the sections at the left face, midspan and right face of every span at a standard scale. */
static class BeamDetailPaper {
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 const float SectionBoxW=150,SectionBoxH=232,ElevationH=300;
 static bool Longitudinal(CutPiece p){return BeamCutting.Longitudinal(p);}
 static Color BarColor(CutPiece p){if(p.Shape=="REVIEW")return Color.Firebrick;if(p.Location.Contains("continuous"))return p.Top?Color.FromArgb(25,90,160):Color.FromArgb(20,120,90);return p.Top?Color.FromArgb(95,135,200):Color.FromArgb(70,160,115);}
 static string F0(double v){return v.ToString("0",Inv);}
 /* section cuts of a line: left face, midspan, right face of every span (metres along the line) */
 internal static List<KeyValuePair<string,double>> Cuts(CutLineGeometry geo){var list=new List<KeyValuePair<string,double>>();for(int j=0;j<geo.Ln.Length;j++){double d=geo.Depth[j],a=geo.FaceLeft[j],b=geo.FaceRight[j];double off=Math.Min(Math.Max(.15,d/2),(b-a)/4);
   list.Add(new KeyValuePair<string,double>((j+1)+"A",a+off));list.Add(new KeyValuePair<string,double>((j+1)+"B",(a+b)/2));list.Add(new KeyValuePair<string,double>((j+1)+"C",b-off));}return list;}
 /* long beam lines (owner, 19 November 2026: "Pano if 10-20 spans ang beam") are drawn in strips of whole spans of about
    21 m or less, so that the elevation stays near 1:55 on A3; strips meet at match lines */
 internal static List<int[]> Strips(CutLineGeometry geo,double maxLength=21.5){var list=new List<int[]>();int n=geo.Ln.Length,from=0;
  for(int j=0;j<n;j++){double len=geo.SupportStart[j+1]+geo.SupportWidth[j+1]-geo.SupportStart[from];if(j>from&&len>maxLength){list.Add(new[]{from,j-1});from=j;}}list.Add(new[]{from,n-1});return list;}
 /* identical sections (same beam, bars, hoops and position) are drawn once and marked typical */
 internal sealed class SectionGroup {public string Name;public double X;public List<string> Same=new List<string>();}
 /* "1A, 2A, 3A, 5A" -> "1A to 3A, 5A" */
 internal static string Compact(List<string> names){var parts=new List<string>();foreach(var byLetter in names.GroupBy(n=>n.Substring(n.Length-1))){var nums=byLetter.Select(n=>int.Parse(n.Substring(0,n.Length-1),Inv)).OrderBy(v=>v).ToList();int i=0;while(i<nums.Count){int k=i;while(k+1<nums.Count&&nums[k+1]==nums[k]+1)k++;parts.Add(k-i>=2?nums[i]+byLetter.Key+" to "+nums[k]+byLetter.Key:string.Join(", ",nums.Skip(i).Take(k-i+1).Select(v=>v+byLetter.Key)));i=k+1;}}return string.Join(", ",parts);}
 /* sections named by the beam mark and position, not "1A / 1B" (owner, 22 November 2026: "hindi ba dapat section ng beam mark ang
    ilagay, kasi nakakalito sa schedule din ng bar mark"): 1B-001 L / M / R; a mark used in more than one span of the line adds the span */
 internal static string CutLabel(CutLineGeometry geo,string key,bool words=false){int j;if(geo==null||key.Length<2||!int.TryParse(key.Substring(0,key.Length-1),NumberStyles.Integer,Inv,out j)||j<1||j>geo.Marks.Length)return key;j--;
  string pos=key.EndsWith("A")?(words?"LEFT":"L"):key.EndsWith("B")?(words?"MIDSPAN":"M"):(words?"RIGHT":"R");string mark=geo.Marks[j];bool repeated=geo.Marks.Count(m=>m==mark)>1;return words?mark+"  "+pos:mark+(repeated?" (span "+(j+1)+")":"")+" "+pos;}
 internal static List<SectionGroup> Groups(CutResult r,CutLineGeometry geo){var pieces=r.Pieces.Where(p=>p.Line==geo.Line).ToList();var list=new List<SectionGroup>();var index=new Dictionary<string,SectionGroup>();
  foreach(var c in Cuts(geo)){int j=0;for(int q=0;q<geo.Ln.Length;q++)if(c.Value>=geo.SupportStart[q])j=q;var here=pieces.Where(p=>(Longitudinal(p)||p.Location.StartsWith("Side-face"))&&p.Start<=c.Value+1e-9&&p.End>=c.Value-1e-9).ToList();
   var zone=j<geo.Ties.Count?geo.Ties[j].FirstOrDefault(z=>c.Value-geo.FaceLeft[j]>=z.From-1e-9&&c.Value-geo.FaceLeft[j]<=z.To+1e-9):null;
   string key=c.Key.Substring(c.Key.Length-1)+"|"+geo.Marks[j]+"|"+F0(geo.Width[j]*1000)+"x"+F0(geo.Depth[j]*1000)+"|"+F0(geo.Slab[j]*1000)+"|"+string.Join(",",here.GroupBy(p=>(p.Top?"T":p.Location.StartsWith("Side-face")?"S":"B")+p.Diameter).OrderBy(q=>q.Key).Select(q=>q.Key+"x"+q.Sum(p=>p.PerLine)))+"|"+(zone==null?"-":zone.Legs+"L"+zone.Dia+"@"+F0(zone.Spacing*1000));
   SectionGroup grp;if(index.TryGetValue(key,out grp)){grp.Same.Add(c.Key);continue;}grp=new SectionGroup{Name=c.Key,X=c.Value};grp.Same.Add(c.Key);index[key]=grp;list.Add(grp);}return list;}
 /* height of the figure for a line at the given width */
 internal static float Height(CutLineGeometry geo,float width){int perRow=Math.Max(1,(int)(width/SectionBoxW));int rows=(Cuts(geo).Count+perRow-1)/perRow;return ElevationH+rows*SectionBoxH+10;}
 internal static int SectionRows(CutResult r,CutLineGeometry geo,float width){int perRow=Math.Max(1,(int)(width/SectionBoxW));return (Groups(r,geo).Count+perRow-1)/perRow;}
 internal static float SectionsHeight(int rows){return rows*SectionBoxH+10;}
 /* bar marks in an outlined tag, so they read apart from beam marks (owner, 22 November 2026: "mas distinctive bar mark, na separate
    sa beam mark") */
 internal static RectangleF MarkTag(Graphics g,string text,Font f,Color c,float x,float y){/* bold, no outline (owner, 22 November 2026: "nilagyan mo ng bilog yung bar mark di na mabasa") */
  using(var bold=new Font(f.FontFamily,f.Size,FontStyle.Bold,f.Unit)){var sz=g.MeasureString(text,bold);var r=new RectangleF(x,y,sz.Width,sz.Height-1);using(var bg=new SolidBrush(Color.FromArgb(235,255,255,255)))g.FillRectangle(bg,r);using(var b=new SolidBrush(c))g.DrawString(text,bold,b,x,y-.5f);return r;}}
 static Font Small(){return new Font(ReportPaperScope.Font,7f,FontStyle.Regular,GraphicsUnit.Point);}
 static Font Bold(){return new Font(ReportPaperScope.Font,ReportPaperScope.Body,FontStyle.Bold,GraphicsUnit.Point);}
 static void Center(Graphics g,string t,Font f,Brush b,float cx,float y){var sz=g.MeasureString(t,f);g.DrawString(t,f,b,cx-sz.Width/2,y);}
 static void DimH(Graphics g,Pen pen,Font f,Brush b,float a,float c,float y,string text){g.DrawLine(pen,a-3,y,c+3,y);foreach(var x in new[]{a,c}){g.DrawLine(pen,x,y-4,x,y+4);using(var t=new Pen(pen.Color,Math.Max(1f,pen.Width*1.8f)))g.DrawLine(t,x-2.2f,y+2.2f,x+2.2f,y-2.2f);}var sz=g.MeasureString(text,f);if(c-a>sz.Width+2)g.DrawString(text,f,b,(a+c)/2-sz.Width/2,y-sz.Height);else g.DrawString(text,f,b,(a+c)/2-sz.Width/2,y+1);}
 /* lanes: the pieces of one lapped bar stay on one lane so the lap reads as two bars side by side with the crank (owner, 20 November
    2026: "ayusin mo na lang yung naka cranked na lapping") */
 internal static Dictionary<CutPiece,int> AssignLanes(IEnumerable<CutPiece> pieces,out int count){var lane=new Dictionary<CutPiece,int>();Func<CutPiece,string> run=p=>{string id=p.Id??"";int t=id.IndexOf('~');if(t>=0)id=id.Substring(0,t);return id.Contains(".")?id.Substring(0,id.LastIndexOf('.')):id;};
  var runs=pieces.GroupBy(run).Select(q=>q.ToList()).OrderBy(q=>q.Any(p=>p.Location.Contains("continuous"))?0:1).ThenBy(q=>q.Min(p=>p.Start)).ToList();var ends=new List<double>();
  foreach(var list in runs){double start=list.Min(p=>p.Start),end=list.Max(p=>p.End);int k=ends.FindIndex(e=>e<start-1e-6);if(k<0){ends.Add(end);k=ends.Count-1;}else ends[k]=end;foreach(var p in list)lane[p]=k;}count=ends.Count;return lane;}
 /* a bar along the beam; a bar cranked at its lap (K4 / K5) shows the crank (owner, 20 November 2026: "yung bar shape ng lapping sa
    elevation di naman pinapakita"): the lap length A sits offset towards the inside of the beam, then the crank B returns to the bar line */
 internal static void BarLine(Graphics g,Pen pen,CutPiece p,float a,float b,float y,Func<double,float> X){if(p.ShapeCode==null||!p.ShapeCode.StartsWith("CRANK")||p.DimA<=0){g.DrawLine(pen,a,y,b,y);return;}
  float off=p.Top?4f:-4f,xa=X(p.Start+p.DimA/1000.0),xb=Math.Max(X(p.Start+(p.DimA+p.DimB)/1000.0),xa+4);if(xb>=b){g.DrawLine(pen,a,y,b,y);return;}g.DrawLines(pen,new[]{new PointF(a,y+off),new PointF(xa,y+off),new PointF(xb,y),new PointF(b,y)});}
 /* ---------------- elevation ---------------- */
 public static void DrawElevation(Graphics g,RectangleF area,CutResult r,CutLineGeometry geo,int fromSpan=0,int toSpan=-1){if(toSpan<0)toSpan=geo.Ln.Length-1;double w0=geo.SupportStart[fromSpan],w1=geo.SupportStart[toSpan+1]+geo.SupportWidth[toSpan+1];bool whole=fromSpan==0&&toSpan==geo.Ln.Length-1;var pieces=r.Pieces.Where(p=>p.Line==geo.Line).ToList();g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var small=Small())using(var bold=Bold())using(var ink=new SolidBrush(PowTheme.Ink))using(var muted=new SolidBrush(PowTheme.Muted))using(var dim=new Pen(PowTheme.Muted,.6f)){
   g.DrawString("ELEVATION - BEAM LINE "+geo.Line+(whole?"":"  -  SPANS "+(fromSpan+1)+" TO "+(toSpan+1)+" OF "+geo.Ln.Length)+"  ("+string.Join(", ",geo.Marks.Skip(fromSpan).Take(toSpan-fromSpan+1).Distinct())+")",bold,ink,area.Left+6,area.Top+4);
   double scaleRatio=(w1-w0)*1000/((area.Width-60)/72*25.4);
   /* lanes */
   var lane=new Dictionary<CutPiece,int>();int[] lanes=new int[2];foreach(bool top in new[]{true,false}){int cnt;foreach(var kv in AssignLanes(pieces.Where(x=>Longitudinal(x)&&x.Top==top),out cnt))lane[kv.Key]=kv.Value;lanes[top?0:1]=cnt;}
   float x0=area.Left+30,width=area.Width-60;Func<double,float> X=x=>(float)(x0+(x-w0)/(w1-w0)*width);var outerClip=g.Clip;g.SetClip(new RectangleF(X(w0)-18,area.Top,X(w1)-X(w0)+36,area.Height));
   /* bar labels (owner, 20 November 2026: "overcrowded yung labels ng beam elevation"): mark and bars only (cut lengths are in the
      schedule), each placed in the nearest label row where it does not touch another label */
   var shown=pieces.Where(x=>Longitudinal(x)&&x.End>w0+1e-6&&x.Start<w1-1e-6).ToList();var labelText=new Dictionary<CutPiece,string>();var labelRow=new Dictionary<CutPiece,int>();var labelX=new Dictionary<CutPiece,float>();int[] rows=new int[2];
   /* the bar codes are given in the bar details under the elevation (owner, 21 November 2026: "ilagay na lang sa labas ng elevation
      yung main bars"), so the elevation keeps only the bars */
   if(false)foreach(bool top in new[]{true,false}){var used=new List<List<float[]>>();/* lapped pieces of one bar share one label, as in the RCDC drawings: T1+T2-5NOS-T16 */
     foreach(var run in shown.Where(x=>x.Top==top).GroupBy(x=>x.Id.Contains(".")?x.Id.Substring(0,x.Id.LastIndexOf('.')):x.Id).Select(q=>q.OrderBy(x=>x.Start).ToList()).OrderBy(q=>(Math.Max(q[0].Start,w0)+Math.Min(q[0].End,w1))/2)){var p0=run[0];string t=string.Join("+",run.Select(x=>x.Short))+" - "+p0.PerLine+" NOS. Ø"+p0.Diameter;float tw=g.MeasureString(t,small).Width;float vm=(Math.Max(X(p0.Start),X(w0))+Math.Min(X(p0.End),X(w1)))/2;float lx=Math.Max(area.Left+2,Math.Min(area.Right-tw-2,vm-tw/2));
     int row=used.FindIndex(list=>list.All(q=>lx>q[1]+8||lx+tw<q[0]-8));if(row<0){used.Add(new List<float[]>());row=used.Count-1;}used[row].Add(new[]{lx,lx+tw});foreach(var p in run){labelText[p]=p==p0?t:null;labelRow[p]=row;labelX[p]=lx;}}rows[top?0:1]=used.Count;}
   float labelRowsTop=Math.Max(1,rows[0])*11,beamTop=area.Top+58+labelRowsTop,beamH,beamBottom;/* the depth at the same scale as the length (owner, 22 November 2026: "diba naka scale yung Length sa height?"), enlarged only when the bar lanes would not fit */
   {float ppm=X(w0+1)-X(w0);float trueH=(float)(geo.Depth.Max()*ppm),need=(Math.Max(1,lanes[0])+Math.Max(1,lanes[1]))*6+18;beamH=Math.Max(trueH,need);beamBottom=beamTop+beamH;
    var capState=g.Save();g.Clip=outerClip;g.DrawString((beamH<=trueH+.5f?"Scale 1:"+F0(scaleRatio)+" on A3, length and depth":"Horizontal scale 1:"+F0(scaleRatio)+" on A3; depth enlarged "+(beamH/trueH).ToString("0.0",CultureInfo.InvariantCulture)+"x to fit the bar layers")+". Bar codes and cut lengths in the bar details below.",small,muted,area.Left+6,area.Top+16);g.Restore(capState);}
   Func<CutPiece,float> laneY=p=>{int k;lane.TryGetValue(p,out k);float off=7+k*6;return p.Top?beamTop+off:beamBottom-off;};
   /* supports */
   using(var hatch=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(150,150,150),Color.FromArgb(238,238,238)))using(var edge=new Pen(Color.Gray,.8f))for(int i=fromSpan;i<=toSpan+1;i++){float a=X(geo.SupportStart[i]),b=X(geo.SupportStart[i]+geo.SupportWidth[i]);g.FillRectangle(hatch,a,beamTop-22,b-a,beamH+44);g.DrawRectangle(edge,a,beamTop-22,b-a,beamH+44);Center(g,"S"+(i+1),bold,ink,(a+b)/2,beamTop-labelRowsTop-26);}
   /* allowed splice zones */
   /* allowed splice zones are given as dimensions under the beam (owner: "alisin mo na yung splice zone, label na lang or dimension") */
   using(var outline=new Pen(PowTheme.Ink,1.1f))g.DrawRectangle(outline,X(w0),beamTop,X(w1)-X(w0),beamH);
   /* hoops: ticks at their spacing; zone labels below the beam */
   float below=beamBottom+22;var hoopLabels=new List<object[]>();
   float tieTop=beamTop+beamH*.22f,tieBottom=beamBottom-beamH*.22f;/* stirrup ticks kept off the bar lines */using(var tie=new Pen(Color.FromArgb(160,160,160),.5f))using(var lapTie=new Pen(Color.FromArgb(200,110,20),.6f))for(int j=fromSpan;j<geo.Ties.Count&&j<=toSpan;j++){foreach(var q in BeamCutting.StirrupDrawing(geo,pieces,j))g.DrawLine(q.Value?lapTie:tie,X(q.Key),tieTop,X(q.Key),tieBottom);foreach(var z in geo.Ties[j]){if(z.Count<=0||z.Spacing<=0)continue;
     float a=X(geo.FaceLeft[j]+z.From),b=X(geo.FaceLeft[j]+z.To);var hp=pieces.FirstOrDefault(x=>x.ShapeCode=="HOOP"&&x.Location.StartsWith("Stirrups, span "+(j+1)+" "+z.Name+" "));string t=hp!=null?hp.Short+" - "+hp.PerLine+" NOS. Ø"+z.Dia+" @ "+F0(z.Spacing*1000)+" ("+z.Legs+"L)":z.Legs+"L-Ø"+z.Dia+" @ "+F0(z.Spacing*1000);hoopLabels.Add(new object[]{a,b,t});}}
   /* hoop zones: dimension lines in one row, their labels (RCDC style S13-15NOS-T10-@100) in as many rows as they need above it */
   float hoopLine;{var used=new List<List<float[]>>();var place=new List<object[]>();foreach(var hl in hoopLabels){float a=(float)hl[0],b=(float)hl[1];string t=(string)hl[2];float tw=g.MeasureString(t,small).Width;float lx=(a+b)/2-tw/2;int row=used.FindIndex(list=>list.All(q=>lx>q[1]+6||lx+tw<q[0]-6));if(row<0){used.Add(new List<float[]>());row=used.Count-1;}used[row].Add(new[]{lx,lx+tw});place.Add(new object[]{a,b,t,lx,row});}
    hoopLine=below+Math.Max(1,used.Count)*11+4;foreach(var pl in place){float a=(float)pl[0],b=(float)pl[1];DimH(g,dim,small,muted,a,b,hoopLine,"");int row=(int)pl[4];float ty=hoopLine-14-(used.Count-1-row)*11;g.DrawString((string)pl[2],small,muted,(float)pl[3],ty);}}
   /* extra hoops over laps (418.6.3.3) */
   /* (drawn with the stirrups, in orange) */
   /* layer spacer bars (end view across the beam) between the first and second lane of the face */
   /* (shown in the sections, not in the elevation) */
   /* bars with leaders to their labels */
   /* side face bars (SFR) at mid-depth, dashed */using(var sfp=new Pen(Color.FromArgb(120,120,120),1.1f){DashStyle=DashStyle.Dash})foreach(var sf in pieces.Where(x=>x.Location.StartsWith("Side-face")&&x.End>w0+1e-6&&x.Start<w1-1e-6)){float ym=(beamTop+beamBottom)/2;g.DrawLine(sfp,X(Math.Max(sf.Start,w0)),ym,X(Math.Min(sf.End,w1)),ym);}
   /* layer spacer bars (Ø25, Grade 40) seen end-on between the 1st and 2nd layer (owner, 22 November 2026: "bat di nakikita yung 25mm dia bar separator") */
   using(var spb=new SolidBrush(Color.FromArgb(150,110,60)))foreach(var sp in pieces.Where(x=>x.Location.StartsWith("Layer spacer")&&x.End>w0+1e-6&&x.Start<w1-1e-6)){int count=Math.Max(1,sp.PerLine);float y=sp.Top?beamTop+10:beamBottom-10;float d=3.6f;
    for(int q=0;q<count;q++){double xm=count==1?(sp.Start+sp.End)/2:sp.Start+(sp.End-sp.Start)*q/(count-1);if(xm<w0||xm>w1)continue;float px=X(xm);g.FillEllipse(spb,px-d/2,y-d/2,d,d);}}
   foreach(var p in pieces.Where(x=>Longitudinal(x)&&x.End>w0+1e-6&&x.Start<w1-1e-6)){float y=laneY(p),a=X(p.Start),b=X(p.End);using(var pen=new Pen(BarColor(p),1.4f)){BarLine(g,pen,p,a,b,y,X);if(p.ShapeCode=="HOOK1"||p.ShapeCode=="HOOK2"||p.ShapeCode=="CRANKHOOK"){float hook=p.Top?12:-12;if(p.Start<=geo.Cover+1e-6)g.DrawLine(pen,a,y,a,y+hook);if(p.End>=geo.Total-geo.Cover-1e-6)g.DrawLine(pen,b,y,b,y+hook);}}
    if(!labelText.ContainsKey(p))continue;int k=labelRow[p];string t=labelText[p];if(t==null)continue;var sz=g.MeasureString(t,small);float va=Math.Max(a,X(w0)),vb=Math.Min(b,X(w1)),vm=(va+vb)/2;float lx=labelX[p],ly=p.Top?beamTop-13-k*11:beamBottom+2+k*11;vm=Math.Max(lx+2,Math.Min(lx+sz.Width-2,vm));
    using(var lead=new Pen(Color.FromArgb(140,BarColor(p)),.5f))g.DrawLine(lead,vm,y,vm,p.Top?ly+sz.Height-2:ly+2);using(var bg=new SolidBrush(Color.FromArgb(225,255,255,255)))g.FillRectangle(bg,lx,ly,sz.Width,sz.Height-2);using(var tb=new SolidBrush(BarColor(p)))g.DrawString(t,small,tb,lx,ly-1);}
   /* spans left out of the estimate: greyed, only the dowels of the spans beside them */
   if(geo.Included!=null)for(int j=fromSpan;j<=toSpan&&j<geo.Included.Length;j++)if(!geo.Included[j]){float a=X(geo.FaceLeft[j]),b=X(geo.FaceRight[j]);var box=new RectangleF(a,beamTop-4,b-a,beamH+8);using(var veil=new SolidBrush(Color.FromArgb(150,236,238,240)))g.FillRectangle(veil,box);using(var hatch=new HatchBrush(HatchStyle.WideUpwardDiagonal,Color.FromArgb(70,120,120,120),Color.Transparent))g.FillRectangle(hatch,box);using(var dash=new Pen(Color.FromArgb(150,150,150),.6f){DashStyle=DashStyle.Dash})g.DrawRectangle(dash,box.X,box.Y,box.Width,box.Height);
    string t="SPAN "+(j+1)+" NOT INCLUDED - dowels (abang) only";var sz=g.MeasureString(t,bold);if(sz.Width<box.Width-6)using(var bg=new SolidBrush(Color.FromArgb(230,255,255,255))){float tx=a+(b-a-sz.Width)/2,ty=beamTop+beamH/2-sz.Height/2;g.FillRectangle(bg,tx-2,ty,sz.Width+4,sz.Height);g.DrawString(t,bold,Brushes.DimGray,tx,ty);}}
   /* laps */
   /* laps as a bracket beside the lapped bars, no filled box */
   using(var lapPen=new Pen(Color.FromArgb(220,130,20),.9f))foreach(var c in r.Splices.Where(c=>c.Line==geo.Line&&c.To>w0&&c.From<w1)){var piece=pieces.FirstOrDefault(p=>p.Id.StartsWith(c.Bar+".")&&Math.Abs(p.End-c.To)<1e-6);bool top=piece!=null&&piece.Top;int n=Math.Max(1,top?lanes[0]:lanes[1]);float y=top?beamTop+10+n*6:beamBottom-10-n*6;float a=X(c.From),b=X(c.To);
    var col=c.Ok?Color.FromArgb(220,130,20):Color.Firebrick;lapPen.Color=col;g.DrawLine(lapPen,a,y,b,y);g.DrawLine(lapPen,a,y-3,a,y+3);g.DrawLine(lapPen,b,y-3,b,y+3);string lt="LAP "+F0(c.Lap*1000)+(c.Ok?"":" NG");var lsz=g.MeasureString(lt,small);float ly=top?y+1:y-lsz.Height;using(var bg=new SolidBrush(Color.FromArgb(235,255,255,255)))g.FillRectangle(bg,(a+b)/2-lsz.Width/2,ly,lsz.Width,lsz.Height-2);using(var tb=new SolidBrush(col))g.DrawString(lt,small,tb,(a+b)/2-lsz.Width/2,ly-1);}
   /* section cuts */
   using(var cut=new Pen(Color.FromArgb(200,40,40),.9f){DashStyle=DashStyle.DashDot})foreach(var c in Cuts(geo).Where(q=>q.Value>w0&&q.Value<w1)){float px=X(c.Value);g.DrawLine(cut,px,beamTop-8,px,beamBottom+9);/* the cut name at mid-depth, clear of the bar labels */var cutName=c.Key.EndsWith("A")?"L":c.Key.EndsWith("B")?"M":"R";/* the beam mark is on the span dimension; the section titles read mark + LEFT / MIDSPAN / RIGHT */var csz=g.MeasureString(cutName,small);float cyc=beamBottom+9;using(var bg=new SolidBrush(Color.White))g.FillRectangle(bg,px-csz.Width/2,cyc,csz.Width,csz.Height-2);using(var b=new SolidBrush(Color.FromArgb(200,40,40)))g.DrawString(cutName,small,b,px-csz.Width/2,cyc-1);}
   /* dimensions (owner, 21 November 2026: "masmaayos at masmaganda na dimensions"): one chain of supports and clear spans, one chain
      of the 2h zones and the allowed splice zone of each span, then the overall length; extension lines from the beam faces */
   float dy=hoopLine+18;
   using(var ext=new Pen(Color.FromArgb(185,185,185),.4f))for(int i=fromSpan;i<=toSpan+1;i++)foreach(var ex in new[]{geo.SupportStart[i],geo.SupportStart[i]+geo.SupportWidth[i]}){float px=X(ex);g.DrawLine(ext,px,beamBottom+24,px,dy+37);}
   for(int i=fromSpan;i<=toSpan+1;i++)DimH(g,dim,small,muted,X(geo.SupportStart[i]),X(geo.SupportStart[i]+geo.SupportWidth[i]),dy,F0(geo.SupportWidth[i]*1000));
   for(int j=fromSpan;j<=toSpan;j++)DimH(g,dim,small,ink,X(geo.FaceLeft[j]),X(geo.FaceRight[j]),dy,"Ln "+F0(geo.Ln[j]*1000)+"  ("+geo.Marks[j]+" "+F0(geo.Width[j]*1000)+"x"+F0(geo.Depth[j]*1000)+")");
   float zy=dy+15;bool sameZones=true;var green=Color.FromArgb(40,120,75);
   for(int j=fromSpan;j<=toSpan;j++){double a=geo.FaceLeft[j],b=geo.FaceRight[j];var tz=geo.TopZones.Where(q=>q[0]<b&&q[1]>a).ToList();var bz=geo.BottomZones.Where(q=>q[0]<b&&q[1]>a).ToList();
    bool same=tz.Count==1&&bz.Count==1&&Math.Abs(tz[0][0]-bz[0][0])<1e-6&&Math.Abs(tz[0][1]-bz[0][1])<1e-6;if(!same){if(tz.Count>0||bz.Count>0)sameZones=false;continue;}
    double z0=Math.Max(a,tz[0][0]),z1=Math.Min(b,tz[0][1]);using(var zp=new Pen(Color.FromArgb(60,140,90),.6f))using(var zb=new SolidBrush(green)){if(z0>a+1e-6)DimH(g,dim,small,muted,X(a),X(z0),zy,(Math.Abs(z0-a-2*geo.Depth[j])<1e-6?"2h ":"")+F0((z0-a)*1000));DimH(g,zp,small,zb,X(z0),X(z1),zy,"splice "+F0((z1-z0)*1000));if(z1<b-1e-6)DimH(g,dim,small,muted,X(z1),X(b),zy,(Math.Abs(b-z1-2*geo.Depth[j])<1e-6?"2h ":"")+F0((b-z1)*1000));}}
   DimH(g,dim,small,ink,X(w0),X(w1),dy+34,whole?"overall "+F0(geo.Total*1000):"S"+(fromSpan+1)+" to S"+(toSpan+2)+": "+F0((w1-w0)*1000)+"  (line overall "+F0(geo.Total*1000)+")");
   if(!sameZones){Action<List<double[]>,float,string> zoneDims=(zones,zy2,name)=>{using(var zp=new Pen(Color.FromArgb(60,140,90),.6f))foreach(var z in zones.Where(q=>q[1]>w0&&q[0]<w1)){float za=X(Math.Max(z[0],w0)),zb=X(Math.Min(z[1],w1));DimH(g,zp,small,new SolidBrush(green),za,zb,zy2,name+" "+F0((Math.Min(z[1],w1)-Math.Max(z[0],w0))*1000));}};
    zoneDims(geo.TopZones,dy+50,"splice zone, top");zoneDims(geo.BottomZones,dy+64,"splice zone, bottom");}
   g.Clip=outerClip;
   /* match lines where a strip meets the next one */
   using(var match=new Pen(Color.FromArgb(120,60,160),1.2f){DashStyle=DashStyle.DashDotDot}){if(fromSpan>0){float mx=X(w0+geo.SupportWidth[fromSpan]/2);g.DrawLine(match,mx,beamTop-40,mx,dy+50);g.DrawString("MATCH LINE S"+(fromSpan+1)+" (previous strip)",small,new SolidBrush(Color.FromArgb(120,60,160)),mx+3,dy+40);}
    if(toSpan<geo.Ln.Length-1){float mx=X(w1-geo.SupportWidth[toSpan+1]/2);g.DrawLine(match,mx,beamTop-40,mx,dy+50);var t="MATCH LINE S"+(toSpan+2)+" (next strip)";var sz=g.MeasureString(t,small);g.DrawString(t,small,new SolidBrush(Color.FromArgb(120,60,160)),mx-sz.Width-3,dy+40);}}
   /* legend */
   float lx2=area.Left+8,ly2=area.Bottom-14;foreach(var item in new[]{new{T="Top continuous",C=Color.FromArgb(25,90,160)},new{T="Top extra",C=Color.FromArgb(95,135,200)},new{T="Bottom continuous",C=Color.FromArgb(20,120,90)},new{T="Bottom extra",C=Color.FromArgb(70,160,115)},new{T="Lap (Class B)",C=Color.FromArgb(230,140,20)},new{T="Extra hoops over lap",C=Color.FromArgb(200,110,20)},new{T="Allowed splice zone (dimension)",C=Color.FromArgb(60,140,90)},new{T="Section cut",C=Color.FromArgb(200,40,40)}}){using(var b=new SolidBrush(item.C))g.FillRectangle(b,lx2,ly2+3,12,6);g.DrawString(item.T,small,muted,lx2+15,ly2);lx2+=g.MeasureString(item.T,small).Width+28;}}}
 /* ---------------- bar details under the elevation ----------------
    (owner, 21 November 2026: "ilagay na lang sa labas ng elevation yung main bars, nasa baba niya lagyan mo ng main top straight bars
    ilagay mo yung code, tapos sa baba niya cut top bars etc"): the bars of each group on their own lanes at the elevation's horizontal
    scale, with the RCDC code and cut length of every piece */
 /* the elevation figure fits its content (no empty band above the legend): label row, beam, cut names, up to three hoop label rows,
    the dimension chains and the legend */
 internal static float ElevationHeight(CutResult r,CutLineGeometry geo){var pieces=r.Pieces.Where(p=>p.Line==geo.Line&&Longitudinal(p)).ToList();int a,b;AssignLanes(pieces.Where(p=>p.Top),out a);AssignLanes(pieces.Where(p=>!p.Top),out b);
  float beamH=Math.Max(64,Math.Min(96,(a+b)*7+40));bool same=true;for(int j=0;j<geo.Ln.Length;j++){double fa=geo.FaceLeft[j],fb=geo.FaceRight[j];var tz=geo.TopZones.Where(q=>q[0]<fb&&q[1]>fa).ToList();var bz=geo.BottomZones.Where(q=>q[0]<fb&&q[1]>fa).ToList();if(!(tz.Count==1&&bz.Count==1&&Math.Abs(tz[0][0]-bz[0][0])<1e-6&&Math.Abs(tz[0][1]-bz[0][1])<1e-6)&&(tz.Count>0||bz.Count>0))same=false;}
  return 69+beamH+22+3*11+4+18+34+(same?14:44)+22;}
 const float DetailLane=19,DetailHead=13;
 static List<KeyValuePair<string,List<CutPiece>>> DetailGroups(CutResult r,CutLineGeometry geo,double w0,double w1){var pieces=r.Pieces.Where(p=>p.Line==geo.Line&&Longitudinal(p)&&p.End>w0+1e-6&&p.Start<w1-1e-6).ToList();Func<CutPiece,bool> main=p=>p.Location.Contains("continuous");
  var list=new List<KeyValuePair<string,List<CutPiece>>>{new KeyValuePair<string,List<CutPiece>>("MAIN TOP STRAIGHT BARS",pieces.Where(p=>p.Top&&main(p)).ToList()),new KeyValuePair<string,List<CutPiece>>("CUT TOP BARS",pieces.Where(p=>p.Top&&!main(p)).ToList()),
   new KeyValuePair<string,List<CutPiece>>("MAIN BOTTOM STRAIGHT BARS",pieces.Where(p=>!p.Top&&main(p)).ToList()),new KeyValuePair<string,List<CutPiece>>("CUT BOTTOM BARS",pieces.Where(p=>!p.Top&&!main(p)).ToList()),
   /* side face reinforcement (SFR), both faces */new KeyValuePair<string,List<CutPiece>>("SIDE FACE BARS (SFR, both faces)",r.Pieces.Where(p=>p.Line==geo.Line&&p.Location.StartsWith("Side-face")&&p.End>w0+1e-6&&p.Start<w1-1e-6).ToList())};return list.Where(q=>q.Value.Count>0).ToList();}
 static double[] Window(CutLineGeometry geo,int fromSpan,int toSpan){if(toSpan<0)toSpan=geo.Ln.Length-1;return new[]{geo.SupportStart[fromSpan],geo.SupportStart[toSpan+1]+geo.SupportWidth[toSpan+1]};}
 internal static float BarDetailsHeight(CutResult r,CutLineGeometry geo,int fromSpan=0,int toSpan=-1){var w=Window(geo,fromSpan,toSpan);float h=24;foreach(var grp in DetailGroups(r,geo,w[0],w[1])){int n;AssignLanes(grp.Value,out n);h+=DetailHead+Math.Max(1,n)*DetailLane+8;}return h+6;}
 public static void DrawBarDetails(Graphics g,RectangleF area,CutResult r,CutLineGeometry geo,int fromSpan=0,int toSpan=-1){if(toSpan<0)toSpan=geo.Ln.Length-1;var w=Window(geo,fromSpan,toSpan);double w0=w[0],w1=w[1];g.SmoothingMode=SmoothingMode.AntiAlias;
  float x0=area.Left+30,width=area.Width-60;Func<double,float> X=x=>(float)(x0+(x-w0)/(w1-w0)*width);
  using(var small=Small())using(var bold=Bold())using(var ink=new SolidBrush(PowTheme.Ink))using(var muted=new SolidBrush(PowTheme.Muted)){
   g.DrawString("BAR DETAILS - BEAM LINE "+geo.Line+"  (same horizontal scale as the elevation; code, cut length)",bold,ink,area.Left+6,area.Top+2);
   float y=area.Top+20;var groups=DetailGroups(r,geo,w0,w1);float bottom=area.Top+BarDetailsHeight(r,geo,fromSpan,toSpan)-6;
   /* faint support bands so the bars line up with the elevation */
   using(var band=new SolidBrush(Color.FromArgb(244,244,242)))using(var edge=new Pen(Color.FromArgb(205,205,205),.4f){DashStyle=DashStyle.Dash})for(int i=fromSpan;i<=toSpan+1;i++){float a=X(geo.SupportStart[i]),b=X(geo.SupportStart[i]+geo.SupportWidth[i]);g.FillRectangle(band,a,y,b-a,bottom-y);g.DrawLine(edge,a,y,a,bottom);g.DrawLine(edge,b,y,b,bottom);Center(g,"S"+(i+1),small,muted,(a+b)/2,y-1);}
   y+=10;
   foreach(var grp in groups){var head=grp.Key;g.DrawString(head,bold,ink,area.Left+6,y);using(var rule=new Pen(PowTheme.Line,.5f))g.DrawLine(rule,area.Left+6+g.MeasureString(head,bold).Width+4,y+6,area.Right-6,y+6);y+=DetailHead;
    int n;var lane=AssignLanes(grp.Value,out n);var used=new Dictionary<int,List<float[]>>();
    foreach(var p in grp.Value.OrderBy(q=>q.Start)){int k=lane[p];float ly=y+k*DetailLane+11,a=X(p.Start),b=X(p.End);var col=BarColor(p);
     using(var pen=new Pen(col,1.6f)){BarLine(g,pen,p,a,b,ly,X);if(p.ShapeCode=="HOOK1"||p.ShapeCode=="HOOK2"||p.ShapeCode=="CRANKHOOK"){float hook=p.Top?7:-7;if(p.Start<=geo.Cover+1e-6)g.DrawLine(pen,a,ly,a,ly+hook);if(p.End>=geo.Total-geo.Cover-1e-6)g.DrawLine(pen,b,ly,b,ly+hook);}}
     string t=p.Short+" - "+p.PerLine+" NOS. Ø"+p.Diameter+",  L = "+F0(p.Length*1000);/* owner (22 November 2026, "pwede mo bang ayusin yung code"): spaced bar code */var sz=g.MeasureString(t,small);float va=Math.Max(a,X(w0)),vb=Math.Min(b,X(w1));float lx=Math.Max(area.Left+2,Math.Min(area.Right-sz.Width-2,(va+vb)/2-sz.Width/2));
     List<float[]> list;if(!used.TryGetValue(k,out list)){list=new List<float[]>();used[k]=list;}bool above=list.All(q=>lx>q[1]+6||lx+sz.Width<q[0]-6);if(above)list.Add(new[]{lx,lx+sz.Width});float ty=above?ly-sz.Height+1:ly+2;
     using(var bg=new SolidBrush(Color.FromArgb(230,255,255,255)))g.FillRectangle(bg,lx,ty+1,sz.Width,sz.Height-3);{var tag=MarkTag(g,p.Short,small,col,lx,ty+.5f);using(var tb=new SolidBrush(col))g.DrawString(t.Substring(p.Short.Length),small,tb,tag.Right,ty);}}
    y+=Math.Max(1,n)*DetailLane+8;}}}
 /* ---------------- sections ---------------- */
 static readonly int[] Scales={5,10,15,20,25,30,40,50};
 public static void DrawSections(Graphics g,RectangleF area,CutResult r,CutLineGeometry geo,int firstRow,int rowCount){var cuts=Groups(r,geo);int perRow=Math.Max(1,(int)(area.Width/SectionBoxW));float boxW=area.Width/perRow;
  double maxB=geo.Width.Max()*1000,maxH=geo.Depth.Max()*1000;double ptPerMm=72/25.4;int scale=Scales.FirstOrDefault(n=>maxB*ptPerMm/n<=boxW-34&&maxH*ptPerMm/n<=SectionBoxH-118);if(scale==0)scale=Scales.Last();float k=(float)(ptPerMm/scale);
  var pieces=r.Pieces.Where(p=>p.Line==geo.Line).ToList();
  for(int i=firstRow*perRow;i<Math.Min(cuts.Count,(firstRow+rowCount)*perRow);i++){int row=i/perRow-firstRow,col=i%perRow;var box=new RectangleF(area.Left+col*boxW,area.Top+row*SectionBoxH,boxW,SectionBoxH);DrawSection(g,box,geo,pieces,cuts[i],cuts[i].X,k,scale);}}
 static void DrawSection(Graphics g,RectangleF box,CutLineGeometry geo,List<CutPiece> pieces,SectionGroup grp,double x,float k,int scale){string name=grp.Name;bool typ=grp.Same.Count>1;g.SmoothingMode=SmoothingMode.AntiAlias;
  int j=0;for(int q=0;q<geo.Ln.Length;q++)if(x>=geo.SupportStart[q])j=q;double b=geo.Width[j]*1000,h=geo.Depth[j]*1000,cover=geo.Cover*1000;
  var zone=j<geo.Ties.Count?geo.Ties[j].FirstOrDefault(z=>x-geo.FaceLeft[j]>=z.From-1e-9&&x-geo.FaceLeft[j]<=z.To+1e-9):null;int tieDia=zone!=null?zone.Dia:10;int legs=zone!=null?zone.Legs:2;
  using(var small=Small())using(var bold=Bold())using(var ink=new SolidBrush(PowTheme.Ink))using(var muted=new SolidBrush(PowTheme.Muted))using(var dim=new Pen(PowTheme.Muted,.6f)){
   string where=name.EndsWith("B")?"midspan":name.EndsWith("A")?"near left face":"near right face";Center(g,CutLabel(geo,name,true)+(typ?" (TYP.)":""),bold,ink,box.Left+box.Width/2,box.Top+2);Center(g,(typ?"":"span "+(j+1)+" ")+where+" - 1:"+scale,small,muted,box.Left+box.Width/2,box.Top+13);
   var here=pieces.Where(p=>Longitudinal(p)&&p.Start<=x+1e-9&&p.End>=x-1e-9).ToList();var topBars=here.Where(p=>p.Top).ToList();var botBars=here.Where(p=>!p.Top).ToList();
   Func<List<CutPiece>,string> label=list=>string.Join(" + ",list.GroupBy(p=>p.Diameter).OrderByDescending(q=>q.Key).Select(q=>q.Sum(p=>p.PerLine)+"-Ø"+q.Key));
   float w=(float)(b*k),hh=(float)(h*k),x0=box.Left+(box.Width-w)/2-12,y0=box.Top+40;
   /* the bars that cross the cut, as drawn in the elevation (owner, 22 November 2026: "wala nang extra bars sa section pero meron sa elevation") */var topCross=BeamCutting.CrossingLayers(geo,pieces,x,true);var botCross=BeamCutting.CrossingLayers(geo,pieces,x,false);var topLayers=topCross.Select(l=>l.Select(p=>p.Diameter).ToList()).ToList();var botLayers=botCross.Select(l=>l.Select(p=>p.Diameter).ToList()).ToList();
   Center(g,topLayers.Count>0?BeamCutting.LayersText(topLayers):label(topBars),small,new SolidBrush(Color.FromArgb(25,90,160)),x0+w/2,y0-12);
   using(var concrete=new SolidBrush(Color.FromArgb(236,236,232)))g.FillRectangle(concrete,x0,y0,w,hh);using(var edge=new Pen(PowTheme.Ink,.9f))g.DrawRectangle(edge,x0,y0,w,hh);
   float c=(float)((cover+tieDia/2.0)*k);float rad=(float)Math.Max(1.5,2*tieDia*k);using(var tie=new Pen(Color.FromArgb(90,90,90),(float)Math.Max(.6,tieDia*k))){var path=new GraphicsPath();float L=x0+c,T=y0+c,R=x0+w-c,B=y0+hh-c;path.AddArc(L,T,2*rad,2*rad,180,90);path.AddArc(R-2*rad,T,2*rad,2*rad,270,90);path.AddArc(R-2*rad,B-2*rad,2*rad,2*rad,0,90);path.AddArc(L,B-2*rad,2*rad,2*rad,90,90);path.CloseFigure();g.DrawPath(tie,path);path.Dispose();
    float hk=(float)Math.Max(4,75*k);g.DrawLine(tie,L+rad,T+rad*.3f,L+rad+hk*.7f,T+rad*.3f+hk*.7f);g.DrawLine(tie,L+rad*.3f,T+rad,L+rad*.3f+hk*.7f,T+rad+hk*.7f);
    for(int q=1;q<legs-1;q++){float lx=L+(R-L)*q/(legs-1);g.DrawLine(tie,lx,T,lx,B);}}
   foreach(bool top in new[]{true,false}){var layers=top?topLayers:botLayers;if(layers.Count>0){/* layer by layer, continuous bars first */int cont=(top?topCross:botCross).SelectMany(l=>l).Count(p=>p.Location.Contains("continuous"));int drawn=0;double offMm=cover+tieDia;
     var layerY=new List<float>();var spacerY=new List<float>();for(int r=0;r<layers.Count;r++){var layer=layers[r];int ldmax=layer.Max();layerY.Add(top?y0+(float)((offMm+ldmax/2.0)*k):y0+hh-(float)((offMm+ldmax/2.0)*k));double linner=b-2*cover-2*tieDia;for(int q=0;q<layer.Count;q++){int slots=layers[0].Count,slotDia=layers[0].Max();/* upper layers directly over / under the 1st layer bars, side by side */double cxMm=r>0&&layer.Count<=slots&&slots>1?b/2+(q-(layer.Count-1)/2.0)*(linner-slotDia)/(slots-1):layer.Count==1?b/2:cover+tieDia+ldmax/2.0+(linner-ldmax)*q/(layer.Count-1);double cyMm=offMm+ldmax/2.0;float cx=x0+(float)(cxMm*k),cy=top?y0+(float)(cyMm*k):y0+hh-(float)(cyMm*k);float d=(float)Math.Max(2.4,layer[q]*k);bool isCont=drawn<cont;drawn++;
       using(var bar=new SolidBrush(top?(isCont?Color.FromArgb(25,90,160):Color.FromArgb(110,150,210)):(isCont?Color.FromArgb(20,120,90):Color.FromArgb(90,170,130))))g.FillEllipse(bar,cx-d/2,cy-d/2,d,d);}
      offMm+=ldmax;if(r<layers.Count-1){var spacerPiece=pieces.FirstOrDefault(p=>p.Location.StartsWith("Layer spacer")&&p.Top==top&&p.Start<=x+1e-9&&p.End>=x-1e-9);int lgap=spacerPiece!=null?spacerPiece.Diameter:25;double cyGap=offMm+lgap/2.0;float gy=top?y0+(float)(cyGap*k):y0+hh-(float)(cyGap*k);float sw=1.2f;using(var sp=new Pen(Color.FromArgb(160,120,70),sw){DashStyle=DashStyle.Dash})g.DrawLine(sp,x0+(float)((cover+tieDia)*k),gy,x0+w-(float)((cover+tieDia)*k),gy);spacerY.Add(gy);offMm+=lgap;}}
     /* which bars are which (owner, 22 November 2026: "sa section dapat nakalagay din if ano doon yung mga bar mark"): a tag per bar
        mark of each layer, stacked beside the section with a leader to the layer */
     /* one tag per layer with its bar marks (counts are given above / below the section); typical sections carry no tags (their marks differ by span) */
     if(!typ){var cross=top?topCross:botCross;float last=float.NaN;for(int r=0;r<cross.Count&&r<layerY.Count;r++){string marksText=string.Join(", ",cross[r].Select(p=>p.Short).Distinct());var col=top?Color.FromArgb(25,90,160):Color.FromArgb(20,120,90);var tsz=g.MeasureString(marksText,small);float ty=layerY[r]-tsz.Height/2;if(!float.IsNaN(last))ty=top?Math.Max(ty,last+tsz.Height):Math.Min(ty,last-tsz.Height);last=ty;var tr=MarkTag(g,marksText,small,col,x0+w+6,ty);using(var lead=new Pen(col,.5f))g.DrawLine(lead,x0+w-(float)((cover+tieDia)*k),layerY[r],tr.Left,tr.Top+tr.Height/2);}}
     continue;}
    var bars=top?topBars:botBars;var spots=new List<CutPiece>();foreach(var p in bars.OrderByDescending(p=>p.Location.Contains("continuous")))for(int q=0;q<p.PerLine;q++)spots.Add(p);if(spots.Count==0)continue;
    int dmax=spots.Max(p=>p.Diameter);double inner=b-2*cover-2*tieDia;var spacer=pieces.FirstOrDefault(p=>p.Location.StartsWith("Layer spacer")&&p.Top==top&&p.Start<=x+1e-9&&p.End>=x-1e-9);int gapMm=spacer!=null?spacer.Diameter:25;int perRow=Math.Min(spots.Count,BeamCutting.PerLayer(inner,dmax,20));
    for(int q=0;q<spots.Count;q++){int row=q/perRow,col=q%perRow;int inRow=Math.Min(perRow,spots.Count-row*perRow);var p=spots[q];double cxMm=inRow==1?b/2:cover+tieDia+dmax/2.0+(inner-dmax)*col/(inRow-1);double off=cover+tieDia+dmax/2.0+row*(dmax+gapMm);float cx=x0+(float)(cxMm*k),cy=top?y0+(float)(off*k):y0+hh-(float)(off*k);float d=(float)Math.Max(2.4,p.Diameter*k);using(var bar=new SolidBrush(BarColor(p)))g.FillEllipse(bar,cx-d/2,cy-d/2,d,d);}
    /* spacer bar across the beam between the layers */
    int rows=(spots.Count+perRow-1)/perRow;for(int gap=1;gap<rows;gap++){double off=cover+tieDia+dmax+(gap-1)*(dmax+gapMm)+gapMm/2.0;float cy=top?y0+(float)(off*k):y0+hh-(float)(off*k);float sw=(float)Math.Max(1.2,gapMm*k);using(var sp=new Pen(Color.FromArgb(150,110,60),sw))g.DrawLine(sp,x0+(float)((cover+tieDia)*k),cy,x0+w-(float)((cover+tieDia)*k),cy);
     using(var sb=new SolidBrush(Color.FromArgb(150,110,60)))g.DrawString("spacer Ø"+gapMm,small,sb,x0+w+2,cy-6);}}
   foreach(var side in pieces.Where(p=>p.Location.StartsWith("Side-face")&&p.Start<=x+1e-9&&p.End>=x-1e-9)){int per=Math.Max(1,side.PerLine/2);for(int q=0;q<per;q++){float cy=y0+hh*(q+1)/(per+1);float d=(float)Math.Max(2,side.Diameter*k);using(var bar=new SolidBrush(Color.FromArgb(120,120,120))){g.FillEllipse(bar,x0+c-d/2,cy-d/2,d,d);g.FillEllipse(bar,x0+w-c-d/2,cy-d/2,d,d);}}}
   Center(g,botLayers.Count>0?BeamCutting.LayersText(botLayers):label(botBars),small,new SolidBrush(Color.FromArgb(20,120,90)),x0+w/2,y0+hh+2);
   /* dimensions */
   DimH(g,dim,small,muted,x0,x0+w,y0+hh+22,F0(b));{float vx=x0-8;g.DrawLine(dim,vx,y0,vx,y0+hh);g.DrawLine(dim,vx-3,y0,vx+3,y0);g.DrawLine(dim,vx-3,y0+hh,vx+3,y0+hh);var st=g.Save();g.TranslateTransform(vx-2,y0+hh/2);g.RotateTransform(-90);var sz=g.MeasureString(F0(h),small);g.DrawString(F0(h),small,muted,-sz.Width/2,-sz.Height);g.Restore(st);}
   string tieText=zone!=null?legs+"L-Ø"+tieDia+" @ "+F0(zone.Spacing*1000)+(legs>2?" (crossties)":""):"in support";Center(g,tieText,small,ink,x0+w/2-4,y0+hh+30);
   Center(g,"cover "+F0(cover)+", hoops 135°",small,muted,x0+w/2-4,y0+hh+40);
   var marks=typ?"Typ. at "+string.Join(", ",grp.Same.Select(q=>CutLabel(geo,q)))+" (bar marks per the elevation)":string.Join(", ",here.Select(p=>p.Short));var rect=new RectangleF(box.Left+4,y0+hh+51,box.Width-8,box.Bottom-(y0+hh+51));g.DrawString(marks,small,muted,rect);
   using(var frame=new Pen(PowTheme.Line,.5f))g.DrawRectangle(frame,box.Left+1,box.Top,box.Width-2,box.Height-4);}}
}
}
