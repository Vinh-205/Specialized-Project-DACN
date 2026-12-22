/* Rounded, tapered keycaps. Labels follow the cap surface, even when it tilts. */
window.startKeys = canvas => {
 const T=window.THREE;
 const ivory='#e8f5ff',azure='#147aec',ink='#082862';
 const clamp=v=>Math.min(1,Math.max(0,v));
 const ease=x=>x*x*(3-2*x);
 // x/y fractions measured from the top-left, size relative to the shorter axis.
 const specs=[
  ['Esc',ivory,1.25,[.137,.295,.179],[.192,.207,.211],.38,.49,.29],
  ['?',azure,1,[.862,.286,.184],[.83,.196,.19],.29,-.52,-.32],
  ['return',ivory,1.43,[.874,.685,.218],[.772,.795,.238],.56,-.33,.22],
  ['spark',ink,1,[.118,.708,.21],[.154,.77,.212],.62,.38,-.31],
  ['F1',ivory,1,[.274,.786,.078],[.318,.852,.102],.61,-.47,.42],
  ['+',ivory,1,[.734,.174,.07],[.619,.253,.102],.23,-.4,-.26],
  ['power',ink,1,[.055,.476,.084],[.39,.25,.095],.25,.73,-.65],
  ['/',azure,1,[.944,.464,.095],[.48,.783,.094],.54,.54,.53]
 ];
 // Reserve room for the fixed navigation on landscape phones.
 function origin(compact,desktop,mobile,height){
  if(compact)return mobile;
  if(height>=560)return desktop;
  const [x,y,size]=desktop;
  return [x,Math.max(y,68/height+size*.82),size];
 }
 const controls=document.createElement('div');
 controls.className='play-keys';
 canvas.after(controls);
 const buttons=specs.map(([label],i)=>{
  const key=document.createElement('button');
  key.type='button';
  key.dataset.cap=label;
  key.ariaLabel=({return:'Enter',spark:'✳',power:'⏻'})[label]||label;
  key.addEventListener('click',()=>{
   dispatchEvent(new CustomEvent('keyplay',{detail:i}));
   key.animate([{boxShadow:'0 0 0 3px #bafaff'},{boxShadow:'0 0 0 18px #bafaff00'}],
    {duration:document.documentElement.classList.contains('quiet')?0:450});
  });
  controls.append(key);
  return key;
 });
 let gl;
 if (T && window.createDeskRenderer) {
  gl=window.createDeskRenderer(canvas,next=>{
   gl=next;
   observer.unobserve(canvas);
   canvas=next.domElement;
   observer.observe(canvas);
   layout();
  });
  canvas=gl.domElement;
 } else {
  const host=controls;host.className='flat-keys';
  const legends={spark:'✳',return:'↵',power:'⏻'};
  const keys=specs.map(([label,color,w],i)=>{
   const key=buttons[i];
   key.textContent=legends[label]||label;
   key.style.backgroundColor=color;
   key.style.color=color===ivory?'#154685':'white';
   key.style.width=(100*w)+'px';
   return key;
  });
  canvas.remove();
  return {fallback:true,set(p,paused,visible,targets){
   host.hidden=!visible;
   if(!visible)return;
   const width=host.clientWidth,height=host.clientHeight,compact=width/height<1.1;
   const unit=compact?Math.min(width,height*.65):Math.min(height,width*.63);
   keys.forEach((key,i)=>{
    const [label,,,desktop,mobile,rx,ry,rz]=specs[i];
    const [x,y,size]=origin(compact,desktop,mobile,height),slot=targets[label];
    const u=clamp((p-slot.depart)/(slot.arrive-slot.depart)),blend=ease(u);
    key.hidden=u>=1;
    const from=1-blend;
    const left=x*width*from+blend*slot.x;
    const top=y*height*from+blend*slot.y-Math.sin(Math.PI*u)*unit*.11;
    const scale=(unit*size*from+slot.size*blend)/100;
    key.style.opacity=1-ease(clamp((u-.958)/.042));
    key.style.transform='translate('+left+'px,'+top+'px) translate(-50%,-50%) scale('+scale+') rotate('+
      (rz*from+.4*blend)+'rad) rotateY('+(ry*from)+'rad) rotateX('+(rx*from+blend*.92)+'rad)';
   });
  }};
 }
 gl.outputEncoding=T.sRGBEncoding;
 const scene=new T.Scene(), cam=new T.OrthographicCamera(-1,1,1,-1,1,5000);
 cam.position.z=1800;
 scene.add(new T.HemisphereLight(0xd9efff,0x84b8ef,.83));
 function light(x,y,z,color,intensity){
  const l=new T.DirectionalLight(color,intensity);l.position.set(x,y,z);scene.add(l);
 }
 light(-3,6,3,0xfffcfa,.77);light(0,0,6,0xe6f6ff,.16);light(3,-1,-3,0x83eeff,1.18);
 light(-5,-4,-2,0xe6edff,.75);
 function geometry(w){
  const pts=[],uv=[],indices=[],steps=10,count=steps*4;
  // Rings from the base lip through the sidewall to the slightly concave top.
  const rings=[[.06,-.32],[.018,-.31],[0,-.284],[0,-.248],[.012,-.236],[.013,-.222],[.006,-.212],[.012,-.19],[.082,.164],[.095,.195],[.11,.211],[.13,.219],[.15,.222],[.18,.221],[.247,.212],[.32,.20],[.41,.19],[.49,.188]];
  rings.forEach(([inset,z],j)=>{
   const a=w/2-inset,b=.5-inset,r=Math.min(.093,b,.145-inset*.22);
   for(let k=0;k<4;k++)for(let m=0;m<steps;m++){
    const angle=(k+m/(steps-1))*Math.PI/2;
    const x=(k===0||k===3?1:-1)*(a-r)+Math.cos(angle)*r;
    const y=(k<2?1:-1)*(b-r)+Math.sin(angle)*r;
    pts.push(x,y,z);uv.push(x/w+.5,y+.5);
    const a0=j*count+k*steps+m,b0=j*count+(k*steps+m+1)%count;
    if(j)indices.push(a0-count,b0-count,a0,b0-count,b0,a0);
    if(j===rings.length-1)indices.push(a0,b0,rings.length*count);
   }
  });
  pts.push(0,0,.188);uv.push(.5,.5);
  const g=new T.BufferGeometry();
  g.setAttribute('position',new T.Float32BufferAttribute(pts,3));g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
  g.setIndex(indices);g.computeVertexNormals();return g;
 }
 function cap(text,color,w){
  const c=document.createElement('canvas');c.width=512*w;c.height=512;
  const pen=c.getContext('2d');
  const grad=pen.createLinearGradient(0,0,0,512);
  grad.addColorStop(0,color);grad.addColorStop(.84,color);grad.addColorStop(1,color===ivory?'#aec5eb':color===azure?'#0849bc':'#001947');
  pen.fillStyle=grad;pen.fillRect(0,0,c.width,512);
  pen.translate(c.width/2,256);pen.strokeStyle=pen.fillStyle=color===ivory?'#154685':'#ffffff';
  pen.lineWidth=18;pen.lineJoin='round';pen.lineCap='round';
  pen.textAlign='center';pen.textBaseline='middle';
  if(text==='return'){
   pen.beginPath();pen.moveTo(98,-68);pen.lineTo(98,15);pen.quadraticCurveTo(98,34,78,34);pen.lineTo(-98,34);pen.moveTo(-54,-10);pen.lineTo(-98,34);pen.lineTo(-54,78);pen.stroke();
  }else if(text==='power'){
   pen.beginPath();pen.arc(0,4,82,-.3*Math.PI,1.3*Math.PI);pen.moveTo(0,-99);pen.lineTo(0,-4);pen.stroke();
  }else if(text==='spark'){
   for(let i=0;i<4;i++){pen.rotate(Math.PI/4);pen.fillRect(-11,-100,22,200)}
  }else{
   pen.font='bold '+(text.length>1?111:218)+'px Arial';pen.fillText(text,0,9);
  }
  const map=new T.CanvasTexture(c);map.encoding=T.sRGBEncoding;if(!gl.isSoftware)map.anisotropy=Math.min(4,gl.capabilities.getMaxAnisotropy());
  return new T.Mesh(geometry(w),new T.MeshStandardMaterial({map,roughness:.34,metalness:.07}));
 }
 const caps=specs.map(([label,col,w])=>{
  const model=cap(label,col,w);
  model.material.transparent=true;
  scene.add(model);
  return model;
 });
 const forward=new T.Vector3(.78,-.326,.535).normalize();
 const normal=new T.Vector3().crossVectors(forward,new T.Vector3(.62,.37,-.69)).normalize();
 const up=new T.Vector3().crossVectors(normal,forward);
 const face=new T.Quaternion().setFromRotationMatrix(new T.Matrix4().makeBasis(forward,up,normal));
 const offset=new T.Vector3();
 let slots;
 const lerp=T.MathUtils.lerp;
 let width,height,compact,unit;
 let aimX=0,aimY=0,px=0,py=0,t=0,raf=0,last=0,visible=false,still=false,p=0;
 // Native buttons follow the projected cap positions, leaving the rest of the page scrollable.
 const gestures=buttons.map(key=>{
  const g={hover:false,over:0,down:false,pressed:0,dx:0,dy:0,x:0,y:0};
  key.onpointerenter=e=>{g.hover=e.pointerType==='mouse'};
  key.onpointerleave=()=>{g.hover=false};
  key.onpointerdown=e=>{
   if(!e.isPrimary||e.button!==0)return;
   g.down=true;g.startX=e.clientX;g.startY=e.clientY;
   if(e.pointerType==='mouse')key.setPointerCapture(e.pointerId);
  };
  key.onpointermove=e=>{
   if(g.down&&e.pointerType==='mouse'&&!still){
    g.dx=e.clientX-g.startX;g.dy=e.clientY-g.startY;
   }
  };
  key.onpointerup=key.onpointercancel=key.onlostpointercapture=()=>{
   g.down=false;g.dx=g.dy=0;
  };
  key.addEventListener('click',()=>{if(!still)g.pressed=1});
  return g;
 });
 function layout(){
  width=canvas.clientWidth;height=canvas.clientHeight;compact=width/height<1.1;
  unit=Math.min(height,width*.63);
  if(compact)unit=Math.min(width,height*.65);
  // Keep small displays sharp and cap the fill rate on large high-DPI screens.
  if(!width||!height)return;
  const dpr=Math.min(1.8,gl.isSoftware?Math.max(1.4,devicePixelRatio):devicePixelRatio,Math.sqrt(2300000/(width*height)));
  if(typeof gl.setDrawingBufferSize==='function')gl.setDrawingBufferSize(width,height,dpr);
  else {gl.setPixelRatio(dpr);gl.setSize(width,height,false)}
  Object.assign(cam,{left:-width/2,right:width/2,top:height/2,bottom:-height/2});cam.updateProjectionMatrix();
  request();
 }
 function request(){if(!raf&&visible&&slots)raf=requestAnimationFrame(render)}
 function render(now){
  raf=0;if(!visible||!slots||document.hidden)return;
  if(gl.isSoftware&&!still&&now-last<30){request();return}
  const dt=Math.min(.05,(now-last)/1000);last=now;
  if(!still)t+=dt;
  const a=1-Math.exp(-dt*4);
  px=still?0:px+(aimX-px)*a;py=still?0:py+(aimY-py)*a;
  caps.forEach((m,i)=>{
   const [label,,,desktop,mobile,rx,ry,rz]=specs[i];
   const [x,y,size]=origin(compact,desktop,mobile,height);
   const slot=slots[label];
   const u=clamp((p-slot.depart)/(slot.arrive-slot.depart));
   const blend=ease(u);
   const bob=still?0:Math.sin(t*.84+2*i);
   const dir=x<.5?-1:1, curve=Math.sin(Math.PI*blend);
   const key=buttons[i],g=gestures[i],free=1-ease(clamp((u-.58)/.4));
   const follow=1-Math.exp(-dt*16);
   g.over=still?0:lerp(g.over,Number(g.hover),follow);
   g.pressed=still?0:lerp(g.pressed,Number(g.down),follow);
   g.x=still?0:lerp(g.x,g.dx,follow);
   g.y=still?0:lerp(g.y,g.dy,follow);
   const lift=(g.over*.09-g.pressed*.16)*free;
   const fromX=x*width+px*unit*size*.15;
   const fromY=y*height-unit*size*(bob*.068+py*.12);
   const scale=lerp(unit*size,slot.size,ease(clamp(u*1.06)))*(1+lift);
   const arcX=curve*unit*[-.065,-.15,.09,-.074,.04,-.14,-.05,-.105][i];
   const arcY=curve*unit*[.12,.10,.035,.0,.01,.24,.28-.33*blend,.065][i];
   m.visible=u<1;
   if(key.hidden===m.visible)key.hidden=!m.visible;
   if(!m.visible)return;
   m.material.emissive.setRGB(.03,.28,.45).multiplyScalar(free*(g.over*.4+g.pressed));
   m.material.opacity=1-ease(clamp((u-.958)/.042));
   m.scale.setScalar(scale);
   m.rotation.set(rx+py*.12+bob*.085+.32*curve+lift,ry+px*.14+dir*curve*.46-dir*lift*2.4,rz+dir*(curve*.76+bob*.08-lift),'ZXY');
   m.quaternion.slerp(face,ease(clamp((u-.24)/.65)));
   offset.set(0,0,.205*scale*blend).applyQuaternion(m.quaternion);
   const cx=lerp(fromX,slot.x,blend)+arcX+free*g.x;
   const cy=lerp(fromY,slot.y,blend)-arcY+free*g.y-scale*lift;
   m.position.set(cx-width/2,height/2-cy,(1-blend)*(36+i*8)).sub(offset);
   const hit=Math.max(u<.5?44:18,scale);
   key.style.transform='translate3d('+cx+'px,'+cy+'px,0) translate(-50%,-50%) scale('+hit*specs[i][2]/100+','+hit/100+')';
  });
  gl.render(scene,cam);
  if(!still)request();
 }
 addEventListener('pointermove',e=>{
  if(e.pointerType!=='mouse'||!visible)return;
  aimX=e.clientX/width-.5;aimY=.5-e.clientY/height;
 },{passive:true});
 const observer=new ResizeObserver(layout);
 observer.observe(canvas);
 layout();
 return {set(progress,paused,shown,targets){
  slots=targets;
  const dirty=p!==progress||still!==paused||visible!==shown;
  controls.hidden=!shown;
  p=progress;still=paused;visible=shown;canvas.style.visibility=shown?'visible':'hidden';
  if(!visible&&raf){cancelAnimationFrame(raf);raf=0}
  if(visible&&(dirty||!raf))request();
 }};
};
