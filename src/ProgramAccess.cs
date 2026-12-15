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
 public static bool ValidMask(int mask){return mask>0&&(mask&~All)==0;}
 public static bool Allows(int mask,int program){if(program==WindDesign||program==EarthquakeRsa||program==LoadCombinations)return (mask&DesignLoads)!=0;if(program==BeamFormatter||program==SlabFormatter)return (mask&Formatters)!=0;return program==ProjectInformation||Array.IndexOf(Ids,program)>=0&&(mask&program)==program;}
 // Preserve the two formatters in old BA3 grants. New design programs need explicit approval.
 public static int LegacyMask(int mask){return mask|((mask&BeamFormatter)!=0?SlabFormatter:0);}
}
}
