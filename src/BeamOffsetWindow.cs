using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Beam Offsets (STAAD) workspace (owner, 29 November 2026: "another workspace ... upload staad file tapos magoffset yung mga beams tapos copy yung offset sa
   staad na lang"; "Hiwalay na workspace card"): open the .std, the top-of-beam and rigid-end offsets are automatic (each can be turned off), tick
   many beams at once to make them eccentric, copy the MEMBER OFFSET block into STAAD. */
sealed class BeamOffsetForm:Form {
 readonly TextBox model=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9f),MaxLength=0,Dock=DockStyle.Fill};
 readonly TextBox output=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9.5f),MaxLength=0,ReadOnly=true,Dock=DockStyle.Fill,BackColor=Color.White};
 readonly DataGridView grid=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=true};
 readonly CheckBox top=new CheckBox{Text="Top of beam = floor level (drop by half the depth)",AutoSize=true,Checked=true},rigid=new CheckBox{Text="Rigid ends at the column faces",AutoSize=true,Checked=true};
 readonly Label status=new Label{Dock=DockStyle.Bottom,Height=40,Padding=new Padding(10,6,10,4),ForeColor=PowTheme.Muted};
 List<OffsetBeam> beams=new List<OffsetBeam>();StaadModel staad;bool filling;
 public BeamOffsetForm(){AppBrand.Apply(this);Text="Beam Offsets (STAAD)";ClientSize=new Size(1280,800);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(8,6,8,0),WrapContents=true};
  Action<string,Action> btn=(t,a)=>{var b=new Button{Text=t,AutoSize=true,Height=32};b.Click+=(s,e)=>{try{a();}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=ex.Message;}};bar.Controls.Add(b);};
  btn("Open .std file…",OpenStd);btn("Read the pasted model",Read);btn("Eccentric: selected beams",()=>SetEccentric(true,0));foreach(var ax in new[]{"+X","-X","+Z","-Z"}){var name=ax+" side";btn("Selected → "+name,()=>SetEccentricSide(name));}btn("Not eccentric",()=>SetEccentric(false,0));
  btn("Copy MEMBER OFFSET",()=>{if(output.Text.Length>0){Clipboard.SetText(output.Text);status.ForeColor=PowTheme.Teal;status.Text="MEMBER OFFSET copied: paste it into the STAAD input after MEMBER PROPERTY.";}});
  bar.Controls.Add(top);bar.Controls.Add(rigid);top.CheckedChanged+=(s,e)=>Generate();rigid.CheckedChanged+=(s,e)=>Generate();
  foreach(var h in new[]{"Eccentric","Beam","Node A","Node B","Level","Length","b × h","Column at A (along / across)","Column at B (along / across)","Side","START offset (x y z)","END offset (x y z)","Note"})
   grid.Columns.Add(h=="Eccentric"?(DataGridViewColumn)new DataGridViewCheckBoxColumn{Name=h,HeaderText=h,FillWeight=45}:h=="Side"?(DataGridViewColumn)new DataGridViewComboBoxColumn{Name=h,HeaderText="Eccentric side",FlatStyle=FlatStyle.Flat,DisplayStyleForCurrentCellOnly=false,FillWeight=120}:new DataGridViewTextBoxColumn{Name=h,HeaderText=h,ReadOnly=true});
  grid.DataError+=(s,e)=>{e.ThrowException=false;};GridAppearance.Apply(grid);grid.CellValueChanged+=(s,e)=>{if(filling||e.RowIndex<0)return;var b=beams[e.RowIndex];if(e.ColumnIndex==0){b.Eccentric=Convert.ToBoolean(grid.Rows[e.RowIndex].Cells[0].Value);}else if(grid.Columns[e.ColumnIndex].Name=="Side"){string v=Convert.ToString(grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value);b.Side=v==BeamOffsets.SideName(staad,b,1)?1:v==BeamOffsets.SideName(staad,b,-1)?-1:0;b.Eccentric=true;}else return;Fill();Generate();};
  grid.CurrentCellDirtyStateChanged+=(s,e)=>{if(grid.IsCurrentCellDirty&&(grid.CurrentCell is DataGridViewCheckBoxCell||grid.CurrentCell is DataGridViewComboBoxCell))grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
  var tabs=new NavigationTabs{Dock=DockStyle.Fill};var p1=new TabPage("STAAD model (.std)");p1.Controls.Add(model);var p2=new TabPage("Beams");p2.Controls.Add(grid);var p3=new TabPage("MEMBER OFFSET for STAAD");p3.Controls.Add(output);
  tabs.TabPages.Add(p1);tabs.TabPages.Add(p2);tabs.TabPages.Add(p3);Controls.Add(tabs);Controls.Add(bar);Controls.Add(status);
  status.Text="Open the .std file. Then make beams eccentric: select many rows and use \"Eccentric: selected beams\" (outside), or pick the side of each beam (+X / -X / +Z / -Z) in \"Eccentric side\"; copy the MEMBER OFFSET block.";}
 void OpenStd(){using(var d=new OpenFileDialog{Filter="STAAD input (*.std)|*.std|All files|*.*"}){if(d.ShowDialog(this)!=DialogResult.OK)return;model.Text=File.ReadAllText(d.FileName);}Read();}
 internal void Read(){List<string> notes;beams=BeamOffsets.Beams(model.Text,out staad,out notes);Fill();Generate();status.ForeColor=notes.Count>0?Color.DarkGoldenrod:PowTheme.Teal;status.Text=beams.Count+" beams read."+(notes.Count>0?" "+string.Join(" ",notes):"");}
 internal void SetEccentric(bool on,int side){var rows=grid.SelectedRows.Cast<DataGridViewRow>().Select(r=>r.Index).ToList();if(rows.Count==0&&grid.CurrentRow!=null)rows.Add(grid.CurrentRow.Index);foreach(var i in rows){beams[i].Eccentric=on;beams[i].Side=on?side:0;}Fill();Generate();}
 /* many beams to one global side at once; beams that run along that axis are left as they are */
 internal void SetEccentricSide(string name){var rows=grid.SelectedRows.Cast<DataGridViewRow>().Select(r=>r.Index).ToList();if(rows.Count==0&&grid.CurrentRow!=null)rows.Add(grid.CurrentRow.Index);int n=0;
  foreach(var i in rows){var b=beams[i];foreach(var k in new[]{1,-1})if(BeamOffsets.SideName(staad,b,k)==name){b.Eccentric=true;b.Side=k;n++;}}Fill();Generate();status.ForeColor=PowTheme.Teal;status.Text=n+" beams made eccentric to the "+name+(n<rows.Count?" ("+(rows.Count-n)+" run along that axis and were left as they are)":"")+".";}
 internal void SetEccentric(IEnumerable<int> members,int side){var set=new HashSet<int>(members);foreach(var b in beams)if(set.Contains(b.No)){b.Eccentric=true;b.Side=side;}Fill();Generate();}
 void Fill(){filling=true;try{var keep=grid.FirstDisplayedScrollingRowIndex;grid.Rows.Clear();Func<double,string> F=BeamOffsets.F;
   foreach(var b in beams){int r=grid.Rows.Add(b.Eccentric,b.No,b.A,b.B,F(b.Level),F(b.Length),b.HasSection?F(b.Zd)+" × "+F(b.Yd):"-",b.StartCol>0?F(b.StartCol)+" / "+F(b.StartColAcross):"-",b.EndCol>0?F(b.EndCol)+" / "+F(b.EndColAcross):"-",null,"","",b.Note);
    var cell=(DataGridViewComboBoxCell)grid.Rows[r].Cells["Side"];foreach(var k in new[]{0,1,-1})cell.Items.Add(BeamOffsets.SideName(staad,b,k));cell.Value=BeamOffsets.SideName(staad,b,b.Side);}
   if(keep>=0&&keep<grid.RowCount)grid.FirstDisplayedScrollingRowIndex=keep;}finally{filling=false;}}
 internal void Generate(){if(staad==null||beams.Count==0){output.Text="";return;}BeamOffsets.Compute(beams,staad,new OffsetOptions{TopFlush=top.Checked,RigidEnds=rigid.Checked});Func<double[],string> f=v=>BeamOffsets.F(v[0])+" "+BeamOffsets.F(v[1])+" "+BeamOffsets.F(v[2]);
  filling=true;try{for(int i=0;i<beams.Count&&i<grid.RowCount;i++){grid.Rows[i].Cells[10].Value=f(beams[i].Start);grid.Rows[i].Cells[11].Value=f(beams[i].End);grid.Rows[i].Cells[12].Value=beams[i].Note;}}finally{filling=false;}
  output.Text=BeamOffsets.Staad(beams).Replace("\r\n","\n").Replace("\n","\r\n");}
 internal string OutputText{get{return output.Text;}}internal TextBox ModelBox{get{return model;}}
}
}
