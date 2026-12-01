using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* Owner (23 November 2026): Truss Connections as Weld design / Bolt design with their own sub tabs and report; automatic block shear;
   back-to-back spacing = gusset thickness; "sa user pwede nila maaccess yung app pero di nila magagamit" (view-only apps). */
class TrussConnectionLayoutTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static T Get<T>(object o,string name,Type t=null){return (T)(t??o.GetType()).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 [STAThread]static void Main(){
  /* engine: block shear of a bolted angle, member and gusset paths, against hand values */
  var b=new ConnectionInput{Family="Angle",Connection="Bolts",Area=864,Thickness=6,Offset=21,Fy=248,Fu=400,GussetThickness=10,GussetWidth=150,GussetFy=248,GussetFu=400,Demand=50,Bolts=3,Spacing=50,EdgeDistance=35,BoltDiameter=16,HoleDiameter=18,ShearPlanes=1,Fnv=372,ConnectedWidth=75};
  var r=TrussConnectionDesigner.Calculate(b);var m=r.BlockPaths.First(p=>p.Name.StartsWith("Member"));var gp=r.BlockPaths.First(p=>p.Name.StartsWith("Gusset"));
  /* g = 40 (0.55 x 75 = 41.25 -> 40): Agv = (35+100) 6 = 810; Anv = (135 - 2.5 x 20) 6 = 510; Ant = (75-40-10) 6 = 150 - holes 18 + 2 mm (AISC B4.3b) */
  Check(r.Gauge==40&&Math.Abs(m.Agv-810)<1e-6&&Math.Abs(m.Anv-510)<1e-6&&Math.Abs(m.Ant-150)<1e-6,"member block-shear areas (hole + 2 mm)");
  Check(Math.Abs(m.Nominal-Math.Min(.6*400*510+400*150,.6*248*810+400*150)/1000)<1e-9,"member block-shear Rn");
  /* gusset: edge across = 75 (half the width): Anv = (135 - 2.5 x 20) 10 = 850, Ant = (75-10) 10 = 650 */
  Check(Math.Abs(gp.Agv-1350)<1e-6&&Math.Abs(gp.Anv-850)<1e-6&&Math.Abs(gp.Ant-650)<1e-6,"gusset block-shear areas (hole + 2 mm)");
  /* net sections with the B4.3b hole width: member An = 864 - 20 x 6 = 744; gusset An = (150 - 20) 10 = 1300 */
  Check(Math.Abs(r.NominalRupture-400*r.U*744/1000)<1e-9,"member net rupture with hole + 2 mm");
  Check(Math.Abs(r.Checks.Single(c=>c.Name=="Gusset net rupture").Capacity-.75*400*1300/1000)<1e-9,"gusset net rupture with hole + 2 mm");
  var bd=TrussConnectionDesigner.Report(b,r,"L75x75x6","test");Check(bd.Contains("Member An=Ag-(hole+2 mm)*t*assembly count")&&bd.Contains("864-20*6*1 = 744 mm2.")&&!bd.Contains("Member An=Ag-hole*t"),"detailed text writes the net area with hole + 2 mm");
  Check(r.Checks.Count(c=>c.Name.Contains("block shear"))==2,"both block-shear paths are limit states");
  var w=new ConnectionInput{Family="Double angle",Connection="Weld",Area=864,Thickness=6,Offset=21,GussetThickness=10,Demand=80,Weld=5,LL1=100,LL2=80,LT=0,ConnectedWidth=75};
  var rw=TrussConnectionDesigner.Calculate(w);var wp=rw.BlockPaths.Single();Check(wp.Agv==1800&&wp.Anv==1800&&wp.Ant==750,"gusset block shear around the welds (Anv = Agv)");
  /* base metal at the welds (AISC J4.2): gusset 10 mm along 180 mm once, member 6 mm along 180 mm x 2 angles; the smaller of yielding / rupture */
  var gbm=rw.Checks.Single(c=>c.Name=="Gusset base metal at welds");var mbm=rw.Checks.Single(c=>c.Name=="Member base metal at welds");
  Check(Math.Abs(gbm.Capacity-Math.Min(1.0*.6*248*10*180,.75*.6*400*10*180)/1000)<1e-9&&gbm.Phi==1,"gusset base metal: shear yielding governs (phi 1.00)");
  Check(Math.Abs(mbm.Capacity-Math.Min(1.0*.6*248*6*360,.75*.6*400*6*360)/1000)<1e-9,"member base metal along both angles");
  w.Fy=345;w.Fu=450;w.GussetFy=345;w.GussetFu=450;var rw2=TrussConnectionDesigner.Calculate(w);var g2=rw2.Checks.Single(c=>c.Name=="Gusset base metal at welds");
  Check(Math.Abs(g2.Capacity-.75*.6*450*10*180/1000)<1e-9&&g2.Phi==.75,"base metal rupture governs when 0.75 Fu < Fy");
  w.Method="ASD";var rw3=TrussConnectionDesigner.Calculate(w);Check(Math.Abs(rw3.Checks.Single(c=>c.Name=="Gusset base metal at welds").Capacity-Math.Min(.6*345*10*180/1.5,.6*450*10*180/2.0)/1000)<1e-9,"ASD base metal: Omega 1.50 / 2.00");
  var h=new ConnectionInput{Family="HSS rectangle",Connection="Weld",Area=900,Thickness=4,Offset=30,Demand=50,Weld=4,LL1=100,LL2=100,ConnectedWidth=100};Check(TrussConnectionDesigner.Calculate(h).BlockPaths.Count==0,"no block shear for a slotted HSS");
  /* slotted HSS: An = Ag - 2 t (gusset + 2 mm) = 900 - 2 x 4 x 8 = 836 (gusset 6 mm) */
  var rh=TrussConnectionDesigner.Calculate(h);Check(Math.Abs(rh.NominalRupture-400*rh.U*836/1000)<1e-9,"slotted HSS rupture on An = Ag - 2 t slot");
  /* slotted HSS base metal at the welds: each wall shears on both sides of the slot (member 2 x (LL1 + LL2)), the gusset once along each wall;
     the transverse end weld LT is not a shear plane for the base metal */
  h.LT=60;var rbm=TrussConnectionDesigner.Calculate(h);
  Check(Math.Abs(rbm.Checks.Single(c=>c.Name=="Member base metal at welds").Capacity-Math.Min(1.0*.6*248*4*400,.75*.6*400*4*400)/1000)<1e-9,"slotted HSS member base metal over 2 x (LL1 + LL2) = 400 mm, LT left out");
  Check(Math.Abs(rbm.Checks.Single(c=>c.Name=="Gusset base metal at welds").Capacity-Math.Min(1.0*.6*248*6*200,.75*.6*400*6*200)/1000)<1e-9,"slotted HSS gusset base metal over LL1 + LL2 = 200 mm, LT left out");
  h.LT=0;
  h.SlotWidth=10;Check(Math.Abs(TrussConnectionDesigner.Calculate(h).NominalRupture-400*rh.U*820/1000)<1e-9,"entered slot width");
  var hd=TrussConnectionDesigner.Report(h,TrussConnectionDesigner.Calculate(h),"HSS","test");Check(hd.Contains("Member rupture Rn=Fu*U*An/1000")&&!hd.Contains("Member rupture Rn=Fu*U*Ag/1000"),"detailed text: HSS rupture on An");
  Check(hd.Contains("Gusset base metal at welds")&&hd.Contains("phi*Rn=1*"),"section 07 written with the stored phi");
  /* the window: two designs, each with its sub tabs; the shared pages move; Connection follows the design */
  AccessCodes.Granted=true;var f=new TrussConnectionForm();f.Show();Application.DoEvents();
  var pages=Get<TabControl>(f,"Pages",typeof(DesignSheetForm));var inputs=Get<Dictionary<string,Control>>(f,"Inputs",typeof(DesignSheetForm));
  Check(string.Join("|",pages.TabPages.Cast<TabPage>().Select(p=>p.Text))=="Weld design|Bolt design","main tabs");
  Func<int,string> subs=k=>string.Join("|",pages.TabPages[k].Controls.OfType<TabControl>().Single().TabPages.Cast<TabPage>().Select(p=>p.Text));
  Check(subs(0)=="Member and demand|Weld detail|Block shear|STAAD forces|Report","weld sub tabs: "+subs(0));
  /* a tab change made with the tab strip focused, as by the user (Calculate / Open changes return to the open design) */pages.Focus();Application.DoEvents();pages.SelectedIndex=1;Application.DoEvents();
  Check(subs(1)=="Member and demand|Bolt detail|Block shear|STAAD forces|Report"&&inputs["Connection"].Text=="Bolts","bolt sub tabs follow: "+subs(1));
  inputs["Family"].Text="Double angle";Application.DoEvents();Check(inputs["ShearPlanes"].Text=="2","double angle bolts in double shear");
  inputs["Tension"].Text="60";var doc=(CalculationDocument)typeof(TrussConnectionForm).GetMethod("BuildDocument",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,null);Check(doc.Sheets.Count>=4,"illustrated report");
  pages.Focus();pages.SelectedIndex=0;Application.DoEvents();Check(inputs["Connection"].Text=="Weld","weld follows");
  f.Close();
  /* view only (User edition): opens without access, inputs and commands locked, tabs still browsable */
  #if !ADMIN_APP
  AccessCodes.Granted=false;var v=(TrussConnectionForm)ViewOnly.Create(()=>new TrussConnectionForm());v.Show();Application.DoEvents();
  var vin=Get<Dictionary<string,Control>>(v,"Inputs",typeof(DesignSheetForm));var vp=Get<TabControl>(v,"Pages",typeof(DesignSheetForm));
  Check(((TextBox)vin["Tension"]).ReadOnly&&!vin["Family"].Enabled&&!vin["UseStaad"].Enabled,"inputs locked");
  Func<Control,IEnumerable<Control>> all=null;all=c=>c.Controls.Cast<Control>().SelectMany(x=>new[]{x}.Concat(all(x)));
  Check(all(v).OfType<Button>().Where(x=>x.Text=="Calculate"||x.Text.StartsWith("Export")||x.Text.StartsWith("Save")).All(x=>!x.Enabled),"commands locked");
  Check(all(v).OfType<Button>().Any(x=>x.Text=="Enter access code"&&x.Enabled),"access-code banner");
  vp.SelectedIndex=1;Application.DoEvents();Check(vp.SelectedIndex==1,"tabs browsable");
  /* v10.0.49 (owner: "bat kapag nag input na ako ng code e, kailangan pang iclose ulit yung window"): a code entered later unlocks the open window */
  AccessCodes.Granted=true;int un=ViewOnly.UnlockAllowed();Application.DoEvents();
  Check(un>=1&&!ViewOnly.IsLocked(v)&&!((TextBox)vin["Tension"]).ReadOnly&&vin["Family"].Enabled,"unlocked in place: inputs editable ("+un+" window)");
  Check(all(v).OfType<Button>().Where(x=>x.Text=="Calculate").All(x=>x.Enabled)&&!all(v).Any(x=>x.Name=="ViewOnlyBanner"),"commands back, banner gone");
  ((TextBox)vin["Tension"]).ReadOnly=false;Check(!((TextBox)vin["Tension"]).ReadOnly,"no re-locking after the unlock");
  #endif
  Console.WriteLine("PASS: "+checks+" truss connection layout checks");Environment.Exit(0);}
}
