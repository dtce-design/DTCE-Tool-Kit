using System;using System.Security.Cryptography;using BeamScheduleFormatter;
/* The apps the user asks for travel with the request (owner, 3 December 2026); the signed request stays the plain DTCE-<40 hex>. Ephemeral keys only. */
static class AccessRequestAppsTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 static void Main(){string core="DTCE-"+new string('A',20)+new string('3',20);int asked=ProgramAccess.BeamFormatter|ProgramAccess.StaircaseDesign|ProgramAccess.DesignLoads;
  {var list=new System.Windows.Forms.CheckedListBox();list.Items.AddRange(ProgramAccess.ChoiceNames);Check(LoginForm.RequestFor(core,list)==null,"no workspace checked: no request (owner, 15 December 2026)");list.SetItemChecked(0,true);Check(LoginForm.RequestFor(core,list)==AccessCodes.WithApps(core,ProgramAccess.Formatters),"checked workspace travels with the request");list.Dispose();}
  string full=AccessCodes.WithApps(core,asked);Check(full.StartsWith(core+"-A"),"apps appended ("+full+")");Check(AccessCodes.WithApps(core,0)==core,"no apps: the plain request");
  int back;Check(AccessCodes.SplitRequest(" "+full.ToLowerInvariant()+"\n",out back)==core&&back==(asked&AccessCodes.AllApps),"split back to the request and the apps");
  Check(AccessCodes.SplitRequest(core,out back)==core&&back==0,"plain request still read");
  using(var rsa=new RSACryptoServiceProvider(2048)){rsa.PersistKeyInCsp=false;string priv=rsa.ToXmlString(true),pub=rsa.ToXmlString(false);
   string code=AccessCodes.Generate(full,priv,ProgramAccess.BeamFormatter|ProgramAccess.StaircaseDesign);
   Check(AccessCodes.Verify(core,code,pub),"a code generated from the request with apps unlocks the user's plain request");
   Check(code.Contains("."+(ProgramAccess.BeamFormatter|ProgramAccess.StaircaseDesign)+"."),"the owner's checked apps are granted, not the asked ones");}
  Console.WriteLine("AccessRequestAppsTests passed: "+checks+" checks");}
}
