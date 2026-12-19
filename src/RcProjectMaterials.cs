using System;using System.Collections;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Owner (19 December 2026, "Wala bang mas easiest way para sa settings sa rc works? Or mas mabilis na pagselect?"; chose
   "Isang setting sa lahat"): RC Start has one "Materials for all members" card - concrete f'c, rebar <= 12 mm and >= 16 mm
   grades and commercial lengths chosen once and applied to every RC member (beam, column, slab, footing, wall footing,
   canopy / ledge, RC wall, miscellaneous structures), existing footing / canopy / RC wall rows included. Member settings
   stay available to make one member different; the card names the members that differ. Nothing new is saved: the
   members keep their own values as before. */
struct RcMaterials {public double Fc;public int Small,Large;
 public bool Same(RcMaterials o){return Math.Abs(Fc-o.Fc)<1e-9&&Small==o.Small&&Large==o.Large;}
 public override string ToString(){return Fc.ToString("0",CultureInfo.InvariantCulture)+" MPa, G"+Small+" / G"+Large;}}
partial class EstimatorForm {
 internal RcMaterials WorksMaterials{get{return new RcMaterials{Fc=(double)concrete.SelectedItem,Small=((SteelSelection)gradeSmall.SelectedItem).Grade,Large=((SteelSelection)grade.SelectedItem).Grade};}}
 internal void SetWorksMaterials(RcMaterials m){
  if(WorksMaterials.Same(m))return;
  filling=true;try{SetConcrete(m.Fc);PickGrade(gradeSmall,m.Small);PickGrade(grade,m.Large);}finally{filling=false;}
  profileSnapshot=false;AutoConfiguration();
 }
 static void PickGrade(ComboBox box,int g){var item=box.Items.OfType<SteelSelection>().FirstOrDefault(s=>s.Grade==g);if(item!=null)box.SelectedItem=item;}
}
partial class SlabEstimatorForm {
 bool settingMaterials;
 internal RcMaterials WorksMaterials{get{return new RcMaterials{Fc=double.Parse(fc.Text,CultureInfo.InvariantCulture),Small=small.SelectedIndex==1?60:40,Large=large.SelectedIndex==1?40:60};}}
 internal void SetWorksMaterials(RcMaterials m){
  if(WorksMaterials.Same(m)&&!storedProfile)return;
  settingMaterials=true;try{string f=m.Fc.ToString("0",CultureInfo.InvariantCulture);if(!fc.Items.Contains(f))fc.Items.Add(f);fc.SelectedItem=f;small.SelectedIndex=m.Small==60?1:0;large.SelectedIndex=m.Large==40?1:0;}finally{settingMaterials=false;}
  storedProfile=false;fc.Enabled=small.Enabled=large.Enabled=true;Recalculate();
 }
}
partial class ProgramOfWorksForm {
 ComboBox allFc,allSmall,allLarge;Label allStatus;bool syncingAll;
 static readonly string[] AllFcChoices={"21","28","35"};
 static RcMaterials Read(ComboBox fc,ComboBox small,ComboBox large){double f;if(!double.TryParse(fc.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out f))f=0;int s,l;int.TryParse(small.Text,out s);int.TryParse(large.Text,out l);return new RcMaterials{Fc=f,Small=s,Large=l};}
 static void Write(ComboBox fc,ComboBox small,ComboBox large,RcMaterials m){string f=m.Fc.ToString("0",CultureInfo.InvariantCulture);if(!fc.Items.Contains(f))fc.Items.Add(f);fc.SelectedItem=f;Pick(small,m.Small);Pick(large,m.Large);}
 static void Pick(ComboBox box,int g){string t=g.ToString(CultureInfo.InvariantCulture);if(box.Items.Contains(t))box.SelectedItem=t;}
 /* Member name, its materials and its commercial lengths, in the Member settings order. */
 List<Tuple<string,RcMaterials,List<double>>> MemberMaterials(){
  var list=new List<Tuple<string,RcMaterials,List<double>>>();
  list.Add(Tuple.Create("Beam",beam.WorksMaterials,beam.WorksStockLengths));
  Action<string,string> extra=(name,kind)=>{ExtraMaterialControls m;if(extraMaterials.TryGetValue(kind,out m))list.Add(Tuple.Create(name,Read(m.Fc,m.Small,m.Large),miscStock));};
  extra("Column","Column Estimate");
  list.Add(Tuple.Create("Slab",slab.WorksMaterials,slab.WorksStockLengths));
  list.Add(Tuple.Create("Footing",Read(footingFc,footingSmall,footingLarge),footingStock));
  extra("Wall footing","Wall Footing");
  list.Add(Tuple.Create("Canopy / ledge",Read(canopyFc,canopySmall,canopyLarge),canopyStock));
  list.Add(Tuple.Create("RC wall",Read(rcWallFc,rcWallSmall,rcWallLarge),rcWallStock));
  foreach(var n in MiscStructureTakeoff.Names)extra(n,n);
  return list;
 }
 RcMaterials AllChoice(){return Read(allFc,allSmall,allLarge);}
 Control ProjectMaterialsBody(){
  var body=new FlowLayoutPanel{AutoSize=false,WrapContents=true,Margin=Padding.Empty,Padding=Padding.Empty};
  allFc=SettingChoice(body,"Concrete f'c (MPa)",AllFcChoices);allSmall=SettingChoice(body,"Rebar 12 mm and below",new[]{"40","60"});allLarge=SettingChoice(body,"Rebar 16 mm and above",new[]{"60","40"});
  foreach(var box in new[]{allFc,allSmall,allLarge}){box.Width=200;box.SelectedIndexChanged+=(s,e)=>{if(!syncingAll)ApplyToAllMembers();};}
  var lengths=new FlowLayoutPanel{Width=240,Height=76,FlowDirection=FlowDirection.TopDown,WrapContents=false};lengths.Controls.Add(new Label{Text="Commercial lengths",Width=235,Height=26});Button(lengths,"Choose for all…",ChooseAllLengths);body.Controls.Add(lengths);
  allStatus=new Label{AutoSize=true,MaximumSize=new Size(900,0),ForeColor=PowTheme.Muted,Margin=new Padding(4,8,0,0)};body.SetFlowBreak(lengths,true);body.Controls.Add(allStatus);
  body.VisibleChanged+=(s,e)=>{if(body.Visible)SyncProjectMaterials();};
  SyncProjectMaterials();return body;
 }
 /* Shows the value most members use; changing it is what applies it. */
 internal void SyncProjectMaterials(){
  if(allFc==null||allFc.IsDisposed)return;var members=MemberMaterials();
  var common=members.GroupBy(m=>m.Item2.ToString()).OrderByDescending(g=>g.Count()).First().First().Item2;
  syncingAll=true;try{Write(allFc,allSmall,allLarge,common);}finally{syncingAll=false;}
  ShowAllStatus(members);
 }
 void ShowAllStatus(List<Tuple<string,RcMaterials,List<double>>> members){
  if(allStatus==null)return;var choice=AllChoice();var lengths=CommercialBars.FormatLengths(beam.WorksStockLengths);
  var differ=members.Where(m=>!m.Item2.Same(choice)).Select(m=>m.Item1+" ("+m.Item2+")").ToList();
  var otherLengths=members.Where(m=>CommercialBars.FormatLengths(m.Item3)!=lengths).Select(m=>m.Item1).Distinct().ToList();
  int rows=RowsDiffering(footings,25,choice)+RowsDiffering(canopies,16,choice)+RowsDiffering(rcWalls,19,choice);
  var lines=new List<string>();
  lines.Add(differ.Count==0?"All members use "+choice+".":"Different materials: "+string.Join("; ",differ)+". Change a value above to use it for all, or keep them in Member settings.");
  if(rows>0)lines.Add(rows+" footing / canopy / RC wall row"+(rows==1?"":"s")+" keep other materials.");
  lines.Add("Commercial lengths "+lengths.Replace(",",", ")+" m"+(otherLengths.Count==0?" for all members.":"; different: "+string.Join(", ",otherLengths)+"."));
  allStatus.Text=string.Join("\n",lines);
 }
 static int RowsDiffering(DataGridView grid,int first,RcMaterials m){if(grid==null)return 0;int n=0;foreach(DataGridViewRow r in grid.Rows){if(r.IsNewRow)continue;var v=new[]{first,first+1,first+2}.Select(i=>Convert.ToString(r.Cells[i].Value,CultureInfo.InvariantCulture)).ToArray();double f;int s,l;if(!double.TryParse(v[0],NumberStyles.Float,CultureInfo.InvariantCulture,out f)||!int.TryParse(v[1],out s)||!int.TryParse(v[2],out l))continue;if(!new RcMaterials{Fc=f,Small=s,Large=l}.Same(m))n++;}return n;}
 void ApplyToAllMembers(){
  Commit();var m=AllChoice();if(m.Fc<=0||m.Small==0||m.Large==0)return;
  bool before=filling;filling=true;
  try{
   Write(footingFc,footingSmall,footingLarge,m);Write(canopyFc,canopySmall,canopyLarge,m);Write(rcWallFc,rcWallSmall,rcWallLarge,m);
   foreach(var x in extraMaterials.Values)Write(x.Fc,x.Small,x.Large,m);
   SetRows(footings,25,m);SetRows(canopies,16,m);SetRows(rcWalls,19,m);
  }finally{filling=before;}
  beam.SetWorksMaterials(m);slab.SetWorksMaterials(m);
  Recalculate();RefreshStockChecks();ShowAllStatus(MemberMaterials());
 }
 static void SetRows(DataGridView grid,int first,RcMaterials m){if(grid==null)return;string f=m.Fc.ToString("0",CultureInfo.InvariantCulture),s=m.Small.ToString(CultureInfo.InvariantCulture),l=m.Large.ToString(CultureInfo.InvariantCulture);foreach(DataGridViewRow r in grid.Rows){if(r.IsNewRow)continue;r.Cells[first].Value=f;r.Cells[first+1].Value=s;r.Cells[first+2].Value=l;}}
 void ChooseAllLengths(){
  var selected=StockLengthPicker.Choose(this,beam.WorksStockLengths);if(selected==null)return;
  footingStock=new List<double>(selected);canopyStock=new List<double>(selected);rcWallStock=new List<double>(selected);miscStock=new List<double>(selected);
  beam.SetWorksStockLengths(selected);slab.SetWorksStockLengths(selected);
  Recalculate();RefreshStockChecks();ShowAllStatus(MemberMaterials());
 }
}
}
