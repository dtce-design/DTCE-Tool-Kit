using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Seismic weight of each storey from the STAAD model (owner, 29 November 2026: "kunin na lang sa model yung dead load weight"; storage LL3 at
   25 %): W = dead load + 0.25 x storage live load LL3 (NSCP 2015 208.5.1.1). Dead load = selfweight of the members (PRIS sections) and plates
   (THICKNESS) times the density, plus the loads of the Dead load cases / reference loads (FLOOR / ONEWAY LOAD, MEMBER LOAD UNI / CON in the
   gravity direction, JOINT LOAD, ELEMENT LOAD PR). Each part goes to the nearest storey level above the base; a column is split between the
   levels at its ends; what sits at the base goes to the foundation. */
sealed class StoreyWeight {public double Level,Height,Dead,Storage;public double W{get{return Dead+0.25*Storage;}}
 /* first moments of the dead and storage weights about the plan axes (kN·m): the centre of mass of the level (owner, 29 November 2026: "pwede na ikaw magbibigay ng control node? based sa std file ko") */
 public double DeadX,DeadZ,StorX,StorZ,Unplaced;
 /* every placed part of W as {x, z, weight} in metres / kN (storage at 0.25): the weight of each separate block of a level (owner, 30 November 2026: "pano if ganito?") */public List<double[]> Parts=new List<double[]>();public double Cx{get{return W>0?(DeadX+0.25*StorX)/W:double.NaN;}}public double Cz{get{return W>0?(DeadZ+0.25*StorZ)/W:double.NaN;}}}
