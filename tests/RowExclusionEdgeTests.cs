using System;using System.Collections.Generic;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
// Owner (1 December 2026, "paki check yung automatic sync, yung pag exclude, siguraduhin lahat yun tama"): a row left out of the totals
// (the box beside its x) keeps everything that names it - its wall openings, its formulas, its automatic ID, its truss schedule - and
// raises no issue of its own; pasting skips it and copying gives the inputs it shows.
class RowExclusionEdgeTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static T Get<T>(object o,string name){return (T)typeof(ProgramOfWorksForm).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 static object Call(object o,string name,params object[] args){return typeof(ProgramOfWorksForm).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,args);}
 static void Include(ProgramOfWorksForm f,DataGridViewRow r,bool on){Call(f,"SetRowIncluded",r,on);}
 static double Boq(ProgramOfWorksForm f,string key){return f.BackupQuantities().Where(d=>d.Key.StartsWith(key,StringComparison.Ordinal)).Sum(d=>d.Quantity);}
 static DataGridViewRow Wall(DataGridView w,string id,string width){var r=w.Rows[w.Rows.Add()];if(id!=null)r.Cells[0].Value=id;r.Cells[1].Value="Wall";r.Cells[2].Value=width;r.Cells[3].Value="3";r.Cells[4].Value="1";r.Cells[18].Value="150";return r;}
 static DataGridViewRow Opening(DataGridView g,string id){var o=g.Rows[g.Rows.Add()];o.Cells[0].Value=id;o.Cells[3].Value="Opening";o.Cells[4].Value="1";o.Cells[5].Value="1";o.Cells[6].Value="2";return o;}
 [STAThread]static void Main(){AccessCodes.Granted=true;string xml;
  /* 1, 7: openings of an excluded wall stay assigned and are saved; an excluded opening gives no issue and other walls keep their deductions */
  using(var f=new ProgramOfWorksForm()){var w=Get<DataGridView>(f,"walls");Wall(w,"W001","10");var w2=Wall(w,"W002","5");var g=Get<DataGridView>(f,"wood");Opening(g,"OPEN-1");var o2=Opening(g,"OPEN-2");
   var links=Get<List<OpeningLink>>(f,"openingAssignments");links.Add(new OpeningLink{Wall="W001",Schedule="OPEN-1",Quantity=1});links.Add(new OpeningLink{Wall="W002",Schedule="OPEN-2",Quantity=1});f.Recalculate();
   Check(Convert.ToString(w.Rows[0].Cells[8].Value)=="1.00"&&Convert.ToString(w2.Cells[8].Value)=="1.00","Both walls deducted");
   Include(f,o2,false);Check(f.WorksValidationIssues().Count==0&&Convert.ToString(w.Rows[0].Cells[8].Value)=="1.00"&&links.Count==2,"An excluded opening: no issue, the other wall keeps its deduction, the link is kept");
   Include(f,o2,true);Check(Convert.ToString(w2.Cells[8].Value)=="1.00","Included opening deducted again");
   Include(f,w2,false);Check(f.WorksValidationIssues().Count==0&&links.Count==2,"An excluded wall: no issue, its opening stays assigned");
   xml=f.WorksProjectXml();Check(System.Text.RegularExpressions.Regex.IsMatch(xml,"wall=\"W002\""),"The excluded wall's opening is saved");}
  using(var f=new ProgramOfWorksForm()){f.OpenProjectXml(xml);f.Recalculate();var w=Get<DataGridView>(f,"walls");Include(f,w.Rows[1],true);
   Check(Convert.ToString(w.Rows[1].Cells[8].Value)=="1.00"&&Get<List<OpeningLink>>(f,"openingAssignments").Count==2,"Reopened and included: the wall's opening is deducted again");}
  /* 2: formulas survive exclude, save and include */
  using(var f=new ProgramOfWorksForm()){GridFormulas.AttachAll(f);var w=Get<DataGridView>(f,"walls");var r=Wall(w,"W001","=2+3");f.Recalculate();
   Check(GridFormulas.Formula(r.Cells[2])=="=2+3","Formula typed");Include(f,r,false);xml=f.WorksProjectXml();Check(xml.Contains("f2=\"=2+3\""),"Formula saved while the row is excluded");
   Include(f,r,true);Check(GridFormulas.Formula(r.Cells[2])=="=2+3"&&Convert.ToString(r.Cells[2].Value)=="5","Formula kept after include");}
  using(var f=new ProgramOfWorksForm()){GridFormulas.AttachAll(f);f.OpenProjectXml(xml);var w=Get<DataGridView>(f,"walls");Check(GridFormulas.Formula(w.Rows[0].Cells[2])=="=2+3","Formula of an excluded row kept when the file is opened");}
  /* 3: a new row does not take the ID of an excluded row */
  using(var f=new ProgramOfWorksForm()){var w=Get<DataGridView>(f,"walls");Wall(w,null,"10");var second=Wall(w,null,"5");f.Recalculate();Include(f,second,false);var third=Wall(w,null,"7");f.Recalculate();
   Check(Convert.ToString(third.Cells[0].Value)!="W002","New wall does not reuse the excluded wall's ID");Include(f,second,true);Check(f.WorksValidationIssues().Count==0,"No duplicate ID after include");}
  /* 4: truss schedule rows left out of the totals follow their schedule */
  using(var f=new ProgramOfWorksForm()){var g=Get<DataGridView>(f,"steelAngles");string prof=SteelCatalog.Profiles.First(p=>p.Kind=="Angle bar").Name;
   var t=new TrussType{Mark="T-1"};t.Members.Add(new TrussMember{Name="Top chord",Profile=prof,Length=3,Qty=2});t.Members.Add(new TrussMember{Name="Web",Profile=prof,Length=1,Qty=4});f.TrussTypes.Add(t);
   Call(f,"ApplyTrussType",t,null);f.Recalculate();Include(f,g.Rows[0],false);t.Trusses=2;Call(f,"ApplyTrussType",t,"T-1");f.Recalculate();
   Func<int> rows=()=>g.Rows.Cast<DataGridViewRow>().Count(r=>!r.IsNewRow);
   Check(rows()==2&&g.Rows.Cast<DataGridViewRow>().Count(r=>r.HeaderCell.Tag is RowExclusion)==1,"Editing the truss type keeps one row per member and the member left out");
   var left=g.Rows.Cast<DataGridViewRow>().First(r=>r.HeaderCell.Tag is RowExclusion);Include(f,left,true);
   Check(rows()==2&&Convert.ToString(left.Cells["SteelUnitsPerSet"].Value)=="2","Included member row follows the edited schedule, no duplicate");
   Include(f,g.Rows[0],false);f.TrussTypes.Remove(t);Call(f,"ApplyTrussType",null,"T-1");Check(rows()==0,"Deleting the truss type removes its excluded rows too");}
  /* 5, 9: paste skips an excluded row; copy gives its held inputs */
  using(var f=new ProgramOfWorksForm()){var w=(WorksDataGridView)Get<DataGridView>(f,"walls");Wall(w,"W001","10");var second=Wall(w,"W002","5");f.Recalculate();Include(f,second,false);
   using(var host=new Form()){host.Controls.Add(w);host.Show();Application.DoEvents();
    w.CurrentCell=w.Rows[0].Cells[1];w.ClearSelection();w.Rows[0].Cells[1].Selected=true;var result=GridClipboard.PasteText(w,"Wall\t8\t150\t3\t1\r\nWall B\t9\t150\t3\t1\r\n");f.Recalculate();
    /* the five pasted values of the excluded row are skipped (other cells of the first row may also be refused by their column - the Windows grid refused one more than Mono) and the excluded row stays blank, so it is not counted */Check(result[1]>=5&&Enumerable.Range(1,4).All(k=>Convert.ToString(second.Cells[k].Value)==""),"Paste skips the excluded row and counts it as skipped ("+result[0]+"/"+result[1]+")");
    Include(f,second,true);Check(Convert.ToString(second.Cells[2].Value)=="5","The excluded row keeps its own inputs");
    Include(f,second,false);w.ClearSelection();second.Cells[2].Selected=true;Check(GridClipboard.CopyText(w)=="5","Copy of an excluded row gives the value it shows");
    host.Controls.Remove(w);}}
  /* 6: structure members and bars: an excluded member row, and the members of an excluded structure, raise no issue */
  using(var f=new ProgramOfWorksForm()){var ch=Get<DataGridView>(f,"plumbingChambers");var c=ch.Rows[ch.Rows.Add()];c.Cells[0].Value="ST-001";c.Cells[1].Value="Septic";c.Cells[2].Value="Septic Vault, CHB";
   var m=Get<DataGridView>(f,"plumbingMembers");var mr=m.Rows[m.Rows.Add()];mr.Cells[0].Value="M1";mr.Cells[1].Value="ST-001";mr.Cells[3].Value="Wall";var blank=m.Rows[m.Rows.Add()];blank.Cells[0].Value="M2";blank.Cells[1].Value="X";
   var rb=Get<DataGridView>(f,"plumbingRebar");var br=rb.Rows[rb.Rows.Add()];br.Cells[0].Value="PB1";br.Cells[1].Value="ST-001";br.Cells[2].Value="Base bars";
   Include(f,blank,false);Include(f,c,false);f.Recalculate();var issues=f.WorksValidationIssues();
   Check(!issues.Any(i=>i.StartsWith("Structure member")||i.StartsWith("Plumbing rebar")||i.StartsWith("Plumbing structure")),"No issue from an excluded structure or member row: "+string.Join(" ; ",issues));}
  /* 10 (owner, 4 December 2026, "bat kapag naguncheck or excluded di nagzezero qty"): an excluded row shows its computed quantities as 0,
     its inputs and ID as typed, and adds nothing to the BOQ; included again, it shows its quantities */
  using(var f=new ProgramOfWorksForm()){var w=Get<DataGridView>(f,"walls");var r=Wall(w,"W001","10");f.Recalculate();
   Func<string,string> shown=h=>Convert.ToString(r.Cells[w.Columns.Cast<DataGridViewColumn>().First(c=>c.HeaderText==h).Index].FormattedValue);
   Check(shown("Net CHB m2")=="30.00"&&shown("CHB pcs")=="375"&&shown("Net plaster m2")=="60.00"&&Boq(f,"Masonry Works|CHB 150 mm")==30,"Included wall quantities");
   Include(f,r,false);
   Check(shown("Net CHB m2")=="0.00"&&shown("CHB pcs")=="0"&&shown("Gross m2")=="0.00"&&shown("Net plaster m2")=="0.00"&&shown("Masonry paint m2")=="0.00","Excluded wall shows 0 quantities: "+shown("Net CHB m2")+" / "+shown("CHB pcs"));
   Check(shown("Wall ID (auto)")=="W001"&&shown("Width m")=="10"&&shown("Status")=="Excluded from totals","Excluded wall keeps its ID and inputs shown");
   Check(Boq(f,"Masonry Works|CHB 150 mm")==0&&Boq(f,"Finishing Works|Net plaster")==0,"Excluded wall adds nothing to the BOQ");
   Include(f,r,true);Check(shown("Net CHB m2")=="30.00"&&Boq(f,"Masonry Works|CHB 150 mm")==30,"Included again: quantities back");
   var ls=Get<DataGridView>(f,"plumbingLs");var p=ls.Rows[ls.Rows.Add()];p.Cells[2].Value="Septic tank";p.Cells[3].Value="2";p.Cells[5].Value="lot";f.Recalculate();Include(f,p,false);
   Check(Convert.ToString(p.Cells[3].FormattedValue)=="0"&&Convert.ToString(p.Cells[2].FormattedValue)=="Septic tank","Excluded pay item shows Quantity 0: "+Convert.ToString(p.Cells[3].FormattedValue));
   var steel=Get<DataGridView>(f,"steelAngles");Check(!ProgramOfWorksForm.IsExcludedQuantity(steel.Columns.Cast<DataGridViewColumn>().First(c=>c.HeaderText=="Unit mass kg/m")),"A unit mass is not a quantity");}
  Console.WriteLine("PASS: "+checks+" row exclusion edge checks (openings, formulas, IDs, truss schedules, paste / copy, structures, zero quantities)");}
}
