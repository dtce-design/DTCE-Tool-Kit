using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Beam Offsets plan layout (owner, 29 November 2026: "yung sa beam offsets mas okay if naka diagram or naka layout masmadaling tignan"): one floor
   level at a time, columns and beams to scale at their offset positions (beam width, rigid ends trimmed at the column faces, eccentric beams moved to
   their side), the STAAD node line dashed, member numbers; click a beam to select it, Ctrl+click to add, drag a box to select many - the selection is
   the same as the Beams table, so the buttons above work on it. */
sealed class BeamOffsetPlan:Control {
 internal StaadModel Model;internal List<OffsetBeam> Beams=new List<OffsetBeam>();internal double Level=double.NaN;
 internal readonly HashSet<int> Selected=new HashSet<int>();internal event Action SelectionChanged;
 Point? dragFrom;Point dragTo;float scale=1,ox,oy;
 /* zoom and pan (owner, 29 November 2026: "para makita ko sana if tama ang offset"): wheel zooms at the cursor, right / middle drag pans, Fit resets */
 internal float Zoom=1;float panX,panY;Point? panFrom;Point panStart;int panMoved;/* a right click without dragging opens the side menu (owner, 5 December 2026: "hirap abutin sa taas after magselect") */internal event Action<Point> RightClicked;readonly ToolTip tip=new ToolTip{InitialDelay=300,ReshowDelay=100,AutoPopDelay=20000};int tipBeam=-1;
 internal void FitAll(){Zoom=1;panX=panY=0;Invalidate();}
 public BeamOffsetPlan(){DoubleBuffered=true;BackColor=Color.White;ResizeRedraw=true;}
 internal static double P1(StaadModel m,StaadJoint j){return j.X;}
 internal static double P2(StaadModel m,StaadJoint j){return m.ZUp?-j.Y:j.Z;}/* STAAD top view: +X right, +Z down */
 static double OffP2(StaadModel m,double[] v){return m.ZUp?-v[1]:v[2];}
 internal List<OffsetBeam> OnLevel(){return Model==null?new List<OffsetBeam>():Beams.Where(b=>Math.Abs(b.Level-Level)<1e-3&&Model.Joints.ContainsKey(b.A)&&Model.Joints.ContainsKey(b.B)).ToList();}
 /* the plan corners of a beam at its offset position, and its node line */
 internal PointF[] Outline(OffsetBeam b,out PointF n1,out PointF n2){var a=Model.Joints[b.A];var e=Model.Joints[b.B];
  double x1=P1(Model,a)+b.Start[0],y1=P2(Model,a)+OffP2(Model,b.Start),x2=P1(Model,e)+b.End[0],y2=P2(Model,e)+OffP2(Model,b.End);
  double dx=x2-x1,dy=y2-y1,l=Math.Sqrt(dx*dx+dy*dy);if(l<1e-9)l=1;double w=(b.HasSection?b.Zd:0.2*Math.Max(1e-3,ScaleUnit()))/2,nx=-dy/l*w,ny=dx/l*w;
  n1=S(P1(Model,a),P2(Model,a));n2=S(P1(Model,e),P2(Model,e));
  return new[]{S(x1+nx,y1+ny),S(x2+nx,y2+ny),S(x2-nx,y2-ny),S(x1-nx,y1-ny)};}
 double ScaleUnit(){return 1/Math.Max(1e-9,Model.ToMetre);}
 PointF S(double x,double y){return new PointF((float)(ox+x*scale),(float)(oy+y*scale));}
 /* columns at the joints of this level: half sizes along X and along the second plan axis */
 Dictionary<int,double[]> Columns(List<OffsetBeam> bs){var d=new Dictionary<int,double[]>();
  foreach(var b in bs){var a=Model.Joints[b.A];var e=Model.Joints[b.B];double ux=Math.Abs((P1(Model,e)-P1(Model,a))/b.Length),uz=Math.Abs((P2(Model,e)-P2(Model,a))/b.Length);
   Action<int,double,double> add=(j,along,across)=>{if(along<=0)return;double hx=ux*along+uz*across,hz=uz*along+ux*across;double[] o;if(d.TryGetValue(j,out o)){o[0]=Math.Max(o[0],hx);o[1]=Math.Max(o[1],hz);}else d[j]=new[]{hx,hz};};
   add(b.A,b.StartCol,b.StartColAcross);add(b.B,b.EndCol,b.EndColAcross);}
  /* every column of the level is drawn, also one whose size was not read (dashed, 0.30 m) */
  var js=new HashSet<int>(bs.SelectMany(b=>new[]{b.A,b.B}));double h=0.15/Math.Max(1e-9,Model.ToMetre);
  foreach(var mem in Model.Members.Values){StaadJoint a,c;if(!Model.Joints.TryGetValue(mem.A,out a)||!Model.Joints.TryGetValue(mem.B,out c))continue;
   if(Math.Abs(P1(Model,a)-P1(Model,c))>1e-6||Math.Abs(P2(Model,a)-P2(Model,c))>1e-6||Math.Abs(Model.H(a)-Model.H(c))<1e-6)continue;
   foreach(var j in new[]{mem.A,mem.B})if(js.Contains(j)&&!d.ContainsKey(j))d[j]=new[]{h,h,1};}
  return d;}
 List<OffsetBeam> Laid(){var bs=OnLevel();if(Model!=null)Fit(bs);return bs;}
 void Fit(List<OffsetBeam> bs){var js=bs.SelectMany(b=>new[]{Model.Joints[b.A],Model.Joints[b.B]}).ToList();if(js.Count==0)return;
  double minX=js.Min(j=>P1(Model,j)),maxX=js.Max(j=>P1(Model,j)),minY=js.Min(j=>P2(Model,j)),maxY=js.Max(j=>P2(Model,j));double pad=60;
  scale=(float)Math.Min((Width-2*pad)/Math.Max(1e-6,maxX-minX),(Height-2*pad-40)/Math.Max(1e-6,maxY-minY));if(scale<=0||float.IsInfinity(scale))scale=1;
  ox=(float)(Width/2-(minX+maxX)/2*scale);oy=(float)((Height-40)/2-(minY+maxY)/2*scale);
  float cx=Width/2f,cy=(Height-40)/2f;scale*=Zoom;ox=cx+(ox-cx)*Zoom+panX;oy=cy+(oy-cy)*Zoom+panY;}
 protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);if(Model==null)return;Laid();float wx=(e.X-ox)/scale,wy=(e.Y-oy)/scale;
  float z=Math.Max(1f,Math.Min(400f,Zoom*(e.Delta>0?1.25f:0.8f)));if(z==Zoom)return;Zoom=z;panX=panY=0;Laid();panX=e.X-(ox+wx*scale);panY=e.Y-(oy+wy*scale);Invalidate();}
 protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);if(e.Button==MouseButtons.Left&&Hit(e.Location)==null)FitAll();}
 protected override void OnPaint(PaintEventArgs pe){var g=pe.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  if(Model==null){Hint(g,"Open the .std file: the plan of each floor level is drawn here.");return;}var bs=OnLevel();if(bs.Count==0){Hint(g,"No beams at this level.");return;}Fit(bs);
  using(var font=ReportPaperScope.MakeFont(8f))using(var bold=new Font("Segoe UI Semibold",8.5f))using(var dash=new Pen(Color.FromArgb(150,90,90,90),1){DashStyle=DashStyle.Dash}){
   /* columns */foreach(var kv in Columns(bs)){var j=Model.Joints[kv.Key];var c=S(P1(Model,j),P2(Model,j));float hx=(float)(kv.Value[0]*scale),hz=(float)(kv.Value[1]*scale);var r=new RectangleF(c.X-hx,c.Y-hz,2*hx,2*hz);
    bool unknown=kv.Value.Length>2;if(r.Width<6){r.Inflate((6-r.Width)/2,(6-r.Height)/2);}
    using(var br=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(120,70,70,70),unknown?Color.White:Color.FromArgb(225,225,225)))g.FillRectangle(br,r);
    using(var cp=new Pen(unknown?Color.Firebrick:Color.DimGray,unknown?1.2f:1f){DashStyle=unknown?DashStyle.Dash:DashStyle.Solid})g.DrawRectangle(cp,r.X,r.Y,r.Width,r.Height);}
   foreach(var b in bs){PointF n1,n2;var poly=Outline(b,out n1,out n2);bool sel=Selected.Contains(b.No);
    Color fill=b.Eccentric?Color.FromArgb(255,224,178):Color.FromArgb(207,226,243),edge=b.Eccentric?Color.FromArgb(230,120,0):Color.FromArgb(60,110,160);
    using(var br=new SolidBrush(fill))g.FillPolygon(br,poly);using(var p=new Pen(sel?Color.FromArgb(0,90,200):edge,sel?3f:1.2f))g.DrawPolygon(p,poly);
    g.DrawLine(dash,n1,n2);
    var mid=new PointF((poly[0].X+poly[2].X)/2,(poly[0].Y+poly[2].Y)/2);string t=b.No.ToString();var sz=g.MeasureString(t,bold);
    /* no number on a beam too short for it (they overlapped on short stair / landing beams); selecting it still shows it in the Beams table */
    float len=(float)Math.Sqrt(Math.Pow(n2.X-n1.X,2)+Math.Pow(n2.Y-n1.Y,2));bool horiz=Math.Abs(n2.X-n1.X)>=Math.Abs(n2.Y-n1.Y);if((horiz?sz.Width:sz.Height)+6<=len||sel){
    using(var bg=new SolidBrush(Color.FromArgb(220,255,255,255)))g.FillRectangle(bg,mid.X-sz.Width/2,mid.Y-sz.Height/2,sz.Width,sz.Height);g.DrawString(t,bold,sel?Brushes.MediumBlue:Brushes.Black,mid.X-sz.Width/2,mid.Y-sz.Height/2);}
    if(b.Sx!=0||b.Sz!=0){/* arrow from the node line along the sideways shift actually applied (at least 14 px long to be seen) */var nm=new PointF((n1.X+n2.X)/2,(n1.Y+n2.Y)/2);float dx=(float)(b.Sx*scale),dy=(float)((Model.ZUp?-b.Sz:b.Sz)*scale);float l=(float)Math.Sqrt(dx*dx+dy*dy);if(l>1e-6){float k=Math.Max(1f,14f/l);
     using(var ap=new Pen(Color.FromArgb(230,120,0),1.6f){CustomEndCap=new AdjustableArrowCap(4,4)})g.DrawLine(ap,nm,new PointF(nm.X+dx*k,nm.Y+dy*k));}}}
   if(dragFrom.HasValue){var r=Rect(dragFrom.Value,dragTo);using(var p=new Pen(Color.FromArgb(0,90,200)){DashStyle=DashStyle.Dash})g.DrawRectangle(p,r);using(var br=new SolidBrush(Color.FromArgb(30,0,90,200)))g.FillRectangle(br,r);}
   /* axes */var o=new PointF(24,Height-70);using(var ap=new Pen(Color.Black,1.4f){CustomEndCap=new AdjustableArrowCap(4,4)}){g.DrawLine(ap,o,new PointF(o.X+40,o.Y));g.DrawLine(ap,o,new PointF(o.X,Model.ZUp?o.Y-40:o.Y+28));}
   g.DrawString("+X",font,Brushes.Black,o.X+42,o.Y-7);g.DrawString(Model.ZUp?"+Y":"+Z",font,Brushes.Black,o.X+4,Model.ZUp?o.Y-52:o.Y+22);
   /* legend */float lx=90,ly=Height-30;Action<Color,Color,string> key=(f,e,s)=>{using(var br=new SolidBrush(f))g.FillRectangle(br,lx,ly,26,12);using(var p=new Pen(e))g.DrawRectangle(p,lx,ly,26,12);g.DrawString(s,font,Brushes.Black,lx+30,ly-1);lx+=g.MeasureString(s,font).Width+48;};
   key(Color.FromArgb(207,226,243),Color.FromArgb(60,110,160),"Beam (width to scale, at its offset)");key(Color.FromArgb(255,224,178),Color.FromArgb(230,120,0),"Eccentric beam (arrow = side)");
   key(Color.FromArgb(225,225,225),Color.DimGray,"Column");key(Color.White,Color.Firebrick,"Column, size not read (no PRIS)");/* scale bar */{double unit=Model.ToMetre;double target=120/scale*unit;double[] nice={0.05,0.1,0.2,0.25,0.5,1,2,5,10,20,50};double m=nice.LastOrDefault(v=>v<=target);if(m<=0)m=nice[0];float px=(float)(m/unit*scale);float sx=Width-px-30,sy=Height-34;
   g.DrawLine(Pens.Black,sx,sy,sx+px,sy);g.DrawLine(Pens.Black,sx,sy-4,sx,sy+4);g.DrawLine(Pens.Black,sx+px,sy-4,sx+px,sy+4);string ms=(m<1?(m*1000).ToString("0")+" mm":m.ToString("0.##")+" m");var mz=g.MeasureString(ms,font);g.DrawString(ms,font,Brushes.Black,sx+px/2-mz.Width/2,sy-16);}
   g.DrawString("Wheel: zoom   Right-drag: pan   Double-click: fit   Hover a beam: its offsets",font,Brushes.DimGray,90,ly-20);g.DrawLine(dash,lx,ly+6,lx+26,ly+6);g.DrawString("STAAD node line",font,Brushes.Black,lx+30,ly-1);lx+=g.MeasureString("STAAD node line",font).Width+48;
   using(var p=new Pen(Color.FromArgb(0,90,200),3f))g.DrawRectangle(p,lx,ly,26,12);g.DrawString("Selected",font,Brushes.Black,lx+30,ly-1);}}
 void Hint(Graphics g,string t){using(var f=ReportPaperScope.MakeFont(10f))g.DrawString(t,f,Brushes.DimGray,20,20);}
 static Rectangle Rect(Point a,Point b){return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));}
 /* the beam under a point (inside its outline, or within 6 px of it) */
 internal OffsetBeam Hit(Point p){if(Model==null)return null;OffsetBeam best=null;double bd=7;foreach(var b in Laid()){PointF n1,n2;var poly=Outline(b,out n1,out n2);
   using(var gp=new GraphicsPath()){gp.AddPolygon(poly);if(gp.IsVisible(p))return b;}double d=Dist(p,new PointF((poly[0].X+poly[3].X)/2,(poly[0].Y+poly[3].Y)/2),new PointF((poly[1].X+poly[2].X)/2,(poly[1].Y+poly[2].Y)/2));if(d<bd){bd=d;best=b;}}return best;}
 static double Dist(Point p,PointF a,PointF b){double dx=b.X-a.X,dy=b.Y-a.Y,l=dx*dx+dy*dy;double t=l<1e-9?0:Math.Max(0,Math.Min(1,((p.X-a.X)*dx+(p.Y-a.Y)*dy)/l));double x=a.X+t*dx-p.X,y=a.Y+t*dy-p.Y;return Math.Sqrt(x*x+y*y);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();if(e.Button==MouseButtons.Right||e.Button==MouseButtons.Middle){panFrom=e.Location;panStart=e.Location;panMoved=0;Cursor=Cursors.SizeAll;return;}if(e.Button!=MouseButtons.Left)return;dragFrom=e.Location;dragTo=e.Location;}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(panFrom.HasValue){panMoved=Math.Max(panMoved,Math.Abs(e.X-panStart.X)+Math.Abs(e.Y-panStart.Y));panX+=e.X-panFrom.Value.X;panY+=e.Y-panFrom.Value.Y;panFrom=e.Location;Invalidate();return;}
  if(dragFrom.HasValue){dragTo=e.Location;Invalidate();return;}var b=Hit(e.Location);Cursor=b!=null?Cursors.Hand:Cursors.Default;
  /* the offsets of the beam under the cursor */int no=b==null?-1:b.No;if(no!=tipBeam){tipBeam=no;tip.SetToolTip(this,b==null?"":TipText(b));}}
 internal string TipText(OffsetBeam b){Func<double[],string> f=v=>BeamOffsets.F(v[0])+"  "+BeamOffsets.F(v[1])+"  "+BeamOffsets.F(v[2]);
  return "Beam "+b.No+" ("+b.A+" → "+b.B+")"+(b.HasSection?", b × h "+BeamOffsets.F(b.Zd)+" × "+BeamOffsets.F(b.Yd):"")+"\nSTART offset x y z:  "+f(b.Start)+"\nEND offset x y z:  "+f(b.End)+(b.Note.Length>0?"\n"+b.Note:"");}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(panFrom.HasValue&&(e.Button==MouseButtons.Right||e.Button==MouseButtons.Middle)){panFrom=null;Cursor=Cursors.Default;if(e.Button==MouseButtons.Right&&panMoved<5){var rc=RightClicked;if(rc!=null)rc(e.Location);}return;}if(!dragFrom.HasValue)return;var r=Rect(dragFrom.Value,e.Location);dragFrom=null;bool add=(ModifierKeys&(Keys.Control|Keys.Shift))!=0;
  if(r.Width<5&&r.Height<5){var b=Hit(e.Location);if(!add)Selected.Clear();if(b!=null){if(add&&Selected.Contains(b.No))Selected.Remove(b.No);else Selected.Add(b.No);}}
  else{if(!add)Selected.Clear();foreach(var b in Laid()){PointF n1,n2;var poly=Outline(b,out n1,out n2);if(Covered(r,poly,n1,n2))Selected.Add(b.No);}}
  Invalidate();var ev=SelectionChanged;if(ev!=null)ev();}
 /* a window selects only the members it covers whole (owner, 30 November 2026: "yung mga member na nacover lang ng window yung lang ang
    maseselect, tapos kapag press ng cntrl e mag add sa selection") - Ctrl (or Shift) adds to the selection */
 static bool Covered(Rectangle r,PointF[] poly,PointF n1,PointF n2){var rf=new RectangleF(r.X-1,r.Y-1,r.Width+2,r.Height+2);return rf.Contains(n1)&&rf.Contains(n2)&&poly.All(q=>rf.Contains(q));}
 internal void SelectBox(Rectangle r,bool add){dragFrom=r.Location;OnMouseUpAt(new Point(r.Right,r.Bottom),add);}
 void OnMouseUpAt(Point p,bool add){var r=Rect(dragFrom.Value,p);dragFrom=null;if(!add)Selected.Clear();foreach(var b in Laid()){PointF n1,n2;var poly=Outline(b,out n1,out n2);if(Covered(r,poly,n1,n2))Selected.Add(b.No);}var ev=SelectionChanged;if(ev!=null)ev();}
}
}
