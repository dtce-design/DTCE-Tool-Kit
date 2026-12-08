using System;using System.Collections.Generic;using System.Linq;using System.Text.RegularExpressions;
/* Plain definitions of the RCDC code reference items (owner, 7 December 2026: "ilagay ang definitions") */
static class CodeTerms{
 static readonly string[][] Terms={
  /* columns and walls (owner, 8 December 2026: "design criteria isama yung definition explanation?") */
  new[]{@"min.*longitudinal|longitudinal.*min","Least main bar area of the column, 1 % of the gross area (Ag)"},
  new[]{@"max.*longitudinal|longitudinal.*max","Largest main bar area of the column, 6 % of Ag in special frames (8 % otherwise)"},
  new[]{@"slender","When the column must be designed for its length (second-order moments)"},
  new[]{@"effective\s*length|\bk\s*factor","Length factor k for buckling, from the end restraint"},
  new[]{@"magnif","Increase of the end moments for slender columns (P-delta)"},
  new[]{@"eccentric|min(imum)?\s*moment","Least moment the column is designed for, Pu (15 + 0.03h) mm"},
  new[]{@"stability|sway","Stability index Q: whether the storey sways (Q > 0.05)"},
  new[]{@"biaxial|interaction","Strength under axial load with moments about both axes"},
  new[]{@"axial","Largest design axial strength, φPn,max"},
  new[]{@"strong\s*column|weak\s*beam|6/5|1\.2","Columns stronger than the beams at a joint: ΣMnc ≥ 1.2 ΣMnb"},
  new[]{@"joint","Shear through the beam-column joint and its strength"},
  new[]{@"transverse|link|hoop|tie","Size and spacing of ties and hoops"},
  new[]{@"boundary","Confined ends of a structural wall"},
  new[]{@"wall","Structural wall reinforcement and strength"},
  /* slabs */
  new[]{@"thick|depth","Least slab thickness, so deflection need not be computed"},
  new[]{@"deflect","Computed deflection against the allowed limit"},
  new[]{@"distribut|shrinkage|temperature","Bars across the main bars against shrinkage and temperature"},
  new[]{@"two[- ]way\s*slab|coefficient","Moments of two-way slabs from the code method"},
  new[]{@"^pt\s*max","Maximum tension steel ratio"},
  new[]{@"^pt\s*min","Minimum tension steel ratio (seismic beam)"},
  new[]{@"^as\s*,?\s*min\s*\(flex","Minimum flexural steel"},
  new[]{@"^as\s*,?\s*min","Minimum steel (or 4/3 of As required)"},
  new[]{@"^vc\b","Shear strength of the concrete"},
  new[]{@"^asv\b","Stirrup area for shear and torsion"},
  new[]{@"min(imum)?\s*shear","Minimum stirrup area"},
  new[]{@"max(imum)?\s*stirrup","Largest stirrup spacing"},
  new[]{@"torsion","Stirrups and longitudinal bars for torsion"},
  new[]{@"side\s*face|skin","Side face bars of deep beams"},
  new[]{@"^tcr\b|^tth\b","Torsion below which torsion may be neglected"},
  new[]{@"^fs\s*,?\s*perm","Allowable steel stress at service"},
  new[]{@"^fc\s*,?\s*perm","Allowable concrete stress at service"},
  new[]{@"^wcr\b|crack\s*width","Crack width"},
  new[]{@"^sclc\b|confin","Hoop spacing in the confinement zone"},
  new[]{@"strength\s*reduction","φ for tension-controlled sections"},
  new[]{@"punch|two[- ]way","Punching (two-way) shear"},
  new[]{@"one[- ]way","One-way (beam) shear"},
  new[]{@"bearing","Bearing on the concrete"},
  new[]{@"develop","Development length of the bars"},
  new[]{@"cover","Concrete cover"},
  new[]{@"sliding","Safety against sliding"},
  new[]{@"overturn","Safety against overturning"},
  new[]{@"flexure|moment","Bending strength"},
  new[]{@"minimum steel|^ast\s*min","Minimum steel"},
  new[]{@"spacing","Bar spacing limits"},
  new[]{@"shear","Shear strength"}};
 internal static string Of(string item){var s=(item??"").Trim().ToLowerInvariant();foreach(var t in Terms)if(Regex.IsMatch(s,t[0]))return t[1];return "";}
 internal static List<string[]> Rows(IEnumerable<string[]> refs){return refs.Select(r=>new[]{r[0],Of(r[0]),r.Length>1?r[1]:""}).ToList();}
}
