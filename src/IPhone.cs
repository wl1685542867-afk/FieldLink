using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

partial class Desk {
 const int phonePort=port+1;
 PhoneServer phone;
 string phoneConfig{get{return Path.Combine(root,"iphone.txt");}}
 static bool PrivateIP(IPAddress address){
  if(address.AddressFamily!=AddressFamily.InterNetwork)return false;
  var a=address.GetAddressBytes();
  return IPAddress.IsLoopback(address)||a[0]==10||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<=31;
 }
 static string[] PhoneAddresses(){
  return Dns.GetHostAddresses(Dns.GetHostName()).Where(a=>PrivateIP(a)&&!IPAddress.IsLoopback(a)).Select(a=>a.ToString()).Distinct().ToArray();
 }
 void StartPhone(bool test){
  FormClosed+=(o,e)=>{if(phone!=null)phone.Stop();};
  if(test){
   phone=new PhoneServer(this,"127.0.0.1","0123456789abcdef");
   if(phone.Tls==null)throw new IOException(phone.TlsError);
#if PHONE_TEST
   TestPhoneNetwork();
#endif
   using(var qr=PhoneQr.Make(phone.SecureLink))qr.Save(Path.Combine(root,"secure-qr.png"),System.Drawing.Imaging.ImageFormat.Png);
   using(var qr=PhoneQr.Make(phone.Link))qr.Save(Path.Combine(root,"qr.png"),System.Drawing.Imaging.ImageFormat.Png);
   return;
  }
  if(!File.Exists(phoneConfig))return;
  try{
   var config=File.ReadAllLines(phoneConfig);
   if(PhoneAddresses().Contains(config[0]))phone=new PhoneServer(this,config[0],config[1]);
   else status.Text="iPhone 地址已变，请重新选择";
  }catch{status.Text="iPhone 入口未开启，请检查配对";}
 }
 void PhoneDialog(IWin32Window owner){
  using(var dialog=new Form{Text="iPhone  ·  离线使用",Font=Font,BackColor=side,ForeColor=ForeColor,ClientSize=new Size(640,522),
    StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   string[] options=PhoneAddresses();
   Caption(dialog,new Label(),"连接同一可信 Wi-Fi，选择电脑内网地址",20,12,600,29,bold);
   var addresses=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=field,ForeColor=ForeColor};
   addresses.Items.AddRange(options);addresses.SetBounds(20,52,226,34);dialog.Controls.Add(addresses);
   if(options.Length>0)addresses.SelectedIndex=0;
   if(phone!=null)addresses.SelectedItem=phone.Host;
   var qr=new PictureBox{BackColor=field,SizeMode=PictureBoxSizeMode.CenterImage};
   qr.SetBounds(20,150,246,246);dialog.Controls.Add(qr);
   var title=Caption(dialog,new Label(),"",286,142,336,36,bold);
   var text=Caption(dialog,new Label(),"",286,181,335,144,small);
   text.TextAlign=ContentAlignment.TopLeft;
   var detail=new TextBox{ReadOnly=true,BorderStyle=BorderStyle.None,Multiline=true,BackColor=side,ForeColor=accent,Font=new Font("Consolas",11)};
   detail.SetBounds(286,330,332,70);dialog.Controls.Add(detail);
   var info=Caption(dialog,new Label(),"",20,403,600,56,small);
   int step=0;Button enable=null,off=null;var tabs=new Button[3];
   Action draw=()=>{
    bool live=phone!=null;
    if(live&&phone.Tls==null)step=2;
    for(int i=0;i<3;i++){
     tabs[i].BackColor=i==step?hover:canvas;tabs[i].ForeColor=i==step?accent:ForeColor;
     tabs[i].Enabled=live&&(i==2||phone.Tls!=null);
    }
    string link=!live?"":step==0?phone.Origin+"/fieldlink.cer":step==1?phone.SecureLink:phone.Link;
    var previous=qr.Image;qr.Image=live?PhoneQr.Make(link):null;if(previous!=null)previous.Dispose();
    off.Enabled=live||File.Exists(phoneConfig);
    enable.Text=live?"切换地址":"开启并显示二维码";
    enable.Enabled=addresses.SelectedIndex>=0&&(!live||(string)addresses.SelectedItem!=phone.Host);
    if(!live){
     title.Text="首次设置";detail.Text="";
     text.Text="开启后按上方两步操作。先核对并安装本机专用证书，再添加离线版到 iPhone 主屏幕。\r\n\r\n离线拍照不需要电脑在线，回传时电脑端需运行。";
     info.Text=options.Length==0?"电脑未连接到内网，请先检查网络。":"仅在可信局域网使用。开启后随电脑端启动，关闭入口可撤销配对。建议为电脑保留固定内网地址。";
    }else if(step==0){
     title.Text="①  核对证书后再信任";
     text.Text="用 iPhone 相机扫码，在 Safari 下载。到「设置 → 已下载描述文件」查看详情，逐位核对下方 SHA-256 指纹后安装。\r\n\r\n在「通用 → 关于本机 → 证书信任设置」中只开启下方同名证书。";
     detail.Text=phone.Tls.Name+"\r\n"+phone.Tls.Fingerprint.Substring(0,32)+"\r\n"+phone.Tls.Fingerprint.Substring(32);
     info.Text="信任根证书会改变手机的系统信任设置。指纹不符或无法核对时请勿安装。本机只签发这一个地址的服务器证书，签发私钥已丢弃。";
    }else if(step==1){
     title.Text="②  从主屏幕完成离线准备";
     text.Text="扫码用 Safari 打开，点「共享 → 添加到主屏幕」。再从新图标打开，必要时输入下方专用码。\r\n\r\n看到「离线就绪」后，开飞行模式，完全关闭并重新打开验证。";
     detail.Text=phone.SecureOrigin+"\r\n"+phone.SecureKey;
     info.Text="保留这个入口和电脑 IP。回到原 Wi-Fi 后打开应用会自动续传。请勿分享二维码。证书有效期至 "+phone.Tls.Server.NotAfter.ToString("yyyy-MM-dd")+"。";
    }else{
     title.Text="旧版入口  ·  仅供原有数据";
     text.Text="请从以前使用的图标打开旧版，把待传照片同步到电脑。旧版与离线版的手机存储相互独立。\r\n\r\n此 HTTP 入口不支持断网重启，请勿用于新项目。";
     detail.Text=phone.Origin+"\r\n"+phone.Key;
     info.Text=phone.Tls==null?"离线服务未能启动。"+phone.TlsError:"切换前请确认旧照片已传至电脑。请勿先清除网站数据或删除旧图标。";
    }
   };
   string[] labels={"① 安装证书","② 离线版扫码","旧版入口"};
   for(int i=0;i<3;i++){int k=i;tabs[i]=ActionBtn(dialog,labels[i],20+202*i,98,194,()=>{step=k;draw();});}
   enable=ActionBtn(dialog,"开启并显示二维码",258,47,205,()=>{
    string ip=(string)addresses.SelectedItem;
    string secret=phone==null?BitConverter.ToString(RandomBytes(8)).Replace("-","").ToLowerInvariant():phone.Key;
    if(phone!=null&&MessageBox.Show(dialog,"新地址需要重新安装证书和主屏幕入口。请确认旧地址下的照片已同步。","切换地址",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    var next=new PhoneServer(this,ip,secret);
    try{ReplaceFile(phoneConfig,Encoding.ASCII.GetBytes(ip+"\n"+secret));}catch{next.Stop();throw;}
    if(phone!=null)phone.Stop();phone=next;step=0;draw();
   });
   enable.BackColor=hover;enable.ForeColor=accent;
   off=ActionBtn(dialog,"关闭入口",474,47,144,()=>{
    if(MessageBox.Show(dialog,"停止 iPhone 同步并撤销原配对码？手机本地记录会保留。","关闭入口",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    File.Delete(phoneConfig);if(phone!=null)phone.Stop();phone=null;step=0;draw();
   });
   addresses.SelectedIndexChanged+=(o,e)=>draw();
   var done=ActionBtn(dialog,"完成",515,471,103,dialog.Close);done.BackColor=hover;dialog.CancelButton=done;
   draw();try{dialog.ShowDialog(owner);}finally{if(qr.Image!=null)qr.Image.Dispose();}
  }
 }
 sealed class PhoneServer {
  readonly Desk desk;
  readonly TcpListener server;
  public readonly string Host,Key,Origin;
  public string Link{get{return Origin+"/#p="+Key;}}
  readonly byte[] aes,auth;
  readonly Dictionary<string,DateTime> pending=new Dictionary<string,DateTime>();
  volatile bool stopped;
  public readonly PhoneTls Tls;
  public readonly string SecureKey,SecureOrigin;
  public string SecureLink{get{return SecureOrigin+"/#p="+SecureKey;}}
  public string TlsError;
  readonly TcpListener secure;
  readonly byte[] secureAes,secureAuth;
  public PhoneServer(Desk parent,string ip,string key){
   IPAddress bind=IPAddress.Parse(ip);
   if(!PrivateIP(bind)||key.Length!=16||!key.All(Uri.IsHexDigit))throw new IOException("iPhone 配置无效");
   Host=ip;Key=key;desk=parent;Origin="http://"+ip+":"+phonePort;
   SecureOrigin="https://"+ip+":"+(phonePort+1);
   SecureKey=BitConverter.ToString(Sign(Encoding.ASCII.GetBytes("offline:"+key)),0,8).Replace("-","").ToLowerInvariant();
   using(var hash=SHA512.Create()){
    var k=hash.ComputeHash(Encoding.ASCII.GetBytes("FieldLink-iPhone:"+key));
    aes=k.Take(32).ToArray();auth=k.Skip(32).ToArray();
    k=hash.ComputeHash(Encoding.ASCII.GetBytes("FieldLink-iPhone:"+SecureKey));
    secureAes=k.Take(32).ToArray();secureAuth=k.Skip(32).ToArray();
   }
   server=new TcpListener(bind,phonePort);server.Start(16);
   try{
    var credential=new PhoneTls(bind);
    secure=new TcpListener(bind,phonePort+1);secure.Start(16);
    Tls=credential;Task.Run(()=>Listen(secure,true));
   }catch(Exception ex){TlsError=ex.Message;}
   Task.Run(()=>Listen(server,false));
  }
  public void Stop(){
   stopped=true;server.Stop();if(secure!=null)secure.Stop();lock(pending)pending.Clear();
   if(Tls!=null)Tls.Server.Dispose();
  }
  void Listen(TcpListener listener,bool https){
   var slots=new SemaphoreSlim(8);
   while(!stopped){
    if(!slots.Wait(500))continue;
    TcpClient client;
    try{client=listener.AcceptTcpClient();}
    catch{slots.Release();if(!stopped)Thread.Sleep(300);continue;}
    Task.Run(()=>{using(client){try{Handle(client,https);}catch{}finally{slots.Release();}}});
   }
  }
  byte[] Mac(byte[] data,bool https){using(var h=new HMACSHA256(https?secureAuth:auth))return h.ComputeHash(data);}
  byte[] Challenge(bool https){
   byte[] nonce=RandomBytes(32);
   lock(pending){
    foreach(string k in pending.Where(x=>x.Value<DateTime.UtcNow).Select(x=>x.Key).ToArray())pending.Remove(k);
    if(pending.Count>=256)throw new IOException();
    pending[Convert.ToBase64String(nonce)]=DateTime.UtcNow.AddSeconds(90);
   }
   return Join(nonce,Mac(nonce,https));
  }
  byte[] SyncRequest(byte[] body,bool https){
   if(body.Length<96||body.Length%16!=0)throw new IOException();
   var nonce=new byte[32];Buffer.BlockCopy(body,0,nonce,0,32);
   string id=Convert.ToBase64String(nonce);
   lock(pending){
    DateTime until;if(!pending.TryGetValue(id,out until)||until<DateTime.UtcNow)throw new IOException();
    pending.Remove(id);
   }
   int size=body.Length-32;
   byte[] signature;
   using(var h=new HMACSHA256(https?secureAuth:auth))signature=h.ComputeHash(body,0,size);
   int diff=0;for(int i=0;i<32;i++)diff|=signature[i]^body[size+i];
   if(diff!=0)throw new IOException();
   using(var a=Aes.Create()){
    a.Key=https?secureAes:aes;a.IV=body.Skip(32).Take(16).ToArray();
    byte[] plain=a.CreateDecryptor().TransformFinalBlock(body,48,size-48);
    var req=Json().Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(plain));
    if(stopped||!new[]{"get","ack","rename","sheets","replaceBase","replace"}.Contains(req["op"]))throw new IOException();
    byte[] reply=Encoding.UTF8.GetBytes(ProcessRequest(req));
    if(req["op"]=="reload"||req["op"]=="rename"||req["op"]=="put"||req["op"]=="ack")
     desk.BeginInvoke((Action)(()=>{if(!desk.IsDisposed){desk.status.Text="iPhone 已连接  ·  "+DateTime.Now.ToString("HH:mm:ss");desk.OnArrival(req["op"]=="put"?req["receivedPath"]:null);}}));
    a.GenerateIV();var b=Join(a.IV,a.CreateEncryptor().TransformFinalBlock(reply,0,reply.Length));
    return Join(b,Mac(Join(nonce,new byte[]{2},b),https));
   }
  }
  static byte[] Asset(string file){
   using(var s=typeof(Desk).Assembly.GetManifestResourceStream(file))return Read(s,(int)s.Length);
  }
  void Handle(TcpClient client,bool https){
   if(!PrivateIP(((IPEndPoint)client.Client.RemoteEndPoint).Address))return;
   client.ReceiveTimeout=client.SendTimeout=20000;
   Stream transport=client.GetStream();
   if(https){
    var ssl=new System.Net.Security.SslStream(transport,false);
    ssl.AuthenticateAsServer(Tls.Server,false,System.Security.Authentication.SslProtocols.Tls12,false);
    transport=ssl;
   }
   string origin=https?SecureOrigin:Origin;
   using(var stream=new BufferedStream(transport,16384)){
    try{
     var header=new StringBuilder();
     for(int i=0,last=0;;i++){
      int ch=stream.ReadByte();if(ch<0||i>=16384)throw new IOException();
      header.Append((char)ch);last=last<<8|ch;if(last==0x0d0a0d0a)break;
     }
     string[] lines=header.ToString().Split(new[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);
     var parts=lines[0].Split(' ');string path=parts[1].Split('?')[0];
     var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
     foreach(string line in lines.Skip(1)){
      int i=line.IndexOf(':');if(i<1)throw new IOException();
      headers.Add(line.Substring(0,i),line.Substring(i+1).Trim());
     }
     if((https?"https://":"http://")+headers["Host"]!=origin||headers.ContainsKey("Transfer-Encoding"))throw new IOException();
     string mime="application/octet-stream";byte[] content;
     if(parts[0]=="GET"){
      switch(path){
       case "/fieldlink.cer":
        if(Tls==null)throw new IOException();
        content=Tls.Certificate;mime="application/x-x509-ca-cert";break;
       case "/manifest.webmanifest":content=Asset("iphone.manifest");mime="application/manifest+json";break;
       case "/sw.js":content=Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Asset("iphone.worker")).Replace("@VERSION@",Encoding.ASCII.GetString(Asset("iphone.version")).Trim()));mime="application/javascript";break;
       case "/":case "/index.html":content=Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Asset("iphone.html")).Replace("@VERSION@",Encoding.ASCII.GetString(Asset("iphone.version")).Trim()));mime="text/html; charset=utf-8";break;
       case "/app.js":case "/crypto.js":content=Asset(path.Substring(1));mime="text/javascript; charset=utf-8";break;
       case "/app.css":content=Asset("app.css");mime="text/css; charset=utf-8";break;
       case "/huashi.png":case "/icon.png":case "/apple-touch-icon.png":content=Asset(path=="/huashi.png"?"huashi.png":"cloud.png");mime="image/png";break;
       case "/version":content=Asset("iphone.version");mime="text/plain";break;
       case "/license":content=Asset("iphone.license");mime="text/plain";break;
       default:Reply(stream,"404 Not Found",mime,new byte[0]);return;
      }
     }else if(parts[0]=="POST"&&headers["Origin"]==origin&&headers["X-FieldLink"]=="1"){
      int count=headers.ContainsKey("Content-Length")?int.Parse(headers["Content-Length"]):0;
      if(path=="/hello"&&count==0)content=Challenge(https);
      else if(path=="/sync"&&count>=96&&count<=24000000)content=SyncRequest(Read(stream,count),https);
      else throw new IOException();
     }else throw new IOException();
     Reply(stream,"200 OK",mime,content);
    }catch{Reply(stream,"400 Bad Request","text/plain",new byte[0]);}
   }
  }
  static void Reply(Stream s,string status,string mime,byte[] data){
   const string cache="no-store";
   var header="HTTP/1.1 "+status+"\r\nContent-Type: "+mime+"\r\nContent-Length: "+data.Length+
    "\r\nCache-Control: "+cache+"\r\nConnection: close\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' blob: data:; connect-src 'self'; worker-src 'self'; manifest-src 'self'; base-uri 'none'; frame-ancestors 'none'; form-action 'none'\r\n\r\n";
   Write(s,Encoding.ASCII.GetBytes(header));if(data.Length>0)Write(s,data);s.Flush();
  }
 }
}
