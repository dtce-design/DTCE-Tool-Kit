using System;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
// Owner (18 November 2026): pressing Right arrow to the last column (or scrolling to the end) left the right-most column
// partly hidden in every table. Windows sizes the horizontal scroll range before the vertical scroll bar appears (rows
// grow when they wrap), so the last column ends under the vertical bar. After the current cell changes, or the horizontal
// bar reaches its end, the whole current cell / last column is brought into view, refreshing the scroll range if needed.
static class GridFullColumn {
 internal static void Attach(DataGridView g){
  bool busy=false;
  Action<int> reveal=column=>{if(busy||g.IsDisposed||!g.IsHandleCreated||column<0||column>=g.ColumnCount||g.Columns[column].Frozen)return;busy=true;try{
    Func<int> overflow=()=>{var rect=g.GetColumnDisplayRectangle(column,false);if(rect.Width==0)return 0;int visible=g.DisplayRectangle.Right;return Math.Max(0,rect.Right-visible);};
    int need=overflow();if(need<=0)return;
    /* Never hide the start of the cell: when the column is wider than the visible area (e.g. a long pay-item column),
       only bring its left edge into view (owner, 18 November 2026: Map BACKUP items opened scrolled to the right). */
    var shown=g.GetColumnDisplayRectangle(column,false);int frozen=(g.RowHeadersVisible?g.RowHeadersWidth:0)+g.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible&&c.Frozen).Sum(c=>c.Width);
    if(g.Columns[column].Width>g.DisplayRectangle.Width-frozen)need=Math.Min(need,Math.Max(0,shown.Left-frozen));if(need<=0)return;int before=g.HorizontalScrollingOffset;
    try{g.HorizontalScrollingOffset=before+need;}catch(ArgumentException){}
    if(overflow()>0){var bars=g.ScrollBars;g.ScrollBars=ScrollBars.None;g.ScrollBars=bars;try{g.HorizontalScrollingOffset=g.HorizontalScrollingOffset+overflow();}catch(ArgumentException){}}
   }catch(InvalidOperationException){}finally{busy=false;}};
  Func<int> lastVisible=()=>{var last=g.Columns.GetLastColumn(DataGridViewElementStates.Visible,DataGridViewElementStates.None);return last==null?-1:last.Index;};
  g.CurrentCellChanged+=(s,e)=>{if(g.CurrentCell==null)return;int column=g.CurrentCell.ColumnIndex;try{g.BeginInvoke((Action)(()=>reveal(column)));}catch(InvalidOperationException){}};
  /* only when the user scrolled RIGHT to the end of the bar (owner, 2 December 2026: "kapag nagscroll ako pa right di na gumagana pabalik sa left" -
     every EndScroll, also after scrolling left, pushed the view back to the last column) */
  bool toRight=false;
  Func<bool> atEnd=()=>{try{var bar=typeof(DataGridView).GetProperty("HorizontalScrollBar",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(g,null) as ScrollBar;if(bar==null||!bar.Visible)return false;return g.HorizontalScrollingOffset>=bar.Maximum-bar.LargeChange+1-2;}catch(Exception){return false;}};
  g.Scroll+=(s,e)=>{if(e.ScrollOrientation!=ScrollOrientation.HorizontalScroll)return;
   if(e.Type!=ScrollEventType.EndScroll){toRight=e.NewValue>e.OldValue||e.Type==ScrollEventType.Last||e.Type==ScrollEventType.SmallIncrement||e.Type==ScrollEventType.LargeIncrement;if(e.Type==ScrollEventType.SmallDecrement||e.Type==ScrollEventType.LargeDecrement||e.Type==ScrollEventType.First)toRight=false;}
   if(!toRight||!atEnd())return;if(e.Type!=ScrollEventType.EndScroll&&e.Type!=ScrollEventType.Last&&e.Type!=ScrollEventType.SmallIncrement&&e.Type!=ScrollEventType.LargeIncrement)return;
   int last=lastVisible();if(last<0)return;var rect=g.GetColumnDisplayRectangle(last,false);if(rect.Width==0)return;try{g.BeginInvoke((Action)(()=>reveal(last)));}catch(InvalidOperationException){}};
 }
}
}
