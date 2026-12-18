package cn.fieldlink.snap;
import android.content.*;
import android.database.*;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import java.io.*;
public class UpdateFile extends ContentProvider {
 static final String MIME="application/vnd.android.package-archive";
 static File apk(Context c){return new File(c.getCacheDir(),"FieldLink.apk");}
 public boolean onCreate(){return true;}
 public String getType(Uri u){return MIME;}
 public ParcelFileDescriptor openFile(Uri u,String mode)throws FileNotFoundException{
 if(!"r".equals(mode)||!"/FieldLink.apk".equals(u.getPath()))throw new FileNotFoundException();
 return ParcelFileDescriptor.open(apk(getContext()),ParcelFileDescriptor.MODE_READ_ONLY);}
 public Cursor query(Uri u,String[] p,String s,String[] a,String o){
 MatrixCursor m=new MatrixCursor(new String[]{"_display_name","_size"});m.addRow(new Object[]{"FieldLink.apk",apk(getContext()).length()});return m;}
 public Uri insert(Uri u,ContentValues v){throw new UnsupportedOperationException();}
 public int update(Uri u,ContentValues v,String s,String[] a){throw new UnsupportedOperationException();}
 public int delete(Uri u,String s,String[] a){throw new UnsupportedOperationException();}
}
