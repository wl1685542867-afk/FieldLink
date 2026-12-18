package cn.fieldlink.snap;
import android.app.*;
import android.content.*;
import android.net.Uri;
import android.provider.DocumentsContract;
import java.io.*;
import java.util.concurrent.Executors;
import java.util.concurrent.ExecutorService;
final class PhotoFolder{
 static final ExecutorService writer=Executors.newSingleThreadExecutor();
 static final int access=Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_WRITE_URI_PERMISSION;
 static String path(Main a){return Sync.prefs(a).getString("folder","");}
 static void change(Main a,String uri){
  String old=path(a);Sync.prefs(a).edit().putString("folder",uri).apply();
  if(!old.isEmpty()&&!old.equals(uri))writer.execute(()->{try{a.getContentResolver().releasePersistableUriPermission(Uri.parse(old),access);}catch(Exception ignored){}});
 }
 static void dialog(Main a){
  String s=path(a);String dest=s.isEmpty()?"应用内部存储":DocumentsContract.getTreeDocumentId(Uri.parse(s));
  new AlertDialog.Builder(a).setTitle("默认保存位置").setMessage("当前："+dest+"\n\n选择文件夹后，新保存的照片会同时写入该目录。应用内保留单据和离线副本，旧照片不移动。")
   .setPositiveButton("选择文件夹",(d,i)->{
    try{a.startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT_TREE).addFlags(access|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION|Intent.FLAG_GRANT_PREFIX_URI_PERMISSION),9);}
    catch(Exception e){a.msg("系统没有可用的文件夹选择器");}})
   .setNeutralButton("恢复默认",(d,i)->{change(a,"");a.msg("已恢复应用内部存储");}).setNegativeButton("取消",null).show();
 }
 static void select(Main a,Intent data){
  try{Uri tree=data.getData();a.getContentResolver().takePersistableUriPermission(tree,access);change(a,tree.toString());a.msg("已设置默认保存位置");}
  catch(Exception e){a.msg("未取得目录写入权限，保存位置未更改");}
 }
 static void export(Main a,File file,boolean replace){
  String folder=path(a);if(folder.isEmpty())return;
  writer.execute(()->{
   try{
    Uri tree=Uri.parse(folder),parent=DocumentsContract.buildDocumentUriUsingTree(tree,DocumentsContract.getTreeDocumentId(tree));
    String title=Sync.meta(file.getParentFile()).getString("title").replaceAll("[^一-龥a-zA-Z0-9_-]","_");
    String name=title.substring(0,Math.min(30,title.length()))+"_"+file.getName();
    String key="export:"+file.getName();
    String saved=Sync.prefs(a).getString(key,"");
    Uri doc=null;
    if(replace&&saved.startsWith(folder+"|")){
     Uri cached=Uri.parse(saved.substring(folder.length()+1));
     try(android.database.Cursor c=a.getContentResolver().query(cached,new String[]{"document_id"},null,null,null)){
      if(c!=null&&c.moveToFirst())doc=cached;
     }catch(IllegalArgumentException ignored){}
    }
    if(replace&&doc==null){
     Uri children=DocumentsContract.buildChildDocumentsUriUsingTree(tree,DocumentsContract.getTreeDocumentId(tree));
     try(android.database.Cursor cursor=a.getContentResolver().query(children,new String[]{"document_id","_display_name"},null,null,null)){
      while(cursor!=null&&cursor.moveToNext())if(name.equals(cursor.getString(1))||cursor.getString(1)!=null&&cursor.getString(1).endsWith("_"+file.getName())){
       doc=DocumentsContract.buildDocumentUriUsingTree(tree,cursor.getString(0));break;
      }
     }
    }
    if(doc==null)doc=DocumentsContract.createDocument(a.getContentResolver(),parent,"image/jpeg",name);
    if(doc==null)throw new IOException();
    try(InputStream in=new FileInputStream(file);OutputStream out=a.getContentResolver().openOutputStream(doc,"wt")){
     byte[] buf=new byte[65536];int n;while((n=in.read(buf))!=-1)out.write(buf,0,n);
    }
    Sync.prefs(a).edit().putString(key,folder+"|"+doc.toString()).apply();
   }catch(Exception e){a.runOnUiThread(()->a.msg("照片已存入应用，指定目录写入失败，请检查保存位置"));}
  });
 }
}

