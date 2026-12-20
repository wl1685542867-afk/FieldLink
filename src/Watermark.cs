using System;
using System.IO;
using System.Text;
using System.Xml;

internal static class Watermark {
 const string Namespace="urn:fieldlink:watermark:1.0";
 static readonly byte[] Header=Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0");

 // Inspect only length-delimited metadata before the scan. Never search JPEG pixel data.
 internal static string Read(Stream input){bool packet;return Read(input,out packet);}
 // EXIF APP1 offsets are relative to the TIFF header, not the enclosing JPEG.
 static DateTime? OriginalDate(byte[] bytes){
  if(bytes.Length<14||Encoding.ASCII.GetString(bytes,0,6)!="Exif\0\0")return null;
  bool little=bytes[6]==73&&bytes[7]==73;
  if(!little&&(bytes[6]!=77||bytes[7]!=77))return null;
  Func<int,int> word=p=>little?bytes[p]+256*bytes[p+1]:256*bytes[p]+bytes[p+1];
  Func<int,long> number=p=>little?word(p)+65536L*word(p+2):65536L*word(p)+word(p+2);
  if(word(8)!=42)return null;
  long offset=6+number(10);
  for(int pass=0;pass<2;pass++){
   if(offset<14||offset>bytes.Length-2)return null;
   int count=word((int)offset),pos=(int)offset+2;
   offset=0;
   for(int i=0;i<count&&pos<=bytes.Length-12;i++,pos+=12){
    int tag=word(pos),kind=word(pos+2);
    if(pass==0&&tag==0x8769&&kind==4&&number(pos+4)==1){offset=6+number(pos+8);break;}
    if(tag!=0x9003||kind!=2||number(pos+4)<19)continue;
    long start=6+number(pos+8);
    if(start<14||start>bytes.Length-19)continue;
    DateTime value;
    if(DateTime.TryParseExact(Encoding.ASCII.GetString(bytes,(int)start,19),"yyyy:MM:dd HH:mm:ss",
      System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out value))return value.Date;
   }
  }
  return null;
 }
 static string Read(Stream input,out bool packetFound){DateTime? date;return Read(input,out packetFound,out date);}
 internal static string Read(Stream input,out bool packetFound,out DateTime? date){
  date=null;string stamp=null;
  packetFound=false;
  try{
   if(input.ReadByte()!=255||input.ReadByte()!=216)return null;
   for(int i=0;i<128&&input.ReadByte()==255;i++){
    int marker;do{marker=input.ReadByte();}while(marker==255&&input.Position<8388608);
    if(marker<0||marker==255||marker==218||marker==217)break;
    int hi=input.ReadByte(),lo=input.ReadByte();
    int n=hi*256+lo-2;
    if(lo<0||n<0||n>input.Length-input.Position)break;
    if(marker!=225||n<=Header.Length){input.Seek(n,SeekOrigin.Current);continue;}
    byte[] data=new byte[n];
    for(int offset=0;offset<n;){
     int read=input.Read(data,offset,n-offset);if(read<=0)return null;
     offset+=read;
    }
    if(data[0]==69&&!date.HasValue)date=OriginalDate(data);
    bool match=true;
    for(int j=0;j<Header.Length;j++)if(data[j]!=Header[j]){match=false;break;}
    if(!match)continue;
    packetFound=true;
    var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65535};
    using(var packet=new MemoryStream(data,Header.Length,n-Header.Length,false))
    using(var reader=XmlReader.Create(packet,settings)){
     while(reader.Read()){
      if(reader.NodeType!=XmlNodeType.Element||reader.LocalName!="Watermark"||reader.NamespaceURI!=Namespace)continue;
      string value=reader.ReadElementContentAsString();
      if(!string.IsNullOrWhiteSpace(value)){stamp=value;break;}
     }
    }
   }
  }catch(XmlException){}catch(IOException){}catch(InvalidOperationException){}catch(ArgumentException){}
  return stamp;
 }
 // Write metadata only to an exported copy of a legacy JPEG. Keep existing XMP intact.
 internal static void Export(string original,string source,string dest){
  var stamp=Sidecar(original);
  if(!string.IsNullOrWhiteSpace(stamp)&&stamp!="未开启"){
   using(var input=File.OpenRead(source)){
    bool packet;
    Read(input,out packet);
    input.Position=0;
    if(!packet&&input.ReadByte()==255&&input.ReadByte()==216){
     string text=System.Security.SecurityElement.Escape(stamp.Replace("\r\n","\n"));
     string start="<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">"+
      "<rdf:Description rdf:about=\"\" xmlns:fl=\""+Namespace+"\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\">"+
      "<fl:Watermark>"+text+"</fl:Watermark>";
     string description="<dc:description><rdf:Alt><rdf:li xml:lang=\"x-default\">"+text+"</rdf:li></rdf:Alt></dc:description>";
     string end="</rdf:Description></rdf:RDF></x:xmpmeta>";
     byte[] xml=Encoding.UTF8.GetBytes(start+description+end);
     if(xml.Length+Header.Length>65533)xml=Encoding.UTF8.GetBytes(start+end);
     int length=xml.Length+Header.Length+2;
     if(length>65535)throw new InvalidDataException("水印内容超出 JPEG 可写入的长度。");
     int pos=2;
     if(input.ReadByte()==255&&input.ReadByte()==224){
      int n=input.ReadByte()*256+input.ReadByte();
      if(n>=2&&n+4<input.Length)pos=n+4;
     }
     input.Position=0;
     using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write)){
      for(int i=0;i<pos;i++)output.WriteByte((byte)input.ReadByte());
      output.WriteByte(255);output.WriteByte(225);
      output.WriteByte((byte)(length>>8));output.WriteByte((byte)length);
      output.Write(Header,0,Header.Length);output.Write(xml,0,xml.Length);
      input.CopyTo(output);
     }
     return;
    }
   }
  }
  File.Copy(source,dest);
 }
 internal static string Sidecar(string path){
  try{
   var file=new FileInfo(path+".stamp");
   if(file.Exists&&file.Length<=262144){
    using(var stream=file.Open(FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
    using(var reader=new StreamReader(stream))return reader.ReadToEnd();
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return null;
 }
}
