using System;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* Rebar grade per row (v16.10.78): the choice, the regraded lengths, the options of a row and the lap of a line in its own grade. */
class RowGradeTests {
 static int checks;static void Check(bool x,string message){if(!x)throw new Exception(message);checks++;}
 [STAThread]static void Main(){
  int s,l;Check(!RowGrade.Parse(RowGrade.Same,out s,out l)&&!RowGrade.Parse("",out s,out l)&&!RowGrade.Parse("Grade 50",out s,out l),"Same / blank / unknown keep the settings");
  Check(RowGrade.Parse("Grade 40 (all bars)",out s,out l)&&s==40&&l==40,"Grade 40 all");Check(RowGrade.Parse("Grade 60 ≤12 mm / Grade 40 ≥16 mm",out s,out l)&&s==60&&l==40,"Mixed choice");
  var g60=CalculationStore.Resolve(28,40,275,60,420);var g40=RowGrade.Regrade(g60,40,40);
  Check(g40!=g60&&g40.GradeLarge==40&&g40.FyLarge==275&&g40.GradeSmall==40&&g40.FySmall==275&&g40.Input.Fc==28,"Regrade keeps fc, sets grade and fy");
  Check(RowGrade.Regrade(g60,40,60)==g60,"Same grades keep the configuration");Check(RowGrade.Regrade(g60,40,40)==g40,"Regrade cached");
  Check(g40.Values(16,false).Ld<g60.Values(16,false).Ld,"G40 development shorter than G60");
  Check(RowGrade.ForLine(g60,16,40).GradeLarge==40&&RowGrade.ForLine(g60,12,40)==g60,"Line configuration follows its grade");
  var o=new EstimateOptions{LengthConfig=g60,GradeSmall=40,Grade=60,Fc=28};Check(RowGrade.Options(o,"")==o,"Blank row keeps the options");
  var r=RowGrade.Options(o,"Grade 40 (all bars)");Check(r!=o&&r.Grade==40&&r.GradeFor(20)==40&&r.LengthConfig.GradeLarge==40&&o.Grade==60&&r.Cover==o.Cover,"Row options are a copy with the row grades");
  /* lap of a long G40 bar in a G60 project */
  var a=new EstimateInput{Quantity="1",Result=new BeamEstimate()};a.Result.Lines.Add(new EstimateLine{Part="Bottom",Grade=40,Diameter=16,PiecesPerBeam=2,CutLength=9});
  var b=new EstimateInput{Quantity="1",Result=new BeamEstimate()};b.Result.Lines.Add(new EstimateLine{Part="Bottom",Grade=60,Diameter=16,PiecesPerBeam=2,CutLength=9});
  var da=CommercialBars.Demands(new[]{a},g60).Single();var db=CommercialBars.Demands(new[]{b},g60).Single();
  Check(da.Grade==40&&db.Grade==60&&da.Lap>0&&da.Lap<db.Lap,"Lap in the line's own grade");
  Check(Math.Abs(db.Lap-g60.Rounded(g60.Values(16,false).Lap)/1000)<1e-9,"Lap of the settings grade unchanged");
  /* the grid column */
  var grid=new DataGridView();grid.Columns.Add("A","A");RowGrade.Add(grid);RowGrade.Add(grid);Check(grid.Columns.Cast<DataGridViewColumn>().Count(c=>c.Name==RowGrade.Column)==1,"One grade column");
  grid.Rows.Add();var row=grid.Rows[0];Check(RowGrade.Of(row)=="","New row same as settings");RowGrade.Set(row,"Grade 40 (all bars)");Check(RowGrade.Of(row)=="Grade 40 (all bars)","Set / read");
  RowGrade.Set(row,"nonsense");Check(RowGrade.Of(row)=="","Unknown text read as same");
  Check(RowGrade.Label("Grade 40 (all bars)").Contains("G40")&&RowGrade.Label("")=="","Report label");
  Console.WriteLine("PASS: "+checks+" rebar grade per row checks.");
 }
}
