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
 internal static System.Drawing.Bitmap Make(string kind,System.Drawing.Color ink,int size){var bmp=new System.Drawing.Bitmap(size,size);using(var g=System.Drawing.Graphics.FromImage(bmp)){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(System.Drawing.Color.Transparent);float k=size/24f;g.ScaleTransform(k,k);
   using(var pen=new System.Drawing.Pen(ink,1.7f){LineJoin=System.Drawing.Drawing2D.LineJoin.Round,StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round})using(var teal=new System.Drawing.Pen(PowTheme.Teal,1.9f){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round}){
    Action floppy=()=>{g.DrawPolygon(pen,new[]{new System.Drawing.PointF(3,3),new System.Drawing.PointF(17,3),new System.Drawing.PointF(21,7),new System.Drawing.PointF(21,21),new System.Drawing.PointF(3,21)});g.DrawRectangle(pen,7,3,9,6);g.DrawRectangle(pen,6.5f,13,11,8);};
    if(kind=="open"){g.DrawLines(pen,new[]{new System.Drawing.PointF(2.5f,19),new System.Drawing.PointF(2.5f,5),new System.Drawing.PointF(9,5),new System.Drawing.PointF(11,7.5f),new System.Drawing.PointF(19,7.5f),new System.Drawing.PointF(19,10)});g.DrawPolygon(pen,new[]{new System.Drawing.PointF(2.5f,19.5f),new System.Drawing.PointF(6,10.5f),new System.Drawing.PointF(22,10.5f),new System.Drawing.PointF(18.5f,19.5f)});}
    else if(kind=="save"){floppy();}/* the mock-up's save link: an arrow down into a tray */else if(kind=="download"){g.DrawLine(pen,12,3,12,15);g.DrawLines(pen,new[]{new System.Drawing.PointF(7,10.5f),new System.Drawing.PointF(12,15.5f),new System.Drawing.PointF(17,10.5f)});g.DrawLine(pen,4,20.5f,20,20.5f);}else if(kind=="info"){g.DrawEllipse(pen,3,3,18,18);g.DrawLine(pen,12,11,12,17);g.FillEllipse(new System.Drawing.SolidBrush(ink),10.8f,6.4f,2.4f,2.4f);}
    else if(kind=="saveas"){g.ScaleTransform(0.82f,0.82f);floppy();g.ResetTransform();g.ScaleTransform(k,k);g.DrawLine(teal,13,22,22,13);g.DrawLine(teal,20,11,24,15);}
    else if(kind=="details"){g.DrawPolygon(pen,new[]{new System.Drawing.PointF(5,2.5f),new System.Drawing.PointF(15,2.5f),new System.Drawing.PointF(20,7.5f),new System.Drawing.PointF(20,21.5f),new System.Drawing.PointF(5,21.5f)});g.DrawLines(pen,new[]{new System.Drawing.PointF(15,2.5f),new System.Drawing.PointF(15,7.5f),new System.Drawing.PointF(20,7.5f)});foreach(float y in new[]{11.5f,15f,18.5f})g.DrawLine(y==11.5f?teal:pen,8,y,17,y);}
    else{/* settings: a gear */var c=new System.Drawing.PointF(12,12);for(int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(pen,(float)(c.X+Math.Cos(a)*6.5),(float)(c.Y+Math.Sin(a)*6.5),(float)(c.X+Math.Cos(a)*9.5),(float)(c.Y+Math.Sin(a)*9.5));}g.DrawEllipse(pen,5.5f,5.5f,13,13);g.DrawEllipse(teal,9.5f,9.5f,5,5);}}}
  return bmp;}
}
}
