// Everything that moves for fun: the icons under the mouse and the jelly logo.

// ---------- icons ----------
// An icon is cut into its strokes (0, 1, 2 ... in the order of ICONS). Each entry: strokes ('*' = all together), turning point, pictures of the movement, time, delay.
// Every movement ends in the normal shape, so the icon can simply change back afterwards.
const MOVES=(()=>{
  const t=(...f)=>f.map(x=>({transform:x||'none'})), O='12 12';
  const draw=[{strokeDashoffset:1.01,opacity:0},{opacity:1,offset:.1},{strokeDashoffset:0,opacity:1}];
  const flash=[{strokeDashoffset:1.01,opacity:0},{opacity:1,offset:.1},{strokeDashoffset:0,opacity:1,offset:.6},{strokeDashoffset:0,opacity:0}];
  const blink=[{opacity:0},{opacity:1},{opacity:1},{opacity:0}];
  return{
    bolt:[['*',O,t('','translateY(-3px) scale(1.15) rotate(-8deg)','translateY(1px) rotate(4deg)',''),650]],
    author:[[[0],O,t('','rotate(-8deg) scale(1.06)','rotate(5deg)',''),800],[[1,2],O,t('','translateY(-2.5px)','translateY(1px)',''),700,80],[[3,4],O,t('','translateX(3px)','translateX(-1px)',''),700,160]],
    panel:[[[1],O,t('','translateX(-4px)','translateX(1.5px)',''),800],[[0],O,t('','scaleX(1.06)','scaleX(.97)',''),800]],
    gear:[[[0],O,t('','rotate(225deg)','rotate(180deg)'),900],[[1],O,t('','scale(.55)','scale(1.25)',''),900]],
    sun:[[[1,2,3,4,5,6,7,8],O,t('','rotate(90deg) scale(1.15)','rotate(90deg)'),900],[[0],O,t('','scale(.7)','scale(1.15)',''),900]],
    moon:[['*','12 12',t('','rotate(-28deg)','rotate(16deg)','rotate(-6deg)',''),1000]],
    half:[['*',O,t('','rotate(180deg)','rotate(360deg)'),1000]],
    small:[['*','12 18',t('','scale(.6)','scale(1.1)',''),600]],medium:[['*','12 19',t('','scaleY(.75)','scaleY(1.12)',''),600]],large:[['*','12 21',t('','scale(.75)','scale(1.12)',''),700]],
    wave:[['*',O,t('','translateX(-4px) scaleY(1.3)','translateX(4px) scaleY(.6)',''),900]],
    chip:[[[0],O,t('','scale(.8)','scale(1.1)',''),700],[[1,2],O,t('','translateY(-1.5px)','',''),700],[[3,4],O,t('','translateY(1.5px)','',''),700],[[5,6],O,t('','translateX(-1.5px)','',''),700],[[7,8],O,t('','translateX(1.5px)','',''),700]],
    plus:[['*',O,t('','rotate(200deg) scale(1.25)','rotate(360deg)'),700]],
    chat:[['*','5 20',t('','rotate(-7deg) scale(1.06)','rotate(4deg)',''),900],['a',O,blink,800],['b',O,blink,800,140],['c',O,blink,800,280]],
    trash:[[[0,4],'20 7',t('','translateY(-1px) rotate(24deg)','translateY(-1px) rotate(20deg)','rotate(-3deg)',''),800],[[1,2,3],'12 20',t('','','scaleY(.92)',''),800]],
    user:[[[1],'12 12',t('','rotate(-16deg)','rotate(16deg)','rotate(-6deg)',''),900],[[0],'12 21',t('','scaleY(1.12)',''),900]],
    list:[0,1,2].map(i=>[[i],O,draw,450,i*150]).concat([3,4,5].map(i=>[[i],O,t('','translateX(-2px)',''),350,(i-3)*150])),
    cloud:[['*',O,t('','translateX(3px)','translate(-3px,-1px)','translateX(1px)',''),1200]],
    power:[[[0],O,t('','translateY(4px)','translateY(-1px)',''),600],[[1],O,draw,600,200]],
    clip:[['*','16 4',t('','rotate(-24deg)','rotate(18deg)','rotate(-10deg)','rotate(5deg)',''),1000]],
    globe:[[[2],O,t('','scaleX(0)','scaleX(-1)','scaleX(0)','scaleX(1)','scaleX(0)','scaleX(-1)'),1200,0,'linear']],
    shield:[[[0],O,t('','scale(.86)','scale(1.08)',''),700],[[1],O,draw,450,250]],
    send:[['*',O,[{transform:'none',easing:'ease-in'},{transform:'translateY(-25px)',offset:.45},{transform:'translateY(25px)',offset:.4501,easing:'ease-out'},{transform:'none'}],750]],
    stop:[['*',O,t('','scale(.7)','scale(1.12)','scale(.9)',''),800]],
    copy:[[[0],O,t('','translate(-5px,-5px)',''),700]],
    doc:[[[2],O,draw,400,50],[[3],O,draw,350,420]],
    pdf:[[[2,3],O,t('','translateY(-3px)','translateY(2.5px)','translateY(-1px)',''),800]],
    html:[[[2],O,t('','translateX(-2.5px)','translateX(1px)',''),700],[[3],O,t('','translateX(2.5px)','translateX(-1px)',''),700]],
    translate:[[[0,1,2,3],'8 8',t('','translate(8px,7px) scale(.8)','translate(8px,7px) scale(.8)',''),1100],[[4,5],'17 16',t('','translate(-8px,-8px) scale(.8)','translate(-8px,-8px) scale(.8)',''),1100]],
    translateBack:[[[0,1,2,3],'8 14',t('','translateY(-3px) rotate(-8deg)','',''),800],[[4,5],'16 21',t('','','translateY(-4px) rotate(10deg)',''),800]],
    spark:[[[0],'11 12',t('','rotate(90deg) scale(.6)','rotate(180deg) scale(1.1)','rotate(180deg)'),900],[[1,2],'19 5',t('','scale(0)','scale(1.6)','scale(.6)',''),900]],
    mail:[[[1],'12 7',t('','scaleY(-.8)','scaleY(-.8)',''),900]],
    check:[['*',O,draw,500]],
    x:[[[0],O,draw,260],[[1],O,draw,260,220]],
    save:[[[1],O,t('','translateX(3px)','translateX(-1.5px)',''),700],[[2],'12 20',t('','scaleY(.15)','scaleY(.15)',''),800]],
    link:[[[0],O,t('','translate(3px,-3px)','translate(-1px,1px)',''),700],[[1],O,t('','translate(-3px,3px)','translate(1px,-1px)',''),700]],
    unlink:[[[0],O,t('','translate(2.5px,-2.5px) rotate(12deg)','translate(2.5px,-2.5px) rotate(12deg)',''),1000],[[1],O,t('','translate(-2.5px,2.5px) rotate(12deg)','translate(-2.5px,2.5px) rotate(12deg)',''),1000],[[2],O,draw,400]],
    search:[['*',O,t('','translate(-3px,-2px)','translate(1px,-4px)','translate(3px,0)','translate(0,2px)',''),1000]],
    image:[['a','16 9',[{transform:'translateY(11px) scale(1.5)'},{transform:'translateY(0) scale(1.5)',offset:.65},{transform:'scale(1.5)',offset:.8},{transform:'none'}],1300,0,'ease-out']],
    slides:[['a',O,flash,1200],['b',O,flash,1200,130],['c',O,flash,1200,260]],
    sheet:[[[1],O,draw,350],[[2],O,draw,350,180],[[3],O,draw,350,360]],
    download:[[[0,1],O,[{transform:'translateY(-12px)',opacity:0},{transform:'translateY(1.5px)',opacity:1},{transform:'translateY(-2px)'},{transform:'none'}],750],[[2],O,t('','translateY(1.5px)','',''),750]],
    upload:[[[0,1],O,[{transform:'none'},{transform:'translateY(2px)'},{transform:'translateY(-9px)',opacity:0},{transform:'translateY(6px)',opacity:0},{transform:'none',opacity:1}],900]],
    folder:[['*','12 19',t('','skewX(-14deg) scaleY(.82)','skewX(-14deg) scaleY(.82)','skewX(3deg)',''),800]],
    clock:[[[1],O,t('','rotate(360deg)'),900,0,'ease-in-out']],
    star:[['*','12 12.5',t('','rotate(-20deg) scale(.8)','rotate(90deg) scale(1.2)','rotate(72deg)'),800]],
    grid:[[0,'7.5 7.5'],[1,'16.5 7.5'],[3,'16.5 16.5'],[2,'7.5 16.5']].map(([i,at],n)=>[[i],at,t('','scale(.3)','scale(1.12)',''),500,n*110]),
    back:[[[1],O,t('','translateX(-3.5px)','translateX(1px)',''),600],[[0],'19 12',t('','scaleX(1.25)','scaleX(.92)',''),600]],
    gauge:[[[1],'12 14',t('','rotate(-95deg)','rotate(35deg)','rotate(-12deg)',''),1200]],
    inbox:[['a',O,[{transform:'translateY(-9px)',opacity:0},{transform:'translateY(0)',opacity:1,offset:.5},{transform:'translateY(1px)',opacity:1,offset:.75},{transform:'translateY(3px)',opacity:0}],900],[[1],O,t('','','translateY(1.5px)',''),900]],
    tag:[['*','8.5 8.5',t('','rotate(28deg)','rotate(-20deg)','rotate(10deg)',''),900]],
    people:[[[0,1],O,t('','translateY(-2.5px)','',''),800],[[2,3],O,t('','','translateY(-2.5px)',''),800]],
    info:[[[2],O,t('','translateY(-2.5px)','','translateY(-1px)',''),700],[[1],'12 16',t('','scaleY(.6)','scaleY(1.1)',''),700]],
    flag:[['*','5 12',t('','skewY(-12deg) scaleX(.9)','skewY(9deg)','skewY(-5deg) scaleX(.95)',''),1000]],
    later:[[[4],'12 16',t('','rotate(360deg)'),900],[[2,3],O,t('','translateY(-1.5px)','',''),500]],
    mails:[[[2],O,t('','translate(-3px,3px)','translate(1.5px,-1.5px)',''),800],[[0,1],O,t('','translate(2px,-1px)','',''),800]],
    archive:[[[0],'3 9',t('','translateY(-1px) rotate(-16deg)','translateY(-1px) rotate(-16deg)','rotate(1deg)',''),900],[[2],O,draw,350,500]],
    spam:[['*',O,t('','translateX(-2.5px)','translateX(2.5px)','translateX(-2px)','translateX(2px)','translateX(-1px)',''),550]],
    bag:[[[1],'12 8',t('','translateY(-2.5px)','',''),700],[[0],'12 21',t('','scaleY(1.05)','scaleY(.88)',''),700]],
    pen:[['*',O,t('','translate(-1px,1px) rotate(-8deg)','translate(2px,0) rotate(6deg)','translate(4px,1px) rotate(-6deg)',''),1000],['a',O,flash,1100,100]],
    up:[['*',O,t('','translateY(-5px)','translateY(1px)',''),500]], down:[['*',O,t('','translateY(5px)','translateY(-1px)',''),500]],
    left:[['*',O,t('','translateX(-5px)','translateX(1px)',''),500]], right:[['*',O,t('','translateX(5px)','translateX(-1px)',''),500]],
    more:[0,1,2].map(i=>[[i],O,t('','translateY(-4px)','translateY(1px)',''),500,i*110]),
    renew:[['*',O,t('','rotate(380deg)','rotate(360deg)'),900]],
  };
})();
// Small additions that are only there while the icon moves. The sun replaces the dot in the picture icon.
const EXTRA={
  chat:'<path data-x="a" opacity="0" d="M9 12h.01"/><path data-x="b" opacity="0" d="M13 12h.01"/><path data-x="c" opacity="0" d="M17 12h.01"/>',
  image:'<clipPath id="ID"><path d="M3 5H21V15.500L16 11.800 13 14.500 8 9.500 3 14.500Z"/></clipPath><g clip-path="url(#ID)"><circle data-x="a" cx="16" cy="9" r="1.500" fill="currentColor" stroke="none"/></g>',
  slides:'<path data-x="a" opacity="0" d="M8 12.500V10"/><path data-x="b" opacity="0" d="M12 12.500V8.500"/><path data-x="c" opacity="0" d="M16 12.500V7"/>',
  inbox:'<path data-x="a" opacity="0" d="M12 2v6M9.500 6L12 8.500 14.500 6"/>',
  pen:'<path data-x="a" opacity="0" d="M9 21.500h11"/>',
};
(()=>{
  let number=0;
  const exact=['translate','send','download','upload','inbox','image']; // these movements have to end exactly at the edge or on another stroke
  // Wider swings: 45 % more for every shift and for every turn that is not a (half) circle.
  const wider=f=>f.transform?{...f,transform:f.transform.replace(/(-?[\d.]+)(px|deg)/g,(all,n,unit)=>unit==='deg'&&Math.abs(n)>60?all:(+n*1.45).toFixed(2)+unit)}:f;
  function play(b){
    if(localStorage.moving==='off'||b.querySelector(':scope>svg.live'))return;
    let name=b.dataset.icon;const moves=MOVES[name==='translate'&&/English/.test(b.textContent)?'translateBack':name],look=getComputedStyle(b,'::before');if(!moves||!look.width.endsWith('px'))return;
    const s=document.createElementNS('http://www.w3.org/2000/svg','svg'),strokes=ICONS[name].split(/(?=M)/);s.setAttribute('viewBox','0 0 24 24');s.setAttribute('class','live');s.setAttribute('aria-hidden','true');
    for(const k of ['width','height','marginTop','marginRight','marginBottom','marginLeft','verticalAlign','order','alignSelf'])s.style[k]=look[k];s.style.color=look.backgroundColor;
    if(name==='image')strokes.pop();if(name==='send')s.style.overflow='hidden'; // its arrow leaves at the top and comes back from below
    s.innerHTML='<g>'+strokes.map(d=>'<path d="'+d+'"/>').join('')+'</g>'+(EXTRA[name]||'').replaceAll('ID','motion'+(++number));
    const all=s.firstChild,running=[];b.prepend(s);
    for(const [what,at,frames,ms,delay=0,easing='ease-in-out'] of moves){
      const parts=what==='*'?[all]:Array.isArray(what)?what.map(i=>all.children[i]):[s.querySelector('[data-x='+what+']')];
      for(const p of parts){p.style.transformOrigin=at.split(' ').map(n=>n+'px').join(' ');if(frames[0].strokeDashoffset){p.setAttribute('pathLength','1');p.style.strokeDasharray='1 2'}
        running.push(p.animate(exact.includes(name)?frames:frames.map(wider),{duration:ms*1.25,delay:delay*1.25,easing,fill:'both'}).finished)}}
    // The whole icon jumps up towards you, and a small button gives way like a soft key.
    const longest=Math.max(...moves.map(m=>m[3]+(m[4]||0)))*1.25;
    running.push(s.animate([{transform:'none'},{transform:'scale(1.5)',offset:.22,easing:'ease-in-out'},{transform:'scale(1.35)',offset:.75,easing:'ease-in'},{transform:'scale(.9)',offset:.92},{transform:'none'}],{duration:longest,easing:'cubic-bezier(.3,1.6,.5,1)'}).finished);
    if(b.offsetWidth<240)b.animate([{scale:1},{scale:'1.06 .94'},{scale:'.97 1.05'},{scale:'1.02 .98'},{scale:1}],{duration:480,easing:'ease-out'});
    const watch=new MutationObserver(()=>{s.remove();watch.disconnect()});watch.observe(b,{attributes:true,attributeFilter:['data-icon']}); // for example Send turning into Stop
    Promise.allSettled(running).then(()=>{s.remove();watch.disconnect()});
  }
  const target=n=>{const c=n.closest&&n.closest('button,a,[role=button]');return !c||c.classList.contains('mopen')?null:c.matches('[data-icon]')?c:c.querySelector('[data-icon]')};
  document.addEventListener('pointerover',e=>{const c=e.target.closest&&e.target.closest('button,a,[role=button]');if(!c||c.contains(e.relatedTarget))return;const b=target(e.target);if(b)play(b)});
})();

