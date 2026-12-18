package cn.fieldlink.snap;
import android.app.*;
import android.content.*;
import android.widget.*;
import java.io.*;
import java.net.*;
import java.text.*;
import java.util.*;
import java.util.concurrent.*;
import org.json.*;
import static java.nio.charset.StandardCharsets.UTF_8;

final class Weather {
 static final ExecutorService pool=Executors.newSingleThreadExecutor();
 static final Map<String,Long> attempts=new ConcurrentHashMap<>();
 static String today(long t){return new SimpleDateFormat("yyyy-MM-dd",Locale.CHINA).format(new Date(t));}
 static JSONObject created(Context c,JSONObject m)throws Exception{
  m.put("created",System.currentTimeMillis()).put("day",today(System.currentTimeMillis()));String city=Sync.prefs(c).getString("city","");
  if(!city.isEmpty())m.put("city",city);return m;
 }
 static JSONObject read(String url)throws Exception{
  HttpURLConnection h=(HttpURLConnection)new URL(url).openConnection();h.setConnectTimeout(5000);h.setReadTimeout(6500);
  try(BufferedReader in=new BufferedReader(new InputStreamReader(h.getInputStream(),UTF_8))){
   StringBuilder out=new StringBuilder();String s;while((s=in.readLine())!=null)out.append(s);return new JSONObject(out.toString());
  }finally{h.disconnect();}
 }
 static String code(int c){
  if(c==0)return "晴";if(c==1)return "少云";if(c==2)return "多云";if(c==3)return "阴";
  if(c==45||c==48)return "雾";if(c>=95)return "雷雨";if(c>=85||c>=71&&c<=77)return "雪";if(c>=80)return "阵雨";
  if(c>=51&&c<60)return "毛毛雨";return c>=60?"雨":"天气未知";
 }
 static void setup(Main a){
  File current=a.dir;EditText e=a.input("输入城市，如成都",40);LinearLayout l=a.box(false);l.setPadding(a.dp(20),0,a.dp(20),0);
  try{e.setText(new JSONObject(Sync.prefs(a).getString("city","")).getString("name"));}catch(Exception ignored){}
  l.addView(e);l.addView(a.label("按城市查询单据当天的天气和气温范围。仅向 Open-Meteo 发送城市名或城市坐标和日期，不发送照片。已记录的城市保留。详情页更换城市会同步更新当前单据。",13,0xff45594e));
  new AlertDialog.Builder(a).setTitle("天气城市").setView(l).setNegativeButton("取消",null).setNeutralButton("关闭查询",(d,i)->{Sync.prefs(a).edit().remove("city").apply();a.render();})
   .setPositiveButton("搜索",(d,i)->{
    String name=e.getText().toString().trim();if(name.isEmpty()){a.msg("请填写城市");return;}a.msg("正在查找城市");
    pool.execute(()->{try{
     JSONArray list=read("https://geocoding-api.open-meteo.com/v1/search?language=zh&count=6&name="+URLEncoder.encode(name,"UTF-8")).getJSONArray("results");
     String[] labels=new String[list.length()];for(int j=0;j<labels.length;j++){JSONObject t=list.getJSONObject(j);labels[j]=t.optString("country")+"  "+t.optString("admin1")+"  "+t.getString("name");}
     a.runOnUiThread(()->{if(a.isDestroyed()||a.isFinishing())return;
      new AlertDialog.Builder(a).setTitle("选择城市").setItems(labels,(v,j)->{Sync.prefs(a).edit().putString("city",list.optJSONObject(j).toString()).apply();attempts.clear();a.render();}).show();});
    }catch(Exception ex){a.runOnUiThread(()->a.msg("未能查询城市，请检查网络或换用拼音"));}});
   }).show();
 }
 static long order(File f){
  long t=new File(f,"info").lastModified();
  try{t=Sync.meta(f).optLong("created",t);}catch(Exception ignored){}
  for(File pic:Sync.files(f,".jpg"))t=Math.max(t,pic.lastModified());return t;
 }
 static String line(Main a,File dir,JSONObject m)throws Exception{
  String day=m.optString("day",today(new File(dir,"info").lastModified()));
  String title=day.replace('-','.')+" "+new SimpleDateFormat("EEE",Locale.CHINA).format(new SimpleDateFormat("yyyy-MM-dd",Locale.CHINA).parse(day));
  SharedPreferences prefs=Sync.prefs(a);String selected=prefs.getString("city","");
  if(!m.has("created")||!m.has("day")||!selected.isEmpty()&&!m.has("city")){
   synchronized(Sync.class){
    JSONObject data=Sync.meta(dir);if(!data.has("created"))data.put("created",new File(dir,"info").lastModified());data.put("day",day);if(!selected.isEmpty()&&!data.has("city"))data.put("city",selected);
    Sync.save(new File(dir,"info"),data.toString().getBytes(UTF_8));m=data;
   }
  }
  String place=m.optString("city","");if(place.isEmpty())return title+(a.dir==null?"":"   ·   设置天气城市");
  JSONObject city=new JSONObject(place);String key="wx"+city.getString("id")+day;
  String prefix=title+"   ·   "+city.getString("name")+" ";
  String cached=prefs.getString(key,"");if(!cached.isEmpty()&&(!day.equals(today(System.currentTimeMillis()))||System.currentTimeMillis()-prefs.getLong(key+"age",0)<3600000||selected.isEmpty()))return prefix+cached;
  if(selected.isEmpty())return prefix+"未查询";
  long now=System.currentTimeMillis();Long last=attempts.get(key);
  if(last==null||now-last>300000){
   attempts.put(key,now);Context app=a.getApplicationContext();
   pool.execute(()->{try{
    String url="https://api.open-meteo.com/v1/forecast?latitude="+city.getDouble("latitude")+"&longitude="+city.getDouble("longitude")+"&timezone=auto&daily=weather_code,temperature_2m_min,temperature_2m_max&start_date="+day+"&end_date="+day;
    JSONObject r=read(url).getJSONObject("daily");
    String value=code(r.getJSONArray("weather_code").getInt(0))+" "+Math.round(r.getJSONArray("temperature_2m_min").getDouble(0))+"–"+Math.round(r.getJSONArray("temperature_2m_max").getDouble(0))+"°C";
    Sync.prefs(app).edit().putString(key,value).putLong(key+"age",System.currentTimeMillis()).apply();
   }catch(Exception ignored){}finally{Sync.change++;}});
  }
  return prefix+(cached.isEmpty()?"天气待查":cached);
 }
}

