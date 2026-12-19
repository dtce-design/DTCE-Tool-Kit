using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BeamScheduleFormatter {
/* every workspace in groups with sub check boxes (ProgramAccess.Workspaces; owner, 19 December 2026): a heading checks / clears everything under it
   and shows partly checked when only some are; workspaces that share one access check together */
class AccessAppList:Panel {
 readonly List<CheckBox> boxes=new List<CheckBox>();int selected;bool painting;
 public event EventHandler Changed;
 /* height that shows every row without scrolling */
 public int ContentHeight{get{return boxes.Count==0?0:boxes[boxes.Count-1].Bottom+8;}}
 public AccessAppList(){AutoScroll=true;BackColor=Color.White;BorderStyle=BorderStyle.FixedSingle;
  int y=4;for(int i=0;i<ProgramAccess.Workspaces.Length;i++){var w=ProgramAccess.Workspaces[i];bool head=w.Mask==0;int index=i;
   var box=new CheckBox{Text=w.Name,UseMnemonic=false,AutoCheck=false,ThreeState=true,AutoSize=false,Location=new Point(8+w.Level*22,y),Size=new Size(520-w.Level*22,24),Font=ReportPaperScope.MakeFont(head?9.75f:9.25f,head&&w.Level==0?FontStyle.Bold:head?FontStyle.Italic:FontStyle.Regular),Tag=index};
   box.Click+=(o,e)=>Toggle(index);Controls.Add(box);boxes.Add(box);y+=head&&w.Level==0&&i>0?26:24;if(head&&w.Level==0&&i>0)box.Top+=2;}
  Resize+=(o,e)=>{foreach(var b in boxes)b.Width=Math.Max(120,ClientSize.Width-b.Left-8);};
 }
 /* the programs checked (ProgramAccess bits) */
 public int Selected{get{return selected;}set{selected=Expand(value);Show();}}
 /* a shared access (Schedule Formatters, Design Loads) granted by any of its bits shows whole */
 internal static int Expand(int v){v&=ProgramAccess.All;if((v&ProgramAccess.Formatters)!=0)v|=ProgramAccess.Formatters;if((v&ProgramAccess.DesignLoads)!=0)v|=ProgramAccess.DesignLoads;return v;}
 internal void Toggle(int i){int m=ProgramAccess.WorkspaceMask(i);selected=(selected&m)==m?selected&~m:selected|m;Show();var h=Changed;if(h!=null)h(this,EventArgs.Empty);}
 internal void Toggle(string name){for(int i=0;i<ProgramAccess.Workspaces.Length;i++)if(ProgramAccess.Workspaces[i].Name==name){Toggle(i);return;}throw new ArgumentException(name);}
 internal CheckState StateOf(string name){foreach(var b in boxes)if(b.Text==name)return b.CheckState;throw new ArgumentException(name);}
 void Show(){if(painting)return;painting=true;try{for(int i=0;i<boxes.Count;i++){int m=ProgramAccess.WorkspaceMask(i);boxes[i].CheckState=(selected&m)==m?CheckState.Checked:(selected&m)!=0?CheckState.Indeterminate:CheckState.Unchecked;}}finally{painting=false;}}
}
}
