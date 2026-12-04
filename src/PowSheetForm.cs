using System;using System.Collections.Generic;using System.Linq;using System.Text.RegularExpressions;
namespace BeamScheduleFormatter {
/* A hauling sheet read as a form (owner, 4 December 2026: "bakit parang excel pa ito tignan"; "ganitong UI, sabi ko yung printed file na
   ang magiging kamukha ng excel file"; "gawin compact lang"): the sheet's own layout is found from its labels, not fixed rows - roman
   numeral sections (I., II., III. in column A), tables (a header row of three or more labels, an optional second header row, then the
   data rows), lettered items (a., b. ... in column C with the label in E and the value after "=" or as the last number / formula of the
   row) and loose text (a map link). Inputs are the cells without a formula; formulas are shown as computed values. Printing still prints
   the sheet itself. */
static class PowSheetForm {
 internal sealed class Column{public int Col;public string Head;}
 internal sealed class Item{public string Label,Unit="",Note="";public int Row,Col;public bool Input,Equipment;}
 internal abstract class Part{}
 internal sealed class Table:Part{public readonly List<Column> Columns=new List<Column>();public readonly List<int> Rows=new List<int>();public int InheritCol;}
 internal sealed class Items:Part{public readonly List<Item> List=new List<Item>();}
 internal sealed class Text:Part{public int Row,Col;public string Label;}
 internal sealed class Section{public string Number="",Title="";public readonly List<Part> Parts=new List<Part>();}
 static readonly Regex Roman=new Regex(@"^[IVXL]+\.$"),Letter=new Regex(@"^[a-z]{1,2}\.$");
 static string Str(WbCell c){return c!=null&&c.Formula==null&&c.ArrayMaster==null&&c.Cached is string?((string)c.Cached).Trim():null;}
 static bool IsFormula(WbCell c){return c!=null&&(c.Formula!=null||c.ArrayMaster!=null||c.IsArrayMaster);}
 static bool Filled(WbCell c){return c!=null&&(IsFormula(c)||(c.Cached!=null&&!(c.Cached is string&&((string)c.Cached).Trim()=="")));}
 static List<WbCell> RowCells(WbSheet s,int r){var list=new List<WbCell>();for(int c=1;c<=s.MaxCol;c++){var cell=s.Get(r,c);if(Filled(cell))list.Add(cell);}return list;}
 /* decorations between the columns of a printed row: ":", "=", "+", "x" */
 static bool Decoration(string t){return t==":"||t=="="||t=="+"||t=="x"||t=="X"||t=="-";}
 internal static List<Section> Parse(WbSheet s){var list=new List<Section>();if(s==null)return list;int end=s.MaxRow;
  for(int r=1;r<=s.MaxRow;r++)foreach(var c in RowCells(s,r)){var t=Str(c);if(t!=null&&t.StartsWith("Preparation and Submission",StringComparison.OrdinalIgnoreCase)){end=Math.Min(end,r-1);break;}}
  int start=0;for(int r=1;r<=end&&start==0;r++)if(Roman.IsMatch(Str(s.Get(r,1))??""))start=r;if(start==0)return list;
  Section cur=null;Items run=null;
  for(int r=start;r<=end;r++){var cells=RowCells(s,r);if(cells.Count==0)continue;string a=Str(s.Get(r,1))??"";
   if(Roman.IsMatch(a)){cur=new Section{Number=a,Title=cells.Where(c=>c.Col>1).Select(Str).FirstOrDefault(t=>!string.IsNullOrEmpty(t))??""};list.Add(cur);run=null;continue;}
   if(cur==null)continue;
   if(IsItem(s,r)){var item=ReadItem(s,r,cells,cur.Parts.OfType<Table>().LastOrDefault());if(item==null)continue;if(run==null){run=new Items();cur.Parts.Add(run);}run.List.AddRange(item);continue;}
   run=null;
   if(IsHeader(cells)){var t=ReadTable(s,r,end,cells,out r);if(t.Rows.Count>0)cur.Parts.Add(t);continue;}
   var texts=cells.Where(c=>Str(c)!=null&&!Decoration(Str(c))).ToList();if(texts.Count==1&&cells.Count==1){var t=Str(texts[0]);cur.Parts.Add(new Text{Row=r,Col=texts[0].Col,Label=t.StartsWith("http",StringComparison.OrdinalIgnoreCase)?"Map link":"Note"});}}
  return list;}
 static bool IsItem(WbSheet s,int r){return Letter.IsMatch(Str(s.Get(r,3))??"");}
 static bool IsHeader(List<WbCell> cells){int n=0;foreach(var c in cells){var t=Str(c);if(t==null)return false;if(!Decoration(t))n++;}return n>=3;}
 /* one lettered row: label in E (or the first text after C), value after "=" or the last number / formula, unit and notes from the texts */
 static List<Item> ReadItem(WbSheet s,int r,List<WbCell> cells,Table above){var after=cells.Where(c=>c.Col>3).ToList();var labelCell=after.FirstOrDefault(c=>Str(c)!=null&&!Decoration(Str(c)));if(labelCell==null)return null;
  var rest=after.Where(c=>c.Col>labelCell.Col).ToList();WbCell value=null;var eq=rest.FirstOrDefault(c=>Str(c)=="=");
  if(eq!=null){var lastEq=rest.Last(c=>Str(c)=="=");value=rest.FirstOrDefault(c=>c.Col>lastEq.Col);}
  if(value==null){var nums=rest.Where(c=>IsFormula(c)||c.Cached is double).ToList();
   /* a totals row under a table ("a. Total" of distance, loaded and empty time): one value per table column */
   if(nums.Count>1&&above!=null&&nums.All(c=>above.Columns.Any(k=>k.Col==c.Col)))return nums.Select(c=>new Item{Label=Str(labelCell)+" · "+above.Columns.First(k=>k.Col==c.Col).Head,Row=r,Col=c.Col,Input=!IsFormula(c)}).ToList();
   value=nums.LastOrDefault();}
  if(value==null)return null;
  var item=new Item{Label=Str(labelCell),Row=r,Col=value.Col,Input=!IsFormula(value)};
  item.Unit=string.Join(" ",rest.Where(c=>c.Col>value.Col&&Str(c)!=null&&!Decoration(Str(c))).Select(Str));
  item.Note=string.Join(" ",rest.Where(c=>c.Col<value.Col&&Str(c)!=null&&!Decoration(Str(c))).Select(Str));
  item.Equipment=item.Input&&value.Cached is string&&item.Label.IndexOf("Equipment Used",StringComparison.OrdinalIgnoreCase)>=0;
  var list=new List<Item>{item};
  /* a number typed inside the row's formula (e.g. the 8 hours of "Q x 8 / Q") is an input of its own */
  foreach(var c in rest.Where(c=>c.Col<value.Col&&c.Cached is double&&!IsFormula(c)))list.Insert(0,new Item{Label=item.Label+" - factor",Row=r,Col=c.Col,Input=true,Unit=item.Note});
  return list;}
 static Table ReadTable(WbSheet s,int r,int end,List<WbCell> head,out int last){var t=new Table();var heads=head.Where(c=>!Decoration(Str(c))).ToList();int next=r+1;List<WbCell> sub=null;
  var nextCells=next<=end?RowCells(s,next):new List<WbCell>();if(nextCells.Count>0&&!IsItem(s,next)&&nextCells.All(c=>Str(c)!=null)&&!Filled(s.Get(next,heads[0].Col))){sub=nextCells;next++;}
  for(int i=0;i<heads.Count;i++){int from=heads[i].Col,to=i+1<heads.Count?heads[i+1].Col:int.MaxValue;var subs=sub==null?new List<WbCell>():sub.Where(c=>c.Col>=from&&c.Col<to).ToList();
   if(subs.Count==0)t.Columns.Add(new Column{Col=from,Head=Str(heads[i])});else foreach(var c in subs)t.Columns.Add(new Column{Col=c.Col,Head=Str(heads[i])+" · "+Str(c)});}
  last=next-1;
  for(int k=next;k<=end;k++){if(IsItem(s,k)||Roman.IsMatch(Str(s.Get(k,1))??""))break;var cells=RowCells(s,k);if(cells.Count==0){if(t.Rows.Count>0)break;continue;}t.Rows.Add(k);last=k;}
  /* units printed after the last column ("/kg.", "/bag") */
  int lastCol=t.Columns.Max(c=>c.Col);var unit=t.Rows.SelectMany(k=>RowCells(s,k)).Where(c=>c.Col>lastCol&&Str(c)!=null&&!Decoration(Str(c))).GroupBy(c=>c.Col).OrderByDescending(g=>g.Count()).FirstOrDefault();
  if(unit!=null)t.Columns.Add(new Column{Col=unit.Key,Head="Unit"});
  if(t.Columns[0].Head.IndexOf("Terrain",StringComparison.OrdinalIgnoreCase)>=0)t.InheritCol=t.Columns[0].Col;
  return t;}
}
}
