using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
// Paint affordances only; native typing, selection and keyboard handling remain intact.
static class DropdownChrome {
 static readonly ConditionalWeakTable<ComboBox,ChromeWindow> controls=new ConditionalWeakTable<ComboBox,ChromeWindow>();
 static readonly ConditionalWeakTable<DataGridView,object> grids=new ConditionalWeakTable<DataGridView,object>();
 internal static void Attach(ComboBox combo){ChromeWindow found;if(controls.TryGetValue(combo,out found))return;controls.Add(combo,new ChromeWindow(combo));DropdownCopy.Attach(combo);}
 /* flat field: 1 px border (accent while focused), no arrow box, a thin chevron (owner, 8 December 2026: "Ang pangit ng design ng
    checkbox, dropdown, arrows") */
 static void Draw(Graphics graphics,Rectangle bounds,bool focused,bool enabled,float scale){if(bounds.Width<26||bounds.Height<14)return;var p=DesktopAppearance.Palette;int arrow=Math.Max(20,(int)(22*scale));var button=new Rectangle(bounds.Right-arrow,bounds.Top+1,arrow-1,bounds.Height-2);using(var fill=new SolidBrush(enabled?p.Input:p.Soft))graphics.FillRectangle(fill,button);Color border=!enabled?p.Line:focused?p.Accent:ControlChrome.Blend(p.Line,p.Muted);using(var pen=new Pen(border))graphics.DrawRectangle(pen,bounds.Left,bounds.Top,bounds.Width-1,bounds.Height-1);ControlChrome.Chevron(graphics,button.Left+button.Width/2f,button.Top+button.Height/2f+0.5f,Math.Max(3.5f,4*scale),false,enabled?p.Muted:p.Line,1.5f*Math.Max(1f,scale));}
 sealed class ChromeWindow:NativeWindow {
  readonly ComboBox owner;
  internal ChromeWindow(ComboBox combo){owner=combo;if(owner is DataGridViewComboBoxEditingControl){owner.FlatStyle=FlatStyle.Flat;owner.Margin=Padding.Empty;return;}owner.HandleCreated+=(s,e)=>AssignHandle(owner.Handle);owner.HandleDestroyed+=(s,e)=>ReleaseHandle();if(owner.IsHandleCreated)AssignHandle(owner.Handle);owner.GotFocus+=(s,e)=>owner.Invalidate();owner.LostFocus+=(s,e)=>owner.Invalidate();owner.DropDownClosed+=(s,e)=>owner.Invalidate();owner.EnabledChanged+=(s,e)=>owner.Invalidate();}
  protected override void WndProc(ref Message message){base.WndProc(ref message);if((message.Msg==0xF||message.Msg==0x85)&&owner.IsHandleCreated&&!owner.IsDisposed)using(var g=Graphics.FromHwnd(owner.Handle))Draw(g,owner.ClientRectangle,owner.ContainsFocus,owner.Enabled,owner.DeviceDpi/96f);}
 }
 /* a dropdown in a bar with buttons stands as tall as the buttons, its text on their centre line (owner, 8 December 2026: "Check boxes,
    drop down, texts, buttons di maganda ang alignment"); the list items keep their usual height */
 static readonly ConditionalWeakTable<ComboBox,object> tall=new ConditionalWeakTable<ComboBox,object>();
 internal static void Tall(ComboBox combo,int height){if(combo==null||combo.IsDisposed||combo.DropDownStyle!=ComboBoxStyle.DropDownList)return;object seen;
  if(tall.TryGetValue(combo,out seen)){if(combo.ItemHeight!=height-6)combo.ItemHeight=height-6;return;}
  if(combo.DrawMode!=DrawMode.Normal)return;tall.Add(combo,new object());
  combo.DrawMode=DrawMode.OwnerDrawVariable;combo.ItemHeight=height-6;
  combo.MeasureItem+=(s,e)=>{if(e.Index>=0)e.ItemHeight=combo.Font.Height+8;};
  combo.DrawItem+=(s,e)=>{bool edit=(e.State&DrawItemState.ComboBoxEdit)!=0||e.Index<0;bool selected=!edit&&(e.State&DrawItemState.Selected)!=0;
   var p=DesktopAppearance.Palette;Color back=selected?SystemColors.Highlight:(combo.Enabled?combo.BackColor:SystemColors.Control);Color fore=selected?SystemColors.HighlightText:(combo.Enabled?combo.ForeColor:p.Muted);
   using(var b=new SolidBrush(back))e.Graphics.FillRectangle(b,e.Bounds);
   string text=e.Index>=0&&e.Index<combo.Items.Count?combo.GetItemText(combo.Items[e.Index]):combo.Text;
   var r=new Rectangle(e.Bounds.Left+6,e.Bounds.Top,Math.Max(0,e.Bounds.Width-8),e.Bounds.Height);
   TextRenderer.DrawText(e.Graphics,text,combo.Font,r,fore,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);};}
 internal static void Attach(DataGridView grid){object marker;if(grids.TryGetValue(grid,out marker))return;grids.Add(grid,new object());grid.CellPainting+=(s,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;var cell=grid.Rows[e.RowIndex].Cells[e.ColumnIndex] as DataGridViewComboBoxCell;if(cell==null||cell.ReadOnly||grid.ReadOnly||grid.IsCurrentCellInEditMode&&grid.CurrentCell==cell)return;if(!e.Handled)e.Paint(e.ClipBounds,e.PaintParts);var bounds=Rectangle.Inflate(e.CellBounds,-2,-3);bool focused=grid.ContainsFocus&&grid.CurrentCell==cell;Draw(e.Graphics,bounds,focused,grid.Enabled,grid.DeviceDpi/96f);e.Handled=true;};}
}
}