static class StoreyWeights {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static double Num(string s){double v;return double.TryParse(s,NumberStyles.Float,Ci,out v)?v:double.NaN;}
 /* force in kN of one unit of the given UNIT line word */
 internal static double ForceOf(string u,double cur){if(Regex.IsMatch(u,@"\bKNS?\b|\bKILONEWTON"))return 1;if(Regex.IsMatch(u,@"\bMTONS?\b|\bTONNES?\b"))return 9.80665;if(Regex.IsMatch(u,@"\bKGS?\b|\bKILOGRAMS?\b"))return 0.00980665;
  if(Regex.IsMatch(u,@"\bNEWTONS?\b|\bN\b"))return 0.001;if(Regex.IsMatch(u,@"\bKIPS?\b"))return 4.448222;if(Regex.IsMatch(u,@"\bPOUNDS?\b|\bLBS?\b"))return 0.004448222;return cur;}
 internal static double LengthOf(string u,double cur){if(Regex.IsMatch(u,@"\bMMS?\b|\bMILLIMETERS?\b"))return 0.001;if(Regex.IsMatch(u,@"\bCMS?\b|\bCENTIMETERS?\b"))return 0.01;if(Regex.IsMatch(u,@"\b(METER|METRES?|METERS?|M)\b"))return 1;
  if(Regex.IsMatch(u,@"\b(FEET|FT|FOOT)\b"))return 0.3048;if(Regex.IsMatch(u,@"\b(INCH|INCHES|IN)\b"))return 0.0254;return cur;}
 /* member / element / joint groups of START GROUP DEFINITION: _NAME -> numbers (owner, 29 November 2026: "may mga niload din akong walls sa reference load na DL") */
 [ThreadStatic]static Dictionary<string,List<int>> groups;
 static List<int> List(string text,IEnumerable<int> all){var u=(text??"").ToUpperInvariant();if(Regex.IsMatch(u,@"\bALL\b"))return all.ToList();var list=RedundancyFactor.MemberList(Regex.Replace(u,@"_\S+"," "));
  if(groups!=null)foreach(Match g in Regex.Matches(u,@"_\S+")){List<int> m;if(groups.TryGetValue(g.Value,out m))list.AddRange(m);}return list;}
 /* a STAAD line ending in " -" goes on in the next line */
 static IEnumerable<string> Joined(string text){string acc="";foreach(var raw in (text??"").Replace("\r","").Split('\n')){string l=Regex.Replace(raw.Trim(),@"^\d+\.\s+","");if(l.StartsWith("*")){yield return l;continue;}
   if(Regex.IsMatch(l,@"\s-$")||l=="-"){acc+=l.Substring(0,l.Length-1)+" ";continue;}yield return acc+l;acc="";}if(acc!="")yield return acc;}
 static Dictionary<string,List<int>> ReadGroups(string text){var d=new Dictionary<string,List<int>>();bool on=false;string cur=null;
  foreach(var l in Joined(text)){string u=l.ToUpperInvariant().Trim();if(u.StartsWith("START GROUP")){on=true;continue;}if(u.StartsWith("END GROUP")){on=false;continue;}if(!on||u=="")continue;
   var m=Regex.Match(u,@"^(_\S+)\s*(.*)$");if(m.Success){cur=m.Groups[1].Value;List<int> lst;if(!d.TryGetValue(cur,out lst))d[cur]=lst=new List<int>();lst.AddRange(RedundancyFactor.MemberList(m.Groups[2].Value));}
   else if(Regex.IsMatch(u,@"^[A-Z]"))cur=null;else if(cur!=null)d[cur].AddRange(RedundancyFactor.MemberList(u));}return d;}
 /* storage: the live case titled LL3 (else the third live case); dead: every Dead case. Notes say what was not read. */
 internal static List<StoreyWeight> Compute(string text,StaadModel m,out List<string> notes){return Compute(text,m,true,out notes);}
 internal static List<StoreyWeight> Compute(string text,StaadModel m,bool storage,out List<string> notes){notes=new List<string>();var result=new List<StoreyWeight>();if(m==null||m.ZUp){notes.Add("needs the STAAD model with Y up");return result;}
  double k=m.ToMetre;var levels=StructuralIrregularity.StoreyLevels(m);if(levels.Count<2){notes.Add("no storey levels found in the model");return result;}double baseH=levels[0];
  foreach(var h in levels.Skip(1))result.Add(new StoreyWeight{Level=h*k,Height=(h-baseH)*k});
  Action<double,double,bool,double,double> add=(hModel,kn,isStorage,xm,zm)=>{if(kn==0||double.IsNaN(kn))return;if(hModel<baseH+(levels[1]-baseH)*0.5)return;var lv=result.OrderBy(r=>Math.Abs(r.Level-hModel*k)).First();if(double.IsNaN(xm)||double.IsNaN(zm)||double.IsInfinity(xm)||double.IsInfinity(zm)){xm=0;zm=0;lv.Unplaced+=kn;}else lv.Parts.Add(new[]{xm,zm,isStorage?0.25*kn:kn});if(isStorage){lv.Storage+=kn;lv.StorX+=kn*xm;lv.StorZ+=kn*zm;}else{lv.Dead+=kn;lv.DeadX+=kn*xm;lv.DeadZ+=kn*zm;}};
  Func<StaadJoint,double> PX=j=>m.P1(j)*k,PZ=j=>m.P2(j)*k;
  /* elements (plates) */
  var elements=new Dictionary<int,int[]>();var memberArea=new Dictionary<int,double>();var plateT=new Dictionary<int,double>();var density=new Dictionary<int,double>();var plateDensity=new Dictionary<int,double>();
  var materials=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase){{"CONCRETE",23.5616},{"STEEL",76.8195},{"ALUMINUM",26.6018}};double defDensity=23.5616;
  string block="",matName="";double len=k,force=1;bool unknownSections=false,dead=false,storageCase=false,inLoad=false;var cases=new List<string[]>();
  /* which load headers are dead / storage */
  {var refs=StaadCombinations.ReferenceLoads(text);var lives=refs.Where(r=>r[1]=="LIVE").ToList();var ll3=lives.FirstOrDefault(r=>Regex.Replace(r[2]??"",@"\s","").ToUpperInvariant()=="LL3");if(ll3==null&&lives.Count>=3)ll3=lives[2];if(!storage)ll3=null;
   foreach(var r in refs)cases.Add(new[]{r[0],r[1]=="DEAD"?"D":ll3!=null&&r[0]==ll3[0]?"S":""});}
  bool refsGiven=cases.Count>0;
  groups=ReadGroups(text);var unread=new List<string>();List<WindPlanLevel> planList=null;Func<List<WindPlanLevel>> plans=()=>planList??(planList=AllPlans(m));
  foreach(var line in Joined(text)){if(line==""||line.StartsWith("*"))continue;string u=line.ToUpperInvariant();
   if(u.StartsWith("UNIT")){len=LengthOf(u,len);force=ForceOf(u,force);continue;}
   if(u.StartsWith("ELEMENT INCI")){block="E";u=Regex.Replace(u,@"^ELEMENT\s+INCI\w*(\s+SHELL)?","").Trim();if(u=="")continue;}
   else if(u.StartsWith("MEMBER PROP")){block="P";continue;}
   else if(u.StartsWith("ELEMENT PROP")){block="T";continue;}
   else if(u.StartsWith("DEFINE MATERIAL")){block="MAT";continue;}
   else if(u.StartsWith("END DEFINE MATERIAL")){block="";continue;}
   else if(u.StartsWith("CONSTANT")){block="C";continue;}
   else if(u.StartsWith("DEFINE REFERENCE")){block="REF";continue;}
   else if(u.StartsWith("END DEFINE REFERENCE")){block="";inLoad=false;continue;}
   else if(u.StartsWith("LOAD COMB")||u.StartsWith("PERFORM")||u.StartsWith("FINISH")||u.StartsWith("DEFINE UBC")||u.StartsWith("DEFINE IBC")||u.StartsWith("DEFINE 1893")||u.StartsWith("DEFINE ENVELOPE")){block="";inLoad=false;continue;}
   if(block=="REF"||!refsGiven&&Regex.IsMatch(u,@"^LOAD\s+\d")){var lm=Regex.Match(u,@"^LOAD\s+(R?\d+)\b(.*)$");if(lm.Success){inLoad=true;string id=lm.Groups[1].Value;var c=cases.FirstOrDefault(x=>x[0]==id);
     if(c!=null){dead=c[1]=="D";storageCase=c[1]=="S";}else{var tm=Regex.Match(lm.Groups[2].Value,@"LOADTYPE\s+(\S+)(?:.*TITLE\s+(.*))?");string type=tm.Success?tm.Groups[1].Value:"",title=tm.Success?Regex.Replace(tm.Groups[2].Value,@"\s",""):"";dead=type=="DEAD";storageCase=storage&&type=="LIVE"&&title=="LL3";}continue;}}
   if(Regex.IsMatch(u,@"^LOAD\s+\d")&&refsGiven){inLoad=false;continue;}
   if(block=="E"){foreach(var part in u.TrimEnd('-').Split(';')){var t=part.Trim().Split(new[]{' ','\t',','},StringSplitOptions.RemoveEmptyEntries).Select(Num).ToArray();if(t.Length>=4&&t.All(v=>!double.IsNaN(v)))elements[(int)t[0]]=t.Skip(1).Select(v=>(int)v).ToArray();}if(!Regex.IsMatch(u,@"^[\d\s;\-]+$"))block="";continue;}
   if(block=="P"){if(Regex.IsMatch(u,@"^[A-Z]")&&!Regex.IsMatch(u,@"^(ALL|MEMB)")){block="";}else{var pm=Regex.Match(u,@"^(.*?)\s*(PRIS|TABLE|TAPERED|UPTABLE)\b(.*)$");if(pm.Success){var list=List(pm.Groups[1].Value,m.Members.Keys);
      if(pm.Groups[2].Value=="PRIS"){var yd=Regex.Match(pm.Groups[3].Value,@"\bYD\s+([\d.Ee+-]+)");var zd=Regex.Match(pm.Groups[3].Value,@"\bZD\s+([\d.Ee+-]+)");var ax=Regex.Match(pm.Groups[3].Value,@"\bAX\s+([\d.Ee+-]+)");double a=double.NaN;
        if(ax.Success)a=Num(ax.Groups[1].Value)*len*len;else if(yd.Success&&zd.Success)a=Num(yd.Groups[1].Value)*Num(zd.Groups[1].Value)*len*len;else if(yd.Success){double d=Num(yd.Groups[1].Value)*len;a=Math.PI*d*d/4;}
        foreach(var no in list)if(!double.IsNaN(a))memberArea[no]=a;}else unknownSections=true;}continue;}}
   if(block=="T"){if(Regex.IsMatch(u,@"^[A-Z]")&&!u.StartsWith("ALL")){block="";}else{var tm=Regex.Match(u,@"^(.*?)\s*TH\w*\s+([\d.Ee+-]+)");if(tm.Success)foreach(var no in List(tm.Groups[1].Value,elements.Keys))plateT[no]=Num(tm.Groups[2].Value)*len;continue;}}
   if(block=="MAT"){var im=Regex.Match(u,@"^ISOTROPIC\s+(\S+)");if(im.Success){matName=im.Groups[1].Value;continue;}var dm=Regex.Match(u,@"^DENSITY\s+([\d.Ee+-]+)");if(dm.Success&&matName!=""){materials[matName]=Num(dm.Groups[1].Value)*force/(len*len*len);}continue;}
   if(block=="C"){var dm=Regex.Match(u,@"^DEN\w*\s+([\d.Ee+-]+)\s*(.*)$");if(dm.Success){double d=Num(dm.Groups[1].Value)*force/(len*len*len);var rest=dm.Groups[2].Value;if(Regex.IsMatch(rest,@"\bALL\b")||rest.Trim()==""){defDensity=d;}else{foreach(var no in List(Regex.Replace(rest,@"^(MEMB\w*|ELEM\w*)",""),m.Members.Keys))density[no]=d;}continue;}
    var mm=Regex.Match(u,@"^MATERIAL\s+(\S+)\s*(.*)$");if(mm.Success){double d;if(!materials.TryGetValue(mm.Groups[1].Value,out d))continue;var rest=mm.Groups[2].Value;if(Regex.IsMatch(rest,@"\bALL\b")){defDensity=d;}else{bool el=Regex.IsMatch(rest,@"^ELEM");foreach(var no in List(Regex.Replace(rest,@"^(MEMB\w*|ELEM\w*)",""),el?(IEnumerable<int>)elements.Keys:m.Members.Keys))(el?plateDensity:density)[no]=d;}continue;}
    if(Regex.IsMatch(u,@"^[A-Z]")&&!Regex.IsMatch(u,@"^(E|POISSON|ALPHA|DAMP|BETA|G)\b"))block="";else continue;}
   if(!inLoad||!(dead||storageCase))continue;
   /* gravity loads of a dead / storage case */
   if(u.StartsWith("SELFWEIGHT")){double f=Math.Abs(Num((Regex.Match(u,@"\bY\s+(-?[\d.Ee+-]+)").Groups[1].Value)));if(double.IsNaN(f))f=1;
     foreach(var mb in m.Members.Values){double a;if(!memberArea.TryGetValue(mb.No,out a))continue;var ja=m.Joints[mb.A];var jb=m.Joints[mb.B];double l=Dist(ja,jb)*k,d=density.ContainsKey(mb.No)?density[mb.No]:defDensity,w=a*l*d*f;add(m.H(ja),w/2,storageCase,PX(ja),PZ(ja));add(m.H(jb),w/2,storageCase,PX(jb),PZ(jb));}
     foreach(var e in elements){double t;if(!plateT.TryGetValue(e.Key,out t))continue;double area=PlateArea(m,e.Value)*k*k,d=plateDensity.ContainsKey(e.Key)?plateDensity[e.Key]:defDensity;double w=area*t*d*f;foreach(var j in e.Value)if(m.Joints.ContainsKey(j))add(m.H(m.Joints[j]),w/e.Value.Length,storageCase,PX(m.Joints[j]),PZ(m.Joints[j]));}
     if(memberArea.Count==0&&m.Members.Count>0)notes.Add("SELFWEIGHT: no PRIS member sections read");continue;}
   if(Regex.IsMatch(u,@"^(FLOOR|ONEWAY|MEMBER|JOINT|ELEMENT|AREA)\s+LOAD")||u=="REFERENCE LOAD"||Regex.IsMatch(u,@"^R\d+\s")){continue;}
   /* a floor group: "_FLR1 FLOAD -3 GY" - the closed panels inside the box of its members at their level */
   var fg=Regex.Match(u,@"^(_\S+)\s+FLOAD\s+(-?[\d.Ee+-]+)");
   if(fg.Success&&groups!=null&&groups.ContainsKey(fg.Groups[1].Value)){double p=Math.Abs(Num(fg.Groups[2].Value))*force/(len*len);var js=groups[fg.Groups[1].Value].Where(m.Members.ContainsKey).SelectMany(no=>new[]{m.Members[no].A,m.Members[no].B}).Where(m.Joints.ContainsKey).Select(j=>m.Joints[j]).ToList();
     if(js.Count>0){double hm=js.Average(j=>m.H(j));/* panel by panel, so each block of the level gets its own floor weight */foreach(var c in FloorCells(plans(),hm*k,js.Min(j=>j.X)*k-0.01,js.Max(j=>j.X)*k+0.01,js.Min(j=>j.Z)*k-0.01,js.Max(j=>j.Z)*k+0.01))add(hm,p*c[2],storageCase,c[0],c[1]);}continue;}
   /* linear / trapezoidal member loads in the gravity direction: the average of the two ends over the loaded length */
   var tl=Regex.Match(u,@"^(.*?)\s*(LIN|TRAP)\s+(GY|Y|PY)\s+(-?[\d.Ee+-]+)\s+(-?[\d.Ee+-]+)\s*(-?[\d.Ee+-]+)?\s*(-?[\d.Ee+-]+)?");
   if(tl.Success){double w1=Math.Abs(Num(tl.Groups[4].Value))*force/len,w2=Math.Abs(Num(tl.Groups[5].Value))*force/len;foreach(var no in List(tl.Groups[1].Value,m.Members.Keys)){StaadMember mb;if(!m.Members.TryGetValue(no,out mb)||!m.Joints.ContainsKey(mb.A)||!m.Joints.ContainsKey(mb.B))continue;var ja=m.Joints[mb.A];var jb=m.Joints[mb.B];double l=Dist(ja,jb)*k;
      double kn;if(tl.Groups[2].Value=="LIN"){/* STAAD LIN w1 w2 w3: linear from w1 to w2 over the member; w1 = w2 = 0 and w3 = the peak at mid-span (triangle) */double w3=tl.Groups[6].Success?Math.Abs(Num(tl.Groups[6].Value))*force/len:0;if(double.IsNaN(w3))w3=0;kn=w1==0&&w2==0?w3*l/2:(w1+w2)/2*l;}
      else{double d1=tl.Groups[6].Success?Num(tl.Groups[6].Value)*len:0,d2=tl.Groups[7].Success?Num(tl.Groups[7].Value)*len:l;if(double.IsNaN(d1))d1=0;if(double.IsNaN(d2)||d2<=0)d2=l;kn=(w1+w2)/2*Math.Max(0,Math.Min(d2,l)-d1);}add(m.H(ja),kn/2,storageCase,PX(ja),PZ(ja));add(m.H(jb),kn/2,storageCase,PX(jb),PZ(jb));}continue;}
   /* STAAD writes "YRANGE y1 y2 FLOAD p XRANGE .. ZRANGE .. GY" (owner, 29 November 2026: "baka self weight lang ang tinignan mo?"); "FY p" kept for older text */
   var fl=Regex.Match(u,@"YRANGE\s+(-?[\d.Ee+-]+)\s+(-?[\d.Ee+-]+)\s+(?:FLOAD|ONE|F?Y)\s+(-?[\d.Ee+-]+)(.*)$");
   if(fl.Success){double y1=Num(fl.Groups[1].Value),y2=Num(fl.Groups[2].Value),p=Math.Abs(Num(fl.Groups[3].Value))*force/(len*len);var rest=fl.Groups[4].Value;var xr=Regex.Match(rest,@"XRANGE\s+(-?[\d.Ee+-]+)\s+(-?[\d.Ee+-]+)");var zr=Regex.Match(rest,@"ZRANGE\s+(-?[\d.Ee+-]+)\s+(-?[\d.Ee+-]+)");
     double x1=xr.Success?Num(xr.Groups[1].Value)*len/k:double.MinValue,x2=xr.Success?Num(xr.Groups[2].Value)*len/k:double.MaxValue,z1=zr.Success?Num(zr.Groups[1].Value)*len/k:double.MinValue,z2=zr.Success?Num(zr.Groups[2].Value)*len/k:double.MaxValue;
     /* every beam level inside the Y range (penthouse / stair roof, mezzanine, roof without DIA too): its weight goes to the nearest storey, like every other load */
     foreach(var pl in plans()){if(pl.Y<y1*len-1e-6||pl.Y>y2*len+1e-6)continue;foreach(var c in FloorCells(new List<WindPlanLevel>{pl},pl.Y,x1*k,x2*k,z1*k,z2*k))add(pl.Y/k,p*c[2],storageCase,c[0],c[1]);}continue;}
   var ml=Regex.Match(u,@"^(.*?)\s*(UNI|CON)\s+(GY|Y|PY)\s+(-?[\d.Ee+-]+)\s*(-?[\d.Ee+-]+)?\s*(-?[\d.Ee+-]+)?");
   if(ml.Success&&Regex.IsMatch(ml.Groups[1].Value,@"^[\d\s_]|^ALL|TO")){double w=Math.Abs(Num(ml.Groups[4].Value))*force;bool uni=ml.Groups[2].Value=="UNI";
     foreach(var no in List(ml.Groups[1].Value,m.Members.Keys)){StaadMember mb;if(!m.Members.TryGetValue(no,out mb)||!m.Joints.ContainsKey(mb.A)||!m.Joints.ContainsKey(mb.B))continue;var ja=m.Joints[mb.A];var jb=m.Joints[mb.B];double l=Dist(ja,jb)*k;
      double kn;if(uni){double d1=ml.Groups[5].Success?Num(ml.Groups[5].Value)*len:0,d2=ml.Groups[6].Success?Num(ml.Groups[6].Value)*len:l;if(double.IsNaN(d1))d1=0;if(double.IsNaN(d2)||d2<=0)d2=l;kn=w/len*Math.Max(0,Math.Min(d2,l)-d1);}else kn=w;
      add(m.H(ja),kn/2,storageCase,PX(ja),PZ(ja));add(m.H(jb),kn/2,storageCase,PX(jb),PZ(jb));}continue;}
   var jl=Regex.Match(u,@"^(.*?)\s*FY\s+(-?[\d.Ee+-]+)");
   if(jl.Success&&Regex.IsMatch(jl.Groups[1].Value,@"^[\d\s]|TO")&&!u.Contains("PR")){double p=Math.Abs(Num(jl.Groups[2].Value))*force;/* the joint list ends at the first force / moment ("5 6 FX 10 FY -3") */string jlist=Regex.Split(jl.Groups[1].Value,@"\b(?:FX|FY|FZ|MX|MY|MZ)\b")[0];foreach(var no in RedundancyFactor.MemberList(jlist))if(m.Joints.ContainsKey(no))add(m.H(m.Joints[no]),p,storageCase,PX(m.Joints[no]),PZ(m.Joints[no]));continue;}
   var pr=Regex.Match(u,@"^(.*?)\s*PR\s+(?:GY\s+)?(-?[\d.Ee+-]+)");
   if(pr.Success){double p=Math.Abs(Num(pr.Groups[2].Value))*force/(len*len);foreach(var no in List(pr.Groups[1].Value,elements.Keys)){int[] js;if(!elements.TryGetValue(no,out js))continue;double w=p*PlateArea(m,js)*k*k;foreach(var j in js)if(m.Joints.ContainsKey(j))add(m.H(m.Joints[j]),w/js.Length,storageCase,PX(m.Joints[j]),PZ(m.Joints[j]));}continue;}
   if(!Regex.IsMatch(u,@"\b(GX|GZ|X|Z|FX|FZ|MX|MY|MZ|UMOM|CMOM|GMOM)\s+-?[\d.]"))unread.Add(line);
  }
  if(unread.Count>0)notes.Add("dead load lines not counted ("+unread.Count+"): "+string.Join(" | ",unread.Take(5))+(unread.Count>5?" ...":""));
  if(elements.Count==0)notes.Add("no slab (plate) elements in the model: the slab weight is counted only through the dead load FLOOR LOADs");
  if(unknownSections)notes.Add("members with TABLE / tapered sections: their selfweight is not counted (PRIS sections only)");
  if(!refsGiven&&!cases.Any())notes.Add("no DEFINE REFERENCE LOADS: the Dead / Live load cases of the model were read");
  return result;}
 static double Dist(StaadJoint a,StaadJoint b){return Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Y-b.Y)*(a.Y-b.Y)+(a.Z-b.Z)*(a.Z-b.Z));}
 static double PlateArea(StaadModel m,int[] js){var p=js.Where(m.Joints.ContainsKey).Select(j=>m.Joints[j]).ToList();if(p.Count<3)return 0;double ax=0,ay=0,az=0;for(int i=0;i<p.Count;i++){var a=p[i];var b=p[(i+1)%p.Count];ax+=a.Y*b.Z-a.Z*b.Y;ay+=a.Z*b.X-a.X*b.Z;az+=a.X*b.Y-a.Y*b.X;}return 0.5*Math.Sqrt(ax*ax+ay*ay+az*az);}
 /* floor area at a level (metres) inside the X / Z ranges: the closed beam panels of the plan (STAAD spreads a FLOOR LOAD over them) */
 static double FloorArea(StaadModel m,double levelM,double x1,double x2,double z1,double z2){double cx,cz;return FloorArea(m,levelM,x1,x2,z1,z2,out cx,out cz);}
 /* every beam level of the plan from the lowest joint of the model, so basement floors below Y = 0 are kept */
 internal static List<WindPlanLevel> AllPlans(StaadModel m){string note;if(m==null||m.ZUp||m.Joints.Count==0)return new List<WindPlanLevel>();return WindEdgeLoads.Plans(m,m.Joints.Values.Min(j=>m.H(j))*m.ToMetre-1e-3,1e9,out note,true);}
 /* the closed panel cells of the floor inside the ranges: {x, z, area} in metres */
 static List<double[]> FloorCells(List<WindPlanLevel> plans,double levelM,double x1,double x2,double z1,double z2){var list=new List<double[]>();var p=plans.OrderBy(q=>Math.Abs(q.Y-levelM)).FirstOrDefault();if(p==null||Math.Abs(p.Y-levelM)>0.05)return list;
  foreach(var pn in WindEdgeLoads.Panels(p)){if(!pn.Closed||pn.Opening)continue;foreach(var c in pn.Cells){double cx=(p.Xs[c[0]]+p.Xs[c[0]+1])/2,cz=(p.Zs[c[1]]+p.Zs[c[1]+1])/2;if(cx<x1||cx>x2||cz<z1||cz>z2)continue;list.Add(new[]{cx,cz,(p.Xs[c[0]+1]-p.Xs[c[0]])*(p.Zs[c[1]+1]-p.Zs[c[1]])});}}return list;}
 static double FloorArea(StaadModel m,double levelM,double x1,double x2,double z1,double z2,out double gx,out double gz){gx=double.NaN;gz=double.NaN;double sx=0,sz=0;var plans=AllPlans(m);var p=plans.OrderBy(q=>Math.Abs(q.Y-levelM)).FirstOrDefault();if(p==null||Math.Abs(p.Y-levelM)>0.05)return 0;double a=0;
  foreach(var pn in WindEdgeLoads.Panels(p)){if(!pn.Closed||pn.Opening)continue;foreach(var c in pn.Cells){double cx=(p.Xs[c[0]]+p.Xs[c[0]+1])/2,cz=(p.Zs[c[1]]+p.Zs[c[1]+1])/2;if(cx<x1||cx>x2||cz<z1||cz>z2)continue;double da=(p.Xs[c[0]+1]-p.Xs[c[0]])*(p.Zs[c[1]+1]-p.Zs[c[1]]);a+=da;sx+=da*cx;sz+=da*cz;}}if(a>0){gx=sx/a;gz=sz/a;}return a;}
 /* the Dead reference loads of the model and whether one of them already has SELFWEIGHT (owner, 29 November 2026: "dapat kasama ang DL sa reference load") */
 internal static List<string> DeadReferences(string text,out bool selfweightInside){var list=new List<string>();selfweightInside=false;bool inRef=false;string cur="";bool curDead=false;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string u=Regex.Replace(raw.Trim(),@"^\d+\.\s+","").ToUpperInvariant();if(u==""||u.StartsWith("*"))continue;
   if(u.StartsWith("DEFINE REFERENCE")){inRef=true;continue;}if(u.StartsWith("END DEFINE REFERENCE")){inRef=false;continue;}if(!inRef)continue;
   var m=Regex.Match(u,@"^LOAD\s+(R\d+)\s+LOADTYPE\s+(\S+)");if(m.Success){cur=m.Groups[1].Value;curDead=m.Groups[2].Value=="DEAD";if(curDead)list.Add(cur);continue;}
   if(curDead&&u.StartsWith("SELFWEIGHT"))selfweightInside=true;}
  return list;}
 /* "level weight" lines for the irregularity check and "height@weight" for the Earthquake sheet */
 internal static string Lines(List<StoreyWeight> w){return string.Join("\r\n",w.Select(x=>x.Level.ToString("0.###",Ci)+" "+x.W.ToString("0.#",Ci)));}
 internal static string Levels(List<StoreyWeight> w){return string.Join(", ",w.Select(x=>x.Height.ToString("0.###",Ci)+"@"+x.W.ToString("0.#",Ci)));}
}
}
