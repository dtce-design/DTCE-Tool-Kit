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
  foreach(var name in new[]{"D + Lr","D + 0.6Wp","D + 0.75(Lr + 0.6Wp)","D + 0.75(Lr + 0.6Ws)","0.6D + 0.6Wp"}){var k=r.Cases.Single(x=>x.Name==name);Check(!k.Alternate,name+" is a basic combination");Near(k.Fby,248/1.67,1e-9,name+": no 4/3 increase");}
  /* 203.4.2 alternate basic with wind: D + L + 0.6 omega W (omega 1.3; L = floor live, the roof live load Lr is not combined with wind there)
     and 2/3 D against uplift, 4/3 increase; D + Lr stays its own (basic) case */
  var alt=r.Cases.Single(x=>x.Name=="D + 0.6(1.3)Wp");Check(alt.Alternate,"alternate combination");Near(alt.Fbx,248/1.67*4/3,1e-9,"alternate: 4/3 increase");Near(alt.Normal,r.Dx+.78*4.29*input.Spacing,1e-12,"0.6 x 1.3 W without the roof live load");Near(alt.Tangential,r.Dy,1e-12,"no Lr in the alternate wind case");
  Check(!r.Cases.Any(x=>x.Alternate&&x.Name.Contains("L")&&!x.Name.StartsWith("2/3D")&&x.Name.Contains("Lr")),"no roof live load in the alternate wind combinations");Check(r.Cases.Count(x=>x.Name=="D + Lr")==1,"D + Lr kept once");
  var altUp=r.Cases.Single(x=>x.Name=="2/3D + 0.6(1.3)Ws");Near(altUp.Normal,2.0/3*r.Dx+.78*-4.51*input.Spacing,1e-12,"2/3 D against wind uplift");
  input.AlternateIncrease=false;Near(PurlinDesigner.Calculate(input).Cases.Single(x=>x.Name=="D + 0.6(1.3)Wp").Fbx,248/1.67,1e-9,"increase can be switched off");input.AlternateIncrease=true;
  /* uplift: R-factor method (AISI S100-12 Table D6.1.1-1, simple span: d <= 165 mm R = 0.70) - d/t 75, d/b 3.0, flat/t 23, lipped, d 150 mm */
  Check(r.RApplies&&Math.Abs(r.R-.7)<1e-12,"R-factor method applies, simple span depth 150 mm R = 0.70");
  var up=r.Cases.Single(x=>x.Name=="0.6D + 0.6Ws");Check(up.Uplift&&!up.Unchecked,"uplift case uses the R-factor strength");Near(up.Fbx,.7*248/1.67,1e-9,"Ma = R Se Fy / Omega");
  /* Table D6.1.1-1 simple span by depth and section */
  Near(PurlinDesigner.SimpleSpanR(150,false),.70,0,"d <= 165: C 0.70");Near(PurlinDesigner.SimpleSpanR(165,true),.70,0,"d <= 165: Z 0.70");Near(PurlinDesigner.SimpleSpanR(200,false),.65,0,"165 < d <= 216: C 0.65");Near(PurlinDesigner.SimpleSpanR(216,true),.65,0,"165 < d <= 216: Z 0.65");
  Near(PurlinDesigner.SimpleSpanR(250,false),.40,0,"216 < d <= 292: C 0.40");Near(PurlinDesigner.SimpleSpanR(250,true),.50,0,"216 < d <= 292: Z 0.50");
  /* applicability: span <= 10 m (33 ft); 60 <= d/t <= 170 */
  input.Span=10.5;Check(PurlinDesigner.Calculate(input).RLimits.Any(x=>x.Contains("10 m (33 ft)")),"span over 10 m: no R-factor method");input.Span=5;
  var dt65=new SteelProfile{Name="C d/t 65 fixture",Kind="Purlin",H=130,B=45,Lip=15,T=2,KgM=3.5};var r65=PurlinDesigner.Calculate(new PurlinDesignInput{Profile=dt65,Properties=PurlinProperties.Calculate(dt65),WindSuction=-1});Check(!r65.RLimits.Any(x=>x.Contains("depth / thickness")),"d/t 65 is within 60 to 170");
  var dt55=new SteelProfile{Name="C d/t 55 fixture",Kind="Purlin",H=110,B=35,Lip=12,T=2,KgM=3};Check(PurlinDesigner.Calculate(new PurlinDesignInput{Profile=dt55,Properties=PurlinProperties.Calculate(dt55),WindSuction=-1}).RLimits.Any(x=>x.Contains("outside 60 to 170")),"d/t 55 below 60");
  var p=input.Properties;var dl=r.Cases.Single(x=>x.Name=="D + Lr");Check(!dl.Uplift,"gravity on a simple span: top flange braced");
  Near(dl.Ratio,Math.Abs(dl.Mx)*1e6/(p.Sx*248/1.67)+Math.Abs(dl.My)*1e6/(p.Sy*248/1.67),1e-9,"interaction with Ma = S Fy / 1.67");
  Near(up.Ratio,Math.Abs(up.Mx)*1e6/(p.Sx*.7*248/1.67)+Math.Abs(up.My)*1e6/(p.Sy*248/1.67),1e-9,"uplift interaction with R");
  /* sag rods on a simple span: two / three continuous spans */
  Near(r.Cy,1.0/90,1e-12,"2 sag rods: wL²/90");input.SagRods=1;Near(PurlinDesigner.Calculate(input).Cy,1.0/32,1e-12,"1 sag rod: wL²/32");
  /* cantilever: the tip is free along the slope - w(L/2)²/2 = wL²/8 with one rod, w(L/3)²/2 = wL²/18 with two (not the workbook 0.028544 / 0.014288) */
  input.Support="Cantilever";var cr=PurlinDesigner.Calculate(input);Near(cr.Cy,.125,1e-12,"cantilever 1 sag rod: free tip wL²/8");
  input.SagRods=2;cr=PurlinDesigner.Calculate(input);Near(cr.Cy,1.0/18,1e-12,"cantilever 2 sag rods: free tip wL²/18");input.SagRods=0;Near(PurlinDesigner.Calculate(input).Cy,.5,1e-12,"cantilever without sag rods: wL²/2");
  /* cantilever: the R-factor method does not apply and gravity puts the free (bottom) flange in compression - not checked, never "satisfied" */
  Check(!cr.RApplies&&cr.RLimits.Any(x=>x.Contains("cantilever")),"no R-factor method for a cantilever");
  Check(cr.Cases.Single(x=>x.Name=="D + Lr").Unchecked&&!cr.FlexureComplete,"cantilever gravity: unbraced compression flange not checked");
  Check(PurlinDesigner.Disposition(cr).StartsWith("NOT VERIFIED")||PurlinDesigner.Disposition(cr).StartsWith("REVIEW"),"cantilever disposition is not a pass");Check(!cr.Passes,"cantilever: the on-screen verdict is not a pass");
  string ct=PurlinDesigner.Detailed(input,cr);Check(ct.Contains("NOT CHECKED (unbraced compression flange)")&&ct.Contains("NOT COVERED: Flexure with the unbraced (free) flange"),"cantilever report lists the unchecked flexure");
  input.Support="Simply supported";input.SagRods=2;
  /* outside the R-factor limits (d/t > 170): uplift flexure is not checked */
  var thin=new SteelProfile{Name="C thin fixture",Kind="Purlin",H=200,B=60,Lip=20,T=1.0,KgM=3};var ti=new PurlinDesignInput{Profile=thin,Properties=PurlinProperties.Calculate(thin),Span=5,WindSuction=-3};var tr=PurlinDesigner.Calculate(ti);
  Check(!tr.RApplies&&tr.RLimits.Any(x=>x.Contains("depth / thickness")),"d/t 200 outside the R-factor limits");Check(tr.Cases.Single(x=>x.Name=="0.6D + 0.6Ws").Unchecked&&!tr.FlexureComplete,"uplift not checked outside the limits");
  ti.ThroughFastened=false;Check(PurlinDesigner.Calculate(ti).RLimits.Any(x=>x.Contains("through-fastened")),"not through-fastened: no R-factor method");
  /* Z section: R by depth from the table */
  var z=SteelCatalog.Profiles.First(x=>x.Kind=="Purlin"&&x.Name.StartsWith("Z"));Near(PurlinDesigner.Calculate(new PurlinDesignInput{Profile=z,Properties=PurlinProperties.Calculate(z),WindSuction=-1}).R,PurlinDesigner.SimpleSpanR(z.H,true),1e-12,"simple span Z: R from Table D6.1.1-1");
  /* effective section (AISI S100 B2.1 / B2.3): the 150 x 50 x 2 fixture is fully effective; the 200 x 60 x 1 fixture is not */
  Near(r.FlangeK,r.Lip.K,1e-12,"flange k from B4");Near(r.FlangeLambda,1.052/Math.Sqrt(r.FlangeK)*23*Math.Sqrt(248/200000.0),1e-9,"flange lambda (k from B4, w = b - 2t)");Check(r.FlangeRho==1&&r.WebRho==1&&r.SeRatio<=1&&r.Se<=input.Properties.Sx+1e-9,"compact fixture: flange and web effective; Se <= S (lip ds = ds' RI)");
  Near(tr.FlangeLambda,1.052/Math.Sqrt(tr.FlangeK)*58*Math.Sqrt(248/200000.0),1e-9,"thin flange lambda");Check(tr.FlangeK<4,"thin flange: B4 k below 4 (lip short for w/t 58)");Near(tr.FlangeRho,(1-.22/tr.FlangeLambda)/tr.FlangeLambda,1e-12,"thin flange rho = (1 - 0.22/lambda)/lambda");
  double f1=248*99.0/100;Near(tr.WebF,f1,1e-9,"web f1 at the flat edge");Near(tr.WebLambda,1.052/Math.Sqrt(24)*198*Math.Sqrt(f1/200000),1e-9,"web lambda (k = 24, w = d - 2t)");double be=tr.WebRho*198;Near(tr.WebBe1,be/4,1e-9,"be1 = be / (3 + psi)");Near(tr.WebBe2,be/2,1e-9,"be2 = be / (1 + psi), ho/bo <= 4");Near(tr.WebIneffective,99-be/4-be/2,1e-9,"web ineffective length");
  Check(tr.SeRatio<1&&tr.SeRatio>.5&&Math.Abs(tr.Se-ti.Properties.Sx*tr.SeRatio)<1e-6,"thin fixture: Se < S ("+tr.SeRatio+")");
  var tg=tr.Cases.Single(x=>x.Name=="D + Lr");Near(tg.Fbx,248/1.67*tr.SeRatio,1e-9,"Ma = Se Fy / Omega_b on the strong axis");Near(tg.Ratio,Math.Abs(tg.Mx)*1e6/(ti.Properties.Sx*tr.SeRatio*248/1.67)+Math.Abs(tg.My)*1e6/(ti.Properties.Sy*248/1.67),1e-9,"interaction with Se");
  string tt=PurlinDesigner.Detailed(ti,tr);Check(tt.Contains("lambda = "+tr.FlangeLambda.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture))&&tt.Contains("Se = ")&&tt.Contains("Se / Sx = "),"report gives lambda, rho and Se");
  /* the report never calls the member satisfied and lists what is not checked */
  string text=PurlinDesigner.Report(input,r);
  Check(!text.ToUpperInvariant().Contains("SATISFIED"),"no 'satisfied' in the report");
  Check(text.Contains("Omega_b = 1.67")&&text.Contains("Effective section (AISI S100 B2.1 / B2.3")&&text.Contains("05B  EDGE STIFFENER")&&text.Contains("05D  WEB CRIPPLING")&&text.Contains("SHEAR AND BENDING WITH SHEAR"),"assumptions and unchecked limit states are stated");
  Check(text.Contains("R-factor method (AISI S100 D6.1.1)")&&text.Contains("Basic ASD combinations NSCP 2015 203.4.1: no allowable stress increase."),"R factor and the no-increase basis are written");
  Check(r.Cases.All(x=>x.Name!="D + 0.75(Lr + 0.6Wp)"||!x.Alternate),"workbook basic combinations carry no increase");
  Check(PurlinDesigner.Disposition(r).Contains("within their limits")||PurlinDesigner.Disposition(r).StartsWith("REVIEW"),"disposition wording");
  var doc=PurlinReport.Build(input,r);Check(doc!=null,"illustrated purlin report builds");Check(PurlinReport.Build(ti,tr)!=null,"report with an effective section builds");
  /* on-screen verdict follows the disposition; ThroughFastened is a saved input, older sheets open with it checked */
  AccessCodes.Granted=true;var fl=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
  using(var form=new PurlinDesignForm()){var ins=(Dictionary<string,System.Windows.Forms.Control>)typeof(DesignSheetForm).GetField("Inputs",fl).GetValue(form);Action eval=()=>typeof(PurlinDesignForm).GetMethod("Evaluate",fl).Invoke(form,null);
   var tf=(System.Windows.Forms.CheckBox)ins["ThroughFastened"];Check(tf.Checked,"through-fastened checked by default");
   Func<PurlinDesignResult> res=()=>PurlinDesigner.Calculate((PurlinDesignInput)typeof(PurlinDesignForm).GetMethod("Input",fl).Invoke(form,null));
   Action<string> agree=why=>{var q=res();string v=form.VerdictText;Check(q.Passes?v.Contains("Passes"):!v.Contains("Passes")&&(q.WithinWorkbookChecks?v.Contains("NOT VERIFIED"):v.Contains("REVIEW")),why+": verdict follows the disposition ("+v+")");};
   var okProfile=SteelCatalog.Profiles.Where(x=>x.Kind=="Purlin").First(x=>PurlinDesigner.Calculate(new PurlinDesignInput{Profile=x,Properties=PurlinProperties.Calculate(x),Span=3,WindSuction=-2}).RApplies);
   ((System.Windows.Forms.ComboBox)ins["Profile"]).SelectedItem=okProfile.Name;ins["Span"].Text="3";ins["WindSuction"].Text="-2";eval();agree("simple span through-fastened");Check(res().FlexureComplete,"through-fastened: every case computed");
   tf.Checked=false;eval();agree("not through-fastened");Check(!res().FlexureComplete&&!form.VerdictText.Contains("Passes"),"not through-fastened: uplift flexure not checked, never a pass ("+form.VerdictText+")");
   string saved=form.Snapshot();Check(saved.Contains("key=\"ThroughFastened\">False<"),"ThroughFastened saved");tf.Checked=true;form.Restore(saved);Check(!tf.Checked,"ThroughFastened restored");
   form.Restore(System.Text.RegularExpressions.Regex.Replace(saved,"<Input key=\"ThroughFastened\">[^<]*</Input>",""));Check(tf.Checked,"older sheet without the key opens through-fastened");
   {var sp=ins["SpliceType"];form.Restore(saved);Check(sp.Text==PurlinDesignInput.SpliceTypes[1],"new / saved sheets: splice plates in the span (owner: no lapping at the support by default)");form.Restore(System.Text.RegularExpressions.Regex.Replace(saved,"<Input key=\"SpliceType\">[^<]*</Input>",""));Check(sp.Text==PurlinDesignInput.SpliceTypes[0],"older sheet without SpliceType keeps the laps");}
   ((System.Windows.Forms.ComboBox)ins["Support"]).SelectedItem="Cantilever";eval();agree("cantilever");Check(!form.VerdictText.Contains("Passes"),"cantilever never shows a pass ("+form.VerdictText+")");}
  /* v16.1.20 (owner, 4 December 2026: "parang OA yung nacocompute"; "Fix the unsafe ones"; "Lr on horizontal projection"; "Lr from Table 205-3") */
  {var b=new PurlinDesignInput{Profile=c150,Properties=PurlinProperties.Calculate(c150),Angle=20,Span=5,Spacing=1,SagRods=1,WindPressure=1,WindSuction=1.5};var q=PurlinDesigner.Calculate(b);double th=20*Math.PI/180;
   Near(q.Lx,1*1*Math.Cos(th)*Math.Cos(th),1e-12,"Lr normal = Lr s cos^2");Near(q.Ly,Math.Cos(th)*Math.Sin(th),1e-12,"Lr along the slope = Lr s cos sin");
   Check(q.Ws<0&&q.Cases.Single(x=>x.Name=="0.6D + 0.6Ws").Normal<0&&q.SuctionSignFixed,"positive typed suction is uplift");b.WindSuction=-1.5;Near(PurlinDesigner.Calculate(b).Ws,q.Ws,1e-12,"same uplift either sign");
   b.WindPressure=-1;Check(PurlinDesigner.Calculate(b).Wp>0,"pressure toward the roof");b.WindPressure=1;
   /* governing case, not the envelope of Mx and My from different cases */Near(q.Basic,q.Cases.Where(x=>!x.Alternate).Max(x=>x.Ratio),1e-12,"basic = governing case ratio");
   /* Table 205-3: 20 deg = 0.364 > 4:12 -> row 2; At = 5 x 1 x cos 20 = 4.7 m2 <= 20 -> 0.75 kPa */b.LiveFromTable=true;b.Live=99;var t=PurlinDesigner.Calculate(b);Check(t.LrRow==2&&Math.Abs(t.Lr-.75)<1e-12&&Math.Abs(t.LrArea-5*Math.Cos(th))<1e-12,"Lr from Table 205-3 "+t.Lr);
   b.Angle=10;Check(PurlinDesigner.Calculate(b).Lr==1.0,"flat roof small area 1.0 kPa");b.Span=10;b.Spacing=5;Check(PurlinDesigner.Calculate(b).Lr==.75,"21-60 m2 0.75 kPa");b.Spacing=7;Check(PurlinDesigner.Calculate(b).Lr==.6,"over 60 m2 0.60 kPa");b.Angle=20;b.Span=5;b.Spacing=1;b.LiveFromTable=false;b.Live=1;
   /* wind deflection 0.42 C&C against the S or W limit */double w=.42*1.5;Near(q.WindDeflection,PurlinDesigner.Deflection(q.Cases.Count>0?b.Properties:null,w,0,5,200000,5.0/384,2.5,1.0/185,q.IeWind),1e-9,"wind deflection");Near(q.WindLimit,5000/180.0,1e-9,"wind limit L/180 (no ceiling)");
   b.WindSuction=40;var big=PurlinDesigner.Calculate(b);Check(big.WindDeflection>big.WindLimit&&!big.WithinWorkbookChecks,"wind deflection can fail");b.WindSuction=1.5;
   /* sag rods along the slope: less weak-axis deflection than the full span */var full=PurlinDesigner.Deflection(b.Properties,0,1,5,200000,5.0/384);Check(PurlinDesigner.Deflection(b.Properties,0,1,5,200000,5.0/384,2.5,1.0/185,1)<full/20,"one sag rod: two spans");
   /* effective Ie <= 1 and 1 for a stocky section at low stress */Check(q.IeTotal>0&&q.IeTotal<=1,"Ie / Ix in (0, 1]");Near(PurlinDesigner.EffectiveInertia(b,1e-6),1,1e-12,"fully effective at a tiny stress");
   var thin2=new SteelProfile{Name="C thin2",Kind="Purlin",H=200,B=75,Lip=20,T=1.2,KgM=3.5};var tb=new PurlinDesignInput{Profile=thin2,Properties=PurlinProperties.Calculate(thin2)};Check(PurlinDesigner.EffectiveInertia(tb,tb.Properties.Sx*tb.Fy/1e6)<1,"slender section at Fy: Ie < Ix");
   var txt=PurlinDesigner.Detailed(b,q);Check(txt.Contains("horizontal projection")&&txt.Contains("0.42")&&txt.Contains("GOVERNING LOAD CASES")&&txt.Contains("taken as uplift"),"report states the v16.1.20 basis");}
  Console.WriteLine("PASS: "+checks+" purlin checks");}
}
