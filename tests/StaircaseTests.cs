using System;using System.Linq;using BeamScheduleFormatter;
/* Staircase design sheet: every stair type designs; loads, moment, steel and checks against hand calculations */
class StaircaseTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static bool Near(double a,double b,double tol=0.01){return Math.Abs(a-b)<=tol*Math.Max(1,Math.Abs(b));}
 [STAThread]static void Main(){
  foreach(var ty in StairInput.Types){var r=Staircase.Design(new StairInput{Type=ty});Check(r.Members.Count>0&&r.Checks.Count>=7&&r.Steel.Count>0,"designs "+ty);Check(r.Checks.All(c=>c.Ok),"default "+ty+" passes: "+string.Join("; ",r.Checks.Where(c=>!c.Ok).Select(c=>c.Name)));}
  /* straight flight, 9 risers 175 / 275, waist 175, no landings: hand check */
  var i=new StairInput{Type="Straight flight (waist slab)",N1=9};var s=Staircase.Design(i);double R=.175,T=.275,t=.175;double wd=23.6*(t*Math.Sqrt(R*R+T*T)/T+R/2)+1.1*(R+T)/T;
  Check(Near(s.Wd,wd,1e-6),"flight dead load "+s.Wd+" / "+wd);double cosT=T/Math.Sqrt(R*R+T*T),rail=0.5/cosT/1.2;/* railing 0.5 kN/m on the slope, spread over the 1.2 m flight (1.2D) */double L=8*0.275,w=1.2*(wd+rail)+1.6*4.8;
  Check(Near(s.Members[0].Segs[0].Wd,wd+rail,1e-9),"the railing is a dead load on the flight");double mp,mn,v;Staircase.Analyse(s.Members[0],true,out mp,out mn,out v);
  Check(Near(mp,w*L*L/8,0.002),"simply supported moment wL²/8: "+mp+" / "+w*L*L/8);Check(Near(v,w*L/2,0.002),"shear wL/2");Check(mn<1e-9,"no negative moment when simply supported");
  i.Support="Both ends continuous";Staircase.Analyse(Staircase.Design(i).Members[0],true,out mp,out mn,out v);Check(Near(mn,w*L*L/11,0.002)&&Near(mp,w*L*L/16,0.002),"both ends continuous (406.5.2): wL²/11 at the supports, wL²/16 at midspan (not wL²/24): "+mn+" / "+mp);
  /* flexure: As for Mu, phiMn of the provided bars exceeds Mu */double rho;double As=Staircase.AsRequired(10,1000,145,21,414,out rho);Check(As>180&&As<200,"As for 10 kN·m/m, d = 145: "+As);Check(Staircase.PhiMn(As,1000,145,21,414)>=10*0.999,"phiMn(As) = Mu");
  /* dog-legged: two flights, each with the half landing; headroom from the storey height */
  var d=Staircase.Design(new StairInput{Type="Dog-legged (two flights, half landing)"});Check(d.Members.Count==2&&Near(d.Members[0].Length,(8*275+1300)/1000.0,1e-9),"dog-leg flight with the half landing span");Check(d.Checks.Any(c=>c.Name.StartsWith("Headroom")&&c.Ok),"headroom under the next storey");
  var own=Staircase.Design(new StairInput{Type="Dog-legged (two flights, half landing)",Landing="Landing on its own beams / walls"});Check(own.Members.Count==3,"landing on its own supports is a third member");
  /* cantilever step: Mu = max(uniform, point at the tip) */var c0=new StairInput{Type="Cantilever steps (from a wall / spine beam)"};var cr=Staircase.Design(c0);double wD=cr.Wd*0.275,wL=cr.Wl*0.275,Lc=1.2;double Mu=Math.Max(1.2*wD*Lc*Lc/2+1.6*wL*Lc*Lc/2,1.2*wD*Lc*Lc/2+1.6*1.33*Lc)+1.2*0.5*Math.Sqrt(0.175*0.175+0.275*0.275)*Lc;/* + railing at the tip, 1.2D */Check(Near(cr.Checks.First(q=>q.Name.StartsWith("Flexure")).Demand,Mu,1e-6),"cantilever step moment");
  /* geometry: a 220 riser fails, 2R + T out of range fails */var g=Staircase.Design(new StairInput{Type="Straight flight (waist slab)",Riser=220,Tread=230});Check(g.Checks.Any(q=>q.Name=="Riser height"&&!q.Ok)&&g.Checks.Any(q=>q.Name.StartsWith("Tread")&&!q.Ok),"geometry limits");
  /* access: the new design sheet has its own program bit */Check(ProgramAccess.ForSheet("Staircase-Design")==ProgramAccess.StaircaseDesign&&(ProgramAccess.All&ProgramAccess.StaircaseDesign)!=0&&ProgramAccess.Names.Contains("Staircase Design"),"staircase access");
  /* support beams at their place on the landing (owner, 23 November 2026) */
  {var b0=new StairInput();var r0=Staircase.Design(b0);var b1=new StairInput{LandingBeamAt=900};var r1=Staircase.Design(b1);
   Check(Math.Abs(r1.Members[0].Length-(r0.Members[0].Length-0.4))<1e-9&&Math.Abs(r1.Members[0].OverEnd-0.4)<1e-9,"landing beam 900 mm from the flight: span to the beam, 400 mm overhang beyond it");
   double bp,bn,bv;Staircase.Analyse(r1.Members[0],true,out bp,out bn,out bv);Check(bn>0&&bn>=(1.2*r1.WdLanding+1.6*r1.WlLanding)*0.4*0.4/2-1e-9,"the overhang hogs the end over the beam");
   Check(new StairInput{LandingBeamAt=2000}.LandingSpan(1300)==1300&&new StairInput().OnBeams,"a beam beyond the landing end, or 0, is at the landing end; beams are the default support");}
  {var oc=Staircase.Design(new StairInput{Support="One end continuous"});var m=oc.Members[0];double p1,n1,v1;var dd=Staircase.Analyse(m,true,out p1,out n1,out v1);double W=m.Segs.Sum(q=>(1.2*q.Wd+1.6*q.Wl)*q.Length);double expect=-W/m.Length*m.Length*m.Length/9;
   Check(Math.Abs(dd[2][0]-expect*9/24)<1e-6&&Math.Abs(dd[2][dd[2].Length-1]-expect)<1e-6,"one end continuous on beams (integral): wL²/24 at the discontinuous end, wL²/9 hogging at the continuous end (two spans, 406.5.2) ("+dd[2][dd[2].Length-1]+" vs "+expect+")");
   Check(p1>=-expect*9/14-1e-6,"one end continuous, integral: Mu+ >= wL²/14 ("+p1+")");
   /* 406.5.4: Vu at the continuous end at least 1.15 wu ln / 2; the shear check carries it */
   var mo=Staircase.Moments(m,true);double wl2=W/m.Length*m.Length/2;Check(mo.VEnd>=1.15*wl2-1e-9&&mo.VStart>=wl2-1e-9,"one end continuous: Vu >= 1.15 wL/2 at the continuous end ("+mo.VEnd+" vs "+1.15*wl2+")");
   Check(oc.Checks.First(q=>q.Name=="One-way shear"&&q.Member==m.Name).Demand>=1.15*wl2-1e-9,"the one-way shear check uses 1.15 wL/2");
   Check(oc.Calc.Any(q=>q[1].StartsWith("Moment coefficients - conditions (406.5.1)")&&q[2].Contains("L ≤ 3D")&&q[2].Contains("two spans")),"the report states the 406.5.1 conditions");
   Check(oc.Diagrams[m].Length==4&&Math.Abs(oc.Diagrams[m][3].Max()-p1)<1e-9,"the diagram carries the design sagging envelope Mu+");
   var ow=Staircase.Design(new StairInput{Support="One end continuous",Supports="Walls / simple supports"});double p2,n2,v2;var d2=Staircase.Analyse(ow.Members[0],true,out p2,out n2,out v2);double W2=ow.Members[0].Segs.Sum(q=>(1.2*q.Wd+1.6*q.Wl)*q.Length),L2=ow.Members[0].Length;
   Check(Math.Abs(d2[2][0])<1e-9&&p2>=W2/L2*L2*L2/11-1e-6&&Near(n2,W2/L2*L2*L2/9,1e-6),"one end continuous on a wall (unrestrained): 0 there, Mu+ >= wL²/11, wL²/9 at the continuous end");
   Check(oc.Calc.Any(q=>q[1]=="Moment coefficients"&&q[2].Contains("wL²/14")),"the report names the coefficients used");}
  /* the landing part and the landing-beam support use the landing thickness (not the waist) */
  {var lt=Staircase.Design(new StairInput{Support="Both ends continuous",LandingT=120});var top=lt.Checks.First(q=>q.Name=="Flexure - support (top bars)"&&q.Member==lt.Members[0].Name);Check(top.Detail.Contains("h = 120 mm"),"top bars over the landing beam with d of the 120 mm landing: "+top.Detail);
   var thick=Staircase.Design(new StairInput{Support="Both ends continuous",LandingT=175});var top2=thick.Checks.First(q=>q.Name=="Flexure - support (top bars)"&&q.Member==thick.Members[0].Name);Check(top2.Detail.Contains("h = 175 mm")&&top2.Demand>=top.Demand-1e-9,"same thickness: waist and landing both 175 mm");}
  /* distribution steel per Table 424.4.3.2: fy 414 < 420 -> 0.0020 b h (Ø10: 78.5 x 1000 / 350 = 224 -> 200 mm) */
  {var ds=Staircase.Design(new StairInput{Type="Straight flight (waist slab)"});Check(ds.Steel.Any(q=>q[1].StartsWith("Distribution bars")&&q[2]=="Ø10 @ 200 mm"),"distribution bars 0.0020 b h for fy 414: "+string.Join(" | ",ds.Steel.Where(q=>q[1].StartsWith("Distribution")).Select(q=>q[2])));
   Check(Staircase.RhoMin(new StairInput{Fy=414})==0.0020&&Math.Abs(Staircase.RhoMin(new StairInput{Fy=550})-0.0014)<1e-12&&Math.Abs(Staircase.RhoMin(new StairInput{Fy=420})-0.0018)<1e-12,"ρmin by Table 424.4.3.2");}
  /* stringer: its own weight on the slope (/ cos θ) and the railing */
  {var si=new StairInput{Type="Stringer beams (waist spans between two stringers)"};var sr=Staircase.Design(si);var sm=sr.Members.First(q=>q.Name.StartsWith("Stringer"));double ct=Math.Cos(si.Theta);
   Check(Near(sm.Segs[0].Wd,sr.Wd*1.2/2+24*0.25*0.45/ct+0.5/ct,1e-9),"stringer dead load: half the flight + b h γ / cos θ + railing ("+sm.Segs[0].Wd+")");}
  /* anchorage, nosing and chair bars (owner, 23 November 2026) */
  {var d0=new StairInput();Check(Staircase.HookLength(d0)==275&&Staircase.DevLength(d0)==525,"Ø12, f'c 21, fy 414: ldh 0.24 fy/√f'c db = 260 -> 275 mm; ld fy/(2.1√f'c) db = 516 -> 525 mm");
   var rs=Staircase.Design(d0);Check(rs.Steel.Any(q=>q[1].StartsWith("Nosing bars"))&&rs.Steel.Any(q=>q[1].StartsWith("Step bars (chair bars)"))&&rs.Steel.Any(q=>q[1].StartsWith("Anchorage of the top bars")&&q[2].Contains("ldh = 275")),"nosing bars, step (chair) bars and anchorage are listed");}
  /* top bars L/4 by default, full length when chosen; flight widths; wall supports (owner, 24 November 2026) */
  {var d0=new StairInput();Check(!d0.TopFull&&new StairInput{TopBars="Full length"}.TopFull,"top bars: L/4 is the default, full length is a choice");
   var rs=Staircase.Design(d0);double L0=rs.Members[0].Segs.Sum(q=>q.Flight?q.Length/Math.Cos(d0.Theta):q.Length)*1000-rs.Members[0].Face0-rs.Members[0].Face1;Check(rs.Steel.Any(q=>q[0]==rs.Members[0].Name&&q[1].Contains("L/4 = "+Staircase.F(Math.Ceiling(L0/4/25)*25,"0")+" mm along the slab")),"top bars cut off at L/4 of the span (along the slab)");
   Check(rs.Steel.Any(q=>q[1].StartsWith("Main bottom")&&q[2].Contains("bars across 1200 mm")),"bar count across the flight width");
   var fw=new StairInput{Width=1200,Width2=1000,MidLanding=1300};var rf=Staircase.Design(fw);Check(fw.W(1)==1200&&fw.W(2)==1000&&fw.W(3)==1200&&fw.MinFlightWidth==1000,"flight widths, 0 = flight 1");
   Check(rf.Checks.Any(q=>q.Name.StartsWith("Stair width")&&q.Member=="Flight 2"&&!q.Ok),"flight 2 narrower than the 1100 minimum fails");
   var rl=Staircase.Design(new StairInput{Width=1200,Width2=1500,MidLanding=1300});Check(rl.Checks.Any(q=>q.Name.StartsWith("Half landing depth")&&!q.Ok),"half landing shallower than the widest flight fails");
   var ow=new StairInput{Type="Open-well (three flights, two landings)",Width=1200,Width2=1500,Width3=1000};var ro=Staircase.Design(ow);
   Check(Math.Abs(ro.Members[0].Length-(8*275+1500)/1000.0)<1e-9&&Math.Abs(ro.Members[1].Length-(600+8*275+500)/1000.0)<1e-9,"open-well landings follow the flight widths");
   var wl=Staircase.Design(new StairInput{Supports="Walls / simple supports"});Check(wl.Steel.Any(q=>q[1].StartsWith("Anchorage of the bottom")&&q[2].Contains("onto the support wall"))&&wl.Notes.Any(n=>n.StartsWith("Supports: walls")),"wall supports: anchorage onto the wall, note");
   Check(rs.Steel.Any(q=>q[1].StartsWith("Step bars")&&q[2].Contains("bent along the bottom bars, lapped 300 mm")),"chair bars lapped along the bottom bars");}
  /* simply supported with a landing overhang: the sagging is not lowered by the overhang's full factored load - only its 0.9D relief */
  {var ov=Staircase.Design(new StairInput{LandingBeamAt=900});var m=ov.Members[0];var mo=Staircase.Moments(m,true);double full=mo.M.Max();
   Check(mo.PosMax>full+1e-6,"overhang relief for the sagging from 0.9D only: Mu+ "+mo.PosMax+" > statics with 1.2D + 1.6L on the overhang "+full);
   double Ls=m.Length,W=0,Mo=0;foreach(var q in m.Segs){double wq=1.2*q.Wd+1.6*q.Wl;W+=wq*q.Length;Mo+=wq*q.Length*(m.X0(q)+q.Length/2);}double Rb=Mo/Ls,Ra=W-Rb,Mr=-0.9*m.OverWd*m.OverEnd*m.OverEnd/2,best=0;
   for(int k=0;k<=400;k++){double x=Ls*k/400,M=Ra*x+Mr*x/Ls;foreach(var q in m.Segs){double a=m.X0(q),b=a+q.Length;if(x<=a)continue;double len=Math.Min(x,b)-a;M-=(1.2*q.Wd+1.6*q.Wl)*len*(x-a-len/2);}best=Math.Max(best,M);}
   Check(Near(mo.PosMax,best,0.003),"sagging with the 0.9D overhang: "+mo.PosMax+" / "+best);}
  /* stringer on continuous supports: hogging gets its own top-bar check; simply supported keeps the hangers */
  {var st=Staircase.Design(new StairInput{Type="Stringer beams (waist spans between two stringers)",Support="Both ends continuous"});var tb=st.Checks.FirstOrDefault(q=>q.Name=="Stringer flexure - support (top bars)");var sm=st.Members.First(q=>q.Name.StartsWith("Stringer"));double sp,sn,sv;Staircase.Analyse(sm,true,out sp,out sn,out sv);
   Check(tb!=null&&tb.Ok&&Near(tb.Demand,sn,1e-9)&&sn>0&&st.Steel.Any(q=>q[0]==sm.Name&&q[1].StartsWith("Top bars over the supports")),"stringer top bars for Mu- = "+sn);
   var ss=Staircase.Design(new StairInput{Type="Stringer beams (waist spans between two stringers)"});Check(!ss.Checks.Any(q=>q.Name=="Stringer flexure - support (top bars)")&&ss.Steel.Any(q=>q[1]=="Top bars (hangers)"),"simply supported stringer: hangers only");}
  /* distribution bars at the thickness of each part */
  {var dl=Staircase.Design(new StairInput{LandingT=250});var m=dl.Members[0];Check(dl.Steel.Any(q=>q[0]==m.Name&&q[1].StartsWith("Distribution bars across the landing (h = 250 mm)")&&q[2]=="Ø10 @ 150 mm"),"landing 250 mm: 0.0020 x 1000 x 250 = 500 mm²/m -> Ø10 @ 150: "+string.Join(" | ",dl.Steel.Where(q=>q[1].StartsWith("Distribution")).Select(q=>q[1]+" "+q[2])));}
  /* the railing is a visible input: default 0.5, sheets saved without it open with 0.5, shown in the report */
  {System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException);AccessCodes.Granted=true;var bf=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
   using(var f=new StaircaseForm()){var inputs=(System.Collections.Generic.Dictionary<string,System.Windows.Forms.Control>)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(f);Check(inputs.ContainsKey("Rail")&&inputs["Rail"].Text=="0.5"&&f.Input().Rail==0.5,"railing input, default 0.5");
    inputs["Rail"].Text="1.2";Check(f.Input().Rail==1.2,"railing typed");string xml=f.Snapshot();Check(xml.Contains("key=\"Rail\""),"railing saved");
    string old=System.Text.RegularExpressions.Regex.Replace(xml,"<Input key=\"Rail\">[^<]*</Input>","");using(var g2=new StaircaseForm()){g2.Restore(old);Check(g2.Input().Rail==0.5,"an older sheet without the railing opens with 0.5");}
    using(var g3=new StaircaseForm()){g3.Restore(xml);Check(g3.Input().Rail==1.2,"railing restored");}
    string rep=(string)typeof(StaircaseForm).GetMethod("BuildReport",bf).Invoke(f,null);Check(rep.Contains("Railing load: 1.20 kN/m"),"railing in the report");
    var doc=(CalculationDocument)typeof(StaircaseForm).GetMethod("BuildDocument",bf).Invoke(f,null);Check(doc.Sheets.Count>0,"report document");}}
  /* supports of the ends, the sides and cantilever steps (owner, 2 December 2026: "proper support ng any kinds of staircase na concrete") */
  {var b0=new StairInput{Type="Straight flight (waist slab)",N1=9};double m0,n0,v0;Staircase.Analyse(Staircase.Design(b0).Members[0],true,out m0,out n0,out v0);
   var e1=new StairInput{Type="Straight flight (waist slab)",N1=9,BottomEnd="Wall",TopEnd="Floor slab (continuous over the support)"};var r1=Staircase.Design(e1);var f1=r1.Members[0];var c1=Staircase.Moments(f1,true);
   Check(f1.Support=="One end continuous"&&!f1.ContStart&&!f1.Integral&&c1.NegEnd>c1.NegStart&&Near(c1.NegEnd,c1.Wavg*f1.Length*f1.Length/9,0.002),"wall at the bottom, floor slab at the top: wL²/9 at the top end");
   var e2=new StairInput{Type="Straight flight (waist slab)",N1=9,BottomEnd="Floor slab (continuous over the support)",TopEnd="Beam"};var f2=Staircase.Design(e2).Members[0];var c2=Staircase.Moments(f2,true);
   Check(f2.ContStart&&f2.Integral&&c2.NegStart>c2.NegEnd&&Near(c2.NegEnd,c2.Wavg*f2.Length*f2.Length/24,0.002)&&c2.VStart>c2.VEnd,"floor slab at the bottom, beam at the top: wL²/9 at the bottom, wL²/24 at the beam, 1.15 wL/2 at the bottom");
   var e3=new StairInput{Type="Straight flight (waist slab)",N1=9,BottomEnd="Ground (grade beam / footing)",TopEnd="Wall"};var r3=Staircase.Design(e3);Check(r3.Members[0].Support=="Simply supported"&&r3.Ground!=null&&r3.Ground.Kind=='G'&&r3.Ground.B>=450&&r3.Ground.H>=200&&r3.Ground.Spacing%25==0&&r3.Notes.Any(q=>q.StartsWith("Bottom end on the ground")),"ground end: thickened slab designed");
   {var gr=r3.Ground;double qe=100-23.6*gr.H/1000;Check(gr.Rs/(gr.B/1000)<=qe+1e-6&&r3.Checks.Any(q=>q.Name=="Thickened slab - soil bearing"&&q.Ok),"thickened slab: Rs / B within qa - γc h ("+gr.B+")");}
   var e5=new StairInput{Type="Straight flight (waist slab)",N1=9,BottomEnd="Ground - wall on a wall footing",TopEnd="Beam",Qa=80,FootDepth=1000};var r5=Staircase.Design(e5);var g5=r5.Ground;
   Check(g5!=null&&g5.Kind=='F'&&g5.B>=600&&g5.H>=250&&Math.Abs(g5.WallH-(1000-g5.H))<1e-6&&r5.Checks.Where(q=>q.Member=="Wall footing").All(q=>q.Ok)&&r5.Checks.Count(q=>q.Member=="Wall footing")==6&&g5.WallT>=200&&g5.WallT%25==0&&Staircase.GroundBars.Contains(g5.Dia)&&g5.Spacing>=150&&r5.Checks.Any(q=>q.Name=="Stem wall - minimum thickness"&&q.Ok),"wall footing and stem wall designed and passing");
   Check(r5.Members[0].Support=="Simply supported"&&!r5.Members[0].Integral,"a wall on a footing is a wall end");
   Check(r3.Checks.Any(q=>q.Name=="Thickened slab - hook of the top bars"&&q.Ok)&&r3.Ground.H>=Staircase.HookLength(e3)+75,"thickened slab deep enough for the 90° hook of the top bars ("+r3.Ground.H+")");
   {var e6=new StairInput{Type="Straight flight (waist slab)",N1=5,BottomEnd="Ground - stair on fill (steps on compacted fill)",TopEnd="Floor slab (continuous over the support)",Waist=100};var r6=Staircase.Design(e6);
    Check(e6.End(false)=='L'&&r6.Members[0].OnFill&&r6.Ground!=null&&r6.Ground.Kind=='L'&&r6.Steel.Any(q=>q[1].StartsWith("Main bars along the flight (one layer"))&&!r6.Checks.Any(q=>q.Name.StartsWith("Flexure"))&&r6.Checks.Where(q=>q.Member==r6.Members[0].Name).All(q=>q.Ok),"stair on fill: slab on fill, no span design, downturned edge");
    var e7=new StairInput{Type="Straight flight (waist slab)",N1=5,BottomEnd="Beam",TopEnd="Ground - stair on fill (steps on compacted fill)"};Check(e7.End(true)!='L',"stair on fill is a bottom-end choice only");}
   /* L/4 of the top bars along the inclined slab (owner, 6 December 2026) */{var mm5=r5.Members[0];double li=mm5.Segs.Sum(q=>q.Flight?q.Length/Math.Cos(e5.Theta):q.Length)-(mm5.Face0+mm5.Face1)/1000,cut=Math.Ceiling(li*1000/4/25)*25;
    Check(r5.Steel.Any(q=>q[1].Contains("L/4 = "+Staircase.F(cut,"0")+" mm along the slab from each support face")&&q[1].Contains("clear span along the inclined slab"))&&mm5.Face0>200,"top bars L/4 measured along the inclined slab ("+cut+")");}
   {double ww=23.6*0.2*g5.WallH/1000,qe=80-23.6*g5.H/1000-18*g5.WallH/1000;Check(Math.Abs(g5.B-Math.Max(600,Math.Ceiling((g5.Rs+ww)/qe*1000/50)*50))<1e-6,"footing width B = (Rs + Ww) / qe ("+g5.B+")");}
   Check(r5.SupBeam!=null&&r5.SupBeam.Bot>=2&&r5.Checks.Any(q=>q.Name=="Support beam flexure"&&q.Ok)&&r5.SupBeam.Spacing%25==0,"the top support beam designed");
   {var sb=r5.SupBeam;Check(Math.Abs(sb.Mu-sb.Wu*sb.L*sb.L/8)<1e-9&&Math.Abs(sb.L-(1200+250)/1000.0)<1e-9,"support beam wu L² / 8 over the stair width + b");}
   var e4=new StairInput{Type="Dog-legged (two flights, half landing)",BottomEnd="Ground (grade beam / footing)",TopEnd="Floor slab (continuous over the support)"};var r4=Staircase.Design(e4);Check(r4.Members[0].Support=="Simply supported"&&r4.Members[1].Support=="One end continuous"&&!r4.Members[1].ContStart,"dog-legged: the bottom end on flight 1, the top end on flight 2");
   /* spanning across on side beams: the beam carries half the flight */var t1=Staircase.Design(new StairInput{Type=StairInput.Types[3],SideSupports="Wall on one side, beam on the other"});Check(t1.Members.Any(q=>q.Name=="Side beam")&&t1.Checks.Any(q=>q.Name=="Side beam flexure"),"steps across on a wall and a side beam: side beam designed");
   var t0=Staircase.Design(new StairInput{Type=StairInput.Types[3]});Check(!t0.Members.Any(q=>q.Name.Contains("beam")),"steps across on walls: no beam");
   /* cantilever from a side beam: equilibrium torsion; from a spine: half the width each side */
   var k1=Staircase.Design(new StairInput{Type=StairInput.Types[5],CantileverFrom="Side beam (takes the torsion)",SideBeamB=350,SideBeamH=600});Check(k1.Calc.Any(q=>q[1]=="Torsion from the steps")&&k1.Checks.Any(q=>q.Clause=="422.7.7.1")&&k1.Steel.Any(q=>q[1].StartsWith("Longitudinal torsion")),"side beam: torsion designed");
   var kin=new StairInput{Type=StairInput.Types[5],CantileverFrom="Side beam (takes the torsion)"};var kr=Staircase.Design(kin);double Lq=1.2,tuD=kr.Wd*Lq*Lq/2+Staircase.RailPlan(kin)*Lq,tuL=kr.Wl*Lq*Lq/2,going=(kin.N1-1)*kin.Tread/1000;
   Check(kr.Calc.Any(q=>q[1]=="Torsion from the steps"&&q[3]=="Tu = "+Staircase.F((1.2*tuD+1.6*tuL)*going/2,"0.00")+" kN·m"),"Tu = (1.2 tD + 1.6 tL) going / 2");
   var k2=Staircase.Design(new StairInput{Type=StairInput.Types[5],CantileverFrom="Central spine beam (steps on both sides)"});var k3=Staircase.Design(new StairInput{Type=StairInput.Types[5]});
   Check(k2.Members.Any(q=>q.Name=="Spine beam")&&k2.Checks.First(q=>q.Name.StartsWith("Flexure at the support")).Demand<k3.Checks.First(q=>q.Name.StartsWith("Flexure at the support")).Demand/2,"spine: steps cantilever half the width");
   Check(k3.Steel.Any(q=>q[0]=="Side wall")&&k3.Notes.Any(q=>q.Contains("RC side wall")),"side wall: the wall moment given");
   /* the drawings of every support draw */
   foreach(var inp in new[]{e1,e2,e3,e4,e5,new StairInput{Type=StairInput.Types[3],SideSupports="Beams on both sides"},kin,new StairInput{Type=StairInput.Types[5],CantileverFrom="Central spine beam (steps on both sides)"}})
    using(var bmp=new System.Drawing.Bitmap(900,600))using(var gq=System.Drawing.Graphics.FromImage(bmp)){gq.Clear(System.Drawing.Color.White);var res=Staircase.Design(inp);var sec=new StairSectionView{Input=inp,Result=res,Size=new System.Drawing.Size(900,600)};sec.RenderTo(gq,new System.Drawing.RectangleF(0,0,900,600));
     var dir=Environment.GetEnvironmentVariable("STAIR_PNG");if(dir!=null)bmp.Save(System.IO.Path.Combine(dir,"sec-"+(checks++)+".png"));gq.Clear(System.Drawing.Color.White);var m3=new Stair3DView{Input=inp,Result=res,Size=new System.Drawing.Size(900,600)};m3.RenderTo(gq,new System.Drawing.RectangleF(0,0,900,600));if(dir!=null)bmp.Save(System.IO.Path.Combine(dir,"m3-"+(checks++)+".png"));}
   checks++;}
  /* where the supports stand (owner, 3 December 2026: "yung correct location ng supports") */
  {var dl=new StairInput{Type="Dog-legged (two flights, half landing)",Supports="Walls / simple supports",BottomEnd="Wall",TopEnd="Beam"};var sp=StairPlanView.Supports(dl,Staircase.Design(dl));
   Check(sp.Count==3,"dog-legged: bottom, half landing and top supports ("+sp.Count+")");
   Check(sp.Any(q=>q.Kind=='W'&&q.X1<=0.5&&q.Y1<=1200.5),"bottom of flight 1 on a wall just before the first riser");
   Check(sp.Any(q=>q.Kind=='W'&&Math.Abs(q.X1-(2200+1300))<0.5&&Math.Abs(q.X0-(3500-150))<0.5&&q.Y1>=2500-0.5),"half landing on a wall under its far edge (inside the landing, flush with the edge)");
   Check(sp.Any(q=>q.Kind=='B'&&q.X1<=0.5&&q.Y0>=1300-0.5&&Math.Abs(q.Z-18*175)<0.5),"top of flight 2 on a beam at the upper floor");
   var ownL=new StairInput{Type="Dog-legged (two flights, half landing)",Landing="Landing on its own beams / walls"};var so=StairPlanView.Supports(ownL,Staircase.Design(ownL));
   Check(so.Count(q=>Math.Abs(q.Y0)<0.5&&q.Y1<300||Math.Abs(q.Y1-2500)<0.5&&q.Y0>2200)==2&&so.Any(q=>Math.Abs(q.X0-2200)<0.5&&q.X1-q.X0<300),"half landing on its own beams: one on each long edge, one under the flight ends");
   var lb=new StairInput{Type="Straight flight (waist slab)",N1=9,TopLanding=1200,LandingBeamAt=900};var sl=StairPlanView.Supports(lb,Staircase.Design(lb));
   Check(sl.Any(q=>Math.Abs((q.X0+q.X1)/2-(2200+900))<0.5),"landing support 900 mm from the flight");
   var ow=new StairInput{Type="Open-well (three flights, two landings)"};var sw=StairPlanView.Supports(ow,Staircase.Design(ow));var boxes=StairPlanView.Plan(ow);var l2=boxes.First(q=>q.Name=="LANDING 2");
   Check(sw.Any(q=>Math.Abs(q.X1-l2.X1)<0.5&&q.X0>l2.X0&&q.Y0>=l2.Y0-0.5),"open-well: landing 2 supported under its far edge, not over flight 3");}
  /* the section to AutoCAD / DXF (owner, 6 December 2026): recorded in millimetres - bars on DTCE-REBAR at their diameters, texts, the steps to scale */
  {var ci=new StairInput{Type="Straight flight (waist slab)",BottomEnd=StairInput.EndChoices[4]};var cdr=Staircase.Design(ci);var sv=new StairSectionView{Input=ci,Result=cdr,Size=new System.Drawing.Size(900,600)};var ents=sv.Cad();
   Check(ents.Any(q=>q.Layer=="DTCE-REBAR"&&q.Kind=='L'&&Math.Abs(q.Width-ci.MainDia)<1),"DXF: main bars as polylines at their diameter");
   Check(ents.Any(q=>q.Kind=='T'&&q.Text.Contains("Riser"))&&ents.Any(q=>q.Kind=='C'&&q.Layer=="DTCE-REBAR"),"DXF: texts and bar dots recorded");
   var conc=ents.Where(q=>q.Layer=="DTCE-CONCRETE").SelectMany(q=>q.Pts).ToList();double spanX=conc.Max(p=>p[0])-conc.Min(p=>p[0]),spanY=conc.Max(p=>p[1])-conc.Min(p=>p[1]);
   Check(spanY>ci.N1*ci.Riser-1&&spanX>(ci.N1-1)*ci.Tread,"DXF: drawn to scale in mm ("+Staircase.F(spanX,"0")+" x "+Staircase.F(spanY,"0")+")");
   var dxfText=CadExport.Dxf(ents);Check(dxfText.Contains("DTCE-REBAR")&&dxfText.TrimEnd().EndsWith("EOF"),"DXF text written");
   var dp=Environment.GetEnvironmentVariable("STAIR_DXF");if(dp!=null)System.IO.File.WriteAllText(dp,dxfText);
   Check(new StairSectionView{Input=new StairInput{Type=StairInput.Types[5]},Result=cdr}.Cad().Count==0,"DXF: cross-section types not exported");}
  Console.WriteLine("PASS: "+checks+" staircase design checks");}
}
