using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
static class FolderTabPainter {
 static int Depth(TabControl tab){int depth=0;for(Control c=tab.Parent;c!=null;c=c.Parent)if(c is TabControl)depth++;return depth;}
 internal static void Draw(TabControl tab,Graphics g,int index,Rectangle bounds){if(index<0||index>=tab.TabCount||bounds.Width<3||bounds.Height<8)return;bool selected=index==tab.SelectedIndex;int depth=Depth(tab);var color=selected?DesktopAppearance.Palette.ActiveTab(depth):DesktopAppearance.Palette.Tab(depth);using(var fill=new SolidBrush(DesktopAppearance.Palette.Background))g.FillRectangle(fill,bounds);var face=new Rectangle(bounds.Left+1,bounds.Top+1,bounds.Width-2,bounds.Height-1);
  /* iOS look (owner, 11 December 2026: "Iretain na lang yung dating tabs nested tabs gawin lang masmukhang ios"): the same folder tabs and colours per
     level, with rounded top corners; tabs that are not chosen have a slight border in a deeper shade of their own colour (owner: "Lagyan mo siguro
     ng border yung tabs na di naka highlight ng slight") */
  float radius=Math.Min(7f,face.Width/3f);var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=new GraphicsPath()){float l=face.Left+.5f,t=face.Top+.5f,r=face.Right-.5f,b=face.Bottom+1f,d=radius*2;
   path.AddLine(l,b,l,t+radius);path.AddArc(l,t,d,d,180,90);path.AddArc(r-d,t,d,d,270,90);path.AddLine(r,t+radius,r,b);
   using(var fill=new SolidBrush(color))g.FillPath(fill,path);
   if(!selected){var edge=DesktopAppearance.Palette.ActiveTab(depth);var line=Color.FromArgb(DesktopAppearance.Palette.Dark?90:60,edge);using(var pen=new Pen(line,1f))g.DrawPath(pen,path);}}
  g.SmoothingMode=old;/* the mock-up: Inter Medium in the secondary label colour, the chosen tab white semibold */var pal=DesktopAppearance.Palette;TextRenderer.DrawText(g,tab.TabPages[index].Text,selected?PremiumControls.Bold(tab.Font):tab.Font,new Rectangle(bounds.Left+4,bounds.Top+1,Math.Max(1,bounds.Width-8),Math.Max(1,bounds.Height-1)),selected?pal.ActiveTabText:pal.Dark?Color.FromArgb(235,235,245):Color.FromArgb(60,60,67),TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);}
 internal static void Strip(TabControl tab,Graphics g){if(!PowTheme.IsPrepared(tab)||tab.TabCount==0)return;var rects=Enumerable.Range(0,tab.TabCount).Select(i=>tab.GetTabRect(i)).ToArray();int bottom=Math.Min(tab.ClientSize.Height,rects.Max(r=>r.Bottom)+1);if(bottom<1)return;var state=g.Save();try{g.SetClip(new Rectangle(0,0,tab.ClientSize.Width,bottom));/* the empty part of the tab rows is the grey page of the mock-ups, never the native (yellowish) control colour (owner, 11 December 2026: "bat may yellow sa empty spaces ng tabs") */using(var fill=new SolidBrush(DesktopAppearance.Palette.Background))g.FillRectangle(fill,0,0,tab.ClientSize.Width,bottom);for(int i=0;i<rects.Length;i++)if(i!=tab.SelectedIndex)Draw(tab,g,i,rects[i]);if(tab.SelectedIndex>=0)Draw(tab,g,tab.SelectedIndex,rects[tab.SelectedIndex]);/* Owner (17 November 2026): keep a full-width line under the tabs, also when they wrap onto two or more rows. */using(var line=new SolidBrush(DesktopAppearance.Palette.ActiveTab(Depth(tab))))g.FillRectangle(line,0,bottom-2,tab.ClientSize.Width,2);}finally{g.Restore(state);}
  /* no frame lines at the left, right and bottom of the page (owner, 21 November 2026: "alisin na din yung maraming lines sa baba at
     right side" - nested tabs stacked their native 3-D frames) */
  try{var page=tab.DisplayRectangle;var back=tab.SelectedTab!=null?tab.SelectedTab.BackColor:ModernUi.Surface;if(back.A<255||back.IsEmpty)back=ModernUi.Surface;int w=tab.ClientSize.Width,h=tab.ClientSize.Height;
   using(var b=new SolidBrush(back)){if(page.Left>0)g.FillRectangle(b,0,bottom,page.Left,h-bottom);if(page.Right<w)g.FillRectangle(b,page.Right,bottom,w-page.Right,h-bottom);if(page.Bottom<h)g.FillRectangle(b,0,page.Bottom,w,h-page.Bottom);}}catch(Exception){}}
 /* every tab control gets the painted strip, not only NavigationTabs */
 sealed class StripWindow:NativeWindow{readonly TabControl tab;internal StripWindow(TabControl t){tab=t;t.HandleCreated+=(s,e)=>AssignHandle(t.Handle);t.HandleDestroyed+=(s,e)=>ReleaseHandle();if(t.IsHandleCreated)AssignHandle(t.Handle);}
  protected override void WndProc(ref Message m){base.WndProc(ref m);if(!tab.IsHandleCreated||tab.IsDisposed)return;if(m.Msg==0xF)try{using(var g=Graphics.FromHwnd(tab.Handle))Strip(tab,g);}catch(Exception){}else if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero)try{using(var g=Graphics.FromHdc(m.WParam))Strip(tab,g);}catch(Exception){}}}
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TabControl,object> strips=new System.Runtime.CompilerServices.ConditionalWeakTable<TabControl,object>();
 internal static void Attach(TabControl tab){if(tab==null||tab is NavigationTabs)return;object o;if(strips.TryGetValue(tab,out o))return;strips.Add(tab,new StripWindow(tab));}
}
}
