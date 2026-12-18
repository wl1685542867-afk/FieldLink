using System;
using System.IO;
partial class Desk {
 void TestPhoneNetwork(){
  string request=Path.Combine(root,"network.request"),reply=Path.Combine(root,"network.reply");
  var timer=new System.Windows.Forms.Timer{Interval=100};
  timer.Tick+=(o,e)=>{
   if(!File.Exists(request))return;
   string op=File.ReadAllText(request);
   if(op!="up"&&op!="down")return;
   File.Delete(request);
   if(op=="down"){if(phone!=null)phone.Stop();phone=null;}
   else if(phone==null)phone=new PhoneServer(this,"127.0.0.1","0123456789abcdef");
   File.WriteAllText(reply,op);
  };
  timer.Start();FormClosed+=(o,e)=>timer.Dispose();
 }
}