using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;using System.Xml;
namespace BeamScheduleFormatter {
/* Manual column and footing schedules (owner, 20 November 2026: "yung sa reinforced concrete maglagay na lang ng manual schedule
   sa column at footing. pero dapat yung ibang files bago itong update mababasa parin niya yung lumang format").
   Each type (C1, F1, ...) is entered once on its schedule; a Column Estimate or Footing Estimate row that names the type in
   "Schedule mark" takes its section and bars from the schedule, so a change to the type updates every row that uses it.
   The row keeps its own height / quantity / excavation / materials. Rows without a mark (every row of a project saved before
   this version) keep their own typed values exactly as before. The mark is saved as attribute "mark" on the row and the
   schedules in <MemberSchedules>; files without them read as before. A DXF schedule loader can fill the same grids later. */
partial class ProgramOfWorksForm {
 internal const string ScheduleMarkColumn="ScheduleMark";
 internal sealed class MemberSchedule {public string Kind;public DataGridView Schedule,Estimate;public int[] Targets;public int First=2;/* stored columns after the targets (column: from / to level) */public int Extra;}
 readonly List<MemberSchedule> memberSchedules=new List<MemberSchedule>();
 internal DataGridView ColumnSchedule{get{return memberSchedules.Count>0?memberSchedules[0].Schedule:null;}}
 internal DataGridView WallFootingSchedule{get{var s=memberSchedules.FirstOrDefault(m=>m.Kind=="WallFooting");return s==null?null:s.Schedule;}}
 internal DataGridView FootingSchedule{get{return memberSchedules.Count>1?memberSchedules[1].Schedule:null;}}
 void InitializeMemberSchedules(){
  var column=extraGrids["StructuralColumn"].Grid;
  /* schedule columns 2.. map to these Column Estimate inputs */
  int[] columnTargets={3,4,6,7,8,9,10,11,12,16,17};
  /* owner (20 November 2026: "sa column dapat per elevation siya kasi baka magbago rebar per height"): a mark may have one row per level
     range (From / To level); a Column Estimate row with that mark takes every range - its height is the full height and each range
     has its own section, bars and ties (bars lap into the range above). Rows without levels work as before. */
  var cs=Grid(new[]{"Mark","Description"}.Concat(columnTargets.Select(i=>column.Columns[i].HeaderText)).Concat(new[]{"From level (m)","To level (m)","Used by"}).ToArray(),2+columnTargets.Length+2);
  AddCombo(cs,9,cs.Columns[9].HeaderText,new[]{"Spacing (mm)","Number of ties","Spacing schedule"});cs.Columns[9].MinimumWidth=165;
  SetDefaults(cs,new Dictionary<int,string>{{2,"300"},{3,"300"},{4,"16"},{5,"8"},{8,"10"},{9,"Spacing (mm)"},{10,"150"}});
  ScheduleButton("Column Estimate","Manual column schedules",cs,"Enter each column type once (mark, section, main bars and ties). On Column Estimate choose the type in Schedule mark: the row then takes its width, depth, bars and ties from here, and a change here updates every row of that type. Height, quantity and end allowance stay on each row. Rows without a mark keep their own values.");
  memberSchedules.Add(new MemberSchedule{Kind="Column",Schedule=cs,Estimate=column,Targets=columnTargets,Extra=2});ColumnDxfButton();
  /* footings: L, B, D, cover, the four bar groups (diameter, spacing, bars) and the extra ends */
  int[] footingTargets=new[]{2,3,4,7}.Concat(Enumerable.Range(8,13)).ToArray();
  var fs=Grid(new[]{"Mark","Description"}.Concat(footingTargets.Select(i=>footings.Columns[i].HeaderText)).Concat(new[]{"Used by"}).ToArray(),2+footingTargets.Length);
  SetDefaults(fs,new Dictionary<int,string>{{2,"2"},{3,"2"},{4,"0.40"},{5,"75"},{6,"16"},{7,"150"},{9,"16"},{10,"150"},{18,"0"}});
  ScheduleButton("Footing Estimate","Manual footing schedules",fs,"Enter each footing type once (mark, L x B x D, cover and bars). On Footing Estimate choose the type in Schedule mark: the row then takes its size and bars from here, and a change here updates every row of that type. Quantity, excavation depth, side forms and materials stay on each row. For each bar group enter spacing or number of bars, as chosen in the footing settings. Rows without a mark keep their own values.");
  memberSchedules.Add(new MemberSchedule{Kind="Footing",Schedule=fs,Estimate=footings,Targets=footingTargets});FootingDxfButton();
  /* the schedules are edited through the manager window (Add / Edit / Delete), not typed in place */
  /* canopies / ledges (owner, 23 November 2026: "option to input schedule or button for manual schedule"): projection, thickness, cover,
     both bar layers, the wall anchorage, the extra ends and the bottom mat; length along the wall and quantity stay on each row */
  var canopyTypes=(DataGridView)null;if(canopies!=null){int[] canopyTargets={3,4,6,7,8,9,10,11,12,13,14,15};
   canopyTypes=Grid(new[]{"Mark","Description"}.Concat(canopyTargets.Select(i=>canopies.Columns[i].HeaderText)).Concat(new[]{"Used by"}).ToArray(),2+canopyTargets.Length);
   AddCombo(canopyTypes,13,canopies.Columns[15].HeaderText,new[]{"No","Yes"});
   SetDefaults(canopyTypes,new Dictionary<int,string>{{2,"1.0"},{3,"150"},{4,"25"},{5,"10"},{6,"150"},{8,"10"},{9,"150"},{12,"0"},{13,"No"}});
   ScheduleButton("Canopy / Ledge Estimate","Manual canopy schedules",canopyTypes,"Enter each canopy / ledge type once (mark, projection, thickness, cover and bars). On Canopy / Ledge Estimate choose the type in Schedule mark: the row then takes its projection, thickness and bars from here, and a change here updates every row of that type. Length along the wall and quantity stay on each row. For each bar layer enter spacing or count per unit.");
   memberSchedules.Add(new MemberSchedule{Kind="Canopy",Schedule=canopyTypes,Estimate=canopies,Targets=canopyTargets});}
  /* wall footings (owner, 13 December 2026: "isama ang wall footing ... standard ito pero pwedeng iedit"): the standard CHB wall footings
     (400 x 250, Ø10 bottom bars @ 300 across; exterior 3-Ø10, interior 6-Ø10 along the wall) are types on the schedule from the start -
     edit or delete them like any type; length, quantity and excavation depth stay on each row */
  var wallTypes=(DataGridView)null;ExtraWorkGrid wallItem;if(extraGrids.TryGetValue("WallFooting",out wallItem)){var wall=wallItem.Grid;int[] wallTargets={3,4,7,8,9,10,11,12,13,14,15,16};
   wallTypes=Grid(new[]{"Mark","Description"}.Concat(wallTargets.Select(i=>wall.Columns[i].HeaderText)).Concat(new[]{"Style","Hook leg / extension into slab mm (each side)","Slab thickness mm (thickened slab)","Include CHB from footing top? (exterior)","CHB thickness mm","Additional CHB height mm (above ground, e.g. to FFL)","Minimum embedment mm (ground to footing bottom)","Used by"}).ToArray(),9+wallTargets.Length);AddCombo(wallTypes,17,"Include CHB from footing top? (exterior)",new[]{"No","Yes"});AddCombo(wallTypes,18,"CHB thickness mm",new[]{"100","150"});AddCombo(wallTypes,14,"Style",WallFootingFigure.Styles);
   AddCombo(wallTypes,4,wall.Columns[7].HeaderText,new[]{"Yes","No"});AddCombo(wallTypes,6,wall.Columns[9].HeaderText,new[]{"Spacing (mm)","Number of bars"});AddCombo(wallTypes,9,wall.Columns[12].HeaderText,new[]{"Spacing (mm)","Number of bars"});AddCombo(wallTypes,11,wall.Columns[14].HeaderText,new[]{"1","2"});AddCombo(wallTypes,13,wall.Columns[16].HeaderText,new[]{"No","Yes"});
   SetDefaults(wallTypes,WallFootingStandard(0));
   ScheduleButton("Wall Footing Estimate","Wall footing types (standard)",wallTypes,"The standard CHB wall footings are on the list from the start: WF-1 exterior (embedded wall footing: 400 × 250, 3-Ø10 along, Ø10 @ 300 across with 90° hooks up to the top cover at each end (leg T - 2c = 100 mm; 12db = 120 does not fit a 250 footing)) and WF-2 interior (thickened slab: slab on fill 100 (editable), thickened another 100 to a 300 bottom with 45° sides on 100 well-compacted gravel fill, 5-Ø10 along, Ø10 @ 300 across bent up the sides and 300 into the slab each side, dowel 200 above the floor). Edit them with the figure, or add WF-3 ... choosing the style and its dimensions. Thickened slab: the concrete below the slab thickness is estimated (trapezoid, bottom width + depth below the slab); the slab over it stays in the slab estimate; cast against the ground (no side forms). On Wall Footing Estimate choose the type in Schedule mark: the row takes its width, thickness and bars from here. Length, quantity and excavation depth stay on each row. Dowels to the CHB vertical bars are not part of the footing take-off.");
   memberSchedules.Add(new MemberSchedule{Kind="WallFooting",Schedule=wallTypes,Estimate=wall,Targets=wallTargets,Extra=7});SeedWallFootingTypes();}
  foreach(var g in new[]{cs,fs,canopyTypes,wallTypes}){if(g==null)continue;g.AllowUserToAddRows=false;g.AllowUserToDeleteRows=false;g.ReadOnly=true;}
  foreach(var m in memberSchedules){var s=m;var g=s.Estimate;var mark=new DataGridViewComboBoxColumn{Name=ScheduleMarkColumn,HeaderText="Schedule mark",Width=120,FlatStyle=FlatStyle.Flat,DisplayStyle=DataGridViewComboBoxDisplayStyle.DropDownButton,ToolTipText="Choose a type from the "+s.Kind+" Schedule; blank = this row's own values.",SortMode=DataGridViewColumnSortMode.NotSortable};mark.DefaultCellStyle.BackColor=ModernUi.Input;mark.Items.Add("");ComboKeyGuard.AllowTyping(mark);int at=g.Columns.Add(mark);g.Columns[at].DisplayIndex=Math.Min(2,g.Columns.Count-1);
   g.CurrentCellDirtyStateChanged+=(x,e)=>{if(g.IsCurrentCellDirty&&!ComboKeyGuard.Searching(g)&&g.CurrentCell!=null&&g.CurrentCell.OwningColumn.Name==ScheduleMarkColumn)g.CommitEdit(DataGridViewDataErrorContexts.Commit);};
   g.CellValueChanged+=(x,e)=>{if(!filling&&e.RowIndex>=0&&e.ColumnIndex>=0&&g.Columns[e.ColumnIndex].Name==ScheduleMarkColumn)Recalculate();};
   s.Schedule.CellValueChanged+=(x,e)=>{if(!filling&&e.RowIndex>=0&&e.ColumnIndex==0)RefreshScheduleMarks(s);};}
 }
 /* a command-bar button like the beam and slab "manual schedule" buttons (owner: "hindi siya tab button siya kagaya sa beam at
    slab"); the schedule table opens in its own window and stays in the project when the window closes */
 void ScheduleButton(string page,string caption,DataGridView schedule,string guide){/* a main sheet, or a sub sheet such as Canopy / Ledge Estimate under Miscellaneous Structures */var tab=tabs.TabPages.Cast<TabPage>().FirstOrDefault(p=>p.Text==page)??AllControls(tabs).OfType<TabPage>().First(p=>p.Text==page);var bar=tab.Controls.OfType<FlowLayoutPanel>().First();
  Action open=()=>ShowSchedule(caption,schedule,guide);scheduleOpeners[schedule]=open;Button(bar,caption,open);bar.Visible=true;}
 /* owner (18 December 2026, "dapat yung mga naload na dxf schedule nakikita din or naeedit"): a DXF schedule load opens the schedule
    manager right after, so the loaded types are seen and can be edited / deleted there */
 readonly Dictionary<DataGridView,Action> scheduleOpeners=new Dictionary<DataGridView,Action>();
 internal void OpenSchedule(string kind){var m=memberSchedules.FirstOrDefault(x=>x.Kind==kind);Action open;if(m!=null&&scheduleOpeners.TryGetValue(m.Schedule,out open))open();}
 /* the manager (owner: "tapos may manage para pwede mag edit and delete"): a read-only list of the types with Add, Edit and Delete;
    Add / Edit open an entry form. Renaming a mark renames it on the estimate rows; deleting a type unlinks its rows, which keep
    the values they last took from it. */
 void ShowSchedule(string caption,DataGridView schedule,string guide){var s=memberSchedules.First(m=>m.Schedule==schedule);s.Estimate.EndEdit();ApplyMemberSchedules();
  using(var form=new Form{Text=caption,Width=1180,Height=560,MinimumSize=new Size(760,380),StartPosition=FormStartPosition.CenterParent,Font=Font}){AppBrand.Apply(form);
   var heading=new WorksheetHeading{Text=caption,Subtitle="One row per type  ·  choose the mark in Schedule mark on "+s.Kind+" Estimate"};heading.SetGuide(guide);
   var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,GridLines=true};
   for(int c=0;c<schedule.Columns.Count;c++){string h=schedule.Columns[c].HeaderText;list.Columns.Add(h,Math.Max(c==1||c==schedule.Columns.Count-1?200:90,TextRenderer.MeasureText(h,list.Font).Width+18));}/* full captions */
   Action fill=()=>{ApplyMemberSchedules();string keep=list.SelectedItems.Count>0?list.SelectedItems[0].Text:null;list.BeginUpdate();list.Items.Clear();foreach(DataGridViewRow r in schedule.Rows){if(r.IsNewRow)continue;var item=new ListViewItem(Convert.ToString(r.Cells[0].Value)){Tag=r};for(int c=1;c<schedule.Columns.Count;c++)item.SubItems.Add(Convert.ToString(r.Cells[c].Value));list.Items.Add(item);if(item.Text==keep)item.Selected=true;}list.EndUpdate();};
   var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(10,4,10,4)};
   Func<DataGridViewRow> selected=()=>list.SelectedItems.Count>0?(DataGridViewRow)list.SelectedItems[0].Tag:null;
   Action<DataGridViewRow> edit=row=>{if(EditScheduleType(form,s,row))fill();};
   var add=new Button{Text="Add new schedule",AutoSize=true,Height=30};add.Click+=(x,e)=>edit(null);
   var change=new Button{Text="Edit selected",AutoSize=true,Height=30};change.Click+=(x,e)=>{var r=selected();if(r==null){AppMessage.Show(form,"Select a type to edit.",caption);return;}edit(r);};
   var remove=new Button{Text="Delete selected",AutoSize=true,Height=30};remove.Click+=(x,e)=>{var r=selected();if(r==null){AppMessage.Show(form,"Select a type to delete.",caption);return;}DeleteScheduleType(form,s,r);fill();};
   tools.Controls.AddRange(new Control[]{add,change,remove});list.DoubleClick+=(x,e)=>{var r=selected();if(r!=null)edit(r);};
   var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(10)};var close=new Button{Text="Close",AutoSize=true,DialogResult=DialogResult.OK};bottom.Controls.Add(close);form.CancelButton=close;
   var host=new Panel{Dock=DockStyle.Fill,Padding=new Padding(12,6,12,6)};host.Controls.Add(list);form.Controls.Add(host);form.Controls.Add(tools);form.Controls.Add(bottom);form.Controls.Add(heading);
   fill();form.ShowDialog(this);}
  RefreshScheduleMarks(s);Recalculate();}
 void RefreshScheduleView(MemberSchedule s){RefreshScheduleMarks(s);ApplyMemberSchedules();}
 /* entry form for one type; null row = new type */
 bool EditScheduleType(IWin32Window owner,MemberSchedule s,DataGridViewRow row){var g=s.Schedule;int count=s.First+s.Targets.Length+s.Extra;
  using(var form=new Form{Text=(row==null?"Add ":"Edit ")+s.Kind.ToLowerInvariant()+" type",Width=760,Height=600,MinimumSize=new Size(560,400),StartPosition=FormStartPosition.CenterParent,Font=Font}){AppBrand.Apply(form);
   var flow=new TableLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,ColumnCount=2,Padding=new Padding(14)};flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));
   var inputs=new Control[count];
   for(int c=0;c<count;c++){var column=g.Columns[c];string value=row!=null?Convert.ToString(row.Cells[c].Value):Convert.ToString(column.DefaultCellStyle.NullValue??"");
    Control input;var combo=column as DataGridViewComboBoxColumn;if(combo!=null){var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=260};foreach(var item in combo.Items)box.Items.Add(item);box.SelectedItem=value;if(box.SelectedIndex<0&&box.Items.Count>0)box.SelectedIndex=0;input=box;}
    else input=new TextBox{Text=value,Width=260};
    inputs[c]=input;flow.Controls.Add(new Label{Text=column.HeaderText,AutoSize=true,MaximumSize=new Size(380,0),Padding=new Padding(0,6,0,6)});flow.Controls.Add(input);}
   if(row==null)foreach(var pair in ScheduleDefaults(s))if(inputs[pair.Key] is TextBox)inputs[pair.Key].Text=pair.Value;else{var box=(ComboBox)inputs[pair.Key];box.SelectedItem=pair.Value;}
   var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(10)};var ok=new Button{Text="Save",AutoSize=true};var cancel=new Button{Text="Cancel",AutoSize=true,DialogResult=DialogResult.Cancel};bottom.Controls.Add(cancel);bottom.Controls.Add(ok);form.CancelButton=cancel;
   string oldMark=row!=null?MarkKey(row.Cells[0].Value):"";
   ok.Click+=(x,e)=>{string mark=inputs[0].Text.Trim();if(mark==""){AppMessage.Show(form,"Enter the mark (for example "+(s.Kind=="Column"?"C1":"F1")+").",form.Text);return;}
    int fromAt=s.First+s.Targets.Length;Func<string,string> lvl=t=>t.Trim();
    foreach(DataGridViewRow other in g.Rows)if(other!=row&&!other.IsNewRow&&string.Equals(MarkKey(other.Cells[0].Value),mark,StringComparison.OrdinalIgnoreCase)){
     /* a column mark may repeat with another level range */bool ranged=s.Kind=="Column"&&s.Extra>0&&inputs[fromAt].Text.Trim()!=""&&Convert.ToString(other.Cells[fromAt].Value).Trim()!="";
     if(!ranged){AppMessage.Show(form,"Mark "+mark+" is already on the schedule"+(s.Kind=="Column"&&s.Extra>0?" - give both rows their From / To levels to use one row per level range":"")+".",form.Text);return;}
     if(lvl(inputs[fromAt].Text)==lvl(Convert.ToString(other.Cells[fromAt].Value))){AppMessage.Show(form,"Mark "+mark+" already has a range from level "+inputs[fromAt].Text.Trim()+" m.",form.Text);return;}}
    for(int c=2;c<count;c++){string t=inputs[c].Text.Trim();double v;if(inputs[c] is TextBox&&t!=""&&!t.StartsWith("=")&&!double.TryParse(t,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v)){AppMessage.Show(form,g.Columns[c].HeaderText+": enter a number.",form.Text);return;}
     if(t.StartsWith("=")){string err;if(!GridFormulas.TryEvaluate(t.Substring(1),out v,out err)){AppMessage.Show(form,g.Columns[c].HeaderText+": "+err,form.Text);return;}}}
    bool before=filling;filling=true;try{var target=row;if(target==null){int n=g.Rows.Add();target=g.Rows[n];}
     for(int c=0;c<count;c++){string t=inputs[c].Text.Trim();if(t.StartsWith("=")){double v;string err;GridFormulas.TryEvaluate(t.Substring(1),out v,out err);target.Cells[c].Value=GridFormulas.Format(v);GridFormulas.Set(target.Cells[c],t);}else{target.Cells[c].Value=t;GridFormulas.Set(target.Cells[c],null);}}
     /* a renamed mark follows on the estimate rows */
     if(oldMark!=""&&!string.Equals(oldMark,mark,StringComparison.Ordinal)){var markColumn=(DataGridViewComboBoxColumn)s.Estimate.Columns[ScheduleMarkColumn];if(!markColumn.Items.Contains(mark))markColumn.Items.Add(mark);foreach(DataGridViewRow r in s.Estimate.Rows)if(!r.IsNewRow&&string.Equals(MarkKey(r.Cells[markColumn.Index].Value),oldMark,StringComparison.OrdinalIgnoreCase))r.Cells[markColumn.Index].Value=mark;}}
    finally{filling=before;}form.DialogResult=DialogResult.OK;};
   if(s.Kind=="WallFooting")WallFootingEditorFigure(form,inputs,flow);
   form.Controls.Add(flow);form.Controls.Add(bottom);/* the fill panel docks last, after the figure and the buttons, so the figure never covers the inputs */flow.BringToFront();return form.ShowDialog(owner)==DialogResult.OK;}}
 /* the standard CHB wall footing: 0 = new type, 1 = WF-1 exterior (3-Ø10 along), 2 = WF-2 interior (6-Ø10 along) */
 /* the standard CHB wall footings: 0 = new type, 1 = WF-1 exterior (embedded, 3-Ø10 along), 2 = WF-2 interior (thickened slab, 6-Ø10 as shown,
    bars across bent up the sides and 300 into the slab each side) */
 static Dictionary<int,string> WallFootingStandard(int kind){bool slab=kind==2;var d=new Dictionary<int,string>{{2,slab?"0.30":"0.40"},{3,slab?"200":"250"},{4,slab?"No":"Yes"},{14,slab?WallFootingFigure.Thickened:WallFootingFigure.Embedded},{15,slab?"300":"100"},{16,"100"},{17,"No"},{18,"150"},{19,"0"},{20,slab?"":"600"},{5,"10"},{6,"Number of bars"},{7,slab?"5":"3"},{8,"10"},{9,"Spacing (mm)"},{10,"300"},{11,"1"},{12,"0"},{13,"No"}};
  if(kind>0){d[0]=kind==1?"WF-1":"WF-2";d[1]=kind==1?"Exterior wall footing (standard): 400 × 250, 3-Ø10 along, Ø10 @ 300 across with 90° hooks up to the top cover (T - 2c = 100) each end":"Interior thickened slab (standard): slab on fill 100, thickened 100 to a 300 bottom with 45° sides, 5-Ø10 along, Ø10 @ 300 across, 300 into the slab, 100 gravel fill";}return d;}
 /* the section beside the inputs, redrawn as they change; picking a style sets its usual side forms */
 static void WallFootingEditorFigure(Form form,Control[] inputs,TableLayoutPanel flow){var fig=new WallFootingFigure{Dock=DockStyle.Right,Width=560};form.Width=Math.Max(form.Width,1320);form.Height=Math.Max(form.Height,760);
  /* labels as wide as their text, inputs fill the rest of the left side */flow.ColumnStyles.Clear();flow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  foreach(var c in inputs)if(c!=null){c.Anchor=AnchorStyles.Left|AnchorStyles.Right;c.MinimumSize=new Size(160,0);}
  Func<int,double> num=i=>{double v;return double.TryParse(inputs[i].Text.Trim(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v)?v:0;};
  Action update=()=>{fig.Style=inputs[14].Text;fig.WidthMm=num(2)*1000;fig.ThickMm=num(3);fig.XDia=(int)num(5);fig.XMode=inputs[6].Text;fig.XValue=num(7);fig.YDia=(int)num(8);fig.YMode=inputs[9].Text;fig.YValue=num(10);fig.ExtMm=num(15);fig.SlabMm=num(16);fig.ChbBelow=inputs.Length>17&&inputs[17]!=null&&inputs[17].Text=="Yes";fig.ChbMm=inputs.Length>18&&inputs[18]!=null&&num(18)>0?num(18):150;fig.ChbExtraMm=inputs.Length>19&&inputs[19]!=null?num(19):0;fig.EmbedMm=inputs.Length>20&&inputs[20]!=null&&num(20)>0?num(20):600;fig.Invalidate();};
  foreach(var c in inputs){if(c==null)continue;c.TextChanged+=(x,e)=>update();var box=c as ComboBox;if(box!=null)box.SelectedIndexChanged+=(x,e)=>update();}
  var style=inputs[14] as ComboBox;var formed=inputs[4] as ComboBox;if(style!=null&&formed!=null)style.SelectionChangeCommitted+=(x,e)=>{bool th=style.Text==WallFootingFigure.Thickened;formed.SelectedItem=th?"No":"Yes";/* the usual hook / extension of the other style follows the style */var ext=inputs[15];if(ext!=null&&(ext.Text.Trim()==""||ext.Text.Trim()==(th?"100":"300")))ext.Text=th?"300":"100";};
  update();form.Controls.Add(fig);}
 void SeedWallFootingTypes(){var s=memberSchedules.FirstOrDefault(m=>m.Kind=="WallFooting");if(s==null)return;bool before=filling;filling=true;try{foreach(int k in new[]{1,2}){var d=WallFootingStandard(k);var v=new object[s.Schedule.Columns.Count];for(int i=0;i<v.Length;i++)v[i]="";foreach(var kv in d)v[kv.Key]=kv.Value;s.Schedule.Rows.Add(v);}}finally{filling=before;}RefreshScheduleMarks(s);}
 static Dictionary<int,string> ScheduleDefaults(MemberSchedule s){if(s.Kind=="WallFooting")return WallFootingStandard(0);return s.Kind=="Column"?new Dictionary<int,string>{{2,"300"},{3,"300"},{4,"16"},{5,"8"},{8,"10"},{9,"Spacing (mm)"},{10,"150"}}:new Dictionary<int,string>{{2,"2"},{3,"2"},{4,"0.40"},{5,"75"},{6,"16"},{7,"150"},{9,"16"},{10,"150"},{18,"0"}};}
 void DeleteScheduleType(IWin32Window owner,MemberSchedule s,DataGridViewRow row){string mark=MarkKey(row.Cells[0].Value);var markColumn=s.Estimate.Columns[ScheduleMarkColumn];
  var users=s.Estimate.Rows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow&&mark!=""&&string.Equals(MarkKey(r.Cells[markColumn.Index].Value),mark,StringComparison.OrdinalIgnoreCase)).ToList();
  string text="Delete "+s.Kind.ToLowerInvariant()+" type "+(mark==""?"(no mark)":mark)+"?"+(users.Count>0?"\n\n"+users.Count+" "+s.Kind+" Estimate row"+(users.Count==1?" uses":"s use")+" it. They keep the values they took from it and become ordinary rows (Schedule mark cleared).":"");
  if(AppMessage.Show(owner,text,"Delete schedule type",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  bool before=filling;filling=true;try{foreach(var r in users)r.Cells[markColumn.Index].Value="";s.Schedule.Rows.Remove(row);}finally{filling=before;}}
 /* the status column of a sheet stays the last one before the appended Schedule mark */
 internal static int StatusIndex(DataGridView g){int i=g.Columns.Count-1;while(i>0&&(g.Columns[i].Name==ScheduleMarkColumn||g.Columns[i].Name==RowGrade.Column))i--;return i;}
 static string MarkKey(object v){return Convert.ToString(v).Trim();}
 internal sealed class LevelRange {public DataGridViewRow Row;public double From,To;}
 /* the level ranges of a column mark, lowest first; empty when its rows have no levels (then the mark works as one type) */
 internal static List<LevelRange> LevelRanges(MemberSchedule s,string mark){var list=new List<LevelRange>();if(s==null||s.Extra<2||string.IsNullOrEmpty(mark))return list;int at=s.First+s.Targets.Length;
  foreach(DataGridViewRow r in s.Schedule.Rows){if(r.IsNewRow||!string.Equals(MarkKey(r.Cells[0].Value),mark,StringComparison.OrdinalIgnoreCase))continue;double a,b;if(!double.TryParse(Convert.ToString(r.Cells[at].Value),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out a)||!double.TryParse(Convert.ToString(r.Cells[at+1].Value),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out b))return new List<LevelRange>();if(b<=a)throw new Exception("Column "+mark+": the To level must be above the From level ("+a+" to "+b+").");list.Add(new LevelRange{Row=r,From=a,To=b});}
  return list.OrderBy(x=>x.From).ToList();}
 internal List<LevelRange> ColumnRanges(string mark){var s=memberSchedules.FirstOrDefault(m=>m.Kind=="Column");return LevelRanges(s,mark);}
 /* a Column Estimate row whose mark has level ranges: one take-off per range (its height, section, bars and ties; the bars lap
    into the range above with the compression lap, NSCP 425.5.5.1), joined into one quantity for the row */
 MiscStructureQuantity ColumnByLevels(ExtraWorkGrid item,DataGridViewRow row,List<LevelRange> ranges,LengthConfiguration cfg,ExtraMaterialControls settings){var inv=System.Globalization.CultureInfo.InvariantCulture;string id=Cell(row,0),desc=Cell(row,1);int qty=Count(row,5);double cover=(double)settings.Cover.Value,allowance=OptionalNumber(row,13);bool soffit=Cell(row,14)!=""&&bool.Parse(Cell(row,14));int ends=OptionalCount(row,15);
  MiscStructureQuantity total=null;for(int k=0;k<ranges.Count;k++){var r=ranges[k];Func<int,string> sv=i=>Convert.ToString(r.Row.Cells[2+i].Value).Trim();Func<int,double> sn=i=>{double v;string t=sv(i);if(!double.TryParse(t,System.Globalization.NumberStyles.Float,inv,out v))throw new Exception("Column schedule "+MarkKey(r.Row.Cells[0].Value)+": check "+r.Row.DataGridView.Columns[2+i].HeaderText+".");return v;};Func<int,int> si=i=>sv(i)==""?0:(int)Math.Round(sn(i));
   double h=r.To-r.From,w=sn(0),d=sn(1);int diaA=si(2),barsA=si(3),diaB=si(4),barsB=si(5),tieDia=si(6);string mode=sv(7);string tieText=sv(8);string level=r.From.ToString("0.00",inv)+" to "+r.To.ToString("0.00",inv)+" m";
   double lap=0;if(k<ranges.Count-1){double fy=diaA<=12?cfg.FySmall:cfg.FyLarge;lap=Math.Ceiling(Math.Max(300,fy<=420?0.071*fy*diaA:(0.13*fy-24)*diaA)/10)*10;}
   int scheduled=mode=="Spacing schedule"||ColumnTieSchedule.Looks(tieText)?ColumnTieSchedule.Count(tieText,h,w,d,tieDia,cover,cfg):0;
   var q=MiscStructureTakeoff.Member(item.Kind,id,desc,h,w,d,qty,cover,diaA,barsA,barsB>0?diaB:0,barsB,tieDia,scheduled>0?"Number of ties":mode,scheduled>0?scheduled:sn(8),(double)settings.Offset.Value,allowance+lap,soffit,ends,cfg);
   ColumnOpenTies.Add(q,w,d,cover,tieDia,si(9),si(10),columnOpenHooks.Text,cfg);
   foreach(var l in q.Steel.Result.Lines){if((l.Part??"").StartsWith("Column longitudinal"))l.Part+=" ("+level+")";l.Formula="Level "+level+(lap>0&&(l.Part??"").StartsWith("Column longitudinal")?" (+ "+lap.ToString("0",inv)+" mm compression lap into the range above)":"")+": "+l.Formula;}
   if(total==null){total=q;total.Steel.Length=(ranges[ranges.Count-1].To-ranges[0].From).ToString("R",inv);}else{total.Concrete+=q.Concrete;total.Forms+=q.Forms;total.Steel.Result.Lines.AddRange(q.Steel.Result.Lines);total.Steel.Result.Ties+=q.Steel.Result.Ties;}}
  return total;}
 internal int[] ColumnTargets{get{var s=memberSchedules.FirstOrDefault(m=>m.Kind=="Column");return s==null?new int[0]:s.Targets;}}
 void RefreshScheduleMarks(MemberSchedule s){var column=s.Estimate.Columns[ScheduleMarkColumn] as DataGridViewComboBoxColumn;if(column==null)return;
  var wanted=new List<string>{""};foreach(DataGridViewRow r in s.Schedule.Rows)if(!r.IsNewRow){string k=MarkKey(r.Cells[0].Value);if(k!=""&&!wanted.Contains(k,StringComparer.OrdinalIgnoreCase))wanted.Add(k);}
  /* a mark still used by a row stays selectable, so an older or edited project never loses it */
  foreach(DataGridViewRow r in s.Estimate.Rows)if(!r.IsNewRow){string k=MarkKey(r.Cells[column.Index].Value);if(k!=""&&!wanted.Contains(k))wanted.Add(k);}
  /* add and remove single items: clearing the list would blank the cells that use it */
  foreach(var k in wanted)if(!column.Items.Cast<object>().Any(i=>MarkKey(i)==k))column.Items.Add(k);foreach(var i in column.Items.Cast<object>().ToList())if(!wanted.Contains(MarkKey(i)))column.Items.Remove(i);}
 /* copies the schedule values into every estimate row with a mark; called at the start of every recalculation */
 void ApplyMemberSchedules(){if(memberSchedules.Count==0)return;bool before=filling;filling=true;GridEditHistory.Quiet++;try{foreach(var s in memberSchedules){RefreshScheduleMarks(s);
   var types=new Dictionary<string,DataGridViewRow>(StringComparer.OrdinalIgnoreCase);var dup=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(DataGridViewRow r in s.Schedule.Rows){if(r.IsNewRow)continue;string k=MarkKey(r.Cells[0].Value);r.Cells[0].ErrorText="";if(k=="")continue;if(types.ContainsKey(k)){if(s.Kind=="Column"&&s.Extra>0&&LevelRanges(s,k).Count>1)continue;dup.Add(k);r.Cells[0].ErrorText="Duplicate mark "+k;}else types[k]=r;}
   /* a column mark with level ranges shows its lowest range on the row and the full height */
   if(s.Kind=="Column"&&s.Extra>0)foreach(var k in types.Keys.ToList()){var ranges=LevelRanges(s,k);if(ranges.Count>0)types[k]=ranges[0].Row;}
   var used=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);int markIndex=s.Estimate.Columns[ScheduleMarkColumn].Index;
   foreach(DataGridViewRow row in s.Estimate.Rows){if(row.IsNewRow||IsExcludedRow(row))continue;var markCell=row.Cells[markIndex];string k=MarkKey(markCell.Value);markCell.ErrorText="";DataGridViewRow type=null;
    if(k!=""&&!types.TryGetValue(k,out type))markCell.ErrorText="Mark "+k+" is not on the "+s.Kind+" Schedule; the row keeps its own values.";
    for(int i=0;i<s.Targets.Length;i++){var cell=row.Cells[s.Targets[i]];if(type!=null){object v=type.Cells[s.First+i].Value;string text=v is bool?v.ToString():Convert.ToString(v);if(cell is DataGridViewCheckBoxCell)cell.Value=text.Equals("Yes",StringComparison.OrdinalIgnoreCase)||text.Equals("True",StringComparison.OrdinalIgnoreCase);else cell.Value=text;GridFormulas.Set(cell,null);cell.ReadOnly=true;cell.Style.BackColor=DesktopAppearance.Palette.Soft;cell.ToolTipText="From "+s.Kind+" Schedule "+k;}
     else if(cell.ReadOnly&&cell.ToolTipText.StartsWith("From ")){cell.ReadOnly=false;cell.Style.BackColor=Color.Empty;cell.ToolTipText="";}}
    if(type!=null&&s.Kind=="Column"&&s.Extra>0){var ranges=LevelRanges(s,k);var h=row.Cells[2];if(ranges.Count>0){h.Value=(ranges[ranges.Count-1].To-ranges[0].From).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);h.ReadOnly=true;h.Style.BackColor=DesktopAppearance.Palette.Soft;h.ToolTipText="From "+s.Kind+" Schedule "+k+": "+ranges.Count+" level range"+(ranges.Count==1?"":"s")+" ("+ranges[0].From.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" to "+ranges[ranges.Count-1].To.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" m)";}else if(h.ReadOnly&&h.ToolTipText.StartsWith("From ")){h.ReadOnly=false;h.Style.BackColor=Color.Empty;h.ToolTipText="";}}
    if(type!=null){List<string> list;if(!used.TryGetValue(k,out list))used[k]=list=new List<string>();list.Add(Convert.ToString(row.Cells[0].Value));}}
   int last=s.Schedule.Columns.Count-1;foreach(DataGridViewRow r in s.Schedule.Rows){if(r.IsNewRow)continue;List<string> list;string k=MarkKey(r.Cells[0].Value);r.Cells[last].Value=k!=""&&used.TryGetValue(k,out list)?list.Count+" row"+(list.Count==1?"":"s")+": "+string.Join(", ",list.Where(x=>x!="")):"";}}}
  finally{GridEditHistory.Quiet--;filling=before;}}
 static string RowMark(DataGridViewRow row){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(ScheduleMarkColumn))return null;int i=row.DataGridView.Columns[ScheduleMarkColumn].Index;var x=row.HeaderCell.Tag as RowExclusion;object v=x!=null&&i<x.Values.Length?x.Values[i]:row.Cells[i].Value;return MarkKey(v);}
 static void WriteRowMark(DataGridViewRow row,XmlElement entry){string k=RowMark(row);if(!string.IsNullOrEmpty(k))entry.SetAttribute("mark",k);}
 static void ReadRowMark(DataGridViewRow row,XmlElement entry){if(row.DataGridView==null||!row.DataGridView.Columns.Contains(ScheduleMarkColumn))return;var column=(DataGridViewComboBoxColumn)row.DataGridView.Columns[ScheduleMarkColumn];string k=entry.GetAttribute("mark").Trim();if(k!=""&&!column.Items.Contains(k))column.Items.Add(k);row.Cells[column.Index].Value=k;}
 void WriteMemberSchedules(XmlElement root){if(memberSchedules.Count==0)return;var doc=root.OwnerDocument;var section=doc.CreateElement("MemberSchedules");section.SetAttribute("version","1");foreach(var s in memberSchedules){var table=doc.CreateElement("Schedule");table.SetAttribute("kind",s.Kind);foreach(DataGridViewRow r in s.Schedule.Rows){if(r.IsNewRow||MarkKey(r.Cells[0].Value)==""&&MarkKey(r.Cells[1].Value)=="")continue;var e=doc.CreateElement("Type");for(int c=0;c<s.First+s.Targets.Length+s.Extra;c++){object v=r.Cells[c].Value;e.SetAttribute("c"+c,v==null?"":Convert.ToString(v));string fx=GridFormulas.Formula(r.Cells[c]);if(fx!=null)e.SetAttribute("f"+c,fx);}table.AppendChild(e);}section.AppendChild(table);}if(section.HasChildNodes)root.AppendChild(section);}
 /* files saved before v1.50.12 have no <MemberSchedules>: the schedules start empty and every row keeps its own values */
 void ReadMemberSchedules(XmlElement root){bool before=filling;filling=true;try{foreach(var s in memberSchedules)s.Schedule.Rows.Clear();var section=root["MemberSchedules"];/* files without wall footing types get the standard ones */if(section==null||!section.SelectNodes("Schedule").Cast<XmlElement>().Any(t=>t.GetAttribute("kind")=="WallFooting"))SeedWallFootingTypes();if(section==null)return;if(section.GetAttribute("version")!="1")throw new Exception("Unsupported column / footing schedule format.");
  foreach(XmlElement table in section.SelectNodes("Schedule")){var s=memberSchedules.FirstOrDefault(m=>m.Kind==table.GetAttribute("kind"));if(s==null)continue;foreach(XmlElement e in table.SelectNodes("Type")){if(s.Schedule.Rows.Count>10000)throw new Exception("Too many schedule types.");int n=s.Schedule.Rows.Add();for(int c=0;c<s.First+s.Targets.Length+s.Extra;c++){var cell=s.Schedule.Rows[n].Cells[c];string v=e.GetAttribute("c"+c);if(cell is DataGridViewComboBoxCell&&v!=""&&!((DataGridViewComboBoxCell)cell).Items.Contains(v))continue;cell.Value=v;GridFormulas.Set(cell,e.HasAttribute("f"+c)?e.GetAttribute("f"+c):null);}}}
  foreach(var s in memberSchedules)RefreshScheduleMarks(s);}finally{filling=before;}}
}
}
