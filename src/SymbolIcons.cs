using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;
namespace BeamScheduleFormatter {
/* One icon set drawn like Apple's SF Symbols (owner, 13 December 2026: "adjust mo lahat ng icons para tumama sa apple interface guidelines"):
   monochrome line icons on a 24 unit grid, one stroke weight (1.6), round caps and joins, rounded corners, one colour (the tint of the
   command - the accent, or white on a filled button); no second colour. folder, square.and.arrow.down, square.and.arrow.up,
   square.and.pencil, info.circle, gearshape, printer, doc.text, plus, minus, arrow.clockwise. */
static class SymbolIcons {
 /* a new bitmap each call (callers may dispose it) */
 internal static Bitmap Make(string kind,Color ink,int size){var bmp=new Bitmap(Math.Max(1,size),Math.Max(1,size));using(var g=Graphics.FromImage(bmp)){g.Clear(Color.Transparent);Draw(g,kind,new RectangleF(0,0,size,size),ink);}return bmp;}
 static GraphicsPath Round(float x,float y,float w,float h,float r){var p=new GraphicsPath();float d=2*r;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;}
 /* the open-top tray of square.and.arrow.down / up */
 static void Tray(Graphics g,Pen pen){using(var p=new GraphicsPath()){p.AddLine(8.5f,9f,7f,9f);p.AddArc(4f,9f,5f,5f,270,-90);p.AddLine(4f,11.5f,4f,18f);p.AddArc(4f,16f,5f,5f,180,-90);p.AddLine(6.5f,21f,17.5f,21f);p.AddArc(15f,16f,5f,5f,90,-90);p.AddLine(20f,18.5f,20f,11.5f);p.AddArc(15f,9f,5f,5f,0,-90);p.AddLine(17.5f,9f,15.5f,9f);g.DrawPath(pen,p);}}
 internal static void Draw(Graphics g,string kind,RectangleF r,Color ink){var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  float k=Math.Min(r.Width,r.Height)/24f;g.TranslateTransform(r.X+(r.Width-24*k)/2,r.Y+(r.Height-24*k)/2);g.ScaleTransform(k,k);
  using(var pen=new Pen(ink,k<0.8f?1.8f:1.6f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})using(var fill=new SolidBrush(ink)){
   switch(kind){
    case "open":case "folder":using(var p=new GraphicsPath()){p.AddArc(3f,5f,4f,4f,180,90);p.AddLine(5f,5f,9.2f,5f);p.AddLine(9.2f,5f,11.2f,7.5f);p.AddLine(11.2f,7.5f,19f,7.5f);p.AddArc(17f,7.5f,4f,4f,270,90);p.AddLine(21f,9.5f,21f,17.5f);p.AddArc(17f,15.5f,4f,4f,0,90);p.AddLine(19f,19.5f,5f,19.5f);p.AddArc(3f,15.5f,4f,4f,90,90);p.CloseFigure();g.DrawPath(pen,p);}g.DrawLine(pen,3f,10.5f,21f,10.5f);break;
    case "save":case "download":Tray(g,pen);g.DrawLine(pen,12f,3f,12f,15f);g.DrawLines(pen,new[]{new PointF(8.5f,11.5f),new PointF(12f,15f),new PointF(15.5f,11.5f)});break;
    case "export":Tray(g,pen);g.DrawLine(pen,12f,15f,12f,3f);g.DrawLines(pen,new[]{new PointF(8.5f,6.5f),new PointF(12f,3f),new PointF(15.5f,6.5f)});break;
    case "saveas":using(var p=new GraphicsPath()){p.AddLine(11f,4.5f,7f,4.5f);p.AddArc(3.5f,4.5f,5f,5f,270,-90);p.AddLine(3.5f,7f,3.5f,17.5f);p.AddArc(3.5f,15.5f,5f,5f,180,-90);p.AddLine(6f,20.5f,17f,20.5f);p.AddArc(14.5f,15.5f,5f,5f,90,-90);p.AddLine(19.5f,18f,19.5f,13f);g.DrawPath(pen,p);}
     g.DrawLines(pen,new[]{new PointF(10f,14.5f),new PointF(10.6f,11.6f),new PointF(18.6f,3.6f),new PointF(20.9f,5.9f),new PointF(12.9f,13.9f),new PointF(10f,14.5f)});break;
    case "info":g.DrawEllipse(pen,3f,3f,18f,18f);g.DrawLine(pen,12f,11f,12f,16.5f);g.FillEllipse(fill,10.85f,6.9f,2.3f,2.3f);break;
    case "details":case "doc":using(var p=new GraphicsPath()){p.AddLine(14f,3f,7.5f,3f);p.AddArc(5f,3f,5f,5f,270,-90);p.AddLine(5f,5.5f,5f,18.5f);p.AddArc(5f,16f,5f,5f,180,-90);p.AddLine(7.5f,21f,16.5f,21f);p.AddArc(14f,16f,5f,5f,90,-90);p.AddLine(19f,18.5f,19f,8f);p.AddLine(19f,8f,14f,3f);g.DrawPath(pen,p);}
     g.DrawLines(pen,new[]{new PointF(14f,3f),new PointF(14f,8f),new PointF(19f,8f)});g.DrawLine(pen,8.5f,12.5f,15.5f,12.5f);g.DrawLine(pen,8.5f,16.5f,13.5f,16.5f);break;
    case "print":g.DrawLines(pen,new[]{new PointF(7f,8.5f),new PointF(7f,3.5f),new PointF(17f,3.5f),new PointF(17f,8.5f)});
     using(var p=new GraphicsPath()){p.AddLine(7f,17f,5.5f,17f);p.AddArc(3f,12.5f,5f,4.5f,90,90);p.AddArc(3f,8.5f,5f,5f,180,90);p.AddArc(16f,8.5f,5f,5f,270,90);p.AddArc(16f,12.5f,5f,4.5f,0,90);p.AddLine(18.5f,17f,17f,17f);g.DrawPath(pen,p);}
     using(var p=Round(7f,13.5f,10f,7f,1.2f))g.DrawPath(pen,p);g.FillEllipse(fill,16.6f,10.6f,1.8f,1.8f);break;
    case "add":g.DrawLine(pen,12f,5f,12f,19f);g.DrawLine(pen,5f,12f,19f,12f);break;
    case "remove":g.DrawLine(pen,5f,12f,19f,12f);break;
    case "sync":g.DrawArc(pen,4.5f,4.5f,15f,15f,-60,300);g.DrawLines(pen,new[]{new PointF(15.2f,2.9f),new PointF(16.25f,6.0f),new PointF(13.1f,7.0f)});break;
    default:/* gearshape: eight rounded teeth around a ring */using(var p=new GraphicsPath()){int n=8;var pts=new List<PointF>();for(int i=0;i<n*4;i++){double a=(i/(double)(n*4))*2*Math.PI-Math.PI/2;float rr=(i%4==0||i%4==1)?9.3f:7.2f;pts.Add(new PointF(12f+(float)(Math.Cos(a+Math.PI/(n*4))*rr),12f+(float)(Math.Sin(a+Math.PI/(n*4))*rr)));}p.AddPolygon(pts.ToArray());g.DrawPath(pen,p);}
     g.DrawEllipse(pen,8.8f,8.8f,6.4f,6.4f);break;}}
  g.Restore(st);}
}
}
