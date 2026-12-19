using System;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* Owner (19 December 2026, "dapat if nag add row ako anywhere in between dapat nag aauto renumber yung id"): automatic IDs follow the row
   order, typed IDs of another form stay, references in ID columns follow, schedule marks never change. */
class RowIdRenumberTests{static int checks;static void Check(bool b,string why){if(!b)throw new Exception(why);checks++;}
 static string V(DataGridViewRow r,int c){return Convert.ToString(r.Cells[c].Value);}
 static void Main(){
  var g=new DataGridView{AllowUserToAddRows=false};g.Columns.Add("Id","Entry ID");g.Columns.Add("D","Description");
  foreach(var s in new[]{"SL-001|A","SL-002|B","SL-003|C"}){var p=s.Split('|');g.Rows.Add(p[0],p[1]);}
  g.Rows.Insert(1,1);g.Rows[1].Cells[1].Value="new";Func<DataGridViewRow,bool> has=r=>V(r,1)!="";
  var renames=RowIdRenumber.Renumber(g.Rows.Cast<DataGridViewRow>(),r=>V(r,0).Trim(),(r,v)=>r.Cells[0].Value=v,has,RowIdRenumber.Auto("SL"),r=>"SL");
  Check(string.Join(",",g.Rows.Cast<DataGridViewRow>().Select(r=>V(r,0)))=="SL-001,SL-002,SL-003,SL-004","inserted row takes its place: "+string.Join(",",g.Rows.Cast<DataGridViewRow>().Select(r=>V(r,0))));
  Check(renames.Count==2&&renames["SL-002"]=="SL-003"&&renames["SL-003"]=="SL-004","renames old -> new");
  /* a typed ID of another form stays; a blank row without input gets none; a deleted row closes the gap */
  g.Rows[0].Cells[0].Value="MY-ID";g.Rows.Add("","");g.Rows.RemoveAt(2);
  RowIdRenumber.Renumber(g.Rows.Cast<DataGridViewRow>(),r=>V(r,0).Trim(),(r,v)=>r.Cells[0].Value=v,has,RowIdRenumber.Auto("SL"),r=>"SL");
  Check(string.Join(",",g.Rows.Cast<DataGridViewRow>().Select(r=>V(r,0)))=="MY-ID,SL-001,SL-002,","typed ID kept, gap closed, blank row left: "+string.Join(",",g.Rows.Cast<DataGridViewRow>().Select(r=>V(r,0))));
  /* a copied row (repeated automatic ID) gets its own number */
  g.Rows.Insert(2,"SL-001","copy");RowIdRenumber.Renumber(g.Rows.Cast<DataGridViewRow>(),r=>V(r,0).Trim(),(r,v)=>r.Cells[0].Value=v,has,RowIdRenumber.Auto("SL"),r=>"SL");
  Check(string.Join(",",g.Rows.Cast<DataGridViewRow>().Select(r=>V(r,0)))=="MY-ID,SL-001,SL-002,SL-003,","copied row numbered");
  Check(RowIdRenumber.Auto("C").IsMatch("C-001")&&!RowIdRenumber.Auto("C").IsMatch("C-01")&&!RowIdRenumber.Auto("C").IsMatch("CN-001"),"only prefix-nnn (3+ digits) is automatic; C-01 is typed");
  /* a repeated typed ID: kept in BOQ tables (overlap checks read it), numbered where asked (Beam / Slab estimates) */
  var t=new DataGridView{AllowUserToAddRows=false};t.Columns.Add("Id","ID");t.Columns.Add("D","D");t.Rows.Add("A","x");t.Rows.Add("A","y");
  RowIdRenumber.Renumber(t.Rows.Cast<DataGridViewRow>(),r=>V(r,0),(r,v)=>r.Cells[0].Value=v,has,RowIdRenumber.Auto("CUT"),r=>"CUT");Check(V(t.Rows[1],0)=="A","BOQ repeat kept");
  RowIdRenumber.Renumber(t.Rows.Cast<DataGridViewRow>(),r=>V(r,0),(r,v)=>r.Cells[0].Value=v,has,RowIdRenumber.Auto("SL"),r=>"SL",true);Check(V(t.Rows[0],0)=="A"&&V(t.Rows[1],0)=="SL-001","estimate repeat numbered");
  /* references: an ID column follows, all at once; a schedule mark column does not */
  var refs=new DataGridView{AllowUserToAddRows=false};refs.Columns.Add("Bar","Bar ID");refs.Columns.Add("S","Structure ID");refs.Columns.Add(ProgramOfWorksForm.ScheduleMarkColumn,"Schedule mark");refs.Columns.Add("N","Note");
  refs.Rows.Add("PB1","ST-001","ST-001","ST-001");refs.Rows.Add("PB2","ST-002","","");
  var map=new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"ST-001","ST-002"},{"ST-002","ST-003"}};
  RowIdRenumber.RenameReferences(new[]{refs},map);
  Check(V(refs.Rows[0],1)=="ST-002"&&V(refs.Rows[1],1)=="ST-003","references follow without chaining");
  Check(V(refs.Rows[0],2)=="ST-001"&&V(refs.Rows[0],3)=="ST-001","schedule mark and text columns untouched");
  /* Cut & Fill style: the kind stays, the number follows the order */
  var cf=new DataGridView{AllowUserToAddRows=false};cf.Columns.Add("Id","ID");cf.Columns.Add("D","D");cf.Rows.Add("FILL-001","a");cf.Rows.Add("CUT-002","b");cf.Rows.Insert(0,"","x");
  var rx=new System.Text.RegularExpressions.Regex("^(CUT|FILL|CUTFILL)-(\\d+)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  RowIdRenumber.Renumber(cf.Rows.Cast<DataGridViewRow>(),r=>V(r,0),(r,v)=>r.Cells[0].Value=v,has,rx,r=>{var m=rx.Match(V(r,0));return m.Success?m.Groups[1].Value:"CUT";});
  Check(string.Join(",",cf.Rows.Cast<DataGridViewRow>().Select(r=>V(r,0)))=="CUT-001,FILL-002,CUT-003","cut / fill kind kept");
  Console.WriteLine("RowIdRenumberTests: PASS ("+checks+" checks)");}}
