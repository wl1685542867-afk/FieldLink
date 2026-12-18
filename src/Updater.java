package cn.fieldlink.snap;
import android.app.*;
import android.content.*;
import android.content.pm.*;
import android.net.*;
import android.util.Base64;
import java.net.*;
import java.io.*;
import java.security.MessageDigest;
import java.util.*;
import org.json.*;
final class Updater {
 static boolean busy;
 static JSONObject fetch(Main a,String op)throws Exception{
 SharedPreferences p=Sync.prefs(a);
 String key=p.getString("key","");
 if(key.isEmpty())throw new IOException("请先配对电脑");
 Network n=Sync.wifi(a);if(n==null)throw new IOException("请连接电脑所在的 Wi-Fi");
 Wire w=new Wire(key);boolean wrong=false;
 Set<InetAddress> attempted=new HashSet<>();
 for(int pass=0;pass<2;pass++)for(InetAddress h:Sync.routes(a,n,pass==1)){
 if(!attempted.add(h))continue;
 try{return Sync.call(n,w,h,new JSONObject().put("op",op));}
 catch(SecurityException e){wrong=true;}catch(IOException ignored){}}
 throw new IOException(wrong?"配对码不匹配":"无法读取版本，请确认新版电脑端已打开，且位于同一网络");}
 static final String SERVER="https://github.com/wl1685542867-afk/FieldLink/releases/";
 static final String MODULUS="0QCMIwYhg2pXwui77QE9YjGXXj69ysiwX81RwMVeZKnRuoKf6XRr6tNsl3DSwXfpBEBpoLkOVc539yhkZfihDWSprt5qj0UI7uvQ5ygUP3EnFlprf/zx6d2CdGTTghcUXP8hn15yy12jGa5iH3la41/IOwoPpXTQLvnz/O0yJ7LmVyBpfxGvIHeGABywNQrnAbUw6/Wv6Al0WRbOlZMr5RSvz4Q4n0RW4sIGg9LReLfXLG+k0TWavFrRte1DEklXyDo3azvvVH+tjPOFmlQQ/XJu5FZeoeatRle8YJIDemJfhQITIko2RJOuswIVnMGie2nLGTmULNOaetUkUffnVSOoL23uI6gQsUb4jS2pw/w0jNcUYH0BuSAefaLfEzYTgU77RcZW5KPlN81UwnyPLFrpkdAC2tFWzeLCbJINZC2RZjYogaPphIIEbPShozcvyNDVC0/FoGdA3GoJwuDGDXvKhS/KepAXBFmf4RueeiHbnQE7rVXV9Zh9DJecHopV";
 static final java.util.concurrent.ExecutorService updates=java.util.concurrent.Executors.newSingleThreadExecutor();
 static byte[] get(String tail,int limit)throws Exception{
  URL url=new URL(SERVER+tail);
  for(int hop=0;hop<5;hop++){
   if(!"https".equals(url.getProtocol()))throw new SecurityException();
   HttpURLConnection c=(HttpURLConnection)url.openConnection();
   c.setConnectTimeout(8000);c.setReadTimeout(18000);c.setInstanceFollowRedirects(false);c.setUseCaches(false);
   try{
    int status=c.getResponseCode();
    if(status>=300&&status<400){url=new URL(url,c.getHeaderField("Location"));continue;}
    if(status!=200)throw new IOException("无法连接 GitHub 更新服务，请稍后重试");
    try(InputStream input=c.getInputStream();ByteArrayOutputStream data=new ByteArrayOutputStream()){
     int n;byte[] b=new byte[16384];
     while((n=input.read(b))!=-1){if(data.size()+n>limit)throw new SecurityException();data.write(b,0,n);}
     return data.toByteArray();
    }
   }finally{c.disconnect();}
  }
  throw new IOException("更新地址异常");
 }
 static JSONObject remote()throws Exception{
  JSONObject wrapper=new JSONObject(new String(get("latest/download/release.json",16384),"UTF-8"));
  byte[] body=Base64.decode(wrapper.getString("payload"),Base64.DEFAULT);
  java.security.Signature verifier=java.security.Signature.getInstance("SHA256withRSA");
  verifier.initVerify(java.security.KeyFactory.getInstance("RSA").generatePublic(new java.security.spec.RSAPublicKeySpec(
    new java.math.BigInteger(1,Base64.decode(MODULUS,Base64.DEFAULT)),java.math.BigInteger.valueOf(65537))));
  verifier.update(body);
  if(!verifier.verify(Base64.decode(wrapper.getString("signature"),Base64.DEFAULT)))throw new SecurityException();
  JSONObject info=new JSONObject(new String(body,"UTF-8"));
  if(!info.getString("version").matches("[0-9]+\\.[0-9]+(\\.[0-9]+)?"))throw new SecurityException();
  return info;
 }
 static void check(Main a){run(a,null,false,false);}
 static void auto(Main a){
  SharedPreferences p=Sync.prefs(a);
  if(busy||a.board!=null||!p.getBoolean("autoUpdate",true)||System.currentTimeMillis()<p.getLong("nextUpdate",0)||Sync.wifi(a)==null)return;
  p.edit().putLong("nextUpdate",System.currentTimeMillis()+1800000L).apply();
  run(a,null,true,false);
 }
 static void run(Main a,JSONObject expected,boolean quiet,boolean github){
  if(busy){if(!quiet)a.msg("正在处理更新");return;}busy=true;
  if(!quiet)a.msg(expected==null?"正在检查更新…":"正在下载并验证安装包…");
  updates.execute(()->{
   try{
    PackageManager pm=a.getPackageManager();
    PackageInfo current=pm.getPackageInfo(a.getPackageName(),PackageManager.GET_SIGNATURES);
    if(expected==null){
     JSONObject local=null,online=null;
     try{local=fetch(a,"version");if(local.optBoolean("missing"))local=null;}catch(Exception ignored){}
     if(local==null||local.getInt("code")<=current.versionCode){
      try{online=remote();}catch(Exception failure){
       if(local==null)throw failure;
       if(!quiet)a.runOnUiThread(()->a.msg("配对电脑暂无新版，GitHub 检查未完成"));
       return;
      }
     }
     boolean web=online!=null&&(local==null||online.getInt("code")>local.getInt("code"));
     JSONObject r=web?online:local;
     int v=r.getInt("code");String name=r.getString("version");
     a.runOnUiThread(()->{
      if(a.isDestroyed()||a.isFinishing()||quiet&&(!a.hasWindowFocus()||a.board!=null||!Sync.prefs(a).getBoolean("autoUpdate",true)))return;
      Sync.prefs(a).edit().putLong("nextUpdate",System.currentTimeMillis()+43200000L).apply();
      if(v<=current.versionCode){if(!quiet)a.msg("当前已是最新版本 "+current.versionName);return;}
      new AlertDialog.Builder(a).setTitle("发现新版本 "+name).setMessage("当前版本 "+current.versionName+"。从"+(web?" GitHub ":"配对电脑")+"下载，保留本机单据。请先保存正在编辑的照片。")
       .setNegativeButton("稍后",null).setPositiveButton("下载更新",(d,i)->run(a,r,false,web)).show();
     });return;
    }
    int v=expected.getInt("code");String name=expected.getString("version");
    byte[] bytes;
    if(github)bytes=get("download/v"+name+"/FieldLink.apk",24000000);
    else{
     JSONObject r=fetch(a,"download");
     if(v!=r.getInt("code")||!name.equals(r.getString("version")))throw new SecurityException();
     bytes=Base64.decode(r.getString("apk"),Base64.DEFAULT);
    }
 StringBuilder hash=new StringBuilder();for(byte b:MessageDigest.getInstance("SHA-256").digest(bytes))hash.append(String.format(Locale.US,"%02X",b&255));
 if(!hash.toString().equals(expected.getString("sha256")))throw new SecurityException();
 File apk=UpdateFile.apk(a);Sync.save(apk,bytes);
 PackageInfo next=pm.getPackageArchiveInfo(apk.getPath(),PackageManager.GET_SIGNATURES);
 if(next==null||!current.packageName.equals(next.packageName)||current.signatures==null||current.signatures.length==0||!Arrays.equals(next.signatures,current.signatures)||next.versionCode!=v||v<=current.versionCode||!name.equals(next.versionName))throw new SecurityException();
 a.runOnUiThread(()->{if(!a.isDestroyed()&&!a.isFinishing())install(a,name);});
 }catch(Exception e){if(!quiet)a.runOnUiThread(()->a.msg(e instanceof IOException&&e.getMessage()!=null?e.getMessage():"更新包校验失败，请重新检查更新"));}
 finally{a.runOnUiThread(()->busy=false);}
 });}
 static void install(Main a,String version){
 new AlertDialog.Builder(a).setTitle("版本 "+version+" 已验证").setMessage("已核对文件、包名和签名。请在系统安装界面确认更新。若系统提示，请允许随拍单安装本次更新。").setNegativeButton("取消",null).setPositiveButton("安装更新",(d,i)->{
 try{Intent intent=new Intent(Intent.ACTION_VIEW).setDataAndType(Uri.parse("content://cn.fieldlink.snap.update/FieldLink.apk"),UpdateFile.MIME).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
 a.startActivity(intent);}catch(Exception e){a.msg("未能打开系统安装器，请从电脑手动覆盖安装");}}).show();}
}
