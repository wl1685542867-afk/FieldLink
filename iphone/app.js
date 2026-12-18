'use strict';
const $=id=>document.getElementById(id), enc=new TextEncoder(), dec=new TextDecoder();
const version=document.documentElement.dataset.version, local=localStorage, rand=n=>crypto.getRandomValues(new Uint8Array(n));
const id=()=>Array.from(rand(16),v=>v.toString(16).padStart(2,'0')).join('');
const iconPaths={
 menu:'M3 6h18M3 12h18M3 18h18',back:'M20 12H4m7-7-7 7 7 7',right:'M9 5l7 7-7 7',plus:'M12 4v16M4 12h16',
 sync:'M20 10a8 8 0 0 0-14-4L3 9m0-5v5h5m-4 5a8 8 0 0 0 14 4l3-3m0 5v-5h-5',
 edit:'M4 16 16 4l4 4L8 20H4zm10-10 4 4',folder:'M3 5h7l2 3h9v12H3zM3 10h18',
 list:'M5 3h14v18H5zM9 8h6M9 12h6M9 16h4',trash:'M3 6h18M9 3h6M6 6l1 15h10l1-15M10 10v7m4-7v7',
 computer:'M3 4h18v13H3zM12 17v3M8 21h8',down:'M12 3v12m-5-5 5 5 5-5M4 16v4h16v-4',help:'M12 21a9 9 0 1 1 .01 0M9 9a3 3 0 1 1 4 3l-1 2m0 3h.01',
 camera:'M3 7h5l2-3h4l2 3h5v13H3zM16 13a4 4 0 1 1-8 0 4 4 0 1 1 8 0',
 image:'M3 4h18v16H3zM3 17l6-7 6 7 3-4 3 3M16 8h.1',pen:'M4 17 16 5l3 3L7 20H4zM2 22h18',high:'M3 19h16M5 16l3-5 8-8 5 5-8 8zM8 11l5 5',
 arrow:'M4 20 20 4M9 4h11v11',box:'M3 5h18v14H3z',circle:'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0',
 text:'M4 8V5h16v3m-8-3v15m-4 0h8',move:'M2 12h20M12 2v20M9 5l3-3 3 3M5 9l-3 3 3 3m14-6 3 3-3 3M9 19l3 3 3-3'
};
const icon=k=>'<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="'+iconPaths[k]+'"/></svg>';
const esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const two=v=>String(v).padStart(2,'0');
function date(t){let d=new Date(t);return d.getFullYear()+'-'+two(d.getMonth()+1)+'-'+two(d.getDate())}
function time(t){let d=new Date(t);return two(d.getHours())+':'+two(d.getMinutes())}
let db,sheets=[],photos=[],current='',trash=false,active=false,busy=false,auto=local.auto!=='off',status='',timer,edit=null,view='';
let key=local.pair||'';
function toast(s){clearTimeout(timer);$('toast').textContent=s;$('toast').hidden=false;timer=setTimeout(()=>$('toast').hidden=true,3200)}
function say(s){status=s;$('net').textContent=$('state').textContent=s}
function fail(e){console.error(e.message);toast(e.name==='QuotaExceededError'?'手机存储空间不足，请先导出照片':e.message||'操作未完成')}
const run=fn=>(...args)=>Promise.resolve().then(()=>fn(...args)).catch(fail);
function openDB(){
 return new Promise((ok,bad)=>{
  const r=indexedDB.open('FieldLink',1);
  r.onupgradeneeded=()=>{for(const s of ['sheets','photos','files'])r.result.createObjectStore(s,{keyPath:'id'})};
  r.onerror=()=>bad(new Error('无法打开本地存储，请在普通 Safari 窗口使用'));
  r.onsuccess=()=>{db=r.result;ok()};
 })
}
function tx(stores,write,fn){
 return new Promise((ok,bad)=>{
  const t=db.transaction(stores,write?'readwrite':'readonly');
  let result;try{result=fn(name=>t.objectStore(name))}catch(error){t.abort();bad(error);return}
  t.oncomplete=()=>ok(result?.result);t.onabort=()=>bad(t.error||new Error('本地保存未完成'));
 })
}
// Store buffers so a suspended WebKit blob loader cannot hold open a database transaction.
async function getFile(k){
 const file=await tx(['files'],false,s=>s('files').get(k));
 if(file){
  for(const part of ['jpg','base','source'])if(file[part] instanceof ArrayBuffer)file[part]=new Blob([file[part]],{type:'image/jpeg'});
  file.base??=file.jpg;
 }
 return file;
}
async function saveData(sheet,photo,file){
 if(file){
  file={...file};
  if(file.jpg===file.base)delete file.base;
  for(const part of ['jpg','base','source'])if(file[part] instanceof Blob)file[part]=await file[part].arrayBuffer();
 }
 await tx(['sheets','photos','files'],true,s=>{
  if(sheet)s('sheets').put(sheet);
  if(photo)s('photos').put(photo);
  if(file)s('files').put(file);
 });
 await refresh();
}
let epoch=0;
async function refresh(){
 const counter=++epoch;
 const [a,b]=await Promise.all(['sheets','photos'].map(k=>tx([k],false,s=>s(k).getAll())));
 if(counter!==epoch)return;
 sheets=a.sort((x,y)=>y.created-x.created);
 photos=b.sort((x,y)=>y.created-x.created);
 render();
}
const bySheet=k=>photos.filter(p=>p.sheet===k);
const sheetNow=()=>sheets.find(s=>s.id===current);
function dialog(title,html,bind){
 const d=$('dialog');if(d.open)d.close();
 d.innerHTML='<h2>'+esc(title)+'</h2>'+html;
 d.querySelectorAll('[data-close]').forEach(b=>b.onclick=()=>d.close());
 d.showModal();bind?.(d);
}
const end=name=>'<div class="line end"><button data-close>取消</button><button class="accent" id="confirm">'+name+'</button></div>';
function confirmBox(title,text,action){
 dialog(title,'<p>'+esc(text)+'</p>'+end('确定'),d=>{$('confirm').onclick=run(async()=>{d.close();await action()})});
}
function sheetForm(old){
 dialog(old?'编辑单据名称':'新建单据','<label>单据名称<input maxlength="120" id="name" placeholder="例如，四期屋面" value="'+esc(old?.title)+'"></label>'+
 (old?'':'<label>单据备注<textarea id="note" maxlength="4000" placeholder="选填"></textarea></label>')+end(old?'保存':'创建单据'),d=>{
  $('name').focus();
  $('confirm').onclick=run(async()=>{
   const title=$('name').value.trim();if(!title)return $('name').focus();
   $('confirm').disabled=true;
   const row=old?{...old,title,revision:id(),renamed:true}:{id:id(),title,note:$('note').value.trim(),created:Date.now(),revision:id()};
   d.close();current=row.id;await saveData(row);window.scrollTo(0,0);kick();
  });
 });
}
function drawer(on){$('drawer').hidden=$('shade').hidden=!on}
function navigate(k='',bin=false){drawer(false);current=k;trash=bin;render();window.scrollTo(0,0)}
function progress(s){
 const list=bySheet(s.id).filter(p=>!p.ref),done=list.filter(p=>p.sent===p.rev).length,n=list.length;
 const finished=done===n&&s.sent===s.revision;
 return '<div class="progress">'+(finished?'✓ 已同步':(auto?'待同步':'已暂停')+(n?'  '+done+' / '+n:''))+'</div>'+
 (finished||!n?'':'<div class="track"><i style="display:block;width:'+Math.floor(done/n*100)+'%"></i></div>');
}
function render(){
 const s=sheetNow(),el=$('content'),footer=$('actions'),list=s?bySheet(s.id):sheets.filter(x=>!!x.deleted===trash);
 $('title').textContent=s?s.title:trash?'回收站':'随拍单';
 $('back').innerHTML=icon(s||trash?'back':'menu');$('back').setAttribute('aria-label',s||trash?'返回':'菜单');
 $('back').onclick=()=>s||trash?navigate():drawer(true);
 $('right').innerHTML=icon(s?'edit':'sync');$('right').setAttribute('aria-label',s?'编辑单据':'立即同步');
 $('right').onclick=()=>s?sheetForm(s):synchronize(true);
 $('context').textContent=(s?date(s.created):date(Date.now())+'   星期'+'日一二三四五六'[new Date().getDay()])+'   ·   '+list.length+(s?' 张照片':' 条单据');
 footer.hidden=trash;
 let html='<div class="row"><h2>'+(s?'现场照片':trash?'最近删除':'全部单据')+'</h2><small>'+(s?'点按放大 · 长按管理':trash?'点按恢复':'向左滑动删除')+'</small></div>';
 if(!list.length)html+='<div class="empty"><div class="cover">'+icon(s?'camera':trash?'trash':'folder')+'</div><h2>'+(s?'记录现场':trash?'回收站为空':'创建第一条单据')+'</h2><p>'+(s?'拍照或从相册选取照片，添加标注和水印。':trash?'已删除的单据会保留在这台手机上。':'每条单据会同步为电脑照片库中的一个文件夹。')+'</p></div>';
 if(!s){
  el.innerHTML=html+list.map(x=>{
   const items=bySheet(x.id),cover=items[0];
   return '<div class="entry"><button class="danger">删除</button><button class="sheet"><span class="cover">'+(cover?'<img alt="" src="'+cover.thumb+'">':icon('folder'))+'</span><span class="info"><strong>'+esc(x.title)+'</strong><span class="meta">'+date(x.created)+' · '+items.length+' 张照片</span>'+(trash?'点按恢复':progress(x))+'</span>'+icon('right')+'</button></div>';
  }).join('');
  document.querySelectorAll('.entry').forEach((node,i)=>{
   let x=0,y=0,drag=false;const rec=list[i],btn=node.lastChild;
   btn.ontouchstart=e=>{x=e.touches[0].clientX;y=e.touches[0].clientY;drag=false};
   btn.ontouchend=e=>{const t=e.changedTouches[0];if(!trash&&Math.abs(t.clientY-y)<42&&Math.abs(t.clientX-x)>45){drag=true;node.classList.toggle('open',t.clientX<x)}};
   btn.onclick=()=>{if(drag){drag=false;return}if(node.classList.contains('open'))return node.classList.remove('open');
    if(trash)confirmBox('恢复单据',rec.title,async()=>{await saveData({...rec,deleted:false});kick()});else navigate(rec.id)};
   node.firstChild.onclick=()=>confirmBox('移入回收站','只移除本机单据，电脑已收到的照片会保留。',()=>saveData({...rec,deleted:true}));
  });
  footer.innerHTML='<button id="new" class="accent">'+icon('plus')+'新建单据</button>';$('new').onclick=()=>sheetForm();
 }else{
  el.innerHTML=html+(s.note?'<p class="note">'+esc(s.note)+'</p>':'')+progress(s)+'<div class="grid">'+list.map(p=>'<button class="tile"><img alt="现场照片" src="'+p.thumb+'"><b>'+(p.ref?'参考图':p.sent===p.rev?'✓':'待传')+'</b></button>').join('')+'</div>';
  document.querySelectorAll('.tile').forEach((b,i)=>bindTile(b,list[i]));
  footer.innerHTML='<button id="album">'+icon('image')+'相册</button><button id="camera" class="accent">'+icon('camera')+'拍照标注</button>';
  $('album').onclick=()=>$('pick').click();$('camera').onclick=()=>$('capture').click();
 }
}
function bindTile(b,p){
 let handle,hold=false,point;
 b.onpointerdown=e=>{hold=false;point=e;handle=setTimeout(()=>{hold=true;photoMenu(p)},530)};
 b.onpointerup=b.onpointercancel=()=>clearTimeout(handle);
 b.onpointermove=e=>{if(point&&Math.hypot(e.clientX-point.clientX,e.clientY-point.clientY)>10)clearTimeout(handle)};
 b.oncontextmenu=e=>{e.preventDefault();if(!hold){hold=true;clearTimeout(handle);photoMenu(p)}};
 b.onclick=run(()=>hold?null:preview(p.id));
}
function photoMenu(p){
 dialog('照片操作','<button class="menu" id="annotate">添加标注</button><button class="menu" id="duplicate">复制到本单据</button><button class="menu" id="export">保存到文件</button><button class="menu danger" id="remove">删除照片</button><button class="menu" data-close>取消</button>',d=>{
  $('annotate').onclick=run(()=>{d.close();return editExisting(p.id)});
  $('duplicate').onclick=run(async()=>{d.close();const k=id(),rev=id();await saveData(null,{...p,id:k,created:Date.now(),rev,sent:'',ref:false},{...await getFile(p.id),id:k,rev});kick()});
  $('export').onclick=run(()=>{d.close();return download(p.id)});
  $('remove').onclick=()=>confirmBox('删除照片','删除后无法从本机恢复，电脑已收到的照片仍会保留。',async()=>{
   await tx(['photos','files'],true,s=>{s('photos').delete(p.id);s('files').delete(p.id)});await refresh();
  });
 });
}

