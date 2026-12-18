package cn.fieldlink.snap;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.view.*;
import android.widget.*;

final class SideMenu extends FrameLayout {
 final Main a;
 final View shade;
 final ScrollView panel;
 final LinearLayout list,settings;
 final TextView status;
 final View gear;
 final Switch automatic;
 boolean open,tracking,eaten;
 float x0,y0; FrameLayout target;
 int dp(int v){return a.dp(v);}
 String appVersion(){try{return "v"+a.getPackageManager().getPackageInfo(a.getPackageName(),0).versionName;}catch(Exception ignored){return "";}}
 SideMenu(Main owner){
  super(owner);a=owner;addView(a.page,new LayoutParams(-1,-1));
  shade=new View(a);shade.setBackgroundColor(0x80081719);shade.setOnClickListener(v->close());
  addView(shade,new LayoutParams(-1,-1));
  panel=new ScrollView(a);panel.setBackgroundColor(a.card);panel.setElevation(dp(9));
  panel.setClickable(true);panel.setFillViewport(true);
  addView(panel,new LayoutParams(1,-1,Gravity.LEFT));
  list=a.box(false);list.setGravity(Gravity.TOP);panel.addView(list);
  list.addView(a.look==3?new Cover():Look.header(a,a.look,"随拍单", appVersion()+"  ·  "+Look.names[a.look],true),-1,dp(130));
  LinearLayout nav=a.box(false);nav.setPadding(dp(12),dp(14),dp(12),dp(12));list.addView(nav);
  nav.addView(row(1,"单据首页",()->{close();if(a.dir!=null){a.dir=null;a.scroll=null;a.render();}}));
  nav.addView(row(14,"回收站",()->{close();a.recycle();}));
  Space gap=new Space(a);nav.addView(gap,-1,dp(6));
  settings=a.box(false);
  gear=row(2,"设置",()->expand(settings.getVisibility()!=VISIBLE));nav.addView(gear);
  nav.addView(settings);
  settings.addView(row(3,"配对电脑",()->{close();a.dialog(true);}));
  automatic=new Switch(a);automatic.setText("自动同步");automatic.setTextColor(a.ink);automatic.setTextSize(16);
  automatic.setPadding(dp(30),0,dp(16),0);automatic.setChecked(Sync.enabled(a));
  automatic.setOnCheckedChangeListener((v,on)->{Sync.setEnabled(a,on);a.refreshProgress(true);a.msg(on?"已开启自动同步":"已暂停自动同步，待传内容已保留");});
  settings.addView(automatic,-1,dp(54));
  settings.addView(row(4,"立即同步",()->{Sync.manual(a);a.msg("已请求同步");}));
  settings.addView(row(8,"默认保存位置",()->{close();PhotoFolder.dialog(a);}));
  settings.addView(row(15,"天气城市",()->{close();Weather.setup(a);}));
  settings.addView(row(9,"主题风格",()->{close();Look.choose(a);}));
  Switch updates=new Switch(a);updates.setText("自动检查更新");updates.setTextColor(a.ink);updates.setTextSize(16);
  updates.setPadding(dp(30),0,dp(16),0);updates.setChecked(Sync.prefs(a).getBoolean("autoUpdate",true));
  updates.setOnCheckedChangeListener((v,on)->Sync.prefs(a).edit().putBoolean("autoUpdate",on).apply());
  settings.addView(updates,-1,dp(54));
  settings.addView(row(5,"检查更新",()->{close();Updater.check(a);}));
  View rule=new View(a);rule.setBackgroundColor(0xffe3eeeb);
  LinearLayout.LayoutParams rp=new LinearLayout.LayoutParams(-1,dp(1));rp.setMargins(dp(14),dp(12),dp(14),dp(10));settings.addView(rule,rp);
  status=a.label("",13,a.muted);status.setPadding(dp(16),dp(6),dp(12),dp(6));settings.addView(status);
  expand(true);shade.setVisibility(GONE);panel.setVisibility(GONE);
 }
 void expand(boolean yes){
  settings.setVisibility(yes?VISIBLE:GONE);
  gear.setContentDescription(yes?"设置，已展开":"设置，已收起");
  ((LinearLayout)gear).getChildAt(2).setRotation(yes?180:0);
 }
 LinearLayout row(int kind,String title,Runnable action){
  LinearLayout r=a.box(true);int color=kind==1?a.teal:a.ink;
  r.setPadding(dp(kind>2?30:14),0,dp(14),0);r.setMinimumHeight(dp(54));
  if(kind==1){GradientDrawable g=new GradientDrawable();g.setColor(a.look==2?0xff284c3e:0xffe1f3ee);g.setCornerRadius(dp(10));r.setBackground(g);}
  else{android.util.TypedValue val=new android.util.TypedValue();a.getTheme().resolveAttribute(android.R.attr.selectableItemBackground,val,true);r.setBackgroundResource(val.resourceId);}
  r.addView(new Symbol(kind,color),dp(23),dp(23));
  TextView t=a.label(title,kind>2?16:17,color);t.setPadding(dp(17),0,0,0);
  if(kind<3)t.setTypeface(Typeface.DEFAULT_BOLD);
  r.addView(t,new LinearLayout.LayoutParams(0,-2,1));
  if(kind==2)r.addView(new Symbol(6,a.muted),dp(19),dp(19));
  r.setOnClickListener(v->action.run());r.setFocusable(true);return r;
 }
 View toggle(){
  Symbol b=new Symbol(0,a.look==3?a.teal:Look.text(a.look));b.setContentDescription("打开菜单");b.setFocusable(true);
  b.setOnClickListener(v->showMenu());return b;
 }
 void showMenu(){
  if(open||a.board!=null)return;
  a.reveal(null);open=true;expand(true);status.setText(Sync.summary(a));panel.scrollTo(0,0);
  a.page.setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS);
  panel.animate().cancel();shade.animate().cancel();
  panel.setVisibility(VISIBLE);shade.setVisibility(VISIBLE);
  panel.setTranslationX(-panel.getLayoutParams().width);shade.setAlpha(0);
  panel.animate().translationX(0).setDuration(210).start();shade.animate().alpha(1).setDuration(190).start();
 }
 void close(){
  if(!open)return;open=false;
  a.page.setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_AUTO);
  panel.animate().translationX(-panel.getWidth()).setDuration(165).withEndAction(()->{if(!open)panel.setVisibility(GONE);}).start();
  shade.animate().alpha(0).setDuration(165).withEndAction(()->{if(!open)shade.setVisibility(GONE);}).start();
 }
 protected void onMeasure(int w,int h){
  panel.getLayoutParams().width=Math.min(dp(350),Math.round(MeasureSpec.getSize(w)*.77f));
  super.onMeasure(w,h);
 }
 public boolean dispatchTouchEvent(MotionEvent e){
  int action=e.getActionMasked();
  if(action==MotionEvent.ACTION_DOWN){
   x0=e.getX();y0=e.getY();target=open?null:a.hit(e.getRawX(),e.getRawY());tracking=a.board==null;eaten=false;
   if(open){Rect r=new Rect();if(automatic.getGlobalVisibleRect(r)&&r.contains((int)e.getRawX(),(int)e.getRawY()))tracking=false;}
  }
  if(eaten)return true;
  if(e.getPointerCount()>1)tracking=false;
  if(tracking&&action==MotionEvent.ACTION_MOVE){
   float dx=e.getX()-x0,dy=e.getY()-y0;
   if(Math.abs(dy)>dp(15)&&Math.abs(dy)>Math.abs(dx))tracking=false;
   else if(Math.abs(dx)>dp(44)&&Math.abs(dx)>1.7f*Math.abs(dy)&&(open?dx<0:dx<0?target!=null||a.exposed!=null:a.exposed!=null||x0<=dp(24))){
    MotionEvent cancel=MotionEvent.obtain(e);cancel.setAction(MotionEvent.ACTION_CANCEL);super.dispatchTouchEvent(cancel);cancel.recycle();
    eaten=true;if(open)close();else if(dx<0&&target!=null)a.reveal(target);else if(a.exposed!=null)a.reveal(null);else showMenu();return true;
   }
  }
  return super.dispatchTouchEvent(e);
 }
 class Cover extends View{
  final Paint p=new Paint(3);String version="";
  Cover(){super(a);try{version="v"+a.getPackageManager().getPackageInfo(a.getPackageName(),0).versionName;}catch(Exception ignored){}setContentDescription("随拍单 "+version);}
  protected void onDraw(Canvas c){Look.landscape(c,getWidth(),getHeight());   float s=getResources().getDisplayMetrics().density;
   c.drawBitmap(logo,null,new Rect(dp(20),dp(24),dp(70),dp(74)),p);
   p.setColor(Color.WHITE);p.setTypeface(Typeface.DEFAULT_BOLD);p.setTextSize(22*s);c.drawText("随拍单",dp(22),dp(114),p);
   p.setTypeface(Typeface.DEFAULT);p.setTextSize(13*s);c.drawText(version,dp(98),dp(113),p);
  }
  final Bitmap logo=makeLogo();
  Bitmap makeLogo(){Bitmap b=Bitmap.createBitmap(dp(50),dp(50),Bitmap.Config.ARGB_8888);android.graphics.drawable.Drawable d=a.getApplicationInfo().loadIcon(a.getPackageManager());d.setBounds(0,0,b.getWidth(),b.getHeight());d.draw(new Canvas(b));return b;}
 }
 class Symbol extends View{
  int kind;Paint p=new Paint(3);
  Symbol(int k,int color){super(a);kind=k;p.setColor(color);p.setStyle(Paint.Style.STROKE);p.setStrokeCap(Paint.Cap.ROUND);p.setStrokeJoin(Paint.Join.ROUND);p.setStrokeWidth(1.9f);}
  void line(Canvas c,float... points){Path path=new Path();path.moveTo(points[0],points[1]);for(int i=2;i<points.length;i+=2)path.lineTo(points[i],points[i+1]);c.drawPath(path,p);}
  protected void onDraw(Canvas c){
   float s=Math.min(getWidth(),dp(24))/24f;c.translate((getWidth()-24*s)/2,(getHeight()-24*s)/2);c.scale(s,s);
   switch(kind){
    case 10:line(c,4,12,20,12);line(c,12,4,12,20);break;
    case 11:line(c,2,19,2,7,7,7,9,4,15,4,17,7,22,7,22,19,2,19);c.drawCircle(12,13,4,p);break;
    case 12:line(c,9,5,16,12,9,19);break;
    case 13:line(c,4,20,5,15,17,3,21,7,9,19,4,20);line(c,14,6,18,10);break;
    case 14:line(c,3,6,21,6);line(c,8,6,8,3,16,3,16,6);line(c,5,6,6,21,18,21,19,6);line(c,10,10,10,17);line(c,14,10,14,17);break;
    case 15:c.drawCircle(12,12,5,p);for(int j=0;j<8;j++){line(c,12,2,12,4);c.rotate(45,12,12);}break;
    case 0:for(int y=6;y<=18;y+=6)line(c,3,y,21,y);break;
    case 1:line(c,2,11,12,3,22,11);line(c,5,9,5,21,10,21,10,15,14,15,14,21,19,21,19,9);break;
    case 2:c.drawCircle(12,12,7.6f,p);c.drawCircle(12,12,3,p);for(int i=0;i<8;i++){line(c,12,2,12,4);c.rotate(45,12,12);}break;
    case 3:c.drawRoundRect(2,4,22,17,2,2,p);line(c,12,17,12,21);line(c,8,21,16,21);break;
    case 4:c.drawArc(3,3,21,21,198,137,false,p);line(c,20,3,20,9,14,9);c.drawArc(3,3,21,21,18,137,false,p);line(c,4,21,4,15,10,15);break;
    case 5:line(c,12,3,12,15);line(c,7,10,12,15,17,10);line(c,3,15,3,20,21,20,21,15);break;
    case 6:line(c,6,9,12,15,18,9);break;
    case 9:c.drawCircle(12,12,9,p);c.drawCircle(8,10,1,p);c.drawCircle(13,7,1,p);c.drawCircle(17,11,1,p);c.drawCircle(12,16,2,p);break;case 8:line(c,2,19,2,5,9,5,12,8,22,8,22,19,2,19);break;case 7:line(c,10,5,3,12,10,19);line(c,3,12,21,12);break;
   }
  }
 }
}









