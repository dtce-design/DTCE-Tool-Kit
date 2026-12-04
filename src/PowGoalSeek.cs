using System;using System.Drawing;using System.Globalization;using System.Text.RegularExpressions;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Goal Seek, as Excel's What-If Analysis > Goal Seek (owner, 3 December 2026: "gumawa ka ng way para gumana yung what if analysis ng excel
   sa app"; "Goal seek ang gamitin"): set a formula cell to a value by changing one input cell. The search runs on the whole workbook
   recalculation; up to 100 iterations, a solution within 0.001 as Excel's defaults. OK keeps the value found as a typed input (saved with
   the POW), Cancel puts the input back. */
sealed class GoalSeekResult{public bool Found;public double X,Value;public int Iterations;}
static class GoalSeek {
 internal const int MaxIterations=100;internal const double MaxChange=0.001;
 /* secant steps, falling back to halving once the target is bracketed (rounded / stepped formulas) */
 internal static GoalSeekResult Seek(Func<double,double> f,double x0,double target,int maxIter=MaxIterations,double tol=MaxChange){
  var res=new GoalSeekResult{X=x0};double y0=f(x0);res.Value=y0;double g0=y0-target;int n=1;if(Ok(g0)&&Math.Abs(g0)<=tol){res.Found=true;res.Iterations=n;return res;}
  double bestX=x0,bestY=y0,bestG=Ok(g0)?Math.Abs(g0):double.MaxValue;bool br=false;double a=0,ga=0,b=0,gb=0;
  double x1=x0==0?0.01:x0*1.01,y1=f(x1),g1=y1-target;n++;
  for(;;){if(Ok(g1)&&Math.Abs(g1)<bestG){bestG=Math.Abs(g1);bestX=x1;bestY=y1;}
   if(Ok(g1)&&Math.Abs(g1)<=tol){res.Found=true;res.X=x1;res.Value=y1;res.Iterations=n;return res;}
   if(Ok(g0)&&Ok(g1)&&Math.Sign(g0)!=Math.Sign(g1)){br=true;a=x0;ga=g0;b=x1;gb=g1;}
   else if(br&&Ok(g1)){if(Math.Sign(g1)==Math.Sign(ga)){a=x1;ga=g1;}else{b=x1;gb=g1;}}
   if(n>=maxIter)break;
   double x2;
   if(br){x2=(Ok(g1)&&Ok(g0)&&g1!=g0)?x1-g1*(x1-x0)/(g1-g0):double.NaN;double lo=Math.Min(a,b),hi=Math.Max(a,b);if(!Ok(x2)||x2<=lo||x2>=hi)x2=(a+b)/2;if(hi-lo<=1e-12*Math.Max(1,Math.Abs(hi)))break;}
   else if(!Ok(g1)){x2=(x0+x1)/2;}
   else if(g1==g0){x2=x1+(x1-x0)*4;}
   else{x2=x1-g1*(x1-x0)/(g1-g0);double step=Math.Abs(x2-x1),lim=1e3*Math.Max(1,Math.Abs(x1));if(!Ok(x2))x2=x1+(x1-x0)*4;else if(step>lim)x2=x1+Math.Sign(x2-x1)*lim;}
   x0=x1;g0=g1;x1=x2;y1=f(x1);g1=y1-target;n++;}
  res.Found=false;res.X=bestX;res.Value=bestY;res.Iterations=n;return res;}
 static bool Ok(double v){return !double.IsNaN(v)&&!double.IsInfinity(v);}
 /* "A1", "$A$1", "Sheet!A1" or "'Sheet name'!A1" */
 internal static bool ParseRef(WbBook book,WbSheet current,string text,out WbSheet sheet,out int row,out int col){sheet=null;row=col=0;if(book==null||text==null)return false;var t=text.Trim().TrimStart('=').Replace("$","");
  int bang=t.LastIndexOf('!');string name=bang<0?null:t.Substring(0,bang).Trim();string a1=bang<0?t:t.Substring(bang+1).Trim();
  if(name!=null){if(name.Length>1&&name.StartsWith("'")&&name.EndsWith("'"))name=name.Substring(1,name.Length-2).Replace("''","'");sheet=book.Sheet(name);}else sheet=current;
  return sheet!=null&&Regex.IsMatch(a1,"^[A-Za-z]{1,3}[0-9]+$")&&WbBook.ParseA1(a1.ToUpperInvariant(),out row,out col);}
 internal static string RefText(WbSheet s,int r,int c){string n=s.Name;if(!Regex.IsMatch(n,"^[A-Za-z_][A-Za-z0-9_.]*$"))n="'"+n.Replace("'","''")+"'";return n+"!"+WbBook.ColumnName(c)+r;}
}
sealed partial class PowWorkbookForm {
 /* the cells of the last Goal Seek, offered again next time */
 string seekSet,seekTo,seekBy;
 /* modeless (owner, 4 December 2026: "yung goal seek pwedeng pumunta sa ibang tabs"): the window stays open while other steps, tabs
    and sheets are used; "Selected cell" takes the cell picked last in a sheet or a step 2 table */
 Form seekForm;
 string PickedRef(){if(currentStep==1&&pickSheet!=null)return GoalSeek.RefText(pickSheet,pickRow,pickCol);return selSheet!=null&&selRow>0?GoalSeek.RefText(selSheet,selRow,selCol):"";}
 internal void GoalSeekDialog(){if(book==null||calc==null){AppMessage.Show(this,"The POW workbook is still loading.","Goal Seek");return;}
  if(seekForm!=null&&!seekForm.IsDisposed){seekForm.Activate();return;}
  CommitCellBox();string sel=PickedRef();
  {var f=new Form{Text="Goal Seek",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.Manual,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,Font=Font,AutoScaleMode=AutoScaleMode.Font,ClientSize=new Size(430,200)};
   var grid=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=3,Padding=new Padding(12,12,12,4)};grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
   Func<string,string,TextBox> row=(label,value)=>{grid.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(0,7,8,0)});var box=new TextBox{Text=value,Dock=DockStyle.Fill,Margin=new Padding(0,3,6,3)};grid.Controls.Add(box);
    var use=new Button{Text="Selected cell",AutoSize=true,Margin=new Padding(0,2,0,2)};use.Click+=(s,e)=>{var p=PickedRef();if(p!="")box.Text=p;};if(label=="To value:")use.Visible=false;grid.Controls.Add(use);return box;};
   var setBox=row("Set cell:",IsFormula(sel)?sel:seekSet??sel);var toBox=row("To value:",seekTo??"");var byBox=row("By changing cell:",seekBy??"");
   var note=new Label{Dock=DockStyle.Top,AutoSize=false,Height=34,Padding=new Padding(12,2,12,0),ForeColor=StudioMuted,Text="Set cell: a formula cell. By changing cell: an input cell it depends on. Example: SUM!K40, 'FRONT PAGE'!CU55."};
   var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,FlowDirection=FlowDirection.RightToLeft,AutoSize=true,Padding=new Padding(8)};var cancel=new Button{Text="Close",AutoSize=true};cancel.Click+=(s,e)=>f.Close();var ok=new Button{Text="OK",AutoSize=true};bar.Controls.Add(cancel);bar.Controls.Add(ok);
   f.Controls.Add(note);f.Controls.Add(grid);f.Controls.Add(bar);f.AcceptButton=ok;f.CancelButton=cancel;
   ok.Click+=(s,e)=>{WbSheet ss,bs;int sr,sc,br,bc;double target;
    if(!GoalSeek.ParseRef(book,selSheet,setBox.Text,out ss,out sr,out sc)){AppMessage.Show(f,"Set cell: type a cell such as SUM!K40.","Goal Seek");setBox.Focus();return;}
    var sCell=ss.Get(sr,sc);if(sCell==null||(sCell.Formula==null&&sCell.ArrayMaster==null)){AppMessage.Show(f,"Set cell "+GoalSeek.RefText(ss,sr,sc)+" must contain a formula.","Goal Seek");setBox.Focus();return;}
    if(!double.TryParse(toBox.Text.Trim().Replace(",",""),NumberStyles.Float,CultureInfo.InvariantCulture,out target)){AppMessage.Show(f,"To value: type a number.","Goal Seek");toBox.Focus();return;}
    if(!GoalSeek.ParseRef(book,selSheet,byBox.Text,out bs,out br,out bc)){AppMessage.Show(f,"By changing cell: type a cell such as 'FRONT PAGE'!CU55.","Goal Seek");byBox.Focus();return;}
    var bCell=bs.Get(br,bc);if(PowRateLinks.Locked(bs,br,bc)){AppMessage.Show(f,PowRateLinks.LockedMessage,"Goal Seek");byBox.Focus();return;}if(bCell!=null&&(bCell.Formula!=null||bCell.ArrayMaster!=null||bCell.IsArrayMaster)){AppMessage.Show(f,"By changing cell "+GoalSeek.RefText(bs,br,bc)+" is a formula. Choose an input cell it depends on.","Goal Seek");byBox.Focus();return;}
    seekSet=setBox.Text.Trim();seekTo=toBox.Text.Trim();seekBy=byBox.Text.Trim();f.Close();FinishGoalSeek();};
   f.KeyPreview=true;f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)f.Close();};f.FormClosed+=(s,e)=>{if(seekForm==f)seekForm=null;};seekForm=f;
   var at=PointToScreen(new Point(Math.Max(0,ClientSize.Width-f.Width-30),70));f.Location=at;var owner=TopLevelControl as Form;if(owner!=null)f.Show(owner);else f.Show();}}
 void FinishGoalSeek(){
  WbSheet s1,s2;int r1,c1,r2,c2;double to=double.Parse(seekTo.Replace(",",""),NumberStyles.Float,CultureInfo.InvariantCulture);GoalSeek.ParseRef(book,selSheet,seekSet,out s1,out r1,out c1);GoalSeek.ParseRef(book,selSheet,seekBy,out s2,out r2,out c2);
  GoalSeekResult res;try{Cursor=Cursors.WaitCursor;status.Text="Goal Seek: searching…";status.Refresh();res=RunGoalSeek(s1,r1,c1,to,s2,r2,c2);}finally{Cursor=Cursors.Default;}
  string setAt=GoalSeek.RefText(s1,r1,c1),byAt=GoalSeek.RefText(s2,r2,c2);
  string msg=(res.Found?"Goal Seek found a solution.":"Goal Seek may not have found a solution; the closest value is shown.")+"\n\nSet cell "+setAt+"\nTarget value: "+to.ToString("#,##0.########",CultureInfo.InvariantCulture)+"\nCurrent value: "+res.Value.ToString("#,##0.########",CultureInfo.InvariantCulture)+"\n\n"+byAt+" = "+res.X.ToString("#,##0.##########",CultureInfo.InvariantCulture)+"\n\nOK keeps this value; Cancel puts "+byAt+" back.";
  if(AppMessage.Show(this,msg,"Goal Seek",MessageBoxButtons.OKCancel,res.Found?MessageBoxIcon.Information:MessageBoxIcon.Warning)==DialogResult.OK){SetValue(s2.Name+"!"+WbBook.ColumnName(c2)+r2,res.X);dirty=true;UpdateTitle();Recalculate(byAt);ShowCell();status.Text="Goal Seek: "+byAt+" set to "+res.X.ToString("#,##0.########",CultureInfo.InvariantCulture)+" ("+res.Iterations+" recalculations). "+status.Text;}
  else{Recalculate(null);status.Text="Goal Seek cancelled; "+byAt+" unchanged.";}}
 bool IsFormula(string at){WbSheet s;int r,c;if(!GoalSeek.ParseRef(book,selSheet,at,out s,out r,out c))return false;var cell=s.Get(r,c);return cell!=null&&(cell.Formula!=null||cell.ArrayMaster!=null);}
 /* tries values in the changing cell without recording them as edits; the cell gets its original value back at the end */
 internal GoalSeekResult RunGoalSeek(WbSheet setSheet,int setRow,int setCol,double target,WbSheet bySheet,int byRow,int byCol){
  var cell=bySheet.GetOrAdd(byRow,byCol);object original=cell.Cached;double x0=0;if(original is double)x0=(double)original;else if(original is bool)x0=(bool)original?1:0;else if(original is string){double d;if(double.TryParse(((string)original).Replace(",",""),NumberStyles.Float,CultureInfo.InvariantCulture,out d))x0=d;}
  GoalSeekResult res=null;
  try{WbCalc.RunWithLargeStack(()=>{res=GoalSeek.Seek(x=>{cell.Cached=x;calc.Reset();calc.CalculateAll();var v=calc.CellValue(setSheet,setRow,setCol);return v is double?(double)v:v is bool?((bool)v?1:0):double.NaN;},x0,target);});}
  finally{cell.Cached=original;}
  return res;}
}
}
