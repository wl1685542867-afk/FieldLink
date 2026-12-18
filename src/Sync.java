package cn.fieldlink.snap;
import android.app.job.*;
import android.net.*;
import android.content.*;
import android.util.Base64;
import java.io.*;
import java.net.*;
import java.nio.file.Files;
import java.util.*;
import java.util.concurrent.*;
import org.json.*;
import static java.nio.charset.StandardCharsets.UTF_8;
public class Sync extends JobService {
 static ExecutorService pool=Executors.newSingleThreadExecutor();
 static volatile String state="尚未同步";
 static volatile boolean running;
 static volatile long change;
 // Only update progress views on receipt. Avoid rebuilding the list and decoding thumbnails.
 static final Set<File> dirty=ConcurrentHashMap.newKeySet();
 static volatile File sending;
 static void active(File item){
  File old=sending;sending=item;
  if(old!=null)dirty.add(old.getParentFile());
  if(item!=null)dirty.add(item.getParentFile());
 }
 static void sendIndex(Context c,Network net,Wire w,InetAddress host,JSONArray index)throws Exception{
  call(net,w,host,new JSONObject().put("op","sheets").put("index",index.toString()));
  File root=home(c);
  for(int i=0;i<index.length();i++){
   File dir=new File(root,index.getJSONObject(i).getString("sheet"));
   File receipt=new File(dir,SheetProgress.RECEIPT);
   if(!receipt.exists()&&receipt.createNewFile())dirty.add(dir);
  }
 }
 static File home(Context c){File f=new File(c.getFilesDir(),"sheets");f.mkdirs();return f;}
 static SharedPreferences prefs(Context c){return c.getSharedPreferences("settings",0);}
 static String id(){return UUID.randomUUID().toString().replace("-","");}
 static File[] files(File dir,String suffix){File[] a=dir.listFiles(f->f.getName().endsWith(suffix));return a==null?new File[0]:a;}
 static JSONObject meta(File dir)throws Exception{return new JSONObject(new String(Files.readAllBytes(new File(dir,"info").toPath()),UTF_8));}
 static void save(File f,byte[] bytes)throws Exception{
 File t=new File(f.getPath()+".tmp");try(FileOutputStream out=new FileOutputStream(t)){out.write(bytes);out.getFD().sync();}
 if(!t.renameTo(f))throw new IOException();}
 static boolean enabled(Context c){return prefs(c).getBoolean("autoSync",true);}
 static String summary(Context c){return enabled(c)?state:"自动同步已关闭"+("尚未同步".equals(state)?"":"  ·  "+state);}
 static void setEnabled(Context c,boolean on){
  prefs(c).edit().putBoolean("autoSync",on).apply();
  if(on){schedule(c,true);schedule(c,false);now(c);}
  else{JobScheduler jobs=c.getSystemService(JobScheduler.class);jobs.cancel(10);jobs.cancel(11);state="尚未同步";}
 }
 static void manual(Context c){Context app=c.getApplicationContext();pool.execute(()->runSync(app,true));}
 static void schedule(Context c,boolean periodic){
 if(!enabled(c))return;
 JobInfo.Builder b=new JobInfo.Builder(periodic?10:11,new ComponentName(c,Sync.class)).setPersisted(true);
 if(android.os.Build.VERSION.SDK_INT>=28)b.setRequiredNetwork(new NetworkRequest.Builder().addTransportType(NetworkCapabilities.TRANSPORT_WIFI).build());
 else b.setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY);
 if(periodic)b.setPeriodic(15*60*1000L);else b.setBackoffCriteria(60000,JobInfo.BACKOFF_POLICY_EXPONENTIAL);
 c.getSystemService(JobScheduler.class).schedule(b.build());}
 static boolean watching;
 static synchronized void watch(Context context){
 if(watching)return;
 Context app=context.getApplicationContext();
 try{app.getSystemService(ConnectivityManager.class).registerNetworkCallback(
 new NetworkRequest.Builder().addTransportType(NetworkCapabilities.TRANSPORT_WIFI).build(),
 new ConnectivityManager.NetworkCallback(){
 public void onAvailable(Network net){new android.os.Handler(android.os.Looper.getMainLooper()).postDelayed(()->now(app),3000);}
 });watching=true;}catch(RuntimeException ignored){}
 }
 public boolean onStartJob(JobParameters p){if(!enabled(this))return false;pool.execute(()->{boolean ok=runSync(this,false);jobFinished(p,enabled(this)&&!ok&&p.getJobId()==11);});return true;}
 public boolean onStopJob(JobParameters p){return enabled(this)&&p.getJobId()==11;}
 static synchronized void now(Context c){
 if(running||!enabled(c))return;running=true;Context app=c.getApplicationContext();pool.execute(()->{try{runSync(app,false);}finally{running=false;}});}
 static Network wifi(Context c){
 ConnectivityManager m=c.getSystemService(ConnectivityManager.class);
 for(Network n:m.getAllNetworks()){NetworkCapabilities a=m.getNetworkCapabilities(n);if(a!=null&&a.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)&&!a.hasTransport(NetworkCapabilities.TRANSPORT_VPN))return n;}return null;}
 static Set<InetAddress> hosts(Network n,String ip)throws Exception{
 Set<InetAddress> set=new LinkedHashSet<>();
 if(!ip.isEmpty()){set.add(InetAddress.getByName(ip));return set;}
 try(DatagramSocket sock=new DatagramSocket()){
 n.bindSocket(sock);sock.setBroadcast(true);sock.setSoTimeout(600);
 byte[] q="FIELDLINK1".getBytes(UTF_8);sock.send(new DatagramPacket(q,q.length,InetAddress.getByName("255.255.255.255"),Wire.PORT));
 for(int i=0;i<10;i++){DatagramPacket p=new DatagramPacket(new byte[32],32);try{sock.receive(p);}catch(SocketTimeoutException ex){break;}
 if(p.getPort()==Wire.PORT&&new String(p.getData(),0,p.getLength(),UTF_8).equals("FIELDLINK1"))set.add(p.getAddress());}}
 return set;}
 static JSONObject call(Network n,Wire w,InetAddress host,JSONObject req)throws Exception{
 JSONObject r=new JSONObject(w.call(n.getSocketFactory().createSocket(),host,req.toString()));if(!r.getBoolean("ok"))throw new IOException();return r;}
 static Set<InetAddress> routes(Context c,Network n,boolean retry)throws Exception{
 String ip=prefs(c).getString("ip","");
 String cached=prefs(c).getString("lastHost","");
 if(!retry&&!cached.isEmpty()){Set<InetAddress> first=hosts(n,cached);if(!ip.isEmpty())first.addAll(hosts(n,ip));return first;}
 return hosts(n,retry?"":ip);}
 static boolean runSync(Context c,boolean manual){
 if(!manual&&!enabled(c))return true;
 try{
 String key=prefs(c).getString("key","");if(key.isEmpty()){state="请先配对电脑";return false;}
 Network net=wifi(c);if(net==null){state="等待 Wi-Fi · 已保存在本机";return false;}
 state="正在连接电脑…";Wire w=new Wire(key);
 boolean wrong=false;
 Set<InetAddress> attempted=new HashSet<>();
 for(int pass=0;pass<2;pass++)for(InetAddress host:routes(c,net,pass==1)){
 if(!manual&&!enabled(c))return true;
 if(!attempted.add(host))continue;
 try{
 boolean layers=false,overwrite=false;
 for(int i=0;i<50;i++){
 if(!manual&&!enabled(c))return true;
 JSONObject r=call(net,w,host,new JSONObject().put("op","get"));if(!r.has("id")){layers=r.optBoolean("layers");overwrite=r.optBoolean("overwrite");break;}
 String id=r.getString("id");if(!id.matches("[a-f0-9]{32}"))throw new IOException();
 File dir=new File(home(c),id);dir.mkdirs();
 String pic=r.getString("jpg");r.remove("jpg");
 if(!pic.isEmpty())save(new File(dir,"ref.jpg"),Base64.decode(pic,Base64.DEFAULT));
 synchronized(Sync.class){if(!new File(dir,"info").exists()){Weather.created(c,r);save(new File(dir,"info"),r.toString().getBytes(UTF_8));change++;}}
 call(net,w,host,new JSONObject().put("op","ack").put("id",id));}
 if(layers){
  JSONArray index=new JSONArray();
  for(File dir:files(home(c),"")){
   if(new File(dir,"deleted").exists()||!new File(dir,"info").exists())continue;
   JSONObject m=meta(dir);
   index.put(new JSONObject().put("sheet",dir.getName()).put("title",m.getString("title")).put("note",m.optString("note")));
   if(index.length()==100){sendIndex(c,net,w,host,index);index=new JSONArray();}
  }
  if(index.length()>0)sendIndex(c,net,w,host,index);
 }
 for(File dir:files(home(c),"")){
 if(new File(dir,"deleted").exists()||!new File(dir,"info").exists())continue;
 for(File f:files(dir,".jpg")){
 if(new File(dir,"deleted").exists())break;
 String id=f.getName().split("\\.")[0];File ack=new File(dir,id+".ok");
 if(id.length()!=32||ack.exists())continue;
 active(f);
 try{
 state="正在上传照片…";
 JSONObject d=meta(dir).put("op","put").put("sheet",dir.getName()).put("id",id);
 File base=new File(dir,id+".base"),stamp=new File(dir,id+".stamp"),revision=new File(dir,id+".rev");
 String token;byte[] original=null,content;
 synchronized(Sync.class){
  if(!f.exists()||ack.exists())continue;
  token=revision.exists()?new String(Files.readAllBytes(revision.toPath()),UTF_8):"";
  if(!token.isEmpty()&&!overwrite){state="请先升级电脑端至 1.11";return false;}
  if(stamp.exists()&&!layers){state="请先升级电脑端至 1.9";return false;}
  if(base.exists())original=Files.readAllBytes(base.toPath());
  if(stamp.exists())d.put("stamp",new String(Files.readAllBytes(stamp.toPath()),UTF_8));
  content=Files.readAllBytes(f.toPath());
 }
 if(!token.isEmpty())d.put("op","replace").put("revision",token);
 if(original!=null){
  JSONObject b=new JSONObject().put("op",token.isEmpty()?"base":"replaceBase").put("sheet",dir.getName()).put("id",id)
   .put("revision",token).put("jpg",Base64.encodeToString(original,Base64.NO_WRAP));
  call(net,w,host,b);
  if(!token.isEmpty())d.put("withBase","yes");
 }
 d.put("jpg",Base64.encodeToString(content,Base64.NO_WRAP));
 if(!manual&&!enabled(c))return true;
 call(net,w,host,d);
 synchronized(Sync.class){
  String latest=revision.exists()?new String(Files.readAllBytes(revision.toPath()),UTF_8):"";
  if(f.exists()&&token.equals(latest)){ack.createNewFile();}
 }
 }finally{active(null);}
 }
 }
 boolean retry=false;
 for(File dir:files(home(c),"")){
  if(new File(dir,"deleted").exists()||!new File(dir,"info").exists())continue;
  JSONObject m=meta(dir);String rev=m.optString("rename");
  if(rev.isEmpty())continue;
  if(!manual&&!enabled(c))return true;
  if(!layers&&files(dir,".ok").length==0&&!m.has("id")){retry=true;continue;}
  active(new File(dir,"info"));
  try{
   call(net,w,host,new JSONObject().put("op","rename").put("sheet",dir.getName()).put("title",m.getString("title")));
  }catch(Exception ex){retry=true;continue;}finally{active(null);}
  synchronized(Sync.class){JSONObject current=meta(dir);if(rev.equals(current.optString("rename"))){current.remove("rename");save(new File(dir,"info"),current.toString().getBytes(UTF_8));dirty.add(dir);}}
 }
 if(retry){state="名称待同步 · 请检查电脑版本";return false;}
 prefs(c).edit().putString("lastHost",host.getHostAddress()).apply();
 state="已同步  "+new java.text.SimpleDateFormat("HH:mm",Locale.CHINA).format(new Date());return true;
 }catch(SecurityException e){wrong=true;}catch(IOException e){state="连接中断 · 稍后重试";}}
 state=wrong?"配对码不匹配":"电脑未连接 · 检查网络或填写 IP";return false;
 }catch(Exception ex){state=enabled(c)?"同步未完成 · 将自动重试":"同步未完成";return false;}}
}
