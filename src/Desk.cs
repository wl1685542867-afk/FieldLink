using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;

partial class Desk : Form {
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FieldLink");
 static string inbox=Path.Combine(root,"单据"), queue=Path.Combine(root,"发件箱");
 static byte[] enc,mac;
 static object gate=new object();
 const int port=38571;
 static byte[] RandomBytes(int n){var b=new byte[n];using(var r=RandomNumberGenerator.Create())r.GetBytes(b);return b;}
 static byte[] Sign(byte[] b){using(var h=new HMACSHA256(mac))return h.ComputeHash(b);}
 static byte[] Read(Stream s,int n){
 if(n<1||n>24000000)throw new IOException();
 var b=new byte[n];for(int i=0;i<n;){int k=s.Read(b,i,n-i);if(k==0)throw new IOException();i+=k;}return b;}
 static void Write(Stream s,byte[] b){s.Write(b,0,b.Length);}
 static byte[] Join(params byte[][] arr){var b=new byte[arr.Sum(a=>a.Length)];int i=0;foreach(var a in arr){Buffer.BlockCopy(a,0,b,i,a.Length);i+=a.Length;}return b;}
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=24000000};}
 static string Valid(string v){return Guid.ParseExact(v,"N").ToString("N");}
 static void Save(string path,byte[] b){
 if(File.Exists(path))return;
 File.WriteAllBytes(path+".part",b);File.Move(path+".part",path);}
 static string Update(bool download){
 string folder=AppDomain.CurrentDomain.BaseDirectory;
 string manifest=Path.Combine(folder,"update.json"),apk=Path.Combine(folder,"FieldLink.apk");
 if(!File.Exists(manifest)||!File.Exists(apk))return "{\"ok\":true,\"missing\":true}";
 var data=Json().Deserialize<Dictionary<string,object>>(File.ReadAllText(manifest));
 data["ok"]=true;
 if(download){
 byte[] bytes=File.ReadAllBytes(apk);
 using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")!=(string)data["sha256"])throw new IOException();
 data["apk"]=Convert.ToBase64String(bytes);}
 return Json().Serialize(data);}
 static void ReplaceFile(string path,byte[] bytes){
  string tmp=path+".new";File.WriteAllBytes(tmp,bytes);
  if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 static void ReplacePhoto(Dictionary<string,string> d){
  string sheet=Valid(d["sheet"]),id=Valid(d["id"]),rev=Valid(d["revision"]);
  byte[] bytes=Convert.FromBase64String(d["jpg"]);
  if(bytes.Length<4||bytes.Length>14000000||bytes[0]!=255||bytes[1]!=216)throw new IOException();
  string target=folders.Select(folder=>Path.Combine(folder,sheet,id+".jpg")).FirstOrDefault(File.Exists);
  if(target==null)target=Path.Combine(inbox,sheet,id+".jpg");
  string dir=Path.GetDirectoryName(target);Directory.CreateDirectory(dir);
  string stage=target+".base.pending",version=target+".rev";
  if(File.Exists(version)&&File.ReadAllText(version)==rev){d["op"]="duplicate";return;}
  if(d["op"]=="replaceBase"){
   ReplaceFile(stage,bytes);ReplaceFile(stage+".id",Encoding.ASCII.GetBytes(rev));return;
  }
  string title=d["title"].Trim(),note=d["note"],stamp=d["stamp"];
  if(title.Length<1||title.Length>120||note.Length>4000||stamp.Length>65536)throw new IOException();
  bool exists=File.Exists(target);
  if(d.ContainsKey("withBase")){
   if(!File.Exists(stage)||File.ReadAllText(stage+".id")!=rev)throw new IOException();
   ReplaceFile(target+".base",File.ReadAllBytes(stage));
   // Keep the staged base until the photo revision is committed, so retries work.
  }
  Save(Path.Combine(dir,"单据.txt"),Encoding.UTF8.GetBytes(title+"\r\n"+note));
  ReplaceFile(target+".stamp",Encoding.UTF8.GetBytes(stamp));
  ReplaceFile(target,bytes);
  ReplaceFile(version,Encoding.ASCII.GetBytes(rev));
  if(d.ContainsKey("withBase")){
   try{File.Delete(stage);File.Delete(stage+".id");}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  d["op"]=exists?"reload":"put";d["receivedPath"]=target;
 }
 static string ProcessRequest(Dictionary<string,string> d){
 lock(gate){
 switch(d["op"]){
 case "version":return Update(false);
 case "download":return Update(true);
 case "sheets":
 bool added=false;
 foreach(var row in Json().Deserialize<Dictionary<string,string>[]>(d["index"])){
  string key=Valid(row["sheet"]),name=row["title"].Trim(),body=row["note"];
  if(name.Length<1||name.Length>120||body.Length>4000)throw new IOException();
  if(folders.Any(folder=>File.Exists(Path.Combine(folder,key,"单据.txt"))))continue;
  string folderPath=Path.Combine(inbox,key);Directory.CreateDirectory(folderPath);
  Save(Path.Combine(folderPath,"单据.txt"),Encoding.UTF8.GetBytes(name+"\r\n"+body));added=true;
 }
 if(added)d["op"]="reload";
 break;
 case "rename":
 string changed=Valid(d["sheet"]),newName=d["title"].Trim();
 if(newName.Length<1||newName.Length>120||newName.Contains("\n")||newName.Contains("\r"))throw new IOException();
 foreach(var folder in folders){
  string info=Path.Combine(folder,changed,"单据.txt");
  if(File.Exists(info)){
   string old=File.ReadAllText(info);int cut=old.IndexOf('\n');
   File.WriteAllText(info+".part",newName+"\r\n"+(cut<0?"":old.Substring(cut+1)),new UTF8Encoding(false));
   File.Replace(info+".part",info,null);
  }
 }
 break;
 case "replaceBase":
 case "replace":ReplacePhoto(d);break;
 case "base":
 case "put":
 string id=Valid(d["id"]),sheet=Valid(d["sheet"]);


 byte[] jpg=Convert.FromBase64String(d["jpg"]);
 if(jpg.Length>14000000||jpg[0]!=255||jpg[1]!=216)throw new IOException();
 string dir=Path.Combine(inbox,sheet);Directory.CreateDirectory(dir);
 string dest=Path.Combine(dir,id+".jpg");
 if(d["op"]=="base"){Save(dest+".base",jpg);break;}
 string title=d["title"].Trim(),note=d["note"];
 if(title.Length<1||title.Length>120||note.Length>4000)throw new IOException();
 if(d.ContainsKey("stamp")){
  if(d["stamp"].Length>65536)throw new IOException();
  Save(dest+".stamp",Encoding.UTF8.GetBytes(d["stamp"]));
 }
 Save(Path.Combine(dir,"单据.txt"),Encoding.UTF8.GetBytes(title+"\r\n"+note));
 if(File.Exists(dest)){d["op"]="duplicate";break;}
 Save(dest,jpg);d["receivedPath"]=dest;
 break;
 case "get":
 var f=Directory.GetFiles(queue,"*.json").OrderBy(File.GetCreationTimeUtc).FirstOrDefault();
 if(f!=null)return File.ReadAllText(f);return "{\"ok\":true,\"layers\":true,\"overwrite\":true}";
 case "ack":
 string file=Path.Combine(queue,Valid(d["id"])+".json");
 if(File.Exists(file))File.Move(file,file+".sent");break;
 default:throw new IOException();}
 return "{\"ok\":true}";}}
 void Serve(TcpClient c){
 using(c){
 c.ReceiveTimeout=c.SendTimeout=20000;var s=c.GetStream();
 byte[] nonce=RandomBytes(32);Write(s,Join(nonce,Sign(nonce)));
 byte[] b=Read(s,IPAddress.NetworkToHostOrder(BitConverter.ToInt32(Read(s,4),0)));
 byte[] tag=Read(s,32),expected=Sign(Join(nonce,new byte[]{1},b));
 int diff=0;for(int i=0;i<32;i++)diff|=tag[i]^expected[i];if(diff!=0)throw new IOException();
 using(var a=Aes.Create()){
 a.Key=enc;a.IV=b.Take(16).ToArray();
 byte[] data=a.CreateDecryptor().TransformFinalBlock(b,16,b.Length-16);
 var req=Json().Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(data));
 byte[] reply=Encoding.UTF8.GetBytes(ProcessRequest(req));
 a.GenerateIV();b=Join(a.IV,a.CreateEncryptor().TransformFinalBlock(reply,0,reply.Length));
 Write(s,BitConverter.GetBytes(IPAddress.HostToNetworkOrder(b.Length)));Write(s,b);Write(s,Sign(Join(nonce,new byte[]{2},b)));
 BeginInvoke((Action)delegate{status.Text="已连接  ·  "+DateTime.Now.ToString("HH:mm:ss")+"    待发 "+Directory.GetFiles(queue,"*.json").Length+" 条";if(req["op"]=="reload"||req["op"]=="rename"||req["op"]=="put")OnArrival(req["op"]=="put"?req["receivedPath"]:null);});
 }}}
 void StartServer(bool test){
 var ip=test?IPAddress.Loopback:IPAddress.Any;
 var listener=new TcpListener(ip,port);listener.Start();
 var udp=new UdpClient(new IPEndPoint(ip,port));
 Task.Run(()=>{while(true){try{IPEndPoint ep=null;var b=udp.Receive(ref ep);if(Encoding.ASCII.GetString(b)=="FIELDLINK1")udp.Send(b,b.Length,ep);}catch(SocketException){Thread.Sleep(200);}}});
 Task.Run(()=>{var slots=new SemaphoreSlim(4);while(true){slots.Wait();var c=listener.AcceptTcpClient();Task.Run(()=>{try{Serve(c);}catch(Exception ex){if(test)Console.Error.WriteLine(ex.Message);}finally{slots.Release();}});}});
 }

 internal class Entry {
  public StampRecord record;
  public string stampKey;
  public string path,sheet,title,note,key;
  public DateTime time;
  public long bytes,modified;
  public bool local,layer;
  public string Star{get{return path+".star";}}
  public bool starred;
 }
 List<Entry> all=new List<Entry>(),shown=new List<Entry>();
 Entry current;
 string scope="",pairCode;
 bool updating,ascending;
 Color side,canvas,muted,accent,hover,field;
 Font small=new Font("Microsoft YaHei UI",9),bold=new Font("Microsoft YaHei UI",11,FontStyle.Bold);
 Panel nav=new SurfacePanel(),center=new SurfacePanel(),inspector=new SurfacePanel(),searchBar=new SurfacePanel();
 TextBox search=new SearchInput{Prompt="搜索照片、单据、水印",AccessibleName="搜索照片、单据、水印"};
 Label heading=new Label(),counter=new Label(),details=new Label(),hint=new Label(),status=new Label();MemoBox memo=new MemoBox();
 PictureBox photo=new PictureBox();
 internal readonly FolderList list=new FolderList();
 Button favorite,order,folderBtn,importBtn;
 TrackBar zoom=new TrackBar();
 Gallery grid;
 internal class Section{public string note="";public int depth,total;public DateTime created;public bool branch;public string key,title,icon,dir;public int count;public DateTime latest;public bool today,fresh,unsorted;}
 static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
 static void Fill(Graphics g,Color c,Rectangle r){using(var b=new SolidBrush(c))g.FillRectangle(b,r);}
 static void WriteLine(Graphics g,string s,Font f,Color color,Rectangle r,TextFormatFlags flags=TextFormatFlags.Left){
  TextRenderer.DrawText(g,s,f,r,color,flags|TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
 }
 static Bitmap Decode(string path,int limit){
  using(var im=Image.FromFile(path)){
   double scale=Math.Min(1,limit/(double)Math.Max(im.Width,im.Height));
   return new Bitmap(im,Math.Max(1,(int)(im.Width*scale)),Math.Max(1,(int)(im.Height*scale)));
  }
 }
 partial class Gallery:ScrollSurface{
  Desk d;
  public int target=196;
  int cols=1,cw=200,rh=180;
  public Gallery(Desk owner){
   d=owner;AccessibleName="照片网格";DoubleBuffered=true;ResizeRedraw=true;TabStop=true;
   InitSelection();
   Resize+=(o,e)=>Arrange(false);
  }
  public void Arrange(bool reset){
   int first=ScrollOffset/rh*cols;
   double fraction=(ScrollOffset%rh)/(double)rh;
   int width=Math.Max(100,Width-34);cols=Math.Max(1,width/(target+12));cw=width/cols;rh=cw*3/4+51;
   hotIndex=-1;SetExtent(((d.shown.Count+cols-1)/cols)*rh+16);
   ScrollOffset=reset?0:first/cols*rh+(int)Math.Round(fraction*rh);Invalidate();
  }
  protected override int WheelLine{get{return Math.Max(28,Math.Min(54,rh/6));}}
  int hotIndex=-1;
  void HoverTile(int i){
   if(hotIndex==i)return;
   int old=hotIndex;hotIndex=i;
   foreach(int k in new[]{old,i})if(k>=0){var box=Tile(k);box.Offset(0,-ScrollOffset);box.Inflate(8,8);Invalidate(box);}
  }
  protected override void OnMouseMove(MouseEventArgs e){
   HoverTile(e.Button==MouseButtons.None&&!Sliding?Hit(e.Location):-1);base.OnMouseMove(e);
  }
  protected override void OnMouseLeave(EventArgs e){HoverTile(-1);base.OnMouseLeave(e);}
  protected override void Scrolled(){
   if(drawing)DrawTo(PointToClient(Cursor.Position));
   else hotIndex=IsHandleCreated&&!Selecting?Hit(PointToClient(Cursor.Position)):-1;
  }
  protected override void OnMouseWheel(MouseEventArgs e){
   if((ModifierKeys&Keys.Control)!=0&&!Selecting){d.WheelZoom(e.Delta);return;}
   if(!dragging&&downIndex<0)base.OnMouseWheel(e);
  }
  int Hit(Point p){
   if(!ClientRectangle.Contains(p)||OnTrack(p))return -1;
   int x=p.X-16,y=p.Y+ScrollOffset-8;
   if(x<0||y<0||x/cw>=cols)return -1;int i=y/rh*cols+x/cw;
   return i<d.shown.Count&&Tile(i).Contains(new Point(p.X,p.Y+ScrollOffset))?i:-1;
  }
  public void MoveBy(int delta){
   if(d.shown.Count==0)return;
   int i=Math.Max(0,Math.Min(d.shown.Count-1,d.shown.IndexOf(d.current)+delta));
   d.SelectPhoto(d.shown[i]);int y=i/cols*rh+8;
   if(y-ScrollOffset<0)ScrollOffset=y-8;
   else if(y+rh-ScrollOffset>Height)ScrollOffset=y+rh-Height;
  }
  protected override bool ProcessCmdKey(ref Message msg,Keys key){
   if(SelectionKey(key))return true;
   if(key==Keys.Home||key==Keys.End||key==Keys.PageUp||key==Keys.PageDown){
    ScrollOffset=key==Keys.Home?0:key==Keys.End?Limit:ScrollOffset+(key==Keys.PageUp?-1:1)*Math.Max(1,Height-36);return true;
   }
   if(key==Keys.Enter||key==Keys.Space){if(d.picked.Count>1)d.SelectPhoto(d.current);d.Preview();return true;}
   if(key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down){
    MoveBy(key==Keys.Left?-1:key==Keys.Right?1:key==Keys.Up?-cols:cols);return true;}
   return base.ProcessCmdKey(ref msg,key);
  }
  public Action RestoreAnchor(){
   int top=ScrollOffset;int i=top/rh*cols;
   if(top<=0||i>=d.shown.Count)return ()=>{};
   string id=d.shown[i].path;int offset=top%rh;
   return ()=>{int j=d.shown.FindIndex(f=>f.path==id);if(j>=0)ScrollOffset=j/cols*rh+offset;};
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(d.canvas);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   if(d.shown.Count==0){
    int x=ClientSize.Width/2,y=ClientSize.Height/2-12;
    d.EmptyArt(g,x,y);    WriteLine(g,d.indexing&&(d.stampQuery.Active()||d.search.TextLength>0)?"正在读取水印…":d.IsFolder&&!d.HasFilters()?"单据暂无照片":d.all.Count==0?"拖放照片到这里":"没有匹配的照片",d.emptyTitle,d.ForeColor,new Rectangle(0,y+54,ClientSize.Width,30),TextFormatFlags.HorizontalCenter);
    WriteLine(g,d.IsFolder&&d.search.Text.Length==0?"手机同步后会自动显示":d.all.Count==0?"可一次拖入多张照片或整个文件夹":"请更换单据或清空搜索条件",d.small,d.muted,new Rectangle(0,y+87,ClientSize.Width,24),TextFormatFlags.HorizontalCenter);
    return;
   }
   int sy=-ScrollOffset;
   for(int i=Math.Max(0,(-sy-8)/rh*cols);i<d.shown.Count;i++){
    int x=16+i%cols*cw,y=sy+8+i/cols*rh;if(y>Height)break;
    var f=d.shown[i];var r=new Rectangle(x+6,y+6,cw-14,rh-62);
    if(!e.ClipRectangle.IntersectsWith(new Rectangle(x,y,cw,rh)))continue;
    bool picked=d.picked.Contains(f.key),hot=i==hotIndex&&!Selecting;
    var tileColor=picked?d.hover:hot?Blend(d.canvas,d.ForeColor,0.065f):d.canvas;
    if(picked||hot)Soft(g,tileColor,new Rectangle(x,y,cw-2,rh-4),8);
    Fill(g,d.field,r);
    var data=Request(f);Bitmap im=data==null?null:data.bitmap;
    if(im!=null){
     double scale=Math.Min(r.Width/(double)im.Width,r.Height/(double)im.Height);
     int w=(int)(im.Width*scale),h=(int)(im.Height*scale);g.DrawImage(im,r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);
    }else if(data==null)WriteLine(g,"\uEB9F",d.icons,Blend(d.field,d.muted,.42f),r,TextFormatFlags.HorizontalCenter);
    else WriteLine(g,"无法读取",d.small,d.muted,r,TextFormatFlags.HorizontalCenter);
    using(var shape=Rounded(r,5)){
     using(var corners=(System.Drawing.Drawing2D.GraphicsPath)shape.Clone())using(var brush=new SolidBrush(tileColor)){
      corners.AddRectangle(r);g.FillPath(brush,corners);
     }
     using(var border=new Pen(picked?d.accent:Color.FromArgb(26,d.ForeColor),picked?2f:1f))g.DrawPath(border,shape);
    }
    var meta=d.PhotoInfo(f);
    if(d.pending.Contains(f.path)){var tag=new Rectangle(r.Right-45,r.Top+6,38,22);Soft(g,C(0x2574cf),tag,5);WriteLine(g,"新收",d.small,Color.White,tag,TextFormatFlags.HorizontalCenter);}
    if(d.Rating(f)>0)WriteLine(g,new string('★',d.Rating(f)),d.small,Color.Gold,new Rectangle(r.X+34,r.Y+5,r.Width-40,22));
    if(meta.color>0){Soft(g,Color.FromArgb(186,28,30,34),new Rectangle(r.Left+5,r.Top+5,21,21),9);d.Dot(g,meta.color,r.Left+15,r.Top+15,12);}
    if(meta.tags.Length>0){
     var pill=new Rectangle(r.Left+5,r.Bottom-29,Math.Min(r.Width-(picked&&d.picked.Count>1?38:10),TextRenderer.MeasureText(string.Join(" · ",meta.tags),d.small).Width+15),24);
     Soft(g,Color.FromArgb(200,25,26,30),pill,5);WriteLine(g,string.Join(" · ",meta.tags),d.small,Color.White,pill,TextFormatFlags.HorizontalCenter);
    }
    if(picked&&d.picked.Count>1)CheckGlyph(g,r);
    WriteLine(g,(f.starred?"★  ":"")+f.title,d.Font,d.ForeColor,new Rectangle(x+4,r.Bottom+4,cw-12,23));
    WriteLine(g,f.time.ToString("MM-dd  HH:mm")+"   ·   "+SizeText(f.bytes),d.small,picked?d.ForeColor:d.muted,new Rectangle(x+4,r.Bottom+25,cw-12,20));
   }
   PaintMarquee(g);PaintRail(g);
  }
 }
 static string SizeText(long n){return n>=1048576?(n/1048576.0).ToString("0.0")+" MB":Math.Ceiling(n/1024.0)+" KB";}
 void ApplyLook(int index){
  look=index;bool dark=index==2||index==4;
  side=index==4?C(0x3d3e41):index==2?C(0x19342d):index==1?C(0xf6f7f8):Surface(index);
  canvas=index==4?C(0x37383b):index==2?C(0x0d211e):Color.White;
  field=index==4?C(0x2b2c30):index==2?C(0x10241e):C(0xe9eef0);
  muted=dark?C(0xb4b6bc):C(0x526265);accent=index==4?C(0x80b5ff):index==2?C(0x88e8ae):index==3?Header(3):Green;
  hover=index==4?C(0x505155):index==2?C(0x24513c):C(0xdceee7);
  ForeColor=dark?C(0xf2f3f5):C(0x1c2826);BackColor=dark?C(0x505156):C(0xd5dddf);
  nav.BackColor=inspector.BackColor=list.BackColor=side;center.BackColor=grid.BackColor=canvas;
  search.BackColor=searchBar.BackColor=photo.BackColor=field;search.ForeColor=ForeColor;
  foreach(var panel in new[]{nav,center,inspector})foreach(Control c in panel.Controls){
   if(c is Button){var b=(Button)c;b.ForeColor=ForeColor;b.BackColor=panel==center?side:canvas;b.FlatAppearance.MouseOverBackColor=hover;}
   if(c is Label)c.ForeColor=c.Font.Bold?ForeColor:muted;
  }
  BackColor=canvas;bar.BackColor=splitL.BackColor=splitR.BackColor=canvas;
  foreach(Button b in bar.Controls.OfType<Button>()){b.BackColor=side;b.ForeColor=ForeColor;b.FlatAppearance.MouseOverBackColor=hover;}
  markBtn.ForeColor=marked?accent:muted;memo.Rail.BackColor=memo.BackColor=side;memo.ForeColor=muted;
  folderSearch.BackColor=field;folderSearch.ForeColor=ForeColor;
  quick.BackColor=side;quick.Invalidate();classify.Invalidate();sheetRow.Invalidate();photoRow.Invalidate();
  rail.BackColor=canvas;splitL.BackColor=splitR.BackColor=look==4?C(0x46474a):side;
  zoom.BackColor=canvas;favorite.ForeColor=accent;if(picked.Count>1)ShowBatchSummary();list.Invalidate();Invalidate(true);
 }
 Button ActionBtn(Control panel,string name,int x,int y,int w,Action click){
  var b=new Button{Text=name,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=small,UseMnemonic=false};
  b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,34);panel.Controls.Add(b);
  b.Click+=(o,e)=>{try{click();}catch(Exception ex){MessageBox.Show(ex.Message);}};return b;
 }
 Label Caption(Control panel,Label l,string title,int x,int y,int w,int h,Font font){
  l.Text=title;l.Font=font;l.TextAlign=ContentAlignment.MiddleLeft;l.AutoEllipsis=true;l.UseMnemonic=false;l.SetBounds(x,y,w,h);panel.Controls.Add(l);return l;
 }
 Action<string> clipboardWrite=Clipboard.SetText;
 bool CopyCode(){
  try{clipboardWrite(pairCode);return true;}
  catch(System.Runtime.InteropServices.ExternalException){return false;}
 }
 void Pair(){
  using(var dialog=new Form{Text="配对电脑",Font=Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(450,282),StartPosition=FormStartPosition.CenterParent,BackColor=side,ForeColor=ForeColor}){
   Caption(dialog,new Label(),"Android 配对码",20,12,360,32,bold);
   var code=new TextBox{ReadOnly=true,BorderStyle=BorderStyle.None,Text=pairCode,BackColor=field,ForeColor=ForeColor,Font=new Font("Consolas",17),TextAlign=HorizontalAlignment.Center};
   code.SetBounds(20,61,260,36);dialog.Controls.Add(code);
   var result=Caption(dialog,new Label(),"请仅提供给自己的手机",20,98,408,26,small);
   Button copy=null;
   copy=ActionBtn(dialog,"复制配对码",292,56,138,()=>{
    if(CopyCode()){copy.Text="✓ 已复制";result.Text="已复制 16 位配对码";result.ForeColor=accent;}
    else{code.Focus();code.SelectAll();result.Text="剪贴板正忙，请按 Ctrl+C 或重试";copy.Text="重新复制";}
   });
   copy.BackColor=hover;copy.ForeColor=accent;
   Caption(dialog,new Label(),"本机 IPv4  ·  自动发现失败时填写",20,135,405,30,small);
   var ips=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=side,ForeColor=ForeColor,ScrollBars=ScrollBars.Vertical};
   ips.SetBounds(22,169,405,57);dialog.Controls.Add(ips);
   ips.Lines=Dns.GetHostAddresses(Dns.GetHostName()).Where(a=>a.AddressFamily==AddressFamily.InterNetwork).Select(a=>a.ToString()).ToArray();
   var iphone=ActionBtn(dialog,"iPhone   ·   扫码使用",20,233,218,()=>PhoneDialog(dialog));iphone.BackColor=hover;iphone.ForeColor=accent;
   var done=ActionBtn(dialog,"关闭",330,233,100,dialog.Close);
   done.BackColor=canvas;dialog.CancelButton=done;dialog.AcceptButton=copy;
   dialog.Shown+=(o,e)=>copy.Focus();dialog.ShowDialog(this);
  }
 }  Panel bar=new SurfacePanel(),splitL=new SurfacePanel(),splitR=new SurfacePanel();
 Button maxBtn,markBtn;
 int prefL=246,prefR=246;
 bool marked=true;
 string LayoutFile{get{return Path.Combine(root,"layout19.txt");}}
 string Display(Entry f){return marked||!f.layer?f.path:f.path+".base";}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ReleaseCapture();
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 void MaximizeDesk(){
  MaximizedBounds=Screen.FromControl(this).WorkingArea;
  WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;
 }
 // Keep buffering local to each surface. Window-wide WS_EX_COMPOSITED can
 // defer the entire frame while child controls and thumbnails are painting.
 void FinishSplit(){
  resizeTimer.Stop();PlacePanels();PaintPanels();
  try{File.WriteAllLines(LayoutFile,new[]{prefL.ToString(),prefR.ToString()});}catch{status.Text="布局未保存";}
 }
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if(m.Msg==132&&FormBorderStyle==FormBorderStyle.None&&WindowState==FormWindowState.Normal){
   Point pos=PointToClient(Cursor.Position);int x=pos.X<6?1:pos.X>=Width-6?2:0;
   if(pos.Y<6)m.Result=(IntPtr)(12+x);
   else if(pos.Y>=Height-6)m.Result=(IntPtr)(15+x);
   else if(x!=0)m.Result=(IntPtr)(9+x);
  }
 }

 Font emptyTitle=new Font("Microsoft YaHei UI",12,FontStyle.Bold);
 Font icons=new Font("Segoe MDL2 Assets",12);
 Panel rail=new SurfacePanel();
 static Color Blend(Color a,Color b,float ratio){
  return Color.FromArgb(a.R+(int)((b.R-a.R)*ratio),a.G+(int)((b.G-a.G)*ratio),a.B+(int)((b.B-a.B)*ratio));
 }
 static System.Drawing.Drawing2D.GraphicsPath Rounded(Rectangle r,int radius){
  int n=Math.Min(radius*2,Math.Min(r.Width,r.Height));
  var path=new System.Drawing.Drawing2D.GraphicsPath();
  path.AddArc(r.Left,r.Top,n,n,180,90);path.AddArc(r.Right-n,r.Top,n,n,270,90);
  path.AddArc(r.Right-n,r.Bottom-n,n,n,0,90);path.AddArc(r.Left,r.Bottom-n,n,n,90,90);
  path.CloseFigure();return path;
 }
 static void Soft(Graphics g,Color c,Rectangle r,int radius){
  if(r.Width<=0||r.Height<=0)return;
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var path=Rounded(r,radius))using(var b=new SolidBrush(c))g.FillPath(b,path);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  Fill(e.Graphics,side,new Rectangle(0,0,nav.Right+2,Height));
  Fill(e.Graphics,side,new Rectangle(inspector.Left-3,0,inspector.Width+8,Height));
 }
 static void FolderIcon(Graphics g,Color color,int x,int y){
  using(var p=new Pen(color,1.3f)){
   p.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var shape=new System.Drawing.Drawing2D.GraphicsPath()){
    shape.AddArc(x,y,4,4,180,90);shape.AddLine(x+2,y,x+6,y);shape.AddLine(x+6,y,x+9,y+3);
    shape.AddArc(x+12,y+3,4,4,270,90);shape.AddArc(x+12,y+9,4,4,0,90);
    shape.AddArc(x,y+9,4,4,90,90);shape.CloseFigure();g.DrawPath(p,shape);
   }
  }
 }

 void Glass(Graphics g,Rectangle r,int radius,int alpha){
  Soft(g,Color.FromArgb(alpha,muted),r,radius);r.Inflate(-1,-1);Soft(g,canvas,r,radius-1);
  Soft(g,Color.FromArgb(alpha/2,muted),r,radius-1);
  r.Inflate(-3,-3);Soft(g,Color.FromArgb(46,canvas),r,radius-3);
 }
 void EmptyArt(Graphics g,int x,int y){
  var prev=g.Save();g.TranslateTransform(x,y);
  using(var pen=new Pen(Color.FromArgb(135,muted),1.5f)){
   Glass(g,new Rectangle(-170,-43,48,48),11,66);
   Glass(g,new Rectangle(-112,-88,32,32),7,40);
   Glass(g,new Rectangle(97,-105,46,46),10,30);
   Glass(g,new Rectangle(109,-20,48,48),11,94);
   WriteLine(g,"\uEB9F",icons,Color.FromArgb(144,muted),new Rectangle(-170,-43,48,48),TextFormatFlags.HorizontalCenter);
   WriteLine(g,"Aa",Font,muted,new Rectangle(109,-20,48,48),TextFormatFlags.HorizontalCenter);
   WriteLine(g,"\uE722",icons,muted,new Rectangle(-112,-88,32,32),TextFormatFlags.HorizontalCenter);
   using(var line=new Pen(Color.FromArgb(62,muted),1)){
    g.DrawRectangle(line,110,-96,20,26);for(int k=0;k<3;k++)g.DrawLine(line,114,-89+k*5,126,-89+k*5);
   }
   Glass(g,new Rectangle(-64,-78,128,72),11,44);
   Glass(g,new Rectangle(-73,-63,146,73),10,80);
   Glass(g,new Rectangle(-41,-103,82,84),11,128);
   pen.Width=2;g.DrawLine(pen,-16,-62,16,-62);g.DrawLine(pen,0,-78,0,-46);
   using(var b=new SolidBrush(Color.FromArgb(145,muted)))g.FillPolygon(b,new[]{new Point(-33,-95),new Point(-16,-88),new Point(-24,-87),new Point(-25,-79)});
   Glass(g,new Rectangle(-81,-45,162,94),10,152);
   using(var wash=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(-85,-40,170,91),Color.FromArgb(0,canvas),canvas,90f))
    g.FillRectangle(wash,-85,-39,170,89);
   Fill(g,canvas,new Rectangle(-85,43,170,12));
  }
  g.Restore(prev);
 }
 void TopArt(object sender,PaintEventArgs e){
  var g=e.Graphics;int x=nav.Width+2;
  Fill(g,side,new Rectangle(0,0,x,48));Fill(g,side,new Rectangle(inspector.Left-8,0,inspector.Width+4,48));
  Fill(g,Color.FromArgb(40,muted),new Rectangle(x,0,1,44));Fill(g,Color.FromArgb(40,muted),new Rectangle(inspector.Left-8,0,1,44));
  WriteLine(g,heading.Text,Font,ForeColor,new Rectangle(x+66,0,Math.Max(1,rail.Left-x-69),40));
 }

 ToolTip tips=new ToolTip{InitialDelay=350,ReshowDelay=100};
 Panel back,forward,pin,filters;
 Button emptyPick,emptyFolder;
 TextBox folderSearch=new SearchInput{Prompt="筛选单据"};
 Panel filterBox=new SurfacePanel();
 bool toolbar=true,jumping;
 int mode;
 Stack<string> past=new Stack<string>(),future=new Stack<string>();
 Panel IconAction(string title,string glyph,Action run){
  var p=new SurfacePanel{Cursor=Cursors.Hand,AccessibleName=title,Tag=glyph};
  bar.Controls.Add(p);tips.SetToolTip(p,title);
  p.MouseEnter+=(o,e)=>p.Invalidate();p.MouseLeave+=(o,e)=>p.Invalidate();
  p.Paint+=(o,e)=>{
   var g=e.Graphics;bool on=p==pin&&TopMost||p==filters&&(toolbar||mode!=0||stampQuery.Active());
   g.Clear(p==back||p==forward||p==filters?canvas:side);
   if(on||p.ClientRectangle.Contains(p.PointToClient(Cursor.Position)))Soft(g,hover,new Rectangle(2,2,p.Width-4,p.Height-4),5);
   if(title=="打开保存位置"){FolderIcon(g,ForeColor,7,9);return;}
   WriteLine(g,glyph,icons,!p.Enabled?Color.FromArgb((canvas.R+muted.R)/2,(canvas.G+muted.G)/2,(canvas.B+muted.B)/2):ForeColor,p.ClientRectangle,TextFormatFlags.HorizontalCenter);
  };
  p.Click+=(o,e)=>{try{run();}catch(Exception ex){MessageBox.Show(ex.Message);}p.Invalidate();};return p;
 }
 void Jump(Stack<string> from,Stack<string> to){
  while(from.Count>0){
   string k=from.Pop();var s=list.Items.Cast<Section>().FirstOrDefault(i=>i.key==k);
   if(s==null||k==scope)continue;
   to.Push(scope);jumping=true;try{list.SelectedItem=s;}finally{jumping=false;}break;
  }
  UpdateActions();
 }
 void UpdateActions(){
  back.Enabled=past.Count>0;forward.Enabled=future.Count>0;
  bool empty=shown.Count==0;counter.Visible=!empty;
  emptyPick.Visible=empty;emptyFolder.Visible=empty;
  emptyPick.Text=HasFilters()?"清除筛选":"导入照片";
  emptyFolder.Text=all.Count==0?"导入本地文件夹":"查看全部照片";
  favorite.Visible=current!=null;folderBtn.Visible=current!=null||IsFolder&&Available(scope);
  bar.Invalidate(true);inspector.Invalidate();
 }
 void PickFolder(){
  using(var dialog=new FolderBrowserDialog{Description="选择照片文件夹",ShowNewFolderButton=false})
   if(dialog.ShowDialog(this)==DialogResult.OK)Import(new[]{dialog.SelectedPath});
 }
 void ResetQuery(){stampQuery=new StampQuery();tagFilter="";colorFilter=-1;groupMode=0;mode=0;shape=stars=format=0;subset="";search.Clear();Filter();sourceBtn.Invalidate();}
 Button sourceBtn;
 void ChooseSource(){
  var menu=NewMenu();
  int n=0;foreach(string name in new[]{"全部来源","手机同步","本地导入","可隐藏标注"}){
   int key=n++;menu.Items.Add((key==mode?"✓  ":"    ")+name,null,(o,e)=>{mode=key;Filter();sourceBtn.Invalidate();});
  }
  menu.Closed+=(o,e)=>BeginInvoke((Action)(()=>menu.Dispose()));menu.Show(sourceBtn,0,sourceBtn.Height);
 }
 SurfacePanel quick=new SurfacePanel();
 void SetupQuick(){
  bar.Controls.Add(quick);quick.Cursor=Cursors.Hand;
  string[] names={"设置","手机配对  ·  Android / iPhone","下发单据","刷新照片库","打开保存位置"};
  Action[] actions={Settings,Pair,SendTask,Reload,()=>System.Diagnostics.Process.Start(inbox)};
  string[] glyphs={"\uE700","\uE8EA","\uE710","\uE72C"};
  int over=-1;
  Func<int,int> hit=x=>x<32?0:x<quick.Width-128?-1:1+(x-quick.Width+128)/32;
  quick.Paint+=(o,e)=>{
   e.Graphics.Clear(side);
   for(int i=0;i<5;i++){
    int x=i==0?0:quick.Width-(5-i)*32;
    if(over==i)Soft(e.Graphics,hover,new Rectangle(x+2,2,28,28),5);
    if(i==4)FolderIcon(e.Graphics,ForeColor,x+7,9);
    else WriteLine(e.Graphics,glyphs[i],icons,ForeColor,new Rectangle(x,0,32,32),TextFormatFlags.HorizontalCenter);
   }
  };
  quick.MouseMove+=(o,e)=>{int i=hit(e.X);if(over==i)return;over=i;quick.Cursor=i<0?Cursors.Default:Cursors.Hand;tips.SetToolTip(quick,i<0?"":names[i]);quick.Invalidate();};
  quick.MouseLeave+=(o,e)=>{over=-1;quick.Invalidate();};
  quick.MouseDown+=(o,e)=>{if(e.Button!=MouseButtons.Left)return;int i=hit(e.X);
   if(i<0){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);return;}
   try{actions[i]();}catch(Exception ex){MessageBox.Show(ex.Message);}
  };
 }
 void SearchFrame(Graphics g,Panel panel,bool focus){
  Soft(g,focus?accent:Color.FromArgb(28,muted),panel.ClientRectangle,7);
  Soft(g,field,new Rectangle(1,1,panel.Width-2,panel.Height-2),6);
 }
 void Shortcuts(){
  SetupQuick();
  back=IconAction("后退","\uE76B",()=>Jump(past,future));forward=IconAction("前进","\uE76C",()=>Jump(future,past));
  filters=IconAction("展开或收起筛选栏","\uE71C",()=>{toolbar=!toolbar;PlacePanels();});
  pin=IconAction("窗口置顶","\uE718",()=>TopMost=!TopMost);
  nav.Controls.Add(filterBox);filterBox.Controls.Add(folderSearch);
  folderSearch.BorderStyle=BorderStyle.None;folderSearch.AccessibleName="筛选单据";

  folderSearch.TextChanged+=(o,e)=>Populate();
  filterBox.Paint+=(o,e)=>{e.Graphics.Clear(side);SearchFrame(e.Graphics,filterBox,folderSearch.Focused);WriteLine(e.Graphics,"\uE71C",icons,muted,new Rectangle(7,0,27,30));};
  filterBox.Click+=(o,e)=>folderSearch.Focus();
  sourceBtn=ActionBtn(center,"来源",332,4,109,ChooseSource);
  emptyPick=ActionBtn(center,"导入照片",0,0,102,()=>{if(HasFilters()){ResetQuery();Populate();}else Pick();});
  emptyFolder=ActionBtn(center,"导入本地文件夹",0,0,137,()=>{if(all.Count==0)PickFolder();else{list.SelectedIndex=0;ResetQuery();Populate();}});
  emptyPick.BringToFront();emptyFolder.BringToFront();
  Bitmap emblem;
  using(var stream=typeof(Desk).Assembly.GetManifestResourceStream("cloud.png"))
  using(var original=Image.FromStream(stream))emblem=new Bitmap(original,29,29);
  Disposed+=(o,e)=>emblem.Dispose();
  nav.Paint+=(o,e)=>{
   var g=e.Graphics;
   g.DrawImageUnscaled(emblem,9,3);
   WriteLine(g,"随拍单照片库",bold,ForeColor,new Rectangle(41,0,nav.Width-80,36));
   WriteLine(g,"\uE710",icons,muted,new Rectangle(nav.Width-34,0,30,36));
  };
 }
 void DetailPaint(object sender,PaintEventArgs e){
  var g=e.Graphics;g.Clear(side);
  string[] lines=details.Text.Replace("\r","").Split('\n');
  for(int i=0;i<lines.Length;i++){
   var row=lines[i];if(row=="")continue;
   var box=new Rectangle(0,i==0?0:6+(i-1)*21,details.Width,22);
   int split=row.IndexOf("  ");
   if(split<0)WriteLine(g,row,i==0?bold:small,muted,box);
   else{
    WriteLine(g,row.Substring(0,split),small,ForeColor,new Rectangle(0,box.Top,72,22));
    WriteLine(g,row.Substring(split).Trim(),small,row.StartsWith("密码保护")||row.StartsWith("评分")?accent:ForeColor,new Rectangle(74,box.Top,details.Width-74,22));
   }
  }
 }
 int zoomRemainder;
 void WheelZoom(int delta){
  zoomRemainder+=delta;int steps=zoomRemainder/120;zoomRemainder%=120;
  zoom.Value=Math.Max(zoom.Minimum,Math.Min(zoom.Maximum,zoom.Value+steps*20));
 }
 void Tools(){
  bar.Controls.Add(rail);bar.Controls.Add(searchBar);
  rail.Cursor=Cursors.Hand;
  tips.SetToolTip(rail,"缩略图大小  ·  滚轮调整，双击复位");
  bool tuning=false,hotRail=false;
  rail.Paint+=(o,e)=>{
   var g=e.Graphics;int w=rail.Width;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   int x=23+(w-46)*(zoom.Value-110)/240;
   using(var p=new Pen(hotRail?ForeColor:muted,1.25f)){
    g.DrawLine(p,5,16,13,16);g.DrawLine(p,w-14,16,w-6,16);g.DrawLine(p,w-10,12,w-10,20);
   }
   Soft(g,Color.FromArgb(84,muted),new Rectangle(22,14,w-44,4),2);
   if(x>25)Soft(g,tuning?accent:Color.FromArgb(183,muted),new Rectangle(22,14,x-21,4),2);
   int r=hotRail||tuning?7:6;
   using(var b=new SolidBrush(Color.FromArgb(45,Color.Black)))g.FillEllipse(b,x-r-1,16-r,2*r+2,2*r+2);
   using(var b=new SolidBrush(ForeColor))g.FillEllipse(b,x-r,16-r,2*r,2*r);
  };
  Action<int> adjust=x=>zoom.Value=Math.Max(110,Math.Min(350,110+(x-23)*240/Math.Max(1,rail.Width-46)));
  rail.MouseEnter+=(o,e)=>{hotRail=true;rail.Invalidate();};rail.MouseLeave+=(o,e)=>{hotRail=false;rail.Invalidate();};
  rail.MouseDown+=(o,e)=>{
   if(e.Button!=MouseButtons.Left)return;
   if(e.X<19||e.X>rail.Width-19){WheelZoom(e.X<19?-120:120);return;}
   if(e.Clicks==2){zoom.Value=196;return;}
   tuning=true;rail.Capture=true;adjust(e.X);
  };
  rail.MouseMove+=(o,e)=>{if(tuning)adjust(e.X);};
  rail.MouseCaptureChanged+=(o,e)=>{if(!rail.Capture){tuning=false;rail.Invalidate();}};
  rail.MouseWheel+=(o,e)=>WheelZoom(e.Delta);
  search.Enter+=(o,e)=>searchBar.Invalidate();search.Leave+=(o,e)=>searchBar.Invalidate();
  folderSearch.Enter+=(o,e)=>filterBox.Invalidate();folderSearch.Leave+=(o,e)=>filterBox.Invalidate();
  tips.SetToolTip(importBtn,"导入照片");tips.SetToolTip(sourceBtn,"按照片来源筛选");
  tips.SetToolTip(markBtn,"显示或隐藏标注");tips.SetToolTip(order,"切换时间排序");
  order.TextChanged+=(o,e)=>tips.SetToolTip(order,ascending?"最早优先，点击切换":"最新优先，点击切换");
  tips.SetToolTip(order,"最新优先，点击切换");
  searchBar.Paint+=(o,e)=>{
   e.Graphics.Clear(canvas);SearchFrame(e.Graphics,searchBar,search.Focused);
   WriteLine(e.Graphics,"\uE721",icons,muted,new Rectangle(9,0,28,32));
  };
  searchBar.Click+=(o,e)=>search.Focus();

  heading.TextChanged+=(o,e)=>bar.Invalidate();

  inspector.Paint+=(o,e)=>Fill(e.Graphics,Color.FromArgb(48,muted),new Rectangle(16,details.Top-10,inspector.Width-32,1));
  center.Paint+=(o,e)=>{
   var rule=Color.FromArgb(31,muted);
   if(toolbar)Fill(e.Graphics,rule,new Rectangle(16,grid.Top-1,center.Width-32,1));
   Fill(e.Graphics,rule,new Rectangle(16,grid.Bottom,center.Width-32,1));
  };
  foreach(var panel in new[]{center,nav,inspector})foreach(Button b in panel.Controls.OfType<Button>()){
   b.MouseEnter+=(o,e)=>b.Invalidate();b.MouseLeave+=(o,e)=>b.Invalidate();
   b.Paint+=(o,e)=>{
    var g=e.Graphics;g.Clear(panel.BackColor);bool hot=b.Enabled&&b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
    bool active=b==markBtn&&marked||b==sourceBtn&&mode!=0;
    if(b==emptyPick||b==emptyFolder){
     Soft(g,Color.FromArgb(60,muted),b.ClientRectangle,6);Soft(g,hot?hover:side,new Rectangle(1,1,b.Width-2,b.Height-2),5);
     WriteLine(g,b.Text,Font,ForeColor,b.ClientRectangle,TextFormatFlags.HorizontalCenter);return;
    }
    if(hot||active||panel==inspector)Soft(g,hot||active?hover:canvas,new Rectangle(1,1,b.Width-2,b.Height-2),6);
    Color fg=!b.Enabled?muted:active||b==favorite&&current!=null&&current.starred?accent:ForeColor;
    string label=b.Text,icon="";
    if(b==sourceBtn){icon="\uE8EA";label=new[]{"来源","手机同步","本地导入","可隐藏标注"}[mode];}
    else if(b==importBtn){icon="\uE710";label="导入照片";}
    else if(b==markBtn){icon=marked?"\uE7B3":"\uED1A";label="显示标注";}
    else if(b==order){icon="\uE8CB";label=ascending?"最早优先":"最新优先";}
    else if(b==favorite){icon=current!=null&&current.starred?"\uE735":"\uE734";label=current!=null&&current.starred?"已收藏":"收藏";}
    else if(b==folderBtn)icon="\uE8B7";
    else if(label=="下发单据")icon="\uE724";
    else if(label=="显示配对码"){icon="\uE8EA";label="配对码";}
    else if(label=="刷新")icon="\uE72C";
    else if(label=="设置")icon="\uE713";
    if(panel==center&&b.Width<=36){
     if(b==order||b==sourceBtn||b==importBtn){
      g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      using(var p=new Pen(fg,1.25f)){
       p.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
       if(b==order){
        int tip=ascending?9:23,tail=ascending?23:9,baseY=ascending?13:19;
        g.DrawLine(p,21,tip,21,tail);g.DrawLine(p,17,baseY,21,tip);g.DrawLine(p,21,tip,25,baseY);
        for(int i=0;i<3;i++)g.DrawLine(p,7,11+i*5,ascending?11+3*i:17-3*i,11+i*5);
       }else if(b==sourceBtn){
        g.DrawRectangle(p,7,9,14,10);g.DrawLine(p,14,19,14,22);g.DrawLine(p,10,22,17,22);
        Soft(g,active||hot?hover:canvas,new Rectangle(17,12,10,13),2);
        using(var phone=Rounded(new Rectangle(18,13,7,11),2))g.DrawPath(p,phone);g.DrawLine(p,21,22,22,22);
       }else{
        using(var frame=Rounded(new Rectangle(8,10,15,13),2))g.DrawPath(p,frame);
        g.DrawLines(p,new[]{new Point(9,21),new Point(14,16),new Point(17,19),new Point(19,17),new Point(22,20)});
        Fill(g,hot?hover:canvas,new Rectangle(18,6,9,9));g.DrawLine(p,22,7,22,13);g.DrawLine(p,19,10,25,10);
       }
      }return;
     }
     WriteLine(g,icon,icons,fg,b.ClientRectangle,TextFormatFlags.HorizontalCenter);return;
    }
    Font face=panel==center?Font:small;int start=Math.Max(1,(b.Width-24-TextRenderer.MeasureText(label,face).Width)/2);
    if(b==folderBtn)FolderIcon(g,fg,start+3,10);else WriteLine(g,icon,icons,fg,new Rectangle(start,0,25,b.Height));
    WriteLine(g,label,face,fg,new Rectangle(start+24,0,b.Width-start-24,b.Height));
   };
  }
 }
 class SearchInput:TextBox{
  public string Prompt;
  protected override void WndProc(ref Message m){
   base.WndProc(ref m);
   if((m.Msg==15||m.Msg==792)&&TextLength==0&&!Focused&&IsHandleCreated){
    using(var g=m.Msg==792&&m.WParam!=IntPtr.Zero?Graphics.FromHdc(m.WParam):CreateGraphics())
     WriteLine(g,Prompt,Font,BackColor.GetBrightness()<0.5f?C(0xa9aaae):C(0x586668),ClientRectangle);
   }
  }
 } void Chrome(){
  FormBorderStyle=FormBorderStyle.None;Controls.AddRange(new Control[]{bar,splitL,splitR});
  bar.Paint+=TopArt;
  bar.MouseDown+=(o,e)=>{if(e.Button!=MouseButtons.Left)return;
   if(e.Clicks==2){MaximizeDesk();return;}
   if(WindowState==FormWindowState.Normal){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}
  };
  ActionBtn(bar,"—",0,0,44,()=>WindowState=FormWindowState.Minimized);
  maxBtn=ActionBtn(bar,"□",0,0,44,MaximizeDesk);
  ActionBtn(bar,"✕",0,0,44,Close);
  foreach(Button b in bar.Controls.OfType<Button>()){
   b.Tag="window";b.TabStop=false;
   b.Paint+=(o,e)=>{
    bool hot=b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
    var g=e.Graphics;g.Clear(side);bool close=b.Text=="✕";
    if(hot)Soft(g,close?C(0xd94a53):hover,new Rectangle(3,4,b.Width-6,b.Height-8),6);
    using(var p=new Pen(hot&&close?Color.White:ForeColor,1.15f)){
     if(close){g.DrawLine(p,17,16,25,24);g.DrawLine(p,17,24,25,16);}
     else if(b==maxBtn){
      if(WindowState==FormWindowState.Maximized){g.DrawRectangle(p,18,14,8,8);Fill(g,hot?hover:side,new Rectangle(15,17,9,9));g.DrawRectangle(p,15,17,8,8);}
      else g.DrawRectangle(p,16,15,9,9);
     }else g.DrawLine(p,16,20,26,20);
    }
   };
  }
  if(File.Exists(LayoutFile))try{
   var v=File.ReadAllLines(LayoutFile);prefL=int.Parse(v[0]);prefR=int.Parse(v[1]);
  }catch{prefL=246;prefR=246;}
  foreach(var p in new[]{splitL,splitR}){
   p.Paint+=(o,e)=>{if(p.BackColor!=accent){Fill(e.Graphics,p==splitL?side:canvas,new Rectangle(0,0,2,p.Height));Fill(e.Graphics,p==splitL?canvas:side,new Rectangle(3,0,2,p.Height));}};
   p.Cursor=Cursors.VSplit;
   p.MouseEnter+=(o,e)=>p.BackColor=accent;
   p.MouseLeave+=(o,e)=>p.BackColor=look==4?C(0x46474a):side;
   p.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left)p.Capture=true;};
   p.MouseMove+=(o,e)=>{if(!p.Capture||e.Button!=MouseButtons.Left)return;
    int x=PointToClient(Cursor.Position).X;
    if(p==splitL)prefL=Math.Max(190,Math.Min(x,ClientSize.Width-inspector.Width-467));
    else prefR=Math.Max(232,Math.Min(ClientSize.Width-x,ClientSize.Width-nav.Width-467));
    if(!resizeTimer.Enabled&&(prefL!=splitL.Left||prefR!=ClientSize.Width-inspector.Left))resizeTimer.Start();
   };
   p.DoubleClick+=(o,e)=>{prefL=246;prefR=246;FinishSplit();};
   p.MouseCaptureChanged+=(o,e)=>{if(!p.Capture&&!IsDisposed&&!Disposing)FinishSplit();};
   p.MouseUp+=(o,e)=>{p.Capture=false;};
  }
 }
 void SwitchMarks(){
  marked=!marked;markBtn.Text=marked?"✓ 显示标注":"○ 显示标注";markBtn.ForeColor=marked?accent:muted;
  if(picked.Count>1){grid.Invalidate();return;}SelectPhoto(current);
 }
 void PlacePanels(){
  if(WindowState==FormWindowState.Minimized)return;
  SuspendLayout();bar.SuspendLayout();nav.SuspendLayout();center.SuspendLayout();inspector.SuspendLayout();
  try{
  int w=ClientSize.Width,h=ClientSize.Height-46;
  int left=Math.Max(190,Math.Min(prefL,w-694)),right=Math.Max(232,Math.Min(prefR,w-left-462));
  bar.SetBounds(5,5,w-10,41);int slot=3;
  foreach(Button b in bar.Controls.OfType<Button>().Where(b=>b.Tag as string=="window"))b.SetBounds(w-10-42*slot--,0,42,40);
  maxBtn.Text=WindowState==FormWindowState.Maximized?"❐":"□";
  nav.SetBounds(5,46,left-5,h-5);center.SetBounds(left+5,46,w-left-right-10,h-5);inspector.SetBounds(w-right,46,right-5,h-5);
  splitL.SetBounds(left,46,5,h);splitR.SetBounds(w-right-5,46,5,h);left-=5;right-=5;h-=5;

  list.SetBounds(10,39,left-20,h-127);status.SetBounds(14,h-78,left-22,31);arrivalLink.SetBounds(7,h-80,left-14,32);
  filterBox.SetBounds(6,h-38,left-12,30);folderSearch.SetBounds(33,5,left-56,22);
  quick.SetBounds(4,4,left-10,32);
  int mid=center.Width,sw=Math.Min(213,mid/3);
  searchBar.SetBounds(center.Right-sw-22,4,sw,32);search.SetBounds(36,6,sw-45,22);((SearchInput)search).Prompt=sw<175?"搜索":"搜索照片、单据、水印";
  pin.SetBounds(w-177,4,32,32);
  back.SetBounds(left+10,4,26,32);forward.SetBounds(left+36,4,26,32);
  filters.SetBounds(searchBar.Left-37,4,32,32);
  bool compact=mid>=650;
  int rw=Math.Min(148,mid/5),toolsLeft=filters.Left-141;
  rail.SetBounds(Math.Min(left+210,(compact?toolsLeft:filters.Left)-rw-12),4,rw,32);bar.Invalidate();
  int index=0;
  foreach(var b in new[]{importBtn,order,markBtn,sourceBtn}){
   var host=compact?bar:center;if(b.Parent!=host){host.Controls.Add(b);b.BringToFront();}
   if(compact)b.SetBounds(toolsLeft+index*34,4,32,32);
   else b.SetBounds(12+index*106,4,index==3?109:103,34);
   index++;
  }
  center.Invalidate();order.Visible=sourceBtn.Visible=importBtn.Visible=markBtn.Visible=compact||toolbar;
  classify.Visible=toolbar;classify.SetBounds(14,compact?1:41,Math.Min(mid-23,640),32);
  int gridTop=toolbar?(compact?38:77):2;
  grid.SetBounds(0,gridTop,mid,h-gridTop-33);counter.SetBounds(19,h-33,mid-30,28);
  emptyPick.SetBounds(mid/2-123,grid.Height/2+118,104,32);
  emptyFolder.SetBounds(mid/2-10,emptyPick.Top,134,32);
  batchPane.Bounds=inspector.ClientRectangle;
  photo.SetBounds(16,12,right-32,Math.Min(190,h/5));photo.Visible=current!=null&&!batchMode;int y=current==null?10:photo.Bottom+14;
  hint.SetBounds(15,y,right-30,35);description.SetBounds(15,y+44,right-30,35);if(current==null&&IsFolder&&Available(scope))y+=44;details.SetBounds(15,y+62,right-30,157);inspector.Invalidate();
  int memoLine=TextRenderer.MeasureText("行",small,Size.Empty,TextFormatFlags.NoPadding).Height;
  memo.SetBounds(15,y+218,right-32,Math.Max(2,(h-y-346)/memoLine)*memoLine);memo.Rail.SetBounds(memo.Right,memo.Top,14,memo.Height);FitMemo();
  sheetRow.SetBounds(15,h-118,right-30,30);photoRow.SetBounds(15,h-83,right-30,30);
  favorite.SetBounds(12,h-42,(right-28)/2-14,34);folderBtn.SetBounds(favorite.Right+4,h-42,right-favorite.Right-16,34);

  }finally{
   inspector.ResumeLayout(false);center.ResumeLayout(false);nav.ResumeLayout(false);bar.ResumeLayout(false);ResumeLayout(false);
   // Resized panels repaint themselves. Keep the other column untouched.
   Invalidate(new Rectangle(0,Height-5,Width,5));
  }
 }
 void Workspace(){
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Text="随拍单   /   照片库     "+DesktopVersion;Font=new Font("Microsoft YaHei UI",10.5f);DoubleBuffered=true;
  StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(966,675);
  ClientSize=new Size(Math.Min(1360,Screen.PrimaryScreen.WorkingArea.Width-60),Math.Min(820,Screen.PrimaryScreen.WorkingArea.Height-80));
  Chrome();Controls.AddRange(new Control[]{nav,center,inspector});grid=new Gallery(this);center.Controls.Add(grid);

  list.DrawItem+=(o,e)=>{
   if(e.Index<0||e.Index>=list.Items.Count)return;
   var s=(Section)list.Items[e.Index];bool selected=(e.State&DrawItemState.Selected)!=0;var r=e.Bounds;
   Fill(e.Graphics,side,r);
   if(e.Index==ShortcutsCount){WriteLine(e.Graphics,"文件夹  ("+listedTotal+")",small,muted,new Rectangle(9,r.Top+3,r.Width-12,32));r.Y+=FolderList.HeaderHeight;r.Height-=FolderList.HeaderHeight;}
   if(selected||(e.State&DrawItemState.HotLight)!=0)Soft(e.Graphics,selected?hover:Color.FromArgb(24,ForeColor),new Rectangle(0,r.Top+1,r.Width,r.Height-2),6);
   if(s.icon=="folder"){if(e.Index==dropIndex){Soft(e.Graphics,accent,new Rectangle(0,r.Top+1,r.Width,r.Height-2),6);Soft(e.Graphics,hover,new Rectangle(2,r.Top+3,r.Width-4,r.Height-6),5);}DrawFolder(e.Graphics,s,r,selected||e.Index==dropIndex);return;}
   string glyph=s.icon;
   if(glyph=="\uE8B7")FolderIcon(e.Graphics,selected?ForeColor:muted,11,r.Top+9);else WriteLine(e.Graphics,glyph,icons,selected?ForeColor:muted,new Rectangle(8,r.Top,28,r.Height));
   WriteLine(e.Graphics,s.title,Font,ForeColor,new Rectangle(36,r.Top,r.Width-81,r.Height));
   WriteLine(e.Graphics,s.count.ToString(),small,muted,new Rectangle(r.Width-47,r.Top,38,r.Height),TextFormatFlags.Right);
  };
  list.SelectedIndexChanged+=(o,e)=>{if(updating||list.SelectedIndex<0)return;if(!jumping){past.Push(scope);future.Clear();}scope=((Section)list.SelectedItem).key;Filter();if(IsFolder&&Available(scope))SelectPhoto(null);};
  nav.Controls.Add(list);Caption(nav,status,"等待手机  ·  待发 "+Directory.GetFiles(queue,"*.json").Length+" 条",0,0,100,32,small);
  search.BorderStyle=BorderStyle.None;search.SetBounds(47,7,144,23);searchBar.Controls.Add(search);
  search.TextChanged+=(o,e)=>Filter();
  importBtn=ActionBtn(center,"＋ 导入照片",12,4,103,Pick);
  markBtn=ActionBtn(center,"✓ 显示标注",227,4,102,SwitchMarks);
  order=ActionBtn(center,"最新优先 ↓",118,4,102,()=>{ascending=!ascending;order.Text=ascending?"最早优先 ↑":"最新优先 ↓";Filter();});
  zoom.Minimum=110;zoom.Maximum=350;zoom.Value=196;zoom.TickStyle=TickStyle.None;zoom.AutoSize=false;zoom.AccessibleName="缩略图大小";
  zoom.ValueChanged+=(o,e)=>{grid.target=zoom.Value;grid.Arrange(false);rail.Invalidate();};
  Caption(center,counter,"",0,0,100,30,small);

  inspector.Controls.Add(photo);photo.SizeMode=PictureBoxSizeMode.Zoom;photo.Cursor=Cursors.Hand;
  photo.MouseClick+=(o,e)=>{
   if(e.Button==MouseButtons.Left)Preview();
   else if(e.Button==MouseButtons.Right&&current!=null)Safe(()=>PhotoOptions(grid.PointToClient(photo.PointToScreen(e.Location)),current));
  };
  Caption(inspector,hint,"",0,0,100,44,bold);Caption(inspector,details,"",0,0,100,130,small);inspector.Controls.Add(memo);inspector.Controls.Add(memo.Rail);memo.TextChanged+=(o,e)=>FitMemo();memo.Multiline=true;memo.ReadOnly=true;memo.BorderStyle=BorderStyle.None;memo.Font=small;memo.ScrollBars=ScrollBars.None;
  details.TextAlign=ContentAlignment.TopLeft;details.Paint+=DetailPaint;
  hint.Paint+=(o,e)=>{e.Graphics.Clear(side);Soft(e.Graphics,field,hint.ClientRectangle,6);WriteLine(e.Graphics,hint.Text,Font,ForeColor,new Rectangle(9,0,hint.Width-17,hint.Height));};
  favorite=ActionBtn(inspector,"☆   收藏",0,0,150,ToggleStar);
  folderBtn=ActionBtn(inspector,"打开文件夹",0,0,150,()=>System.Diagnostics.Process.Start(current==null?(((Section)list.SelectedItem).dir??inbox):Path.GetDirectoryName(current.path)));
  
  try{grid.AllowDrop=true;grid.DragEnter+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
   grid.DragDrop+=(o,e)=>{try{Import((string[])e.Data.GetData(DataFormats.FileDrop));}catch(Exception ex){MessageBox.Show(ex.Message);}};
  }catch(InvalidOperationException){}
  InitTimers();InitStampIndex();Shortcuts();Tools();InitLabels();InitBatch();grid.Controls.AddRange(new Control[]{emptyPick,emptyFolder});Resize+=(o,e)=>PlacePanels();PlacePanels();
  Shown+=(o,e)=>RepaintWindow();
  Activated+=(o,e)=>RepaintWindow();
  VisibleChanged+=(o,e)=>{if(Visible)RepaintWindow();};
  ResizeEnd+=(o,e)=>RepaintWindow();
  var previousState=WindowState;
  SizeChanged+=(o,e)=>{
   var was=previousState;previousState=WindowState;
   if(was!=previousState&&previousState!=FormWindowState.Minimized)RepaintWindow();
  };
  FormClosed+=(o,e)=>{if(photo.Image!=null)photo.Image.Dispose();};
 }

 void Reload(){
  var indexed=all.Where(f=>f.record!=null).ToDictionary(f=>f.stampKey,f=>f.record,StringComparer.OrdinalIgnoreCase);
  all.Clear();trashEntries.Clear();
  sections.Clear();
  foreach(var dir in Sheets()){
   try{
    var lines=File.ReadAllLines(Path.Combine(dir,"单据.txt"));
    bool local=File.Exists(Path.Combine(dir,"local.flag"));
    string key=Path.GetFileName(dir);
    if(!sections.ContainsKey(key))sections[key]=new Section{key=key,title=lines.FirstOrDefault()??"未命名单据",note=string.Join("\r\n",lines.Skip(1)),created=Directory.GetCreationTime(dir),icon="folder",dir=dir};
    if(Blocked(key))continue;
    var files=new DirectoryInfo(dir).GetFiles();
    var names=files.ToDictionary(x=>x.Name,StringComparer.OrdinalIgnoreCase);
    foreach(var file in files){
     if(!IsPhoto(file.Name))continue;
     string path=file.FullName;
     var f=new Entry{key=key+"/"+file.Name,sheet=key,path=path,title=lines.FirstOrDefault()??"未命名单据",note=string.Join("\r\n",lines.Skip(1)),time=file.CreationTime,bytes=file.Length,modified=file.LastWriteTimeUtc.Ticks,local=local||names.ContainsKey(file.Name+".local")};
     FileInfo stamp;
     f.stampKey=path+"|"+f.modified+"|"+f.bytes+(names.TryGetValue(file.Name+".stamp",out stamp)?"|"+stamp.LastWriteTimeUtc.Ticks+"|"+stamp.Length:"");
     indexed.TryGetValue(f.stampKey,out f.record);
     f.layer=names.ContainsKey(file.Name+".base");f.starred=names.ContainsKey(file.Name+".star");all.Add(f);
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  ResolveMembership();IndexTree();all=all.OrderByDescending(f=>f.time).ThenBy(f=>f.key,StringComparer.Ordinal).ToList();
  Populate();StartStampScan();
 }
 int listedTotal;
 Dictionary<string,Section> sections=new Dictionary<string,Section>();
 void Populate(){
  foreach(var sec in sections.Values)sec.unsorted=false;
  foreach(var entry in all)if(PhotoInfo(entry).Empty())sections[entry.sheet].unsorted=true;
  listedTotal=sections.Keys.Count(Listed);int top=list.ScrollOffset;updating=true;list.BeginUpdate();list.Items.Clear();
  AddShortcuts();foreach(var section in TreeRows())list.Items.Add(section);
  var item=list.Items.Cast<Section>().FirstOrDefault(s=>s.key==scope)??(Section)list.Items[0];
  scope=item.key;list.SelectedItem=item;list.EndUpdate();if(keepPosition)list.ScrollOffset=top;else list.EnsureSelection();updating=false;PlacePanels();Filter();
 }
 void Filter(){
  if(list.SelectedIndex<0)return;
  heading.Text=((Section)list.SelectedItem).title;
  string query=search.Text.Trim();
  var restore=grid.RestoreAnchor();classify.Invalidate();filters.Invalidate();
  shown=all.Where(f=>stampQuery.Match(f.record)&&MatchesScope(f,query)).ToList();
  if(scope=="history")shown=shown.OrderByDescending(Viewed).ToList();
  if(scope=="random")shown=shown.OrderBy(f=>Guid.NewGuid()).ToList();
  if(ascending)shown.Reverse();
  totals=shown.Count+" 张照片    ·    "+shown.Select(f=>f.sheet).Distinct().Count()+" 条单据    ·    "+SizeText(shown.Sum(f=>f.bytes));
  nav.Invalidate();grid.Arrange(!keepPosition);if(keepPosition)restore();ReconcileSelection();
 }
 bool MatchesScope(Entry f,string query){
  return GroupMatch(sections[f.sheet])&&MatchesLabel(f)&&InView(f,scope)&&MatchExtra(f)
    &&(mode==0||mode==1&&!f.local||mode==2&&f.local||mode==3&&f.layer)&&(query==""||StampSearch(f,query)||(f.title+" "+f.note+" "+string.Join(" ",Info(f.sheet).tags)+" "+string.Join(" ",PhotoInfo(f).tags)+" "+Path.GetFileName(f.path)+" "+f.time.ToString("yyyy-MM-dd")).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0);
 }
 void FitMemo(){memo.Rail.MeasureLines();}
 void DisplayPhoto(Entry f){
  awaitingPreview=false;
  bool showDesc=f==null&&IsFolder&&Available(scope);bool rearrange=(current==null)!=(f==null)||description.Visible!=showDesc;description.Visible=showDesc;description.Invalidate();current=f;if(rearrange)PlacePanels();var old=photo.Image;photo.Image=null;if(old!=null)old.Dispose();grid.Invalidate();
  sheetRow.Visible=SheetKey!=null;photoRow.Visible=f!=null;
  tips.SetToolTip(photoRow,f!=null&&f.record!=null&&f.record.generated.Length>0?"水印自动标签\n"+string.Join(" · ",f.record.generated)+"\n在「水印 → 自动标签」中调整":"编辑照片标签和颜色");
  sheetRow.Invalidate();photoRow.Invalidate();
  UpdateActions();favorite.Enabled=f!=null;favorite.Text=f!=null&&f.starred?"★   已收藏":"☆   收藏";
  hint.Text=f==null?heading.Text:f.title;memo.Text=f==null?"":f.note;
  if(f==null)FitMemo();
  if(f==null&&IsFolder){
   var s=sections[scope];hint.Text=s.title;
   if(Blocked(scope)){details.Text="文件夹已锁定";memo.Text="点击左侧文件夹解锁";return;}
   var rows=all.Where(x=>InView(x,scope)).ToList();
   details.Text="基本信息\r\n\r\n文件数      "+rows.Count+" 张\r\n文件大小      "+SizeText(rows.Sum(x=>x.bytes))+"\r\n添加日期      "+s.created.ToString("yyyy/MM/dd HH:mm")+"\r\n密码保护      "+(Node(scope).password==""?"设置":"已解锁")+"\r\n子文件夹      "+(children.ContainsKey(scope)?children[scope].Count:0);
   memo.Text="所在位置\r\n"+Breadcrumb(scope)+(Node(scope).automatic==""?"":"\r\n\r\n自动标签\r\n"+Node(scope).automatic)+(s.note.Length>20?"\r\n\r\n描述\r\n"+s.note:"");
   FitMemo();return;
  }
  if(f==null){details.Text="基本信息\r\n\r\n照片数量       "+all.Count+"\r\n单据数量       "+sections.Keys.Count(Available)+"\r\n文件大小       "+SizeText(all.Sum(t=>t.bytes));return;}
  ShowPreview(f);
 }
 void ToggleStar(){
  if(current==null)return;
  if(current.starred){if(new FileInfo(current.Star).Length!=0)throw new IOException("收藏标记冲突");File.Delete(current.Star);}
  else using(File.Open(current.Star,FileMode.CreateNew)){}
  Reload();
 }
 void Pick(){
  using(var dialog=new OpenFileDialog{Multiselect=true,Filter="照片|*.jpg;*.jpeg;*.png"})
   if(dialog.ShowDialog(this)==DialogResult.OK)Import(dialog.FileNames);
 }
 void Import(string[] paths){
  var batch=paths.SelectMany(p=>Directory.Exists(p)?Directory.GetFiles(p):new[]{p}).Where(p=>new[]{".jpg",".jpeg",".png"}.Contains(Path.GetExtension(p).ToLowerInvariant())).ToArray();
  if(batch.Length==0){MessageBox.Show("请选择 JPG 或 PNG 照片");return;}
  bool here=IsFolder&&Available(scope);
  string dir=here?sections[scope].dir:Path.Combine(inbox,Guid.NewGuid().ToString("N"));
  if(!here){
   Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"local.flag"),"1");
   File.WriteAllText(Path.Combine(dir,"单据.txt"),Directory.Exists(paths[0])?new DirectoryInfo(paths[0]).Name:Path.GetFileNameWithoutExtension(batch[0]));
  }
  int count=0;
  foreach(string path in batch)try{
   using(var im=Image.FromFile(path)){
    bool png=im.RawFormat.Guid==System.Drawing.Imaging.ImageFormat.Png.Guid;
    string dest=Path.Combine(dir,NewId()+(png?".png":".jpg"));
    if(png||im.RawFormat.Guid==System.Drawing.Imaging.ImageFormat.Jpeg.Guid)File.Copy(path,dest);
    else im.Save(dest,System.Drawing.Imaging.ImageFormat.Jpeg);
    if(here)File.WriteAllText(dest+".local","1");
    count++;
   }
  }catch(Exception){ }
  folderSearch.Clear();ResetQuery();scope=Path.GetFileName(dir);Reload();status.Text="已导入 "+count+" 张  ·  失败 "+(batch.Length-count)+" 张";
 }

 static string DefaultInbox {get{return Path.Combine(root,"单据");}}
 static string FolderFile {get{return Path.Combine(root,"folders.txt");}}
 static List<string> folders=new List<string>();
 static void SetInbox(string folder){
  folder=Path.GetFullPath(folder);
  Directory.CreateDirectory(folder);
  string probe=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
  using(new FileStream(probe,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose)){}
  lock(gate){
   var next=new[]{folder}.Concat(folders).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   File.WriteAllLines(FolderFile+".new",next,Encoding.UTF8);
   if(File.Exists(FolderFile))File.Replace(FolderFile+".new",FolderFile,null);
   else File.Move(FolderFile+".new",FolderFile);
   folders=next;inbox=folder;
  }
 }
 int look;
 static readonly string[] Looks={"华西绿","图纸白","夜景墨","经典青","石墨灰"};
 static Color Green=Color.FromArgb(0,122,55);
 static Color Header(int k){return new[]{Green,Color.White,Color.FromArgb(9,37,31),Color.FromArgb(0,110,98),Color.FromArgb(61,62,66)}[k];}
 static Color Surface(int k){return new[]{Color.FromArgb(240,245,241),Color.White,Color.FromArgb(13,33,30),Color.FromArgb(242,246,246),Color.FromArgb(52,53,57)}[k];}
 static string ThemePath{get{return Path.Combine(root,"theme.txt");}}
 static void Skyline(Graphics g,Rectangle r,Color color){
  int[] ht={0,8,20,13,5,12,9,26,35,49,62,31,24,16,9,21,15,5,10,6,13,21,38,48,33,23,8,17,11,0};
  int y=r.Bottom;using(var p=new Pen(color,1.35f)){
   for(int i=0;i<ht.Length;i++){
    int x=r.Left+i*r.Width/ht.Length,next=r.Bottom-ht[i]*r.Height/70;
    g.DrawLine(p,x,y,x,next);g.DrawLine(p,x,next,r.Left+(i+1)*r.Width/ht.Length,next);y=next;
   }
  }
 }
 void Settings(){
  using(var form=new Form{Text="设置",Font=Font,ClientSize=new Size(560,422),StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
   int chosen=look;
   form.Controls.Add(new Label{Text="主题风格",Left=20,Top=150,Width=200});
   for(int i=0;i<Looks.Length;i++){
    int k=i;var tile=new Button{Left=20+i*105,Top=180,Width=98,Height=88,FlatStyle=FlatStyle.Flat,BackColor=Header(k),ForeColor=k==1?Green:Color.White,Text=Looks[k],TextAlign=ContentAlignment.TopLeft,Padding=new Padding(6),Tag=k};
    tile.FlatAppearance.BorderSize=1;tile.FlatAppearance.BorderColor=Color.FromArgb(162,185,167);
    tile.Paint+=(o,e)=>{Skyline(e.Graphics,new Rectangle(8,41,82,36),tile.ForeColor);if(chosen==k)TextRenderer.DrawText(e.Graphics,"✓",Font,new Point(72,10),tile.ForeColor);};
    tile.Click+=(o,e)=>{chosen=k;ApplyLook(k);form.Invalidate(true);};form.Controls.Add(tile);
   }
   var path=new TextBox{Left=20,Top=52,Width=414,Text=inbox,ReadOnly=true};
   var pick=new Button{Text="选择文件夹",Left=444,Top=48,Width=96,Height=34};
   var reset=new Button{Text="恢复默认",Left=20,Top=160,Width=116,Height=40};
   var ok=new Button{Text="保存设置",Left=424,Top=160,Width=116,Height=40};
   var cancel=new Button{Text="取消",Left=302,Top=160,Width=110,Height=40,DialogResult=DialogResult.Cancel};
   pick.Click+=(o,e)=>{using(var dlg=new FolderBrowserDialog{Description="选择新单据照片的默认保存位置",SelectedPath=path.Text,ShowNewFolderButton=true})if(dlg.ShowDialog(form)==DialogResult.OK)path.Text=dlg.SelectedPath;};
   reset.Click+=(o,e)=>path.Text=DefaultInbox;
   ok.Top=reset.Top=cancel.Top=363;
   var check=new Button{Text="检查更新",Left=424,Top=299,Width=116,Height=36};
   var auto=new CheckBox{Text="自动检查更新    ·    v"+DesktopVersion,Left=20,Top=301,Width=345,Height=32,Checked=AutoUpdates};
   check.Click+=(o,e)=>CheckRelease(form,true);form.Controls.AddRange(new Control[]{auto,check});
   ok.Click+=(o,e)=>{try{AutoUpdates=auto.Checked;if(path.Text!=inbox)SetInbox(path.Text);File.WriteAllText(ThemePath,chosen.ToString());form.DialogResult=DialogResult.OK;}catch(Exception ex){MessageBox.Show("无法保存设置。\r\n"+ex.Message);}};
   form.Controls.AddRange(new Control[]{new Label{Left=20,Top=18,Width=400,Text="默认保存位置"},path,pick,reset,cancel,ok,
    new Label{Left=20,Top=96,Width=518,Height=54,Text="新收到的照片将按单据分文件夹保存。原有文件保留在原位置，仍可在列表查看。"}});
   form.CancelButton=cancel;
   int previous=look;
   if(form.ShowDialog(this)==DialogResult.OK){ApplyLook(chosen);Reload();status.Text="已保存设置";}else ApplyLook(previous);
  }
 }
 IEnumerable<string> Sheets(){
  var found=new List<string>();
  foreach(string folder in folders){
   try{foreach(var d in Directory.GetDirectories(folder)){
    Guid id;if(!Guid.TryParseExact(Path.GetFileName(d),"N",out id)||!File.Exists(Path.Combine(d,"单据.txt")))continue;
    found.Add(d);
   }}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return found;
 }
 void SendTask(){
 using(var form=new Form{Text="下发单据给配对手机",Font=Font,ClientSize=new Size(440,315),StartPosition=FormStartPosition.CenterParent}){
 var t=new TextBox{Left=20,Top=42,Width=395,MaxLength=120};
 var n=new TextBox{Left=20,Top=110,Width=395,Height=110,Multiline=true,MaxLength=4000};
 var pick=new Button{Text="添加参考图（可选）",Left=20,Top=245,Width=220,Height=45};
 var send=new Button{Text="加入发送队列",Left=260,Top=245,Width=155,Height=45,DialogResult=DialogResult.OK};
 string jpg="";
 pick.Click+=(o,e)=>{using(var fd=new OpenFileDialog{Filter="图片|*.jpg;*.jpeg;*.png"})if(fd.ShowDialog()==DialogResult.OK){
 try{using(var im=Image.FromFile(fd.FileName))using(var m=new MemoryStream()){
 double scale=Math.Min(1,2400.0/Math.Max(im.Width,im.Height));
 using(var bmp=new Bitmap(im,Math.Max(1,(int)(im.Width*scale)),Math.Max(1,(int)(im.Height*scale))))bmp.Save(m,System.Drawing.Imaging.ImageFormat.Jpeg);
 jpg=Convert.ToBase64String(m.ToArray());pick.Text=Path.GetFileName(fd.FileName);}}catch{MessageBox.Show("无法读取图片");}}};
 form.Controls.AddRange(new Control[]{new Label{Text="单据名称",Left=20,Top=13},new Label{Text="工作说明",Left=20,Top=82},t,n,pick,send});
 if(form.ShowDialog()!=DialogResult.OK)return;
 if(t.Text.Trim()==""){MessageBox.Show("名称为空，未发送");return;}
 string id=Guid.NewGuid().ToString("N");
 lock(gate)Save(Path.Combine(queue,id+".json"),Encoding.UTF8.GetBytes(Json().Serialize(new{ok=true,id,title=t.Text.Trim(),note=n.Text,jpg})));
 status.Text="已排队，等待手机接收";}}
 public Desk(bool test){
 if(test){root=Path.Combine(Path.GetTempPath(),"FieldCheck"+Guid.NewGuid());inbox=root+"\\in";queue=root+"\\out";Console.WriteLine(root);}
 Directory.CreateDirectory(inbox);Directory.CreateDirectory(queue);
 folders=new List<string>{inbox};
 if(!test&&File.Exists(FolderFile)){
  folders=File.ReadAllLines(FolderFile).Where(Path.IsPathRooted).Concat(folders).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  inbox=folders[0];
 }
 string path=Path.Combine(root,"pair.key");Save(path,Encoding.ASCII.GetBytes(test?"0123456789abcdef":BitConverter.ToString(RandomBytes(8)).Replace("-","").ToLowerInvariant()));
 string key=File.ReadAllText(path);var keys=SHA512.Create().ComputeHash(Encoding.ASCII.GetBytes(key));enc=keys.Take(32).ToArray();mac=keys.Skip(32).ToArray();
 pairCode=key;Workspace();int k=4;if(File.Exists(ThemePath)&&!int.TryParse(File.ReadAllText(ThemePath),out k))k=4;ApplyLook(k>=0&&k<5?k:4); Reload();StartServer(test);StartPhone(test);if(!test)WatchUpdates();}
 [STAThread]static void Main(string[] args){Application.EnableVisualStyles();if(args.Length==2&&args[0]=="--install-release"){InstallRelease(args[1]);return;}try{var app=new Desk(args.Contains("--test"));if(args.Contains("--iphone"))app.Shown+=(o,e)=>app.BeginInvoke((Action)(()=>app.Safe(()=>app.PhoneDialog(app))));Application.Run(app);}catch(Exception e){MessageBox.Show("启动失败，请检查是否已打开随拍单。\r\n"+e.Message);}}
}







