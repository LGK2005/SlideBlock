// Keep sounds inline so that the downloaded game also works offline.
const samples=/*SFX*/;
const clips=new Map(),voices=new Set();
let audio,soundSession=0;
function prepareAudio(){
  if(muted||!window.AudioContext)return;
  if(!audio){
    audio=new AudioContext();
    for(const [name,b64] of Object.entries(samples)){
      const bytes=Uint8Array.from(atob(b64),c=>c.charCodeAt(0));
      clips.set(name,audio.decodeAudioData(bytes.buffer).catch(error=>{
        console.warn('Cannot decode '+name,error);return null;
      }));
    }
  }
  if(audio.state==='suspended')audio.resume().catch(()=>{});
}
function stopSounds(){
  soundSession++;
  for(const voice of voices)voice.stop();
  voices.clear();
}
function startVoice(voice,gain){
  voices.add(voice);
  voice.onended=()=>voices.delete(voice);
  voice.connect(gain).connect(audio.destination);
  voice.start();
}
async function sound(name,volume){
  if(muted)return;
  prepareAudio();
  const session=soundSession,buffer=await clips.get(name);
  if(!buffer||muted||session!==soundSession)return;
  const voice=audio.createBufferSource(),gain=audio.createGain();
  voice.buffer=buffer;gain.gain.value=volume;
  startVoice(voice,gain);
}
function timeoutSound(){
  if(muted||!audio)return;
  const t=audio.currentTime,voice=audio.createOscillator(),gain=audio.createGain();
  voice.frequency.value=290;voice.frequency.linearRampToValueAtTime(100,t+.55);
  gain.gain.value=.001;gain.gain.linearRampToValueAtTime(.095,t+.008);
  gain.gain.exponentialRampToValueAtTime(.001,t+.55);
  startVoice(voice,gain);voice.stop(t+.55);
}
const clickSound=()=>sound('UI-click',.4);
document.addEventListener('pointerdown',prepareAudio,{once:true,capture:true});
document.addEventListener('keydown',prepareAudio,{once:true,capture:true});
document.addEventListener('click',e=>{
  const button=e.target.closest('button');
  if(button&&button.id!=='freeze')clickSound();
});
