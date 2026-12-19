using System;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* RC Start "Materials for all members" (v16.11.0): one f'c / grade choice reaches every RC member and its rows. */
class RcAllMaterialsTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
 static object Get(object o,string name){return o.GetType().GetField(name,F).GetValue(o);}
 static string Text(object o,string name){return ((ComboBox)Get(o,name)).Text;}
 [STAThread]static void Main(){AccessCodes.Granted=true;var pow=new ProgramOfWorksForm();
  var allFc=(ComboBox)Get(pow,"allFc");var allSmall=(ComboBox)Get(pow,"allSmall");var allLarge=(ComboBox)Get(pow,"allLarge");
  Check(allFc!=null&&allSmall!=null&&allLarge!=null,"card built on RC Start");
  var foot=(DataGridView)Get(pow,"footings");int r=foot.Rows.Add();foot.Rows[r].Cells[25].Value="21";foot.Rows[r].Cells[26].Value="40";foot.Rows[r].Cells[27].Value="60";
  allFc.SelectedItem="35";allSmall.SelectedItem="60";allLarge.SelectedItem="40";
  var beam=(EstimatorForm)Get(pow,"beam");var slab=(SlabEstimatorForm)Get(pow,"slab");
  var want=new RcMaterials{Fc=35,Small=60,Large=40};
  Check(beam.WorksMaterials.Same(want),"beam follows: "+beam.WorksMaterials);
  Check(slab.WorksMaterials.Same(want),"slab follows: "+slab.WorksMaterials);
  Check(Text(pow,"footingFc")=="35"&&Text(pow,"footingSmall")=="60"&&Text(pow,"footingLarge")=="40","footing settings follow");
  Check(Text(pow,"canopyFc")=="35"&&Text(pow,"rcWallLarge")=="40","canopy and RC wall follow");
  var extras=(System.Collections.IDictionary)Get(pow,"extraMaterials");var col=extras["Column Estimate"];
  Check(((ComboBox)col.GetType().GetField("Fc").GetValue(col)).Text=="35"&&((ComboBox)col.GetType().GetField("Small").GetValue(col)).Text=="60","column follows");
  Check(Convert.ToString(foot.Rows[r].Cells[25].Value)=="35"&&Convert.ToString(foot.Rows[r].Cells[26].Value)=="60"&&Convert.ToString(foot.Rows[r].Cells[27].Value)=="40","existing footing row follows");
  var status=((Label)Get(pow,"allStatus")).Text;Check(status.StartsWith("All members use 35 MPa, G60 / G40"),"status: "+status);
  /* one member made different in Member settings is named */
  ((ComboBox)Get(pow,"canopyFc")).SelectedItem="21";pow.GetType().GetMethod("SyncProjectMaterials",F).Invoke(pow,null);
  status=((Label)Get(pow,"allStatus")).Text;Check(allFc.Text=="35"&&status.Contains("Canopy / ledge (21 MPa"),"different member named: "+status);
  Console.WriteLine("RcAllMaterialsTests passed ("+checks+" checks)");
 }
}
