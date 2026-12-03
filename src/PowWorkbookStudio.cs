using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* POW window layout. Owner (3 December 2026, "yung POW interface ibalik mo sa luma pero yung buttons layout ganon pa din. Ang gusto ko lang
   e nasusunod yung printed file ng excel"; supersedes the v6.0.3 POW Studio workflow): the workbook sheets themselves are the interface
   again - main tabs with the sheets as sub tabs, the formula bar and the searchable DUPA list - under the same header buttons
   (New project, File, Print, More, Save project). Printing follows the workbook's own page setup (WbPrintJob). */
sealed partial class PowWorkbookForm {
 internal static readonly Color StudioGreen=Color.FromArgb(35,117,86),StudioInk=Color.FromArgb(32,49,46),StudioMuted=Color.FromArgb(120,136,128),StudioLine=Color.FromArgb(224,231,225),StudioBack=Color.FromArgb(247,249,248);
 Panel formulaBar;readonly Label crumb=new Label{Dock=DockStyle.Fill,ForeColor=StudioMuted,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
 void BuildStudio(Control formula){SuspendLayout();Controls.Clear();BackColor=StudioBack;formulaBar=(Panel)formula;
  /* header: the same buttons as before */
  var header=new Panel{Dock=DockStyle.Top,Height=58,BackColor=Color.White,Padding=new Padding(20,12,20,12)};header.Paint+=(s,e)=>{using(var p=new Pen(StudioLine))e.Graphics.DrawLine(p,0,header.Height-1,header.Width,header.Height-1);};
  var actions=new FlowLayoutPanel{Dock=DockStyle.Right,AutoSize=true,WrapContents=false,BackColor=Color.White,Padding=Padding.Empty};
  Func<string,Action,bool,Button> act=(t,a,primary)=>{var b=new Button{Text=t,AutoSize=true,Height=34,Margin=new Padding(8,0,0,0),FlatStyle=FlatStyle.Flat};b.FlatAppearance.BorderColor=primary?StudioGreen:StudioLine;b.BackColor=primary?StudioGreen:Color.White;b.ForeColor=primary?Color.White:StudioInk;b.Click+=(s,e)=>{try{a();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};actions.Controls.Add(b);return b;};
  /* separate files in the File menu (owner, 1 December 2026: "mejo nagugulhan ako yung open separate file nasa export?") */var exp=new ContextMenuStrip();ProjectFileMenu.AddTo(exp.Items,this,()=>SaveProjectAll());exp.Items.Add(new ToolStripSeparator());exp.Items.Add("Export the POW as a separate file…",null,(s,e)=>SaveProject(true));exp.Items.Add("Import a separate POW file…",null,(s,e)=>OpenProject());
  var print=new ContextMenuStrip();print.Items.Add(new ToolStripMenuItem("Print this sheet…",null,(s,e)=>PrintSheets(false)){ShortcutKeyDisplayString="Ctrl+P"});print.Items.Add("Print preview",null,(s,e)=>PrintSheets(true));print.Items.Add(new ToolStripSeparator());print.Items.Add("Print DUPA of items with quantity…",null,(s,e)=>PrintDupas());
  var more=new ContextMenuStrip();more.Items.Add("Goal Seek… (What-If Analysis)",null,(s,e)=>GoalSeekDialog());more.Items.Add("Recalculate",null,(s,e)=>Recalculate(null));more.Items.Add(new ToolStripSeparator());more.Items.Add("Export POW settings (rates, DUPA sheets)…",null,(s,e)=>ExportRateSettings());more.Items.Add("Import POW settings…",null,(s,e)=>ImportRateSettings());more.Items.Add("Use the built-in rates again",null,(s,e)=>RemoveRateSettings());more.Items.Add(new ToolStripSeparator());more.Items.Add("Use another POW workbook…",null,(s,e)=>ImportWorkbook());
  act("New project",NewProject,false);var xb=act("File  ▾",()=>{},false);xb.Click+=(s,e)=>exp.Show(xb,new Point(0,xb.Height));var pb=act("Print  ▾",()=>{},false);pb.Click+=(s,e)=>print.Show(pb,new Point(0,pb.Height));
  var mb=act("More  ▾",()=>{},false);mb.Click+=(s,e)=>more.Show(mb,new Point(0,mb.Height));act("Save project",SaveProjectAll,true);
  header.Controls.Add(crumb);header.Controls.Add(actions);
  /* options row: Bill of Quantities link, zoom, rows marked X */
  var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,BackColor=StudioBack,Padding=new Padding(16,6,16,4)};
  var upd=new Button{Text="Update quantities from Bill of Quantities",AutoSize=true,Height=30,Margin=new Padding(0,0,12,0)};upd.Click+=(s,e)=>{try{SyncBoq(true);}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};tools.Controls.Add(upd);var seek=new Button{Text="Goal Seek…",AutoSize=true,Height=30,Margin=new Padding(0,0,12,0)};seek.Click+=(s,e)=>{try{GoalSeekDialog();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Goal Seek");}};tools.Controls.Add(seek);
  linkBoq.Margin=new Padding(0,7,16,0);tools.Controls.Add(linkBoq);tools.Controls.Add(new Label{Text="Zoom",AutoSize=true,Margin=new Padding(0,8,6,0),ForeColor=StudioMuted});zoom.Margin=new Padding(0,4,12,0);tools.Controls.Add(zoom);hideX.Margin=new Padding(0,7,0,0);tools.Controls.Add(hideX);
  /* the sheets */
  var body=new Panel{Dock=DockStyle.Fill,BackColor=StudioBack,Padding=new Padding(12,4,12,6)};body.Controls.Add(groups);
  status.Dock=DockStyle.Bottom;status.BackColor=Color.White;status.ForeColor=StudioMuted;
  Controls.Add(body);Controls.Add(tools);Controls.Add(header);Controls.Add(status);ResumeLayout(true);UpdateHeader();}
 /* header text: the POW project and whether it is saved */
 void UpdateHeader(){string name="";if(book!=null){var front=book.Sheet("FRONT PAGE");if(front!=null)name=string.Join(" ",new[]{8,9,10,11}.Select(r=>WbCalc.Text(Val(front,r,12)).Trim()).Where(x=>x!=""));}
  crumb.Text="Program of Works (POW)"+(name==""?"":"   ·   "+name)+"   ·   "+(projectPath==null?"new POW":System.IO.Path.GetFileName(projectPath))+(dirty?"   ●  not saved":"");}
}
}
