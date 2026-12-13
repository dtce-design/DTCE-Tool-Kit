using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Reflection;using System.Text;using System.Windows.Forms;using BeamScheduleFormatter;
/* the Wind Load sheet's "Wind load cases" tab and report pages, fed by Load Combinations through the wind-model link (v10.0.34) */
static class WindCasesTabTests {
 internal static void Occ(object form){var d=(System.Collections.Generic.Dictionary<string,System.Windows.Forms.Control>)typeof(BeamScheduleFormatter.DesignSheetForm).GetField("Inputs",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(form);System.Windows.Forms.Control c;if(d.TryGetValue("Importance",out c)&&((System.Windows.Forms.ComboBox)c).SelectedIndex<0)((System.Windows.Forms.ComboBox)c).SelectedIndex=3;if(d.TryGetValue("Category",out c)&&((System.Windows.Forms.ComboBox)c).SelectedIndex<0)((System.Windows.Forms.ComboBox)c).SelectedItem="III-V";}

 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;var ci=CultureInfo.InvariantCulture;
  /* a 30 x 24 m floor with a recess, floors at 0, 4 and 8 m, as STAAD copies the tables (no header row) */
  var nodes=new StringBuilder();var beams=new StringBuilder();var id=new Dictionary<string,int>();int n=0,m=0;double[] xs={0,6,12,18,24,30},zs={0,8,16,24},ys={0,4,8};Func<double,double,bool> exists=(x,z)=>!(z>16.5&&x>12.5&&x<17.5);
  foreach(var y in ys)foreach(var x in xs)foreach(var z in zs){if(!exists(x,z))continue;id[x+","+y+","+z]=++n;nodes.Append(n+"\t"+x.ToString("0.0000",ci)+"\t"+y.ToString("0.0000",ci)+"\t"+z.ToString("0.0000",ci)+"\n");}
  Func<string,int> J=k=>id.ContainsKey(k)?id[k]:0;
  foreach(var y in ys){for(int i=0;i+1<xs.Length;i++)foreach(var z in zs){int a=J(xs[i]+","+y+","+z),c=J(xs[i+1]+","+y+","+z);if(a>0&&c>0&&!(z==24&&xs[i]>=12&&xs[i+1]<=18))beams.Append(++m+"\t"+a+"\t"+c+"\t4\t0.0\n");}
   for(int j=0;j+1<zs.Length;j++)foreach(var x in xs){int a=J(x+","+y+","+zs[j]),c=J(x+","+y+","+zs[j+1]);if(a>0&&c>0)beams.Append(++m+"\t"+a+"\t"+c+"\t4\t0.0\n");}}
  foreach(var x in xs)foreach(var z in zs)for(int k=0;k+1<ys.Length;k++){int a=J(x+","+ys[k]+","+z),c=J(x+","+ys[k+1]+","+z);if(a>0&&c>0)beams.Append(++m+"\t"+a+"\t"+c+"\t4\t0.0\n");}
  DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes",nodes.ToString()},{"beams",beams.ToString()},{"all","1"},{"exempt","0"},{"titles","+X=LOAD 13 WL+X CASE 1\n+Z=LOAD 15 WL+Z CASE 1"}});
  Dictionary<string,string> titles;bool all,exempt;var model=WindDesignForm.LinkedModel(out titles,out all,out exempt);
  Check(model!=null&&model.Joints.Count==n&&model.Members.Count==m&&titles["+X"]=="LOAD 13 WL+X CASE 1"&&all&&!exempt,"model and titles through the link");
  var types=new List<WindFaceTypes>();foreach(var tr in new[]{"+X","-X","+Z","-Z"}){var t=new WindFaceTypes{Travel=tr,Ww=types.Count*3+1,Lw=types.Count*3+2,Sw=types.Count*3+3,Top=8,Leeward=1,Side=2};t.WwInt.Add(3);t.WwHeig.Add(8);types.Add(t);}
  var form=new WindDesignForm();Occ(form);form.Show();for(int i=0;i<20;i++)Application.DoEvents();
  typeof(WindDesignForm).GetMethod("UpdateWindCases",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,new object[]{types});
  var panel=(FlowLayoutPanel)typeof(WindDesignForm).GetField("windCasePanel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
  Check(panel.Controls.Count==24,"one figure per wind load case on the tab: Case 1 x 4, Case 2 x 8, Case 3 x 4, Case 4 x 8 ("+panel.Controls.Count+")");
  /* owner (28 November 2026, "bat naginsert na ako ng .std file pero walang nagpapakita sa wind load load cases"): the Wind sheet calculated
     before the model was opened in Load Combinations draws the cases when its tab is shown again, without another Calculate */
  {var bf=BindingFlags.Instance|BindingFlags.NonPublic;var keep=DesignLoadsLink.Get("wind-model");DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes",""},{"beams",""}});
   typeof(WindDesignForm).GetMethod("UpdateWindCases",bf).Invoke(form,new object[]{types});Check(panel.Controls.Count==0,"no model: no figures");
   DesignLoadsLink.Set("wind-model",keep);typeof(WindDesignForm).GetMethod("RefreshWindCases",bf).Invoke(form,null);Check(panel.Controls.Count==24,"model opened later: the cases show on the tab ("+panel.Controls.Count+")");}
  /* owner (29 November 2026, "bat wala pa din laman yung wind load cases ko?"): a Wind sheet opened from a file (not calculated in this session)
     draws the cases from the face types it sent before (link wind-staad) */
  {var bf=BindingFlags.Instance|BindingFlags.NonPublic;DesignLoadsLink.Set("wind-staad",types.ToDictionary(t=>t.Travel,t=>t.Pack()));var f2=new WindDesignForm();Occ(f2);f2.Show();for(int i=0;i<20;i++)Application.DoEvents();
   var bc=(CheckBox)((Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(f2))["BuildingEnabled"];bc.Checked=false;typeof(WindDesignForm).GetMethod("RefreshWindCases",bf).Invoke(f2,null);var p2=(FlowLayoutPanel)typeof(WindDesignForm).GetField("windCasePanel",bf).GetValue(f2);
   Check(p2.Controls.Count==0,"building pressures off: no cases from the old link");
   bc.Checked=true;typeof(WindDesignForm).GetMethod("RefreshWindCases",bf).Invoke(f2,null);
   /* v16.1.14: the opened sheet takes its building from the linked STAAD model when it is shown (Shown / Activated on Windows); a sheet that
      recalculated from that geometry draws its own cases (more when the model roof adds the -GCpi twins), otherwise the wind-staad link's 24 */
   var own=typeof(WindDesignForm).GetField("lastCaseTypes",bf).GetValue(f2);
   Check(own==null?p2.Controls.Count==24:p2.Controls.Count>=24,"opened sheet, no Calculate: the cases show ("+(own==null?"from the wind-staad link":"recalculated from the model geometry")+", "+p2.Controls.Count+")");f2.Close();f2.Dispose();}
  /* each figure is its own case, read from its STAAD text (v10.0.39, owner: "isa isahin mo based din kung ilan wind load cases") */
  {var figs=(List<WindLoadCaseFigure>)typeof(WindDesignForm).GetField("loadFigs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
   /* 24 cases, or 28 when the sheet recalculated from the STAAD model geometry (v16.1.14) and its roof adds the four Case 1 -GCpi twins (1B) */
   int n1b=figs.Count(f=>f.Key.StartsWith("1B"));
   Check(figs.Select(f=>f.Key).Distinct().Count()==figs.Count&&figs.Count==24+n1b&&(n1b==0||n1b==4)&&figs[0].Key=="+X"&&figs[0].Title=="LOAD 13 WL+X CASE 1","case keys in load case order, linked titles ("+figs.Count+" figures, "+figs.Select(f=>f.Key).Distinct().Count()+" keys; first "+(figs.Count>0?figs[0].Key+" / "+figs[0].Title:"-")+"; "+string.Join(", ",figs.Select(f=>f.Title).Take(30))+")");
   Check(figs.Where(f=>f.Key.StartsWith("2")||f.Key.StartsWith("4")).All(f=>f.Text.Contains("JOINT LOAD")),"Cases 2 and 4 carry their torsion couple");
   Check(figs.Where(f=>f.Key.StartsWith("3")).All(f=>!f.Text.Contains("JOINT LOAD")),"Case 3 has no torsion");
   using(var b0=new System.Drawing.Bitmap(1,1))using(var g0=System.Drawing.Graphics.FromImage(b0))foreach(var f in figs){float h=f.Height(g0,600,10);Check(h>100&&h<2000,"figure height "+f.Key+" "+h);}
   foreach(var f in figs){var bmp=new System.Drawing.Bitmap(620,1400);using(var g=System.Drawing.Graphics.FromImage(bmp)){g.Clear(System.Drawing.Color.White);f.Draw(g,new System.Drawing.RectangleF(10,10,600,1380),10);}
    if(Environment.GetEnvironmentVariable("WC_SHOT")!=null)bmp.Save(Environment.GetEnvironmentVariable("WC_SHOT")+"/case"+f.Key.Replace("+","p").Replace("-","m")+".png");bmp.Dispose();}checks++;}
  /* v10.0.42 (owner: "pero yung kzt di pa din naka align sa faces ng building"): terrain saved for N, NE, E ... in a sheet whose ridge
     azimuth is 30° is assessed again for the faces once the sheet has opened (before, the check ran while Restoring and was skipped) */
  {form.Hide();/* the stand-in terrain has no rays to draw */var bf=BindingFlags.Instance|BindingFlags.NonPublic;var inputs=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(form);
   /* v16.1.13 (owner: "automatic na sana i-on yung building pressure, alisin mo na yung check box"): on and hidden; an older sheet saved off opens on */
   {var fresh=new WindDesignForm();var fi=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(fresh);var fb=(CheckBox)fi["BuildingEnabled"];
    Check(fb.Checked&&!fb.Visible,"building pressures on, check box hidden in a new sheet");Check(fi["RidgeAzimuth"].Text=="0","ridge azimuth 0 in a new sheet");
    fb.Checked=false;try{typeof(WindDesignForm).GetMethod("AfterRestore",bf).Invoke(fresh,null);}catch(TargetInvocationException){/* no occupancy chosen: Restore shows that in the status line */}Check(fb.Checked&&!fb.Visible,"an older sheet saved with building pressures off opens with them on");fresh.Dispose();}
   ((CheckBox)inputs["BuildingEnabled"]).Checked=true;inputs["RidgeAzimuth"].Text="30";var restoring=typeof(DesignSheetForm).GetField("Restoring",bf);
   typeof(WindDesignForm).GetField("terrain",bf).SetValue(form,new WindTerrain{Offset=0});var realigning=typeof(WindDesignForm).GetField("realigning",bf);
   Check(Math.Abs((double)typeof(WindDesignForm).GetMethod("TerrainOffset",bf).Invoke(form,null)-30)<1e-9,"terrain offset for a 30° ridge");
   restoring.SetValue(form,true);typeof(WindDesignForm).GetMethod("RealignTerrain",bf).Invoke(form,null);for(int i=0;i<5;i++)Application.DoEvents();
   Check((bool)realigning.GetValue(form),"realignment started while the sheet is restoring (it waits for the end of Restore)");restoring.SetValue(form,false);
   var sw=System.Diagnostics.Stopwatch.StartNew();while((bool)realigning.GetValue(form)&&sw.ElapsedMilliseconds<15000){Application.DoEvents();System.Threading.Thread.Sleep(20);}
   Check(!form.IsDisposed,"open after the realignment");Check(!(bool)realigning.GetValue(form),"realignment ran after the sheet opened");((CheckBox)inputs["BuildingEnabled"]).Checked=false;typeof(WindDesignForm).GetField("terrain",bf).SetValue(form,null);form.Show();}
  var pages=(TabControl)typeof(DesignSheetForm).GetField("Pages",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);Func<Control,IEnumerable<TabPage>> allPages=null;allPages=c=>c.Controls.Cast<Control>().SelectMany(x=>(x is TabPage?new[]{(TabPage)x}:new TabPage[0]).Concat(allPages(x)));
  Check(allPages(form).Any(p=>p.Text=="Wind load cases"),"Wind load cases tab in the Wind Load sheet (disposed "+form.IsDisposed+", controls "+form.Controls.Count+")");
  var doc=new CalculationDocument("t");typeof(WindDesignForm).GetMethod("AddWindCasePages",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,new object[]{doc});
  Check(doc.Sheets.Count>=8&&doc.Sheets.Count<=26,"report pages: the 24 cases flow over the pages, then the torsion table ("+doc.Sheets.Count+")");
  if(Environment.GetEnvironmentVariable("WC_SHOT")!=null)for(int k=0;k<doc.Sheets.Count;k++)using(var pb=new System.Drawing.Bitmap(1190,1684)){using(var g=System.Drawing.Graphics.FromImage(pb)){g.Clear(System.Drawing.Color.White);g.ScaleTransform(2,2);doc.Sheets[k](g);}pb.Save(Environment.GetEnvironmentVariable("WC_SHOT")+"/page"+k+".png");}
  using(var bmp=new System.Drawing.Bitmap(595,842))using(var g=System.Drawing.Graphics.FromImage(bmp))foreach(var s in doc.Sheets)s(g);checks++;
  var lc=new LoadCombinationsForm();lc.Show();for(int i=0;i<20;i++)Application.DoEvents();
  var lp=(TabControl)typeof(DesignSheetForm).GetField("Pages",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lc);Check(!lp.TabPages.Cast<TabPage>().Any(p=>p.Text=="Wind load cases"),"no Wind load cases tab in Load Combinations any more");
  /* automatic torsion exemption (ASCE 7-10 Appendix D, D1.1): one storey with h <= 9.1 m only */
  {var li=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lc);var ex=typeof(LoadCombinationsForm).GetMethod("TorsionExempt",BindingFlags.Instance|BindingFlags.NonPublic);
   ((Control)li["StaadInput"]).Text=nodes.ToString().Replace("\n","\r\n");((Control)li["StaadBeams"]).Text=beams.ToString().Replace("\n","\r\n");Check(!(bool)ex.Invoke(lc,null),"three levels, 8 m: torsional cases included");
   /* one model for the sheet: redundancy / torsion read the Primary loads tab's tables */
   var rt=typeof(LoadCombinationsForm).GetMethod("RhoTexts",BindingFlags.Instance|BindingFlags.NonPublic);var args=new object[]{null,null};rt.Invoke(lc,args);var mt=(string)args[0];
   Check(RedundancyFactor.HasModel(mt)&&RedundancyFactor.ReadModel(mt).Joints.Count==n&&RedundancyFactor.ReadModel(mt).Members.Count==m,"rho / Ax use the model of the Primary loads tab");
   var one=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 12 0 0; 3 12 0 8; 4 0 0 8; 5 0 4 0; 6 12 4 0; 7 12 4 8; 8 0 4 8;\nMEMBER INCIDENCES\n1 1 5; 2 2 6; 3 3 7; 4 4 8; 5 5 6; 6 6 7; 7 7 8; 8 8 5;\nSUPPORTS\n");
   ((Control)li["StaadBeams"]).Text="";((Control)li["StaadInput"]).Text=one.ToString().Replace("\n","\r\n");Check((bool)ex.Invoke(lc,null),"one storey, 4 m: exempt (Cases 1 and 3 only)");}
  foreach(Form f in Application.OpenForms.Cast<Form>().ToList())f.Close();form.Dispose();lc.Dispose();
  /* owner (29 November 2026, "wala padin lumalabas sa load cases ng wind"): the .std on the Primary loads tab reaches the Wind sheet
     straight from the open Load Combinations sheet, also when the link file has no model; a NUL in the pasted text no longer stops the link */
  {var bf=BindingFlags.Instance|BindingFlags.NonPublic;DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes",""},{"beams",""}});
   var std=new StringBuilder("STAAD SPACE\nSET NL 500\nUNIT METER KN\nJOINT COORDINATES\n");int jn=0;var jid=new Dictionary<string,int>();
   foreach(var y in new[]{0.0,4,8}){var line=new StringBuilder();foreach(var x in new[]{0.0,6,12})foreach(var z in new[]{0.0,8}){jid[x+","+y+","+z]=++jn;line.Append(jn+" "+x.ToString(ci)+" "+y.ToString(ci)+" "+z.ToString(ci)+"; ");}std.Append(line+"\n");}
   std.Append("MEMBER INCIDENCES\n");int mn=0;foreach(var y in new[]{4.0,8}){foreach(var z in new[]{0.0,8}){std.Append(++mn+" "+jid["0,"+y+","+z]+" "+jid["6,"+y+","+z]+"; ");std.Append(++mn+" "+jid["6,"+y+","+z]+" "+jid["12,"+y+","+z]+";\n");}foreach(var x in new[]{0.0,6,12})std.Append(++mn+" "+jid[x+","+y+",0"]+" "+jid[x+","+y+",8"]+";\n");}
   foreach(var x in new[]{0.0,6,12})foreach(var z in new[]{0.0,8}){std.Append(++mn+" "+jid[x+",0,"+z]+" "+jid[x+",4,"+z]+";\n");std.Append(++mn+" "+jid[x+",4,"+z]+" "+jid[x+",8,"+z]+";\n");}
   std.Append("SUPPORTS\n1 TO 6 FIXED\nFINISH\n\0");
   var lc5=new LoadCombinationsForm();lc5.Show();for(int i=0;i<30;i++)Application.DoEvents();var li=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(lc5);li["StaadInput"].Text=std.ToString();for(int i=0;i<60;i++)Application.DoEvents();
   Check(LoadCombinationsForm.Current==lc5,"the open Load Combinations sheet is found");
   var lk=DesignLoadsLink.Get("wind-model");Check(lk!=null&&lk["nodes"].Contains("JOINT COORDINATES")&&!lk["nodes"].Contains("\0"),"a NUL in the .std no longer stops the link");
   DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes",""},{"beams",""}});Dictionary<string,string> t5;bool a5,e5;var m5=WindDesignForm.LinkedModel(out t5,out a5,out e5);
   Check(m5!=null&&m5.Joints.Count==18,"no model in the link file: read from the open Load Combinations sheet ("+(m5==null?0:m5.Joints.Count)+" joints)");
   var f5=new WindDesignForm();Occ(f5);f5.Show();for(int i=0;i<20;i++)Application.DoEvents();typeof(WindDesignForm).GetMethod("UpdateWindCases",bf).Invoke(f5,new object[]{types});
   var p5=(FlowLayoutPanel)typeof(WindDesignForm).GetField("windCasePanel",bf).GetValue(f5);Check(p5.Controls.Count==24,"the cases show ("+p5.Controls.Count+")");f5.Close();f5.Dispose();lc5.Close();lc5.Dispose();}
  /* owner (29 November 2026, "clinick ko naman calculate"): when Calculate cannot make the STAAD wind data, the tab says why */
  /* last (it empties the wind-model link, and the open sheet then cleared its figures): without a STAAD model: a new sheet with the linked model takes its building from it (v16.1.14) and may then make the cases, depending on
     when Windows runs Shown / Activated (the test failed now and then) */
  {var bf=BindingFlags.Instance|BindingFlags.NonPublic;var keepModel=DesignLoadsLink.Get("wind-model");DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes",""},{"beams",""}});var f3=new WindDesignForm();Occ(f3);f3.Show();for(int i=0;i<20;i++)Application.DoEvents();
   typeof(WindDesignForm).GetMethod("RefreshStaadWind",bf).Invoke(f3,null);var note=(Label)typeof(WindDesignForm).GetField("windCaseNote",bf).GetValue(f3);
   Check(note.Text.StartsWith("No wind load cases yet: "),"Calculate stopped: the reason is on the tab ("+note.Text+")");f3.Close();f3.Dispose();DesignLoadsLink.Set("wind-model",keepModel);}
  Console.WriteLine("WindCasesTabTests passed: "+checks+" checks");Environment.Exit(0);}
}
