using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
namespace BeamScheduleFormatter {
// Paint affordances only; native typing, selection and keyboard handling remain intact.
static class DropdownChrome {
 static readonly ConditionalWeakTable<ComboBox,ChromeWindow> controls=new ConditionalWeakTable<ComboBox,ChromeWindow>();
 static readonly ConditionalWeakTable<DataGridView,object> grids=new ConditionalWeakTable<DataGridView,object>();
 internal static void Attach(ComboBox combo){ChromeWindow found;if(controls.TryGetValue(combo,out found))return;controls.Add(combo,new ChromeWindow(combo));DropdownCopy.Attach(combo);
  if(!(combo is DataGridViewComboBoxEditingControl)){EventHandler shape=(s,e)=>ControlChrome.Rounded(combo,DisplayScale.Px(ControlChrome.Radius));combo.SizeChanged+=shape;combo.HandleCreated+=shape;shape(null,null);}}
 /* soft rounded field (owner, 8 December 2026, chose "C Soft rounded"): the whole dropdown is painted - soft fill, the chosen text,
    a thin chevron and an accent outline while focused; an editable dropdown keeps its native text box */
 /* the iOS mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"): a filled field (system fill #E9E9EE), the chosen text and
    the up-down chevron pair; no border, a 2 px accent ring while focused (supersedes the always-visible border of 8 December) */
 static void DrawField(ComboBox c,Graphics g,float scale){var p=DesktopAppearance.Palette;var r=c.ClientRectangle;if(r.Width<26||r.Height<14)return;bool en=c.Enabled;
  Color back=Back(c);bool plain=InsetList.Marked(c);Color fill=plain?back:en?p.Field:p.Soft;int arrow=Math.Max(22,(int)(24*scale));float rad=DisplayScale.Px((float)ControlChrome.Radius);
  using(var b=new SolidBrush(back))g.FillRectangle(b,r);
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(fill))using(var path=ControlChrome.Round(new RectangleF(0,0,r.Width,r.Height),rad))g.FillPath(b,path);
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.Default;
  if(c.DropDownStyle==ComboBoxStyle.DropDownList)
   TextRenderer.DrawText(g,c.Text,c.Font,new Rectangle(r.X+10,r.Y,Math.Max(0,r.Width-arrow-10),r.Height),en&&!plain?c.ForeColor:p.Muted,fill,(plain?TextFormatFlags.Right:TextFormatFlags.Left)|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  Pair(g,r.Right-arrow/2f,r.Y+r.Height/2f,scale,en?p.Muted:p.Line);
  if(c.ContainsFocus&&en){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;float pw=2f*Math.Max(1f,scale);
   using(var pen=new Pen(p.Accent,pw))using(var path=ControlChrome.Round(new RectangleF(pw/2f,pw/2f,r.Width-pw,r.Height-pw),rad-pw/2f))g.DrawPath(pen,path);
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.Default;}}
 static Color Back(Control c){var x=c.Parent;while(x!=null&&x.BackColor.A<255)x=x.Parent;return x==null?DesktopAppearance.Palette.Surface:x.BackColor;}
 /* the iOS pop-up button sign: a small chevron up over a chevron down */
 internal static void Pair(Graphics g,float cx,float cy,float scale,Color color){float s=Math.Max(1f,scale);ControlChrome.Chevron(g,cx,cy-3.2f*s,3f*s,true,color,1.4f*s);ControlChrome.Chevron(g,cx,cy+3.2f*s,3f*s,false,color,1.4f*s);}
 /* a dropdown cell of a table: the value and the chevron only, no box (the mock-up's Pay item column) */
 static void Draw(Graphics graphics,Rectangle bounds,bool focused,bool enabled,float scale){if(bounds.Width<26||bounds.Height<14)return;var p=DesktopAppearance.Palette;int arrow=Math.Max(16,(int)(18*scale));
  ControlChrome.Chevron(graphics,bounds.Right-arrow/2f,bounds.Top+bounds.Height/2f+0.5f,3.5f*Math.Max(1f,scale),false,enabled?p.Muted:p.Line,1.5f*Math.Max(1f,scale));}
 /* the dropdown of a table cell while it is edited: painted as the cell is (no native frame or ▾ button); a typed dropdown keeps its native
    text box, only its frame and button area are covered */
 internal static void DrawEditing(ComboBox c,Graphics g,float scale){var r=c.ClientRectangle;if(r.Width<26||r.Height<10)return;var p=DesktopAppearance.Palette;
  Color back=c.BackColor.IsEmpty||c.BackColor.A<255?ModernUi.Surface:c.BackColor;int arrow=Math.Max(16,(int)(18*scale));
  using(var b=new SolidBrush(back)){if(c.DropDownStyle==ComboBoxStyle.DropDownList){g.FillRectangle(b,r);EditText(c,g,r,back,arrow);}
   else{int strip=Math.Max(arrow+4,SystemInformation.VerticalScrollBarWidth+4);g.FillRectangle(b,r.Right-strip,r.Y,strip,r.Height);int edge=Math.Max(2,(int)(2*scale));
    g.FillRectangle(b,r.X,r.Y,r.Width,edge);g.FillRectangle(b,r.X,r.Bottom-edge,r.Width,edge);g.FillRectangle(b,r.X,r.Y,edge,r.Height);}}
  ControlChrome.Chevron(g,r.Right-arrow/2f-2,r.Top+r.Height/2f+0.5f,3.5f*Math.Max(1f,scale),false,p.Muted,1.5f*Math.Max(1f,scale));}
 /* v16.10.60 (owner's video, 20 December 2026: "paki check din itong drop down" - a clicked slab mark showed a second blue box inside the cell's
    ring and its text came out bolder): the cell already draws the accent ring, so the edited dropdown draws none; its text is drawn with the
    cell's font where the cell draws it, also when Windows repaints the chosen item outside WM_PAINT (owner-drawn edit area) */
 static Font CellFont(ComboBox c){var edit=c as IDataGridViewEditingControl;var grid=edit==null?null:edit.EditingControlDataGridView;
  try{if(grid!=null&&grid.CurrentCell!=null){var f=grid.CurrentCell.InheritedStyle.Font;if(f!=null)return f;}}catch(Exception){}return grid!=null?grid.Font:c.Font;}
 static void EditText(ComboBox c,Graphics g,Rectangle r,Color back,int arrow){var p=DesktopAppearance.Palette;Color ink=c.ForeColor.IsEmpty||Math.Abs(c.ForeColor.GetBrightness()-back.GetBrightness())<0.35f?(back.GetBrightness()>0.5f?p.Ink:Color.White):c.ForeColor;
  TextRenderer.DrawText(g,c.Text,CellFont(c),new Rectangle(r.X+4,r.Y,Math.Max(0,r.Width-arrow-8),r.Height),ink,back,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);}
 static void DrawEditItem(object sender,DrawItemEventArgs e){var c=sender as ComboBox;if(c==null)return;var p=DesktopAppearance.Palette;
  if((e.State&DrawItemState.ComboBoxEdit)!=0){Color back=c.BackColor.IsEmpty||c.BackColor.A<255?ModernUi.Surface:c.BackColor;using(var b=new SolidBrush(back))e.Graphics.FillRectangle(b,e.Bounds);if(c.DropDownStyle==ComboBoxStyle.DropDownList)EditText(c,e.Graphics,e.Bounds,back,0);return;}
  if(e.Index<0||e.Index>=c.Items.Count)return;bool selected=(e.State&DrawItemState.Selected)!=0;Color bk=selected?p.Accent:SystemColors.Window,fore=selected?Color.White:p.Ink;
  using(var b=new SolidBrush(bk))e.Graphics.FillRectangle(b,e.Bounds);
  TextRenderer.DrawText(e.Graphics,c.GetItemText(c.Items[e.Index]),c.Font,new Rectangle(e.Bounds.Left+4,e.Bounds.Top,Math.Max(0,e.Bounds.Width-6),e.Bounds.Height),fore,bk,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);}
 sealed class ChromeWindow:NativeWindow {
  readonly ComboBox owner;
  internal ChromeWindow(ComboBox combo){owner=combo;if(owner is DataGridViewComboBoxEditingControl){owner.FlatStyle=FlatStyle.Flat;owner.Margin=Padding.Empty;
   /* v16.10.39 (owner, 19 December 2026, again: "bakit yung drop down may ibang drop down din sa loob niya"): a clicked dropdown cell is in
      edit mode and showed the native flat combo box - its own frame and ▾ button inside the cell; it is painted like the cell now (cell
      colour, the text, one chevron, the accent ring) */
   owner.HandleCreated+=(s,e)=>AssignHandle(owner.Handle);owner.HandleDestroyed+=(s,e)=>ReleaseHandle();if(owner.IsHandleCreated)AssignHandle(owner.Handle);
   owner.SelectedIndexChanged+=(s,e)=>owner.Invalidate();owner.DropDownClosed+=(s,e)=>owner.Invalidate();owner.TextChanged+=(s,e)=>owner.Invalidate();
   owner.DrawItem+=DrawEditItem;if(owner.DrawMode==DrawMode.Normal)owner.DrawMode=DrawMode.OwnerDrawFixed;return;}/* no themed hover fade: it paints the native text outside WM_PAINT over the field text (the doubled, blurry look) */if(owner.FlatStyle!=FlatStyle.Flat)owner.FlatStyle=FlatStyle.Flat;owner.HandleCreated+=(s,e)=>AssignHandle(owner.Handle);owner.HandleDestroyed+=(s,e)=>ReleaseHandle();if(owner.IsHandleCreated)AssignHandle(owner.Handle);owner.GotFocus+=(s,e)=>owner.Invalidate();owner.LostFocus+=(s,e)=>owner.Invalidate();owner.DropDownClosed+=(s,e)=>owner.Invalidate();owner.EnabledChanged+=(s,e)=>owner.Invalidate();owner.SelectedIndexChanged+=(s,e)=>owner.Invalidate();owner.TextChanged+=(s,e)=>owner.Invalidate();}
  void Paint(Graphics g){float sc=owner.DeviceDpi/96f;if(owner is DataGridViewComboBoxEditingControl)DrawEditing(owner,g,sc);else DrawField(owner,g,sc);}
  protected override void WndProc(ref Message message){base.WndProc(ref message);if(!owner.IsHandleCreated||owner.IsDisposed)return;if(message.Msg==0xF||message.Msg==0x85){using(var g=Graphics.FromHwnd(owner.Handle))Paint(g);}else if((message.Msg==0x317||message.Msg==0x318)&&message.WParam!=IntPtr.Zero){/* WM_PRINT / WM_PRINTCLIENT (DrawToBitmap, screenshots): the field and its text on the given DC too */try{using(var g=Graphics.FromHdc(message.WParam))Paint(g);}catch(Exception){}}}
 }
 /* a dropdown in a bar with buttons stands as tall as the buttons, its text on their centre line (owner, 8 December 2026: "Check boxes,
    drop down, texts, buttons di maganda ang alignment"); the list items keep their usual height */
 static readonly ConditionalWeakTable<ComboBox,object> tall=new ConditionalWeakTable<ComboBox,object>();
 internal static void Tall(ComboBox combo,int height){if(combo==null||combo.IsDisposed||combo.DropDownStyle!=ComboBoxStyle.DropDownList)return;object seen;
  if(tall.TryGetValue(combo,out seen)){if(combo.ItemHeight!=height-6)combo.ItemHeight=height-6;return;}
  if(combo.DrawMode!=DrawMode.Normal)return;tall.Add(combo,new object());
  combo.DrawMode=DrawMode.OwnerDrawVariable;combo.ItemHeight=height-6;
  combo.MeasureItem+=(s,e)=>{if(e.Index>=0)e.ItemHeight=combo.Font.Height+8;};
  combo.DrawItem+=(s,e)=>{bool edit=(e.State&DrawItemState.ComboBoxEdit)!=0||e.Index<0;
   /* the chosen text is drawn once, by the field painter (owner, 9 December 2026: "ang blur tignan" - the edit area drew it a second
      time, a pixel apart, so the text looked bold and doubled) */ChromeWindow chromed;if(edit&&controls.TryGetValue(combo,out chromed))return;bool selected=!edit&&(e.State&DrawItemState.Selected)!=0;
   var p=DesktopAppearance.Palette;Color back=selected?SystemColors.Highlight:(combo.Enabled?combo.BackColor:SystemColors.Control);Color fore=selected?SystemColors.HighlightText:(combo.Enabled?combo.ForeColor:p.Muted);
   using(var b=new SolidBrush(back))e.Graphics.FillRectangle(b,e.Bounds);
   string text=e.Index>=0&&e.Index<combo.Items.Count?combo.GetItemText(combo.Items[e.Index]):combo.Text;
   var r=new Rectangle(e.Bounds.Left+6,e.Bounds.Top,Math.Max(0,e.Bounds.Width-8),e.Bounds.Height);
   TextRenderer.DrawText(e.Graphics,text,combo.Font,r,fore,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);};}
 /* owner, 19 December 2026: "bakit yung drop down may sariling drop down sa loob" - a selected dropdown cell was painted twice: the
    selection painter drew the native cell (with its own button) and this painter added its chevron. These cells are painted here only. */
 internal static bool Paints(DataGridView grid,int row,int col){object marker;if(!grids.TryGetValue(grid,out marker)||row<0||col<0)return false;var cell=grid.Rows[row].Cells[col] as DataGridViewComboBoxCell;return cell!=null&&!cell.ReadOnly&&!grid.ReadOnly&&!(grid.IsCurrentCellInEditMode&&grid.CurrentCell==cell);}
 internal static void Attach(DataGridView grid){object marker;if(grids.TryGetValue(grid,out marker))return;grids.Add(grid,new object());grid.EditingControlShowing+=(s,e)=>{var ec=e.Control as ComboBox;if(ec!=null){Attach(ec);ec.Invalidate();}};grid.CellPainting+=(s,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;var cell=grid.Rows[e.RowIndex].Cells[e.ColumnIndex] as DataGridViewComboBoxCell;if(cell==null||cell.ReadOnly||grid.ReadOnly||grid.IsCurrentCellInEditMode&&grid.CurrentCell==cell)return;/* v16.8.5 (owner: "itsura ng buttons, scroll, tables"; CI screenshot: the native ▾ button and our chevron drawn together): the cell paints its
    background, border and selection only; the text and one chevron are ours */
   if(!e.Handled){bool sel=(e.State&DataGridViewElementStates.Selected)!=0;
    /* v16.10.31 (owner's Beam Estimate screenshot, BEAM SUPPORT cells black; "yung black na cell"): the native combo cell background is not
       painted any more (it came out black on Windows); the cell is filled with its own colour - a colour that is empty, see-through or far
       darker than the grid (fixed when the column was made) falls back to the grid's cell colour */
    Color back=sel?e.CellStyle.SelectionBackColor:e.CellStyle.BackColor,gridBack=sel?grid.DefaultCellStyle.SelectionBackColor:grid.DefaultCellStyle.BackColor;
    if(gridBack.IsEmpty||gridBack.A<255)gridBack=sel?DesktopAppearance.Palette.Selected:ModernUi.Surface;if(back.IsEmpty||back.A<255||Math.Abs(back.GetBrightness()-gridBack.GetBrightness())>0.5f)back=gridBack;
    using(var fill=new SolidBrush(back))e.Graphics.FillRectangle(fill,e.CellBounds);e.Paint(e.ClipBounds,DataGridViewPaintParts.Border);float sc=grid.DeviceDpi/96f;int arrow=Math.Max(16,(int)(18*sc));
    var tr=new Rectangle(e.CellBounds.Left+e.CellStyle.Padding.Left+4,e.CellBounds.Top,Math.Max(0,e.CellBounds.Width-arrow-10),e.CellBounds.Height-1);
    Color ink=sel?e.CellStyle.SelectionForeColor:e.CellStyle.ForeColor;if(ink.IsEmpty||Math.Abs(ink.GetBrightness()-back.GetBrightness())<0.35f)ink=back.GetBrightness()>0.5f?DesktopAppearance.Palette.Ink:Color.White;TextRenderer.DrawText(e.Graphics,Convert.ToString(e.FormattedValue),e.CellStyle.Font??grid.Font,tr,ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);}
   var bounds=Rectangle.Inflate(e.CellBounds,-2,-3);bool focused=grid.ContainsFocus&&grid.CurrentCell==cell;Draw(e.Graphics,bounds,focused,grid.Enabled,grid.DeviceDpi/96f);
   if(focused){var r=e.CellBounds;r.Inflate(-2,-2);var sm=e.Graphics.SmoothingMode;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var pen=new Pen(DesktopAppearance.Palette.Accent,2))using(var path=ControlChrome.Round(new RectangleF(r.X+1,r.Y+1,r.Width-2,r.Height-2),6f))e.Graphics.DrawPath(pen,path);e.Graphics.SmoothingMode=sm;}
   e.Handled=true;};}
}
}
