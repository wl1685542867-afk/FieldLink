using System;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using System.Reflection;
using System.Drawing;
class Check {
 [STAThread] static void Main(){try{Run();}catch(Exception ex){File.WriteAllText("obj/test-failure.txt",ex.ToString());Environment.ExitCode=1;}}
 static void Run(){
 Application.ThreadException+=(sender,e)=>{File.WriteAllText("obj/test-failure.txt",e.Exception.ToString());Environment.Exit(1);};
 Application.EnableVisualStyles();
 var desk=new Desk(true);var handle=desk.Handle;  var binding=BindingFlags.NonPublic|BindingFlags.Instance;
  string copied=null;
  typeof(Desk).GetField("clipboardWrite",binding).SetValue(desk,(Action<string>)(value=>copied=value));
  if(!(bool)typeof(Desk).GetMethod("CopyCode",binding).Invoke(desk,null)||copied!="0123456789abcdef")throw new Exception("copy");
  desk.ShowInTaskbar=false;desk.Opacity=0;desk.Show();Application.DoEvents();
  desk.CheckOfflineSetup();
  var big=desk.Size;desk.Size=desk.MinimumSize;Application.DoEvents();
  using(var snap=new Bitmap(desk.Width,desk.Height)){desk.DrawToBitmap(snap,new Rectangle(0,0,desk.Width,desk.Height));snap.Save("vmtest\\empty19.png",System.Drawing.Imaging.ImageFormat.Png);}
  desk.Size=new Size(1322,830);Application.DoEvents();
  using(var snap=new Bitmap(desk.Width,desk.Height)){desk.DrawToBitmap(snap,new Rectangle(0,0,desk.Width,desk.Height));snap.Save("vmtest\\eagle19.png",System.Drawing.Imaging.ImageFormat.Png);}
  desk.Size=big;
 string root=(string)typeof(Desk).GetField("root",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
 var setFolder=typeof(Desk).GetMethod("SetInbox",BindingFlags.NonPublic|BindingFlags.Static);
 setFolder.Invoke(null,new object[]{Path.Combine(root,"选定目录")});
 if(!File.ReadAllLines(Path.Combine(root,"folders.txt"))[0].EndsWith("选定目录"))throw new Exception();
 string previous=Path.Combine(root,"选定目录",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(previous);
 File.WriteAllText(Path.Combine(previous,"单据.txt"),"旧位置测试");using(var original=new Bitmap(8,8))original.Save(Path.Combine(previous,"sample.jpg"),System.Drawing.Imaging.ImageFormat.Jpeg);
 setFolder.Invoke(null,new object[]{Path.Combine(root,"新目录")});
 typeof(Desk).GetMethod("Reload",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(desk,null);
 if(((System.Collections.IList)typeof(Desk).GetField("all",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(desk)).Count!=1)throw new Exception("missing history");
 if(File.Exists("vmtest\\roof-marked.jpg")){
  desk.ShowInTaskbar=false;desk.Opacity=0;desk.Show();Application.DoEvents();
  if(File.Exists("vmtest\\exported14.jpg"))File.Copy("vmtest\\exported14.jpg",Path.Combine(previous,"sample.jpg"),true);
  File.Copy("vmtest\\roof-marked.jpg",Path.Combine(previous,"site.jpg"));
  File.Copy("vmtest\\roof-base.jpg",Path.Combine(previous,"site.jpg.base"));
  File.WriteAllText(Path.Combine(previous,"site.jpg.stamp"),"未开启");
  string empty=Path.Combine(root,"新目录",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(empty);
  File.WriteAllText(Path.Combine(empty,"单据.txt"),"机房巡检");
  File.WriteAllText(Path.Combine(previous,"单据.txt"),"屋面设备 · 照片复核\r\n右侧机组检查记录");
  typeof(Desk).GetMethod("Reload",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(desk,null);
  var list=desk.list;
  list.SelectedIndex=0;
  var picture=(PictureBox)typeof(Desk).GetField("photo",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(desk);
  
  var query=(TextBox)typeof(Desk).GetField("search",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(desk);
  query.Text="missing-entry";if(picture.Image!=null)throw new Exception("filter");
  query.Text="site.jpg";desk.WaitPreview();if(picture.Image==null||picture.Image.Width==8)throw new Exception("selection");
  query.Clear();
  for(int k=0;k<5;k++){
   typeof(Desk).GetMethod("ApplyLook",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(desk,new object[]{k});
   using(var snap=new Bitmap(desk.Width,desk.Height)){desk.DrawToBitmap(snap,new Rectangle(0,0,desk.Width,desk.Height));snap.Save("vmtest\\desktop"+k+".png",System.Drawing.Imaging.ImageFormat.Png);}
  }
  if(list.Items.Count!=14)throw new Exception("empty sheet");
  var marks=typeof(Desk).GetMethod("SwitchMarks",BindingFlags.NonPublic|BindingFlags.Instance);
  var info=(TextBox)typeof(Desk).GetField("memo",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(desk);
  desk.WaitPreview();if(!info.Text.Contains("已显示")||!info.Text.Contains("未开启"))throw new Exception("stamp");
  marks.Invoke(desk,null);desk.WaitPreview();if(!info.Text.Contains("已隐藏"))throw new Exception("hide "+info.Text+" / "+typeof(Desk).GetField("marked",binding).GetValue(desk));
  using(var snap=new Bitmap(desk.Width,desk.Height)){desk.DrawToBitmap(snap,new Rectangle(0,0,desk.Width,desk.Height));snap.Save("vmtest\\hidden19.png",System.Drawing.Imaging.ImageFormat.Png);}
  marks.Invoke(desk,null);
  var folderQuery=(TextBox)typeof(Desk).GetField("folderSearch",binding).GetValue(desk);
  folderQuery.Text="屋面";if(list.Items.Count!=13)throw new Exception("sheet search");
  folderQuery.Clear();if(list.Items.Count!=14)throw new Exception("reset sheet search");
  list.SelectedIndex=12;
  var prev=typeof(Desk).GetField("past",binding).GetValue(desk);var next=typeof(Desk).GetField("future",binding).GetValue(desk);
  typeof(Desk).GetMethod("Jump",binding).Invoke(desk,new[]{prev,next});if(list.SelectedIndex!=0)throw new Exception("back");
  typeof(Desk).GetMethod("Jump",binding).Invoke(desk,new[]{next,prev});if(list.SelectedIndex!=12)throw new Exception("forward");
  list.SelectedIndex=0;query.Text="site.jpg";query.Clear();
  desk.CheckLibrary();
  var toggle=typeof(Desk).GetMethod("ToggleStar",BindingFlags.NonPublic|BindingFlags.Instance);
  toggle.Invoke(desk,null);list.SelectedIndex=2;desk.WaitPreview();if(picture.Image==null)throw new Exception("favorite");
  toggle.Invoke(desk,null);if(picture.Image!=null)throw new Exception("unfavorite");
  typeof(Desk).GetMethod("Import",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(desk,new object[]{new string[]{"vmtest\\roof-marked.jpg"}});
  list.SelectedIndex=3;desk.WaitPreview();if(picture.Image==null)throw new Exception("import");
  desk.CheckFolders();Console.Error.WriteLine("PASS history, search, favorite, local import");
 } 
 using(var b=new Bitmap(1000,1000))b.Save(root+"\\sample.jpg",System.Drawing.Imaging.ImageFormat.Jpeg);
 string id=new string('a',32);
 File.WriteAllText(root+"\\out\\"+id+".json","{\"ok\":true,\"id\":\""+id+"\",\"title\":\"现场记录\",\"note\":\"测试\",\"jpg\":\"\"}");
 File.WriteAllText(Path.Combine(root,"ready"),"ok");
 var timer=new Timer{Interval=100};timer.Tick+=(o,e)=>{if(File.Exists(root+"\\stop"))Application.ExitThread();};timer.Start();Application.Run();
 }}














partial class Desk {

 public void CheckFolders(){
  string phase="new";
  try{
   string child=all.Find(f=>Path.GetFileName(f.path)=="site.jpg").sheet;
   string parent=NewLocal("华西 · 项目资料","", "屋面工程和机房验收");
   GoFolder(parent);
   string middle=NewLocal("暖通设备",parent,"");
   GoFolder(middle);MoveBranch(child,middle);
   PinOrColor(parent,5);PinOrColor(parent,-1);
   ChangeFolder(parent,b=>{b.automatic="现场，巡检";b.glyph=iconsForFolder[1];});
   ChangeFolder(child,b=>b.alias="屋面机组安装");
   if(sections[child].depth!=2||!Info(parent).pinned||sections[child].title!="屋面机组安装")throw new Exception("hierarchy");
   bool rejected=false;try{MoveBranch(parent,child);}catch(IOException){rejected=true;}if(!rejected)throw new Exception("cycle allowed");
   phase="incoming";
   string id=NewId();
   ProcessRequest(new System.Collections.Generic.Dictionary<string,string>{{"op","put"},{"sheet",child},{"id",id},{"title","手机原名"},{"note","备注"},{"jpg",Convert.ToBase64String(File.ReadAllBytes("vmtest\\roof-marked.jpg"))}});
   Reload();GoFolder(parent);SelectPhoto(null);
   if(shown.Count!=4||!shown.TrueForAll(f=>Array.IndexOf(PhotoInfo(f).tags,"巡检")>=0))throw new Exception("inheritance and upload");
   CaptureTest(this,"folders113");
   phase="folder menu";
   using(var m=BuildFolderMenu(parent)){
    m.AutoClose=false;m.Opacity=0;m.Show(this,new Point(48,30));Application.DoEvents();
    using(var snap=new Bitmap(m.Width,m.Height)){m.DrawToBitmap(snap,m.ClientRectangle);snap.Save("vmtest\\menu113.png",System.Drawing.Imaging.ImageFormat.Png);}
    var box=(ToolStripTextBox)m.Items[0];box.Text="克隆";if(System.Linq.Enumerable.Count(System.Linq.Enumerable.OfType<ToolStripMenuItem>(m.Items),it=>it.Available)!=1)throw new Exception("search");
    m.Close();
   }
   phase="fold";
   Fold(parent,0);if(list.Items.Exists(s=>s.key==child)||shown.Count!=4)throw new Exception("collapse");
   Fold(parent,0);ChangeFolder(parent,b=>b.direct=true);if(shown.Count!=0)throw new Exception("direct");
   ChangeFolder(parent,b=>b.direct=false);if(shown.Count!=4)throw new Exception("nested");
   phase="metadata";
   var f0=shown[0];Rate(f0,4);stars=5;Filter();if(shown.Count!=1)throw new Exception("rating");
   ResetQuery();format=2;Filter();if(shown.Count!=0)throw new Exception("png");
   ResetQuery();shape=1;Filter();if(shown.Count==0)throw new Exception("landscape");
   ResetQuery();library.searches.Add(new SavedView{name="巡检",tag="巡检",folder=parent,color=-1});SaveTree();LoadTree();
   if(library.searches.Count!=1||Rating(f0)!=4)throw new Exception("reload");
   phase="clone";
   var clone=ImportBundle(Pack(parent),"",null);GoFolder(clone);if(shown.Count!=4||!shown.Exists(f=>f.layer)||!shown.Exists(f=>Rating(f)==4))throw new Exception("clone");
   phase="export";
   string path=ExportFolder(parent,root,2);
   string imported=ImportBundle(Json().Deserialize<Bundle>(File.ReadAllText(Path.Combine(path,"随拍单库.json"))),"",path);
   GoFolder(imported);if(shown.Count!=4||!shown.Exists(f=>f.layer))throw new Exception("bundle");
   if(Directory.GetFiles(ExportFolder(parent,root,1),"*.jpg",SearchOption.AllDirectories).Length!=4)throw new Exception("plain export");
   string target=Path.Combine(path,"随拍单库.json");
   AppendLibrary(child,target);
   var appended=Json().Deserialize<Bundle>(File.ReadAllText(target));
   var merged=ImportBundle(appended,"",path);
   GoFolder(merged);if(shown.Count!=8||!File.Exists(target+".bak"))throw new Exception("append library");
   phase="lock";
   string secret=MakePassword("abc123",RandomBytes(16));
   if(!PasswordValid("abc123",secret)||PasswordValid("wrong",secret))throw new Exception("password");
   ChangeFolder(parent,b=>b.password=secret);GoFolder("");if(all.Exists(f=>f.sheet==child)||list.Items.Exists(s=>s.key==child))throw new Exception("lock");
   unlocked.Add(parent);Reload();if(!all.Exists(f=>f.sheet==child))throw new Exception("unlock");
   phase="recycle";
   RecycleBranch(parent,true);if(all.Exists(f=>f.sheet==child)||!File.Exists(f0.path))throw new Exception("trash");
   RecycleBranch(parent,false);if(shown.Count!=4)throw new Exception("restore");
   phase="batch";CheckBatch(child,id);
   phase="watermark";CheckWatermark();
   phase="stamp filters";CheckStampFilters();
   GoFolder("");File.WriteAllText(Path.Combine(root,"checks113"),"PASS tree, move, cycle, phone arrival, auto tags, popup search, fold, filters, clone, export, import, lock, recycle and restore");
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"checks113"),phase+" "+ex.ToString());throw;}
 }

 public void WaitPreview(){
  var watch=System.Diagnostics.Stopwatch.StartNew();
  while((awaitingPreview||photo.Image==null)&&watch.ElapsedMilliseconds<6000){Application.DoEvents();System.Threading.Thread.Sleep(5);}
  if(awaitingPreview||photo.Image==null)throw new Exception("preview timeout: "+details.Text);
 }
 public void CheckOfflineSetup(){
  Exception error=null;
  BeginInvoke((Action)(()=>{
   var form=Application.OpenForms.Cast<Form>().First(x=>x.Text.Contains("离线使用"));
   try{
    form.Opacity=0;
    var qr=form.Controls.OfType<PictureBox>().Single();
    if(qr.Image==null||!form.Controls.OfType<TextBox>().Any(t=>t.Text.Contains(phone.Tls.Fingerprint.Substring(0,32))))throw new Exception("certificate view");
    CaptureTest(form,"offline-setup-test");
    form.Controls.OfType<Button>().Single(b=>b.Text.Contains("离线版扫码")).PerformClick();
    if(!form.Controls.OfType<TextBox>().Any(t=>t.Text.Contains(phone.SecureOrigin)))throw new Exception("QR origin");
   }catch(Exception ex){error=ex;}finally{form.Close();}
  }));
  PhoneDialog(this);
  if(error!=null)throw error;
 }
 void WaitIndex(){
  var watch=System.Diagnostics.Stopwatch.StartNew();
  while((indexing||stampTimer.Enabled)&&watch.ElapsedMilliseconds<7000){Application.DoEvents();System.Threading.Thread.Sleep(10);}
  if(indexing||stampTimer.Enabled||all.Any(x=>x.record==null))throw new Exception("index timeout");
 }
 void CheckStampFilters(){
  WaitIndex();
  var f=shown.Single();
  string id=f.sheet;
  if(f.record.DateText!="2026-12-16"||!f.record.fields[0].Contains("屋面 A&B <1>"))throw new Exception("parse XMP");
  var t=StampRecord.Parse("简约时间  ·  2026-12-05  周六  15:05\n屋面\n单据  西区\n区域  A1\n事项  巡检\n华西工程  ·  复查\n区域  A2\n2026-12-07  星期一  12:05",new DateTime(2026,11,3));
  var dates=new StampQuery{from="2026-12-07",until="2026-12-07",area="A2",sheet="西区",template="华西工程"};
  if(dates.Match(t)||t.fields[2].Length!=2)throw new Exception("date priority");
  dates.dateMode=2;if(!dates.Match(t))throw new Exception("multiple stamps");
  var exif=new byte[]{255,216,255,225,0,72,69,120,105,102,0,0,73,73,42,0,8,0,0,0,
   1,0,105,135,4,0,1,0,0,0,26,0,0,0,0,0,0,0,1,0,3,144,2,0,20,0,0,0,44,0,0,0,0,0,0,0};
  byte[] example=exif.Concat(System.Text.Encoding.ASCII.GetBytes("2026:01:05 12:01:56\0")).Concat(new byte[]{255,217}).ToArray();
  bool packet;DateTime? taken;Watermark.Read(new MemoryStream(example),out packet,out taken);
  if(taken!=new DateTime(2026,1,5))throw new Exception("EXIF");
  string old=Path.Combine(sections[id].dir,"legacy-wm.jpg");
  File.Copy("vmtest\\roof-base.jpg",old);
  File.WriteAllText(old+".stamp","工程记录  ·  复核\n单据  机房\n区域  地下室\n事项  验收\n2026-12-15  15:20");
  Reload();WaitIndex();
  search.Text="冷水机组";if(shown.Single().path!=f.path)throw new Exception("global search");
  search.Text="地下室";if(shown.Single().path!=old)throw new Exception("legacy search");
  ResetQuery();
  StoreLabel(f.key,"人工标签",3,false);
  Exception dialogError=null;
  BeginInvoke((Action)(()=>{
   var dialog=Application.OpenForms.Cast<Form>().First(d=>d.Text=="水印筛选与自动标签");
   try{
    dialog.Opacity=0;
    var controls=dialog.Controls.Cast<Control>().SelectMany(c=>c.Controls.Cast<Control>()).ToArray();
    var combos=controls.OfType<ComboBox>();
    combos.First(c=>c.AccessibleName=="所在区域").Text="屋面";
    combos.First(c=>c.AccessibleName=="事项").Text="复核";
    foreach(var date in controls.OfType<DateTimePicker>()){date.Value=new DateTime(2026,12,16);date.Checked=true;}
    CaptureTest(dialog,"stampFilter116");
    dialog.Controls.OfType<Button>().Single(b=>b.Text=="自动标签").PerformClick();
    foreach(var check in controls.OfType<CheckBox>())check.Checked=check.Text=="所在区域"||check.Text=="事项";
    var table=controls.OfType<DataGridView>().Single();
    table.Rows[0].Cells[0].Value="冷水机组";table.Rows[0].Cells[1].Value="暖通，设备巡检";
    CaptureTest(dialog,"stampRules116");
    dialog.Controls.OfType<Button>().Single(b=>b.Text=="应用").PerformClick();
   }catch(Exception ex){dialogError=ex;dialog.Close();}
  }));
  FilterPopup(6);
  if(dialogError!=null)throw dialogError;
  if(shown.Count!=1||shown[0].path!=f.path||!stampQuery.Active())throw new Exception("UI filter");
  var tags=PhotoInfo(shown[0]);
  if(tags.color!=3||!new[]{"人工标签","屋面 A&B <1>","冷水机组复核","暖通","设备巡检"}.All(n=>tags.tags.Contains(n)))throw new Exception("rules "+string.Join("/",tags.tags));
  SelectPhoto(shown[0]);WaitPreview();if(!memo.Text.Contains("水印自动标签"))throw new Exception("inspector tags");CaptureTest(this,"stampResults116");
  library.searches.Add(new SavedView{watermark=stampQuery,name="复核测试",folder="",tag="",query=""});
  SaveTree();LoadTree();ResetQuery();
  if(shown.Count!=2||stampQuery.Active()||!library.searches.Last().watermark.Match(f.record)||library.stampMask!=3||library.stampRules.Count!=1)throw new Exception("saved filters");
  tagFilter="暖通";Filter();if(shown.Count!=1)throw new Exception("generated tag filter");
  File.WriteAllText(old+".stamp","现场巡检  ·  现场\n区域  B2\n事项  冷水机组验收");
  Reload();WaitIndex();
  if(shown.Count!=2||KnownTags().Contains("地下室")||!KnownTags().Contains("B2"))throw new Exception("changed legacy");
  var incoming=NewId();
  ProcessRequest(new System.Collections.Generic.Dictionary<string,string>{{"op","put"},{"sheet",id},{"id",incoming},{"title","新收测试"},{"note",""},{"jpg",Convert.ToBase64String(File.ReadAllBytes("obj\\embedded.jpg"))}});
  Reload();WaitIndex();
  if(shown.Count!=3||!shown.Any(x=>x.key==id+"/"+incoming+".jpg"&&PhotoInfo(x).tags.Contains("暖通")))throw new Exception("new arrival");
  tagFilter="";
  stampQuery=new StampQuery{dateMode=1,from="2026-12-16"};Filter();
  if(shown.Count!=0)throw new Exception("missing EXIF should not use receipt time");
  stampQuery=new StampQuery{presence=1,from="2026-12-16",until="2026-12-16"};Filter();
  if(shown.Count!=2)throw new Exception("inclusive date range");
  ResetQuery();
  library.stampMask=0;library.stampRules.Clear();ApplyStampRules();SaveTree();ResetQuery();
  if(!PhotoInfo(f).tags.Contains("人工标签")||PhotoInfo(f).tags.Contains("暖通"))throw new Exception("manual label");
  File.WriteAllText(Path.Combine(root,"checks116"),"PASS XMP and legacy search, EXIF priority, multiple stamps, dates, UI filter, rules, smart view, new arrival, date fallback, update and removal");
 }
 void CheckWatermark(){
  GoFolder("");Import(new[]{Path.GetFullPath("obj\\embedded.jpg")});
  var entry=shown.Single();SelectPhoto(entry);WaitPreview();
  if(File.Exists(entry.path+".stamp")||!memo.Text.Contains("照片内嵌")||!memo.Text.Contains("屋面 A&B <1>")||!memo.Text.Contains("华西工程"))throw new Exception("embedded "+memo.Text);
  string output=ExportPhotos(new[]{entry},root,0);
  using(var file=File.OpenRead(Directory.GetFiles(output).Single()))
   if(!Watermark.Read(file).Contains("冷水机组复核"))throw new Exception("export XMP");
  using(var broken=new MemoryStream(new byte[]{255,216,255,225,255,255,1}))
   if(Watermark.Read(broken)!=null)throw new Exception("invalid length");
  File.WriteAllText(entry.path+".stamp","obsolete");
  File.SetLastWriteTimeUtc(entry.path,DateTime.UtcNow.AddMinutes(-1));
  Reload();SelectPhoto(shown.Single());WaitPreview();
  if(memo.Text.Contains("obsolete")||!memo.Text.Contains("照片内嵌"))throw new Exception("metadata priority");
  var legacy=Path.Combine(root,"legacy.jpg");var copy=Path.Combine(root,"copy.jpg");
  File.Copy("vmtest\\roof-base.jpg",legacy);
  File.WriteAllText(legacy+".stamp","华西工程\n区域  A&B <1>");
  Watermark.Export(legacy,legacy,copy);
  using(var old=File.OpenRead(legacy))using(var newer=File.OpenRead(copy))
   if(Watermark.Read(old)!=null||Watermark.Read(newer)!="华西工程\n区域  A&B <1>")throw new Exception("legacy export");
  using(var bmp=Image.FromFile(copy))if(bmp.Width<100)throw new Exception("legacy pixels");
  var again=Path.Combine(root,"embedded-again.jpg");Watermark.Export(entry.path,entry.path,again);
  if(!File.ReadAllBytes(entry.path).SequenceEqual(File.ReadAllBytes(again)))throw new Exception("unexpected rewrite");
  CaptureTest(this,"watermark115");
  // Mimic a large folder without duplicating field data. Exercise cold painting and stale callbacks.
  var many=new System.Collections.Generic.List<Entry>();
  for(int i=0;i<195;i++)many.Add(new Entry{key="test/"+i,path=entry.path,modified=i,bytes=entry.bytes,sheet=entry.sheet,title="设备 "+i,note="",local=true});
  shown=many;grid.Arrange(true);SelectPhoto(many[0]);
  var timer=System.Diagnostics.Stopwatch.StartNew();
  grid.Refresh();long firstPaint=timer.ElapsedMilliseconds;
  if(!awaitingPreview)throw new Exception("synchronous decode");
  CheckScrolling();
  for(int i=1;i<50;i++)SelectPhoto(many[i]);
  var panels=new Control[]{bar,nav,center,inspector};
  var painted=new System.Collections.Generic.HashSet<Control>();
  PaintEventHandler sawPaint=(sender,ev)=>painted.Add((Control)sender);
  foreach(var p in panels)p.Paint+=sawPaint;
  try{
   for(int pass=0;pass<4;pass++){
    WindowState=FormWindowState.Minimized;Application.DoEvents();
    WindowState=pass%2==0?FormWindowState.Maximized:FormWindowState.Normal;
    Application.DoEvents();
    if(nav.Right>center.Left||center.Right>inspector.Left||inspector.Right!=ClientSize.Width-5||
       grid.Height<=0||list.Height<=0)throw new Exception("panel bounds after restore");
    painted.Clear();
    OnActivated(EventArgs.Empty);
    if(panels.Any(p=>!painted.Contains(p)))throw new Exception("panel not painted at activation");
   }
  }finally{foreach(var p in panels)p.Paint-=sawPaint;}
  SelectPhoto(entry);WaitPreview();
  if(current!=entry||hint.Text!=entry.title||!memo.Text.Contains("屋面 A&B <1>")||!grid.Visible||!inspector.Visible||!nav.Visible)throw new Exception("restore");
  Reload();
  File.WriteAllText(Path.Combine(root,"checks115"),"PASS phone JPEG only, XMP priority, legacy export, malformed input, 195 entries, quick switch and restore. First grid paint "+firstPaint+" ms");
 }
 void CheckBatch(string child,string id){
  GoFolder(child);
  Action<int,Keys> click=(i,modifier)=>{
   var t=grid.Tile(i);
   grid.Press(new MouseEventArgs(MouseButtons.Left,1,t.X+12,t.Y+12,0),modifier);
   typeof(Control).GetMethod("OnMouseUp",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(grid,new object[]{new MouseEventArgs(MouseButtons.Left,1,t.X+12,t.Y+12,0)});
  };
  click(0,0);click(2,Keys.Control);
  if(picked.Count!=2||picked.Contains(shown[1].key))throw new Exception("ctrl");
  click(2,Keys.Control);if(picked.Count!=1)throw new Exception("toggle");
  click(0,0);click(2,Keys.Shift);if(picked.Count!=3||!batchPane.Visible)throw new Exception("shift");
  grid.SelectionKey(Keys.Control|Keys.A);if(picked.Count!=4)throw new Exception("all");
  grid.SelectionKey(Keys.Escape);if(picked.Count!=0)throw new Exception("clear");
  grid.Press(new MouseEventArgs(MouseButtons.Left,1,3,2,0),0);
  var r=grid.Tile(1);
  grid.DrawTo(new Point(r.Right-15,r.Bottom-14));
  if(picked.Count!=2)throw new Exception("box "+picked.Count);
  CaptureTest(this,"marquee114");grid.EndBox(false);
  grid.Press(new MouseEventArgs(MouseButtons.Left,1,1,1,0),Keys.Control);
  grid.DrawTo(new Point(r.Right-15,r.Bottom-14));if(picked.Count!=0)throw new Exception("ctrl box");
  grid.EndBox(true);if(picked.Count!=2)throw new Exception("cancel");
  grid.SelectionKey(Keys.Control|Keys.A);
  var items=Chosen();var key=items[0].key;
  StoreLabel(key,"原标签",1,false);
  SetBatchLabels(items,new[]{"待复核","设备安装"},-1);ColorBatch(items,5);RateBatch(items,4);
  if(picked.Count!=4||!Info(key).tags.Contains("原标签")||items.Any(f=>Info(f.key).color!=5||Rating(f)!=4||!Info(f.key).tags.Contains("待复核")))throw new Exception("labels");
  RefreshList(true);if(picked.Count!=4)throw new Exception("reload");
  var tile=grid.Tile(0);
  grid.Press(new MouseEventArgs(MouseButtons.Left,1,tile.X+15,tile.Y+12,0),0);
  if(picked.Count!=4)throw new Exception("drag press lost selection");
  typeof(Control).GetMethod("OnMouseUp",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(grid,new object[]{new MouseEventArgs(MouseButtons.Left,1,20,25,0)});
  if(picked.Count!=1||batchPane.Visible||!photo.Visible||!details.Visible)throw new Exception("single layout");
  grid.SelectionKey(Keys.Control|Keys.A);
  if(!batchPane.Visible||batchPane.Bounds!=inspector.ClientRectangle||details.Visible)throw new Exception("summary layout");
  CaptureTest(this,"selected114");
  var before=Size;Size=MinimumSize;Application.DoEvents();if(batchPane.Bounds!=inspector.ClientRectangle)throw new Exception("small summary");
  CaptureTest(this,"selectedSmall114");Size=before;Application.DoEvents();
  using(var m=BatchMenu(Chosen())){
   m.Opacity=0;m.Show(this,new Point(48,30));Application.DoEvents();
   using(var snap=new Bitmap(m.Width,m.Height)){m.DrawToBitmap(snap,m.ClientRectangle);snap.Save("vmtest\\photo-menu114.png",System.Drawing.Imaging.ImageFormat.Png);}
   m.Close();
  }
  var target=NewLocal("复核归档","","测试拖入");RefreshList(true);
  var iTarget=list.Items.FindIndex(s=>s.key==target);
  if(iTarget<ShortcutsCount)throw new Exception("missing target");
  list.ScrollOffset=9999;
  int y=0;while(y<list.Height&&list.IndexFromPoint(new Point(50,y))!=iTarget)y++;
  if(y>=list.Height)throw new Exception("target scroll");
  var p=list.PointToScreen(new Point(50,y+10));
  var payload=new DataObject();payload.SetData(PhotoDrag,dragId);dragSet=Chosen();
  var args=new DragEventArgs(payload,1,p.X,p.Y,DragDropEffects.Move,DragDropEffects.None);
  Action<string> send=(name)=>typeof(Control).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(list,new object[]{args});
  send("OnDragOver");if(dropIndex!=iTarget||args.Effect!=DragDropEffects.Move)throw new Exception("highlight");CaptureTest(this,"drag114");
  send("OnDragDrop");dragSet=null;
  if(shown.Count!=0||sections[target].total!=4||sections[child].total!=0)throw new Exception("drag");
  LoadTree();GoFolder(target);
  string rev=NewId();
  ProcessRequest(new System.Collections.Generic.Dictionary<string,string>{{"op","replace"},{"revision",rev},{"stamp","重新标注"},{"sheet",child},{"id",id},{"title","原手机单据"},{"note",""},{"jpg",Convert.ToBase64String(File.ReadAllBytes("vmtest\\roof-base.jpg"))}});
  Reload();
  if(shown.Count!=4||!shown.Exists(f=>f.key==child+"/"+id+".jpg"&&File.ReadAllText(f.path+".rev")==rev))throw new Exception("re-upload");
  grid.SelectionKey(Keys.Control|Keys.A);items=Chosen();
  string output=ExportPhotos(items,root,2);
  if(Directory.GetFiles(output).Length!=items.Length+items.Count(f=>f.layer))throw new Exception("export");
  if(items.Any(f=>Info(f.key).color!=5||Rating(f)!=4))throw new Exception("metadata lost");
  DeletePhotos(items);LoadTree();Reload();
  if(shown.Count!=0||trashEntries.Count!=4||items.Any(f=>!File.Exists(f.path)))throw new Exception("delete");
  RestorePhotos(trashEntries.Take(1).ToArray());if(shown.Count!=1)throw new Exception("single restore");
  RestorePhotos(trashEntries.ToArray());if(shown.Count!=4||trashEntries.Count!=0)throw new Exception("restore batch");
  MovePhotos(shown.ToArray(),child);
  if(items.Any(f=>library.photoFolders.ContainsKey(f.key)))throw new Exception("original membership");
  File.WriteAllText(Path.Combine(root,"checks114"),"PASS Ctrl, Shift, select all, marquee, cancel, labels, color, rating, reload, sidebar drag, re-upload, export, trash and restore");
 }
 static void CaptureTest(Form f,string name){
  using(var snap=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(snap,new Rectangle(0,0,f.Width,f.Height));snap.Save("vmtest\\"+name+".png",System.Drawing.Imaging.ImageFormat.Png);}
 }
 public void CheckScrolling(){
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  Action<string,MouseEventArgs> send=(m,a)=>typeof(Gallery).GetMethod(m,flags).Invoke(grid,new object[]{a});
  Action<int> pump=ms=>{
   var timer=System.Diagnostics.Stopwatch.StartNew();
   while(timer.ElapsedMilliseconds<ms){Application.DoEvents();System.Threading.Thread.Sleep(5);}
  };
  if(grid.Limit<1000)throw new Exception("missing gallery scrollbar");
  var chosen=current;
  send("OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,140,124,-120));pump(300);
  if(SystemInformation.MouseWheelScrollLines!=0&&grid.ScrollOffset<=0)throw new Exception("wheel");
  var t=grid.Thumb;int x=t.Left+2;
  send("OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,x,t.Top+3,0));
  if(!grid.Sliding)throw new Exception("drag start");
  send("OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,x,grid.Height+15,0));
  send("OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,x,grid.Height+15,0));
  if(grid.ScrollOffset!=grid.Limit||grid.Selecting||current!=chosen||picked.Count!=1)throw new Exception("drag to end");
  grid.ScrollOffset=grid.Limit/2;int z=zoom.Value;WheelZoom(120);
  if(zoom.Value!=z+20||grid.ScrollOffset<grid.Limit*.35||grid.ScrollOffset>grid.Limit*.65)throw new Exception("zoom anchor");
  zoom.Value=z;
  grid.ScrollOffset=grid.Limit;var last=grid.Tile(194);
  grid.Press(new MouseEventArgs(MouseButtons.Left,1,last.X+18,last.Y+18-grid.ScrollOffset,0),Keys.None);
  send("OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,0,0,0));
  if(current!=shown.Last())throw new Exception("scrolled hit");
  var saved=memo.Text;
  WaitPreview();memo.Text=string.Join("\r\n",Enumerable.Range(1,65).Select(i=>"水印信息 "+i));
  FitMemo();Application.DoEvents();memo.Rail.ScrollOffset=memo.Rail.Limit;
  if(memo.ScrollBars!=ScrollBars.None||(int)SendMessage(memo.Handle,0xce,IntPtr.Zero,IntPtr.Zero)<40)throw new Exception("memo scrolling");
  memo.Text=saved;
  grid.ScrollOffset=0;
  for(int i=0;i<shown.Count;i++){shown[i].modified=shown[0].modified;shown[i].time=DateTime.Now;}
  SelectPhoto(shown[1]);counter.Text="195 张照片    ·    1 条单据";pump(200);
  CaptureTest(this,"scroll119");
  using(var frame=new Bitmap(grid.Width,grid.Height)){
   grid.DrawToBitmap(frame,grid.ClientRectangle);
   for(int y=0;y<grid.Height;y++)if(frame.GetPixel(grid.Width-7,y).GetBrightness()>.9f)throw new Exception("native white track");
  }
  var old=Size;Size=MinimumSize;pump(80);CaptureTest(this,"scrollSmall119");Size=old;
  grid.ScrollOffset=0;
  File.WriteAllText(Path.Combine(root,"checks119"),"PASS gallery wheel, drag, reach last of 195, selection isolation, zoom anchor, memo and dark rail");
 }
 // Inspect both clipboard formats without replacing the user's clipboard.
 string bitmapHash,pngHash;
 static string PixelHash(Bitmap image){
  var r=new Rectangle(0,0,image.Width,image.Height);
  var data=image.LockBits(r,System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  try{
   byte[] buffer=new byte[image.Width*image.Height*4];
   for(int y=0;y<image.Height;y++)System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),buffer,y*image.Width*4,image.Width*4);
   using(var sha=System.Security.Cryptography.SHA256.Create())return image.Size+Convert.ToBase64String(sha.ComputeHash(buffer));
  }finally{image.UnlockBits(data);}
 }
 void CaptureCopy(DataObject data){
  bitmapHash=PixelHash((Bitmap)data.GetImage());
  using(var png=new Bitmap((Stream)data.GetData("PNG",false)))pngHash=PixelHash(png);
 }
 void VerifyCopy(string path,Action trigger){
  bitmapHash=pngHash=null;trigger();Application.DoEvents();
  using(var image=Decode(path,int.MaxValue)){
   var expected=PixelHash(image);
   if(expected!=bitmapHash||expected!=pngHash)throw new Exception("Wrong clipboard bitmap or PNG "+path+" / "+expected+" / "+bitmapHash+" / "+pngHash);
  }
 }
 void TestCopyMenu(ContextMenuStrip menu,string path,string name,bool multi=false){
  using(menu){
   menu.AutoClose=false;menu.Opacity=0;menu.Show(this,new Point(22,40));Application.DoEvents();
   using(var snap=new Bitmap(menu.Width,menu.Height)){
    menu.DrawToBitmap(snap,menu.ClientRectangle);
    snap.Save("vmtest\\"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
   }
   var item=menu.Items.OfType<ToolStripMenuItem>().Single(i=>i.Text==(multi?"复制此张图片":"复制图片"));
   if(!item.Enabled)throw new Exception("Copy disabled");
   VerifyCopy(path,()=>item.PerformClick());menu.Close();
  }
 }
 public void CheckLibrary(){
  try{
   var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   var file=current.path;var photoKey=PhotoKey(current);var sheet=current.sheet;
   var clipboard=writePhotoClipboard;writePhotoClipboard=CaptureCopy;
   grid.Focus();
   TestCopyMenu(BatchMenu(Chosen()),file,"copy-grid120");
   string markedHash=bitmapHash;
   SwitchMarks();
   VerifyCopy(file+".base",()=>{var msg=new Message();ProcessCmdKey(ref msg,Keys.Control|Keys.C);});
   if(bitmapHash==markedHash)throw new Exception("missing annotation difference");
   SwitchMarks();
   var original=current;SelectVisible();var clicked=shown.First(x=>x!=original);
   TestCopyMenu(BatchMenu(Chosen(),clicked),clicked.path,"copy-many120",true);
   if(Chosen().Length!=shown.Count)throw new Exception("copy cleared selection");
   SelectPhoto(original);WaitPreview();
   StoreLabel(sheet,"暖通，设备巡检",5,true);
   StoreLabel(photoKey,"待复核，待复核",2,false);
   StoreLabel(sheet,"暖通，设备巡检",5,true);
   labels.Clear();LoadCatalog();
   if(Info(photoKey).tags.Length!=1||!Info(sheet).pinned||Info(sheet).color!=5||Info(photoKey).color!=2)throw new Exception("storage");
   Populate();tagFilter="待复核";colorFilter=5;Filter();
   if(shown.Count!=1||current.path!=file)throw new Exception("combination");
   ResetQuery();groupMode=4;Populate();if(list.Items.Count!=13||shown.Count!=2)throw new Exception("pin");
   groupMode=0;Populate();
   // Compare the fixed glyph region separately from the right-aligned photo count.
   int[] baseline=null;
   int initialLeft=prefL,initialRight=prefR;
   for(int i=0;i<48;i++){
    prefL=initialLeft+6*(i<=16?i:i<=32?32-i:i-32);prefR=initialRight+(i%10)*4;
    PlacePanels();Update();Application.DoEvents();
    using(var frame=new Bitmap(list.Width,list.Height)){
     list.DrawToBitmap(frame,list.ClientRectangle);
     int[] ink=new int[134*170];int at=0,different=0;
     for(int y=0;y<170;y++)for(int x=0;x<134;x++){
      int pixel=frame.GetPixel(x,y).ToArgb();ink[at++]=pixel;
      if(pixel!=list.BackColor.ToArgb())different++;
     }
     if(different<500||baseline!=null&&!System.Linq.Enumerable.SequenceEqual(baseline,ink))throw new Exception("text shifted at "+i);
     baseline=ink;
    }
   }
   if(list.IndexFromPoint(new Point(30,396))!=-1||list.IndexFromPoint(new Point(30,425))!=12)throw new Exception("heading hit area");
   using(var testList=new FolderList()){
    testList.Size=new Size(240,270);Controls.Add(testList);testList.BeginUpdate();
    for(int i=0;i<70;i++)testList.Items.Add(new Section{key=i.ToString()});
    testList.EndUpdate();testList.SelectedIndex=69;Application.DoEvents();
    if(testList.ScrollOffset<2000||testList.IndexFromPoint(new Point(40,258))!=69)throw new Exception("scroll to last");
    testList.SelectedIndex=0;if(testList.ScrollOffset!=0)throw new Exception("scroll to top");
    Controls.Remove(testList);
   }
   CaptureTest(this,"library110");
   var oldSize=Size;Size=MinimumSize;Application.DoEvents();CaptureTest(this,"small110");Size=oldSize;
   BeginInvoke((Action)(()=>{
    foreach(Form dialog in Application.OpenForms)if(dialog.Text=="照片分类"){dialog.Opacity=0;CaptureTest(dialog,"edit110");dialog.Close();break;}
   }));
   EditLabel(false);
   using(var view=new Viewer(this)){
    viewer=view;
    view.Bounds=new Rectangle(10,10,1300,810);view.Opacity=0;view.ShowInTaskbar=false;view.Show(this);Application.DoEvents();
    Action<string,EventArgs> send=(name,args)=>typeof(Viewer).GetMethod(name,flags).Invoke(view,new object[]{args});
    Func<string,float> get=k=>(float)typeof(Viewer).GetField(k,flags).GetValue(view);
    CaptureTest(view,"viewer110");
    float fit=get("scale");
    send("OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,660,350,600));
    if(get("scale")<=fit)throw new Exception("zoom");
    float before=get("ox");
    send("OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,630,380,0));
    send("OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,465,435,0));
    send("OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,465,435,0));
    if(Math.Abs(get("ox")-before+165)>1)throw new Exception("pan");
    float offset=get("ox"),z=get("scale");
    Func<ContextMenuStrip> viewerMenu=()=>(ContextMenuStrip)typeof(Viewer).GetMethod("PreviewMenu",flags).Invoke(view,null);
    TestCopyMenu(viewerMenu(),file,"copy-viewer120");
    send("OnKeyDown",new KeyEventArgs(Keys.Space));
    if(marked||get("ox")!=offset||get("scale")!=z)throw new Exception("annotation");
    VerifyCopy(file+".base",()=>send("OnKeyDown",new KeyEventArgs(Keys.Control|Keys.C)));
    if(get("ox")!=offset||get("scale")!=z)throw new Exception("copy altered zoom");
    send("OnKeyDown",new KeyEventArgs(Keys.Space));
    send("OnKeyDown",new KeyEventArgs(Keys.Right));if(current.path==file)throw new Exception("next");
    TestCopyMenu(viewerMenu(),current.path,"copy-next120");
    writePhotoClipboard=clipboard;
    File.WriteAllText(Path.Combine(root,"checks120"),"PASS copy image: gallery, multi-selection target, viewer zoom/pan, next, Ctrl+C, marks on/off, full-size bitmap and PNG identical pixels");
    send("OnKeyDown",new KeyEventArgs(Keys.Left));if(current.path!=file)throw new Exception("prev");
    send("OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,660,350,600));z=get("scale");
    File.Copy(file,Path.Combine(Path.GetDirectoryName(file),"arrived.jpg"));
    RefreshList(true);
    if(current.path!=file||shown.Count!=3||get("scale")!=z)throw new Exception("reception");
    viewer=null;view.Close();
    string arrival=Path.Combine(Path.GetDirectoryName(file),"arrived.jpg");
    OnArrival(arrival);OnArrival(arrival);receiveTimer.Stop();RefreshList(true);
    ShowIncoming();
    if(current.path!=arrival||shown.Count!=1||pending.Count!=0)throw new Exception("arrival count");
    ResetQuery();Populate();
   }
   File.WriteAllText(Path.Combine(root,"checks110"),"PASS catalog reload, labels, filter, pin, resize (48 stable text frames, scroll and hit areas), zoom, pan, annotation, previous/next, live refresh");
  }catch(Exception ex){File.WriteAllText(Path.Combine(root,"checks110"),ex.ToString());throw;}
 }
}