// ---------- the clown: a cheerful pixel jester who dances in the show and waves in the game ----------
const clown=(()=>{
  const PAL={k:'#1b1030',w:'#fff6ea',d:'#d9c8b4',r:'#ff3b47',o:'#ff9a1f',y:'#ffe81f',g:'#2bd45a',b:'#3d8bff',v:'#b45cff',p:'#ff8fb8'};
  const BODY=['....yy..............yy....','...yyyy............yyyy...','....yyk............kyy....','.....kvk..........kbk.....','.....kvvk........kbbk.....','......kvvk......kbbk......','......kvvvk....kbbbk......','.....kvvvvvkkkkbbbbbk.....','.....kvvvvvvvbbbbbbbk.....',
    '....kkyykyykyykyykyykk....','.....kwwwwwwwwwwwwwwk.....','.....kwbwwwwwwwwwwbwk.....','.....kbkbwwwwwwwwbkbk.....','.....kwbwwwwrrwwwwbwk.....','.....kppwwwrrrrwwwppk.....','.....kppwwwwrrwwwwppk.....','.....kwwwwwwwwwwwwwwk.....','.....kwkwwwwwwwwwwkwk.....','.....kwwkrrrrrrrrkwwk.....','.....kwwwkrrrrrrkwwwk.....',
    '......kwwwkkkkkkwwwk......','.......kkwwwwwwwwkk.......','....kyyooggbbvvrryyook....','.....krrrrrrrgggggggk.....','....krrrrrrrrggggggggk....','....krrryrrrrggggygggk....','....krrrrrrrrggggggggk....','.....krrrrrrrgggggggk.....','......kkkkkkkkkkkkkk......',
    '.......kbbbk..kbbbk.......','.......kbbbk..kbbbk.......','......krrrrk..krrrrk......','.....krrrrrk..krrrrrk.....'];
  // A clear thumbs up: the thumb points up at the side, the closed fingers lie across the fist.
  const THUMB=['.kk.....','kwwk....','kwwk....','kwwkkkk.','kwwwwwwk','kwwddddk','kwwwwwwk','kwwddddk','kwwwwwwk','.kkkkkk.','..kook..','...kook.'];
  const HAND=['.k.k.k.k.','kwkwkwkwk','kwkwkwkwk','kwwwwwwwk','kwwwwwwwk','.kwwwwwk.'],ARM=Array.from({length:16},(_,i)=>i<6?'..kook..':i<11?'.kook...':'kook....');
  const cache={};
  function put(x,rows,ox,oy,flip){rows.forEach((r,y)=>[...r].forEach((ch,i)=>{if(ch!=='.'){x.fillStyle=PAL[ch];x.fillRect(ox+(flip?r.length-1-i:i),oy+y,1,1)}}))}
  // Poses: 'thumbs' (both thumbs up), 'wave' and 'wave2' (the right hand waves, in two pictures),
  // 'down' (both thumbs down) and 'up' (both arms up, cheering)
  function art(pose){
    if(cache[pose])return cache[pose];const c=document.createElement('canvas');c.width=33;c.height=33;const x=c.getContext('2d');
    put(x,BODY,3,0);const flipV=r=>r.slice().reverse();
    if(pose==='up'){put(x,ARM,1,9,true);put(x,HAND,0,3,true);put(x,ARM,24,9);put(x,HAND,24,3)}
    else if(pose==='down'){put(x,flipV(THUMB),0,14);put(x,flipV(THUMB),24,14,true)}
    else{put(x,THUMB,0,14);if(pose==='thumbs')put(x,THUMB,24,14,true);else{put(x,ARM,24,9);put(x,HAND,pose==='wave2'?24:23,3)}}
    return cache[pose]=c}
  return{art,url:pose=>art(pose).toDataURL()};
})();

