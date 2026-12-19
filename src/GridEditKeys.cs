using System;using System.Linq;using System.Runtime.CompilerServices;using System.Runtime.InteropServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
// F2 or F4 edits the current cell with the caret at the end of its text, like Excel's F2 (owner, 17 November 2026).
static class GridEditKeys {
 static readonly ConditionalWeakTable<DataGridView,object> attached=new ConditionalWeakTable<DataGridView,object>();
 internal static void Attach(DataGridView g){if(g==null)return;object seen;if(attached.TryGetValue(g,out seen))return;attached.Add(g,new object());
  var st=new State();states.Add(g,st);
  g.KeyDown+=(s,e)=>{if((e.KeyCode!=Keys.F2&&e.KeyCode!=Keys.F4)||e.Modifiers!=Keys.None||g.IsCurrentCellInEditMode)return;var cell=g.CurrentCell;if(cell==null||cell.ReadOnly||g.ReadOnly||cell is DataGridViewCheckBoxCell||cell is DataGridViewButtonCell)return;
   if(g.EditMode==DataGridViewEditMode.EditProgrammatically&&!(cell is DataGridViewTextBoxCell))return;e.Handled=e.SuppressKeyPress=true;st.PendingCaret=true;if(!g.BeginEdit(false)){st.PendingCaret=false;return;}var box=g.EditingControl as TextBox;if(box!=null){box.SelectionStart=box.TextLength;box.SelectionLength=0;}var combo=g.EditingControl as ComboBox;if(combo!=null&&combo.DropDownStyle==ComboBoxStyle.DropDown){combo.DroppedDown=false;combo.Select(combo.Text.Length,0);}};
  g.EditingControlShowing+=(s,e)=>{st.Caret=st.PendingCaret;st.PendingCaret=false;st.Typed=false;var editCombo=e.Control as ComboBox;if(editCombo!=null){ComboCaret.Watch(g,editCombo);return;}var box=e.Control as TextBox;if(box==null)return;box.KeyDown-=OnBoxKey;box.KeyDown+=OnBoxKey;box.KeyPress-=OnBoxPress;box.KeyPress+=OnBoxPress;box.MouseDown-=OnBoxMouse;box.MouseDown+=OnBoxMouse;};}
 /* Arrow keys as in Excel (owner, 19 December 2026: "kapag nag select ako ng cell tapos nag click ako ng arrow down ayusin kung saan dapat ito
    pupunta kagaya sa excel"): a click starts typing mode in these grids, so the arrows used to move the caret inside the cell. Now Up / Down
    leave the cell and go to the cell above / below (Excel's Enter mode), and Left / Right go to the next cell while nothing has been typed yet.
    The caret moves inside the text only after F2 / F4 or a click inside the text (Excel's Edit mode). Shift / Ctrl / Alt keep the usual keys. */
 sealed class State{internal bool Caret,PendingCaret,Typed;}
 static readonly ConditionalWeakTable<DataGridView,State> states=new ConditionalWeakTable<DataGridView,State>();
 static State Of(Control box,out DataGridView grid){grid=null;var edit=box as IDataGridViewEditingControl;if(edit!=null)grid=edit.EditingControlDataGridView;State st=null;if(grid!=null)states.TryGetValue(grid,out st);return st;}
 static void OnBoxPress(object sender,KeyPressEventArgs e){DataGridView g;var st=Of((Control)sender,out g);if(st!=null&&!char.IsControl(e.KeyChar))st.Typed=true;}
 static void OnBoxMouse(object sender,MouseEventArgs e){DataGridView g;var st=Of((Control)sender,out g);if(st!=null)st.Caret=true;}
 static void OnBoxKey(object sender,KeyEventArgs e){DataGridView g;var st=Of((Control)sender,out g);if(st==null||g==null||st.Caret||e.Modifiers!=Keys.None)return;
  int dr=e.KeyCode==Keys.Down?1:e.KeyCode==Keys.Up?-1:0,dc=st.Typed?0:e.KeyCode==Keys.Right?1:e.KeyCode==Keys.Left?-1:0;if(dr==0&&dc==0)return;
  e.Handled=e.SuppressKeyPress=true;var cur=g.CurrentCell;if(cur==null)return;int row=cur.RowIndex,col=cur.ColumnIndex;try{if(!g.EndEdit())return;}catch(InvalidOperationException){return;}Go(g,row,col,dr,dc);}
 internal static bool CaretMode(DataGridView g){State st;return g!=null&&states.TryGetValue(g,out st)&&st.Caret;}
 internal static void SetCaret(DataGridView g){State st;if(g!=null&&states.TryGetValue(g,out st))st.Caret=true;}
 /* a typed dropdown edited with F2 (owner, 19 December 2026: "sa drop down kapag nag f2 ako mageedit yung text tapos kapag mag right arrow ako
    dapat pupunta sa dulo ng text hindi sa susunod na cell e naka F2 ako"): the table took Left / Right / Home / End from the dropdown and
    went to the next cell. After F2 / F4 or a click in its text these keys move the caret in the text (Shift selects); before that they still
    go to the next cell, as in Excel. The keys are caught on the dropdown's own text box, before the table sees them. */
 static class ComboCaret {
  static readonly ConditionalWeakTable<ComboBox,Hook> hooks=new ConditionalWeakTable<ComboBox,Hook>();
  [StructLayout(LayoutKind.Sequential)] struct RECT{public int L,T,R,B;}
  [StructLayout(LayoutKind.Sequential)] struct COMBOBOXINFO{public int cbSize;public RECT rcItem;public RECT rcButton;public int stateButton;public IntPtr hwndCombo;public IntPtr hwndItem;public IntPtr hwndList;}
  [DllImport("user32.dll")] static extern bool GetComboBoxInfo(IntPtr hwnd,ref COMBOBOXINFO info);
  internal static void Watch(DataGridView g,ComboBox c){var h=hooks.GetValue(c,x=>{var n=new Hook(c);c.HandleCreated+=(s,e)=>n.Bind();c.DropDownStyleChanged+=(s,e)=>n.Bind();return n;});h.Grid=g;h.Bind();
   if(c.IsHandleCreated)c.BeginInvoke((Action)(()=>{if(!c.IsDisposed)h.Bind();}));}
  sealed class Hook:NativeWindow {
   readonly ComboBox combo;internal DataGridView Grid;int anchor=-1,active=-1;
   internal Hook(ComboBox c){combo=c;}
   internal void Bind(){try{if(combo.IsDisposed||!combo.IsHandleCreated||combo.DropDownStyle!=ComboBoxStyle.DropDown){if(Handle!=IntPtr.Zero)ReleaseHandle();return;}
     var info=new COMBOBOXINFO();info.cbSize=Marshal.SizeOf(typeof(COMBOBOXINFO));if(!GetComboBoxInfo(combo.Handle,ref info)||info.hwndItem==IntPtr.Zero||info.hwndItem==Handle)return;
     if(Handle!=IntPtr.Zero)ReleaseHandle();AssignHandle(info.hwndItem);}catch(Exception){}}
   protected override void WndProc(ref Message m){
    if(m.Msg==0x201||m.Msg==0x203)SetCaret(Grid);
    if(m.Msg==0x100&&combo.DropDownStyle==ComboBoxStyle.DropDown&&CaretMode(Grid)&&(Control.ModifierKeys&(Keys.Control|Keys.Alt))==0){var key=(Keys)((int)(long)m.WParam)&Keys.KeyCode;
     if(key==Keys.Left||key==Keys.Right||key==Keys.Home||key==Keys.End){Move(key,(Control.ModifierKeys&Keys.Shift)!=0);return;}}
    if(m.Msg==0x100)anchor=active=-1;
    base.WndProc(ref m);}
   void Move(Keys key,bool shift){int n=combo.Text.Length,s=Math.Min(combo.SelectionStart,n),len=Math.Min(combo.SelectionLength,n-s);
    if(!shift||anchor<0||active<0){anchor=s;active=s+len;}
    if(!shift){int c=key==Keys.Home?0:key==Keys.End?n:len>0?(key==Keys.Left?s:s+len):key==Keys.Left?Math.Max(0,s-1):Math.Min(n,s+1);combo.Select(c,0);anchor=active=-1;return;}
    active=key==Keys.Home?0:key==Keys.End?n:key==Keys.Left?Math.Max(0,active-1):Math.Min(n,active+1);combo.Select(Math.Min(anchor,active),Math.Abs(active-anchor));}
  }
 }
 internal static void Go(DataGridView g,int row,int col,int dr,int dc){try{
  if(dr!=0){int r=row+dr;while(r>=0&&r<g.Rows.Count&&!g.Rows[r].Visible)r+=dr;if(r<0||r>=g.Rows.Count||col<0||col>=g.Columns.Count)return;g.CurrentCell=g.Rows[r].Cells[col];return;}
  var cols=g.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).ToList();int i=cols.FindIndex(c=>c.Index==col)+dc;if(i<0||i>=cols.Count||row<0||row>=g.Rows.Count)return;g.CurrentCell=g.Rows[row].Cells[cols[i].Index];}
  catch(InvalidOperationException){}catch(ArgumentException){}}
}
}
