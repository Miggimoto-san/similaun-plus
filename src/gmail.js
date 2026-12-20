// The Gmail tab, laid out like gmail.com: folders and labels, category tabs, list, conversation and compose.
// Mails can be starred, archived, marked and moved to the trash, and drafts saved. Nothing here can send a mail or delete it for good.
const MAIL_PLACES=[['tab:primary','Inbox','inbox'],['STARRED','Starred','star'],['snoozed','Snoozed','clock'],['SENT','Sent','send'],['DRAFT','Drafts','doc'],['purchases','Purchases','bag']];
const MAIL_MORE=[['IMPORTANT','Important','flag'],['scheduled','Scheduled','later'],['all','All mail','mails'],['SPAM','Spam','spam'],['TRASH','Trash','trash']];
const MAIL_TABS=[['tab:primary','Primary','inbox'],['tab:promotions','Promotions','tag'],['tab:social','Social','people'],['tab:updates','Updates','info'],['tab:forums','Forums','chat']];
const MAIL_FILTERS=[['has:attachment','Has attachment'],['newer_than:7d','Last 7 days'],['is:unread','Unread'],['in:inbox','In inbox']];
const PER_PAGE=25;
const mailAt={place:'tab:primary',words:'',filters:[],more:false,narrow:false}; // stays where you were until Similaun+ is closed
let letter=null, mailInfo=null; // an unfinished message; names and counts of folders

