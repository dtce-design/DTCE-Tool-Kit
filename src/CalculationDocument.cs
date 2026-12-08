using System;using System.IO;using System.Linq;using System.Text;using System.Collections.Generic;using System.Drawing;using System.Drawing.Imaging;using System.Drawing.Printing;using System.Globalization;using System.Windows.Forms;
namespace BeamScheduleFormatter {
sealed partial class CalculationDocument:IDisposable {
 internal readonly List<Action<Graphics>> Sheets=new List<Action<Graphics>>();readonly List<IDisposable> owned=new List<IDisposable>();
 internal bool FullPage;internal EngineeringReport ReportFile;internal string Title;/* a title per page when reports are put together (Design Loads report) */internal List<string> PageTitles;internal readonly ProjectInformation Project;
 readonly int projectCoverCount;
 /* page size in points: A4 portrait by default; A3 landscape for drawings (owner, 19 November 2026: "Gamit ng A3 para ok") */
 internal float PageWidth=595.28f,PageHeight=841.89f;internal bool A3{get{return PageWidth>1000||PageHeight>1000;}}
 /* 1 inch on the left for binding (owner, 23 November 2026: "lagyan mo pala ng 1inch margin sa left for binding"); 0.5 inch right */
 internal const float L=72f,CW=487.28f;
 internal void UseA3Landscape(){PageWidth=1190.55f;PageHeight=841.89f;}
 /* pages of an A4 report laid out on A3 landscape (wide tables; owner: "IF DI KAYA NG A4 IMIX MO SA A3") */
 internal readonly HashSet<int> A3Pages=new HashSet<int>();
 /* side tabs per page (thumb index on the right edge): text, start and length down the edge */internal Dictionary<int,List<KeyValuePair<string,PointF>>> PageTabs;
 internal float WidthOf(int page){return A3Pages.Contains(page)?1190.55f:PageWidth;}internal float HeightOf(int page){return A3Pages.Contains(page)?841.89f:PageHeight;}
 internal bool IsA3(int page){return A3||A3Pages.Contains(page);}
 internal CalculationDocument(string title,bool fullPage=false){Title=title;Project=ProjectInfoStore.Read();FullPage=fullPage;if(!fullPage&&ProjectReportHeader.Lines(Project,CW-8).Count>4){var metadata=new EngineeringReport{Title="Project information",Project=Project.Name,Location=Project.Location,Office=Project.Office};using(var cover=FromEngineering(metadata)){Sheets.AddRange(cover.Sheets);}projectCoverCount=Sheets.Count;}}
 internal T Own<T>(T item) where T:IDisposable{owned.Add(item);return item;}
 internal static void Text(Graphics g,string text,float x,float y,float width,float height,float size=7,bool bold=false,Color? color=null){using(var font=ReportPaperScope.MakeFont(Math.Max(7,size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point))using(var brush=new SolidBrush(color??PowTheme.Ink))using(var format=new StringFormat{Trimming=StringTrimming.EllipsisWord})ReportPaperScope.Draw(g,text,font,brush,new RectangleF(x,y,width,height),format);}
 /* the section heading is the largest title in a report (owner, 30 November 2026: "YUNG HIERARCHY AYUSIN MO NGA ULIT") */internal static void Section(Graphics g,string title,float y,float width){using(var brush=new SolidBrush(ModernUi.Soft))g.FillRectangle(brush,L,y,width,28);using(var brush=new SolidBrush(PowTheme.Teal))g.FillRectangle(brush,L,y,4,28);Text(g,title,L+11,y+5,width-23,22,12,true);}
 internal static void Section(Graphics g,string title,float y){using(var brush=new SolidBrush(ModernUi.Soft))g.FillRectangle(brush,L,y,CW,26);using(var brush=new SolidBrush(PowTheme.Teal))g.FillRectangle(brush,L,y,3,26);Text(g,title,L+10,y+5,CW-23,20,10,true);}
 /* compact tables (owner, 27 November 2026: "anlalaki masyado ng spacing"): the header and each row are as tall as their text (never taller
    than the given row height, so nothing after a table can be overlapped); returns the bottom of the table */
 internal static float Table(Graphics g,string[] headers,IList<string[]> rows,float y,float[] widths,float rowHeight=30){/* column widths made for the old 523 pt line fit the narrower line */float sum=0;foreach(var w0 in widths)sum+=w0;if(sum>CW+.5f){var k=CW/sum;widths=(float[])widths.Clone();for(int i=0;i<widths.Length;i++)widths[i]*=k;}
  Func<string,float,bool,float> tall=(t,w,b)=>{if(string.IsNullOrEmpty(t))return 0;using(var f=ReportPaperScope.MakeFont(7,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point))return g.MeasureString(ReportPaperScope.Shown(t),f,new SizeF(Math.Max(1,w),1000)).Height;};
  float hh=Math.Min(34,Math.Max(16,headers.Select((t,c)=>tall(t,widths[c]-8,true)).DefaultIfEmpty(0).Max()+7));
  /* light header band with a teal rule, as in RichReport tables */float x=L;for(int c=0;c<headers.Length;c++){using(var brush=new SolidBrush(Color.FromArgb(240,244,245)))g.FillRectangle(brush,x,y,widths[c],hh);Text(g,headers[c],x+5,y+3.5f,widths[c]-8,hh-4,7,true,PowTheme.Ink);x+=widths[c];}using(var rule=new Pen(Color.FromArgb(176,188,196),0.6f))g.DrawLine(rule,L,y+hh-0.5f,x,y+hh-0.5f);y+=hh;
  for(int r=0;r<rows.Count;r++){float need=0;for(int c=0;c<headers.Length;c++)need=Math.Max(need,tall(c<rows[r].Length?rows[r][c]:"",widths[c]-8,false));float rh=Math.Min(rowHeight,Math.Max(14,need+6));
   x=L;for(int c=0;c<headers.Length;c++){using(var brush=new SolidBrush(r%2==0?Color.White:ModernUi.Soft))g.FillRectangle(brush,x,y,widths[c],rh);Text(g,c<rows[r].Length?rows[r][c]:"",x+5,y+3,widths[c]-8,rh-3,7);x+=widths[c];}using(var pen=new Pen(PowTheme.Line,.5f))g.DrawLine(pen,L,y+rh,L+CW,y+rh);y+=rh;}
  return y;}
 /* on screen the report view draws ClearType text (owner, 1 December 2026: "bat ang low quality"); PDF and print pages keep grey anti-aliasing */
 [ThreadStatic]internal static bool ScreenText;
 internal void Draw(Graphics g,int page){using(var paper=new ReportPaperScope()){var saved=g.Save();try{g.PageUnit=GraphicsUnit.Point;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.TextRenderingHint=ScreenText?System.Drawing.Text.TextRenderingHint.ClearTypeGridFit:System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.Clear(Color.White);if(FullPage||page<projectCoverCount){Sheets[page](g);return;}float W=WidthOf(page),H=HeightOf(page);PdfBrand.Draw(g,W,H);
  using(var brush=new SolidBrush(PowTheme.Teal))g.FillRectangle(brush,L,28,30,3);Text(g,"DTCE / CALCULATION REPORT",L+40,23,W-L-76,18,8,true,PowTheme.Muted);Text(g,PageTitles!=null&&page<PageTitles.Count&&PageTitles[page]!=null?PageTitles[page]:Title,L,47,W-L-36,28,16,true);
  float projectY=80;if(projectCoverCount>0)Text(g,"Project information: see opening project information pages.",L,projectY,W-L-36,16,8);else foreach(string line in ProjectReportHeader.Lines(Project,W-L-44)){Text(g,line,L,projectY,W-L-36,12,8);projectY+=10;}
  /* a rule under the page header so the project name and location stand apart from the report contents (owner, 30 November 2026: "SA LAHAT NG REPORT LAGYAN MO NG SEPARATOR YUNG HEADER") */using(var rule=new Pen(PowTheme.Ink,0.8f))g.DrawLine(rule,L,Math.Min(projectY+6,122),W-36,Math.Min(projectY+6,122));
  Sheets[page](g);List<KeyValuePair<string,PointF>> tabs;if(PageTabs!=null&&PageTabs.TryGetValue(page,out tabs))foreach(var t in tabs)SideTab(g,t.Key,W,t.Value.X*H/841.89f,t.Value.Y*H/841.89f);using(var pen=new Pen(PowTheme.Line))g.DrawLine(pen,L,H-39,W-36,H-39);Text(g,"DTCE Tool Kit v"+Engine.Version+" · "+DateTime.Now.ToString("yyyy-MM-dd")+(IsA3(page)?" · A3":""),L,H-30,400,16,7,false,PowTheme.Muted);/* the page number ends at the right end of the footer line (owner, 26 November 2026: "PAGE ILAGAY SA PINAKA RIGHT NG FOOTER", all reports) */using(var font=ReportPaperScope.MakeFont(8,FontStyle.Bold,GraphicsUnit.Point))using(var brush=new SolidBrush(PowTheme.Ink))using(var far=new StringFormat{Alignment=StringAlignment.Far,LineAlignment=StringAlignment.Near}){g.DrawString((page+1)+" / "+Sheets.Count,font,brush,new RectangleF(W-36-160,H-30,160,16),far);}
 }finally{g.Restore(saved);}}}
 /* the side tab: a teal strip on the right edge with the text turned along it */
 /* the side tab: a teal strip bleeding to the right edge of the page (owner, 30 November 2026: "ISAGAD MO SA MARGIN, PERO YUNG TEXT I FLIP MO, ...
    LAGYAN MO NG MARGIN YUNG SA EDGE NG TEXT BAKA DI BORDERLESS PRINT"): the text reads bottom to top and keeps 16 pt from the paper edge, inside
    what a printer without borderless printing still prints */
 /* the side tab: a teal strip bleeding to the right edge of the page (owner, 30 November 2026: "ISAGAD MO SA MARGIN, PERO YUNG TEXT I FLIP MO, ...
    LAGYAN MO NG MARGIN YUNG SA EDGE NG TEXT BAKA DI BORDERLESS PRINT"): the text reads bottom to top and keeps 16 pt from the paper edge, inside
    what a printer without borderless printing still prints. Each part's tab starts where the one before it ended (RichReport.Build lays out the
    spans), so the parts show as steps on the closed report; long names wrap to a second line. */
  static void SideTab(Graphics g,string text,float W,float y,float len){const float strip=26,safe=14;float x=W-strip;
  using(var f=ReportPaperScope.MakeFont(7f,FontStyle.Bold,GraphicsUnit.Point)){using(var b=new SolidBrush(PowTheme.Teal))g.FillRectangle(b,x,y,strip+2,len);using(var sep=new Pen(Color.White,0.8f))g.DrawLine(sep,x,y,x+strip+2,y);float tw=strip-safe;var st=g.Save();g.TranslateTransform(x+tw/2+1,y+len/2);g.RotateTransform(-90);
   /* 18 pt clear of the top / bottom paper edge too; the tabs in between have their full length */float top=y<1?18:2,bottom=y+len>841.89f-1?18:2;
   using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})ReportPaperScope.Draw(g,text,f,Brushes.White,new RectangleF(-len/2+bottom,-tw/2,len-top-bottom,tw),fmt);g.Restore(st);}}
 internal static CalculationDocument FromText(string report){return FromEngineering(ProfessionalReportExport.FromText(report));}
 internal PrintDocument Printer(){int page=0;var print=new PrintDocument{DocumentName=Title,OriginAtMargins=false};if(A3){print.DefaultPageSettings.PaperSize=new PaperSize("A3",1169,1654);print.DefaultPageSettings.Landscape=PageWidth>PageHeight;}else print.DefaultPageSettings.PaperSize=new PaperSize("A4",827,1169);int last=0;/* "ito lang": the Pages range of the Print dialog prints only those pages (owner, 8 December 2026) */print.BeginPrint+=(s,e)=>{var ps=print.PrinterSettings;bool some=ps.PrintRange==PrintRange.SomePages;page=some?Math.Max(0,Math.Min(Sheets.Count-1,ps.FromPage-1)):0;last=some?Math.Max(page+1,Math.Min(Sheets.Count,ps.ToPage)):Sheets.Count;};
  /* mixed A4 / A3 reports: each page asks for its own paper */print.QueryPageSettings+=(s,e)=>{if(A3Pages.Count==0||A3)return;bool a3=A3Pages.Contains(page);e.PageSettings.PaperSize=a3?new PaperSize("A3",1169,1654):new PaperSize("A4",827,1169);e.PageSettings.Landscape=a3;};print.PrintPage+=(s,e)=>{var state=e.Graphics.Save();try{e.Graphics.PageUnit=GraphicsUnit.Point;e.Graphics.TranslateTransform(-e.PageSettings.HardMarginX*.72f,-e.PageSettings.HardMarginY*.72f);Draw(e.Graphics,page++);}finally{e.Graphics.Restore(state);}e.HasMorePages=page<(last>0?last:Sheets.Count);};return print;}
 internal void WritePdf(string path){var security=new PdfSecurity();var objects=new List<byte[]>();Action<string> add=s=>objects.Add(Encoding.ASCII.GetBytes(s));int count=Sheets.Count;
  add("<< /Type /Catalog /Pages 2 0 R >>");add("<< /Type /Pages /Count "+count+" /Kids ["+string.Join(" ",Enumerable.Range(0,count).Select(i=>(3+i*3)+" 0 R"))+"] >>");
  for(int i=0;i<count;i++){int page=3+i*3,image=page+1,content=page+2;float pw0=WidthOf(i),ph0=HeightOf(i);string box=pw0.ToString("0.##",CultureInfo.InvariantCulture)+" "+ph0.ToString("0.##",CultureInfo.InvariantCulture);int bw=(int)Math.Round(pw0/72*300),bh=(int)Math.Round(ph0/72*300);add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "+box+"] /Resources << /XObject << /PageImage "+image+" 0 R >> >> /Contents "+content+" 0 R >>");
   using(var bitmap=new Bitmap(bw,bh)){bitmap.SetResolution(300,300);using(var g=Graphics.FromImage(bitmap))Draw(g,i);using(var stream=new MemoryStream()){using(var quality=new EncoderParameters(1)){quality.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,95L);bitmap.Save(stream,ImageCodecInfo.GetImageEncoders().First(codec=>codec.FormatID==ImageFormat.Jpeg.Guid),quality);}objects.Add(Stream("/Type /XObject /Subtype /Image /Width "+bw+" /Height "+bh+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode",security.Encrypt(stream.ToArray(),image)));}}
   objects.Add(Stream("",security.Encrypt(Encoding.ASCII.GetBytes("q "+pw0.ToString("0.##",CultureInfo.InvariantCulture)+" 0 0 "+ph0.ToString("0.##",CultureInfo.InvariantCulture)+" 0 0 cm /PageImage Do Q"),content)));
  }
  int encrypt=objects.Count+1;add(security.Dictionary());string full=Path.GetFullPath(path),temp=PdfProtection.TempFile(".tmp");try{using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)){Action<string> put=s=>{var bytes=Encoding.ASCII.GetBytes(s);file.Write(bytes,0,bytes.Length);};put("%PDF-1.6\n");var offsets=new List<long>{0};for(int i=0;i<objects.Count;i++){offsets.Add(file.Position);put((i+1)+" 0 obj\n");file.Write(objects[i],0,objects[i].Length);put("\nendobj\n");}long xref=file.Position;put("xref\n0 "+offsets.Count+"\n0000000000 65535 f \n");foreach(long offset in offsets.Skip(1))put(offset.ToString("D10",CultureInfo.InvariantCulture)+" 00000 n \n");put("trailer\n<< /Size "+offsets.Count+" /Root 1 0 R /Encrypt "+encrypt+" 0 R /ID [<"+PdfSecurity.Hex(security.Id)+"><"+PdfSecurity.Hex(security.Id)+">] >>\nstartxref\n"+xref+"\n%%EOF\n");}PdfProtection.WriteFinal(temp,full);}finally{PdfProtection.SafeDelete(temp);}
 }
 static byte[] Stream(string dictionary,byte[] data){return Encoding.ASCII.GetBytes("<< "+dictionary+" /Length "+data.Length+" >>\nstream\n").Concat(data).Concat(Encoding.ASCII.GetBytes("\nendstream")).ToArray();}
 public void Dispose(){foreach(var item in owned)item.Dispose();owned.Clear();}
}
class CalculationReportView:ScrollableControl {
 CalculationDocument document;bool owns;float scale;int pw,ph;internal CalculationDocument Document{get{return document;}}internal int PageCount{get{return document==null?0:document.Sheets.Count;}}
 internal CalculationReportView(){DoubleBuffered=true;ResizeRedraw=true;AutoScroll=true;TabStop=true;SetStyle(ControlStyles.Selectable,true);BackColor=Color.FromArgb(224,230,236);}
 internal void SetDocument(CalculationDocument value,bool own=true){if(owns&&document!=null)document.Dispose();document=value;owns=own;AutoScrollMinSize=Size.Empty;AutoScrollPosition=Point.Empty;LayoutPages();}
 /* the scroll range is set again from the pages every time the view comes back (owner, 28 November 2026: "every time na lumilipat ako ng
    window yung reports page diko na mascroll lahat pababa"; "yung scroll bar end na pero meron pa sa dulo"): WinForms kept a stale, shorter
    range after the window or tab was switched, or after a client-size change that raises no Resize (scroll bar shown / hidden, DPI). The
    range is cleared and set again so the scroll bars are rebuilt, and the place in the report is kept. */
 /* pages may differ in size (A4 with A3 pages): each page's top and size, scaled from the A4 width */
 int[] tops=new int[0],widths=new int[0],heights=new int[0];
 void LayoutPages(){float W=document==null?595.28f:document.PageWidth,H=document==null?841.89f:document.PageHeight;if(ClientSize.Width<=0||ClientSize.Height<=0)return;
  int oldTotal=AutoScrollMinSize.Height,oldY=-AutoScrollPosition.Y,keepX=-AutoScrollPosition.X;scale=ScaleFor(W,H);pw=(int)(W*scale);ph=(int)(H*scale);
  int n=PageCount;tops=new int[n];widths=new int[n];heights=new int[n];int top=16,maxW=pw;for(int i=0;i<n;i++){tops[i]=top;widths[i]=(int)(document.WidthOf(i)*scale);heights[i]=(int)(document.HeightOf(i)*scale);maxW=Math.Max(maxW,widths[i]);top+=heights[i]+24;}
  var want=new Size(maxW+40,n==0?PageCount*(ph+24)+24:top+8);
  double at=oldTotal>0?(double)oldY/oldTotal:0;AutoScrollMinSize=Size.Empty;AutoScrollMinSize=want;int max=Math.Max(0,want.Height-ClientSize.Height);AutoScrollPosition=new Point(Math.Max(0,Math.Min(Math.Max(0,want.Width-ClientSize.Width),keepX)),Math.Max(0,Math.Min(max,(int)Math.Round(at*want.Height))));Invalidate();PlaceChip();}
 bool laying;void Relayout(){if(laying||!IsHandleCreated||!Visible)return;laying=true;try{LayoutPages();}finally{laying=false;}}
 protected override void OnResize(EventArgs e){base.OnResize(e);Relayout();}
 protected override void OnClientSizeChanged(EventArgs e){base.OnClientSizeChanged(e);Relayout();}
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);HookTop();Relayout();PlaceChip();}
 protected override void OnParentVisibleChanged(EventArgs e){base.OnParentVisibleChanged(e);HookTop();Relayout();PlaceChip();}
 /* the window itself, not the design sheet hosted in it: coming back from another app activates only the top-level window (owner, 28 November
    2026: "kapag lumilipat ako ng ibang window na ibang app bukod sa tool kit") */
 Form hooked;void HookTop(){var form=TopLevelControl as Form??FindForm();if(form==hooked)return;if(hooked!=null)hooked.Activated-=FormActivated;hooked=form;if(form!=null)form.Activated+=FormActivated;}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);HookTop();Relayout();}
 protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);HookTop();PlaceChip();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Relayout();}
 void FormActivated(object sender,EventArgs e){Relayout();}
 protected override void OnScroll(ScrollEventArgs e){base.OnScroll(e);Invalidate();}
 /* the mouse wheel scrolls without OnScroll: repaint the whole view, or the shifted pages show cut / blank parts (owner, 23 November
    2026: "fix napuputol yung scroll"); Page Up / Down, Home / End and the arrows scroll too */
 /* zoom (owner, 1 December 2026: "allow mo magzoom yung reports or fit 1 page sa screen"): fit width (default), fit page, or a fixed zoom;
    Ctrl+wheel / Ctrl+plus / Ctrl+minus zoom, Ctrl+0 fits the width, Ctrl+1 fits one page; the zoom box at the bottom right and a right-click open the choices */
 int zoomMode;float zoom=1f;ContextMenuStrip zoomMenu;float dpi;
 float Dpi{get{if(dpi<=0)try{using(var g=CreateGraphics())dpi=g.DpiX;}catch(Exception){dpi=96;}return dpi<=0?96:dpi;}}
 float ScaleFor(float W,float H){float fitW=(ClientSize.Width-44)/W;if(zoomMode==1)return Math.Max(.15f,Math.Min(fitW,(ClientSize.Height-40)/H));if(zoomMode==2)return zoom*Dpi/72f;return Math.Max(.3f,Math.Min(1.8f,fitW));}
 internal float ZoomPercent{get{return scale*72f/Dpi*100f;}}
 internal void SetZoom(int mode,float value=1f){zoomMode=mode;zoom=Math.Max(.25f,Math.Min(4f,value));LayoutPages();}
 void Step(int dir){float now=ZoomPercent/100f;float[] stops={.25f,.33f,.5f,.67f,.75f,.9f,1f,1.1f,1.25f,1.5f,1.75f,2f,2.5f,3f,4f};float next=dir>0?stops.FirstOrDefault(v=>v>now+.01f):stops.LastOrDefault(v=>v<now-.01f);if(next<=0)next=dir>0?4f:.25f;SetZoom(2,next);}
 ContextMenuStrip ZoomMenu(){if(zoomMenu!=null)return zoomMenu;zoomMenu=new ContextMenuStrip();
  zoomMenu.Items.Add("Fit width\tCtrl+0",null,(s,e)=>SetZoom(0));zoomMenu.Items.Add("Fit one page\tCtrl+1",null,(s,e)=>SetZoom(1));zoomMenu.Items.Add(new ToolStripSeparator());
  foreach(var p in new[]{50,75,100,125,150,200,300}){float v=p/100f;zoomMenu.Items.Add(p+" %",null,(s,e)=>SetZoom(2,v));}
  zoomMenu.Items.Add(new ToolStripSeparator());zoomMenu.Items.Add("Zoom in\tCtrl+plus",null,(s,e)=>Step(1));zoomMenu.Items.Add("Zoom out\tCtrl+minus",null,(s,e)=>Step(-1));return zoomMenu;}
 Rectangle ZoomBox(){return new Rectangle(ClientSize.Width-86,ClientSize.Height-30,78,24);}
 /* the zoom box is its own small window over the view, not painted in it (owner's video, 8 December 2026: two "Fit page" boxes while
    scrolling): Windows scrolls the view's pixels, so a box painted in the view moved with the pages and left a copy behind */
 ZoomChip chip;
 sealed class ZoomChip:Control{internal readonly CalculationReportView View;internal ZoomChip(CalculationReportView view){View=view;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);Size=new Size(78,24);Cursor=Cursors.Hand;BackColor=Color.White;}
  protected override void OnPaint(PaintEventArgs e){var r=new Rectangle(0,0,Width-1,Height-1);e.Graphics.Clear(Color.FromArgb(250,252,253));using(var pen=new Pen(Color.FromArgb(150,160,170)))e.Graphics.DrawRectangle(pen,r);TextRenderer.DrawText(e.Graphics,View.ZoomText,ModernUi.Body,new Rectangle(0,0,Width,Height),PowTheme.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(View.document!=null)View.ZoomMenu().Show(this,e.Location);}}
 internal string ZoomText{get{return (zoomMode==0?"Fit width":zoomMode==1?"Fit page":Math.Round(ZoomPercent)+" %")+"  ▾";}}
 void PlaceChip(){if(IsDisposed)return;var host=Parent;if(host==null||host.IsDisposed){if(chip!=null)chip.Visible=false;return;}
  if(chip==null||chip.IsDisposed){chip=new ZoomChip(this);}if(chip.Parent!=host){if(chip.Parent!=null)chip.Parent.Controls.Remove(chip);host.Controls.Add(chip);}
  var zb=ZoomBox();chip.Bounds=new Rectangle(Left+zb.X,Top+zb.Y,zb.Width,zb.Height);chip.Visible=Visible&&document!=null;chip.BringToFront();chip.Invalidate();}
 protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);PlaceChip();}
 protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);PlaceChip();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(document==null)return;if(e.Button==MouseButtons.Right)ZoomMenu().Show(this,e.Location);}
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(document!=null&&(keyData&Keys.Control)==Keys.Control&&(keyData&(Keys.Shift|Keys.Alt))==0){var k=keyData&Keys.KeyCode;
   if(k==Keys.Oemplus||k==Keys.Add){Step(1);return true;}if(k==Keys.OemMinus||k==Keys.Subtract){Step(-1);return true;}if(k==Keys.D0||k==Keys.NumPad0){SetZoom(0);return true;}if(k==Keys.D1||k==Keys.NumPad1){SetZoom(1);return true;}}
  return base.ProcessCmdKey(ref msg,keyData);}
 protected override void OnMouseWheel(MouseEventArgs e){if((ModifierKeys&Keys.Control)==Keys.Control&&document!=null){Step(e.Delta>0?1:-1);return;}base.OnMouseWheel(e);Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(CanFocus)Focus();}
 protected override bool IsInputKey(Keys key){switch(key&Keys.KeyCode){case Keys.Up:case Keys.Down:case Keys.PageUp:case Keys.PageDown:case Keys.Home:case Keys.End:return true;}return base.IsInputKey(key);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);int y=-AutoScrollPosition.Y,page=Math.Max(40,ClientSize.Height-60),max=Math.Max(0,AutoScrollMinSize.Height-ClientSize.Height);
  switch(e.KeyCode){case Keys.Down:y+=60;break;case Keys.Up:y-=60;break;case Keys.PageDown:y+=page;break;case Keys.PageUp:y-=page;break;case Keys.Home:y=0;break;case Keys.End:y=max;break;default:return;}
  AutoScrollPosition=new Point(-AutoScrollPosition.X,Math.Max(0,Math.Min(max,y)));Invalidate();e.Handled=true;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(document==null||ph<=0){TextRenderer.DrawText(e.Graphics,"Calculate to generate the report.",ModernUi.Body,new Point(24,24),PowTheme.Muted);return;}for(int i=0;i<PageCount&&i<tops.Length;i++){int y=tops[i]+AutoScrollPosition.Y;if(y+heights[i]<0)continue;if(y>Height)break;int w=widths[i],h=heights[i];int x=Math.Max(16,(ClientSize.Width-w)/2)+AutoScrollPosition.X;var saved=e.Graphics.Save();try{e.Graphics.SetClip(new Rectangle(x,y,w,h));e.Graphics.PageUnit=GraphicsUnit.Point;e.Graphics.TranslateTransform(x*72/e.Graphics.DpiX,y*72/e.Graphics.DpiY);e.Graphics.ScaleTransform(scale*72/e.Graphics.DpiX,scale*72/e.Graphics.DpiY);CalculationDocument.ScreenText=true;try{document.Draw(e.Graphics,i);}finally{CalculationDocument.ScreenText=false;}}finally{e.Graphics.Restore(saved);}}
  }
 /* the Print dialog with Pages from - to: all pages or only some (owner, 8 December 2026: "print lang is lahat or ito lang") */
 internal static PrintDialog Pick(System.Drawing.Printing.PrintDocument printer,CalculationDocument doc){int n=Math.Max(1,doc.Sheets.Count);printer.PrinterSettings.MinimumPage=1;printer.PrinterSettings.MaximumPage=n;printer.PrinterSettings.FromPage=1;printer.PrinterSettings.ToPage=n;return new PrintDialog{Document=printer,UseEXDialog=true,AllowSomePages=true};}
 internal static void ShowReport(IWin32Window owner,CalculationDocument doc){using(var form=new Form{Text="Calculation report / Print preview",Width=1150,Height=850,MinimumSize=new Size(760,600),StartPosition=FormStartPosition.CenterParent})using(var printer=doc.Printer()){
  var view=new CalculationReportView{Dock=DockStyle.Fill};view.SetDocument(doc,false);var tools=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(7)};var print=new Button{Text="Print report…",AutoSize=true};print.Click+=(s,e)=>{using(var dialog=Pick(printer,doc))if(dialog.ShowDialog(form)==DialogResult.OK)printer.Print();};var save=new Button{Text="Save PDF",AutoSize=true};save.Click+=(s,e)=>{using(var dialog=new SaveFileDialog{Filter="PDF|*.pdf",FileName="DTCE-Calculation-Report.pdf"})if(dialog.ShowDialog(form)==DialogResult.OK)doc.WritePdf(dialog.FileName);};tools.Controls.Add(print);tools.Controls.Add(save);if(doc.ReportFile!=null){var file=new Button{Text="Export report file",AutoSize=true};file.Click+=(sender,args)=>ProfessionalReportExport.Show(form,doc.ReportFile);tools.Controls.Add(file);}tools.Controls.Add(new Label{Text=doc.Sheets.Count+" pages · scroll to review",AutoSize=true,Padding=new Padding(10,7,0,0)});form.Controls.Add(view);form.Controls.Add(tools);PowTheme.Apply(form);form.ShowDialog(owner);
 }}
 protected override void Dispose(bool disposing){if(disposing&&chip!=null){chip.Dispose();chip=null;}if(disposing&&hooked!=null){hooked.Activated-=FormActivated;hooked=null;}if(disposing&&owns&&document!=null)document.Dispose();base.Dispose(disposing);}
}
}
