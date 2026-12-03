using System;
namespace BeamScheduleFormatter {
sealed class ReportPaperScope:IDisposable {
 [ThreadStatic]static int depth;internal static bool Active{get{return depth>0;}}internal static readonly DesktopPalette Palette=new DesktopPalette(false);bool disposed;
 internal ReportPaperScope(){depth++;}
 /* report paper type (owner, 30 November 2026: "LAHAT NG REPORT BODY 7PT, GUMAMIT DIN NG MEDYO SLIM NA TEXT FONT BAHNSCHRIFT"): while a report page is
    laid out or drawn, text uses Bahnschrift SemiCondensed (Windows 10 / 11; Bahnschrift, then Segoe UI where it is missing) and body text is 7 pt;
    the app's windows keep Segoe UI */
 static string family;
 internal static string ReportFamily{get{if(family==null){family="Segoe UI";foreach(var name in new[]{"Bahnschrift SemiCondensed","Bahnschrift"}){try{using(var f=new System.Drawing.FontFamily(name)){if(f.Name==name){family=name;break;}}}catch(Exception){}}}return family;}}
 /* the diameter sign on report paper (owner, 3 December 2026, screenshot of "4-Ø32": read as a zero): Bahnschrift draws the capital Ø as a
    narrow slashed zero, so report text draws the lowercase ø, clearly smaller than the digits. Only drawn text changes (ø is narrower than Ø, so
    measured lines still fit); the strings, parsers and saved data keep Ø */
 internal static string Glyphs(string s){return s!=null&&Active&&s.IndexOf('\u00D8')>=0&&ReportFamily.StartsWith("Bahnschrift",StringComparison.Ordinal)?s.Replace('\u00D8','\u00F8'):s;}
 internal static string Font{get{return Active?ReportFamily:"Segoe UI";}}
 /* the 7.5 pt body size of the older reports is 7 pt on paper */
 internal static float Body{get{return Active?7f:7.5f;}}
 /* every report font is scaled by 6/7 on paper (owner, 30 November 2026: "GAWIN PT 6 LAHAT NG BODY NG REPORT TO SAVE SPACE. AT ISUNOD LAHAT NG FONT
    SIZE DITO"; supersedes the 7 pt minimum): 7 pt body -> 6 pt, headings and titles in the same proportion.
    Owner, 1 December 2026: "gawin pong pt7 yung reports", then "6.5pt" (supersedes the 6 pt of 30 November): body 6.5 pt on paper,
    headings and titles in the same proportion */
 /* 7 pt on paper (owner, 1 December 2026: "gawin pt 7"; supersedes the 6.5 pt of v14.1.6) */
 internal const float Ratio=1f;
 internal static float Size(float size){return Active?size*Ratio:size;}
 internal static System.Drawing.Font MakeFont(float size){return new System.Drawing.Font(Font,Size(size));}
 internal static System.Drawing.Font MakeFont(float size,System.Drawing.FontStyle style){return new System.Drawing.Font(Font,Size(size),style);}
 internal static System.Drawing.Font MakeFont(float size,System.Drawing.GraphicsUnit unit){return new System.Drawing.Font(Font,Size(size),unit);}
 internal static System.Drawing.Font MakeFont(float size,System.Drawing.FontStyle style,System.Drawing.GraphicsUnit unit){return new System.Drawing.Font(Font,Size(size),style,unit);}public void Dispose(){if(disposed)return;disposed=true;depth--;}
}
}
