using System;using System.IO;using System.Linq;using System.Text;using System.Globalization;using System.Collections.Generic;using BeamScheduleFormatter;
/* v16.10.0: several floors in the Slab / Beam Schedule Formatters (each its own prefix, layouts paired by level or name) and the slab
   layout marks (S1, S2 ... -> 3S-001). Made-up samples only. */
class FloorBatchTests {
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static string F(double v){return v.ToString("R",CultureInfo.InvariantCulture);}
 static string Schedule(string level,int count,int spacing){var b=new StringBuilder("0\nSECTION\n2\nENTITIES\n");Action<double,double,string> t=(x,y,text)=>b.Append("0\nTEXT\n8\nText\n10\n"+F(x)+"\n20\n"+F(y)+"\n40\n225\n1\n"+text+"\n");
  t(0,15000,"%%USLAB SCHEDULE (C35 : FY420) (LEVEL : "+level+" M)");t(5000,9700,"FULL LENGTH");t(11000,9700,"FULL LENGTH");
  for(int r=0;r<count;r++){double y=8000-r*700;t(200,y+250,"S"+(r+1));t(3000,y,"125");for(int c=0;c<9;c++)t(5000+c*3000,y,c==1||c==3?"---":"#10@"+spacing+" C/C");}
  return b.Append("0\nENDSEC\n0\nEOF\n").ToString();}
 static string Layout(string level,params string[] marks){var b=new StringBuilder("0\nSECTION\n2\nENTITIES\n");
  b.Append("0\nLINE\n8\nBeam\n10\n0\n20\n0\n11\n20000\n21\n0\n0\nLINE\n8\nBeam\n10\n0\n20\n-8000\n11\n20000\n21\n-8000\n");
  for(int i=0;i<marks.Length;i++)b.Append("0\nTEXT\n8\nSlab Nos\n10\n"+F(2000+i*6000)+"\n20\n-4000\n40\n200\n1\n"+marks[i]+"\n");
  b.Append("0\nTEXT\n8\nBeam Nos\n10\n100\n20\n200\n40\n200\n1\nB1\n");
  b.Append("0\nTEXT\n8\nLabel\n10\n9000\n20\n-9000\n40\n325\n1\n%%uPLAN AT "+level+" M\n");return b.Append("0\nENDSEC\n0\nEOF\n").ToString();}
 static void Main(){string dir=Path.Combine(Path.GetTempPath(),"FloorBatchTests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{Func<string,string,string> put=(name,text)=>{string p=Path.Combine(dir,name);File.WriteAllText(p,text);return p;};
   /* files named without the floor: paired by level; the second / third floor numbered by level */
   var s1=put("A.dxf",Schedule("3.2",3,150));var s2=put("B.dxf",Schedule("6.4",2,175));var l1=put("C.dxf",Layout("3.2","S1","S2","S3"));var l2=put("D.dxf",Layout("6.4","S1","S2","S7"));
   var notes=new List<string>();var jobs=FloorBatch.Classify(FloorKind.Slab,new[]{l2,s1,l1,s2},null,notes);
   Check(jobs.Count==2&&notes.Count==0,"two floors, no notes: "+jobs.Count+" "+string.Join(" | ",notes));
   Check(jobs[0].Schedule==s1&&jobs[0].Layout==l1&&jobs[1].Schedule==s2&&jobs[1].Layout==l2,"layouts paired by level");
   Check(jobs[0].Prefix=="2S"&&jobs[1].Prefix=="3S"&&jobs[1].Floor=="THIRD FLOOR","each floor its own prefix: "+string.Join(",",jobs.Select(j=>j.Prefix)));
   /* names: UPPER_ROOF_SCHEDULE / UPPER_ROOF_LAYOUT pair by name and give URFS */
   Check(FloorBatch.Stem("UPPER_ROOF_SCHEDULE.dxf")==FloorBatch.Stem("x/UPPER_ROOF_LAYOUT.dxf")&&FloorBatch.Code("UPPER ROOF")=="UR","stem and code");
   Check(FloorBatch.PrefixFor(FloorKind.Slab,"UR")=="URFS"&&FloorBatch.PrefixFor(FloorKind.Beam,"3")=="3B"&&FloorBatch.Code("2ND FLOOR")=="2"&&FloorBatch.Code("THIRD FLOOR")=="3"&&FloorBatch.Code("GROUND")=="G","floor codes");
   var u1=put("UPPER_ROOF_SCHEDULE.dxf",Schedule("12.6",1,175));var u2=put("UPPER_ROOF_LAYOUT.dxf",Layout("9.9","S1"));
   var named=FloorBatch.Classify(FloorKind.Slab,new[]{u2,u1},null,new List<string>());Check(named.Count==1&&named[0].Layout==u2&&named[0].Prefix=="URFS"&&named[0].Floor=="UPPER ROOF FLOOR","paired by name when the levels differ");
   /* v16.10.8: one floor at a time - schedule and layout in one pick, the schedule found whatever the order */
   var per=new List<FloorJob>();var f1=FloorBatch.AddFloor(FloorKind.Slab,new[]{l1,s1},per);Check(f1.Schedule==s1&&f1.Layout==l1&&f1.Prefix=="2S","floor added with its layout: "+f1.Prefix);
   var f2=FloorBatch.AddFloor(FloorKind.Slab,new[]{s2},per);Check(per.Count==2&&f2.Layout==null&&f2.Prefix!=f1.Prefix,"schedule only, own prefix: "+f2.Prefix);
   bool twiceRefused=false;try{FloorBatch.AddFloor(FloorKind.Slab,new[]{s1},per);}catch(Exception){twiceRefused=true;}Check(twiceRefused,"same schedule twice refused");
   bool noSchedule=false;try{string sa,sb;FloorBatch.Split(FloorKind.Slab,new[]{l1,l2},out sa,out sb);}catch(Exception){noSchedule=true;}Check(noSchedule,"two layouts without a schedule refused");
   bool three=false;try{string ta,tb;FloorBatch.Split(FloorKind.Slab,new[]{s1,l1,l2},out ta,out tb);}catch(Exception){three=true;}Check(three,"files of one floor only");
   /* the same prefix twice is refused */
   /* v16.10.9: the files of several floors chosen at once become floors with their layouts; two schedules in the one-floor pick are not a layout */
   var many=new List<FloorJob>();var nn=new List<string>();var addedMany=FloorBatch.AddFiles(FloorKind.Slab,new[]{l2,s1,l1,s2},many,nn);
   Check(addedMany.Count==2&&many.Count==2&&many[0].Layout==l1&&many[1].Layout==l2&&many[0].Prefix!=many[1].Prefix,"several floors at once: "+addedMany.Count+" "+string.Join(" | ",nn));
   var single=new List<FloorJob>();var one=FloorBatch.AddFiles(FloorKind.Slab,new[]{l1,s1},single,new List<string>());Check(one.Count==1&&one[0].Layout==l1,"one floor through AddFiles");
   string sumPrev;var prev=FloorBatch.PreviewOne(FloorKind.Slab,many[0],true,false,out sumPrev);Check(prev!=null&&sumPrev.Contains("3 layout labels"),"preview of a floor: "+sumPrev);
   bool noPrefix=false;try{string q;FloorBatch.PreviewOne(FloorKind.Slab,new FloorJob{Schedule=s1,Prefix="",Floor="X"},true,false,out q);}catch(Exception){noPrefix=true;}Check(noPrefix,"preview asks for the prefix");
   bool twoSchedules=false;try{string xa,xb;FloorBatch.Split(FloorKind.Slab,new[]{s1,s2},out xa,out xb);}catch(ManyFloorsException){twoSchedules=true;}Check(twoSchedules,"two schedules are two floors, not a layout");
   bool refused=false;try{FloorBatch.Check(FloorKind.Slab,new List<FloorJob>{new FloorJob{Schedule=s1,Prefix="2S",Floor="A"},new FloorJob{Schedule=s2,Prefix="2S",Floor="B"}});}catch(Exception){refused=true;}Check(refused,"duplicate prefix refused");
   /* export: one DXF per floor with the new slab marks in the layout */
   string outDir=Path.Combine(dir,"out");Directory.CreateDirectory(outDir);
   foreach(var j in jobs)FloorBatch.ExportOne(FloorKind.Slab,j,outDir,true,false);
   var a=Dxf.Read(Path.Combine(outDir,"2S Slab Layout and Schedule - Revised.dxf"));var la=a.Records.Where(e=>e.Get(8)=="Slab Nos").Select(e=>e.Get(1)).ToList();
   Check(la.Count==3&&la.All(t=>t=="2S-001"),"second floor slab marks: "+string.Join(",",la));
   Check(a.Records.Any(e=>e.Get(8)=="Beam Nos"&&e.Get(1)=="B1"),"beam numbers left in a slab layout");
   Check(a.ModelEntities().Any(e=>(e.Type=="MTEXT"||e.Type=="TEXT")&&SlabFormatter.Plain(e)=="SCHEDULE OF SLAB"),"the slab schedule is in the same file");
   var b=Dxf.Read(Path.Combine(outDir,"3S Slab Layout and Schedule - Revised.dxf"));var lb=b.Records.Where(e=>e.Get(8)=="Slab Nos").Select(e=>e.Get(1)).ToList();
   Check(lb.Count(t=>t=="3S-001")==2&&lb.Contains("S7"),"third floor marks, S7 not in its schedule left: "+string.Join(",",lb));
   /* a floor without a layout: the schedule alone */
   FloorBatch.ExportOne(FloorKind.Slab,new FloorJob{Schedule=s2,Prefix="4S",Floor="FOURTH FLOOR"},outDir,true,false);Check(File.Exists(Path.Combine(outDir,"4S Slab Schedule - Revised.dxf")),"schedule only");
   /* single-floor slab layout (Slab Schedule Formatter "Load layout DXF") */
   var built=FloorBatch.BuildSlab(File.ReadAllText(s1),"5S","FIFTH FLOOR",true,false);var map=FloorBatch.SlabMap(built);Check(map["S1"]=="5S-001"&&map["S3"]=="5S-001","slab map");
   var c=FloorBatch.CombineSlab(built,l1);Check(c.Replaced==3&&c.Unmatched.Count==0,"single floor combine: "+c.Replaced);
   /* v16.10.15: RCDC mark lists on several MTEXT lines ("S1, S2\\PS3") are one schedule row; every mark goes to the layout */
   var multi=Schedule("3.2",1,150).Replace("0\nENDSEC","0\nMTEXT\n8\nText\n10\n200\n20\n7550\n40\n225\n71\n1\n1\nS2, S3\\PS4\n0\nTEXT\n8\nText\n10\n3000\n20\n7300\n40\n225\n1\n125\n"+string.Concat(Enumerable.Range(0,9).Select(k=>"0\nTEXT\n8\nText\n10\n"+F(5000+k*3000)+"\n20\n7300\n40\n225\n1\n"+(k==1||k==3?"---":"#10@175 C/C")+"\n"))+"0\nENDSEC");
   var mrows=SlabScheduleReader.Read(multi);Check(mrows.Count==4&&mrows.Any(r=>r.Mark=="S4")&&mrows.Any(r=>r.Mark=="S2"),"marks on several lines read: "+string.Join(",",mrows.Select(r=>r.Mark)));
   var mb=FloorBatch.BuildSlab(multi,"7S","SEVENTH FLOOR",true,false);var ml=put("M.dxf",Layout("3.2","S1","S2","S3","S4"));var mc=FloorBatch.CombineSlab(mb,ml);
   Check(mc.Replaced==4&&mc.Unmatched.Count==0,"every layout label of a multi-line mark list changed: "+mc.Replaced+" / "+string.Join(",",mc.Unmatched));
   var aci=FloorBatch.BuildSlab(File.ReadAllText(s1),"6S","SIXTH FLOOR",true,true);var ca=FloorBatch.CombineSlab(aci,l1);Check(ca.Replaced==3,"ACI slab schedule with the layout: "+ca.Replaced);}
  finally{try{Directory.Delete(dir,true);}catch(Exception){}}
  Console.WriteLine("FloorBatchTests: "+checks+" checks passed");}}