// Each exchange uses a one-use challenge. Only the encrypted payload leaves this page.
async function post(path,body){
 const controller=new AbortController(),limit=setTimeout(()=>controller.abort(),path==='/hello'?4200:45000);
 try{
  const r=await fetch(path,{method:'POST',headers:{'X-FieldLink':'1','Content-Type':'application/octet-stream'},body,signal:controller.signal,cache:'no-store'});
  if(!r.ok)throw new Error('电脑拒绝请求，请重新配对');
  return new Uint8Array(await r.arrayBuffer());
 }finally{clearTimeout(limit)}
}
async function request(req,secret){
 const {cbc,sha512,sha256,hmac,concatBytes:join,equalBytes}=wire;
 const keys=sha512(enc.encode('FieldLink-iPhone:'+secret)),aes=keys.slice(0,32);
 const mac=data=>hmac(sha256,keys.slice(32),data);
 const hello=await post('/hello',new Uint8Array(0)),nonce=hello.slice(0,32);
 if(hello.length!==64||!equalBytes(hello.slice(32),mac(nonce)))throw new Error('配对码不匹配，请重新配对');
 const iv=rand(16),data=join(nonce,iv,cbc(aes,iv).encrypt(enc.encode(JSON.stringify(req))));
 const r=await post('/sync',join(data,mac(data))),b=r.subarray(0,r.length-32);
 if(r.length<64||!equalBytes(r.slice(-32),mac(join(nonce,new Uint8Array([2]),b))))throw new Error('电脑响应校验失败');
 const result=JSON.parse(dec.decode(cbc(aes,b.slice(0,16)).decrypt(b.slice(16))));
 if(!result.ok)throw new Error('同步未完成');return result;
}
function b64(blob){
 return new Promise((resolve,reject)=>{const reader=new FileReader();reader.onload=()=>resolve(reader.result.split(',')[1]);reader.onerror=reject;reader.readAsDataURL(blob)});
}
async function ack(store,k,rev){
 await tx([store],true,ref=>{
  const table=ref(store),r=table.get(k);
  r.onsuccess=()=>{let row=r.result;if(row&&(row.rev||row.revision)===rev)table.put({...row,sent:rev})};
 });
 await refresh();
}
async function receive(row){
 if(!/^[a-f0-9]{32}$/.test(row.id))throw new Error('单据编号无效');
 if(sheets.some(x=>x.id===row.id))return;
 const sheet={id:row.id,title:row.title,note:row.note||'',created:Date.now(),revision:id()};
 if(!row.jpg)return saveData(sheet);
 const raw=atob(row.jpg),blob=new Blob([Uint8Array.from(raw,x=>x.charCodeAt(0))],{type:'image/jpeg'});
 const img=await decode(blob);
 const k=id();await saveData(sheet,{id:k,sheet:row.id,created:Date.now(),ref:true,thumb:await thumbnail(img)},{id:k,base:blob,jpg:blob,marks:[],stamp:'未开启'});
}
let pendingSync=false;
function kick(){if(!auto)return;if(busy)pendingSync=true;else synchronize(false)}
async function synchronize(manual){
 if(busy||!db||(!manual&&!auto))return;
 if(navigator.onLine===false&&!manual){say('离线 · 待传 '+pendingCount()+' 张');return}
 if(!key){say('尚未配对 · 已保存到本机');if(manual)pair();return}
 busy=true;const secret=key;
 const call=async req=>{if(key!==secret||!manual&&!auto)throw new Error('自动同步已暂停');return request(req,secret)};
 try{
  if(manual||!status)say('正在连接电脑…');
  for(let i=0;i<32;i++){
   const row=await call({op:'get'});if(!row.id)break;
   await receive(row);await call({op:'ack',id:row.id});
  }
  for(const sheet of sheets.filter(s=>!s.deleted&&s.sent!==s.revision)){
   const record={sheet:sheet.id,title:sheet.title,note:sheet.note};
   await call({op:'sheets',index:JSON.stringify([record])});
   if(sheet.sent||sheet.renamed)await call({op:'rename',sheet:sheet.id,title:sheet.title});
   await ack('sheets',sheet.id,sheet.revision);
  }
  const queue=photos.filter(p=>!p.ref&&p.sent!==p.rev);let n=0;
  for(let p of queue){
   const s=sheets.find(x=>x.id===p.sheet&&!x.deleted);
   if(!s||!photos.some(x=>x.id===p.id&&x.rev===p.rev))continue;
   say('正在上传照片  '+(++n)+' / '+queue.length);
   const file=await getFile(p.id);if(!file||file.rev!==p.rev)continue;
   const header={sheet:s.id,id:p.id,revision:p.rev};
   if(file.layer)await call({...header,op:'replaceBase',jpg:await b64(file.base)});
   await call({...header,op:'replace',title:s.title,note:s.note,stamp:file.stamp,jpg:await b64(file.jpg),...(file.layer?{withBase:'yes'}:{})});
   await ack('photos',p.id,p.rev);
  }
  if(pendingCount()){say('本机待传 '+pendingCount()+' 张');return}
  checkNewVersion();say('✓ 已同步  ·  '+time(Date.now()));if(manual)toast('同步完成');
 }catch(e){
  const s=e.name==='TypeError'||e.name==='AbortError'?'等待电脑 · 待传 '+pendingCount()+' 张':e.message;
  say(s);if(manual)toast(s);
 }finally{
  busy=false;if(pendingSync){pendingSync=false;setTimeout(kick,500)}
 }
}
function pair(){
 dialog('配对电脑','<p>在电脑端打开「手机配对 → iPhone」，输入专用码。请仅在可信 Wi-Fi 使用。</p><label>iPhone 专用码<input id="secret" autocapitalize="off" autocomplete="off" maxlength="20" placeholder="16 位字母和数字"></label><p>'+esc(location.host)+'</p>'+end('验证并配对'),d=>{
  $('confirm').onclick=run(async()=>{
   let value=$('secret').value.toLowerCase().replace(/\s/g,'');
   if(!/^[0-9a-f]{16}$/.test(value))return $('secret').setCustomValidity('请输入 16 位专用码'),$('secret').reportValidity();
   $('confirm').disabled=true;
   try{await request({op:'get'},value);key=local.pair=value;d.close();drawer(false);synchronize(true)}
   catch(e){$('secret').setCustomValidity('请检查网络和 iPhone 专用码');$('secret').reportValidity()}
   finally{if($('confirm'))$('confirm').disabled=false}
  });$('secret').oninput=()=>$('secret').setCustomValidity('');
 });
}
const secure=location.protocol==='https:';
let offlineReady=false,preparing=false;
function pendingCount(){
 const active=new Set(sheets.filter(s=>!s.deleted).map(s=>s.id));
 return photos.filter(p=>active.has(p.sheet)&&!p.ref&&p.rev!==p.sent).length;
}
function badge(text,ready=false){
 offlineReady=ready;
 $('offline').textContent=text;$('offline').classList.toggle('ready',ready);
}
function checkWorker(worker){
 return new Promise((ok,bad)=>{
  const ch=new MessageChannel();
  const timer=setTimeout(()=>{ch.port1.close();bad(Error('等待离线包超时'))},18000);
  ch.port1.onmessage=e=>{clearTimeout(timer);ch.port1.close();ok(e.data)};
  worker.postMessage('check',[ch.port2]);
 });
}
async function prepareOffline(){
 if(preparing)return;
 if(!secure)return badge('旧版 · 需联网');
 if(!('serviceWorker' in navigator)||!window.caches)return badge('离线不可用');
 preparing=true;
 try{
  if(!offlineReady)badge('准备离线…');
  const sw=navigator.serviceWorker;
  let registration=await sw.getRegistration('/');
  if(!registration?.active)registration=await sw.register('/sw.js',{scope:'/',updateViaCache:'none'});
  if(!sw.controller){
   await new Promise((resolve,reject)=>{
    const timeout=setTimeout(()=>{sw.removeEventListener('controllerchange',changed);reject(Error('离线安装未完成'))},18000);
    function changed(){if(sw.controller){clearTimeout(timeout);sw.removeEventListener('controllerchange',changed);resolve()}}
    sw.addEventListener('controllerchange',changed);changed();
   });
  }
  const report=await checkWorker(sw.controller);
  if(!report.ready)throw Error('缺少离线文件');
  badge('✓ 离线就绪',true);
  if(navigator.storage?.persist)navigator.storage.persist().catch(()=>{});
 }catch(e){badge('重试离线准备')}
 finally{preparing=false}
}
async function installUpdate(next){
 if(busy||edit)return toast('请先完成同步并保存标注');
 if(!secure)return location.replace('/?v='+encodeURIComponent(next));
 try{
  const sw=navigator.serviceWorker,reg=await sw.getRegistration('/');
  if(!reg){await prepareOffline();return toast('请再次检查更新')}
  toast('正在保存新版离线文件…');
  await reg.update();
  for(let i=0;i<180;i++){
   if(edit)return toast('请先保存标注');
   if(reg.waiting)reg.waiting.postMessage('activate');
   if(reg.active?.state==='activated'&&sw.controller&&reg.active===sw.controller&&!reg.installing&&!reg.waiting){
    const check=await checkWorker(sw.controller);
    if(check.ready&&check.version===next){
     if(edit||busy)return toast('新版已就绪，保存后重新打开');
     location.replace('/?v='+encodeURIComponent(next));return;
    }
   }
   await new Promise(ok=>setTimeout(ok,120));
  }
  throw Error();
 }catch{toast('暂未完成更新，请连接原电脑后重试')}
}
async function offlineInfo(){
 if(!secure)return dialog('开启离线版','<p>请先同步此处已有照片。在电脑端选择「手机配对 → iPhone」，按提示核对证书，用第二个二维码添加离线版到主屏幕。旧入口和离线版各自保存手机数据。</p><button class="menu" data-close>知道了</button>');
 const persisted=await navigator.storage?.persisted?.().catch(()=>false);
 dialog('离线检查','<p>'+esc(offlineReady?'启动文件完整，可在断开电脑后重新打开。':'尚未完成离线准备。请保持与电脑连接并重试。')+
  '<br><br>本机照片 '+photos.length+' 张 · 待传 '+pendingCount()+' 张<br>本机存储'+(persisted?'已获持久化许可':'由系统管理，请留足空间')+
  '<br><br>出发前从主屏幕打开，确认离线就绪。请勿删除图标或清空网站数据。回到原 Wi-Fi 后，保持应用在前台，照片会自动上传。</p><div class="line end"><button data-close>关闭</button><button id="recheck" class="accent">重新检查</button></div>',d=>{
   $('recheck').onclick=()=>{d.close();prepareOffline()};
  });
}
$('offline').onclick=run(offlineInfo);
let lastCheck=0,announced='';
function newer(v){
 if(!/^\d+\.\d+(\.\d+)?$/.test(v))return false;
 const a=v.split('.').map(Number),b=version.split('.').map(Number);
 for(let i=0;i<3;i++)if((a[i]||0)!==(b[i]||0))return (a[i]||0)>(b[i]||0);
 return false;
}
async function checkNewVersion(){
 if(edit||document.hidden||navigator.onLine===false||Date.now()-lastCheck<60000)return;
 lastCheck=Date.now();
 try{
  const response=await fetch('/version',{cache:'no-store'});if(!response.ok)return;
  const next=(await response.text()).trim();
  if(newer(next)&&!edit&&!document.hidden&&!$('dialog').open&&announced!==next){
   announced=next;
   confirmBox('发现新版本 '+next,'更新离线资源并保留本机照片和待传单据。现在更新吗？',()=>installUpdate(next));
  }
 }catch{}
}
async function update(){
 if(edit)return toast('请先保存照片');
 try{
  const r=await fetch('/version',{cache:'no-store'});if(!r.ok)throw Error();
  const next=(await r.text()).trim();
  if(!newer(next)&&next!==version)return toast('电脑版本较旧或无效，已保留当前版本');
  if(next===version){prepareOffline();return toast('已是电脑提供的最新版本 '+version)}
  if(!/^\d+\.\d+(\.\d+)?$/.test(next))throw Error();
  confirmBox('更新随拍单','电脑版本 '+next+'，更新后保留本机数据。',()=>installUpdate(next));
 }catch{toast('请连接电脑所在的 Wi-Fi 后检查更新')}
}
function help(){
 dialog('在 iPhone 上使用','<p>先完成电脑端的证书核对与离线版扫码。从 Safari 共享菜单添加到主屏幕，再从新图标启动一次，看到「离线就绪」后可断网重开。<br><br>点保存后照片和标注留在本机。回到同一 Wi-Fi 后打开应用将自动续传，锁屏或后台可能暂停。请勿删除图标、清除网站数据或使用无痕浏览。换电脑地址前请完成同步。<br><br>电脑升级后点「检查更新」。</p><button data-close class="menu">知道了</button>');
}
function imageData(blob){
 return new Promise((ok,bad)=>{let r=new FileReader();r.onload=()=>ok(r.result);r.onerror=()=>bad(new Error('读取照片失败'));r.readAsDataURL(blob)});
}
async function decode(blob){
 const data=await imageData(blob);
 return new Promise((ok,bad)=>{
  const img=new Image();
  img.onload=()=>ok(img);
  img.onerror=()=>bad(new Error('无法读取图片，请选择 JPEG 或系统支持的照片'));
  img.src=data;
 });
}
function jpeg(c,q=.9){return new Promise((ok,bad)=>c.toBlob(b=>b?ok(b):bad(new Error('图片处理失败，请关闭其他页面后再试')),'image/jpeg',q))}
function fit(img,max){
 const ratio=Math.min(1,max/Math.max(img.width,img.height)),c=document.createElement('canvas');
 c.width=Math.max(1,Math.round(img.width*ratio));c.height=Math.max(1,Math.round(img.height*ratio));
 const ctx=c.getContext('2d');ctx.fillStyle='white';ctx.fillRect(0,0,c.width,c.height);ctx.drawImage(img,0,0,c.width,c.height);return c;
}
async function thumbnail(img){const c=fit(img,260);try{return c.toDataURL('image/jpeg',.78)}finally{c.width=c.height=1}}
async function embed(blob,text){
 if(!text||text==='未开启')return blob;
 const xmlText=esc(text.replace(/[\0-\x08\x0b\x0c\x0e-\x1f\ufffe\uffff]/g,'')).replaceAll('&#39;','&apos;');
 const packet=enc.encode('http://ns.adobe.com/xap/1.0/\0<x:xmpmeta xmlns:x="adobe:ns:meta/"><rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#"><rdf:Description rdf:about="" xmlns:fl="urn:fieldlink:watermark:1.0" xmlns:dc="http://purl.org/dc/elements/1.1/"><fl:Watermark>'+xmlText+'</fl:Watermark><dc:description><rdf:Alt><rdf:li xml:lang="x-default">'+xmlText+'</rdf:li></rdf:Alt></dc:description></rdf:Description></rdf:RDF></x:xmpmeta>');
 if(packet.length>65533)throw new Error('水印文字过长');
 const head=new Uint8Array(await blob.slice(0,6).arrayBuffer()),pos=head[2]===255&&head[3]===224?4+256*head[4]+head[5]:2;
 return new Blob([blob.slice(0,pos),new Uint8Array([255,225,(packet.length+2)>>8,(packet.length+2)&255]),packet,blob.slice(pos)],{type:'image/jpeg'});
}
function swatch(control){const wrap=document.createElement('span');wrap.className='swatch';control.before(wrap);wrap.append(control);wrap.style.backgroundColor=control.value;control.addEventListener('input',()=>wrap.style.backgroundColor=control.value)}
swatch($('color'));
const canvas=$('canvas'),ctx=canvas.getContext('2d'),brand=new Image();brand.src='/huashi.png';
const templates=['工程记录','现场巡检','简约时间','华西工程'];
function stampFields(){
 const w=edit.wm,kind=templates[w.type],when=(w.date?date(edit.created):'')+(w.time?'  '+time(edit.created):'');
 let title=w.title||kind;
 const rows=[w.sheet?'单据  '+edit.sheet.title:'',w.area?'区域  '+w.area:'',w.task?'事项  '+w.task:'',w.note,when.trim()].filter(Boolean);
 if(w.type===2&&when.trim()){rows.pop();rows.unshift(title);title=when.trim()}
 return {title,rows,description:w.on?[kind+'  ·  '+title,...rows,'尺寸 '+w.scale+'%  ·  透明度 '+w.fade+'%','颜色 '+w.color.toUpperCase()].join('\n'):'未开启'};
}
function stampDraw(){
 const w=edit.wm;if(!w.on)return;
 const {title,rows}=stampFields(),logo=w.type===3,plain=w.type===2;
 ctx.save();ctx.font='bold 16px sans-serif';
 let width=Math.max(184,ctx.measureText(title).width+(logo?52:24)),lines=[];
 ctx.font='13px sans-serif';
 for(const row of rows){
  let line='';
  for(const ch of row){
   if(ch==='\n'||ctx.measureText(line+ch).width>250){lines.push(line);line=''}
   if(ch!=='\n')line+=ch;
  }
  if(line)lines.push(line);
 }
 for(let l of lines)width=Math.max(width,ctx.measureText(l).width+22);
 let height=42+lines.length*19;
 const scale=Math.min(Math.max(canvas.width,canvas.height)/560*w.scale/100,canvas.width*.96/width,canvas.height*.94/height);
 const x=Math.max(0,Math.min(w.x*canvas.width,canvas.width-scale*width)),y=Math.max(0,Math.min(w.y*canvas.height-scale*height,canvas.height-scale*height));
 ctx.translate(x,y);ctx.scale(scale,scale);ctx.globalAlpha=1-w.fade/100;
 if(!plain){
  ctx.fillStyle=logo?'#fafaf6':'#142925';ctx.fillRect(0,0,width,height);
  ctx.fillStyle=w.color;
  if(w.type===1)ctx.fillRect(0,0,4,height);else ctx.fillRect(0,0,width,32);
  if(logo){ctx.fillRect(0,height-2,width,2);if(brand.naturalWidth)ctx.drawImage(brand,10,4,15,24)}
 }else{ctx.shadowBlur=4;ctx.shadowColor='#000'}
 const rgb=[1,3,5].map(n=>parseInt(w.color.slice(n,n+2),16));
 ctx.fillStyle=plain?w.color:w.type!==1&&rgb[0]*.3+rgb[1]*.59+rgb[2]*.11>160?'#10221c':'white';
 ctx.font='bold 16px sans-serif';ctx.fillText(title,logo?34:10,22);
 ctx.fillStyle=logo?'#162b25':'white';ctx.font='13px sans-serif';
 lines.forEach((l,i)=>ctx.fillText(l,10,48+19*i));ctx.restore();
}
function stampSettings(){
 let w=edit.wm;
 const field=(k,label,n)=>'<label>'+label+'<input id="wm'+k+'" maxlength="'+n+'" value="'+esc(w[k])+'"></label>';
 const flag=(k,label)=>'<label class="row">'+label+'<input type="checkbox" role="switch" id="wm'+k+'" '+(w[k]?'checked':'')+'></label>';
 dialog('照片水印',flag('on','显示水印')+'<label>模板<select id="wmtype">'+templates.map((v,i)=>'<option value="'+i+'" '+(w.type===i?'selected':'')+'>'+v+'</option>').join('')+'</select></label>'+
 field('title','自定义标题',20)+field('area','所在区域',50)+field('task','事项',80)+field('note','备注',100)+
 '<div class="line">'+flag('date','日期')+flag('time','时间')+flag('sheet','单据')+'</div><label class="row">颜色<input id="wmcolor" type="color" value="'+w.color+'"></label>'+
 ['scale','fade'].map(k=>'<label><span>'+(k==='scale'?'尺寸':'透明度')+' <output id="'+k+'">'+w[k]+'%</output></span><input id="wm'+k+'" type="range" min="'+(k==='scale'?55:0)+'" max="'+(k==='scale'?200:95)+'" value="'+w[k]+'"></label>').join('')+
 '<p>时间取本次加入单据的时间。选择移动工具可拖动水印。</p>'+end('应用'),d=>{
  swatch($('wmcolor'));
  for(let k of ['scale','fade'])$('wm'+k).oninput=e=>$(k).textContent=e.target.value+'%';
  $('confirm').onclick=()=>{
   for(let k of ['on','date','time','sheet'])w[k]=$('wm'+k).checked;
   for(let k of ['type','scale','fade'])w[k]=Number($('wm'+k).value);
   for(let k of ['title','area','task','note','color'])w[k]=$('wm'+k).value.trim();
   const {area,task,...common}=w;
   local.wm=JSON.stringify(common);local['sheet.'+edit.sheet.id]=JSON.stringify({area,task});d.close();paint();
  };
 });
}
function draw(m){
 const p=m.points,[x,y]=p[0],[a,b]=p[p.length-1],r=m.width;
 ctx.save();ctx.strokeStyle=ctx.fillStyle=m.color;ctx.lineWidth=r;ctx.lineCap=ctx.lineJoin='round';ctx.beginPath();
 if(m.tool==='text'){
  ctx.font='bold '+Math.round(r*2.4+canvas.width/42)+'px sans-serif';ctx.textBaseline='top';
  ctx.shadowColor='#000';ctx.shadowBlur=r*.55;ctx.fillText(m.label,x,y,Math.max(1,canvas.width-x));ctx.restore();return;
 }
 if(m.tool==='box')ctx.rect(x,y,a-x,b-y);
 else if(m.tool==='circle')ctx.ellipse((a+x)/2,(b+y)/2,Math.abs(a-x)/2,Math.abs(b-y)/2,0,0,Math.PI*2);
 else if(m.tool==='arrow'){
  let angle=Math.atan2(b-y,a-x);ctx.moveTo(x,y);ctx.lineTo(a,b);
  for(let z of [-.52,.52]){ctx.moveTo(a,b);ctx.lineTo(a-Math.cos(angle+z)*r*5,b-Math.sin(angle+z)*r*5)}
 }else{
  if(m.tool==='high'){ctx.lineWidth=r*5;ctx.globalAlpha=.42}
  ctx.moveTo(x,y);for(let pt of p)ctx.lineTo(...pt);ctx.lineTo(a+.01,b);
 }
 ctx.stroke();ctx.restore();
}
function paint(clean=false){
 if(!edit)return;
 ctx.drawImage(edit.image,0,0,canvas.width,canvas.height);stampDraw();if(!clean)edit.marks.forEach(draw);
 $('undo').disabled=!edit.marks.length;$('redo').disabled=!edit.redo.length;$('stamp').textContent=edit.wm.on?'水印 · 开':'水印 · 关';
}
function resize(){
 if(!edit)return;
 let sc=Math.min($('stage').clientWidth/canvas.width,$('stage').clientHeight/canvas.height);
 canvas.style.width=Math.floor(canvas.width*sc)+'px';canvas.style.height=Math.floor(canvas.height*sc)+'px';
}
new ResizeObserver(resize).observe($('stage'));
let stroke=null,painting=false;
function point(e){let r=canvas.getBoundingClientRect();return [(e.clientX-r.x)*canvas.width/r.width,(e.clientY-r.y)*canvas.height/r.height]}
canvas.onpointerdown=e=>{
 if(!edit||edit.saving||stroke||!e.isPrimary)return;
 const pt=point(e),tool=edit.tool,width=Number($('size').value)*Math.max(canvas.width,canvas.height)/550;
 const mark={tool,width,color:$('color').value,points:[pt]};
 if(tool==='text'){
  dialog('文字标注','<input maxlength="100" id="label" placeholder="在点击位置添加文字">'+end('添加'),d=>{
   $('label').focus();$('confirm').onclick=()=>{mark.label=$('label').value.trim();if(!mark.label)return;edit.marks.push(mark);edit.redo=[];d.close();paint()};
  });return;
 }
 canvas.setPointerCapture(e.pointerId);stroke=mark;
 if(tool==='move'){if(!edit.wm.on){stroke=null;return toast('请先开启水印')}stroke.origin=[edit.wm.x,edit.wm.y]}
 else{edit.marks.push(mark);edit.redo=[];paint()}
};
canvas.onpointermove=e=>{
 if(!stroke||!e.isPrimary)return;
 let pt=point(e);
 if(stroke.tool==='move'){
  edit.wm.x=Math.min(1,Math.max(0,stroke.origin[0]+(pt[0]-stroke.points[0][0])/canvas.width));
  edit.wm.y=Math.min(1,Math.max(0,stroke.origin[1]+(pt[1]-stroke.points[0][1])/canvas.height));
 }else stroke.points.push(pt);
 if(!painting){painting=true;requestAnimationFrame(()=>{painting=false;if(!edit?.saving)paint()})}
};
canvas.onlostpointercapture=canvas.onpointerup=canvas.onpointercancel=()=>{stroke=null};
function choose(tool){
 edit.tool=tool;document.querySelectorAll('#brushes button').forEach(b=>b.classList.toggle('selected',b.dataset.tool===tool));
}
for(const [tool,label] of Object.entries({pen:'画笔',high:'荧光',arrow:'箭头',box:'矩形',circle:'椭圆',text:'文字',move:'移动'})){
 const b=document.createElement('button');b.dataset.tool=tool;b.innerHTML=icon(tool)+label;b.onclick=()=>choose(tool);$('brushes').append(b);
}
$('stamp').onclick=stampSettings;
$('undo').onclick=()=>{if(edit.marks.length)edit.redo.push(edit.marks.pop());paint()};
$('redo').onclick=()=>{if(edit.redo.length)edit.marks.push(edit.redo.pop());paint()};

