const {webkit}=require("playwright"),assert=require("assert"),fs=require("fs"),path=require("path");
const jsqr=require("jsqr"),PNG=require("pngjs").PNG;
const root=process.argv[2],address="http://127.0.0.1:38682";
const qr=PNG.sync.read(fs.readFileSync(path.join(root,'qr.png'))),link=jsqr(qr.data,qr.width,qr.height);
assert(link&&link.data===address+'/#p=0123456789abcdef','QR decode');
const delay=n=>new Promise(done=>setTimeout(done,n));
(async()=>{
 const b=await webkit.launch();
 const context=await b.newContext({isMobile:true,hasTouch:true,viewport:{width:390,height:844},deviceScaleFactor:1,locale:'zh-CN'});
 const page=await context.newPage();page.setDefaultTimeout(6500);
 let errors=[];
 page.on('pageerror',e=>{console.log(e);errors.push(e)});
 page.on('response',r=>{if(!r.ok())console.log(r.status(),r.url())});
 page.on('console',m=>{if(m.type()==='error')console.log(m.text())});
 const click=k=>page.locator(k).click(),shot=tag=>page.screenshot({path:'vmtest/iphone-'+tag+'.png'});
 const syncDone=()=>page.waitForFunction(()=>!busy&&status.includes('已同步'));
 try{
  await page.goto(link.data);
  await syncDone();
  assert.equal(page.url(),address+'/');
  await shot('home');
  assert(await page.evaluate(async()=>{try{await request({op:'get'},'abcdef0123456789');return false}catch(e){return e.message.includes('不匹配')}}),'bad pair code');
  assert.equal((await fetch(address+'/hello',{method:'POST',headers:{Origin:'http://example.invalid','X-FieldLink':'1'},body:''})).status,400);
  // WebKit setOffline disables even in-memory Blob reads. Disconnect the actual PC endpoints only.
  await context.route('http://127.0.0.1:38682/**',route=>route.abort('internetdisconnected'));
  await click('#new');await page.fill('#name','四期 · 屋面');await page.fill('#note','冷站巡检');await click('#confirm');
  await page.waitForSelector('#camera');
  const chooser=page.waitForEvent('filechooser');await click('#camera');await (await chooser).setFiles({name:'site.jpg',mimeType:'image/jpeg',buffer:fs.readFileSync('vmtest/roof-base.jpg')});
  await page.waitForSelector('#canvas');
  await click('#stamp');await page.check('#wmon');await page.fill('#wmarea','A3 屋顶 & 西侧');await page.fill('#wmtask','冷水机组复核');
  await page.selectOption('#wmtype','3');await shot('watermark');await click('#confirm');
  async function mark(){
   const rect=await page.locator('#canvas').boundingBox();
   await page.mouse.move(rect.x+rect.width*.4,rect.y+rect.height*.3);await page.mouse.down();
   await page.mouse.move(rect.x+rect.width*.69,rect.y+rect.height*.46,{steps:7});await page.mouse.up();
  }
  await click('[data-tool="arrow"]');await mark();
  await click('#undo');await click('#redo');await click('[data-tool="text"]');await page.locator('#canvas').click({position:{x:95,y:53}});
  await page.fill('#label','机组复核');await click('#confirm');await shot('editor');
  await click('#save');await page.waitForSelector('.tile',{timeout:11000});await page.waitForFunction(()=>!busy);
  const note=await page.evaluate(()=>({p:photos[0],s:current,status}));
  assert(!note.p.sent&&note.p.rev);
  await context.unroute('http://127.0.0.1:38682/**');await page.evaluate(()=>window.dispatchEvent(new Event('online')));await syncDone();
  const folder=path.join(root,process.env.WEBTEST?'in':'新目录',note.s),jpg=path.join(folder,note.p.id+'.jpg');
  assert(fs.readFileSync(jpg).includes('区域  A3 屋顶 &amp; 西侧'),'embedded XMP');
  assert(fs.readFileSync(jpg+'.base').includes('冷水机组复核'));
  assert(fs.readFileSync(jpg+'.stamp','utf8').includes('华西工程'));
  const first=fs.readFileSync(jpg+'.rev','utf8');
  await page.reload();await syncDone();await shot('sheets');
  await click('.sheet');await click('.tile');await click('#edit');await page.waitForSelector('#canvas');
  await click('[data-tool="box"]');await mark();await click('#save');await page.waitForFunction(old=>!edit&&photos[0].rev!==old,first);await syncDone();
  await page.waitForFunction(()=>photos[0].sent===photos[0].rev);
  assert.notEqual(first,fs.readFileSync(jpg+'.rev','utf8'));
  assert.equal(fs.readdirSync(folder).filter(x=>x.endsWith('.jpg')).length,1);
  await click('#right');await page.fill('#name','屋面复核完成');await click('#confirm');await page.waitForFunction(()=>!busy&&sheets[0].title==='屋面复核完成'&&sheets[0].revision===sheets[0].sent);
  assert(fs.readFileSync(path.join(folder,'单据.txt'),'utf8').includes('屋面复核完成'));
  const outgoing='e'.repeat(32);fs.writeFileSync(path.join(root,'out',outgoing+'.json'),JSON.stringify({id:outgoing,ok:true,title:'下发单据',note:'工作要求',jpg:fs.readFileSync('vmtest/roof-base.jpg').toString('base64')}));
  await click('#back');await click('#right');await page.waitForFunction(()=>!busy&&sheets.length===2);
  assert(fs.existsSync(path.join(root,'out',outgoing+'.json.sent')));
  await shot('gallery');await click('#back');await shot('settings');await click('#update');await page.waitForFunction(()=>document.querySelector('#toast').textContent.includes('最新版本'));
  assert((await page.locator('#toast').innerText()).includes('最新版本'));
  await page.route('**/version',r=>r.fulfill({body:'8.90'}));
  await click('#update');await page.waitForSelector('dialog[open]');
  assert((await page.locator('#dialog').innerText()).includes('8.90'));
  await page.locator('#dialog [data-close]').click();
  assert(!errors.length);
  console.log("PASS WebKit, QR, encrypted session, capture input, offline queue, arrows/text, XMP/base, online resume, reload, replace, rename, PC inbox and version");
 }catch(e){
  console.log(await page.evaluate(()=>({saving:edit?.saving,photos:photos.length,dialog:document.querySelector('dialog').open}))); await shot('failure');console.error((await page.locator('body').innerText()).slice(0,450));throw e
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});