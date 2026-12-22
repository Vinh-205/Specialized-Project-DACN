/* Local soundtrack. A blocked autoplay request can resume on the first gesture. */
(() => {
 const id=s=>document.getElementById(s);
 const sound=id('sound'),power=id('sound-switch'),button=id('sound-action'),toggle=id('mixer-switch');
 const panel=id('mixer'),score=id('score-level'),effects=id('fx-level'),status=id('audio-status');
 const music=new Audio();
 music.preload='metadata';
 music.loop=true;
 const defaultSong=sound.dataset.track;
 const playhead=id('playhead'),elapsed=id('elapsed'),duration=id('duration');
 const clock=seconds=>{
  const n=Math.max(0,Math.round(seconds)),pad=x=>String(x).padStart(2,'0');
  return (n>=3600?Math.floor(n/3600)+':'+pad(Math.floor(n/60)%60):Math.floor(n/60))+':'+pad(n%60);
 };
 music.addEventListener('loadedmetadata',()=>{
  if(!Number.isFinite(music.duration))return;
  playhead.max=Math.floor(music.duration);
  duration.textContent=clock(music.duration);
  playhead.disabled=false;
 });
 music.addEventListener('timeupdate',updatePlayhead);
 function updatePlayhead(){
  if(panel.hidden||playhead.matches(':active'))return;
  playhead.value=music.currentTime;
  elapsed.textContent=clock(music.currentTime);
  playhead.setAttribute('aria-valuetext',elapsed.textContent);
 }
 playhead.oninput=()=>{elapsed.textContent=clock(+playhead.value)};
 playhead.onchange=()=>{music.currentTime=+playhead.value};
 const file=id('song-file'),restore=id('restore-song');
 let localUrl;
 let mode='on',ctx,bus,lastNote=0,errorTimeout;
 // Remember a deliberate mute for this tab. A fresh visit starts with sound enabled.
 try{if(sessionStorage.getItem('helpdesk.muted')==='1')mode='off'}catch{}
 function rememberMute(muted){
  try{sessionStorage.setItem('helpdesk.muted',muted?'1':'0')}catch{}
 }
 const text=(vi,en)=>document.documentElement.lang==='en'?en:vi;
 function label(){
  const on=mode==='on';
  const msg=on?text('Tắt âm thanh','Mute sound'):text('Bật âm thanh','Enable sound');
  button.textContent=power.ariaLabel=power.title=msg;
  power.setAttribute('aria-pressed',String(on));
  power.toggleAttribute('data-waiting',mode==='waiting');
  power.querySelector('span').textContent=mode==='waiting'?text('Bật nhạc','Play music'):text('Âm thanh','Sound');
  if(!localUrl)id('song-name').textContent=text('Tuyển tập Ghibli OST','Ghibli OST collection');
  id('song-kind').textContent=localUrl?text('Tệp trên máy','Local file'):'Moonlight Oboe';
  restore.hidden=!localUrl;
 }
 function levels(){
  music.volume=Number(score.value)/100;
  if(bus)bus.gain.setTargetAtTime(Number(effects.value)/100,ctx.currentTime,.02);
  for(const slider of [score,effects])slider.nextElementSibling.value=slider.value+'%';
 }
 function chime(step=0,landing=false){
  if(mode!=='on'||!ctx||ctx.state!=='running'||document.hidden||!+effects.value)return;
  const clock=ctx.currentTime;
  // Space simultaneous arrivals across a few beats on fast swipes.
  if(lastNote && (landing ? lastNote-clock>.32 : clock-lastNote<.24))return;
  const now=landing&&lastNote?Math.max(clock,lastNote+.045):clock;
  lastNote=now;
  const f=[587.33,659.26,739.99,880,987.77,1174.66,1318.51,1479.98][step%8];
  for(const [hz,vol,length] of [[f,.106,.49],[f*2.007,.028,.25],[195.9,.085,.044]]){
   const osc=ctx.createOscillator(),env=ctx.createGain();
   osc.frequency.value=hz;osc.connect(env).connect(bus);
   env.gain.setValueAtTime(.0001,now);
   env.gain.exponentialRampToValueAtTime(vol,now+.006);
   env.gain.exponentialRampToValueAtTime(.0001,now+length);
   osc.start(now);osc.stop(now+length+.01);
  }
 }
 function suspend(){
  music.autoplay=false;
  music.pause();if(ctx?.state==='running')ctx.suspend().catch(()=>{});
 }
 function enableEffects(){
  if(!ctx&&window.AudioContext){
   ctx=new AudioContext();bus=ctx.createGain();
   bus.gain.value=Number(effects.value)/100;bus.connect(ctx.destination);
  }
  if(ctx&&ctx.state!=='running')ctx.resume().catch(()=>{});
 }
 music.addEventListener('playing',()=>{
  if(mode==='off'||document.hidden){suspend();return}
  if(mode==='waiting'){mode='on';label()}
  enableEffects();
 });
 function start(){
  if(mode!=='on'||document.hidden||!music.paused)return;
  // Request native autoplay and handle the browser's actual decision.
  music.autoplay=true;
  music.play().catch(err=>{
   if(mode!=='on'||document.hidden||err.name==='AbortError')return;
   if(err.name==='NotAllowedError'){
    mode='waiting';label();return;
   }
   mode='off';suspend();label();
   open(true);
   status.textContent=text('Không phát được tệp này. Hãy chọn nhạc khác.','Cannot play this file. Choose another track.');
   clearTimeout(errorTimeout);errorTimeout=setTimeout(()=>status.textContent='',4200);
  });
 }
 function resume(){
  if(document.hidden||mode==='off')return;
  // Site permissions may have changed in another tab.
  if(mode==='waiting'){mode='on';label()}
  start();
 }
 function activate(){
  mode=mode==='on'?'off':'on';status.textContent='';label();
  rememberMute(mode==='off');
  if(mode==='on'){start();enableEffects()}else suspend();
 }
 function unlock(event){
  if(!event.isTrusted||mode==='off'||document.hidden||power.contains(event.target)||button.contains(event.target))return;
  if(event.type==='keydown'&&(event.repeat||event.ctrlKey||event.altKey||event.metaKey||event.key==='Escape'))return;
  if(event.type==='pointerdown'&&event.pointerType!=='mouse')return;
  if(mode==='waiting'){mode='on';label();start()}
  if(ctx?.state!=='running')enableEffects();
 }
 for(const type of ['pointerdown','pointerup','touchend','keydown','click']){
  document.addEventListener(type,unlock,{capture:true,passive:true});
 }
 function open(show){
  panel.hidden=!show;toggle.setAttribute('aria-expanded',String(show));
  if(show)updatePlayhead();
 }
 power.onclick=button.onclick=activate;
 function selectSong(track){
  music.pause();
  if(localUrl)URL.revokeObjectURL(localUrl);
  localUrl=track?URL.createObjectURL(track):null;
  music.src=localUrl||defaultSong;
  playhead.disabled=true;playhead.value=0;elapsed.textContent='0:00';duration.textContent='–:––';
  if(track)id('song-name').textContent=track.name;
  status.textContent='';mode='on';rememberMute(false);label();start();enableEffects();
 }
 id('pick-song').onclick=()=>file.click();
 file.onchange=()=>{if(file.files.length)selectSong(file.files[0]);file.value=''};
 restore.onclick=()=>selectSong(null);
 addEventListener('scroll',()=>{if(!panel.hidden)open(false)},{passive:true});
 toggle.onclick=()=>open(panel.hidden);
 sound.addEventListener('focusout',e=>{
  if(e.relatedTarget&&!sound.contains(e.relatedTarget))open(false);
 });
 document.addEventListener('click',e=>{if(!sound.contains(e.target))open(false)});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!panel.hidden){open(false);toggle.focus()}});
 score.oninput=effects.oninput=levels;
 effects.onchange=()=>chime(2);
 document.addEventListener('visibilitychange',()=>document.hidden?suspend():resume());
 window.addEventListener('pagehide',suspend);
 window.addEventListener('pageshow',event=>{if(event.persisted)resume()});
 window.addEventListener('sitelanguagechange',label);
 window.addEventListener('keyland',e=>chime(e.detail,true));
 window.addEventListener('keyplay',e=>chime(e.detail,true));
 window.addEventListener('tourstep',e=>chime(e.detail));
 levels();label();
 music.src=defaultSong;
 start();
})();
