using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Rate settings (owner, 3 December 2026: "export lahat ng settings dupa na nabago para import ng mga ibang users at magsasave na lang agad
   sa app nila. Para di na everytime sa microsoft store pa iupdate"): the values changed in Labor, PERR, CMPD, Indirect Cost, the Hauling
   sheets and every DUPA are exported as one *.powrates.xml. Another user imports it once: it is kept in Documents\DTCE Tool Kit\POW
   (RateSettings.powrates.xml, untouched by app updates) and laid over the built-in template every time a POW opens, as if the template
   had them. A POW file's own typed values still win. DUPA prices stay linked (they are not typed in a DUPA). */
sealed partial class PowWorkbookForm {
 internal static string RateSettingsPath{get{return Path.Combine(DataFolder,"RateSettings.powrates.xml");}}
 const string RatesFilter="POW rate settings (*.powrates.xml)|*.powrates.xml|All files|*.*";
 int defaultsApplied;string defaultsFrom;
 internal static bool IsRateSheet(WbBook b,WbSheet s){if(s==null)return false;string n=s.Name.Trim();
  if(n.Equals("Labor",StringComparison.OrdinalIgnoreCase)||n.Equals("PERR",StringComparison.OrdinalIgnoreCase)||n.Equals("CMPD",StringComparison.OrdinalIgnoreCase)||n.Equals("Indirect Cost",StringComparison.OrdinalIgnoreCase)||n.StartsWith("Hauling",StringComparison.OrdinalIgnoreCase))return true;
  WbTable t;if(b!=null&&b.Tables.TryGetValue("Table1237823",out t)&&string.Equals(t.Sheet,n,StringComparison.OrdinalIgnoreCase))return true;return PowRateLinks.IsDupa(s);}
 static bool RateKey(WbBook b,string at,out WbSheet s,out int r,out int c){s=null;r=c=0;int bang=at.LastIndexOf('!');if(bang<=0)return false;s=b.Sheet(at.Substring(0,bang));return s!=null&&WbBook.ParseA1(at.Substring(bang+1),out r,out c)&&IsRateSheet(b,s)&&!PowRateLinks.Locked(s,r,c);}
 /* the imported settings: read on the loading thread, laid over the template before the project's own values */
 internal static int ApplyRateSettings(WbBook b,Dictionary<string,object> values){if(b==null||values==null)return 0;int n=0;
  foreach(var kv in values){WbSheet s;int r,c;if(!RateKey(b,kv.Key,out s,out r,out c))continue;var cell=s.GetOrAdd(r,c);if(cell.Formula!=null||cell.ArrayMaster!=null||cell.IsArrayMaster)continue;
   object v=kv.Value;if(PowRateLinks.IsVatCell(b,s,c)&&r>2)v=VatValue(v);cell.Cached=v;n++;/* a picked rate (name) links the unit cost to that name */if(c==PowRateLinks.NameCol&&PowRateLinks.IsDupa(s))PowRateLinks.Relink(b,s,r);}return n;}
 internal static Dictionary<string,object> ReadRateSettings(){var p=RateSettingsPath;if(!File.Exists(p))return null;try{return ReadProject(p);}catch(Exception){return null;}}
 /* imported settings + the rate values changed in this POW */
 Dictionary<string,object> CurrentRateSettings(){var all=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);var d=ReadRateSettings();if(d!=null)foreach(var kv in d){WbSheet s;int r,c;if(RateKey(book,kv.Key,out s,out r,out c))all[kv.Key]=kv.Value;}
  foreach(var kv in edits){WbSheet s;int r,c;if(RateKey(book,kv.Key,out s,out r,out c))all[kv.Key]=kv.Value;}
  return all;}
 /* one file for other users (*.powsettings, a zip): RateSettings.powrates.xml and, when this computer uses its own POW workbook (new DUPA
    sheets, changed sheets), that workbook too. Importing it puts both in Documents\DTCE Tool Kit\POW. */
 const string PackFilter="POW settings (*.powsettings)|*.powsettings|POW rate settings only (*.powrates.xml)|*.powrates.xml|All files|*.*";
 void ExportRateSettings(){if(book==null)return;var values=CurrentRateSettings();string wb=CustomTemplatePath;
  if(values.Count==0&&wb==null){AppMessage.Show(this,"Nothing to export yet: no rate, CMPD, PERR, Labor or DUPA value is changed and the built-in POW workbook is used.",Text);return;}
  using(var d=new SaveFileDialog{Title="Export POW settings",Filter="POW settings (*.powsettings)|*.powsettings",FileName="POW-settings-"+DateTime.Now.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+".powsettings",OverwritePrompt=true}){if(d.ShowDialog(this)!=DialogResult.OK)return;
   try{WritePack(d.FileName,ProjectXml(values,"rate settings"),wb);}catch(Exception ex){AppMessage.Show(this,"Not exported: "+ex.Message,Text);return;}
   status.Text="Exported "+values.Count+" rate setting(s)"+(wb!=null?" and the POW workbook with its DUPA sheets":"")+" to "+Path.GetFileName(d.FileName)+". Other users: Import POW settings.";}}
 internal static void WritePack(string path,string ratesXml,string workbook){string tmp=path+".tmp";if(File.Exists(tmp))File.Delete(tmp);
  using(var fs=new FileStream(tmp,FileMode.CreateNew))using(var z=new System.IO.Compression.ZipArchive(fs,System.IO.Compression.ZipArchiveMode.Create)){
   var e=z.CreateEntry("RateSettings.powrates.xml");using(var w=new StreamWriter(e.Open(),new System.Text.UTF8Encoding(false)))w.Write(ratesXml);
   if(workbook!=null){var we=z.CreateEntry("PowWorkbook"+Path.GetExtension(workbook).ToLowerInvariant());using(var o=we.Open())using(var i=File.OpenRead(workbook))i.CopyTo(o);}}
  if(File.Exists(path))File.Delete(path);File.Move(tmp,path);}
 /* reads a package: the rate settings and, if any, the workbook bytes with their extension */
 internal static Dictionary<string,object> ReadPack(string path,out byte[] workbook,out string ext){workbook=null;ext=null;
  if(!path.EndsWith(".powsettings",StringComparison.OrdinalIgnoreCase))return ReadProject(path);var values=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
  using(var fz=File.OpenRead(path))using(var z=new System.IO.Compression.ZipArchive(fz,System.IO.Compression.ZipArchiveMode.Read))foreach(var e in z.Entries){string n=e.FullName;
   if(n.Equals("RateSettings.powrates.xml",StringComparison.OrdinalIgnoreCase)){string tmp=Path.GetTempFileName();try{using(var o=File.Create(tmp))using(var i=e.Open())i.CopyTo(o);values=ReadProject(tmp);}finally{try{File.Delete(tmp);}catch(IOException){}}}
   else if(n.Equals("PowWorkbook.xlsm",StringComparison.OrdinalIgnoreCase)||n.Equals("PowWorkbook.xlsx",StringComparison.OrdinalIgnoreCase)){if(e.Length>200L*1024*1024)throw new Exception("The POW workbook in the file is too large.");using(var ms=new MemoryStream()){using(var i=e.Open())i.CopyTo(ms);workbook=ms.ToArray();}ext=Path.GetExtension(n).ToLowerInvariant();}}
  return values;}
 void ImportRateSettings(){if(book==null)return;string file;using(var d=new OpenFileDialog{Title="Import POW settings",Filter=PackFilter}){if(d.ShowDialog(this)!=DialogResult.OK)return;file=d.FileName;}
  Dictionary<string,object> values;byte[] wb;string ext;try{values=ReadPack(file,out wb,out ext);}catch(Exception ex){AppMessage.Show(this,ex.Message,Text);return;}
  if(wb!=null){try{WbBook.Load(new MemoryStream(wb));}catch(Exception ex){AppMessage.Show(this,"The POW workbook in "+Path.GetFileName(file)+" cannot be opened: "+ex.Message,Text);return;}}
  if(values.Count==0&&wb==null){AppMessage.Show(this,Path.GetFileName(file)+" has no POW settings.",Text);return;}
  if(AppMessage.Show(this,"Use "+Path.GetFileName(file)+" for every POW on this computer?\r\n"+(values.Count>0?values.Count+" rate setting(s)":"No rate settings")+(wb!=null?" and its own POW workbook (DUPA sheets)":"")+". They replace the settings imported before; values typed in a POW file still win.",Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
  if(!ConfirmDiscard())return;
  try{Directory.CreateDirectory(DataFolder);
   if(wb!=null){string target=Path.Combine(DataFolder,"PowWorkbook"+ext);foreach(var old in new[]{"PowWorkbook.xlsm","PowWorkbook.xlsx"}){var p=Path.Combine(DataFolder,old);if(File.Exists(p)&&!string.Equals(p,target,StringComparison.OrdinalIgnoreCase))File.Delete(p);}File.WriteAllBytes(target+".tmp",wb);if(File.Exists(target))File.Delete(target);File.Move(target+".tmp",target);}
   if(values.Count>0)PowProjectFileWriter.AtomicWrite(RateSettingsPath,ProjectXml(values,Path.GetFileName(file)));else if(File.Exists(RateSettingsPath))File.Delete(RateSettingsPath);}
  catch(Exception ex){AppMessage.Show(this,"Not imported: "+ex.Message,Text);return;}
  LoadTemplate(projectPath);}
 void RemoveRateSettings(){if(!File.Exists(RateSettingsPath)){AppMessage.Show(this,"No rate settings are imported; the POW uses the built-in rates.",Text);return;}
  if(AppMessage.Show(this,"Go back to the built-in rates (remove the imported rate settings)?"+(CustomTemplatePath!=null?"\r\nThe POW workbook in use stays; File > Use another POW workbook changes it.":""),Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK||!ConfirmDiscard())return;
  try{File.Delete(RateSettingsPath);}catch(Exception ex){AppMessage.Show(this,ex.Message,Text);return;}LoadTemplate(projectPath);}
 string RateSettingsNote(){return defaultsApplied>0?"; "+defaultsApplied+" imported rate setting(s)"+(string.IsNullOrEmpty(defaultsFrom)?"":" ("+defaultsFrom+")"):"";}
 static string RateSettingsSource(){try{var doc=new System.Xml.XmlDocument{XmlResolver=null};using(var r=System.Xml.XmlReader.Create(RateSettingsPath,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(r);return doc.DocumentElement==null?"":doc.DocumentElement.GetAttribute("template");}catch(Exception){return "";}}
}
}
