using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Linq;
namespace BeamScheduleFormatter {
/* Presentable calculation reports (owner, 19 November 2026: "calculation sheet niya dapat maganda very detail and presentable.
   Dapat lahat ng report ganito. Presentable may mga models diagrams etc."). Blocks flow down A4 pages in points under the
   CalculationDocument header (title, project) and footer; text is never below 7 pt; tables continue on the next page with their
   headings; figures, checks and paragraphs are not split. */
sealed class RichReport {
 /* page frame in points; set from the page size before each layout and each page is drawn */
 static float Left=CalculationDocument.L,Width=CalculationDocument.CW,Top=128,Bottom=792;readonly bool a3;
 static void Frame(bool a3){Left=CalculationDocument.L;Top=128;Width=a3?1190.55f-CalculationDocument.L-36:CalculationDocument.CW;Bottom=a3?841.89f-50:792;}
 public static float ContentWidth(bool a3){return a3?1190.55f-CalculationDocument.L-36:CalculationDocument.CW;}
 abstract class Block {/* laid out on an A3 landscape page in an A4 report (owner, 30 November 2026: "IF DI KAYA NG A4 IMIX MO SA A3") */internal bool Wide;/* space above the block, dropped at the top of a page */internal virtual float Lead{get{return 0;}}internal abstract float Height(Graphics g);internal virtual bool Splittable{get{return false;}}internal abstract void Draw(Graphics g,float y);}
 readonly string title;readonly List<Block> blocks=new List<Block>();
 public RichReport(string title,bool a3Landscape=false){this.title=title;a3=a3Landscape;Frame(a3);}
 /* compact type for long quantity reports: 7 pt and tighter rows (owner: reports save paper; 7 pt minimum) */
 internal bool Compact;static bool compactNow;/* room a group title needs below it to start on the page */internal float GroupRoom=260;
 static Font Body{get{return ReportPaperScope.MakeFont(7f,FontStyle.Regular,GraphicsUnit.Point);}}
 static Font Bold{get{return ReportPaperScope.MakeFont(7f,FontStyle.Bold,GraphicsUnit.Point);}}
 static Font Mono{get{return new Font("Consolas",ReportPaperScope.Size(7f),FontStyle.Regular,GraphicsUnit.Point);}}
 /* measured a little narrower than it is drawn, so the drawn text never takes more lines than the layout allowed (owner's page 299: table rows ran into the
    footer when the drawn text wrapped once more than measured) */
 /* a little more space between wrapped lines (owner, 1 December 2026: "yung line spacing adjust mo siguro ng slight"): the lines of a wrapped text are
    drawn one by one with a pitch of 1.15 x the font's line height; Measure counts the same lines (on the 4 % narrower width) */
 internal const float Leading=1.12f;
 /* one spacing scale with three values (owner, 8 December 2026, spacing video "One scale / Group with space / Three values"; "Sundan din itong
    spacing sa reports"): 8 / 16 / 32 px of the windows are 6 / 12 / 24 pt on paper. Tight between the parts of one group (paragraph, table, figure,
    title to its content), Default before a part or a level title, Section before a group or a section heading. Never other gaps between blocks. */
 internal const float Tight=6,Default=12,Section=24;
 /* one line's height as GDI+ measures it (the pitch DrawString itself uses) */
 static float LineH(Graphics g,Font f){return g.MeasureString("Ag",f).Height;}
 /* lines broken between words, never inside a word (owner, 1 December 2026: "paki check itong mga text sa report lahat ng reports. yung
    pinuputol yung text" - the character count GDI+ gave for a line sometimes ended inside a word: "co / ntroller"); a word longer than the
    whole line is the only one split, by characters */
 static List<string> Lines(Graphics g,string text,Font f,float width){List<bool> ends;return Lines(g,text,f,width,out ends);}
 /* ends[i]: line i ends its paragraph (drawn left-aligned; the other lines are justified) */
 static List<string> Lines(Graphics g,string text,Font f,float width,out List<bool> ends){var lines=new List<string>();var last=new List<bool>();ends=last;if(string.IsNullOrEmpty(text)){lines.Add("");last.Add(true);return lines;}
  width=Math.Max(10,width);Func<string,bool> fits=t=>g.MeasureString(ReportPaperScope.Shown(t),f).Width<=width;
  foreach(var para in text.Replace("\r\n","\n").Split('\n')){if(para.Length==0||fits(para)){lines.Add(para);last.Add(true);continue;}
   var words=para.Split(' ');string line="";
   foreach(var word0 in words){string word=word0;string candidate=line.Length==0?word:line+" "+word;if(fits(candidate)){line=candidate;continue;}
    if(line.Length>0){lines.Add(line);last.Add(false);line="";}
    /* a single word wider than the line: split it by characters */
    while(word.Length>0&&!fits(word)){int n=1;while(n<word.Length&&fits(word.Substring(0,n+1)))n++;lines.Add(word.Substring(0,n));last.Add(false);word=word.Substring(n);}
    line=word;}
   if(line.Length>0){lines.Add(line);last.Add(true);}else if(last.Count>0)last[last.Count-1]=true;}
  return lines;}
 static float Measure(Graphics g,string text,Font f,float width){float lh=LineH(g,f);int n=Lines(g,text??"",f,width*0.96f).Count;return lh+(n-1)*lh*Leading;}
 /* draws wrapped text inside the rectangle with the extra leading; text that fits on one line is drawn as before */
 static void Wrapped(Graphics g,string text,Font f,Brush b,RectangleF r,bool justify=false){if(string.IsNullOrEmpty(text))return;
  /* lines broken at the same width Measure counts them with (4 % narrower than the box), so a block is exactly as tall as it was laid out: a
     result placed beside the last line never lands on an empty line below it (owner, 1 December 2026: "lahat ayusin yung presentation ng calculation") */
  if(text.IndexOf('\n')<0&&g.MeasureString(ReportPaperScope.Shown(text),f).Width<=r.Width*0.96f){ReportPaperScope.Draw(g,text,f,b,r);return;}float lh=LineH(g,f);
  /* justified (owner, 1 December 2026: "napupunta sa susunod na line yung dapat 1 word lang pero justify"): every wrapped line but the last of
     its paragraph spreads its words to the full width; a line with very wide gaps stays left-aligned */
  List<bool> ends;var lines=Lines(g,text,f,r.Width*0.96f,out ends);float y=r.Y;
  for(int i=0;i<lines.Count;i++){if(y+lh>r.Bottom+lh*0.4f)break;string line=lines[i];if(!justify||ends[i]||!Justify(g,line,f,b,r.X,y,r.Width,lh))ReportPaperScope.Draw(g,line,f,b,new RectangleF(r.X,y,r.Width,lh+2));y+=lh*Leading;}}
 static bool Justify(Graphics g,string line,Font f,Brush b,float x,float y,float width,float lh){var words=line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);if(words.Length<2)return false;
  var fmt=StringFormat.GenericTypographic;float pad=g.MeasureString("Ag",f).Width-g.MeasureString("Ag",f,PointF.Empty,fmt).Width;float[] w=new float[words.Length];float sum=0;for(int i=0;i<words.Length;i++){w[i]=g.MeasureString(ReportPaperScope.Shown(words[i]),f,PointF.Empty,fmt).Width;sum+=w[i];}
  float space=g.MeasureString("a a",f,PointF.Empty,fmt).Width-g.MeasureString("aa",f,PointF.Empty,fmt).Width;float avail=width-pad;float gap=(avail-sum)/(words.Length-1);if(gap<space*0.8f||gap>space*4f)return false;
  float left=x+pad/2;for(int i=0;i<words.Length;i++){ReportPaperScope.Draw(g,words[i],f,b,left,y+pad*0.0f,fmt);left+=w[i]+gap;}return true;}
 /* ---- blocks ---- */
 /* sets the side tab of the pages from here on (owner, 30 November 2026: "LAGYAN MO NG TAB IF ANONG COLUMN PA DIN YUNG PAGE NA YUN SA R SIDE") */
 sealed class TabBlock:Block {internal string Text,Round="";internal override float Height(Graphics g){return 0;}internal override void Draw(Graphics g,float y){}}
 /* titles under a section heading (owner, 30 November 2026: "BAT YUNG COLUMN GROUP HINDI MASYADONG KITA KESA SA HEADINGS"): a group title on a dark
    band (the most visible after the section heading) and a sub title on a light band with a teal bar, both above the calculation-sheet headings */
 sealed class TitleBlock:Block {internal string Text;internal bool Group;
  /* hierarchy (owner, 30 November 2026: "YUNG HIERARCHY MAGULO"; chose "Bagong page bawat group"): a group starts its own page with a large title
     (first line, 13 pt scaled) and its description under it (second line, 8 pt), a teal bar and a rule; a sub title is bold 8 pt on a very light band */
  string Head{get{int k=Text.IndexOf('\n');return k<0?Text:Text.Substring(0,k);}}string Desc{get{int k=Text.IndexOf('\n');return k<0?"":Text.Substring(k+1);}}
  internal override float Lead{get{return Group?0:Default;}}
  float Band(Graphics g){using(var f=ReportPaperScope.MakeFont(8f,FontStyle.Bold,GraphicsUnit.Point))return Measure(g,Text,f,Width-16)+8;}
  internal override float Height(Graphics g){if(!Group)return Lead+Band(g)+Tight;
   using(var h=ReportPaperScope.MakeFont(10f,FontStyle.Bold,GraphicsUnit.Point))using(var d=ReportPaperScope.MakeFont(7.5f,FontStyle.Regular,GraphicsUnit.Point))return Measure(g,Head,h,Width-16)+(Desc==""?0:Measure(g,Desc,d,Width-16)+2)+8+Tight;}
  internal override void Draw(Graphics g,float y){float hh=Height(g);using(var ink=new SolidBrush(PowTheme.Ink)){
    if(Group){using(var h=ReportPaperScope.MakeFont(10f,FontStyle.Bold,GraphicsUnit.Point))using(var d=ReportPaperScope.MakeFont(7.5f,FontStyle.Regular,GraphicsUnit.Point))using(var muted=new SolidBrush(PowTheme.Muted)){
      float th=Measure(g,Head,h,Width-16),dh=Desc==""?0:Measure(g,Desc,d,Width-16);using(var t=new SolidBrush(PowTheme.Teal))g.FillRectangle(t,Left,y+4,4,th+dh+4);
      Wrapped(g,Head,h,ink,new RectangleF(Left+11,y+3,Width-14,th+2));if(Desc!="")Wrapped(g,Desc,d,muted,new RectangleF(Left+11,y+5+th,Width-14,dh+2));
      using(var rule=new Pen(Color.FromArgb(150,162,172),0.6f))g.DrawLine(rule,Left,y+hh-Tight-1,Left+Width,y+hh-Tight-1);}}
    else using(var f=ReportPaperScope.MakeFont(8f,FontStyle.Bold,GraphicsUnit.Point)){float th=Measure(g,Text,f,Width-16),bh=Band(g),by=y+Lead;using(var b=new SolidBrush(Color.FromArgb(240,244,245)))g.FillRectangle(b,Left,by,Width,bh);Wrapped(g,Text,f,ink,new RectangleF(Left+6,by+(bh-th)/2,Width-12,th+1));}}}}
 /* a part title inside a design (Flexure, Shear, Deflection, Design calculation): 8.5 pt bold teal over a thin rule, between the sub title (8 pt on
    a band) and the 7 pt body (owner, 7 December 2026: "paki check yung formatting ng heading sub heading body") */
 sealed class PartBlock:Block {internal string Text;internal override float Lead{get{return Default;}}internal override float Height(Graphics g){using(var f=ReportPaperScope.MakeFont(8.5f,FontStyle.Bold,GraphicsUnit.Point))return Lead+Measure(g,Text,f,Width)+4+Tight;}
  internal override void Draw(Graphics g,float y){using(var f=ReportPaperScope.MakeFont(8.5f,FontStyle.Bold,GraphicsUnit.Point))using(var t=new SolidBrush(PowTheme.Teal)){float th=Measure(g,Text,f,Width);y+=Lead;Wrapped(g,Text,f,t,new RectangleF(Left,y,Width,th+2));using(var rule=new Pen(Color.FromArgb(176,188,196),0.6f))g.DrawLine(rule,Left,y+th+3,Left+Width,y+th+3);}}}
 sealed class HeadingBlock:Block {internal string Text;internal override float Lead{get{return Section;}}internal override float Height(Graphics g){return Lead+28+Tight;}internal override void Draw(Graphics g,float y){CalculationDocument.Section(g,Text,y+Lead,Width);}}
 sealed class ParagraphBlock:Block {internal string Text;internal bool Muted,Strong;internal override float Height(Graphics g){using(var f=Strong?Bold:Body)return Measure(g,Text,f,Width)+6;}internal override void Draw(Graphics g,float y){using(var f=Strong?Bold:Body)using(var b=new SolidBrush(Muted?PowTheme.Muted:PowTheme.Ink))Wrapped(g,Text,f,b,new RectangleF(Left,y,Width,2000),true);}}
 sealed class FigureBlock:Block {internal float H;internal Action<Graphics,RectangleF> Paint;internal string Caption;internal bool Bare;
  /* the caption wraps to as many lines as it needs (owner: "AVOID NAG OVERLAP YUNG TEXT AT MAY NAHIHIDE"), never cut to one line */
  float CaptionHeight(Graphics g){if(Caption==null)return 0;using(var f=ReportPaperScope.MakeFont(7f,FontStyle.Italic,GraphicsUnit.Point))return (float)Math.Ceiling(g.MeasureString(ReportPaperScope.Shown(Caption),f,(int)Width).Height)+2;}
  internal override float Height(Graphics g){return H+(Caption==null?6:CaptionHeight(g)+6);}
  internal override void Draw(Graphics g,float y){var rect=new RectangleF(Left,y,Width,H);using(var b=new SolidBrush(Color.White))g.FillRectangle(b,rect);var state=g.Save();try{g.SetClip(rect);Paint(g,rect);}finally{g.Restore(state);}if(!Bare)using(var pen=new Pen(PowTheme.Line))g.DrawRectangle(pen,rect.X,rect.Y,rect.Width,rect.Height);
   if(Caption!=null)using(var f=ReportPaperScope.MakeFont(7f,FontStyle.Italic,GraphicsUnit.Point))using(var b=new SolidBrush(PowTheme.Muted))Wrapped(g,Caption,f,b,new RectangleF(Left,y+H+3,Width,CaptionHeight(g)));}}
 sealed class TableBlock:Block {/* calculation-sheet style (owner, 30 November 2026: "PARANG ISANG CONTINUOUS TABLE NAMAN NA ITO"): no header bar, no grid; underlined
    block titles, "item = value" pairs, notes in italics */internal bool Sheet;internal string[] Headers;internal List<string[]> Rows;internal float[] Widths;internal Func<string[],Color?> RowColor;internal int Start,Count=-1;internal int PaintCol=-1;internal float MinRow;internal Action<Graphics,RectangleF,int> Painter;
  internal override bool Splittable{get{return true;}}
  /* heading levels of a sheet title row: "\u0001" heading 1 (teal band), "\u0002" heading 2 (teal, underlined), "\u0003" heading 3 (small, indented) */
  static int Level(string t){return t.Length==0?2:t[0]=='\u0001'?1:t[0]=='\u0003'?3:t[0]=='\u0004'?4:2;}static string Strip(string t){return t.Length>0&&t[0]<'\u0005'?t.Substring(1):t;}
  /* calculation sheet: titles bold teal and underlined, "label = value" with the value in bold, plain lines, notes ("\v") italic and indented */
  void DrawSheet(Graphics g,float y){int end=Count<0?Rows.Count:Math.Min(Rows.Count,Start+Count);float total=Widths.Sum();
   using(var f=Body)using(var b=Bold)using(var it=ReportPaperScope.MakeFont(7f,FontStyle.Italic,GraphicsUnit.Point))using(var ink=new SolidBrush(PowTheme.Ink))using(var muted=new SolidBrush(PowTheme.Muted))using(var teal=new SolidBrush(PowTheme.Teal))using(var rule=new Pen(PowTheme.Teal,0.6f))using(var dots=new Pen(Color.FromArgb(200,206,214),0.5f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dot})
   for(int r=Start;r<end;r++){var row=Rows[r];float rh=RowAt(g,r);
    if(Span(row)){string t=row[0];if(t.StartsWith("\v"))Wrapped(g,t.Substring(1),it,muted,new RectangleF(Left+10,y+1,total-14,rh));else if(Plain(row))Wrapped(g,t.Substring(1),f,ink,new RectangleF(Left+3,y+1,total-6,rh));
     else{int lv=Level(t);t=Strip(t);
      /* heading 1: teal bold text with a full-width teal rule (no band: bands are kept for the group and level titles, owner: "AT ITO");
         heading 2: dark bold text with a short teal underline */
      /* subtle (owner: "MAS SUBTLE"): body size, hairline rules */if(lv==1){Wrapped(g,t,b,teal,new RectangleF(Left,y+4,total,rh));using(var full=new Pen(Color.FromArgb(196,214,210),0.6f))g.DrawLine(full,Left,y+rh-2f,Left+total,y+rh-2f);}
      else if(lv==2){Wrapped(g,t,b,ink,new RectangleF(Left,y+4,total,rh));float ty=y+rh-1.5f;using(var thin=new Pen(Color.FromArgb(210,220,226),0.5f))g.DrawLine(thin,Left,ty,Left+Math.Min(total,g.MeasureString(ReportPaperScope.Shown(t),b).Width+30),ty);}
      else if(lv==3)using(var bi=ReportPaperScope.MakeFont(7f,FontStyle.Bold|FontStyle.Italic,GraphicsUnit.Point))Wrapped(g,t,bi,ink,new RectangleF(Left+8,y+2,total-10,rh));
      else using(var i4=ReportPaperScope.MakeFont(7f,FontStyle.Italic|FontStyle.Underline,GraphicsUnit.Point))Wrapped(g,"› "+t,i4,teal,new RectangleF(Left+16,y+2,total-18,rh));}y+=rh;continue;}
    float x=Left;for(int c=0;c+1<Widths.Length&&c+1<row.Length;c+=2){string label=row[c],val=row[c+1];if(label!=""||val!=""){Wrapped(g,label,f,ink,new RectangleF(x+3,y+1,Widths[c]-6,rh));
      var lw=g.MeasureString(ReportPaperScope.Shown(label),f,(int)(Widths[c]-6));if(val!=""){float ly=y+Math.Min(rh-3,lw.Height-2);g.DrawLine(dots,x+3+Math.Min(Widths[c]-8,lw.Width),ly,x+Widths[c]-2,ly);Wrapped(g,"= "+val,b,ink,new RectangleF(x+Widths[c],y+1,Widths[c+1]-4,rh));}}x+=Widths[c]+Widths[c+1];}
    y+=rh;}}
  /* a row of one cell spans the table: a shaded group title (member / pay item) */
  bool Span(string[] row){return row.Length==1&&Widths.Length>1;}
  /* a spanning row starting with a tab is plain text (a note or a long "item = value" line), not a shaded title */
  static bool Plain(string[] row){return row[0].StartsWith("\t");}
  /* the row heights found when the pages are laid out are the ones drawn (owner, 30 November 2026: "1.3" - the heading after a table sat on its
     last row because the drawing Graphics measured taller rows than the layout did) */
  readonly Dictionary<int,float> heights=new Dictionary<int,float>();float headH=-1;
  float RowAt(Graphics g,int r){float h;if(heights.TryGetValue(r,out h))return h;h=RowHeight(g,Rows[r]);heights[r]=h;return h;}
  float RowHeight(Graphics g,string[] row){if(Sheet&&Span(row)&&!Plain(row)&&!row[0].StartsWith("\v")){int lv=Level(row[0]);if(lv==1)using(var b1=Bold)return Measure(g,Strip(row[0]),b1,Widths.Sum()-20)+8;using(var b=Bold)return Measure(g,Strip(row[0]),b,Widths.Sum()-20)+(lv==2?7:4);}if(Sheet&&Span(row)&&row[0].StartsWith("\v")){using(var f=Body)return Measure(g,row[0].Substring(1),f,Widths.Sum()-14)+2.5f;}if(Span(row)){if(Plain(row))using(var f=Body)return Measure(g,row[0].Substring(1),f,Widths.Sum()-6)+(compactNow?2.5f:5);using(var b=Bold)return Measure(g,row[0],b,Widths.Sum()-6)+(compactNow?3.5f:6);}float h=0;using(var f=Body)for(int c=0;c<Widths.Length&&c<row.Length;c++)h=Math.Max(h,Measure(g,row[c],f,Widths[c]-6));return Math.Max(h+(compactNow?2.5f:5),MinRow);}
  float HeaderHeight(Graphics g){if(Sheet)return 0;if(headH>=0)return headH;float h=0;using(var f=Bold)for(int c=0;c<Widths.Length;c++)h=Math.Max(h,Measure(g,Headers[c],f,Widths[c]-6));return headH=h+6;}
  internal override float Height(Graphics g){float h=HeaderHeight(g);int end=Count<0?Rows.Count:Math.Min(Rows.Count,Start+Count);for(int r=Start;r<end;r++)h+=RowAt(g,r);return h+Tight;}
  /* how many rows from Start fit in the space */
  internal int Fit(Graphics g,float space){float h=HeaderHeight(g)+8;int n=0;for(int r=Start;r<Rows.Count;r++){h+=RowAt(g,r);if(h>space)break;n++;}return n;}
  internal override void Draw(Graphics g,float y){if(Sheet){DrawSheet(g,y);return;}/* table headers on a light teal-gray band with dark text and a teal rule (owner, 30 November 2026: "IBAHIN MO ITO" - the dark header bar looked like the
    column group titles) */float x=Left,hh=HeaderHeight(g);using(var head=new SolidBrush(Color.FromArgb(240,244,245)))g.FillRectangle(head,Left,y,Widths.Sum(),hh);using(var rule=new Pen(Color.FromArgb(176,188,196),0.6f))g.DrawLine(rule,Left,y+hh-0.5f,Left+Widths.Sum(),y+hh-0.5f);using(var hb=new SolidBrush(PowTheme.Ink))using(var f=Bold)for(int c=0;c<Headers.Length;c++){Wrapped(g,Headers[c],f,hb,new RectangleF(x+3,y+3,Widths[c]-6,hh));x+=Widths[c];}y+=hh;
   int end=Count<0?Rows.Count:Math.Min(Rows.Count,Start+Count);using(var f=Body)using(var line=new Pen(PowTheme.Line))for(int r=Start;r<end;r++){var row=Rows[r];float rh=RowAt(g,r);if(Span(row)&&Plain(row)){using(var ink=new SolidBrush(PowTheme.Ink))Wrapped(g,row[0].Substring(1),f,ink,new RectangleF(Left+3,y+2,Widths.Sum()-6,rh));g.DrawLine(line,Left,y+rh,Left+Widths.Sum(),y+rh);y+=rh;continue;}
    if(Span(row)){using(var gb=new SolidBrush(Color.FromArgb(228,234,241)))g.FillRectangle(gb,Left,y,Widths.Sum(),rh);using(var b=Bold)using(var ink=new SolidBrush(PowTheme.Ink))Wrapped(g,row[0],b,ink,new RectangleF(Left+3,y+2,Widths.Sum()-6,rh));g.DrawLine(line,Left,y+rh,Left+Widths.Sum(),y+rh);y+=rh;continue;}
    Color? tint=RowColor==null?null:RowColor(row);if(tint.HasValue)using(var b=new SolidBrush(tint.Value))g.FillRectangle(b,Left,y,Widths.Sum(),rh);else if((r-Start)%2==1)using(var b=new SolidBrush(Color.FromArgb(246,247,249)))g.FillRectangle(b,Left,y,Widths.Sum(),rh);
    x=Left;using(var ink=new SolidBrush(PowTheme.Ink))for(int c=0;c<Widths.Length&&c<row.Length;c++){if(c==PaintCol&&Painter!=null){var st=g.Save();try{var cell=new RectangleF(x+2,y+2,Widths[c]-4,rh-4);g.SetClip(cell);Painter(g,cell,r);}finally{g.Restore(st);}}else Wrapped(g,row[c],f,ink,new RectangleF(x+3,y+2,Widths[c]-6,rh));x+=Widths[c];}g.DrawLine(line,Left,y+rh,Left+Widths.Sum(),y+rh);y+=rh;}}}
 /* a calculation-sheet line (owner, 24 November 2026: "pangit siguro yung table form"): number, member in bold, the formula with its values
    indented under it and the result on the right; a total has a rule above it. No grid. */
 sealed class CalcBlock:Block {internal string No,Label,Text,Result;internal bool Total,Sub;/* no step numbers (owner, 1 December 2026: "hindi na siguro lagyan ng unneccessary no. sa step by step calculation"): No is kept by the callers but not drawn */const float NoW=0,ResW=104,Indent=12;/* on the wide A3 page the line keeps an A4 width so the result stays near its formula */static float W{get{return Math.Min(Width,640);}}
  float LabelH(Graphics g){if(string.IsNullOrEmpty(Label))return 0;using(var b=Bold)return Measure(g,Label,b,W-NoW-ResW-6);}
  float TextH(Graphics g){if(string.IsNullOrEmpty(Text))return 0;using(var f=Total?Bold:Body)return Measure(g,Text,f,W-NoW-Indent-ResW-6);}
  internal override float Height(Graphics g){return LabelH(g)+TextH(g)+(Total?7:compactNow?4:6);}
  internal override void Draw(Graphics g,float y){float y0=y+(Total?4:1);using(var ink=new SolidBrush(PowTheme.Ink))using(var muted=new SolidBrush(PowTheme.Muted)){
   if(Total)using(var pen=new Pen(PowTheme.Ink,.8f))g.DrawLine(pen,Left+NoW,y+1.5f,Left+W,y+1.5f);
   using(var b=Bold){float lh=LabelH(g);if(lh>0)Wrapped(g,Label,b,ink,new RectangleF(Left+NoW,y0,W-NoW-ResW-6,lh+2));
    float ty=y0+lh;float th=TextH(g);if(th>0)using(var f=Total?Bold:Body)Wrapped(g,Text,f,Total?(Brush)ink:ink,new RectangleF(Left+NoW+(string.IsNullOrEmpty(Label)&&!Sub?0:Indent),ty,W-NoW-Indent-ResW-6,th+2));
    if(!string.IsNullOrEmpty(Result)){var fmt=new StringFormat{Alignment=StringAlignment.Far};float ry=th>0?ty+th-Measure(g,Result,b,ResW):y0;ReportPaperScope.Draw(g,Result,b,ink,new RectangleF(Left+W-ResW,Math.Max(y0,ry),ResW,40),fmt);}}}}}
 sealed class CheckBlock:Block {internal string Name,Clause,Governing;internal List<string> Lines;internal double Demand,Capacity,Ratio;internal string Unit;internal bool Ok;
  string Result{get{return "Demand "+Fmt(Demand)+" "+Unit+"   ≤   capacity "+Fmt(Capacity)+" "+Unit+"   →   ratio "+(double.IsInfinity(Ratio)?"∞":Ratio.ToString("0.00"));}}
  static string Fmt(double v){return double.IsInfinity(v)||double.IsNaN(v)?"-":Math.Abs(v)>=100?v.ToString("0.0"):v.ToString("0.00");}
  internal override float Height(Graphics g){float h=20;using(var m=Mono)foreach(var l in Lines)h+=Measure(g,l,m,Width-24)+1;using(var b=Body)h+=Measure(g,Governing,b,Width-24)+Measure(g,Result,b,Width-100)+14;return h+Tight;}
  internal override void Draw(Graphics g,float y){float h=Height(g)-Tight;using(var border=new Pen(Ok?Color.FromArgb(150,190,170):Color.FromArgb(220,120,120)))g.DrawRectangle(border,Left,y,Width,h);using(var bar=new SolidBrush(Ok?Color.FromArgb(232,244,238):Color.FromArgb(252,232,232)))g.FillRectangle(bar,Left,y,Width,18);
   using(var b=Bold)using(var ink=new SolidBrush(PowTheme.Ink)){ReportPaperScope.Draw(g,Name,b,ink,Left+6,y+3);var sz=g.MeasureString(ReportPaperScope.Shown(Clause),b);ReportPaperScope.Draw(g,Clause,b,ink,Left+Width-sz.Width-6,y+3);}
   float yy=y+22;using(var m=Mono)using(var ink=new SolidBrush(PowTheme.Ink))foreach(var l in Lines){Wrapped(g,l,m,ink,new RectangleF(Left+12,yy,Width-24,400));yy+=Measure(g,l,m,Width-24)+1;}
   using(var f=Body)using(var muted=new SolidBrush(PowTheme.Muted)){Wrapped(g,Governing,f,muted,new RectangleF(Left+12,yy+2,Width-24,200));yy+=Measure(g,Governing,f,Width-24)+4;}
   using(var f=Bold)using(var ink=new SolidBrush(PowTheme.Ink))Wrapped(g,Result,f,ink,new RectangleF(Left+12,yy,Width-110,60));
   var badge=new RectangleF(Left+Width-78,yy-2,66,16);using(var b=new SolidBrush(Ok?Color.FromArgb(40,140,90):Color.FromArgb(200,50,50)))g.FillRectangle(b,badge);using(var f=Bold){var t=Ok?"OK":"NOT OK";var sz=g.MeasureString(ReportPaperScope.Shown(t),f);ReportPaperScope.Draw(g,t,f,Brushes.White,badge.X+(badge.Width-sz.Width)/2,badge.Y+1);}}}
 sealed class SignatureBlock:Block {internal string[] Roles;internal override float Height(Graphics g){return 70;}internal override void Draw(Graphics g,float y){float w=Width/Roles.Length;using(var f=Body)using(var muted=new SolidBrush(PowTheme.Muted))using(var pen=new Pen(PowTheme.Ink))for(int k=0;k<Roles.Length;k++){float x=Left+k*w+6;g.DrawLine(pen,x,y+38,x+w-18,y+38);g.DrawString(Roles[k]+"\r\nName, PRC no., date",f,muted,x,y+42);}}}
 /* blank space before a new group (owner, 30 November 2026: "bago magstart ng new group lagyan mo ng enough space"); dropped at the top of a page */
 sealed class SpaceBlock:Block {internal float H;internal override float Height(Graphics g){return H;}internal override void Draw(Graphics g,float y){}}
 sealed class PageBreakBlock:Block {internal override float Height(Graphics g){return 0;}internal override void Draw(Graphics g,float y){}}
 /* ---- authoring ---- */
 /* fixed-width text kept line for line, one block per line so pages break between lines (the RC estimate report format, v16.10.71);
    a line wider than the page is shrunk to fit, never wrapped */
 public RichReport Pre(string text){foreach(var line in (text??"").Replace("\r","").TrimEnd('\n').Split('\n'))blocks.Add(new PreBlock{Text=line});return this;}
 sealed class PreBlock:Block {internal string Text;
  internal override float Height(Graphics g){using(var m=Mono)return m.GetHeight(g)*1.2f;}
  internal override void Draw(Graphics g,float y){if(string.IsNullOrEmpty(Text))return;using(var m=Mono)using(var ink=new SolidBrush(PowTheme.Ink)){var size=g.MeasureString(Text,m,int.MaxValue,StringFormat.GenericTypographic);
    if(size.Width<=Width)g.DrawString(Text,m,ink,Left,y,StringFormat.GenericTypographic);
    else using(var f=new Font(m.FontFamily,m.Size*Width/size.Width,m.Style,m.Unit))g.DrawString(Text,f,ink,Left,y,StringFormat.GenericTypographic);}}}
 public RichReport Heading(string text){blocks.Add(new HeadingBlock{Text=text});return this;}
 public RichReport Part(string text){blocks.Add(new PartBlock{Text=text});return this;}
 public RichReport Paragraph(string text,bool muted=false,bool strong=false){blocks.Add(new ParagraphBlock{Text=text,Muted=muted,Strong=strong});return this;}
 /* a figure drawn in report points on a 72 dpi bitmap 1400 px wide and placed on the page: fonts keep their point size and the result is
    the same on screen, in print and in the PDF */
 internal static Action<Graphics,RectangleF> Raster(Action<Graphics,RectangleF> draw){return (g,rc)=>{if(rc.Width<=1||rc.Height<=1)return;int w=1400;float k=w/rc.Width;int h=Math.Max(1,(int)(rc.Height*k));
  using(var bmp=new Bitmap(w,h)){bmp.SetResolution(72,72);using(var bg=Graphics.FromImage(bmp)){bg.Clear(Color.White);bg.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;bg.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;bg.ScaleTransform(k,k);draw(bg,new RectangleF(0,0,rc.Width,rc.Height));}
   var st=g.Save();g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.DrawImage(bmp,rc);g.Restore(st);}};}
 public RichReport Figure(float height,Action<Graphics,RectangleF> paint,string caption=null){blocks.Add(new FigureBlock{H=height,Paint=paint,Caption=caption});return this;}
 /* a drawing without the figure frame (signatory blocks) */
 public RichReport Bare(float height,Action<Graphics,RectangleF> paint){blocks.Add(new FigureBlock{H=height,Paint=paint,Bare=true});return this;}
 public RichReport Table(string[] headers,IEnumerable<string[]> rows,float[] widths,Func<string[],Color?> rowColor=null){float sum=widths.Sum();var w=widths.Select(x=>x/sum*Width).ToArray();blocks.Add(new TableBlock{Headers=headers,Rows=rows.ToList(),Widths=w,RowColor=rowColor});return this;}
 /* a table with one drawn column (a bar sketch in each row of a bar bending schedule) */
 public RichReport Table(string[] headers,IEnumerable<string[]> rows,float[] widths,int paintColumn,float minRowHeight,Action<Graphics,RectangleF,int> painter,Func<string[],Color?> rowColor=null){float sum=widths.Sum();var w=widths.Select(x=>x/sum*Width).ToArray();blocks.Add(new TableBlock{Headers=headers,Rows=rows.ToList(),Widths=w,RowColor=rowColor,PaintCol=paintColumn,MinRow=minRowHeight,Painter=painter});return this;}
 public RichReport Calc(string no,string label,string text,string result,bool total=false){/* no empty line under the formula */if(text!=null)text=text.TrimEnd('\n','\r',' ');blocks.Add(new CalcBlock{No=no,Label=label,Text=text,Result=result,Total=total});return this;}
 /* a part line under a labelled calculation (one bar of a member): indented like the formula under its label */
 public RichReport CalcPart(string text,string result){if(text!=null)text=text.TrimEnd('\n','\r',' ');blocks.Add(new CalcBlock{No="",Text=text,Result=result,Sub=true});return this;}
 /* a table too wide for A4: it goes on A3 landscape pages between the A4 pages, with its title (widths over the A3 line) */
 public RichReport WideTable(string title,string[] headers,IEnumerable<string[]> rows,float[] widths,Func<string[],Color?> rowColor=null){if(a3)return (title==null?this:Paragraph(title,false,true)).Table(headers,rows,widths,rowColor);
  float sum=widths.Sum(),aw=ContentWidth(true);if(title!=null){Paragraph(title,false,true);blocks[blocks.Count-1].Wide=true;}blocks.Add(new TableBlock{Headers=headers,Rows=rows.ToList(),Widths=widths.Select(x=>x/sum*aw).ToArray(),RowColor=rowColor,Wide=true});return this;}
 /* rows of "label, value" pairs as a calculation sheet (no header bar or grid); one-cell rows: titles, "\t" plain lines, "\v" notes */
 public RichReport Sheet(IEnumerable<string[]> rows,float[] widths){float sum=widths.Sum();blocks.Add(new TableBlock{Sheet=true,Headers=new string[widths.Length],Rows=rows.ToList(),Widths=widths.Select(x=>x/sum*Width).ToArray()});return this;}
 public RichReport KeyValues(IEnumerable<string[]> pairs){return Table(new[]{"Item","Value"},pairs,new float[]{38,62});}
 public RichReport Check(string name,string clause,IEnumerable<string> lines,string governing,double demand,double capacity,string unit,bool ok){blocks.Add(new CheckBlock{Name=name,Clause=clause,Lines=lines.ToList(),Governing=governing,Demand=demand,Capacity=capacity,Ratio=capacity<=0?double.PositiveInfinity:demand/capacity,Unit=unit,Ok=ok});return this;}
 public RichReport SideTab(string text,string round=""){blocks.Add(new TabBlock{Text=text,Round=round??""});if(!tabRound.ContainsKey(text))tabRound[text]=round??"";return this;}
 readonly Dictionary<string,string> tabRound=new Dictionary<string,string>();
 public RichReport GroupTitle(string text){blocks.Add(new TitleBlock{Text=text,Group=true});return this;}
 public RichReport SubTitle(string text){blocks.Add(new TitleBlock{Text=text});return this;}
 /* space before a new group; the group title after it starts a new page when less than GroupRoom is left */
 public RichReport Space(float h=Section){blocks.Add(new SpaceBlock{H=h});return this;}
 public RichReport PageBreak(){blocks.Add(new PageBreakBlock());return this;}
 public RichReport Signatures(params string[] roles){blocks.Add(new SignatureBlock{Roles=roles});return this;}
 /* ---- layout into pages ---- */
 public CalculationDocument Build(){Frame(a3);compactNow=Compact;var doc=new CalculationDocument(title);if(a3)doc.UseA3Landscape();var pages=new List<List<KeyValuePair<Block,float>>>();var wideOf=new List<bool>();var tabsOf=new List<List<string>>();string curTab=null;var tabs=new List<string>();bool wide=false;var page=new List<KeyValuePair<Block,float>>();float y=Top;
  /* measured with the report type (ReportPaperScope.Font) so the page breaks match the drawn pages */
  using(var paperType=new ReportPaperScope())using(var bmp=new Bitmap(10,10))using(var g=Graphics.FromImage(bmp)){g.PageUnit=GraphicsUnit.Point;/* the same text rendering as the drawn pages (CalculationDocument.Draw) */g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   Action newPage=()=>{pages.Add(page);wideOf.Add(wide);tabsOf.Add(tabs);tabs=new List<string>();if(curTab!=null)tabs.Add(curTab);page=new List<KeyValuePair<Block,float>>();y=Top;};
   for(int bi=0;bi<blocks.Count;bi++){var block=blocks[bi];var table=block as TableBlock;if(block is PageBreakBlock){if(page.Count>0)newPage();continue;}
    if(block is SpaceBlock){if(page.Count>0){if(y+block.Height(g)>=Bottom)newPage();else y+=block.Height(g);}continue;}
    /* a group title needs room for the start of its group (its first figure), else it starts the next page */if(block is TitleBlock&&((TitleBlock)block).Group&&page.Count>0&&y+GroupRoom>Bottom)newPage();
    if(block is TabBlock){/* a tab just before a group title that moves to the next page goes with it */if(bi+1<blocks.Count&&blocks[bi+1] is TitleBlock&&((TitleBlock)blocks[bi+1]).Group&&page.Count>0&&y+GroupRoom>Bottom)newPage();curTab=((TabBlock)block).Text;if(page.Count==0)tabs.Clear();if(curTab!=null&&!tabs.Contains(curTab))tabs.Add(curTab);continue;}
    /* A3 blocks start their own page and the A4 blocks after them a new A4 page */if(block.Wide!=wide){if(page.Count>0)newPage();wide=block.Wide;Frame(a3||wide);y=Top;}
    /* a heading stays with the start of what follows it */bool keepNext=block is HeadingBlock||block is TitleBlock||block is PartBlock||block is ParagraphBlock&&((ParagraphBlock)block).Strong&&bi+1<blocks.Count&&blocks[bi+1] is TableBlock;
    /* a heading or a bold table title stays with the start of what follows it (its header and first row) *//* the next block that takes room: side tabs and spaces are skipped (owner, 7 December 2026, "sayang yung space": a section heading was left alone at the foot of a page when a group title followed it through a side tab) */int ni=bi+1;while(ni<blocks.Count&&(blocks[ni] is TabBlock||blocks[ni] is SpaceBlock))ni++;if(keepNext&&ni<blocks.Count&&page.Count>0&&blocks[ni] is TitleBlock&&((TitleBlock)blocks[ni]).Group){if(y+block.Height(g)+GroupRoom>Bottom)newPage();}else if(keepNext&&ni<blocks.Count&&page.Count>0){var next=blocks[ni];var nt=next as TableBlock;float need=block.Height(g)+(nt!=null?new TableBlock{Headers=nt.Headers,Rows=nt.Rows,Widths=nt.Widths,RowColor=nt.RowColor,PaintCol=nt.PaintCol,MinRow=nt.MinRow,Painter=nt.Painter,Start=0,Count=Math.Min(1,nt.Rows.Count)}.Height(g):next.Height(g));if(block is HeadingBlock&&next is ParagraphBlock&&((ParagraphBlock)next).Strong&&ni+1<blocks.Count&&blocks[ni+1] is TableBlock){var t2=(TableBlock)blocks[ni+1];need+=new TableBlock{Headers=t2.Headers,Rows=t2.Rows,Widths=t2.Widths,RowColor=t2.RowColor,PaintCol=t2.PaintCol,MinRow=t2.MinRow,Painter=t2.Painter,Start=0,Count=Math.Min(1,t2.Rows.Count)}.Height(g);}if(y+need>Bottom)newPage();}
    if(table!=null){int start=0;while(start<table.Rows.Count||start==0){var part=new TableBlock{Sheet=table.Sheet,Wide=table.Wide,Headers=table.Headers,Rows=table.Rows,Widths=table.Widths,RowColor=table.RowColor,Start=start,PaintCol=table.PaintCol,MinRow=table.MinRow,Painter=table.Painter};int fit=part.Fit(g,Bottom-y);if(fit==0&&page.Count>0){newPage();fit=part.Fit(g,Bottom-y);}fit=Math.Max(1,fit);part.Count=fit;page.Add(new KeyValuePair<Block,float>(part,y));y+=part.Height(g);start+=fit;if(start>=table.Rows.Count)break;newPage();}continue;}
    float h=block.Height(g);if(y+h>Bottom&&page.Count>0){/* signatures take the paragraph before them along */KeyValuePair<Block,float>? carry=null;if(block is SignatureBlock&&page.Count>1&&page[page.Count-1].Key is ParagraphBlock){carry=page[page.Count-1];page.RemoveAt(page.Count-1);}newPage();if(carry.HasValue){page.Add(new KeyValuePair<Block,float>(carry.Value.Key,y));y+=carry.Value.Key.Height(g);}}/* the space above a title is not kept at the top of a page */float lead=y<=Top+0.01f?block.Lead:0;page.Add(new KeyValuePair<Block,float>(block,y-lead));y+=h-lead;}
   if(page.Count>0){pages.Add(page);wideOf.Add(wide);tabsOf.Add(tabs);}}
  bool big=a3,cmp=Compact;compactNow=false;Frame(a3);
  /* side tabs run on down the edge in the order of the parts, each as long as its text, and wrap to the top (v14.0.11); every round is then stretched
     to the full page height so no blank is left at the bottom (owner, 30 November 2026: "IBALIK MO SA DATI, PERO ISAGAD MO YUNG WIDTH DAPAT MAGKASYA SA
     HEIGHT NG A4 HINDI YUNG NAGIGING BLANGKO YUNG DULO"); the end tabs of a round keep 18 pt for the paper edge */
  var spans=new Dictionary<string,PointF>();var order=new List<string>();foreach(var list in tabsOf)foreach(var t in list)if(!order.Contains(t))order.Add(t);
  if(order.Count>0)using(var paperType=new ReportPaperScope())using(var mb=new Bitmap(10,10))using(var mg=Graphics.FromImage(mb))using(var tf=ReportPaperScope.MakeFont(7f,FontStyle.Bold,GraphicsUnit.Point)){mg.PageUnit=GraphicsUnit.Point;const float H=841.89f;
   /* one size for every tab, from the longest name (owner: "ISANG SIZE LANG YUNG TABS KUNIN MO YUNG PINAKAMALAKI"): as many as fit down the page with
      that name and the 18 pt edge allowance, then stretched equally so a round fills the page height */
   float need=order.Max(t=>mg.MeasureString(ReportPaperScope.Shown(t),tf).Width)+12+18;int per=Math.Max(1,(int)Math.Floor(H/need));float len=H/per;
   for(int k=0;k<order.Count;k++)spans[order[k]]=new PointF((k%per)*len,len);}
  for(int pi=0;pi<pages.Count;pi++){var items=pages[pi];bool w=wideOf[pi]&&!big;if(w)doc.A3Pages.Add(doc.Sheets.Count);
   if(tabsOf[pi].Count>0){if(doc.PageTabs==null)doc.PageTabs=new Dictionary<int,List<KeyValuePair<string,PointF>>>();doc.PageTabs[doc.Sheets.Count]=tabsOf[pi].Select(t=>new KeyValuePair<string,PointF>(t,spans[t])).ToList();}doc.Sheets.Add(g=>{Frame(big||w);compactNow=cmp;foreach(var item in items)item.Key.Draw(g,item.Value);compactNow=false;Frame(big);});}
  if(doc.Sheets.Count==0)doc.Sheets.Add(g=>{});return doc;}
}
}
