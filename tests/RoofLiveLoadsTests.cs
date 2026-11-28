using System;using System.Reflection;using System.Windows.Forms;using System.Collections.Generic;using System.Globalization;using System.Linq;using System.Text;using BeamScheduleFormatter;
/* the roof live load case LLR on the STAAD model (v10.0.45, owner: "add roof live load based doon sa staad file, iload at mamili ng appropriate
   load value"): NSCP 2015 Table 205-3 by slope and tributary area, slab roofs by FLOOR LOAD, truss top chords by MEMBER LOAD UNI PY */
static class RoofLiveLoadsTests {
 static int checks;static void Check(bool ok,string what){checks++;if(!ok){Console.WriteLine("FAIL: "+what);Environment.Exit(1);}}
 static readonly CultureInfo Ci=CultureInfo.InvariantCulture;
 static string N(double v){return v.ToString("0.###",Ci);}
 [STAThread]static void Main(){
  /* Table 205-3 */
  Check(RoofLiveLoads.Lr(1,10)==1.0&&RoofLiveLoads.Lr(1,48)==0.75&&RoofLiveLoads.Lr(1,72)==0.6&&RoofLiveLoads.Lr(2,10)==0.75&&RoofLiveLoads.Lr(2,40)==0.7&&RoofLiveLoads.Lr(2,90)==0.6&&RoofLiveLoads.Lr(3,5)==0.6,"Table 205-3 values");
  Check(RoofLiveLoads.RowOf(0)==1&&RoofLiveLoads.RowOf(0.3)==1&&RoofLiveLoads.RowOf(4.0/12)==2&&RoofLiveLoads.RowOf(0.9)==2&&RoofLiveLoads.RowOf(1.0)==3,"slope rows: < 4 in 12, 4 to < 12 in 12, 12 in 12 and over");
  /* a 3-storey slab building, 30 x 24 m, bays 6 x 8 m (panels 48 m2), floors at 4 and 8 m, a stair roof 6 x 8 m at 11 m */
  var b=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");var id=new Dictionary<string,int>();int n=0;
  Func<double,double,double,int> J=(x,y,z)=>{string k=N(x)+","+N(y)+","+N(z);int v;if(id.TryGetValue(k,out v))return v;id[k]=++n;b.Append(n+" "+N(x)+" "+N(y)+" "+N(z)+";\n");return n;};
  var mem=new List<int[]>();double[] xs={0,6,12,18,24,30},zs={0,8,16,24};
  foreach(var y in new[]{0.0,4,8}){foreach(var z in zs)for(int i=0;i+1<xs.Length;i++)mem.Add(new[]{J(xs[i],y,z),J(xs[i+1],y,z)});foreach(var x in xs)for(int j=0;j+1<zs.Length;j++)mem.Add(new[]{J(x,y,zs[j]),J(x,y,zs[j+1])});}
  foreach(var x in xs)foreach(var z in zs){mem.Add(new[]{J(x,0,z),J(x,4,z)});mem.Add(new[]{J(x,4,z),J(x,8,z)});}
  foreach(var p in new[]{new[]{0.0,0},new[]{6.0,0},new[]{6.0,8},new[]{0.0,8}})mem.Add(new[]{J(p[0],8,p[1]),J(p[0],11,p[1])});
  mem.Add(new[]{J(0,11,0),J(6,11,0)});mem.Add(new[]{J(6,11,0),J(6,11,8)});mem.Add(new[]{J(6,11,8),J(0,11,8)});mem.Add(new[]{J(0,11,8),J(0,11,0)});
  b.Append("MEMBER INCIDENCES\n");for(int i=0;i<mem.Count;i++)b.Append((i+1)+" "+mem[i][0]+" "+mem[i][1]+";\n");b.Append("SUPPORTS\n");
  var model=RedundancyFactor.ReadModel(b.ToString());string note;List<RoofLiveLoads.Region> regs;string text=RoofLiveLoads.Text(model,out note,out regs);
  Check(text.Contains("FLOOR LOAD")&&!text.Contains("MEMBER LOAD"),"slab roofs: FLOOR LOAD only ("+note+")");
  Check(text.Contains("YRANGE 7.95 8.05 FLOAD -1 ")&&!text.Contains("YRANGE 3.95 4.05"),"main roof at 8 m: 6 x 8 m panels, an edge beam on a 6 m side carries 6²/4 = 9 m2: Lr = 1.0 kPa (member tributary area); the floor at 4 m is not a roof");
  Check(text.Contains("YRANGE 10.95 11.05 FLOAD -1 "),"stair roof at 11 m loaded too (edge beams only: 9 m2)");
  Check(!text.Contains("XRANGE -0.01 6.01 ZRANGE -0.01 8.01 GY")||text.Contains("YRANGE 10.95 11.05 FLOAD -1 XRANGE -0.01 6.01 ZRANGE -0.01 8.01"),"the panel under the stair roof is covered at 8 m");
  Check(regs.All(r=>r.Kind=="Slab"&&r.Row==1)&&regs.Any(r=>Math.Abs(r.Lr-1.0)<1e-9),"regions: slab roofs, row 1");
  {var pc=RoofLiveLoads.LastCalcs.First(c=>c.Y==8&&c.X1==12&&c.Z1==8);Check(Math.Abs(pc.Area-48)<1e-6&&Math.Abs(pc.BeamArea-18)<1e-6&&pc.BeamSide.StartsWith("Z = ")&&pc.Lr==1.0,"interior 6 x 8 m panel: slab 48 m2; beam on a 6 m side 9 + 9 = 18 m2 (8 m sides 15 + 15 = 30): Lr = 1.0 ("+pc.BeamArea+" at "+pc.BeamSide+")");}
  /* two rooftop housings at 11 m (x 0-6 and 24-30, z 0-8) with no beam between them (owner: "naimomodel ng roof kahit wala naman beam doon na
     parte sa gitna"): each is loaded on its own, the gap never */
  {var b4=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");id.Clear();n=0;var m4=new List<int[]>();Func<double,double,double,int> K=(x,y,z)=>{string k=N(x)+","+N(y)+","+N(z);int v;if(id.TryGetValue(k,out v))return v;id[k]=++n;b4.Append(n+" "+N(x)+" "+N(y)+" "+N(z)+";\n");return n;};
   foreach(var y in new[]{0.0,4,8}){foreach(var z in zs)for(int i=0;i+1<xs.Length;i++)m4.Add(new[]{K(xs[i],y,z),K(xs[i+1],y,z)});foreach(var x in xs)for(int j=0;j+1<zs.Length;j++)m4.Add(new[]{K(x,y,zs[j]),K(x,y,zs[j+1])});}
   foreach(var x in xs)foreach(var z in zs){m4.Add(new[]{K(x,0,z),K(x,4,z)});m4.Add(new[]{K(x,4,z),K(x,8,z)});}
   foreach(var x0 in new[]{0.0,24}){foreach(var p in new[]{new[]{x0,0},new[]{x0+6,0},new[]{x0+6,8},new[]{x0,8}})m4.Add(new[]{K(p[0],8,p[1]),K(p[0],11,p[1])});
    m4.Add(new[]{K(x0,11,0),K(x0+6,11,0)});m4.Add(new[]{K(x0+6,11,0),K(x0+6,11,8)});m4.Add(new[]{K(x0+6,11,8),K(x0,11,8)});m4.Add(new[]{K(x0,11,8),K(x0,11,0)});}
   b4.Append("MEMBER INCIDENCES\n");for(int i=0;i<m4.Count;i++)b4.Append((i+1)+" "+m4[i][0]+" "+m4[i][1]+";\n");
   string t4=RoofLiveLoads.Text(RedundancyFactor.ReadModel(b4.ToString()),out note,out regs);var at11=t4.Split('\n').Where(l=>l.StartsWith("YRANGE 10.95 11.05")).ToList();
   Check(at11.Count==2&&at11.Any(l=>l.Contains("XRANGE -0.01 6.01"))&&at11.Any(l=>l.Contains("XRANGE 23.99 30.01"))&&RoofLiveLoads.LastPanels.Where(r=>Math.Abs(r[0]-11)<1e-6).All(r=>r[2]-r[1]<=6+1e-6),"two housings at 11 m loaded apart, the gap between them not: "+string.Join(" | ",at11));}
  /* small panels: 4 x 4 m = 16 m2 -> 1.0 kPa */
  {var b2=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");id.Clear();n=0;var m2=new List<int[]>();Func<double,double,double,int> K=(x,y,z)=>{string k=N(x)+","+N(y)+","+N(z);int v;if(id.TryGetValue(k,out v))return v;id[k]=++n;b2.Append(n+" "+N(x)+" "+N(y)+" "+N(z)+";\n");return n;};
   double[] g={0,4,8};foreach(var y in new[]{0.0,3}){foreach(var z in g)for(int i=0;i<2;i++)m2.Add(new[]{K(g[i],y,z),K(g[i+1],y,z)});foreach(var x in g)for(int j=0;j<2;j++)m2.Add(new[]{K(x,y,g[j]),K(x,y,g[j+1])});}
   foreach(var x in g)foreach(var z in g)m2.Add(new[]{K(x,0,z),K(x,3,z)});b2.Append("MEMBER INCIDENCES\n");for(int i=0;i<m2.Count;i++)b2.Append((i+1)+" "+m2[i][0]+" "+m2[i][1]+";\n");
   string t2=RoofLiveLoads.Text(RedundancyFactor.ReadModel(b2.ToString()),out note,out regs);Check(t2.Contains("FLOAD -1 ")&&!t2.Contains("FLOAD -0.75"),"16 m2 panels: Lr = 1.0 kPa");}
  /* a trussed roof: one storey 12 x 18 m to 4 m, trusses in X-Y planes at Z = 0, 6, 12, 18 (spacing 6 m), span 12 m, rise 1.5 m (3 in 12) */
  {var b3=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");id.Clear();n=0;var m3=new List<int[]>();Func<double,double,double,int> K=(x,y,z)=>{string k=N(x)+","+N(y)+","+N(z);int v;if(id.TryGetValue(k,out v))return v;id[k]=++n;b3.Append(n+" "+N(x)+" "+N(y)+" "+N(z)+";\n");return n;};
   double[] zt={0,6,12,18};foreach(var z in zt){m3.Add(new[]{K(0,0,z),K(0,4,z)});m3.Add(new[]{K(12,0,z),K(12,4,z)});m3.Add(new[]{K(0,4,z),K(12,4,z)});/* bottom chord */
    m3.Add(new[]{K(0,4,z),K(3,4.75,z)});m3.Add(new[]{K(3,4.75,z),K(6,5.5,z)});m3.Add(new[]{K(6,5.5,z),K(9,4.75,z)});m3.Add(new[]{K(9,4.75,z),K(12,4,z)});/* top chords */
    m3.Add(new[]{K(6,4,z),K(6,5.5,z)});m3.Add(new[]{K(3,4,z),K(3,4.75,z)});m3.Add(new[]{K(9,4,z),K(9,4.75,z)});}
   for(int i=0;i+1<zt.Length;i++){m3.Add(new[]{K(0,4,zt[i]),K(0,4,zt[i+1])});m3.Add(new[]{K(12,4,zt[i]),K(12,4,zt[i+1])});m3.Add(new[]{K(6,5.5,zt[i]),K(6,5.5,zt[i+1])});}
   b3.Append("MEMBER INCIDENCES\n");for(int i=0;i<m3.Count;i++)b3.Append((i+1)+" "+m3[i][0]+" "+m3[i][1]+";\n");
   string t3=RoofLiveLoads.Text(RedundancyFactor.ReadModel(b3.ToString()),out note,out regs);
   Check(t3.Contains("MEMBER LOAD")&&t3.Contains("UNI PY"),"trusses: MEMBER LOAD UNI PY ("+note+")");
   var mid=regs.FirstOrDefault(r=>r.Kind=="Truss"&&r.Where=="level 4 m, truss Z = 6 m");var edge=regs.FirstOrDefault(r=>r.Kind=="Truss"&&r.Where=="level 4 m, truss Z = 0 m");
   Check(mid!=null&&Math.Abs(mid.Area-72)<1e-6&&mid.Row==1&&Math.Abs(mid.Lr-0.6)<1e-9,"interior truss: 12 x 6 = 72 m2, 3 in 12 (row 1): Lr = 0.6 kPa");
   Check(edge!=null&&Math.Abs(edge.Area-36)<1e-6&&Math.Abs(edge.Lr-0.75)<1e-9,"end truss: 12 x 3 = 36 m2: Lr = 0.75 kPa");
   Check(t3.Contains(" UNI PY -3.6")&&t3.Contains(" UNI PY -2.25"),"w = Lr x spacing: 0.6 x 6 = 3.6, 0.75 x 3 = 2.25 kN/m");
   Check(regs.Where(r=>r.Kind=="Truss").Count()==4&&System.Text.RegularExpressions.Regex.Matches(t3,"UNI PY").Count==16,"4 trusses x 4 top chords");
   Check(!t3.Contains("YRANGE 3.95 4.05"),"the ceiling under the trusses takes no roof load");}
  /* levels from the model (owner: "madetermine niya sana yung mga ibat ibang levels based din sa model"): a 2-storey slab block 12 x 8 m
     (floors 4, 8 m) with a stair from 4 to 8 m inside it, and a lower wing 12 x 12 m beside it (X 12..24) with trusses on its 4 m level */
  {var b4=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");id.Clear();n=0;var m4=new List<int[]>();Func<double,double,double,int> K=(x,y,z)=>{string k=N(x)+","+N(y)+","+N(z);int v;if(id.TryGetValue(k,out v))return v;id[k]=++n;b4.Append(n+" "+N(x)+" "+N(y)+" "+N(z)+";\n");return n;};
   Action<double,double,double,double,double> box=(x0,x1,z0,z1,y)=>{m4.Add(new[]{K(x0,y,z0),K(x1,y,z0)});m4.Add(new[]{K(x1,y,z0),K(x1,y,z1)});m4.Add(new[]{K(x1,y,z1),K(x0,y,z1)});m4.Add(new[]{K(x0,y,z1),K(x0,y,z0)});};
   foreach(var y in new[]{0.0,4,8}){box(0,6,0,8,y);box(6,12,0,8,y);}foreach(var x in new[]{0.0,6,12})foreach(var z in new[]{0.0,8}){m4.Add(new[]{K(x,0,z),K(x,4,z)});m4.Add(new[]{K(x,4,z),K(x,8,z)});}
   /* stair inside the block: stringers from (1,4,1) to (5,8,1) and (1,4,3) to (5,8,3), landing beams at both ends */
   m4.Add(new[]{K(1,4,1),K(5,8,1)});m4.Add(new[]{K(1,4,3),K(5,8,3)});m4.Add(new[]{K(1,4,1),K(1,4,3)});m4.Add(new[]{K(5,8,1),K(5,8,3)});m4.Add(new[]{K(1,4,1),K(0,4,1)});m4.Add(new[]{K(5,8,1),K(6,8,1)});
   /* lower wing: columns to 4 m, trusses in X-Y planes at Z = 0, 6, 12 spanning X 12..24, rise 1.5 m */
   foreach(var z in new[]{0.0,6,12}){m4.Add(new[]{K(24,0,z),K(24,4,z)});if(z>8)m4.Add(new[]{K(12,0,z),K(12,4,z)});m4.Add(new[]{K(12,4,z),K(24,4,z)});
    m4.Add(new[]{K(12,4,z),K(18,5.5,z)});m4.Add(new[]{K(18,5.5,z),K(24,4,z)});m4.Add(new[]{K(18,4,z),K(18,5.5,z)});}
   m4.Add(new[]{K(24,4,0),K(24,4,6)});m4.Add(new[]{K(24,4,6),K(24,4,12)});m4.Add(new[]{K(12,4,8),K(12,4,12)});
   b4.Append("MEMBER INCIDENCES\n");for(int i=0;i<m4.Count;i++)b4.Append((i+1)+" "+m4[i][0]+" "+m4[i][1]+";\n");
   var md=RedundancyFactor.ReadModel(b4.ToString());string t4=RoofLiveLoads.Text(md,out note,out regs);
   Check(regs.Count(r=>r.Kind=="Truss")==3&&regs.Where(r=>r.Kind=="Truss").All(r=>r.Where.StartsWith("level 4 m")),"lower-wing trusses found at level 4 m ("+string.Join("; ",regs.Select(r=>r.Kind+" "+r.Where))+")");
   int stairNo=m4.FindIndex(x=>x[0]==K(1,4,1)&&x[1]==K(5,8,1))+1;
   Check(!System.Text.RegularExpressions.Regex.IsMatch(t4,"\n"+stairNo+" UNI PY"),"the stair between 4 and 8 m is not a roof");
   Check(t4.Contains("YRANGE 7.95 8.05 FLOAD")&&regs.Any(r=>r.Kind=="Slab"&&r.Where=="level 8 m"),"the block's slab roof at 8 m");}
  /* the ground (owner: "bat may rooflive load sa baba"): footings at -1.5 m, a tie-beam grid at 0 wider than the building (24 x 16 m),
     a 12 x 8 m storey to 4 m: the tie beams outside the building are not a roof */
  {var b5=new StringBuilder("STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n");id.Clear();n=0;var m5=new List<int[]>();Func<double,double,double,int> K=(x,y,z)=>{string k=N(x)+","+N(y)+","+N(z);int v;if(id.TryGetValue(k,out v))return v;id[k]=++n;b5.Append(n+" "+N(x)+" "+N(y)+" "+N(z)+";\n");return n;};
   double[] gx={0,6,12,18,24},gz={0,8,16};foreach(var z in gz)for(int i=0;i+1<gx.Length;i++)m5.Add(new[]{K(gx[i],0,z),K(gx[i+1],0,z)});foreach(var x in gx)for(int j=0;j+1<gz.Length;j++)m5.Add(new[]{K(x,0,gz[j]),K(x,0,gz[j+1])});
   foreach(var x in gx)foreach(var z in gz)m5.Add(new[]{K(x,-1.5,z),K(x,0,z)});
   foreach(var x in new[]{0.0,6,12})foreach(var z in new[]{0.0,8}){m5.Add(new[]{K(x,0,z),K(x,4,z)});}
   m5.Add(new[]{K(0,4,0),K(6,4,0)});m5.Add(new[]{K(6,4,0),K(12,4,0)});m5.Add(new[]{K(0,4,8),K(6,4,8)});m5.Add(new[]{K(6,4,8),K(12,4,8)});foreach(var x in new[]{0.0,6,12})m5.Add(new[]{K(x,4,0),K(x,4,8)});
   b5.Append("MEMBER INCIDENCES\n");for(int i=0;i<m5.Count;i++)b5.Append((i+1)+" "+m5[i][0]+" "+m5[i][1]+";\n");
   var mg=RedundancyFactor.ReadModel(b5.ToString());Check(Math.Abs(WindEdgeLoads.GroundLevel(mg))<1e-9,"ground level = the tie-beam level 0 m (footings at -1.5 m)");
   string t5=RoofLiveLoads.Text(mg,out note,out regs);Check(!t5.Contains("YRANGE -0.05 0.05")&&t5.Contains("YRANGE 3.95 4.05 FLOAD"),"no roof live load on the ground; the roof at 4 m is loaded");}
  /* in the STAAD output: the LLR primary case carries the text */
  {var s=new StaadCombinationSettings{AutoPrimary=true,RoofLiveText="UNIT METER KN\nFLOOR LOAD\nYRANGE 7.95 8.05 FLOAD -0.75 XRANGE 0 6 ZRANGE 0 8 GY"};var cases=StaadCombinations.Parse("LOAD 1 LOADTYPE DEAD TITLE DL\nLOAD 2 LOADTYPE ROOF LIVE TITLE LLR");
   string sec=StaadCombinations.PrimarySection(cases,s);Check(sec.Contains("TITLE LLR\nUNIT METER KN\nFLOOR LOAD")&&!sec.Contains("add the roof live loads here"),"LLR case carries the roof live loads");}
  /* the Load Combinations tab (owner: "bat walang tab for roof live load?"): Lr per roof, roof plans, the STAAD LLR text */
  {AccessCodes.Granted=true;var lc=new LoadCombinationsForm();lc.Show();for(int i=0;i<20;i++)Application.DoEvents();var bf=BindingFlags.Instance|BindingFlags.NonPublic;
   var inputs=(System.Collections.IDictionary)typeof(DesignSheetForm).GetField("Inputs",bf).GetValue(lc);((Control)inputs["StaadBeams"]).Text="";((Control)inputs["StaadInput"]).Text=b.ToString().Replace("\n","\r\n");for(int i=0;i<20;i++)Application.DoEvents();
   Func<Control,IEnumerable<TabPage>> all=null;all=c=>c.Controls.Cast<Control>().SelectMany(x=>(x is TabPage?new[]{(TabPage)x}:new TabPage[0]).Concat(all(x)));
   Check(all(lc).Any(p=>p.Text=="Roof live load (LLR)")&&all(lc).Any(p=>p.Text=="Roof plans"),"Roof live load tab with Lr per roof, roof plans and the STAAD text");
   var grid=(DataGridView)typeof(LoadCombinationsForm).GetField("roofLiveGrid",bf).GetValue(lc);var txt=(TextBox)typeof(LoadCombinationsForm).GetField("roofLiveText",bf).GetValue(lc);var plans=(FlowLayoutPanel)typeof(LoadCombinationsForm).GetField("roofLivePlans",bf).GetValue(lc);
   Check(grid.Rows.Count>=2&&txt.Text.Contains("FLOOR LOAD")&&plans.Controls.Count==2,"tab filled: "+grid.Rows.Count+" roof rows, "+plans.Controls.Count+" roof plans (8 m and 11 m)");
   if(Environment.GetEnvironmentVariable("RL_SHOT")!=null){((PictureBox)plans.Controls[0]).Image.Save(Environment.GetEnvironmentVariable("RL_SHOT")+"/roofplan0.png");
    var doc=(CalculationDocument)typeof(LoadCombinationsForm).GetMethod("BuildDocument",bf).Invoke(lc,null);for(int k=0;k<doc.Sheets.Count;k++)using(var bmp=new System.Drawing.Bitmap(1190,1684)){using(var g=System.Drawing.Graphics.FromImage(bmp)){g.Clear(System.Drawing.Color.White);g.ScaleTransform(2,2);doc.Draw(g,k);}bmp.Save(Environment.GetEnvironmentVariable("RL_SHOT")+"/lcpage"+k+".png");}}
   foreach(Form f in Application.OpenForms.Cast<Form>().ToList()){try{f.Hide();f.Dispose();}catch(Exception){}}}
  /* openings (owner, 28 November 2026: "pano if may opening pa ako?"): a panel framed by an OPEN member group, or picked on the plan */
  {Check(RedundancyFactor.MemberList("1 2 5 TO 9 12 TO 20 BY 4").SequenceEqual(new[]{1,2,5,6,7,8,9,12,16,20}),"STAAD member list with TO / BY");
   Func<double,double,double,double,int> M=(x1,z1,x2,z2)=>{for(int i=0;i<mem.Count;i++){var a0=model.Joints[mem[i][0]];var b0=model.Joints[mem[i][1]];if(a0.Y==8&&b0.Y==8&&((a0.X==x1&&a0.Z==z1&&b0.X==x2&&b0.Z==z2)||(a0.X==x2&&a0.Z==z2&&b0.X==x1&&b0.Z==z1)))return i+1;}return -1;};
   var ring=new[]{M(12,8,18,8),M(18,8,18,16),M(12,16,18,16),M(12,8,12,16)};Check(ring.All(r=>r>0),"the four beams around the panel X 12-18, Z 8-16");
   string grp=b.ToString().Replace("SUPPORTS\n","START GROUP DEFINITION\nMEMBER\n_OPENING "+ring[0]+" "+ring[1]+" -\n"+ring[2]+" "+ring[3]+"\n_OTHER 1 2\nEND GROUP DEFINITION\nSUPPORTS\n");
   var gm=RedundancyFactor.ReadModel(grp);Check(gm.OpeningMembers.Count==4&&gm.Joints.Count==model.Joints.Count,"the OPEN group is read (continued line), other groups ignored");
   int before=RoofLiveLoads.LastCalcs.Count;string n2;List<RoofLiveLoads.Region> r2;RoofLiveLoads.Text(model,out n2,out r2);int full=RoofLiveLoads.LastCalcs.Count;
   string tg=RoofLiveLoads.Text(gm,out n2,out r2);Check(RoofLiveLoads.LastOpenings.Count==1&&RoofLiveLoads.LastCalcs.Count==full-1,"the framed panel is an opening ("+n2+")");
   Check(!RoofLiveLoads.LastPanels.Any(p=>p[0]==8&&15>p[1]&&15<p[2]&&12>p[3]&&12<p[4]),"no FLOOR LOAD range over the opening");
   model.OpeningPoints.Add(new[]{8.0,27,20});RoofLiveLoads.Text(model,out n2,out r2);Check(RoofLiveLoads.LastOpenings.Count==1&&RoofLiveLoads.LastOpenings[0][1]==24&&RoofLiveLoads.LastOpenings[0][2]==30&&RoofLiveLoads.LastOpeningBy[0].Contains("picked"),"a panel picked on the plan is an opening");
   Check(RoofLiveLoads.LastCalcs.All(c=>c.Area>0)&&RoofLiveLoads.LastCalcs.Any(c=>Math.Abs(c.Area-48)<1e-6&&c.Lr==1.0),"panel calculations for the report: A = 6 x 8 = 48 m2, Lr 1.0 by its beams");
   {var big="STAAD SPACE\nUNIT METER KN\nJOINT COORDINATES\n1 0 0 0; 2 12 0 0; 3 12 0 12; 4 0 0 12; 5 0 4 0; 6 12 4 0; 7 12 4 12; 8 0 4 12;\nMEMBER INCIDENCES\n1 1 5; 2 2 6; 3 3 7; 4 4 8; 5 5 6; 6 6 7; 7 7 8; 8 8 5; 9 1 2; 10 2 3; 11 3 4; 12 4 1;\nSUPPORTS\n";
    string tb=RoofLiveLoads.Text(RedundancyFactor.ReadModel(big),out n2,out r2);var bc=RoofLiveLoads.LastCalcs.Single();Check(Math.Abs(bc.Area-144)<1e-6&&Math.Abs(bc.BeamArea-36)<1e-6&&bc.Lr==0.75&&tb.Contains("FLOAD -0.75"),"12 x 12 m panel: slab 144 m2, each edge beam 12²/4 = 36 m2: Lr = 0.75 kPa ("+bc.BeamArea+")");}
   model.OpeningPoints.Clear();}
  Console.WriteLine("RoofLiveLoadsTests passed: "+checks+" checks");Environment.Exit(0);}
}
