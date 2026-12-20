// Permission questions, files, export, notes and the computer charts. Loaded after the script in index.html.

// ---------- talking to Similaun+'s core ----------
async function stream(path,body,on,signal){
  const r=await api(path,{method:'POST',body:body instanceof Blob?body:JSON.stringify(body||{}),signal});
  if(!r.ok)throw new Error('Similaun+ did not respond. Please close it and open it again.');
  if((r.headers.get('content-type')||'').includes('json;')&&!r.headers.get('content-type').includes('ndjson')){const j=await r.json();if(j.error)throw new Error(j.error);return}
  const rd=r.body.pipeThrough(new TextDecoderStream()).getReader(), over=new AbortController();let buf='';
  try{
    for(;;){
      const {done,value}=await rd.read();if(done)break;
      buf+=value;const lines=buf.split('\n');buf=lines.pop();
      for(const l of lines){if(!l)continue;const e=JSON.parse(l);
        if(e.type==='end')return;
        if(e.type==='error')throw new Error(e.value);
        if(e.type==='consent')askConsent(e.value,over.signal);
        else if(e.type!=='wait')on&&on(e);
      }
    }
    throw new Error('The connection was interrupted.');
  }finally{over.abort()}
}
async function call(path,opt){const r=await api(path,opt);if(!r.ok)throw new Error('Similaun+ did not respond.');const j=await r.json();if(j&&j.error)throw new Error(j.error);return j}

function dialog(cls){const d=el('dialog',cls);document.body.append(d);d.addEventListener('close',()=>d.remove());return d}
function btn(sign,text,cls,fn){const b=icon(el('button',cls,text),sign);b.type='button';b.onclick=fn;return b}

// ---------- asking for permission ----------
let asking=Promise.resolve();
function askConsent(q,over){asking=asking.then(()=>new Promise(res=>{
  if(over.aborted)return res();
  const d=dialog('ask'), inputs=[];let answered=false;
  const finish=allow=>{if(answered)return;answered=true;over.removeEventListener('abort',gone);d.close();d.remove();
    api('/api/consent',{method:'POST',body:JSON.stringify({id:q.id,allow,items:q.editable?inputs.map(i=>i.value):null})}).catch(()=>{}).then(res)};
  const gone=()=>finish(false);
  d.append(el('h2','',q.title),el('p','to','Goes to: '+q.to));
  const list=el('div','items');
  for(const it of q.items){
    if(q.editable){const i=el('input');i.value=it;i.setAttribute('aria-label','Text that is sent');inputs.push(i);list.append(i)}
    else list.append(el('div','',it));
  }
  if(q.items.length)d.append(list);d.append(el('p','soft',q.note));
  const no=btn('x',"Don't allow",'plain',()=>finish(false)), yes=btn('check','Allow','main',()=>finish(true));
  const row=el('div','buttons');row.append(no,yes);d.append(row);
  over.addEventListener('abort',gone);d.addEventListener('close',gone);
  d.showModal();no.focus();
}))}
// Links go through the same question, then open in the normal browser.
document.addEventListener('click',e=>{const a=e.target.closest('a[href]');if(a&&!a.download){e.preventDefault();stream('/api/open',{url:a.href}).catch(()=>{})}});

// ---------- files ----------
let pending=[], reading=0;
const words=t=>(t.match(/\S+/g)||[]).length;
function renderFiles(){
  const box=$('files');box.replaceChildren();
  pending.forEach((f,i)=>{const c=el('span','chip'),n=el('b','',f.name);n.title=f.note||'';
    if(f.pic){c.classList.add('photo');c.append(thumb(f,true))}
    c.append(n,el('span','',f.pic?f.w+' × '+f.h:words(f.text).toLocaleString()+' words'+(f.note?' · '+f.note:'')));
    const x=btn('x','','',()=>{pending.splice(i,1);renderFiles()});x.setAttribute('aria-label','Remove '+f.name);c.append(x);box.append(c)});
  if(reading)box.append(el('span','chip','Reading file…'));
  const pics=pending.filter(f=>f.pic).length;
  $('input').placeholder=pics&&pics===pending.length?'Ask about '+(pics>1?'these pictures':'this picture')+', or say what to change in it':pending.length?'What should Similaun+ do with '+(pending.length>1?'these files?':'this file?'):current?.messages.at(-1)?.pics?'Say what to change in the picture, or write something new':'Write a message, paste a text or drop a file';
  updateComposer();
}
function say(text){$('notice').textContent=text;clearTimeout(say.t);if(text)say.t=setTimeout(()=>$('notice').textContent='',9000)}
async function addFiles(files){
  for(const f of files){reading++;renderFiles();
    try{if(f.size>50*1024*1024)throw new Error('"'+f.name+'" is larger than 50 MB.');
      const j=await call('/api/extract?name='+encodeURIComponent(f.name),{method:'POST',body:f});pending.push(j);say('')}
    catch(e){say(e.message)}
    reading--;renderFiles()}
  $('input').focus();
}
$('attach').onclick=()=>$('picker').click();
$('picker').onchange=()=>{addFiles([...$('picker').files]);$('picker').value=''};
// Pictures from the clipboard, such as screenshots. Text that is copied together with a picture stays text.
$('input').addEventListener('paste',e=>{const f=[...e.clipboardData.files];if(!f.length||e.clipboardData.getData('text/plain').trim())return;e.preventDefault();
  addFiles(f.map(x=>x.type.startsWith('image/')?new File([x],'Pasted picture.'+({'image/jpeg':'jpg'}[x.type]||x.type.slice(6)),{type:x.type}):x))});

