using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
static class FolderTabPainter {
 static int Depth(TabControl tab){int depth=0;for(Control c=tab.Parent;c!=null;c=c.Parent)if(c is TabControl)depth++;return depth;}
 internal static void Draw(TabControl tab,Graphics g,int index,Rectangle bounds){if(index<0||index>=tab.TabCount||bounds.Width<3||bounds.Height<8)return;bool selected=index==tab.SelectedIndex;int depth=Depth(tab);/* the iOS mock-up 02 (owner, 11 December 2026: "yung tabs sa ios gayahin mo"): tabs not chosen are one light grey with dark text and no border, the chosen tab is the colour of its level with white text, small rounded tops, and the line under the row in the level colour */var pal0=DesktopAppearance.Palette;var color=selected?pal0.ActiveTab(depth):pal0.Dark?Color.FromArgb(44,44,46):Color.FromArgb(229,229,234);using(var fill=new SolidBrush(DesktopAppearance.Palette.Background))g.FillRectangle(fill,bounds);var face=new Rectangle(bounds.Left+1,bounds.Top+1,bounds.Width-2,bounds.Height-1);
  /* iOS look (owner, 11 December 2026: "Iretain na lang yung dating tabs nested tabs gawin lang masmukhang ios"): the same folder tabs and colours per
     level, with rounded top corners; tabs that are not chosen have a slight border in a deeper shade of their own colour (owner: "Lagyan mo siguro
     ng border yung tabs na di naka highlight ng slight") */
  float radius=Math.Min(5f,face.Width/3f);var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=new GraphicsPath()){float l=face.Left+.5f,t=face.Top+.5f,r=face.Right-.5f,b=face.Bottom+1f,d=radius*2;
   path.AddLine(l,b,l,t+radius);path.AddArc(l,t,d,d,180,90);path.AddArc(r-d,t,d,d,270,90);path.AddLine(r,t+radius,r,b);
   using(var fill=new SolidBrush(color))g.FillPath(fill,path);}
  g.SmoothingMode=old;/* the mock-up: Inter Medium in the secondary label colour, the chosen tab white semibold */var pal=DesktopAppearance.Palette;TextRenderer.DrawText(g,tab.TabPages[index].Text,selected?PremiumControls.Bold(tab.Font):tab.Font,new Rectangle(bounds.Left+4,bounds.Top+1,Math.Max(1,bounds.Width-8),Math.Max(1,bounds.Height-1)),selected?pal.ActiveTabText:pal.Dark?Color.FromArgb(235,235,245):Color.FromArgb(60,60,67),TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);}
 /* the tabs in their own order, row after row from the top (owner, 11 December 2026: "yung arrangement ng tabs sa BOQ ayusin mo", the iOS
    mock-up 02): Windows moves the row of the chosen tab to the bottom, so the rows jumped; here the native tab widths are laid out left to
    right, wrapping in order, and the chosen tab stays where it is. Clicks on the strip go through Hit, not the native control. */
 internal static Rectangle[] Rows(TabControl tab){int n=tab.TabCount;var r=new Rectangle[n];if(n==0)return r;var native=Enumerable.Range(0,n).Select(i=>tab.GetTabRect(i)).ToArray();
  int x0=native.Min(q=>q.Left),y0=native.Min(q=>q.Top),h=native.Max(q=>q.Height),rows=Math.Max(1,native.Select(q=>q.Top).Distinct().Count()),right=tab.ClientSize.Width-2;
  int x=x0,row=0;for(int i=0;i<n;i++){int w=native[i].Width;if(x>x0&&x+w>right&&row<rows-1){row++;x=x0;}r[i]=new Rectangle(x,y0+row*h,w,h);x+=w;}
  /* v16.8.5 (owner, 12 December 2026: "Diba sabi ko yung active tab bababa?"; supersedes "the chosen tab stays where it is" of v16.8.0 / v16.8.2):
     the row of the chosen tab goes to the bottom, next to its page; the rows under it move up one and keep their order */
  int sel=tab.SelectedIndex,last=r.Length>0?(r.Max(q=>q.Top)-y0)/Math.Max(1,h):0;
  /* owner (12 December 2026: "Yung 3rd line ng tab ilagay sa taas"): the last (short) row goes to the top, the other rows follow in order,
     the chosen row stays at the bottom */
  if(sel>=0&&sel<n&&last>0){int sr=(r[sel].Top-y0)/Math.Max(1,h);if(sr<last){var order=new List<int>();order.Add(last);for(int k=0;k<last;k++)if(k!=sr)order.Add(k);order.Add(sr);
   var to=new int[last+1];for(int j=0;j<order.Count;j++)to[order[j]]=j;for(int i=0;i<n;i++){int k=(r[i].Top-y0)/Math.Max(1,h);r[i].Y=y0+to[k]*h;}}}
  return r;}
 internal static int Hit(TabControl tab,Point p){var r=Rows(tab);for(int i=0;i<r.Length;i++)if(r[i].Contains(p))return i;return -1;}
 /* a mouse press on the strip: true when it was handled here (the message is not passed on) */
 internal static bool Mouse(TabControl tab,ref Message m){if(m.Msg!=0x201&&m.Msg!=0x203||tab.TabCount==0||!PowTheme.IsPrepared(tab))return false;
  long lp=m.LParam.ToInt64();var p=new Point((short)(lp&0xFFFF),(short)((lp>>16)&0xFFFF));int bottom=Enumerable.Range(0,tab.TabCount).Max(i=>tab.GetTabRect(i).Bottom);if(p.Y>=bottom)return false;
  int i0=Hit(tab,p);if(i0>=0&&i0!=tab.SelectedIndex)tab.SelectedIndex=i0;if(tab.CanFocus)tab.Focus();m.Result=IntPtr.Zero;return true;}
 internal static void Strip(TabControl tab,Graphics g){if(!PowTheme.IsPrepared(tab)||tab.TabCount==0)return;var rects=Enumerable.Range(0,tab.TabCount).Select(i=>tab.GetTabRect(i)).ToArray();int bottom=Math.Min(tab.ClientSize.Height,rects.Max(r=>r.Bottom)+1);if(bottom<1)return;var state=g.Save();try{g.SetClip(new Rectangle(0,0,tab.ClientSize.Width,bottom));/* the empty part of the tab rows is the grey page of the mock-ups, never the native (yellowish) control colour (owner, 11 December 2026: "bat may yellow sa empty spaces ng tabs") */using(var fill=new SolidBrush(DesktopAppearance.Palette.Background))g.FillRectangle(fill,0,0,tab.ClientSize.Width,bottom);var laid=Rows(tab);
   /* owner (12 December 2026: "gawan mo ng ibang paraan para ok tignan", after the coloured line under every row was removed): rows of one
      group sit on one soft tray (iOS grouped fill) with thin neutral separators between the rows, the level-colour line only under the last */
   var rowBottoms=laid.Select(q=>q.Bottom).Distinct().OrderBy(v=>v).ToList();
   if(rowBottoms.Count>1){var pal0=DesktopAppearance.Palette;int top=laid.Min(q=>q.Top)-2;
    using(var tray=new SolidBrush(pal0.Dark?Color.FromArgb(18,255,255,255):Color.FromArgb(16,118,118,128)))g.FillRectangle(tray,0,top,tab.ClientSize.Width,bottom-2-top);
    using(var sep=new Pen(pal0.Dark?Color.FromArgb(40,255,255,255):Color.FromArgb(30,60,60,67)))foreach(int rb in rowBottoms)if(rb<bottom-3)g.DrawLine(sep,DisplayScale.Px(8),rb,tab.ClientSize.Width-DisplayScale.Px(8),rb);}
   for(int i=0;i<laid.Length;i++)if(i!=tab.SelectedIndex)Draw(tab,g,i,laid[i]);if(tab.SelectedIndex>=0&&tab.SelectedIndex<laid.Length)Draw(tab,g,tab.SelectedIndex,laid[tab.SelectedIndex]);/* Owner (17 November 2026): keep a full-width line under the tabs, also when they wrap onto two or more rows. *//* owner (12 December 2026: "Parang di ok nung nilagyan mo na ng line sa baba ng tabs"): one line under the last row only, never under every row */
   using(var line=new SolidBrush(DesktopAppearance.Palette.ActiveTab(Depth(tab))))g.FillRectangle(line,0,bottom-2,tab.ClientSize.Width,2);}finally{g.Restore(state);}
  /* no frame lines at the left, right and bottom of the page (owner, 21 November 2026: "alisin na din yung maraming lines sa baba at
     right side" - nested tabs stacked their native 3-D frames) */
  try{var page=tab.DisplayRectangle;var back=tab.SelectedTab!=null?tab.SelectedTab.BackColor:ModernUi.Surface;if(back.A<255||back.IsEmpty)back=ModernUi.Surface;int w=tab.ClientSize.Width,h=tab.ClientSize.Height;
   using(var b=new SolidBrush(back)){if(page.Left>0)g.FillRectangle(b,0,bottom,page.Left,h-bottom);if(page.Right<w)g.FillRectangle(b,page.Right,bottom,w-page.Right,h-bottom);if(page.Bottom<h)g.FillRectangle(b,0,page.Bottom,w,h-page.Bottom);}}catch(Exception){}}
 /* every tab control gets the painted strip, not only NavigationTabs */
 sealed class StripWindow:NativeWindow{readonly TabControl tab;internal StripWindow(TabControl t){tab=t;t.HandleCreated+=(s,e)=>AssignHandle(t.Handle);t.HandleDestroyed+=(s,e)=>ReleaseHandle();if(t.IsHandleCreated)AssignHandle(t.Handle);}
  protected override void WndProc(ref Message m){if(FolderTabPainter.Mouse(tab,ref m))return;base.WndProc(ref m);if(!tab.IsHandleCreated||tab.IsDisposed)return;if(m.Msg==0xF)try{using(var g=Graphics.FromHwnd(tab.Handle))Strip(tab,g);}catch(Exception){}else if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero)try{using(var g=Graphics.FromHdc(m.WParam))Strip(tab,g);}catch(Exception){}}}
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabControl,object> strips=new System.Runtime.CompilerServices.ConditionalWeakTable<TabControl,object>();
 internal static void Attach(TabControl tab){if(tab==null||tab is NavigationTabs)return;object o;if(strips.TryGetValue(tab,out o))return;strips.Add(tab,new StripWindow(tab));}
}
}
