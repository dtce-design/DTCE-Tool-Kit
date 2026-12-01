using System;using System.Drawing;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* every message window of the app comes up in front (owner, 1 December 2026: "dapat yung mga ganitong window e laging nasa harap"): the box is
   owned by a tiny always-on-top window placed over the window in use, so it never opens behind a workspace window or behind another app; the
   window in use is disabled while the box is open, as an owned message box would do */
static class AppMessage {
 static Form TopOf(Form f){while(f!=null&&!f.TopLevel&&f.Parent!=null){var p=f.Parent.FindForm();if(p==null)break;f=p;}return f;}
 static Form Front(IWin32Window near){var active=Form.ActiveForm;if(active!=null&&active.Visible&&!active.IsDisposed)return TopOf(active);
  var c=near as Control;var t=c==null?null:TopOf(c.FindForm());if(t!=null&&t.Visible&&!t.IsDisposed)return t;Form last=null;foreach(Form o in Application.OpenForms)if(o.Visible&&o.TopLevel&&!o.IsDisposed)last=o;return last;}
 static DialogResult Run(IWin32Window near,Func<IWin32Window,DialogResult> show){Form owner=null,host=null;bool was=true;
  try{owner=Front(near);var area=owner!=null?owner.Bounds:Screen.PrimaryScreen.WorkingArea;
   host=new Form{TopMost=true,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Size=new Size(1,1),Opacity=0,Location=new Point(area.Left+area.Width/2,area.Top+area.Height/2)};
   host.Show();host.Activate();if(owner!=null){was=owner.Enabled;owner.Enabled=false;}}
  catch(Exception){if(host!=null){try{host.Dispose();}catch(Exception){}host=null;}}
  try{return show((IWin32Window)host??near);}
  finally{if(owner!=null&&!owner.IsDisposed){owner.Enabled=was;try{owner.Activate();}catch(Exception){}}if(host!=null)try{host.Close();host.Dispose();}catch(Exception){}}}
 internal static DialogResult Show(string text){return Run(null,o=>o==null?MessageBox.Show(text):MessageBox.Show(o,text));}
 internal static DialogResult Show(string text,string caption){return Run(null,o=>o==null?MessageBox.Show(text,caption):MessageBox.Show(o,text,caption));}
 internal static DialogResult Show(string text,string caption,MessageBoxButtons buttons){return Run(null,o=>o==null?MessageBox.Show(text,caption,buttons):MessageBox.Show(o,text,caption,buttons));}
 internal static DialogResult Show(string text,string caption,MessageBoxButtons buttons,MessageBoxIcon icon){return Run(null,o=>o==null?MessageBox.Show(text,caption,buttons,icon):MessageBox.Show(o,text,caption,buttons,icon));}
 internal static DialogResult Show(string text,string caption,MessageBoxButtons buttons,MessageBoxIcon icon,MessageBoxDefaultButton def){return Run(null,o=>o==null?MessageBox.Show(text,caption,buttons,icon,def):MessageBox.Show(o,text,caption,buttons,icon,def));}
 internal static DialogResult Show(IWin32Window owner,string text){return Run(owner,o=>o==null?MessageBox.Show(text):MessageBox.Show(o,text));}
 internal static DialogResult Show(IWin32Window owner,string text,string caption){return Run(owner,o=>o==null?MessageBox.Show(text,caption):MessageBox.Show(o,text,caption));}
 internal static DialogResult Show(IWin32Window owner,string text,string caption,MessageBoxButtons buttons){return Run(owner,o=>o==null?MessageBox.Show(text,caption,buttons):MessageBox.Show(o,text,caption,buttons));}
 internal static DialogResult Show(IWin32Window owner,string text,string caption,MessageBoxButtons buttons,MessageBoxIcon icon){return Run(owner,o=>o==null?MessageBox.Show(text,caption,buttons,icon):MessageBox.Show(o,text,caption,buttons,icon));}
 internal static DialogResult Show(IWin32Window owner,string text,string caption,MessageBoxButtons buttons,MessageBoxIcon icon,MessageBoxDefaultButton def){return Run(owner,o=>o==null?MessageBox.Show(text,caption,buttons,icon,def):MessageBox.Show(o,text,caption,buttons,icon,def));}
}
}
