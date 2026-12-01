using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Beam cutting list (owner, 19 November 2026: "Upload lang ng schedule, set up na lang ng dimensions span supports etc. lagyan na
   lang ng check if ano yung isasama sa estimate per span. Splice same na sa design sheet ng splices. Icheck yung splicing zones
   as per nscp. Generate cutting list and estimates").
   A beam line is a row of spans between supports. Bars are laid out along the whole line:
   - continuous top / bottom bars = the smallest count of a diameter over every span and zone of the line; they run from the
     outer face of the first support to the outer face of the last one (less cover) with 90-degree hooks into the exterior
     supports, and are spliced only inside the allowed splice zones, with the lap length of the selected Splice, Development &
     Hooks configuration (the same values as that design sheet);
   - extra top bars over each support extend a set fraction of the clear span into the neighbouring spans; extra bottom bars
     sit in the middle of the span;
   - stirrups follow the schedule spacing of the left / middle / right zones of each span.
   Splice zones: special moment frames (NSCP 2015 Section 418.6.3.3) - not within a joint and not within 2h of the face of a
   joint, with hoops over the lap at not more than d/4 or 100 mm; ordinary frames - top bars in the middle third of a span and
   bottom bars over the interior supports. */
class CutSpan {public string Line="",Mark="";public double Ln,LeftSupport,RightSupport,Slab;public bool Include=true;public int Quantity=1;}
class CutSettings {
 /* cut lengths rounded up to this step in mm (owner, 20 November 2026: "option yung cutting by 5 or by 25mm or input"); 0 = exact */public double CutRounding;
 public LengthConfiguration Config;/* stirrup end zones as the beam curtailment shear zones (owner, 20 November 2026: Curtailment Settings - ductile D x 2, non-ductile L / 3); false = EndZone of the span */public bool ShearZones=true;public double Cover=40,MaxBar=12,EndZone=.25,TopExtension=.25,BottomCut=1.0/6,TieOffset=.05,HookFactor=6;
 /* curtailment standard of the Program of Works beam estimate (owner, 19 November 2026: "Yung curtail kunin yung standard sa pow"):
    extra top bars L/4 past the support face, extra bottom bars from L/6 off each face, plus the POW main piece allowance at cut ends -
    0 none, 1 Ld at both piece ends, 2 one lap per piece, 3 hook Ldh / cut-end Ld */
 public int Allowance=1;
 /* edits made on the cutting list (owner: "Gawin interactive yung sa cutting list dapat minomodify din") */
 public Dictionary<string,CutOverride> Overrides=new Dictionary<string,CutOverride>(StringComparer.OrdinalIgnoreCase);public List<CutPiece> Added=new List<CutPiece>();public bool SpecialMomentFrame=true;
 /* bars in two or more layers: spacer bars between the layers (NSCP 425.2.2: layers at least 25 mm clear, the upper bars directly above) */
 public int SpacerDia=25;public double SpacerSpacing=1.0,Aggregate=20;
 public List<double> Stocks=new List<double>{6,7.5,9,10.5,12};
}
class CutOverride {public double? Length;public int? PerLine;public bool Deleted;}
class CutPiece {/* "Beam", "Column", "Slab", "Footing", "Wall footing" */public string Group="Beam";public string Line,BarMark,Location,Shape,ShapeCode="STRAIGHT";public double DimA,DimB,DimC,DimD,DimE,SecB,SecH;/* lap length at a cranked end (mm); 0 = compression lap of a column bar */public double LapMm;/* the mark the bar was built with (edits on the cutting list are saved under it); BarMark is the RCDC style mark */public string Key;public string Id{get{return Key??BarMark;}}/* the mark within its element (T1, B18, S30) */public string Short{get{return !string.IsNullOrEmpty(Line)&&BarMark!=null&&BarMark.StartsWith(Line+"-",StringComparison.OrdinalIgnoreCase)?BarMark.Substring(Line.Length+1):BarMark;}}/* drawing only: shortened straight leg of a hooked bar */public double DrawnStraight;public int Span;public bool Edited,Manual;public double? CalculatedLength;public int? CalculatedPerLine;public string Member{get{return Line+(Span>0?" span "+Span:"");}}public int Diameter,Grade,PerLine,Lines;public double Length,Start,End;public bool Top;public long Pieces{get{return (long)PerLine*Lines;}}public double Kg{get{return Pieces*Length*EstimatorEngine.UnitMass(Diameter);}}}
class CutSplice {/* Bar = the key of the lapped bar; Mark = its pieces as marked in the schedule (T1+T2) */public string Line,Bar,Mark,Status,Note;public string Shown{get{return Mark??Bar;}}public int Diameter,Span;public double From,To,Lap,ZoneFrom,ZoneTo;public bool Ok;}
class CutSpanEstimate {public string Line,Mark;public int Span,Quantity;public bool Include;public double Ln,Concrete,Formwork,Kg;public int Ties;public Dictionary<int,double> KgByDiameter=new Dictionary<int,double>();}
class CutPurchase {public int Grade,Diameter;public double Cut;public long Pieces;public StockChoice Choice;}
/* geometry of one beam line for the interactive model (owner, 19 November 2026: "Gawin interactive yung model na kayang magmodel yung
   cross section ng beam or elevation niya nakikita mo pano yung splicing details niya lahat") */
class CutLineGeometry {public string Line;public double[] SupportStart,SupportWidth,FaceLeft,FaceRight,Width,Depth,Slab,Ln;public double Total,Cover;public List<double[]> TopZones=new List<double[]>(),BottomZones=new List<double[]>();public List<List<BeamCutting.TieZone>> Ties=new List<List<BeamCutting.TieZone>>();public string[] Marks;public BeamRow[] Rows;/* curtailment fractions of the clear span (top extra past the face, bottom midspan cut) */public double TopExtension=.25,BottomCut=1.0/6;/* spans in the estimate; a span left out keeps only the dowels of its neighbours */public bool[] Included;}
class CutResult {public List<CutLineGeometry> Geometry=new List<CutLineGeometry>();
 public List<CutPiece> Pieces=new List<CutPiece>(),Deleted=new List<CutPiece>(),/* bars of spans left out of the estimate */Excluded=new List<CutPiece>();public List<CutSplice> Splices=new List<CutSplice>();public List<CutSpanEstimate> Spans=new List<CutSpanEstimate>();public List<string> Notes=new List<string>(),Errors=new List<string>();public List<CutPurchase> Purchases=new List<CutPurchase>();public List<CutPattern> Patterns=new List<CutPattern>();public List<SmfCheck> Smf=new List<SmfCheck>();
 public double IncludedKg{get{return Spans.Where(s=>s.Include).Sum(s=>s.Kg);}}public double IncludedConcrete{get{return Spans.Where(s=>s.Include).Sum(s=>s.Concrete);}}public double IncludedFormwork{get{return Spans.Where(s=>s.Include).Sum(s=>s.Formwork);}}
}
static class BeamCutting {
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 internal static string F(double v){return v.ToString("0.000",Inv);}
 /* main bars along the beam (not hoops, crossties, side-face bars or layer spacers) */
 internal static bool Longitudinal(CutPiece p){return p.ShapeCode!="HOOP"&&p.ShapeCode!="CROSSTIE"&&!p.Location.StartsWith("Side-face")&&!p.Location.StartsWith("Layer spacer");}
 /* bars that fit in one layer of the inner width: clear spacing max(25 mm, db, 4/3 aggregate) (NSCP 425.2.1) */
 internal static int PerLayer(double innerMm,int db,double aggregate){double sc=Math.Max(25,Math.Max(db,4.0/3*aggregate));return Math.Max(1,(int)Math.Floor((innerMm-db)/(db+sc)+1e-9)+1);}/* honest count: a very narrow section may hold only one bar per layer (v5.1.7) */
 sealed class Tie {public int Legs,Dia;public double Spacing;}
 static Tie ParseTie(string raw){if(string.IsNullOrWhiteSpace(raw)||raw.Trim()=="-"||raw.Trim()=="--")return null;var m=Regex.Match(Engine.Normal(raw).Replace("#","O").Replace("Ø","O"),@"^(\d+)-(\d+)L-O(\d+)@(\d+)C/C$");if(!m.Success)throw new Exception("Unsupported stirrup: "+raw);return new Tie{Legs=int.Parse(m.Groups[2].Value),Dia=int.Parse(m.Groups[3].Value),Spacing=double.Parse(m.Groups[4].Value,Inv)/1000};}
 internal sealed class TieZone {public double From,To,Spacing,First;public int Count,Legs,Dia;public string Name;}
 /* stirrup zones of one span measured from the left face: the left / middle / right cells of a manual schedule, or the
    "1-50mm, n-s mm, REST AT r mm C/C" spacing of a formatted (revised) schedule */
 /* stirrup positions of span j from the beam start, the same in the model and the report: the end groups from each face at their
    spacing, the middle group evenly between the last end stirrups (owner, 21 November 2026: "hindi rin maayos yung sa stirrups") */
 internal static List<KeyValuePair<double,TieZone>> StirrupPositions(CutLineGeometry geo,int j){var list=new List<KeyValuePair<double,TieZone>>();if(geo==null||j<0||j>=geo.Ties.Count)return list;var zones=geo.Ties[j];double f=geo.FaceLeft[j],ln=geo.FaceRight[j]-geo.FaceLeft[j];
  var left=zones.FirstOrDefault(z=>z.Name=="left");var right=zones.FirstOrDefault(z=>z.Name=="right");var middle=zones.FirstOrDefault(z=>z.Name=="middle");double last=0,firstRight=ln;
  if(left!=null&&left.Spacing>0)for(int k=0;k<left.Count;k++){double x=(left.First>0?left.First:.05)+k*left.Spacing;if(x>ln/2+1e-9)break;list.Add(new KeyValuePair<double,TieZone>(f+x,left));last=x;}
  var rights=new List<KeyValuePair<double,TieZone>>();if(right!=null&&right.Spacing>0)for(int k=0;k<right.Count;k++){double x=ln-(right.First>0?right.First:.05)-k*right.Spacing;if(x<=last+1e-6)break;rights.Add(new KeyValuePair<double,TieZone>(f+x,right));firstRight=x;}
  if(middle!=null&&middle.Count>0){double gap=(firstRight-last)/(middle.Count+1);for(int k=1;k<=middle.Count;k++)list.Add(new KeyValuePair<double,TieZone>(f+last+k*gap,middle));}
  rights.Reverse();list.AddRange(rights);return list;}
 /* the stirrups drawn for span j: schedule positions, and over a lap with extra hoops the schedule hoops plus the extra ones
    evenly at the closer spacing (true = hoop over a lap) */
 internal static List<KeyValuePair<double,bool>> StirrupDrawing(CutLineGeometry geo,IEnumerable<CutPiece> pieces,int j){var xs=StirrupPositions(geo,j).Select(q=>q.Key).ToList();var list=new List<KeyValuePair<double,bool>>();
  var laps=(pieces??Enumerable.Empty<CutPiece>()).Where(p=>p.Span==j+1&&p.Location!=null&&p.Location.StartsWith("Extra hoops over lap")).ToList();
  foreach(var lp in laps){int inside=xs.Count(x=>x>=lp.Start-1e-9&&x<=lp.End+1e-9);xs.RemoveAll(x=>x>=lp.Start-1e-9&&x<=lp.End+1e-9);int n=inside+lp.PerLine;for(int i=0;i<n;i++)list.Add(new KeyValuePair<double,bool>(lp.Start+(lp.End-lp.Start)*(i+.5)/n,true));}
  list.AddRange(xs.Select(x=>new KeyValuePair<double,bool>(x,false)));return list.OrderBy(q=>q.Key).ToList();}
 internal static double EndZoneLength(BeamRow row,double ln,CutSettings s){double len=ln*s.EndZone;if(s.ShearZones){double h;if(s.SpecialMomentFrame&&row!=null&&double.TryParse(row.Cell(1),NumberStyles.Float,Inv,out h)&&h>0)len=2*h/1000;else if(!s.SpecialMomentFrame)len=ln/3;}return Math.Min(len,ln/2);}
 static List<TieZone> TieZones(BeamRow row,double ln,CutSettings s){var list=new List<TieZone>();
  if(!string.IsNullOrEmpty(row.RevisedSpacing)){var leg=Regex.Match(row.Leg??"",@"^(\d+)L$");var dm=Regex.Match(Engine.Normal(row.Diameter??"").Replace("#","O").Replace("Ø","O"),@"^O(\d+)$");if(!leg.Success||!dm.Success)throw new Exception(row.Mark+": mixed or unknown stirrup legs / diameter; a project tie detail is needed.");int legs=int.Parse(leg.Groups[1].Value),dia=int.Parse(dm.Groups[1].Value);
   var m=Regex.Match(row.RevisedSpacing,@"^1\s*-\s*(?<first>\d+)\s*mm,\s*(?:(?<n>\d+)\s*-\s*(?<s>\d+)mm,?\s+)?(?:AND\s+)?REST\s+AT\s+(?<rest>\d+)\s*mm,?\s+(?<end>C/C|TO FREE END)$",RegexOptions.IgnoreCase);int nl=0,nr=0;double sl=0,sr=0,rest,first;
   if(m.Success){if(m.Groups["end"].Value.Equals("TO FREE END",StringComparison.OrdinalIgnoreCase))throw new Exception(row.Mark+": cantilever spans are not covered by the beam cutting list yet.");first=double.Parse(m.Groups["first"].Value,Inv)/1000;rest=double.Parse(m.Groups["rest"].Value,Inv)/1000;if(m.Groups["n"].Success){nl=nr=int.Parse(m.Groups["n"].Value);sl=sr=double.Parse(m.Groups["s"].Value,Inv)/1000;}}
   else{m=Regex.Match(row.RevisedSpacing,@"^1\s*-\s*(?<first>\d+)\s*mm,\s*LEFT\s+(?<ln>\d+)\s*-\s*(?<ls>\d+)mm\s*/\s*RIGHT\s+(?<rn>\d+)\s*-\s*(?<rs>\d+)mm,?\s+AND REST AT\s+(?<rest>\d+)\s*mm,?\s+C/C$",RegexOptions.IgnoreCase);if(!m.Success)throw new Exception(row.Mark+": unsupported stirrup spacing "+row.RevisedSpacing);first=double.Parse(m.Groups["first"].Value,Inv)/1000;nl=int.Parse(m.Groups["ln"].Value);nr=int.Parse(m.Groups["rn"].Value);sl=double.Parse(m.Groups["ls"].Value,Inv)/1000;sr=double.Parse(m.Groups["rs"].Value,Inv)/1000;rest=double.Parse(m.Groups["rest"].Value,Inv)/1000;}
   if(rest<=0||first<=0)throw new Exception(row.Mark+": invalid stirrup spacing.");double a=first+nl*sl,b=ln-first-nr*sr;if(b<a)throw new Exception(row.Mark+": the end stirrup groups do not fit the "+F(ln)+" m span.");
   list.Add(new TieZone{Name="left",From=0,To=a,Spacing=nl>0?sl:rest,Count=1+nl,Legs=legs,Dia=dia,First=first});list.Add(new TieZone{Name="middle",From=a,To=b,Spacing=rest,Count=Math.Max(0,(int)Math.Ceiling((b-a)/rest-1e-10)-1),Legs=legs,Dia=dia});list.Add(new TieZone{Name="right",From=b,To=ln,Spacing=nr>0?sr:rest,Count=1+nr,Legs=legs,Dia=dia});return list;}
  var ties=Enumerable.Range(8,3).Select(c=>ParseTie(row.Cell(c))).ToArray();if(ties.All(t=>t==null))throw new Exception(row.Mark+": no stirrup spacing in the schedule.");if(ties[0]==null)ties[0]=ties[1]??ties[2];if(ties[2]==null)ties[2]=ties[1]??ties[0];if(ties[1]==null)ties[1]=ties[0].Spacing<=ties[2].Spacing?ties[0]:ties[2];
  double off=s.TieOffset,end=EndZoneLength(row,ln,s);double[] bounds={off,end,ln-end,ln-off};if(bounds[1]<bounds[0])throw new Exception("The end zone is shorter than the first stirrup offset.");string[] names={"left","middle","right"};
  for(int z=0;z<3;z++){var t=ties[z];list.Add(new TieZone{First=z==0?off:0,Name=names[z],From=z==0?0:bounds[z],To=z==2?ln:bounds[z+1],Spacing=t.Spacing,Count=(int)Math.Ceiling(Math.Max(0,bounds[z+1]-bounds[z])/t.Spacing-1e-10)+(z==2?1:0),Legs=t.Legs,Dia=t.Dia});}return list;}
 sealed class Geo {public List<CutSpan> Spans;public double[] SupportStart,SupportWidth,FaceLeft,FaceRight;public double Total;public BeamRow[] Rows;public double[] Width,Depth;}
 static int Count(Dictionary<int,int> bars,int dia){int n;return bars.TryGetValue(dia,out n)?n:0;}
 static Dictionary<int,int> Bars(BeamRow row,int cell){return EstimatorEngine.Bars(row.Cells[cell]);}
 /* all bars of a group are lapped at one place (more than 50% spliced), so the lap is Class B = 1.3 ld (NSCP 425.5.2) */
 internal static double SpliceLap(CutSettings s,int dia,bool top){return s.Config.Rounded(s.Config.Values(dia,top).LapB)/1000;}
 internal static double Lap(CutSettings s,int dia,bool top){return s.Config.Rounded(s.Config.Values(dia,top).Lap)/1000;}
 internal static double Ld(CutSettings s,int dia,bool top){return s.Config.Rounded(s.Config.Values(dia,top).Ld)/1000;}
 static double Hook(CutSettings s,int dia){var v=s.Config.Values(dia,false);return s.Config.Rounded(v.Cut90)/1000;}
 public static CutResult Build(IEnumerable<CutSpan> rows,Func<string,BeamRow> schedule,CutSettings s){
  var result=new CutResult();if(s.Config==null)throw new Exception("Choose a Splice, Development & Hooks configuration.");s.Config.Validate();
  if(s.Stocks==null||s.Stocks.Count==0)throw new Exception("Choose at least one commercial bar length.");if(!s.Stocks.Contains(s.MaxBar))throw new Exception("The longest bar to use must be one of the commercial lengths.");
  if(!s.ShearZones&&(s.EndZone<=0||s.EndZone>=.5))throw new Exception("End zone must be more than 0% and less than 50% of the span.");if(s.Cover<=0||s.Cover>150)throw new Exception("Cover must be more than 0 and up to 150 mm.");
  var lines=new List<List<CutSpan>>();foreach(var row in rows){if(row==null)continue;if(lines.Count==0||!string.Equals(lines[lines.Count-1][0].Line,row.Line,StringComparison.OrdinalIgnoreCase))lines.Add(new List<CutSpan>());lines[lines.Count-1].Add(row);}
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var line in lines)if(!seen.Add(line[0].Line))result.Errors.Add("Beam line "+line[0].Line+": its spans must be listed together, one after the other.");
  if(result.Errors.Count>0)return result;
  foreach(var line in lines){try{BuildLine(line,schedule,s,result);}catch(Exception ex){result.Errors.Add("Beam line "+line[0].Line+": "+ex.Message);}}
  Purchase(result,s);result.Smf=BeamSmf.Check(result,s);
  result.Notes.Add("Lap lengths: "+s.Config.Name+" (Splice, Development & Hooks), "+(s.Config.Input.Simplified?"simplified method":"general bond-ratio method")+"; top-bar factor applied to top bars.");
  result.Notes.Add(s.SpecialMomentFrame?"Splice zones per NSCP 2015 418.6.3.3 (special moment frame): no lap within a joint or within 2h of a joint face; hoops over the lap at not more than d/4 or 100 mm.":"Ordinary frame: top bars spliced in the middle third of a span, bottom bars over interior supports. Confirm with the structural details.");
  result.Notes.Add("Exterior ends: 90-degree standard hooks (cut length from the configuration) at the far face of the exterior support less cover; the straight length in the support is compared with Ldh.");
  result.Notes.Add("Extra top bars extend "+(s.TopExtension*100).ToString("0.#",Inv)+"% of the clear span past each support face; extra bottom bars start "+(s.BottomCut*100).ToString("0.#",Inv)+"% of the clear span from each face. Confirm cut-off points against the structural drawings.");
  result.Notes.Add("Estimate per span: steel of bars that cross several spans is shared by length; concrete and forms use the beam below the slab (B x (D - slab)) over the clear span. Unticked spans are left out: their own bars are not listed and the bars beside them stop one lap length inside as dowels (abang).");
  return result;
 }
 /* commercial bars and cutting patterns of all pieces (beams and any columns, slabs, footings added) */
 internal static void RoundCuts(CutResult result,CutSettings s){if(s.CutRounding<=0)return;foreach(var p in result.Pieces){double mm=p.Length*1000,up=Math.Ceiling(mm/s.CutRounding-1e-9)*s.CutRounding;if(up-mm<1e-6)continue;p.Length=up/1000;Shape(p,s);}}
 internal static void Purchase(CutResult result,CutSettings s){RoundCuts(result,s);result.Purchases.Clear();
  foreach(var g in result.Pieces.GroupBy(p=>new{p.Grade,p.Diameter,Cut=Math.Round(p.Length,3)})){long pieces=g.Sum(p=>p.Pieces);var best=CommercialBars.Best(CommercialBars.Choices(g.Key.Cut,pieces,0,s.Stocks));if(best==null)result.Errors.Add("No commercial length fits a "+F(g.Key.Cut)+" m cut ("+g.Key.Diameter+" mm).");result.Purchases.Add(new CutPurchase{Grade=g.Key.Grade,Diameter=g.Key.Diameter,Cut=g.Key.Cut,Pieces=pieces,Choice=best});}
  result.Purchases=result.Purchases.OrderBy(p=>p.Grade).ThenBy(p=>p.Diameter).ThenByDescending(p=>p.Cut).ToList();
  result.Patterns=CuttingPatterns.Plan(result.Pieces,s.Stocks,result.Errors);}
 /* columns, slabs and footings from the Program of Works join the schedule */
 internal static void AddMembers(CutResult result,IEnumerable<CutPiece> members,CutSettings s){foreach(var m in members){var p=new CutPiece{Group=m.Group,Line=m.Line,BarMark=m.BarMark,Location=m.Location,Diameter=m.Diameter,Grade=m.Grade,PerLine=m.PerLine,Lines=m.Lines,Length=m.Length,Shape=m.Shape,SecB=m.SecB,SecH=m.SecH};Shape(p,s);if(p.Length>s.MaxBar+1e-9)result.Errors.Add(p.Line+" "+p.Location+": "+F(p.Length)+" m piece is longer than the "+s.MaxBar.ToString("0.##",Inv)+" m bar - splice it in the Bill of Quantities.");result.Pieces.Add(p);}Purchase(result,s);}
 static void BuildLine(List<CutSpan> spans,Func<string,BeamRow> schedule,CutSettings s,CutResult result){
  string id=spans[0].Line;int lineQty=spans[0].Quantity;if(lineQty<1||lineQty>10000)throw new Exception("Line quantity must be 1 to 10000.");
  int n=spans.Count;var g=new Geo{Spans=spans,SupportStart=new double[n+1],SupportWidth=new double[n+1],FaceLeft=new double[n],FaceRight=new double[n],Rows=new BeamRow[n],Width=new double[n],Depth=new double[n]};
  for(int j=0;j<n;j++){var sp=spans[j];if(sp.Ln<=0||sp.Ln>50)throw new Exception("Span "+(j+1)+": clear span must be more than 0 and up to 50 m.");if(sp.LeftSupport<=0||sp.RightSupport<=0)throw new Exception("Span "+(j+1)+": enter both support widths.");
   if(j>0&&Math.Abs(spans[j-1].RightSupport-sp.LeftSupport)>1e-6)throw new Exception("Span "+j+" right support ("+(spans[j-1].RightSupport*1000).ToString("0",Inv)+" mm) and span "+(j+1)+" left support ("+(sp.LeftSupport*1000).ToString("0",Inv)+" mm) are the same support; enter the same width.");
   var row=schedule(sp.Mark);if(row==null)throw new Exception("Span "+(j+1)+": beam mark "+sp.Mark+" is not in the loaded schedule.");g.Rows[j]=row;
   double b,d;if(!double.TryParse(row.Cell(0),NumberStyles.Float,Inv,out b)||!double.TryParse(row.Cell(1),NumberStyles.Float,Inv,out d)||b<=0||d<=0)throw new Exception(sp.Mark+": beam size must be numeric millimetres.");g.Width[j]=b/1000;g.Depth[j]=d/1000;if(sp.Slab<0||sp.Slab>=d/1000)throw new Exception("Span "+(j+1)+": slab thickness must be less than the beam depth.");}
  double x=0;for(int j=0;j<n;j++){g.SupportWidth[j]=spans[j].LeftSupport;g.SupportStart[j]=x;x+=spans[j].LeftSupport;g.FaceLeft[j]=x;x+=spans[j].Ln;g.FaceRight[j]=x;}g.SupportWidth[n]=spans[n-1].RightSupport;g.SupportStart[n]=x;g.Total=x+spans[n-1].RightSupport;
  double cover=s.Cover/1000;var estimates=new CutSpanEstimate[n];for(int j=0;j<n;j++){var sp=spans[j];double depthBelow=g.Depth[j]-sp.Slab;estimates[j]=new CutSpanEstimate{Line=id,Mark=sp.Mark,Span=j+1,Include=sp.Include,Ln=sp.Ln,Quantity=lineQty,Concrete=g.Width[j]*depthBelow*sp.Ln*lineQty,Formwork=(g.Width[j]+2*depthBelow)*sp.Ln*lineQty};}
  int mark=0;Func<string> nextMark=()=>{mark++;return id+"-"+mark.ToString(Inv);};
  Action<CutPiece> add=p=>{p.Line=id;p.Lines=lineQty;p.Grade=GradeOf(s.Config,p.Diameter);/* layer spacer bars are Grade 40 whatever their size (owner, 21 November 2026: "yung bar spacer na dia 25 grade 40 yun", "exemption lang yun") */if(p.Location!=null&&p.Location.StartsWith("Layer spacer"))p.Grade=40;
   /* the span a piece belongs to (0 = runs over several spans) */
   if(p.Span==0)for(int j=0;j<n;j++){double from=j==0?0:g.SupportStart[j]+g.SupportWidth[j]/2,to=j==n-1?g.Total:g.SupportStart[j+1]+g.SupportWidth[j+1]/2;if(p.Start>=from-1e-9&&p.End<=to+1e-9){p.Span=j+1;break;}}
   if(p.SecB<=0&&p.Span>0){p.SecB=g.Width[p.Span-1]*1000;p.SecH=g.Depth[p.Span-1]*1000;}
   if(p.Key==null)p.Key=p.BarMark;CutOverride edit;if(!p.Manual&&s.Overrides.TryGetValue(p.Key,out edit)){if(edit.Deleted){result.Deleted.Add(p);return;}if(edit.Length.HasValue&&Math.Abs(edit.Length.Value-p.Length)>1e-9){p.CalculatedLength=p.Length;p.Length=edit.Length.Value;p.Edited=true;}if(edit.PerLine.HasValue&&edit.PerLine.Value!=p.PerLine){p.CalculatedPerLine=p.PerLine;p.PerLine=edit.PerLine.Value;p.Edited=true;}}
   if(p.Length<=0||p.PerLine<0)throw new Exception(p.BarMark+": cut length must be more than 0 and pieces 0 or more.");
   Shape(p,s);if(p.Length>s.MaxBar+1e-9)result.Errors.Add("Beam line "+id+" "+p.Location+": "+F(p.Length)+" m piece is longer than the "+s.MaxBar.ToString("0.##",Inv)+" m bar.");result.Pieces.Add(p);
   /* steel shared to spans by length; a span region runs from the middle of its left support to the middle of its right support */
   double kg=p.Kg,len=Math.Max(1e-9,p.End-p.Start);for(int j=0;j<n;j++){double from=j==0?0:g.SupportStart[j]+g.SupportWidth[j]/2,to=j==n-1?g.Total:g.SupportStart[j+1]+g.SupportWidth[j+1]/2;double overlap=Math.Max(0,Math.Min(to,p.End)-Math.Max(from,p.Start));if(overlap<=0)continue;double share=kg*overlap/len;estimates[j].Kg+=share;double v;estimates[j].KgByDiameter[p.Diameter]=(estimates[j].KgByDiameter.TryGetValue(p.Diameter,out v)?v:0)+share;}};
  var hoopOptions=new EstimateOptions{LengthConfig=s.Config,Cover=s.Cover,Hook=s.HookFactor,Fc=s.Config.Input.Fc,GradeSmall=s.Config.GradeSmall,Grade=s.Config.GradeLarge};
  var deferred=new List<Action>();
  /* extra hoops over laps: laps that overlap in one span share one evenly spaced set (owner, 22 November 2026: "bat ganito yung stirrup") */
  var lapHoops=new List<Tuple<int,TieZone,double,double,int,double>>();Action<int,TieZone,double,double,int,double> extraHoops=(span,z,from,to,count,spacing)=>lapHoops.Add(Tuple.Create(span,z,from,to,count,spacing));
  Action<int,TieZone,double,double,int,double> addHoops=(span,z,from,to,count,spacing)=>deferred.Add(()=>{var shape=HookGeometry.TieParts(g.Width[span]*1000,g.Depth[span]*1000,z.Dia,z.Legs,hoopOptions);estimates[span].Ties+=count*lineQty;
   add(new CutPiece{BarMark=nextMark(),Location="Extra hoops over lap, span "+(span+1)+" ("+z.Legs+"L, hoops at "+(spacing*1000).ToString("0",Inv)+" mm over the lap)",Diameter=z.Dia,PerLine=count,Length=shape.MainHoop,Start=from,End=to,Shape="Hoop, 135° hooks",SecB=g.Width[span]*1000,SecH=g.Depth[span]*1000,Span=span+1});
   if(z.Legs>2)add(new CutPiece{BarMark=nextMark(),Location="Extra crossties over lap, span "+(span+1),Diameter=z.Dia,PerLine=count*(z.Legs-2),Length=shape.AdditionalLeg,Start=from,End=to,Shape="Crosstie 90°/135°",SecB=g.Width[span]*1000,SecH=g.Depth[span]*1000,Span=span+1});});
  for(int face=0;face<2;face++){bool top=face==1;int first=top?5:2;string name=top?"Top":"Bottom";
   var counts=new Dictionary<int,int>[n,3];for(int j=0;j<n;j++)for(int z=0;z<3;z++)counts[j,z]=Bars(g.Rows[j],first+z);
   var dias=Enumerable.Range(0,n).SelectMany(j=>Enumerable.Range(0,3).SelectMany(z=>counts[j,z].Keys)).Distinct().OrderBy(d=>d).ToList();
   foreach(int dia in dias){
    /* continuous bars per run of spans that carry this diameter in every zone (owner, 21 November 2026: "bat walang continuous main
       bar sa top?" - 3-16 in spans 1 and 2, 4-20 in span 3 gave none): over the whole line as before, else over each run, continued
       past the support where the diameter changes by the curtailment (top L/4 + Ld, bottom Ld) and hooked at the beam ends */
    var contAt=new int[n];for(int j=0;j<n;j++){int c=int.MaxValue;for(int z=0;z<3;z++)c=Math.Min(c,Count(counts[j,z],dia));contAt[j]=c;}
    int j0=0;while(j0<n){if(contAt[j0]<=0){j0++;continue;}int j1=j0;while(j1+1<n&&contAt[j1+1]>0)j1++;int c=Enumerable.Range(j0,j1-j0+1).Min(j=>contAt[j]);for(int j=j0;j<=j1;j++)contAt[j]=c;
     double ld=Ld(s,dia,top);double xs=j0==0?cover:g.SupportStart[j0]-(top?s.TopExtension*spans[j0-1].Ln:0)-ld,xe=j1==n-1?g.Total-cover:g.SupportStart[j1+1]+g.SupportWidth[j1+1]+(top?s.TopExtension*spans[j1+1].Ln:0)+ld;
     /* a span left out of the estimate splits the run (owner, 22 November 2026: "if hindi isinama sa estimate dapat yung cut ng main is
        hanggang mag lap"): each included part is laid out on its own, ending one lap inside the left-out span as dowels, so the main
        bars run in one length and are spliced only where their length needs it */
     double dowel=SpliceLap(s,dia,top);int a0=j0;while(a0<=j1){while(a0<=j1&&!spans[a0].Include)a0++;if(a0>j1)break;int b0=a0;while(b0+1<=j1&&spans[b0+1].Include)b0++;
      double ps=a0==j0?xs:g.FaceRight[a0-1]-dowel,pe=b0==j1?xe:g.FaceLeft[b0+1]+dowel;
      Continuous(g,s,result,add,nextMark(),name,top,dia,c,cover,extraHoops,ps,pe,a0==0,b0==n-1);a0=b0+1;}
     j0=j1+1;}
    Func<int,int> contOf=j=>j>=0&&j<n?contAt[j]:0;
    if(top){/* top bars in the middle only (more at midspan than at the supports): the central L/2, as the beam estimate's curtailment
       (owner, 20 November 2026: "yung cut bars diba may curtailment setting"), with the same cut-end allowance */
     for(int j=0;j<n;j++){int mid=Count(counts[j,1],dia)-contOf(j);if(mid<=0)continue;double end1=EndAllowance(s,dia,true,2);double a=g.FaceLeft[j]+spans[j].Ln/4-end1,b2=g.FaceRight[j]-spans[j].Ln/4+end1;add(new CutPiece{BarMark=nextMark(),Location="Top extra, midspan of span "+(j+1),Diameter=dia,Top=true,PerLine=mid,Length=b2-a,Start=a,End=b2,Shape="Straight"});}
     /* extra top bars at a support: one set with one bar mark (owner, 22 November 2026: "bakit isang layer lang yung bar pero magkaibang
        bar mark?"). Over an interior support the larger of the left / right counts runs to the curtailment on both sides (L/4 of each
        clear span plus the cut-end allowance), not less than Ld from the face; at an end support the bar is hooked into the support. */
     for(int i=0;i<=n;i++){int left=i>0?Count(counts[i-1,2],dia)-contOf(i-1):0,right=i<n?Count(counts[i,0],dia)-contOf(i):0;double ld=Ld(s,dia,true);bool exterior=i==0||i==n;
      if(!exterior){int both=Math.Max(left,right);if(both<=0)continue;double end1=EndAllowance(s,dia,true,2),reach=ld;/* at least Ld past the near face (a bar crossing the support is developed from each face) */double a=g.FaceRight[i-1]-Math.Max(s.TopExtension*spans[i-1].Ln+end1,reach),b2=g.FaceLeft[i]+Math.Max(s.TopExtension*spans[i].Ln+end1,reach);add(new CutPiece{BarMark=nextMark(),Location="Top extra over support "+(i+1),Diameter=dia,Top=true,PerLine=both,Length=b2-a,Start=a,End=b2,Shape="Straight"});continue;}
      int one=Math.Max(left,right);if(one<=0)continue;bool toLeft=left>right;int j2=toLeft?i-1:i;/* at least Ld past the face, as over an interior support */double ext=Math.Max(s.TopExtension*spans[j2].Ln+EndAllowance(s,dia,true,1),ld);double hook=Hook(s,dia),inSupport=g.SupportWidth[i]-cover;double start=toLeft?g.FaceRight[i-1]-ext:cover,end=toLeft?g.Total-cover:g.FaceLeft[i]+ext;
      add(new CutPiece{BarMark=nextMark(),Location="Top extra at support "+(i+1)+" (exterior, 90° hook)",Diameter=dia,Top=true,PerLine=one,Length=ext+inSupport+hook,Start=start,End=end,Shape="90° hook one end"});}}
    else{var midOf=new int[n];for(int j=0;j<n;j++){int mid=Count(counts[j,1],dia)-contOf(j);if(mid>0){double end1=EndAllowance(s,dia,false,2);double a=g.FaceLeft[j]+s.BottomCut*spans[j].Ln-end1,b2=g.FaceRight[j]-s.BottomCut*spans[j].Ln+end1;
        /* the midspan extras count at a support only when they really reach its face (Ln/6 - allowance <= 0); otherwise they stop short and
           the support still needs all its scheduled bars */if(a<=g.FaceLeft[j]+1e-9&&b2>=g.FaceRight[j]-1e-9)midOf[j]=mid;add(new CutPiece{BarMark=nextMark(),Location="Bottom extra, span "+(j+1),Diameter=dia,PerLine=mid,Length=b2-a,Start=a,End=b2,Shape="Straight"});}}
      /* extra bottom bars at a support: one set per support as the top bars (L/4 of each clear span, not less than Ld from the face) */
      for(int i=0;i<=n;i++){int left=i>0?Count(counts[i-1,2],dia)-contOf(i-1)-midOf[i-1]:0,right=i<n?Count(counts[i,0],dia)-contOf(i)-midOf[i]:0;bool exterior=i==0||i==n;double ld=Ld(s,dia,false);
       if(!exterior){int both=Math.Max(left,right);if(both<=0)continue;double end1=EndAllowance(s,dia,false,2),reach=ld;/* at least Ld past the near face */double a=g.FaceRight[i-1]-Math.Max(.25*spans[i-1].Ln+end1,reach),b2=g.FaceLeft[i]+Math.Max(.25*spans[i].Ln+end1,reach);add(new CutPiece{BarMark=nextMark(),Location="Bottom extra over support "+(i+1),Diameter=dia,PerLine=both,Length=b2-a,Start=a,End=b2,Shape="Straight"});continue;}
       int extra=Math.Max(left,right);if(extra<=0)continue;int j=i==0?0:n-1;double ext=Math.Max(.25*spans[j].Ln+EndAllowance(s,dia,false,1),ld)/* at least Ld past the face */,hook=Hook(s,dia),inSupport=g.SupportWidth[i]-cover;double start=i==0?cover:g.FaceRight[j]-ext,end=i==0?g.FaceLeft[j]+ext:g.Total-cover;
       add(new CutPiece{BarMark=nextMark(),Location="Bottom extra at support "+(i+1)+", span "+(j+1),Diameter=dia,PerLine=extra,Length=ext+inSupport+hook,Start=start,End=end,Shape="90° hook one end"});}}}}
  /* side-face bars: each span, developed into both supports */
  for(int j=0;j<n;j++)foreach(var bar in EstimatorEngine.Bars(g.Rows[j].Cells[11],true)){double ld=Ld(s,bar.Key,false);
   /* inside the beam (owner, 22 November 2026: "yung SFR nagpapakita bang tama?"): at an end support Ld past the face may not fit,
      then the bar stops at the cover with a 90° hook */
   double start=g.FaceLeft[j]-ld,end=g.FaceRight[j]+ld,hk=Hook(s,bar.Key);bool hookStart=start<cover,hookEnd=end>g.Total-cover;if(hookStart)start=cover;if(hookEnd)end=g.Total-cover;
   add(new CutPiece{BarMark=nextMark(),Location="Side-face bars, span "+(j+1),Span=j+1,Diameter=bar.Key,PerLine=bar.Value,Length=end-start+(hookStart?hk:0)+(hookEnd?hk:0),Start=start,End=end,Shape=hookStart&&hookEnd?"90° hooks both ends":hookStart||hookEnd?"90° hook one end":"Straight"});}
  /* stirrups */
  var o=new EstimateOptions{LengthConfig=s.Config,Cover=s.Cover,Hook=s.HookFactor,Fc=s.Config.Input.Fc,GradeSmall=s.Config.GradeSmall,Grade=s.Config.GradeLarge};
  for(int j=0;j<n;j++){var row=g.Rows[j];double ln=spans[j].Ln;List<TieZone> zones;try{zones=TieZones(row,ln,s);}catch(Exception ex){throw new Exception("Span "+(j+1)+": "+ex.Message);}
   foreach(var t in zones){if(t.Count<=0)continue;var shape=HookGeometry.TieParts(g.Width[j]*1000,g.Depth[j]*1000,t.Dia,t.Legs,o);estimates[j].Ties+=t.Count*lineQty;double a=g.FaceLeft[j]+t.From,b2=g.FaceLeft[j]+t.To;
    add(new CutPiece{BarMark=nextMark(),Location="Stirrups, span "+(j+1)+" "+t.Name+" ("+t.Legs+"L @ "+(t.Spacing*1000).ToString("0",Inv)+" mm)",Diameter=t.Dia,PerLine=t.Count,Length=shape.MainHoop,Start=a,End=b2,Shape="Hoop, 135° hooks",SecB=g.Width[j]*1000,SecH=g.Depth[j]*1000,Span=j+1});
    if(t.Legs>2)add(new CutPiece{BarMark=nextMark(),Location="Crossties, span "+(j+1)+" "+t.Name,Diameter=t.Dia,PerLine=t.Count*(t.Legs-2),Length=shape.AdditionalLeg,Start=a,End=b2,Shape="Crosstie 90°/135°",SecB=g.Width[j]*1000,SecH=g.Depth[j]*1000,Span=j+1});}
   if(s.SpecialMomentFrame&&string.IsNullOrEmpty(row.RevisedSpacing)){double need=2*g.Depth[j],endLen=EndZoneLength(row,ln,s);if(endLen+1e-9<need&&endLen<ln/2-1e-9)result.Errors.Add("Beam line "+id+" span "+(j+1)+": the end stirrup zone ("+F(endLen)+" m) is shorter than 2h = "+F(need)+" m (NSCP 418.6.4.1).");if(s.TieOffset>.05+1e-9)result.Errors.Add("Beam line "+id+": first hoop is more than 50 mm from the support face (NSCP 418.6.4.4).");}}
  /* layer spacer bars (owner, 19 November 2026: "Sa BBS sinama mo ba yung bar spacer? If may 2 layers ganon. Kasi 25mm yun e"):
     where the bars of a face need two or more layers, Ø25 spacer bars across the beam between the layers at the set spacing;
     lapped pieces of one bar count once (contact laps lie side by side) */
  {var mine=result.Pieces.Where(p=>p.Line==id&&Longitudinal(p)).ToList();
   for(int j=0;j<n;j++){int tieDia=10;try{var tz=TieZones(g.Rows[j],spans[j].Ln,s);if(tz.Count>0)tieDia=tz.Max(z=>z.Dia);}catch(Exception){}double inner=g.Width[j]*1000-2*s.Cover-2*tieDia;
    foreach(bool top in new[]{true,false}){var intervals=new List<double[]>();double start=double.NaN;int worst=0;int steps=Math.Max(20,(int)(spans[j].Ln/.05));
     for(int k=0;k<=steps;k++){double xs=g.FaceLeft[j]+spans[j].Ln*k/steps;var here=mine.Where(p=>p.Top==top&&p.Start<=xs+1e-9&&p.End>=xs-1e-9).ToList();int count=here.GroupBy(p=>p.BarMark.Split('.')[0]).Sum(q=>q.Max(p=>p.PerLine));int db=here.Count==0?0:here.Max(p=>p.Diameter);
      int layers=count==0?0:(count+PerLayer(inner,db,s.Aggregate)-1)/PerLayer(inner,db,s.Aggregate);
      if(layers>=2){if(double.IsNaN(start)){start=xs;worst=0;}worst=Math.Max(worst,layers-1);}else if(!double.IsNaN(start)){intervals.Add(new[]{start,xs,worst});start=double.NaN;}}
     if(!double.IsNaN(start))intervals.Add(new[]{start,g.FaceRight[j],worst});
     foreach(var iv in intervals){double len=iv[1]-iv[0];int gaps=(int)iv[2];int each=Math.Max(2,(int)Math.Floor(len/s.SpacerSpacing+1e-9)+1);
      add(new CutPiece{BarMark=nextMark(),Location="Layer spacer bars, "+(top?"top":"bottom")+", span "+(j+1)+" ("+(gaps+1)+" layers, "+each+" @ "+(s.SpacerSpacing*1000).ToString("0",Inv)+" mm"+(gaps>1?" x "+gaps+" gaps":"")+")",Diameter=s.SpacerDia,PerLine=each*gaps,Length=inner/1000,Start=iv[0],End=iv[1],Shape="Straight",Span=j+1,Top=top});
      result.Notes.Add("Beam line "+id+" span "+(j+1)+": "+(top?"top":"bottom")+" bars in "+(gaps+1)+" layers over "+F(len)+" m - Ø"+s.SpacerDia+" spacer bars between the layers (NSCP 425.2.2).");}}}}
  /* extra hoops over laps get their marks after the schedule stirrups */
  foreach(var bySpan in lapHoops.GroupBy(q=>q.Item1)){var list=bySpan.OrderBy(q=>q.Item3).ToList();int k=0;while(k<list.Count){var first=list[k];double a=first.Item3,b=first.Item4,limit=first.Item6,worst=first.Item2.Spacing;int sum=first.Item5;int m=k+1;
    while(m<list.Count&&list[m].Item3<=b+1e-9){b=Math.Max(b,list[m].Item4);limit=Math.Min(limit,list[m].Item6);worst=Math.Max(worst,list[m].Item2.Spacing);sum+=list[m].Item5;m++;}
    int count=m-k==1?sum:Math.Max(0,(int)Math.Floor((b-a)/limit+1e-9)+1-((int)Math.Floor((b-a)/Math.Max(worst,1e-6)+1e-9)+1));if(count>0)addHoops(bySpan.Key,first.Item2,a,b,count,limit);k=m;}}
  foreach(var a in deferred)a();
  /* bar marks as in the RCDC schedules (owner, 20 November 2026: "pagparehasin yung bar name sa dxf file"): one numbering per beam
     line - top bars T1, T2 .. from left to right, then bottom bars B.., stirrups and crossties S.., side-face bars SB.., layer
     spacers SP..; edits stay saved under the bar's own key */
  {int no=0;var sameMark=new Dictionary<string,string>();var mineAll=result.Pieces.Concat(result.Deleted).Where(p=>p.Line==id&&!p.Manual).ToList();Func<CutPiece,bool> side=p=>p.Location.StartsWith("Side-face"),spacer=p=>p.Location.StartsWith("Layer spacer"),tie=p=>(p.Shape??"").StartsWith("Hoop",StringComparison.OrdinalIgnoreCase)||(p.Shape??"").StartsWith("Crosstie",StringComparison.OrdinalIgnoreCase);
   Func<CutPiece,string> run=p=>p.Id.Contains(".")?p.Id.Substring(0,p.Id.LastIndexOf('.')):p.Id;var runStart=mineAll.GroupBy(run).ToDictionary(q=>q.Key,q=>q.Min(p=>p.Start));
   foreach(var grp in new[]{new{P="T",F=(Func<CutPiece,bool>)(p=>!tie(p)&&!side(p)&&!spacer(p)&&p.Top)},new{P="B",F=(Func<CutPiece,bool>)(p=>!tie(p)&&!side(p)&&!spacer(p)&&!p.Top)},new{P="S",F=tie},new{P="SB",F=side},new{P="SP",F=spacer}})
    foreach(var p in mineAll.Where(grp.F).OrderBy(p=>Math.Round(runStart[run(p)],3)).ThenBy(p=>p.Location.Contains("continuous")?0:1).ThenBy(p=>(p.Shape??"").StartsWith("Crosstie")?1:0).ThenBy(p=>run(p),StringComparer.Ordinal).ThenBy(p=>p.Start).ToList()){
     /* identical bars share one mark (owner, 22 November 2026: "if same lang naman length ng bar marks at termination niya bat hindi
        na lang same bar mark?"): same face, diameter, grade, shape and ends, cut length (after rounding) and, for hoops, section */
     double mm=p.Length*1000;if(s.CutRounding>0)mm=Math.Ceiling(mm/s.CutRounding-1e-9)*s.CutRounding;string sig=grp.P+"|"+p.Diameter+"|"+p.Grade+"|"+(p.Shape??"")+"|"+Math.Round(mm).ToString(Inv)+"|"+(tie(p)?p.SecB.ToString("0",Inv)+"x"+p.SecH.ToString("0",Inv):"")+(result.Deleted.Contains(p)?"|removed "+p.Id:"");/* a bar removed on the cutting list keeps a mark of its own */
     string sameAs;if(!sameMark.TryGetValue(sig,out sameAs)){sameAs=id+"-"+grp.P+(++no).ToString(Inv);sameMark[sig]=sameAs;}p.BarMark=sameAs;}
   foreach(var c in result.Splices.Where(c=>c.Line==id)){var a=mineAll.FirstOrDefault(p=>p.Id.StartsWith(c.Bar+".")&&Math.Abs(p.End-c.To)<1e-6);var b=mineAll.FirstOrDefault(p=>p.Id.StartsWith(c.Bar+".")&&Math.Abs(p.Start-c.From)<1e-6);if(a!=null&&b!=null)c.Mark=a.Short+"+"+b.Short;}}
  /* bars added by hand on the cutting list: they count in the estimate of their span */
  foreach(var m in s.Added.Where(a=>string.Equals(a.Line,id,StringComparison.OrdinalIgnoreCase))){int j=Math.Max(1,Math.Min(n,m.Span))-1;var copy=new CutPiece{BarMark=m.BarMark,Location=m.Location,Diameter=m.Diameter,PerLine=m.PerLine,Length=m.Length,Shape=m.Shape,ShapeCode=m.ShapeCode,Manual=true,Edited=true,Span=j+1,Start=g.FaceLeft[j],End=g.FaceRight[j]};add(copy);}
  /* spans left out (owner, 20 November 2026: "kapag inuncheck ... hindi lang siya ibibilang yung mga cut bars, stirrups, abang na
     lang ang matitira", "parang dowel na lang"): the bars of an unticked span are not listed; the bars of the neighbouring spans
     stop one lap length (Class B) inside it as dowels (abang) for the later pour */
  if(spans.Any(q=>!q.Include)){Func<CutPiece,bool> spanOnly=p=>{string sh=p.Shape??"";return sh.StartsWith("Hoop")||sh.StartsWith("Crosstie")||p.Location.StartsWith("Side-face")||p.Location.StartsWith("Layer spacer")||p.Location.StartsWith("Extra hoops")||p.Location.StartsWith("Extra crossties");};
   Func<double,List<double[]>> kept=lap=>{var list=new List<double[]>();for(int j=0;j<n;j++){if(spans[j].Include)list.Add(new[]{g.SupportStart[j],g.SupportStart[j+1]+g.SupportWidth[j+1]});else{if(j>0&&spans[j-1].Include)list.Add(new[]{g.FaceLeft[j],Math.Min(g.FaceRight[j],g.FaceLeft[j]+lap)});if(j<n-1&&spans[j+1].Include)list.Add(new[]{Math.Max(g.FaceLeft[j],g.FaceRight[j]-lap),g.FaceRight[j]});}}
    var merged=new List<double[]>();foreach(var iv in list.OrderBy(v=>v[0])){if(merged.Count>0&&iv[0]<=merged[merged.Count-1][1]+1e-9)merged[merged.Count-1][1]=Math.Max(merged[merged.Count-1][1],iv[1]);else merged.Add(new[]{iv[0],iv[1]});}return merged;};
   /* a part that lies only in a dowel zone (a lapped piece starting there) is not kept */Func<double[],bool> inEstimate=iv=>Enumerable.Range(0,n).Any(j=>spans[j].Include&&Math.Min(iv[1],g.SupportStart[j+1]+g.SupportWidth[j+1])-Math.Max(iv[0],g.SupportStart[j])>1e-6);
   Func<double,int> spanAt=pos=>{for(int j=0;j<n;j++)if(pos>=g.FaceLeft[j]-1e-9&&pos<=g.FaceRight[j]+1e-9)return j;return -1;};
   foreach(var p in result.Pieces.Where(q=>q.Line==id&&!q.Manual).ToList()){
    /* bars of the unticked span itself (stirrups, its extra bars, side-face bars, spacers) go; bars that cross into it become dowels */
    if(p.Span>0&&!spans[p.Span-1].Include){result.Pieces.Remove(p);result.Excluded.Add(p);continue;}if(spanOnly(p)||p.Edited)continue;/* a bar edited on the cutting list keeps the length typed */
    double lap=SpliceLap(s,p.Diameter,p.Top),h=Hook(s,p.Diameter);var parts=kept(lap).Select(iv=>new[]{Math.Max(iv[0],p.Start),Math.Min(iv[1],p.End)}).Where(iv=>iv[1]-iv[0]>1e-6&&inEstimate(iv)).ToList();
    if(parts.Count==1&&Math.Abs(parts[0][0]-p.Start)<1e-9&&Math.Abs(parts[0][1]-p.End)<1e-9){/* laid out to end as a dowel already: say so */var into=new List<string>();foreach(double xEnd in new[]{p.Start,p.End}){int j=spanAt(xEnd);if(j>=0&&!spans[j].Include&&xEnd>g.FaceLeft[j]+1e-6&&xEnd<g.FaceRight[j]-1e-6)into.Add((j+1).ToString(Inv));}if(into.Count>0&&!p.Location.Contains("dowel"))p.Location+=" - dowel (abang) into span "+string.Join(" and ",into.Distinct());continue;}
    int at=result.Pieces.IndexOf(p);result.Pieces.Remove(p);if(parts.Count==0){result.Excluded.Add(p);continue;}
    string code=p.ShapeCode;bool hookStart=code=="HOOK2"||(code=="HOOK1"&&p.Start<=cover+1e-6),hookEnd=code=="HOOK2"||code=="CRANKHOOK"||(code=="HOOK1"&&p.Start>cover+1e-6),crank=code.StartsWith("CRANK");
    double extra=Math.Max(0,p.Length-(p.End-p.Start)-((hookStart?1:0)+(hookEnd?1:0))*h);
    for(int k=0;k<parts.Count;k++){var iv=parts[k];bool keepStart=Math.Abs(iv[0]-p.Start)<1e-9,keepEnd=Math.Abs(iv[1]-p.End)<1e-9;bool hs=hookStart&&keepStart,he=hookEnd&&keepEnd,ck=crank&&keepStart;
     var q=k==0?p:new CutPiece{Group=p.Group,Line=p.Line,Key=p.Id+"~"+k,BarMark=p.BarMark+"~"+k,Diameter=p.Diameter,Grade=p.Grade,PerLine=p.PerLine,Lines=p.Lines,Top=p.Top,LapMm=p.LapMm,SecB=p.SecB,SecH=p.SecH};
     q.Start=iv[0];q.End=iv[1];q.Span=0;q.Length=iv[1]-iv[0]+((hs?1:0)+(he?1:0))*h+(ck?extra:0);q.Shape=ck?(he?"Cranked lap splice, 90° hook one end":"Cranked lap splice"):hs&&he?"90° hooks both ends":hs||he?"90° hook one end":"Straight";
     var ends=new List<string>();if(!keepStart){int j=spanAt(iv[0]);if(j>=0&&!spans[j].Include)ends.Add((j+1).ToString(Inv));}if(!keepEnd){int j=spanAt(iv[1]);if(j>=0&&!spans[j].Include)ends.Add((j+1).ToString(Inv));}
     string baseLocation=System.Text.RegularExpressions.Regex.Replace(p.Location.Split(new[]{" - dowel"},StringSplitOptions.None)[0]," \\(lap in span \\d+\\)","");q.Location=baseLocation+(ends.Count>0?" - dowel (abang) into span "+string.Join(" and ",ends.Distinct()):"");
     for(int j=0;j<n;j++){double from=j==0?0:g.SupportStart[j]+g.SupportWidth[j]/2,to=j==n-1?g.Total:g.SupportStart[j+1]+g.SupportWidth[j+1]/2;if(q.Start>=from-1e-9&&q.End<=to+1e-9){q.Span=j+1;break;}}
     Shape(q,s);result.Pieces.Insert(Math.Min(at+k,result.Pieces.Count),q);}}
   result.Splices.RemoveAll(c=>c.Line==id&&!kept(c.Lap).Any(iv=>c.From>=iv[0]-1e-9&&c.To<=iv[1]+1e-9));
   /* steel shared to the spans again from the bars that remain */
   foreach(var e in estimates){e.Kg=0;e.KgByDiameter.Clear();}
   foreach(var p in result.Pieces.Where(q=>q.Line==id)){double kg=p.Kg,len=Math.Max(1e-9,p.End-p.Start);for(int j=0;j<n;j++){double from=j==0?0:g.SupportStart[j]+g.SupportWidth[j]/2,to=j==n-1?g.Total:g.SupportStart[j+1]+g.SupportWidth[j+1]/2;double overlap=Math.Max(0,Math.Min(to,p.End)-Math.Max(from,p.Start));if(overlap<=0)continue;double share=kg*overlap/len;estimates[j].Kg+=share;double v;estimates[j].KgByDiameter[p.Diameter]=(estimates[j].KgByDiameter.TryGetValue(p.Diameter,out v)?v:0)+share;}}
   for(int j=0;j<n;j++)if(!spans[j].Include){estimates[j].Ties=0;}
   result.Notes.Add("Beam line "+id+": span(s) "+string.Join(", ",Enumerable.Range(0,n).Where(j=>!spans[j].Include).Select(j=>(j+1).ToString(Inv)))+" left out - their own bars are not listed; the bars of the spans beside them stop one lap length inside as dowels (abang).");}
  var geo=new CutLineGeometry{Line=id,SupportStart=g.SupportStart,SupportWidth=g.SupportWidth,FaceLeft=g.FaceLeft,FaceRight=g.FaceRight,Width=g.Width,Depth=g.Depth,Slab=spans.Select(q=>q.Slab).ToArray(),Ln=spans.Select(q=>q.Ln).ToArray(),Total=g.Total,Cover=s.Cover/1000,Marks=spans.Select(q=>q.Mark).ToArray(),Rows=g.Rows,Included=spans.Select(q=>q.Include).ToArray(),TopExtension=s.TopExtension,BottomCut=s.BottomCut};
  for(int j=0;j<n;j++){try{geo.Ties.Add(TieZones(g.Rows[j],spans[j].Ln,s));}catch(Exception){geo.Ties.Add(new List<TieZone>());}}
  foreach(bool top in new[]{true,false})(top?geo.TopZones:geo.BottomZones).AddRange(SpliceZones(g,s,top));result.Geometry.Add(geo);
  result.Spans.AddRange(estimates);
 }
 static List<double[]> SpliceZones(Geo g,CutSettings s,bool top){int n=g.Spans.Count;var zones=new List<double[]>();for(int j=0;j<n;j++){double ln=g.Spans[j].Ln;
   if(s.SpecialMomentFrame){double h2=2*g.Depth[j];if(ln>2*h2)zones.Add(new[]{g.FaceLeft[j]+h2,g.FaceRight[j]-h2,j});}
   else if(top)zones.Add(new[]{g.FaceLeft[j]+ln/3,g.FaceRight[j]-ln/3,j});
   else if(j<n-1)zones.Add(new[]{g.FaceRight[j]-ln/4,g.FaceLeft[j+1]+g.Spans[j+1].Ln/4,j});}return zones;}
 static void Continuous(Geo g,CutSettings s,CutResult result,Action<CutPiece> add,string barMark,string face,bool top,int dia,int count,double cover,Action<int,TieZone,double,double,int,double> addExtraHoops=null,double runStart=double.NaN,double runEnd=double.NaN,bool hookStart=true,bool hookEnd=true){
  int n=g.Spans.Count;double lap=SpliceLap(s,dia,top),hook0=Hook(s,dia),xs=double.IsNaN(runStart)?cover:runStart,xe=double.IsNaN(runEnd)?g.Total-cover:runEnd;double endHook=hookEnd?hook0:0;
  /* development into the exterior supports: straight length available before the hook */
  var ldh=s.Config.Rounded(s.Config.Values(dia,top).Ldh)/1000;foreach(int i in new[]{0,n})if((i==0?hookStart:hookEnd)&&g.SupportWidth[i]-cover+1e-9<ldh)result.Errors.Add("Beam line "+g.Spans[0].Line+" "+face.ToLowerInvariant()+" "+dia+" mm: support "+(i+1)+" ("+(g.SupportWidth[i]*1000).ToString("0",Inv)+" mm) is narrower than Ldh "+(ldh*1000).ToString("0",Inv)+" mm + cover for the hooked end.");
  var zones=SpliceZones(g,s,top).Where(z=>z[0]>=xs-1e-9&&z[1]<=xe+1e-9).ToList();
  double p=xs;int piece=0;
  while(true){bool firstPiece=piece==0;double startHook=firstPiece&&hookStart?hook0:0;
   if(xe-p+startHook+endHook<=s.MaxBar+1e-9){string shape=firstPiece?(startHook>0&&endHook>0?"90° hooks both ends":startHook>0||endHook>0?"90° hook one end":"Straight"):(endHook>0?"Cranked lap splice, 90° hook one end":"Cranked lap splice");add(new CutPiece{BarMark=barMark+(piece>0?"."+(piece+1):""),Location=face+" continuous "+(piece==0?"(one length)":"(last piece)"),Diameter=dia,Top=top,PerLine=count,Length=xe-p+startHook+endHook,Start=p,End=xe,Shape=shape,LapMm=firstPiece?0:lap*1000});break;}
   double reach=p+s.MaxBar-startHook;double best=double.NaN;double[] chosen=null;bool preferred=true,forced=false;
   /* lap position (owner, 19 November 2026: "Sure ka sa mga lap location?"): special moment frames - top bars lapped about midspan,
      bottom bars near the ends of the allowed zone (just outside 2h, away from the midspan positive moment); the farthest such
      position within reach of the bar is used. Only when none fits is the lap put at the farthest allowed point (flagged). */
   if(s.SpecialMomentFrame)foreach(var z in zones){int sp=(int)z[2];double mid=(g.FaceLeft[sp]+g.FaceRight[sp])/2,limit=Math.Min(z[1],reach);var cands=new List<double>();
    if(top)cands.Add(Math.Max(z[0],Math.Min(limit-lap,mid-lap/2)));else{if(z[1]<=reach+1e-9)cands.Add(z[1]-lap);cands.Add(z[0]);}
    foreach(double c in cands){if(c+1e-9<z[0]||c+lap>limit+1e-9||c<=p+lap)continue;if(double.IsNaN(best)||c>best){best=c;chosen=z;}}}
   if(chosen==null){preferred=!s.SpecialMomentFrame;foreach(var z in zones){double end=Math.Min(z[1],reach);double start=end-lap;if(start+1e-9<z[0]||start<=p+lap)continue;if(double.IsNaN(best)||start>best){best=start;chosen=z;}}}
   /* no allowed zone can take the lap (owner, 20 November 2026: "bat sa top walang cranked bars" - a short span with 2h zones
      leaves less room than the Class B lap): the lap goes to midspan of the farthest span within reach, still cranked, so the line
      keeps all its bars; the splice check reports it NG (Type 2 mechanical splices or a longer bar) */
   if(chosen==null){for(int j=0;j<n;j++){double mid=(g.FaceLeft[j]+g.FaceRight[j])/2,st=mid-lap/2;if(st<=p+lap||st+lap>reach+1e-9||st+lap>xe-1e-9)continue;if(double.IsNaN(best)||st>best){best=st;chosen=new double[]{g.FaceLeft[j],g.FaceRight[j],j};}}
    if(chosen!=null){forced=true;preferred=false;result.Errors.Add("Beam line "+g.Spans[0].Line+" "+face.ToLowerInvariant()+" "+dia+" mm: the lap ("+F(lap)+" m) does not fit an allowed splice zone; lapped at midspan of span "+((int)chosen[2]+1)+" - use Type 2 mechanical splices or a longer bar there.");}}
   if(chosen==null){result.Errors.Add("Beam line "+g.Spans[0].Line+" "+face.ToLowerInvariant()+" "+dia+" mm: no allowed splice zone within reach of a "+s.MaxBar.ToString("0.##",Inv)+" m bar from "+F(p)+" m (lap "+F(lap)+" m). Use a longer bar or review the splice zones.");add(new CutPiece{BarMark=barMark+"."+(piece+1),Location=face+" continuous (NO VALID SPLICE)",Diameter=dia,Top=top,PerLine=count,Length=Math.Min(s.MaxBar,xe-p+startHook),Start=p,End=Math.Min(xe,reach),Shape="REVIEW"});break;}
   int span=(int)chosen[2];add(new CutPiece{BarMark=barMark+"."+(piece+1),Location=face+" continuous piece "+(piece+1)+" (lap in span "+(span+1)+")",Diameter=dia,Top=top,PerLine=count,Length=best+lap-p+startHook,Start=p,End=best+lap,Shape=firstPiece?(startHook>0?"90° hook one end":"Straight"):"Cranked lap splice",LapMm=firstPiece?0:lap*1000});
   var check=new CutSplice{Line=g.Spans[0].Line,Bar=barMark,Diameter=dia,Span=span+1,From=best,To=best+lap,Lap=lap,ZoneFrom=chosen[0],ZoneTo=chosen[1],Ok=true,Status="OK"};
   if(s.SpecialMomentFrame){var row=g.Rows[span];double local=best-g.FaceLeft[span],localEnd=local+lap;var spacings=TieZones(row,g.Spans[span].Ln,s).Where(z=>localEnd>z.From&&local<z.To).Select(z=>z.Spacing).ToList();
    double d=g.Depth[span]-cover-.010-dia/2000.0,limit=Math.Min(d/4,.100),worst=spacings.Count==0?double.NaN:spacings.Max();
    if(double.IsNaN(worst)||worst>limit+1e-9){
     /* 418.6.3.3 requires hoops over the lap at min(d/4, 100 mm): extra hoops are added between the schedule hoops */
     var z0=TieZones(row,g.Spans[span].Ln,s).FirstOrDefault(z=>localEnd>z.From&&local<z.To);if(z0!=null&&addExtraHoops!=null){int need=(int)Math.Floor(lap/limit+1e-9)+1,have=(int)Math.Floor(lap/worst+1e-9)+1,extra=Math.Max(0,need-have);
      if(extra>0)addExtraHoops(span,z0,best,best+lap,extra,limit);check.Status="OK";check.Note="Schedule hoops at "+(worst*1000).ToString("0",Inv)+" mm; "+extra+" extra hoops added over the lap for min(d/4, 100) = "+(limit*1000).ToString("0",Inv)+" mm (418.6.3.3).";}
     else{check.Ok=false;check.Status="NG";check.Note="Hoops over the lap at "+(double.IsNaN(worst)?"?":(worst*1000).ToString("0",Inv))+" mm exceed min(d/4, 100 mm) = "+(limit*1000).ToString("0",Inv)+" mm (418.6.3.3): add hoops at that spacing over the lap.";}}
    else check.Note="Hoops over the lap at "+(worst*1000).ToString("0",Inv)+" mm <= "+(limit*1000).ToString("0",Inv)+" mm.";
    check.Note+=" Class B lap, "+(top?"top":"bottom")+(preferred?(top?" bars about midspan.":" bars just outside 2h, away from midspan."):" - no preferred position within reach: lapped at the farthest allowed point; consider a longer bar or a coupler.");}
   else check.Note=top?"Top bars spliced in the middle third.":"Bottom bars spliced over the interior support.";
   if(forced){check.Ok=false;check.Status="NG";check.ZoneFrom=check.ZoneTo=0;check.Note="Lap longer than the allowed splice zone (NSCP 418.6.3.3: not within 2h of the faces) - lapped at midspan; use Type 2 mechanical splices or a longer bar. "+check.Note;}
   result.Splices.Add(check);p=best;piece++;if(piece>200)throw new Exception("Too many splices; check the span lengths.");}
 }
 /* POW main piece allowance at the cut ends of a curtailed bar (per end), the same choices as the beam estimate */
 internal static double EndAllowance(CutSettings s,int dia,bool top,int cutEnds){if(cutEnds<=0)return 0;switch(s.Allowance){case 1:case 3:return Ld(s,dia,top);case 2:return Lap(s,dia,top)/cutEnds;default:return 0;}}
 internal static readonly string[] AllowanceNames={"None (detail required)","Ld at both piece ends","1 x lap (config A/B)","Hook Ldh / cut-end Ld"};
 /* bar bending schedule shape and outside dimensions (mm); the cut length stays the authority */
 internal static void Shape(CutPiece p,CutSettings s){string sh=(p.Shape??"").ToUpperInvariant();p.ShapeCode=sh.StartsWith("CRANKED")?(sh.Contains("HOOK ONE")?"CRANKHOOK":"CRANK"):sh.StartsWith("HOOP")?"HOOP":sh.StartsWith("CROSSTIE")?"CROSSTIE":sh.Contains("HOOKS BOTH")?"HOOK2":sh.Contains("HOOK ONE")?"HOOK1":"STRAIGHT";double db=p.Diameter,L=p.Length*1000;LengthResult v=null;try{v=s.Config.Values(p.Diameter,false);}catch(Exception){}
  double r=v==null?3*db:v.MainInside/2,leg=v==null?12*db+r+db:v.Tail90+r+db,hook=v==null?0:s.Config.Rounded(v.Cut90);double cover=s.Cover;
  switch(p.ShapeCode){case "HOOK1":p.DimB=Math.Round(leg);p.DimA=Math.Round(L-hook+r+db);p.DimC=0;break;case "HOOK2":p.DimA=Math.Round(leg);p.DimC=Math.Round(leg);p.DimB=Math.Round(L-2*hook+2*(r+db));break;
   case "HOOP":p.DimA=Math.Round(p.SecB-2*cover);p.DimB=Math.Round(p.SecH-2*cover);p.DimC=v==null?Math.Max(6*db,75):Math.Round(v.Tail135);break;case "CROSSTIE":p.DimA=Math.Round(p.SecH-2*cover);p.DimB=v==null?Math.Max(6*db,75):Math.Round(v.Tail135);/* C = the other hook: 90° tail, or a second 135° tail for a 135° / 135° tie */p.DimC=sh.Contains("135° / 135°")?p.DimB:v==null?Math.Max(6*db,75):Math.Round(v.Tail90);break;case "CRANK":{/* owner (20 November 2026, "may bent yung paglap", RCDC column bars): A = compression lap (NSCP 2015 425.5.5.1:
     0.071 fy db for fy up to 420 MPa, (0.13 fy - 24) db above, at least 300 mm), B = crank at 1:6, C = offset (one bar diameter),
     D = the rest of the cut length */double fy=p.Diameter<=12?s.Config.FySmall:s.Config.FyLarge;double lap=p.LapMm>0?p.LapMm:Math.Max(300,fy<=420?0.071*fy*db:(0.13*fy-24)*db);
    p.DimA=Math.Ceiling(lap/10)*10;p.DimC=db;p.DimB=Math.Ceiling(Math.Sqrt(37)*db);p.DimD=Math.Max(0,Math.Round(L-p.DimA-p.DimB));break;}
   case "CRANKHOOK":{/* owner (20 November 2026, "again yung bend sa lap zone"): the beam bar that enters a lap is cranked there; the
     last piece of a line also has the 90° hook at the exterior support. A = lap (Class B, from the configuration), B = crank at 1:6,
     C = offset (one bar diameter), D = straight to the hook, E = hook leg */
    p.DimA=Math.Ceiling(p.LapMm/10)*10;p.DimC=db;p.DimB=Math.Ceiling(Math.Sqrt(37)*db);p.DimE=Math.Round(leg);p.DimD=Math.Max(0,Math.Round(L-hook+r+db-p.DimA-p.DimB));break;}
   default:p.DimA=Math.Round(L);p.DimB=p.DimC=0;break;}}
 /* the bars of a section as the schedule gives them (owner, 20 November 2026: "hindi niya accurately na dradrawing yung cross
    section"): one line of a schedule cell is one layer - line 1 = 1st layer, line 2 = 2nd layer; left / midspan / right by the
    position in the span (quarter points, in a support: the cell at that end) */
 internal static List<List<int>> SectionLayers(CutLineGeometry geo,double x,bool top){var layers=new List<List<int>>();if(geo==null||geo.Rows==null)return layers;int j=0;for(int k=0;k<geo.Ln.Length;k++)if(x>=geo.SupportStart[k])j=k;var row=j<geo.Rows.Length?geo.Rows[j]:null;if(row==null)return layers;
  double local=x-geo.FaceLeft[j],ln=geo.Ln[j];int zone=local<.25*ln?0:local>.75*ln?2:1;foreach(var entry in row.Cells[(top?5:2)+zone]){Dictionary<int,int> bars;try{bars=EstimatorEngine.Bars(new[]{entry});}catch(Exception){continue;}var list=new List<int>();foreach(var kv in bars.OrderByDescending(q=>q.Key))for(int i=0;i<kv.Value;i++)list.Add(kv.Key);if(list.Count>0)layers.Add(list);}return layers;}
 /* the bars that really cross a section (owner, 22 November 2026: "ayusin mo din yung bbs elevation, icheck mo sa section"): extra
    bars run L/4 (L/6 bottom) past the face plus the end allowance, so on short spans they pass the middle of the span and the
    section must show them, the same as the elevation. Two pieces of one bar lapping at the cut count once. Layer 1 holds the
    continuous bars and then extras up to the largest first-layer count the schedule gives this face in the span; the rest go
    to the next layers. */
 internal static List<List<CutPiece>> CrossingLayers(CutLineGeometry geo,IEnumerable<CutPiece> pieces,double x,bool top){var layers=new List<List<CutPiece>>();if(geo==null)return layers;
  int j=0;for(int k=0;k<geo.Ln.Length;k++)if(x>=geo.SupportStart[k])j=k;
  var here=pieces.Where(p=>Longitudinal(p)&&p.Top==top&&p.Start<=x+1e-9&&p.End>=x-1e-9).GroupBy(p=>{string id=p.Id??"";int dot=id.IndexOf('.');return dot>0?id.Substring(0,dot):id;}).Select(q=>q.OrderByDescending(p=>p.PerLine).First()).OrderByDescending(p=>p.Location!=null&&p.Location.Contains("continuous")).ThenByDescending(p=>p.Diameter).ToList();
  var bars=new List<CutPiece>();foreach(var p in here)for(int r=0;r<p.PerLine;r++)bars.Add(p);if(bars.Count==0)return layers;
  int cap=0;var row=geo.Rows!=null&&j<geo.Rows.Length?geo.Rows[j]:null;if(row!=null)for(int zone=0;zone<3;zone++){var cell=row.Cells[(top?5:2)+zone];if(cell==null||cell.Count==0)continue;try{cap=Math.Max(cap,EstimatorEngine.Bars(new[]{cell[0]}).Values.Sum());}catch(Exception){}}
  int fit;{double b=geo.Width[j]*1000,inner=b-2*geo.Cover*1000-20;int d=bars.Max(p=>p.Diameter);double gap=Math.Max(25,d);fit=Math.Max(2,(int)Math.Floor((inner+gap)/(d+gap)));}if(cap<=0)cap=fit;
  /* layer 1 as scheduled, the next layers as many bars as fit across the width; the bars of one mark stay in one layer when they fit */
  var rows=new List<List<CutPiece>>();Func<int,int> room=i=>i==0?cap:Math.Max(cap,fit);
  foreach(var grp in bars.GroupBy(p=>p.Id).Select(q=>q.ToList())){var left=grp;while(left.Count>0){int target=-1;for(int i=0;i<rows.Count;i++)if(room(i)-rows[i].Count>=left.Count){target=i;break;}
    if(target<0&&left.Count>room(rows.Count)){/* too many for one layer: fill the last layer, the rest goes on */int last=rows.Count-1;if(last>=0&&room(last)-rows[last].Count>0){int take=room(last)-rows[last].Count;rows[last].AddRange(left.Take(take));left=left.Skip(take).ToList();continue;}rows.Add(left.Take(room(rows.Count)).ToList());left=left.Skip(rows[rows.Count-1].Count).ToList();continue;}
    if(target<0){rows.Add(new List<CutPiece>());target=rows.Count-1;}rows[target].AddRange(left);left=new List<CutPiece>();}}
  foreach(var row2 in rows)layers.Add(Symmetric(row2));return layers;}
 /* the bars of one mark sit symmetrically in a layer (owner, 22 November 2026: "dapat ... magkabilang dulo yung sinelect kong bar"):
    pairs of a mark take the two outermost free places, an odd bar goes to the middle */
 internal static List<CutPiece> Symmetric(List<CutPiece> layer){int n=layer.Count;var slot=new CutPiece[n];int l=0,r=n-1;var odd=new List<CutPiece>();
  foreach(var grp in layer.GroupBy(p=>p.Id).OrderByDescending(q=>q.First().Location!=null&&q.First().Location.Contains("continuous")).ThenByDescending(q=>q.Count())){var list=grp.ToList();int k=0;while(list.Count-k>=2&&l<r){slot[l++]=list[k++];slot[r--]=list[k++];}while(k<list.Count)odd.Add(list[k++]);}
  var free=Enumerable.Range(0,n).Where(i=>slot[i]==null).OrderBy(i=>Math.Abs(i-(n-1)/2.0)).ToList();for(int i=0;i<odd.Count&&i<free.Count;i++)slot[free[i]]=odd[i];return slot.Where(x=>x!=null).ToList();}
 internal static string CrossingText(List<List<CutPiece>> layers){return string.Join(" / ",layers.Select(l=>string.Join(" + ",l.GroupBy(p=>p.Diameter).OrderByDescending(q=>q.Key).Select(q=>q.Count()+"-Ø"+q.Key))));}
 internal static string LayersText(List<List<int>> layers){return string.Join(" / ",layers.Select(l=>string.Join(" + ",l.GroupBy(d=>d).OrderByDescending(q=>q.Key).Select(q=>q.Count()+"-Ø"+q.Key))));}
 internal static string ShapeName(string code){switch(code){case "CRANK":return "Cranked bar at lap splice";case "CRANKHOOK":return "Cranked at lap, 90° hook other end";case "HOOK1":return "L-bar (90° hook one end)";case "HOOK2":return "U-bar (90° hooks both ends)";case "HOOP":return "Closed hoop, 135° hooks";case "CROSSTIE":return "Crosstie 135° / 90°";default:return "Straight";}}
 internal static int GradeOf(LengthConfiguration c,int dia){if(dia<=12)return c.GradeSmall;if(dia>=16)return c.GradeLarge;throw new Exception("13-15 mm bars need a project-specific grade.");}
 public static string Report(CutResult r,CutSettings s,IEnumerable<CutSpan> spans){var b=new StringBuilder();
  b.AppendLine("BEAM CUTTING LIST AND ESTIMATE");b.AppendLine();b.AppendLine("## 01  BASIS");foreach(var note in r.Notes)b.AppendLine(note);b.AppendLine("Cover "+s.Cover.ToString("0",Inv)+" mm; longest bar "+s.MaxBar.ToString("0.##",Inv)+" m; commercial lengths "+CommercialBars.FormatLengths(s.Stocks)+" m; stirrup end zones "+(s.ShearZones?(s.SpecialMomentFrame?"2h (ductile, D x 2)":"L / 3 (non-ductile)"):(s.EndZone*100).ToString("0.#",Inv)+"% of the clear span")+" where the schedule gives no spacing text.");b.AppendLine();
  b.AppendLine("## 02  BEAM LINES");b.AppendLine("Line      Span  Mark        Ln (m)   Left supp (mm)  Right supp (mm)  Slab (mm)  Qty  In estimate");foreach(var sp in spans)b.AppendLine(sp.Line.PadRight(10)+"".PadRight(6)+sp.Mark.PadRight(12)+F(sp.Ln).PadRight(9)+(sp.LeftSupport*1000).ToString("0",Inv).PadRight(16)+(sp.RightSupport*1000).ToString("0",Inv).PadRight(17)+(sp.Slab*1000).ToString("0",Inv).PadRight(11)+sp.Quantity.ToString(Inv).PadRight(5)+(sp.Include?"Yes":"No"));b.AppendLine();
  if(r.Errors.Count>0){b.AppendLine("## 03  REVIEW REQUIRED");foreach(var e in r.Errors)b.AppendLine("- "+e);b.AppendLine();}
  b.AppendLine("## 04  SPLICE ZONE CHECK");b.AppendLine("Line      Bar          Dia  Span  Lap from-to (m)      Allowed zone (m)     Lap (m)  Result");foreach(var c in r.Splices)b.AppendLine(c.Line.PadRight(10)+c.Shown.PadRight(13)+c.Diameter.ToString(Inv).PadRight(5)+c.Span.ToString(Inv).PadRight(6)+(F(c.From)+" - "+F(c.To)).PadRight(21)+(F(c.ZoneFrom)+" - "+F(c.ZoneTo)).PadRight(21)+F(c.Lap).PadRight(9)+c.Status+"  "+c.Note);if(r.Splices.Count==0)b.AppendLine("No splices: every continuous bar fits one length.");b.AppendLine();
  b.AppendLine("## 05  CUTTING LIST");b.AppendLine("Bar mark      Location                                            Dia  Grade  Cut (m)   Pcs/line  Lines  Pcs     Shape                 kg");foreach(var p in r.Pieces)b.AppendLine(p.BarMark.PadRight(14)+(p.Location.Length>50?p.Location.Substring(0,50):p.Location).PadRight(52)+p.Diameter.ToString(Inv).PadRight(5)+p.Grade.ToString(Inv).PadRight(7)+F(p.Length).PadRight(10)+p.PerLine.ToString(Inv).PadRight(10)+p.Lines.ToString(Inv).PadRight(7)+p.Pieces.ToString(Inv).PadRight(8)+p.Shape.PadRight(22)+p.Kg.ToString("0.00",Inv));b.AppendLine();
  b.AppendLine("## 06  COMMERCIAL BARS (cutting list, all spans)");b.AppendLine("Grade  Dia  Cut (m)   Pieces  Stock (m)  Pcs/stock  Bars to buy  Offcut (m)");foreach(var p in r.Purchases)b.AppendLine(p.Grade.ToString(Inv).PadRight(7)+p.Diameter.ToString(Inv).PadRight(5)+F(p.Cut).PadRight(10)+p.Pieces.ToString(Inv).PadRight(8)+(p.Choice==null?"-":p.Choice.Length.ToString("0.##",Inv)).PadRight(11)+(p.Choice==null?"-":p.Choice.PiecesPerStock.ToString(Inv)).PadRight(11)+(p.Choice==null?"-":p.Choice.Bars.ToString(Inv)).PadRight(13)+(p.Choice==null?"-":p.Choice.Waste.ToString("0.00",Inv)));
  foreach(var g in r.Purchases.Where(p=>p.Choice!=null).GroupBy(p=>new{p.Grade,p.Diameter,p.Choice.Length}))b.AppendLine("Buy: Grade "+g.Key.Grade+" "+g.Key.Diameter+" mm x "+g.Key.Length.ToString("0.##",Inv)+" m = "+g.Sum(p=>p.Choice.Bars).ToString(Inv)+" bars");b.AppendLine();
  b.AppendLine("## 06A  CUTTING PATTERNS");foreach(var p in r.Patterns)b.AppendLine(p.Id.PadRight(8)+("G"+p.Grade+" "+p.Diameter+"mm").PadRight(11)+(p.Bars+" x "+p.Stock.ToString("0.0#",Inv)+" m").PadRight(14)+CuttingPatterns.Describe(p)+"  for "+CuttingPatterns.MarksOf(p)+"  offcut "+p.Offcut.ToString("0.000",Inv));foreach(var o in CuttingPatterns.Summary(r.Patterns))b.AppendLine("Order G"+o.Grade+" "+o.Diameter+" mm: "+string.Join(", ",o.BarsByStock.OrderByDescending(k=>k.Key).Select(k=>k.Value+" x "+k.Key.ToString("0.0#",Inv)+" m"))+" ("+o.Kg.ToString("0.00",Inv)+" kg, offcut "+o.WastePercent.ToString("0.0",Inv)+"%)");b.AppendLine();
  if(r.Smf.Count>0){b.AppendLine("## 06B  SPECIAL MOMENT FRAME DETAILING CHECK (NSCP 2015 418.6 / 418.8)");foreach(var c in r.Smf)b.AppendLine(c.Line.PadRight(10)+(c.Span>0?c.Span.ToString(Inv):"-").PadRight(5)+c.Item+" ["+c.Clause+"]: required "+c.Required+", provided "+c.Provided+" - "+(c.Ok?"OK":"NOT OK"));b.AppendLine();}
  b.AppendLine("## 07  ESTIMATE PER SPAN");b.AppendLine("Line      Span  Mark        In   Ln (m)   Rebar (kg)  Stirrup sets  Concrete (m3)  Forms (m2)");foreach(var e in r.Spans)b.AppendLine(e.Line.PadRight(10)+e.Span.ToString(Inv).PadRight(6)+e.Mark.PadRight(12)+(e.Include?"Yes":"No").PadRight(5)+F(e.Ln).PadRight(9)+e.Kg.ToString("0.00",Inv).PadRight(12)+e.Ties.ToString(Inv).PadRight(14)+e.Concrete.ToString("0.000",Inv).PadRight(15)+e.Formwork.ToString("0.00",Inv));
  b.AppendLine("Included spans: rebar "+r.IncludedKg.ToString("0.00",Inv)+" kg, concrete "+r.IncludedConcrete.ToString("0.000",Inv)+" m3, forms "+r.IncludedFormwork.ToString("0.00",Inv)+" m2.");
  foreach(var d in r.Spans.Where(e=>e.Include).SelectMany(e=>e.KgByDiameter).GroupBy(k=>k.Key).OrderBy(k=>k.Key))b.AppendLine("  "+d.Key+" mm: "+d.Sum(k=>k.Value).ToString("0.00",Inv)+" kg");
  b.AppendLine();b.AppendLine("Generated cutting list for estimating and site checking; it is not an engineer's approval. Confirm splice locations, cut-offs and hooks against the approved structural drawings.");
  return b.ToString();}
}
}
