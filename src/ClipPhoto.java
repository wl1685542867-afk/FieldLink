package cn.fieldlink.snap;
import android.content.*;
import android.database.*;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import java.io.*;
import java.nio.file.Files;

public final class ClipPhoto extends ContentProvider {
 public boolean onCreate(){return true;}
 public String getType(Uri uri){return "image/jpeg";}
 private File resolve(Uri uri){
  String n=uri.getLastPathSegment();
  if(n==null||!n.matches("copy-[0-9a-f]{32}\\.jpg")||!uri.getPath().equals("/"+n))throw new IllegalArgumentException();
  return new File(getContext().getCacheDir(),n);
 }
 public ParcelFileDescriptor openFile(Uri uri,String mode)throws FileNotFoundException{
  if(!"r".equals(mode))throw new FileNotFoundException();
  return ParcelFileDescriptor.open(resolve(uri),ParcelFileDescriptor.MODE_READ_ONLY);
 }
 public Cursor query(Uri uri,String[] columns,String s,String[] args,String order){
  File f=resolve(uri);String[] cols=columns==null?new String[]{"_display_name","_size"}:columns;
  MatrixCursor m=new MatrixCursor(cols);MatrixCursor.RowBuilder row=m.newRow();
  for(String col:cols){if("_display_name".equals(col))row.add("随拍单.jpg");else if("_size".equals(col))row.add(f.length());else row.add(null);}
  return m;
 }
 public Uri insert(Uri uri,ContentValues v){throw new UnsupportedOperationException();}
 public int update(Uri uri,ContentValues v,String w,String[] a){throw new UnsupportedOperationException();}
 public int delete(Uri uri,String w,String[] a){throw new UnsupportedOperationException();}
 static void copy(Main a,File file){
  try{
   File temp=new File(a.getCacheDir(),"copy-"+Sync.id()+".jpg");
   Files.copy(file.toPath(),temp.toPath());
   Uri uri=Uri.parse("content://cn.fieldlink.snap.clip/"+temp.getName());
   a.getSystemService(ClipboardManager.class).setPrimaryClip(ClipData.newUri(a.getContentResolver(),"随拍单照片",uri));
   for(File old:Sync.files(a.getCacheDir(),".jpg"))
    if(old.getName().matches("copy-[0-9a-f]{32}\\.jpg")&&!old.equals(temp)&&old.lastModified()<System.currentTimeMillis()-86400000L)old.delete();
   a.msg("图片已复制");
  }catch(Exception ex){a.msg("图片复制失败");}
 }
}
