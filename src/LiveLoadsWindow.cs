using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Text;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Live Loads (NSCP 2015) design sheet, a sub tab of Design Loads (owner, 26 November 2026: "include Live Loads ... Government Buildings
   all spaces and Rooms ... summarize them per space. based on NSCP 2015"): the live load of every space of the chosen government building
   types with its Table 205-1 row, the concentrated load, f1 and whether it may be reduced, grouped by STAAD live case (the NSCP tables are not reprinted). */
sealed class LiveLoadsForm:DesignSheetForm {
 internal const string AllBuildings="All building types";
 readonly DataGridView spaces=Grid(),table=Grid(),roofs=Grid();
 /* search bars (owner: "INCLUDE SEARCH BAR"): any word of any column, e.g. "toilet", "gym", "4.8", "hospital" */
 readonly TextBox spaceSearch=new TextBox{Width=420},tableSearch=new TextBox{Width=420};
 /* check boxes "In report" (owner: "ADD CHECK ARROW TO BE INCLUDED IN THE REPORT"): the unchecked spaces, kept with the sheet */
 /* owner: "yung live load uncheck lahat. ako ang mag check" - every space starts unchecked; the checked ones are kept with the sheet */readonly TextBox included=new TextBox{MaxLength=int.MaxValue,Multiline=true,Visible=false};
 static string Key(string[] row){return row[0]+"|"+row[6];}
 /* the STAAD live load case of a space (owner: "ilagay if LL1 or LL2 yung live load ipaghiwalay"): LL2 where f1 = 1.0 (assembly, over 4.8 kPa,
    garages), LL1 where f1 = 0.5 */
 static string Case(string f1){return f1=="1.0"?"LL2":f1=="0.5"?"LL1":"-";}
 /* storage (Table 205-1, 21) is its own case LL3 when Load Combinations has it on (owner, 29 November 2026: "inayos mo na den yung sa Liveload tab?") */
 internal static bool StorageOn(){var d=DesignLoadsLink.Get("seismic-weight");string v;return d!=null&&d.TryGetValue("storage",out v)&&v=="1";}
 static string Case(string f1,string row){return StorageOn()&&(row??"").StartsWith("21")?"LL3":Case(f1);}
 HashSet<string> Checked(){return new HashSet<string>(included.Text.Replace("\r","").Split('\n').Where(x=>x.Trim()!=""));}
 internal bool Included(string[] row){return Checked().Contains(Key(row));}
 internal void SetIncluded(IEnumerable<string[]> rows,bool on){var set=Checked();foreach(var row in rows){if(on)set.Add(Key(row));else set.Remove(Key(row));}included.Text=string.Join("\r\n",set.OrderBy(x=>x));SaveLink();}
 /* the live cases of the checked spaces for the Load Combinations sheet (LL1 / LL2) */
 internal string CheckedCases(){return string.Join(",",Rows().Where(Included).Select(r=>r[4]).Concat(new[]{ElevatorCase()}).Where(c=>c=="LL1"||c=="LL2"||c=="LL3").Distinct().OrderBy(c=>c));}
 void SaveLink(){DesignLoadsLink.Set("live-loads",new Dictionary<string,string>{{"cases",CheckedCases()}});}
 IEnumerable<string[]> ShownRows(){string q=spaceSearch.Text.Trim();return Rows().Where(r=>q==""||Matches(r,q));}
 static Control SearchBar(TextBox box,string hint){var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6,8,6,4)};bar.Controls.Add(new Label{Text="Search",AutoSize=true,Padding=new Padding(0,4,6,0),Font=ModernUi.Strong});bar.Controls.Add(box);
  var clear=new Button{Text="Clear",AutoSize=true};clear.Click+=(s,e)=>box.Clear();bar.Controls.Add(clear);bar.Controls.Add(new Label{Text=hint,AutoSize=true,Padding=new Padding(8,4,0,0),ForeColor=PowTheme.Ink});return bar;}
 static bool Matches(string[] row,string query){var words=query.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);var all=string.Join(" ",row);return words.All(w=>all.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0);}
 static DataGridView Grid(){return new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};}
 public LiveLoadsForm():base("Live Loads (NSCP 2015) - government buildings, per space","Live-Loads"){
  var sec=Section("Building and spaces","Live loads of NSCP 2015 Section 205 (Table 205-1 floors, Table 205-3 roofs) for each space of the government building types. Choose a building type or all of them.");
  Choice(sec,"Building","Building type",new[]{AllBuildings}.Concat(NscpLiveLoads.Buildings.Keys).ToArray());
  Toggle(sec,"Partitions","Add the partition load (1.0 kPa) to offices where partitions may be moved",true);
  var page=new TabPage("Live loads per space");page.Controls.Add(spaces);var bar=SearchBar(spaceSearch,"space, load or code row - e.g. toilet, gym, hospital, 4.8");
  /* no separate "Building and spaces" tab (owner: "bat may building and spaces pa na tab?"): the building type and the partition option sit
     on this page, above the search bar */
  var head=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(6,8,6,4)};var bcombo=(ComboBox)Inputs["Building"];var part=(CheckBox)Inputs["Partitions"];var secPage=sec.Parent.Parent as TabPage;
  bcombo.Parent.Controls.Remove(bcombo);part.Parent.Controls.Remove(part);bcombo.Width=360;part.AutoSize=true;part.Width=520;
  /* one list of spaces, not grouped by building (owner: "huwag mo na igroup per building"); the building type input stays hidden for older sheets */head.Controls.Add(part);page.Controls.Add(bar);page.Controls.Add(head);
  if(secPage!=null)Pages.TabPages.Remove(secPage);var all=new Button{Text="Check all shown",AutoSize=true};var none=new Button{Text="Uncheck all shown",AutoSize=true};all.Click+=(s,e)=>{SetIncluded(ShownRows().ToList(),true);Fill();};none.Click+=(s,e)=>{SetIncluded(ShownRows().ToList(),false);Fill();};bar.Controls.Add(all);bar.Controls.Add(none);AddResultPage(page);var t=new TabPage("Table 205-1 (floors)");t.Controls.Add(table);t.Controls.Add(SearchBar(tableSearch,"occupancy, description or load"));AddResultPage(t);var rf=new TabPage("Table 205-3 (roofs)");rf.Controls.Add(roofs);AddResultPage(rf);
  Inputs.Add("Included",included);
  /* elevator live load (owner, 1 December 2026: "ganon din sa live load yung elevator load seselect na lang capacity ng elevator, tapos icheck kung saan LL ito
     ilalagay"; the owner's sheet: rated load 1350 kg on a 3 x 3 shaft = 1.4715 kPa, x 2 for impact = 2.943 kPa): rated load Q x 9.81 / shaft area, increased
     for impact; its STAAD case follows f1 - LL2 when the load is over 4.8 kPa, else LL1 */
  var lift=Section("Elevator","Elevator live load: the rated load of the chosen capacity on the shaft area, increased for impact; its load case (LL1 / LL2) follows f1 of Eq. 203-3 / 203-5.");
  Choice(lift,"LlElevCapacity","MRL elevator capacity (rated load)",new[]{"None"}.Concat(DeadLoadsForm.ElevatorCapacities.Skip(1)).ToArray()).SelectedIndex=0;
  NumberField(lift,"LlElevLength","Elevator shaft length (m)","3");NumberField(lift,"LlElevWidth","Elevator shaft width (m)","3");NumberField(lift,"LlElevImpact","Impact increase for elevators (%)","100");
  lift.Controls.Add(liftNote);((ComboBox)Inputs["LlElevCapacity"]).SelectedIndexChanged+=(s0,e0)=>{if(!Restoring){LiftNote();SaveLink();}};foreach(var k in new[]{"LlElevLength","LlElevWidth","LlElevImpact"})Inputs[k].TextChanged+=(s0,e0)=>{if(!Restoring){LiftNote();SaveLink();}};
  spaces.ReadOnly=false;spaces.Columns.Add(new DataGridViewCheckBoxColumn{Name="In report",HeaderText="In report",FillWeight=28});
  foreach(var h in new[]{"Space","Uniform (kPa)","Concentrated (kN)","f1","Load case","Reduction","NSCP 2015 basis","Remarks"}){int k=spaces.Columns.Add(h,h);spaces.Columns[k].ReadOnly=true;}
  spaces.Columns[1].FillWeight=150;spaces.Columns[2].FillWeight=45;spaces.Columns[3].FillWeight=50;spaces.Columns[4].FillWeight=25;spaces.Columns[5].FillWeight=35;spaces.Columns[6].FillWeight=50;spaces.Columns[7].FillWeight=150;spaces.Columns[8].FillWeight=130;
  spaces.CurrentCellDirtyStateChanged+=(s,e)=>{if(spaces.IsCurrentCellDirty)spaces.CommitEdit(DataGridViewDataErrorContexts.Commit);};
  spaces.CellValueChanged+=(s,e)=>{if(filling||e.RowIndex<0||e.ColumnIndex!=0)return;var row=spaces.Rows[e.RowIndex];SetIncluded(new[]{Enumerable.Range(1,8).Select(i=>Convert.ToString(row.Cells[i].Value)).ToArray()},Convert.ToBoolean(row.Cells[0].Value));};
  foreach(var h in new[]{"Use or occupancy","Description","Uniform (kPa)","Concentrated (kN)","Note"})table.Columns.Add(h,h);table.Columns[1].FillWeight=160;table.Columns[4].FillWeight=120;
  foreach(var h in new[]{"Roof slope","0 to 20 m²","21 to 60 m²","Over 60 m²"})roofs.Columns.Add(h,h);roofs.Columns[0].FillWeight=300;
  foreach(var g in new[]{spaces,table,roofs})GridAppearance.Apply(g);
  FillTable();spaceSearch.TextChanged+=(s,e)=>Fill();tableSearch.TextChanged+=(s,e)=>FillTable();foreach(var r in NscpLiveLoads.RoofTable)roofs.Rows.Add(r);
  foreach(var c in Inputs.Values){var co=c as ComboBox;if(co!=null)co.SelectedIndexChanged+=(s,e)=>{if(!Restoring)Fill();};var cb=c as CheckBox;if(cb!=null)cb.CheckedChanged+=(s,e)=>{if(!Restoring)Fill();};}
  Shown+=(s,e)=>{Fill();SaveLink();};/* the LL3 option of Load Combinations may change while this sheet is open *//* v16.10.1: the list is rebuilt only the first time and when LL3 changed, not on every tab visit (owner: "mabagal lumipat sa kabilang tabs") */VisibleChanged+=(s,e)=>{if(Visible&&IsHandleCreated){bool on=StorageOn();if(shownOnce&&on==storageShown)return;shownOnce=true;storageShown=on;Fill();SaveLink();}};Activated+=(s,e)=>{if(StorageOn()!=storageShown){storageShown=StorageOn();Fill();SaveLink();}};}
 static readonly System.Globalization.CultureInfo Ci=System.Globalization.CultureInfo.InvariantCulture;bool storageShown,shownOnce;readonly Label liftNote=new Label{Width=420,Height=90,Padding=new Padding(0,8,0,0),ForeColor=PowTheme.Teal};
 /* the elevator live load: kPa with impact, its f1 and load case; NaN when no elevator is chosen */
 internal double ElevatorLive(out double q,out double area,out double plain){q=DeadLoadsForm.RatedLoad(Value("LlElevCapacity"));area=Number("LlElevLength")*Number("LlElevWidth");plain=area>0?q*9.81/1000/area:0;return q>0&&area>0?plain*(1+Number("LlElevImpact")/100):double.NaN;}
 internal string ElevatorCase(){double q,a,p;double w=ElevatorLive(out q,out a,out p);return double.IsNaN(w)?"":w>4.8+1e-9?"LL2":"LL1";}
 void LiftNote(){try{double q,a,p;double w=ElevatorLive(out q,out a,out p);liftNote.Text=double.IsNaN(w)?"No elevator chosen.":q.ToString("0",Ci)+" kg × 9.81 = "+(q*9.81/1000).ToString("0.####",Ci)+" kN / "+a.ToString("0.##",Ci)+" m² = "+p.ToString("0.####",Ci)+" kPa; with "+Number("LlElevImpact").ToString("0",Ci)+" % impact "+w.ToString("0.###",Ci)+" kPa -> "+ElevatorCase()+(ElevatorCase()=="LL2"?" (over 4.8 kPa: f1 = 1.0)":" (not over 4.8 kPa: f1 = 0.5)")+".";}catch(Exception ex){liftNote.Text=ex.Message;}}
 protected override void AfterRestore(){base.AfterRestore();Fill();LiftNote();}
 protected override bool OptionalSavedInput(string key){return key=="Included"||key.StartsWith("LlElev");}protected override bool RetiredInput(string key){return key=="Excluded";}
 /* every space of every building type once (same name and same code row), sorted by name */
 internal IEnumerable<string[]> Rows(){bool part=On("Partitions");var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var list=new List<string[]>();
  foreach(var b in NscpLiveLoads.Buildings.Keys)foreach(var s in NscpLiveLoads.Buildings[b]){double u=NscpLiveLoads.Uniform(s);bool office=s.Row=="13a"||s.Row=="13c";string remark=s.Remark;
   if(part&&office&&!double.IsNaN(u)){remark=(remark==""?"":remark+"; ")+"plus 1.0 kPa partitions";}
   double c=NscpLiveLoads.Concentrated(s);string name=NscpLiveLoads.Name(s.Space);/* one row each for the exit-facility corridors and the assembly lobbies */if(s.Row=="8"&&name.IndexOf("orridor",StringComparison.OrdinalIgnoreCase)>=0&&name.IndexOf("Cell",StringComparison.OrdinalIgnoreCase)<0)name="Corridors (exit facilities, any floor)";if(s.Row=="3c"&&name.StartsWith("Lobby",StringComparison.OrdinalIgnoreCase))name="Lobby / concourse / atrium (assembly)";if(s.Row=="19c")name="Ground floor corridors (schools)";if(s.Row=="13b"&&name.StartsWith("Waiting area",StringComparison.OrdinalIgnoreCase))name="Lobby / waiting area / ground floor corridors";
   var row=new[]{name,double.IsNaN(u)?(s.Row==""?"0.60 - 1.00":"as served"):(u+(part&&office?1.0:0)).ToString("0.0#"),double.IsNaN(c)?"-":c.ToString("0.0#"),NscpLiveLoads.F1(s),Case(NscpLiveLoads.F1(s),s.Row),NscpLiveLoads.Reducible(s),NscpLiveLoads.Basis(s),remark};
   if(seen.Add(Key(row)))list.Add(row);}
  /* one name on different code rows (corridors of hospitals, schools, libraries ...): the occupancy is added to the name */
  foreach(var g in list.GroupBy(x=>x[0],StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()>1).ToList())foreach(var x in g){var basis=x[6].Replace("Table 205-1, ","");int dash=basis.IndexOf(" - ");string occ=System.Text.RegularExpressions.Regex.Replace(dash>0?basis.Substring(0,dash):basis,@"^\d+\s+","");occ=occ.ToLowerInvariant();if(occ.StartsWith("theaters"))occ="assembly";else if(occ.StartsWith("parking"))occ="parking";else if(occ.StartsWith("reviewing"))occ="bleachers";x[0]=x[0]+" ("+occ+")";}
  return list.OrderBy(x=>x[0],StringComparer.OrdinalIgnoreCase);}
 /* rows keep the app's single height (owner, 17 November 2026); long text shows in full as a tooltip and in the report */
 static void Wrap(DataGridView g){g.ShowCellToolTips=true;}
 bool filling;
 void Fill(){Wrap(spaces);filling=true;try{spaces.Rows.Clear();foreach(var r in ShownRows())spaces.Rows.Add(new object[]{Included(r)}.Concat(r.Cast<object>()).ToArray());}finally{filling=false;}}
 void FillTable(){Wrap(table);Wrap(roofs);table.Rows.Clear();string q=tableSearch.Text.Trim();foreach(var r in NscpLiveLoads.Table){var row=new[]{r.Category,r.Description,r.UniformText,r.ConcentratedText,r.Note};if(q==""||Matches(row,q))table.Rows.Add(row);}}
 internal int SearchSpaces(string query){spaceSearch.Text=query;return spaces.Rows.Count;}
 protected override string BuildReport(){var b=new StringBuilder();foreach(var r in Rows().Where(Included))b.AppendLine(string.Join(" | ",r));return b.ToString();}
 /* why a space is LL1 or LL2 (Eq. 203-3 / 203-5 f1) and why it may or may not be reduced (205.5), from its row: uniform x[1], f1 x[3], reduction x[5], basis x[6] */
 internal static string Why(string[] x){var ci=System.Globalization.CultureInfo.InvariantCulture;double u;bool hasU=double.TryParse(x[1],System.Globalization.NumberStyles.Float,ci,out u);
  var m=System.Text.RegularExpressions.Regex.Match(x[6]??"",@"Table 205-1, (\d+)\s*([^-]*)");int cat=m.Success?int.Parse(m.Groups[1].Value):0;string use=m.Success?m.Groups[2].Value.Trim():"";
  string load=hasU?u.ToString("0.0##",ci)+" kPa":"the load";string red=x[5]=="Yes"?"reduction allowed (205.5)":x[5].StartsWith("No (assembly")?"no reduction: place of public assembly (205.5)":x[5].StartsWith("No (over")?"no reduction: over 4.8 kPa (205.5)":"reduction: "+x[5];
  if(x.Length>4&&x[4]=="LL3")return "Storage (Table 205-1, "+cat+" "+use+"): f1 = 1.0 -> LL3, the storage live load case; 25 % of LL3 is part of the seismic weight W (208.5.1.1); "+red+".";
  if(x[3]=="1.0"){if(cat==3||cat==17)return "Place of public assembly (Table 205-1, "+cat+" "+use+"): f1 = 1.0 whatever the load ("+load+") -> LL2; "+red+".";
   if(cat==9)return "Garage live load (Table 205-1, 9): f1 = 1.0 -> LL2; "+red+".";
   if(hasU&&u>4.8)return load+" is in excess of 4.8 kPa: f1 = 1.0 -> LL2; "+red+".";return "f1 = 1.0 -> LL2; "+red+".";}
  if(x[3]=="0.5"){string why=hasU&&Math.Abs(u-4.8)<1e-9?"4.8 kPa is not in excess of 4.8 kPa":load+" is not over 4.8 kPa";return why+", and the space is not a place of public assembly or a garage: f1 = 0.5 -> LL1; "+red+".";}
  return "Roof live load (Section 205.4): not part of LL1 / LL2.";}
 protected override CalculationDocument BuildDocument(){var rep=new RichReport("Live Loads - NSCP 2015");
  rep.Heading("1  BASIS").Paragraph("NSCP 2015 Section 205: floors are designed for the unit live loads of Table 205-1 or the concentrated loads, whichever produce the greater effects; the area of load application is given in Section 205.3.3. Roofs follow Section 205.4. Where office partitions may be moved, a partition load of 1.0 kPa is added"+(On("Partitions")?" (included below for offices)":" (not included below)")+". Live loads may be reduced by Section 205.5 except in places of public assembly and for live loads over 4.8 kPa (except as the section allows). f1 of Eq. 203-3 and 203-5 is 1.0 for places of public assembly, live loads over 4.8 kPa and garages, and 0.5 for the other live loads. Restrooms take the load of the occupancy served, not over 2.4 kPa.");
  rep.Heading("2  LIVE LOADS PER SPACE");
  /* each space says why it is LL1 or LL2 (owner, 27 November 2026: "paki check yung 4.8 nasa ll1"; "detaily explained ba to sa report?") */
  rep.Paragraph("Load case of each space. Eq. 203-3 / 203-5: f1 = 1.0 for floors in places of public assembly, for live loads in excess of 4.8 kPa and for garage live load; f1 = 0.5 for other live loads. The spaces with f1 = 0.5 form STAAD load case LL1 and those with f1 = 1.0 load case LL2, so each combination applies its own f1. \"In excess of 4.8 kPa\" means above 4.8 kPa: a space of exactly 4.8 kPa (exit facilities, office lobbies, computer access floors) stays at f1 = 0.5 unless it is a place of public assembly or a garage, while an assembly area takes f1 = 1.0 whatever its load. Live load reduction (Section 205.5) follows the same limits: not for places of public assembly and not for live loads over 4.8 kPa (except as the section allows). The column \"Why\" gives the reason for each space.");
  var chosen=Rows().Where(Included).ToList();if(chosen.Count==0)rep.Paragraph("No space is checked for the report: check the spaces in Live loads per space.");
  /* LL1 and LL2 apart, as the STAAD live load cases */
  /* the two STAAD live cases are always there (owner, 28 November 2026: "automatic na 2 ang liveload"; "kaya susunod na din ang LL report") */
  rep.Paragraph("STAAD live load cases: LL1 (f1 = 0.5) and LL2 (f1 = 1.0) are both always in the load combinations; each checked space is assigned to one of them below.");
  /* each STAAD live case is its own group title, so LL1 / LL2 / LL3 stand out (owner, 1 December 2026: "yung LL1, LL2, LL3 hindi nakikita"); the
     NSCP Table 205-1 / 205-3 reprints are left out (owner: "alisin mo na itong tables ni NSCP") - each space cites its own Table 205-1 row */
  foreach(var lc in new[]{"LL1","LL2","LL3","-"}){var part=chosen.Where(x=>x[4]==lc).ToList();if(part.Count==0&&(lc=="-"||lc=="LL3"&&!StorageOn()))continue;
   string what=lc=="LL1"?"Live loads with f1 = 0.5":lc=="LL2"?"Places of public assembly, live loads over 4.8 kPa and garages, f1 = 1.0":lc=="LL3"?"Storage, f1 = 1.0; 25 % in the seismic weight W":"Roofs and roof decks (Section 205.4 / as the area served)";
   rep.Space(10).GroupTitle((lc=="-"?"Roofs":lc)+"\n"+what+(lc=="-"?"":"  ·  STAAD load case "+lc)+"  ·  "+(part.Count==1?"1 space":part.Count+" spaces"));
   if(part.Count==0){rep.Paragraph("No checked space is in "+lc+"; the case stays in the combinations and carries the loads assigned to it in the STAAD model.");continue;}
   rep.Table(new[]{"Space","Uniform (kPa)","Conc. (kN)","f1","Why this load case, f1 and reduction","NSCP 2015 basis","Remarks"},part.Select(x=>new[]{x[0],x[1],x[2],x[3],Why(x),x[6],x[7]}),new float[]{17,7,7,4,29,20,16});}
  {double q,a,p;double w=ElevatorLive(out q,out a,out p);if(!double.IsNaN(w)){string lc=ElevatorCase();rep.Heading("3  ELEVATOR LIVE LOAD");
   /* calculation sheet (owner, 1 December 2026: "mas ayusin yung presentation ng computation") */double imp=Number("LlElevImpact"),kn=q*9.81/1000;
   rep.SubTitle("3.1  Elevator - "+Value("LlElevCapacity"));
   rep.Calc("1","Rated load","Q",q.ToString("0",Ci)+" kg");
   rep.Calc("2","Load","Q × g = "+q.ToString("0",Ci)+" × 9.81 / 1000",kn.ToString("0.###",Ci)+" kN");
   rep.Calc("3","Shaft area","A = "+Number("LlElevLength").ToString("0.##",Ci)+" × "+Number("LlElevWidth").ToString("0.##",Ci),a.ToString("0.##",Ci)+" m²");
   rep.Calc("4","Uniform on the shaft","q = "+kn.ToString("0.###",Ci)+" / "+a.ToString("0.##",Ci),p.ToString("0.###",Ci)+" kPa");
   rep.Calc("5","Elevator live load with impact","q × (1 + "+imp.ToString("0",Ci)+" / 100) = "+p.ToString("0.###",Ci)+" × "+(1+imp/100).ToString("0.00",Ci),w.ToString("0.###",Ci)+" kPa",true);
   rep.Calc("6","f1 (Eq. 203-3 / 203-5)",lc=="LL2"?"over 4.8 kPa: f1 = 1.0":"not over 4.8 kPa: f1 = 0.5","STAAD case "+lc);}}
  return rep.Build();}
}
}
