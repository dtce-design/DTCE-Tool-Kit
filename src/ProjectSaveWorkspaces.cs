using System;using System.Drawing;using System.IO;using System.Threading.Tasks;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the Bill of Quantities in the project file ("Save project": every open workspace into one *.dtce) */
partial class ProgramOfWorksForm:IProjectWorkspace {
 public string ProjectKind{get{return "boq";}}
 public string WorkspaceName{get{return "Bill of Quantities";}}
 public bool CanSaveToProject{get{return !ViewOnly.IsLocked(this);}}
 public bool ProjectDirty{get{return HasUnsavedWorkSafe();}}
 public async Task SaveToProject(string path){currentPowPath=path;await SaveWithFeedback(false);}
 /* Ctrl+S always saves the project file, details asked the first time (owner, 30 November 2026: "paki check sa iba"); the separate file is under Export */
 async void SaveProjectAll(){string msg=await ProjectSave.SaveAll(this);SaveToast.Show(this,msg==""?"Not saved (cancelled).":msg+"  "+DateTime.Now.ToString("h:mm tt"),msg!=""&&!msg.Contains("Not saved"));}
}
/* the POW workbook in the project file */
partial class PowWorkbookForm:IProjectWorkspace {
 public string ProjectKind{get{return "pow";}}
 public string WorkspaceName{get{return "POW";}}
 public bool CanSaveToProject{get{return book!=null;}}
 public bool ProjectDirty{get{return dirty;}}
 public Task SaveToProject(string path){projectPath=path;if(!SaveProject(false))throw new Exception("not saved");return Task.FromResult(0);}
 async void SaveProjectAll(){string msg=await ProjectSave.SaveAll(this);bool ok=msg!=""&&!msg.Contains("Not saved");if(msg=="")msg="Not saved (cancelled).";status.Text=SaveToast.Short(msg,ok);SaveToast.Show(this,msg,ok);}
}
}
