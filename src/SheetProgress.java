package cn.fieldlink.snap;
import java.io.File;
import java.util.*;
import java.util.regex.Pattern;

// Only a receipt matching a photo still on this sheet counts toward completion.
final class SheetProgress {
 static final String RECEIPT="sheet.synced";
 private static final Pattern PHOTO=Pattern.compile("[a-f0-9]{32}\\.jpg");
 final Set<String> sent=new HashSet<>();
 final int total;
 final boolean complete,rename;
 SheetProgress(File dir,boolean fromPC,boolean renamed){
  String[] entries=dir.list();
  Set<String> files=entries==null?Collections.emptySet():new HashSet<>(Arrays.asList(entries));
  int count=0;
  for(String name:files)if(PHOTO.matcher(name).matches()){
   count++;
   if(files.contains(name.substring(0,32)+".ok"))sent.add(name);
  }
  total=count;rename=renamed;
  complete=entries!=null&&!rename&&pending()==0&&(count>0||fromPC||files.contains(RECEIPT));
 }
 int pending(){return total-sent.size();}
 String label(boolean active,boolean auto){
  if(complete)return "同步完成";
  if(active)return "同步中";
  if(rename&&pending()==0)return "名称待同步";
  return auto?"待同步":"已暂停";
 }
 String count(){
  return total==0?"暂无照片":sent.size()+" / "+total+" 张";
 }
}
