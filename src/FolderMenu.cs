using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Text;

partial class Desk {
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern IntPtr SendMessage(IntPtr window,int message,IntPtr param,string text);
 class MenuSkin:ToolStripProfessionalRenderer {
  readonly Desk d;
  public MenuSkin(Desk desk){d=desk;RoundedEdges=false;}
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(d.canvas);}
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var p=new Pen(Color.FromArgb(96,d.muted)))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){using(var p=new Pen(Color.FromArgb(60,d.muted)))e.Graphics.DrawLine(p,10,2,e.Item.Width-6,2);}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   if(e.Item.Selected)Soft(e.Graphics,d.hover,new Rectangle(4,0,e.Item.Width-6,e.Item.Height),5);
   string icon=e.Item.Tag as string;
   if(icon=="count")icon="\uE73A";
   if(icon=="\uE8B7"||icon=="\uE8F4"){FolderIcon(e.Graphics,d.muted,10,e.Item.Height/2-6);if(icon=="\uE8F4")WriteLine(e.Graphics,"+",d.small,d.ForeColor,new Rectangle(20,6,15,18));}
   else if(!string.IsNullOrEmpty(icon))WriteLine(e.Graphics,icon,d.icons,d.muted,new Rectangle(7,0,24,e.Item.Height));
  }
  protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=d.muted;base.OnRenderArrow(e);}
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   e.TextColor=e.Item.Tag as string=="count"?d.accent:!e.Item.Enabled||e.Text!=e.Item.Text?d.muted:d.ForeColor;base.OnRenderItemText(e);
  }
 }
 ContextMenuStrip NewMenu(){
  var m=new ContextMenuStrip{Font=Font,BackColor=canvas,ForeColor=ForeColor,ShowImageMargin=false,Renderer=new MenuSkin(this),Padding=new Padding(3,5,3,5)};
  m.Closed+=(s,e)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>m.Dispose()));};
  return m;
 }
 void ShowMenu(ContextMenuStrip m,Control owner,Point p){m.Show(owner,p);}
 ToolStripMenuItem Command(ToolStripItemCollection items,string text,Action run,bool check=false,string hot="",string glyph=""){
  var item=new ToolStripMenuItem((check?"✓   ":"")+text.Replace("&","&&")){BackColor=canvas,ForeColor=ForeColor,ShortcutKeyDisplayString=hot,
   Tag=glyph,Padding=new Padding(2,3,3,3)};
  if(run!=null)item.Click+=(o,e)=>{if(!IsDisposed)BeginInvoke((Action)(()=>Safe(run)));};
  items.Add(item);return item;
 }
 ToolStripItemCollection Sub(ToolStripItemCollection items,string text,string glyph=""){
  var parent=Command(items,text,null,false,"",glyph);
  parent.DropDown.Renderer=new MenuSkin(this);parent.DropDown.BackColor=canvas;parent.DropDown.ForeColor=ForeColor;parent.DropDown.Font=Font;
  ((ToolStripDropDownMenu)parent.DropDown).ShowImageMargin=text=="文件夹图标";
  return parent.DropDownItems;
 }
 string Ask(string title,string message,string initial="",string hintText="",bool password=false,bool multi=false){
  using(var form=new Form{Text=title,BackColor=side,ForeColor=ForeColor,Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(440,multi?260:166),FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false}){
   Caption(form,new Label(),message,15,10,410,36,small);
   var input=new SearchInput{Prompt=hintText,Multiline=multi,UseSystemPasswordChar=password,Text=initial,BackColor=field,ForeColor=ForeColor,MaxLength=multi?4000:password?256:120,BorderStyle=BorderStyle.FixedSingle};
   input.SetBounds(18,52,404,multi?126:32);form.Controls.Add(input);
   var ok=ActionBtn(form,"确定",329,form.ClientSize.Height-52,91,()=>{
    if(input.Text.Trim()==""&&!multi){input.Focus();return;}form.DialogResult=DialogResult.OK;
   });ok.BackColor=hover;ok.ForeColor=accent;form.AcceptButton=ok;
   form.CancelButton=ActionBtn(form,"取消",232,ok.Top,87,form.Close);
   if(look==4||look==2)try{int dark=1;SetDark(form.Handle,20,ref dark,4);}catch{}
   form.Shown+=(o,e)=>{input.Focus();input.SelectAll();};
   return form.ShowDialog(this)==DialogResult.OK?(password?input.Text:input.Text.Trim()):null;
  }
 }
 void AddFolder(string parent){
  var title=Ask(parent==""?"新增文件夹":"新增子文件夹",parent==""?"在照片库根目录创建":"上级文件夹    "+sections[parent].title,"未命名文件夹");
  if(title!=null)GoFolder(NewLocal(title,parent,""));
 }
 void RenameFolder(string id){
  var name=Ask("重命名","电脑端显示名称，手机单据名称保持不变",sections[id].title);
  if(name!=null)ChangeFolder(id,b=>b.alias=name);
 }
 void Describe(string id){
  var text=Ask("文件夹描述","电脑端的归档说明",sections[id].note,"填写描述",false,true);
  if(text!=null)ChangeFolder(id,b=>b.description=text);
 }
 void AutoTags(string id){
  var text=Ask("设置自动标签","对本目录及子目录照片生效。逗号分隔，清空可移除。",Node(id).automatic,"例如  屋面，设备巡检",false,true);
  if(text!=null)ChangeFolder(id,b=>b.automatic=string.Join("，",SplitTags(text)));
 }
 void PinOrColor(string id,int c){
  var v=Info(id);StoreLabel(id,string.Join("，",v.tags),c<0?v.color:c,c<0?!v.pinned:v.pinned);RefreshList(false);
 }
 void DeleteFolder(string id){
  if(MessageBox.Show(this,"将「"+sections[id].title+"」及子目录移入电脑回收站？\r\n手机单据和磁盘文件会保留，后续回传仍归入原目录。","删除文件夹",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)==DialogResult.OK)RecycleBranch(id,true);
 }
 void ExportTo(string id,int kind){
  using(var d=new FolderBrowserDialog{Description=kind==2?"选择其他资源库的存放位置，将创建独立的随拍单库目录":"选择导出位置，将自动创建同名文件夹"}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   string output;UseWaitCursor=true;
   try{output=ExportFolder(id,d.SelectedPath,kind);}finally{UseWaitCursor=false;}
   status.Text="导出完成";System.Diagnostics.Process.Start(output);
  }
 }
 void OpenBundle(string parent){
  using(var picker=new OpenFileDialog{Title="从随拍单资源库复制到此处",Filter="随拍单库|随拍单库.json"}){
   if(picker.ShowDialog(this)!=DialogResult.OK)return;
   var data=Json().Deserialize<Bundle>(File.ReadAllText(picker.FileName));
   GoFolder(ImportBundle(data,parent,Path.GetDirectoryName(picker.FileName)));
  }
 }
 static readonly string[] iconsForFolder={"","\uE7C1","\uE722","\uE8F1","\uE735","\uE73E","\uE7BA","\uE80F","\uE8B9"};
 static readonly string[] glyphNames={"默认文件夹","项目","现场照片","资料","重点","已完成","待整改","建筑","设备"};
 void FolderMenu(string id,Point screen){
  var m=BuildFolderMenu(id);
  m.Show(screen);
 }
 ContextMenuStrip BuildFolderMenu(string id){
  var m=NewMenu();m.ShowImageMargin=true;
  var find=new ToolStripTextBox{AutoSize=false,Width=248,BackColor=field,ForeColor=ForeColor,BorderStyle=BorderStyle.None,Font=Font,Margin=new Padding(9,8,6,8)};
  SendMessage(find.TextBox.Handle,0x1501,(IntPtr)1,"搜索菜单…");m.Items.Add(find);
  var rows=m.Items;
  Action sep=()=>rows.Add(new ToolStripSeparator());
  sep();
  Command(rows,"新增文件夹",()=>AddFolder(""),false,"Ctrl + Shift + N","\uE8F4");
  if(id!=""){
   if(Locked(id))Command(rows,"解锁文件夹",()=>Protect(id,0),false,"","\uE785");
   else{
    Command(rows,"新增子文件夹",()=>AddFolder(id),false,"Alt + N","\uE8B7");
    var move=Sub(rows,"移动文件夹","\uE72A");
    Command(move,"照片库根目录",()=>MoveBranch(id,""),ParentOf(id)=="");
    foreach(var t in sections.Values.Where(t=>Available(t.key)&&!Inside(t.key,id)).OrderBy(t=>t.title)){
     string to=t.key;Command(move,Breadcrumb(to),()=>MoveBranch(id,to),ParentOf(id)==to);
    }
    sep();
    Command(rows,Info(id).pinned?"从快速访问移除":"添加到快速访问",()=>PinOrColor(id,-1),false,"","\uE734");
    sep();
    Command(rows,"重命名",()=>RenameFolder(id),false,"F2","\uE8AC");
    Command(rows,"复制链接",()=>{clipboardWrite(new Uri(sections[id].dir).AbsoluteUri);status.Text="已复制本机文件夹链接";},false,"","\uE71B");
    Command(rows,"标签与颜色",()=>EditLabel(true),false,"","\uE8EC");
    Command(rows,"编辑描述",()=>Describe(id),false,"","\uE70B");
    Command(rows,"设置自动标签",()=>AutoTags(id),false,"Ctrl + Shift + R","\uE8B9");
    var pwd=Sub(rows,"密码保护","\uE72E");
    if(Node(id).password!=""){
     Command(pwd,"立即锁定",()=>Protect(id,1));Command(pwd,"修改密码",()=>Protect(id,2));Command(pwd,"取消保护",()=>Protect(id,3));
    }else Command(pwd,"设置访问密码",()=>Protect(id,2));
    var sort=Sub(rows,"排列","\uE8CB");
    string[] ways={"最近回传","名称升序","名称降序","照片数量","添加日期"};
    for(int i=0;i<ways.Length;i++){
     int k=i;string parent=ParentOf(id);Command(sort,ways[i],()=>{if(parent=="")library.order=k;else EditNode(parent).sort=k;groupMode=0;SaveTree();Populate();},(parent==""?library.order:Node(parent).sort)==k);
    }
    sep();
    Command(rows,"展开 / 收起文件夹",()=>Fold(id,0),false,"","\uE8FD").Enabled=children.ContainsKey(id);
    Command(rows,"展开 / 收起同级文件夹",()=>Fold(id,1),false,"","\uE8A0");
    Command(rows,"展开 / 收起所有文件夹",()=>Fold(id,2),false,"/","\uE8A1");
    sep();
    Command(rows,"克隆",()=>GoFolder(ImportBundle(Pack(id),ParentOf(id),null)),false,"","\uE8C8");
    var export=Sub(rows,"导出…","\uE74D");Command(export,"带标注照片",()=>ExportTo(id,0));Command(export,"无标注底图（如有）",()=>ExportTo(id,1));
    var libraryMenu=Sub(rows,"添加至其它资源库…","\uE8B7");
    Command(libraryMenu,"另建随拍单资源库…",()=>ExportTo(id,2));
    Command(libraryMenu,"添加到已有随拍单库…",()=>{
     using(var d=new OpenFileDialog{Title="添加副本到此库的根文件夹",Filter="随拍单库|随拍单库.json"}){
      if(d.ShowDialog(this)!=DialogResult.OK)return;
      if(MessageBox.Show(this,"将整个文件夹的副本加入以下资源库？\r\n"+d.FileName,"添加到资源库",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
      AppendLibrary(id,d.FileName);status.Text="已添加到资源库";
     }
    });
    sep();
    Command(rows,"在父文件夹显示子文件夹内容",()=>ChangeFolder(id,b=>b.direct=!b.direct),!Node(id).direct,"","\uE8B7");
    var sym=Sub(rows,"文件夹图标","\uE899");
    for(int j=0;j<glyphNames.Length;j++){
     int i=j;Command(sym,glyphNames[i],()=>ChangeFolder(id,b=>b.glyph=iconsForFolder[i]),iconsForFolder[i]==Node(id).glyph,"",i==0?"\uE8B7":iconsForFolder[i]);
    }
    var dots=new SurfacePanel{Size=new Size(248,29),BackColor=canvas,Cursor=Cursors.Hand};
    dots.Paint+=(o,e)=>{for(int i=0;i<tones.Length;i++){
     Dot(e.Graphics,i,14+i*27,14,17);
     if(Info(id).color==i)using(var pen=new Pen(ForeColor,1.4f))e.Graphics.DrawEllipse(pen,3+i*27,3,22,22);
    }};
    dots.MouseClick+=(o,e)=>{int n=e.X/27;if(n>=tones.Length)return;m.Close();Safe(()=>PinOrColor(id,n));};
    rows.Add(new ToolStripControlHost(dots){AutoSize=false,Size=dots.Size,Margin=new Padding(5,1,2,1)});
    sep();Command(rows,"删除文件夹",()=>DeleteFolder(id),false,"Delete","\uE74D");
   }
  }else{
   Command(rows,"导入随拍单资源库…",()=>OpenBundle(""),false,"","\uE8B7");
   Command(rows,"导入本地文件夹…",PickFolder,false,"","\uE896");
   Command(rows,"下发单据到手机",SendTask,false,"","\uE724");
   Command(rows,"展开 / 收起所有文件夹",()=>Fold("",2),false,"/","\uE8A0");
   Command(rows,"回收站",Trash,false,"","\uE74D");
  }
  find.TextChanged+=(o,e)=>{
   string term=find.Text.Trim();
   foreach(ToolStripItem item in rows)if(item!=find)item.Available=term==""||item is ToolStripMenuItem&&(item.Text+((ToolStripMenuItem)item).ShortcutKeyDisplayString).IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0;
  };
  find.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){var match=rows.OfType<ToolStripMenuItem>().FirstOrDefault(it=>it.Available&&it.Enabled);if(match!=null){if(match.HasDropDownItems)match.ShowDropDown();else{m.Close();match.PerformClick();}}e.SuppressKeyPress=true;}};
  return m;
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys key){
  if(search.Focused||folderSearch.Focused||memo.Focused)return base.ProcessCmdKey(ref msg,key);
  if(key==(Keys.Control|Keys.C)&&picked.Count==1&&current!=null){CopyPhoto(current);return true;}
  if(picked.Count>1&&grid.SelectionKey(key))return true;
  if(key==(Keys.Control|Keys.A)){grid.Focus();SelectVisible();return true;}
  if(key==(Keys.Control|Keys.Shift|Keys.N)){Safe(()=>AddFolder(""));return true;}
  if(key==Keys.OemQuestion){Safe(()=>Fold(scope,2));return true;}
  if(IsFolder&&Available(scope)){
   string k=scope;
   if(key==(Keys.Alt|Keys.N)){Safe(()=>AddFolder(k));return true;}
   if(key==Keys.F2){Safe(()=>RenameFolder(k));return true;}
   if(key==(Keys.Control|Keys.Shift|Keys.R)){Safe(()=>AutoTags(k));return true;}
   if(key==Keys.Delete&&list.Focused){Safe(()=>DeleteFolder(k));return true;}
  }
  return base.ProcessCmdKey(ref msg,key);
 }
 void WireFolders(){
  list.Intercept=(i,p)=>{
   if(i<0)return false;
   var s=list.Items[i];string k=s.key;
   if(k=="tags"||k=="trash"||k=="smart"||k=="quick"||Locked(k)){
    BeginInvoke((Action)(()=>Safe(()=>{if(k=="tags")ManageTags();else if(k=="trash")Trash();else if(k=="smart")SmartViews();else if(k=="quick")QuickFolders();else Protect(k,0);})));return true;
   }
   if(s.branch&&p.X<Indent(s)+18){Safe(()=>Fold(k,0));return true;}
   if(k=="random"&&scope==k){Filter();return true;}
   if(k==scope&&IsFolder)SelectPhoto(null);
   return false;
  };
  list.MouseDown+=(o,e)=>{
   if(e.Button!=MouseButtons.Right)return;
   int i=list.IndexFromPoint(e.Location);string k=i>=ShortcutsCount?list.Items[i].key:"";
   if(k!=""&&!Locked(k)){list.SelectedIndex=i;SelectPhoto(null);}
   Point at=list.PointToScreen(e.Location);BeginInvoke((Action)(()=>Safe(()=>FolderMenu(k,at))));
  };
  list.AllowDrop=true;Point start=Point.Empty;string drag=null;
  list.MouseDown+=(o,e)=>{
   int i=list.IndexFromPoint(e.Location);
   if(e.Button==MouseButtons.Left&&i>=ShortcutsCount&&Available(list.Items[i].key)){start=e.Location;drag=list.Items[i].key;}
  };
  list.MouseUp+=(o,e)=>drag=null;
  list.MouseMove+=(o,e)=>{
   if(e.Button!=MouseButtons.Left||drag==null||Math.Abs(start.X-e.X)+Math.Abs(start.Y-e.Y)<8)return;
   var data=new DataObject();data.SetData("FieldLink.Folder",drag);drag=null;list.DoDragDrop(data,DragDropEffects.Move);
  };
  list.DragOver+=(o,e)=>{
   if(InternalPhotos(e.Data))return;
   int i=list.IndexFromPoint(list.PointToClient(new Point(e.X,e.Y)));string key=e.Data.GetData("FieldLink.Folder") as string;
   e.Effect=key!=null&&(i==0||i>=ShortcutsCount&&Available(list.Items[i].key)&&!Inside(list.Items[i].key,key))?DragDropEffects.Move:DragDropEffects.None;
  };
  list.DragDrop+=(o,e)=>{
   if(InternalPhotos(e.Data))return;
   int i=list.IndexFromPoint(list.PointToClient(new Point(e.X,e.Y)));string key=e.Data.GetData("FieldLink.Folder") as string;
   if(key!=null&&(i==0||i>=ShortcutsCount))Safe(()=>MoveBranch(key,i==0?"":list.Items[i].key));
  };
  tips.SetToolTip(nav,"点击 ＋ 新增文件夹或导入随拍单资源库");
  nav.MouseClick+=(o,e)=>{if(e.Y<36&&e.X>=nav.Width-44)FolderMenu("",nav.PointToScreen(e.Location));};
  inspector.Controls.Add(description);
  description.Cursor=Cursors.Hand;description.Click+=(o,e)=>{if(IsFolder&&Available(scope))Safe(()=>Describe(scope));};
  description.Paint+=(o,e)=>{
   e.Graphics.Clear(side);Soft(e.Graphics,field,description.ClientRectangle,6);
   if(!IsFolder||!Available(scope))return;
   string note=sections[scope].note;
   WriteLine(e.Graphics,note==""?"描述":note.Replace("\r"," ").Replace("\n"," "),Font,note==""?muted:ForeColor,new Rectangle(9,0,description.Width-16,description.Height));
  };
  details.Cursor=Cursors.Hand;hint.Cursor=Cursors.Hand;hint.Click+=(o,e)=>{if(current!=null)Safe(()=>GoFolder(current.sheet));else if(IsFolder&&Available(scope))Safe(()=>RenameFolder(scope));};
  memo.DoubleClick+=(o,e)=>{if(current==null&&IsFolder&&Available(scope))Safe(()=>Describe(scope));};
  details.MouseClick+=(o,e)=>{if(current!=null)PhotoOptions(grid.PointToClient(Cursor.Position));else if(IsFolder&&Available(scope)){if(e.Y>=90&&e.Y<111&&Node(scope).password=="")Safe(()=>Protect(scope,2));else FolderMenu(scope,Cursor.Position);}};
  tips.SetToolTip(details,"点击打开操作菜单");tips.SetToolTip(memo,"双击编辑文件夹描述");tips.SetToolTip(hint,"点击编辑文件夹名称或定位照片");
 }
 int Indent(Section s){return Math.Min(s.depth*15,Math.Max(0,list.ClientSize.Width-173));}
 void DrawFolder(Graphics g,Section s,Rectangle r,bool selected){
  var v=Info(s.key);int x=Indent(s);bool locked=Locked(s.key);
  if(s.branch)WriteLine(g,Node(s.key).closed?"\uE76C":"\uE70D",smallGlyph,muted,new Rectangle(x,r.Y+3,18,24));
  var col=v.color>0?C(tones[v.color]):selected?ForeColor:muted;
  string glyph=locked?"\uE72E":Node(s.key).glyph;
  if(glyph=="")FolderIcon(g,col,x+20,r.Top+8);else WriteLine(g,glyph,icons,col,new Rectangle(x+16,r.Top+1,26,26));
  WriteLine(g,(v.pinned?"★ ":"")+s.title,Font,ForeColor,new Rectangle(x+43,r.Top+1,r.Width-x-81,25));
  string when=s.latest==DateTime.MinValue?"暂无照片":s.latest.ToString(s.latest.Date==DateTime.Today?"今天 HH:mm":"MM-dd HH:mm");
  WriteLine(g,locked?"点击解锁":when+(v.tags.Length>0?"  ·  "+string.Join(" / ",v.tags):""),small,muted,new Rectangle(x+43,r.Top+24,r.Width-x-48,22));
  if(!locked)WriteLine(g,s.total.ToString(),small,muted,new Rectangle(r.Width-40,r.Top+1,34,25),TextFormatFlags.Right);
 }
 readonly SurfacePanel description=new SurfacePanel{Visible=false};
 Font smallGlyph=new Font("Segoe MDL2 Assets",8);
}
