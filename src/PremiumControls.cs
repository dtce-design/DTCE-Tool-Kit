using System;using System.Runtime.CompilerServices;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace BeamScheduleFormatter {
// Common visual components. Native controls retain keyboard/accessibility/click behavior.
static class PremiumControls {
 internal static Color Accent {get{return DesktopAppearance.Palette.Accent;}}
 internal static Color AccentHover {get{return DesktopAppearance.Palette.AccentHover;}}
 internal static Color AccentSoft {get{return DesktopAppearance.Palette.Selected;}}
 internal static Color Header {get{return DesktopAppearance.Palette.Header;}}
 internal static readonly Font TitleFont=UiScale.Semibold(UiScale.Heading,FontStyle.Regular);
 static readonly ConditionalWeakTable<Button,object> styledButtons=new ConditionalWeakTable<Button,object>();
 internal const int CommandHeight=32;/* the mock-up capsules: 7 px above and below a 15 px caption, scaled to the 9 pt body */
 /* the width the painter needs: 16 px padding each side, 16 px icon + 8 px gap, caption, 8 px gap + 8 px arrow for a "▾" menu button */
 internal static int CaptionWidth(Button button){string caption=(button.Text??"").TrimEnd();bool menu=caption.EndsWith("▾")||caption.EndsWith("▼");if(menu)caption=caption.Substring(0,caption.Length-1).TrimEnd();
  /* 24 px each side of the caption as measured with its usual padding, so the caption is never cut */
  int tw=caption.Length==0?0:TextRenderer.MeasureText(caption,menu?button.Font:Bold(button.Font),Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;int w=(tw>0?50:32)+tw;/* a header link is compact: 8 px each side, as the mock-up 01 */if(object.Equals(button.Tag,"link")){w=16+tw+(button.Image!=null?22:0);return w;}/* menu commands (Save ▾, Open ▾, Print ▾) are drawn as links: compact too (owner, 11 December 2026: "Yung buttons sa itaas" like mock-up 07) */if(menu&&!ModernUi.Primary(button.Text)&&!object.Equals(button.Tag,"icon")&&!object.Equals(button.Tag,"workspace-back")){w=16+tw+(button.Image!=null?22:0)+14;return w;}if(button.Image!=null)w+=16+(tw>0?8:0);if(menu)w+=16;return w;}
 internal static void StyleButton(Button button){
  object marker;if(button==null||button.IsDisposed||styledButtons.TryGetValue(button,out marker))return;styledButtons.Add(button,new object());ButtonFocusChrome.Attach(button);
  bool primary=ModernUi.Primary(button.Text),pressed=false;bool chrome=object.Equals(button.Tag,"workspace-back");/* icon-only buttons keep their own image and size (owner, 3 December 2026: the Workspaces icons showed blank) */bool icon=object.Equals(button.Tag,"icon");/* a header link with its own icon (Workspaces, mock-up 01) */bool linkTag=object.Equals(button.Tag,"link");
  button.Font=ModernUi.Body;if(!icon&&!linkTag)button.Image=CommandIcons.For(button.Text);button.TextImageRelation=TextImageRelation.ImageBeforeText;button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;
  button.UseVisualStyleBackColor=false;button.BackColor=chrome?DesktopAppearance.Palette.ChromeButton:primary?Accent:ModernUi.Surface;button.ForeColor=primary?Color.White:PowTheme.Ink;button.Cursor=Cursors.Hand;
  bool sizingCaption=false;Action fitCaption=()=>{if(sizingCaption||button.IsDisposed||icon)return;sizingCaption=true;try{primary=ModernUi.Primary(button.Text);if(!linkTag)button.Image=CommandIcons.For(button.Text);int labelWidth=CaptionWidth(button);int high=Math.Max(CommandHeight,button.Font.Height+12);button.MinimumSize=new Size(labelWidth,high);
   /* one size rule for every command button (owner, 8 December 2026: "iba iba sila ng laki"): 36 px high, as wide as icon + caption + arrow
      with 16 px each side; buttons that a layout stretches (docked or anchored left and right) keep the layout's width */
   bool stretched=button.Dock==DockStyle.Fill||button.Dock==DockStyle.Top||button.Dock==DockStyle.Bottom||(button.Dock==DockStyle.None&&(button.Anchor&(AnchorStyles.Left|AnchorStyles.Right))==(AnchorStyles.Left|AnchorStyles.Right));
   bool tall=button.Dock==DockStyle.Fill||button.Dock==DockStyle.Left||button.Dock==DockStyle.Right||(button.Dock==DockStyle.None&&(button.Anchor&(AnchorStyles.Top|AnchorStyles.Bottom))==(AnchorStyles.Top|AnchorStyles.Bottom));
   button.AutoSize=false;button.Size=new Size(stretched?button.Width:labelWidth,tall?button.Height:high);button.Invalidate();}finally{sizingCaption=false;}};fitCaption();button.TextChanged+=(s,e)=>fitCaption();button.FontChanged+=(s,e)=>fitCaption();button.AutoEllipsis=false;if(!icon){button.Padding=new Padding(12,5,12,5);button.Margin=new Padding(0,2,7,2);}
  button.DockChanged+=(s,e)=>fitCaption();button.ParentChanged+=(s,e)=>fitCaption();
  button.MouseDown+=(s,e)=>{pressed=true;button.Invalidate();};button.MouseUp+=(s,e)=>{pressed=false;button.Invalidate();};
  button.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Space){pressed=true;button.Invalidate();}};button.KeyUp+=(s,e)=>{pressed=false;button.Invalidate();};
  button.MouseEnter+=(s,e)=>button.Invalidate();button.MouseLeave+=(s,e)=>{pressed=false;button.Invalidate();};button.GotFocus+=(s,e)=>button.Invalidate();button.LostFocus+=(s,e)=>button.Invalidate();
  button.Paint+=delegate(object sender,PaintEventArgs e){
   if(button.Width<3||button.Height<3)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   g.Clear(button.Parent==null?ModernUi.Surface:button.Parent.BackColor);
   bool hover=button.ClientRectangle.Contains(button.PointToClient(Cursor.Position));
   /* the iOS mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"; supersedes the grey bordered buttons of 9 December): the main
      action is a filled system-blue capsule with a white semibold caption; a menu button (Save ▾, Open ▾, Print ▾, More ▾) is a plain blue link
      with its icon; every other button is a tinted capsule (blue at 12 % with a blue semibold caption); no borders */
   if(linkTag)primary=false;var pal=DesktopAppearance.Palette;bool link=linkTag||!primary&&!chrome&&!icon&&Menu(button.Text);Color back=button.Parent==null?ModernUi.Surface:Back(button.Parent);
   Color tint=Mix(Accent,back,pal.Dark?0.22f:0.12f),tintHover=Mix(Accent,back,pal.Dark?0.30f:0.18f),tintDown=Mix(Accent,back,pal.Dark?0.38f:0.26f);
   Color fill=chrome?(hover?pal.Selected:pal.ChromeButton):link?(pressed?tint:hover?Mix(Accent,back,0.07f):back):!button.Enabled?Mix(pal.Muted,back,0.12f):primary?(pressed?pal.AccentHover:hover?Mix(Color.Black,Accent,0.08f):Accent):pressed?tintDown:hover?tintHover:tint;
   using(var path=ModernUi.Rounded(new RectangleF(.5f,.5f,button.Width-1,button.Height-1),icon||link?8:(button.Height-1)/2f))using(var brush=new SolidBrush(fill)){
    g.FillPath(brush,path);if(chrome)using(var border=new Pen(PowTheme.Line))g.DrawPath(border,path);
   }
   var text=Rectangle.Inflate(button.ClientRectangle,-9,-3);
   if(icon){if(button.Image!=null)g.DrawImage(button.Image,(button.Width-button.Image.Width)/2,(button.Height-button.Image.Height)/2,button.Image.Width,button.Image.Height);if(button.Focused)FocusHighlight.Draw(g,Rectangle.Inflate(button.ClientRectangle,-3,-3),WorksheetColors.Focus);return;}
   /* icon, caption and drop-down arrow are one group centred in the button, the same gaps in every button; the arrow is drawn,
      not a "▾" character, so it sits on the caption's centre line (owner, 8 December 2026: "yung buttons or drop down di talaga
      magkapantay ng mga text") */
   string caption=button.Text??"";bool menu=false;string trimmed=caption.TrimEnd();if(trimmed.EndsWith("▾")||trimmed.EndsWith("▼")){menu=true;caption=trimmed.Substring(0,trimmed.Length-1).TrimEnd();}
   const TextFormatFlags flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis;
   /* measured without EndEllipsis: with an empty proposed size Windows measures the ellipsis alone (owner's Admin Password screenshot: "O..." / "C...") */int tw=caption.Length==0?0:TextRenderer.MeasureText(g,caption,link||chrome||!button.Enabled?button.Font:Bold(button.Font),new Size(int.MaxValue,int.MaxValue),flags&~TextFormatFlags.EndEllipsis).Width,iw=button.Image==null?0:16,gap=8,aw=menu?8:0;
   int group=iw+(iw>0&&tw>0?gap:0)+tw+(menu?(tw>0||iw>0?gap:0)+aw:0);int x=text.X+Math.Max(0,(text.Width-group)/2),mid=button.Height/2;
   Color ink=!button.Enabled?PowTheme.Muted:primary?Color.White:chrome?PowTheme.Ink:Accent;var face=link||primary||chrome||!button.Enabled?button.Font:Bold(button.Font);if(primary)face=Bold(button.Font);
   if(iw>0){g.DrawImage(button.Image,x,mid-8,16,16);x+=iw+(tw>0?gap:0);}
   if(tw>0){int room=Math.Max(1,Math.Min(tw,text.Right-x-(menu?gap+aw:0)));TextRenderer.DrawText(g,caption,face,new Rectangle(x,0,room,button.Height),ink,flags);x+=room+(menu?gap:0);}
   if(menu)ControlChrome.Chevron(g,x+aw/2f,mid+0.5f,DisplayScale.Px(3.5f),false,ink,DisplayScale.Px(1.5f));
   if(button.Focused)FocusHighlight.Draw(g,Rectangle.Inflate(button.ClientRectangle,-3,-3),primary?Color.White:WorksheetColors.Focus);
  };
 }
 static bool Menu(string text){string t=(text??"").TrimEnd();return t.EndsWith("▾")||t.EndsWith("▼");}
 static Color Back(Control c){var x=c;while(x!=null&&x.BackColor.A<255)x=x.Parent;return x==null?ModernUi.Surface:x.BackColor;}
 internal static Color Mix(Color top,Color under,float amount){return Color.FromArgb((int)(under.R+(top.R-under.R)*amount),(int)(under.G+(top.G-under.G)*amount),(int)(under.B+(top.B-under.B)*amount));}
 static readonly System.Collections.Generic.Dictionary<string,Font> bold=new System.Collections.Generic.Dictionary<string,Font>();
 /* the semibold caption of the capsules (Inter SemiBold at the button's size) */
 internal static Font Bold(Font f){string key=f.Name+"|"+f.SizeInPoints;Font b;if(!bold.TryGetValue(key,out b)){b=UiScale.Semibold(f.SizeInPoints);bold[key]=b;}return b;}
 /* the navigation bar of the iOS mock-up (owner, 11 December 2026: "Gayahin yung mockup to the dot"): a large bold title with a grey subtitle
    on the same baseline at the left, the window's commands at the right of the same row, a hairline under it, on the grouped background */
 internal static Panel WorkspaceHeader(Label title,Action back){
  var panel=new HeaderBar{Dock=DockStyle.Top,Height=HeaderBar.Tall,Padding=new Padding(24,0,12,0),BackColor=DesktopAppearance.Palette.Chrome,ForeColor=PowTheme.Ink,Tag="appearance-header"};
  /* No "Workspaces" back button: each workspace is its own window (owner, 19 November 2026). */
  title.AutoSize=false;title.Dock=DockStyle.Left;title.TextAlign=ContentAlignment.MiddleLeft;title.Padding=new Padding(0,0,0,0);title.Font=UiScale.Semibold(UiScale.Heading,FontStyle.Bold);title.ForeColor=PowTheme.Ink;title.Tag="appearance-header-title";
  var nav=title as NavTitle;if(nav!=null)nav.Fit();else title.Dock=DockStyle.Fill;
  /* the window's info icon replaces the "DTCE / ENGINEERING" caption (owner, 20 November 2026) */var info=InfoButton.Icon();info.Dock=DockStyle.Right;info.ForeColor=DesktopAppearance.Palette.Accent;
  panel.Controls.Add(title);panel.Controls.Add(info);return panel;
 }
}
/* the header row: a hairline separator under it */
class HeaderBar:Panel {
 internal const int Tall=52;
 public HeaderBar(){DoubleBuffered=true;ResizeRedraw=true;}
 /* the docked title and commands stop 1 px above the bottom, so the hairline runs the whole width (owner's Workspaces screenshot, 13 December
    2026: "yung line sa itaas" - the line showed only in the gaps between the title and the commands) */
 public override Rectangle DisplayRectangle{get{var r=base.DisplayRectangle;r.Height=Math.Max(0,r.Height-1);return r;}}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using(var pen=new Pen(DesktopAppearance.Palette.Line))e.Graphics.DrawLine(pen,0,Height-1,Width,Height-1);}
}
/* the large title and its subtitle on one baseline (the mock-up's "Design Sheets  Steel · Purlin Design") */
class NavTitle:Label {
 string subtitle="";Font small;
 public NavTitle(){AutoSize=false;DoubleBuffered=true;}
 public string Subtitle{get{return subtitle;}set{value=value??"";if(value==subtitle)return;subtitle=value;Fit();Invalidate();}}
 Font Small{get{return small??(small=UiScale.Regular(UiScale.Small));}}
 protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Fit();Invalidate();}
 protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);Fit();Invalidate();}
 const TextFormatFlags F=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.Left|TextFormatFlags.Top;
 internal void Fit(){if(Dock!=DockStyle.Left)return;int w=TextRenderer.MeasureText(Text??"",Font,Size.Empty,F).Width;if(subtitle.Length>0)w+=12+TextRenderer.MeasureText(subtitle,Small,Size.Empty,F).Width;w+=Padding.Horizontal+8;
  /* never wider than the room the commands leave */if(Parent!=null){int right=0;foreach(Control c in Parent.Controls)if(c!=this&&c.Visible&&(c.Dock==DockStyle.Right||c.Dock==DockStyle.Left))right+=c.Width;int room=Parent.ClientSize.Width-Parent.Padding.Horizontal-right-16;/* the commands at the right are never covered (owner, 12 December 2026: "Open project" cut) */w=Math.Min(w,Math.Max(120,right>0?room:Parent.ClientSize.Width/2));}if(Width!=w)Width=w;}
 protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);if(Parent!=null)Parent.Resize+=(s,a)=>Fit();Fit();}
 static float Ascent(Font f,Graphics g){var fam=f.FontFamily;return f.GetHeight(g)*fam.GetCellAscent(f.Style)/fam.GetLineSpacing(f.Style);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;using(var b=new SolidBrush(BackColor))g.FillRectangle(b,ClientRectangle);
  string t=Text??"";int tw=TextRenderer.MeasureText(g,t,Font,Size.Empty,F).Width;float a1=Ascent(Font,g),a2=Ascent(Small,g);int th=TextRenderer.MeasureText(g,t,Font,Size.Empty,F).Height;
  int top=Math.Max(0,(Height-th)/2);int baseline=top+(int)Math.Round(a1);var room=Width-Padding.Horizontal;
  TextRenderer.DrawText(g,t,Font,new Rectangle(Padding.Left,top,Math.Max(1,room),th+2),ForeColor,F|TextFormatFlags.EndEllipsis);
  if(subtitle.Length>0&&tw+12<room){int sy=baseline-(int)Math.Round(a2);TextRenderer.DrawText(g,subtitle,Small,new Rectangle(Padding.Left+tw+12,sy,room-tw-12,Small.Height+2),PowTheme.Muted,F|TextFormatFlags.EndEllipsis);}}
}
class PremiumSectionHeading:Control {
 public string Subtitle;
 public PremiumSectionHeading(){DoubleBuffered=true;Height=74;Dock=DockStyle.Top;BackColor=ModernUi.Surface;Padding=new Padding(18,12,18,8);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);TextRenderer.DrawText(e.Graphics,Text,PremiumControls.TitleFont,new Rectangle(18,10,Math.Max(1,Width-36),30),PowTheme.Ink,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);TextRenderer.DrawText(e.Graphics,Subtitle??"",ModernUi.Body,new Rectangle(19,43,Math.Max(1,Width-38),22),PowTheme.Muted,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);}
}
}

