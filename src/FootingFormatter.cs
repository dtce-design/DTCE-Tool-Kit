using System;using System.IO;using System.Linq;using System.Text;using System.Text.RegularExpressions;using System.Collections.Generic;using System.Globalization;
namespace BeamScheduleFormatter {
/* Foundation schedule formatter (owner, 11 December 2026: "gawa ng schedule formatter for foundation", with the RCDC FOOTING SCHEDULE DXF and the
   owner's Foundation_Template.dxf). The RCDC footing schedule is read from its header captions (FOOTING NUMBERS, COLUMN NUMBERS, FOOTING TYPE, STEP,
   L, B, D1, D2, BOTTOM / TOP ALONG B / ALONG L, STIRRUPS, SFR, REMARKS) and written into the owner's SCHEDULE OF FOUNDATION template. */
class FootingRow {public string Mark="",Columns="",Type="",Step="",L="",B="",D1="",D2="",BotB="",BotL="",TopB="",TopL="",StirB="",StirL="",Sfr="",Remarks="";}
class FootingGroup {public string Mark;public List<FootingRow> Source=new List<FootingRow>();public FootingRow Row{get{return Source[0];}}
 public string Originals{get{return string.Join(", ",Source.Select(s=>s.Mark));}}
 public string Columns{get{return string.Join(",",Source.SelectMany(s=>s.Columns.Split(new[]{',',' '},StringSplitOptions.RemoveEmptyEntries)).Distinct());}}
 /* the twelve template cells: mark, type, step, B, L, D1, D2, bottom parallel to B / L, top parallel to B / L, SFR */
 public string[] Cells;}
class FootingFormatResult {public Dxf Drawing;public List<FootingGroup> Groups;public int SourceCount;public string Material="";public List<string> Notes=new List<string>();}
static class FootingScheduleReader {
 internal static string Plain(Entity e){return Regex.Replace(SlabFormatter.Plain(e),@"%%[uUoO]","").Trim();}
 /* the middle of a text: TEXT with a justification has its alignment point in 11 / 21; left-justified text is measured from 10 */
 internal static double X(Entity e){string t=Plain(e);double h=e.Num(40),w=t.Length*h*0.6;
  if(e.Type=="TEXT"){bool just=e.Get(72,"0").Trim()!="0"||e.Get(73,"0").Trim()!="0";if(just&&e.P.Any(p=>p.Code==11))return e.Num(11);return e.Num(10)+w/2;}
  int a;int.TryParse(e.Get(71,"1").Trim(),out a);int col=(Math.Max(1,a)-1)%3;return col==1?e.Num(10):col==2?e.Num(10)-w/2:e.Num(10)+w/2;}
 internal static double Y(Entity e){if(e.Type=="TEXT"){bool just=e.Get(72,"0").Trim()!="0"||e.Get(73,"0").Trim()!="0";if(just&&e.P.Any(p=>p.Code==21))return e.Num(21);return e.Num(20)+e.Num(40)/2;}return e.Num(20);}
 public static bool IsSchedule(Dxf d){return d.ModelEntities().Any(e=>(e.Type=="TEXT"||e.Type=="MTEXT")&&Plain(e).ToUpperInvariant().Contains("FOOTING SCHEDULE"));}
 public static List<FootingRow> Read(string raw,out string material){var d=Dxf.Parse(raw);var texts=d.ModelEntities().Where(e=>(e.Type=="TEXT"||e.Type=="MTEXT")&&Plain(e)!="").ToList();
  var title=texts.FirstOrDefault(e=>Plain(e).ToUpperInvariant().Contains("FOOTING SCHEDULE"));if(title==null)throw new Exception("No FOOTING SCHEDULE title found. Load the footing schedule DXF from RCDC.");
  var mm=Regex.Match(Plain(title),@"\(([^)]*)\)");material=mm.Success?mm.Groups[1].Value.Trim():"";
  Func<string,List<Entity>> head=s=>texts.Where(e=>Plain(e).ToUpperInvariant()==s).ToList();
  var numbers=head("NUMBERS").OrderBy(X).ToList();var steps=head("STEP");if(numbers.Count==0||steps.Count==0||head("L").Count==0||head("B").Count==0)throw new Exception("The footing schedule header (FOOTING NUMBERS, STEP, L, B) was not found.");
  var cols=new List<KeyValuePair<string,double>>();Action<string,Entity> col=(k,e)=>{if(e!=null)cols.Add(new KeyValuePair<string,double>(k,X(e)));};
  col("Mark",numbers[0]);col("Columns",head("COLUMN").OrderBy(X).FirstOrDefault()??(numbers.Count>1?numbers[1]:null));col("Type",head("TYPE").FirstOrDefault());col("Step",steps[0]);
  foreach(var k in new[]{"L","B","D1","D2","SFR","REMARKS"})col(k,head(k).FirstOrDefault());
  /* ALONG B / ALONG L belong to the nearest of BOTTOM, TOP and STIRRUPS above them */
  var groups=head("BOTTOM").Select(e=>new KeyValuePair<string,double>("Bot",X(e))).Concat(head("TOP").Select(e=>new KeyValuePair<string,double>("Top",X(e)))).Concat(head("STIRRUPS").Select(e=>new KeyValuePair<string,double>("Stir",X(e)))).ToList();
  foreach(var a in texts.Where(e=>Regex.IsMatch(Plain(e).ToUpperInvariant(),@"^ALONG [BL]$"))){if(groups.Count==0)break;double x=X(a);var g=groups.OrderBy(v=>Math.Abs(v.Value-x)).First();cols.Add(new KeyValuePair<string,double>(g.Key+Plain(a).ToUpperInvariant().Substring(6),x));}
  var headers=texts.Where(e=>e!=title&&(Y(e)>=Y(steps[0])-1||e.Get(8)=="Schedule Header")).ToList();double headBottom=headers.Min(e=>Y(e)-e.Num(40));
  var data=texts.Where(e=>e!=title&&Y(e)<headBottom).OrderByDescending(Y).ToList();var rows=new List<FootingRow>();
  double tol=data.Count==0?1:data.Average(e=>Math.Max(e.Num(40),0.01))*0.6;
  for(int i=0;i<data.Count;){double y=Y(data[i]);var line=new List<Entity>();while(i<data.Count&&Math.Abs(Y(data[i])-y)<=tol)line.Add(data[i++]);
   var cells=new Dictionary<string,string>();foreach(var e in line.OrderBy(X)){double x=X(e);var k=cols.OrderBy(c=>Math.Abs(c.Value-x)).First().Key;string v;cells[k]=cells.TryGetValue(k,out v)?v+" "+Plain(e):Plain(e);}
   Func<string,string> c0=k=>{string v;return cells.TryGetValue(k,out v)?v.Trim():"";};if(c0("Mark")==""||!Regex.IsMatch(c0("L")+c0("B"),@"\d"))continue;
   rows.Add(new FootingRow{Mark=c0("Mark"),Columns=Regex.Replace(c0("Columns"),@"\s+",""),Type=c0("Type"),Step=c0("Step"),L=c0("L"),B=c0("B"),D1=c0("D1"),D2=c0("D2"),BotB=c0("BotB"),BotL=c0("BotL"),TopB=c0("TopB"),TopL=c0("TopL"),StirB=c0("StirB"),StirL=c0("StirL"),Sfr=c0("SFR"),Remarks=c0("REMARKS")});}
  if(rows.Count==0)throw new Exception("No footing rows found under the schedule header.");var dup=rows.GroupBy(r=>r.Mark,StringComparer.OrdinalIgnoreCase).FirstOrDefault(g=>g.Count()>1);if(dup!=null)throw new Exception("Duplicate footing mark: "+dup.Key);return rows;}}
static class FootingFormatter {
 /* v16.10.24 (owner, 15 December 2026: "YUNG MGA BEAM, SLAB, COLUMN, FOOTING MARK ILAGAY SA A 2.00B"): every schedule mark is text style A 2.00B, 2.0 high, plain text */
 internal const string MarkStyle="A 2.00B";
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 public static readonly string[] Headers={"Footing mark","Footing type","Step","B (mm)","L (mm)","D1 (mm)","D2 (mm)","Bottom parallel to B","Bottom parallel to L","Top parallel to B","Top parallel to L","SFR"};
 static bool Empty(string s){s=(s??"").Trim();return s==""||s=="-"||s=="--";}
 static string Dash(string s){return Empty(s)?"--":s.Trim();}
 /* RCDC footing types in the words of the owner's template */
 public static string TypeText(string t){var u=(t??"").Trim().ToUpperInvariant();if(u==""||u=="-")return "--";if(u.Contains("COMBINED"))return "COMBINED RECTANGULAR";if(u.Contains("STRAP"))return "STRAP";if(u.Contains("ECCENTRIC"))return "ISOLATED ECCENTRIC";
  if(u.Contains("SLOP"))return "ISOLATED SLOPED";if(u.Contains("STEP"))return "ISOLATED STEPPED";if(u=="PAD"||u.Contains("ISOLATED")||u.Contains("RECTANGULAR")||u.Contains("SQUARE"))return "ISOLATED CONCENTRIC";return u;}
 static double Num(string s){var m=Regex.Match(s??"",@"\d+(?:\.\d+)?");double v;return m.Success&&double.TryParse(m.Value,NumberStyles.Float,Ci,out v)?v:double.NaN;}
 /* "#20@300 C/C" (or "Ø20 @ 300") -> diameter, spacing */
 public static bool Bar(string s,out double dia,out double spacing){dia=spacing=double.NaN;var m=Regex.Match(s??"",@"(?:#|%%[cC]|Ø|ø|T|D|Y)?\s*(\d+(?:\.\d+)?)\s*(?:mm)?\s*@\s*(\d+(?:\.\d+)?)");if(!m.Success)return false;dia=double.Parse(m.Groups[1].Value,Ci);spacing=double.Parse(m.Groups[2].Value,Ci);return dia>0&&spacing>0;}
 /* the owner's template writes a mat as "11 - %%C20mm C/C": the number of bars and the size. Bars parallel to B are spread over L (and the other way),
    at the RCDC spacing or closer: n = ceil((width - 2 cover) / s) + 1 */
 public static string BarText(string s,double across,double cover,bool count){if(Empty(s))return "--";double dia,sp;if(!Bar(s,out dia,out sp))return s.Trim();
  string d=dia.ToString("0.##",Ci);if(!count||double.IsNaN(across)||across<=2*cover)return "%%C"+d+"mm @ "+sp.ToString("0.##",Ci)+"mm C/C";
  int n=(int)Math.Ceiling((across-2*cover)/sp-1e-9)+1;return n+" - %%C"+d+"mm C/C";}
 /* v16.10.26 (owner, 16 December 2026: square footings with different bars along B and L - "magkaiba ang dimension ng column nila", "lagyan mo lang
    ng note"): the bars stay as RCDC gives them (a rectangular column on a square footing may need different mats); such footings are only named in a note. */
 internal static bool Square(FootingRow r){double l=Num(r.L),b=Num(r.B);return !double.IsNaN(l)&&!double.IsNaN(b)&&l>0&&Math.Abs(l-b)<0.5;}
 static bool Same(string a,string c){return Regex.Replace(a??"",@"\s+","").Equals(Regex.Replace(c??"",@"\s+",""),StringComparison.OrdinalIgnoreCase)||Empty(a)&&Empty(c);}
 internal static bool SquareDiffers(FootingRow r){return Square(r)&&(!Same(r.BotB,r.BotL)||!Same(r.TopB,r.TopL));}
 public static string[] Cells(FootingRow r,double cover,bool count){double l=Num(r.L),b=Num(r.B);
  return new[]{"",TypeText(r.Type),Dash(r.Step),Dash(r.B),Dash(r.L),Dash(r.D1),Dash(r.D2),BarText(r.BotB,l,cover,count),BarText(r.BotL,b,cover,count),BarText(r.TopB,l,cover,count),BarText(r.TopL,b,cover,count),Dash(r.Sfr)};}
 public static List<FootingGroup> Group(IEnumerable<FootingRow> rows,string prefix,bool merge,double cover,bool count){prefix=(prefix??"").Trim().ToUpperInvariant();if(!Regex.IsMatch(prefix,@"^[A-Z][A-Z0-9-]{0,7}$"))throw new Exception("Enter the footing mark prefix, e.g. F.");
  var groups=new List<FootingGroup>();var lookup=new Dictionary<string,FootingGroup>();foreach(var r in rows){var cells=Cells(r,cover,count);string key=string.Join("|",cells.Skip(1));FootingGroup g;
   if(!merge||!lookup.TryGetValue(key,out g)){g=new FootingGroup{Cells=cells};groups.Add(g);lookup[key]=g;}g.Source.Add(r);}
  for(int n=0;n<groups.Count;n++){groups[n].Mark=prefix+"-"+(n+1).ToString("000",System.Globalization.CultureInfo.InvariantCulture);groups[n].Cells[0]=groups[n].Mark;}return groups;}
 static Dxf Template(){using(var stream=typeof(FootingFormatter).Assembly.GetManifestResourceStream("FoundationTemplate.dxf")){if(stream==null)throw new Exception("Foundation template resource missing.");using(var reader=new StreamReader(stream,Encoding.UTF8,true)){var d=Dxf.Parse(reader.ReadToEnd());TemplateLayers.NoAnnotative(d);return d;}}}
 /* vertical rules of the template table, left to right */
 static List<double> Rules(List<Entity> ents,double top,double bottom){var xs=new List<double>();foreach(var e in ents){double x1,y1,x2,y2;if(!Segment(e,out x1,out y1,out x2,out y2))continue;if(Math.Abs(x1-x2)<0.01&&Math.Abs(y1-y2)>1&&Math.Max(y1,y2)>bottom&&Math.Min(y1,y2)<top)xs.Add(x1);}
  var r=new List<double>();foreach(var x in xs.OrderBy(v=>v))if(r.Count==0||x-r[r.Count-1]>0.5)r.Add(x);return r;}
 static bool Segment(Entity e,out double x1,out double y1,out double x2,out double y2){x1=y1=x2=y2=0;if(e.Type=="LINE"){x1=e.Num(10);y1=e.Num(20);x2=e.Num(11);y2=e.Num(21);return true;}
  if(e.Type=="LWPOLYLINE"){var xs=e.P.Where(p=>p.Code==10).ToList();var ys=e.P.Where(p=>p.Code==20).ToList();if(xs.Count!=2||ys.Count!=2)return false;x1=double.Parse(xs[0].Value,Ci);y1=double.Parse(ys[0].Value,Ci);x2=double.Parse(xs[1].Value,Ci);y2=double.Parse(ys[1].Value,Ci);return true;}return false;}
 public static FootingFormatResult Build(string raw,string prefix,bool merge,double cover,bool count){string material;var source=FootingScheduleReader.Read(raw,out material);var groups=Group(source,prefix,merge,cover,count);
  var drawing=Template();var original=drawing.ModelEntities();var title=original.FirstOrDefault(e=>e.Type=="MTEXT"&&SlabFormatter.Plain(e).ToUpperInvariant().Contains("SCHEDULE OF FOUNDATION"));if(title==null)throw new Exception("Template SCHEDULE OF FOUNDATION title not found.");
  var sfr=original.FirstOrDefault(e=>e.Type=="MTEXT"&&SlabFormatter.Plain(e)=="SFR");var markHead=original.FirstOrDefault(e=>e.Type=="MTEXT"&&SlabFormatter.Plain(e).Replace("\\P"," ").ToUpperInvariant().StartsWith("FOOTING")&&SlabFormatter.Plain(e).ToUpperInvariant().Contains("MARK"));
  if(sfr==null||markHead==null)throw new Exception("Template header (FOOTING MARK, SFR) not found.");
  /* the data rows start under the lowest header caption: its rule */double headLow=original.Where(e=>e.Type=="MTEXT"&&e.Num(20)>markHead.Num(20)-5&&e.Num(20)<=markHead.Num(20)+8&&e!=title).Min(e=>e.Num(20));
  var horizontals=new List<double>();foreach(var e in original){double x1,y1,x2,y2;if(Segment(e,out x1,out y1,out x2,out y2)&&Math.Abs(y1-y2)<0.01&&Math.Abs(x1-x2)>1)horizontals.Add(y1);}
  double top=horizontals.Max(),dataTop=horizontals.Where(y=>y<headLow).Max();var xs=Rules(original,top,dataTop);if(xs.Count<13)throw new Exception("Template columns not found ("+xs.Count+" rules).");
  double left=xs[0],right=xs[xs.Count-1];double rowH=7;{var below=horizontals.Where(y=>y<dataTop-0.5).ToList();if(below.Count>0)rowH=Math.Round(dataTop-below.Max(),3);}
  var markProto=original.Where(e=>e.Type=="MTEXT"&&e.Num(20)<dataTop&&Math.Abs(e.Num(10)-markHead.Num(10))<1).OrderByDescending(e=>e.Num(20)).FirstOrDefault();
  var bodyProto=original.Where(e=>e.Type=="MTEXT"&&e.Num(20)<dataTop&&Math.Abs(e.Num(10)-markHead.Num(10))>=1).OrderByDescending(e=>e.Num(20)).FirstOrDefault();
  var lineProto=original.FirstOrDefault(e=>e.Type=="LINE");if(markProto==null||bodyProto==null||lineProto==null)throw new Exception("Template sample row not found.");
  string markFont=Regex.Match(markProto.Get(1),@"^\{(\\f[^;]*;)").Groups[1].Value;
  var output=new List<Entity>();long next=1;foreach(var e in drawing.Records){long h;if(long.TryParse(e.Get(5),NumberStyles.HexNumber,Ci,out h))next=Math.Max(next,h+1);}
  Action<Entity> add=e=>{e.P.RemoveAll(p=>p.Code==5||p.Code==102||p.Code==330);e.Set(5,(next++).ToString("X"));output.Add(e);};
  Action<double,double,double,double> line=(a,b,c,d)=>{var e=lineProto.Copy(true);e.Set(10,a);e.Set(20,b);e.Set(11,c);e.Set(21,d);add(e);};
  Action<Entity,string,double,double,double,int> text=(proto,value,x,y,w,attach)=>{var e=proto.Copy(true);e.P.RemoveAll(p=>p.Code==1||p.Code==3);e.Set(1,value);e.Set(10,x);e.Set(20,y);e.Set(41,w);e.Set(71,attach.ToString(Ci));e.Set(72,"5");add(e);};
  /* the header and the title as drawn in the template; its sample rows are left out */
  foreach(var e in original){if(e.Type=="MTEXT"){if(e.Num(20)>dataTop)add(e.Copy(false));continue;}
   double x1,y1,x2,y2;if(!Segment(e,out x1,out y1,out x2,out y2))continue;if(Math.Abs(y1-y2)<0.01){if(y1>=dataTop-0.01)add(e.Copy(false));continue;}}
  double bottom=dataTop;var res=new FootingFormatResult{Drawing=drawing,Groups=groups,SourceCount=source.Count,Material=material};
  /* original RCDC marks and the columns, outside the table on the right (as the slab formatter) */
  text(bodyProto,"{"+markFont+"RCDC FOOTING / COLUMNS}",right+4,(top+dataTop)/2,90,4);
  foreach(var g in groups){string refText=g.Originals+": "+g.Columns;var rm=g.Source.Select(s=>s.Remarks).Where(s=>!Empty(s)).Distinct().ToList();if(rm.Count>0)refText+=" ("+string.Join("; ",rm)+")";
   int lines=Math.Max(1,(int)Math.Ceiling(refText.Length/48.0));double h=Math.Max(rowH,lines*2.8+1.5);double cy=bottom-h/2;
   for(int c=0;c<12;c++){double cx=(xs[c]+xs[c+1])/2,w=xs[c+1]-xs[c]-1.5;if(c==0){text(markProto,g.Cells[0],cx,cy,w,5);var m=output[output.Count-1];m.Set(7,MarkStyle);m.Set(40,2.0);}else text(bodyProto,g.Cells[c],cx,cy,w,5);}
   text(bodyProto,refText,right+4,cy,90,4);bottom-=h;line(left,bottom,right,bottom);}
  /* vertical rules down to the last row: each keeps its own top */
  foreach(var e in original){double x1,y1,x2,y2;if(!Segment(e,out x1,out y1,out x2,out y2)||Math.Abs(x1-x2)>0.01||Math.Abs(y1-y2)<1)continue;double tp=Math.Max(y1,y2);if(tp<dataTop)continue;line(x1,tp,x1,bottom);}
  if(!string.IsNullOrEmpty(material))text(bodyProto,"MATERIALS: "+material.ToUpperInvariant(),left,bottom-4,right-left,1);
  {var sq=source.Where(SquareDiffers).Select(r=>r.Mark).ToList();if(sq.Count>0)res.Notes.Add("Square footings with different bars along B and L, kept as RCDC gives them (check the column size): "+string.Join(", ",sq)+".");}
  if(source.Any(r=>!Empty(r.StirB)||!Empty(r.StirL)))res.Notes.Add("RCDC gives stirrups for "+string.Join(", ",source.Where(r=>!Empty(r.StirB)||!Empty(r.StirL)).Select(r=>r.Mark))+"; the template has no stirrup column.");
  int start=drawing.Records.FindIndex(e=>e.Type=="SECTION"&&e.Get(2)=="ENTITIES"),end=start+1;while(drawing.Records[end].Type!="ENDSEC")end++;drawing.Records.RemoveRange(start+1,end-start-1);drawing.Records.InsertRange(start+1,output);
  foreach(var e in drawing.Records)for(int n=0;n<e.P.Count-1;n++)if(e.P[n].Code==9&&e.P[n].Value=="$HANDSEED")e.P[n+1].Value=next.ToString("X");return res;}
 /* the rows of a written schedule: the cells of each row in the order of the template columns */
 public static List<string[]> ReadRevised(Dxf d){var ents=d.ModelEntities();var texts=ents.Where(e=>e.Type=="MTEXT").ToList();var horizontals=new List<double>();foreach(var e in ents){double x1,y1,x2,y2;if(Segment(e,out x1,out y1,out x2,out y2)&&Math.Abs(y1-y2)<0.01&&Math.Abs(x1-x2)>1)horizontals.Add(y1);}
  var markHead=texts.First(e=>SlabFormatter.Plain(e).ToUpperInvariant().StartsWith("FOOTING")&&SlabFormatter.Plain(e).ToUpperInvariant().Contains("MARK"));double headLow=texts.Where(e=>e.Num(20)>markHead.Num(20)-5&&e.Num(20)<=markHead.Num(20)+8&&!SlabFormatter.Plain(e).ToUpperInvariant().Contains("SCHEDULE OF")).Min(e=>e.Num(20));
  double top=horizontals.Max(),dataTop=horizontals.Where(y=>y<headLow).Max();var xs=Rules(ents,top,dataTop);var rows=new List<string[]>();
  foreach(var m in texts.Where(e=>e.Num(20)<dataTop&&e.Num(10)>xs[0]&&e.Num(10)<xs[1]).OrderByDescending(e=>e.Num(20))){var cells=new string[12];for(int c=0;c<12;c++){var hit=texts.Where(e=>Math.Abs(e.Num(20)-m.Num(20))<0.01&&e.Num(10)>xs[c]&&e.Num(10)<xs[c+1]).ToList();if(hit.Count!=1)throw new Exception("Missing / ambiguous cell in the written schedule.");cells[c]=SlabFormatter.Plain(hit[0]);}rows.Add(cells);}return rows;}
 /* the rows of a schedule read for the estimate (the owner may have edited it in AutoCAD): a missing cell is blank; the row centre,
    its height between the rules and the right edge of the table, for the reference text beside it */
 internal sealed class RevisedRow {public string[] Cells;public double Y,Height,Right;}
 internal static List<RevisedRow> ReadRevisedCells(Dxf d){var ents=d.ModelEntities();var texts=ents.Where(e=>e.Type=="MTEXT").ToList();var horizontals=new List<double>();foreach(var e in ents){double x1,y1,x2,y2;if(Segment(e,out x1,out y1,out x2,out y2)&&Math.Abs(y1-y2)<0.01&&Math.Abs(x1-x2)>1)horizontals.Add(y1);}
  var markHead=texts.FirstOrDefault(e=>SlabFormatter.Plain(e).ToUpperInvariant().StartsWith("FOOTING")&&SlabFormatter.Plain(e).ToUpperInvariant().Contains("MARK"));if(markHead==null||horizontals.Count<2)throw new Exception("The SCHEDULE OF FOUNDATION header (FOOTING MARK) was not found.");
  double headLow=texts.Where(e=>e.Num(20)>markHead.Num(20)-5&&e.Num(20)<=markHead.Num(20)+8&&!SlabFormatter.Plain(e).ToUpperInvariant().Contains("SCHEDULE OF")).Min(e=>e.Num(20));
  var under=horizontals.Where(y=>y<headLow).ToList();if(under.Count==0)throw new Exception("The SCHEDULE OF FOUNDATION rows were not found.");double top=horizontals.Max(),dataTop=under.Max();var xs=Rules(ents,top,dataTop);if(xs.Count<13)throw new Exception("The SCHEDULE OF FOUNDATION columns were not found ("+xs.Count+" rules).");
  var rules=horizontals.Distinct().OrderByDescending(y=>y).ToList();var rows=new List<RevisedRow>();
  foreach(var m in texts.Where(e=>e.Num(20)<dataTop&&e.Num(10)>xs[0]&&e.Num(10)<xs[1]&&SlabFormatter.Plain(e)!="").OrderByDescending(e=>e.Num(20))){double y=m.Num(20);double above=rules.Where(v=>v>y).DefaultIfEmpty(dataTop).Min(),below=rules.Where(v=>v<y).DefaultIfEmpty(y-(above-y)).Max();
   var cells=new string[12];for(int c=0;c<12;c++){var hit=texts.Where(e=>e.Num(20)<above&&e.Num(20)>below&&e.Num(10)>xs[c]&&e.Num(10)<xs[c+1]).Select(SlabFormatter.Plain).ToList();cells[c]=string.Join(" ",hit).Trim();}
   rows.Add(new RevisedRow{Cells=cells,Y=(above+below)/2,Height=above-below,Right=xs[xs.Count-1]});}
  return rows;}
 public static void Export(FootingFormatResult result,string path){string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{result.Drawing.Write(temp);var rows=ReadRevised(Dxf.Read(temp));if(rows.Count!=result.Groups.Count)throw new Exception("Export verification failed.");
   for(int n=0;n<rows.Count;n++)for(int c=0;c<12;c++)if(rows[n][c]!=SlabFormatter.Plain(new Entity{P={new Pair(1,c==0?result.Groups[n].Mark:result.Groups[n].Cells[c])}}))throw new Exception("Footing schedule changed during export ("+result.Groups[n].Mark+").");File.Copy(temp,path,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
}
}
