using System;using System.Linq;using System.Collections.Generic;using BeamScheduleFormatter;
/* Purlin design (NSCP 2015 Chapter 5 cold-formed steel = AISI S100, ASD; load combinations NSCP 2015 203.4): allowable moments
   Ma = S Fy / 1.67, no allowable increase on the basic combinations, R-factor method for uplift with through-fastened sheeting,
   free-tip cantilever tangential coefficients, and no "satisfied" for limit states the sheet does not compute. */
class PurlinTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static void Near(double a,double b,double tol,string why){Check(Math.Abs(a-b)<=tol,why+" ("+a+" vs "+b+")");}
 [STAThread]static void Main(){
  var c150=new SteelProfile{Name="C test fixture",Kind="Purlin",H=150,B=50,Lip=20,T=2,KgM=42.9788/9.81};
  var input=new PurlinDesignInput{Profile=c150,Properties=PurlinProperties.Calculate(c150),Angle=12.94,SagRods=2,WindPressure=4.29,WindSuction=-4.51};
  var r=PurlinDesigner.Calculate(input);
  /* AISI S100 C3.1.1 ASD: Fb = Fy / 1.67 on both axes (not the AISC ASD-89 0.66 / 0.60 Fy) */
  Near(r.Fbx,248/1.67,1e-9,"strong-axis allowable stress Fy / 1.67");Near(r.Fby,248/1.67,1e-9,"weak-axis allowable stress Fy / 1.67");
  /* 203.4.1 basic combinations: no increase, even with AlternateIncrease */
  foreach(var name in new[]{"D + L","D + 0.6Wp","D + 0.75(L + 0.6Wp)","D + 0.75(L + 0.6Ws)","0.6D + 0.6Wp"}){var k=r.Cases.Single(x=>x.Name==name);Check(!k.Alternate,name+" is a basic combination");Near(k.Fby,248/1.67,1e-9,name+": no 4/3 increase");}
  /* 203.4.2 alternate basic with wind: D + L + 0.6 omega W (omega 1.3) and 2/3 D against uplift, 4/3 increase */
  var alt=r.Cases.Single(x=>x.Name=="D + L + 0.6(1.3)Wp");Check(alt.Alternate,"alternate combination");Near(alt.Fbx,248/1.67*4/3,1e-9,"alternate: 4/3 increase");Near(alt.Normal,r.Dx+r.Lx+.78*4.29*input.Spacing,1e-12,"0.6 x 1.3 W");
  var altUp=r.Cases.Single(x=>x.Name=="2/3D + 0.6(1.3)Ws");Near(altUp.Normal,2.0/3*r.Dx+.78*-4.51*input.Spacing,1e-12,"2/3 D against wind uplift");
  input.AlternateIncrease=false;Near(PurlinDesigner.Calculate(input).Cases.Single(x=>x.Name=="D + L + 0.6(1.3)Wp").Fbx,248/1.67,1e-9,"increase can be switched off");input.AlternateIncrease=true;
  /* uplift: R-factor method (simple span C: R = 0.40) - d/t 75, d/b 3.0, flat/t 23, lipped, d 150 mm */
  Check(r.RApplies&&Math.Abs(r.R-.4)<1e-12,"R-factor method applies, simple span C R = 0.40");
  var up=r.Cases.Single(x=>x.Name=="0.6D + 0.6Ws");Check(up.Uplift&&!up.Unchecked,"uplift case uses the R-factor strength");Near(up.Fbx,.4*248/1.67,1e-9,"Ma = R Se Fy / Omega");
  var p=input.Properties;var dl=r.Cases.Single(x=>x.Name=="D + L");Check(!dl.Uplift,"gravity on a simple span: top flange braced");
  Near(dl.Ratio,Math.Abs(dl.Mx)*1e6/(p.Sx*248/1.67)+Math.Abs(dl.My)*1e6/(p.Sy*248/1.67),1e-9,"interaction with Ma = S Fy / 1.67");
  Near(up.Ratio,Math.Abs(up.Mx)*1e6/(p.Sx*.4*248/1.67)+Math.Abs(up.My)*1e6/(p.Sy*248/1.67),1e-9,"uplift interaction with R");
  /* sag rods on a simple span: two / three continuous spans */
  Near(r.Cy,1.0/90,1e-12,"2 sag rods: wL²/90");input.SagRods=1;Near(PurlinDesigner.Calculate(input).Cy,1.0/32,1e-12,"1 sag rod: wL²/32");
  /* cantilever: the tip is free along the slope - w(L/2)²/2 = wL²/8 with one rod, w(L/3)²/2 = wL²/18 with two (not the workbook 0.028544 / 0.014288) */
  input.Support="Cantilever";var cr=PurlinDesigner.Calculate(input);Near(cr.Cy,.125,1e-12,"cantilever 1 sag rod: free tip wL²/8");
  input.SagRods=2;cr=PurlinDesigner.Calculate(input);Near(cr.Cy,1.0/18,1e-12,"cantilever 2 sag rods: free tip wL²/18");input.SagRods=0;Near(PurlinDesigner.Calculate(input).Cy,.5,1e-12,"cantilever without sag rods: wL²/2");
  /* cantilever: the R-factor method does not apply and gravity puts the free (bottom) flange in compression - not checked, never "satisfied" */
  Check(!cr.RApplies&&cr.RLimits.Any(x=>x.Contains("cantilever")),"no R-factor method for a cantilever");
  Check(cr.Cases.Single(x=>x.Name=="D + L").Unchecked&&!cr.FlexureComplete,"cantilever gravity: unbraced compression flange not checked");
  Check(PurlinDesigner.Disposition(cr).StartsWith("NOT VERIFIED")||PurlinDesigner.Disposition(cr).StartsWith("REVIEW"),"cantilever disposition is not a pass");
  string ct=PurlinDesigner.Detailed(input,cr);Check(ct.Contains("NOT CHECKED (unbraced compression flange)")&&ct.Contains("NOT CHECKED: Flexure with the unbraced (free) flange"),"cantilever report lists the unchecked flexure");
  input.Support="Simply supported";input.SagRods=2;
  /* outside the R-factor limits (d/t > 170): uplift flexure is not checked */
  var thin=new SteelProfile{Name="C thin fixture",Kind="Purlin",H=200,B=60,Lip=20,T=1.0,KgM=3};var ti=new PurlinDesignInput{Profile=thin,Properties=PurlinProperties.Calculate(thin),Span=5,WindSuction=-3};var tr=PurlinDesigner.Calculate(ti);
  Check(!tr.RApplies&&tr.RLimits.Any(x=>x.Contains("depth / thickness")),"d/t 200 outside the R-factor limits");Check(tr.Cases.Single(x=>x.Name=="0.6D + 0.6Ws").Unchecked&&!tr.FlexureComplete,"uplift not checked outside the limits");
  ti.ThroughFastened=false;Check(PurlinDesigner.Calculate(ti).RLimits.Any(x=>x.Contains("through-fastened")),"not through-fastened: no R-factor method");
  /* Z section: R = 0.50 */
  var z=SteelCatalog.Profiles.First(x=>x.Kind=="Purlin"&&x.Name.StartsWith("Z"));Near(PurlinDesigner.Calculate(new PurlinDesignInput{Profile=z,Properties=PurlinProperties.Calculate(z),WindSuction=-1}).R,.5,1e-12,"simple span Z: R = 0.50");
  /* the report never calls the member satisfied and lists what is not checked */
  string text=PurlinDesigner.Report(input,r);
  Check(!text.ToUpperInvariant().Contains("SATISFIED"),"no 'satisfied' in the report");
  Check(text.Contains("Omega_b = 1.67")&&text.Contains("Se is taken as the gross S")&&text.Contains("NOT CHECKED: Effective section")&&text.Contains("NOT CHECKED: Shear (C3.2)"),"assumptions and unchecked limit states are stated");
  Check(text.Contains("R-factor method (AISI S100 D6.1.1)")&&text.Contains("Basic ASD combinations NSCP 2015 203.4.1: no allowable stress increase."),"R factor and the no-increase basis are written");
  Check(r.Cases.All(x=>x.Name!="D + 0.75(L + 0.6Wp)"||!x.Alternate),"workbook basic combinations carry no increase");
  Check(PurlinDesigner.Disposition(r).Contains("NOT a complete member design")||PurlinDesigner.Disposition(r).StartsWith("REVIEW"),"disposition wording");
  var doc=PurlinReport.Build(input,r);Check(doc!=null,"illustrated purlin report builds");
  Console.WriteLine("PASS: "+checks+" purlin checks");}
}
