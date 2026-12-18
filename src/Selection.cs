using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Desk {
 HashSet<string> picked=new HashSet<string>();
 string anchor,selectionScope,totals="";
 bool photoPopup,batchMode,explicitClear;
 Entry[] Chosen(){return shown.Where(x=>picked.Contains(x.key)).ToArray();}
 void SelectPhoto(Entry f){
  explicitClear=f==null;picked.Clear();if(f!=null)picked.Add(f.key);
  anchor=f==null?null:f.key;Present(f);
 }
 void Present(Entry focus){
  selectionScope=scope;explicitClear=picked.Count==0;
  bool multi=picked.Count>1;
  if(multi!=batchMode){
   batchMode=multi;
   if(multi){
    foreach(Control c in inspector.Controls)if(c!=batchPane)c.Visible=false;
    batchPane.Bounds=inspector.ClientRectangle;
   }else{
    current=null;hint.Visible=details.Visible=memo.Visible=memo.Rail.Visible=true;
    photo.Visible=false;
   }
  }
  if(focus==null||!picked.Contains(focus.key))focus=shown.FirstOrDefault(x=>picked.Contains(x.key));
  counter.Text=picked.Count>1?"已选 "+picked.Count+" 张   /   "+totals:totals;
  if(picked.Count>1){
   current=focus;grid.Invalidate();
   batchPane.Visible=true;batchPane.BringToFront();ShowBatchSummary();
  }else{
   batchPane.Visible=false;DisplayPhoto(focus);
  }
 }
 void ReconcileSelection(){
  bool same=selectionScope==scope;
  if(same&&picked.Count>0){
   picked.IntersectWith(shown.Select(f=>f.key));
   if(picked.Count>0){
    if(!picked.Contains(anchor))anchor=shown.First(f=>picked.Contains(f.key)).key;
    Present(shown.FirstOrDefault(f=>current!=null&&f.key==current.key));return;
   }
  }
  bool suppress=same&&explicitClear;
  SelectPhoto(IsFolder||suppress?null:shown.FirstOrDefault());
  explicitClear=suppress;
 }
 void ChooseAt(int index,bool ctrl,bool shift){
  if(index<0||index>=shown.Count)return;
  var f=shown[index];
  int at=shift?shown.FindIndex(x=>x.key==anchor):-1;
  if(at>=0){
   if(!ctrl)picked.Clear();
   for(int i=Math.Min(at,index);i<=Math.Max(at,index);i++)picked.Add(shown[i].key);
  }else{
   if(!ctrl)picked.Clear();
   if(!picked.Add(f.key)&&ctrl)picked.Remove(f.key);
   anchor=f.key;
  }
  Present(f);
 }
 void SelectVisible(){
  if(shown.Count==0)return;
  picked=new HashSet<string>(shown.Select(f=>f.key));anchor=shown[0].key;Present(current);
 }
 partial class Gallery {
  int downIndex=-1;
  Point start,down;
  bool drawing,dragging,defer,addRange,invert;
  Rectangle marquee;
  HashSet<string> initial;
  string oldAnchor;
  readonly Timer edgeTimer=new Timer{Interval=36};
  public bool Selecting{get{return Sliding||drawing||dragging||downIndex>=0;}}
  public Rectangle Tile(int i){return new Rectangle(16+i%cols*cw+5,8+i/cols*rh+5,cw-12,rh-13);}
  Point Content(Point p){return new Point(p.X,p.Y+ScrollOffset);}
  void InitSelection(){
   Disposed+=(o,e)=>edgeTimer.Dispose();
   edgeTimer.Tick+=(o,e)=>{
    if(!drawing){edgeTimer.Stop();return;}
    var p=PointToClient(Cursor.Position);
    int step=p.Y<20?-26:p.Y>ClientSize.Height-20?26:0;
    if(step==0)return;
    ScrollOffset+=step;
   };
   MouseDown+=(o,e)=>Press(e,ModifierKeys);
   MouseMove+=(o,e)=>{
    if(drawing){DrawTo(e.Location);return;}
    if(downIndex<0||e.Button!=MouseButtons.Left)return;
    if(Math.Abs(e.X-down.X)<SystemInformation.DragSize.Width&&Math.Abs(e.Y-down.Y)<SystemInformation.DragSize.Height)return;
    if(downIndex>=d.shown.Count||!d.picked.Contains(d.shown[downIndex].key))return;
    downIndex=-1;defer=false;dragging=true;
    try{
     var data=new DataObject();data.SetData(PhotoDrag,d.dragId);
     d.dragSet=d.Chosen();DoDragDrop(data,DragDropEffects.Move);
    }finally{dragging=false;d.dragSet=null;d.DropHighlight(-1);}
   };
   MouseUp+=(o,e)=>{
    if(e.Button!=MouseButtons.Left)return;
    if(drawing){DrawTo(e.Location);EndBox(false);}
    else if(defer&&downIndex>=0&&downIndex<d.shown.Count)d.SelectPhoto(d.shown[downIndex]);
    downIndex=-1;defer=false;
   };
   MouseCaptureChanged+=(o,e)=>{
    if(!Capture&&!dragging){
     if(drawing)EndBox(false);
     downIndex=-1;defer=false;
    }
   };
  }
  public void Press(MouseEventArgs e,Keys mods){
   Focus();int i=Hit(e.Location);bool ctrl=(mods&Keys.Control)!=0,shift=(mods&Keys.Shift)!=0;
   if(e.Button==MouseButtons.Right){
    if(i>=0&&!d.picked.Contains(d.shown[i].key))d.SelectPhoto(d.shown[i]);
    var clicked=i>=0?d.shown[i]:null;
    if(i>=0||d.picked.Count>0)BeginInvoke((Action)(()=>d.Safe(()=>d.PhotoOptions(e.Location,clicked))));
    return;
   }
   if(e.Button!=MouseButtons.Left)return;
   down=e.Location;defer=false;downIndex=i;
   if(i<0){
    start=Content(down);drawing=true;Capture=true;initial=new HashSet<string>(d.picked);oldAnchor=d.anchor;
    invert=ctrl&&!shift;addRange=shift;marquee=Rectangle.Empty;
    edgeTimer.Start();DrawTo(down);return;
   }
   if(e.Clicks>1&&!shift&&!ctrl){downIndex=-1;d.SelectPhoto(d.shown[i]);d.Preview();return;}
   defer=!shift&&!ctrl&&d.picked.Count>1&&d.picked.Contains(d.shown[i].key);
   if(!defer)d.ChooseAt(i,ctrl,shift);
  }
  public void DrawTo(Point point){
   var to=Content(point);
   marquee=Rectangle.FromLTRB(Math.Min(start.X,to.X),Math.Min(start.Y,to.Y),Math.Max(start.X,to.X),Math.Max(start.Y,to.Y));
   var next=invert||addRange?new HashSet<string>(initial):new HashSet<string>();
   if(marquee.Width>=2&&marquee.Height>=2){
    int first=Math.Max(0,(marquee.Top-8)/rh)*cols,last=Math.Min(d.shown.Count,((marquee.Bottom-8)/rh+1)*cols);
    for(int i=first;i<last;i++)if(Tile(i).IntersectsWith(marquee)){
     string key=d.shown[i].key;if(!next.Add(key)&&invert)next.Remove(key);
    }
   }
   if(!d.picked.SetEquals(next)){d.picked=next;d.counter.Text="已选 "+next.Count+" 张   /   "+d.totals;}
   Invalidate();
  }
  public void EndBox(bool cancel){
   if(!drawing)return;
   drawing=false;Capture=false;edgeTimer.Stop();
   if(cancel)d.picked=initial;
   var first=d.shown.FirstOrDefault(f=>d.picked.Contains(f.key));
   d.anchor=cancel?oldAnchor:first==null?null:first.key;
   initial=null;marquee=Rectangle.Empty;d.Present(first);Invalidate();
  }
  void PaintMarquee(Graphics g){
   if(!drawing||marquee.Width<2||marquee.Height<2)return;
   var r=marquee;r.Offset(0,-ScrollOffset);
   Fill(g,Color.FromArgb(50,d.accent),r);
   using(var pen=new Pen(d.accent,1.4f))g.DrawRectangle(pen,r);
  }
  void CheckGlyph(Graphics g,Rectangle r){
   int x=r.Right-17,y=r.Bottom-17;
   using(var b=new SolidBrush(C(0x2478dc)))g.FillEllipse(b,x-10,y-10,20,20);
   using(var p=new Pen(Color.White,2)){
    g.DrawEllipse(p,x-10,y-10,20,20);
    g.DrawLines(p,new[]{new Point(x-5,y),new Point(x-1,y+4),new Point(x+5,y-4)});
   }
  }
  public bool SelectionKey(Keys key){
   if(drawing){if(key==Keys.Escape)EndBox(true);return true;}
   if(key==(Keys.Control|Keys.A)){d.SelectVisible();return true;}
   if(key==Keys.Escape||key==(Keys.Control|Keys.D)){d.SelectPhoto(null);return true;}
   if(key==Keys.Delete){d.Safe(()=>d.ConfirmDeletion(d.Chosen()));return true;}
   if(key==(Keys.Control|Keys.E)){d.Safe(()=>d.ChooseExport(d.Chosen(),0));return true;}
   if(key==Keys.Apps||key==(Keys.Shift|Keys.F10)){d.PhotoOptions(new Point(20,20));return true;}
   var k=key&Keys.KeyCode;
   if((key&Keys.Shift)!=0&&(k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down)&&d.shown.Count>0){
    int step=k==Keys.Left?-1:k==Keys.Right?1:k==Keys.Up?-cols:cols;
    int i=Math.Max(0,Math.Min(d.shown.Count-1,d.shown.IndexOf(d.current)+step));
    d.ChooseAt(i,(key&Keys.Control)!=0,true);
    var r=Tile(i);int top=ScrollOffset;
    if(r.Top<top||r.Bottom>top+ClientSize.Height)ScrollOffset=r.Top<top?r.Top-8:r.Bottom-ClientSize.Height+8;
    return true;
   }
   return false;
  }
 }
}
