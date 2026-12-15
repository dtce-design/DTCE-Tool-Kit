using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* v16.10.22 (owner, 15 December 2026: "saka pwede magupload din ng layout"): the Foundation Formatter takes the RCDC foundation layout
   (footing marks FC1, FC2 ... on layer "Footing Nos") with the schedule in one pick ("Load source DXF", Ctrl+click both); with a layout loaded, Export writes one DXF - the
   layout with the new footing marks (F-001 ...) in place of the RCDC marks and the foundation schedule beside it (src/LayoutMarks.cs).
   Without a layout, Export writes the schedule alone as before. */
partial class FootingFormatterForm {
 string layoutPath,sourceName,material="";
 string SourceText(string mat){if(mat!=null)material=mat;return "Loaded DXF: "+(sourceName??"none")+(material==""?"":"  ("+material+")")+(string.IsNullOrEmpty(layoutPath)?"":"   |   Layout: "+Path.GetFileName(layoutPath));}
 void UpdateLayoutExport(){export.Text=string.IsNullOrEmpty(layoutPath)?"Export revised DXF":"Export DXF (layout + schedule)";}
 /* the file whose rows FootingScheduleReader reads is the schedule; the other is the layout (it must have text). A layout alone is
    taken for the schedule already loaded. */
 internal static void Split(IList<string> paths,out string schedule,out string layout){schedule=null;layout=null;
  if(paths.Count>2)throw new Exception("Choose the footing schedule DXF and, if you have it, its layout DXF (two files at most).");
  foreach(var p in paths){string m;bool isSchedule;try{FootingScheduleReader.Read(File.ReadAllText(p),out m);isSchedule=true;}catch(Exception){isSchedule=false;}
   if(isSchedule){if(schedule!=null)throw new Exception("Both files are footing schedules. Choose one schedule and its layout.");schedule=p;}
   else{if(layout!=null)throw new Exception("Neither file is a footing schedule from RCDC (FOOTING NUMBERS ... header).");
    if(!Dxf.Read(p).ModelEntities().Any(e=>e.Type=="TEXT"||e.Type=="MTEXT"))throw new Exception(Path.GetFileName(p)+" has no text: not a footing layout.");layout=p;}}}
 void LoadFiles(IList<string> paths){string schedule,layout;Split(paths,out schedule,out layout);
  if(schedule==null&&raw==null)throw new Exception("Choose the RCDC footing schedule DXF too (Ctrl+click it with the layout).");
  layoutPath=layout;
  UpdateLayoutExport();
  if(schedule!=null)LoadSource(File.ReadAllText(schedule),Path.GetFileName(schedule));
  else{source.Text=SourceText(null);status.Text="Layout loaded. Export writes one DXF with the layout and the schedule.";}}
 /* each RCDC footing mark of a group -> the group's new mark */
 internal static Dictionary<string,string> LayoutMap(FootingFormatResult r){var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var g in r.Groups)foreach(var src in g.Source){string k=(src.Mark??"").Replace(" ","").Trim().ToUpperInvariant();if(k!=""&&!map.ContainsKey(k))map[k]=g.Mark;}
  return map;}
 /* the schedule is written and read back first (FootingFormatter.Export), then laid beside the layout */
 internal static LayoutMarkResult CombineWithLayout(FootingFormatResult r,string layout){string temp=Path.Combine(Path.GetTempPath(),"dtce-ftg-"+Guid.NewGuid().ToString("N")+".dxf");
  try{FootingFormatter.Export(r,temp);return LayoutMarks.Build(Dxf.Read(layout),Dxf.Read(temp),LayoutMap(r),"FOOT",r.Groups.Select(g=>g.Mark).ToList());}finally{try{if(File.Exists(temp))File.Delete(temp);}catch(Exception){}}}
 void ExportWithLayout(){try{Guard();if(result==null)throw new Exception("Build preview first.");}catch(Exception x){AppMessage.Show(this,x.Message,"Footing export");return;}
  using(var dialog=new SaveFileDialog{Title="Export layout with the foundation schedule",Filter="AutoCAD DXF (*.dxf)|*.dxf",FileName=Path.GetFileNameWithoutExtension(layoutPath)+" - Revised.dxf",OverwritePrompt=true}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   try{string target=Path.GetFullPath(dialog.FileName);
    if(string.Equals(target,Path.GetFullPath(layoutPath),StringComparison.OrdinalIgnoreCase))throw new Exception("Choose a new file name. The app keeps the original DXF files.");
    var r=CombineWithLayout(result,layoutPath);
    if(r.Replaced==0)throw new Exception("No footing mark in the layout matches the schedule. Check that the layout and the schedule are of the same building.");
    FloorBatch.WriteChecked(r.Drawing,target);
    string msg=r.Replaced+" footing labels changed to the new marks; schedule at its own size, layout scaled 1:"+r.Scale.ToString("0.###")+" beside it (one block; EXPLODE to edit).";
    if(r.Unmatched.Count>0)msg+="\n\nNot in the schedule (left as they are): "+string.Join(", ",r.Unmatched);
    if(r.Skipped.Count>0)msg+="\n\nSchedule items not copied: "+string.Join(", ",r.Skipped);
    status.Text="Saved: "+target;AppMessage.Show(this,msg+"\n\n"+target,"Export complete",MessageBoxButtons.OK,MessageBoxIcon.Information);}
   catch(Exception ex){AppMessage.Show(this,ex.Message,"Not exported",MessageBoxButtons.OK,MessageBoxIcon.Error);}}}
}
}
