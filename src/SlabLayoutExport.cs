using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* v16.10.0 (owner, 13 December 2026: "GANON DIN SA LAYOUT, PAPALITAN YUNG SLAB MARK"): the Slab Schedule Formatter takes the RCDC slab
   layout (slab numbers S1, S2 ... on layer "Slab Nos") as a second DXF; with a layout loaded, Export writes one DXF - the layout with the
   new slab marks in place of the RCDC numbers and the revised slab schedule beside it (FloorBatch.CombineSlab, src/LayoutMarks.cs).
   "Multiple floors…" formats the slab schedules and layouts of several floors at once (src/FloorBatch.cs). */
partial class SlabFormatterForm {
 Button layoutButton;string layoutPath;
 void AddSlabLayoutCommands(FlowLayoutPanel tools){
  layoutButton=new Button{Text="Load layout DXF",AutoSize=true,AccessibleName="Load the slab layout DXF (RCDC slab numbers)"};layoutButton.Click+=(s,e)=>ChooseLayout();/* v16.10.8: not shown - the layout comes with the schedule in "Load source DXF" */
  var floors=new Button{Text="Multiple floors…",AutoSize=true,AccessibleName="Format the slab schedules and layouts of several floors"};
  floors.Click+=(s,e)=>{using(var f=new FloorBatchForm(FloorKind.Slab,merge.Checked,AciDetailing.IsAci(detailing)))f.ShowDialog(this);};tools.Controls.Add(floors);
  new ToolTip().SetToolTip(floors,"Load the slab schedule and layout DXFs of every floor; each floor gets its own slab marks (2S, 3S ...).");}
 void UpdateLayoutExport(){export.Text=string.IsNullOrEmpty(layoutPath)?"Export revised DXF":"Export DXF (layout + schedule)";}
 void SetLayout(string path){layoutPath=path;layoutButton.Text=path==null?"Load layout DXF":"Layout: "+Path.GetFileName(path);UpdateLayoutExport();}
 void ChooseLayout(){using(var dialog=new OpenFileDialog{Title="Choose the slab layout DXF (RCDC slab numbers)",Filter="AutoCAD DXF (*.dxf)|*.dxf",CheckFileExists=true}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  try{var d=Dxf.Read(dialog.FileName);if(!d.ModelEntities().Any(e=>e.Type=="TEXT"||e.Type=="MTEXT"))throw new Exception("The layout DXF has no text.");layoutPath=dialog.FileName;layoutButton.Text="Layout: "+Path.GetFileName(layoutPath);
   status.Text=result==null?"Layout loaded. Load the slab schedule and build the preview, then Export.":"Layout loaded. Export writes one DXF with the layout and the schedule.";if(raw!=null){UpdateLayoutExport();Build();}/* v16.10.27: the remarks come from the layout */}
  catch(Exception ex){AppMessage.Show(this,ex.Message,"Layout cannot be read",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
  UpdateLayoutExport();}
 void ExportWithLayout(){using(var dialog=new SaveFileDialog{Title="Export layout with the slab schedule",Filter="AutoCAD DXF (*.dxf)|*.dxf",FileName=Path.GetFileNameWithoutExtension(layoutPath)+" - Revised.dxf",OverwritePrompt=true}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   try{string target=Path.GetFullPath(dialog.FileName);
    if(string.Equals(target,Path.GetFullPath(layoutPath),StringComparison.OrdinalIgnoreCase))throw new Exception("Choose a new file name. The app keeps the original DXF files.");
    var r=FloorBatch.CombineSlab(result,layoutPath);
    if(r.Replaced==0)throw new Exception("No slab number in the layout matches the schedule. Check that the layout and the schedule are of the same floor.");
    FloorBatch.WriteChecked(r.Drawing,target);
    string msg=r.Replaced+" slab labels changed to the new marks; schedule at its own size, layout scaled 1:"+r.Scale.ToString("0.###")+" beside it."+LayoutMarks.BlockNote(r);
    if(r.Unmatched.Count>0)msg+="\n\nNot in the schedule (left as they are): "+string.Join(", ",r.Unmatched);
    if(r.Skipped.Count>0)msg+="\n\nSchedule items not copied: "+string.Join(", ",r.Skipped);
    status.Text="Saved: "+target;AppMessage.Show(this,msg+"\n\n"+target,"Export complete",MessageBoxButtons.OK,MessageBoxIcon.Information);}
   catch(Exception ex){AppMessage.Show(this,ex.Message,"Not exported",MessageBoxButtons.OK,MessageBoxIcon.Error);}}}
}
}
