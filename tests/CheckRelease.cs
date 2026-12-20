using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;

class CheckRelease {
 static Type desk;
 static object Call(string name,params object[] args){
  return desk.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
 }
 static void Reject(byte[] feed,byte[] zip,string version) {
  try{Call("VerifyArchive",feed,zip,version);}
  catch(TargetInvocationException ex){if(ex.InnerException is InvalidDataException)return;throw;}
  throw new Exception("Unsafe release accepted");
 }
 static void CheckOnline(byte[] feed,byte[] zip,string version){
  var online=(byte[])Call("DownloadAsset","latest","release.json",16384);
  Call("VerifyFeed",(object)online);
  if(!online.SequenceEqual(feed))throw new Exception("Latest public release does not match staged release");
  var archive=(byte[])Call("DownloadAsset",version,"FieldLink-"+version+".zip",32000000);
  Call("VerifyArchive",online,archive,"1.0");
  var apk=(byte[])Call("DownloadAsset",version,"FieldLink.apk",24000000);
  if(!archive.SequenceEqual(zip)||!apk.SequenceEqual(File.ReadAllBytes("stage/FieldLink.apk")))throw new Exception("Public downloads differ from tested artifacts");
  Console.WriteLine("PASS public release.json, ZIP, APK via desktop updater");
 }
 static void Main(string[] args){
  try{Run(args);}catch(Exception e){
   Console.Error.WriteLine(e.GetBaseException().Message);
   Environment.ExitCode=1;
  }
 }
 static void Run(string[] args){
  desk=Assembly.LoadFile(Path.GetFullPath("stage/FieldLink.exe")).GetType("Desk");
  byte[] feed=File.ReadAllBytes("stage/release.json");
  var info=Call("VerifyFeed",(object)feed);
  string version=(string)info.GetType().GetProperty("version").GetValue(info,null);
  var zip=File.ReadAllBytes("FieldLink-"+version+".zip");
  if(args.Contains("--online"))CheckOnline(feed,zip,version);
  var bad=(byte[])zip.Clone();bad[90]^=1;
  var json=new JavaScriptSerializer();
  var wrapper=json.Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(feed));
  var sig=Convert.FromBase64String(wrapper["signature"]);sig[0]^=1;
  wrapper["signature"]=Convert.ToBase64String(sig);
  Reject(Encoding.UTF8.GetBytes(json.Serialize(wrapper)),zip,"1.0");
  Reject(feed,bad,"1.0");Reject(feed,zip,version);Reject(feed,zip,"99.0");
  var root="obj/update-test-"+Guid.NewGuid().ToString("N");
  var files=new[]{"FieldLink.apk","FieldLink.exe","update.json","使用说明.txt"};
  var dest=Directory.CreateDirectory(root+"/installed").FullName+"/";
  string unpack=Directory.CreateDirectory(root+"/extract").FullName;
  Call("Unpack",feed,zip,unpack,"1.0");
  foreach(var f in files)File.WriteAllText(dest+f,"old");
  bool rolled=false;
  using(var locked=File.Open(dest+"FieldLink.exe",FileMode.Open,FileAccess.Read,FileShare.None)){
   try{Call("SwapRelease",dest,unpack);}catch(TargetInvocationException ex){if(!(ex.InnerException is IOException))throw;rolled=true;}
  }
  if(!rolled||files.Any(f=>File.ReadAllText(dest+f)!="old"))throw new Exception("Rollback failed");
  unpack=Directory.CreateDirectory(root+"/retry").FullName;
  Call("Unpack",feed,zip,unpack,"1.0");Call("SwapRelease",dest,unpack);
  foreach(var f in files)if(!File.ReadAllBytes("stage/"+f).SequenceEqual(File.ReadAllBytes(dest+f))||File.ReadAllText(unpack+"/"+f+".old")!="old")throw new Exception(f);
  Console.WriteLine("PASS "+version+" RSA signature, tamper, same and downgrade rejection, archive integrity, rollback after locked exe, installation and backup");
 }
}
