using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Owner (19 December 2026, "Wala bang mas easiest way para sa settings sa rc works? Or mas mabilis na pagselect?"; then "button
   mag open window na may sariling tabs ... check yung options kada tab yung mga needed lang"; chose the "RC settings" plan):
   one "RC settings" window (RC Start button, and "RC settings…" first in every RC estimate's Settings menu). First tab "All
   members": concrete f'c, rebar <= 12 mm and >= 16 mm grades and commercial lengths as one-click option buttons / check boxes.
   Then one tab per member with "Same as All members" (checked when the member already matches) and only the options that
   member needs; "More settings…" opens the full older panel. Every option is bound to the member's existing control, so the
   saved project format and the calculation events stay as they were. Nothing new is saved: a member reopens as "Same" when
   its values equal All members. Footing, canopy / ledge and RC wall materials are written to their existing rows too. */
struct RcMaterials {public double Fc;public int Small,Large;
 public bool Same(RcMaterials o){return Math.Abs(Fc-o.Fc)<1e-9&&Small==o.Small&&Large==o.Large;}
 public override string ToString(){return Fc.ToString("0",CultureInfo.InvariantCulture)+" MPa, G"+Small+" / G"+Large;}}
class RcMember {
 public string Name,LengthsNote;public Func<RcMaterials> Get;public Action<RcMaterials> Set;public Func<List<double>> Lengths;public Action<List<double>> SetLengths;
 public Action<FlowLayoutPanel> Extra;public Action More;
}
partial class EstimatorForm {
 internal RcMaterials WorksMaterials{get{return new RcMaterials{Fc=(double)concrete.SelectedItem,Small=((SteelSelection)gradeSmall.SelectedItem).Grade,Large=((SteelSelection)grade.SelectedItem).Grade};}}
 internal void SetWorksMaterials(RcMaterials m){
  if(WorksMaterials.Same(m))return;
  filling=true;try{SetConcrete(m.Fc);PickGrade(gradeSmall,m.Small);PickGrade(grade,m.Large);}finally{filling=false;}
  profileSnapshot=false;AutoConfiguration();
 }
 static void PickGrade(ComboBox box,int g){var item=box.Items.OfType<SteelSelection>().FirstOrDefault(s=>s.Grade==g);if(item!=null)box.SelectedItem=item;}
 internal NumericUpDown WorksCover{get{return cover;}}
 internal ComboBox WorksEndHooks{get{return mainHook;}}
 internal ComboBox WorksPieceAllowance{get{return anchorage;}}
 internal void AddRcSettingsMenu(Action open){settingsMenu.Items.Insert(0,new ToolStripMenuItem("RC settings…",null,(s,e)=>open()));}
}
partial class SlabEstimatorForm {
 bool settingMaterials;
 internal RcMaterials WorksMaterials{get{return new RcMaterials{Fc=double.Parse(fc.Text,CultureInfo.InvariantCulture),Small=small.SelectedIndex==1?60:40,Large=large.SelectedIndex==1?40:60};}}
 internal void SetWorksMaterials(RcMaterials m){
  if(WorksMaterials.Same(m)&&!storedProfile)return;
  settingMaterials=true;try{string f=m.Fc.ToString("0",CultureInfo.InvariantCulture);if(!fc.Items.Contains(f))fc.Items.Add(f);fc.SelectedItem=f;small.SelectedIndex=m.Small==60?1:0;large.SelectedIndex=m.Large==40?1:0;}finally{settingMaterials=false;}
  storedProfile=false;fc.Enabled=small.Enabled=large.Enabled=true;Recalculate();
 }
 internal NumericUpDown WorksCover{get{return cover;}}
 internal NumericUpDown WorksSupportWidth{get{return supportWidth;}}
 internal void AddRcSettingsMenu(Action open){settingsMenu.Items.Insert(0,new ToolStripMenuItem("RC settings…",null,(s,e)=>open()));}
}
partial class ProgramOfWorksForm {
 static RcMaterials Read(ComboBox fc,ComboBox small,ComboBox large){double f;if(!double.TryParse(fc.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out f))f=0;int s,l;int.TryParse(small.Text,out s);int.TryParse(large.Text,out l);return new RcMaterials{Fc=f,Small=s,Large=l};}
 static void Write(ComboBox fc,ComboBox small,ComboBox large,RcMaterials m){string f=m.Fc.ToString("0",CultureInfo.InvariantCulture);if(!fc.Items.Contains(f))fc.Items.Add(f);fc.SelectedItem=f;Pick(small,m.Small);Pick(large,m.Large);}
 static void Pick(ComboBox box,int g){string t=g.ToString(CultureInfo.InvariantCulture);if(box.Items.Contains(t))box.SelectedItem=t;}
 static void SetRows(DataGridView grid,int first,RcMaterials m){if(grid==null)return;string f=m.Fc.ToString("0",CultureInfo.InvariantCulture),s=m.Small.ToString(CultureInfo.InvariantCulture),l=m.Large.ToString(CultureInfo.InvariantCulture);foreach(DataGridViewRow r in grid.Rows){if(r.IsNewRow)continue;r.Cells[first].Value=f;r.Cells[first+1].Value=s;r.Cells[first+2].Value=l;}}
 /* writes to POW controls without each one recalculating; the caller recalculates once */
 void Quiet(Action a){bool before=filling;filling=true;try{a();}finally{filling=before;}}
 internal List<RcMember> RcMembers(){
  var list=new List<RcMember>();const string shared="Column, Wall footing and Miscellaneous structures use one commercial length list.";
  Func<string,ExtraMaterialControls> x=k=>{ExtraMaterialControls m;return extraMaterials.TryGetValue(k,out m)?m:null;};
  Action<List<double>> misc=v=>miscStock=new List<double>(v);
  list.Add(new RcMember{Name="Beam",Get=()=>beam.WorksMaterials,Set=beam.SetWorksMaterials,Lengths=()=>beam.WorksStockLengths,SetLengths=beam.SetWorksStockLengths,
   Extra=p=>{RcSettingsWindow.Number(p,"Cover mm",beam.WorksCover);RcSettingsWindow.Options(p,"Main bar end hooks",beam.WorksEndHooks);RcSettingsWindow.Options(p,"Main piece allowance",beam.WorksPieceAllowance);},
   More=()=>SettingsWorkspace.Show(this,"Beam",new[]{"Materials & calculation"},new Control[]{beam.WorksSettings})});
  var col=x("Column Estimate");
  if(col!=null)list.Add(new RcMember{Name="Column",Get=()=>Read(col.Fc,col.Small,col.Large),Set=m=>Quiet(()=>Write(col.Fc,col.Small,col.Large,m)),Lengths=()=>miscStock,SetLengths=misc,LengthsNote=shared,
   Extra=p=>{RcSettingsWindow.Number(p,"Cover mm",col.Cover);RcSettingsWindow.Number(p,"First / last tie offset mm",col.Offset);if(columnOpenHooks!=null)RcSettingsWindow.Options(p,"Open-tie end hooks",columnOpenHooks);}});
  list.Add(new RcMember{Name="Slab",Get=()=>slab.WorksMaterials,Set=slab.SetWorksMaterials,Lengths=()=>slab.WorksStockLengths,SetLengths=slab.SetWorksStockLengths,
   Extra=p=>{RcSettingsWindow.Number(p,"Cover mm",slab.WorksCover);RcSettingsWindow.Number(p,"Support (beam) width mm",slab.WorksSupportWidth);},
   More=()=>SettingsWorkspace.Show(this,"Slab",new[]{"Materials & calculation"},new Control[]{slab.WorksSettings})});
  list.Add(new RcMember{Name="Footing",Get=()=>Read(footingFc,footingSmall,footingLarge),Set=m=>Quiet(()=>{Write(footingFc,footingSmall,footingLarge,m);SetRows(footings,25,m);}),Lengths=()=>footingStock,SetLengths=v=>footingStock=new List<double>(v)});
  var wf=x("Wall Footing");
  if(wf!=null)list.Add(new RcMember{Name="Wall footing",Get=()=>Read(wf.Fc,wf.Small,wf.Large),Set=m=>Quiet(()=>Write(wf.Fc,wf.Small,wf.Large,m)),Lengths=()=>miscStock,SetLengths=misc,LengthsNote=shared,
   Extra=p=>RcSettingsWindow.Number(p,"Cover mm",wf.Cover)});
  list.Add(new RcMember{Name="Canopy / ledge",Get=()=>Read(canopyFc,canopySmall,canopyLarge),Set=m=>Quiet(()=>{Write(canopyFc,canopySmall,canopyLarge,m);SetRows(canopies,16,m);}),Lengths=()=>canopyStock,SetLengths=v=>canopyStock=new List<double>(v)});
  list.Add(new RcMember{Name="RC wall",Get=()=>Read(rcWallFc,rcWallSmall,rcWallLarge),Set=m=>Quiet(()=>{Write(rcWallFc,rcWallSmall,rcWallLarge,m);SetRows(rcWalls,19,m);}),Lengths=()=>rcWallStock,SetLengths=v=>rcWallStock=new List<double>(v)});
  var kinds=MiscStructureTakeoff.Names.Select(x).Where(m=>m!=null).ToList();
  if(kinds.Count>0)list.Add(new RcMember{Name="Miscellaneous structures",Get=()=>kinds.Select(m=>Read(m.Fc,m.Small,m.Large)).GroupBy(m=>m.ToString()).OrderByDescending(g=>g.Count()).First().First(),
   Set=m=>Quiet(()=>{foreach(var k in kinds)Write(k.Fc,k.Small,k.Large,m);}),Lengths=()=>miscStock,SetLengths=misc,LengthsNote=shared,
   /* each structure keeps its own grades (owner, 23 December 2026: "LIKE LINTEL BEAM GRADE 40 NA ATA TALAGA YON") */
   Extra=p=>{foreach(var n in MiscStructureTakeoff.Names){var k=x(n);if(k==null)continue;RcSettingsWindow.Grades(p,n+" - 12 mm and below",k.Small);RcSettingsWindow.Grades(p,n+" - 16 mm and above",k.Large);}},
   More=()=>{var names=MiscStructureTakeoff.Names;SettingsWorkspace.Show(this,"Miscellaneous Structures",names,names.Select(n=>(Control)extraMaterials[n].Panel).ToArray());}});
  return list;
 }
 internal void ShowRcSettings(string member){
  Commit();using(var w=new RcSettingsWindow(RcMembers(),()=>{Recalculate();RefreshStockChecks();},member))w.ShowDialog(this);
  Recalculate();RefreshStockChecks();
 }
 /* "RC settings…" first in each RC estimate's Settings menu, opening on that member */
 internal static string RcMemberOf(string page){switch(page){case "Column Estimate":return "Column";case "Footing Estimate":return "Footing";case "Wall Footing Estimate":return "Wall footing";case "RC Wall Estimate":return "RC wall";case "Canopy / Ledge Estimate":return "Canopy / ledge";case "Miscellaneous Structures":return "Miscellaneous structures";default:return null;}}
 void AddRcSettingsMenus(){beam.AddRcSettingsMenu(()=>ShowRcSettings("Beam"));slab.AddRcSettingsMenu(()=>ShowRcSettings("Slab"));}
}
class RcSettingsWindow:Form {
 public const string AllTab="All members";
 readonly List<RcMember> members;readonly Action recalc;RcMaterials all;List<double> allLengths;
 readonly Dictionary<RcMember,CheckBox> same=new Dictionary<RcMember,CheckBox>();readonly Dictionary<RcMember,Action> refresh=new Dictionary<RcMember,Action>();Action refreshAll;bool syncing;
 internal Label AllStatus;
 public RcSettingsWindow(List<RcMember> list,Action recalculate,string open){
  members=list;recalc=recalculate;Text="RC settings";ClientSize=new Size(880,640);MinimumSize=new Size(640,480);StartPosition=FormStartPosition.CenterParent;Font=UiScale.Regular(UiScale.Body);
  all=members.Select(m=>m.Get()).GroupBy(m=>m.ToString()).OrderByDescending(g=>g.Count()).First().First();allLengths=new List<double>(members[0].Lengths());
  AppBrand.Apply(this);var tabs=new NavigationTabs{Dock=DockStyle.Fill,AccessibleName="RC settings tabs"};
  var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(10),FlowDirection=FlowDirection.RightToLeft};var done=new Button{Text="Done",Width=110,Height=32,DialogResult=DialogResult.OK};footer.Controls.Add(done);
  footer.Controls.Add(new Label{Text="Changes apply at once. Save the project to keep them.",AutoSize=true,Padding=new Padding(0,8,14,0)});AcceptButton=done;CancelButton=done;
  tabs.TabPages.Add(AllPage());foreach(var m in members)tabs.TabPages.Add(MemberPage(m));
  Controls.Add(tabs);Controls.Add(footer);
  if(open!=null){var t=tabs.TabPages.Cast<TabPage>().FirstOrDefault(p=>p.Text==open);if(t!=null)tabs.SelectedTab=t;}
  PowTheme.Apply(this);RefreshAll();
 }
 internal CheckBox SameBox(string member){return same.First(kv=>kv.Key.Name==member).Value;}
 internal void PickAll(RcMaterials m){all=m;foreach(var x in members.Where(x=>same[x].Checked))x.Set(m);recalc();RefreshAll();}
 static FlowLayoutPanel Body(TabPage page){var b=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16)};page.Controls.Add(b);return b;}
 /* label on the left, options wrapping beside it (never under the label) */
 static FlowLayoutPanel Row(FlowLayoutPanel p,string label){var row=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=new Padding(0,0,0,8)};row.Controls.Add(new Label{Text=label,Width=210,Height=30,TextAlign=ContentAlignment.MiddleLeft,Margin=Padding.Empty});
  var options=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Margin=Padding.Empty,MaximumSize=new Size(600,0)};row.Controls.Add(options);p.Controls.Add(row);return options;}
 static RadioButton Radio(FlowLayoutPanel row,string text,Action pick){var r=new RadioButton{Text=text,AutoSize=true,Margin=new Padding(0,4,18,4)};r.CheckedChanged+=(s,e)=>{if(r.Checked)pick();};row.Controls.Add(r);return r;}
 /* option buttons bound to an existing list */
 public static void Options(FlowLayoutPanel p,string label,ComboBox box){
  var row=Row(p,label);var radios=new List<RadioButton>();bool sync=true;
  for(int i=0;i<box.Items.Count;i++){int n=i;radios.Add(Radio(row,box.GetItemText(box.Items[i]),()=>{if(!sync&&box.SelectedIndex!=n)box.SelectedIndex=n;}));}
  EventHandler follow=(s,e)=>{sync=true;try{for(int i=0;i<radios.Count;i++)radios[i].Checked=i==box.SelectedIndex;}finally{sync=false;}};
  follow(null,EventArgs.Empty);box.SelectedIndexChanged+=follow;row.Disposed+=(s,e)=>box.SelectedIndexChanged-=follow;
 }
 /* Grade 40 / Grade 60 buttons bound to an existing grade list ("40", "60") */
 public static void Grades(FlowLayoutPanel p,string label,ComboBox box){
  if(box==null)return;var row=Row(p,label);var radios=new List<RadioButton>();bool sync=true;
  foreach(var g in new[]{"40","60"}){var v=g;radios.Add(Radio(row,"Grade "+g,()=>{if(!sync&&box.Text!=v){int i=box.FindStringExact(v);if(i>=0)box.SelectedIndex=i;else box.Text=v;}}));}
  EventHandler follow=(s,e)=>{sync=true;try{radios[0].Checked=box.Text=="40";radios[1].Checked=box.Text=="60";}finally{sync=false;}};
  follow(null,EventArgs.Empty);box.SelectedIndexChanged+=follow;box.TextChanged+=follow;row.Disposed+=(s,e)=>{box.SelectedIndexChanged-=follow;box.TextChanged-=follow;};
 }
 /* a number box bound to an existing one */
 public static void Number(FlowLayoutPanel p,string label,NumericUpDown source){
  if(source==null)return;var row=Row(p,label);var n=new NumericUpDown{Minimum=source.Minimum,Maximum=source.Maximum,DecimalPlaces=source.DecimalPlaces,Increment=source.Increment,Value=source.Value,Width=110};
  n.ValueChanged+=(s,e)=>{if(source.Value!=n.Value)source.Value=n.Value;};row.Controls.Add(n);
 }
 List<double> FcValues(){var v=new List<double>{21,28,35};foreach(var m in members){var f=m.Get().Fc;if(f>0&&!v.Contains(f))v.Add(f);}v.Sort();return v;}
 Action Materials(FlowLayoutPanel p,Func<RcMaterials> get,Action<RcMaterials> set,List<Control> group){
  var values=FcValues();
  var fcRow=Row(p,"Concrete f'c");var fc=values.Select(v=>Radio(fcRow,v.ToString("0",CultureInfo.InvariantCulture)+" MPa",()=>{if(!syncing){var m=get();m.Fc=v;set(m);}})).ToList();
  var sRow=Row(p,"Rebar 12 mm and below");var sm=new[]{40,60}.Select(g=>Radio(sRow,"Grade "+g,()=>{if(!syncing){var m=get();m.Small=g;set(m);}})).ToList();
  var lRow=Row(p,"Rebar 16 mm and above");/* Grade 40 then Grade 60 in both rows, so each grade sits in the same column */var lg=new[]{40,60}.Select(g=>Radio(lRow,"Grade "+g,()=>{if(!syncing){var m=get();m.Large=g;set(m);}})).ToList();
  group.AddRange(new Control[]{fcRow.Parent,sRow.Parent,lRow.Parent});
  return ()=>{var m=get();for(int i=0;i<fc.Count;i++)fc[i].Checked=Math.Abs(values[i]-m.Fc)<1e-9;sm[0].Checked=m.Small==40;sm[1].Checked=m.Small==60;lg[0].Checked=m.Large==40;lg[1].Checked=m.Large==60;};
 }
 Action Lengths(FlowLayoutPanel p,Func<List<double>> get,Action<List<double>> set,List<Control> group){
  var row=Row(p,"Commercial lengths (m)");var boxes=CommercialBars.Lengths.Select(len=>{var c=new CheckBox{Text=len.ToString("0.##",CultureInfo.InvariantCulture),AutoSize=true,Margin=new Padding(0,4,14,4)};row.Controls.Add(c);return c;}).ToList();
  Action show=()=>{var cur=get();for(int i=0;i<boxes.Count;i++)boxes[i].Checked=cur.Contains(CommercialBars.Lengths[i]);};
  foreach(var c in boxes)c.CheckedChanged+=(s,e)=>{if(syncing)return;var picked=CommercialBars.Lengths.Where((len,i)=>boxes[i].Checked).ToList();if(picked.Count==0){syncing=true;try{show();}finally{syncing=false;}return;}set(picked);};
  group.Add(row.Parent);return show;
 }
 TabPage AllPage(){
  var page=new TabPage(AllTab);var p=Body(page);
  p.Controls.Add(new Label{Text="Choose once for every RC member. Members marked \"Same as All members\" follow at once; a member can be made different on its own tab.",AutoSize=true,MaximumSize=new Size(740,0),ForeColor=PowTheme.Muted,Margin=new Padding(0,0,0,16)});
  var group=new List<Control>();
  var mat=Materials(p,()=>all,PickAll,group);
  var len=Lengths(p,()=>allLengths,v=>{allLengths=v;foreach(var x in members.Where(x=>same[x].Checked))x.SetLengths(v);recalc();RefreshAll();},group);
  AllStatus=new Label{AutoSize=true,MaximumSize=new Size(740,0),ForeColor=PowTheme.Muted,Margin=new Padding(0,12,0,0)};p.Controls.Add(AllStatus);
  refreshAll=()=>{syncing=true;try{mat();len();}finally{syncing=false;}var differ=members.Where(x=>!same[x].Checked).Select(x=>x.Name).ToList();AllStatus.Text=differ.Count==0?"Every member uses these settings.":"Own settings: "+string.Join(", ",differ)+".";};
  return page;
 }
 TabPage MemberPage(RcMember m){
  var page=new TabPage(m.Name);var p=Body(page);var group=new List<Control>();
  bool matches=m.Get().Same(all)&&CommercialBars.FormatLengths(m.Lengths())==CommercialBars.FormatLengths(allLengths);
  var box=new CheckBox{Text="Same as All members (concrete, rebar grades, commercial lengths)",AutoSize=true,Checked=matches,Margin=new Padding(0,0,0,12)};same[m]=box;p.Controls.Add(box);
  var mat=Materials(p,m.Get,v=>{m.Set(v);recalc();RefreshAll();},group);
  var len=Lengths(p,m.Lengths,v=>{m.SetLengths(v);recalc();RefreshAll();},group);
  if(m.LengthsNote!=null){var note=new Label{Text=m.LengthsNote,AutoSize=true,ForeColor=PowTheme.Muted,Margin=new Padding(210,0,0,8)};p.Controls.Add(note);group.Add(note);}
  if(m.Extra!=null){p.Controls.Add(new Label{Text="Other settings",AutoSize=true,Font=UiScale.Semibold(UiScale.Body),Margin=new Padding(0,16,0,8)});m.Extra(p);}
  if(m.More!=null){var more=new Button{Text="More settings…",AutoSize=true,Height=34,Margin=new Padding(0,16,0,0)};more.Click+=(s,e)=>{m.More();recalc();RefreshAll();};p.Controls.Add(more);}
  refresh[m]=()=>{syncing=true;try{mat();len();}finally{syncing=false;}foreach(var c in group)c.Enabled=!box.Checked;};
  box.CheckedChanged+=(s,e)=>{if(box.Checked){m.Set(all);m.SetLengths(allLengths);recalc();}RefreshAll();};
  return page;
 }
 void RefreshAll(){foreach(var r in refresh.Values)r();if(refreshAll!=null)refreshAll();}
}
}
