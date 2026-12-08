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
 readonly CheckBox linkBoq=new CheckBox{Text="Quantities linked to the Bill of Quantities",Checked=true,AutoSize=true};
 public PowWorkbookForm(){ProjectSave.Track(this);Text="Program of Works (POW)";/* the project title in the window title, as in every workspace (23 November 2026) */ProjectCaption.Attach(this);Font=ReportPaperScope.MakeFont(9.5f);BackColor=PowTheme.Background;Width=1280;Height=820;KeyPreview=true;
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Padding=new Padding(8,5,8,3),Name="PowCommandBar"};
  Func<string,Action,Button> btn=(t,h)=>{var b=new Button{Text=t,AutoSize=true,Height=30,Margin=new Padding(0,0,8,0)};b.Click+=(s,e)=>{try{h();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};bar.Controls.Add(b);return b;};
  Action<string,KeyValuePair<string,Action>?[]> menuBtn=(t,items)=>{var menu=new ContextMenuStrip();foreach(var item in items){if(item==null){menu.Items.Add(new ToolStripSeparator());continue;}var pair=item.Value;var parts=pair.Key.Split('\t');var entry=new ToolStripMenuItem(parts[0]);if(parts.Length>1)entry.ShortcutKeyDisplayString=parts[1];entry.Click+=(s,e)=>{try{pair.Value();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};menu.Items.Add(entry);}
   var b=new Button{Text=t+"  ▾",AutoSize=true,Height=30,Margin=new Padding(0,0,8,0),AccessibleName=t+" menu"};b.Click+=(s,e)=>menu.Show(b,new Point(0,b.Height));b.Disposed+=(s,e)=>menu.Dispose();bar.Controls.Add(b);};
  Func<string,Action,KeyValuePair<string,Action>?> mi=(t,a)=>new KeyValuePair<string,Action>(t,a);
  /* Save ▾ / Print ▾ the same in every workspace (owner, 8 December 2026) */
  bar.Controls.Add(ScopeBar.Save(this,"Program of Works (POW)",()=>SaveProjectAll(),"Save the POW only (separate file)…",()=>SaveProject(true),"Open a separate POW file…",()=>OpenProject(),30));
  bar.Controls.Add(ScopeBar.Print(this,"Program of Works (POW)",PowPrintItems,30));
  menuBtn("More",new[]{mi("New POW",NewProject),null,mi("Export POW settings (rates, DUPA sheets)…",ExportRateSettings),mi("Import POW settings…",ImportRateSettings),mi("Use the built-in rates again",RemoveRateSettings),null,mi("Use another POW workbook…",ImportWorkbook)});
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
  /* Add material / labor / equipment (PowPickRate.cs) */var adds=new TableLayoutPanel{Dock=DockStyle.Bottom,Height=34,ColumnCount=3,Padding=new Padding(0,4,0,0)};for(int i=0;i<3;i++)adds.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.3f));
  foreach(var kv in new[]{new KeyValuePair<string,int>("+ Material",3),new KeyValuePair<string,int>("+ Labor",1),new KeyValuePair<string,int>("+ Equipment",2)}){int part=kv.Value;var ab=new Button{Text=kv.Key,Dock=DockStyle.Fill,Margin=new Padding(0,0,4,0),AccessibleName="Add "+kv.Key.Substring(2).ToLowerInvariant()};ab.Click+=(s,e)=>{try{AddTo(part);}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};adds.Controls.Add(ab);}
  dupaPanel.Controls.Add(adds);dupaPanel.Width=300;
  dupaPanel.Padding=new Padding(10,8,8,8);dupaList.DrawMode=DrawMode.OwnerDrawFixed;dupaList.ItemHeight=24;dupaList.Font=ReportPaperScope.MakeFont(9f);
  dupaList.DrawItem+=(s,e)=>{if(e.Index<0)return;var d=(DupaItem)dupaList.Items[e.Index];bool sel=(e.State&DrawItemState.Selected)!=0;using(var bg=new SolidBrush(sel?ModernUi.Selection:dupaList.BackColor))e.Graphics.FillRectangle(bg,e.Bounds);
   int sp=d.Label.IndexOf("   ");string code=sp<0?d.Label:d.Label.Substring(0,sp),desc=sp<0?"":d.Label.Substring(sp).Trim();using(var bold=new Font(dupaList.Font,FontStyle.Bold)){var w=TextRenderer.MeasureText(code,bold).Width;TextRenderer.DrawText(e.Graphics,code,bold,new Rectangle(e.Bounds.X+6,e.Bounds.Y,w,e.Bounds.Height),PowTheme.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
    TextRenderer.DrawText(e.Graphics,desc,dupaList.Font,new Rectangle(e.Bounds.X+10+Math.Max(w,78),e.Bounds.Y,e.Bounds.Width-16-Math.Max(w,78),e.Bounds.Height),PowTheme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);}};
  dupaList.Resize+=(s,e)=>dupaList.Invalidate();dupaList.SelectedIndexChanged+=(s,e)=>{if(!fillingDupas&&book!=null&&dupaList.SelectedItem!=null)ShowSheet(book.Sheet(((DupaItem)dupaList.SelectedItem).Sheet));};
  groups.SelectedIndexChanged+=(s,e)=>{if(currentStep==3)ShowTab();};InitCmpd();
  view.CellActivated+=(sheet,r,c)=>{if(ToggleVat(sheet,r,c))return;if(PickRate(sheet,r,c))return;Select(sheet,r,c);if(cellBox.Enabled){cellBox.Focus();cellBox.SelectAll();}else EditCell(sheet,r,c);};view.CellSelected+=(sheet,r,c)=>Select(sheet,r,c);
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
  WbBook loaded=null;WbCalc c=null;PowRateLinks.Report rates=null;int rsApplied=0;Exception error=null;Dictionary<string,object> projectEdits=null;
  var t=new Thread(()=>{try{if(custom!=null){loaded=WbBook.Load(custom);}else{var bytes=BuiltInTemplate();if(bytes==null)throw new Exception("The built-in POW template is missing from this build.");loaded=WbBook.Load(new MemoryStream(bytes));loaded.SourceBytes=bytes;}
    rates=PowRateLinks.Apply(loaded);rsApplied=ApplyRateSettings(loaded,ReadRateSettings());PowRateLinks.FitDupaPrint(loaded);c=new WbCalc(loaded);if(project!=null)projectEdits=ReadProject(project);c.CalculateAll();}catch(Exception x){error=x;}},512*1024*1024){IsBackground=true};
  t.Start();var timer=new System.Windows.Forms.Timer{Interval=200};timer.Tick+=(s,e)=>{if(t.IsAlive)return;timer.Stop();timer.Dispose();/* the window was closed while the workbook was loading (owner, 23 November 2026: "Cannot access a disposed object. NavigationTabs" from BuildTabs) */if(IsDisposed||Disposing||groups.IsDisposed)return;Enabled=true;Cursor=Cursors.Default;
   if(error!=null){status.Text="Could not open the POW workbook: "+error.Message;AppMessage.Show(this,error.Message,Text);return;}
   book=loaded;calc=c;defaultsApplied=rsApplied;defaultsFrom=rsApplied>0?RateSettingsSource():null;templateName=custom!=null?Path.GetFileName(custom):"built-in DPWH POW V6.02";render=new WbRender(book,calc);render.RowHidden=RowHidden;view.Render=render;edits.Clear();originals.Clear();
   string note="";if(projectEdits!=null){int applied=Apply(projectEdits);RelinkPicked(projectEdits.Keys);projectPath=project;note=", "+applied+" saved value(s) from "+Path.GetFileName(project);WbCalc.RunWithLargeStack(()=>{calc.Reset();calc.CalculateAll();});}else projectPath=null;
   dirty=false;boqSignature=null;BuildTabs();FillRates();UpdateTitle();ShowStep(currentStep);status.Text=templateName+": "+book.Sheets.Count+" sheets, "+calc.Evaluated.ToString("N0")+" formulas computed"+note+RatesNote(rates)+RateSettingsNote()+". Double-click an input cell to change it.";SyncBoq(false);if(pendingOpen!=null){string p=pendingOpen;pendingOpen=null;if(!string.Equals(p,projectPath,StringComparison.OrdinalIgnoreCase))OpenProjectFile(p);}};timer.Start();}
 bool RowHidden(WbSheet s,int r){if(CmpdHidden(s,r))return true;if(!hideX.Checked)return false;var c=s.Get(r,1);if(c==null)return false;var v=c.Formula!=null||c.ArrayMaster!=null?calc.CellValue(s,c):c.Cached;return v is string&&((string)v).Trim().Equals("X",StringComparison.OrdinalIgnoreCase);}
 /* sheets grouped in main tabs; each group shows its sheets as sub tabs (full captions at the top) */
 static readonly string[][] Groups={new[]{"Summary","FRONT PAGE","SUM","ABC","BOQ","SOQ"},new[]{"Detailed","DETAILED","ITEMIZED","OSH","EQUIPMENT"},new[]{"DUPA"},
  new[]{"Rates","Labor","PERR","CMPD","Indirect Cost","Hauling - Equipment","Hauling - Aggregates","Hauling - RSB","Hauling - Structural Steel","Hauling - Borrow","Hauling - Other Construction Ma"},new[]{"Contract Duration","CD","Contract Duration"}};
 void BuildTabs(){groups.TabPages.Clear();subTabs.Clear();var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var g in Groups){if(g[0]=="DUPA"){var dupas=book.Sheets.Where(IsDupa).ToList();if(dupas.Count==0)continue;var page=new TabPage("DUPA ("+dupas.Count+" pay items)"){Tag="DUPA"};groups.TabPages.Add(page);
    allDupas=dupas.Select(s=>{var desc=Convert.ToString(Val(s,16,5));return new DupaItem{Sheet=s.Name,Label=s.Name+"   "+desc};}).ToList();foreach(var s in dupas)used.Add(s.Name);continue;}
   var sheets=g.Skip(1).Select(n=>book.Sheet(n)).Where(s=>s!=null).ToList();if(sheets.Count==0)continue;AddGroup(g[0],sheets);foreach(var s in sheets)used.Add(s.Name);}
  /* BACKUP is not shown (owner, 3 December 2026: "remove backup pero yung quantities naka link na sa boq workspace"): it stays in the workbook and still takes the Bill of Quantities quantities */used.Add("BACKUP");var rest=book.Sheets.Where(s=>!used.Contains(s.Name)&&!s.Hidden).ToList();if(rest.Count>0)AddGroup("Take-off Sheets",rest);
  AddSummaryPage();FillDupas();if(groups.TabPages.Count>0){groups.SelectedIndex=0;ShowTab();}}
 void AddGroup(string name,List<WbSheet> sheets){var page=new TabPage(name){Tag=name};groups.TabPages.Add(page);var sub=new NavigationTabs{Dock=DockStyle.Fill};if(sheets.Count==1)sub.StripHidden=true;
  foreach(var s in sheets)sub.TabPages.Add(new TabPage(s.Name){Tag=s});sub.SelectedIndexChanged+=(o,e)=>{if(currentStep==3)ShowTab();};page.Controls.Add(sub);subTabs[name]=sub;}
 void FillDupas(){fillingDupas=true;try{var keep=dupaList.SelectedItem as DupaItem;string q=dupaSearch.Text.Trim();dupaList.BeginUpdate();dupaList.Items.Clear();
   foreach(var d in allDupas)if(q==""||d.Label.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)dupaList.Items.Add(d);dupaList.EndUpdate();
   if(keep!=null&&dupaList.Items.Contains(keep))dupaList.SelectedItem=keep;else if(dupaList.Items.Count>0)dupaList.SelectedIndex=0;}finally{fillingDupas=false;}
  if(groups.SelectedTab!=null&&"DUPA".Equals(groups.SelectedTab.Tag)&&dupaList.SelectedItem!=null)ShowSheet(book.Sheet(((DupaItem)dupaList.SelectedItem).Sheet));}
 object Val(WbSheet s,int r,int c){var cell=s.Get(r,c);if(cell==null)return null;return cell.Formula!=null||cell.ArrayMaster!=null?calc.CellValue(s,cell):cell.Cached;}
 void ShowTab(){if(book==null||groups.SelectedTab==null)return;var page=groups.SelectedTab;
  if("DUPA".Equals(page.Tag)){if(dupaPanel.Parent!=page||view.Parent!=page){page.Controls.Add(view);page.Controls.Add(formulaBar);page.Controls.Add(dupaPanel);}var item=dupaList.SelectedItem as DupaItem;if(item!=null)ShowSheet(book.Sheet(item.Sheet));return;}
  NavigationTabs sub;if(!subTabs.TryGetValue(Convert.ToString(page.Tag),out sub)||sub.SelectedTab==null)return;if(view.Parent!=sub.SelectedTab){sub.SelectedTab.Controls.Add(view);sub.SelectedTab.Controls.Add(formulaBar);}PlaceCmpd(sub.SelectedTab,sub.SelectedTab.Tag as WbSheet);ShowSheet(sub.SelectedTab.Tag as WbSheet);}
 void ShowSheet(WbSheet s){if(s==null)return;Cursor=Cursors.WaitCursor;try{view.Sheet=s;}finally{Cursor=Cursors.Default;}Select(s,0,0);}
 /* formula bar */
 void Select(WbSheet s,int r,int c){selSheet=s;selRow=r;selCol=c;ShowCell();}
 void ShowCell(){if(selSheet==null||selRow<1){cellName.Text=selSheet==null?"":selSheet.Name;cellBox.Text="";cellBox.Enabled=false;cellKind.Text="Select a cell";return;}
  var s=selSheet;int r=selRow,c=selCol;string at=s.Name+"!"+WbBook.ColumnName(c)+r;cellName.Text=WbBook.ColumnName(c)+r;var cell=s.Get(r,c);
  if(cell!=null&&(cell.Formula!=null||cell.ArrayMaster!=null)){cellBox.Text=cell.Formula!=null?"="+cell.Formula.Replace("\r","").Replace("\n"," "):"{array formula}";cellBox.Enabled=false;cellKind.Text="Formula  =  "+WbCalc.Text(Val(s,r,c));return;}
  if(PowRateLinks.Locked(s,r,c)){cellBox.Text=cell==null?"":WbCalc.Text(cell.Cached);cellBox.Enabled=false;cellKind.Text=PowRateLinks.LockedMessage;return;}
  cellBox.Enabled=true;cellBox.Text=cell==null?"":WbCalc.Text(cell.Cached);cellKind.Text=edits.ContainsKey(at)?"Your value (template: "+WbCalc.Text(originals[at])+")":"Input cell - type and press Enter";}
 void CommitCellBox(){if(selSheet==null||selRow<1||!cellBox.Enabled)return;var cell=selSheet.Get(selRow,selCol);string current=cell==null?"":WbCalc.Text(cell.Cached);if(cellBox.Text==current)return;Apply(selSheet,selRow,selCol,cellBox.Text);ShowCell();}
 void Apply(WbSheet s,int r,int c,string typed){object value=typed;double d;if(typed.Trim()=="")value=null;else if(double.TryParse(typed.Trim().Replace(",",""),NumberStyles.Float,CultureInfo.InvariantCulture,out d))value=d;
  string at=s.Name+"!"+WbBook.ColumnName(c)+r;SetValue(at,value);dirty=true;UpdateTitle();Recalculate(at);}
 /* typed inputs: constants only; formulas stay as in the workbook */
 void EditCell(WbSheet s,int r,int c){if(PowRateLinks.Locked(s,r,c)){status.Text=PowRateLinks.LockedMessage;return;}var cell=s.Get(r,c);if(cell!=null&&(cell.Formula!=null||cell.ArrayMaster!=null))status.Text=s.Name+"!"+WbBook.ColumnName(c)+r+" is computed by a formula; change the input cells it uses instead.";}
 /* sets one typed value, remembering the template value it replaces (a value equal to the template's is no longer an edit) */
 void SetValue(string at,object value){int bang=at.LastIndexOf('!');var s=book.Sheet(at.Substring(0,bang));int r,c;if(s==null||!WbBook.ParseA1(at.Substring(bang+1),out r,out c))return;if(PowRateLinks.Locked(s,r,c))return;if(PowRateLinks.IsVatCell(book,s,c)&&r>2)value=VatValue(value);var cell=s.GetOrAdd(r,c);if(cell.ArrayMaster!=null||cell.IsArrayMaster)return;
  /* the BACKUP quantity column follows the Bill of Quantities even where the template computes it with a formula (owner, 23 November
     2026: "bakit di pa din naalis yung mga quantities ... yung wala sa boq"): the formula is kept aside and comes back with New / Open */
  if(cell.Formula!=null){if(!BoqLinked(at))return;formulaOriginals[at]=new KeyValuePair<string,WbNode>(cell.Formula,cell.Ast);originals[at]=cell.Cached;cell.Formula=null;cell.Ast=null;cell.Value=null;cell.State=0;cell.Cached=value;edits[at]=value;return;}
  if(formulaOriginals.ContainsKey(at)){cell.Cached=value;edits[at]=value;return;}
  if(!originals.ContainsKey(at))originals[at]=cell.Cached;cell.Cached=value;if(Same(value,originals[at])){edits.Remove(at);originals.Remove(at);}else edits[at]=value;}
 readonly Dictionary<string,KeyValuePair<string,WbNode>> formulaOriginals=new Dictionary<string,KeyValuePair<string,WbNode>>(StringComparer.OrdinalIgnoreCase);
 internal static bool BoqLinked(string at){return at.StartsWith("BACKUP!"+WbBook.ColumnName(PowBackupLink.QuantityColumn),StringComparison.OrdinalIgnoreCase);}
 /* back to the template: the typed value is removed, a formula the link replaced comes back */
 void Restore(string at){KeyValuePair<string,WbNode> f;if(formulaOriginals.TryGetValue(at,out f)){int bang=at.LastIndexOf('!');var s=book.Sheet(at.Substring(0,bang));int r,c;if(s!=null&&WbBook.ParseA1(at.Substring(bang+1),out r,out c)){var cell=s.GetOrAdd(r,c);cell.Formula=f.Key;cell.Ast=f.Value;cell.Cached=originals[at];cell.Value=null;cell.State=0;}formulaOriginals.Remove(at);edits.Remove(at);originals.Remove(at);return;}object o;if(originals.TryGetValue(at,out o))SetValue(at,o);}
 static string RatesNote(PowRateLinks.Report r){if(r==null)return "";var parts=new List<string>();if(r.Labor>0)parts.Add(r.Labor+" labor rate(s) linked to the labor rate computation");if(r.Rates+r.Amounts>0)parts.Add((r.Rates+r.Amounts)+" typed DUPA price(s) linked to Labor / PERR / CMPD");if(r.NotFound.Count>0)parts.Add(r.NotFound.Count+" DUPA price(s) not found in Labor / PERR / CMPD");return parts.Count==0?"":"; "+string.Join(", ",parts);}
 static bool Same(object a,object b){if(a==null||(a is string&&(string)a==""))return b==null||(b is string&&(string)b=="");return a.Equals(b);}
 int Apply(Dictionary<string,object> values){int n=0;foreach(var kv in values){int before=edits.Count;SetValue(kv.Key,kv.Value);n++;}return n;}
 string Prompt(string title,string value){using(var f=new Form{Text=title,Width=460,Height=150,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,Font=Font}){
   var box=new TextBox{Text=value,Left=12,Top=14,Width=420};var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Left=262,Top=50,Width=80};var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,Left=352,Top=50,Width=80};
   f.Controls.AddRange(new Control[]{box,ok,cancel});f.AcceptButton=ok;f.CancelButton=cancel;return f.ShowDialog(this)==DialogResult.OK?box.Text:null;}}
 void Recalculate(string changed){if(calc==null)return;Cursor=Cursors.WaitCursor;try{WbCalc.RunWithLargeStack(()=>{calc.Reset();calc.CalculateAll();});}finally{Cursor=Cursors.Default;}view.Invalidate();if(currentStep==0)RefreshFields();else if(currentStep==1)RefreshRates();else if(currentStep==2)FillItems();else if(currentStep==3)RefreshSummary();UpdateHeader();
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
  if(boq==null){if(interactive)AppMessage.Show(this,"Open the Bill of Quantities workspace (and its .boq.xml) first; its quantities then go to the POW.",Text);return;}
  List<BoqPowItem> items;try{items=boq.PowBackupItems();}catch(Exception ex){if(interactive)AppMessage.Show(this,"The Bill of Quantities could not give its quantities: "+ex.Message,Text);return;}
  string sig=PowBackupLink.Signature(items);if(!interactive&&sig==boqSignature)return;boqSignature=sig;
  var plan=PowBackupLink.Plan(book,calc,items);int changed=0;foreach(var kv in plan.Values){var cur=CurrentValue(kv.Key);if(Same(cur,kv.Value))continue;SetValue(kv.Key,kv.Value);changed++;}
  if(changed>0){dirty=true;UpdateTitle();Recalculate(null);}
  status.Text="Quantities from the Bill of Quantities: "+plan.Matched+" pay item(s) placed"+(changed>0?", "+changed+" quantity(ies) updated":", no change")+(plan.Unmatched.Count>0?"; not in the POW pay items: "+string.Join(", ",plan.Unmatched.Take(6).Select(u=>u.Code))+(plan.Unmatched.Count>6?" …":""):"")+".";}
 object CurrentValue(string at){int bang=at.LastIndexOf('!');var s=book.Sheet(at.Substring(0,bang));int r,c;if(s==null||!WbBook.ParseA1(at.Substring(bang+1),out r,out c))return null;var cell=s.Get(r,c);return cell==null?null:cell.Cached;}
 static void Remember(string path){ProjectFiles.Remember("pow",path);try{File.WriteAllText(LastProjectPath,path);}catch(IOException){}catch(UnauthorizedAccessException){}}
 /* printing */
 /* Print ▾ (owner, 8 December 2026: "print lang is lahat or ito lang"): the sheet that is open, every sheet shown (no DUPA), the DUPAs with a quantity, the PERR */
 IEnumerable<KeyValuePair<string,Action>> PowPrintItems(){var list=new List<KeyValuePair<string,Action>>();if(book==null){list.Add(ScopeBar.P("No POW workbook open",null));return list;}
  var open=view.Sheet??book.Sheet("FRONT PAGE");list.Add(ScopeBar.P("This sheet"+(open==null?"":" ("+open.Name+")")+"…\tCtrl+P",()=>PrintSheets(false)));list.Add(ScopeBar.P("This sheet - preview",()=>PrintSheets(true)));
  list.Add(ScopeBar.P("All sheets (without the DUPAs) - preview…",()=>Print(book.Sheets.Where(x=>!x.Hidden&&!IsDupa(x)).ToList(),true)));
  list.Add(ScopeBar.Line);list.Add(ScopeBar.P("DUPA of the items with a quantity…",PrintDupas));list.Add(ScopeBar.P("PERR equipment rate computation…",PrintPerrSafe));return list;}
 void PrintSheets(bool preview){var sheet=view.Sheet??(book==null?null:book.Sheet("FRONT PAGE"));if(sheet==null)return;Print(new List<WbSheet>{sheet},preview);}
 void PrintDupas(){if(book==null)return;var detailed=book.Sheet("DETAILED");var codes=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  if(detailed!=null)for(int r=1;r<=detailed.MaxRow;r++){if(RowHidden(detailed,r))continue;var q=Val(detailed,r,51);var code=Val(detailed,r,2);if(q is double&&(double)q!=0&&code is string)codes.Add(((string)code).Trim());}
  var list=book.Sheets.Where(IsDupa).Where(s=>codes.Contains(Convert.ToString(Val(s,15,5)).Trim())).ToList();if(list.Count==0){AppMessage.Show(this,"No pay item has a quantity in DETAILED yet.",Text);return;}
  if(AppMessage.Show(this,"Print the DUPA of "+list.Count+" pay item(s) with a quantity?",Text,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;Print(list,true);}
 void Print(List<WbSheet> sheets,bool preview){printingNow=true;try{PrintCore(sheets,preview);}finally{printingNow=false;view.Invalidate();}}
 void PrintCore(List<WbSheet> sheets,bool preview){var job=new WbPrintJob(render,sheets);using(var doc=job.Document()){doc.DocumentName="POW - "+string.Join(", ",sheets.Take(3).Select(s=>s.Name));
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
/* Pages exactly as Excel prints the workbook (owner, 3 December 2026: "nasusunod yung printed file ng excel ganon mismong ang itsura kapag
   nagpriprint"): each sheet's own page setup - paper and orientation, margins, print area, Adjust to % or Fit to pages wide / tall (whole
   percent, 10-400 %), print titles (rows / columns repeated on every page), manual row and column breaks, pages across when the sheet is
   wider than the paper (down, then over, or over, then down), centred horizontally / vertically, and the header / footer at the header /
   footer margins with Excel's fonts, &P / &N / &A / &D / &T codes and pictures at their own size, scaled with the sheet unless the
   workbook says not to. */
sealed class WbPrintJob {
 readonly WbRender render;readonly List<WbSheet> sheets;internal sealed class Page{public WbSheet Sheet;public int R1,R2,C1,C2;public float Scale;public bool RowTitles,ColTitles;public int Number,Of;}readonly List<Page> pages=new List<Page>();int next;
 public WbPrintJob(WbRender r,List<WbSheet> s){render=r;sheets=s;}
 internal List<Page> Pages{get{Paginate();return pages;}}
 /* paper in points (portrait): A4, A3, Letter, Legal, Folio, A5, B4, B5 */
 internal static SizeF Paper(WbSheetLayout l){SizeF p;switch(l.Paper){case 1:p=new SizeF(612,792);break;case 5:p=new SizeF(612,1008);break;case 8:p=new SizeF(842,1191);break;case 14:p=new SizeF(612,936);break;case 11:p=new SizeF(420,595);break;case 12:p=new SizeF(729,1032);break;case 13:p=new SizeF(516,729);break;default:p=new SizeF(595,842);break;}return l.Landscape?new SizeF(p.Height,p.Width):p;}
 static PaperSize PrinterPaper(WbSheetLayout l){var p=Paper(l);float w=Math.Min(p.Width,p.Height),h=Math.Max(p.Width,p.Height);string n=l.Paper==1?"Letter":l.Paper==5?"Legal":l.Paper==8?"A3":l.Paper==14?"Folio":l.Paper==11?"A5":l.Paper==12?"B4":l.Paper==13?"B5":"A4";var ps=new PaperSize(n,(int)Math.Round(w/0.72),(int)Math.Round(h/0.72));PaperKind k;if(Enum.TryParse(n,out k))try{ps.RawKind=(int)k;}catch(ArgumentException){}return ps;}
 public PrintDocument Document(){var doc=new PrintDocument();var first=sheets.Count>0?render.Book.Layout(sheets[0]):new WbSheetLayout();doc.DefaultPageSettings.PaperSize=PrinterPaper(first);doc.DefaultPageSettings.Landscape=first.Landscape;doc.DefaultPageSettings.Margins=new Margins(0,0,0,0);doc.OriginAtMargins=false;
  doc.BeginPrint+=(s,e)=>{Paginate();next=0;};doc.QueryPageSettings+=(s,e)=>{if(next<pages.Count){var l=render.Book.Layout(pages[next].Sheet);e.PageSettings.Landscape=l.Landscape;e.PageSettings.PaperSize=PrinterPaper(l);}};
  doc.PrintPage+=(s,e)=>{if(next>=pages.Count){e.HasMorePages=false;return;}var g=e.Graphics;var state=g.Save();/* the printer's unprintable edge: Excel's margins are measured from the paper edge */var hard=doc.PrintController.IsPreview?PointF.Empty:new PointF(e.PageSettings.HardMarginX*0.72f,e.PageSettings.HardMarginY*0.72f);DrawPage(g,pages[next],hard);g.Restore(state);next++;e.HasMorePages=next<pages.Count;};return doc;}
 /* page images (used by the self-test and for saving pictures of the printout) */
 public List<Bitmap> Images(float dpi,int max){Paginate();var list=new List<Bitmap>();foreach(var p in pages.Take(max)){var size=Paper(render.Book.Layout(p.Sheet));var bmp=new Bitmap((int)Math.Round(size.Width*dpi/72),(int)Math.Round(size.Height*dpi/72));bmp.SetResolution(dpi,dpi);using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);DrawPage(g,p);}list.Add(bmp);}return list;}
 public int PageCount{get{Paginate();return pages.Count;}}
 double ColsW(WbSheetLayout l,int c1,int c2){double w=0;for(int c=c1;c<=c2;c++)w+=render.ColWidthPt(l,c);return w;}
 double RowsH(WbSheet s,WbSheetLayout l,int r1,int r2){double h=0;for(int r=r1;r<=r2;r++)h+=render.RowHeightPt(s,l,r);return h;}
 /* Excel's scale: Adjust to (10-400 %) or the largest whole percent that fits the pages wide / tall */
 internal float ScaleOf(WbSheet s,WbSheetLayout l){var paper=Paper(l);float aw=paper.Width-(float)((l.MarginL+l.MarginR)*72),ah=paper.Height-(float)((l.MarginT+l.MarginB)*72);
  if(!l.FitToPage)return Math.Max(10,Math.Min(400,l.Scale))/100f;double pct=100;
  if(l.FitWidth>0){double w=ColsW(l,l.PrintC1,l.PrintC2);if(w>0)pct=Math.Min(pct,100*aw*l.FitWidth/w);}
  if(l.FitHeight>0){double h=RowsH(s,l,l.PrintR1,l.PrintR2);if(h>0){double hT=l.TitleR2>0&&l.PrintR1>l.TitleR2?RowsH(s,l,l.TitleR1,l.TitleR2):0;pct=Math.Min(pct,100*ah*l.FitHeight/(h+hT*Math.Max(0,l.FitHeight-1)+hT));}}
  return (float)Math.Max(10,Math.Floor(pct+1e-6))/100f;}
 bool HasTitleRows(WbSheetLayout l){return l.TitleR2>0&&l.TitleR2>=l.TitleR1;}bool HasTitleCols(WbSheetLayout l){return l.TitleC2>0&&l.TitleC2>=l.TitleC1;}
 void Paginate(){pages.Clear();foreach(var s in sheets){var l=render.Book.Layout(s);var paper=Paper(l);float scale=ScaleOf(s,l);
   double aw=(paper.Width-(l.MarginL+l.MarginR)*72)/scale,ah=(paper.Height-(l.MarginT+l.MarginB)*72)/scale;
   /* row bands: a page not holding the title rows prints them above its own rows */
   double tH=HasTitleRows(l)?RowsH(s,l,l.TitleR1,l.TitleR2):0,tW=HasTitleCols(l)?ColsW(l,l.TitleC1,l.TitleC2):0;var rowBreaks=new HashSet<int>(l.RowBreaks);var colBreaks=new HashSet<int>(l.ColBreaks);
   var bands=new List<int[]>();int start=l.PrintR1;double used=0;Func<int,double> roomR=r0=>ah-(HasTitleRows(l)&&r0>l.TitleR2?tH:0);
   for(int r=l.PrintR1;r<=l.PrintR2;r++){double h=render.RowHeightPt(s,l,r);if(used+h>roomR(start)+1e-6&&r>start){bands.Add(new[]{start,r-1});start=r;used=0;}used+=h;if(rowBreaks.Contains(r)&&r<l.PrintR2){bands.Add(new[]{start,r});start=r+1;used=0;}}
   if(start<=l.PrintR2)bands.Add(new[]{start,l.PrintR2});
   var strips=new List<int[]>();start=l.PrintC1;used=0;Func<int,double> roomC=c0=>aw-(HasTitleCols(l)&&c0>l.TitleC2?tW:0);
   for(int c=l.PrintC1;c<=l.PrintC2;c++){double w=render.ColWidthPt(l,c);if(used+w>roomC(start)+1e-6&&c>start&&used>0){strips.Add(new[]{start,c-1});start=c;used=0;}used+=w;if(colBreaks.Contains(c)&&c<l.PrintC2){strips.Add(new[]{start,c});start=c+1;used=0;}}
   if(start<=l.PrintC2)strips.Add(new[]{start,l.PrintC2});
   /* bands of hidden rows only (rows marked X) and strips of hidden columns only are not printed */
   bands=bands.Where(b=>RowsH(s,l,b[0],b[1])>0).ToList();strips=strips.Where(c=>ColsW(l,c[0],c[1])>0).ToList();
   var mine=new List<Page>();Func<int[],int[],Page> make=(b,c)=>new Page{Sheet=s,R1=b[0],R2=b[1],C1=c[0],C2=c[1],Scale=scale,RowTitles=HasTitleRows(l)&&b[0]>l.TitleR2,ColTitles=HasTitleCols(l)&&c[0]>l.TitleC2};
   if(l.OverThenDown){foreach(var b in bands)foreach(var c in strips)mine.Add(make(b,c));}else{foreach(var c in strips)foreach(var b in bands)mine.Add(make(b,c));}
   for(int i=0;i<mine.Count;i++){mine[i].Number=i+1;mine[i].Of=mine.Count;}pages.AddRange(mine);}
  /* &P / &N count every page of the job, as Excel does when several sheets print together */
  for(int i=0;i<pages.Count;i++){pages[i].Number=i+1;pages[i].Of=pages.Count;}}
 void Block(Graphics g,WbSheet s,int r1,int c1,int r2,int c2,float x,float y,float w,float h){if(w<=0||h<=0)return;var state=g.Save();g.IntersectClip(new RectangleF(x,y,w,h));render.Draw(g,s,r1,c1,r2,c2,x,y);g.Restore(state);}
 internal void DrawPage(Graphics g,Page p,PointF hard=default(PointF)){var l=render.Book.Layout(p.Sheet);var s=p.Sheet;WbRender.PointSpace(g,1);/* the printer's unprintable edge: Excel's margins are measured from the paper edge */g.TranslateTransform(-hard.X,-hard.Y);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;var paper=Paper(l);
  float tW=p.ColTitles?(float)ColsW(l,l.TitleC1,l.TitleC2):0,tH=p.RowTitles?(float)RowsH(s,l,l.TitleR1,l.TitleR2):0,bW=(float)ColsW(l,p.C1,p.C2),bH=(float)RowsH(s,l,p.R1,p.R2);
  float left=(float)(l.MarginL*72),top=(float)(l.MarginT*72),aw=paper.Width-(float)((l.MarginL+l.MarginR)*72),ah=paper.Height-(float)((l.MarginT+l.MarginB)*72);
  if(l.CenterH)left+=Math.Max(0,(aw-(tW+bW)*p.Scale)/2);if(l.CenterV)top+=Math.Max(0,(ah-(tH+bH)*p.Scale)/2);
  var state=g.Save();g.TranslateTransform(left,top);g.ScaleTransform(p.Scale,p.Scale);
  if(p.RowTitles){if(p.ColTitles)Block(g,s,l.TitleR1,l.TitleC1,l.TitleR2,l.TitleC2,0,0,tW,tH);Block(g,s,l.TitleR1,p.C1,l.TitleR2,p.C2,tW,0,bW,tH);}
  if(p.ColTitles)Block(g,s,p.R1,l.TitleC1,p.R2,l.TitleC2,0,tH,tW,bH);Block(g,s,p.R1,p.C1,p.R2,p.C2,tW,tH,bW,bH);g.Restore(state);
  float hf=l.HfScale?p.Scale:1;float hl=l.HfAlign?(float)(l.MarginL*72):(float)(0.7*72),hr=paper.Width-(l.HfAlign?(float)(l.MarginR*72):(float)(0.7*72));
  HeaderFooter(g,l,l.Header,p,hl,hr,(float)(l.MarginHeader*72),true,hf);HeaderFooter(g,l,l.Footer,p,hl,hr,paper.Height-(float)(l.MarginFooter*72),false,hf);}
 /* one run of header / footer text with its own font */
 internal sealed class Run{public string Text="";public string Font="Calibri";public float Size=11;public FontStyle Style;public Color Color=Color.Black;}
 internal static Dictionary<char,List<Run>> Sections(string code,Page p,string sheetName){var parts=new Dictionary<char,List<Run>>{{'L',new List<Run>()},{'C',new List<Run>()},{'R',new List<Run>()}};char cur='C';
  var run=new Run();Action push=()=>{if(run.Text!="")parts[cur].Add(run);var n=new Run{Font=run.Font,Size=run.Size,Style=run.Style,Color=run.Color};run=n;};
  for(int i=0;i<code.Length;i++){char ch=code[i];if(ch!='&'||i+1>=code.Length){run.Text+=ch;continue;}char k=code[i+1];
   if("LCR".IndexOf(k)>=0){push();cur=k;run=new Run();i++;continue;}
   if(k=='"'){int e=code.IndexOf('"',i+2);if(e<0){i=code.Length;continue;}push();var spec=code.Substring(i+2,e-i-2).Split(',');if(spec[0]!="-")run.Font=spec[0];string st=spec.Length>1?spec[1].ToLowerInvariant():"";run.Style=(st.Contains("bold")?FontStyle.Bold:0)|(st.Contains("italic")?FontStyle.Italic:0);i=e;continue;}
   if(char.IsDigit(k)){int e=i+1;while(e<code.Length&&char.IsDigit(code[e]))e++;push();run.Size=float.Parse(code.Substring(i+1,e-i-1),CultureInfo.InvariantCulture);i=e-1;continue;}
   if(k=='K'){push();if(i+8<=code.Length){int v;if(int.TryParse(code.Substring(i+2,6),NumberStyles.HexNumber,null,out v))run.Color=Color.FromArgb(255,Color.FromArgb(v));i+=7;}else i++;continue;}
   if(k=='B'){push();run.Style^=FontStyle.Bold;i++;continue;}if(k=='I'){push();run.Style^=FontStyle.Italic;i++;continue;}if(k=='U'||k=='E'){push();run.Style^=FontStyle.Underline;i++;continue;}if(k=='S'){push();run.Style^=FontStyle.Strikeout;i++;continue;}
   string text=k=='P'?p.Number.ToString(CultureInfo.InvariantCulture):k=='N'?p.Of.ToString(CultureInfo.InvariantCulture):k=='A'?sheetName:k=='D'?DateTime.Today.ToString("M/d/yyyy",CultureInfo.InvariantCulture):k=='T'?DateTime.Now.ToString("h:mm tt",CultureInfo.InvariantCulture):k=='F'?"POW":k=='G'?"\u0001":k=='&'?"&":"";
   if(k=='P'||k=='N'){int e=i+2;if(e<code.Length&&(code[e]=='+'||code[e]=='-')){int f=e+1;while(f<code.Length&&char.IsDigit(code[f]))f++;int d;if(f>e+1&&int.TryParse(code.Substring(e+1,f-e-1),out d)){int n=(k=='P'?p.Number:p.Of)+(code[e]=='+'?d:-d);text=n.ToString(CultureInfo.InvariantCulture);i=f-2;}}}
   run.Text+=text;i++;}
  push();return parts;}
 void HeaderFooter(Graphics g,WbSheetLayout l,string code,Page p,float left,float right,float y,bool header,float scale){if(string.IsNullOrEmpty(code))return;var parts=Sections(code,p,p.Sheet.Name);
  foreach(var kv in parts){if(kv.Value.Count==0)continue;char side=kv.Key;WbHfPicture pic;l.HfPictures.TryGetValue(side+(header?"H":"F"),out pic);
   /* lines of runs: a picture (&G) is one block of its own size; text lines follow Excel's line height */
   var lines=new List<List<Run>>{new List<Run>()};foreach(var r in kv.Value){var bits=r.Text.Replace("\r","").Split('\n');for(int i=0;i<bits.Length;i++){if(i>0)lines.Add(new List<Run>());if(bits[i]!="")lines[lines.Count-1].Add(new Run{Text=bits[i],Font=r.Font,Size=r.Size,Style=r.Style,Color=r.Color});}}
   var sizes=new List<SizeF>();var lastSize=kv.Value.Count>0?kv.Value[kv.Value.Count-1].Size:11f;
   foreach(var line in lines){float w=0,h=0;foreach(var r in line){if(r.Text=="\u0001"){w+=SignWidth(pic,left,right,scale);h=Math.Max(h,SignHeight(pic,scale));continue;}using(var f=HfFont(r,scale)){var sz=g.MeasureString(r.Text.Replace("\u0001",""),f,PointF.Empty,StringFormat.GenericTypographic);w+=sz.Width;h=Math.Max(h,f.GetHeight(g));}}
    if(h==0){using(var f=HfFont(new Run{Size=line.Count>0?line[0].Size:lastSize},scale))h=f.GetHeight(g);}sizes.Add(new SizeF(w,h));}
   float total=sizes.Sum(z=>z.Height);float cy=header?y:y-total;
   for(int i=0;i<lines.Count;i++){var sz=sizes[i];float x=side=='L'?left:side=='C'?(left+right)/2-sz.Width/2:right-sz.Width;
    foreach(var r in lines[i]){if(r.Text=="\u0001"){float pw=SignWidth(pic,left,right,scale),ph=SignHeight(pic,scale);Signatories(g,x,cy+sz.Height-ph,pw,ph,SignCount(pic,pw,scale));x+=pw;continue;}
     using(var f=HfFont(r,scale))using(var b=new SolidBrush(r.Color)){string t=r.Text.Replace("\u0001","");var w=g.MeasureString(t,f,PointF.Empty,StringFormat.GenericTypographic).Width;g.DrawString(t,f,b,x,cy+sz.Height-f.GetHeight(g),StringFormat.GenericTypographic);x+=w;}}
    cy+=sz.Height;}}}
 /* signatories (owner, 3 December 2026: "kahit hindi picture basta kapag nagprint preview may signatory sa baba ng required pages"): the
    workbook's footer pictures (&G) are pictures of the FRONT PAGE signatory block (SUM four, ABC two, DUPA one); the app writes that block
    as text from FRONT PAGE rows 58-65 in the picture's place and size, so the names follow what is typed there, also where the template has
    no picture (OSH). */
 const float SignColumn=191f;
 static float SignWidth(WbHfPicture pic,float left,float right,float scale){return pic!=null&&pic.WidthPt>0?(float)pic.WidthPt*scale:Math.Min(4*SignColumn,right-left);}
 static float SignHeight(WbHfPicture pic,float scale){return pic!=null&&pic.HeightPt>0?(float)pic.HeightPt*scale:71.25f;}
 static int SignCount(WbHfPicture pic,float w,float scale){float col=SignColumn*(pic!=null&&pic.WidthPt>0?scale:1);return Math.Max(1,Math.Min(4,(int)Math.Round(w/col)));}
 static readonly int[] SignCols={2,26,50,74};
 string Front(int r,int c0){var s=render.Book.Sheet("FRONT PAGE");if(s==null)return "";for(int c=c0;c<c0+24;c++){var t=WbCalc.Text(render.Value(s,r,c)).Trim();if(t!="")return t;}return "";}
 internal List<string[]> SignatoryData(){var list=new List<string[]>();foreach(int c in SignCols)list.Add(new[]{Front(59,c),Front(63,c),Front(64,c),Front(65,c)});return list;}
 /* owner (3 December 2026, "huwag istretch yung signatory block, maintain size scale and ratio"): the FRONT PAGE block (rows 58-65, 24 columns
    per signatory) is drawn as the sheet itself, scaled by one factor to fit the picture's place - never stretched; the text fallback only
    when the block has no size */
 internal SizeF SignBlockSize(int n){var s=render.Book.Sheet("FRONT PAGE");if(s==null)return SizeF.Empty;var l=render.Book.Layout(s);double w=0,h=0;for(int c=2;c<2+24*n;c++)w+=render.ColWidthPt(l,c);for(int r=58;r<=65;r++)h+=render.RowHeightPt(s,l,r);return new SizeF((float)w,(float)h);}
 void Signatories(Graphics g,float x,float y,float w,float h,int n){var nat=SignBlockSize(n);var fp=render.Book.Sheet("FRONT PAGE");
  if(fp!=null&&nat.Width>0&&nat.Height>0){float k=Math.Min(w/nat.Width,h/nat.Height);var state=g.Save();g.TranslateTransform(x,y+h-nat.Height*k);g.ScaleTransform(k,k);g.IntersectClip(new RectangleF(0,0,nat.Width,nat.Height));render.Draw(g,fp,58,2,65,1+24*n,0,0);g.Restore(state);return;}
  var data=SignatoryData();float cw=w/n,line=h/9.5f;float size=Math.Max(4f,line*0.92f);
  using(var f=new Font("Arial",size,FontStyle.Regular,GraphicsUnit.World))using(var b=new Font("Arial",size,FontStyle.Bold,GraphicsUnit.World))using(var pen=new Pen(Color.Black,0.4f)){
   var left=new StringFormat{Alignment=StringAlignment.Near,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};var mid=new StringFormat{Alignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
   var head1=Front(58,2);var head2=Front(58,50);if(head1!="")g.DrawString(head1,f,Brushes.Black,new RectangleF(x,y,cw*Math.Min(2,n),line*1.2f),left);if(n>=3&&head2!="")g.DrawString(head2,f,Brushes.Black,new RectangleF(x+2*cw,y,cw*2,line*1.2f),left);
   for(int i=0;i<n&&i<data.Count;i++){var d=data[i];float cx=x+i*cw;g.DrawString(d[0],f,Brushes.Black,new RectangleF(cx,y+line*1.1f,cw,line*1.2f),left);
    float ny=y+line*5.2f;var box=new RectangleF(cx+cw*0.05f,ny,cw*0.9f,line*1.2f);g.DrawString(d[1],b,Brushes.Black,box,mid);g.DrawLine(pen,cx+cw*0.08f,ny+line*1.15f,cx+cw*0.92f,ny+line*1.15f);
    g.DrawString(d[2],f,Brushes.Black,new RectangleF(box.X,ny+line*1.3f,box.Width,line*1.2f),mid);g.DrawString(d[3],f,Brushes.Black,new RectangleF(box.X,ny+line*2.4f,box.Width,line*1.2f),mid);}}}
 static Font HfFont(Run r,float scale){float size=Math.Max(1f,r.Size*scale);try{return new Font(r.Font,size,r.Style,GraphicsUnit.World);}catch(ArgumentException){return new Font("Arial",size,r.Style,GraphicsUnit.World);}}
}
}
