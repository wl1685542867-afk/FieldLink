using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

partial class Desk {
 Viewer viewer;
 void Preview(){
  if(current==null||viewer!=null)return;
  library.viewed[PhotoKey(current)]=DateTime.UtcNow.Ticks;Safe(SaveTree);
  using(var v=new Viewer(this)){
   viewer=v;
   try{v.ShowDialog(this);}finally{viewer=null;}
  }
  Safe(SaveTree);Populate();grid.Focus();
 }
 class Viewer:Form {
  readonly Desk desk;
  Bitmap picture;
  public readonly ToolTip CopyTip=new ToolTip();
  public Bitmap FullImage{get{return picture;}}
  string source;long sourceTime;
  float scale=1,ox,oy;
  bool fitted=true,drag;
  Point last;
  Dictionary<Rectangle,Action> hits=new Dictionary<Rectangle,Action>();
  Point hoverPoint=new Point(-1,-1);
  Rectangle Area {get{return new Rectangle(0,54,ClientSize.Width,Math.Max(1,ClientSize.Height-155));}}
  float Fit {get{return picture==null?1:Math.Min(1,Math.Min((Area.Width-42f)/picture.Width,(Area.Height-30f)/picture.Height));}}
  Point Middle {get{return new Point(Area.Width/2,Area.Top+Area.Height/2);}}
  static Color ink=C(0xf2f3f6),dim=C(0xb3b6c1),strip=C(0x2d2e32);
  public Viewer(Desk d){
   desk=d;Text="随拍单 · 照片预览";BackColor=C(0x1e1f22);ForeColor=ink;Font=d.Font;
   DoubleBuffered=true;ResizeRedraw=true;KeyPreview=true;
   FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=Screen.FromControl(d).WorkingArea;
   MinimumSize=new Size(800,510);ShowInTaskbar=false;
   Resize+=(o,e)=>{if(fitted)ResetView();else Clamp();};
   RefreshPhoto(false);
  }
  protected override void OnFormClosing(FormClosingEventArgs e){CopyTip.Hide(this);base.OnFormClosing(e);}
  protected override void Dispose(bool disposing){if(disposing){CopyTip.Dispose();if(picture!=null)picture.Dispose();}base.Dispose(disposing);}
  public void RefreshPhoto(bool keep){
   if(desk.current==null){if(Visible)Close();return;}
   string path=desk.Display(desk.current);
   if(source!=path||sourceTime!=desk.current.modified){
    sourceTime=desk.current.modified;
    source=path;if(picture!=null)picture.Dispose();picture=null;
    try{picture=Decode(path,int.MaxValue);}catch{source=null;}
   }
   if(!keep||fitted)ResetView();else Clamp();Invalidate();
  }
  void ResetView(){fitted=true;scale=Fit;ox=oy=0;Invalidate();}
  static float Bound(float n,float range){return Math.Max(-range,Math.Min(range,n));}
  void Clamp(){
   if(picture==null)return;
   ox=Bound(ox,Math.Max(0,(picture.Width*scale-Area.Width)/2));
   oy=Bound(oy,Math.Max(0,(picture.Height*scale-Area.Height)/2));Invalidate();
  }
  void ZoomAt(Point pt,float goal){
   if(picture==null)return;
   float z=Math.Max(Math.Min(.05f,Fit),Math.Min(16,goal));
   if(!Area.Contains(pt))pt=Middle;
   float dx=pt.X-Middle.X,dy=pt.Y-Middle.Y;
   ox=dx-(dx-ox)*z/scale;oy=dy-(dy-oy)*z/scale;scale=z;fitted=false;Clamp();
  }
  void Step(int delta){
   int i=desk.shown.IndexOf(desk.current)+delta;
   if(i<0||i>=desk.shown.Count)return;
   desk.grid.MoveBy(delta);desk.library.viewed[PhotoKey(desk.current)]=DateTime.UtcNow.Ticks;RefreshPhoto(false);
  }
  void Toggle(){if(desk.current!=null&&desk.current.layer){desk.SwitchMarks();RefreshPhoto(true);}}
  ContextMenuStrip PreviewMenu(){
   var m=desk.NewMenu();m.ShowImageMargin=true;
   desk.AddCopyCommand(m.Items,desk.current,this);
   m.Items.Add(new ToolStripSeparator());
   desk.Command(m.Items,desk.marked?"隐藏标注":"显示标注",Toggle,false,"Space","\uE7B3").Enabled=desk.current!=null&&desk.current.layer;
   desk.Command(m.Items,"适应窗口",ResetView,false,"0","\uE9A6");
   desk.Command(m.Items,"原始大小",()=>ZoomAt(Middle,1),false,"1","\uE71E");
   return m;
  }
  void OpenMenu(Point at){
   if(desk.current==null||desk.photoPopup)return;
   desk.Safe(()=>desk.ShowPhotoMenu(PreviewMenu(),this,at));
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyData==(Keys.Control|Keys.C)){
    if(picture!=null)desk.CopyPhoto(desk.current,this);
    e.SuppressKeyPress=true;return;
   }
   if(e.KeyData==Keys.Apps||e.KeyData==(Keys.Shift|Keys.F10)){OpenMenu(Middle);e.SuppressKeyPress=true;return;}
   switch(e.KeyCode){
    case Keys.Escape:Close();break;
    case Keys.Left:Step(-1);break;
    case Keys.Right:Step(1);break;
    case Keys.Space:Toggle();break;
    case Keys.D0:case Keys.NumPad0:ResetView();break;
    case Keys.D1:case Keys.NumPad1:ZoomAt(Middle,1);break;
    case Keys.Add:case Keys.Oemplus:ZoomAt(Middle,scale*1.2f);break;
    case Keys.Subtract:case Keys.OemMinus:ZoomAt(Middle,scale/1.2f);break;
    default:base.OnKeyDown(e);return;
   }
   e.Handled=true;
  }
  protected override void OnMouseWheel(MouseEventArgs e){ZoomAt(e.Location,scale*(float)Math.Pow(1.2,e.Delta/120.0));}
  protected override void OnMouseDown(MouseEventArgs e){
   if(e.Button!=MouseButtons.Left)return;
   foreach(var hit in hits)if(hit.Key.Contains(e.Location)){hit.Value();return;}
   if(!Area.Contains(e.Location))return;
   if(e.Clicks==2){if(fitted)ZoomAt(e.Location,1);else ResetView();return;}
   drag=true;last=e.Location;Capture=true;Cursor=Cursors.SizeAll;
  }
  protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)drag=false;base.OnMouseCaptureChanged(e);}
  protected override void OnMouseUp(MouseEventArgs e){
   drag=false;Capture=false;Cursor=Cursors.Default;
   if(e.Button==MouseButtons.Right&&Area.Contains(e.Location))OpenMenu(e.Location);
  }
  protected override void OnMouseMove(MouseEventArgs e){
   if(drag){ox+=e.X-last.X;oy+=e.Y-last.Y;last=e.Location;Clamp();return;}
   bool hot=false,redraw=false;
   foreach(var box in hits.Keys){hot|=box.Contains(e.Location);redraw|=box.Contains(e.Location)!=box.Contains(hoverPoint);}
   hoverPoint=e.Location;Cursor=hot?Cursors.Hand:Area.Contains(e.Location)?Cursors.SizeAll:Cursors.Default;if(redraw)Invalidate();
  }
  void Tool(Graphics g,Rectangle r,string name,Action action,bool on=false,bool symbol=false){
   if(action!=null)hits[r]=action;
   Soft(g,on?C(0x394e69):action!=null&&r.Contains(hoverPoint)?C(0x52555a):C(0x393b40),r,6);
   WriteLine(g,name,symbol?desk.icons:Font,action==null?C(0x999ba2):on?C(0xaad1ff):ink,r,TextFormatFlags.HorizontalCenter);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(BackColor);hits.Clear();
   var f=desk.current;if(f==null)return;
   int w=ClientSize.Width,h=ClientSize.Height,i=desk.shown.IndexOf(f),n=desk.shown.Count;
   if(picture!=null){
    var save=g.Save();g.SetClip(Area);g.InterpolationMode=scale>3?InterpolationMode.NearestNeighbor:InterpolationMode.Bilinear;
    float pw=picture.Width*scale,ph=picture.Height*scale;
    g.DrawImage(picture,new RectangleF(Middle.X+ox-pw/2,Middle.Y+oy-ph/2,pw,ph));g.Restore(save);
   }else WriteLine(g,"无法读取照片",Font,dim,Area,TextFormatFlags.HorizontalCenter);
   Fill(g,strip,new Rectangle(0,0,w,54));Fill(g,strip,new Rectangle(0,h-101,w,101));
   Tool(g,new Rectangle(13,10,36,34),"\uE72B",Close,false,true);
   WriteLine(g,f.title,desk.bold,ink,new Rectangle(62,0,w-662,54));
   int x=w-590;
   Tool(g,new Rectangle(x,10,34,34),"−",()=>ZoomAt(Middle,scale/1.2f));
   WriteLine(g,scale.ToString("0.#%"),Font,ink,new Rectangle(x+34,0,76,54),TextFormatFlags.HorizontalCenter);
   Tool(g,new Rectangle(x+110,10,34,34),"+",()=>ZoomAt(Middle,scale*1.2f));
   Tool(g,new Rectangle(x+154,10,66,34),"适应",ResetView,fitted);
   Tool(g,new Rectangle(x+226,10,64,34),"1 : 1",()=>ZoomAt(Middle,1),!fitted&&scale==1);
   Tool(g,new Rectangle(x+304,10,118,34),f.layer?(desk.marked?"✓  显示标注":"○  显示标注"):"无独立标注",f.layer?(Action)Toggle:null,f.layer&&desk.marked);
   Tool(g,new Rectangle(x+430,10,90,34),"标签颜色",()=>desk.EditLabel(false));
   Tool(g,new Rectangle(w-52,10,38,34),"\uE711",Close,false,true);
   if(i>0)Tool(g,new Rectangle(14,Middle.Y-23,38,46),"\uE76B",()=>Step(-1),false,true);
   if(i<n-1)Tool(g,new Rectangle(w-52,Middle.Y-23,38,46),"\uE76C",()=>Step(1),false,true);
   WriteLine(g,(i+1)+" / "+n,desk.bold,ink,new Rectangle(18,h-92,115,41));
   if(picture!=null)WriteLine(g,picture.Width+" × "+picture.Height,desk.small,dim,new Rectangle(18,h-58,120,26));
   int count=Math.Min(n,Math.Max(1,(w-340)/86)),start=Math.Min(n-count,Math.Max(0,i-count/2));
   for(int k=0;k<count;k++){
    int index=start+k;var item=desk.shown[index];var r=new Rectangle((w-count*86)/2+k*86,h-81,78,59);
    Bitmap thumb=desk.grid.Thumbnail(item);if(thumb!=null){
     double z=Math.Min(78.0/thumb.Width,59.0/thumb.Height);int tw=(int)(thumb.Width*z),th=(int)(thumb.Height*z);
     g.DrawImage(thumb,r.X+(78-tw)/2,r.Y+(59-th)/2,tw,th);
    }
    if(index==i||r.Contains(hoverPoint))using(var pen=new Pen(index==i?C(0x79b1ff):dim,2))g.DrawRectangle(pen,r);
    hits[r]=()=>Step(index-desk.shown.IndexOf(desk.current));
   }
   WriteLine(g,"滚轮缩放  ·  拖动平移",desk.small,dim,new Rectangle(w-165,h-80,154,32));
   WriteLine(g,"空格切换标注  ·  Esc 退出",desk.small,dim,new Rectangle(w-165,h-52,160,30));
  }
 }
}

