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
 internal static string Font{get{return Active?ReportFamily:"Segoe UI";}}
 /* the 7.5 pt body size of the older reports is 7 pt on paper */
 internal static float Body{get{return Active?7f:7.5f;}}public void Dispose(){if(disposed)return;disposed=true;depth--;}
}
}
