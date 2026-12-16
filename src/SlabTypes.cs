using System;using System.Linq;using System.Globalization;using System.Text.RegularExpressions;using System.Collections.Generic;
namespace BeamScheduleFormatter {
/* v16.10.27 (owner, 16 December 2026: "PWEDE MO BA LAGYAN NG REMARK SA PINAKA DULO IF ONE WAY OR TWO WAY"): the RCDC slab schedule does not say
   whether a slab is one way or two way, its layout does. Each slab mark on layer "Slab Nos" sits in its panel (HATCH on layer "Slab"); RCDC draws
   one span arrow (LWPOLYLINE on "Slab Nos") in a one-way slab and two in a two-way slab. Without arrows the panel ratio decides: long / short >= 2
   is one way (NSCP 2015 / ACI one-way slab). Slabs not found in the layout get no remark. */
static class SlabTypes {
 public const string OneWay="ONE WAY",TwoWay="TWO WAY";
 class Box {public double X0,Y0,X1,Y1;public double Area{get{return (X1-X0)*(Y1-Y0);}}public bool Holds(double x,double y){return x>=X0-1e-6&&x<=X1+1e-6&&y>=Y0-1e-6&&y<=Y1+1e-6;}}
 static string Layer(Entity e){return e.Get(8);}
 static Box HatchBox(Entity h){var xs=new List<double>();var ys=new List<double>();bool boundary=false;foreach(var p in h.P){if(p.Code==92)boundary=true;if(p.Code==97)boundary=false;double v;
   if(boundary&&double.TryParse(p.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out v)){if(p.Code==10||p.Code==11)xs.Add(v);if(p.Code==20||p.Code==21)ys.Add(v);}}
  if(xs.Count<2||ys.Count<2)return null;return new Box{X0=xs.Min(),Y0=ys.Min(),X1=xs.Max(),Y1=ys.Max()};}
 static List<double[]> Vertices(Entity pl){var pts=new List<double[]>();double? x=null;foreach(var p in pl.P){double v;if(!double.TryParse(p.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out v))continue;
   if(p.Code==10)x=v;else if(p.Code==20&&x!=null){pts.Add(new[]{x.Value,v});x=null;}}return pts;}
 static string Text(Entity e){var t=string.Concat(e.P.Where(p=>p.Code==1||p.Code==3).Select(p=>p.Value));t=Regex.Replace(t,@"\\[fFHWAQC][^;]*;","");return t.Replace("{","").Replace("}","").Replace("\\P"," ").Trim();}
 /* slab mark (no spaces, upper case) -> ONE WAY / TWO WAY */
 public static Dictionary<string,string> FromLayout(Dxf layout){var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);if(layout==null)return result;var all=layout.ModelEntities();
  var panels=all.Where(e=>e.Type=="HATCH"&&Layer(e).Equals("Slab",StringComparison.OrdinalIgnoreCase)).Select(HatchBox).Where(b=>b!=null&&b.Area>0).ToList();if(panels.Count==0)return result;
  var arrows=all.Where(e=>(e.Type=="LWPOLYLINE")&&Layer(e).Equals("Slab Nos",StringComparison.OrdinalIgnoreCase)).Select(Vertices).Where(v=>v.Count>=2).ToList();
  foreach(var t in all.Where(e=>(e.Type=="TEXT"||e.Type=="MTEXT")&&Layer(e).Equals("Slab Nos",StringComparison.OrdinalIgnoreCase))){string mark=Regex.Replace(Text(t),@"\s+","").ToUpperInvariant();if(!Regex.IsMatch(mark,@"^S\d+$"))continue;
   double x=t.Num(10),y=t.Num(20);var box=panels.Where(b=>b.Holds(x,y)).OrderBy(b=>b.Area).FirstOrDefault();if(box==null)continue;
   int n=arrows.Count(v=>v.All(q=>box.Holds(q[0],q[1])));string kind;
   if(n==1)kind=OneWay;else if(n>=2)kind=TwoWay;else{double w=box.X1-box.X0,h=box.Y1-box.Y0,r=Math.Max(w,h)/Math.Min(w,h);kind=r>=2-1e-9?OneWay:TwoWay;}
   if(!result.ContainsKey(mark))result[mark]=kind;}
  return result;}
 /* the marks of the schedule rows get their kind */
 public static void Apply(IEnumerable<SlabScheduleRow> rows,Dictionary<string,string> kinds){if(kinds==null||kinds.Count==0)return;foreach(var r in rows){string k;if(kinds.TryGetValue(Regex.Replace(r.Mark??"",@"\s+","").ToUpperInvariant(),out k))r.Kind=k;}}
}
}
