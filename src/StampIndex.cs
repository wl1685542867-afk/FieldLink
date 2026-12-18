using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Desk {
 static bool Includes(string text,string term){
  return String.IsNullOrWhiteSpace(term)||text.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
 }
 static string Day(DateTime date){return date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}
 static readonly string[] stampFields={"所在区域","事项","水印日期","水印模板","单据名称"};
 internal class StampRecord {
  public string raw="",captured="";
  public string[][] fields;
  public string[] generated=new string[0];
  public bool HasStamp{get{return raw.Length!=0;}}
  public string DateText{get{return captured!=""?captured:fields[2].FirstOrDefault()??"";}}
  public string SourceText(){
   if(captured!="")return "拍摄日期  "+captured+"  ·  EXIF";
   return DateText==""?"":"水印日期  "+DateText;
  }
  static readonly Regex row=new Regex(@"^(所在区域|区域|事项|单据名称|单据)(?:\s*[:：]\s*|\s+)(.+)$");
  static readonly Regex day=new Regex(@"^(?:(?:日期|拍摄日期|时间)[\s:：]+)?(\d{4}[-/.年]\d{1,2}[-/.月]\d{1,2})日?(?:\s+(?:星期[一二三四五六日天]|周[一二三四五六日天]|\d{1,2}:\d\d(?::\d\d)?))*$");
  static readonly string[] templates={"工程记录","现场巡检","简约时间","华西工程"};
  public static StampRecord Parse(string text,DateTime? taken){
   var result=new StampRecord{captured=taken.HasValue?Day(taken.Value):""};
   var values=stampFields.Select(x=>new List<string>()).ToArray();
   if(!String.IsNullOrWhiteSpace(text)&&text.Trim()!="未开启"){
    result.raw=text.Trim();
    foreach(string line in text.Split('\n')){
     string part=line.Trim();
     if(part.Length==0)continue;
     var field=row.Match(part);
     if(field.Success){
      string name=field.Groups[1].Value;
      values[name.EndsWith("区域")?0:name=="事项"?1:4].Add(field.Groups[2].Value.Trim());
      continue;
     }
     int sep=part.IndexOf('·');
     string title=sep<0?part:part.Substring(0,sep).Trim();
     if(templates.Contains(title)){
      values[3].Add(title);
      if(sep<0||title!="简约时间")continue;
      part=part.Substring(sep+1).Trim();
     }
     var date=day.Match(part);DateTime dt;
     if(date.Success&&DateTime.TryParseExact(date.Groups[1].Value.Replace('/','-').Replace('.','-').Replace('年','-').Replace('月','-'),
        "yyyy-M-d",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))values[2].Add(Day(dt));
    }
   }
   result.fields=values.Select(v=>v.Where(t=>t!="").Distinct(StringComparer.OrdinalIgnoreCase).ToArray()).ToArray();
   return result;
  }
  public static StampRecord Read(Entry file){
   DateTime? taken=null;string embedded=null;bool packet;
   try{
    using(var stream=new FileStream(file.path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
     embedded=Watermark.Read(stream,out packet,out taken);
   }catch(IOException){}catch(UnauthorizedAccessException){}
   return Parse(embedded??Watermark.Sidecar(file.path),taken);
  }
  public void Generate(int mask,List<StampRule> rules){
   var tags=new List<string>();
   if(HasStamp){
    for(int i=0;i<fields.Length;i++)if((mask&(1<<i))!=0)tags.AddRange(fields[i]);
    foreach(var r in rules)if(r!=null&&!String.IsNullOrWhiteSpace(r.keyword)&&Includes(raw,r.keyword))tags.AddRange(SplitTags(r.tags));
   }
   generated=tags.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
  }
 }
 public class StampRule {public string keyword="",tags="";}
 public class StampQuery {
  public string text="",area="",task="",sheet="",template="",from="",until="";
  public int presence,dateMode;
  public bool Active(){return presence!=0||text!=""||area!=""||task!=""||sheet!=""||template!=""||from!=""||until!="";}
  bool InRange(string value){
   return value!=""&&(from==""||String.CompareOrdinal(value,from)>=0)&&(until==""||String.CompareOrdinal(value,until)<=0);
  }
  static bool Field(string[] values,string term){return term==""||values.Any(v=>Includes(v,term));}
  internal bool Match(StampRecord r){
   if(!Active())return true;
   if(r==null||presence==1&&!r.HasStamp||presence==2&&r.HasStamp)return false;
   if(!Includes(r.raw,text)||!Field(r.fields[0],area)||!Field(r.fields[1],task)||!Field(r.fields[3],template)||!Field(r.fields[4],sheet))return false;
   if(from==""&&until=="")return true;
   if(dateMode==2)return r.fields[2].Any(InRange);
   return InRange(dateMode==1?r.captured:r.DateText);
  }
 }
 StampQuery stampQuery=new StampQuery();
 bool StampRulesOn{get{return library.stampMask!=0||library.stampRules.Count!=0;}}
 bool StampSearch(Entry f,string term){
  return f.record!=null&&(Includes(f.record.raw,term)||Includes(f.record.captured,term));
 }
 void ApplyStampRules(){
  foreach(var f in all)if(f.record!=null)f.record.Generate(library.stampMask,library.stampRules);
 }
 // Only the current, unlocked library participates. Reuse results across folder and label changes.
 bool indexing;
 readonly System.Windows.Forms.Timer stampTimer=new System.Windows.Forms.Timer{Interval=120};
 void InitStampIndex(){
  Shown+=(o,e)=>StartStampScan();
  stampTimer.Tick+=(o,e)=>{
   if(grid.Selecting||photoPopup||splitL.Capture||splitR.Capture||resizeTimer.Enabled||viewer!=null)return;
   stampTimer.Stop();
   if(StampRulesOn)RefreshList(false);
   else if(stampQuery.Active()||search.Text.Trim()!="")Filter();
   else {classify.Invalidate();if(current!=null&&!batchMode&&!awaitingPreview)UpdateStampSource(current);}
  };
  FormClosed+=(o,e)=>stampTimer.Dispose();
 }
 void StartStampScan(){
  if(indexing||!IsHandleCreated||IsDisposed||Disposing)return;
  var missing=all.Where(f=>f.record==null).ToArray();
  if(missing.Length==0)return;
  indexing=true;classify.Invalidate();
  Task.Run(()=>{
   var results=new Dictionary<string,StampRecord>(StringComparer.OrdinalIgnoreCase);
   foreach(var f in missing){
    if(IsDisposed||Disposing)return;
    try{results[f.stampKey]=StampRecord.Read(f);}catch(Exception){results[f.stampKey]=StampRecord.Parse(null,null);}
   }
   try{BeginInvoke((Action)(()=>{
    if(IsDisposed||Disposing)return;
    indexing=false;
    foreach(var f in all){
     StampRecord result;
     if(f.record==null&&results.TryGetValue(f.stampKey,out result)){
      f.record=result;result.Generate(library.stampMask,library.stampRules);
     }
    }
    StartStampScan();
    if(!indexing)stampTimer.Start();
    classify.Invalidate();
   }));}catch(InvalidOperationException){}
  });
 }
 void UpdateStampSource(Entry f){
  string value=f.record==null?"":f.record.SourceText();
  if(value!=""&&!memo.Text.StartsWith(value,StringComparison.Ordinal))memo.Text=value+"\r\n"+memo.Text;
  FitMemo();
 }
}
