using System;
using System.Drawing;
using System.Linq;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace BeamScheduleFormatter {
internal static partial class PowTheme {
 static readonly ConditionalWeakTable<Control,object> themed=new ConditionalWeakTable<Control,object>();
 public static Color Ink {get{return DesktopAppearance.Palette.Ink;}}
 public static Color Teal {get{return DesktopAppearance.Palette.Link;}}
 public static Color Background {get{return DesktopAppearance.Palette.Background;}}
 public static Color Line {get{return DesktopAppearance.Palette.Line;}}
 public static Color Muted {get{return DesktopAppearance.Palette.Muted;}}
 public static void Apply(Control root) {
  if(root==null||root.IsDisposed)return;
  object seen;if(themed.TryGetValue(root,out seen))return;
  themed.Add(root,new object());root.SuspendLayout();
  try {
   var form=root as Form;
   if(form!=null){form.BackColor=Background;form.ForeColor=Ink;ModernUi.Buffer(form);}
   var surface=root as Panel;if(surface!=null&&!(root is Form)&&(surface.BackColor==Color.White||surface.BackColor==SystemColors.Control))surface.BackColor=ModernUi.Surface;
   var page=root as TabPage;
   if(page!=null){page.UseVisualStyleBackColor=false;page.BackColor=Background;}
   var flow=root as FlowLayoutPanel;
   /* controls of a toolbar row share one centre line (owner, 26 November 2026) */if(flow!=null)BarAlign.Attach(flow);
   if(flow!=null&&flow.Dock==DockStyle.Top&&flow.FlowDirection==FlowDirection.LeftToRight){
    flow.AutoSize=true;flow.AutoSizeMode=AutoSizeMode.GrowAndShrink;flow.WrapContents=true;
    flow.MinimumSize=new Size(0,40);flow.Padding=new Padding(12,4,12,4);flow.BackColor=ModernUi.Surface;
   }
   // Dialog command bars (owner, 18 November 2026: button formatting): tall enough for the 38 px styled buttons
   // plus margins so captions and rounded edges are never clipped.
   if(flow!=null&&flow.Dock==DockStyle.Bottom&&flow.FlowDirection!=FlowDirection.TopDown){
    flow.Padding=new Padding(Math.Max(flow.Padding.Left,10),6,Math.Max(flow.Padding.Right,10),6);
    flow.Height=Math.Max(flow.Height,56);flow.MinimumSize=new Size(0,56);flow.WrapContents=false;
    if(flow.BackColor==SystemColors.Control||flow.BackColor==Color.White)flow.BackColor=ModernUi.Surface;
   }
   var tab=root as TabControl;if(tab!=null)StyleTabs(tab);
   var button=root as Button;if(button!=null&&!(button is ToolModuleButton))PremiumControls.StyleButton(button);
   var grid=root as DataGridView;if(grid!=null)StyleGrid(grid);
   var text=root as TextBox;/* grid cell editors keep their plain cell look */if(text is IDataGridViewEditingControl||text!=null&&text.Parent is UpDownBase||text!=null&&ControlChrome.Plain(text))text=null;if(text!=null){if(!ControlChrome.Drawn(text))text.BorderStyle=BorderStyle.FixedSingle;
    // Report editors retain their fixed-width typography and custom foregrounds.
    text.BackColor=text.ReadOnly||InsetList.Marked(text)?ModernUi.Surface:ModernUi.Field;text.ForeColor=Ink;ControlChrome.Border(text);}
   var numeric=root as NumericUpDown;if(numeric!=null){numeric.BorderStyle=BorderStyle.FixedSingle;numeric.BackColor=ModernUi.Field;numeric.ForeColor=Ink;ControlChrome.Spin(numeric);ControlChrome.Border(numeric);}
   var toggle=root as ButtonBase;if(toggle is CheckBox||toggle is RadioButton)ControlChrome.Check(toggle);
   var combo=root as ComboBox;if(combo!=null){/* flat always: a themed (Standard) dropdown fades its own text in outside WM_PAINT, beside ours - the doubled, bold "Light" of the owner's Workspace settings screenshot (12 December 2026) */combo.FlatStyle=FlatStyle.Flat;DropdownChrome.Attach(combo);combo.BackColor=InsetList.Marked(combo)?ModernUi.Surface:ModernUi.Field;combo.ForeColor=Ink;}
   var list=root as ListBox;if(list!=null){list.BackColor=ModernUi.Input;list.ForeColor=Ink;}
   var tree=root as TreeView;if(tree!=null){tree.BackColor=ModernUi.Surface;tree.ForeColor=Ink;tree.LineColor=Line;}
   var group=root as GroupBox;if(group!=null)group.ForeColor=Ink;
   var label=root as Label;
   if(label!=null){if(label.ForeColor==Color.Black||label.ForeColor==SystemColors.ControlText||label.ForeColor==Color.FromArgb(28,43,61)||label.ForeColor==Color.FromArgb(36,36,36))label.ForeColor=Ink;if(label.BackColor==Color.White)label.BackColor=ModernUi.Surface;if(label.Dock==DockStyle.Top&&label.Image==null)FitGuide(label);}
   var strip=root as ToolStrip;if(strip!=null){strip.RenderMode=ToolStripRenderMode.Professional;strip.GripStyle=ToolStripGripStyle.Hidden;strip.BackColor=ModernUi.Surface;strip.ForeColor=Ink;}
   ApplyAppearanceRole(root);
   /* thin rounded scroll bars (owner, 12 December 2026: "yung scroll bar ang pangit") */if(!(root is Form)&&!(root is UpDownBase))ScrollChrome.Attach(root);if(grid!=null)ScrollChrome.Grid(grid);
   /* one type scale and spacing scale (owner, 8 December 2026, /ux-audit) */UiScale.Apply(root);
   // Do not measure/style entire unvisited worksheets during workspace startup.
   if(tab!=null){PrepareSelectedTab(tab);tab.SelectedIndexChanged+=(s,e)=>PrepareSelectedTab(tab);}
   else foreach(Control child in root.Controls)Apply(child);
   root.ControlAdded+=delegate(object s,ControlEventArgs e){if(tab==null||e.Control==tab.SelectedTab)Apply(e.Control);};
  } finally {root.ResumeLayout(true);}
 }
 internal static bool IsPrepared(Control control){object marker;return themed.TryGetValue(control,out marker);}
 static int NavigationDepth(TabControl tab){int depth=0;for(Control parent=tab.Parent;parent!=null;parent=parent.Parent)if(parent is TabControl)depth++;return depth;}
 static void PrepareSelectedTab(TabControl tab){if(tab.SelectedTab==null)return;Apply(tab.SelectedTab);InputFocus.Apply(tab.SelectedTab);}
 static void StyleTabs(TabControl tab) {
  ModernUi.Navigation(tab);/* Inter Medium, the chosen tab drawn semibold (the mock-up) */tab.Font=UiScale.Medium(UiScale.Body);tab.DrawMode=TabDrawMode.OwnerDrawFixed;tab.ShowToolTips=true;ModernUi.Buffer(tab);
  // Native variable-width tabs measure the complete caption and wrap onto more rows.
  // No fixed tab widths, abbreviated titles, or ellipsis drawing.
  /* a NavigationTabs strip is drawn whole by FolderTabPainter.Strip in the order of the tabs; the native item callback would draw each tab where Windows puts it - the chosen row moved down (owner, 12 December 2026: "kapag click ng tabs if multiple rows bumababa") */tab.DrawItem+=(sender,e)=>{if(tab is NavigationTabs)return;FolderTabPainter.Draw(tab,e.Graphics,e.Index,e.Bounds);};
 }
 /* a table that fills its page is a white rounded card on the grey page, 16 px from its edges (mock-up 02, owner 11 December 2026: "dapat lahat") */
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DataGridView,object> carded=new System.Runtime.CompilerServices.ConditionalWeakTable<DataGridView,object>();
 static void CardGrid(DataGridView grid){object o;if(carded.TryGetValue(grid,out o))return;carded.Add(grid,new object());
  EventHandler round=(s,e)=>{if(grid.IsDisposed)return;var old=grid.Region;if(grid.Dock!=DockStyle.Fill||grid.Width<40||grid.Height<40){if(old!=null){grid.Region=null;old.Dispose();}return;}
   using(var path=ModernUi.Rounded(new RectangleF(0,0,grid.Width,grid.Height),DisplayScale.Px(12f)))grid.Region=new Region(path);if(old!=null)old.Dispose();};
  EventHandler host=(s,e)=>{var par=grid.Parent;if(grid.Dock!=DockStyle.Fill||par==null||par is Form||par is SplitContainer)return;if(!(par is TabPage||par is Panel))return;
   par.BackColor=Background;int pad=DisplayScale.Px(16);var p=par.Padding;if(p.Left<pad||p.Right<pad||p.Bottom<pad)par.Padding=new Padding(Math.Max(p.Left,pad),Math.Max(p.Top,DisplayScale.Px(8)),Math.Max(p.Right,pad),Math.Max(p.Bottom,pad));round(s,e);};
  grid.SizeChanged+=round;grid.DockChanged+=host;grid.ParentChanged+=host;host(grid,EventArgs.Empty);}
 static void StyleGrid(DataGridView grid) {
  GridAppearance.Apply(grid);ModernUi.Buffer(grid);
  grid.EnableHeadersVisualStyles=false;grid.BackgroundColor=ModernUi.Surface;grid.BorderStyle=BorderStyle.None;grid.GridColor=Line;
  /* the mock-up table (owner, 11 December 2026: "Gayahin yung mockup to the dot"): hairlines between rows only, grey uppercase column titles
     on white with a hairline under them, a 2 px rounded accent ring on the cell being typed in */
  grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;MockHeaders(grid);
  CardGrid(grid);
  grid.ColumnHeadersDefaultCellStyle.BackColor=PremiumControls.Header;grid.ColumnHeadersDefaultCellStyle.ForeColor=Ink;
  grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=PremiumControls.Header;grid.ColumnHeadersDefaultCellStyle.SelectionForeColor=Ink;
  grid.ColumnHeadersDefaultCellStyle.Font=ModernUi.Strong;grid.ColumnHeadersDefaultCellStyle.Padding=new Padding(12,10,12,10);grid.ColumnHeadersDefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;
  grid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;
  grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize;
  grid.DefaultCellStyle.Font=ModernUi.Body;grid.DefaultCellStyle.ForeColor=Ink;grid.DefaultCellStyle.Padding=new Padding(12,6,12,6);
  grid.DefaultCellStyle.SelectionBackColor=ModernUi.Selection;grid.DefaultCellStyle.SelectionForeColor=Ink;
  grid.RowHeadersDefaultCellStyle.BackColor=ModernUi.Soft;grid.RowHeadersDefaultCellStyle.SelectionBackColor=ModernUi.Selection;
  grid.RowTemplate.MinimumHeight=CompactRowHeight;grid.RowTemplate.Height=CompactRowHeight;grid.AllowUserToResizeRows=false;grid.AllowUserToOrderColumns=false;
  grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;GridEditKeys.Attach(grid);
  grid.AlternatingRowsDefaultCellStyle.BackColor=ModernUi.Surface;
  foreach(DataGridViewColumn col in grid.Columns)StyleColumn(col);
  grid.CellFormatting+=delegate(object sender,DataGridViewCellFormattingEventArgs e){if(e.RowIndex<0)return;var style=e.CellStyle;if(DesktopAppearance.Palette.Dark&&style.BackColor.GetBrightness()>.65f)style.BackColor=grid.Rows[e.RowIndex].Cells[e.ColumnIndex].ReadOnly?ModernUi.Surface:ModernUi.Input;if(DesktopAppearance.Palette.Dark&&style.ForeColor.GetBrightness()<.35f)style.ForeColor=Ink;if(!DesktopAppearance.Palette.Dark&&style.BackColor.GetBrightness()<.28f&&style.BackColor.GetSaturation()<.25f){style.BackColor=grid.Rows[e.RowIndex].Cells[e.ColumnIndex].ReadOnly?ModernUi.Surface:ModernUi.Input;style.ForeColor=Ink;}if(!DesktopAppearance.Palette.Dark&&style.BackColor.GetBrightness()>.65f&&style.ForeColor.GetBrightness()>.7f)style.ForeColor=Ink;};
  grid.ColumnAdded+=delegate(object s,DataGridViewColumnEventArgs e){StyleColumn(e.Column);};
  ApplyCompact(grid);
 }
 static readonly ConditionalWeakTable<DataGridView,object> mockHeaders=new ConditionalWeakTable<DataGridView,object>();static Font headerFont;
 static void MockHeaders(DataGridView grid){object seen;if(mockHeaders.TryGetValue(grid,out seen))return;mockHeaders.Add(grid,new object());
  grid.CellPainting+=(s,e)=>{if(e.Handled||e.RowIndex!=-1||e.ColumnIndex<0)return;var pal=DesktopAppearance.Palette;var r=e.CellBounds;var g=e.Graphics;
   using(var b=new SolidBrush(pal.Surface))g.FillRectangle(b,r);using(var pen=new Pen(pal.Line))g.DrawLine(pen,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
   var font=headerFont??(headerFont=UiScale.Semibold(UiScale.Small));string text=Convert.ToString(e.FormattedValue??e.Value)??"";text=text.ToUpper(System.Globalization.CultureInfo.CurrentCulture);
   var align=e.CellStyle.Alignment;var flags=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|(align==DataGridViewContentAlignment.MiddleRight||align==DataGridViewContentAlignment.TopRight||align==DataGridViewContentAlignment.BottomRight?TextFormatFlags.Right:align==DataGridViewContentAlignment.MiddleCenter||align==DataGridViewContentAlignment.TopCenter||align==DataGridViewContentAlignment.BottomCenter?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left);
   TextRenderer.DrawText(g,text,font,Rectangle.Inflate(new Rectangle(r.X,r.Y,r.Width,r.Height-1),-8,-4),pal.Muted,flags);e.Handled=true;};}
 static void StyleColumn(DataGridViewColumn col){col.HeaderCell.Style=new DataGridViewCellStyle{Font=ModernUi.Strong,ForeColor=Ink,BackColor=ModernUi.Surface,Alignment=DataGridViewContentAlignment.MiddleLeft,Padding=new Padding(8,8,8,8),WrapMode=DataGridViewTriState.True};col.MinimumWidth=Math.Max(col.MinimumWidth,ModernUi.HeaderMinimum(col.HeaderText));col.SortMode=DataGridViewColumnSortMode.NotSortable;col.DefaultCellStyle.BackColor=col.ReadOnly?WorksheetColors.Output:ModernUi.Surface;if(col.ReadOnly)col.DefaultCellStyle.ForeColor=Ink;if(col.Name=="EditWallOpeningsAction"){col.MinimumWidth=38;col.Width=42;col.AutoSizeMode=DataGridViewAutoSizeColumnMode.None;col.HeaderCell.Style.Padding=new Padding(0);}}

 static void FitGuide(Label label) {
  bool fitting=false;
  Action fit=delegate {
   if(fitting||label.IsDisposed)return;fitting=true;
   try {int width=Math.Max(100,label.ClientSize.Width-label.Padding.Horizontal-4);
    int measured=TextRenderer.MeasureText(label.Text,label.Font,new Size(width,int.MaxValue),TextFormatFlags.TextBoxControl|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;
    int height=Math.Max(label.Font.Height+12,measured+label.Padding.Vertical+10);
    if(label.Height!=height)label.Height=height;
   } finally {fitting=false;}
  };
  label.Resize+=delegate{fit();};label.TextChanged+=delegate{fit();};label.FontChanged+=delegate{fit();};fit();
 }
}
}