// ---------- the logo ----------
// A click on the logo turns it into pixel jelly for a few seconds. Each letter is a block on springs that also pulls its neighbours.
const jelly=(()=>{
  const brand=document.querySelector('.brand'),svg=brand.querySelector('svg'),P=2.5,UP=14,EDGES=[0,39,55,97,113,145,188,225,266]; // P: size of one jelly pixel; EDGES: borders between the letters
  let art=null,made=0,on=false,letters=[],drops=[],canvas,g,last=0,shown=0,time=0;
  const units=()=>svg.viewBox.baseVal.width; // 266, or 302 with the plus
  const picture=(fill,w,h,from=svg)=>new Promise((ok,no)=>{
    const s=from.cloneNode(true),b=s.querySelector('g'),i=new Image();s.setAttribute('xmlns','http://www.w3.org/2000/svg');s.setAttribute('width',w);s.setAttribute('height',h);
    if(fill){b.setAttribute('fill','url(#pride)');b.setAttribute('fill-rule','evenodd');b.setAttribute('stroke','none')}else b.setAttribute('stroke-width','3.8');
    i.onload=()=>{const c=document.createElement('canvas');c.width=w;c.height=h;const x=c.getContext('2d');x.drawImage(i,0,0,w,h);ok(x.getImageData(0,0,w,h))};i.onerror=no;i.src='data:image/svg+xml,'+encodeURIComponent(new XMLSerializer().serializeToString(s))});
  // Coarse pixels without soft edges: bright rim, see-through chequered body, white glints.
  async function draw(w,h,from){
    const body=await picture(true,w,h,from),rim=await picture(false,w,h,from),c=document.createElement('canvas');c.width=w;c.height=h;const x=c.getContext('2d'),o=x.createImageData(w,h),edge=(a,b)=>a>=0&&b>=0&&a<w&&b<h&&rim.data[(b*w+a)*4+3]>105;
    for(let b=0;b<h;b++)for(let a=0;a<w;a++){const n=(b*w+a)*4,r=edge(a,b),f=body.data[n+3]>127;if(!r&&!f)continue;const from=r?rim.data:body.data,glint=!r&&(edge(a-1,b)&&edge(a,b-1));
      for(let k=0;k<3;k++)o.data[n+k]=glint?255:from[n+k];o.data[n+3]=glint?235:r?225:(a+b)%2?105:45}
    x.putImageData(o,0,0);return c}
  function step(){ // 120 steps a second
    letters.forEach((l,i)=>{const near=[letters[i-1],letters[i+1]].filter(Boolean);let a=-190*l.s-1.7*l.sv,b=-130*l.k-1.5*l.kv;for(const n of near){a+=70*(n.s-l.s);b+=55*(n.k-l.k)}l.sa=a;l.ka=b});
    for(const l of letters){l.sv+=l.sa/120;l.s=Math.max(-.5,Math.min(.45,l.s+l.sv/120));l.kv+=l.ka/120;l.k+=l.kv/120}
    for(const d of drops){d.vy+=230/120;d.x+=d.vx/120;d.y+=d.vy/120;if(d.y>d.floor&&d.vy>0){d.y=d.floor;d.vy*=-.45;d.vx*=.5;d.hits++}}drops=drops.filter(d=>d.hits<3)}
  function paint(){
    g.clearRect(0,0,canvas.width,canvas.height);
    for(const l of letters){const wide=Math.max(3,Math.round(l.w*(1-.55*l.s))),tall=art.height*(1+l.s),ripple=Math.min(2.2,Math.abs(l.s)*9+Math.abs(l.k)*.35);
      for(let y=0;y<tall;y++){const v=y/tall,row=Math.min(art.height-1,Math.floor((1-v)*art.height)),push=Math.round(l.k*v*v+Math.sin(v*7-time*17+l.x*.05)*ripple*v);
        g.drawImage(art,l.x,row,l.w,1,l.left+Math.round((l.w-wide)/2)+push,l.base-y,wide,1)}}
    for(const d of drops){g.fillStyle=d.color;g.fillRect(Math.round(d.x),Math.round(d.y),d.size,d.vy>60?d.size+1:d.size)}}
  function frame(now){
    const dt=Math.min(.05,(now-last)/1000);last=now;time+=dt;for(let i=Math.round(dt*120);i>0;i--)step();
    if(now-shown>42){shown=now;paint()} // about 24 pictures a second, like an old home computer
    if(drops.length||letters.some(l=>Math.abs(l.s)>.012||Math.abs(l.sv)>.12||Math.abs(l.k)>.35||Math.abs(l.kv)>3))requestAnimationFrame(frame);else stop()}
  function stop(){on=false;drops=[];brand.classList.remove('jelly');canvas.remove()}
  async function poke(at){
    const box=brand.getBoundingClientRect(),logo=svg.getBoundingClientRect(),w=Math.round(logo.width/P),h=Math.round(logo.height/P);
    const key=w+'/'+units();if(made!==key){art=await draw(w,h);made=key;if(on)stop()}
    const left=Math.round((logo.left-box.left)/P),base=Math.round((logo.top-box.top+UP)/P)+h-1;
    if(!on){canvas=el('canvas');canvas.width=Math.ceil(box.width/P);canvas.height=Math.ceil((box.height+UP+12)/P);canvas.style.width=canvas.width*P+'px';canvas.style.height=canvas.height*P+'px';canvas.setAttribute('aria-hidden','true');g=canvas.getContext('2d');g.imageSmoothingEnabled=false;
      const edges=units()>266?[...EDGES,units()]:EDGES;letters=edges.slice(1).map((e,i)=>{const a=Math.round(edges[i]/units()*w),b=Math.round(e/units()*w);return{x:a,w:b-a,left:left+a,base,s:0,sv:0,k:0,kv:0}});brand.append(canvas);brand.classList.add('jelly')}
    const x=at===null?canvas.width/2:(at-box.left)/P;
    for(const l of letters){const d=(l.left+l.w/2-x)/l.w,force=Math.exp(-d*d*.35);l.sv-=7.5*force;l.kv+=(d<0?-1:1)*(35+45*Math.random())*force}
    for(let i=0;i<9&&drops.length<40;i++)drops.push({x:x+(Math.random()-.5)*12,y:base-h*.6,vx:(Math.random()-.5)*70,vy:-30-Math.random()*45,floor:canvas.height-2-Math.floor(Math.random()*3),hits:0,size:Math.random()<.4?2:1,color:['#ff3b47','#ff9a1f','#ffe81f','#2bd45a','#3d8bff','#b45cff'][i%6]+'cc'});
    if(!on){on=true;last=performance.now();shown=0;paint();requestAnimationFrame(frame)}}
  // Five clicks in a row (each within 2.5 seconds of the last) open the author's LinkedIn profile, at most once every 30 seconds.
  // Fewer clicks only make the logo wobble.
  const LINK='https://www.linkedin.com/in/domenique-hopfgartner-6893574a/';let opened=-1e9,taps=0,lastTap=-1e9;
  const visit=()=>{const now=performance.now();taps=now-lastTap>2500?1:taps+1;lastTap=now;if(taps<5)return;taps=0;if(now-opened<30000)return;opened=now;setTimeout(()=>stream('/api/open',{url:LINK}).catch(e=>say(e.message)),1000)};
  brand.title='Similaun+';brand.tabIndex=0;brand.setAttribute('role','button');brand.setAttribute('aria-label','Similaun+ logo. Click it five times to open the author’s LinkedIn profile');
  // Holding the logo for three seconds starts the big show instead.
  let held=0,hold=0,charge=0;
  const release=()=>{clearTimeout(hold);clearInterval(charge)};
  brand.addEventListener('pointerdown',e=>{if(e.button)return;held=performance.now();release();charge=setInterval(()=>{if(performance.now()-held>450)poke(e.clientX)},300);hold=setTimeout(()=>{release();show()},3000)});
  for(const t of ['pointerup','pointercancel','pointerleave'])brand.addEventListener(t,release);
  brand.addEventListener('click',e=>{if(e.detail&&performance.now()-held>700)return;poke(e.clientX);visit()}); // a long press is not a click
  brand.addEventListener('keydown',e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();if(!e.repeat){poke(null);visit()}}});

  // ---------- the big show: Similaun becomes Similaun+ ----------
  const PLUS='M276 13H287V22H296V33H287V42H276V33H267V22H276Z', COLORS=['#ff3b47','#ff9a1f','#ffe81f','#2bd45a','#3d8bff','#b45cff'], U=266;
  const mix=(a,b,k)=>a+(b-a)*k, part=(t,a,b)=>Math.max(0,Math.min(1,(t-a)/(b-a))), soft=k=>k*k*(3-2*k);
  const spring=k=>k<=0?0:k>=1?1:1-Math.exp(-6*k)*Math.cos(11*k); // shoots past the goal and settles
  let playing=false;
  function plus(on){svg.querySelector('.plus')?.remove();svg.setAttribute('viewBox','0 0 '+(on?302:266)+' 54');if(on){const e=document.createElementNS('http://www.w3.org/2000/svg','path');e.setAttribute('class','plus');e.setAttribute('d',PLUS);svg.querySelector('g').append(e)}}
  async function show(){
    if(playing)return;playing=true;if(on)stop();plus(false);
    const W=innerWidth,H=innerHeight,c=el('canvas','show'),x=c.getContext('2d'),A=Math.min(1.1,Math.max(.7,W/1150)),w=Math.round(U*A),h=Math.round(54*A);
    const single=svg.cloneNode(true);single.querySelector('g').innerHTML='<path d="'+PLUS+'"/>';single.setAttribute('viewBox','263 9 37 37');
    const word=await draw(w,h),cross=await draw(Math.round(37*A),Math.round(37*A),single);
    const from=svg.getBoundingClientRect();plus(true);const to=svg.getBoundingClientRect(); // where the logo starts and where it comes home
    c.width=W;c.height=H;c.setAttribute('aria-label','Similaun+');document.body.append(c);brand.style.visibility='hidden';
    // The letters are drawn small into a layer, then enlarged, so the pixels stay big and square.
    const pad=26,layer=document.createElement('canvas'),l=layer.getContext('2d');layer.width=w+2*pad;layer.height=h+2*pad;
    const big=Math.min(W*.8/U,H*.42/54),blocks=EDGES.slice(1).map((e,i)=>{const a=Math.round(EDGES[i]*A),b=Math.round(e*A);return{x:a,w:b-a,s:0,sv:0,k:0,kv:0}}),sparks=[],stars=Array.from({length:70},()=>({a:Math.random()*6.28,r:Math.random(),v:.25+Math.random()*.5,c:COLORS[Math.floor(Math.random()*6)]}));
    const FLY=.7,CRAZY=5.7,HOME=6.3,END=7.5;let start=performance.now(),last=start,seen=0,kick=0,beat=-1,landed=false,skip=false;
    const boost=f=>{for(const b of blocks){b.sv+=(Math.random()-.62)*9*f;b.kv+=(Math.random()-.5)*230*f}};
    const burst=(px,py,n,f=1)=>{for(let i=0;i<n;i++){const a=Math.random()*6.28,v=(120+Math.random()*520)*f;sparks.push({x:px,y:py,vx:Math.cos(a)*v,vy:Math.sin(a)*v-160,life:.5+Math.random()*.8,size:5+Math.random()*9,c:COLORS[Math.floor(Math.random()*6)]})}};
    const quit=()=>{skip=true},esc=e=>{if(e.key==='Escape')quit()};c.onclick=()=>{if(performance.now()-start>600)quit()};document.addEventListener('keydown',esc);
    const finish=()=>{document.removeEventListener('keydown',esc);c.remove();brand.style.visibility='';playing=false;poke(null)};
    function blockLetters(t){
      l.clearRect(0,0,layer.width,layer.height);l.imageSmoothingEnabled=false;
      for(const b of blocks){const wide=Math.max(4,Math.round(b.w*(1-.55*b.s))),tall=h*(1+b.s),wave=Math.min(5,Math.abs(b.s)*16+Math.abs(b.k)*.3);
        for(let y=0;y<tall;y++){const v=y/tall,row=Math.min(h-1,Math.floor((1-v)*h));l.drawImage(word,b.x,row,b.w,1,pad+b.x+Math.round((b.w-wide)/2+b.k*v*v+Math.sin(v*7-t*19+b.x*.05)*wave*v),pad+h-1-y,wide,1)}}
      const run=part(t,FLY,FLY+.3)*(1-part(t,CRAZY,HOME));if(run<=0)return; // the rainbow stripes run through the letters, like on an old home computer
      l.globalCompositeOperation='source-atop';l.globalAlpha=.9*run;const band=Math.max(4,Math.round(h/6)),move=Math.floor(t*7);
      for(let y=0,i=0;y<layer.height;y+=band,i++){l.fillStyle=COLORS[(i+move)%6];l.fillRect(0,y,layer.width,band)}
      l.globalAlpha=1;l.globalCompositeOperation='source-over'}
    function frame(now){
      const t=(now-start)/1000,dt=Math.min(.05,(now-last)/1000);last=now;if(skip||t>=END){finish();return}
      const crazy=t>FLY&&t<CRAZY;
      if(crazy&&t>kick){kick=t+.24+Math.random()*.16;boost(1)}
      for(let i=Math.round(dt*120);i>0;i--){blocks.forEach((b,n)=>{const near=[blocks[n-1],blocks[n+1]].filter(Boolean);let a=-190*b.s-2*b.sv,d=-130*b.k-2*b.kv;for(const o of near){a+=60*(o.s-b.s);d+=45*(o.k-b.k)}b.a=a;b.d=d});
        for(const b of blocks){b.sv+=b.a/120;b.s=Math.max(-.55,Math.min(.5,b.s+b.sv/120));b.kv+=b.d/120;b.k=Math.max(-24,Math.min(24,b.k+b.kv/120))}}
      if(now-seen<38){requestAnimationFrame(frame);return}seen=now; // about 25 pictures a second
      const go=spring(part(t,0,FLY)),back=soft(part(t,HOME,END)),wild=part(t,FLY,FLY+.4)*(1-part(t,CRAZY-.4,CRAZY));
      // centre of the logo on the screen, size of one unit, and the unit that is in the centre
      let S=mix(mix(from.width/U,big,go),to.width/302,back),cu=mix(U/2,151,soft(part(t,CRAZY-.5,CRAZY+.2)));
      const X=mix(mix(from.x+from.width/2,W/2,go),to.x+to.width/2,back)+Math.sin(t*31)*9*wild,Y=mix(mix(from.y+from.height/2,H/2,go),to.y+to.height/2,back)+Math.cos(t*27)*8*wild-Math.sin(back*Math.PI)*H*.16;
      S*=1+Math.sin(t*9)*.07*wild+(landed?Math.exp(-(t-landed)*5)*Math.sin((t-landed)*26)*.12:0);const tilt=Math.sin(t*5.3)*.09*wild+Math.sin(back*Math.PI*3)*.16*(1-back);
      x.setTransform(1,0,0,1,0,0);x.imageSmoothingEnabled=false;x.clearRect(0,0,W,H);const dark=part(t,0,.35)*(1-part(t,HOME+.35,END));
      x.globalAlpha=dark*.96;x.fillStyle='#07070d';x.fillRect(0,0,W,H);
      // turning rays and flying stars
      if(dark>0){x.globalAlpha=dark*(.1+.12*wild);const R=Math.hypot(W,H);for(let i=0;i<12;i++){const a=i*Math.PI/6+t*.7;x.fillStyle=COLORS[(i+Math.floor(t*3))%6];x.beginPath();x.moveTo(W/2,H/2);x.lineTo(W/2+Math.cos(a)*R,H/2+Math.sin(a)*R);x.lineTo(W/2+Math.cos(a+.26)*R,H/2+Math.sin(a+.26)*R);x.fill()}
        x.globalAlpha=dark;for(const s of stars){s.r+=s.v*dt*(.6+wild);if(s.r>1)s.r=.05;const z=Math.round(2+s.r*9);x.fillStyle=s.c;x.fillRect(Math.round(W/2+Math.cos(s.a)*s.r*R*.6),Math.round(H/2+Math.sin(s.a)*s.r*R*.6),z,z)}}
      // Flashes of light: never more than about two a second and never in red, because faster ones can trigger seizures.
      const n=Math.floor((t-FLY)/.5);if(crazy&&n!==beat){beat=n;burst(W*(.2+Math.random()*.6),H*(.3+Math.random()*.4),26)}
      if(crazy){const f=Math.exp(-((t-FLY)%.5)*9);x.globalAlpha=.42*f;x.fillStyle=['#ffffff','#3d8bff','#ffe81f','#b45cff','#2bd45a'][n%5];x.fillRect(0,0,W,H)}
      if(landed&&t-landed<.5){x.globalAlpha=.45*Math.exp(-(t-landed)*9);x.fillStyle='#ffffff';x.fillRect(0,0,W,H)}
      // The plus: grows out of the middle, races around the logo, twisting, and lands behind the N.
      const turn=part(t,1,5.2),angle=-Math.PI/2+soft(turn)*Math.PI*2*3,land=soft(part(t,5.2,CRAZY)),grow=spring(part(t,1,1.5)),atU=281.5-cu,atV=27.5-27;
      const ring=[Math.cos(angle)*U*.56*grow,Math.sin(angle*1)*34*grow+Math.sin(angle*2.5)*9*grow],depth=Math.sin(angle),pu=mix(ring[0],atU,land),pv=mix(ring[1],atV,land),size=mix((1.35+.55*depth)*grow,1,land),spin=(1-land)*t*7,twist=mix(Math.cos(t*8.5),1,land);
      const drawPlus=(k=1)=>{if(t<1)return;x.save();x.translate(X,Y);x.rotate(tilt);x.scale(S,S);
        x.translate(pu,pv);x.rotate(spin);x.scale(size*(Math.sign(twist)||1)*Math.max(.14,Math.abs(twist)),size);x.globalAlpha=k;x.drawImage(cross,-18.5,-18.5,37,37);x.restore()};
      const drawWord=()=>{blockLetters(t);x.save();x.globalAlpha=1;x.translate(X,Y);x.rotate(tilt);x.scale(S,S);x.drawImage(layer,-cu-pad/A,-27-pad/A,layer.width/A,layer.height/A);x.restore()};
      // The clown dances around the logo opposite the plus, hopping, and at the end stands next to the word with both thumbs up.
      const ca=angle+Math.PI,cDepth=Math.sin(ca),cell=mix(1.75*(1+.3*cDepth),1.25,land),cu2=mix(Math.cos(ca)*U*.6*grow,206-cu,land),cv=mix(Math.sin(ca)*30*grow,-25-16.5*cell,land),hop=Math.abs(Math.sin(t*8.5))*(14-9*land); // at the end he stands on top of the letters
      const pose=land>.6||Math.floor(t*3)%3===2?'thumbs':Math.floor(t*7)%2?'wave':'wave2',face=land>.6?1:Math.cos(ca)>0?-1:1;
      const drawClown=()=>{if(t<1)return;x.save();x.translate(X,Y);x.rotate(tilt);x.scale(S,S);x.translate(cu2,cv-hop);x.scale(face,1);x.rotate(Math.sin(t*8.5)*.12*(1-land));x.globalAlpha=Math.min(1,(t-1)*3)*(1-soft(part(t,HOME,HOME+.6)));x.drawImage(clown.art(pose),-16.5*cell,-16.5*cell,33*cell,33*cell);x.restore()};
      if(cDepth<0&&land<.5)drawClown();
      if(depth<0&&land<.5){drawPlus();drawWord()}else{drawWord();drawPlus()}
      if(!(cDepth<0&&land<.5))drawClown();
      if(t>1.2&&land<1){const px=X+pu*S,py=Y+pv*S;for(let i=0;i<3;i++)sparks.push({x:px+(Math.random()-.5)*30,y:py+(Math.random()-.5)*30,vx:(Math.random()-.5)*90,vy:(Math.random()-.5)*90,life:.45+Math.random()*.4,size:4+Math.random()*8,c:COLORS[Math.floor(Math.random()*6)]})}
      if(!landed&&t>=CRAZY){landed=t;boost(1.5);burst(X+atU*S,Y+atV*S,60,1.2)}
      for(const s of sparks){s.life-=dt;s.vy+=620*dt;s.x+=s.vx*dt;s.y+=s.vy*dt;if(s.life>0){x.globalAlpha=Math.min(1,s.life*3);x.fillStyle=s.c;x.fillRect(Math.round(s.x/4)*4,Math.round(s.y/4)*4,Math.round(s.size),Math.round(s.size))}}
      for(let i=sparks.length;i--;)if(sparks[i].life<=0)sparks.splice(i,1);
      x.globalAlpha=1;requestAnimationFrame(frame)}
    start=last=performance.now();requestAnimationFrame(frame)}
  return{poke,show};
})();

