using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* POW Studio step 4 opens on a review summary (owner, 4 December 2026, with the POW Studio mockup: "Review your estimate" - cost cards and
   the estimate components): the FRONT PAGE breakdown of expenditures A to I (labels and values read from the sheet), the allotted amount
   and the balance, then the sheets as they print (the other tabs). */
sealed partial class PowWorkbookForm {
 const string SummaryTag="summary";readonly List<Action> summaryRefresh=new List<Action>();
 void AddSummaryPage(){summaryRefresh.Clear();var front=book==null?null:book.Sheet("FRONT PAGE");if(front==null)return;var page=new TabPage("Review summary"){Tag=SummaryTag,BackColor=StudioBack};
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=StudioBack,Padding=new Padding(0,8,10,10)};var stack=new List<Control>();
  var cards=new TableLayoutPanel{Dock=DockStyle.Top,Height=78,ColumnCount=4,BackColor=StudioBack,Padding=new Padding(0,0,0,6)};for(int i=0;i<4;i++)cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
  Func<string,Func<string>,bool,Control> card=(t,v,green)=>{var c=new StudioCard{Title=t,Dock=DockStyle.Fill,Margin=new Padding(0,0,10,0),Compact=true};var l=new Label{Dock=DockStyle.Fill,Font=ReportPaperScope.MakeFont(12f,FontStyle.Bold),ForeColor=green?StudioGreen:StudioInk,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};c.Body.Controls.Add(l);summaryRefresh.Add(()=>l.Text=v());return c;};
  /* rows 48-56 of the FRONT PAGE: A. labor ... I. total construction cost, label in AZ, value in CU */
  var lines=new List<int>();for(int r=40;r<=70;r++){string lab=WbCalc.Text(Val(front,r,52)).Trim(),key=WbCalc.Text(Val(front,r,50)).Trim();if(lab!=""&&System.Text.RegularExpressions.Regex.IsMatch(key,"^[A-Z]\\.$")&&front.Get(r,99)!=null)lines.Add(r);}
  Func<string,int> find=k=>lines.FirstOrDefault(r=>WbCalc.Text(Val(front,r,52)).IndexOf(k,StringComparison.OrdinalIgnoreCase)>=0);
  int direct=find("TOTAL DIRECT COST"),eao=find("(EAO)"),total=lines.Count>0?lines.Last():0;
  cards.Controls.Add(card("TOTAL CONSTRUCTION COST",()=>"₱ "+Money(total>0?Val(front,total,99):null),true));cards.Controls.Add(card("TOTAL DIRECT COST",()=>"₱ "+Money(direct>0?Val(front,direct,99):null),false));
  cards.Controls.Add(card("EAO",()=>"₱ "+Money(eao>0?Val(front,eao,99):null),false));cards.Controls.Add(card("PAY ITEMS WITH QUANTITY",()=>CountItems().ToString(),false));stack.Add(cards);
  stack.Add(SectionTitle("Review your estimate - breakdown of expenditures (FRONT PAGE)"));
  var g=new DataGridView{Dock=DockStyle.Top,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,ReadOnly=true,BackgroundColor=Color.White,BorderStyle=BorderStyle.FixedSingle,GridColor=StudioLine,EnableHeadersVisualStyles=false,
   SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,ColumnHeadersHeight=26,ScrollBars=ScrollBars.None};
  g.ColumnHeadersDefaultCellStyle.BackColor=StudioSoft;g.ColumnHeadersDefaultCellStyle.SelectionBackColor=StudioSoft;g.ColumnHeadersDefaultCellStyle.ForeColor=StudioInk;g.ColumnHeadersDefaultCellStyle.Font=ReportPaperScope.MakeFont(8f,FontStyle.Bold);
  g.DefaultCellStyle.ForeColor=StudioInk;g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(214,232,222);g.DefaultCellStyle.SelectionForeColor=StudioInk;g.RowTemplate.Height=26;
  g.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="",FillWeight=8});g.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="Estimate component",FillWeight=150});g.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="Amount",FillWeight=60});
  g.Columns[2].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;foreach(DataGridViewColumn c in g.Columns)c.SortMode=DataGridViewColumnSortMode.NotSortable;
  var rows=new List<Func<object>>();foreach(int r in lines){int k=r;g.Rows.Add(WbCalc.Text(Val(front,r,50)).Trim(),WbCalc.Text(Val(front,r,52)).Trim(),"");rows.Add(()=>Val(front,k,99));}
  g.Rows.Add("","Allotted amount","");rows.Add(()=>Val(front,16,105));g.Rows.Add("","Balance","");rows.Add(()=>Val(front,38,131));
  foreach(int i in new[]{lines.IndexOf(direct),lines.IndexOf(total)})if(i>=0){g.Rows[i].DefaultCellStyle.BackColor=StudioSoft;g.Rows[i].DefaultCellStyle.Font=ReportPaperScope.MakeFont(9f,FontStyle.Bold);}
  g.Height=g.ColumnHeadersHeight+g.Rows.Count*g.RowTemplate.Height+3;g.VisibleChanged+=(o,e)=>{if(g.Visible)g.ClearSelection();};
  summaryRefresh.Add(()=>{for(int i=0;i<rows.Count;i++)g.Rows[i].Cells[2].Value="₱ "+Money(rows[i]());});stack.Add(g);stack.Add(Gap(10));
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=40,WrapContents=false,BackColor=StudioBack};Action<string,Action> btn=(t,a)=>{var b=new Button{Text=t,AutoSize=true,Height=30,Margin=new Padding(0,0,8,0)};b.Click+=(o,e)=>{try{a();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Program of Works (POW)");}};bar.Controls.Add(b);};
  btn("← Edit quantities",()=>ShowStep(2));btn("Print preview of the sheets",()=>{groups.SelectedIndex=Math.Min(1,groups.TabPages.Count-1);PrintSheets(true);});btn("Print DUPA of items with quantity…",PrintDupas);btn("Goal Seek…",GoalSeekDialog);
  stack.Add(bar);var note=new Label{Dock=DockStyle.Top,Height=22,ForeColor=StudioMuted,Text="The other tabs show each sheet as it prints (Excel page setup). Values come from the same workbook formulas.",UseMnemonic=false};stack.Add(note);
  for(int i=stack.Count-1;i>=0;i--)scroll.Controls.Add(stack[i]);page.Controls.Add(scroll);TabOrder.Insert(groups,0,page);RefreshSummary();}
 int CountItems(){var det=book==null?null:book.Sheet("DETAILED");if(det==null)return 0;int n=0;for(int r=1;r<=det.MaxRow;r++){var code=det.Get(r,2);var q=det.Get(r,51);if(code==null||code.Formula==null||q==null||q.Formula==null)continue;if(string.IsNullOrWhiteSpace(Val(det,r,2) as string))continue;var v=Val(det,r,51);if(v is double&&(double)v!=0)n++;}return n;}
 void RefreshSummary(){foreach(var a in summaryRefresh)try{a();}catch(Exception){}}
}
}
