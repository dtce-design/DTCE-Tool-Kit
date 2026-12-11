using System;using System.Linq;using BeamScheduleFormatter;
/* Structural Report, Foundations (SFA): mat foundation report from STAAD Foundation Advanced results. Made-up mat; the owner's SFA files are project data. */
static class MatReportTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 internal static SfaMat Sample(){
  var m=new SfaMat{Name="MAT-A",X0=0,X1=12,Z0=0,Z1=10,T=700,Toc=-1,SoilLevel=0,Water=-3,Fc=28,Fy=420,Qa=150,Ks=25000,Mu=0.45,Kp=3,SettleAllow=25};
  m.Columns.Add(new SfaColumn{Name="C1",X=3,Z=3});m.Columns.Add(new SfaColumn{Name="C2",X=9,Z=3,Bx=600,Bz=400});m.Columns.Add(new SfaColumn{Name="C3"});
  m.Bearing.Add(new SfaBearing{Case="Gravity",Lc="101",Node="12",Demand=90,Capacity=150});m.Bearing.Add(new SfaBearing{Case="Seismic",Lc="105",Node="7",Demand=120,Capacity=199.5});
  m.Sliding.Add(new SfaSliding{Lc="105",Resist=900,Horizontal=300});m.Settlement.Add(new SfaSettlement{Lc="101",Node="12",Demand=5});
  m.Flexure.Add(new SfaFlexure{Face="Top X",Lc="1001",X=4,Z=1,D=610,Mu=-300,AsReq=1400,AsProv=2010,Bars="#20@150",PhiMn=440});
  m.Flexure.Add(new SfaFlexure{Face="Bottom X",Lc="1001",X=6,Z=3,D=610,Mu=500,AsReq=2300,AsProv=2010,Bars="#20@150",PhiMn=440});
  m.Punching.Add(new SfaPunching{Column="C1",Perimeter="Interior",Lc="1002",D=600,Bo=4400,Nu=1200,Vu=0.45,PhiVc=1.3});
  m.Punching.Add(new SfaPunching{Column="C2",Perimeter="Edge",Lc="1003",D=600,Bo=3000,Nu=900,Vu=0.6,PhiVc=1.3});
  m.Transfer.Add(new SfaTransfer{Column="C1",Lc="1002",Nu=1200,PhiPn=7000});m.Crack.Add(new SfaCrack{Face="Bottom X",Lc="101",W=0.15,Fs=150,Fc=6});
  m.Combos.Add(new[]{"1001","1.2DL + 1.6LL"});m.Cases.Add("DL");m.Cases.Add("LL");
  return m;}
 static void Main(){var m=Sample();
  var ck=MatReport.Checks(m);Func<string,MatCheck> c=n=>ck.First(x=>x.Name.StartsWith(n));
  Check(Math.Abs(c("Bearing").Ratio-120/199.5)<1e-9&&c("Bearing").Lc=="105","bearing: least FOS 199.5/120 = 1.66 < 150/90 = 1.67, L/C "+c("Bearing").Lc);
  Check(Math.Abs(c("Sliding").Ratio-0.5)<1e-9,"sliding FOS 3 vs 1.5");Check(Math.Abs(c("Settlement").Ratio-0.2)<1e-9,"settlement 5/25");
  Check(c("Flexure - Bottom X").Result=="FAIL"&&c("Flexure - Top X").Result=="PASS","flexure: |Mu| over phiMn fails");
  Check(c("Punching").Name.Contains("C1")==false&&Math.Abs(c("Punching").Ratio-0.6/1.3)<1e-9,"governing punching is C2");
  Check(MatReport.Status(m)=="FAIL","overall status");
  Check(Math.Abs(c("Concrete service").Ratio-6/12.6)<1e-9,"fc limit 0.45 f'c");
  var v=MatReport.PunchingStress(28,600,4400,1,40);Check(Math.Abs(v[0]-0.75*0.33*Math.Sqrt(28))<1e-12&&v[2]>v[0],"ACI 22.6.5.2 stresses");
  var doc=MatReport.Build(m).Build();Check(doc.Sheets.Count>=3,"report pages ("+doc.Sheets.Count+")");
  var empty=MatReport.Build(new SfaMat()).Build();Check(empty.Sheets.Count>=1,"a mat with nothing read still builds");
  Console.WriteLine("MatReportTests: "+checks+" checks passed");}
}
