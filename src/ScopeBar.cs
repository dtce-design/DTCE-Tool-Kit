using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace BeamScheduleFormatter {
/* one command row at the top of every workspace (owner, 8 December 2026: "isang row na lang sa pinakataas specif na lang save buong
   workspace yung sheet lang yung print lang is lahat or iton lang"): Save ▾ and Print ▾ are the same everywhere and say what they cover -
   the whole project (every open workspace), or this part only as its own file; this part, all of it, or some pages (the Pages range of
   the Print dialog). Build new workspace commands with these two. */
static class ScopeBar {
 internal const string SaveText="Save  ▾",OpenText="Open  ▾",PrintText="Print  ▾",Hint="Some pages only: choose Pages in the Print dialog";
 internal static KeyValuePair<string,Action> P(string text,Action run){return new KeyValuePair<string,Action>(text,run);}
 /* a separator in an item list */
 internal static readonly KeyValuePair<string,Action> Line=new KeyValuePair<string,Action>(null,null);
 static ToolStripItem Item(KeyValuePair<string,Action> it,IWin32Window owner,string title){if(it.Key==null)return new ToolStripSeparator();string[] p=it.Key.Split('\t');var i=new ToolStripMenuItem(p[0]);if(p.Length>1)i.ShortcutKeyDisplayString=p[1];var run=it.Value;
  if(run==null)i.Enabled=false;else i.Click+=(s,e)=>{try{run();}catch(Exception ex){AppMessage.Show(owner,ex.Message,title);}};return i;}
 static Button Drop(string text,ContextMenuStrip menu,Action fill,int height){var b=new Button{Text=text,AutoSize=true,Height=height,Tag=menu,AccessibleName=text.Replace("  ▾","")+" menu"};
  b.Click+=(s,e)=>{if(fill!=null)fill();if(menu.Items.Count>0)menu.Show(b,new Point(0,b.Height));};b.Disposed+=(s,e)=>menu.Dispose();return b;}
 /* the save items of a workspace: the project, then this part as its own file; extra items (e.g. New) come last. Open has its own
    button (owner, 8 December 2026: "save ang nakalagay sa button pero may open na kasama"; chose two buttons) */
 internal static List<KeyValuePair<string,Action>> SaveItems(IWin32Window owner,Action saveProject,string onlyText,Action saveOnly,params KeyValuePair<string,Action>[] extra){
  var list=new List<KeyValuePair<string,Action>>{P("Save project - every open workspace\tCtrl+S",saveProject),P("Save project as…\tCtrl+Shift+S",()=>ProjectFileMenu.SaveAs(owner))};
  if(saveOnly!=null){list.Add(Line);list.Add(P(onlyText,saveOnly));}
  if(extra.Length>0){list.Add(Line);list.AddRange(extra);}return list;}
 internal static List<KeyValuePair<string,Action>> OpenItems(IWin32Window owner,string openText,Action openOnly){
  var list=new List<KeyValuePair<string,Action>>{P("Open project…\tCtrl+O",()=>ProjectFileMenu.OpenProject(owner))};if(openOnly!=null){list.Add(Line);list.Add(P(openText,openOnly));}return list;}
 /* Save ▾; its Open ▾ button joins the same bar right after it, so every caller gets both from this one call */
 internal static Button Save(Control owner,string title,Action saveProject,string onlyText,Action saveOnly,string openText,Action openOnly,int height=38,params KeyValuePair<string,Action>[] extra){
  var menu=new ContextMenuStrip();foreach(var it in SaveItems(owner,saveProject,onlyText,saveOnly,extra))menu.Items.Add(Item(it,owner,title));var save=Drop(SaveText,menu,null,height);
  var openMenu=new ContextMenuStrip();foreach(var it in OpenItems(owner,openText,openOnly))openMenu.Items.Add(Item(it,owner,title));var open=Drop(OpenText,openMenu,null,height);
  save.ParentChanged+=(s,e)=>{var bar=save.Parent;if(bar==null||open.Parent==bar)return;if(open.Parent!=null)open.Parent.Controls.Remove(open);
   open.Margin=save.Margin;bar.Controls.Add(open);bar.Controls.SetChildIndex(open,bar.Controls.GetChildIndex(save)+1);};
  save.Disposed+=(s,e)=>{if(!open.IsDisposed)open.Dispose();};return save;}
 /* Print ▾: the items are made each time the menu opens (they follow the open tab); the Pages hint comes last */
 internal static Button Print(Control owner,string title,Func<IEnumerable<KeyValuePair<string,Action>>> items,int height=38){var menu=new ContextMenuStrip();
  Action fill=()=>{menu.Items.Clear();List<KeyValuePair<string,Action>> list;try{list=items().ToList();}catch(Exception ex){list=new List<KeyValuePair<string,Action>>{P(ex.Message,null)};}
   foreach(var it in list)menu.Items.Add(Item(it,owner,title));menu.Items.Add(new ToolStripSeparator());menu.Items.Add(Item(P(Hint,null),owner,title));};
  fill();return Drop(PrintText,menu,fill,height);}
 /* Save ▾, Open ▾, Print ▾ at the start of a bar, in that order, in every workspace (owner, 14 December 2026) */
 internal static void First(Control bar){if(bar==null)return;var order=new[]{SaveText,OpenText,PrintText};int at=0;
  foreach(var text in order){var b=bar.Controls.OfType<Button>().FirstOrDefault(x=>x.Text==text);if(b==null)continue;bar.Controls.SetChildIndex(b,at++);}}
 /* puts the buttons first on a command bar */
 internal static void Front(Control bar,params Control[] buttons){for(int i=buttons.Length-1;i>=0;i--){bar.Controls.Add(buttons[i]);bar.Controls.SetChildIndex(buttons[i],0);}}
}
}
