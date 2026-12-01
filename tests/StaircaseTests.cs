using System;using System.Linq;using BeamScheduleFormatter;
/* Staircase design sheet: every stair type designs; loads, moment, steel and checks against hand calculations */
class StaircaseTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static bool Near(double a,double b,double tol=0.01){return Math.Abs(a-b)<=tol*Math.Max(1,Math.Abs(b));}
 static void Main(){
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
  {var oc=Staircase.Design(new StairInput{Support="One end continuous"});var m=oc.Members[0];double p1,n1,v1;var dd=Staircase.Analyse(m,true,out p1,out n1,out v1);double W=m.Segs.Sum(q=>(1.2*q.Wd+1.6*q.Wl)*q.Length);double expect=-W/m.Length*m.Length*m.Length/10;
   Check(Math.Abs(dd[2][0]-expect*10/24)<1e-6&&Math.Abs(dd[2][dd[2].Length-1]-expect)<1e-6,"one end continuous on beams (integral): wL²/24 at the discontinuous end, wL²/10 hogging at the continuous end ("+dd[2][dd[2].Length-1]+" vs "+expect+")");
   Check(p1>=-expect*10/14-1e-6,"one end continuous, integral: Mu+ >= wL²/14 ("+p1+")");
   var ow=Staircase.Design(new StairInput{Support="One end continuous",Supports="Walls / simple supports"});double p2,n2,v2;var d2=Staircase.Analyse(ow.Members[0],true,out p2,out n2,out v2);double W2=ow.Members[0].Segs.Sum(q=>(1.2*q.Wd+1.6*q.Wl)*q.Length),L2=ow.Members[0].Length;
   Check(Math.Abs(d2[2][0])<1e-9&&p2>=W2/L2*L2*L2/11-1e-6&&Near(n2,W2/L2*L2*L2/10,1e-6),"one end continuous on a wall (unrestrained): 0 there, Mu+ >= wL²/11, wL²/10 at the continuous end");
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
   var rs=Staircase.Design(d0);double L0=rs.Members[0].Length*1000;Check(rs.Steel.Any(q=>q[0]==rs.Members[0].Name&&q[1].Contains("L/4 = "+Staircase.F(Math.Ceiling(L0/4/25)*25,"0")+" mm")),"top bars cut off at L/4 of the span");
   Check(rs.Steel.Any(q=>q[1].StartsWith("Main bottom")&&q[2].Contains("bars across 1200 mm")),"bar count across the flight width");
   var fw=new StairInput{Width=1200,Width2=1000,MidLanding=1300};var rf=Staircase.Design(fw);Check(fw.W(1)==1200&&fw.W(2)==1000&&fw.W(3)==1200&&fw.MinFlightWidth==1000,"flight widths, 0 = flight 1");
   Check(rf.Checks.Any(q=>q.Name.StartsWith("Stair width")&&q.Member=="Flight 2"&&!q.Ok),"flight 2 narrower than the 1100 minimum fails");
   var rl=Staircase.Design(new StairInput{Width=1200,Width2=1500,MidLanding=1300});Check(rl.Checks.Any(q=>q.Name.StartsWith("Half landing depth")&&!q.Ok),"half landing shallower than the widest flight fails");
   var ow=new StairInput{Type="Open-well (three flights, two landings)",Width=1200,Width2=1500,Width3=1000};var ro=Staircase.Design(ow);
   Check(Math.Abs(ro.Members[0].Length-(8*275+1500)/1000.0)<1e-9&&Math.Abs(ro.Members[1].Length-(600+8*275+500)/1000.0)<1e-9,"open-well landings follow the flight widths");
   var wl=Staircase.Design(new StairInput{Supports="Walls / simple supports"});Check(wl.Steel.Any(q=>q[1].StartsWith("Anchorage of the bottom")&&q[2].Contains("onto the support wall"))&&wl.Notes.Any(n=>n.StartsWith("Supports: walls")),"wall supports: anchorage onto the wall, note");
   Check(rs.Steel.Any(q=>q[1].StartsWith("Step bars")&&q[2].Contains("bent along the bottom bars, lapped 300 mm")),"chair bars lapped along the bottom bars");}
  Console.WriteLine("PASS: "+checks+" staircase design checks");}
}
