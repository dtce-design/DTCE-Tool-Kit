using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Threading.Tasks;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* a workspace that saves into the project file */
interface IProjectWorkspace {
 /* the part of the project file: boq, pow, bbs, lengths, design:loads, design:<sheet> */
 string ProjectKind{get;}
 string WorkspaceName{get;}
 /* false while the workspace has nothing to save (e.g. no beam schedule loaded) */
 bool CanSaveToProject{get;}
 /* changes since the last save or open */
 bool ProjectDirty{get;}
 /* writes the workspace to its working copy of the project file; it saves there from now on */
 Task SaveToProject(string path);
}
/* "Save project" (owner, 27 November 2026: "mas ayusin yung buttons para di nakakalito lalo na yung pagsave magoopen ako ng multiple design
   loads pow etc tapos pano isasave sa isang file na lang"): one command - the Workspaces window, Ctrl+S or "Save project" in any workspace -
   saves every open workspace into the one project file (*.dtce), asking for the file only the first time. Saving one workspace as a
   separate file stays in each workspace's own menu. */
/* switching to another project (owner, 29 November 2026: "pero new project kagad nang may values"): the open workspaces of the last project are
   saved if wanted and closed, so the new project starts with empty sheets and opens only its own files */
static class ProjectSwitch {
 internal static Func<Control,bool> Leaving;
 /* true = go on; false = cancelled. keep: the control asking (its window stays open) */
 internal static bool Leave(Control keep,ProjectInformation to){try{var from=ProjectInfoStore.Read();string a=ProjectLibrary.Key(from).Trim(),b=ProjectLibrary.Key(to).Trim();if(a.Length==0||a==b)return true;var f=Leaving;return f==null||f(keep);}catch(Exception){return true;}}
}
static class ProjectSave {
 static readonly List<WeakReference> open=new List<WeakReference>();
 internal static bool Saving{get;private set;}
 internal static void Track(IProjectWorkspace w){open.Add(new WeakReference(w));var c=w as Control;if(c!=null)c.Disposed+=(s,e)=>open.RemoveAll(r=>!r.IsAlive||ReferenceEquals(r.Target,w));}
 internal static List<IProjectWorkspace> Open(){open.RemoveAll(r=>!r.IsAlive);return open.Select(r=>r.Target as IProjectWorkspace).Where(w=>{var c=w as Control;return w!=null&&(c==null||!c.IsDisposed);}).ToList();}
 internal static bool AnyDirty(){foreach(var w in Open())try{if(w.CanSaveToProject&&w.ProjectDirty)return true;}catch(Exception){}return false;}
 internal static List<string> DirtyNames(){var list=new List<string>();foreach(var w in Open())try{if(w.CanSaveToProject&&w.ProjectDirty&&!list.Contains(w.WorkspaceName))list.Add(w.WorkspaceName);}catch(Exception){}return list;}
 /* a project file needs the Project Information; without it Ctrl+S saves the workspace alone, as before */
 /* no Project Information workspace any more (owner, 29 November 2026: "alisin na yung project information ... kapag mag save ng bago saka na lang
    tatanungin yung project name etc."): Save project always saves the project file, asking for the project details the first time */
 internal static bool HasProject{get{return true;}}
 /* the project details are complete (a project is open or was saved) */
 internal static bool HasDetails{get{try{var p=ProjectInfoStore.Read();return p!=null&&p.Complete;}catch(Exception){return false;}}}
 /* the project details as a dialog; true when they are complete afterwards */
 internal static bool AskDetails(IWin32Window owner){try{ProjectInformationForm.AsDetails=true;using(var f=new ProjectInformationForm()){f.Text="Project details";f.StartPosition=FormStartPosition.CenterParent;f.ShowDialog(owner);}}catch(Exception ex){AppMessage.Show(owner,ex.Message,"Project details",MessageBoxButtons.OK,MessageBoxIcon.Information);}finally{ProjectInformationForm.AsDetails=false;}
  try{var p=ProjectInfoStore.Read();return p!=null&&p.Complete;}catch(Exception){return false;}}
 /* saves every open workspace into the project file; returns the message to show (empty when cancelled) */
 internal static async Task<string> SaveAll(IWin32Window owner){if(Saving)return "";var ws=Open().Where(w=>{try{return w.CanSaveToProject;}catch(Exception){return false;}}).ToList();
  if(ws.Count==0)return "Nothing to save yet: open a workspace and enter its data first.";
  if(ProjectPackage.PathFor(ws[0].ProjectKind,owner)==null)return "";
  /* the POW BACKUP follows the Bill of Quantities before the unchanged workspaces are skipped (owner, 1 December 2026: "paki check yung automatic sync") */
  foreach(var pow in Open().OfType<PowWorkbookForm>().ToList())try{pow.SyncFromBoq();}catch(Exception){}
  Saving=true;SaveToast.Begin(owner);/* spinner while the workspaces are written (owner, 1 December 2026) */var names=new List<string>();var kept=new List<string>();var failed=new List<string>();var done=new HashSet<string>();
  try{foreach(var w in ws){if(!done.Add(w.ProjectKind))continue;try{string path=ProjectPackage.PathFor(w.ProjectKind,owner);if(path==null)continue;/* a workspace with no change keeps its saved part (an empty one opened again never overwrites it; owner, 1 December 2026) */if(!w.ProjectDirty&&File.Exists(path)){kept.Add(w.WorkspaceName);continue;}await w.SaveToProject(path);names.Add(w.WorkspaceName);}catch(Exception ex){failed.Add(w.WorkspaceName+": "+ex.Message);}}}
  finally{Saving=false;SaveToast.EndBusy();}
  try{ProjectPackage.Pack();}catch(Exception ex){failed.Add("project file: "+ex.Message);}
  string file=ProjectPackage.CurrentPath==null?"":Path.GetFileName(ProjectPackage.CurrentPath);
  return (names.Count>0?"Project saved in "+file+": "+string.Join(", ",names)+".":kept.Count>0?"Project saved in "+file+" (no changes since the last save).":"")+(failed.Count>0?" Not saved - "+string.Join("; ",failed):"");}
 /* "Project details" of the Workspaces window (owner, 30 November 2026: "pagsave ko ng save project information, pipiliin kung saan ko ito
    isasave"): after the details are saved, a project without its file asks where to save the .dtce; the open workspaces are saved in it */
 /* "Project details" edits the details only (owner, 2 December 2026: "pwede iedit if may existing"); the open project file takes them at once, a project
    without a file gets them when it is saved */
 internal static Task<string> DetailsAndFile(IWin32Window owner){ProjectInformationForm.LastSaved=false;AskDetails(owner);if(!ProjectInformationForm.LastSaved)return Task.FromResult("");
  return Task.FromResult(ProjectPackage.HasFileQuiet?"Project details saved in "+Path.GetFileName(ProjectPackage.CurrentPath)+".":"Project details saved. Save project asks where to save the project file.");}
 /* the project details with "Save to" (the first save and Save project as…): filled in and editable; path = the chosen .dtce */
 internal static bool AskDetailsAndFile(IWin32Window owner,out string path){path=null;string cur=ProjectPackage.HasFileQuiet?ProjectPackage.CurrentPath:null;ProjectInformation p=null;try{p=ProjectInfoStore.Read();}catch(Exception){}
  string sug=cur!=null?Path.Combine(Path.GetDirectoryName(cur),Path.GetFileNameWithoutExtension(cur)+" (copy).dtce"):ProjectFileMenu.Suggested(p==null?"":p.Name);
  try{ProjectInformationForm.AsDetails=true;ProjectInformationForm.FileMode=sug;ProjectInformationForm.ChosenPath=null;using(var f=new ProjectInformationForm()){f.Text=cur!=null?"Save project as":"Save project";f.StartPosition=FormStartPosition.CenterParent;f.ShowDialog(owner);}}
  catch(Exception ex){AppMessage.Show(owner,ex.Message,"Save project",MessageBoxButtons.OK,MessageBoxIcon.Information);}finally{ProjectInformationForm.AsDetails=false;ProjectInformationForm.FileMode=null;}
  path=ProjectInformationForm.ChosenPath;ProjectInformationForm.ChosenPath=null;return path!=null&&HasDetails;}
 /* Save project as…: details and the new file, then every workspace saved into it */
 internal static async Task<string> SaveAs(IWin32Window owner){if(Saving)return "";string path;if(!AskDetailsAndFile(owner,out path))return "";
  if(ProjectPackage.HasFileQuiet)ProjectPackage.MoveTo(path);else ProjectPackage.New(path);string msg=await SaveAll(owner);return msg==""||msg.StartsWith("Nothing to save")?"Project saved: "+Path.GetFileName(path):msg;}
 /* asks before the app closes with unsaved workspaces: true = go on closing */
 internal static bool ConfirmClose(IWin32Window owner){var names=DirtyNames();if(names.Count==0)return true;
  var r=AppMessage.Show(owner,"These workspaces have changes that are not saved:\n\n  "+string.Join("\n  ",names)+"\n\nSave them in the project file before closing?","Save project",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
  if(r==DialogResult.Cancel)return false;if(r==DialogResult.No)return true;var t=SaveAll(owner);while(!t.IsCompleted)Application.DoEvents();if(t.Result!="")AppMessage.Show(owner,t.Result,"Save project");return !AnyDirty();}
}
}
