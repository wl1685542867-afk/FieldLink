using System;
using System.Drawing;
using System.Windows.Forms;

partial class Desk {
 // Document coordinates stay in pixels. Draw the thumb in the same buffer as the
 // rows, so native scrollbar colours and ScrollWindow bit copies never appear.
 internal class ScrollSurface:Control {
  readonly Timer motion=new Timer{Interval=15};
  int extent,grab=-1,offset;
  double target;
  bool over;
  long last;
  protected virtual int WheelLine{get{return 32;}}
  public int Limit{get{return Math.Max(0,extent-ClientSize.Height);}}
  public bool Sliding{get{return grab>=0;}}
  public int ScrollOffset{get{return offset;}set{StopMotion();SetOffset(value);target=offset;}}
  public ScrollSurface(){
   SetStyle(ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|
    ControlStyles.ResizeRedraw|ControlStyles.UserPaint,true);
   motion.Tick+=(o,e)=>{
    long now=System.Diagnostics.Stopwatch.GetTimestamp();
    double elapsed=(now-last)/(double)System.Diagnostics.Stopwatch.Frequency;
    last=now;
    int remaining=(int)Math.Round(target)-offset;
    int step=(int)Math.Ceiling(Math.Abs(remaining)*(1-Math.Exp(-elapsed*28)));
    if(Math.Abs(remaining)<=2||step>=Math.Abs(remaining)){SetOffset((int)Math.Round(target));motion.Stop();}
    else SetOffset(offset+Math.Sign(remaining)*step);
   };
  }
  protected override void Dispose(bool disposing){if(disposing)motion.Dispose();base.Dispose(disposing);}
  protected void SetExtent(int size){
   extent=size;
   if(Limit==0&&Sliding)Capture=false;
   ScrollOffset=offset;
  }
  protected override void OnResize(EventArgs e){base.OnResize(e);ScrollOffset=offset;}
  void SetOffset(int value){
   int next=Math.Max(0,Math.Min(Limit,value));
   if(next==offset)return;
   offset=next;Scrolled();Invalidate();
  }
  protected virtual void Scrolled(){}
  void StopMotion(){motion.Stop();target=offset;}
  public void Wheel(int delta){
   int lines=SystemInformation.MouseWheelScrollLines;
   if(delta==0||lines==0||Limit==0||Sliding)return;
   int distance=lines<0?Height:Math.Min(Height,lines*WheelLine);
   target=Math.Max(0,Math.Min(Limit,target-delta*distance/120.0));
   if(Math.Abs(delta)<120||!SystemInformation.IsMenuAnimationEnabled){
    motion.Stop();SetOffset((int)Math.Round(target));return;
   }
   if(!motion.Enabled){last=System.Diagnostics.Stopwatch.GetTimestamp();motion.Start();}
  }
  protected override void OnMouseWheel(MouseEventArgs e){
   Wheel(e.Delta);var handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;
  }
  protected bool OnTrack(Point p){return Limit>0&&ClientRectangle.Contains(p)&&p.X>=Width-14;}
  int Track{get{return Math.Max(1,Height-6);}}
  public Rectangle Thumb{
   get{
    int h=Math.Min(Track,Math.Max(30,(int)((long)Track*Height/Math.Max(1,extent))));
    int y=3+(int)Math.Round((Track-h)*(double)offset/Math.Max(1,Limit));
    int w=Sliding||over?8:5;
    return new Rectangle(Width-7-w/2,y,w,h);
   }
  }
  protected void PaintRail(Graphics g){
   if(Limit==0||Height<12)return;
   var r=Thumb;
   Color ink=BackColor.GetBrightness()<.5f?Color.White:Color.Black;
   if(Sliding||over)Soft(g,Color.FromArgb(14,ink),new Rectangle(Width-13,2,12,Height-4),6);
   Soft(g,Color.FromArgb(Sliding?145:over?108:61,ink),r,r.Width/2);
  }
  void HoverRail(bool value){
   if(over==value)return;
   over=value;Invalidate(new Rectangle(Width-14,0,14,Height));
  }
  void DragRail(int y){
   int travel=Track-Thumb.Height;
   if(travel>0)ScrollOffset=(int)Math.Round((y-grab-3)*(double)Limit/travel);
  }
  protected override void OnMouseDown(MouseEventArgs e){
   StopMotion();
   if(OnTrack(e.Location)){
    if(e.Button==MouseButtons.Left){
     var t=Thumb;
     grab=e.Y>=t.Top&&e.Y<t.Bottom?e.Y-t.Top:t.Height/2;
     Capture=true;HoverRail(true);Invalidate();
     if(e.Y<t.Top||e.Y>=t.Bottom)DragRail(e.Y);
    }
    return;
   }
   PressContent(e);
  }
  protected virtual void PressContent(MouseEventArgs e){base.OnMouseDown(e);}
  protected override void OnMouseMove(MouseEventArgs e){
   if(Sliding){DragRail(e.Y);return;}
   HoverRail(OnTrack(e.Location)&&e.Button==MouseButtons.None);
   base.OnMouseMove(e);
  }
  protected override void OnMouseLeave(EventArgs e){HoverRail(false);base.OnMouseLeave(e);}
  protected override void OnMouseUp(MouseEventArgs e){
   if(Sliding&&e.Button==MouseButtons.Left){Capture=false;return;}
   base.OnMouseUp(e);
  }
  protected override void OnMouseCaptureChanged(EventArgs e){
   if(!Capture&&Sliding){grab=-1;HoverRail(OnTrack(PointToClient(Cursor.Position)));Invalidate();}
   base.OnMouseCaptureChanged(e);
  }
 }

