using System;using System.Linq;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
// F2 or F4 edits the current cell with the caret at the end of its text, like Excel's F2 (owner, 17 November 2026).
static class GridEditKeys {
 static readonly ConditionalWeakTable<DataGridView,object> attached=new ConditionalWeakTable<DataGridView,object>();
 internal static void Attach(DataGridView g){if(g==null)return;object seen;if(attached.TryGetValue(g,out seen))return;attached.Add(g,new object());
  var st=new State();states.Add(g,st);
  g.KeyDown+=(s,e)=>{if((e.KeyCode!=Keys.F2&&e.KeyCode!=Keys.F4)||e.Modifiers!=Keys.None||g.IsCurrentCellInEditMode)return;var cell=g.CurrentCell;if(cell==null||cell.ReadOnly||g.ReadOnly||cell is DataGridViewCheckBoxCell||cell is DataGridViewButtonCell)return;
   if(g.EditMode==DataGridViewEditMode.EditProgrammatically&&!(cell is DataGridViewTextBoxCell))return;e.Handled=e.SuppressKeyPress=true;st.PendingCaret=true;if(!g.BeginEdit(false)){st.PendingCaret=false;return;}var box=g.EditingControl as TextBox;if(box!=null){box.SelectionStart=box.TextLength;box.SelectionLength=0;}};
  g.EditingControlShowing+=(s,e)=>{st.Caret=st.PendingCaret;st.PendingCaret=false;st.Typed=false;var box=e.Control as TextBox;if(box==null)return;box.KeyDown-=OnBoxKey;box.KeyDown+=OnBoxKey;box.KeyPress-=OnBoxPress;box.KeyPress+=OnBoxPress;box.MouseDown-=OnBoxMouse;box.MouseDown+=OnBoxMouse;};}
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
 internal static void Go(DataGridView g,int row,int col,int dr,int dc){try{
  if(dr!=0){int r=row+dr;while(r>=0&&r<g.Rows.Count&&!g.Rows[r].Visible)r+=dr;if(r<0||r>=g.Rows.Count||col<0||col>=g.Columns.Count)return;g.CurrentCell=g.Rows[r].Cells[col];return;}
  var cols=g.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).ToList();int i=cols.FindIndex(c=>c.Index==col)+dc;if(i<0||i>=cols.Count||row<0||row>=g.Rows.Count)return;g.CurrentCell=g.Rows[row].Cells[cols[i].Index];}
  catch(InvalidOperationException){}catch(ArgumentException){}}
}
}
