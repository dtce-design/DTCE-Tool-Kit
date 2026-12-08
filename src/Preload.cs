using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
namespace BeamScheduleFormatter {
/* Background loading at start (owner, 8 December 2026: "dapat sa background kapag bagong open niloload na niya lahat"): while the
   Workspaces window opens, a low-priority background thread loads the libraries the app uses and compiles every method of the
   app ahead of time, so a workspace or design sheet opened later starts without the first-use delay. Windows themselves are not
   built here (WinForms windows belong to the window thread); nothing is read or changed in the project. */
static class Preload {
 static int started;
 internal static void Start(){
  if(Interlocked.Exchange(ref started,1)!=0)return;
  if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI"))||!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DTCE_NO_PRELOAD")))return;
  var thread=new Thread(Run){IsBackground=true,Priority=ThreadPriority.BelowNormal,Name="DTCE preload"};thread.Start();}
 static void Run(){
  try{
   var app=typeof(Preload).Assembly;
   foreach(var name in app.GetReferencedAssemblies()){try{Assembly.Load(name);}catch(Exception){}}
   Type[] types;try{types=app.GetTypes();}catch(ReflectionTypeLoadException e){types=e.Types;}
   const BindingFlags all=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
   foreach(var type in types){
    if(type==null||type.ContainsGenericParameters)continue;
    MethodBase[] methods;try{methods=type.GetMethods(all);}catch(Exception){continue;}
    foreach(var m in methods)Prepare(m);
    try{foreach(var c in type.GetConstructors(all))Prepare(c);}catch(Exception){}}}
  catch(Exception){}}
 static void Prepare(MethodBase m){
  if(m.IsAbstract||m.ContainsGenericParameters||(m.MethodImplementationFlags&(MethodImplAttributes.InternalCall|MethodImplAttributes.Runtime))!=0)return;
  if((m.Attributes&MethodAttributes.PinvokeImpl)!=0)return;
  try{RuntimeHelpers.PrepareMethod(m.MethodHandle);}catch(Exception){}}
}
}
