using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Windows.Forms;using System.Xml;
namespace BeamScheduleFormatter {
/* the STAAD workspace in the project file and as its own file (owner, 8 December 2026: "Ayusin mo lahat ng tabs sheets workspaces"): the .std text,
   the Beam Offsets settings and eccentric beams, and the Floor Diaphragm choice, LL3 and the openings picked on the plan (*.staad.xml) */
partial class BeamOffsetForm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal string ModelText{get{return model.Text;}}
 internal void WriteState(XmlElement e){var d=e.OwnerDocument;e.SetAttribute("top",top.Checked?"1":"0");e.SetAttribute("rigid",rigid.Checked?"1":"0");e.SetAttribute("runs",RunBox.SelectedIndex.ToString(Ci));
  foreach(var b in beams.Where(x=>x.Eccentric||x.Side!=0||x.FlushColumn!=0)){var x=d.CreateElement("Beam");x.SetAttribute("no",b.No.ToString(Ci));x.SetAttribute("eccentric",b.Eccentric?"1":"0");x.SetAttribute("side",b.Side.ToString(Ci));x.SetAttribute("flush",b.FlushColumn.ToString(Ci));e.AppendChild(x);}}
 internal void ReadState(XmlElement e,string text){top.Checked=e==null||e.GetAttribute("top")!="0";rigid.Checked=e==null||e.GetAttribute("rigid")!="0";int run;RunBox.SelectedIndex=e!=null&&int.TryParse(e.GetAttribute("runs"),NumberStyles.Integer,Ci,out run)&&run>=0&&run<RunBox.Items.Count?run:0;
  model.Text=text??"";if(model.Text.Trim()==""){beams=new List<OffsetBeam>();staad=null;plan.Selected.Clear();Levels();Fill();Generate();return;}ReadModel(false);
  if(e!=null){var byNo=beams.ToDictionary(b=>b.No);foreach(XmlElement x in e.SelectNodes("Beam")){int no,side,flush;OffsetBeam b;if(!int.TryParse(x.GetAttribute("no"),NumberStyles.Integer,Ci,out no)||!byNo.TryGetValue(no,out b))continue;
    b.Eccentric=x.GetAttribute("eccentric")=="1";if(int.TryParse(x.GetAttribute("side"),NumberStyles.Integer,Ci,out side))b.Side=side;if(int.TryParse(x.GetAttribute("flush"),NumberStyles.Integer,Ci,out flush))b.FlushColumn=flush;}}
  Fill();Generate();}
}
partial class FloorDiaphragmForm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal void WriteState(XmlElement e){var d=e.OwnerDocument;e.SetAttribute("kind",KindBox.SelectedIndex.ToString(Ci));e.SetAttribute("storage",storage.Checked?"1":"0");
  foreach(var q in Picked){var x=d.CreateElement("Opening");x.SetAttribute("level",q[0].ToString("R",Ci));x.SetAttribute("x",q[1].ToString("R",Ci));x.SetAttribute("z",q[2].ToString("R",Ci));e.AppendChild(x);}}
 internal void ReadState(XmlElement e,string text){Picked.Clear();int k;
  if(e!=null){foreach(XmlElement x in e.SelectNodes("Opening")){double l,px,pz;if(double.TryParse(x.GetAttribute("level"),NumberStyles.Float,Ci,out l)&&double.TryParse(x.GetAttribute("x"),NumberStyles.Float,Ci,out px)&&double.TryParse(x.GetAttribute("z"),NumberStyles.Float,Ci,out pz))Picked.Add(new[]{l,px,pz});}}
  var keep=staad;staad=null;/* no recalculation while the choices are set */
  storage.Checked=e!=null&&e.GetAttribute("storage")=="1";KindBox.SelectedIndex=e!=null&&int.TryParse(e.GetAttribute("kind"),NumberStyles.Integer,Ci,out k)&&k>=0&&k<KindBox.Items.Count?k:0;staad=keep;
  model.Text=text??"";if(model.Text.Trim()!="")Read(false);}
}
partial class StaadToolsForm {
 string savedXml;readonly Label state=new Label{AutoSize=true,ForeColor=PowTheme.Muted,Margin=new Padding(12,10,0,0)};
 void Commands(){ProjectSave.Track(this);var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Padding=new Padding(8,4,8,4)};
  bar.Controls.Add(ScopeBar.Save(this,"STAAD",SaveProjectAll,"Save the STAAD work only (separate file)…",SaveSeparate,"Open a separate STAAD work file…",OpenSeparate,36));
  bar.Controls.Add(ScopeBar.Print(this,"STAAD",()=>new[]{ScopeBar.P("Nothing to print here: copy the STAAD text (MEMBER OFFSET / FLOOR DIAPHRAGM) into STAAD",null)},36));
  bar.Controls.Add(state);Controls.Add(bar);TopTabLayout.Register(bar,this);Shown+=(s,e)=>{if(savedXml==null)savedXml=Xml();};}
 internal string Xml(){try{var d=new XmlDocument();var root=d.CreateElement("StaadWork");root.SetAttribute("version",Engine.Version);d.AppendChild(root);
   var m=d.CreateElement("Model");m.InnerText=Offsets.ModelText.Replace("\r\n","\n");root.AppendChild(m);
   var o=d.CreateElement("BeamOffsets");Offsets.WriteState(o);root.AppendChild(o);var f=d.CreateElement("FloorDiaphragm");Diaphragm.WriteState(f);root.AppendChild(f);return d.OuterXml;}catch(Exception){return "";}}
 void Write(string path){string xml=Xml();if(xml=="")throw new IOException("The STAAD work could not be written.");var d=new XmlDocument();d.LoadXml(xml);d.Save(path);savedXml=xml;}
 /* opens a *.staad.xml (project part or separate file) */
 internal void OpenFile(string path){var d=new XmlDocument();d.LoadXml(DesignLoadsLink.XmlTextSafe(File.ReadAllText(path)));var root=d.DocumentElement;if(root==null||root.Name!="StaadWork")throw new InvalidDataException("This is not a DTCE STAAD work file.");
  var m=root.SelectSingleNode("Model");string text=m==null?"":m.InnerText.Replace("\r\n","\n").Replace("\n","\r\n");
  Offsets.ReadState(root.SelectSingleNode("BeamOffsets") as XmlElement,text);Diaphragm.ReadState(root.SelectSingleNode("FloorDiaphragm") as XmlElement,text);savedXml=Xml();state.Text=Path.GetFileName(path);}
 void SaveSeparate(){using(var d=new SaveFileDialog{Filter="STAAD work (*.staad.xml)|*.staad.xml|XML (*.xml)|*.xml",FileName="STAAD-work.staad.xml"})if(d.ShowDialog(this)==DialogResult.OK){var x=new XmlDocument();x.LoadXml(Xml());x.Save(d.FileName);state.Text="Saved "+Path.GetFileName(d.FileName)+" (separate file)";}}
 void OpenSeparate(){using(var d=new OpenFileDialog{Filter="STAAD work (*.staad.xml)|*.staad.xml|XML (*.xml)|*.xml|All files|*.*"})if(d.ShowDialog(this)==DialogResult.OK)OpenFile(d.FileName);}
 async void SaveProjectAll(){string msg=await ProjectSave.SaveAll(this);bool ok=msg!=""&&!msg.Contains("Not saved");if(msg=="")msg="Not saved (cancelled).";state.Text=SaveToast.Short(msg,ok);SaveToast.Show(this,msg,ok);}
 public string ProjectKind{get{return "staad";}}
 public string WorkspaceName{get{return "STAAD";}}
 public bool CanSaveToProject{get{return !ViewOnly.IsLocked(this)&&Offsets.ModelText.Trim()!="";}}
 public bool ProjectDirty{get{return Xml()!=savedXml;}}
 public System.Threading.Tasks.Task SaveToProject(string path){Write(path);ProjectFiles.Remember("staad",path);return System.Threading.Tasks.Task.FromResult(0);}
}
}
