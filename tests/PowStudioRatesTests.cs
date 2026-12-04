using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Reflection;using System.Windows.Forms;using BeamScheduleFormatter;
/* v16.1.19: POW Studio step 2 as compact forms and tables, no sheet view (owner, 4 December 2026: "bakit parang excel pa ito tignan";
   "ganitong UI ..."; "gawin compact lang"; "ano yung blank area sa papa ng tabs"). */
static class PowStudioRatesTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static T Get<T>(object o,string n){return (T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);}
 static void Set(object o,string n,object v){o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);}
 static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,a);}
 static IEnumerable<Control> All(Control k){foreach(Control x in k.Controls){yield return x;foreach(var y in All(x))yield return y;}}
 [STAThread]static int Main(){
  var bytes=PowWorkbookForm.BuiltInTemplate();var pow=WbBook.Load(new MemoryStream(bytes));pow.SourceBytes=bytes;PowRateLinks.Apply(pow);var calc=new WbCalc(pow);WbCalc.RunWithLargeStack(()=>calc.CalculateAll());
  /* the hauling sheets read as forms */
  var rsb=PowSheetForm.Parse(pow.Sheet("Hauling - RSB"));Check(rsb.Count==3&&rsb[0].Title.StartsWith("Computation of Cycle Time")&&rsb[1].Number=="II."&&rsb[2].Title=="Material Cost","RSB sections: "+string.Join(" / ",rsb.Select(x=>x.Number+" "+x.Title)));
  var terrain=rsb[0].Parts.OfType<PowSheetForm.Table>().First();Check(terrain.Rows.Count==6&&terrain.Columns.Any(c=>c.Head.EndsWith("Loaded"))&&terrain.Columns.Any(c=>c.Head.EndsWith("Empty"))&&terrain.InheritCol==3,"terrain table "+string.Join(", ",terrain.Columns.Select(c=>c.Head)));
  var items=rsb.SelectMany(x=>x.Parts.OfType<PowSheetForm.Items>()).SelectMany(x=>x.List).ToList();
  Func<string,PowSheetForm.Item> item=l=>items.FirstOrDefault(x=>x.Label.StartsWith(l));
  Check(item("Loading Time")!=null&&item("Loading Time").Input&&item("Loading Time").Col==33,"loading time is an input (AG30)");
  Check(item("Total Cycle Time")!=null&&!item("Total Cycle Time").Input,"total cycle time computed");
  Check(item("Hauling Equipment Used")!=null&&item("Hauling Equipment Used").Equipment&&item("Hauling Equipment Used").Col==31,"equipment chosen from PERR (AE49)");
  Check(item("Hauling Cost")!=null&&item("Hauling Cost").Unit=="/kg.","hauling cost unit");
  var route=rsb[0].Parts.OfType<PowSheetForm.Table>().Skip(1).FirstOrDefault()??rsb.SelectMany(x=>x.Parts.OfType<PowSheetForm.Table>()).First(t=>t.Columns.Any(c=>c.Head=="Coordinates"));Check(route.Rows.Count==3,"route rows "+route.Rows.Count);
  var mat=rsb[2].Parts.OfType<PowSheetForm.Table>().First();Check(mat.Rows.Count==2&&mat.Columns.Last().Head=="Unit","material table with unit");
  var eq=PowSheetForm.Parse(pow.Sheet("Hauling - Equipment"));var eqItems=eq.SelectMany(x=>x.Parts.OfType<PowSheetForm.Items>()).SelectMany(x=>x.List).ToList();
  Check(eqItems.Count(x=>x.Row==29)==3,"totals row: one value per column");var low=eq[1].Parts.OfType<PowSheetForm.Table>().First();Check(low.Rows.Count==3&&low.Columns.Any(c=>c.Head=="Rate"),"lowbed table");
  Check(eqItems.Any(x=>x.Label.StartsWith("Hourly Rental Rate")&&x.Unit.Contains("25mtons")),"lowbed hourly rate note");
  var other=PowSheetForm.Parse(pow.Sheet("Hauling - Other Construction Ma"));var oi=other.SelectMany(x=>x.Parts.OfType<PowSheetForm.Items>()).SelectMany(x=>x.List).ToList();
  Check(oi.Any(x=>x.Row==52&&x.Col==23&&x.Input),"typed factor W52 is an input");Check(other[0].Parts.OfType<PowSheetForm.Text>().Any(x=>x.Label=="Map link"),"map link");
  Check(other.SelectMany(x=>x.Parts.OfType<PowSheetForm.Table>()).Any(t=>t.Rows.Count==7&&t.Columns.Any(c=>c.Head=="Weight")),"other materials table keeps the blank material rows");
  foreach(var s in pow.Sheets.Where(x=>x.Name.StartsWith("Hauling - ")))Check(PowSheetForm.Parse(s).Count>=2,s.Name+" parsed");
  /* OCM / profit follow the bracket table B4:D7 (they had the percentages typed in their formulas) */
  {var ic=pow.Sheet("Indirect Cost");Func<int,int,double> num=(r,c)=>{var cell=ic.Get(r,c);return Convert.ToDouble(cell.Formula!=null?calc.CellValue(ic,cell):cell.Cached);};double dc=num(10,3);int br=dc<=5e6?4:dc<=5e7?5:dc<=1.5e8?6:7;
   Check(ic.Get(12,3).Formula.Contains("$C$4")&&ic.Get(13,3).Formula.Contains("$D$7"),"OCM / profit read the table");Check(Math.Abs(num(12,3)-num(br,3))<1e-12&&Math.Abs(num(13,3)-num(br,4))<1e-12,"same values as the table row "+br);
   var t=ic.Get(br,3);object keep=t.Cached;t.Cached=0.2;WbCalc.RunWithLargeStack(()=>{calc.Reset();calc.CalculateAll();});Check(Math.Abs(num(12,3)-0.2)<1e-12&&Math.Abs(num(14,3)-0.2-num(br,4))<1e-12,"a changed OCM % in the table is used");t.Cached=keep;WbCalc.RunWithLargeStack(()=>{calc.Reset();calc.CalculateAll();});}
  Check(PowWorkbookForm.Typed("1,234.5",3.0) is double&&(double)PowWorkbookForm.Typed("10%",0.1)==0.1&&(string)PowWorkbookForm.Typed("10","Cargo")=="10"&&PowWorkbookForm.Typed("",1.0)==null,"typed values");
  /* step 2 in the window */
  using(var f=new PowWorkbookForm()){f.Width=1300;f.Height=850;f.CreateControl();Set(f,"book",pow);Set(f,"calc",calc);Set(f,"render",new WbRender(pow,calc));
   Call(f,"FillRates");Call(f,"ShowStep",1);f.PerformLayout();var step=Get<Panel[]>(f,"steps")[1];
   Check(!All(step).OfType<NavigationTabs>().Any(),"no nested tab strip (blank band) in step 2");Check(!All(step).Any(x=>x.GetType().Name=="WbSheetView"),"no sheet render in step 2");
   var pills=All(step).OfType<StudioPill>().Select(x=>x.Text).ToList();Check(new[]{"Hauling","CMPD","Labor rates","PERR","Indirect Cost"}.All(pills.Contains)&&pills.Contains("RSB")&&pills.Contains("Equipment"),"pills: "+string.Join(", ",pills));
   Set(f,"haulShown","Hauling - RSB");Call(f,"ShowRatePage","Hauling");var lbl=All(step).OfType<Label>().First(x=>x.Text.StartsWith("Loading Time"));var box=lbl.Parent.Controls.OfType<TextBox>().First();Check(box.Text=="0.05","loading time shown "+box.Text);
   var s=pow.Sheet("Hauling - RSB");Func<int,int,object> v=(r,c)=>{var cell=s.Get(r,c);return cell.Formula!=null?calc.CellValue(s,cell):cell.Cached;};double before=(double)v(32,33);
   box.Text="0.25";Call(f,"CommitCell",s,30,33,box.Text);Check(Math.Abs((double)v(32,33)-before-0.2)<1e-6,"cycle time recomputed "+before+" -> "+v(32,33));
   var grids=All(step).OfType<DataGridView>().ToList();Check(grids.Count>=4&&grids.All(g=>g.Height>40),"hauling tables "+grids.Count);
   var rowsC=grids.Where(g=>g.Columns[0].HeaderText=="COMPUTED VALUE").SelectMany(g=>g.Rows.Cast<DataGridViewRow>()).ToList();Check(rowsC.Any(r=>Convert.ToString(r.Cells[0].Value).StartsWith("Cycle Time")&&Convert.ToString(r.Cells[1].Value)!="")&&rowsC.All(r=>Convert.ToString(r.Cells[1].Value)!=""),"computed values filled");
   Call(f,"ShowRatePage","CMPD");var cg=All(step).OfType<DataGridView>().Single();Check(cg.Rows.Count>1000&&cg.Columns[0].HeaderText=="MATERIAL","CMPD table "+cg.Rows.Count);
   var lb=All(step).OfType<ListBox>().First();lb.SelectedIndex=2;Check(cg.Rows.Cast<DataGridViewRow>().Count(r=>r.Visible)<cg.Rows.Count,"CMPD group filter");
   Call(f,"ShowRatePage","Labor rates");Check(All(step).OfType<DataGridView>().Count()==2,"labor tables");Check(All(step).OfType<Label>().Any(x=>x.Text.StartsWith("Minimum wage")),"minimum wage input");
   Call(f,"ShowRatePage","PERR");var pg=All(step).OfType<DataGridView>().Single();Check(pg.Rows.Count>50&&pg.Columns[1].HeaderText=="EQUIPMENT","PERR table");
   Call(f,"ShowRatePage","Indirect Cost");Check(All(step).OfType<Label>().Any(x=>x.Text.StartsWith("VAT")),"VAT input");Check(!All(step).OfType<Label>().Any(x=>x.Text.StartsWith("EAO")),"the unused EAO 2 % cell is not offered as an input");Check(All(step).OfType<Label>().Any(x=>x.Text.StartsWith("How they are used")),"how the percentages are used");
   /* step 4: review summary first */
   Call(f,"BuildTabs");Call(f,"ShowStep",3);var groups=Get<NavigationTabs>(f,"groups");Check(groups.TabPages[0].Text=="Review summary","review summary first");
   var sg=All(groups.TabPages[0]).OfType<DataGridView>().Single();var comps=sg.Rows.Cast<DataGridViewRow>().Select(r=>Convert.ToString(r.Cells[1].Value)).ToList();
   Check(comps.Any(x=>x.StartsWith("TOTAL DIRECT COST"))&&comps.Contains("Balance")&&sg.Rows.Cast<DataGridViewRow>().All(r=>Convert.ToString(r.Cells[2].Value).StartsWith("₱")),"estimate components: "+string.Join(" | ",comps));
   /* Goal Seek stays open while the steps change */
   f.Show();Call(f,"GoalSeekDialog");var seek=Get<Form>(f,"seekForm");Check(seek!=null&&seek.Visible&&!seek.Modal,"Goal Seek is modeless");Call(f,"ShowStep",1);Check(seek.Visible,"Goal Seek open on another step");
   Call(f,"GoalSeekDialog");Check(Get<Form>(f,"seekForm")==seek,"one Goal Seek window");seek.Close();Application.DoEvents();Check(Get<Form>(f,"seekForm")==null,"closed");}
  Console.WriteLine("PowStudioRatesTests: "+checks+" checks passed");return 0;}
}
