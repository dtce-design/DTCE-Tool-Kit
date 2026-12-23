using System;using System.Collections.Generic;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* Rebar grade per row (owner, 23 December 2026: "WHAT IF MERON AKONG SECTION NA NAGRERQUIRE NA MAY GRADE 40 OR GRADE 60?";
   "SYEMPRE MAAFFECT NA LAHAT IF GINAWA KO YON"): a "Rebar grade" column in the RC estimates. "Same as settings" (blank) keeps the member
   settings; another choice sets the grades of that row only. The row's bars carry the chosen grade (purchase, reports, BBS) and their
   development / lap lengths come from the member configuration with the row's grades and fy (Regrade), so a G40 row of a G60 project gets
   G40 lengths. */
static class RowGrade {
 internal const string Column="RebarGrade";
 internal const string Same="Same as settings";
 internal static readonly string[] Choices={Same,"Grade 40 (all bars)","Grade 60 (all bars)","Grade 40 ≤12 mm / Grade 60 ≥16 mm","Grade 60 ≤12 mm / Grade 40 ≥16 mm"};
 static readonly int[][] Grades={null,new[]{40,40},new[]{60,60},new[]{40,60},new[]{60,40}};
 internal static void Add(DataGridView grid){if(grid==null||grid.Columns.Contains(Column))return;
  var c=new DataGridViewComboBoxColumn{Name=Column,HeaderText="Rebar grade",Width=190,FlatStyle=FlatStyle.Flat,SortMode=DataGridViewColumnSortMode.NotSortable,DisplayStyle=DataGridViewComboBoxDisplayStyle.ComboBox,
   ToolTipText="Same as settings: the grades of the member settings. Choose another grade to change this row only - its bars, lap and development lengths and the bars to buy follow it."};
  c.Items.AddRange(Choices);grid.Columns.Add(c);}
 internal static string Of(DataGridViewRow row){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(Column))return "";
  var v=Convert.ToString(row.Cells[row.DataGridView.Columns[Column].Index].Value).Trim();return v==Same?"":v;}
 internal static void Set(DataGridViewRow row,string choice){if(row==null||row.DataGridView==null||!row.DataGridView.Columns.Contains(Column))return;
  row.Cells[row.DataGridView.Columns[Column].Index].Value=Choices.Contains(choice)?choice:Same;}
 /* the grades of a choice (small = 12 mm and below, large = 16 mm and above); false for "Same as settings" or an unknown text */
 internal static bool Parse(string choice,out int small,out int large){small=large=0;int i=Array.IndexOf(Choices,(choice??"").Trim());if(i<=0)return false;small=Grades[i][0];large=Grades[i][1];return true;}
 static double Fy(int grade,LengthConfiguration c){if(c!=null){if(c.GradeSmall==grade)return c.FySmall;if(c.GradeLarge==grade)return c.FyLarge;}return grade==40?275:420;}
 /* the member configuration with other grades: same inputs (fc, cover, rounding ...), fy of the grade */
 internal static LengthConfiguration Regrade(LengthConfiguration c,int small,int large){if(c==null)return null;if(c.GradeSmall==small&&c.GradeLarge==large)return c;
  var known=cache.GetOrCreateValue(c);LengthConfiguration r;if(known.TryGetValue(small*100+large,out r))return r;
  r=CalculationStore.Clone(c);r.FySmall=Fy(small,c);r.FyLarge=Fy(large,c);r.GradeSmall=small;r.GradeLarge=large;r.Name=c.Name+" (row grade G"+small+" / G"+large+")";known[small*100+large]=r;return r;}
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<LengthConfiguration,Dictionary<int,LengthConfiguration>> cache=new System.Runtime.CompilerServices.ConditionalWeakTable<LengthConfiguration,Dictionary<int,LengthConfiguration>>();
 /* the configuration for the lap of one line: the line's own grade for its diameter */
 internal static LengthConfiguration ForLine(LengthConfiguration c,int diameter,int grade){if(c==null||grade<=0||diameter>12&&diameter<16)return c;
  int small=c.GradeSmall,large=c.GradeLarge;if(diameter<=12)small=grade;else large=grade;return Regrade(c,small,large);}
 /* the member configuration of a row */
 internal static LengthConfiguration Config(LengthConfiguration c,string choice){int small,large;return Parse(choice,out small,out large)?Regrade(c,small,large):c;}
 /* the estimate options of a row */
 internal static EstimateOptions Options(EstimateOptions o,string choice){int small,large;if(o==null||!Parse(choice,out small,out large))return o;if(o.GradeSmall==small&&o.Grade==large)return o;
  var r=(EstimateOptions)o.Copy();r.GradeSmall=small;r.Grade=large;r.LengthConfig=Regrade(o.LengthConfig,small,large);return r;}
 /* short label for reports: "G40 / G60" */
 internal static string Label(string choice){int s,l;return Parse(choice,out s,out l)?"G"+s+" (12 mm and below) / G"+l+" (16 mm and above), set on this row":"";}
}
}
