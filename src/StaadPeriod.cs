using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* the period STAAD calculated, read from the .ANL, checked against the app's Method A period, and the allowable story drift factors for
   PRINT STORY DRIFT (owner, 30 November 2026: "kapag nagload ako ng analysis icheck din yung period calculated ng staad icompare sa computation
   natin, icheck din yung allowable drift factor natin para maisama sa print story drift pati yung wind 0.0025 or 0.0020 ata icheck mo sa sources").
   - NSCP 2015 208.5.2.2: Method A T = Ct hn^(3/4); Method B (the structure's own period, as STAAD's Rayleigh / modal period) may be used but
     not more than 30 % above Method A in Zone 4 and 40 % above it in Zone 2.
   - NSCP 2015 208.6.4.2: the maximum inelastic response displacement dM = 0.7 R dS shall not exceed 0.025 h (T < 0.7 s) or 0.020 h
     (T >= 0.7 s). STAAD's PRINT STORY DRIFT f prints the elastic drift dS, so the factor given to it is 0.025 / (0.7 R) or 0.020 / (0.7 R).
   - Wind: NSCP 2015 gives no wind drift limit; h/400 (0.0025) is the usual serviceability limit (ASCE 7 Appendix C commentary: h/600 to
     h/400), h/500 (0.0020) the stricter choice. */
sealed class StaadPeriodLine {public string Dir="";public double T;public string Kind="";public string Text="";}
sealed class PeriodCheckRow {public string Dir;public double Ta,TStaad,Ratio,Limit,TUsed;public bool OverLimit;public string Source;}
static class StaadPeriod {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static readonly Regex Seismic=new Regex(@"PERIOD\b[^\r\n=]*?\bFOR\s+([XYZ])\b[^\r\n=]*=\s*([0-9]*\.?[0-9]+(?:[Ee][+-]?\d+)?)\s*SEC",RegexOptions.IgnoreCase);
 /* the period lines of an .ANL: the UBC / IBC load generation ("TIME PERIOD FOR X ... = 0.53 SEC") and the first modes of a modal analysis */
 internal static List<StaadPeriodLine> Read(string anl){var list=new List<StaadPeriodLine>();var lines=(anl??"").Replace("\r","").Split('\n');bool modes=false;int modeRows=0;
  for(int i=0;i<lines.Length;i++){string raw=lines[i],line=raw.Trim().Trim('*').Trim();if(line=="")continue;
   if(Regex.IsMatch(line,@"^\d+\.\s"))continue;/* input echo */
   var m=Seismic.Match(line);if(m.Success){var p=new StaadPeriodLine{Dir=m.Groups[1].Value.ToUpperInvariant(),T=double.Parse(m.Groups[2].Value,NumberStyles.Float,Ci),Kind=Regex.IsMatch(line,@"IBC",RegexOptions.IgnoreCase)?"IBC":Regex.IsMatch(line,@"UBC",RegexOptions.IgnoreCase)?"UBC":"seismic",Text=line};list.Add(p);continue;}
   if(Regex.IsMatch(line,@"CALCULATED\s+FREQUENCIES",RegexOptions.IgnoreCase)){modes=true;modeRows=0;continue;}
   if(modes){var t=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);double a,b,c;int mode;
    if(t.Length>=3&&int.TryParse(t[0],NumberStyles.None,Ci,out mode)&&double.TryParse(t[1],NumberStyles.Float,Ci,out a)&&double.TryParse(t[2],NumberStyles.Float,Ci,out b)){if(modeRows<3)list.Add(new StaadPeriodLine{Dir="mode "+mode,T=b,Kind="modal",Text=line});modeRows++;if(modeRows>=200)modes=false;continue;}
    if(modeRows>0&&!Regex.IsMatch(line,@"MODE|FREQUENC|PERIOD|ACCURACY|CYCLES",RegexOptions.IgnoreCase))modes=false;}}
  return list;}
 /* the lines kept in the sheet (the .ANL itself is not stored) */
 internal static string Keep(string anl){var b=new StringBuilder();foreach(var p in Read(anl))b.Append(p.Text).Append("\r\n");return b.ToString();}
 /* Method B cap of NSCP 2015 208.5.2.2: 1.30 Ta in Zone 4, 1.40 Ta in Zone 2 (and 3) */
 internal static double CapFactor(int zone){return zone>=4?1.30:1.40;}
 /* STAAD's period per direction against the app's Method A period */
 internal static List<PeriodCheckRow> Check(List<StaadPeriodLine> lines,double ta,int zone){var rows=new List<PeriodCheckRow>();if(ta<=0)return rows;double cap=CapFactor(zone);
  var seismic=lines.Where(l=>l.Kind!="modal").GroupBy(l=>l.Dir).Select(g=>g.Last()).ToList();
  var use=seismic.Count>0?seismic:lines.Where(l=>l.Kind=="modal").Take(1).ToList();
  foreach(var l in use){var r=new PeriodCheckRow{Dir=l.Kind=="modal"?l.Dir+" (modal)":l.Dir,Ta=ta,TStaad=l.T,Ratio=l.T/ta,Limit=cap*ta,Source=l.Kind};r.OverLimit=l.T>r.Limit+1e-9;r.TUsed=Math.Min(l.T,r.Limit);rows.Add(r);}
  return rows;}
 /* the drift limit ratio of 208.6.4.2 for the period T */
 internal static double SeismicLimit(double t){return t<0.7?0.025:0.020;}
 /* the factor for PRINT STORY DRIFT of the EQ cases (elastic dS): limit / (0.7 R); NaN without R or T */
 internal static double SeismicFactor(double t,double r){return t>0&&r>0?SeismicLimit(t)/(0.7*r):double.NaN;}
 internal static string F(double v){return v.ToString("0.#####",Ci);}
}
}
