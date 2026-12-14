using System;
using System.Reflection;
using System.Threading;
namespace BeamScheduleFormatter {
/* Background loading at start (owner, 8 December 2026: "dapat sa background kapag bagong open niloload na niya lahat"): while the
   Workspaces window opens, a low-priority background thread loads the .NET libraries the app uses, so a workspace or design sheet
   opened later does not wait for them. Windows themselves are not built here (WinForms windows belong to the window thread); nothing is
   read or changed in the project.
   v16.10.3 (owner, 14 December 2026: Trend Micro flagged the Store exe; "ayusin mo, dapat di nagpapakitang ganon"): the sweep that
   compiled every method of the app through reflection (RuntimeHelpers.PrepareMethod over all types) was removed - a whole-assembly
   reflection walk at start is a pattern antivirus heuristics watch for. Only the referenced framework libraries are loaded now. */
static class Preload {
 static int started;
 internal static void Start(){
  if(Interlocked.Exchange(ref started,1)!=0)return;
  if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI"))||!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DTCE_NO_PRELOAD")))return;
  var thread=new Thread(Run){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="DTCE preload"};thread.Start();}
 static void Run(){
  try{foreach(var name in typeof(Preload).Assembly.GetReferencedAssemblies()){try{Assembly.Load(name);}catch(Exception){}}}
  catch(Exception){}}
}
}
