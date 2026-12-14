using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* v16.9.0 (owner, 13 December 2026: "GAWIN MO DING FEATURE SA FORMATTER YAN ... DALAWA ANG IUPLOAD SCHEDULE AT LAYOUT"): the Beam
   Schedule Formatter takes the RCDC framing layout as a second DXF; with a layout loaded, Export writes one DXF at once (owner: "HINDI
   NA HIWALAY NA COMBINED EXPORT"; "ISANG FILE NA AGAD") - the layout with the revised beam marks in place of the RCDC beam numbers and the
   revised schedule beside it (src/LayoutMarks.cs). Without a layout, Export writes the schedule alone as before. */
partial class MainForm {
 Button layoutButton;string layoutPath;
 void AddLayoutCommands(FlowLayoutPanel tools){
  layoutButton=new Button{Text="Load layout DXF",AutoSize=true,AccessibleName="Load the framing layout DXF (beam numbers)"};layoutButton.Click+=(s,e)=>ChooseLayout();
  /* v16.10.8: not shown - the layout comes with the schedule in "Load source DXF" */
  /* v16.10.0: several floors at once, each with its own prefix */
  var floors=new Button{Text="Multiple floors…",AutoSize=true,AccessibleName="Format the schedules and layouts of several floors"};floors.Click+=(s,e)=>{using(var f=new FloorBatchForm(FloorKind.Beam,merge.Checked,AciDetailing.IsAci(detailing)))f.ShowDialog(this);};
  tools.Controls.Add(floors);tools.Controls.SetChildIndex(floors,tools.Controls.GetChildIndex(browse)+1);
  new ToolTip().SetToolTip(floors,"Load the schedule and layout DXFs of every floor; each floor gets its own beam marks (2B, 3B ...).");}
 void UpdateLayoutExport(){if(layoutButton!=null)layoutButton.Enabled=!busy;if(export!=null)export.Text=string.IsNullOrEmpty(layoutPath)?"Export revised DXF":"Export DXF (layout + schedule)";}
 void SetLayout(string path){layoutPath=path;if(layoutButton!=null)layoutButton.Text=path==null?"Load layout DXF":"Layout: "+Path.GetFileName(path);UpdateLayoutExport();}
 void ChooseLayout(){using(var dialog=new OpenFileDialog{Title="Choose the framing layout DXF (RCDC beam numbers)",Filter="AutoCAD DXF (*.dxf)|*.dxf",CheckFileExists=true}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  try{var d=Dxf.Read(dialog.FileName);if(!d.ModelEntities().Any(e=>e.Type=="TEXT"||e.Type=="MTEXT"))throw new Exception("The layout DXF has no text.");layoutPath=dialog.FileName;layoutButton.Text="Layout: "+Path.GetFileName(layoutPath);
   status.Text=result==null?"Layout loaded. Load the schedule and build the preview, then Export.":"Layout loaded. Export writes one DXF with the layout and the schedule.";}
  catch(Exception ex){AppMessage.Show(this,ex.Message,"Layout cannot be read",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
  UpdateLayoutExport();}
 void ExportWithLayout(){if(!AccessCodes.CanUseApp(1)){AppMessage.Show("Access code required.");return;}if(result==null||string.IsNullOrEmpty(layoutPath))return;
  using(var dialog=new SaveFileDialog{Title="Export layout with the revised schedule",Filter="AutoCAD DXF (*.dxf)|*.dxf",FileName=Path.GetFileNameWithoutExtension(layoutPath)+" - Revised.dxf",OverwritePrompt=true}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   try{string target=Path.GetFullPath(dialog.FileName);
    if(string.Equals(target,Path.GetFullPath(layoutPath),StringComparison.OrdinalIgnoreCase)||analysis!=null&&string.Equals(target,Path.GetFullPath(analysis.Path),StringComparison.OrdinalIgnoreCase))throw new Exception("Choose a new file name. The app keeps the original DXF files.");
    var map=LayoutMarks.Map(result.Rows);var r=LayoutMarks.Build(Dxf.Read(layoutPath),result.Drawing,map);
    if(r.Replaced==0)throw new Exception("No beam number in the layout matches the schedule. Check that the layout and the schedule are of the same floor.");
    string temp=Path.Combine(Path.GetDirectoryName(target),"."+Guid.NewGuid().ToString("N")+".dxf");
    try{r.Drawing.Write(temp);Dxf.Read(temp);File.Copy(temp,target,true);}finally{if(File.Exists(temp))File.Delete(temp);}
    string msg=r.Replaced+" beam labels changed to the revised marks; schedule at its own size, layout scaled 1:"+r.Scale.ToString("0.###")+" beside it (one block; EXPLODE to edit).";
    if(r.Unmatched.Count>0)msg+="\n\nNot in the schedule (left as they are): "+string.Join(", ",r.Unmatched);
    if(r.Skipped.Count>0)msg+="\n\nSchedule items not copied: "+string.Join(", ",r.Skipped);
    status.Text="Saved: "+target;AppMessage.Show(this,msg+"\n\n"+target,"Export complete",MessageBoxButtons.OK,MessageBoxIcon.Information);}
   catch(Exception ex){AppMessage.Show(this,ex.Message,"Not exported",MessageBoxButtons.OK,MessageBoxIcon.Error);}}}
 /* tests: the combined drawing without dialogs */
 internal LayoutMarkResult LayoutForTest(string layout){return LayoutMarks.Build(Dxf.Read(layout),result.Drawing,LayoutMarks.Map(result.Rows));}
}
}
