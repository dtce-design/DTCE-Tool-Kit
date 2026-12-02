using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* Beam Design (STAAD) design sheet (owner, 2 December 2026: "beam design sa design sheet for beam, na select na lang yung beam sa staad kukunin na niya
   lahat ng loads at idedesign na lang niya ito. Calculation report same doon sa output ng structural report for beams"; "sa rcdc di niya kayang basahin
   yung beams na naka slant"). The STAAD .std gives the model, sections, materials and the load combinations; the .ANL the MEMBER END FORCES of every
   load case. The chosen members are joined into continuous beams and split into spans at the columns; each span is designed to NSCP 2015 (ACI 318-14)
   from the envelope of the factored combinations - flexure at the left face, midspan and right face, shear by zone (capacity design for a special moment
   frame), torsion - and set out as an RcdcBeam, so the report is the Structural Report > Beams one (with the deflection check of 424.2). The member's
   own axes are used, so inclined beams design the same way. Between the end forces the load on each member is taken as uniform. */
sealed class BeamDesignInput {
 public StaadModel Model;public Dictionary<string,double[]> Forces;public Dictionary<int,double[]> Sections=new Dictionary<int,double[]>();
 public Dictionary<string,Dictionary<string,double>> Combos=new Dictionary<string,Dictionary<string,double>>();public HashSet<string> Dead=new HashSet<string>();public Dictionary<string,string> Titles=new Dictionary<string,string>();
 public Dictionary<int,double> FcOf=new Dictionary<int,double>(),FyOf=new Dictionary<int,double>();
 public double Fc=28,Fy=420,Fyt=275,Cover=40,MainDia=20,StirrupDia=10;public int Legs=2;public bool Smf=true;public string DesignCases="";
 /* the beams to design: name -> members */public List<KeyValuePair<string,List<int>>> Beams=new List<KeyValuePair<string,List<int>>>();
}
static class BeamDesign {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 internal static string F(double v,string f="0.##"){return double.IsNaN(v)||double.IsInfinity(v)?"-":v.ToString(f,Ci);}
 static double Ab(double d){return Math.PI*d*d/4;}
 internal static string[] Frames={"Special moment frame (NSCP 418.6)","Ordinary / intermediate frame (gravity and wind design)"};
 /* the design load cases: the typed list, or every factored load combination (dead load factor other than 1.0 / 0.6), or every combination */
 internal static List<string> Cases(BeamDesignInput i){var typed=Regex.Matches(i.DesignCases??"",@"(\d+)\s*(?:TO|-)\s*(\d+)|(\d+)",RegexOptions.IgnoreCase);var l=new List<string>();
  foreach(Match m in typed){if(m.Groups[1].Success){int a=int.Parse(m.Groups[1].Value),b=int.Parse(m.Groups[2].Value);for(int k=a;k<=b&&l.Count<5000;k++)l.Add(k.ToString(Ci));}else l.Add(m.Groups[3].Value);}
  if(l.Count>0)return l.Distinct().ToList();
  var f=i.Combos.Keys.Where(c=>PileCap.IsFactored(c,i.Combos,i.Dead)).ToList();if(f.Count>0)return f;return i.Combos.Keys.ToList();}
 /* gravity combinations: only dead / live primaries in them (for the gravity shear of the capacity design) */
 static bool Gravity(BeamDesignInput i,string lc){Dictionary<string,double> f;if(!i.Combos.TryGetValue(lc,out f))return false;
  foreach(var p in f.Keys){string t;i.Titles.TryGetValue(p,out t);t=(t??"").ToUpperInvariant();if(Regex.IsMatch(t,@"SEISMIC|WIND|\b(EQ|EX|EZ|WL|WX|WZ|E|W)\b")||Regex.IsMatch(t,@"\bEQ|\bWL"))return false;}return true;}
 static StaadJoint J(StaadModel m,int n){StaadJoint j;return m.Joints.TryGetValue(n,out j)?j:null;}
 static double Len(StaadModel m,StaadMember x){var a=J(m,x.A);var b=J(m,x.B);return a==null||b==null?0:Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2)+Math.Pow(b.Z-a.Z,2))*m.ToMetre;}
 internal static bool Vertical(StaadModel m,StaadMember x){var a=J(m,x.A);var b=J(m,x.B);if(a==null||b==null)return false;double dh=Math.Abs(m.H(b)-m.H(a)),dl=Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2)+Math.Pow(b.Z-a.Z,2));return dl>0&&dh/dl>0.99;}
 /* the column at a joint (a vertical member) and its smaller plan size (mm), for the face of the support */
 static double ColumnHalf(BeamDesignInput i,int joint){foreach(var x in i.Model.Members.Values){if(x.A!=joint&&x.B!=joint||!Vertical(i.Model,x))continue;double[] s;if(i.Sections.TryGetValue(x.No,out s)&&s.Length>=2&&s[0]>0&&s[1]>0)return Math.Min(s[0],s[1])*i.Model.ToMetre*1000/2;return 0;}return 0;}
 static bool HasColumn(BeamDesignInput i,int joint){return i.Model.Members.Values.Any(x=>(x.A==joint||x.B==joint)&&Vertical(i.Model,x));}
 /* a chain of members split at the column joints into spans; each span keeps its members in order and its end joints */
 internal sealed class Span {public string Name="";public List<int> Members=new List<int>();public int J1,J2;public double L;/* m */}
 internal static List<Span> Spans(BeamDesignInput i,string name,List<int> members){var spans=new List<Span>();var chains=BeamDeflectionRc.Chains(i.Model,members);int ci=0;
  foreach(var c0 in chains){var c=c0;ci++;/* walk the chain from its free end */int start=-1;var first=i.Model.Members[c[0]];if(c.Count==1)start=first.A;else{var nx=i.Model.Members[c[1]];start=first.A==nx.A||first.A==nx.B?first.B:first.A;}
   /* left to right: the chain starts at its end with the smaller X (then Z) */{int jt0=start;foreach(int mno in c){var q=i.Model.Members[mno];jt0=q.A==jt0?q.B:q.A;}var p1=J(i.Model,start);var p2=J(i.Model,jt0);
    if(p1!=null&&p2!=null&&(p2.X<p1.X-1e-6||Math.Abs(p2.X-p1.X)<=1e-6&&i.Model.P2(p2)<i.Model.P2(p1)-1e-6)){c=Enumerable.Reverse(c).ToList();start=jt0;}}
   var cur=new Span();int jt=start;cur.J1=jt;foreach(int mno in c){var x=i.Model.Members[mno];int other=x.A==jt?x.B:x.A;cur.Members.Add(mno);cur.L+=Len(i.Model,x);jt=other;
    bool last=mno==c[c.Count-1];if(HasColumn(i,jt)||last){cur.J2=jt;spans.Add(cur);cur=new Span{J1=jt};}}}
  for(int k=0;k<spans.Count;k++)spans[k].Name=spans.Count==1?name:name+"-"+(k+1);return spans;}
 /* end forces of a member for a load case at a joint (FX FY FZ MX MY MZ, local) */
 static double[] Force(BeamDesignInput i,int member,string lc,int joint){double[] f;return i.Forces!=null&&i.Forces.TryGetValue(member+"|"+lc+"|"+joint,out f)?f:null;}
 /* the moment / shear diagram of a span for one load case at n points: sagging positive; x from J1 */
 internal static bool Diagram(BeamDesignInput i,Span s,string lc,int n,out double[] xs,out double[] ms,out double[] vs,out double tmax){xs=new double[n+1];ms=new double[n+1];vs=new double[n+1];tmax=0;double x0=0;int jt=s.J1;
  var pts=new List<double[]>();foreach(int mno in s.Members){var x=i.Model.Members[mno];double L=Len(i.Model,x);bool fwd=x.A==jt;var fa=Force(i,mno,lc,x.A);var fb=Force(i,mno,lc,x.B);if(fa==null||fb==null)return false;
   double fy1=fa[1],mz1=fa[5],mz2=fb[5];double w=L>0?2*(fy1*L-mz1-mz2)/(L*L):0;tmax=Math.Max(tmax,Math.Max(Math.Abs(fa[3]),Math.Abs(fb[3])));
   int k=Math.Max(8,(int)(n*L/Math.Max(s.L,1e-9)));for(int q=0;q<=k;q++){double u=L*q/k;/* u from A */double M=-mz1+fy1*u-w*u*u/2,V=fy1-w*u;double xs0=fwd?x0+u:x0+L-u;pts.Add(new[]{xs0,M,fwd?V:-V});}
   x0+=L;jt=fwd?x.B:x.A;}
  pts.Sort((a,b)=>a[0].CompareTo(b[0]));for(int q=0;q<=n;q++){double x=s.L*q/n;xs[q]=x;/* the nearest sampled point */var p=pts.OrderBy(t=>Math.Abs(t[0]-x)).First();ms[q]=p[1];vs[q]=p[2];}return true;}
 static double At(double[] xs,double[] ys,double x){if(x<=xs[0])return ys[0];for(int k=1;k<xs.Length;k++)if(xs[k]>=x){double t=(x-xs[k-1])/Math.Max(xs[k]-xs[k-1],1e-12);return ys[k-1]+t*(ys[k]-ys[k-1]);}return ys[ys.Length-1];}
 internal sealed class Result {public BeamProject Project=new BeamProject();public List<string> Notes=new List<string>();}
 /* tension steel for Mu (kNm): singly reinforced while tension controlled (εt >= 0.005), else with compression steel As' (taken as yielding) */
 static double Steel(double Mu,double b,double d,double dc,double fc,double fy,out double asc,out string how){asc=0;how="";if(Mu<=0)return 0;double b1=Staircase.Beta1(fc);
  double rhoTc=0.85*b1*fc/fy*0.003/(0.003+0.005);double as1=rhoTc*b*d,a1=as1*fy/(0.85*fc*b),m1=0.9*as1*fy*(d-a1/2)/1e6;double rho;double As=Staircase.AsRequired(Mu,b,d,fc,fy,out rho);
  if(!double.IsNaN(As)&&As<=as1){how="singly reinforced";return As;}
  double m2=Mu-m1;asc=m2*1e6/(0.9*fy*(d-dc));how="doubly reinforced: As1 = "+F(as1,"0")+" mm² (εt = 0.005) carries "+F(m1,"0.0")+" kNm, As2 = As' = "+F(asc,"0")+" mm² the rest";return as1+asc;}
 static double PhiMn(double As,double b,double d,double fc,double fy){return Staircase.PhiMn(As,b,d,fc,fy);}
 static double Mpr(double As,double b,double d,double fc,double fy){double a=As*1.25*fy/(0.85*fc*b);return As*1.25*fy*(d-a/2)/1e6;}
 static string BarsText(int n,double db,int perLayer){if(n<=perLayer)return n+"-Ø"+F(db,"0");return perLayer+"-Ø"+F(db,"0")+" + "+(n-perLayer)+"-Ø"+F(db,"0");}
 internal static Result Design(BeamDesignInput i){var res=new Result();var p=res.Project;p.Source="app";p.Model=i.Model;p.Forces=i.Forces;foreach(var t in i.Titles)if(!i.Combos.ContainsKey(t.Key))p.Titles[t.Key]=t.Value;
  string dd,ll;BeamDeflectionRc.Suggest(p.Titles,new HashSet<string>(i.Combos.Keys),out dd,out ll);p.Settings.DeadCases=dd;p.Settings.LiveCases=ll;
  var cases=Cases(i);if(cases.Count==0)throw new Exception("No load combinations in the .std. Open the .std with the LOAD COMBINATION commands, or type the design load cases.");
  p.Header["Design File"]="Beam Design (STAAD) design sheet";p.Header["Analysis File"]="STAAD .std / .ANL";p.CodeRefs.AddRange(new[]{new[]{"Flexure, minimum steel","409.5, 409.6.1, 422.2"},new[]{"Shear, stirrups","409.6.3, 409.7.6, 422.5"},new[]{"Torsion","409.5.4, 422.7"},new[]{"Special moment frame beams","418.6"},new[]{"Deflection","424.2, Table 424.2.2"}});
  foreach(var bm in i.Beams)foreach(var s in Spans(i,bm.Key,bm.Value))p.Beams.Add(DesignSpan(i,s,cases,res));
  return res;}
 static RcdcBeam DesignSpan(BeamDesignInput i,Span s,List<string> cases,Result res){var x=new RcdcBeam{Beams=s.Name,Members=string.Join(",",s.Members)};var m0=i.Model.Members[s.Members[0]];
  double[] sec;double b=300,h=500;if(i.Sections.TryGetValue(m0.No,out sec)&&sec.Length>=2&&sec[0]>0){h=sec[0]*i.Model.ToMetre*1000;b=(sec[1]>0?sec[1]:sec[0])*i.Model.ToMetre*1000;}
  double fc,fy;if(!i.FcOf.TryGetValue(m0.No,out fc)||!(fc>0))fc=i.Fc;if(!i.FyOf.TryGetValue(m0.No,out fy)||!(fy>0))fy=i.Fy;
  var a=J(i.Model,s.J1);var e=J(i.Model,s.J2);double lv=a!=null&&e!=null?Math.Max(i.Model.H(a),i.Model.H(e))*i.Model.ToMetre:double.NaN;double rise=a!=null&&e!=null?Math.Abs(i.Model.H(e)-i.Model.H(a))*i.Model.ToMetre:0;
  x.B=b;x.D=h;x.Fc=fc;x.Fy=fy;x.Cover=i.Cover;x.Length=s.L*1000;x.Level=F(lv,"0.###");x.Type=i.Smf?"Special moment frame":"";double db=i.MainDia,ds=i.StirrupDia;
  double d=h-i.Cover-ds-db/2,dc=i.Cover+ds+db/2;x.Eff=d;
  double c1=ColumnHalf(i,s.J1)/1000,c2=ColumnHalf(i,s.J2)/1000;double ln=Math.Max(0.1,s.L-c1-c2);
  /* envelopes over the design cases */int n=120;double[] xs=null;var pos=new double[n+1];var neg=new double[n+1];var vab=new double[n+1];var vg=new double[n+1];double tu=0;var used=new List<string>();var missing=new List<string>();
  foreach(var lc in cases){double[] X,M,V;double t;if(!Diagram(i,s,lc,n,out X,out M,out V,out t)){missing.Add(lc);continue;}used.Add(lc);xs=X;tu=Math.Max(tu,t);bool grav=Gravity(i,lc);
   for(int k=0;k<=n;k++){pos[k]=Math.Max(pos[k],M[k]);neg[k]=Math.Max(neg[k],-M[k]);vab[k]=Math.Max(vab[k],Math.Abs(V[k]));if(grav)vg[k]=Math.Max(vg[k],Math.Abs(V[k]));}}
  if(xs==null)throw new Exception("Beam "+s.Name+" (members "+x.Members+"): no MEMBER END FORCES of the design load cases in the .ANL. Add PRINT MEMBER FORCES for the combinations and run STAAD again.");
  if(missing.Count>0)res.Notes.Add(s.Name+": no end forces for load case(s) "+string.Join(", ",missing.Take(12))+(missing.Count>12?" ...":"")+" - left out.");
  bool cant=false;{double vEnd2=At(xs,vab,s.L),mEnd2=Math.Max(At(xs,pos,s.L),At(xs,neg,s.L)),vEnd1=vab[0],mEnd1=Math.Max(pos[0],neg[0]);if(!HasColumn(i,s.J2)&&vEnd2<0.01*Math.Max(vEnd1,1)&&mEnd2<0.01*Math.Max(mEnd1,1))cant=true;if(!HasColumn(i,s.J1)&&vEnd1<0.01*Math.Max(vEnd2,1)&&mEnd1<0.01*Math.Max(mEnd2,1))cant=true;}
  /* the six sections: left face, midspan region, right face */double xl=c1,xr=s.L-c2;Func<double[],double,double,double> maxIn=(arr,lo,hi)=>{double v=0;for(int k=0;k<=n;k++)if(xs[k]>=lo-1e-9&&xs[k]<=hi+1e-9)v=Math.Max(v,arr[k]);return v;};
  double[] mu=new double[6];mu[0]=At(xs,pos,xl);mu[1]=maxIn(pos,xl,xr);mu[2]=At(xs,pos,xr);mu[3]=At(xs,neg,xl);mu[4]=maxIn(neg,xl+0.25*ln,xr-0.25*ln);mu[5]=At(xs,neg,xr);
  var steps=x.Steps;Action<string> title=t=>steps.Add(new[]{t});Action<string,string> kv=(k,v)=>steps.Add(new[]{k,"=",v});
  title("Design Data");kv("Beam",s.Name+" (STAAD members "+x.Members+")");kv("Section b × h",F(b,"0")+" × "+F(h,"0")+" mm");kv("Span (centre to centre)",F(s.L,"0.000")+" m");kv("Clear span ln",F(ln,"0.000")+" m");
  if(rise>0.05)kv("Rise along the span (inclined beam)",F(rise,"0.000")+" m - designed in its own axes");kv("f'c / fy / fyt",F(fc,"0.#")+" / "+F(fy,"0")+" / "+F(i.Fyt,"0")+" MPa");kv("Clear cover",F(i.Cover,"0")+" mm");
  kv("Effective depth d","h - cover - stirrup - db/2 = "+F(h,"0")+" - "+F(i.Cover,"0")+" - "+F(ds,"0")+" - "+F(db/2,"0.#")+" = "+F(d,"0")+" mm");kv("Design load cases",string.Join(", ",used.Take(40))+(used.Count>40?" ...":"")+" ("+used.Count+")");
  title("Design Forces");steps.Add(new[]{"","Bottom, left","Bottom, mid","Bottom, right","Top, left","Top, mid","Top, right"});steps.Add(new[]{"Mu (kNm)"}.Concat(mu.Select(v=>F(v,"0.00"))).ToArray());
  kv("Section positions","left face x = "+F(xl,"0.000")+" m, right face x = "+F(xr,"0.000")+" m (half the column size from the joints); midspan = the largest sagging moment, hogging over the middle half");
  kv("Moment between the end forces","M(x) = -MZ1 + FY1 x - w x² / 2, w = 2 (FY1 L - MZ1 - MZ2) / L² per member (uniform load between the ends)");
  /* minimum and SMF limits (418.6.3.2): positive at the face >= 1/2 negative there, any section >= 1/4 the largest at either face */
  double amin=Math.Max(0.25*Math.Sqrt(fc)/fy,1.4/fy)*b*d;var req=new double[6];var calc=new double[6];var asc=new double[6];string[] names={"Bottom, left","Bottom, mid","Bottom, right","Top, left","Top, mid","Top, right"};
  title("Flexure");
  for(int k=0;k<6;k++){string how;calc[k]=Steel(mu[k],b,d,dc,fc,fy,out asc[k],out how);req[k]=mu[k]>0?Math.Max(calc[k],Math.Min(amin,4.0/3*calc[k])):0;if(mu[k]>0)kv(names[k],"Mu = "+F(mu[k],"0.00")+" kNm → As = "+F(calc[k],"0")+" mm² ("+how+")");}
  kv("As,min (409.6.1.2)","max(0.25 √f'c / fy, 1.4 / fy) b d = "+F(amin,"0")+" mm², or 4/3 As where smaller (409.6.1.3)");
  if(i.Smf){double mxFace=Math.Max(Math.Max(req[3],req[5]),Math.Max(req[0],req[2]));for(int k=0;k<6;k++)req[k]=Math.Max(req[k],Math.Max(amin,0.25*mxFace));req[0]=Math.Max(req[0],0.5*req[3]);req[2]=Math.Max(req[2],0.5*req[5]);
   kv("Special moment frame (418.6.3)","positive steel at a face ≥ 1/2 the negative there; at any section ≥ 1/4 the largest at either face; ≥ As,min top and bottom; ρ ≤ 0.025");}
  /* bars: per layer from the clear spacing max(25, db) (425.2.1) */double sc=Math.Max(25,db);int perLayer=Math.Max(2,(int)Math.Floor((b-2*i.Cover-2*ds-db+sc)/(db+sc))+1);
  var nb=new int[6];for(int k=0;k<6;k++){nb[k]=Math.Max(2,(int)Math.Ceiling(req[k]/Ab(db)-1e-9));}
  /* continuity: the bottom bars of the mid run through (at least 2), the top at the mid at least 2 */for(int k=0;k<3;k++)nb[k]=Math.Max(nb[k],2);
  var prv=nb.Select(q=>q*Ab(db)).ToArray();var rebar=nb.Select(q=>BarsText(q,db,perLayer)).ToArray();
  /* a second layer lowers d: the bars are checked with the reduced d */for(int k=0;k<6;k++)if(nb[k]>perLayer){double d2=d-(db+sc)/2;string how;double c2b=Steel(mu[k],b,d2,dc,fc,fy,out asc[k],out how);double r2=mu[k]>0?Math.Max(c2b,Math.Min(amin,4.0/3*c2b)):0;if(r2>req[k]){req[k]=r2;nb[k]=Math.Max(nb[k],(int)Math.Ceiling(r2/Ab(db)));prv[k]=nb[k]*Ab(db);rebar[k]=BarsText(nb[k],db,perLayer);}}
  for(int k=0;k<6;k++){double cap=PhiMn(prv[k],b,nb[k]>perLayer?d-(db+sc)/2:d,fc,fy);kv(names[k]+" provided",rebar[k]+" = "+F(prv[k],"0")+" mm² ≥ "+F(req[k],"0")+" mm²; φMn = "+F(cap,"0.0")+" kNm ≥ Mu = "+F(mu[k],"0.0")+" kNm");}
  double rhoMax=prv.Max()/(b*d);if(i.Smf&&rhoMax>0.025)res.Notes.Add(s.Name+": ρ = "+F(rhoMax,"0.0000")+" > 0.025 (418.6.3.1) - enlarge the section.");
  x.Flexure.Add(new KeyValuePair<string,string[]>("Mu (kNm)",mu.Select(v=>F(v,"0.00")).ToArray()));x.Flexure.Add(new KeyValuePair<string,string[]>("AstCalc (sqmm)",calc.Select(v=>F(v,"0")).ToArray()));
  x.Flexure.Add(new KeyValuePair<string,string[]>("AstFinal (sqmm)",req.Select(v=>F(v,"0")).ToArray()));x.Flexure.Add(new KeyValuePair<string,string[]>("Reinforcement",rebar));x.Flexure.Add(new KeyValuePair<string,string[]>("AstPrv (sqmm)",prv.Select(v=>F(v,"0")).ToArray()));
  /* torsion (422.7): threshold, else closed stirrups At/s and longitudinal Al */
  double acp=b*h,pcp=2*(b+h),phiTth=0.75*0.083*Math.Sqrt(fc)*acp*acp/pcp/1e6,cc=i.Cover+ds/2,x1=b-2*cc,y1=h-2*cc,aoh=x1*y1,ph=2*(x1+y1),ao=0.85*aoh;bool tors=tu>phiTth;double ats=tors?tu*1e6/(0.75*2*ao*i.Fyt):0;
  title("Torsion");kv("Tu (largest MX of the design cases)",F(tu,"0.00")+" kNm");kv("φTth = 0.75 × 0.083 √f'c Acp² / pcp (422.7.4.1)",F(phiTth,"0.00")+" kNm → "+(tors?"design for torsion":"torsion neglected"));
  if(tors){double al=Math.Max(ats*ph*i.Fyt/fy,0.42*Math.Sqrt(fc)*acp/fy-Math.Max(ats,0.175*b/i.Fyt)*ph*i.Fyt/fy);kv("At/s = Tu / (φ 2 Ao fyt), Ao = 0.85 Aoh",F(ats*1000,"0")+" mm²/m per leg");kv("Al = At/s ph fyt / fy (≥ 409.6.4.3)",F(al,"0")+" mm², spread around the perimeter (≤ 300 mm apart) besides the flexure bars");
   x.Data.Add(new KeyValuePair<string,string>("Torsion bars Al",F(al,"0")+" mm²"));}
  /* shear by zone: the support zones 2h from the faces (418.6.4.1), the middle between */
  double z2=2*h/1000;double vc=0.17*Math.Sqrt(fc)*b*d/1000;var vu=new double[3];var avs=new double[3];var spc=new double[3];var vcU=new double[3];var ve=new double[3];
  double dm=d/1000;vu[0]=maxIn(vab,xl+dm,xl+z2);if(vu[0]==0)vu[0]=At(xs,vab,xl+dm);vu[2]=maxIn(vab,xr-z2,xr-dm);if(vu[2]==0)vu[2]=At(xs,vab,xr-dm);vu[1]=maxIn(vab,xl+z2,xr-z2);if(xl+z2>=xr-z2)vu[1]=Math.Max(vu[0],vu[2]);
  title("Shear Design");kv("Vc = 0.17 λ √f'c b d (422.5.5.1)",F(vc,"0.0")+" kN");
  if(i.Smf){/* probable moments of the provided bars at the faces, 1.25 fy, φ = 1 (418.6.5.1) */double mprTl=Mpr(prv[3],b,d,fc,fy),mprBl=Mpr(prv[0],b,d,fc,fy),mprTr=Mpr(prv[5],b,d,fc,fy),mprBr=Mpr(prv[2],b,d,fc,fy);
   double vgl=At(xs,vg,xl),vgr=At(xs,vg,xr),sway=Math.Max(mprTl+mprBr,mprBl+mprTr)/ln;ve[0]=sway+vgl;ve[2]=sway+vgr;ve[1]=Math.Max(sway+At(xs,vg,xl+z2),sway+At(xs,vg,xr-z2));
   title("\u0002For Sway Shear");kv("Mpr top / bottom, left","1.25 fy, φ = 1: "+F(mprTl,"0.0")+" / "+F(mprBl,"0.0")+" kNm");kv("Mpr top / bottom, right",F(mprTr,"0.0")+" / "+F(mprBr,"0.0")+" kNm");
   kv("Ve = (Mpr1 + Mpr2) / ln + Vg (418.6.5.1)",F(sway,"0.0")+" + gravity "+F(vgl,"0.0")+" / "+F(vgr,"0.0")+" → left "+F(ve[0],"0.0")+", right "+F(ve[2],"0.0")+" kN");
   if(!used.Any(lc=>Gravity(i,lc)))kv("Gravity shear Vg","no gravity-only design combination found: Vg = 0 - add the 1.2D + 1.6L combinations");}
  string[] zn={"Left","Mid","Right"};var legsTxt=new string[3];
  for(int z=0;z<3;z++){double vd=Math.Max(vu[z],ve[z]);bool noVc=i.Smf&&z!=1&&ve[z]>0&&(ve[z]-At(xs,vg,z==0?xl:xr))>=0.5*ve[z];vcU[z]=noVc?0:vc;double vs=Math.Max(0,vd/0.75-vcU[z]);double need=vs*1000/(i.Fyt*d)+2*ats;/* mm²/mm */
   double mn=vd>0.5*0.75*vc||tors?Math.Max(0.062*Math.Sqrt(fc)*b/i.Fyt,0.35*b/i.Fyt):0;need=Math.Max(need,mn);double av=i.Legs*Ab(ds);double smax=vs>0.33*Math.Sqrt(fc)*b*d/1000?Math.Min(d/4,300):Math.Min(d/2,600);if(tors)smax=Math.Min(smax,Math.Min(ph/8,300));
   if(i.Smf&&z!=1)smax=Math.Min(smax,Math.Min(Math.Min(d/4,6*db),150));double sreq=need>0?av/need:smax;double sv=Math.Max(75,Math.Floor(Math.Min(sreq,smax)/25)*25);spc[z]=sv;avs[z]=need*1000;
   if(vs>0.66*Math.Sqrt(fc)*b*d/1000)res.Notes.Add(s.Name+" "+zn[z].ToLowerInvariant()+": Vs > 0.66 √f'c b d (422.5.1.2) - enlarge the section.");legsTxt[z]=i.Legs+"L-Ø"+F(ds,"0")+" @ "+F(sv,"0");
   kv(zn[z]+" zone","Vu = "+F(vu[z],"0.0")+(i.Smf?", Ve = "+F(ve[z],"0.0"):"")+" kN; Vc = "+F(vcU[z],"0.0")+(noVc?" (418.6.5.2: sway shear ≥ half)":"")+"; Vs = Vu/φ - Vc = "+F(vs,"0.0")+" kN; Av/s = "+F(avs[z],"0")+" mm²/m"+(tors?" (with 2 At/s)":"")+"; s ≤ "+F(smax,"0")+" → "+legsTxt[z]);}
  x.Shear.Add(new KeyValuePair<string,string[]>("Vu (kN)",new[]{0,1,2}.Select(z=>F(Math.Max(vu[z],ve[z]),"0.0")).ToArray()));x.Shear.Add(new KeyValuePair<string,string[]>("Asv Reqd Final (sqmm/m)",avs.Select(v=>F(v,"0")).ToArray()));
  x.Shear.Add(new KeyValuePair<string,string[]>("Reinforcement",legsTxt));x.Shear.Add(new KeyValuePair<string,string[]>("Av Total Prv (sqmm/m)",spc.Select(v=>F(i.Legs*Ab(ds)*1000/v,"0")).ToArray()));
  if(i.Smf){title("Detailing (418.6.4)");kv("Hoops","first hoop ≤ 50 mm from the column face; hoops over 2h = "+F(2*h,"0")+" mm from each face, s ≤ d/4, 6 db, 150 mm; elsewhere s ≤ d/2");kv("Laps","not within the joints nor 2h from the faces; hoops at d/4 or 100 mm over the lap (418.6.3.3)");}
  if(cant)kv("Cantilever","one end free (no column, no end forces): the top steel at the support governs");
  x.Data.Add(new KeyValuePair<string,string>("STAAD members",x.Members));x.Data.Add(new KeyValuePair<string,string>("Section b × h",F(b,"0")+" × "+F(h,"0")+" mm"));x.Data.Add(new KeyValuePair<string,string>("Span / clear span",F(s.L,"0.000")+" / "+F(ln,"0.000")+" m"));
  x.Data.Add(new KeyValuePair<string,string>("f'c / fy / fyt",F(fc,"0.#")+" / "+F(fy,"0")+" / "+F(i.Fyt,"0")+" MPa"));x.Data.Add(new KeyValuePair<string,string>("Effective depth d",F(d,"0")+" mm"));x.Data.Add(new KeyValuePair<string,string>("Frame",i.Smf?Frames[0]:Frames[1]));
  if(rise>0.05)x.Data.Add(new KeyValuePair<string,string>("Inclined beam","rise "+F(rise,"0.000")+" m over the span"));
  return x;}
}
}