// ---------- pictures ----------
const picUrls=new Map();
function picUrl(path){if(!picUrls.has(path))picUrls.set(path,api(path).then(async r=>{if(!r.ok||(r.headers.get('content-type')||'').startsWith('application/json'))throw new Error('This picture is no longer in Similaun+.');return URL.createObjectURL(await r.blob())}));return picUrls.get(path)}
function thumb(p,small){
  const b=el('button','shot'),i=el('img');b.type='button';b.title='Enlarge';i.alt=p.name||'Picture';if(!small){i.width=p.w;i.height=p.h}b.append(i);
  picUrl('/api/pics/file?id='+p.pic+(small||p.w*p.h<1?'&small=1':'')).then(u=>i.src=u).catch(e=>b.replaceWith(el('span','soft',e.message)));
  b.onclick=()=>{const d=dialog('zoom'),z=el('img');z.alt=i.alt;d.append(z);d.onclick=()=>d.close();picUrl('/api/pics/file?id='+p.pic).then(u=>z.src=u).catch(()=>d.close());d.showModal()};
  return b;
}
const FORMATS=[['jpg','JPEG'],['png','PNG'],['webp','WebP'],['gif','GIF'],['bmp','BMP'],['tif','TIFF']];
async function savePic(p,kind){
  const file=(p.name||'Picture').replace(/\.(png|jpe?g|jfif|bmp|tiff?|gif|webp|hei[cf]|avif)$/i,'')+'.'+kind;
  if(kind!=='webp'){const r=await api('/api/pics/export?id='+p.pic+'&as='+kind);if(!r.ok||(r.headers.get('content-type')||'').startsWith('application/json'))throw new Error('This picture is no longer in Similaun+.');return saveBlob(r,file)}
  const i=new Image();i.src=await picUrl('/api/pics/file?id='+p.pic);await i.decode(); // Windows cannot write WebP, the window can
  const c=el('canvas');c.width=i.naturalWidth;c.height=i.naturalHeight;c.getContext('2d').drawImage(i,0,0);
  return saveBlob(new Response(await new Promise(r=>c.toBlob(r,'image/webp',.92))),file);
}
function paintPics(node,m){
  for(const p of m.pics){
    const f=el('figure'),bar=el('div','tools');f.append(thumb(p));
    bar.append(icon(el('span','','Save as'),'download'));
    for(const [kind,label] of FORMATS){const b=el('button',kind===p.format?'wish':'',label);b.type='button';b.title='Download as '+label;
      b.onclick=async()=>{b.disabled=true;try{await savePic(p,kind);b.textContent='Saved to Downloads'}catch(e){say(e.message)}setTimeout(()=>{b.textContent=label;b.disabled=false},2200)};bar.append(b)}
    f.append(bar);node.append(f);
  }
  if(m.prompt){const d=el('details');d.append(el('summary','','Description used for the picture'),el('div','',m.prompt));node.append(d)}
}

// ---------- does the message ask for a picture? ----------
let picChoice=null; // null: Similaun+ decides by the words, true or false: the button
const THING='(?:[\\p{L}-]*(?:image|picture|photo|illustration|drawing|painting|logo|poster|sketch|wallpaper|cartoon|banner|portrait|bild|bilder|foto|zeichnung|gemälde|plakat|skizze|grafik|immagine|disegno|illustrazione)s?|icons?|jpe?gs?|png|webp|gif|bmp|tiff?)';
const NOTTHING='(?:description|caption|text|list|table|summary|translation|title|story|email|letter|report|ideas?|prompt|beschreibung|liste|tabelle|zusammenfassung|übersetzung|titel|geschichte|bericht|brief|e-mail|ideen|descrizione|didascalia|testo)';
// Without the picture maker only converting a picture to another format is left.
function pictureMode(){const m=wantedPicture();return canPaint===false&&m!=='convert'?'':m}
function wantedPicture(){
  if(picChoice===false)return '';
  const own=pending.some(f=>f.pic), near=own||!!current?.messages.slice(-4).some(m=>m.pics||m.files?.some(f=>f.pic));
  const t=$('input').value.trim().slice(0,500).replace(/^(?:(?:please|can you|could you|would you|will you|now|then|and|ok|okay|hey|hi|similaun|bitte|kannst du|könntest du|jetzt|dann|und|mal|puoi|per favore)[\s,]+)*/i,'');
  const B='(?![\\p{L}])', is=r=>new RegExp(r,'iu').test(t);
  const wrong=is('^[\\p{L}]+(?:\\s+[\\p{L}]+){0,3}?\\s+'+NOTTHING+B);
  if(near&&is('(?:^|[^\\p{L}])(?:this|it|that|them|picture|image|photo|das|dies\\p{L}*|es|bild|foto)\\s(?:[\\p{L}]+\\s){0,4}(?:as|to|into|in|als|nach|zu)\\s(?:an?\\s|ein\\p{L}*\\s)?(?:jpe?g|png|webp|gif|bmp|tiff?)'+B))return 'convert';
  if(!wrong&&(is('^(?:create|make|draw|generate|paint|design|sketch|illustrate|render|produce|give me|show me|i need|i want|i would like|i\'d like|erstell\\p{L}*|mach\\p{L}*|zeichne\\p{L}*|male?n?|generier\\p{L}*|gestalte\\p{L}*|entw[ie]rf\\p{L}*|erzeuge?\\p{L}*|gib mir|zeig\\p{L}* mir|ich (?:brauche|möchte|will|hätte)|crea|disegna|genera|fammi)'+B+'[^.?!\\n]{0,90}?(?:^|[^\\p{L}-])'+THING+B)&&!(near&&is('^(?:make|mach\\p{L}*|give me|show me|gib mir|zeig\\p{L}* mir)\\s+(?:this|the|it|das|dies\\p{L}*|es)'+B))
    ||is('^(?:mir |uns )?(?:bitte )?(?:ein\\p{L}*|das|mein\\p{L}*)\\s[^.?!\\n]{0,40}?(?:^|[^\\p{L}-])'+THING+B+'[^.!\\n]{0,200}\\s(?:erstellen|machen|zeichnen|malen|generieren|gestalten|entwerfen|erzeugen)[.?!\\s]*$')
    ||is('^(?:draw|paint|sketch|zeichne|male|disegna)\\s+(?!up|out|on|conclusion|attention|from)(?:me\\s|mir\\s|mi\\s)?\\p{L}+')))return own?'edit':'create';
  if(near&&!wrong&&is('^(?:change|make|remove|replace|add|turn|erase|crop|colou?r|recolou?r|brighten|darken|lighten|put|swap|edit|retouch|blur|sharpen|rotate|give (?:it|him|her|them|the)|änder\\p{L}*|mach\\p{L}*|entfern\\p{L}*|ersetz\\p{L}*|füge?|verwandle|färbe?|bearbeite|tausche?|setz\\p{L}*|lösche?|cambia|rimuovi|togli|aggiungi|sostituisci|trasforma)'+B))return 'edit';
  return picChoice?(own?'edit':'create'):'';
}
$('pict').onclick=()=>{picChoice=$('pict').getAttribute('aria-pressed')!=='true';updateComposer();$('input').focus()};