 // Keep the selectable native edit control for copying long watermark notes.
 // Its wrapped line count, including keyboard and selection scrolling, drives the rail.
 sealed class MemoBox:TextBox {
  public readonly TextRail Rail;
  public MemoBox(){Rail=new TextRail(this);}
  protected override void WndProc(ref Message m){
   if(m.Msg==0x20A&&Rail!=null){Rail.Wheel(unchecked((short)(m.WParam.ToInt64()>>16)));return;}
   base.WndProc(ref m);
   if(Rail!=null&&IsHandleCreated&&!Disposing&&(m.Msg==15||m.Msg==0x100||m.Msg==0x115||m.Msg==0xb7))
    Rail.ReadPosition();
  }
 }
 sealed class TextRail:ScrollSurface {
  readonly MemoBox box;
  int line=1;
  bool moving;
  public TextRail(MemoBox text){box=text;TabStop=false;}
  protected override int WheelLine{get{return line;}}
  int Query(int message){return (int)SendMessage(box.Handle,message,IntPtr.Zero,IntPtr.Zero);}
  public void MeasureLines(){
   if(!box.IsHandleCreated||box.IsDisposed)return;
   int count=Query(0xba),second=box.GetFirstCharIndexFromLine(1);
   int step=second<0?0:box.GetPositionFromCharIndex(second).Y-box.GetPositionFromCharIndex(0).Y;
   line=step>0?step:box.Font.Height;
   int rows=Math.Max(1,box.ClientSize.Height/line);
   SetExtent(Height+Math.Max(0,count-rows)*line);
   ReadPosition();Invalidate();
  }
  public void ReadPosition(){
   if(moving||IsDisposed||!box.IsHandleCreated)return;
   int actual=Query(0xce);
   if(actual!=(int)Math.Round(ScrollOffset/(double)line))ScrollOffset=actual*line;
  }
  protected override void Scrolled(){
   if(moving||!box.IsHandleCreated)return;
   int lines=(int)Math.Round(ScrollOffset/(double)line)-Query(0xce);
   if(lines==0)return;
   moving=true;
   try{SendMessage(box.Handle,0xb6,IntPtr.Zero,(IntPtr)lines);}finally{moving=false;}
  }
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);PaintRail(e.Graphics);}
 }
}
