// Google: setting up, signing in, and the window for browsing Drive files, mail and photos.
let google={configured:false,connected:false,enabled:false};
function showGoogle(){if(typeof renderPane==='function')setTimeout(()=>renderPane(true));
  const s=$('gswitch'),on=google.connected&&google.enabled;s.setAttribute('aria-checked',on);$('google').classList.toggle('on',on);$('google').title=!google.connected?'Not connected yet':on?'Google is connected':'Google is switched off';
  s.title=!google.connected?'Set up the Google connection':on?'Switch the Google connection off':'Switch the Google connection on';
}
async function loadGoogle(){try{google=await call('/api/google')}catch{}showGoogle()}
$('gswitch').onclick=async()=>{if(!google.connected){$('menu').hidePopover();googleSetup();return}try{google=await call('/api/google/switch',{method:'POST',body:JSON.stringify({on:!google.enabled})})}catch(e){say(e.message)}showGoogle();if(current&&!busy)render()};
$('google').onclick=()=>google.connected?googleBrowser():googleSetup();

// ---------- setting up and signing in ----------
function googleSetup(){
  const d=dialog('panel'), body=el('div'), msg=el('p','note');msg.setAttribute('role','status');
  d.append(el('h2','','Google Drive, Gmail and Photos'),body,msg);
  const close=el('div','buttons');close.append(btn('x','Close','plain',()=>d.close()));d.append(close);
  const over=new AbortController();d.addEventListener('close',()=>over.abort());
  let setup=false;
  const post=async(path,data)=>{msg.textContent='';try{return await call(path,{method:'POST',body:typeof data==='string'?data:JSON.stringify(data||{})})}catch(e){msg.textContent=e.message}};
  const connect=async()=>{
    d.classList.add('wait');let bad='';
    try{await stream('/api/google/connect',{},e=>{if(e.type==='status')msg.textContent=e.value+'…'},over.signal)}catch(e){if(over.signal.aborted)return;bad=e.message}
    d.classList.remove('wait');await loadGoogle();
    if(google.connected&&!bad){d.close();googleBrowser();return}
    draw();msg.textContent=bad;
  };
  const draw=()=>{
    body.replaceChildren();msg.textContent='';
    if(setup||!google.configured){
      body.append(el('p','','Google only lets a program in that is registered. You do this once, for yourself, and it is free. After that you sign in on Google’s normal page, and the connection stays.'));
      const ol=el('ol','setup');
      [['Create a project. Type "Similaun" as the name and press Create.','Open step 1'],
       ['Switch on the four services Similaun+ uses: Drive, Photos Picker, Photos Library and Gmail. Make sure "Similaun" is selected at the top.','Open step 2'],
       ['Press "Get started". Name: Similaun. Choose your own email address. Audience: choose "Personal". Then press Create.','Open step 3'],
       ['Press "Create client". Type: Desktop app. Press Create, then "Download JSON".','Open step 4']
      ].forEach(([text,label],i)=>{const li=el('li');li.append(el('p','',text),btn('link',label,'plain',()=>post('/api/google/setup',{step:i})));ol.append(li)});
      const note=el('p','soft','If "Personal" is not offered in step 3, choose "External", and afterwards press "Publish app" on the Audience page. Otherwise Google ends the connection every seven days. ');
      note.append(btn('link','Open the Audience page','plain',()=>post('/api/google/setup',{step:4})));
      const pick=el('input');pick.type='file';pick.accept='.json';pick.hidden=true;
      const done=r=>{if(r){google=r;setup=false;draw();connect()}};
      pick.onchange=async()=>done(await post('/api/google/client',await pick.files[0].text()));
      const go=el('div','line');go.append(btn('check','I have downloaded the file, connect now','main',async()=>done(await post('/api/google/find'))),btn('upload','Choose the file myself','plain',()=>pick.click()),pick);
      body.append(ol,note,go);
    }else{
      const row=el('div','line');row.append(btn('link','Sign in with Google','main',connect),btn('list','Show the setup steps','plain',()=>{setup=true;draw()}));
      body.append(el('p','','Google’s normal sign-in page opens in your browser. Similaun+ never sees your password. Tick all the boxes there, so Similaun+ can:'));
      const ul=el('ul');for(const t of ['read the files in your Google Drive','create new documents there','read, star, archive and delete your mail, and save drafts (Similaun+ cannot send mail)','read the photos you pick','add pictures to Google Photos'])ul.append(el('li','',t));
      body.append(ul,row);
    }
  };
  draw();d.showModal();
}

