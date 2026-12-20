using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* RC settings window (v16.10.54): "All members" reaches every member marked Same; a member made different keeps its own values. */
class RcAllMaterialsTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
 static object Get(object o,string name){return o.GetType().GetField(name,F).GetValue(o);}
 static string Text(object o,string name){return ((ComboBox)Get(o,name)).Text;}
 [STAThread]static void Main(){AccessCodes.Granted=true;var pow=new ProgramOfWorksForm();
  var foot=(DataGridView)Get(pow,"footings");int r=foot.Rows.Add();foot.Rows[r].Cells[25].Value="21";foot.Rows[r].Cells[26].Value="40";foot.Rows[r].Cells[27].Value="60";
  Action recalc=()=>pow.Recalculate();
  var w=new RcSettingsWindow(pow.RcMembers(),recalc,"Slab");
  var names=pow.RcMembers().Select(m=>m.Name).ToList();
  Check(names.SequenceEqual(new[]{"Beam","Column","Slab","Footing","Wall footing","Canopy / ledge","RC wall","Miscellaneous structures"}),"member tabs: "+string.Join(",",names));
  var start=pow.RcMembers();Check(start.All(m=>w.SameBox(m.Name).Checked==m.Get().Same(start.Select(x=>x.Get()).GroupBy(x=>x.ToString()).OrderByDescending(g=>g.Count()).First().First())||!w.SameBox(m.Name).Checked),"Same starts checked only when the member matches");
  foreach(var n in names)w.SameBox(n).Checked=true;
  /* RC wall made different first, then All members changed */
  w.SameBox("RC wall").Checked=false;
  w.PickAll(new RcMaterials{Fc=35,Small=60,Large=40});
  var beam=(EstimatorForm)Get(pow,"beam");var slab=(SlabEstimatorForm)Get(pow,"slab");var want=new RcMaterials{Fc=35,Small=60,Large=40};
  Check(beam.WorksMaterials.Same(want),"beam follows: "+beam.WorksMaterials);
  Check(slab.WorksMaterials.Same(want),"slab follows: "+slab.WorksMaterials);
  Check(Text(pow,"footingFc")=="35"&&Text(pow,"footingSmall")=="60"&&Text(pow,"footingLarge")=="40","footing follows");
  Check(Convert.ToString(foot.Rows[r].Cells[25].Value)=="35"&&Convert.ToString(foot.Rows[r].Cells[27].Value)=="40","existing footing row follows");
  var extras=(System.Collections.IDictionary)Get(pow,"extraMaterials");var col=extras["Column Estimate"];
  Check(((ComboBox)col.GetType().GetField("Fc").GetValue(col)).Text=="35","column follows");
  Check(Text(pow,"canopyFc")=="35","canopy follows");
  Check(Text(pow,"rcWallFc")!="35","RC wall kept its own f'c: "+Text(pow,"rcWallFc"));
  Check(w.AllStatus.Text.Contains("Own settings: RC wall"),"status names the member: "+w.AllStatus.Text);
  /* ticking Same again brings it in line */
  w.SameBox("RC wall").Checked=true;Check(Text(pow,"rcWallFc")=="35"&&Text(pow,"rcWallLarge")=="40","RC wall back to All members");
  /* reopened: every member matches, so all start Same */
  var again=new RcSettingsWindow(pow.RcMembers(),recalc,null);foreach(var n in names)Check(again.SameBox(n).Checked,n+" reopens Same");
  /* both rebar rows list Grade 40 then Grade 60, so each grade sits in the same column */
  Func<Control,IEnumerable<Control>> all=null;all=c=>c.Controls.Cast<Control>().SelectMany(x=>new[]{x}.Concat(all(x)));
  var rows=all(again).OfType<FlowLayoutPanel>().Where(f=>f.Controls.Count>0&&(f.Controls[0].Text=="Rebar 12 mm and below"||f.Controls[0].Text=="Rebar 16 mm and above")).ToList();
  Check(rows.Count>=2,"rebar rows found: "+rows.Count);
  foreach(var row in rows){var g=all(row).OfType<RadioButton>().Select(b=>b.Text).ToArray();Check(g.SequenceEqual(new[]{"Grade 40","Grade 60"}),"grade order: "+string.Join(",",g));}
  Console.WriteLine("RcAllMaterialsTests passed ("+checks+" checks)");
 }
}
