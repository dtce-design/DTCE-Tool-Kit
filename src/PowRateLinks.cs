using System;using System.Collections.Generic;using System.Linq;
namespace BeamScheduleFormatter {
/* DUPA prices follow the rate sheets only (owner, 3 December 2026: "yung sa dupa yung prices hindi napapalitan doon. Dapat sa cmpd lang
   napapalitan pati equipment and labor rates. Tapos isama yung buong computation ng labor rates"):
   - Labor: the classification rates (Table124 Hourly / Daily Rate) come from the labor rate computation of the same sheet (Table1: minimum
     wage x LCF, monthly, leaves, 13th month pay, SSS, PhilHealth, Pag-IBIG, rate per month / day / hour) by Category, not typed values;
   - DUPA: labor hourly rates from Labor, equipment hourly rates from PERR, material unit costs from CMPD (or the hauling sheets), and the
     amounts computed - typed copies in the template become those formulas;
   - the DUPA rate / unit cost / amount cells cannot be typed in the app: prices are changed in CMPD, PERR and Labor. */
static class PowRateLinks {
 internal sealed class Report{public int Labor,Rates,Hauling,Filled,LumpSums,Amounts,Added,Groups,PerrColumns,PerrRanges,PerrRows;public readonly List<string> PerrNotes=new List<string>();public readonly List<string> NotFound=new List<string>();}
 enum Part{None,Labor,Equipment,Material}
 internal const int RateCol=8,AmountCol=9,NameCol=3;
 internal static bool IsDupa(WbSheet s){var v=s.Get(4,1);return v!=null&&"DETAILED UNIT PRICE ANALYSIS".Equals(Convert.ToString(v.Cached),StringComparison.OrdinalIgnoreCase);}
 static string Text(WbSheet s,int r,int c){var x=s.Get(r,c);return x==null||x.Cached==null?"":Convert.ToString(x.Cached).Trim();}
 static bool IsFormula(WbCell c){return c!=null&&(c.Formula!=null||c.ArrayMaster!=null||c.IsArrayMaster);}
 static void SetFormula(WbCell c,string f){c.Formula=f;c.Ast=null;c.Value=null;c.State=0;}
 static HashSet<string> Column(WbBook b,string table,string column){var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);WbTable t;if(!b.Tables.TryGetValue(table,out t))return set;var s=b.Sheet(t.Sheet);int c=t.ColumnIndex(column);if(s==null||c<0)return set;
  for(int r=t.R1+Math.Max(1,t.HeaderRows);r<=t.R2;r++){var v=Text(s,r,c);if(v!="")set.Add(v);}return set;}
 static HashSet<string> SheetColumn(WbBook b,string sheet,int col){var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var s=b.Sheet(sheet);if(s==null)return set;foreach(var c in s.Cells.Values)if(c.Col==col&&c.Cached!=null){var v=Convert.ToString(c.Cached).Trim();if(v!="")set.Add(v);}return set;}
 /* the rows of a DUPA sheet and the part they belong to; header / subtotal rows are None */
 static IEnumerable<KeyValuePair<int,Part>> Rows(WbSheet s){var part=Part.None;for(int r=20;r<=s.MaxRow;r++){string b=Text(s,r,2).ToUpperInvariant();
   if(b=="LABOR")part=Part.Labor;else if(b=="EQUIPMENT")part=Part.Equipment;else if(b=="MATERIAL"||b=="MATERIALS")part=Part.Material;
   else if(b.StartsWith("SUB TOTAL")||b.StartsWith("TOTAL")||b.StartsWith("OUTPUT")||b.StartsWith("DIRECT"))part=Part.None;
   else if(part!=Part.None&&Text(s,r,NameCol)!=""&&!b.StartsWith("DESIGNATION")&&!b.StartsWith("NAME"))yield return new KeyValuePair<int,Part>(r,part);}}
 internal static Report Apply(WbBook b){var rep=new Report();if(b==null)return rep;
  /* Labor classifications from the labor rate computation */
  WbTable cls,comp;if(b.Tables.TryGetValue("Table124",out cls)&&b.Tables.TryGetValue("Table1",out comp)){var s=b.Sheet(cls.Sheet);var cats=Column(b,"Table1","Category");int hc=cls.ColumnIndex("Hourly Rate"),dc=cls.ColumnIndex("Daily Rate"),nc=cls.ColumnIndex("Classification");
   if(s!=null&&hc>0&&dc>0&&nc>0)for(int r=cls.R1+Math.Max(1,cls.HeaderRows);r<=cls.R2;r++){string name=Text(s,r,nc);if(name==""||!cats.Contains(name))continue;string a=WbBook.ColumnName(nc)+r;
    var h=s.GetOrAdd(r,hc);if(!IsFormula(h)){SetFormula(h,"INDEX(Table1[Rate per Hour],MATCH("+a+",Table1[Category],0))");rep.Labor++;}
    var d=s.GetOrAdd(r,dc);if(!IsFormula(d)){SetFormula(d,"INDEX(Table1[Rate per Day],MATCH("+a+",Table1[Category],0))");rep.Labor++;}}}
  Perr(b,rep);var pending=new List<Pending>();var labor=Column(b,"Table124","Classification");var equipment=SheetColumn(b,"PERR",6);var materials=CmpdItems(b);
  /* where other DUPAs take a price from a sheet of its own (RSB, aggregates ... from the Hauling sheets; owner: "meron yung nakalink yung
     price ng rsb sa hauling sheet"), a DUPA that typed the same item takes it from there too, before Labor / PERR / CMPD */
  var same=SameSource(b);var empty=EmptyCmpd(b);var fills=new Dictionary<string,KeyValuePair<double,string>>(StringComparer.OrdinalIgnoreCase);
  foreach(var s in b.Sheets.Where(IsDupa))foreach(var row in Rows(s)){int r=row.Key;string name=Text(s,r,NameCol);var h=s.GetOrAdd(r,RateCol);
   if(!IsFormula(h)&&h.Cached!=null&&Convert.ToString(h.Cached).Trim()!=""){string n="C"+r;string f=null;string own;
    if(name!=""&&same.TryGetValue(((int)row.Value)+"|"+name,out own)){SetFormula(h,own);rep.Rates++;rep.Hauling++;goto amount;}
    if(row.Value==Part.Labor&&labor.Contains(name))f="INDEX(Table124[Hourly Rate],MATCH("+n+",Table124[Classification],0))";
    else if(row.Value==Part.Equipment&&equipment.Contains(name))f="INDEX(PERR!S:S,MATCH("+n+",PERR!F:F,0))";
    else if(row.Value==Part.Material&&materials.Contains(name)){f="INDEX(Table1237823[PRICE],MATCH("+n+",Table1237823[MATERIAL],0))";
     /* the CMPD lists the material without a price: the DUPA's typed price goes into that CMPD row (it would otherwise become 0) */
     if(empty.Contains(name)&&h.Cached is double&&(double)h.Cached!=0&&!fills.ContainsKey(name))fills[name]=new KeyValuePair<double,string>((double)h.Cached,s.Name);}
    if(f!=null){SetFormula(h,f);rep.Rates++;}else if(h.Cached is double)pending.Add(new Pending{Sheet=s,Row=r,Part=row.Value,Name=name,Price=(double)h.Cached});else rep.NotFound.Add(s.Name+"!H"+r+" "+name);}
   amount:;
   /* an amount typed with no unit cost (a lump sum such as 1202(1) labor): the amount goes to CMPD as the price of one lot */
   {var hh=s.Get(r,RateCol);var ii=s.Get(r,AmountCol);if(row.Value!=Part.None&&ii!=null&&!IsFormula(ii)&&ii.Cached is double&&(double)ii.Cached!=0&&(hh==null||(!IsFormula(hh)&&Convert.ToString(hh.Cached??"").Trim()==""))){
     double fv=Num(s,r,6),gv=Num(s,r,7);double amt=(double)ii.Cached;double price;string formula;
     if(fv>0&&gv>0&&row.Value!=Part.Material){price=amt/(fv*gv);formula="IF(H"+r+"=\"\",\"\",ROUND(F"+r+"*G"+r+"*H"+r+",2))";}
     else if(gv>0){price=amt/gv;formula="IF(H"+r+"=\"\",\"\",ROUND(G"+r+"*H"+r+",2))";}
     else{price=amt;formula="IF(H"+r+"=\"\",\"\",ROUND(H"+r+",2))";}
     pending.Add(new Pending{Sheet=s,Row=r,Part=row.Value,Name=name==""?"Lump sum":name,Price=Math.Round(price,6),Unit=gv>0||fv>0?null:"lot"});SetFormula(ii,formula);rep.LumpSums++;continue;}}
   var i=s.Get(r,AmountCol);if(i!=null&&!IsFormula(i)&&i.Cached!=null&&Convert.ToString(i.Cached).Trim()!=""){var fc=s.Get(r,6);bool perUnit=row.Value==Part.Material||!(fc!=null&&(fc.Cached is double||IsFormula(fc)));SetFormula(i,perUnit?"IF(H"+r+"=\"\",\"\",ROUND(G"+r+"*H"+r+",2))":"IF(H"+r+"=\"\",\"\",ROUND(F"+r+"*G"+r+"*H"+r+",2))");rep.Amounts++;}}
  Fill(b,fills,rep);Cmpd(b,pending,rep);return rep;}
 /* CMPD material names with a unit (group headings such as DOORS AND WINDOWS have none and are never a price) */
 static HashSet<string> CmpdItems(WbBook b){var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);WbTable t;if(!b.Tables.TryGetValue("Table1237823",out t))return set;var s=b.Sheet(t.Sheet);int mc=t.ColumnIndex("MATERIAL"),uc=t.ColumnIndex("UOM");if(s==null||mc<0||uc<0)return set;
  for(int r=t.R1+1;r<=t.R2;r++){string n=Text(s,r,mc);if(n!=""&&Text(s,r,uc)!="")set.Add(n);}return set;}
 static double Num(WbSheet s,int r,int c){var x=s.Get(r,c);return x!=null&&x.Cached is double?(double)x.Cached:0;}
 /* CMPD rows with a name and no price at all (VAT NEW and OLD PRICE empty) */
 static HashSet<string> EmptyCmpd(WbBook b){var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);WbTable t;if(!b.Tables.TryGetValue("Table1237823",out t))return set;var s=b.Sheet(t.Sheet);if(s==null)return set;
  int mc=t.ColumnIndex("MATERIAL"),oc=t.ColumnIndex("OLD PRICE"),vc=t.ColumnIndex("VAT NEW");if(mc<0||oc<0||vc<0)return set;var priced=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  int uc2=t.ColumnIndex("UOM");for(int r=t.R1+1;r<=t.R2;r++){string n=Text(s,r,mc);if(n==""||(uc2>0&&Text(s,r,uc2)==""))continue;if(Num(s,r,oc)!=0||Num(s,r,vc)!=0)priced.Add(n);else set.Add(n);}set.ExceptWith(priced);return set;}
 static void Fill(WbBook b,Dictionary<string,KeyValuePair<double,string>> fills,Report rep){if(fills.Count==0)return;WbTable t;if(!b.Tables.TryGetValue("Table1237823",out t))return;var s=b.Sheet(t.Sheet);int mc=t.ColumnIndex("MATERIAL"),vc=t.ColumnIndex("VAT NEW"),rc=t.ColumnIndex("REMARKS1");
  for(int r=t.R1+1;r<=t.R2;r++){KeyValuePair<double,string> f;string n=Text(s,r,mc);int uc3=t.ColumnIndex("UOM");if(n==""||(uc3>0&&Text(s,r,uc3)=="")||!fills.TryGetValue(n,out f))continue;s.GetOrAdd(r,vc).Cached=f.Key;s.GetOrAdd(r,VatCol).Cached=VatEx;if(rc>0&&Text(s,r,rc)=="")s.GetOrAdd(r,rc).Cached="Price from DUPA "+f.Value;fills.Remove(n);rep.Filled++;}}
 /* Every DUPA with equipment is linked to PERR (owner, 3 December 2026: "dapat lahat ng dupa na may equipment naka link sa perr kasi doon
    kinukuha yung minimum equipment"): see Perr below. */
 const int PerrName=6,PerrZ=26,PerrFirst=27,PerrLast=165,PerrRowLast=202;
 static readonly System.Text.RegularExpressions.Regex SumIf=new System.Text.RegularExpressions.Regex(@"SUMIF\('?(.+?)'?!\$C\$(\d+):\$C\$(\d+)");
 static string Quote(string n){return "'"+n.Replace("'","''")+"'";}
 static string CountFormula(string sheet,int a,int b,int r){string q=Quote(sheet);return "_xlfn.IFNA(SUMIF("+q+"!$C$"+a+":$C$"+b+",F"+r+","+q+"!$F$"+a+":$F$"+b+"),\"\")";}
 /* PERR (owner, 3 December 2026: "ayusin mo na lang internally yung pagkuha ng minimum equipment no. icheck mo na lang lahat ng dupa, para di
    na ako maglalagay ng column sa perr"): Z, the no. of units of each equipment, is DTCE.UNITS(name) - the largest no. of units that any DUPA
    of this POW uses (its equipment rows, C = name, sum of F), every DUPA checked, those marked X in DETAILED left out as the template did.
    The pay-item columns AA.. stay as printed but are no longer needed. Equipment that a DUPA prices but PERR does not list gets a PERR row. */
 static void Perr(WbBook b,Report rep){var p=b.Sheet("PERR");if(p==null)return;
  var rows=new List<int>();int lastRow=2;for(int r=3;r<=PerrRowLast;r++){var z=p.Get(r,PerrZ);if(z!=null&&z.Formula!=null&&z.Formula.StartsWith("MAX(",StringComparison.OrdinalIgnoreCase))rows.Add(r);if(Text(p,r,PerrName)!="")lastRow=r;}
  if(rows.Count==0)return;int model=rows[rows.Count-1];
  var names=new HashSet<string>(rows.Select(r=>Text(p,r,PerrName)).Where(x=>x!=""),StringComparer.OrdinalIgnoreCase);
  foreach(var s in b.Sheets.Where(IsDupa)){foreach(var x in Rows(s)){if(x.Value!=Part.Equipment)continue;int r=x.Key;string n=Text(s,r,NameCol);if(n==""||n.StartsWith("Minor Tools",StringComparison.OrdinalIgnoreCase))continue;
    var h=s.Get(r,RateCol);if(names.Contains(n)||h==null||IsFormula(h)||!(h.Cached is double))continue;if(lastRow>=PerrRowLast){rep.PerrNotes.Add("PERR is full; "+n+" not added");continue;}
    int nr=++lastRow;names.Add(n);rows.Add(nr);rep.PerrRows++;for(int c=1;c<=PerrLast;c++){var src=p.Get(model,c);if(src!=null&&src.Style!=0)p.GetOrAdd(nr,c).Style=src.Style;}
    p.GetOrAdd(nr,PerrName).Cached=n;p.GetOrAdd(nr,7).Cached=(double)h.Cached;SetFormula(p.GetOrAdd(nr,3),"IF(Z"+nr+">0,\"x\",\"\")");
    SetFormula(p.GetOrAdd(nr,19),"IF($B$5=\"YES\",IF(OR(H"+nr+"=0,I"+nr+"=0,J"+nr+"=0,K"+nr+"=0),G"+nr+",R"+nr+"),G"+nr+")");SetFormula(p.GetOrAdd(nr,18),"ROUND(H"+nr+"+M"+nr+"+P"+nr+"+Q"+nr+",2)");
    SetFormula(p.GetOrAdd(nr,22),"Z"+nr);SetFormula(p.GetOrAdd(nr,23),"'Hauling - Equipment'!$AG$35");SetFormula(p.GetOrAdd(nr,25),"ROUND(Z"+nr+"*S"+nr+"*W"+nr+",2)");
    rep.PerrNotes.Add(n+" ("+s.Name+") added to PERR at "+((double)h.Cached).ToString("#,##0.00",System.Globalization.CultureInfo.InvariantCulture)+" per hour");}}
  foreach(int r in rows){var z=p.GetOrAdd(r,PerrZ);SetFormula(z,"DTCE.UNITS(F"+r+")");z.IsArrayMaster=false;z.ArrayRows=0;z.ArrayCols=0;z.ArrayResult=null;rep.PerrColumns++;}}
 /* the DUPA equipment rows of a workbook, for DTCE.UNITS */
 internal sealed class UnitsIndex{public List<KeyValuePair<WbSheet,List<int>>> Dupas=new List<KeyValuePair<WbSheet,List<int>>>();public Dictionary<string,KeyValuePair<WbSheet,WbCell>> Excluded=new Dictionary<string,KeyValuePair<WbSheet,WbCell>>(StringComparer.OrdinalIgnoreCase);}
 internal static UnitsIndex Index(WbBook b){var ix=new UnitsIndex();foreach(var s in b.Sheets.Where(IsDupa)){var eq=Rows(s).Where(x=>x.Value==Part.Equipment).Select(x=>x.Key).ToList();if(eq.Count>0)ix.Dupas.Add(new KeyValuePair<WbSheet,List<int>>(s,eq));}
  /* a DUPA is in this POW through its DETAILED row: B = '<sheet>'!E15 (variants such as "900(1)d - 1" carry the item no. of their pay item,
     so the row is found by the sheet the formula reads); A of that row is "X" when the item has no quantity. DUPAs without a DETAILED row
     (variants and back-ups not used) are not counted, as in the template. */
  var det=b.Sheet("DETAILED");if(det!=null)for(int r=1;r<=det.MaxRow;r++){var bc=det.Get(r,2);var a=det.Get(r,1);if(bc==null||bc.Formula==null||a==null)continue;var m=DetailedRef.Match(bc.Formula);if(!m.Success)continue;string n=(m.Groups[1].Success?m.Groups[1].Value:m.Groups[2].Value).Replace("''","'");if(!ix.Excluded.ContainsKey(n))ix.Excluded[n]=new KeyValuePair<WbSheet,WbCell>(det,a);}
  return ix;}
 /* one reference to another sheet (not a DUPA, not the rate tables), e.g. ='Hauling - RSB'!AI40 */
 static readonly System.Text.RegularExpressions.Regex OneRef=new System.Text.RegularExpressions.Regex(@"^\s*(?:'((?:[^']|'')+)'|([A-Za-z_][^!'\s(),]*))!\$?[A-Z]{1,3}\$?\d+\s*$");
 static Dictionary<string,string> SameSource(WbBook b){var count=new Dictionary<string,Dictionary<string,int>>(StringComparer.OrdinalIgnoreCase);
  foreach(var s in b.Sheets.Where(IsDupa))foreach(var row in Rows(s)){if(row.Value==Part.None)continue;var h=s.Get(row.Key,RateCol);if(h==null||h.Formula==null)continue;var m=OneRef.Match(h.Formula);if(!m.Success)continue;
   string sheet=(m.Groups[1].Success?m.Groups[1].Value.Replace("''","'"):m.Groups[2].Value);var t=b.Sheet(sheet);if(t==null||IsDupa(t))continue;string name=Text(s,row.Key,NameCol);if(name=="")continue;
   string key=((int)row.Value)+"|"+name;Dictionary<string,int> d;if(!count.TryGetValue(key,out d))count[key]=d=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);string f=h.Formula.Trim();int c;d.TryGetValue(f,out c);d[f]=c+1;}
  var res=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var kv in count)res[kv.Key]=kv.Value.OrderByDescending(x=>x.Value).First().Key;return res;}
 /* DUPA print area (owner, 3 December 2026: "kapag lumagpas ng A4 yung sheet nakita mo naman sa existing na dupa if anong nangyayari"):
    as in the long DUPAs of the template (A.1.1(1), 1208(1) ...), the print area runs to the last row of the form (K.2 Total Unit Cost -
    As Evaluated) and the pages after the first repeat rows 1-20; a DUPA whose print area stops above that row (1049(1)b-d, 903(2) ...,
    or a new DUPA sheet with more rows) is extended. */
 internal static int FitDupaPrint(WbBook b){int n=0;if(b==null||(b.SourceBytes==null&&(b.SourcePath==null||!System.IO.File.Exists(b.SourcePath))))return 0;
  foreach(var s in b.Sheets.Where(IsDupa)){int last=0;for(int r=s.MaxRow;r>=20&&last==0;r--)if(Text(s,r,2).StartsWith("Total Unit Cost",StringComparison.OrdinalIgnoreCase))last=r;if(last<=89)continue;
   var l=b.Layout(s);if(l.PrintR2>=last)continue;l.PrintR2=last;if(l.MaxRow<last)l.MaxRow=last;if(l.TitleR2==0&&last>100){l.TitleR1=1;l.TitleR2=20;}n++;}
  return n;}
 static readonly System.Text.RegularExpressions.Regex DetailedRef=new System.Text.RegularExpressions.Regex(@"^\s*(?:'(.+)'|([^!'\s]+))!\$?E\$?15\s*$");
 internal static string Name(WbSheet s,int r){return Text(s,r,NameCol);}
 static void Copy(WbSheet s,int from,int to,int c1,int c2,int toCol){var a=s.Get(from,c1);if(a!=null&&a.Style!=0)s.GetOrAdd(to,toCol).Style=a.Style;}
 sealed class Pending{public WbSheet Sheet;public int Row;public Part Part;public string Name,Unit;public double Price;}
 /* CMPD (owner, 3 December 2026: "yung sa cmpd meron kasing rows doon na input price is vat incl tapos ang kailangan e vat excl" - chose a
    choice per row; "i group mo yung CMPD"):
    - column O "PRICE TYPED": "VAT inclusive" (template default: VAT NEW / 1.12) or "VAT exclusive" (VAT NEW taken as it is) for every row;
    - DUPA prices with no CMPD row are added at the end of CMPD under one heading per DUPA (typed price, VAT exclusive as the DUPA had it),
      and the DUPA takes them from there; the group list of the window shows the CMPD by its headings. */
 internal const int VatCol=15;internal const string VatIn="VAT inclusive",VatEx="VAT exclusive";
 static void Cmpd(WbBook b,List<Pending> pending,Report rep){WbTable t;if(!b.Tables.TryGetValue("Table1237823",out t))return;var s=b.Sheet(t.Sheet);if(s==null)return;
  int mc=t.ColumnIndex("MATERIAL"),uc=t.ColumnIndex("UOM"),oc=t.ColumnIndex("OLD PRICE"),vc=t.ColumnIndex("VAT NEW"),nc=t.ColumnIndex("NEW PRICE"),pc=t.ColumnIndex("PRICE"),rc=t.ColumnIndex("REMARKS1");if(mc<0||vc<0||nc<0||pc<0||oc<0)return;
  int hr=t.R1;if(t.C2<VatCol){var hd=s.GetOrAdd(hr,VatCol);hd.Cached="PRICE TYPED";var src=s.Get(hr,t.C2);if(src!=null)hd.Style=src.Style;t.C2=VatCol;t.Columns.Add("PRICE TYPED");}
  string O=WbBook.ColumnName(VatCol),F=WbBook.ColumnName(vc),G=WbBook.ColumnName(nc),E=WbBook.ColumnName(oc);
  Action<int> vatRow=r=>{var o=s.GetOrAdd(r,VatCol);if(o.Cached==null||Convert.ToString(o.Cached).Trim()=="")o.Cached=VatIn;var st=s.Get(r,VatCol-1);if(st!=null&&o.Style==0)o.Style=st.Style;SetFormula(s.GetOrAdd(r,nc),"IF($"+O+r+"=\""+VatEx+"\",ROUND($"+F+r+",2),ROUND($"+F+r+"/1.12,2))");};
  for(int r=t.R1+1;r<=t.R2;r++){var g=s.Get(r,nc);if(g!=null&&g.Formula!=null)vatRow(r);}
  /* DUPA prices not in CMPD: one heading per DUPA, one row per name / unit / price */
  int last=t.R2,oldR2=t.R2;int styleRow=Enumerable.Range(t.R1+1,t.R2-t.R1).LastOrDefault(r=>Text(s,r,mc)!=""&&Text(s,r,uc)!="");int headRow=Enumerable.Range(t.R1+1,t.R2-t.R1).FirstOrDefault(r=>IsHeading(s,r,mc,uc,oc,vc));
  var made=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);WbSheet cur=null;
  foreach(var p in pending){if(p.Sheet!=cur){cur=p.Sheet;last++;Copy(s,headRow,last,t.C1,VatCol);s.GetOrAdd(last,mc).Cached=p.Sheet.Name+" - "+Text(p.Sheet,16,5);rep.Groups++;}
   var fcell=p.Sheet.Get(p.Row,6);string unit=p.Unit!=null?p.Unit:p.Part==Part.Material?Text(p.Sheet,p.Row,6):fcell!=null&&!(fcell.Cached is double)&&Text(p.Sheet,p.Row,6)!=""?Text(p.Sheet,p.Row,6):"hr";
   string key=p.Name+"\u0001"+unit+"\u0001"+p.Price.ToString("R",System.Globalization.CultureInfo.InvariantCulture);int at;
   if(!made.TryGetValue(key,out at)){at=++last;made[key]=at;Copy(s,styleRow,at,t.C1,VatCol);s.GetOrAdd(at,mc).Cached=p.Name;if(uc>0)s.GetOrAdd(at,uc).Cached=unit;s.GetOrAdd(at,vc).Cached=p.Price;s.GetOrAdd(at,VatCol).Cached=VatEx;
    if(rc>0)s.GetOrAdd(at,rc).Cached="From DUPA "+p.Sheet.Name+" ("+(p.Part==Part.Labor?"labor":p.Part==Part.Equipment?"equipment":"material")+")";
    vatRow(at);SetFormula(s.GetOrAdd(at,pc),"IF(OR($"+G+at+"=\"\",$"+G+at+"=0),$"+E+at+",$"+G+at+")");rep.Added++;}
   SetFormula(p.Sheet.GetOrAdd(p.Row,RateCol),"CMPD!$"+WbBook.ColumnName(pc)+"$"+at);}
  t.R2=last;
  if(b.SourceBytes!=null||(b.SourcePath!=null&&System.IO.File.Exists(b.SourcePath))){var l=b.Layout(s);if(l.Width(VatCol)<13)l.ColWidth[VatCol]=13;l.PrintC2=Math.Max(l.PrintC2,VatCol);l.PrintR2=Math.Max(l.PrintR2,last);l.MaxRow=Math.Max(l.MaxRow,last);l.MaxCol=Math.Max(l.MaxCol,VatCol);double h;if(l.RowHeight.TryGetValue(styleRow,out h))for(int r=oldR2+1;r<=last;r++)if(!l.RowHeight.ContainsKey(r))l.RowHeight[r]=h;}}
 static void Copy(WbSheet s,int from,int to,int c1,int c2){if(from<=0)return;for(int c=c1;c<=c2;c++){var a=s.Get(from,c);if(a!=null&&a.Style!=0)s.GetOrAdd(to,c).Style=a.Style;}}
 static bool IsHeading(WbSheet s,int r,int mc,int uc,int oc,int vc){return Text(s,r,mc)!=""&&Text(s,r,uc)==""&&Text(s,r,oc)==""&&Text(s,r,vc)==""&&(s.Get(r,vc)==null||!IsFormula(s.Get(r,vc)));}
 /* the CMPD headings: name and first / last row; rows before the first heading are their own group */
 internal sealed class Group{public string Name;public int R1,R2;public override string ToString(){return Name;}}
 internal static List<Group> CmpdGroups(WbBook b){var list=new List<Group>();WbTable t;if(b==null||!b.Tables.TryGetValue("Table1237823",out t))return list;var s=b.Sheet(t.Sheet);if(s==null)return list;
  int mc=t.ColumnIndex("MATERIAL"),uc=t.ColumnIndex("UOM"),oc=t.ColumnIndex("OLD PRICE"),vc=t.ColumnIndex("VAT NEW");Group cur=new Group{Name="Earthwork, aggregates, steel and concrete",R1=t.R1+1};
  for(int r=t.R1+1;r<=t.R2;r++)if(IsHeading(s,r,mc,uc,oc,vc)){cur.R2=r-1;if(cur.R2>=cur.R1)list.Add(cur);cur=new Group{Name=Text(s,r,mc),R1=r};}
  cur.R2=t.R2;list.Add(cur);return list;}
 internal static bool IsVatCell(WbBook b,WbSheet s,int c){WbTable t;return c==VatCol&&b!=null&&b.Tables.TryGetValue("Table1237823",out t)&&string.Equals(t.Sheet,s.Name,StringComparison.OrdinalIgnoreCase);}
 /* a DUPA rate / unit cost / amount cell: changed only through CMPD, PERR or Labor */
 internal static bool Locked(WbSheet s,int r,int c){if(s==null||(c!=RateCol&&c!=AmountCol)||!IsDupa(s))return false;foreach(var row in Rows(s))if(row.Key==r)return true;return false;}
 internal const string LockedMessage="DUPA prices are not typed here: change material prices in CMPD, equipment rates in PERR and labor rates in Labor.";
}
}

namespace BeamScheduleFormatter {
sealed partial class WbCalc {
 PowRateLinks.UnitsIndex unitsIndex;
 /* DTCE.UNITS(name): no. of units of an equipment for the POW = the largest that a DUPA uses (PERR Z) */
 object EquipmentUnits(object name){string n=Convert.ToString(name??"").Trim();if(n=="")return 0.0;if(unitsIndex==null)unitsIndex=PowRateLinks.Index(Book);double best=0;
  foreach(var d in unitsIndex.Dupas){KeyValuePair<WbSheet,WbCell> ex;if(!unitsIndex.Excluded.TryGetValue(d.Key.Name,out ex))continue;var xv=CellValue(ex.Key,ex.Value);if(xv is string&&((string)xv).Trim()!="")continue;
   double sum=0;foreach(int r in d.Value){if(!string.Equals(PowRateLinks.Name(d.Key,r),n,StringComparison.OrdinalIgnoreCase))continue;var f=d.Key.Get(r,6);if(f==null)continue;var v=CellValue(d.Key,f);if(v is double)sum+=(double)v;}
   if(sum>best)best=sum;}
  return best;}
}
}
