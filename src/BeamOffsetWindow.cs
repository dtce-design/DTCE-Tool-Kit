using System;using System.Collections.Generic;using System.Drawing;using System.IO;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Beam Offsets (STAAD) workspace (owner, 29 November 2026: "another workspace ... upload staad file tapos magoffset yung mga beams tapos copy yung offset sa
   staad na lang"; "Hiwalay na workspace card"): open the .std, the top-of-beam and rigid-end offsets are automatic (each can be turned off), tick
   many beams at once to make them eccentric, copy the MEMBER OFFSET block into STAAD. */
sealed partial class BeamOffsetForm:Form {
 readonly TextBox model=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9f),MaxLength=0,Dock=DockStyle.Fill};
 readonly TextBox output=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9.5f),MaxLength=0,ReadOnly=true,Dock=DockStyle.Fill,BackColor=Color.White};
 readonly DataGridView grid=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=true};
 readonly CheckBox top=new CheckBox{Text="Top of beam = floor level (drop by half the depth)",AutoSize=true,Checked=true},rigid=new CheckBox{Text="Rigid ends at the column faces",AutoSize=true,Checked=true};
 /* eccentric straight runs (owner, 30 November 2026: "or lagyan ng option") */
 internal readonly ComboBox RunBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=300,Items={"Eccentric runs: flush with the smallest column","Eccentric runs: flush with the largest column","Eccentric runs: each span with its own column"},SelectedIndex=0};
 readonly Label status=new Label{Dock=DockStyle.Bottom,Height=40,Padding=new Padding(10,6,10,4),ForeColor=PowTheme.Muted};
 List<OffsetBeam> beams=new List<OffsetBeam>();StaadModel staad;bool filling,syncing;
 /* plan layout of each floor level (owner, 29 November 2026: "mas okay if naka diagram or naka layout masmadaling tignan") */
 readonly BeamOffsetPlan plan=new BeamOffsetPlan{Dock=DockStyle.Fill};readonly ComboBox levelBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=200};NavigationTabs tabs;TabPage planPage;List<double> levels=new List<double>();
 public BeamOffsetForm(){AppBrand.Apply(this);Text="Beam Offsets (STAAD)";ClientSize=new Size(1280,800);
  /* toolbar in two labelled rows; the eccentric side buttons sit next to the selection - on the Plan layout and Beams tabs and in a right-click
     menu - as one tight group (owner, 5 December 2026: "magulo ang buttons, saka pwede palapitin yung +/- x side/ z side"; "hirap abutin sa taas
     after magselect") */
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(8,4,8,2)};
  Func<string,FlowLayoutPanel> row=t=>{var r=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Margin=new Padding(0,0,0,2)};r.Controls.Add(new Label{Text=t,AutoSize=true,Font=ModernUi.Strong,ForeColor=PowTheme.Teal,MinimumSize=new Size(70,0),Margin=new Padding(0,9,6,0)});bar.Controls.Add(r);return r;};
  var r1=row("Model");var r2=row("Settings");
  Action<FlowLayoutPanel,string,Action> btnIn=(r,t,a)=>{var b=new Button{Text=t,AutoSize=true,Height=32};b.Click+=(s,e)=>{try{a();}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=ex.Message;}};r.Controls.Add(b);};
  btnIn(r1,"Open .std file…",OpenStd);btnIn(r1,OpenStaadLink.Command,FromStaad);btnIn(r1,"Read the pasted model",Read);
  /* groups apart by space, not a "│" character (owner, 9 December 2026: "spacing") */r1.Controls.Add(new Panel{Width=UiScale.Default,Height=1,Margin=Padding.Empty});
  btnIn(r1,"Copy MEMBER OFFSET",()=>{if(output.Text.Length>0){Clipboard.SetText(output.Text);status.ForeColor=PowTheme.Teal;status.Text="MEMBER OFFSET copied with its UNIT line (the coordinate unit): paste it into the STAAD input after MEMBER PROPERTY.";}});r1.Controls.Add(OpenStaadWrite.NewButton(()=>output.Text,StaadBlock.MemberOffset,()=>this,"Beam Offsets"));
  top.Margin=rigid.Margin=new Padding(0,8,12,0);r2.Controls.Add(top);r2.Controls.Add(rigid);top.CheckedChanged+=(s,e)=>Generate();rigid.CheckedChanged+=(s,e)=>Generate();
  RunBox.Margin=new Padding(0,6,6,0);r2.Controls.Add(RunBox);RunBox.SelectedIndexChanged+=(s,e)=>{Fill();Generate();};btnIn(r2,"Flush with column…",FlushWithColumn);
  foreach(var h in new[]{"Eccentric","Beam","Node A","Node B","Level","Length","b × h","Column at A (along / across)","Column at B (along / across)","Side","START offset (x y z)","END offset (x y z)","Note"})
   grid.Columns.Add(h=="Eccentric"?(DataGridViewColumn)new DataGridViewCheckBoxColumn{Name=h,HeaderText=h,FillWeight=45}:h=="Side"?(DataGridViewColumn)new DataGridViewComboBoxColumn{Name=h,HeaderText="Eccentric side",FlatStyle=FlatStyle.Flat,DisplayStyleForCurrentCellOnly=false,FillWeight=120}:new DataGridViewTextBoxColumn{Name=h,HeaderText=h,ReadOnly=true});
  grid.DataError+=(s,e)=>{e.ThrowException=false;};GridAppearance.Apply(grid);grid.CellValueChanged+=(s,e)=>{if(filling||e.RowIndex<0)return;var b=beams[e.RowIndex];if(e.ColumnIndex==0){b.Eccentric=Convert.ToBoolean(grid.Rows[e.RowIndex].Cells[0].Value);}else if(grid.Columns[e.ColumnIndex].Name=="Side"){string v=Convert.ToString(grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value);b.Side=v==BeamOffsets.SideName(staad,b,1)?1:v==BeamOffsets.SideName(staad,b,-1)?-1:0;b.Eccentric=true;}else return;Fill();Generate();};
  grid.CurrentCellDirtyStateChanged+=(s,e)=>{if(grid.IsCurrentCellDirty&&(grid.CurrentCell is DataGridViewCheckBoxCell||grid.CurrentCell is DataGridViewComboBoxCell))grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
  tabs=new NavigationTabs{Dock=DockStyle.Fill};var p1=new TabPage("STAAD model (.std)");p1.Controls.Add(model);var p2=new TabPage("Beams");p2.Controls.Add(grid);var p3=new TabPage("MEMBER OFFSET for STAAD");p3.Controls.Add(output);
  planPage=new TabPage("Plan layout");var pbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=40,Padding=new Padding(8,6,8,0),WrapContents=false};pbar.Controls.Add(new Label{Text="Floor level:",AutoSize=true,Margin=new Padding(0,6,6,0)});pbar.Controls.Add(levelBox);
  var all=new Button{Text="Select all on this level",AutoSize=true,Height=28};all.Click+=(s,e)=>{plan.Selected.Clear();foreach(var b in plan.OnLevel())plan.Selected.Add(b.No);plan.Invalidate();PlanToGrid();};pbar.Controls.Add(all);var fit=new Button{Text="Fit",AutoSize=true,Height=28};fit.Click+=(s,e)=>plan.FitAll();pbar.Controls.Add(fit);pbar.Controls.Add(SideGroup());
  pbar.Controls.Add(new Label{Text="Click a beam to select it; drag a window to select the beams fully inside it; hold Ctrl to add to the selection. Wheel zooms, right-drag pans, hover a beam for its offsets.",AutoSize=true,ForeColor=PowTheme.Muted,Margin=new Padding(12,7,0,0)});
  planPage.Controls.Add(plan);planPage.Controls.Add(pbar);plan.RightClicked+=pt=>{if(plan.Selected.Count>0)SideMenu().Show(plan,pt);};
  var gbar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(8,4,8,2)};gbar.Controls.Add(SideGroup());p2.Controls.Add(gbar);grid.BringToFront();
  grid.MouseUp+=(s,e)=>{if(e.Button!=MouseButtons.Right)return;var h=grid.HitTest(e.X,e.Y);if(h.RowIndex>=0&&!grid.Rows[h.RowIndex].Selected){grid.ClearSelection();grid.Rows[h.RowIndex].Selected=true;}if(grid.SelectedRows.Count>0)SideMenu().Show(grid,e.Location);};
  levelBox.SelectedIndexChanged+=(s,e)=>{if(levelBox.SelectedIndex>=0&&levelBox.SelectedIndex<levels.Count){plan.Level=levels[levelBox.SelectedIndex];plan.FitAll();}};
  plan.SelectionChanged+=PlanToGrid;grid.SelectionChanged+=(s,e)=>{if(syncing||filling)return;plan.Selected.Clear();foreach(DataGridViewRow r in grid.SelectedRows)if(r.Index<beams.Count)plan.Selected.Add(beams[r.Index].No);plan.Invalidate();};
  tabs.TabPages.Add(p1);tabs.TabPages.Add(planPage);tabs.TabPages.Add(p2);tabs.TabPages.Add(p3);Controls.Add(tabs);Controls.Add(bar);Controls.Add(status);
  status.Text="Open the .std file. The Plan layout shows each floor. Then make beams eccentric: select beams on the plan (or rows in Beams) and use the +X / -X / +Z / -Z buttons beside the plan (or right-click the selection), or pick the side of each beam in \"Eccentric side\"; copy the MEMBER OFFSET block.";}
 void OpenStd(){using(var d=new OpenFileDialog{Filter="STAAD input (*.std)|*.std|All files|*.*"}){if(d.ShowDialog(this)!=DialogResult.OK)return;model.Text=File.ReadAllText(d.FileName);}Read();}
 /* the model open in STAAD.Pro (OpenSTAAD, owner 5 December 2026): its saved .std; the members selected in STAAD are selected here too */
 internal void FromStaad(){var live=OpenStaadLink.Fetch(this,"Beam Offsets");if(live==null)return;model.Text=live.StdText;Read();
  if(live.Beams.Length>0){plan.Selected.Clear();foreach(var b in beams)if(Array.IndexOf(live.Beams,b.No)>=0)plan.Selected.Add(b.No);PlanToGrid();plan.Invalidate();}
  live.Notes.RemoveAll(n=>n.Contains(".ANL"));OpenStaadLink.Tell(this,"Beam Offsets",live);}
 internal event Action<string> ModelRead;
 /* the model text from the other STAAD tool (one .std for the workspace) */
 internal void UseModel(string text){if(text==model.Text)return;model.Text=text;ReadModel(false);}
 internal void Read(){ReadModel(true);}
 void ReadModel(bool announce){List<string> notes;beams=BeamOffsets.Beams(model.Text,out staad,out notes);plan.Selected.Clear();Levels();Fill();Generate();if(beams.Count>0)tabs.SelectedTab=planPage;status.ForeColor=notes.Count>0?Color.DarkGoldenrod:PowTheme.Teal;status.Text=beams.Count+" beams read."+(notes.Count>0?" "+string.Join(" ",notes):"");if(announce){var ev=ModelRead;if(ev!=null)ev(model.Text);}}
 /* the straight runs of the selected eccentric beams are flushed with one chosen column (owner, 30 November 2026: "yung pwede lahat ifluflush sa
    isang column seselect") */
 static readonly string[] Sides={"+X","-X","+Z","-Z"};
 /* one tight group: "Selected beams  [+X][-X][+Z][-Z][None]" */
 internal FlowLayoutPanel SideGroup(){var g=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=new Padding(12,0,0,0)};
  g.Controls.Add(new Label{Text="Eccentric side of the selected beams:",AutoSize=true,Font=ModernUi.Strong,Margin=new Padding(0,7,6,0)});
  foreach(var ax in Sides.Concat(new[]{"None"})){string a0=ax;var b=new Button{Text=ax,Tag="icon",Width=ax=="None"?58:46,Height=28,Margin=new Padding(0),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=PowTheme.Ink,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderColor=PowTheme.Teal;b.Click+=(s,e)=>SideAction(a0);g.Controls.Add(b);}
  return g;}
 ContextMenuStrip SideMenu(){var m=new ContextMenuStrip();foreach(var ax in Sides){string a0=ax;m.Items.Add("Eccentric to the "+ax+" side",null,(s,e)=>SideAction(a0));}m.Items.Add(new ToolStripSeparator());m.Items.Add("Not eccentric",null,(s,e)=>SideAction("None"));return m;}
 void SideAction(string ax){try{if(ax=="None")SetEccentric(false,0);else SetEccentricSide(ax+" side");}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=ex.Message;}}
 void FlushWithColumn(){if(staad==null)return;var rows=Chosen();var picked=new HashSet<OffsetBeam>(rows.Select(i=>beams[i]));var runs=BeamOffsets.Runs(beams,staad).Where(r=>r.Any(picked.Contains)).ToList();
  if(runs.Count==0)throw new Exception("Select eccentric beams with their side first (the +X / -X / +Z / -Z buttons beside the plan), then Flush with column.");
  var cols=new SortedDictionary<int,double>();foreach(var r in runs)foreach(var b in r){if(b.StartColNo>0&&b.StartColAcross>0)cols[b.StartColNo]=b.StartColAcross;if(b.EndColNo>0&&b.EndColAcross>0)cols[b.EndColNo]=b.EndColAcross;}
  if(cols.Count==0)throw new Exception("The selected runs have no column with a PRIS size.");
  using(var f=new Form{Text="Flush with column",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(460,150),MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false}){AppBrand.Apply(f);
   var lbl=new Label{Text="The face of every beam in the selected straight run(s) is made flush with the face of this column:",Left=14,Top=12,Width=430,Height=36};
   var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Left=14,Top=52,Width=430};box.Items.Add("None (use the Eccentric runs setting)");foreach(var c in cols)box.Items.Add("Column "+c.Key+": face "+BeamOffsets.F(c.Value)+" from the node line");box.SelectedIndex=Math.Min(1,box.Items.Count-1);
   var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Left=264,Top=100,Width=86,Height=32};var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,Left=358,Top=100,Width=86,Height=32};
   f.Controls.AddRange(new Control[]{lbl,box,ok,cancel});f.AcceptButton=ok;f.CancelButton=cancel;if(f.ShowDialog(this)!=DialogResult.OK)return;
   int col=box.SelectedIndex<=0?0:cols.Keys.ElementAt(box.SelectedIndex-1);foreach(var r in runs)foreach(var b in r)b.FlushColumn=col;}
  Fill();Generate();status.ForeColor=PowTheme.Teal;status.Text="Eccentric run(s) "+(runs.Sum(r=>r.Count))+" beams: "+(runs[0][0].FlushColumn>0?"flush with column "+runs[0][0].FlushColumn:"Eccentric runs setting")+".";}
 internal void SetEccentric(bool on,int side){var rows=Chosen();foreach(var i in rows){beams[i].Eccentric=on;beams[i].Side=on?side:0;}Fill();Generate();}
 /* many beams to one global side at once; beams that run along that axis are left as they are */
 internal void SetEccentricSide(string name){var rows=Chosen();int n=0;
  foreach(var i in rows){var b=beams[i];foreach(var k in new[]{1,-1})if(BeamOffsets.SideName(staad,b,k)==name){b.Eccentric=true;b.Side=k;n++;}}Fill();Generate();status.ForeColor=PowTheme.Teal;status.Text=n+" beams made eccentric to the "+name+(n<rows.Count?" ("+(rows.Count-n)+" run along that axis and were left as they are)":"")+".";}
 internal void SetEccentric(IEnumerable<int> members,int side){var set=new HashSet<int>(members);foreach(var b in beams)if(set.Contains(b.No)){b.Eccentric=true;b.Side=side;}Fill();Generate();}
 /* the beams chosen: on the plan when it is shown, else the selected table rows */
 List<int> Chosen(){if(tabs.SelectedTab==planPage||grid.SelectedRows.Count==0&&plan.Selected.Count>0)return beams.Select((b,i)=>new{b,i}).Where(x=>plan.Selected.Contains(x.b.No)).Select(x=>x.i).ToList();
  var rows=grid.SelectedRows.Cast<DataGridViewRow>().Select(r=>r.Index).ToList();if(rows.Count==0&&grid.CurrentRow!=null)rows.Add(grid.CurrentRow.Index);return rows;}
 void PlanToGrid(){syncing=true;try{grid.ClearSelection();for(int i=0;i<beams.Count&&i<grid.RowCount;i++)if(plan.Selected.Contains(beams[i].No))grid.Rows[i].Selected=true;}finally{syncing=false;}}
 void Levels(){levels=beams.Select(b=>Math.Round(b.Level,3)).Distinct().OrderBy(x=>x).ToList();levelBox.Items.Clear();foreach(var l in levels)levelBox.Items.Add("Level "+BeamOffsets.F(l)+" ("+beams.Count(b=>Math.Abs(b.Level-l)<1e-3)+" beams)");
  plan.Model=staad;plan.Beams=beams;plan.Level=levels.Count>0?levels[levels.Count-1]:double.NaN;if(levels.Count>0)levelBox.SelectedIndex=levels.Count-1;plan.Invalidate();}
 internal BeamOffsetPlan Plan{get{return plan;}}internal void ShowLevel(int i){levelBox.SelectedIndex=i;}
 void Fill(){filling=true;try{var keep=grid.FirstDisplayedScrollingRowIndex;grid.Rows.Clear();Func<double,string> F=BeamOffsets.F;
   foreach(var b in beams){int r=grid.Rows.Add(b.Eccentric,b.No,b.A,b.B,F(b.Level),F(b.Length),b.HasSection?F(b.Zd)+" × "+F(b.Yd):"-",b.StartCol>0?F(b.StartCol)+" / "+F(b.StartColAcross):"-",b.EndCol>0?F(b.EndCol)+" / "+F(b.EndColAcross):"-",null,"","",b.Note);
    var cell=(DataGridViewComboBoxCell)grid.Rows[r].Cells["Side"];foreach(var k in new[]{0,1,-1})cell.Items.Add(BeamOffsets.SideName(staad,b,k));cell.Value=BeamOffsets.SideName(staad,b,b.Side);}
   if(keep>=0&&keep<grid.RowCount)grid.FirstDisplayedScrollingRowIndex=keep;}finally{filling=false;}PlanToGrid();}
 internal void Generate(){if(staad==null||beams.Count==0){output.Text="";return;}BeamOffsets.Compute(beams,staad,new OffsetOptions{TopFlush=top.Checked,RigidEnds=rigid.Checked,Run=RunBox.SelectedIndex==1?"Largest":RunBox.SelectedIndex==2?"Each":"Smallest"});Func<double[],string> f=v=>BeamOffsets.F(v[0])+" "+BeamOffsets.F(v[1])+" "+BeamOffsets.F(v[2]);
  filling=true;try{for(int i=0;i<beams.Count&&i<grid.RowCount;i++){grid.Rows[i].Cells[10].Value=f(beams[i].Start);grid.Rows[i].Cells[11].Value=f(beams[i].End);grid.Rows[i].Cells[12].Value=beams[i].Note;}}finally{filling=false;}
  output.Text=BeamOffsets.Staad(beams,staad,model.Text).Replace("\r\n","\n").Replace("\n","\r\n");plan.Invalidate();}
 internal string OutputText{get{return output.Text;}}internal TextBox ModelBox{get{return model;}}
}
}
