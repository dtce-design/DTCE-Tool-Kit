using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* The SFA mat pages after the analysis (owner, 11 December 2026: design pages 117,676-117,768 of the MF1 report): Post Analysis Checks (basic data,
   summary, detailed sliding / overturning / loss of contact / soil bearing / settlement), "<mat>_DGN_n : Flexure", ": Punching Shear", ": Load Transfer
   Check", ": Crack Width" and ": Result Summary". SFA prints each cell as its own text run, so neighbouring cells may arrive as one ("1820.23 7.6356");
   rows are read from the space-joined text. Greek letters without a ToUnicode entry come out as "?" - keys are compared with every non-ASCII
   character turned into "?". Values are SFA's own; nothing is recomputed here. */
static partial class SfaPdf {
 static string K(string s){return Regex.Replace(Regex.Replace(s??"",@"[^\x20-\x7E]","?"),@"\s+"," ").Trim();}
 const string N=@"-?\d+(?:\.\d+)?";
 static readonly Regex ResultRow=new Regex(@"^(?<n>.*?)\s*:?\s*(?<lc>C\d+)\s+(?<c>"+N+@")\s*(?<cu>[A-Za-z%][^\s]*)?\s+(?<d>"+N+@")\s*(?<du>[A-Za-z%][^\s]*)?\s+(?<r>>\s*\d+|\d+(?:\.\d+)?)\s+(?<a>\d+(?:\.\d+)?)\s+(?<s>Pass|Fail)$",RegexOptions.IgnoreCase);
 static readonly Regex FlexRow=new Regex(@"^(?<f>(?:Top|Bottom) ?[XYZ])\s+(?<lc>C\d+)\s+(?<mu>"+N+@")\s+(?<cap>"+N+@")\s+(?<as>"+N+@")\s+(?<bars>.+)$",RegexOptions.IgnoreCase);
 /* "C373 -8461.54 1257.91 -5086.52 AnNode_ [610243] 47 -2 -1 90.62 1.33 193.33 2.1335" (SBC) or the settlement row in mm; the node id may follow on the next line */
 static readonly Regex SvcRow=new Regex(@"^(?<lc>C\d+)\s+(?<fy>"+N+@")\s+(?<mx>"+N+@")\s+(?<mz>"+N+@")\s+AnNode_\s*(?<node>\d{4,})?\s+(?<x>"+N+@")\s+(?<z>"+N+@")\s+(?<y>"+N+@")\s+(?<d>"+N+@")\s+(?<mu>"+N+@")\s+(?<cap>"+N+@")\s+(?<f>>\s*\d+|"+N+@")$");
 static readonly Regex StressRow=new Regex(@"^(?<f>(?:Top|Bottom) ?[XYZ])\s+(?<lc>C\d+)\s+(?<mu>"+N+@")\s+(?<v>"+N+@")\s+(?<s>Pass|Fail)$",RegexOptions.IgnoreCase);
 static string Face(string s){var x=Regex.Match(s??"",@"(Top|Bottom) ?([XYZ])\s*$",RegexOptions.IgnoreCase);return x.Success?char.ToUpper(x.Groups[1].Value[0])+x.Groups[1].Value.Substring(1).ToLowerInvariant()+" "+x.Groups[2].Value.ToUpperInvariant():"";}
 sealed class ResultLine {public string Name="",Lc="",Cu="",Du="";public double Cap,Dem,Fos,Allow;}
 static string Get(Dictionary<string,string> r,string key){string v;return r!=null&&r.TryGetValue(key,out v)?v:null;}
 /* "S1 : 2064: 0.6DL+..." -> the C reference: the one the summary gave for this item (and the definition is kept with it), else the combination of that number */
 static string Lc(SfaMat m,string known,string critical){var x=Regex.Match(critical??"",@"S\d+\s*:\s*(\d+)\s*:\s*(.+)$");
  if(!x.Success)return known??"";string num=x.Groups[1].Value,def=x.Groups[2].Value.Trim();
  if(!string.IsNullOrEmpty(known)){if(!m.Combos.Any(c=>c[0]==known))m.Combos.Add(new[]{known,num+": "+def,""});return known;}
  var row=m.Combos.FirstOrDefault(c=>c.Length>1&&c[1].StartsWith(num+":"));if(row!=null)return row[0];m.Combos.Add(new[]{num,num+": "+def,""});return num;}
 internal static bool Design(SfaMat m,List<SfaPage> pages){
  string sec="",part="",sub="",lastKey=null;Dictionary<string,string> rec=null;bool any=false;
  var items=new List<Tuple<string,string,Dictionary<string,string>>>();var results=new List<ResultLine>();ResultLine open=null;
  var flexLc=new Dictionary<string,string>();var critNo=new Dictionary<object,string>();Func<string,string> numOf=c=>{var x=Regex.Match(c??"",@"S\d+\s*:\s*(\d+)\s*:");return x.Success?x.Groups[1].Value:"";};
  Func<string,SfaFlexure> flex=f=>{var x=m.Flexure.FirstOrDefault(y=>y.Face==f);if(x==null){x=new SfaFlexure{Face=f};m.Flexure.Add(x);}return x;};
  Func<string,SfaCrack> crack=f=>{var x=m.Crack.FirstOrDefault(y=>y.Face==f);if(x==null){x=new SfaCrack{Face=f};m.Crack.Add(x);}return x;};
  string table="";SfaService lastSvc=null;Func<string,SfaService> svc=lc=>{var x=m.Service.FirstOrDefault(y=>y.Lc==lc);if(x==null){x=new SfaService{Lc=lc};m.Service.Add(x);}return x;};
  Action<string> start=it=>{rec=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);items.Add(Tuple.Create(sec,it,rec));lastKey=null;};
  foreach(var pg in pages)foreach(var cells in pg.Lines){var t=K(string.Join(" ",cells));if(t=="")continue;
   /* sections, parts and items */
   var hs=Regex.Match(t,@"^\S+ : (Flexure|Punching Shear|Load Transfer Check|Crack Width|Result Summary)$",RegexOptions.IgnoreCase);
   if(hs.Success){sec=hs.Groups[1].Value;part="";sub="";rec=null;open=null;any=true;continue;}
   if(t=="Post Analysis Checks"&&sec!="Result Summary"){sec="Post";part="";rec=null;open=null;any=true;continue;}
   if(sec=="")continue;
   if(t=="Summary"||t=="Detailed"||t=="Summary Per Load"){part=t;sub="";rec=null;open=null;continue;}
   if(t=="Basic Data"){start("Basic");continue;}
   if(sec=="Result Summary"){var rr=ResultRow.Match(t);
    if(rr.Success){double fos=rr.Groups["r"].Value.StartsWith(">")?1000:Num(rr.Groups["r"].Value);
     open=new ResultLine{Name=rr.Groups["n"].Value.Trim(),Lc=rr.Groups["lc"].Value,Cap=Num(rr.Groups["c"].Value),Dem=Num(rr.Groups["d"].Value),Fos=fos,Allow=Num(rr.Groups["a"].Value),Cu=rr.Groups["cu"].Value,Du=rr.Groups["du"].Value};results.Add(open);continue;}
    if(open!=null&&!t.StartsWith("Check ")&&t!="Ratio"&&t!="Factor of Safety"&&t!="Design"&&t!="Post Analysis Checks"&&t.Split(' ').Length<=4){open.Name=(open.Name+" "+t).Trim();continue;}
    open=null;continue;}
   /* the service checks of every combination (Post Analysis Checks, Summary and Summary Per Load): resultant FY / MX / MZ, the node of the peak
      pressure with its coordinates, the peak pressure, the peak settlement and the loss of contact (owner, 11 December 2026: "wala kang diagram ng
      deflection base pressure etc?") */
   if(sec=="Post"&&(part=="Summary"||part=="Summary Per Load")){var tb=Regex.Match(t,@"^(SBC Check|Settlement check|Loss of Contact|Sliding|Overturning about [XZ])\s*:\s*SLS$",RegexOptions.IgnoreCase);
    if(tb.Success){table=tb.Groups[1].Value.ToLowerInvariant();lastSvc=null;continue;}
    if(table=="sbc check"||table=="settlement check"){var sr=SvcRow.Match(t);if(sr.Success){var v=svc(sr.Groups["lc"].Value);
      if(table=="sbc check"){v.Fy=Num(sr.Groups["fy"].Value);v.Mx=Num(sr.Groups["mx"].Value);v.Mz=Num(sr.Groups["mz"].Value);v.X=Num(sr.Groups["x"].Value);v.Z=Num(sr.Groups["z"].Value);v.Q=Num(sr.Groups["d"].Value);}
      else v.Settle=Num(sr.Groups["d"].Value);
      if(sr.Groups["node"].Value!="")v.Node=sr.Groups["node"].Value;lastSvc=table=="sbc check"?v:null;continue;}
     if(Regex.IsMatch(t,@"^\d{4,}$")){if(lastSvc!=null&&lastSvc.Node=="")lastSvc.Node=t;continue;}}
    if(table=="loss of contact"){var lr=Regex.Match(t,@"^(C\d+)\s+("+N+@")\s+("+N+@")\s+("+N+@")\s+(>\s*\d+|"+N+@")$");if(lr.Success){var v=svc(lr.Groups[1].Value);v.LocArea=Num(lr.Groups[2].Value);v.LocPct=Num(lr.Groups[3].Value);continue;}}}
   if(part=="Summary Per Load")continue;
   if(part=="Summary"){
    if(sec=="Flexure"){var fr=FlexRow.Match(t);if(fr.Success){var f=flex(Face(fr.Groups["f"].Value));flexLc[f.Face]=fr.Groups["lc"].Value;f.Lc=fr.Groups["lc"].Value;
      f.Mu=Num(fr.Groups["mu"].Value);f.PhiMn=Num(fr.Groups["cap"].Value);f.AsProv=Num(fr.Groups["as"].Value);f.Bars=Regex.Replace(fr.Groups["bars"].Value,@"\s+"," ").Trim();continue;}}
    if(sec=="Crack Width"){if(Regex.IsMatch(t,@"^(Concrete Stress|Steel Stress|Crack Width) Check$",RegexOptions.IgnoreCase)){sub=t;continue;}
     var sr=StressRow.Match(t);if(sr.Success){var c=crack(Face(sr.Groups["f"].Value));c.Lc=sr.Groups["lc"].Value;double v=Num(sr.Groups["v"].Value);
      if(sub.StartsWith("Concrete"))c.Fc=v;else if(sub.StartsWith("Steel"))c.Fs=v;else c.W=v;continue;}}}
   if(part=="Detailed"||sec=="Post"){
    if(Regex.IsMatch(t,@"^(Top|Bottom) [XYZ]$",RegexOptions.IgnoreCase)&&(sec=="Flexure"||sec=="Crack Width")){start(Face(t));continue;}
    var pm=Regex.Match(t,@"^(\S+?): Perimeter No\.: (\d+)$");if(pm.Success&&sec=="Punching Shear"){start(pm.Groups[1].Value+"|"+pm.Groups[2].Value);continue;}
    if(sec=="Load Transfer Check"&&Regex.IsMatch(t,@"^[A-Za-z]+\d+$")){start(t);continue;}
    if(sec=="Post"&&(t=="Sliding"||t=="Overturning"||t=="Check about X"||t=="Check about Z"||t=="Loss of Contact"||t=="Soil Bearing Capacity"||t=="Soil Settlement")){start(t);continue;}}
   /* label = value lines; "= value" lines continue the label above (the last one is the result) */
   foreach(var c0 in cells){var c=K(c0);
    if(c.StartsWith("=")){if(rec!=null&&lastKey!=null)rec[lastKey]=c.Substring(1).Trim();continue;}
    int i=c.IndexOf('=');if(i<=0)continue;var key=c.Substring(0,i).Trim();var val=c.Substring(i+1).Trim();
    Basic(m,key,val);if(rec==null)continue;
    if(key=="Design Station co-ordinates")key=rec.ContainsKey("#X")?"#Z":"#X";rec[key]=val;lastKey=key;}}
  if(!any)return false;
  foreach(var it in items){var r=it.Item3;string crit=Get(r,"Critical Load Combination");
   switch(it.Item1){
    case "Flexure":if(it.Item2=="Basic")break;{var f=flex(it.Item2);string known;flexLc.TryGetValue(f.Face,out known);f.Lc=Lc(m,known,crit);
     double x=Num(Get(r,"#X")),z=Num(Get(r,"#Z"));if(!double.IsNaN(x))f.X=x;if(!double.IsNaN(z))f.Z=z;var d=Num(Get(r,"deff"));if(!double.IsNaN(d))f.D=d;
     var mu=Num(Get(r,"Mu"));if(!double.IsNaN(mu))f.Mu=mu;var a1=Num(Get(r,"Ast. req."));if(!double.IsNaN(a1))f.AsReq=a1;var a2=Num(Get(r,"Ast. prov."));if(!double.IsNaN(a2))f.AsProv=a2;
     var b=Get(r,"Ast. Prov. reinforcement");if(b!=null)f.Bars=Regex.Replace(b,@"\s+"," ").Trim();var cap=Num(Get(r,"MCap"));if(!double.IsNaN(cap))f.PhiMn=cap;var es=Num(Get(r,"?s"));if(!double.IsNaN(es))f.Strain=es;
     if(double.IsNaN(m.T)){var dp=Num(Get(r,"Depth"));if(dp>0)m.T=dp;}}break;
    case "Crack Width":if(it.Item2=="Basic")break;{var c=crack(it.Item2);c.Lc=Lc(m,c.Lc,crit);var w=Num(Get(r,"Wcr"));if(!double.IsNaN(w))c.W=w;var fc=Num(Get(r,"Fc"));if(!double.IsNaN(fc))c.Fc=fc;
     var fs=Num(Get(r,"Fs"));if(!double.IsNaN(fs))c.Fs=fs;var wl=Num(Get(r,"Wcr permissible"));if(wl>0)m.CrackLimit=wl;var fl=Num(Get(r,"Fc permissible"));if(fl>0)m.FcAllow=fl;var sl=Num(Get(r,"Fs permissible"));if(sl>0)m.FsLimit=sl;}break;
    case "Punching Shear":{var parts=it.Item2.Split('|');string col=parts[0],no=parts.Length>1?parts[1]:"";var loc=Get(r,"Location")??"";
     var p=new SfaPunching{Column=col,Perimeter=(loc==""?"Perimeter":loc)+" "+no,D=Num(Get(r,"d")),Bo=Num(Get(r,"bo")),Nu=Num(Get(r,"Nu")),Vu=Num(Get(r,"Vu")),PhiVc=Num(Get(r,"?Vc"))};p.Lc=Lc(m,"",crit);critNo[p]=numOf(crit);m.Punching.Add(p);
     if(!m.Columns.Any(x=>x.Name==col)){var cn=new SfaColumn{Name=col};var cc=Regex.Matches(Get(r,"Column Centroid")??"",N);if(cc.Count>=3){cn.X=Num(cc[0].Value)/1000;cn.Z=Num(cc[2].Value)/1000;}
      var sz=Regex.Matches(Get(r,"Size(DY X DZ)")??"",N);if(sz.Count>=2){cn.Bx=Num(sz[0].Value);cn.Bz=Num(sz[1].Value);}m.Columns.Add(cn);}}break;
    case "Load Transfer Check":{var q=new SfaTransfer{Column=it.Item2,Nu=Num(Get(r,"Nu")),PhiPn=Num(Get(r,"?Pnb"))};q.Lc=Lc(m,"",crit);critNo[q]=numOf(crit);m.Transfer.Add(q);}break;}}
  /* the result summary governs the post analysis checks and gives the reference of each design check */
  var post=items.Where(x=>x.Item1=="Post").ToList();Func<string,Dictionary<string,string>> postRec=n=>{var x=post.FirstOrDefault(y=>y.Item2==n);return x==null?null:x.Item3;};
  foreach(var rl in results){var name=rl.Name;var face=Face(name);var mem=Regex.Match(name,@"\b([A-Za-z]+\d+)\s*$");
   if(name.StartsWith("Loss of Contact",StringComparison.OrdinalIgnoreCase)){var r=postRec("Loss of Contact");m.Stability.Add(new SfaStability{Name="Loss of contact",Lc=Lc(m,rl.Lc,Get(r,"Critical Load Combination")),Capacity=rl.Cap,Demand=rl.Dem,Fos=rl.Fos,Required=rl.Allow,Unit="%"});}
   else if(name.StartsWith("Overturning",StringComparison.OrdinalIgnoreCase)){var ax=name.EndsWith("Z")?"Z":"X";var r=postRec("Check about "+ax);m.Stability.Add(new SfaStability{Name="Overturning about "+ax,Lc=Lc(m,rl.Lc,Get(r,"Critical Load Combination")),Capacity=rl.Cap,Demand=rl.Dem,Fos=rl.Fos,Required=rl.Allow,Unit="kN·m"});}
   else if(name.StartsWith("Sliding",StringComparison.OrdinalIgnoreCase)){var r=postRec("Sliding");m.Sliding.Clear();m.Sliding.Add(new SfaSliding{Lc=Lc(m,rl.Lc,Get(r,"Critical Load Combination")),Resist=rl.Cap,Horizontal=rl.Dem,Required=rl.Allow});}
   else if(name.StartsWith("Soil Bearing",StringComparison.OrdinalIgnoreCase)){var r=postRec("Soil Bearing Capacity");m.Bearing.Clear();m.Bearing.Add(new SfaBearing{Case="Governing",Lc=Lc(m,rl.Lc,Get(r,"Critical Load Combination")),Demand=rl.Dem,Capacity=rl.Cap});}
   else if(name.StartsWith("Soil Settlement",StringComparison.OrdinalIgnoreCase)){var r=postRec("Soil Settlement");m.Settlement.Clear();var node=Regex.Replace(Get(r,"Node Number")??"",@"^AnNode_","");
    m.Settlement.Add(new SfaSettlement{Lc=Lc(m,rl.Lc,Get(r,"Critical Load Combination")),Node=node,Demand=rl.Dem,Allow=rl.Cap});if(double.IsNaN(m.SettleAllow))m.SettleAllow=rl.Cap;}
   else if(name.StartsWith("Flexural",StringComparison.OrdinalIgnoreCase)&&face!=""){var f=flex(face);if(f.Lc=="")f.Lc=rl.Lc;if(double.IsNaN(f.PhiMn))f.PhiMn=rl.Cap;if(double.IsNaN(f.Mu))f.Mu=rl.Dem;}
   else if(name.StartsWith("Punching",StringComparison.OrdinalIgnoreCase)&&mem.Success){var col=mem.Groups[1].Value;var ps=m.Punching.Where(x=>x.Column==col).ToList();
    if(ps.Count==0)m.Punching.Add(new SfaPunching{Column=col,Lc=rl.Lc,Vu=rl.Dem,PhiVc=rl.Cap});else{var g=ps.OrderByDescending(x=>x.Ratio).First();Relabel(m,ps.Cast<object>(),critNo,critNo[g],rl.Lc);}}
   else if(name.StartsWith("Bearing Design",StringComparison.OrdinalIgnoreCase)&&mem.Success){var col=mem.Groups[1].Value;var q=m.Transfer.FirstOrDefault(x=>x.Column==col);
    if(q==null)m.Transfer.Add(new SfaTransfer{Column=col,Lc=rl.Lc,Nu=rl.Dem,PhiPn=rl.Cap});else Relabel(m,new object[]{q},critNo,critNo[q],rl.Lc);}
   else if(face!=""){var c=crack(face);if(name.StartsWith("Crack",StringComparison.OrdinalIgnoreCase)){if(double.IsNaN(c.W))c.W=rl.Dem;m.CrackLimit=rl.Cap;}
    else if(name.StartsWith("Steel",StringComparison.OrdinalIgnoreCase)){if(double.IsNaN(c.Fs))c.Fs=rl.Dem;m.FsLimit=rl.Cap;}
    else if(name.StartsWith("Concrete",StringComparison.OrdinalIgnoreCase)){if(double.IsNaN(c.Fc))c.Fc=rl.Dem;m.FcAllow=rl.Cap;}}}
  /* the plan from the centre of gravity and the effective lengths of the overturning check when the geometry pages were not read (rectangular mat) */
  var ov=postRec("Overturning");if(double.IsNaN(m.X0)&&ov!=null&&m.CgX==m.CgX&&m.CgZ==m.CgZ){double lx=Num(Get(ov,"LX eff.")),lz=Num(Get(ov,"LZ eff."));
   if(lx>0&&lz>0){m.X0=m.CgX-lx/2;m.X1=m.CgX+lx/2;m.Z0=m.CgZ-lz/2;m.Z1=m.CgZ+lz/2;}}
  var sb=postRec("Soil Bearing Capacity");if(sb!=null){m.SbcGross=Num(Get(sb,"SBC (Gross)"));m.SbcMult=Num(Get(sb,"SBC Multipler")??Get(sb,"SBC Multiplier"));if(double.IsNaN(m.Qa))m.Qa=m.SbcGross;}
  var sl2=postRec("Sliding");if(sl2!=null&&double.IsNaN(m.Mu))m.Mu=Num(Get(sl2,"?"));
  /* face order Top X, Bottom X, Top Y, Bottom Y as SFA lists them */
  var order=new[]{"Top X","Bottom X","Top Y","Bottom Y","Top Z","Bottom Z"};var fo=m.Flexure.OrderBy(x=>Array.IndexOf(order,x.Face)).ToList();m.Flexure.Clear();m.Flexure.AddRange(fo);
  var cl=m.Crack.OrderBy(x=>Array.IndexOf(order,x.Face)).ToList();m.Crack.Clear();m.Crack.AddRange(cl);
  return true;}
 /* the checks of one member computed for load number num take the C reference the result summary gives (the same number may stand under several C references) */
 static void Relabel(SfaMat m,IEnumerable<object> checks,Dictionary<object,string> critNo,string num,string lc){if(num=="")return;string def=null;
  foreach(var o in checks){string n;if(!critNo.TryGetValue(o,out n)||n!=num)continue;var p=o as SfaPunching;var q=o as SfaTransfer;string old=p!=null?p.Lc:q.Lc;
   var row=m.Combos.FirstOrDefault(c=>c[0]==old);if(row!=null)def=row[1];if(p!=null)p.Lc=lc;else q.Lc=lc;}
  if(def!=null&&!m.Combos.Any(c=>c[0]==lc))m.Combos.Add(new[]{lc,def,""});
  m.Combos.RemoveAll(c=>c[0]==num&&!m.Punching.Any(x=>x.Lc==num)&&!m.Transfer.Any(x=>x.Lc==num));}
 /* basic data that may stand anywhere in the design pages */
 static void Basic(SfaMat m,string key,string val){double v=Num(val);switch(key){
  case "Concrete Grade":if(double.IsNaN(m.Fc)&&v>5)m.Fc=v;break;case "Steel Grade":if(double.IsNaN(m.Fy)&&v>100)m.Fy=v;break;
  case "f?c":if(double.IsNaN(m.Fc)&&v>5&&v<120)m.Fc=v;break;case "fy":if(double.IsNaN(m.Fy)&&v>100)m.Fy=v;break;
  case "Clear Cover Top":if(v>0)m.CoverTop=v;break;case "Clear Cover Bottom":if(v>0)m.CoverBot=v;break;case "Design Code":if(val!="")m.Code=val;break;
  case "Co-efficient of Friction (?)":case "Coefficient of Friction":if(double.IsNaN(m.Mu))m.Mu=v;break;
  case "X Co-ord of Foundation CG":m.CgX=v;break;case "Z Co-ord of Foundation CG":m.CgZ=v;break;case "Self-Weight of Foundation":m.SelfWeight=v;break;case "Area of Foundation":m.Area=v;break;
  case "Permissible limit for stress in concrete":if(v>0)m.FcAllow=v;break;case "Permissible limit for stress in steel":if(v>0)m.FsLimit=v;break;case "Permissible Crack Width":if(v>0)m.CrackLimit=v;break;
  case "?s Allowable":if(double.IsNaN(m.SettleAllow))m.SettleAllow=v;break;
  case "Foundation Name":if(m.Name==""&&val!="")m.Name=val;break;}}
}
}
