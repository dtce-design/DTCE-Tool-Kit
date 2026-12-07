using System;using System.Collections.Generic;using System.Linq;using System.Text.RegularExpressions;
/* Plain definitions of the RCDC code reference items (owner, 7 December 2026: "ilagay ang definitions") */
static class CodeTerms{
 static readonly string[][] Terms={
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
