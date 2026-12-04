using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* POW Studio step 2 as compact forms and tables (owner, 4 December 2026: "bakit parang excel pa ito tignan"; "ganitong UI, sabi ko yung
   printed file na ang magiging kamukha ng excel file, ganon mismo itsura niya"; "gawin compact lang"; "ano yung blank area sa papa ng
   tabs"): pill tabs Hauling / CMPD / Labor rates / PERR / Indirect Cost, the hauling sheets as forms (PowSheetForm) behind a second row
   of pills, the rate sheets as searchable tables. Cells without a formula are typed in place (white); formulas are computed values
   (grey). Every edit goes to the workbook cell, so DUPA, printing and the Excel-like print preview stay the same. */
sealed partial class PowWorkbookForm {
 readonly FlowLayoutPanel ratePills=new FlowLayoutPanel{Dock=DockStyle.Top,Height=38,WrapContents=false,BackColor=StudioBack,Padding=new Padding(0,2,0,4)};
 readonly Panel rateBody=new Panel{Dock=DockStyle.Fill,BackColor=StudioBack};
 readonly List<Action> rateRefresh=new List<Action>();string rateShown,haulShown;bool refreshingRates;
 /* the cell last picked in a step 2 table, offered by Goal Seek's "Selected cell" */
 WbSheet pickSheet;int pickRow,pickCol;
 static readonly Color InputBack=Color.FromArgb(255,253,244),ComputedBack=Color.White,HeadInk=Color.FromArgb(88,112,98),HeadBack=Color.FromArgb(240,245,239);
 /* POW Studio table look (owner, 4 December 2026: "UI ng POW STUDIO"): no outer black border, horizontal rules only, small uppercase
    headers on a light green band, roomy rows; typed cells keep a cream background */
 internal static void StudioGrid(DataGridView g){g.BorderStyle=BorderStyle.None;g.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;g.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;g.GridColor=StudioLine;
  g.ColumnHeadersDefaultCellStyle.BackColor=HeadBack;g.ColumnHeadersDefaultCellStyle.SelectionBackColor=HeadBack;g.ColumnHeadersDefaultCellStyle.ForeColor=HeadInk;g.ColumnHeadersDefaultCellStyle.Font=ReportPaperScope.MakeFont(7.5f,FontStyle.Bold);
  g.ColumnHeadersDefaultCellStyle.Padding=new Padding(6,0,6,0);g.DefaultCellStyle.Padding=new Padding(6,0,6,0);g.DefaultCellStyle.Font=ReportPaperScope.MakeFont(9f);g.RowTemplate.Height=30;if(g.ColumnHeadersHeight<34)g.ColumnHeadersHeight=34;
  foreach(DataGridViewColumn c in g.Columns)c.HeaderText=(c.HeaderText??"").ToUpperInvariant();foreach(DataGridViewRow r in g.Rows)r.Height=30;
  g.HandleCreated+=(o,e)=>g.BeginInvoke((Action)(()=>{try{if(!g.IsDisposed&&!g.IsCurrentCellInEditMode){g.CurrentCell=null;g.ClearSelection();}}catch(InvalidOperationException){}}));}
 /* a white card with a thin border around a stack of controls (top to bottom) */
 internal static Panel StudioBox(IList<Control> items,int pad=14){var box=new Panel{Dock=DockStyle.Top,BackColor=Color.White,Padding=new Padding(pad)};box.Paint+=(o,e)=>{using(var p=new Pen(StudioLine))e.Graphics.DrawRectangle(p,0,0,box.Width-1,box.Height-1);};
  int h=pad*2;for(int i=items.Count-1;i>=0;i--){var c=items[i];c.Dock=DockStyle.Top;if(c.BackColor==StudioBack)c.BackColor=Color.White;box.Controls.Add(c);h+=c.Height;}box.Height=h;return box;}
 /* page heading as in the mockup: small eyebrow, title, one line of description */
 static Control PageHead(string eyebrow,string title,string text){var p=new Panel{Dock=DockStyle.Top,Height=74,BackColor=StudioBack};
  p.Controls.Add(new Label{Dock=DockStyle.Top,Height=20,Text=text,ForeColor=StudioMuted,UseMnemonic=false,AutoEllipsis=true});p.Controls.Add(new Label{Dock=DockStyle.Top,Height=32,Text=title,ForeColor=StudioInk,Font=ReportPaperScope.MakeFont(15f,FontStyle.Bold),UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft});
  p.Controls.Add(new Label{Dock=DockStyle.Top,Height=18,Text=eyebrow.ToUpperInvariant(),ForeColor=Color.FromArgb(103,133,114),Font=ReportPaperScope.MakeFont(7.5f,FontStyle.Bold),TextAlign=ContentAlignment.BottomLeft});return p;}
 readonly Panel rateHead=new Panel{Dock=DockStyle.Top,Height=74,BackColor=StudioBack};
 static readonly Dictionary<string,string[]> RateHeads=new Dictionary<string,string[]>{{"Hauling",new[]{"Project setup","Hauling","Set each delivery route and transport charge before finalizing your unit costs. Cream boxes are typed; the rest is computed."}},
  {"CMPD",new[]{"Prices","Construction materials prices (CMPD)","Material prices used by every DUPA. Search or pick a group; type a new price where it changed."}},{"Labor rates",new[]{"Rates","Labor rates","Minimum wage and the labor rate computation used by the DUPA."}},
  {"PERR",new[]{"Rates","Equipment rental rates (PERR)","Equipment rates with fuel and lubricant from the CMPD; the rate used is computed."}},{"Indirect Cost",new[]{"Mark-ups","Indirect cost","OCM and profit brackets, VAT and EAO used by the estimate."}}};
 void BuildRatesStep(Panel step){step.Controls.Add(rateBody);step.Controls.Add(new Panel{Dock=DockStyle.Top,Height=6,BackColor=StudioBack});step.Controls.Add(ratePills);step.Controls.Add(rateHead);}
 static readonly string[] RatePages={"Hauling","CMPD","Labor rates","PERR","Indirect Cost"};
 string RateSheet(string page){return page=="Labor rates"?"Labor":page;}
 void FillRates(){ratePills.Controls.Clear();if(book==null)return;
  foreach(var p in RatePages){if(p=="Hauling"?!HaulSheets().Any():book.Sheet(RateSheet(p))==null)continue;string k=p;var pill=new StudioPill{Text=p};pill.Click+=(s,e)=>ShowRatePage(k);ratePills.Controls.Add(pill);}
  var first=ratePills.Controls.OfType<StudioPill>().Select(x=>x.Text).ToList();ShowRatePage(first.Contains(rateShown)?rateShown:first.FirstOrDefault());}
 IEnumerable<WbSheet> HaulSheets(){return book==null?Enumerable.Empty<WbSheet>():book.Sheets.Where(x=>x.Name.StartsWith("Hauling - ",StringComparison.OrdinalIgnoreCase));}
 void ShowRatePage(string name){if(name==null||book==null)return;rateShown=name;foreach(var p in ratePills.Controls.OfType<StudioPill>())p.Active=p.Text==name;string[] hd;if(RateHeads.TryGetValue(name,out hd)){foreach(Control c in rateHead.Controls.Cast<Control>().ToList())c.Dispose();rateHead.Controls.Clear();var ph=PageHead(hd[0],hd[1],hd[2]);ph.Dock=DockStyle.Fill;rateHead.Controls.Add(ph);}
  rateBody.SuspendLayout();try{ClearRateBody();
   if(name=="Hauling")BuildHauling();else if(name=="CMPD")BuildCmpdTable();else if(name=="Labor rates")BuildLabor();else if(name=="PERR")BuildPerr();else BuildIndirect();}
  finally{rateBody.ResumeLayout(true);}RefreshRates();}
 void ClearRateBody(){rateRefresh.Clear();var old=rateBody.Controls.Cast<Control>().ToList();rateBody.Controls.Clear();foreach(var c in old)c.Dispose();}
 internal void RefreshRates(){if(refreshingRates)return;refreshingRates=true;try{foreach(var a in rateRefresh.ToList())a();}finally{refreshingRates=false;}}
 /* ---------- values and edits ---------- */
 static string ShownText(object v){if(v==null)return "";if(v is double){double d=(double)v;if(double.IsNaN(d)||double.IsInfinity(d))return "#NUM!";/* whole numbers below 10 000 without a separator (a year, a count); money-size values to centavos */return Math.Abs(d-Math.Round(d))<1e-9?d.ToString(Math.Abs(d)<10000?"0":"#,##0",CultureInfo.InvariantCulture):d.ToString(Math.Abs(d)>=1000?"#,##0.00":"#,##0.00##",CultureInfo.InvariantCulture);}return WbCalc.Text(v);}
 internal static object Typed(string text,object current){string t=(text??"").Trim();if(t=="")return null;string n=t.Replace(",","").Replace("₱","").Trim();bool pct=n.EndsWith("%");if(pct)n=n.TrimEnd('%').Trim();double d;
  if(double.TryParse(n,NumberStyles.Float,CultureInfo.InvariantCulture,out d)){var cs=current as string;double x;if(cs!=null&&cs.Trim()!=""&&!double.TryParse(cs.Replace(",",""),NumberStyles.Float,CultureInfo.InvariantCulture,out x))return t;return pct?d/100:d;}return t;}
 static string At(WbSheet s,int r,int c){return s.Name+"!"+WbBook.ColumnName(c)+r;}
 bool Editable(WbSheet s,int r,int c){var cell=s.Get(r,c);if(PowRateLinks.Locked(s,r,c))return false;return cell==null||(cell.Formula==null&&cell.ArrayMaster==null&&!cell.IsArrayMaster);}
 void CommitCell(WbSheet s,int r,int c,string text){if(book==null||!Editable(s,r,c))return;string at=At(s,r,c);object v=Typed(text,CurrentValue(at));if(Same(CurrentValue(at),v))return;
  SetValue(at,v);dirty=true;UpdateTitle();Recalculate(at);status.Text=s.Name+" "+WbBook.ColumnName(c)+r+" = "+ShownText(v);}
 /* ---------- a table bound to cells ---------- */
 sealed class CellGridMap{public WbSheet Sheet;public List<int> Rows=new List<int>();public List<int> Cols=new List<int>();public HashSet<int> Headings=new HashSet<int>();public int InheritCol;}
 DataGridView CellGrid(WbSheet s,IList<int> cols,IList<string> heads,IList<int> rows,bool fill,int inheritCol=0,ICollection<int> headings=null,float[] weights=null){
  var map=new CellGridMap{Sheet=s,InheritCol=inheritCol};map.Rows.AddRange(rows);map.Cols.AddRange(cols);if(headings!=null)foreach(var h in headings)map.Headings.Add(h);
  var g=new DataGridView{Dock=fill?DockStyle.Fill:DockStyle.Top,Tag=map,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.FixedSingle,
   GridColor=StudioLine,EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.CellSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,ColumnHeadersHeight=34,
   EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2,ScrollBars=fill?ScrollBars.Both:ScrollBars.None};
  g.ColumnHeadersDefaultCellStyle.BackColor=StudioSoft;g.ColumnHeadersDefaultCellStyle.ForeColor=StudioInk;g.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.True;g.ColumnHeadersDefaultCellStyle.Font=ReportPaperScope.MakeFont(8f,FontStyle.Bold);
  g.ColumnHeadersDefaultCellStyle.SelectionBackColor=StudioSoft;g.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.Single;g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(214,232,222);g.DefaultCellStyle.SelectionForeColor=StudioInk;g.DefaultCellStyle.ForeColor=StudioInk;
  g.RowTemplate.Height=24;
  for(int i=0;i<cols.Count;i++){var col=new DataGridViewTextBoxColumn{HeaderText=heads[i],SortMode=DataGridViewColumnSortMode.NotSortable,FillWeight=weights!=null&&i<weights.Length?weights[i]:100};g.Columns.Add(col);}
  g.Rows.Clear();if(rows.Count>0)g.Rows.Add(rows.Count);
  for(int k=0;k<rows.Count;k++)for(int i=0;i<cols.Count;i++){var cell=g.Rows[k].Cells[i];bool edit=!map.Headings.Contains(rows[k])&&Editable(s,rows[k],cols[i])&&!(inheritCol>0&&cols[i]==inheritCol&&k>0&&Val(s,rows[k],cols[i])==null);
   cell.ReadOnly=!edit;cell.Style.BackColor=map.Headings.Contains(rows[k])?StudioSoft:edit?InputBack:ComputedBack;if(map.Headings.Contains(rows[k]))cell.Style.Font=ReportPaperScope.MakeFont(8.5f,FontStyle.Bold);}
  g.CellEndEdit+=(o,e)=>{if(e.RowIndex<0)return;var c=g.Rows[e.RowIndex].Cells[e.ColumnIndex];CommitCell(s,map.Rows[e.RowIndex],map.Cols[e.ColumnIndex],Convert.ToString(c.Value));RefreshGrid(g);};
  g.CellEnter+=(o,e)=>{if(e.RowIndex>=0){pickSheet=s;pickRow=map.Rows[e.RowIndex];pickCol=map.Cols[e.ColumnIndex];}};
  g.DataError+=(o,e)=>e.ThrowException=false;
  g.DataBindingComplete+=(o,e)=>g.ClearSelection();g.VisibleChanged+=(o,e)=>{if(g.Visible)g.ClearSelection();};
  StudioGrid(g);if(!fill)FitGrid(g);rateRefresh.Add(()=>{if(!g.IsDisposed)RefreshGrid(g);});return g;}
 static void FitGrid(DataGridView g){g.Height=g.ColumnHeadersHeight+g.Rows.Count*g.RowTemplate.Height+3;}
 void RefreshGrid(DataGridView g){var map=g.Tag as CellGridMap;if(map==null||book==null)return;
  for(int k=0;k<map.Rows.Count&&k<g.Rows.Count;k++){if(!g.Rows[k].Visible)continue;for(int i=0;i<map.Cols.Count;i++){var cell=g.Rows[k].Cells[i];if(cell.IsInEditMode)continue;object v=Val(map.Sheet,map.Rows[k],map.Cols[i]);
    if(v==null&&map.InheritCol==map.Cols[i]&&k>0){for(int j=k-1;j>=0&&v==null;j--)v=Val(map.Sheet,map.Rows[j],map.Cols[i]);}
    string t=ShownText(v);if(!Equals(cell.Value,t))cell.Value=t;if(v is double)cell.Style.Alignment=DataGridViewContentAlignment.MiddleRight;}}}
 /* ---------- an input box bound to one cell ---------- */
 Control CellBox(WbSheet s,int r,int c,bool equipment){Control box;
  if(equipment){var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDown,AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems,IntegralHeight=false,MaxDropDownItems=20};
   var perr=book.Sheet("PERR");if(perr!=null){var names=new List<string>();for(int k=3;k<=perr.MaxRow;k++){var n=WbCalc.Text(Val(perr,k,6)).Trim();if(n!=""&&!names.Contains(n))names.Add(n);}cb.Items.AddRange(names.Cast<object>().ToArray());}
   cb.SelectionChangeCommitted+=(o,e)=>BeginInvoke((Action)(()=>CommitCell(s,r,c,cb.Text)));box=cb;}
  else box=new TextBox();
  box.Dock=DockStyle.Top;box.BackColor=InputBack;box.Font=ReportPaperScope.MakeFont(9.5f);box.Leave+=(o,e)=>CommitCell(s,r,c,box.Text);box.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;CommitCell(s,r,c,box.Text);}};
  box.Enter+=(o,e)=>{pickSheet=s;pickRow=r;pickCol=c;};
  rateRefresh.Add(()=>{if(!box.IsDisposed&&!box.Focused)box.Text=ShownText(Val(s,r,c));});return box;}
 /* ---------- Hauling: one pill per hauling sheet ---------- */
 void BuildHauling(){var sheets=HaulSheets().ToList();var pills=new FlowLayoutPanel{Dock=DockStyle.Top,Height=38,WrapContents=false,BackColor=StudioSoft,Padding=new Padding(5,4,5,4)};
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=StudioBack,Padding=new Padding(0,0,12,12)};
  if(!sheets.Any(x=>x.Name==haulShown))haulShown=sheets.Count>0?sheets[0].Name:null;
  foreach(var s in sheets){var p=new StudioPill{Text=s.Name.Substring(10),Small=true,Active=s.Name==haulShown};string n=s.Name;p.Click+=(o,e)=>{haulShown=n;ShowRatePage("Hauling");};pills.Controls.Add(p);}
  rateBody.Controls.Add(scroll);rateBody.Controls.Add(pills);var sheet=book.Sheet(haulShown);if(sheet==null)return;
  var stack=new List<Control>();string heading=WbCalc.Text(Val(sheet,4,1)).Trim();
  stack.Add(new Label{Text=heading==""?sheet.Name:heading.Substring(0,1)+heading.Substring(1).ToLowerInvariant(),Dock=DockStyle.Top,Height=40,Font=ReportPaperScope.MakeFont(12f,FontStyle.Bold),ForeColor=StudioGreen,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false});
  /* one white card per section of the sheet */
  foreach(var sec in PowSheetForm.Parse(sheet)){var card=new List<Control>{SectionTitle(sec.Number+"  "+sec.Title),Gap(8)};
   foreach(var part in sec.Parts){var t=part as PowSheetForm.Table;if(t!=null){card.Add(CellGrid(sheet,t.Columns.Select(c=>c.Col).ToList(),t.Columns.Select(c=>c.Head).ToList(),t.Rows,false,t.InheritCol,null,t.Columns.Select(c=>c.Head=="Unit"?45f:c==t.Columns[0]?150f:100f).ToArray()));card.Add(Gap(12));continue;}
    var it=part as PowSheetForm.Items;if(it!=null){var inputs=it.List.Where(x=>x.Input).ToList();if(inputs.Count>0){card.Add(InputGrid(sheet,inputs));card.Add(Gap(8));}var done=it.List.Where(x=>!x.Input).ToList();if(done.Count>0){card.Add(ComputedTable(sheet,done));card.Add(Gap(12));}continue;}
    var tx=part as PowSheetForm.Text;if(tx!=null){card.Add(InputGrid(sheet,new List<PowSheetForm.Item>{new PowSheetForm.Item{Label=tx.Label,Row=tx.Row,Col=tx.Col,Input=true}}));card.Add(Gap(8));}}
   if(card.Count>2&&card[card.Count-1].Height<=12&&card[card.Count-1] is Panel&&card[card.Count-1].Controls.Count==0)card.RemoveAt(card.Count-1);
   stack.Add(StudioBox(card,14));stack.Add(Gap(14));}
  for(int i=stack.Count-1;i>=0;i--)scroll.Controls.Add(stack[i]);}
 static Control Gap(int h){return new Panel{Dock=DockStyle.Top,Height=h,BackColor=StudioBack};}
 static Control SectionTitle(string text){var l=new Label{Text=text,Dock=DockStyle.Top,Height=26,Font=ReportPaperScope.MakeFont(10.5f,FontStyle.Bold),ForeColor=StudioGreen,TextAlign=ContentAlignment.BottomLeft,UseMnemonic=false,AutoEllipsis=true,Padding=new Padding(0,0,0,3)};
  l.Paint+=(o,e)=>{using(var p=new Pen(StudioLine))e.Graphics.DrawLine(p,0,l.Height-1,l.Width,l.Height-1);};return l;}
 /* typed values three to a row: label, box, unit */
 Control InputGrid(WbSheet s,List<PowSheetForm.Item> list){var grid=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=3,BackColor=Color.White,Padding=new Padding(0,2,0,0)};for(int i=0;i<3;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33f));
  int rowsN=(list.Count+2)/3;for(int i=0;i<rowsN;i++)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,58));grid.Height=rowsN*58+4;
  foreach(var it in list){var cell=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,0,14,2),BackColor=Color.White};string unit=it.Unit==""?"":"  ("+it.Unit+")";
   var lbl=new Label{Text=it.Label+unit,Dock=DockStyle.Top,Height=22,ForeColor=StudioInk,Font=ReportPaperScope.MakeFont(8.75f),AutoEllipsis=true,UseMnemonic=false};var box=CellBox(s,it.Row,it.Col,it.Equipment);
   cell.Controls.Add(box);cell.Controls.Add(lbl);grid.Controls.Add(cell);new ToolTip().SetToolTip(lbl,it.Label+unit+(it.Note==""?"":"\n"+it.Note));}
  return grid;}
 /* computed values: description, value, unit, how */
 Control ComputedTable(WbSheet s,List<PowSheetForm.Item> list){var g=new DataGridView{Dock=DockStyle.Top,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,ReadOnly=true,BackgroundColor=Color.White,BorderStyle=BorderStyle.FixedSingle,
   GridColor=StudioLine,EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,ColumnHeadersHeight=26,ScrollBars=ScrollBars.None};
  g.ColumnHeadersDefaultCellStyle.BackColor=StudioSoft;g.ColumnHeadersDefaultCellStyle.SelectionBackColor=StudioSoft;g.ColumnHeadersDefaultCellStyle.ForeColor=StudioInk;g.ColumnHeadersDefaultCellStyle.Font=ReportPaperScope.MakeFont(8f,FontStyle.Bold);g.DefaultCellStyle.BackColor=ComputedBack;
  g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(214,232,222);g.DefaultCellStyle.SelectionForeColor=StudioInk;g.DefaultCellStyle.ForeColor=StudioInk;g.RowTemplate.Height=24;
  foreach(var h in new[]{"Computed","Value","Unit","Basis"})g.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=h,SortMode=DataGridViewColumnSortMode.NotSortable});
  g.Columns[0].FillWeight=200;g.Columns[1].FillWeight=90;g.Columns[2].FillWeight=70;g.Columns[3].FillWeight=90;g.Columns[1].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;g.Columns[1].DefaultCellStyle.Font=ReportPaperScope.MakeFont(9f,FontStyle.Bold);
  foreach(var it in list)g.Rows.Add(it.Label,"",it.Unit,it.Note);StudioGrid(g);g.Columns[0].HeaderText="COMPUTED VALUE";FitGrid(g);g.VisibleChanged+=(o,e)=>{if(g.Visible)g.ClearSelection();};
  g.CellEnter+=(o,e)=>{if(e.RowIndex>=0&&e.RowIndex<list.Count){pickSheet=s;pickRow=list[e.RowIndex].Row;pickCol=list[e.RowIndex].Col;}};
  rateRefresh.Add(()=>{if(g.IsDisposed)return;for(int i=0;i<list.Count;i++)g.Rows[i].Cells[1].Value=ShownText(Val(s,list[i].Row,list[i].Col));});return g;}
 /* ---------- rate tables ---------- */
 Panel SearchBar(string label,TextBox box,Control extra=null){var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=34,WrapContents=false,BackColor=StudioBack,Padding=new Padding(0,4,0,2)};
  bar.Controls.Add(new Label{Text=label,AutoSize=true,Margin=new Padding(0,6,6,0),ForeColor=StudioMuted});box.Width=260;bar.Controls.Add(box);if(extra!=null){extra.Margin=new Padding(16,6,0,0);bar.Controls.Add(extra);}return bar;}
 static void Filter(DataGridView g,Func<int,bool> keep){var map=g.Tag as CellGridMap;if(map==null)return;g.SuspendLayout();try{g.CurrentCell=null;for(int k=0;k<g.Rows.Count;k++)g.Rows[k].Visible=keep(map.Rows[k]);}finally{g.ResumeLayout();}}
 void BuildCmpdTable(){WbTable t;if(!book.Tables.TryGetValue("Table1237823",out t))return;var s=book.Sheet(t.Sheet);if(s==null)return;
  int mc=t.ColumnIndex("MATERIAL"),uc=t.ColumnIndex("UOM");var cols=new List<int>();var heads=new List<string>();
  foreach(var n in new[]{"MATERIAL|Material","UOM|Unit","OLD PRICE|Old price","VAT NEW|New price (as typed)","PRICE TYPED|Typed price is","NEW PRICE|New price (VAT excl.)","PRICE|Price used","REMARKS1|Source"}){var p=n.Split('|');int c=t.ColumnIndex(p[0]);if(c>0){cols.Add(c);heads.Add(p[1]);}}
  var groupsN=PowRateLinks.CmpdGroups(book);var headings=new HashSet<int>(groupsN.Where(x=>x.R1>t.R1+1).Select(x=>x.R1));
  var rows=Enumerable.Range(t.R1+1,t.R2-t.R1).Where(r=>WbCalc.Text(Val(s,r,mc)).Trim()!="").ToList();
  var g=CellGrid(s,cols,heads,rows,true,0,headings,cols.Select(c=>c==mc?260f:c==uc?55f:90f).ToArray());
  /* PRICE TYPED: pick VAT inclusive / exclusive */
  int vi=cols.IndexOf(PowRateLinks.VatCol);g.CellDoubleClick+=(o,e)=>{if(e.RowIndex<0||e.ColumnIndex!=vi||vi<0)return;var map=(CellGridMap)g.Tag;int r=map.Rows[e.RowIndex];if(headings.Contains(r))return;string now=WbCalc.Text(Val(s,r,PowRateLinks.VatCol));
   CommitCell(s,r,PowRateLinks.VatCol,now==PowRateLinks.VatEx?PowRateLinks.VatIn:PowRateLinks.VatEx);RefreshGrid(g);};
  var list=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.None,Font=ReportPaperScope.MakeFont(9f)};list.Items.Add(AllGroups);foreach(var x in groupsN)list.Items.Add(x);
  var left=new Panel{Dock=DockStyle.Left,Width=230,BackColor=Color.White,Padding=new Padding(8,6,6,6)};left.Controls.Add(list);/* the headings of the CMPD sheet (owner, 4 December 2026: "yung groups ano yun"): a click shows only the materials under that heading */left.Controls.Add(new Label{Dock=DockStyle.Top,Height=36,Text="CMPD SECTIONS\nClick one to show only its materials",ForeColor=StudioMuted,Font=ReportPaperScope.MakeFont(7.5f,FontStyle.Bold)});
  var search=new TextBox{AccessibleName="Search materials"};var note=new Label{AutoSize=true,ForeColor=StudioMuted,Text="Double-click \"Typed price is\" to switch VAT inclusive / exclusive."};
  Action apply=()=>{var grp=list.SelectedItem as PowRateLinks.Group;string q=search.Text.Trim();Filter(g,r=>(grp==null||(r>=grp.R1&&r<=grp.R2))&&(q==""||WbCalc.Text(Val(s,r,mc)).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||headings.Contains(r)&&q==""));RefreshGrid(g);};
  list.SelectedIndexChanged+=(o,e)=>apply();search.TextChanged+=(o,e)=>apply();
  var title=WbCalc.Text(Val(s,1,2)).Trim();var right=new Panel{Dock=DockStyle.Fill,BackColor=StudioBack,Padding=new Padding(8,0,0,0)};right.Controls.Add(g);right.Controls.Add(SearchBar("Search material",search,note));
  if(title!="")right.Controls.Add(new Label{Dock=DockStyle.Top,Height=22,Text=title,ForeColor=StudioGreen,Font=ReportPaperScope.MakeFont(9.5f,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false});
  rateBody.Controls.Add(right);rateBody.Controls.Add(left);}
 void BuildLabor(){var s=book.Sheet("Labor");if(s==null)return;var top=new Panel{Dock=DockStyle.Top,Height=0,BackColor=StudioBack};var stack=new List<Control>();
  var basics=new List<PowSheetForm.Item>();Action<int,int,string> add=(r,c,label)=>{if(s.Get(r,c)!=null)basics.Add(new PowSheetForm.Item{Label=label,Row=r,Col=c,Input=Editable(s,r,c)});};
  add(1,10,"Minimum wage (daily)");add(4,2,"Month");add(4,3,"Year");if(basics.Count>0){stack.Add(InputGrid(s,basics.Where(x=>x.Input).ToList()));stack.Add(Gap(6));}
  WbTable used;if(book.Tables.TryGetValue("Table124",out used)){stack.Add(SectionTitle("Labor rates used in the DUPA"));var rows=Enumerable.Range(used.R1+1,used.R2-used.R1).ToList();stack.Add(CellGrid(s,Enumerable.Range(used.C1,used.C2-used.C1+1).ToList(),used.Columns,rows,false));stack.Add(Gap(6));}
  var box=StudioBox(stack,14);top.Height=box.Height+10;top.Controls.Add(new Panel{Dock=DockStyle.Top,Height=10,BackColor=StudioBack});top.Controls.Add(box);
  WbTable all;var bottom=new Panel{Dock=DockStyle.Fill,BackColor=StudioBack};if(book.Tables.TryGetValue("Table1",out all)&&all.Sheet==s.Name){
   var rows=Enumerable.Range(all.R1+1,all.R2-all.R1).Where(r=>WbCalc.Text(Val(s,r,all.C1+1)).Trim()!="").ToList();var cols=Enumerable.Range(all.C1,all.C2-all.C1+1).ToList();
   var g=CellGrid(s,cols,all.Columns,rows,true,0,null,cols.Select(c=>c==all.C1+1?220f:c==all.C1?60f:80f).ToArray());var search=new TextBox();search.TextChanged+=(o,e)=>{string q=search.Text.Trim();Filter(g,r=>q==""||WbCalc.Text(Val(s,r,all.C1+1)).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||WbCalc.Text(Val(s,r,all.C1+2)).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);RefreshGrid(g);};
   bottom.Controls.Add(g);bottom.Controls.Add(SearchBar("Search labor",search));bottom.Controls.Add(SectionTitle("Labor rate computation (rate per day and per hour)"));}
  rateBody.Controls.Add(bottom);rateBody.Controls.Add(top);}
 void BuildPerr(){var s=book.Sheet("PERR");if(s==null)return;var cols=new List<int>();var heads=new List<string>();
  foreach(var p in new[]{"5|Code","6|Equipment","7|Operated rental rate","8|Operated dry rental rate","9|Flywheel HP","10|Load factor","11|Fuel (L/hr)","13|Fuel cost","16|Oil / lubricant cost","17|Operator","18|Rental with fuel","19|Rental rate used"}){var q=p.Split('|');cols.Add(int.Parse(q[0]));heads.Add(q[1]);}
  var rows=Enumerable.Range(3,Math.Max(0,s.MaxRow-2)).Where(r=>WbCalc.Text(Val(s,r,6)).Trim()!="").ToList();
  var g=CellGrid(s,cols,heads,rows,true,0,null,cols.Select(c=>c==6?240f:c==5?45f:70f).ToArray());var search=new TextBox();
  search.TextChanged+=(o,e)=>{string q=search.Text.Trim();Filter(g,r=>q==""||WbCalc.Text(Val(s,r,6)).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);RefreshGrid(g);};
  var fuel=new Label{AutoSize=true,ForeColor=StudioMuted};rateRefresh.Add(()=>{if(!fuel.IsDisposed)fuel.Text="Fuel "+ShownText(Val(s,6,2))+" /L   ·   Oil "+ShownText(Val(s,7,2))+" /L   ·   Dry rental + fuel used: "+(WbCalc.Text(Val(s,5,2))==""?"-":WbCalc.Text(Val(s,5,2)))+"  (prices from CMPD)";});
  rateBody.Controls.Add(g);rateBody.Controls.Add(SearchBar("Search equipment",search,fuel));}
 /* how the Indirect Cost percentages are applied (owner, 4 December 2026: "yung indirect cost percentages paki check din if pano gumagana") */
 const string IndirectNote="How they are used: the bracket comes from the total direct cost (FRONT PAGE D). OCM + Profit (the Total) is the mark-up of every pay item, "+
  "except Part A / B items with profit only (furniture, O&M of the field office, survey equipment, progress photographs, construction survey, OSH) "+
  "or no mark-up (service vehicles, permits, mobilization, provisional sum, design). VAT = 12 % of direct cost + mark-up, per item. "+
  "EAO is not taken from this sheet: it is the allotted amount x the rate of the Program chosen in step 1 (Other rates below; BEFF 0.5 % by default). "+
  "Every percentage here (brackets, VAT, program rates) can be changed.";
 void BuildIndirect(){var s=book.Sheet("Indirect Cost");if(s==null)return;var stack=new List<Control>();
  stack.Add(StudioBox(new List<Control>{SectionTitle("OCM and profit by estimated direct cost"),Gap(6),CellGrid(s,new[]{2,3,4,5},new[]{"Estimated direct cost","OCM","Profit","Total"},Enumerable.Range(4,4).ToList(),false,0,null,new[]{200f,80f,80f,80f})},16));stack.Add(Gap(14));
  var done=new List<PowSheetForm.Item>();var inputs=new List<PowSheetForm.Item>();
  /* row 16 (EAO 2 %) is not used by any formula: the EAO is the allotted amount x the rate of the Program (Other rates, FRONT PAGE CP55) */
  foreach(int r in new[]{10,12,13,14,15}){var label=WbCalc.Text(Val(s,r,2)).Trim();if(label==""||s.Get(r,3)==null)continue;var it=new PowSheetForm.Item{Label=label,Row=r,Col=3,Input=Editable(s,r,3)};(it.Input?inputs:done).Add(it);}
  var card=new List<Control>{SectionTitle("This project"),Gap(6)};if(inputs.Count>0){card.Add(InputGrid(s,inputs));card.Add(Gap(8));}if(done.Count>0)card.Add(ComputedTable(s,done));card.Add(Gap(8));card.Add(new Label{AutoSize=false,Width=720,Height=118,ForeColor=Color.FromArgb(90,98,110),Text=IndirectNote});stack.Add(StudioBox(card,16));stack.Add(Gap(14));
  WbTable t3;if(book.Tables.TryGetValue("Table3",out t3)&&t3.Sheet==s.Name)stack.Add(StudioBox(new List<Control>{SectionTitle("Other rates"),Gap(6),CellGrid(s,new[]{t3.C1,t3.C1+1},new[]{"Item","Rate"},Enumerable.Range(t3.R1+1,t3.R2-t3.R1).ToList(),false)},16));
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=StudioBack,Padding=new Padding(0,0,12,12)};for(int i=stack.Count-1;i>=0;i--)scroll.Controls.Add(stack[i]);rateBody.Controls.Add(scroll);}
}
/* rounded pill tab */
sealed class StudioPill:Control{bool active,hover;public bool Small;public bool Active{get{return active;}set{active=value;Invalidate();}}
 public StudioPill(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);Cursor=Cursors.Hand;Font=ReportPaperScope.MakeFont(9f);Margin=new Padding(0,0,6,0);}
 protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Size=new Size(TextRenderer.MeasureText(Text,new Font(Font,FontStyle.Bold)).Width+(Small?22:28),Small?28:30);}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent!=null?Parent.BackColor:PowWorkbookForm.StudioBack);var r=new RectangleF(0.5f,0.5f,Width-1.5f,Height-1.5f);
  if(active||hover)using(var path=ModernUi.Rounded(r,7)){using(var b=new SolidBrush(active?(Small?Color.White:PowWorkbookForm.StudioSoft):Color.FromArgb(232,239,234)))g.FillPath(b,path);if(active)using(var p=new Pen(Small?PowWorkbookForm.StudioLine:Color.FromArgb(196,220,204)))g.DrawPath(p,path);}
  using(var f=new Font(Font,active?FontStyle.Bold:FontStyle.Regular))TextRenderer.DrawText(g,Text,f,new Rectangle(0,0,Width,Height),active?PowWorkbookForm.StudioGreen:PowWorkbookForm.StudioInk,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);}}
}
