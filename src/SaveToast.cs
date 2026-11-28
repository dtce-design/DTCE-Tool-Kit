using System;using System.Drawing;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* a short notice at the bottom of the window after Ctrl+S (owner, 28 November 2026: "bat kapag nag ctrl s ako walang nagsasave or di ko
   man lang nakikita nagsave or hindi nagsave"): saved (teal) or not saved (red), whichever tab is open; it goes away by itself */
sealed class SaveToast:Form {
 static SaveToast last;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000/* WS_EX_NOACTIVATE */;return p;}}
 SaveToast(string text,bool ok){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;BackColor=ok?Color.FromArgb(28,110,96):Color.FromArgb(170,44,38);Padding=new Padding(16,10,16,10);
  var label=new Label{Text=(ok?"✔  ":"✖  ")+text,ForeColor=Color.White,Font=new Font("Segoe UI",10f,FontStyle.Bold),AutoSize=true,MaximumSize=new Size(760,0)};Controls.Add(label);
  var size=label.GetPreferredSize(new Size(760,0));ClientSize=new Size(size.Width+Padding.Horizontal,size.Height+Padding.Vertical);label.Location=new Point(Padding.Left,Padding.Top);
  var timer=new Timer{Interval=ok?3500:7000};timer.Tick+=(s,e)=>{timer.Stop();timer.Dispose();Close();};Shown+=(s,e)=>timer.Start();Click+=(s,e)=>Close();label.Click+=(s,e)=>Close();}
 internal static void Show(Control near,string text,bool ok){try{var owner=near==null?null:near.FindForm();while(owner!=null&&!owner.TopLevel&&owner.Parent!=null)owner=owner.Parent.FindForm()??owner;if(owner==null||owner.IsDisposed||!owner.Visible)return;
   if(last!=null&&!last.IsDisposed)last.Close();var t=new SaveToast(text,ok);var b=owner.RectangleToScreen(owner.ClientRectangle);t.Location=new Point(b.Left+(b.Width-t.Width)/2,b.Bottom-t.Height-28);last=t;t.Show(owner);}catch(Exception){}}
}
}
