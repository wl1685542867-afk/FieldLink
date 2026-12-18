package cn.fieldlink.snap;
import android.app.*;
import android.app.job.*;
import android.os.*;
import android.content.*;
import android.graphics.*;
import android.media.ExifInterface;
import android.net.Uri;
import android.provider.MediaStore;
import android.text.*;
import android.view.*;
import android.widget.*;
import org.json.*;
import java.util.*;
import java.io.*;
import static java.nio.charset.StandardCharsets.UTF_8;
public class Main extends Activity {
 int look,card=Color.WHITE,action=0xff006e62; int teal=0xff006e62,ink=0xff183637,muted=0xff526a69,bg=0xfff0f5f4;
 LinearLayout page,body;SideMenu menu;ScrollView scroll;
 File dir,editing;Editor board;
 Handler h=new Handler(Looper.getMainLooper());long seen;
 final Map<File,SheetStatus> progress=new HashMap<>();
 void refreshProgress(boolean all){
  if(all)for(SheetStatus row:progress.values())row.refresh();
  for(File f:Sync.dirty)if(Sync.dirty.remove(f)){
   SheetStatus row=progress.get(f);if(row!=null)row.refresh();
  }
 }
 Runnable tick=new Runnable(){public void run(){if(menu.open)menu.status.setText(Sync.summary(Main.this));if(board==null){if(seen!=Sync.change)render();else refreshProgress(false);}h.postDelayed(this,400);}};
 Runnable auto=new Runnable(){public void run(){Sync.now(Main.this);Updater.auto(Main.this);h.postDelayed(this,20000);}};
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 LinearLayout box(boolean row){LinearLayout l=new LinearLayout(this);l.setOrientation(row?0:1);l.setGravity(Gravity.CENTER_VERTICAL);return l;}
 TextView label(String text,int size,int color){TextView v=new TextView(this);v.setText(text);v.setTextSize(size);v.setTextColor(color);v.setPadding(dp(5),dp(5),dp(5),dp(5));if(size>18)v.setTypeface(Typeface.DEFAULT_BOLD);return v;}
 Button button(String text,Runnable action){Button b=new Button(this);b.setText(text);b.setTextSize(15);b.setTextColor(Color.WHITE);b.setBackground(Look.surface(this,this.action,this.action,look==1?2:9));b.setMinWidth(0);b.setMinimumWidth(0);b.setPadding(0,0,0,0);b.setOnClickListener(v->action.run());return b;}
 void add(LinearLayout parent,View v){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.bottomMargin=dp(9);parent.addView(v,p);}
 void equal(LinearLayout row,View v){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,dp(49),1);p.setMargins(dp(2),0,dp(2),0);row.addView(v,p);}
 void msg(String s){Toast.makeText(this,s,Toast.LENGTH_LONG).show();}
 public void onCreate(Bundle b){super.onCreate(b);Look.init(this);getWindow().setStatusBarColor(look==2?bg:action);page=box(false);page.setBackgroundColor(bg);page.setPadding(dp(14),dp(12),dp(14),dp(10));menu=new SideMenu(this);setContentView(menu);
 Sync.watch(this);
 if(b!=null&&b.getString("dir")!=null)dir=new File(b.getString("dir"));
 if(getSystemService(JobScheduler.class).getPendingJob(10)==null)Sync.schedule(this,true);
 render();
 if(CameraFile.file(this).length()>0&&getSharedPreferences("capture",0).contains("path")){
 dir=new File(getSharedPreferences("capture",0).getString("path",""));edit(CameraFile.file(this));}
 }
 protected void onSaveInstanceState(Bundle b){super.onSaveInstanceState(b);if(dir!=null)b.putString("dir",dir.getPath());}
 protected void onResume(){super.onResume();h.post(tick);h.post(auto);}
 protected void onPause(){h.removeCallbacks(tick);h.removeCallbacks(auto);super.onPause();}
 EditText input(String hint,int max){EditText e=new EditText(this);e.setHint(hint);e.setTextSize(16);e.setFilters(new InputFilter[]{new InputFilter.LengthFilter(max)});e.setSingleLine(max<200);return e;}
 void dialog(boolean pair){
 LinearLayout l=box(false);l.setPadding(dp(20),dp(10),dp(20),0);
 EditText a=input(pair?"电脑显示的 16 位配对码":"如 3 号楼 · 水电验收",pair?24:120),b=input(pair?"电脑 IPv4（留空自动查找）":"备注 / 位置（可选）",pair?15:4000);
 if(pair){a.setText(Sync.prefs(this).getString("key",""));b.setText(Sync.prefs(this).getString("ip",""));add(l,label("在电脑端点击「显示配对码」。保存后，待传照片会发往配对电脑。",14,muted));}
 add(l,a);add(l,b);
 AlertDialog d=new AlertDialog.Builder(this).setTitle(pair?"连接电脑":"新建单据").setView(l).setNegativeButton("取消",null).setPositiveButton(pair?(Sync.enabled(this)?"保存并同步":"保存配对"):"创建",null).show();
 d.getButton(-1).setOnClickListener(v->{
 String title=a.getText().toString().trim(),note=b.getText().toString().trim();
 if(title.isEmpty()){a.setError("请填写");return;}
 try{if(pair){title=title.toLowerCase(Locale.ROOT);if(!title.matches("[a-f0-9]{16}")){a.setError("请核对 16 位配对码");return;}
 if(!note.isEmpty()&&(!note.matches("[0-9]{1,3}(\\.[0-9]{1,3}){3}")||!android.util.Patterns.IP_ADDRESS.matcher(note).matches())){b.setError("请输入 IPv4 地址");return;}
 Sync.prefs(this).edit().putString("key",title).putString("ip",note).remove("lastHost").apply();Sync.schedule(this,false);Sync.now(this);}
 else{File f=new File(Sync.home(this),Sync.id());f.mkdirs();Sync.save(new File(f,"info"),Weather.created(this,new JSONObject().put("title",title).put("note",note)).toString().getBytes(UTF_8));dir=f;render();Sync.schedule(this,false);Sync.now(this);}
 d.dismiss();}catch(Exception e){msg("保存失败，请检查存储空间");}});
 }
 FrameLayout exposed;
 int radius(){return look==1?4:look==3?22:15;}
 int edge(){return look==2?0xff315248:look==3?0xffd2e6e3:0xffdce7de;}
 void reveal(FrameLayout row){
  if(exposed==row)return;
  if(exposed!=null){
   LinearLayout tile=(LinearLayout)exposed.getChildAt(1);
   tile.animate().cancel();tile.setTranslationX(0);
   ((FrameLayout.LayoutParams)tile.getLayoutParams()).rightMargin=0;
   tile.getChildAt(0).setVisibility(View.VISIBLE);tile.requestLayout();exposed.getChildAt(0).setVisibility(View.INVISIBLE);
  }
  exposed=row;
  if(row!=null){
   LinearLayout tile=(LinearLayout)row.getChildAt(1);
   row.getChildAt(0).setVisibility(View.VISIBLE);
   ((FrameLayout.LayoutParams)tile.getLayoutParams()).rightMargin=dp(86);
   tile.getChildAt(0).setVisibility(View.GONE);tile.requestLayout();
   tile.setTranslationX(dp(86));tile.animate().translationX(0).setDuration(165).start();
  }
 }
 FrameLayout hit(float x,float y){
  if(dir!=null||board!=null||body==null)return null;
  Rect r=new Rect();
  for(int i=0;i<body.getChildCount();i++){
   View v=body.getChildAt(i);if(v instanceof FrameLayout&&v.getTag() instanceof File&&v.getGlobalVisibleRect(r)&&r.contains((int)x,(int)y))return (FrameLayout)v;
  }return null;
 }
 void rename(){
  File f=dir;
  try{
   EditText e=input("单据名称",120);e.setText(Sync.meta(f).getString("title"));e.selectAll();
   LinearLayout wrap=box(false);wrap.setPadding(dp(20),dp(8),dp(20),0);wrap.addView(e);
   AlertDialog d=new AlertDialog.Builder(this).setTitle("修改单据名称").setView(wrap).setNegativeButton("取消",null).setPositiveButton("保存",null).show();
   d.getButton(-1).setOnClickListener(v->{
    String title=e.getText().toString().trim();if(title.isEmpty()){e.setError("请填写名称");return;}
    try{
     synchronized(Sync.class){
      JSONObject m=Sync.meta(f);if(!title.equals(m.getString("title"))){
       m.put("title",title);m.put("rename",Sync.id());Sync.save(new File(f,"info"),m.toString().getBytes(UTF_8));}
     }
     d.dismiss();render();Sync.now(this);Sync.schedule(this,false);
    }catch(Exception ex){msg("名称保存失败");}
   });
  }catch(Exception ex){msg("单据读取失败");}
 }
 void removeSheet(File f,String name,int pending){
  new AlertDialog.Builder(this).setTitle("移入回收站？").setMessage("「"+name+"」"+(pending>0?"有 "+pending+" 张待传照片，移入后暂停后续上传。":"将从手机目录移除。")+"可从侧栏恢复。电脑文件和另存的照片不受影响。")
   .setNegativeButton("取消",null).setPositiveButton("移入回收站",(d,i)->{
    try{Sync.save(new File(f,"deleted"),new byte[]{1});render();msg("已移入回收站");}catch(Exception e){msg("操作失败");}
   }).show();
 }
 void recycle(){
  ArrayList<File> dirs=new ArrayList<>();ArrayList<String> names=new ArrayList<>();
  for(File f:Sync.files(Sync.home(this),""))if(new File(f,"deleted").exists())try{
   names.add(Sync.meta(f).getString("title"));dirs.add(f);
  }catch(Exception ignored){}
  if(dirs.isEmpty()){msg("回收站为空");return;}
  new AlertDialog.Builder(this).setTitle("回收站 · 点击恢复单据").setItems(names.toArray(new String[0]),(d,i)->{
   if(!new File(dirs.get(i),"deleted").delete()){msg("恢复失败");return;}
   dir=null;scroll=null;render();Sync.schedule(this,false);Sync.now(this);msg("已恢复单据");
  }).setNegativeButton("关闭",null).show();
 }
 void dock(){
  boolean home=dir==null;
  LinearLayout dock=box(true);dock.setBackgroundColor(card);dock.setPadding(dp(14),dp(9),dp(14),dp(12));dock.setElevation(dp(6));
  View aux=menu.new Symbol(home?0:7,teal);aux.setContentDescription(home?"打开菜单":"返回列表");
  aux.setBackground(Look.surface(this,bg,edge(),radius()));aux.setOnClickListener(v->{if(home)menu.showMenu();else onBackPressed();});
  dock.addView(aux,dp(52),dp(52));
  LinearLayout primary=box(true);primary.setGravity(Gravity.CENTER);
  primary.setBackground(new android.graphics.drawable.RippleDrawable(android.content.res.ColorStateList.valueOf(0x36ffffff),Look.surface(this,action,action,radius()),null));
  primary.addView(menu.new Symbol(home?10:11,Color.WHITE),dp(24),dp(24));
  TextView t=label(home?"新建单据":"拍照并标注",17,Color.WHITE);t.setTypeface(Typeface.DEFAULT_BOLD);primary.addView(t);
  primary.setOnClickListener(v->{if(home)dialog(false);else camera();});
  LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,dp(52),1);lp.leftMargin=dp(12);dock.addView(primary,lp);
  page.addView(dock,-1,-2);
 }
 void render(){
  progress.clear();seen=Sync.change;board=null;editing=null;exposed=null;page.setPadding(0,0,0,0);int y=scroll==null?0:scroll.getScrollY();page.removeAllViews();
  LinearLayout bar=box(true);bar.setBackgroundColor(Look.head(look));bar.setPadding(dp(18),dp(6),dp(16),dp(6));
  int fg=Look.text(look);
  bar.addView(label(dir==null?"随拍单":"单据详情",22,fg),new LinearLayout.LayoutParams(0,-2,1));
  View shape=new View(this){protected void onDraw(Canvas c){Look.skyline(c,getWidth(),getHeight(),look);}};
  bar.addView(shape,dp(118),dp(44));page.addView(bar,-1,-2);
  scroll=new ScrollView(this);body=box(false);body.setPadding(dp(14),dp(10),dp(14),dp(6));scroll.addView(body);page.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
  if(dir==null){
   File[] dirs=Sync.files(Sync.home(this),"");Map<File,Long> times=new HashMap<>();for(File f:dirs)times.put(f,Weather.order(f));Arrays.sort(dirs,(a,b)->Long.compare(times.get(b),times.get(a)));
   LinearLayout heading=box(true);TextView total=label("",15,ink);total.setTypeface(Typeface.DEFAULT_BOLD);
   heading.addView(total,new LinearLayout.LayoutParams(0,-2,1));TextView tip=label("左划删除",13,muted);heading.addView(tip);add(body,heading);
   int n=0;
   for(File f:dirs)try{
    if(new File(f,"deleted").exists())continue;
    JSONObject m=Sync.meta(f);String name=m.getString("title");File[] photos=Sync.files(f,".jpg");
    SheetStatus sync=new SheetStatus(this,f,m,false);progress.put(f,sync);
    FrameLayout row=new FrameLayout(this);row.setTag(f);
    TextView del=label("删除",16,Color.WHITE);del.setGravity(Gravity.CENTER);del.setBackground(Look.surface(this,0xffbc3039,0xffbc3039,radius()));del.setVisibility(View.INVISIBLE);
    del.setOnClickListener(v->removeSheet(f,name,sync.model.pending()));row.addView(del,new FrameLayout.LayoutParams(dp(78),-1,Gravity.RIGHT));
    LinearLayout tile=box(true);tile.setBackground(Look.surface(this,card,edge(),radius()));tile.setPadding(dp(11),dp(12),dp(9),dp(12));
    View cover=menu.new Symbol(m.has("id")?3:8,teal);
    if(photos.length>0)try{
     File last=Collections.max(Arrays.asList(photos),Comparator.comparingLong(File::lastModified));
     ImageView im=new ImageView(this);im.setScaleType(ImageView.ScaleType.CENTER_CROP);im.setImageBitmap(decode(last,192));cover=im;
    }catch(Exception ignored){}
    cover.setBackground(Look.surface(this,bg,edge(),look==1?3:10));cover.setClipToOutline(true);tile.addView(cover,dp(58),dp(58));
    LinearLayout desc=box(false);desc.setPadding(dp(7),0,0,0);
    TextView title=label(name,17,ink);title.setTypeface(Typeface.DEFAULT_BOLD);title.setMaxLines(2);title.setEllipsize(TextUtils.TruncateAt.END);desc.addView(title);desc.addView(label(Weather.line(this,f,m)+(m.has("id")?"  ·  电脑下发":""),14,muted));
    desc.addView(sync);tile.addView(desc,new LinearLayout.LayoutParams(0,-2,1));
    tile.addView(menu.new Symbol(12,muted),dp(18),dp(22));
    tile.setOnClickListener(v->{if(exposed!=null){reveal(null);return;}dir=f;scroll=null;render();});
    row.addView(tile,-1,-2);add(body,row);n++;
   }catch(Exception ignored){}
   total.setText("我的单据  "+n);TextView city=label(Sync.prefs(this).contains("city")?"天气数据 · Open-Meteo":"设置天气城市",13,teal);city.setGravity(Gravity.CENTER);city.setMinHeight(dp(48));city.setOnClickListener(v->Weather.setup(this));add(body,city);
   if(n==0)add(body,label("暂无单据，点击下方「新建单据」开始记录。",16,muted));
  }else try{
   JSONObject m=Sync.meta(dir);
   LinearLayout heading=box(true);heading.addView(label(m.getString("title"),21,ink),new LinearLayout.LayoutParams(0,-2,1));
   LinearLayout edit=box(true);edit.addView(menu.new Symbol(13,teal),dp(19),dp(20));edit.addView(label("改名",15,teal));edit.setOnClickListener(v->rename());heading.addView(edit,-2,dp(48));body.addView(heading);TextView info=label(Weather.line(this,dir,m),14,teal);info.setOnClickListener(v->Weather.setup(this));add(body,info);
   SheetStatus sync=new SheetStatus(this,dir,m,true);progress.put(dir,sync);add(body,sync);
   if(m.has("id"))add(body,label("电脑下发",13,muted));if(!m.getString("note").isEmpty())add(body,label(m.getString("note"),16,muted));
 File[] pics=Sync.files(dir,".jpg");Arrays.sort(pics,(a,b)->Long.compare(b.lastModified(),a.lastModified()));
 for(File f:pics){
 boolean ref=f.getName().equals("ref.jpg");
 TextView caption=label(ref?"电脑参考图   ·   点击放大，长按操作":"",14,teal);
 if(!ref){sync.captions.put(f,caption);sync.caption(f,caption);}add(body,caption);
 ImageView im=new ImageView(this);im.setAdjustViewBounds(true);im.setMaxHeight(dp(270));im.setImageBitmap(decode(f,480));im.setOnClickListener(v->PhotoView.show(this,f));im.setContentDescription("单据照片");im.setOnLongClickListener(v->{PhotoView.actions(this,f,null);return true;});add(body,im);}
 }catch(Exception e){msg("单据读取失败");}
 dock();scroll.post(()->{if(scroll!=null)scroll.scrollTo(0,y);});}
 void camera(){
 File f=CameraFile.file(this);if(f.exists()&&!f.delete()){msg("请检查存储");return;}
 getSharedPreferences("capture",0).edit().putString("path",dir.getPath()).commit();
 Uri u=Uri.parse("content://cn.fieldlink.snap.camera/capture.jpg");
 Intent i=new Intent(MediaStore.ACTION_IMAGE_CAPTURE).putExtra(MediaStore.EXTRA_OUTPUT,u).addFlags(3);
 i.setClipData(ClipData.newRawUri("photo",u));
 try{startActivityForResult(i,4);}catch(Exception e){msg("未找到可用的相机应用");}}
 protected void onActivityResult(int r,int code,Intent data){
 super.onActivityResult(r,code,data);if(r==9){if(code==RESULT_OK&&data!=null)PhotoFolder.select(this,data);return;}if(r!=4)return;
 String path=getSharedPreferences("capture",0).getString("path",null);if(path!=null)dir=new File(path);
 if(code==RESULT_OK&&CameraFile.file(this).length()>0)edit(CameraFile.file(this));else{clearCapture();render();}}
 void clearCapture(){getSharedPreferences("capture",0).edit().clear().apply();CameraFile.file(this).delete();}
 Bitmap decode(File f,int max)throws Exception{
 BitmapFactory.Options o=new BitmapFactory.Options();o.inJustDecodeBounds=true;BitmapFactory.decodeFile(f.getPath(),o);o.inJustDecodeBounds=false;o.inSampleSize=1;
 while(Math.max(o.outHeight,o.outWidth)/o.inSampleSize>max)o.inSampleSize*=2;
 Bitmap b=BitmapFactory.decodeFile(f.getPath(),o);if(b==null)throw new IOException();
 int rot=new ExifInterface(f.getPath()).getAttributeInt(ExifInterface.TAG_ORIENTATION,1);
 Matrix m=new Matrix();m.postRotate(rot==6?90:rot==3?180:rot==8?270:0);return Bitmap.createBitmap(b,0,0,b.getWidth(),b.getHeight(),m,true);}
 void edit(File f){
  editing=f.equals(CameraFile.file(this))?null:f;
  try{board=new Editor(this,decode(f,3200));
   if(editing!=null){board.stamp.enabled=false;board.refresh();}}catch(Exception e){android.util.Log.e("FieldLink","editor",e);msg("照片无法打开");return;}
  page.removeAllViews();page.setPadding(0,0,0,0);page.addView(board,-1,-1);
 }
 byte[] encode(Bitmap bitmap)throws IOException{
  ByteArrayOutputStream bytes=new ByteArrayOutputStream();
  if(!bitmap.compress(Bitmap.CompressFormat.JPEG,91,bytes))throw new IOException();
  return bytes.toByteArray();
 }
 void savePhoto(){
  try{
   boolean replace=editing!=null,reference=replace&&editing.getName().equals("ref.jpg");
   if(replace&&board.marks.isEmpty()&&!board.stamp.enabled){msg("尚未添加标注");return;}
   String id=replace&&!reference?editing.getName().substring(0,32):Sync.id();
   File photo=new File(dir,id+".jpg"),base=new File(dir,id+".base"),stamp=new File(dir,id+".stamp");
   File rev=new File(dir,id+".rev"),ack=new File(dir,id+".ok");
   byte[] clean=null;
   if(!board.marks.isEmpty()||(replace&&base.exists())){
    if(replace&&!board.stamp.enabled){
     if(!base.exists())clean=java.nio.file.Files.readAllBytes(editing.toPath());
    }else{
     Bitmap src=replace&&base.exists()?decode(base,3200):board.img;
     Bitmap layer=src.copy(Bitmap.Config.ARGB_8888,true);
     if(src!=board.img)src.recycle();
     try{board.stamp.draw(new Canvas(layer));clean=encode(layer);}finally{layer.recycle();}
    }
   }
   Bitmap out=board.img.copy(Bitmap.Config.ARGB_8888,true);
   byte[] marked;
   try{board.paintMarks(new Canvas(out));marked=encode(out);}finally{out.recycle();}
   String description=board.stamp.enabled?board.stamp.snapshot:"未开启";
   String embedded=replace?Watermark.read(editing):null;
   String prior=embedded;
   if(prior==null&&replace&&stamp.exists())prior=new String(java.nio.file.Files.readAllBytes(stamp.toPath()),UTF_8);
   if(prior!=null&&!prior.isEmpty()&&!prior.equals("未开启"))
    description=board.stamp.enabled?prior+"\n"+description:prior;
   marked=Watermark.embed(marked,description);
   // An unchanged source JPEG already carries its own packet.
   if(clean!=null&&(!replace||board.stamp.enabled||embedded==null))clean=Watermark.embed(clean,description);
   synchronized(Sync.class){
    if(replace&&!editing.isFile())throw new IOException();
    if(clean!=null)Sync.save(base,clean);
    Sync.save(stamp,description.getBytes(UTF_8));
    if(replace&&!reference){
     Sync.save(rev,Sync.id().getBytes(UTF_8));
     java.nio.file.Files.deleteIfExists(ack.toPath());
    }
    Sync.save(photo,marked);
    if(reference&&!editing.delete()){photo.delete();throw new IOException();}
   }
   PhotoFolder.export(this,photo,replace);
   clearCapture();scroll=null;render();Sync.schedule(this,false);Sync.now(this);
  }catch(java.io.UTFDataFormatException ex){msg("水印记录过长，请缩短内容后再保存");}
  catch(Exception ex){msg("保存未完成，请检查存储空间");}
 }
 public void onBackPressed(){if(menu.open){menu.close();return;}if(exposed!=null){reveal(null);return;}if(board!=null)new AlertDialog.Builder(this).setMessage("放弃本次未保存的照片或标注？").setPositiveButton("放弃",(d,i)->{clearCapture();render();}).setNegativeButton("继续编辑",null).show();else if(dir!=null){dir=null;scroll=null;render();}else super.onBackPressed();}
}
