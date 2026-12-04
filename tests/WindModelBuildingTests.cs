using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* the Wind sheet takes the building from the STAAD model (owner, 3 December 2026: "instead of building measurement why not yung mismong std file na lang?") */
static class WindModelBuildingTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static StringBuilder J,M;static Dictionary<string,int> ids;static int jn,mn;
 static void Reset(){J=new StringBuilder();M=new StringBuilder();ids=new Dictionary<string,int>();jn=0;mn=0;}
 static int P(double x,double y,double z){string k=x.ToString(Ci)+" "+y.ToString(Ci)+" "+z.ToString(Ci);int v;if(!ids.TryGetValue(k,out v)){v=++jn;ids[k]=v;J.Append(v+" "+k+";\n");}return v;}
 static void Mem(int a,int b){M.Append(++mn+" "+a+" "+b+";\n");}
 /* a frame 24 m along X and 12 m along Z (bays of 6 m), floors at the given levels above Y 0 */
 static void Frame(double[] levels){double prev=0;foreach(var y in levels){for(double x=0;x<=24;x+=6)for(double z=0;z<=12;z+=6)Mem(P(x,prev,z),P(x,y,z));
   for(double z=0;z<=12;z+=6)for(double x=0;x<24;x+=6)Mem(P(x,y,z),P(x+6,y,z));for(double x=0;x<=24;x+=6)for(double z=0;z<12;z+=6)Mem(P(x,y,z),P(x,y,z+6));prev=y;}}
 static StaadModel Model(){return RedundancyFactor.ReadModel("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n"+J+"MEMBER INCIDENCES\n"+M+"SUPPORTS\n");}
 [STAThread]static void Main(){AccessCodes.Granted=true;
  /* flat roof, three storeys */
  Reset();Frame(new[]{3.5,7,10.5});var b=WindEdgeLoads.BuildingFromModel(Model());
  Check(b!=null&&Math.Abs(b.X-24)<1e-6&&Math.Abs(b.Z-12)<1e-6,"plan 24 x 12 m: "+(b==null?"null":b.X+" x "+b.Z));
  Check(Math.Abs(b.Eave-10.5)<1e-6&&Math.Abs(b.Apex-10.5)<1e-6&&b.RidgeAlongX==null,"flat roof: eave = apex = 10.5 m: "+b.Eave+" / "+b.Apex);
  /* trusses spanning along Z (12 m) on each X frame line, rising 2 m to the middle: the ridge runs along X */
  Reset();Frame(new[]{4.0});for(double x=0;x<=24;x+=6){Mem(P(x,4,0),P(x,5,3));Mem(P(x,5,3),P(x,6,6));Mem(P(x,6,6),P(x,5,9));Mem(P(x,5,9),P(x,4,12));Mem(P(x,4,6),P(x,6,6));}
  b=WindEdgeLoads.BuildingFromModel(Model());
  Check(b!=null&&Math.Abs(b.Eave-4)<1e-6&&Math.Abs(b.Apex-6)<1e-6,"trussed roof: eave 4, apex 6: "+(b==null?"null":b.Eave+" / "+b.Apex));
  Check(b.RidgeAlongX==true,"ridge along X (trusses span along Z): "+b.RidgeAlongX);
  /* a pedestal level below the ground floor does not count in the heights */
  Reset();Frame(new[]{1.0,4.5,8});b=WindEdgeLoads.BuildingFromModel(Model());Check(b!=null&&Math.Abs(b.Apex-7)<1e-6,"ground beams at 1.0 m: heights from the ground level: "+(b==null?"null":b.Eave+" / "+b.Apex));
  /* the Wind sheet fills and locks the building from the model (wind-model link when the Load Combinations sheet is not open) */
  {Reset();Frame(new[]{4.0});for(double x=0;x<=24;x+=6){Mem(P(x,4,0),P(x,5,3));Mem(P(x,5,3),P(x,6,6));Mem(P(x,6,6),P(x,5,9));Mem(P(x,5,9),P(x,4,12));}
   DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes","STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n"+J+"MEMBER INCIDENCES\n"+M+"SUPPORTS\n"},{"beams",""}});
   var bf=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var form=new WindDesignForm();var inputs=(Dictionary<string,System.Windows.Forms.Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(form);
   ((System.Windows.Forms.ComboBox)inputs["StaadPlusX"]).SelectedIndex=0;form.ApplyModelGeometry();
   Check(inputs["BuildingWidth"].Text=="12"&&inputs["BuildingLength"].Text=="24"&&inputs["Eave"].Text=="4"&&inputs["Apex"].Text=="6","width 12 across the ridge, length 24 along it, eave 4, apex 6: "+inputs["BuildingWidth"].Text+" / "+inputs["BuildingLength"].Text+" / "+inputs["Eave"].Text+" / "+inputs["Apex"].Text);
   Check(((System.Windows.Forms.ComboBox)inputs["StaadPlusX"]).SelectedIndex==1,"STAAD +X along the ridge");Check(!inputs["BuildingWidth"].Enabled&&!inputs["Apex"].Enabled,"dimensions locked while the model gives them");
   DesignLoadsLink.Set("wind-model",new Dictionary<string,string>{{"nodes",""},{"beams",""}});form.ApplyModelGeometry();Check(inputs["BuildingWidth"].Enabled,"typed again without a model");form.Dispose();}
  Console.WriteLine("WindModelBuildingTests passed: "+checks+" checks");}
}