// ---------- Similaun+ Beat: one minute, click the colour that lights up before the next one does ----------
const game=(()=>{
  const COLORS=['#ff3b47','#ff9a1f','#ffe81f','#2bd45a','#3d8bff','#b45cff'],NAMES=['Red','Orange','Yellow','Green','Blue','Violet'],NOTES=[523,587,659,784,880,1047],KEYS='123456',ROWS='qweasd',LEN=60000;
  // From 75 to about 160 beats a minute. Even at the end a colour lights up less than three times a second, which keeps it safe for people who react to flashing light.
  const gap=t=>800-425*Math.min(1,t/LEN);
  let root=null,pads=[],card,bar,shown={},audio=null,s=null,timers=[];
  const later=(fn,ms)=>timers.push(setTimeout(fn,ms));
  function tone(f,ms,type='square',vol=.06,slide=1){
    if(!audio||localStorage.sound==='off')return;const o=audio.createOscillator(),g=audio.createGain(),t=audio.currentTime,end=t+ms/1000;
    o.type=type;o.frequency.setValueAtTime(f,t);if(slide!==1)o.frequency.exponentialRampToValueAtTime(f*slide,end);g.gain.setValueAtTime(vol,t);g.gain.exponentialRampToValueAtTime(.0001,end);o.connect(g).connect(audio.destination);o.start(t);o.stop(end+.02)}
  // A synthesized, manga-style "jippieh!": three sung syllables (ji · pii · eh) through vowel filters, then sparkles. No recording, made on the spot.
  function jippie(){
    if(!audio||localStorage.sound==='off')return;const t0=audio.currentTime+.02;
    const I=[[320,5,3],[2700,8,2.4],[3400,9,1.4]],E=[[560,5,3],[2000,8,2],[2800,9,1.2]];
    const sing=(at,dur,f0,f1,F)=>{const o=audio.createOscillator(),vib=audio.createOscillator(),vg=audio.createGain(),g=audio.createGain(),a=t0+at,b=a+dur;
      o.type='sawtooth';o.frequency.setValueAtTime(f0,a);o.frequency.exponentialRampToValueAtTime(f1,b);vib.frequency.value=8;vg.gain.value=f0*.035;vib.connect(vg).connect(o.frequency);
      g.gain.setValueAtTime(.0001,a);g.gain.exponentialRampToValueAtTime(.09,a+.02);g.gain.setValueAtTime(.09,b-.04);g.gain.exponentialRampToValueAtTime(.0001,b);
      for(const [fr,q,amp] of F){const bp=audio.createBiquadFilter(),ga=audio.createGain();bp.type='bandpass';bp.frequency.value=fr;bp.Q.value=q;ga.gain.value=amp;o.connect(bp).connect(ga).connect(g)}
      g.connect(audio.destination);o.start(a);o.stop(b+.05);vib.start(a);vib.stop(b+.05)};
    sing(0,.09,760,820,I);sing(.12,.26,880,1320,I);sing(.4,.32,1320,760,E);
    [1568,2093,2637,3136].forEach((f,k)=>later(()=>tone(f,90,'sine',.05),760+k*70))}
  // The clown flies to every colour that lights up and answers each click with a move: thumbs up, a spin, a dance,
  // or thumbs down and a shaken head. Every 15th hit he does a flip and cheers.
  const buddy=(()=>{
    const GOOD=[['hop','thumbs'],['spin','up'],['wiggle','thumbs'],['jump','up'],['slide','thumbs'],['twist','up']],BAD=[['shake','down'],['slump','down'],['dizzy','down']];
    const MOVE={
      hop:[{transform:'none'},{transform:'translateY(-26px) scaleY(1.06)'},{transform:'translateY(0) scale(1.1,.88)'},{transform:'none'}],
      spin:[{transform:'none'},{transform:'scaleX(-1) translateY(-10px)'},{transform:'scaleX(1) translateY(-14px)'},{transform:'none'}],
      wiggle:[{transform:'rotate(0)'},{transform:'rotate(-16deg)'},{transform:'rotate(14deg)'},{transform:'rotate(-10deg)'},{transform:'rotate(0)'}],
      jump:[{transform:'none'},{transform:'translateY(-34px) rotate(-12deg)'},{transform:'translateY(-30px) rotate(12deg)'},{transform:'translateY(0) scale(1.12,.86)'},{transform:'none'}],
      slide:[{transform:'none'},{transform:'translateX(-18px) skewX(12deg)'},{transform:'translateX(16px) skewX(-12deg)'},{transform:'none'}],
      twist:[{transform:'none'},{transform:'rotate(-20deg) translateX(-8px)'},{transform:'rotate(20deg) translateX(8px)'},{transform:'rotate(-12deg)'},{transform:'none'}],
      shake:[{transform:'none'},{transform:'translateX(-9px) rotate(-6deg)'},{transform:'translateX(9px) rotate(6deg)'},{transform:'translateX(-6px)'},{transform:'none'}],
      slump:[{transform:'none'},{transform:'translateY(8px) scale(1.12,.8)'},{transform:'translateY(6px) scale(1.08,.84)'},{transform:'none'}],
      dizzy:[{transform:'rotate(0)'},{transform:'rotate(-25deg) translateX(-6px)'},{transform:'rotate(20deg) translateX(6px)'},{transform:'rotate(-10deg)'},{transform:'rotate(0)'}]};
    let box,img,x=0,y=0,hold=0,frame=0,tick=0,n=0;
    function set(p){img.src=clown.url(p)}
    function make(){box=el('div','gclown');box.setAttribute('aria-hidden','true');img=el('img');img.alt='';box.append(img);set('wave');
      clearInterval(tick);tick=setInterval(()=>{if(box&&performance.now()>hold)set(++frame%2?'wave2':'wave')},260);return box}
    function to(i,ms){if(!box)return;const r=pads[i].getBoundingClientRect(),nx=r.left+r.width/2,ny=r.top+6;
      if(!x){x=nx;y=ny}const peak=Math.min(y,ny)-70-Math.random()*40;
      box.animate([{transform:`translate(${x}px,${y}px)`},{transform:`translate(${(x+nx)/2}px,${peak}px)`},{transform:`translate(${nx}px,${ny}px)`}],{duration:ms,easing:'cubic-bezier(.3,.7,.4,1)',fill:'forwards'});x=nx;y=ny}
    function move(name,pose,ms=520){if(!img)return;set(pose);hold=performance.now()+ms;img.animate(MOVE[name],{duration:ms,easing:'ease-in-out'})}
    function good(){n++;if(n%15===0){flip();return}const [m,p]=GOOD[Math.floor(Math.random()*GOOD.length)];move(m,p)}
    function bad(){const [m,p]=BAD[Math.floor(Math.random()*BAD.length)];move(m,p,620)}
    function flip(){const back=Math.random()<.5;set('up');hold=performance.now()+1000;
      img.animate([{transform:'none'},{transform:'translateY(-40px) scale(1.1,.9)',offset:.15},{transform:`translateY(-90px) rotate(${back?-180:180}deg)`,offset:.5},{transform:`translateY(-30px) rotate(${back?-360:360}deg)`,offset:.85},{transform:'translateY(0) scale(1.15,.85)',offset:.93},{transform:'none'}],{duration:900,easing:'ease-in-out'});
      jippie();const m=el('div','manga');m.append(el('b','','JIPPIEH!'),el('small','','やったー！'));m.style.left=x+'px';m.style.top=(y-110)+'px';root.append(m);later(()=>m.remove(),1300)}
    function reset(){n=0}
    function drop(){clearInterval(tick);box=img=null;x=0}
    return{make,to,good,bad,reset,drop,get el(){return box}};
  })();
  const label=(name,value)=>{const e=el('span',name);e.append(name==='mult'?'×':'',shown[name]=el('b','',value),' '+{score:'points',mult:'',time:'s'}[name]);return e};
  function open(){
    if(root)return;root=el('div','game');root.setAttribute('role','dialog');root.setAttribute('aria-label','Similaun+ Beat');
    const top=el('div','top');top.append(label('score','0'),label('mult','1'),label('time','60'));bar=el('div','bar');bar.append(el('i'));
    const grid=el('div','pads');pads=COLORS.map((c,i)=>{const p=el('button','pad');p.type='button';p.style.setProperty('--c',c);p.setAttribute('aria-label',NAMES[i]+', key '+KEYS[i]);p.append(el('span','',KEYS[i]));
      p.onpointerdown=e=>{e.preventDefault();press(i)};grid.append(p);return p});
    const corner=el('div','corner'),sound=el('button','',''),quit=el('button','','Close');const mark=()=>sound.textContent=localStorage.sound==='off'?'Sound off':'Sound on';mark();
    sound.onclick=()=>{localStorage.sound=localStorage.sound==='off'?'on':'off';mark()};quit.onclick=close;corner.append(sound,quit);
    card=el('div','card');buddy.make();root.append(top,bar,grid,buddy.el,corner,card);document.body.append(root);requestAnimationFrame(()=>buddy.to(1,1));
    document.addEventListener('keydown',key);document.addEventListener('visibilitychange',away);welcome()}
  function show(...parts){card.replaceChildren(el('div'));card.firstChild.append(...parts);card.hidden=false}
  function buttons(...list){const r=el('div','buttons');for(const [text,fn,main] of list){const b=el('button',main?'main':'',text);b.type='button';b.onclick=fn;r.append(b)}return r}
  function welcome(){const best=+localStorage.gameBest||0;
    const mascot=el('img','mascot');mascot.src=clown.url('thumbs');mascot.alt='';
    show(mascot,el('h2','','Similaun+ Beat'),el('p','','A colour lights up with the beat and the clown jumps onto it. Click it, or press its key 1 to 6, before the next one lights up. The faster you are, the more points; hits in a row multiply them. Every 15th hit: a flip!'),el('p','','One minute. The beat gets faster.'+(best?' Your record: '+best.toLocaleString()+' points.':'')),buttons(['Start',start,1],['Close',close]));card.querySelector('.main').focus()}
  function start(){
    if(!audio)try{audio=new AudioContext()}catch{}audio?.resume?.();
    s={run:false,score:0,combo:0,best:0,hits:0,miss:0,wrong:0,lit:-1,got:true,next:0,beats:0};buddy.reset();paint(0);pads.forEach(p=>p.className='pad');
    let n=3;const count=()=>{if(!s)return;if(!n){card.hidden=true;s.run=true;s.start=performance.now();requestAnimationFrame(loop);return}show(el('div','count',String(n)));tone(n>1?440:880,120,'square',.05);n--;later(count,700)};count()}
  function paint(t){shown.score.textContent=s.score.toLocaleString();shown.mult.textContent=mult();shown.time.textContent=Math.max(0,Math.ceil((LEN-t)/1000));bar.firstChild.style.transform='scaleX('+Math.max(0,1-t/LEN)+')'}
  const mult=()=>Math.min(8,1+Math.floor(s.combo/5));
  function loop(now){
    if(!s||!s.run)return;const t=now-s.start;
    if(t>=LEN){paint(LEN);finish();return}
    if(t>=s.next){if(!s.got)missed();beat(t)}
    paint(t);requestAnimationFrame(loop)}
  function beat(t){
    let i;do i=Math.floor(Math.random()*6);while(i===s.lit);
    pads.forEach(p=>p.classList.remove('lit'));s.lit=i;s.got=false;s.at=t;s.next=t+gap(t);s.beats++;restart(pads[i],'lit');buddy.to(i,Math.min(320,gap(t)*.6));
    const g=root.querySelector('.pads');g.classList.add('beat');later(()=>g.classList.remove('beat'),110);tone(s.beats%4===1?160:120,45,'triangle',.08)}
  function restart(e,cls){e.classList.remove(cls);void e.offsetWidth;e.classList.add(cls)}
  function pop(i,text,color){const r=pads[i].getBoundingClientRect(),p=el('div','pop',text);p.style.left=r.left+r.width/2+'px';p.style.top=r.top+r.height/2+'px';p.style.color=color;root.append(p);later(()=>p.remove(),800)}
  function press(i){
    if(!s||!s.run)return;const t=performance.now()-s.start;
    if(i===s.lit&&!s.got){
      s.got=true;s.hits++;const before=mult();s.combo++;s.best=Math.max(s.best,s.combo);
      const quick=Math.max(0,1-(t-s.at)/gap(s.at)),points=Math.round((100+150*quick)*mult());s.score+=points;
      pads[i].classList.remove('lit');restart(pads[i],'hit');tone(NOTES[i],150,'square',.06,1.02);pop(i,'+'+points,'#fff');buddy.good();
      if(mult()>before){later(()=>pop(i,'×'+mult(),'#ffe81f'),180);tone(NOTES[i]*2,220,'square',.04,1.5)}}
    else{s.wrong++;s.combo=0;s.score=Math.max(0,s.score-50);restart(pads[i],'wrong');tone(140,220,'sawtooth',.05,.5);pop(i,'−50','#ff8a8a');buddy.bad()}
    paint(t)}
  function missed(){s.miss++;s.combo=0;const i=s.lit;pads[i].classList.remove('lit');pop(i,'missed','#9aa0b8');tone(90,160,'triangle',.07,.6);buddy.bad()}
  function finish(){
    s.run=false;pads.forEach(p=>p.classList.remove('lit'));const best=+localStorage.gameBest||0,record=s.score>best;if(record)localStorage.gameBest=s.score;
    const share=s.beats?Math.round(100*s.hits/s.beats):0;
    show(el('h2','',record?'New record!':'Time!'),el('p','',s.score.toLocaleString()+' points'),el('p','',s.hits+' of '+s.beats+' colours caught ('+share+' %), '+s.best+' in a row, '+s.wrong+' wrong clicks.'),
      el('p','',record?(best?'Your old record was '+best.toLocaleString()+'.':'Your first record.'):'Your record: '+best.toLocaleString()+' points.'),buttons(['Play again',start,1],['Close',close]));
    card.querySelector('.main').focus();[523,659,784,1047].forEach((f,k)=>later(()=>tone(f,180,'square',.05),k*110));
    if(record&&best)later(()=>jelly.show(),900)} // a beaten record earns the big show
  function key(e){
    if(document.querySelector('canvas.show'))return;
    if(e.key==='Escape'){e.preventDefault();close();return}
    const i=Math.max(KEYS.indexOf(e.key),ROWS.indexOf(e.key.toLowerCase()));if(i>=0&&e.key.length===1&&s?.run){e.preventDefault();press(i)}}
  function away(){if(document.hidden&&s?.run){s.run=false;s.paused=performance.now()-s.start;show(el('h2','','Paused'),buttons(['Continue',()=>{card.hidden=true;s.start=performance.now()-s.paused;s.run=true;requestAnimationFrame(loop)},1],['Close',close]))}}
  function close(){timers.forEach(clearTimeout);timers=[];s=null;buddy.drop();root?.remove();root=null;document.removeEventListener('keydown',key);document.removeEventListener('visibilitychange',away);audio?.close?.();audio=null;input.focus()}
  return{open,close};
})();

