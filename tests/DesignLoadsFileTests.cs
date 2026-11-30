using System.Collections.Generic;using System;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
class DesignLoadsFileTests{
 internal static void Occ(object form){var d=(System.Collections.Generic.Dictionary<string,System.Windows.Forms.Control>)typeof(BeamScheduleFormatter.DesignSheetForm).GetField("Inputs",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(form);System.Windows.Forms.Control c;if(d.TryGetValue("Importance",out c)&&((System.Windows.Forms.ComboBox)c).SelectedIndex<0)((System.Windows.Forms.ComboBox)c).SelectedIndex=3;if(d.TryGetValue("Category",out c)&&((System.Windows.Forms.ComboBox)c).SelectedIndex<0)((System.Windows.Forms.ComboBox)c).SelectedItem="III-V";}
static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}static void Pump(){for(int i=0;i<20;i++){Application.DoEvents();System.Threading.Thread.Sleep(30);}}
 /* Windows CI: a form still creating its handle cannot be disposed ("Dispose() cannot be called while doing CreateHandle()"); let the messages run first */
 static void SafeDispose(System.Windows.Forms.Form f){for(int k=0;k<3;k++){try{System.Windows.Forms.Application.DoEvents();f.Dispose();return;}catch(InvalidOperationException){}}}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;var lc=new LoadCombinationsForm();lc.Show();var dl=new DeadLoadsForm();dl.Show();Pump();
  var inputs=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lc);((ComboBox)inputs["Structure"]).SelectedIndex=1;
  var din=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(dl);((Control)din["ElevMass"]).Text="5000";Pump();
  string xml=DesignLoadsFile.Bundle();Check(DesignLoadsFile.Count==2&&xml.Contains("<DesignLoads")&&xml.Contains("type=\"Dead-Loads\"")&&xml.Contains("type=\"Load-Combinations\""),"one Design Loads file with the open sheets");
  ((Control)din["ElevMass"]).Text="1";((ComboBox)inputs["Structure"]).SelectedIndex=0;Pump();
  DesignLoadsFile.Open(xml,lc);Pump();Check(((Control)din["ElevMass"]).Text=="5000"&&((ComboBox)inputs["Structure"]).Text.StartsWith("B"),"both sheets restored from the one file");
  /* a sheet opened later gets its part */SafeDispose(lc);var xml2=xml;DesignLoadsFile.Open(xml2,dl);var lc2=new LoadCombinationsForm();lc2.Show();Pump();var in2=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lc2);Check(((ComboBox)in2["Structure"]).Text.StartsWith("B"),"a sheet opened later gets its part");
  var s=new StaticLateralResult{Ca=0.36,I=1.25,Omega=2.5,Rho=1.0,R=8.5,Zone=4};EarthquakeLink.Save(s);var lc3=new LoadCombinationsForm();lc3.Show();Pump();var in3=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lc3);
  Check(((Control)in3["Ca"]).Text=="0.36"&&((Control)in3["I"]).Text=="1.25"&&((Control)in3["Omega0"]).Text=="2.5"&&!((Control)in3["Ca"]).Enabled&&!((Control)in3["Ca"]).Parent.Visible,"Ca, I, Omega0 from the Earthquake Load sheet, locked and hidden while linked");
  /* links between the sheets (v10.0.16) */
  Check(LoadCombinationsForm.WeightsFromLevels("3.5@1200, 7@1200, 10.5@900")=="3.5 1200\r\n7 1200\r\n10.5 900","Earthquake levels become the irregularity weights");
  int n;string one;LoadCombinationsForm.LiveCasesFor("LL1,LL2",out n,out one);Check(n==2&&one=="LL2","LL1 and LL2 spaces: two live cases, f1 1.0 for LL2");
  LoadCombinationsForm.LiveCasesFor("LL1",out n,out one);Check(n==2&&one=="LL2","only LL1 spaces: still LL1 and LL2, f1 1.0 for LL2");LoadCombinationsForm.LiveCasesFor("",out n,out one);Check(n==2&&one=="LL2","no spaces: LL1 and LL2, f1 1.0 for LL2");
  DesignLoadsLink.Set("live-loads",new Dictionary<string,string>{{"cases","LL1,LL2"}});DesignLoadsLink.Set("earthquake-levels",new Dictionary<string,string>{{"levels","3.5@1200, 7@900"}});
  var lc4=new LoadCombinationsForm();lc4.Show();Pump();var in4=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lc4);
  Check(((Control)in4["LiveCases"]).Text=="2"&&((Control)in4["F1One"]).Text=="LL2"&&!((Control)in4["LiveCases"]).Parent.Visible,"live cases and f1 from the Live Loads sheet, hidden while linked");
  Check(((Control)in4["RegWeights"]).Text=="3.5 1200\r\n7 900","storey weights from the Earthquake Load sheet");
  var lcl=DesignLoadsLink.Get("load-combinations");Check(lcl!=null&&lcl["structure"].Length==1,"the structure class goes to the Earthquake Load sheet");
  DesignLoadsLink.Set("live-loads",new Dictionary<string,string>{{"cases",""}});
  /* one site location: Wind and Earthquake share Latitude / Longitude (v10.0.17) */
  DesignLoadsLink.Set("site",new Dictionary<string,string>{{"lat","16.4023"},{"lon","120.5960"}});var wf=new WindDesignForm();Occ(wf);wf.Show();Pump();var win=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(wf);
  Check(((Control)win["Latitude"]).Text=="16.4023"&&((Control)win["Longitude"]).Text=="120.5960","a new Wind sheet starts at the shared site");
  var ef=new RsaCurveForm();Occ(ef);ef.Show();Pump();var ein=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(ef);
  Check(((Control)ein["Latitude"]).Text=="16.4023","a new Earthquake sheet starts at the shared site");
  ((Control)win["Latitude"]).Text="14.5995";((Control)win["Longitude"]).Text="120.9842";Pump();Check(((Control)ein["Latitude"]).Text=="14.5995"&&((Control)ein["Longitude"]).Text=="120.9842","coordinates typed in Wind appear in Earthquake");
  ((Control)ein["Latitude"]).Text="10.3157";Pump();Check(((Control)win["Latitude"]).Text=="10.3157","and the other way round");SafeDispose(wf);SafeDispose(ef);
  /* Ctrl+S saves the whole project, never the sheet's own separate file (v13.0.2; owner: "bakit sa design load yung design file ang nasasave?") */
  {string prevInfo=ProjectInfoStore.DirectoryPath,dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"dl-ctrl-s-"+Guid.NewGuid().ToString("N"));System.IO.Directory.CreateDirectory(dir);ProjectInfoStore.DirectoryPath=dir;
   try{ProjectInfoStore.Save("Ctrl S test","Baguio","DPWH","Baguio City","2026-11-30");string dtce=System.IO.Path.Combine(dir,"test.dtce");ProjectPackage.New(dtce);
    var lc5=new LoadCombinationsForm();lc5.Show();Pump();string separate=System.IO.Path.Combine(dir,"separate.design.xml");
    typeof(DesignSheetForm).GetField("designLoadsPath",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,separate);var m=new Message();
    bool handled=(bool)typeof(DesignSheetForm).GetMethod("ProcessCmdKey",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(lc5,new object[]{m,Keys.Control|Keys.S});
    var until=DateTime.UtcNow.AddSeconds(10);while(ProjectSave.Saving&&DateTime.UtcNow<until)Pump();Pump();
    string work=ProjectPackage.PathIfOpen("design:loads");
    Check(handled&&!System.IO.File.Exists(separate),"Ctrl+S does not write the sheet's separate file");
    Check(work!=null&&System.IO.File.Exists(work)&&System.IO.File.ReadAllText(work).Contains("<DesignLoads")&&System.IO.File.ReadAllText(dtce).Contains("kind=\"design:loads\""),"Ctrl+S saves Design Loads into the project file");SafeDispose(lc5);}
   finally{ProjectPackage.Close();ProjectInfoStore.DirectoryPath=prevInfo;}}
  /* a control character from a pasted .ANL (0x05) never breaks the sheet XML (owner, 30 November 2026: "hexadecimal value 0x05, is an invalid character") */
  {var lcx=new LoadCombinationsForm();lcx.Show();Pump();var ins=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lcx);((Control)ins["AnlPeriod"]).Text="TIME PERIOD FOR X 1997 UBC LOADING = 0.5 SEC\u0005\u000c";
   string snap=lcx.Snapshot();Check(!snap.Contains("\u0005")&&DesignLoadsFile.Bundle().Contains("<DesignLoads"),"0x05 left out of the sheet XML and the Design Loads bundle");
   string bad=snap.Replace("0.5 SEC","0.5 SEC\u0005");bool ok=true;try{lcx.Restore(bad);}catch(Exception){ok=false;}Check(ok,"an older file holding 0x05 still opens");
   /* .NET wrote it as a character reference in v13.0.5 files ("&#x5;", owner's error at line 3560, position 4) */
   string badRef=snap.Replace("0.5 SEC","0.5 SEC&#x5;&#5;");bool ok2=true;try{lcx.Restore(badRef);}catch(Exception){ok2=false;}Check(ok2&&DesignLoadsLink.XmlTextSafe("<a>x&#x5;y&#x41;&#233;</a>")=="<a>xy&#x41;&#233;</a>","an older file holding &#x5; still opens; valid references kept");SafeDispose(lcx);}
  /* occupancy category and structural system shared by Wind and Earthquake (v10.0.25) */
  {var w=new WindDesignForm();Occ(w);w.Show();Pump();var e=new RsaCurveForm();Occ(e);e.Show();Pump();var wi=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w);var ei=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(e);
   var eqOcc=(ComboBox)ei["Importance"];var wOcc=(ComboBox)wi["Category"];eqOcc.SelectedIndex=0;Pump();Check(wOcc.Text=="I","Essential facilities in Earthquake sets Wind occupancy I");
   wOcc.SelectedItem="III-V";Pump();Check(eqOcc.SelectedIndex==3,"Wind III-V sets Earthquake to Standard occupancy");
   eqOcc.SelectedIndex=2;Pump();Check(wOcc.Text=="III-V"&&eqOcc.SelectedIndex==2,"Special occupancy stays and Wind shows III-V");
   var eqSys=(ComboBox)ei["System"];var wSys=(ComboBox)wi["BuildingSystem"];eqSys.SelectedIndex=0;Pump();Check(wSys.Text=="MRF Steel","steel moment frame shared");
   wSys.SelectedIndex=2;Pump();Check(eqSys.SelectedIndex==2,"other system shared back");
   SafeDispose(w);var w2=new WindDesignForm();Occ(w2);w2.Show();Pump();var w2i=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w2);Check(((ComboBox)w2i["Category"]).Text=="III-V"&&((ComboBox)w2i["BuildingSystem"]).Text=="Other system","a Wind sheet opened later starts with the shared values");SafeDispose(w2);SafeDispose(e);}
  Console.WriteLine("DesignLoadsFileTests passed: "+checks+" checks");
  /* close every window before leaving (the Windows runner returned a non-zero exit code with windows still open, as EarthworkFootingTests did) */
  Console.Out.Flush();foreach(var open in System.Windows.Forms.Application.OpenForms.Cast<System.Windows.Forms.Form>().ToList()){try{open.Hide();open.Dispose();}catch(Exception){}}
  System.Windows.Forms.Application.DoEvents();Environment.Exit(0);}}
