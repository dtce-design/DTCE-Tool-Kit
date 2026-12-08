using System;using System.Collections.Generic;using BeamScheduleFormatter;
/* deflection without the .ANL (owner, 3 December 2026): NSCP 2015 Table 409.3.1.1 minimum depth from the report data; made-up beams */
static class BeamMinDepthTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok)throw new Exception("FAILED: "+what);}
 [STAThread]static void Main(){
  var a=new RcdcBeam{B=300,D=500,Length=6000,Fy=420};double h;string dv;double f;
  Check(BeamDeflectionRc.MinDepth(a,out h,out dv,out f)&&dv=="18.5"&&Math.Abs(h-6000/18.5)<1e-6&&f==1,"span: L / 18.5 = 324 mm");
  var b=new RcdcBeam{B=300,D=400,Length=6000,Fy=275};BeamDeflectionRc.MinDepth(b,out h,out dv,out f);Check(Math.Abs(f-(0.4+275/700.0))<1e-9&&Math.Abs(h-6000/18.5*f)<1e-6,"fy 275: × (0.4 + fy / 700)");
  var c=new RcdcBeam{B=300,D=400,Length=2000,Fy=420,Type="Cantilever"};BeamDeflectionRc.MinDepth(c,out h,out dv,out f);Check(dv=="8"&&Math.Abs(h-250)<1e-6,"cantilever: L / 8");
  /* the report without the .ANL builds with the minimum-depth table */
  var p=new BeamProject();a.Group="B1";a.Beams="B1";a.Flexure.Add(new KeyValuePair<string,string[]>("Reinforcement",new[]{"3-#20","3-#20","3-#20","3-#20","3-#20","3-#20"}));p.Beams.Add(a);
  var doc=BeamReport.Build(p,false).Build();Check(doc.Sheets.Count>=2,"report without the .ANL");
  /* 409.3.1.1 (owner, 8 December 2026): h >= hmin needs no computed deflection; h < hmin does */
  Check(BeamDeflectionRc.Exempt(a),"h 500 >= hmin 324: deflection not computed");
  var thin=new RcdcBeam{B=300,D=300,Length=6000,Fy=420};Check(!BeamDeflectionRc.Exempt(thin),"h 300 < hmin 324: computed check needed");
  var ex=BeamReport.Build(p,true).Build();Check(ex.Sheets.Count>=2,"report with an exempt beam");
  Console.WriteLine("BeamMinDepthTests passed: "+checks+" checks");}
}
