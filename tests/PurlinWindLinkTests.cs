using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* Purlin Design takes its wind loads from the Wind Load sheet (owner, 3 December 2026: "connect wind load sa purlin design") */
static class PurlinWindLinkTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 [STAThread]static void Main(){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;
  WindLink.Save(new CcSummary{Qh=1.8,GCpi=0.18,Angle=18.435,H=6,Exposure="C",Direction="NE"},"14.6 N, 121 E");
  var form=new PurlinDesignForm();form.Show();for(int i=0;i<10;i++)Application.DoEvents();
  var inputs=(Dictionary<string,Control>)typeof(DesignSheetForm).GetField("Inputs",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
  Check(inputs["WindSource"].Text.Contains("governing"),"a new purlin sheet takes the Wind Load sheet, governing zone ("+inputs["WindSource"].Text+")");
  inputs["Span"].Text="5";inputs["Spacing"].Text="1";for(int i=0;i<10;i++)Application.DoEvents();
  Check(!inputs["WindPressure"].Enabled&&!inputs["WindSuction"].Enabled,"linked fields locked");
  /* governing: the largest of zones 1-3 */double a,gp,gn;double best=0,worst=0;var w=WindLink.Load();for(int z=1;z<=3;z++){var q=WindLink.PurlinPressures(w,z,5,1,out a,out gp,out gn);best=Math.Max(best,q[0]);worst=Math.Min(worst,q[1]);}
  double ws=double.Parse(inputs["WindSuction"].Text,System.Globalization.CultureInfo.InvariantCulture),wp=double.Parse(inputs["WindPressure"].Text,System.Globalization.CultureInfo.InvariantCulture);
  Check(Math.Abs(ws-worst)<0.001&&Math.Abs(wp-best)<0.001,"pressure / suction = governing of zones 1-3 ("+wp+" / "+ws+" vs "+best+" / "+worst+")");
  var input=(PurlinDesignInput)typeof(PurlinDesignForm).GetMethod("Input",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);
  Check(input.WindBasis.Contains("qh = 1.8 kPa")&&input.WindBasis.Contains("zone 3 governs"),"wind basis for the report: "+input.WindBasis);
  var r=PurlinDesigner.Calculate(input);var rep=PurlinDesigner.Detailed(input,r);Check(rep.Contains("Effective wind area A = L x max(s, L / 3)")&&rep.Contains("Suction s = min(qh (GCp- - GCpi), -0.77)"),"calculation report shows the wind derivation");
  /* typed values: fields open, no wind basis */
  ((ComboBox)inputs["WindSource"]).SelectedIndex=0;for(int i=0;i<5;i++)Application.DoEvents();Check(inputs["WindPressure"].Enabled,"typed: fields open");
  input=(PurlinDesignInput)typeof(PurlinDesignForm).GetMethod("Input",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);Check(input.WindBasis=="","typed: no wind basis");
  form.Close();Console.WriteLine("PurlinWindLinkTests passed: "+checks+" checks");Environment.Exit(0);}
}
