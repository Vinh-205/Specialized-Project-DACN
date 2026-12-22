/* Scroll drives the camera in each drawing's own coordinate system. */
(() => {
 const one=(s,root=document)=>root.querySelector(s);
 const all=(s,root=document)=>[...root.querySelectorAll(s)];
 const clamp=x=>Math.max(0,Math.min(1,x));
 const smooth=x=>clamp(x)**2*(3-2*clamp(x));
 const mix=(a,b,x)=>a+(b-a)*x;
 const at=(p,a,b)=>smooth((p-a)/(b-a));
 const language=(vi,en)=>document.documentElement.lang==='en'?en:vi;
 const reduced=matchMedia('(prefers-reduced-motion: reduce)');
 const html=document.documentElement, header=one('header'), menu=one('#menu');
 let quiet=reduced.matches, wide=false;
 try{
  const preference=localStorage.getItem('helpdesk.reduceMotion');
  if(preference!==null)quiet=preference==='true';
 }catch{}
 const motion=one('#motion'), panorama=one('.wide');
 const position=el=>el.getBoundingClientRect().top+scrollY;
 function mobileMenu(open){
  header.classList.toggle('open',open);
  menu.setAttribute('aria-expanded',open);
 }
 menu.onclick=e=>{
  const open=!header.classList.contains('open');
  mobileMenu(open);
  if(open&&!e.detail)one('nav a').focus({preventScroll:true});
 };
 header.addEventListener('focusout',e=>{
  if(e.relatedTarget&&!header.contains(e.relatedTarget))mobileMenu(false);
 });
 document.addEventListener('click',e=>{if(!menu.contains(e.target))mobileMenu(false)});
 document.addEventListener('keydown',e=>{
  if(e.key==='Escape'&&header.classList.contains('open')){mobileMenu(false);menu.focus()}
 });

 const tours=all('.tour').map(root=>{
  const steps=all('.stage',root);
  const buttons=steps.map((step,i)=>{
   const button=document.createElement('button');
   button.textContent=String(i+1).padStart(2,'0');
   one('.rail',root).append(button);
   button.onclick=()=>{
    tour.manual=i;
    if(!quiet)window.scrollTo({top:position(root)+i/(steps.length-1)*tour.range,behavior:'smooth'});
    else refresh();
   };
   return button;
  });
  const tour={root,steps,buttons,index:-1,manual:0,p:null};
  return tour;
 });
 function mark(tour,index){
  if(index===tour.index)return;
  if(tour.index>=0&&scrollY>=tour.start-5&&scrollY<=tour.start+tour.range+8)
   dispatchEvent(new CustomEvent('tourstep',{detail:index+1}));
  tour.index=index;
  tour.steps.forEach((step,i)=>{
   step.setAttribute('aria-hidden',i!==index);
   tour.buttons[i].setAttribute('aria-pressed',i===index);
   tour.buttons[i].classList.toggle('active',i===index);
  });
 }
 const laptop=one('#lfLaptop svg'),display=one('.lp-lidf',laptop),layers=all('.lp-layer',laptop);
 // The lid rotates about its projected hinge. Keep both ends of the hinge fixed.
 function tilt(amount){
  const k=112.6/268.2, intercept=533.1-k*299;
  const radians=amount*21*Math.PI/180;
  const dx=142*Math.sin(radians)+14.7*(1-Math.cos(radians));
  const dy=-103*Math.sin(radians)+179.7*(1-Math.cos(radians));
  const x=dx/(353.4-k*284.3-intercept),y=dy/(353.4-k*284.3-intercept);
  display.setAttribute('transform','matrix('+[1-k*x,-k*y,x,1+y,-x*intercept,-y*intercept].join(' ')+')');
 }
 const cameras=[
  [374,564,481,497],[404,392,530,507],[369,581,479,392],
  [366,512,461,330],[359,650,467,331]
 ];
 function camera(p){
  const u=4*p,i=Math.min(3,Math.floor(u));
  return cameras[i].map((v,k)=>mix(v,cameras[i+1][k],smooth(u-i)));
 }
 function view(svg,cx,cy,w,h){
  svg.setAttribute('viewBox',[cx-w/2,cy-h/2,w,h].map(v=>v.toFixed(2)).join(' '));
 }
 // Leader lines share the SVG coordinate system so they stay on the parts at any scale.
 const ns='http://www.w3.org/2000/svg';
 function vector(parent,tag,attrs){
  const item=document.createElementNS(ns,tag);
  for(const [attr,value] of Object.entries(attrs))item.setAttribute(attr,value);
  parent.append(item);
  return item;
 }
 const labelsGroup=vector(laptop,'g',{'aria-hidden':true,class:'part-labels'});
 const pointers={};
 for(const [id,x,y,offset,name] of [['ram1',275,633,-33,'RAM'],['ssd',398,699,-30,'SSD'],['fan',499,659,12,'Quạt']]){
  const g=vector(labelsGroup,'g',{});
  vector(g,'path',{d:'M0 0 V-34 L'+offset+' -61 v-17',stroke:'#0c5285','stroke-width':1.3,fill:'none'});
  vector(g,'circle',{r:4,fill:'#0067ba',stroke:'#fff','stroke-width':1.5});
  vector(g,'rect',{x:offset-32,y:-100,width:64,height:26,rx:13,fill:'#113e65'});
  const text=vector(g,'text',{x:offset,y:-82,fill:'white','font-size':14,'text-anchor':'middle','font-weight':700});
  text.textContent=name;
  pointers[id]={g,x,y,text};
 }
 let overview=0;
 function explode(p){
  tilt(at(p,.025,.205));
  const up=at(p,.12,.43), board=at(p,.54,.815), battery=at(p,.805,1);
  // The source illustration has 17.7 units of clearance between the deck and the case.
  const seating=-17.7*(1-at(p,.12,.23));
  const spread=at(p,.56,.79);
  // Wide viewports fan the display out sideways. Tall ones keep the layers stacked.
  const side=metrics.landscape?overview:0;
  const rise=up*mix(424+at(p,.45,.78)*114,142,side);
  const sideways=up*mix(42,438,side);
  labelsGroup.style.opacity=at(p,.448,.48)*(1-at(p,.54,.58))*(1-overview);

  for(const layer of layers){
   const id=layer.dataset.id;
   let dx=0,dy=0;
   if(id==='deck'){dx=sideways;dy=-rise}
   else if(id==='board'){dy=-board*188}
   else if(id==='battery'){dy=-battery*84}
   else if(id!=='case'){
    const lift=at(p,+layer.dataset.a+.045,+layer.dataset.b-.093);
    dy=-board*188-lift*(+layer.dataset.dz*1.48+spread*52);
    dx=({ram1:-14,ram2:-25,fan:18,ssd:-6,heatsink:12}[id]||0)*lift;
   }
   if(id!=='deck')dy+=seating;
   const tag=pointers[id];
   if(tag)tag.g.setAttribute('transform','translate('+(tag.x+dx)+' '+(tag.y+dy)+')');
   layer.setAttribute('transform','translate('+dx.toFixed(2)+' '+dy.toFixed(2)+')');
  }
  // Keep the active parts large. Overview instead fits every layer, including the open lid.
  const full=[380+sideways/2,554-rise/2,520+sideways,556+rise];
  view(laptop,...camera(p).map((v,i)=>mix(v,full[i],overview)));
 }
 const route=one('#lfJourney'),svg=one('svg',route);
 const [dx,dy]=route.dataset.dv.split(',').map(Number);
 const stations=all('.lp-st',route),gears=all('.lp-gf',route);
 const world=one('#jworld'),drift=one('#jdrift');
 function travel(p){
  const q=p*3,i=Math.min(2,Math.floor(q)),u=i+at(q-i,.12,.88);
  const shift=k=>'translate('+(-dx*u*k).toFixed(2)+' '+(-dy*u*k).toFixed(2)+')';
  world.setAttribute('transform',shift(1));drift.setAttribute('transform',shift(1.3));
  stations.forEach((s,index)=>s.style.opacity=1-.73*smooth(Math.abs(index-u)));
  gears.forEach(g=>{
   const phase=g.dataset.gear==='big'?q*72:3-q*72;
   g.style.display=+g.dataset.f===((Math.floor(phase)%6+6)%6)?'':'none';
  });
  view(svg,360,358+u*15,434+50*Math.sin(u*Math.PI)**2,390);
 }
 const photos=all('.photos img'),bar=one('.switches');
 const names=[['Tiếp nhận','Intake'],['Chẩn đoán','Diagnosis'],['Sửa chữa','Repair'],['Kho tri thức','Knowledge base']];
 let n=0,play=!quiet,timer,seen=false,hovered=false;
 function control(action){
  const b=document.createElement('button');bar.append(b);b.onclick=action;return b;
 }
 const dots=photos.map((img,i)=>control(()=>{play=false;select(i)}));
 const pause=control(()=>{play=!play;select(n)});
 function schedule(){
  clearTimeout(timer);
  if(play&&seen&&!hovered&&!document.hidden) timer=setTimeout(()=>select((n+1)%photos.length),2000);
 }
 function select(i){
  const changed=i!==n;
  n=i;
  photos.forEach((img,j)=>{
   const name=language(...names[j]);
   img.alt=name;
   img.setAttribute('aria-hidden',j!==i);
   dots[j].textContent=String(j+1).padStart(2,'0');
   dots[j].ariaLabel=name;
   dots[j].classList.toggle('active',j===i);
   dots[j].setAttribute('aria-pressed',i===j);
   if(changed)gsap.to(img,{opacity:i===j?1:0,scale:i===j?1:1.045,duration:quiet?0:.48,ease:'power2.inOut',overwrite:true});
  });
  one('#caption').textContent=language(...names[n]);
  pause.textContent=play?'Ⅱ':'▷';
  pause.ariaLabel=play?language('Dừng trình chiếu','Pause slideshow'):language('Trình chiếu','Play slideshow');
  schedule();
 }
 new IntersectionObserver(([entry])=>{
  seen=entry.intersectionRatio>=.12;
  schedule();
 },{threshold:.12}).observe(one('.photos'));
 document.addEventListener('visibilitychange',schedule);

 const hero=one('.intro-copy'),intro=one('#intro'),sky=one('.sky');
 const ribbon=window.startRibbon(one('.ribbon'));
 const photo=one('.principle img'),principle=one('.principle'),signature=one('.signature');
 const statement=all('.principle h2 > *');
 const gallery=one('.photos');
 gallery.addEventListener('pointerenter',e=>{
  if(e.pointerType==='mouse'){hovered=true;schedule()}
 });
 bar.addEventListener('focusin',e=>{
  if(play&&e.target.matches(':focus-visible')&&e.target!==pause){play=false;select(n)}
 });
 gallery.addEventListener('pointermove',e=>{
  if(quiet||e.pointerType!=='mouse')return;
  const r=gallery.getBoundingClientRect();
  gsap.to(gallery,{transformPerspective:1100,rotationY:8*((e.clientX-r.left)/r.width-.5),rotationX:-8*((e.clientY-r.top)/r.height-.5),duration:.4,overwrite:'auto'});
 });
 gallery.addEventListener('pointerleave',()=>{
  hovered=false;schedule();
  if(!quiet)gsap.to(gallery,{rotationX:0,rotationY:0,duration:.5,overwrite:'auto'});
 });
 const anchors=all('nav a');
 const progress=one('#progress');
 const keyScene=window.startKeys?.(one('#keys'));
 const shell=one('#lfLaptop'),introFoot=one('.scene-foot');
 const flights={},order=['Esc','F1','spark','+','/','?','return','power'];
 const ink={spark:'#102e63','?':'#1477d7',power:'#102e63','/':'#1477d7'};
 const symbols={spark:'✳',return:'↵',power:'⏻'};
 const rows=[
  'Esc F1 1 2 3 4 5 6 7 8 9 0 – +',
  'Tab Q W E R T Y U I O P [ ] ⌫',
  '⇪ A S D F G H J K L ; ’ \\ ?',
  '⇧ Z X C V B N M , . / ← ↑ →',
  '✳ Ctrl Alt _ Fn ↓ ↵'
 ].map(row=>row.split(' '));
 const next=rows.map(()=>0);
 // Read the geometry before writing any labels to avoid repeated SVG layout.
 const caps=all('[data-key]',laptop);
 const boxes=caps.map(el=>one('.iso-top',el).getBBox());
 const keys=caps.map((el,i)=>{
  const label=el.dataset.key;
  const box=boxes[i];
  const x=box.x+box.width/2,y=box.y+box.height/2;
  // Sort the isometric key centres into rows using the slope of the hinge.
  const row=Math.max(0,Math.min(4,Math.round((y-.4196*x-429)/13.35)));
  const glyph=label==='power'?null:rows[row][next[row]++];
  const text=vector(el,'text',{class:'legend',transform:'matrix(1 .42 -.68 .43 '+x+' '+(y+1)+')'});
  if(!label){
   text.textContent=glyph==='_'?'':glyph||'';
   return {el,delay:.255+(x-236)*.00062+row*.009};
  }
  const rank=order.indexOf(label);
  el.classList.add('key-place');
  el.style.setProperty('--cap',ink[label]||'#f3fbff');
  el.style.setProperty('--legend',ink[label]?'#fff':'#154685');
  text.textContent=symbols[label]||label;
  const target={depart:.058+.016*rank,arrive:.402+.03*rank};
  flights[label]=target;
  // Keep both the landing target and the seated button in front of the hinge.
  const [dx,dy]=label==='power'?[-2,9]:[0,0];
  if(dx||dy)el.setAttribute('transform','translate('+dx+' '+dy+')');
  return {el,x:x+dx,y:y+dy,rank,target,units:box.width/(label==='return'?1.55:1.24)};
 });
 const complete=Math.max(...Object.values(flights).map(slot=>slot.arrive));
 const pullBack=complete+.122;
 // The seated keys keep their own hit areas, even as the deck moves.
 const keyboard=new Map();
 for(const [i,{el}] of keys.entries()){
  const glyph=one('.legend',el).textContent||' ';
  const code=({Esc:'Escape',return:'Enter',spark:'*'})[el.dataset.key]||glyph;
  keyboard.set(code.toLowerCase(),el);
  el.addEventListener('click',()=>{
   if(el.style.opacity!=='1')return;
   dispatchEvent(new CustomEvent('keyplay',{detail:i%8}));
   const face=one('.iso-top',el);
   face.animate([{fill:'#4ddaff'},{fill:getComputedStyle(face).fill}],{duration:quiet?0:490});
   if(!quiet)el.animate([{translate:'0 0'},{translate:'0 2px',offset:.26},{translate:'0 0'}],
    {duration:310,easing:'ease-out'});
  });
 }
 addEventListener('keydown',e=>{
  if(e.repeat||e.ctrlKey||e.altKey||e.metaKey||e.isComposing||!['BODY','HTML'].includes(e.target.tagName))return;
  if(scrollY>tours[0].start+tours[0].range*.39||!one('#mixer').hidden||header.classList.contains('open'))return;
  const key=e.key.toLowerCase();
  const cap=all('[data-cap]').find(el=>el.dataset.cap.toLowerCase()===({escape:'esc',enter:'return','*':'spark'}[key]||key));
  if(cap&&cap.getClientRects().length){cap.click();return}
  if(key!==' '&&key!=='tab')keyboard.get(key)?.dispatchEvent(new MouseEvent('click'));
 });
 // A half-resolution normal map bends the backdrop only at the curved rim.
 const lens=one('#lens-map');
 if(lens&&CSS.supports('backdrop-filter','url(#glass-rim)')&&!matchMedia('(prefers-reduced-transparency: reduce)').matches){
  const map=document.createElement('canvas');
  const context=map.getContext('2d');
  function fitGlass(){
   const w=Math.ceil(header.offsetWidth/2),h=Math.ceil(header.offsetHeight/2);
   if(!context||!w||!h||map.width===w&&map.height===h)return;
   map.width=w;map.height=h;
   const pixels=context.createImageData(w,h),r=h/2;
   for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const dx=x+.5-Math.max(r,Math.min(w-r,x+.5)),dy=y+.5-r;
    const distance=Math.hypot(dx,dy);
    const bend=115*clamp(1-(r-distance)/7)**2/(distance||1);
    const i=4*(y*w+x);
    pixels.data[i]=128-dx*bend;
    pixels.data[i+1]=128-dy*bend;
    pixels.data[i+3]=255;
   }
   context.putImageData(pixels,0,0);
   lens.setAttribute('href',map.toDataURL());
   header.style.setProperty('--lens','url(#glass-rim)');
  }
  new ResizeObserver(fitGlass).observe(header);
 }
 header.addEventListener('pointermove',e=>{
  if(!quiet&&e.pointerType==='mouse')header.style.setProperty('--glint',(e.clientX-header.offsetLeft)+'px');
 });
 header.addEventListener('pointerleave',()=>header.style.removeProperty('--glint'));
 let lastFlight=-1;
 function assemble(p){
  const early=!quiet&&p<1;
  const showing=!quiet&&p<complete;
  const r=metrics.dock;
  const [dockX,dockY,dockW,dockH]=cameras[0].map((n,i)=>mix(n,[380,554,520,556][i],overview));
  const scale0=Math.min(r.width/dockW,r.height/dockH);
  const fullScale=Math.min(metrics.w/365,metrics.vh/236);
  const focus=at(p,pullBack,1);
  const scale=mix(fullScale*(.72+.28*at(p,.13,.41)),scale0,focus);
  const entry=1.08+.72*fullScale*268/metrics.vh;
  const closeY=metrics.vh*.56;
  const cx=mix(metrics.w/2,r.cx,focus),cy=mix(mix(metrics.vh*entry,closeY,at(p,.085,.392)),r.cy,focus);
  const ax=mix(392,dockX,focus),ay=mix(616,dockY,focus);
  const reveal=quiet?1:at(p,metrics.w < 761 ? .946 : .88,.998);
  if(early&&(lastFlight>=1||lastFlight===-1))explode(0);
  shell.classList.toggle('assembling',early);
  if(early){
   // The SVG and the 3D overlay share the same projection in CSS pixels.
   view(laptop,ax+(metrics.w/2-cx)/scale,ay+(metrics.vh/2-cy)/scale,metrics.w/scale,metrics.vh/scale);
  }else if(lastFlight<1){
   tours[0].p=null;
  }
  tours[0].root.style.setProperty('--reveal',reveal);
  one('.brief',tours[0].root).inert=panorama.inert=reveal<.12;
  const fade=quiet?1:1-at(p,.015,.21);
  hero.style.opacity=fade;
  hero.style.transform='translateY('+(-135*(1-fade))+'px) scale('+(1+.12*(1-fade))+')';
  hero.inert=fade<.05;
  const cue=quiet?1:1-at(p,0,.085);
  introFoot.inert=cue<.05;
  introFoot.style.opacity=cue;
  const wash=quiet?0:at(p,.045,.385);
  sky.style.transform='translateY('+(-32*wash)+'%)';
  sky.style.opacity=1-wash;
  intro.style.setProperty('--dawn',quiet?0:at(p,.04,.32)*(1-at(p,.425,.64)));
  const prev=lastFlight;
  lastFlight=p;
  for(const key of keys){
   const {el,target}=key;
   if(!target){
    const t=quiet?1:at(p,key.delay,key.delay+.094);
    if(key.phase===t)continue;
    key.phase=t;
    el.style.opacity=at(t,0,.68);
    if(t<1)el.setAttribute('transform','translate(0 '+(-22*(1-t))+')');
    else el.removeAttribute('transform');
   }else{
    target.x=cx+(key.x-ax)*scale;target.y=cy+(key.y-ay)*scale;
    target.size=key.units*scale;
    const handoff=target.arrive-.042*(target.arrive-target.depart);
    el.style.opacity=at(p,handoff,target.arrive);
    if(!quiet&&prev>=0&&prev<target.arrive&&p>=target.arrive&&p-prev<.75)
      dispatchEvent(new CustomEvent('keyland',{detail:key.rank}));
   }
   if(quiet)el.style.opacity=1;
   el.classList.toggle('ready',el.style.opacity==='1');
  }
  keyScene?.set(quiet?0:p,quiet,!document.hidden&&(showing||quiet),flights);
 }

 let metrics={},running=false,last=0,scroll=null,active=-1,measureFrame=0;
 function requestMeasure(){
  if(!measureFrame)measureFrame=requestAnimationFrame(measure);
 }
 function measure(){
  if(measureFrame)cancelAnimationFrame(measureFrame);
  measureFrame=0;
  const h=innerHeight;
  // Measure the real endpoint, including mobile space reserved for the overview button.
  const floating=shell.classList.contains('assembling');
  if(floating)shell.classList.remove('assembling');
  const region=shell.getBoundingClientRect();
  if(floating)shell.classList.add('assembling');
  const viewport=one('.opening').offsetHeight;
  const pinTop=one('#inside .pin').getBoundingClientRect().top;
  const dock={cx:region.left+region.width/2,cy:region.top-pinTop+region.height/2,width:region.width,height:region.height};
  metrics={h,dock,head:header.offsetHeight,w:document.documentElement.clientWidth,vh:viewport,landscape:dock.width>dock.height,end:Math.max(1,document.documentElement.scrollHeight-h),
   titleH:intro.offsetHeight,
   photo:position(principle),photoH:principle.offsetHeight,
   footer:position(one('footer')),nav:anchors.map(a=>position(one(a.hash)))};
  for(const tour of tours){
   tour.start=position(tour.root);
   tour.range=Math.max(1,tour.root.offsetHeight-one('.pin',tour.root).offsetHeight);
   tour.p=null;
  }
  ribbon.measure(quiet);
  lastFlight=-1;refresh();
 }
 function update(now){
  const dt=Math.min(.064,(now-last)/1000||.016);
  last=now;
  const k=1-Math.exp(-dt*10.5);
  const y=Math.max(0,scrollY);
  const {h,end,titleH}=metrics;
  scroll=quiet||scroll===null||Math.abs(y-scroll)>metrics.h*1.5||Math.abs(y-scroll)<.3?y:mix(scroll,y,k);
  overview=quiet||Math.abs(overview-Number(wide))<.001?Number(wide):mix(overview,Number(wide),k);
  const under=y+metrics.head*.65;
  const sea=quiet?y<titleH*.5:scroll<titleH*.177;
  const night=(under>=metrics.nav[2]&&under<metrics.nav[3])||under>=metrics.footer;
  const tone=sea?'sea':night?'night':under>=metrics.nav[0]&&under<metrics.nav[1]?'mint':'ice';
  if(header.dataset.tone!==tone){
   header.dataset.tone=tone;
   header.classList.toggle('scrolled',!night&&!sea);
  }
  const page=clamp(y/end);
  if(page!==metrics.page){
   metrics.page=page;
   progress.style.transform='scaleX('+page+')';
   const shine=quiet?18:50-42*Math.cos(page*6*Math.PI+.7);
   header.style.setProperty('--shine',shine.toFixed(1)+'%');
  }
  const navIndex=metrics.nav.filter(top=>top<=y+h*.35).length-1;
  if(navIndex!==active){
   active=navIndex;
   anchors.forEach((a,i)=>i===active?a.setAttribute('aria-current','location'):a.removeAttribute('aria-current'));
  }
  const start=quiet?1:clamp(scroll/titleH);
  if(start!==lastFlight||tours[0].p===null)assemble(start);
  for(const [i,tour] of tours.entries()){
   const p=quiet?tour.manual/(tour.steps.length-1):clamp((scroll-tour.start)/tour.range);
   if(tour.p===p&&(i===1||tour.zoom===overview))continue;
   tour.p=p;tour.zoom=overview;
   tour.root.style.setProperty('--tint',quiet?0:Math.sin(p*Math.PI)*(i===1 ? .6 : .95));
   mark(tour,Math.round(p*(tour.steps.length-1)));
   if(i===0){if(start>=1)explode(p)}else travel(p);
  }
  if(!quiet)ribbon.paint(y,scroll);
  const f=quiet ? .5 : clamp((scroll+h-metrics.photo)/(h+metrics.photoH));
  if(f!==metrics.lastPhoto){
   metrics.lastPhoto=f;
   photo.style.transform='translate3d(0,'+((f-.5)*24)+'%,0) scale('+(1+.09*Math.abs(2*f-1))+')';
   const sweep=quiet?0:1-at(f,.05,.44)-at(f,.63,.99);
   statement.forEach((line,i)=>{
    line.style.transform='translateX('+(sweep*(i?54:-54))+'vw)';
    line.style.opacity=1-Math.abs(sweep);
   });
  }
  signature.style.transform='translateY('+(quiet?0:Math.min(52,(end-scroll)*.18))+'px)';
  running=scroll!==y||overview!==Number(wide);
  if(running)requestAnimationFrame(update);
 }
 function refresh(){
  if(!running){running=true;last=performance.now()-16;requestAnimationFrame(update)}
 }
 // A guided pass for the hero button. A manual gesture immediately takes over.
 let guided;
 function stopGuide(event){
  if(!guided)return;
  guided.kill();guided=null;
  // Keep the key under the pointer while the browser resolves the tap.
  if(event?.type==='pointerdown'&&event.target.closest?.('[data-key]')){
   scrollTo({top:scroll,behavior:'instant'});
  }
 }
 for(const event of ['wheel','touchstart','pointerdown','keydown'])
  addEventListener(event,stopGuide,{passive:true});
 for(const a of all('#intro a[href="#inside"]')){
  a.addEventListener('click',e=>{
   if(quiet||e.ctrlKey||e.metaKey||e.shiftKey||e.altKey)return;
   e.preventDefault();stopGuide();
   const target=tours[0].start;
   const pos={y:scrollY};
   // Let the last key settle before pulling the camera back.
   const assembled=target*(complete+pullBack)/2;
   guided=gsap.timeline({
    onUpdate:()=>scrollTo({top:pos.y,behavior:'instant'}),
    onComplete:()=>{
     guided=null;
     if(e.detail===0)tours[0].buttons[0].focus({preventScroll:true});
    }
   });
   guided.to(pos,{y:assembled,duration:Math.max(.2,2.1*(1-pos.y/assembled)),ease:'sine.inOut'})
         .to(pos,{y:target,duration:1.25,ease:'sine.inOut'},'+=.72');
  });
 }
 function labels(){
  ribbon.labels(quiet);
  pointers.fan.text.textContent=language('Quạt','Fan');
  one('.motion-text').textContent=quiet?language('Bật hiệu ứng','Enable motion'):language('Giảm chuyển động','Reduce motion');
  motion.setAttribute('aria-pressed',quiet);
  one('span',panorama).textContent=wide?language('Cận cảnh','Close-up'):language('Toàn cảnh','Overview');
  panorama.setAttribute('aria-pressed',wide);
  tours.forEach(t=>t.buttons.forEach((b,i)=>b.ariaLabel=one('h3',t.steps[i]).textContent));
  select(n);
 }
 const reveal=all('.process > *, .photos, .journal > *, .journal-grid article, .principle p, .brief > h2, .brief .kicker,.links a,footer div:first-child');
 const watcher=new IntersectionObserver(entries=>{
  for(const e of entries){
   if(!e.isIntersecting||quiet)continue;
   watcher.unobserve(e.target);
   const panel=e.target.classList.contains('photos');
   gsap.fromTo(e.target,panel?{clipPath:'inset(0 90% 0 0 round 26px)'}:{opacity:0,y:34},
   {duration:panel?1.1:.8,ease:'power3.out',clipPath:'inset(-20% -10% -20% -10% round 26px)',opacity:1,y:0,clearProps:'transform,opacity,clipPath'});
  }
 },{rootMargin:'0px 0px -4% 0px'});
 function setup(){
  stopGuide();
  html.classList.toggle('quiet',quiet);play=!quiet;
  gsap.killTweensOf(gallery);gsap.set(gallery,{clearProps:'transform'});
  if(quiet){
   gsap.killTweensOf(photos);
   photos.forEach((el,i)=>gsap.set(el,{opacity:i===n?1:0,scale:1}));
  }
  watcher.disconnect();
  gsap.killTweensOf(reveal);gsap.set(reveal,{clearProps:'transform,opacity,clipPath'});
  if(!quiet)reveal.forEach(el=>watcher.observe(el));
  labels();measure();
 }
 motion.onclick=()=>{
  quiet=!quiet;
  try{localStorage.setItem('helpdesk.reduceMotion',String(quiet))}catch{}
  setup();
 };
 reduced.addEventListener('change',e=>{
  try{localStorage.removeItem('helpdesk.reduceMotion')}catch{}
  quiet=e.matches;setup();
 });
 panorama.onclick=()=>{wide=!wide;labels();refresh()};
 addEventListener('sitelanguagechange',()=>{labels();measure()});
 addEventListener('resize',requestMeasure);
 addEventListener('scroll',refresh,{passive:true});
 document.addEventListener('visibilitychange',()=>{lastFlight=-1;refresh()});
 new ResizeObserver(requestMeasure).observe(document.body);
 setup();
 document.fonts.ready.then(()=>{
  measure();
  if(quiet||scrollY>innerHeight)return;
  gsap.from('h1 span',{y:24,opacity:0,duration:.8,ease:'power3.out'});
  const phrase=one('h1 em');
  phrase.animate([{clipPath:'inset(-40% 100% -40% -10%)'},{clipPath:'inset(-40% -8% -40% -10%)'}],{delay:220,duration:890,easing:'steps('+phrase.textContent.length+')',fill:'backwards'});
  gsap.from('.intro-copy p,.explore',{y:16,opacity:0,duration:.6,delay:.5,stagger:.12,clearProps:'transform,opacity'});
 });
})();