function gmailView(g){
  const {d,bar,crumbs,shelf,middle,over,tell,lock}=g, chosen=new Map(), opened=new Map();
  let rows=[], pages=[''], page=0, next='', turn=0, loading=null, reading=null, scroll=0;
  const side=el('nav','side');side.setAttribute('aria-label','Gmail folders');middle.prepend(side);
  const inbox=()=>!searching()&&mailAt.place.startsWith('tab:'), searching=()=>!!(mailAt.words||mailAt.filters.length);
  const go=(place)=>{if(g.working())return;mailAt.place=place;mailAt.words='';mailAt.filters=[];draw()};
  const when=s=>{const t=new Date(s),n=new Date();return t.toDateString()===n.toDateString()?t.toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'}):t.toLocaleDateString([],t.getFullYear()===n.getFullYear()?{day:'numeric',month:'short'}:{})};
  const named=(b,t)=>{b.title=t;b.setAttribute('aria-label',t);return b};
  const labelOf=id=>mailInfo?.labels.find(l=>l.id===id);
  const chip=l=>{const c=el('span','mlabel',l.name.split('/').pop());c.title=l.name;if(l.back){c.style.background=l.back;c.style.color=l.ink}return c};
  const chips=f=>f.labels.map(labelOf).filter(Boolean).map(chip);

  // ---------- folders and labels ----------
  function folders(){
    side.classList.toggle('narrow',mailAt.narrow);
    const entry=(k,t,i,n,tip)=>{const b=btn(i,'','',()=>go(k)),on=!searching()&&(k==='tab:primary'?inbox():mailAt.place===k);b.append(el('span','t',t));if(n)b.append(el('span','n',n.toLocaleString()));
      b.setAttribute('aria-pressed',on);b.classList.toggle('new',!!n&&k!=='DRAFT');b.title=tip||t;return b};
    const c=mailInfo?.counts||{},count=k=>k==='tab:primary'?c.INBOX?.unread:k==='DRAFT'?c.DRAFT?.total:k==='SPAM'?c.SPAM?.unread:0;
    const write=btn('pen','','compose',()=>compose());write.append(el('span','t','Compose'));write.title='Compose';
    const list=el('div','flist');list.append(...MAIL_PLACES.map(([k,t,i])=>entry(k,t,i,count(k))));
    const more=btn(mailAt.more?'up':'down','','',()=>{mailAt.more=!mailAt.more;folders()});more.append(el('span','t',mailAt.more?'Less':'More'));more.title=mailAt.more?'Less':'More';more.setAttribute('aria-expanded',mailAt.more);list.append(more);
    if(mailAt.more||MAIL_MORE.some(m=>m[0]===mailAt.place))list.append(...MAIL_MORE.map(([k,t,i])=>entry(k,t,i,count(k))));
    const own=mailInfo?.labels.filter(l=>l.show||l.id===mailAt.place)||[];
    if(own.length){list.append(el('p','lhead','Labels'));
      for(const l of own){const depth=own.filter(o=>l.name.startsWith(o.name+'/')).length,parent=own.filter(o=>l.name.startsWith(o.name+'/')).sort((a,b)=>b.name.length-a.name.length)[0];
        const b=entry(l.id,parent?l.name.slice(parent.name.length+1):l.name,'tag',l.unread,l.name);b.style.paddingLeft=mailAt.narrow?'':12+depth*14+'px';if(l.back)b.style.setProperty('--dot',l.back);list.append(b)}}
    const y=side.querySelector('.flist')?.scrollTop||0;side.replaceChildren(write,list);list.scrollTop=y;
  }
  async function refreshFolders(force){
    if(!force&&mailInfo&&Date.now()-mailInfo.at<60000)return;
    try{await stream('/api/google/maillabels',{},e=>{if(e.type==='labels')mailInfo={...e.value,at:Date.now()}},over.signal)}catch{return}
    if(d.classList.contains('mails')){folders();if(!reading){tabs();fillPager();shelf.querySelectorAll('.mrow').forEach((r,i)=>rows[i]&&r.querySelector('.chips').replaceChildren(...chips(rows[i])))}}
  }

  // ---------- search ----------
  function searchBar(){
    const menu=named(btn('list','','plain',()=>{mailAt.narrow=!mailAt.narrow;folders()}),'Show or hide the folder names'),search=el('form','search'),q=el('input');
    q.type='search';q.placeholder='Search mail';q.title='Also possible: from:anna, to:me, subject:invoice, before:2026/12/01';q.value=mailAt.words;q.setAttribute('aria-label','Search mail');
    search.append(q,named(Object.assign(icon(el('button','plain',''),'search'),{type:'submit'}),'Search'));
    search.onsubmit=e=>{e.preventDefault();mailAt.words=q.value.trim();if(!mailAt.words)mailAt.filters=[];draw()};q.addEventListener('input',()=>{if(!q.value&&mailAt.words){mailAt.words='';mailAt.filters=[];draw()}});
    bar.replaceChildren(menu,search);crumbs.replaceChildren();
    if(!google.mailEdit){const line=el('div','filters');line.append(el('span','soft','To star, archive, delete and mark mails here, allow it once at Google.'),btn('user','Sign in and allow','plain',()=>{if(!g.working())g.signIn(()=>google.mailEdit?'You can now star, archive, delete and mark mails.':'You are signed in, but the box for changing mail was not ticked.')}));crumbs.append(line)}
    if(searching()){const line=el('div','filters');for(const [k,t] of MAIL_FILTERS){const on=mailAt.filters.includes(k),b=btn(on?'check':'plus',t,'plain',()=>{if(g.working())return;mailAt.filters=on?mailAt.filters.filter(x=>x!==k):[...mailAt.filters,k];draw()});b.setAttribute('aria-pressed',on);line.append(b)}crumbs.append(line)}
  }

  // ---------- list ----------
  const tabRow=el('div','mtabs'), tools=el('div','mtools'), all=el('input'), pager=el('span','pager'), listBox=el('div','mlist'), head=el('div','mhead');
  all.type='checkbox';named(all,'Select all on this page');all.onchange=()=>{for(const f of rows)all.checked?chosen.set(f.id,f):chosen.delete(f.id);marks();g.footer()};
  const renew=named(btn('renew','','round',()=>{if(g.working())return;refreshFolders(true);load()}),'Refresh');const doing=el('span','doing');tools.append(all,renew,doing,pager);head.append(tools,tabRow);
  function tabs(){
    tabRow.hidden=!inbox();
    tabRow.replaceChildren(...MAIL_TABS.map(([k,t,i])=>{const b=btn(i,'','',()=>go(k)),n=mailInfo?.tabs[k.slice(4)];b.append(el('span','',t));if(n&&mailAt.place!==k)b.append(el('span','n',(n>99?'99+':n)+' new'));b.setAttribute('aria-pressed',mailAt.place===k);b.title=n?t+', '+(n>99?'more than 99':n)+' unread':t;return b}));
  }
  const total=()=>searching()||inbox()?0:mailInfo?.counts[mailAt.place]?.total||labelOf(mailAt.place)?.total||0;
  function fillPager(){
    const from=page*PER_PAGE+1,to=page*PER_PAGE+rows.length,sum=total();
    const prev=named(btn('left','','round',()=>{page--;load()}),'Newer'),nxt=named(btn('right','','round',()=>{pages[page+1]=next;page++;load()}),'Older');prev.disabled=!page;nxt.disabled=!next;
    pager.replaceChildren(el('span','soft',rows.length?from+'–'+to+(sum>=to?' of '+sum.toLocaleString():!next?' of '+to:''):''),prev,nxt);
  }
  function marks(){shelf.querySelectorAll('.mrow').forEach((r,i)=>{const on=rows[i]&&chosen.has(rows[i].id);r.classList.toggle('on',!!on);r.querySelector('input').checked=!!on});
    const n=rows.filter(f=>chosen.has(f.id)).length;all.checked=n>0&&n===rows.length;all.indeterminate=n>0&&n<rows.length;doing.replaceChildren(...actions([...chosen.values()]))}

  // ---------- star, archive, delete, mark ----------
  const has=(f,l)=>f.labels.includes(l);
  function actions(list){
    if(!list.length||!google.mailEdit)return [];const b=(i,t,a)=>named(btn(i,t,'plain',()=>change(list,a)),t),place=searching()?'':mailAt.place;
    if(list.every(f=>has(f,'TRASH'))||place==='TRASH')return [named(btn('inbox','Move to inbox','plain',()=>change(list,'restore',false,['INBOX'])),'Move to inbox')];
    const out=[];if(list.some(f=>has(f,'INBOX')))out.push(b('archive','Archive','archive'));else if(place!=='DRAFT')out.push(b('inbox','Move to inbox','inbox'));
    out.push(b('trash','Delete','trash'));
    out.push(list.some(f=>f.unread)?b('mail','Mark as read','read'):b('mail','Mark as unread','unread'));return out;
  }
  const SAID={read:'marked as read',unread:'marked as unread',star:'starred',unstar:'no longer starred',archive:'archived',inbox:'moved to the inbox',trash:'moved to the trash',restore:'taken out of the trash'};
  let later=0;
  async function change(list,act,quiet,back){
    if(!google.mailEdit||!quiet&&g.working())return false;let r=null;
    const before=list.map(f=>({id:f.id,last:f.last,back:back||f.labels.filter(l=>l==='INBOX'||l==='SPAM')}));
    if(!quiet){lock(true);tell('One moment…')}
    try{await stream('/api/google/mailchange',{act,mails:before},e=>{if(e.type==='changed')r=e.value},over.signal)}catch(e){if(over.signal.aborted)return false;if(!quiet){lock(false);tell(e.message,true)}return false}
    if(!quiet)lock(false);if(!r)return false;
    const done=list.filter(f=>r.done.includes(f.id)),put=(f,l,on)=>{f.labels=f.labels.filter(x=>x!==l);if(on)f.labels.push(l)},place=searching()?'':mailAt.place;
    const gone=act==='trash'||act==='restore'||act==='archive'&&(place.startsWith('tab:')||mailAt.filters.includes('in:inbox'))||act==='inbox'&&place==='SPAM';
    for(const f of done){
      if(act==='read'||act==='unread'){f.unread=act==='unread';put(f,'UNREAD',f.unread)}if(act==='star'||act==='unstar'){f.starred=act==='star';put(f,'STARRED',f.starred)}
      if(act==='archive')put(f,'INBOX',false);if(act==='inbox'){put(f,'INBOX',true);put(f,'SPAM',false)}
      const i=rows.indexOf(f);if(i<0)continue;if(gone){rows.splice(i,1);listBox.children[i].remove();chosen.delete(f.id)}else listBox.children[i].replaceWith(row(f));
    }
    clearTimeout(later);later=setTimeout(()=>refreshFolders(true),1500);
    if(quiet){marks();return true}
    if(act!=='star'&&act!=='unstar')chosen.clear();
    if(reading&&(gone||act==='unread'||act==='archive'))backToList();
    if(gone&&!rows.length){if(page&&!next)page--;await load()}
    fillPager();marks();g.footer();
    const failed=list.length-done.length;tell((done.length===1?'The mail was ':done.length+' mails were ')+SAID[act]+'.'+(failed?' '+failed+' could not be changed: '+r.error:''),failed);
    const undo={archive:'inbox',trash:'restore'}[act];
    if(undo&&done.length){const b=btn('back','Undo','plain undo',async()=>{const list=before.filter(x=>r.done.includes(x.id)&&(act!=='archive'||x.back.includes('INBOX'))).map(x=>({...x,labels:x.back}));if(await change(list,undo,false)){await load();tell('Undone.')}});d.querySelector('.what').append(b)}
    return true;
  }
  function starButton(f){const s=el('button','mstar',f.starred?String.fromCharCode(9733):String.fromCharCode(9734));s.type='button';named(s,f.starred?'Starred':'Not starred');s.setAttribute('aria-pressed',f.starred);
    if(google.mailEdit)s.onclick=async()=>{if(await change([f],f.starred?'unstar':'star',true)){if(s.isConnected)s.replaceWith(starButton(f))}else if(!over.signal.aborted)tell('The star could not be changed. Please try again.',true)};else{s.disabled=true;if(!f.starred)s.textContent=''}return s}
  function row(f){
    const r=el('div','mrow'+(f.unread?' unread':'')),c=el('input'),b=el('button','mopen'),s=el('span','msubject'),x=el('span','chips');c.type='checkbox';c.setAttribute('aria-label','Select '+f.name);b.type='button';
    c.onchange=()=>{c.checked?chosen.set(f.id,f):chosen.delete(f.id);marks();g.footer()};
    const who=el('span','who');who.append(el('span','',f.from));if(f.count>1)who.append(el('span','soft',' '+f.count));if(f.draft)who.append(el('span','isdraft',f.from?', Draft':'Draft'));
    x.append(...chips(f));s.append(x,el('b','',f.name),el('span','soft',f.snippet?' – '+f.snippet:''));
    const clip=el('span','mclip');if(f.files){icon(clip,'clip');clip.title='Attachment'}
    b.append(who,s,clip,el('span','when',when(f.modified)));b.onclick=()=>{if(!g.working())open(f)};r.append(c,starButton(f),b);
    if(google.mailEdit){const q=el('span','quick');q.append(...actions([f]).map(x=>{x.textContent='';x.className='round';return x}));r.append(q)}return r;
  }
  const nothing=()=>{const own=labelOf(mailAt.place);return searching()?['search','No mails match your search','Try other words or fewer filters.']:own?['tag','No mails with this label','']:
    ({'tab:primary':['inbox','Your Primary tab is empty',''],snoozed:['clock','No snoozed mails',''],DRAFT:['doc','No drafts','"Compose" starts a new one.'],SPAM:['spam','No spam here',''],TRASH:['trash','The trash is empty','']})[mailAt.place]||['mail','No mails here','']};
  async function load(){
    const me=++turn;loading&&loading.abort();loading=new AbortController();reading=null;chosen.clear();rows=[];g.footer();tell('');
    tabs();fillPager();pager.querySelectorAll('button').forEach(b=>b.disabled=true);marks();listBox.replaceChildren(el('p','soft status','Loading'));shelf.replaceChildren(head,listBox);shelf.scrollTop=0;let got=null;
    try{await stream('/api/google/mails',{q:[mailAt.words,...mailAt.filters].join(' ').trim(),place:mailAt.place,page:pages[page]},e=>{if(e.type==='docs')got=e.value},loading.signal)}
    catch(e){if(me!==turn||over.signal.aborted)return;await loadGoogle();if(me!==turn)return;if(!google.connected){d.close();googleSetup();say(e.message);return}g.empty('mail','Gmail did not answer',e.message,btn('renew','Try again','plain',()=>load()));return}
    if(me!==turn||!got)return;
    rows=got.files;next=got.next||'';fillPager();marks();
    if(got.missing)tell(got.missing+(got.missing===1?' mail':' mails')+' could not be loaded. Press Refresh to try again.',true);
    if(rows.length)listBox.replaceChildren(...rows.map(row));
    else{const [i,t,s]=nothing(),e=el('div','empty');e.append(icon(el('span','sign'),i),el('b','',t),el('p','soft',s));listBox.replaceChildren(e)}
  }
  function backToList(){reading=null;turn++;loading&&loading.abort();shelf.replaceChildren(head,listBox);marks();shelf.scrollTop=scroll;tell('');g.footer()}

  // ---------- one conversation ----------
  async function fetchMail(f,signal){if(!opened.has(f.id))await stream('/api/google/mail',{id:f.id},e=>{if(e.type==='mail')opened.set(f.id,e.value)},signal||over.signal);return opened.get(f.id)}
  async function open(f){
    if(!reading)scroll=shelf.scrollTop;reading=f;const me=++turn;loading&&loading.abort();loading=new AbortController();g.footer();tell('');
    const i=rows.indexOf(f),top=el('div','mtools'),pos=el('span','pager'),step=(n,s,t)=>{const b=named(btn(s,'','round',()=>!g.working()&&open(rows[i+n])),t);b.disabled=!rows[i+n];return b};
    const doingOne=el('span','doing'),own=()=>doingOne.replaceChildren(...actions([f]));own();
    const web=btn('link','Open in Gmail','plain',()=>stream('/api/open',{url:'https://mail.google.com/mail/#all/'+f.id}).catch(()=>{}));
    pos.append(el('span','soft',total()?page*PER_PAGE+i+1+' of '+total().toLocaleString():'Mail '+(page*PER_PAGE+i+1)),step(-1,'left','Newer'),step(1,'right','Older'));
    top.append(named(btn('back','','round',backToList),'Back to the list'),btn('plus','Add to my message','plain',()=>add([f])),web,doingOne,pos);
    const title=el('h2','msub',f.name);title.append(...chips(f),starButton(f));const body=el('div','thread');body.append(el('p','soft status','Opening'));
    const h=el('div','mhead');h.append(top);shelf.replaceChildren(h,title,body);shelf.scrollTop=0;let m;
    try{m=await fetchMail(f,loading.signal)}catch(e){if(me===turn&&!over.signal.aborted)body.replaceChildren(el('p','soft',e.message));return}
    if(me!==turn)return;
    if(f.unread&&google.mailEdit)change([f],'read',true).then(ok=>{if(ok&&reading===f)own()}); // as on gmail.com, opening marks as read
    body.replaceChildren(...m.messages.map((x,n)=>card(x,n===m.messages.length-1||x.unread,n>0)));
    if(m.mail){const line=el('div','line');line.append(btn('back','Reply','plain',()=>compose(m.mail)),btn('spark','Reply with Similaun+','main',()=>add([f],'Write a reply to this mail: ')));body.append(line)}
    else body.append(el('p','soft','This is a draft. "Open in Gmail" lets you finish and send it.'));
  }
  function card(x,openNow,later){
    const c=el('article','mcard'),top=el('button','mtop'),pic=el('span','mface',(x.name||'?').trim().charAt(0).toUpperCase()),who=el('span','mwho'),line=el('span'),body=el('div','mbody');top.type='button';
    line.append(el('b','',x.draft?'Draft':x.name),el('span','soft',x.address&&x.address!==x.name?' <'+x.address+'>':''));
    who.append(line,el('span','soft mto',''));top.append(pic,who,el('span','when',new Date(x.date).toLocaleString([],{day:'numeric',month:'short',year:'numeric',hour:'2-digit',minute:'2-digit'})));c.append(top,body);
    let filled=false;const show=on=>{c.classList.toggle('shut',!on);top.setAttribute('aria-expanded',on);who.lastChild.textContent=on?'to '+x.to+(x.cc?', cc '+x.cc:''):x.text.replace(/\s+/g,' ').slice(0,160);if(on&&!filled){filled=true;fill()}};
    const fill=()=>{
      if(x.html)body.append(...page_(x.html,later,c));else body.append(plain(x.text||'(no text)'));
      if(x.attached.length){const files=el('div','mfiles');files.append(el('p','soft',x.attached.length+(x.attached.length===1?' attachment':' attachments')));
        for(const a of x.attached){const r=el('div');r.append(icon(el('span','',a.name),/\.(jpe?g|png|gif|webp|heic|bmp)$/i.test(a.name)?'image':/\.pdf$/i.test(a.name)?'pdf':/\.(xlsx?|csv)$/i.test(a.name)?'sheet':'doc'),el('span','soft',sized(+a.size)),btn('plus','Add to my message','plain',()=>one('Reading',a,attach)),btn('download','Save','plain',()=>one('Downloading',a,saveFile)));files.append(r)}body.append(files)}
    };
    top.onclick=()=>show(c.classList.contains('shut'));show(openNow);return c;
  }
  function plain(text){const p=el('div','mailtext');let at=0;for(const m of text.matchAll(/https?:\/\/[^\s<>"')\]]+/g)){p.append(text.slice(at,m.index));p.append(Object.assign(el('a','',m[0].length>70?m[0].slice(0,67)+'…':m[0]),{href:m[0],title:m[0]}));at=m.index+m[0].length}p.append(text.slice(at));return p}
  // Mail with its own design is shown in a locked frame: no scripts, no forms, and no pictures from the internet,
  // because those would tell the sender that the mail was opened.
  function page_(html,later){
    const doc=new DOMParser().parseFromString(html,'text/html');let pics=0;
    doc.querySelectorAll('script,link,meta,base,iframe,frame,object,embed,noscript,template,svg,video,audio,input,select,textarea,button').forEach(e=>e.remove());
    doc.querySelectorAll('img').forEach(i=>{if(/^data:image\/(png|jpe?g|gif|webp);/i.test(i.getAttribute('src')||''))return;const w=+i.getAttribute('width')||0,h=+i.getAttribute('height')||0;if((w>3||!i.hasAttribute('width'))&&(h>3||!i.hasAttribute('height')))pics++;i.replaceWith(doc.createTextNode(i.alt?' '+i.alt+' ':''))});
    doc.querySelectorAll('*').forEach(e=>{for(const a of [...e.attributes])if(/^on|^(background|srcset|ping|target|autofocus|formaction)$/i.test(a.name))e.removeAttribute(a.name)});
    const quotes=later?[...doc.querySelectorAll('.gmail_quote,blockquote[type=cite]')].filter(q=>!q.parentElement.closest('.gmail_quote,blockquote[type=cite]')):[];quotes.forEach(q=>q.style.display='none');
    const f=el('iframe');f.setAttribute('sandbox','allow-same-origin');f.title='Text of the mail';
    const style=[...doc.querySelectorAll('style')].map(s=>s.textContent.replace(/<\//g,'')).join('\n');
    f.srcdoc='<!DOCTYPE html><html><head><meta http-equiv="Content-Security-Policy" content="default-src \'none\'; style-src \'unsafe-inline\'; img-src data:"><style>:root{color-scheme:light}html{overflow-y:hidden}body{margin:0;padding:14px;background:#fff;color:#1c1c1c;font:14px/1.5 "Segoe UI",sans-serif;overflow-wrap:anywhere}table{max-width:100%}</style><style>'+style+'</style></head>'+doc.body.outerHTML+'</html>';
    const fit=()=>{const r=f.contentDocument?.documentElement;if(r){f.style.height='0';f.style.height=Math.min(20000,r.scrollHeight+2)+'px'}};
    f.onload=()=>{fit();new ResizeObserver(()=>{if(f.clientWidth!==f.was){f.was=f.clientWidth;fit()}}).observe(f);
      for(const t of ['click','auxclick'])f.contentDocument.addEventListener(t,e=>{const a=e.target.closest&&e.target.closest('a');if(!a)return;e.preventDefault();if(/^https?:/i.test(a.href))stream('/api/open',{url:a.href}).catch(()=>{})});
      f.contentDocument.querySelectorAll('a[href]').forEach(a=>a.title=a.href)};
    const out=[f];
    if(quotes.length)out.push(btn('down','Show quoted text','plain small',e=>{const on=e.currentTarget.textContent.startsWith('Show');f.contentDocument.querySelectorAll('.gmail_quote,blockquote[type=cite]').forEach(q=>q.style.display=on?'':'none');e.currentTarget.textContent=on?'Hide quoted text':'Show quoted text';fit()}));
    if(pics)out.unshift(icon(el('p','soft mnote','Pictures from the internet are not loaded, so the sender does not learn that you opened this mail.'),'shield'));
    return out;
  }

  // ---------- attachments and adding to the message ----------
  async function one(verb,a,fn){lock(true);tell(verb+' '+a.name+'…');let t='',bad=false;try{t='"'+a.name+'" '+await fn(a)}catch(e){if(over.signal.aborted)return;t=e.message;bad=true}lock(false);tell(t,bad)}
  const ask=a=>({mail:a.mail,part:a.part,name:a.name});
  const attach=async a=>{let got;await stream('/api/google/mailfile',ask(a),e=>{if(e.type==='file')got=e.value},over.signal);pending.push(got);renderFiles();return 'was added to your message.'};
  const saveFile=async a=>{const r=await api('/api/google/maildownload',{method:'POST',body:JSON.stringify(ask(a))});if(!r.ok)throw new Error('It could not be downloaded.');if((r.headers.get('content-type')||'').startsWith('application/json'))throw new Error((await r.json()).error);await saveBlob(r,decodeURIComponent(r.headers.get('X-File')));return 'was saved to Downloads.'};
  async function add(list,start){
    const bad=[];let n=0;lock(true);
    for(const f of list){tell('Reading '+(list.length>1?(++n)+' of '+list.length+': ':'')+f.name+'…');
      try{const m=await fetchMail(f);if(!m.mail)throw new Error('this is only a draft');pending.push({name:m.name,text:m.text,note:m.note,mail:m.mail});chosen.delete(f.id)}catch(e){if(over.signal.aborted)return;bad.push(f.name+': '+e.message.replace(/\.$/,''))}}
    lock(false);renderFiles();marks();const done=list.length-bad.length;
    if(bad.length){tell((done?done+' added to your message. ':'')+'Not added: '+bad.join('; ')+'.',true);return}
    d.close();begin(start);say((done===1?'"'+list[0].name+'" was':done+' mails were')+' added to your message.');
  }
  function begin(start){const i=$('input');if(start&&!i.value.trim())i.value=start;updateComposer();i.focus();i.setSelectionRange(i.value.length,i.value.length)}
  function footer(acts){
    const n=chosen.size;if(!n||g.working()||reading)return;
    acts.append(el('span','soft',n+' selected'),btn('x','Clear','plain',()=>{chosen.clear();marks();g.footer()}),btn('plus','Add to my message','main',()=>add([...chosen.values()])));
  }

  // ---------- writing ----------
  function compose(reply){
    if(g.working())return;
    if(reply){if(letter&&letter.text.trim()&&letter.reply?.thread!==reply.thread){tell('Please save or discard the message you are writing first.',true);showLetter();return}
      if(letter?.reply?.thread!==reply.thread)letter={to:reply.to,subject:(/^(re|aw|antw|r)\s*:/i.test(reply.subject)?'':'Re: ')+reply.subject,text:'',reply}}
    else if(!letter)letter={to:'',subject:'',text:'',reply:null};
    showLetter();
  }
  function showLetter(){
    d.querySelector('.letter')?.remove();if(!letter)return;
    const w=el('form','letter'),top=el('div','ltop'),field=(k,t,tag)=>{const i=el(tag||'input');i.value=letter[k];i.placeholder=t;i.setAttribute('aria-label',t);i.oninput=()=>{letter[k]=i.value};return i};
    w.setAttribute('aria-label','New message');top.append(el('b','',letter.reply?'Reply':'New message'),named(btn('x','','round',()=>w.remove()),'Close, and keep the text until Similaun+ is closed'));
    const to=field('to','To'),subject=field('subject','Subject'),text=field('text','Write your message','textarea'),save=btn('save','Save to Gmail drafts','main',async()=>{
      if(!letter.text.trim()){tell('Please write some text first.',true);text.focus();return}
      const mine=letter;lock(true);tell('Saving the draft…');
      try{await stream('/api/google/maildraft',{text:mine.text,title:mine.subject,to:mine.to,reply:mine.reply,compose:true},null,over.signal)}catch(e){if(over.signal.aborted)return;lock(false);tell(e.message,true);return}
      lock(false);letter=null;w.remove();refreshFolders(true);if(mailAt.place==='DRAFT'&&!reading&&!searching())await load();tell('The draft is saved in your Gmail. Open it there to check and send it.')});
    if(letter.reply)subject.readOnly=true; // Gmail keeps a conversation together by its subject
    const line=el('div','line');line.append(save,btn('spark','Write with Similaun+','plain',async()=>{
      const l=letter,wish=l.text.trim();if(l.reply){const f=rows.find(r=>r.id===l.reply.thread)||reading;letter=null;w.remove();if(f)return add([f],'Write a reply to this mail: '+wish)}
      letter=null;d.close();begin('Write an email'+(l.to?' to '+l.to:'')+(l.subject?' with the subject "'+l.subject+'"':'')+': '+wish)}),named(btn('trash','','round',()=>{letter=null;w.remove()}),'Discard'));
    w.append(top,to,subject,text,line);w.onsubmit=e=>e.preventDefault();d.append(w);(letter.to?text:to).focus();
  }

  function draw(){pages=[''];page=0;next='';opened.clear();searchBar();folders();load();refreshFolders();if(letter&&!d.querySelector('.letter'))showLetter()}
  return {draw,footer,leave(){turn++;loading&&loading.abort();reading=null;chosen.clear();d.querySelector('.letter')?.remove()}};
}
