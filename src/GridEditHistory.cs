using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace BeamScheduleFormatter {
sealed class GridRowSnapshot {
 internal object Extra;
 internal readonly List<DataGridViewRow> Rows=new List<DataGridViewRow>();
 static DataGridViewRow Copy(DataGridViewRow source){var row=(DataGridViewRow)source.Clone();row.HeaderCell.Tag=source.HeaderCell.Tag;for(int i=0;i<source.Cells.Count;i++){row.Cells[i].Value=source.Cells[i].Value;row.Cells[i].ReadOnly=source.Cells[i].ReadOnly;}return row;}
 internal static GridRowSnapshot Capture(DataGridView grid){var state=new GridRowSnapshot();foreach(DataGridViewRow row in grid.Rows)if(!row.IsNewRow)state.Rows.Add(Copy(row));return state;}
 internal bool SameInputs(GridRowSnapshot other){if(Rows.Count!=other.Rows.Count)return false;for(int r=0;r<Rows.Count;r++){if(Rows[r].Cells.Count!=other.Rows[r].Cells.Count)return false;for(int c=0;c<Rows[r].Cells.Count;c++)if(!Rows[r].Cells[c].ReadOnly&&!object.Equals(Rows[r].Cells[c].Value,other.Rows[r].Cells[c].Value))return false;}return true;}
 internal void Restore(DataGridView grid){grid.Rows.Clear();grid.Rows.AddRange(Rows.Select(Copy).ToArray());}
}
sealed class GridEditAction {internal GridRowSnapshot Before,After;internal string Description;internal int Deleted;}
sealed class GridEditHistory {
 static readonly ConditionalWeakTable<DataGridView,GridEditHistory> histories=new ConditionalWeakTable<DataGridView,GridEditHistory>();
 static readonly ConditionalWeakTable<Form,ActiveGrid> active=new ConditionalWeakTable<Form,ActiveGrid>();sealed class ActiveGrid{internal GridEditHistory History;}
 internal static event Action StateChanged;
 /* > 0 while the app itself changes cells (e.g. excluding a row from totals); such changes do not clear Undo. */internal static int Quiet;
 internal static Func<IWin32Window,int,bool> ConfirmDelete=(owner,count)=>AskDelete(owner,count,null);
 static readonly Func<IWin32Window,int,bool> defaultConfirm=ConfirmDelete;
 /* the entry IDs being deleted (owner, 20 December 2026: "kapag magdedelete ilagay if anong entry id ang dinedelete") */
 internal static string DeleteText(int count,System.Collections.Generic.IList<string> ids){string head="Delete "+(count==1?"this row":count+" selected rows");
  if(ids!=null&&ids.Count>0){const int shown=12;string list=string.Join(", ",ids.Take(shown))+(ids.Count>shown?" and "+(ids.Count-shown)+" more":"");head=count==1?"Delete entry "+list:"Delete "+count+" entries: "+list;}
  return head+"?\nYou can restore "+(count==1?"it":"them")+" with Undo.";}
 static bool AskDelete(IWin32Window owner,int count,System.Collections.Generic.IList<string> ids){return AppMessage.Show(owner,DeleteText(count,ids),"Confirm row deletion",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 /* the ID column of a table: its "Entry ID" / "ID" column (header or name with the word ID), the first one shown */
 internal static int IdColumn(DataGridView g){if(g==null)return -1;foreach(var c in g.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex)){string h=(c.HeaderText??"")+" "+(c.Name??"");if(System.Text.RegularExpressions.Regex.IsMatch(h,@"\bID\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return c.Index;}return -1;}
 internal static System.Collections.Generic.List<string> RowIds(DataGridView g,System.Collections.Generic.IEnumerable<DataGridViewRow> rows){int col=IdColumn(g);if(col<0)return null;
  return rows.OrderBy(r=>r.Index).Select(r=>{string id;try{id=RowExclusion.HeldText(r,col);}catch(Exception){id=Convert.ToString(r.Cells[col].Value).Trim();}return id==""?"row "+(r.Index+1)+" (no ID)":id;}).ToList();}
 GridEditHistory commandTarget;
 readonly DataGridView grid;readonly UndoHistory<GridEditAction> history=new UndoHistory<GridEditAction>();GridRowSnapshot before;bool restoring,completing;Func<bool> busy=()=>false;Action<bool> setBusy=value=>{};Action changed=()=>{};Func<object,object,bool> sameExtra=(a,b)=>true;Func<object> captureExtra=()=>null;Action<object> restoreExtra=value=>{};
 internal static GridEditHistory Attach(DataGridView grid){GridEditHistory result;if(histories.TryGetValue(grid,out result))return result;result=new GridEditHistory(grid);histories.Add(grid,result);return result;}
 internal static void Configure(DataGridView grid,Func<bool> busy,Action<bool> setBusy,Action changed){var editor=Attach(grid);editor.busy=busy;editor.setBusy=setBusy;editor.changed=changed;}
 internal static void LinkProxy(DataGridView proxy,DataGridView source){Attach(proxy).commandTarget=Attach(source);}
 internal static void ConfigureExtra(DataGridView grid,Func<object> capture,Action<object> restore,Func<object,object,bool> same=null){var h=Attach(grid);h.captureExtra=capture;h.restoreExtra=restore;if(same!=null)h.sameExtra=same;}
 GridRowSnapshot Snapshot(){var state=GridRowSnapshot.Capture(grid);state.Extra=captureExtra();return state;}
 void Restore(GridRowSnapshot state){state.Restore(grid);restoreExtra(state.Extra);}
 GridEditHistory(DataGridView grid){this.grid=grid;
  grid.Enter+=(s,e)=>Remember();grid.CellEnter+=(s,e)=>Remember();
  grid.CellBeginEdit+=(s,e)=>{if(restoring||busy())return;Complete();before=Snapshot();};
  grid.CellEndEdit+=(s,e)=>{if(restoring||busy()||before==null||!grid.IsHandleCreated)return;grid.BeginInvoke((Action)(()=>{if(!grid.IsDisposed)Complete();}));};
  grid.RowsRemoved+=(s,e)=>{if(!restoring&&before==null){history.Clear();Notify();}};
  grid.RowsAdded+=(s,e)=>{if(Quiet>0)return;if(!restoring&&before==null&&(busy()||!grid.ContainsFocus)){history.Clear();Notify();}};grid.SelectionChanged+=(s,e)=>{if(!restoring)Notify();};
  grid.CellValueChanged+=(s,e)=>{if(Quiet>0)return;if(!restoring&&before==null&&e.RowIndex>=0&&e.ColumnIndex>=0&&!grid.Rows[e.RowIndex].Cells[e.ColumnIndex].ReadOnly&&(busy()||!grid.ContainsFocus))Clear();};
  grid.ColumnAdded+=(s,e)=>Clear();grid.ColumnRemoved+=(s,e)=>Clear();
  grid.UserDeletingRow+=(s,e)=>{e.Cancel=true;if(grid.IsHandleCreated)grid.BeginInvoke((Action)DeleteSelected);};
  grid.Enter+=(s,e)=>EnsureMenu();grid.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right)EnsureMenu();};
  /* Owner (18 November 2026): Delete clears only the selected cell values, like Excel; whole rows are deleted with
     Ctrl+Delete, the right-click menu or the row delete button. */
  grid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Delete&&!e.Control&&!grid.IsCurrentCellInEditMode){e.Handled=e.SuppressKeyPress=true;ClearSelectedCells();}};
 }
 bool menuPrepared;
 void EnsureMenu(){if(menuPrepared||grid.ContextMenuStrip!=null)return;menuPrepared=true;
  var menu=new ContextMenuStrip();var undo=menu.Items.Add("Undo (Ctrl+Z)",null,(s,e)=>Undo());var redo=menu.Items.Add("Redo (Ctrl+Y)",null,(s,e)=>Redo());menu.Items.Add(new ToolStripSeparator());/* owner, 20 November 2026: "sa pow allow maginsert ng rows up or below the selected row" */
  var above=menu.Items.Add("Insert row above",null,(s,e)=>InsertRow(false));var below=menu.Items.Add("Insert row below",null,(s,e)=>InsertRow(true));menu.Items.Add(new ToolStripSeparator());
  var delete=menu.Items.Add("Delete selected rows (Ctrl+Delete)",null,(s,e)=>DeleteSelected());
  menu.Opening+=(s,e)=>{if(commandTarget==null&&!Commit()){e.Cancel=true;return;}undo.Enabled=CanUndo;redo.Enabled=CanRedo;int count=SelectedRows().Count;delete.Text="Delete "+count+" selected row"+(count==1?"":"s")+" (Ctrl+Delete)";delete.Enabled=count>0;above.Enabled=below.Enabled=CanInsert;};
  if(grid.ContextMenuStrip==null){grid.ContextMenuStrip=menu;grid.Disposed+=(s,e)=>menu.Dispose();}else menu.Dispose();
 }
 void Remember(){if(restoring||!grid.ContainsFocus)return;for(Control c=grid;c!=null;c=c.Parent){var form=c as Form;if(form==null)continue;ActiveGrid slot;if(!active.TryGetValue(form,out slot)){slot=new ActiveGrid();active.Add(form,slot);}slot.History=this;HookKeys(form);}Notify();}
 static readonly ConditionalWeakTable<Form,object> hooked=new ConditionalWeakTable<Form,object>();
 static void HookKeys(Form form){object seen;if(hooked.TryGetValue(form,out seen))return;hooked.Add(form,new object());form.KeyPreview=true;form.KeyDown+=(s,e)=>{if(!e.Control||e.Alt)return;var editor=For(form);if(editor==null)return;if(e.KeyCode==Keys.Z){e.Handled=e.SuppressKeyPress=true;if(e.Shift)editor.Redo();else editor.Undo();}else if(e.KeyCode==Keys.Y){e.Handled=e.SuppressKeyPress=true;editor.Redo();}else if(e.KeyCode==Keys.Delete){e.Handled=e.SuppressKeyPress=true;editor.DeleteSelected();}};}
 internal static GridEditHistory For(Form owner){ActiveGrid slot;if(!active.TryGetValue(owner,out slot)||slot.History==null)return null;var editor=slot.History;return !editor.grid.IsDisposed&&editor.grid.Visible&&owner.Contains(editor.grid)?editor:null;}
 void Notify(){if(StateChanged!=null)StateChanged();}
 void Clear(){if(restoring)return;before=null;history.Clear();Notify();}
 void Record(GridEditAction action){history.Record(action);history.LimitCost(item=>(long)(item.Before.Rows.Count+item.After.Rows.Count)*Math.Max(1,grid.ColumnCount),60000);}
 void Complete(){if(completing||restoring||before==null)return;completing=true;try{var old=before;before=null;if(busy()){history.Clear();return;}var after=Snapshot();if(!old.SameInputs(after)||!sameExtra(old.Extra,after.Extra))Record(new GridEditAction{Before=old,After=after,Description="Edit inputs"});}finally{completing=false;Notify();}}
 bool Commit(){if(busy()||restoring||grid.ReadOnly)return false;if(!grid.EndEdit())return false;Complete();return true;}
 internal List<DataGridViewRow> SelectedRows(){return grid.SelectedCells.Cast<DataGridViewCell>().Select(cell=>cell.OwningRow).Concat(grid.SelectedRows.Cast<DataGridViewRow>()).Distinct().Where(row=>!row.IsNewRow&&row.Visible&&!row.ReadOnly&&row.Cells.Cast<DataGridViewCell>().Any(cell=>!cell.ReadOnly)&&grid.AllowUserToDeleteRows&&!grid.ReadOnly).OrderBy(row=>row.Index).ToList();}
 void Apply(Action action){bool was=busy();var original=Snapshot();restoring=true;before=null;grid.SuspendLayout();setBusy(true);try{try{action();}catch{Restore(original);throw;}finally{setBusy(was);grid.ResumeLayout(false);}changed();}finally{restoring=false;Notify();}}
 /* Owner (18 November 2026): the row whose × was clicked is deleted, never the row of a cell selected elsewhere (the
    selected cells used to be added to the deletion). */
 internal void DeleteRow(int index){if(index<0||index>=grid.Rows.Count||grid.Rows[index].IsNewRow)return;var target=grid.Rows[index];DeleteRows(new[]{target});}
 internal void DeleteSelected(){DeleteRows(SelectedRows());}
 internal void ClearSelectedCells(){if(grid.ReadOnly||!Commit())return;var cells=grid.SelectedCells.Cast<DataGridViewCell>().Where(c=>!c.ReadOnly&&!c.OwningRow.IsNewRow&&c.Visible&&!(c is DataGridViewComboBoxCell)&&!(c is DataGridViewCheckBoxCell)&&!(c is DataGridViewButtonCell)&&c.Value!=null&&Convert.ToString(c.Value)!="").ToList();if(cells.Count==0)return;
  var old=Snapshot();Apply(()=>{foreach(var cell in cells)cell.Value="";Record(new GridEditAction{Before=old,After=Snapshot(),Description="Clear cells"});});}
 internal void DeleteRows(System.Collections.Generic.IEnumerable<DataGridViewRow> selection,Action afterDelete=null){if(!grid.AllowUserToDeleteRows||!Commit())return;var rows=selection.Where(row=>row.DataGridView==grid&&!row.IsNewRow&&row.Visible&&!row.ReadOnly&&row.Cells.Cast<DataGridViewCell>().Any(cell=>!cell.ReadOnly)).Distinct().ToList();if(rows.Count==0)return;if(!(ConfirmDelete==defaultConfirm?AskDelete(grid.FindForm(),rows.Count,RowIds(grid,rows)):ConfirmDelete(grid.FindForm(),rows.Count)))return;var old=Snapshot();Apply(()=>{foreach(var row in rows.OrderByDescending(r=>r.Index))grid.Rows.Remove(row);if(afterDelete!=null)afterDelete();Record(new GridEditAction{Before=old,After=Snapshot(),Description="Delete rows",Deleted=rows.Count});});}
 bool CanInsert{get{return commandTarget==null&&!grid.ReadOnly&&grid.AllowUserToAddRows&&grid.Columns.Count>0;}}
 /* a blank row (with the sheet's usual new-row defaults) above or below the row of the current cell; Undo removes it */
 internal void InsertRow(bool below){if(!CanInsert||!Commit())return;var cell=grid.CurrentCell;int index=cell!=null?cell.RowIndex:grid.Rows.Count;if(index>=0&&index<grid.Rows.Count&&grid.Rows[index].IsNewRow)below=false;int at=Math.Max(0,below?index+1:index);if(grid.AllowUserToAddRows&&grid.NewRowIndex>=0&&at>grid.NewRowIndex)at=grid.NewRowIndex;at=Math.Min(at,grid.Rows.Count);
  int column=cell!=null&&cell.OwningColumn.Visible?cell.ColumnIndex:grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).Select(c=>c.Index).FirstOrDefault();
  var old=Snapshot();Apply(()=>{var works=grid as WorksDataGridView;if(works!=null)works.InsertRowWithDefaults(at);else grid.Rows.Insert(at,1);Record(new GridEditAction{Before=old,After=Snapshot(),Description="Insert row"});});
  if(at<grid.Rows.Count&&column>=0&&column<grid.Columns.Count){try{grid.CurrentCell=grid.Rows[at].Cells[column];}catch(InvalidOperationException){}}}
 internal void Undo(){if(commandTarget!=null){commandTarget.Undo();return;}if(!Commit()||!history.CanUndo)return;var action=history.NextUndo;var from=Snapshot();var view=KeepView();Apply(()=>history.Undo(a=>Restore(a.Before)));ShowChange(from,action.Before,view,"Undo",action.Description);}
 internal void Redo(){if(commandTarget!=null){commandTarget.Redo();return;}if(!Commit()||!history.CanRedo)return;if(history.NextRedo.Deleted>0&&!ConfirmDelete(grid.FindForm(),history.NextRedo.Deleted))return;var action=history.NextRedo;var from=Snapshot();var view=KeepView();Apply(()=>history.Redo(a=>Restore(a.After)));ShowChange(from,action.After,view,"Redo",action.Description);}
 /* Owner (19 December 2026, "kapag nag undo redo ako bat bumabalik sa start, di ko nakikita if ano ang naundo at redo"): Undo / Redo
    keep the scroll position, select the cells that changed (the first one becomes the current cell, scrolled into view) and name
    the change beside it - restoring the rows used to jump back to the top. */
 sealed class GridView {internal int Row=-1,Offset,Column=-1;}
 GridView KeepView(){var v=new GridView();try{v.Row=grid.FirstDisplayedScrollingRowIndex;v.Offset=grid.HorizontalScrollingOffset;if(grid.CurrentCell!=null)v.Column=grid.CurrentCell.ColumnIndex;}catch(InvalidOperationException){}return v;}
 internal static List<Point> Changes(GridRowSnapshot from,GridRowSnapshot to){var cells=new List<Point>();int n=Math.Min(from.Rows.Count,to.Rows.Count);
  for(int r=0;r<n;r++){int m=Math.Min(from.Rows[r].Cells.Count,to.Rows[r].Cells.Count);for(int c=0;c<m;c++)if(Convert.ToString(from.Rows[r].Cells[c].Value)!=Convert.ToString(to.Rows[r].Cells[c].Value))cells.Add(new Point(c,r));}
  if(from.Rows.Count!=to.Rows.Count){int first=0;while(first<n&&RowEquals(from.Rows[first],to.Rows[first]))first++;cells.RemoveAll(p=>p.Y>=first);
   if(to.Rows.Count>from.Rows.Count)for(int r=first;r<first+(to.Rows.Count-from.Rows.Count)&&r<to.Rows.Count;r++)cells.Add(new Point(-1,r));
   else if(to.Rows.Count>0)cells.Add(new Point(-1,Math.Min(first,to.Rows.Count-1)));}
  return cells;}
 static bool RowEquals(DataGridViewRow a,DataGridViewRow b){if(a.Cells.Count!=b.Cells.Count)return false;for(int c=0;c<a.Cells.Count;c++)if(Convert.ToString(a.Cells[c].Value)!=Convert.ToString(b.Cells[c].Value))return false;return true;}
 void ShowChange(GridRowSnapshot from,GridRowSnapshot to,GridView view,string verb,string what){if(grid.IsDisposed)return;bool was=restoring;restoring=true;try{
  var changes=Changes(from,to);int rows=grid.Rows.Count-(grid.AllowUserToAddRows?1:0);
  if(view.Row>=0&&grid.Rows.Count>0){try{grid.FirstDisplayedScrollingRowIndex=Math.Min(view.Row,grid.Rows.Count-1);}catch(Exception){} }try{grid.HorizontalScrollingOffset=view.Offset;}catch(Exception){}
  var visible=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).ToList();if(visible.Count==0)return;
  Func<Point,DataGridViewCell> cellOf=p=>{if(p.Y<0||p.Y>=grid.Rows.Count||!grid.Rows[p.Y].Visible)return null;int col=p.X>=0&&p.X<grid.Columns.Count&&grid.Columns[p.X].Visible?p.X:(view.Column>=0&&view.Column<grid.Columns.Count&&grid.Columns[view.Column].Visible?view.Column:visible[0].Index);return grid.Rows[p.Y].Cells[col];};
  var cells=changes.Select(cellOf).Where(c=>c!=null).Distinct().Take(500).ToList();
  if(cells.Count==0&&changes.Count>0&&rows>0)cells.Add(cellOf(new Point(-1,Math.Min(changes[0].Y,rows-1))));cells.RemoveAll(c=>c==null);
  if(cells.Count>0){try{grid.CurrentCell=cells[0];grid.ClearSelection();foreach(var c in cells)c.Selected=true;}catch(InvalidOperationException){}}
  Tell(verb,what,changes,cells.Count>0?cells[0]:null);}
  finally{restoring=was;Notify();}}
 ToolTip tip;
 void Tell(string verb,string what,List<Point> changes,DataGridViewCell at){if(!grid.IsHandleCreated)return;
  string text=verb+": "+(string.IsNullOrEmpty(what)?"edit":what.ToLowerInvariant());
  if(at!=null){var cols=changes.Where(p=>p.X>=0&&p.X<grid.Columns.Count).Select(p=>grid.Columns[p.X].HeaderText.Replace("\n"," ").Trim()).Distinct().ToList();int rowCount=changes.Select(p=>p.Y).Distinct().Count();
   text+=" - row "+(at.RowIndex+1)+(rowCount>1?" (+"+(rowCount-1)+" more)":"");if(cols.Count>0)text+=", "+cols[0]+(cols.Count>1?" (+"+(cols.Count-1)+" more)":"");}
  else if(changes.Count==0)text+=" (no visible change)";
  if(tip==null){tip=new ToolTip{UseFading=true,UseAnimation=true};grid.Disposed+=(s,e)=>tip.Dispose();}
  var rect=at!=null?grid.GetCellDisplayRectangle(at.ColumnIndex,at.RowIndex,false):Rectangle.Empty;var point=rect.IsEmpty?new Point(8,8):new Point(rect.Left,Math.Max(0,rect.Top-DisplayScale.Px(26)));
  try{tip.Show(text,grid,point,2500);}catch(Exception){}}
 internal bool CanUndo{get{return commandTarget!=null?commandTarget.CanUndo:history.CanUndo;}}internal bool CanRedo{get{return commandTarget!=null?commandTarget.CanRedo:history.CanRedo;}}
 /* owner (19 November 2026, "huwag na yung undo redo", "pwede naman shortcut key"): no Undo / Redo buttons; Ctrl+Z / Ctrl+Y (and Ctrl+Shift+Z) stay */
 internal static void AddCommands(Form owner,FlowLayoutPanel panel){HookKeys(owner);}
 static void AddCommandButtons(Form owner,FlowLayoutPanel panel){var undo=new Button{Text="Undo",AutoSize=true};var redo=new Button{Text="Redo",AutoSize=true};undo.Click+=(s,e)=>Safe(owner,h=>h.Undo());redo.Click+=(s,e)=>Safe(owner,h=>h.Redo());panel.Controls.AddRange(new Control[]{undo,redo});Action refresh=()=>{if(owner.IsDisposed)return;var h=For(owner);undo.Enabled=h!=null&&h.CanUndo;redo.Enabled=h!=null&&h.CanRedo;};StateChanged+=refresh;owner.Disposed+=(s,e)=>StateChanged-=refresh;refresh();}
 static void Safe(Form owner,Action<GridEditHistory> action){try{var editor=For(owner);if(editor!=null)action(editor);}catch(Exception error){AppMessage.Show(owner,error.Message,"Edit rows",MessageBoxButtons.OK,MessageBoxIcon.Information);}}
}
}