// ---------- the browser window ----------
const TYPES=[['','All types'],['docs','Documents'],['sheets','Spreadsheets'],['slides','Presentations'],['pdf','PDF'],['images','Pictures']];
const PLACES=[['root','My Drive','folder'],['recent','Recent','clock'],['shared','Shared with me','user'],['starred','Starred','star']];
const isFolder=f=>f.mime==='application/vnd.google-apps.folder';
const fileIcon=m=>/folder$/.test(m)?'folder':/spreadsheet|csv/.test(m)?'sheet':/presentation/.test(m)?'slides':/^image|drawing/.test(m)?'image':/pdf/.test(m)?'pdf':'doc';
const fileKind=m=>({folder:'Folder',sheet:'Spreadsheet',slides:'Presentation',image:'Picture',pdf:'PDF'})[fileIcon(m)]||(/document|word|text|rtf/.test(m)?'Document':/^video/.test(m)?'Film':/^audio/.test(m)?'Sound':'File');
const day=s=>s?new Date(s).toLocaleDateString():'';
const sized=n=>!n?'':n<1048576?Math.max(1,Math.round(n/1024))+' KB':(n/1048576).toFixed(1)+' MB';
const where={tab:'drive',place:'root',path:[],sort:'name'}; // stays where you were until Similaun+ is closed

