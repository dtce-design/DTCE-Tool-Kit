using System;using System.Drawing;using System.Linq;using System.Windows.Forms;using System.Collections.Generic;
namespace BeamScheduleFormatter {
class LauncherForm:Form {
 TitleBar titleBar;
  Form formatter,slabFormatter,columnFormatter,footingFormatter,lengths,project,works,cutting,powWorkbook,beamOffsets,structuralReport;
 #if ADMIN_APP
 Form generator;
 #endif
 readonly Panel home=new Panel{Dock=DockStyle.Fill},groupHost=new Panel{Dock=DockStyle.Fill,Visible=false},groupContent=new Panel{Dock=DockStyle.Fill};
 readonly Label groupTitle=new NavTitle{Padding=new Padding(18,8,0,0),Font=ReportPaperScope.MakeFont(UiScale.Heading,FontStyle.Bold)};
 readonly TabControl formatterTabs=new NavigationTabs{Dock=DockStyle.Fill},designTabs=new NavigationTabs{Dock=DockStyle.Fill};/* owner (26 November 2026, "Put Windload and Earthquake in a new main tab Design Loads including Load Combinations as sub tab") */readonly TabControl loadTabs=new NavigationTabs{Dock=DockStyle.Fill};/* owner (29 November 2026, "sa design sheets maglagay ng bagong tab Foundations, tapos ilipat yung strap foundation dito"): Strap Foundation and Pile Capacity as sub tabs of Foundations */readonly TabControl foundationTabs=new NavigationTabs{Dock=DockStyle.Fill};/* owner (1 December 2026, "truss support at truss connection pagsamahin na lang sa isang main tab"): Truss Connections and Truss Support on RC as sub tabs of Trusses */readonly TabControl trussTabs=new NavigationTabs{Dock=DockStyle.Fill};internal const string TrussGroup="Trusses";static readonly string[] TrussSheets={"Truss Connections","Truss Support on RC"};internal const string Foundations="Foundations";static readonly string[] FoundationSheets={"Strap Foundation","Pile Capacity"};internal const string DesignLoads="Design Loads";static readonly string[] LoadSheets={"Dead Loads (NSCP 2015)","Live Loads (NSCP 2015)","Wind Load (NSCP 2015)","Earthquake Load & RSA Curve Builder","Load Combinations (NSCP 2015)"};readonly Dictionary<string,Form> designModules=new Dictionary<string,Form>();readonly Dictionary<string,Action> designLoaders=new Dictionary<string,Action>();bool loadingDesign,loadingFormatter;readonly Dictionary<string,Action> formatterLoaders=new Dictionary<string,Action>();
 public LauncherForm(){AppBrand.Apply(this);Text="DTCE Tool Kit v"+Engine.Version;/* owner (19 November 2026, "mas compact na window sa startup 2 columns lang") */ClientSize=new Size(780,580);/* owner (20 November 2026, "alisin ang scroll, ifix ang size ng buttons, at window saka iadjust yung window if may additional workspace"): fixed window and card sizes, no maximize; the height follows the number of workspaces */Font=ReportPaperScope.MakeFont(UiScale.Body);StartPosition=FormStartPosition.CenterScreen;Controls.Add(home);Controls.Add(groupHost);
  /* the Workspaces home as in the iOS mock-up 01 (owner, 11 December 2026: "Gayahin yung mockup to the dot"; supersedes the hero, the icon row and the
     cards of 19 November - 8 December): a navigation header with the project commands as blue links, the open project as a card, the workspaces as
     inset grouped lists (ESTIMATE, DESIGN, DRAWINGS, ACCESS) and a footer with the data folder and the version. The window height follows the lists,
     never a scroll bar. */
  home.Padding=Padding.Empty;var dashboard=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};home.Controls.Add(dashboard);
  var homeTitle=new NavTitle{Text="Workspaces",Subtitle=/* the title bar already says DTCE Tool Kit (owner, 13 December 2026: "Admin edi..." cut) */""+
   #if ADMIN_APP
   "Admin edition"
   #else
   "User edition"
   #endif
   };
  var bar=new HeaderBar{Dock=DockStyle.Top,Height=HeaderBar.Tall,Padding=new Padding(24,0,12,0),BackColor=DesktopAppearance.Palette.Chrome,Tag="appearance-header"};
  homeTitle.Dock=DockStyle.Left;homeTitle.Font=UiScale.Semibold(UiScale.Heading,FontStyle.Bold);homeTitle.ForeColor=PowTheme.Ink;homeTitle.Tag="appearance-header-title";
  var links=new FlowLayoutPanel{Dock=DockStyle.Right,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=Padding.Empty,Padding=new Padding(0,(HeaderBar.Tall-PremiumControls.CommandHeight)/2,0,0)};
  var openSaved=new Button{Text="Open project",AccessibleName="Open project…  (Ctrl+O)"};openSaved.Click+=(sender,args)=>OpenSavedProject();ProjectFileMenu.OpenHandler=o=>{if(!IsDisposed)OpenSavedProject();};
  var saveAll=new Button{Text="Save project",AccessibleName="Save project  (Ctrl+S)"};saveAll.Click+=async(sender,args)=>{string msg=await ProjectSave.SaveAll(this);if(msg!="")SaveToast.Show(this,msg,!msg.Contains("Not saved"));};
  var saveAsBtn=new Button{Text="Save as",AccessibleName="Save project as…  (Ctrl+Shift+S)"};saveAsBtn.Click+=(sender,args)=>ProjectFileMenu.SaveAs(this);
  var details=new Button{Text="Project details",AccessibleName="Project details"};details.Click+=async(sender,args)=>{string msg=await ProjectSave.DetailsAndFile(this);if(msg!="")SaveToast.Show(this,msg,!msg.Contains("not saved")&&!msg.Contains("Not saved"));};
  var preferences=new Button{Text="Settings",AccessibleName="Workspace settings"};preferences.Click+=(sender,args)=>DesktopAppearance.ShowSettings(this);
  var linkTips=new ToolTip();
  foreach(var it in new[]{new object[]{openSaved,"open"},new object[]{saveAll,"download"},new object[]{saveAsBtn,"saveas"},new object[]{details,"info"},new object[]{preferences,"settings"}}){var bt=(Button)it[0];bt.Tag="link";bt.Image=WorkspaceIcons.Make((string)it[1],DesktopAppearance.Palette.Link,16);bt.Margin=new Padding(0,0,4,0);linkTips.SetToolTip(bt,bt.AccessibleName);links.Controls.Add(bt);}
  bar.Controls.Add(homeTitle);bar.Controls.Add(links);
  /* the title never runs under the project commands (owner's Workspaces screenshot, 12 December 2026: "Open project" cut at its left): it gets
     only the room left of the commands, and the commands stay in front */
  links.BringToFront();links.SizeChanged+=(s1,e1)=>homeTitle.Fit();
  var body=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=DesktopAppearance.Palette.Background};
  var foot=new HomeFooter{Dock=DockStyle.Bottom,Height=30};
  dashboard.Controls.Add(body);dashboard.Controls.Add(foot);dashboard.Controls.Add(bar);
  var projectCard=new ProjectCard();body.Controls.Add(projectCard);
  var cardTimer=new Timer{Interval=1500};cardTimer.Tick+=(s0,e0)=>{if(Visible)projectCard.Poll();};cardTimer.Start();FormClosed+=(s0,e0)=>cardTimer.Dispose();
  var groups=new List<KeyValuePair<ListCaption,WorkspaceList>>();
  Func<string,WorkspaceList> group=name=>{var cap=new ListCaption(name);var list=new WorkspaceList();body.Controls.Add(cap);body.Controls.Add(list);groups.Add(new KeyValuePair<ListCaption,WorkspaceList>(cap,list));return list;};
  Action<WorkspaceList,string,string,string,Color,Action> item=(list,t,s,glyph,tint,open)=>list.Items.Add(new HomeItem{Title=t,Sub=s,Glyph=glyph,Tint=tint,Open=open});
  bool dark=DesktopAppearance.Palette.Dark;
  var estimate=group("Estimate");var design=group("Design");var drawings=group("Drawings");var access=group("Access");
  item(estimate,"Bill of Quantities","Quantities from schedules and drawings, linked workbook","grid",dark?Color.FromArgb(10,132,255):Color.FromArgb(0,122,255),()=>UseTool(ref works,()=>{var f=new ProgramOfWorksForm();ProgramOfWorksForm.Live=new WeakReference(f);GridFormulas.AttachAll(f);return f;},"Bill of Quantities",null,2));
  /* owner (20 November 2026, "gawin yung POW as separate worksheet walang password or code access"): opens without an access code */
  item(estimate,"Program of Works (POW)","POW Studio: DUPA, Detailed, ABC and BOQ","calc",dark?Color.FromArgb(48,209,88):Color.FromArgb(52,199,89),()=>{try{if(powWorkbook==null||powWorkbook.IsDisposed)powWorkbook=new PowWorkbookForm();ShowTool(powWorkbook,"Program of Works (POW)",null);}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}});
  item(estimate,"Bar Bending Schedule","Cut lengths, shapes, splices and weights","lines",dark?Color.FromArgb(255,159,10):Color.FromArgb(255,149,0),()=>UseTool(ref cutting,()=>new CuttingListForm(),"Bar Bending Schedule",null,ProgramAccess.BarBendingSchedule));
  item(design,"Design Sheets","Loads, beams, foundations, rebar, purlins, trusses, stairs","ruler",dark?Color.FromArgb(255,69,58):Color.FromArgb(255,59,48),ShowDesignSheets);
  /* STAAD workspace: Beam Offsets and Floor Diaphragm on one .std (owner, 29 November 2026) - Beam Deflection Check access */
  item(design,"STAAD","Beam offsets and floor diaphragm","cube",dark?Color.FromArgb(191,90,242):Color.FromArgb(175,82,222),()=>UseTool(ref beamOffsets,()=>new StaadToolsForm(),"STAAD",null,ProgramAccess.BeamDeflection));
  /* Structural Report workspace (owner, 30 November 2026) - Beam Deflection Check access like the STAAD workspace */
  item(design,"Structural Report","Column, beam, slab and foundation reports from RCDC","chart",dark?Color.FromArgb(64,200,224):Color.FromArgb(48,176,199),()=>UseTool(ref structuralReport,()=>new StructuralReportForm(),"Structural Report",null,ProgramAccess.BeamDeflection));
  item(drawings,"Formatters","Beam, slab, column and foundation schedules from DXF","doc",dark?Color.FromArgb(100,210,255):Color.FromArgb(90,200,250),ShowFormatters);
  #if !ADMIN_APP
  item(access,"Access Code","Request or enter your access code","key",dark?Color.FromArgb(255,214,10):Color.FromArgb(255,204,0),EnterAccessCode);access.Items[0].Value=()=>AccessCodes.Granted?"Active":"View only";
  #endif
  #if ADMIN_APP
  item(access,"Access Code Generator","Program access and activation codes","key",dark?Color.FromArgb(255,214,10):Color.FromArgb(255,204,0),()=>UseTool(ref generator,()=>new CodeGeneratorForm(),"Access Code Generator",null,8));
  #endif
  /* two columns side by side (ESTIMATE | DESIGN, DRAWINGS | ACCESS), one column when the window is narrow; the window height follows */
  bool fitting=false;
  Action layoutHome=()=>{if(fitting||body.ClientSize.Width<10)return;fitting=true;try{int pad=DisplayScale.Px(24),gap=DisplayScale.Px(16),w=body.ClientSize.Width-2*pad;int y=DisplayScale.Px(16);
    projectCard.Bounds=new Rectangle(pad,y,w,ProjectCard.Tall);y+=ProjectCard.Tall+DisplayScale.Px(8);
    bool two=w>=DisplayScale.Px(640);int colW=two?(w-gap)/2:w;
    for(int i=0;i<groups.Count;i+=two?2:1){int rowBottom=y;for(int j=0;j<(two?2:1)&&i+j<groups.Count;j++){var gp=groups[i+j];int x=pad+j*(colW+gap);gp.Key.Bounds=new Rectangle(x,y,colW,ListCaption.Tall);gp.Value.Bounds=new Rectangle(x,y+ListCaption.Tall,colW,gp.Value.Needed);rowBottom=Math.Max(rowBottom,y+ListCaption.Tall+gp.Value.Needed);}y=rowBottom+DisplayScale.Px(8);}
    int needed=(titleBar!=null?titleBar.Height:0)+bar.Height+y+DisplayScale.Px(16)+foot.Height;
    if(WindowState==FormWindowState.Normal&&ClientSize.Height!=needed){var area=Screen.FromControl(this).WorkingArea;int chrome=Height-ClientSize.Height;ClientSize=new Size(ClientSize.Width,Math.Min(needed,area.Height-chrome));}}finally{fitting=false;}};
  ClientSize=new Size(900,ClientSize.Height);MinimumSize=new Size(Width-ClientSize.Width+560,0);titleBar=TitleChrome.Attach(this);body.Resize+=(sender,args)=>layoutHome();layoutHome();
  var header=PremiumControls.WorkspaceHeader(groupTitle,ShowStart);groupHost.Controls.Add(groupContent);groupHost.Controls.Add(header);
  AddFormatterEntry("Beam Formatter",()=>UseTool(ref formatter,CreateBeam,"Beam Formatter",formatterTabs,1));AddFormatterEntry("Slab Formatter",()=>UseTool(ref slabFormatter,()=>new SlabFormatterForm(),"Slab Formatter",formatterTabs,ProgramAccess.SlabFormatter));AddFormatterEntry("Column Formatter",()=>UseTool(ref columnFormatter,()=>new ColumnFormatterForm(),"Column Formatter",formatterTabs,ProgramAccess.SlabFormatter));AddFormatterEntry("Foundation Formatter",()=>UseTool(ref footingFormatter,()=>new FootingFormatterForm(),"Foundation Formatter",formatterTabs,ProgramAccess.SlabFormatter));AddDesignEntry("Splice, Development & Hooks",()=>UseTool(ref lengths,()=>new RebarLengthForm(),"Splice, Development & Hooks",designTabs,4));AddDesignEntry("Purlin Design",()=>OpenDesign("Purlin Design",()=>new PurlinDesignForm()));AddTrussGroup();AddLoadsGroup();/* the Beam Deflection Check sheet is gone (owner, 3 December 2026: "alisin mo na din yung design sheet for deflection tapos sa design ng beam staad isama mo na yan deflection check"): Beam Design (STAAD) carries the check *//* owner, 2 December 2026: beam design from the STAAD forces */AddDesignEntry("Beam Design (STAAD)",()=>OpenDesign("Beam Design (STAAD)",()=>new BeamDesignForm()));AddDesignEntry("Staircase Design",()=>OpenDesign("Staircase Design",()=>new StaircaseForm()));AddFoundationsGroup();/* NSCP 2015 response spectrum for STAAD; uses the Wind Load (NSCP 2015) access */
  /* the tab groups live in their own workspace windows (19 November 2026) */formatterTabs.SelectedIndexChanged+=(s,e)=>{if(!loadingFormatter&&formatterTabs.FindForm() is WorkspaceWindow)LoadSelectedFormatter();};
  designTabs.SelectedIndexChanged+=(s,e)=>{if(!loadingDesign&&designTabs.FindForm() is WorkspaceWindow)LoadSelectedDesign();};
  foundationTabs.SelectedIndexChanged+=(s,e)=>{if(!loadingDesign&&designTabs.FindForm() is WorkspaceWindow&&designTabs.SelectedTab!=null&&designTabs.SelectedTab.Text==Foundations)LoadSelectedDesign();};
  trussTabs.SelectedIndexChanged+=(s,e)=>{if(!loadingDesign&&designTabs.FindForm() is WorkspaceWindow&&designTabs.SelectedTab!=null&&designTabs.SelectedTab.Text==TrussGroup)LoadSelectedDesign();};
  loadTabs.SelectedIndexChanged+=(s,e)=>{if(!loadingDesign&&designTabs.FindForm() is WorkspaceWindow&&designTabs.SelectedTab!=null&&designTabs.SelectedTab.Text==DesignLoads)LoadSelectedDesign();};
  FormClosing+=(s,e)=>{/* unsaved workspaces: save them in the project file first */if(!ProjectSave.ConfirmClose(this)){e.Cancel=true;return;}var children=new[]{formatter,slabFormatter,columnFormatter,footingFormatter,lengths,project,works,beamOffsets,structuralReport}.Concat(designModules.Values).Where(f=>f!=null&&!f.IsDisposed).Distinct().ToList();
   #if ADMIN_APP
   if(generator!=null&&!generator.IsDisposed)children.Add(generator);
   #endif
   foreach(var child in children){child.Close();if(!child.IsDisposed){e.Cancel=true;return;}}
   foreach(var window in windows.Values.Where(w=>!w.IsDisposed).ToList()){window.Release();window.Close();}
  };DesktopAppearance.Attach(this);new StoreUpdateMonitor(this);ShowStart();Action<ProjectInformation,List<ProjectFile>> openFiles=(p,files)=>{if(!IsDisposed)BeginInvoke(new Action(()=>OpenProjectFiles(files)));};ProjectFiles.OpenRequested+=openFiles;ProjectSwitch.Leaving=LeaveProject;FormClosed+=(s,e)=>ProjectFiles.OpenRequested-=openFiles;
 }
 Form CreateBeam(){var form=new MainForm();
  #if !ADMIN_APP
  var renewal=new AccessRenewal(form);form.FormClosed+=(s,e)=>renewal.Dispose();
  #endif
  return form;
 }
 /* the other workspaces open only after the project information is complete (owner, 19 November 2026: "di pwede mag proceed if
    di nafill up") */
 /* a saved Bill of Quantities file holds the project information: it becomes the current project, the Bill of Quantities opens with
    the file, and Save / Ctrl+S write back to the same file */
 internal static ProjectInformation ProjectInFile(string path){var snapshot=PowProjectFileWriter.Read(path,true);return PowProjectInformation.Read(snapshot.Document.DocumentElement);}
 /* the project shortcuts on the Workspaces window too (owner, 2 December 2026) */
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData==(Keys.Control|Keys.S)){SaveAllHere();return true;}if(keyData==(Keys.Control|Keys.Shift|Keys.S)){ProjectFileMenu.SaveAs(this);return true;}if(keyData==(Keys.Control|Keys.O)){OpenSavedProject();return true;}return base.ProcessCmdKey(ref msg,keyData);}
 async void SaveAllHere(){string msg=await ProjectSave.SaveAll(this);if(msg!="")SaveToast.Show(this,msg,!msg.Contains("Not saved"));}
 void OpenSavedProject(){string path;using(var dialog=new OpenFileDialog{Title="Open project",Filter="DTCE project (*.dtce)|*.dtce|Older Bill of Quantities file (*.boq.xml, *.pow.xml)|*.boq.xml;*.pow.xml|All files|*.*"}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;path=dialog.FileName;}
  if(ProjectPackage.IsProjectFile(path)){OpenProjectFiles(new List<ProjectFile>{new ProjectFile{Kind="project",Path=path}});return;}
  try{var info=ProjectInFile(path);
   if(info==null||!info.Complete){AppMessage.Show(this,"This file has no complete project information. Enter the project details, then open the file again or use Open in the Bill of Quantities.","Open saved project",MessageBoxButtons.OK,MessageBoxIcon.Information);ProjectSave.AskDetails(this);return;}
   if(!ProjectSwitch.Leave(null,info))return;
   ProjectInfoStore.Save(info.Name,info.Location,info.Office,info.OfficeAddress,info.DatePrepared??"",PowProjectInformation.FiscalYearFor(info),PowProjectInformation.AbcFor(info));
   UseTool(ref works,()=>{var f=new ProgramOfWorksForm();ProgramOfWorksForm.Live=new WeakReference(f);GridFormulas.AttachAll(f);return f;},"Bill of Quantities",null,2);
   var boq=works as ProgramOfWorksForm;if(boq!=null&&!boq.IsDisposed)boq.OpenPath(path);/* and the project's other saved files */OpenProjectFiles(ProjectFiles.Of(info).Where(x=>x.Exists&&x.Kind!="boq").ToList());}
  catch(Exception ex){AppMessage.Show(this,ex.Message,"Open saved project",MessageBoxButtons.OK,MessageBoxIcon.Information);}}
 /* the files saved for a project, opened when it is chosen in Project Information */
 static readonly Dictionary<string,string> SheetTitles=new Dictionary<string,string>{{"loads","Load Combinations (NSCP 2015)"},{"Wind-Design","Wind Load (NSCP 2015)"},{"RSA-Curve","Earthquake Load & RSA Curve Builder"},{"Load-Combinations","Load Combinations (NSCP 2015)"},{"Live-Loads","Live Loads (NSCP 2015)"},{"Dead-Loads","Dead Loads (NSCP 2015)"},{"Purlin-Design","Purlin Design"},{"Truss-Connections","Truss Connections"},{"Beam-Deflection","Beam Deflection Check"},{"Beam-Design","Beam Design (STAAD)"},{"Staircase-Design","Staircase Design"},{"Strap-Footing","Strap Foundation"},{"Pile-Capacity","Pile Capacity"},{"Pile-Cap","Pile Cap Design"},{"Truss-Support","Truss Support on RC"}};
 void OpenProjectFiles(List<ProjectFile> files){var failed=new List<string>();/* the project file holds every workspace: open it instead of loose files */var package=files.FirstOrDefault(x=>x.Kind=="project"&&x.Exists);if(package!=null){try{var pinfo=ProjectPackage.ReadInfo(package.Path);if(pinfo!=null&&!ProjectSwitch.Leave(null,pinfo))return;files=ProjectPackage.Open(package.Path);}catch(Exception ex){AppMessage.Show(this,ex.Message,"Open project",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}}else if(files.Any(x=>x.Kind=="project"))files=files.Where(x=>x.Kind!="project").ToList();
  openingFiles=true;try{foreach(var f in files.OrderBy(x=>x.Kind=="boq"?0:x.Kind=="pow"?1:2)){try{
    if(f.Kind=="boq"){UseTool(ref works,()=>{var w=new ProgramOfWorksForm();ProgramOfWorksForm.Live=new WeakReference(w);GridFormulas.AttachAll(w);return w;},"Bill of Quantities",null,2);var boq=works as ProgramOfWorksForm;if(boq!=null&&!boq.IsDisposed)boq.OpenPath(f.Path);}
    else if(f.Kind=="pow"){if(powWorkbook==null||powWorkbook.IsDisposed)powWorkbook=new PowWorkbookForm();ShowTool(powWorkbook,"Program of Works (POW)",null);((PowWorkbookForm)powWorkbook).OpenProjectFile(f.Path);}
    else if(f.Kind=="bbs"){UseTool(ref cutting,()=>new CuttingListForm(),"Bar Bending Schedule",null,ProgramAccess.BarBendingSchedule);var bbs=cutting as CuttingListForm;if(bbs!=null&&!bbs.IsDisposed)bbs.OpenFile(f.Path);}
    else if(f.Kind=="lengths"){Action open;if(!designLoaders.TryGetValue("Splice, Development & Hooks",out open))continue;ShowDesignSheets();open();var rl=lengths as RebarLengthForm;if(rl!=null&&!rl.IsDisposed)rl.OpenFile(f.Path);}
    else if(f.Kind=="staad"){UseTool(ref beamOffsets,()=>new StaadToolsForm(),"STAAD",null,ProgramAccess.BeamDeflection);var st=beamOffsets as StaadToolsForm;if(st!=null&&!st.IsDisposed&&!ViewOnly.IsLocked(st))st.OpenFile(f.Path);}
    else if(f.Kind=="structural"){UseTool(ref structuralReport,()=>new StructuralReportForm(),"Structural Report",null,ProgramAccess.BeamDeflection);var sr=structuralReport as StructuralReportForm;if(sr!=null&&!sr.IsDisposed&&!ViewOnly.IsLocked(sr))sr.OpenFile(f.Path);}
    else if(f.Kind.StartsWith("design:")){string title;if(!SheetTitles.TryGetValue(f.Kind.Substring(7),out title))continue;Action open;if(!designLoaders.TryGetValue(title,out open))continue;
     ShowDesignSheets();open();Form form;var sheet=designModules.TryGetValue(title,out form)?form as DesignSheetForm:null;if(sheet!=null&&!sheet.IsDisposed)sheet.OpenFile(f.Path);}}
   catch(Exception ex){failed.Add("• "+f.Label.Replace("Design sheet ","")+" - "+ex.Message.Split(new[]{". "},StringSplitOptions.None)[0].TrimEnd('.'));}}}finally{openingFiles=false;}
  if(failed.Count>0)/* short (owner, 1 December 2026: "ang haba naman ng wording anhirap basahin") */AppMessage.Show(this,"Not opened:\r\n"+string.Join("\r\n",failed),"Project files",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 bool ProjectReady(){return true;}
 /* full use, view only (User edition without access for that app: tabs and scrolling only), or not at all */
 enum Use{None,Full,View}
 /* the Access Code card: copy the request for the owner, paste the code; apps opened view only before are reopened usable */
 void EnterAccessCode(){using(var login=new LoginForm())if(login.ShowDialog(this)==DialogResult.OK){ViewOnly.LoginDeclined=false;int n=ViewOnly.UnlockAllowed();AppMessage.Show(this,"Access code accepted. Apps included in the code can now be used"+(n>0?"; "+n+" open app"+(n>1?"s are":" is")+" unlocked - no need to close "+(n>1?"them":"it"):"")+".","Access code");}}
 Use Authorize(int app){if(!AccessCodes.CanUseFormatter&&!(ViewOnly.Supported&&ViewOnly.LoginDeclined)){using(var login=new LoginForm())if(login.ShowDialog(this)!=DialogResult.OK){if(!ViewOnly.Supported)return Use.None;ViewOnly.LoginDeclined=true;return Use.View;}}
  if(!AccessCodes.CanUseApp(app)){if(ViewOnly.Supported)return Use.View;AppMessage.Show(this,"This workspace is not included in your approved access.","App access");return Use.None;}return Use.Full;}
 /* a view-only copy is replaced once the access code allows the app, and a usable copy once access is gone */
 static Form Fresh(Form form,Use use,Func<Form> create){if(form!=null&&!form.IsDisposed&&ViewOnly.IsLocked(form)!=(use==Use.View)){form.Dispose();form=null;}if(form==null||form.IsDisposed)form=use==Use.View?ViewOnly.Create(create):create();return form;}
 /* a workspace opened again while the project file is open takes its saved part from the project (owner, 1 December 2026: "bakit kapag
    clinose ko yung workspace while still active or open yung file sa buong app, nawawala"): before, it came back empty and the next Save
    project wrote the empty workspace over the saved part. Once per window; the project's files being opened load their own parts. */
 readonly HashSet<Form> restored=new HashSet<Form>();bool openingFiles;
 void RestoreSaved(Form form){if(form==null||form.IsDisposed||!restored.Add(form))return;form.Disposed+=(s,e)=>restored.Remove((Form)s);if(openingFiles||ViewOnly.IsLocked(form))return;
  var w=form as IProjectWorkspace;if(w==null||form is PowWorkbookForm)return;string path;try{path=ProjectPackage.PathIfOpen(w.ProjectKind);}catch(Exception){return;}if(path==null||!System.IO.File.Exists(path))return;
  try{var boq=form as ProgramOfWorksForm;if(boq!=null){boq.OpenPath(path);return;}var bbs=form as CuttingListForm;if(bbs!=null){bbs.OpenFile(path);return;}
   var rl=form as RebarLengthForm;if(rl!=null){rl.OpenFile(path);return;}var st=form as StaadToolsForm;if(st!=null){st.OpenFile(path);return;}var sr=form as StructuralReportForm;if(sr!=null){sr.OpenFile(path);return;}var sheet=form as DesignSheetForm;if(sheet!=null)sheet.OpenFromProject(path);}
  catch(Exception ex){AppMessage.Show(this,w.WorkspaceName+": the saved part of the project could not be opened. "+ex.Message,"Open project",MessageBoxButtons.OK,MessageBoxIcon.Information);}}
 /* the open workspaces belong to the last project: save them if wanted, then close them (owner, 29 November 2026: "pero new project kagad nang may values") */
 bool LeaveProject(Control keep){if(IsDisposed)return true;if(!ProjectSave.ConfirmClose(this))return false;var keepWin=keep==null?null:keep.FindForm();while(keepWin!=null&&!keepWin.TopLevel&&keepWin.Parent!=null)keepWin=keepWin.Parent.FindForm();
  foreach(var w in Application.OpenForms.OfType<WorkspaceWindow>().ToList())if(w!=keepWin&&!w.IsDisposed){var keepInside=keep!=null&&keep.FindForm()!=null&&w.Contains(keep);if(!keepInside)w.Close();}
  foreach(var f in new[]{works}.Concat(designModules.Values).Where(f=>f!=null&&!f.IsDisposed).ToList()){if(keep!=null&&(f==keep||f.Contains(keep)))continue;try{f.Dispose();}catch(Exception){}}
  DesignLoadsFile.Clear();return true;}
 void UseTool(ref Form form,Func<Form> create,string title,TabControl tabs,int app){try{var use=Authorize(app);if(use==Use.None)return;if(use==Use.Full&&title!="Project Information"&&title!="Access Code Generator"&&!ProjectReady())return;form=Fresh(form,use,create);ShowTool(form,title,tabs);RestoreSaved(form);}catch(Exception ex){AppMessage.Show(this,ex.Message,"DTCE Tool Kit");}}
 void OpenDesign(string title,Func<Form> create){try{var use=Authorize(DesignProgram(title));if(use==Use.None)return;if(use==Use.Full&&!ProjectReady())return;Form form;designModules.TryGetValue(title,out form);var tw=System.Diagnostics.Stopwatch.StartNew();bool made=form==null||form.IsDisposed;form=Fresh(form,use,create);long tc=tw.ElapsedMilliseconds;designModules[title]=form;ShowTool(form,title,designTabs);long ts=tw.ElapsedMilliseconds;RestoreSaved(form);if(OpenTimings.On)OpenTimings.Add(title+(made?" create ":" reuse ")+tc+" ms, show "+(ts-tc)+" ms, restore "+(tw.ElapsedMilliseconds-ts)+" ms");}catch(Exception ex){AppMessage.Show(this,ex.Message,"Design Sheet");}}
 void ShowTool(Form form,string title,TabControl tabs){if(tabs==designTabs&&TrussSheets.Contains(title)){tabs=trussTabs;var tgroup=designTabs.TabPages.Cast<TabPage>().First(p=>p.Text==TrussGroup);if(designTabs.SelectedTab!=tgroup){bool was=loadingDesign;loadingDesign=true;try{designTabs.SelectedTab=tgroup;}finally{loadingDesign=was;}}}else if(tabs==designTabs&&FoundationSheets.Contains(title)){tabs=foundationTabs;var fgroup=designTabs.TabPages.Cast<TabPage>().First(p=>p.Text==Foundations);if(designTabs.SelectedTab!=fgroup){bool was=loadingDesign;loadingDesign=true;try{designTabs.SelectedTab=fgroup;}finally{loadingDesign=was;}}}else if(tabs==designTabs&&LoadSheets.Contains(title)){tabs=loadTabs;var group=designTabs.TabPages.Cast<TabPage>().First(p=>p.Text==DesignLoads);if(designTabs.SelectedTab!=group){bool was=loadingDesign;loadingDesign=true;try{designTabs.SelectedTab=group;}finally{loadingDesign=was;}}}if(form.TopLevel){form.TopLevel=false;form.FormBorderStyle=FormBorderStyle.None;}form.MinimumSize=Size.Empty;form.MaximumSize=Size.Empty;form.Dock=DockStyle.Fill;if(tabs==null){ShowGroup(form,title);form.Show();return;}var page=tabs.TabPages.Cast<TabPage>().FirstOrDefault(p=>p.Text==title);if(page==null){page=new TabPage(title);tabs.TabPages.Add(page);}if(page.Tag!=form){page.Controls.Clear();page.Tag=form;page.Controls.Add(form);}if(tabs.SelectedTab!=page){bool was=loadingDesign;loadingDesign=true;try{tabs.SelectedTab=page;}finally{loadingDesign=was;}}/* sub tabs of Design Loads and Foundations show inside the whole Design Sheets window (owner, 29 November 2026: "bat nagoopen ng iba? sa design sheets foundation") */ShowGroup(tabs==loadTabs||tabs==foundationTabs||tabs==trussTabs?designTabs:tabs,tabs==formatterTabs?"Formatters":"Design Sheets");form.Show();form.BringToFront();}
 /* Owner (19 November 2026, "another window na lang yung magbubukas sa mga individual workspaces"): each workspace opens in its
    own window; the Workspaces window stays as it is, and a workspace already open is brought to the front. */
 readonly Dictionary<string,WorkspaceWindow> windows=new Dictionary<string,WorkspaceWindow>();
 void ShowGroup(Control content,string title){WorkspaceWindow window;if(!windows.TryGetValue(title,out window)||window.IsDisposed){window=new WorkspaceWindow(this,title);windows[title]=window;}
  window.Host(content);content.Visible=true;if(!window.Visible)window.Show();if(window.WindowState==FormWindowState.Minimized)window.WindowState=FormWindowState.Normal;window.Activate();}
 internal IEnumerable<WorkspaceWindow> OpenWindows{get{return windows.Values.Where(w=>!w.IsDisposed&&w.Visible);}}
 internal void ShowStart(){groupHost.Visible=false;home.Visible=true;home.BringToFront();if(Visible){if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();}}
 internal void ShowDesignSheets(){if(!AccessCodes.CanUseFormatter&&!(ViewOnly.Supported&&ViewOnly.LoginDeclined)){using(var login=new LoginForm())if(login.ShowDialog(this)!=DialogResult.OK){if(!ViewOnly.Supported)return;ViewOnly.LoginDeclined=true;}}var allowed=designTabs.TabPages.Cast<TabPage>().Where(p=>p.Text==DesignLoads?LoadSheets.Any(t=>AccessCodes.CanUseApp(DesignProgram(t))):p.Text==Foundations?FoundationSheets.Any(t=>AccessCodes.CanUseApp(DesignProgram(t))):p.Text==TrussGroup?TrussSheets.Any(t=>AccessCodes.CanUseApp(DesignProgram(t))):AccessCodes.CanUseApp(DesignProgram(p.Text))).ToList();if(allowed.Count>0&&!ProjectReady())return;/* view only: every sheet can be browsed */if(allowed.Count==0&&ViewOnly.Supported)allowed=designTabs.TabPages.Cast<TabPage>().ToList();if(allowed.Count==0){AppMessage.Show(this,"No Design Sheet is included in your approved access.","App access");return;}loadingDesign=true;try{if(!allowed.Contains(designTabs.SelectedTab))designTabs.SelectedTab=allowed[0];ShowGroup(designTabs,"Design Sheets");}finally{loadingDesign=false;}LoadSelectedDesign();}
 static int DesignProgram(string title){return title=="Wind Load (NSCP 2015)"?ProgramAccess.WindDesign:title=="Earthquake Load & RSA Curve Builder"?ProgramAccess.EarthquakeRsa:title=="Purlin Design"?ProgramAccess.PurlinDesign:title=="Truss Connections"?ProgramAccess.TrussConnections:title=="Truss Support on RC"?ProgramAccess.TrussSupport:title=="Strap Foundation"||title=="Pile Capacity"||title=="Pile Cap Design"?ProgramAccess.StrapFoundation:title=="Beam Deflection Check"||title=="Beam Design (STAAD)"?ProgramAccess.BeamDeflection:title=="Staircase Design"?ProgramAccess.StaircaseDesign:title=="Load Combinations (NSCP 2015)"||title=="Live Loads (NSCP 2015)"||title=="Dead Loads (NSCP 2015)"?ProgramAccess.LoadCombinations:ProgramAccess.SpliceDevelopmentHooks;}
 void LoadSelectedDesign(){if(loadingDesign||designTabs.SelectedTab==null)return;var current=designTabs.SelectedTab;if(current.Text==DesignLoads){current=loadTabs.SelectedTab;if(current==null)return;}if(current.Text==Foundations){current=foundationTabs.SelectedTab;if(current==null)return;}if(current.Text==TrussGroup){current=trussTabs.SelectedTab;if(current==null)return;}foreach(var child in current.Controls.OfType<Form>())child.Hide();Action open;if(!designLoaders.TryGetValue(current.Text,out open))return;loadingDesign=true;try{open();}finally{loadingDesign=false;}}
 internal void ShowFormatters(){if(AccessCodes.CanUseFormatter&&!ProjectReady())return;loadingFormatter=true;try{ShowGroup(formatterTabs,"Formatters");}finally{loadingFormatter=false;}LoadSelectedFormatter();}
 void LoadSelectedFormatter(){if(loadingFormatter||formatterTabs.SelectedTab==null)return;Action open;if(!formatterLoaders.TryGetValue(formatterTabs.SelectedTab.Text,out open))return;loadingFormatter=true;try{open();}finally{loadingFormatter=false;}}
 void AddFormatterEntry(string title,Action open){formatterLoaders.Add(title,open);formatterTabs.TabPages.Add(new TabPage(title));}
 /* Design Loads: Wind, Earthquake and Load Combinations as sub tabs of one main tab */
 void AddTrussGroup(){var group=new TabPage(TrussGroup);group.Controls.Add(trussTabs);designTabs.TabPages.Add(group);
  foreach(var t in new[]{"Truss Connections","Truss Support on RC"}){string title=t;designLoaders.Add(title,()=>OpenDesign(title,title=="Truss Connections"?(Func<Form>)(()=>new TrussConnectionForm()):()=>new TrussSupportForm()));var page=new TabPage(title);page.Controls.Add(new Label{Text="This design sheet requires its own program access.",Dock=DockStyle.Top,Height=60,Padding=new Padding(20)});trussTabs.TabPages.Add(page);}}
 void AddFoundationsGroup(){var group=new TabPage(Foundations);group.Controls.Add(foundationTabs);designTabs.TabPages.Add(group);
  AddFoundationEntry("Strap Foundation",()=>OpenDesign("Strap Foundation",()=>new StrapFootingForm()));AddFoundationEntry("Pile Capacity",()=>OpenDesign("Pile Capacity",()=>new PileCapacityForm()));/* owner, 2 December 2026: "another tab sa tabi niya design of pile cap" */AddFoundationEntry("Pile Cap Design",()=>OpenDesign("Pile Cap Design",()=>new PileCapForm()));}
 void AddFoundationEntry(string title,Action open){designLoaders.Add(title,open);var page=new TabPage(title);page.Controls.Add(new Label{Text="This design sheet requires its own program access.",Dock=DockStyle.Top,Height=60,Padding=new Padding(20)});foundationTabs.TabPages.Add(page);}
 void AddLoadsGroup(){var group=new TabPage(DesignLoads);group.Controls.Add(loadTabs);designTabs.TabPages.Add(group);
  /* owner (28 November 2026): the Primary loads of Load Combinations replaces the steps page (v10.0.59) as the first sub tab; its Settings open in a window (Settings button) */AddLoadEntry(LoadsPrimary,()=>OpenLcPart(LoadsPrimary,"Primary loads"));
  /* owner, 26 November 2026: live loads of government buildings per space *//* owner: "ANOTHER SUB TAB FOR DEAD LOAD" */AddLoadEntry("Dead Loads (NSCP 2015)",()=>OpenDesign("Dead Loads (NSCP 2015)",()=>new DeadLoadsForm()));AddLoadEntry("Live Loads (NSCP 2015)",()=>OpenDesign("Live Loads (NSCP 2015)",()=>new LiveLoadsForm()));/* its own sub tab (owner, 28 November 2026: "diba dapat separate na tab ang LLR?") */AddLoadEntry(LoadsRoof,()=>OpenLcPart(LoadsRoof,"Roof live load (LLR)"));AddLoadEntry("Wind Load (NSCP 2015)",()=>OpenDesign("Wind Load (NSCP 2015)",()=>new WindDesignForm()));AddLoadEntry("Earthquake Load & RSA Curve Builder",()=>OpenDesign("Earthquake Load & RSA Curve Builder",()=>new RsaCurveForm()));AddLoadEntry(LcTitle,()=>{OpenDesign(LcTitle,()=>new LoadCombinationsForm());Form lc;if(designModules.TryGetValue(LcTitle,out lc))MoveLcParts(lc);});
  /* owner (27 November 2026): "calculation report sa tabi ng load combo, nandon lahat ng design loads" */AddLoadEntry(LoadsReport,ShowLoadsReport);}
 const string LoadsReport="Calculation report",LoadsPrimary="Primary loads (Load Combinations)",LoadsRoof="Roof live load (LLR)";
 /* Primary loads and Settings of the Load Combinations sheet as the first sub tabs of Design Loads (owner, 28 November 2026: "yung steps sa
    design load alisin mo, ilipat mo na lang doon yung primary loads ng load combo, pati settings"); the pages stay part of the Load
    Combinations sheet (its inputs, saving and report), only shown here */
 const string LcTitle="Load Combinations (NSCP 2015)";
 void MoveLcParts(Form form){if(form==null||form.IsDisposed)return;
   foreach(var part in new[]{new[]{LoadsPrimary,"Primary loads"},new[]{LoadsRoof,"Roof live load (LLR)"}}){string cap=part[0];var host=loadTabs.TabPages.Cast<TabPage>().First(p=>p.Text==cap);if(host.Tag==form)continue;
    var sheet=form as DesignSheetForm;var taken=sheet==null?null:sheet.TakePage(part[1]);if(taken==null)continue;
    host.Controls.Clear();host.Tag=form;host.BackColor=taken.BackColor;host.Padding=taken.Padding;host.AutoScroll=taken.AutoScroll;foreach(var c in taken.Controls.Cast<Control>().ToList()){taken.Controls.Remove(c);host.Controls.Add(c);ViewOnly.AddPart(form,c);}taken.Dispose();
    /* the Load Combinations settings open in their own window from here too (owner: "button na lang tapos window") */var lcForm=cap==LoadsPrimary?form as LoadCombinationsForm:null;if(lcForm!=null){var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=52,Padding=new Padding(8),BackColor=host.BackColor};var settings=new Button{Text="Settings",AutoSize=true,Height=36};settings.Click+=(s1,e1)=>lcForm.ShowSettingsWindow();bar.Controls.Add(settings);host.Controls.Add(bar);bar.SendToBack();}
    var h=host;form.Disposed+=(s,e)=>{if(!h.IsDisposed&&h.Tag==s){h.Controls.Clear();h.Tag=null;}};}
  }
 void OpenLcPart(string caption,string section){var page=loadTabs.TabPages.Cast<TabPage>().First(p=>p.Text==caption);
  try{var use=Authorize(DesignProgram(LcTitle));if(use==Use.None)return;if(use==Use.Full&&!ProjectReady())return;Form form;designModules.TryGetValue(LcTitle,out form);form=Fresh(form,use,()=>new LoadCombinationsForm());designModules[LcTitle]=form;
   var lcPage=loadTabs.TabPages.Cast<TabPage>().FirstOrDefault(p=>p.Text==LcTitle);if(lcPage!=null&&lcPage.Tag!=form){lcPage.Controls.Clear();lcPage.Tag=form;if(form.TopLevel){form.TopLevel=false;form.FormBorderStyle=FormBorderStyle.None;}form.MinimumSize=Size.Empty;form.MaximumSize=Size.Empty;form.Dock=DockStyle.Fill;lcPage.Controls.Add(form);form.Show();}
   MoveLcParts(form);
   ShowGroup(designTabs,"Design Sheets");RestoreSaved(form);}
  catch(Exception ex){AppMessage.Show(this,ex.Message,"Design Sheet");}}
 CalculationReportView loadsView;Label loadsStatus;bool loadsBuilding;
 void ShowLoadsReport(){var page=loadTabs.TabPages.Cast<TabPage>().First(p=>p.Text==LoadsReport);
  if(loadsView==null||loadsView.IsDisposed){page.Controls.Clear();loadsView=new CalculationReportView{Dock=DockStyle.Fill};loadsStatus=new Label{Dock=DockStyle.Top,Height=30,Padding=new Padding(10,6,10,0),ForeColor=PowTheme.Ink};
   var tools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8),WrapContents=true};Func<string,Action,Button> btn=(t,a)=>{var b=new Button{Text=t,AutoSize=true,Height=38};b.Click+=(s,e)=>{try{a();}catch(Exception ex){loadsStatus.ForeColor=Color.Firebrick;loadsStatus.Text=ex.Message;}};tools.Controls.Add(b);return b;};
   btn("Refresh report",()=>BuildLoadsReport());btn("Print preview",()=>{var d=loadsView.Document;if(d!=null)CalculationReportView.ShowReport(this,d);});
   btn("Export PDF…",()=>{var d=loadsView.Document;if(d==null)return;using(var dialog=new SaveFileDialog{Filter="PDF|*.pdf",FileName="Design-Loads.pdf"})if(dialog.ShowDialog(this)==DialogResult.OK){d.WritePdf(dialog.FileName);loadsStatus.Text="Saved "+dialog.FileName;}});
   page.Controls.Add(loadsView);page.Controls.Add(loadsStatus);page.Controls.Add(tools);}
  BuildLoadsReport();}
 /* opens the five sheets that are not open yet (their saved inputs come with them), then puts their reports together */
 async void BuildLoadsReport(){if(loadsBuilding)return;loadsBuilding=true;var page=loadTabs.TabPages.Cast<TabPage>().First(p=>p.Text==LoadsReport);
  try{loadsStatus.ForeColor=PowTheme.Ink;loadsStatus.Text="Putting the Design Loads report together…";
   foreach(var title in LoadSheets){Form f;if(designModules.TryGetValue(title,out f)&&f!=null&&!f.IsDisposed)continue;Action open;if(designLoaders.TryGetValue(title,out open)){bool was=loadingDesign;loadingDesign=true;try{open();}finally{loadingDesign=was;}}}
   {bool was=loadingDesign;loadingDesign=true;try{loadTabs.SelectedTab=page;}finally{loadingDesign=was;}}
   var sheets=LoadSheets.Select(t=>{Form f;designModules.TryGetValue(t,out f);return new KeyValuePair<string,DesignSheetForm>(t,f as DesignSheetForm);}).ToList();var problems=new List<string>();
   var doc=await DesignLoadsReport.Build(sheets,problems);loadsView.SetDocument(doc);
   loadsStatus.ForeColor=problems.Count>0?Color.Firebrick:PowTheme.Teal;loadsStatus.Text=doc.Sheets.Count+" pages"+(problems.Count>0?" - not included: "+string.Join("; ",problems):": Dead, Live, Roof live, Wind, Earthquake and Load Combinations.");}
  catch(Exception ex){loadsStatus.ForeColor=Color.Firebrick;loadsStatus.Text="Report: "+ex.Message;}
  finally{loadsBuilding=false;}}
 void AddLoadEntry(string title,Action open){designLoaders.Add(title,open);var page=new TabPage(title);page.Controls.Add(new Label{Text="This design sheet requires its own program access.",Dock=DockStyle.Top,Height=60,Padding=new Padding(20)});loadTabs.TabPages.Add(page);}
 void AddDesignEntry(string title,Action open){designLoaders.Add(title,open);var page=new TabPage(title);page.Controls.Add(new Label{Text="This design sheet requires its own program access.",Dock=DockStyle.Top,Height=60,Padding=new Padding(20)});designTabs.TabPages.Add(page);}
 void AddCard(FlowLayoutPanel panel,string title,string description,Action action){var card=new ToolModuleButton{ModuleIndex=panel.Controls.Count,Text=title,Description=description,Height=86,Width=330,Margin=new Padding(0,0,14,12)};card.Click+=(s,e)=>action();panel.Controls.Add(card);}
 void AddEntry(TabControl tabs,string title,string buttonText,Action action){var page=new TabPage(title);var open=new Button{Text=buttonText,Left=24,Top=28,Width=300,Height=42};open.Click+=(s,e)=>action();page.Controls.Add(open);tabs.TabPages.Add(page);}
}
/* A workspace in its own window: the same header as before ("Workspaces" brings the start window to the front). Closing the
   window closes its tools with their usual save prompts; the tab groups are kept for the next time they are opened. */
