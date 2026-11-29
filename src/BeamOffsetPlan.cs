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
   add(b.A,b.StartCol,b.StartColAcross);add(b.B,b.EndCol,b.EndColAcross);}return d;}
 List<OffsetBeam> Laid(){var bs=OnLevel();if(Model!=null)Fit(bs);return bs;}
 void Fit(List<OffsetBeam> bs){var js=bs.SelectMany(b=>new[]{Model.Joints[b.A],Model.Joints[b.B]}).ToList();if(js.Count==0)return;
  double minX=js.Min(j=>P1(Model,j)),maxX=js.Max(j=>P1(Model,j)),minY=js.Min(j=>P2(Model,j)),maxY=js.Max(j=>P2(Model,j));double pad=60;
  scale=(float)Math.Min((Width-2*pad)/Math.Max(1e-6,maxX-minX),(Height-2*pad-40)/Math.Max(1e-6,maxY-minY));if(scale<=0||float.IsInfinity(scale))scale=1;
  ox=(float)(Width/2-(minX+maxX)/2*scale);oy=(float)((Height-40)/2-(minY+maxY)/2*scale);}
 protected override void OnPaint(PaintEventArgs pe){var g=pe.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  if(Model==null){Hint(g,"Open the .std file: the plan of each floor level is drawn here.");return;}var bs=OnLevel();if(bs.Count==0){Hint(g,"No beams at this level.");return;}Fit(bs);
  using(var font=new Font("Segoe UI",8f))using(var bold=new Font("Segoe UI Semibold",8.5f))using(var dash=new Pen(Color.FromArgb(150,90,90,90),1){DashStyle=DashStyle.Dash}){
   /* columns */foreach(var kv in Columns(bs)){var j=Model.Joints[kv.Key];var c=S(P1(Model,j),P2(Model,j));float hx=(float)(kv.Value[0]*scale),hz=(float)(kv.Value[1]*scale);var r=new RectangleF(c.X-hx,c.Y-hz,2*hx,2*hz);
    using(var br=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(120,70,70,70),Color.FromArgb(225,225,225)))g.FillRectangle(br,r);g.DrawRectangle(Pens.DimGray,r.X,r.Y,r.Width,r.Height);}
   foreach(var b in bs){PointF n1,n2;var poly=Outline(b,out n1,out n2);bool sel=Selected.Contains(b.No);
    Color fill=b.Eccentric?Color.FromArgb(255,224,178):Color.FromArgb(207,226,243),edge=b.Eccentric?Color.FromArgb(230,120,0):Color.FromArgb(60,110,160);
    using(var br=new SolidBrush(fill))g.FillPolygon(br,poly);using(var p=new Pen(sel?Color.FromArgb(0,90,200):edge,sel?3f:1.2f))g.DrawPolygon(p,poly);
    g.DrawLine(dash,n1,n2);
    var mid=new PointF((poly[0].X+poly[2].X)/2,(poly[0].Y+poly[2].Y)/2);string t=b.No.ToString();var sz=g.MeasureString(t,bold);
    using(var bg=new SolidBrush(Color.FromArgb(220,255,255,255)))g.FillRectangle(bg,mid.X-sz.Width/2,mid.Y-sz.Height/2,sz.Width,sz.Height);g.DrawString(t,bold,sel?Brushes.MediumBlue:Brushes.Black,mid.X-sz.Width/2,mid.Y-sz.Height/2);
    if(b.Eccentric){/* arrow from the node line toward the beam: its side */var nm=new PointF((n1.X+n2.X)/2,(n1.Y+n2.Y)/2);float dx=mid.X-nm.X,dy=mid.Y-nm.Y;if(dx*dx+dy*dy>4)using(var ap=new Pen(Color.FromArgb(230,120,0),1.6f){CustomEndCap=new AdjustableArrowCap(4,4)})g.DrawLine(ap,nm,new PointF(nm.X+dx*0.8f,nm.Y+dy*0.8f));}}
   if(dragFrom.HasValue){var r=Rect(dragFrom.Value,dragTo);using(var p=new Pen(Color.FromArgb(0,90,200)){DashStyle=DashStyle.Dash})g.DrawRectangle(p,r);using(var br=new SolidBrush(Color.FromArgb(30,0,90,200)))g.FillRectangle(br,r);}
   /* axes */var o=new PointF(24,Height-70);using(var ap=new Pen(Color.Black,1.4f){CustomEndCap=new AdjustableArrowCap(4,4)}){g.DrawLine(ap,o,new PointF(o.X+40,o.Y));g.DrawLine(ap,o,new PointF(o.X,Model.ZUp?o.Y-40:o.Y+28));}
   g.DrawString("+X",font,Brushes.Black,o.X+42,o.Y-7);g.DrawString(Model.ZUp?"+Y":"+Z",font,Brushes.Black,o.X+4,Model.ZUp?o.Y-52:o.Y+22);
   /* legend */float lx=90,ly=Height-30;Action<Color,Color,string> key=(f,e,s)=>{using(var br=new SolidBrush(f))g.FillRectangle(br,lx,ly,26,12);using(var p=new Pen(e))g.DrawRectangle(p,lx,ly,26,12);g.DrawString(s,font,Brushes.Black,lx+30,ly-1);lx+=g.MeasureString(s,font).Width+48;};
   key(Color.FromArgb(207,226,243),Color.FromArgb(60,110,160),"Beam (width to scale, at its offset)");key(Color.FromArgb(255,224,178),Color.FromArgb(230,120,0),"Eccentric beam (arrow = side)");
   key(Color.FromArgb(225,225,225),Color.DimGray,"Column");g.DrawLine(dash,lx,ly+6,lx+26,ly+6);g.DrawString("STAAD node line",font,Brushes.Black,lx+30,ly-1);lx+=g.MeasureString("STAAD node line",font).Width+48;
   using(var p=new Pen(Color.FromArgb(0,90,200),3f))g.DrawRectangle(p,lx,ly,26,12);g.DrawString("Selected",font,Brushes.Black,lx+30,ly-1);}}
 void Hint(Graphics g,string t){using(var f=new Font("Segoe UI",10f))g.DrawString(t,f,Brushes.DimGray,20,20);}
 static Rectangle Rect(Point a,Point b){return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));}
 /* the beam under a point (inside its outline, or within 6 px of it) */
 internal OffsetBeam Hit(Point p){if(Model==null)return null;OffsetBeam best=null;double bd=7;foreach(var b in Laid()){PointF n1,n2;var poly=Outline(b,out n1,out n2);
   using(var gp=new GraphicsPath()){gp.AddPolygon(poly);if(gp.IsVisible(p))return b;}double d=Dist(p,new PointF((poly[0].X+poly[3].X)/2,(poly[0].Y+poly[3].Y)/2),new PointF((poly[1].X+poly[2].X)/2,(poly[1].Y+poly[2].Y)/2));if(d<bd){bd=d;best=b;}}return best;}
 static double Dist(Point p,PointF a,PointF b){double dx=b.X-a.X,dy=b.Y-a.Y,l=dx*dx+dy*dy;double t=l<1e-9?0:Math.Max(0,Math.Min(1,((p.X-a.X)*dx+(p.Y-a.Y)*dy)/l));double x=a.X+t*dx-p.X,y=a.Y+t*dy-p.Y;return Math.Sqrt(x*x+y*y);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();if(e.Button!=MouseButtons.Left)return;dragFrom=e.Location;dragTo=e.Location;}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragFrom.HasValue){dragTo=e.Location;Invalidate();}else Cursor=Hit(e.Location)!=null?Cursors.Hand:Cursors.Default;}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(!dragFrom.HasValue)return;var r=Rect(dragFrom.Value,e.Location);dragFrom=null;bool add=(ModifierKeys&(Keys.Control|Keys.Shift))!=0;
  if(r.Width<5&&r.Height<5){var b=Hit(e.Location);if(!add)Selected.Clear();if(b!=null){if(add&&Selected.Contains(b.No))Selected.Remove(b.No);else Selected.Add(b.No);}}
  else{if(!add)Selected.Clear();foreach(var b in Laid()){PointF n1,n2;var poly=Outline(b,out n1,out n2);if(poly.Any(q=>r.Contains(Point.Round(q)))||r.Contains(Point.Round(new PointF((n1.X+n2.X)/2,(n1.Y+n2.Y)/2))))Selected.Add(b.No);}}
  Invalidate();var ev=SelectionChanged;if(ev!=null)ev();}
 internal void SelectBox(Rectangle r,bool add){dragFrom=r.Location;OnMouseUpAt(new Point(r.Right,r.Bottom),add);}
 void OnMouseUpAt(Point p,bool add){var r=Rect(dragFrom.Value,p);dragFrom=null;if(!add)Selected.Clear();foreach(var b in Laid()){PointF n1,n2;var poly=Outline(b,out n1,out n2);if(poly.Any(q=>r.Contains(Point.Round(q))))Selected.Add(b.No);}var ev=SelectionChanged;if(ev!=null)ev();}
}
}
