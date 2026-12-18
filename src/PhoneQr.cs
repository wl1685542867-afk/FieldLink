using System;
using System.Drawing;
using System.Collections.Generic;
using System.Text;

// QR Model 2, version 4-L, one Reed-Solomon block, byte mode and mask 0.
// Sized for a local IPv4 URL and its pairing fragment.
internal static class PhoneQr {
 static int Mul(int a,int b){
  int result=0;
  while(b!=0){if((b&1)!=0)result^=a;b>>=1;a<<=1;if(a>=256)a^=0x11d;}
  return result;
 }
 static byte[] Encode(string value){
  byte[] text=Encoding.ASCII.GetBytes(value);
  if(text.Length>78)throw new ArgumentException("配对地址过长");
  byte[] words=new byte[100];
  int bit=0;
  Action<int,int> put=(n,length)=>{
   for(int i=length-1;i>=0;i--,bit++)words[bit/8]|=(byte)(((n>>i)&1)<<(7-bit%8));
  };
  put(4,4);put(text.Length,8);foreach(byte c in text)put(c,8);put(0,4);
  for(int n=0;bit<640;n++)put(n%2==0?236:17,8);
  int[] gen=new int[21];gen[0]=1;
  int alpha=1;
  for(int i=0;i<20;i++){
   for(int j=i+1;j>0;j--)gen[j]^=Mul(gen[j-1],alpha);
   alpha=Mul(alpha,2);
  }
  byte[] temp=(byte[])words.Clone();
  for(int i=0;i<80;i++)for(int j=1;j<=20;j++)temp[i+j]^=(byte)Mul(gen[j],temp[i]);
  Array.Copy(temp,80,words,80,20);return words;
 }
 internal static Bitmap Make(string value){
  var bytes=Encode(value);
  const int size=33,unit=6;
  var cells=new bool?[size,size];
  Action<int,int,bool> set=(x,y,on)=>{if(x>=0&&y>=0&&x<size&&y<size)cells[x,y]=on;};
  for(int n=0;n<size;n++){set(6,n,n%2==0);set(n,6,n%2==0);}
  Action<int,int,bool> square=(x,y,align)=>{
   int r=align?2:4;
   for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
    int d=Math.Max(Math.Abs(i),Math.Abs(j));set(x+i,y+j,align?d!=1:d!=2&&d!=4);
   }
  };
  square(3,3,false);square(29,3,false);square(3,29,false);square(26,26,true);
  Func<int,bool> format=i=>(0x77c4&(1<<i))!=0;
  for(int i=0;i<=5;i++)set(8,i,format(i));
  set(8,7,format(6));set(8,8,format(7));set(7,8,format(8));
  for(int i=9;i<15;i++)set(14-i,8,format(i));
  for(int i=0;i<8;i++)set(size-1-i,8,format(i));
  for(int i=8;i<15;i++)set(8,size-15+i,format(i));set(8,size-8,true);
  int bit=0;bool up=true;
  for(int x=size-1;x>0;x-=2){
   if(x==6)x--;
   for(int v=0;v<size;v++)for(int dx=0;dx<2;dx++){
    int xx=x-dx,y=up?size-1-v:v;
    if(cells[xx,y].HasValue)continue;
    bool dark=bit<800&&(bytes[bit/8]&(128>>(bit%8)))!=0;
    set(xx,y,dark^((xx+y)%2==0));bit++;
   }
   up=!up;
  }
  var bitmap=new Bitmap((size+8)*unit,(size+8)*unit);
  using(var g=Graphics.FromImage(bitmap)){
   g.Clear(Color.White);
   for(int y=0;y<size;y++)for(int x=0;x<size;x++)if(cells[x,y]==true)
    g.FillRectangle(Brushes.Black,(x+4)*unit,(y+4)*unit,unit,unit);
  }
  return bitmap;
 }
}
