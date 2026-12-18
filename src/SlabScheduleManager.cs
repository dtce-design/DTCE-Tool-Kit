using System;using System.Collections.Generic;using System.Linq;using System.Drawing;using System.Windows.Forms;using System.Globalization;
namespace BeamScheduleFormatter {
/* owner (18 December 2026, "dapat yung mga naload na dxf schedule nakikita din or naeedit"; "hindi lang foundation pati beam column slab"):
   one window lists every slab mark - from the loaded DXF files and the manual ones - with its schedule, thickness and bars. A DXF mark is
   edited or deleted after its DXF schedule is turned into manual schedules (one per mark, same thickness and bars; the DXF file itself is
   not changed), so the estimate keeps it when saved. */
partial class SlabEstimatorForm {
 /* the DXF source at index becomes one manual source per mark, in its place */
 internal void ConvertSourceToManual(int index){var file=sourceFiles[index];if(ManualSlabSchedule.IsManual(file[1]))return;var rows=ManualSlabSchedule.ReadSource(file[1]);
  var manual=rows.Select(r=>new[]{"Manual "+r.Mark+".xml",ManualSlabSchedule.Write(r)}).ToList();var read=manual.Select(m=>ManualSlabSchedule.Read(m[1])).ToList();
  sourceFiles.RemoveAt(index);sourceFiles.InsertRange(index,manual);foreach(var r in read)schedules[r.Mark]=r;UpdateLoadedDxf();}
 int SourceIndexOf(string mark){return sourceFiles.FindIndex(f=>ManualSlabSchedule.ReadSource(f[1]).Any(r=>string.Equals(r.Mark,mark,StringComparison.OrdinalIgnoreCase)));}
 /* asks before a DXF schedule is turned into manual ones; true when the mark is (now) manual */
 bool MakeManual(IWin32Window owner,string mark){int index=SourceIndexOf(mark);if(index<0)return false;if(ManualSlabSchedule.IsManual(sourceFiles[index][1]))return true;
  int count=ManualSlabSchedule.ReadSource(sourceFiles[index][1]).Count;
  if(AppMessage.Show(owner,mark+" is from "+sourceFiles[index][0]+".\nTo edit it, the "+count+" marks of that DXF become editable schedules in this estimate (same thickness and bars). The DXF file is not changed.\n\nContinue?","Edit DXF slab schedule",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return false;
  ConvertSourceToManual(index);return true;}
 void ManageSlabSchedules(){Guard();grid.EndEdit();using(var form=new Form{Text="Slab schedules (DXF and manual)",Width=1100,Height=680,MinimumSize=new Size(760,520),StartPosition=FormStartPosition.CenterParent}){
   var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false};foreach(var h in new[]{"Slab mark","Schedule","Thickness mm","Bar groups","Takeoff rows using schedule"})list.Columns.Add(h,Math.Max(h=="Schedule"?240:130,TextRenderer.MeasureText(h,list.Font).Width+18));
   var details=new TextBox{Dock=DockStyle.Bottom,Height=220,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false};
   var note=new Label{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(12,4,12,4),ForeColor=PowTheme.Muted,Text="Every loaded DXF slab mark and the manual ones (Add = a slab missing from the DXF). Editing a schedule updates the takeoff rows that use it."};
   var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(12)};var add=new Button{Text="Add new schedule",AutoSize=true};var edit=new Button{Text="Edit selected",AutoSize=true};var remove=new Button{Text="Delete selected",AutoSize=true};var close=new Button{Text="Close",AutoSize=true,DialogResult=DialogResult.Cancel};tools.Controls.AddRange(new Control[]{add,edit,remove,close});
   Func<string> selected=()=>list.SelectedItems.Count==0?null:Convert.ToString(list.SelectedItems[0].Tag);
   Action refresh=()=>{string keep=selected();list.BeginUpdate();list.Items.Clear();foreach(var source in sourceFiles){bool manual=ManualSlabSchedule.IsManual(source[1]);foreach(var schedule in ManualSlabSchedule.ReadSource(source[1])){int uses=grid.Rows.Cast<DataGridViewRow>().Count(r=>!r.IsNewRow&&Cell(r,1)==schedule.Mark);
      var item=new ListViewItem(new[]{schedule.Mark,manual?"Manual":source[0],schedule.Thickness.ToString(CultureInfo.InvariantCulture),schedule.Bars.Count(b=>b!=null).ToString(),uses.ToString()}){Tag=schedule.Mark};list.Items.Add(item);if(schedule.Mark==keep)item.Selected=true;}}
     list.EndUpdate();details.Text=list.Items.Count==0?"No slab schedules yet. Load a slab schedule DXF or use Add new schedule.":"Select a schedule to see its reinforcement.";if(list.SelectedItems.Count==0&&list.Items.Count>0)list.Items[0].Selected=true;};
   list.SelectedIndexChanged+=(s,e)=>{string mark=selected();SlabScheduleRow schedule;if(mark==null||!schedules.TryGetValue(mark,out schedule))return;details.Text=mark+" — "+schedule.Thickness+" mm"+Environment.NewLine+string.Join(Environment.NewLine,Enumerable.Range(0,9).Select(n=>SlabScheduleReader.Columns[n]+": "+(schedule.Bars[n]==null?"—":schedule.Bars[n].Raw)));};
   add.Click+=(s,e)=>{try{AddManualSchedule(form);refresh();}catch(Exception ex){AppMessage.Show(form,ex.Message,"Slab schedules");}};
   Action doEdit=()=>{string mark=selected();if(mark==null)return;try{if(!MakeManual(form,mark)){refresh();return;}refresh();using(var dialog=new ManualSlabScheduleForm(schedules[mark],true))if(dialog.ShowDialog(form)==DialogResult.OK)ReplaceManualSchedule(dialog.Value);refresh();}catch(Exception ex){AppMessage.Show(form,ex.Message,"Slab schedules");}};
   edit.Click+=(s,e)=>doEdit();list.DoubleClick+=(s,e)=>doEdit();
   remove.Click+=(s,e)=>{string mark=selected();if(mark==null)return;int uses=grid.Rows.Cast<DataGridViewRow>().Count(r=>!r.IsNewRow&&Cell(r,1)==mark);
    if(AppMessage.Show(form,"Delete schedule "+mark+" and its "+uses+" takeoff row(s)?\nSave first if you need a backup.","Delete slab schedule",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    try{int index=SourceIndexOf(mark);if(index<0)return;if(!ManualSlabSchedule.IsManual(sourceFiles[index][1])&&ManualSlabSchedule.ReadSource(sourceFiles[index][1]).Count>1){ConvertSourceToManual(index);index=SourceIndexOf(mark);}RemoveSourceAt(index);}catch(Exception ex){AppMessage.Show(form,ex.Message,"Slab schedules");}refresh();};
   form.Controls.Add(list);form.Controls.Add(details);form.Controls.Add(tools);form.Controls.Add(note);form.CancelButton=close;refresh();PowTheme.Apply(form);form.ShowDialog(this);}}
}
}
