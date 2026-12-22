// Robot DeskAI ở trang đăng nhập: mô hình dựng bằng Blender (Tools/robot-deskai), diễn theo quãng lăn chuột.
// Chỉ để trang trí: biểu mẫu và hình thay thế bằng CSS vẫn chạy khi không nạp được 3D.
(() => {
    const host = document.querySelector('.bot');
    const guide = document.querySelector('.guide');
    const hint = document.querySelector('.scroll-hint');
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
    const source = document.querySelector('#deskaiModel');
    if (!T || !source || !window.fetch) return;

    // ── Đọc GLB do Blender xuất: cây khớp, lưới và màu đỉnh (bóng che nướng sẵn) ──
    function buildRig(buffer, renderer) {
        const view = new DataView(buffer), jsonLength = view.getUint32(12,true);
        const gltf = JSON.parse(new TextDecoder().decode(new Uint8Array(buffer,20,jsonLength))), bin = 28+jsonLength;
        const TYPES = {5120:Int8Array,5121:Uint8Array,5122:Int16Array,5123:Uint16Array,5125:Uint32Array,5126:Float32Array};
        const SIZES = {SCALAR:1,VEC2:2,VEC3:3,VEC4:4};
        const attribute = i => {
            const a = gltf.accessors[i], v = gltf.bufferViews[a.bufferView], n = SIZES[a.type];
            return new T.BufferAttribute(new TYPES[a.componentType](buffer,bin+(v.byteOffset||0)+(a.byteOffset||0),a.count*n),n,!!a.normalized);
        };
        const soft = renderer.isSoftware;
        const linear = hex => { const c = new T.Color(hex); return soft ? c : c.convertSRGBToLinear(); };
        const paint = (hex,options) => soft ? new T.MeshPhongMaterial({color:hex,shininess:60,specular:0x313d55})
            : new T.MeshPhysicalMaterial({color:linear(hex),vertexColors:true,clearcoatRoughness:.06,...options});
        const materials = {
            vo:paint(0xeef3fb,{roughness:.32,clearcoat:.55}), xanh:paint(0x0448e6,{roughness:.28,clearcoat:1}),
            cao_su:paint(0x111e42,{roughness:.55}), kinh:paint(0x060c22,{roughness:.09,clearcoat:1}),
            thep:paint(0xc4d0e2,{roughness:.22,metalness:1}), sang:new T.MeshBasicMaterial({color:linear(0x62faff),toneMapped:false}),
            thau_kinh:new T.MeshBasicMaterial({color:linear(0xaaf0ff),transparent:true,opacity:soft?0:.2,depthWrite:false})
        };
        const nodes = {};
        const make = i => {
            const n = gltf.nodes[i], g = nodes[n.name] = new T.Group();
            if (n.translation) g.position.fromArray(n.translation);
            if (n.rotation) g.quaternion.fromArray(n.rotation);
            if (n.scale) g.scale.fromArray(n.scale);
            if (n.mesh !== undefined) for (const p of gltf.meshes[n.mesh].primitives) {
                const geometry = new T.BufferGeometry();
                geometry.setAttribute('position',attribute(p.attributes.POSITION));
                geometry.setAttribute('normal',attribute(p.attributes.NORMAL));
                if (p.attributes.COLOR_0 !== undefined) geometry.setAttribute('color',attribute(p.attributes.COLOR_0));
                geometry.setIndex(attribute(p.indices));
                g.add(new T.Mesh(geometry,materials[gltf.materials[p.material].name]));
            }
            for (const child of n.children || []) g.add(make(child));
            return g;
        };
        const scene = new T.Scene(), camera = new T.PerspectiveCamera(30,1,.1,30);
        camera.position.z = 11;
        for (const i of gltf.scenes[gltf.scene || 0].nodes) scene.add(make(i));
        nodes.robot.scale.setScalar(.98);
        scene.add(new T.HemisphereLight(0xffffff,soft?0xa8c6ff:0x3f74e0,soft?.58:.22));
        for (const [c,power,x,y,z] of soft ? [[0xfffaff,.68,4,7,5],[0x55dfff,.81,-5,2,-3],[0x3ce8ff,.65,2,-4,-3]]
            : [[0xfffaf4,1.15,4,7,6],[0x55cfff,1.5,-6,2,-3],[0x2fd8ff,1.3,3,-4,-4]]) {
            const key = new T.DirectionalLight(c,power);
            key.position.set(x,y,z);
            scene.add(key);
        }
        if (!soft) {
            renderer.outputEncoding = T.sRGBEncoding;
            renderer.toneMapping = T.LinearToneMapping;
            renderer.toneMappingExposure = .75;
            // Phòng chụp nhỏ: nền xanh của trang và bốn tấm đèn để vỏ và mặt kính có phản chiếu.
            const room = new T.Scene();
            room.add(new T.Mesh(new T.SphereGeometry(20,24,16),new T.MeshBasicMaterial({color:linear(0x2a62c8),side:T.BackSide})));
            for (const [c,power,w,h,x,y,z] of [[0xffffff,3.4,9,3.2,2,9,7],[0xbfe9ff,3,2.4,9,-11,1,4],[0x8fe6ff,2.4,3,8,11,-1,-2],[0xdff1ff,1.1,14,14,0,-12,0]]) {
                const panel = new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshBasicMaterial({color:linear(c).multiplyScalar(power),side:T.DoubleSide}));
                panel.position.set(x,y,z);
                panel.lookAt(0,0,0);
                room.add(panel);
            }
            const pmrem = new T.PMREMGenerator(renderer);
            scene.environment = pmrem.fromScene(room,.035).texture;
            pmrem.dispose();
        }
        const arm = s => ({shoulder:nodes['vai'+s],elbow:nodes['khuyu'+s],hand:nodes['tay'+s],fingers:nodes['ngon'+s]});
        return {scene,camera,root:nodes.robot,head:nodes.dau,smile:nodes.mieng,eyes:[nodes.matT,nodes.matP],
            happy:[nodes.vuiT,nodes.vuiP],left:arm('T'),right:arm('P'),glass:nodes.kinhlup,pulse:nodes.nhip};
    }

    // ── Động tác theo tiến độ lăn chuột p (0..1): chào, xoay, soi lỗi, báo xong ──
    // Mỗi kênh là danh sách [p, giá trị], nội suy smoothstep; lăn ngược thì diễn lùi.
    const TRACKS = {
        spin:  [[0,0],[.24,0],[.50,Math.PI*2],[1,Math.PI*2]],
        hop:   [[0,0],[.24,0],[.29,-.10],[.37,.34],[.47,0],[.80,0],[.84,-.10],[.90,.30],[.96,.06],[1,.06]],
        lean:  [[0,0],[.52,0],[.60,.24],[.74,.24],[.82,0],[1,0]],
        side:  [[0,0],[.52,0],[.60,-.17],[.74,-.17],[.82,0],[1,0]],
        headX: [[0,0],[.52,0],[.60,.26],[.74,.26],[.82,-.12],[1,-.08]],
        headY: [[0,0],[.10,.16],[.22,0],[.52,0],[.59,.42],[.65,.24],[.71,.44],[.80,0],[1,0]],
        squint:[[0,0],[.54,0],[.60,.42],[.74,.42],[.80,0],[1,0]],
        joy:   [[0,0],[.80,0],[.88,1],[1,1]],
        reach: [[0,0],[.52,0],[.60,1],[.74,1],[.81,0],[1,0]],
        grip:  [[0,0],[.52,0],[.57,1],[.76,1],[.81,0],[1,0]],
        scan:  [[0,0],[.58,0],[.62,-.13],[.67,.13],[.72,-.10],[.76,0],[1,0]],
        shL:   [[0,-.40],[.24,-.40],[.33,-1.35],[.44,-.55],[.54,-.32],[.80,-.32],[.89,-2.05],[1,-2.0]],
        elL:   [[0,-.12],[.24,-.12],[.33,-.25],[.44,-.3],[.54,.75],[.76,.75],[.89,-.62],[1,-.58]],
        fwL:   [[0,0],[.50,0],[.60,-.55],[.74,-.55],[.82,0],[1,0]],
        shR:   [[0,1.82],[.20,1.82],[.33,1.20],[.44,.5],[.52,.5],[.60,1.27],[.74,1.27],[.81,.9],[.89,2.05],[1,2.0]],
        elR:   [[0,.62],[.20,.62],[.33,.25],[.44,.3],[.52,.3],[.60,.16],[.74,.16],[.81,.3],[.89,.62],[1,.58]],
        fwR:   [[0,0],[.50,0],[.60,-.34],[.74,-.34],[.82,0],[1,0]]
    };
    const REST = { shL:-.40, elL:-.12, shR:.40, elR:.12 };
    const lerp = (a,b,k) => a+(b-a)*k;
    function at(name,p) {
        const track = TRACKS[name];
        for (let i=1; i<track.length; i++) if (p <= track[i][0]) {
            const [p0,a] = track[i-1], [p1,b] = track[i], u = (p-p0)/(p1-p0);
            return a+(b-a)*u*u*(3-2*u);
        }
        return track[track.length-1][1];
    }
    // now: giá trị đang vẽ, to: giá trị đích. away: rời màn diễn khi đang nhập liệu; closed: nhắm mắt khi nhập mật khẩu.
    const now = { p:0, x:0, y:0, closed:0, away:0 }, to = { ...now };
    const RATE = { p:7, x:8, y:8, closed:9, away:7 };
    let renderer, rig, frame = 0, last = 0, greetAt = -1e9;

    function draw(ms) {
        const t = quiet() ? 0 : ms/1000, {p,closed} = now, on = 1-now.away;
        const v = name => at(name,p)*on;
        const {root,head,eyes,smile,left,right} = rig;
        const greet = quiet() ? 0 : Math.max(0,1-(ms-greetAt)/1500);
        const wave = (p<.24 ? Math.sin(p/.24*Math.PI*6)*.5*Math.sin(p/.24*Math.PI) : 0)*on + Math.sin((ms-greetAt)/95)*.3*greet*(p<.2?on:0);
        root.position.y = .12+Math.sin(t*1.7)*.06+v('hop');
        root.rotation.set(.04+v('lean')*.55,.31+at('spin',p),.035+v('side'));
        head.rotation.set(.035+now.y*.17+.17*closed+v('headX'),.05+now.x*.27+v('headY'),.114+.03*Math.sin(t*1.32)-closed*.1);
        const pose = (name,hide) => lerp(lerp(REST[name],at(name,p),on),hide,closed), sway = .03*Math.sin(t*1.9);
        left.shoulder.rotation.set(lerp(v('fwL'),-1.05,closed),0,pose('shL',-1.75)+sway);
        left.elbow.rotation.set(0,0,pose('elL',-1.55)-closed*.35);
        right.shoulder.rotation.set(lerp(v('fwR'),-1.05,closed),0,pose('shR',1.75)+sway+v('scan'));
        right.elbow.rotation.set(0,0,pose('elR',1.55)+closed*.35+wave*1.15);
        right.hand.rotation.z = wave*.3;
        const grip = v('grip'), joy = v('joy');
        right.fingers.rotation.x = -1.95*grip;
        left.fingers.rotation.x = -.18;
        rig.glass.visible = grip > .02;
        rig.glass.scale.setScalar(Math.max(.001,grip));
        const blink = Math.max(0,1-Math.abs(t%4.6-3.7)/.105), shut = Math.max(closed,blink,v('squint'));
        for (const eye of eyes) { eye.visible = joy <= .5; eye.scale.set(1+shut*.35,1-shut*.86,1); }
        for (const eye of rig.happy) { eye.visible = joy > .5; eye.scale.setScalar(Math.max(.001,Math.min(1,(joy-.5)*2.6))); }
        smile.scale.set(1+joy*.45,1+joy*.35,1);
        rig.pulse.scale.y = 1+.35*Math.sin(t*3.1)*(1-.6*grip);
        renderer.render(rig.scene,rig.camera);
        guide.style.setProperty('--turn',at('spin',p)/Math.PI/2);
        guide.style.setProperty('--scan',v('reach'));
        guide.style.setProperty('--done',joy);
    }
    function step(dt) {
        let moving = false;
        for (const key in RATE) {
            now[key] = quiet() ? to[key] : lerp(to[key],now[key],Math.exp(-dt*RATE[key]));
            moving ||= Math.abs(to[key]-now[key]) > .001;
        }
        return moving;
    }
    function loop(ms) {
        if (document.hidden || document.documentElement.classList.contains('sc-freeze') || quiet() || !host.clientWidth) { frame = 0; return; }
        if (ms-last >= (renderer.isSoftware ? 31 : 15)) { step(Math.min(.05,(ms-last)/1000)); last = ms; draw(ms); }
        frame = requestAnimationFrame(loop);
    }
    function wake() {
        if (!rig) return;
        if (quiet()) { step(0); draw(0); }                  // giảm chuyển động: đổi tư thế ngay, không chạy vòng lặp
        else if (!frame) frame = requestAnimationFrame(loop);
    }
    function resize() {
        const {clientWidth:w,clientHeight:h} = host;
        if (!rig || !w || !h || document.hidden) return;
        // Máy không có WebGL vẽ bằng CPU, nên giới hạn số điểm ảnh.
        renderer.setPixelRatio(renderer.isSoftware ? Math.min(2,Math.sqrt(680000/(w*h))) : Math.min(2,devicePixelRatio));
        renderer.setSize(w,h,false);
        rig.camera.aspect = w/h;
        rig.camera.updateProjectionMatrix();
        draw(performance.now());
        wake();
    }
    function push(distance) {
        to.p = Math.min(1,Math.max(0,to.p+distance));
        if (to.p > .03) hint?.classList.add('off');
        wake();
    }
    function look() {
        const id = document.activeElement?.id, typing = id === 'username', secret = id === 'password' || id === 'pwdToggle';
        Object.assign(to,{ away:typing || secret ? 1 : 0, closed:secret ? 1 : 0, x:typing ? .84 : 0, y:typing ? .3 : 0 });
        wake();
    }

    fetch(source.href).then(r => r.ok ? r.arrayBuffer() : Promise.reject(new Error('HTTP '+r.status))).then(buffer => {
        const start = next => { renderer = next; rig = buildRig(buffer,renderer); resize(); };
        const first = window.createDeskRenderer(document.createElement('canvas'),start);
        host.append(first.domElement);
        start(first);
        host.querySelector('.fallback').hidden = true;
        if (hint) hint.hidden = false;
        greetAt = performance.now()+500;
        new ResizeObserver(resize).observe(host);
        reduced.addEventListener('change',resize);
        document.addEventListener('visibilitychange',resize);
        addEventListener('hdscene:close',resize);
        // Bộ nghe thụ động: trang vẫn cuộn bình thường khi màn hình thấp.
        addEventListener('wheel',e => {
            if (!e.ctrlKey) push(e.deltaY*(e.deltaMode === 1 ? 18 : e.deltaMode === 2 ? 400 : 1)/2100);
        },{passive:true});
        let touchY = 0;
        guide.addEventListener('touchstart',e => { touchY = e.touches[0].clientY; },{passive:true});
        guide.addEventListener('touchmove',e => {
            const y = e.touches[0].clientY;
            push((touchY-y)/420);
            touchY = y;
        },{passive:true});
        document.addEventListener('pointermove',e => {
            if (quiet() || e.pointerType !== 'mouse' || document.querySelector('.input:focus-within')) return;
            to.x = e.clientX/innerWidth*2-1;
            to.y = e.clientY/innerHeight*2-1;
        },{passive:true});
        document.addEventListener('focusin',look);
        document.addEventListener('focusout',() => queueMicrotask(look));
        addEventListener('deskai:success',() => { Object.assign(to,{p:1,away:0,closed:0,x:0,y:0}); now.p = Math.max(now.p,.8); wake(); });
        addEventListener('pageshow',e => { if (e.persisted) { now.p = to.p = 0; look(); resize(); } });
        look();
    }).catch(error => console.warn('Không nạp được robot DeskAI:',error.message));
})();
