using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
partial class Desk {
 const string PhotoDrag="FieldLink.PhotoSelection";
 readonly string dragId=NewId();
 Entry[] dragSet;
 int dropIndex=-1;
 readonly List<Entry> trashEntries=new List<Entry>();
 readonly SurfacePanel batchPane=new SurfacePanel{Visible=false};
 readonly Label batchTitle=new Label(),batchSummary=new Label(),batchNote=new Label();
 readonly SurfacePanel palette=new SurfacePanel();
 static string PhysicalKey(string path){return Path.GetFileName(Path.GetDirectoryName(path))+"/"+Path.GetFileName(path);}
 string Membership(string key){
  string dest;return library.photoFolders.TryGetValue(key,out dest)?dest:key.Split('/')[0];
 }
 bool TagVisible(string key){
  if(key.IndexOf('/')<0)return Available(key);
  return !Blocked(key.Split('/')[0])&&!library.deletedPhotos.ContainsKey(key)&&Available(Membership(key));
 }
 void ResolveMembership(){
  // The receiver always replaces the original path. Only library membership changes.
  var unique=new HashSet<string>();
  var visible=new List<Entry>();
  foreach(var f in all){
   if(!unique.Add(f.key))continue;
   f.sheet=Membership(f.key);
   Section s;
   if(!sections.TryGetValue(f.sheet,out s)||!Available(f.sheet))continue;
   if(library.deletedPhotos.ContainsKey(f.key)){trashEntries.Add(f);continue;}
   visible.Add(f);s.count++;
   if(f.time>s.latest)s.latest=f.time;
   if(!f.local&&f.time.Date==DateTime.Today)s.today=true;
   if(recent.Contains(f.path))s.fresh=true;
  }
  all=visible;
  pending.RemoveWhere(path=>!TagVisible(PhysicalKey(path)));
  arrivalLink.Visible=pending.Count>0;
 }
 void CheckTargets(Entry[] items){
  if(items.Length==0)throw new IOException("请先选择照片。");
  if(items.Any(f=>!TagVisible(f.key)||Membership(f.key)!=f.sheet||!File.Exists(f.path)))throw new IOException("所选照片已变更，请刷新后重新选择。");
 }
 void SetBatchLabels(Entry[] items,string[] tags,int color,bool remove=false){
  CheckTargets(items);
  var copy=new Dictionary<string,LabelInfo>(labels);
  foreach(var f in items){
   var v=Info(f.key);
   var next=new LabelInfo{pinned=v.pinned,color=color<0?v.color:color,tags=remove?
    v.tags.Except(tags,StringComparer.OrdinalIgnoreCase).ToArray():v.tags.Union(tags,StringComparer.OrdinalIgnoreCase).ToArray()};
   if(next.Empty()&&!next.pinned)copy.Remove(f.key);else copy[f.key]=next;
  }
  SaveLabels(copy);RefreshList(false);status.Text="已更新 "+items.Length+" 张照片";
 }
 void ColorBatch(Entry[] items,int color){SetBatchLabels(items,new string[0],color);}
 void TagBatch(Entry[] items,bool remove=false){
  if(items.Length==0)return;
  string text=Ask((remove?"移除标签":"添加标签")+"  ·  "+items.Length+" 张照片",remove?"用逗号分隔要移除的手动标签，目录自动标签仍保留。":"多个标签以逗号分隔，保留每张照片已有的标签。","","如  待复核，设备巡检");
  if(text==null)return;
  var tags=SplitTags(text);if(tags.Length>0)SetBatchLabels(items,tags,-1,remove);
 }
 void RateBatch(Entry[] items,int n){
  CheckTargets(items);
  foreach(var f in items)if(n==0)library.ratings.Remove(f.key);else library.ratings[f.key]=n;
  SaveTree();RefreshList(false);
 }
 void MovePhotos(Entry[] items,string target){
  CheckTargets(items);
  if(!sections.ContainsKey(target)||!Available(target))throw new IOException("目标目录不可用，请先解锁或还原。");
  int count=0;
  foreach(var f in items){
   if(f.sheet==target)continue;
   if(target==f.key.Split('/')[0])library.photoFolders.Remove(f.key);
   else library.photoFolders[f.key]=target;
   count++;
  }
  if(count==0){status.Text="照片已在此文件夹中";return;}
  SaveTree();explicitClear=true;RefreshList(true);
  status.Text="已移动 "+count+" 张至 "+sections[target].title;
 }
 void DeletePhotos(Entry[] items){
  CheckTargets(items);long batch=DateTime.Now.Ticks;
  foreach(var f in items)library.deletedPhotos[f.key]=batch;
  SaveTree();SelectPhoto(null);RefreshList(true);status.Text=items.Length+" 张已移入回收站";
 }
 void ConfirmDeletion(Entry[] items){
  if(items.Length==0)return;
  if(MessageBox.Show(this,"将选中的 "+items.Length+" 张照片移入电脑回收站？\r\n\r\n可从左侧回收站还原。手机照片和磁盘文件均保留。","移至回收站",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK)DeletePhotos(items);
 }
 void RestorePhotos(Entry[] items){
  foreach(var f in items)library.deletedPhotos.Remove(f.key);
  SaveTree();RefreshList(true);status.Text="已还原 "+items.Length+" 张照片";
 }
 void AddPhotoTrash(ContextMenuStrip m){
  if(trashEntries.Count==0)return;
  var rows=trashEntries.OrderByDescending(f=>library.deletedPhotos[f.key]).ToArray();
  Command(m.Items,"还原全部照片  ("+rows.Length+")",()=>RestorePhotos(rows));
  foreach(var group in rows.GroupBy(f=>library.deletedPhotos[f.key])){
   var items=group.ToArray();
   var line=Sub(m.Items,new DateTime(group.Key).ToString("MM-dd HH:mm:ss")+"    "+items.Length+" 张照片");
   Command(line,"还原本批次",()=>RestorePhotos(items));
   line.Add(new ToolStripSeparator());
   foreach(var f in items){
    var entry=f;Command(line,"还原  "+sections[f.sheet].title+"  ·  "+Path.GetFileName(f.path),()=>RestorePhotos(new[]{entry}));
   }
  }
  if(sections.Values.Any(s=>Node(s.key).trashed))m.Items.Add(new ToolStripSeparator());
 }
 static string ExportPhotos(Entry[] items,string parent,int kind){
  string root=NewDirectory(parent,"随拍单导出 "+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
  for(int i=0;i<items.Length;i++){
   var f=items[i];var stem=(i+1).ToString("D4")+"_"+SafeName(f.title);
   var ext=Path.GetExtension(f.path);
   if(kind!=1)Watermark.Export(f.path,f.path,Path.Combine(root,stem+ext));
   if(kind==1||kind==2&&f.layer)Watermark.Export(f.path,f.layer?f.path+".base":f.path,Path.Combine(root,stem+(kind==2?"_底图":"")+ext));
  }
  return root;
 }
 async void ChooseExport(Entry[] items,int kind){
  if(items.Length==0)return;
  try{
   CheckTargets(items);
   using(var chooser=new FolderBrowserDialog{Description="导出 "+items.Length+" 张照片到新文件夹，已有文件不会被覆盖"}){
    if(chooser.ShowDialog(this)!=DialogResult.OK)return;
    string dest=chooser.SelectedPath;
    status.Text="正在导出 "+items.Length+" 张…";
    string folder=await Task.Run(()=>ExportPhotos(items,dest,kind));
    if(IsDisposed)return;
    status.Text="已导出 "+items.Length+" 张";System.Diagnostics.Process.Start(folder);
   }
  }catch(Exception ex){if(!IsDisposed)MessageBox.Show(this,"导出未完成。\r\n"+ex.Message);}
 }
 void AddDestinations(ToolStripItemCollection menu,Entry[] items){
  Command(menu,"＋  新建文件夹并移入…",()=>{
   string title=Ask("新建文件夹","在照片库根目录创建文件夹并移入 "+items.Length+" 张","未命名文件夹");
   if(title==null)return;CheckTargets(items);string target=NewLocal(title,"","");RefreshList(true);MovePhotos(items,target);
  });
  menu.Add(new ToolStripSeparator());
  foreach(var s in sections.Values.Where(s=>Available(s.key)).OrderBy(s=>Breadcrumb(s.key))){
   string id=s.key;bool here=items.All(f=>f.sheet==id);
   Command(menu,Breadcrumb(id),()=>MovePhotos(items,id),here).Enabled=!here;
  }
 }
 void AddExports(ToolStripItemCollection rows,Entry[] items){
  Command(rows,"当前照片（含标注）",()=>ChooseExport(items,0),false,"Ctrl + E");
  Command(rows,"无标注底图（如有）",()=>ChooseExport(items,1));
  Command(rows,"照片及可用底图",()=>ChooseExport(items,2));
 }
 void PaintPalette(Graphics g,int width,int height,Entry[] items){
  g.Clear(canvas);int size=Math.Min(17,width/tones.Length-5);
  for(int i=0;i<tones.Length;i++){
   int x=(2*i+1)*width/(2*tones.Length),y=height/2;
   Dot(g,i,x,y,size);
   if(items.Length>0&&items.All(f=>Info(f.key).color==i))using(var p=new Pen(ForeColor,1.3f))g.DrawEllipse(p,x-size/2-3,y-size/2-3,size+6,size+6);
  }
 }
 // Flush a full-size bitmap and a lossless PNG before releasing the source.
 // Neither the gallery thumbnail nor the viewer's zoom transform is copied.
 Action<DataObject> writePhotoClipboard=data=>Clipboard.SetDataObject(data,true,5,60);
 void CopyPhoto(Entry item,Viewer preview=null){
  if(item==null||IsDisposed||preview!=null&&preview.IsDisposed)return;
  Control owner=preview==null?(Control)grid:preview;
  Bitmap loaded=null;
  try{
   CheckTargets(new[]{item});
   Bitmap image;
   if(preview!=null){
    if(item!=current||preview!=viewer||preview.FullImage==null)throw new IOException("照片已切换或无法读取，请重新选择。");
    image=preview.FullImage;
   }else image=loaded=Decode(Display(item),int.MaxValue);
   using(var png=new MemoryStream()){
    image.Save(png,System.Drawing.Imaging.ImageFormat.Png);png.Position=0;
    var data=new DataObject();data.SetImage(image);data.SetData("PNG",false,png);
    writePhotoClipboard(data);
   }
  }catch(Exception error){
   string reason=error is System.Runtime.InteropServices.ExternalException?"剪贴板可能正被占用，请稍后重试。":error.Message;
   MessageBox.Show(owner,"无法复制图片。\r\n"+reason,"随拍单",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;
  }finally{if(loaded!=null)loaded.Dispose();}
  if(owner.Visible&&owner.IsHandleCreated)(preview==null?tips:preview.CopyTip).Show("已复制图片",owner,Math.Max(0,owner.Width/2-40),preview==null?12:64,1300);
 }
 void AddCopyCommand(ToolStripItemCollection rows,Entry item,Viewer preview=null,bool multiple=false){
  var copy=Command(rows,multiple?"复制此张图片":"复制图片",()=>CopyPhoto(item,preview),false,multiple?"":"Ctrl + C","\uE8C8");
  copy.Enabled=item!=null&&(preview==null||preview.FullImage!=null);
 }
 ContextMenuStrip BatchMenu(Entry[] items,Entry clicked=null){
  var m=NewMenu();m.ShowImageMargin=true;
  var rows=m.Items;var first=items[0];
  var summary=Command(rows,"已选择  "+items.Length+" 张     "+SizeText(items.Sum(f=>f.bytes)),null);summary.Enabled=false;summary.Tag="count";
  rows.Add(new ToolStripSeparator());
  if(items.Length==1){
   Command(rows,"查看大图",Preview,false,"Space","\uE7B3");
   AddCopyCommand(rows,first);
   Command(rows,first.starred?"取消收藏":"加入收藏",ToggleStar,false,"","\uE734");
   Command(rows,"编辑标签与颜色",()=>EditLabel(false),false,"","\uE8EC");
  }else if(clicked!=null&&items.Contains(clicked))AddCopyCommand(rows,clicked,null,true);
  Command(rows,"添加标签…",()=>TagBatch(items),false,"","\uE8EC");
  string[] existing=KnownTags().ToArray();
  if(existing.Length>0){
   var tags=Sub(rows,"添加已有标签");
   foreach(string t in existing){string tag=t;Command(tags,t,()=>SetBatchLabels(items,new[]{tag},-1),items.All(f=>Info(f.key).tags.Contains(tag)));}
  }
  if(items.Any(f=>Info(f.key).tags.Length>0))Command(rows,"移除标签…",()=>TagBatch(items,true));
  var rates=Sub(rows,"评分","\uE734");
  for(int i=0;i<=5;i++){int n=i;Command(rates,n==0?"取消评分":new string('★',n),()=>RateBatch(items,n),items.All(f=>Rating(f)==n));}
  var swatches=Sub(rows,"颜色标记","\uE790");
  for(int i=0;i<colors.Length;i++){int n=i;Command(swatches,n==0?"清除颜色":colors[n],()=>ColorBatch(items,n),items.All(f=>Info(f.key).color==n));}
  var strip=new SurfacePanel{Size=new Size(242,33),Cursor=Cursors.Hand};
  strip.Paint+=(o,e)=>PaintPalette(e.Graphics,strip.Width,strip.Height,items);
  strip.MouseClick+=(o,e)=>{if(e.Button!=MouseButtons.Left)return;int n=e.X*tones.Length/strip.Width;m.Close();Safe(()=>ColorBatch(items,n));};
  rows.Add(new ToolStripControlHost(strip){Size=strip.Size,AutoSize=false,Margin=new Padding(5,0,3,2)});
  rows.Add(new ToolStripSeparator());
  AddDestinations(Sub(rows,"移动到文件夹","\uE8B7"),items);
  AddExports(Sub(rows,"导出…","\uE896"),items);
  if(items.Length==1){
   Command(rows,"在所属文件夹中显示",()=>{GoFolder(first.sheet);var target=shown.FirstOrDefault(x=>x.key==first.key);if(target!=null){SelectPhoto(target);grid.MoveBy(0);}});
   Command(rows,"打开文件位置",()=>System.Diagnostics.Process.Start(Path.GetDirectoryName(first.path)));
  }
  rows.Add(new ToolStripSeparator());
  Command(rows,"全选",SelectVisible,false,"Ctrl + A");
  Command(rows,"取消选择",()=>SelectPhoto(null),false,"Esc");
  Command(rows,"移至回收站",()=>ConfirmDeletion(items),false,"Delete","\uE74D");
  return m;
 }
 void PhotoOptions(Point at,Entry clicked=null){
  var items=Chosen();if(items.Length==0)return;
  ShowPhotoMenu(BatchMenu(items,clicked),grid,at);
 }
 void ShowPhotoMenu(ContextMenuStrip m,Control owner,Point at){
  m.Closed+=(o,e)=>photoPopup=false;
  photoPopup=true;try{ShowMenu(m,owner,at);}catch{photoPopup=false;m.Dispose();throw;}
 }

 void InitBatch(){
  inspector.Controls.Add(batchPane);
  foreach(var label in new[]{batchTitle,batchSummary,batchNote})batchPane.Controls.Add(label);
  batchTitle.Font=bold;batchSummary.Font=batchNote.Font=small;
  batchPane.Controls.Add(palette);palette.Cursor=Cursors.Hand;
  palette.Paint+=(o,e)=>PaintPalette(e.Graphics,palette.Width,palette.Height,Chosen());
  palette.MouseClick+=(o,e)=>{if(e.Button==MouseButtons.Left)Safe(()=>ColorBatch(Chosen(),e.X*tones.Length/palette.Width));};
  tips.SetToolTip(palette,"设置颜色，首个色点清除颜色");
  Action<string,int,Action> button=(name,y,action)=>{
   var b=ActionBtn(batchPane,name,14,y,150,()=>Safe(action));
   b.Height=37;b.TextAlign=ContentAlignment.MiddleCenter;
   string icon=y==181?"\uE8EC":y==227?"\uE72A":y==273?"\uE896":y==319?"\uE74D":"\uE711";
   b.Paint+=(sender,e)=>{
    var g=e.Graphics;g.Clear(side);
    bool hot=b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
    Soft(g,hot?hover:canvas,b.ClientRectangle,6);
    WriteLine(g,icon,icons,b.ForeColor,new Rectangle(12,0,24,b.Height));
    WriteLine(g,name,Font,b.ForeColor,new Rectangle(43,0,b.Width-46,b.Height));
   };
  };
  button("添加标签",181,()=>TagBatch(Chosen()));
  button("移动到文件夹",227,()=>{var m=NewMenu();AddDestinations(m.Items,Chosen());ShowMenu(m,batchPane,new Point(14,264));});
  button("导出所选照片",273,()=>{var m=NewMenu();AddExports(m.Items,Chosen());ShowMenu(m,batchPane,new Point(14,311));});
  button("移至回收站",319,()=>ConfirmDeletion(Chosen()));
  button("取消选择",365,()=>{SelectPhoto(null);grid.Focus();});
  batchPane.Resize+=(o,e)=>LayoutBatch();LayoutBatch();WirePhotoDrop();
 }
 void LayoutBatch(){
  int w=Math.Max(105,batchPane.ClientSize.Width-28);
  batchTitle.SetBounds(14,16,w,34);batchSummary.SetBounds(14,58,w,66);palette.SetBounds(14,127,w,39);
  batchNote.SetBounds(14,430,w,74);
  foreach(Button b in batchPane.Controls.OfType<Button>())b.Width=w;
 }
 void ShowBatchSummary(){
  var items=Chosen();
  batchPane.BackColor=side;batchTitle.ForeColor=ForeColor;batchSummary.ForeColor=batchNote.ForeColor=muted;
  batchTitle.Text="已选择 "+items.Length+" 张照片";
  batchSummary.Text="来自 "+items.Select(f=>f.sheet).Distinct().Count()+" 个文件夹    ·    "+SizeText(items.Sum(f=>f.bytes))+"\r\n\r\n颜色标记";
  batchNote.Text="拖到左侧文件夹即可归类\r\nCtrl  增减选择    Shift  连选";
  foreach(Button b in batchPane.Controls.OfType<Button>()){
   b.BackColor=canvas;b.FlatAppearance.MouseOverBackColor=hover;
   b.ForeColor=b.Top==319?(look==2||look==4?C(0xff928b):C(0xb92c29)):ForeColor;
  }
  batchPane.Bounds=inspector.ClientRectangle;LayoutBatch();batchPane.Invalidate(true);
 }
 bool InternalPhotos(IDataObject data){return dragSet!=null&&data.GetDataPresent(PhotoDrag,false)&&dragId.Equals(data.GetData(PhotoDrag,false) as string);}
 void DropHighlight(int row){if(dropIndex!=row){dropIndex=row;list.Invalidate();}}
 void WirePhotoDrop(){
  var edges=new Timer{Interval=60};int direction=0;
  Action clear=()=>{edges.Stop();direction=0;DropHighlight(-1);};
  edges.Tick+=(o,e)=>{
   if(dragSet==null){clear();return;}
   list.ScrollOffset+=direction*24;
   var p=list.PointToClient(Cursor.Position);int i=list.IndexFromPoint(p);
   DropHighlight(i>=ShortcutsCount&&Available(list.Items[i].key)?i:-1);
  };
  list.Disposed+=(o,e)=>edges.Dispose();
  DragEventHandler over=(o,e)=>{
   if(!InternalPhotos(e.Data))return;
   var p=list.PointToClient(new Point(e.X,e.Y));
   int i=list.IndexFromPoint(p);
   direction=p.Y<28?-1:p.Y>list.Height-28?1:0;
   edges.Enabled=direction!=0;
   bool ok=i>=ShortcutsCount&&Available(list.Items[i].key);
   DropHighlight(ok?i:-1);e.Effect=ok?DragDropEffects.Move:DragDropEffects.None;
  };
  list.DragEnter+=over;list.DragOver+=over;list.DragLeave+=(o,e)=>clear();
  list.DragDrop+=(o,e)=>{
   if(!InternalPhotos(e.Data))return;
   int i=list.IndexFromPoint(list.PointToClient(new Point(e.X,e.Y)));
   clear();if(i<ShortcutsCount)return;
   string id=list.Items[i].key;
   if(Available(id))Safe(()=>MovePhotos(dragSet,id));
  };
 }
}
