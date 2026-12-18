// Optional generation of the shared UI textures. Run with playwright-core and Edge.
const {chromium}=require('playwright-core'),path=require('node:path');
const colors={
 gear:['#fff77e','#ffbf13','#ff9e0b','#df6601','#80330b'],
 retry:['#ffa7d9','#ff59a3','#f53483','#b51460','#711340'],
 freeze:['#9af9ff','#37beff','#0588f6','#1951bc','#112975'],
 hammer:['#f4acff','#cc61ff','#a341f3','#6520c1','#440b92'],
 colorClear:['#dfff80','#90f440','#46c928','#1a8b39','#0a5d3a'],
 back:['#9af9ff','#37beff','#0588f6','#1951bc','#112975'],
 level:['#fff67a','#ffc017','#ffa000','#d96504','#863700'],
 timer:['#b194ff','#9257ed','#7038cc','#482296','#35136a']
};
const teeth=Array.from({length:32},(_,i)=>{
 const a=(i*11.25-5.625)*Math.PI/180,r=i%4<2?26:19;
 return (i?'L':'M')+(r*Math.cos(a))+' '+(r*Math.sin(a));
}).join('');
const icons={
  gear:'<path fill-rule="evenodd" d="'+teeth+'ZM0 -8A8 8 0 1 0 .01 -8Z"/>',
  back:'<path d="M-24 0L0 -22V-10H22V10H0V22Z"/>',
  retry:'<path d="M3 -23A23 23 0 1 1 -22 7L-11 5A12 12 0 1 0 3 -12V-4L-16 -18L3 -31Z"/>',
  freeze:'<g stroke="#fff" stroke-width="5">'+[0,60,120,180,240,300].map(a=>'<path transform="rotate('+a+')" d="M0 0V-26 M-8 -18L0 -11L8 -18" fill="none"/>').join('')+'</g><circle r="5" fill="#a7f9ff" stroke-width="2"/>',
  hammer:'<g transform="rotate(38)"><rect x="-6" y="-10" width="12" height="39" rx="4" fill="#ffa427"/><rect x="-21" y="-24" width="42" height="21" rx="4" fill="#d7f5ff"/><path d="M-12 -23V-4M12 -23V-4" stroke="#749ecf" stroke-width="3"/></g><path d="M-20 -21V-12M-25 -16H-15" stroke="#fff780" stroke-width="4"/>',
  colorClear:'<path fill="#fff" d="M0 -30L5 -20L16 -18L8 -10L10 1L0 -4L-10 1L-8 -10L-16 -18L-5 -20Z"/>'+[-19,0,19].map(x=>'<rect x="'+(x-7)+'" y="'+(x?5:10)+'" width="14" height="14" rx="4" fill="#ff619f"/><path d="M'+(x-3)+' '+(x?9:14)+'h6" stroke="#ffdeed" stroke-width="2"/>').join('')
};
function control(id,w,h){
 const [a,b,c,d,e]=colors[id],r=id==='level'?30:23;
 const symbol=icons[id]||'';
 const group=(y,stroke,fill)=>'<g transform="translate('+w/2+' '+y+')" stroke="'+stroke+'" stroke-width="5" fill="'+fill+'" paint-order="stroke fill" stroke-linejoin="round" stroke-linecap="round">'+symbol+'</g>';
 return '<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'"><defs>'+
  '<linearGradient id="paint" x1="0" y1="0" x2="0" y2="1"><stop stop-color="'+a+'"/><stop offset=".47" stop-color="'+b+'"/><stop offset=".5" stop-color="'+c+'"/><stop offset="1" stop-color="'+b+'"/></linearGradient></defs>'+
  '<rect x="1" y="5" width="'+(w-2)+'" height="'+(h-5)+'" rx="'+r+'" fill="#180631" opacity=".65"/>'+
  '<rect x="2" y="2" width="'+(w-4)+'" height="'+(h-8)+'" rx="'+r+'" fill="'+d+'" stroke="#1c0b3e" stroke-width="4"/>'+
  '<rect x="4" y="4" width="'+(w-8)+'" height="'+(h-17)+'" rx="'+(r-2)+'" fill="'+a+'"/>'+
  '<rect x="7" y="8" width="'+(w-14)+'" height="'+(h-23)+'" rx="'+(r-5)+'" fill="url(#paint)"/>'+
  (id==='timer'?'<rect x="9" y="9" width="'+(w-18)+'" height="'+(h-25)+'" rx="16" stroke="#462086" stroke-width="3" fill="#321466"/>':
   '<path d="M15 19Q18 11 27 11" stroke="#fff" stroke-width="4" fill="none" stroke-linecap="round" opacity=".92"/>')+
  group(h/2-1,e,e)+group(h/2-4,e,'white')+'</svg>';
}
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{for(const id of Object.keys(colors)){
  if(process.argv.length>2&&!process.argv.slice(2).includes(id))continue;
  const [width,height]=id==='level'?[212,70]:id==='timer'?[218,134]:[88,90];
  const page=await browser.newPage({viewport:{width,height},deviceScaleFactor:3});
  await page.setContent('<style>body{margin:0}</style>'+control(id,width,height));
  await page.screenshot({path:path.join(__dirname,'../Assets/Resources/UI',id+'.png'),omitBackground:true});await page.close();
 }}finally{await browser.close()}
})();
