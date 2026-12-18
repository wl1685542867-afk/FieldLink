package cn.fieldlink.snap;
import android.app.*;
import android.graphics.*;
import android.view.*;
import android.widget.*;
import java.io.*;

final class PhotoView extends View {
 final Main a;final File file;final Dialog dialog;
 final Bitmap image;
 final ScaleGestureDetector pinch;
 final GestureDetector tap;
 final Paint paint=new Paint(3);
 float zoom=1,x,y;boolean multi;
 PhotoView(Main owner,File src,Dialog d)throws Exception{
  super(owner);a=owner;file=src;dialog=d;image=a.decode(src,3200);
  setBackgroundColor(0xff0c1014);
  pinch=new ScaleGestureDetector(a,new ScaleGestureDetector.SimpleOnScaleGestureListener(){
   public boolean onScale(ScaleGestureDetector detector){
    scale(detector.getFocusX(),detector.getFocusY(),zoom*detector.getScaleFactor());return true;
   }
  });
  tap=new GestureDetector(a,new GestureDetector.SimpleOnGestureListener(){
   public boolean onDown(MotionEvent e){return true;}
   public boolean onDoubleTap(MotionEvent e){scale(e.getX(),e.getY(),zoom>1.05f?1:2.5f);return true;}
   public boolean onScroll(MotionEvent e,MotionEvent end,float dx,float dy){
    if(!multi){x-=dx;y-=dy;limit();}return true;
   }
   public void onLongPress(MotionEvent e){if(!multi)actions(a,file,dialog);}
  });
 }
 float fit(){return Math.min(getWidth()/(float)image.getWidth(),getHeight()/(float)image.getHeight());}
 void scale(float fx,float fy,float next){
  next=Math.max(1,Math.min(10,next));float k=next/zoom;
  x=k*x+(fx-getWidth()/2f)*(1-k);y=k*y+(fy-getHeight()/2f)*(1-k);zoom=next;limit();
 }
 void limit(){
  float s=fit()*zoom;
  float w=Math.max(0,(image.getWidth()*s-getWidth())/2),h=Math.max(0,(image.getHeight()*s-getHeight())/2);
  x=Math.min(w,Math.max(-w,x));y=Math.min(h,Math.max(-h,y));invalidate();
 }
 protected void onSizeChanged(int w,int h,int ow,int oh){limit();}
 protected void onDraw(Canvas c){
  float s=fit()*zoom;c.save();c.translate(getWidth()/2f+x,getHeight()/2f+y);
  c.scale(s,s);c.drawBitmap(image,-image.getWidth()/2f,-image.getHeight()/2f,paint);c.restore();
 }
 public boolean onTouchEvent(MotionEvent e){
  if(e.getActionMasked()==MotionEvent.ACTION_DOWN)multi=false;
  if(e.getPointerCount()>1)multi=true;
  pinch.onTouchEvent(e);tap.onTouchEvent(e);return true;
 }
 static void show(Main a,File src){
  try{
   Dialog d=new Dialog(a,android.R.style.Theme_Material_NoActionBar_Fullscreen);
   FrameLayout frame=new FrameLayout(a);
   PhotoView view=new PhotoView(a,src,d);frame.addView(view,-1,-1);
   LinearLayout tools=a.box(true);tools.setPadding(a.dp(10),0,a.dp(10),0);tools.setBackgroundColor(0xba11151a);
   TextView close=a.label("‹  返回",17,Color.WHITE);close.setOnClickListener(v->d.dismiss());tools.addView(close,a.dp(82),-2);
   TextView title=a.label("照片预览",16,Color.WHITE);title.setGravity(Gravity.CENTER);tools.addView(title,new LinearLayout.LayoutParams(0,-2,1));
   TextView more=a.label("•••",20,Color.WHITE);more.setGravity(Gravity.CENTER);more.setContentDescription("照片操作");
   more.setOnClickListener(v->actions(a,src,d));tools.addView(more,a.dp(82),-1);
   frame.addView(tools,new FrameLayout.LayoutParams(-1,a.dp(54),Gravity.TOP));
   TextView help=a.label("双击或双指缩放   ·   长按操作",14,0xffcad3d8);help.setGravity(Gravity.CENTER);help.setBackgroundColor(0x9c11151a);
   frame.addView(help,new FrameLayout.LayoutParams(-1,a.dp(46),Gravity.BOTTOM));
   help.postDelayed(()->help.setVisibility(GONE),2800);
   d.setContentView(frame);d.show();
  }catch(Exception e){a.msg("无法打开图片");}
 }
 static void actions(Main a,File src,Dialog viewer){
  AlertDialog menu=new AlertDialog.Builder(a).setItems(new String[]{"添加标注","复制","删除"},(d,index)->{
   if(index==0){if(viewer!=null)viewer.dismiss();a.edit(src);}
   else if(index==1)ClipPhoto.copy(a,src);
   else new AlertDialog.Builder(a).setTitle("删除这张照片？").setMessage("从手机单据移除，未上传的照片将丢失。电脑归档和已导出的副本会保留。")
    .setPositiveButton("删除",(confirm,i)->{
     synchronized(Sync.class){
      if(!src.delete()){a.msg("无法删除照片");return;}
      String id=src.getName().split("\\.")[0];
      for(String ext:new String[]{".ok",".base",".stamp",".rev"})new File(src.getParentFile(),id+ext).delete();
     }
     if(viewer!=null)viewer.dismiss();a.render();a.msg("已从单据删除");
    }).setNegativeButton("取消",null).show();
  }).setNegativeButton("取消",null).create();
  menu.show();
 }
}