class WorkspaceWindow:Form {
 readonly LauncherForm launcher;readonly Panel content=new Panel{Dock=DockStyle.Fill};readonly NavTitle title=new NavTitle();Panel header;
 /* the Program of Works command bar sits in the header beside the title (owner, 19 November 2026) and goes back on close */
 FlowLayoutPanel bar;Control barHome;int barIndex;
 public WorkspaceWindow(LauncherForm owner,string caption){launcher=owner;AppBrand.Apply(this);Text=caption+" - DTCE Tool Kit v"+Engine.Version;Font=owner.Font;StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(1280,820);MinimumSize=new Size(900,600);
  var area=Screen.FromControl(owner).WorkingArea;if(area.Width<1320||area.Height<880)WindowState=FormWindowState.Maximized;
  title.Text=caption;Controls.Add(content);footer.Dock=DockStyle.Bottom;footer.Height=DisplayScale.Px(30);footer.RightText="v"+Engine.Version;Controls.Add(footer);header=PremiumControls.WorkspaceHeader(title,owner.ShowStart);Controls.Add(header);TitleChrome.Attach(this);
  FormClosing+=(s,e)=>{foreach(var child in Children().ToList()){child.Close();if(!child.IsDisposed){e.Cancel=true;return;}}if(!e.Cancel)Release();};}
 /* the tools hosted here (embedded forms, also inside the Formatter / Design Sheet tabs) */
 IEnumerable<Form> Children(){var stack=new Stack<Control>(content.Controls.Cast<Control>());while(stack.Count>0){var c=stack.Pop();var f=c as Form;if(f!=null){yield return f;continue;}foreach(Control x in c.Controls)stack.Push(x);}}
 internal void Host(Control control){if(content.Controls.Count==1&&content.Controls[0]==control){ShowCommands();return;}content.Controls.Clear();control.Dock=DockStyle.Fill;content.Controls.Add(control);DockCommandBar();Watch(content);ShowCommands();PowTheme.Apply(this);if(bar!=null&&(bar.Parent==header||bar.Parent==this))bar.BackColor=header.BackColor;}
 /* one command row at the very top (owner, 8 December 2026: "isang row na lang sa pinakataas"): the commands of the sheet that is open move under
    the header; Save and Print there say what they cover (the project, this sheet only, all sheets, some pages) */
 Control shownBar;readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control,object> watched=new System.Runtime.CompilerServices.ConditionalWeakTable<Control,object>();
 internal static WorkspaceWindow Of(Control c){for(var p=c;p!=null;p=p.Parent){var w=p as WorkspaceWindow;if(w!=null)return w;}return null;}
 void Watch(Control c){object o;if(c==null||watched.TryGetValue(c,out o))return;watched.Add(c,new object());var tabs=c as TabControl;if(tabs!=null)tabs.SelectedIndexChanged+=(s,e)=>QueueCommands();c.ControlAdded+=(s,e)=>{Watch(e.Control);QueueCommands();};c.VisibleChanged+=(s,e)=>QueueCommands();foreach(Control x in c.Controls)Watch(x);}
 /* v16.10.1 (owner, 13 December 2026: "mabagal lumipat sa kabilang tabs, super bagal din iload yung laman"): a tab switch hides / shows every
    control of the two pages, and each VisibleChanged queued its own ShowCommands (a walk over the whole window) - hundreds per click. One
    pending call is enough: the commands, the subtitle and the status line are worked out once, after the switch. */
 bool commandsQueued;
 void QueueCommands(){if(commandsQueued||!IsHandleCreated||IsDisposed||Disposing)return;commandsQueued=true;try{BeginInvoke((Action)(()=>{commandsQueued=false;ShowCommands();}));}catch(InvalidOperationException){commandsQueued=false;}}
 bool OnPage(Form sheet){/* a page moved out of its sheet (Design Loads: Primary loads, Roof live load) still belongs to that sheet */var stack=new Stack<Control>(content.Controls.Cast<Control>());while(stack.Count>0){var c=stack.Pop();var page=c as TabPage;if(page!=null&&page.Tag==sheet&&Shown(page))return true;if(c is Form)continue;foreach(Control x in c.Controls)stack.Push(x);}return false;}
 internal void ShowCommands(){if(IsDisposed||Disposing)return;Control best=null;int depth=-1;
  foreach(var b in TopTabLayout.Bars.ToList()){if(b.Key.IsDisposed||b.Value.IsDisposed||Of(b.Value)!=this)continue;if(!(Shown(b.Value)&&b.Value.Visible)&&!OnPage(b.Value))continue;int d=0;for(var p=(Control)b.Value;p!=null;p=p.Parent)d++;if(d>depth){depth=d;best=b.Key;}}
  if(best==shownBar&&(best==null||best.Parent==this||best.Parent==header)){Subtitle();return;}
  SuspendLayout();try{if(shownBar!=null&&!shownBar.IsDisposed&&(shownBar.Parent==this||shownBar.Parent==header))shownBar.Parent.Controls.Remove(shownBar);shownBar=best;
   if(best!=null){if(best.Parent!=null)best.Parent.Controls.Remove(best);PlaceBar(best);}}
  finally{ResumeLayout(true);}Subtitle();MirrorStatus();}
 /* the window status bar (mock-ups 02 / 07, owner 11 December 2026: "yung shape ng windows, tittle bar status, ganyan na ganyan"): the status line
    at the bottom of the open sheet is shown in the window's status bar, at the left, with the version at the right */
 readonly HomeFooter footer=new HomeFooter();Label mirrored;readonly HashSet<Control> hiddenStatus=new HashSet<Control>();
 void MirrorStatus(){if(IsDisposed)return;Label best=null;int bestDepth=-1;var stack=new Stack<KeyValuePair<Control,int>>();stack.Push(new KeyValuePair<Control,int>(content,0));
  while(stack.Count>0){var it=stack.Pop();var c=it.Key;var l=c as Label;if(l!=null&&l.Dock==DockStyle.Bottom&&!l.IsDisposed&&it.Value>bestDepth){best=l;bestDepth=it.Value;}
   var tabs=c as TabControl;if(tabs!=null){if(tabs.SelectedTab!=null)stack.Push(new KeyValuePair<Control,int>(tabs.SelectedTab,it.Value+1));continue;}
   foreach(Control x in c.Controls){if(x is Label&&!hiddenStatus.Contains(x)&&!x.Visible&&x.Parent!=null&&x.Parent.Visible)continue;stack.Push(new KeyValuePair<Control,int>(x,it.Value+1));}}
  if(best==mirrored){if(best!=null)footer.LeftText=best.Text;return;}
  if(mirrored!=null&&!mirrored.IsDisposed){mirrored.TextChanged-=MirrorText;hiddenStatus.Remove(mirrored);mirrored.Visible=true;}
  mirrored=best;if(best!=null){best.TextChanged+=MirrorText;hiddenStatus.Add(best);best.Visible=false;footer.LeftText=best.Text;}else footer.LeftText="";}
 void MirrorText(object s,EventArgs e){var l=s as Label;if(l!=null&&l==mirrored)footer.LeftText=l.Text;}
 /* the commands sit in the header row at the right of the title (the iOS mock-up, owner 11 December 2026: "Gayahin yung mockup to the dot");
    a row too wide for it goes under the header as before */
 /* the commands sit in one place in every workspace window (owner, 14 December 2026: "yung save open print etc na buttons bat iba iba ang
    location niya"; supersedes the header placement of 11 December): their own row right under the header, at the far left, Save ▾ / Open ▾ /
    Print ▾ first, then the commands of the open sheet */
 void PlaceBar(Control best){var flow=best as FlowLayoutPanel;if(flow!=null){flow.WrapContents=false;flow.AutoSize=true;flow.AutoSizeMode=AutoSizeMode.GrowAndShrink;flow.MinimumSize=Size.Empty;}
  ScopeBar.First(best);
  /* v16.10.32 (owner, 18 December 2026: "pwede mo ba iedit yung save open print more sa tabi ng i button"; chose "Header, tabi ng i"; supersedes the
     row under the header of 14 December): the commands sit in the header row at the right, right beside the info icon, when they fit there with
     room for the title; a row too wide for the header goes under it as before */
  if(flow!=null&&header!=null){var size=flow.GetPreferredSize(Size.Empty);int room=header.ClientSize.Width-header.Padding.Horizontal-DisplayScale.Px(220);
   foreach(Control c in header.Controls)if(c is InfoIcon&&c.Visible)room-=c.Width;
   if(size.Width<=room&&size.Height<=HeaderBar.Tall){if(best.Parent!=header){if(best.Parent!=null)best.Parent.Controls.Remove(best);header.Controls.Add(best);}
    best.Dock=DockStyle.Right;int pad=Math.Max(0,(HeaderBar.Tall-1-size.Height+flow.Padding.Vertical)/2);best.Padding=new Padding(DisplayScale.Px(8),pad,DisplayScale.Px(4),0);
    /* docking runs from the last child: the info icon at the far right, the commands beside it, the title takes the left */
    foreach(Control c in header.Controls.Cast<Control>().ToList())if(c is InfoIcon)header.Controls.SetChildIndex(c,header.Controls.Count-1);
    best.BackColor=header.BackColor;var nav=title as NavTitle;if(nav!=null)nav.Fit();return;}}
  if(best.Parent!=this){if(best.Parent!=null)best.Parent.Controls.Remove(best);Controls.Add(best);}best.Dock=DockStyle.Top;best.Padding=new Padding(16,4,16,4);TopTabLayout.RightAlign(best);
  /* docking runs from the last child: the header first, the commands under it, the content fills the rest */Controls.SetChildIndex(header,Controls.Count-1);TitleChrome.Front(this);Controls.SetChildIndex(content,0);Controls.SetChildIndex(best,1);best.BackColor=header.BackColor;}
 bool placing;protected override void OnResize(EventArgs e){base.OnResize(e);if(placing||shownBar==null||shownBar.IsDisposed||header==null)return;placing=true;try{SuspendLayout();PlaceBar(shownBar);ResumeLayout(true);}finally{placing=false;}}
 /* the subtitle names the open tabs (Steel · Purlin Design) */
 void Subtitle(){var parts=new List<string>();Control at=content;for(int guard=0;guard<8&&at!=null;guard++){var tabs=Next(at);if(tabs==null||tabs.SelectedTab==null)break;parts.Add(tabs.SelectedTab.Text);at=tabs.SelectedTab;}
  if(parts.Count>0&&parts[0]==title.Text)parts.RemoveAt(0);title.Subtitle=string.Join(" · ",parts);}
 static TabControl Next(Control root){var queue=new Queue<Control>();foreach(Control c in root.Controls)queue.Enqueue(c);while(queue.Count>0){var c=queue.Dequeue();if(!c.Visible&&c.IsHandleCreated)continue;var t=c as TabControl;if(t!=null)return t;foreach(Control x in c.Controls)queue.Enqueue(x);}return null;}
 void DockCommandBar(){
  if(bar!=null&&!bar.IsDisposed&&(bar.Parent==header||bar.Parent==this))return;
  var found=Find(content);if(found==null)return;
  bar=found;barHome=found.Parent;barIndex=barHome.Controls.GetChildIndex(found);
  /* the Bill of Quantities bar takes the same place as every other workspace's commands: its own row under the header, Save / Open / Print first */
  bar.WrapContents=false;PlaceBar(bar);
 }
 /* Ctrl+S that no hosted sheet took (the focus on a page moved out of its sheet - Primary loads, Roof live load - or on the tabs):
    the sheet of that page, else the open sheet, saves (owner, 28 November 2026: "bat kapag nag ctrl s ako walang nagsasave") */
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData==(Keys.Control|Keys.S)){var sheet=FocusedSheet();if(sheet!=null){sheet.SaveShortcut();return true;}}/* Save project as / Open project from any workspace window */if(keyData==(Keys.Control|Keys.Shift|Keys.S)){ProjectFileMenu.SaveAs(this);return true;}if(keyData==(Keys.Control|Keys.O)){ProjectFileMenu.OpenProject(this);return true;}return base.ProcessCmdKey(ref msg,keyData);}
 DesignSheetForm FocusedSheet(){Control c=ActiveControl;while(c is ContainerControl&&((ContainerControl)c).ActiveControl!=null&&!(c is DesignSheetForm))c=((ContainerControl)c).ActiveControl;
  for(var p=c;p!=null;p=p.Parent){var d=p as DesignSheetForm;if(d!=null&&!d.IsDisposed)return d;var page=p as TabPage;if(page!=null&&page.Tag is DesignSheetForm&&!((Form)page.Tag).IsDisposed)return (DesignSheetForm)page.Tag;}
  /* nothing focused: the sheet on the selected tabs */
  foreach(var f in Children()){var d=f as DesignSheetForm;if(d!=null&&!d.IsDisposed&&d.Visible&&Shown(d))return d;}
  var lc=Children().OfType<DesignSheetForm>().FirstOrDefault(d=>!d.IsDisposed);return lc;}
 static bool Shown(Control c){for(var p=c;p!=null;p=p.Parent){if(!p.Visible)return false;var page=p as TabPage;if(page!=null){var tc=page.Parent as TabControl;if(tc!=null&&tc.SelectedTab!=page)return false;}}return true;}
 static FlowLayoutPanel Find(Control root){foreach(Control c in root.Controls){if(c.Name=="PowCommandBar"&&c is FlowLayoutPanel)return (FlowLayoutPanel)c;var f=Find(c);if(f!=null)return f;}return null;}
 /* keeps the shared tab groups alive when the window closes */
 internal void Release(){if(shownBar!=null&&!shownBar.IsDisposed&&shownBar.Parent==this)Controls.Remove(shownBar);shownBar=null;if(bar!=null&&barHome!=null&&!barHome.IsDisposed&&(bar.Parent==header||bar.Parent==this)){bar.Parent.Controls.Remove(bar);bar.Dock=DockStyle.Top;bar.AutoSize=true;bar.WrapContents=true;bar.Padding=new Padding(8,5,8,3);barHome.Controls.Add(bar);barHome.Controls.SetChildIndex(bar,barIndex);title.Dock=DockStyle.Fill;}bar=null;foreach(var tabs in content.Controls.OfType<TabControl>().ToList())content.Controls.Remove(tabs);}
}
class ToolModuleButton:Button {
 public int ModuleIndex;public string Description;bool hover;
 /* a card in its own colour (owner, 24 November 2026: "ibahin mo yung color ng block" - the Access Code card) */public bool Accent;
 static Color AccentFill(bool hover){return DesktopAppearance.Palette.Dark?(hover?Color.FromArgb(92,74,30):Color.FromArgb(74,60,24)):(hover?Color.FromArgb(255,236,190):Color.FromArgb(255,244,214));}
 static readonly Color AccentLine=Color.FromArgb(214,160,40);static readonly Font SmallBody=ReportPaperScope.MakeFont(UiScale.Body);
 static readonly string[] descriptions={"Format and review beam schedules from DXF files.","Beam, slab and footing takeoffs, earthworks and project reports.","Development, lap splice and standard hook calculations.","Set the project name and location for your reports.","Generate access codes and manage approved tools.","Group identical slab schedules and export the final DXF layout."};
 public ToolModuleButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;TabStop=true;MouseEnter+=(s,e)=>{hover=true;Invalidate();};MouseLeave+=(s,e)=>{hover=false;Invalidate();};GotFocus+=(s,e)=>Invalidate();LostFocus+=(s,e)=>Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  e.Graphics.Clear(Parent==null?PowTheme.Background:Parent.BackColor);
  var bounds=new RectangleF(1,1,Width-3,Height-3);
  using(var path=ModernUi.Rounded(bounds,12))using(var fill=new SolidBrush(Accent?AccentFill(hover):hover?ModernUi.Soft:ModernUi.Surface))using(var border=new Pen(Accent?AccentLine:hover||Focused?PowTheme.Teal:PowTheme.Line,Focused||Accent&&hover?2:1)){
   e.Graphics.FillPath(fill,path);e.Graphics.DrawPath(border,path);
  }
  using(var path=ModernUi.Rounded(new RectangleF(14,14,30,30),8))using(var fill=new SolidBrush(Accent?AccentLine:ModernUi.Selection))e.Graphics.FillPath(fill,path);
  DrawGlyph(e.Graphics,new Rectangle(19,19,20,20));
  /* card title: the body size in bold (same size, different weight; /ux-audit 8 December 2026) */using(var title=ReportPaperScope.MakeFont(UiScale.Body,FontStyle.Bold))TextRenderer.DrawText(e.Graphics,Text,title,new Rectangle(54,12,Width-90,24),PowTheme.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  TextRenderer.DrawText(e.Graphics,"›",ModernUi.Heading,new Rectangle(Width-32,12,22,28),PowTheme.Teal,TextFormatFlags.VerticalCenter);
  TextRenderer.DrawText(e.Graphics,Description??descriptions[Math.Min(5,ModuleIndex)],SmallBody,new Rectangle(54,38,Width-92,42),PowTheme.Muted,TextFormatFlags.Left|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  if(Focused)FocusHighlight.Draw(e.Graphics,new Rectangle(5,5,Width-10,Height-10),WorksheetColors.Focus);
 }
 /* one glyph per workspace, chosen by the card title (owner, 20 November 2026: "bakit same ang logo ng design sheet at access
    generator") */
 void DrawGlyph(Graphics g,Rectangle r){
  using(var pen=new Pen(PowTheme.Teal,1.7f){LineJoin=System.Drawing.Drawing2D.LineJoin.Round,StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round})using(var dot=new SolidBrush(PowTheme.Teal)){string t=Text??"";
   if(t.StartsWith("Project")){/* information: circle with i */g.DrawEllipse(pen,r.X,r.Y,r.Width,r.Height);g.FillEllipse(dot,r.X+r.Width/2-1.6f,r.Y+4,3.2f,3.2f);g.DrawLine(pen,r.X+r.Width/2f,r.Y+9,r.X+r.Width/2f,r.Bottom-4);}
   else if(t.StartsWith("Formatter")){/* drawing sheet with lines */g.DrawRectangle(pen,r.X+2,r.Y,r.Width-4,r.Height);for(int i=0;i<3;i++)g.DrawLine(pen,r.X+7,r.Y+6+i*5,r.Right-6,r.Y+6+i*5);}
   else if(t.StartsWith("Program")){/* bill of quantities grid */g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);g.DrawLine(pen,r.X,r.Y+7,r.Right,r.Y+7);g.DrawLine(pen,r.X+8,r.Y,r.X+8,r.Bottom);g.DrawLine(pen,r.X,r.Y+14,r.Right,r.Y+14);}
   else if(t.StartsWith("Bar Bending")){/* bent bar with a hook */g.DrawLines(pen,new[]{new Point(r.X+2,r.Y+3),new Point(r.X+2,r.Bottom-3),new Point(r.Right-3,r.Bottom-3),new Point(r.Right-3,r.Y+8)});g.DrawLine(pen,r.Right-3,r.Y+8,r.Right-8,r.Y+3);}
   else if(t.StartsWith("Design")){/* set square and pencil */g.DrawPolygon(pen,new[]{new Point(r.X,r.Bottom),new Point(r.X,r.Y+2),new Point(r.Right-6,r.Bottom)});g.DrawLine(pen,r.X+4,r.Bottom-4,r.X+4,r.Y+10);g.DrawLine(pen,r.Right-1,r.Y,r.X+11,r.Y+12);}
   else if(t.StartsWith("Bill of Quantities")){/* clipboard with a check list (owner, 30 November 2026: the card had the plain square) */g.DrawRectangle(pen,r.X+2,r.Y+2,r.Width-4,r.Height-2);g.DrawRectangle(pen,r.X+7,r.Y,r.Width-14,4);
    for(int i=0;i<3;i++){float y=r.Y+9+i*4.5f;g.DrawLines(pen,new[]{new PointF(r.X+5,y),new PointF(r.X+6.5f,y+1.5f),new PointF(r.X+8.5f,y-1.5f)});g.DrawLine(pen,r.X+10.5f,y,r.Right-5,y);}}
   else if(t.StartsWith("Structural Report")){/* report page with a column section */g.DrawRectangle(pen,r.X+2,r.Y,r.Width-4,r.Height);g.DrawRectangle(pen,r.X+6,r.Y+4,7,7);foreach(var q in new[]{new PointF(r.X+7.5f,r.Y+5.5f),new PointF(r.X+11.5f,r.Y+5.5f),new PointF(r.X+7.5f,r.Y+9.5f),new PointF(r.X+11.5f,r.Y+9.5f)})g.FillEllipse(dot,q.X-1,q.Y-1,2,2);for(int i=0;i<3;i++)g.DrawLine(pen,r.X+6,r.Y+14+i*3.5f,r.Right-6,r.Y+14+i*3.5f);g.DrawLine(pen,r.X+15,r.Y+6,r.Right-6,r.Y+6);g.DrawLine(pen,r.X+15,r.Y+9.5f,r.Right-6,r.Y+9.5f);}
   else if(t.StartsWith("STAAD")){/* structural frame: columns, beams and a brace, with nodes */g.DrawLine(pen,r.X+2,r.Bottom,r.X+2,r.Y+3);g.DrawLine(pen,r.Right-2,r.Bottom,r.Right-2,r.Y+3);g.DrawLine(pen,r.X+2,r.Y+3,r.Right-2,r.Y+3);g.DrawLine(pen,r.X+2,r.Y+11,r.Right-2,r.Y+11);g.DrawLine(pen,r.X+2,r.Bottom,r.Right-2,r.Y+11);
    foreach(var q in new[]{new PointF(r.X+2,r.Y+3),new PointF(r.Right-2,r.Y+3),new PointF(r.X+2,r.Y+11),new PointF(r.Right-2,r.Y+11)})g.FillEllipse(dot,q.X-2,q.Y-2,4,4);}
   else if(t.StartsWith("Access")){/* key */g.DrawEllipse(pen,r.X,r.Y,11,11);g.DrawLine(pen,r.X+10,r.Y+10,r.Right,r.Bottom);g.DrawLine(pen,r.Right-5,r.Bottom-5,r.Right,r.Bottom-10);}
   else {g.DrawRectangle(pen,r.X+3,r.Y+3,r.Width-6,r.Height-6);}
  }
 }


}

}



/* v16.10.1: breakdown of opening a design sheet (create / show / restore), read by tests/TabSwitchProbe.cs on the Windows CI */
static class OpenTimings{internal static bool On;internal static readonly System.Collections.Generic.List<string> Lines=new System.Collections.Generic.List<string>();internal static void Add(string l){lock(Lines)Lines.Add(l);}}
