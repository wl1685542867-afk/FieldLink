using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Desk {
 ComboBox StampBox(Control parent,string label,int x,int y,int width,IEnumerable<string> options,bool edit){
  Caption(parent,new Label(),label,x,y,width,22,small).ForeColor=muted;
  var box=new ComboBox{FlatStyle=FlatStyle.Flat,BackColor=field,ForeColor=ForeColor,Font=Font,
   AccessibleName=label,DropDownStyle=edit?ComboBoxStyle.DropDown:ComboBoxStyle.DropDownList,
   MaxDropDownItems=10,IntegralHeight=true};
  box.SetBounds(x,y+26,width,30);parent.Controls.Add(box);
  box.Items.AddRange(options.Cast<object>().ToArray());
  return box;
 }
 DateTimePicker StampDay(Control parent,string label,string value,int x){
  Caption(parent,new Label(),label,x,260,248,22,small).ForeColor=muted;
  var date=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat=" yyyy-MM-dd",ShowCheckBox=true,
   CalendarMonthBackground=field,CalendarForeColor=ForeColor,AccessibleName=label};
  date.SetBounds(x,286,250,30);parent.Controls.Add(date);
  DateTime dt;
  if(DateTime.TryParse(value,out dt)&&dt>=date.MinDate&&dt<=date.MaxDate)date.Value=dt;
  else date.Checked=false;
  return date;
 }
 IEnumerable<string> StampOptions(int fieldIndex){
  return all.Where(f=>f.record!=null).SelectMany(f=>f.record.fields[fieldIndex]).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(t=>t);
 }
 void StampPanel(bool tagsFirst){
  using(var form=new Form{Text="水印筛选与自动标签",Font=Font,BackColor=side,ForeColor=ForeColor,ClientSize=new Size(570,495),
    StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false}){
   var filtersPage=new Panel{Left=22,Top=64,Width=526,Height=370};
   var tagsPage=new Panel{Bounds=filtersPage.Bounds};
   form.Controls.AddRange(new Control[]{filtersPage,tagsPage});
   var q=stampQuery;
   Caption(filtersPage,new Label(),"水印关键词",0,0,254,22,small).ForeColor=muted;
   var text=new SearchInput{Prompt="标题、备注或任意水印文字",Text=q.text,Font=Font,BackColor=field,ForeColor=ForeColor,AccessibleName="水印关键词",BorderStyle=BorderStyle.FixedSingle};
   text.SetBounds(0,26,250,30);filtersPage.Controls.Add(text);
   var presence=StampBox(filtersPage,"水印状态",274,0,250,new[]{"全部照片","有水印记录","无水印记录"},false);
   presence.SelectedIndex=q.presence;
   var area=StampBox(filtersPage,"所在区域",0,65,250,StampOptions(0),true);area.Text=q.area;
   var task=StampBox(filtersPage,"事项",274,65,250,StampOptions(1),true);task.Text=q.task;
   var template=StampBox(filtersPage,"水印模板",0,130,250,StampOptions(3),true);template.Text=q.template;
   var sheet=StampBox(filtersPage,"水印中的单据名称",274,130,250,StampOptions(4),true);sheet.Text=q.sheet;
   var modeBox=StampBox(filtersPage,"日期依据",0,195,524,new[]{"拍摄日期优先，缺少 EXIF 时用首个水印日期","仅拍摄日期（EXIF 原始拍摄时间）","仅水印日期（任意一条水印记录）"},false);
   modeBox.SelectedIndex=q.dateMode;
   var from=StampDay(filtersPage,"开始日期",q.from,0);
   var until=StampDay(filtersPage,"结束日期",q.until,274);
   Caption(filtersPage,new Label(),"可输入部分文字。勾选日期后按整天筛选，起止当天都包含在内。",0,320,524,42,small).ForeColor=muted;

   Caption(tagsPage,new Label(),"用以下字段的内容生成标签",0,0,524,26,bold);
   var fields=new List<CheckBox>();
   for(int i=0;i<stampFields.Length;i++){
    var cb=new CheckBox{Text=stampFields[i],Font=small,AutoSize=true,Checked=(library.stampMask&(1<<i))!=0,Left=i*105,Top=35};
    fields.Add(cb);tagsPage.Controls.Add(cb);
   }
   Caption(tagsPage,new Label(),"关键词规则",0,75,166,32,bold);
   var table=new DataGridView{Left=0,Top=115,Width=524,Height=171,Font=small,AutoGenerateColumns=false,
    BackgroundColor=field,GridColor=side,BorderStyle=BorderStyle.None,RowHeadersVisible=false,EnableHeadersVisualStyles=false,
    ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,ColumnHeadersHeight=29,
    AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,AllowUserToResizeRows=false,AllowUserToAddRows=false,
    MultiSelect=false,EditMode=DataGridViewEditMode.EditOnEnter,AccessibleName="水印关键词规则"};
   table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=hover,ForeColor=ForeColor,SelectionBackColor=hover,SelectionForeColor=ForeColor};
   table.DefaultCellStyle=new DataGridViewCellStyle{BackColor=field,ForeColor=ForeColor,SelectionBackColor=hover,SelectionForeColor=accent,Padding=new Padding(5,0,2,0)};
   table.RowTemplate.Height=28;
   table.Columns.Add("term","水印包含");table.Columns.Add("tags","添加标签（逗号分隔）");
   foreach(DataGridViewColumn col in table.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
   tagsPage.Controls.Add(table);
   foreach(var r in library.stampRules)table.Rows.Add(r.keyword,r.tags);
   if(table.Rows.Count==0)table.Rows.Add();
   ActionBtn(tagsPage,"＋ 添加规则",328,73,102,()=>{
    int i=table.Rows.Add();table.CurrentCell=table.Rows[i].Cells[0];table.Focus();table.BeginEdit(true);
   }).ForeColor=accent;
   ActionBtn(tagsPage,"移除规则",432,73,92,()=>{if(table.CurrentRow!=null)table.Rows.RemoveAt(table.CurrentRow.Index);});
   Caption(tagsPage,new Label(),"例如，水印包含「冷水机组」时添加「暖通，设备巡检」。\r\n规则应用于全库及新收到的照片，取消规则会保留手动标签。",0,291,524,68,small).ForeColor=muted;

   var reset=ActionBtn(form,"清除水印筛选",16,443,125,()=>{
    text.Clear();area.Text=task.Text=sheet.Text=template.Text="";
    presence.SelectedIndex=modeBox.SelectedIndex=0;from.Checked=until.Checked=false;
   });
   var statusLine=Caption(form,new Label(),"",145,443,205,34,small);statusLine.ForeColor=muted;
   Func<StampQuery> selection=()=>new StampQuery{text=text.Text.Trim(),area=area.Text.Trim(),task=task.Text.Trim(),template=template.Text.Trim(),
    sheet=sheet.Text.Trim(),presence=presence.SelectedIndex,dateMode=modeBox.SelectedIndex,
    from=from.Checked?Day(from.Value):"",until=until.Checked?Day(until.Value):""};
   Action<bool> switchPage=null;
   var tabFilter=ActionBtn(form,"水印筛选",22,16,115,()=>switchPage(false));
   var tabRules=ActionBtn(form,"自动标签",145,16,115,()=>switchPage(true));
   switchPage=tags=>{
    filtersPage.Visible=reset.Visible=!tags;tagsPage.Visible=tags;
    tabFilter.BackColor=tags?side:hover;tabFilter.ForeColor=tags?muted:accent;
    tabRules.BackColor=tags?hover:side;tabRules.ForeColor=tags?accent:muted;
    statusLine.Text=tags?"全库生效":"";
   };
   switchPage(tagsFirst);
   form.CancelButton=ActionBtn(form,"取消",353,443,82,form.Close);
   var apply=ActionBtn(form,"应用",444,443,104,()=>{
    var selected=selection();
    if(selected.until!=""&&String.CompareOrdinal(selected.from,selected.until)>0){
     switchPage(false);statusLine.Text="开始日期不能晚于结束日期";return;
    }
    table.EndEdit();
    var rules=new List<StampRule>();
    foreach(DataGridViewRow row in table.Rows){
     var key=Convert.ToString(row.Cells[0].Value).Trim();var labels=SplitTags(Convert.ToString(row.Cells[1].Value));
     if(key==""&&labels.Length==0)continue;
     if(key==""||labels.Length==0){
      switchPage(true);statusLine.Text="请补全关键词和标签";table.CurrentCell=row.Cells[key==""?0:1];return;
     }
     rules.Add(new StampRule{keyword=key,tags=string.Join("，",labels)});
    }
    int mask=0;for(int i=0;i<fields.Count;i++)if(fields[i].Checked)mask|=1<<i;
    bool changed=mask!=library.stampMask||Json().Serialize(rules)!=Json().Serialize(library.stampRules);
    if(changed){
     library.stampMask=mask;library.stampRules=rules;SaveTree();ApplyStampRules();
     if(tagFilter!=""&&!KnownTags().Contains(tagFilter,StringComparer.OrdinalIgnoreCase))tagFilter="";
    }
    stampQuery=selected;form.DialogResult=DialogResult.OK;
   });
   apply.BackColor=accent;apply.ForeColor=canvas;form.AcceptButton=apply;
   if(look==4||look==2)try{int dark=1;SetDark(form.Handle,20,ref dark,4);}catch{}
   bool waiting=indexing;
   using(var timer=new System.Windows.Forms.Timer{Interval=200}){
    Action update=()=>{
     if(waiting&&!indexing){
      int[] indexes={0,1,3,4};int j=0;
      foreach(var box in new[]{area,task,template,sheet}){
       string value=box.Text;box.Items.Clear();box.Items.AddRange(StampOptions(indexes[j++]).Cast<object>().ToArray());box.Text=value;
      }
      waiting=false;
     }
    };
    var count=Caption(form,new Label(),"",275,16,270,34,small);count.ForeColor=muted;count.TextAlign=ContentAlignment.MiddleRight;
    string previous=null;
    List<Entry> lastList=null;
    Action render=()=>{
     update();
     var query=selection();
     string key=Json().Serialize(query)+tagsPage.Visible+indexing;
     if(previous==key&&lastList==all)return;
     previous=key;lastList=all;
     string term=search.Text.Trim();
     count.Text=indexing?"正在读取照片水印…":tagsPage.Visible?"适用于现有及新增照片":"当前范围匹配  "+all.Count(f=>query.Match(f.record)&&MatchesScope(f,term))+" 张";
    };
    timer.Tick+=(o,e)=>render();form.Shown+=(o,e)=>{render();timer.Start();};
    if(form.ShowDialog(this)==DialogResult.OK)Populate();
   }
  }
 }
}
