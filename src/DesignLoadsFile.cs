using System;using System.Collections.Generic;using System.Linq;using System.Xml;
namespace BeamScheduleFormatter {
/* One file for the Design Loads tab (owner, 26 November 2026: "isang xml sheet na lang yung design loads"): <DesignLoads> holds the
   <DesignSheet> of Dead Loads, Live Loads, Wind, Earthquake and Load Combinations. Sheets not yet opened keep their part until they open;
   single-sheet files of these five still open into their sheet. */
static class DesignLoadsFile {
 internal static readonly string[] Kinds={"Dead-Loads","Live-Loads","Wind-Design","RSA-Curve","Load-Combinations"};
 static readonly Dictionary<string,DesignSheetForm> open=new Dictionary<string,DesignSheetForm>();
 static readonly Dictionary<string,string> pending=new Dictionary<string,string>();
 internal static int Count;
 internal static void Register(DesignSheetForm f){open[f.Kind]=f;}
 internal static void Unregister(DesignSheetForm f){DesignSheetForm cur;if(open.TryGetValue(f.Kind,out cur)&&cur==f)open.Remove(f.Kind);}
 internal static bool ApplyPending(DesignSheetForm f){string xml;if(!pending.TryGetValue(f.Kind,out xml))return false;pending.Remove(f.Kind);try{f.Restore(xml);}catch(Exception){}return true;}
 internal static void Clear(){pending.Clear();savedParts=null;savedStamp=null;}
 /* a sheet opened again while the project file is open takes its own part of the saved Design Loads (owner, 1 December 2026: "kapag clinose ko
    yung workspace while still open yung file ... nawawala"); the other open sheets are left as they are */
 internal static bool LoadOne(string path,DesignSheetForm f){string xml;if(!SavedParts(path).TryGetValue(f.Kind,out xml))return false;f.Restore(xml);return true;}
 /* the parts of the saved Design Loads working copy, read again only when the file changed */
 static Dictionary<string,string> savedParts;static string savedStamp;
 static Dictionary<string,string> SavedParts(string path){var none=new Dictionary<string,string>();try{if(path==null||!System.IO.File.Exists(path))return none;string stamp=path+"|"+System.IO.File.GetLastWriteTimeUtc(path).Ticks;if(stamp==savedStamp&&savedParts!=null)return savedParts;
   var doc=new XmlDocument{XmlResolver=null};using(var r=XmlReader.Create(new System.IO.StringReader(DesignLoadsLink.XmlTextSafe(System.IO.File.ReadAllText(path))),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(r);
   var parts=new Dictionary<string,string>();var list=doc.DocumentElement.Name=="DesignLoads"?doc.DocumentElement.SelectNodes("DesignSheet").Cast<XmlElement>().ToList():new List<XmlElement>{doc.DocumentElement};foreach(var e in list){string k=e.GetAttribute("type");if(Kinds.Contains(k))parts[k]=e.OuterXml;}
   savedParts=parts;savedStamp=stamp;return parts;}catch(Exception){return none;}}
 /* the open sheets' current inputs, plus the parts kept for sheets not opened since */
 internal static string Bundle(){var doc=new XmlDocument();var root=doc.CreateElement("DesignLoads");root.SetAttribute("version","1");doc.AppendChild(root);Count=0;
  foreach(var k in Kinds){string xml=null;DesignSheetForm f;if(open.TryGetValue(k,out f)&&!f.IsDisposed)xml=f.Snapshot();else pending.TryGetValue(k,out xml);/* a sheet closed since keeps its saved part */if(xml==null)SavedParts(ProjectPackage.WorkingIfOpen("design:loads")).TryGetValue(k,out xml);if(xml==null)continue;
   /* a sheet holding a character XML cannot carry (0x05 from a pasted .ANL; owner, 30 November 2026: "hexadecimal value 0x05, is an invalid character") still loads */var part=new XmlDocument{XmlResolver=null};using(var pr=XmlReader.Create(new System.IO.StringReader(DesignLoadsLink.XmlTextSafe(xml)),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))part.Load(pr);root.AppendChild(doc.ImportNode(part.DocumentElement,true));Count++;}
  using(var w=new System.IO.StringWriter()){doc.Save(w);return w.ToString();}}
 /* a Design Loads file into all five sheets, or a single sheet into its own */
 internal static string Open(string xml,DesignSheetForm from){var doc=new XmlDocument{XmlResolver=null};using(var reader=XmlReader.Create(new System.IO.StringReader(DesignLoadsLink.XmlTextSafe(xml)),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(reader);
  var parts=doc.DocumentElement.Name=="DesignLoads"?doc.DocumentElement.SelectNodes("DesignSheet").Cast<XmlElement>().ToList():new List<XmlElement>{doc.DocumentElement};
  if(doc.DocumentElement.Name!="DesignLoads"&&doc.DocumentElement.Name!="DesignSheet")throw new Exception("Choose a Design Loads or design-sheet file.");
  var done=new List<string>();var errors=new List<string>();
  foreach(var e in parts){string k=e.GetAttribute("type");if(!Kinds.Contains(k)){errors.Add(k+" is not a Design Loads sheet");continue;}
   DesignSheetForm f;if(open.TryGetValue(k,out f)&&!f.IsDisposed){try{f.Restore(e.OuterXml);done.Add(Name(k));}catch(Exception ex){errors.Add(Name(k)+": "+ex.Message);}}else{pending[k]=e.OuterXml;done.Add(Name(k)+" (when opened)");}}
  return "Opened: "+(done.Count==0?"nothing":string.Join(", ",done))+(errors.Count>0?". Not opened: "+string.Join("; ",errors):"")+".";}
 static string Name(string k){return k=="Dead-Loads"?"Dead Loads":k=="Live-Loads"?"Live Loads":k=="Wind-Design"?"Wind Load":k=="RSA-Curve"?"Earthquake Load":"Load Combinations";}
}
/* the Earthquake Load sheet's seismic values for the Load Combinations sheet (owner, 26 November 2026: "inputs for seismic are connected to
   earthquake load") */
sealed class EarthquakeLinkData {public double Ca,I,Omega,Rho,R,Na=1,Nv=1;/* Method A period and hn (0 = not saved) */public double T,Hn;public int Zone,Soil;public DateTime Saved;}
static class EarthquakeLink {
 static readonly System.Globalization.CultureInfo Ci=System.Globalization.CultureInfo.InvariantCulture;
 static string FilePath{get{return System.IO.Path.Combine(LinkFolder.Path,"earthquake-link.xml");}}
 internal static void Save(StaticLateralResult s){Save(s,0);}
 /* soil = STAAD STYP (1 SA ... 5 SE), 0 = not known */
 internal static void Save(StaticLateralResult s,int soil){try{new System.Xml.Linq.XElement("EarthquakeLink",new System.Xml.Linq.XAttribute("na",s.Na.ToString("R",Ci)),new System.Xml.Linq.XAttribute("nv",s.Nv.ToString("R",Ci)),new System.Xml.Linq.XAttribute("soil",soil),new System.Xml.Linq.XAttribute("ca",s.Ca.ToString("R",Ci)),new System.Xml.Linq.XAttribute("i",s.I.ToString("R",Ci)),new System.Xml.Linq.XAttribute("omega",s.Omega.ToString("R",Ci)),new System.Xml.Linq.XAttribute("rho",s.Rho.ToString("R",Ci)),new System.Xml.Linq.XAttribute("r",s.R.ToString("R",Ci)),new System.Xml.Linq.XAttribute("zone",s.Zone),new System.Xml.Linq.XAttribute("t",s.T.ToString("R",Ci)),new System.Xml.Linq.XAttribute("hn",s.Hn.ToString("R",Ci)),new System.Xml.Linq.XAttribute("saved",DateTime.Now.ToString("o",Ci))).Save(FilePath);}catch(Exception){}}
 internal static EarthquakeLinkData Load(){try{if(!System.IO.File.Exists(FilePath))return null;var x=System.Xml.Linq.XElement.Load(FilePath);Func<string,double> d=n=>double.Parse((string)x.Attribute(n),Ci);
   return new EarthquakeLinkData{Ca=d("ca"),I=d("i"),Omega=d("omega"),Rho=d("rho"),R=d("r"),Zone=(int)d("zone"),Na=x.Attribute("na")!=null?d("na"):1,Nv=x.Attribute("nv")!=null?d("nv"):1,Soil=x.Attribute("soil")!=null?(int)d("soil"):0,T=x.Attribute("t")!=null?d("t"):0,Hn=x.Attribute("hn")!=null?d("hn"):0,Saved=DateTime.Parse((string)x.Attribute("saved"),Ci,System.Globalization.DateTimeStyles.RoundtripKind)};}catch(Exception){return null;}}
}
}
namespace BeamScheduleFormatter {
/* values passed between the Design Loads sheets (owner, 26 November 2026: "link mo lahat ng kailangan inputs sa isat isa"): a small file per
   sheet in the shared Links folder, so the link also holds across sessions */
/* the link files between the design sheets belong to the current project (owner, 29 November 2026: "bakit kapag nag sasave ako ng bago may na
   input ng default?"; "yung coordinates?"): Links\<project>\ for a project, Links\ without one - a new project no longer gets the site,
   model or weights of the last one */
static class LinkFolder {
 static string cachedKey;static DateTime cachedStamp;static string cachedFolder;
 internal static string Root{get{return SharedData.Folder("Links",System.IO.Path.Combine("DTCE Tool Kit","Links"));}}
 internal static string Path{get{string root=Root;string info=System.IO.Path.Combine(ProjectInfoStore.DirectoryPath,"ProjectInformation.xml");DateTime stamp;try{stamp=System.IO.File.Exists(info)?System.IO.File.GetLastWriteTimeUtc(info):DateTime.MinValue;}catch(Exception){stamp=DateTime.MinValue;}
   if(cachedFolder!=null&&stamp==cachedStamp&&cachedKey!=null)return cachedFolder;string key="";try{var p=ProjectInfoStore.Read();key=ProjectLibrary.Key(p).Trim();}catch(Exception){}
   string folder=key.Length>0?System.IO.Path.Combine(root,Hash(key)):Unsaved;try{System.IO.Directory.CreateDirectory(folder);}catch(Exception){folder=root;}cachedKey=key;cachedStamp=stamp;cachedFolder=folder;return folder;}}
 /* a workspace opened without a saved project keeps its links in Links\Unsaved, emptied once each time the app starts (owner, 29 November 2026:
    "meron pa din values yung Latitude and Longitude sa windload and EQ"; "dapat blangko ito") - the shared Links folder kept the last site for
    every new project; the first save with project details takes them into the project's own folder (AdoptUnsaved) */
 static bool unsavedCleared;
 internal static string Unsaved{get{string u=System.IO.Path.Combine(Root,"Unsaved");if(!unsavedCleared){unsavedCleared=true;ClearUnsaved(u);}return u;}}
 static void ClearUnsaved(string u){try{if(System.IO.Directory.Exists(u))foreach(var f in System.IO.Directory.GetFiles(u))try{System.IO.File.Delete(f);}catch(Exception){}}catch(Exception){}}
 /* a new, unsaved project is started: nothing from the last one */
 internal static void NewUnsaved(){unsavedCleared=true;ClearUnsaved(System.IO.Path.Combine(Root,"Unsaved"));cachedFolder=null;}
 internal static void AdoptUnsaved(ProjectInformation to){try{string key=ProjectLibrary.Key(to).Trim();if(key.Length==0)return;string a=System.IO.Path.Combine(Root,"Unsaved"),b=System.IO.Path.Combine(Root,Hash(key));if(!System.IO.Directory.Exists(a))return;
   System.IO.Directory.CreateDirectory(b);foreach(var f in System.IO.Directory.GetFiles(a)){string t=System.IO.Path.Combine(b,System.IO.Path.GetFileName(f));try{if(System.IO.File.Exists(t))System.IO.File.Delete(t);System.IO.File.Move(f,t);}catch(Exception){}}cachedFolder=null;}catch(Exception){}}
 static string Hash(string key){using(var sha=System.Security.Cryptography.SHA256.Create()){var b=sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key));return "P-"+BitConverter.ToString(b,0,8).Replace("-","");}}
 internal static void Reset(){cachedFolder=null;}
 /* a renamed project keeps its links */
 internal static void Rename(ProjectInformation from,ProjectInformation to){try{string a=System.IO.Path.Combine(Root,Hash(ProjectLibrary.Key(from).Trim())),b=System.IO.Path.Combine(Root,Hash(ProjectLibrary.Key(to).Trim()));if(a==b||!System.IO.Directory.Exists(a))return;
   System.IO.Directory.CreateDirectory(b);foreach(var f in System.IO.Directory.GetFiles(a)){string t=System.IO.Path.Combine(b,System.IO.Path.GetFileName(f));if(!System.IO.File.Exists(t))System.IO.File.Move(f,t);}cachedFolder=null;}catch(Exception){}}
}
static class DesignLoadsLink {
 static string PathOf(string name){return System.IO.Path.Combine(LinkFolder.Path,name+"-link.xml");}
 /* characters XML cannot hold (a NUL or end-of-file mark in a pasted .std) stopped the whole link from being written */
 /* a whole XML text cleaned before it is parsed: characters XML cannot carry, raw or as character references (.NET wrote 0x05 of a pasted .ANL
    as "&#x5;" in files saved by v13.0.5; owner, 30 November 2026: "hexadecimal value 0x05, is an invalid character. Line 3560, position 4") */
 internal static string XmlTextSafe(string xml){if(xml==null)return "";xml=System.Text.RegularExpressions.Regex.Replace(xml,@"&#(x[0-9A-Fa-f]+|[0-9]+);",m=>{string t=m.Groups[1].Value;int c;bool ok=t[0]=='x'?int.TryParse(t.Substring(1),System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out c):int.TryParse(t,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out c);
   if(!ok)return "";if(c>0xFFFF)return m.Value;return System.Xml.XmlConvert.IsXmlChar((char)c)?m.Value:"";});return XmlSafe(xml);}
 internal static string XmlSafe(string v){if(v==null)return "";if(v.All(System.Xml.XmlConvert.IsXmlChar))return v;var b=new System.Text.StringBuilder(v.Length);for(int i=0;i<v.Length;i++){char c=v[i];if(System.Xml.XmlConvert.IsXmlChar(c))b.Append(c);else if(char.IsHighSurrogate(c)&&i+1<v.Length&&char.IsLowSurrogate(v[i+1])){b.Append(c).Append(v[i+1]);i++;}else if(c=='\t')b.Append(c);}return b.ToString();}
 internal static void Set(string name,System.Collections.Generic.Dictionary<string,string> values){try{var x=new System.Xml.Linq.XElement("Link",new System.Xml.Linq.XAttribute("saved",DateTime.Now.ToString("o",System.Globalization.CultureInfo.InvariantCulture)));
   /* line breaks (wind load cases) as U+2028: an attribute turns a plain line break into a space */foreach(var kv in values)if(kv.Key!="saved")x.Add(new System.Xml.Linq.XAttribute(/* keys like "+X" are not XML names */System.Xml.XmlConvert.EncodeLocalName(kv.Key),XmlSafe((kv.Value??"").Replace("\r","").Replace("\n","\u2028"))));var path=PathOf(name);if(System.IO.File.Exists(path)){var old=System.Xml.Linq.XElement.Load(path);bool same=values.Where(kv=>kv.Key!="saved").All(kv=>(string)old.Attribute(System.Xml.XmlConvert.EncodeLocalName(kv.Key))==XmlSafe((kv.Value??"").Replace("\r","").Replace("\n","\u2028")));if(same)return;}x.Save(path);}catch(Exception){}}
 internal static void Remove(string name){try{var path=PathOf(name);if(System.IO.File.Exists(path))System.IO.File.Delete(path);}catch(Exception){}}
 internal static System.Collections.Generic.Dictionary<string,string> Get(string name){try{var path=PathOf(name);if(!System.IO.File.Exists(path))return null;var x=System.Xml.Linq.XElement.Load(path);return x.Attributes().Where(a=>a.Name.LocalName!="saved").ToDictionary(a=>System.Xml.XmlConvert.DecodeName(a.Name.LocalName),a=>a.Value.Replace("\u2028","\n"));}catch(Exception){return null;}}
}
}
