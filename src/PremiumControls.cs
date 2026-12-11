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
 internal const int CommandHeight=36;
 /* the width the painter needs: 16 px padding each side, 16 px icon + 8 px gap, caption, 8 px gap + 8 px arrow for a "▾" menu button */
 internal static int CaptionWidth(Button button){string caption=(button.Text??"").TrimEnd();bool menu=caption.EndsWith("▾")||caption.EndsWith("▼");if(menu)caption=caption.Substring(0,caption.Length-1).TrimEnd();
  /* 24 px each side of the caption as measured with its usual padding, so the caption is never cut */
  int tw=caption.Length==0?0:TextRenderer.MeasureText(caption,button.Font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;int w=(tw>0?50:32)+tw;if(button.Image!=null)w+=16+(tw>0?8:0);if(menu)w+=16;return w;}
 internal static void StyleButton(Button button){
  object marker;if(button==null||button.IsDisposed||styledButtons.TryGetValue(button,out marker))return;styledButtons.Add(button,new object());ButtonFocusChrome.Attach(button);
  bool primary=ModernUi.Primary(button.Text),pressed=false;bool chrome=object.Equals(button.Tag,"workspace-back");/* icon-only buttons keep their own image and size (owner, 3 December 2026: the Workspaces icons showed blank) */bool icon=object.Equals(button.Tag,"icon");
  button.Font=ModernUi.Body;if(!icon)button.Image=CommandIcons.For(button.Text);button.TextImageRelation=TextImageRelation.ImageBeforeText;button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;
  button.UseVisualStyleBackColor=false;button.BackColor=chrome?DesktopAppearance.Palette.ChromeButton:primary?Accent:ModernUi.Surface;button.ForeColor=primary?Color.White:PowTheme.Ink;button.Cursor=Cursors.Hand;
  bool sizingCaption=false;Action fitCaption=()=>{if(sizingCaption||button.IsDisposed||icon)return;sizingCaption=true;try{primary=ModernUi.Primary(button.Text);button.Image=CommandIcons.For(button.Text);int labelWidth=CaptionWidth(button);int high=Math.Max(CommandHeight,button.Font.Height+12);button.MinimumSize=new Size(labelWidth,high);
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
   /* secondary buttons have their own fill and a clear border so they read as buttons on white panels (owner, 20 November 2026:
      "di makita yung buttons", "parang di siya buttons") */var pal=DesktopAppearance.Palette;/* soft rounded (owner, 8 December 2026, chose "C Soft rounded"): secondary buttons are a soft fill; a thin border like the fields (owner, 9 December 2026: "dapat may border yung buttons") */Color face=pal.Dark?pal.Input:Color.FromArgb(233,233,238),faceHover=pal.Dark?pal.Line:Color.FromArgb(222,222,228),faceDown=pal.Dark?pal.Selected:Color.FromArgb(209,209,214);/* iOS grey (11 December 2026) */
   Color fill=chrome?(hover?pal.Selected:pal.ChromeButton):!button.Enabled?ModernUi.Soft:primary?(pressed?pal.AccentHover:hover?AccentHover:Accent):pressed?faceDown:hover?faceHover:face;
   using(var path=ModernUi.Rounded(new RectangleF(.5f,.5f,button.Width-1,button.Height-1),icon?8:(button.Height-1)/2f))/* iOS capsule buttons (11 December 2026) */using(var brush=new SolidBrush(fill))using(var border=new Pen(chrome?PowTheme.Line:primary?fill:button.Focused?Accent:!button.Enabled?PowTheme.Line:ControlChrome.Blend(PowTheme.Line,PowTheme.Muted),button.Focused&&!primary&&!chrome?1.6f:1f)){
    g.FillPath(brush,path);g.DrawPath(border,path);
   }
   var text=Rectangle.Inflate(button.ClientRectangle,-9,-3);
   if(icon){if(button.Image!=null)g.DrawImage(button.Image,(button.Width-button.Image.Width)/2,(button.Height-button.Image.Height)/2,button.Image.Width,button.Image.Height);if(button.Focused)FocusHighlight.Draw(g,Rectangle.Inflate(button.ClientRectangle,-3,-3),WorksheetColors.Focus);return;}
   /* icon, caption and drop-down arrow are one group centred in the button, the same gaps in every button; the arrow is drawn,
      not a "▾" character, so it sits on the caption's centre line (owner, 8 December 2026: "yung buttons or drop down di talaga
      magkapantay ng mga text") */
   string caption=button.Text??"";bool menu=false;string trimmed=caption.TrimEnd();if(trimmed.EndsWith("▾")||trimmed.EndsWith("▼")){menu=true;caption=trimmed.Substring(0,trimmed.Length-1).TrimEnd();}
   const TextFormatFlags flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis;
   /* measured without EndEllipsis: with an empty proposed size Windows measures the ellipsis alone (owner's Admin Password screenshot: "O..." / "C...") */int tw=caption.Length==0?0:TextRenderer.MeasureText(g,caption,button.Font,new Size(int.MaxValue,int.MaxValue),flags&~TextFormatFlags.EndEllipsis).Width,iw=button.Image==null?0:16,gap=8,aw=menu?8:0;
   int group=iw+(iw>0&&tw>0?gap:0)+tw+(menu?(tw>0||iw>0?gap:0)+aw:0);int x=text.X+Math.Max(0,(text.Width-group)/2),mid=button.Height/2;
   Color ink=!button.Enabled?PowTheme.Muted:primary?Color.White:PowTheme.Ink;
   if(iw>0){g.DrawImage(button.Image,x,mid-8,16,16);x+=iw+(tw>0?gap:0);}
   if(tw>0){int room=Math.Max(1,Math.Min(tw,text.Right-x-(menu?gap+aw:0)));TextRenderer.DrawText(g,caption,button.Font,new Rectangle(x,0,room,button.Height),ink,flags);x+=room+(menu?gap:0);}
   if(menu)ControlChrome.Chevron(g,x+aw/2f,mid+0.5f,DisplayScale.Px(3.5f),false,ink,DisplayScale.Px(1.5f));
   if(button.Focused)FocusHighlight.Draw(g,Rectangle.Inflate(button.ClientRectangle,-3,-3),primary?Color.White:WorksheetColors.Focus);
  };
 }
 internal static Panel WorkspaceHeader(Label title,Action back){
  var panel=new Panel{Dock=DockStyle.Top,Height=66,Padding=new Padding(20,13,20,13),BackColor=DesktopAppearance.Palette.Chrome,ForeColor=PowTheme.Ink,Tag="appearance-header"};
  /* No "Workspaces" back button: each workspace is its own window (owner, 19 November 2026). */
  title.AutoSize=false;title.Dock=DockStyle.Fill;title.TextAlign=ContentAlignment.MiddleLeft;title.Padding=new Padding(0,0,0,0);title.Font=UiScale.Semibold(UiScale.Heading,FontStyle.Bold);title.ForeColor=PowTheme.Ink;title.Tag="appearance-header-title";
  /* the window's info icon replaces the "DTCE / ENGINEERING" caption (owner, 20 November 2026) */var info=InfoButton.Icon();info.Dock=DockStyle.Right;info.ForeColor=DesktopAppearance.Palette.Accent;
  panel.Controls.Add(title);panel.Controls.Add(info);return panel;
 }
}
class PremiumSectionHeading:Control {
 public string Subtitle;
 public PremiumSectionHeading(){DoubleBuffered=true;Height=74;Dock=DockStyle.Top;BackColor=ModernUi.Surface;Padding=new Padding(18,12,18,8);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);TextRenderer.DrawText(e.Graphics,Text,PremiumControls.TitleFont,new Rectangle(18,10,Math.Max(1,Width-36),30),PowTheme.Ink,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);TextRenderer.DrawText(e.Graphics,Subtitle??"",ModernUi.Body,new Rectangle(19,43,Math.Max(1,Width-38),22),PowTheme.Muted,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);}
}
}

