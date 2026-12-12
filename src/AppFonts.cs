using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Text;using System.Runtime.InteropServices;
namespace BeamScheduleFormatter {
/* the window font of the iOS mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"): Inter (SIL Open Font License 1.1, src/fonts/Inter-OFL.txt),
   built into the app as resources and loaded for this process only - nothing is installed on the computer. GDI+ finds it through the private font
   collection, GDI (TextRenderer, native controls) through AddFontMemResourceEx. Reports keep their own font (Bahnschrift). Create window fonts through
   AppFonts.Make (or UiScale.Regular / Semibold); a font made by family name alone would not find Inter. */
static class AppFonts {
 [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr pbFont,uint cbFont,IntPtr pdv,ref uint pcFonts);
 static PrivateFontCollection collection;static bool tried;static readonly object gate=new object();
 static readonly Dictionary<string,FontFamily> families=new Dictionary<string,FontFamily>(StringComparer.OrdinalIgnoreCase);
 internal const string Regular="Inter",Medium="Inter Medium",SemiBold="Inter SemiBold";
 /* Mono (Linux tests) cannot measure fonts of a private collection: there the system Inter is used by name when it is installed */
 static readonly bool mono=Type.GetType("Mono.Runtime")!=null;static bool monoInter;
 static void Load(){lock(gate){if(tried)return;tried=true;if(mono){try{using(var ff=new FontFamily(Regular))monoInter=ff.Name==Regular;}catch(Exception){monoInter=false;}return;}try{var asm=typeof(AppFonts).Assembly;var pfc=new PrivateFontCollection();int n=0;
    foreach(var name in new[]{"Inter-Regular.ttf","Inter-Medium.ttf","Inter-SemiBold.ttf","Inter-Bold.ttf"}){using(var s=asm.GetManifestResourceStream(name)){if(s==null)continue;var data=new byte[s.Length];int read=0;while(read<data.Length){int r=s.Read(data,read,data.Length-read);if(r<=0)break;read+=r;}
      /* the memory stays allocated for the life of the process: both GDI+ and GDI keep reading it */IntPtr mem=Marshal.AllocCoTaskMem(data.Length);Marshal.Copy(data,0,mem,data.Length);pfc.AddMemoryFont(mem,data.Length);
      try{uint count=0;AddFontMemResourceEx(mem,(uint)data.Length,IntPtr.Zero,ref count);}catch(Exception){/* not Windows (tests on Linux): GDI+ only */}n++;}}
    if(n==0){pfc.Dispose();return;}collection=pfc;foreach(var f in pfc.Families)families[f.Name]=f;}catch(Exception){collection=null;}}}
 /* true when Inter was loaded (its resources are in this build) */
 internal static bool Available{get{Load();return monoInter||families.ContainsKey(Regular);}}
 internal static FontFamily Family(string name){Load();FontFamily f;return name!=null&&families.TryGetValue(name,out f)?f:null;}
 internal static Font Make(string family,float size,FontStyle style=FontStyle.Regular,GraphicsUnit unit=GraphicsUnit.Point){var f=Family(family);
  if(f!=null){var st=style;if(!f.IsStyleAvailable(st)){/* Inter SemiBold / Medium have only their own weight: bold maps to Inter Bold */if((st&FontStyle.Bold)!=0&&Family(Regular)!=null&&Family(Regular).IsStyleAvailable(st)){f=Family(Regular);}
    else if(f.IsStyleAvailable(FontStyle.Regular)&&(st&~(FontStyle.Underline|FontStyle.Strikeout))==FontStyle.Regular){}}
   try{return new Font(f,size,style,unit);}catch(ArgumentException){try{return new Font(f,size,FontStyle.Regular|(style&(FontStyle.Underline|FontStyle.Strikeout)),unit);}catch(ArgumentException){}}}
  return new Font(family,size,style,unit);}
}
}
