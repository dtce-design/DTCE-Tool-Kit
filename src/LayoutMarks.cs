using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* v16.9.0 (owner, 13 December 2026: "PWEDE MO DIN BANG IFORMATE YUNG LAYOUT PALITAN YUNG BEAM NO. SA LAYOUT NG REVISED BEAM MARK";
   "ISAMA NA LANG SIYA SA IISANG DXF FILE"; "GAWIN MO DING FEATURE SA FORMATTER YAN ... DALAWA ANG IUPLOAD SCHEDULE AT LAYOUT"):
   the RCDC framing layout gets the revised beam marks in place of the RCDC beam numbers, and the revised schedule is added to the
   same drawing, scaled to the layout text and placed at its right. The layout keeps every other entity, block and table as it was;
   the schedule entities get new handles and their layers / text styles are added to the layout tables. */
sealed class LayoutMarkResult {public Dxf Drawing;public int Replaced;public List<string> Unmatched=new List<string>();public double Scale;public string LayoutBlock;public List<string> Skipped=new List<string>();public List<string> InBlock=new List<string>();}
static class LayoutMarks {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v){return v.ToString("R",Ci);}
 static double D(string s){double v;return double.TryParse((s??"").Trim(),NumberStyles.Float,Ci,out v)?v:double.NaN;}
 /* beam number -> revised mark, from the schedule rows (RCDC numbers "B1", "B3" ...) */
 internal static Dictionary<string,string> Map(IEnumerable<BeamRow> rows){var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var r in rows)foreach(var n in r.Numbers){string k=Key(n);if(k!=""&&!map.ContainsKey(k))map[k]=r.Mark;}return map;}
 static string Key(string s){return Regex.Replace(s??"",@"\s+","").Trim().ToUpperInvariant();}
 static string TextOf(Entity e){if(e.Type=="TEXT")return e.Get(1);var b=new System.Text.StringBuilder();foreach(var p in e.P)if(p.Code==3)b.Append(p.Value);b.Append(e.Get(1));
  var t=Regex.Replace(b.ToString(),@"\\[A-Za-z][^;\\{}]*;","");return t.Replace("{","").Replace("}","");}
 static bool IsLabel(Entity e){return e.Type=="TEXT"||e.Type=="MTEXT";}
 /* a layout from RCDC (layer "Beam Nos") or any drawing whose text equals a beam number of the schedule */
 internal static bool LooksLikeLayout(Dxf d,Dictionary<string,string> map){return d.ModelEntities().Any(e=>IsLabel(e)&&map.ContainsKey(Key(TextOf(e))));}
 static int Hex(string s){int v;return int.TryParse((s??"").Trim(),NumberStyles.HexNumber,Ci,out v)?v:0;}
 internal static LayoutMarkResult Build(Dxf layout,Dxf schedule,Dictionary<string,string> map){return Build(layout,schedule,map,"BEAM",null);}
 /* layerHint: the layer word of the labels (BEAM for RCDC beam numbers, LEVEL for the RCDC column plans TxtLevel-* / TxtFlangeLevel-*);
    marks: the new marks of the schedule (their text height sets the scale), else the beam mark form 2B-001 */
 internal static LayoutMarkResult Build(Dxf layout,Dxf schedule,Dictionary<string,string> map,string layerHint,ICollection<string> marks){
  var res=new LayoutMarkResult{Drawing=layout};var model=layout.ModelEntities();
  /* 1. the beam labels: only texts equal to a schedule beam number; when some sit on a beam layer, only that layer */
  var labels=model.Where(e=>IsLabel(e)&&Regex.IsMatch(Key(TextOf(e)),@"^[A-Z]{0,4}\d+[A-Z]?$")).ToList();
  var beamLayer=labels.Where(e=>!string.IsNullOrEmpty(layerHint)&&e.Get(8).IndexOf(layerHint,StringComparison.OrdinalIgnoreCase)>=0).ToList();if(beamLayer.Count>0)labels=beamLayer;
  var heights=new List<double>();
  foreach(var e in labels){string key=Key(TextOf(e));string mark;if(map.TryGetValue(key,out mark)){if(e.Type=="TEXT")e.Set(1,mark);else{e.P.RemoveAll(p=>p.Code==3);e.Set(1,mark);}res.Replaced++;double h=e.Num(40);if(h>0)heights.Add(h);}
   else if(beamLayer.Count>0&&!res.Unmatched.Contains(key))res.Unmatched.Add(key);}
  res.Unmatched.Sort((a,b)=>{var x=Regex.Match(a,@"\d+");var y=Regex.Match(b,@"\d+");int c=x.Success&&y.Success?int.Parse(x.Value).CompareTo(int.Parse(y.Value)):0;return c!=0?c:string.CompareOrdinal(a,b);});
  /* 2. the schedule entities and the scale: the layout label height over the schedule mark height (schedule text 2.0 -> 200 mm labels = x100) */
  /* v16.9.6: a formatter schedule goes on the template layers (TemplateLayers), its hidden data stays out of the layout */
  Func<Entity,string> layerOf=schedule.TemplateLayer??(e=>e.Get(8,"0"));if(schedule.TemplateLayer!=null)TemplateLayers.Prepare(schedule);
  var sched=schedule.ModelEntities().Where(e=>e.Get(8)!=TemplateLayers.Data).Where(e=>e.Type=="LINE"||e.Type=="LWPOLYLINE"||e.Type=="MTEXT"||e.Type=="TEXT"||e.Type=="HATCH"||e.Type=="CIRCLE"||e.Type=="ARC"||e.Type=="POINT").ToList();
  foreach(var e in schedule.ModelEntities())if(e.Get(8)!=TemplateLayers.Data&&!sched.Contains(e)&&!res.Skipped.Contains(e.Type))res.Skipped.Add(e.Type);
  var markSet=marks==null?null:new HashSet<string>(marks.Select(Key),StringComparer.OrdinalIgnoreCase);
  var markText=sched.Where(e=>IsLabel(e)&&(markSet!=null?markSet.Contains(Key(TextOf(e))):Regex.IsMatch(TextOf(e).Trim(),@"^\d*[A-Z]+-\d{3,}$"))).Select(e=>e.Num(40)).Where(h=>h>0).ToList();
  double k=100;if(heights.Count>0&&markText.Count>0){heights.Sort();double ratio=heights[heights.Count/2]/markText.Average();if(ratio>0)k=ratio>=2?Math.Round(ratio):Math.Round(ratio,3);}
  res.Scale=k;
  double sx0=double.MaxValue,sy1=double.MinValue;foreach(var e in sched)foreach(var p in Points(e)){sx0=Math.Min(sx0,p[0]);sy1=Math.Max(sy1,p[1]);}
  if(sx0==double.MaxValue){sx0=0;sy1=0;}
  double lx0,ly0,lx1,ly1;Extents(layout,model,out lx0,out ly0,out lx1,out ly1);
  /* v16.10.14 (owner, 14 December 2026: "yung layout ang irescale mo, kasi tama na yung size ng table noon"): the schedule stays at its
     template size (as the schedule alone); the layout is scaled by 1/k instead - its model space goes into one block (DTCE_LAYOUT,
     inserted at 1/k), so every entity, dimension value and block of the layout stays as it was (EXPLODE gives the lines back). */
  double s=1/k;double lw=(lx1-lx0)*s;double gap=Math.Max(lw*0.05,20);double px=sx0-gap,py=sy1;
  /* v16.10.25 (owner, 16 December 2026: "yung layout sa beam formatter huwag mo iblock"): the layout entities are scaled where they are,
     not put in a block - lines, polylines, texts, circles, hatches, dimensions (and their *D blocks), inserts; only entity types the app
     cannot scale go into the DTCE_LAYOUT block (named in the message). */
  var rest=ScaleInPlace(layout,model,lx1,ly1,px,py,s);
  foreach(var e in rest)if(!res.InBlock.Contains(e.Type))res.InBlock.Add(e.Type);
  string blockName=rest.Count>0?LayoutBlock(layout,rest,lx1,ly1,px,py,s):null;
  double nlx0=px-lw,nly0=py-(ly1-ly0)*s;
  Func<double,double> X=x=>x;Func<double,double> Y=y=>y;k=1;
  /* 3. tables: layers, text styles (and their line types) the schedule uses */
  bool old=string.CompareOrdinal(Header(layout,"$ACADVER")??"AC1015","AC1018")<0;
  int seed=layout.Records.SelectMany(e=>e.P).Where(p=>p.Code==5||p.Code==105).Select(p=>Hex(p.Value)).DefaultIfEmpty(0).Max()+1;
  Func<string> handle=()=>(seed++).ToString("X");
  string modelOwner=Owner(layout,layout.ModelEntities());
  var layerNames=new HashSet<string>(sched.Select(layerOf),StringComparer.OrdinalIgnoreCase);
  var styleNames=new HashSet<string>(sched.Where(IsLabel).Select(e=>e.Get(7,"Standard")),StringComparer.OrdinalIgnoreCase);
  var ltypes=new HashSet<string>(TableNames(layout,"LTYPE"),StringComparer.OrdinalIgnoreCase);
  CopyTable(layout,schedule,"STYLE",styleNames,handle,old,ltypes);
  CopyTable(layout,schedule,"LAYER",layerNames,handle,old,ltypes);
  var styles=new HashSet<string>(TableNames(layout,"STYLE"),StringComparer.OrdinalIgnoreCase);
  /* 4. the entities, moved and scaled */
  var added=new List<Entity>();
  foreach(var e in sched){if(e.Type=="HATCH"&&e.P.Any(p=>p.Code==72&&(p.Value.Trim()=="2"||p.Value.Trim()=="3"||p.Value.Trim()=="4"))){if(!res.Skipped.Contains("HATCH (curved)"))res.Skipped.Add("HATCH (curved)");continue;}
   var c=Clean(e,old);c.Set(8,layerOf(e));bool firstPoint=e.Type=="HATCH";
   for(int i=0;i<c.P.Count;i++){var p=c.P[i];int code=p.Code;double v=D(p.Value);if(double.IsNaN(v))continue;
    if(code==10||code==20){if(firstPoint){if(code==20)firstPoint=false;continue;}p.Value=F(code==10?X(v):Y(v));}
    else if((code==11||code==21)&&e.Type!="MTEXT")p.Value=F(code==11?X(v):Y(v));
    else if(code==40&&e.Type!="HATCH"||code==41&&(e.Type=="MTEXT"||e.Type=="HATCH")||code==42&&e.Type=="MTEXT"||code==43&&e.Type!="HATCH"||code==46&&e.Type=="MTEXT")p.Value=F(v*k);
    else if((code==40||code==41)&&e.Type=="LWPOLYLINE")p.Value=F(v*k);}
   if(IsLabel(c)&&!styles.Contains(c.Get(7,"Standard")))c.Set(7,"Standard");
   if(c.P.Any(p=>p.Code==6)&&!ltypes.Contains(c.Get(6)))c.P.RemoveAll(p=>p.Code==6);
   c.P.Insert(1,new Pair(5,handle()));if(modelOwner!=null)c.P.Insert(2,new Pair(330,modelOwner));added.Add(c);}
  int end=EntitiesEnd(layout);if(end<0)throw new Exception("The layout DXF has no ENTITIES section.");layout.Records.InsertRange(end,added);
  SetHeader(layout,"$HANDSEED",5,seed.ToString("X"));
  double nx1=Math.Max(px,X(sched.SelectMany(Points).Select(p=>p[0]).DefaultIfEmpty(sx0).Max())),ny0=Math.Min(nly0,Y(sched.SelectMany(Points).Select(p=>p[1]).DefaultIfEmpty(sy1).Min()));
  SetPoint(layout,"$EXTMIN",nlx0,ny0);SetPoint(layout,"$EXTMAX",nx1,Math.Max(py,sy1));
  res.LayoutBlock=blockName;
  return res;}
 internal static string BlockNote(LayoutMarkResult r){return r.InBlock.Count==0?"":" Kept in one block (EXPLODE to edit): "+string.Join(", ",r.InBlock)+".";}
 static readonly HashSet<string> Scalable=new HashSet<string>{"LINE","LWPOLYLINE","POLYLINE","VERTEX","SEQEND","TEXT","MTEXT","CIRCLE","ARC","POINT","SOLID","TRACE","3DFACE","ELLIPSE","INSERT","ATTRIB","HATCH","DIMENSION"};
 /* scales the layout model space by s about (bx, by), moved to (px, py); returns the entities it could not scale */
 static List<Entity> ScaleInPlace(Dxf d,List<Entity> model,double bx,double by,double px,double py,double s){
  bool old=string.CompareOrdinal(Header(d,"$ACADVER")??"AC1015","AC1012")<0;
  Func<double,double> X=x=>px+(x-bx)*s,Y=y=>py+(y-by)*s;
  var rest=new List<Entity>();var dimBlocks=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var dimScale=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
  {int ts,te;if(Table(d,"DIMSTYLE",out ts,out te))for(int i=ts+1;i<te;i++){var r=d.Records[i];if(r.Type!="DIMSTYLE")continue;double v=D(r.Get(40));dimScale[r.Get(2)]=double.IsNaN(v)||v==0?1:v;}}
  /* a POLYLINE that cannot be scaled takes its vertices with it: here every POLYLINE / VERTEX can */
  foreach(var e in model){
   if(!Scalable.Contains(e.Type)||e.Type=="HATCH"&&!HatchOk(e)){rest.Add(e);continue;}
   if(e.Type=="DIMENSION"){string b=e.Get(2);if(b!="")dimBlocks.Add(b);}
   Transform(e,X,Y,s,old,true);
   if(e.Type=="DIMENSION")DimOverride(e,s,dimScale);}
  /* the dimension blocks hold their lines / texts / arrows in world coordinates (inserted at 0,0): scaled the same way */
  bool inBlock=false,take=false;
  foreach(var r in d.Records){if(r.Type=="BLOCK"){inBlock=true;take=dimBlocks.Contains(r.Get(2));continue;}if(r.Type=="ENDBLK"){inBlock=false;take=false;continue;}
   if(inBlock&&take&&Scalable.Contains(r.Type))Transform(r,X,Y,s,old,false);}
  return rest;}
 /* a hatch whose boundary is lines / polylines / arcs (ellipse and spline edges stay in the block) */
 static bool HatchOk(Entity e){bool poly=false;foreach(var p in e.P){if(p.Code==92){int f;int.TryParse(p.Value.Trim(),out f);poly=(f&2)!=0;}else if(p.Code==72&&!poly){string v=p.Value.Trim();if(v=="3"||v=="4")return false;}else if(p.Code==75)break;}return true;}
 static void Transform(Entity e,Func<double,double> X,Func<double,double> Y,double s,bool old,bool ltScale){
  string t=e.Type;bool poly=false;int edge=0;bool boundary=true;bool firstPoint=t=="HATCH"||t=="POLYLINE";
  for(int i=0;i<e.P.Count;i++){var p=e.P[i];int c=p.Code;
   if(t=="HATCH"){if(c==92){int f;int.TryParse(p.Value.Trim(),out f);poly=(f&2)!=0;edge=poly?0:edge;continue;}if(c==72&&!poly&&boundary){int.TryParse(p.Value.Trim(),out edge);continue;}if(c==75){boundary=false;edge=0;continue;}}
   if(t=="MTEXT"&&(c==1||c==3)){p.Value=Regex.Replace(p.Value,@"\\H(\d+(?:\.\d+)?);",m=>"\\H"+F(D(m.Groups[1].Value)*s)+";");continue;}
   double v=D(p.Value);if(double.IsNaN(v))continue;
   if(c==10||c==20){if(firstPoint){if(c==20)firstPoint=false;continue;}p.Value=F(c==10?X(v):Y(v));continue;}
   if(c==11||c==21){if(t=="MTEXT")continue;if(t=="ELLIPSE"){p.Value=F(v*s);continue;}if(t=="HATCH"&&boundary&&edge!=1&&edge!=4)continue;p.Value=F(c==11?X(v):Y(v));continue;}
   if(c==12||c==22||c==13||c==23){if(t=="SOLID"||t=="TRACE"||t=="3DFACE"||t=="DIMENSION"&&(c==13||c==23))p.Value=F(c==12||c==13?X(v):Y(v));continue;}
   if(c==14||c==24||c==15||c==25||c==16||c==26){if(t=="DIMENSION")p.Value=F(c<20?X(v):Y(v));continue;}
   if(c==40){if(t=="HATCH"?boundary&&edge==2:t!="ELLIPSE")p.Value=F(v*s);continue;}
   if(c==41){if(t=="MTEXT"||t=="LWPOLYLINE"||t=="POLYLINE"||t=="VERTEX"||t=="INSERT"||t=="HATCH"&&!boundary)p.Value=F(v*s);continue;}
   if(c==42||c==43){if(t=="INSERT"||t=="LWPOLYLINE"&&c==43||t=="MTEXT"||t=="HATCH"&&!boundary)p.Value=F(v*s);continue;}
   if(c==44||c==45||c==46||c==49){if(t=="INSERT"&&(c==44||c==45)||t=="HATCH"&&!boundary||t=="MTEXT"&&c==46)p.Value=F(v*s);continue;}}
  /* the dash pattern follows the scale */
  if(ltScale&&!old&&t!="VERTEX"&&t!="SEQEND"&&t!="ATTRIB"){double l=e.P.Any(p=>p.Code==48)?D(e.Get(48)):1;if(double.IsNaN(l))l=1;int at=e.P.FindIndex(p=>p.Code==100&&p.Value!="AcDbEntity");var pair=e.P.FirstOrDefault(p=>p.Code==48);
   if(pair!=null)pair.Value=F(l*s);else if(at>0)e.P.Insert(at,new Pair(48,F(l*s)));}}
 /* DIMSCALE x s keeps the arrows and text the size they were; DIMLFAC x 1/s keeps the measured value when AutoCAD redraws the dimension */
 static void DimOverride(Entity e,double s,Dictionary<string,double> dimScale){
  if(e.P.Any(p=>p.Code==1001))return;
  double ds;if(!dimScale.TryGetValue(e.Get(3,"Standard"),out ds))ds=1;
  e.P.Add(new Pair(1001,"ACAD"));e.P.Add(new Pair(1000,"DSTYLE"));e.P.Add(new Pair(1002,"{"));
  e.P.Add(new Pair(1070,"40"));e.P.Add(new Pair(1040,F(ds*s)));e.P.Add(new Pair(1070,"144"));e.P.Add(new Pair(1040,F(1/s)));e.P.Add(new Pair(1002,"}"));}
 /* the layout model space as a block: base point at the layout's top right, inserted at (px, py) with scale s */
 static string LayoutBlock(Dxf d,List<Entity> model,double bx,double by,double px,double py,double s){
  if(model.Count==0)return null;
  var names=new HashSet<string>(d.Records.Where(r=>r.Type=="BLOCK").Select(r=>r.Get(2)),StringComparer.OrdinalIgnoreCase);
  string name="DTCE_LAYOUT";for(int n=2;names.Contains(name);n++)name="DTCE_LAYOUT_"+n;
  bool old=string.CompareOrdinal(Header(d,"$ACADVER")??"AC1015","AC1012")<0;
  int seed=d.Records.SelectMany(e=>e.P).Where(p=>p.Code==5||p.Code==105).Select(p=>Hex(p.Value)).DefaultIfEmpty(0).Max()+1;
  var hs=HeaderRecord(d);if(hs!=null)for(int i=0;i<hs.P.Count-1;i++)if(hs.P[i].Code==9&&hs.P[i].Value.Trim()=="$HANDSEED")seed=Math.Max(seed,Hex(hs.P[i+1].Value));
  Func<string> handle=()=>(seed++).ToString("X");
  string modelOwner=Owner(d,model);
  int blocksEnd=-1;{bool inside=false;for(int i=0;i<d.Records.Count;i++){var e=d.Records[i];if(e.Type=="SECTION"){inside=e.Get(2)=="BLOCKS";continue;}if(inside&&e.Type=="ENDSEC"){blocksEnd=i;break;}}}
  if(blocksEnd<0)return null;
  string record=null;
  if(!old){int ts,te;if(!Table(d,"BLOCK_RECORD",out ts,out te))return null;record=handle();
   var br=new Entity();br.P.Add(new Pair(0,"BLOCK_RECORD"));br.P.Add(new Pair(5,record));string tableOwner=d.Records[ts].Get(5);if(tableOwner!="")br.P.Add(new Pair(330,tableOwner));
   br.P.Add(new Pair(100,"AcDbSymbolTableRecord"));br.P.Add(new Pair(100,"AcDbBlockTableRecord"));br.P.Add(new Pair(2,name));
   d.Records.Insert(te,br);var head=d.Records[ts];if(head.P.Any(p=>p.Code==70))head.Set(70,((int)head.Num(70)+1).ToString(Ci));blocksEnd++;}
  var block=new List<Entity>();
  var begin=new Entity();begin.P.Add(new Pair(0,"BLOCK"));if(!old){begin.P.Add(new Pair(5,handle()));begin.P.Add(new Pair(330,record));begin.P.Add(new Pair(100,"AcDbEntity"));}
  begin.P.Add(new Pair(8,"0"));if(!old)begin.P.Add(new Pair(100,"AcDbBlockBegin"));begin.P.Add(new Pair(2,name));begin.P.Add(new Pair(70,"0"));
  begin.P.Add(new Pair(10,F(bx)));begin.P.Add(new Pair(20,F(by)));begin.P.Add(new Pair(30,"0"));begin.P.Add(new Pair(3,name));begin.P.Add(new Pair(1,""));block.Add(begin);
  foreach(var e in model){d.Records.Remove(e);e.P.RemoveAll(p=>p.Code==410);if(!old&&modelOwner!=null)foreach(var p in e.P)if(p.Code==330&&p.Value==modelOwner)p.Value=record;block.Add(e);}
  var end=new Entity();end.P.Add(new Pair(0,"ENDBLK"));if(!old){end.P.Add(new Pair(5,handle()));end.P.Add(new Pair(330,record));end.P.Add(new Pair(100,"AcDbEntity"));}
  end.P.Add(new Pair(8,"0"));if(!old)end.P.Add(new Pair(100,"AcDbBlockEnd"));block.Add(end);
  d.Records.InsertRange(blocksEnd,block);
  var ins=new Entity();ins.P.Add(new Pair(0,"INSERT"));if(!old){ins.P.Add(new Pair(5,handle()));if(modelOwner!=null)ins.P.Add(new Pair(330,modelOwner));ins.P.Add(new Pair(100,"AcDbEntity"));}
  ins.P.Add(new Pair(8,"0"));if(!old)ins.P.Add(new Pair(100,"AcDbBlockReference"));ins.P.Add(new Pair(2,name));
  ins.P.Add(new Pair(10,F(px)));ins.P.Add(new Pair(20,F(py)));ins.P.Add(new Pair(30,"0"));ins.P.Add(new Pair(41,F(s)));ins.P.Add(new Pair(42,F(s)));ins.P.Add(new Pair(43,F(s)));
  int ee=EntitiesEnd(d);if(ee<0)return null;d.Records.Insert(ee,ins);
  SetHeader(d,"$HANDSEED",5,seed.ToString("X"));
  return name;}
 static IEnumerable<double[]> Points(Entity e){double x=double.NaN;bool skip=e.Type=="HATCH";foreach(var p in e.P){if(p.Code==10){x=D(p.Value);}else if(p.Code==20&&!double.IsNaN(x)){if(skip){skip=false;x=double.NaN;continue;}yield return new[]{x,D(p.Value)};x=double.NaN;}
  else if(p.Code==11&&e.Type!="MTEXT")x=D(p.Value);else if(p.Code==21&&e.Type!="MTEXT"&&!double.IsNaN(x)){yield return new[]{x,D(p.Value)};x=double.NaN;}}}
 /* the layout extents: header values when set, else from the model space points */
 static void Extents(Dxf d,List<Entity> model,out double x0,out double y0,out double x1,out double y1){
  /* v16.10.14: the model points first - the header extents may be stale (the layout block's base point and the gap depend on them) */
  x0=y0=double.MaxValue;x1=y1=double.MinValue;foreach(var e in model)foreach(var p in Points(e)){if(double.IsNaN(p[0])||double.IsNaN(p[1])||Math.Abs(p[0])>1e19||Math.Abs(p[1])>1e19)continue;x0=Math.Min(x0,p[0]);y0=Math.Min(y0,p[1]);x1=Math.Max(x1,p[0]);y1=Math.Max(y1,p[1]);}
  if(x0!=double.MaxValue)return;
  var a=HeaderPoint(d,"$EXTMIN");var b=HeaderPoint(d,"$EXTMAX");
  if(a!=null&&b!=null&&Math.Abs(a[0])<1e19&&Math.Abs(b[0])<1e19&&b[0]>a[0]&&b[1]>a[1]){x0=a[0];y0=a[1];x1=b[0];y1=b[1];return;}
  x0=y0=0;x1=y1=1;}
 static Entity HeaderRecord(Dxf d){return d.Records.FirstOrDefault(e=>e.Type=="SECTION"&&e.Get(2)=="HEADER");}
 static string Header(Dxf d,string name){var h=HeaderRecord(d);if(h==null)return null;for(int i=0;i<h.P.Count-1;i++)if(h.P[i].Code==9&&h.P[i].Value.Trim()==name)return h.P[i+1].Value.Trim();return null;}
 static double[] HeaderPoint(Dxf d,string name){var h=HeaderRecord(d);if(h==null)return null;for(int i=0;i<h.P.Count-2;i++)if(h.P[i].Code==9&&h.P[i].Value.Trim()==name&&h.P[i+1].Code==10&&h.P[i+2].Code==20)return new[]{D(h.P[i+1].Value),D(h.P[i+2].Value)};return null;}
 static void SetPoint(Dxf d,string name,double x,double y){var h=HeaderRecord(d);if(h==null)return;for(int i=0;i<h.P.Count-2;i++)if(h.P[i].Code==9&&h.P[i].Value.Trim()==name&&h.P[i+1].Code==10&&h.P[i+2].Code==20){h.P[i+1].Value=F(x);h.P[i+2].Value=F(y);return;}}
 static void SetHeader(Dxf d,string name,int code,string value){var h=HeaderRecord(d);if(h==null)return;for(int i=0;i<h.P.Count-1;i++)if(h.P[i].Code==9&&h.P[i].Value.Trim()==name&&h.P[i+1].Code==code){h.P[i+1].Value=value;return;}}
 static string Owner(Dxf d,List<Entity> model){var o=model.Select(e=>e.Get(330)).FirstOrDefault(s=>s!="");if(o!=null)return o;
  foreach(var r in d.Records)if(r.Type=="BLOCK_RECORD"&&r.Get(2).Equals("*Model_Space",StringComparison.OrdinalIgnoreCase))return r.Get(5);return null;}
 static int EntitiesEnd(Dxf d){bool inside=false;for(int i=0;i<d.Records.Count;i++){var e=d.Records[i];if(e.Type=="SECTION"&&e.Get(2)=="ENTITIES"){inside=true;continue;}if(inside&&e.Type=="ENDSEC")return i;}return -1;}
 /* the records of one table: [TABLE index, ENDTAB index] */
 static bool Table(Dxf d,string name,out int start,out int end){start=end=-1;for(int i=0;i<d.Records.Count;i++){var e=d.Records[i];if(start<0){if(e.Type=="TABLE"&&e.Get(2)==name)start=i;}else if(e.Type=="ENDTAB"){end=i;return true;}}return false;}
 static IEnumerable<string> TableNames(Dxf d,string name){int s,e;if(!Table(d,name,out s,out e))yield break;for(int i=s+1;i<e;i++)if(d.Records[i].Type==name)yield return d.Records[i].Get(2);}
 static void CopyTable(Dxf target,Dxf source,string name,HashSet<string> wanted,Func<string> handle,bool old,HashSet<string> ltypes){int ts,te;if(!Table(target,name,out ts,out te))return;int ss,se;if(!Table(source,name,out ss,out se))return;
  var have=new HashSet<string>(TableNames(target,name),StringComparer.OrdinalIgnoreCase);string owner=target.Records[ts].Get(5);
  /* a layer record of the layout gives the plot style pointer every R2000 layer carries */
  string plot=name=="LAYER"?Enumerable.Range(ts+1,te-ts-1).Select(i=>target.Records[i].Get(390)).FirstOrDefault(s=>s!=""):null;
  var add=new List<Entity>();for(int i=ss+1;i<se;i++){var r=source.Records[i];if(r.Type!=name)continue;string n=r.Get(2);if(!wanted.Contains(n)||have.Contains(n))continue;
   var c=Clean(r,old);if(name=="LAYER"){if(!ltypes.Contains(c.Get(6,"Continuous")))c.Set(6,"Continuous");if(plot!=null)c.Set(390,plot);}
   c.P.Insert(1,new Pair(5,handle()));if(owner!="")c.P.Insert(2,new Pair(330,owner));add.Add(c);have.Add(n);}
  target.Records.InsertRange(te,add);var head=target.Records[ts];int count=(int)head.Num(70);if(head.P.Any(p=>p.Code==70))head.Set(70,(count+add.Count).ToString(Ci));}
 /* without handles, owners, reactors, object pointers, embedded objects and other applications' data; newer colour / fill codes off for an older layout */
 static Entity Clean(Entity e,bool old){var c=new Entity();bool group=false,xdata=false,embedded=false;
  foreach(var p in e.P){int code=p.Code;
   if(code==102){group=p.Value.StartsWith("{")&&!p.Value.Contains("}");continue;}if(group)continue;
   if(code==1001){xdata=p.Value.Trim()!="ACAD"||e.Type!="STYLE";embedded=false;if(xdata)continue;}
   if(xdata&&code>=1000)continue;if(code<1000)xdata=false;
   if(code==101){embedded=true;continue;}if(embedded&&code<1000)continue;
   if(code==5||code==330||code==360||code==390||code==347||code==348||code==105)continue;
   if(old&&(code==420||code==430||code==440||code>=450&&code<=470||code==421||code==431||code==63&&e.Type=="HATCH"))continue;
   if(old&&e.Type=="MTEXT"&&(code==46||code==90||code==63||code==45||code==441))continue;
   if(old&&e.Type=="LAYER"&&code==348)continue;
   c.P.Add(new Pair(code,p.Value));}
  return c;}
}
}
