using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Printing;using System.Globalization;using System.IO;using System.Linq;using System.Threading;using System.Windows.Forms;using System.Xml;
namespace BeamScheduleFormatter {
/* Program of Works (POW) workspace (owner, 20 November 2026: "gawin yung POW as separate worksheet, walang password or code access";
   "buong worksheet sa app, kamukha niyan mismo, para iprint na lang thru the app"; "independent na siya sa .xlsm"; "saka lang
   mapapalitan kapag binago ko, masasave na parang xml"). The DPWH POW/ABC workbook (V6.02) is built into the app as a slim template
   (PowTemplate.xlsx: every sheet, formula, table, name, style and picture of the owner's workbook, without macros), so no .xlsm and no
   Excel are needed. All formulas are recalculated by the app (WbCalc), sheets are shown like Excel (WbRender) and printed on A4. The
   template's values stay as they are until the owner types a new value; the typed values are the POW project, saved as a .pow.xml file
   (root <PowWorkbook>). "Use another POW workbook" can still replace the built-in template with a newer DPWH version. */
sealed partial class PowWorkbookForm : Form {
 internal static string DataFolder{get{return SharedData.Folder("POW",Path.Combine("DTCE Tool Kit","POW"));}}
 /* a workbook chosen with "Use another POW workbook" wins over the built-in template */
 internal static string CustomTemplatePath{get{foreach(var n in new[]{"PowWorkbook.xlsm","PowWorkbook.xlsx"}){var p=Path.Combine(DataFolder,n);if(File.Exists(p))return p;}return null;}}
 static string LastProjectPath{get{return Path.Combine(DataFolder,"LastProject.txt");}}
 internal static byte[] BuiltInTemplate(){var asm=typeof(PowWorkbookForm).Assembly;using(var s=asm.GetManifestResourceStream("PowTemplate.xlsx")){if(s==null)return null;using(var ms=new MemoryStream()){s.CopyTo(ms);return ms.ToArray();}}}
 WbBook book;WbCalc calc;WbRender render;
 /* owner (20 November 2026, "ayusin mo ang GUI UI ng POW"): command bar with File / Print menus, a formula bar like Excel's, sheets grouped
    in main tabs with sub tabs (full captions at the top), a searchable DUPA list and a status bar */
 readonly NavigationTabs groups=new NavigationTabs{Dock=DockStyle.Fill};readonly Dictionary<string,NavigationTabs> subTabs=new Dictionary<string,NavigationTabs>();
 readonly WbSheetView view=new WbSheetView{Dock=DockStyle.Fill};readonly Label status=new Label{Dock=DockStyle.Bottom,Height=26,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,12,0),AutoEllipsis=true};
 readonly TextBox dupaSearch=new TextBox{Dock=DockStyle.Top};readonly ListBox dupaList=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.None};readonly Panel dupaPanel=new Panel{Dock=DockStyle.Left,Width=380};
 readonly Label cellName=new Label{Dock=DockStyle.Left,Width=170,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};readonly TextBox cellBox=new TextBox{Dock=DockStyle.Fill};readonly Label cellKind=new Label{Dock=DockStyle.Right,Width=210,TextAlign=ContentAlignment.MiddleRight,AutoEllipsis=true};
 WbSheet selSheet;int selRow,selCol;List<DupaItem> allDupas=new List<DupaItem>();bool fillingDupas;
 readonly CheckBox hideX=new CheckBox{Text="Hide rows marked X",Checked=true,AutoSize=true};readonly ComboBox zoom=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=76};
 /* typed values (the POW project) and the template values they replaced */
 readonly Dictionary<string,object> edits=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);readonly Dictionary<string,object> originals=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
 string projectPath;bool dirty;string templateName="";string boqSignature;
 readonly CheckBox linkBoq=new CheckBox{Text="BACKUP linked to Bill of Quantities",Checked=true,AutoSize=true};
 public PowWorkbookForm(){ProjectSave.Track(this);Text="Program of Works (POW)";/* the project title in the window title, as in every workspace (23 November 2026) */ProjectCaption.Attach(this);Font=ReportPaperScope.MakeFont(9.5f);BackColor=PowTheme.Background;Width=1280;Height=820;KeyPreview=true;
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Padding=new Padding(8,5,8,3),Name="PowCommandBar"};
  Func<string,Action,Button> btn=(t,h)=>{var b=new Button{Text=t,AutoSize=true,Height=30,Margin=new Padding(0,0,8,0)};b.Click+=(s,e)=>{try{h();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};bar.Controls.Add(b);return b;};
  Action<string,KeyValuePair<string,Action>?[]> menuBtn=(t,items)=>{var menu=new ContextMenuStrip();foreach(var item in items){if(item==null){menu.Items.Add(new ToolStripSeparator());continue;}var pair=item.Value;var parts=pair.Key.Split('\t');var entry=new ToolStripMenuItem(parts[0]);if(parts.Length>1)entry.ShortcutKeyDisplayString=parts[1];entry.Click+=(s,e)=>{try{pair.Value();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};menu.Items.Add(entry);}
   var b=new Button{Text=t+"  ▾",AutoSize=true,Height=30,Margin=new Padding(0,0,8,0),AccessibleName=t+" menu"};b.Click+=(s,e)=>menu.Show(b,new Point(0,b.Height));b.Disposed+=(s,e)=>menu.Dispose();bar.Controls.Add(b);};
  Func<string,Action,KeyValuePair<string,Action>?> mi=(t,a)=>new KeyValuePair<string,Action>(t,a);
  btn("Save POW",()=>SaveProject(false));
  menuBtn("File",new[]{mi("Save project\tCtrl+S",SaveProjectAll),mi("Save project as…\tCtrl+Shift+S",()=>ProjectFileMenu.SaveAs(this)),mi("Open project…\tCtrl+O",()=>ProjectFileMenu.OpenProject(this)),null,mi("New POW",NewProject),mi("Export the POW as a separate file…",()=>SaveProject(true)),mi("Import a separate POW file…",OpenProject),null,mi("Use another POW workbook…",ImportWorkbook)});
  menuBtn("Print",new[]{mi("Print this sheet…\tCtrl+P",()=>PrintSheets(false)),mi("Print preview",()=>PrintSheets(true)),null,mi("Print DUPA of items with quantity…",PrintDupas)});
  btn("Update BACKUP from Bill of Quantities",()=>SyncBoq(true));btn("Recalculate",()=>Recalculate(null));
  var options=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=new Padding(16,0,0,0),Padding=Padding.Empty};
  options.Controls.Add(new Label{Text="Zoom",AutoSize=true,Margin=new Padding(0,8,6,0)});zoom.Items.AddRange(new object[]{"50%","75%","100%","125%","150%","200%"});zoom.SelectedIndex=2;zoom.Margin=new Padding(0,4,12,0);options.Controls.Add(zoom);
  hideX.Margin=new Padding(0,7,12,0);options.Controls.Add(hideX);linkBoq.Margin=new Padding(0,7,0,0);options.Controls.Add(linkBoq);bar.Controls.Add(options);
  try{linkBoq.Checked=!File.Exists(Path.Combine(DataFolder,"BoqLinkOff.txt"));}catch(IOException){}
  linkBoq.CheckedChanged+=(s,e)=>{try{var f=Path.Combine(DataFolder,"BoqLinkOff.txt");if(linkBoq.Checked){if(File.Exists(f))File.Delete(f);boqSignature=null;SyncBoq(false);}else File.WriteAllText(f,"off");}catch(IOException){}};
  /* the link follows the Bill of Quantities whenever this window comes to the front */
  ParentChanged+=(s,e)=>HookHost();VisibleChanged+=(s,e)=>{HookHost();if(Visible)SyncBoq(false);};
  zoom.SelectedIndexChanged+=(s,e)=>{view.Zoom=float.Parse(zoom.Text.TrimEnd('%'),CultureInfo.InvariantCulture)/100f;};hideX.CheckedChanged+=(s,e)=>{view.Zoom=view.Zoom;};
  /* formula bar: cell address, its value or formula; input cells are typed here (Enter applies, Esc restores) */
  var formula=new Panel{Dock=DockStyle.Top,Height=34,Padding=new Padding(12,5,12,5)};cellName.Font=ReportPaperScope.MakeFont(9.5f,FontStyle.Bold);cellKind.ForeColor=PowTheme.Muted;
  formula.Controls.Add(cellBox);formula.Controls.Add(cellKind);formula.Controls.Add(cellName);cellBox.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;CommitCellBox();}else if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;ShowCell();}};cellBox.Enabled=false;
  /* DUPA list with search */
  dupaSearch.AccessibleName="Search pay items";dupaSearch.TextChanged+=(s,e)=>FillDupas();dupaPanel.Controls.Add(dupaList);dupaPanel.Controls.Add(new Panel{Dock=DockStyle.Top,Height=6});dupaPanel.Controls.Add(dupaSearch);dupaPanel.Controls.Add(new Label{Dock=DockStyle.Top,Height=24,Text="Search pay item no. or description",ForeColor=PowTheme.Muted,TextAlign=ContentAlignment.MiddleLeft});
  dupaPanel.Padding=new Padding(10,8,8,8);dupaList.DrawMode=DrawMode.OwnerDrawFixed;dupaList.ItemHeight=24;dupaList.Font=ReportPaperScope.MakeFont(9f);
  dupaList.DrawItem+=(s,e)=>{if(e.Index<0)return;var d=(DupaItem)dupaList.Items[e.Index];bool sel=(e.State&DrawItemState.Selected)!=0;using(var bg=new SolidBrush(sel?ModernUi.Selection:dupaList.BackColor))e.Graphics.FillRectangle(bg,e.Bounds);
   int sp=d.Label.IndexOf("   ");string code=sp<0?d.Label:d.Label.Substring(0,sp),desc=sp<0?"":d.Label.Substring(sp).Trim();using(var bold=new Font(dupaList.Font,FontStyle.Bold)){var w=TextRenderer.MeasureText(code,bold).Width;TextRenderer.DrawText(e.Graphics,code,bold,new Rectangle(e.Bounds.X+6,e.Bounds.Y,w,e.Bounds.Height),PowTheme.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
    TextRenderer.DrawText(e.Graphics,desc,dupaList.Font,new Rectangle(e.Bounds.X+10+Math.Max(w,78),e.Bounds.Y,e.Bounds.Width-16-Math.Max(w,78),e.Bounds.Height),PowTheme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);}};
  dupaList.Resize+=(s,e)=>dupaList.Invalidate();dupaList.SelectedIndexChanged+=(s,e)=>{if(!fillingDupas&&book!=null&&dupaList.SelectedItem!=null)ShowSheet(book.Sheet(((DupaItem)dupaList.SelectedItem).Sheet));};
  groups.SelectedIndexChanged+=(s,e)=>{if(currentStep==3)ShowTab();};
  view.CellActivated+=(sheet,r,c)=>{Select(sheet,r,c);if(cellBox.Enabled){cellBox.Focus();cellBox.SelectAll();}else EditCell(sheet,r,c);};view.CellSelected+=(sheet,r,c)=>Select(sheet,r,c);
  BuildStudio(formula);
  KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.S){if(e.Shift)ProjectFileMenu.SaveAs(this);else SaveProjectAll();e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.O){ProjectFileMenu.OpenProject(this);e.SuppressKeyPress=true;}else if(e.Control&&e.KeyCode==Keys.P){PrintSheets(false);e.SuppressKeyPress=true;}};
  FormClosing+=(s,e)=>{if(!ConfirmDiscard())e.Cancel=true;};
  Shown+=(s,e)=>{string first=pendingOpen;pendingOpen=null;if(first==null)first=StartProject();LoadTemplate(first);};}
 /* a project file chosen before the workbook had loaded opens once it has (it was dropped before) */
 string pendingOpen;
 /* the POW to start with: the open project file's own POW (none = the template), otherwise the last one opened (owner, 1 December 2026:
    "bakit nawawala yung file sa workspace") - never the last POW of another project while a project file is open */
 static string StartProject(){try{if(ProjectPackage.HasFile){string own=ProjectPackage.PathIfOpen("pow");return own!=null&&File.Exists(own)?own:null;}string last=File.Exists(LastProjectPath)?File.ReadAllText(LastProjectPath).Trim():null;return last!=null&&File.Exists(last)?last:null;}catch(Exception){return null;}}
 sealed class DupaItem{public string Sheet,Label;public override string ToString(){return Label;}}
 static readonly string[] Front={"FRONT PAGE","BOQ","DETAILED","ABC","SUM","SOQ","ITEMIZED","OSH","EQUIPMENT","BACKUP","CD","Contract Duration","Labor","PERR","CMPD","Indirect Cost"};
 bool IsDupa(WbSheet s){var v=s.Get(4,1);return v!=null&&"DETAILED UNIT PRICE ANALYSIS".Equals(Convert.ToString(v.Cached),StringComparison.OrdinalIgnoreCase);}
 void UpdateTitle(){string name=projectPath==null?"New POW (not saved)":Path.GetFileName(projectPath);string title="Program of Works (POW) - "+name+(dirty?" *":"");Text=title;var host=FindForm();if(Parent!=null&&host!=null&&host!=this)host.Text=title;UpdateHeader();}
 void ImportWorkbook(){if(!ConfirmDiscard())return;using(var d=new OpenFileDialog{Title="Use another DPWH POW workbook as the template",Filter="Excel workbook (*.xlsm;*.xlsx)|*.xlsm;*.xlsx"}){if(d.ShowDialog(this)!=DialogResult.OK)return;
   string ext=Path.GetExtension(d.FileName).ToLowerInvariant();string target=Path.Combine(DataFolder,"PowWorkbook"+ext);foreach(var old in new[]{"PowWorkbook.xlsm","PowWorkbook.xlsx"}){var p=Path.Combine(DataFolder,old);if(File.Exists(p)&&!string.Equals(p,target,StringComparison.OrdinalIgnoreCase))File.Delete(p);}
   File.Copy(d.FileName,target,true);projectPath=null;LoadTemplate(null);}}
 /* loads the template (built in, or the owner's own) and, if given, a saved POW project on top of it */
 void LoadTemplate(string project){Enabled=false;status.Text="Opening the POW workbook and computing all formulas…";Cursor=Cursors.WaitCursor;string custom=CustomTemplatePath;
  WbBook loaded=null;WbCalc c=null;Exception error=null;Dictionary<string,object> projectEdits=null;
  var t=new Thread(()=>{try{if(custom!=null){loaded=WbBook.Load(custom);}else{var bytes=BuiltInTemplate();if(bytes==null)throw new Exception("The built-in POW template is missing from this build.");loaded=WbBook.Load(new MemoryStream(bytes));loaded.SourceBytes=bytes;}
    c=new WbCalc(loaded);if(project!=null)projectEdits=ReadProject(project);c.CalculateAll();}catch(Exception x){error=x;}},512*1024*1024){IsBackground=true};
  t.Start();var timer=new System.Windows.Forms.Timer{Interval=200};timer.Tick+=(s,e)=>{if(t.IsAlive)return;timer.Stop();timer.Dispose();/* the window was closed while the workbook was loading (owner, 23 November 2026: "Cannot access a disposed object. NavigationTabs" from BuildTabs) */if(IsDisposed||Disposing||groups.IsDisposed)return;Enabled=true;Cursor=Cursors.Default;
   if(error!=null){status.Text="Could not open the POW workbook: "+error.Message;AppMessage.Show(this,error.Message,Text);return;}
   book=loaded;calc=c;templateName=custom!=null?Path.GetFileName(custom):"built-in DPWH POW V6.02";render=new WbRender(book,calc);render.RowHidden=RowHidden;view.Render=render;edits.Clear();originals.Clear();
   string note="";if(projectEdits!=null){int applied=Apply(projectEdits);projectPath=project;note=", "+applied+" saved value(s) from "+Path.GetFileName(project);WbCalc.RunWithLargeStack(()=>{calc.Reset();calc.CalculateAll();});}else projectPath=null;
   dirty=false;boqSignature=null;BuildTabs();FillRates();UpdateTitle();ShowStep(currentStep);status.Text=templateName+": "+book.Sheets.Count+" sheets, "+calc.Evaluated.ToString("N0")+" formulas computed"+note+". Double-click an input cell to change it.";SyncBoq(false);if(pendingOpen!=null){string p=pendingOpen;pendingOpen=null;if(!string.Equals(p,projectPath,StringComparison.OrdinalIgnoreCase))OpenProjectFile(p);}};timer.Start();}
 bool RowHidden(WbSheet s,int r){if(!hideX.Checked)return false;var c=s.Get(r,1);if(c==null)return false;var v=c.Formula!=null||c.ArrayMaster!=null?calc.CellValue(s,c):c.Cached;return v is string&&((string)v).Trim().Equals("X",StringComparison.OrdinalIgnoreCase);}
 /* sheets grouped in main tabs; each group shows its sheets as sub tabs (full captions at the top) */
 static readonly string[][] Groups={new[]{"Summary","FRONT PAGE","SUM","ABC","BOQ","SOQ"},new[]{"Detailed","DETAILED","ITEMIZED","BACKUP","OSH","EQUIPMENT"},new[]{"DUPA"},
  new[]{"Rates","Labor","PERR","CMPD","Indirect Cost","Hauling - Equipment","Hauling - Aggregates","Hauling - RSB","Hauling - Structural Steel","Hauling - Borrow","Hauling - Other Construction Ma"},new[]{"Contract Duration","CD","Contract Duration"}};
 void BuildTabs(){groups.TabPages.Clear();subTabs.Clear();var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var g in Groups){if(g[0]=="DUPA"){var dupas=book.Sheets.Where(IsDupa).ToList();if(dupas.Count==0)continue;var page=new TabPage("DUPA ("+dupas.Count+" pay items)"){Tag="DUPA"};groups.TabPages.Add(page);
    allDupas=dupas.Select(s=>{var desc=Convert.ToString(Val(s,16,5));return new DupaItem{Sheet=s.Name,Label=s.Name+"   "+desc};}).ToList();foreach(var s in dupas)used.Add(s.Name);continue;}
   var sheets=g.Skip(1).Select(n=>book.Sheet(n)).Where(s=>s!=null).ToList();if(sheets.Count==0)continue;AddGroup(g[0],sheets);foreach(var s in sheets)used.Add(s.Name);}
  var rest=book.Sheets.Where(s=>!used.Contains(s.Name)&&!s.Hidden).ToList();if(rest.Count>0)AddGroup("Take-off Sheets",rest);
  FillDupas();if(groups.TabPages.Count>0){groups.SelectedIndex=0;ShowTab();}}
 void AddGroup(string name,List<WbSheet> sheets){var page=new TabPage(name){Tag=name};groups.TabPages.Add(page);var sub=new NavigationTabs{Dock=DockStyle.Fill};if(sheets.Count==1)sub.StripHidden=true;
  foreach(var s in sheets)sub.TabPages.Add(new TabPage(s.Name){Tag=s});sub.SelectedIndexChanged+=(o,e)=>{if(currentStep==3)ShowTab();};page.Controls.Add(sub);subTabs[name]=sub;}
 void FillDupas(){fillingDupas=true;try{var keep=dupaList.SelectedItem as DupaItem;string q=dupaSearch.Text.Trim();dupaList.BeginUpdate();dupaList.Items.Clear();
   foreach(var d in allDupas)if(q==""||d.Label.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)dupaList.Items.Add(d);dupaList.EndUpdate();
   if(keep!=null&&dupaList.Items.Contains(keep))dupaList.SelectedItem=keep;else if(dupaList.Items.Count>0)dupaList.SelectedIndex=0;}finally{fillingDupas=false;}
  if(groups.SelectedTab!=null&&"DUPA".Equals(groups.SelectedTab.Tag)&&dupaList.SelectedItem!=null)ShowSheet(book.Sheet(((DupaItem)dupaList.SelectedItem).Sheet));}
 object Val(WbSheet s,int r,int c){var cell=s.Get(r,c);if(cell==null)return null;return cell.Formula!=null||cell.ArrayMaster!=null?calc.CellValue(s,cell):cell.Cached;}
 void ShowTab(){if(book==null||groups.SelectedTab==null)return;var page=groups.SelectedTab;
  if("DUPA".Equals(page.Tag)){if(dupaPanel.Parent!=page||view.Parent!=page){page.Controls.Add(view);page.Controls.Add(formulaBar);page.Controls.Add(dupaPanel);}var item=dupaList.SelectedItem as DupaItem;if(item!=null)ShowSheet(book.Sheet(item.Sheet));return;}
  NavigationTabs sub;if(!subTabs.TryGetValue(Convert.ToString(page.Tag),out sub)||sub.SelectedTab==null)return;if(view.Parent!=sub.SelectedTab){sub.SelectedTab.Controls.Add(view);sub.SelectedTab.Controls.Add(formulaBar);}ShowSheet(sub.SelectedTab.Tag as WbSheet);}
 void ShowSheet(WbSheet s){if(s==null)return;Cursor=Cursors.WaitCursor;try{view.Sheet=s;}finally{Cursor=Cursors.Default;}Select(s,0,0);}
 /* formula bar */
 void Select(WbSheet s,int r,int c){selSheet=s;selRow=r;selCol=c;ShowCell();}
 void ShowCell(){if(selSheet==null||selRow<1){cellName.Text=selSheet==null?"":selSheet.Name;cellBox.Text="";cellBox.Enabled=false;cellKind.Text="Select a cell";return;}
  var s=selSheet;int r=selRow,c=selCol;string at=s.Name+"!"+WbBook.ColumnName(c)+r;cellName.Text=WbBook.ColumnName(c)+r;var cell=s.Get(r,c);
  if(cell!=null&&(cell.Formula!=null||cell.ArrayMaster!=null)){cellBox.Text=cell.Formula!=null?"="+cell.Formula.Replace("\r","").Replace("\n"," "):"{array formula}";cellBox.Enabled=false;cellKind.Text="Formula  =  "+WbCalc.Text(Val(s,r,c));return;}
  cellBox.Enabled=true;cellBox.Text=cell==null?"":WbCalc.Text(cell.Cached);cellKind.Text=edits.ContainsKey(at)?"Your value (template: "+WbCalc.Text(originals[at])+")":"Input cell - type and press Enter";}
 void CommitCellBox(){if(selSheet==null||selRow<1||!cellBox.Enabled)return;var cell=selSheet.Get(selRow,selCol);string current=cell==null?"":WbCalc.Text(cell.Cached);if(cellBox.Text==current)return;Apply(selSheet,selRow,selCol,cellBox.Text);ShowCell();}
 void Apply(WbSheet s,int r,int c,string typed){object value=typed;double d;if(typed.Trim()=="")value=null;else if(double.TryParse(typed.Trim().Replace(",",""),NumberStyles.Float,CultureInfo.InvariantCulture,out d))value=d;
  string at=s.Name+"!"+WbBook.ColumnName(c)+r;SetValue(at,value);dirty=true;UpdateTitle();Recalculate(at);}
 /* typed inputs: constants only; formulas stay as in the workbook */
 void EditCell(WbSheet s,int r,int c){var cell=s.Get(r,c);if(cell!=null&&(cell.Formula!=null||cell.ArrayMaster!=null))status.Text=s.Name+"!"+WbBook.ColumnName(c)+r+" is computed by a formula; change the input cells it uses instead.";}
 /* sets one typed value, remembering the template value it replaces (a value equal to the template's is no longer an edit) */
 void SetValue(string at,object value){int bang=at.LastIndexOf('!');var s=book.Sheet(at.Substring(0,bang));int r,c;if(s==null||!WbBook.ParseA1(at.Substring(bang+1),out r,out c))return;var cell=s.GetOrAdd(r,c);if(cell.ArrayMaster!=null||cell.IsArrayMaster)return;
  /* the BACKUP quantity column follows the Bill of Quantities even where the template computes it with a formula (owner, 23 November
     2026: "bakit di pa din naalis yung mga quantities ... yung wala sa boq"): the formula is kept aside and comes back with New / Open */
  if(cell.Formula!=null){if(!BoqLinked(at))return;formulaOriginals[at]=new KeyValuePair<string,WbNode>(cell.Formula,cell.Ast);originals[at]=cell.Cached;cell.Formula=null;cell.Ast=null;cell.Value=null;cell.State=0;cell.Cached=value;edits[at]=value;return;}
  if(formulaOriginals.ContainsKey(at)){cell.Cached=value;edits[at]=value;return;}
  if(!originals.ContainsKey(at))originals[at]=cell.Cached;cell.Cached=value;if(Same(value,originals[at])){edits.Remove(at);originals.Remove(at);}else edits[at]=value;}
 readonly Dictionary<string,KeyValuePair<string,WbNode>> formulaOriginals=new Dictionary<string,KeyValuePair<string,WbNode>>(StringComparer.OrdinalIgnoreCase);
 internal static bool BoqLinked(string at){return at.StartsWith("BACKUP!"+WbBook.ColumnName(PowBackupLink.QuantityColumn),StringComparison.OrdinalIgnoreCase);}
 /* back to the template: the typed value is removed, a formula the link replaced comes back */
 void Restore(string at){KeyValuePair<string,WbNode> f;if(formulaOriginals.TryGetValue(at,out f)){int bang=at.LastIndexOf('!');var s=book.Sheet(at.Substring(0,bang));int r,c;if(s!=null&&WbBook.ParseA1(at.Substring(bang+1),out r,out c)){var cell=s.GetOrAdd(r,c);cell.Formula=f.Key;cell.Ast=f.Value;cell.Cached=originals[at];cell.Value=null;cell.State=0;}formulaOriginals.Remove(at);edits.Remove(at);originals.Remove(at);return;}object o;if(originals.TryGetValue(at,out o))SetValue(at,o);}
 static bool Same(object a,object b){if(a==null||(a is string&&(string)a==""))return b==null||(b is string&&(string)b=="");return a.Equals(b);}
 int Apply(Dictionary<string,object> values){int n=0;foreach(var kv in values){int before=edits.Count;SetValue(kv.Key,kv.Value);n++;}return n;}
 string Prompt(string title,string value){using(var f=new Form{Text=title,Width=460,Height=150,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,Font=Font}){
   var box=new TextBox{Text=value,Left=12,Top=14,Width=420};var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Left=262,Top=50,Width=80};var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,Left=352,Top=50,Width=80};
   f.Controls.AddRange(new Control[]{box,ok,cancel});f.AcceptButton=ok;f.CancelButton=cancel;return f.ShowDialog(this)==DialogResult.OK?box.Text:null;}}
 void Recalculate(string changed){if(calc==null)return;Cursor=Cursors.WaitCursor;try{WbCalc.RunWithLargeStack(()=>{calc.Reset();calc.CalculateAll();});}finally{Cursor=Cursors.Default;}view.Invalidate();if(currentStep==0)RefreshFields();else if(currentStep==2)FillItems();UpdateHeader();
  status.Text=(changed!=null?changed+" changed. ":"")+"All "+calc.Evaluated.ToString("N0")+" formulas recomputed."+(dirty?" Not saved yet (Save POW / Ctrl+S).":"");}
 /* POW project file (.pow.xml): the values typed in the app over the template */
 internal static string ProjectXml(Dictionary<string,object> values,string template){var doc=new XmlDocument();var root=doc.CreateElement("PowWorkbook");root.SetAttribute("version","1");root.SetAttribute("template",template??"");root.SetAttribute("app",Engine.Version);doc.AppendChild(root);
  foreach(var kv in values.OrderBy(k=>k.Key,StringComparer.OrdinalIgnoreCase)){var e=doc.CreateElement("Cell");e.SetAttribute("at",kv.Key);e.SetAttribute("type",kv.Value is double?"n":kv.Value is bool?"b":kv.Value==null?"":"s");if(kv.Value is double)e.InnerText=((double)kv.Value).ToString("R",CultureInfo.InvariantCulture);else if(kv.Value is bool)e.InnerText=(bool)kv.Value?"1":"0";else if(kv.Value!=null)e.InnerText=kv.Value.ToString();root.AppendChild(e);}
  using(var sw=new StringWriter()){using(var w=XmlWriter.Create(sw,new XmlWriterSettings{Indent=true,OmitXmlDeclaration=true}))doc.Save(w);return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n"+sw.ToString();}}
 internal static Dictionary<string,object> ReadProject(string path){var doc=new XmlDocument{XmlResolver=null};using(var r=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(r);
  if(doc.DocumentElement==null||doc.DocumentElement.Name!="PowWorkbook"){if(doc.DocumentElement!=null&&doc.DocumentElement.Name=="ProgramOfWorks")throw new Exception(Path.GetFileName(path)+" is a Bill of Quantities file. Open it in the Bill of Quantities workspace.");throw new Exception(Path.GetFileName(path)+" is not a Program of Works (POW) file.");}
  var values=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);foreach(XmlElement e in doc.DocumentElement.GetElementsByTagName("Cell")){object v=null;string type=e.GetAttribute("type");if(type=="n"){double d;if(double.TryParse(e.InnerText,NumberStyles.Float,CultureInfo.InvariantCulture,out d))v=d;}else if(type=="b")v=e.InnerText=="1";else if(type=="s")v=e.InnerText;values[e.GetAttribute("at")]=v;}return values;}
 bool ConfirmDiscard(){if(!dirty)return true;var r=AppMessage.Show(this,"Save the changes to "+(projectPath==null?"this POW":Path.GetFileName(projectPath))+" first?",Text,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);if(r==DialogResult.Cancel)return false;if(r==DialogResult.Yes)return SaveProject(false);return true;}
 bool SaveProject(bool saveAs){if(book==null)return false;string path=projectPath;if(!saveAs&&path==null){/* one project file */path=ProjectPackage.PathFor("pow",this);if(path==null)return false;}if(saveAs||path==null){using(var d=new SaveFileDialog{Title="Save POW",Filter="Program of Works (POW)|*.pow.xml",FileName=path==null?"Program-of-Works.pow.xml":Path.GetFileName(path),OverwritePrompt=true}){if(d.ShowDialog(this)!=DialogResult.OK)return false;path=d.FileName;}}
  try{PowProjectFileWriter.AtomicWrite(path,ProjectXml(edits,templateName));}catch(Exception ex){AppMessage.Show(this,"The POW was not saved: "+ex.Message,Text);return false;}
  projectPath=path;dirty=false;Remember(path);UpdateTitle();status.Text="Saved "+Path.GetFileName(path)+" ("+edits.Count+" value(s) changed from the template).";return true;}
 void OpenProject(){OpenProjectFile(null);}
 /* a file chosen elsewhere (the project's files from Project Information) */
 internal void OpenProjectFile(string chosen){if(book==null){if(chosen!=null)pendingOpen=chosen;return;}if(!ConfirmDiscard())return;var d=new OpenFileDialog{Title="Open POW",Filter="Program of Works (POW)|*.pow.xml|All files|*.*",FileName=chosen??""};using(d){if(chosen==null&&d.ShowDialog(this)!=DialogResult.OK)return;
   Dictionary<string,object> values;try{values=ReadProject(d.FileName);}catch(Exception ex){AppMessage.Show(this,ex.Message,Text);return;}
   foreach(var at in originals.Keys.ToList())Restore(at);edits.Clear();originals.Clear();formulaOriginals.Clear();Apply(values);projectPath=d.FileName;dirty=false;Remember(d.FileName);Recalculate(null);UpdateTitle();status.Text="Opened "+Path.GetFileName(d.FileName)+" ("+values.Count+" saved value(s)).";
   /* BACKUP follows the open Bill of Quantities again (the file holds the quantities of when it was saved) */boqSignature=null;SyncBoq(false);}}
 void NewProject(){if(book==null||!ConfirmDiscard())return;foreach(var at in originals.Keys.ToList())Restore(at);edits.Clear();originals.Clear();formulaOriginals.Clear();projectPath=null;dirty=false;try{File.Delete(LastProjectPath);}catch(IOException){}Recalculate(null);UpdateTitle();status.Text="New POW from the template. Change input cells, then Save POW.";boqSignature=null;SyncBoq(false);}
 /* Save project brings BACKUP up to date with the Bill of Quantities first (the link otherwise runs when this window comes to the front) */
 internal void SyncFromBoq(){SyncBoq(false);}
 Form hookedHost;
 void HookHost(){var host=TopLevelControl as Form;if(host==null||host==hookedHost)return;hookedHost=host;host.Activated+=(s,e)=>SyncBoq(false);}
 /* BACKUP column BC follows the Bill of Quantities workspace: each pay item's quantity goes to its BACKUP row (matched by row and item no.);
    item rows not in the Bill of Quantities are cleared. Nothing happens while the link is off or no Bill of Quantities is open. */
 void SyncBoq(bool interactive){if(book==null||calc==null)return;if(!linkBoq.Checked&&!interactive)return;var boq=ProgramOfWorksForm.OpenWorkspace;
  if(boq==null){if(interactive)AppMessage.Show(this,"Open the Bill of Quantities workspace (and its .boq.xml) first; its quantities then fill BACKUP here.",Text);return;}
  List<BoqPowItem> items;try{items=boq.PowBackupItems();}catch(Exception ex){if(interactive)AppMessage.Show(this,"The Bill of Quantities could not give its quantities: "+ex.Message,Text);return;}
  string sig=PowBackupLink.Signature(items);if(!interactive&&sig==boqSignature)return;boqSignature=sig;
  var plan=PowBackupLink.Plan(book,calc,items);int changed=0;foreach(var kv in plan.Values){var cur=CurrentValue(kv.Key);if(Same(cur,kv.Value))continue;SetValue(kv.Key,kv.Value);changed++;}
  if(changed>0){dirty=true;UpdateTitle();Recalculate(null);}
  status.Text="BACKUP linked to Bill of Quantities: "+plan.Matched+" pay item(s) placed"+(changed>0?", "+changed+" BACKUP quantity cell(s) updated":", no change")+(plan.Unmatched.Count>0?"; not found in BACKUP: "+string.Join(", ",plan.Unmatched.Take(6).Select(u=>u.Code))+(plan.Unmatched.Count>6?" …":""):"")+".";}
 object CurrentValue(string at){int bang=at.LastIndexOf('!');var s=book.Sheet(at.Substring(0,bang));int r,c;if(s==null||!WbBook.ParseA1(at.Substring(bang+1),out r,out c))return null;var cell=s.Get(r,c);return cell==null?null:cell.Cached;}
 static void Remember(string path){ProjectFiles.Remember("pow",path);try{File.WriteAllText(LastProjectPath,path);}catch(IOException){}catch(UnauthorizedAccessException){}}
 /* printing */
 void PrintSheets(bool preview){if(view.Sheet==null)return;Print(new List<WbSheet>{view.Sheet},preview);}
 void PrintDupas(){if(book==null)return;var detailed=book.Sheet("DETAILED");var codes=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  if(detailed!=null)for(int r=1;r<=detailed.MaxRow;r++){if(RowHidden(detailed,r))continue;var q=Val(detailed,r,51);var code=Val(detailed,r,2);if(q is double&&(double)q!=0&&code is string)codes.Add(((string)code).Trim());}
  var list=book.Sheets.Where(IsDupa).Where(s=>codes.Contains(Convert.ToString(Val(s,15,5)).Trim())).ToList();if(list.Count==0){AppMessage.Show(this,"No pay item has a quantity in DETAILED yet.",Text);return;}
  if(AppMessage.Show(this,"Print the DUPA of "+list.Count+" pay item(s) with a quantity?",Text,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;Print(list,true);}
 void Print(List<WbSheet> sheets,bool preview){var job=new WbPrintJob(render,sheets);using(var doc=job.Document()){doc.DocumentName="POW - "+string.Join(", ",sheets.Take(3).Select(s=>s.Name));
   if(preview){using(var dlg=new PrintPreviewDialog{Document=doc,Width=1100,Height=800,UseAntiAlias=true})dlg.ShowDialog(this);}else{using(var dlg=new PrintDialog{Document=doc,UseEXDialog=true,AllowSomePages=true}){if(dlg.ShowDialog(this)==DialogResult.OK)doc.Print();}}}}
}
/* on-screen sheet: print area, zoom, selection; double-click asks to edit */
sealed class WbSheetView : ScrollableControl {
 WbSheet sheet;float zoom=1;public WbRender Render;public event Action<WbSheet,int,int> CellActivated,CellSelected;int selR,selC;
 public WbSheetView(){DoubleBuffered=true;AutoScroll=true;BackColor=Color.FromArgb(230,232,236);SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.Selectable,true);}
 public WbSheet Sheet{get{return sheet;}set{sheet=value;selR=0;selC=0;AutoScrollPosition=Point.Empty;Measure();Invalidate();}}
 public float Zoom{get{return zoom;}set{zoom=value;Measure();Invalidate();}}
 float px;float Px{get{if(px==0){using(var g=CreateGraphics())px=g.DpiX/72f;}return px;}}const int Margin=16;
 WbSheetLayout L{get{return Render.Book.Layout(sheet);}}
 void Measure(){if(sheet==null||Render==null){AutoScrollMinSize=Size.Empty;return;}var l=L;double w=0,h=0;for(int c=l.PrintC1;c<=l.PrintC2;c++)w+=Render.ColWidthPt(l,c);for(int r=l.PrintR1;r<=l.PrintR2;r++)h+=Render.RowHeightPt(sheet,l,r);AutoScrollMinSize=new Size((int)(w*Px*zoom)+2*Margin,(int)(h*Px*zoom)+2*Margin);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(sheet==null||Render==null)return;var l=L;var g=e.Graphics;
  g.TranslateTransform(AutoScrollPosition.X+Margin,AutoScrollPosition.Y+Margin);double w=0,h=0;for(int c=l.PrintC1;c<=l.PrintC2;c++)w+=Render.ColWidthPt(l,c);for(int r=l.PrintR1;r<=l.PrintR2;r++)h+=Render.RowHeightPt(sheet,l,r);
  g.FillRectangle(Brushes.White,0,0,(float)(w*Px*zoom),(float)(h*Px*zoom));WbRender.PointSpace(g,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
  /* visible rows in points */
  float top=(-AutoScrollPosition.Y-Margin)/(Px*zoom),bottom=top+ClientSize.Height/(Px*zoom);int r1=l.PrintR1;float y=0;while(r1<l.PrintR2&&y+(float)Render.RowHeightPt(sheet,l,r1)<top){y+=(float)Render.RowHeightPt(sheet,l,r1);r1++;}
  int r2=r1;float y2=y;while(r2<l.PrintR2&&y2<bottom){y2+=(float)Render.RowHeightPt(sheet,l,r2);r2++;}
  /* start drawing a little above so merged blocks crossing the top edge are drawn */int back=Math.Max(l.PrintR1,r1-20);float yb=y;for(int r=back;r<r1;r++)yb-=(float)Render.RowHeightPt(sheet,l,r);
  Render.Draw(g,sheet,back,l.PrintC1,r2,l.PrintC2,0,yb);
  if(selR>0){var rc=CellRect(selR,selC);if(!rc.IsEmpty)using(var p=new Pen(Color.FromArgb(0,120,212),1.2f))g.DrawRectangle(p,rc.X,rc.Y,rc.Width,rc.Height);}}
 RectangleF CellRect(int r,int c){var l=L;WbMerge m;int r2=r,c2=c;if(l.MergeAt.TryGetValue(WbSheet.Key(r,c),out m)){r=m.R1;c=m.C1;r2=m.R2;c2=m.C2;}float x=0,y=0,w=0,h=0;for(int k=l.PrintC1;k<c;k++)x+=(float)Render.ColWidthPt(l,k);for(int k=c;k<=c2;k++)w+=(float)Render.ColWidthPt(l,k);for(int k=l.PrintR1;k<r;k++)y+=(float)Render.RowHeightPt(sheet,l,k);for(int k=r;k<=r2;k++)h+=(float)Render.RowHeightPt(sheet,l,k);return new RectangleF(x,y,w,h);}
 bool Hit(Point p,out int row,out int col){row=0;col=0;if(sheet==null||Render==null)return false;var l=L;float x=(p.X-AutoScrollPosition.X-Margin)/(Px*zoom),y=(p.Y-AutoScrollPosition.Y-Margin)/(Px*zoom);if(x<0||y<0)return false;
  float acc=0;for(int c=l.PrintC1;c<=l.PrintC2;c++){acc+=(float)Render.ColWidthPt(l,c);if(x<acc){col=c;break;}}acc=0;for(int r=l.PrintR1;r<=l.PrintR2;r++){acc+=(float)Render.RowHeightPt(sheet,l,r);if(y<acc){row=r;break;}}return row>0&&col>0;}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();int r,c;if(Hit(e.Location,out r,out c)){var l=L;WbMerge m;if(l.MergeAt.TryGetValue(WbSheet.Key(r,c),out m)){r=m.R1;c=m.C1;}selR=r;selC=c;Invalidate();if(CellSelected!=null)CellSelected(sheet,r,c);}}
 protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);int r,c;if(Hit(e.Location,out r,out c)&&CellActivated!=null)CellActivated(sheet,r,c);}
 protected override void OnMouseWheel(MouseEventArgs e){if((ModifierKeys&Keys.Control)!=0){Zoom=Math.Max(0.3f,Math.Min(4f,zoom*(e.Delta>0?1.1f:1/1.1f)));return;}base.OnMouseWheel(e);}
}
/* A4 pages for a list of sheets: print area, fit-to-width or scale, manual row breaks, centred, header / footer with picture */
sealed class WbPrintJob {
 readonly WbRender render;readonly List<WbSheet> sheets;sealed class Page{public WbSheet Sheet;public int R1,R2;public float Scale;public int Number,Of;}readonly List<Page> pages=new List<Page>();int next;
 public WbPrintJob(WbRender r,List<WbSheet> s){render=r;sheets=s;}
 public PrintDocument Document(){var doc=new PrintDocument();var a4=new PaperSize("A4",827,1169);doc.DefaultPageSettings.PaperSize=a4;doc.DefaultPageSettings.Margins=new Margins(0,0,0,0);doc.OriginAtMargins=false;
  doc.BeginPrint+=(s,e)=>{Paginate();next=0;};doc.QueryPageSettings+=(s,e)=>{if(next<pages.Count){e.PageSettings.Landscape=render.Book.Layout(pages[next].Sheet).Landscape;e.PageSettings.PaperSize=a4;}};
  doc.PrintPage+=(s,e)=>{if(next>=pages.Count){e.HasMorePages=false;return;}DrawPage(e.Graphics,pages[next]);next++;e.HasMorePages=next<pages.Count;};return doc;}
 /* page images (used by the self-test and for saving pictures of the printout) */
 public List<Bitmap> Images(float dpi,int max){Paginate();var list=new List<Bitmap>();foreach(var p in pages.Take(max)){var l=render.Book.Layout(p.Sheet);float pw=l.Landscape?842f:595f,ph=l.Landscape?595f:842f;var bmp=new Bitmap((int)(pw*dpi/72),(int)(ph*dpi/72));bmp.SetResolution(dpi,dpi);using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);DrawPage(g,p);}list.Add(bmp);}return list;}
 public int PageCount{get{Paginate();return pages.Count;}}
 void Paginate(){pages.Clear();foreach(var s in sheets){var l=render.Book.Layout(s);float pw=(l.Landscape?842f:595f),ph=(l.Landscape?595f:842f);float aw=pw-(float)((l.MarginL+l.MarginR)*72),ah=ph-(float)((l.MarginT+l.MarginB)*72);
   double w=0;for(int c=l.PrintC1;c<=l.PrintC2;c++)w+=render.ColWidthPt(l,c);float scale=l.FitToPage?(l.FitWidth>0?Math.Min(1f,aw/(float)Math.Max(1,w)):1f):l.Scale/100f;
   if(l.FitToPage&&l.FitHeight>0){double h=0;for(int r=l.PrintR1;r<=l.PrintR2;r++)h+=render.RowHeightPt(s,l,r);scale=Math.Min(scale,ah*l.FitHeight/(float)Math.Max(1,h));}
   var breaks=new HashSet<int>(l.RowBreaks);int start=l.PrintR1;float used=0;var mine=new List<Page>();
   for(int r=l.PrintR1;r<=l.PrintR2;r++){float h=(float)render.RowHeightPt(s,l,r)*scale;if(used+h>ah&&r>start){mine.Add(new Page{Sheet=s,R1=start,R2=r-1,Scale=scale});start=r;used=0;}used+=h;if(breaks.Contains(r)&&r<l.PrintR2){mine.Add(new Page{Sheet=s,R1=start,R2=r,Scale=scale});start=r+1;used=0;}}
   if(start<=l.PrintR2)mine.Add(new Page{Sheet=s,R1=start,R2=l.PrintR2,Scale=scale});
   /* skip pages whose rows are all hidden */mine=mine.Where(p=>Enumerable.Range(p.R1,p.R2-p.R1+1).Any(r=>render.RowHeightPt(s,l,r)>0)).ToList();for(int i=0;i<mine.Count;i++){mine[i].Number=i+1;mine[i].Of=mine.Count;}pages.AddRange(mine);}}
 void DrawPage(Graphics g,Page p){var l=render.Book.Layout(p.Sheet);WbRender.PointSpace(g,1);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
  float pw=l.Landscape?842f:595f,ph=l.Landscape?595f:842f;double w=0;for(int c=l.PrintC1;c<=l.PrintC2;c++)w+=render.ColWidthPt(l,c);float left=(float)(l.MarginL*72),top=(float)(l.MarginT*72);
  if(l.CenterH){float aw=pw-(float)((l.MarginL+l.MarginR)*72);left+=Math.Max(0,(aw-(float)w*p.Scale)/2);}
  var state=g.Save();g.TranslateTransform(left,top);g.ScaleTransform(p.Scale,p.Scale);render.Draw(g,p.Sheet,p.R1,l.PrintC1,p.R2,l.PrintC2,0,0);g.Restore(state);
  HeaderFooter(g,l.Header,l.HeaderPicture,p,pw,(float)(l.MarginHeader*72),true);HeaderFooter(g,l.Footer,l.FooterPicture,p,pw,ph-(float)(l.MarginFooter*72),false);}
 void HeaderFooter(Graphics g,string code,byte[] picture,Page p,float pw,float y,bool header){if(string.IsNullOrEmpty(code))return;var parts=new Dictionary<char,string>{{'L',""},{'C',""},{'R',""}};char cur='C';
  for(int i=0;i<code.Length;i++){if(code[i]=='&'&&i+1<code.Length&&"LCR".IndexOf(code[i+1])>=0){cur=code[i+1];i++;continue;}parts[cur]+=code[i];}
  foreach(var kv in parts){var text=kv.Value;if(text=="")continue;float size=8;var m=System.Text.RegularExpressions.Regex.Match(text,@"&(\d+)");if(m.Success)size=Math.Max(5,float.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture));
   bool pic=text.Contains("&G");text=System.Text.RegularExpressions.Regex.Replace(text,"&\"[^\"]*\"","");text=System.Text.RegularExpressions.Regex.Replace(text,@"&\d+","");text=text.Replace("&P",p.Number.ToString()).Replace("&N",p.Of.ToString()).Replace("&A",p.Sheet.Name).Replace("&D",DateTime.Today.ToString("M/d/yyyy")).Replace("&G","").Replace("&&","\u0001").Replace("&B","").Replace("&I","").Replace("&U","").Replace("\u0001","&");
   float x=kv.Key=='L'?36:kv.Key=='C'?pw/2:pw-36;
   if(pic&&picture!=null){try{using(var img=Image.FromStream(new MemoryStream(picture))){float ih=Math.Min(40,img.Height*72f/Math.Max(1,img.VerticalResolution)),iw=ih*img.Width/Math.Max(1,img.Height);float ix=kv.Key=='L'?x:kv.Key=='C'?x-iw/2:x-iw;g.DrawImage(img,ix,header?y:y-ih,iw,ih);}}catch(ArgumentException){}}
   if(text.Trim()=="")continue;using(var font=new Font("Arial",size,GraphicsUnit.World)){var sz=g.MeasureString(text,font);float tx=kv.Key=='L'?x:kv.Key=='C'?x-sz.Width/2:x-sz.Width;g.DrawString(text,font,Brushes.Black,new RectangleF(tx,header?y:y-sz.Height,sz.Width+20,sz.Height+4));}}}
}
}
