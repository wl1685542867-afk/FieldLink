'use strict';
// Cache the app only. Photos and upload revisions live in the separate IndexedDB transaction.
const version='@VERSION@',prefix='fieldlink-shell-',name=prefix+version;
const paths=['/','/app.js?v='+version,'/crypto.js?v='+version,'/app.css?v='+version,
 '/icon.png','/huashi.png','/manifest.webmanifest'];
async function prepare(){
 const cache=await caches.open(name);
 // Consume each body before requesting another. Some engines limit concurrent installing-worker fetches.
 for(const path of paths){
  const response=await fetch(path,{cache:'no-store',redirect:'error'});
  if(!response.ok)throw Error('offline package unavailable');
  if(path==='/'&&!(await response.clone().text()).includes('data-version="'+version+'"'))throw Error('mixed versions');
  await cache.put(path,response);
 }
}
self.addEventListener('install',event=>event.waitUntil(prepare().catch(error=>{console.error('离线安装未完成',error);throw error})));
self.addEventListener('activate',event=>event.waitUntil((async()=>{
 for(const key of await caches.keys())if(key.startsWith(prefix)&&key!==name)await caches.delete(key);
 await self.clients.claim();
})()));
self.addEventListener('message',event=>{
 if(event.data==='activate'){event.waitUntil(self.skipWaiting());return}
 if(event.data!=='check')return;
 event.waitUntil((async()=>{
  let ready=false;
  try{
   const cache=await caches.open(name);
   const complete=async()=> (await Promise.all(paths.map(p=>cache.match(p)))).every(r=>r&&r.ok);
   ready=await complete();
   if(!ready){await prepare();ready=await complete()}
  }catch{}
  event.ports[0].postMessage({version,ready});
 })());
});
self.addEventListener('fetch',event=>{
 const req=event.request,u=new URL(req.url);
 if(req.method!=='GET'||u.origin!==self.location.origin)return;
 const key=u.pathname==='/'||u.pathname==='/index.html'?'/':u.pathname+u.search;
 if(!paths.includes(key))return;
 event.respondWith((async()=>{
  const cache=await caches.open(name);
  const saved=await cache.match(key);
  if(saved)return saved;
  const live=await fetch(req,{cache:'no-store'});
  if(live.ok)await cache.put(key,live.clone());
  return live;
 })());
});
