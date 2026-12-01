using System;using System.Runtime.InteropServices;using System.Threading;
namespace BeamScheduleFormatter {
// Owner (19 November 2026, "excel sync paused" / "hindi nagwowork yung map backup items"): since v1.29 the linked workbook opens in
// the owner's own, visible Excel with its macros and events on. While Excel is busy - a cell is being edited, a dialog or the
// macro security notice is open, or a workbook macro is running - it rejects calls from the Tool Kit, and the sync stopped with
// "Excel sync paused". The Excel thread now registers an OLE message filter that waits and retries rejected calls, and a call
// refused because Excel is in edit mode is tried again for a while before the owner is asked to finish the edit in Excel.
[ComImport,Guid("00000016-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IOleMessageFilter {[PreserveSig]int HandleInComingCall(int callType,IntPtr caller,int tickCount,IntPtr interfaceInfo);[PreserveSig]int RetryRejectedCall(IntPtr callee,int tickCount,int rejectType);[PreserveSig]int MessagePending(IntPtr callee,int tickCount,int pendingType);}
sealed class ExcelBusyFilter:IOleMessageFilter {
 internal const int RetryMilliseconds=60000;
 [DllImport("ole32.dll")]static extern int CoRegisterMessageFilter(IOleMessageFilter filter,out IOleMessageFilter old);
 /* registers the filter on the calling STA thread (the Excel worker thread); harmless where COM is not available */
 internal static void Register(){try{IOleMessageFilter old;CoRegisterMessageFilter(new ExcelBusyFilter(),out old);}catch(Exception){}}
 public int HandleInComingCall(int callType,IntPtr caller,int tickCount,IntPtr interfaceInfo){return 0;}
 /* SERVERCALL_RETRYLATER (2): try again after 250 ms, for up to a minute; SERVERCALL_REJECTED: give up. While Retry runs, its one overall
    deadline also ends these waits (owner, 1 December 2026: the link must never hang - before, both layers retried, about an hour) */
 public int RetryRejectedCall(IntPtr callee,int tickCount,int rejectType){if(rejectType!=2||tickCount>=RetryMilliseconds||PastDeadline())return -1;return 250;}
 public int MessagePending(IntPtr callee,int tickCount,int pendingType){return 2;}
 internal const int CallRejected=unchecked((int)0x80010001),ExcelBusy=unchecked((int)0x800AC472),RetryLater=unchecked((int)0x8001010A);
 internal static bool IsBusy(Exception error){for(var e=error;e!=null;e=e.InnerException){var com=e as COMException;if(com!=null&&(com.ErrorCode==CallRejected||com.ErrorCode==ExcelBusy||com.ErrorCode==RetryLater))return true;}return false;}
 /* one deadline for all busy waits of a call made through Retry (the message filter above and the attempts below): about 45 s */
 internal static int DeadlineMilliseconds=45000,RestoreMilliseconds=8000;
 [ThreadStatic]static int deadline;[ThreadStatic]static bool deadlineSet;
 internal static bool PastDeadline(){return deadlineSet&&unchecked(Environment.TickCount-deadline)>=0;}
 /* runs work again while Excel answers "busy" (edit mode, an open dialog), until the overall deadline; then the busy error is thrown */
 internal static T Retry<T>(Func<T> work){bool outer=!deadlineSet;if(outer){deadline=unchecked(Environment.TickCount+DeadlineMilliseconds);deadlineSet=true;}
  try{for(int attempt=0;;attempt++){try{return work();}catch(Exception e){if(!IsBusy(e)||PastDeadline()||attempt>=1000)throw;Thread.Sleep(Math.Min(500,Math.Max(1,DeadlineMilliseconds/90)));}}}
  finally{if(outer)deadlineSet=false;}}
 /* runs one short call (restoring Excel's settings) with its own few seconds of busy retries, also after the deadline of a write passed */
 internal static bool TryBriefly(Action work,int milliseconds){int end=unchecked(Environment.TickCount+milliseconds);for(;;){try{work();return true;}catch(Exception e){if(!IsBusy(e)||unchecked(Environment.TickCount-end)>=0)return false;Thread.Sleep(250);}}}
 internal const string BusyMessage="Excel is busy - close any open dialog in Excel and finish or cancel the cell you are editing (Enter or Esc); the sync will retry. You can also use Sync to Excel or Map BACKUP items again.";
}
}
