using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;
namespace BeamScheduleFormatter {
/* the illustrated Pile Cap Design report: summary, drawings (3D, plan, section, pile loads), pile group selection, pile loads, cap design as calculation-sheet lines */
static class PileCapReport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string F(double v,string f="0.##"){return PileCap.F(v,f);}
 internal static RichReport Build(PileCapInput inp,PileCapResult r){var rep=new RichReport("PILE CAP DESIGN - NODE "+inp.Node);var Bad=Color.FromArgb(255,230,226);double D=r.Pile.D;
  rep.Heading("1  SUMMARY").Paragraph("Pile cap of STAAD support node "+inp.Node+" (column "+F(inp.ColumnX,"0")+" × "+F(inp.ColumnZ,"0")+" mm) on "+r.N+" bored / driven piles Ø"+F(D,"0")+" mm, L = "+F(r.Pile.L,"0.0")+" m below the cut-off, from the Pile Capacity sheet. The number of piles and their layout, the cap size and thickness and the bars are chosen here; the loads are the STAAD support reactions of the load combinations (service for the piles, factored for the cap).");
  rep.KeyValues(new[]{new[]{"Piles",r.N+" × Ø"+F(D,"0")+" mm, L = "+F(r.Pile.L,"0.0")+" m"+(r.Pile.Bars!=""?"; "+r.Pile.Bars+", "+r.Pile.Spiral:"")},new[]{"Pile spacing / edge distance",F(r.S*1000,"0")+" mm (3 D) / "+F(r.Edge*1000,"0")+" mm (max(D, D/2 + 150))"},new[]{"Cap L × B × h",F(r.Lx*1000,"0")+" × "+F(r.Lz*1000,"0")+" × "+F(r.H*1000,"0")+" mm"},
   new[]{"Effective depth d","d = h - embedment - cover - db = "+F(r.H*1000,"0")+" - "+F(inp.Embed,"0")+" - "+F(inp.Cover,"0")+" - "+F(inp.Bar,"0")+" = "+F(r.D*1000,"0")+" mm"},new[]{"Bottom bars",r.BarsX+"-Ø"+F(inp.Bar,"0")+" @ "+F(r.SpacingX,"0")+" along X; "+r.BarsZ+"-Ø"+F(inp.Bar,"0")+" @ "+F(r.SpacingZ,"0")+" along Z"},new[]{"Materials","fc' = "+F(inp.Fc)+" MPa, fy = "+F(inp.Fy)+" MPa"},new[]{"Result",r.Ok?"all checks OK":"see the checks"}});
  rep.Figure(300,RichReport.Raster((g,rc)=>PileCapFigures.Iso(g,rc,inp,r,35,28,9f)),"3D view of the pile cap, the column and the piles (piles shown in part).");
  rep.Heading("2  CHECKS").Table(new[]{"Check","Basis","Demand","Capacity / limit","Ratio","Result"},r.Checks.Select(c=>new[]{c.Name,c.Clause,c.Demand,c.Capacity,F(c.Ratio,"0.000"),c.Result}),new float[]{36,12,15,15,9,13},x=>x[5]!="OK"?Bad:(Color?)null);
  rep.Heading("3  DRAWINGS");rep.Figure(330,RichReport.Raster((g,rc)=>PileCapFigures.Plan(g,rc,inp,r,9f)),"Plan: piles P1 - P"+r.N+", column, bottom bars (along X solid, along Z dashed) and the critical sections.");
  rep.Figure(300,RichReport.Raster((g,rc)=>PileCapFigures.Section(g,rc,inp,r,9f)),"Section along X: cap thickness h, effective depth d, pile embedment and the bottom bars.");
  rep.Heading("4  PILES AND PILE GROUP").Paragraph("Pile capacities from the Pile Capacity sheet (allowable values):",true).Table(new[]{"Pile Ø (mm)","L (m)","Main bars","Spiral","Compression (kN)","Tension (kN)","Shear (kN)"},inp.Piles.Select(p=>new[]{F(p.D,"0"),F(p.L,"0.0"),p.Bars,p.Spiral,F(p.Compression,"0"),F(p.Tension,"0"),F(p.Shear,"0")}),new float[]{10,8,11,31,14,13,13});
  if(r.Compared.Count>0)rep.Paragraph("Most economical design: for every diameter the fewest piles that carry the service loads, the cap and its bars are designed in full and the cheapest is used"+(r.Priced?" (unit costs: pile concrete "+F(inp.CostPile,"#,##0")+" / m³, cap concrete "+F(inp.CostCap,"#,##0")+" / m³, steel "+F(inp.CostSteel,"#,##0.##")+" / kg)":" (relative cost = 1.5 × pile concrete + cap concrete + 0.0125 × steel kg; enter unit costs for a priced comparison)")+":",true)
   .Table(new[]{"Pile","Piles","Cap L × B × h (mm)","Pile concrete (m³)","Cap concrete (m³)","Cap steel (kg)",r.Priced?"Cost":"Relative cost",""},r.Compared,new float[]{10,8,22,13,13,11,14,9},x=>x[7]=="chosen"?Color.FromArgb(232,242,238):(Color?)null);
  rep.Paragraph("Pile groups tried (fewest piles that carry the service loads"+(inp.Diameter>0?"; diameter Ø"+F(inp.Diameter,"0")+" chosen":"")+"). Pmax / Pmin / H per pile against the allowable compression / tension / shear:",true)
   .Table(new[]{"Diameter","L (m)","Piles","Pmax / Qc (kN)","Pmin / -Qt (kN)","H / Qh (kN)","Carries"},r.Tried,new float[]{14,10,8,18,18,18,14},x=>x[6]=="OK"&&x[0]=="Ø "+F(D)&&x[2]==r.N.ToString(Ci)?Color.FromArgb(232,242,238):(Color?)null);
  rep.Heading("5  PILE LOADS (SERVICE COMBINATIONS)").Paragraph("Rigid cap: Pi = P / n ± Mx zi / Σz² ± Mz xi / Σx², with P = column load + cap weight "+F(r.Weight,"0.0")+" kN + soil over the cap "+F(r.SoilWeight,"0.0")+" kN (Y up: P = Fy, Mx about X, Mz about Z).",true);
  var svc=inp.Loads.Where(l=>!l.Factored).ToList();var rows=new List<string[]>();for(int i=0;i<svc.Count;i++){var v=r.PileLoads[i];rows.Add(new[]{svc[i].Case,F(svc[i].P,"0.0"),F(svc[i].Mx,"0.0"),F(svc[i].Mz,"0.0"),F(svc[i].H,"0.0"),F(v.Max(),"0.0"),F(v.Min(),"0.0")});}
  var top=rows.OrderByDescending(x=>Rcdc.Num(x[5])).Take(12).ToList();rep.Table(new[]{"Combination","P (kN)","Mx (kNm)","Mz (kNm)","H (kN)","Pi max (kN)","Pi min (kN)"},top,new float[]{18,14,14,14,12,14,14});
  if(rows.Count>12)rep.Paragraph("The 12 combinations with the largest pile load of "+rows.Count+" service combinations are listed.",true);
  rep.Figure(220,RichReport.Raster((g,rc)=>PileCapFigures.Loads(g,rc,inp,r,9f)),"Pile loads of the governing service combination against the allowable compression (and tension).");
  rep.Heading("6  PILE CAP DESIGN (FACTORED COMBINATIONS)");double d=r.D*1000;
  rep.Paragraph("Governing factored combination for flexure: "+(r.GovFactored==null?"-":r.GovFactored.Case+" "+r.GovFactored.Title)+". Pile reactions from the column loads only (the cap weight is carried by the piles under it).",true);
  rep.Calc("","Effective depth","d = h - embedment - cover - db",F(d,"0")+" mm")
   .Calc("","Moment at the column face, X","Mu = Σ Pi (xi - cx/2), piles beyond the face",F(r.MuX,"0.0")+" kNm").Calc("","Moment at the column face, Z","Mu = Σ Pi (zi - cz/2)",F(r.MuZ,"0.0")+" kNm")
   .Calc("","Steel, bars along X","As = ρ b d, ρ from Mu / (0.9 b d²); As,min = 0.0018 b h = 0.0018 × "+F(r.Lz*1000,"0")+" × "+F(r.H*1000,"0"),F(r.AsX,"0")+" mm² → "+r.BarsX+"-Ø"+F(inp.Bar,"0"))
   .Calc("","Steel, bars along Z","As,min = 0.0018 × "+F(r.Lx*1000,"0")+" × "+F(r.H*1000,"0"),F(r.AsZ,"0")+" mm² → "+r.BarsZ+"-Ø"+F(inp.Bar,"0"))
   .Calc("","One-way shear, X","Vu = Σ Pi beyond d from the face (in part within D/2); φVc = 0.75 × 0.17 √fc' b d = 0.75 × 0.17 × √"+F(inp.Fc)+" × "+F(r.Lz*1000,"0")+" × "+F(d,"0"),F(r.VuX,"0.0")+" ≤ "+F(r.PhiVcX,"0.0")+" kN")
   .Calc("","One-way shear, Z","φVc = 0.75 × 0.17 √fc' × "+F(r.Lx*1000,"0")+" × "+F(d,"0"),F(r.VuZ,"0.0")+" ≤ "+F(r.PhiVcZ,"0.0")+" kN");
  if(r.N>1)rep.Calc("","Two-way shear at the column","b0 = 2 (cx + d + cz + d) = "+F(r.B0*1000,"0")+" mm; φVc = 0.75 min(0.33, 0.17 (1 + 2/β), 0.083 (2 + 40 d / b0)) √fc' b0 d",F(r.VuPunch,"0.0")+" ≤ "+F(r.PhiVcPunch,"0.0")+" kN")
   .Calc("","Two-way shear at a corner pile","b0 = min(π (D + d), 2 e + π (D + d) / 4) = "+F(r.B0Corner*1000,"0")+" mm; φVc = 0.75 min(0.33, 0.083 (2 + 20 d / b0)) √fc' b0 d",F(r.VuCorner,"0.0")+" ≤ "+F(r.PhiVcCorner,"0.0")+" kN",true);
  if(r.Notes.Count>0)rep.Paragraph(string.Join(" ",r.Notes),false,true);
  rep.Paragraph("Basis: NSCP 2015 Section 413 (foundations) and 422 (shear); piles within D/2 of a critical section counted in part (413.4.2.5); minimum steel 0.0018 b h (407.6.1.1). The thickness is raised in 50 mm steps until the shear checks pass. Deep-cap (strut-and-tie) design is not used.",true);
  return rep;}
}
}
