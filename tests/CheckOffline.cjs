const assert=require('assert'),fs=require('fs'),path=require('path'),crypto=require('crypto'),https=require('https');
const {webkit,chromium}=require('playwright'),jsqr=require("jsqr"),PNG=require("pngjs").PNG;
const root=process.argv[2],url="https://127.0.0.1:38683",legacy="http://127.0.0.1:38682";
const qr=PNG.sync.read(fs.readFileSync(path.join(root,'secure-qr.png'))),link=jsqr(qr.data,qr.width,qr.height);
assert(link.data.startsWith(url+'/#p='));
const pause=ms=>new Promise(r=>setTimeout(r,ms));
async function verify(){
 const ca=new crypto.X509Certificate(Buffer.from(await (await fetch(legacy+'/fieldlink.cer')).arrayBuffer()));
 assert(ca.ca&&ca.verify(ca.publicKey));
 return new Promise((resolve,reject)=>{
  https.get(url+'/',{ca:ca.toString(),agent:false},r=>{
   const peer=new crypto.X509Certificate(r.socket.getPeerCertificate().raw);
   assert(r.socket.authorized&&peer.verify(ca.publicKey)&&!peer.ca);
   console.log('PASS trusted TLS chain, IP SAN and server EKU',peer.subject);
   r.resume();resolve(crypto.createHash('sha256').update(peer.publicKey.export({type:'spki',format:'der'})).digest('base64'));
  }).on('error',reject);
 });
}
async function network(state){
 const file=path.join(root,'network.request'),reply=path.join(root,'network.reply');
 fs.writeFileSync(file,state);
 for(let i=0;i<90;i++){
  if(fs.existsSync(reply)&&fs.readFileSync(reply,'utf8')===state)return;
  await pause(100);
 }
 throw Error('test PC '+state+' timeout');
}
async function run(browser,spki){
 const wk=browser===webkit,kind=wk?'webkit':'chrome';
 const options={headless:true,viewport:{width:390,height:844},isMobile:true,hasTouch:true,locale:'zh-CN'};
 if(wk)options.ignoreHTTPSErrors=true;
 else Object.assign(options,{executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe',
  args:['--ignore-certificate-errors-spki-list='+spki]});
 const launch=()=>browser.launchPersistentContext(path.join(root,'test-profile-'+kind),options);
 let context=await launch(),page;
 const open=async first=>{
  context.on('serviceworker',worker=>{worker.on('close',()=>console.log('SW stop'));});
  page=await context.newPage();
  page.setDefaultTimeout(9000);
  page.on('pageerror',err=>console.error('JS',err.message));
  page.on('console',msg=>{if(msg.type()==='error'||msg.type()==='warning')console.log(msg.text().slice(0,220))});
  await page.goto(first?link.data:url+'/',{waitUntil:'domcontentloaded',timeout:12500});
  await page.waitForFunction(()=>offlineReady,{},{timeout:22000});
 };
 const shot=n=>page.screenshot({path:'vmtest/offline-'+kind+'-'+n+'.png'});
 const click=s=>page.locator(s).click();
 try{
  await open(true);
  await page.waitForFunction(()=>!busy&&status.includes('已同步'));
  console.log('PASS',kind,'precache complete, paired');
  await context.close();
  await network('down');
  let pc=false;try{await fetch(legacy+'/version');pc=true}catch{}
  assert(!pc);
  context=await launch();await open(false);
  console.log('PASS',kind,'cold launch after browser process restart with both PC listeners stopped');
  await click('#new');await page.fill('#name','现场离线 · '+kind);await click('#confirm');
  const chooser=page.waitForEvent('filechooser');await click('#camera');
  await (await chooser).setFiles({name:'roof.jpg',mimeType:'image/jpeg',buffer:fs.readFileSync('vmtest/roof-base.jpg')});
  await click('#stamp');await page.check('#wmon');await page.fill('#wmarea','四期屋面');await page.fill('#wmtask','机组离线巡检');await click('#confirm');
  await click('[data-tool="text"]');await page.locator('#canvas').click({position:{x:82,y:40}});
  await page.fill('#label','离线巡检');await click('#confirm');await click('#save');
  await page.waitForFunction(()=>!edit&&pendingCount()===1&&!busy);
  const data=await page.evaluate(()=>({sheet:current,photo:photos[0].id,rev:photos[0].rev}));
  await click('#back');await shot('saved');
  await context.close();
  context=await launch();await open(false);
  await page.waitForFunction(()=>pendingCount()===1&&!busy);
  assert(await page.evaluate(async k=>{let file=await getFile(k);return file.marks[0].label==='离线巡检'&&file.jpg.size>10000&&file.stamp.includes('机组离线巡检')},data.photo));
  await click('.sheet');await click('.tile');await page.waitForSelector('#zoomed');await shot('preview');await click('#closePreview');
  console.log('PASS',kind,'photo, mark and queue preserved across second offline restart');
  await network('up');await verify();
  // Do not click Sync or dispatch an online event. Simulate returning to the LAN from cellular.
  await page.waitForFunction(()=>pendingCount()===0&&!busy&&status.includes('已同步'),null,{timeout:25000});
  const folder=path.join(root,process.env.WEBTEST?'in':'新目录',data.sheet),jpg=path.join(folder,data.photo+'.jpg');
  assert(fs.readFileSync(jpg).includes('机组离线巡检')&&fs.existsSync(jpg+'.base'));
  assert.equal(fs.readFileSync(jpg+'.rev','utf8'),data.rev);
  assert.equal(fs.readdirSync(folder).filter(x=>x.endsWith('.jpg')).length,1);
  await shot('synced');
  console.log('PASS',kind,'automatic resume after PC returns, matching revision and single JPEG');
 }catch(e){
   if(page&&!page.isClosed()){
    try{console.log(await page.evaluate(async()=>({state:document.body.innerText.slice(0,260),secure:isSecureContext,sw:!!navigator.serviceWorker,controller:!!navigator.serviceWorker?.controller,cache:await caches.keys(),entries:await Promise.all((await caches.keys()).map(async k=>(await(await caches.open(k)).keys()).map(r=>r.url))),reg:(await navigator.serviceWorker.getRegistrations()).map(r=>[r.active?.state,r.waiting?.state,r.installing?.state])})));await shot('fail')}catch{}
   }
   throw e;
 }finally{await context.close();await network('up')}
}
(async()=>{const hash=await verify();
 if(process.env.ENGINE!=='chrome')await run(webkit,hash);
 if(process.env.ENGINE!=='webkit')await run(chromium,hash);
})().catch(e=>{console.error(e);process.exitCode=1});