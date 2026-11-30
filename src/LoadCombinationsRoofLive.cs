using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* the roof live load tab (owner, 27 November 2026: "bat walang tab for roof live load?"): the Lr chosen for each roof of the STAAD model
   (Table 205-3), a plan of every roof level coloured by Lr, and the LLR text that goes into the STAAD input */
partial class LoadCombinationsForm {
 readonly Label roofLiveStatus=new Label{Dock=DockStyle.Top,Height=58,Padding=new Padding(10,8,10,4),ForeColor=PowTheme.Ink};
 readonly DataGridView roofLiveGrid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White};
 readonly FlowLayoutPanel roofLivePlans=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,BackColor=Color.White,Padding=new Padding(8)};
 readonly TextBox roofLiveText=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",9.5f),BackColor=Color.White};
 string roofLiveShown="\u0001";
 readonly CalculationReportView roofLiveReport=new CalculationReportView{Dock=DockStyle.Fill};
 internal void ShowRoofLiveReport(){try{roofLiveReport.SetDocument(RoofLiveDocument());}catch(Exception){}}
 void AddRoofLivePage(){var page=new TabPage("Roof live load (LLR)"){BackColor=Color.White};var sub=new NavigationTabs{Dock=DockStyle.Fill};
  var t1=new TabPage("Lr per roof"){BackColor=Color.White};t1.Controls.Add(roofLiveGrid);var t2=new TabPage("Roof plans"){BackColor=Color.White};t2.Controls.Add(roofLivePlans);
  var t3=new TabPage("STAAD LLR load"){BackColor=Color.White};var copy=new Button{Text="Copy LLR",AutoSize=true};copy.Click+=(s,e)=>{if(roofLiveText.Text.Length>0)Clipboard.SetText(roofLiveText.Text);};
  var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};bar.Controls.Add(copy);t3.Controls.Add(roofLiveText);t3.Controls.Add(bar);
  /* the LLR calculation report on its own tab (owner, 29 November 2026: "calculation report ni LLR wala?") */
  var t4=new TabPage("Calculation report"){BackColor=Color.White};var rbar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(6)};
  var rprint=new Button{Text="Print / Save PDF…",AutoSize=true};rprint.Click+=(s,e)=>{try{using(var d=RoofLiveDocument())CalculationReportView.ShowReport(this,d);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Roof live load report");}};
  rbar.Controls.Add(rprint);t4.Controls.Add(roofLiveReport);t4.Controls.Add(rbar);
  t4.VisibleChanged+=(s,e)=>{if(t4.Visible)ShowRoofLiveReport();};
  sub.TabPages.Add(t1);sub.TabPages.Add(t2);sub.TabPages.Add(t3);sub.TabPages.Add(t4);page.Controls.Add(sub);page.Controls.Add(roofLiveStatus);AddResultPage(page);
  foreach(var h in new[]{"Roof","Where","Basis (tributary area, slope)","Table 205-3 row","Lr (kPa)"})roofLiveGrid.Columns.Add(h,h);roofLiveGrid.Columns[2].FillWeight=220;GridAppearance.Apply(roofLiveGrid);}
 /* after each Refresh0: fills the tab from the last roof live load computed (RoofLiveText in Settings) */
 void UpdateRoofLivePage(){string key=On("RoofLive")+"|"+On("AutoPrimary")+"|"+roofLiveCache;if(key==roofLiveShown)return;roofLiveShown=key;if(roofLiveReport.Visible&&IsHandleCreated)BeginInvoke((Action)ShowRoofLiveReport);
  roofLiveGrid.Rows.Clear();foreach(Control c in roofLivePlans.Controls.Cast<Control>().ToList()){var pb=c as PictureBox;if(pb!=null&&pb.Image!=null)pb.Image.Dispose();c.Dispose();}roofLivePlans.Controls.Clear();
  roofLiveText.Text=(roofLiveCache??"").Replace("\r","").Replace("\n","\r\n");
  if(!On("RoofLive")){roofLiveStatus.Text="The roof live load case LLR is off (Settings: Roof live load case LLR).";return;}
  if(!On("AutoPrimary")){roofLiveStatus.Text="Turn on Automatic primary loads to put the roof live load into the LLR case.";return;}
  if(string.IsNullOrEmpty(roofLiveCache)){roofLiveStatus.Text="Roof live load: "+(roofLiveNote==""?"paste the STAAD model (Nodes + Beams tables or the .std) on the Primary loads tab.":roofLiveNote);return;}
  roofLiveStatus.Text="NSCP 2015 Section 205.4, Table 205-3 (Method 1): Lr vertical on the horizontal projection, by roof slope and tributary area; the roofs are found on every level of the model. "+roofLiveNote;
  foreach(var r in RoofLiveRegions)roofLiveGrid.Rows.Add(r.Kind=="Truss"?"Trussed roof":"Slab roof",r.Where,r.Basis,r.Row,StaadCombinations.F(r.Lr));
  foreach(var y in RoofLevels()){var lv=y;float w=1000,h=RoofPlanHeight(lv,w);var bmp=new Bitmap((int)w+20,(int)h+20);using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;DrawRoofPlan(g,new RectangleF(10,10,w,h),lv,12);}
   var pic=new PictureBox{Image=bmp,SizeMode=PictureBoxSizeMode.AutoSize,Margin=new Padding(0,0,0,12),BorderStyle=BorderStyle.FixedSingle,Cursor=Cursors.Hand};
   /* click a panel to make it an opening (no roof live load, no wind roof load); click an opening to load it again (owner, 28 November 2026) */
   pic.MouseClick+=(s,e)=>{var pt=PlanPoint(new RectangleF(10,10,w,h),e.Location);ToggleOpening(lv,pt.X,pt.Y);};new ToolTip().SetToolTip(pic,"Click a panel to mark it as an opening (no roof live load); click an opening to load it again.");roofLivePlans.Controls.Add(pic);}}
 /* the plan point (x, z in m) under a pixel of the plan drawn in rc */
 internal static PointF PlanPoint(RectangleF rc,Point px){var e=Extent();float plotW=rc.Width-40;float s=Math.Min(plotW/e.Width,rc.Width*0.5f/e.Height);float x0=rc.X+(rc.Width-e.Width*s)/2,y0=rc.Y+64;return new PointF(e.Left+(px.X-x0)/s,e.Top+(px.Y-y0)/s);}
 static readonly System.Globalization.CultureInfo Inv=System.Globalization.CultureInfo.InvariantCulture;
 internal static List<double[]> ParseOpenings(string text){var list=new List<double[]>();foreach(var line in (text??"").Split(new[]{'\r','\n',';'},StringSplitOptions.RemoveEmptyEntries)){var t=line.Trim().Split(new[]{' ','\t',','},StringSplitOptions.RemoveEmptyEntries);double a,b,c;if(t.Length>=3&&double.TryParse(t[0],System.Globalization.NumberStyles.Float,Inv,out a)&&double.TryParse(t[1],System.Globalization.NumberStyles.Float,Inv,out b)&&double.TryParse(t[2],System.Globalization.NumberStyles.Float,Inv,out c))list.Add(new[]{a,b,c});}return list;}
 void ToggleOpening(double y,double x,double z){var pts=ParseOpenings(Value("RoofOpenings"));
  int hit=RoofLiveLoads.LastOpenings.FindIndex(o=>Math.Abs(o[0]-y)<1e-6&&x>=o[1]-1e-6&&x<=o[2]+1e-6&&z>=o[3]-1e-6&&z<=o[4]+1e-6);
  if(hit>=0){var o=RoofLiveLoads.LastOpenings[hit];int before=pts.Count;pts.RemoveAll(p=>Math.Abs(p[0]-y)<0.011&&p[1]>=o[1]-1e-6&&p[1]<=o[2]+1e-6&&p[2]>=o[3]-1e-6&&p[2]<=o[4]+1e-6);
   if(pts.Count==before){MessageBox.Show(this,"This opening comes from the STAAD member group (a group name with OPEN). Remove its members from the group in STAAD to load it again.","Roof live load");return;}}
  else{if(!RoofLiveLoads.LastPanels.Any(p=>Math.Abs(p[0]-y)<1e-6&&x>=p[1]-1e-6&&x<=p[2]+1e-6&&z>=p[3]-1e-6&&z<=p[4]+1e-6))return;pts.Add(new[]{y,x,z});}
  Inputs["RoofOpenings"].Text=string.Join("\r\n",pts.Select(p=>string.Join(" ",p.Select(v=>Math.Round(v,3).ToString(Inv)))));}
 /* the picked openings go with the model wherever it is used */
 internal StaadModel WithOpenings(StaadModel m){if(m!=null){m.OpeningPoints=ParseOpenings(Value("RoofOpenings"));}return m;}
 internal static List<double> RoofLevels(){return RoofLiveLoads.LastPanels.Select(p=>p[0]).Concat(RoofLiveLoads.LastChords.Select(c=>c[0])).Concat(RoofLiveLoads.LastOpenings.Select(o=>o[0])).Distinct().OrderBy(v=>v).ToList();}
 static readonly double[] LrValues={1.0,0.75,0.70,0.60};
 static Color LrColor(double lr){return Math.Abs(lr-1.0)<1e-9?Color.FromArgb(196,74,52):Math.Abs(lr-0.75)<1e-9?Color.FromArgb(222,148,58):Math.Abs(lr-0.70)<1e-9?Color.FromArgb(206,176,70):Color.FromArgb(78,140,170);}
 /* the whole model's plan extent (all roofs), so every level is drawn at the same scale and position */
 static RectangleF Extent(){var xs=RoofLiveLoads.LastPanels.Concat(RoofLiveLoads.LastOpenings).SelectMany(p=>new[]{p[1],p[2]}).Concat(RoofLiveLoads.LastChords.SelectMany(c=>new[]{c[1],c[3]})).ToList();var zs=RoofLiveLoads.LastPanels.Concat(RoofLiveLoads.LastOpenings).SelectMany(p=>new[]{p[3],p[4]}).Concat(RoofLiveLoads.LastChords.SelectMany(c=>new[]{c[2],c[4]})).ToList();
  if(xs.Count==0)return new RectangleF(0,0,1,1);return RectangleF.FromLTRB((float)xs.Min(),(float)zs.Min(),(float)Math.Max(xs.Max(),xs.Min()+0.1),(float)Math.Max(zs.Max(),zs.Min()+0.1));}
 internal static float RoofPlanHeight(double y,float width){var e=Extent();float plotW=width-40;float s=Math.Min(plotW/e.Width,width*0.5f/e.Height);return 64+e.Height*s+40;}
 internal static void DrawRoofPlan(Graphics g,RectangleF rc,double y,float fs){var e=Extent();float plotW=rc.Width-40;float s=Math.Min(plotW/e.Width,rc.Width*0.5f/e.Height);float x0=rc.X+(rc.Width-e.Width*s)/2,y0=rc.Y+64;
  Func<double,double,PointF> P=(x,z)=>new PointF(x0+(float)(x-e.Left)*s,y0+(float)(z-e.Top)*s);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  var panels=RoofLiveLoads.LastPanels.Where(p=>Math.Abs(p[0]-y)<1e-6).ToList();var chords=RoofLiveLoads.LastChords.Where(c=>Math.Abs(c[0]-y)<1e-6).ToList();
  using(var tf=new Font(ReportPaperScope.Font,fs*1.15f,FontStyle.Bold,GraphicsUnit.Pixel))using(var ink=new SolidBrush(PowTheme.Ink))g.DrawString("Roof at level "+StaadCombinations.F(y)+" m"+(panels.Count>0?" - slab roof panels (FLOOR LOAD)":"")+(chords.Count>0?(panels.Count>0?" and":" -")+" truss top chords (UNI PY)":""),tf,ink,rc.X,rc.Y);
  /* legend: the Lr values used on this level */
  float lx=rc.X;using(var lf=new Font(ReportPaperScope.Font,fs,GraphicsUnit.Pixel))using(var ink=new SolidBrush(PowTheme.Ink))foreach(var v in LrValues.Where(v=>panels.Any(p=>Math.Abs(p[5]-v)<1e-9)||chords.Any(c=>Math.Abs(c[5]-v)<1e-9))){
   using(var b=new SolidBrush(LrColor(v)))g.FillRectangle(b,lx,rc.Y+fs*2.2f,fs*1.4f,fs);string t="Lr = "+StaadCombinations.F(v)+" kPa";g.DrawString(t,lf,ink,lx+fs*1.7f,rc.Y+fs*2.0f);lx+=fs*2.4f+g.MeasureString(t,lf).Width;}
  /* outline of the whole model's roofs in grey for context */
  using(var grey=new SolidBrush(Color.FromArgb(242,244,243)))using(var pen=new Pen(Color.FromArgb(200,206,204),1))foreach(var p in RoofLiveLoads.LastPanels.Where(q=>Math.Abs(q[0]-y)>1e-6)){var a=P(p[1],p[3]);var b=P(p[2],p[4]);g.FillRectangle(grey,a.X,a.Y,b.X-a.X,b.Y-a.Y);}
  foreach(var p in panels){var a=P(p[1],p[3]);var b=P(p[2],p[4]);using(var br=new SolidBrush(Color.FromArgb(150,LrColor(p[5]))))g.FillRectangle(br,a.X,a.Y,b.X-a.X,b.Y-a.Y);using(var pen=new Pen(Color.FromArgb(90,96,94),1))g.DrawRectangle(pen,a.X,a.Y,b.X-a.X,b.Y-a.Y);
   using(var lf=new Font(ReportPaperScope.Font,fs*0.95f,FontStyle.Bold,GraphicsUnit.Pixel))using(var ink=new SolidBrush(PowTheme.Ink)){string t=StaadCombinations.F(p[5])+" kPa";var sz=g.MeasureString(t,lf);if(sz.Width<b.X-a.X-4&&sz.Height<b.Y-a.Y-4)g.DrawString(t,lf,ink,(a.X+b.X-sz.Width)/2,(a.Y+b.Y-sz.Height)/2);}}
  /* covered by a higher roof: say where its load is */
  using(var cf=new Font(ReportPaperScope.Font,fs*0.85f,FontStyle.Italic,GraphicsUnit.Pixel))using(var mut=new SolidBrush(Color.FromArgb(120,126,124)))foreach(var p in RoofLiveLoads.LastPanels.Where(q=>q[0]>y+1e-6)){var a=P(p[1],p[3]);var b=P(p[2],p[4]);string t="roof at "+StaadCombinations.F(p[0])+" m";var sz=g.MeasureString(t,cf);if(!panels.Any(q=>q[1]<p[2]-1e-6&&q[2]>p[1]+1e-6&&q[3]<p[4]-1e-6&&q[4]>p[3]+1e-6)&&sz.Width<b.X-a.X-4)g.DrawString(t,cf,mut,(a.X+b.X-sz.Width)/2,(a.Y+b.Y-sz.Height)/2);}
  /* panel numbers of the report table, and the openings (hatched, no load) */
  using(var nf=new Font(ReportPaperScope.Font,fs*0.75f,GraphicsUnit.Pixel))using(var mut=new SolidBrush(Color.FromArgb(70,76,74)))for(int k=0;k<RoofLiveLoads.LastCalcs.Count;k++){var c=RoofLiveLoads.LastCalcs[k];if(Math.Abs(c.Y-y)>1e-6)continue;var a=P(c.X1,c.Z1);var b=P(c.X2,c.Z2);if(b.X-a.X<fs*2||b.Y-a.Y<fs*1.2f)continue;g.DrawString("P"+(k+1),nf,mut,a.X+2,a.Y+1);}
  for(int k=0;k<RoofLiveLoads.LastOpenings.Count;k++){var o=RoofLiveLoads.LastOpenings[k];if(Math.Abs(o[0]-y)>1e-6)continue;var a=P(o[1],o[3]);var b=P(o[2],o[4]);
   using(var hb=new System.Drawing.Drawing2D.HatchBrush(System.Drawing.Drawing2D.HatchStyle.BackwardDiagonal,Color.FromArgb(150,156,154),Color.White))g.FillRectangle(hb,a.X,a.Y,b.X-a.X,b.Y-a.Y);
   using(var pen=new Pen(Color.FromArgb(90,96,94),1.5f){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash})g.DrawRectangle(pen,a.X,a.Y,b.X-a.X,b.Y-a.Y);
   using(var lf=new Font(ReportPaperScope.Font,fs*0.9f,FontStyle.Bold,GraphicsUnit.Pixel))using(var ink=new SolidBrush(PowTheme.Ink)){var sz=g.MeasureString("OPENING",lf);if(sz.Width<b.X-a.X-2){using(var wb=new SolidBrush(Color.White))g.FillRectangle(wb,(a.X+b.X-sz.Width)/2,(a.Y+b.Y-sz.Height)/2,sz.Width,sz.Height);g.DrawString("OPENING",lf,ink,(a.X+b.X-sz.Width)/2,(a.Y+b.Y-sz.Height)/2);}}}
  foreach(var c in chords){using(var pen=new Pen(LrColor(c[5]),Math.Max(3,fs*0.35f)))g.DrawLine(pen,P(c[1],c[2]),P(c[3],c[4]));}
  using(var f=new Font(ReportPaperScope.Font,fs*0.9f,GraphicsUnit.Pixel))using(var ink=new SolidBrush(Color.FromArgb(90,96,94))){var b0=P(e.Left,e.Bottom);g.DrawString("X →   Z ↓   (top view of the STAAD model, m)",f,ink,b0.X,b0.Y+6);}}
}
}
