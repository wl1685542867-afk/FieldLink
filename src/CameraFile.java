package cn.fieldlink.snap;
import android.content.*;
import android.database.*;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import java.io.*;
public class CameraFile extends ContentProvider {
 public boolean onCreate(){return true;}
 public String getType(Uri u){return "image/jpeg";}
 static File file(Context c){return new File(c.getFilesDir(),"capture.jpg");}
 public ParcelFileDescriptor openFile(Uri u,String mode)throws FileNotFoundException{return ParcelFileDescriptor.open(file(getContext()),ParcelFileDescriptor.parseMode(mode));}
 public Cursor query(Uri u,String[] p,String s,String[] a,String o){
 MatrixCursor m=new MatrixCursor(new String[]{"_display_name","_size"});m.addRow(new Object[]{"capture.jpg",file(getContext()).length()});return m;}
 public Uri insert(Uri u,ContentValues v){return null;}
 public int update(Uri u,ContentValues v,String s,String[] a){return 0;}
 public int delete(Uri u,String s,String[] a){return 0;}
}
