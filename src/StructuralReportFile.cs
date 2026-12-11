using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Threading;using System.Windows.Forms;using System.Xml;
namespace BeamScheduleFormatter {
/* the Structural Report in the project file and as its own file (owner, 8 December 2026: "Ayusin mo lahat ng tabs sheets workspaces"): the RCDC and
   STAAD files it read (by path - the RCDC reports are the owner's project data and stay where they are, never copied into the file), the column group
   names, the slab groups, the deflection settings and the report options (*.structural.xml). Opening reads the files again; missing ones are named
   and kept in the list. One command row at the top: Save ▾ and Print ▾ (each report). */
partial class StructuralReportForm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 string savedXml;readonly List<string> missing=new List<string>();
 void Commands(){ProjectSave.Track(this);var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Padding=new Padding(8,4,8,4)};
  bar.Controls.Add(ScopeBar.Save(this,"Structural Report",SaveProjectAll,"Save the Structural Report only (separate file)…",SaveSeparate,"Open a separate Structural Report file…",OpenSeparate,36));
  bar.Controls.Add(ScopeBar.Print(this,"Structural Report",PrintItems,36));Controls.Add(bar);TopTabLayout.Register(bar,this);Shown+=(s,e)=>{if(savedXml==null)savedXml=Xml();};}
 /* the report of the open main tab first, then the others that have their files */
 IEnumerable<KeyValuePair<string,Action>> PrintItems(){var all=new List<Tuple<int,string,bool,Action>>{
   Tuple.Create(0,"Column report",!project.Empty,(Action)(()=>Show(()=>{if(!built)BuildReport();return view.Document;}))),
   Tuple.Create(1,"Slab report",!slabs.Empty,(Action)(()=>Show(()=>{if(!slabBuilt)BuildSlabReport();return slabView.Document;}))),
   Tuple.Create(2,"Beam report",!beams.Empty,(Action)(()=>Show(()=>{if(!beamBuilt)BuildBeamReport();return beamView.Document;}))),
   Tuple.Create(3,"Foundation report",!footings.Empty,(Action)(()=>Show(()=>{if(!footBuilt)BuildFootingReport();return footView.Document;}))),
   Tuple.Create(4,"Mat foundation report (SFA)",sfa!=null,(Action)(()=>Show(()=>{if(!sfaBuilt)BuildSfaReport();return sfaView.Document;})))};
  int open=main.SelectedIndex;var list=new List<KeyValuePair<string,Action>>();var cur=all.FirstOrDefault(t=>t.Item1==open);
  if(cur!=null)list.Add(ScopeBar.P("This report ("+cur.Item2.ToLowerInvariant()+")…",cur.Item3?cur.Item4:null));
  var rest=all.Where(t=>t.Item1!=open).ToList();if(rest.Count>0){list.Add(ScopeBar.Line);foreach(var t in rest)list.Add(ScopeBar.P(t.Item2+"…",t.Item3?t.Item4:null));}
  if(all.All(t=>!t.Item3)){list.Add(ScopeBar.Line);list.Add(ScopeBar.P("Open the RCDC or SFA files first",null));}return list;}
 void Show(Func<CalculationDocument> doc){var d=doc();if(d!=null)CalculationReportView.ShowReport(this,d);}
 IEnumerable<string> Paths(){return project.Files.Concat(slabs.Files).Concat(beams.Files).Concat(footings.Files).Select(f=>f.Path).Concat(beams.StaadFiles).Concat(sfaPath!=null?new[]{sfaPath}:new string[0]).Concat(missing).Distinct(StringComparer.OrdinalIgnoreCase);}
 internal string Xml(){try{var d=new XmlDocument();var root=d.CreateElement("StructuralReport");root.SetAttribute("version",Engine.Version);d.AppendChild(root);
   foreach(var p in Paths()){var f=d.CreateElement("File");f.SetAttribute("path",p);root.AppendChild(f);}
   foreach(var kv in project.Names.OrderBy(k=>k.Key,StringComparer.Ordinal)){var n=d.CreateElement("GroupName");n.SetAttribute("key",kv.Key);n.SetAttribute("name",kv.Value);root.AppendChild(n);}
   foreach(var x in slabs.Slabs.Where(x=>x.Group!="")){var g=d.CreateElement("SlabGroup");g.SetAttribute("slab",x.Mark);g.SetAttribute("group",x.Group);root.AppendChild(g);}
   var s=beams.Settings;var e=d.CreateElement("Deflection");e.SetAttribute("member",s.Member);e.SetAttribute("elements",s.Elements);e.SetAttribute("distribution",s.Distribution);e.SetAttribute("dead",s.DeadCases);e.SetAttribute("live",s.LiveCases);
   e.SetAttribute("xi",s.Xi.ToString("R",Ci));e.SetAttribute("sustained",s.SustainedLive.ToString("R",Ci));e.SetAttribute("sustainedAuto",s.SustainedAuto?"1":"0");root.AppendChild(e);
   var o=d.CreateElement("Options");o.SetAttribute("jointDetails",B(jointDetails));o.SetAttribute("jointCombos",B(jointCombos));o.SetAttribute("governing",B(governing));
   o.SetAttribute("governingRows",governingRows.Value.ToString(Ci));o.SetAttribute("footRows",footRows.Value.ToString(Ci));root.AppendChild(o);
   return d.OuterXml;}catch(Exception){return "";}}
 static string B(CheckBox c){return c.Checked?"1":"0";}
 void Write(string path){string xml=Xml();if(xml=="")throw new IOException("The Structural Report could not be written.");var d=new XmlDocument();d.LoadXml(xml);d.Save(path);savedXml=xml;}
 /* opens a *.structural.xml (project part or separate file): the files are read again off the window thread, then the names, groups and settings are put back */
 internal void OpenFile(string path){var d=new XmlDocument();d.LoadXml(DesignLoadsLink.XmlTextSafe(File.ReadAllText(path)));var root=d.DocumentElement;if(root==null||root.Name!="StructuralReport")throw new InvalidDataException("This is not a DTCE Structural Report file.");
  var files=root.SelectNodes("File").Cast<XmlElement>().Select(x=>x.GetAttribute("path")).Where(p=>p!="").ToList();
  project=new RcdcProject();slabs=new SlabProject();beams=new BeamProject();footings=new FootingProject();missing.Clear();built=slabBuilt=beamBuilt=footBuilt=false;
  missing.AddRange(files.Where(p=>!File.Exists(p)));var here=files.Where(File.Exists).ToArray();
  var p0=project;var s0=slabs;var b0=beams;var f0=footings;var errors=new List<string>();
  var sfaFile=here.FirstOrDefault(IsPdf);here=here.Where(x=>!IsPdf(x)).ToArray();sfa=null;sfaPath=null;
  Action read=()=>{foreach(var p in here.Where(x=>!IsStaad(x))){try{string kind=FileKind(p);if(kind=="slab")RcdcSlabs.Read(s0,p);else if(kind=="beam")RcdcBeams.Read(b0,p);else if(kind=="footing")RcdcFootings.Read(f0,p);else Rcdc.Read(p0,p);}catch(Exception ex){errors.Add(Path.GetFileName(p)+": "+ex.Message);}}
   foreach(var p in here.Where(IsStaad).OrderBy(x=>Path.GetExtension(x).ToLowerInvariant()==".std"?0:1)){try{BeamDeflectionRc.ReadStaad(b0,p,File.ReadAllText(p));}catch(Exception ex){errors.Add(Path.GetFileName(p)+": "+ex.Message);}}};
  Action done=()=>{if(project!=p0)return;/* another file was opened meanwhile */
   foreach(XmlElement n in root.SelectNodes("GroupName"))if(n.GetAttribute("key")!="")project.Names[n.GetAttribute("key")]=n.GetAttribute("name");
   var groups=root.SelectNodes("SlabGroup").Cast<XmlElement>().GroupBy(x=>x.GetAttribute("slab")).ToDictionary(g=>g.Key,g=>g.Last().GetAttribute("group"));foreach(var x in slabs.Slabs){string g;if(groups.TryGetValue(x.Mark,out g))x.Group=g;}
   var e=root.SelectSingleNode("Deflection") as XmlElement;if(e!=null){var s=beams.Settings;s.Member=e.GetAttribute("member");s.Elements=e.GetAttribute("elements");s.Distribution=e.GetAttribute("distribution");
    if(e.HasAttribute("dead"))s.DeadCases=e.GetAttribute("dead");if(e.HasAttribute("live"))s.LiveCases=e.GetAttribute("live");double v;if(double.TryParse(e.GetAttribute("xi"),NumberStyles.Float,Ci,out v))s.Xi=v;
    if(double.TryParse(e.GetAttribute("sustained"),NumberStyles.Float,Ci,out v))s.SustainedLive=v;s.SustainedAuto=e.GetAttribute("sustainedAuto")!="0";}
   var o=root.SelectSingleNode("Options") as XmlElement;if(o!=null){Set(jointDetails,o,"jointDetails");Set(jointCombos,o,"jointCombos");Set(governing,o,"governing");
    decimal n;if(decimal.TryParse(o.GetAttribute("governingRows"),NumberStyles.Number,Ci,out n))governingRows.Value=Math.Max(governingRows.Minimum,Math.Min(governingRows.Maximum,n));if(decimal.TryParse(o.GetAttribute("footRows"),NumberStyles.Number,Ci,out n))footRows.Value=Math.Max(footRows.Minimum,Math.Min(footRows.Maximum,n));}
   built=slabBuilt=beamBuilt=footBuilt=false;FillDeflectionInputs();Refill();UseWaitCursor=false;foreach(var b in busyButtons)b.Enabled=true;
   main.SelectedIndex=!project.Empty?0:!slabs.Empty?1:!beams.Empty?2:!footings.Empty?3:main.SelectedIndex;savedXml=Xml();
   var notes=new List<string>();if(missing.Count>0)notes.Add("Not found (moved or deleted; kept in the list):\n"+string.Join("\n",missing.Select(m=>"• "+m)));if(errors.Count>0)notes.Add("Not read:\n"+string.Join("\n",errors.Select(m=>"• "+m)));
   if(sfaFile!=null)OpenSfa(sfaFile);else RefillSfa();
   if(notes.Count>0)AppMessage.Show(this,string.Join("\n\n",notes),"Structural Report");};
  if(!IsHandleCreated){read();done();return;}
  foreach(var b in busyButtons)b.Enabled=false;UseWaitCursor=true;status.Text="Reading the "+here.Length+" file(s) of "+Path.GetFileName(path)+" …";Refill();
  new Thread(()=>{read();Ui(done);}){IsBackground=true}.Start();}
 static void Set(CheckBox c,XmlElement o,string name){if(o.HasAttribute(name))c.Checked=o.GetAttribute(name)=="1";}
 void SaveSeparate(){using(var d=new SaveFileDialog{Filter="Structural Report (*.structural.xml)|*.structural.xml|XML (*.xml)|*.xml",FileName="Structural-Report.structural.xml"})if(d.ShowDialog(this)==DialogResult.OK){var x=new XmlDocument();x.LoadXml(Xml());x.Save(d.FileName);status.Text="Saved "+Path.GetFileName(d.FileName)+" (separate file). It lists the RCDC / STAAD files by their folder; keep them there.";}}
 void OpenSeparate(){using(var d=new OpenFileDialog{Filter="Structural Report (*.structural.xml)|*.structural.xml|XML (*.xml)|*.xml|All files|*.*"})if(d.ShowDialog(this)==DialogResult.OK)OpenFile(d.FileName);}
 async void SaveProjectAll(){string msg=await ProjectSave.SaveAll(this);bool ok=msg!=""&&!msg.Contains("Not saved");if(msg=="")msg="Not saved (cancelled).";status.Text=SaveToast.Short(msg,ok);SaveToast.Show(this,msg,ok);}
 public string ProjectKind{get{return "structural";}}
 public string WorkspaceName{get{return "Structural Report";}}
 public bool CanSaveToProject{get{return !ViewOnly.IsLocked(this)&&Paths().Any();}}
 public bool ProjectDirty{get{return Xml()!=savedXml;}}
 public System.Threading.Tasks.Task SaveToProject(string path){Write(path);ProjectFiles.Remember("structural",path);return System.Threading.Tasks.Task.FromResult(0);}
}
}
