using System;using System.Collections.Generic;using System.Drawing;using System.Globalization;using System.IO;using System.Linq;using System.Text;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Beam Design (STAAD) sheet (owner, 2 December 2026: "na select na lang yung beam sa staad kukunin na niya lahat ng loads at idedesign na lang niya ito";
   "yung beam design may iseselect ka lang na button tapos pick sa staad kukunin na agad ng forces?"): open the STAAD .std and .ANL once, pick the beams in
   the list (any level, inclined too), the forces of every design combination are taken from the .ANL and the report is the Structural Report beam report. */
sealed class BeamDesignForm:DesignSheetForm {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 readonly TextBox stdText=Hidden(),forceText=Hidden(),beamText=Hidden();
 readonly DataGridView members=Grid(true),beams=Grid(false),summary=Grid(false);readonly ComboBox level=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=180};
 readonly Label staadNote=new Label{Dock=DockStyle.Top,Height=52,Padding=new Padding(8),ForeColor=PowTheme.Ink},resNote=new Label{Dock=DockStyle.Top,Height=46,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink};
 Dictionary<string,double[]> forces;StaadModel model;Dictionary<int,double[]> sections=new Dictionary<int,double[]>();
 static TextBox Hidden(){return new TextBox{Visible=false,Multiline=true,MaxLength=0};}
 static DataGridView Grid(bool multi){var g=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=multi,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};GridAppearance.Apply(g);return g;}
 public BeamDesignForm():base("Beam Design (STAAD) - pick the beams, forces from the STAAD analysis, NSCP 2015","Beam-Design"){
  var sp=new TabPage("STAAD beams"){BackColor=Color.White};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(6)};
  Action<string,Action> btn=(t,a)=>{var b=new Button{Text=t,AutoSize=true};b.Click+=(s,e)=>{try{a();}catch(Exception ex){AppMessage.Show(this,ex.Message,"Beam Design");}};bar.Controls.Add(b);};
  btn("Open STAAD files (.std and .ANL)…",OpenStaad);btn(OpenStaadLink.Command,FromStaad);bar.Controls.Add(new Label{Text="Level",AutoSize=true,Padding=new Padding(8,8,2,0)});bar.Controls.Add(level);
  btn("Design selected as one beam",()=>AddBeam(false));btn("Design each selected member",()=>AddBeam(true));btn("Remove beam",RemoveBeam);
  foreach(var h in new[]{"Member","From","To","Level (m)","Slope (°)","Length (m)","b × h (mm)"})members.Columns.Add(h,h);foreach(var h in new[]{"Beam","STAAD members"})beams.Columns.Add(h,h);
  level.SelectedIndexChanged+=(s,e)=>FillMembers();
  var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,SplitterDistance=360};split.Panel1.Controls.Add(members);split.Panel2.Controls.Add(beams);split.Panel2.Controls.Add(new Label{Text="Beams to design (the members of a beam are joined and split into spans at the columns)",Dock=DockStyle.Top,Height=24,Padding=new Padding(6,4,0,0),Font=ModernUi.Strong,ForeColor=PowTheme.Teal});
  sp.Controls.Add(split);sp.Controls.Add(staadNote);sp.Controls.Add(bar);foreach(var t in new[]{stdText,forceText,beamText})sp.Controls.Add(t);Pages.TabPages.Insert(0,sp);
  staadNote.Text="Open the STAAD .std (model, sections, f'c / fy, load combinations) and the .ANL (MEMBER END FORCES of the load combinations), then select the beam members (Ctrl / Shift for several) and click Design.";
  var mat=Section("Materials and design","f'c / fy per member from the .std when given there, else these. Bars and stirrups; the frame type sets the 418.6 requirements and the capacity design for shear. Design load cases blank = every factored load combination of the .std.");
  NumberField(mat,"Fc","f'c (MPa), when not in the .std","28");NumberField(mat,"Fy","fy main bars (MPa), when not in the .std","420");NumberField(mat,"Fyt","fyt stirrups (MPa)","275");NumberField(mat,"Cover","Clear cover (mm)","40");
  Choice(mat,"MainDia","Main bar Ø (mm)",new[]{"16","20","25","28","32"});Choice(mat,"StirrupDia","Stirrup Ø (mm)",new[]{"10","12"});NumberField(mat,"Legs","Stirrup legs","2");Choice(mat,"Frame","Frame",BeamDesign.Frames);
  NumberField(mat,"Cases","Design load cases (e.g. 101 TO 120 201), blank = factored combinations","");((ComboBox)Inputs["MainDia"]).SelectedItem="20";
  Inputs.Add("Std",stdText);Inputs.Add("Forces",forceText);Inputs.Add("BeamList",beamText);
  var rp=new TabPage("Results");foreach(var h in new[]{"Beam","Members","b × h","L (m)","Bottom mid","Top left / right","Stirrups (left / mid / right)","Flexure","Shear","Status"})summary.Columns.Add(h,h);
  rp.Controls.Add(summary);rp.Controls.Add(resNote);AddResultPage(rp);resNote.Text="Calculate to design the beams.";}
 protected override void AfterRestore(){LoadModel();forces=ParseForces(forceText.Text);FillMembers();FillBeams();}
 void OpenStaad(){using(var d=new OpenFileDialog{Filter="STAAD input / output (*.std;*.anl)|*.std;*.anl|All files (*.*)|*.*",Multiselect=true,Title="Open the STAAD .std and .ANL"}){if(d.ShowDialog(this)!=DialogResult.OK)return;
   Cursor=Cursors.WaitCursor;try{foreach(var f in d.FileNames.OrderBy(x=>Path.GetExtension(x).ToLowerInvariant()==".std"?0:1))ReadStaad(File.ReadAllText(f),Path.GetExtension(f).ToLowerInvariant()==".std");}finally{Cursor=Cursors.Default;}}}
 /* the model open in STAAD.Pro (OpenSTAAD, owner 5 December 2026): the saved .std and .ANL, and the members selected in STAAD picked in the list */
 internal void FromStaad(){var live=OpenStaadLink.Fetch(this,"Beam Design");if(live==null)return;string note="";
  Cursor=Cursors.WaitCursor;try{ReadStaad(live.StdText,true);if(live.HasAnl)try{ReadStaad(live.AnlText,false);}catch(Exception ex){note=ex.Message;}}finally{Cursor=Cursors.Default;}
  if(live.Beams.Length>0){if(level.Items.Count>0)level.SelectedIndex=0;var pick=new HashSet<int>(live.Beams);members.ClearSelection();DataGridViewRow first=null;
   foreach(DataGridViewRow r in members.Rows)if(pick.Contains(Convert.ToInt32(r.Cells[0].Value))){r.Selected=true;if(first==null)first=r;}
   if(first!=null)members.FirstDisplayedScrollingRowIndex=first.Index;int n=members.SelectedRows.Count;if(n<pick.Count)note=(note==""?"":note+"\n")+(pick.Count-n)+" of the members selected in STAAD are columns or not in the model and were not picked.";}
  OpenStaadLink.Tell(this,"Beam Design",live,note);}
 /* the .std is kept as the sheet's input; the .ANL gives the forces (and its input echo stands in for a missing .std) */
 internal void ReadStaad(string text,bool std){if(std){stdText.Text=text;LoadModel();}
  else{if(stdText.Text.Trim()==""){var echo=string.Join("\r\n",text.Replace("\r","").Split('\n').Where(l=>System.Text.RegularExpressions.Regex.IsMatch(l,@"^\s*\d+\.\s")));stdText.Text=echo;LoadModel();}
   string disp,f;StaadAnl.Split(text,out disp,out f);if(f.Trim()=="")throw new Exception("No MEMBER END FORCES in this output. Add PRINT MEMBER FORCES (for the load combinations, and the dead and live load cases for the deflection check) and run STAAD again.");forces=RedundancyFactor.ReadForces(f,model);Keep();}
  FillLevels();FillMembers();UpdateNote();}
 void LoadModel(){model=stdText.Text.Trim()==""?null:RedundancyFactor.ReadModel(stdText.Text);sections=new Dictionary<int,double[]>();if(model!=null)try{BeamOffsets.ReadSections(stdText.Text,model,sections,new Dictionary<int,double>());}catch(Exception){}FillLevels();}
 void UpdateNote(){staadNote.Text=(model==null?"No .std yet. ":model.Members.Count+" members, ")+(forces==null?"no .ANL forces yet":forces.Count+" member end forces")+". Select the beam members and click Design.";}
 double Lv(StaadMember x){StaadJoint a,b;return model.Joints.TryGetValue(x.A,out a)&&model.Joints.TryGetValue(x.B,out b)?Math.Round(Math.Max(model.H(a),model.H(b))*model.ToMetre,3):double.NaN;}
 void FillLevels(){if(model==null)return;var was=level.Text;level.Items.Clear();level.Items.Add("All levels");foreach(var v in model.Members.Values.Where(x=>!BeamDesign.Vertical(model,x)).Select(Lv).Where(v=>!double.IsNaN(v)).Distinct().OrderBy(v=>v))level.Items.Add(v.ToString("0.###",Ci));level.SelectedItem=level.Items.Contains(was)?was:level.Items[0];}
 void FillMembers(){members.Rows.Clear();if(model==null)return;string lv=level.Text;
  foreach(var x in model.Members.Values.OrderBy(q=>q.No)){if(BeamDesign.Vertical(model,x))continue;double l=Lv(x);if(lv!=""&&lv!="All levels"&&l.ToString("0.###",Ci)!=lv)continue;StaadJoint a,b;if(!model.Joints.TryGetValue(x.A,out a)||!model.Joints.TryGetValue(x.B,out b))continue;
   double dx=b.X-a.X,dy=b.Y-a.Y,dz=b.Z-a.Z,L=Math.Sqrt(dx*dx+dy*dy+dz*dz),dh=Math.Abs(model.H(b)-model.H(a)),slope=L>0?Math.Asin(Math.Min(1,dh/L))*180/Math.PI:0;double[] sz;string bh=sections.TryGetValue(x.No,out sz)&&sz.Length>=2?(sz[1]*model.ToMetre*1000).ToString("0",Ci)+" × "+(sz[0]*model.ToMetre*1000).ToString("0",Ci):"";
   members.Rows.Add(x.No,x.A,x.B,l.ToString("0.###",Ci),slope.ToString("0.#",Ci),(L*model.ToMetre).ToString("0.000",Ci),bh);}}
 List<KeyValuePair<string,List<int>>> BeamList(){var l=new List<KeyValuePair<string,List<int>>>();foreach(var line in beamText.Text.Replace("\r","").Split('\n')){var t=line.Split('\t');if(t.Length<2||t[0]=="")continue;l.Add(new KeyValuePair<string,List<int>>(t[0],t[1].Split(new[]{' ',','},StringSplitOptions.RemoveEmptyEntries).Select(v=>int.Parse(v,Ci)).ToList()));}return l;}
 void FillBeams(){beams.Rows.Clear();foreach(var b in BeamList())beams.Rows.Add(b.Key,string.Join(" ",b.Value));}
 internal void AddBeam(bool each){if(model==null)throw new Exception("Open the STAAD .std and .ANL first.");var sel=members.SelectedRows.Cast<DataGridViewRow>().Select(r=>Convert.ToInt32(r.Cells[0].Value)).OrderBy(v=>v).ToList();if(sel.Count==0)throw new Exception("Select the beam members in the list.");
  var list=BeamList();int next=list.Count+1;Func<string> name=()=>{string n;do n="B"+(next++);while(list.Any(q=>q.Key==n));return n;};
  if(each)foreach(var m in sel)list.Add(new KeyValuePair<string,List<int>>(name(),new List<int>{m}));else list.Add(new KeyValuePair<string,List<int>>(name(),sel));
  beamText.Text=string.Join("\r\n",list.Select(q=>q.Key+"\t"+string.Join(" ",q.Value)));Keep();FillBeams();}
 /* the forces of the designed members only are saved with the sheet */
 void Keep(){if(forces==null)return;var ids=new HashSet<string>(BeamList().SelectMany(q=>q.Value).Select(v=>v.ToString(Ci)));if(ids.Count==0){return;}var b=new StringBuilder();
  foreach(var kv in forces){var k=kv.Key.Split('|');if(k.Length==3&&ids.Contains(k[0]))b.Append(kv.Key).Append('\t').Append(string.Join("\t",kv.Value.Select(v=>v.ToString("R",Ci)))).Append("\r\n");}forceText.Text=b.ToString();}
 static Dictionary<string,double[]> ParseForces(string text){var d=new Dictionary<string,double[]>();foreach(var line in (text??"").Replace("\r","").Split('\n')){var t=line.Split('\t');if(t.Length<7)continue;d[t[0]]=t.Skip(1).Take(6).Select(v=>double.Parse(v,Ci)).ToArray();}return d.Count==0?null:d;}
 void RemoveBeam(){if(beams.CurrentRow==null)return;string n=Convert.ToString(beams.CurrentRow.Cells[0].Value);beamText.Text=string.Join("\r\n",BeamList().Where(q=>q.Key!=n).Select(q=>q.Key+"\t"+string.Join(" ",q.Value)));FillBeams();}
 internal BeamDesignInput Input(){if(model==null)LoadModel();if(model==null||model.Members.Count==0)throw new Exception("Open the STAAD .std (and the .ANL) first.");var f=forces??ParseForces(forceText.Text);if(f==null)throw new Exception("Open the STAAD .ANL with the MEMBER END FORCES of the load combinations.");
  var list=BeamList();if(list.Count==0)throw new Exception("Select the beam members on the STAAD beams tab and click Design.");
  var inp=new BeamDesignInput{Model=model,Forces=f,Sections=sections,Beams=list,Fc=Number("Fc"),Fy=Number("Fy"),Fyt=Number("Fyt"),Cover=Number("Cover"),MainDia=Rcdc.Num(Value("MainDia")),StirrupDia=Rcdc.Num(Value("StirrupDia")),Legs=Math.Max(2,(int)Number("Legs")),Smf=Value("Frame").StartsWith("Special"),DesignCases=Value("Cases")};
  HashSet<string> dead;Dictionary<string,string> titles;inp.Combos=PileCap.Combinations(stdText.Text,out dead,out titles);inp.Dead=dead;inp.Titles=titles;try{OrthogonalEffects.MaterialsPerMember(stdText.Text,model,inp.FcOf,inp.FyOf);}catch(Exception){}
  return inp;}
 BeamDesign.Result Run(){var inp=Input();var r=BeamDesign.Design(inp);summary.Rows.Clear();
  foreach(var x in r.Project.Beams){var defl=BeamDeflectionRc.Check(r.Project,x);int k=summary.Rows.Add(x.Beams,x.Members,BeamDesign.F(x.B,"0")+" × "+BeamDesign.F(x.D,"0"),BeamDesign.F(x.Length/1000,"0.00"),x.Bars(1),x.Bars(3)+" / "+x.Bars(5),x.Stirrups(0)+" / "+x.Stirrups(1)+" / "+x.Stirrups(2),BeamDesign.F(x.FlexRatio,"0.000"),BeamDesign.F(x.ShearRatio,"0.000"),BeamReport.Status(x,defl));
   if(BeamReport.Status(x,defl)!="OK")summary.Rows[k].DefaultCellStyle.BackColor=Color.FromArgb(255,230,226);}
  resNote.Text=r.Project.Beams.Count+" span(s) designed."+(r.Notes.Count>0?" "+string.Join(" ",r.Notes):"");return r;}
 protected override string BuildReport(){var r=Run();return r.Project.Beams.Count+" beam spans";}
 protected override CalculationDocument BuildDocument(){var r=Run();return BeamReport.Build(r.Project,true).Build();}
}
}
