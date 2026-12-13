using System;using System.IO;using System.Threading.Tasks;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* one way to save (owner, 2 December 2026: "ayusin mo nga yung pag save magulo"; chose "Use this plan"; "bagong file pag mag save magpapakita yung project
   info"; "pwede iedit if may existing"): every workspace has the same project commands - Save project (Ctrl+S), Save project as… (Ctrl+Shift+S), Open
   project… (Ctrl+O) - at the top of its File ▾ menu; a separate file of one workspace is an Export / Import below them. The first save of a new project and
   Save project as… show the project details with "Save to" in one window (filled in and editable when the project already has them). */
static class ProjectFileMenu {
 /* the Workspaces window opens projects (it owns the workspaces); set by LauncherForm */
 internal static Action<IWin32Window> OpenHandler;
 internal static void OpenProject(IWin32Window owner){var h=OpenHandler;if(h==null){AppMessage.Show(owner,"Open the project from the Workspaces window (Open project…).","Open project");return;}h(owner);}
 internal static async void SaveAs(IWin32Window owner){string msg=await ProjectSave.SaveAs(owner);if(msg=="")return;var c=owner as Control;if(c!=null)SaveToast.Show(c,msg,!msg.Contains("Not saved"));else AppMessage.Show(owner,msg,"Save project");}
 /* the three project commands for a File ▾ menu; save = the workspace's own Save project (its toast and status line) */
 internal static void AddTo(ToolStripItemCollection items,IWin32Window owner,Action save){items.Add("Save project\tCtrl+S",null,(s,e)=>save());items.Add("Save project as…\tCtrl+Shift+S",null,(s,e)=>SaveAs(owner));items.Add("Open project…\tCtrl+O",null,(s,e)=>OpenProject(owner));}
 /* the same shortcuts in every workspace: true when the key was a project command */
 internal static bool Key(Keys k,IWin32Window owner,Action save){if(k==(Keys.Control|Keys.S)){save();return true;}if(k==(Keys.Control|Keys.Shift|Keys.S)){SaveAs(owner);return true;}if(k==(Keys.Control|Keys.O)){OpenProject(owner);return true;}return false;}
 /* where a new project file goes by default: Documents\DTCE Tool Kit\Projects\<title>.dtce */
 internal static string Suggested(string title){string dir;try{dir=SharedData.Folder("Projects",Path.Combine("DTCE Tool Kit","Projects"));}catch(Exception){dir=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);}
  string name=new string(((title??"").Length>60?title.Substring(0,60):title??"").Replace('\n',' ').Replace('\r',' ').Trim().ToCharArray());foreach(var c in Path.GetInvalidFileNameChars())name=name.Replace(c,' ');name=name.Trim();if(name=="")name="Project";
  return Path.Combine(dir,name+".dtce");}
 /* one line for the Workspaces window: which project, which file, saved or not */
 internal static string StatusLine(){try{var p=ProjectInfoStore.Read();string title=p!=null&&p.Name.Trim()!=""?p.Name.Replace("\n"," ").Trim():"";if(title.Length>70)title=title.Substring(0,70)+"…";
   bool file=ProjectPackage.CurrentPath!=null&&ProjectPackage.HasFileQuiet;string state=ProjectSave.AnyDirty()?"unsaved changes":file?"saved":"";
   if(title==""&&!file)return ProjectSave.AnyDirty()?"New project - not saved yet (Save project asks the project details and where to save)":"No project open";
   return (title==""?"Project":title)+"  ·  "+(file?ProjectPackage.CurrentPath:"not saved yet")+(state!=""&&file?"  ·  "+state:"");}catch(Exception){return "";}}
}
}
namespace BeamScheduleFormatter {
/* the Workspaces window icons (owner, 2 December 2026: "icons na lang siguro sa workspace"): drawn line icons, any size, in the theme's ink colour */
static class WorkspaceIcons {
 /* SF Symbols style (owner, 13 December 2026: "adjust mo lahat ng icons para tumama sa apple interface guidelines"): one tint, no teal second colour */
 internal static System.Drawing.Bitmap Make(string kind,System.Drawing.Color ink,int size){return SymbolIcons.Make(kind,ink,size);}
}
}
