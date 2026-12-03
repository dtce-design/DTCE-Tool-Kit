using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Linq;using System.Windows.Forms;using BeamScheduleFormatter;
/* v16.1.15: the POW prints as Excel does - each sheet's page setup from the built-in DPWH POW V6.02 template (owner, 3 December 2026:
   "nasusunod yung printed file ng excel ganon mismong ang itsura kapag nagpriprint"). */
static class PowPrintSetupTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static int Main(string[] args){
  var bytes=PowWorkbookForm.BuiltInTemplate();Check(bytes!=null,"built-in template");var pow=WbBook.Load(new MemoryStream(bytes));pow.SourceBytes=bytes;var pc=new WbCalc(pow);WbCalc.RunWithLargeStack(()=>pc.CalculateAll());
  var render=new WbRender(pow,pc);string outDir=args.Length>0?args[0]:null;
  Func<string,WbPrintJob> job=n=>new WbPrintJob(render,new List<WbSheet>{pow.Sheet(n)});
  /* page setup read from the workbook */
  var sum=pow.Layout(pow.Sheet("SUM"));Check(sum.Landscape&&sum.Paper==9&&sum.CenterH&&!sum.FitToPage,"SUM: A4 landscape, centred, Adjust to");
  Check(sum.TitleR1==1&&sum.TitleR2==15,"SUM print titles rows 1-15 (got "+sum.TitleR1+"-"+sum.TitleR2+")");
  WbHfPicture lf;Check(sum.HfPictures.TryGetValue("LF",out lf)&&Math.Abs(lf.WidthPt-764.25)<0.01&&Math.Abs(lf.HeightPt-71.25)<0.01,"SUM left footer picture at its own size 764.25 x 71.25 pt");
  Check(!sum.HfScale,"SUM header / footer not scaled with the sheet (scaleWithDoc 0)");
  var det=pow.Layout(pow.Sheet("DETAILED"));Check(det.FitToPage&&det.FitWidth==1&&det.FitHeight==0&&det.TitleR2==16&&det.RowBreaks.Count==2,"DETAILED: fit 1 page wide, titles 1-16, two manual breaks");
  var boq=pow.Layout(pow.Sheet("BOQ"));Check(!boq.Landscape&&boq.MarginL==1&&boq.MarginB==2&&boq.TitleR2==15,"BOQ: portrait, left 1 in, bottom 2 in, titles 1-15");
  /* scale: a whole percent that fits the width */
  var dj=job("DETAILED");float ds=dj.ScaleOf(pow.Sheet("DETAILED"),det);double w=0;for(int c=det.PrintC1;c<=det.PrintC2;c++)w+=render.ColWidthPt(det,c);
  Check(Math.Abs(ds*100-Math.Round(ds*100))<1e-4&&w*ds<=842-72+0.01&&(ds>=1||w*(ds+0.01)>842-72),"DETAILED scale "+(ds*100)+" % (width "+w.ToString("0")+" pt) is the largest whole percent fitting A4 landscape");
  /* every page after the first repeats the title rows and keeps within the printable height */
  foreach(var name in new[]{"DETAILED","BOQ","BACKUP","ABC","SUM","ITEMIZED","OSH","SOQ","FRONT PAGE","EQUIPMENT"}){var s=pow.Sheet(name);if(s==null)continue;var l=pow.Layout(s);var j=job(name);var pages=j.Pages;Check(pages.Count>=1,name+" paginates");
   var paper=WbPrintJob.Paper(l);double ah=paper.Height-(l.MarginT+l.MarginB)*72,aw=paper.Width-(l.MarginL+l.MarginR)*72;
   foreach(var p in pages){double h=0;for(int r=p.R1;r<=p.R2;r++)h+=render.RowHeightPt(s,l,r);if(p.RowTitles)for(int r=l.TitleR1;r<=l.TitleR2;r++)h+=render.RowHeightPt(s,l,r);
    double pw=0;for(int c=p.C1;c<=p.C2;c++)pw+=render.ColWidthPt(l,c);
    Check(h*p.Scale<=ah+0.5||p.R1==p.R2,name+" page "+p.Number+" fits the printable height ("+(h*p.Scale).ToString("0.0")+" of "+ah.ToString("0.0")+")");
    Check(pw*p.Scale<=aw+0.5||p.C1==p.C2,name+" page "+p.Number+" fits the printable width ("+(pw*p.Scale).ToString("0.0")+" of "+aw.ToString("0.0")+")");
    Check(p.RowTitles==(l.TitleR2>0&&p.R1>l.TitleR2),name+" page "+p.Number+" repeats the print titles when it does not hold them");}
   foreach(int b in l.RowBreaks)if(b>=l.PrintR1&&b<l.PrintR2&&Enumerable.Range(b+1,l.PrintR2-b).Any(r=>render.RowHeightPt(s,l,r)>0))Check(pages.Any(p=>p.R2==b)||pages.Any(p=>p.R2>=b&&p.R1<=b&&Enumerable.Range(b+1,Math.Max(0,p.R2-b)).All(r=>render.RowHeightPt(s,l,r)==0)),name+" manual break after row "+b);
   Console.WriteLine(name+": "+pages.Count+" page(s) at "+(pages[0].Scale*100).ToString("0")+" %"+(pages.Any(p=>p.C1!=l.PrintC1)?", across":""));
   if(outDir!=null&&(args.Length<2||args[1].Split(',').Contains(name))){Directory.CreateDirectory(outDir);var imgs=j.Images(110,2);for(int i=0;i<imgs.Count;i++){imgs[i].Save(Path.Combine(outDir,name.Replace(" ","_")+"-"+(i+1)+".png"),ImageFormat.Png);imgs[i].Dispose();}}}
  /* signatories written from FRONT PAGE in the footer picture's place */
  {var sj=job("SUM");var sig=sj.SignatoryData();Check(sig.Count==4&&sig[0][0]=="Prepared by:"&&sig[0][1]!=""&&sig[3][0]=="Approval :"&&sig[3][2]=="District Engineer","FRONT PAGE signatories read ("+string.Join(" | ",sig.Select(x=>string.Join("/",x)))+")");
   var fr=pow.Sheet("FRONT PAGE");fr.GetOrAdd(63,4).Cached="JUAN DELA CRUZ";Check(sj.SignatoryData()[0][1]=="JUAN DELA CRUZ","a name typed on FRONT PAGE is printed");
   Check(pow.Layout(pow.Sheet("SUM")).Footer.Contains("&G")&&pow.Layout(pow.Sheet("OSH")).Footer.Contains("&G"),"SUM / OSH footers (after a header) are read");}
  /* header / footer codes */
  var page=new WbPrintJob.Page{Number=3,Of=7};var sec=WbPrintJob.Sections("&L&G&R&\"Arial,Bold\"&5Page &P of &N&10\nDPWH-INFR-17-2016",page,"BOQ");
  Check(sec['L'].Count==1&&sec['L'][0].Text=="\u0001","&G picture in the left section");
  Check(sec['R'].Count==2&&sec['R'][0].Font=="Arial"&&sec['R'][0].Size==5&&sec['R'][0].Style==FontStyle.Bold&&sec['R'][0].Text=="Page 3 of 7"&&sec['R'][1].Size==10&&sec['R'][1].Text=="\nDPWH-INFR-17-2016","right section runs: Arial Bold 5 pt page numbers, then 10 pt");
  Check(WbPrintJob.Sections("&P+1",page,"X")['C'][0].Text=="4","&P+1");
  /* the window: sheets with their tabs, the header buttons kept */
  using(var f=new PowWorkbookForm()){Func<Control,IEnumerable<Control>> all=null;all=c=>c.Controls.Cast<Control>().SelectMany(k=>new[]{k}.Concat(all(k)));var ctl=all(f).ToList();
   var texts=ctl.OfType<Button>().Select(x=>x.Text).ToList();foreach(var t in new[]{"New project","File  ▾","Print  ▾","More  ▾","Save project"})Check(texts.Contains(t),"header button "+t);
   Check(ctl.OfType<NavigationTabs>().Any(),"the sheets are shown in tabs");Check(ctl.OfType<Label>().Any(x=>x.Text=="YOUR WORKFLOW"),"POW Studio workflow sidebar (owner, 4 December 2026: layout of before)");
   Check(ctl.OfType<StudioStep>().Count()==4,"four workflow steps");Check(ctl.OfType<DataGridView>().Any(),"pay items table step");Check(texts.Contains("Update from Bill of Quantities"),"quantities from the Bill of Quantities button");Check(texts.Contains("Goal Seek…"),"Goal Seek button");}
  Console.WriteLine("PowPrintSetupTests: "+checks+" checks passed");return 0;}
}
