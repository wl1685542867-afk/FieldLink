using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Text;

partial class Desk {
 class SurfacePanel:Panel {
  public SurfacePanel(){DoubleBuffered=true;ResizeRedraw=true;SetStyle(ControlStyles.AllPaintingInWmPaint,true);}
 }
 // Paint the whole visible viewport into a single buffer, including the row background.
 internal sealed class FolderList:ScrollSurface {
  public readonly List<Section> Items=new List<Section>();
  public event EventHandler SelectedIndexChanged;
  public event DrawItemEventHandler DrawItem;
  const int Shortcut=32, Header=36, Folder=50, Start=Shortcut*ShortcutsCount+Header;
  int selected=-1,hot=-1;
  bool batching;
  public FolderList(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|
            ControlStyles.Opaque|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
   TabStop=true;AccessibleRole=AccessibleRole.List;AccessibleName="照片库及单据文件夹";
  }
  static int RowTop(int i){return i<ShortcutsCount?i*Shortcut:Start+(i-ShortcutsCount)*Folder;}
  static int RowHeight(int i){return i<ShortcutsCount?Shortcut:Folder;}
  static int IndexAt(int y){return y<0?-1:y<ShortcutsCount*Shortcut?y/Shortcut:y<Start?-1:ShortcutsCount+(y-Start)/Folder;}
  public int IndexFromPoint(Point p){
   int i=IndexAt(p.Y+pos);
   return ClientRectangle.Contains(p)&&!OnTrack(p)&&i<Items.Count?i:-1;
  }
  int pos{get{return ScrollOffset;}}
  protected override int WheelLine{get{return Shortcut;}}
  public void EnsureSelection(){
   if(selected<0)return;
   int top=RowTop(selected),bottom=top+RowHeight(selected),offset=pos;
   if(top<offset)ScrollOffset=top;else if(bottom>offset+ClientSize.Height)ScrollOffset=bottom-ClientSize.Height;
  }
  protected override void Scrolled(){hot=IsHandleCreated&&!Sliding?IndexFromPoint(PointToClient(Cursor.Position)):-1;}
  public void BeginUpdate(){batching=true;selected=hot=-1;}
  public void EndUpdate(){
   batching=false;int n=Items.Count;
   SetExtent(Start+Math.Max(0,n-ShortcutsCount)*Folder);
   Invalidate();
  }
  public Section SelectedItem{get{return selected<0?null:Items[selected];}set{SelectedIndex=Items.IndexOf(value);}}
  public int SelectedIndex{
   get{return selected;}
   set{
    if(value<0||value>=Items.Count||value==selected)return;
    selected=value;
    if(!batching){
     EnsureSelection();
     Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
    }
   }
  }
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(BackColor);
   if(batching||DrawItem==null)return;
   int offset=-pos;
   int first=Math.Max(0,IndexAt(-offset));if(-offset>=ShortcutsCount*Shortcut)first=Math.Max(ShortcutsCount,first);
   for(int i=first;i<Items.Count;i++){
    int y=RowTop(i)+offset,h=RowHeight(i);
    if(i==ShortcutsCount){y-=Header;h+=Header;}
    if(y>=ClientSize.Height)break;
    if(y+h<=0)continue;
    var state=i==selected?DrawItemState.Selected:i==hot?DrawItemState.HotLight:DrawItemState.None;
    DrawItem(this,new DrawItemEventArgs(e.Graphics,Font,new Rectangle(0,y,ClientSize.Width-(Limit>0?14:0),h),i,state));
   }
   if(Items.Count==ShortcutsCount)WriteLine(e.Graphics,"文件夹  (0)",Font,ForeColor,new Rectangle(9,Shortcut*ShortcutsCount+4-pos,Width-18,30));
   PaintRail(e.Graphics);
  }
  public const int HeaderHeight=Header;
  void HoverAt(int i){if(hot!=i){hot=i;Invalidate();}}
  protected override void OnMouseLeave(EventArgs e){HoverAt(-1);base.OnMouseLeave(e);}
  protected override void OnMouseMove(MouseEventArgs e){
   HoverAt(Sliding?-1:IndexFromPoint(e.Location));base.OnMouseMove(e);
  }
  public Func<int,Point,bool> Intercept;
  protected override void PressContent(MouseEventArgs e){
   Focus();
   int i=IndexFromPoint(e.Location);if(e.Button==MouseButtons.Left){if(Intercept!=null&&Intercept(i,e.Location))return;SelectedIndex=i;}base.PressContent(e);
  }
  protected override bool IsInputKey(Keys k){
   switch(k&Keys.KeyCode){case Keys.Up:case Keys.Down:case Keys.Home:case Keys.End:case Keys.PageUp:case Keys.PageDown:return true;}
   return base.IsInputKey(k);
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Enter&&Intercept!=null&&Intercept(selected,new Point(100,0))){e.Handled=true;return;}
   int n=selected,step=Math.Max(1,ClientSize.Height/Folder);
   switch(e.KeyCode){
    case Keys.Up:n--;break;case Keys.Down:n++;break;case Keys.Home:n=0;break;case Keys.End:n=Items.Count-1;break;
    case Keys.PageUp:n-=step;break;case Keys.PageDown:n+=step;break;
    default:base.OnKeyDown(e);return;
   }
   SelectedIndex=Math.Max(0,Math.Min(n,Items.Count-1));e.Handled=true;
  }
 }
 public class LabelInfo {
  public string[] tags=new string[0];
  public int color;
  public bool pinned;
  public bool Empty(){return color==0&&tags.Length==0;}
 }
 Dictionary<string,LabelInfo> labels=new Dictionary<string,LabelInfo>();
 static readonly LabelInfo blank=new LabelInfo();
 static string CatalogPath{get{return Path.Combine(root,"catalog.json");}}
 static string PhotoKey(Entry f){return f.key;}
 LabelInfo Info(string key){LabelInfo v;return key!=null&&labels.TryGetValue(key,out v)?v:blank;}
 int[] tones={0x93979d,0xf26c66,0xf8984a,0xeac350,0x59c38c,0x529efe,0xae84f7,0xf08eb2,0x35c7db};
 string[] colors={"无颜色","红色","橙色","黄色","绿色","蓝色","紫色","粉色","青色"};
 string[] sorts={"最近回传","单据名称","今天收到","未归类单据","已置顶","本次新收","未标记照片"};
 int groupMode,colorFilter=-1;
 string tagFilter="";
 bool catalogError,keepPosition;
 SurfacePanel classify=new SurfacePanel(),sheetRow=new SurfacePanel(),photoRow=new SurfacePanel();
 string SheetKey{get{return IsFolder&&Available(scope)?scope:current!=null?current.sheet:null;}}
 void LoadCatalog(){
  if(!File.Exists(CatalogPath))return;
  try{
   var data=Json().Deserialize<Dictionary<string,LabelInfo>>(File.ReadAllText(CatalogPath));
   if(data==null||data.Values.Any(x=>x==null||x.tags==null||x.color<0||x.color>=tones.Length))throw new InvalidDataException();
   labels=data;
  }catch{catalogError=true;MessageBox.Show("分类文件无法读取，已保留原文件并暂停写入。\r\n"+CatalogPath);}
 }
 void StoreLabel(string key,string tags,int color,bool pinned){
  if(catalogError)throw new IOException("分类文件无法读取");
  var item=new LabelInfo{color=color,pinned=pinned,tags=tags.Split(new[]{',','，','、',';','；','\n'},StringSplitOptions.RemoveEmptyEntries)
   .Select(t=>t.Trim()).Where(t=>t.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()};
  var copy=new Dictionary<string,LabelInfo>(labels);
  if(item.Empty()&&!pinned)copy.Remove(key);else copy[key]=item;
  SaveLabels(copy);
 }
 void SaveLabels(Dictionary<string,LabelInfo> copy){
  if(catalogError)throw new IOException("分类文件无法读取");
  string tmp=CatalogPath+".new";
  File.WriteAllText(tmp,Json().Serialize(copy),Encoding.UTF8);
  if(File.Exists(CatalogPath))File.Replace(tmp,CatalogPath,CatalogPath+".bak");else File.Move(tmp,CatalogPath);
  labels=copy;
 }
 IEnumerable<string> KnownTags(){return labels.Where(p=>TagVisible(p.Key)).SelectMany(p=>p.Value.tags).Concat(inherited.Where(p=>Available(p.Key)).SelectMany(p=>p.Value)).Concat(all.Where(f=>f.record!=null).SelectMany(f=>f.record.generated)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x);}
 [System.Runtime.InteropServices.DllImport("dwmapi.dll",EntryPoint="DwmSetWindowAttribute")]
 static extern int SetDark(IntPtr window,int key,ref int value,int bytes);
 void EditLabel(bool sheet){
  string key=sheet?SheetKey:current==null?null:PhotoKey(current);
  if(key==null)return;
  var data=Info(key);int value=data.color;
  using(var form=new Form{Text=sheet?"单据分类":"照片分类",Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(472,366),BackColor=side,ForeColor=ForeColor,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   Caption(form,new Label(),(sheet?"单据   /   ":"照片   /   ")+sections[sheet?key:current.sheet].title,18,10,435,38,bold);
   Caption(form,new Label(),"标签    多个标签用逗号隔开",18,53,432,22,small);
   var edit=new TextBox{Left=20,Top=82,Width=430,BackColor=field,ForeColor=ForeColor,Text=string.Join("，",data.tags)};
   form.Controls.Add(edit);
   var chips=new FlowLayoutPanel{Left=17,Top=118,Width=435,Height=79,AutoScroll=true};
   form.Controls.Add(chips);
   foreach(string name in KnownTags().Concat(new[]{"待整改","待复核","已完成","设备巡检","施工进度","材料验收"}).Distinct(StringComparer.OrdinalIgnoreCase)){
    string tag=name;
    var b=ActionBtn(chips,tag,0,0,Math.Min(190,TextRenderer.MeasureText(tag,small).Width+24),()=>{
     var names=edit.Text.Split(',','，','、',';','；').Select(s=>s.Trim()).Where(s=>s!="").ToList();
     if(names.RemoveAll(t=>string.Equals(t,tag,StringComparison.OrdinalIgnoreCase))==0)names.Add(tag);
     edit.Text=string.Join("，",names);edit.SelectionStart=edit.Text.Length;
    });b.BackColor=canvas;b.Height=28;
    Action style=()=>{bool picked=edit.Text.Split(',' ,'，','、',';','；').Any(t=>t.Trim().Equals(tag,StringComparison.OrdinalIgnoreCase));b.ForeColor=picked?accent:ForeColor;b.BackColor=picked?hover:canvas;};
    edit.TextChanged+=(o,e)=>style();style();
   }
   Caption(form,new Label(),"颜色标记",18,200,400,23,small);
   for(int j=0;j<colors.Length;j++){
    int k=j;var swatch=ActionBtn(form,colors[k],15+k*49,228,46,()=>{value=k;form.Invalidate(true);});swatch.Height=53;
    swatch.Paint+=(o,e)=>{
     var g=e.Graphics;g.Clear(side);if(value==k)Soft(g,hover,swatch.ClientRectangle,6);
     Dot(g,k,24,15,17);WriteLine(g,colors[k],small,ForeColor,new Rectangle(0,26,48,24),TextFormatFlags.HorizontalCenter);
    };
   }
   var pinBox=new CheckBox{Text="置顶此单据",Checked=data.pinned,Visible=sheet,Left=20,Top=309,Width=159};
   form.Controls.Add(pinBox);
   var cancel=ActionBtn(form,"取消",260,303,84,form.Close);cancel.BackColor=canvas;form.CancelButton=cancel;
   var ok=ActionBtn(form,"保存分类",353,303,98,()=>{
    StoreLabel(key,edit.Text,value,pinBox.Checked);
    form.DialogResult=DialogResult.OK;
   });ok.BackColor=hover;ok.ForeColor=accent;form.AcceptButton=ok;
   if(look==4||look==2)try{int dark=1;SetDark(form.Handle,20,ref dark,4);}catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
   if(form.ShowDialog(viewer==null?(IWin32Window)this:viewer)==DialogResult.OK)RefreshList(false);
  }
 }
 void Dot(Graphics g,int color,int x,int y,int size){
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(C(tones[color])))g.FillEllipse(b,x-size/2,y-size/2,size,size);
  if(color==0)using(var p=new Pen(side,2))g.DrawLine(p,x-size/3,y+size/3,x+size/3,y-size/3);
 }
 bool MatchesLabel(Entry f){
  var a=Info(f.sheet);var b=PhotoInfo(f);
  return (groupMode!=5||recent.Contains(f.path))&&(groupMode!=6||b.Empty())&&(tagFilter==""||a.tags.Contains(tagFilter,StringComparer.OrdinalIgnoreCase)||b.tags.Contains(tagFilter,StringComparer.OrdinalIgnoreCase))&&(colorFilter<0||a.color==colorFilter||b.color==colorFilter);
 }
 bool GroupMatch(Section s){
  return groupMode==2?s.today:groupMode==3?Info(s.key).Empty():groupMode==4?Info(s.key).pinned:groupMode==5?s.fresh:groupMode==6?s.unsorted:true;
 }
 void LabelMenu(int which){
  if(which>=3){groupMode=0;colorFilter=-1;tagFilter="";folderSearch.Clear();ResetQuery();Populate();return;}
  var menu=NewMenu();
  string[] options=which==0?sorts:which==1?new[]{"全部标签"}.Concat(KnownTags()).ToArray():new[]{"全部颜色"}.Concat(colors.Skip(1)).ToArray();
  for(int k=0;k<options.Length;k++){
   int i=k;string item=options[k];
   bool chosen=which==0?groupMode==i:which==1?(i==0?tagFilter=="":tagFilter==item):i==Math.Max(0,colorFilter);
   menu.Items.Add((chosen?"✓  ":"    ")+item.Replace("&","&&"),null,(o,e)=>{
    if(which==0)groupMode=i;else if(which==1)tagFilter=i==0?"":item;else colorFilter=i==0?-1:i;
    Populate();
   });
  }
  if(which==1&&options.Length==1)menu.Items.Add("在右侧分类栏添加标签").Enabled=false;
  menu.Show(classify,which==0?classify.Width-75:which==1?FilterWidth:0,34);
 }
 void InitLabels(){
  LoadCatalog();LoadTree();
  nav.Controls.Add(arrivalLink);arrivalLink.BringToFront();arrivalLink.Cursor=Cursors.Hand;
  arrivalLink.Click+=(o,e)=>ShowIncoming();
  arrivalLink.Paint+=(o,e)=>{
   e.Graphics.Clear(side);Soft(e.Graphics,hover,arrivalLink.ClientRectangle,6);
   WriteLine(e.Graphics,"新收到 "+pending.Count+" 张   ·   点击查看  ›",small,accent,arrivalLink.ClientRectangle,TextFormatFlags.HorizontalCenter);
  };
  center.Controls.Add(classify);classify.Cursor=Cursors.Hand;
  classify.Paint+=PaintFilters;
  classify.MouseLeave+=(o,e)=>{hotFilter=-1;classify.Invalidate();};
  classify.MouseMove+=(o,e)=>{
   int i=e.X/Math.Max(1,FilterWidth);if(i!=hotFilter){hotFilter=i;classify.Invalidate();}
   string label=e.X/Math.Max(1,FilterWidth)==6?"按水印内容和日期筛选，设置自动标签。右键清除水印筛选。":"";
   if(tips.GetToolTip(classify)!=label)tips.SetToolTip(classify,label);
  };
  classify.MouseClick+=(o,e)=>Safe(()=>{int col=e.X/Math.Max(FilterWidth,1);if(col==6&&e.Button==MouseButtons.Right){stampQuery=new StampQuery();Filter();}else FilterPopup(col);});
  foreach(var row in new[]{sheetRow,photoRow}){
   bool sheet=row==sheetRow;inspector.Controls.Add(row);row.Cursor=Cursors.Hand;
   tips.SetToolTip(row,sheet?"编辑单据标签、颜色和置顶":"编辑照片标签和颜色");
   row.Click+=(o,e)=>EditLabel(sheet);
   row.Paint+=(o,e)=>{
    var g=e.Graphics;g.Clear(side);var v=sheet?Info(SheetKey):current==null?blank:PhotoInfo(current);
    Soft(g,canvas,row.ClientRectangle,5);
    Dot(g,v.color,15,15,11);
    WriteLine(g,sheet?"单据":"照片",small,muted,new Rectangle(26,0,40,30));
    WriteLine(g,v.tags.Length==0?"＋ 标签和颜色":string.Join(" · ",v.tags),small,ForeColor,new Rectangle(68,0,row.Width-72,30));
   };
  }
  WireFolders();
 }
 void RefreshList(bool receive){
  keepPosition=true;
  try{if(receive)Reload();else Populate();}finally{keepPosition=false;}
  if(viewer!=null&&!viewer.IsDisposed)viewer.RefreshPhoto(true);
 }
 readonly System.Windows.Forms.Timer receiveTimer=new System.Windows.Forms.Timer{Interval=450};
 readonly System.Windows.Forms.Timer resizeTimer=new System.Windows.Forms.Timer{Interval=16};
 readonly HashSet<string> recent=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> pending=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 readonly Panel arrivalLink=new SurfacePanel{Visible=false};
 void ShowIncoming(){
  if(pending.Count==0)return;
  arrivalLink.Visible=false;
  folderSearch.Clear();list.SelectedIndex=0;ResetQuery();
  groupMode=5;ascending=false;order.Text="最新优先 ↓";Populate();
  var f=shown.FirstOrDefault(t=>pending.Contains(t.path));
  if(f!=null){SelectPhoto(f);grid.MoveBy(0);}
  pending.Clear();grid.Focus();
 }
 void OnArrival(string path){
  if(path!=null&&TagVisible(PhysicalKey(path))&&recent.Add(path))pending.Add(path);
  if(!receiveTimer.Enabled)receiveTimer.Start();
 } void InitTimers(){
  receiveTimer.Tick+=(o,e)=>{
   if(splitL.Capture||splitR.Capture||resizeTimer.Enabled||grid.Selecting||photoPopup)return;
   receiveTimer.Stop();RefreshList(true);
   arrivalLink.Visible=pending.Count>0;arrivalLink.Invalidate();
  };
  resizeTimer.Tick+=(o,e)=>{resizeTimer.Stop();PlacePanels();Update();};
  FormClosed+=(o,e)=>{resizeTimer.Dispose();receiveTimer.Dispose();};
 }
}



