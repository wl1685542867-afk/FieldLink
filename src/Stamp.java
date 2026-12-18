package cn.fieldlink.snap;
import android.app.*;
import android.content.*;
import android.graphics.*;
import android.text.*;
import android.view.*;
import android.widget.*;
import java.util.*;
import static java.lang.Math.*;

final class Stamp {
 final Editor editor;
 private static Bitmap emblem;
 private void drawLogo(Canvas c,int accent){
  Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG|Paint.FILTER_BITMAP_FLAG);
  if(emblem==null){
   int res=a.getResources().getIdentifier("huashi","drawable",a.getPackageName());
   Bitmap original=BitmapFactory.decodeResource(a.getResources(),res);
   int w=original.getWidth(),h=original.getHeight();int[] pixels=new int[w*h];
   original.getPixels(pixels,0,w,0,0,w,h);
   for(int i=0;i<pixels.length;i++)pixels[i]=((255-Color.red(pixels[i]))<<24)|0xffffff;
   emblem=Bitmap.createBitmap(pixels,w,h,Bitmap.Config.ARGB_8888);
  }
  boolean reverse=accent==0xff007a37;
  if(!reverse){paint.setColor(Color.WHITE);c.drawRoundRect(5,2,26,29,2,2,paint);}
  paint.setColorFilter(new PorterDuffColorFilter(reverse?Color.WHITE:0xff007a37,PorterDuff.Mode.SRC_IN));
  float w=23f*emblem.getWidth()/emblem.getHeight();
  c.drawBitmap(emblem,null,new RectF(15.5f-w/2,4,15.5f+w/2,27),paint);
 }
 final Main a;
 final SharedPreferences prefs;
 final RectF box=new RectF();
 final String[] labels={"工程记录","现场巡检","简约时间","华西工程"};
 final String[] defaults={"工程记录","现场巡检","现场照片","华西工程记录"};
 final String[] titles=new String[4],notes=new String[4];
 final boolean[] dates=new boolean[4],sheets=new boolean[4];
 final int[] sizes=new int[4];
 final String date,time,weekday,sheet,scope;
 final int[] fade=new int[4],color=new int[4];
 final boolean[] clock=new boolean[4],week=new boolean[4],light=new boolean[4];
 final String[] area=new String[4],task=new String[4];
 final int[] palette={0xff007a37,0xff087b72,0xff2153ac,0xff743cc2,0xffbc322c,0xffffbd36,0xffffffff,0xff182721};
 boolean enabled;
 float px,py;
 int type;
 Stamp(Editor e){
  editor=e;a=e.a;prefs=a.getSharedPreferences("watermark",0);
  Date now=new Date();scope=a.dir.getName()+".";
  date=new java.text.SimpleDateFormat("yyyy-MM-dd",Locale.CHINA).format(now);
  time=new java.text.SimpleDateFormat("HH:mm",Locale.CHINA).format(now);
  weekday=new java.text.SimpleDateFormat("EEEE",Locale.CHINA).format(now);
  String title="";try{title=Sync.meta(a.dir).getString("title");}catch(Exception ignored){}sheet=title;
  load();
 }
 void load(){
  enabled=prefs.getBoolean("on",false);type=prefs.getInt("type",0);
  px=prefs.getFloat("px",.025f);py=prefs.getFloat("py",.965f);
  for(int i=0;i<labels.length;i++){
   titles[i]=prefs.getString("title"+i,defaults[i]);notes[i]=prefs.getString("note"+i,"");sizes[i]=prefs.getInt("size"+i,100);
   dates[i]=prefs.getBoolean("date"+i,true);sheets[i]=prefs.getBoolean("sheet"+i,i!=2);
   fade[i]=prefs.getInt("trans"+i,0);color[i]=prefs.getInt("color"+i,i==0||i==3?palette[0]:i==1?palette[5]:Color.WHITE);
   light[i]=prefs.getBoolean("light"+i,i==3);clock[i]=prefs.getBoolean("clock"+i,dates[i]);week[i]=prefs.getBoolean("week"+i,i==3);
   area[i]=prefs.getString(scope+"area"+i,"");task[i]=prefs.getString(scope+"task"+i,"");
  }
 }
 void store(){
  SharedPreferences.Editor w=prefs.edit().putBoolean("on",enabled).putInt("type",type).putFloat("px",px).putFloat("py",py);
  for(int i=0;i<labels.length;i++)w.putString("title"+i,titles[i]).putString("note"+i,notes[i]).putInt("size"+i,sizes[i]).putBoolean("date"+i,dates[i]).putBoolean("sheet"+i,sheets[i]);
  for(int i=0;i<labels.length;i++)w.putInt("trans"+i,fade[i]).putInt("color"+i,color[i]).putBoolean("light"+i,light[i])
    .putBoolean("clock"+i,clock[i]).putBoolean("week"+i,week[i]).putString(scope+"area"+i,area[i]).putString(scope+"task"+i,task[i]);
  w.apply();
 }
 boolean hit(float x,float y){return enabled&&box.contains(x,y);}
 void move(float x,float y){
  px=Editor.clamp(x/max(1,editor.img.getWidth()-box.width()),1);
  py=Editor.clamp(y/max(1,editor.img.getHeight()-box.height()),1);
 }
 String snapshot="未开启";
 void draw(Canvas c){if(enabled)render(c,editor.img.getWidth(),editor.img.getHeight(),false);}
 void render(Canvas c,int w,int h,boolean preview){
  String title=titles[type].trim();if(title.isEmpty())title=defaults[type];
  ArrayList<String> rows=new ArrayList<>();
  String stamp=((dates[type]?date+"  ":"")+(week[type]?weekday+"  ":"")+(clock[type]?time:"")).trim();
  if(type==2&&!stamp.isEmpty()){rows.add(title);title=stamp;}
  if(sheets[type]&&!sheet.isEmpty())rows.add("单据  "+sheet);
  if(!area[type].trim().isEmpty())rows.add("区域  "+area[type].trim());
  if(!task[type].trim().isEmpty())rows.add("事项  "+task[type].trim());
  if(!notes[type].trim().isEmpty())for(String r:notes[type].trim().split("\n"))if(!r.trim().isEmpty())rows.add(r);
  if(!stamp.isEmpty()&&type!=2)rows.add(stamp);
  if(!preview)snapshot=labels[type]+"  ·  "+title+"\n"+android.text.TextUtils.join("\n",rows)
   +String.format(Locale.ROOT,"\n尺寸 %d%%  ·  透明度 %d%%\n颜色 #%06X",sizes[type],fade[type],color[type]&0xffffff);
  Paint p=new Paint(3);p.setTextSize(type==2?18:15);p.setTypeface(Typeface.DEFAULT_BOLD);
  float width=type==3?max(205,p.measureText(title)+116):max(120,p.measureText(title)+22);p.setTypeface(Typeface.DEFAULT);p.setTextSize(12);
  ArrayList<String> lines=new ArrayList<>();
  for(String r:rows){
   int i=0;while(i<r.length()){
    int n=max(1,p.breakText(r,i,r.length(),true,265,null));String part=r.substring(i,i+n);lines.add(part);
    width=max(width,p.measureText(part)+22);i+=n;
   }
  }
  float height=32+lines.size()*17+(lines.isEmpty()?0:7);
  float s=preview?min(w*.93f/width,h*.95f/height)*(.3f+sizes[type]*.0035f):min(max(w,h)/500f*sizes[type]/100f,min(w*.94f/width,h*.92f/height));
  float x=preview?(w-width*s)/2:(w-width*s)*px,y=preview?(h-height*s)/2:(h-height*s)*py;
  if(!preview)box.set(x,y,x+width*s,y+height*s);
  c.save();c.translate(x,y);c.scale(s,s);
  int layer=c.saveLayerAlpha(-6,-6,width+6,height+6,Math.round((100-fade[type])*2.55f));
  int accent=color[type],body=light[type]?0xff152822:Color.WHITE;
  if(type==2)p.setShadowLayer(3,0,1,editor.contrast(accent));
  else{
   p.setColor(light[type]?0xfff6faf8:0xff142625);c.drawRoundRect(0,0,width,height,5,5,p);
   p.setColor(accent);
   if(type==0||type==3){c.drawRoundRect(0,0,width,31,5,5,p);c.drawRect(0,21,width,31,p);}
   else c.drawRoundRect(0,5,3,height-5,1,1,p);
  }
  if(type==1&&editor.contrast(accent)==body)accent=body;
  if(type==3){drawLogo(c,accent);c.save();c.translate(width-79,3);Look.skyline(c,75,27,editor.contrast(accent)==Color.WHITE?0:1);c.restore();
   p.setColor(accent);c.drawRect(0,height-2,width,height,p);}
  p.setColor(type==0||type==3?editor.contrast(accent):accent);p.setTextSize(type==2?18:15);p.setTypeface(Typeface.DEFAULT_BOLD);
  c.drawText(title,type==3?31:10,21,p);p.setColor(body);if(type==2)p.setShadowLayer(3,0,1,editor.contrast(body));p.setTextSize(12);p.setTypeface(Typeface.DEFAULT);
  float top=46;for(String row:lines){c.drawText(row,10,top,p);top+=17;}c.restoreToCount(layer);c.restore();
 }

 CheckBox field(String name){CheckBox box=new CheckBox(a);box.setText(name);box.setTextSize(14);return box;}
 void dialog(){
  LinearLayout base=a.box(false);base.setGravity(Gravity.TOP);base.setPadding(a.dp(16),a.dp(6),a.dp(16),0);
  LinearLayout head=a.box(true);base.addView(head,-1,a.dp(48));
  Switch sw=new Switch(a);sw.setText("水印  ");sw.setTextSize(16);sw.setChecked(enabled);head.addView(sw,-2,-2);
  Spinner templates=new Spinner(a);templates.setAdapter(new ArrayAdapter<String>(a,android.R.layout.simple_spinner_dropdown_item,labels));templates.setSelection(type);editor.place(head,templates,0,-1,0);
  View preview=new View(a){protected void onDraw(Canvas c){
   Bitmap img=editor.img;float s=max(getWidth()/(float)img.getWidth(),getHeight()/(float)img.getHeight());
   c.save();c.translate((getWidth()-img.getWidth()*s)*px,(getHeight()-img.getHeight()*s)*py);c.scale(s,s);
   c.drawBitmap(img,0,0,new Paint(3));c.restore();render(c,getWidth(),getHeight(),true);
  }};
  base.addView(preview,-1,a.dp(a.getResources().getConfiguration().screenHeightDp<500?60:144));
  LinearLayout tabs=a.box(true);base.addView(tabs,-1,a.dp(46));
  ScrollView wrap=new ScrollView(a);base.addView(wrap,new LinearLayout.LayoutParams(-1,0,1));
  LinearLayout content=a.box(false);content.setGravity(Gravity.TOP);wrap.addView(content);
  LinearLayout fields=a.box(false),style=a.box(false);content.addView(fields);content.addView(style);
  TextView tab1=a.label("水印内容",15,a.teal),tab2=a.label("颜色与透明度",15,a.teal);
  for(TextView t:new TextView[]{tab1,tab2}){
   t.setGravity(Gravity.CENTER);editor.place(tabs,t,0,a.dp(38),2);
   t.setOnClickListener(v->{
    boolean text=v==tab1;fields.setVisibility(text?View.VISIBLE:View.GONE);style.setVisibility(text?View.GONE:View.VISIBLE);
    for(TextView b:new TextView[]{tab1,tab2}){b.setBackground(editor.round(b==v?0xffdef2e7:0xfff3f5f5,8));b.setTextColor(b==v?0xff006532:0xff506363);}
    wrap.scrollTo(0,0);
   });
  }
  tab1.performClick();
  EditText title=a.input("输入标题",20),zone=a.input("如 3 号楼屋面",50),work=a.input("如冷水机组验收",80),note=a.input("选填",300);
  note.setFilters(new InputFilter[]{new InputFilter.LengthFilter(100)});note.setMaxLines(3);
  int fieldIndex=0;
  for(EditText e:new EditText[]{title,zone,work,note}){
   LinearLayout group=a.box(true);String label=new String[]{"标题","所在区域","事项","模板备注"}[fieldIndex++];
   group.addView(a.label(label,14,0xff344a40),a.dp(77),-2);e.setContentDescription(label);
   group.addView(e,new LinearLayout.LayoutParams(0,-2,1));fields.addView(group,-1,-2);
  }
  fields.addView(a.label("自动填写 · 取打开标注页时的手机时间",13,0xff506363));
  CheckBox dateOn=field("日期"),timeOn=field("时间"),weekOn=field("星期"),sheetOn=field("单据名称"),lightOn=field("浅色背景 / 深色正文");
  LinearLayout row=a.box(true);a.equal(row,dateOn);a.equal(row,timeOn);fields.addView(row);
  row=a.box(true);a.equal(row,weekOn);a.equal(row,sheetOn);fields.addView(row);
  fields.addView(a.label("区域和事项按单据、模板分别记忆。标题和备注随模板复用。",12,0xff506363));
  style.addView(a.label("主题色",14,0xff183637));LinearLayout dots=a.box(true);style.addView(dots,-1,a.dp(45));
  style.addView(lightOn,-1,a.dp(44));
  TextView size=a.label("",14,0xff183637),alpha=a.label("",14,0xff183637);
  SeekBar slider=new SeekBar(a),opacity=new SeekBar(a);slider.setMax(145);opacity.setMax(95);
  style.addView(alpha);style.addView(opacity,-1,a.dp(45));style.addView(size);style.addView(slider,-1,a.dp(45));
  style.addView(a.label("透明度越高，照片越清晰。应用后可在照片上拖动水印。",12,0xff506363));
  class Panel implements TextWatcher,SeekBar.OnSeekBarChangeListener {
   boolean loading;
   void refresh(){
    loading=true;title.setText(titles[type]);zone.setText(area[type]);work.setText(task[type]);note.setText(notes[type]);
    dateOn.setChecked(dates[type]);timeOn.setChecked(clock[type]);weekOn.setChecked(week[type]);sheetOn.setChecked(sheets[type]);
    lightOn.setChecked(light[type]);opacity.setProgress(fade[type]);slider.setProgress(sizes[type]-55);loading=false;update();
   }
   void update(){
    if(loading)return;
    titles[type]=title.getText().toString();notes[type]=note.getText().toString();area[type]=zone.getText().toString();task[type]=work.getText().toString();
    dates[type]=dateOn.isChecked();clock[type]=timeOn.isChecked();week[type]=weekOn.isChecked();sheets[type]=sheetOn.isChecked();light[type]=lightOn.isChecked();
    sizes[type]=slider.getProgress()+55;fade[type]=opacity.getProgress();
    alpha.setText("透明度    "+fade[type]+"%");size.setText("水印大小    "+sizes[type]+"%");
    for(int i=0;i<dots.getChildCount();i++)((TextView)dots.getChildAt(i)).setText(palette[i]==color[type]?"✓":"");
    preview.invalidate();
   }
   public void beforeTextChanged(CharSequence s,int i,int j,int k){}public void onTextChanged(CharSequence s,int i,int j,int k){}public void afterTextChanged(Editable e){update();}
   public void onProgressChanged(SeekBar b,int n,boolean user){update();}
   public void onStartTrackingTouch(SeekBar b){}public void onStopTrackingTouch(SeekBar b){}
  }
  Panel panel=new Panel();int i=0;
  for(int col:palette){
   TextView dot=a.label("",15,editor.contrast(col));dot.setGravity(Gravity.CENTER);dot.setPadding(0,0,0,0);
   dot.setContentDescription(new String[]{"华西绿","青绿","蓝色","紫色","红色","金黄","白色","墨色"}[i++]);
   android.graphics.drawable.GradientDrawable g=editor.round(col,9);g.setStroke(1,0x44000000);dot.setBackground(g);
   dot.setOnClickListener(v->{color[type]=col;panel.update();});editor.place(dots,dot,0,a.dp(32),2);
  }
  panel.refresh();
  for(EditText e:new EditText[]{title,zone,work,note})e.addTextChangedListener(panel);
  for(CheckBox b:new CheckBox[]{dateOn,timeOn,weekOn,sheetOn,lightOn})b.setOnCheckedChangeListener((v,yes)->panel.update());
  templates.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener(){
   public void onItemSelected(AdapterView<?> parent,View view,int i,long id){if(type!=i){type=i;panel.refresh();}}
   public void onNothingSelected(AdapterView<?> p){}
  });
  slider.setOnSeekBarChangeListener(panel);opacity.setOnSeekBarChangeListener(panel);
  AlertDialog d=new AlertDialog.Builder(a).setView(base).setNegativeButton("取消",null).setPositiveButton("应用",(dialog,j)->{panel.update();enabled=sw.isChecked();store();}).create();
  d.setOnDismissListener(v->{load();editor.refresh();});d.show();
  d.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
  base.addOnLayoutChangeListener((v,left,top,right,bottom,ol,ot,or,ob)->{
   int expected=bottom-top<a.dp(320)?View.GONE:View.VISIBLE;
   if(preview.getVisibility()!=expected)preview.setVisibility(expected);
  });
  d.getWindow().setLayout(min(a.dp(480),a.getResources().getDisplayMetrics().widthPixels),min(a.dp(760),(int)(a.getResources().getDisplayMetrics().heightPixels*.94f)));
 }
}