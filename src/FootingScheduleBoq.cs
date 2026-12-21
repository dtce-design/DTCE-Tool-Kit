using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text.RegularExpressions;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the foundation schedule DXF in the Bill of Quantities (owner, 13 December 2026: "sa boq allow mag upload ng foundation schedule. estimate
   based on the schedule"): Footing Estimate > Load foundation schedule DXF reads the Foundation Formatter output (SCHEDULE OF FOUNDATION,
   with the RCDC footing / columns beside each row) or the RCDC FOOTING SCHEDULE itself (grouped as the formatter does) and fills the
   Manual footing schedules - one type per footing mark (L, B, D, cover, the four bar groups) - and one Footing Estimate row per mark with
   the quantity from the schedule. The take-off is the existing footing estimate. */
class FootingImportBar {public int Diameter;public double Spacing;public int Count;public bool Used{get{return Diameter>0;}}}
class FootingImport {public string Mark="",Type="",Reference="",Description="";public double L,B,D,D2;public int Quantity=1;
 /* bottom parallel to L, bottom parallel to B, top parallel to L, top parallel to B (the Footing Estimate order) */
 public FootingImportBar[] Bars=new FootingImportBar[4];public List<string> Notes=new List<string>();}
static class FootingScheduleImport {
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static bool Empty(string s){s=(s??"").Trim();return s==""||s=="-"||s=="--";}
 /* "9 - %%C20mm C/C" (bars per footing) or "%%C20mm @ 150mm C/C" / "#20@150" (spacing) */
 internal static FootingImportBar Bar(string s,string what){var b=new FootingImportBar();if(Empty(s))return b;string t=s.Replace("Ø","%%C").Replace("ø","%%C").Trim();
  var m=Regex.Match(t,@"^(\d+)\s*-\s*(?:%%[cC]|#|T|D|Y)?\s*(\d+(?:\.\d+)?)\s*(?:mm)?");if(m.Success&&!t.Contains("@")){b.Count=int.Parse(m.Groups[1].Value,Ci);b.Diameter=(int)Math.Round(double.Parse(m.Groups[2].Value,Ci));}
  else{double dia,sp;if(!FootingFormatter.Bar(t,out dia,out sp))throw new Exception(what+": bars not read ("+s.Trim()+").");b.Diameter=(int)Math.Round(dia);b.Spacing=sp;}
  if(!RebarDiameters.IsSupported(b.Diameter))throw new Exception(what+": "+RebarDiameters.Message(b.Diameter.ToString(Ci)));if(b.Count==0&&!(b.Spacing>0)||b.Count<0)throw new Exception(what+": bars not read ("+s.Trim()+").");return b;}
 static double Mm(string s,string what,bool required){if(Empty(s)){if(required)throw new Exception(what+" missing.");return 0;}var m=Regex.Match(s,@"\d+(?:\.\d+)?");if(!m.Success)throw new Exception(what+": "+s.Trim()+" is not a number.");return double.Parse(m.Value,Ci);}
 /* the footings of the reference "FC12, FC13: C12,C23,C13" - isolated footings: one per column; combined / strap: one per RCDC footing */
 internal static int Quantity(string type,string reference){var parts=(reference??"").Split(new[]{':'},2);string originals=parts[0],columns=parts.Length>1?parts[1]:"";
  int nOrig=originals.Split(new[]{',',' '},StringSplitOptions.RemoveEmptyEntries).Length,nCol=Regex.Replace(columns,@"\([^)]*\)","").Split(new[]{',',' '},StringSplitOptions.RemoveEmptyEntries).Length;
  string u=(type??"").ToUpperInvariant();if(u.Contains("COMBINED")||u.Contains("STRAP"))return Math.Max(1,nOrig);return Math.Max(1,nCol>0?nCol:nOrig);}
 /* cells as the formatter writes them: mark, type, step, B, L, D1, D2, bottom parallel to B / L, top parallel to B / L, SFR */
 internal static FootingImport FromCells(string[] c,string reference){var f=new FootingImport{Mark=c[0].Trim().ToUpperInvariant(),Type=c[1].Trim(),Reference=(reference??"").Trim()};string w="Footing "+f.Mark;
  if(!Regex.IsMatch(f.Mark,@"^[A-Z][A-Z0-9_-]*$"))throw new Exception("Footing mark "+c[0]+" is not a mark.");
  f.B=Mm(c[3],w+" B",true)/1000;f.L=Mm(c[4],w+" L",true)/1000;f.D=Mm(c[5],w+" D1",true)/1000;f.D2=Mm(c[6],w+" D2",false)/1000;if(!(f.L>0&&f.B>0&&f.D>0))throw new Exception(w+": L, B and D1 must be positive.");
  f.Bars[0]=Bar(c[8],w+" bottom parallel to L");f.Bars[1]=Bar(c[7],w+" bottom parallel to B");f.Bars[2]=Bar(c[10],w+" top parallel to L");f.Bars[3]=Bar(c[9],w+" top parallel to B");
  if(!f.Bars[0].Used&&!f.Bars[1].Used)throw new Exception(w+": no bottom bars.");
  f.Quantity=Quantity(f.Type,f.Reference);f.Description="Footing "+f.Mark+(f.Reference!=""?" ("+f.Reference+")":"");
  if(f.D2>0&&Math.Abs(f.D2-f.D)>1e-6)f.Notes.Add(f.Mark+": D2 "+(f.D2*1000).ToString("0",Ci)+" mm - estimated flat at D1 "+(f.D*1000).ToString("0",Ci)+" mm");
  if(!Empty(c[2]))f.Notes.Add(f.Mark+": step "+c[2].Trim()+" not in the flat footing take-off");
  return f;}
 static string Key(string t){return Regex.Replace((t??"").ToUpperInvariant(),@"\s+","");}
 /* footing labels of a layout: every TEXT / MTEXT equal to the mark (owner, 18 December 2026: schedule without the RCDC footing / columns -
    "quantity 1"); skip = texts that are the schedule's own cells */
 internal static Dictionary<string,int> LabelCounts(Dxf d,Func<Entity,bool> skip){var counts=new Dictionary<string,int>();
  foreach(var e in d.ModelEntities().Where(e=>e.Type=="TEXT"||e.Type=="MTEXT")){if(skip!=null&&skip(e))continue;string k=Key(FootingScheduleReader.Plain(e));if(k=="")continue;int n;counts.TryGetValue(k,out n);counts[k]=n+1;}
  return counts;}
 static bool IsMat(FootingImport f){return (f.Type??"").ToUpperInvariant().Contains("MAT");}
 /* marks without a reference: quantity from the layout labels, else 1 with one note for all of them */
 internal static void QuantitiesFromLayout(List<FootingImport> list,Dictionary<string,int> labels,string source){var none=new List<string>();var counted=new List<string>();
  foreach(var f in list.Where(f=>f.Reference==""&&!IsMat(f))){int n=0;if(labels!=null)labels.TryGetValue(Key(f.Mark),out n);
   if(n>0){f.Quantity=n;counted.Add(f.Mark+" "+n);}else{f.Quantity=1;none.Add(f.Mark);}}
  if(counted.Count>0)list[0].Notes.Add("Quantities counted from the footing labels in "+source+": "+string.Join(", ",counted)+".");
  if(none.Count>0)list[0].Notes.Add(Range(none)+": no RCDC footing / columns beside the rows"+(labels!=null?" and no label in "+source:"")+" - quantity 1 each. Type the number in Footing Estimate > Quantity, or load the foundation layout DXF with the schedule (Ctrl+click both).");}
 static string Range(List<string> marks){return marks.Count<=3?string.Join(", ",marks):marks[0]+" to "+marks[marks.Count-1]+" ("+marks.Count+" marks)";}
 /* the Foundation Formatter output: rows by the template rules, the reference text beside each row */
 internal static List<FootingImport> ReadRevised(Dxf d,Dxf layout=null){var ents=d.ModelEntities();var texts=ents.Where(e=>e.Type=="MTEXT").ToList();var rows=FootingFormatter.ReadRevisedCells(d);var list=new List<FootingImport>();
  foreach(var r in rows){var refText=texts.Where(e=>e.Num(10)>r.Right&&Math.Abs(e.Num(20)-r.Y)<=r.Height/2+0.01).Select(SlabFormatter.Plain).Where(t=>t.Contains(":")&&!t.ToUpperInvariant().Contains("RCDC FOOTING")).FirstOrDefault();list.Add(FromCells(r.Cells,refText));}
  if(list.Count>0&&layout==null&&list.Any(f=>f.Reference==""&&!IsMat(f))&&rows.Count>0){
   /* the Foundation Formatter "layout + schedule" DXF: the layout labels are the mark texts outside the schedule rows */
   var cells=new HashSet<Entity>();var all=d.ModelEntities().Where(e=>e.Type=="TEXT"||e.Type=="MTEXT").ToList();
   foreach(var r in rows){var own0=all.Where(e=>Math.Abs(e.Num(20)-r.Y)<=r.Height/2+0.01&&e.Num(10)<=r.Right&&Key(FootingScheduleReader.Plain(e))==Key(r.Cells[0])).OrderByDescending(e=>e.Num(10)).FirstOrDefault();if(own0!=null)cells.Add(own0);}
   var own=LabelCounts(d,e=>cells.Contains(e));QuantitiesFromLayout(list,own.Values.Sum()>0?own:null,"this DXF");}
  else if(list.Count>0&&layout!=null)QuantitiesFromLayout(list,LabelCounts(layout,null),"the layout");
  return list;}
 /* the RCDC original: grouped (identical footings merged) as the formatter does, bar counts over the width */
 internal static List<FootingImport> ReadRcdc(string raw,double cover){string material;var res=FootingFormatter.Group(FootingScheduleReader.Read(raw,out material),"F",true,cover,true);
  return res.Select(g=>{var f=FromCells(g.Cells,g.Originals+": "+g.Columns);if(g.Source.Any(s=>!Empty(s.StirB)||!Empty(s.StirL)))f.Notes.Add(f.Mark+": RCDC stirrups not in the footing take-off");return f;}).ToList();}
 static bool IsRevised(Dxf d){return d.ModelEntities().Any(e=>(e.Type=="MTEXT"||e.Type=="TEXT")&&SlabFormatter.Plain(e).ToUpperInvariant().Contains("SCHEDULE OF FOUNDATION"));}
 public static List<FootingImport> Read(string raw,double cover){return Read(raw,cover,null);}
 /* layoutRaw: the foundation layout DXF picked with the schedule (optional) - counts the footings of marks without RCDC footing / columns */
 public static List<FootingImport> Read(string raw,double cover,string layoutRaw){var d=Dxf.Parse(raw);var layout=layoutRaw==null?null:Dxf.Parse(layoutRaw);if(IsRevised(d))return ReadRevised(d,layout);
  if(FootingScheduleReader.IsSchedule(d))return ReadRcdc(raw,cover);throw new Exception("No SCHEDULE OF FOUNDATION (Foundation Formatter) or FOOTING SCHEDULE (RCDC) found in this DXF.");}
 /* two files picked: the one with the schedule, and the layout */
 public static void Split(IList<string> paths,out string schedule,out string layout){schedule=null;layout=null;if(paths.Count>2)throw new Exception("Choose the foundation schedule DXF and, if you have it, its layout DXF (two files at most).");
  foreach(var p in paths){var d=Dxf.Read(p);bool isSchedule=IsRevised(d)||FootingScheduleReader.IsSchedule(d);
   if(isSchedule&&schedule==null)schedule=p;else if(!isSchedule&&layout==null)layout=p;else throw new Exception(isSchedule?"Both files are foundation schedules. Choose one schedule and its layout.":"Neither file is a foundation schedule.");}
  if(schedule==null)throw new Exception("No SCHEDULE OF FOUNDATION (Foundation Formatter) or FOOTING SCHEDULE (RCDC) found in the chosen DXF.");}
}
partial class ProgramOfWorksForm {
 void FootingDxfButton(){var tab=tabs.TabPages.Cast<TabPage>().First(p=>p.Text=="Footing Estimate");var bar=tab.Controls.OfType<FlowLayoutPanel>().First();Button(bar,"Load foundation schedule DXF",LoadFootingScheduleDxf);}
 void LoadFootingScheduleDxf(){string path;string[] picked;using(var d=new OpenFileDialog{Filter="Foundation schedule DXF|*.dxf",Multiselect=true,Title="Foundation schedule DXF (Foundation Formatter output or the RCDC footing schedule; Ctrl+click its layout too)"}){if(d.ShowDialog(this)!=DialogResult.OK)return;picked=d.FileNames;}
  try{string layout;FootingScheduleImport.Split(picked,out path,out layout);double cover=(double)rcCovers["Footing"].Value;var list=FootingScheduleImport.Read(File.ReadAllText(path),cover,layout==null?null:File.ReadAllText(layout));double depth;if(!AskExcavationDepth(list,out depth))return;var notes=LoadFootingSchedule(list,depth);
   AppMessage.Show(this,"Loaded "+Path.GetFileName(path)+": "+list.Count+" footing marks ("+list.Sum(f=>f.Quantity)+" footings) in Manual footing schedules, one Footing Estimate row per mark."+(notes.Count>0?"\n\n"+string.Join("\n",notes.Take(8))+(notes.Count>8?"\n...":""):"")+"\n\nThe loaded types open now in Manual footing schedules (Edit / Delete there); quantity and depth are edited on the Footing Estimate rows.","Foundation schedule DXF",MessageBoxButtons.OK,MessageBoxIcon.Information);OpenSchedule("Footing");}
  catch(Exception ex){AppMessage.Show(this,ex.Message,"Foundation schedule DXF",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 /* the schedule has no excavation depth: asked once for the new rows (rows already there keep theirs) */
 bool AskExcavationDepth(List<FootingImport> list,out double depth){depth=0;double deepest=list.Max(f=>f.D);using(var form=new Form{Text="Excavation depth",FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,StartPosition=FormStartPosition.CenterParent,ClientSize=new System.Drawing.Size(460,190)}){
   var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(16),WrapContents=false};flow.Controls.Add(new Label{Text="Excavation depth of the footings, ground level to the bottom of the pit (m). The schedule has no depth; footing rows already on the Footing Estimate keep their own.",Width=420,Height=56});
   var box=new NumericUpDown{DecimalPlaces=2,Increment=0.05m,Minimum=(decimal)Math.Round(deepest+0.10,2),Maximum=20,Value=(decimal)Math.Max(1.50,Math.Round(deepest+0.10,2)),Width=120};flow.Controls.Add(box);
   var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(10)};var ok=new Button{Text="Load",AutoSize=true,DialogResult=DialogResult.OK};var cancel=new Button{Text="Cancel",AutoSize=true,DialogResult=DialogResult.Cancel};bottom.Controls.Add(cancel);bottom.Controls.Add(ok);form.AcceptButton=ok;form.CancelButton=cancel;form.Controls.Add(flow);form.Controls.Add(bottom);PowTheme.Apply(form);
   if(form.ShowDialog(this)!=DialogResult.OK)return false;depth=(double)box.Value;return true;}}
 /* fills the schedule and the estimate rows; returns the notes for the message */
 internal List<string> LoadFootingSchedule(List<FootingImport> list,double depth){var m=memberSchedules.First(x=>x.Kind=="Footing");var fs=m.Schedule;var est=m.Estimate;int markAt=est.Columns[ScheduleMarkColumn].Index;var notes=list.SelectMany(f=>f.Notes).ToList();
  if(list.GroupBy(f=>f.Mark,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))throw new Exception("Duplicate footing mark in the schedule.");
  bool before=filling;filling=true;try{
  /* the input method of each bar group follows the schedule (bars per footing or spacing); with both (also on other footing rows) the rows keep their own */
  var others=est.Rows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow&&!list.Any(f=>string.Equals(f.Mark,Convert.ToString(r.Cells[markAt].Value).Trim(),StringComparison.OrdinalIgnoreCase))).ToList();
  for(int n=0;n<4;n++){if(footingInputMethods[n]==null)continue;var used=list.Select(f=>f.Bars[n]).Where(b=>b.Used).ToList();if(used.Count==0)continue;int b0=8+3*n;
   bool count=used.All(b=>b.Count>0)&&!others.Any(r=>PositiveFootingInput(Cell(r,b0+1))),spacing=used.All(b=>b.Count==0)&&!others.Any(r=>PositiveFootingInput(Cell(r,b0+2)));
   int mode=count?1:spacing?0:2;if(mode==2&&footingInputMethods[n].Items.Count==2)footingInputMethods[n].Items.Add("Use mixed saved row methods");if(footingInputMethods[n].SelectedIndex!=mode){footingInputMethods[n].SelectedIndex=mode;notes.Add(new[]{"Bottom bars parallel to L","Bottom bars parallel to B","Top bars parallel to L","Top bars parallel to B"}[n]+": input method set to "+footingInputMethods[n].Text+" (Foundation / Footing Settings).");}}
   var made=new Dictionary<FootingImport,DataGridViewRow>();
   foreach(var f in list){foreach(var r in fs.Rows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow&&string.Equals(Convert.ToString(r.Cells[0].Value).Trim(),f.Mark,StringComparison.OrdinalIgnoreCase)).ToList())fs.Rows.Remove(r);
    var v=new object[fs.Columns.Count];for(int i=0;i<v.Length;i++)v[i]="";v[0]=f.Mark;v[1]=f.Description;v[2]=f.L.ToString("0.###",Ci);v[3]=f.B.ToString("0.###",Ci);v[4]=f.D.ToString("0.###",Ci);v[5]="";
    for(int n=0;n<4;n++){var b=f.Bars[n];int at=6+3*n;if(!b.Used)continue;v[at]=b.Diameter.ToString(Ci);if(b.Count>0)v[at+2]=b.Count.ToString(Ci);else v[at+1]=b.Spacing.ToString("0.##",Ci);}v[18]="0";fs.Rows.Add(v);
    var row=est.Rows.Cast<DataGridViewRow>().FirstOrDefault(r=>!r.IsNewRow&&string.Equals(Convert.ToString(r.Cells[markAt].Value).Trim(),f.Mark,StringComparison.OrdinalIgnoreCase));
    if(row==null){int i=est.Rows.Add();row=est.Rows[i];foreach(var kv in new Dictionary<int,string>{{20,"0"},{21,"Formed sides"},{22,"100"},{23,"20"},{24,"10"},{25,"21"},{26,"40"},{27,"60"}})if(Convert.ToString(row.Cells[kv.Key].Value)=="")row.Cells[kv.Key].Value=kv.Value;row.Cells[6].Value=depth.ToString("0.###",Ci);}
    /* owner (21 December 2026, "yung footing ID gawin F-XXX huwag IF MF"): the Entry ID stays automatic (F-001 ...); the schedule
       mark goes only in the Schedule mark column. An ID copied from the mark by an earlier import is cleared so it is renumbered. */
    if(string.Equals(Convert.ToString(row.Cells[0].Value).Trim(),f.Mark,StringComparison.OrdinalIgnoreCase))row.Cells[0].Value="";made[f]=row;
    row.Cells[1].Value=f.Description;row.Cells[5].Value=f.Quantity.ToString(Ci);if(Convert.ToString(row.Cells[6].Value).Trim()=="")row.Cells[6].Value=depth.ToString("0.###",Ci);}
   RefreshScheduleMarks(m);foreach(var kv in made)if(kv.Value.Index>=0&&Convert.ToString(kv.Value.Cells[markAt].Value).Trim()=="")kv.Value.Cells[markAt].Value=kv.Key.Mark;}
  finally{filling=before;}SyncFootingReinforcement();RefreshScheduleMarks(m);Recalculate();return notes;}
}
}
