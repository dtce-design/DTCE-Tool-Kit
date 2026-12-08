using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* STAAD workspace, Floor Diaphragm (owner, 29 November 2026: "pwede na ikaw magbibigay ng control node? based sa std file ko") */
static class FloorDiaphragmTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static void Near(double a,double b,string what){Check(Math.Abs(a-b)<0.02,what+" ("+a+" vs "+b+")");}
 /* one storey 4 m, a 12 x 6 m floor (two 6 x 6 m panels) with a floor load on the whole floor and joint loads on the right */
 static string Std(string extra){return "STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 12 0 0; 4 0 0 6; 5 6 0 6; 6 12 0 6;\n11 0 4 0; 12 6 4 0; 13 12 4 0; 14 0 4 6; 15 6 4 6; 16 12 4 6;\n"+
  "MEMBER INCIDENCES\n1 11 12; 2 12 13; 3 14 15; 4 15 16; 5 11 14; 6 12 15; 7 13 16;\n11 1 11; 12 2 12; 13 3 13; 14 4 14; 15 5 15; 16 6 16;\n"+
  "DEFINE REFERENCE LOADS\nLOAD R1 LOADTYPE DEAD TITLE DL\nFLOOR LOAD\nYRANGE 3.9 4.1 FLOAD -5 GY\n"+extra+"END DEFINE REFERENCE LOADS\nFINISH\n";}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  /* uniform floor: CM at the middle (6, 3), control node = a floor joint at 6 m (12 or 15), 3 m away */
  var t=Std("");var m=RedundancyFactor.ReadModel(t);List<string> notes;var w=StoreyWeights.Compute(t,m,false,out notes);var lv=FloorDiaphragm.Levels(m,w);
  Check(lv.Count==1,"one floor level");Near(lv[0].W,5*72,"W = 5 kPa x 72 m2");Near(lv[0].Cx,6,"CM x in the middle");Near(lv[0].Cz,3,"CM z in the middle");
  Check(lv[0].Control==12||lv[0].Control==15,"control node at x = 6 ("+lv[0].Control+")");Near(lv[0].Distance,3,"3 m from the CM");Check(lv[0].Joints.Count==6&&lv[0].Parts==1,"6 floor joints, one block");
  /* 360 kN more at joint 16 (12, 6): CM = (6*360 + 12*360)/720 = 9, z = (3*360 + 6*360)/720 = 4.5; nearest joint 16? (12,6) is 3.35 m; 15 (6,6) is 3.35 m; 13 (12,0) 5.4 */
  var t2=Std("JOINT LOAD\n16 FY -360\n");var m2=RedundancyFactor.ReadModel(t2);var lv2=FloorDiaphragm.Levels(m2,StoreyWeights.Compute(t2,m2,false,out notes));
  Near(lv2[0].Cx,9,"heavier right corner pulls the CM: x");Near(lv2[0].Cz,4.5,"z");Check(lv2[0].Control==15||lv2[0].Control==16,"control node next to the CM ("+lv2[0].Control+")");
  var s=FloorDiaphragm.Staad(m2,lv2);Check(s.Contains("FLOOR DIAPHRAGM")&&s.Contains("DIA 1 TYPE RIG HEI 4\nBASE 0\nCHECK SOFT STORY ASCE7")&&!s.Contains("DEPENDENT")&&FloorDiaphragm.Staad(m2,lv2,true).Contains("DEPENDENT ZX CONTROL "+lv2[0].Control+" JOINT ")&&!FloorDiaphragm.Staad(m2,lv2,true).Contains("FLOOR DIAPHRAGM\n")&&s.Contains("CM x = 9 z = 4.5"),"STAAD text: "+s.Replace("\n"," | "));
  {var dt=FloorDiaphragm.Staad(m2,lv2,true);Check(!dt.Contains("\nBASE")&&!dt.Contains("\nCHECK SOFT")&&!dt.Contains("\nFLOOR DIAPHRAGM"),"DEPENDENT text: no BASE, CHECK SOFT STORY or FLOOR DIAPHRAGM");Check(StaadCombinations.UsesDependentFloors(t2+dt)&&!StaadCombinations.UsesDependentFloors(t2+FloorDiaphragm.Staad(m2,lv2,false)),"the model text tells DEPENDENT floors from FLOOR DIAPHRAGM");}
  /* 1 December 2026: the block sets the length unit alone (UNIT METER, no forced KN) and ends with a real UNIT line back to the model's unit */
  {Check(s.Contains("UNIT METER\nFLOOR DIAPHRAGM")&&!s.Contains("METER KN")&&s.TrimEnd().Split('\n').Last()=="UNIT METER","FLOOR DIAPHRAGM block: UNIT METER before, UNIT METER after ("+s.Replace("\n"," | ")+")");
   string tmm=t2.Replace("UNIT METER KN\nJOINT","UNIT MMS KN\nJOINT");string sm=FloorDiaphragm.Staad(m2,lv2,false,tmm);Check(sm.TrimEnd().Split('\n').Last()=="UNIT MMS","model in MMS: the block returns to UNIT MMS ("+sm.Replace("\n"," | ")+")");
   string tno=t2.Replace("UNIT METER KN\n","");string sn=FloorDiaphragm.Staad(m2,lv2,false,tno);Check(sn.Contains("taken as metres")&&sn.Contains("no model UNIT line to restore")&&sn.Split('\n').Count(l=>l.StartsWith("UNIT"))==1,"no UNIT line in the model: said so, UNIT METER only ("+sn.Replace("\n"," | ")+")");
   var mk=RedundancyFactor.ReadModel(t2.Replace("UNIT METER KN\nJOINT","UNIT MMS KN\nJOINT"));Check(FloorDiaphragm.Staad(mk,lv2).TrimEnd().Split('\n').Last()=="UNIT MMS","without the text: back to the coordinate unit");}
  Check(FloorDiaphragm.Ranges(new[]{1,2,3,5,7,8})=="1 TO 3 5 7 8","joint ranges");
  /* two separate blocks at one level (owner, 30 November 2026: "pano if ganito?" - CM in the empty space between them): each block its own diaphragm */
  {string t5="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 6 0 0; 3 0 0 6; 4 6 0 6; 5 30 0 0; 6 36 0 0; 7 30 0 6; 8 36 0 6;\n11 0 4 0; 12 6 4 0; 13 0 4 6; 14 6 4 6; 15 30 4 0; 16 36 4 0; 17 30 4 6; 18 36 4 6;\n"+
    "MEMBER INCIDENCES\n1 11 12; 2 13 14; 3 11 13; 4 12 14; 5 15 16; 6 17 18; 7 15 17; 8 16 18;\n11 1 11; 12 2 12; 13 3 13; 14 4 14; 15 5 15; 16 6 16; 17 7 17; 18 8 18;\n"+
    "DEFINE REFERENCE LOADS\nLOAD R1 LOADTYPE DEAD TITLE DL\nFLOOR LOAD\nYRANGE 3.9 4.1 FLOAD -5 GY\nJOINT LOAD\n18 FY -180\nEND DEFINE REFERENCE LOADS\nFINISH\n";
   var m5=RedundancyFactor.ReadModel(t5);var lv5=FloorDiaphragm.Levels(m5,StoreyWeights.Compute(t5,m5,false,out notes));
   Check(lv5.Count==2&&lv5.All(x=>x.Parts==2),"two blocks at the level ("+lv5.Count+")");var a5=lv5.First(x=>x.Cx<20);var b5=lv5.First(x=>x.Cx>20);
   Near(a5.W,180,"block 1 W = 5 x 36");Near(a5.Cx,3,"block 1 CM x");Near(a5.Cz,3,"block 1 CM z");Check(a5.Joints.All(j=>j>=11&&j<=14)&&new[]{11,12,13,14}.Contains(a5.Control),"block 1 control node in block 1");
   Near(b5.W,360,"block 2 W = 180 + 180 at joint 18");Near(b5.Cx,34.5,"block 2 CM x pulled to joint 18");Check(new[]{15,16,17,18}.Contains(b5.Control),"block 2 control node in block 2");
   var s5=FloorDiaphragm.Staad(m5,lv5);Check(s5.Contains("DIA 1 TYPE RIG HEI 4 JOINT ")&&s5.Contains("DIA 2 TYPE RIG HEI 4 JOINT ")&&FloorDiaphragm.Staad(m5,lv5,true).Split('\n').Count(l=>l.StartsWith("DEPENDENT ZX CONTROL"))==2&&s5.Contains("block 2 of 2"),"one diaphragm per block: "+s5.Replace("\n"," | "));}
  /* the STAAD workspace: one .std for both tools */
  var ws=new StaadToolsForm();ws.Show();for(int i=0;i<10;i++)Application.DoEvents();Check(ws.Main.TabPages.Cast<TabPage>().Select(p=>p.Text).SequenceEqual(new[]{"Beam Offsets","Floor Diaphragm"}),"STAAD workspace main tabs");
  ws.Diaphragm.ModelBox.Text=t2;ws.Diaphragm.Read();for(int i=0;i<5;i++)Application.DoEvents();Check(ws.Diaphragm.Levels.Count==1&&ws.Diaphragm.OutputText.Contains("FLOOR DIAPHRAGM")&&!ws.Diaphragm.OutputText.Contains("DEPENDENT"),"Floor Diaphragm tab reads the model");
  Check(ws.Offsets.ModelBox.Text==t2,"the .std read on one tab is in the other");
  using(var bmp=new System.Drawing.Bitmap(800,600)){ws.Diaphragm.Plan.Size=new System.Drawing.Size(800,600);ws.Diaphragm.Plan.DrawToBitmap(bmp,new System.Drawing.Rectangle(0,0,800,600));}
  /* openings (owner, 30 November 2026: "pano magseselect ng mga opening sa diaphragm"): clicking the left panel marks it as an opening -
     its floor load leaves the weight and the CM moves to the right panel (x = 9); a second click unmarks it */
  ws.Diaphragm.ModelBox.Text=t;ws.Diaphragm.Read();for(int i=0;i<5;i++)Application.DoEvents();ws.Diaphragm.TogglePanel(3,3);
  var lo=ws.Diaphragm.Levels[0];Check(lo.Openings.Count==1,"one opening picked");Near(lo.W,5*36,"W without the opening");Near(lo.Cx,9,"CM moves to the loaded panel");Near(lo.OpeningShare,0.5,"opening = 50 % of the floor");
  Check(ws.Diaphragm.OutputText.Contains("1 opening(s)")&&ws.Diaphragm.OutputText.Contains("leave them out of the FLOOR LOAD"),"STAAD comments name the opening");
  using(var bmp=new System.Drawing.Bitmap(800,600)){ws.Diaphragm.Plan.DrawToBitmap(bmp,new System.Drawing.Rectangle(0,0,800,600));}
  ws.Diaphragm.TogglePanel(3,3);Check(ws.Diaphragm.Levels[0].Openings.Count==0&&ws.Diaphragm.Picked.Count==0,"a second click unmarks it");Near(ws.Diaphragm.Levels[0].Cx,6,"CM back in the middle");
  /* an OPEN member group of the .std frames an opening too */
  var t3=Std("").Replace("DEFINE REFERENCE LOADS","START GROUP DEFINITION\nMEMBER\n_OPEN1 1 3 5 6\nEND GROUP DEFINITION\nDEFINE REFERENCE LOADS");var m3=RedundancyFactor.ReadModel(t3);var lv3=FloorDiaphragm.Levels(m3,StoreyWeights.Compute(t3,m3,false,out notes));
  Check(lv3.Count==1&&lv3[0].Openings.Count==1,"OPEN member group = opening");Near(lv3[0].Cx,9,"CM without the grouped opening");
  /* v16.3.31 (owner, 8 December 2026: "Ayusin mo lahat ng tabs sheets workspaces"): the STAAD work in the project and as its own file */
  {Func<Control,IEnumerable<Control>> all=null;all=c=>new[]{c}.Concat(c.Controls.Cast<Control>().SelectMany(x=>all(x)));var sv=all(ws).OfType<Button>().FirstOrDefault(b=>b.Text==ScopeBar.SaveText);var menu=sv==null?null:sv.Tag as ContextMenuStrip;
   Check(menu!=null&&menu.Items.OfType<ToolStripMenuItem>().Any(i=>i.Text=="Save the STAAD work only (separate file)…")&&all(ws).OfType<Button>().Where(b=>b.Text==ScopeBar.OpenText).Select(b=>b.Tag as ContextMenuStrip).Any(om=>om!=null&&om.Items.OfType<ToolStripMenuItem>().Any(i=>i.Text=="Open a separate STAAD work file…"))&&all(ws).OfType<Button>().Any(b=>b.Text==ScopeBar.PrintText),"STAAD Save ▾ / Print ▾");
   ProjectFiles.Suspended=true;/* no entry in the saved-file list of the current project */ws.Diaphragm.TogglePanel(3,3);ws.Diaphragm.Storage.Checked=true;ws.Diaphragm.KindBox.SelectedIndex=1;Check(ws.CanSaveToProject&&ws.ProjectKind=="staad","STAAD saves into the project");
   string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"dtce-staad-"+Guid.NewGuid().ToString("N")+".staad.xml");ws.SaveToProject(file).Wait();Check(!ws.ProjectDirty,"saved = not dirty");
   var back=new StaadToolsForm();back.Show();for(int i=0;i<5;i++)Application.DoEvents();back.OpenFile(file);for(int i=0;i<5;i++)Application.DoEvents();
   Check(back.Offsets.ModelBox.Text.Replace("\r\n","\n")==t.Replace("\r\n","\n")&&back.Diaphragm.ModelBox.Text==back.Offsets.ModelBox.Text,"model text back in both tools");
   Check(back.Diaphragm.Picked.Count==1&&back.Diaphragm.Storage.Checked&&back.Diaphragm.KindBox.SelectedIndex==1&&back.Diaphragm.Levels.Count==1&&back.Diaphragm.Levels[0].Openings.Count==1,"opening, LL3 and the diaphragm choice back");
   Check(!back.ProjectDirty&&ProjectPackage.FileName("staad")=="project.staad.xml","opened = not dirty; project part name");back.Close();System.IO.File.Delete(file);
   ws.Diaphragm.TogglePanel(3,3);}
  ws.Close();Console.WriteLine("FloorDiaphragmTests passed: "+checks+" checks");Environment.Exit(0);}
}
