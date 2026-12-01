using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Xml;
namespace BeamScheduleFormatter {
/* the files saved for each project in every workspace (owner, 26 November 2026: "Kapag may click ako ng project sa project information
   magopen na din lahat ng files ko na sinave ko doon sa kahit saan workspace"): when a Bill of Quantities, POW or design sheet file is
   saved or opened, its path is kept under the current project (Documents\DTCE Tool Kit\Settings\ProjectFiles.xml, shared by the Store
   app and the .exe); using the project again in Project Information opens them all */
sealed class ProjectFile {public string Kind="",Path="";public DateTime Saved;public bool Exists{get{try{return File.Exists(Path);}catch(Exception){return false;}}}
 /* "boq", "pow", "design:loads" (the five Design Loads sheets in one file), "design:<sheet type>" */
 internal string Label{get{return Kind=="bbs"?"Bar Bending Schedule":Kind=="lengths"?"Splice, Development & Hooks":Kind=="project"?"Project file":Kind=="boq"?"Bill of Quantities":Kind=="pow"?"Program of Works (POW)":Kind=="design:loads"?"Design Loads":Kind.StartsWith("design:")?"Design sheet "+Kind.Substring(7):Kind;}}}
static class ProjectFiles {
 internal static string FilePath{get{return System.IO.Path.Combine(ProjectInfoStore.DirectoryPath,"ProjectFiles.xml");}}
 internal static string Key(ProjectInformation p){return p==null?"":(p.Name??"").Trim().ToUpperInvariant()+"\n"+(p.Location??"").Trim().ToUpperInvariant();}
 /* the launcher opens the files of a project that was chosen in Project Information */
 internal static event Action<ProjectInformation,List<ProjectFile>> OpenRequested;
 internal static bool Suspended;
 static XmlDocument Load(){var d=new XmlDocument{XmlResolver=null};try{if(File.Exists(FilePath))using(var r=XmlReader.Create(FilePath,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))d.Load(r);}catch(Exception){d=new XmlDocument();}
  if(d.DocumentElement==null||d.DocumentElement.Name!="ProjectFiles"){d=new XmlDocument();d.AppendChild(d.CreateElement("ProjectFiles"));}return d;}
 static void Write(XmlDocument d){Directory.CreateDirectory(ProjectInfoStore.DirectoryPath);string temp=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";try{d.Save(temp);if(File.Exists(FilePath))File.Replace(temp,FilePath,null);else File.Move(temp,FilePath);}finally{if(File.Exists(temp))File.Delete(temp);}}
 /* one file per kind and project: the last one saved or opened */
 internal static void Remember(string kind,string path){if(Suspended||string.IsNullOrEmpty(path))return;/* a working copy of the open project file: the project file follows */if(ProjectPackage.IsWorking(path)){ProjectPackage.Saved(path);return;}try{var p=ProjectInfoStore.Read();if(p==null||p.Name.Trim().Length==0)return;string key=Key(p),full=System.IO.Path.GetFullPath(path);var d=Load();
   XmlElement project=d.DocumentElement.SelectNodes("Project").Cast<XmlElement>().FirstOrDefault(e=>e.GetAttribute("key")==key);if(project==null){project=d.CreateElement("Project");project.SetAttribute("key",key);d.DocumentElement.AppendChild(project);}
   foreach(var old in project.SelectNodes("File").Cast<XmlElement>().Where(e=>e.GetAttribute("kind")==kind).ToList())project.RemoveChild(old);
   var f=d.CreateElement("File");f.SetAttribute("kind",kind);f.SetAttribute("path",full);f.SetAttribute("saved",DateTime.Now.ToString("o",System.Globalization.CultureInfo.InvariantCulture));project.AppendChild(f);Write(d);}catch(Exception){}}
 internal static List<ProjectFile> Of(ProjectInformation p){var list=new List<ProjectFile>();try{string key=Key(p);if(key.Trim().Length==0)return list;var project=Load().DocumentElement.SelectNodes("Project").Cast<XmlElement>().FirstOrDefault(e=>e.GetAttribute("key")==key);if(project==null)return list;
   foreach(XmlElement e in project.SelectNodes("File")){DateTime t;DateTime.TryParse(e.GetAttribute("saved"),System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind,out t);list.Add(new ProjectFile{Kind=e.GetAttribute("kind"),Path=e.GetAttribute("path"),Saved=t});}}catch(Exception){}return list;}
 /* the project's title / location was edited (owner, 28 November 2026: "kapag may clinick akong saved project info tapos may inedit lang
    gumagawa ulit ng bago"): its saved files move to the new key; files already kept under the new key win for the same kind */
 internal static void Rename(ProjectInformation from,ProjectInformation to){try{string a=Key(from),b=Key(to);if(a.Trim().Length==0||b.Trim().Length==0||a==b)return;var d=Load();var all=d.DocumentElement.SelectNodes("Project").Cast<XmlElement>().ToList();var src=all.FirstOrDefault(e=>e.GetAttribute("key")==a);if(src==null)return;var dst=all.FirstOrDefault(e=>e.GetAttribute("key")==b);
   if(dst==null)src.SetAttribute("key",b);else{var kinds=new HashSet<string>(dst.SelectNodes("File").Cast<XmlElement>().Select(e=>e.GetAttribute("kind")));foreach(var f in src.SelectNodes("File").Cast<XmlElement>().ToList())if(!kinds.Contains(f.GetAttribute("kind")))dst.AppendChild(f);d.DocumentElement.RemoveChild(src);}Write(d);}catch(Exception){}}
 /* the project file kept for a project that is no longer where it was saved (moved, renamed or deleted); null when it is there or none was kept */
 internal static ProjectFile MissingProjectFile(ProjectInformation p){var f=Of(p).FirstOrDefault(x=>x.Kind=="project");return f!=null&&!f.Exists?f:null;}
 /* a file linked by hand to a saved project (owner, 1 December 2026: "kapag na move or nawala yung file sa project details manual link ng file") */
 internal static void Link(ProjectInformation p,string kind,string path){try{string key=Key(p);if(key.Trim().Length==0||string.IsNullOrEmpty(path))return;string full=System.IO.Path.GetFullPath(path);var d=Load();
   XmlElement project=d.DocumentElement.SelectNodes("Project").Cast<XmlElement>().FirstOrDefault(e=>e.GetAttribute("key")==key);if(project==null){project=d.CreateElement("Project");project.SetAttribute("key",key);d.DocumentElement.AppendChild(project);}
   foreach(var old in project.SelectNodes("File").Cast<XmlElement>().Where(e=>e.GetAttribute("kind")==kind).ToList())project.RemoveChild(old);
   var f=d.CreateElement("File");f.SetAttribute("kind",kind);f.SetAttribute("path",full);f.SetAttribute("saved",DateTime.Now.ToString("o",System.Globalization.CultureInfo.InvariantCulture));project.AppendChild(f);Write(d);}catch(Exception){}}
 /* a project deleted from the saved list ("or delete kung wala na talaga"): its kept file paths go too; files on disk are not touched */
 internal static void Forget(ProjectInformation p){try{string key=Key(p);if(key.Trim().Length==0)return;var d=Load();foreach(var e in d.DocumentElement.SelectNodes("Project").Cast<XmlElement>().Where(e=>e.GetAttribute("key")==key).ToList())d.DocumentElement.RemoveChild(e);Write(d);}catch(Exception){}}
 internal static void RequestOpen(ProjectInformation p,ProjectFile file){var ev=OpenRequested;if(ev!=null)ev(p,new List<ProjectFile>{file});}
 internal static void RequestOpen(ProjectInformation p){var files=Of(p).Where(f=>f.Exists).ToList();var ev=OpenRequested;if(files.Count>0&&ev!=null)ev(p,files);}
}
/* a saved project whose project file was moved or deleted: link the file where it is now, or delete the project from the saved list */
static class ProjectFileLink {
 internal enum Result{Continue,Linked,Removed,Cancelled}
 /* asked before a saved project is used; nothing is asked when its project file is where it was saved (or none was saved) */
 internal static Result Check(System.Windows.Forms.IWin32Window owner,ProjectInformation p){var missing=ProjectFiles.MissingProjectFile(p);if(missing==null)return Result.Continue;return Ask(owner,p,missing.Path);}
 internal static Result Ask(System.Windows.Forms.IWin32Window owner,ProjectInformation p,string was){
  string title=(p.Name??"").Replace("\n"," ");if(title.Length>90)title=title.Substring(0,90)+"…";
  using(var f=new System.Windows.Forms.Form{Text="Project file not found",FormBorderStyle=System.Windows.Forms.FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,StartPosition=System.Windows.Forms.FormStartPosition.CenterParent,ClientSize=new System.Drawing.Size(600,240),Font=ModernUi.Body}){AppBrand.Apply(f);
   var text=new System.Windows.Forms.Label{Dock=System.Windows.Forms.DockStyle.Fill,Padding=new System.Windows.Forms.Padding(16,14,16,0),Text="The project file of \""+title+"\" is no longer where it was saved (moved, renamed or deleted):\r\n\r\n"+(was??"")+"\r\n\r\nLink the file where it is now, or delete the project from the saved list if the file is gone."};
   var bar=new System.Windows.Forms.FlowLayoutPanel{Dock=System.Windows.Forms.DockStyle.Bottom,Height=52,FlowDirection=System.Windows.Forms.FlowDirection.RightToLeft,Padding=new System.Windows.Forms.Padding(10,8,10,8)};
   var cancel=new System.Windows.Forms.Button{Text="Cancel",AutoSize=true,DialogResult=System.Windows.Forms.DialogResult.Cancel};var remove=new System.Windows.Forms.Button{Text="Delete from the list",AutoSize=true,DialogResult=System.Windows.Forms.DialogResult.No};var link=new System.Windows.Forms.Button{Text="Link project file…",AutoSize=true,DialogResult=System.Windows.Forms.DialogResult.Yes};
   bar.Controls.Add(cancel);bar.Controls.Add(remove);bar.Controls.Add(link);f.Controls.Add(text);f.Controls.Add(bar);f.AcceptButton=link;f.CancelButton=cancel;
   var r=f.ShowDialog(owner);if(r==System.Windows.Forms.DialogResult.Yes)return Link(owner,p,was)?Result.Linked:Result.Cancelled;if(r==System.Windows.Forms.DialogResult.No)return Remove(owner,p)?Result.Removed:Result.Cancelled;return Result.Cancelled;}}
 /* chooses the project file for a saved project; a file of another project is linked only when the owner says so */
 internal static bool Link(System.Windows.Forms.IWin32Window owner,ProjectInformation p,string was){using(var d=new System.Windows.Forms.OpenFileDialog{Title="Link the project file",Filter=ProjectPackage.Filter+"|All files|*.*"}){try{string dir=was==null?null:System.IO.Path.GetDirectoryName(was);if(dir!=null&&System.IO.Directory.Exists(dir))d.InitialDirectory=dir;if(was!=null)d.FileName=System.IO.Path.GetFileName(was);}catch(Exception){}
   if(d.ShowDialog(owner)!=System.Windows.Forms.DialogResult.OK)return false;ProjectInformation info;try{info=ProjectPackage.ReadInfo(d.FileName);}catch(Exception ex){System.Windows.Forms.MessageBox.Show(owner,ex.Message,"Link the project file");return false;}
   if(info==null||!info.Complete){System.Windows.Forms.MessageBox.Show(owner,"The file has no complete project information.","Link the project file");return false;}
   if(ProjectFiles.Key(info)!=ProjectFiles.Key(p)&&System.Windows.Forms.MessageBox.Show(owner,"This file is saved for another project:\r\n\r\n"+info.Name.Replace("\n"," ")+" - "+info.Location+"\r\n\r\nLink it to \""+(p.Name??"").Replace("\n"," ")+"\" anyway? The project details in the file are used when it opens.","Link the project file",System.Windows.Forms.MessageBoxButtons.YesNo,System.Windows.Forms.MessageBoxIcon.Question)!=System.Windows.Forms.DialogResult.Yes)return false;
   ProjectFiles.Link(p,"project",d.FileName);if(ProjectFiles.Key(info)!=ProjectFiles.Key(p))ProjectFiles.Link(info,"project",d.FileName);return true;}}
 internal static bool Remove(System.Windows.Forms.IWin32Window owner,ProjectInformation p){if(System.Windows.Forms.MessageBox.Show(owner,"Delete \""+(p.Name??"").Replace("\n"," ")+"\" from the saved list?\r\n\r\nOnly the entry is deleted; no file on the computer is deleted.","Delete project",System.Windows.Forms.MessageBoxButtons.YesNo,System.Windows.Forms.MessageBoxIcon.Question)!=System.Windows.Forms.DialogResult.Yes)return false;
  ProjectLibrary.Remove(p);ProjectFiles.Forget(p);return true;}
}
}
