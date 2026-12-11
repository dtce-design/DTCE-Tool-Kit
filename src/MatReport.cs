using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* Structural Report, Foundations (SFA) (owner, 10-11 December 2026: "ito ay sa SFA, ganiyan ang output niya gusto ko gawan mo din"): the mat foundation
   design from STAAD Foundation Advanced (ACI 318-14-M) set out as one illustrated report like the RCDC foundation report - design data, plan and section to
   scale, geotechnical checks (bearing, sliding, settlement), flexure per face, punching per column, load transfer, crack width and service stresses, summary
   and reinforcement schedule. Every demand / capacity is the value SFA reported; the calculation lines show the code formula with those values. The SFA
   files are project data and are never committed; tests use made-up mats. No approval / review text (owner rule). */
/* one service combination of the post analysis checks: SFA's resultant about the mat centre, the node of its peak base pressure and the peaks */
sealed class SfaService {public string Lc="",Node="";public double Fy=double.NaN,Mx=double.NaN,Mz=double.NaN,X=double.NaN,Z=double.NaN,Q=double.NaN,Settle=double.NaN,LocArea=double.NaN,LocPct=double.NaN;}
/* the node displacements SFA printed: node coordinates and the vertical displacement DY (mm, negative = settlement) of each node per combination */
sealed class SfaField {public readonly List<string> Ids=new List<string>();public readonly List<double> X=new List<double>(),Z=new List<double>();readonly Dictionary<string,int> at=new Dictionary<string,int>();
 public readonly Dictionary<string,Dictionary<int,double>> Dy=new Dictionary<string,Dictionary<int,double>>();
 internal void Add(string node,string lc,double x,double z,double dy){int i;if(!at.TryGetValue(node,out i)){i=Ids.Count;at[node]=i;Ids.Add(node);X.Add(x);Z.Add(z);}Dictionary<int,double> d;if(!Dy.TryGetValue(lc,out d)){d=new Dictionary<int,double>();Dy[lc]=d;}d[i]=dy;}
 internal bool Has(string lc){Dictionary<int,double> d;return lc!=null&&Dy.TryGetValue(lc,out d)&&d.Count>=20;}}
sealed class SfaColumn {public string Name="";public double X=double.NaN,Z=double.NaN,Bx=500,Bz=500;}
sealed class SfaBearing {public string Case="",Lc="",Node="";public double Demand=double.NaN,Capacity=double.NaN;public double Fos{get{return Demand>0?Capacity/Demand:double.NaN;}}}
sealed class SfaSliding {public string Lc="";public double Resist=double.NaN,Horizontal=double.NaN,Required=1.5;public double Fos{get{return Horizontal>0?Resist/Horizontal:double.NaN;}}}
sealed class SfaSettlement {public string Lc="",Node="";public double Demand=double.NaN,Allow=double.NaN;}
sealed class SfaFlexure {public string Face="",Lc="",Bars="";public double X=double.NaN,Z=double.NaN,D=double.NaN,Mu=double.NaN,AsReq=double.NaN,AsProv=double.NaN,PhiMn=double.NaN,Strain=double.NaN;
 public double Ratio{get{return PhiMn>0?Math.Abs(Mu)/PhiMn:double.NaN;}}}
sealed class SfaPunching {public string Column="",Perimeter="Interior",Lc="";public double D=double.NaN,Bo=double.NaN,Nu=double.NaN,Vu=double.NaN,PhiVc=double.NaN;public double Ratio{get{return PhiVc>0?Vu/PhiVc:double.NaN;}}}
sealed class SfaTransfer {public string Column="",Lc="";public double Nu=double.NaN,PhiPn=double.NaN;public double Ratio{get{return PhiPn>0?Nu/PhiPn:double.NaN;}}}
sealed class SfaStability {public string Name="",Lc="",Unit="";public double Capacity=double.NaN,Demand=double.NaN,Fos=double.NaN,Required=1.5;}
sealed class SfaCrack {public string Face="",Lc="";public double W=double.NaN,Fs=double.NaN,Fc=double.NaN;}
sealed class SfaMat {
 public string Name="",Code="ACI 318-14-M",Source="";public int TotalPages,SkippedPages,PerLoadPages,FieldPages;public readonly SfaField Field=new SfaField();
 public readonly List<double[]> Bounds=new List<double[]>();public readonly List<SfaPage> Pages=new List<SfaPage>();
 readonly Dictionary<string,Dictionary<string,string>> open=new Dictionary<string,Dictionary<string,string>>();
 internal Dictionary<string,string> Open(string key){Dictionary<string,string> d;if(!open.TryGetValue(key,out d)){d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);open[key]=d;}return d;}
 internal IEnumerable<Dictionary<string,string>> OpenRecords{get{return open.Values;}}public double X0=double.NaN,X1=double.NaN,Z0=double.NaN,Z1=double.NaN,T=double.NaN,Toc=double.NaN,SoilLevel=double.NaN,Water=double.NaN;
 public double Fc=double.NaN,Fy=double.NaN,CoverTop=75,CoverBot=75,Qa=double.NaN,Ks=double.NaN,Mu=double.NaN,Kp=double.NaN,SettleAllow=double.NaN,CrackLimit=0.2,FsLimit=280,FcAllow=double.NaN,SbcGross=double.NaN,SbcMult=double.NaN,Area=double.NaN,SelfWeight=double.NaN,CgX=double.NaN,CgZ=double.NaN;
 public readonly List<SfaColumn> Columns=new List<SfaColumn>();public readonly List<SfaBearing> Bearing=new List<SfaBearing>();public readonly List<SfaSliding> Sliding=new List<SfaSliding>();
 public readonly List<SfaSettlement> Settlement=new List<SfaSettlement>();public readonly List<SfaFlexure> Flexure=new List<SfaFlexure>();public readonly List<SfaPunching> Punching=new List<SfaPunching>();
 public readonly List<SfaTransfer> Transfer=new List<SfaTransfer>();public readonly List<SfaCrack> Crack=new List<SfaCrack>();public readonly List<SfaStability> Stability=new List<SfaStability>();public readonly List<SfaService> Service=new List<SfaService>();public readonly List<string[]> Combos=new List<string[]>();public readonly List<string> Cases=new List<string>();
 public double Lx{get{return X1-X0;}}public double Lz{get{return Z1-Z0;}}public double FcLimit{get{return FcAllow>0?FcAllow:0.45*Fc;}}
 public string Bars(string face){var f=Flexure.FirstOrDefault(x=>string.Equals(x.Face,face,StringComparison.OrdinalIgnoreCase));return f==null||f.Bars==""?"-":f.Bars;}}
