using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* the column report of the Structural Report workspace (owner, 30 November 2026: "GUMAWA NG REPORT NA MAAYOS DETAILED, MAY ILLUSTRATIONS"): the
   STAAD / RCDC column design read from its HTML reports, set out as numbered sections with drawn sections, confinement elevations, P-M plots
   of every load combination, joint plans and check bars. Values are RCDC's; the report reproduces and illustrates them (no approval implied). */
sealed class ColumnReportOptions {public bool Steps=true,Joints=true,JointCombos=true,Governing=true;public int GoverningRows=6;}
static class ColumnReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(fmt,Ci);}
 static readonly Color Ok=Color.FromArgb(32,128,96),Warn=Color.FromArgb(214,140,24),Bad=Color.FromArgb(192,48,40),Ink=Color.FromArgb(34,40,49),Grid=Color.FromArgb(214,220,228);
 static Color RatioColor(double r){return double.IsNaN(r)?Color.Gray:r>1?Bad:r>0.9?Warn:Ok;}
 static void T(Graphics g,string s,float x,float y,float w,float h,float size=7,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,h,size,bold,c);}
 internal static RichReport Build(RcdcProject p,ColumnReportOptions o){
  var rep=new RichReport("COLUMN DESIGN REPORT (STAAD / RCDC)");int sec=0;
  /* 1 basis */
  rep.Heading(++sec+"  PROJECT, SOURCES AND BASIS").Paragraph("This report sets out the design of the reinforced concrete columns and walls of the structure from the STAAD.Pro analysis and the RCDC column design. Every force, capacity and check value below is the value RCDC reported in its HTML calculation reports (listed in the table); the drawings, plots and check bars illustrate those values. The report does not imply an engineer's review or approval.");
  var basis=new List<string[]>();foreach(var k in new[]{"Project Name","Client Name","Engineer Name","Design File","Analysis File","Analysis Last Modified"}){string v;if(p.Header.TryGetValue(k,out v))basis.Add(new[]{k,v});}
  basis.Add(new[]{"Design code",p.Code!=""?p.Code:(p.Designs.Select(d=>d.Value("Design Code")).FirstOrDefault(v=>v!="")??"-")});
  basis.Add(new[]{"Column groups / walls (summary)",p.Groups.Count.ToString(Ci)});basis.Add(new[]{"Designs by level",p.Designs.Count.ToString(Ci)});basis.Add(new[]{"Beam-column joints",p.Joints.Count.ToString(Ci)});
  basis.Add(new[]{"Load combinations",p.Combos.Count.ToString(Ci)});rep.KeyValues(basis);
  rep.Table(new[]{"RCDC report file","Contents","Tables"},p.Files.Select(f=>new[]{f.Name,KindName(f.Kind),f.Tables.ToString(Ci)}),new float[]{50,38,12});
  if(p.CodeReferences.Count>0){rep.Heading(++sec+"  CODE REFERENCES").Table(new[]{"Element","Clause / table"},p.CodeReferences,new float[]{70,30});}
  if(p.Combos.Count>0){rep.Heading(++sec+"  LOAD COMBINATIONS").Paragraph("The factored load combinations of the STAAD analysis used by RCDC (L/C No. = RCDC number; Analysis No. = STAAD load case).",true)
   .Table(new[]{"L/C","Analysis","Load definition"},p.Combos.Select(c=>new[]{c.No,c.AnalysisNo,c.Definition}),new float[]{7,10,83});}
  if(p.Sway.Count>0){rep.Heading(++sec+"  SWAY CONDITION - STABILITY INDEX").Paragraph("NSCP 2015 406.6.4.4: a storey is non-sway when Q = ΣPu Δo / (Vus lc) ≤ 0.05; RCDC's storey values for each global direction:");
   foreach(var s in p.Sway){rep.Paragraph(s.Direction,false,true).Table(new[]{"Storey","Comb.","h (m)","ΣP (kN)","Δo (mm)","V (kN)","Q","Condition"},s.Rows.Select(r=>r.Take(8).ToArray()),new float[]{20,9,9,13,11,12,9,17});}
   rep.Figure(Math.Max(120,40+p.Sway.Max(s=>s.Rows.Count)*24),(g,r)=>DrawSway(g,r,p.Sway),"Stability index Q of each storey and direction against the 0.05 non-sway limit.");}
  /* schedule */
  if(p.Groups.Count>0){rep.Heading(++sec+"  COLUMN AND WALL SCHEDULE").Paragraph("Each column group (and each element of a combined wall) with its section, reinforcement and governing design values per level range (RCDC design summary). The section drawings are to scale within each figure.");
   int gi=0;foreach(var g0 in p.Groups){gi++;var grp=g0;var first=grp.Rows.FirstOrDefault();var design=p.Designs.FirstOrDefault(d=>Rcdc.Ids(d.Columns).SetEquals(Rcdc.Ids(grp.Columns)));
    rep.Paragraph(sec+"."+gi+"  "+(grp.Wall!=""?"Combined wall "+grp.Wall+", element ":"Columns ")+grp.Columns+"  (frame type: "+grp.FrameType+")",false,true);
    if(first!=null){var sd=SectionData.From(first.Size,first.Main,first.Links,design);rep.Figure(150,(g,r)=>{var left=new RectangleF(r.X,r.Y,r.Width*0.42f,r.Height);DrawSection(g,left,sd);DrawRatioLevels(g,new RectangleF(r.X+r.Width*0.44f,r.Y+6,r.Width*0.54f,r.Height-12),grp.Rows.Select(x=>new KeyValuePair<string,double>(x.Level,x.Ratio)).ToList());},
     "Section "+first.Size+" mm, "+first.Main+", links "+first.Links+" (left); interaction ratio of each level range (right).");}
    rep.Table(new[]{"Level","Size (mm)","Material","L/C","P (kN)","Mx (kNm)","My (kNm)","Pt %","Ratio","Main bars","Links"},grp.Rows.Select(x=>new[]{x.Level,x.Size,x.Material,x.AnalysisLc,F(x.P),F(x.Mx),F(x.My),F(x.Pt),F(x.Ratio,"0.00"),x.Main,x.Links}),new float[]{9,9,13,6,8,8,8,5,6,15,13},x=>Rcdc.Num(x[8])>1?Color.FromArgb(255,230,226):(Color?)null);}
   rep.Figure(Math.Min(640,40+p.Groups.Sum(g=>g.Rows.Count)*9.5f),(g,r)=>DrawOverview(g,r,p.Groups),"Interaction ratio of every column group and level range (1.00 = capacity).");}
  /* designs */
  if(p.Designs.Count>0){rep.Heading(++sec+"  COLUMN AND WALL DESIGN BY LEVEL");rep.Paragraph("For each column group (or wall element) and level: the general data, the critical forces, the slenderness and design moments, the axial and biaxial capacity checks, the links and confinement - first summarised and illustrated, then (when chosen) every calculation step as RCDC reported it.");
   int di=0;foreach(var d0 in p.Designs){di++;var d=d0;DesignSection(rep,p,d,sec+"."+di,o);}}
  /* joints */
  if(p.Joints.Count>0){rep.Heading(++sec+"  BEAM-COLUMN JOINTS").Paragraph("NSCP 2015 418.7.3.2: at every joint of a special moment frame ΣMnc ≥ (6/5) ΣMnb (strong column - weak beam); 418.8.4: joint shear Vj ≤ φVn. Mnb = the beam flexural strengths framing into the joint (RCDC), Mnc = the column strengths above and below at the axial force of the critical combination.");
   var rows=p.Joints.Select(j=>{double vj=j.Shear.Count>0?j.Shear.Max(s=>s.PhiVn>0?s.Vj/s.PhiVn:0):double.NaN;double fd=j.Flexure.Count>0?j.Flexure.Where(x=>!double.IsNaN(x.RatioD)).Select(x=>x.RatioD).DefaultIfEmpty(double.NaN).Min():j.RatioD;double fb=j.Flexure.Count>0?j.Flexure.Where(x=>!double.IsNaN(x.RatioB)).Select(x=>x.RatioB).DefaultIfEmpty(double.NaN).Min():j.RatioB;
     bool ok=(double.IsNaN(fd)||fd>=1.2)&&(double.IsNaN(fb)||fb>=1.2)&&(double.IsNaN(vj)||vj<=1);return new[]{j.Column,j.Level,j.SizeBelow+(j.SizeAbove!=""&&j.SizeAbove!=j.SizeBelow?" / "+j.SizeAbove:""),F(j.MnbD),F(j.MnbB),F(j.MncD),F(j.MncB),F(fd),F(fb),F(vj,"0.00"),ok?"OK":"Check"};}).ToList();
   rep.Table(new[]{"Column","Joint level","Column size","Mnb D","Mnb B","Mnc D","Mnc B","Mnc/Mnb D (min)","Mnc/Mnb B (min)","Vj/φVn (max)","Result"},rows,new float[]{7,8,13,8,8,8,8,10,10,9,8},x=>x[10]!="OK"?Color.FromArgb(255,230,226):(Color?)null);
   rep.Figure(170,(g,r)=>DrawJointSummary(g,r,p.Joints),"Smallest Mnc / Mnb of each joint (≥ 1.2 required, NSCP 418.7.3.2) and largest joint shear ratio Vj / φVn (≤ 1).");
   if(o.Joints){int ji=0;foreach(var j0 in p.Joints){ji++;JointSection(rep,j0,sec+"."+ji,o);}}}
  if(o.Governing&&p.CombSets.Count>0){rep.Heading(++sec+"  GOVERNING CASES OF ALL LOAD COMBINATIONS").Paragraph("From RCDC's design for all load combinations: for each column group and level the "+o.GoverningRows+" combinations with the largest capacity ratio MuRes / φMcap (Mcap at the factored axial force of that combination).");
   foreach(var s in p.CombSets){var top=s.Rows.OrderByDescending(r=>r.Ratio).Take(Math.Max(1,o.GoverningRows)).ToList();rep.Paragraph(s.Name+"  -  "+s.Level+"  ("+F(s.B,"0")+" × "+F(s.D,"0")+" mm, Pt "+F(s.Pt)+" %, "+s.Rows.Count+" rows)",false,true)
    .Table(new[]{"Member","Loc","L/C","Pu (kN)","Mux (kNm)","Muy (kNm)","MuRes","φMcap","Ratio"},top.Select(r=>new[]{r.Member,r.Loc,r.AnalysisLc,F(r.Pu),F(r.Mux),F(r.Muy),F(r.MuRes),F(r.Mcap),F(r.Ratio,"0.000")}),new float[]{12,7,8,12,12,12,12,12,10});}}
  return rep;}
 static string KindName(RcdcKind k){switch(k){case RcdcKind.Summary:return "Column design summary";case RcdcKind.Calculations:return "Column design calculations";case RcdcKind.JointChecks:return "Column-beam joint checks";case RcdcKind.JointFlexure:return "Joint flexure, all combinations";case RcdcKind.AllCombinations:return "Design for all load combinations";}return "Not recognised";}
 /* one design (group + level) */
 static void DesignSection(RichReport rep,RcdcProject p,RcdcDesign d,string no,ColumnReportOptions o){
  string title=no+"  "+(d.Kind=="Wall"?"Wall ":d.Columns.Contains(",")?"Columns ":"Column ")+d.Columns+(d.Wall!=""?" (combined wall "+d.Wall+")":"")+"  -  level "+d.Level;rep.Paragraph(title,false,true);
  double b=d.Number(d.Kind=="Wall"?"Wall B":"Column B"),dd=d.Number(d.Kind=="Wall"?"Wall D":"Column D");string main=d.Value("Reinforcement Provided");
  var grp=p.GroupFor(d.Columns);var srow=grp==null?null:grp.Rows.FirstOrDefault();string size=!double.IsNaN(b)&&!double.IsNaN(dd)?F(b,"0")+" X "+F(dd,"0"):srow!=null?srow.Size:"";
  var sd=SectionData.From(size,main!=""?main:srow!=null?srow.Main:"",srow!=null?srow.Links:"",d);
  var links=LinkTable(d);double mres=d.Number("MRes"),mcap=d.Number("( φ ) MCap"),ratio=Rcdc.Num(d.Value("Capacity Ratio value"));if(double.IsNaN(ratio)&&mcap>0)ratio=mres/mcap;
  var kv=new List<string[]>();Action<string,string> add=(k,v)=>{if(!string.IsNullOrWhiteSpace(v))kv.Add(new[]{k,v});};
  add("Frame type",d.Value("Frame Type"));add("Type of frame",d.Value("Type of Frame"));add("f'c",d.Value("Grade Of Concrete (f'c)"));add("fy (main / shear)",(d.Value("Grade Of Steel (Main)")+" / "+d.Value("Grade Of Steel (Shear)")).Trim(' ','/'));
  add("Section B × D",size+" mm");add("Clear cover",d.Value("Clear Cover, Cc")!=""?d.Value("Clear Cover, Cc"):d.Value("Clear Cover"));add("Clear height lux / luy",(d.Value("Clear Floor Height @ lux")+" / "+d.Value("Clear Floor Height @ luy")).Trim(' ','/'));
  add("Critical combination",d.Value("Load Combination"));add("Critical location",d.Value("Critical Location"));add("Pu, Mux, Muy (design)",(d.Value("Pu")+", "+d.Value("Mux")+", "+d.Value("Muy")).Trim(' ',','));
  add("Reinforcement provided",main+(d.Value("Pt Calculated")!=""?"  (Pt "+d.Value("Pt Calculated")+" %)":""));add("Links provided",d.Value("Provided Links"));rep.KeyValues(kv);
  var set=p.CombSetFor(d);
  rep.Figure(170,(g,r)=>{DrawSection(g,new RectangleF(r.X,r.Y,r.Width*0.36f,r.Height),sd);DrawElevation(g,new RectangleF(r.X+r.Width*0.36f,r.Y,r.Width*0.26f,r.Height),d,links);DrawChecks(g,new RectangleF(r.X+r.Width*0.63f,r.Y+8,r.Width*0.36f,r.Height-16),Checks(d,ratio));},
   "Section (to scale), column elevation with the confinement zones and link spacing, and the design checks (bar = demand / capacity).");
  if(set!=null&&set.Rows.Count>0)rep.Figure(190,(g,r)=>DrawPm(g,r,set,d),"P-M points of all "+set.Rows.Count+" combination rows ("+set.Name+", "+set.Level+"): demand MuRes (dots) and the capacity φMcap at the same Pu (rings); red = governing.");
  if(!double.IsNaN(mres)&&!double.IsNaN(mcap))rep.Check("Biaxial bending - interaction (discrete action)","NSCP 2015 422.4 / RCDC",new[]{"Load angle = tan⁻¹(Muy / Mux) = "+d.Value("Load Angle value"),"Neutral axis angle β = "+d.Value("Corresponding NA angle ( β )"),"MRes = "+d.Value("MRes")+", φMcap = "+d.Value("( φ ) MCap")},"Capacity ratio = MRes / φMcap",mres,mcap,"kNm",!(ratio>1));
  double pu=Rcdc.Num(PhiRow(d,"Pu")),pn=d.Number("φ Pn, Max");if(!double.IsNaN(pu)&&!double.IsNaN(pn))rep.Check("Maximum axial strength","NSCP 2015 422.4.2.1",new[]{"Critical combination "+PhiRow(d,"Critical Analysis Load Combination")+", Pt = "+PhiRow(d,"Pt Calculated")+" %"},"Pu ≤ φPn,max",pu,pn,"kN",pu<=pn);
  if(o.Steps){rep.Paragraph("Calculation steps (RCDC)",false,true);Steps(rep,d.Tables);}}
 /* the value of a row inside the "Φ Pn, Max Check" block (Pu and the combination are repeated elsewhere) */
 static string PhiRow(RcdcDesign d,string label){foreach(var t in d.Tables){bool inBlock=false;foreach(var r in t.Rows){string c0=r.Length>0?r[0]:"";if(c0.StartsWith("Φ Pn, Max Check")||c0.StartsWith("φ Pn, Max Check")){inBlock=true;continue;}
    if(inBlock&&r.Length>=3&&c0==label)return r[2];if(inBlock&&r.Length==1&&c0!=""&&!c0.StartsWith("Φ"))inBlock=false;}}return "";}
 /* "Table For Links": required (normal, shear, ductile) and provided (normal zone, ductile zone) link bar and spacing */
 sealed class Links {public string BarNormal="",BarDuctile="",SNormal="",SDuctile="",SReqNormal="",SReqDuctile="";public double Zone;}
 static Links LinkTable(RcdcDesign d){var l=new Links();foreach(var t in d.Tables)foreach(var r in t.Rows){if(r.Length>=6&&r[0]=="Link Rebar Number"){l.BarNormal=r[4];l.BarDuctile=r[5];}if(r.Length>=6&&r[0]=="Spacing"){l.SReqNormal=r[1];l.SReqDuctile=r[3];l.SNormal=r[4];l.SDuctile=r[5];}if(r.Length>=3&&r[0]=="Zone length")l.Zone=Rcdc.Num(r[2]);}return l;}
 sealed class CheckBar {public string Name;public double Demand,Capacity;public bool Lower;/* demand must not be below capacity (provided ≥ required shown as required / provided) */}
 static List<CheckBar> Checks(RcdcDesign d,double ratio){var list=new List<CheckBar>();
  double mres=d.Number("MRes"),mcap=d.Number("( φ ) MCap");if(mcap>0)list.Add(new CheckBar{Name="MRes / φMcap",Demand=mres,Capacity=mcap});
  double pu=Rcdc.Num(PhiRow(d,"Pu")),pn=d.Number("φ Pn, Max");if(pn>0&&!double.IsNaN(pu))list.Add(new CheckBar{Name="Pu / φPn,max",Demand=pu,Capacity=pn});
  double ashD=d.Number("AshD (Max (AshD1, AshD2))"),ashDp=d.Number("AshD Provided");if(ashDp>0)list.Add(new CheckBar{Name="Ash req / prov (D)",Demand=ashD,Capacity=ashDp});
  double ashB=d.Number("AshB (Max (AshB1, AshB2))"),ashBp=d.Number("AshB Provided");if(ashBp>0)list.Add(new CheckBar{Name="Ash req / prov (B)",Demand=ashB,Capacity=ashBp});
  double avs=d.Number("Av/s min"),avp=d.Number("Av/s provided along D");if(avp>0&&!double.IsNaN(avs))list.Add(new CheckBar{Name="Av/s min / prov",Demand=avs,Capacity=avp});
  double ptMin=d.Number("Minimum Pt required"),pt=d.Number("Pt Calculated");if(pt>0&&!double.IsNaN(ptMin))list.Add(new CheckBar{Name="Pt min / Pt",Demand=ptMin,Capacity=pt});
  double q=d.Number("Q");if(!double.IsNaN(q))list.Add(new CheckBar{Name="Q / 0.05 (sway)",Demand=q,Capacity=0.05});
  return list;}
 /* every RCDC row of a design in order: "label = value unit" rows as item tables, grids as tables, single texts as headings / notes */
 internal static void Steps(RichReport rep,IEnumerable<RcdcTable> tables){var kv=new List<string[]>();var grid=new List<string[]>();
  Action flushKv=()=>{if(kv.Count>0)rep.Table(new[]{"Item","Value"},kv.ToList(),new float[]{56,44});kv.Clear();};
  Action flushGrid=()=>{if(grid.Count>0){int n=grid.Max(r=>r.Length);var rows=grid.Select(r=>{var x=new string[n];for(int i=0;i<n;i++)x[i]=i<r.Length?r[i]:"";return x;}).ToList();
    var head=rows[0];int skip=1;/* a second header row (units / sub headings) joins the first */if(rows.Count>2&&rows[1].Count(c=>c!="")>=2&&rows[1].All(c=>c==""||!Regex.IsMatch(c,@"^-?\d")||c.Length<3&&Regex.IsMatch(c,@"^[A-Z]$"))){head=rows[0].Select((c,i)=>(c+" "+rows[1][i]).Trim()).ToArray();skip=2;}
    if(n>12){/* wide grids: cut into two tables of the leading column + the rest */int half=(n+1)/2;rep.Table(head.Take(half).ToArray(),rows.Skip(skip).Select(r=>r.Take(half).ToArray()),Enumerable.Repeat(1f,half).ToArray());rep.Table(new[]{head[0]}.Concat(head.Skip(half)).ToArray(),rows.Skip(skip).Select(r=>new[]{r[0]}.Concat(r.Skip(half)).ToArray()),Enumerable.Repeat(1f,n-half+1).ToArray());}
    else rep.Table(head,rows.Skip(skip),rows[0].Select((c,i)=>i==0?2.2f:1f).ToArray());}grid.Clear();};
  foreach(var t in tables)foreach(var r0 in t.Rows){var r=r0.Select(c=>c??"").ToArray();var filled=r.Where(c=>c!="").ToList();if(filled.Count==0)continue;
   bool op=r.Length>=3&&(r[1]=="="||r[1]==":"||r[1]==">="||r[1]=="<=");
   if(op&&grid.Count==0){string label=r[0]==""?"  ":r[0];string val=(r[1]==">="||r[1]=="<="?r[1]+" ":"")+string.Join(" ",r.Skip(2).Take(2).Where(c=>c!=""));kv.Add(new[]{label,val});
    if(r.Length>=6&&(r[4]=="="||r[4]==":"))kv.Add(new[]{r[3],r[5]});continue;}
   if(filled.Count>=3||grid.Count>0&&filled.Count>=2){flushKv();grid.Add(r);continue;}
   flushKv();flushGrid();string text=string.Join("  ",filled);bool head=filled.Count==1&&text.Length<70&&!Regex.IsMatch(text,@"[<>]|Hence|shall|Since|Note");rep.Paragraph(text,!head,head);}
  flushKv();flushGrid();}
 static void JointSection(RichReport rep,RcdcJoint j,string no,ColumnReportOptions o){
  rep.Paragraph(no+"  Joint of column "+j.Column+" at level "+j.Level+"  (column below "+j.Below+" "+j.SizeBelow+", above "+j.Above+" "+j.SizeAbove+")",false,true);
  rep.Figure(150,(g,r)=>{DrawJointPlan(g,new RectangleF(r.X,r.Y,r.Width*0.48f,r.Height),j);DrawChecks(g,new RectangleF(r.X+r.Width*0.5f,r.Y+10,r.Width*0.48f,r.Height-20),JointChecks(j));},"Plan of the beams framing into the joint (angle from the column Ly axis; top / bottom moment capacities in kNm) and the joint checks.");
  if(j.Beams.Count>0)rep.Table(new[]{"Beam (mm)","Angle (°)","Side","Mu cap top (kNm)","Mu cap bottom (kNm)"},j.Beams.Select(b=>new[]{b.Size,F(b.Angle,"0"),b.Location,F(b.TopCap),F(b.BotCap)}),new float[]{20,14,14,26,26});
  rep.Table(new[]{"Direction","ΣMnb (kNm)","ΣMnc (kNm)","ΣMnc / ΣMnb","Required","Critical combination"},new[]{new[]{"Along D",F(j.MnbD),F(j.MncD),F(j.RatioD),"≥ 1.2",j.GoverningD},new[]{"Along B",F(j.MnbB),F(j.MncB),F(j.RatioB),"≥ 1.2",j.GoverningB}},new float[]{10,11,11,11,9,48});
  if(j.Shear.Count>0)rep.Table(new[]{"Dir.","Condition","As total (mm²)","T + C (kN)","V col (kN)","Vj (kN)","Aj (mm²)","φVn (kN)","Vj/φVn",""},j.Shear.Select(s=>new[]{s.Direction,s.Condition,F(s.Ast),F(s.VReinf),F(s.Vcol),F(s.Vj),F(s.Aj,"0"),F(s.PhiVn),F(s.PhiVn>0?s.Vj/s.PhiVn:double.NaN,"0.00"),s.Check}),new float[]{6,22,10,9,9,9,10,9,8,6});
  if(o.JointCombos&&j.Flexure.Count>0)rep.Table(new[]{"L/C","Pu top (kN)","Pu bot (kN)","Mnc D top+bot (kNm)","Mnc/Mnb D","Mnc B top+bot (kNm)","Mnc/Mnb B"},j.Flexure.Select(x=>new[]{x.Lc,F(x.PuTop),F(x.PuBot),F(x.MncTopD)+" + "+F(x.MncBotD)+" = "+F(x.MncD),F(x.RatioD),F(x.MncTopB)+" + "+F(x.MncBotB)+" = "+F(x.MncB),F(x.RatioB)}),new float[]{6,10,10,26,9,26,9},x=>Rcdc.Num(x[4])<1.2||Rcdc.Num(x[6])<1.2?Color.FromArgb(255,230,226):(Color?)null);}
 static List<CheckBar> JointChecks(RcdcJoint j){var l=new List<CheckBar>();
  double fd=j.Flexure.Count>0?j.Flexure.Select(x=>x.RatioD).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioD).Min():j.RatioD,fb=j.Flexure.Count>0?j.Flexure.Select(x=>x.RatioB).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioB).Min():j.RatioB;
  if(!double.IsNaN(fd))l.Add(new CheckBar{Name="1.2 ΣMnb / ΣMnc (D)",Demand=1.2,Capacity=fd});if(!double.IsNaN(fb))l.Add(new CheckBar{Name="1.2 ΣMnb / ΣMnc (B)",Demand=1.2,Capacity=fb});
  foreach(var dir in new[]{"D","B"}){var s=j.Shear.Where(x=>x.Direction==dir&&x.PhiVn>0).OrderByDescending(x=>x.Vj/x.PhiVn).FirstOrDefault();if(s!=null)l.Add(new CheckBar{Name="Vj / φVn ("+dir+")",Demand=s.Vj,Capacity=s.PhiVn});}return l;}
 /* ---- drawings ---- */
 internal sealed class SectionData {public double B,D,Cover=40,TieDia=10;public List<double> Bars=new List<double>();public int AlongB,AlongD;public string Main="",Links="";
  internal static SectionData From(string size,string main,string links,RcdcDesign d){var s=new SectionData{B=Rcdc.Size(size,0),D=Rcdc.Size(size,1),Main=main??"",Links=links??""};
   if(d!=null){double c=d.Number("Clear Cover, Cc");if(double.IsNaN(c))c=d.Number("Clear Cover");if(!double.IsNaN(c))s.Cover=c;double t=d.Number("Provided Diameter of link");if(t>0)s.TieDia=t;
    /* RCDC counts the bars "along D" with the core width bc1 (across B) and "along B" with dc1 (across D): the bars of the faces that run along
       the D side are the "along B" count (500 x 650 with 16 bars: 6 on each 650 face, 4 on each 500 face) */
    double nd=d.Number("No of bars along D"),nb=d.Number("No of bars along B");if(nd>=2)s.AlongB=(int)nd;if(nb>=2)s.AlongD=(int)nb;}
   var m=Regex.Match(s.Links,@"#(\d+)");if(m.Success&&(d==null||d.Number("Provided Diameter of link")<=0))s.TieDia=double.Parse(m.Groups[1].Value,Ci);
   foreach(var g in Rcdc.Bars(s.Main))for(int i=0;i<g.Key;i++)s.Bars.Add(g.Value);return s;}}
 /* bar positions around the core: corners first, then the faces (B faces with AlongB bars each, D faces with AlongD) */
 static List<PointF> BarPoints(SectionData s,out bool wall){var pts=new List<PointF>();int n=s.Bars.Count;wall=s.D>4*s.B||s.B>4*s.D;if(n==0||double.IsNaN(s.B)||double.IsNaN(s.D))return pts;
  double dia=s.Bars.Max(),inset=s.Cover+s.TieDia+dia/2;double x0=inset,x1=s.B-inset,y0=inset,y1=s.D-inset;
  if(wall){/* two curtains along the long side */bool longD=s.D>s.B;int per=(n+1)/2;for(int i=0;i<n;i++){int k=i%per;bool second=i>=per;double t=per<2?0.5:(double)k/(per-1);pts.Add(longD?new PointF((float)(second?x1:x0),(float)(y0+t*(y1-y0))):new PointF((float)(x0+t*(x1-x0)),(float)(second?y1:y0)));}return pts;}
  int nb=s.AlongB,nd=s.AlongD;if(nb<2||nd<2||2*nb+2*nd-4!=n){/* split by the side lengths */int faces=Math.Max(0,n-4);double ratio=s.B/(s.B+s.D);int eb=(int)Math.Round(faces/2.0*ratio);int ed=faces/2-eb;nb=eb+2;nd=ed+2;if(2*nb+2*nd-4<n)nd+=1;}
  Action<int,Func<double,PointF>> face=(count,at)=>{for(int i=1;i<count-1;i++)pts.Add(at((double)i/(count-1)));};
  pts.Add(new PointF((float)x0,(float)y0));pts.Add(new PointF((float)x1,(float)y0));pts.Add(new PointF((float)x1,(float)y1));pts.Add(new PointF((float)x0,(float)y1));
  face(nb,t=>new PointF((float)(x0+t*(x1-x0)),(float)y0));face(nb,t=>new PointF((float)(x0+t*(x1-x0)),(float)y1));face(nd,t=>new PointF((float)x0,(float)(y0+t*(y1-y0))));face(nd,t=>new PointF((float)x1,(float)(y0+t*(y1-y0))));
  while(pts.Count>n)pts.RemoveAt(pts.Count-1);return pts;}
 internal static void DrawSection(Graphics g,RectangleF r,SectionData s){if(double.IsNaN(s.B)||double.IsNaN(s.D)||s.B<=0||s.D<=0){T(g,"Section not read",r.X+8,r.Y+8,r.Width-16,14);return;}
  /* the long side is drawn across; a wall too long for the figure is drawn with its two ends and a break in the middle (bars at their real places) */
  bool rotate=s.D>s.B*1.6;double L=rotate?s.D:s.B,t=rotate?s.B:s.D;float avW=r.Width-60,avH=r.Height-50;float sc=(float)Math.Min(avW/L,avH/t);
  bool broken=false;double end=L;const float gap=16;if(t*sc<26&&L/t>5){sc=(float)Math.Min(avH/t,Math.Max(26/t,avW/L));if(L*sc>avW){broken=true;end=(avW-gap)/2/sc;}}
  float drawnL=broken?avW:(float)(L*sc);float ox=r.X+(r.Width-drawnL)/2+4,oy=r.Y+18+(avH+14-(float)t*sc)/2;
  Func<double,float> U=u=>!broken?ox+(float)u*sc:u<=end?ox+(float)u*sc:ox+(float)end*sc+gap+(float)(u-(L-end))*sc;
  Func<double,bool> shown=u=>!broken||u<=end||u>=L-end;
  /* section coordinates (x along B, y along D) to the page */
  Func<double,double,PointF> P=(x,y)=>{double u=rotate?y:x,v=rotate?x:y;return new PointF(U(u),oy+(float)v*sc);};
  Action<double,double,Brush,Pen> band=(v0,v1,fill,pen)=>{var segs=broken?new[]{new[]{0,end},new[]{L-end,L}}:new[]{new[]{0,L}};foreach(var sg in segs){float x0=U(sg[0]),x1=U(sg[1]);var rr=RectangleF.FromLTRB(x0,oy+(float)v0*sc,x1,oy+(float)v1*sc);if(fill!=null)g.FillRectangle(fill,rr);}};
  using(var fill=new SolidBrush(Color.FromArgb(236,238,241)))band(0,t,fill,null);
  using(var pen=new Pen(Ink,1.2f)){float top=oy,bot=oy+(float)t*sc;if(!broken)g.DrawRectangle(pen,U(0),top,(float)L*sc,bot-top);
   else{float a=U(end),b=U(L-end);g.DrawLine(pen,U(0),top,a,top);g.DrawLine(pen,U(0),bot,a,bot);g.DrawLine(pen,b,top,U(L),top);g.DrawLine(pen,b,bot,U(L),bot);g.DrawLine(pen,U(0),top,U(0),bot);g.DrawLine(pen,U(L),top,U(L),bot);
    using(var brk=new Pen(Color.FromArgb(90,98,110),0.8f))foreach(var x in new[]{a,b}){float h=bot-top;g.DrawLines(brk,new[]{new PointF(x,top-4),new PointF(x,top+h*0.35f),new PointF(x-3,top+h*0.45f),new PointF(x+3,top+h*0.55f),new PointF(x,top+h*0.65f),new PointF(x,bot+4)});}}}
  double ti=s.Cover+s.TieDia/2;using(var pen=new Pen(Color.FromArgb(40,110,160),Math.Max(0.8f,(float)s.TieDia*sc))){float v0=oy+(float)ti*sc,v1=oy+(float)(t-ti)*sc;
   if(!broken)g.DrawRectangle(pen,U(ti),v0,U(L-ti)-U(ti),v1-v0);else{g.DrawLine(pen,U(ti),v0,U(end),v0);g.DrawLine(pen,U(ti),v1,U(end),v1);g.DrawLine(pen,U(L-end),v0,U(L-ti),v0);g.DrawLine(pen,U(L-end),v1,U(L-ti),v1);g.DrawLine(pen,U(ti),v0,U(ti),v1);g.DrawLine(pen,U(L-ti),v0,U(L-ti),v1);}}
  bool wall;var pts=BarPoints(s,out wall);var big=s.Bars.OrderByDescending(x=>x).ToList();int hidden=0;
  for(int i=0;i<pts.Count;i++){double dia;if(wall)dia=s.Bars[Math.Min(s.Bars.Count-1,i)];else if(i<4)dia=big[Math.Min(i,big.Count-1)];else{var rest=big.Skip(4).ToList();dia=rest.Count>0?rest[Math.Min(rest.Count-1,i-4)]:big[0];}
   double u=rotate?pts[i].Y:pts[i].X;if(!shown(u)){hidden++;continue;}var q=P(pts[i].X,pts[i].Y);float rr=Math.Max(1.4f,(float)dia*sc/2);using(var b=new SolidBrush(Color.FromArgb(150,40,40)))g.FillEllipse(b,q.X-rr,q.Y-rr,2*rr,2*rr);}
  T(g,(rotate?"D":"B")+" = "+F(L,"0")+(broken?" (drawn with a break)":""),ox,oy-13,drawnL,12,7,false,Ink);T(g,(rotate?"B":"D")+" = "+F(t,"0"),U(L)+3,oy+(float)t*sc/2-6,60,12,7,false,Ink);
  T(g,s.Main+(s.Links!=""?"  ·  links "+s.Links:"")+"  ·  cover "+F(s.Cover,"0")+(hidden>0?"  ·  "+hidden+" bars in the break":""),r.X+4,r.Bottom-14,r.Width-8,12,7,false,Color.FromArgb(90,98,110));}
 /* column elevation: clear height, confinement zones lo at both ends with their spacing, the middle spacing */
 static void DrawElevation(Graphics g,RectangleF r,RcdcDesign d,Links l){double h=d.Number("Clear Floor Height @ lux");if(double.IsNaN(h)||h<=0)h=d.Number("Clear Floor Height @ D");if(double.IsNaN(h)||h<=0)h=3000;double zone=l.Zone>0?l.Zone:Math.Max(450,h/6);
  float top=r.Y+16,bot=r.Bottom-22,x=r.X+r.Width*0.32f,w=Math.Min(34,r.Width*0.22f);using(var fill=new SolidBrush(Color.FromArgb(236,238,241)))g.FillRectangle(fill,x,top,w,bot-top);
  using(var slab=new SolidBrush(Color.FromArgb(200,206,214))){g.FillRectangle(slab,x-22,top-8,w+44,8);g.FillRectangle(slab,x-22,bot,w+44,8);}
  using(var pen=new Pen(Ink))g.DrawRectangle(pen,x,top,w,bot-top);float zh=(float)Math.Min(0.45,zone/h)*(bot-top);
  double sd=Rcdc.Num(l.SDuctile),sn=Rcdc.Num(l.SNormal);Action<float,float,double,Color> ties=(y0,y1,s,c)=>{if(double.IsNaN(s)||s<=0)return;float step=(float)(s/h)*(bot-top);if(step<1.6f)step=1.6f;using(var pen=new Pen(c,0.8f))for(float y=y0+step/2;y<y1;y+=step)g.DrawLine(pen,x+2,y,x+w-2,y);};
  var dark=Color.FromArgb(40,110,160);ties(top,top+zh,sd>0?sd:sn,dark);ties(bot-zh,bot,sd>0?sd:sn,dark);ties(top+zh,bot-zh,sn,Color.FromArgb(120,160,190));
  using(var pen=new Pen(Color.FromArgb(214,140,24)){DashStyle=DashStyle.Dash}){g.DrawLine(pen,x-6,top+zh,x+w+6,top+zh);g.DrawLine(pen,x-6,bot-zh,x+w+6,bot-zh);}
  float tx=x+w+6,tw=r.Right-tx-2;T(g,"lo = "+F(zone,"0"),tx,top+2,tw,11);T(g,(l.BarDuctile!=""?"#"+l.BarDuctile:"")+" @ "+(l.SDuctile!=""&&l.SDuctile!="---"?l.SDuctile:l.SNormal),tx,top+12,tw,11);
  T(g,(l.BarNormal!=""?"#"+l.BarNormal:"")+" @ "+l.SNormal,tx,(top+bot)/2-6,tw,11);T(g,"lo = "+F(zone,"0"),tx,bot-24,tw,11);T(g,"@ "+(l.SDuctile!=""&&l.SDuctile!="---"?l.SDuctile:l.SNormal),tx,bot-13,tw,11);
  T(g,"clear h = "+F(h,"0"),r.X+2,(top+bot)/2-6,x-r.X-4,22);T(g,"Column elevation",r.X,r.Bottom-14,r.Width,12,7,true);}
 static void DrawChecks(Graphics g,RectangleF r,List<CheckBar> checks){if(checks.Count==0){T(g,"No checks read.",r.X,r.Y,r.Width,12);return;}
  float row=Math.Min(22,r.Height/checks.Count),lw=r.Width*0.42f,bw=r.Width-lw-46;
  for(int i=0;i<checks.Count;i++){var c=checks[i];float y=r.Y+i*row;double ratio=c.Capacity>0?Math.Abs(c.Demand)/c.Capacity:double.NaN;
   T(g,c.Name,r.X,y+3,lw-4,12);using(var bg=new SolidBrush(Color.FromArgb(232,236,241)))g.FillRectangle(bg,r.X+lw,y+4,bw,row-9);
   float fw=(float)Math.Min(1.25,double.IsNaN(ratio)?0:ratio)/1.25f*bw;using(var b=new SolidBrush(RatioColor(ratio)))g.FillRectangle(b,r.X+lw,y+4,fw,row-9);
   float one=r.X+lw+bw/1.25f;using(var pen=new Pen(Ink){DashStyle=DashStyle.Dot})g.DrawLine(pen,one,y+2,one,y+row-3);T(g,F(ratio,"0.00"),r.X+lw+bw+4,y+3,42,12,7,true,RatioColor(ratio));}}
 static void DrawRatioLevels(Graphics g,RectangleF r,List<KeyValuePair<string,double>> rows){if(rows.Count==0)return;float row=Math.Min(22,(r.Height-14)/rows.Count),lw=58,bw=r.Width-lw-40;
  T(g,"Interaction ratio by level",r.X,r.Y,r.Width,12,7,true);for(int i=0;i<rows.Count;i++){float y=r.Y+14+(rows.Count-1-i)*row;double v=rows[i].Value;T(g,rows[i].Key,r.X,y+3,lw,12);
   using(var bg=new SolidBrush(Color.FromArgb(232,236,241)))g.FillRectangle(bg,r.X+lw,y+3,bw,row-7);using(var b=new SolidBrush(RatioColor(v)))g.FillRectangle(b,r.X+lw,y+3,(float)Math.Min(1.25,double.IsNaN(v)?0:v)/1.25f*bw,row-7);
   T(g,F(v,"0.00"),r.X+lw+bw+4,y+3,36,12,7,true,RatioColor(v));}
  float one=r.X+lw+bw/1.25f;using(var pen=new Pen(Ink){DashStyle=DashStyle.Dot})g.DrawLine(pen,one,r.Y+12,one,r.Y+14+rows.Count*row);}
 static void DrawOverview(Graphics g,RectangleF r,List<RcdcGroup> groups){var rows=new List<KeyValuePair<string,double>>();foreach(var gr in groups){string n=gr.Columns.Split(',')[0]+(gr.Columns.Contains(",")?" +"+(gr.Columns.Split(',').Length-1):"");if(gr.Wall!="")n=gr.Wall+" "+n;foreach(var x in gr.Rows)rows.Add(new KeyValuePair<string,double>(n+"  "+x.Level,x.Ratio));}
  if(rows.Count==0)return;float row=Math.Min(14,(r.Height-24)/rows.Count),lw=110,bw=r.Width-lw-50;
  for(int i=0;i<rows.Count;i++){float y=r.Y+8+i*row;double v=rows[i].Value;T(g,rows[i].Key,r.X+6,y,lw,row);using(var b=new SolidBrush(RatioColor(v)))g.FillRectangle(b,r.X+lw+6,y+1.5f,(float)Math.Min(1.25,double.IsNaN(v)?0:v)/1.25f*bw,Math.Max(2,row-3));T(g,F(v,"0.00"),r.X+lw+bw+10,y,40,row);}
  float one=r.X+lw+6+bw/1.25f;using(var pen=new Pen(Bad){DashStyle=DashStyle.Dash})g.DrawLine(pen,one,r.Y+4,one,r.Y+8+rows.Count*row);T(g,"1.00",one-10,r.Bottom-12,30,10);}
 static void DrawSway(Graphics g,RectangleF r,List<RcdcSway> sway){float colw=r.Width/sway.Count;for(int k=0;k<sway.Count;k++){var s=sway[k];float x=r.X+k*colw+8,w=colw-16;T(g,s.Direction,x,r.Y+4,w,12,7,true);
   double max=Math.Max(0.06,s.Rows.Select(rr=>Rcdc.Num(rr[6])).Where(v=>!double.IsNaN(v)).DefaultIfEmpty(0).Max()*1.1);float lw=76,bw=w-lw-30,row=Math.Min(22,(r.Height-30)/Math.Max(1,s.Rows.Count));
   for(int i=0;i<s.Rows.Count;i++){var rr=s.Rows[s.Rows.Count-1-i];double q=Rcdc.Num(rr[6]);float y=r.Y+20+i*row;T(g,rr[0],x,y+3,lw,12);float fw=(float)((double.IsNaN(q)?0:q)/max)*bw;using(var b=new SolidBrush(q>0.05?Warn:Ok))g.FillRectangle(b,x+lw,y+4,fw,row-8);T(g,F(q,"0.000"),x+lw+fw+3,y+3,30,12);}
   float lim=x+lw+(float)(0.05/max)*bw;using(var pen=new Pen(Bad){DashStyle=DashStyle.Dash})g.DrawLine(pen,lim,r.Y+18,lim,r.Bottom-6);T(g,"0.05",lim-10,r.Bottom-14,30,10);}}
 /* P-M: every row of the design for all combinations, MuRes against Pu, and φMcap at the same Pu as the capacity trace */
 static void DrawPm(Graphics g,RectangleF r,RcdcCombSet s,RcdcDesign d){var rows=s.Rows.Where(x=>!double.IsNaN(x.Pu)&&!double.IsNaN(x.MuRes)).ToList();if(rows.Count==0)return;
  double mmax=rows.Max(x=>Math.Max(Math.Abs(x.MuRes),double.IsNaN(x.Mcap)?0:x.Mcap))*1.1,pmin=Math.Min(0,rows.Min(x=>x.Pu)),pmax=rows.Max(x=>x.Pu);double pad=Math.Max(10,(pmax-pmin)*0.1);pmin-=pad;pmax+=pad;if(mmax<=0)mmax=1;
  var plot=new RectangleF(r.X+52,r.Y+14,r.Width-70,r.Height-40);Func<double,double,PointF> P=(m,pu)=>new PointF(plot.X+(float)(m/mmax)*plot.Width,plot.Bottom-(float)((pu-pmin)/(pmax-pmin))*plot.Height);
  using(var pen=new Pen(Grid)){for(int i=0;i<=5;i++){float x=plot.X+plot.Width*i/5;g.DrawLine(pen,x,plot.Y,x,plot.Bottom);T(g,F(mmax*i/5,"0"),x-20,plot.Bottom+2,40,10);float y=plot.Y+plot.Height*i/5;g.DrawLine(pen,plot.X,y,plot.Right,y);T(g,F(pmax-(pmax-pmin)*i/5,"0"),plot.X-50,y-5,46,10);}}
  using(var pen=new Pen(Ink))g.DrawRectangle(pen,plot.X,plot.Y,plot.Width,plot.Height);var zero=P(0,0);using(var pen=new Pen(Color.Gray){DashStyle=DashStyle.Dash})g.DrawLine(pen,plot.X,zero.Y,plot.Right,zero.Y);
  T(g,"Moment MuRes / φMcap (kNm)",plot.X,r.Bottom-12,plot.Width,10,7,true);T(g,"Pu (kN)",r.X+2,r.Y+2,60,10,7,true);
  var gov=rows.OrderByDescending(x=>x.Ratio).First();
  using(var cap=new Pen(Color.FromArgb(150,120,130,140),0.8f))foreach(var x in rows)if(!double.IsNaN(x.Mcap)){var q=P(x.Mcap,x.Pu);g.DrawEllipse(cap,q.X-1.8f,q.Y-1.8f,3.6f,3.6f);}
  using(var dem=new SolidBrush(Color.FromArgb(170,40,110,160)))foreach(var x in rows){var q=P(Math.Abs(x.MuRes),x.Pu);g.FillEllipse(dem,q.X-1.4f,q.Y-1.4f,2.8f,2.8f);}
  var gq=P(Math.Abs(gov.MuRes),gov.Pu);using(var b=new SolidBrush(Bad))g.FillEllipse(b,gq.X-3,gq.Y-3,6,6);var gc=P(gov.Mcap,gov.Pu);using(var pen=new Pen(Bad,1.2f)){g.DrawEllipse(pen,gc.X-3,gc.Y-3,6,6);g.DrawLine(pen,gq.X,gq.Y,gc.X,gc.Y);}
  T(g,"Governing: member "+gov.Member+" "+gov.Loc+", L/C "+gov.AnalysisLc+": Pu = "+F(gov.Pu)+" kN, MuRes = "+F(gov.MuRes)+", φMcap = "+F(gov.Mcap)+" kNm, ratio "+F(gov.Ratio,"0.000"),plot.X+4,plot.Y+3,plot.Width-8,22,7,true,Bad);}
 static void DrawJointPlan(Graphics g,RectangleF r,RcdcJoint j){float cx=r.X+r.Width/2,cy=r.Y+r.Height/2,cs=28,len=Math.Min(r.Width,r.Height)/2-14;
  foreach(var b in j.Beams){double a=b.Angle*Math.PI/180;float dx=(float)Math.Cos(a),dy=-(float)Math.Sin(a);double bw=Rcdc.Size(b.Size,0);float half=(float)Math.Max(5,Math.Min(10,(double.IsNaN(bw)?300:bw)/40));
   var pts=new[]{new PointF(cx-dy*half,cy+dx*half),new PointF(cx+dx*len-dy*half,cy+dy*len+dx*half),new PointF(cx+dx*len+dy*half,cy+dy*len-dx*half),new PointF(cx+dy*half,cy-dx*half)};
   using(var f=new SolidBrush(Color.FromArgb(214,226,236)))g.FillPolygon(f,pts);using(var pen=new Pen(Color.FromArgb(40,110,160)))g.DrawPolygon(pen,pts);
   float tx=cx+dx*(len*0.62f),ty=cy+dy*(len*0.62f);T(g,b.Size+"  ("+F(b.Angle,"0")+"°)",tx-60,ty-14+(dy>0.5?8:0),120,10,7,true,Ink);T(g,"top "+F(b.TopCap)+" / bot "+F(b.BotCap),tx-60,ty-4+(dy>0.5?8:0),120,10,7,false,Color.FromArgb(90,98,110));}
  using(var f=new SolidBrush(Color.FromArgb(120,128,140)))g.FillRectangle(f,cx-cs/2,cy-cs/2,cs,cs);T(g,j.Column,cx-cs/2,cy-5,cs,10,7,true,Color.White);
  T(g,"Level "+j.Level+"  ·  0° = along D, 90° = along B",r.X+4,r.Bottom-12,r.Width-8,10);}
 static void DrawJointSummary(Graphics g,RectangleF r,List<RcdcJoint> joints){var ratios=new List<double>();var shear=new List<double>();
  foreach(var j in joints){double fd=j.Flexure.Count>0?j.Flexure.Select(x=>Math.Min(double.IsNaN(x.RatioD)?99:x.RatioD,double.IsNaN(x.RatioB)?99:x.RatioB)).Min():Math.Min(double.IsNaN(j.RatioD)?99:j.RatioD,double.IsNaN(j.RatioB)?99:j.RatioB);if(fd<99)ratios.Add(fd);
   double vj=j.Shear.Where(s=>s.PhiVn>0).Select(s=>s.Vj/s.PhiVn).DefaultIfEmpty(double.NaN).Max();if(!double.IsNaN(vj))shear.Add(vj);}
  var left=new RectangleF(r.X+10,r.Y+10,r.Width/2-20,r.Height-20);var right=new RectangleF(r.X+r.Width/2+10,r.Y+10,r.Width/2-20,r.Height-20);
  Histogram(g,left,ratios,new[]{0,1.2,1.5,2,3,5,10},"Smallest ΣMnc / ΣMnb per joint (≥ 1.2)",v=>v<1.2?Bad:Ok);Histogram(g,right,shear,new[]{0,0.25,0.5,0.75,0.9,1.0,2},"Largest Vj / φVn per joint (≤ 1.0)",v=>v>1?Bad:v>0.9?Warn:Ok);}
 static void Histogram(Graphics g,RectangleF r,List<double> values,double[] edges,string title,Func<double,Color> color){T(g,title+"  ("+values.Count+" joints)",r.X,r.Y,r.Width,12,7,true);if(values.Count==0)return;
  int bins=edges.Length;var counts=new int[bins];foreach(var v in values){int k=bins-1;for(int i=0;i+1<edges.Length;i++)if(v>=edges[i]&&v<edges[i+1]){k=i;break;}counts[k]++;}
  int max=Math.Max(1,counts.Max());float row=(r.Height-18)/bins,lw=70,bw=r.Width-lw-30;
  for(int i=0;i<bins;i++){float y=r.Y+16+i*row;string lab=i+1<edges.Length?F(edges[i])+" - "+F(edges[i+1]):"≥ "+F(edges[i]);T(g,lab,r.X,y+2,lw,12);float w=bw*counts[i]/max;using(var b=new SolidBrush(color(edges[i]+1e-9)))g.FillRectangle(b,r.X+lw,y+3,w,row-6);T(g,counts[i].ToString(Ci),r.X+lw+w+3,y+2,28,12);}}
}
}
