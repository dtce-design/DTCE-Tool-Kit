using System;using System.Linq;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
static class TopTabLayout {
 static readonly ConditionalWeakTable<Control,object> hooked=new ConditionalWeakTable<Control,object>();
 internal static readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Control,Form>> Bars=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Control,Form>>();
 /* a workspace's own command bar (not above a tab group): in a workspace window it goes to the row at the top; out of one it stays where it was made */
 internal static void Register(Control commands,Form owner){var home=commands.Parent;int index=home==null?0:home.Controls.GetChildIndex(commands);
  Bars.Add(new System.Collections.Generic.KeyValuePair<Control,Form>(commands,owner));owner.Disposed+=(s0,e0)=>{Bars.RemoveAll(x=>x.Key==commands);if(!commands.IsDisposed)commands.Dispose();};
  Action move=()=>{if(owner.IsDisposed)return;var window=WorkspaceWindow.Of(owner);if(window!=null){window.ShowCommands();return;}if(home!=null&&!home.IsDisposed&&commands.Parent!=home){home.Controls.Add(commands);home.Controls.SetChildIndex(commands,Math.Min(index,home.Controls.Count-1));commands.Dock=DockStyle.Top;RightAlign(commands);}};
  owner.Shown+=(s0,e0)=>move();owner.VisibleChanged+=(s0,e0)=>move();owner.ParentChanged+=(s0,e0)=>move();}
 /* a command row of its own sits at the right like the header commands of mock-up 07 (owner, 11 December 2026: "Placement ng buttons") */
 static readonly ConditionalWeakTable<Control,object> aligned=new ConditionalWeakTable<Control,object>();
 internal static void RightAlign(Control commands){var flow=commands as FlowLayoutPanel;if(flow==null)return;object o;if(aligned.TryGetValue(flow,out o)){Align(flow);return;}aligned.Add(flow,new object());bool busy=false;
  EventHandler again=(s,e)=>{if(busy)return;busy=true;try{Align(flow);}finally{busy=false;}};flow.Resize+=again;flow.ControlAdded+=(s,e)=>again(s,e);flow.ParentChanged+=again;Align(flow);}
 internal static void Align(FlowLayoutPanel flow){if(flow.IsDisposed)return;int side=DisplayScale.Px(16);
  if(flow.Dock!=DockStyle.Top&&flow.Dock!=DockStyle.Bottom){return;}
  int need=0;foreach(Control c in flow.Controls)if(c.Visible)need+=c.Width+c.Margin.Horizontal;int left=Math.Max(side,flow.ClientSize.Width-need-side);
  if(need+2*side>flow.ClientSize.Width)left=side;var p=flow.Padding;if(p.Left!=left)flow.Padding=new Padding(left,p.Top,side,p.Bottom);}
 internal static void AttachCommands(TabControl root,Control commands,Form owner){Action move=null;Action<Control> hook=null;/* the commands common to the whole tab group sit right above its tabs (owner, 27 November 2026: "yung mga button na common per group tabbed
    ilipat sa taas nila para maayos"), not inside the innermost page */
  /* inside a workspace window the commands of the open sheet sit in one row at the very top of the window, under its header (owner, 8 December 2026:
     "isang row na lang sa pinakataas"; supersedes the row above each tab group of 27 November) */
  Bars.Add(new System.Collections.Generic.KeyValuePair<Control,Form>(commands,owner));owner.Disposed+=(s0,e0)=>{Bars.RemoveAll(x=>x.Key==commands);if(!commands.IsDisposed)commands.Dispose();};
  move=()=>{if(root.IsDisposed)return;var window=WorkspaceWindow.Of(owner);if(window!=null){window.ShowCommands();return;}var host=root.Parent;if(host==null)return;if(commands.Parent!=host)host.Controls.Add(commands);commands.Dock=DockStyle.Top;RightAlign(commands);/* docking runs from the last child: the tabs fill what is left, the commands dock just above them */if(root.Dock==DockStyle.Fill){host.Controls.SetChildIndex(root,0);host.Controls.SetChildIndex(commands,1);}};hook=control=>{object old;if(hooked.TryGetValue(control,out old))return;hooked.Add(control,new object());var tabs=control as TabControl;if(tabs!=null){ModernUi.Navigation(tabs);tabs.SelectedIndexChanged+=(s,e)=>move();}foreach(Control child in control.Controls)hook(child);control.ControlAdded+=(s,e)=>hook(e.Control);};hook(root);owner.Shown+=(s,e)=>move();move();}
 internal static void Promote(Form owner,TabControl tabs,Control input,Control oldHost,Control commands,string caption,Control note=null){owner.SuspendLayout();try{if(oldHost!=null&&oldHost!=tabs){oldHost.Controls.Remove(tabs);owner.Controls.Remove(oldHost);oldHost.Dispose();}else owner.Controls.Remove(tabs);owner.Controls.Remove(input);var page=new TabPage(caption);input.Dock=DockStyle.Fill;page.Controls.Add(input);if(note!=null){owner.Controls.Remove(note);note.Dock=DockStyle.Top;page.Controls.Add(note);}var rest=tabs.TabPages.Cast<TabPage>().ToList();tabs.TabPages.Clear();tabs.TabPages.Add(page);foreach(var p in rest)tabs.TabPages.Add(p);tabs.Dock=DockStyle.Fill;owner.Controls.Add(tabs);owner.Controls.SetChildIndex(tabs,0);tabs.SelectedTab=page;AttachCommands(tabs,commands,owner);}finally{owner.ResumeLayout(true);}}
}
}
