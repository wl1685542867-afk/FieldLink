package cn.fieldlink.snap;
import java.io.*;
import java.net.*;
import java.security.*;
import javax.crypto.*;
import javax.crypto.spec.*;
import java.util.*;
import static java.nio.charset.StandardCharsets.UTF_8;
class Wire {
 static final int PORT=38571;
 SecretKeySpec aes;
 Mac mac;
 Wire(String key)throws Exception{
 byte[] bytes=MessageDigest.getInstance("SHA-512").digest(key.getBytes(UTF_8));
 aes=new SecretKeySpec(bytes,0,32,"AES");mac=Mac.getInstance("HmacSHA256");mac.init(new SecretKeySpec(bytes,32,32,"HmacSHA256"));}
 byte[] read(DataInputStream i,int n)throws IOException{if(n<1||n>24000000)throw new IOException();byte[] b=new byte[n];i.readFully(b);return b;}
 String call(Socket socket,InetAddress host,String json)throws Exception{
 try(Socket s=socket){
 s.connect(new InetSocketAddress(host,PORT),3500);s.setSoTimeout(20000);
 DataInputStream in=new DataInputStream(new BufferedInputStream(s.getInputStream()));
 DataOutputStream out=new DataOutputStream(new BufferedOutputStream(s.getOutputStream()));
 byte[] nonce=read(in,32);
 if(!MessageDigest.isEqual(mac.doFinal(nonce),read(in,32)))throw new SecurityException();
 Cipher c=Cipher.getInstance("AES/CBC/PKCS5Padding");c.init(Cipher.ENCRYPT_MODE,aes);
 byte[] iv=c.getIV(),data=c.doFinal(json.getBytes(UTF_8));
 out.writeInt(data.length+16);out.write(iv);out.write(data);
 mac.update(nonce);mac.update((byte)1);mac.update(iv);out.write(mac.doFinal(data));out.flush();
 byte[] b=read(in,in.readInt());mac.update(nonce);mac.update((byte)2);
 if(!MessageDigest.isEqual(mac.doFinal(b),read(in,32)))throw new SecurityException();
 c.init(Cipher.DECRYPT_MODE,aes,new IvParameterSpec(b,0,16));return new String(c.doFinal(b,16,b.length-16),UTF_8);
 }}
}
