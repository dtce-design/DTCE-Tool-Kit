using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Text;using System.Runtime.InteropServices;
namespace BeamScheduleFormatter {
/* the window font of the iOS mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"): Inter (SIL Open Font License 1.1, fonts\Inter-OFL.txt).
   The font files ship beside the exe (fonts\Inter-*.ttf in the zip and the MSIX) and are loaded from there for this process only - nothing is installed on
   the computer. GDI+ finds them through the private font collection, GDI (TextRenderer, native controls) through AddFontResourceEx with FR_PRIVATE.
   v16.10.3 (owner, 14 December 2026: Trend Micro flagged the Store exe; "ayusin mo, dapat di nagpapakitang ganon"): fonts are no longer copied into
   unmanaged memory and registered from there (AddFontMemResourceEx), a pattern antivirus heuristics watch for. Without the files the app falls back
   to the system font. Reports keep their own font (Bahnschrift). Create window fonts through AppFonts.Make (or UiScale.Regular / Semibold); a font
   made by family name alone would not find Inter. */
static class AppFonts {
 [DllImport("gdi32.dll",CharSet=CharSet.Unicode)] static extern int AddFontResourceEx(string name,uint fl,IntPtr res);const uint FR_PRIVATE=0x10;
 static PrivateFontCollection collection;static bool tried;static readonly object gate=new object();
 static readonly Dictionary<string,FontFamily> families=new Dictionary<string,FontFamily>(StringComparer.OrdinalIgnoreCase);
 internal const string Regular="Inter",Medium="Inter Medium",SemiBold="Inter SemiBold";
 /* Mono (Linux tests) cannot measure fonts of a private collection: there the system Inter is used by name when it is installed */
 static readonly bool mono=Type.GetType("Mono.Runtime")!=null;static bool monoInter;
 static void Load(){lock(gate){if(tried)return;tried=true;if(mono){try{using(var ff=new FontFamily(Regular))monoInter=ff.Name==Regular;}catch(Exception){monoInter=false;}return;}try{var pfc=new PrivateFontCollection();int n=0;
    foreach(var path in Files()){pfc.AddFontFile(path);
      try{AddFontResourceEx(path,FR_PRIVATE,IntPtr.Zero);}catch(Exception){/* not Windows (tests on Linux): GDI+ only */}n++;}
    if(n==0){pfc.Dispose();return;}collection=pfc;foreach(var f in pfc.Families)families[f.Name]=f;}catch(Exception){collection=null;}}}
 /* fonts\Inter-*.ttf beside the exe (the Store package and the zip carry them) */
 static List<string> Files(){var list=new List<string>();string dir;try{dir=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(AppFonts).Assembly.Location),"fonts");}catch(Exception){return list;}
  foreach(var name in new[]{"Inter-Regular.ttf","Inter-Medium.ttf","Inter-SemiBold.ttf","Inter-Bold.ttf"}){var path=System.IO.Path.Combine(dir,name);if(System.IO.File.Exists(path))list.Add(path);}return list;}
 /* true when Inter was loaded (its files are beside the exe) */
 internal static bool Available{get{Load();return monoInter||families.ContainsKey(Regular);}}
 internal static FontFamily Family(string name){Load();FontFamily f;return name!=null&&families.TryGetValue(name,out f)?f:null;}
 internal static Font Make(string family,float size,FontStyle style=FontStyle.Regular,GraphicsUnit unit=GraphicsUnit.Point){var f=Family(family);
  if(f!=null){var st=style;if(!f.IsStyleAvailable(st)){/* Inter SemiBold / Medium have only their own weight: bold maps to Inter Bold */if((st&FontStyle.Bold)!=0&&Family(Regular)!=null&&Family(Regular).IsStyleAvailable(st)){f=Family(Regular);}
    else if(f.IsStyleAvailable(FontStyle.Regular)&&(st&~(FontStyle.Underline|FontStyle.Strikeout))==FontStyle.Regular){}}
   try{return new Font(f,size,style,unit);}catch(ArgumentException){try{return new Font(f,size,FontStyle.Regular|(style&(FontStyle.Underline|FontStyle.Strikeout)),unit);}catch(ArgumentException){}}}
  return new Font(family,size,style,unit);}
}
}
