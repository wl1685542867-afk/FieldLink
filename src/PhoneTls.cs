using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

partial class Desk {
 // The only persistent private key is the server's. A fresh, one-use issuer signs
 // one IP-specific certificate. Nothing is installed in a Windows trust store.
 sealed class PhoneTls {
  public readonly X509Certificate2 Server;
  public readonly byte[] Certificate;
  public readonly string Fingerprint,Name;
  static CertificateRequest Request(string name,RSA key,bool ca){
   var req=new CertificateRequest("CN="+name,key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
   req.CertificateExtensions.Add(new X509BasicConstraintsExtension(ca,ca,0,true));
   req.CertificateExtensions.Add(new X509KeyUsageExtension(ca?X509KeyUsageFlags.KeyCertSign|X509KeyUsageFlags.CrlSign:
    X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));
   req.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(req.PublicKey,false));
   return req;
  }
  static byte[] Generate(IPAddress address){
   using(var issuerKey=new RSACng(2048))
   using(var leafKey=new RSACng(2048)){
    var now=DateTimeOffset.UtcNow.AddHours(-1);
    var ca=Request("FieldLink Offline "+BitConverter.ToString(RandomBytes(5)).Replace("-",""),issuerKey,true);
    using(var issuer=ca.CreateSelfSigned(now,now.AddDays(800))){
     var req=Request("FieldLink "+address,leafKey,false);
     var alt=new SubjectAlternativeNameBuilder();alt.AddIpAddress(address);
     req.CertificateExtensions.Add(alt.Build());
     req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection{new Oid("1.3.6.1.5.5.7.3.1")},false));
     using(var leaf=req.Create(issuer,now,now.AddDays(790),RandomBytes(16)))
     using(var signed=leaf.CopyWithPrivateKey(leafKey)){
      var cert=issuer.Export(X509ContentType.Cert);
      byte[] pfx=signed.Export(X509ContentType.Pfx,"");
      try{return Join(BitConverter.GetBytes(cert.Length),cert,ProtectedData.Protect(pfx,Encoding.ASCII.GetBytes(address.ToString()),DataProtectionScope.CurrentUser));}
      finally{Array.Clear(pfx,0,pfx.Length);}
     }
    }
   }
  }
  public PhoneTls(IPAddress address){
   var path=Path.Combine(root,"offline-"+address+".bin");
   byte[] file=File.Exists(path)?File.ReadAllBytes(path):Generate(address);
   int n=BitConverter.ToInt32(file,0);
   if(n<=0||n>8192||n+4>=file.Length)throw new InvalidDataException("本机离线证书文件无效");
   Certificate=new byte[n];Buffer.BlockCopy(file,4,Certificate,0,n);
   using(var ca=new X509Certificate2(Certificate))Name=ca.GetNameInfo(X509NameType.SimpleName,false);
   using(var hash=SHA256.Create())Fingerprint=BitConverter.ToString(hash.ComputeHash(Certificate)).Replace("-","");
   byte[] cipher=new byte[file.Length-4-n];Buffer.BlockCopy(file,4+n,cipher,0,cipher.Length);
   byte[] pfx=ProtectedData.Unprotect(cipher,Encoding.ASCII.GetBytes(address.ToString()),DataProtectionScope.CurrentUser);
   try{Server=new X509Certificate2(pfx,"",X509KeyStorageFlags.UserKeySet);}
   finally{Array.Clear(pfx,0,pfx.Length);}
   if(!Server.HasPrivateKey)throw new InvalidDataException("无法加载 iPhone 安全连接");
   if(!File.Exists(path))ReplaceFile(path,file);
  }
 }
}