async function openEdit(blob,old,file){
 const img=await decode(blob),s=sheetNow();if(!s)return;
 const image=fit(img,2400),k=old&&!old.ref?old.id:id();
 const wm=file?.wm||{on:false,type:3,title:'',area:'',task:'',note:'',sheet:true,date:true,time:true,color:'#007a37',scale:100,fade:15,x:.025,y:.96,...JSON.parse(local.wm||'{}'),...JSON.parse(local['sheet.'+s.id]||'{}')};
 edit={id:k,image,sheet:s,created:old?.created||Date.now(),marks:file?.marks||[],redo:[],wm,prior:file,source:file?.source||await jpeg(image,.95)};
 canvas.width=image.width;canvas.height=image.height;
 $('editor').hidden=false;document.body.style.overflow='hidden';choose('pen');resize();paint();
}
const editExisting=async k=>{const p=photos.find(x=>x.id===k),file=await getFile(k);if(p&&file)return openEdit(file.source||file.base,p,file)};
function closeEditor(){
 if(edit)edit.image.width=edit.image.height=1;
 stroke=edit=null;canvas.width=canvas.height=1;$('editor').hidden=true;document.body.style.overflow='';
}
$('cancelEdit').onclick=()=>{if(!edit.saving)confirmBox('退出标注','放弃本次未保存的修改？',closeEditor)};
$('save').onclick=run(async()=>{
 if(!edit||edit.saving)return;
 const e=edit;e.saving=true;$('editor').inert=true;
 try{
  const stamp=stampFields().description,layer=!!e.marks.length||!!e.prior?.layer;
  paint(true);let base=await embed(await jpeg(canvas),stamp);
  paint();let jpg=e.marks.length?await embed(await jpeg(canvas),stamp):base;
  if(jpg.size>14000000||base.size>14000000)throw Error('照片超过 14 MB，请换用较小图片');
  const rev=id(),thumb=await thumbnail(canvas);
  await saveData(null,{id:e.id,created:e.created,sheet:e.sheet.id,rev,sent:'',thumb},
    {id:e.id,rev,layer,source:e.source,base,jpg,wm:e.wm,stamp,marks:e.marks});
  closeEditor();toast('已保存到本机');kick();
 }finally{e.saving=false;$('editor').inert=false;if(edit)paint()}
});
for(let name of ['capture','pick'])$(name).onchange=run(async e=>{
 const file=e.target.files[0];e.target.value='';if(file)await openEdit(file);
});
let zoomURL='',scale=1,dx=0,dy=0,points=new Map(),touchStart=null;
function zoom(){const img=$('zoomed');img.style.transform='translate('+dx+'px,'+dy+'px) scale('+scale+')'}
function resetZoom(){scale=1;dx=dy=0;points.clear();touchStart=null;zoom()}
async function preview(k){
 view=k;const file=await getFile(k);if(view!==k||!file)return;
 const group=bySheet(current),i=group.findIndex(p=>p.id===k);
 zoomURL=await imageData(file.jpg);if(view!==k)return;
 $('zoomed').src=zoomURL;$('preview').hidden=false;document.body.style.overflow='hidden';resetZoom();
 $('page').textContent=(i+1)+' / '+group.length;$('prev').disabled=i===0;$('next').disabled=i===group.length-1;
}
function closePreview(){view='';$('preview').hidden=true;document.body.style.overflow='';$('zoomed').removeAttribute('src');zoomURL=''}
function step(dir){const group=bySheet(current),n=group.findIndex(p=>p.id===view)+dir;if(group[n])return preview(group[n].id)}
$('prev').onclick=run(()=>step(-1));$('next').onclick=run(()=>step(1));$('closePreview').onclick=closePreview;
$('edit').onclick=run(async()=>{const k=view;closePreview();await editExisting(k)});
async function download(k){
 const file=await getFile(k),u=URL.createObjectURL(file.jpg),a=document.createElement('a');
 a.download='随拍单-'+k+'.jpg';a.href=u;document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(u),60000);
}
$('saveAs').onclick=run(()=>download(view));
const zoomer=$('zoomer');
function span(){const [a,b]=[...points.values()];return Math.max(1,Math.hypot(a.clientX-b.clientX,a.clientY-b.clientY))}
zoomer.onpointerdown=e=>{
 zoomer.setPointerCapture(e.pointerId);points.set(e.pointerId,e);
 touchStart=points.size===1?e:null;
};
zoomer.onpointermove=e=>{
 const p=points.get(e.pointerId);if(!p)return;
 const distance=points.size===2?span():0;points.set(e.pointerId,e);
 if(distance){scale=Math.max(1,Math.min(6,scale*span()/distance));if(scale===1)dx=dy=0}
 else if(scale>1){dx+=e.clientX-p.clientX;dy+=e.clientY-p.clientY}
 zoom();
};
zoomer.onpointerup=e=>{
 points.delete(e.pointerId);
 if(touchStart&&scale===1&&Math.abs(e.clientX-touchStart.clientX)>65)step(e.clientX<touchStart.clientX?1:-1);
};
zoomer.onpointercancel=()=>resetZoom();
zoomer.ondblclick=()=>{if(scale===1){scale=2.5;zoom()}else resetZoom()};
$('shade').onclick=()=>drawer(false);
$('home').onclick=()=>navigate();$('bin').onclick=()=>navigate('',true);
$('sync').onclick=()=>{drawer(false);synchronize(true)};
$('auto').checked=auto;$('auto').onchange=e=>{auto=e.target.checked;local.auto=auto?'on':'off';render();if(auto)kick();else say('自动同步已暂停')};
$('pair').onclick=pair;$('help').onclick=help;$('update').onclick=update;
$('theme').onchange=e=>document.documentElement.dataset.theme=local.theme=e.target.value;
document.documentElement.dataset.theme=$('theme').value=local.theme||'jade';
$('version').textContent='v'+version;
for(const [k,symbol] of Object.entries({home:'list',bin:'trash',pair:'computer',sync:'sync',update:'down',help:'help'}))$(k).insertAdjacentHTML('afterbegin',icon(symbol));
let edge=null;
$('main').ontouchstart=e=>{edge=e.touches[0].clientX<22?e.touches[0]:null};
$('main').ontouchend=e=>{if(edge&&e.changedTouches[0].clientX-edge.clientX>70)drawer(true);edge=null};
async function start(){
 const supplied=new URLSearchParams(location.hash.slice(1)).get('p');
 if(supplied&&/^[\da-f]{16}$/.test(supplied)){
  history.replaceState(null,'',location.pathname+location.search);
  if(!key||key===supplied)key=local.pair=supplied;
  else confirmBox('更换配对码','待同步照片将发往新配对的电脑。请确认这台电脑属于你。',()=>{key=local.pair=supplied;kick()});
 }
 if(!secure&&local.updated&&local.updated!==version&&!location.search&&!supplied&&/^\d+\.\d+(\.\d+)?$/.test(local.updated)){location.replace('/?v='+local.updated);return}
 if(location.search==='?v='+version)local.updated=version;
 await openDB();await refresh();prepareOffline();
 checkNewVersion();
 if(!key)pair();else if(auto)kick();else say('自动同步已暂停');
 let ticks=0;
 setInterval(()=>{if(!document.hidden&&!busy&&(pendingCount()||sheets.some(s=>!s.deleted&&s.sent!==s.revision)||++ticks%3===0))kick()},10000);
 window.addEventListener('online',()=>{lastCheck=0;checkNewVersion();kick();if(!offlineReady)prepareOffline()});
 window.addEventListener('offline',()=>say('离线 · 待传 '+pendingCount()+' 张'));
 document.addEventListener('visibilitychange',()=>{if(!document.hidden){resize();kick();prepareOffline();checkNewVersion()}});
 window.addEventListener('pageshow',()=>{if(!active)active=true;else kick()});
}
start().catch(e=>{fail(e);say('未能打开本机数据，请检查 Safari 存储权限')});