function googleBrowser(){
  const d=dialog('browser'), over=new AbortController(), urls=new Map(), chosen=new Map();
  d.setAttribute('aria-label','Google Drive, Gmail and Photos');
  let items=[], next='', turn=0, loading=null, words='', kind='', focus=null, working=false;

  // --- frame
  const tabs=el('div','tabs'), account=el('div','account'), bar=el('div','bar'), crumbs=el('div','crumbs'), shelf=el('div','shelf'), peek=el('div','peek'), msg=el('p','what'), acts=el('div','acts');
  msg.setAttribute('role','status');shelf.tabIndex=-1;
  const top=el('header'),middle=el('div','middle'),foot=el('div','foot');
  top.append(tabs,account,Object.assign(btn('x','','round',()=>d.close()),{title:'Close'}));top.lastChild.setAttribute('aria-label','Close');
  middle.append(shelf,peek);foot.append(msg,acts);d.append(top,bar,crumbs,middle,foot);
  d.addEventListener('close',()=>{over.abort();loading&&loading.abort();for(const u of urls.values())URL.revokeObjectURL(u)});
  const tell=(t,bad)=>{msg.textContent=t||'';msg.classList.toggle('bad',!!bad)};
  const lock=on=>{working=on;d.classList.toggle('working',on);footer()};

  // --- pictures are loaded when they come into view
  const picture=async(img,path)=>{
    try{
      if(!urls.has(path)){const r=await api(path,{signal:over.signal});if(!r.ok)throw 0;urls.set(path,URL.createObjectURL(await r.blob()))}
      img.onload=()=>img.parentNode&&img.parentNode.classList.add('has');img.src=urls.get(path);
    }catch{img.remove()}
  };
  const seen=new IntersectionObserver(es=>{for(const e of es)if(e.isIntersecting){seen.unobserve(e.target);picture(e.target,e.target.dataset.path)}},{root:shelf,rootMargin:'200px'});
  const small=f=>f.photo?'/api/photos/file?small=1&id='+f.id:f.thumb?'/api/google/thumb?id='+f.id:'';
  const large=f=>f.photo?'/api/photos/file?id='+f.id:f.thumb?'/api/google/thumb?big=1&id='+f.id:'';

  function tile(f){
    const b=el('button','tile'),pic=el('span','pic'),sign=icon(el('span','sign'),fileIcon(f.mime));b.type='button';b.title=f.name;
    pic.append(sign);if(small(f)){const i=el('img');i.alt='';i.dataset.path=small(f);pic.append(i);seen.observe(i)}
    b.append(pic,el('b','',f.name),el('span','when',day(f.modified)));
    if(isFolder(f)){b.classList.add('folder');b.onclick=()=>{if(working)return;where.path.push({id:f.id,name:f.name});words='';draw()}}
    else pickable(b,f);
    return b;
  }
  function pickable(b,f){
      b.setAttribute('aria-pressed',chosen.has(f.id));
      b.onclick=()=>{if(working)return;if(chosen.has(f.id))chosen.delete(f.id);else chosen.set(f.id,f);
        b.setAttribute('aria-pressed',chosen.has(f.id));focus=chosen.has(f.id)?f:[...chosen.values()].at(-1)||null;tell('');look();footer()};
    return b;
  }
  function look(){
    peek.replaceChildren();peek.hidden=!focus;if(!focus)return;
    const f=focus,pic=btn(fileIcon(f.mime),'','frame',()=>large(f)&&zoom(f));pic.title=large(f)?'Enlarge':'';pic.setAttribute('aria-label','Enlarge '+f.name);pic.disabled=!large(f);
    if(large(f)){const i=el('img');i.alt='';pic.append(i);picture(i,f.photo?small(f):large(f))}
    peek.append(pic,el('b','',f.name),el('p','soft',[f.photo?'Photo':fileKind(f.mime),day(f.modified),sized(+f.size)].filter(Boolean).join(' · ')));
  }
  function zoom(f){const z=dialog('zoom'),i=el('img');i.alt=f.name;z.append(i);picture(i,large(f));z.onclick=()=>z.close();z.showModal()}

  // --- what to do with the selection
  async function each(verb,fn){
    const list=[...chosen.values()],failed=[];let n=0;lock(true);
    for(const f of list){if(over.signal.aborted)return null;tell(verb+' '+(list.length>1?(++n)+' of '+list.length+': ':'')+f.name+'…');
      try{await fn(f);chosen.delete(f.id)}catch(e){if(over.signal.aborted)return null;failed.push(f.name+': '+e.message.replace(/\.$/,''))}}
    lock(false);for(const t of shelf.querySelectorAll('[aria-pressed=true]'))t.setAttribute('aria-pressed','false');
    [...shelf.querySelectorAll('.tile')].forEach((t,i)=>{if(items[i]&&chosen.has(items[i].id))t.setAttribute('aria-pressed','true')});
    focus=[...chosen.values()].at(-1)||null;look();footer();
    return {done:list.length-failed.length,failed};
  }
  const add=async()=>{
    const before=pending.length;
    const r=await each('Reading',async f=>{
      if(f.photo)pending.push(await call('/api/photos/read?id='+f.id,{method:'POST'}));
      else await stream('/api/google/read',{id:f.id,name:f.name,mime:f.mime},e=>{if(e.type==='file')pending.push(e.value)},over.signal);
    });
    renderFiles();if(!r)return;
    if(!r.failed.length){d.close();say((r.done===1?'"'+pending[before].name+'" was':r.done+' files were')+' added to your message.');$('input').focus()}
    else tell((r.done?r.done+' added to your message. ':'')+'Not added: '+r.failed.join('; ')+'.',true);
  };
  const download=async()=>{
    const r=await each('Downloading',async f=>{
      const r=f.photo?await api('/api/photos/file?id='+f.id):await api('/api/google/download',{method:'POST',body:JSON.stringify({id:f.id,name:f.name,mime:f.mime})});
      if(!r.ok)throw new Error('it could not be downloaded');
      if((r.headers.get('content-type')||'').startsWith('application/json'))throw new Error((await r.json()).error);
      await saveBlob(r,f.photo?f.name.replace(/\.[^.]+$/,'')+({'image/png':'.png','image/gif':'.gif','image/webp':'.webp'}[r.headers.get('content-type')]||'.jpg'):decodeURIComponent(r.headers.get('X-File')));
    });
    if(r)tell((r.done?r.done+(r.done===1?' file was':' files were')+' saved to Downloads. ':'')+(r.failed.length?'Not saved: '+r.failed.join('; ')+'.':''),r.failed.length);
  };
  const remove=async()=>{const r=await each('Removing',f=>call('/api/photos?id='+f.id,{method:'DELETE'}));if(r){await draw();tell(r.done+(r.done===1?' photo was removed from Similaun+. It is':' photos were removed from Similaun+. They are')+' still in Google Photos.')}};
  function footer(){
    acts.replaceChildren();if(where.tab==='mail')return gmail.footer(acts);const n=chosen.size;if(!n||working)return;
    acts.append(el('span','soft',n+' selected'),btn('x','Clear','plain',()=>{chosen.clear();focus=null;for(const t of shelf.querySelectorAll('[aria-pressed]'))t.setAttribute('aria-pressed','false');look();footer()}));
    if(where.tab==='photos')acts.append(btn('trash','Remove from Similaun+','plain',remove));
    acts.append(btn('download','Download','plain',download));
    acts.append(btn('plus','Add to my message','main',add));
  }

  // --- head: tabs and connection
  // The three tabs can be dragged into any order, which is remembered.
  const TABS={drive:['Drive','cloud'],mail:['Gmail','mail'],photos:['Photos','image']};
  const tabOrder=()=>{const o=(localStorage.googleTabs||'').split(',').filter(k=>TABS[k]);for(const k in TABS)if(!o.includes(k))o.push(k);return o};
  const keep=()=>{localStorage.googleTabs=[...tabs.children].map(b=>b.dataset.tab).join(',')};
  function grab(b){
    b.onpointerdown=e=>{
      if(e.button)return;let x0=e.clientX,on=false;b.setPointerCapture(e.pointerId);
      const move=m=>{
        if(!on&&Math.abs(m.clientX-x0)<6)return;on=true;b.classList.add('moving');
        const left=b.offsetLeft,mid=b.getBoundingClientRect().left+b.offsetWidth/2+(m.clientX-x0-(parseFloat(b.dataset.dx)||0));
        const next=[...tabs.children].filter(o=>o!==b).find(o=>{const r=o.getBoundingClientRect();return mid<r.left+r.width/2});
        if(next!==b.nextElementSibling&&!(next==null&&b===tabs.lastElementChild)){tabs.insertBefore(b,next||null);x0+=b.offsetLeft-left}
        b.dataset.dx=m.clientX-x0;b.style.transform='translateX('+(m.clientX-x0)+'px)'};
      b.onpointermove=move;b.onpointerup=move; // the last position counts too, even after a fast drag
      b.onlostpointercapture=()=>{b.onpointermove=null;if(!on)return;b.moved=true;setTimeout(()=>b.moved=false,300);b.classList.remove('moving');b.style.transform='';delete b.dataset.dx;keep()}};
    b.onkeydown=e=>{const s={ArrowLeft:-1,ArrowRight:1}[e.key];if(!s||!(e.altKey||e.ctrlKey))return;e.preventDefault();
      if(s<0&&b.previousElementSibling)tabs.insertBefore(b,b.previousElementSibling);else if(s>0&&b.nextElementSibling)tabs.insertBefore(b.nextElementSibling,b);keep();b.focus()}}
  function head(){
    const off=!google.connected||!google.enabled;tabs.classList.toggle('off',off);
    tabs.replaceChildren(...tabOrder().map(k=>{const [t,i]=TABS[k],b=btn(i,t,'',()=>{if(b.moved){b.moved=false;return}if(working||where.tab===k)return;if(where.tab==='mail')gmail.leave();where.tab=k;words='';draw()});
      b.dataset.tab=k;b.setAttribute('aria-pressed',where.tab===k);b.title=(off?'Google is switched off. ':'')+'Drag to change the order (or Alt + arrow keys)';grab(b);return b}));
    account.replaceChildren(el('span','soft',(google.account||'Connected')+(google.enabled?'':' (switched off)')),
      btn('power',google.enabled?'Switch off':'Switch on',google.enabled?'plain':'main',async()=>{await $('gswitch').onclick();draw()}),
      btn('unlink','Disconnect','plain',async()=>{lock(true);try{await stream('/api/google/disconnect',{},null,over.signal)}catch(e){say(e.message)}await loadGoogle();d.close()}));
  }
  const empty=(sign,title,text,...buttons)=>{const e=el('div','empty'),r=el('div','line');r.append(...buttons);e.append(icon(el('span','sign'),sign),el('b','',title),el('p','soft',text),r);shelf.replaceChildren(e)};

  // --- Drive
  async function load(more){
    const me=++turn;loading&&loading.abort();loading=new AbortController();
    if(!more){items=[];next='';shelf.replaceChildren(el('p','soft status','Loading'))}
    const folder=where.path.at(-1);let got=null;
    try{await stream('/api/google/list',{q:words,kind,page:more||'',place:folder?folder.id:where.place,sort:where.sort},e=>{if(e.type==='docs')got=e.value},loading.signal)}
    catch(e){if(me!==turn||over.signal.aborted)return;if(more){tell(e.message,true);return}await loadGoogle();if(!google.connected){d.close();googleSetup();say(e.message);return}empty('cloud','Google did not answer',e.message,btn('search','Try again','plain',()=>load()));return}
    if(me!==turn||!got)return;
    items.push(...got.files);next=got.next||'';
    if(!items.length&&!next)return empty(words?'search':'folder',words?'Nothing found':'This folder is empty',words?'Try other words, or choose "All types".':kind?'There are no files of this type here.':'');
    const grid=more?shelf.querySelector('.tiles'):el('div','tiles');if(!more)shelf.replaceChildren(grid);else shelf.querySelector('.more')?.remove();
    grid.append(...got.files.map(tile));
    if(next){const m=btn('plus','Show more','plain more',()=>{m.disabled=true;load(next)});shelf.append(m)}
  }
  function drive(){
    const search=el('form','search'),q=el('input'),type=el('select'),sort=el('select');
    q.type='search';q.placeholder='Search all of Drive, by name or content';q.value=words;q.setAttribute('aria-label',q.placeholder);
    search.append(q,Object.assign(icon(el('button','plain',''),'search'),{type:'submit',title:'Search'}));search.onsubmit=e=>{e.preventDefault();words=q.value.trim();if(words)where.path=[];draw()};
    q.addEventListener('input',()=>{if(!q.value&&words){words='';draw()}});
    type.setAttribute('aria-label','Type of file');for(const [v,t] of TYPES)type.append(Object.assign(el('option','',t),{value:v}));type.value=kind;type.onchange=()=>{kind=type.value;load()};
    sort.setAttribute('aria-label','Order');for(const [v,t] of [['name','By name'],['date','Newest first']])sort.append(Object.assign(el('option','',t),{value:v}));sort.value=where.sort;sort.onchange=()=>{where.sort=sort.value;load()};sort.hidden=!!words||where.place==='recent';
    const list=localStorage.googleView==='list',view=btn(list?'grid':'list','','plain',()=>{localStorage.googleView=list?'grid':'list';shape();drive.bar()});view.title=list?'Show previews':'Show as a list';view.setAttribute('aria-label',view.title);
    bar.replaceChildren(search,type,sort,view);
    const places=el('div','places');
    for(const [k,t,i] of PLACES){const b=btn(i,t,'',()=>{if(working)return;where.place=k;where.path=[];words='';draw()});b.setAttribute('aria-pressed',!words&&where.place===k);places.append(b)}
    crumbs.replaceChildren(places);
    if(words)crumbs.append(el('span','trail','Search results for "'+words+'"'));
    else if(where.path.length){const t=el('nav','trail');t.setAttribute('aria-label','Folder');
      t.append(btn('back','Back','',()=>{if(working)return;where.path.pop();draw()}));
      where.path.forEach((p,i)=>{t.append(el('span','soft','/'));if(i===where.path.length-1)t.append(el('b','',p.name));else t.append(Object.assign(el('button','',p.name),{type:'button',onclick:()=>{if(working)return;where.path.length=i+1;draw()}}))});crumbs.append(t)}
  }
  drive.bar=drive;

  // --- Gmail
  const gmail=gmailView({d,bar,crumbs,shelf,middle,over,tell,lock,empty,signIn:r=>signIn(r),footer:()=>footer(),working:()=>working});
  function allowMail(){
    turn++;loading&&loading.abort();bar.replaceChildren();crumbs.replaceChildren();
    empty('mail','Gmail is not connected yet','Two steps are needed, once. 1. Switch on the Gmail service: check that "Similaun" is selected at the top of Google’s page and press Enable. 2. Sign in again and tick the Gmail boxes. Similaun+ can then show and sort your mail and save drafts. It cannot send anything.',
      btn('link','1. Switch on Gmail','plain',()=>call('/api/google/setup',{method:'POST',body:'{"step":5}'}).catch(e=>tell(e.message,true))),btn('user','2. Sign in again','main',()=>signIn(()=>google.mail?'Gmail is connected.':'You are signed in, but the Gmail boxes were not ticked.')));
  }
  async function signIn(result){lock(true);let bad='';try{await stream('/api/google/connect',{},e=>{if(e.type==='status')tell(e.value+'…')},over.signal)}catch(e){if(over.signal.aborted)return;bad=e.message}lock(false);await loadGoogle();await draw();tell(bad||result(),bad)}
  const shape=()=>{shelf.classList.toggle('rows',where.tab==='drive'&&localStorage.googleView==='list');d.classList.toggle('mails',where.tab==='mail'&&google.enabled&&!!google.mail)};

  // --- Photos
  const pick=async()=>{
    let news=0,skipped='';lock(true);
    try{await stream('/api/google/photos',{},e=>{if(e.type==='status')tell(e.value+'…');if(e.type==='picked')news=e.value;if(e.type==='note')skipped=e.value},over.signal)}
    catch(e){if(over.signal.aborted)return;lock(false);await photos();tell(e.message,true);return}
    lock(false);await photos();tell(news+(news===1?' photo was':' photos were')+' added to Similaun+. '+skipped);
  };
  const upload=async files=>{
    files=[...files];const ok=files.filter(f=>/\.(jpe?g|png|gif|webp|heic)$/i.test(f.name)&&f.size<=50*1048576),bad=files.length-ok.length;
    if(!ok.length){tell('Only pictures (JPG, PNG, GIF, WEBP, HEIC) up to 50 MB can be sent to Google Photos.',true);return}
    let ticket='',n=0;const failed=[];lock(true);tell('');
    try{await stream('/api/google/askphotos',{names:ok.map(f=>f.name),size:ok.reduce((a,f)=>a+f.size,0)},e=>{if(e.type==='ticket')ticket=e.value},over.signal)}catch(e){if(over.signal.aborted)return;lock(false);tell(e.message,true);return}
    for(const f of ok){tell('Sending '+(++n)+' of '+ok.length+': '+f.name+'…');
      try{await stream('/api/google/photo?ticket='+ticket+'&name='+encodeURIComponent(f.name),f,null,over.signal)}catch(e){if(over.signal.aborted)return;failed.push(f.name+': '+e.message.replace(/\.$/,''))}}
    lock(false);const done=ok.length-failed.length;
    tell((done?done+(done===1?' picture is':' pictures are')+' now in your Google Photos. ':'')+(failed.length?'Not sent: '+failed.join('; ')+'. ':'')+(bad?bad+' skipped, because only pictures up to 50 MB can be sent.':''),failed.length);
  };
  const picker=el('input');picker.type='file';picker.multiple=true;picker.accept='.jpg,.jpeg,.png,.gif,.webp,.heic';picker.hidden=true;picker.onchange=()=>{const f=[...picker.files];picker.value='';upload(f)};d.append(picker);
  const photoButtons=()=>[btn('image','Get photos from Google','main',pick),btn('upload','Send pictures to Google Photos','plain',()=>picker.click())];
  async function photos(){
    turn++;loading&&loading.abort();
    bar.replaceChildren(...(google.enabled?photoButtons():[]));
    crumbs.replaceChildren(el('p','soft','Photos you get from Google are copied to this computer, so you can come back to them here. Add them to your message to ask about them or have them changed.'));
    const me=turn;let list=[];try{list=await call('/api/photos')}catch(e){tell(e.message,true)}
    if(me!==turn||where.tab!=='photos')return;
    items=list.map(p=>({...p,photo:true,mime:'image/jpeg',modified:p.created}));
    if(!items.length)return empty('image','No photos in Similaun+ yet','Google does not let other programs look through your photo library. "Get photos from Google" opens Google’s own page, where you can browse everything, choose up to 200 photos and press Done. They then appear here.');
    const grid=el('div','tiles');grid.append(...items.map(tile));shelf.replaceChildren(grid);
  }

  async function draw(){
    seen.disconnect();chosen.clear();focus=null;tell('');head();look();footer();shape();
    d.querySelector('.limit')?.remove();
    if(google.until){
      const p=el('div','limit');p.append(el('span','','Google ends this connection on '+day(google.until)+', because the registration is still set to "Testing". First press "Publish app" on Google’s page, then sign in again.'),
        btn('link','Open Google’s page','plain',()=>call('/api/google/setup',{method:'POST',body:'{"step":4}'}).catch(e=>tell(e.message,true))),
        btn('user','Sign in again','plain',()=>signIn(()=>google.until?'You are signed in again, but Google still sets an end date. Please check that the app is published.':'You are signed in again. The connection now stays.')));
      top.after(p);
    }
    if(where.tab==='photos')return photos();
    if(!google.enabled){turn++;bar.replaceChildren();crumbs.replaceChildren();return empty('power','Google is switched off','Nothing can reach Google until you switch it on.',btn('power','Switch on','main',async()=>{await $('gswitch').onclick();draw()}))}
    if(where.tab==='mail'){if(!google.mail)return allowMail();return gmail.draw()}
    drive();return load();
  }
  // Pictures dropped on this window go to Google Photos, after a question.
  for(const t of ['dragenter','dragover','dragleave','drop'])d.addEventListener(t,e=>{if(!hasFiles(e))return;e.preventDefault();e.stopPropagation();
    d.classList.toggle('drop',where.tab==='photos'&&google.enabled&&(t==='dragenter'||t==='dragover'));
    if(t==='drop'&&!working){if(where.tab==='photos'&&google.enabled)upload(e.dataTransfer.files);else tell('To send pictures to Google Photos, open the Photos tab first.')}});
  draw();d.showModal();shelf.focus();
}
