using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* v16.9.0 (owner, 13 December 2026: "HOW ABOUT FOR COLUMN, AYUSIN MO"): the Column Schedule Formatter takes the RCDC column layout
   (plans with the column numbers C1, C2 ... on layers TxtLevel-* / TxtFlangeLevel-*) as a second DXF; with a layout loaded, Export writes
   one DXF - the layout with the new column marks in place of the RCDC numbers and the column schedule beside it (src/LayoutMarks.cs).
   Walls (CW1 ...) stay as they are. Without a layout, Export writes the schedule alone as before. */
partial class ColumnFormatterForm {
 Button layoutButton;string layoutPath;
 void AddLayoutCommands(FlowLayoutPanel tools,Control after){
  layoutButton=new Button{Text="Load layout DXF",AutoSize=true,AccessibleName="Load the column layout DXF (RCDC column numbers)"};layoutButton.Click+=(s,e)=>ChooseLayout();
  tools.Controls.Add(layoutButton);tools.Controls.SetChildIndex(layoutButton,tools.Controls.GetChildIndex(after)+1);
  new ToolTip().SetToolTip(layoutButton,"The RCDC column layout of the same building: its column numbers are replaced with the new marks.");}
 void UpdateLayoutExport(){export.Text=string.IsNullOrEmpty(layoutPath)?"Export revised DXF":"Export DXF (layout + schedule)";}
 void ChooseLayout(){using(var dialog=new OpenFileDialog{Title="Choose the column layout DXF (RCDC column numbers)",Filter="AutoCAD DXF (*.dxf)|*.dxf",CheckFileExists=true}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  try{var d=Dxf.Read(dialog.FileName);if(!d.ModelEntities().Any(e=>e.Type=="TEXT"||e.Type=="MTEXT"))throw new Exception("The layout DXF has no text.");layoutPath=dialog.FileName;layoutButton.Text="Layout: "+Path.GetFileName(layoutPath);
   status.Text=result==null?"Layout loaded. Load the column schedule and build the preview, then Export.":"Layout loaded. Export writes one DXF with the layout and the schedule.";}
  catch(Exception ex){AppMessage.Show(this,ex.Message,"Layout cannot be read",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
  UpdateLayoutExport();}
 /* each RCDC column number of a group -> the group's new mark */
 internal static Dictionary<string,string> LayoutMap(ColumnFormatResult r){var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var g in r.Groups)foreach(var src in g.Source)foreach(var one in src.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries)){string k=one.Trim().Replace(" ","").ToUpperInvariant();if(k!=""&&!map.ContainsKey(k))map[k]=g.Mark;}
  return map;}
 /* the combined drawing: the schedule is written and read back first (ColumnFormatter.Export), then laid beside the layout */
 internal static LayoutMarkResult CombineWithLayout(ColumnFormatResult r,string layout){string temp=Path.Combine(Path.GetTempPath(),"dtce-col-"+Guid.NewGuid().ToString("N")+".dxf");
  try{ColumnFormatter.Export(r,temp);return LayoutMarks.Build(Dxf.Read(layout),Dxf.Read(temp),LayoutMap(r),"LEVEL",r.Groups.Select(g=>g.Mark).ToList());}finally{try{if(File.Exists(temp))File.Delete(temp);}catch(Exception){}}}
 void ExportWithLayout(){try{Guard();if(result==null)throw new Exception("Build preview first.");}catch(Exception x){AppMessage.Show(this,x.Message,"Column export");return;}
  using(var dialog=new SaveFileDialog{Title="Export layout with the column schedule",Filter="AutoCAD DXF (*.dxf)|*.dxf",FileName=Path.GetFileNameWithoutExtension(layoutPath)+" - Revised.dxf",OverwritePrompt=true}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   try{string target=Path.GetFullPath(dialog.FileName);
    if(string.Equals(target,Path.GetFullPath(layoutPath),StringComparison.OrdinalIgnoreCase))throw new Exception("Choose a new file name. The app keeps the original DXF files.");
    var r=CombineWithLayout(result,layoutPath);
    if(r.Replaced==0)throw new Exception("No column number in the layout matches the schedule. Check that the layout and the schedule are of the same building.");
    string temp=Path.Combine(Path.GetDirectoryName(target),"."+Guid.NewGuid().ToString("N")+".dxf");
    try{r.Drawing.Write(temp);Dxf.Read(temp);File.Copy(temp,target,true);}finally{if(File.Exists(temp))File.Delete(temp);}
    string msg=r.Replaced+" column labels changed to the new marks; schedule at its own size, layout scaled 1:"+r.Scale.ToString("0.###")+" beside it (one block; EXPLODE to edit).";
    if(r.Unmatched.Count>0)msg+="\n\nNot in the schedule (left as they are): "+string.Join(", ",r.Unmatched);
    if(r.Skipped.Count>0)msg+="\n\nSchedule items not copied: "+string.Join(", ",r.Skipped);
    status.Text="Saved: "+target;AppMessage.Show(this,msg+"\n\n"+target,"Export complete",MessageBoxButtons.OK,MessageBoxIcon.Information);}
   catch(Exception ex){AppMessage.Show(this,ex.Message,"Not exported",MessageBoxButtons.OK,MessageBoxIcon.Error);}}}
}
}
