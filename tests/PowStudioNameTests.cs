using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* v16.1.19: one Project name box in POW Studio step 1 (owner, 4 December 2026: "1 line sa project name"); the header buttons fit and
   the path label never covers them (owner: "yung buttons"). */
static class PowStudioNameTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 [STAThread]static int Main(){
  var a=PowWorkbookForm.SplitName("  CONVERGENCE AND SPECIAL SUPPORT PROGRAM (CSSP) - BASIC INFRASTRUCTURE PROGRAM (BIP) - MULTI-PURPOSE BUILDINGS / FACILITIES TO SUPPORT SOCIAL SERVICES - CONSTRUCTION (COMPLETION) OF MULTI-PURPOSE BUILDING ",90,4);
  Check(a.Length==4&&a.All(x=>x.Length<=90)&&string.Join(" ",a.Where(x=>x!=""))=="CONVERGENCE AND SPECIAL SUPPORT PROGRAM (CSSP) - BASIC INFRASTRUCTURE PROGRAM (BIP) - MULTI-PURPOSE BUILDINGS / FACILITIES TO SUPPORT SOCIAL SERVICES - CONSTRUCTION (COMPLETION) OF MULTI-PURPOSE BUILDING","split between words, nothing lost: "+string.Join(" | ",a));
  var b=PowWorkbookForm.SplitName("SHORT NAME",90,4);Check(b[0]=="SHORT NAME"&&b[1]==""&&b[3]=="","short name on line 1");
  var c=PowWorkbookForm.SplitName(string.Join(" ",Enumerable.Repeat("WORDWORDWORD",60)),90,4);Check(string.Join(" ",c).Split(' ').Count(x=>x!="")==60&&c[3].Length>90,"overflow kept on the last row");
  using(var f=new PowWorkbookForm()){f.Width=1000;f.Height=800;f.CreateControl();f.PerformLayout();Func<Control,IEnumerable<Control>> all=null;all=k=>k.Controls.Cast<Control>().SelectMany(x=>new[]{x}.Concat(all(x)));var ctl=all(f).ToList();
   var labels=ctl.OfType<Label>().Select(x=>x.Text).ToList();Check(labels.Contains("Project name")&&!labels.Any(x=>x.StartsWith("Project name (line")),"one Project name box");
   var save=ctl.OfType<Button>().First(x=>x.Text==ScopeBar.SaveText);var header=save.Parent.Parent;var crumb=header.Controls.OfType<Label>().First(x=>x.Text.StartsWith("Workspace"));
   foreach(var bt in save.Parent.Controls.OfType<Button>()){var r=new Rectangle(bt.Left+save.Parent.Left,bt.Top+save.Parent.Top,bt.Width,Math.Max(bt.Height,bt.MinimumSize.Height));Check(r.Top>=0&&r.Bottom<=header.Height,bt.Text+" inside the header "+r+" / "+header.Height);
    Check(!crumb.Bounds.IntersectsWith(r),bt.Text+" not under the path label "+crumb.Bounds+" "+r+" actions "+save.Parent.Bounds);}}
  Console.WriteLine("PowStudioNameTests: "+checks+" checks passed");return 0;}
}
