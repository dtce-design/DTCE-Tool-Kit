using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* v16.10.0 (owner, 13 December 2026: "SA FORMATTER, PWEDE NA BA MAG INSERT OR MAGLOAD NG MULTIPLE DXF, TAPOS PER FLOOR MAY KANYA KANYANG
   BEAM ID, GANON DIN SA SLAB?"; "GANON DIN SA LAYOUT, PAPALITAN YUNG SLAB MARK"): the Beam and Slab Formatters take the schedules and
   layouts of several floors at once. Each floor is one row with its own prefix (2B, 3B ... / 2S, 3S ...) and floor title, so every floor
   has its own marks; a layout is paired with its schedule by the level in the titles ("LEVEL : 12.6 M" / "PLAN AT 12.6 M"), else by the
   file name. Export all writes one DXF per floor in a chosen folder: the layout with the new marks and the schedule beside it, or the
   schedule alone when the floor has no layout. */
enum FloorKind {Beam,Slab}
sealed class FloorJob {public string Schedule,Layout,Prefix,Floor,Level,Note="";}
static class FloorBatch {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string TextOf(Entity e){return SlabFormatter.Plain(e).Replace("%%U","").Replace("%%u","");}
 /* the level of a drawing from its titles: "LEVEL : 12.6 M", "PLAN AT 12.6 M", "EL. 12.60" */
 internal static string Level(Dxf d){foreach(var e in d.ModelEntities().Where(e=>e.Type=="TEXT"||e.Type=="MTEXT")){string t=TextOf(e).ToUpperInvariant();
   var m=Regex.Match(t,@"(?:LEVEL\s*:?|PLAN\s+AT|EL\.?|ELEV(?:ATION)?\.?)\s*(-?\d+(?:\.\d+)?)\s*M?\b");
   double v;if(m.Success&&double.TryParse(m.Groups[1].Value,NumberStyles.Float,Ci,out v))return v.ToString("0.###",Ci);}
  return null;}
 /* the file name without the words that say which drawing it is */
 internal static string Stem(string path){string s=Path.GetFileNameWithoutExtension(path??"").ToUpperInvariant();s=Regex.Replace(s,@"[_\-\.\s]+"," ");
  s=Regex.Replace(s,@"\b(LAYOUT|SCHEDULE|SCHED|PLAN|FRAMING|BEAMS?|SLABS?|RCDC|REVISED|DRAWING|DWG|OF)\b"," ");return Regex.Replace(s,@"\s+"," ").Trim();}
 /* the floor from the name: G, 2, 3 ..., RD (roof deck), R (roof), UR (upper roof); null when the name does not say */
 internal static string Code(string stem){string s=" "+(stem??"").ToUpperInvariant()+" ";
  if(Regex.IsMatch(s,@"\bUPPER\s*ROOF\b|\bURF?\b"))return "UR";if(Regex.IsMatch(s,@"\bROOF\s*DECK\b|\bRD\b"))return "RD";if(Regex.IsMatch(s,@"\bROOF\b|\bRF\b"))return "R";
  if(Regex.IsMatch(s,@"\bGROUND\b|\bGF\b|\bG\b"))return "G";
  string[] words={"FIRST","SECOND","THIRD","FOURTH","FIFTH","SIXTH","SEVENTH","EIGHTH","NINTH","TENTH"};for(int i=0;i<words.Length;i++)if(s.Contains(" "+words[i]+" "))return (i+1).ToString(Ci);
  var m=Regex.Match(s,@"\b(\d{1,2})\s*(?:ST|ND|RD|TH|F|FL|FLR|FLOOR)?\b");return m.Success?int.Parse(m.Groups[1].Value,Ci).ToString(Ci):null;}
 internal static string PrefixFor(FloorKind k,string code){if(code==null)return null;string b=k==FloorKind.Beam?"B":"S";
  if(code=="G")return "G"+b;if(code=="R")return "RF"+b;if(code=="UR")return "URF"+b;if(code=="RD")return "RD"+b;return code+b;}
 internal static string FloorFor(string code){if(code==null)return null;if(code=="G")return "GROUND FLOOR";if(code=="R")return "ROOF FLOOR";if(code=="UR")return "UPPER ROOF FLOOR";if(code=="RD")return "ROOF DECK";return Engine.FloorFor(code+"B");}
 internal static bool ValidPrefix(FloorKind k,string p){p=(p??"").Trim().ToUpperInvariant();return k==FloorKind.Beam?Engine.ValidPrefix(p):Regex.IsMatch(p,@"^[A-Z0-9]*S$")&&p.Length<=12;}
 /* a schedule of this kind, else null (with the reason) */
 static bool IsSchedule(FloorKind k,string path,out string why){why=null;try{if(k==FloorKind.Beam)Engine.Analyze(path);else SlabScheduleReader.Read(File.ReadAllText(path));return true;}catch(Exception x){why=x.Message;return false;}}
 /* v16.10.8 (owner, 14 December 2026: "PER FLOOR ANG PAG INSERT PARA MA EDIT YUNG PREFIX"; "HUWAG NG HIWALAY NA UPLOAD NG LAYOUT AT
    SCHEDULE"): one pick holds the schedule and the layout of one floor; the schedule is the file the schedule reader accepts, the other
    DXF with text is the layout (none = schedule only). */
 internal static void Split(FloorKind k,IList<string> paths,out string schedule,out string layout){schedule=null;layout=null;
  if(paths==null||paths.Count==0)throw new Exception("Choose the schedule DXF of the floor (and its layout DXF).");
  if(paths.Count>2)throw new Exception("Choose the files of one floor only: its schedule DXF and its layout DXF.");
  string why=null;foreach(var p in paths){if(schedule!=null)break;string w;if(IsSchedule(k,p,out w))schedule=p;else if(why==null)why=w;}
  if(schedule==null)throw new Exception("None of the chosen files is a"+(k==FloorKind.Beam?" beam":" slab")+" schedule DXF."+(why!=null?" "+why:""));
  foreach(var p in paths){if(p==schedule)continue;Dxf d;try{d=Dxf.Read(p);}catch(Exception x){throw new Exception(Path.GetFileName(p)+": "+x.Message);}
   if(!d.ModelEntities().Any(e=>e.Type=="TEXT"||e.Type=="MTEXT"))throw new Exception(Path.GetFileName(p)+": the layout DXF has no text.");layout=p;}}
 /* one floor from its schedule and layout, with its prefix and floor title */
 internal static FloorJob AddFloor(FloorKind k,IList<string> paths,List<FloorJob> jobs){string schedule,layout;Split(k,paths,out schedule,out layout);
  if(jobs.Any(j=>Same(j.Schedule,schedule)))throw new Exception(Path.GetFileName(schedule)+" is already a floor.");
  var notes=new List<string>();var before=new HashSet<FloorJob>(jobs);Classify(k,new[]{schedule},jobs,notes);var job=jobs.First(j=>!before.Contains(j));job.Layout=layout;return job;}
 /* the files chosen: schedules become floors, the other DXFs with text are layouts paired by level, then by name */
 internal static List<FloorJob> Classify(FloorKind k,IEnumerable<string> paths,List<FloorJob> existing,List<string> notes){
  var jobs=existing??new List<FloorJob>();var layouts=new List<string>();var before=new HashSet<FloorJob>(jobs);
  foreach(var p in paths.Distinct(StringComparer.OrdinalIgnoreCase)){if(jobs.Any(j=>Same(j.Schedule,p)||Same(j.Layout,p)))continue;string why;
   if(IsSchedule(k,p,out why)){Dxf d=null;try{d=Dxf.Read(p);}catch(Exception){}string code=Code(Stem(p));var job=new FloorJob{Schedule=p,Level=d==null?null:Level(d)};
    if(k==FloorKind.Beam&&code==null){try{var a=Engine.Analyze(p);job.Prefix=a.Prefix;job.Floor=a.Floor;}catch(Exception){}}
    job.Prefix=job.Prefix??PrefixFor(k,code);job.Floor=job.Floor??FloorFor(code);jobs.Add(job);continue;}
   try{var d=Dxf.Read(p);if(d.ModelEntities().Any(e=>e.Type=="TEXT"||e.Type=="MTEXT"))layouts.Add(p);else notes.Add(Path.GetFileName(p)+": no text, not a schedule or a layout.");}
   catch(Exception x){notes.Add(Path.GetFileName(p)+": "+x.Message);}}
  foreach(var l in layouts){string level=null;try{level=Level(Dxf.Read(l));}catch(Exception){}
   var free=jobs.Where(j=>j.Layout==null).ToList();
   var match=level!=null?free.Where(j=>j.Level==level).ToList():new List<FloorJob>();
   if(match.Count!=1){string stem=Stem(l);match=free.Where(j=>Stem(j.Schedule)==stem&&stem!="").ToList();}
   if(match.Count==1)match[0].Layout=l;else notes.Add(Path.GetFileName(l)+": layout not paired"+(level!=null?" (level "+level+" m)":"")+"; choose it with Layout for the floor.");}
  /* floors without a name: numbered by level */
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var j in jobs.Where(before.Contains))if(!string.IsNullOrEmpty(j.Prefix))seen.Add(j.Prefix);
  /* a new floor whose prefix another floor already has (RCDC schedules of every floor may start with the same B) is numbered below */
  foreach(var j in jobs.Where(j=>!before.Contains(j)).OrderBy(j=>D(j.Level)))if(!string.IsNullOrEmpty(j.Prefix)&&!seen.Add(j.Prefix)){j.Prefix=null;j.Floor=null;}
  int n=2;foreach(var j in jobs.Where(j=>string.IsNullOrEmpty(j.Prefix)).OrderBy(j=>D(j.Level)).ToList()){while(jobs.Any(o=>string.Equals(o.Prefix,PrefixFor(k,n.ToString(Ci)),StringComparison.OrdinalIgnoreCase)))n++;
   j.Prefix=PrefixFor(k,n.ToString(Ci));j.Floor=j.Floor??FloorFor(n.ToString(Ci));n++;}
  jobs.Sort((a,b)=>D(a.Level).CompareTo(D(b.Level)));return jobs;}
 static double D(string s){double v;return double.TryParse(s??"",NumberStyles.Float,Ci,out v)?v:double.MaxValue;}
 static bool Same(string a,string b){return a!=null&&b!=null&&string.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);}
 /* each floor its own prefix and a floor title */
 internal static void Check(FloorKind k,List<FloorJob> jobs){if(jobs.Count==0)throw new Exception("Add the schedule DXF of each floor first.");
  foreach(var j in jobs){if(!ValidPrefix(k,j.Prefix))throw new Exception(Path.GetFileName(j.Schedule)+": the prefix must be like "+(k==FloorKind.Beam?"2B, 3B, RFB":"2S, 3S, RFS")+".");
   if(string.IsNullOrWhiteSpace(j.Floor)||j.Floor.IndexOfAny(new[]{'{','}','\\','\r','\n'})>=0)throw new Exception(Path.GetFileName(j.Schedule)+": enter the floor title.");}
  var twice=jobs.GroupBy(j=>j.Prefix.Trim().ToUpperInvariant()).FirstOrDefault(g=>g.Count()>1);if(twice!=null)throw new Exception("Each floor needs its own prefix: "+twice.Key+" is used "+twice.Count()+" times.");}
 internal static string FileName(FloorKind k,FloorJob j){string name=j.Prefix.Trim().ToUpperInvariant()+" "+(k==FloorKind.Beam?"Beam":"Slab")+(j.Layout!=null?" Layout and Schedule":" Schedule")+" - Revised.dxf";
  return string.Concat(name.Split(Path.GetInvalidFileNameChars()));}
 /* slab layout: each original slab mark of a group -> the group's new mark */
 internal static Dictionary<string,string> SlabMap(SlabFormatResult r){var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var g in r.Groups)foreach(var s in g.Source){string key=Regex.Replace(s.Mark??"",@"\s+","").ToUpperInvariant();if(key!=""&&!map.ContainsKey(key))map[key]=g.Mark;}return map;}
 internal static SlabFormatResult BuildSlab(string raw,string prefix,string floor,bool merge,bool aci){var built=SlabFormatter.Build(raw,prefix,floor,merge);if(aci)built.Drawing=AciSlabSchedule.Build(built,floor);return built;}
 /* the slab layout with the new marks and the schedule beside it: the schedule is written and read back first */
 internal static LayoutMarkResult CombineSlab(SlabFormatResult r,string layout){string temp=Path.Combine(Path.GetTempPath(),"dtce-slab-"+Guid.NewGuid().ToString("N")+".dxf");
  try{SlabFormatter.Export(r,temp);return LayoutMarks.Build(Dxf.Read(layout),Dxf.Read(temp),SlabMap(r),"SLAB",r.Groups.Select(g=>g.Mark).ToList());}finally{try{if(File.Exists(temp))File.Delete(temp);}catch(Exception){}}}
 /* writes a combined drawing safely (temp file, read back, copy) */
 internal static void WriteChecked(Dxf d,string target){string temp=Path.Combine(Path.GetDirectoryName(target),"."+Guid.NewGuid().ToString("N")+".dxf");
  try{d.Write(temp);Dxf.Read(temp);File.Copy(temp,target,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
 /* one floor: returns the line for the summary */
 internal static string ExportOne(FloorKind k,FloorJob j,string folder,bool merge,bool aci){string target=Path.Combine(folder,FileName(k,j));
  if(Same(target,j.Schedule)||Same(target,j.Layout))throw new Exception("The output would replace a source DXF. Choose another folder.");
  string prefix=j.Prefix.Trim().ToUpperInvariant(),floor=j.Floor.Trim().ToUpperInvariant();
  if(k==FloorKind.Beam){var a=Engine.Analyze(j.Schedule);var r=Engine.Build(a,new Settings{Prefix=prefix,Floor=floor,Merge=merge});if(aci)r.Drawing=AciBeamSchedule.Build(r,floor);
   if(j.Layout==null){Engine.Export(r,target);return prefix+": "+r.Rows.Count+" beam marks, schedule only -> "+Path.GetFileName(target);}
   var c=LayoutMarks.Build(Dxf.Read(j.Layout),r.Drawing,LayoutMarks.Map(r.Rows));if(c.Replaced==0)throw new Exception("No beam number of the layout matches the schedule. Check that they are of the same floor.");
   WriteChecked(c.Drawing,target);return prefix+": "+r.Rows.Count+" beam marks, "+c.Replaced+" layout labels changed"+(c.Unmatched.Count>0?" (not in the schedule: "+string.Join(", ",c.Unmatched)+")":"")+" -> "+Path.GetFileName(target);}
  var s=BuildSlab(File.ReadAllText(j.Schedule),prefix,floor,merge,aci);
  if(j.Layout==null){SlabFormatter.Export(s,target);return prefix+": "+s.Groups.Count+" slab marks, schedule only -> "+Path.GetFileName(target);}
  var cs=CombineSlab(s,j.Layout);if(cs.Replaced==0)throw new Exception("No slab mark of the layout matches the schedule. Check that they are of the same floor.");
  WriteChecked(cs.Drawing,target);return prefix+": "+s.Groups.Count+" slab marks, "+cs.Replaced+" layout labels changed"+(cs.Unmatched.Count>0?" (not in the schedule: "+string.Join(", ",cs.Unmatched)+")":"")+" -> "+Path.GetFileName(target);}
}
/* the window: one row per floor */
sealed class FloorBatchForm:Form {
 readonly FloorKind kind;readonly bool merge,aci;readonly List<FloorJob> jobs=new List<FloorJob>();
 readonly DataGridView grid=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label status=new Label{Dock=DockStyle.Bottom,Height=34,Padding=new Padding(16,8,8,0)};
 internal FloorBatchForm(FloorKind kind,bool merge,bool aci){this.kind=kind;this.merge=merge;this.aci=aci;AppBrand.Apply(this);
  string what=kind==FloorKind.Beam?"Beam":"Slab";Text="Multiple floors - "+what+" Schedule Formatter | DTCE Tool Kit";Size=new Size(1180,620);MinimumSize=new Size(900,420);StartPosition=FormStartPosition.CenterParent;
  var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(8)};
  /* v16.10.8: one floor at a time - its schedule and layout in one pick, then its prefix is edited */
  var add=new Button{Text="Add floor (schedule + layout)…",AutoSize=true};add.Click+=(s,e)=>AddFloor();
  var change=new Button{Text="Change files of the floor…",AutoSize=true};change.Click+=(s,e)=>ChangeFiles();
  var remove=new Button{Text="Remove floor",AutoSize=true};remove.Click+=(s,e)=>{var j=Current();if(j!=null){jobs.Remove(j);Fill();}};
  var export=new Button{Text="Export all floors…",AutoSize=true};export.Click+=(s,e)=>ExportAll();
  tools.Controls.AddRange(new Control[]{add,change,remove,export});
  var note=new Label{Dock=DockStyle.Top,Height=44,Padding=new Padding(12,6,12,0),Text="Add one floor at a time: choose its schedule DXF and its layout DXF together (Ctrl+click), then type its prefix ("+(kind==FloorKind.Beam?"2B, 3B, RFB":"2S, 3S, RFS")+") and floor title in the table. Export writes one DXF per floor."};
  grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Schedule",HeaderText="Schedule DXF",ReadOnly=true,FillWeight=26});
  grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Layout",HeaderText="Layout DXF",ReadOnly=true,FillWeight=26});
  grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Level",HeaderText="Level (m)",ReadOnly=true,FillWeight=8});
  grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Prefix",HeaderText="Prefix",FillWeight=9});
  grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Floor",HeaderText="Floor title",FillWeight=18});
  grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Result",HeaderText="Result",ReadOnly=true,FillWeight=24});
  grid.CellEndEdit+=(s,e)=>{if(e.RowIndex<0||e.RowIndex>=jobs.Count)return;string v=Convert.ToString(grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value).Trim().ToUpperInvariant();
   if(e.ColumnIndex==3)jobs[e.RowIndex].Prefix=v;else if(e.ColumnIndex==4)jobs[e.RowIndex].Floor=v;grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value=v;};
  Controls.Add(grid);Controls.Add(note);Controls.Add(tools);Controls.Add(status);status.Text="Add floor: choose the schedule and layout DXF of one floor.";PowTheme.Apply(this);}
 FloorJob Current(){return grid.CurrentRow!=null&&grid.CurrentRow.Index<jobs.Count?jobs[grid.CurrentRow.Index]:null;}
 void Fill(){grid.Rows.Clear();foreach(var j in jobs)grid.Rows.Add(Path.GetFileName(j.Schedule),j.Layout==null?"(none - schedule only)":Path.GetFileName(j.Layout),j.Level??"",j.Prefix,j.Floor,j.Note);}
 internal void AddPaths(IEnumerable<string> paths){var job=FloorBatch.AddFloor(kind,paths.ToList(),jobs);Fill();EditPrefix(job);}
 string[] PickFiles(string title){using(var d=new OpenFileDialog{Title=title,Filter="AutoCAD DXF (*.dxf)|*.dxf",Multiselect=true,CheckFileExists=true})return d.ShowDialog(this)==DialogResult.OK?d.FileNames:null;}
 void AddFloor(){var files=PickFiles("Floor: choose its schedule DXF and its layout DXF (Ctrl+click both)");if(files==null)return;
  Cursor=Cursors.WaitCursor;try{AddPaths(files);}catch(Exception x){AppMessage.Show(this,x.Message,"Floor not added",MessageBoxButtons.OK,MessageBoxIcon.Warning);}finally{Cursor=Cursors.Default;}}
 void ChangeFiles(){var j=Current();if(j==null)return;var files=PickFiles("Floor "+j.Prefix+": choose its schedule DXF and its layout DXF (Ctrl+click both)");if(files==null)return;
  try{string schedule,layout;FloorBatch.Split(kind,files,out schedule,out layout);j.Schedule=schedule;j.Layout=layout;j.Note="";Fill();EditPrefix(j);}catch(Exception x){AppMessage.Show(this,x.Message,"Files not changed",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 /* the prefix cell of the floor, ready to type */
 void EditPrefix(FloorJob j){int i=jobs.IndexOf(j);if(i<0)return;grid.CurrentCell=grid.Rows[i].Cells[3];grid.BeginEdit(true);
  status.Text=jobs.Count+" floors, "+jobs.Count(x=>x.Layout!=null)+" with layouts. Type the prefix and floor title of "+Path.GetFileName(j.Schedule)+(j.Layout==null?" (no layout - schedule only).":".");}
 void ExportAll(){grid.EndEdit();if(!AccessCodes.CanUseApp(kind==FloorKind.Beam?1:ProgramAccess.SlabFormatter)){AppMessage.Show(this,"Access code required.","Export");return;}
  try{FloorBatch.Check(kind,jobs);}catch(Exception x){AppMessage.Show(this,x.Message,"Export",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
  using(var d=new FolderBrowserDialog{Description="Folder for the revised DXF of each floor"}){if(d.ShowDialog(this)!=DialogResult.OK)return;
   var lines=new List<string>();int ok=0;Cursor=Cursors.WaitCursor;
   try{foreach(var j in jobs){try{j.Note=FloorBatch.ExportOne(kind,j,d.SelectedPath,merge,aci);ok++;}catch(Exception x){j.Note="Not exported: "+x.Message;}lines.Add(j.Note);}}finally{Cursor=Cursors.Default;}
   Fill();status.Text=ok+" of "+jobs.Count+" floors exported to "+d.SelectedPath;
   AppMessage.Show(this,string.Join("\n",lines)+"\n\n"+d.SelectedPath,ok==jobs.Count?"Export complete":"Export finished with problems",MessageBoxButtons.OK,ok==jobs.Count?MessageBoxIcon.Information:MessageBoxIcon.Warning);}}
}
}
