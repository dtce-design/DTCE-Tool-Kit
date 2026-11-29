using System;using System.Collections.Generic;using BeamScheduleFormatter;
/* link files belong to the current project (owner, 29 November 2026: "bakit kapag nag sasave ako ng bago may na input ng default?"; "yung coordinates?") */
static class LinkFolderTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static void Main(){var keep=ProjectInfoStore.Read();string run=Guid.NewGuid().ToString("N").Substring(0,8);
  try{ProjectInfoStore.Save("Link test project A "+run,"Town A");LinkFolder.Reset();DesignLoadsLink.Set("site",new Dictionary<string,string>{{"lat","17.6"},{"lon","121.7"}});
   var a=DesignLoadsLink.Get("site");Check(a!=null&&a["lat"]=="17.6","project A keeps its site");string fa=LinkFolder.Path;
   ProjectInfoStore.Save("Link test project B "+run,"Town B");LinkFolder.Reset();Check(LinkFolder.Path!=fa,"project B has its own link folder");
   Check(DesignLoadsLink.Get("site")==null,"a new project starts without the last project's coordinates");
   DesignLoadsLink.Set("site",new Dictionary<string,string>{{"lat","14.5"},{"lon","121.0"}});
   ProjectInfoStore.Save("Link test project A "+run,"Town A");LinkFolder.Reset();Check(DesignLoadsLink.Get("site")["lat"]=="17.6","back to A: its own coordinates");
   ProjectInfoStore.Save("","");LinkFolder.Reset();Check(LinkFolder.Path==LinkFolder.Unsaved,"no project: the Unsaved folder, not the shared Links");
   DesignLoadsLink.Set("site",new Dictionary<string,string>{{"lat","9.9"}});LinkFolder.NewUnsaved();Check(DesignLoadsLink.Get("site")==null,"a new unsaved project starts blank");
   DesignLoadsLink.Set("site",new Dictionary<string,string>{{"lat","8.8"}});var c=new ProjectInformation{Name="Link test project C "+run,Location="Town C"};LinkFolder.AdoptUnsaved(c);ProjectInfoStore.Save(c.Name,c.Location);LinkFolder.Reset();
   Check(DesignLoadsLink.Get("site")!=null&&DesignLoadsLink.Get("site")["lat"]=="8.8","the first save keeps the unsaved site in the project");}
  finally{ProjectInfoStore.Save(keep.Name,keep.Location,keep.Office,keep.OfficeAddress,keep.DatePrepared,keep.FiscalYear,keep.Abc);LinkFolder.Reset();}
  /* a new project has no loaded project: the key of none is empty, not an error (owner's "Object reference not set" on Save project information) */
  Check(ProjectLibrary.Key(null)=="","Key of no project");
  Console.WriteLine("LinkFolderTests passed: "+checks+" checks");}
}
