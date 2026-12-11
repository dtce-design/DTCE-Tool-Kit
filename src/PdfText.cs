using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.IO.Compression;using System.Linq;using System.Text;
namespace BeamScheduleFormatter {
/* A small PDF text reader (owner, 11 December 2026: "yung kayang basahin yung pdf igenerate ng app" - the STAAD Foundation Advanced report PDF, about
   1 GB / 117,768 pages). Reads the cross-reference (tables or streams, object streams), walks the pages, inflates FlateDecode content streams and maps
   the glyph codes through each font's ToUnicode CMap. Text comes back as positioned runs and as lines (runs on one baseline, left to right).
   The file is read at random through one FileStream, so only the objects asked for are read: a page can be read only in part (Prefix) to tell what
   it is before reading all of it. Read only - nothing is written. */
sealed class PdfRun {public float X,Y,Size;public string Text="";public bool Bold;}
sealed class PdfLine {public float Y;public readonly List<PdfRun> Runs=new List<PdfRun>();
 public string Text{get{var sb=new StringBuilder();PdfRun last=null;foreach(var r in Runs){if(last!=null)sb.Append(r.X-(last.X+Width(last))>last.Size*1.2?"\t":" ");sb.Append(r.Text);last=r;}return sb.ToString();}}
 /* a rough advance (average glyph 0.5 em) - only to tell a column gap from a word gap */
 internal static float Width(PdfRun r){return r.Text.Length*r.Size*0.5f;}
 public string[] Cells{get{return Text.Split('\t').Select(x=>x.Trim()).ToArray();}}}
sealed class PdfRef {public int Num,Gen;public override string ToString(){return Num+" "+Gen+" R";}}
sealed class PdfName {public string Name;public override string ToString(){return "/"+Name;}}
sealed class PdfStream {public Dictionary<string,object> Dict;public long Offset;public byte[] Raw;}
sealed class PdfOp {public string Name;}
sealed class PdfText:IDisposable {
 readonly FileStream fs;readonly Dictionary<int,long> offsets=new Dictionary<int,long>();readonly Dictionary<int,int[]> inStream=new Dictionary<int,int[]>();
 readonly Dictionary<int,object> cache=new Dictionary<int,object>();readonly Dictionary<int,Dictionary<int,object>> objStms=new Dictionary<int,Dictionary<int,object>>();
 readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();Dictionary<string,object> trailer;List<Page> pages;
 internal sealed class Page {public object Contents;public Dictionary<string,object> Resources;}
 sealed class Font {public int Bytes=1;public Dictionary<int,string> Map=new Dictionary<int,string>();public bool Bold;}
 public PdfText(string path){fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1<<16,FileOptions.RandomAccess);try{ReadXref();}catch{offsets.Clear();inStream.Clear();ScanObjects();}}
 public void Dispose(){fs.Dispose();}
 public long Length{get{return fs.Length;}}
 public int PageCount{get{return Pages().Count;}}
 /* ---- low level ---- */
 byte[] ReadAt(long pos,int n){var b=new byte[Math.Max(0,(int)Math.Min(n,fs.Length-pos))];fs.Position=pos;int got=0;while(got<b.Length){int k=fs.Read(b,got,b.Length-got);if(k<=0)break;got+=k;}return b;}
 void ReadXref(){var tail=ReadAt(Math.Max(0,fs.Length-2048),2048);var s=Encoding.ASCII.GetString(tail);int i=s.LastIndexOf("startxref",StringComparison.Ordinal);if(i<0)throw new InvalidDataException("no startxref");
  long pos=long.Parse(new string(s.Substring(i+9).SkipWhile(char.IsWhiteSpace).TakeWhile(char.IsDigit).ToArray()),CultureInfo.InvariantCulture);var seen=new HashSet<long>();
  while(pos>0&&seen.Add(pos)){var head=Encoding.ASCII.GetString(ReadAt(pos,16));Dictionary<string,object> tr;if(head.TrimStart().StartsWith("xref"))tr=XrefTable(pos);else tr=XrefStream(pos);if(trailer==null)trailer=tr;
   object prev;pos=tr.TryGetValue("XRefStm",out prev)&&!seen.Contains(Convert.ToInt64(prev))?Convert.ToInt64(prev):-1;if(pos>0){var t2=XrefStream(pos);seen.Add(pos);}
   pos=tr.TryGetValue("Prev",out prev)?Convert.ToInt64(prev):-1;}
  if(trailer==null||!trailer.ContainsKey("Root"))throw new InvalidDataException("no trailer");}
 Dictionary<string,object> XrefTable(long pos){var p=new Parser(this,pos);p.Word();/*xref*/while(true){p.Skip();var c=p.Peek();if(c=='t')break;int first=(int)p.Number();int count=(int)p.Number();p.SkipLine();
   var block=ReadAt(p.Pos,count*20);for(int k=0;k<count;k++){var line=Encoding.ASCII.GetString(block,k*20,Math.Min(20,block.Length-k*20));if(line.Length<18)break;int num=first+k;
    if(line[17]=='n'&&!offsets.ContainsKey(num)&&!inStream.ContainsKey(num))offsets[num]=long.Parse(line.Substring(0,10),CultureInfo.InvariantCulture);}
   p.Pos+=count*20;/* some writers end entries with a single byte: resync on the next digit or 't' */p.Skip();}
  p.Word();/*trailer*/return (Dictionary<string,object>)p.Object();}
 Dictionary<string,object> XrefStream(long pos){var p=new Parser(this,pos);p.Number();p.Number();p.Word();var st=(PdfStream)p.Object(pos);var d=st.Dict;var data=Decode(st,int.MaxValue);
  var w=((List<object>)d["W"]).Select(x=>Convert.ToInt32(x)).ToArray();int size=Convert.ToInt32(d["Size"]);var index=d.ContainsKey("Index")?((List<object>)d["Index"]).Select(x=>Convert.ToInt32(x)).ToList():new List<int>{0,size};
  int row=w.Sum(),at=0;for(int b=0;b+1<index.Count;b+=2)for(int k=0;k<index[b+1]&&at+row<=data.Length;k++,at+=row){long f0=w[0]==0?1:Field(data,at,w[0]),f1=Field(data,at+w[0],w[1]),f2=Field(data,at+w[0]+w[1],w[2]);int num=index[b]+k;
    if(offsets.ContainsKey(num)||inStream.ContainsKey(num))continue;if(f0==1)offsets[num]=f1;else if(f0==2)inStream[num]=new[]{(int)f1,(int)f2};}
  return d;}
 static long Field(byte[] d,int at,int n){long v=0;for(int i=0;i<n;i++)v=(v<<8)|d[at+i];return v;}
 /* damaged cross-reference: find every "n g obj" in the file */
 void ScanObjects(){fs.Position=0;var buf=new byte[1<<20];long basePos=0;int keep=0;var tailText=new byte[0];
  while(true){int n=fs.Read(buf,keep,buf.Length-keep);if(n<=0&&keep==0)break;int len=keep+n;
   for(int i=0;i+3<len;i++)if(buf[i]=='o'&&buf[i+1]=='b'&&buf[i+2]=='j'&&i>3){int j=i-1;while(j>0&&buf[j]==' ')j--;int e=j;while(j>0&&char.IsDigit((char)buf[j]))j--;if(e==j)continue;while(j>0&&buf[j]==' ')j--;int e2=j;while(j>0&&char.IsDigit((char)buf[j]))j--;if(e2==j)continue;
     int num;if(int.TryParse(Encoding.ASCII.GetString(buf,j+1,e2-j),out num))offsets[num]=basePos+j+1;}
   if(n<=0)break;keep=Math.Min(64,len);Array.Copy(buf,len-keep,buf,0,keep);basePos+=len-keep;}
  /* the trailer, or a catalog */
  trailer=new Dictionary<string,object>();foreach(var kv in offsets){try{var o=Get(new PdfRef{Num=kv.Key}) as Dictionary<string,object>;if(o!=null&&Name(o,"Type")=="Catalog"){trailer["Root"]=new PdfRef{Num=kv.Key};break;}}catch{}}}
 internal object Get(object o){var r=o as PdfRef;if(r==null)return o;object v;if(cache.TryGetValue(r.Num,out v))return v;long off;int[] s;
  if(offsets.TryGetValue(r.Num,out off)){var p=new Parser(this,off);p.Number();p.Number();p.Word();v=p.Object(off);}
  else if(inStream.TryGetValue(r.Num,out s)){Dictionary<int,object> objs;if(!objStms.TryGetValue(s[0],out objs)){objs=ReadObjStm(s[0]);objStms[s[0]]=objs;}objs.TryGetValue(r.Num,out v);}
  if(!(v is PdfStream))cache[r.Num]=v;return v;}
 Dictionary<int,object> ReadObjStm(int num){var st=Get(new PdfRef{Num=num}) as PdfStream;var res=new Dictionary<int,object>();if(st==null)return res;var data=Decode(st,int.MaxValue);int n=Convert.ToInt32(Get(st.Dict["N"])),first=Convert.ToInt32(Get(st.Dict["First"]));
  var p=new Parser(data);var heads=new List<int[]>();for(int i=0;i<n;i++)heads.Add(new[]{(int)p.Number(),(int)p.Number()});foreach(var h in heads){p.Pos=first+h[1];res[h[0]]=p.Object();}return res;}
 /* stream data with FlateDecode (and the PNG predictors of xref streams); limit = bytes wanted (a prefix of a page is enough to tell what it is) */
 internal byte[] Decode(PdfStream st,int limit){var raw=st.Raw;if(raw==null){long len=Convert.ToInt64(Get(st.Dict["Length"]));raw=ReadAt(st.Offset,(int)Math.Min(len,int.MaxValue));}
  var f=Get(st.Dict.ContainsKey("Filter")?st.Dict["Filter"]:null);var filters=f is List<object>?((List<object>)f).Select(x=>((PdfName)Get(x)).Name).ToList():f is PdfName?new List<string>{((PdfName)f).Name}:new List<string>();
  byte[] data=raw;foreach(var name in filters){if(name=="FlateDecode"||name=="Fl")data=Inflate(data,filters.Count==1&&!st.Dict.ContainsKey("DecodeParms")?limit:int.MaxValue);else return new byte[0];}
  object dp;if(st.Dict.TryGetValue("DecodeParms",out dp)){var d=Get(dp) as Dictionary<string,object>;if(d!=null&&d.ContainsKey("Predictor")&&Convert.ToInt32(Get(d["Predictor"]))>=10)data=Png(data,d.ContainsKey("Columns")?Convert.ToInt32(Get(d["Columns"])):1);}
  return data;}
 static byte[] Inflate(byte[] z,int limit){int skip=z.Length>2&&(z[0]&0x0F)==8?2:0;var ms=new MemoryStream();try{using(var ds=new DeflateStream(new MemoryStream(z,skip,z.Length-skip),CompressionMode.Decompress)){var b=new byte[16384];int n;while(ms.Length<limit&&(n=ds.Read(b,0,b.Length))>0)ms.Write(b,0,n);}}catch(InvalidDataException){}return ms.ToArray();}
 static byte[] Png(byte[] d,int cols){int row=cols+1,n=d.Length/row;var o=new byte[n*cols];var prev=new byte[cols];for(int r=0;r<n;r++){int t=d[r*row];for(int c=0;c<cols;c++){int x=d[r*row+1+c],a=c>0?o[r*cols+c-1]:0,b=prev[c],cc=c>0?prev[c-1]:0;int v;
    switch(t){case 1:v=x+a;break;case 2:v=x+b;break;case 3:v=x+(a+b)/2;break;case 4:int pa=Math.Abs(b-cc),pb=Math.Abs(a-cc),pc=Math.Abs(a+b-2*cc);v=x+(pa<=pb&&pa<=pc?a:pb<=pc?b:cc);break;default:v=x;break;}o[r*cols+c]=(byte)v;}
   Array.Copy(o,r*cols,prev,0,cols);}return o;}
 static string Name(Dictionary<string,object> d,string key){object v;return d!=null&&d.TryGetValue(key,out v)&&v is PdfName?((PdfName)v).Name:null;}
 /* ---- pages ---- */
 internal List<Page> Pages(){if(pages!=null)return pages;pages=new List<Page>();var root=Get(trailer["Root"]) as Dictionary<string,object>;if(root==null)return pages;
  var stack=new Stack<Tuple<object,Dictionary<string,object>>>();stack.Push(Tuple.Create(root["Pages"],(Dictionary<string,object>)null));var seen=new HashSet<int>();
  while(stack.Count>0){var t=stack.Pop();var r=t.Item1 as PdfRef;if(r!=null&&!seen.Add(r.Num))continue;var node=Get(t.Item1) as Dictionary<string,object>;if(node==null)continue;
   object res;var inherited=node.TryGetValue("Resources",out res)?(Get(res) as Dictionary<string,object>):t.Item2;object kids;
   if(node.TryGetValue("Kids",out kids)){var list=(Get(kids) as List<object>)??new List<object>();for(int i=list.Count-1;i>=0;i--)stack.Push(Tuple.Create(list[i],inherited));}
   else{object c;pages.Add(new Page{Contents=node.TryGetValue("Contents",out c)?c:null,Resources=inherited});}}
  return pages;}
 Font FontOf(Dictionary<string,object> resources,string key){object fd;var dict=resources!=null&&resources.TryGetValue("Font",out fd)?Get(fd) as Dictionary<string,object>:null;object fr;if(dict==null||!dict.TryGetValue(key,out fr))return new Font();
  var id=fr is PdfRef?"#"+((PdfRef)fr).Num:key;Font f;if(fonts.TryGetValue(id,out f))return f;f=new Font();var d=Get(fr) as Dictionary<string,object>;
  if(d!=null){f.Bytes=Name(d,"Subtype")=="Type0"?2:1;var bf=Name(d,"BaseFont")??"";f.Bold=bf.IndexOf("Bold",StringComparison.OrdinalIgnoreCase)>=0;object tu;
   if(d.TryGetValue("ToUnicode",out tu)){var st=Get(tu) as PdfStream;if(st!=null)CMap(Encoding.GetEncoding(28591).GetString(Decode(st,int.MaxValue)),f);}}
  fonts[id]=f;return f;}
 static void CMap(string s,Font f){var p=new Parser(Encoding.GetEncoding(28591).GetBytes(s));var stack=new List<object>();
  while(true){object o;try{o=p.Object(-1,true);}catch{break;}if(o==null)break;var op=o as PdfOp;if(op==null){stack.Add(o);continue;}
   if(op.Name=="endcodespacerange"&&stack.Count>0){var lo=stack[0] as byte[];if(lo!=null)f.Bytes=lo.Length;}
   else if(op.Name=="endbfchar")for(int i=0;i+1<stack.Count;i+=2){var a=stack[i] as byte[];var b=stack[i+1] as byte[];if(a!=null&&b!=null)f.Map[Code(a)]=Utf16(b);}
   else if(op.Name=="endbfrange")for(int i=0;i+2<stack.Count;i+=3){var a=stack[i] as byte[];var b=stack[i+1] as byte[];if(a==null||b==null)continue;int lo=Code(a),hi=Code(b);var dst=stack[i+2];
     if(dst is byte[]){var u=(byte[])dst;int c0=Code(u);for(int c=lo;c<=hi&&c-lo<65536;c++){var bytes=(byte[])u.Clone();int v=c0+(c-lo);bytes[bytes.Length-1]=(byte)(v&0xFF);if(bytes.Length>1)bytes[bytes.Length-2]=(byte)((v>>8)&0xFF);f.Map[c]=Utf16(bytes);}}
     else if(dst is List<object>){var l=(List<object>)dst;for(int c=lo;c<=hi&&c-lo<l.Count;c++){var u=l[c-lo] as byte[];if(u!=null)f.Map[c]=Utf16(u);}}}
   stack.Clear();}}
 static int Code(byte[] b){int v=0;foreach(var x in b)v=(v<<8)|x;return v;}
 static string Utf16(byte[] b){if(b.Length==1)return ((char)b[0]).ToString();return Encoding.BigEndianUnicode.GetString(b,0,b.Length&~1);}
 /* ---- text of a page ---- */
 byte[] ContentBytes(Page pg,int limit){var parts=new List<byte[]>();var c=Get(pg.Contents);var list=c is List<object>?(List<object>)c:new List<object>{pg.Contents};int total=0;
  foreach(var x in list){var st=Get(x) as PdfStream;if(st==null)continue;var b=Decode(st,limit-total);parts.Add(b);total+=b.Length+1;if(total>=limit)break;}
  var all=new byte[parts.Sum(b=>b.Length+1)];int at=0;foreach(var b in parts){Array.Copy(b,0,all,at,b.Length);at+=b.Length;all[at++]=(byte)'\n';}return all;}
 /* runs of page i (0-based); limit = bytes of the content stream to read (int.MaxValue = all) */
 public List<PdfRun> Runs(int page,int limit=int.MaxValue){var pg=Pages()[page];var data=ContentBytes(pg,limit);var runs=new List<PdfRun>();var p=new Parser(data);var ops=new List<object>();
  double[] ctm={1,0,0,1,0,0},tm={1,0,0,1,0,0},tlm={1,0,0,1,0,0};var saved=new Stack<double[]>();Font font=new Font();double size=10,lead=0;
  while(true){object o;try{o=p.Object(-1,true);}catch{break;}if(o==null)break;var op=o as PdfOp;if(op==null){ops.Add(o);continue;}
   switch(op.Name){
    case "q":saved.Push((double[])ctm.Clone());break;case "Q":if(saved.Count>0)ctm=saved.Pop();break;
    case "cm":if(ops.Count>=6){var m=ops.Skip(ops.Count-6).Select(Num).ToArray();ctm=Mul(m,ctm);}break;
    case "BT":tm=new double[]{1,0,0,1,0,0};tlm=(double[])tm.Clone();break;
    case "Tf":if(ops.Count>=2){var k=ops[ops.Count-2] as PdfName;size=Num(ops[ops.Count-1]);font=k==null?new Font():FontOf(pg.Resources,k.Name);}break;
    case "TL":if(ops.Count>=1)lead=Num(ops[ops.Count-1]);break;
    case "Td":case "TD":if(ops.Count>=2){double tx=Num(ops[ops.Count-2]),ty=Num(ops[ops.Count-1]);if(op.Name=="TD")lead=-ty;tlm=Mul(new double[]{1,0,0,1,tx,ty},tlm);tm=(double[])tlm.Clone();}break;
    case "Tm":if(ops.Count>=6){tlm=ops.Skip(ops.Count-6).Select(Num).ToArray();tm=(double[])tlm.Clone();}break;
    case "T*":tlm=Mul(new double[]{1,0,0,1,0,-lead},tlm);tm=(double[])tlm.Clone();break;
    case "Tj":case "'":case "\"":if(op.Name!="Tj"){tlm=Mul(new double[]{1,0,0,1,0,-lead},tlm);tm=(double[])tlm.Clone();}if(ops.Count>0)Emit(runs,ops[ops.Count-1] as byte[],null,font,size,tm,ctm);break;
    case "TJ":if(ops.Count>0)Emit(runs,null,ops[ops.Count-1] as List<object>,font,size,tm,ctm);break;}
   ops.Clear();}
  return runs;}
 void Emit(List<PdfRun> runs,byte[] s,List<object> arr,Font f,double size,double[] tm,double[] ctm){var sb=new StringBuilder();
  if(s!=null)sb.Append(Text(s,f));else if(arr!=null)foreach(var x in arr){if(x is byte[])sb.Append(Text((byte[])x,f));else{double k=Num(x);if(k<-250)sb.Append(' ');}}
  var t=sb.ToString();if(t.Trim().Length==0)return;var m=Mul(tm,ctm);double scale=Math.Sqrt(m[2]*m[2]+m[3]*m[3]);runs.Add(new PdfRun{X=(float)m[4],Y=(float)m[5],Size=(float)(size*(scale>0?scale:1)),Text=t,Bold=f.Bold});}
 static string Text(byte[] b,Font f){var sb=new StringBuilder();for(int i=0;i+f.Bytes<=b.Length;i+=f.Bytes){int c=f.Bytes==2?(b[i]<<8)|b[i+1]:b[i];string u;if(f.Map.TryGetValue(c,out u))sb.Append(u);else if(f.Bytes==1)sb.Append((char)c);}return sb.ToString();}
 static double Num(object o){return o is double?(double)o:o is long?(long)o:o is int?(int)o:0;}
 static double[] Mul(double[] a,double[] b){return new[]{a[0]*b[0]+a[1]*b[2],a[0]*b[1]+a[1]*b[3],a[2]*b[0]+a[3]*b[2],a[2]*b[1]+a[3]*b[3],a[4]*b[0]+a[5]*b[2]+b[4],a[4]*b[1]+a[5]*b[3]+b[5]};}
 /* runs grouped into lines, top of the page first; runs within tol points of one baseline are one line */
 public static List<PdfLine> Lines(List<PdfRun> runs,float tol=2f){var lines=new List<PdfLine>();foreach(var r in runs.OrderByDescending(x=>x.Y).ThenBy(x=>x.X)){var l=lines.LastOrDefault();if(l==null||Math.Abs(l.Y-r.Y)>tol){l=new PdfLine{Y=r.Y};lines.Add(l);}l.Runs.Add(r);}
  foreach(var l in lines)l.Runs.Sort((a,b)=>a.X.CompareTo(b.X));return lines;}
 public List<PdfLine> Lines(int page,int limit=int.MaxValue){return Lines(Runs(page,limit));}
 /* ---- object parser over a byte array or the file ---- */
 sealed class Parser {
  readonly PdfText owner;readonly byte[] data;long basePos;byte[] win;long winStart=-1;public long Pos;
  public Parser(PdfText o,long pos){owner=o;Pos=pos;}public Parser(byte[] d){data=d;Pos=0;}
  int At(long i){if(data!=null)return i<data.Length?data[i]:-1;if(winStart<0||i<winStart||i>=winStart+win.Length){win=owner.ReadAt(i,8192);winStart=i;if(win.Length==0)return -1;}return i-winStart<win.Length?win[i-winStart]:-1;}
  public int Peek(){return At(Pos);}
  static bool White(int c){return c==' '||c=='\n'||c=='\r'||c=='\t'||c=='\f'||c==0;}
  static bool Delim(int c){return c=='('||c==')'||c=='<'||c=='>'||c=='['||c==']'||c=='{'||c=='}'||c=='/'||c=='%';}
  public void Skip(){while(true){int c=At(Pos);if(White(c)){Pos++;continue;}if(c=='%'){while(c!=-1&&c!='\n'&&c!='\r'){Pos++;c=At(Pos);}continue;}break;}}
  public void SkipLine(){while(true){int c=At(Pos);if(c==-1||c=='\n'||c=='\r')break;Pos++;}Skip();}
  public string Word(){Skip();var sb=new StringBuilder();while(true){int c=At(Pos);if(c==-1||White(c)||Delim(c))break;sb.Append((char)c);Pos++;}return sb.ToString();}
  public double Number(){var w=Word();double v;double.TryParse(w,NumberStyles.Float,CultureInfo.InvariantCulture,out v);return v;}
  /* one object; in content / CMap mode (ops) bare words are operators and no "n g R" is read */
  public object Object(long objStart=-1,bool ops=false){Skip();int c=At(Pos);if(c==-1)return null;
   if(c=='/'){Pos++;var sb=new StringBuilder();while(true){int d=At(Pos);if(d==-1||White(d)||Delim(d))break;if(d=='#'&&Hex(At(Pos+1))>=0&&Hex(At(Pos+2))>=0){sb.Append((char)(Hex(At(Pos+1))*16+Hex(At(Pos+2))));Pos+=3;continue;}sb.Append((char)d);Pos++;}return new PdfName{Name=sb.ToString()};}
   if(c=='('){Pos++;return Literal();}
   if(c=='<'&&At(Pos+1)=='<'){Pos+=2;var d=new Dictionary<string,object>();while(true){Skip();if(At(Pos)=='>'&&At(Pos+1)=='>'){Pos+=2;break;}var k=Object(-1,ops) as PdfName;if(k==null){if(At(Pos)==-1)break;Pos++;continue;}d[k.Name]=Object(-1,ops);}
    if(!ops){long save=Pos;Skip();if(Word()=="stream"){int e=At(Pos);if(e=='\r')Pos++;if(At(Pos)=='\n')Pos++;var st=new PdfStream{Dict=d,Offset=data==null?Pos:0};
      if(data!=null){object len;long n=d.TryGetValue("Length",out len)&&!(len is PdfRef)?Convert.ToInt64(len):Find("endstream")-Pos;n=Math.Max(0,Math.Min(n,data.Length-Pos));st.Raw=new byte[n];Array.Copy(data,Pos,st.Raw,0,n);}
      else{object len;if(d.TryGetValue("Length",out len)&&len is PdfRef){/* an indirect Length is read later through Get */}}
      return st;}Pos=save;}return d;}
   if(c=='<'){Pos++;var bytes=new List<byte>();int hi=-1;while(true){int d=At(Pos++);if(d==-1||d=='>')break;int h=Hex(d);if(h<0)continue;if(hi<0)hi=h;else{bytes.Add((byte)(hi*16+h));hi=-1;}}if(hi>=0)bytes.Add((byte)(hi*16));return bytes.ToArray();}
   if(c=='['){Pos++;var l=new List<object>();while(true){Skip();int d=At(Pos);if(d==']'){Pos++;break;}if(d==-1)break;var o=Object(-1,ops);if(o is PdfOp&&!ops)continue;l.Add(o);}return l;}
   if(c==']'||c=='>'||c==')'||c=='{'||c=='}'){Pos++;return ops?new PdfOp{Name=((char)c).ToString()}:Object(objStart,ops);}
   var w=Word();if(w.Length==0){Pos++;return Object(objStart,ops);}
   double num;if((char.IsDigit(w[0])||w[0]=='-'||w[0]=='+'||w[0]=='.')&&double.TryParse(w,NumberStyles.Float,CultureInfo.InvariantCulture,out num)){
    if(!ops&&w.IndexOf('.')<0){long save=Pos;var w2=Word();long g;if(long.TryParse(w2,out g)&&Word()=="R")return new PdfRef{Num=(int)num,Gen=(int)g};Pos=save;}return num;}
   if(w=="true")return true;if(w=="false")return false;if(w=="null")return null;
   if(ops&&w=="BI"){/* inline image: skip to EI */long e=Find("EI");Pos=e<0?Pos:e+2;return new PdfOp{Name="EI"};}
   return ops?(object)new PdfOp{Name=w}:w;}
  long Find(string s){for(long i=Pos;;i++){int c=At(i);if(c==-1)return -1;bool ok=true;for(int k=0;k<s.Length;k++)if(At(i+k)!=s[k]){ok=false;break;}if(ok)return i;}}
  static int Hex(int c){return c>='0'&&c<='9'?c-'0':c>='a'&&c<='f'?c-'a'+10:c>='A'&&c<='F'?c-'A'+10:-1;}
  byte[] Literal(){var b=new List<byte>();int depth=1;while(true){int c=At(Pos++);if(c==-1)break;if(c=='\\'){int d=At(Pos++);switch(d){case 'n':b.Add(10);break;case 'r':b.Add(13);break;case 't':b.Add(9);break;case 'b':b.Add(8);break;case 'f':b.Add(12);break;
      case '\r':if(At(Pos)=='\n')Pos++;break;case '\n':break;default:if(d>='0'&&d<='7'){int v=d-'0';for(int k=0;k<2&&At(Pos)>='0'&&At(Pos)<='7';k++)v=v*8+(At(Pos++)-'0');b.Add((byte)v);}else b.Add((byte)d);break;}continue;}
    if(c=='(')depth++;else if(c==')'){if(--depth==0)break;}b.Add((byte)c);}return b.ToArray();}
 }
}
}
