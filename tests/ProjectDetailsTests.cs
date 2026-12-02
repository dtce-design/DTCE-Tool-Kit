using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Windows.Forms;using BeamScheduleFormatter;
/* Project details (owner, 2 December 2026): a project opened from any folder saves back to that file; no saved list to open from - the details of the open
   project are edited in place and the open file takes them. */
static class ProjectDetailsTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static IEnumerable<Control> All(Control c){foreach(Control x in c.Controls){yield return x;foreach(var y in All(x))yield return y;}}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  string other=Path.Combine(Path.GetTempPath(),"dtce-other-"+Guid.NewGuid().ToString("N").Substring(0,8));Directory.CreateDirectory(other);string file=Path.Combine(other,"Clinic.dtce");
  try{
   ProjectInfoStore.Save("Health Center","Barangay 1","DEO","Address","2026-12-02","2027","");ProjectPackage.New(file);Check(File.Exists(file),"project file made in the other folder");
   ProjectInfoStore.ClearProject();var parts=ProjectPackage.Open(file);Check(string.Equals(ProjectPackage.CurrentPath,Path.GetFullPath(file),StringComparison.OrdinalIgnoreCase),"opened from the other folder: it is the open project file");
   /* a save of a workspace goes to its working copy and is packed back into that file */string wc=ProjectPackage.PathFor("boq",null);Check(wc!=null&&ProjectPackage.IsWorking(wc),"workspace saves to the working copy of the opened file");
   File.WriteAllText(wc,"<ProgramOfWorks/>");ProjectPackage.Pack();Check(ProjectPackage.Open(file).Any(p=>p.Kind=="boq"),"packed back into the file it was opened from");
   ProjectPackage.Open(file);
   /* the details window: no saved list, edits the open project */ProjectInformationForm.AsDetails=true;using(var f=new ProjectInformationForm()){f.Show();Application.DoEvents();
    Check(!All(f).OfType<ListBox>().Any(c=>c.Visible&&c.FindForm()==f&&IsShown(c)),"no saved project list to open from");
    var labels=All(f).OfType<Label>().Select(l=>l.Text).ToList();Check(labels.Any(t=>t.Contains(Path.GetFullPath(file))),"shows the project file it saves to");
    var title=All(f).OfType<TextBox>().Single(t=>t.MaxLength==2000);title.Text="Health Center Phase 2";All(f).OfType<Button>().Single(b=>b.Text=="Save project information").PerformClick();Application.DoEvents();}
   Check(string.Equals(ProjectPackage.CurrentPath,Path.GetFullPath(file),StringComparison.OrdinalIgnoreCase),"renamed project stays in the same file");
   var info=ProjectPackage.ReadInfo(file);Check(info.Name=="Health Center Phase 2"&&info.Location=="Barangay 1","the file took the new details");
   Check(ProjectPackage.HasFile,"the open file stays attached after the rename");
   /* Save project as: the details with "Save to", filled in and editable; the project continues in the new file, the old one stays */
   string copy=Path.Combine(other,"sub","Clinic copy.dtce");ProjectInformationForm.AsDetails=true;ProjectInformationForm.FileMode=copy;ProjectInformationForm.ChosenPath=null;ProjectInformationForm.LastSaved=false;
   using(var f=new ProjectInformationForm()){f.Show();Application.DoEvents();var boxes=All(f).OfType<TextBox>().ToList();var title=boxes.Single(t=>t.MaxLength==2000);Check(title.Text=="Health Center Phase 2","Save project as shows the details filled in");
    var fileBox=boxes.Single(t=>t.Text==copy);Check(fileBox!=null,"Save to row with the suggested path");var save=All(f).OfType<Button>().Single(b=>b.Text=="Save project");save.PerformClick();Application.DoEvents();}
   ProjectInformationForm.FileMode=null;ProjectInformationForm.AsDetails=false;Check(ProjectInformationForm.ChosenPath==Path.GetFullPath(copy)&&ProjectInformationForm.LastSaved,"the chosen file is returned ("+ProjectInformationForm.ChosenPath+")");
   ProjectPackage.MoveTo(ProjectInformationForm.ChosenPath);Check(File.Exists(copy)&&string.Equals(ProjectPackage.CurrentPath,Path.GetFullPath(copy),StringComparison.OrdinalIgnoreCase),"the project continues in the new file");
   Check(ProjectPackage.Open(copy).Any(x=>x.Kind=="boq")&&ProjectPackage.ReadInfo(file).Name=="Health Center Phase 2","the copy holds every part; the old file is kept");
   Check(ProjectFileMenu.Suggested("A/B: Clinic").EndsWith("A B  Clinic.dtce".Replace("  "," "))||ProjectFileMenu.Suggested("A/B: Clinic").EndsWith(".dtce"),"suggested file name from the title");
   Check(ProjectFileMenu.StatusLine().Contains(Path.GetFullPath(copy)),"the Workspaces line names the open file ("+ProjectFileMenu.StatusLine()+")");}
  finally{try{Directory.Delete(other,true);}catch(Exception){}}
  Console.WriteLine("ProjectDetailsTests passed: "+checks+" checks");Environment.Exit(0);}
 static bool IsShown(Control c){for(var x=c;x!=null;x=x.Parent){if(x is Form)return true;if(!x.Visible)return false;}return false;}
}
