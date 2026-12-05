using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.IO;using System.Linq;using System.Runtime.InteropServices;using System.Text;using System.Text.RegularExpressions;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* The STAAD input made by the app written into the model open in STAAD.Pro (owner, 5 December 2026: "Gawin mo yung dalawa" - load cases and
   combinations, MEMBER OFFSET, FLOOR DIAPHRAGM, DEFINE WIND LOAD, DEFINE UBC LOAD). The model is saved in STAAD.Pro, its .std is read, the block
   of that kind is replaced (or added where STAAD expects it), the change is shown before anything is written, a backup copy of the .std is kept
   beside it, and STAAD.Pro opens the file again. Written blocks carry begin / end comment lines so a later write replaces exactly them. Units:
   the block runs in the units it needs and the model's units in effect there are restated after it. Lines the change would lose (the model's
   own load cases where the app has only a placeholder) stop the write. */
enum StaadBlock {Loads,MemberOffset,FloorDiaphragm,Wind,Ubc}
sealed class StaadMerge {public string Text="";public string Old="";public string New="";public int Line;public bool Added;public readonly List<string> Warnings=new List<string>();}
static class OpenStaadWrite {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal const string Command="Write to STAAD";
 internal const string Tip="Write this input into the model open in STAAD.Pro (OpenSTAAD): it replaces the same block in the model, shows the change first and keeps a backup of the .std.";
 internal static string Name(StaadBlock k){switch(k){case StaadBlock.Loads:return "load cases and combinations";case StaadBlock.MemberOffset:return "MEMBER OFFSET";case StaadBlock.FloorDiaphragm:return "FLOOR DIAPHRAGM";case StaadBlock.Wind:return "DEFINE WIND LOAD";default:return "DEFINE UBC LOAD";}}
 static string Tag(StaadBlock k){return "DTCE Tool Kit: "+Name(k);}
 static string U(string raw){return Regex.Replace((raw??"").Trim(),@"^\d+\.\s+","").ToUpperInvariant();}
 static bool Comment(string u){return u.StartsWith("*");}
 static bool Cont(List<string> l,int i){return i>0&&l[i-1].TrimEnd().EndsWith("-")&&!Comment(U(l[i-1]));}
 static readonly Regex LoadStart=new Regex(@"^LOAD(ING)?\s+(\d+|COMB)",RegexOptions.IgnoreCase);
 static readonly Regex DesignStart=new Regex(@"^(FINISH\b|START\s+(\w+\s+)?DESIGN|START\s+CONCRETE|START\s+STEEL|PARAMETER\b|CODE\b|CHECK\s+CODE|SELECT\b|MEMBER\s+TAKE|STEEL\s+TAKE|TAKE\s*OFF|DESIGN\b|CONCRETE\s+TAKE|END\s+CONCRETE)",RegexOptions.IgnoreCase);
 static readonly Regex Definitions=new Regex(@"^DEFINE\s+(?!MATERIAL|PMEMBER|DAMP|BEAM|GROUP)",RegexOptions.IgnoreCase);
 /* ---------- the merge, without STAAD (tested) ---------- */
 internal static StaadMerge Merge(string std,StaadBlock kind,string block){if(string.IsNullOrWhiteSpace(block))throw new Exception("There is no "+Name(kind)+" to write yet.");
  var l=(std??"").Replace("\r\n","\n").Replace("\r","\n").Split('\n').ToList();if(l.Count>0&&l[l.Count-1]=="")l.RemoveAt(l.Count-1);
  var bl=block.Replace("\r\n","\n").Replace("\r","\n").Split('\n').Select(x=>x.TrimEnd()).Where(x=>!x.StartsWith("* UNIT METER KN set above")).ToList();while(bl.Count>0&&bl[bl.Count-1].Trim()=="")bl.RemoveAt(bl.Count-1);
  var r=new StaadMerge();
  if(kind==StaadBlock.Loads){var ph=bl.Where(x=>Regex.IsMatch(x.Trim(),@"^\*\s*add the .*\bhere\b|^\*\s*add the seismic load of",RegexOptions.IgnoreCase)).ToList();
   if(ph.Count>0)throw new Exception("The app has no loads yet for some load cases ("+string.Join("; ",ph.Select(x=>x.Trim().TrimStart('*').Trim()).Distinct().Take(6))+"). Writing would remove the loads of those cases in the model. Put the dead / live loads in DEFINE REFERENCE LOADS in STAAD.Pro (or complete the inputs), then write again.");}
  if(kind==StaadBlock.MemberOffset){StaadModel m;try{m=RedundancyFactor.ReadModel(std);}catch(Exception){m=null;}
   if(m!=null&&m.Members.Count>0){var bad=new List<int>();foreach(var x in bl){var mm=Regex.Match(U(x),@"^([\d\sTOBY]+?)\s+(START|END)\b");if(mm.Success)bad.AddRange(RedundancyFactor.MemberList(mm.Groups[1].Value).Where(n=>!m.Members.ContainsKey(n)));}
    if(bad.Count>0)throw new Exception("The offsets name members that are not in the model open in STAAD.Pro ("+string.Join(", ",bad.Distinct().Take(8))+"): they were made for another model. Read the model from STAAD again, then write.");}}
  /* the region already in the model: the app's own markers first */
  int b0=-1,b1=-1;string tag=Tag(kind);for(int i=0;i<l.Count;i++){var u=l[i];if(b0<0&&u.Contains(tag)&&u.Contains("<<<"))b0=i;else if(b0>=0&&u.Contains(tag)&&u.Contains(">>>")){b1=i;break;}}
  var remove=new List<int[]>();
  if(b0>=0&&b1>b0)remove.Add(new[]{b0,b1});
  else{b0=-1;
   int loads=LoadsStart(l);
   switch(kind){
    case StaadBlock.Loads:if(loads>=0){int e=LoadsEnd(l,loads);remove.Add(new[]{loads,e-1});}break;
    case StaadBlock.Ubc:remove.AddRange(Blocks(l,u=>Regex.IsMatch(u,@"^DEFINE\s+UBC\s+LOAD"),Ends,loads));break;
    case StaadBlock.Wind:remove.AddRange(Blocks(l,u=>Regex.IsMatch(u,@"^DEFINE\s+WIND\s+LOAD"),Ends,loads));break;
    case StaadBlock.MemberOffset:remove.AddRange(Blocks(l,u=>Regex.IsMatch(u,@"^MEMBER\s+OFFSETS?\b"),(u,i)=>!(Regex.IsMatch(u,@"^[\d\s]")&&Regex.IsMatch(u,@"\b(START|END)\b")),loads));break;
    case StaadBlock.FloorDiaphragm:remove.AddRange(Blocks(l,u=>Regex.IsMatch(u,@"^FLOOR\s+DIAPHRAGM"),(u,i)=>!Regex.IsMatch(u,@"^(DIA\b|BASE\b|CHECK\s+SOFT|\d)"),loads));
     for(int i=0;i<(loads<0?l.Count:loads);i++){var u=U(l[i]);if(Regex.IsMatch(u,@"^(DEPENDENT|SLAVE)\b|^CHECK\s+SOFT\s+STORY")&&!remove.Any(q=>i>=q[0]&&i<=q[1])){int j=i;while(j+1<l.Count&&l[j].TrimEnd().EndsWith("-"))j++;remove.Add(new[]{i,j});i=j;}}break;}}
  remove=remove.OrderBy(q=>q[0]).ToList();
  int at;if(remove.Count>0)at=remove[0][0];else{at=InsertAt(l,kind);r.Added=true;}
  r.Old=string.Join("\r\n",remove.SelectMany(q=>Enumerable.Range(q[0],q[1]-q[0]+1)).Select(i=>l[i]));
  /* the units at the place of the block and the units the block needs */
  string len,force;UnitsAt(l,at,out len,out force);var body=new List<string>(bl);
  if(kind==StaadBlock.Loads||kind==StaadBlock.Wind||kind==StaadBlock.Ubc){
   bool okHere=IsMetre(len)&&force=="KN";bool setsFirst=FirstCommand(body)<body.Count&&Regex.IsMatch(U(body[FirstCommand(body)]),@"^UNIT\b");
   if(!okHere&&!setsFirst)body.Insert(0,"UNIT METER KN");}
  string el,ef;UnitsAt(body,body.Count,out el,out ef);string el2=el??len,ef2=ef??force;
  if((el2!=len||ef2!=force)){if(len!=null&&force!=null)body.Add("UNIT "+len+" "+force);else if(len!=null)body.Add("UNIT "+len);else body.Add("* the model has no UNIT line before this block: the units set here stay in effect after it");}
  body.Insert(0,"* <<< "+tag+" (written "+DateTime.Now.ToString("d MMMM yyyy HH:mm",Ci)+"; replaced by the app on the next write)");body.Add("* >>> "+tag+" end");
  r.New=string.Join("\r\n",body);
  var outL=new List<string>();int k=0;for(int i=0;i<l.Count;i++){if(i==at)outL.AddRange(body);if(k<remove.Count&&i>=remove[k][0]&&i<=remove[k][1]){if(i==remove[k][1])k++;continue;}outL.Add(l[i]);}
  if(at>=l.Count)outL.AddRange(body);
  r.Line=at+1;r.Text=string.Join("\r\n",outL)+"\r\n";Check(r);return r;}
 static int FirstCommand(List<string> l){for(int i=0;i<l.Count;i++){var u=U(l[i]);if(u!=""&&!Comment(u))return i;}return l.Count;}
 /* the first primary load case / combination, outside DEFINE blocks (LOAD R1 of DEFINE REFERENCE LOADS is not one) */
 static int LoadsStart(List<string> l){int tagged=-1;for(int i=0;i<l.Count;i++)if(l[i].Contains(Tag(StaadBlock.Loads))&&l[i].Contains("<<<")){tagged=i;break;}
  for(int i=0;i<l.Count;i++){var u=U(l[i]);if(LoadStart.IsMatch(u)&&!Cont(l,i))return tagged>=0&&tagged<i?tagged:i;}return tagged;}
 /* the end of the analysis part: the design commands or FINISH; LOAD LIST lines and comments just before the design stay with it */
 static int LoadsEnd(List<string> l,int from){int e=l.Count;for(int i=from+1;i<l.Count;i++){if(DesignStart.IsMatch(U(l[i]))&&!Cont(l,i)){e=i;break;}}
  if(e<l.Count&&!Regex.IsMatch(U(l[e]),@"^FINISH"))while(e-1>from){var u=U(l[e-1]);if(u==""||Comment(u)||Regex.IsMatch(u,@"^LOAD\s+LIST\b"))e--;else break;}
  else while(e-1>from&&U(l[e-1])=="")e--;
  return e;}
 /* a DEFINE block ends at the next command that is not part of it */
 static bool Ends(string u,int i){return Regex.IsMatch(u,@"^(DEFINE\b|END\s+DEFINE|LOAD(ING)?\s+(\d|COMB|LIST|R\d)|PERFORM\b|FINISH\b|START\b|SET\b|CUT\s+OFF|FLOOR\s+DIAPHRAGM|PRINT\b|CHANGE\b|UNIT\b|SUPPORTS?\b|MEMBER\s+(OFFSET|PROPERTY|RELEASE|TRUSS|CABLE)|CONSTANTS?\b|SPRING\b|SLAVE\b|DEPENDENT\b|MASTER\b|CHECK\b|ANALYSIS\b|PDELTA\b|MODAL\b|CALCULATE\b|SPECTRUM\b)");}
 static List<int[]> Blocks(List<string> l,Func<string,bool> head,Func<string,int,bool> end,int before){var list=new List<int[]>();int stop=before<0?l.Count:before;
  for(int i=0;i<stop;i++){if(!head(U(l[i]))||Cont(l,i))continue;int j=i+1;while(j<l.Count){var u=U(l[j]);if(u==""||Comment(u)||Cont(l,j)){j++;continue;}if(end(u,j))break;j++;}
   int e=j-1;while(e>i&&(U(l[e])==""||Comment(U(l[e]))))e--;list.Add(new[]{i,e});i=e;}
  return list;}
 /* where a new block goes: MEMBER OFFSET before SUPPORTS; FLOOR DIAPHRAGM after the supports, before the load definitions; DEFINE UBC / WIND LOAD
    just before the first load case (after DEFINE REFERENCE LOADS, which they may use); the loads before the design commands / FINISH */
 static int InsertAt(List<string> l,StaadBlock kind){int loads=LoadsStart(l);int finish=l.Count;for(int i=0;i<l.Count;i++)if(Regex.IsMatch(U(l[i]),@"^FINISH\b")){finish=i;break;}
  int perform=-1;for(int i=0;i<l.Count;i++)if(Regex.IsMatch(U(l[i]),@"^PERFORM\b")){perform=i;break;}int beforeLoads=loads>=0?loads:perform>=0?perform:finish;
  switch(kind){
   case StaadBlock.Loads:{int e=finish;for(int i=0;i<l.Count;i++)if(DesignStart.IsMatch(U(l[i]))){e=i;break;}return e;}
   case StaadBlock.Ubc:case StaadBlock.Wind:return beforeLoads;
   case StaadBlock.FloorDiaphragm:{for(int i=0;i<beforeLoads;i++){var u=U(l[i]);if(Definitions.IsMatch(u)||Regex.IsMatch(u,@"^CUT\s+OFF"))return i;}return beforeLoads;}
   default:{for(int i=0;i<beforeLoads;i++)if(Regex.IsMatch(U(l[i]),@"^SUPPORTS?\b"))return i;for(int i=0;i<beforeLoads;i++){var u=U(l[i]);if(Definitions.IsMatch(u)||Regex.IsMatch(u,@"^FLOOR\s+DIAPHRAGM"))return i;}return beforeLoads;}}}
 /* the length / force units in effect before line n (null: no UNIT line) */
 static readonly HashSet<string> Lengths=new HashSet<string>{"METER","METERS","METRE","METRES","METE","M","MMS","MM","CM","CMS","FEET","FT","FOOT","INCH","INCHES","IN","DME","KM","DM"};
 static readonly HashSet<string> Forces=new HashSet<string>{"KN","KNS","KIP","KIPS","NEWTON","NEWTONS","NEW","N","KG","KGS","MTON","MTONS","POUND","POUNDS","LB","LBS","MNS","DNS","GRAM","GRAMS","KILOGRAM","MN"};
 internal static void UnitsAt(List<string> l,int n,out string length,out string force){length=null;force=null;for(int i=0;i<Math.Min(n,l.Count);i++){var u=U(l[i]);if(!Regex.IsMatch(u,@"^UNITS?\b"))continue;
   foreach(var t in u.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries).Skip(1)){if(Lengths.Contains(t))length=t;else if(Forces.Contains(t))force=t;}}}
 static bool IsMetre(string s){return s=="METER"||s=="METERS"||s=="METRE"||s=="METRES"||s=="METE"||s=="M";}
 /* what the written model refers to must be in it: reference loads, DEFINE UBC LOAD for UBC LOAD cases, the wind TYPEs */
 static void Check(StaadMerge r){var l=r.Text.Replace("\r","").Split('\n').Select(U).ToList();var refs=new HashSet<string>();bool inRef=false;var types=new HashSet<string>();bool inWind=false,ubc=false;
  foreach(var u in l){if(Comment(u))continue;if(Regex.IsMatch(u,@"^DEFINE\s+REFERENCE\s+LOADS?")){inRef=true;continue;}if(Regex.IsMatch(u,@"^END\s+DEFINE\s+REFERENCE")){inRef=false;continue;}
   if(inRef){var m=Regex.Match(u,@"^LOAD\s+(R\d+)\b");if(m.Success)refs.Add(m.Groups[1].Value);}
   if(Regex.IsMatch(u,@"^DEFINE\s+UBC\s+LOAD"))ubc=true;
   if(Regex.IsMatch(u,@"^DEFINE\s+WIND\s+LOAD")){inWind=true;continue;}if(inWind){var t=Regex.Match(u,@"^TYPE\s+(\d+)");if(t.Success){types.Add(t.Groups[1].Value);continue;}if(Ends(u,0))inWind=false;}}
  var used=new HashSet<string>();bool ubcUsed=false;var wantTypes=new HashSet<string>();bool afterRef=false;
  foreach(var u in l){if(Comment(u))continue;if(Regex.IsMatch(u,@"^REFERENCE\s+LOADS?\b")){afterRef=true;foreach(Match m in Regex.Matches(u,@"\bR\d+\b"))used.Add(m.Value);continue;}
   if(afterRef&&Regex.IsMatch(u,@"^R\d+\b")){foreach(Match m in Regex.Matches(u,@"\bR\d+\b"))used.Add(m.Value);continue;}afterRef=false;
   if(Regex.IsMatch(u,@"^UBC\s+LOAD\b"))ubcUsed=true;var w=Regex.Match(u,@"^WIND\s+LOAD\b.*\bTYPE\s+(\d+)");if(w.Success)wantTypes.Add(w.Groups[1].Value);}
  var miss=used.Where(x=>!refs.Contains(x)).OrderBy(x=>x).ToList();if(miss.Count>0)r.Warnings.Add("Reference loads used but not defined in DEFINE REFERENCE LOADS: "+string.Join(", ",miss)+".");
  if(ubcUsed&&!ubc)r.Warnings.Add("The load cases use UBC LOAD but the model has no DEFINE UBC LOAD: write it from the Earthquake sheet too.");
  var mt=wantTypes.Where(x=>!types.Contains(x)).OrderBy(x=>int.Parse(x,Ci)).ToList();if(mt.Count>0)r.Warnings.Add("WIND LOAD uses TYPE "+string.Join(", ",mt)+" which DEFINE WIND LOAD does not have: write it from the Wind sheet too.");}
 /* ---------- writing through OpenSTAAD ---------- */
 internal static Button NewButton(Func<string> text,StaadBlock kind,Func<IWin32Window> owner,string caption){var b=new Button{Text=Command,AutoSize=true};new ToolTip().SetToolTip(b,Tip);
  b.Click+=(s,e)=>{try{Write(owner(),caption,kind,text());}catch(Exception ex){AppMessage.Show(owner(),ex.Message,caption,MessageBoxButtons.OK,MessageBoxIcon.Warning);}};return b;}
 internal static void Write(IWin32Window owner,string caption,StaadBlock kind,string block){if(string.IsNullOrWhiteSpace(block))throw new Exception("There is no "+Name(kind)+" to write yet.");
  object os;try{os=Marshal.GetActiveObject("StaadPro.OpenSTAAD");}catch(Exception){throw new Exception("STAAD.Pro is not open. Open the model in STAAD.Pro, then try again.");}
  try{string path=OpenStaadLink.ModelPath(os);if(path==""||!File.Exists(path))throw new Exception("No saved model is open in STAAD.Pro. Open (or save) the model in STAAD.Pro, then try again.");
   bool saved=Try(os,"SaveModel",new object[]{1})||Try(os,"SaveModel",new object[]{true})||Try(os,"SaveModel",new object[0]);
   Encoding enc;string std;using(var rd=new StreamReader(path,Encoding.Default,true)){std=rd.ReadToEnd();enc=rd.CurrentEncoding;}
   var r=Merge(std,kind,block);
   if(!Preview(owner,caption,kind,path,r,saved))return;
   string backup=Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+".dtce-backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",Ci)+Path.GetExtension(path));File.Copy(path,backup,false);
   bool closed=Try(os,"CloseSTAADFile",new object[0]);
   try{File.WriteAllText(path,r.Text,enc);}catch(Exception ex){if(closed)Try(os,"OpenSTAADFile",new object[]{path});throw new Exception("The model file could not be written ("+ex.Message+"). Nothing was changed; the backup is "+Path.GetFileName(backup)+".");}
   bool opened=Try(os,"OpenSTAADFile",new object[]{path});
   AppMessage.Show(owner,Name(kind)+" written to "+Path.GetFileName(path)+".\nBackup of the model before the change: "+Path.GetFileName(backup)+"."+
    (opened?"\nSTAAD.Pro opened the model again: run the analysis there.":"\nSTAAD.Pro did not reload the model: close it in STAAD.Pro without saving and open it again, then run the analysis."),caption,MessageBoxButtons.OK,MessageBoxIcon.Information);
  }finally{try{Marshal.ReleaseComObject(os);}catch(Exception){}}}
 static bool Try(object os,string name,object[] args){try{OpenStaadLink.Call(os,name,args,false);return true;}catch(Exception){return false;}}
 /* the change shown before it is written */
 internal static string Summary(StaadBlock kind,string path,StaadMerge r,bool saved){var b=new StringBuilder();b.Append("Model: ").Append(path).Append("\r\n");
  if(!saved)b.Append("STAAD.Pro did not save the model first: changes not saved in STAAD.Pro are not in this file.\r\n");
  b.Append(r.Added?"Adds "+Name(kind)+" at line "+r.Line+" (the model has none yet).":"Replaces "+Name(kind)+" from line "+r.Line+" ("+r.Old.Replace("\r","").Split('\n').Length+" lines).").Append("\r\n");
  b.Append("A backup copy of the .std is kept beside it.\r\n");foreach(var w in r.Warnings)b.Append("Note: ").Append(w).Append("\r\n");
  b.Append("\r\n---- NEW ----\r\n").Append(r.New).Append("\r\n");if(!r.Added)b.Append("\r\n---- REMOVED ----\r\n").Append(r.Old).Append("\r\n");return b.ToString();}
 static bool Preview(IWin32Window owner,string caption,StaadBlock kind,string path,StaadMerge r,bool saved){
  using(var f=new Form{Text=caption+" - "+Command,Width=900,Height=640,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,ShowInTaskbar=false,BackColor=Color.White}){
   var box=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Font=new Font(FontFamily.GenericMonospace,9f),MaxLength=0,Text=Summary(kind,path,r,saved),BackColor=Color.White};
   var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,FlowDirection=FlowDirection.RightToLeft,AutoSize=true,Padding=new Padding(8)};
   var ok=new Button{Text=Command,AutoSize=true,DialogResult=DialogResult.OK};var no=new Button{Text="Cancel",AutoSize=true,DialogResult=DialogResult.Cancel};bar.Controls.Add(no);bar.Controls.Add(ok);
   f.Controls.Add(box);f.Controls.Add(bar);f.AcceptButton=ok;f.CancelButton=no;try{PowTheme.Apply(f);}catch(Exception){}
   return f.ShowDialog(owner)==DialogResult.OK;}}
}
}
