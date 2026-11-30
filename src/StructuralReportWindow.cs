using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Threading;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the Structural Report workspace (owner, 30 November 2026: "ANOTHER WORKSPACE STRUCTURAL REPORT. THIS IS FOR COLUMN REPORT GENERATOR ALL ARE INPUTS FROM
   STAAD"): main tab Columns (RCDC) - the RCDC HTML reports are opened (several at once, a report split in parts is opened part by part), read,
   listed, and set out as one illustrated column report (ColumnReport) to print or save as PDF. More member types can follow as main tabs. */
sealed class StructuralReportForm:Form {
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
 static DataGridView Grid(){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,SelectionMode=DataGridViewSelectionMode.FullRowSelect};return g;}
 static void Columns(DataGridView g,params string[] names){foreach(var n in names)g.Columns.Add(n,n);GridAppearance.Apply(g);}
 Button Command(FlowLayoutPanel bar,string text,Action act){var b=new Button{Text=text,AutoSize=true};b.Click+=(s,e)=>act();bar.Controls.Add(b);busyButtons.Add(b);return b;}
 public StructuralReportForm(){AppBrand.Apply(this);Text="Structural Report";ClientSize=new Size(1320,860);
  var colsPage=new TabPage("Columns (RCDC)"){BackColor=Color.White};colsPage.Controls.Add(sub);main.TabPages.Add(colsPage);Controls.Add(main);
  var p1=new TabPage("RCDC files"){BackColor=Color.White};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(bar,"Open RCDC HTML files…",OpenFiles);Command(bar,"Open folder…",OpenFolder);Command(bar,"Clear",()=>{project=new RcdcProject();Refill();});
  Columns(files,"File","Contents","Tables","Size (MB)","Folder");p1.Controls.Add(files);p1.Controls.Add(status);p1.Controls.Add(bar);
  var p2=new TabPage("Column schedule"){BackColor=Color.White};Columns(groups,"Column group / wall","Frame type","Level","Size (mm)","Main bars","Links","P (kN)","Mx (kNm)","My (kNm)","Pt %","Ratio");p2.Controls.Add(groups);
  var p3=new TabPage("Design by level"){BackColor=Color.White};Columns(designs,"Columns","Wall","Level","Kind","Reinforcement","Links","Critical combination","MRes (kNm)","φMcap (kNm)","Ratio","All-combination rows");p3.Controls.Add(designs);
  var p4=new TabPage("Joints"){BackColor=Color.White};Columns(joints,"Column","Level","Below / above","Beams","ΣMnb D","ΣMnb B","ΣMnc D","ΣMnc B","Min Mnc/Mnb D","Min Mnc/Mnb B","Max Vj/φVn");p4.Controls.Add(joints);
  var p5=new TabPage("Calculation report"){BackColor=Color.White};var rbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=74,Padding=new Padding(6),WrapContents=true};
  Command(rbar,"Build report",BuildReport);Command(rbar,"Print / Save PDF…",()=>{if(!built)BuildReport();if(view.Document!=null)try{CalculationReportView.ShowReport(this,view.Document);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Structural Report");}});
  foreach(Control c in new Control[]{steps,jointDetails,jointCombos,governing})rbar.Controls.Add(c);rbar.Controls.Add(new Label{Text="rows per level:",AutoSize=true,Padding=new Padding(0,6,0,0)});rbar.Controls.Add(governingRows);
  foreach(var c in new[]{steps,jointDetails,jointCombos,governing})c.CheckedChanged+=(s,e)=>built=false;governingRows.ValueChanged+=(s,e)=>built=false;
  p5.Controls.Add(view);p5.Controls.Add(rbar);p5.VisibleChanged+=(s,e)=>{if(p5.Visible&&!built&&!project.Empty)BuildReport();};
  foreach(var p in new[]{p1,p2,p3,p4,p5})sub.TabPages.Add(p);
  var slabPage=new TabPage("Slabs (RCDC)"){BackColor=Color.White};slabPage.Controls.Add(slabSub);main.TabPages.Add(slabPage);
  var q1=new TabPage("RCDC files"){BackColor=Color.White};var qbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(qbar,"Open RCDC HTML files…",OpenFiles);Command(qbar,"Clear",()=>{slabs=new SlabProject();Refill();});
  Columns(slabFiles,"File","Contents","Slabs","Size (MB)","Folder");q1.Controls.Add(slabFiles);q1.Controls.Add(slabStatus);q1.Controls.Add(qbar);
  var q2=new TabPage("Slab schedule"){BackColor=Color.White};Columns(slabGrid,"Slab","Level","Lx (m)","Ly (m)","h (mm)","Span","Short bottom","Short top","Long bottom","Long top","Distribution","As req / prov","Vu / φVc");q2.Controls.Add(slabGrid);
  var q3=new TabPage("Calculation report"){BackColor=Color.White};var qr=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  Command(qr,"Build report",BuildSlabReport);Command(qr,"Print / Save PDF…",()=>{if(!slabBuilt)BuildSlabReport();if(slabView.Document!=null)try{CalculationReportView.ShowReport(this,slabView.Document);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Structural Report");}});
  q3.Controls.Add(slabView);q3.Controls.Add(qr);q3.VisibleChanged+=(s2,e2)=>{if(q3.Visible&&!slabBuilt&&!slabs.Empty)BuildSlabReport();};
  foreach(var q in new[]{q1,q2,q3})slabSub.TabPages.Add(q);
  AllowDrop=true;DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};DragDrop+=(s,e)=>{var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(paths!=null)OpenPaths(paths.SelectMany(Expand).ToArray());};}
 static IEnumerable<string> Expand(string path){if(Directory.Exists(path))return Directory.GetFiles(path).Where(IsHtml);return IsHtml(path)?new[]{path}:new string[0];}
 static bool IsHtml(string f){var e=Path.GetExtension(f).ToLowerInvariant();return e==".html"||e==".htm";}
 void OpenFiles(){using(var d=new OpenFileDialog{Filter="RCDC report (*.html;*.htm)|*.html;*.htm|All files (*.*)|*.*",Multiselect=true,Title="Open the RCDC column reports"})if(d.ShowDialog(this)==DialogResult.OK)OpenPaths(d.FileNames);}
 void OpenFolder(){using(var d=new FolderBrowserDialog{Description="Folder with the RCDC column reports (HTML)"})if(d.ShowDialog(this)==DialogResult.OK)OpenPaths(Expand(d.SelectedPath).ToArray());}
 /* reading is done off the window thread (the reports can be tens of MB); the files already open stay */
 internal void OpenPaths(string[] paths){paths=paths.Where(p=>!project.Files.Any(f=>string.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase))&&!slabs.Files.Any(f=>string.Equals(f.Path,p,StringComparison.OrdinalIgnoreCase))).ToArray();if(paths.Length==0)return;
  foreach(var b in busyButtons)b.Enabled=false;UseWaitCursor=true;var target=project;var slabTarget=slabs;var errors=new List<string>();
  var worker=new Thread(()=>{for(int i=0;i<paths.Length;i++){string p=paths[i];Ui(()=>status.Text="Reading "+(i+1)+" of "+paths.Length+": "+Path.GetFileName(p)+" …");
     try{if(IsSlabFile(p)){lock(slabTarget)RcdcSlabs.Read(slabTarget,p);}else lock(target)Rcdc.Read(target,p);}catch(Exception ex){errors.Add(Path.GetFileName(p)+": "+ex.Message);}}
    Ui(()=>{UseWaitCursor=false;foreach(var b in busyButtons)b.Enabled=true;built=false;Refill();if(!slabs.Empty&&project.Empty)main.SelectedIndex=1;if(errors.Count>0)MessageBox.Show(this,string.Join("\n",errors),"Structural Report");});}){IsBackground=true};worker.Start();}
 /* a slab design calculation is told apart by its title near the top of the file */
 static bool IsSlabFile(string path){try{using(var r=new StreamReader(path)){var buf=new char[200000];int n=r.Read(buf,0,buf.Length);return RcdcSlabs.IsSlab(new string(buf,0,n));}}catch(Exception){return false;}}
 void BuildSlabReport(){if(slabs.Empty){MessageBox.Show(this,"Open the RCDC slab design calculations first (RCDC files tab).","Structural Report");return;}
  Cursor=Cursors.WaitCursor;try{slabView.SetDocument(SlabReport.Build(slabs).Build());slabBuilt=true;}catch(Exception ex){MessageBox.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
 void Ui(Action a){try{if(IsHandleCreated&&!IsDisposed)BeginInvoke(a);}catch(Exception){}}
 static string F(double v,string fmt="0.##"){return double.IsNaN(v)?"-":v.ToString(fmt,System.Globalization.CultureInfo.InvariantCulture);}
 void Refill(){slabFiles.Rows.Clear();slabGrid.Rows.Clear();slabBuilt=false;slabView.SetDocument(null);
  foreach(var f in slabs.Files)slabFiles.Rows.Add(f.Name,f.Title,slabs.Slabs.Count,(f.Size/1048576.0).ToString("0.0"),Path.GetDirectoryName(f.Path));
  foreach(var x in slabs.Slabs){Func<string,string> bars=k=>{var b=x.Steel.FirstOrDefault(y=>SlabReport.Part(y)==k);return b==null?"":RcdcSlab.Bars(b);};
   int i=slabGrid.Rows.Add(x.Mark,x.Value("Level"),F(x.Lx),F(x.Ly),F(x.H),x.Value("Span"),bars("SB"),bars("ST"),bars("LB"),bars("LT"),bars("D"),F(x.SteelRatio),F(x.ShearRatio));
   if(x.SteelRatio>1||x.ShearRatio>1)slabGrid.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  slabStatus.Text=slabs.Empty?"Open the RCDC slab design calculations (HTML), or drop them on this window.":slabs.Slabs.Count+" slabs ("+slabs.Slabs.Count(x=>x.TwoWay)+" two-way, "+slabs.Slabs.Count(x=>!x.TwoWay)+" one-way) from "+slabs.Files.Count+" file(s).";
  files.Rows.Clear();groups.Rows.Clear();designs.Rows.Clear();joints.Rows.Clear();built=false;view.SetDocument(null);
  foreach(var f in project.Files)files.Rows.Add(f.Name,f.Kind==RcdcKind.Unknown?"Not recognised: "+f.Title:f.Title,f.Tables,(f.Size/1048576.0).ToString("0.0"),Path.GetDirectoryName(f.Path));
  foreach(var g in project.Groups)foreach(var r in g.Rows){int i=groups.Rows.Add(g.Name,g.FrameType,r.Level,r.Size,r.Main,r.Links,F(r.P),F(r.Mx),F(r.My),F(r.Pt),F(r.Ratio));if(r.Ratio>1)groups.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  foreach(var d in project.Designs){var set=project.CombSetFor(d);designs.Rows.Add(d.Columns,d.Wall,d.Level,d.Kind,d.Value("Reinforcement Provided"),d.Value("Provided Links"),d.Value("Load Combination"),d.Value("MRes"),d.Value("( φ ) MCap"),d.Value("Capacity Ratio value"),set==null?"-":set.Rows.Count.ToString());}
  foreach(var j in project.Joints){double fd=j.Flexure.Select(x=>x.RatioD).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioD).Min(),fb=j.Flexure.Select(x=>x.RatioB).Where(x=>!double.IsNaN(x)).DefaultIfEmpty(j.RatioB).Min();double vj=j.Shear.Where(s=>s.PhiVn>0).Select(s=>s.Vj/s.PhiVn).DefaultIfEmpty(double.NaN).Max();
   int i=joints.Rows.Add(j.Column,j.Level,j.Below+" / "+j.Above,j.Beams.Count,F(j.MnbD),F(j.MnbB),F(j.MncD),F(j.MncB),F(fd),F(fb),F(vj));if(fd<1.2||fb<1.2||vj>1)joints.Rows[i].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  var kinds=project.Files.GroupBy(f=>f.Kind).ToDictionary(g=>g.Key,g=>g.Count());Func<RcdcKind,string> has=k=>kinds.ContainsKey(k)?"✓":"—";
  status.Text=project.Files.Count==0?"Open the RCDC column reports (HTML) - Design Summary, Design Calculations, Column Beam Joint Checks, Joint Flexure Check and Design for all load combinations (every part); or drop them on this window.":
   "Summary "+has(RcdcKind.Summary)+"   Calculations "+has(RcdcKind.Calculations)+"   Joint checks "+has(RcdcKind.JointChecks)+"   Joint flexure "+has(RcdcKind.JointFlexure)+"   All combinations "+(kinds.ContainsKey(RcdcKind.AllCombinations)?kinds[RcdcKind.AllCombinations]+" part(s)":"—")+
   "\n"+project.Groups.Count+" column groups, "+project.Designs.Count+" designs by level, "+project.Joints.Count+" joints, "+project.Combos.Count+" load combinations, "+project.CombSets.Sum(s=>s.Rows.Count)+" all-combination rows.";}
 internal ColumnReportOptions Options(){return new ColumnReportOptions{Steps=steps.Checked,Joints=jointDetails.Checked,JointCombos=jointCombos.Checked,Governing=governing.Checked,GoverningRows=(int)governingRows.Value};}
 void BuildReport(){if(project.Empty){MessageBox.Show(this,"Open the RCDC column reports first (RCDC files tab).","Structural Report");return;}
  Cursor=Cursors.WaitCursor;try{view.SetDocument(ColumnReport.Build(project,Options()).Build());built=true;}catch(Exception ex){MessageBox.Show(this,ex.Message,"Structural Report");}finally{Cursor=Cursors.Default;}}
 internal RcdcProject Project{get{return project;}}
}
}
