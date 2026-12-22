/* One sticky scene, scrubbed in either direction with native page scroll. */
window.startRibbon = root => {
 const stage=root.querySelector('.ribbon-stage'),line=root.querySelector('.ribbon-line');
 const meter=root.querySelector('.ribbon-meter'),marker=root.querySelector('.ribbon-marker');
 const steps=[...meter.querySelectorAll('span')],stars=[...line.querySelectorAll('i')];
 const words=[...line.querySelectorAll('[data-en]')].map(el=>({el,vi:el.textContent}));
 const last=words.length-1;
 const clamp=x=>Math.min(1,Math.max(0,x));
 const smooth=x=>clamp(x)**2*(3-2*clamp(x));
 let top,range,mid,previous,spin,lastPose;

 function labels(quiet){
  for(const word of words){
   const label=document.documentElement.lang==='en'?word.el.dataset.en:word.vi;
   word.el.style.removeProperty('opacity');
   word.el.textContent=label;
   if(quiet){word.letters=[];continue}
   word.letters=Array.from(label.normalize('NFC'),ch=>{
    const span=document.createElement('span');
    span.textContent=ch;
    return span;
   });
   word.el.replaceChildren(...word.letters);
  }
 }
 function measure(quiet){
  previous=null;lastPose=null;
  if(quiet){
   line.style.removeProperty('transform');
   stars.forEach(el=>el.style.removeProperty('transform'));
   return;
  }
  top=root.getBoundingClientRect().top+scrollY;
  range=Math.max(1,root.offsetHeight-stage.offsetHeight);
  mid=stage.clientWidth/2;
  for(const w of words)w.center=w.el.offsetLeft+w.el.offsetWidth/2;
 }

 // The small beveled star only needs rendering while the scroll position changes.
 function createMarker(){
  const T=window.THREE;
  const canvas=marker.querySelector('canvas');
  let renderer;
  if(!T || !window.createDeskRenderer){marker.classList.add('flat');canvas.hidden=true;return ()=>{}}
  renderer=window.createDeskRenderer(canvas,next=>{
   renderer=next;
   renderer.render(scene,camera);
  });
  renderer.outputEncoding=T.sRGBEncoding;
  const scene=new T.Scene(),camera=new T.OrthographicCamera(-1.25,1.25,1.25,-1.25,.1,12);
  camera.position.z=5;
  const outline=new T.Shape();
  for(let i=0;i<8;i++){
   const a=i*Math.PI/4,c=Math.cos(a),s=Math.sin(a);
   for(const [x,y] of [[.254,-.105],[.94,-.105],[.94,.105]]){
    const u=x*c-y*s,v=x*s+y*c;
    if(i===0&&x<.3)outline.moveTo(u,v);else outline.lineTo(u,v);
   }
  }
  outline.closePath();
  const geometry=new T.ExtrudeGeometry(outline,{depth:.18,bevelSize:.036,bevelThickness:.04,bevelSegments:4});
  geometry.center();
  const spark=new T.Mesh(geometry,new T.MeshStandardMaterial({color:0x098ce8,metalness:.26,roughness:.26}));
  const light=new T.DirectionalLight(0xffffff,1.65);
  light.position.set(-2,4,5);
  scene.add(spark,light,new T.HemisphereLight(0xc6f6ff,0x1365ba,1.12));
  return q=>{
   spark.rotation.set(.23+.24*Math.sin(q*Math.PI),.56*Math.sin(q*2*Math.PI),-q*Math.PI*.75);
   renderer.render(scene,camera);
  };
 }
 function paint(y,scroll){
  // Leave a short reading pause at each stop. The last word lands before the pin releases.
  const raw=clamp((y-top)/range);
  const t=raw===0||raw===1?raw:clamp(((y+scroll)/2-top)/range);
  if(!spin&&y>=top-innerHeight&&y<=top+range+innerHeight){
   spin=createMarker();lastPose=null;
   previous=null;
  }
  if(previous===t)return;
  previous=t;
  const time=t*(last+.3)-.15;
  const i=Math.max(0,Math.min(last-1,Math.floor(time)));
  const a=smooth((time-i-.065)/.87),q=i+a;
  if(q===lastPose)return;
  lastPose=q;
  const x=mid-words[i].center*(1-a)-words[i+1].center*a;
  line.style.transform='translate3d('+x+'px,0,0)';
  stage.style.setProperty('--wash',(q/last-.5)*30+'%');
  words.forEach(({el,letters},index)=>{
   const gap=index-q;
   el.style.opacity=1-.73*smooth((Math.abs(gap)-.25)/.68);
   letters.forEach((letter,j)=>{
    const offset=j/Math.max(1,letters.length-1);
    const fold=smooth((Math.abs(gap)-.08-offset*.24)/.66);
    const side=Math.sign(gap);
    letter.style.transform=fold?'translate3d('+(side*.13*fold)+'em,'+
     ((j%2?-.15:.15)*fold)+'em,0) rotateY('+(side*fold*48)+'deg) rotateZ('+
     ((j%2?-6:6)*fold)+'deg)':'none';
   });
  });
  stars.forEach(s=>s.style.transform='rotate('+q*135+'deg)');
  meter.style.setProperty('--filled',q/last);
  meter.style.setProperty('--marker',q/last*100+'%');
  steps.forEach((el,n)=>el.classList.toggle('passed',n<=q+.001));
  spin?.(q);
 }
 return {measure,paint,labels};
};
