using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Text;using System.Text.RegularExpressions;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* The model open in STAAD.Pro, through OpenSTAAD (owner, 5 December 2026: "Alam mo kung ano ang open staad baka helpful yun sa app ko";
   "Lahat ng workspace"). OpenSTAAD is the STAAD.Pro automation object (ProgID StaadPro.OpenSTAAD, the running instance as with
   GetObject(, "StaadPro.OpenSTAAD")). The app asks it only for what it cannot misread: the path of the open model (its .std; the
   .ANL beside it) and the members / nodes selected in STAAD, and the results it holds (src/OpenStaadResults.cs: what the .ANL lacks, or all
   when the .ANL is missing or out of date - no PRINT command needed). The files are then read by the same readers as "Open STAAD files…", so
   one tested reader serves both. Nothing is written to the model. The files are read as saved: the user saves in STAAD (and runs the
   analysis for the .ANL) first; an .ANL older than the .std is reported. Late bound (reflection on IDispatch): no OpenSTAAD reference
   at build time, so the app builds and runs where STAAD.Pro is not installed. */
sealed class StaadLive {
 public string StdPath="",AnlPath="",StdText="",AnlText="";public int[] Beams=new int[0],Nodes=new int[0];public readonly List<string> Notes=new List<string>();
 public bool HasAnl{get{return AnlText.Trim()!="";}}
 /* the .ANL on disk is older than the .std; Direct: results read from STAAD.Pro through OpenSTAAD (AnlPath is then a copy in the temp folder) */
 public bool Stale,Direct;
}
static class OpenStaadLink {
 internal const string Command="From open STAAD";
 internal const string Tip="Read the model open in STAAD.Pro (OpenSTAAD): its saved .std, the .ANL of the last run and the members / nodes selected in STAAD.";
 /* tests (and machines without STAAD) put a source here */
 internal static Func<StaadLive> Source;internal static Func<IStaadResults> Results;
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal static StaadLive Read(){
  if(Source!=null){var t=Finish(Source());Direct(t,Results==null?null:Results());return t;}
  object os;try{os=Marshal.GetActiveObject("StaadPro.OpenSTAAD");}catch(Exception){throw new Exception("STAAD.Pro is not open. Open the model in STAAD.Pro, save it and run the analysis, then try again.");}
  var live=new StaadLive();
  try{
   string path=ModelPath(os);if(path=="")throw new Exception("STAAD.Pro is open but no model is open in it (or it did not give the file name). Open the model in STAAD.Pro, save it, then try again.");
   live.StdPath=path;
   try{live.Beams=Selected(os,"GetNoOfSelectedBeams","GetSelectedBeams");}catch(Exception){live.Notes.Add("The members selected in STAAD could not be read.");}
   try{live.Nodes=Selected(os,"GetNoOfSelectedNodes","GetSelectedNodes");}catch(Exception){live.Notes.Add("The nodes selected in STAAD could not be read.");}
   Finish(live);
   /* the results STAAD.Pro holds: what the .ANL lacks (no PRINT command needed), or all when the .ANL is missing or out of date */
   IStaadResults r=null;try{r=new ComStaadResults(os);}catch(Exception){}Direct(live,r);
  }finally{try{Marshal.ReleaseComObject(os);}catch(Exception){}}
  return live;}
 static void Direct(StaadLive live,IStaadResults r){if(r==null||live.StdText.Trim()=="")return;
  if(!r.Available){if(!live.HasAnl||live.Stale)live.Notes.Add("STAAD.Pro has no analysis results for this model yet: run the analysis in STAAD.Pro.");return;}
  var need=OpenStaadResults.Missing(live.AnlText,live.Stale);if(!need.Any)return;var notes=new List<string>();string t;
  try{t=OpenStaadResults.Text(r,live.StdText,need,live.Beams,live.Nodes,notes);}catch(Exception ex){live.Notes.Add("The results could not be read from STAAD.Pro: "+ex.Message);return;}
  if(t.Trim()==""){live.Notes.AddRange(notes);return;}
  bool hadFile=live.AnlPath!=""&&File.Exists(live.AnlPath);live.Notes.RemoveAll(n=>n.Contains(".ANL"));
  var got=new List<string>();if(need.Displacements)got.Add("joint displacements");if(need.Reactions)got.Add("support reactions");if(need.Forces)got.Add("member end forces");
  live.Notes.Add("Read from STAAD.Pro (no PRINT command needed): "+string.Join(", ",got)+".");
  if(live.Stale&&hadFile)live.Notes.Add("The .ANL is older than the model and was not used: story drift, periods and plate forces need the analysis run again in STAAD.Pro (with their PRINT commands).");
  live.Notes.AddRange(notes);
  live.AnlText=(live.Stale||!live.HasAnl?"":live.AnlText.TrimEnd()+"\r\n")+t;live.Direct=true;
  try{var dir=Path.Combine(Path.GetTempPath(),"DTCE Tool Kit","OpenSTAAD");Directory.CreateDirectory(dir);var p=Path.Combine(dir,Path.GetFileNameWithoutExtension(live.StdPath==""?"STAAD":live.StdPath)+".anl");File.WriteAllText(p,live.AnlText,Encoding.UTF8);live.AnlPath=p;}catch(Exception){}}
 /* reads the files of the model; notes what is missing or out of date */
 static StaadLive Finish(StaadLive live){
  if(live.StdText==""&&live.StdPath!=""){if(!File.Exists(live.StdPath))throw new Exception("The model file was not found: "+live.StdPath+". Save the model in STAAD.Pro first.");live.StdText=StaadAnl.Read(live.StdPath);}
  if(live.AnlPath==""&&live.StdPath!=""){var anl=Path.ChangeExtension(live.StdPath,".anl");if(File.Exists(anl))live.AnlPath=anl;}
  if(live.AnlText==""&&live.AnlPath!=""&&File.Exists(live.AnlPath))live.AnlText=StaadAnl.Read(live.AnlPath);
  if(live.StdPath!=""&&live.AnlPath==""&&!live.HasAnl)live.Notes.Add("No .ANL beside the model yet: run the analysis in STAAD.Pro for the results.");
  else if(live.StdPath!=""&&live.AnlPath!=""&&File.Exists(live.StdPath)&&File.Exists(live.AnlPath)&&File.GetLastWriteTimeUtc(live.AnlPath)<File.GetLastWriteTimeUtc(live.StdPath).AddSeconds(-2)){live.Stale=true;
   live.Notes.Add("The .ANL is older than the saved .std: run the analysis again in STAAD.Pro so the results match the model.");}
  return live;}
 /* the full path of the open model: GetSTAADFile(ref name, includePath) in the documented form; the return value in other versions */
 internal static string ModelPath(object os){string p="";
  try{var a=new object[]{"",true};Call(os,"GetSTAADFile",a,true);p=Text(a[0]);}catch(Exception){}
  if(p=="")try{p=Text(Call(os,"GetSTAADFile",new object[]{true},false));}catch(Exception){}
  if(p!=""&&!Path.IsPathRooted(p))try{var a=new object[]{""};var r=Call(os,"GetSTAADFileFolder",a,true);string dir=Text(a[0])!=""?Text(a[0]):Text(r);if(dir!="")p=Path.Combine(dir,p);}catch(Exception){}
  return p;}
 static string Text(object o){var s=o as string;return s==null?"":s.Trim().TrimEnd('\0');}
 static int[] Selected(object os,string count,string list){object geo=os.GetType().InvokeMember("Geometry",BindingFlags.GetProperty,null,os,null,Ci);
  int n=Convert.ToInt32(Call(geo,count,new object[0],false),Ci);if(n<=0)return new int[0];
  var a=new object[]{new int[n],1};Call(geo,list,a,true);var arr=a[0] as Array;if(arr==null)return new int[0];
  var l=new List<int>();foreach(var v in arr)try{int k=Convert.ToInt32(v,Ci);if(k>0)l.Add(k);}catch(Exception){}return l.Distinct().OrderBy(v=>v).ToArray();}
 internal static object Call(object target,string name,object[] args,bool firstByRef){ParameterModifier[] mods=null;
  if(firstByRef&&args.Length>0){var m=new ParameterModifier(args.Length);m[0]=true;mods=new[]{m};}
  return target.GetType().InvokeMember(name,BindingFlags.InvokeMethod,null,target,args,mods,Ci,null);}
 /* the command for a workspace: errors in a short message, notes (out of date .ANL ...) after the data is in */
 internal static StaadLive Fetch(IWin32Window owner,string caption){StaadLive live;
  Cursor.Current=Cursors.WaitCursor;
  try{live=Read();}catch(Exception ex){AppMessage.Show(owner,ex.Message,caption,MessageBoxButtons.OK,MessageBoxIcon.Information);return null;}finally{Cursor.Current=Cursors.Default;}
  return live;}
 internal static void Tell(IWin32Window owner,string caption,StaadLive live,params string[] more){var l=live.Notes.Concat(more.Where(m=>!string.IsNullOrEmpty(m))).ToList();if(l.Count>0)AppMessage.Show(owner,string.Join("\n",l),caption,MessageBoxButtons.OK,MessageBoxIcon.Information);}
 internal static string Name(StaadLive live){return live.StdPath==""?"STAAD":Path.GetFileName(live.StdPath);}
 /* ---------- tables in the units of the app (kN, kN·m) from the .ANL ---------- */
 /* "ALL UNITS ARE -- KN  METE": the force and length units that hold at a position of the output */
 internal static bool Units(string text,int at,out double force,out double length){force=1;length=1;int best=-1;string head="";
  text=text??"";int eol=text.IndexOf('\n',Math.Max(0,Math.Min(at,text.Length)));if(eol<0)eol=text.Length;
  foreach(Match m in Regex.Matches(text,@"(?:ALL\s+UNITS\s+ARE\s*-*|-\s*UNIT)\s*([A-Z]+)\s+([A-Z]+)",RegexOptions.IgnoreCase)){if(m.Index>eol)break;best=m.Index;head=m.Groups[1].Value.ToUpperInvariant()+" "+m.Groups[2].Value.ToUpperInvariant();}
  if(best<0)return false;var t=head.Split(' ');
  switch(t[0]){case "KN":force=1;break;case "KIP":case "KIPS":force=4.4482216152605;break;case "NEWT":case "NEW":case "N":force=0.001;break;case "KG":force=0.00980665;break;case "MTON":force=9.80665;break;case "POUN":case "LB":force=0.0044482216152605;break;case "DNS":case "DNE":force=1e-8;break;default:return false;}
  switch(t[1]){case "METE":case "METER":case "M":length=1;break;case "MMS":case "MM":length=0.001;break;case "CMS":case "CM":length=0.01;break;case "FEET":case "FT":length=0.3048;break;case "INCH":case "IN":length=0.0254;break;case "DME":length=0.1;break;case "KM":length=1000;break;default:return false;}
  return true;}
 /* the support reactions of the .ANL as a STAAD Support Reactions table (kN, kN·m) for the sheets that take that table; only the given nodes when any */
 internal static string ReactionsTable(string anl,ICollection<int> nodes,out string note){note="";var rx=PileCap.AnlReactions(anl);
  if(rx.Count==0){note="No SUPPORT REACTIONS in the .ANL: add PRINT SUPPORT REACTION after PERFORM ANALYSIS in STAAD and run it again.";return "";}
  double f,l;int at=Regex.Match(anl,@"SUPPORT\s+REACTIONS",RegexOptions.IgnoreCase).Index;if(!Units(anl,at,out f,out l)){f=1;l=1;note="The units of the reactions were not found in the .ANL: taken as kN and m.";}
  var keep=nodes!=null&&nodes.Count>0?new HashSet<string>(nodes.Select(n=>n.ToString(Ci))):null;var b=new StringBuilder("Node\tL/C\tFx kN\tFy kN\tFz kN\tMx kNm\tMy kNm\tMz kNm\r\n");int rows=0;
  foreach(var r in rx){string node=r.Node.Split(' ')[0];if(keep!=null&&!keep.Contains(node))continue;rows++;
   b.Append(node).Append('\t').Append(r.Case).Append('\t').Append(string.Join("\t",new[]{r.Fx*f,r.Fy*f,r.Fz*f,r.Mx*f*l,r.My*f*l,r.Mz*f*l}.Select(v=>v.ToString("0.####",Ci)))).Append("\r\n");}
  if(rows==0){note="The nodes selected in STAAD have no support reactions in the .ANL: select support nodes (or none for all).";return "";}
  return b.ToString();}
 /* the member end forces of the .ANL as a STAAD Beam End Forces table (kN, kN·m), only the given members when any */
 internal static string EndForcesTable(string anl,ICollection<int> members,out string note){note="";string disp,forces;StaadAnl.Split(anl,out disp,out forces);
  if(forces.Trim()==""){note="No MEMBER END FORCES in the .ANL: add PRINT MEMBER FORCES after PERFORM ANALYSIS in STAAD and run it again.";return "";}
  Dictionary<string,double[]> d;try{d=RedundancyFactor.ReadForces(forces);}catch(Exception){note="The member end forces of the .ANL could not be read.";return "";}
  double f,l;int at=Regex.Match(anl,@"MEMBER\s+END\s+FORCES",RegexOptions.IgnoreCase).Index;if(!Units(anl,at,out f,out l)){f=1;l=1;note="The units of the member forces were not found in the .ANL: taken as kN and m.";}
  var keep=members!=null&&members.Count>0?new HashSet<int>(members):null;var b=new StringBuilder("Beam\tL/C\tNode\tFx kN\tFy kN\tFz kN\tMx kNm\tMy kNm\tMz kNm\r\n");int rows=0;
  foreach(var kv in d.OrderBy(q=>int.Parse(q.Key.Split('|')[0],Ci)).ThenBy(q=>int.Parse(q.Key.Split('|')[1],Ci))){var k=kv.Key.Split('|');int m=int.Parse(k[0],Ci);if(keep!=null&&!keep.Contains(m))continue;rows++;var v=kv.Value;
   b.Append(k[0]).Append('\t').Append(k[1]).Append('\t').Append(k[2]).Append('\t').Append(string.Join("\t",new[]{v[0]*f,v[1]*f,v[2]*f,v[3]*f*l,v[4]*f*l,v[5]*f*l}.Select(x=>x.ToString("0.####",Ci)))).Append("\r\n");}
  if(rows==0){note="The members selected in STAAD have no end forces in the .ANL.";return "";}
  return b.ToString();}
 /* the factored load combinations of the model (their factors as in Pile Cap Design: a combination with a dead load factor other than 1.0) */
 internal static HashSet<string> FactoredCases(string std){HashSet<string> dead;Dictionary<string,string> titles;var combos=PileCap.Combinations(std??"",out dead,out titles);
  return new HashSet<string>(combos.Keys.Where(k=>PileCap.IsFactored(k,combos,dead)));}
 /* keeps the rows of a table (header first) whose case column is in the set */
 internal static string OnlyCases(string table,int caseColumn,HashSet<string> cases){if(cases==null||cases.Count==0||table=="")return table;var lines=table.Replace("\r","").Split('\n');var b=new StringBuilder(lines[0]+"\r\n");
  foreach(var l in lines.Skip(1)){var t=l.Split('\t');if(t.Length>caseColumn&&cases.Contains(t[caseColumn]))b.Append(l).Append("\r\n");}return b.ToString();}
 internal static bool ZUp(string std){try{return RedundancyFactor.ReadModel(std??"").ZUp;}catch(Exception){return false;}}
 /* a command button like the workspace's other buttons */
 internal static Button NewButton(Action click,Func<IWin32Window> owner,string caption){var b=new Button{Text=Command,AutoSize=true};new ToolTip().SetToolTip(b,Tip);
  b.Click+=(s,e)=>{try{click();}catch(Exception ex){AppMessage.Show(owner(),ex.Message,caption,MessageBoxButtons.OK,MessageBoxIcon.Warning);}};return b;}
}
}
