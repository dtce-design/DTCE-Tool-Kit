using System;using System.Security.Cryptography;using BeamScheduleFormatter;
/* The apps the user asks for travel with the request (owner, 3 December 2026); the signed request stays the plain DTCE-<40 hex>. Ephemeral keys only. */
static class AccessRequestAppsTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static void Main(){string core="DTCE-"+new string('A',20)+new string('3',20);int asked=ProgramAccess.BeamFormatter|ProgramAccess.StaircaseDesign|ProgramAccess.DesignLoads;
  {var list=new AccessAppList();Check(LoginForm.RequestFor(core,list)==null,"no workspace checked: no request (owner, 15 December 2026)");list.Toggle("Schedule Formatters (Beam, Slab, Column, Foundation)");Check(LoginForm.RequestFor(core,list)==AccessCodes.WithApps(core,ProgramAccess.Formatters),"checked workspace travels with the request");
   Check(list.StateOf("Schedule Formatters (Beam, Slab, Column, Foundation)")==System.Windows.Forms.CheckState.Checked,"one check box for the four formatters");list.Toggle("Bill of Quantities (Estimators, Bar Bending Schedule)");Check((list.Selected&(ProgramAccess.ProgramOfWorks|ProgramAccess.BarBendingSchedule))==(ProgramAccess.ProgramOfWorks|ProgramAccess.BarBendingSchedule),"one check box for the Bill of Quantities");list.Toggle("Bill of Quantities (Estimators, Bar Bending Schedule)");
   list.Toggle("Purlin Design");Check(list.Selected==(ProgramAccess.Formatters|ProgramAccess.PurlinDesign),"purlin sub check box adds only purlin");Check(list.StateOf("Design Sheets")==System.Windows.Forms.CheckState.Indeterminate,"Design Sheets partly checked");
   list.Toggle("Design Sheets");Check((list.Selected&ProgramAccess.DesignLoads)==ProgramAccess.DesignLoads&&(list.Selected&ProgramAccess.StaircaseDesign)!=0&&(list.Selected&ProgramAccess.TrussSupport)!=0&&(list.Selected&ProgramAccess.ProgramOfWorks)==0,"Design Sheets heading checks every design sheet only");
   list.Toggle("Design Loads (Live, Dead, Wind, Earthquake, Load Combinations)");Check((list.Selected&ProgramAccess.DesignLoads)==0,"Design Loads is one check box");
   list.Selected=ProgramAccess.WindDesign;Check(list.Selected==ProgramAccess.DesignLoads,"an older Wind grant shows all Design Loads");
   int leaves=0,all=0;for(int i=0;i<ProgramAccess.Workspaces.Length;i++){if(ProgramAccess.Workspaces[i].Mask!=0){leaves++;all|=ProgramAccess.Workspaces[i].Mask;}}Check(all==ProgramAccess.All&&leaves==13,"every program is in the list ("+leaves+")");
   list.Dispose();}
  /* the web generator and the iPhone app list the same workspaces with the same access */
  {string root=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));while(!System.IO.Directory.Exists(System.IO.Path.Combine(root,"mobile"))&&System.IO.Directory.GetParent(root)!=null)root=System.IO.Directory.GetParent(root).FullName;
   if(!System.IO.Directory.Exists(System.IO.Path.Combine(root,"mobile")))root=System.IO.Directory.GetCurrentDirectory();
   string expect=string.Join("|",System.Linq.Enumerable.Select(ProgramAccess.Workspaces,w=>w.Level+","+w.Name+","+w.Mask));
   foreach(var f in new[]{"mobile/app.mjs","ios/DTCEAccess/AccessView.swift"}){string text=System.IO.File.ReadAllText(System.IO.Path.Combine(root,f));var rows=new System.Collections.Generic.List<string>();
    foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text,"[\\[(]([0-2]),\\s*['\"]([^'\"]+)['\"],\\s*(\\d+)[\\])]"))rows.Add(m.Groups[1].Value+","+m.Groups[2].Value+","+m.Groups[3].Value);
    Check(string.Join("|",rows)==expect,f+" lists the same workspaces as Windows");}}
  string full=AccessCodes.WithApps(core,asked);Check(full.StartsWith(core+"-A"),"apps appended ("+full+")");Check(AccessCodes.WithApps(core,0)==core,"no apps: the plain request");
  int back;Check(AccessCodes.SplitRequest(" "+full.ToLowerInvariant()+"\n",out back)==core&&back==(asked&AccessCodes.AllApps),"split back to the request and the apps");
  Check(AccessCodes.SplitRequest(core,out back)==core&&back==0,"plain request still read");
  using(var rsa=new RSACryptoServiceProvider(2048)){rsa.PersistKeyInCsp=false;string priv=rsa.ToXmlString(true),pub=rsa.ToXmlString(false);
   string code=AccessCodes.Generate(full,priv,ProgramAccess.BeamFormatter|ProgramAccess.StaircaseDesign);
   Check(AccessCodes.Verify(core,code,pub),"a code generated from the request with apps unlocks the user's plain request");
   Check(code.Contains("."+(ProgramAccess.BeamFormatter|ProgramAccess.StaircaseDesign)+"."),"the owner's checked apps are granted, not the asked ones");}
  Console.WriteLine("AccessRequestAppsTests passed: "+checks+" checks");}
}