// ---------- the welcome tour: on the first start the clown shows the seven most important places ----------
const tour=(()=>{
  const STEPS=[
    ['new','New job to be done','Starts a fresh chat. Your earlier chats stay in the list below.','hop','wave'],
    ['box','Your message','Write or paste a text here. Drop a picture or a Word, PDF or Excel file onto it, or use Add file.','peek','thumbs'],
    ['web','Web','Off: everything stays on this computer. On: Similaun+ may also search the internet for this chat.','spin','wave'],
    ['pict','Picture','Switch it on and describe a picture, or add a picture and say what to change.','wiggle','thumbs'],
    ['mode','Fast or Careful','Fast answers at once. Careful thinks first: slower, but better with long or tricky texts.','dash','wave'],
    ['memory','About me','A few notes about you, your job and your style. Similaun+ uses them when it writes for you.','bow','thumbs'],
    ['settings','Settings','Look, text size, performance for your graphics card, Google, and this tour again.','jump','thumbs']];
  let root,i=0,timer;
  function place(){
    const [id,title,text,move,pose]=STEPS[i][0]==='pict'&&canPaint===false?['nopaint','Pictures','This computer is not powerful enough to make pictures in Similaun+. Everything else works as usual.','wiggle','thumbs']:STEPS[i],target=$(id);if(!target||!target.getClientRects().length){next(1);return}
    const r=target.getBoundingClientRect(),pad=6,spot=root.querySelector('.spot'),card=root.querySelector('.tcard');
    Object.assign(spot.style,{left:r.left-pad+'px',top:r.top-pad+'px',width:r.width+pad*2+'px',height:r.height+pad*2+'px'});
    const buddy=card.querySelector('.buddy');buddy.className='buddy';void buddy.offsetWidth;buddy.className='buddy '+move;buddy.src=clown.url(pose);clearInterval(timer);
    if(pose==='wave'){let f=0;timer=setInterval(()=>buddy.src=clown.url(++f%2?'wave2':'wave'),260)}
    card.querySelector('h2').textContent=title;card.querySelector('p').textContent=text;card.querySelector('.count').textContent=(i+1)+' of '+STEPS.length;
    card.querySelector('.back').hidden=i===0;const go=card.querySelector('.go');go.textContent=i===STEPS.length-1?"Let's go":'Next';
    const w=card.offsetWidth,h=card.offsetHeight,below=r.bottom+16+h<innerHeight;
    card.style.left=Math.max(12,Math.min(r.left+r.width/2-w/2,innerWidth-w-12))+'px';
    card.style.top=(below?r.bottom+16:Math.max(12,r.top-16-h))+'px';
    card.setAttribute('aria-label','Tour, step '+(i+1)+' of '+STEPS.length+': '+title);go.focus();
  }
  function next(d){i+=d;if(i<0)i=0;if(i>=STEPS.length){close();return}place()}
  function key(e){if(e.key==='Escape'){e.preventDefault();close()}else if(e.key==='ArrowRight')next(1);else if(e.key==='ArrowLeft')next(-1)}
  function start(){
    if(root)return;i=0;root=el('div','tour');root.setAttribute('role','dialog');root.setAttribute('aria-modal','true');
    const card=el('div','tcard'),buddy=el('img','buddy'),words=el('div'),row=el('div','tbuttons');buddy.alt='';
    const skip=el('button','plain','Skip tour'),back=el('button','plain back','Back'),go=el('button','main go','Next');
    for(const b of [skip,back,go])b.type='button';skip.onclick=close;back.onclick=()=>next(-1);go.onclick=()=>next(1);
    row.append(el('span','count'),skip,back,go);words.append(el('h2'),el('p'));card.append(buddy,words,row);
    root.append(el('div','spot'),card);document.body.append(root);document.addEventListener('keydown',key);addEventListener('resize',place);place();
  }
  function close(){clearInterval(timer);root?.remove();root=null;localStorage.tour='done';document.removeEventListener('keydown',key);removeEventListener('resize',place);$('input')?.focus()}
  if(localStorage.tour!=='done')setTimeout(()=>{if(!document.querySelector('dialog[open]'))start()},1400);
  return{start};
})();

