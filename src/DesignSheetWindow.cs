using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.IO;using System.Linq;using System.Windows.Forms;using System.Xml;using System.Threading.Tasks;
namespace BeamScheduleFormatter {
abstract class DesignSheetForm:Form,IProjectWorkspace {
 protected readonly TabControl Pages=new NavigationTabs{Dock=DockStyle.Fill};protected readonly Dictionary<string,Control> Inputs=new Dictionary<string,Control>();protected bool Restoring;readonly string kind;internal string Kind{get{return kind;}}readonly CalculationReportView report=new CalculationReportView{Dock=DockStyle.Fill};readonly Label status=new Label{Dock=DockStyle.Bottom,Height=40,Padding=new Padding(10)};
 protected DesignSheetForm(string title,string type){if(!ViewOnly.Opening&&!AccessCodes.CanUseApp(ProgramAccess.ForSheet(type)))throw new Exception("Design Sheets access required.");kind=type;RegisterDesignLoads();ProjectSave.Track(this);Shown+=(s0,e0)=>{if(savedContent==null)MarkSaved();};AppBrand.Apply(this);Text=title;ClientSize=new Size(1180,780);MinimumSize=new Size(820,600);Font=ReportPaperScope.MakeFont(9.25f);StartPosition=FormStartPosition.CenterParent;var tools=Commands=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,MinimumSize=new Size(0,52),Padding=new Padding(8),WrapContents=true};Action<string,Action> button=(text,action)=>{var b=new Button{Text=text,AutoSize=true,Height=38};b.Click+=async(s,e)=>{try{if(text=="Calculate"||text=="Export report file"||text=="Print preview"||text=="Export PDF")await PrepareDocumentAsync();action();}catch(Exception ex){status.Text=ex.Message;status.ForeColor=Color.Firebrick;}};tools.Controls.Add(b);};/* one compact row (owner, 20 November 2026: "ang kalat"): Calculate, Print preview, Save, Open and the exports under Export */button("Calculate",Calculate);
  {/* Save and Print say what they cover (owner, 8 December 2026: "save buong workspace yung sheet lang yung print lang is lahat or ito lang"): the
      whole project, this sheet only, all the sheets, or some pages (the Pages range of the Print dialog) */
   bool loads=DesignLoadsFile.Kinds.Contains(kind);var exports=new ContextMenuStrip();Action<string,Action> item=(text,action)=>exports.Items.Add(text,null,async(s0,e0)=>{try{await PrepareDocumentAsync();action();}catch(Exception ex){status.Text=ex.Message;status.ForeColor=Color.Firebrick;}});
   item("Export PDF…",()=>{using(var document=BuildDocument())using(var dialog=new SaveFileDialog{Filter="PDF|*.pdf",FileName=kind+".pdf"})if(dialog.ShowDialog(this)==DialogResult.OK)document.WritePdf(dialog.FileName);});item("Export report file…",()=>ProfessionalReportExport.Show(this,BuildEngineeringReport()));item("Export report to Excel…",ExportExcel);
   tools.Controls.Add(ScopeBar.Save(this,Text,()=>SaveProjectAll(),loads?"Save Design Loads only (separate file)…":"Save this sheet only (separate file)…",()=>Save(true),loads?"Open a separate Design Loads file…":"Open a separate sheet file…",()=>Open()));
   Func<Func<Task<CalculationDocument>>,Action> show=make=>async()=>{try{var document=await make();if(document==null)return;using(document)CalculationReportView.ShowReport(this,document);}catch(Exception ex){status.Text=ex.Message;status.ForeColor=Color.Firebrick;}};
   tools.Controls.Add(ScopeBar.Print(this,Text,()=>{var list=new List<KeyValuePair<string,Action>>{ScopeBar.P("This sheet…",show(async()=>{await PrepareDocumentAsync();return BuildDocument();}))};
     if(loads)list.Add(ScopeBar.P("All Design Loads - one report…",show(()=>GroupReport(true))));list.Add(ScopeBar.P("All open design sheets - one report…",show(()=>GroupReport(false))));return list;}));
   var ex0=new Button{Text="Export  ▾",AutoSize=true,Height=38};ex0.Click+=(s0,e0)=>exports.Show(ex0,new Point(0,ex0.Height));tools.Controls.Add(ex0);}Controls.Add(Pages);Controls.Add(tools);Controls.Add(status);var output=new TabPage("Calculation report");output.Controls.Add(report);Pages.TabPages.Add(output);TopTabLayout.AttachCommands(Pages,tools,this);/* live reports start once every input exists */Shown+=(s0,e0)=>{HookLive();HookSite();HookShared();var open=Pages.SelectedTab;if(open!=null)LiveRefresh(open);};/* the report fills itself when its tab is opened */Pages.SelectedIndexChanged+=(s0,e0)=>{if(Pages.SelectedIndex==Pages.TabCount-1&&!Restoring&&liveHooked)try{report.SetDocument(BuildDocument());}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=ex.Message;}};
 #if !ADMIN_APP
 var renewal=new AccessRenewal(this);FormClosed+=(s,e)=>renewal.Dispose();
 #endif
 }
 /* Every design sheet page has the same two panes (owner, 20 November 2026: "lahat ganyan", "ayusin mo yung workspace ang gulo"):
    on the left a compact input form - one row per input, the label beside its box; on the right the section previews, tables
    and other wide blocks of that page, or, when the page has none, the calculation report kept up to date as the inputs change. */
 const int FormPane=540;
 protected FlowLayoutPanel Section(string title,string note){var page=new TabPage(title){BackColor=PaneBack};
  var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,BackColor=PaneBack,Padding=new Padding(12,12,12,8)};root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,FormPane));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(UiScale.Default),Margin=new Padding(0,0,UiScale.Default,0),WrapContents=true,BackColor=PaneBack};
  var wide=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(0),Margin=Padding.Empty,BackColor=PaneBack};
  var right=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=PaneBack};right.Controls.Add(wide);root.Controls.Add(flow,0,0);root.Controls.Add(right,1,0);flow.Tag=wide;page.Controls.Add(root);
  /* the explanation is shown by the window's info icon while this tab is open (owner, 20 November 2026) */InfoButton.Register(page,title,note);
  flow.Resize+=(sender,args)=>Arrange(flow);wide.Resize+=(sender,args)=>Arrange(flow);var added=new List<Control>();addedOrder.Add(flow,added);flow.ControlAdded+=(sender,args)=>{if(!added.Contains(args.Control))added.Add(args.Control);if(flow.IsHandleCreated)flow.BeginInvoke(new Action(()=>Arrange(flow)));};page.VisibleChanged+=(sender,args)=>{if(page.Visible){Arrange(flow);if(IsHandleCreated&&Visible)HookLive();LiveRefresh(page);}};
  var output=Pages.TabPages[Pages.TabPages.Count-1];Pages.TabPages.Remove(output);Pages.TabPages.Add(page);Pages.TabPages.Add(output);Pages.SelectedIndex=0;return flow;}
 /* a page that lays itself out takes its input flow back from the standard two panes */
 protected TabPage Detach(FlowLayoutPanel flow){var root=flow.Parent;var page=(TabPage)root.Parent;root.Controls.Remove(flow);page.Controls.Remove(root);root.Dispose();flow.Tag=null;flow.Visible=true;flow.Margin=Padding.Empty;return page;}
 internal static Color PaneBack{get{return DesktopAppearance.Palette.Background;}}
 /* live calculation report for pages without wide blocks */
 readonly Dictionary<TabPage,CalculationReportView> liveViews=new Dictionary<TabPage,CalculationReportView>();readonly Timer liveTimer=new Timer{Interval=700};bool liveHooked;
 void LiveRefresh(TabPage page){if(Restoring||!liveHooked||!IsHandleCreated||!liveViews.ContainsKey(page)||!page.Visible)return;try{liveViews[page].SetDocument(BuildDocument());status.ForeColor=PowTheme.Teal;status.Text="Report updated from the inputs.";}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=ex.Message;}}
 void HookLive(){if(liveHooked)return;liveHooked=true;liveTimer.Tick+=(s,e)=>{liveTimer.Stop();if(IsDisposed||Disposing||Pages.IsDisposed||Pages.TabCount==0)return;var page=Pages.SelectedTab;if(page!=null)LiveRefresh(page);};FormClosed+=(s,e)=>liveTimer.Dispose();Disposed+=(s,e)=>liveTimer.Dispose();
  EventHandler changed=(s,e)=>{if(Restoring)return;liveTimer.Stop();liveTimer.Start();};foreach(var c in Inputs.Values){c.TextChanged+=changed;var cb=c as CheckBox;if(cb!=null)cb.CheckedChanged+=changed;var co=c as ComboBox;if(co!=null)co.SelectedIndexChanged+=changed;}}
 /* the input pane narrows on a small window (360 to 540 px) so the drawings and models beside it keep room */
 static float Pane(Control root){int w=root.ClientSize.Width;return w<=0?FormPane:Math.Max(360,Math.Min(FormPane,(int)(w*.4)));}
 /* the order the controls were added in: a heading, its fields and their notes stay together (owner, 26 November 2026: "bat yung guide ng no. 3
    nasa baba ng 4" - on Windows a note showed under the next heading) */
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FlowLayoutPanel,List<Control>> addedOrder=new System.Runtime.CompilerServices.ConditionalWeakTable<FlowLayoutPanel,List<Control>>();
 static void KeepOrder(FlowLayoutPanel flow){List<Control> order;if(!addedOrder.TryGetValue(flow,out order))return;int k=0;foreach(var c in order){if(c.IsDisposed||c.Parent!=flow)continue;if(flow.Controls.GetChildIndex(c)!=k)flow.Controls.SetChildIndex(c,k);k++;}}
 internal static void Arrange(FlowLayoutPanel flow){if(flow.IsDisposed||flow.FlowDirection!=FlowDirection.LeftToRight)return;KeepOrder(flow);var wide=flow.Tag as FlowLayoutPanel;
  /* wide blocks (previews, tables, action rows) go to the right pane in their order; headings stay with the inputs */
  if(wide!=null){var items=flow.Controls.Cast<Control>().ToList();Func<Control,bool> isWide=c=>Convert.ToString(c.Tag)=="FullWidth"&&!(c is Label);
   for(int k=0;k<items.Count;k++){var item=items[k];bool move=isWide(item)||(item is Label&&Convert.ToString(item.Tag)=="FullWidth"&&item.Name!="SectionNote"&&k+1<items.Count&&isWide(items[k+1]));/* a heading travels with the table under it */if(move){flow.Controls.Remove(item);wide.Controls.Add(item);}}}
  /* a page with nothing for the right pane uses the whole width for its inputs, in compact columns; the report has its own tab (owner,
     21 November 2026: "bat may calculation report, may separate tab naman for reports") */
  bool single=wide!=null&&wide.Controls.Count==0;{var root0=flow.Parent as TableLayoutPanel;if(root0!=null&&root0.ColumnStyles.Count>1&&flow.Controls.Count>0){float want=single?0:FormPane;var st=single?SizeType.Percent:SizeType.Absolute;if(root0.ColumnStyles[0].SizeType!=st||Math.Abs(root0.ColumnStyles[0].Width-(single?100:Pane(root0)))>.5f){root0.ColumnStyles[0].SizeType=st;root0.ColumnStyles[0].Width=single?100:Pane(root0);root0.ColumnStyles[1].SizeType=single?SizeType.Absolute:SizeType.Percent;root0.ColumnStyles[1].Width=single?0:100;}flow.Margin=single?Padding.Empty:new Padding(0,0,12,0);}}
  int full=flow.ClientSize.Width-flow.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth-2;if(full<120)return;int colW=single?Math.Min(full,500):full,gap=UiScale.Section,cols=single?Math.Max(1,(full+gap)/(colW+gap)):1;int avail=colW;
  flow.SuspendLayout();try{Control previous=null;foreach(Control item in flow.Controls){string tag=Convert.ToString(item.Tag);bool field=tag=="DesignField";flow.SetFlowBreak(item,!(field&&cols>1));if(cols>1&&previous!=null&&!field)flow.SetFlowBreak(previous,true);previous=item;
   if(cols>1&&!field){item.Width=full;item.Margin=Gap(item,flow);if(item.Name=="SectionNote")item.Height=TextRenderer.MeasureText(item.Text,item.Font,new Size(full,0),TextFormatFlags.WordBreak).Height+6;continue;}
   if(field){item.Width=avail;item.Margin=Padding.Empty;var cap=item.Controls.OfType<Label>().FirstOrDefault();if(cap!=null){int lw=Math.Max(60,(int)(avail*.54)-8);int th=TextRenderer.MeasureText(cap.Text??"",cap.Font,new Size(lw,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;item.Height=Math.Max(36,th+14);}if(cols>1)item.Margin=new Padding(0,0,gap,2);}
   else{item.Width=avail;item.Margin=Gap(item,flow);if(item.Name=="SectionNote")item.Height=TextRenderer.MeasureText(item.Text,item.Font,new Size(avail,0),TextFormatFlags.WordBreak).Height+6;}}}
  finally{flow.ResumeLayout(true);}
  if(wide!=null){var root=flow.Parent as TableLayoutPanel;bool hasForm=flow.Controls.Count>0;if(root!=null&&root.ColumnStyles.Count>1&&!hasForm){if(Math.Abs(root.ColumnStyles[0].Width)>.5f)root.ColumnStyles[0].Width=0;flow.Visible=false;}
   var form=flow.FindForm() as DesignSheetForm;var page=flow.Parent==null?null:flow.Parent.Parent as TabPage;
   if(false&&wide.Controls.Count==0&&form!=null&&page!=null&&!form.liveViews.ContainsKey(page)){var view=new CalculationReportView{Dock=DockStyle.Fill};form.liveViews[page]=view;wide.Parent.Controls.Add(view);view.BringToFront();wide.Visible=false;if(form.liveHooked&&page.Visible)form.LiveRefresh(page);}
   int w=wide.ClientSize.Width-wide.Padding.Horizontal-(wide.VerticalScroll.Visible?SystemInformation.VerticalScrollBarWidth:0)-2;if(w>120){wide.SuspendLayout();try{foreach(Control item in wide.Controls){item.Width=w;item.Margin=new Padding(0,0,0,12);if(item.Name=="SectionNote")item.Height=TextRenderer.MeasureText(item.Text,item.Font,new Size(w,0),TextFormatFlags.WordBreak).Height+6;}}finally{wide.ResumeLayout(true);}}}}
 /* a page shown elsewhere (Load Combinations' Primary loads and Settings under Design Loads): taken out of this sheet's tabs; its inputs stay
    in Inputs, so saving, links and the report are unchanged */
 protected FlowLayoutPanel Commands;
 /* an extra button on the sheet's command bar, after Calculate / Print preview / Save project / Export */
 protected Button AddCommand(string text,Action click){var b=new Button{Text=text,AutoSize=true,Height=38};b.Click+=(s,e)=>{try{click();}catch(Exception ex){AppMessage.Show(this,ex.Message,Text);}};if(Commands!=null)Commands.Controls.Add(b);return b;}
 internal TabPage TakePage(string title){var page=Pages.TabPages.Cast<TabPage>().FirstOrDefault(p=>p.Text==title);if(page!=null)Pages.TabPages.Remove(page);return page;}
 protected TextBox NumberField(FlowLayoutPanel panel,string key,string label,string value){var text=new TextBox{Text=value,Width=280};Field(panel,key,label,text);return text;}
 protected ComboBox Choice(FlowLayoutPanel panel,string key,string label,string[] values){var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=280,DropDownWidth=500};combo.Items.AddRange(values);combo.AutoCompleteSource=AutoCompleteSource.ListItems;combo.AutoCompleteMode=AutoCompleteMode.SuggestAppend;if(values.Length>0)combo.SelectedIndex=0;Field(panel,key,label,combo);return combo;}
 protected CheckBox Toggle(FlowLayoutPanel panel,string key,string label,bool value){var check=new CheckBox{Text=label,Checked=value,Width=280,Height=40};Field(panel,key,"",check);return check;}
 /* group with space (owner, 8 December 2026, spacing video): a group title has the section gap (32) above it and the tight gap (8) to its
    fields; other blocks the tight gap; the first item none */
 static Padding Gap(Control item,FlowLayoutPanel flow){/* a group caption over its fields (mock-up 07) */{var l=item as Label;int at=flow.Controls.GetChildIndex(item);if(l!=null&&item.Name!="SectionNote"&&at+1<flow.Controls.Count&&Convert.ToString(flow.Controls[at+1].Tag)=="DesignField"){if(!object.Equals(l.Tag,"inset-heading")){InsetList.Caption(l,at==0);l.AutoSize=false;l.Height=l.Font.Height+DisplayScale.Px(6);}var m=l.Margin;return new Padding(m.Left,at==0?0:m.Top,0,m.Bottom);}}bool first=flow.Controls.Count>0&&flow.Controls[0]==item;bool title=item is Label&&item.Name!="SectionNote";
  return new Padding(0,first?0:title?UiScale.Section:UiScale.Tight,0,UiScale.Tight);}
 protected void Field(FlowLayoutPanel panel,string key,string label,Control input){var box=new TableLayoutPanel{Width=420,Height=36,ColumnCount=2,RowCount=1,BackColor=Color.White,Margin=new Padding(0,0,0,2),Padding=Padding.Empty,Tag="DesignField"};box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,54));box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,46));box.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  if(input is CheckBox){/* same row height and centre line as the label + field rows (owner, 8 December 2026: baseline and spacing) */input.AutoSize=false;input.Dock=DockStyle.Fill;input.Margin=Padding.Empty;((CheckBox)input).CheckAlign=ContentAlignment.MiddleLeft;((CheckBox)input).TextAlign=ContentAlignment.MiddleLeft;box.Controls.Add(input,0,0);box.SetColumnSpan(input,2);}
  else{/* the whole caption is shown, wrapped onto a second line when long (owner, 20 November 2026: "di mabasa") */var caption=new Label{Text=label,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=false,UseMnemonic=false,Margin=new Padding(0,0,8,0),ForeColor=PowTheme.Ink};input.Anchor=AnchorStyles.Left|AnchorStyles.Right;input.Margin=new Padding(0,6,0,6);double numeric;if(input is TextBox&&double.TryParse(input.Text,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out numeric))((TextBox)input).TextAlign=HorizontalAlignment.Right;box.Controls.Add(caption,0,0);box.Controls.Add(input,1,0);}
  InsetList.Row(box);panel.Controls.Add(box);Inputs.Add(key,input);}
 protected string Value(string key){return Inputs[key].Text.Trim();}protected double Number(string key){double value;if(!double.TryParse(Value(key),NumberStyles.Float,CultureInfo.InvariantCulture,out value)||double.IsNaN(value)||double.IsInfinity(value))throw new Exception("Check "+key+"; enter a finite number with a decimal point.");return value;}
 protected virtual EngineeringReport BuildEngineeringReport(){return ProfessionalReportExport.FromText(BuildReport());}
 protected virtual CalculationDocument BuildDocument(){return CalculationDocument.FromText(BuildReport());}
 protected void AddResultPage(TabPage page){var output=Pages.TabPages[Pages.TabPages.Count-1];Pages.TabPages.Remove(output);Pages.TabPages.Add(page);Pages.TabPages.Add(output);}
 // Lets a sheet finish asynchronous work (for example map tiles) before a report is built.
 protected virtual System.Threading.Tasks.Task PrepareDocumentAsync(){return System.Threading.Tasks.Task.FromResult(true);}
 protected virtual bool OptionalSavedInput(string key){return false;}/* inputs of older files that the sheet no longer has */protected virtual bool RetiredInput(string key){return false;}protected abstract string BuildReport();protected virtual void AfterRestore(){}
 /* a field the calculation does not use while a checkbox / choice says so is locked (greyed) (owner, 24 November 2026: "if naka check
    dapat di na pwede maginput, gawin din ito sa iba"); the rules run on every input change and after a sheet file is opened */
 readonly List<Action> enableRules=new List<Action>();bool enableHooked;
 protected void EnableWhen(Func<bool> condition,params string[] keys){enableRules.Add(()=>{bool on;try{on=condition();}catch(Exception){on=true;}foreach(var k in keys){Control c;if(Inputs.TryGetValue(k,out c)&&c.Enabled!=on)c.Enabled=on;}});
  if(!enableHooked){enableHooked=true;Shown+=(s,e)=>{foreach(var input in Inputs.Values){input.TextChanged+=(a,b)=>ApplyEnableRules();var check=input as CheckBox;if(check!=null)check.CheckedChanged+=(a,b)=>ApplyEnableRules();var combo=input as ComboBox;if(combo!=null)combo.SelectedIndexChanged+=(a,b)=>ApplyEnableRules();}ApplyEnableRules();};}}
 /* a field shown only while the condition holds (its row is taken out of the layout) */
 protected void ShowWhen(Func<bool> condition,params string[] keys){enableRules.Add(()=>{bool on;try{on=condition();}catch(Exception){on=true;}FlowLayoutPanel flow=null;foreach(var k in keys){Control c;if(!Inputs.TryGetValue(k,out c))continue;var box=c.Parent;if(box==null)continue;bool was;/* the Visible getter is false on a closed tab: keep the state here */if(!shownState.TryGetValue(box,out was)||was!=on){shownState[box]=on;box.Visible=on;flow=box.Parent as FlowLayoutPanel;}}if(flow!=null)Arrange(flow);});}
 readonly Dictionary<Control,bool> shownState=new Dictionary<Control,bool>();
 protected void ApplyEnableRules(){foreach(var rule in enableRules)rule();}
 protected bool On(string key){Control c;var check=Inputs.TryGetValue(key,out c)?c as CheckBox:null;return check!=null&&check.Checked;}protected virtual void WriteAdditionalState(XmlElement root){}protected virtual void ReadAdditionalState(XmlElement root){}
 public string CurrentReport(){return BuildReport();}
 void Calculate(){report.SetDocument(BuildDocument());status.ForeColor=PowTheme.Teal;status.Text="Calculated. Save sheet XML to keep inputs; exports contain the calculation report only.";Pages.SelectedIndex=Pages.TabCount-1;}
 void ExportExcel(){string text=BuildReport();using(var dialog=new SaveFileDialog{Filter="Excel workbook|*.xlsx",FileName=kind+"-Report.xlsx",OverwritePrompt=false})if(dialog.ShowDialog(this)==DialogResult.OK){using(var output=new ExcelLiveLink(dialog.FileName,true,false))output.UpdateDesignReport(kind,text);status.Text="Calculation report exported. Save sheet XML separately to retain editable inputs.";}}
 /* Ctrl+S saves to the file already chosen (Ctrl+Shift+S asks again), Ctrl+O opens (owner, 26 November 2026: "DI GUMAGANA ANG CTRL S");
    the five Design Loads sheets share one file */
 string sheetPath;static string designLoadsPath;
 string SavedPath{get{return DesignLoadsFile.Kinds.Contains(kind)?designLoadsPath:sheetPath;}set{if(DesignLoadsFile.Kinds.Contains(kind))designLoadsPath=value;else sheetPath=value;/* kept under the current project */ProjectFiles.Remember(DesignLoadsFile.Kinds.Contains(kind)?"design:loads":"design:"+kind,value);}}
 /* a file chosen elsewhere (the project's files from Project Information) */
 bool fromPending;
 /* opened again while the project file is open: the saved part comes back (a Design Loads sheet takes only its own part) */
 internal void OpenFromProject(string path){if(!LoadsKind){OpenFile(path);return;}if(fromPending)return;if(!DesignLoadsFile.LoadOne(path,this))return;SavedPath=path;MarkSaved();}
 internal void OpenFile(string path){string xml=File.ReadAllText(path);SavedPath=path;if(DesignLoadsFile.Kinds.Contains(kind)){string msg=DesignLoadsFile.Open(xml,this);status.ForeColor=PowTheme.Teal;status.Text=msg;}else Restore(xml);MarkSaved();}
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(ProjectFileMenu.Key(keyData,this,()=>SaveProjectAll()))return true;return base.ProcessCmdKey(ref msg,keyData);}
 void Save(){Save(false);}
 /* the full report of this sheet, for the Design Loads report */
 internal async Task<CalculationDocument> ReportForBundle(){await PrepareDocumentAsync();return BuildDocument();}
 /* one report of the open sheets of this workspace (all, or the Design Loads only), in the order they are shown */
 async Task<CalculationDocument> GroupReport(bool loadsOnly){var window=WorkspaceWindow.Of(this);var all=new List<DesignSheetForm>();
  if(window!=null){var stack=new Stack<Control>();stack.Push(window);while(stack.Count>0){var c=stack.Pop();var d=c as DesignSheetForm;if(d!=null){if(!d.IsDisposed&&!all.Contains(d))all.Add(d);continue;}for(int i=c.Controls.Count-1;i>=0;i--)stack.Push(c.Controls[i]);}}
  if(!all.Contains(this))all.Insert(0,this);
  if(loadsOnly)all=all.Where(d=>DesignLoadsFile.Kinds.Contains(d.kind)).OrderBy(d=>Array.IndexOf(DesignLoadsFile.Kinds,d.kind)).ToList();
  var problems=new List<string>();var doc=await DesignLoadsReport.Build(all.Select(d=>new KeyValuePair<string,DesignSheetForm>(d.Text,d)).ToList(),problems,loadsOnly?"Design Loads - NSCP 2015":"Design sheets");
  if(problems.Count>0){status.ForeColor=Color.Firebrick;status.Text="Not included: "+string.Join("; ",problems);}return doc;}
 /* IProjectWorkspace: Design Loads (five sheets) are one part */
 bool LoadsKind{get{return DesignLoadsFile.Kinds.Contains(kind);}}
 public string ProjectKind{get{return LoadsKind?"design:loads":"design:"+kind;}}
 public string WorkspaceName{get{return LoadsKind?"Design Loads":Text.Split(new[]{" - "},StringSplitOptions.None)[0];}}
 public bool CanSaveToProject{get{return !ViewOnly.IsLocked(this);}}
 string savedContent;string Content(){return LoadsKind?DesignLoadsFile.Bundle():Snapshot();}
 public bool ProjectDirty{get{try{return savedContent==null||Content()!=savedContent;}catch(Exception){return false;}}}
 internal void MarkSaved(){try{savedContent=Content();}catch(Exception){}}
 public Task SaveToProject(string path){File.WriteAllText(path,Content());SavedPath=path;foreach(var w in ProjectSave.Open()){var d=w as DesignSheetForm;if(d!=null&&(d==this||LoadsKind&&d.LoadsKind))d.MarkSaved();}return Task.FromResult(0);}
 /* Ctrl+S from the Design Sheets window when the focus is on a page moved out of this sheet (Primary loads, Roof live load) */
 internal void SaveShortcut(){SaveProjectAll();}
 /* Ctrl+S / Save project always saves the whole project file, also for a sheet opened from its own file (owner, 30 November 2026: "bakit sa design
    load yung design file ang nasasave?"); the separate file is saved / opened from Export (Ctrl+Shift+S / Ctrl+O) */
 async void SaveProjectAll(){if(ProjectSave.Saving){SaveToast.Begin(this);return;}string msg=await ProjectSave.SaveAll(this);if(msg==""){SaveToast.Show(this,"Not saved (cancelled).",false);return;}bool ok=!msg.Contains("Not saved");status.ForeColor=ok?PowTheme.Teal:Color.Firebrick;status.Text=SaveToast.Short(msg,ok);SaveToast.Show(this,msg+"  "+DateTime.Now.ToString("h:mm tt"),ok);}
 void Save(bool ask){bool loads=DesignLoadsFile.Kinds.Contains(kind);string path=SavedPath;if(!ask&&string.IsNullOrEmpty(path)){/* one project file */path=ProjectPackage.PathFor(loads?"design:loads":"design:"+kind,this);if(path==null)return;}if(ask||string.IsNullOrEmpty(path)){using(var dialog=new SaveFileDialog{Filter=loads?"DTCE Design Loads (all five sheets)|*.design.xml":"DTCE design sheet|*.design.xml",FileName=!string.IsNullOrEmpty(path)?Path.GetFileName(path):loads?"Design-Loads.design.xml":kind+".design.xml"}){if(!string.IsNullOrEmpty(path))try{dialog.InitialDirectory=Path.GetDirectoryName(path);}catch(Exception){}if(dialog.ShowDialog(this)!=DialogResult.OK)return;path=dialog.FileName;}}
  try{File.WriteAllText(path,loads?DesignLoadsFile.Bundle():Snapshot());SavedPath=path;MarkSaved();status.ForeColor=PowTheme.Teal;status.Text="Saved  ·  "+Path.GetFileName(path)+"  ·  "+DateTime.Now.ToString("h:mm tt");SaveToast.Show(this,(loads?"Design Loads saved ("+DesignLoadsFile.Count+" sheets): ":"Saved: ")+Path.GetFileName(path)+"  "+DateTime.Now.ToString("h:mm tt"),true);}
  catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=SaveToast.Short("Not saved: "+ex.Message,false);SaveToast.Show(this,"Not saved: "+ex.Message,false);}}
 void Open(){using(var dialog=new OpenFileDialog{Filter="DTCE design sheet / Design Loads|*.design.xml"})if(dialog.ShowDialog(this)==DialogResult.OK){
   /* a file that cannot be read gives a message, never the unhandled-exception dialog (owner, 30 November 2026) */
   try{string xml=File.ReadAllText(dialog.FileName);if(DesignLoadsFile.Kinds.Contains(kind)){string msg=DesignLoadsFile.Open(xml,this);status.ForeColor=PowTheme.Teal;status.Text=msg;}else Restore(xml);SavedPath=dialog.FileName;MarkSaved();}
   catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text="Not opened: "+ex.Message;AppMessage.Show(this,"The file could not be opened:\n\n"+ex.Message,"Open",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}}
 /* Design Loads: the five sheets are saved and opened as one file (owner, 26 November 2026: "isang xml sheet na lang yung design loads") */
 /* one site location for every sheet with Latitude / Longitude (Wind, Earthquake; owner: "yung lat and long, bat paulit ulit pa din?"):
    typing it in one sheet fills the others, also sheets opened later (Links\site-link.xml) */
 static event Action<DesignSheetForm> SiteChanged;bool siteApplying,siteHooked;
 bool HasSite{get{return Inputs.ContainsKey("Latitude")&&Inputs.ContainsKey("Longitude");}}
 void HookSite(){if(!HasSite||siteHooked)return;siteHooked=true;foreach(var k in new[]{"Latitude","Longitude"})Inputs[k].TextChanged+=(s,e)=>{if(!Restoring&&!siteApplying)PublishSite();};
  Action<DesignSheetForm> h=f=>{if(f!=this&&!IsDisposed)ApplySite();};SiteChanged+=h;Disposed+=(s,e)=>SiteChanged-=h;ApplySite();}
 void PublishSite(){double la,lo;if(!double.TryParse(Value("Latitude"),NumberStyles.Float,CultureInfo.InvariantCulture,out la)||!double.TryParse(Value("Longitude"),NumberStyles.Float,CultureInfo.InvariantCulture,out lo))return;
  DesignLoadsLink.Set("site",new Dictionary<string,string>{{"lat",Value("Latitude")},{"lon",Value("Longitude")}});var ev=SiteChanged;if(ev!=null)ev(this);}
 internal void ApplySite(){var d=DesignLoadsLink.Get("site");string la,lo;if(d==null||!d.TryGetValue("lat",out la)||!d.TryGetValue("lon",out lo))return;if(Value("Latitude")==la&&Value("Longitude")==lo)return;
  siteApplying=true;try{Inputs["Latitude"].Text=la;Inputs["Longitude"].Text=lo;}finally{siteApplying=false;}}
 /* parameters the Design Loads sheets share (owner, 26 November 2026: "yung occupancy category sa wind at eq di pa naka link, pati sana yung
    iba sa design loads na may parehas na parameters"): each sheet maps its own input to one common value (Links\shared-link.xml); a change
    in one sheet sets the others, also sheets opened later */
 sealed class SharedParameter {public string Name,Key;public Func<string,string> ToCommon;public Func<string,string,string> FromCommon;}
 readonly List<SharedParameter> shared=new List<SharedParameter>();bool sharedApplying,sharedHooked;
 static event Action<DesignSheetForm> SharedChanged;
 protected virtual void SharedParameters(){}
 protected void Share(string name,string key,Func<string,string> toCommon,Func<string,string,string> fromCommon){if(Inputs.ContainsKey(key))shared.Add(new SharedParameter{Name=name,Key=key,ToCommon=toCommon,FromCommon=fromCommon});}
 void HookShared(){if(sharedHooked)return;sharedHooked=true;SharedParameters();if(shared.Count==0)return;
  foreach(var p in shared){var c=Inputs[p.Key];EventHandler h=(s,e)=>{if(!Restoring&&!sharedApplying)PublishShared();};c.TextChanged+=h;var combo=c as ComboBox;if(combo!=null)combo.SelectedIndexChanged+=h;}
  Action<DesignSheetForm> other=f=>{if(f!=this&&!IsDisposed)ApplyShared();};SharedChanged+=other;Disposed+=(s,e)=>SharedChanged-=other;ApplyShared();}
 internal void PublishShared(){if(shared.Count==0)return;var values=DesignLoadsLink.Get("shared")??new Dictionary<string,string>();bool changed=false;
  foreach(var p in shared){string v;try{v=p.ToCommon(Value(p.Key));}catch(Exception){v=null;}if(string.IsNullOrEmpty(v))continue;string old;if(!values.TryGetValue(p.Name,out old)||old!=v){values[p.Name]=v;changed=true;}}
  if(!changed)return;DesignLoadsLink.Set("shared",values);var ev=SharedChanged;if(ev!=null)ev(this);}
 internal void ApplyShared(){if(shared.Count==0)return;var values=DesignLoadsLink.Get("shared");if(values==null)return;sharedApplying=true;try{foreach(var p in shared){string common;if(!values.TryGetValue(p.Name,out common))continue;string now=Value(p.Key),want;try{want=p.FromCommon(now,common);}catch(Exception){want=null;}if(want==null||want==now)continue;
    var combo=Inputs[p.Key] as ComboBox;if(combo!=null){int i=combo.Items.Cast<object>().Select(Convert.ToString).ToList().IndexOf(want);if(i>=0)combo.SelectedIndex=i;}else Inputs[p.Key].Text=want;}}finally{sharedApplying=false;}ApplyEnableRules();}
 /* the common values */
 internal static readonly string[] OccupancyNames={"I","II","III","IV","V"};
 internal static string SystemCommon(int index){return index==0?"steel":index==1?"concrete":index==2?"other":null;}
 internal static int SystemIndex(string common){return common=="steel"?0:common=="concrete"?1:common=="other"?2:-1;}
 protected void RegisterDesignLoads(){if(!DesignLoadsFile.Kinds.Contains(kind))return;DesignLoadsFile.Register(this);Disposed+=(s,e)=>DesignLoadsFile.Unregister(this);Load+=(s,e)=>{if(DesignLoadsFile.ApplyPending(this))fromPending=true;};}
 internal string Snapshot(){var doc=new XmlDocument();var root=doc.CreateElement("DesignSheet");root.SetAttribute("type",kind);root.SetAttribute("version","1");doc.AppendChild(root);foreach(var pair in Inputs){var field=doc.CreateElement("Input");field.SetAttribute("key",pair.Key);/* only characters XML can carry (a pasted .ANL may hold 0x05 and other control characters) */var tbs=pair.Value as TextBoxBase;/* line breaks saved as \n (XML keeps no \r; Restore gives the box \r\n again), so a saved and reopened sheet is the same */field.InnerText=pair.Value is CheckBox?((CheckBox)pair.Value).Checked.ToString():DesignLoadsLink.XmlSafe(tbs!=null&&tbs.Multiline?pair.Value.Text.Replace("\r\n","\n"):pair.Value.Text);root.AppendChild(field);}WriteAdditionalState(root);return doc.OuterXml;}
 internal void Restore(string xml){var doc=new XmlDocument{XmlResolver=null};using(var reader=XmlReader.Create(new StringReader(DesignLoadsLink.XmlTextSafe(xml)),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=64000000}))doc.Load(reader);if(doc.DocumentElement.Name!="DesignSheet"||doc.DocumentElement.GetAttribute("type")!=kind||doc.DocumentElement.GetAttribute("version")!="1")throw new Exception("Choose a matching design-sheet file.");var values=new Dictionary<string,string>();foreach(XmlElement element in doc.DocumentElement.SelectNodes("Input")){string key=element.GetAttribute("key");if(RetiredInput(key)&&!Inputs.ContainsKey(key))continue;if(!Inputs.ContainsKey(key)||values.ContainsKey(key))throw new Exception("Invalid/duplicate design input.");values[key]=element.InnerText;}foreach(var pair in Inputs)if(!values.ContainsKey(pair.Key)){if(!OptionalSavedInput(pair.Key))throw new Exception("Incomplete design sheet.");values[pair.Key]=pair.Value is CheckBox?((CheckBox)pair.Value).Checked.ToString():pair.Value.Text;}foreach(var pair in values){var combo=Inputs[pair.Key] as ComboBox;if(combo!=null&&!combo.Items.Contains(pair.Value))throw new Exception("Saved profile or selection is unavailable: "+pair.Key);if(Inputs[pair.Key] is CheckBox)bool.Parse(pair.Value);}ReadAdditionalState(doc.DocumentElement);Restoring=true;try{foreach(var pair in values){var check=Inputs[pair.Key] as CheckBox;if(check!=null)check.Checked=bool.Parse(pair.Value);else{var tb=Inputs[pair.Key] as TextBoxBase;/* XML keeps only \n: a multiline box shows them as one run-on line unless they are \r\n again (owner, 1 December 2026: pasted STAAD tables ran together after reopening) */Inputs[pair.Key].Text=tb!=null&&tb.Multiline?System.Text.RegularExpressions.Regex.Replace(pair.Value,"\r?\n","\r\n"):pair.Value;}}}finally{Restoring=false;}AfterRestore();if(HasSite)PublishSite();PublishShared();ApplyEnableRules();/* a saved sheet always opens, also with inputs not complete yet (owner, 1 December 2026: "Some saved files of the project could not be opened" for sheets only half filled); what is missing shows in the status line */try{Calculate();}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text="Opened. Not calculated yet: "+ex.Message;}}
}
class PurlinDesignForm:DesignSheetForm {
 /* wind loads linked from the Wind Load sheet's components and cladding (owner, 24 November 2026: "automatic link ng loads sa purlin
    design"): the chosen roof zone and the purlin's own effective wind area A = span x max(spacing, span / 3) give the wind pressure and
    suction (signed, normal to the roof); the two fields are locked while linked */
 static readonly string[] PurlinLiveSources={"NSCP 2015 Table 205-3 (roof slope, tributary area)","Typed value"};
 static readonly string[] PurlinWindSources={"Typed values","Wind Load sheet: Components and Cladding - roof zone 1 (interior)","Wind Load sheet: Components and Cladding - roof zone 2 (edges)","Wind Load sheet: Components and Cladding - roof zone 3 (corners)","Wind Load sheet: Components and Cladding - governing of roof zones 1 to 3"};
 /* the wind basis of the linked values for the calculation report (owner, 3 December 2026: "connect wind load sa purlin design") */
 string windBasis="";
 Label windLinkInfo;bool windLinkHooked;
 int WindZone(){Control c;if(!Inputs.TryGetValue("WindSource",out c))return 0;return Math.Max(0,Array.IndexOf(PurlinWindSources,c.Text));}
 void ApplyWindLink(){if(windLinkInfo==null)return;int zone=WindZone();var pressure=Inputs["WindPressure"];var suction=Inputs["WindSuction"];
  windBasis="";if(zone==0){pressure.Enabled=true;suction.Enabled=true;windLinkInfo.ForeColor=PowTheme.Muted;windLinkInfo.Text="Typed wind values (signed, normal to the roof; suction negative). Choose a Wind Load sheet zone to link them.";return;}
  pressure.Enabled=false;suction.Enabled=false;var w=WindLink.Load();
  if(w==null){/* nothing to link yet: the fields stay open so values can be typed meanwhile */pressure.Enabled=true;suction.Enabled=true;windLinkInfo.ForeColor=Color.Firebrick;windLinkInfo.Text="No Wind Load sheet results yet: open the Wind Load sheet, load the site and enter the building (C&C is calculated there), then come back.";return;}
  double span,spacing,area,gp,gn;if(!double.TryParse(Inputs["Span"].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out span)||!double.TryParse(Inputs["Spacing"].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out spacing)||span<=0||spacing<=0){windLinkInfo.ForeColor=Color.Firebrick;windLinkInfo.Text="Enter the purlin span and spacing to work out the linked wind loads.";return;}
  Func<double,string> inv=v=>v.ToString("0.###",CultureInfo.InvariantCulture);double[] p=null;int zp=zone,zs=zone;double gpU=0,gnU=0;area=0;
  /* governing: the largest pressure and the largest suction of zones 1 to 3 (a purlin runs through the edge and corner zones) */
  for(int z=zone==4?1:zone;z<=(zone==4?3:zone);z++){double gp0,gn0;var q=WindLink.PurlinPressures(w,z,span,spacing,out area,out gp0,out gn0);if(p==null){p=new[]{q[0],q[1]};gpU=gp0;gnU=gn0;zp=zs=z;continue;}
   if(q[0]>p[0]){p[0]=q[0];gpU=gp0;zp=z;}if(q[1]<p[1]){p[1]=q[1];gnU=gn0;zs=z;}}
  gp=gpU;gn=gnU;
  windBasis=string.Join("\n",new[]{"Wind Load sheet, components and cladding (NSCP 2015 207E)|"+w.Site+"; qh = "+inv(w.Qh)+" kPa (exposure "+w.Exposure+", wind from "+w.Direction+"); GCpi = +/-"+inv(w.GCpi)+"; roof slope "+inv(w.Angle)+" deg",
   "Effective wind area A = L x max(s, L / 3)|"+inv(span)+" x max("+inv(spacing)+", "+inv(span/3)+") = "+inv(area)+" m2",
   "Pressure p = max(qh (GCp+ + GCpi), 0.77)"+(zone==4?" - zone "+zp+" governs":", zone "+zp)+"|max("+inv(w.Qh)+" x ("+inv(gp)+" + "+inv(w.GCpi)+"), 0.77) = "+inv(p[0])+" kPa",
   "Suction s = min(qh (GCp- - GCpi), -0.77)"+(zone==4?" - zone "+zs+" governs":", zone "+zs)+"|min("+inv(w.Qh)+" x ("+inv(gn)+" - "+inv(w.GCpi)+"), -0.77) = "+inv(p[1])+" kPa"});
  pressure.Text=inv(p[0]);suction.Text=inv(p[1]);double angle;double.TryParse(Inputs["Angle"].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out angle);
  windLinkInfo.ForeColor=Math.Abs(angle-w.Angle)>1?Color.Firebrick:PowTheme.Teal;
  windLinkInfo.Text="Linked to the Wind Load sheet ("+w.Saved.ToString("dd MMM HH:mm",CultureInfo.InvariantCulture)+", "+w.Site+"): qh = "+inv(w.Qh)+" kPa (exposure "+w.Exposure+", wind from "+w.Direction+"), GCpi ±"+inv(w.GCpi)+". A = "+inv(span)+" × max("+inv(spacing)+", "+inv(span/3)+") = "+inv(area)+" m², GCp +"+inv(gp)+" (zone "+zp+") / "+inv(gn)+" (zone "+zs+") → p = "+inv(p[0])+" / "+inv(p[1])+" kPa."+(Math.Abs(angle-w.Angle)>1?" Roof angle here "+inv(angle)+"° differs from the wind sheet's "+inv(w.Angle)+"°.":"");}
 protected override void OnShown(EventArgs e){base.OnShown(e);if(!windLinkHooked&&windLinkInfo!=null){windLinkHooked=true;var src=(ComboBox)Inputs["WindSource"];src.SelectedIndexChanged+=(s,a)=>ApplyWindLink();Inputs["Span"].TextChanged+=(s,a)=>{if(WindZone()>0)ApplyWindLink();};Inputs["Spacing"].TextChanged+=(s,a)=>{if(WindZone()>0)ApplyWindLink();};Inputs["Angle"].TextChanged+=(s,a)=>{if(WindZone()>0)ApplyWindLink();};Activated+=(s,a)=>{if(WindZone()>0)ApplyWindLink();};}ApplyWindLink();}

