using System;using System.Windows.Forms;
namespace BeamScheduleFormatter {
partial class ProgramOfWorksForm {
 string currentPowPath="";
 protected override bool ProcessCmdKey(ref Message message,Keys keys){/* the project commands, the same in every workspace (owner, 2 December 2026) */if(ProjectFileMenu.Key(keys,this,()=>SaveProjectAll()))return true;/* menu shortcuts (owner, 19 November 2026: "pwede naman shortcut key") */Action command=keys==(Keys.Control|Keys.P)?(Action)PreviewQuantityEngineeringReport:keys==(Keys.Control|Keys.Shift|Keys.P)?(Action)SaveQuantityEngineeringPdf:null;if(command!=null){try{command();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Bill of Quantities",MessageBoxButtons.OK,MessageBoxIcon.Information);}return true;}return base.ProcessCmdKey(ref message,keys);}
}
}
