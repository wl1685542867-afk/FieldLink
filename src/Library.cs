using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;

partial class Desk {
 // Keep membership independent of the physical UUID used by the phone.
 public class Branch {
  public string parent="",alias="",description=null,glyph="",automatic="",password="";
  public bool closed,trashed,direct;
  public int sort;
 }
 public class SavedView {
  public string name,query,tag,folder;
  public StampQuery watermark;
  public int color,shape,stars,format,source,group;
 }
 public class LibraryData {
  public Dictionary<string,Branch> nodes=new Dictionary<string,Branch>();
  public Dictionary<string,string> photoFolders=new Dictionary<string,string>();
  public Dictionary<string,long> deletedPhotos=new Dictionary<string,long>();
  public Dictionary<string,int> ratings=new Dictionary<string,int>();
  public Dictionary<string,long> viewed=new Dictionary<string,long>();
  public List<SavedView> searches=new List<SavedView>();
  public int order,stampMask;
  public List<StampRule> stampRules=new List<StampRule>();
 }
 LibraryData library=new LibraryData();
 readonly HashSet<string> unlocked=new HashSet<string>();
 static string TreePath{get{return Path.Combine(root,"library.json");}}
 static readonly Branch emptyNode=new Branch();
 Branch Node(string id){
  Branch b;return !String.IsNullOrEmpty(id)&&library.nodes.TryGetValue(id,out b)?b:emptyNode;
 }
 Branch EditNode(string id){
  Valid(id);if(!library.nodes.ContainsKey(id))library.nodes[id]=new Branch();return library.nodes[id];
 }
 void LoadTree(){
  if(!File.Exists(TreePath))return;
  var data=Json().Deserialize<LibraryData>(File.ReadAllText(TreePath));
  if(data==null||data.nodes==null||data.nodes.Values.Any(v=>v==null))throw new IOException("目录记录无法读取，已保留原文件。");
  library=data;if(library.stampRules==null)library.stampRules=new List<StampRule>();
 }
 void SaveTree(){
  try{ReplaceFile(TreePath,Encoding.UTF8.GetBytes(Json().Serialize(library)));}
  catch{library=new LibraryData();LoadTree();throw;}
 }
 void Safe(Action a){try{a();}catch(Exception ex){MessageBox.Show(this,ex.Message,"随拍单",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 IEnumerable<string> Parents(string id){
  var seen=new HashSet<string>();
  while(!String.IsNullOrEmpty(id)&&seen.Add(id)){yield return id;id=Node(id).parent;}
 }
 bool Inside(string id,string parent){return Parents(id).Contains(parent);}
 bool Removed(string id){return Parents(id).Any(k=>Node(k).trashed);}
 bool Locked(string id){return Node(id).password!=""&&!unlocked.Contains(id);}
 bool Blocked(string id){return Parents(id).Any(Locked);}
 bool Available(string id){return !Removed(id)&&!Blocked(id);}
 bool Listed(string id){return !Removed(id)&&!Parents(id).Skip(1).Any(Locked);}
 string ParentOf(string id){string p=Node(id).parent;return sections.ContainsKey(p)?p:"";}
 string Breadcrumb(string id){return string.Join("  /  ",Parents(id).Where(sections.ContainsKey).Reverse().Select(k=>sections[k].title));}
 static string[] SplitTags(string s){
  return (s??"").Split(',','，','、',';','；','\n').Select(t=>t.Trim()).Where(t=>t.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 }
 LabelInfo PhotoInfo(Entry f,bool includeWatermark=true){
  var v=Info(PhotoKey(f));string[] extra;
  bool generated=includeWatermark&&f.record!=null&&f.record.generated.Length!=0;
  if((!inherited.TryGetValue(f.sheet,out extra)||extra.Length==0)&&!generated)return v;
  IEnumerable<string> tags=v.tags;if(extra!=null)tags=tags.Concat(extra);
  if(generated)tags=tags.Concat(f.record.generated);
  return new LabelInfo{pinned=v.pinned,color=v.color,tags=tags.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()};
 }
 Dictionary<string,string[]> inherited=new Dictionary<string,string[]>();
 Dictionary<string,List<Section>> children=new Dictionary<string,List<Section>>();
 void IndexTree(){
  inherited.Clear();
  children=sections.Values.Where(s=>Listed(s.key)).GroupBy(s=>ParentOf(s.key)).ToDictionary(g=>g.Key,g=>g.ToList());
  foreach(var s in sections.Values){
   var n=Node(s.key);
   s.depth=Parents(s.key).Count()-1;s.branch=children.ContainsKey(s.key);
   if(!String.IsNullOrWhiteSpace(n.alias))s.title=n.alias;
   if(n.description!=null)s.note=n.description;
   inherited[s.key]=Parents(s.key).SelectMany(k=>SplitTags(Node(k).automatic)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
   s.total=0;
  }
  foreach(var f in all){
   var s=sections[f.sheet];f.title=s.title;f.note=s.note;
   foreach(string id in Parents(f.sheet)){
    Section item;if(sections.TryGetValue(id,out item)&&(id==f.sheet||!Node(id).direct)){item.total++;if(f.time>item.latest)item.latest=f.time;}
   }
  }
 }
 IEnumerable<Section> TreeRows(){
  string q=folderSearch.Text.Trim();bool filtering=q!=""||groupMode>1;
  var matches=new HashSet<string>();
  if(filtering)foreach(var s in sections.Values.Where(s=>Listed(s.key)&&GroupMatch(s)&&(s.title+" "+string.Join(" ",Info(s.key).tags)).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0))
   foreach(string id in Parents(s.key))matches.Add(id);
  var stack=new Stack<string>();stack.Push("");var seen=new HashSet<string>();
  while(stack.Count>0){
   string id=stack.Pop();if(!seen.Add(id))continue;
   if(id!=""){
    if(filtering&&!matches.Contains(id))continue;
    yield return sections[id];
    if(Node(id).closed&&!filtering)continue;
   }
   List<Section> nodes;if(!children.TryGetValue(id,out nodes))continue;
   int sort=groupMode==1?1:id==""?library.order:Node(id).sort;
   var order=nodes.OrderByDescending(s=>Info(s.key).pinned);
   IEnumerable<Section> rows=sort==1?order.ThenBy(s=>s.title):sort==2?order.ThenByDescending(s=>s.title):
    sort==3?order.ThenByDescending(s=>s.total).ThenBy(s=>s.title):sort==4?order.ThenByDescending(s=>s.created):order.ThenByDescending(s=>s.latest).ThenBy(s=>s.title);
   foreach(var s in rows.Reverse())stack.Push(s.key);
  }
 }
 void OpenPath(string id){
  foreach(var p in Parents(id).Skip(1))if(Node(p).closed)EditNode(p).closed=false;
 }
 void GoFolder(string id){
  OpenPath(id);folderSearch.Clear();ResetQuery();scope=id;Reload();if(IsFolder)SelectPhoto(null);list.Focus();
 }
 void ChangeFolder(string id,Action<Branch> edit){
  edit(EditNode(id));SaveTree();Reload();
 }
 void MoveBranch(string id,string to){
  if(!sections.ContainsKey(id)||!Available(id)||to!=""&&(!sections.ContainsKey(to)||!Available(to)||Inside(to,id)))throw new IOException("无法移动到自身、子目录或受保护的目录。");
  EditNode(id).parent=to;OpenPath(id);SaveTree();GoFolder(id);
 }
 void Fold(string id,int range){
  var targets=sections.Keys.Where(k=>Listed(k)&&children.ContainsKey(k)&&(range==2||range==1&&ParentOf(id)==ParentOf(k)||k==id)).ToList();
  bool close=targets.Any(k=>!Node(k).closed);
  foreach(var k in targets)EditNode(k).closed=close;
  if(close&&targets.Any(k=>scope!=k&&Inside(scope,k)))scope=Parents(scope).Last(k=>targets.Contains(k));
  SaveTree();Populate();
 }
 void RecycleBranch(string id,bool delete){
  if(delete&&sections.Keys.Any(k=>Inside(k,id)&&!Removed(k)&&Blocked(k)))throw new IOException("请先解锁文件夹及其子文件夹。");
  EditNode(id).trashed=delete;
  if(!delete&&Removed(Node(id).parent))EditNode(id).parent="";
  if(delete)pending.RemoveWhere(p=>Inside(Membership(PhysicalKey(p)),id));
  SaveTree();GoFolder(delete?ParentOf(id):id);
 }
 static string MakePassword(string secret,byte[] salt){
  using(var k=new Rfc2898DeriveBytes(secret,salt,180000))return Convert.ToBase64String(salt)+"."+Convert.ToBase64String(k.GetBytes(32));
 }
 static bool PasswordValid(string secret,string saved){
  var candidate=MakePassword(secret,Convert.FromBase64String(saved.Split('.')[0]));
  if(saved.Length!=candidate.Length)return false;
  int diff=0;for(int i=0;i<saved.Length;i++)diff|=saved[i]^candidate[i];return diff==0;
 }
 bool VerifyPassword(string id){
  string p=Ask("解锁文件夹","输入此文件夹的访问密码","","",true);
  if(p==null)return false;
  if(!PasswordValid(p,Node(id).password))throw new IOException("密码不正确。");return true;
 }
 void Protect(string id,int action){
  if(action==0){
   if(!VerifyPassword(id))return;
   unlocked.Add(id);GoFolder(id);return;
  }
  if(action==1){unlocked.Remove(id);scope="";Reload();return;}
  if(Node(id).password!=""&&!VerifyPassword(id))return;
  string hash="";
  if(action==2){
   string p=Ask("设置访问密码","仅限制软件内查看，不加密磁盘文件。至少 4 位。","","",true);
   if(p==null)return;if(p.Length<4)throw new IOException("请使用至少 4 位密码。");
   string again=Ask("确认访问密码","请再次输入，遗忘后无法在软件内找回。","","",true);
   if(again==null)return;if(p!=again)throw new IOException("两次输入不同。");
   hash=MakePassword(p,RandomBytes(16));
  }
  EditNode(id).password=hash;SaveTree();unlocked.Remove(id);scope="";Reload();
 }
 static string NewId(){return Guid.NewGuid().ToString("N");}
 static string SafeName(string title){
  string clean=new string(title.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).Take(58).ToArray()).Trim(' ','.');
  if(clean==""||System.Text.RegularExpressions.Regex.IsMatch(clean,@"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))clean="_"+clean;
  return clean;
 }
 static string NewDirectory(string parent,string name){
  string target=Path.Combine(parent,SafeName(name)),path=target;
  for(int i=2;Directory.Exists(path)||File.Exists(path);i++)path=target+" ("+i+")";
  Directory.CreateDirectory(path);return path;
 }
 string NewLocal(string name,string parent,string note){
  if(parent!=""&&(!sections.ContainsKey(parent)||!Available(parent)))throw new IOException("目标文件夹不可用。");
  string id=NewId(),path=Path.Combine(inbox,id);
  Directory.CreateDirectory(path);
  File.WriteAllText(Path.Combine(path,"local.flag"),"1");
  File.WriteAllText(Path.Combine(path,"单据.txt"),name+"\r\n"+note,Encoding.UTF8);
  EditNode(id).parent=parent;OpenPath(id);SaveTree();return id;
 }
 IEnumerable<Section> Subtree(string id){
  if(!Available(id))throw new IOException("文件夹当前不可用。");
  var rows=sections.Values.Where(s=>Inside(s.key,id)&&!Removed(s.key)).OrderBy(s=>s.depth).ToArray();
  if(rows.Any(s=>Blocked(s.key)))throw new IOException("包含已锁定的文件夹，请解锁后再操作。");
  return rows;
 }
 static bool IsPhoto(string path){return new[]{".jpg",".jpeg",".png"}.Contains(Path.GetExtension(path).ToLowerInvariant());}
 public class Bundle {
  public string format;
  public List<BundleRow> rows=new List<BundleRow>();
 }
 public class BundleRow {
  public string id,parent,title,note,glyph,automatic;
  public LabelInfo label;
  public List<BundlePhoto> images=new List<BundlePhoto>();
 }
 public class BundlePhoto {
  [System.Web.Script.Serialization.ScriptIgnore] public string sourcePath;
  public string name;
  public int stars;
  public LabelInfo label;
 }
 Bundle Pack(string id){
  var bundle=new Bundle{format="FieldLink-1"};
  foreach(var s in Subtree(id)){
   var r=new BundleRow{id=s.key,parent=s.key==id?"":ParentOf(s.key),title=s.title,note=s.note,glyph=Node(s.key).glyph,automatic=Node(s.key).automatic,label=Info(s.key)};
   foreach(var f in all.Where(f=>f.sheet==s.key))r.images.Add(new BundlePhoto{sourcePath=f.path,name=NewId()+Path.GetExtension(f.path),label=PhotoInfo(f,false),stars=Rating(f)});
   bundle.rows.Add(r);
  }
  return bundle;
 }
 static void CopyPhoto(string src,string dest){
  File.Copy(src,dest);
  foreach(string ext in new[]{".base",".stamp",".star"})if(File.Exists(src+ext))File.Copy(src+ext,dest+ext);
 }
 string ExportFolder(string id,string target,int kind){
  var bundle=Pack(id);
  var output=NewDirectory(target,sections[id].title+(kind==2?".随拍单库":""));
  var paths=new Dictionary<string,string>();
  foreach(var r in bundle.rows){
   var path=kind==2?Directory.CreateDirectory(Path.Combine(output,r.id)).FullName:r.id==id?output:NewDirectory(paths[r.parent],r.title);
   paths[r.id]=path;int i=0;
   foreach(var im in r.images){
    string src=im.sourcePath;
    if(kind==2)CopyPhoto(src,Path.Combine(path,im.name));
    else Watermark.Export(src,kind==1&&File.Exists(src+".base")?src+".base":src,Path.Combine(path,SafeName(r.title)+"_"+(++i).ToString("D4")+Path.GetExtension(src)));
   }
  }
  if(kind==2)File.WriteAllText(Path.Combine(output,"随拍单库.json"),Json().Serialize(bundle),Encoding.UTF8);
  return output;
 }
 void CheckLabel(LabelInfo info){
  if(info==null||info.tags==null||info.tags.Any(t=>t==null)||info.color<0||info.color>=tones.Length)throw new InvalidDataException("资源库的标签无效。");
 }
 void AppendLibrary(string id,string manifest){
  string path=Path.GetDirectoryName(manifest);
  byte[] original=File.ReadAllBytes(manifest);
  var data=Json().Deserialize<Bundle>(File.ReadAllText(manifest));
  VerifyBundle(data);
  var extra=Pack(id);var keys=extra.rows.ToDictionary(r=>r.id,r=>NewId());
  if(data.rows.Count+extra.rows.Count>10000)throw new IOException("资源库已达到目录上限。");
  foreach(var row in extra.rows){
   row.id=keys[row.id];row.parent=row.parent==""?data.rows[0].id:keys[row.parent];
   string dir=Path.Combine(path,row.id);
   if(Directory.Exists(dir))throw new IOException("资源库中已有同名目录。");
   Directory.CreateDirectory(dir);
   foreach(var p in row.images)CopyPhoto(p.sourcePath,Path.Combine(dir,p.name));
   data.rows.Add(row);
  }
  if(!File.ReadAllBytes(manifest).SequenceEqual(original))throw new IOException("其他人修改了资源库，未替换目录索引。");
  string temp=manifest+"."+NewId()+".tmp";
  File.WriteAllText(temp,Json().Serialize(data),Encoding.UTF8);
  File.Replace(temp,manifest,manifest+".bak");
 }
 Dictionary<string,string> VerifyBundle(Bundle data){
  if(data==null||data.format!="FieldLink-1"||data.rows.Count==0||data.rows.Count>10000)throw new InvalidDataException("无法读取资源库。");
  var ids=new Dictionary<string,string>();
  foreach(var r in data.rows){
   if(Valid(r.id)!=r.id||ids.ContainsKey(r.id)||String.IsNullOrWhiteSpace(r.title)||r.title.IndexOfAny(new[]{'\r','\n'})>=0||r.note==null||r.automatic==null||r.glyph==null||
    (ids.Count==0?r.parent!="":!ids.ContainsKey(r.parent)))throw new InvalidDataException("资源库的目录无效。");
   CheckLabel(r.label);ids[r.id]=NewId();
   foreach(var im in r.images){
    CheckLabel(im.label);
    if(String.IsNullOrEmpty(im.name)||im.name!=Path.GetFileName(im.name)||im.name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||!IsPhoto(im.name)||im.stars<0||im.stars>5)throw new InvalidDataException("资源库的照片无效。");
   }
  }
  return ids;
 }
 string ImportBundle(Bundle data,string parent,string source){
  var ids=VerifyBundle(data);var copy=new Dictionary<string,LabelInfo>(labels);
  var staged=new List<string>();
  foreach(var r in data.rows){
   string key=ids[r.id],dir=Path.Combine(inbox,key);
   Directory.CreateDirectory(dir);staged.Add(dir);
   File.WriteAllText(Path.Combine(dir,"local.flag"),"1");
   File.WriteAllText(Path.Combine(dir,"info.pending"),r.title+(r.parent==""&&source==null?" - 副本":"")+"\r\n"+r.note,Encoding.UTF8);
   foreach(var im in r.images){
    var name=NewId()+Path.GetExtension(im.name);
    CopyPhoto(source==null?im.sourcePath:Path.Combine(source,r.id,im.name),Path.Combine(dir,name));
    if(!im.label.Empty())copy[key+"/"+name]=im.label;
    if(im.stars!=0)library.ratings[key+"/"+name]=im.stars;
   }
   if(!r.label.Empty()||r.label.pinned)copy[key]=r.label;
   var n=EditNode(key);n.parent=r.parent==""?parent:ids[r.parent];n.automatic=r.automatic;n.glyph=r.glyph;
  }
  string first=ids[data.rows[0].id];OpenPath(first);SaveLabels(copy);SaveTree();
  foreach(var dir in staged)File.Move(Path.Combine(dir,"info.pending"),Path.Combine(dir,"单据.txt"));
  return first;
 }
}
