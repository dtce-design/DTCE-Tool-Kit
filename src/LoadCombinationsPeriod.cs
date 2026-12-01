using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the "Period and drift" tab (owner, 30 November 2026: "kapag nagload ako ng analysis icheck din yung period calculated ng staad icompare sa
   computation natin, icheck din yung allowable drift factor natin para maisama sa print story drift pati yung wind"): the .ANL period lines
   against the Method A period of the Earthquake sheet (208.5.2.2), and the allowable drift factors written after PRINT STORY DRIFT */
partial class LoadCombinationsForm {
 readonly DataGridView periodGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
 readonly Label periodStatus=new Label{Dock=DockStyle.Top,Height=150,Padding=new Padding(8),ForeColor=PowTheme.Ink,Font=ModernUi.Strong};
 static readonly CultureInfo PCi=CultureInfo.InvariantCulture;
 void AddPeriodPage(){var sec=Section("Period and drift","NSCP 2015 208.5.2.2 (period, Method B not above 1.30 Ta in Zone 4) and 208.6.4.2 (drift 0.025h / 0.020h): read from the STAAD output after the run.");var tab=sec.Parent.Parent as TabPage;
  var box=new TextBox{MaxLength=int.MaxValue,Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Font=new Font("Consolas",9f),AcceptsReturn=true};Inputs.Add("AnlPeriod",box);
  var cap=new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(4),ForeColor=PowTheme.Ink,Text="The period lines of the STAAD output (.ANL): \"TIME PERIOD FOR X ... = ... SEC\" of the UBC load, or the CALCULATED FREQUENCIES of a modal analysis. Open the .ANL (it also fills the ρ and Ax tabs) or paste the lines."};
  var paste=new Panel{Dock=DockStyle.Top,Height=170,Padding=new Padding(8)};paste.Controls.Add(box);var anl=new Button{Text="Open .ANL file…",AutoSize=true,Dock=DockStyle.Top};anl.Click+=(s9,e9)=>OpenAnl();paste.Controls.Add(anl);paste.Controls.Add(cap);
  foreach(var h in new[]{"Direction","Ta, Method A (s)","T STAAD (s)","T STAAD / Ta","Limit "+"(s)","T to use (s)","Check"})periodGrid.Columns.Add(h,h);GridAppearance.Apply(periodGrid);
  var body=new Panel{Dock=DockStyle.Fill};body.Controls.Add(periodGrid);body.Controls.Add(periodStatus);body.Controls.Add(paste);if(tab!=null){tab.Controls.Clear();tab.Controls.Add(body);}
  box.TextChanged+=(s,e)=>{if(!Restoring)ComputePeriod();};Shown+=(s,e)=>ComputePeriod();}
 /* the period the drift limit is chosen with: STAAD's (Method B) when read, else Method A */
 double DriftPeriod(out string source){source="";var eq=EarthquakeLink.Load();var lines=StaadPeriod.Read(Value("AnlPeriod"));
  var seismic=lines.Where(l=>l.Kind!="modal").ToList();var modal=lines.Where(l=>l.Kind=="modal").ToList();
  if(seismic.Count>0){source="STAAD period (largest direction)";return seismic.Max(l=>l.T);}
  if(modal.Count>0){source="STAAD first mode";return modal[0].T;}
  if(eq!=null&&eq.T>0){source="Method A (Earthquake sheet)";return eq.T;}return 0;}
 /* PRINT STORY DRIFT factors: EQ cases 0.025 / (0.7 R) or 0.020 / (0.7 R); wind drift combinations h/400 or h/500 */
 internal double SeismicDriftFactor(out string note){note="";var eq=EarthquakeLink.Load();string src;double t=DriftPeriod(out src);double r=eq!=null?eq.R:0;
  if(r<=0||t<=0){note="R or the period is not known yet (calculate the Earthquake sheet): PRINT STORY DRIFT without a factor.";return double.NaN;}
  double lim=StaadPeriod.SeismicLimit(t),f=StaadPeriod.SeismicFactor(t,r);
  note="T = "+t.ToString("0.###",PCi)+" s ("+src+") "+(t<0.7?"< 0.7 s: dM ≤ 0.025 h":"≥ 0.7 s: dM ≤ 0.020 h")+"; dM = 0.7 R dS with R = "+r.ToString("0.##",PCi)+", so dS / h ≤ "+lim.ToString("0.000",PCi)+" / (0.7 × "+r.ToString("0.##",PCi)+") = "+StaadPeriod.F(f);return f;}
 internal double WindDriftFactor(){return Value("WindDriftLimit").Contains("500")?0.0020:0.0025;}
 internal void ComputePeriod(){periodGrid.Rows.Clear();var eq=EarthquakeLink.Load();var lines=StaadPeriod.Read(Value("AnlPeriod"));string msg="";
  if(eq==null||eq.T<=0)msg="Method A period not known: calculate the Earthquake sheet (Static lateral force) first.";
  else{var rows=StaadPeriod.Check(lines,eq.T,eq.Zone);foreach(var r in rows)periodGrid.Rows.Add(r.Dir,r.Ta.ToString("0.###",PCi),r.TStaad.ToString("0.###",PCi),r.Ratio.ToString("0.###",PCi),r.Limit.ToString("0.###",PCi)+" ("+StaadPeriod.CapFactor(eq.Zone).ToString("0.00",PCi)+" Ta)",r.TUsed.ToString("0.###",PCi),r.OverLimit?"STAAD period over the limit: the base shear must use "+r.Limit.ToString("0.###",PCi)+" s":"OK");
   msg="Method A: Ta = Ct hn^(3/4) = "+eq.T.ToString("0.###",PCi)+" s"+(eq.Hn>0?" (hn = "+eq.Hn.ToString("0.##",PCi)+" m)":"")+", Zone "+eq.Zone+": Method B not above "+StaadPeriod.CapFactor(eq.Zone).ToString("0.00",PCi)+" Ta = "+(StaadPeriod.CapFactor(eq.Zone)*eq.T).ToString("0.###",PCi)+" s (208.5.2.2).";
   if(lines.Count==0)msg+="\nNo STAAD period read yet: open the .ANL after the run.";
   else if(rows.Any(r=>r.OverLimit))msg+="\nSTAAD's period is over the limit in "+string.Join(", ",rows.Where(r=>r.OverLimit).Select(r=>r.Dir))+": check that STAAD capped T (DEFINE UBC LOAD without PX / PZ uses Method A / B), or give PX / PZ = the limit.";}
  string note;double f=SeismicDriftFactor(out note);msg+="\nSeismic drift (208.6.4.2): "+note+(double.IsNaN(f)?"":"  →  PRINT STORY DRIFT "+StaadPeriod.F(f)+" for the EQ cases.");
  msg+="\nWind drift: NSCP 2015 gives no limit; "+(WindDriftFactor()==0.002?"h/500":"h/400")+" = "+StaadPeriod.F(WindDriftFactor())+" (Settings)  →  PRINT STORY DRIFT "+StaadPeriod.F(WindDriftFactor())+" for the wind drift combinations (5000).";
  periodStatus.ForeColor=PowTheme.Ink;periodStatus.Text=msg;}
 void PeriodReport(RichReport rep,int no){var eq=EarthquakeLink.Load();var lines=StaadPeriod.Read(Value("AnlPeriod"));
  rep.Heading(no+"  PERIOD AND STORY DRIFT LIMITS").Paragraph("NSCP 2015 208.5.2.2: Method A, Ta = Ct hn^(3/4); the period from the structural analysis (Method B) may be used but not more than 30 % above Ta in Zone 4 (40 % in Zone 2). NSCP 2015 208.6.4.2: dM = 0.7 R dS shall not exceed 0.025 h for T < 0.7 s and 0.020 h for T ≥ 0.7 s; STAAD prints the elastic drift dS, so its PRINT STORY DRIFT factor is the limit divided by 0.7 R. Wind: NSCP 2015 sets no drift limit; the serviceability limit h/400 (0.0025) or h/500 (0.0020) is used with D + 0.5L + 0.6W.");
  if(eq!=null&&eq.T>0){var rows=StaadPeriod.Check(lines,eq.T,eq.Zone);if(rows.Count>0)rep.Table(new[]{"Direction","Ta (s)","T STAAD (s)","T / Ta","Limit (s)","T to use (s)","Check"},rows.Select(r=>new[]{r.Dir,r.Ta.ToString("0.###",PCi),r.TStaad.ToString("0.###",PCi),r.Ratio.ToString("0.###",PCi),r.Limit.ToString("0.###",PCi),r.TUsed.ToString("0.###",PCi),r.OverLimit?"over the limit":"OK"}),new float[]{14,10,12,10,10,12,16});
   else rep.Calc("","Method A period (Eq. 208-12)","Ta = Ct hn^(3/4); no STAAD period read","Ta = "+eq.T.ToString("0.###",PCi)+" s");}
  string note;double f=SeismicDriftFactor(out note);
  if(double.IsNaN(f))rep.Paragraph("Seismic: "+note+".");
  else{string src;double t=DriftPeriod(out src);double r=eq.R,lim=StaadPeriod.SeismicLimit(t);
   rep.SubTitle("Story drift limits");
   rep.Calc("1","Period for the drift limit","T ("+src+")","T = "+t.ToString("0.###",PCi)+" s");
   rep.Calc("2","Inelastic drift limit (208.6.4.2)",t<0.7?"T < 0.7 s: dM ≤ 0.025 h":"T ≥ 0.7 s: dM ≤ 0.020 h","dM / h ≤ "+lim.ToString("0.000",PCi));
   rep.Calc("3","Seismic PRINT STORY DRIFT factor","dM = 0.7 R dS, so dS / h ≤ "+lim.ToString("0.000",PCi)+" / (0.7 × "+r.ToString("0.##",PCi)+")",StaadPeriod.F(f),true);}
  if(double.IsNaN(f))rep.SubTitle("Story drift limits");
  rep.Calc(double.IsNaN(f)?"1":"4","Wind PRINT STORY DRIFT factor","no NSCP 2015 limit; serviceability "+(WindDriftFactor()==0.002?"h/500":"h/400"),StaadPeriod.F(WindDriftFactor()),true);}
}
}
