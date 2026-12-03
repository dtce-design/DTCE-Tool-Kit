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
 /* the diameter sign on report paper (owner, 3 December 2026: "4-Ø32" read as a zero in Bahnschrift; "yung diameter palitan mo"; chose "Font with clear Ø",
    "yung malapit sa font pero same pa din"): report text keeps Ø in its strings (parsers, saved data, measuring); when it is drawn, each Ø is laid
    out as three no-break spaces and a Segoe UI Ø is drawn in that place on the same baseline */
 static string signFamily;
 static string SignFamily{get{if(signFamily==null){signFamily=System.Drawing.FontFamily.GenericSansSerif.Name;foreach(var n in new[]{"Segoe UI","Arial"}){try{using(var ff=new System.Drawing.FontFamily(n)){signFamily=ff.Name;break;}}catch(Exception){}}}return signFamily;}}
 const string Slot="\u00A0\u00A0\u00A0";
 internal static void Draw(System.Drawing.Graphics g,string s,System.Drawing.Font f,System.Drawing.Brush b,System.Drawing.RectangleF r){Draw(g,s,f,b,r,null);}
 internal static void Draw(System.Drawing.Graphics g,string s,System.Drawing.Font f,System.Drawing.Brush b,float x,float y){Draw(g,s,f,b,x,y,null);}
 internal static void Draw(System.Drawing.Graphics g,string s,System.Drawing.Font f,System.Drawing.Brush b,float x,float y,System.Drawing.StringFormat fmt){
  if(!Active||s==null||s.IndexOf('\u00D8')<0){if(fmt==null)g.DrawString(s,f,b,x,y);else g.DrawString(s,f,b,x,y,fmt);return;}
  /* a point layout is the same as a very large rectangle ending (Far) or centred (Center) at the point */
  var al=fmt==null?System.Drawing.StringAlignment.Near:fmt.Alignment;float x0=al==System.Drawing.StringAlignment.Far?x-100000:al==System.Drawing.StringAlignment.Center?x-50000:x;
  Draw(g,s,f,b,new System.Drawing.RectangleF(x0,y,100000,100000),fmt??System.Drawing.StringFormat.GenericDefault);}
 internal static void Draw(System.Drawing.Graphics g,string s,System.Drawing.Font f,System.Drawing.Brush b,System.Drawing.RectangleF r,System.Drawing.StringFormat fmt){
  if(!Active||s==null||s.IndexOf('\u00D8')<0){if(fmt==null)g.DrawString(s,f,b,r);else g.DrawString(s,f,b,r,fmt);return;}
  string t=s.Replace("\u00D8",Slot);if(fmt==null)g.DrawString(t,f,b,r);else g.DrawString(t,f,b,r,fmt);
  /* where each Ø went in the drawn text */var at=new System.Collections.Generic.List<int>();for(int i=0,k=0;i<s.Length;i++){if(s[i]=='\u00D8')at.Add(k);k+=s[i]=='\u00D8'?Slot.Length:1;}
  var color=b is System.Drawing.SolidBrush?((System.Drawing.SolidBrush)b).Color:System.Drawing.Color.Black;
  var ff=f.FontFamily;var st=f.Style;float em=f.GetHeight(g)*ff.GetEmHeight(st)/ff.GetLineSpacing(st),asc=em*ff.GetCellAscent(st)/ff.GetEmHeight(st);
  for(int a=0;a<at.Count;a+=32){var ranges=new System.Drawing.CharacterRange[Math.Min(32,at.Count-a)];for(int k=0;k<ranges.Length;k++)ranges[k]=new System.Drawing.CharacterRange(at[a+k],Slot.Length);
   using(var mf=fmt!=null?(System.Drawing.StringFormat)fmt.Clone():new System.Drawing.StringFormat()){mf.SetMeasurableCharacterRanges(ranges);var regions=g.MeasureCharacterRanges(t,f,r,mf);
    /* the Ø itself in Segoe UI (owner, 3 December 2026: chose "Font with clear Ø"; "yung malapit sa font pero same pa din"): a plain sans close to
       Bahnschrift whose Ø is round and clearly not a zero, same size and weight, narrowed to the semi-condensed width and set on the text's baseline */
    using(var sf=new System.Drawing.Font(SignFamily,f.Size,st,f.Unit))using(var brush=new System.Drawing.SolidBrush(color))using(var tf=(System.Drawing.StringFormat)System.Drawing.StringFormat.GenericTypographic.Clone()){
     var sfam=sf.FontFamily;float sem=sf.GetHeight(g)*sfam.GetEmHeight(st)/sfam.GetLineSpacing(st),sasc=sem*sfam.GetCellAscent(st)/sfam.GetEmHeight(st);
     float w=g.MeasureString("\u00D8",sf,System.Drawing.PointF.Empty,tf).Width;const float squeeze=0.86f;
     foreach(var rg in regions){var bb=rg.GetBounds(g);rg.Dispose();if(bb.Width<=0||bb.Height<=0)continue;
      var keep=g.Transform;g.TranslateTransform(bb.X+bb.Width/2,bb.Y+asc);g.ScaleTransform(squeeze,1);g.DrawString("\u00D8",sf,brush,-w/2,-sasc,tf);g.Transform=keep;}}}}}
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
