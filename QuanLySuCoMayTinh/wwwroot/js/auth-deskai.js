// Decorative only. Form logic and the CSS mascot work without a 3D context.
(() => {
    const host = document.querySelector('.bot');
    const sky = document.querySelector('.sky');
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const quiet = () => reduced.matches || document.documentElement.classList.contains('reduce-motion');
    const gsap = window.gsap;
    for (let i = 0; i < 88; i++) {
        const star = document.createElement('i');
        star.style.cssText = 'left:' + Math.random()*100 + '%;top:' + Math.random()*99 + '%;opacity:' + Math.random()*.75;
        sky.append(star);
    }
    if (gsap && !quiet()) {
        const motion = gsap.matchMedia();
        motion.add('(prefers-reduced-motion: no-preference)', () => {
            gsap.to('.tile', { yPercent:-13, rotation:7, duration:2.5, ease:'sine.inOut', repeat:-1, yoyo:true, stagger:.6 });
            gsap.to('.halo', { scaleX:.87, opacity:.68, duration:1.85, repeat:-1, yoyo:true, ease:'sine.inOut' });
        });
    }
    const T = window.THREE;
    if (!T) return;
    const canvas = document.createElement('canvas');
    let renderer = window.createDeskRenderer(canvas, next => {
        renderer = next;
        resize();
    });
    const scene = new T.Scene();
    const camera = new T.PerspectiveCamera(30, 1, .1, 30);
    camera.position.z = 11;
    function group(parent,x=0,y=0,z=0) {
        const g = new T.Group();
        parent.add(g);
        g.position.set(x,y,z);
        return g;
    }
    function mesh(parent, geometry, material, x=0, y=0, z=0) {
        const obj = new T.Mesh(geometry, material);
        parent.add(obj);
        obj.position.set(x,y,z);
        return obj;
    }
    const sphere = renderer.isSoftware ? new T.SphereGeometry(1, 26, 20) : new T.SphereGeometry(1, 42, 32);
    function oval(parent,mat,x,y,z,rx,ry,rz) {
        const obj = mesh(parent,sphere,mat,x,y,z);
        obj.scale.set(rx,ry,rz);
        return obj;
    }
    // Fillet the edges by projecting the subdivided outer shell onto a rounded core.
    function shell(parent,mat,w,h,d,r,x,y,z) {
        const geo = renderer.isSoftware ? new T.BoxGeometry(w,h,d,20,16,12)
            : new T.BoxGeometry(w,h,d,32,24,16);
        const {position,normal} = geo.attributes;
        const hi = new T.Vector3(w/2-r,h/2-r,d/2-r);
        const lo = hi.clone().negate();
        const point = new T.Vector3(), center = new T.Vector3();
        for (let i=0; i<position.count; i++) {
            point.fromBufferAttribute(position,i);
            center.copy(point).clamp(lo,hi);
            point.sub(center).normalize();
            normal.setXYZ(i,point.x,point.y,point.z);
            point.multiplyScalar(r).add(center);
            position.setXYZ(i,point.x,point.y,point.z);
        }
        return mesh(parent,geo,mat,x,y,z);
    }
    function tube(parent,mat,r,points) {
        const curve = new T.CatmullRomCurve3(points.map(p=>new T.Vector3(...p)));
        return mesh(parent,new T.TubeGeometry(curve,40,r,12,false),mat);
    }
    const paint = (color,shine=60,specular=0x313d55) => new T.MeshPhongMaterial({color,shininess:shine,specular});
    const snow = paint(0xe9f1ff), blue = paint(0x0452ed,45), darkBlue = paint(0x071f66);
    const ink = paint(0x091a3f,95,0x2a4867), glass = paint(0x050f29,48,0x11192a);
    const light = new T.MeshBasicMaterial({ color:0x62ffff });
    const root = group(scene);
    root.scale.setScalar(.94);
    const head = group(root,0,.71);
    shell(head,snow,3.34,2.52,1.91,.90,0,0,0);
    shell(head,ink,2.83,1.94,1.36,.66,0,.02,.39);
    shell(head,glass,2.73,1.84,1.36,.66,0,.02,.435);
    const face = group(head,0,.035,1.11);
    const eyes = [];
    const arms = [];
    for (const side of [-1,1]) {
        const eye = group(face,side*.58,.12);
        eyes.push(eye);
        shell(eye,light,.245,.52,.16,.08,0,0,0);
        oval(head,darkBlue,side*1.575,-.02,0,.34,.79,.74);
        oval(head,blue,side*1.74,-.02,0,.35,.722,.685);
        oval(head,light,side*2.071,-.02,0,.029,.21,.18);
        const arm = group(root,side*.8,-.76,.04);
        arms.push(arm);
        oval(arm,blue,0,-.06,0,.32,.34,.32);
        oval(arm,snow,0,-.65,0,.34,.78,.365);
        const cuff = mesh(arm,new T.CylinderGeometry(.34,.312,.13,40),blue,0,-.89);
        cuff.rotation.z = side*.035;
        arm.rotation.z = side < 0 ? -.68 : 2.02;
    }
    tube(head,blue,.118,[[-1.79,.12,0],[-1.53,1,0],[-.82,1.45,0],[0,1.55,0],[.82,1.45,0],[1.53,1,0],[1.79,.12,0]]);
    tube(head,ink,.048,[[-1.82,-.22,.5],[-1.62,-.55,.99],[-1.18,-.76,1.23],[-.72,-.84,1.28]]);
    oval(head,ink,-.61,-.84,1.28,.239,.156,.14);
    const smile = tube(face,light,.054,[[-.225,-.22,0],[0,-.35,0],[.225,-.22,0]]);
    for(const x of [-.225,.225]) oval(smile,light,x,-.22,0,.054,.054,.054);
    oval(root,darkBlue,0,-.61,0,.56,.38,.52);
    oval(root,snow,0,-1.32,0,.98,.985,.86);
    oval(root,blue,0,-2.13,0,.56,.22,.52);
    oval(root,light,0,-2.27,0,.29,.105,.35);
    const logo = group(root,0,-1.27,.838);
    shell(logo,blue,.55,.39,.12,.06,0,.06,0);
    shell(logo,snow,.43,.265,.07,.034,0,.077,.058);
    tube(logo,blue,.032,[[0,-.08,0],[0,-.22,0],[0,-.25,0]]);
    tube(logo,blue,.03,[[-.135,-.24,0],[0,-.24,0],[.135,-.24,0]]);
    scene.add(new T.HemisphereLight(0xffffff,0xa8c6ff,.58));
    for(const [c,p,x,y,z] of [[0xfffaff,.68,4,7,5],[0x55dfff,.81,-5,2,-3],[0x3ce8ff,.65,2,-4,-3]]) {
        const key = new T.DirectionalLight(c,p);
        key.position.set(x,y,z);
        scene.add(key);
    }

    const pose = { x:0, y:0, closed:0, wave:0, happy:0 };
    let frame = 0, last = 0;
    function draw(time=0) {
        const t = quiet() ? 0 : time/1000;
        root.position.y = .105 + Math.sin(t*1.7)*.073 + pose.happy*.15;
        root.rotation.set(.04,.31,.035);
        head.rotation.set(.035+pose.y*.17+.17*pose.closed,.05+pose.x*.27,.114+.03*Math.sin(t*1.32)-pose.closed*.1);
        arms[0].rotation.z = -.71+.065*Math.sin(t*1.9)-pose.happy;
        arms[1].rotation.z = 2.04+.045*Math.sin(t*1.9)+pose.wave-.93*pose.closed;
        const blink = t % 4.6;
        const close = Math.max(pose.closed, Math.max(0,1-Math.abs(blink-3.7)/.105));
        for (const eye of eyes) eye.scale.set(1+close*.45,1-close*.86,1);
        smile.scale.x = 1 + pose.happy*.4;
        renderer.render(scene,camera);
    }
    function loop(t) {
        if (document.hidden || document.documentElement.classList.contains('sc-freeze') || quiet() || !host.clientWidth) { frame=0; return; }
        if (t-last >= (renderer.isSoftware ? 31 : 15)) { draw(t); last=t; }
        frame = requestAnimationFrame(loop);
    }
    function resize() {
        const {clientWidth:w,clientHeight:h} = host;
        if (!w || !h || document.hidden) return;
        // Supersample small screens without pushing a large frame through the CPU.
        renderer.setPixelRatio(renderer.isSoftware ? Math.min(2, Math.sqrt(680000/(w*h))) : Math.min(1.6,devicePixelRatio));
        renderer.setSize(w,h,false);
        camera.aspect=w/h;
        camera.updateProjectionMatrix();
        draw(performance.now());
        if (!frame && !quiet()) frame=requestAnimationFrame(loop);
    }
    function move(props) {
        if (quiet() || !gsap) { Object.assign(pose,props); draw(); return; }
        gsap.to(pose,{ ...props, ease:'power2.out', duration:.45, overwrite:'auto' });
    }
    function wave() {
        if (!gsap || quiet()) return;
        gsap.fromTo(pose,{wave:0},{wave:.56,duration:.29,repeat:3,yoyo:true,ease:'sine.inOut',overwrite:'auto'});
    }
    host.append(renderer.domElement);
    resize();
    host.querySelector('.fallback').hidden=true;
    new ResizeObserver(resize).observe(host);
    reduced.addEventListener('change', resize);
    document.addEventListener('visibilitychange', resize);
    addEventListener('hdscene:close', resize);
    host.addEventListener('pointerenter', wave);
    document.addEventListener('pointermove', e => {
        if (!quiet() && e.pointerType === 'mouse' && !document.querySelector('.input:focus-within'))
            move({x:e.clientX/innerWidth*2-1,y:e.clientY/innerHeight*2-1});
    }, {passive:true});
    const look = () => {
        const typing = document.activeElement.id === 'username';
        const privateField = document.activeElement.id === 'password' || document.activeElement.id === 'pwdToggle';
        move({ x:typing ? .84 : 0, y:typing ? .3 : 0, closed:privateField ? 1 : 0 });
    };
    document.addEventListener('focusin', look);
    document.addEventListener('focusout', () => queueMicrotask(look));
    addEventListener('deskai:success', () => move({closed:0,x:0,y:0,happy:1,wave:.54}));
    addEventListener('pageshow', e => { if (e.persisted) { move({happy:0,wave:0}); resize(); } });
    look();
    wave();
})();