 /* owner (20 November 2026): "alisin na yung section properties sa purlin design na tab, icompute na lang internally",
    "masmagandang workspace", "di nakakaprofessional tignan, ang kalat pa": one clean page - a compact input form on the left
    (label and unit beside each input, in four groups), and on the right the section, its computed properties and the results of
    the workbook checks, recalculated as the inputs change. The full calculation stays in the Calculation report tab. */
 static Color Back{get{return DesktopAppearance.Palette.Background;}}static Color Card{get{return DesktopAppearance.Palette.Surface;}}static readonly Color Line=Color.FromArgb(222,227,232),Pass=Color.FromArgb(28,122,84),Fail=Color.FromArgb(190,45,45);
 readonly ComboBox profiles;readonly Label verdict=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=UiScale.Semibold(12f),UseMnemonic=false,Padding=new Padding(14,0,0,0)};
 readonly Label verdictNote=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight,ForeColor=PowTheme.Muted,UseMnemonic=false,Padding=new Padding(0,0,14,0)};
 readonly SummaryTable props=Table(new[]{"Property","Value"}),checks=Table(new[]{"Check","Actual","Allowed","Ratio","Result"});readonly Timer live=new Timer{Interval=350};
 public PurlinDesignForm():base("Purlin Design | AISI S100 ASD (NSCP 2015 Ch. 5)","Purlin-Design"){
  var flow=Section("Purlin design","Computed from NSCP 2015 Chapter 5 (AISI S100, ASD). Wind normal to the roof: the pressure acts toward the roof and the suction away from it (uplift), whatever sign is typed. Roof live load Lr on the horizontal projection, from Table 205-3 unless typed. Checks: flexure, lip, distortional buckling, shear, web crippling, deflection, sag rods, support cleat and splices.\r\n\r\nSection properties are computed from the standard section dimensions (the catalogue gives dimensions and mass only): nonoverlapping rectangular plates, bend radii neglected; Ixy is kept for Z shapes. Additional buckling, shear and connection checks remain outside this sheet.");
  var page=(TabPage)flow.Parent.Parent;var oldRoot=flow.Parent;page.Controls.Clear();oldRoot.Dispose();page.BackColor=Back;
  var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(14),BackColor=Back};root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,410));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  /* inputs */
  var left=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Back,Padding=new Padding(0,0,12,0)};var form=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,BackColor=Card,Padding=new Padding(16,6,16,14)};form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));left.Controls.Add(form);
  Heading(form,"Member");Text(form,"Name","Name","Purlin");profiles=Pick(form,"Profile","Profile",SteelCatalog.Profiles.Where(p=>p.Kind=="Purlin").Select(p=>p.Name).ToArray());
  Heading(form,"Geometry");Pick(form,"Support","Support",PurlinDesignInput.Supports);Text(form,"Span","Span (each span) / cantilever (m)","5");Text(form,"SpanList","Spans of the purlin line in order (m), e.g. 6, 6, 5.5 or 3@6","");Pick(form,"OverhangAt","Overhang past the end support",PurlinDesignInput.OverhangSides);Text(form,"Overhang","Overhang length (m)","0");Text(form,"Spacing","Purlin spacing (m)","0.4");Text(form,"Angle","Roof angle (deg)","13");Pick(form,"SagRods","Effective sag rods",new[]{"0","1","2"});Text(form,"SagRodPurlins","Purlins on one roof side (sag rod line)","8");Text(form,"SagRodFu","Sag rod Fu (MPa)","400");Pick(form,"Ceiling","Ceiling",new[]{"Not supporting ceiling","Supporting nonplaster ceiling","Supporting plaster ceiling"});
  Heading(form,"Loads");Text(form,"Dead","Superimposed dead (kPa)","0.35");/* roof live load from Table 205-3 by default (owner, 4 December 2026: "Lr from Table 205-3"); typed still possible; older sheets keep typed */Pick(form,"LiveSource","Roof live load Lr from",PurlinLiveSources);Text(form,"Live","Roof live, typed (kPa)","1");EnableWhen(()=>Value("LiveSource")==PurlinLiveSources[1],"Live");Pick(form,"WindSource","Wind loads from",PurlinWindSources).SelectedIndex=4;/* new sheets take the Wind Load sheet (governing zone); saved sheets keep their choice */Text(form,"WindPressure","Wind pressure (kPa)","0");Text(form,"WindSuction","Wind suction (kPa)","0");windLinkInfo=new Label{AutoSize=false,Width=360,Height=78,ForeColor=PowTheme.Muted,Margin=new Padding(0,2,0,6)};form.Controls.Add(windLinkInfo);form.SetColumnSpan(windLinkInfo,2);
  Heading(form,"Material");Text(form,"Fy","Yield strength Fy (MPa)","248");Text(form,"E","Modulus E (MPa)","200000");var inc=new CheckBox{Text="Alternate 4/3 allowable increase (workbook)",Checked=true,AutoSize=true,Margin=new Padding(0,8,0,2)};form.Controls.Add(inc);form.SetColumnSpan(inc,2);Inputs.Add("AlternateIncrease",inc);
  /* uplift flexure by the R-factor method (AISI S100 D6.1.1) needs the roof sheeting through-fastened to the purlin; unchecked, the uplift
     cases are not checked (NOT VERIFIED). Older sheets without the key open checked (OptionalSavedInput). */
  var through=new CheckBox{Text="Sheeting through-fastened to the purlin (R-factor method)",Checked=true,AutoSize=true,Margin=new Padding(0,4,0,2)};form.Controls.Add(through);form.SetColumnSpan(through,2);Inputs.Add("ThroughFastened",through);
  /* support connection (owner, 6 December 2026: "automatic design na yung angle cleat at machine bolt pero pwede paimodify ibigay realtime yung
     error"): every choice starts Automatic; a fixed choice is checked as it is and the failing checks show below at once */
  var freeBrace=new CheckBox{Text="Sag rods / bridging also hold the bottom flange (continuous)",Checked=false,AutoSize=true,Margin=new Padding(0,4,0,2)};form.Controls.Add(freeBrace);form.SetColumnSpan(freeBrace,2);Inputs.Add("SagRodsBraceFreeFlange",freeBrace);
  Heading(form,"Support connection (angle cleat, pinned)");var cleatOn=new CheckBox{Text="Design the angle cleat and its bolts / welds",Checked=true,AutoSize=true,Margin=new Padding(0,4,0,2)};form.Controls.Add(cleatOn);form.SetColumnSpan(cleatOn,2);Inputs.Add("DesignCleat",cleatOn);
  /* v16.3.10: bolts (standard) or welds; rafter, truss top chord or double angle top chord */
  Pick(form,"Connection","Purlin to cleat",PurlinDesignInput.Connections);Pick(form,"SupportMember","Cleat sits on",PurlinDesignInput.SupportMembers);
  Pick(form,"ChordAngle","Top chord angles (2L)",SteelCatalog.Profiles.Where(a=>a.Kind=="Angle bar").OrderBy(a=>a.H).ThenBy(a=>a.B).ThenBy(a=>a.T).Select(a=>a.Name).ToArray());Text(form,"ChordGap","Gap between the angles (mm)","10");
  Text(form,"SupportWidth","Flange width of the rafter / chord (mm, 0 = not given)","0");Text(form,"SupportT","Its thickness (mm, 0 = not given)","0");Text(form,"SupportFu","Its Fu (MPa)","400");
  Pick(form,"CleatAngle","Cleat angle",new[]{"Automatic"}.Concat(PurlinCleat.Angles().OrderBy(a=>a.H).ThenBy(a=>a.T).Select(a=>a.Name)).ToArray());Pick(form,"CleatBolt","Machine bolt (A307)",new[]{"Automatic"}.Concat(PurlinCleat.BoltSizes.Select(PurlinCleat.BoltName)).ToArray());
  Pick(form,"CleatBolts","Bolts per purlin end",new[]{"Automatic","2","3","4"});Pick(form,"CleatLength","Cleat length (mm)",new[]{"Automatic"}.Concat(PurlinCleat.Lengths.Select(v=>v.ToString("0",CultureInfo.InvariantCulture))).ToArray());
  Text(form,"PurlinFu","Purlin Fu (MPa)","360");Text(form,"CleatFy","Cleat Fy (MPa)","248");Text(form,"CleatFu","Cleat Fu (MPa)","400");
  EnableWhen(()=>((CheckBox)Inputs["DesignCleat"]).Checked,"CleatAngle","CleatLength","PurlinFu","CleatFy","CleatFu","Connection","SupportMember","SupportFu");
  EnableWhen(()=>((CheckBox)Inputs["DesignCleat"]).Checked&&Value("Connection")==PurlinDesignInput.Connections[0],"CleatBolt","CleatBolts");
  EnableWhen(()=>((CheckBox)Inputs["DesignCleat"]).Checked&&Value("SupportMember")==PurlinDesignInput.SupportMembers[2],"ChordAngle","ChordGap");
  EnableWhen(()=>((CheckBox)Inputs["DesignCleat"]).Checked&&Value("SupportMember")!=PurlinDesignInput.SupportMembers[2],"SupportWidth","SupportT");
  /* laps of a continuous purlin (owner: "If tuloy tuloy dapat chineck mo yung splicing ng purlins at location niya") */
  Heading(form,"Splices (simple spans: butted at the supports; continuous: Z lapped, C sleeved)");Pick(form,"LapLength","Lap / sleeve each side of a support to the outer bolts (mm)",new[]{"Automatic"}.Concat(Enumerable.Range(6,19).Select(q=>(q*50).ToString(CultureInfo.InvariantCulture))).ToArray());
  Pick(form,"LapBolts","Bolts at each lap end / sleeve bolt line",new[]{"Automatic","2","3","4"});Text(form,"StockLength","Purlin stock length (m)","6");Pick(form,"Splices","Splices of the purlin line",PurlinDesignInput.SpliceModes);Pick(form,"SpliceType","Splice type (continuous)",PurlinDesignInput.SpliceTypes).SelectedIndex=1;/* owner, 7 December 2026: "Huwag mo gawin default" the lapping at the support, "para maiwasan yung back to back" - splice plates in the span by default */
  EnableWhen(()=>Value("Support").StartsWith("Continuous"),"SpliceType");EnableWhen(()=>Value("Support").StartsWith("Continuous")&&Value("SpliceType")!=PurlinDesignInput.SpliceTypes[1],"LapLength","LapBolts");EnableWhen(()=>Value("Support")!="Cantilever","StockLength","OverhangAt");EnableWhen(()=>Value("SagRods")!="0","SagRodPurlins","SagRodFu");EnableWhen(()=>Value("Support")!="Cantilever"&&Value("OverhangAt")!=PurlinDesignInput.OverhangSides[0],"Overhang");
  EnableWhen(()=>Value("Support")==PurlinDesignInput.Supports[5],"SpanList");EnableWhen(()=>Value("Support")==PurlinDesignInput.Supports[5]&&Value("SpliceType")!=PurlinDesignInput.SpliceTypes[1],"Splices");EnableWhen(()=>Value("Support")!=PurlinDesignInput.Supports[5],"Span");
  /* one size and one spacing for the whole line (owner: "ang reco isang size at spacing lang ng purlin") */
  recoInfo=new Label{AutoSize=false,Width=360,Height=46,ForeColor=PowTheme.Ink,Margin=new Padding(0,6,0,2),UseMnemonic=false};form.Controls.Add(recoInfo);form.SetColumnSpan(recoInfo,2);
  recoInfo.Text="One size and one spacing for the whole purlin: the app checks every catalogue size of the same shape (C or Z).";recoInfo.ForeColor=PowTheme.Muted;
  recoUse=new Button{Text=RecoAsk,AutoSize=true,Margin=new Padding(0,0,0,6)};recoUse.Click+=(s,e)=>RecoClick();form.Controls.Add(recoUse);form.SetColumnSpan(recoUse,2);
  cleatInfo=new Label{AutoSize=false,Width=360,Height=150,ForeColor=PowTheme.Muted,Margin=new Padding(0,4,0,6),UseMnemonic=false};form.Controls.Add(cleatInfo);form.SetColumnSpan(cleatInfo,2);
  /* section, properties and results */
  var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=3,BackColor=Back,Padding=Padding.Empty};right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43));right.RowStyles.Add(new RowStyle(SizeType.Absolute,52));right.RowStyles.Add(new RowStyle(SizeType.Percent,64));right.RowStyles.Add(new RowStyle(SizeType.Percent,36));
  var band=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,BackColor=Card,Margin=new Padding(0,0,0,10)};band.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));band.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));band.Controls.Add(verdict,0,0);band.Controls.Add(verdictNote,1,0);Border(band);right.Controls.Add(band,0,0);right.SetColumnSpan(band,2);
  /* owner (4 December 2026, "Iredraw din yung section niya with the loads sa purlin"): the section with its loads */var preview=new PurlinLoadsCanvas(Input,Inputs.Values.ToArray()){Dock=DockStyle.Fill};right.Controls.Add(CardOf("Section and loads",preview,new Padding(0,0,10,10)),0,1);/* v16.8.5 (CI screenshot: the checks table cut / scrolled sideways in its card): properties and the support connection share the right
     column, the checks take the full width under them */
  var side=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,BackColor=Back,Padding=Padding.Empty,Margin=Padding.Empty};side.RowStyles.Add(new RowStyle(SizeType.Percent,38));side.RowStyles.Add(new RowStyle(SizeType.Percent,62));
  side.Controls.Add(CardOf("Computed section properties",props,new Padding(0,0,0,10)),0,0);right.Controls.Add(side,1,1);
  var results=CardOf("Checks (ASD flexure, shear, deflection, support connection)",checks,Padding.Empty);right.Controls.Add(results,0,2);right.SetColumnSpan(results,2);
  cleatView=new Panel{BackColor=Color.White};cleatView.Paint+=(s,e)=>{if(lastCleat==null||lastInput==null){e.Graphics.Clear(Color.White);return;}PurlinCleat.Draw(e.Graphics,new RectangleF(0,0,cleatView.Width,cleatView.Height),lastInput,lastCleat,8f);};cleatView.Resize+=(s,e)=>cleatView.Invalidate();
  side.Controls.Add(CardOf("Support connection",cleatView,new Padding(0,0,0,10)),0,1);
  /* inset grouped lists (mock-up 07) */InsetList.Table(form,c=>object.Equals(c.Tag,"inset-heading"));
  root.Controls.Add(left,0,0);root.Controls.Add(right,1,0);page.Controls.Add(root);
  live.Tick+=(s,e)=>{live.Stop();Evaluate();};FormClosed+=(s,e)=>live.Dispose();foreach(var c in Inputs.Values){c.TextChanged+=(s,e)=>Changed();var cb=c as CheckBox;if(cb!=null)cb.CheckedChanged+=(s,e)=>Changed();var co=c as ComboBox;if(co!=null)co.SelectedIndexChanged+=(s,e)=>Changed();}
  Evaluate();
 }
 void Changed(){if(Restoring)return;if(recoUse!=null&&!recoBusy&&recoUse.Text==RecoApply){recoUse.Text=RecoAsk;recoInfo.ForeColor=PowTheme.Muted;recoInfo.Text+=" (inputs changed: recommend again)";}live.Stop();live.Start();}
 /* a white card with 14 px rounded corners and no border (mock-up 07) */static void Border(Control c){c.Paint+=(s,e)=>{var g=e.Graphics;var par=c.Parent;using(var b=new SolidBrush(par==null?Back:par.BackColor))g.FillRectangle(b,c.ClientRectangle);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var path=ModernUi.Rounded(new RectangleF(0,0,c.Width-1,c.Height-1),DisplayScale.Px(14f)))using(var b=new SolidBrush(c.BackColor))g.FillPath(b,path);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.Default;};}
 static SummaryTable Table(string[] heads){var t=new SummaryTable{Columns=heads,Weights=heads.Length>2?new[]{3.2f,1.3f,1.3f,.9f,.8f}:new[]{1f,1.4f}};return t;}
 static Panel CardOf(string title,Control body,Padding margin){var card=new Panel{Dock=DockStyle.Fill,BackColor=Card,Padding=new Padding(14,40,14,12),Margin=margin};Border(card);card.Paint+=(s,e)=>{using(var f=UiScale.Semibold(10f))using(var b=new SolidBrush(PowTheme.Ink))e.Graphics.DrawString(title,f,b,12,12);};body.Dock=DockStyle.Fill;card.Controls.Add(body);return card;}
 static void Heading(TableLayoutPanel form,string text){var l=new Label{Text=text.ToUpperInvariant(),AutoSize=true,Font=UiScale.Semibold(8.5f),ForeColor=PowTheme.Teal,Margin=new Padding(0,UiScale.Section,0,UiScale.Tight),UseMnemonic=false,Tag="inset-heading"};form.Controls.Add(l);form.SetColumnSpan(l,2);}
 void Row(TableLayoutPanel form,string key,string label,Control input){var l=new Label{Text=label,AutoSize=false,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=PowTheme.Ink,Margin=new Padding(0,3,8,3),UseMnemonic=false,Height=30};input.Dock=DockStyle.Fill;input.Margin=new Padding(0,3,0,3);
  /* every field the same 30 px height on a 36 px row, so dropdowns and text boxes sit at even gaps (owner, 9 December 2026: "spacing") */
  var pick=input as ComboBox;if(pick!=null)DropdownChrome.Tall(pick,30);var box=input as TextBox;if(box!=null&&!box.Multiline){box.AutoSize=false;box.Height=30;}
  form.Controls.Add(l);form.Controls.Add(input);Inputs.Add(key,input);}
 void Text(TableLayoutPanel form,string key,string label,string value){Row(form,key,label,new TextBox{Text=value,BorderStyle=BorderStyle.FixedSingle,TextAlign=HorizontalAlignment.Right});}
 ComboBox Pick(TableLayoutPanel form,string key,string label,string[] values){var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=320,FlatStyle=FlatStyle.Flat};c.Items.AddRange(values);if(values.Length>0)c.SelectedIndex=0;Row(form,key,label,c);return c;}
 PurlinDesignInput Input(){var profile=SteelCatalog.Find(Value("Profile"));var p=PurlinProperties.Calculate(profile);return new PurlinDesignInput{Name=Value("Name"),Profile=profile,Properties=p,Support=Value("Support"),Span=Number("Span"),Spacing=Number("Spacing"),Angle=Number("Angle"),SagRods=int.Parse(Value("SagRods")),Ceiling=Value("Ceiling"),Dead=Number("Dead"),Live=Value("LiveSource")==PurlinLiveSources[1]?Number("Live"):0,LiveFromTable=Value("LiveSource")!=PurlinLiveSources[1],WindPressure=Number("WindPressure"),WindSuction=Number("WindSuction"),WindBasis=WindZone()>0?windBasis:"",Fy=Number("Fy"),E=Number("E"),AlternateIncrease=((CheckBox)Inputs["AlternateIncrease"]).Checked,ThroughFastened=((CheckBox)Inputs["ThroughFastened"]).Checked,DesignCleat=((CheckBox)Inputs["DesignCleat"]).Checked,SagRodsBraceFreeFlange=((CheckBox)Inputs["SagRodsBraceFreeFlange"]).Checked,CleatAngle=Value("CleatAngle"),CleatBolt=Value("CleatBolt")=="Automatic"?0:Num(Value("CleatBolt").TrimStart('M')),CleatBolts=Value("CleatBolts")=="Automatic"?0:(int)Num(Value("CleatBolts")),CleatLength=Value("CleatLength")=="Automatic"?0:Num(Value("CleatLength")),PurlinFu=Number("PurlinFu"),CleatFy=Number("CleatFy"),CleatFu=Number("CleatFu"),
  Connection=Value("Connection"),SupportMember=Value("SupportMember"),ChordAngle=Value("ChordAngle"),ChordGap=Number("ChordGap"),SupportWidth=Number("SupportWidth"),SupportT=Number("SupportT"),SupportFu=Number("SupportFu"),
  LapLength=Value("LapLength")=="Automatic"?0:Num(Value("LapLength")),LapBolts=Value("LapBolts")=="Automatic"?0:(int)Num(Value("LapBolts")),StockLength=Number("StockLength"),Overhang=Number("Overhang"),SagRodPurlins=Math.Max(1,(int)Math.Round(Number("SagRodPurlins"))),SagRodFu=Number("SagRodFu"),OverhangAt=Value("OverhangAt"),SpanList=Inputs["SpanList"].Text,Splices=Value("Splices"),SpliceType=Value("SpliceType")};}
 static double Num(string v){return double.Parse(v,CultureInfo.InvariantCulture);}
 Label cleatInfo,recoInfo;Button recoUse;PurlinRecommendation lastReco;bool recoBusy;const string RecoAsk="Recommend one size and spacing",RecoApply="Use the recommended size and spacing";
 /* the search runs off the window thread (every catalogue size is designed in full); a result is applied only on a second click */
 void RecoClick(){if(recoBusy)return;
  if(recoUse.Text==RecoApply&&lastReco!=null&&lastReco.Found){profiles.Text=lastReco.Profile.Name;Inputs["Spacing"].Text=lastReco.Spacing.ToString("0.###",CultureInfo.InvariantCulture);foreach(var k in new[]{"CleatAngle","CleatBolt","CleatBolts","CleatLength","LapLength","LapBolts"})Inputs[k].Text="Automatic";recoUse.Text=RecoAsk;return;}
  PurlinDesignInput input;try{input=Input();input.Validate();}catch(Exception ex){recoInfo.Text=ex.Message;recoInfo.ForeColor=Fail;return;}
  recoBusy=true;recoUse.Enabled=false;recoInfo.ForeColor=PowTheme.Muted;recoInfo.Text="Checking the catalogue sizes…";
  System.Threading.Tasks.Task.Run(()=>{try{return PurlinDesigner.Recommend(input);}catch{return null;}}).ContinueWith(t=>{if(IsDisposed)return;BeginInvoke((Action)(()=>{recoBusy=false;recoUse.Enabled=true;lastReco=t.Result;
   if(lastReco==null){recoInfo.Text="The recommendation could not be made.";recoInfo.ForeColor=Fail;return;}
   bool same=lastReco.Found&&lastReco.Profile.Name==input.Profile.Name&&Math.Abs(lastReco.Spacing-input.Spacing)<1e-9;recoInfo.Text=lastReco.Text(input.Spacing)+(same?" - in use":"");recoInfo.ForeColor=!lastReco.Found?Fail:same?Pass:PowTheme.Ink;recoUse.Text=lastReco.Found&&!same?RecoApply:RecoAsk;}));});}Panel cleatView;PurlinCleatDesign lastCleat;PurlinDesignInput lastInput;
 void Evaluate(){Func<double,string> f=v=>v.ToString("#,##0.##",CultureInfo.InvariantCulture);
  try{var p=PurlinProperties.Calculate(SteelCatalog.Find(profiles.Text));props.Clear();foreach(var row in new[]{new[]{"Area A",f(p.Area)+" mm²"},new[]{"Ix",f(p.Ix)+" mm⁴"},new[]{"Iy",f(p.Iy)+" mm⁴"},new[]{"Ixy",f(p.Ixy)+" mm⁴"},new[]{"Sx",f(p.Sx)+" mm³"},new[]{"Sy",f(p.Sy)+" mm³"}})props.Add(row);}catch(Exception ex){props.Clear();props.Add(new[]{"Section",ex.Message});}
  checks.Clear();
  try{var input=Input();var r=PurlinDesigner.Calculate(input);Action<string,string,string,double> add=(name,actual,allowed,ratio)=>checks.Add(new[]{name,actual,allowed,ratio.ToString("0.00",CultureInfo.InvariantCulture),ratio<=1?"OK":"NG"},ratio<=1?Pass:Fail);
   add("Combined flexure, basic allowable","","",r.Basic);add("Combined flexure, alternate allowable"+(input.AlternateIncrease?" (4/3)":""),"","",r.Alternate);
   add("Live load deflection",f(r.LiveDeflection)+" mm",f(r.LiveLimit)+" mm",r.LiveLimit>0?r.LiveDeflection/r.LiveLimit:0);add("Dead + live deflection",f(r.TotalDeflection)+" mm",f(r.TotalLimit)+" mm",r.TotalLimit>0?r.TotalDeflection/r.TotalLimit:0);add("Wind deflection (0.42 C&C)",f(r.WindDeflection)+" mm",f(r.WindLimit)+" mm",r.WindLimit>0?r.WindDeflection/r.WindLimit:0);
   add("Web shear at the supports (C3.2.1)",f(r.V)+" kN",f(r.Va)+" kN",r.ShearRatio);add("Bending with shear at a support (C3.3.1)","","",r.CombinedRatio);
   lastInput=input;lastCleat=r.Cleat;
   if(r.Cleat!=null){var cl=r.Cleat;foreach(var k in cl.Checks)add("Cleat: "+k.Name,f(k.Demand)+" "+k.Unit,f(k.Capacity)+" "+k.Unit,k.Ratio);
    string head=cl.Describe()+" ("+cl.Choice+")";
    cleatInfo.ForeColor=cl.Ok?Pass:Fail;cleatInfo.Text=cl.Ok?"✓ "+head:"✕ "+head+"\r\n"+string.Join("\r\n",cl.Failures.Take(4));}
   else{cleatInfo.ForeColor=PowTheme.Muted;cleatInfo.Text="Support connection not designed.";}
   if(r.Lap!=null){var lp=r.Lap;foreach(var k in lp.Checks)add((lp.Simple||lp.Plate?"Splice: ":"Lap: ")+k.Name,f(k.Demand)+" "+k.Unit,f(k.Capacity)+" "+k.Unit,k.Ratio);foreach(var pr in lp.Problems)checks.Add(new[]{(lp.Simple?"Splice: ":"Lap: ")+pr,"","","","NG"},Fail);
    foreach(var g in r.Cases.SelectMany(c=>c.Regions).Where(q=>q.Kind=="support"&&q.Lapped).OrderByDescending(q=>q.Ratio).Take(1))add("Hogging beyond the lap end / inside the lap",f(-g.M)+" kN·m","",g.Ratio);
    cleatInfo.Text+="\r\n"+(lp.Ok?"✓ ":"✕ ")+lp.Describe()+(lp.Ok?"":"\r\n"+string.Join("\r\n",lp.Failures.Take(3)));if(!lp.Ok)cleatInfo.ForeColor=Fail;}
   if(cleatView!=null)cleatView.Invalidate();
   if(lastReco!=null&&!recoBusy){bool same=lastReco.Found&&lastReco.Profile.Name==input.Profile.Name&&Math.Abs(lastReco.Spacing-input.Spacing)<1e-9;if(same){recoInfo.Text=lastReco.Text(lastReco.Spacing)+" - in use";recoInfo.ForeColor=Pass;recoUse.Text=RecoAsk;}}
   double worst=new[]{r.ShearRatio,r.CombinedRatio,r.Cleat==null?0:r.Cleat.Problems.Count>0?9.99:r.Cleat.Worst,r.Lap==null?0:r.Lap.Problems.Count>0?9.99:r.Lap.Worst,r.Basic,r.Alternate,r.LiveLimit>0?r.LiveDeflection/r.LiveLimit:0,r.TotalLimit>0?r.TotalDeflection/r.TotalLimit:0,r.WindLimit>0?r.WindDeflection/r.WindLimit:0}.Max();/* the verdict follows PurlinDesigner.Disposition: a pass only when the listed checks are within their limits AND every case's flexure
      was computed; unchecked free-flange cases read NOT VERIFIED, as in the report */
   bool within=r.WithinWorkbookChecks,ok=r.Passes;
   verdict.Text=ok?"✓  Passes the listed checks":within&&r.ShearOk&&(r.Cleat==null||r.Cleat.Ok)&&(r.Lap==null||r.Lap.Ok)?"!  NOT VERIFIED - free-flange flexure not checked":"✕  REVIEW - a listed check is exceeded";verdict.ForeColor=ok?Pass:within?Color.DarkOrange:Fail;verdictNote.Text=input.Profile.Name+"  ·  "+(input.IsLine?"purlin line, "+PurlinLaps.SpanText(input.Line().X):input.Support.ToLowerInvariant()+", "+f(input.Span)+" m")+"  ·  governing ratio "+worst.ToString("0.00",CultureInfo.InvariantCulture);verdictTip.SetToolTip(verdict,PurlinDesigner.Disposition(r));}
  catch(Exception ex){verdict.Text="Enter the inputs";verdict.ForeColor=PowTheme.Muted;verdictNote.Text=ex.Message;if(cleatInfo!=null){cleatInfo.ForeColor=Fail;cleatInfo.Text=ex.Message;}lastCleat=null;if(cleatView!=null)cleatView.Invalidate();}}
 protected override void AfterRestore(){if(throughMissing){throughMissing=false;((CheckBox)Inputs["ThroughFastened"]).Checked=true;}if(liveMissing){liveMissing=false;Inputs["LiveSource"].Text=PurlinLiveSources[1];/* older sheets: their typed Lr */}if(spliceMissing){spliceMissing=false;Inputs["SpliceType"].Text=PurlinDesignInput.SpliceTypes[0];/* sheets saved before the splice type choice keep their laps / sleeves */}ApplyWindLink();Evaluate();}
 /* ThroughFastened was added on 1 December 2026: older purlin sheets open with it checked (the default), not with the value left on screen */
 protected override bool OptionalSavedInput(string key){return key=="ThroughFastened"||key=="LiveSource"||key=="DesignCleat"||key.StartsWith("Cleat")||key=="PurlinFu"||key=="Connection"||key.StartsWith("Support")&&key!="Support"||key.StartsWith("Chord")||key.StartsWith("Lap")||key=="StockLength"||key=="SagRodsBraceFreeFlange"||key.StartsWith("Overhang")||key=="SpanList"||key=="SagRodPurlins"||key=="SagRodFu"||key=="Splices"||key=="SpliceType";}
 bool throughMissing;protected override void ReadAdditionalState(System.Xml.XmlElement root){throughMissing=root.SelectSingleNode("Input[@key='ThroughFastened']")==null;liveMissing=root.SelectSingleNode("Input[@key='LiveSource']")==null;spliceMissing=root.SelectSingleNode("Input[@key='SpliceType']")==null;}bool liveMissing,spliceMissing;
 readonly ToolTip verdictTip=new ToolTip();
 /* the on-screen verdict text (for tests) */
 internal string VerdictText{get{return verdict.Text;}}
 /* files saved before v6.0.13 kept a Section properties tab */
 protected override bool RetiredInput(string key){return new[]{"Verified","Ix","Iy","Ixy","Sx","Sy"}.Contains(key);}
 protected override string BuildReport(){var input=Input();return PurlinDesigner.Report(input,PurlinDesigner.Calculate(input));}
 /* the illustrated report: section, load resolution, moment diagrams, utilisation, then the complete calculation */
 protected override CalculationDocument BuildDocument(){var input=Input();return PurlinReport.Build(input,PurlinDesigner.Calculate(input));}
}
}

