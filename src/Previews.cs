using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;

partial class Desk {
 public sealed class PreviewData {
  public Bitmap bitmap;
  public int width,height;
  public long bytes;
  public string stamp;
  public bool embedded;
  public DateTime retry;
  public void Release(){if(bitmap!=null)bitmap.Dispose();}
  public static PreviewData Load(string source,string original){
   var result=new PreviewData();
   try{
    using(var stream=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     result.bytes=stream.Length;
     result.stamp=Watermark.Read(stream);
     stream.Position=0;
     using(var image=Image.FromStream(stream,false,false)){
      result.width=image.Width;result.height=image.Height;
      double scale=Math.Min(1,420.0/Math.Max(image.Width,image.Height));
      result.bitmap=new Bitmap(image,Math.Max(1,(int)(image.Width*scale)),Math.Max(1,(int)(image.Height*scale)));
     }
    }
    if(result.stamp==null&&source!=original){
     using(var jpg=new FileStream(original,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
      result.stamp=Watermark.Read(jpg);
    }
    result.embedded=result.stamp!=null;
    if(result.stamp==null)result.stamp=Watermark.Sidecar(original);
   }catch(Exception){result.retry=DateTime.UtcNow.AddSeconds(3);}
   return result;
  }
 }

 partial class Gallery {
  // Only the UI thread touches the cache. Don't build up a work queue while scrolling.
  readonly Dictionary<string,PreviewData> cache=new Dictionary<string,PreviewData>();
  readonly LinkedList<string> fifo=new LinkedList<string>();
  readonly HashSet<string> loading=new HashSet<string>();
  string CacheKey(Entry f){return d.Display(f)+":"+f.modified+"|"+f.stampKey;}
  public PreviewData Request(Entry f){
   string key=CacheKey(f);
   PreviewData entry;
   if(cache.TryGetValue(key,out entry)){
    if(entry.bitmap!=null||entry.retry>DateTime.UtcNow)return entry;
    cache.Remove(key);fifo.Remove(key);
   }
   if(d.IsHandleCreated&&loading.Count<2&&loading.Add(key))Fetch(key,d.Display(f),f.path);
   return null;
  }
  void Fetch(string key,string path,string original){
   Task.Run(()=>{
    var result=PreviewData.Load(path,original);
    try{d.BeginInvoke((Action)(()=>Accept(key,result)));}
    catch(InvalidOperationException){result.Release();}
   });
  }
  void Accept(string key,PreviewData item){
   loading.Remove(key);
   if(IsDisposed||Disposing||d.IsDisposed||d.Disposing){item.Release();return;}
   cache[key]=item;fifo.AddLast(key);
   int limit=Math.Max(96,cols*(Height/rh+2)+24);
   while(fifo.Count>limit){
    string old=fifo.First.Value;fifo.RemoveFirst();PreviewData gone;
    if(cache.TryGetValue(old,out gone)){gone.Release();cache.Remove(old);}
   }
   // Discard late results for the inspector if the user has moved on.
   if(d.awaitingPreview&&!d.batchMode&&d.current!=null)d.ShowPreview(d.current);
   // Refill the two worker slots without waiting for another whole-window paint.
   if(d.WindowState!=FormWindowState.Minimized&&Visible){
    int first=Math.Max(0,ScrollOffset-8)/rh*cols;
    int last=Math.Min(d.shown.Count,((ScrollOffset+Height)/rh+1)*cols);
    for(int i=first;i<last;i++){
     var f=d.shown[i];
     if(CacheKey(f)==key){
      var r=Tile(i);r.Offset(0,-ScrollOffset);Invalidate(r);
     }else if(loading.Count<2)Request(f);
    }
   }
   if(d.viewer!=null&&!d.viewer.IsDisposed)d.viewer.Invalidate();
  }
  public Bitmap Thumbnail(Entry f){
   var data=Request(f);return data==null?null:data.bitmap;
  }
  protected override void Dispose(bool disposing){
   if(disposing){foreach(var item in cache.Values)item.Release();cache.Clear();}
   base.Dispose(disposing);
  }
 }

 bool awaitingPreview;
 void ShowPreview(Entry f){
  var data=grid.Request(f);
  if(data==null){
   awaitingPreview=true;
   details.Text="图片信息\r\n\r\n文件格式      "+(Path.GetExtension(f.path).ToLowerInvariant()==".png"?"PNG":"JPEG")+"  ·  "+SizeText(f.bytes)+"\r\n图像尺寸      读取中…";
   return;
  }
  if(data.bitmap==null){awaitingPreview=false;details.Text="无法读取照片，请检查保存位置。";return;}
  photo.Image=new Bitmap(data.bitmap);
  string state=f.layer?(marked?"已显示":"已隐藏"):!f.local&&data.stamp!=null?"无新增标注":f.local?"本地合成图":"旧版合成图，无法分离";
  string origin=data.embedded?"  ·  照片内嵌":data.stamp!=null&&data.stamp!="未开启"?"  ·  单据记录":"";
  memo.Text="标注    "+state+"\r\n\r\n水印信息"+origin+"\r\n"+(data.stamp??"未提供水印信息").Replace("\r","").Replace("\n","\r\n")+
   (string.IsNullOrEmpty(f.note)?"":"\r\n\r\n单据备注\r\n"+f.note);
  if(f.record!=null&&f.record.generated.Length>0)memo.AppendText("\r\n\r\n水印自动标签\r\n"+string.Join(" · ",f.record.generated));
  UpdateStampSource(f);memo.Select(0,0);memo.ScrollToCaret();awaitingPreview=false;
  details.Text="图片信息\r\n\r\n文件格式      "+(Path.GetExtension(f.path).ToLowerInvariant()==".png"?"PNG":"JPEG")+"  ·  "+SizeText(data.bytes)+"\r\n图像尺寸      "+data.width+" × "+data.height+" px\r\n照片来源      "+(f.local?"本地导入":"手机同步")+"\r\n接收时间      "+f.time.ToString("yyyy-MM-dd HH:mm")+"\r\n评分      "+(Rating(f)==0?"点击设置":new string('★',Rating(f)))+"\r\n"+Path.GetFileName(f.path);
 }

 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool RedrawWindow(IntPtr hwnd,IntPtr rect,IntPtr region,uint flags);
 bool presenting;
 void PaintPanels(){
  if(!IsHandleCreated||!Visible||IsDisposed||Disposing||WindowState==FormWindowState.Minimized)return;
  // RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN | RDW_UPDATENOW.
  // Control.Update alone does not flush invalid child HWNDs.
  if(!RedrawWindow(Handle,IntPtr.Zero,IntPtr.Zero,0x185))Refresh();
 }
 void RepaintWindow(){
  if(presenting||!Visible||!IsHandleCreated||IsDisposed||Disposing||WindowState==FormWindowState.Minimized)return;
  presenting=true;
  try{
   PlacePanels();
   if(awaitingPreview&&current!=null&&!batchMode)ShowPreview(current);
   PaintPanels();
  }finally{presenting=false;}
 }
}
