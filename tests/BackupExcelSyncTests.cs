using System;using System.Collections;using System.Collections.Generic;using System.Diagnostics;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Text.RegularExpressions;using System.Windows.Forms;using BeamScheduleFormatter;
// Owner (1 December 2026, "paki check yung automatic sync ... siguraduhin lahat yun tama"; "saka mabilis na pag link sa excel file. dapat di
// pumapalya yun"): the Bill of Quantities -> linked BACKUP write, checked against an Excel object-model fake (no Excel needed).
public class SyncFakeApp {
 public bool Events=true,Screen=true;public int Calc=-4105,Calculations;public int FailEventsRestores,FailCalcRestores;
 static COMException Busy(){return new COMException("Excel is busy",unchecked((int)0x800AC472));}
 public bool EnableEvents{get{return Events;}set{if(value&&FailEventsRestores>0){FailEventsRestores--;throw Busy();}Events=value;}}
 public bool ScreenUpdating{get{return Screen;}set{Screen=value;}}
 public object Calculation{get{return Calc;}set{int v=Convert.ToInt32(value);if(v!=-4135&&FailCalcRestores>0){FailCalcRestores--;throw Busy();}Calc=v;}}
 public void Calculate(){Calculations++;}
}
public class SyncFakeBook {public SyncFakeNames Names;public SyncFakeSheets Worksheets=new SyncFakeSheets();public SyncFakeBook(){Names=new SyncFakeNames(this);}}
public class SyncFakeSheets:IEnumerable {public readonly List<SyncFakeSheet> List=new List<SyncFakeSheet>();public SyncFakeSheet this[string name]{get{var s=List.FirstOrDefault(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase));if(s==null)throw new COMException("Subscript out of range",unchecked((int)0x8002000B));return s;}}public IEnumerator GetEnumerator(){return List.GetEnumerator();}}
public class SyncFakeSheet {
 public string Name;public readonly Dictionary<long,object> Values=new Dictionary<long,object>();public readonly Dictionary<long,string> Formulas=new Dictionary<long,string>();public readonly HashSet<int> HiddenRows=new HashSet<int>();public int RangeReads,RangeWrites,CellCalls;
 public SyncFakeRanges Range{get{return new SyncFakeRanges(this);}}public SyncFakeCells Cells{get{return new SyncFakeCells(this);}}
 internal static long Key(int row,int col){return (long)row*1000+col;}
 internal object Get(int r,int c){string f;if(Formulas.TryGetValue(Key(r,c),out f))return Values.ContainsKey(Key(r,c))?Values[Key(r,c)]:null;object v;return Values.TryGetValue(Key(r,c),out v)?v:null;}
 internal void Set(int r,int c,object v){Formulas.Remove(Key(r,c));if(v==null)Values.Remove(Key(r,c));else Values[Key(r,c)]=v;}
}
public class SyncFakeRanges {readonly SyncFakeSheet s;public SyncFakeRanges(SyncFakeSheet sheet){s=sheet;}public SyncFakeRange this[string address]{get{return new SyncFakeRange(s,address);}}}
public class SyncFakeCells {readonly SyncFakeSheet s;public SyncFakeCells(SyncFakeSheet sheet){s=sheet;}public SyncFakeRange this[int row,int col]{get{s.CellCalls++;return new SyncFakeRange(s,SyncFakeRange.Col(col)+row);}}}
public class SyncFakeRow {readonly SyncFakeRange r;public SyncFakeRow(SyncFakeRange range){r=range;}public bool Hidden{set{foreach(var c in r.Cells)r.Sheet.HiddenRows.Add(c[0]);}}}
public class SyncFakeRange {
 public readonly SyncFakeSheet Sheet;public readonly List<int[]> Cells=new List<int[]>();int rows,cols;
 internal static string Col(int c){string s="";while(c>0){int m=(c-1)%26;s=(char)('A'+m)+s;c=(c-1)/26;}return s;}
 static int[] Parse(string a){var m=Regex.Match(a.Replace("$",""),"^([A-Z]+)([0-9]+)$");int c=0;foreach(char ch in m.Groups[1].Value)c=c*26+(ch-'A'+1);return new[]{int.Parse(m.Groups[2].Value),c};}
 public SyncFakeRange(SyncFakeSheet sheet,string address){Sheet=sheet;foreach(var area in address.Split(',')){var parts=area.Split(':');var a=Parse(parts[0]);var b=parts.Length>1?Parse(parts[1]):a;rows=b[0]-a[0]+1;cols=b[1]-a[1]+1;for(int r=a[0];r<=b[0];r++)for(int c=a[1];c<=b[1];c++)Cells.Add(new[]{r,c});}if(address.Contains(","))rows=cols=0;}
 object Block(Func<int,int,object> get){if(Cells.Count==1)return get(Cells[0][0],Cells[0][1]);var a=(object[,])Array.CreateInstance(typeof(object),new[]{rows,cols},new[]{1,1});int i=0;for(int r=1;r<=rows;r++)for(int c=1;c<=cols;c++){var x=Cells[i++];a[r,c]=get(x[0],x[1]);}return a;}
 public object Value2{get{Sheet.RangeReads++;return Block((r,c)=>Sheet.Get(r,c));}set{Sheet.RangeWrites++;foreach(var x in Cells)Sheet.Set(x[0],x[1],value);}}
 public object Formula{get{Sheet.RangeReads++;return Block((r,c)=>{string f;if(Sheet.Formulas.TryGetValue(SyncFakeSheet.Key(r,c),out f))return f;var v=Sheet.Get(r,c);return v==null?"":Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture);});}}
 public bool HasFormula{get{return Sheet.Formulas.ContainsKey(SyncFakeSheet.Key(Cells[0][0],Cells[0][1]));}}
 public int Row{get{return Cells[0][0];}}public int Column{get{return Cells[0][1];}}public SyncFakeSheet Worksheet{get{return Sheet;}}public SyncFakeRow EntireRow{get{return new SyncFakeRow(this);}}
}
public class SyncFakeName {public string Name,RefersTo,Comment;public SyncFakeBook Book;public SyncFakeRange RefersToRange{get{var m=Regex.Match(RefersTo,"^='?([^'!]+)'?!(.+)$");return new SyncFakeRange(Book.Worksheets[m.Groups[1].Value],m.Groups[2].Value);}}public void Delete(){Book.Names.List.Remove(this);}}
public class SyncFakeNames:IEnumerable {
 readonly SyncFakeBook book;public readonly List<SyncFakeName> List=new List<SyncFakeName>();public int ItemCalls;public SyncFakeNames(SyncFakeBook b){book=b;}
 public SyncFakeName Item(string name){ItemCalls++;var n=List.FirstOrDefault(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase));if(n==null)throw new COMException("no name");return n;}
 public SyncFakeName Add(string Name,string RefersTo,bool Visible){List.RemoveAll(x=>string.Equals(x.Name,Name,StringComparison.OrdinalIgnoreCase));var n=new SyncFakeName{Name=Name,RefersTo=RefersTo,Book=book};List.Add(n);return n;}
 public IEnumerator GetEnumerator(){return List.ToList().GetEnumerator();}
}
class BackupExcelSyncTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Set(object o,string name,object value){var t=o.GetType();FieldInfo f=null;while(t!=null&&(f=t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public))==null)t=t.BaseType;f.SetValue(o,value);}
 static object Get(object o,string name){var t=o.GetType();FieldInfo f=null;while(t!=null&&(f=t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public))==null)t=t.BaseType;return f.GetValue(o);}
 static object Call(object o,string name,params object[] args){return o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(o,args);}
 static List<BackupTarget> Targets(){return new List<BackupTarget>{T(40,"1046(2)","CHB 100 mm","sq.m","s0"),T(43,"1046(3)","CHB 150 mm","sq.m","s1"),T(46,"A.1.4(1)","Progress Photographs","month","s2"),T(49,"1032(1)a","Painting (Masonry)","sq.m","s3")};}
 static BackupTarget T(int row,string code,string desc,string unit,string slot){return new BackupTarget{Row=row,EndRow=row+1,Code=code,Description=desc,Unit=unit,ReadUnit=unit,SlotId=slot};}
 static ExcelLiveLink Link(SyncFakeApp app,SyncFakeBook book,List<BackupTarget> targets){var link=(ExcelLiveLink)Activator.CreateInstance(typeof(ExcelLiveLink),true);Set(link,"app",app);Set(link,"book",book);Set(link,"targetCache",targets);Set(link,"backupNameRows",new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase));Set(link,"backupNameSignatures",new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase));Set(link,"registeredItemSlots",new HashSet<string>(StringComparer.OrdinalIgnoreCase));link.ClearMissingBackupItems=true;return link;}
 static SyncFakeBook Book(List<BackupTarget> targets){var book=new SyncFakeBook();var s=new SyncFakeSheet{Name="BACKUP"};book.Worksheets.List.Add(new SyncFakeSheet{Name="FRONT PAGE"});book.Worksheets.List.Add(s);
  foreach(var t in targets){s.Values[SyncFakeSheet.Key(t.Row,2)]=t.Code;s.Values[SyncFakeSheet.Key(t.Row,8)]=t.Description;s.Values[SyncFakeSheet.Key(t.Row,63)]=t.Unit;}
  s.Values[SyncFakeSheet.Key(40,55)]=7.0;s.Formulas[SyncFakeSheet.Key(43,55)]="=SUM(X1:X9)";s.Values[SyncFakeSheet.Key(43,55)]=3.0;s.Values[SyncFakeSheet.Key(46,55)]=2.0;s.Values[SyncFakeSheet.Key(49,55)]=5.0;return book;}
 static BackupDemand D(string key,double q,bool manual=false){var d=new BackupDemand{Key=key,Description=key,Unit="m2",Quantity=q,ManualOverride=manual};d.Sources.Add(new BillQuantity{Description=key,Unit="m2",Quantity=q});return d;}
 static object BC(SyncFakeBook b,int row){return b.Worksheets["BACKUP"].Get(row,55);}
 [STAThread]static void Main(){Application.EnableVisualStyles();AccessCodes.Granted=true;
  var targets=Targets();var book=Book(targets);var app=new SyncFakeApp();var link=Link(app,book,targets);var sheet=book.Worksheets["BACKUP"];
  var k1=D("Masonry Works|CHB 100|m2",12.5);var routes=new Dictionary<string,BackupTarget>{{k1.Key,targets[0]}};
  link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);
  Check(Equals(BC(book,40),12.5),"the app quantity is written to its BACKUP row");
  Check(BC(book,43)==null&&!sheet.Formulas.ContainsKey(SyncFakeSheet.Key(43,55))&&BC(book,49)==null,"items without an app quantity are emptied, typed or formula");
  Check(Equals(BC(book,46),2.0),"Progress Photographs keep the workbook months");
  Check(link.ClearedBackupRows.OrderBy(r=>r).SequenceEqual(new[]{43,49}),"the emptied rows are reported");
  Check(app.Calc==-4105&&app.Events&&app.Screen&&app.Calculations==1&&link.RestoreProblem==null,"Excel's calculation, events and screen updating are put back; one recalculation");
  Check(sheet.CellCalls<=2,"rows are read in one block and cleared in batches ("+sheet.CellCalls+" single-cell calls)");
  Check(book.Names.List.Any(n=>n.Name=="_DTCE_BACKUP_ITEM_s0"&&n.RefersTo=="='BACKUP'!$BC$40"),"the item anchor is named at its row");
  /* a second write reads nothing name by name (the names read at link time are used) */
  int before=book.Names.ItemCalls;k1.Quantity=13;k1.Sources[0].Quantity=13;link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);
  Check(Equals(BC(book,40),13.0)&&book.Names.ItemCalls==before,"a later write checks its rows without looking names up one by one");
  /* a row whose pay item changed is never written */
  sheet.Values[SyncFakeSheet.Key(40,8)]="Something else";k1.Quantity=14;k1.Sources[0].Quantity=14;bool refused=false;
  try{link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);}catch(Exception e){refused=e is BackupRowsChanged||e.Message.Contains("specification changed");}
  Check(refused&&Equals(BC(book,40),13.0),"a BACKUP row whose item no. / description / unit changed is not written");
  Check(app.Calc==-4105&&app.Events&&app.Screen,"Excel's settings are put back after a refused write too");
  sheet.Values[SyncFakeSheet.Key(40,8)]="CHB 100 mm";
  /* an item whose app quantity became 0 is emptied, not 0; a typed 0 stays 0 */
  k1.Quantity=0;k1.Sources[0].Quantity=0;link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);
  Check(BC(book,40)==null,"a quantity that became 0 empties BACKUP!BC");
  var typed=D("Bill of Quantities|typed|m2",0,true);link.WriteMappedBackup(new List<BackupDemand>{typed},targets,new Dictionary<string,BackupTarget>{{typed.Key,targets[1]}});
  Check(Equals(BC(book,43),0.0),"a typed 0 stays 0");
  /* every quantity 0 and nothing mapped: stale workbook quantities are still cleared */
  sheet.Values[SyncFakeSheet.Key(49,55)]=8.0;var empty=Link(app,book,targets);empty.WriteMappedBackup(new List<BackupDemand>(),targets,new Dictionary<string,BackupTarget>());
  Check(BC(book,49)==null,"with no quantity at all the workbook quantities are still emptied");
  /* the mapping name of a quantity that is 0 for now stays in the workbook while the Bill of Quantities keeps that mapping */
  link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);string mapName=BackupMapping.Name(k1.Key);Check(book.Names.List.Any(n=>n.Name==mapName),"the mapping name was written");
  link.KeepMapNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase){mapName};link.WriteMappedBackup(new List<BackupDemand>(),targets,new Dictionary<string,BackupTarget>());
  Check(book.Names.List.Any(n=>n.Name==mapName),"a mapping the Bill of Quantities still holds keeps its name in the workbook");
  link.KeepMapNames=null;link.WriteMappedBackup(new List<BackupDemand>(),targets,new Dictionary<string,BackupTarget>());
  Check(!book.Names.List.Any(n=>n.Name==mapName),"a mapping no longer held is removed");
  /* Excel busy while its settings are put back: kept once, retried, never left in Manual */
  ExcelBusyFilter.RestoreMilliseconds=400;k1.Quantity=3;k1.Sources[0].Quantity=3;app.FailEventsRestores=1;
  ExcelBusyFilter.Retry(()=>{link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);return true;});
  Check(app.Calc==-4105&&app.Events&&app.Screen&&link.RestoreProblem==null,"a busy restore is retried; Excel is not left in Manual with events off");
  app.FailCalcRestores=1000;k1.Quantity=4;k1.Sources[0].Quantity=4;link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);
  Check(app.Calc==-4135&&link.RestoreProblem!=null&&link.RestoreProblem.Contains("Manual"),"a restore Excel keeps refusing is reported, not ignored");
  app.FailCalcRestores=0;Check(link.RestoreSettings()&&app.Calc==-4105&&link.RestoreProblem==null,"the settings are put back once Excel accepts them");
  app.Calc=-4135;app.FailCalcRestores=0;k1.Quantity=5;k1.Sources[0].Quantity=5;link.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);Check(app.Calc==-4135,"a workbook the owner keeps in Manual stays in Manual");app.Calc=-4105;
  /* one deadline for busy retries */
  ExcelBusyFilter.DeadlineMilliseconds=1200;var watch=Stopwatch.StartNew();bool busy=false;try{ExcelBusyFilter.Retry<bool>(()=>{throw new COMException("busy",unchecked((int)0x8001010A));});}catch(Exception e){busy=ExcelBusyFilter.IsBusy(e);}
  Check(busy&&watch.ElapsedMilliseconds<4000,"busy retries stop at the overall deadline ("+watch.ElapsedMilliseconds+" ms)");Check(!ExcelBusyFilter.PastDeadline(),"the deadline ends with the call");ExcelBusyFilter.DeadlineMilliseconds=45000;
  /* a missing BACKUP sheet is named */
  var noBackup=new SyncFakeBook();noBackup.Worksheets.List.Add(new SyncFakeSheet{Name="FRONT PAGE"});var lost=Link(new SyncFakeApp(),noBackup,targets);string message="";try{lost.WriteMappedBackup(new List<BackupDemand>{k1},targets,routes);}catch(Exception e){message=e.Message;}
  Check(message.Contains("no sheet named BACKUP"),"a renamed or deleted BACKUP sheet is named in the message");
  /* names read from their text */
  string sh,col;int row;Check(ExcelLiveLink.ParseCell("='BACKUP'!$BC$40",out sh,out col,out row)&&sh=="BACKUP"&&col=="BC"&&row==40,"name address read from its text");
  Check(ExcelLiveLink.ParseCell("=BACKUP!BC7",out sh,out col,out row)&&row==7&&ExcelLiveLink.ParseCell("='It''s'!$BC$3",out sh,out col,out row)&&sh=="It's","unquoted and quoted sheet names");
  Check(!ExcelLiveLink.ParseCell("=#REF!",out sh,out col,out row)&&!ExcelLiveLink.ParseCell("='BACKUP'!$BC$40:$BJ$40",out sh,out col,out row),"other forms go the old way");
  /* the open workbook is the chosen file (OneDrive / another drive letter) */
  string dir=Path.Combine(Path.GetTempPath(),"dtce-sync-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(dir,"Projects"));string file=Path.Combine(dir,"Projects","POW 2027.xlsm");File.WriteAllText(file,"x");
  try{Check(ExcelLiveLink.SameWorkbookFile("https://d.docs.live.net/abc123/Projects/POW%202027.xlsm",file),"a OneDrive copy of the chosen file is used, not opened again");
   Check(!ExcelLiveLink.SameWorkbookFile("https://d.docs.live.net/abc123/Other/POW%202027.xlsm",file),"a web workbook in another folder is not taken");
   Check(ExcelLiveLink.SameWorkbookFile(file,file)&&!ExcelLiveLink.SameWorkbookFile(Path.Combine(dir,"missing.xlsm"),file),"local copies compared by size and time");}
  finally{try{Directory.Delete(dir,true);}catch(Exception){}}
  /* Bill of Quantities side */
  var f=new ProgramOfWorksForm();
  try{var bill=BackupBill.Capture(targets,new List<BackupBillItem>());Set(f,"backupBill",bill);
   var overrides=(Dictionary<string,string>)Get(f,"boqRouteOverrides");var issues=new List<string>();var list=new List<BackupDemand>{D("Door / window schedule|W1|m2",2)};
   string a=(string)Call(f,"SyncStamp",list,issues);Call(f,"SetBoqRoute",list[0].Key,"s1");string b=(string)Call(f,"SyncStamp",list,issues);Call(f,"SetBoqRoute",list[0].Key,null);string c=(string)Call(f,"SyncStamp",list,issues);
   Check(a!=b&&b!=c,"changing or removing a mapping in the Bill of Quantities is written to Excel even when no quantity changed");
   /* a write that leaves out a quantity (0 for now) keeps its mapping */
   var routesInApp=(Dictionary<string,string>)Get(f,"backupBillRoutes");routesInApp.Clear();routesInApp["chosen|by hand|m2"]="s3";routesInApp["dropped|now|m2"]="s0";
   var writer=Link(new SyncFakeApp(),Book(targets),targets);writer.LastBackupRoutes=new Dictionary<string,BackupTarget>{{"written|m2",targets[1]}};Set(f,"worksExcel",writer);
   var plan=new BackupWritePlan{Demands=new List<BackupDemand>{D("written|m2",1),D("dropped|now|m2",1)},Targets=targets,Routes=new Dictionary<string,BackupTarget>{{"written|m2",targets[1]}}};
   try{Call(f,"ApplyBackupWrite",plan);}catch(TargetInvocationException){/* the view refresh needs the full window */}
   Check(routesInApp.ContainsKey("chosen|by hand|m2")&&routesInApp["chosen|by hand|m2"]=="s3","a mapping chosen by hand survives a write that left its quantity out");
   Check(routesInApp["written|m2"]=="s1"&&!routesInApp.ContainsKey("dropped|now|m2"),"routes of the write are taken; a quantity written unmapped loses its route");
   Set(f,"worksExcel",null);
   /* Contract Duration and Project Information changes (Progress Photographs) start a sync too */
   long r0=(long)Get(f,"quantityRevision");Call(f,"DurationChanged");long r1=(long)Get(f,"quantityRevision");
   var saved=(Action)typeof(ProjectInfoStore).GetField("Saved",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);if(saved!=null)saved();long r2=(long)Get(f,"quantityRevision");
   Check(r1>r0&&r2>r1,"Contract Duration and Project Information changes schedule the Excel sync");}
  finally{try{f.Dispose();}catch(Exception){}}
  /* the cached route of a quantity left out of a write is used when it comes back */
  var cacheLink=Link(new SyncFakeApp(),Book(targets),targets);var hand=D("Masonry Works|by hand|m2",2);Set(cacheLink,"routeCache",new Dictionary<string,BackupTarget>{{hand.Key,targets[3]}});
  var zeroPlan=cacheLink.PrepareQuantityWrite(new List<BackupDemand>{D(hand.Key,0)});cacheLink.ApplyQuantityWrite(zeroPlan);
  var back=cacheLink.PrepareQuantityWrite(new List<BackupDemand>{hand});Check(back.Routes.ContainsKey(hand.Key)&&back.Routes[hand.Key].SlotId=="s3","a quantity back from 0 is written to the item chosen before");
  Console.WriteLine("PASS: "+checks+" BACKUP sync checks (Excel fake: write, empty, batch, restore, busy deadline, names, mapping kept)");
  Environment.Exit(0);}
}