// ---------- the dancer: every 2 to 3 minutes the clown dances for 10 to 20 seconds on top of the message field ----------
// Pop moves: moonwalk, robot, floss, disco point, pirouette, vogue, jump. He waits while you type, while a dialog or the tour is open,
// when the window is in the background, and never dances with "reduced motion". Settings › Dancing clown turns him off; a click sends him away.
const dancer=(()=>{
  const MOVES={
    moonwalk:t=>({x:-t*34,y:-Math.abs(Math.sin(t*6.3))*3,r:0,sx:1,face:1,pose:'thumbs'}),
    robot:t=>{const s=Math.floor(t*4)%4;return{x:[0,4,0,-4][s],y:[0,-3,0,-3][s],r:[0,-12,0,12][s],sx:1,face:s<2?1:-1,pose:s%2?'wave':'thumbs'}},
    floss:t=>({x:Math.sin(t*13)*9,y:0,r:Math.sin(t*13+1.6)*11,sx:1,face:1,pose:Math.sin(t*13)>0?'wave':'thumbs'}),
    disco:t=>{const up=Math.floor(t*2)%2===0;return{x:0,y:up?-4:0,r:up?-16:10,sx:1,face:up?1:-1,pose:up?'wave2':'thumbs'}},
    pirouette:t=>({x:0,y:-Math.abs(Math.sin(t*3.1))*10,r:0,sx:Math.cos(t*Math.PI*2.4),face:1,pose:'wave'}),
    vogue:t=>{const s=Math.floor(t*2.5)%3;return{x:[0,-6,6][s],y:0,r:[-8,14,-14][s],sx:1,face:s===1?-1:1,pose:s===1?'wave2':'thumbs'}},
    jump:t=>{const p=(t*1.6)%1,h=Math.sin(p*Math.PI);return{x:0,y:-h*26,r:(p-.5)*24,sx:p>.92||p<.08?1.12:1,sy:p>.92||p<.08?.86:1,face:1,pose:h>.5?'wave2':'thumbs'}}};
  const ORDER=Object.keys(MOVES),SIZE=72;
  let img,notes,raf=0,timer=0,until=0,start=0,typed=0,base=0,list=[];
  const off=()=>localStorage.dance==='off'||matchMedia('(prefers-reduced-motion: reduce)').matches;
  const blocked=()=>document.hidden||document.querySelector('dialog[open],.tour')||Date.now()-typed<8000;
  document.addEventListener('keydown',()=>{typed=Date.now()},true);
  function later(){clearTimeout(timer);timer=setTimeout(()=>off()?later():blocked()?(clearTimeout(timer),timer=setTimeout(later,15000)):go(),(120+Math.random()*60)*1000)}
  function go(){
    const box=$('box');if(img||!box||!box.getClientRects().length){later();return}
    const len=(10+Math.random()*10)*1000;start=performance.now();until=start+len;
    list=ORDER.slice().sort(()=>Math.random()-.5);base=.62+Math.random()*.2;
    img=el('img','dancer');img.alt='';img.setAttribute('aria-hidden','true');img.title='Click to send me away';img.onclick=stop;
    notes=el('div','dancenotes');notes.setAttribute('aria-hidden','true');document.body.append(notes,img);frame(start);
  }
  function note(X,Y){const n=el('span','',Math.random()<.5?'♪':'♫');n.style.left=X+'px';n.style.top=Y+'px';n.style.color=['#ff3b47','#ff9a1f','#ffe81f','#2bd45a','#3d8bff','#b45cff'][Math.floor(Math.random()*6)];notes.append(n);setTimeout(()=>n.remove(),1600)}
  let lastNote=0;
  function frame(now){
    if(!img)return;const box=$('box'),r=box?.getBoundingClientRect();
    if(!r||!r.width||document.querySelector('dialog[open],.tour')){stop();return}
    const t=(now-start)/1000,left=(until-now)/1000;if(left<=0){stop();return}
    const step=2.4,move=MOVES[list[Math.floor(t/step)%list.length]],m=move(t%step);
    const enter=Math.min(1,t/.5),leave=Math.min(1,left/.5),show=Math.min(enter,leave);
    const X=r.left+r.width*base+(m.x||0),Y=r.top-SIZE+6+(m.y||0)+(1-show)*SIZE*.8;
    img.src=clown.url(m.pose);img.style.left=X+'px';img.style.top=Y+'px';img.style.opacity=show;
    img.style.transform=`rotate(${m.r||0}deg) scale(${(m.sx||1)*(m.face||1)},${m.sy||1})`;
    if(now-lastNote>700&&show>.9){lastNote=now;note(X+SIZE*(Math.random()<.5?.1:.8),Y)}
    raf=requestAnimationFrame(frame);
  }
  function stop(){cancelAnimationFrame(raf);img?.remove();notes?.remove();img=notes=null;later()}
  later();
  return{now:()=>{if(!off())go()},stop,toggle:()=>{localStorage.dance=localStorage.dance==='off'?'on':'off';if(localStorage.dance==='off')stop()},on:()=>localStorage.dance!=='off'};
})();