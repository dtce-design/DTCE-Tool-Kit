using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Text;using System.Windows.Forms;using BeamScheduleFormatter;
/* storey seismic weights from the STAAD model: DL + 0.25 LL3 (owner, 29 November 2026: "kunin na lang sa model yung dead load weight"; LL3 storage, optional) */
static class StoreyWeightsTests {
 internal static void Occ(object form){var d=(System.Collections.Generic.Dictionary<string,System.Windows.Forms.Control>)typeof(BeamScheduleFormatter.DesignSheetForm).GetField("Inputs",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(form);System.Windows.Forms.Control c;if(d.TryGetValue("Importance",out c)&&((System.Windows.Forms.ComboBox)c).SelectedIndex<0)((System.Windows.Forms.ComboBox)c).SelectedIndex=3;if(d.TryGetValue("Category",out c)&&((System.Windows.Forms.ComboBox)c).SelectedIndex<0)((System.Windows.Forms.ComboBox)c).SelectedItem="III-V";}

 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static void Near(double a,double b,string what){Check(Math.Abs(a-b)<1e-6*Math.Max(1,Math.Abs(b)),what+" ("+a+" vs "+b+")");}
 internal static string Std(bool ll3){return Std(ll3,0);}
 /* dy shifts the whole model (basements below Y = 0) */
 internal static string Std(bool ll3,int dy){Func<double,string> Y=v=>(v+dy).ToString(System.Globalization.CultureInfo.InvariantCulture);var b=new StringBuilder("STAAD SPACE\nINPUT WIDTH 79\nUNIT METER KN\nJOINT COORDINATES\n");int n=0;var id=new Dictionary<string,int>();
  foreach(var y in new[]{0,4,8})foreach(var x in new[]{0,6})foreach(var z in new[]{0,8}){id[x+","+y+","+z]=++n;b.Append(n+" "+x+" "+(y+dy)+" "+z+"; ");}b.Append("\nMEMBER INCIDENCES\n");int m=0;var beams=new List<int>();var cols=new List<int>();
  foreach(var y in new[]{4,8}){foreach(var z in new[]{0,8}){beams.Add(++m);b.Append(m+" "+id["0,"+y+","+z]+" "+id["6,"+y+","+z]+";\n");}foreach(var x in new[]{0,6}){beams.Add(++m);b.Append(m+" "+id[x+","+y+",0"]+" "+id[x+","+y+",8"]+";\n");}}
  foreach(var x in new[]{0,6})foreach(var z in new[]{0,8})foreach(var y in new[]{0,4}){cols.Add(++m);b.Append(m+" "+id[x+","+y+","+z]+" "+id[x+","+(y+4)+","+z]+";\n");}
  b.Append("DEFINE MATERIAL START\nISOTROPIC CONCRETE\nE 2.17e+07\nPOISSON 0.17\nDENSITY 24\nEND DEFINE MATERIAL\n");
  b.Append("MEMBER PROPERTY AMERICAN\n"+beams.Min()+" TO "+beams.Max()+" PRIS YD 0.5 ZD 0.3\n"+cols.Min()+" TO "+cols.Max()+" PRIS YD 0.4 ZD 0.4\nCONSTANTS\nMATERIAL CONCRETE ALL\nSUPPORTS\n1 TO 4 FIXED\n");
  b.Append("START GROUP DEFINITION\nMEMBER\n_WALL 3 -\n4\nEND GROUP DEFINITION\n");
  b.Append("DEFINE REFERENCE LOADS\nLOAD R1 LOADTYPE DEAD TITLE DL\nSELFWEIGHT Y -1\nMEMBER LOAD\n1 -\n2 UNI GY -5\n_WALL UNI GY -2\nFLOOR LOAD\nYRANGE "+Y(3.9)+" "+Y(4.1)+" FLOAD -3 GY\nYRANGE "+Y(7.9)+" "+Y(8.1)+" FY -2\nLOAD R2 LOADTYPE LIVE TITLE LL1\nFLOOR LOAD\nYRANGE "+Y(3.9)+" "+Y(4.1)+" FY -2.4\nLOAD R3 LOADTYPE LIVE TITLE LL2\nFLOOR LOAD\nYRANGE "+Y(7.9)+" "+Y(8.1)+" FY -6\n");
  if(ll3)b.Append("LOAD R4 LOADTYPE LIVE TITLE LL3\nFLOOR LOAD\nYRANGE "+Y(3.9)+" "+Y(4.1)+" FY -10\n");b.Append("END DEFINE REFERENCE LOADS\nLOAD 1 LOADTYPE DEAD TITLE DL\nREFERENCE LOAD\nR1 1.0\nPERFORM ANALYSIS\nFINISH\n");return b.ToString();}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  var text=Std(true);var model=RedundancyFactor.ReadModel(text);List<string> notes;var w=StoreyWeights.Compute(text,model,out notes);
  Check(w.Count==2&&Math.Abs(w[0].Level-4)<1e-9&&Math.Abs(w[1].Level-8)<1e-9,"two storeys at 4 and 8 m");
  /* level 4: beams 28 m x 0.15 x 24 = 100.8, half of the 8 columns 4 x 4 x 0.16 x 24 x (1/2 + 1/2) = 61.44, floor 3 x 48 = 144 */
  /* walls: members 1, 2 (6 m, list on two lines) at 5 kN/m and group _WALL (3, 4: 8 m) at 2 kN/m = 60 + 32 */Near(w[0].Dead,100.8+61.44+144+92,"dead load at 4 m with the wall loads");Near(w[0].Storage,480,"storage LL3 at 4 m");Near(w[0].W,398.24+120,"W = DL + 0.25 LL3 at 4 m");
  Near(w[1].Dead,100.8+30.72+96,"dead load at 8 m (roof: half the upper columns)");Near(w[1].W,227.52,"no LL2 / LL1 in W");
  Check(StoreyWeights.Lines(w)=="4 518.2\r\n8 227.5"&&StoreyWeights.Levels(w)=="4@518.2, 8@227.5","lines for the irregularity check and the Earthquake levels");
  var w2=StoreyWeights.Compute(Std(false),RedundancyFactor.ReadModel(Std(false)),out notes);Near(w2[0].W,398.24,"no LL3: W = DL");
  /* everything in the DL reference load (owner, 29 November 2026: "lahat ng nasa reference load DL ang isama mo"): TRAP 1 -> 3 kN/m on member 3 (8 m) = 16 kN;
     a line the app cannot read is named in the notes */
  {string t4=Std(false).Replace("_WALL UNI GY -2\n","_WALL UNI GY -2\n3 TRAP GY -1 -3\n4 STRANGE 5\n");var w4=StoreyWeights.Compute(t4,RedundancyFactor.ReadModel(t4),out notes);
   Near(w4[0].W,398.24+16,"TRAP member load counted");Check(notes.Any(n=>n.Contains("not counted")&&n.Contains("STRANGE")),"an unread dead load line is named ("+string.Join(" / ",notes)+")");}
  /* audit fixes (1 December 2026) on small made-up models */
  {Func<string,List<StoreyWeight>> Run=t=>{List<string> nn;return StoreyWeights.Compute(t,RedundancyFactor.ReadModel(t),out nn);};string b0=Std(false);
   /* ELEMENT INCIDENCES SHELL: the plates are read (slab 6 x 8 x 0.15 x 24 = 172.8 kN at 4 m) */
   {string t=b0.Replace("DEFINE MATERIAL START","ELEMENT INCIDENCES SHELL\n101 5 6 8 7;\nELEMENT PROPERTY\n101 THICKNESS 0.15\nDEFINE MATERIAL START");var r=Run(t);Near(r[0].Dead,398.24+172.8,"ELEMENT INCIDENCES SHELL: plate selfweight counted");Near(r[1].Dead,227.52,"SHELL plates: roof unchanged");}
   /* FLOOR LOAD at a level that is not a storey level (roof without DIA): it goes to the nearest storey, CM kept */
   {string t=b0.Replace("START GROUP DEFINITION","FLOOR DIAPHRAGM\nDIA 1 TYPE RIG HEI 4\nBASE 0\nSTART GROUP DEFINITION");var r=Run(t);Check(r.Count==1,"one storey with DIA at 4 m only ("+r.Count+")");Near(r[0].Dead,398.24+227.52,"FLOOR LOAD at 8 m (no DIA) counted in the nearest storey");Near(r[0].Cx,3,"CM x with the floor load of the roof");Near(r[0].Cz,4,"CM z with the floor load of the roof");}
   /* LIN: triangle (0 0 w3: w3 L / 2) and linear (w1 w2: (w1 + w2) / 2 L) on 8 m members */
   {string t=b0.Replace("_WALL UNI GY -2\n","_WALL UNI GY -2\n3 LIN GY 0 0 -4\n4 LIN GY -1 -3\n");var r=Run(t);Near(r[0].Dead,398.24+16+16,"LIN triangular and linear member loads");}
   /* JOINT LOAD: the joint list stops at FX ("5 6 FX 10 FY -3": joints 5 and 6 only, not joint 10) */
   {string t=b0.Replace("FLOOR LOAD\nYRANGE 3.9","JOINT LOAD\n5 6 FX 10 FY -3\nFLOOR LOAD\nYRANGE 3.9");var r=Run(t);Near(r[0].Dead,398.24+6,"JOINT LOAD FY on joints 5 and 6");Near(r[1].Dead,227.52,"JOINT LOAD: FX value is not a joint");}
   /* ONEWAY LOAD "YRANGE a b ONE p GY" in the dead case: 1 x 48 m2 */
   {string t=b0.Replace("FLOOR LOAD\nYRANGE 3.9","ONEWAY LOAD\nYRANGE 3.9 4.1 ONE -1 GY\nFLOOR LOAD\nYRANGE 3.9");var r=Run(t);Near(r[0].Dead,398.24+48,"ONEWAY LOAD counted");}
   /* basement: the whole model 8 m lower (levels -8, -4, 0): the floor loads below Y = 0 are kept, and the diaphragm has its plan */
   {string t=Std(false,-8);var md=RedundancyFactor.ReadModel(t);List<string> nn;var r=StoreyWeights.Compute(t,md,out nn);Check(r.Count==2&&Math.Abs(r[0].Level+4)<1e-9,"basement storeys at -4 and 0");Near(r[0].Dead,398.24,"floor load at -4 m counted");Near(r[1].Dead,227.52,"floor load at 0 m counted");
    var dl=FloorDiaphragm.Levels(md,r);var b4=dl.FirstOrDefault(d=>Math.Abs(d.Level+4)<1e-6);Check(b4!=null&&b4.Plan!=null&&Math.Abs(b4.FloorArea-48)<1e-6,"floor diaphragm of the basement level has its plan");}}
  /* the sheet: weights from the model fill the irregularity box; LL3 on adds it to the primaries with f1 = 1.0 */
  var bf=BindingFlags.Instance|BindingFlags.NonPublic;var lc=new LoadCombinationsForm();lc.Show();for(int i=0;i<20;i++)Application.DoEvents();var inputs=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(lc);
  ((CheckBox)inputs["StorageLL3"]).Checked=true;inputs["StaadInput"].Text=text;for(int i=0;i<60;i++)Application.DoEvents();
  Check(inputs["RegWeights"].Text=="4 518.2\r\n8 227.5","irregularity weights from the model ("+inputs["RegWeights"].Text.Replace("\r\n"," | ")+")");
  Check(inputs["Primary"].Text.Contains("TITLE LL3")&&lc.Settings().F1One.Contains("LL3"),"LL3 primary case with f1 = 1.0");
  var sw=DesignLoadsLink.Get("seismic-weight");Check(sw!=null&&sw["storage"]=="1"&&sw["ref"]=="R4","LL3 reference load R4 for DEFINE UBC");
  var mw=DesignLoadsLink.Get("model-weights");Check(mw!=null&&mw["levels"]=="4@518.2, 8@227.5","levels for the Earthquake sheet");
  var eq=new RsaCurveForm();Occ(eq);eq.Show();for(int i=0;i<30;i++)Application.DoEvents();string rep=eq.CurrentReport();var eqIn=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(eq);
  Check(eqIn["Levels"].Text=="4@518.2, 8@227.5","Earthquake storey levels from the model ("+eqIn["Levels"].Text+")");
  Check(rep.Contains("REFERENCE LOAD Y")&&rep.Contains("R4 0.25"),"DEFINE UBC LOAD: LL3 at 0.25");
  {var rl=rep.Replace("\r","").Split('\n').ToList();int ri=rl.FindIndex(l=>l.Trim()=="REFERENCE LOAD Y");Check(ri>=0&&rl[ri+1].Contains(" 1.0 ")&&rl[ri+1].Trim().EndsWith("R4 0.25")&&!rl[ri+2].Trim().StartsWith("R"),"REFERENCE LOAD Y: one line under it ("+(ri>=0?rl[ri+1]:"")+")");}
  Check(rep.Contains("\nR1 1.0")&&!rep.Contains("\nSELFWEIGHT 1"),"DEFINE UBC LOAD: the DL reference load at 1.0, its SELFWEIGHT not repeated");
  /* the Live Loads sheet puts storage (Table 205-1, 21) in LL3 while the option is on */
  {var ll=new LiveLoadsForm();ll.Show();for(int i=0;i<10;i++)Application.DoEvents();var st=ll.Rows().Where(r=>r[6].Contains("Table 205-1, 21")).ToList();Check(st.Count>0&&st.All(r=>r[4]=="LL3")&&ll.Rows().Any(r=>r[4]=="LL2"),"storage spaces are LL3 ("+st.Count+")");Check(LiveLoadsForm.Why(st[0]).Contains("LL3"),"the reason names LL3");ll.Close();}
  /* the Settings window hides the automatic settings even before a calculation (owner, 29 November 2026: "dba automatic na dapat yung mga iba dito") */
  {var lcx=new LoadCombinationsForm();lcx.Show();for(int i=0;i<5;i++)Application.DoEvents();typeof(LoadCombinationsForm).GetMethod("ShowSettingsWindow",bf).Invoke(lcx,null);for(int i=0;i<10;i++)Application.DoEvents();
   var ix=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(lcx);var swin=(Form)typeof(LoadCombinationsForm).GetField("settingsWindow",bf).GetValue(lcx);Func<Control,bool> inW=c=>{for(var p=c;p!=null;p=p.Parent)if(p==swin)return true;return false;};
   Check(!inW(ix["EqCommand"])&&!inW(ix["LiveCases"])&&!inW(ix["PerformChange"])&&!inW(ix["Ev"])&&inW(ix["StorageLL3"])&&inW(ix["Structure"])&&inW(ix["WindTorsionExempt"])&&((CheckBox)ix["PerformChange"]).Checked,"Settings window: only the three choices, the automatic settings are not there");
   Func<Control,IEnumerable<Control>> all=null;all=c=>c.Controls.Cast<Control>().SelectMany(x=>new[]{x}.Concat(all(x)));var words=string.Join("\n",all(swin).Select(c=>c.Text));
   Check(words.Contains("PERFORM ANALYSIS / CHANGE after every EQ case")&&words.Contains("Values from the other sheets")&&words.Contains("Ω0"),"Settings window: automatic list and the linked values");lcx.Close();}
  ((CheckBox)inputs["StorageLL3"]).Checked=false;for(int i=0;i<60;i++)Application.DoEvents();Check(!inputs["Primary"].Text.Contains("TITLE LL3"),"LL3 off: no LL3 case");Check(inputs["RegWeights"].Text.StartsWith("4 398.2"),"LL3 off: W = DL ("+inputs["RegWeights"].Text.Replace("\r\n"," | ")+")");
  {var w3=StoreyWeights.Compute(text,model,false,out notes);Near(w3[0].W,398.24,"LL3 in the model but the option off: W = DL");}
  {var ll=new LiveLoadsForm();ll.Show();for(int i=0;i<10;i++)Application.DoEvents();Check(ll.Rows().Where(r=>r[6].Contains("Table 205-1, 21")).All(r=>r[4]=="LL2"),"LL3 off: storage back in LL2");ll.Close();}
  eq.Close();lc.Close();/* leave no links for the tests that follow */foreach(var n in new[]{"seismic-weight","model-weights","earthquake-levels"})DesignLoadsLink.Remove(n);Console.WriteLine("StoreyWeightsTests passed: "+checks+" checks");Environment.Exit(0);}
}
