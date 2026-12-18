package cn.fieldlink.snap;
import java.nio.file.*;
class CheckProgress {
 static Path folder;
 static SheetProgress read(boolean rename){return new SheetProgress(folder.toFile(),false,rename);}
 static void check(boolean b){if(!b)throw new AssertionError();}
 public static void main(String[] args)throws Exception{
  folder=Files.createTempDirectory("FieldLinkProgress");
  String a="a".repeat(32),b="b".repeat(32);
  check(!read(false).complete);
  check(new SheetProgress(folder.toFile(),true,false).complete);
  Files.createFile(folder.resolve(SheetProgress.RECEIPT));check(read(false).complete);
  for(String name:new String[]{a+".jpg",b+".jpg","ref.jpg",a+".ok",a+".base","c".repeat(32)+".ok"})Files.createFile(folder.resolve(name));
  var state=read(false);
  check(state.pending()==1&&state.total==2&&!state.complete&&state.sent.contains(a+".jpg"));
  check(state.label(true,false).equals("同步中")&&state.label(false,false).equals("已暂停")&&state.label(false,true).equals("待同步"));
  Files.createFile(folder.resolve(b+".ok"));check(read(false).complete);
  check(!read(true).complete&&read(true).label(false,true).equals("名称待同步"));
  Files.delete(folder.resolve(a+".ok"));check(read(false).pending()==1&&!read(false).complete);
  Files.delete(folder.resolve(a+".jpg"));check(read(false).complete&&read(false).total==1);
  try(var files=Files.list(folder)){for(Path f:files.toList())Files.delete(f);}
  Files.delete(folder);System.out.println("PASS sheet progress, active, paused, rename, empty, reference, edit, deletion and stale ACK");
 }
}
