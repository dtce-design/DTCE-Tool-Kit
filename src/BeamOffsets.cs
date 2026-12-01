using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Beam offsets for STAAD (owner, 29 November 2026: "upload staad file tapos magoffset yung mga beams tapos copy yung offset sa staad na lang";
   "automatic yung top of beam = floor level tapos rigid end sa column face"; "yung eccentric beam dapat pwede magselect ng madaming beam tapos gagawin
   eccentric agad"): MEMBER OFFSET in global axes, model units.
   - Top of beam = floor level: the beam drops by half its depth (PRIS YD), so its top is at the joint level.
   - Rigid end at the column face: a beam end on a column moves along the beam towards the span by the column's half dimension in that direction
     (column PRIS YD along global X, ZD along global Z for a vertical member with BETA 0; a rotated column swaps them).
   - Eccentric beam: the beam moves sideways in plan so its outer face is flush with the outer face of the column: (column half width across the beam
     - beam half width), away from the centre of its floor. */
sealed class OffsetBeam {public int No,A,B;public double Level,Length,Yd,Zd;public bool HasSection;public double StartCol,EndCol,StartColAcross,EndColAcross;/* the columns at the ends (0 = none) and the column a straight eccentric run is flushed with (owner, 30 November 2026: "yung pwede lahat ifluflush sa isang column seselect") */public int StartColNo,EndColNo,FlushColumn;public bool Eccentric;public int Side;/* sideways shift in plan when eccentric (x, z) */public double Sx,Sz;/* +1 / -1 / 0 = automatic */
 public double[] Start=new double[3],End=new double[3];public string Note="";}
/* the units of a STAAD input (BeamOffsets.Units) */
sealed class StaadUnits {public bool BeforeCoordinates;public string AfterProperties;}
sealed class OffsetOptions {public bool TopFlush=true,RigidEnds=true;/* eccentric straight runs (owner, 30 November 2026: "or lagyan ng option"): "Smallest" one offset flush with the smallest column (default), "Largest" flush with the largest column, "Each" every span flush with its own column */public string Run="Smallest";}
static class BeamOffsets {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 /* the two sides of a beam named by the global axis (owner, 29 November 2026: "yung sa eccentric pwede kasi sa magkabilang side e"): side +1 moves
    along (-uz, ux) in plan */
 internal static string SideName(StaadModel m,OffsetBeam b,int side){if(side==0)return "Choose the side";var a=m.Joints[b.A];var e=m.Joints[b.B];double ux=(e.X-a.X)/b.Length,uz=(m.ZUp?(e.Y-a.Y):(e.Z-a.Z))/b.Length;double nx=-uz*side,nz=ux*side;
  string z=m.ZUp?"Y":"Z";return Math.Abs(nx)>=Math.Abs(nz)?(nx>0?"+X side":"-X side"):(nz>0?"+"+z+" side":"-"+z+" side");}
 internal static string F(double v){return Math.Abs(v)<5e-7?"0":v.ToString("0.###",Ci);}
 static double Num(string s){double v;return double.TryParse(s,NumberStyles.Float,Ci,out v)?v:double.NaN;}
 /* PRIS YD / ZD and BETA per member (model length units of the MEMBER PROPERTY block) */
 internal static void ReadSections(string text,StaadModel m,Dictionary<int,double[]> sections,Dictionary<int,double> beta){ReadSections(text,m,sections,beta,null);}
 /* round: the members given PRIS YD alone (a circular section in STAAD) */
 internal static void ReadSections(string text,StaadModel m,Dictionary<int,double[]> sections,Dictionary<int,double> beta,HashSet<int> round){StaadUnits units;ReadSections(text,m,sections,beta,round,out units);}
 /* the STAAD length word of a UNIT line (MMS, CM, METER, FEET, INCHES), null when it names no length; its size in metres */
 internal static string LengthWord(string u){u=(u??"").ToUpperInvariant();if(Regex.IsMatch(u,@"\bMMS?\b"))return "MMS";if(Regex.IsMatch(u,@"\bCMS?\b"))return "CM";if(Regex.IsMatch(u,@"\b(METER|METRES?|METERS?|M)\b"))return "METER";if(Regex.IsMatch(u,@"\b(FEET|FT)\b"))return "FEET";if(Regex.IsMatch(u,@"\b(INCH|INCHES|IN)\b"))return "INCHES";return null;}
 static double WordMetre(string w){return w=="MMS"?0.001:w=="CM"?0.01:w=="FEET"?0.3048:w=="INCHES"?0.0254:1;}
 /* the units of a STAAD input as the sections are read: whether a UNIT line stands before JOINT COORDINATES, and the length unit in effect at
    the end of MEMBER PROPERTY (the last UNIT line when the input has no MEMBER PROPERTY block); null = no UNIT line */
 internal static StaadUnits Units(string text){var m=new StaadModel();StaadUnits u;ReadSections(text,m,new Dictionary<int,double[]>(),new Dictionary<int,double>(),null,out u);return u;}
 internal static void ReadSections(string text,StaadModel m,Dictionary<int,double[]> sections,Dictionary<int,double> beta,HashSet<int> round,out StaadUnits units){string block="";double unit=1,coordUnit=m.ToMetre;
  units=new StaadUnits();string word=null;bool props=false,coords=false;
  foreach(var raw in Joined(text)){string u=Regex.Replace(raw.Trim(),@"^\d+\.\s+","").ToUpperInvariant();if(u==""||u.StartsWith("*"))continue;
   if(u.StartsWith("UNIT")){string w=LengthWord(u);if(w!=null){word=w;unit=WordMetre(w);}if(!coords)units.BeforeCoordinates=true;continue;}
   if(u.StartsWith("JOINT COORD"))coords=true;
   if(block=="P"&&Regex.IsMatch(u,@"^[A-Z]")&&!u.StartsWith("ALL")&&!u.StartsWith("MEMB")&&!Regex.IsMatch(u,@"\bPRIS\b"))units.AfterProperties=word;
   if(u.StartsWith("MEMBER PROP")){block="P";props=true;continue;}if(u.StartsWith("CONSTANT")){block="C";continue;}
   if(block=="P"){var pm=Regex.Match(u,@"^(.*?)\s*PRIS\s+(.*)$");if(pm.Success){var yd=Regex.Match(pm.Groups[2].Value,@"\bYD\s+([\d.Ee+-]+)");var zd=Regex.Match(pm.Groups[2].Value,@"\bZD\s+([\d.Ee+-]+)");
      if(yd.Success){double y=Num(yd.Groups[1].Value)*unit/coordUnit,z=zd.Success?Num(zd.Groups[1].Value)*unit/coordUnit:y;foreach(var no in List(pm.Groups[1].Value,m)){sections[no]=new[]{y,z};if(round!=null){if(zd.Success)round.Remove(no);else round.Add(no);}}}continue;}
     if(Regex.IsMatch(u,@"^[A-Z]")&&!u.StartsWith("ALL")&&!u.StartsWith("MEMB"))block="";else continue;}
   if(block=="C"){var bm=Regex.Match(u,@"^BETA\s+(-?[\d.Ee+-]+)\s+(.*)$");if(bm.Success){double b=Num(bm.Groups[1].Value);foreach(var no in List(Regex.Replace(bm.Groups[2].Value,@"^MEMB\w*",""),m))beta[no]=b;continue;}if(Regex.IsMatch(u,@"^[A-Z]")&&!Regex.IsMatch(u,@"^(E|POISSON|DENSITY|ALPHA|DAMP|G|MATERIAL)\b"))block="";}}
  /* still in MEMBER PROPERTY at the end, or no such block: the last length unit */if(block=="P"||!props)units.AfterProperties=word;}
 /* STAAD continues a line that ends with " -" on the next one (long member lists before PRIS): joined here, so those members get their
    sections (owner, 29 November 2026: "bat di nakikita yung columns") */
 internal static IEnumerable<string> Joined(string text){var acc=new StringBuilder();foreach(var raw in (text??"").Replace("\r","").Split('\n')){string l=Regex.Replace(raw.Trim(),@"^\d+\.\s+","");
   if(l.StartsWith("*")){if(acc.Length==0)yield return l;continue;}if(l.EndsWith(" -")||l=="-"){acc.Append(l.Substring(0,l.Length-1)).Append(' ');continue;}
   acc.Append(l);yield return acc.ToString();acc.Clear();}if(acc.Length>0)yield return acc.ToString();}
 static List<int> List(string text,StaadModel m){var u=(text??"").ToUpperInvariant().Replace("MEMBER","");if(Regex.IsMatch(u,@"\bALL\b"))return m.Members.Keys.ToList();return RedundancyFactor.MemberList(u);}
 static bool Vertical(StaadModel m,StaadMember mb){var a=m.Joints[mb.A];var b=m.Joints[mb.B];double dh=Math.Abs(m.H(a)-m.H(b)),dp=Math.Sqrt(Math.Pow(m.P1(a)-m.P1(b),2)+Math.Pow(m.P2(a)-m.P2(b),2));return dp<1e-6*Math.Max(1,dh)&&dh>0;}
 static bool Horizontal(StaadModel m,StaadMember mb){var a=m.Joints[mb.A];var b=m.Joints[mb.B];return Math.Abs(m.H(a)-m.H(b))<1e-6&&(a.X!=b.X||a.Z!=b.Z||a.Y!=b.Y);}
 /* the beams of the model with their columns at each end */
 internal static List<OffsetBeam> Beams(string text,out StaadModel model,out List<string> notes){notes=new List<string>();model=RedundancyFactor.ReadModel(text);var m=model;if(m.ZUp)notes.Add("SET Z UP models: the offsets are written for Y up; check them.");
  var sec=new Dictionary<int,double[]>();var beta=new Dictionary<int,double>();ReadSections(text,m,sec,beta);var list=new List<OffsetBeam>();
  var cols=m.Members.Values.Where(mb=>m.Joints.ContainsKey(mb.A)&&m.Joints.ContainsKey(mb.B)&&Vertical(m,mb)).ToList();
  foreach(var mb in m.Members.Values.Where(x=>m.Joints.ContainsKey(x.A)&&m.Joints.ContainsKey(x.B)&&Horizontal(m,x)).OrderBy(x=>x.No)){var a=m.Joints[mb.A];var b=m.Joints[mb.B];
   var ob=new OffsetBeam{No=mb.No,A=mb.A,B=mb.B,Level=m.H(a),Length=Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Y-b.Y,2)+Math.Pow(a.Z-b.Z,2))};double[] s;if(sec.TryGetValue(mb.No,out s)){ob.Yd=s[0];ob.Zd=s[1];ob.HasSection=true;}
   double ux=(b.X-a.X)/ob.Length,uz=(m.ZUp?(b.Y-a.Y):(b.Z-a.Z))/ob.Length;
   Func<int,double[]> col=j=>{/* the column below (or above) the joint: half its dimension along the beam and across it */foreach(var c in cols){if(c.A!=j&&c.B!=j)continue;double[] cs;if(!sec.TryGetValue(c.No,out cs))continue;double bt;beta.TryGetValue(c.No,out bt);
     double hx=cs[0]/2,hz=cs[1]/2;if(Math.Abs(Math.Abs(bt)%180-90)<1e-6){var t=hx;hx=hz;hz=t;}double along=Math.Abs(ux)*hx+Math.Abs(uz)*hz,across=Math.Abs(uz)*hx+Math.Abs(ux)*hz;return new[]{along,across,c.No};}return null;};
   var ca=col(mb.A);var cb=col(mb.B);if(ca!=null){ob.StartCol=ca[0];ob.StartColAcross=ca[1];ob.StartColNo=(int)ca[2];}if(cb!=null){ob.EndCol=cb[0];ob.EndColAcross=cb[1];ob.EndColNo=(int)cb[2];}list.Add(ob);}
  if(sec.Count==0)notes.Add("No PRIS sections were read from MEMBER PROPERTY: the depths and column sizes are unknown.");
  else{var noSec=cols.Where(c=>!sec.ContainsKey(c.No)).Select(c=>c.No).OrderBy(x=>x).ToList();if(noSec.Count>0)notes.Add(noSec.Count+" columns have no PRIS YD / ZD (e.g. "+string.Join(", ",noSec.Take(5))+"): drawn dashed; their rigid ends and eccentric offsets are not computed.");
   var noBeam=list.Where(b=>!b.HasSection).Count();if(noBeam>0)notes.Add(noBeam+" beams have no PRIS YD / ZD: no top-of-beam offset for them.");}
  return list;}
 /* the straight runs of eccentric beams: collinear beams joined end to end, eccentric to the same side (the side is always chosen by the engineer,
    owner 29 November 2026: "eccentric side huwag gawin automatic") */
 internal static List<List<OffsetBeam>> Runs(List<OffsetBeam> beams,StaadModel m){Func<OffsetBeam,double[]> dir=x=>{var a=m.Joints[x.A];var e=m.Joints[x.B];return new[]{(e.X-a.X)/x.Length,((m.ZUp?e.Y:e.Z)-(m.ZUp?a.Y:a.Z))/x.Length};};
  var ecc=beams.Where(b=>b.Eccentric&&b.Side!=0).ToList();var sv=ecc.ToDictionary(b=>b,b=>{var d=dir(b);return new[]{b.Side*-d[1],b.Side*d[0]};});var runs=new List<List<OffsetBeam>>();var done=new HashSet<OffsetBeam>();
  foreach(var b0 in ecc){if(done.Contains(b0))continue;var run=new List<OffsetBeam>{b0};done.Add(b0);var q=new Queue<OffsetBeam>();q.Enqueue(b0);
   while(q.Count>0){var c=q.Dequeue();var dc=dir(c);foreach(var y in ecc){if(done.Contains(y)||!(y.A==c.A||y.A==c.B||y.B==c.A||y.B==c.B))continue;if(sv[y][0]*sv[c][0]+sv[y][1]*sv[c][1]<0.99)continue;var dy=dir(y);if(Math.Abs(Math.Abs(dy[0]*dc[0]+dy[1]*dc[1])-1)>1e-3)continue;done.Add(y);run.Add(y);q.Enqueue(y);}}
   runs.Add(run);}
  return runs;}
 /* the offsets of every beam */
 internal static void Compute(List<OffsetBeam> beams,StaadModel m,OffsetOptions o){var byLevel=beams.GroupBy(b=>Math.Round(b.Level,3)).ToDictionary(g=>g.Key,g=>{var js=g.SelectMany(b=>new[]{m.Joints[b.A],m.Joints[b.B]}).ToList();return new[]{js.Average(j=>j.X),js.Average(j=>m.ZUp?j.Y:j.Z)};});
  foreach(var b in beams){b.Start=new double[3];b.End=new double[3];b.Note="";b.Sx=0;b.Sz=0;var a=m.Joints[b.A];var e=m.Joints[b.B];double ux=(e.X-a.X)/b.Length,uz=(m.ZUp?(e.Y-a.Y):(e.Z-a.Z))/b.Length;
   if(o.TopFlush&&b.HasSection){b.Start[1]-=b.Yd/2;b.End[1]-=b.Yd/2;}
   if(o.RigidEnds){if(b.StartCol>0){b.Start[0]+=ux*b.StartCol;b.Start[2]+=uz*b.StartCol;}if(b.EndCol>0){b.End[0]-=ux*b.EndCol;b.End[2]-=uz*b.EndCol;}}
   }
  /* eccentric beams: one offset for a whole straight run (owner, 30 November 2026: 321082 / 321083 stepped at the joint of 322023 because their
     columns differ; chose "Tuwid, flush sa mas maliit na column"): the collinear eccentric beams of a line on the same side share the smallest
     offset of the run (the face flush with the smallest column); a span with no column of its own takes the run's offset */
  foreach(var run in Runs(beams,m)){
   /* the face of the run measured from the node line: from its columns (across = half the column across the beam) */
   var faces=run.SelectMany(x=>new[]{x.StartColAcross,x.EndColAcross}).Where(v=>v>0).ToList();int fc=run.Select(x=>x.FlushColumn).FirstOrDefault(x=>x>0);double chosen=double.NaN;
   if(fc>0)foreach(var x in run){if(x.StartColNo==fc&&x.StartColAcross>0)chosen=x.StartColAcross;if(x.EndColNo==fc&&x.EndColAcross>0)chosen=x.EndColAcross;}
   foreach(var b in run){double face=!double.IsNaN(chosen)?chosen:o.Run=="Each"&&Math.Max(b.StartColAcross,b.EndColAcross)>0?Math.Max(b.StartColAcross,b.EndColAcross):faces.Count==0?double.NaN:o.Run=="Largest"?faces.Max():faces.Min();
    if(double.IsNaN(face)||!b.HasSection){b.Note=b.HasSection?"no column size: not made eccentric":"no PRIS section: not made eccentric";continue;}double shift=face-b.Zd/2;if(shift<=0){b.Note="beam as wide as the column: no eccentricity";continue;}
    var a=m.Joints[b.A];var e=m.Joints[b.B];double ux=(e.X-a.X)/b.Length,uz=(m.ZUp?(e.Y-a.Y):(e.Z-a.Z))/b.Length;double vx=b.Side*-uz,vz=b.Side*ux;
    b.Start[0]+=vx*shift;b.Start[2]+=vz*shift;b.End[0]+=vx*shift;b.End[2]+=vz*shift;b.Sx=vx*shift;b.Sz=vz*shift;
    b.Note="eccentric "+F(shift)+" to the "+(b.Side>0?"left":"right")+" of A→B"+(!double.IsNaN(chosen)?" (run flush with column "+fc+")":run.Count>1&&faces.Count>1&&faces.Max()-faces.Min()>1e-6&&o.Run!="Each"?" (one offset for the straight run, flush with its "+(o.Run=="Largest"?"largest":"smallest")+" column)":"");}}
  foreach(var b in beams)if(b.Eccentric&&b.Side==0)b.Note="eccentric: choose the side (+X / -X / +Z / -Z)";
  /* a beam framing into a girder (its end on a joint with no column) follows the girder when the girder is made eccentric (owner, 29 November 2026:
     "kapag yung beam is naka connect sa girder automatic na susunod ang dulo nito, kapag nag offset yung girder susunod yung beam dito") */
  Func<OffsetBeam,double[]> dir=x=>{var a=m.Joints[x.A];var e=m.Joints[x.B];return new[]{(e.X-a.X)/x.Length,((m.ZUp?e.Y:e.Z)-(m.ZUp?a.Y:a.Z))/x.Length};};
  /* and its rigid end stops at the girder face, wherever the girder is (owner: "yung rigid end ng beam susunod sa offset ng girder"): the end is where the
     beam line (with its own sideways shift) meets the girder face on the beam's side; without rigid ends it meets the girder centre line */
  /* a member that runs on through the joint (a collinear member on the other side) is the girder there and is not cut */
  Func<OffsetBeam,int,bool> through=(x,j)=>{var dx=dir(x);return beams.Any(y=>y!=x&&(y.A==j||y.B==j)&&Math.Abs(Math.Abs(dx[0]*dir(y)[0]+dx[1]*dir(y)[1])-1)<1e-3);};
  /* where two beam lines cross at a joint with no column and both run on through it (owner, 30 November 2026: "mali yung rigid end zones ng ibang beam"),
     the girder is the line carried by more columns along it (then the deeper one); the other line, the secondary beam, is cut at the girder face
     on both sides of the joint */
  var colJoints=new HashSet<int>(beams.Where(x=>x.StartCol>0).Select(x=>x.A).Concat(beams.Where(x=>x.EndCol>0).Select(x=>x.B)));
  var score=new Dictionary<OffsetBeam,int>();
  Func<OffsetBeam,int> lineScore=x=>{int sc;if(score.TryGetValue(x,out sc))return sc;var line=new HashSet<OffsetBeam>{x};var q=new Queue<OffsetBeam>();q.Enqueue(x);var dx=dir(x);
   while(q.Count>0){var c=q.Dequeue();foreach(int j in new[]{c.A,c.B})foreach(var y in beams)if(!line.Contains(y)&&(y.A==j||y.B==j)&&Math.Abs(Math.Abs(dx[0]*dir(y)[0]+dx[1]*dir(y)[1])-1)<1e-3){line.Add(y);q.Enqueue(y);}}
   sc=line.SelectMany(y=>new[]{y.A,y.B}).Distinct().Count(colJoints.Contains);foreach(var y in line)score[y]=sc;return sc;};
  Func<OffsetBeam,OffsetBeam,bool> carries=(g,x)=>{int a=lineScore(g),c=lineScore(x);return a>c||a==c&&g.Yd>x.Yd+1e-9;};
  foreach(var b in beams){var u=dir(b);foreach(var end in new[]{0,1}){if((end==0?b.StartCol:b.EndCol)>0)continue;int j=end==0?b.A:b.B;bool thru=through(b,j);
    var cross=beams.Where(x=>x!=b&&(x.A==j||x.B==j)&&Math.Abs(u[0]*dir(x)[0]+u[1]*dir(x)[1])<0.7).ToList();
    OffsetBeam g=thru?cross.Where(x=>through(x,j)&&carries(x,b)).OrderByDescending(lineScore).ThenByDescending(x=>x.Yd).FirstOrDefault()
     :cross.OrderByDescending(x=>through(x,j)).ThenByDescending(lineScore).ThenByDescending(x=>x.Sx!=0||x.Sz!=0).ThenByDescending(x=>x.Yd).FirstOrDefault();if(g==null)continue;
    /* an L corner with no column where both beams end (owner's plan, 30 November 2026: 322016 / 322040 cut at each other's faces left a gap): only the
       supported beam is cut - the beam carried by more columns along its line (then the deeper) runs on to the joint */
    if(!thru&&!through(g,j)&&carries(b,g))continue;
    var d=dir(g);double nx=-d[1],nz=d[0];double ix=end==0?u[0]:-u[0],iz=end==0?u[1]:-u[1];if(nx*ix+nz*iz<0){nx=-nx;nz=-nz;}
    double un=u[0]*nx+u[1]*nz;if(Math.Abs(un)<1e-9)continue;double w=o.RigidEnds&&g.HasSection?g.Zd/2:0;double t=((g.Sx-b.Sx)*nx+(g.Sz-b.Sz)*nz+w)/un;if(Math.Abs(t)<5e-7)continue;
    var v=end==0?b.Start:b.End;v[0]=b.Sx+u[0]*t;v[2]=b.Sz+u[1]*t;
    b.Note=(b.Note.Length>0?b.Note+"; ":"")+(end==0?"START":"END")+(w>0?" rigid end at the face of girder ":" follows girder ")+g.No+(g.Sx!=0||g.Sz!=0?" (offset)":"");}}
  if(m.ZUp)foreach(var b in beams){/* Z up: the plan axes are X and Y, the height Z */var s=b.Start;b.Start=new[]{s[0],s[2],s[1]};var t=b.End;b.End=new[]{t[0],t[2],t[1]};}}
 /* STAAD input: members with the same START / END offsets share one line */
 internal static string Staad(List<OffsetBeam> beams){return Staad(beams,null);}
 /* the STAAD length unit of the model's JOINT COORDINATES (ReadModel keeps it as metres per unit) */
 internal static string UnitName(double toMetre){if(Math.Abs(toMetre-1)<1e-9)return "METER";if(Math.Abs(toMetre-0.001)<1e-12)return "MMS";if(Math.Abs(toMetre-0.01)<1e-12)return "CM";if(Math.Abs(toMetre-0.3048)<1e-9)return "FEET";if(Math.Abs(toMetre-0.0254)<1e-9)return "INCHES";return null;}
 /* the offsets are in the coordinate unit of the model: the block states that length unit itself (a length alone - STAAD keeps the force unit;
    a UNIT line after the coordinates may differ, the MEMBER PROPERTY block is often in MMS) and ends with a real UNIT line back to the length
    unit in effect at the end of MEMBER PROPERTY (text: the model input; without it, the coordinate unit). A model with no UNIT line before its
    coordinates: they were taken as metres (STAAD's default units are not metres), said so in a comment. */
 internal static string Staad(List<OffsetBeam> beams,StaadModel m){return Staad(beams,m,null);}
 internal static string Staad(List<OffsetBeam> beams,StaadModel m,string text){string unit=m==null?null:UnitName(m.ToMetre);StaadUnits units=text==null?null:Units(text);
  bool none=units!=null&&!units.BeforeCoordinates;
  var b=new StringBuilder("* beam offsets (global, model units) - top of beam at the floor level, rigid ends at the column faces, eccentric beams\n");
  if(none){b.Append("* the model has no UNIT line before JOINT COORDINATES: the coordinates were taken as metres (STAAD's default units are not\n* metres) - check the model's units\n");unit="METER";}
  if(unit!=null)b.Append("UNIT ").Append(unit).Append('\n');else b.Append("* offsets in the JOINT COORDINATES unit: add its UNIT line first\n");
  b.Append("MEMBER OFFSET\n");
  Func<double[],string> key=v=>F(v[0])+" "+F(v[1])+" "+F(v[2]);
  foreach(var end in new[]{"START","END"})foreach(var g in beams.Where(x=>(end=="START"?x.Start:x.End).Any(v=>Math.Abs(v)>5e-7)).GroupBy(x=>key(end=="START"?x.Start:x.End))){var nos=g.Select(x=>x.No).OrderBy(x=>x).ToList();
   foreach(var chunk in Ranges(nos))b.Append(chunk).Append(' ').Append(end).Append(' ').Append(g.Key).Append('\n');}
  if(unit!=null){string back=units!=null&&units.AfterProperties!=null?units.AfterProperties:none?null:unit;
   if(back!=null)b.Append("* back to the length unit in effect at the end of MEMBER PROPERTY\nUNIT ").Append(back).Append('\n');
   else b.Append("* no model UNIT line to restore: UNIT METER stays in effect after this block\n");}
  return StaadLines.Wrap(b.ToString().TrimEnd('\n'));}
 /* "1 TO 5 7 9 TO 12", kept short enough for one STAAD line */
 static IEnumerable<string> Ranges(List<int> nos){var parts=new List<string>();for(int i=0;i<nos.Count;){int j=i;while(j+1<nos.Count&&nos[j+1]==nos[j]+1)j++;parts.Add(j>i+1?nos[i]+" TO "+nos[j]:j==i+1?nos[i]+" "+nos[j]:nos[i].ToString());i=j+1;}
  var line=new StringBuilder();foreach(var p in parts){if(line.Length+p.Length>40){yield return line.ToString().Trim();line.Clear();}line.Append(p).Append(' ');}if(line.Length>0)yield return line.ToString().Trim();}
}
}
