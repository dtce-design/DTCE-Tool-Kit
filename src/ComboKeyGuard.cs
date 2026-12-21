using System;using System.Linq;using System.Runtime.CompilerServices;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Dropdown cells keep their value under the arrow keys and the mouse wheel (owner, 23 November 2026: "sa mga drop down box mejo mahirap
   or prone to error kasi kapag copy paste ko tapos down arrow bababa yung size"). While a dropdown cell is being edited and its list is
   closed, Up / Down (and Page Up / Page Down) finish the edit and move to the row above / below instead of changing the size, and the
   mouse wheel scrolls nothing. Alt+Down or F4 still opens the list; inside an open list the arrows choose as usual.
   Search and Enter (owner, 18 December 2026: "sa drop down sa boq di pwede magsearch tapos kapag nag enter di naman nagiinput"): typing in a
   dropdown cell searches its list (start of the text, then start of a word, then anywhere; Backspace edits, the search shows above the cell)
   and opens the list on the match; Enter takes the highlighted item - also one only hovered with the mouse - writes it into the cell and
   moves to the row below (Shift+Enter: above), as Enter does in a text cell. Only items of the list can be chosen.
   Typed marks (owner, 19 December 2026: "allow maginput ng beam/col/slab/ftg mark, kasi kapag naginput ako tapos lumipat ng cell di
   naman nagpapakita yung mark"): the search no longer opens the list - an open list dropped the typed choice when another cell was
   clicked - so the match stays in the cell when the user clicks or tabs away; an exact item wins over a longer one ("B1" before "B10").
   In typed dropdowns (DropDown style, e.g. BEAM MARK) Enter keeps the typed text, an item differing only in case is used as listed,
   and a typed value not in the list is added to that cell's list so it shows instead of a blank cell. */
static class ComboKeyGuard {
 static readonly ConditionalWeakTable<DataGridView,object> attached=new ConditionalWeakTable<DataGridView,object>();
 internal static void Attach(DataGridView grid){if(grid==null)return;object seen;if(attached.TryGetValue(grid,out seen))return;attached.Add(grid,new object());
  grid.EditingControlShowing+=(s,e)=>{var combo=e.Control as ComboBox;if(combo==null)return;Style(grid,combo);combo.KeyDown-=OnKeyDown;combo.KeyDown+=OnKeyDown;combo.KeyPress-=OnKeyPress;combo.KeyPress+=OnKeyPress;combo.Leave-=OnLeave;combo.Leave+=OnLeave;Reset(combo);combo.MouseWheel-=OnWheel;combo.MouseWheel+=OnWheel;combo.TextChanged-=OnText;combo.TextChanged+=OnText;};
  grid.CellParsing+=(s,e)=>{var cell=ComboCell(grid,e.RowIndex,e.ColumnIndex);if(cell==null||!Typed(grid))return;var text=e.Value as string;if(string.IsNullOrWhiteSpace(text))return;e.Value=Keep(cell,text.Trim());e.ParsingApplied=true;};
  grid.CellEndEdit+=(s,e)=>{var cell=ComboCell(grid,e.RowIndex,e.ColumnIndex);if(cell==null)return;var text=cell.Value as string;if(string.IsNullOrWhiteSpace(text))return;string kept=Keep(cell,text);if(kept!=text)cell.Value=kept;grid.InvalidateCell(cell);};}
 /* Typed mark columns (owner, 20 December 2026: "bat di padin pwede mag type sa slab mark? paki check na din sa iba"): only BEAM MARK set
    its dropdown to DropDown; SLAB MARK and the column / footing / wall footing Schedule mark stayed pick-only lists, so a typed mark was
    never kept. A column marked here edits as DropDown (text box + list): the typed mark is kept (added to the cell's list), a listed mark
    differing only in case is used as listed, and the list still completes and opens. Other columns sharing the editing control go back
    to DropDownList. */
 static readonly ConditionalWeakTable<DataGridViewColumn,object> typedColumns=new ConditionalWeakTable<DataGridViewColumn,object>();
 static readonly ConditionalWeakTable<ComboBox,object> madeTyped=new ConditionalWeakTable<ComboBox,object>();
 internal static void AllowTyping(DataGridViewComboBoxColumn column){if(column==null)return;object seen;if(!typedColumns.TryGetValue(column,out seen))typedColumns.Add(column,new object());}
 internal static bool AllowsTyping(DataGridViewColumn column){object seen;return column!=null&&typedColumns.TryGetValue(column,out seen);}
 static void Style(DataGridView grid,ComboBox combo){var column=grid.CurrentCell==null?null:grid.CurrentCell.OwningColumn;object seen;
  try{if(AllowsTyping(column)){if(combo.DropDownStyle!=ComboBoxStyle.DropDown){string text=combo.Text;combo.DropDownStyle=ComboBoxStyle.DropDown;if(combo.Text!=text)combo.Text=text;}if(!madeTyped.TryGetValue(combo,out seen))madeTyped.Add(combo,new object());}
   else if(madeTyped.TryGetValue(combo,out seen)){madeTyped.Remove(combo);if(combo.DropDownStyle==ComboBoxStyle.DropDown)combo.DropDownStyle=ComboBoxStyle.DropDownList;}}catch(Exception){}}
 /* the marks still used by rows stay in the list when the list is rebuilt (a typed mark or one from an older file) */
 internal static void KeepUsed(DataGridViewComboBoxColumn column){if(column==null||column.DataGridView==null)return;var items=column.Items.Cast<object>().Select(i=>Convert.ToString(i)).ToList();
  foreach(DataGridViewRow row in column.DataGridView.Rows){if(row.IsNewRow)continue;var v=row.Cells[column.Index].Value as string;if(string.IsNullOrWhiteSpace(v)||items.Contains(v))continue;items.Add(v);column.Items.Add(v);}}
 static DataGridViewComboBoxCell ComboCell(DataGridView grid,int row,int col){if(row<0||col<0||row>=grid.Rows.Count||col>=grid.Columns.Count)return null;var cell=grid.Rows[row].Cells[col] as DataGridViewComboBoxCell;return cell!=null&&cell.DataSource==null?cell:null;}
 static bool Typed(DataGridView grid){var combo=grid.EditingControl as ComboBox;return combo!=null&&combo.DropDownStyle==ComboBoxStyle.DropDown;}
 /* the listed item when only the case differs; otherwise the text, added to this cell's list so the cell shows it */
 static string Keep(DataGridViewComboBoxCell cell,string text){if(!string.IsNullOrEmpty(cell.DisplayMember)||!string.IsNullOrEmpty(cell.ValueMember))return text;foreach(var item in cell.Items){var s=item as string;if(s==null)continue;if(s==text)return text;}
  foreach(var item in cell.Items){var s=item as string;if(s!=null&&string.Equals(s.Trim(),text.Trim(),StringComparison.OrdinalIgnoreCase))return s;}
  try{cell.Items.Add(text);}catch(Exception){}return text;}
 static DataGridView GridOf(Control c){var editing=c as IDataGridViewEditingControl;if(editing!=null&&editing.EditingControlDataGridView!=null)return editing.EditingControlDataGridView;for(var p=c.Parent;p!=null;p=p.Parent){var g=p as DataGridView;if(g!=null)return g;}return null;}
 static void OnKeyDown(object sender,KeyEventArgs e){var combo=sender as ComboBox;if(combo==null)return;
  if(e.KeyCode==Keys.Escape)Reset(combo);
  if(e.KeyCode==Keys.Enter&&!e.Alt&&!e.Control){e.Handled=true;e.SuppressKeyPress=true;Choose(combo,e.Shift?-1:1);return;}
  int step=e.KeyCode==Keys.Down?1:e.KeyCode==Keys.Up?-1:e.KeyCode==Keys.PageDown?10:e.KeyCode==Keys.PageUp?-10:0;
  /* a list opened by the click on the cell (not by Alt+Down / F4) does not take the arrows: the cell below / above, as in Excel (owner, 19 December 2026) */
  ClickOpen open;if(combo.DroppedDown&&!e.Alt&&!e.Control&&step!=0&&clickOpened.TryGetValue(combo,out open)){clickOpened.Remove(combo);try{combo.DroppedDown=false;}catch(Exception){}if(open.Index!=combo.SelectedIndex&&open.Index<combo.Items.Count){try{combo.SelectedIndex=open.Index;}catch(Exception){}}}
  else if((e.Alt||e.KeyCode==Keys.F4)&&combo.DroppedDown==false)clickOpened.Remove(combo);
  if(combo.DroppedDown||e.Alt||e.Control)return;if(step==0)return;
  e.Handled=true;e.SuppressKeyPress=true;var grid=GridOf(combo);if(grid==null||grid.CurrentCell==null)return;int col=grid.CurrentCell.ColumnIndex,row=grid.CurrentCell.RowIndex;
  try{grid.EndEdit();}catch(InvalidOperationException){}
  Move(grid,col,row,step);}
 static void Move(DataGridView grid,int col,int row,int step){
  int target=Math.Max(0,Math.Min(grid.Rows.Count-1,row+step));while(target>=0&&target<grid.Rows.Count&&!grid.Rows[target].Visible)target+=Math.Sign(step);
  if(target<0||target>=grid.Rows.Count||target==row)return;try{grid.CurrentCell=grid.Rows[target].Cells[col];}catch(InvalidOperationException){}}
 /* Enter: the highlighted item (the open list follows the mouse, so read the list's own selection), written into the cell, then the next row */
 static void Choose(ComboBox combo,int step){int pick=combo.DropDownStyle==ComboBoxStyle.DropDown&&!combo.DroppedDown?-1:Highlighted(combo);Reset(combo);try{if(combo.DroppedDown)combo.DroppedDown=false;}catch(Exception){}
  if(pick>=0&&pick<combo.Items.Count&&pick!=combo.SelectedIndex)combo.SelectedIndex=pick;
  var grid=GridOf(combo);if(grid==null||grid.CurrentCell==null)return;int col=grid.CurrentCell.ColumnIndex,row=grid.CurrentCell.RowIndex;
  try{grid.NotifyCurrentCellDirty(true);grid.CommitEdit(DataGridViewDataErrorContexts.Commit);grid.EndEdit();}catch(InvalidOperationException){}catch(ArgumentException){}
  Move(grid,col,row,step);}
 [StructLayout(LayoutKind.Sequential)] struct Rect{public int Left,Top,Right,Bottom;}
 [StructLayout(LayoutKind.Sequential)] struct ComboInfo{public int Size;public Rect Item,Button;public int State;public IntPtr Combo,Edit,List;}
 [DllImport("user32.dll")] static extern bool GetComboBoxInfo(IntPtr combo,ref ComboInfo info);
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window,int message,IntPtr w,IntPtr l);
 static int Highlighted(ComboBox combo){if(!combo.DroppedDown||!combo.IsHandleCreated)return combo.SelectedIndex;
  try{var info=new ComboInfo();info.Size=Marshal.SizeOf(typeof(ComboInfo));if(GetComboBoxInfo(combo.Handle,ref info)&&info.List!=IntPtr.Zero){int n=(int)SendMessage(info.List,0x188/*LB_GETCURSEL*/,IntPtr.Zero,IntPtr.Zero);if(n>=0&&n<combo.Items.Count)return n;}}
  catch(Exception){}return combo.SelectedIndex;}
 sealed class Search{internal string Text="";internal DateTime Last;internal bool Keyed;}
 static readonly ConditionalWeakTable<ComboBox,Search> searches=new ConditionalWeakTable<ComboBox,Search>();
 static ToolTip tip;
 sealed class ClickOpen{internal int Index;}
 static readonly ConditionalWeakTable<ComboBox,ClickOpen> clickOpened=new ConditionalWeakTable<ComboBox,ClickOpen>();
 /* the grid opened this list because the cell was clicked */
 internal static void ClickOpened(ComboBox combo){if(combo==null)return;clickOpened.Remove(combo);clickOpened.Add(combo,new ClickOpen{Index=combo.SelectedIndex});}
 static void Reset(ComboBox combo){Search st;if(searches.TryGetValue(combo,out st)){st.Text="";st.Keyed=false;}try{if(tip!=null)tip.Hide(combo);}catch(Exception){}}
 static void OnLeave(object sender,EventArgs e){var combo=sender as ComboBox;if(combo!=null)Reset(combo);}
 /* Typing (owner, 19 December 2026: "paki ayos talaga yung drop down tapos doon sa pagtytype"): a click opens the list, and typing into an
    open list was lost - clicking another cell cancels an open list, which puts back the item it had when it opened, and in typed dropdowns
    the item under the mouse replaced the typed text when the list closed. The first key typed now closes the list and keeps what is in the
    cell, then the typing goes on in the cell (the search tip shows the match). Typed dropdowns complete as in Excel: the rest of the first
    item that starts with the typed text is added and selected, so typing on replaces it, Backspace / Delete remove it and Enter takes it. */
 internal static void CloseKeeping(ComboBox combo){if(combo==null||!combo.DroppedDown)return;clickOpened.Remove(combo);
  if(combo.DropDownStyle==ComboBoxStyle.DropDownList){int index=combo.SelectedIndex;try{combo.DroppedDown=false;}catch(Exception){}if(index!=combo.SelectedIndex&&index<combo.Items.Count){try{combo.SelectedIndex=index;}catch(Exception){}}return;}
  string text=combo.Text;int start=combo.SelectionStart,length=combo.SelectionLength;try{combo.DroppedDown=false;}catch(Exception){}
  if(combo.Text!=text){combo.Text=text;}try{combo.Select(Math.Min(start,combo.Text.Length),Math.Min(length,Math.Max(0,combo.Text.Length-start)));}catch(Exception){}}
 /* the typed text plus the rest of the first item that starts with it; null when nothing completes it */
 internal static string Complete(string[] items,string typed){if(string.IsNullOrEmpty(typed)||items==null)return null;
  foreach(var item in items)if(item!=null&&string.Equals(item,typed,StringComparison.OrdinalIgnoreCase))return null;
  /* only one item may start with the text (owner, 21 December 2026: "magtytype pumupunta agad sa una"): marks share their prefix
     (2S-001, 2S-002 ...), so the first key filled the first mark; as in Excel, nothing is completed while several items match */
  string only=null;foreach(var item in items){if(item==null||item.Length<=typed.Length||!item.StartsWith(typed,StringComparison.OrdinalIgnoreCase))continue;if(only!=null&&!string.Equals(only,item,StringComparison.OrdinalIgnoreCase))return null;only=item;}
  return only==null?null:typed+only.Substring(typed.Length);}
 static void TypeInto(ComboBox combo,KeyPressEventArgs e){char ch=e.KeyChar;if(char.IsControl(ch)||combo.Items.Count==0)return;
  int start=Math.Min(combo.SelectionStart,combo.Text.Length),length=Math.Min(combo.SelectionLength,combo.Text.Length-start);if(start+length<combo.Text.Length)return;
  string typed=combo.Text.Substring(0,start)+ch;string full=Complete(Items(combo),typed);if(full==null)return;
  e.Handled=true;combo.Text=full;try{combo.Select(typed.Length,full.Length-typed.Length);}catch(Exception){}var grid=GridOf(combo);if(grid!=null){try{grid.NotifyCurrentCellDirty(true);}catch(Exception){}}}
 static void OnKeyPress(object sender,KeyPressEventArgs e){var combo=sender as ComboBox;if(combo==null)return;
  char ch=e.KeyChar;if(ch!='\b'&&char.IsControl(ch))return;CloseKeeping(combo);searches.GetValue(combo,c=>new Search()).Keyed=true;
  if(combo.DropDownStyle==ComboBoxStyle.DropDown){TypeInto(combo,e);return;}
  if(combo.DropDownStyle!=ComboBoxStyle.DropDownList||combo.Items.Count==0)return;
  e.Handled=true;clickOpened.Remove(combo);var st=searches.GetValue(combo,c=>new Search());var now=DateTime.UtcNow;
  if(ch=='\b'){if(st.Text.Length>0)st.Text=st.Text.Substring(0,st.Text.Length-1);}else{if((now-st.Last).TotalSeconds>3)st.Text="";st.Text+=ch;}
  st.Last=now;if(st.Text.Length==0){Reset(combo);return;}
  int found=Find(combo,st.Text);
  if(found>=0&&found!=combo.SelectedIndex){combo.SelectedIndex=found;var grid=GridOf(combo);if(grid!=null){try{grid.NotifyCurrentCellDirty(true);}catch(Exception){}}}
  try{if(tip==null)tip=new ToolTip{UseAnimation=false,UseFading=false};tip.Show("Search: "+st.Text+(found<0?"   (no match)":"   \u2192 "+combo.GetItemText(combo.Items[found])),combo,0,-combo.Height-4,4000);}catch(Exception){}}
 /* the user is typing in this grid's dropdown cell (owner, 19 December 2026: "ayaw mag search ng slab mark"): grids that commit a dropdown
    cell as soon as it changes (slab / column / footing / beam marks) wait for Enter or leaving the cell, so a recalculation after the
    first key no longer ends the edit and drops the search */
 internal static bool Searching(DataGridView grid){var combo=grid==null?null:grid.EditingControl as ComboBox;Search st;return combo!=null&&searches.TryGetValue(combo,out st)&&st.Keyed;}
 internal static int Find(ComboBox combo,string text){return Find(Items(combo),text);}
 static string[] Items(ComboBox combo){var items=new string[combo.Items.Count];for(int i=0;i<items.Length;i++)items[i]=combo.GetItemText(combo.Items[i])??"";return items;}
 /* the start of the item first, then the start of a word, then anywhere; case does not matter */
 internal static int Find(string[] items,string text){text=(text??"").Trim();if(text.Length==0||items==null)return -1;var cmp=StringComparison.OrdinalIgnoreCase;
  for(int i=0;i<items.Length;i++)if(string.Equals(items[i].Trim(),text,cmp))return i;
  for(int i=0;i<items.Length;i++)if(items[i].TrimStart().StartsWith(text,cmp))return i;
  for(int i=0;i<items.Length;i++){var t=items[i];for(int k=t.IndexOf(text,cmp);k>=0;k=k+1<t.Length?t.IndexOf(text,k+1,cmp):-1)if(k==0||!char.IsLetterOrDigit(t[k-1]))return i;}
  for(int i=0;i<items.Length;i++)if(items[i].IndexOf(text,cmp)>=0)return i;return -1;}
 /* a typed mark that completes nothing still marks the cell changed (the editing control reports only list choices), so it is kept when the cell is left */
 static void OnText(object sender,EventArgs e){var combo=sender as ComboBox;if(combo==null||combo.DropDownStyle!=ComboBoxStyle.DropDown||!combo.Focused)return;Search st;if(!searches.TryGetValue(combo,out st)||!st.Keyed)return;var grid=GridOf(combo);if(grid==null||grid.EditingControl!=combo||grid.IsCurrentCellDirty)return;try{grid.NotifyCurrentCellDirty(true);}catch(Exception){}}
 static void OnWheel(object sender,MouseEventArgs e){var combo=sender as ComboBox;var h=e as HandledMouseEventArgs;if(combo!=null&&h!=null&&!combo.DroppedDown)h.Handled=true;}
}
}
