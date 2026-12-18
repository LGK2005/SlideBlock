const fs=require('node:fs'),path=require('node:path');
const input=path.join(__dirname,'../Assets/Resources/Levels');
// Match Unity's four-neighbor grouping, including repeated letters on separate islands.
function regionsFor(grid,gates){
  const h=grid.length,w=grid[0].length,seen=new Set(),regions=[];
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const id=grid[y][x];
    if(!/[A-Z]/.test(id)||seen.has(x+y*w))continue;
    const pts=[];
    function visit(a,b){
      if(grid[b]?.[a]!==id||seen.has(a+b*w))return;
      seen.add(a+b*w);pts.push([a,b]);
      visit(a-1,b);visit(a+1,b);visit(a,b-1);visit(a,b+1);
    }
    visit(x,y);
    pts.sort(([a,b],[c,d])=>b-d||a-c);
    regions.push({id,pts});
  }
  const occupied=new Set();
  for(const gate of gates){
    const vertical='LR'.includes(gate.side),axis=vertical?1:0;
    const widths=regions.filter(r=>(r.id.charCodeAt(0)-gate.color.charCodeAt(0))%6===0)
      .map(r=>r.pts.map(cell=>cell[axis])).map(a=>Math.max(...a)-Math.min(...a)+1);
    const required=Math.max(...widths);
    if(gate.span==null||gate.span===0)gate.span=required;
    if(!Number.isInteger(gate.span)||gate.span<required||gate.start+gate.span>(vertical?h:w))
      throw Error('Invalid gate width for '+gate.color);
    for(let i=gate.start;i<gate.start+gate.span;i++){
      const k=gate.side+i;
      if(occupied.has(k))throw Error('Overlapping gate '+gate.color);
      occupied.add(k);
    }
  }
  return regions.sort((a,b)=>a.id.charCodeAt(0)-b.id.charCodeAt(0));
}
const levels=fs.readdirSync(input).filter(f=>f.endsWith('.json')).sort().map(file=>{
  try{
    const data=JSON.parse(fs.readFileSync(path.join(input,file),'utf8').replace(/^\uFEFF/,''));
    const {title,seconds,grid,gates}=data;
    if(!title?.trim()||!Number.isInteger(seconds)||seconds<1)throw Error('Invalid title or time limit');
    if(!Array.isArray(grid)||grid.length<2||grid.length>8||
       !grid.every(row=>typeof row==='string'&&/^[A-Z.#]{2,8}$/.test(row)&&row.length===grid[0].length))
      throw Error('Invalid grid');
    const colors=new Set([...grid.join('')].filter(id=>/[A-Z]/.test(id))
      .map(id=>String.fromCharCode(65+(id.charCodeAt(0)-65)%6)));
    if(!colors.size||!Array.isArray(gates)||gates.length!==colors.size||
       !gates.every(g=>colors.delete(g.color)&&/^[LRUD]$/.test(g.side)&&Number.isInteger(g.start)&&g.start>=0))
      throw Error('Expected one gate per color with a side and start');
    data.regions=regionsFor(grid,gates);
    return data;
  }catch(error){throw Error(file+' - '+error.message)}
});
if(!levels.length)throw Error('No JSON levels found');
const dest=path.join(__dirname,'../Build/HTML');
fs.mkdirSync(dest,{recursive:true});
const page=fs.readFileSync(path.join(__dirname,'page.html'),'utf8')
  .replace('/*STYLE*/',()=>fs.readFileSync(path.join(__dirname,'game.css'),'utf8'));
const sfxDir=path.join(__dirname,'../Assets/Resources/SFX');
const samples=Object.fromEntries(fs.readdirSync(sfxDir).filter(f=>f.endsWith('.wav')).map(f=>
  [path.basename(f,'.wav'),fs.readFileSync(path.join(sfxDir,f)).toString('base64')]));
const code=['play.js','audio.js','boosters.js'].map(file=>fs.readFileSync(path.join(__dirname,file),'utf8')).join('\n');
const resources=path.join(__dirname,'../Assets/Resources/Menu');
const assets={
  'game-name.png':path.join(resources,'game-name.png'),
  'play.png':path.join(resources,'play.png'),
  'setting.png':path.join(resources,'setting.png'),
  'bg-loop-video.mp4':path.join(__dirname,'../Assets/StreamingAssets/bg-loop-video.mp4')
};
for(const name of fs.readdirSync(path.join(resources,'../UI')).filter(f=>f.endsWith('.png')))
  assets[name]=path.join(resources,'../UI',name);
const html=page.replace('/*DATA*/',()=>JSON.stringify(levels).replaceAll('<','\\u003c'))
  .replace('/*GAME*/',()=>code.replace('/*SFX*/',()=>JSON.stringify(samples)))
  .replace(/@asset\(([^)]+)\)/g,(_,file)=>{
    const mime=file.endsWith('.mp4')?'video/mp4':'image/png';
    return 'data:'+mime+';base64,'+fs.readFileSync(assets[file]).toString('base64');
  });
fs.writeFileSync(path.join(dest,'index.html'),html);
console.log(levels.length,'levels written to',dest);
