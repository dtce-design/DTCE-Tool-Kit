using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Reliability / redundancy factor rho, NSCP 2015 Eq. 208-20, computed from the STAAD model (owner, 25 November 2026: "How do you compute
   redundancy or reliability factor"; "Yes with automatic staad computation"):
     rho = 2 - 6.1 / (r_max sqrt(A_B)),  A_B = ground floor area (m2), r_max = the largest element-story shear ratio r_i of the stories at or
     below two-thirds of the height;
     moment frames: r_i = largest sum of the shears in two adjacent columns of a bay / story shear (a column common to two bays with moment
       connections on opposite sides counts 70 % of its shear);
     braced frames: r_i = horizontal component of the most heavily loaded brace / story shear;
     dual systems: 80 % of the above;
     shear walls: r_i = Vwall x 3.05 / lw / story shear (typed, walls are plates in STAAD);
     limits: rho >= 1.0, need not exceed 1.5; special moment-resisting frames (not dual) rho <= 1.25 (add bays otherwise); rho = 1.0 for
     drift and in Seismic Zone 2.
   The model comes from the STAAD input (.std: UNIT, SET Z UP, JOINT COORDINATES, MEMBER INCIDENCES, simple generation), the forces from
   the member end forces (STAAD table copy "Beam L/C Node Fx Fy Fz Mx My Mz" or the .ANL MEMBER END FORCES block). Column shear is the
   shear along the loading direction (local shears turned by BETA; the resultant where the axes are not known); the story shear is the
   algebraic sum along the loading direction of the columns, braces and walls of the story (absolute sum where a sign is not known). */
sealed class StaadJoint {public int No;public double X,Y,Z;}
sealed class StaadMember {public int No,A,B;}
sealed class StaadModel {public Dictionary<int,StaadJoint> Joints=new Dictionary<int,StaadJoint>();public Dictionary<int,StaadMember> Members=new Dictionary<int,StaadMember>();public double ToMetre=1;public bool ZUp;/* CONSTANTS BETA per member (degrees) and the pinned member ends (MEMBER RELEASE MZ / MP >= 0.99, TRUSS / CABLE: bit 1 start, 2 end) - rho counts only moment-frame bays and the shear along the loading direction */public Dictionary<int,double> Beta=new Dictionary<int,double>();public Dictionary<int,int> Pins=new Dictionary<int,int>();/* the input has plate / shell elements (walls carry storey shear the member forces do not show) */public bool Plates;/* the plate elements read: corner joints; walls (vertical) and slab plates counted apart */public List<int[]> PlateJoints=new List<int[]>();public List<int> PlateNos=new List<int>();public int WallPlates,SlabPlates;/* FLOOR DIAPHRAGM heights and BASE in metres (owner: "may defined diaphragm naman ako") */public List<double> Diaphragms=new List<double>();public double DiaphragmBase=double.NaN;public List<string> Notes=new List<string>();/* roof / floor openings (owner, 28 November 2026: "pano if may opening pa ako?"): members of a STAAD member group whose name has OPEN
    (START GROUP DEFINITION / MEMBER / _OPENING 101 TO 104) frame an opening; points {level, x, z} in metres mark the panel under them as one */public HashSet<int> OpeningMembers=new HashSet<int>();public List<double[]> OpeningPoints=new List<double[]>();
 /* plan coordinates and the height, whatever axis is up */
 public double H(StaadJoint j){return ZUp?j.Z:j.Y;}public double P1(StaadJoint j){return j.X;}public double P2(StaadJoint j){return ZUp?j.Y:j.Z;}}
sealed class RhoStory {public double Bottom,Top,Shear,Element,Ratio;/* the story shear is the algebraic sum along the loading direction (Signed) or the sum of the absolute values (AbsShear) */public bool Signed;public double AbsShear;/* columns + braces (the frames), without the walls */public double FrameShear;public string Element0="";public bool Counted;}
sealed class RhoResult {public string Case,Axis;public List<RhoStory> Stories=new List<RhoStory>();public double RMax,Rho;public string Governing="";}
static class RedundancyFactor {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static double N(string s){return double.Parse(s,NumberStyles.Float,Ci);}
 static bool IsNum(string s){double v;return double.TryParse(s,NumberStyles.Float,Ci,out v);}
 /* the STAAD input: units, joints and members (with the simple generation forms) */
 /* the model from the STAAD Nodes table (Node, X, Y, Z) and Beams table (Beam, Node A, Node B) as copied from STAAD; coordinates in metres
    (a unit in the column headers is read) (owner, 26 November 2026: "2 inputs na lang joint from table and beams from table. or staad command
    file or .std") */
 internal static StaadModel ReadTables(string nodes,string beams){var data=new BeamDeflectionData();try{StaadDisplacements.Coordinates(data,nodes,"m");}catch(Exception){}try{StaadDisplacements.Members(data,beams);}catch(Exception){}
  var m=new StaadModel{ToMetre=1};foreach(var n in data.Nodes.Values)m.Joints[n.Id]=new StaadJoint{No=n.Id,X=n.X,Y=n.Y,Z=n.Z};foreach(var b in data.Members.Values)m.Members[b.Id]=new StaadMember{No=b.Id,A=b.A,B=b.B};
  /* STAAD copies its tables without the header row (owner, 27 November 2026: "hindi naisasama yung header ng table"): node, X, Y, Z (m, the
     input unit) and beam, node A, node B, then property / material / beta / length, which are not needed */
  if(m.Joints.Count==0)foreach(var row in Rows(nodes)){int id;double x,y,z;if(row.Length>=4&&int.TryParse(row[0],out id)&&D(row[1],out x)&&D(row[2],out y)&&D(row[3],out z))m.Joints[id]=new StaadJoint{No=id,X=x,Y=y,Z=z};}
  if(m.Members.Count==0)foreach(var row in Rows(beams)){int id,a,b;if(row.Length>=3&&int.TryParse(row[0],out id)&&int.TryParse(row[1],out a)&&int.TryParse(row[2],out b))m.Members[id]=new StaadMember{No=id,A=a,B=b};}
  if(m.Joints.Count==0||m.Members.Count==0)throw new Exception("Paste the STAAD Nodes table (Node, X, Y, Z) and the Beams table (Beam, Node A, Node B).");return m;}
 static IEnumerable<string[]> Rows(string text){foreach(var line in (text??"").Split('\n'))yield return line.Trim().Split(new[]{' ','\t',';',','},StringSplitOptions.RemoveEmptyEntries);}
 static bool D(string s,out double v){return double.TryParse(s,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v);}
 /* a STAAD list: 1 2 5 TO 9 12 TO 20 BY 2 (continuation "-") */
 internal static List<int> MemberList(string text){var list=new List<int>();var t=(text??"").Replace("-"," ").Split(new[]{' ','\t',','},StringSplitOptions.RemoveEmptyEntries);
  for(int i=0;i<t.Length;i++){int a;if(!int.TryParse(t[i],out a))continue;int b,by=1;if(i+2<t.Length&&t[i+1].ToUpperInvariant()=="TO"&&int.TryParse(t[i+2],out b)){i+=2;if(i+2<t.Length&&t[i+1].ToUpperInvariant()=="BY"&&int.TryParse(t[i+2],out by))i+=2;for(int k=a;k<=b;k+=Math.Max(1,by))list.Add(k);}else list.Add(a);}return list;}
 internal static StaadModel ReadModel(string text){var m=new StaadModel();string block="";string grp="";bool openGroup=false;double unit=1;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){/* the .ANL echoes the input with line numbers ("  12. JOINT COORDINATES") */string line=Regex.Replace(raw.Trim(),@"^\d+\.\s+","");if(line==""||line.StartsWith("*"))continue;string u=line.ToUpperInvariant();
   if(u.StartsWith("UNIT")){if(Regex.IsMatch(u,@"\bMMS?\b"))unit=0.001;else if(Regex.IsMatch(u,@"\bCMS?\b"))unit=0.01;else if(Regex.IsMatch(u,@"\b(METER|METRES?|METERS?|M)\b"))unit=1;else if(Regex.IsMatch(u,@"\b(FEET|FT)\b"))unit=0.3048;else if(Regex.IsMatch(u,@"\b(INCH|INCHES|IN)\b"))unit=0.0254;continue;}
   if(u.StartsWith("SET Z UP")){m.ZUp=true;continue;}
   if(u.StartsWith("START GROUP")){block="G";grp="";continue;}if(u.StartsWith("END GROUP")){block="";continue;}
   if(block=="G"){if(Regex.IsMatch(u,@"^[A-Z]")){grp=u.StartsWith("MEMBER")?"M":"";openGroup=false;continue;}
    if(grp=="M"){var gm=Regex.Match(u,@"^(_\S+)\s*(.*)$");string list=u;if(gm.Success){openGroup=gm.Groups[1].Value.Contains("OPEN");list=gm.Groups[2].Value;}if(openGroup)foreach(var no in MemberList(list))m.OpeningMembers.Add(no);if(!u.TrimEnd().EndsWith("-"))openGroup=false;}continue;}
   if(u.StartsWith("JOINT COORD")){block="J";m.ToMetre=unit;line=Regex.Replace(line,@"^JOINT\s+COORD\w*(\s+CYL\w*)?","",RegexOptions.IgnoreCase).Trim();if(line=="")continue;}
   /* plate elements: walls only when they stand vertical (owner's rho, 30 November 2026: slab plates made the system "dual - shear walls") */
   else if(u.StartsWith("ELEMENT INCI")){block="E";line=Regex.Replace(line,@"^ELEMENT\s+INCI\w*(\s+SHELL)?","",RegexOptions.IgnoreCase).Trim();if(line=="")continue;}
   else if(u.StartsWith("FLOOR DIAPH")){block="D";continue;}
   else if(block=="D"&&Regex.IsMatch(u,@"^DIA\s")){var hm=Regex.Match(u,@"\bHEI\w*\s+(-?[\d.]+)");double hv;if(hm.Success&&double.TryParse(hm.Groups[1].Value,NumberStyles.Float,Ci,out hv))m.Diaphragms.Add(hv*unit);continue;}
   else if(block=="D"&&Regex.IsMatch(u,@"^BASE\s")){double bv;if(double.TryParse(u.Substring(4).Trim().Split(' ')[0],NumberStyles.Float,Ci,out bv))m.DiaphragmBase=bv*unit;continue;}
   else if(u.StartsWith("MEMBER INCI")){block="M";line=Regex.Replace(line,@"^MEMBER\s+INCI\w*","",RegexOptions.IgnoreCase).Trim();if(line=="")continue;}
   else if(Regex.IsMatch(u,@"^[A-Z]")){if(u.StartsWith("REPEAT"))m.Notes.Add("REPEAT / REPEAT ALL generation in the joint or member list is not read: list the joints and members explicitly.");block="";continue;}
   if(block=="")continue;
   foreach(var part in line.TrimEnd('-').Split(';')){var t=part.Trim().Split(new[]{' ','\t',','},StringSplitOptions.RemoveEmptyEntries);if(t.Length==0||!t.All(IsNum))continue;var v=t.Select(N).ToArray();
    if(block=="E"){if(v.Length>=4){m.PlateNos.Add((int)v[0]);m.PlateJoints.Add(v.Skip(1).Take(4).Select(x=>(int)x).ToArray());}continue;}
    if(block=="J"){if(v.Length==4)m.Joints[(int)v[0]]=new StaadJoint{No=(int)v[0],X=v[1],Y=v[2],Z=v[3]};
     else if(v.Length>=8){int a=(int)v[0],b=(int)v[4],inc=v.Length>=9?(int)v[8]:1;int steps=Math.Max(1,(b-a)/Math.Max(1,inc));for(int k=0;k<=steps;k++){double f=(double)k/steps;int no=a+k*inc;m.Joints[no]=new StaadJoint{No=no,X=v[1]+(v[5]-v[1])*f,Y=v[2]+(v[6]-v[2])*f,Z=v[3]+(v[7]-v[3])*f};}}}
    else{if(v.Length==3)m.Members[(int)v[0]]=new StaadMember{No=(int)v[0],A=(int)v[1],B=(int)v[2]};
     else if(v.Length>=4){int m1=(int)v[0],n1=(int)v[1],n2=(int)v[2],m2=(int)v[3],minc=v.Length>=5?(int)v[4]:1,ninc=v.Length>=6?(int)v[5]:1;for(int k=0;m1+k*minc<=m2;k++)m.Members[m1+k*minc]=new StaadMember{No=m1+k*minc,A=n1+k*ninc,B=n2+k*ninc};}}}}
  if(m.Joints.Count==0||m.Members.Count==0)throw new Exception("Paste the STAAD input (.std): the JOINT COORDINATES and MEMBER INCIDENCES were not found.");
  /* walls = plates whose corners are at different heights; slab plates (all corners at one level) are floors, not walls */
  foreach(var pj in m.PlateJoints){var hs=pj.Where(m.Joints.ContainsKey).Select(j=>m.H(m.Joints[j])*m.ToMetre).ToList();if(hs.Count<3)continue;if(hs.Max()-hs.Min()>0.05)m.WallPlates++;else m.SlabPlates++;}
  m.Plates=m.WallPlates>0;
  /* BETA angles (CONSTANTS: BETA 90 MEMB 1 TO 12 / BETA 90 ALL) and the member releases */
  foreach(var raw in BeamOffsets.Joined(text??"")){string u=raw.Trim().ToUpperInvariant();var bm=Regex.Match(u,@"^BETA\s+(-?[\d.]+)\s+(.*)$");double bv;
   /* BETA ANGLE / BETA RANGLE: STAAD sets the angle itself (principal axes) - the local axes are unknown here, so the member is taken as not
      along X / Z (NaN: resultant of both local shears) */
   if(!bm.Success){bm=Regex.Match(u,@"^BETA\s+R?ANGLE\s+(.*)$");if(bm.Success){var la=Regex.IsMatch(bm.Groups[1].Value,@"\bALL\b")?m.Members.Keys.ToList():MemberList(Regex.Replace(bm.Groups[1].Value,@"\b(MEMBER|MEMB)\b",""));foreach(var no in la)m.Beta[no]=double.NaN;}continue;}
   if(!double.TryParse(bm.Groups[1].Value,NumberStyles.Float,Ci,out bv))continue;
   var list=Regex.IsMatch(bm.Groups[2].Value,@"\bALL\b")?m.Members.Keys.ToList():MemberList(Regex.Replace(bm.Groups[2].Value,@"\b(MEMBER|MEMB)\b",""));foreach(var no in list)m.Beta[no]=bv;}
  try{m.Pins=OrthogonalEffects.PinnedEnds(text,m);}catch(Exception){}
  return m;}
 /* the pasted text holds a STAAD model (.std or the .ANL echo) */
 internal static bool HasModel(string text){return Regex.IsMatch(text??"",@"JOINT\s+COORD",RegexOptions.IgnoreCase)&&Regex.IsMatch(text??"",@"MEMBER\s+INCI",RegexOptions.IgnoreCase);}
 /* the seismic load cases of the STAAD input: LOAD n LOADTYPE SEISMIC... TITLE ...; the direction from the title (EQ+X), else from the load
    data (UBC / IBC / 1893 LOAD X, JOINT LOAD FX / FZ, member loads GX / GZ) */
 internal static List<StaadPrimary> SeismicCases(string text){var list=new List<StaadPrimary>();StaadPrimary cur=null;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=Regex.Replace(raw.Trim(),@"^\d+\.\s+","");string u=line.ToUpperInvariant();
   if(Regex.IsMatch(u,@"^LOAD\s+\d+")&&!Regex.IsMatch(u,@"\bCOMB")){var p=StaadCombinations.Parse(line).FirstOrDefault();cur=p!=null&&p.Kind=="E"?p:null;if(cur!=null)list.Add(cur);continue;}
   if(Regex.IsMatch(u,@"^(LOAD\s+COMB|PERFORM|FINISH|PRINT|PARAMETER|DEFINE)"))cur=null;
   if(cur!=null&&cur.Axis==""){var a=Regex.Match(u,@"\bLOAD\s+([XZ])\b|\b([FG])([XZ])\b");if(a.Success){cur.Axis=a.Groups[1].Success&&a.Groups[1].Value!=""?a.Groups[1].Value:a.Groups[3].Value;}}}
  return list;}
 /* load case titles of the STAAD table copy (L/C column "5 EQ+X") */
 internal static List<StaadPrimary> TableCases(string text){var lines=new List<string>();
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){var c=raw.Split('\t');if(c.Length>=2){var m=Regex.Match(c[1].Trim(),@"^(\d+)\s*[:.]?\s+(\S.*)$");if(m.Success)lines.Add(m.Groups[1].Value+" "+m.Groups[2].Value);}}
  return StaadCombinations.Parse(string.Join("\n",lines.Distinct())).Where(p=>p.Kind=="E").ToList();}
 /* the model has inclined members (braces) */
 /* braces: straight chains of inclined members from floor to floor (X-braces split at the crossing, multi-storey braces) or from a floor to a
    column mid-height (K-braces) - StructuralIrregularity.Braces; stair flights and rafters are not */
 internal static bool HasBraces(StaadModel m){return StructuralIrregularity.Braces(m,StructuralIrregularity.StoreyLevels(m),0.05/(m.ToMetre>0?m.ToMetre:1)).Count>0;}
 /* member end forces: member, load case, joint -> Fx, Fy, Fz (local); from the STAAD table copy or the .ANL block */
 internal static Dictionary<string,double[]> ReadForces(string text){return ReadForces(text,null);}
 /* the .ANL prints LOAD and JT in narrow columns: with 6-digit joint numbers they run together ("1200001" = load 1, joint 200001; owner,
    30 November 2026: "nacompute na ba ito?"). With the model, such a number is split at the member's own end joint. */
 static bool SplitLoadJoint(StaadModel m,int member,string tok,out int load,out int joint){load=0;joint=0;StaadMember mb;if(m==null||!m.Members.TryGetValue(member,out mb))return false;
  foreach(int j in new[]{mb.A,mb.B}){string s=j.ToString(Ci);if(tok.Length>s.Length&&tok.EndsWith(s,StringComparison.Ordinal)&&int.TryParse(tok.Substring(0,tok.Length-s.Length),NumberStyles.None,Ci,out load)&&load>0){joint=j;return true;}}return false;}
 static bool EndJoint(StaadModel m,int member,string tok){StaadMember mb;int j;return m!=null&&m.Members.TryGetValue(member,out mb)&&int.TryParse(tok,NumberStyles.None,Ci,out j)&&(j==mb.A||j==mb.B);}
 /* each entry holds FX FY FZ MX MY MZ (local, as printed); the rho and torsion checks use the first three, the beam deflection check FY and MZ */
 internal static Dictionary<string,double[]> ReadForces(string text,StaadModel model){var f=new Dictionary<string,double[]>();int member=0,load=0;
  /* in an .ANL only the MEMBER END FORCES blocks count (joint displacement / reaction rows look alike) */bool header=Regex.IsMatch(text??"",@"MEMBER\s+END\s+FORCES",RegexOptions.IgnoreCase),inBlock=false;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=raw.Trim();if(line=="")continue;
   if(Regex.IsMatch(line,@"MEMBER\s+END\s+FORCES",RegexOptions.IgnoreCase)){inBlock=true;continue;}
   if(Regex.IsMatch(line,@"JOINT\s+DISPLACEMENT|SUPPORT\s+REACTION",RegexOptions.IgnoreCase)){inBlock=false;continue;}
   if(header&&!inBlock&&!raw.Contains("\t"))continue;
   if(raw.Contains("\t")){var c=raw.Split('\t').Select(x=>x.Trim()).ToArray();if(c.Length>=9){int mm,ll,jj;var lc=Regex.Match(c[1],@"^\d+");
     if(c[0]!=""&&int.TryParse(c[0],out mm))member=mm;if(lc.Success)load=int.Parse(lc.Value,Ci);if(int.TryParse(c[2],out jj)&&IsNum(c[3])&&IsNum(c[4])&&IsNum(c[5])&&member>0&&load>0)f[member+"|"+load+"|"+jj]=c.Skip(3).Take(6).Select(x=>IsNum(x)?N(x):0).ToArray();}continue;}
   var t=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);if(!t.All(IsNum))continue;var v=t.Select(N).ToArray();
   if(model!=null){int ld,jt,mm;
    /* member, load+joint run together, 6 forces */
    if(v.Length==8&&int.TryParse(t[0],NumberStyles.None,Ci,out mm)&&model.Members.ContainsKey(mm)&&!EndJoint(model,mm,t[1])&&SplitLoadJoint(model,mm,t[1],out ld,out jt)){member=mm;load=ld;f[member+"|"+load+"|"+jt]=v.Skip(2).Take(6).ToArray();continue;}
    /* load+joint run together, 6 forces (next load case of the member) */
    if(v.Length==7&&member>0&&!EndJoint(model,member,t[0])&&SplitLoadJoint(model,member,t[0],out ld,out jt)){load=ld;f[member+"|"+load+"|"+jt]=v.Skip(1).Take(6).ToArray();continue;}}
   if(v.Length==9){member=(int)v[0];load=(int)v[1];f[member+"|"+load+"|"+(int)v[2]]=v.Skip(3).Take(6).ToArray();}
   else if(v.Length==8&&member>0){load=(int)v[0];f[member+"|"+load+"|"+(int)v[1]]=v.Skip(2).Take(6).ToArray();}
   else if(v.Length==7&&member>0&&load>0)f[member+"|"+load+"|"+(int)v[0]]=v.Skip(1).Take(6).ToArray();}
  if(f.Count==0)throw new Exception("Paste the member end forces of the EQ load cases (STAAD table Beam / L/C / Node / Fx ... or the .ANL MEMBER END FORCES).");
  return f;}
 /* PRINT ELEMENT FORCE of the .ANL: the global forces at the corner joints of each plate (owner, 30 November 2026: walls in rho - chose "Mula sa
    STAAD plate forces"); key "element|load|joint" -> {FX, FY, FZ}. Rows "element load joint FX FY FZ MX MY MZ" (continued without element / load),
    or a heading naming the element and load case followed by rows "joint FX FY FZ MX MY MZ" */
 internal static Dictionary<string,double[]> ReadElementForces(string text){var f=new Dictionary<string,double[]>();int el=0,load=0;
  foreach(var raw in (text??"").Replace("\r","").Split('\n')){string line=raw.Trim();if(line=="")continue;
   var h=Regex.Match(line,@"ELE\w*\.?\s*(?:NO\.?)?\s*(\d+)\D+?LOAD\s*(?:CASE)?\s*(\d+)",RegexOptions.IgnoreCase);if(h.Success){el=int.Parse(h.Groups[1].Value,Ci);load=int.Parse(h.Groups[2].Value,Ci);continue;}
   var t=line.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);if(!t.All(IsNum))continue;var v=t.Select(N).ToArray();
   if(v.Length==9){el=(int)v[0];load=(int)v[1];f[el+"|"+load+"|"+(int)v[2]]=new[]{v[3],v[4],v[5]};}
   else if(v.Length==8&&el>0){load=(int)v[0];f[el+"|"+load+"|"+(int)v[1]]=new[]{v[2],v[3],v[4]};}
   else if(v.Length==7&&el>0&&load>0)f[el+"|"+load+"|"+(int)v[0]]=new[]{v[1],v[2],v[3]};}
  return f;}
 /* the walls of the model: vertical plates joined along an edge in one plane; lw = the plan length of the wall in metres; Dx / Dz = the unit
    direction of the wall on plan (P1, P2), for its piers */
 internal sealed class Wall {public List<int> Plates=new List<int>();public double Lw;public string Name;public double Dx,Dz;}
 internal static List<Wall> Walls(StaadModel m){var walls=new List<Wall>();int n=m.PlateJoints.Count;Func<int,double[]> P=j=>{var q=m.Joints[j];return new[]{m.P1(q),m.H(q),m.P2(q)};};
  var normal=new double[n][];for(int i=0;i<n;i++){var js=m.PlateJoints[i].Where(m.Joints.ContainsKey).ToList();if(js.Count<3)continue;var hs=js.Select(j=>m.H(m.Joints[j])).ToList();if(hs.Max()-hs.Min()<=0.05/m.ToMetre)continue;
   var a=P(js[0]);var b=P(js[1]);var c=P(js[js.Count-1]);double[] u={b[0]-a[0],b[1]-a[1],b[2]-a[2]},w={c[0]-a[0],c[1]-a[1],c[2]-a[2]};double[] nn={u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0]};double l=Math.Sqrt(nn.Sum(x=>x*x));if(l<1e-12)continue;normal[i]=nn.Select(x=>x/l).ToArray();}
  var seen=new bool[n];for(int i=0;i<n;i++){if(normal[i]==null||seen[i])continue;var wall=new Wall();var q=new Queue<int>();q.Enqueue(i);seen[i]=true;
   while(q.Count>0){int c=q.Dequeue();wall.Plates.Add(c);var cj=new HashSet<int>(m.PlateJoints[c]);for(int k=0;k<n;k++){if(seen[k]||normal[k]==null)continue;if(Math.Abs(normal[k].Zip(normal[c],(x,y)=>x*y).Sum())<0.99)continue;if(m.PlateJoints[k].Count(cj.Contains)<2)continue;seen[k]=true;q.Enqueue(k);}}
   /* the horizontal direction in the wall plane: normal x up */var nv=normal[i];double dx=-nv[2],dz=nv[0];double dl=Math.Sqrt(dx*dx+dz*dz);if(dl<1e-9)continue;dx/=dl;dz/=dl;wall.Dx=dx;wall.Dz=dz;
   var proj=wall.Plates.SelectMany(pi=>m.PlateJoints[pi]).Where(m.Joints.ContainsKey).Select(j=>m.P1(m.Joints[j])*dx+m.P2(m.Joints[j])*dz).ToList();wall.Lw=(proj.Max()-proj.Min())*m.ToMetre;
   var nos=wall.Plates.Select(pi=>m.PlateNos.Count>pi?m.PlateNos[pi]:0).OrderBy(x=>x).ToList();wall.Name="wall (plates "+nos.First()+" to "+nos.Last()+", lw = "+wall.Lw.ToString("0.##",Ci)+" m)";if(wall.Lw>0.05)walls.Add(wall);}
  return walls;}
 /* a wall pier of one story: the plates of the wall in the story between openings, its plan length and the shear through it */
 internal sealed class WallPier {public Wall Wall;public List<int> Plates=new List<int>();public double Lw,Shear;public string Name;public bool Read;}
 /* the piers of a wall in the story b0..b1 (NSCP 2015 208.5.1.1 [UBC 1630.1.1]: r_i of a shear wall is per wall pier - a door or window splits the
    wall into piers, each with its own l_w): the plates of the wall in the story give, at each plate row, the parts of the wall that are there; a
    pier is a stretch of the wall that is there at every row of the story (a gap in any row - an opening - separates piers). Its shear is the
    largest, over the rows of the story, of the corner forces of its own plates at the joints of the row bottom along the loading direction (ci:
    0 = X, 1 / 2 = the other plan axis); its l_w the pier's own plan extent. */
 internal static List<WallPier> Piers(StaadModel m,Wall w,double b0,double b1,Dictionary<string,double[]> plateForces,int load,int ci){var res=new List<WallPier>();double tol=0.02/m.ToMetre;
  var ps=new List<int>();var s0=new Dictionary<int,double>();var s1=new Dictionary<int,double>();var h0=new Dictionary<int,double>();var h1=new Dictionary<int,double>();
  foreach(var pi in w.Plates){var js=m.PlateJoints[pi].Where(m.Joints.ContainsKey).ToList();if(js.Count<3)continue;var hs=js.Select(j=>m.H(m.Joints[j])).ToList();if(hs.Min()<b0-tol||hs.Max()>b1+tol)continue;
   var ss=js.Select(j=>m.P1(m.Joints[j])*w.Dx+m.P2(m.Joints[j])*w.Dz).ToList();ps.Add(pi);s0[pi]=ss.Min();s1[pi]=ss.Max();h0[pi]=hs.Min();h1[pi]=hs.Max();}
  if(ps.Count==0)return res;
  var rows=new List<double>();foreach(var h in ps.Select(p=>h0[p]).OrderBy(x=>x))if(rows.Count==0||h-rows[rows.Count-1]>tol)rows.Add(h);
  Func<List<double[]>,List<double[]>> merge=iv=>{var o=new List<double[]>();foreach(var x in iv.OrderBy(v=>v[0])){if(o.Count>0&&x[0]<=o[o.Count-1][1]+tol)o[o.Count-1][1]=Math.Max(o[o.Count-1][1],x[1]);else o.Add(new[]{x[0],x[1]});}return o;};
  List<double[]> cover=null;
  foreach(var h in rows){var row=merge(ps.Where(p=>h0[p]<=h+tol&&h1[p]>h+tol).Select(p=>new[]{s0[p],s1[p]}).ToList());
   if(cover==null){cover=row;continue;}var cut=new List<double[]>();foreach(var a in cover)foreach(var b in row){double lo=Math.Max(a[0],b[0]),hi=Math.Min(a[1],b[1]);if(hi-lo>tol)cut.Add(new[]{lo,hi});}cover=cut;}
  foreach(var iv in cover??new List<double[]>()){var pier=new WallPier{Wall=w,Lw=(iv[1]-iv[0])*m.ToMetre};pier.Plates=ps.Where(p=>s0[p]>=iv[0]-tol&&s1[p]<=iv[1]+tol).ToList();if(pier.Plates.Count==0||pier.Lw<=0.05)continue;
   double best=0;foreach(var h in rows){double sum=0;bool any=false;foreach(var pi in pier.Plates){if(Math.Abs(h0[pi]-h)>tol)continue;int pno=m.PlateNos.Count>pi?m.PlateNos[pi]:0;
     foreach(var j in m.PlateJoints[pi]){StaadJoint jj;if(!m.Joints.TryGetValue(j,out jj)||Math.Abs(m.H(jj)-h)>tol)continue;double[] fv;if(plateForces!=null&&plateForces.TryGetValue(pno+"|"+load+"|"+j,out fv)){sum+=fv[ci];any=true;}}}
    if(any){pier.Read=true;if(Math.Abs(sum)>best)best=Math.Abs(sum);}}
   pier.Shear=best;var nos=pier.Plates.Select(pi=>m.PlateNos.Count>pi?m.PlateNos[pi]:0).OrderBy(x=>x).ToList();pier.Name="plates "+nos.First()+" to "+nos.Last()+", lw = "+pier.Lw.ToString("0.##",Ci)+" m";res.Add(pier);}
  bool split=res.Count>1||res.Count==1&&Math.Abs(res[0].Lw-w.Lw)>0.01;foreach(var p in res)p.Name=(split?"wall pier (":"wall (")+p.Name+")";return res;}
 /* the ground floor area: the convex hull, on plan, of the joints at the base level */
 /* A_B: the ground floor area - the floor plan at the base level when the beams give one, else the convex hull of the base joints */
 internal static double BaseArea(StaadModel m){var levels=StructuralIrregularity.StoreyLevels(m);var plans=WindEdgeLoads.FloorPlans(m);if(plans.Count>0){var pl=plans.Where(p=>p.Level>=levels[0]*m.ToMetre-1e-3).OrderBy(p=>p.Level).FirstOrDefault();if(pl!=null&&pl.Area>0)return pl.Area;}
  return BaseHullArea(m);}
 internal static double BaseHullArea(StaadModel m){double baseH=m.Joints.Values.Min(j=>m.H(j));var pts=m.Joints.Values.Where(j=>Math.Abs(m.H(j)-baseH)<1e-6).Select(j=>new[]{m.P1(j)*m.ToMetre,m.P2(j)*m.ToMetre}).Distinct(new PtEq()).OrderBy(p=>p[0]).ThenBy(p=>p[1]).ToList();
  if(pts.Count<3)return 0;Func<double[],double[],double[],double> cross=(o,a,b)=>(a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0]);var hull=new List<double[]>();
  foreach(var p in pts){while(hull.Count>=2&&cross(hull[hull.Count-2],hull[hull.Count-1],p)<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}int lower=hull.Count+1;
  for(int i=pts.Count-2;i>=0;i--){var p=pts[i];while(hull.Count>=lower&&cross(hull[hull.Count-2],hull[hull.Count-1],p)<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}hull.RemoveAt(hull.Count-1);
  double a2=0;for(int i=0;i<hull.Count;i++){var p=hull[i];var q=hull[(i+1)%hull.Count];a2+=p[0]*q[1]-q[0]*p[1];}return Math.Abs(a2)/2;}
 sealed class PtEq:IEqualityComparer<double[]>{public bool Equals(double[] a,double[] b){return Math.Abs(a[0]-b[0])<1e-6&&Math.Abs(a[1]-b[1])<1e-6;}public int GetHashCode(double[] a){return Math.Round(a[0],4).GetHashCode()^Math.Round(a[1],4).GetHashCode();}}
 /* the global force along the loading direction (X: 0, Z: 2) of a vertical member (Y up) at its BOTTOM end, from the local end forces v
    (Fx, Fy, Fz) read at joint end; NaN when the sign cannot be known (Z up, leaning, BETA ANGLE / not a multiple of 90).
    STAAD local axes of a vertical member, BETA 0: local x from A to B (+Y bottom to top, -Y top to bottom), local z = +Z, local y = z x x
    (-X bottom to top, +X top to bottom); BETA turns y and z about x by the right-hand rule: y' = y cos b + z sin b, z' = -y sin b + z cos b.
    The end forces act on the member; at the top end the force of the same shear is the opposite one, so a top-end force is reversed. */
 internal static double ColumnAlong(StaadModel m,StaadMember mm,int end,double[] v,bool alongX){if(m.ZUp)return double.NaN;StaadJoint a,b;if(!m.Joints.TryGetValue(mm.A,out a)||!m.Joints.TryGetValue(mm.B,out b))return double.NaN;
  double lean=Math.Sqrt(Math.Pow(m.P1(b)-m.P1(a),2)+Math.Pow(m.P2(b)-m.P2(a),2));if(lean>StructuralIrregularity.LevelTol(m))return double.NaN;double beta;m.Beta.TryGetValue(mm.No,out beta);if(double.IsNaN(beta))return double.NaN;
  double r90=((beta%90)+90)%90;if(Math.Abs(r90)>1e-6&&Math.Abs(r90-90)>1e-6)return double.NaN;bool up=m.H(b)>m.H(a);
  double[] y0=up?new[]{-1.0,0,0}:new[]{1.0,0,0},z0={0,0,1.0};double br=Math.Round(beta/90)*Math.PI/2,c=Math.Round(Math.Cos(br)),s=Math.Round(Math.Sin(br));int k=alongX?0:2;
  double yk=y0[k]*c+z0[k]*s,zk=-y0[k]*s+z0[k]*c;double g=v[1]*yk+v[2]*zk;bool endBottom=end==(up?mm.A:mm.B);return endBottom?g:-g;}
 /* the same for a brace (any axis up): its axial force times its direction cosine along the loading direction, at the bottom end */
 internal static double BraceAlong(StaadModel m,StaadMember mm,int end,double[] v,bool alongX){var a=m.Joints[mm.A];var b=m.Joints[mm.B];double dx=m.P1(b)-m.P1(a),dz=m.P2(b)-m.P2(a),dv=m.H(b)-m.H(a);double L=Math.Sqrt(dx*dx+dz*dz+dv*dv);if(L<1e-12)return 0;
  double g=v[0]*(alongX?dx:dz)/L;bool endBottom=end==(dv>0?mm.A:mm.B);return endBottom?g:-g;}
 /* r_i per story for one load case; system: "Moment", "Braced", "Dual" */
 /* r_i per story for one load case; system: "Moment", "Braced", "Dual" (owner, 28 November 2026: "paki make sure tama yung computation ng
    redundancy factor"). NSCP 2015 208.5.1.1 [UBC 1630.1.1]: stories from the FLOOR DIAPHRAGM / floor levels (StructuralIrregularity.StoreyLevels,
    not every column joint); story shear = the column shears and brace horizontal components cut once in the story; moment frames: the two
    columns of a bay - the column lines joined at the floor above by a beam line along the loading direction (beam segments chained through
    joints without columns) - with 70 % of a column that has bays on both sides; braced: the most loaded brace's horizontal component; dual: 80 %.
    r_max = the largest r_i of the stories in the lower two-thirds of the height above the base.
    Review (2 December 2026): the story shear is the algebraic sum of the element shears along the loading direction (signed, as the story
    shear really is) when every sign is known - columns Y up with BETA 0 / 90 / 180 / 270, braces, walls - else the sum of the absolute values
    (noted); each element's share stays its absolute value. Bays run along the building's major axis nearest the loading direction (rotated
    grids, StructuralIrregularity.NonParallel). Walls give r_i per pier (Piers). A column or brace of a counted story without end forces for
    the case: the case is not computed (an exception naming the members), never a ρ from part of the story. */
 internal static RhoResult Compute(StaadModel m,Dictionary<string,double[]> forces,int load,string caseName,string axis,string system){return Compute(m,forces,load,caseName,axis,system,null);}
 internal static RhoResult Compute(StaadModel m,Dictionary<string,double[]> forces,int load,string caseName,string axis,string system,Dictionary<string,double[]> plateForces){var r=new RhoResult{Case=caseName,Axis=axis};var walls=plateForces!=null&&plateForces.Count>0&&m.Plates?Walls(m):new List<Wall>();bool wallsRead=false;
  Func<int,StaadJoint> J=n=>{StaadJoint j;if(!m.Joints.TryGetValue(n,out j))throw new Exception("Joint "+n+" of a member is not in the joint list.");return j;};
  bool alongX=axis!="Z";var floors=StructuralIrregularity.StoreyLevels(m);double baseL=floors[0],topH=Math.Max(floors.Last(),m.Joints.Values.Max(j=>m.H(j))),limit=baseL+2.0/3*(topH-baseL);
  var ends=m.Members.Values.SelectMany(mm=>new[]{mm.A,mm.B}).Where(no=>m.Joints.ContainsKey(no)).Select(no=>m.H(m.Joints[no])).Distinct().ToList();
  /* column shear along the loading direction from the local shears: a vertical member (Y up) with BETA 0 / 180 has local y along global X and
     local z along global Z, BETA 90 / 270 the other way round; other BETA angles and Z-up models use the resultant (conservative) */
  int resultant=0,betaAngle=0;double leanTol=StructuralIrregularity.LevelTol(m);Func<StaadMember,double[],double> along=(mm,v)=>{var ja=J(mm.A);var jb=J(mm.B);double lean=Math.Sqrt(Math.Pow(m.P1(jb)-m.P1(ja),2)+Math.Pow(m.P2(jb)-m.P2(ja),2));/* STAAD's vertical-member axis rule holds for vertical members only (a leaning column has other local axes); a plan offset within the
     level tolerance (20 mm: coordinate rounding) is vertical */if(lean>leanTol){resultant++;return Math.Sqrt(v[1]*v[1]+v[2]*v[2]);}double b;m.Beta.TryGetValue(mm.No,out b);if(double.IsNaN(b)){betaAngle++;return Math.Sqrt(v[1]*v[1]+v[2]*v[2]);}double r90=((b%180)+180)%180;bool b0=Math.Abs(r90)<1e-6||Math.Abs(r90-180)<1e-6,b90=Math.Abs(r90-90)<1e-6;
   if(m.ZUp||!(b0||b90)){resultant++;return Math.Sqrt(v[1]*v[1]+v[2]*v[2]);}return Math.Abs(alongX!=b90?v[1]:v[2]);};var pinned=new HashSet<int>();int stairs=0;var braces=StructuralIrregularity.Braces(m,floors,0.05/m.ToMetre);
  /* the end forces of a member (end A, else end B) and the joint they were read at */
  Func<StaadMember,Tuple<double[],int>> F=mm=>{double[] v;if(forces.TryGetValue(mm.No+"|"+load+"|"+mm.A,out v))return Tuple.Create(v,mm.A);return forces.TryGetValue(mm.No+"|"+load+"|"+mm.B,out v)?Tuple.Create(v,mm.B):null;};
  Func<double,double,string> key=(x,z)=>Math.Round(x,3).ToString(Ci)+"|"+Math.Round(z,3).ToString(Ci);var missing=new SortedSet<int>();var missingHigh=new SortedSet<int>();int unsigned=0,opposed=0;
  if(!m.Members.Values.Any(mm=>{var a=J(mm.A);var b=J(mm.B);return Math.Abs(m.H(b)-m.H(a))>1e-6;}))throw new Exception("No columns (vertical members) found in the model.");
  /* the bay direction: the building's major axis (length-weighted frame-line directions, mod 90) nearest the loading direction - a rotated or
     skewed grid has its bays along its own axes, not along global X / Z; the column shears stay along the global loading direction */
  double axisDeg=0;try{List<string> offAxes;StructuralIrregularity.NonParallel(m,out offAxes,out axisDeg);}catch(Exception){axisDeg=0;}if(double.IsNaN(axisDeg))axisDeg=0;
  double loadDeg=alongX?0:90;Func<double,double,double> d180=(p,q)=>{double d=Math.Abs(p-q)%180;return Math.Min(d,180-d);};double bayDeg=d180(axisDeg,loadDeg)<=d180(axisDeg+90,loadDeg)?axisDeg:axisDeg+90;bayDeg=((bayDeg%180)+180)%180;if(d180(bayDeg,loadDeg)<0.05)bayDeg=loadDeg;
  double ux=Math.Cos(bayDeg*Math.PI/180),uz=Math.Sin(bayDeg*Math.PI/180);if(bayDeg==0){ux=1;uz=0;}else if(bayDeg==90){ux=0;uz=1;}bool skewed=bayDeg!=loadDeg;
  for(int i=0;i+1<floors.Count;i++){double b0=floors[i],b1=floors[i+1],cut=StructuralIrregularity.CutHeight(ends,b0,b1);bool counted=b0<=limit+1e-6;
   double lvTol=0.05/m.ToMetre;var colShear=new Dictionary<string,double>();var colName=new Dictionary<string,int>();var bh=new Dictionary<int,double>();double signedFrames=0;bool signsKnown=true;var noForce=new List<int>();
   foreach(var mm in m.Members.Values){var a=J(mm.A);var b=J(mm.B);double lo=Math.Min(m.H(a),m.H(b)),hi=Math.Max(m.H(a),m.H(b));if(!(lo<cut-1e-9&&hi>cut+1e-9))continue;
    double dv=hi-lo,dh=Math.Sqrt(Math.Pow(m.P1(b)-m.P1(a),2)+Math.Pow(m.P2(b)-m.P2(a),2));bool col=dh<=0.02*dv;if(!col&&!braces.Contains(mm.No)){stairs++;continue;}
    var fe=F(mm);if(fe==null){noForce.Add(mm.No);continue;}var v=fe.Item1;
    if(col){var t=m.H(a)>m.H(b)?a:b;string kk=key(m.P1(t),m.P2(t));colShear[kk]=(colShear.ContainsKey(kk)?colShear[kk]:0)+along(mm,v);colName[kk]=mm.No;double sg=ColumnAlong(m,mm,fe.Item2,v,alongX);if(double.IsNaN(sg))signsKnown=false;else signedFrames+=sg;}
    /* brace: the horizontal component of its axial force along the loading direction (a brace of the other direction carries none of it) */
    else{double L=Math.Sqrt(dh*dh+dv*dv),da=Math.Abs(alongX?m.P1(b)-m.P1(a):m.P2(b)-m.P2(a));if(da>1e-9)bh[mm.No]=Math.Abs(v[0])*da/L;signedFrames+=BraceAlong(m,mm,fe.Item2,v,alongX);}}
   if(noForce.Count>0){foreach(var no in noForce)(counted?missing:missingHigh).Add(no);}
   /* wall shears from the plate corner forces: the plates of the wall within the story, their forces at the joints of the story bottom, in the
      loading direction (NSCP 2015 208.5.1.1: r_i of a wall = V_wall x 3.05 / lw / story shear) - the wall total for the story shear, the piers
      for r_i */
   var piers=new List<WallPier>();double tol=0.02/m.ToMetre;int ci=alongX?0:(m.ZUp?1:2);double signedWalls=0,absWalls=0;
   foreach(var w in walls){double sum=0;bool any=false;foreach(var pi in w.Plates){var js=m.PlateJoints[pi].Where(m.Joints.ContainsKey).ToList();var hs=js.Select(j=>m.H(m.Joints[j])).ToList();if(hs.Min()<b0-tol||hs.Max()>b1+tol)continue;int pno=m.PlateNos.Count>pi?m.PlateNos[pi]:0;
     foreach(var j in js){if(Math.Abs(m.H(m.Joints[j])-b0)>tol)continue;double[] fv;if(plateForces.TryGetValue(pno+"|"+load+"|"+j,out fv)){sum+=fv[ci];any=true;}}}
    if(!any)continue;signedWalls+=sum;absWalls+=Math.Abs(sum);piers.AddRange(Piers(m,w,b0,b1,plateForces,load,ci).Where(p=>p.Read));}
   if(absWalls>0||piers.Count>0)wallsRead=true;
   double absFrames=colShear.Values.Sum()+bh.Values.Sum(),absSum=absFrames+absWalls,signedSum=signedFrames+signedWalls;
   var st=new RhoStory{Bottom=(b0-baseL)*m.ToMetre,Top=(b1-baseL)*m.ToMetre,AbsShear=absSum};st.Counted=counted;
   /* the story shear: |algebraic sum| along the loading direction when every sign is known, else the sum of the absolute values */
   if(signsKnown&&Math.Abs(signedSum)>1e-9){st.Signed=true;st.Shear=Math.Abs(signedSum);st.FrameShear=Math.Abs(signedFrames);if(Math.Abs(signedSum)<0.5*absSum-1e-9)opposed++;}
   else{st.Signed=false;st.Shear=absSum;st.FrameShear=absFrames;if(absSum>1e-9)unsigned++;}
   if(st.Shear<=1e-9){r.Stories.Add(st);continue;}
   double best=0;string what="";
   if(system!="Braced"){/* beam lines at the floor above along the bay direction, chained through joints that have no column */
    var adj=new Dictionary<string,List<string>>();var pos=new Dictionary<string,double[]>();
    foreach(var bm in m.Members.Values){var a=J(bm.A);var e=J(bm.B);if(Math.Abs(m.H(a)-b1)>lvTol||Math.Abs(m.H(e)-b1)>lvTol)continue;double p1=m.P1(e)-m.P1(a),p2=m.P2(e)-m.P2(a);double dAl=Math.Abs(p1*ux+p2*uz),dPe=Math.Abs(-p1*uz+p2*ux);if(dAl+dPe<1e-9)continue;/* along the bay direction within 1 % (coordinate rounding) */bool al=dPe<=0.01*dAl&&dAl>0;if(!al)continue;
     /* a beam with a pinned end is no moment-frame bay (NSCP 208.5.1.1: two adjacent columns of a moment frame bay) */int pb;if(m.Pins.TryGetValue(bm.No,out pb)&&pb!=0){pinned.Add(bm.No);continue;}
     string ka=key(m.P1(a),m.P2(a)),ke=key(m.P1(e),m.P2(e));pos[ka]=new[]{m.P1(a),m.P2(a)};pos[ke]=new[]{m.P1(e),m.P2(e)};if(!adj.ContainsKey(ka))adj[ka]=new List<string>();if(!adj.ContainsKey(ke))adj[ke]=new List<string>();adj[ka].Add(ke);adj[ke].Add(ka);}
    Func<string,double> S=k=>pos[k][0]*ux+pos[k][1]*uz;
    Func<string,int,string> walk=(start,dir)=>{string cur=start;var seen=new HashSet<string>{start};while(true){List<string> nb;if(!adj.TryGetValue(cur,out nb))return null;double c0=S(cur);string next=nb.Where(n=>!seen.Contains(n)&&Math.Sign(S(n)-c0)==dir).OrderBy(n=>Math.Abs(S(n)-c0)).FirstOrDefault();if(next==null)return null;if(colShear.ContainsKey(next))return next;seen.Add(next);cur=next;}};
    Func<string,double> share=c=>walk(c,1)!=null&&walk(c,-1)!=null?0.7:1.0;
    foreach(var c in colShear.Keys.ToList()){if(!pos.ContainsKey(c))continue;var o=walk(c,1);if(o==null)continue;double v=colShear[c]*share(c)+colShear[o]*share(o);if(v>best){best=v;what="columns "+colName[c]+" + "+colName[o]+(share(c)<1||share(o)<1?" (70 % of an interior column)":"");}}
    if(best<=0&&colShear.Count>0){var mx=colShear.OrderByDescending(p=>p.Value).First();best=mx.Value;what="column "+colName[mx.Key]+" (no beam along the loading direction joins two column lines)";}}
   if(!system.StartsWith("Moment")&&bh.Count>0){var mb=bh.OrderByDescending(p=>p.Value).First();if(system=="Braced"||mb.Value>best){best=mb.Value;what="brace "+mb.Key+" (horizontal component)";}}
   double ratio=best/st.Shear;
   foreach(var wp in piers){if(wp.Lw<=0)continue;double rw=wp.Shear*3.05/wp.Lw/st.Shear;if(rw>ratio){ratio=rw;best=wp.Shear;what=wp.Name+": "+wp.Shear.ToString("0.##",Ci)+" kN x 3.05 / "+wp.Lw.ToString("0.##",Ci)+" m";}}
   st.Element=best;st.Element0=what;st.Ratio=ratio*(system=="Dual"?0.8:1.0);r.Stories.Add(st);}
  /* a column or brace of a counted story without end forces: no ρ from part of the story */
  if(missing.Count>0)throw new Exception("Load case "+caseName+": not computed - no end forces for member"+(missing.Count>1?"s ":" ")+string.Join(", ",missing.Take(10))+(missing.Count>10?" and "+(missing.Count-10)+" more":"")+" (columns / braces of the stories at or below two-thirds of the height; copy the end forces of every member for this case).");
  if(skewed)r.Governing+="Bays along the building axis at "+bayDeg.ToString("0.#",Ci)+"° on plan (rotated grid); column shears along global "+(alongX?"X":"Z")+". ";
  if(pinned.Count>0)r.Governing+=pinned.Count+" beam(s) along "+(skewed?"the bay direction":alongX?"X":"Z")+" have pinned ends (MEMBER RELEASE MZ / TRUSS): not moment-frame bays. ";
  if(stairs>0)r.Governing+="Inclined members not running straight floor to floor or floor to column (stair flights, ramps, rafters) are not braces. ";
  if(betaAngle>0)r.Governing+="BETA ANGLE / RANGLE members: local axes set by STAAD, not read - their shear is the resultant of both local shears. ";
  if(resultant>0)r.Governing+="Column shear as the resultant of both local shears (BETA not 0 / 90 / 180 / 270, leaning columns, or Z up). ";
  if(unsigned>0)r.Governing+="Story shear as the sum of the absolute element shears in "+unsigned+" stor"+(unsigned>1?"ies":"y")+" (the direction of some shears is not known: Z up, BETA not 0 / 90 / 180 / 270, leaning columns). ";
  if(opposed>0)r.Governing+="In "+opposed+" stor"+(opposed>1?"ies":"y")+" elements carry shear in opposite directions: the story shear is their algebraic sum. ";
  if(missingHigh.Count>0)r.Governing+="No end forces for member"+(missingHigh.Count>1?"s ":" ")+string.Join(", ",missingHigh.Take(10))+(missingHigh.Count>10?" ...":"")+" in stories above two-thirds of the height (not counted). ";
  if(m.Plates&&!wallsRead)r.Governing+="The model has plate (wall) elements: their shear is not in the member end forces - run STAAD with PRINT ELEMENT FORCE of the EQ cases (in the generated output) and open the .ANL, or type the walls under Shear walls. ";
  else if(wallsRead)r.Governing+="Wall shears from the plate corner forces (PRINT ELEMENT FORCE), "+walls.Count+" walls; the story shears include them; r_i per wall pier (openings split a wall). ";
  var counted2=r.Stories.Where(s=>s.Counted&&s.Shear>1e-9).ToList();if(counted2.Count==0)throw new Exception("Load case "+load+": no story shear found at or below two-thirds of the height.");
  var g=counted2.OrderByDescending(s=>s.Ratio).First();r.RMax=g.Ratio;r.Governing+="r_max = "+g.Ratio.ToString("0.000",Ci)+" at the story from "+g.Bottom.ToString("0.##",Ci)+" m ("+g.Element0+")";return r;}
 /* rho from r_max and A_B with the limits; returns the raw value through raw */
 internal static double Rho(double rMax,double area,string system,bool zone2,out double raw,out string note){raw=rMax>0&&area>0?2-6.1/(rMax*Math.Sqrt(area)):1;note="";
  if(zone2){note="Seismic Zone 2: ρ = 1.0";return 1.0;}double rho=Math.Max(1.0,Math.Min(1.5,raw));
  if(raw<1)note="below 1.0, so ρ = 1.0";else if(raw>1.5)note="above 1.5, so ρ = 1.5 (need not exceed 1.5)";
  if(system=="Moment SMRF"&&rho>1.25)note+=(note==""?"":"; ")+"special moment-resisting frame: ρ shall not exceed 1.25 - add moment-frame bays to reduce r_max (NG)";
  return rho;}
}
}
