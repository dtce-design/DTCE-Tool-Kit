using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* the column report of the Structural Report workspace (owner, 30 November 2026: "GUMAWA NG REPORT NA MAAYOS DETAILED, MAY ILLUSTRATIONS"): the
   STAAD / RCDC column design read from its HTML reports, set out as numbered sections with drawn sections, confinement elevations, P-M plots
   of every load combination, joint plans and check bars. Values are RCDC's; the report reproduces and illustrates them (no approval implied). */
/* owner (30 November 2026, "HINDI MO BA KAYANG PAIKSIIN YUNG PAGE"): compact 7 pt layout, item / value pairs two per row, one figure per design, joint plans
   four per row; the joint flexure of every combination is off by default (its smallest ratio stays in the joint table) */
sealed class ColumnReportOptions {public bool Steps=true,Joints=true,JointCombos=false,Governing=true;public int GoverningRows=5;}
static class ColumnReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(fmt,Ci);}
 static readonly Color Ok=Color.FromArgb(32,128,96),Warn=Color.FromArgb(214,140,24),Bad=Color.FromArgb(192,48,40),Ink=Color.FromArgb(34,40,49),Grid=Color.FromArgb(214,220,228);
 static Color RatioColor(double r){return double.IsNaN(r)?Color.Gray:r>1?Bad:r>0.9?Warn:Ok;}
 static void T(Graphics g,string s,float x,float y,float w,float h,float size=7,bool bold=false,Color? c=null){CalculationDocument.Text(g,s,x,y,w,h,size,bold,c);}
 internal static RichReport Build(RcdcProject p,ColumnReportOptions o){
  MakeMarks(p);var rep=new RichReport("COLUMN DESIGN REPORT (STAAD / RCDC)"){Compact=true};int sec=0;
  /* report flow (owner, 30 November 2026: "MASMAGANDANG PRESENTATION, AT AYUSIN MO YUNG FLOW NG REPORT"): basis, design criteria, summary of results,
     schedule, design by group and level, joints, then the appendices (load combinations, governing cases) */
  bool hasCrit=p.CodeReferences.Count>0||p.Sway.Count>0,hasSched=p.Groups.Count>0,hasDes=p.Designs.Count>0,hasJ=p.Joints.Count>0,hasA=p.Combos.Count>0,hasB=o.Governing&&p.CombSets.Count>0;
  var contents=new List<string[]>();int cn=0;Action<string,string> toc=(t,what)=>contents.Add(new[]{(++cn).ToString(Ci),t,what});
  toc("Project and basis","design code, sources, method");
  if(hasCrit)toc("Design criteria","code references with definitions, materials, sway condition (stability index)");toc("Summary of results","every column group and wall: governing ratio and status; joints");if(hasSched)toc("Column and wall schedule","sections and reinforcement by level range");
  if(hasDes)toc("Design calculations","by column group, then by level: data, checks, P-M diagrams, RCDC steps");if(hasJ)toc("Beam-column joints","strong column - weak beam and joint shear");
  if(hasA)contents.Add(new[]{"A","Load combinations","the factored combinations used"});if(hasB)contents.Add(new[]{"B","Governing cases of all load combinations","largest ratios per group and level"});
  rep.Table(new[]{"No.","Contents","Covers"},contents,new float[]{6,34,60});
  /* 1 basis */
  rep.SideTab("BASIS");rep.Heading(++sec+"  PROJECT AND BASIS").Paragraph("This report sets out the design of the reinforced concrete columns and walls of the structure from the STAAD.Pro analysis and the RCDC column design to NSCP 2015. Every force, capacity and check value is the value RCDC reported in its calculation reports; the section drawings, the P-M interaction diagrams (computed from the section, bars and materials) and the check bars illustrate them.");
  var basis=new List<string[]>();foreach(var k in new[]{"Project Name","Client Name","Engineer Name","Design File","Analysis File","Analysis Last Modified"}){string v;if(p.Header.TryGetValue(k,out v))basis.Add(new[]{k,v});}
  basis.Add(new[]{"Design code",p.Code!=""?p.Code:(p.Designs.Select(d=>d.Value("Design Code")).FirstOrDefault(v=>v!="")??"-")});
  basis.Add(new[]{"Column groups / walls",p.Groups.Count.ToString(Ci)});basis.Add(new[]{"Designs by level",p.Designs.Count.ToString(Ci)});basis.Add(new[]{"Beam-column joints",p.Joints.Count.ToString(Ci)});
  basis.Add(new[]{"Load combinations",p.Combos.Count.ToString(Ci)});Pairs(rep,basis);
  rep.Paragraph("Method: strength design (NSCP 2015 Chapter 4). Each column group is designed for the critical combination of axial force and biaxial bending at each level (interaction, discrete action), with the slenderness of 406.6, the special confinement of 418.7.5 for special moment frames, and the joints of 418.7.3 / 418.8.",true);
  /* 2 design criteria, before the summary (owner, 8 December 2026: "mas mauna yung design criteria kesa sa summary of results") */
  if(hasCrit){rep.SideTab("CRITERIA");rep.Heading(++sec+"  DESIGN CRITERIA");
   var mats=p.Designs.Select(d=>(d.Value("Grade Of Concrete (f'c)")+" / "+d.Value("Grade Of Steel (Main)")+" / "+d.Value("Grade Of Steel (Shear)")).Trim(' ','/')).Where(x=>x!="").Distinct().ToList();
   if(mats.Count>0)rep.Paragraph("Materials (f'c / fy main / fy shear, N/mm²): "+string.Join("; ",mats)+". Clear cover: "+string.Join(", ",p.Designs.Select(d=>d.Value("Clear Cover, Cc")!=""?d.Value("Clear Cover, Cc"):d.Value("Clear Cover")).Where(x=>x!="").Distinct())+".",true);
   if(p.CodeReferences.Count>0)rep.Paragraph(sec+".1  Code references",false,true).Table(new[]{"Element","Definition","NSCP 2015 clause / table"},CodeTerms.Rows(p.CodeReferences),new float[]{38,44,18});
   if(p.Sway.Count>0){rep.Paragraph(sec+".2  Sway condition - stability index",false,true).Paragraph("NSCP 2015 406.6.4.4: a storey is non-sway when Q = ΣPu Δo / (Vus lc) ≤ 0.05.",true).Table(new[]{"Term","Definition"},new[]{new[]{"ΣPu","Total factored vertical load on the storey (kN)"},new[]{"Δo","First-order relative lateral drift between the top and bottom of the storey (mm)"},new[]{"Vus","Factored storey shear (kN)"},new[]{"lc","Storey height, centre to centre of the floors (m)"},new[]{"Q","Stability index; above 0.05 the storey is sway and the column moments are magnified"}},new float[]{18,82});
    foreach(var sw in p.Sway)rep.Table(new[]{sw.Direction+": storey","Comb.","h (m)","ΣP (kN)","Δo (mm)","V (kN)","Q","Condition"},sw.Rows.Select(r=>r.Take(8).ToArray()),new float[]{22,8,8,13,10,12,9,16});
    /* at most SwayRows storeys per figure, so a tall building never runs a figure past the page footer (owner's screenshot: the
       0.05 line and label over the footer); every part keeps the same scale */
    int rows=p.Sway.Max(sw=>sw.Rows.Count),parts=(rows+SwayRows-1)/SwayRows;for(int part=0;part<parts;part++){int from=part*SwayRows,n=Math.Min(SwayRows,rows-from);
     rep.Figure(Math.Max(110,40+n*22),(g,r)=>DrawSway(g,r,p.Sway,from,n),"Stability index Q of each storey and direction against the 0.05 non-sway limit"+(parts>1?" ("+(part+1)+" of "+parts+")":"")+".");}}}
  /* 3 summary of results */
  rep.SideTab("SUMMARY");rep.Heading(++sec+"  SUMMARY OF RESULTS");
  if(p.Groups.Count>0){var sum=p.Groups.Select(g=>{var top=g.Rows.OrderByDescending(x=>x.Ratio).FirstOrDefault();double mx=top==null?double.NaN:top.Ratio;return new[]{Mark(g.Wall,g.Columns),g.Wall!=""?"wall "+g.Wall+", element "+g.Columns:g.Columns.Replace(",",", "),g.FrameType,string.Join(", ",g.Rows.Select(x=>x.Size).Distinct()),string.Join(", ",g.Rows.Select(x=>x.Main).Distinct()),string.Join(", ",g.Rows.Select(x=>x.Links).Distinct()),top==null?"-":top.Level,F(mx,"0.00"),GroupStatus(g)};}).ToList();
   rep.Table(new[]{"Mark","Column no.","Frame","Size (mm)","Main bars","Links","Governing level","Max ratio","Status"},sum,new float[]{8,22,8,9,13,13,10,8,8},x=>x[8]!="OK"?Color.FromArgb(255,230,226):(Color?)null);
   /* the overview in parts of up to 45 rows, 11 pt a row, so the labels never run into each other */
   var parts=new List<List<RcdcGroup>>();var cur=new List<RcdcGroup>();int nrow=0;foreach(var g in p.Groups){if(nrow+g.Rows.Count>45&&cur.Count>0){parts.Add(cur);cur=new List<RcdcGroup>();nrow=0;}cur.Add(g);nrow+=g.Rows.Count;}if(cur.Count>0)parts.Add(cur);
   for(int pi=0;pi<parts.Count;pi++){var part=parts[pi];rep.Figure(24+part.Sum(g=>g.Rows.Count)*11f,(g,r)=>DrawOverview(g,r,part),pi==parts.Count-1?"Interaction ratio of every column group and level range (1.00 = capacity).":null);}}
  if(hasJ){double minR=p.Joints.Select(j=>Math.Min(MinRatio(j,true),MinRatio(j,false))).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(double.NaN).Min(),maxV=p.Joints.SelectMany(j=>j.Shear).Where(x=>x.PhiVn>0).Select(x=>x.Vj/x.PhiVn).DefaultIfEmpty(double.NaN).Max();
   int bad=p.Joints.Count(j=>MinRatio(j,true)<1.2||MinRatio(j,false)<1.2||j.Shear.Any(x=>x.PhiVn>0&&x.Vj>x.PhiVn));
   rep.Paragraph("Beam-column joints: "+p.Joints.Count+" joints; smallest ΣMnc / ΣMnb = "+F(minR)+" (≥ 1.2 required); largest Vj / φVn = "+F(maxV,"0.00")+" (≤ 1.0); "+(bad==0?"all joints satisfy both checks.":bad+" joint(s) need attention (shaded in section "+(3+(hasCrit?1:0)+(hasSched?1:0)+(hasDes?1:0))+")."),false,true);}
  /* schedule */
  if(p.Groups.Count>0){rep.SideTab("SCHEDULE");rep.Heading(++sec+"  COLUMN AND WALL SCHEDULE").Paragraph("Each column group (and each element of a combined wall) with its section, reinforcement and governing design values per level range (RCDC design summary). The section drawings are to scale within each figure.");
   int gi=0;foreach(var g0 in p.Groups){gi++;var grp=g0;var first=grp.Rows.FirstOrDefault();var design=p.Designs.FirstOrDefault(d=>Rcdc.Ids(d.Columns).SetEquals(Rcdc.Ids(grp.Columns)));
    rep.SubTitle(sec+"."+gi+"  "+Mark(grp.Wall,grp.Columns)+"  -  "+(grp.Wall!=""?"combined wall "+grp.Wall+", element ":"columns ")+grp.Columns.Replace(",",", ")+"  (frame type: "+grp.FrameType+")");
    if(first!=null){var sd=SectionData.From(first.Size,first.Main,first.Links,design);rep.Figure(RatioFigureHeight(grp.Rows.Count),(g,r)=>{var left=new RectangleF(r.X,r.Y,r.Width*0.42f,Math.Min(r.Height,118));DrawSection(g,left,sd);DrawRatioLevels(g,new RectangleF(r.X+r.Width*0.44f,r.Y+6,r.Width*0.54f,r.Height-12),grp.Rows.Select(x=>new KeyValuePair<string,double>(x.Level,x.Ratio)).ToList());},
     "Section "+first.Size+" mm, "+first.Main+", links "+first.Links+" (left); interaction ratio of each level range (right).");}
    rep.Table(new[]{"Level","Size (mm)","Material","L/C","P (kN)","Mx (kNm)","My (kNm)","Pt %","Ratio","Main bars","Links"},grp.Rows.Select(x=>new[]{x.Level,x.Size,x.Material,x.AnalysisLc,F(x.P),F(x.Mx),F(x.My),F(x.Pt),F(x.Ratio,"0.00"),x.Main,x.Links}),new float[]{9,9,13,6,8,8,8,5,6,15,13},x=>Rcdc.Num(x[8])>1?Color.FromArgb(255,230,226):(Color?)null);}
   }
  /* designs */
  if(p.Designs.Count>0){/* no forced page break: the heading keeps with what follows it (owner, 7 December 2026, "sayang yung space") */rep.SideTab(Mark(p.Designs[0].Wall,p.Designs[0].Columns)).Heading(++sec+"  DESIGN CALCULATIONS").Paragraph("By column group (or wall element), then by level: the key data, the section with its confinement and the P-M interaction diagrams with every combination, the checks, then the RCDC calculation steps.",true);
   int gi=0;foreach(var grpD in p.Designs.GroupBy(d=>d.Wall+"|"+d.Columns)){gi++;var first=grpD.First();var g0=p.GroupFor(first.Columns);
    /* groups run on with a clear space before each (owner, 30 November 2026: "huwag mong istart sa new page per group ... bago magstart ng new group lagyan mo ng enough space"; supersedes the page per group of v14.0.18); a group title with too little room left starts the next page */if(gi>1)rep.Space();rep.SideTab(Mark(first.Wall,first.Columns));rep.GroupTitle(sec+"."+gi+"  "+Mark(first.Wall,first.Columns)+"\n"+(first.Wall!=""?"Combined wall "+first.Wall+", element "+first.Columns:(first.Columns.Contains(",")?"Columns ":"Column ")+first.Columns.Replace(",",", "))+(g0!=null&&g0.FrameType!=""?"  ·  "+g0.FrameType+" frame":"")+"  ·  "+grpD.Count()+(grpD.Count()==1?" level":" levels"));
    int li=0;foreach(var d in grpD){li++;DesignSection(rep,p,d,sec+"."+gi+"."+li,o);}}}
  /* joints */
  if(p.Joints.Count>0){rep.SideTab("JOINTS");rep.Heading(++sec+"  BEAM-COLUMN JOINTS").Paragraph("NSCP 2015 418.7.3.2: at every joint of a special moment frame ΣMnc ≥ (6/5) ΣMnb (strong column - weak beam); 418.8.4: joint shear Vj ≤ φVn. Mnb = the beam flexural strengths framing into the joint (RCDC), Mnc = the column strengths above and below at the axial force of the critical combination.");
   var rows=p.Joints.Select(j=>{double vj=j.Shear.Count>0?j.Shear.Max(s=>s.PhiVn>0?s.Vj/s.PhiVn:0):double.NaN;double fd=j.Flexure.Count>0?j.Flexure.Where(x=>!double.IsNaN(x.RatioD)).Select(x=>x.RatioD).DefaultIfEmpty(double.NaN).Min():j.RatioD;double fb=j.Flexure.Count>0?j.Flexure.Where(x=>!double.IsNaN(x.RatioB)).Select(x=>x.RatioB).DefaultIfEmpty(double.NaN).Min():j.RatioB;
     bool ok=(double.IsNaN(fd)||fd>=1.2)&&(double.IsNaN(fb)||fb>=1.2)&&(double.IsNaN(vj)||vj<=1);string mk=MarkOf(j.Column);return new[]{j.Column+(mk!=""?" ("+mk+")":""),j.Level,j.SizeBelow+(j.SizeAbove!=""&&j.SizeAbove!=j.SizeBelow?" / "+j.SizeAbove:""),string.Join(", ",j.Beams.GroupBy(b=>b.Size.Replace(" ","")).Select(gb=>(gb.Count()>1?gb.Count()+"×":"")+gb.Key)),F(j.MnbD),F(j.MnbB),F(j.MncD),F(j.MncB),F(fd),F(fb),F(vj,"0.00"),ok?"OK":"Check"};}).ToList();
   rep.WideTable("Joint checks: beams framing in, ΣMnb / ΣMnc, strong column - weak beam ratios and joint shear (A3).",new[]{"Column","Level","Column size","Beams framing in","ΣMnb D (kNm)","ΣMnb B (kNm)","ΣMnc D (kNm)","ΣMnc B (kNm)","ΣMnc / ΣMnb D","ΣMnc / ΣMnb B","Vj / φVn","Result"},rows,new float[]{6,6,9,20,7,7,7,7,8,8,6,6},x=>x[11]!="OK"?Color.FromArgb(255,230,226):(Color?)null);
   rep.Figure(170,(g,r)=>DrawJointSummary(g,r,p.Joints),"Smallest Mnc / Mnb of each joint (≥ 1.2 required, NSCP 418.7.3.2) and largest joint shear ratio Vj / φVn (≤ 1).");
   if(o.Joints){rep.Paragraph("Plans of the joints: the beams framing in (0° = along D) and the smallest ΣMnc / ΣMnb in each direction.",false,true);
    for(int k=0;k<p.Joints.Count;k+=4){var four=p.Joints.Skip(k).Take(4).ToList();rep.Figure(118,(g,r)=>{for(int i=0;i<four.Count;i++)DrawJointPlan(g,new RectangleF(r.X+i*r.Width/4,r.Y,r.Width/4,r.Height),four[i]);});}
    /* joint shear: the governing condition of each direction, one row per joint (Vj = T + C - V col) */
    Func<RcdcJoint,string,RcdcJointShear> gov=(j,dir)=>j.Shear.Where(x=>x.Direction==dir&&x.PhiVn>0).OrderByDescending(x=>x.Vj/x.PhiVn).FirstOrDefault();
    Func<RcdcJointShear,string[]> cells=x=>x==null?new[]{"-","-","-","-"}:new[]{F(x.VReinf),F(x.Vj),F(x.PhiVn),F(x.Vj/x.PhiVn,"0.00")};
    var shear=p.Joints.Where(j=>j.Shear.Count>0).Select(j=>new[]{j.Column,j.Level,F(gov(j,"D")!=null?gov(j,"D").Aj:gov(j,"B")!=null?gov(j,"B").Aj:double.NaN,"0")}.Concat(cells(gov(j,"D"))).Concat(cells(gov(j,"B"))).ToArray()).ToList();
    if(shear.Count>0)rep.Paragraph("Joint shear (NSCP 418.8.4): Vj = T + C - V col of the governing condition (left / right top and bottom bars) along D and along B.",true)
     .Table(new[]{"Column","Level","Aj (mm²)","D: T + C","D: Vj","D: φVn","D: ratio","B: T + C","B: Vj","B: φVn","B: ratio"},shear,new float[]{7,7,9,13,8,8,7,13,8,8,7},x=>Rcdc.Num(x[6])>1||Rcdc.Num(x[10])>1?Color.FromArgb(255,230,226):(Color?)null);}
   if(o.JointCombos){var fl=p.Joints.SelectMany(j=>j.Flexure.Select(x=>new[]{j.Column,j.Level,x.Lc,F(x.PuTop),F(x.PuBot),F(x.MncD),F(x.RatioD),F(x.MncB),F(x.RatioB)})).ToList();
    if(fl.Count>0)rep.Paragraph("Joint flexure for every combination (RCDC): ΣMnc at the axial forces of each combination and ΣMnc / ΣMnb.",false,true).Table(new[]{"Column","Level","L/C","Pu top (kN)","Pu bot (kN)","ΣMnc D","Mnc/Mnb D","ΣMnc B","Mnc/Mnb B"},fl,new float[]{8,8,6,12,12,12,10,12,10},x=>Rcdc.Num(x[6])<1.2||Rcdc.Num(x[8])<1.2?Color.FromArgb(255,230,226):(Color?)null);}}
  if(hasA){rep.SideTab("APPENDIX A");rep.Heading("APPENDIX A  LOAD COMBINATIONS").Paragraph("The factored load combinations of the STAAD analysis used by RCDC (L/C = RCDC number; Analysis = STAAD load case).",true)
   .Table(new[]{"L/C","Analysis","Load definition"},p.Combos.Select(c=>new[]{c.No,c.AnalysisNo,c.Definition}),new float[]{7,10,83});}
  if(o.Governing&&p.CombSets.Count>0){rep.SideTab("APPENDIX B");rep.Heading("APPENDIX B  GOVERNING CASES OF ALL LOAD COMBINATIONS").Paragraph("From RCDC's design for all load combinations: for each column group and level the "+o.GoverningRows+" combinations with the largest capacity ratio MuRes / φMcap (Mcap at the factored axial force of that combination).");
   foreach(var s in p.CombSets){var top=s.Rows.OrderByDescending(r=>r.Ratio).Take(Math.Max(1,o.GoverningRows)).ToList();rep.Paragraph(s.Name+"  -  "+s.Level+"  ("+F(s.B,"0")+" × "+F(s.D,"0")+" mm, Pt "+F(s.Pt)+" %, "+s.Rows.Count+" rows)",false,true)
    .Table(new[]{"Member","Loc","L/C","Pu (kN)","Mux (kNm)","Muy (kNm)","MuRes","φMcap","Ratio"},top.Select(r=>new[]{r.Member,r.Loc,r.AnalysisLc,F(r.Pu),F(r.Mux),F(r.Muy),F(r.MuRes),F(r.Mcap),F(r.Ratio,"0.000")}),new float[]{12,7,8,12,12,12,12,12,10});}}
  return rep;}
 /* group marks (owner, 30 November 2026: "ISUSUMMARIZE MO NA LANG KAYA BY GROUP YUNG COLUMN NO. OR MARK"): column groups CG1, CG2 ... in the order of
    the design summary, combined-wall elements by wall and element (CW1-C2); the columns of each mark are listed once in the summary */
 [ThreadStatic]static Dictionary<string,string> marks;
 internal static string Key(string wall,string columns){return wall+"|"+string.Join(",",Rcdc.Ids(columns).OrderBy(x=>x));}
 /* a name the owner gave a group (owner, 30 November 2026: "iallow palitan yung column group name") replaces the automatic CGn; the automatic
    numbers of the other groups stay as they were */
 internal static void MakeMarks(RcdcProject p){marks=new Dictionary<string,string>();int n=0;
  foreach(var g in p.Groups){string k=Key(g.Wall,g.Columns);if(!marks.ContainsKey(k))marks[k]=g.Wall!=""?g.Wall+"-"+g.Columns:"CG"+(++n);}
  foreach(var d in p.Designs){string k=Key(d.Wall,d.Columns);if(!marks.ContainsKey(k))marks[k]=d.Wall!=""?d.Wall+"-"+d.Columns:"CG"+(++n);}
  foreach(var kv in p.Names)if(marks.ContainsKey(kv.Key)&&!string.IsNullOrWhiteSpace(kv.Value))marks[kv.Key]=kv.Value.Trim();}
 /* the mark of the group a single column belongs to (joints) */
 internal static string MarkOf(string column){if(marks==null)return "";foreach(var kv in marks){var ids=kv.Key.Substring(kv.Key.IndexOf('|')+1).Split(',');if(ids.Contains(column.ToUpperInvariant()))return kv.Value;}return "";}
 internal static string Mark(string wall,string columns){string m;return marks!=null&&marks.TryGetValue(Key(wall,columns),out m)?m:(wall!=""?wall+"-":"")+columns;}
 static double MinRatio(RcdcJoint j,bool d){var v=j.Flexure.Select(x=>d?x.RatioD:x.RatioB).Where(x=>!double.IsNaN(x)).ToList();return v.Count>0?v.Min():d?j.RatioD:j.RatioB;}
 /* the status of a group: NOT OK when a read ratio is over 1; any ratio not read keeps it from OK ("partly read" / "not read") */
 internal const string FinalNotFound="Final design forces not found - first Pu/Mux/Muy shown.";
 internal static string GroupStatus(RcdcGroup g){var rs=g.Rows.Select(x=>x.Ratio).ToList();int nan=rs.Count(double.IsNaN);if(rs.Any(x=>!double.IsNaN(x)&&x>1))return "NOT OK";if(rs.Count==0||nan==rs.Count)return "not read";return nan>0?"partly read":"OK";}
 static string KindName(RcdcKind k){switch(k){case RcdcKind.Summary:return "Column design summary";case RcdcKind.Calculations:return "Column design calculations";case RcdcKind.JointChecks:return "Column-beam joint checks";case RcdcKind.JointFlexure:return "Joint flexure, all combinations";case RcdcKind.AllCombinations:return "Design for all load combinations";}return "Not recognised";}
 /* one design (group + level) */
 static void DesignSection(RichReport rep,RcdcProject p,RcdcDesign d,string no,ColumnReportOptions o){
  /* the group is named in its heading above; each level is a sub-section */string title=no+"  "+Mark(d.Wall,d.Columns)+"  ·  level "+d.Level;rep.SubTitle(title);
  double b=d.Number(d.Kind=="Wall"?"Wall B":"Column B"),dd=d.Number(d.Kind=="Wall"?"Wall D":"Column D");string main=d.Value("Reinforcement Provided");
  var grp=p.GroupFor(d.Columns);var srow=SummaryRow(p,grp,d.Level);string size=!double.IsNaN(b)&&!double.IsNaN(dd)?F(b,"0")+" X "+F(dd,"0"):srow!=null?srow.Size:"";
  var sd=SectionData.From(size,main!=""?main:srow!=null?srow.Main:"",srow!=null?srow.Links:"",d);
  var links=LinkTable(d);double mres=d.Number("MRes"),mcap=d.Number("( φ ) MCap"),ratio=Rcdc.Num(d.Value("Capacity Ratio value"));if(double.IsNaN(ratio)&&mcap>0)ratio=mres/mcap;
  var kv=new List<string[]>();Action<string,string> add=(k,v)=>{if(!string.IsNullOrWhiteSpace(v))kv.Add(new[]{k,v});};
  add("Frame type",d.Value("Frame Type"));add("Type of frame",d.Value("Type of Frame"));add("f'c",d.Value("Grade Of Concrete (f'c)"));add("fy (main / shear)",(d.Value("Grade Of Steel (Main)")+" / "+d.Value("Grade Of Steel (Shear)")).Trim(' ','/'));
  add("Section B × D",size+" mm");add("Clear cover",d.Value("Clear Cover, Cc")!=""?d.Value("Clear Cover, Cc"):d.Value("Clear Cover"));add("Clear height lux / luy",(d.Value("Clear Floor Height @ lux")+" / "+d.Value("Clear Floor Height @ luy")).Trim(' ','/'));
  add("Critical combination",d.Value("Load Combination"));add("Critical location",d.Value("Critical Location"));add(d.HasFinal?"Pu, Mux, Muy (design)":"Pu, Mux, Muy (first in the report)",(d.Final("Pu")+", "+d.Final("Mux")+", "+d.Final("Muy")).Trim(' ',','));
  add("Reinforcement provided",main+(d.Value("Pt Calculated")!=""?"  (Pt "+d.Value("Pt Calculated")+" %)":""));add("Links provided",d.Value("Provided Links"));Pairs(rep,kv);
  if(!d.HasFinal&&d.Value("Pu")!="")rep.Paragraph(FinalNotFound,true);
  var set=p.CombSetFor(d);bool pm=set!=null&&set.Rows.Count>0;
  rep.Figure(210,(g,r)=>{/* the 3D diagram large, the column elevation at its usual width (owner: "YUNG 3D DIAGRAM ANG LAKIHAN, PINATABA MO NAMAN YUNG COLUMN") */DrawSection(g,new RectangleF(r.X,r.Y,r.Width*0.20f,r.Height),sd);DrawElevation(g,new RectangleF(r.X+r.Width*0.205f,r.Y,r.Width*0.195f,r.Height),d,links);
    /* the demand of every combination (RCDC rows) */
    double fc=Rcdc.Num(d.Value("Grade Of Concrete (f'c)")),fy=Rcdc.Num(d.Value("Grade Of Steel (Main)"));if(set!=null){if(!(fc>0))fc=set.Fc;if(!(fy>0))fy=set.Fy;}
    var rows=pm?set.Rows:new List<RcdcCombRow>();var gov=rows.Count>0?rows.OrderByDescending(x=>x.Ratio).First():null;
    if(!pm){double pu0=d.FinalNumber("Pu"),mx0=d.FinalNumber("Mux"),my0=d.FinalNumber("Muy");if(!double.IsNaN(pu0))rows=new List<RcdcCombRow>{new RcdcCombRow{Pu=pu0,Mux=mx0,Muy=my0,Ratio=ratio,Mcap=mcap}};gov=rows.FirstOrDefault();}
    /* one 3D interaction surface in place of the two axis diagrams (owner: "ISANG 3D NA LANG ILAGAY MO, KAPALIT NUNG NAUNA") */
    ColumnInteraction.DrawSurface(g,new RectangleF(r.X+r.Width*0.405f,r.Y+2,r.Width*0.595f,r.Height-4),sd,fc,fy,rows.Select(x=>new[]{x.Pu,double.IsNaN(x.Mux)?0:x.Mux,double.IsNaN(x.Muy)?0:x.Muy,double.IsNaN(x.Mcap)?0:x.Mcap}).ToList(),gov==null?null:new[]{gov.Pu,double.IsNaN(gov.Mux)?0:gov.Mux,double.IsNaN(gov.Muy)?0:gov.Muy},"3D interaction surface: φPn - φMnx - φMny");},
   "Section (hoop with 135° hooks; crossties 135° / 90°, the 90° ends alternating along the height), confinement, 3D interaction surface; dots "+(pm?set.Rows.Count+" combinations":"critical forces")+", red governing");
  /* the checks in one table: demand, capacity, ratio */
  var checks=Checks(d,ratio);if(checks.Count>0)rep.Table(new[]{"Check","Demand","Capacity","Ratio","Result"},checks.Select(c=>{double q=c.Capacity>0?Math.Abs(c.Demand)/c.Capacity:double.NaN;return new[]{CheckName(c.Name),c.Sway?F(c.Demand,"0.000"):F(c.Demand),c.Sway?F(c.Capacity,"0.00"):F(c.Capacity),F(q,"0.000"),CheckResult(c)};}),new float[]{40,12,12,10,26},x=>x[4]=="NOT OK"?Color.FromArgb(255,230,226):(Color?)null);
  if(o.Steps)Steps(rep,d.Tables);}
 static string CheckName(string n){switch(n){case "MRes / φMcap":return "Biaxial bending: MRes / φMcap (load angle, NA angle by RCDC)";case "Pu / φPn,max":return "Axial: Pu / φPn,max (NSCP 422.4.2.1)";case "Ash req / prov (D)":return "Confinement Ash along D (NSCP 418.7.5.4)";case "Ash req / prov (B)":return "Confinement Ash along B (NSCP 418.7.5.4)";case "Av/s min / prov":return "Shear links Av/s min / provided";case "Pt min / Pt":return "Longitudinal steel: Pt min / Pt (NSCP 418.7.4)";case "Q / 0.05 (sway)":return "Stability index Q / 0.05 (NSCP 406.6.4.4.1)";case "Q / 0.05 (sway, D)":return "Stability index Q along D / 0.05 (NSCP 406.6.4.4.1)";case "Q / 0.05 (sway, B)":return "Stability index Q along B / 0.05 (NSCP 406.6.4.4.1)";}return n;}
 /* the result of a check: the stability index is a classification, not a pass / fail (NSCP 406.6.4.4.1: Q <= 0.05 non-sway, else sway, designed
    with the sway moment magnification by RCDC) - never NOT OK and never counted as a failure */
 internal static string CheckResult(CheckBar c){double q=c.Capacity>0?Math.Abs(c.Demand)/c.Capacity:double.NaN;if(c.Sway)return double.IsNaN(q)?"-":q<=1?"Non-sway":"Sway (designed as sway by RCDC)";return double.IsNaN(q)?"not read":q<=1?"OK":"NOT OK";}
 /* item / value pairs two to a row */
 internal static void Pairs(RichReport rep,List<string[]> kv){var rows=new List<string[]>();string[] half=null;foreach(var x in kv){if(x[1].Length>34){half=null;rows.Add(new[]{"\t"+x[0]+": "+x[1]});continue;}if(half!=null){half[2]=x[0];half[3]=x[1];half=null;}else{half=new[]{x[0],x[1],"",""};rows.Add(half);}}if(rows.Count>0)rep.Table(new[]{"Item","Value","Item","Value"},rows,new float[]{20,30,20,30});}
 /* the value of a row inside the "Φ Pn, Max Check" block (Pu and the combination are repeated elsewhere) */
 static string PhiRow(RcdcDesign d,string label){foreach(var t in d.Tables){bool inBlock=false;foreach(var r in t.Rows){string c0=r.Length>0?r[0]:"";if(c0.StartsWith("Φ Pn, Max Check")||c0.StartsWith("φ Pn, Max Check")){inBlock=true;continue;}
    if(inBlock&&r.Length>=3&&c0==label)return r[2];if(inBlock&&r.Length==1&&c0!=""&&!c0.StartsWith("Φ"))inBlock=false;}}return "";}
 /* the Design Summary row of a design's level range: RCDC numbers the levels ("4 TO 14" = levels 4 to 14 of the summary list), the design names
    them ("0 m To 5.1 m"); the row whose top level is the design's top level. One row only: that row; else none (never another level's row). */
 internal static RcdcSummaryRow SummaryRow(RcdcProject p,RcdcGroup grp,string level){if(grp==null||grp.Rows.Count==0)return null;
  var parts=Regex.Split(level??"",@"\s+To\s+",RegexOptions.IgnoreCase);string top=parts[parts.Length-1].Trim();
  foreach(var r in grp.Rows){var m=Regex.Match(r.Level??"",@"(\d+)\s*TO\s*(\d+)",RegexOptions.IgnoreCase);int hi;if(!m.Success||!int.TryParse(m.Groups[2].Value,out hi))continue;
   if(hi>=1&&hi<=p.Levels.Count&&top!=""&&Rcdc.SameLevel(p.Levels[hi-1],top))return r;if(Rcdc.SameLevel(r.Level,level))return r;}
  return grp.Rows.Count==1?grp.Rows[0]:null;}
 /* "Table For Links": required (normal, shear, ductile) and provided (normal zone, ductile zone) link bar and spacing */
 sealed class Links {public string BarNormal="",BarDuctile="",SNormal="",SDuctile="",SReqNormal="",SReqDuctile="";public double Zone;}
 static Links LinkTable(RcdcDesign d){var l=new Links();foreach(var t in d.Tables)foreach(var r in t.Rows){if(r.Length>=6&&r[0]=="Link Rebar Number"){l.BarNormal=r[4];l.BarDuctile=r[5];}if(r.Length>=6&&r[0]=="Spacing"){l.SReqNormal=r[1];l.SReqDuctile=r[3];l.SNormal=r[4];l.SDuctile=r[5];}if(r.Length>=3&&r[0]=="Zone length")l.Zone=Rcdc.Num(r[2]);}return l;}
 internal sealed class CheckBar {public string Name;public double Demand,Capacity;public bool Lower;/* the stability index: sway / non-sway, not a failure */public bool Sway;/* demand must not be below capacity (provided ≥ required shown as required / provided) */}
 internal static List<CheckBar> Checks(RcdcDesign d,double ratio){var list=new List<CheckBar>();
  double mres=d.Number("MRes"),mcap=d.Number("( φ ) MCap");if(mcap>0)list.Add(new CheckBar{Name="MRes / φMcap",Demand=mres,Capacity=mcap});
  double pu=Rcdc.Num(PhiRow(d,"Pu")),pn=d.Number("φ Pn, Max");if(pn>0&&!double.IsNaN(pu))list.Add(new CheckBar{Name="Pu / φPn,max",Demand=pu,Capacity=pn});
  double ashD=d.Number("AshD (Max (AshD1, AshD2))"),ashDp=d.Number("AshD Provided");if(ashDp>0)list.Add(new CheckBar{Name="Ash req / prov (D)",Demand=ashD,Capacity=ashDp});
  double ashB=d.Number("AshB (Max (AshB1, AshB2))"),ashBp=d.Number("AshB Provided");if(ashBp>0)list.Add(new CheckBar{Name="Ash req / prov (B)",Demand=ashB,Capacity=ashBp});
  double avs=Regex.IsMatch(d.Value("Av/s min"),@"^-?\d")?d.Number("Av/s min"):double.NaN,avp=d.Number("Av/s provided along D");if(avp>0&&!double.IsNaN(avs))list.Add(new CheckBar{Name="Av/s min / prov",Demand=avs,Capacity=avp});
  double ptMin=d.Number("Minimum Pt required"),pt=d.Number("Pt Calculated");if(pt>0&&!double.IsNaN(ptMin))list.Add(new CheckBar{Name="Pt min / Pt",Demand=ptMin,Capacity=pt});
  /* the stability index along D and along B (RCDC gives one per direction; the first alone was read before) */
  double qd=d.Q("D"),qb=d.Q("B");if(!double.IsNaN(qd))list.Add(new CheckBar{Name="Q / 0.05 (sway, D)",Demand=qd,Capacity=0.05,Sway=true});if(!double.IsNaN(qb))list.Add(new CheckBar{Name="Q / 0.05 (sway, B)",Demand=qb,Capacity=0.05,Sway=true});
  if(double.IsNaN(qd)&&double.IsNaN(qb)){double q=d.Number("Q");if(!double.IsNaN(q))list.Add(new CheckBar{Name="Q / 0.05 (sway)",Demand=q,Capacity=0.05,Sway=true});}
  return list;}
 /* every RCDC row of a design in order: "label = value unit" rows as item tables, grids as tables, single texts as headings / notes */
 internal static readonly Color HeadRow=Color.FromArgb(232,240,238);
 internal static void Steps(RichReport rep,IEnumerable<RcdcTable> tables){var kv=new List<string[]>();var grid=new List<string[]>();string[] half=null;
  /* one table per run of item / value rows: two pairs a row, long ones on a full plain row, headings as shaded full rows (no header bar per block) */
  int slot=0;
  Action flushKv=()=>{if(kv.Count>0)rep.Sheet(kv.ToList(),new float[]{30,20,30,20});kv.Clear();half=null;};
  /* three item / value pairs to a row */
  Action<string,string> add=(k,v)=>{/* "= value" under a formula row: the result of that formula */if(k.Trim()==""&&kv.Count>0&&kv[kv.Count-1].Length==1&&kv[kv.Count-1][0].StartsWith("\t")&&kv[kv.Count-1][0].Contains("=")){kv[kv.Count-1][0]+=" = "+v;half=null;return;}
   if(k.Trim().Length+v.Length>52||v.Length>26){half=null;kv.Add(new[]{"\t"+(k.Trim()==""?"":k.Trim()+" = ")+v});return;}if(half!=null&&slot<2){half[slot*2]=k;half[slot*2+1]=v;slot++;if(slot==2)half=null;}else{half=new[]{k,v,"",""};slot=1;kv.Add(half);}};
  Action flushGrid=()=>{if(grid.Count>0){int n=grid.Max(r=>r.Length);var rows=grid.Select(r=>{var x=new string[n];for(int i=0;i<n;i++)x[i]=i<r.Length?r[i]:"";return x;}).ToList();
    var head=rows[0];int skip=1;/* a second header row (units / sub headings) joins the first */if(rows.Count>2&&rows[1].Count(c=>c!="")>=2&&rows[1].All(c=>c==""||!Regex.IsMatch(c,@"^-?\d")||c.Length<3&&Regex.IsMatch(c,@"^[A-Z]$"))){head=rows[0].Select((c,i)=>(c+" "+rows[1][i]).Trim()).ToArray();skip=2;}
    /* wide RCDC grids (the beam capacities at the joint: 15 columns, a few rows) stay on the A4 page with narrow wrapping columns instead of
       an A3 page of their own */
    rep.Table(head,rows.Skip(skip),rows[0].Select((c,i)=>i==0?(n>10?1.4f:2.2f):1f).ToArray());}grid.Clear();};
  bool legend=false;string skipping=null;int h1=0,h2=0,lastLevel=1;
  foreach(var t in tables)foreach(var r0 in t.Rows){var r=r0.Select(c=>c??"").ToArray();var filled=r.Where(c=>c!="").ToList();if(filled.Count==0)continue;
   /* blocks already set out elsewhere in the report are not repeated (owner: shorter report): general data and final forces (design summary
      above), beam capacities at the joints (beam-column joints section) */
   string c0=r[0];
   if(skipping!=null){bool end=skipping=="general"?c0.StartsWith("Flexural Design")||c0.StartsWith("Check For"):skipping=="final"?c0.StartsWith("Φ Pn")||c0.StartsWith("φ Pn")||c0.StartsWith("Minimum")||c0.StartsWith("Interaction")||c0.StartsWith("Check For"):
     c0.StartsWith("Design Of")||c0.StartsWith("Table For")||c0.StartsWith("Check For")||c0.StartsWith("Minimum")||c0.StartsWith("Design Summary")||c0.StartsWith("Effective Length");if(!end)continue;skipping=null;}
   /* blocks repeated elsewhere in the report stay out, as before v14.0.28 (owner: "HINDI IBIG SABIHIN NA YUNG MGA DATI NANG NASA REPORT ILAGAY MO") */
   if(c0=="General Data"||c0=="Combined Wall No."){skipping="general";continue;}if(c0=="Final Critical Design Forces"){skipping="final";continue;}
   if(c0=="Beam Capacity At Joint:"){skipping="beams";flushGrid();half=null;kv.Add(new[]{"\vBeam capacities at the joints: see the beam-column joints section."});continue;}
   /* the "Where A = ... B = ... C = ..." notes under the design moment table are kept (owner, 2 December 2026: "ang alam ko may notes itong
      part na ito"; supersedes v14.0.31 leaving them out), as note lines right under the table */
   if(r[0]=="Where"){flushGrid();half=null;legend=true;string rest=string.Join(" ",r.Skip(1).Where(c=>c!=""));kv.Add(new[]{"\vWhere"+(rest!=""?" "+rest:"")+":"});continue;}
   if(legend&&r.Length>=3&&(r[0]=="A"||r[0]=="B"||r[0]=="C")&&r[1]=="="){kv.Add(new[]{"\v"+r[0]+" = "+string.Join(" ",r.Skip(2).Where(c=>c!=""))});continue;}legend=false;
   
   bool op=r.Length>=3&&(r[1]=="="||r[1]==":"||r[1]==">="||r[1]=="<=");
   /* "Av/s min-2 | (blank) | 0.35 x B x 1000 / fyt": a formula row without its "=" */
   if(!op&&grid.Count==0&&r.Length>=3&&r[0]!=""&&r[1]==""&&r[2]!=""&&filled.Count==2&&Regex.IsMatch(r[2],@"[x*/+]")){half=null;kv.Add(new[]{"\t"+r[0]+" = "+r[2]});continue;}
   if(op&&grid.Count==0){flushGridIfAny(grid,flushGrid);string label=r[0]==""?"  ":r[0];string val=(r[1]==">="||r[1]=="<="?r[1]+" ":"")+string.Join(" ",r.Skip(2).Take(2).Where(c=>c!=""));add(label,val);
    if(r.Length>=6&&(r[4]=="="||r[4]==":"))add(r[3],r[5]);continue;}
   if(filled.Count>=3||grid.Count>0&&filled.Count>=2){flushKv();grid.Add(r);continue;}
   flushGrid();string text=string.Join("  ",filled);bool head=filled.Count==1&&text.Length<70&&!Regex.IsMatch(text,@"[<>]|Hence|shall|Since|Note");
   half=null;if(!head){kv.Add(new[]{"\v"+text});continue;}
   /* levels follow the block: a main block is heading 1 (numbered), its parts heading 2 (numbered n.m), named cases heading 3, and a direction
      (Along D / B ...) one level below the heading it sits under, down to heading 4 */
   int lv=HeadingLevel(text);if(lv==4)lv=Math.Min(4,lastLevel+1);else lastLevel=lv;
   /* step blocks lettered A, B, C ... and their parts A.1, A.2 ..., so they are not read as section numbers */string letter=h1>0?Letter(h1):"";string mark=lv==1?"\u0001"+Letter(++h1)+".  "+text:lv==2?"\u0002"+(h1>0?letter+"."+(++h2)+"  ":"")+text:lv==3?"\u0003"+text:"\u0004"+text;if(lv==1)h2=0;kv.Add(new[]{mark});}
  flushKv();flushGrid();}
 /* heading levels in the RCDC steps (owner, 30 November 2026: "HUWAG MO NAMAN PAGPAREPAREHASIN ... HEADING1 HEADING 2 HEADING 3"):
    1 = a main RCDC block, 3 = a direction or case inside it, 2 = the rest */
 static string Letter(int n){string r="";while(n>0){n--;r=(char)('A'+n%26)+r;n/=26;}return r;}
 static int HeadingLevel(string t){if(Regex.IsMatch(t,@"^(Along [BD]\b|For Global|At level|Calculation Along)",RegexOptions.IgnoreCase))return 4;
  if(Regex.IsMatch(t,@"^(Column Is Braced|Wall Is Braced|Slenderness Check along|Critical Case|Normal Links|Ductile Links|Check for Ash|Check For Maximum|Moment Capacity Check|Having maxstress)",RegexOptions.IgnoreCase))return 3;
  if(Regex.IsMatch(t,@"^(Flexural Design|Flexure Design|Check For Stability|Slenderness Check$|Calculation of Design Moment|[ΦφϕØ] ?Pn|Minimum Ast|Interaction Principle|Design Of |Design Summary|Check For Requirement|Minimum Vertical|Special confining|Table For Links|Effective Length Calculation|Shear Links Design|Shear from Beam|Sway Condition|User Defined Effective)",RegexOptions.IgnoreCase))return 1;return 2;}
 static void flushGridIfAny(List<string[]> grid,Action flush){if(grid.Count>0)flush();}
 static List<CheckBar> JointChecks(RcdcJoint j){var l=new List<CheckBar>();
  double fd=j.Flexure.Count>0?j.Flexure.Select(x=>x.RatioD).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioD).Min():j.RatioD,fb=j.Flexure.Count>0?j.Flexure.Select(x=>x.RatioB).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioB).Min():j.RatioB;
  if(!double.IsNaN(fd))l.Add(new CheckBar{Name="1.2 ΣMnb / ΣMnc (D)",Demand=1.2,Capacity=fd});if(!double.IsNaN(fb))l.Add(new CheckBar{Name="1.2 ΣMnb / ΣMnc (B)",Demand=1.2,Capacity=fb});
  foreach(var dir in new[]{"D","B"}){var s=j.Shear.Where(x=>x.Direction==dir&&x.PhiVn>0).OrderByDescending(x=>x.Vj/x.PhiVn).FirstOrDefault();if(s!=null)l.Add(new CheckBar{Name="Vj / φVn ("+dir+")",Demand=s.Vj,Capacity=s.PhiVn});}return l;}
 /* ---- drawings ---- */
 internal sealed class SectionData {public double B,D,Cover=40,TieDia=10;public List<double> Bars=new List<double>();public int AlongB,AlongD,LegsB,LegsD;public string Main="",Links="";
  internal static SectionData From(string size,string main,string links,RcdcDesign d){var s=new SectionData{B=Rcdc.Size(size,0),D=Rcdc.Size(size,1),Main=main??"",Links=links??""};
   if(d!=null){double c=d.Number("Clear Cover, Cc");if(double.IsNaN(c))c=d.Number("Clear Cover");if(!double.IsNaN(c))s.Cover=c;double t=d.Number("Provided Diameter of link");if(t>0)s.TieDia=t;
    /* RCDC counts the bars "along D" with the core width bc1 (across B) and "along B" with dc1 (across D): the bars of the faces that run along
       the D side are the "along B" count (500 x 650 with 16 bars: 6 on each 650 face, 4 on each 500 face) */
    double nd=d.Number("No of bars along D"),nb=d.Number("No of bars along B");if(nd>=2)s.AlongB=(int)nd;if(nb>=2)s.AlongD=(int)nb;
    /* tie legs: "along D" legs run parallel to D and tie the bars of the B faces, "along B" legs run parallel to B (owner: "BAT DI NAKIKITA YUNG EXTRA TIES SA SECTION?") */
    double ld=d.Number("Numbers of legs provided along D"),lb=d.Number("Numbers of legs provided along B");if(ld>=2)s.LegsD=(int)ld;if(lb>=2)s.LegsB=(int)lb;}
   var m=Regex.Match(s.Links,@"[#Ø](\d+)");if(m.Success&&(d==null||d.Number("Provided Diameter of link")<=0))s.TieDia=double.Parse(m.Groups[1].Value,Ci);
   foreach(var g in Rcdc.Bars(s.Main))for(int i=0;i<g.Key;i++)s.Bars.Add(g.Value);return s;}}
 /* bar positions around the core: corners first, then the faces (B faces with AlongB bars each, D faces with AlongD) */
 internal static List<PointF> BarPoints(SectionData s,out bool wall){var pts=new List<PointF>();int n=s.Bars.Count;wall=s.D>4*s.B||s.B>4*s.D;if(n==0||double.IsNaN(s.B)||double.IsNaN(s.D))return pts;
  double dia=s.Bars.Max(),inset=s.Cover+s.TieDia+dia/2;double x0=inset,x1=s.B-inset,y0=inset,y1=s.D-inset;
  if(wall){/* two curtains along the long side */bool longD=s.D>s.B;int per=(n+1)/2;for(int i=0;i<n;i++){int k=i%per;bool second=i>=per;double t=per<2?0.5:(double)k/(per-1);pts.Add(longD?new PointF((float)(second?x1:x0),(float)(y0+t*(y1-y0))):new PointF((float)(x0+t*(x1-x0)),(float)(second?y1:y0)));}return pts;}
  int nb=s.AlongB,nd=s.AlongD;if(nb<2||nd<2||2*nb+2*nd-4!=n){/* split by the side lengths */int faces=Math.Max(0,n-4);double ratio=s.B/(s.B+s.D);int eb=(int)Math.Round(faces/2.0*ratio);int ed=faces/2-eb;nb=eb+2;nd=ed+2;if(2*nb+2*nd-4<n)nd+=1;}
  Action<int,Func<double,PointF>> face=(count,at)=>{for(int i=1;i<count-1;i++)pts.Add(at((double)i/(count-1)));};
  pts.Add(new PointF((float)x0,(float)y0));pts.Add(new PointF((float)x1,(float)y0));pts.Add(new PointF((float)x1,(float)y1));pts.Add(new PointF((float)x0,(float)y1));
  face(nb,t=>new PointF((float)(x0+t*(x1-x0)),(float)y0));face(nb,t=>new PointF((float)(x0+t*(x1-x0)),(float)y1));face(nd,t=>new PointF((float)x0,(float)(y0+t*(y1-y0))));face(nd,t=>new PointF((float)x1,(float)(y0+t*(y1-y0))));
  while(pts.Count>n)pts.RemoveAt(pts.Count-1);return pts;}
 /* the bar size at position i of BarPoints: corners take the largest bars, faces the rest (walls in the listed order) */
 internal static double BarDia(SectionData s,int i,bool wall){var big=s.Bars.OrderByDescending(x=>x).ToList();if(wall)return s.Bars[Math.Min(s.Bars.Count-1,i)];if(i<4)return big[Math.Min(i,big.Count-1)];var rest=big.Skip(4).ToList();return rest.Count>0?rest[Math.Min(rest.Count-1,i-4)]:big[0];}
 internal static void DrawSection(Graphics g,RectangleF r,SectionData s){if(double.IsNaN(s.B)||double.IsNaN(s.D)||s.B<=0||s.D<=0){T(g,"Section not read",r.X+8,r.Y+8,r.Width-16,14);return;}
  /* the long side is drawn across; a wall too long for the figure is drawn with its two ends and a break in the middle (bars at their real places) */
  bool rotate=s.D>s.B*1.6;double L=rotate?s.D:s.B,t=rotate?s.B:s.D;
  /* the bars / links / cover text sits under the drawing in a band of its own measured height, so it never runs over the section (owner, 3 December
     2026: "overlapping") */
  string note=s.Main+(L/t>5?" (00 in the break)":"")+"\n"+(s.Links!=""?"links "+s.Links+", ":"")+"cover "+F(s.Cover,"0");float noteH;
  using(var nf=ReportPaperScope.MakeFont(7,FontStyle.Regular,GraphicsUnit.Point))noteH=(float)Math.Ceiling(g.MeasureString(note,nf,(int)Math.Max(10,r.Width-8)).Height)+2;
  float avW=r.Width-60,avH=Math.Max(20,r.Height-30-noteH);float sc=(float)Math.Min(avW/L,avH/t);
  bool broken=false;double end=L;const float gap=16;if(t*sc<26&&L/t>5){sc=(float)Math.Min(avH/t,Math.Max(26/t,avW/L));if(L*sc>avW){broken=true;end=(avW-gap)/2/sc;}}
  float drawnL=broken?avW:(float)(L*sc);float ox=r.X+(r.Width-drawnL)/2+4,oy=r.Y+18+(avH-(float)t*sc)/2;
  Func<double,float> U=u=>!broken?ox+(float)u*sc:u<=end?ox+(float)u*sc:ox+(float)end*sc+gap+(float)(u-(L-end))*sc;
  Func<double,bool> shown=u=>!broken||u<=end||u>=L-end;
  /* section coordinates (x along B, y along D) to the page */
  Func<double,double,PointF> P=(x,y)=>{double u=rotate?y:x,v=rotate?x:y;return new PointF(U(u),oy+(float)v*sc);};
  Action<double,double,Brush,Pen> band=(v0,v1,fill,pen)=>{var segs=broken?new[]{new[]{0,end},new[]{L-end,L}}:new[]{new[]{0,L}};foreach(var sg in segs){float x0=U(sg[0]),x1=U(sg[1]);var rr=RectangleF.FromLTRB(x0,oy+(float)v0*sc,x1,oy+(float)v1*sc);if(fill!=null)g.FillRectangle(fill,rr);}};
  using(var fill=new SolidBrush(Color.FromArgb(236,238,241)))band(0,t,fill,null);
  using(var pen=new Pen(Ink,1.2f)){float top=oy,bot=oy+(float)t*sc;if(!broken)g.DrawRectangle(pen,U(0),top,(float)L*sc,bot-top);
   else{float a=U(end),b=U(L-end);g.DrawLine(pen,U(0),top,a,top);g.DrawLine(pen,U(0),bot,a,bot);g.DrawLine(pen,b,top,U(L),top);g.DrawLine(pen,b,bot,U(L),bot);g.DrawLine(pen,U(0),top,U(0),bot);g.DrawLine(pen,U(L),top,U(L),bot);
    using(var brk=new Pen(Color.FromArgb(90,98,110),0.8f))foreach(var x in new[]{a,b}){float h=bot-top;g.DrawLines(brk,new[]{new PointF(x,top-4),new PointF(x,top+h*0.35f),new PointF(x-3,top+h*0.45f),new PointF(x+3,top+h*0.55f),new PointF(x,top+h*0.65f),new PointF(x,bot+4)});}}}
  double ti=s.Cover+s.TieDia/2;bool wall;var pts=BarPoints(s,out wall);var big=s.Bars.OrderByDescending(x=>x).ToList();int hidden=0;
  var tieInk=Color.FromArgb(40,110,160);double ext=Math.Max(6*s.TieDia,75);
  /* a tie path in section coordinates: arcs around the bars it wraps, then straight runs (drawn as one polyline) */
  Func<double,double,double,double,double,List<double[]>> arc=(cx,cy,rad,a0,a1)=>{var l=new List<double[]>();int n=Math.Max(4,(int)(Math.Abs(a1-a0)/10));for(int k=0;k<=n;k++){double a=(a0+(a1-a0)*k/n)*Math.PI/180;l.Add(new[]{cx+rad*Math.Cos(a),cy+rad*Math.Sin(a)});}return l;};
  Action<Pen,List<double[]>> path=(pen,l)=>{if(l.Count>1)g.DrawLines(pen,l.Select(q=>P(q[0],q[1])).ToArray());};
  using(var pen=new Pen(tieInk,Math.Max(0.8f,(float)s.TieDia*sc)){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
   if(broken||wall||pts.Count<4){float v0=oy+(float)ti*sc,v1=oy+(float)(t-ti)*sc;
    if(!broken)g.DrawRectangle(pen,U(ti),v0,U(L-ti)-U(ti),v1-v0);else{g.DrawLine(pen,U(ti),v0,U(end),v0);g.DrawLine(pen,U(ti),v1,U(end),v1);g.DrawLine(pen,U(L-end),v0,U(L-ti),v0);g.DrawLine(pen,U(L-end),v1,U(L-ti),v1);g.DrawLine(pen,U(ti),v0,U(ti),v1);g.DrawLine(pen,U(L-ti),v0,U(L-ti),v1);}}
   else{/* perimeter hoop: centre line at cover + tie / 2, bent around the corner bars (radius = bar / 2 + tie / 2), closed at the top-left corner
       with two 135° seismic hooks of 6 db (>= 75 mm) running parallel into the core (NSCP 418.7.5.2 / 425.3.4) */
    double cb=big[0],R=cb/2+s.TieDia/2,x0=pts.Min(q=>q.X),x1=pts.Max(q=>q.X),y0=pts.Min(q=>q.Y),y1=pts.Max(q=>q.Y);
    /* angles in drawing coordinates (y down): 0 right, 90 down, -90 up, 180 left. The hoop starts with a hook at the top-left bar (tip, wrap
       from its upper right over the top to its left), runs round the four corner bars and ends with the second hook wrapping the same bar */
    var tl=arc(x0,y0,R,-45,-180);var h=new List<double[]>{new[]{tl[0][0]+ext*0.7071,tl[0][1]+ext*0.7071}};h.AddRange(tl);
    h.AddRange(arc(x0,y1,R,180,90));h.AddRange(arc(x1,y1,R,90,0));h.AddRange(arc(x1,y0,R,0,-90));h.AddRange(arc(x0,y0,R,-90,-225));
    var e1=h[h.Count-1];h.Add(new[]{e1[0]+ext*0.7071,e1[1]+ext*0.7071});path(pen,h);}}
  /* extra tie legs (crossties) beyond the two legs of the perimeter hoop, hooked on the middle bars of opposite faces */
  if(!wall&&pts.Count>4){double tol=1;double xa=pts[0].X,xb=pts[1].X,ya=pts[0].Y,yb=pts[2].Y;
   /* each crosstie runs beside the middle bars it holds, a 135° hook (6 db, >= 75 mm) around one bar and a 90° hook around the other
      (NSCP 418.7.5.2), the ends alternating from tie to tie */
   double mb=big.Count>4?big.Skip(4).First():big[0];double Rm=mb/2+s.TieDia/2;int turn=0;
   Action<List<double>,int,bool> legs=(at,count,parallelB)=>{int extra=Math.Max(0,count-2);if(extra==0||at.Count==0)return;var pick=new List<double>();
     if(extra>=at.Count)pick.AddRange(at);else for(int k=0;k<extra;k++)pick.Add(at[(int)Math.Round((k+0.5)*at.Count/extra-0.5)]);
     /* same colour as the hoop, drawn over it; the 90° legs run just inside the hoop so they show (owner: "GAWIN MONG KITA YUNG INNER TIES LALO NA
        YUNG 90 DEGREES"; "KAHIT SAME COLOR") */
     using(var pen=new Pen(tieInk,Math.Max(0.9f,(float)s.TieDia*sc*0.9f)){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})foreach(var v in pick.Distinct()){
      double[] A,Bc,e,n;if(parallelB){A=new[]{xa,v};Bc=new[]{xb,v};e=new[]{1.0,0};n=new[]{0,-1.0};}else{A=new[]{v,ya};Bc=new[]{v,yb};e=new[]{0,1.0};n=new[]{-1.0,0};}
      /* the 135° and 90° ends alternate from tie to tie (owner: "IALTERNANTE MO DIN YUNG TIES") */
      if((turn++)%2==1){var tmp=A;A=Bc;Bc=tmp;e=new[]{-e[0],-e[1]};}
      /* the hooks are drawn on a radius a little larger than the hoop's, so the crosstie hooks and the 90° leg stand just outside the closed
         tie instead of on it, in the same colour and without a casing (owner: "ILABAS MO NG KONTI SA CLOSED TIES"; "ILABAS MO HUWAG PALOOB") */
      double Rh=Rm+1.8*s.TieDia;
      Func<double[],double,double,double[]> at2=(c,a,b2)=>new[]{c[0]+Rh*(n[0]*a+e[0]*b2),c[1]+Rh*(n[1]*a+e[1]*b2)};
      var l=new List<double[]>();
      /* 135° hook at A: tip, then around the outside of the bar, then along the tie */
      var hookA=new List<double[]>();for(int k=0;k<=12;k++){double f=(135-135.0*k/12)*Math.PI/180;hookA.Add(at2(A,Math.Cos(f),-Math.Sin(f)));}
      var a0=hookA[0];double tx=0.7071*(e[0]-n[0]),ty=0.7071*(e[1]-n[1]);l.Add(new[]{a0[0]+ext*tx,a0[1]+ext*ty});l.AddRange(hookA);
      /* 90° hook at B: around the outside of the bar (it must engage the bar), then 6 db along the face (owner: "MALI NAMAN NA YUNG INNER TIES"
         when it was drawn on the core side) */
      for(int k=0;k<=8;k++){double f=90.0*k/8*Math.PI/180;l.Add(at2(Bc,Math.Cos(f),Math.Sin(f)));}var b0=l[l.Count-1];double ext90=Math.Max(ext,0.12*Math.Min(s.B,s.D));l.Add(new[]{b0[0]-ext90*n[0],b0[1]-ext90*n[1]});
      path(pen,l);}};
   var dFace=pts.Skip(4).Where(q=>Math.Abs(q.X-xa)<tol).Select(q=>(double)q.Y).OrderBy(v=>v).ToList();var bFace=pts.Skip(4).Where(q=>Math.Abs(q.Y-ya)<tol).Select(q=>(double)q.X).OrderBy(v=>v).ToList();
   legs(dFace,s.LegsB,true);turn=1;legs(bFace,s.LegsD,false);}
  for(int i=0;i<pts.Count;i++){double dia;if(wall)dia=s.Bars[Math.Min(s.Bars.Count-1,i)];else if(i<4)dia=big[Math.Min(i,big.Count-1)];else{var rest=big.Skip(4).ToList();dia=rest.Count>0?rest[Math.Min(rest.Count-1,i-4)]:big[0];}
   double u=rotate?pts[i].Y:pts[i].X;if(!shown(u)){hidden++;continue;}var q=P(pts[i].X,pts[i].Y);float rr=Math.Max(1.4f,(float)dia*sc/2);using(var b=new SolidBrush(Color.FromArgb(150,40,40)))g.FillEllipse(b,q.X-rr,q.Y-rr,2*rr,2*rr);}
  T(g,(rotate?"D":"B")+" = "+F(L,"0"),ox,oy-13,Math.Max(drawnL,70),12,7,false,Ink);T(g,(rotate?"B":"D")+" = "+F(t,"0"),U(L)+3,oy+(float)t*sc/2-6,60,12,7,false,Ink);
  /* two lines under the section so nothing is cut: bars, then links and cover */
  /* bars, then links and cover right under them (one text, so a wrapped bar line never leaves a gap) */T(g,s.Main+(hidden>0?" ("+hidden+" in the break)":"")+"\n"+(s.Links!=""?"links "+s.Links+", ":"")+"cover "+F(s.Cover,"0"),r.X+4,r.Bottom-noteH,r.Width-8,noteH,7,false,Color.FromArgb(90,98,110));}
 /* column elevation (owner, 2 December 2026: "mas maayos at mas maganda"): the column between the floors above and below (hatched), the
    longitudinal bars running through, the hoops at their spacing (confinement zones lo tinted at both ends), a dimension chain on the right with
    lo and the spacing of each zone, and the clear height as a dimension on the left; nothing is written over the drawing */
 static string At(string sp){return string.IsNullOrWhiteSpace(sp)||sp=="---"?"":"@ "+sp;}
 static void DrawElevation(Graphics g,RectangleF r,RcdcDesign d,Links l){double h=d.Number("Clear Floor Height @ lux");if(double.IsNaN(h)||h<=0)h=d.Number("Clear Floor Height @ D");
  /* RCDC values missing: the figure is drawn with a stand-in height / NSCP 418.7.5.1 lo and says so ("assumed"), never as if read */
  bool hAssumed=double.IsNaN(h)||h<=0;if(hAssumed)h=3000;bool zAssumed=!(l.Zone>0);double big=Math.Max(d.Number(d.Kind=="Wall"?"Wall B":"Column B"),d.Number(d.Kind=="Wall"?"Wall D":"Column D"));double zone=zAssumed?Math.Max(Math.Max(450,h/6),double.IsNaN(big)?0:big):l.Zone;
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  var muted=Color.FromArgb(90,98,110);var tieInk=Color.FromArgb(40,110,160);var barInk=Color.FromArgb(150,40,40);
  float top=r.Y+14,bot=r.Bottom-30,cw=Math.Min(20,r.Width*0.22f),x=r.X+34,slabT=8;
  /* floors above and below, hatched, wider than the column */
  using(var fill=new SolidBrush(Color.FromArgb(226,230,235)))using(var hatch=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(168,176,186),Color.Transparent))using(var pen=new Pen(Color.FromArgb(130,138,148),0.6f))
   foreach(float y in new[]{top-slabT,bot}){var rc=new RectangleF(x-10,y,cw+20,slabT);g.FillRectangle(fill,rc);g.FillRectangle(hatch,rc);g.DrawLine(pen,rc.X,y==bot?rc.Y:rc.Bottom,rc.Right,y==bot?rc.Y:rc.Bottom);}
  /* lo of both ends reaching mid-height (walls, short columns): the whole clear height is confined (owner, 2 December 2026: "lo 8000" on h 5080) */bool full=2*zone>=h;float zh=full?(bot-top)/2:(float)Math.Min(0.45,zone/h)*(bot-top);
  /* confinement zones tinted */
  using(var tint=new SolidBrush(Color.FromArgb(228,238,248))){g.FillRectangle(tint,x,top,cw,zh);g.FillRectangle(tint,x,bot-zh,cw,zh);}
  using(var body=new SolidBrush(Color.FromArgb(246,247,249)))g.FillRectangle(body,x,top+zh,cw,bot-top-2*zh);
  /* longitudinal bars through the joints */
  using(var pen=new Pen(barInk,1.3f))foreach(float bx in new[]{x+3.2f,x+cw-3.2f})g.DrawLine(pen,bx,top-slabT+1,bx,bot+slabT-1);
  /* hoops */
  double sd=Rcdc.Num(l.SDuctile),sn=Rcdc.Num(l.SNormal);Action<float,float,double,float> ties=(y0,y1,sp,wd)=>{if(double.IsNaN(sp)||sp<=0)return;float step=(float)(sp/h)*(bot-top);if(step<1.8f)step=1.8f;using(var pen=new Pen(tieInk,wd))for(float y=y0+step/2;y<y1-0.5f;y+=step)g.DrawLine(pen,x+1.6f,y,x+cw-1.6f,y);};
  double sz=sd>0?sd:sn;ties(top,top+zh,sz,1.0f);ties(bot-zh,bot,sz,1.0f);ties(top+zh,bot-zh,sn,0.7f);
  using(var pen=new Pen(Ink,0.9f))g.DrawRectangle(pen,x,top,cw,bot-top);
  /* dimension chain on the right */
  float dx=x+cw+7;using(var pen=new Pen(muted,0.6f)){g.DrawLine(pen,dx,top,dx,bot);foreach(float y in full?new[]{top,bot}:new[]{top,top+zh,bot-zh,bot}){g.DrawLine(pen,x+cw+1,y,dx+3,y);g.DrawLine(pen,dx-2.2f,y+2.2f,dx+2.2f,y-2.2f);}}
  float tx=dx+4,tw=r.Right-tx+20;/* the 3D figure keeps a blank left margin */string sd0=l.SDuctile!=""&&l.SDuctile!="---"?l.SDuctile:l.SNormal;string star=zAssumed?"*":"";
  Action<float,string,string> zoneText=(y,a,b2)=>{T(g,a,tx,y,tw,10,7,true,Ink);T(g,b2,tx,y+9,tw,10,7,false,tieInk);};
  /* top zone from its top, bottom zone up to its bottom, middle centred */
  if(full){T(g,"lo "+F(zone,"0")+star,tx,(top+bot)/2-24,tw,10,7,true,Ink);T(g,"≥ h/2:",tx,(top+bot)/2-14,tw,10,7,false,Ink);T(g,"full height",tx,(top+bot)/2-5,tw,10,7,false,Ink);T(g,At(sd0),tx,(top+bot)/2+5,tw,10,7,false,tieInk);}
  else{zoneText(top,"lo "+F(zone,"0")+star,At(sd0));T(g,At(l.SNormal),tx,(top+bot)/2-5,tw,10,7,false,tieInk);zoneText(bot-19,"lo "+F(zone,"0")+star,At(sd0));}
  /* clear height on the left, written along the dimension */
  float hx=x-12;using(var pen=new Pen(muted,0.6f)){g.DrawLine(pen,hx,top,hx,bot);foreach(float y in new[]{top,bot}){g.DrawLine(pen,hx-2,y,x-1,y);g.DrawLine(pen,hx-2.2f,y+2.2f,hx+2.2f,y-2.2f);}}
  var mid=new PointF(hx-1,(top+bot)/2);g.TranslateTransform(mid.X,mid.Y);g.RotateTransform(-90);string hs="h = "+F(h,"0")+(hAssumed?"*":"");
  using(var f=ReportPaperScope.MakeFont(7,FontStyle.Regular,GraphicsUnit.Point))using(var br=new SolidBrush(Ink))using(var c=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Far}){var box=new RectangleF(-60,-12,120,11);using(var bg=new SolidBrush(Color.White))g.FillRectangle(bg,-g.MeasureString(hs,f).Width/2-1,-10,g.MeasureString(hs,f).Width+2,9);g.DrawString(hs,f,br,box,c);}
  g.Restore(state);
  T(g,"ELEVATION",x-14,r.Bottom-21,r.Width,10,7,true,Ink);if(hAssumed||zAssumed)T(g,"* assumed (not read)",r.X,r.Bottom-12,r.Width+30,10,7,false,muted);}
 static void DrawChecks(Graphics g,RectangleF r,List<CheckBar> checks){if(checks.Count==0){T(g,"No checks read.",r.X,r.Y,r.Width,12);return;}
  float row=Math.Min(22,r.Height/checks.Count),lw=r.Width*0.42f,bw=r.Width-lw-46;
  for(int i=0;i<checks.Count;i++){var c=checks[i];float y=r.Y+i*row;double ratio=c.Capacity>0?Math.Abs(c.Demand)/c.Capacity:double.NaN;
   T(g,c.Name,r.X,y+3,lw-4,12);using(var bg=new SolidBrush(Color.FromArgb(232,236,241)))g.FillRectangle(bg,r.X+lw,y+4,bw,row-9);
   /* Q over 0.05: sway (a classification), never drawn as a failure */Color col=c.Sway?(ratio>1?Warn:Ok):RatioColor(ratio);
   float fw=(float)Math.Min(1.25,double.IsNaN(ratio)?0:ratio)/1.25f*bw;using(var b=new SolidBrush(col))g.FillRectangle(b,r.X+lw,y+4,fw,row-9);
   float one=r.X+lw+bw/1.25f;using(var pen=new Pen(Ink){DashStyle=DashStyle.Dot})g.DrawLine(pen,one,y+2,one,y+row-3);T(g,F(ratio,"0.00"),r.X+lw+bw+4,y+3,42,12,7,true,col);}}
 /* one row per level, at least RatioRow high; many levels (walls, tall buildings) go into side-by-side columns so the labels never overlap
    (owner's screenshot: 25 levels of CW1-C2 printed on top of each other) */
 const float RatioRow=13f;const int RatioPerColumn=30;
 static int RatioColumns(int n){return Math.Max(1,(n+RatioPerColumn-1)/RatioPerColumn);}
 static float RatioFigureHeight(int n){int per=(n+RatioColumns(n)-1)/RatioColumns(n);return Math.Max(118,26+per*RatioRow);}
 static void DrawRatioLevels(Graphics g,RectangleF r,List<KeyValuePair<string,double>> rows){if(rows.Count==0)return;int cols=RatioColumns(rows.Count),per=(rows.Count+cols-1)/cols;
  T(g,"Interaction ratio by level",r.X,r.Y,r.Width,12,7,true);float row=Math.Max(RatioRow*0.75f,Math.Min(22,(r.Height-14)/per)),cw=r.Width/cols;
  for(int c=0;c<cols;c++){float x0=r.X+c*cw,lw=Math.Min(58,cw*0.38f),bw=Math.Max(10,cw-lw-40);int start=c*per,count=Math.Min(per,rows.Count-start);
   for(int k=0;k<count;k++){int i=start+k;float y=r.Y+14+(count-1-k)*row;double v=rows[i].Value;T(g,rows[i].Key,x0,y+(row-10)/2,lw,12);float bh=Math.Max(3,row-7),by=y+(row-bh)/2;
    using(var bg=new SolidBrush(Color.FromArgb(232,236,241)))g.FillRectangle(bg,x0+lw,by,bw,bh);using(var b=new SolidBrush(RatioColor(v)))g.FillRectangle(b,x0+lw,by,(float)Math.Min(1.25,double.IsNaN(v)?0:v)/1.25f*bw,bh);
    T(g,F(v,"0.00"),x0+lw+bw+4,y+(row-10)/2,36,12,7,true,RatioColor(v));}
   float one=x0+lw+bw/1.25f;using(var pen=new Pen(Ink){DashStyle=DashStyle.Dot})g.DrawLine(pen,one,r.Y+12,one,r.Y+14+count*row);}}
 static void DrawOverview(Graphics g,RectangleF r,List<RcdcGroup> groups){var rows=new List<KeyValuePair<string,double>>();foreach(var gr in groups){string n=Mark(gr.Wall,gr.Columns);foreach(var x in gr.Rows)rows.Add(new KeyValuePair<string,double>(n+"  "+x.Level,x.Ratio));}
  if(rows.Count==0)return;float row=Math.Min(14,(r.Height-16)/rows.Count),lw=130,bw=r.Width-lw-50;
  for(int i=0;i<rows.Count;i++){float y=r.Y+8+i*row;double v=rows[i].Value;T(g,rows[i].Key,r.X+6,y,lw,row);using(var b=new SolidBrush(RatioColor(v)))g.FillRectangle(b,r.X+lw+6,y+1.5f,(float)Math.Min(1.25,double.IsNaN(v)?0:v)/1.25f*bw,Math.Max(2,row-3));T(g,F(v,"0.00"),r.X+lw+bw+10,y,40,row);}
  float one=r.X+lw+6+bw/1.25f;using(var pen=new Pen(Bad){DashStyle=DashStyle.Dash})g.DrawLine(pen,one,r.Y+4,one,r.Y+8+rows.Count*row);T(g,"1.00",one-10,r.Bottom-12,30,10);}
 const int SwayRows=24;
 /* rows from..from+count of each direction (top storey first); the scale stops at 0.15 so one large Q does not flatten the others -
    a bar beyond it is drawn to the end with an arrow and its value */
 static void DrawSway(Graphics g,RectangleF r,List<RcdcSway> sway,int from,int count){float colw=r.Width/sway.Count;for(int k=0;k<sway.Count;k++){var s=sway[k];float x=r.X+k*colw+8,w=colw-16;T(g,s.Direction,x,r.Y+4,w,12,7,true);
   double top=s.Rows.Select(rr=>Rcdc.Num(rr[6])).Where(v=>!double.IsNaN(v)).DefaultIfEmpty(0).Max();double max=Math.Max(0.06,Math.Min(0.15,top*1.1));float lw=76,bw=w-lw-34,row=Math.Min(22,(r.Height-30)/Math.Max(1,count));
   for(int i=0;i<count;i++){int idx=s.Rows.Count-1-(from+i);if(idx<0)break;var rr=s.Rows[idx];double q=Rcdc.Num(rr[6]);float y=r.Y+20+i*row;T(g,rr[0],x,y+3,lw,12);double v=double.IsNaN(q)?0:q;bool over=v>max;float fw=(float)(Math.Min(v,max)/max)*bw;
    using(var b=new SolidBrush(q>0.05?Warn:Ok))g.FillRectangle(b,x+lw,y+4,fw,row-8);if(over)using(var b=new SolidBrush(Warn))g.FillPolygon(b,new[]{new PointF(x+lw+fw,y+2),new PointF(x+lw+fw+6,y+row/2),new PointF(x+lw+fw,y+row-2)});
    T(g,F(q,"0.000"),x+lw+fw+(over?8:3),y+3,30,12);}
   float lim=x+lw+(float)(0.05/max)*bw;using(var pen=new Pen(Bad){DashStyle=DashStyle.Dash})g.DrawLine(pen,lim,r.Y+18,lim,r.Bottom-14);T(g,"0.05",lim-10,r.Bottom-12,30,10);}}
 /* P-M: every row of the design for all combinations, MuRes against Pu, and φMcap at the same Pu as the capacity trace */
 static void DrawPm(Graphics g,RectangleF r,RcdcCombSet s,RcdcDesign d){var rows=s.Rows.Where(x=>!double.IsNaN(x.Pu)&&!double.IsNaN(x.MuRes)).ToList();if(rows.Count==0)return;
  double mmax=rows.Max(x=>Math.Max(Math.Abs(x.MuRes),double.IsNaN(x.Mcap)?0:x.Mcap))*1.1,pmin=Math.Min(0,rows.Min(x=>x.Pu)),pmax=rows.Max(x=>x.Pu);double pad=Math.Max(10,(pmax-pmin)*0.1);pmin-=pad;pmax+=pad;if(mmax<=0)mmax=1;
  var plot=new RectangleF(r.X+40,r.Y+24,r.Width-50,r.Height-48);Func<double,double,PointF> P=(m,pu)=>new PointF(plot.X+(float)(m/mmax)*plot.Width,plot.Bottom-(float)((pu-pmin)/(pmax-pmin))*plot.Height);
  using(var pen=new Pen(Grid)){for(int i=0;i<=4;i++){float x=plot.X+plot.Width*i/4;g.DrawLine(pen,x,plot.Y,x,plot.Bottom);T(g,F(mmax*i/4,"0"),x-16,plot.Bottom+2,32,10);}for(int i=0;i<=5;i++){float y=plot.Y+plot.Height*i/5;g.DrawLine(pen,plot.X,y,plot.Right,y);T(g,F(pmax-(pmax-pmin)*i/5,"0"),plot.X-38,y-5,35,10);}}
  using(var pen=new Pen(Ink))g.DrawRectangle(pen,plot.X,plot.Y,plot.Width,plot.Height);var zero=P(0,0);using(var pen=new Pen(Color.Gray){DashStyle=DashStyle.Dash})g.DrawLine(pen,plot.X,zero.Y,plot.Right,zero.Y);
  T(g,"MuRes / φMcap (kNm)",plot.X,r.Bottom-11,plot.Width,10,7,true);T(g,"Pu (kN)",r.X+2,r.Y+13,40,10,7,true);
  var gov=rows.OrderByDescending(x=>x.Ratio).First();
  using(var cap=new Pen(Color.FromArgb(150,120,130,140),0.8f))foreach(var x in rows)if(!double.IsNaN(x.Mcap)){var q=P(x.Mcap,x.Pu);g.DrawEllipse(cap,q.X-1.8f,q.Y-1.8f,3.6f,3.6f);}
  using(var dem=new SolidBrush(Color.FromArgb(170,40,110,160)))foreach(var x in rows){var q=P(Math.Abs(x.MuRes),x.Pu);g.FillEllipse(dem,q.X-1.4f,q.Y-1.4f,2.8f,2.8f);}
  var gq=P(Math.Abs(gov.MuRes),gov.Pu);using(var b=new SolidBrush(Bad))g.FillEllipse(b,gq.X-3,gq.Y-3,6,6);var gc=P(gov.Mcap,gov.Pu);using(var pen=new Pen(Bad,1.2f)){g.DrawEllipse(pen,gc.X-3,gc.Y-3,6,6);g.DrawLine(pen,gq.X,gq.Y,gc.X,gc.Y);}
  T(g,"Governing "+gov.Member+" "+gov.Loc+", L/C "+gov.AnalysisLc+": ratio "+F(gov.Ratio,"0.00"),r.X+2,r.Y+2,r.Width-4,10,7,true,Bad);}
 static void DrawJointPlan(Graphics g,RectangleF r,RcdcJoint j){var st=g.Save();g.SetClip(r);float cx=r.X+r.Width/2,cy=r.Y+(r.Height-22)/2+2,cs=16,lenH=r.Width/2-5,lenV=(r.Height-22)/2-4;
  foreach(var b in j.Beams){double a=b.Angle*Math.PI/180;float dx=(float)Math.Cos(a),dy=-(float)Math.Sin(a);float half=4;float len=(float)Math.Sqrt(dx*dx*lenH*lenH+dy*dy*lenV*lenV);
   var pts=new[]{new PointF(cx-dy*half,cy+dx*half),new PointF(cx+dx*len-dy*half,cy+dy*len+dx*half),new PointF(cx+dx*len+dy*half,cy+dy*len-dx*half),new PointF(cx+dy*half,cy-dx*half)};
   using(var f=new SolidBrush(Color.FromArgb(214,226,236)))g.FillPolygon(f,pts);using(var pen=new Pen(Color.FromArgb(40,110,160),0.7f))g.DrawPolygon(pen,pts);
   /* the size at the outer end of each beam, clear of the column and of the other beams */
   bool vert=Math.Abs(dy)>0.5;float ex=cx+dx*len,ey=cy+dy*len;if(vert)T(g,b.Size.Replace(" ",""),ex+6,dy<0?ey:ey-10,54,10,7,false,Ink);else T(g,b.Size.Replace(" ",""),dx>0?ex-42:ex,ey-16,42,10,7,false,Ink);}
  using(var f=new SolidBrush(Color.FromArgb(120,128,140)))g.FillRectangle(f,cx-cs/2,cy-cs/2,cs,cs);
  double rd=j.Flexure.Count>0?j.Flexure.Select(x=>x.RatioD).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioD).Min():j.RatioD,rb=j.Flexure.Count>0?j.Flexure.Select(x=>x.RatioB).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioB).Min():j.RatioB;
  T(g,j.Column+" @ "+j.Level,r.X+2,r.Bottom-21,r.Width-4,10,7,true,Ink);T(g,"Mnc/Mnb  D "+F(rd)+"  B "+F(rb),r.X+2,r.Bottom-11,r.Width-4,10,7,false,(rd<1.2||rb<1.2)?Bad:Ok);
  using(var pen=new Pen(Grid))g.DrawLine(pen,r.Right-1,r.Y+4,r.Right-1,r.Bottom-4);g.Restore(st);}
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
