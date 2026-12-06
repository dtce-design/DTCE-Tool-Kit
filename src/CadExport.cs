using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.IO;using System.Linq;using System.Runtime.InteropServices;using System.Text;
namespace BeamScheduleFormatter {
/* export of a drawing to AutoCAD (owner, 6 December 2026: "dapat may export to autocad, matic na ilalagay na niya agad sa autocad na bukas na
   drawing"): a view draws through CadG, which forwards every call to the screen Graphics and, while recording, keeps each line, polyline, bar
   dot and text in drawing units. The recorded drawing goes into the open AutoCAD drawing as one block (COM, full AutoCAD only - AutoCAD LT has
   no automation) or into a DXF file. */
sealed class CadEntity {
 internal char Kind;/* L open polyline, P closed polyline, C filled dot, T text */
 internal List<double[]> Pts=new List<double[]>();internal string Layer="DTCE-DETAIL";internal double Width,Height,Angle,Radius;internal bool Dashed;internal string Text;internal int Align;/* 0 left, 1 centre, 2 right */
}
sealed class CadRecorder {
 internal readonly List<CadEntity> Items=new List<CadEntity>();internal double Scale=1;/* drawing pixels per mm */
 /* pixels to millimetres, y up, the lowest-left corner at 0,0 */
 internal List<CadEntity> Drawing(){double k=Scale>0?1/Scale:1;var outList=new List<CadEntity>();
  foreach(var e in Items){var c=new CadEntity{Kind=e.Kind,Layer=e.Layer,Width=e.Width*k,Height=e.Height*k,Angle=e.Angle,Radius=e.Radius*k,Dashed=e.Dashed,Text=e.Text,Align=e.Align};foreach(var p in e.Pts)c.Pts.Add(new[]{p[0]*k,-p[1]*k});outList.Add(c);}
  var all=outList.SelectMany(q=>q.Pts).ToList();if(all.Count==0)return outList;double x0=all.Min(p=>p[0]),y0=all.Min(p=>p[1]);
  foreach(var c in outList)foreach(var p in c.Pts){p[0]=Math.Round(p[0]-x0,2);p[1]=Math.Round(p[1]-y0,2);}return outList;}
}
/* the drawing calls of the stair views, forwarded to the screen and recorded when a recorder is given */
sealed class CadG {
 internal readonly Graphics G;internal readonly CadRecorder Rec;Matrix m=new Matrix();RectangleF? clip;
 readonly Dictionary<GraphicsState,Tuple<Matrix,RectangleF?>> saved=new Dictionary<GraphicsState,Tuple<Matrix,RectangleF?>>();
 internal CadG(Graphics g,CadRecorder rec){G=g;Rec=rec;}
 internal static readonly Color Steel=Color.FromArgb(190,40,40);
 /* layer by colour: bars red, concrete outlines dark, dimensions grey, ground brown */
 internal static string LayerOf(Color c){if(c.R>130&&c.G<90&&c.B<90)return "DTCE-REBAR";if(c.R>=100&&c.R<=160&&c.G>=80&&c.G<=145&&c.B>=50&&c.B<=130&&c.R>c.B+15)return "DTCE-GROUND";
  int lum=(c.R+c.G+c.B)/3;if(lum<70)return "DTCE-CONCRETE";return "DTCE-DIM";}
 static Color ColorOf(Brush b){var sb=b as SolidBrush;return sb!=null?sb.Color:Color.Black;}
 double[] T(float x,float y){var a=new[]{new PointF(x,y)};m.TransformPoints(a);return new double[]{a[0].X,a[0].Y};}
 double Sc(){var e=m.Elements;return Math.Sqrt(e[0]*e[0]+e[1]*e[1]);}
 void Poly(Pen p,IEnumerable<PointF> pts,bool closed){if(Rec==null)return;var e=new CadEntity{Kind=closed?'P':'L',Layer=LayerOf(p.Color),Dashed=p.DashStyle!=DashStyle.Solid};
  if(e.Layer=="DTCE-REBAR")e.Width=p.Width*Sc();foreach(var q in pts)e.Pts.Add(T(q.X,q.Y));if(e.Pts.Count>1)Rec.Items.Add(e);}
 /* a line cut to the clip rectangle (the hatch of a wall is clipped to the wall) */
 void Seg(Pen p,float x1,float y1,float x2,float y2){if(Rec==null)return;if(clip.HasValue){var r=clip.Value;double t0=0,t1=1,dx=x2-x1,dy=y2-y1;
   foreach(var pq in new[]{new[]{-dx,x1-r.Left},new[]{dx,r.Right-x1},new[]{-dy,y1-r.Top},new[]{dy,r.Bottom-y1}}){if(Math.Abs(pq[0])<1e-9){if(pq[1]<0)return;continue;}double t=pq[1]/pq[0];if(pq[0]<0){if(t>t1)return;if(t>t0)t0=t;}else{if(t<t0)return;if(t<t1)t1=t;}}
   float ax=(float)(x1+t0*dx),ay=(float)(y1+t0*dy),bx=(float)(x1+t1*dx),by=(float)(y1+t1*dy);x1=ax;y1=ay;x2=bx;y2=by;}
  Poly(p,new[]{new PointF(x1,y1),new PointF(x2,y2)},false);}
 internal SmoothingMode SmoothingMode{get{return G.SmoothingMode;}set{G.SmoothingMode=value;}}
 internal void DrawLine(Pen p,PointF a,PointF b){G.DrawLine(p,a,b);Seg(p,a.X,a.Y,b.X,b.Y);}
 internal void DrawLine(Pen p,float x1,float y1,float x2,float y2){G.DrawLine(p,x1,y1,x2,y2);Seg(p,x1,y1,x2,y2);}
 internal void DrawLines(Pen p,PointF[] pts){G.DrawLines(p,pts);Poly(p,pts,false);}
 internal void DrawPolygon(Pen p,PointF[] pts){G.DrawPolygon(p,pts);Poly(p,pts,true);}
 internal void DrawRectangle(Pen p,float x,float y,float w,float h){G.DrawRectangle(p,x,y,w,h);Poly(p,new[]{new PointF(x,y),new PointF(x+w,y),new PointF(x+w,y+h),new PointF(x,y+h)},true);}
 internal void DrawRectangle(Pen p,Rectangle r){DrawRectangle(p,r.X,r.Y,r.Width,r.Height);}
 internal void DrawEllipse(Pen p,float x,float y,float w,float h){G.DrawEllipse(p,x,y,w,h);if(Rec==null)return;var e=new CadEntity{Kind='C',Layer=LayerOf(p.Color),Radius=w/2*Sc(),Width=-1};e.Pts.Add(T(x+w/2,y+h/2));Rec.Items.Add(e);}
 internal void FillEllipse(Brush b,float x,float y,float w,float h){G.FillEllipse(b,x,y,w,h);if(Rec==null)return;var e=new CadEntity{Kind='C',Layer=LayerOf(ColorOf(b)),Radius=w/2*Sc()};e.Pts.Add(T(x+w/2,y+h/2));Rec.Items.Add(e);}
 internal void FillEllipse(Brush b,RectangleF r){FillEllipse(b,r.X,r.Y,r.Width,r.Height);}
 /* filled areas are the concrete and the label backgrounds - only dark fills (support marks, arrow heads) are kept, as outlines */
 internal void FillPolygon(Brush b,PointF[] pts){G.FillPolygon(b,pts);var c=ColorOf(b);if((c.R+c.G+c.B)/3<150)using(var p=new Pen(c))Poly(p,pts,true);}
 internal void FillRectangle(Brush b,RectangleF r){G.FillRectangle(b,r);}
 internal void FillRectangle(Brush b,float x,float y,float w,float h){G.FillRectangle(b,x,y,w,h);}
 internal GraphicsState Save(){var s=G.Save();saved[s]=Tuple.Create(m.Clone(),clip);return s;}
 internal void Restore(GraphicsState s){G.Restore(s);Tuple<Matrix,RectangleF?> t;if(saved.TryGetValue(s,out t)){m=t.Item1;clip=t.Item2;saved.Remove(s);}}
 internal void TranslateTransform(float x,float y){G.TranslateTransform(x,y);m.Translate(x,y);}
 internal void RotateTransform(float a){G.RotateTransform(a);m.Rotate(a);}
 internal void ScaleTransform(float x,float y){G.ScaleTransform(x,y);m.Scale(x,y);}
 internal void SetClip(RectangleF r){G.SetClip(r);var a=new[]{new PointF(r.Left,r.Top),new PointF(r.Right,r.Bottom)};m.TransformPoints(a);clip=RectangleF.FromLTRB(Math.Min(a[0].X,a[1].X),Math.Min(a[0].Y,a[1].Y),Math.Max(a[0].X,a[1].X),Math.Max(a[0].Y,a[1].Y));}
 internal void ResetClip(){G.ResetClip();clip=null;}
 internal SizeF MeasureString(string t,Font f){return G.MeasureString(t,f);}
 internal void DrawString(string t,Font f,Brush b,float x,float y,StringFormat fmt){G.DrawString(t,f,b,x,y,fmt);AddText(t,f.SizeInPoints,ColorOf(b),x,y,fmt!=null?fmt.Alignment:StringAlignment.Near,fmt==null||fmt.LineAlignment!=StringAlignment.Center);}
 /* a text at its anchor (vertically centred), the height the cap height of the font */
 internal void AddText(string t,float sizePt,Color c,float x,float y,StringAlignment al,bool top=false){if(Rec==null||string.IsNullOrWhiteSpace(t))return;float em=sizePt*96f/72f;
  if(top)y+=em*0.6f;var e=new CadEntity{Kind='T',Layer=LayerOf(c)=="DTCE-REBAR"?"DTCE-REBAR":"DTCE-TEXT",Text=t.Replace("\r","").Replace("\n"," "),Height=em*0.72*Sc(),Align=al==StringAlignment.Near?0:al==StringAlignment.Far?2:1};
  var el=m.Elements;e.Angle=-Math.Atan2(el[1],el[0])*180/Math.PI;e.Pts.Add(T(x,y));Rec.Items.Add(e);}
}
/* the recorded drawing into a DXF file or into the drawing open in AutoCAD */
static class CadExport {
 internal static readonly string[][] Layers={new[]{"DTCE-CONCRETE","7"},new[]{"DTCE-REBAR","1"},new[]{"DTCE-DIM","8"},new[]{"DTCE-TEXT","7"},new[]{"DTCE-GROUND","32"},new[]{"DTCE-DETAIL","7"}};
 /* AutoCAD text: Ø as %%c, ° as %%d, ± as %%p; in a DXF every other character outside ASCII as \U+XXXX */
 internal static string CadText(string t,bool dxf){var sb=new StringBuilder();foreach(char ch in t??""){if(ch=='Ø'||ch=='ø'||ch=='⌀')sb.Append("%%c");else if(ch=='°')sb.Append("%%d");else if(ch=='±')sb.Append("%%p");
   else if(ch=='≥')sb.Append(dxf?">=":"≥");else if(ch=='≤')sb.Append(dxf?"<=":"≤");else if(ch=='×')sb.Append(dxf?"x":"×");else if(ch=='\u00a0')sb.Append(' ');else if(dxf&&ch>126)sb.Append("\\U+"+((int)ch).ToString("X4",CultureInfo.InvariantCulture));else sb.Append(ch);}return sb.ToString();}
 static string N(double v){return v.ToString("0.####",CultureInfo.InvariantCulture);}
 /* AutoCAD R12 DXF (read by every CAD program): POLYLINE with width and bulge, TEXT, CIRCLE; layers with colours, DASHED line type */
 internal static string Dxf(List<CadEntity> items){var sb=new StringBuilder();Action<int,string> w=(code,v)=>{sb.Append(code).Append("\r\n").Append(v).Append("\r\n");};
  w(0,"SECTION");w(2,"HEADER");w(9,"$ACADVER");w(1,"AC1009");w(9,"$INSBASE");w(10,"0");w(20,"0");w(30,"0");w(0,"ENDSEC");
  w(0,"SECTION");w(2,"TABLES");w(0,"TABLE");w(2,"LTYPE");w(70,"2");
  w(0,"LTYPE");w(2,"CONTINUOUS");w(70,"0");w(3,"Solid line");w(72,"65");w(73,"0");w(40,"0");
  w(0,"LTYPE");w(2,"DASHED");w(70,"0");w(3,"Dashed __ __ __");w(72,"65");w(73,"2");w(40,"75");w(49,"50");w(49,"-25");w(0,"ENDTAB");
  w(0,"TABLE");w(2,"LAYER");w(70,Layers.Length.ToString(CultureInfo.InvariantCulture));
  foreach(var l in Layers){w(0,"LAYER");w(2,l[0]);w(70,"0");w(62,l[1]);w(6,"CONTINUOUS");}w(0,"ENDTAB");
  w(0,"TABLE");w(2,"STYLE");w(70,"1");w(0,"STYLE");w(2,"STANDARD");w(70,"0");w(40,"0");w(41,"0.85");w(50,"0");w(71,"0");w(42,"2.5");w(3,"txt");w(4,"");w(0,"ENDTAB");
  w(0,"ENDSEC");w(0,"SECTION");w(2,"ENTITIES");
  foreach(var e in items){
   if(e.Kind=='T'){w(0,"TEXT");w(8,e.Layer);w(10,N(e.Pts[0][0]));w(20,N(e.Pts[0][1]));w(30,"0");w(40,N(Math.Max(0.1,e.Height)));w(1,CadText(e.Text,true));if(Math.Abs(e.Angle)>0.01)w(50,N(e.Angle));w(41,"0.85");
    w(72,e.Align.ToString(CultureInfo.InvariantCulture));w(11,N(e.Pts[0][0]));w(21,N(e.Pts[0][1]));w(31,"0");w(73,"2");continue;}
   if(e.Kind=='C'){if(e.Width<0){w(0,"CIRCLE");w(8,e.Layer);w(10,N(e.Pts[0][0]));w(20,N(e.Pts[0][1]));w(30,"0");w(40,N(e.Radius));continue;}
    /* a filled dot: a closed two-arc polyline as wide as the radius (a donut with no hole) */
    double r=e.Radius,cx=e.Pts[0][0],cy=e.Pts[0][1];w(0,"POLYLINE");w(8,e.Layer);w(66,"1");w(10,"0");w(20,"0");w(30,"0");w(70,"1");w(40,N(r));w(41,N(r));
    foreach(var x in new[]{cx-r/2,cx+r/2}){w(0,"VERTEX");w(8,e.Layer);w(10,N(x));w(20,N(cy));w(30,"0");w(42,"1");}w(0,"SEQEND");w(8,e.Layer);continue;}
   w(0,"POLYLINE");w(8,e.Layer);if(e.Dashed)w(6,"DASHED");w(66,"1");w(10,"0");w(20,"0");w(30,"0");w(70,e.Kind=='P'?"1":"0");if(e.Width>0){w(40,N(e.Width));w(41,N(e.Width));}
   foreach(var p in e.Pts){w(0,"VERTEX");w(8,e.Layer);w(10,N(p[0]));w(20,N(p[1]));w(30,"0");}w(0,"SEQEND");w(8,e.Layer);}
  w(0,"ENDSEC");w(0,"EOF");return sb.ToString();}
 internal static void SaveDxf(List<CadEntity> items,string path){File.WriteAllText(path,Dxf(items),Encoding.ASCII);}
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hWnd);
 [DllImport("ole32.dll")]static extern int CoRegisterMessageFilter(IOleMessageFilter filter,out IOleMessageFilter old);
 static T Call<T>(Func<T> work){for(int i=0;;i++){try{return work();}catch(Exception e){if(!ExcelBusyFilter.IsBusy(e)||i>=40)throw;System.Threading.Thread.Sleep(250);}}}
 static void Do(Action work){Call<object>(()=>{work();return null;});}
 /* drawing units of the open drawing: millimetres of the export times this factor */
 internal static double UnitFactor(int insunits){switch(insunits){case 6:return 0.001;case 5:return 0.1;case 1:return 1/25.4;case 2:return 1/304.8;default:return 1;}}
 /* puts the drawing into the drawing open in AutoCAD as one block, at the point picked there; returns the message for the owner */
 internal static string ToAutoCad(List<CadEntity> items,string blockName){object app=AutoCadLink.Running();
  if(app==null)return "AutoCAD is not open. Open AutoCAD with a drawing, then try again - or use Save DXF.\n(AutoCAD LT cannot be reached by other programs; use Save DXF there.)";
  dynamic acad=app;IOleMessageFilter old=null;bool filter=false;
  try{try{CoRegisterMessageFilter(new ExcelBusyFilter(),out old);filter=true;}catch(Exception){}
   dynamic doc=Call<object>(()=>acad.ActiveDocument);if(doc==null)return "Open or start a drawing in AutoCAD first.";
   int units=4;try{units=Convert.ToInt32(Call<object>(()=>doc.GetVariable("INSUNITS")),CultureInfo.InvariantCulture);}catch(Exception){}double k=UnitFactor(units);
   try{Do(()=>acad.Visible=true);}catch(Exception){}
   try{long hwnd=Convert.ToInt64(Call<object>(()=>acad.HWND),CultureInfo.InvariantCulture);SetForegroundWindow(new IntPtr(hwnd));}catch(Exception){}
   dynamic layers=Call<object>(()=>doc.Layers);foreach(var l in Layers){string name=l[0];bool has=false;foreach(dynamic x in layers)if(string.Equals((string)x.Name,name,StringComparison.OrdinalIgnoreCase)){has=true;break;}
    if(!has){try{dynamic layer=Call<object>(()=>layers.Add(name));try{layer.color=int.Parse(l[1],CultureInfo.InvariantCulture);}catch(Exception){}}catch(Exception){}}}
   bool dashed=false;try{foreach(dynamic lt in doc.Linetypes)if(string.Equals((string)lt.Name,"DASHED",StringComparison.OrdinalIgnoreCase)){dashed=true;break;}
    if(!dashed){try{Do(()=>doc.Linetypes.Load("DASHED",units==4||units==6||units==5?"acadiso.lin":"acad.lin"));dashed=true;}catch(Exception){}}}catch(Exception){}
   object pt=null;try{doc.Utility.Prompt("\nDTCE Tool Kit: pick the insertion point of the "+blockName+" (lower left corner).\n");}catch(Exception){}
   try{pt=doc.Utility.GetPoint(System.Reflection.Missing.Value,"\nDTCE: insertion point (Esc = 0,0): ");}catch(Exception){pt=null;}
   double[] at=pt as double[]??new double[]{0,0,0};
   string name0=blockName.Replace(' ','-');string bname=name0;dynamic blocks=Call<object>(()=>doc.Blocks);for(int n=2;;n++){bool used=false;foreach(dynamic b in blocks)if(string.Equals((string)b.Name,bname,StringComparison.OrdinalIgnoreCase)){used=true;break;}if(!used)break;bname=name0+"-"+n.ToString(CultureInfo.InvariantCulture);}
   dynamic blk=Call<object>(()=>blocks.Add(new double[]{0,0,0},bname));int count=0;
   foreach(var e in items){dynamic ent=null;
    try{if(e.Kind=='T'){var p=new double[]{e.Pts[0][0]*k,e.Pts[0][1]*k,0};ent=Call<object>(()=>blk.AddText(CadText(e.Text,false),p,Math.Max(0.0001,e.Height*k)));
      try{ent.Alignment=e.Align==0?9:e.Align==2?11:10;ent.TextAlignmentPoint=p;}catch(Exception){}if(Math.Abs(e.Angle)>0.01)try{ent.Rotation=e.Angle*Math.PI/180;}catch(Exception){}}
     else if(e.Kind=='C'&&e.Width<0){ent=Call<object>(()=>blk.AddCircle(new double[]{e.Pts[0][0]*k,e.Pts[0][1]*k,0},e.Radius*k));}
     else if(e.Kind=='C'){double r=e.Radius*k,cx=e.Pts[0][0]*k,cy=e.Pts[0][1]*k;ent=Call<object>(()=>blk.AddLightWeightPolyline(new double[]{cx-r/2,cy,cx+r/2,cy}));
      try{ent.SetBulge(0,1.0);ent.SetBulge(1,1.0);ent.Closed=true;ent.ConstantWidth=r;}catch(Exception){}}
     else{var c=new double[e.Pts.Count*2];for(int q=0;q<e.Pts.Count;q++){c[2*q]=e.Pts[q][0]*k;c[2*q+1]=e.Pts[q][1]*k;}ent=Call<object>(()=>blk.AddLightWeightPolyline(c));
      try{if(e.Kind=='P')ent.Closed=true;if(e.Width>0)ent.ConstantWidth=e.Width*k;if(e.Dashed&&dashed)ent.Linetype="DASHED";}catch(Exception){}}
     if(ent!=null){try{ent.Layer=e.Layer;}catch(Exception){}count++;}}catch(Exception){}}
   dynamic ins=Call<object>(()=>doc.ModelSpace.InsertBlock(at,bname,1.0,1.0,1.0,0.0));try{ins.Layer="DTCE-DETAIL";}catch(Exception){}
   try{Do(()=>acad.ZoomExtents());}catch(Exception){}
   try{doc.Utility.Prompt("\nDTCE Tool Kit: "+bname+" inserted ("+count+" objects).\n");}catch(Exception){}
   return "Inserted in AutoCAD as block "+bname+" ("+count+" objects, "+(units==6?"metres":units==5?"centimetres":units==1?"inches":units==2?"feet":"millimetres")+"). Layers DTCE-CONCRETE / REBAR / DIM / TEXT / GROUND.";}
  catch(Exception ex){return "AutoCAD did not accept the drawing: "+ex.Message;}
  finally{if(filter){try{IOleMessageFilter ignored;CoRegisterMessageFilter(old,out ignored);}catch(Exception){}}}}
}
}
