using System;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* the Roof live load (LLR) tab has its own calculation report (owner, 29 November 2026: "calculation report ni LLR wala?") */
static class RoofLiveReportTabTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static Control Find(Control c,Func<Control,bool> p){if(p(c))return c;foreach(Control k in c.Controls){var r=Find(k,p);if(r!=null)return r;}return null;}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  var form=new LoadCombinationsForm();form.Show();for(int i=0;i<20;i++)Application.DoEvents();
  var page=Find(form,c=>c is TabPage&&c.Text=="Calculation report"&&c.Parent!=null&&c.Parent.Parent is TabPage&&c.Parent.Parent.Text=="Roof live load (LLR)");
  Check(page!=null,"Roof live load (LLR) has a Calculation report sub tab");
  Check(Find(page,c=>c is Button&&c.Text.StartsWith("Print"))!=null,"with a Print / Save PDF button");
  form.ShowRoofLiveReport();var view=(CalculationReportView)typeof(LoadCombinationsForm).GetField("roofLiveReport",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
  Check(view.Document!=null&&view.PageCount>=1,"the LLR report is shown ("+view.PageCount+" pages)");
  form.Close();form.Dispose();Console.WriteLine("RoofLiveReportTabTests passed: "+checks+" checks");Environment.Exit(0);}
}
