const boostIds=['freeze','hammer','colorClear'];
const freezeSeconds=10;
let targeting,hover,breaking,freezeLeft,used;
function resetBoosts(){
  used=new Set();freezeLeft=0;breaking=targeting=hover=null;
}
function stopTargeting(){
  targeting=hover=null;dirty=true;
}
function boost(id){
  if(used.has(id)||mode!=='play'||drag||leaving||breaking)return;
  if(id==='freeze'){
    used.add(id);freezeLeft=freezeSeconds;sound('freeze',.56);
  }else{
    targeting=targeting===id?null:id;
    hover=null;
  }
  dirty=true;hud();
}
function targets(p,focus){
  return targeting&&focus&&p.gate&&(p===focus||targeting==='colorClear'&&p.color===focus.color);
}
function breakTarget(p){
  breaking={pieces:blocks.filter(b=>targets(b,p)),t:0};
  if(targeting==='colorClear')sound('break-all',.65);
  else sound('break',.52);
  used.add(targeting);stopTargeting();started=true;hud();
}
function drawBreak(p){
  const t=breaking.t,size=u*.82*(1-t);
  for(const [dx,dy] of p.cells){
    const x=ox+(p.x+dx+.5)*u,y=oy+(p.y+dy+.5)*u;
    box(x-size/2,y-size/2,size,size,p.color,size*.2);
    for(const a of [-1,1])for(const b of [-1,1])
      dot(x+u*t*a*.46,y+u*t*b*.46,u*.09*(1-t),'white');
  }
}
for(const id of boostIds)$('#'+id).onclick=()=>boost(id);
