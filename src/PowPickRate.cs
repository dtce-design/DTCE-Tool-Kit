using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Pick rate (owner, 4 December 2026, on a DUPA editor where "Pick rate" sat under each material name: "di pantay pantay yung pick rate nasa
   baba"; "magopen na lang ng another pop up sana if click"): "saka lang naman lalabas yung pick rate kapag nag add ako material labor or
   equipment"; "kasi yung amount niya linked sa cmpd labor at perr"): the DUPA rows stay one aligned line each and the rows already there stay
   linked as they are. Adding a row (Add material / labor / equipment beside the DUPA list, or a double-click on an empty row of that block)
   opens a pop-up with the rates of that kind (CMPD, Labor or PERR), searchable; the picked name goes into the row (with the CMPD unit for a
   material) and its unit cost is linked to that name, so a later price change in CMPD / Labor / PERR follows. */
sealed partial class PowWorkbookForm {
 sealed class RateChoice{public string Name,Unit,Source;public object Rate;}
 /* a double-click on an empty row of a labor / equipment / material block adds one there */
 bool PickRate(WbSheet s,int r,int c){if(book==null||!PowRateLinks.IsFreeRow(s,r))return false;Select(s,r,c);AddRow(s,r,PowRateLinks.BlockOf(s,r));return true;}
 /* Add material / labor / equipment: the first empty row of that block in the DUPA shown */
 void AddTo(int part){var s=view.Sheet;string kind=part==1?"labor":part==2?"equipment":"material";if(book==null||s==null||!PowRateLinks.IsDupa(s)){AppMessage.Show(this,"Open a DUPA first.","Add "+kind);return;}
  int r=PowRateLinks.FirstFreeRow(s,part);if(r==0){AppMessage.Show(this,"This DUPA has no empty "+kind+" row left"+(s.Cells.Values.Any(x=>x.Col==PowRateLinks.NameCol&&x.Row>20&&x.Formula!=null)?" (it takes its rows from its own list, columns P to T)":"")+".","Add "+kind);return;}
  AddRow(s,r,part);}
 void AddRow(WbSheet s,int r,int part){string kind=part==1?"labor":part==2?"equipment":"material";var list=RateChoices(part);if(list.Count==0){AppMessage.Show(this,"No rates were found in "+(part==1?"Labor":part==2?"PERR":"CMPD")+".","Add "+kind);return;}
  var picked=ShowPicker(list,part,"");if(picked==null)return;
  string at=s.Name+"!"+WbBook.ColumnName(PowRateLinks.NameCol)+r;SetValue(at,picked.Name);if(part==3&&picked.Unit!="")SetValue(s.Name+"!F"+r,picked.Unit);PowRateLinks.Relink(book,s,r);
  dirty=true;UpdateTitle();Recalculate(at);view.Invalidate();Select(s,r,part==3?7:6);
  status.Text=s.Name+" row "+r+": "+picked.Name+" added, unit cost from "+picked.Source+" ("+WbCalc.Text(Val(s,r,PowRateLinks.RateCol))+"). Type its "+(part==3?"quantity in G":"number in F and hours in G")+".";}
 /* names typed by Pick rate (saved with the project or the POW settings) link their unit cost again when the POW opens */
 void RelinkPicked(IEnumerable<string> keys){foreach(var at in keys){int bang=at.LastIndexOf('!');if(bang<0)continue;var s=book.Sheet(at.Substring(0,bang));int r,c;if(s==null||!WbBook.ParseA1(at.Substring(bang+1),out r,out c))continue;if(c==PowRateLinks.NameCol&&PowRateLinks.IsDupa(s))PowRateLinks.Relink(book,s,r);}}
 List<RateChoice> RateChoices(int part){var list=new List<RateChoice>();Func<WbSheet,int,int,string> txt=(s,r,c)=>WbCalc.Text(Val(s,r,c)).Trim();WbTable t;
  if(part==1&&book.Tables.TryGetValue("Table124",out t)){var s=book.Sheet(t.Sheet);int nc=t.ColumnIndex("Classification"),hc=t.ColumnIndex("Hourly Rate");if(s!=null&&nc>0&&hc>0)for(int r=t.R1+Math.Max(1,t.HeaderRows);r<=t.R2;r++){string n=txt(s,r,nc);if(n!="")list.Add(new RateChoice{Name=n,Unit="hr",Rate=Val(s,r,hc),Source="Labor"});}}
  else if(part==2){var s=book.Sheet("PERR");if(s!=null)for(int r=1;r<=s.MaxRow;r++){string n=txt(s,r,6);var v=Val(s,r,19);if(n!=""&&v is double)list.Add(new RateChoice{Name=n,Unit="hr",Rate=v,Source="PERR"});}}
  else if(part==3&&book.Tables.TryGetValue("Table1237823",out t)){var s=book.Sheet(t.Sheet);int mc=t.ColumnIndex("MATERIAL"),uc=t.ColumnIndex("UOM"),pc=t.ColumnIndex("PRICE");if(s!=null&&mc>0&&uc>0&&pc>0)for(int r=t.R1+1;r<=t.R2;r++){string n=txt(s,r,mc),u=txt(s,r,uc);if(n!=""&&u!="")list.Add(new RateChoice{Name=n,Unit=u,Rate=Val(s,r,pc),Source="CMPD"});}}
  /* one line per name (the first, as MATCH takes it) */
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);return list.Where(x=>seen.Add(x.Name)).ToList();}
 RateChoice ShowPicker(List<RateChoice> all,int part,string current){string kind=part==1?"labor":part==2?"equipment":"material";
  using(var f=new Form{Text="Pick rate - "+kind,Width=860,Height=600,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,Font=Font,BackColor=StudioBack,ShowInTaskbar=false}){
   var head=new Label{Dock=DockStyle.Top,Height=30,Text="Search "+(part==1?"Labor":part==2?"PERR":"CMPD")+" and double-click the "+kind+" to use (Enter picks).",ForeColor=StudioMuted,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,0,0)};
   var search=new TextBox{Dock=DockStyle.Top};var top=new Panel{Dock=DockStyle.Top,Height=34,Padding=new Padding(12,4,12,4)};top.Controls.Add(search);
   var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
   foreach(var h in new[]{"Name and specification","Unit","Unit cost","From"})grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=h,SortMode=DataGridViewColumnSortMode.NotSortable});
   grid.Columns[0].FillWeight=260;grid.Columns[1].FillWeight=40;grid.Columns[2].FillWeight=60;grid.Columns[3].FillWeight=40;grid.Columns[2].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
   var wrap=new Panel{Dock=DockStyle.Fill,Padding=new Padding(12,4,12,4)};wrap.Controls.Add(grid);
   var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(12,6,12,6)};var ok=new Button{Text="Use this rate",AutoSize=true,Height=30,DialogResult=DialogResult.OK};var cancel=new Button{Text="Cancel",AutoSize=true,Height=30,DialogResult=DialogResult.Cancel};buttons.Controls.Add(ok);buttons.Controls.Add(cancel);
   f.Controls.Add(wrap);f.Controls.Add(top);f.Controls.Add(head);f.Controls.Add(buttons);f.AcceptButton=ok;f.CancelButton=cancel;
   Action fill=()=>{string q=search.Text.Trim();grid.Rows.Clear();foreach(var x in all){if(q!=""&&x.Name.IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;int i=grid.Rows.Add(x.Name,x.Unit,x.Rate is double?((double)x.Rate).ToString("#,##0.00",System.Globalization.CultureInfo.InvariantCulture):WbCalc.Text(x.Rate),x.Source);grid.Rows[i].Tag=x;
     if(string.Equals(x.Name,current,StringComparison.OrdinalIgnoreCase)){grid.Rows[i].Selected=true;grid.CurrentCell=grid.Rows[i].Cells[0];}}};
   fill();search.TextChanged+=(s,e)=>fill();search.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Down&&grid.Rows.Count>0){grid.Focus();e.SuppressKeyPress=true;}};
   grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0){f.DialogResult=DialogResult.OK;f.Close();}};f.Shown+=(s,e)=>search.Focus();
   if(f.ShowDialog(this)!=DialogResult.OK||grid.CurrentRow==null)return null;return grid.CurrentRow.Tag as RateChoice;}}
}
}
