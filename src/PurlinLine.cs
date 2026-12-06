using System;using System.Collections.Generic;using System.Linq;
namespace BeamScheduleFormatter {
/* A purlin line over any number of supports at any spacing, with overhangs past the end supports (owner, 6 December 2026: "Gagawa na lang ng
   section na may maraming support tapos ikaw na bahala, gawan mo ng splicing plan etc."). Elastic beam: support moments by the three-moment
   equation for unequal spans (constant EI), or by the flexibility method when some supports are lapped / sleeved (EI doubled over the overlap).
   Loads: w[j] uniform on span j (0 .. N-1); with overhangs w[N] (left) and w[N + 1] (right). Moments sagging positive, deflection down positive. */
class BeamLine {
 public double[] X;/* support positions, X[0] = 0 */public double Cl,Cr;/* overhangs */
 /* the purlin span each member belongs to (deflection limit basis): its own length, or the parent span when the line is split at the sag rods */
 public double[] Parent;
 public int N{get{return X.Length-1;}}
 public double Len(int j){return X[j+1]-X[j];}
 public double Start{get{return -Cl;}}public double End{get{return X[N]+Cr;}}
 public bool Overhangs{get{return Cl>0||Cr>0;}}
 public static BeamLine FromSpans(IList<double> spans,double cl,double cr){var x=new double[spans.Count+1];for(int j=0;j<spans.Count;j++)x[j+1]=x[j]+spans[j];return new BeamLine{X=x,Cl=cl,Cr=cr,Parent=spans.ToArray()};}
 public static BeamLine Equal(int n,double l,double cl,double cr){return FromSpans(Enumerable.Repeat(l,n).ToList(),cl,cr);}
 /* k equal segments per span (the sag rods hold the purlin along the slope); the overhangs stay whole */
 public BeamLine Split(int k){var s=new List<double>();var par=new List<double>();for(int j=0;j<N;j++)for(int q=0;q<k;q++){s.Add(Len(j)/k);par.Add(Parent[j]);}var b=FromSpans(s,Cl,Cr);b.Parent=par.ToArray();return b;}
 /* span loads of a split line: each span's load on its k segments, the overhang loads kept */
 public static double[] SplitLoads(double[] w,int n,int k){var r=new List<double>();for(int j=0;j<n;j++)for(int q=0;q<k;q++)r.Add(w[j]);if(w.Length>n){r.Add(w[n]);r.Add(w[n+1]);}return r.ToArray();}
 public int SpanAt(double x){for(int j=0;j<N;j++)if(x<X[j+1]-1e-12)return j;return N-1;}
 public int Nearest(double x){int b=0;for(int s=1;s<=N;s++)if(Math.Abs(X[s]-x)<Math.Abs(X[b]-x))b=s;return b;}
 double Wl(double[] w){return w.Length>N?w[N]:0;}double Wr(double[] w){return w.Length>N+1?w[N+1]:0;}
 public double[] Loads(double permanent,double live,bool[] pattern){return pattern.Select(p=>permanent+(p?live:0)).ToArray();}
 /* live load patterns: every pattern of the spans (and overhangs) up to 5 members; beyond that the patterns that give the extremes - all loaded,
    each span with every second span, each pair at a support with every second span beyond, each with and without the overhang loads */
 public IEnumerable<bool[]> Patterns(){int m=N+(Overhangs?2:0);
  if(m<=5){int full=(1<<m)-1;yield return Enumerable.Repeat(true,m).ToArray();for(int b=1;b<full;b++){var p=Enumerable.Range(0,m).Select(j=>((b>>j)&1)==1).ToArray();if(Overhangs&&(Cl<=0&&!p[N]||Cr<=0&&!p[N+1]))continue;yield return p;}yield break;}
  var seen=new HashSet<string>();Func<bool[],bool[]> keep=p=>seen.Add(string.Concat(p.Select(v=>v?'1':'0')))?p:null;
  var list=new List<bool[]>{keep(Enumerable.Repeat(true,m).ToArray())};
  Func<Func<int,bool>,bool,bool,bool[]> make=(f,ol,orr)=>{var p=new bool[m];for(int j=0;j<N;j++)p[j]=f(j);if(Overhangs){p[N]=Cl<=0||ol;p[N+1]=Cr<=0||orr;}return p;};
  foreach(var ol in Overhangs?new[]{true,false}:new[]{true})foreach(var orr in Overhangs?new[]{true,false}:new[]{true}){
   for(int j=0;j<N;j++){int jj=j;list.Add(keep(make(q=>(q-jj)%2==0,ol,orr)));}
   for(int s=1;s<N;s++){int ss=s;list.Add(keep(make(q=>q==ss-1||q==ss||(q<ss-1&&(ss-1-q)%2==0)||(q>ss&&(q-ss)%2==0),ol,orr)));}}
  foreach(var p in list)if(p!=null)yield return p;}
 /* support moments; lapped[s] marks a support with a lap / sleeve of a each side (inner: single section over the sleeve butt) */
 public double[] SupportMoments(double[] w,bool[] lapped=null,double a=0,double inner=0){int n=N;var m=new double[n+1];m[0]=-Wl(w)*Cl*Cl/2;m[n]=-Wr(w)*Cr*Cr/2;if(n<2)return m;int k=n-1;
  bool any=lapped!=null&&a>0&&Enumerable.Range(1,n-1).Any(s=>lapped[s]);
  if(!any){var lo=new double[k];var di=new double[k];var up=new double[k];var d=new double[k];
   for(int i=0;i<k;i++){double l1=Len(i),l2=Len(i+1);lo[i]=l1;di[i]=2*(l1+l2);up[i]=l2;d[i]=-(w[i]*l1*l1*l1+w[i+1]*l2*l2*l2)/4;}d[0]-=lo[0]*m[0];d[k-1]-=up[k-1]*m[n];
   for(int i=1;i<k;i++){double f=lo[i]/di[i-1];di[i]-=f*up[i-1];d[i]-=f*d[i-1];}
   for(int i=k-1;i>=0;i--){double next=i+1<k?m[i+2]:0;m[i+1]=(d[i]-up[i]*next)/di[i];}return m;}
  /* exact integration: EI is constant between the lap / sleeve bolt lines, and the integrands are cubic there, so Simpson's rule is exact */
  var fm=new double[k,k];var dv=new double[k];
  for(int j=0;j<n;j++){double l=Len(j);var cuts=new List<double>{0,l};if(lapped[j]&&j>0){cuts.Add(Math.Min(a,l));cuts.Add(Math.Min(inner,l));}if(lapped[j+1]&&j+1<n){cuts.Add(Math.Max(0,l-a));cuts.Add(Math.Max(0,l-inner));}
   var c=cuts.Distinct().OrderBy(v=>v).ToList();
   for(int q=0;q+1<c.Count;q++){double u0=c[q],u1=c[q+1];if(u1-u0<1e-12)continue;double mid=(u0+u1)/2,dl=mid,dr=l-mid;
    bool two=lapped[j]&&j>0&&dl<=a&&dl>=inner||lapped[j+1]&&j+1<n&&dr<=a&&dr>=inner;double ei=two?2:1;
    foreach(var pt in new[]{new[]{u0,1.0},new[]{mid,4.0},new[]{u1,1.0}}){double u=pt[0],wt=pt[1]*(u1-u0)/6/ei;
     double m0=w[j]*u*(l-u)/2+(j==0?m[0]*(1-u/l):0)+(j==n-1?m[n]*u/l:0);var unit=new double[k];if(j>=1)unit[j-1]=1-u/l;if(j<=k-1)unit[j]=u/l;
     for(int p=0;p<k;p++){if(unit[p]==0)continue;dv[p]+=m0*unit[p]*wt;for(int b=0;b<k;b++)if(unit[b]!=0)fm[p,b]+=unit[p]*unit[b]*wt;}}}}
  var xs=Solve(fm,dv.Select(v=>-v).ToArray());for(int p=0;p<k;p++)m[p+1]=xs[p];return m;}
 static double[] Solve(double[,] a,double[] b){int n=b.Length;var m=(double[,])a.Clone();var r=(double[])b.Clone();
  for(int c=0;c<n;c++){int p=c;for(int q=c+1;q<n;q++)if(Math.Abs(m[q,c])>Math.Abs(m[p,c]))p=q;if(p!=c){for(int q=0;q<n;q++){var t=m[c,q];m[c,q]=m[p,q];m[p,q]=t;}var t2=r[c];r[c]=r[p];r[p]=t2;}
   for(int q=c+1;q<n;q++){double f=m[q,c]/m[c,c];for(int z=c;z<n;z++)m[q,z]-=f*m[c,z];r[q]-=f*r[c];}}
  var x=new double[n];for(int c=n-1;c>=0;c--){double s=r[c];for(int z=c+1;z<n;z++)s-=m[c,z]*x[z];x[c]=s/m[c,c];}return x;}
 public double Moment(double[] w,double[] ms,double x){if(x<0)return Cl>0?-Wl(w)*Math.Pow(Math.Max(0,x+Cl),2)/2:0;if(x>X[N])return Cr>0?-Wr(w)*Math.Pow(Math.Max(0,End-x),2)/2:0;
  int j=SpanAt(x);double l=Len(j),u=x-X[j];return ms[j]*(1-u/l)+ms[j+1]*u/l+w[j]*u*(l-u)/2;}
 public double Shear(double[] w,double[] ms,double x){if(x<0)return Cl>0&&x>-Cl?-Wl(w)*(x+Cl):0;if(x>X[N])return Cr>0&&x<End?Wr(w)*(End-x):0;
  int j=SpanAt(x);double l=Len(j),u=x-X[j];return w[j]*(l/2-u)+(ms[j+1]-ms[j])/l;}
 public double[] Reactions(double[] w,double[] ms){int n=N;var r=new double[n+1];for(int j=0;j<n;j++){double l=Len(j);r[j]+=w[j]*l/2+(ms[j+1]-ms[j])/l;r[j+1]+=w[j]*l/2-(ms[j+1]-ms[j])/l;}r[0]+=Wl(w)*Cl;r[n]+=Wr(w)*Cr;return r;}
 /* deflection x EI (constant EI); overhang: the end slope carried out plus the cantilever under its own load */
 public double DeflectionEI(double[] w,double[] ms,double x){int n=N;
  if(x<0&&Cl>0){double l=Len(0),s=Math.Min(Cl,-x),th=w[0]*l*l*l/24+ms[0]*l/3+ms[1]*l/6;return -th*s+Wl(w)*s*s*(6*Cl*Cl-4*Cl*s+s*s)/24;}
  if(x>X[n]&&Cr>0){double l=Len(n-1),s=Math.Min(Cr,x-X[n]),th=-(w[n-1]*l*l*l/24+ms[n-1]*l/6+ms[n]*l/3);return th*s+Wr(w)*s*s*(6*Cr*Cr-4*Cr*s+s*s)/24;}
  int j=SpanAt(x);double L=Len(j),u=x-X[j];return w[j]*u*(L*L*L-2*L*u*u+u*u*u)/24+ms[j]*(L-u)*u*(2*L-u)/(6*L)+ms[j+1]*u*(L*L-u*u)/(6*L);}
 /* largest deflection x EI scaled to the reference span: each span's deflection x ref / its purlin span, each tip x ref / (2 c) - so the result
    compares with the limit ref / ratio */
 public double MaxDeflectionEI(double[] w,double refSpan){var ms=SupportMoments(w);double best=0;
  for(int j=0;j<N;j++){double f=refSpan/Parent[j];for(int q=0;q<=40;q++){double v=DeflectionEI(w,ms,X[j]+Len(j)*q/40)*f;if(Math.Abs(v)>Math.Abs(best))best=v;}}
  if(Cl>0){double v=DeflectionEI(w,ms,-Cl)*refSpan/(2*Cl);if(Math.Abs(v)>Math.Abs(best))best=v;}if(Cr>0){double v=DeflectionEI(w,ms,End)*refSpan/(2*Cr);if(Math.Abs(v)>Math.Abs(best))best=v;}return best;}
 /* "6, 6, 5.5" / "6 + 6 + 5.5" / "3@6, 5.5" -> span lengths (m) */
 public static List<double> ParseSpans(string text){var r=new List<double>();if(string.IsNullOrWhiteSpace(text))return r;
  foreach(var part in text.Split(new[]{',',';','+',' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries)){var p=part.Trim();int at=p.IndexOf('@');
   if(at>0){int cnt;double len;if(!int.TryParse(p.Substring(0,at),out cnt)||!double.TryParse(p.Substring(at+1),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out len)||cnt<1||cnt>200)throw new Exception("Check the spans: "+p);for(int q=0;q<cnt;q++)r.Add(len);}
   else{double len;if(!double.TryParse(p,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out len))throw new Exception("Check the spans: "+p);r.Add(len);}}
  return r;}
}
}
