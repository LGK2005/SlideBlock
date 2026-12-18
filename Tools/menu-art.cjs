// Optional. Rebuild the shared interface sprites using playwright-core and Edge.
// Both players load the checked-in PNGs, so normal builds don't need this tool.
const {chromium}=require('playwright-core'),path=require('node:path');
function sprite(play){
  const w=play?340:280,h=play?100:88,r=play?32:29;
  const colors=play?['#cbff4f','#71e927','#47cb08','#38ba06','#14892b','#064526','#ecff99']:
                    ['#76f4ff','#32caff','#15a7fa','#0f94f2','#1459bc','#102c75','#c9fbff'];
  const [top,mid,edge,low,depth,outline,shine]=colors;
  const y=play?44:38;
  const cog=Array.from({length:32},(_,i)=>{
    const a=(i*11.25-5.625)*Math.PI/180,r=i%4<2?19:14;
    return (i?'L':'M')+(r*Math.cos(a))+' '+(r*Math.sin(a));
  }).join('');
  const icon=play?'<path d="M-14 -17Q-14 -25 -6 -21L20 -5Q27 0 20 5L-6 21Q-14 25 -14 17Z"/>':
    '<path fill-rule="evenodd" d="'+cog+'ZM0 -6A6 6 0 1 0 .01 -6Z"/>';
  function content(d,color,border){
    return '<g fill="'+color+'" stroke="'+border+'" stroke-width="5" stroke-linejoin="round" paint-order="stroke fill" transform="translate(0 '+d+')">'+
      '<g transform="translate('+(play?99:67)+' '+y+')">'+icon+'</g>'+
      '<text text-anchor="middle" x="'+(play?198:163)+'" y="'+(play?60:49)+'" style="font-family:Arial Black,Segoe UI;font-size:'+(play?52:35)+'px;font-weight:900;letter-spacing:-1px">'+(play?'Play':'Setting')+'</text></g>';
  }
  return '<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'"><defs>'+
    '<linearGradient id="face" x1="0" y1="0" x2="0" y2="1"><stop stop-color="'+top+'"/><stop offset=".48" stop-color="'+mid+'"/><stop offset=".5" stop-color="'+edge+'"/><stop offset="1" stop-color="'+low+'"/></linearGradient></defs>'+
    '<rect x="3" y="7" width="'+(w-6)+'" height="'+(h-7)+'" rx="'+r+'" fill="#16072c" opacity=".65"/>'+
    '<rect x="2" y="2" width="'+(w-4)+'" height="'+(h-9)+'" rx="'+r+'" fill="'+depth+'" stroke="#210f39" stroke-width="4"/>'+
    '<rect x="4" y="4" width="'+(w-8)+'" height="'+(h-20)+'" rx="'+(r-2)+'" fill="'+shine+'"/>'+
    '<rect x="7" y="9" width="'+(w-14)+'" height="'+(h-27)+'" rx="'+(r-5)+'" fill="url(#face)"/>'+
    '<path d="M17 25 Q21 14 36 14 L46 14" fill="none" stroke="white" stroke-width="5" stroke-linecap="round" opacity=".87"/>'+
    '<ellipse cx="'+(w-22)+'" cy="'+(h-33)+'" rx="6" ry="2.8" transform="rotate(-45 '+(w-22)+' '+(h-33)+')" fill="#fff" opacity=".55"/>'+
    content(3,outline,outline)+content(0,'white',outline)+'</svg>';
}
(async()=>{
  const browser=await chromium.launch({channel:'msedge',headless:true});
  try{
    for(const play of [true,false]){
      const page=await browser.newPage({viewport:{width:play?340:280,height:play?100:88},deviceScaleFactor:3});
      await page.setContent('<style>body{margin:0}</style>'+sprite(play));
      await page.screenshot({path:path.join(__dirname,'../Assets/Resources/Menu',play?'play.png':'setting.png'),omitBackground:true});
      await page.close();
    }
  }finally{await browser.close()}
})();