let drag=0;
const hasFiles=e=>e.dataTransfer&&[...e.dataTransfer.types].includes('Files');
addEventListener('dragenter',e=>{if(hasFiles(e)){e.preventDefault();drag++;$('drop').hidden=false}});
addEventListener('dragleave',e=>{if(hasFiles(e)&&--drag<=0){drag=0;$('drop').hidden=true}});
addEventListener('dragover',e=>{if(hasFiles(e))e.preventDefault()});
addEventListener('drop',e=>{if(hasFiles(e)){e.preventDefault();drag=0;$('drop').hidden=true;addFiles([...e.dataTransfer.files])}});

// ---------- saving answers as documents ----------
const docText=m=>m.content.trim()+(m.sources?.length?'\n\n### Sources\n\n'+m.sources.map((s,i)=>`${i+1}. ${s.title||s.url} (${s.url})`).join('\n'):'');
const docTitle=()=>((current&&current.title)||'Similaun+ document').replace(/[\\/:*?"<>|\x00-\x1f]+/g,' ').replace(/\s+/g,' ').trim().slice(0,60).replace(/[. ]+$/,'')||'Similaun+ document';
const savedFiles=[]; // what was saved to Downloads in this session, shown under Outputs
async function saveBlob(r,name){savedFiles.unshift({name,at:new Date(),chat:current?.id});const a=el('a');a.href=URL.createObjectURL(await r.blob());a.download=name;document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(a.href),60000)}
async function saveAs(kind,m,b){
  const label=b.textContent;b.disabled=true;b.textContent='Creating…';
  try{
    const r=await api('/api/export',{method:'POST',body:JSON.stringify({kind,title:docTitle(),text:docText(m)})});
    if(!r.ok)throw new Error('The document could not be created.');
    if((r.headers.get('content-type')||'').startsWith('application/json'))throw new Error((await r.json()).error);
    await saveBlob(r,docTitle()+'.'+kind);
    b.textContent='Saved to Downloads';
  }catch(e){say(e.message);b.textContent='Not saved'}
  setTimeout(()=>{b.textContent=label;b.disabled=false},2500);
}
function answerTools(bar,m){
  for(const [kind,label,sign] of [['docx','Word','doc'],['pdf','PDF','pdf'],['html','HTML','html'],['pptx','PowerPoint','slides']]){const b=btn(sign,label,'',()=>saveAs(kind,m,b));b.title='Download as '+label;bar.append(b)}
  if(google.enabled){const b=btn('cloud','Google Docs','',async()=>{b.disabled=true;let link='';
    try{await stream('/api/google/save',{title:docTitle(),text:docText(m)},e=>{if(e.type==='saved')link=e.value});b.replaceWith(Object.assign(el('a','','Saved, open in Google Docs'),{href:link}))}
    catch(e){say(e.message);b.disabled=false}});bar.append(b)}
  if(google.enabled&&google.mail){
    // With a mail in this chat, the draft becomes a reply to the last one added.
    const at=current?current.messages.indexOf(m):-1,reply=current?.messages.slice(0,at<0?undefined:at).flatMap(x=>x.files||[]).filter(f=>f.mail).at(-1)?.mail||null;
    const b=btn('mail',reply?'Gmail reply draft':'Gmail draft','',async()=>{b.disabled=true;let link='';
      try{await stream('/api/google/maildraft',{text:m.content.trim(),title:docTitle(),reply},e=>{if(e.type==='saved')link=e.value});b.replaceWith(Object.assign(el('a','','Saved, open your drafts'),{href:link}))}
      catch(e){say(e.message);b.disabled=false}});b.title='Saves this answer as a draft. Nothing is sent';bar.append(b)}
}

// ---------- notes about the user, internet log ----------
$('memory').onclick=async()=>{
  const d=dialog('panel'),t=el('textarea');t.setAttribute('aria-label','Notes about you');
  try{t.value=(await call('/api/memory')).text}catch(e){say(e.message);return}
  d.append(el('h2','','About me'),el('p','soft','Similaun+ reads these notes when it writes for you, but not for translations. Replace the parts in [square brackets] with your own words: they are only examples and are never used. The notes stay on this computer and are never used for a web search. Only the first 2,700 characters count.'),t);
  const row=el('div','buttons'),count=el('span','soft');const n=()=>count.textContent=t.value.length.toLocaleString()+' characters';t.oninput=n;n();
  row.append(count,btn('x','Cancel','plain',()=>d.close()),btn('save','Save','main',async()=>{try{await call('/api/memory',{method:'POST',body:t.value});d.close();say('Your notes are saved.')}catch(e){count.textContent=e.message}}));
  d.append(row);d.showModal();t.setSelectionRange(0,0);t.scrollTop=0;
};
$('netlog').onclick=async()=>{
  const d=dialog('panel');let lines=[];try{lines=await call('/api/log')}catch{}
  d.append(el('h2','','Internet log'),el('p','soft','Everything Similaun+ did online or asked you about, newest first.'),el('pre','',lines.length?lines.join('\n'):'Similaun+ has never been online.'));
  const row=el('div','buttons');row.append(btn('x','Close','plain',()=>d.close()));d.append(row);d.showModal();
};

// ---------- about the author ----------
// The text comes from About-the-author.txt: lines like "Name: ..." at the top, then the text, where "## " starts a section. Lines starting with // are notes and are not shown.
const showAuthor=async()=>{
  let a;try{a=await call('/api/author')}catch(e){say(e.message);return}
  const head={},body=[];let top=true;
  for(const line of (a.text||'').replace(/\r/g,'').split('\n')){
    if(/^\s*\/\//.test(line))continue;
    const m=top&&line.match(/^(Name|Headline|Location|LinkedIn|GitHub|Reddit|YouTube|Instagram|Facebook):\s*(.*)$/i);
    if(m){head[m[1].toLowerCase()]=m[2].trim();continue}
    if(top&&!line.trim())continue;top=false;body.push(line)}
  const d=dialog('panel author'),who=el('div','who'),name=head.name||'The author';
  let face;if(a.photo){face=el('img','photo');face.src='/author.jpg?v='+a.stamp;face.alt=name}else{face=el('div','photo initials',name.replace(/[^\p{L}\s]/gu,'').trim().split(/\s+/).map(w=>w[0]||'').join('').slice(0,2).toUpperCase());face.setAttribute('aria-hidden','true')}
  const card=el('div');card.append(el('h2','',name));if(head.headline)card.append(el('p','headline',head.headline));if(head.location)card.append(el('p','soft',head.location));
  const LINKS=[['linkedin','LinkedIn',/^https:\/\/(www\.)?linkedin\.com\//],['github','GitHub',/^https:\/\/github\.com\//],['reddit','Reddit',/^https:\/\/(www\.)?reddit\.com\//],['youtube','YouTube',/^https:\/\/(www\.)?youtube\.com\//],['instagram','Instagram',/^https:\/\/(www\.)?instagram\.com\//],['facebook','Facebook',/^https:\/\/(www\.)?facebook\.com\//]];
  const links=el('div','links');for(const [k,label,ok] of LINKS)if(ok.test(head[k]||'')){const l=el('a','pill',label);l.href=head[k];l.dataset.icon='link';links.append(l)}if(links.children.length)card.append(links);
  who.append(face,card);d.append(who);
  const text=el('div','text');text.innerHTML=body.join('\n').trim()?md(body.join('\n')):'<p class="soft">No text yet.</p>';d.append(text);
  d.append(el('p','soft hobby','Similaun+ is and will stay a spare-time project. I don’t offer active support, but I’m always happy to get feedback for future updates.'));
  const row=el('div','buttons');
  if(a.editable){const f=btn('pen','Edit the text','plain',async()=>{try{await call('/api/author/edit',{method:'POST'});say('The text opens in Notepad. Save it there, then open About the author again.')}catch(e){say(e.message)}});f.title=a.file;row.append(f)}
  row.append(btn('x','Close','main',()=>d.close()));d.append(row);d.showModal();
};

// ---------- the panel on the right: environment and outputs ----------
let memChars=null,memAt=0;
function showPane(on){$('pane').hidden=!on;$('paneBtn').setAttribute('aria-expanded',on);$('paneBtn').title=on?'Close environment and outputs':'Show environment and outputs';localStorage.pane=on?'open':'closed';if(on)renderPane()}
$('paneBtn').onclick=()=>showPane($('pane').hidden);$('paneX').onclick=()=>showPane(false);
function goTo(i){const n=$('thread').children[i];if(!n)return;n.scrollIntoView({behavior:'smooth',block:'start'});n.classList.remove('found');void n.offsetWidth;n.classList.add('found')}
const plain=s=>s.replace(/```[\s\S]*?```/g,' ').replace(/[#*_>`|\[\]]+/g,' ').replace(/\s+/g,' ').trim();
function renderPane(envOnly){
  if($('pane').hidden)return;
  const row=(sign,label,value,cls,fn)=>{const r=icon(el(fn?'button':'div','envrow'+(cls?' '+cls:'')),sign);if(fn){r.type='button';r.onclick=fn}r.append(el('b','',label),el('span','',value));return r};
  const last=typeof samples!=='undefined'?samples.at(-1):null,state=$('state').textContent;
  const load=last?' · GPU '+Math.round(last[2])+' %, VRAM '+Math.round(last[4])+' %, CPU '+Math.round(last[1])+' %':'';
  if(Date.now()-memAt>30000){memAt=Date.now();call('/api/memory').then(r=>{memChars=r.used!=null?r.used:(r.text||'').trim().length;renderPane(true)}).catch(()=>{})}
  const mode=pictureMode(),env=[
    row('chip','Writing','DeepSeek-R1 8B, on this computer'),
    row('image','Pictures',canPaint===false?'Qwen3-VL 8B looks at them. Making pictures needs a stronger computer':'Qwen3-VL 8B looks at them, FLUX.2 klein 4B makes them'),
    row('gauge','This computer',state+load,/running/i.test(state)?'on':/not|closed|could/i.test(state)?'bad':'',()=>showDashboard(true)),
    row('globe','Web',webChoice===true?'On: searches for every message':webChoice===false?'Off in this chat':'Off. Asks first when your words ask for a search',webChoice===true?'on':'',()=>$('web').click()),
    row('shield','Careful',think?'On: thinks first, more accurate':'Off: answers at once',think?'on':'',()=>setThink(!think)),
    canPaint===false?row('image','Picture','This computer is not powerful enough to make pictures','bad'):row('image','Picture',mode?{create:'Will make a picture',edit:'Will change the picture',convert:'Will convert the picture'}[mode]:picChoice===false?'Off in this chat':'Automatic, when you ask for one',mode?'on':'',()=>$('pict').click()),
    row('cloud','Google',!google.connected?'Not connected':google.enabled?'On'+(google.account?', '+google.account:''):'Switched off',!google.connected||!google.enabled?'bad':'on',()=>$('google').onclick()),
    row('user','About me',memChars==null?'…':memChars?memChars.toLocaleString()+' characters, used when writing':'Not filled in yet','',()=>$('memory').onclick())];
  const msgs=current?.messages||[],files=msgs.filter(m=>m.role==='user').flatMap(m=>m.files||[]).concat(pending);
  const inputs=row('clip','Files in this chat',files.length?files.length+(files.length>1?' files':' file'):'None yet');
  if(files.length){const ul=el('ul','envlist');for(const f of files)ul.append(el('li','',(f.pic?'Picture: ':'')+f.name+(f.pic?'':' · '+words(f.text||'').toLocaleString()+' words')));inputs.append(ul)}
  const sources=msgs.flatMap(m=>m.sources||[]).filter((s,i,a)=>a.findIndex(x=>x.url===s.url)===i);
  const web=row('link','Web sources',sources.length?sources.length+(sources.length>1?' pages read':' page read'):'None in this chat');
  if(sources.length){const ul=el('ul','envlist');for(const s of sources){const li=el('li'),a=el('a','',s.title||s.url);if(/^https?:/.test(s.url))a.href=s.url;a.title=s.url;li.append(a);ul.append(li)}web.append(ul)}
  $('env').replaceChildren(...env,inputs,web);
  if(envOnly)return;
  const outs=[],answers=msgs.map((m,i)=>[m,i]).filter(([m])=>m.role==='assistant'&&!m.status);
  const pics=answers.flatMap(([m,i])=>(m.pics||[]).map(p=>[p,i]));
  if(pics.length){const g=el('div','outpics');for(const [p] of pics)g.append(thumb(p,true));outs.push(row('image','Pictures',pics.length+(pics.length>1?' pictures':' picture')+', click to enlarge'),g)}
  let n=0;
  for(const [m,i] of answers){if(!m.content?.trim())continue;n++;
    const r=el('div','outrow'),go=el('button','go',(plain(m.content).slice(0,80))||'Answer');go.type='button';go.title='Show this answer';go.onclick=()=>goTo(i);
    const mini=el('div','mini');for(const [kind,label,sign] of [['docx','Word','doc'],['pdf','PDF','pdf'],['html','HTML','html']]){const b=btn(sign,label,'',()=>saveAs(kind,m,b));b.title='Download as '+label;mini.append(b)}
    const c=btn('copy','Copy','',async()=>{await navigator.clipboard.writeText(m.content.trim());c.textContent='Copied';setTimeout(()=>c.textContent='Copy',1500)});mini.append(c);
    r.append(el('div','soft','Answer '+n),go,mini);outs.push(r)}
  const saved=savedFiles.filter(f=>!current||f.chat===current.id);
  if(saved.length){const two=x=>String(x).padStart(2,'0'),s=row('download','Saved to Downloads',saved.length+(saved.length>1?' files':' file')+' in this session'),ul=el('ul','envlist');
    for(const f of saved)ul.append(el('li','',two(f.at.getHours())+':'+two(f.at.getMinutes())+'  '+f.name));s.append(ul);outs.push(s)}
  $('outs').replaceChildren(...(outs.length?outs:[el('p','none',current?'Nothing yet. Answers, pictures and downloads of this chat appear here.':'Start a chat: its answers, pictures and downloads appear here.')]));
}
setInterval(()=>renderPane(true),5000);

// ---------- settings ----------
(()=>{
  const menu=$('menu'),open=$('settings'),root=document.documentElement;
  const choice=(id,key,normal,list)=>{const box=$(id),mark=()=>[...box.children].forEach(b=>{const on=b.value===(localStorage[key]||normal);b.setAttribute('aria-checked',on)});
    for(const [value,label,sign] of list){const b=btn(sign,label,'',()=>{localStorage[key]=value;if(value===normal)delete root.dataset[key];else root.dataset[key]=value;mark();updateComposer()});b.value=value;b.setAttribute('role','radio');box.append(b)}
    if(localStorage[key]&&localStorage[key]!==normal)root.dataset[key]=localStorage[key];mark()};
  choice('look','look','auto',[['auto','Auto','half'],['light','Bright','sun'],['dark','Dark','moon']]);
  choice('size','size','normal',[['small','Small','small'],['normal','Normal','medium'],['large','Large','large']]);
  const entry=(sign,label,fn,hint)=>{const b=btn(sign,label,'entry',fn);if(hint)b.append(el('small','',hint));return b},away=fn=>()=>{menu.hidePopover();fn()};
  $('mgoogle').append(entry('folder','Files, mail and photos',away(()=>$('google').onclick())));
  const moving=entry('wave','Moving icons',()=>{localStorage.moving=localStorage.moving==='off'?'on':'off';moving.setAttribute('aria-checked',localStorage.moving!=='off')});moving.setAttribute('role','switch');moving.setAttribute('aria-checked',localStorage.moving!=='off');
  const dance=entry('music','Dancing clown',()=>{localStorage.dance=localStorage.dance==='off'?'on':'off';if(localStorage.dance==='off')dancer.stop();dance.setAttribute('aria-checked',localStorage.dance!=='off')},'every few minutes');dance.setAttribute('role','switch');dance.setAttribute('aria-checked',localStorage.dance!=='off');
  const free=entry('chip','Free the graphics card',async()=>{
    if(busy){menu.hidePopover();say('Similaun+ is still working. Please wait for the answer first.');return}
    free.disabled=true;try{await call('/api/free',{method:'POST'});menu.hidePopover();say('The graphics card is free, for example for a game. Your next message takes a few seconds longer to start.')}catch(e){menu.hidePopover();say(e.message)}free.disabled=false});
  $('mmore').append(entry('user','About me',away(()=>$('memory').onclick())),entry('list','Internet log',away(()=>$('netlog').onclick())),entry('author','About the author',away(()=>showAuthor())),entry('gauge','System Dashy',away(()=>showDashboard($('load').hidden))),entry('panel','Environment and outputs',away(()=>showPane($('pane').hidden))),
    entry('save','Open my data folder',away(async()=>{try{await call('/api/folder',{method:'POST'})}catch(e){say(e.message)}}),'for backups'),entry('grid','Performance',away(()=>showPerformance()),'graphics card'),entry('info','Welcome tour',away(()=>tour.start()),'7 steps'),free,moving,dance,entry('star','Play Similaun+',away(()=>game.open()),'1-minute game'));
  open.onpointerdown=()=>{open.was=menu.matches(':popover-open')};open.onclick=()=>{if(open.was)menu.hidePopover();else menu.showPopover();open.was=false}; // a second click closes the menu
  menu.addEventListener('toggle',e=>{const on=e.newState==='open';open.setAttribute('aria-expanded',on);if(!on)return;
    const r=open.getBoundingClientRect();menu.style.left=Math.max(12,Math.min(r.left,innerWidth-menu.offsetWidth-12))+'px';menu.style.top=Math.max(12,r.top-menu.offsetHeight-8)+'px'});
})();

// ---------- performance: templates for the graphics card, details behind them ----------
async function showPerformance(){
  let p;try{p=await call('/api/performance')}catch(e){say(e.message);return}
  const d=dialog('panel perf'),list=el('div','tpls'),cur={...p};cur.template=p.template;
  const hw=(p.gpu?p.gpu+', '+p.vramGb+' GB':'No NVIDIA graphics card found')+' · '+p.ramGb+' GB memory · '+p.cores+' processor threads';
  d.append(el('h2','','Performance'),el('p','soft','Choose the template that fits this computer. Detected: '+hw+'.'));
  const fields={};
  const num=(key,label,min,max,step,hint)=>{const r=el('label','row'),i=el('input');i.type='number';i.min=min;i.max=max;i.step=step;i.value=cur[key];
    i.oninput=()=>{cur[key]=+i.value;if(key==='eyeLayers')cur.eyeLayersLong=Math.round(+i.value*.78);cur.template='custom';mark()};fields[key]=i;
    const t=el('span');t.append(el('b','',label));if(hint)t.append(el('small','',hint));r.append(t,i);return r};
  const mark=()=>{[...list.children].forEach(b=>b.setAttribute('aria-checked',b.value===cur.template));own.hidden=cur.template!=='custom'};
  for(const t of p.templates){const b=el('button','tpl');b.type='button';b.value=t.id;b.setAttribute('role','radio');
    const h=el('b','',t.label);if(t.id===p.recommended)h.append(el('span','tag','Recommended'));b.append(h,el('small','',t.hint));
    b.onclick=()=>{Object.assign(cur,{template:t.id,layers:t.layers,context:t.context,eyeLayers:t.eye,eyeLayersLong:t.eyeLong,threads:t.threads,limit:80});
      for(const k in fields)if(k!=='model')fields[k].value=cur[k];mark()};list.append(b)}
  list.setAttribute('role','radiogroup');list.setAttribute('aria-label','Templates');
  const own=el('p','soft','Your own settings, see Details.');
  const det=el('details','more'),body=el('div','fine');det.append(el('summary','','Details'),body);
  const ms=el('select');for(const m of ['1.5b','8b','14b']){const o=el('option','',m+(p.models.includes(m)?'':' (not downloaded)'));o.value=m;o.disabled=!p.models.includes(m)&&m!==p.model;ms.append(o)}
  ms.value=p.model;ms.onchange=()=>cur.model=ms.value;fields.model=ms;
  const mr=el('label','row'),mt=el('span');mt.append(el('b','','Text model (DeepSeek-R1)'),el('small','','8b fits most computers. 14b writes better, needs 12 GB or more.'));mr.append(mt,ms);
  body.append(mr,num('layers','Model layers on the graphics card',0,99,1,'0 means everything on the processor'),num('eyeLayers','Layers for reading pictures',0,99,1),
    num('threads','Processor threads',1,64,1),num('limit','Load limit in %',50,100,5,'for processor and graphics card'),num('context','Context size (tokens)',8192,16384,1024,'how much text it keeps in view'));
  d.append(list,own,det);mark();
  const msg=el('span','soft'),row=el('div','buttons'),save=btn('save','Save','main',async()=>{
    save.disabled=true;msg.textContent=cur.model!==p.model?'Changing the text model, this takes a moment…':'Saving…';
    try{const r=await call('/api/performance',{method:'POST',body:JSON.stringify(cur)});d.close();
      say('Saved. Your next message uses the new settings.'+(r.restart?' The new load limit applies after Similaun+ is opened again.':''))}
    catch(e){msg.textContent=e.message;save.disabled=false}});
  row.append(msg,btn('x','Cancel','plain',()=>d.close()),save);d.append(row);d.showModal();
}

// ---------- computer charts ----------
// Readings arrive every 2 s and are drawn in 20 s steps:
// the line is the average of a step, the shaded area reaches up to its highest reading.
const SPAN=3600000, STEP=20000, COLS=SPAN/STEP, NS='http://www.w3.org/2000/svg';
let samples=[], hover=null;
const svgEl=(tag,cls)=>{const e=document.createElementNS(NS,tag);if(cls)e.setAttribute('class',cls);return e};
const meters=[['CPU',1,'%'],['GPU',2,'%'],['RAM',3,'%'],['VRAM',4,'%']].map(([name,k,unit])=>{
  const box=el('div','meter'),head=el('div'),label=el('span'),svg=svgEl('svg'),add=(tag,cls)=>{const e=svgEl(tag,cls);svg.append(e);return e};
  head.append(el('b','',name),label);box.append(head,svg);$('meters').append(box);
  svg.setAttribute('viewBox',`0 0 ${COLS} 100`);svg.setAttribute('preserveAspectRatio','none');svg.setAttribute('role','img');
  add('path','grid').setAttribute('d',[25,50,75].map(y=>`M0 ${y}H${COLS}`).join('')+[1,2,3,4,5].map(x=>`M${x*COLS/6} 0V100`).join(''));
  const m={k,unit,name,label,svg,head,peak:add('path','peak'),avg:add('path','avg'),cross:add('line','cross')};
  m.cross.setAttribute('y1',0);m.cross.setAttribute('y2',100);
  svg.onpointermove=e=>{const r=svg.getBoundingClientRect();hover={m,col:Math.max(0,Math.min(COLS-1,Math.floor((e.clientX-r.left)/r.width*COLS)))};drawLoad()};
  svg.onpointerleave=()=>{hover=null;drawLoad()};
  return m;
});
// Temperature gauge from 20 to 100 degrees; everything above HOT is marked red.
const HOT=82, arc=(a,b)=>{const p=t=>{const w=Math.PI*(1-(Math.max(20,Math.min(100,t))-20)/80);return (50+40*Math.cos(w)).toFixed(2)+' '+(50-40*Math.sin(w)).toFixed(2)};return b>a?`M${p(a)}A40 40 0 0 1 ${p(b)}`:''};
const temp=(()=>{
  const box=$('temp'),svg=svgEl('svg'),add=(tag,cls)=>{const e=svgEl(tag,cls);svg.append(e);return e};
  svg.setAttribute('viewBox','0 0 100 56');svg.setAttribute('role','img');
  add('path','track').setAttribute('d',arc(20,HOT));add('path','zone').setAttribute('d',arc(HOT,100));
  const value=add('path','value'),over=add('path','over'),w=Math.PI*(1-(HOT-20)/80),text=add('text');
  add('path','mark').setAttribute('d',`M${50+32*Math.cos(w)} ${50-32*Math.sin(w)}L${50+49*Math.cos(w)} ${50-49*Math.sin(w)}`);
  text.setAttribute('x',50);text.setAttribute('y',50);box.append(svg,el('b','','GPU temp'));box.title='Red above '+HOT+' °C';
  return t=>{const hot=t>HOT;box.classList.toggle('hot',hot);box.lastChild.textContent=hot?'GPU too hot':'GPU temp';text.textContent=t<0?'–':t+' °C';
    value.setAttribute('d',arc(20,Math.min(t,HOT)));over.setAttribute('d',arc(HOT,t));
    svg.setAttribute('aria-label',t<0?'GPU temperature: no reading':`GPU temperature ${t} °C${hot?', above the '+HOT+' °C limit':''}`)};
})();
function drawLoad(){
  const first=Math.floor(Date.now()/STEP)-COLS+1, last=samples.at(-1), fresh=last&&Date.now()-last[0]<15000;
  temp(fresh?last[6]:-1);
  let axis='';
  for(const m of meters){
    const cols=Array(COLS), now=fresh?last[m.k]:-1;
    for(const s of samples){const v=s[m.k],i=Math.floor(s[0]/STEP)-first;if(v<0||i<0||i>=COLS)continue;const c=cols[i]??={sum:0,n:0,max:0};c.sum+=v;c.n++;c.max=Math.max(c.max,v)}
    let line='',area='',i=0;
    while(i<COLS){ // times without readings stay empty instead of being bridged
      if(!cols[i]){i++;continue}
      const from=i,pts=[];while(i<COLS&&cols[i]){pts.push([i+.5,100-cols[i].sum/cols[i].n,100-Math.min(100,cols[i].max)]);i++}
      pts.unshift([from,pts[0][1],pts[0][2]]);pts.push([i,pts.at(-1)[1],pts.at(-1)[2]]);
      line+='M'+pts.map(p=>p[0]+' '+p[1].toFixed(1)).join('L');
      area+=`M${from} 100L`+pts.map(p=>p[0]+' '+p[2]).join('L')+`L${i} 100Z`;
    }
    m.avg.setAttribute('d',line);m.peak.setAttribute('d',area);
    m.cross.style.display=hover?'':'none';
    let text=now<0?'no reading':now+' '+m.unit;
    if(hover){
      m.cross.setAttribute('x1',hover.col+.5);m.cross.setAttribute('x2',hover.col+.5);
      const c=cols[hover.col];text=c?Math.round(c.sum/c.n)+' '+m.unit:'–';
      if(hover.m===m)axis=new Date((first+hover.col)*STEP).toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'})+' · '+m.name+(c?` average ${Math.round(c.sum/c.n)}, peak ${c.max} ${m.unit}`:': no data');
    }
    m.label.textContent=text;
    const all=cols.filter(Boolean),n=all.reduce((a,c)=>a+c.n,0);
    m.svg.setAttribute('aria-label',n?`${m.name}: ${now<0?'no current reading':now+' '+m.unit+' now'}, average ${Math.round(all.reduce((a,c)=>a+c.sum,0)/n)}, peak ${Math.max(...all.map(c=>c.max))} ${m.unit} in the last 60 minutes`:`${m.name}: no readings yet`);
  }
  $('axis').replaceChildren(...(axis?[el('span','',axis)]:[el('span','','60 minutes ago'),el('span','','Now')]));
}
async function readLoad(){
  try{samples.push(...await call('/api/load?since='+(samples.at(-1)?.[0]||0)))}catch{}
  const t=Date.now()-SPAN-STEP;samples=samples.filter(s=>s[0]>t);drawLoad();setTimeout(readLoad,2000);
}
async function readDisks(){
  try{
    const j=await call('/api/disks');
    const total=j.disks.reduce((a,d)=>a+d.total,0),free=j.disks.reduce((a,d)=>a+d.free,0),used=1-free/total,pct=Math.round(used*100);
    const a=used*2*Math.PI,svg=svgEl('svg'),rest=svgEl('circle','free'),slice=svgEl('path','used');
    svg.setAttribute('viewBox','-1 -1 2 2');svg.setAttribute('role','img');svg.setAttribute('aria-label',`Drives: ${pct} % used`);
    rest.setAttribute('r','1');slice.setAttribute('d',`M0 0L0 -1A1 1 0 ${a>Math.PI?1:0} 1 ${Math.sin(a).toFixed(4)} ${(-Math.cos(a)).toFixed(4)}Z`);svg.append(rest,slice);
    const t=el('div');t.append(el('div','',''));t.firstChild.append(el('b','','Drives '),pct+' % used');
    for(const d of j.disks){const g=d.free/2**30;t.append(el('div','',`${d.name} ${Math.floor(100*(1-d.free/d.total))} %, ${g<10?g.toFixed(1):Math.round(g)} GB free`))}
    $('disks').replaceChildren(svg,t);
  }catch{}
  setTimeout(readDisks,30000);
}

// ---------- showing and hiding the dashboard ----------
function showDashboard(on){$('load').hidden=!on;$('dash').setAttribute('aria-expanded',on);$('dash').title=on?'Close System Dashy':'Open System Dashy'}
$('dash').onclick=()=>showDashboard($('load').hidden);
showDashboard(false); // always closed at the start

// The edge of the left panel: drag it, use the arrow keys, or double-click for the normal width.
const grip=$('grip'), panel=document.querySelector('aside'), NORMAL=304;
function setWidth(w){
  w=Math.round(Math.max(240,Math.min(600,innerWidth-440,+w||NORMAL)));
  document.documentElement.style.setProperty('--side-width',w+'px');grip.setAttribute('aria-valuenow',w);return w;
}
grip.onpointerdown=e=>{
  if(e.button)return;
  const from=e.clientX-panel.offsetWidth;let w=0;
  grip.setPointerCapture(e.pointerId);document.body.classList.add('sizing');
  grip.onpointermove=m=>{w=setWidth(m.clientX-from)};
  grip.onlostpointercapture=()=>{grip.onpointermove=null;document.body.classList.remove('sizing');if(w)localStorage.panelWidth=w};
};
grip.ondblclick=()=>{localStorage.removeItem('panelWidth');setWidth(NORMAL)};
grip.onkeydown=e=>{const step={ArrowLeft:-16,ArrowRight:16}[e.key];if(step){e.preventDefault();localStorage.panelWidth=setWidth(panel.offsetWidth+step)}};
// In a small window the panel shrinks by itself (see the style sheet) and gets its width back later.
document.documentElement.style.setProperty('--side-width',(+localStorage.panelWidth||NORMAL)+'px');grip.setAttribute('aria-valuenow',panel.offsetWidth);
new ResizeObserver(()=>updateComposer()).observe(document.querySelector('main')); // the text box fits its height to the new width

renderFiles();readLoad();readDisks();loadGoogle();ping();setInterval(ping,10000);
showPane(localStorage.pane?localStorage.pane==='open':innerWidth>=1300);
render();$('input').focus();
api('/api/chats').then(r=>r.json()).then(c=>{const ids=new Set(chats.map(x=>x.id));chats.push(...c.filter(x=>!ids.has(x.id)));renderList()}).catch(()=>{});
