using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Text;
partial class Desk {
 const int ShortcutsCount=12;
 int shape,stars,format;
 string subset="";
 bool IsFolder{get{return sections.ContainsKey(scope);}}
 readonly string[] shapeNames={"形状","横图","竖图","正方形"};
 readonly string[] fmtNames={"格式","JPEG","PNG"};
 readonly string[] filterNames={"颜色","标签","文件夹","形状","评分","格式","水印","更多"};
 readonly string[] filterIcons={"\uE790","\uE8EC","\uE8B7","\uE8A9","\uE734","\uE943","\uE91B","\uE710"};
 readonly string[] navNames={"全部照片","今天收到","我的收藏","本地导入","未分类","未标签","最近使用","随机模式","快速访问","智能文件夹","标签管理","回收站"};
 readonly string[] navIds={"","today","star","local","unfiled","untagged","history","random","quick","smart","tags","trash"};
 readonly string[] navGlyphs={"\uE8A9","\uE823","\uE734","\uE896","\uE8B7","\uE8EC","\uE81C","\uE8B1","\uE735","\uE8DA","\uE8D7","\uE74D"};
 Dictionary<string,Tuple<long,int>> dimensions=new Dictionary<string,Tuple<long,int>>();
 int Shape(Entry f){
  Tuple<long,int> cached;if(dimensions.TryGetValue(f.path,out cached)&&cached.Item1==f.modified)return cached.Item2;
  try{using(var img=Image.FromFile(f.path)){
   int result=img.Width>img.Height?1:img.Width<img.Height?2:3;dimensions[f.path]=Tuple.Create(f.modified,result);return result;
  }}catch{return -1;}
 }
 int Rating(Entry f){int v;return library.ratings.TryGetValue(PhotoKey(f),out v)?v:0;}
 long Viewed(Entry f){long v;return library.viewed.TryGetValue(PhotoKey(f),out v)?v:0;}
 void Rate(Entry f,int n){
  if(n==0)library.ratings.Remove(PhotoKey(f));else library.ratings[PhotoKey(f)]=n;
  SaveTree();Filter();
 }
 bool MatchExtra(Entry f){
  return (subset==""||Inside(f.sheet,subset))&&(shape==0||Shape(f)==shape)
   &&(stars==0||Rating(f)==stars-1)&&(format==0||(format==2)==Path.GetExtension(f.path).Equals(".png",StringComparison.OrdinalIgnoreCase));
 }
 bool InView(Entry f,string k){
  switch(k){
   case "":case "random":return true;
   case "today":return !f.local&&f.time.Date==DateTime.Today;
   case "star":return f.starred;
   case "local":return f.local;
   case "unfiled":return ParentOf(f.sheet)==""&&Info(f.sheet).Empty()&&PhotoInfo(f).Empty();
   case "untagged":return PhotoInfo(f).tags.Length==0&&Info(f.sheet).tags.Length==0;
   case "history":return Viewed(f)!=0;
   case "quick":return Parents(f.sheet).Any(p=>Info(p).pinned);
   default:return f.sheet==k||!Node(k).direct&&Inside(f.sheet,k);
  }
 }
 void AddShortcuts(){
  for(int i=0;i<ShortcutsCount;i++){
   string k=navIds[i];
   int count=k=="smart"?library.searches.Count:k=="tags"?KnownTags().Count():k=="trash"?library.nodes.Count(x=>x.Value.trashed)+trashEntries.Count:
    k=="quick"?sections.Keys.Count(s=>Listed(s)&&Info(s).pinned):all.Count(f=>InView(f,k));
   list.Items.Add(new Section{key=k,title=navNames[i],icon=navGlyphs[i],count=count});
  }
 }
 bool HasFilters(){return stampQuery.Active()||search.Text!=""||mode!=0||groupMode!=0||colorFilter>=0||tagFilter!=""||shape!=0||stars!=0||format!=0||subset!="";}
 int hotFilter=-1;
 int FilterWidth{get{return Math.Min(100,classify.Width/8);}}
 void PaintFilters(object sender,PaintEventArgs e){
  int w=FilterWidth;if(w<12)return;
  var g=e.Graphics;g.Clear(canvas);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  var values=new[]{colorFilter<0?"颜色":colors[colorFilter],tagFilter==""?"标签":tagFilter,sections.ContainsKey(subset)?sections[subset].title:"文件夹",shapeNames[shape],stars==0?"评分":stars==1?"未评分":(stars-1)+" 星",fmtNames[format],indexing?"读取中":"水印","更多"};
  for(int i=0;i<8;i++){
   int x=i*w;bool act=i==7?HasFilters():i==6?stampQuery.Active():values[i]!=filterNames[i];
   if(act||i==hotFilter)Soft(g,act?hover:Blend(canvas,ForeColor,.075f),new Rectangle(x,1,w-3,29),6);
   if(w<71){WriteLine(g,values[i],small,act?accent:ForeColor,new Rectangle(x,0,w-2,31),TextFormatFlags.HorizontalCenter);continue;}
   if(i==0&&colorFilter>0)Dot(g,colorFilter,x+14,15,13);
   else if(i==0){
    using(var p=new Pen(Color.Red,3)){for(int j=0;j<6;j++){p.Color=C(tones[j+1]);g.DrawArc(p,x+6,8,14,14,j*60,62);}}
   }else if(i==2)FolderIcon(g,act?accent:muted,x+4,8);
   else WriteLine(g,filterIcons[i],icons,act?accent:muted,new Rectangle(x+1,0,24,31));
   WriteLine(g,values[i],Font,act?accent:ForeColor,new Rectangle(x+23,0,w-23,31));
  }
 }
 void FilterPopup(int col){
  if(col<0||col>7)return;
  if(col==6){StampPanel(false);return;}
  var menu=NewMenu();
  if(col==0||col==1){LabelMenu(col==0?2:1);menu.Dispose();return;}
  if(col==2){
   Command(menu.Items,"所有文件夹",()=>{subset="";Filter();},subset=="");
   foreach(var s in sections.Values.Where(s=>Available(s.key)).OrderBy(s=>s.title)){
    string k=s.key;Command(menu.Items,Breadcrumb(k),()=>{subset=k;scope="";Populate();},subset==k);
   }
  }else if(col==7){
   Command(menu.Items,"水印筛选…",()=>StampPanel(false),stampQuery.Active());
   Command(menu.Items,"水印自动标签…",()=>StampPanel(true),StampRulesOn);
   if(stampQuery.Active())Command(menu.Items,"清除水印筛选",()=>{stampQuery=new StampQuery();Filter();});
   Command(menu.Items,"单据排序与分组",()=>LabelMenu(0));
   Command(menu.Items,"保存为智能文件夹",SaveView);
   Command(menu.Items,"管理智能文件夹",SmartViews);
   Command(menu.Items,"清除全部筛选",()=>{folderSearch.Clear();ResetQuery();Populate();});
  }else{
   string[] choices=col==3?new[]{"全部形状","横图","竖图","正方形"}:col==4?new[]{"全部评分","未评分","★","★★","★★★","★★★★","★★★★★"}:new[]{"全部格式","JPEG","PNG"};
   for(int j=0;j<choices.Length;j++){
    int n=j;Command(menu.Items,choices[j],()=>{if(col==3)shape=n;else if(col==4)stars=n;else format=n;Filter();},(col==3?shape:col==4?stars:format)==n);
   }
  }
  ShowMenu(menu,classify,new Point(col*FilterWidth,32));
 }
 void SaveView(){
  string text=Ask("智能文件夹","保存当前搜索和筛选条件","未命名筛选");
  if(text==null)return;
  library.searches.Add(new SavedView{watermark=stampQuery,name=text,query=search.Text,tag=tagFilter,folder=subset==""&&IsFolder?scope:subset,color=colorFilter,shape=shape,stars=stars,format=format,source=mode,group=groupMode});
  SaveTree();Populate();
 }
 void SmartViews(){
  var m=NewMenu();
  Command(m.Items,"＋   保存当前筛选",SaveView);
  foreach(var v in library.searches){
   var item=Sub(m.Items,v.name);
   Command(item,"查看匹配照片",()=>{
    if(v.folder!=""&&(!sections.ContainsKey(v.folder)||!Available(v.folder)))throw new IOException("原文件夹已被移除或锁定。");
    folderSearch.Clear();scope="";stampQuery=v.watermark??new StampQuery();tagFilter=v.tag;subset=v.folder;colorFilter=v.color;shape=v.shape;stars=v.stars;format=v.format;mode=v.source;groupMode=v.group;search.Text=v.query;Populate();
   });
   Command(item,"移除筛选",()=>{library.searches.Remove(v);SaveTree();Populate();});
  }
  ShowMenu(m,list,list.PointToClient(Cursor.Position));
 }
 void ManageTags(){
  var m=NewMenu();
  Command(m.Items,"水印自动标签…",()=>StampPanel(true),StampRulesOn);
  var generated=new HashSet<string>(all.Where(f=>f.record!=null).SelectMany(f=>f.record.generated),StringComparer.OrdinalIgnoreCase);
  foreach(var tag in KnownTags()){
   string t=tag;var sub=Sub(m.Items,t);
   Command(sub,"查看匹配照片",()=>{scope="";ResetQuery();tagFilter=t;Populate();});
   if(generated.Contains(t)){Command(sub,"管理水印自动标签…",()=>StampPanel(true));if(!labels.Values.Any(v=>v.tags.Contains(t))&&!library.nodes.Values.Any(n=>SplitTags(n.automatic).Contains(t)))continue;}
   Command(sub,generated.Contains(t)?"修改同名手动及目录标签":"修改标签名称",()=>{
    string name=Ask("修改标签","修改整个照片库的标签",t);
    if(name==null)return;
    var copy=new Dictionary<string,LabelInfo>();
    foreach(var p in labels){
     var v=p.Value;copy[p.Key]=new LabelInfo{pinned=v.pinned,color=v.color,tags=v.tags.Select(a=>a==t?name:a).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()};
    }
    foreach(var b in library.nodes.Values)b.automatic=string.Join("，",SplitTags(b.automatic).Select(a=>a==t?name:a));
    SaveLabels(copy);SaveTree();if(tagFilter==t)tagFilter=name;Reload();
   });
  }
  if(m.Items.Count==0)m.Items.Add("右键照片或文件夹可添加标签").Enabled=false;
  ShowMenu(m,list,list.PointToClient(Cursor.Position));
 }
 void Trash(){
  var m=NewMenu();AddPhotoTrash(m);
  foreach(var s in sections.Values.Where(s=>Node(s.key).trashed)){
   string id=s.key;Command(m.Items,"还原   "+s.title,()=>RecycleBranch(id,false));
  }
  if(m.Items.Count==0)m.Items.Add("回收站为空").Enabled=false;
  ShowMenu(m,list,list.PointToClient(Cursor.Position));
 }
 void QuickFolders(){
  var m=NewMenu();
  Command(m.Items,"查看全部快捷照片",()=>{scope="quick";Populate();});
  foreach(var s in sections.Values.Where(s=>Listed(s.key)&&Info(s.key).pinned)){
   string id=s.key;Command(m.Items,Breadcrumb(id),()=>{if(Locked(id))Protect(id,0);else GoFolder(id);});
  }
  ShowMenu(m,list,list.PointToClient(Cursor.Position));
 }

}
