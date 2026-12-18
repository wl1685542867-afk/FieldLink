package cn.fieldlink.snap;
import android.graphics.*;
import android.view.*;
import android.widget.*;
import java.io.File;
import java.util.*;
import org.json.JSONObject;

final class SheetStatus extends LinearLayout {
 final Main a;
 final File dir;
 final TextView state,count;
 final Indicator indicator;
 final Track track;
 final Map<File,TextView> captions=new HashMap<>();
 SheetProgress model;
 int color;
 boolean active;
 SheetStatus(Main owner,File folder,JSONObject meta,boolean detail){
  super(owner);a=owner;dir=folder;
  setOrientation(VERTICAL);setPadding(a.dp(5),a.dp(3),a.dp(5),a.dp(3));
  LinearLayout line=a.box(true);
  indicator=new Indicator();line.addView(indicator,a.dp(16),a.dp(16));
  state=a.label("",detail?15:13,a.teal);state.setPadding(a.dp(5),0,0,0);
  line.addView(state,new LayoutParams(0,-2,1));
  count=a.label("",detail?14:13,a.muted);count.setPadding(a.dp(3),0,0,0);
  line.addView(count);addView(line,-1,-2);
  track=new Track();LayoutParams lp=new LayoutParams(-1,a.dp(4));lp.topMargin=a.dp(6);addView(track,lp);
  if(detail){
   setBackground(Look.surface(a,a.card,a.edge(),a.radius()));setPadding(a.dp(12),a.dp(11),a.dp(12),a.dp(11));
  }
  update(meta);
 }
 void refresh(){try{update(Sync.meta(dir));}catch(Exception ignored){}}
 void update(JSONObject meta){
  model=new SheetProgress(dir,meta.has("id"),meta.has("rename"));
  File current=Sync.sending;
  active=current!=null&&dir.equals(current.getParentFile())&&!model.complete;
  color=model.complete?a.teal:active?(a.look==2?0xff8bc5ff:0xff2164b4):(a.look==2?0xffffc979:0xff97520b);
  String message=model.label(active,Sync.enabled(a));
  state.setText(message);state.setTextColor(color);count.setText(model.count());
  indicator.invalidate();track.setVisibility(model.total>0&&!model.complete?VISIBLE:GONE);track.invalidate();
  setContentDescription(message+"，"+model.count());
  for(Map.Entry<File,TextView> row:captions.entrySet())caption(row.getKey(),row.getValue());
 }
 void caption(File file,TextView label){
  boolean done=model.sent.contains(file.getName()),now=file.equals(Sync.sending)&&!done;
  label.setText((done?"已上传":now?"上传中":"待上传")+"   ·   点击放大，长按操作");
  label.setTextColor(done?a.teal:now?color:a.muted);
 }
 class Indicator extends View {
  final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
  Indicator(){super(SheetStatus.this.a);}
  protected void onDraw(Canvas c){
   c.save();c.scale(getWidth()/16f,getHeight()/16f);p.setColor(color);p.setStrokeCap(Paint.Cap.ROUND);
   if(model.complete){
    p.setStyle(Paint.Style.FILL);c.drawCircle(8,8,7.6f,p);
    p.setColor(a.look==2?a.bg:Color.WHITE);p.setStrokeWidth(1.8f);
    c.drawLine(4.3f,8,7,10.6f,p);c.drawLine(7,10.6f,11.9f,5.3f,p);
   }else{
    p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.6f);c.drawCircle(8,8,6.7f,p);
    if(active){c.drawLine(8,11,8,5,p);c.drawLine(8,5,5.4f,7.6f,p);c.drawLine(8,5,10.6f,7.6f,p);}
    else{c.drawLine(8,4,8,8,p);c.drawLine(8,8,10.5f,9.7f,p);}
   }
   c.restore();
  }
 }
 class Track extends View {
  final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
  Track(){super(SheetStatus.this.a);}
  protected void onDraw(Canvas c){
   float h=getHeight(),w=getWidth();p.setColor(a.edge());
   c.drawRoundRect(0,0,w,h,h/2,h/2,p);
   if(model.total>0&&!model.sent.isEmpty()){
    p.setColor(color);c.drawRoundRect(0,0,w*model.sent.size()/model.total,h,h/2,h/2,p);
   }
  }
 }
}
