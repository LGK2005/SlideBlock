const $=q=>document.querySelector(q),canvas=$('canvas'),ctx=canvas.getContext('2d'),dialog=$('dialog');
const ink=['#4de4c4','#709cff','#f77e93','#ffc268','#ad93fc','#5bcdff'];
// IDs are unique. A/G/M/S/Y, B/H/N/T/Z etc. share one color and gate.
const colorIndex=id=>(id.charCodeAt(0)-65)%ink.length;
const dark='#211043',done=new Set(),pad=n=>String(n).padStart(2,'0');
const {floor,ceil,round,abs,min,max,sign}=Math;
let level,w,h,u,ox,oy,blocks,gates,time,limit,moves,started,drag,leaving,mode;
const menu=$('#menu'),background=$('#background'),intro=$('#intro'),options=$('#options');
let muted=false,motion=true,last=performance.now(),dirty=true,readout='';
function preferences(){
  $('#sound').textContent=muted?'Âm tắt':'Âm bật';
  $('#motion').textContent=motion?'Nền bật':'Nền tắt';
  $('#sound').setAttribute('aria-pressed',String(!muted));
  $('#motion').setAttribute('aria-pressed',String(motion));
  $('#sound-option').setAttribute('aria-pressed',String(!muted));
  $('#motion-option').setAttribute('aria-pressed',String(motion));
  try{localStorage.setItem('SlideBlock.Menu',JSON.stringify({muted,motion}))}catch{}
}
function changeSound(){muted=!muted;if(muted)stopSounds();preferences()}
let lastVideoTime=-1,nextVideoCheck=0;
function videoState(){
  if(menu.hidden||document.hidden||!motion){background.pause();return}
  lastVideoTime=background.currentTime;
  nextVideoCheck=performance.now()+1500;
  if(background.paused||background.ended){
    background.play().catch(error=>{
      // A quick return to gameplay can interrupt a pending play request.
      if(error.name!=='AbortError')console.warn('Menu video:',error.message);
    });
  }
}
function checkVideo(now){
  if(!motion||document.hidden||now<nextVideoCheck)return;
  // Retry a suspended player, or reload the local clip if the decoder stopped advancing.
  if(background.error||(!background.paused&&lastVideoTime===background.currentTime&&background.readyState>=2)){
    background.load();
  }
  videoState();
}
function setting(open){
  options.hidden=!open;intro.hidden=open;
}
let page=0,levelName,tipText;
const select=$('#select');
function home(){
  const returning=menu.hidden;
  if(returning)stopSounds();
  mode='menu';dialog.close();$('main').hidden=true;menu.hidden=false;intro.hidden=false;select.hidden=true;
  if(returning&&motion&&background.readyState>=1)background.currentTime=0;
  videoState();
}
function choose(index){
  menu.hidden=true;videoState();$('main').hidden=false;
  load(index);
}
function renderCards(){
  const start=page*5;
  $('#cards').replaceChildren(...levels.slice(start,start+5).map((data,offset)=>{
    const index=start+offset,rows=data.grid;
    const cols=rows[0].length,n=rows.length;
    const b=document.createElement('button'),num=document.createElement('b'),sample=document.createElement('div'),
      name=document.createElement('strong'),size=document.createElement('small');
    b.onclick=()=>choose(index);num.textContent=pad(index+1);name.textContent=data.title;
    sample.className='mini';sample.style.gridTemplateColumns='repeat('+cols+',1fr)';
    sample.style.gridTemplateRows='repeat('+n+',1fr)';
    size.textContent=(done.has(index)?'✓  ':'')+cols+' × '+n;
    if(done.has(index))size.className='complete';
    for(const id of rows.join('')){
      const tile=document.createElement('i');
      tile.style.background=ink[colorIndex(id)]||(id==='#'?'#756997':'#392369');
      sample.append(tile);
    }
    b.append(num,sample,name,size);return b;
  }));
  $('#pageNav').hidden=levels.length<=5;
  $('#pageNav span').textContent=(page+1)+' / '+ceil(levels.length/5);
  $('#prev').disabled=page===0;$('#next').disabled=start+5>=levels.length;
}
function playGame(){
  home();intro.hidden=true;select.hidden=false;
  page=floor((level||0)/5);renderCards();
}
$('#select-back').onclick=home;
$('#prev').onclick=()=>{page--;renderCards()};
$('#next').onclick=()=>{page++;renderCards()};
try{
  const saved=JSON.parse(localStorage.getItem('SlideBlock.Menu'));
  muted=saved?.muted===true;motion=saved?.motion!==false;
}catch{}
$('#play').onclick=playGame;
$('#setting').onclick=()=>setting(true);
$('#back').onclick=()=>setting(false);
$('#home').onclick=home;
$('#motion-option').onclick=()=>{motion=!motion;preferences();videoState()};
$('#sound-option').onclick=changeSound;
$('#motion').onclick=$('#motion-option').onclick;
document.addEventListener('visibilitychange',videoState);
background.addEventListener('loadeddata',videoState);
function load(i){
  stopSounds();
  level=i;dialog.close();mode='play';started=false;moves=0;drag=leaving=null;
  const {title,seconds,tip='',grid:rows,gates:edges}=levels[i];
  time=limit=seconds;h=rows.length;w=rows[0].length;u=480/max(w,h);ox=292-u*w/2;oy=292-u*h/2;
  blocks=[];gates=[];
  function shape(id,points){
    const x=min(...points.map(v=>v[0])),y=min(...points.map(v=>v[1]));
    const cells=points.map(([a,b])=>[a-x,b-y]);
    const p={id,x,y,cells,w:max(...cells.map(c=>c[0]))+1,h:max(...cells.map(c=>c[1]))+1,
      color:ink[colorIndex(id)]||'#675795'};
    blocks.push(p);return p;
  }
  rows.forEach((r,y)=>[...r].forEach((id,x)=>{if(id==='#')shape('#',[[x,y]])}));
  const exits=new Map(edges.map(g=>[colorIndex(g.color),g]));
  for(const {id,pts} of levels[i].regions){
    const {color,side,start:k,span}=exits.get(colorIndex(id));
    const p=shape(id,pts),v='LR'.includes(side);
    p.letter=color;
    p.gate={side,v,p,span,slack:span-(v?p.h:p.w),x:v?(side==='L'?0:w-p.w):k,y:v?k:(side==='U'?0:h-p.h)};
    gates.push(p.gate);
  }
  levelName=title;tipText=tip;
  resetBoosts();
  $('#level').textContent='Level '+pad(i+1);
  last=performance.now();dirty=true;readout='';hud();
}
function hud(){
  const n=ceil(time),cleared=gates.filter(g=>g.out).length;
  let note=started?moves+' lượt kéo':tipText;
  if(targeting)note=targeting==='hammer'?'Chọn một khối để phá · Bấm lại búa để hủy':'Chọn một khối để phá cả màu · Bấm lại để hủy';
  if(freezeLeft>0)note='Đóng băng '+ceil(freezeLeft)+'s  ·  '+note;
  const key=[n,moves,cleared,note,used.size,!!drag,!!leaving,!!breaking].join('/');
  if(key===readout)return;readout=key;
  $('#clock').textContent=pad(floor(n/60))+':'+pad(n%60);
  $('#count').textContent='Đã dọn   '+cleared+' / '+gates.length;
  $('#bar').style.width=min(100,n/limit*100)+'%';
  $('#bar').style.background=freezeLeft>0?'#7df3ff':n<=10?ink[2]:'';
  $('#clock').style.color=freezeLeft>0?'#7df3ff':n<=10?'#ff8897':'';
  $('#tip').textContent=note;
  for(const id of boostIds){
    const b=$('#'+id);b.dataset.count=used.has(id)?'0':'1';
    b.disabled=!!drag||!!leaving||!!breaking||used.has(id);
    if(id!=='freeze')b.setAttribute('aria-pressed',String(targeting===id));
  }
}
function show(state){
  stopTargeting();mode=state;
  const pause=state==='paused',lost=state==='lost',end=level===levels.length-1;
  if(state==='won'){done.add(level);sound('win',.66)}
  if(lost)timeoutSound();
  $('dialog small').textContent='MÀN '+pad(level+1)+'   /   '+levelName;
  $('dialog h2').textContent=pause?'Tạm dừng':lost?'Hết giờ':end&&done.size===levels.length?'Hoàn tất!':'Qua màn!';
  $('dialog p').textContent=moves+' lượt kéo   /   '+gates.filter(g=>g.out).length+' khối đã dọn';
  $('#go').textContent=pause?'Tiếp tục':lost?'Thử lại':end?'Về màn 01':'Màn tiếp theo';
  $('#toggles').hidden=!pause;
  dialog.showModal();
}
function cancel(){
  if(!drag||drag.snap)return;
  drag.p.x=drag.x;drag.p.y=drag.y;drag=null;dirty=true;
}
function pause(){
  if(mode==='play'){cancel();show('paused')}
  else if(mode==='paused'){dialog.close();mode='play';last=performance.now()}
}
$('#go').onclick=()=>mode==='paused'?pause():load(mode==='lost'?level:(level+1)%levels.length);
$('#again').onclick=playGame;
$('#sound').onclick=changeSound;
$('#reset').onclick=()=>load(level);$('#pause').onclick=pause;
dialog.oncancel=e=>e.preventDefault();
window.addEventListener('keydown',e=>{
  if(e.repeat)return;
  if(!menu.hidden){
    if(e.key==='Escape'&&!select.hidden){home();clickSound()}
    else if(e.key==='Escape'&&!options.hidden){setting(false);clickSound()}
    if(e.key==='Enter'&&e.target===document.body&&!intro.hidden){playGame();clickSound()}
    return;
  }
  if(e.key==='Escape'&&targeting){stopTargeting();clickSound();return}
  if(['Escape',' '].includes(e.key)){e.preventDefault();pause();clickSound()}
  if(e.key.toLowerCase()==='r'){load(level);clickSound()}
});
window.addEventListener('blur',()=>{if(mode==='play'&&started)pause()});
function position(e){
  const r=canvas.getBoundingClientRect();
  return [((e.clientX-r.left)*584/r.width-ox)/u,((e.clientY-r.top)*584/r.height-oy)/u];
}
function pickAt(x,y){
  return blocks.find(b=>b.gate&&b.cells.some(([a,c])=>floor(x-b.x)===a&&floor(y-b.y)===c));
}
canvas.onpointerdown=e=>{
  if(e.button!==0||mode!=='play'||drag||leaving||breaking)return;
  const [x,y]=position(e),p=pickAt(x,y);
  if(!p)return;
  if(targeting){breakTarget(p);return}
  const occupied=new Uint8Array(w*h),free=new Uint8Array(w*h);
  for(const b of blocks)if(b!==p)for(const [a,c] of b.cells)occupied[b.x+a+(b.y+c)*w]=1;
  for(let j=0;j<=h-p.h;j++)for(let i=0;i<=w-p.w;i++)
    free[j*w+i]=p.cells.every(([a,c])=>!occupied[i+a+(j+c)*w]);
  drag={p,free,x:p.x,y:p.y,dx:x-p.x,dy:y-p.y,tx:p.x,ty:p.y,key:e.pointerId};
  canvas.setPointerCapture(e.pointerId);started=dirty=true;sound('block-pickup',.58);
};
canvas.onpointerleave=()=>{if(hover){hover=null;dirty=true}};
canvas.onpointermove=e=>{
  if(targeting){hover=pickAt(...position(e));dirty=true;return}
  if(e.pointerId!==drag?.key||drag.snap)return;
  const [x,y]=position(e);drag.tx=x-drag.dx;drag.ty=y-drag.dy;
};
canvas.onpointercancel=canvas.onlostpointercapture=e=>{if(drag?.key===e.pointerId)cancel()};
function can(a,b,horiz){
  const x=horiz?a:b,y=horiz?b:a;
  return x>=0&&x<w&&y>=0&&y<h&&drag.free[x+y*w];
}
function sweep(start,end,cross,horiz){
  const a=floor(cross),b=ceil(cross),dir=sign(end-start);
  if(!dir)return start;
  for(let k=dir>0?floor(start):ceil(start);dir*(end-k)>0;k+=dir)
    if(!can(k+dir,a,horiz)||!can(k+dir,b,horiz))return k;
  return end;
}
const narrow=(x,y,axis)=>can(x,y,axis)&&!can(x,y-1,axis)&&!can(x,y+1,axis);
function guide(before,pos,pointer,wall,advance,axis,step){
  const lane=round(pos),dif=lane-pos,crossed=(before-lane)*(pos-lane)<=0;
  if(!dif||abs(dif)>.4)return pos;
  if(narrow(wall+sign(advance-wall),lane,axis)){
    if(!crossed&&abs(pointer-lane)>.4)return pos;
  }else if(abs(dif)>.085||abs(pointer-lane)>.12)return pos;
  if(sweep(pos,lane,wall,!axis)!==lane||sweep(wall,advance,lane,axis)===wall)return pos;
  return crossed||abs(dif)<=step?lane:pos+sign(dif)*step;
}
// Match SlideMotor. Only assist in the last unobstructed cell and keep the
// pointer target independent so reversing a drag immediately disengages.
function fitsGate(g,x,y){
  return g.v?x===g.x&&y>=g.y&&y<=g.y+g.slack:y===g.y&&x>=g.x&&x<=g.x+g.slack;
}
function pullTarget(){
  if(!drag||drag.snap)return null;
  const {p,tx,ty,free}=drag,g=p.gate,{v,side}=g;
  const shift=max(0,min(g.slack,round(v?ty-g.y:tx-g.x)));
  const x=g.x+(v?0:shift),y=g.y+(v?shift:0);
  if(!free[y*w+x])return null;
  const depth=abs(v?p.x-x:p.y-y),lateral=abs(v?p.y-y:p.x-x);
  if(depth>1||lateral>.35||(depth===1&&lateral>0))return null;
  const aimDepth=(v?tx-x:ty-y)*(side==='R'||side==='D'?-1:1);
  return aimDepth<.9999&&abs(v?ty-y:tx-x)<=.35?{x,y}:null;
}
function step(dt){
  const {p}=drag,pull=pullTarget();
  const tx=pull?pull.x:drag.tx,ty=pull?pull.y:drag.ty;
  let {x,y}=p;
  const dx=tx-x,dy=ty-y,dist=Math.hypot(dx,dy);
  if(dist<1e-7)return;
  const f=min(1-Math.exp(-dt/.054),29*dt/dist),first=abs(dx)>=abs(dy);
  const a=abs(dx)<.0001?tx:x+f*dx,b=abs(dy)<.0001?ty:y+f*dy;
  if(first)x=sweep(x,a,y,true);
  y=sweep(y,b,x,false);x=sweep(x,a,y,true);
  if(!first)y=sweep(y,b,x,false);
  if(x!==a&&y===b){y=guide(p.y,y,ty,x,a,true,29*dt);x=sweep(x,a,y,true)}
  else if(y!==b&&x===a){x=guide(p.x,x,tx,y,b,false,29*dt);y=sweep(y,b,x,false)}
  p.x=x;p.y=y;
}
function predict(pos,cross,goal,other,axis){
  const cell=round(pos),dir=sign(goal-pos);
  if(!dir||cross!==round(cross)||abs(other-cross)>.4)return cell;
  for(let k=floor(pos);k<=ceil(pos);k++){
    const exit=k+dir;
    if(narrow(k,cross,axis)&&!narrow(exit,cross,axis)&&(goal-exit)*dir>=-.001&&
       (exit-cell)*dir>0&&sweep(pos,exit,cross,axis)===exit)return exit;
  }
  return cell;
}
function target(){
  const {p,tx,ty}=drag;
  const pull=pullTarget();if(pull)return [pull.x,pull.y];
  return [predict(p.x,p.y,tx,ty,true),predict(p.y,p.x,ty,tx,false)];
}
canvas.onpointerup=e=>{
  if(e.pointerId!==drag?.key||drag.snap)return;
  canvas.onpointermove(e);
  const [x,y]=target(),{p}=drag;
  const far=abs(x-p.x)>.5||abs(y-p.y)>.5;
  drag.snap={x,y,a:p.x,b:p.y,t:0,d:far?max(.085,2*(abs(x-p.x)+abs(y-p.y))/29):.085};
};
function resolve(){
  const {p,x,y}=drag;drag=null;
  const exits=fitsGate(p.gate,p.x,p.y);
  if(exits||p.x!==x||p.y!==y)moves++;
  if(exits){
    leaving={p,t:0};sound('block-out',.45);
  }else sound('block-drop-down',.88);
}
function tick(dt){
  const frozen=started?min(dt,freezeLeft):0;
  freezeLeft-=frozen;
  const effect=leaving||breaking;
  if(effect){
    dirty=true;
    if((effect.t+=dt/.24)>=1){
      for(const p of breaking?breaking.pieces:[leaving.p])p.gate.out=true;
      blocks=blocks.filter(b=>!b.gate?.out);
      leaving=breaking=null;
      if(gates.every(g=>g.out))show('won');
    }
    return;
  }
  if(started){time=max(0,time-(dt-frozen));if(!time){cancel();show('lost');return}}
  if(!drag)return;
  dirty=true;
  const {snap:s,p}=drag;
  if(s){
    s.t+=dt/s.d;
    if(s.t>=1){p.x=s.x;p.y=s.y;resolve()}
    else{const k=1-(1-s.t)**3;p.x=s.a+(s.x-s.a)*k;p.y=s.b+(s.y-s.b)*k}
  }else{
    dt=min(.1,dt);const count=ceil(dt*232);
    for(let i=0;i<count;i++)step(dt/count);
  }
}
function box(x,y,a,b,c,r=10){
  ctx.fillStyle=c;ctx.beginPath();ctx.roundRect(x,y,a,b,r);ctx.fill();
}
function dot(x,y,r,c){
  ctx.fillStyle=c;ctx.beginPath();ctx.arc(x,y,r,0,Math.PI*2);ctx.fill();
}
function mark(x,y,r,p){
  dot(x,y,r,dark);ctx.font='bold '+r*1.15+'px Arial';ctx.fillStyle=p.color;
  ctx.textAlign='center';ctx.textBaseline='middle';ctx.fillText(p.letter,x,y+1);
}
function gate(g){
  if(g.out)return;
  const {v,p,side}=g,span=u*g.span-8,focus=p.color===drag?.p.color;
  const x=ox+(v?(side==='L'?-26:w*u+26):(g.x+g.span/2)*u);
  const y=oy+(v?(g.y+g.span/2)*u:(side==='U'?-26:h*u+26));
  const a=v?50:span,b=v?span:50;
  box(x-a/2,y-b/2,a,b,p.color,10);
  if(!focus)box(x-a/2+3,y-b/2+3,a-6,b-6,dark+'d9',7);
  ctx.save();
  ctx.translate(x,y);
  ctx.rotate({R:0,D:Math.PI/2,L:Math.PI,U:-Math.PI/2}[side]);
  ctx.lineWidth=3;ctx.strokeStyle=focus?dark:p.color;ctx.lineJoin='round';
  ctx.beginPath();ctx.arc(0,0,15.5,0,Math.PI*2);ctx.stroke();
  ctx.beginPath();ctx.moveTo(8,0);ctx.lineTo(-5,-7);ctx.lineTo(-5,7);ctx.closePath();ctx.stroke();
  ctx.restore();
}
function drawPull(g,opacity){
  const {p,v,side}=g,span=g.span*u;
  const x=ox+(side==='R'?w:g.x)*u,y=oy+(side==='D'?h:g.y)*u;
  const inward=side==='L'||side==='U'?1:-1,time=performance.now()/1000;
  ctx.save();
  // Local x points into the board, local y spans the opening.
  ctx.transform(v?inward:0,v?0:inward,v?0:1,v?1:0,x,y);
  if(!g.glow){
    g.glow=ctx.createLinearGradient(0,0,u,0);
    const rgb=p.color.slice(1).match(/../g).map(c=>round(parseInt(c,16)*.45+255*.55)).join(',');
    for(let i=0;i<=8;i++)g.glow.addColorStop(i/8,'rgba('+rgb+','+(1-i/8)**2+')');
  }
  ctx.globalAlpha=opacity*(.57+.1*Math.sin(time*10));
  ctx.fillStyle=g.glow;ctx.fillRect(0,4,u,span-8);
  ctx.globalAlpha=.94*opacity;box(-1.5,6,3,span-12,'white',2);
  const count=g.span*8;
  for(let i=0;i<count;i++){
    const t=(time*(1.55+.17*(i%3))+i*.618)%1;
    const d=(.96-.92*t*t)*u,streak=min(u-d,u*(.035+.19*t));
    const across=span*(.5+((i+.5)/count-.5)*(.94-.18*t*t));
    const width=u*(i%3===0?.035:.022);
    ctx.globalAlpha=opacity*Math.sin(t*Math.PI);
    box(d,across-width/2,streak,width,'white',width/2);
    dot(d,across,width*.85,'white');
  }
  ctx.restore();
}
function piece(p){
  if(breaking?.pieces.includes(p)){drawBreak(p);return}
  const held=p===drag?.p,fixed=!p.gate,t=p===leaving?.p?leaving.t:0;
  const side=p.gate?.side;
  const x=ox+u*(p.x+t*(side==='L'?-1:side==='R'?1:0));
  const y=oy+u*(p.y+t*(side==='U'?-1:side==='D'?1:0));
  const rect=p.w*p.h===p.cells.length;
  ctx.save();ctx.globalAlpha=1-t*t;
  function shape(x,y,c,inset){
    const units=rect?[[0,0,p.w,p.h]]:[];
    if(!rect)for(const [a,b] of p.cells){
      const has=(i,j)=>p.cells.some(([k,l])=>i===k&&j===l);
      const right=has(a+1,b),down=has(a,b+1);
      // Cover the intersection inside solid 2x2 portions of irregular pieces.
      if(right&&down&&has(a+1,b+1))units.push([a,b,2,2]);
      else{
        units.push([a,b,right?2:1,1]);
        if(down)units.push([a,b,1,2]);
      }
    }
    for(const [a,b,i,j] of units)
      box(x+a*u+inset,y+b*u+inset,i*u-inset*2,j*u-inset*2,c,u*(fixed?.11:.17));
  }
  if(held){
    const [a,b]=target();shape(ox+a*u,oy+b*u,'#ffffff35',4);
  }
  if(held||targets(p,hover))shape(x,y,'white',1);
  shape(x,y+3,dark,6);
  const grad=ctx.createLinearGradient(x,y+5,x,y+p.h*u-5);
  grad.addColorStop(0,'#ecffff');grad.addColorStop(.04,p.color);
  grad.addColorStop(.87,p.color);grad.addColorStop(1,'#243552');
  shape(x,y,grad,6);
  if(p===leaving?.p)drawPull(p.gate,1-t);
  else if(held){
    const {snap}=drag;
    if(pullTarget()||(snap&&fitsGate(p.gate,snap.x,snap.y)))drawPull(p.gate,1);
  }
  if(fixed){
    ctx.beginPath();ctx.roundRect(x+6,y+6,u-12,u-12,11);ctx.clip();ctx.strokeStyle='#ffffff15';ctx.lineWidth=5;
    for(let i=0;i<u*2;i+=19){ctx.beginPath();ctx.moveTo(x+i,y);ctx.lineTo(x+i-u,y+u);ctx.stroke()}
  }else if(!t)mark(x+u*(rect?p.w/2:p.cells[0][0]+.5),y+u*(rect?p.h/2:p.cells[0][1]+.5),u*.18,p);
  ctx.restore();
}
function draw(){
  ctx.setTransform(2,0,0,2,0,0);ctx.clearRect(0,0,584,584);
  box(0,0,584,584,'#260a52',36);box(3,3,578,578,'#bd85ff',34);box(6,9,572,571,'#6029ac',30);box(12,14,560,556,'#3c1b76',25);box(ox-6,oy-6,w*u+12,h*u+12,dark,19);
  for(let j=0;j<h;j++)for(let i=0;i<w;i++){
    const x=ox+i*u,y=oy+j*u;
    box(x+1.5,y+1.5,u-3,u-3,'#412879',11);dot(x+u/2,y+u/2,2.5,'#6548a6');
  }
  let shown=0;
  for(const g of gates)if(!g.out){
    const flag=1<<colorIndex(g.p.id);
    if(!(shown&flag)){gate(g);shown|=flag}
  }
  blocks.filter(p=>p!==drag?.p&&p!==leaving?.p).forEach(piece);
  if(drag)piece(drag.p);if(leaving)piece(leaving.p);
}
function frame(now){
  if(!menu.hidden){checkVideo(now);requestAnimationFrame(frame);return}
  if(mode==='play')tick(max(0,(now-last)/1000));last=now;
  hud();if(dirty){draw();dirty=false}
  requestAnimationFrame(frame);
}
preferences();videoState();requestAnimationFrame(frame);
