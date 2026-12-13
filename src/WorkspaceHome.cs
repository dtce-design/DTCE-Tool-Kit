using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Collections.Generic;using System.IO;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* The Workspaces home as in the iOS mock-up 01 (owner, 11 December 2026: "Gayahin yung mockup to the dot"): an inset grouped list per
   kind of work (ESTIMATE, DESIGN, DRAWINGS, ACCESS), each row a coloured icon square, the name, one muted line and a chevron. */
sealed class HomeItem {public string Title,Sub,Glyph;public Color Tint;public Action Open;public Func<string> Value;}
sealed class WorkspaceList:Control {
 public readonly List<HomeItem> Items=new List<HomeItem>();int hover=-1,focus=0;
 internal static int RowH{get{return DisplayScale.Px(54);}}
 Font title,sub;Font TitleFont{get{return title??(title=UiScale.Regular(UiScale.Body+1));}}Font SubFont{get{return sub??(sub=UiScale.Regular(UiScale.Small));}}
 public WorkspaceList(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);Cursor=Cursors.Hand;TabStop=true;}
 internal int Needed{get{return Math.Max(1,Items.Count)*RowH;}}
 int At(int y){int i=y/RowH;return i>=0&&i<Items.Count?i:-1;}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);int i=At(e.Y);if(i!=hover){hover=i;Invalidate();}}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
 protected override void OnMouseClick(MouseEventArgs e){base.OnMouseClick(e);int i=At(e.Y);if(i>=0&&e.Button==MouseButtons.Left){focus=i;Focus();Items[i].Open();}}
 protected override bool IsInputKey(Keys k){return k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(Items.Count==0)return;if(e.KeyCode==Keys.Down){focus=Math.Min(Items.Count-1,focus+1);Invalidate();}else if(e.KeyCode==Keys.Up){focus=Math.Max(0,focus-1);Invalidate();}else if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space)Items[focus].Open();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 internal void Refresh2(){Invalidate();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;var pal=DesktopAppearance.Palette;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent==null?pal.Background:Parent.BackColor);
  using(var card=ModernUi.Rounded(new RectangleF(0,0,Width-1,Height-1),DisplayScale.Px(12))){using(var b=new SolidBrush(pal.Surface))g.FillPath(b,card);g.SetClip(card);
   int h=RowH,ix=DisplayScale.Px(16),isz=DisplayScale.Px(30),tx=ix+isz+DisplayScale.Px(14);
   for(int i=0;i<Items.Count;i++){var it=Items[i];int y=i*h;
    if(i==hover)using(var b=new SolidBrush(pal.Dark?Color.FromArgb(44,44,46):Color.FromArgb(242,242,247)))g.FillRectangle(b,0,y,Width,h);
    var icon=new Rectangle(ix,y+(h-isz)/2,isz,isz);using(var p=ModernUi.Rounded(icon,DisplayScale.Px(7)))using(var b=new SolidBrush(it.Tint))g.FillPath(b,p);Glyph(g,it.Glyph,icon);
    string val=it.Value==null?"":it.Value()??"";int chev=Width-DisplayScale.Px(24),vw=val.Length==0?0:TextRenderer.MeasureText(g,val,TitleFont).Width;int room=chev-tx-DisplayScale.Px(12)-(vw>0?vw+DisplayScale.Px(8):0);
    int th=TitleFont.Height,sh=SubFont.Height,top=y+(h-th-sh-DisplayScale.Px(1))/2;const TextFormatFlags F=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.Left|TextFormatFlags.NoPadding;
    TextRenderer.DrawText(g,it.Title,TitleFont,new Rectangle(tx,top,Math.Max(1,room),th),pal.Ink,F);
    TextRenderer.DrawText(g,it.Sub??"",SubFont,new Rectangle(tx,top+th+DisplayScale.Px(1),Math.Max(1,room),sh),pal.Muted,F);
    if(vw>0)TextRenderer.DrawText(g,val,TitleFont,new Rectangle(chev-DisplayScale.Px(10)-vw,y,vw+2,h),pal.Muted,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    using(var pen=new Pen(pal.Dark?Color.FromArgb(99,99,102):Color.FromArgb(196,196,199),DisplayScale.Px(1.6f)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){float cx=chev+DisplayScale.Px(4),cy=y+h/2f,s=DisplayScale.Px(4.5f);g.DrawLines(pen,new[]{new PointF(cx-s/2,cy-s),new PointF(cx+s/2,cy),new PointF(cx-s/2,cy+s)});}
    if(i<Items.Count-1)using(var pen=new Pen(pal.Line))g.DrawLine(pen,tx,y+h-1,Width,y+h-1);
    if(Focused&&i==focus)using(var p=ModernUi.Rounded(new RectangleF(2,y+2,Width-5,h-5),DisplayScale.Px(10)))using(var pen=new Pen(pal.Accent,2))g.DrawPath(pen,p);}
   g.ResetClip();}}
 /* white line glyphs on the coloured squares */
 internal static void Glyph(Graphics g,string kind,Rectangle r){var st=g.Save();g.TranslateTransform(r.X,r.Y);float k=r.Width/30f;g.ScaleTransform(k,k);
  using(var pen=new Pen(Color.White,1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})using(var dot=new SolidBrush(Color.White)){
   switch(kind){
    case "grid":foreach(var p in new[]{new PointF(8,8),new PointF(16.5f,8),new PointF(8,16.5f),new PointF(16.5f,16.5f)})using(var q=ModernUi.Rounded(new RectangleF(p.X,p.Y,5.5f,5.5f),1.5f))g.DrawPath(pen,q);break;
    case "calc":using(var q=ModernUi.Rounded(new RectangleF(9.5f,6.5f,11,17),2))g.DrawPath(pen,q);g.DrawLine(pen,12,10.5f,18,10.5f);for(int a=0;a<3;a++)for(int b=0;b<2;b++)g.FillEllipse(dot,12.2f+b*4.6f-0.9f,14.5f+a*3f-0.9f,1.8f,1.8f);break;
    case "lines":g.DrawLine(pen,8,10,22,10);g.DrawLine(pen,8,15,22,15);g.DrawLine(pen,8,20,17,20);break;
    case "ruler":g.TranslateTransform(15,15);g.RotateTransform(-45);using(var q=ModernUi.Rounded(new RectangleF(-9,-3.5f,18,7),1.5f))g.DrawPath(pen,q);for(int a=-1;a<=1;a++)g.DrawLine(pen,a*4.5f,-3.5f,a*4.5f,-0.5f);break;
    case "cube":g.DrawPolygon(pen,new[]{new PointF(15,6.5f),new PointF(22.5f,10.5f),new PointF(22.5f,19.5f),new PointF(15,23.5f),new PointF(7.5f,19.5f),new PointF(7.5f,10.5f)});g.DrawLines(pen,new[]{new PointF(7.5f,10.5f),new PointF(15,14.5f),new PointF(22.5f,10.5f)});g.DrawLine(pen,15,14.5f,15,23.5f);break;
    case "chart":g.DrawLine(pen,8,22,22,22);g.DrawLine(pen,10.5f,19,10.5f,13);g.DrawLine(pen,15,19,15,8.5f);g.DrawLine(pen,19.5f,19,19.5f,15);break;
    case "doc":g.DrawPolygon(pen,new[]{new PointF(9.5f,6.5f),new PointF(17,6.5f),new PointF(21,10.5f),new PointF(21,23.5f),new PointF(9.5f,23.5f)});g.DrawLine(pen,12.5f,15,18,15);g.DrawLine(pen,12.5f,19,18,19);break;
    case "key":g.DrawEllipse(pen,7.5f,14,7,7);g.DrawLine(pen,13.5f,15,22,6.5f);g.DrawLine(pen,19,9.5f,21.5f,12);break;
    default:g.DrawEllipse(pen,8,8,14,14);break;}}
  g.Restore(st);}
}
/* the open project: indigo icon, title, location · FY · file, and a Saved / Unsaved badge */
sealed class ProjectCard:Control {
 Font title,sub,badge;
 public ProjectCard(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);}
 internal static int Tall{get{return DisplayScale.Px(72);}}
 string last="";
 internal void Poll(){string k=State();if(k!=last){last=k;Invalidate();}}
 static string State(){try{var p=ProjectInfoStore.Read();return p.Name+"|"+p.Location+"|"+p.FiscalYear+"|"+ProjectPackage.CurrentPath+"|"+ProjectPackage.HasFileQuiet+"|"+ProjectSave.AnyDirty();}catch(Exception){return "";}}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;var pal=DesktopAppearance.Palette;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent==null?pal.Background:Parent.BackColor);
  if(title==null){title=UiScale.Semibold(UiScale.Body+2,FontStyle.Bold);sub=UiScale.Regular(UiScale.Small);badge=UiScale.Semibold(UiScale.Small);}
  using(var card=ModernUi.Rounded(new RectangleF(0,0,Width-1,Height-1),DisplayScale.Px(14)))using(var b=new SolidBrush(pal.Surface))g.FillPath(b,card);
  int pad=DisplayScale.Px(14),isz=Height-2*pad;var icon=new Rectangle(pad,pad,isz,isz);using(var p=ModernUi.Rounded(icon,DisplayScale.Px(10)))using(var b=new SolidBrush(pal.Dark?Color.FromArgb(94,92,230):Color.FromArgb(88,86,214)))g.FillPath(b,p);
  WorkspaceList.Glyph(g,"doc",Rectangle.Inflate(icon,-isz/6,-isz/6));
  ProjectInformation info;try{info=ProjectInfoStore.Read();}catch(Exception){info=new ProjectInformation();}
  string path=ProjectPackage.CurrentPath;bool file=path!=null&&ProjectPackage.HasFileQuiet,dirty=ProjectSave.AnyDirty();
  string name=info.Name.Replace("\n"," ").Trim();var parts=new List<string>();
  if(name==""&&!file){name=dirty?"New project":"No project open";parts.Add(dirty?"Save project asks the project details and where to save":"Open a project file, or start in any workspace");}
  else{if(name=="")name="Project";if(info.Location.Trim()!="")parts.Add(info.Location.Replace("\n"," ").Trim());if(info.FiscalYear.Trim()!="")parts.Add("FY "+info.FiscalYear.Trim());parts.Add(file?path:"not saved yet");}
  string chip;Color chipInk,chipBack;
  if(file&&!dirty){DateTime t;try{t=File.GetLastWriteTime(path);}catch(Exception){t=DateTime.Now;}chip="Saved "+t.ToString(t.Date==DateTime.Today?"HH:mm":"d MMM HH:mm");chipInk=pal.Dark?Color.FromArgb(48,209,88):Color.FromArgb(36,138,61);chipBack=pal.Dark?Color.FromArgb(22,58,32):Color.FromArgb(224,245,229);}
  else if(dirty){chip=file?"Unsaved changes":"Not saved yet";chipInk=pal.Dark?Color.FromArgb(255,159,10):Color.FromArgb(201,106,0);chipBack=pal.Dark?Color.FromArgb(66,44,10):Color.FromArgb(253,239,219);}
  else{chip="";chipInk=chipBack=pal.Muted;}
  int cw=0;if(chip!=""){var cs=TextRenderer.MeasureText(g,chip,badge);cw=cs.Width+DisplayScale.Px(16);int chH=cs.Height+DisplayScale.Px(6);var cr=new RectangleF(Width-pad-DisplayScale.Px(4)-cw,(Height-chH)/2f,cw,chH);using(var p=ModernUi.Rounded(cr,chH/2f))using(var b=new SolidBrush(chipBack))g.FillPath(b,p);TextRenderer.DrawText(g,chip,badge,Rectangle.Round(cr),chipInk,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);}
  int tx=icon.Right+DisplayScale.Px(14),room=Math.Max(1,Width-tx-pad-cw-DisplayScale.Px(16));int th=title.Height,sh=sub.Height,top=(Height-th-sh-DisplayScale.Px(2))/2;
  const TextFormatFlags F=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.Left|TextFormatFlags.NoPadding;
  TextRenderer.DrawText(g,name,title,new Rectangle(tx,top,room,th),pal.Ink,F);TextRenderer.DrawText(g,string.Join("  ·  ",parts),sub,new Rectangle(tx,top+th+DisplayScale.Px(2),room,sh),pal.Muted,F|TextFormatFlags.PathEllipsis);}
}
/* the grey section caption above a list: 13 px uppercase muted, 16 px in */
sealed class ListCaption:Control {
 /* drawn by itself on the page colour (owner, 13 December 2026, dark mode screenshot: "dark mdoe yan?"): the theme pass gave the Label a white
    back colour, so the captions were white bands in dark mode; the caption now paints the current palette background and the muted text */
 public ListCaption(string text){Text=text.ToUpperInvariant();SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);Font=UiScale.Regular(UiScale.Small);}
 protected override void OnPaint(PaintEventArgs e){var pal=DesktopAppearance.Palette;e.Graphics.Clear(pal.Background);
  TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(DisplayScale.Px(16),0,Math.Max(1,Width-DisplayScale.Px(16)),Math.Max(1,Height-DisplayScale.Px(5))),pal.Muted,pal.Background,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.Bottom|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);}
 internal static int Tall{get{return DisplayScale.Px(30);}}
}
/* the footer: data folder at the left, version and developer at the right, a hairline above */
sealed class HomeFooter:Control {
 public HomeFooter(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);}
 Font f;string left="Documents\\DTCE Tool Kit",right0;
 /* the window status bar (mock-ups 02 / 07): status at the left, version at the right */
 internal string LeftText{get{return left;}set{if(value==left)return;left=value??"";Invalidate();}}
 internal string RightText{get{return right0;}set{right0=value;Invalidate();}}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;var pal=DesktopAppearance.Palette;g.Clear(pal.Background);if(f==null)f=UiScale.Regular(UiScale.Small);
  using(var pen=new Pen(pal.Line))g.DrawLine(pen,0,0,Width,0);int pad=DisplayScale.Px(24);const TextFormatFlags F=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding;
  string right=right0??"v"+Engine.Version+"  ·  Developed by Engr. Daryl O. Tomaneng";int rw=TextRenderer.MeasureText(g,right,f).Width;
  TextRenderer.DrawText(g,left,f,new Rectangle(pad,1,Math.Max(1,Width-2*pad-rw-DisplayScale.Px(16)),Height-1),pal.Muted,F|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);
  TextRenderer.DrawText(g,right,f,new Rectangle(Width-pad-rw,1,rw+2,Height-1),pal.Muted,F|TextFormatFlags.Left);}
}
/* inset grouped lists for inputs (mock-up 07: SECTION / GEOMETRY / LOADS): white rounded groups on the grey page, the label at the left, the value
   at the right without a box (blue ring while typing), hairlines between the rows inset 16 px, the group caption grey and upper case */
