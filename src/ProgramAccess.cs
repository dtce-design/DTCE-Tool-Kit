using System;
namespace BeamScheduleFormatter {
static class ProgramAccess {
 public const int BeamFormatter=1,ProgramOfWorks=2,SpliceDevelopmentHooks=4,ProjectInformation=8,PurlinDesign=16,TrussConnections=32,SlabFormatter=64,WindDesign=128,BeamDeflection=256,
  /* workspaces that had no checkbox of their own (owner, 20 November 2026, "kulang?") */TrussSupport=512,StrapFoundation=1024,EarthquakeRsa=2048,BarBendingSchedule=4096,/* owner, 22 November 2026: staircase design sheet */StaircaseDesign=8192,/* owner, 25 November 2026: NSCP 2015 load combinations for STAAD */LoadCombinations=16384;
 public const int All=BeamFormatter|ProgramOfWorks|SpliceDevelopmentHooks|PurlinDesign|TrussConnections|SlabFormatter|WindDesign|BeamDeflection|TrussSupport|StrapFoundation|EarthquakeRsa|BarBendingSchedule|StaircaseDesign|LoadCombinations;
 public static readonly int[] Ids={BeamFormatter,SlabFormatter,ProgramOfWorks,BarBendingSchedule,SpliceDevelopmentHooks,PurlinDesign,TrussConnections,TrussSupport,StrapFoundation,WindDesign,EarthquakeRsa,BeamDeflection,StaircaseDesign,LoadCombinations};
 public static readonly string[] Names={"Beam Schedule Formatter","Slab Schedule Formatter","Bill of Quantities / Estimators","Bar Bending Schedule","Splice, Development & Hooks","Purlin Design","Truss Connections","Truss Support on RC","Strap Foundation","Wind Load (NSCP 2015)","Earthquake Load & RSA Curve Builder","Beam Deflection Check","Staircase Design","Load Combinations (NSCP 2015)"};
 /* Design Loads (owner, 26 November 2026, "Design Loads isang access code"): Wind, Earthquake and Load Combinations are one grant -
    any of the three bits opens all three (older codes keep working); the generator offers one "Design Loads" choice with all three */
 public const int DesignLoads=WindDesign|EarthquakeRsa|LoadCombinations;
 /* Schedule Formatters (owner, 15 December 2026, "yung sa formatter isang access code na yun"): Beam, Slab, Column and Foundation Formatters are one grant -
    either bit opens all four (older codes keep working); the generator offers one "Schedule Formatters" choice */
 public const int Formatters=BeamFormatter|SlabFormatter;
 public static readonly int[] Choices={Formatters,ProgramOfWorks,BarBendingSchedule,SpliceDevelopmentHooks,PurlinDesign,TrussConnections,TrussSupport,StrapFoundation,DesignLoads,BeamDeflection,StaircaseDesign};
 public static readonly string[] ChoiceNames={"Schedule Formatters (Beam, Slab, Column, Foundation)","Bill of Quantities / Estimators","Bar Bending Schedule","Splice, Development & Hooks","Purlin Design","Truss Connections","Truss Support on RC","Foundations (Strap Foundation, Pile Capacity, Pile Cap)","Design Loads","Beam Design (with deflection), STAAD and Structural Report","Staircase Design"};
 /* one grant opens the Structural Report (columns, slabs, beams), the STAAD workspace and the Beam Deflection Check (owner, 2 December 2026: "isang access na lang itong structural reports") */
 public static int ForSheet(string type){return type=="Wind-Design"?WindDesign:type=="RSA-Curve"?EarthquakeRsa:type=="Purlin-Design"?PurlinDesign:type=="Beam-Deflection"||type=="Beam-Design"?BeamDeflection:type=="Truss-Support"?TrussSupport:type=="Strap-Footing"||type=="Pile-Capacity"||type=="Pile-Cap"?StrapFoundation:type=="Staircase-Design"?StaircaseDesign:type=="Load-Combinations"||type=="Live-Loads"||type=="Dead-Loads"?LoadCombinations:TrussConnections;}

 /* every workspace, grouped, with a sub check box each (owner, 19 December 2026: "lagyan mo ng every workspace ... i group mo sila tapos lagyan mo ng
    sub checkbox lalo na sa design sheets"); the same list in the web generator (mobile/app.mjs) and the iPhone app (ios/DTCEAccess/AccessView.swift).
    Level 0 / 1 rows followed by deeper rows are group headings (mask 0 = the rows under them); rows with the same mask are one access and check together. */
 public struct Workspace {public int Level;public string Name;public int Mask;public Workspace(int level,string name,int mask){Level=level;Name=name;Mask=mask;}}
 public static readonly Workspace[] Workspaces={
  new Workspace(0,"Schedule Formatters",0),
  new Workspace(1,"Beam Schedule Formatter",Formatters),new Workspace(1,"Slab Schedule Formatter",Formatters),new Workspace(1,"Column Schedule Formatter",Formatters),new Workspace(1,"Foundation Formatter",Formatters),
  new Workspace(0,"Bill of Quantities",0),
  new Workspace(1,"Bill of Quantities / Estimators",ProgramOfWorks),new Workspace(1,"Bar Bending Schedule",BarBendingSchedule),
  new Workspace(0,"Design Sheets",0),
  new Workspace(1,"Design Loads",0),
  new Workspace(2,"Live Loads",DesignLoads),new Workspace(2,"Dead Loads",DesignLoads),new Workspace(2,"Wind Load (NSCP 2015)",DesignLoads),new Workspace(2,"Earthquake Load & RSA Curve Builder",DesignLoads),new Workspace(2,"Load Combinations (NSCP 2015)",DesignLoads),
  new Workspace(1,"Foundations",0),
  new Workspace(2,"Strap Foundation",StrapFoundation),new Workspace(2,"Pile Capacity",StrapFoundation),new Workspace(2,"Pile Cap Design",StrapFoundation),
  new Workspace(1,"Trusses",0),
  new Workspace(2,"Truss Connections",TrussConnections),new Workspace(2,"Truss Support on RC",TrussSupport),
  new Workspace(1,"Beam Design (with deflection)",BeamDeflection),new Workspace(1,"Purlin Design",PurlinDesign),new Workspace(1,"Splice, Development & Hooks",SpliceDevelopmentHooks),new Workspace(1,"Staircase Design",StaircaseDesign),
  new Workspace(0,"STAAD and Structural Report",0),
  new Workspace(1,"STAAD (Beam Offsets, Floor Diaphragm)",BeamDeflection),new Workspace(1,"Structural Report (RCDC / SFA)",BeamDeflection)};
 /* the access of row i: its own mask, or for a heading every row under it */
 public static int WorkspaceMask(int i){if(Workspaces[i].Mask!=0)return Workspaces[i].Mask;int m=0;for(int j=i+1;j<Workspaces.Length&&Workspaces[j].Level>Workspaces[i].Level;j++)m|=Workspaces[j].Mask;return m;}
 public static bool ValidMask(int mask){return mask>0&&(mask&~All)==0;}
 public static bool Allows(int mask,int program){if(program==WindDesign||program==EarthquakeRsa||program==LoadCombinations)return (mask&DesignLoads)!=0;if(program==BeamFormatter||program==SlabFormatter)return (mask&Formatters)!=0;return program==ProjectInformation||Array.IndexOf(Ids,program)>=0&&(mask&program)==program;}
 // Preserve the two formatters in old BA3 grants. New design programs need explicit approval.
 public static int LegacyMask(int mask){return mask|((mask&BeamFormatter)!=0?SlabFormatter:0);}
}
}
