using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* CMPD by group (owner, 3 December 2026: "i group mo yung CMPD"): a list of the CMPD headings beside the sheet with a search box; a chosen
   group shows only its rows, a search shows the materials whose name has the text. Printing always prints the whole sheet. The PRICE TYPED
   cell (VAT inclusive / VAT exclusive) changes with a double-click. */
sealed partial class PowWorkbookForm {
 readonly Panel cmpdPanel=new Panel{Dock=DockStyle.Left,Width=300,Padding=new Padding(10,8,8,8)};readonly TextBox cmpdSearch=new TextBox{Dock=DockStyle.Top};
 readonly ListBox cmpdList=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false,BorderStyle=BorderStyle.None};
 List<PowRateLinks.Group> cmpdGroups;WbBook cmpdBook;PowRateLinks.Group cmpdShown;string cmpdQuery="";bool printingNow;
 const string AllGroups="All materials";
 void InitCmpd(){cmpdList.Font=ReportPaperScope.MakeFont(9f);cmpdList.ItemHeight=22;cmpdSearch.AccessibleName="Search materials";
  cmpdPanel.Controls.Add(cmpdList);cmpdPanel.Controls.Add(new Panel{Dock=DockStyle.Top,Height=8});cmpdPanel.Controls.Add(cmpdSearch);cmpdPanel.Controls.Add(new Label{Dock=DockStyle.Top,Height=24,Text="CMPD groups - search a material",ForeColor=PowTheme.Muted,TextAlign=ContentAlignment.MiddleLeft});
  cmpdList.SelectedIndexChanged+=(s,e)=>{cmpdShown=cmpdList.SelectedItem as PowRateLinks.Group;Refilter();};
  cmpdSearch.TextChanged+=(s,e)=>{cmpdQuery=cmpdSearch.Text.Trim();Refilter();};}
 bool IsCmpd(WbSheet s){WbTable t;return s!=null&&book!=null&&book.Tables.TryGetValue("Table1237823",out t)&&string.Equals(t.Sheet,s.Name,StringComparison.OrdinalIgnoreCase);}
 /* shows the group list beside the CMPD sheet only */
 void PlaceCmpd(Control page,WbSheet s){if(!IsCmpd(s)){if(cmpdPanel.Parent!=null)cmpdPanel.Parent.Controls.Remove(cmpdPanel);return;}
  if(cmpdBook!=book){cmpdBook=book;cmpdGroups=PowRateLinks.CmpdGroups(book);cmpdList.BeginUpdate();cmpdList.Items.Clear();cmpdList.Items.Add(AllGroups);foreach(var g in cmpdGroups)cmpdList.Items.Add(g);cmpdList.EndUpdate();cmpdShown=null;cmpdList.SelectedIndex=0;}
  if(cmpdPanel.Parent!=page)page.Controls.Add(cmpdPanel);}
 void Refilter(){if(view.Sheet!=null&&IsCmpd(view.Sheet)){var s=view.Sheet;view.Sheet=s;}}
 /* rows of the CMPD outside the chosen group or search are left out on screen */
 bool CmpdHidden(WbSheet s,int r){if(printingNow||(cmpdShown==null&&cmpdQuery=="")||!IsCmpd(s))return false;WbTable t=book.Tables["Table1237823"];if(r<=t.R1||r>t.R2)return false;
  if(cmpdShown!=null&&(r<cmpdShown.R1||r>cmpdShown.R2))return true;
  if(cmpdQuery!=""){var c=s.Get(r,t.ColumnIndex("MATERIAL"));string n=c==null?"":Convert.ToString(c.Cached);return n.IndexOf(cmpdQuery,StringComparison.OrdinalIgnoreCase)<0;}return false;}
 /* PRICE TYPED: double-click switches VAT inclusive / exclusive */
 bool ToggleVat(WbSheet s,int r,int c){if(!PowRateLinks.IsVatCell(book,s,c))return false;WbTable t=book.Tables["Table1237823"];if(r<=t.R1||r>t.R2)return false;var cell=s.Get(r,c);if(cell==null||cell.Cached==null)return false;
  string now=Convert.ToString(cell.Cached);Apply(s,r,c,now==PowRateLinks.VatEx?PowRateLinks.VatIn:PowRateLinks.VatEx);ShowCell();return true;}
 static object VatValue(object value){string v=Convert.ToString(value??"").Trim();return v.IndexOf("ex",StringComparison.OrdinalIgnoreCase)>=0||v.Equals("no",StringComparison.OrdinalIgnoreCase)||v.Equals("n",StringComparison.OrdinalIgnoreCase)?PowRateLinks.VatEx:PowRateLinks.VatIn;}
}
}
