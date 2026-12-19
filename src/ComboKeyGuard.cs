using System;using System.Runtime.CompilerServices;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Dropdown cells keep their value under the arrow keys and the mouse wheel (owner, 23 November 2026: "sa mga drop down box mejo mahirap
   or prone to error kasi kapag copy paste ko tapos down arrow bababa yung size"). While a dropdown cell is being edited and its list is
   closed, Up / Down (and Page Up / Page Down) finish the edit and move to the row above / below instead of changing the size, and the
   mouse wheel scrolls nothing. Alt+Down or F4 still opens the list; inside an open list the arrows choose as usual.
   Search and Enter (owner, 18 December 2026: "sa drop down sa boq di pwede magsearch tapos kapag nag enter di naman nagiinput"): typing in a
   dropdown cell searches its list (start of the text, then start of a word, then anywhere; Backspace edits, the search shows above the cell)
   and opens the list on the match; Enter takes the highlighted item - also one only hovered with the mouse - writes it into the cell and
   moves to the row below (Shift+Enter: above), as Enter does in a text cell. Only items of the list can be chosen. */
static class ComboKeyGuard {
 static readonly ConditionalWeakTable<DataGridView,object> attached=new ConditionalWeakTable<DataGridView,object>();
 internal static void Attach(DataGridView grid){if(grid==null)return;object seen;if(attached.TryGetValue(grid,out seen))return;attached.Add(grid,new object());
  grid.EditingControlShowing+=(s,e)=>{var combo=e.Control as ComboBox;if(combo==null)return;combo.KeyDown-=OnKeyDown;combo.KeyDown+=OnKeyDown;combo.KeyPress-=OnKeyPress;combo.KeyPress+=OnKeyPress;combo.Leave-=OnLeave;combo.Leave+=OnLeave;Reset(combo);combo.MouseWheel-=OnWheel;combo.MouseWheel+=OnWheel;};}
 static DataGridView GridOf(Control c){var editing=c as IDataGridViewEditingControl;if(editing!=null&&editing.EditingControlDataGridView!=null)return editing.EditingControlDataGridView;for(var p=c.Parent;p!=null;p=p.Parent){var g=p as DataGridView;if(g!=null)return g;}return null;}
 static void OnKeyDown(object sender,KeyEventArgs e){var combo=sender as ComboBox;if(combo==null)return;
  if(e.KeyCode==Keys.Escape)Reset(combo);
  if(e.KeyCode==Keys.Enter&&!e.Alt&&!e.Control){e.Handled=true;e.SuppressKeyPress=true;Choose(combo,e.Shift?-1:1);return;}
  if(combo.DroppedDown||e.Alt||e.Control)return;
  int step=e.KeyCode==Keys.Down?1:e.KeyCode==Keys.Up?-1:e.KeyCode==Keys.PageDown?10:e.KeyCode==Keys.PageUp?-10:0;if(step==0)return;
  e.Handled=true;e.SuppressKeyPress=true;var grid=GridOf(combo);if(grid==null||grid.CurrentCell==null)return;int col=grid.CurrentCell.ColumnIndex,row=grid.CurrentCell.RowIndex;
  try{grid.EndEdit();}catch(InvalidOperationException){}
  Move(grid,col,row,step);}
 static void Move(DataGridView grid,int col,int row,int step){
  int target=Math.Max(0,Math.Min(grid.Rows.Count-1,row+step));while(target>=0&&target<grid.Rows.Count&&!grid.Rows[target].Visible)target+=Math.Sign(step);
  if(target<0||target>=grid.Rows.Count||target==row)return;try{grid.CurrentCell=grid.Rows[target].Cells[col];}catch(InvalidOperationException){}}
 /* Enter: the highlighted item (the open list follows the mouse, so read the list's own selection), written into the cell, then the next row */
 static void Choose(ComboBox combo,int step){int pick=Highlighted(combo);Reset(combo);try{if(combo.DroppedDown)combo.DroppedDown=false;}catch(Exception){}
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
 sealed class Search{internal string Text="";internal DateTime Last;}
 static readonly ConditionalWeakTable<ComboBox,Search> searches=new ConditionalWeakTable<ComboBox,Search>();
 static ToolTip tip;
 static void Reset(ComboBox combo){Search st;if(searches.TryGetValue(combo,out st))st.Text="";try{if(tip!=null)tip.Hide(combo);}catch(Exception){}}
 static void OnLeave(object sender,EventArgs e){var combo=sender as ComboBox;if(combo!=null)Reset(combo);}
 static void OnKeyPress(object sender,KeyPressEventArgs e){var combo=sender as ComboBox;if(combo==null||combo.DropDownStyle!=ComboBoxStyle.DropDownList||combo.Items.Count==0)return;
  char ch=e.KeyChar;if(ch!='\b'&&char.IsControl(ch))return;e.Handled=true;var st=searches.GetValue(combo,c=>new Search());var now=DateTime.UtcNow;
  if(ch=='\b'){if(st.Text.Length>0)st.Text=st.Text.Substring(0,st.Text.Length-1);}else{if((now-st.Last).TotalSeconds>3)st.Text="";st.Text+=ch;}
  st.Last=now;if(st.Text.Length==0){Reset(combo);return;}
  int found=Find(combo,st.Text);
  if(found>=0){try{if(!combo.DroppedDown)combo.DroppedDown=true;}catch(Exception){}combo.SelectedIndex=found;}
  try{if(tip==null)tip=new ToolTip{UseAnimation=false,UseFading=false};tip.Show("Search: "+st.Text+(found<0?"   (no match)":""),combo,0,-combo.Height-4,4000);}catch(Exception){}}
 internal static int Find(ComboBox combo,string text){return Find(Items(combo),text);}
 static string[] Items(ComboBox combo){var items=new string[combo.Items.Count];for(int i=0;i<items.Length;i++)items[i]=combo.GetItemText(combo.Items[i])??"";return items;}
 /* the start of the item first, then the start of a word, then anywhere; case does not matter */
 internal static int Find(string[] items,string text){text=(text??"").Trim();if(text.Length==0||items==null)return -1;var cmp=StringComparison.OrdinalIgnoreCase;
  for(int i=0;i<items.Length;i++)if(items[i].TrimStart().StartsWith(text,cmp))return i;
  for(int i=0;i<items.Length;i++){var t=items[i];for(int k=t.IndexOf(text,cmp);k>=0;k=k+1<t.Length?t.IndexOf(text,k+1,cmp):-1)if(k==0||!char.IsLetterOrDigit(t[k-1]))return i;}
  for(int i=0;i<items.Length;i++)if(items[i].IndexOf(text,cmp)>=0)return i;return -1;}
 static void OnWheel(object sender,MouseEventArgs e){var combo=sender as ComboBox;var h=e as HandledMouseEventArgs;if(combo!=null&&h!=null&&!combo.DroppedDown)h.Handled=true;}
}
}
