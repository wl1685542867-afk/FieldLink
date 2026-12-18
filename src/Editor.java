package cn.fieldlink.snap;

import android.app.*;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.text.*;
import android.view.*;
import android.widget.*;
import java.util.*;
import static java.lang.Math.*;

final class Editor extends LinearLayout {
 static final int PEN=0,PENCIL=1,NIB=2,HIGHLIGHT=3,BRUSH=4,TEXT=5,ARROW=6,LINE=7,RECT=8,OVAL=9,ERASE=10;
 static final String[] names={"签字笔","铅笔","钢笔","荧光笔","毛笔","文本框","箭头","直线","矩形","椭圆","橡皮"};
 final int[] colors={0xffed3939,0xffff8926,0xffffd128,0xff0cac75,0xff1674ec,0xff824dd9,0xff14181f,0xffffffff};
 final int[] inks={colors[0],0xff535a66,colors[4],colors[2],0xff00887c};
 final float[] weights={2.6f,2,4,15,7,3,3,3,3,3,18};
 final Main a;
 final Bitmap img;
 final float u;
 final Paper paper;
 final Stamp stamp;final TextView wm;
 final View[] tools=new View[11];
 final ArrayList<Item> marks=new ArrayList<>();
 final ArrayDeque<Change> undo=new ArrayDeque<>(),redo=new ArrayDeque<>();
 final View backStep,forward;
 final TextView hint;
 final LinearLayout top,tray;
 int mode=PEN,ink=inks[0];
 final int neutral=0xff283036;
 int dp(int n){return a.dp(n);}
 static float clamp(float n,float hi){return max(0,min(n,hi));}
 GradientDrawable round(int color,int r){
  GradientDrawable g=new GradientDrawable();g.setColor(color);g.setCornerRadius(dp(r));return g;
 }
 void place(LinearLayout bar,View child,int w,int h,int margin){
  LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(w,h,w==0?1:0);
  p.setMargins(dp(margin),0,dp(margin),0);bar.addView(child,p);
 }
 Editor(Main owner,Bitmap source){
  super(owner);a=owner;img=source;u=max(img.getWidth(),img.getHeight())/500f;
  setOrientation(VERTICAL);setGravity(Gravity.CENTER_HORIZONTAL);setBackgroundColor(a.bg);
  top=a.box(true);top.setPadding(dp(10),0,dp(10),0);
  topButton(20,"返回",a::onBackPressed);
  stamp=new Stamp(this);wm=a.label("",14,a.teal);wm.setGravity(Gravity.CENTER);wm.setBackground(round(a.card,22));wm.setOnClickListener(v->stamp.dialog());place(top,wm,dp(70),dp(48),1);
  top.addView(new Space(a),new LayoutParams(0,1,1));
  backStep=topButton(21,"撤销",()->step(false));
  forward=topButton(22,"重做",()->step(true));
  TextView save=a.label("保存",16,Color.WHITE);save.setGravity(Gravity.CENTER);save.setTypeface(Typeface.DEFAULT_BOLD);
  save.setBackground(round(a.action,24));save.setOnClickListener(v->a.savePhoto());place(top,save,dp(58),dp(48),1);
  paper=new Paper();addView(paper,new LayoutParams(-1,0,1));
  hint=a.label("",12,a.muted);hint.setGravity(Gravity.CENTER);hint.setSingleLine();addView(hint,-1,dp(33));
  tray=a.box(false);tray.setBackground(round(a.card,32));tray.setElevation(dp(8));tray.setClipToOutline(true);
  tray.setPadding(dp(9),0,dp(9),dp(4));LayoutParams lp=new LayoutParams(-1,dp(140));lp.setMargins(dp(10),0,dp(10),dp(1));addView(tray,lp);
  LinearLayout pens=a.box(true);tray.addView(pens,new LayoutParams(-1,0,1));
  for(int i=0;i<5;i++)addTool(pens,i);
  Glyph wheel=new Glyph(23);wheel.setContentDescription("颜色");wheel.setOnClickListener(v->pickColor());place(pens,wheel,0,-1,0);
  Glyph width=new Glyph(24);width.setContentDescription("笔触粗细");width.setOnClickListener(v->pickWidth());place(pens,width,0,-1,0);
  View divider=new View(a);divider.setBackgroundColor(0xffedf0f1);tray.addView(divider,-1,dp(1));
  LinearLayout shapes=a.box(true);tray.addView(shapes,-1,dp(58));
  for(int i=TEXT;i<=ERASE;i++)addTool(shapes,i);addView(top,-1,dp(62));
  refresh();
 }
 protected void onMeasure(int w,int h){
  boolean small=MeasureSpec.getSize(h)<dp(485);
  top.getLayoutParams().height=dp(small?49:68);hint.setVisibility(small?GONE:VISIBLE);
  tray.getLayoutParams().height=dp(small?112:140);
  ((LayoutParams)tray.getLayoutParams()).width=min(dp(540),MeasureSpec.getSize(w)-dp(20));
  super.onMeasure(w,h);
 }
 View topButton(int kind,String desc,Runnable action){
  Glyph b=new Glyph(kind);b.setBackground(round(a.card,25));b.setElevation(dp(3));b.setContentDescription(desc);
  b.setOnClickListener(v->action.run());place(top,b,dp(42),dp(48),1);return b;
 }
 void addTool(LinearLayout bar,int k){
  Glyph b=new Glyph(k);b.setContentDescription(names[k]);tools[k]=b;place(bar,b,0,-1,0);
  b.setOnClickListener(v->{
   boolean repeat=mode==k;mode=k;if(k<5)ink=inks[k];refresh();
   if(k==TEXT)textDialog(null,img.getWidth()/2f,img.getHeight()/2f);
   else if(repeat)pickWidth();
  });
 }
 void refresh(){
  wm.setText(stamp.enabled?"水印·开":"水印·关");
  backStep.setEnabled(!undo.isEmpty());forward.setEnabled(!redo.isEmpty());
  backStep.setAlpha(undo.isEmpty()?.33f:1);forward.setAlpha(redo.isEmpty()?.33f:1);
  for(int i=0;i<tools.length;i++){tools[i].setSelected(mode==i);tools[i].invalidate();}
  LinearLayout pens=(LinearLayout)tray.getChildAt(0);pens.getChildAt(5).invalidate();pens.getChildAt(6).invalidate();
  hint.setText(names[mode]+"   ·   "+(mode==TEXT?"点文字编辑，拖动可移动":mode==ERASE?"擦除本次绘制的笔迹":mode<5?"再点调粗细，双指缩放":"拖动绘制，双指缩放"));
  paper.invalidate();
 }
 void pickColor(){
  LinearLayout list=a.box(false);list.setPadding(dp(15),dp(12),dp(15),dp(16));
  AlertDialog d=new AlertDialog.Builder(a).setTitle("标注颜色").setView(list).create();
  for(int i=0;i<colors.length;i+=4){
   LinearLayout row=a.box(true);list.addView(row,-1,dp(56));
   for(int j=i;j<i+4;j++){
    int col=colors[j];TextView sw=a.label(col==ink?"✓":"",19,contrast(col));sw.setGravity(Gravity.CENTER);
    GradientDrawable g=round(col,14);g.setStroke(dp(1),0x20000000);sw.setBackground(g);
    sw.setOnClickListener(v->{ink=col;if(mode<5)inks[mode]=ink;refresh();d.dismiss();});place(row,sw,0,dp(44),5);
   }
  }d.show();
 }
 void pickWidth(){
  if(mode==TEXT){a.msg("点选照片上的文本框可调整字号");return;}
  LinearLayout l=a.box(false);l.setPadding(dp(20),dp(12),dp(20),dp(15));
  SeekBar s=new SeekBar(a);s.setMax(mode==ERASE||mode==HIGHLIGHT?70:32);s.setProgress(Math.round(weights[mode]*2)-1);
  View sample=new View(a){protected void onDraw(Canvas c){Paint p=new Paint(3);p.setColor(mode==ERASE?neutral:ink);p.setStrokeWidth((s.getProgress()+1)*getResources().getDisplayMetrics().density/2);p.setStrokeCap(Paint.Cap.ROUND);c.drawLine(dp(28),getHeight()/2,getWidth()-dp(28),getHeight()/2,p);}};
  sample.setBackgroundColor(0xffe6eaed);l.addView(sample,-1,dp(55));l.addView(s,-1,dp(58));
  s.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
   public void onProgressChanged(SeekBar b,int n,boolean user){sample.invalidate();}
   public void onStartTrackingTouch(SeekBar b){} public void onStopTrackingTouch(SeekBar b){}
  });
  new AlertDialog.Builder(a).setTitle(names[mode]+"粗细").setView(l).setNegativeButton("取消",null).setPositiveButton("确定",(d,i)->{weights[mode]=(s.getProgress()+1)/2f;refresh();}).show();
 }
 int contrast(int c){return Color.red(c)*299+Color.green(c)*587+Color.blue(c)*114>152000?Color.BLACK:Color.WHITE;}
 class Item {
  int type=mode,color=ink,style=0;float width=weights[mode]*u,x,y,size=18;
  Path path=new Path();RectF bounds=new RectF();String text;StaticLayout layout;
  Item(){}
  Item(Item m){type=m.type;color=m.color;text=m.text;style=m.style;size=m.size;x=m.x;y=m.y;layout=m.layout;bounds.set(m.bounds);}
  void at(float left,float top){x=clamp(left,img.getWidth()-bounds.width());y=clamp(top,img.getHeight()-bounds.height());bounds.offsetTo(x,y);}
  void format(){
   float sizePx=size*u;
   do{
    TextPaint p=new TextPaint(3);p.setTextSize(sizePx);p.setTypeface(Typeface.DEFAULT_BOLD);p.setColor(style==0?contrast(color):style==1&&color==Color.WHITE?0xff233235:color);
    if(style==2)p.setShadowLayer(2*u,0,u,contrast(color));
    int maxW=max(1,(int)(img.getWidth()*.88f-16*u));
    int w=min(maxW,max(1,(int)ceil(Layout.getDesiredWidth(text,p))+1));
    layout=StaticLayout.Builder.obtain(text,0,text.length(),p,w).setIncludePad(false).build();
    sizePx*=.87f;
   }while(layout.getHeight()+10*u>img.getHeight()&&sizePx>1);
   bounds.set(0,0,layout.getWidth()+16*u,layout.getHeight()+10*u);
  }
  void draw(Canvas c){
   Paint p=new Paint(3);p.setColor(color);
   if(type==TEXT){
    c.save();c.translate(x,y);
    if(style!=2){
     p.setColor(style==0?color:0xf5ffffff);c.drawRoundRect(0,0,bounds.width(),bounds.height(),5*u,5*u,p);
     if(style==1){p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.5f*u);p.setColor(color==Color.WHITE?0xff233235:color);c.drawRoundRect(0,0,bounds.width(),bounds.height(),5*u,5*u,p);}
    }
    c.translate(8*u,5*u);layout.draw(c);c.restore();return;
   }
   p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(width);p.setStrokeJoin(Paint.Join.ROUND);p.setStrokeCap(Paint.Cap.ROUND);
   if(type==ERASE)p.setXfermode(new PorterDuffXfermode(PorterDuff.Mode.CLEAR));
   if(type==HIGHLIGHT){p.setAlpha(105);p.setStrokeCap(Paint.Cap.SQUARE);}
   if(type==PENCIL){p.setAlpha(166);p.setPathEffect(new CornerPathEffect(width));}
   if(type==NIB||type==BRUSH)p.setStyle(Paint.Style.FILL);
   c.drawPath(path,p);
  }
 }
 class Change{
  Item before,after;int index;
  Change(Item from,Item to){before=from;after=to;index=from==null?marks.size():marks.indexOf(from);}
  void apply(boolean reverse){
   Item remove=reverse?after:before,add=reverse?before:after;
   if(remove!=null)marks.remove(index);if(add!=null)marks.add(index,add);
  }
 }
 void commit(Item from,Item to){Change op=new Change(from,to);op.apply(false);undo.push(op);redo.clear();refresh();}
 void step(boolean next){
  ArrayDeque<Change> source=next?redo:undo;if(source.isEmpty())return;
  Change op=source.pop();op.apply(!next);(next?undo:redo).push(op);refresh();
 }

 void textDialog(Item old,float x,float y){
  LinearLayout l=a.box(false);l.setPadding(dp(16),dp(8),dp(16),0);
  EditText e=a.input("输入文字，可换行",240);e.setMaxLines(4);e.setMinLines(2);e.setGravity(Gravity.TOP);
  Item draft=old==null?new Item():new Item(old);draft.type=TEXT;
  if(old!=null){e.setText(old.text);e.setSelection(e.length());}
  l.addView(e,-1,-2);
  LinearLayout row=a.box(true);
  TextView size=a.label("字号 "+(int)draft.size,14,neutral);row.addView(size,dp(80),-2);
  SeekBar s=new SeekBar(a);s.setMax(28);s.setProgress((int)draft.size-10);place(row,s,0,dp(44),0);l.addView(row);
  s.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
   public void onProgressChanged(SeekBar b,int n,boolean user){size.setText("字号 "+(10+n));}
   public void onStartTrackingTouch(SeekBar b){} public void onStopTrackingTouch(SeekBar b){}
  });
  Spinner style=new Spinner(a);style.setAdapter(new ArrayAdapter<String>(a,android.R.layout.simple_spinner_dropdown_item,new String[]{"彩色底框","白底描边","纯文字"}));style.setSelection(draft.style);l.addView(style,-1,dp(45));
  LinearLayout palette=a.box(true);l.addView(palette,-1,dp(45));
  for(int col:colors){
   TextView dot=a.label("",13,contrast(col));dot.setGravity(Gravity.CENTER);GradientDrawable g=round(col,9);g.setStroke(1,0x33000000);dot.setBackground(g);
   dot.setTag(col);dot.setText(col==draft.color?"✓":"");dot.setOnClickListener(v->{draft.color=col;for(int i=0;i<palette.getChildCount();i++)((TextView)palette.getChildAt(i)).setText(palette.getChildAt(i)==v?"✓":"");});
   place(palette,dot,0,dp(28),2);
  }
  ScrollView wrap=new ScrollView(a);wrap.addView(l);
  AlertDialog.Builder builder=new AlertDialog.Builder(a).setTitle(old==null?"添加文本框":"编辑文本框").setView(wrap).setNegativeButton("取消",null).setPositiveButton("确定",null);
  if(old!=null)builder.setNeutralButton("删除",(d,i)->commit(old,null));
  AlertDialog d=builder.show();
  d.getButton(-1).setOnClickListener(v->{
   draft.text=e.getText().toString().trim();if(draft.text.isEmpty()){e.setError("请输入文字");return;}
   draft.size=10+s.getProgress();draft.style=style.getSelectedItemPosition();draft.format();
   if(old==null)draft.at(x-draft.bounds.width()/2,y-draft.bounds.height()/2);else draft.at(x,y);
   commit(old,draft);d.dismiss();
  });
 }
 void paintMarks(Canvas c){
  boolean erase=paper.active!=null&&paper.active.type==ERASE;for(Item m:marks)if(m.type==ERASE)erase=true;
  int layer=erase?c.saveLayer(0,0,img.getWidth(),img.getHeight(),null):c.save();
  for(Item m:marks)if(m.type!=TEXT)m.draw(c);
  if(paper.active!=null)paper.active.draw(c);
  c.restoreToCount(layer);
  for(Item m:marks)if(m.type==TEXT)(m==paper.moving?paper.preview:m).draw(c);
  stamp.draw(c);
 }
 class Paper extends View{
  float scale,dx,dy,zoom=1,panX,panY,span,focusX,focusY,startX,startY,lx,ly,lastRadius;
  boolean multi,dragged,dragStamp;
  float stampX,stampY;
  Item active,moving,preview;
  Paper(){super(a);setContentDescription("照片标注画布");}
  void layoutImage(){
   scale=min(getWidth()/(float)img.getWidth(),getHeight()/(float)img.getHeight())*zoom;
   float w=img.getWidth()*scale,h=img.getHeight()*scale;
   float mx=max(0,(w-getWidth())/2),my=max(0,(h-getHeight())/2);
   panX=max(-mx,min(mx,panX));panY=max(-my,min(my,panY));
   dx=(getWidth()-w)/2+panX;dy=(getHeight()-h)/2+panY;
  }
  protected void onDraw(Canvas c){
   layoutImage();c.save();c.translate(dx,dy);c.scale(scale,scale);c.clipRect(0,0,img.getWidth(),img.getHeight());
   c.drawBitmap(img,0,0,new Paint(3));paintMarks(c);c.restore();
  }
  void cancelStroke(){active=moving=preview=null;dragStamp=false;invalidate();}
  public boolean onTouchEvent(MotionEvent e){
   int act=e.getActionMasked();layoutImage();
   if(act==MotionEvent.ACTION_CANCEL){cancelStroke();return true;}
   if(act==MotionEvent.ACTION_DOWN)multi=false;
   if(e.getPointerCount()>1){
    cancelStroke();
    float fx=(e.getX(0)+e.getX(1))/2,fy=(e.getY(0)+e.getY(1))/2;
    float d=max(1,(float)hypot(e.getX(0)-e.getX(1),e.getY(0)-e.getY(1)));
    if(multi&&act==MotionEvent.ACTION_MOVE){
     float z=max(1,min(6,zoom*d/span));
     panX=fx-getWidth()/2f-(focusX-getWidth()/2f-panX)*z/zoom;
     panY=fy-getHeight()/2f-(focusY-getHeight()/2f-panY)*z/zoom;zoom=z;
    }
    multi=true;focusX=fx;focusY=fy;span=d;return true;
   }
   if(multi||scale<=0)return true;
   float x=(e.getX()-dx)/scale,y=(e.getY()-dy)/scale;
   if(act==MotionEvent.ACTION_DOWN){
    cancelStroke();dragged=false;
    if(x<0||y<0||x>img.getWidth()||y>img.getHeight())return true;
    lx=startX=x;ly=startY=y;
    if(stamp.hit(x,y)){dragStamp=true;stampX=stamp.box.left;stampY=stamp.box.top;return true;}
    for(int i=marks.size()-1;i>=0;i--){
     Item m=marks.get(i);if(m.type==TEXT&&m.bounds.contains(x,y)){moving=m;preview=new Item(m);return true;}
    }
    if(mode==TEXT){textDialog(null,x,y);return true;}
    active=new Item();active.path.moveTo(x,y);lastRadius=active.width*.25f;
    if(mode==BRUSH||mode==NIB)active.path.addCircle(x,y,lastRadius,Path.Direction.CW);
    else active.path.rLineTo(.01f,.01f);
   }else{
    x=clamp(x,img.getWidth());y=clamp(y,img.getHeight());
    if(hypot(x-startX,y-startY)*scale>dp(4))dragged=true;
    if(dragStamp){
     if(dragged)stamp.move(stampX+x-startX,stampY+y-startY);
     if(act==MotionEvent.ACTION_UP){dragStamp=false;if(dragged)stamp.store();else stamp.dialog();}
    }else if(moving!=null){
     if(dragged)preview.at(moving.x+x-startX,moving.y+y-startY);
     if(act==MotionEvent.ACTION_UP){
      if(dragged)commit(moving,preview);else textDialog(moving,moving.x,moving.y);
      moving=preview=null;
     }
    }else if(active!=null){
     for(int j=0;j<e.getHistorySize();j++)stroke(clamp((e.getHistoricalX(j)-dx)/scale,img.getWidth()),clamp((e.getHistoricalY(j)-dy)/scale,img.getHeight()));
     stroke(x,y);
     if(act==MotionEvent.ACTION_UP){
      if(mode==PEN||mode==HIGHLIGHT||mode==ERASE)active.path.lineTo(x,y);
      if(mode<5||mode==ERASE||dragged)commit(null,active);active=null;
     }
    }
   }
   invalidate();return true;
  }
  void stroke(float x,float y){
   Path p=active.path;float w=active.width;
   if(mode>=ARROW&&mode<=OVAL){
    p.rewind();RectF r=new RectF(startX,startY,x,y);r.sort();
    if(mode==RECT)p.addRect(r,Path.Direction.CW);
    else if(mode==OVAL)p.addOval(r,Path.Direction.CW);
    else{
     p.moveTo(startX,startY);p.lineTo(x,y);
     if(mode==ARROW){
      float vx=x-startX,vy=y-startY,k=min(.37f,(12*u+2*w)/max(1f,(float)hypot(vx,vy)));
      p.lineTo(x-k*(vx+.48f*vy),y-k*(vy-.48f*vx));p.moveTo(x,y);p.lineTo(x-k*(vx-.48f*vy),y-k*(vy+.48f*vx));
     }
    }
   }else if(mode==NIB||mode==BRUSH){
    float len=(float)hypot(x-lx,y-ly);if(len<.01f)return;
    float radius=mode==NIB?w*(.12f+.54f*abs((x-lx+y-ly)/len*.707f)):lastRadius*.6f+w*(.05f+.28f/(1+len/(6*u)));
    float nx=(y-ly)/len,ny=(lx-x)/len;
    p.moveTo(lx+nx*lastRadius,ly+ny*lastRadius);p.lineTo(x+nx*radius,y+ny*radius);
    p.lineTo(x-nx*radius,y-ny*radius);p.lineTo(lx-nx*lastRadius,ly-ny*lastRadius);p.close();
    p.addCircle(x,y,radius,Path.Direction.CW);lastRadius=radius;
   }else if(mode==PENCIL)p.lineTo(x,y);
   else p.quadTo(lx,ly,(lx+x)/2,(ly+y)/2);
   lx=x;ly=y;
  }
 }

 class Glyph extends View{
  int k;Paint p=new Paint(3);
  Glyph(int type){super(a);k=type;setFocusable(true);}
  void shape(Canvas c,int color,float...pts){
   Path q=new Path();q.moveTo(pts[0],pts[1]);for(int i=2;i<pts.length;i+=2)q.lineTo(pts[i],pts[i+1]);
   p.setColor(color);c.drawPath(q,p);
  }
  void pen(Canvas c){
   float scale=min(getWidth()/37f,getHeight()/74f);c.translate(getWidth()/2f,getHeight());c.scale(scale,scale);c.translate(0,mode==k?-70:-58);
   int col=inks[k];p.setColor(col);
   if(k==0){shape(c,0xff9ba0a5,-7,32,-1,4,1,4,7,32);shape(c,0xffd5d8dc,-5,32,-1,7,2,32);c.drawCircle(0,4,1.6f,paint(col));}
   if(k==1){shape(c,0xffeed8b6,0,3,-10,32,10,32);shape(c,col,0,1,-4,14,0,16,4,14);}
   if(k==2){shape(c,0xff828990,0,2,-10,20,-6,32,6,32,10,20);shape(c,0xffd9dbdf,0,2,-8,20,-4,32,0,32);c.drawCircle(0,20,2,paint(col));c.drawRect(-.55f,2,.55f,20,p);}
   if(k==3){shape(c,col,-7,9,7,3,7,18,-7,18);shape(c,0xffd7d9db,-8,16,8,16,11,32,-11,32);}
   if(k==4){Path q=new Path();q.moveTo(1,2);q.cubicTo(-3,10,-9,16,-6,32);q.lineTo(7,32);q.quadTo(7,14,1,2);c.drawPath(q,paint(col));}
   p.setShader(new LinearGradient(-11,0,11,0,new int[]{0xffc2c7cc,0xfff7f8fc,0xffffffff,0xffd1d5d8},null,Shader.TileMode.CLAMP));
   c.drawRoundRect(-11,31,11,83,3,3,p);p.setShader(null);c.drawRoundRect(-3,39,3,55,3,3,paint(col));
   if(mode==k)c.drawRoundRect(-11,61,11,66,1,1,paint(a.teal));
  }
  Paint paint(int col){p.setColor(col);return p;}
  protected void onDraw(Canvas c){
   p.reset();p.setAntiAlias(true);
   if(k<5){pen(c);return;}
   float s=min(getWidth(),getHeight())/44f;
   if(k>=TEXT&&k<=ERASE&&k==mode)c.drawRoundRect(2,dp(3),getWidth()-2,getHeight()-dp(2),dp(12),dp(12),paint(a.look==2?0xff2b5140:0xffe0f3ee));
   int color=k==mode?a.teal:a.ink;
   c.translate(getWidth()/2f,k<=ERASE?getHeight()*.34f:getHeight()/2f);
   if(k<=ERASE){
    p.setTextAlign(Paint.Align.CENTER);p.setTextSize(dp(getWidth()<dp(42)?10:12));c.drawText(names[k],0,getHeight()*.52f,paint(color));
   }
   if(k>19)s=min(s,dp(1)*1f);
   c.scale(s,s);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(2);p.setStrokeJoin(Paint.Join.ROUND);p.setStrokeCap(Paint.Cap.ROUND);p.setColor(color);
   switch(k){
    case TEXT:c.drawRoundRect(-11,-9,11,9,2,2,p);shape(c,color,-5,-3,-5,-5,5,-5,5,-3);c.drawLine(0,-5,0,5,p);c.drawLine(-2,5,2,5,p);break;
    case ARROW:shape(c,color,-2,-8,8,-8,8,2);
    case LINE:c.drawLine(-8,8,8,-8,p);break;
    case RECT:c.drawRect(-10,-7,10,7,p);break;
    case OVAL:c.drawOval(-10,-8,10,8,p);break;
    case ERASE:shape(c,color,-11,3,2,-10,10,-2,-1,9,-5,9,-11,3);c.drawLine(-6,-2,2,6,p);c.drawLine(-3,9,10,9,p);break;
    case 20:shape(c,color,-2,-8,-10,0,-2,8);c.drawLine(-10,0,10,0,p);break;
    case 21:case 22:
     if(k==22)c.scale(-1,1);shape(c,color,-4,-10,-10,-4,-4,2);
     Path q=new Path();q.moveTo(-10,-4);q.lineTo(1,-4);q.quadTo(9,-4,9,5);q.lineTo(9,9);c.drawPath(q,p);break;
    case 23:p.setShader(new SweepGradient(0,0,new int[]{0xffff4545,0xffba46f6,0xff3086fc,0xff10c190,0xffffdf47,0xffff4545},null));p.setStrokeWidth(3);c.drawCircle(0,0,14,p);p.setShader(null);p.setStyle(Paint.Style.FILL);c.drawCircle(0,0,10,paint(ink));break;
    case 24:for(int j=-1;j<=1;j++){p.setStrokeWidth(3+1.8f*j);c.drawLine(-10,8*j,10,8*j,p);}break;
   }
  }
 }
}




