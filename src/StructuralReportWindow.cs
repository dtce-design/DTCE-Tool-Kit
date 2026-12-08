using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Threading;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the Structural Report workspace (owner, 30 November 2026: "ANOTHER WORKSPACE STRUCTURAL REPORT. THIS IS FOR COLUMN REPORT GENERATOR ALL ARE INPUTS FROM
   STAAD"): main tab Columns (RCDC) - the RCDC HTML reports are opened (several at once, a report split in parts is opened part by part), read,
   listed, and set out as one illustrated column report (ColumnReport) to print or save as PDF. More member types can follow as main tabs. */
sealed partial class StructuralReportForm:Form,IProjectWorkspace {
 RcdcProject project=new RcdcProject();
 readonly NavigationTabs main=new NavigationTabs{Dock=DockStyle.Fill},sub=new NavigationTabs{Dock=DockStyle.Fill};
 readonly DataGridView files=Grid(),groups=Grid(),designs=Grid(),joints=Grid();
 readonly Label status=new Label{Dock=DockStyle.Top,Height=54,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink,Text="Open the RCDC column reports (HTML): Design Summary, Design Calculations, Column Beam Joint Checks, Joint Flexure Check for all combinations and Design for all load combinations (every part). Each file is recognised by its title."};
 readonly CalculationReportView view=new CalculationReportView{Dock=DockStyle.Fill};
 readonly CheckBox steps=new CheckBox{Text="Every RCDC calculation step",Checked=true,AutoSize=true},jointDetails=new CheckBox{Text="Each joint in detail",Checked=true,AutoSize=true},
  jointCombos=new CheckBox{Text="Joint flexure for every combination",Checked=true,AutoSize=true},governing=new CheckBox{Text="Governing cases of all combinations",Checked=true,AutoSize=true};
 readonly NumericUpDown governingRows=new NumericUpDown{Minimum=1,Maximum=50,Value=6,Width=50};
 readonly List<Button> busyButtons=new List<Button>();bool built;
 /* main tab Slabs (RCDC) (owner, 30 November 2026: "ANOTHER TAB FOR SLAB DESIGN REPORT") */
 SlabProject slabs=new SlabProject();readonly NavigationTabs slabSub=new NavigationTabs{Dock=DockStyle.Fill};readonly DataGridView slabFiles=Grid(),slabGrid=Grid();
 readonly CalculationReportView slabView=new CalculationReportView{Dock=DockStyle.Fill};bool slabBuilt;
 readonly Label slabStatus=new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink,Text="Open the RCDC slab design calculations (HTML), or drop them on this window."};
 /* main tab Beams (RCDC) with the deflection check (owner, 2 December 2026) */
 BeamProject beams=new BeamProject();readonly NavigationTabs beamSub=new NavigationTabs{Dock=DockStyle.Fill};readonly DataGridView beamFiles=Grid(),beamGrid=Grid(),deflGrid=Grid();
 readonly CalculationReportView beamView=new CalculationReportView{Dock=DockStyle.Fill};bool beamBuilt;readonly CheckBox beamSteps=new CheckBox{Text="Every RCDC calculation step",Checked=true,AutoSize=true};
 readonly Label beamStatus=new Label{Dock=DockStyle.Top,Height=54,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink,Text="Open the RCDC beam design calculations (HTML) of every floor. Deflection: the RCDC files alone give the minimum depth check (Table 409.3.1.1); add the STAAD .ANL (with the .std) only for the computed check (424.2)."};
 readonly ComboBox dMember=Pick(BeamDeflectionSettings.Members),dElements=Pick(BeamDeflectionSettings.ElementChoices),dDist=Pick(BeamDeflectionSettings.Distributions),dXi=Pick(BeamDeflection.Durations),dSus=Pick(BeamDeflectionSettings.SustainedChoices);
 readonly TextBox dDead=new TextBox{Width=180},dLive=new TextBox{Width=180};
 /* main tab Foundations (RCDC) (owner, 2 December 2026: "isama din ito sa foundation RCDC") */
 FootingProject footings=new FootingProject();readonly NavigationTabs footSub=new NavigationTabs{Dock=DockStyle.Fill};readonly DataGridView footFiles=Grid(),footGrid=Grid();
 readonly CalculationReportView footView=new CalculationReportView{Dock=DockStyle.Fill};bool footBuilt;readonly CheckBox footSteps=new CheckBox{Text="Every RCDC calculation step",Checked=true,AutoSize=true};
 readonly NumericUpDown footRows=new NumericUpDown{Minimum=1,Maximum=50,Value=5,Width=50};
 readonly Label footStatus=new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink,Text="Open the RCDC footing reports (HTML): Footing Design Summary, Footing Design Calculations and Pressure Check for all load combinations."};
 static ComboBox Pick(string[] items){var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=230};c.Items.AddRange(items);c.SelectedIndex=0;return c;}
 static DataGridView Grid(){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,SelectionMode=DataGridViewSelectionMode.FullRowSelect};return g;}
 static void Columns(DataGridView g,params string[] names){foreach(var n in names)g.Columns.Add(n,n);GridAppearance.Apply(g);}
 Button Command(FlowLayoutPanel bar,string text,Action act){var b=new Button{Text=text,AutoSize=true};b.Click+=(s,e)=>act();bar.Controls.Add(b);busyButtons.Add(b);return b;}
 public StructuralReportForm(){AppBrand.Apply(this);Text="Structural Report";ClientSize=new Size(1320,860);
  var colsPage=new TabPage("Columns (RCDC)"){BackColor=Color.White};colsPage.Controls.Add(sub);main.TabPages.Add(colsPage);Controls.Add(main);
  var p1=new TabPage("RCDC files"){BackColor=Color.White};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(bar,"Open RCDC HTML files…",OpenFiles);Command(bar,"Open folder…",OpenFolder);Command(bar,"Remove selected files",()=>RemoveFiles(files));Command(bar,"Clear",()=>{project=new RcdcProject();Refill();});
  Columns(files,"File","Contents","Tables","Size (MB)","Folder");p1.Controls.Add(files);p1.Controls.Add(status);p1.Controls.Add(bar);
  var p2=new TabPage("Column schedule"){BackColor=Color.White};var gbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  /* owner, 30 November 2026: "iallow palitan yung column group name" */Command(gbar,"Rename group…",RenameColumnGroup);Command(gbar,"Automatic name",()=>{foreach(var k in SelectedKeys())project.Names.Remove(k);Refill();});
  Columns(groups,"Mark","Column group / wall","Frame type","Level","Size (mm)","Main bars","Links","P (kN)","Mx (kNm)","My (kNm)","Pt %","Ratio");p2.Controls.Add(groups);p2.Controls.Add(gbar);groups.CellDoubleClick+=(s3,e3)=>{if(e3.RowIndex>=0)RenameColumnGroup();};
  var p3=new TabPage("Design by level"){BackColor=Color.White};Columns(designs,"Columns","Wall","Level","Kind","Reinforcement","Links","Critical combination","MRes (kNm)","φMcap (kNm)","Ratio","All-combination rows");p3.Controls.Add(designs);
  var p4=new TabPage("Joints"){BackColor=Color.White};Columns(joints,"Column","Level","Below / above","Beams","ΣMnb D","ΣMnb B","ΣMnc D","ΣMnc B","Min Mnc/Mnb D","Min Mnc/Mnb B","Max Vj/φVn");p4.Controls.Add(joints);
  var p5=new TabPage("Calculation report"){BackColor=Color.White};var rbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=74,Padding=new Padding(6),WrapContents=true};
  /* print preview and Export > Export PDF… as in the other reports (owner, 30 November 2026: "Hindi export pdf print lang ito"; "Kagaya ng option sa
     ibang reports print/save pdf") */
  Command(rbar,"Build report",BuildReport);
  ExportMenu(rbar,()=>{if(!built)BuildReport();return view.Document;},"Column-Design-Report.pdf",status);
  foreach(Control c in new Control[]{steps,jointDetails,jointCombos,governing})rbar.Controls.Add(c);rbar.Controls.Add(new Label{Text="rows per level:",AutoSize=true,Padding=new Padding(0,6,0,0)});rbar.Controls.Add(governingRows);
  foreach(var c in new[]{steps,jointDetails,jointCombos,governing})c.CheckedChanged+=(s,e)=>built=false;governingRows.ValueChanged+=(s,e)=>built=false;
  p5.Controls.Add(view);p5.Controls.Add(rbar);p5.VisibleChanged+=(s,e)=>{if(p5.Visible&&!built&&!project.Empty)BuildReport();};
  foreach(var p in new[]{p1,p2,p3,p4,p5})sub.TabPages.Add(p);
  var slabPage=new TabPage("Slabs (RCDC)"){BackColor=Color.White};slabPage.Controls.Add(slabSub);main.TabPages.Add(slabPage);
  var q1=new TabPage("RCDC files"){BackColor=Color.White};var qbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(qbar,"Open RCDC HTML files…",OpenFiles);Command(qbar,"Remove selected files",()=>RemoveFiles(slabFiles));Command(qbar,"Clear",()=>{slabs=new SlabProject();Refill();});
  Columns(slabFiles,"File","Contents","Slabs","Size (MB)","Folder");q1.Controls.Add(slabFiles);q1.Controls.Add(slabStatus);q1.Controls.Add(qbar);
  var q2=new TabPage("Slab schedule"){BackColor=Color.White};var sbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  /* slab groups (owner, 30 November 2026: "i group yung slabs like 2S-001 tapos iseselect ko lahat ng slabs na under dito"; "iarrange ni app"): select the
     slabs (Ctrl / Shift click) and group them; the report sets them out group by group */
  Command(sbar,"Group selected slabs…",GroupSlabs);Command(sbar,"Remove from group",()=>{foreach(var x in SelectedSlabs())x.Group="";Refill();});
  Command(sbar,"Arrange groups automatically",()=>{bool any=slabs.Slabs.Any(x=>x.Group!="");bool all=false;if(any){var a=AppMessage.Show(this,"Regroup every slab?\n\nYes: replace the groups you made.\nNo: keep them and group only the other slabs.","Arrange groups",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);if(a==DialogResult.Cancel)return;all=a==DialogResult.Yes;}
   int n=SlabGroups.Auto(slabs,all);Refill();slabStatus.Text=n+" group(s) made: slabs on one level with the same thickness, span type and reinforcement are one group, named per floor (2S-001 …). Rename or regroup as needed.";});
  Columns(slabGrid,"Group","Slab","Level","Lx (m)","Ly (m)","h (mm)","Span","Short bottom","Short top","Long bottom","Long top","Distribution","As req / prov","Vu / φVc");q2.Controls.Add(slabGrid);q2.Controls.Add(sbar);
  var q3=new TabPage("Calculation report"){BackColor=Color.White};var qr=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(qr,"Build report",BuildSlabReport);
  ExportMenu(qr,()=>{if(!slabBuilt)BuildSlabReport();return slabView.Document;},"Slab-Design-Report.pdf",slabStatus);
  q3.Controls.Add(slabView);q3.Controls.Add(qr);q3.VisibleChanged+=(s2,e2)=>{if(q3.Visible&&!slabBuilt&&!slabs.Empty)BuildSlabReport();};
  foreach(var q in new[]{q1,q2,q3})slabSub.TabPages.Add(q);
  var beamPage=new TabPage("Beams (RCDC)"){BackColor=Color.White};beamPage.Controls.Add(beamSub);main.TabPages.Add(beamPage);
  var b1=new TabPage("RCDC and STAAD files"){BackColor=Color.White};var bbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(bbar,"Open RCDC HTML files…",OpenFiles);Command(bbar,"Open STAAD files (.std / .ANL)…",OpenStaad);Command(bbar,OpenStaadLink.Command,FromStaad);Command(bbar,"Remove selected files",()=>RemoveFiles(beamFiles));Command(bbar,"Clear",()=>{beams=new BeamProject();FillDeflectionInputs();Refill();});
  Columns(beamFiles,"File","Contents","Designs","Size (MB)","Folder");b1.Controls.Add(beamFiles);b1.Controls.Add(beamStatus);b1.Controls.Add(bbar);
  var b2=new TabPage("Beam schedule"){BackColor=Color.White};Columns(beamGrid,"Level","Group","Beams","Members","b × h (mm)","L (m)","Bottom mid","Top left","Top right","Stirrups (support)","Flexure ratio","Shear ratio","Deflection ratio","Status");b2.Controls.Add(beamGrid);
  var b3=new TabPage("Deflection"){BackColor=Color.White};var dbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=92,Padding=new Padding(6),WrapContents=true};
  Action<string,Control> add=(t,c)=>{dbar.Controls.Add(new Label{Text=t,AutoSize=true,Padding=new Padding(8,6,0,0)});dbar.Controls.Add(c);};
  dbar.Controls.Add(new Label{Text="Allowable deflection (NSCP 2015 Table 424.2.2) is automatic: roof beams L/180 and L/240, floor beams L/360 and L/480.",AutoSize=true,Padding=new Padding(8,6,12,0)});add("Load on the beam:",dDist);dbar.Controls.Add(new Label{Text="Sustained load durations: all checked (3, 6, 12 months, 5 years or more).",AutoSize=true,Padding=new Padding(8,6,12,0)});
  add("Dead load cases:",dDead);add("Live load cases:",dLive);add("Sustained live load %:",dSus);Command(dbar,"Check deflection",()=>{ReadDeflectionInputs();Refill();});
  foreach(var c in new[]{dDist,dSus})c.SelectedIndexChanged+=(s4,e4)=>{if(filling)return;ReadDeflectionInputs();FillDeflection();};
  Columns(deflGrid,"Level","Group","Beam","Members","L (m)","Mm D / L (kNm)","Mcr (kNm)","ΔL (mm)","Limit (mm)","λΔ ΔD + ΔL (mm)","Limit (mm)","Ratio","Result");b3.Controls.Add(deflGrid);b3.Controls.Add(dbar);
  var b4=new TabPage("Calculation report"){BackColor=Color.White};var br=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(br,"Build report",BuildBeamReport);
  ExportMenu(br,()=>{if(!beamBuilt)BuildBeamReport();return beamView.Document;},"Beam-Design-Report.pdf",beamStatus);br.Controls.Add(beamSteps);beamSteps.CheckedChanged+=(s5,e5)=>beamBuilt=false;
  b4.Controls.Add(beamView);b4.Controls.Add(br);b4.VisibleChanged+=(s2,e2)=>{if(b4.Visible&&!beamBuilt&&!beams.Empty)BuildBeamReport();};
  foreach(var q in new[]{b1,b2,b3,b4})beamSub.TabPages.Add(q);
  var footPage=new TabPage("Foundations (RCDC)"){BackColor=Color.White};footPage.Controls.Add(footSub);main.TabPages.Add(footPage);
  var f1=new TabPage("RCDC files"){BackColor=Color.White};var fbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(fbar,"Open RCDC HTML files…",OpenFiles);Command(fbar,"Remove selected files",()=>RemoveFiles(footFiles));Command(fbar,"Clear",()=>{footings=new FootingProject();Refill();});
  Columns(footFiles,"File","Contents","Footings","Size (MB)","Folder");f1.Controls.Add(footFiles);f1.Controls.Add(footStatus);f1.Controls.Add(fbar);
  var f2=new TabPage("Footing schedule"){BackColor=Color.White};Columns(footGrid,"Footing","Columns","Type","L × B × D (mm)","Bottom along L","Bottom along B","Top along L","Top along B","Combinations","Governing ratio","Status");f2.Controls.Add(footGrid);
  var f3=new TabPage("Calculation report"){BackColor=Color.White};var fr=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(fr,"Build report",BuildFootingReport);
  ExportMenu(fr,()=>{if(!footBuilt)BuildFootingReport();return footView.Document;},"Footing-Design-Report.pdf",footStatus);fr.Controls.Add(footSteps);fr.Controls.Add(new Label{Text="pressure rows per footing:",AutoSize=true,Padding=new Padding(0,6,0,0)});fr.Controls.Add(footRows);
  footSteps.CheckedChanged+=(s6,e6)=>footBuilt=false;footRows.ValueChanged+=(s7,e7)=>footBuilt=false;
  f3.Controls.Add(footView);f3.Controls.Add(fr);f3.VisibleChanged+=(s8,e8)=>{if(f3.Visible&&!footBuilt&&!footings.Empty)BuildFootingReport();};
  foreach(var q in new[]{f1,f2,f3})footSub.TabPages.Add(q);
  Commands();AllowDrop=true;DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};DragDrop+=(s,e)=>{var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null)OpenPaths(paths.SelectMany(Expand).ToArray());};}
 static IEnumerable<string> Expand(string path){if(Directory.Exists(path))return Directory.GetFiles(path).Where(IsHtml);return IsHtml(path)||IsStaad(path)?new[]{path}:new string[0];}
 static bool IsStaad(string f){var e=Path.GetExtension(f).ToLowerInvariant();return e==".anl"||e==".std";}
 static bool IsHtml(string f){var e=Path.GetExtension(f).ToLowerInvariant();return e==".html"||e==".htm";}
 void OpenFiles(){using(var d=new OpenFileDialog{Filter="RCDC report (*.html;*.htm)|*.html;*.htm|All files (*.*)|*.*",Multiselect=true,Title="Open the RCDC column reports"})if(d.ShowDialog(this)==DialogResult.OK)OpenPaths(d.FileNames);}
 void OpenFolder(){using(var d=new FolderBrowserDialog{Description="Folder with the RCDC column reports (HTML)"})if(d.ShowDialog(this)==DialogResult.OK)OpenPaths(Expand(d.SelectedPath).ToArray());}
 /* reading is done off the window thread (the reports can be tens of MB); the files already open stay */
 internal void OpenPaths(string[] paths){var staad=paths.Where(IsStaad).ToArray();if(staad.Length>0)OpenStaadPaths(staad);paths=paths.Where(p=>!IsStaad(p)).ToArray();paths=paths.Where(p=>!project.Files.Any(f=>string.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase))&&!beams.Files.Any(f=>string.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase))&&!footings.Files.Any(f=>string.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase))&&!slabs.Files.Any(f=>string.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase))).ToArray();if(paths.Length==0)return;
  foreach(var b in busyButtons)b.Enabled=false;UseWaitCursor=true;var target=project;var slabTarget=slabs;var beamTarget=beams;var footTarget=footings;var errors=new List<string>();
  var worker=new Thread(()=>{for(int i=0;i<paths.Length;i++){string p=paths[i];Ui(()=>status.Text="Reading "+(i+1)+" of "+paths.Length+": "+Path.GetFileName(p)+" …");
     try{string kind=FileKind(p);if(kind=="slab"){lock(slabTarget)RcdcSlabs.Read(slabTarget,p);}else if(kind=="beam"){lock(beamTarget)RcdcBeams.Read(beamTarget,p);}else if(kind=="footing"){lock(footTarget)RcdcFootings.Read(footTarget,p);}else lock(target)Rcdc.Read(target,p);}catch(Exception ex){errors.Add(Path.GetFileName(p)+": "+ex.Message);}}
    Ui(()=>{UseWaitCursor=false;foreach(var b in busyButtons)b.Enabled=true;built=false;Refill();if(project.Empty&&!slabs.Empty&&beams.Empty)main.SelectedIndex=1;if(project.Empty&&slabs.Empty&&!beams.Empty)main.SelectedIndex=2;if(project.Empty&&slabs.Empty&&beams.Empty&&!footings.Empty)main.SelectedIndex=3;if(errors.Count>0)AppMessage.Show(this,string.Join("\n",errors),"Structural Report");});}){IsBackground=true};worker.Start();}
 /* a slab design calculation is told apart by its title near the top of the file */
 static string FileKind(string path){try{using(var r=new StreamReader(path)){var buf=new char[200000];int n=r.Read(buf,0,buf.Length);var t=new string(buf,0,n);return RcdcSlabs.IsSlab(t)?"slab":RcdcBeams.IsBeam(t)?"beam":RcdcFootings.IsFooting(t)?"footing":"column";}}catch(Exception){return "column";}}
 /* the STAAD files for the beam deflection check: the .std (model and load titles) and the .ANL (MEMBER END FORCES; its input echo gives the model when no .std is open) */
 void OpenStaad(){using(var d=new OpenFileDialog{Filter="STAAD input / output (*.std;*.anl)|*.std;*.anl|All files (*.*)|*.*",Multiselect=true,Title="Open the STAAD .std and .ANL"})if(d.ShowDialog(this)==DialogResult.OK)OpenStaadPaths(d.FileNames);}
 /* the model open in STAAD.Pro (OpenSTAAD, owner 5 December 2026): its saved .std and .ANL, as with the files */
 internal void FromStaad(){var live=OpenStaadLink.Fetch(this,"Structural Report");if(live==null)return;var paths=new List<string>{live.StdPath};if(live.HasAnl)paths.Add(live.AnlPath);OpenStaadPaths(paths.ToArray());OpenStaadLink.Tell(this,"Structural Report",live);}
 void OpenStaadPaths(string[] paths){var target=beams;foreach(var b in busyButtons)b.Enabled=false;UseWaitCursor=true;var errors=new List<string>();
  var worker=new Thread(()=>{foreach(var p in paths.OrderBy(x=>Path.GetExtension(x).ToLowerInvariant()==".std"?0:1)){Ui(()=>beamStatus.Text="Reading "+Path.GetFileName(p)+" …");
    try{BeamDeflectionRc.ReadStaad(target,p,File.ReadAllText(p));}catch(Exception ex){errors.Add(Path.GetFileName(p)+": "+ex.Message);}}
   Ui(()=>{UseWaitCursor=false;foreach(var b in busyButtons)b.Enabled=true;FillDeflectionInputs();Refill();main.SelectedIndex=2;if(errors.Count>0)AppMessage.Show(this,string.Join("\n",errors),"Structural Report");});}){IsBackground=true};worker.Start();}
 bool filling;
 void FillDeflectionInputs(){filling=true;try{var s=beams.Settings;dMember.SelectedItem=s.Member;dElements.SelectedItem=s.Elements;dDist.SelectedItem=s.Distribution;dXi.SelectedIndex=Math.Max(0,new[]{2.0,1.4,1.2,1.0}.ToList().IndexOf(s.Xi));dDead.Text=s.DeadCases;dLive.Text=s.LiveCases;dSus.SelectedIndex=s.SustainedAuto?0:Math.Max(1,Array.IndexOf(BeamDeflectionSettings.SustainedChoices,F(s.SustainedLive*100,"0")+" %"));}finally{filling=false;}}
 void ReadDeflectionInputs(){var s=beams.Settings;s.Member=dMember.SelectedItem as string??s.Member;s.Elements=dElements.SelectedItem as string??s.Elements;s.Distribution=dDist.SelectedItem as string??s.Distribution;
  try{s.Xi=BeamDeflection.XiFor(dXi.SelectedItem as string);}catch(Exception){}s.DeadCases=dDead.Text.Trim();s.LiveCases=dLive.Text.Trim();s.SustainedAuto=dSus.SelectedIndex<=0;if(!s.SustainedAuto){double pc;if(double.TryParse((dSus.SelectedItem as string??"0").Replace("%","").Trim(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out pc))s.SustainedLive=pc/100;}beamBuilt=false;}
 void FillDeflection(){deflGrid.Rows.Clear();
  /* owner's screenshot (7 December 2026): an empty grid said nothing - every beam now has a row: the computed check, or the minimum depth of
     Table 409.3.1.1 with the reason the computed check could not run */
  if(beams.Empty){int e=deflGrid.Rows.Add("","","","","","","","","","","","","Open the RCDC beam design calculations (HTML) on the RCDC and STAAD files tab");deflGrid.Rows[e].DefaultCellStyle.BackColor=Color.FromArgb(255,243,205);return;}
  string why=beams.Forces==null||beams.Forces.Count==0?"no MEMBER END FORCES read from the .ANL":beams.Settings.DeadCases.Trim()==""&&beams.Settings.LiveCases.Trim()==""?"no dead / live load cases":"";
  foreach(var x in BeamReport.Ordered(beams)){var rs=BeamDeflectionRc.Check(beams,x);if(rs.Count>0){foreach(var r in rs){int i=r.Checked?deflGrid.Rows.Add(x.Level,x.Group,r.Beam,r.Members,F(r.L),F(r.Mmd,"0.0")+" / "+F(r.Mml,"0.0"),F(r.Mcr,"0.0"),F(r.DeltaL,"0.00"),F(r.LimLive,"0.0"),r.RowAfter==0?"-":F(r.LongTerm,"0.00"),r.RowAfter==0?"-":F(r.LimAfter,"0.0"),F(Math.Max(r.RatioLive,double.IsNaN(r.RatioAfter)?0:r.RatioAfter),"0.000"),r.Ok?"OK":"NOT OK")
   :MinDepthRow(x,r.Beam,r.Members,"computed check not run: "+r.Note);if(r.Checked&&!r.Ok)deflGrid.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}continue;}
   MinDepthRow(x,x.Beams,"",why!=""?why:"section (b, h, d, f'c) not read from the RCDC file");}
}
 /* without the computed 424.2 check a beam still gets the Table 409.3.1.1 minimum depth, with the reason */
 int MinDepthRow(RcdcBeam x,string beam,string members,string reason){double hmin,fyf;string dv;bool ok=BeamDeflectionRc.MinDepth(x,out hmin,out dv,out fyf);
  int k=ok?deflGrid.Rows.Add(x.Level,x.Group,beam,members,F(x.Length/1000,"0.00"),"","","","hmin = L / "+dv+(fyf!=1?" × "+F(fyf,"0.000"):"")+" = "+F(hmin,"0")+" mm","h = "+F(x.D,"0")+" mm","",F(hmin/x.D,"0.000"),(x.D>=hmin?"OK by minimum depth (409.3.1.1)":"h < hmin - computed check needed")+"; "+reason)
    :deflGrid.Rows.Add(x.Level,x.Group,beam,members,"","","","","","","","","Not checked: "+reason+"; span or depth not read");
  deflGrid.Rows[k].DefaultCellStyle.BackColor=!ok||x.D<hmin?Color.FromArgb(255,230,226):Color.FromArgb(255,248,225);return k;}
 void BuildBeamReport(){if(beams.Empty){AppMessage.Show(this,"Open the RCDC beam design calculations first (RCDC and STAAD files tab).","Structural Report");return;}ReadDeflectionInputs();
  Cursor=Cursors.WaitCursor;try{beamView.SetDocument(BeamReport.Build(beams,beamSteps.Checked).Build());beamBuilt=true;}catch(Exception ex){AppMessage.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
 static bool IsSlabFile(string path){try{using(var r=new StreamReader(path)){var buf=new char[200000];int n=r.Read(buf,0,buf.Length);return RcdcSlabs.IsSlab(new string(buf,0,n));}}catch(Exception){return false;}}
 void BuildSlabReport(){if(slabs.Empty){AppMessage.Show(this,"Open the RCDC slab design calculations first (RCDC files tab).","Structural Report");return;}
  Cursor=Cursors.WaitCursor;try{slabView.SetDocument(SlabReport.Build(slabs).Build());slabBuilt=true;}catch(Exception ex){AppMessage.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
 void Ui(Action a){try{if(IsHandleCreated&&!IsDisposed)BeginInvoke(a);}catch(Exception){}}
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)?"-":v.ToString(fmt,System.Globalization.CultureInfo.InvariantCulture);}
 /* remove opened files from the report (owner, 8 December 2026: "allow mag delete ng inuplaod na file sa structural report"): the files on disk are kept;
    the member type is read again from the files that stay, with the column group names and the deflection settings kept */
 void RemoveFiles(DataGridView grid){var picked=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(DataGridViewRow r in grid.SelectedRows){var name=Convert.ToString(r.Cells[0].Value);var dir=Convert.ToString(r.Cells[4].Value);if(name!="")picked.Add(Path.Combine(dir,name));}
  if(picked.Count==0){AppMessage.Show(this,"Select the file rows to remove first.","Structural Report");return;}
  if(AppMessage.Show(this,"Remove "+picked.Count+" file(s) from the report? The files on disk are not deleted.","Structural Report",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
  var keep=new List<string>();
  if(grid==files){keep.AddRange(project.Files.Select(f=>f.Path).Where(x=>!picked.Contains(x)));var names=new Dictionary<string,string>(project.Names);project=new RcdcProject();foreach(var kv in names)project.Names[kv.Key]=kv.Value;built=false;}
  else if(grid==slabFiles){keep.AddRange(slabs.Files.Select(f=>f.Path).Where(x=>!picked.Contains(x)));slabs=new SlabProject();slabBuilt=false;}
  else if(grid==beamFiles){keep.AddRange(beams.Files.Select(f=>f.Path).Concat(beams.StaadFiles).Where(x=>!picked.Contains(x)));var st=beams.Settings;beams=new BeamProject();beams.Settings=st;beamBuilt=false;}
  else if(grid==footFiles){keep.AddRange(footings.Files.Select(f=>f.Path).Where(x=>!picked.Contains(x)));footings=new FootingProject();footBuilt=false;}
  Refill();if(keep.Count>0)OpenPaths(keep.Where(File.Exists).ToArray());}
 void Refill(){RefillBeams();RefillFootings();RefillRest();}
 void RefillFootings(){footFiles.Rows.Clear();footGrid.Rows.Clear();footBuilt=false;footView.SetDocument(null);
  foreach(var f in footings.Files)footFiles.Rows.Add(f.Name,f.Title,footings.Footings.Count,(f.Size/1048576.0).ToString("0.0"),Path.GetDirectoryName(f.Path));
  foreach(var f in FootingReport.Ordered(footings)){string st=FootingReport.Status(f);string v;Func<string,string> bar=k=>f.Bars.TryGetValue(k,out v)?v:"";
   int i=footGrid.Rows.Add(f.Mark,f.Columns,f.Type,F(f.L,"0")+" × "+F(f.B,"0")+" × "+F(f.D,"0"),bar("Bot @ L"),bar("Bot @ B"),bar("Top @ L"),bar("Top @ B"),f.Pressures.Count,F(FootingReport.Governing(f),"0.000"),st);if(st!="OK")footGrid.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  footStatus.Text=footings.Empty?"Open the RCDC footing reports (HTML): Footing Design Summary, Footing Design Calculations and Pressure Check for all load combinations.":footings.Footings.Count+" footings from "+footings.Files.Count+" file(s); "+footings.Footings.Count(f=>f.Steps.Count>0)+" with calculations, "+footings.Footings.Count(f=>f.Pressures.Count>0)+" with the pressure check, "+footings.Combos.Count+" load combinations.";}
 void BuildFootingReport(){if(footings.Empty){AppMessage.Show(this,"Open the RCDC footing reports first (RCDC files tab).","Structural Report");return;}
  Cursor=Cursors.WaitCursor;try{footView.SetDocument(FootingReport.Build(footings,footSteps.Checked,(int)footRows.Value).Build());footBuilt=true;}catch(Exception ex){AppMessage.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
 void RefillBeams(){beamFiles.Rows.Clear();beamGrid.Rows.Clear();beamBuilt=false;beamView.SetDocument(null);
  foreach(var f in beams.Files)beamFiles.Rows.Add(f.Name,f.Title,"",(f.Size/1048576.0).ToString("0.0"),Path.GetDirectoryName(f.Path));
  foreach(var f in beams.StaadFiles){long n=0;try{n=new FileInfo(f).Length;}catch(Exception){}beamFiles.Rows.Add(Path.GetFileName(f),Path.GetExtension(f).ToLowerInvariant()==".std"?"STAAD input (model, load titles)":"STAAD output (member end forces)","",(n/1048576.0).ToString("0.0"),Path.GetDirectoryName(f));}
  foreach(var x in BeamReport.Ordered(beams)){var d=BeamDeflectionRc.Check(beams,x).Where(r=>r.Checked).ToList();double dq=d.Count==0?double.NaN:d.Max(r=>Math.Max(r.RatioLive,double.IsNaN(r.RatioAfter)?0:r.RatioAfter));
   int i=beamGrid.Rows.Add(x.Level,x.Group,x.Beams,System.Text.RegularExpressions.Regex.Replace(x.Members,@"\s*\(.*?\)",""),F(x.B,"0")+" × "+F(x.D,"0"),F(x.Length/1000),x.Bars(1),x.Bars(3),x.Bars(5),x.Stirrups(0),F(x.FlexRatio,"0.000"),F(x.ShearRatio,"0.000"),F(dq,"0.000"),BeamReport.Status(x,d));if(BeamReport.Status(x,d)!="OK")beamGrid.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  FillDeflection();var levels=beams.Beams.Select(x=>x.Level).Distinct().Count();
  beamStatus.Text=beams.Empty&&beams.StaadFiles.Count==0?"Open the RCDC beam design calculations (HTML) of every floor. Deflection: the RCDC files alone give the minimum depth check (Table 409.3.1.1); add the STAAD .ANL (with the .std) only for the computed check (424.2).":
   beams.Beams.Count+" beam designs ("+beams.Beams.Sum(x=>x.BeamNames().Count)+" beams) on "+levels+" level(s) from "+beams.Files.Count+" RCDC file(s).  STAAD: "+(beams.Forces==null?"none (optional) - deflection by the minimum depth of Table 409.3.1.1; open the .ANL (and .std) for the computed check of 424.2.":beams.Forces.Count+" member end force rows, "+(beams.Model==null?0:beams.Model.Members.Count)+" members; dead "+(beams.Settings.DeadCases==""?"-":beams.Settings.DeadCases)+", live "+(beams.Settings.LiveCases==""?"-":beams.Settings.LiveCases)+".");}
 void RefillRest(){slabFiles.Rows.Clear();slabGrid.Rows.Clear();slabBuilt=false;slabView.SetDocument(null);
  foreach(var f in slabs.Files)slabFiles.Rows.Add(f.Name,f.Title,slabs.Slabs.Count,(f.Size/1048576.0).ToString("0.0"),Path.GetDirectoryName(f.Path));
  foreach(var x in SlabGroups.Ordered(slabs).SelectMany(g=>g.Value)){Func<string,string> bars=k=>{var b=x.Steel.FirstOrDefault(y=>SlabReport.Part(y)==k);return b==null?"":RcdcSlab.Bars(b);};
   int i=slabGrid.Rows.Add(x.Group,x.Mark,x.Value("Level"),F(x.Lx),F(x.Ly),F(x.H),x.Value("Span"),bars("SB"),bars("ST"),bars("LB"),bars("LT"),bars("D"),F(x.SteelRatio),F(x.ShearRatio));
   slabGrid.Rows[i].Tag=x;if(x.SteelRatio>1||x.ShearRatio>1)slabGrid.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  slabStatus.Text=slabs.Empty?"Open the RCDC slab design calculations (HTML), or drop them on this window.":slabs.Slabs.Count+" slabs ("+slabs.Slabs.Count(x=>x.TwoWay)+" two-way, "+slabs.Slabs.Count(x=>!x.TwoWay)+" one-way) from "+slabs.Files.Count+" file(s).";
  files.Rows.Clear();groups.Rows.Clear();designs.Rows.Clear();joints.Rows.Clear();built=false;view.SetDocument(null);
  foreach(var f in project.Files)files.Rows.Add(f.Name,f.Kind==RcdcKind.Unknown?"Not recognised: "+f.Title:f.Title,f.Tables,(f.Size/1048576.0).ToString("0.0"),Path.GetDirectoryName(f.Path));
  ColumnReport.MakeMarks(project);foreach(var g in project.Groups)foreach(var r in g.Rows){int i=groups.Rows.Add(ColumnReport.Mark(g.Wall,g.Columns),g.Name,g.FrameType,r.Level,r.Size,r.Main,r.Links,F(r.P),F(r.Mx),F(r.My),F(r.Pt),F(r.Ratio));groups.Rows[i].Tag=ColumnReport.Key(g.Wall,g.Columns);if(r.Ratio>1)groups.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  foreach(var d in project.Designs){var set=project.CombSetFor(d);designs.Rows.Add(d.Columns,d.Wall,d.Level,d.Kind,d.Value("Reinforcement Provided"),d.Value("Provided Links"),d.Value("Load Combination"),d.Value("MRes"),d.Value("( φ ) MCap"),d.Value("Capacity Ratio value"),set==null?"-":set.Rows.Count.ToString());}
  foreach(var j in project.Joints){double fd=j.Flexure.Select(x=>x.RatioD).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioD).Min(),fb=j.Flexure.Select(x=>x.RatioB).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioB).Min();double vj=j.Shear.Where(s=>s.PhiVn>0).Select(s=>s.Vj/s.PhiVn).DefaultIfEmpty(double.NaN).Max();
   int i=joints.Rows.Add(j.Column,j.Level,j.Below+" / "+j.Above,j.Beams.Count,F(j.MnbD),F(j.MnbB),F(j.MncD),F(j.MncB),F(fd),F(fb),F(vj));if(fd<1.2||fb<1.2||vj>1)joints.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  var kinds=project.Files.GroupBy(f=>f.Kind).ToDictionary(g=>g.Key,g=>g.Count());Func<RcdcKind,string> has=k=>kinds.ContainsKey(k)?"✓":"—";
  status.Text=project.Files.Count==0?"Open the RCDC column reports (HTML) - Design Summary, Design Calculations, Column Beam Joint Checks, Joint Flexure Check and Design for all load combinations (every part); or drop them on this window.":
   "Summary "+has(RcdcKind.Summary)+"   Calculations "+has(RcdcKind.Calculations)+"   Joint checks "+has(RcdcKind.JointChecks)+"   Joint flexure "+has(RcdcKind.JointFlexure)+"   All combinations "+(kinds.ContainsKey(RcdcKind.AllCombinations)?kinds[RcdcKind.AllCombinations]+" part(s)":"—")+
   "\n"+project.Groups.Count+" column groups, "+project.Designs.Count+" designs by level, "+project.Joints.Count+" joints, "+project.Combos.Count+" load combinations, "+project.CombSets.Sum(s=>s.Rows.Count)+" all-combination rows.";}
 internal ColumnReportOptions Options(){return new ColumnReportOptions{Steps=steps.Checked,Joints=jointDetails.Checked,JointCombos=jointCombos.Checked,Governing=governing.Checked,GoverningRows=(int)governingRows.Value};}
 void BuildReport(){if(project.Empty){AppMessage.Show(this,"Open the RCDC column reports first (RCDC files tab).","Structural Report");return;}
  Cursor=Cursors.WaitCursor;try{view.SetDocument(ColumnReport.Build(project,Options()).Build());built=true;}catch(Exception ex){AppMessage.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
 internal RcdcProject Project{get{return project;}}
 /* Export ▾ > Export PDF… (the report drawing is not thread safe, so the PDF is written here with a wait cursor; the status line names the file) */
 void ExportMenu(FlowLayoutPanel bar,Func<CalculationDocument> doc,string fileName,Label note){var menu=new ContextMenuStrip();
  menu.Items.Add("Export PDF…",null,(s,e)=>{CalculationDocument d;try{d=doc();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Structural Report");return;}if(d==null)return;
   string path;using(var dialog=new SaveFileDialog{Filter="PDF|*.pdf",FileName=fileName,OverwritePrompt=true}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;path=dialog.FileName;}
   string was=note.Text;note.Text="Saving the PDF ("+d.Sheets.Count+" pages)…";note.Refresh();Cursor=Cursors.WaitCursor;
   try{d.WritePdf(path);note.Text="PDF saved: "+path;}catch(Exception ex){note.Text=was;AppMessage.Show(this,"The PDF was not saved: "+ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}});
  var ex0=new Button{Text="Export  ▾",AutoSize=true};ex0.Click+=(s,e)=>menu.Show(ex0,new Point(0,ex0.Height));bar.Controls.Add(ex0);busyButtons.Add(ex0);}
 List<RcdcSlab> SelectedSlabs(){var l=new List<RcdcSlab>();foreach(DataGridViewRow r in slabGrid.SelectedRows){var x=r.Tag as RcdcSlab;if(x!=null&&!l.Contains(x))l.Add(x);}
  foreach(DataGridViewCell c in slabGrid.SelectedCells){var x=slabGrid.Rows[c.RowIndex].Tag as RcdcSlab;if(x!=null&&!l.Contains(x))l.Add(x);}return slabs.Slabs.Where(l.Contains).ToList();}
 void GroupSlabs(){var sel=SelectedSlabs();if(sel.Count==0){AppMessage.Show(this,"Select the slabs of the group first (Ctrl / Shift click the rows).","Group slabs");return;}
  string first=sel.Select(x=>x.Group).FirstOrDefault(g=>g!="");string name=AskName("Group slabs","Group name for "+sel.Count+" slab(s): "+string.Join(", ",sel.Take(12).Select(x=>x.Mark))+(sel.Count>12?" …":""),first??SlabGroups.NextName(slabs,sel));
  if(name==null)return;foreach(var x in sel)x.Group=name;Refill();}
 List<string> SelectedKeys(){var l=new List<string>();foreach(DataGridViewCell c in groups.SelectedCells){var k=groups.Rows[c.RowIndex].Tag as string;if(k!=null&&!l.Contains(k))l.Add(k);}return l;}
 void RenameColumnGroup(){var keys=SelectedKeys();if(keys.Count!=1){AppMessage.Show(this,"Select one column group to rename.","Rename group");return;}
  ColumnReport.MakeMarks(project);var g=project.Groups.First(x=>ColumnReport.Key(x.Wall,x.Columns)==keys[0]);
  string name=AskName("Rename group","Name of column group "+g.Name+" (empty = automatic name):",ColumnReport.Mark(g.Wall,g.Columns));if(name==null)return;
  if(name=="")project.Names.Remove(keys[0]);else project.Names[keys[0]]=name;Refill();}
 /* a small name box; null = cancelled */
 string AskName(string title,string prompt,string initial){using(var f=new Form{Text=title,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,ClientSize=new Size(440,128),BackColor=Color.White}){
  var l=new Label{Text=prompt,Left=12,Top=10,Width=416,Height=36};var t=new TextBox{Text=initial??"",Left=12,Top=50,Width=416};var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Left=262,Top=86,Width=80};var no=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,Left=348,Top=86,Width=80};
  f.Controls.AddRange(new Control[]{l,t,ok,no});f.AcceptButton=ok;f.CancelButton=no;return f.ShowDialog(this)==DialogResult.OK?t.Text.Trim():null;}}
}
}
