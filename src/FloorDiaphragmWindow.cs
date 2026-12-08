using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.IO;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* STAAD workspace, main tab "Floor Diaphragm" (owner, 29 November 2026: "gawa ka ng Workspace STAAD ilipat mo dito yung beam offset include mo
   dito as main tab yung floor diaphragm at offset"; "pwede na ikaw magbibigay ng control node? based sa std file ko"): the .std gives the
   seismic weight of each level and its centre of mass; the control node is the floor joint nearest to it; FLOOR DIAPHRAGM / CONTROL - DEPENDENT lines to copy. */
sealed partial class FloorDiaphragmForm:Form {
 readonly TextBox model=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9f),MaxLength=0,Dock=DockStyle.Fill};
 readonly TextBox output=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9.5f),MaxLength=0,ReadOnly=true,Dock=DockStyle.Fill,BackColor=Color.White};
 readonly DataGridView grid=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,ReadOnly=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect};
 /* FLOOR DIAPHRAGM (default) or CONTROL / DEPENDENT - STAAD takes one of them only (owner, 30 November 2026: "kung gusto ko nga gamitin yung dependent control") */
 internal readonly ComboBox KindBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=360,Items={"STAAD: FLOOR DIAPHRAGM (with BASE and CHECK SOFT STORY)","STAAD: DEPENDENT ZX CONTROL (the control nodes)"},SelectedIndex=0};
 readonly CheckBox storage=new CheckBox{Text="Storage live load LL3 at 0.25 in the seismic weight",AutoSize=true};
 readonly Label status=new Label{Dock=DockStyle.Bottom,Height=40,Padding=new Padding(10,6,10,4),ForeColor=PowTheme.Muted};
 readonly ComboBox levelBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=220};readonly DiaphragmPlan plan=new DiaphragmPlan{Dock=DockStyle.Fill};
 internal NavigationTabs Tabs;TabPage planPage;StaadModel staad;internal List<DiaphragmLevel> Levels=new List<DiaphragmLevel>();
 /* openings picked on the plan: {level, x, z} in metres (a point inside the panel) */
 internal readonly List<double[]> Picked=new List<double[]>();
 internal event Action<string> ModelRead;
 public FloorDiaphragmForm(){AppBrand.Apply(this);Text="Floor Diaphragm (STAAD)";ClientSize=new Size(1280,800);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(8,6,8,0),WrapContents=true};
  Action<string,Action> btn=(t,a)=>{var b=new Button{Text=t,AutoSize=true,Height=32};b.Click+=(s,e)=>{try{a();}catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=ex.Message;}};bar.Controls.Add(b);};
  btn("Open .std file…",OpenStd);btn(OpenStaadLink.Command,FromStaad);btn("Read the pasted model",()=>Read());btn("Copy FLOOR DIAPHRAGM",()=>{if(output.Text.Length>0){Clipboard.SetText(output.Text);status.ForeColor=PowTheme.Teal;status.Text="Copied: paste it into the STAAD input after the supports, in place of any FLOOR DIAPHRAGM block already there.";}});bar.Controls.Add(OpenStaadWrite.NewButton(()=>output.Text,StaadBlock.FloorDiaphragm,()=>this,"Floor Diaphragm"));
  bar.Controls.Add(storage);storage.CheckedChanged+=(s,e)=>{if(staad!=null)Read();};KindBox.Margin=new Padding(8,4,0,0);bar.Controls.Add(KindBox);KindBox.SelectedIndexChanged+=(s,e)=>{if(staad!=null)output.Text=FloorDiaphragm.Staad(staad,Levels,KindBox.SelectedIndex==1,model.Text).Replace("\r\n","\n").Replace("\n","\r\n");};
  foreach(var h in new[]{"Level (m)","Seismic weight W (kN)","CM x (m)","CM z (m)","Control node","Node x, z (m)","Distance to CM (m)","Floor joints","Block","Openings (m2, % of floor)"})grid.Columns.Add(h,h);GridAppearance.Apply(grid);
  Tabs=new NavigationTabs{Dock=DockStyle.Fill};var p1=new TabPage("STAAD model (.std)");p1.Controls.Add(model);
  planPage=new TabPage("Plan (centre of mass, control node)");var pbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=40,Padding=new Padding(8,6,8,0),WrapContents=false};pbar.Controls.Add(new Label{Text="Floor level:",AutoSize=true,Margin=new Padding(0,6,6,0)});pbar.Controls.Add(levelBox);
  var clear=new Button{Text="Clear picked openings",AutoSize=true,Height=28,Margin=new Padding(10,0,0,0)};clear.Click+=(s,e)=>{if(plan.Level==null)return;Picked.RemoveAll(q=>Math.Abs(q[0]-plan.Level.Level)<0.06);Recompute();};pbar.Controls.Add(clear);
  pbar.Controls.Add(new Label{Text="Click a slab panel to mark it as an opening (click again to unmark). Red cross: centre of mass. Blue circle: control node (floor joint nearest to it).",AutoSize=true,ForeColor=PowTheme.Muted,Margin=new Padding(12,7,0,0)});
  plan.PanelClicked+=TogglePanel;
  planPage.Controls.Add(plan);planPage.Controls.Add(pbar);levelBox.SelectedIndexChanged+=(s,e)=>{plan.Level=levelBox.SelectedIndex>=0&&levelBox.SelectedIndex<Levels.Count?Levels[levelBox.SelectedIndex]:null;plan.Invalidate();};
  var p2=new TabPage("Levels");p2.Controls.Add(grid);var p3=new TabPage("FLOOR DIAPHRAGM for STAAD");p3.Controls.Add(output);
  Tabs.TabPages.Add(p1);Tabs.TabPages.Add(planPage);Tabs.TabPages.Add(p2);Tabs.TabPages.Add(p3);Controls.Add(Tabs);Controls.Add(bar);Controls.Add(status);
  status.Text="Open the .std file (the same model as Beam Offsets). The seismic weight of each level is read from the dead reference loads, self weight and floor / member / joint loads; the control node is the floor joint nearest to its centre of mass.";}
 void OpenStd(){using(var d=new OpenFileDialog{Filter="STAAD input (*.std)|*.std|All files|*.*"}){if(d.ShowDialog(this)!=DialogResult.OK)return;model.Text=File.ReadAllText(d.FileName);}Read();}
 /* the model open in STAAD.Pro (OpenSTAAD, owner 5 December 2026): its saved .std */
 internal void FromStaad(){var live=OpenStaadLink.Fetch(this,"Floor Diaphragm");if(live==null)return;model.Text=live.StdText;Read();live.Notes.RemoveAll(n=>n.Contains(".ANL"));OpenStaadLink.Tell(this,"Floor Diaphragm",live);}
 /* the model text from the other STAAD tool (one .std for the workspace) */
 internal void UseModel(string text){if(text==model.Text)return;model.Text=text;Read(false);}
 internal void Read(bool announce=true){Read(announce,false);}
 /* again with the openings just picked, keeping the level shown */
 void Recompute(){Read(false,true);}
 void Read(bool announce,bool keep){string text=model.Text;int shown=levelBox.SelectedIndex;staad=RedundancyFactor.ReadModel(text);staad.OpeningPoints=Picked.Select(q=>(double[])q.Clone()).ToList();List<string> notes;var w=StoreyWeights.Compute(text,staad,storage.Checked,out notes);Levels=FloorDiaphragm.Levels(staad,w);
  grid.Rows.Clear();double k=staad.ToMetre;Func<double,string> F=v=>v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
  foreach(var d in Levels){var j=staad.Joints[d.Control];grid.Rows.Add(F(d.Level),d.W.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture),F(d.Cx),F(d.Cz),d.Control,F(staad.P1(j)*k)+", "+F(staad.P2(j)*k),F(d.Distance),d.Joints.Count,d.Parts>1?"block "+d.Block+" of "+d.Parts:"1",
   d.Openings.Count==0?"none":d.Openings.Count+": "+d.OpeningArea.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" m2, "+(100*d.OpeningShare).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+" %"+(d.OpeningShare>0.5?" (over 50 %: discontinuity)":""));}
  /* FLOOR DIAPHRAGM only (owner, 30 November 2026: "balik mo na lang sa dati" - chose "FLOOR DIAPHRAGM lang"); the control node stays on the plan and the Levels tab as information */output.Text=FloorDiaphragm.Staad(staad,Levels,KindBox.SelectedIndex==1,model.Text).Replace("\r\n","\n").Replace("\n","\r\n");
  plan.Model=staad;levelBox.Items.Clear();foreach(var d in Levels)levelBox.Items.Add(d.Parts>1?"Level "+F(d.Level)+" m, block "+d.Block+" of "+d.Parts:"Level "+F(d.Level)+" m");if(Levels.Count>0){levelBox.SelectedIndex=keep&&shown>=0&&shown<Levels.Count?shown:0;if(!keep)Tabs.SelectedTab=planPage;}else plan.Level=null;plan.Invalidate();
  var unplaced=w.Where(x=>x.Unplaced>0).ToList();if(unplaced.Count>0)notes.Add("part of the weight has no position (counted at x = z = 0): "+string.Join(", ",unplaced.Select(x=>F(x.Level)+" m: "+x.Unplaced.ToString("0.0")+" kN")));
  status.ForeColor=Levels.Count==0||notes.Count>0?Color.DarkGoldenrod:PowTheme.Teal;int nOpen=Levels.Sum(d=>d.Openings.Count);string ns=notes.Count>0?" Notes: "+string.Join("; ",notes)+".":"";
  status.Text=Levels.Count==0?"No levels with seismic weight were found: check the dead reference loads of the model."+ns:Levels.Count+" levels: control nodes found"+(nOpen>0?", "+nOpen+" opening(s) left out of the floor weight":"")+"."+ns;
  if(announce){var ev=ModelRead;if(ev!=null)ev(text);}}
 /* a click on a panel of the plan marks it as an opening, or unmarks it */
 internal void TogglePanel(double x,double z){var d=plan.Level;if(d==null||d.Plan==null)return;var pn=PanelAt(d,x,z);if(pn==null){status.ForeColor=Color.DarkGoldenrod;status.Text="Click inside a slab panel closed by beams.";return;}
  if(!pn.Closed){status.ForeColor=Color.DarkGoldenrod;status.Text="That panel is not closed by beams all round: it carries no floor load and is no part of the floor.";return;}
  if(pn.Opening&&pn.OpeningBy!="picked on the plan"){status.ForeColor=Color.DarkGoldenrod;status.Text="This opening comes from the STAAD member group (OPEN) of the .std: change it there.";return;}
  if(pn.Opening)Picked.RemoveAll(q=>Math.Abs(q[0]-d.Plan.Y)<0.011&&PanelAt(d,q[1],q[2])==pn);else Picked.Add(new[]{d.Plan.Y,x,z});Recompute();}
 static WindEdgeLoads.SlabPanel PanelAt(DiaphragmLevel d,double x,double z){var p=d.Plan;int i=p.Xs.FindLastIndex(v=>v<=x),j=p.Zs.FindLastIndex(v=>v<=z);if(i<0||j<0||i>=p.Xs.Count-1||j>=p.Zs.Count-1)return null;return d.Panels.FirstOrDefault(pn=>pn.Cells.Any(c=>c[0]==i&&c[1]==j));}
 internal string OutputText{get{return output.Text;}}internal TextBox ModelBox{get{return model;}}internal CheckBox Storage{get{return storage;}}internal DiaphragmPlan Plan{get{return plan;}}
}
/* the plan of one level: its beams, the centre of mass and the control node */
sealed class DiaphragmPlan:Control {
 internal StaadModel Model;internal DiaphragmLevel Level;internal event Action<double,double> PanelClicked;float sc=1,ox,oy;
 public DiaphragmPlan(){DoubleBuffered=true;BackColor=Color.White;ResizeRedraw=true;Cursor=Cursors.Hand;}
 /* the plan point (metres) under a screen point */
 internal double[] ToPlan(Point s){return new[]{(s.X-ox)/sc,(s.Y-oy)/(double)sc};}
 internal Point ToScreen(double x,double z){return Point.Round(new PointF((float)(ox+x*sc),(float)(oy+z*sc)));}
 protected override void OnMouseClick(MouseEventArgs e){base.OnMouseClick(e);if(e.Button!=MouseButtons.Left||Level==null)return;var q=ToPlan(e.Location);var ev=PanelClicked;if(ev!=null)ev(q[0],q[1]);}
 protected override void OnPaint(PaintEventArgs pe){var g=pe.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  using(var font=ReportPaperScope.MakeFont(8.5f))using(var bold=UiScale.Semibold(9f)){
   if(Model==null||Level==null){g.DrawString("Open the .std file: the plan of each floor level is drawn here.",font,Brushes.DimGray,20,20);return;}double k=Model.ToMetre;
   var segs=new List<PointF[]>();var pts=new List<double[]>();var mine=new List<bool>();
   foreach(var mb in Model.Members.Values){StaadJoint a,b;if(!Model.Joints.TryGetValue(mb.A,out a)||!Model.Joints.TryGetValue(mb.B,out b))continue;if(Math.Abs(Model.H(a)*k-Level.Level)>0.01||Math.Abs(Model.H(b)*k-Level.Level)>0.01)continue;
    pts.Add(new[]{Model.P1(a)*k,Model.P2(a)*k});pts.Add(new[]{Model.P1(b)*k,Model.P2(b)*k});mine.Add(Level.Parts==1||Level.Joints.Contains(mb.A));}
   if(pts.Count==0)return;double minX=pts.Min(p=>p[0]),maxX=pts.Max(p=>p[0]),minZ=pts.Min(p=>p[1]),maxZ=pts.Max(p=>p[1]);float pad=60;
   sc=(float)Math.Min((Width-2*pad)/Math.Max(1e-6,maxX-minX),(Height-2*pad-30)/Math.Max(1e-6,maxZ-minZ));ox=(float)(Width/2-(minX+maxX)/2*sc);oy=(float)((Height-30)/2-(minZ+maxZ)/2*sc);
   Func<double,double,PointF> S=(x,z)=>new PointF((float)(ox+x*sc),(float)(oy+z*sc));
   /* openings hatched */
   if(Level.Plan!=null){var pl=Level.Plan;using(var hb=new HatchBrush(HatchStyle.BackwardDiagonal,Color.FromArgb(200,120,60),Color.FromArgb(255,244,232)))
    foreach(var pn in Level.Openings){foreach(var c in pn.Cells){var a=S(pl.Xs[c[0]],pl.Zs[c[1]]);var b2=S(pl.Xs[c[0]+1],pl.Zs[c[1]+1]);g.FillRectangle(hb,Math.Min(a.X,b2.X),Math.Min(a.Y,b2.Y),Math.Abs(b2.X-a.X),Math.Abs(b2.Y-a.Y));}
     var m0=S((pn.X1+pn.X2)/2,(pn.Z1+pn.Z2)/2);string t="OPENING";var sz=g.MeasureString(t,font);g.FillRectangle(Brushes.White,m0.X-sz.Width/2-2,m0.Y-sz.Height/2,sz.Width+4,sz.Height);g.DrawString(t,font,new SolidBrush(Color.FromArgb(170,80,20)),m0.X-sz.Width/2,m0.Y-sz.Height/2);}}
   /* the other blocks of the level in light grey */using(var bp=new Pen(Color.FromArgb(70,110,160),1.6f))using(var op=new Pen(Color.FromArgb(200,205,212),1.2f))for(int i=0;i+1<pts.Count;i+=2)g.DrawLine(mine[i/2]?bp:op,S(pts[i][0],pts[i][1]),S(pts[i+1][0],pts[i+1][1]));
   var cm=S(Level.Cx,Level.Cz);using(var rp=new Pen(Color.Firebrick,2.4f)){g.DrawLine(rp,cm.X-10,cm.Y-10,cm.X+10,cm.Y+10);g.DrawLine(rp,cm.X-10,cm.Y+10,cm.X+10,cm.Y-10);}
   g.DrawString("CM ("+Level.Cx.ToString("0.00")+", "+Level.Cz.ToString("0.00")+")",bold,Brushes.Firebrick,cm.X+12,cm.Y-22);
   var cj=Model.Joints[Level.Control];var cn=S(Model.P1(cj)*k,Model.P2(cj)*k);using(var cp=new Pen(Color.FromArgb(0,90,200),2.6f))g.DrawEllipse(cp,cn.X-9,cn.Y-9,18,18);
   g.DrawString("node "+Level.Control,bold,new SolidBrush(Color.FromArgb(0,90,200)),cn.X+11,cn.Y+6);
   var o=new PointF(24,Height-40);using(var ap=new Pen(Color.Black,1.4f){CustomEndCap=new AdjustableArrowCap(4,4)}){g.DrawLine(ap,o,new PointF(o.X+40,o.Y));g.DrawLine(ap,o,new PointF(o.X,o.Y+26));}
   g.DrawString("+X",font,Brushes.Black,o.X+42,o.Y-7);g.DrawString("+Z",font,Brushes.Black,o.X+4,o.Y+20);
   g.DrawString("Level "+Level.Level.ToString("0.###")+" m   W = "+Level.W.ToString("0.0")+" kN   control node "+Level.Control+", "+Level.Distance.ToString("0.00")+" m from the CM"+(Level.Parts>1?"   block "+Level.Block+" of "+Level.Parts+" (its own diaphragm; other blocks in grey)":"")+(Level.Openings.Count>0?"   openings "+Level.OpeningArea.ToString("0.0")+" m2 ("+(100*Level.OpeningShare).ToString("0.#")+" % of the floor)":""),bold,Brushes.Black,90,Height-26);}}
}
/* the STAAD workspace: one .std for both tools */
sealed partial class StaadToolsForm:Form,IProjectWorkspace {
 internal readonly BeamOffsetForm Offsets=new BeamOffsetForm{TopLevel=false,FormBorderStyle=FormBorderStyle.None,Dock=DockStyle.Fill};
 internal readonly FloorDiaphragmForm Diaphragm=new FloorDiaphragmForm{TopLevel=false,FormBorderStyle=FormBorderStyle.None,Dock=DockStyle.Fill};
 internal readonly NavigationTabs Main=new NavigationTabs{Dock=DockStyle.Fill};
 public StaadToolsForm(){AppBrand.Apply(this);Text="STAAD";ClientSize=new Size(1320,860);
  var a=new TabPage("Beam Offsets");a.Controls.Add(Offsets);var b=new TabPage("Floor Diaphragm");b.Controls.Add(Diaphragm);Main.TabPages.Add(a);Main.TabPages.Add(b);Controls.Add(Main);
  Offsets.Show();Diaphragm.Show();Commands();Offsets.ModelRead+=t=>{try{Diaphragm.UseModel(t);}catch(Exception){}};Diaphragm.ModelRead+=t=>{try{Offsets.UseModel(t);}catch(Exception){}};}
}
}
