package cn.fieldlink.snap;
import java.net.*;
import java.nio.file.*;
import java.util.*;
import static java.nio.charset.StandardCharsets.UTF_8;
class Check{
 static InetAddress ip=InetAddress.getLoopbackAddress();
 static Wire wire;
 static void check(boolean b){if(!b)throw new AssertionError();}
 static String ask(String req)throws Exception{return wire.call(new Socket(),ip,req);}
 public static void main(String[] args)throws Exception{
 Path root=Paths.get(args[0]);
 try(DatagramSocket s=new DatagramSocket()){
 s.setSoTimeout(3000);byte[] q="FIELDLINK1".getBytes(UTF_8);
 s.send(new DatagramPacket(q,q.length,ip,Wire.PORT));DatagramPacket d=new DatagramPacket(new byte[12],12);s.receive(d);check(d.getLength()==10);}
 wire=new Wire("wrong");try{ask("{}");throw new AssertionError();}catch(SecurityException expected){}
 wire=new Wire("0123456789abcdef");String get="{\"op\":\"get\"}";
 String task=ask(get);check(task.contains("现场记录")&&ask(get).equals(task));
 String sheet="a".repeat(32);
 ask("{\"op\":\"ack\",\"id\":\""+sheet+"\"}");check(!ask(get).contains(sheet));
 byte[] photo=Files.readAllBytes(Path.of("obj","embedded.jpg"));
 for(String id:new String[]{"b".repeat(32),"c".repeat(32)}){
 String req="{\"op\":\"put\",\"sheet\":\""+sheet+"\",\"id\":\""+id+"\",\"title\":\"现场记录\",\"note\":\"测试\",\"jpg\":\""+Base64.getEncoder().encodeToString(photo)+"\"}";
 check(ask(req).contains("true"));check(ask(req).contains("true"));
 check(Arrays.equals(photo,Files.readAllBytes(root.resolve("新目录/"+sheet+"/"+id+".jpg"))));}
 check(Files.list(root.resolve("新目录/"+sheet)).count()==3);
 check(ask("{\"op\":\"rename\",\"sheet\":\""+sheet+"\",\"title\":\"已复核\"}").contains("true"));
 check(Files.readString(root.resolve("新目录/"+sheet+"/单据.txt")).equals("已复核\r\n测试"));
 String empty="d".repeat(32);
 check(ask("{\"op\":\"sheets\",\"index\":\"[{\\\"sheet\\\":\\\""+empty+"\\\",\\\"title\\\":\\\"空单据\\\",\\\"note\\\":\\\"\\\"}]\"}").contains("true"));
 check(Files.readString(root.resolve("新目录/"+empty+"/单据.txt")).startsWith("空单据"));
 String layer="\"sheet\":\""+empty+"\",\"id\":\""+empty+"\",\"jpg\":\""+Base64.getEncoder().encodeToString(photo)+"\"}";
 check(ask("{\"op\":\"base\","+layer).contains("true"));
 check(ask("{\"op\":\"put\",\"stamp\":\"华西工程\\n区域  屋面\",\"title\":\"空单据\",\"note\":\"\","+layer).contains("true"));
 check(Files.readString(root.resolve("新目录/"+empty+"/"+empty+".jpg.stamp")).equals("华西工程\n区域  屋面"));
 check(Arrays.equals(photo,Files.readAllBytes(root.resolve("新目录/"+empty+"/"+empty+".jpg.base"))));
 check(ask(get).contains("overwrite"));
 String rev="e".repeat(32);
 byte[] edited=Arrays.copyOf(photo,photo.length+1);
 String op="\"revision\":\""+rev+"\",";
 String replacement="{\"op\":\"replace\",\"withBase\":\"yes\",\"stamp\":\"更新\",\"title\":\"空单据\",\"note\":\"\","+op+layer.replace(Base64.getEncoder().encodeToString(photo),Base64.getEncoder().encodeToString(edited));
 check(ask("{\"op\":\"replaceBase\","+op+layer).contains("true"));
 check(ask(replacement).contains("true"));check(ask(replacement).contains("true"));
 Path replaced=root.resolve("新目录/"+empty+"/"+empty+".jpg");
 check(Arrays.equals(edited,Files.readAllBytes(replaced)));
 check(Arrays.equals(photo,Files.readAllBytes(Path.of(replaced+".base"))));
 check(Files.readString(Path.of(replaced+".stamp")).equals("更新"));
 try(var list=Files.list(replaced.getParent())){check(list.filter(p->p.toString().endsWith(".jpg")).count()==1);}
 System.out.println("PASS replace in place, base preserved, metadata and retry");
 String rev2="f".repeat(32);
 byte[] twice=Arrays.copyOf(photo,photo.length+2);
 String again=replacement.replace(rev,rev2).replace(Base64.getEncoder().encodeToString(edited),Base64.getEncoder().encodeToString(twice));
 check(ask("{\"op\":\"replaceBase\","+op.replace(rev,rev2)+layer).contains("true"));
 check(ask(again).contains("true"));
 check(Arrays.equals(twice,Files.readAllBytes(replaced)));
 check(Arrays.equals(photo,Files.readAllBytes(Path.of(replaced+".base"))));
 check(Files.readString(Path.of(replaced+".rev")).equals(rev2));
 try(var list=Files.list(replaced.getParent())){check(list.filter(p->p.toString().endsWith(".jpg")).count()==1);}
 System.out.println("PASS second separate edit, same path and base");
 check(Watermark.read(replaced.toFile()).contains("屋面 A&B <1>"));
 System.out.println("PASS sheets, layer, embedded XMP and stamp transfer");
 System.out.println("PASS rename and original note");
 System.out.println("PASS discovery, wrong key, redelivery, ACK, two photos, duplicate, byte equality");
 }
}



