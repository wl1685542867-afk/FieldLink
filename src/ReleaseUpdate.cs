using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Text;
using System.Net;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Desk {
 const string DesktopVersion="1.23";
 const string ReleaseRepo="wl1685542867-afk/FieldLink";
 const string Endpoint="https://github.com/"+ReleaseRepo+"/releases/";
 static readonly string[] PackageFiles={"FieldLink.apk","update.json","使用说明.txt","FieldLink.exe"};
 sealed class Envelope{public string payload{get;set;}public string signature{get;set;}}
 sealed class ReleaseInfo{
  public string version{get;set;} public int code{get;set;}
  public string archive{get;set;} public string sha256{get;set;}
 }
 static string Digest(byte[] bytes){
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
 }
 static ReleaseInfo VerifyFeed(byte[] bytes){
  var envelope=Json().Deserialize<Envelope>(Encoding.UTF8.GetString(bytes));
  var payload=Convert.FromBase64String(envelope.payload);
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;rsa.FromXmlString(ReleaseKey);
   if(!rsa.VerifyData(payload,"SHA256",Convert.FromBase64String(envelope.signature)))throw new InvalidDataException("更新清单签名无效。");
  }
  var info=Json().Deserialize<ReleaseInfo>(Encoding.UTF8.GetString(payload));
  if(new Version(info.version).ToString()!=info.version||info.archive.Length!=64||info.sha256.Length!=64||info.code<=0)throw new InvalidDataException("更新清单格式错误。");
  return info;
 }
 static byte[] DownloadAsset(string tag,string name,int limit){
  // The standalone Framework compiler defaults to TLS 1.0 without an app.config.
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var request=(HttpWebRequest)WebRequest.Create(Endpoint+(tag=="latest"?"latest/download/":"download/v"+tag+"/")+name);
  request.UserAgent="FieldLink/"+DesktopVersion;request.Timeout=30000;request.ReadWriteTimeout=30000;
  request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  using(var response=(HttpWebResponse)request.GetResponse()){
   if(response.ResponseUri.Scheme!="https"||response.ContentLength>limit)throw new InvalidDataException("下载地址或大小异常。");
   using(var input=response.GetResponseStream())using(var output=new MemoryStream()){
    var block=new byte[32768];int n;
    while((n=input.Read(block,0,block.Length))>0){
     if(output.Length+n>limit)throw new InvalidDataException("更新文件过大。");
     output.Write(block,0,n);
    }
    return output.ToArray();
   }
  }
 }
 static ReleaseInfo VerifyArchive(byte[] feed,byte[] zip,string installed){
  var info=VerifyFeed(feed);
  if(new Version(info.version)<=new Version(installed))throw new InvalidDataException("不能安装相同或更早的版本。");
  if(Digest(zip)!=info.archive)throw new InvalidDataException("安装包校验失败。");
  return info;
 }
 static void Unpack(byte[] feed,byte[] zip,string to,string installed){
  var info=VerifyArchive(feed,zip,installed);
  using(var archive=new ZipArchive(new MemoryStream(zip),ZipArchiveMode.Read)){
   if(archive.Entries.Count!=PackageFiles.Length)throw new InvalidDataException("安装包内容不完整。");
   foreach(string name in PackageFiles){
    var entry=archive.GetEntry(name);
    if(entry==null||entry.Length<=0||entry.Length>64000000)throw new InvalidDataException("无效文件 "+name);
    using(var input=entry.Open())using(var output=new FileStream(Path.Combine(to,name),FileMode.CreateNew))input.CopyTo(output);
   }
  }
  var mobile=Json().Deserialize<ReleaseInfo>(File.ReadAllText(Path.Combine(to,"update.json")));
  if(mobile.version!=info.version||mobile.code!=info.code||mobile.sha256!=info.sha256||Digest(File.ReadAllBytes(Path.Combine(to,"FieldLink.apk")))!=info.sha256)throw new InvalidDataException("安卓安装包与清单不一致。");
 }
 static void SwapRelease(string folder,string extracted){
  int replaced=0;
  try{
   foreach(string file in PackageFiles){
    string dest=Path.Combine(folder,file),src=Path.Combine(extracted,file);
    if(File.Exists(dest))File.Replace(src,dest,src+".old");else File.Move(src,dest);
    replaced++;
   }
  }catch{
   for(int i=replaced-1;i>=0;i--){
    string dest=Path.Combine(folder,PackageFiles[i]),backup=Path.Combine(extracted,PackageFiles[i]+".old");
    if(File.Exists(backup))File.Replace(backup,dest,null);else File.Move(dest,Path.Combine(extracted,PackageFiles[i]));
   }
   throw;
  }
 }
 // The installer is a copy of this trusted executable in a fresh sibling of the backup.
 static void InstallRelease(string pid){
  var pending=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
  Guid id;
  if(!pending.Name.StartsWith("upgrade-")||!Guid.TryParseExact(pending.Name.Substring(8),"N",out id)||pending.Parent==null)return;
  string folder=pending.Parent.FullName,target=Path.Combine(folder,"FieldLink.exe");
  try{
   int n=int.Parse(pid);
   Process parent=null;
   try{parent=Process.GetProcessById(n);}catch(ArgumentException){}
   if(parent!=null&&!parent.WaitForExit(20000))throw new IOException("请关闭随拍单后重试。");
   if(Digest(File.ReadAllBytes(target))!=Digest(File.ReadAllBytes(Application.ExecutablePath)))throw new IOException("原程序已变更，本次更新已取消。");
   string dir=Directory.CreateDirectory(Path.Combine(pending.FullName,"files")).FullName;
   Unpack(File.ReadAllBytes(Path.Combine(pending.FullName,"release.json")),File.ReadAllBytes(Path.Combine(pending.FullName,"package.zip")),dir,DesktopVersion);
   SwapRelease(folder,dir);
   Process.Start(new ProcessStartInfo(target){WorkingDirectory=folder});
  }catch(Exception e){MessageBox.Show("更新未完成，请重新打开照片库。\r\n"+e.Message,"随拍单");}
 }
 bool AutoUpdates{
  get{return !File.Exists(Path.Combine(root,"no-auto-update"));}
  set{string path=Path.Combine(root,"no-auto-update");if(value)File.Delete(path);else File.WriteAllText(path,"off");}
 }
 bool checking;
 void WatchUpdates(){
  var t=new System.Windows.Forms.Timer{Interval=8000};
  t.Tick+=(o,e)=>{
   t.Interval=12*60*60*1000;
   if(AutoUpdates)CheckRelease(this,false);
  };
  Shown+=(o,e)=>t.Start();Disposed+=(o,e)=>t.Dispose();
 }
 static bool Transferring(){
  return System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections()
   .Any(c=>c.LocalEndPoint.Port>=port&&c.LocalEndPoint.Port<=port+2&&c.State==System.Net.NetworkInformation.TcpState.Established);
 }
 async void CheckRelease(Form owner,bool manual){
  if(checking){if(manual)MessageBox.Show(owner,"正在检查或下载更新。","随拍单");return;}
  checking=true;bool accepted=false;
  try{
   byte[] feed=await Task.Run(()=>DownloadAsset("latest","release.json",16384));
   var info=VerifyFeed(feed);
   if(owner.IsDisposed||!owner.Visible||!manual&&(!Enabled||!AutoUpdates||viewer!=null||photoPopup||grid.Selecting))return;
   if(new Version(info.version)<=new Version(DesktopVersion)){
    if(manual)MessageBox.Show(owner,"当前已是最新版本 "+DesktopVersion,"随拍单");return;
   }
   if(MessageBox.Show(owner,"发现随拍单 "+info.version+"，当前版本 "+DesktopVersion+"。\r\n下载并校验后将重新启动电脑端，同时更新手机安装包和 iPhone 离线资源。请先保存工作。","随拍单更新",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
   accepted=true;status.Text="正在下载更新…";
   byte[] zip=await Task.Run(()=>DownloadAsset(info.version,"FieldLink-"+info.version+".zip",32000000));
   VerifyArchive(feed,zip,DesktopVersion);
   if(owner.IsDisposed||!owner.Visible||!owner.Enabled||viewer!=null||photoPopup||grid.Selecting||Transferring())throw new IOException("窗口或传输正在使用中，请稍后重新检查更新。");
   string path=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"upgrade-"+Guid.NewGuid().ToString("N"))).FullName;
   File.WriteAllBytes(Path.Combine(path,"release.json"),feed);
   File.WriteAllBytes(Path.Combine(path,"package.zip"),zip);
   string helper=Path.Combine(path,"installer.exe");File.Copy(Application.ExecutablePath,helper);
   Process.Start(new ProcessStartInfo(helper,"--install-release "+Process.GetCurrentProcess().Id){WorkingDirectory=path,UseShellExecute=false});
   if(owner!=this)owner.DialogResult=DialogResult.Cancel;
   BeginInvoke((Action)Close);
  }catch(Exception ex){
   if(accepted&&!IsDisposed)status.Text="更新未完成";
   if((manual||accepted)&&!owner.IsDisposed)MessageBox.Show(owner,"无法完成更新。\r\n"+ex.Message,"随拍单",MessageBoxButtons.OK,MessageBoxIcon.Warning);
  }finally{checking=false;}
 }
}
