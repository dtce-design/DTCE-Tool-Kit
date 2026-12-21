using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BeamScheduleFormatter {
/* owner (13 December 2026, "YUNG LAYERS SUSUNDAN YUNG EXISTING HUWAG GAGAWIN ANNOTATIVE"): the schedules the formatters write sit on the
   template's own layers - Annotate (text, dimensions), Annotate - 2 (table lines), LW 0.30 (concrete outlines), LW 0.15 (bar marks),
   LW 0.09 (bars, ties, details), as in the owner's column template Drawing1 - never on layers the app makes up. In memory the entities keep
   their role (MARK, LEVEL, CELLTEXT ...) for the readers; the file carries the template layer and the role as DTCE xdata, read back by
   Dxf.Parse. The hidden data is on Defpoints, invisible. Text styles are never annotative. */
static class TemplateLayers {
 public const string App="DTCE",Data="DTCE-DATA",Hidden="Defpoints";
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 /* the owner's Drawing1 layers: name, colour, line weight (1/100 mm) */
 static readonly object[][] Owner={new object[]{"LW 0.30",3,30},new object[]{"LW 0.15",253,15},new object[]{"LW 0.09",252,9},new object[]{"Annotate",115,9},new object[]{"Annotate - 2",144,20}};
 static readonly HashSet<string> Outline=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"CONCRETE","E-CONCRETE","W-OUTLINE","E-OUTLINE","MARKER"};
 static readonly HashSet<string> Table=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"SCHEDULE","CELLBOX","W-CELLBOX","TIETABLE"};
 /* the template layer of an entity; a layer the template already has stays */
 public static string Of(Entity e,ICollection<string> existing){string role=e.Get(8,"0");
  if(role==Data)return Hidden;
  /* v16.10.74 (owner, 21 December 2026: "bat nasa layer 0"; "ilagay sa annotate"): only the owner's own layers pass through - never layer 0
     or another layer of the template file (TEXT ...); the table, cell boxes and tie table lines go on Annotate, as in Drawing1 */
  if(string.IsNullOrWhiteSpace(role)||role=="0")return "Annotate";
  if(existing!=null&&existing.Contains(role)&&Owner.Any(o=>string.Equals((string)o[0],role,StringComparison.OrdinalIgnoreCase)))return role;
  if(e.Type=="TEXT"||e.Type=="MTEXT"||e.Type=="DIMENSION"||role.EndsWith("DIM",StringComparison.OrdinalIgnoreCase))return "Annotate";
  if(Table.Contains(role))return "Annotate";if(Outline.Contains(role))return "LW 0.30";if(role.EndsWith("BARMARK",StringComparison.OrdinalIgnoreCase))return "LW 0.15";
  return "LW 0.09";}
 public static HashSet<string> Names(Dxf d){return new HashSet<string>(d.Records.Where(r=>r.Type=="LAYER").Select(r=>r.Get(2)),StringComparer.OrdinalIgnoreCase);}
 static long NextHandle(Dxf d){long next=1;foreach(var r in d.Records)foreach(var p in r.P)if(p.Code==5||p.Code==105){long h;if(long.TryParse(p.Value.Trim(),NumberStyles.HexNumber,Inv,out h))next=Math.Max(next,h+1);}return next;}
 static void Seed(Dxf d,long next){var h=d.Records.FirstOrDefault(r=>r.Type=="SECTION"&&r.Get(2)=="HEADER");if(h==null)return;for(int i=0;i<h.P.Count-1;i++)if(h.P[i].Code==9&&h.P[i].Value.Trim()=="$HANDSEED"){long cur;if(!long.TryParse(h.P[i+1].Value.Trim(),NumberStyles.HexNumber,Inv,out cur)||cur<next)h.P[i+1].Value=next.ToString("X");return;}}
 static void AddRecord(Dxf d,string table,Entity rec){var t=d.Records.FirstOrDefault(r=>r.Type=="TABLE"&&r.Get(2)==table);if(t==null)return;int at=d.Records.IndexOf(t)+1;while(at<d.Records.Count&&d.Records[at].Type!="ENDTAB")at++;
  string owner=t.Get(5);if(owner!="")rec.P.Insert(2,new Pair(330,owner));d.Records.Insert(at,rec);int n;if(int.TryParse(t.Get(70).Trim(),out n))t.Set(70,(n+1).ToString(Inv));}
 /* the owner's layers a schedule needs (taken from Drawing1) and the DTCE application name for the xdata */
 public static void Prepare(Dxf d){var have=Names(d);long next=NextHandle(d);
  var plot=d.Records.Where(r=>r.Type=="LAYER").Select(r=>r.Get(390)).FirstOrDefault(s=>s!="");
  foreach(var o in Owner){string name=(string)o[0];if(have.Contains(name))continue;var rec=new Entity();rec.P.Add(new Pair(0,"LAYER"));rec.P.Add(new Pair(5,(next++).ToString("X")));rec.P.Add(new Pair(100,"AcDbSymbolTableRecord"));rec.P.Add(new Pair(100,"AcDbLayerTableRecord"));
   rec.P.Add(new Pair(2,name));rec.P.Add(new Pair(70,"0"));rec.P.Add(new Pair(62,((int)o[1]).ToString(Inv)));rec.P.Add(new Pair(6,"Continuous"));rec.P.Add(new Pair(370,((int)o[2]).ToString(Inv)));if(plot!=null)rec.P.Add(new Pair(390,plot));AddRecord(d,"LAYER",rec);}
  if(!d.Records.Any(r=>r.Type=="APPID"&&r.Get(2)==App)){var rec=new Entity();rec.P.Add(new Pair(0,"APPID"));rec.P.Add(new Pair(5,(next++).ToString("X")));rec.P.Add(new Pair(100,"AcDbSymbolTableRecord"));rec.P.Add(new Pair(100,"AcDbRegAppTableRecord"));rec.P.Add(new Pair(2,App));rec.P.Add(new Pair(70,"0"));AddRecord(d,"APPID",rec);}
  Seed(d,next);NoAnnotative(d);}
 /* text and dimension styles without the annotative flag */
 public static void NoAnnotative(Dxf d){foreach(var r in d.Records){if(r.Type!="STYLE"&&r.Type!="DIMSTYLE")continue;int i=r.P.FindIndex(p=>p.Code==1001&&p.Value.Trim()=="AcadAnnotative");if(i<0)continue;int j=i+1;while(j<r.P.Count&&r.P[j].Code!=1001)j++;r.P.RemoveRange(i,j-i);}}
 /* the pairs written for one model entity */
 public static IEnumerable<Pair> Written(Entity e,Func<Entity,string> layer){string role=e.Get(8,"0"),target=layer(e);if(target==role){foreach(var p in e.P)yield return p;yield break;}
  bool hidden=role==Data,placed=false;foreach(var p in e.P){if(p.Code==8){yield return new Pair(8,target);if(hidden&&!e.P.Any(q=>q.Code==60)){yield return new Pair(60,"1");}placed=true;continue;}yield return p;}
  if(!placed)yield break;yield return new Pair(1001,App);yield return new Pair(1000,"LAYER:"+role);}
 /* after reading: the role back from the DTCE xdata */
 public static void Restore(Dxf d){bool any=false;foreach(var r in d.Records){int i=r.P.FindIndex(p=>p.Code==1001&&p.Value.Trim()==App);if(i<0||i+1>=r.P.Count||r.P[i+1].Code!=1000||!r.P[i+1].Value.StartsWith("LAYER:"))continue;
  string role=r.P[i+1].Value.Substring(6);r.P.RemoveRange(i,2);r.Set(8,role);if(role==Data)r.P.RemoveAll(p=>p.Code==60);any=true;}
  /* a schedule read back is written on the template layers again */
  if(any){var existing=Names(d);d.TemplateLayer=e=>Of(e,existing);}}
}
}
