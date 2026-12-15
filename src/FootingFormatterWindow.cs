using System;using System.IO;using System.Linq;using System.Drawing;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Foundation Formatter (owner, 11 December 2026: "gawa ng schedule formatter for foundation"): RCDC FOOTING SCHEDULE DXF in, the owner's
   SCHEDULE OF FOUNDATION template out (src/FootingFormatter.cs). Same layout and access as the Slab and Column formatters. */
partial class FootingFormatterForm:Form {
 readonly DataGridView grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells};
 readonly TextBox prefix=new TextBox{Width=70,Text="F",CharacterCasing=CharacterCasing.Upper};readonly CheckBox merge=new CheckBox{Text="Merge identical footings",Checked=true,AutoSize=true};
 readonly ComboBox bars=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=230};readonly NumericUpDown cover=new NumericUpDown{Minimum=20,Maximum=150,Value=75,Width=70};
 readonly Label source=new Label{Dock=DockStyle.Top,Height=45,Padding=new Padding(12),Text="Loaded DXF: none",Font=ModernUi.Body};readonly Label status=new Label{Dock=DockStyle.Bottom,Height=34,Padding=new Padding(18,8,8,0),Text="Ready. Load the footing schedule DXF from RCDC."};
 readonly PictureBox cad=new PictureBox{SizeMode=PictureBoxSizeMode.AutoSize};readonly Button export=new Button{Text="Export revised DXF",AutoSize=true,Enabled=false};string raw;FootingFormatResult result;bool busy;
 public FootingFormatterForm(){if(!ViewOnly.Opening&&!AccessCodes.CanUseApp(ProgramAccess.SlabFormatter))throw new Exception("Schedule Formatter access required.");AppBrand.Apply(this);Text="Foundation Schedule Formatter | DTCE Tool Kit";Size=new Size(1420,900);MinimumSize=new Size(1100,700);Font=ReportPaperScope.MakeFont(9f);StartPosition=FormStartPosition.CenterScreen;
  bars.Items.AddRange(new object[]{"Number of bars (11 - Ø20mm C/C)","Spacing (Ø20mm @ 300mm C/C)"});bars.SelectedIndex=0;
  var title=new Label{Text="FOUNDATION SCHEDULE FORMATTER",Dock=DockStyle.Top,Height=54,Padding=new Padding(12),Font=ReportPaperScope.MakeFont(18,FontStyle.Bold),ForeColor=PowTheme.Ink};
  var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(8)};var load=new Button{Text="Load source DXF",AutoSize=true};load.Click+=(s,e)=>Choose();tools.Controls.Add(load);
  Action<string> label=t=>tools.Controls.Add(new Label{Text=t,AutoSize=true,Padding=new Padding(4,8,0,0)});label("Mark prefix");tools.Controls.Add(prefix);tools.Controls.Add(merge);label("Bars");tools.Controls.Add(bars);label("Cover for the bar count (mm)");tools.Controls.Add(cover);
  var build=new Button{Text="Build preview",AutoSize=true};build.Click+=(s,e)=>Build();tools.Controls.Add(build);tools.Controls.Add(export);export.Click+=(s,e)=>Export();
  var notes=new Label{Dock=DockStyle.Top,Height=47,Padding=new Padding(10),Text="Footings with the same type, dimensions and bars are grouped and marked F-001, F-002 ... The RCDC footing marks and the columns of each row appear outside the table on the right. Choose the RCDC foundation layout with the schedule (Ctrl+click both) to get one DXF with the layout marked F-001 ... and the schedule beside it. Bars parallel to B are spread over L (and the other way): count = (width - 2 cover) / spacing, rounded up, + 1."};
  var tabs=new NavigationTabs{Dock=DockStyle.Fill};var values=new TabPage("Schedule values");var layout=new TabPage("DXF preview");var panel=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.FromArgb(33,40,46)};panel.Controls.Add(cad);layout.Controls.Add(panel);values.Controls.Add(grid);tabs.TabPages.Add(values);tabs.TabPages.Add(layout);
  foreach(var h in FootingFormatter.Headers.Concat(new[]{"RCDC footing / columns"}))grid.Columns.Add(h,h);grid.Columns[0].Frozen=true;grid.Columns[1].Width=170;for(int c=7;c<11;c++)grid.Columns[c].Width=150;grid.Columns[12].Width=260;
  grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;GridAppearance.Apply(grid);grid.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;grid.ColumnHeadersDefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;grid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;
  Controls.Add(tabs);Controls.Add(notes);Controls.Add(source);Controls.Add(tools);Controls.Add(title);Controls.Add(status);
  prefix.TextChanged+=(s,e)=>InvalidateOutput();merge.CheckedChanged+=(s,e)=>InvalidateOutput();bars.SelectedIndexChanged+=(s,e)=>InvalidateOutput();cover.ValueChanged+=(s,e)=>InvalidateOutput();FormClosed+=(s,e)=>{if(cad.Image!=null)cad.Image.Dispose();};FormatterChrome.Apply(this);
  #if !ADMIN_APP
  var renewal=new AccessRenewal(this);FormClosed+=(s,e)=>renewal.Dispose();
  #endif
 }
 void Guard(){if(!AccessCodes.CanUseApp(ProgramAccess.SlabFormatter))throw new Exception("Renew Schedule Formatter access.");}
 void InvalidateOutput(){result=null;export.Enabled=false;grid.Rows.Clear();if(cad.Image!=null){cad.Image.Dispose();cad.Image=null;}status.Text="Build preview to apply the prefix, grouping and bar settings.";}
 /* v16.10.22: the schedule and its layout in one pick (Ctrl+click both; layout optional), as the Beam / Slab formatters */
 void Choose(){try{Guard();using(var dialog=new OpenFileDialog{Title="Choose the footing schedule DXF and its layout DXF (Ctrl+click both; layout optional)",Filter="Footing schedule / layout DXF|*.dxf",Multiselect=true})if(dialog.ShowDialog(this)==DialogResult.OK)LoadFiles(dialog.FileNames);}catch(Exception x){AppMessage.Show(this,x.Message,"Footing source");}}
 internal void LoadSource(string input,string name){string material;FootingScheduleReader.Read(input,out material);raw=input;sourceName=name;source.Text=SourceText(material);InvalidateOutput();Build();}
 void Build(){if(busy)return;busy=true;try{Guard();if(raw==null)throw new Exception("Load the RCDC footing schedule DXF first.");InvalidateOutput();var built=FootingFormatter.Build(raw,prefix.Text,merge.Checked,(double)cover.Value,bars.SelectedIndex==0);
   foreach(var g in built.Groups){var v=g.Cells.Select(c=>(object)c.Replace("%%C","Ø")).ToList();v.Add(g.Originals+": "+g.Columns);grid.Rows.Add(v.ToArray());}
   cad.Image=Preview.Render(built.Drawing);result=built;export.Enabled=true;status.Text=built.SourceCount+" RCDC footings > "+built.Groups.Count+" rows"+(built.Notes.Count==0?"":" | "+string.Join(" ",built.Notes));}
  catch(Exception x){AppMessage.Show(this,x.Message,"Footing preview");}finally{busy=false;}}
 void Export(){if(!string.IsNullOrEmpty(layoutPath)){ExportWithLayout();return;}try{Guard();if(result==null)throw new Exception("Build preview first.");using(var dialog=new SaveFileDialog{Filter="Revised foundation DXF|*.dxf",FileName="Foundation Schedule - Revised.dxf"})if(dialog.ShowDialog(this)==DialogResult.OK){FootingFormatter.Export(result,dialog.FileName);status.Text="Exported: "+dialog.FileName;}}catch(Exception x){AppMessage.Show(this,x.Message,"Footing export");}}
}
}