/* one line of the summary: the check, its governing combination, the demand / capacity text, the ratio (1.0 = limit) and the result */
sealed class MatCheck {public string Name="",Lc="",Text="";public double Ratio=double.NaN;public string Result{get{return double.IsNaN(Ratio)?"-":Ratio<=1+1e-9?"PASS":"FAIL";}}}
static class MatReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static readonly Color Ink=Color.FromArgb(34,40,49),Muted=Color.FromArgb(90,98,110),Steel=Color.FromArgb(150,40,40),Bad=Color.FromArgb(255,230,226),Concrete=Color.FromArgb(236,238,241),
  Blue=Color.FromArgb(40,110,160),Orange=Color.FromArgb(225,120,20),Soil=Color.FromArgb(205,195,175);
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(fmt,Ci);}
 static void T(Graphics g,string s,float x,float y,float w,float h=14,float size=7,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,h,size,bold,c);}
 /* every check in one list, the largest ratio first within its kind; ratios are demand / capacity (FOS checks as required / available) */
 internal static List<MatCheck> Checks(SfaMat m){var l=new List<MatCheck>();
  var b=m.Bearing.Where(x=>!double.IsNaN(x.Fos)).OrderBy(x=>x.Fos).FirstOrDefault();if(b!=null)l.Add(new MatCheck{Name="Bearing pressure",Lc=b.Lc,Text=F(b.Demand)+" / "+F(b.Capacity)+" kPa (FOS "+F(b.Fos,"0.00")+")",Ratio=b.Demand/b.Capacity});
  var s=m.Sliding.Where(x=>!double.IsNaN(x.Fos)).OrderBy(x=>x.Fos).FirstOrDefault();if(s!=null)l.Add(new MatCheck{Name="Sliding",Lc=s.Lc,Text="FOS "+F(s.Fos,"0.00")+" ≥ "+F(s.Required,"0.0#"),Ratio=s.Required/s.Fos});
  foreach(var st in m.Stability.Where(x=>!double.IsNaN(x.Fos)))l.Add(new MatCheck{Name=st.Name,Lc=st.Lc,Text=st.Unit=="%"?F(st.Demand)+" % / "+F(st.Capacity)+" % (FOS "+F(st.Fos,"0.00")+")":"FOS "+F(st.Fos,"0.00")+" ≥ "+F(st.Required,"0.0#"),Ratio=st.Fos>0?Math.Max(0,st.Required)/st.Fos:double.NaN});
  var t=m.Settlement.Where(x=>!double.IsNaN(x.Demand)).OrderByDescending(x=>x.Demand).FirstOrDefault();if(t!=null){double al=double.IsNaN(t.Allow)?m.SettleAllow:t.Allow;l.Add(new MatCheck{Name="Settlement",Lc=t.Lc,Text=F(t.Demand)+" / "+F(al)+" mm",Ratio=al>0?t.Demand/al:double.NaN});}
  foreach(var f in m.Flexure)l.Add(new MatCheck{Name="Flexure - "+f.Face,Lc=f.Lc,Text=F(Math.Abs(f.Mu))+" / "+F(f.PhiMn)+" kN·m/m",Ratio=f.Ratio});
  var p=m.Punching.Where(x=>!double.IsNaN(x.Ratio)).OrderByDescending(x=>x.Ratio).FirstOrDefault();if(p!=null)l.Add(new MatCheck{Name="Punching shear ("+p.Column+", "+p.Perimeter.ToLowerInvariant()+")",Lc=p.Lc,Text=F(p.Vu,"0.000")+" / "+F(p.PhiVc,"0.000")+" MPa",Ratio=p.Ratio});
  var q=m.Transfer.Where(x=>!double.IsNaN(x.Ratio)).OrderByDescending(x=>x.Ratio).FirstOrDefault();if(q!=null)l.Add(new MatCheck{Name="Load transfer ("+q.Column+")",Lc=q.Lc,Text=F(q.Nu)+" / "+F(q.PhiPn)+" kN",Ratio=q.Ratio});
  var w=m.Crack.Where(x=>!double.IsNaN(x.W)).OrderByDescending(x=>x.W).FirstOrDefault();if(w!=null)l.Add(new MatCheck{Name="Crack width ("+w.Face+")",Lc=w.Lc,Text=F(w.W,"0.000")+" / "+F(m.CrackLimit,"0.00")+" mm",Ratio=w.W/m.CrackLimit});
  var fs=m.Crack.Where(x=>!double.IsNaN(x.Fs)).OrderByDescending(x=>x.Fs).FirstOrDefault();if(fs!=null)l.Add(new MatCheck{Name="Steel service stress ("+fs.Face+")",Lc=fs.Lc,Text=F(fs.Fs)+" / "+F(m.FsLimit)+" MPa",Ratio=fs.Fs/m.FsLimit});
  var fc=m.Crack.Where(x=>!double.IsNaN(x.Fc)).OrderByDescending(x=>x.Fc).FirstOrDefault();if(fc!=null&&m.Fc>0)l.Add(new MatCheck{Name="Concrete service stress ("+fc.Face+")",Lc=fc.Lc,Text=F(fc.Fc)+" / "+F(m.FcLimit)+" MPa",Ratio=fc.Fc/m.FcLimit});
  return l;}
 internal static string Status(SfaMat m){return Checks(m).Any(c=>c.Result=="FAIL")?"FAIL":"PASS";}
 /* ACI 318-14 22.6.5.2: the least of the three two-way shear stresses, times phi */
 internal static double[] PunchingStress(double fc,double d,double bo,double beta,double alpha){double r=Math.Sqrt(fc),phi=0.75;
  return new[]{phi*0.33*r,phi*0.17*(1+2/beta)*r,phi*0.083*(2+alpha*d/bo)*r};}
 internal static RichReport Build(SfaMat m){var rep=new RichReport("MAT FOUNDATION DESIGN REPORT - "+m.Name){Compact=true,GroupRoom=300};int sec=0;var checks=Checks(m);
  rep.Table(new[]{"No.","Contents","Covers"},new[]{new[]{"1","Design data","geometry, materials, soil, columns"},new[]{"2","Loads","load cases and combinations"},new[]{"3","Geotechnical checks","bearing, sliding, settlement (service loads)"},
   new[]{"4","Flexure","each face, 1 m design strip"},new[]{"5","Punching shear","each column"},new[]{"6","Load transfer","column bearing on the mat"},new[]{"7","Serviceability","crack width, steel and concrete service stresses"},
   new[]{"8","Summary of checks","every check with its governing combination"},new[]{"9","Reinforcement schedule","top and bottom mats"}},new float[]{6,30,64});
  /* 1 design data */
  rep.SideTab("DATA");rep.Heading(++sec+"  DESIGN DATA").Paragraph("Mat foundation "+m.Name+" designed in STAAD Foundation Advanced to "+m.Code+(m.Source!=""?" ("+m.Source+")":"")+". The values below and every demand and capacity in this report are the values SFA reported; the drawings illustrate them to scale.");
  /* only the values SFA reported (owner's MF1 design pages give no T.O.C., soil level, water table, ks or Kp): an unknown value is left out, never shown as "-" */
  var data=new List<string[]>{new[]{"Plan","Lx × Lz = "+F(m.Lx)+" × "+F(m.Lz)+" m (X "+F(m.X0)+" to "+F(m.X1)+", Z "+F(m.Z0)+" to "+F(m.Z1)+")"},new[]{"Area",F(m.Lx*m.Lz,"0.#")+" m²"},new[]{"Thickness","t = "+F(m.T,"0")+" mm"}};
  Action<string,double,string> add=(label,v,text)=>{if(!double.IsNaN(v))data.Add(new[]{label,text});};
  add("Top of concrete",m.Toc,F(m.Toc)+" m");add("Soil level",m.SoilLevel,F(m.SoilLevel)+" m"+(double.IsNaN(m.Toc)?"":" (soil above the mat "+F(m.SoilLevel-m.Toc)+" m)"));
  add("Water table",m.Water,F(m.Water)+" m"+(double.IsNaN(m.Toc)?"":m.Water<m.Toc-m.T/1000?" (mat not submerged)":" (mat submerged)"));
  add("Concrete",m.Fc,F(m.Fc)+" MPa");add("Reinforcement",m.Fy,F(m.Fy)+" MPa");add("Cover top / bottom",m.CoverTop,F(m.CoverTop,"0")+" / "+F(m.CoverBot,"0")+" mm");
  add("Allowable bearing (SLS)",m.Qa,F(m.Qa)+" kPa");add("Subgrade modulus",m.Ks,F(m.Ks,"#,0")+" kN/m²/m");add("Friction coefficient μ",m.Mu,F(m.Mu));add("Passive pressure Kp",m.Kp,F(m.Kp));add("Allowable settlement",m.SettleAllow,F(m.SettleAllow)+" mm");
  if(m.Columns.Count>0)data.Add(new[]{"Columns",string.Join(", ",m.Columns.Select(c=>c.Name+" ("+F(c.Bx,"0")+"×"+F(c.Bz,"0")+")"))});
  ColumnReport.Pairs(rep,data);
  rep.Figure(300,(g,r)=>DrawPlan(g,r,m),"Plan of the mat to scale with the columns, the punching perimeters at d/2 and the stations of the governing flexure (orange); bars of each mat in the legend");
  rep.Figure(150,(g,r)=>DrawSection(g,r,m),"Section along X to scale: "+(double.IsNaN(m.SoilLevel)?"":"soil above the mat, ")+(double.IsNaN(m.Water)?"":"water table, ")+"top and bottom mats");
  /* 2 loads */
  rep.SideTab("LOADS");rep.Heading(++sec+"  LOADS");if(m.Cases.Count>0)rep.Paragraph("Primary load cases: "+string.Join(", ",m.Cases)+".");
  rep.Paragraph("Strength design uses the factored combinations; bearing, sliding, settlement and the service stresses use the service combinations, as SFA reports them."+(m.Combos.Count>0?" The combinations are listed in Appendix A.":""));
  /* 3 geotechnical */
  rep.SideTab("SOIL");rep.Heading(++sec+"  GEOTECHNICAL CHECKS (SERVICE LOADS)");
  if(m.Bearing.Count>0){rep.SubTitle(sec+".1  Bearing pressure").Table(new[]{"Case","L/C","Node","Demand (kPa)","Capacity (kPa)","FOS","Status"},m.Bearing.Select(x=>new[]{x.Case,x.Lc,x.Node,F(x.Demand),F(x.Capacity),F(x.Fos,"0.00"),x.Fos>=1?"PASS":"FAIL"}),new float[]{30,8,10,13,13,10,10},x=>x[6]=="FAIL"?Bad:(Color?)null);
   var g=m.Bearing.OrderBy(x=>x.Fos).First();if(m.SbcMult>0)rep.Calc("","Allowable bearing (SFA)","q_allow = multiplier × SBC (net) + soil weight × dead load factor; SBC (gross) = "+F(m.SbcGross)+" kPa, multiplier = "+F(m.SbcMult),F(g.Capacity)+" kPa");rep.Calc("","Bearing, governing (L/C "+g.Lc+")","FOS = q_allow / q = "+F(g.Capacity)+" / "+F(g.Demand),F(g.Fos,"0.00")+" ≥ 1.0",true);
   rep.Figure(120,(gr,r)=>Bars(gr,r,"BEARING PRESSURE (kPa)",m.Bearing.Select(x=>Tuple.Create(x.Case+" ("+x.Lc+")",x.Demand,x.Capacity)).ToList()),null);}
  if(m.Sliding.Count>0){rep.SubTitle(sec+".2  Sliding").Table(new[]{"L/C","Resisting μN + passive (kN)","Horizontal (kN)","FOS","Required","Status"},m.Sliding.Select(x=>new[]{x.Lc,F(x.Resist),F(x.Horizontal),F(x.Fos,"0.00"),F(x.Required,"0.0#"),x.Fos>=x.Required?"PASS":"FAIL"}),new float[]{12,24,18,12,12,12},x=>x[5]=="FAIL"?Bad:(Color?)null);
   var s=m.Sliding.Where(x=>!double.IsNaN(x.Fos)).OrderBy(x=>x.Fos).FirstOrDefault();if(s!=null)rep.Calc("","Sliding, governing (L/C "+s.Lc+")","FOS = HR / H = "+F(s.Resist)+" / "+F(s.Horizontal),F(s.Fos,"0.00")+" ≥ "+F(s.Required,"0.0#"),true);}
  if(m.Settlement.Count>0){rep.SubTitle(sec+".3  Settlement").Table(new[]{"L/C","Node","Settlement (mm)","Allowable (mm)","FOS","Status"},m.Settlement.Select(x=>{double al=double.IsNaN(x.Allow)?m.SettleAllow:x.Allow;return new[]{x.Lc,x.Node,F(x.Demand),F(al),F(al/x.Demand,"0.00"),x.Demand<=al?"PASS":"FAIL"};}),new float[]{14,18,18,18,14,14},x=>x[5]=="FAIL"?Bad:(Color?)null);
   var t=m.Settlement.OrderByDescending(x=>x.Demand).First();double al2=double.IsNaN(t.Allow)?m.SettleAllow:t.Allow;rep.Calc("","Settlement, governing (L/C "+t.Lc+(t.Node!=""?", node "+t.Node:"")+")","δ = "+F(t.Demand)+" mm ≤ δ_allow = "+F(al2)+" mm","FOS "+F(al2/t.Demand,"0.00"),true);}
  if(m.Stability.Count>0){rep.SubTitle(sec+".4  Overturning and loss of contact").Table(new[]{"Check","L/C","Resisting / allowed","Overturning / actual","FOS","Required","Status"},
    m.Stability.Select(x=>new[]{x.Name,x.Lc,F(x.Capacity)+" "+x.Unit,F(x.Demand)+" "+x.Unit,x.Fos>=1000?"> 1000":F(x.Fos,"0.00"),F(x.Required,"0.0#"),x.Fos>=x.Required?"PASS":"FAIL"}),new float[]{20,8,18,18,10,10,10},x=>x[6]=="FAIL"?Bad:(Color?)null);
   foreach(var x in m.Stability)rep.Calc("",x.Name+" (L/C "+x.Lc+")",x.Unit=="%"?"FOS = allowed / actual = "+F(x.Capacity)+" / "+F(x.Demand):"FOS = |resisting / overturning| = "+F(Math.Abs(x.Capacity))+" / "+F(Math.Abs(x.Demand)),F(x.Fos,"0.00")+" ≥ "+F(x.Required,"0.0#"),true);}
  /* every service combination as SFA reports it (owner, 11 December 2026: "wala kang diagram ng deflection base pressure etc?") - SFA's finite-element
     peaks, not a rigid-mat estimate (a flexible mat: SFA reports loss of contact under combinations whose resultant stays inside the rigid kern) */
  var svc=m.Service.Where(x=>!double.IsNaN(x.Q)).ToList();
  if(svc.Count>0){rep.SubTitle(sec+".5  Base pressure and settlement of every service combination");
   rep.Paragraph("Peak base pressure and peak settlement of each of the "+svc.Count+" service combinations, with the node where SFA found the peak. Values are SFA's finite-element results; settlement = pressure / subgrade modulus at that node.");
   rep.Figure(150,(g,r)=>ServiceBars(g,r,m,svc),"Peak base pressure (bars, left scale) and peak settlement (dots, right scale) of every service combination, largest first; dashed lines = allowable");
   rep.Figure(260,(g,r)=>PeakNodes(g,r,m,svc),"Plan: nodes where the peak base pressure of the combinations occurs; circle size = largest peak at that node, label = peak (kPa) / settlement (mm), governing combination and how many combinations peak there");
   var loc=m.Service.Where(x=>x.LocPct>0).OrderByDescending(x=>x.LocPct).ToList();
   if(loc.Count>0)rep.Figure(Math.Max(80,loc.Count*12+36),(g,r)=>LossOfContact(g,r,m,loc),"Loss of contact of every combination that lifts part of the mat (SFA contact area lost); dashed line = permissible");
   /* contours from the node displacements: the governing bearing / settlement combination and the governing loss of contact */
   var lcs=new List<string>();foreach(var lc in new[]{m.Bearing.Select(b=>b.Lc).FirstOrDefault(),m.Settlement.Select(b=>b.Lc).FirstOrDefault(),m.Stability.Where(b=>b.Unit=="%").Select(b=>b.Lc).FirstOrDefault()})if(m.Field.Has(lc)&&!lcs.Contains(lc))lcs.Add(lc);
   if(lcs.Count>0){rep.Paragraph("Contours from the node displacements SFA printed ("+m.Field.Ids.Count.ToString("#,0",Ci)+" nodes, "+m.Field.Dy.Count+" combinations): settlement = -DY; base pressure q = ks × settlement with ks = "+F(MatContours.Ks(m),"#,0")+" kN/m³ where the node presses on the soil, zero where it lifts (no contact).");
    foreach(var lc in lcs){rep.Figure(250,(g,r)=>MatContours.Plan(g,r,m,lc,true),"Base pressure under "+lc+" from SFA's node displacements (q = ks × settlement); hatched = no contact");
     rep.Figure(250,(g,r)=>MatContours.Plan(g,r,m,lc,false),"Settlement under "+lc+" from SFA's node displacements");}
    rep.Figure(260,(g,r)=>MatContours.Surface(g,r,m,lcs[0]),"Deflected shape of the mat under "+lcs[0]+" (settlement exaggerated), with the columns");}
   else rep.Paragraph("Contours of settlement and base pressure need the node displacement pages of the SFA report (MF1_SLS : Node Displacements); the report read has none.");
   var top=svc.OrderByDescending(x=>x.Q).Take(10).ToList();
   rep.Table(new[]{"L/C","FY (kN)","MX (kN·m)","MZ (kN·m)","Peak node","X, Z (m)","q (kPa)","Settlement (mm)","Contact lost"},top.Select(x=>new[]{x.Lc,F(x.Fy),F(x.Mx),F(x.Mz),x.Node,F(x.X)+", "+F(x.Z),F(x.Q),F(x.Settle),double.IsNaN(x.LocPct)?"-":x.LocPct>0?F(x.LocPct,"0.0")+" %":"none"}),new float[]{8,11,11,11,11,12,10,12,14},null);
   rep.Paragraph("The ten combinations with the largest peak base pressure; FY, MX and MZ are SFA's resultant about the mat centre ("+F(m.CgX)+", "+F(m.CgZ)+").");}
  /* 4 flexure */
  rep.SideTab("FLEXURE");rep.Heading(++sec+"  FLEXURE (1 m DESIGN STRIP)");
  if(m.Flexure.Count>0){rep.Table(new[]{"Face","L/C","Station X, Z (m)","d (mm)","Mu (kN·m/m)","As req (mm²/m)","As prov (mm²/m)","Bars","φMn (kN·m/m)","Mu/φMn","Status"},
    m.Flexure.Select(x=>new[]{x.Face,x.Lc,F(x.X)+", "+F(x.Z),F(x.D),F(Math.Abs(x.Mu)),F(x.AsReq,"0"),F(x.AsProv,"0"),x.Bars,F(x.PhiMn),F(x.Ratio,"0.00"),x.Ratio<=1?"PASS":"FAIL"}),new float[]{9,12,11,7,9,9,9,10,9,7,8},x=>x[10]=="FAIL"?Bad:(Color?)null);
   rep.Figure(160,(g,r)=>DrawStrips(g,r,m),"1 m design strip of each face to scale with its bars, and Mu against φMn");
   double asMin=0.0018*1000*m.T;rep.Calc("","Minimum reinforcement (ACI 318-14 8.6.1)","As,min = 0.0018 b h = 0.0018 × 1000 × "+F(m.T,"0"),F(asMin,"0")+" mm²/m");
   foreach(var f in m.Flexure){if(double.IsNaN(f.AsProv)||double.IsNaN(f.D)||!(m.Fc>0)||!(m.Fy>0))continue;double a=f.AsProv*m.Fy/(0.85*m.Fc*1000),pm=0.9*f.AsProv*m.Fy*(f.D-a/2)/1e6;
    rep.Paragraph(f.Face+" (L/C "+f.Lc+"), "+f.Bars,false,true);
    rep.Calc("","Depth of the stress block","a = As fy / (0.85 f'c b) = "+F(f.AsProv,"0")+" × "+F(m.Fy,"0")+" / (0.85 × "+F(m.Fc,"0")+" × 1000)",F(a,"0.0")+" mm");
    rep.Calc("","Design strength","φMn = 0.9 As fy (d − a/2) = 0.9 × "+F(f.AsProv,"0")+" × "+F(m.Fy,"0")+" × ("+F(f.D,"0.0")+" − "+F(a/2,"0.0")+") / 10⁶",F(pm,"0.0")+" kN·m/m (SFA "+F(f.PhiMn,"0.0")+")");
    rep.Calc("","Check","Mu / φMn = "+F(Math.Abs(f.Mu))+" / "+F(f.PhiMn)+"; As prov "+F(f.AsProv,"0")+(f.AsProv>=asMin?" ≥ ":" < ")+"As,min "+F(asMin,"0"),F(f.Ratio,"0.00")+(f.Ratio<=1&&f.AsProv>=asMin?" OK":" NOT OK"),true);}}
  /* 5 punching */
  rep.SideTab("PUNCHING");rep.Heading(++sec+"  PUNCHING SHEAR (ACI 318-14 22.6)");
  if(m.Punching.Count>0){rep.Paragraph("Critical section at d/2 from the column face; φ = 0.75. The allowable stress φvc is the least of (a) 0.33 λ √f'c, (b) 0.17 (1 + 2/β) λ √f'c and (c) 0.083 (2 + αs d / bo) λ √f'c, αs = 40 interior, 30 edge, 20 corner.");
   rep.Table(new[]{"Column","Perimeter","L/C","d (mm)","bo (mm)","Nu (kN)","vu (MPa)","φvc (MPa)","Ratio","Status"},m.Punching.Select(x=>new[]{x.Column,x.Perimeter,x.Lc,F(x.D,"0.0"),F(x.Bo,"0.0"),F(x.Nu),F(x.Vu,"0.000"),F(x.PhiVc,"0.000"),F(x.Ratio,"0.000"),x.Ratio<=1?"PASS":"FAIL"}),new float[]{9,10,14,8,9,9,9,9,8,8},x=>x[9]=="FAIL"?Bad:(Color?)null);
   rep.Figure(150,(g,r)=>DrawPunching(g,r,m),"Each column with its critical perimeter at d/2 (orange; edge perimeters cut by the mat edge), and vu against φvc");
   var p=m.Punching.OrderByDescending(x=>x.Ratio).First();if(m.Fc>0&&p.D>0&&p.Bo>0){var c=m.Columns.FirstOrDefault(x=>x.Name==p.Column);double beta=c==null?1:Math.Max(c.Bx,c.Bz)/Math.Min(c.Bx,c.Bz),al=p.Perimeter.StartsWith("Edge",StringComparison.OrdinalIgnoreCase)?30:p.Perimeter.StartsWith("Corner",StringComparison.OrdinalIgnoreCase)?20:40;
    var v=PunchingStress(m.Fc,p.D,p.Bo,beta,al);rep.Paragraph("Governing: "+p.Column+", "+p.Perimeter.ToLowerInvariant()+" perimeter (L/C "+p.Lc+")",false,true);
    rep.Calc("","(a)","φ 0.33 √f'c = 0.75 × 0.33 × √"+F(m.Fc,"0"),F(v[0],"0.000")+" MPa");rep.Calc("","(b)","φ 0.17 (1 + 2/β) √f'c, β = "+F(beta,"0.##"),F(v[1],"0.000")+" MPa");
    rep.Calc("","(c)","φ 0.083 (2 + αs d / bo) √f'c = 0.75 × 0.083 × (2 + "+F(al,"0")+" × "+F(p.D,"0.0")+" / "+F(p.Bo,"0.0")+") × √"+F(m.Fc,"0"),F(v[2],"0.000")+" MPa");
    rep.Calc("","Check","vu / φvc = "+F(p.Vu,"0.000")+" / "+F(p.PhiVc,"0.000")+" (least of (a)-(c) "+F(v.Min(),"0.000")+")",F(p.Ratio,"0.000")+(p.Ratio<=1?" OK":" NOT OK"),true);}}
  /* 6 load transfer */
  rep.SideTab("TRANSFER");rep.Heading(++sec+"  LOAD TRANSFER (ACI 318-14 22.8.3.2)");
  if(m.Transfer.Count>0){rep.Table(new[]{"Column","L/C","Nu (kN)","φBn (kN)","Ratio","Status"},m.Transfer.Select(x=>new[]{x.Column,x.Lc,F(x.Nu),F(x.PhiPn),F(x.Ratio,"0.00"),x.Ratio<=1?"PASS":"FAIL"}),new float[]{14,16,18,18,14,14},x=>x[5]=="FAIL"?Bad:(Color?)null);
   var c0=m.Columns.FirstOrDefault();if(c0!=null&&m.Fc>0){double a1=c0.Bx*c0.Bz/1e6,bn=0.65*0.85*m.Fc*2*a1*1000;rep.Calc("","Bearing strength, √(A2/A1) limited to 2","φBn = φ 0.85 f'c √(A2/A1) A1 = 0.65 × 0.85 × "+F(m.Fc,"0")+" × 2 × "+F(a1,"0.###")+" × 10³",F(bn,"0.##")+" kN");}
   var q=m.Transfer.OrderByDescending(x=>x.Ratio).First();rep.Calc("","Check, governing "+q.Column+" (L/C "+q.Lc+")","Nu / φBn = "+F(q.Nu)+" / "+F(q.PhiPn),F(q.Ratio,"0.00")+(q.Ratio<=1?" OK":" NOT OK"),true);}
  /* 7 serviceability */
  rep.SideTab("SERVICE");rep.Heading(++sec+"  SERVICEABILITY (ACI 224.1R-07)");
  if(m.Crack.Count>0){rep.Paragraph("Limits: crack width "+F(m.CrackLimit,"0.00")+" mm, steel stress fs ≤ "+F(m.FsLimit,"0")+" MPa, concrete stress fc ≤ 0.45 f'c = "+F(m.FcLimit)+" MPa.");
   rep.Table(new[]{"Face","L/C","w (mm)","w / limit","fs (MPa)","fs / limit","fc (MPa)","fc / limit","Status"},m.Crack.Select(x=>{bool ok=!(x.W>m.CrackLimit)&&!(x.Fs>m.FsLimit)&&!(x.Fc>m.FcLimit);
     return new[]{x.Face,x.Lc,F(x.W,"0.000"),F(x.W/m.CrackLimit,"0.00"),F(x.Fs),F(x.Fs/m.FsLimit,"0.00"),F(x.Fc),F(x.Fc/m.FcLimit,"0.00"),ok?"PASS":"FAIL"};}),new float[]{12,10,10,10,11,10,11,10,10},x=>x[8]=="FAIL"?Bad:(Color?)null);}
  /* 8 summary */
  rep.SideTab("SUMMARY");rep.Heading(++sec+"  SUMMARY OF CHECKS");
  int n=0;rep.Table(new[]{"No.","Check","L/C","Demand / capacity","Ratio","Status"},checks.Select(c=>new[]{(++n).ToString(Ci),c.Name,c.Lc,c.Text,F(c.Ratio,"0.00"),c.Result}),new float[]{5,30,10,33,10,12},x=>x[5]=="FAIL"?Bad:(Color?)null);
  rep.Figure(Math.Max(90,checks.Count*13+30),(g,r)=>Utilisation(g,r,checks),"Ratio of every check (1.0 = limit; FOS checks as required / available)");
  /* 9 schedule */
  rep.SideTab("SCHEDULE");rep.Heading(++sec+"  REINFORCEMENT SCHEDULE - "+m.Name+" (t = "+F(m.T,"0")+" mm)");
  rep.Table(new[]{"Layer","Direction","Bars","As prov (mm²/m)"},m.Flexure.Select(x=>{var parts=x.Face.Split(' ');return new[]{parts[0],parts.Length>1?parts[1]:"",x.Bars,F(x.AsProv,"0")};}),new float[]{20,20,30,30});
  rep.Paragraph("Clear cover "+F(m.CoverTop,"0")+" mm top and "+F(m.CoverBot,"0")+" mm bottom.");
  if(m.Combos.Count>0){rep.SideTab("APPENDIX A");rep.Heading("APPENDIX A  LOAD COMBINATIONS").Table(new[]{"L/C","Load definition","Type"},m.Combos.Select(c=>new[]{c[0],c.Length>1?c[1]:"",c.Length>2?c[2]:""}),new float[]{8,78,14});}
  if(m.Pages.Count>0){rep.SideTab("APPENDIX B");rep.Heading("APPENDIX B  SFA RESULT AND DESIGN PAGES").Paragraph("The pages of the SFA report other than the detailed node results, as SFA printed them ("+m.Pages.Count+" pages"+(m.TotalPages>0?" of "+m.TotalPages.ToString("#,0",Ci):"")+")"+(m.PerLoadPages>0?"; the "+m.PerLoadPages+" pages listing every load combination are left out - their governing values are in sections 3 to 7":"")+".",true);
   foreach(var pg in m.Pages){rep.SubTitle("SFA page "+pg.Number.ToString("#,0",Ci)+(pg.Section!=""?" - "+pg.Section:""));Lines(rep,pg.Lines);}}
  return rep;}
 /* SFA page text: runs of rows with one cell count as tables (first row the header), "label = value" lines as pairs, other lines as text */
 static void Lines(RichReport rep,List<string[]> lines){int i=0;while(i<lines.Count){var c=lines[i];
   if(c.Length>=2&&!c.Any(x=>x.Contains("="))){int j=i;while(j<lines.Count&&lines[j].Length==c.Length&&!lines[j].Any(x=>x.Contains("=")))j++;
    if(j-i>=2){var w=Enumerable.Repeat(1f,c.Length).ToArray();rep.Table(c,lines.Skip(i+1).Take(j-i-1),w);i=j;continue;}}
   if(c.Any(x=>x.Contains("="))){var kv=new List<string[]>();while(i<lines.Count&&lines[i].Any(x=>x.Contains("="))){foreach(var x in lines[i]){int k=x.IndexOf('=');kv.Add(k>0?new[]{x.Substring(0,k).Trim(),x.Substring(k+1).Trim()}:new[]{x,""});}i++;}ColumnReport.Pairs(rep,kv);continue;}
   rep.Paragraph(string.Join("   ",c));i++;}}
 /* plan: to scale in a box, X to the right, Z up */
 static void DrawPlan(Graphics g,RectangleF r,SfaMat m){if(!(m.Lx>0&&m.Lz>0)){T(g,"Mat size not read",r.X,r.Y,r.Width);return;}var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  var pr=new RectangleF(r.X+70,r.Y+22,r.Width*0.62f-90,r.Height-60);float sc=(float)Math.Min(pr.Width/m.Lx,pr.Height/m.Lz);float w=(float)m.Lx*sc,h=(float)m.Lz*sc,ox=pr.X+(pr.Width-w)/2,oy=pr.Y+(pr.Height-h)/2;
  Func<double,double,PointF> P=(x,z)=>new PointF(ox+(float)((x-m.X0)*sc),oy+h-(float)((z-m.Z0)*sc));
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ox,oy,w,h);
  /* a light grid of the bars both ways (spacing to scale where it can be read, every bar drawn up to 80) */
  foreach(var dir in new[]{"X","Y"}){var f=m.Flexure.FirstOrDefault(x=>x.Face.StartsWith("Bottom",StringComparison.OrdinalIgnoreCase)&&x.Face.EndsWith(dir));double sp=Spacing(f==null?"":f.Bars);if(!(sp>0))continue;
   double len=dir=="X"?m.Lz:m.Lx;int nbar=(int)Math.Min(80,Math.Floor(len*1000/sp));using(var bp=new Pen(Color.FromArgb(110,Steel),0.35f))for(int i=1;i<nbar;i++){double t=i/(double)nbar;
    if(dir=="X"){float y=oy+(float)(t*h);g.DrawLine(bp,ox+2,y,ox+w-2,y);}else{float x=ox+(float)(t*w);g.DrawLine(bp,x,oy+2,x,oy+h-2);}}}
  using(var pen=new Pen(Ink,1f))g.DrawRectangle(pen,ox,oy,w,h);
  double dAvg=m.Punching.Where(x=>x.D>0).Select(x=>x.D).DefaultIfEmpty(m.T-m.CoverBot-25).Average();
  foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){var cp=P(c.X,c.Z);float cw=(float)(c.Bx/1000*sc),ch=(float)(c.Bz/1000*sc);
   float pw=(float)((c.Bx+dAvg)/1000*sc),ph=(float)((c.Bz+dAvg)/1000*sc);var pp=new RectangleF(cp.X-pw/2,cp.Y-ph/2,pw,ph);pp.Intersect(new RectangleF(ox,oy,w,h));
   using(var op=new Pen(Orange,0.8f){DashStyle=DashStyle.Dash})g.DrawRectangle(op,pp.X,pp.Y,pp.Width,pp.Height);
   using(var cb=new SolidBrush(Color.FromArgb(120,124,132)))g.FillRectangle(cb,cp.X-cw/2,cp.Y-ch/2,cw,ch);T(g,c.Name,cp.X+pw/2+2,cp.Y-ph/2-12,60,14,7,true,Ink);}
  /* governing flexure stations */
  /* labels below the station on a light plate, stacked when stations share a column, never over the column names */
  var placed=new List<RectangleF>();foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){var cp=P(c.X,c.Z);float pw=(float)((c.Bx+dAvg)/1000*sc),ph=(float)((c.Bz+dAvg)/1000*sc);placed.Add(new RectangleF(cp.X+pw/2+2,cp.Y-ph/2-12,40,12));placed.Add(new RectangleF(cp.X-pw/2,cp.Y-ph/2,pw,ph));}
  using(var ob=new SolidBrush(Orange))using(var plate=new SolidBrush(Color.FromArgb(225,255,255,255)))foreach(var f in m.Flexure.Where(x=>!double.IsNaN(x.X)&&!double.IsNaN(x.Z))){var p=P(f.X,f.Z);g.FillEllipse(ob,p.X-2.5f,p.Y-2.5f,5,5);
   float lw;using(var lf=ReportPaperScope.MakeFont(7f,FontStyle.Regular,GraphicsUnit.Point))lw=g.MeasureString(ReportPaperScope.Shown(f.Face),lf).Width+4;
   /* outside the punching perimeter, on the side of the station away from its column centre; a leader joins label and station */
   var col=m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z)).OrderBy(c=>Math.Abs(c.X-f.X)+Math.Abs(c.Z-f.Z)).FirstOrDefault();
   float dx=0,dy=1,half=0;if(col!=null){var cp=P(col.X,col.Z);dx=p.X-cp.X;dy=p.Y-cp.Y;half=(float)((Math.Max(col.Bx,col.Bz)+dAvg)/2000*sc);if(Math.Abs(dx)<0.5f&&Math.Abs(dy)<0.5f)dy=1;p=new PointF(p.X,p.Y);}
   var cands=new List<RectangleF>();var c0=col==null?p:P(col.X,col.Z);float gap=half+4;
   Func<float,float,RectangleF> at=(ux,uy)=>{float cx=c0.X+ux*(gap+lw/2),cy=c0.Y+uy*(gap+6);return new RectangleF(cx-lw/2,cy-5.5f,lw,11);};
   if(Math.Abs(dx)>Math.Abs(dy)){cands.Add(at(Math.Sign(dx),0));cands.Add(at(Math.Sign(dx),Math.Sign(dy==0?-1:dy)));}else{cands.Add(at(0,Math.Sign(dy)));cands.Add(at(Math.Sign(dx==0?-1:dx),Math.Sign(dy)));}
   cands.Add(at(-1,0));cands.Add(at(1,0));cands.Add(at(0,1));cands.Add(at(0,-1));
   var inside=new RectangleF(ox+1,oy+1,w-2,h-2);var lr=cands.FirstOrDefault(q=>inside.Contains(q)&&!placed.Any(o=>o.IntersectsWith(q)));
   if(lr.Width==0){lr=cands[0];for(int k=0;k<8&&placed.Any(q=>q.IntersectsWith(lr));k++)lr.Y+=11;}
   placed.Add(lr);{float nx=Math.Max(lr.Left,Math.Min(p.X,lr.Right)),ny=Math.Max(lr.Top,Math.Min(p.Y,lr.Bottom));if(Math.Abs(nx-p.X)+Math.Abs(ny-p.Y)>3)using(var lp=new Pen(Orange,0.6f))g.DrawLine(lp,p.X,p.Y,nx,ny);}g.FillRectangle(plate,lr);T(g,f.Face,lr.X+2,lr.Y-1.5f,lw,13,7,false,Orange);}
  Dim(g,ox,oy+h+14,ox+w,oy+h+14,"Lx = "+F(m.Lx)+" m");DimV(g,ox-14,oy,oy+h,"Lz = "+F(m.Lz)+" m");
  T(g,"X "+F(m.X0),ox-12,oy+h+22,50,14,6.5f,false,Muted);T(g,"X "+F(m.X1),ox+w-24,oy+h+22,50,14,6.5f,false,Muted);T(g,"Z "+F(m.Z1),ox-52,oy-2,40,14,6.5f,false,Muted);T(g,"Z "+F(m.Z0),ox-52,oy+h-12,40,14,6.5f,false,Muted);
  T(g,"PLAN - "+m.Name,r.X+2,r.Y+1,200,14,7,true,Ink);
  /* axes and legend on the right */
  float lx=r.X+r.Width*0.64f,ly=r.Y+30;using(var ap=new Pen(Ink,0.8f)){g.DrawLine(ap,lx,ly+30,lx+24,ly+30);g.DrawLine(ap,lx,ly+30,lx,ly+6);}T(g,"X",lx+26,ly+24,20);T(g,"Z",lx-3,ly-8,20);
  ly+=48;foreach(var face in new[]{"Top X","Top Y","Bottom X","Bottom Y"}){double asp=m.Flexure.Where(x=>x.Face==face).Select(x=>x.AsProv).DefaultIfEmpty(double.NaN).First();
   T(g,face+":  "+m.Bars(face),lx,ly,r.Right-lx-4,14,7,true,Ink);ly+=12;if(!double.IsNaN(asp)){T(g,"As prov = "+F(asp,"0")+" mm²/m",lx+10,ly,r.Right-lx-14,14,7,false,Muted);ly+=14;}else ly+=2;}
  ly+=6;using(var op=new Pen(Orange,0.8f){DashStyle=DashStyle.Dash})g.DrawRectangle(op,lx,ly+2,14,9);T(g,"punching perimeter at d/2 (d ≈ "+F(dAvg,"0")+" mm)",lx+20,ly,r.Right-lx-24,14,7,false,Ink);ly+=14;
  using(var ob=new SolidBrush(Orange))g.FillEllipse(ob,lx+4,ly+3,6,6);T(g,"station of the governing flexure",lx+20,ly,r.Right-lx-24,14,7,false,Ink);ly+=14;
  using(var bp=new Pen(Color.FromArgb(110,Steel),0.5f))g.DrawLine(bp,lx,ly+7,lx+14,ly+7);T(g,"bottom bars (spacing to scale)",lx+20,ly,r.Right-lx-24,14,7,false,Ink);ly+=14;
  if(m.Columns.Any(c=>double.IsNaN(c.X)))T(g,"Columns without a position: "+string.Join(", ",m.Columns.Where(c=>double.IsNaN(c.X)).Select(c=>c.Name)),lx,ly+6,r.Right-lx-4,28,7,false,Muted);
  g.Restore(st);}
 static double Spacing(string bars){var x=System.Text.RegularExpressions.Regex.Match(bars??"",@"@\s*(\d+(?:\.\d+)?)");return x.Success?double.Parse(x.Groups[1].Value,Ci):double.NaN;}
 static double Dia(string bars){var x=System.Text.RegularExpressions.Regex.Match(bars??"",@"[#Ø⌀]\s*(\d+)");return x.Success?double.Parse(x.Groups[1].Value,Ci):double.NaN;}
 /* section along X: soil above the mat, NGL, water table, mat with the top and bottom bars, column stubs */
 /* T.O.C. not reported by SFA: the mat is drawn with its top as the datum and no level is labelled */
 static void DrawSection(Graphics g,RectangleF r,SfaMat m){double toc=m.Toc;bool tocKnown=!double.IsNaN(toc);if(!tocKnown)m.Toc=0;try{DrawSection(g,r,m,tocKnown);}finally{m.Toc=toc;}}
 static void DrawSection(Graphics g,RectangleF r,SfaMat m,bool tocKnown){if(!(m.Lx>0&&m.T>0))return;var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  double top=Math.Max(double.IsNaN(m.SoilLevel)?m.Toc:m.SoilLevel,m.Toc)+0.6,bot=Math.Min(m.Toc-m.T/1000-0.4,double.IsNaN(m.Water)?double.MaxValue:m.Water-0.2);
  var sr=new RectangleF(r.X+70,r.Y+16,r.Width-170,r.Height-36);float sx=(float)(sr.Width/m.Lx),sy=(float)(sr.Height/(top-bot));float s=Math.Min(sx,sy*4);/* vertical exaggerated when needed */float vs=Math.Min(sy,s*4);
  Func<double,double,PointF> P=(x,y)=>new PointF(sr.X+(float)((x-m.X0)*sx),sr.Y+(float)((top-y)*vs));
  var ml=P(m.X0,m.Toc);var mr=P(m.X1,m.Toc-m.T/1000);
  if(!double.IsNaN(m.SoilLevel)){var gl=P(m.X0,m.SoilLevel);using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Soil,Color.White))g.FillRectangle(hb,sr.X-20,gl.Y,sr.Width+40,P(0,bot).Y-gl.Y);
   using(var gp=new Pen(Color.FromArgb(150,120,90),1f))g.DrawLine(gp,sr.X-20,gl.Y,sr.Right+20,gl.Y);T(g,"NGL "+F(m.SoilLevel)+" m",sr.Right+22,gl.Y-6,90);}
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ml.X,ml.Y,mr.X-ml.X,mr.Y-ml.Y);using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,ml.X,ml.Y,mr.X-ml.X,mr.Y-ml.Y);
  float cv=Math.Max(2f,(float)(m.CoverTop/1000*vs)),cb=Math.Max(2f,(float)(m.CoverBot/1000*vs));using(var bp=new Pen(Steel,1.1f)){g.DrawLine(bp,ml.X+cv,ml.Y+cv,mr.X-cv,ml.Y+cv);g.DrawLine(bp,ml.X+cb,mr.Y-cb,mr.X-cb,mr.Y-cb);}
  foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X))){var a=P(c.X-c.Bx/2000,top-0.05);var b=P(c.X+c.Bx/2000,m.Toc);using(var cbr=new SolidBrush(Color.FromArgb(200,204,210)))g.FillRectangle(cbr,a.X,a.Y,b.X-a.X,b.Y-a.Y);using(var pen=new Pen(Ink,0.7f)){g.DrawLine(pen,a.X,a.Y,a.X,b.Y);g.DrawLine(pen,b.X,a.Y,b.X,b.Y);}}
  if(!double.IsNaN(m.Water)){var wl=P(m.X0,m.Water);using(var wp=new Pen(Blue,0.8f){DashStyle=DashStyle.Dash})g.DrawLine(wp,sr.X-20,wl.Y,sr.Right+20,wl.Y);T(g,"water table "+F(m.Water)+" m",sr.Right+22,wl.Y-6,100,14,7,false,Blue);}
  if(tocKnown)T(g,"T.O.C. "+F(m.Toc)+" m",sr.Right+22,ml.Y-6,90);DimV(g,ml.X-10,ml.Y,mr.Y,"t = "+F(m.T,"0"));
  T(g,"top "+m.Bars("Top X")+",  bottom "+m.Bars("Bottom X"),ml.X+6,mr.Y+3,300,14,7,false,Steel);T(g,"SECTION ALONG X"+(vs>sx*1.05?" (vertical scale "+F(vs/sx,"0.#")+" ×)":""),r.X+2,r.Y+1,260,14,7,true,Ink);g.Restore(st);}
 /* 1 m strips: each face's section with its bars, and Mu against φMn */
 static void DrawStrips(Graphics g,RectangleF r,SfaMat m){var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;int n=Math.Max(1,m.Flexure.Count);float w=r.Width/n;double mx=m.Flexure.Select(x=>Math.Max(Math.Abs(x.Mu),x.PhiMn)).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(1).Max();
  for(int i=0;i<m.Flexure.Count;i++){var f=m.Flexure[i];var c=new RectangleF(r.X+i*w+8,r.Y+4,w-16,r.Height-8);T(g,f.Face+"  ("+f.Bars+")",c.X,c.Y,c.Width,14,7,true,Ink);
   float k=(float)Math.Min((c.Width-10)/1000.0,60/Math.Max(1,m.T));float sw=1000*k,sh=(float)(m.T*k),sx=c.X+(c.Width-sw)/2,sy=c.Y+20;using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,sx,sy,sw,sh);using(var pen=new Pen(Ink,0.8f))g.DrawRectangle(pen,sx,sy,sw,sh);
   bool topFace=f.Face.StartsWith("Top",StringComparison.OrdinalIgnoreCase);double sp=Spacing(f.Bars),db=Dia(f.Bars);int nb=sp>0?(int)Math.Floor(1000/sp):5;float rr=Math.Max(1.2f,(float)(double.IsNaN(db)?1.5:db/2*k));float cy=topFace?sy+(float)(m.CoverTop*k)+rr:sy+sh-(float)(m.CoverBot*k)-rr;
   using(var sb=new SolidBrush(Steel))for(int j=0;j<nb;j++){float x=sx+(float)(((j+0.5)*sp)*k);if(sp>0)g.FillEllipse(sb,x-rr,cy-rr,2*rr,2*rr);}
   T(g,"1000 mm strip, d = "+F(f.D,"0.0"),c.X,sy+sh+2,c.Width,14,6.5f,false,Muted);
   float by=sy+sh+20,bw=c.Width-6;using(var b1=new SolidBrush(Color.FromArgb(70,Blue)))g.FillRectangle(b1,c.X,by,(float)(f.PhiMn/mx*bw),9);using(var b2=new SolidBrush(Orange))g.FillRectangle(b2,c.X,by+12,(float)(Math.Abs(f.Mu)/mx*bw),9);
   T(g,"φMn "+F(f.PhiMn,"0"),c.X+2,by-1,bw,14,6.5f,false,Ink);string mu="Mu "+F(Math.Abs(f.Mu),"0");T(g,mu,c.X+2,by+11,bw,14,6.5f,false,Ink);float rx=Math.Max(c.X+(float)(Math.Abs(f.Mu)/mx*bw),c.X+Measure7(g,mu)+4)+4;T(g,"("+F(f.Ratio,"0.00")+")",rx,by+11,c.Right-rx,14,6.5f,false,Ink);}
  g.Restore(st);}
 /* punching: each column (and perimeter kind) as a small plan with its critical perimeter, and vu against φvc */
 static void DrawPunching(Graphics g,RectangleF r,SfaMat m){var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;int n=Math.Max(1,m.Punching.Count);float w=r.Width/n;
  double mx=m.Punching.Select(x=>Math.Max(x.Vu,x.PhiVc)).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(1).Max();
  for(int i=0;i<m.Punching.Count;i++){var p=m.Punching[i];var c=new RectangleF(r.X+i*w+6,r.Y+4,w-12,r.Height-8);var col=m.Columns.FirstOrDefault(x=>x.Name==p.Column)??new SfaColumn();
   T(g,p.Column+" - "+p.Perimeter.ToLowerInvariant(),c.X,c.Y,c.Width,14,7,true,Ink);float box=Math.Min(c.Width-10,c.Height-62);float k=(float)(box/((Math.Max(col.Bx,col.Bz)+(double.IsNaN(p.D)?700:p.D))*1.25));
   float cx=c.X+c.Width/2,cy=c.Y+18+box/2;float cw=(float)(col.Bx*k),ch=(float)(col.Bz*k),pw=(float)((col.Bx+p.D)*k),ph=(float)((col.Bz+p.D)*k);bool edge=p.Perimeter.StartsWith("Edge",StringComparison.OrdinalIgnoreCase);
   using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,cx-box/2,c.Y+18,box,box);
   if(edge){/* the mat edge right at the column face: a three-sided perimeter */float ex=cx+cw/2;using(var ep=new Pen(Ink,1.2f))g.DrawLine(ep,ex,c.Y+18,ex,c.Y+18+box);using(var wb=new SolidBrush(Color.White))g.FillRectangle(wb,ex+0.6f,c.Y+18,cx+box/2-ex,box);
    using(var op=new Pen(Orange,1f)){g.DrawLine(op,ex,cy-ph/2,cx-pw/2,cy-ph/2);g.DrawLine(op,cx-pw/2,cy-ph/2,cx-pw/2,cy+ph/2);g.DrawLine(op,cx-pw/2,cy+ph/2,ex,cy+ph/2);}}
   else using(var op=new Pen(Orange,1f))g.DrawRectangle(op,cx-pw/2,cy-ph/2,pw,ph);
   using(var cb=new SolidBrush(Color.FromArgb(120,124,132)))g.FillRectangle(cb,cx-cw/2,cy-ch/2,cw,ch);
   float by=c.Y+22+box,bw=c.Width-4;using(var b1=new SolidBrush(Color.FromArgb(70,Blue)))g.FillRectangle(b1,c.X,by,(float)(p.PhiVc/mx*bw),8);using(var b2=new SolidBrush(Orange))g.FillRectangle(b2,c.X,by+11,(float)(p.Vu/mx*bw),8);
   T(g,"φvc "+F(p.PhiVc,"0.000"),c.X+2,by-2,bw,14,6.5f,false,Ink);T(g,"vu "+F(p.Vu,"0.000")+" ("+F(p.Ratio,"0.00")+")",c.X+2,by+9,bw,14,6.5f,false,Ink);}
  g.Restore(st);}
 /* demand against capacity bars */
 static void Bars(Graphics g,RectangleF r,string title,List<Tuple<string,double,double>> rows){T(g,title,r.X+2,r.Y+1,r.Width,14,7,true,Ink);if(rows.Count==0)return;double mx=rows.Select(x=>Math.Max(x.Item2,x.Item3)).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(1).Max();
  float y=r.Y+20,lw=r.Width*0.36f,bw=r.Width-lw-60,rh=Math.Min(26,(r.Height-24)/rows.Count);foreach(var x in rows){T(g,x.Item1,r.X+2,y+rh/2-7,lw-6,14,7,false,Ink);
   using(var b1=new SolidBrush(Color.FromArgb(70,Blue)))g.FillRectangle(b1,r.X+lw,y+1,(float)(x.Item3/mx*bw),rh/2-2);using(var b2=new SolidBrush(Orange))g.FillRectangle(b2,r.X+lw,y+rh/2,(float)(x.Item2/mx*bw),rh/2-2);
   T(g,F(x.Item3),r.X+lw+(float)(x.Item3/mx*bw)+3,y-2,56,14,6.5f,false,Blue);T(g,F(x.Item2),r.X+lw+(float)(x.Item2/mx*bw)+3,y+rh/2-3,56,14,6.5f,false,Orange);y+=rh;}}
 static void Utilisation(Graphics g,RectangleF r,List<MatCheck> l){var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;float lw=r.Width*0.38f,bw=r.Width-lw-50,y=r.Y+6;double top=Math.Max(1.2,l.Select(x=>x.Ratio).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(1).Max());
  float x1=r.X+lw+(float)(1/top*bw);foreach(var c in l){T(g,c.Name,r.X+2,y-2,lw-6,14,7,false,Ink);if(!double.IsNaN(c.Ratio)){float len=(float)(Math.Max(0,c.Ratio)/top*bw);using(var b=new SolidBrush(c.Ratio>1?Color.FromArgb(200,70,60):c.Ratio>0.9?Orange:Color.FromArgb(150,Blue)))g.FillRectangle(b,r.X+lw,y,len,9);
    T(g,F(c.Ratio,"0.00"),r.X+lw+len+3,y-2,44,14,6.5f,false,Ink);}y+=13;}
  using(var lp=new Pen(Color.FromArgb(180,60,50),0.8f){DashStyle=DashStyle.Dash})g.DrawLine(lp,x1,r.Y+2,x1,y);T(g,"1.0",x1-6,y,30,14,6.5f,false,Color.FromArgb(180,60,50));g.Restore(st);}
 static void Dim(Graphics g,float x1,float y1,float x2,float y2,string t){using(var p=new Pen(Muted,0.5f)){g.DrawLine(p,x1,y1,x2,y2);g.DrawLine(p,x1,y1-3,x1,y1+3);g.DrawLine(p,x2,y2-3,x2,y2+3);}T(g,t,(x1+x2)/2-50,y1+2,100,14,7,false,Ink);}
 /* peak pressure (bars) and settlement (dots) of every service combination, largest first */
 static void ServiceBars(Graphics g,RectangleF r,SfaMat m,List<SfaService> svc){var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;var list=svc.OrderByDescending(x=>x.Q).ToList();
  double qa=m.Bearing.Select(b=>b.Capacity).Where(v=>v>0).DefaultIfEmpty(m.Qa).Max(),sa=m.SettleAllow;double qMax=Math.Max(list[0].Q,double.IsNaN(qa)?0:qa)*1.08,sMax=Math.Max(list.Max(x=>double.IsNaN(x.Settle)?0:x.Settle),double.IsNaN(sa)?0:sa)*1.08;
  var a=new RectangleF(r.X+44,r.Y+18,r.Width-92,r.Height-40);using(var ax=new Pen(Muted,0.6f)){g.DrawLine(ax,a.X,a.Bottom,a.Right,a.Bottom);g.DrawLine(ax,a.X,a.Y,a.X,a.Bottom);g.DrawLine(ax,a.Right,a.Y,a.Right,a.Bottom);}
  Func<double,float> yq=v=>a.Bottom-(float)(v/qMax*a.Height);Func<double,float> ys=v=>a.Bottom-(float)(v/sMax*a.Height);
  for(int i=0;i<=4;i++){double v=qMax/1.08*i/4;float y=yq(v);using(var gp=new Pen(Color.FromArgb(225,229,234),0.4f))g.DrawLine(gp,a.X,y,a.Right,y);T(g,F(v,"0"),a.X-40,y-7,36,14,7,false,Muted);}
  if(sMax>0)for(int i=0;i<=4;i++){double v=sMax/1.08*i/4;T(g,F(v,"0.#"),a.Right+4,ys(v)-7,40,14,7,false,Blue);}
  float bw=a.Width/list.Count;using(var bb=new SolidBrush(Color.FromArgb(150,180,205)))using(var gov=new SolidBrush(Orange))using(var sd=new SolidBrush(Blue))
   for(int i=0;i<list.Count;i++){var x=list[i];float x0=a.X+i*bw;float y=yq(x.Q);g.FillRectangle(i==0?gov:bb,x0+bw*0.12f,y,Math.Max(0.6f,bw*0.76f),a.Bottom-y);
    if(!double.IsNaN(x.Settle)&&sMax>0)g.FillEllipse(sd,x0+bw/2-1.6f,ys(x.Settle)-1.6f,3.2f,3.2f);}
  if(!double.IsNaN(qa)){float y=yq(qa);using(var p=new Pen(Orange,0.8f){DashStyle=DashStyle.Dash})g.DrawLine(p,a.X,y,a.Right,y);T(g,"allowable "+F(qa)+" kPa",a.X+4,y-12,150,14,7,false,Orange);}
  if(!double.IsNaN(sa)&&sMax>0){float y=ys(sa);using(var p=new Pen(Blue,0.8f){DashStyle=DashStyle.Dot})g.DrawLine(p,a.X,y,a.Right,y);T(g,"allowable "+F(sa)+" mm",a.Right-120,y-12,116,14,7,false,Blue);}
  T(g,list[0].Lc+": "+F(list[0].Q)+" kPa",a.X+bw+3,yq(list[0].Q)-2,120,14,7,true,Orange);
  T(g,"BASE PRESSURE (kPa)",r.X+2,r.Y+1,160,14,7,true,Ink);T(g,"SETTLEMENT (mm)",r.Right-104,r.Y+1,104,14,7,true,Blue);T(g,list.Count+" service combinations, largest peak first",a.X,a.Bottom+3,a.Width,14,7,false,Muted);g.Restore(st);}
 /* plan of the nodes where the combinations reach their peak base pressure */
 static void PeakNodes(Graphics g,RectangleF r,SfaMat m,List<SfaService> svc){if(!(m.Lx>0&&m.Lz>0))return;var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  float sc=(float)Math.Min((r.Width*0.62)/m.Lx,(r.Height-50)/m.Lz);float w=(float)(m.Lx*sc),h=(float)(m.Lz*sc),ox=r.X+40,oy=r.Y+22;Func<double,double,PointF> P=(x,z)=>new PointF(ox+(float)((x-m.X0)*sc),oy+(float)((m.Z1-z)*sc));
  using(var fill=new SolidBrush(Concrete))g.FillRectangle(fill,ox,oy,w,h);using(var pen=new Pen(Ink,1f))g.DrawRectangle(pen,ox,oy,w,h);
  foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){var cp=P(c.X,c.Z);float cw=(float)(c.Bx/1000*sc),ch=(float)(c.Bz/1000*sc);using(var cb=new SolidBrush(Color.FromArgb(120,124,132)))g.FillRectangle(cb,cp.X-cw/2,cp.Y-ch/2,cw,ch);}
  var groups=svc.Where(x=>!double.IsNaN(x.X)&&!double.IsNaN(x.Z)).GroupBy(x=>F(x.X)+"|"+F(x.Z)).Select(gp=>new{Top=gp.OrderByDescending(x=>x.Q).First(),Count=gp.Count()}).OrderByDescending(x=>x.Top.Q).ToList();
  double qMax=groups.Count==0?1:groups[0].Top.Q;var placed=new List<RectangleF>();foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){var cp=P(c.X,c.Z);float cw=(float)(c.Bx/1000*sc),ch=(float)(c.Bz/1000*sc);placed.Add(new RectangleF(cp.X-Math.Max(cw/2,Measure7(g,c.Name)/2+2),cp.Y-ch/2,Math.Max(cw,Measure7(g,c.Name)+4),ch/2+cw/2+14));}
  foreach(var gp in groups){var x=gp.Top;var p=P(x.X,x.Z);float rad=3f+9f*(float)Math.Sqrt(Math.Max(0,x.Q)/qMax);bool gov=gp==groups[0];
   using(var b=new SolidBrush(Color.FromArgb(gov?220:150,gov?Orange:Blue)))g.FillEllipse(b,p.X-rad,p.Y-rad,2*rad,2*rad);using(var o=new Pen(Color.White,0.8f))g.DrawEllipse(o,p.X-rad,p.Y-rad,2*rad,2*rad);placed.Add(new RectangleF(p.X-rad,p.Y-rad,2*rad,2*rad));}
  using(var plate=new SolidBrush(Color.FromArgb(230,255,255,255)))foreach(var gp in groups.Take(8)){var x=gp.Top;var p=P(x.X,x.Z);string t1=F(x.Q)+" kPa / "+F(x.Settle)+" mm",t2=x.Lc+(gp.Count>1?" (+"+(gp.Count-1)+")":"");
   float lw=Math.Max(Measure7(g,t1),Measure7(g,t2))+6;RectangleF lr=RectangleF.Empty;
   foreach(var d in new[]{new PointF(1,-1),new PointF(-1,-1),new PointF(1,1),new PointF(-1,1)}){var q=new RectangleF(d.X>0?p.X+12:p.X-12-lw,d.Y>0?p.Y+6:p.Y-28,lw,22);if(q.X<r.X||q.Right>ox+w+80||q.Y<r.Y+14||q.Bottom>oy+h+20)continue;if(!placed.Any(o=>o.IntersectsWith(q))){lr=q;break;}}
   if(lr.IsEmpty)continue;placed.Add(lr);using(var lp=new Pen(Muted,0.5f))g.DrawLine(lp,p.X,p.Y,lr.X+(lr.X>p.X?0:lr.Width),lr.Y+11);g.FillRectangle(plate,lr);
   bool gov=gp==groups[0];T(g,t1,lr.X+3,lr.Y,lw,12,7,true,gov?Orange:Ink);T(g,t2,lr.X+3,lr.Y+10,lw,12,7,false,Muted);}
  /* column names over the circles, on a light plate */
  using(var plate2=new SolidBrush(Color.FromArgb(220,255,255,255)))foreach(var c in m.Columns.Where(c=>!double.IsNaN(c.X)&&!double.IsNaN(c.Z))){var cp=P(c.X,c.Z);float cw=(float)(c.Bx/1000*sc);var lr=new RectangleF(cp.X-Measure7(g,c.Name)/2-2,cp.Y+cw/2+2,Measure7(g,c.Name)+4,11);g.FillRectangle(plate2,lr);T(g,c.Name,lr.X+2,lr.Y-1.5f,lr.Width,13,7,true,Ink);}
  T(g,"PLAN - PEAK BASE PRESSURE NODES",r.X+2,r.Y+1,260,14,7,true,Ink);T(g,"X "+F(m.X0),ox-12,oy+h+14,50,14,7,false,Muted);T(g,"X "+F(m.X1),ox+w-24,oy+h+14,50,14,7,false,Muted);
  T(g,"Z "+F(m.Z1),ox-38,oy-2,36,14,7,false,Muted);T(g,"Z "+F(m.Z0),ox-38,oy+h-12,36,14,7,false,Muted);
  float lx=ox+w+90,ly=oy+10;T(g,groups.Count+" peak nodes",lx,ly,r.Right-lx,14,7,true,Ink);ly+=16;
  foreach(var gp in groups.Take(12)){var x=gp.Top;T(g,"node "+x.Node+"  ("+F(x.X)+", "+F(x.Z)+")",lx,ly,r.Right-lx,14,7,false,Ink);T(g,F(x.Q)+" kPa, "+gp.Count+" L/C",lx+10,ly+10,r.Right-lx-10,14,7,false,Muted);ly+=22;if(ly>r.Bottom-20)break;}
  g.Restore(st);}
 static float Measure7(Graphics g,string s){using(var f=ReportPaperScope.MakeFont(7f,FontStyle.Bold,GraphicsUnit.Point))return g.MeasureString(ReportPaperScope.Shown(s),f).Width;}
 /* contact area lost per combination against the permissible percentage */
 static void LossOfContact(Graphics g,RectangleF r,SfaMat m,List<SfaService> loc){var st=g.Save();var stab=m.Stability.FirstOrDefault(x=>x.Unit=="%");double lim=stab!=null&&stab.Capacity>0?stab.Capacity:50;
  var a=new RectangleF(r.X+60,r.Y+18,r.Width-150,r.Height-30);float rh=a.Height/loc.Count;Func<double,float> X=v=>a.X+(float)(v/Math.Max(lim*1.1,loc[0].LocPct*1.1)*a.Width);
  using(var bb=new SolidBrush(Color.FromArgb(150,180,205)))using(var gov=new SolidBrush(Orange))for(int i=0;i<loc.Count;i++){var x=loc[i];float y=a.Y+i*rh;
   g.FillRectangle(i==0?gov:bb,a.X,y+rh*0.15f,X(x.LocPct)-a.X,rh*0.7f);T(g,x.Lc,r.X+2,y+rh/2-7,56,14,7,false,Ink);T(g,F(x.LocPct,"0.0")+" %"+(double.IsNaN(x.LocArea)?"":"  ("+F(x.LocArea)+" m²)"),X(x.LocPct)+4,y+rh/2-7,110,14,7,i==0,i==0?Orange:Muted);}
  using(var p=new Pen(Steel,0.8f){DashStyle=DashStyle.Dash}){float xl=X(lim);g.DrawLine(p,xl,a.Y-4,xl,a.Bottom);T(g,"permissible "+F(lim)+" %",xl-60,a.Y-16,120,14,7,false,Steel);}
  T(g,"LOSS OF CONTACT (% of the base)",r.X+2,r.Y+1,240,14,7,true,Ink);g.Restore(st);}
 static void DimV(Graphics g,float x,float y1,float y2,string t){using(var p=new Pen(Muted,0.5f)){g.DrawLine(p,x,y1,x,y2);g.DrawLine(p,x-3,y1,x+3,y1);g.DrawLine(p,x-3,y2,x+3,y2);}/* label turned along the dimension line, left of it, so it stays inside the figure */
  var st=g.Save();g.TranslateTransform(x-3,(y1+y2)/2);g.RotateTransform(-90);using(var f=ReportPaperScope.MakeFont(7f,FontStyle.Regular,GraphicsUnit.Point))using(var b=new SolidBrush(Ink))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Far})ReportPaperScope.Draw(g,t,f,b,new RectangleF(-80,-14,160,14),fmt);g.Restore(st);}
}
}