namespace BeamScheduleFormatter {
/* a small read-only table drawn by hand (results and properties summaries of the design sheets): header in muted capitals,
   hairline row dividers, numbers right-aligned, the last column may carry a status colour */
sealed class SummaryTable:ScrollableControl {
 /* v16.8.4 (owner: "ayusin mo lahat"; Purlin checks cut to "ACT..." / "R..." and the last rows hidden): the value columns take the width of their
    longest text, the first column wraps in what is left, and the rows scroll when they do not fit the card */
 public string[] Columns=new string[0];public float[] Weights;readonly System.Collections.Generic.List<string[]> rows=new System.Collections.Generic.List<string[]>();readonly System.Collections.Generic.List<Color> status=new System.Collections.Generic.List<Color>();
 public SummaryTable(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;Font=ReportPaperScope.MakeFont(9.5f);AutoScroll=true;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);}
 public void Clear(){rows.Clear();status.Clear();Relayout();}
 public void Add(string[] row,Color? last=null){rows.Add(row);status.Add(last??Color.Empty);Relayout();}
 internal int Count{get{return rows.Count;}}internal string Cell(int r,int c){return rows[r][c];}
 const TextFormatFlags Wrap=TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl;
 const TextFormatFlags One=TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix;
 protected override void OnResize(EventArgs e){base.OnResize(e);Relayout();}
 protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);Relayout();}
 int View{get{return Math.Max(1,ClientSize.Width);}}
 /* v16.8.5 (owner: "itsura ng buttons, scroll, tables"; the CI screenshot still showed "7.13" / ".85 mm" cut in a narrow card): a value column is
    never narrower than its values, headers wrap word by word instead of "ACT...", the first column keeps at least 90 px, and a table wider than
    its card scrolls sideways instead of cutting the numbers */
 static readonly char[] Space={' '};
 float[] Edges(Graphics g,Font head,Font bold){int n=Columns.Length;var xs=new float[n+1];int width=View;
  if(n<=2){var w=Weights??Enumerable.Repeat(1f,n).ToArray();float total=w.Sum();for(int i=0;i<n;i++)xs[i+1]=xs[i]+width*w[i]/total;return xs;}
  var need=new float[n];for(int i=1;i<n;i++){float m=0;foreach(var word in Columns[i].ToUpperInvariant().Split(Space,StringSplitOptions.RemoveEmptyEntries))m=Math.Max(m,TextRenderer.MeasureText(g,word,head,Size.Empty,One).Width);
   foreach(var r in rows)if(i<r.Length&&!string.IsNullOrEmpty(r[i]))m=Math.Max(m,TextRenderer.MeasureText(g,r[i],i==n-1?bold:Font,Size.Empty,One).Width);need[i]=m+14;}
  float rest=need.Skip(1).Sum(),min=Math.Max(90f,width*.3f);need[0]=Math.Max(min,width-rest);
  for(int i=0;i<n;i++)xs[i+1]=xs[i]+need[i];return xs;}
 const TextFormatFlags HeadWrap=TextFormatFlags.WordBreak|TextFormatFlags.Bottom|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl;
 TextFormatFlags HeadAlign(int i,int n){return HeadWrap|(i>0&&n>2&&i<n-1?TextFormatFlags.Right:TextFormatFlags.Left);}
 int[] Heights(Graphics g,float[] xs,Font head,out int headH){int baseH=Math.Max(DisplayScale.Px(44),Font.Height+16);/* Apple HIG 44 pt rows, v16.8.6 (owner: "huwag gawin compact") */headH=baseH;
  for(int i=0;i<Columns.Length;i++){int w=Math.Max(10,(int)(xs[i+1]-xs[i])-12);headH=Math.Max(headH,TextRenderer.MeasureText(g,Columns[i].ToUpperInvariant(),head,new Size(w,0),HeadWrap).Height+12);}
  var hs=new int[rows.Count];
  for(int r=0;r<rows.Count;r++){int h=baseH;string c0=rows[r].Length>0?rows[r][0]??"":"";int w0=Math.Max(10,(int)(xs[1]-xs[0])-12);int t=TextRenderer.MeasureText(g,c0,Font,new Size(w0,0),Wrap).Height+10;hs[r]=Math.Max(h,t);}return hs;}
 void Relayout(){if(!IsHandleCreated||Columns.Length==0){Invalidate();return;}
  using(var g=CreateGraphics())using(var head=UiScale.Semibold(8.5f))using(var bold=new Font(Font,FontStyle.Bold)){var xs=Edges(g,head,bold);int headH;var hs=Heights(g,xs,head,out headH);int total=headH+hs.Sum();
   int wide=(int)Math.Ceiling(xs[xs.Length-1]);var size=new Size(wide>View+1?wide:0,total);if(AutoScrollMinSize!=size)AutoScrollMinSize=size;}Invalidate();}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Relayout();}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.Clear(BackColor);int n=Columns.Length;if(n==0)return;int dy=AutoScrollPosition.Y,dx=AutoScrollPosition.X;
  using(var head=UiScale.Semibold(8.5f))using(var bold=new Font(Font,FontStyle.Bold))using(var line=new Pen(DesktopAppearance.Palette.Line)){
   var xs=Edges(g,head,bold);int headH;var hs=Heights(g,xs,head,out headH);int y=dy;int right=Math.Max(View,(int)xs[n]+dx);
   for(int r=0;r<rows.Count;r++){y=dy+headH+hs.Take(r).Sum();int rowH=hs[r];if(y+rowH<0||y>ClientSize.Height)continue;
    for(int i=0;i<n&&i<rows[r].Length;i++){bool st=i==n-1&&status[r]!=Color.Empty;var cell=new Rectangle((int)xs[i]+dx+6,y,Math.Max(1,(int)(xs[i+1]-xs[i])-12),rowH);
     TextRenderer.DrawText(g,rows[r][i]??"",st?bold:Font,cell,st?status[r]:PowTheme.Ink,i==0?Wrap:(i>0&&n>2&&i<n-1?TextFormatFlags.Right:TextFormatFlags.Left)|One);}
    /* iOS list separators: inset 16 px at the left */g.DrawLine(line,DisplayScale.Px(16),y+rowH-1,right,y+rowH-1);}
   /* the header stays at the top while the rows scroll under it */
   using(var b=new SolidBrush(BackColor))g.FillRectangle(b,0,0,right,headH);
   for(int i=0;i<n;i++)TextRenderer.DrawText(g,Columns[i].ToUpperInvariant(),head,new Rectangle((int)xs[i]+dx+6,0,Math.Max(1,(int)(xs[i+1]-xs[i])-12),headH-6),PowTheme.Muted,HeadAlign(i,n));
   g.DrawLine(line,0,headH-1,right,headH-1);}}
 protected override void OnScroll(ScrollEventArgs se){base.OnScroll(se);Invalidate();}
 protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);Invalidate();}
}
}