static class InsetList {
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control,object> marked=new System.Runtime.CompilerServices.ConditionalWeakTable<Control,object>();
 internal static void Mark(Control c){object o;if(c!=null&&!marked.TryGetValue(c,out o))marked.Add(c,new object());var tb=c as TextBox;if(tb!=null&&!tb.Multiline)tb.TextAlign=HorizontalAlignment.Right;}
 internal static bool Marked(Control c){object o;return c!=null&&marked.TryGetValue(c,out o);}
 internal static int Inset{get{return DisplayScale.Px(16);}}
 internal static void Caption(Label l,bool first){l.Text=(l.Text??"").ToUpperInvariant();l.Font=UiScale.Regular(UiScale.Small);l.ForeColor=DesktopAppearance.Palette.Muted;l.Tag=l.Tag??"inset-heading";l.Margin=new Padding(Inset,first?DisplayScale.Px(4):DisplayScale.Px(20),0,DisplayScale.Px(6));}
 /* a two-column form (label | input, headings spanning both): rows between headings are one rounded group */
 internal static void Table(TableLayoutPanel form,Func<Control,bool> heading){form.BackColor=DesktopAppearance.Palette.Background;form.Padding=new Padding(0,0,0,DisplayScale.Px(8));
  bool first=true;foreach(Control c in form.Controls){if(heading(c)){Caption((Label)c,first);first=false;continue;}first=false;int col=form.GetPositionFromControl(c).Column,span=form.GetColumnSpan(c);/* auto-placed controls have GetColumn -1 */var m=c.Margin;
   int left=col==0?Inset:0,right=col+span>=form.ColumnCount?Inset:DisplayScale.Px(8);c.Margin=new Padding(left,m.Top,right,m.Bottom);
   if(c is Label)c.BackColor=Color.Transparent;else if(c is CheckBox||c is Button||c is Panel)c.BackColor=DesktopAppearance.Palette.Surface;else Mark(c);}
  form.Paint+=(s,e)=>PaintTable(form,heading,e.Graphics);}
 static void PaintTable(TableLayoutPanel form,Func<Control,bool> heading,Graphics g){var pal=DesktopAppearance.Palette;int[] rows;try{rows=form.GetRowHeights();}catch(Exception){return;}if(rows.Length==0)return;
  var isHead=new bool[rows.Length];var used=new bool[rows.Length];foreach(Control c in form.Controls){if(!c.Visible)continue;int r=form.GetPositionFromControl(c).Row;/* auto-placed controls have GetRow -1 */if(r<0||r>=rows.Length)continue;used[r]=true;if(heading(c))isHead[r]=true;}
  var top=new int[rows.Length+1];top[0]=form.Padding.Top;for(int i=0;i<rows.Length;i++)top[i+1]=top[i]+rows[i];
  g.SmoothingMode=SmoothingMode.AntiAlias;int x0=form.Padding.Left,w=form.ClientSize.Width-form.Padding.Horizontal-1;
  for(int i=0;i<rows.Length;){if(isHead[i]||!used[i]||rows[i]==0){i++;continue;}int j=i;while(j+1<rows.Length&&!isHead[j+1]&&(used[j+1]||rows[j+1]==0))j++;
   using(var p=ModernUi.Rounded(new RectangleF(x0,top[i],w,top[j+1]-top[i]),DisplayScale.Px(10)))using(var b=new SolidBrush(pal.Surface))g.FillPath(b,p);
   using(var pen=new Pen(pal.Line))for(int k=i+1;k<=j;k++)if(rows[k]>0)g.DrawLine(pen,x0+Inset,top[k],x0+w,top[k]);i=j+1;}
  g.SmoothingMode=SmoothingMode.Default;}
 /* a field row of the standard design sheet flow: rounded at the ends of its run of fields, a hairline under it when another field follows */
 internal static void Row(Control box){box.Padding=new Padding(Inset,0,Inset,0);box.BackColor=DesktopAppearance.Palette.Surface;
  foreach(Control c in box.Controls){if(c is Label)c.BackColor=Color.Transparent;else if(!(c is CheckBox))Mark(c);}
  box.Paint+=(s,e)=>{var pal=DesktopAppearance.Palette;var par=box.Parent;if(par==null)return;int i=par.Controls.GetChildIndex(box);
   Func<int,bool> field=k=>k>=0&&k<par.Controls.Count&&par.Controls[k].Visible&&Convert.ToString(par.Controls[k].Tag)=="DesignField"&&par.Controls[k].Left==box.Left;
   bool up=!field(i-1),down=!field(i+1);var g=e.Graphics;using(var b=new SolidBrush(par.BackColor))g.FillRectangle(b,box.ClientRectangle);
   g.SmoothingMode=SmoothingMode.AntiAlias;float r=DisplayScale.Px(10);var rc=new RectangleF(0,0,box.Width-1,box.Height);
   using(var path=new GraphicsPath()){if(up){path.AddArc(rc.X,rc.Y,2*r,2*r,180,90);path.AddArc(rc.Right-2*r,rc.Y,2*r,2*r,270,90);}else{path.AddLine(rc.X,rc.Y,rc.Right,rc.Y);}
    if(down){path.AddArc(rc.Right-2*r,rc.Bottom-1-2*r,2*r,2*r,0,90);path.AddArc(rc.X,rc.Bottom-1-2*r,2*r,2*r,90,90);}else{path.AddLine(rc.Right,rc.Bottom,rc.X,rc.Bottom);}
    path.CloseFigure();using(var b=new SolidBrush(pal.Surface))g.FillPath(b,path);}
   g.SmoothingMode=SmoothingMode.Default;if(!down)using(var pen=new Pen(pal.Line))g.DrawLine(pen,Inset,box.Height-1,box.Width,box.Height-1);};}
}
}
