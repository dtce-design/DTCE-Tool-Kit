using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using BeamScheduleFormatter;
/* v16.10.1 (owner, 13 December 2026: "mabagal lumipat sa kabilang tabs, super bagal din iload yung laman"): measures, on Windows, how long
   opening each design sheet / formatter takes and how long every tab switch takes until the message queue is empty. Writes
   test-results/tab-switch-timings.txt and fails when one switch between tabs already built takes longer than the limit. */
class TabSwitchProbe {
 static readonly List<string> lines=new List<string>();
 static volatile string current="start";
 static void Save(){string dir=Path.Combine(Directory.GetCurrentDirectory(),"test-results");Directory.CreateDirectory(dir);string[] copy;lock(lines)copy=lines.ToArray();File.WriteAllLines(Path.Combine(dir,"tab-switch-timings.txt"),copy);foreach(var l in copy)Console.WriteLine(l);}
 static T Field<T>(object o,string name){return (T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 static IEnumerable<Control> All(Control c){foreach(Control x in c.Controls){yield return x;foreach(var y in All(x))yield return y;}}
 /* pump until nothing is waiting (timers included), at most 1 s */
 static long Settle(Stopwatch w){long last=-1;for(int i=0;i<400&&w.ElapsedMilliseconds<1000;i++){Application.DoEvents();if(i>3&&w.ElapsedMilliseconds==last)break;last=w.ElapsedMilliseconds;System.Threading.Thread.Sleep(1);}return w.ElapsedMilliseconds;}
 static long Select(TabControl tabs,int index,string label){current=label;Console.WriteLine("select "+label);var w=Stopwatch.StartNew();tabs.SelectedIndex=index;long set=w.ElapsedMilliseconds;Application.DoEvents();long first=w.ElapsedMilliseconds;
  var page=tabs.SelectedTab;if(page!=null)page.Refresh();long painted=w.ElapsedMilliseconds;
  lock(lines)lines.Add(string.Format("{0,-70} select {1,5} ms  first pump {2,5} ms  painted {3,5} ms  controls {4}",label,set,first,painted,page==null?0:All(page).Count()));return painted;}
 static List<long> Walk(TabControl tabs,string path,int depth){var times=new List<long>();if(tabs==null||depth>1)return times;
  for(int i=0;i<tabs.TabCount;i++){string label=path+" > "+tabs.TabPages[i].Text;times.Add(Select(tabs,i,label));Settle(Stopwatch.StartNew());
   foreach(var inner in All(tabs.TabPages[i]).OfType<TabControl>().Where(t=>t.Visible&&t.TabCount>1).Take(1).ToList())times.AddRange(Walk(inner,label,depth+1));}
  /* the second round (top level only): every page is built now, so this is the pure switching cost */
  if(depth==0)for(int i=0;i<tabs.TabCount;i++)times.Add(Select(tabs,i,path+" > "+tabs.TabPages[i].Text+" (again)"));return times;}
 [STAThread] static int Main(){
  /* watchdog: a dialog or a hang must not stop the CI job - write what was measured and name the tab that hung */
  var dog=new System.Threading.Thread(()=>{System.Threading.Thread.Sleep(240000);lock(lines)lines.Add("HUNG (no answer after 240 s) at: "+current);Save();Environment.Exit(0);});dog.IsBackground=true;dog.Start();
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);ModernUi.Install();AccessCodes.Granted=true;OpenTimings.On=true;
  ProjectInfoStore.Save("Test project","Test location","Test office","Test address","2026-12-13");
  long worst=0;string worstAt="";
  using(var launcher=new LauncherForm()){launcher.Show();Settle(Stopwatch.StartNew());
   lock(lines)lines.Add("Screen DPI "+launcher.DeviceDpi+", DisplayScale factor "+DisplayScale.Factor);
   var w=Stopwatch.StartNew();launcher.ShowDesignSheets();lock(lines)lines.Add("Open Design Sheets: "+Settle(w)+" ms");
   var design=Field<TabControl>(launcher,"designTabs");var times=Walk(design,"Design Sheets",0);
   w=Stopwatch.StartNew();launcher.ShowFormatters();lock(lines)lines.Add("Open Formatters: "+Settle(w)+" ms");
   times.AddRange(Walk(Field<TabControl>(launcher,"formatterTabs"),"Formatters",0));
   foreach(var l in lines.Where(l=>l.Contains("(again)"))){long v=long.Parse(System.Text.RegularExpressions.Regex.Match(l,@"painted\s+(\d+)").Groups[1].Value);if(v>worst){worst=v;worstAt=l;}}
   foreach(Form f in Application.OpenForms.Cast<Form>().ToList())if(f!=launcher)try{f.Close();}catch(Exception){}
   launcher.Close();}
  lock(lines){lines.Add("Opening breakdown:");lock(OpenTimings.Lines)lines.AddRange(OpenTimings.Lines.Select(l=>"  "+l));}
  lock(lines)lines.Add("Slowest switch between built tabs: "+worst+" ms - "+worstAt.Trim());
  Save();
  if(worst>700){Console.WriteLine("FAIL: a switch between built tabs took "+worst+" ms");return 1;}
  Console.WriteLine("PASS: tab switching probe");return 0;}
}
