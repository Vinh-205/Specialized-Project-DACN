// Robot DeskAI kiểu pixel ở trang đăng nhập. Ảnh khung hình dựng từ GIF bằng Tools/robot-pixel/ve-robot.py.
// Chỉ để trang trí: biểu mẫu vẫn chạy khi không nạp được ảnh.
(() => {
    const canvas = document.querySelector('.bot canvas'), host = canvas.parentElement;
    const panel = document.querySelector('.panel');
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

    const WIDTH = 96, HEIGHT = 100, COLUMNS = 11;
    // Vị trí từng động tác trong tấm ảnh, do ve-robot.py in ra. Khung 0..120 là GIF gốc.
    const AT = { body:121, head:201, blink:210, spin:219, inspectIn:235, inspect:238, cheerIn:243, cheer:245, hide:249 };
    const TOPS = '34444455555555555555554444433333333333444555545554444445555566555433322222223333';   // độ cao đầu ở khung 0..79
    const HOLD = new Set([0,29,34,63]);                 // các khung GIF gốc giữ lâu gấp đôi
    const guide = document.querySelector('.guide');
    // Một bước diễn: khung hình, thời gian, tên động tác, độ cao nhảy (ô pixel), khung để thoát động tác
    const run = (first,count,ms,act,more) => Array.from({length:count},(_,i) => ({ f:first+i, ms, act, ...more?.(i) }));
    const back = steps => steps.slice().reverse();
    const inspectIn = run(AT.inspectIn,3,80,'inspect'), cheerIn = run(AT.cheerIn,2,80,'cheer'), hideIn = run(AT.hide,3,60,'hide');
    const inspectOut = back(inspectIn), cheerOut = back(cheerIn), hideOut = back(hideIn);
    const HOP = [0,-1,1,3,5,6,7,7,6,5,4,2,0,-1,-1,0];
    const spin = run(AT.spin,16,65,'spin',i => ({ y:HOP[i] }));
    const inspect = [0,1,2,2,1,0,4,3,4,0,1,2,1,0].map(i => ({ f:AT.inspect+i, ms:140, act:'inspect', out:inspectOut }));
    const cheer = n => Array.from({length:n},(_,i) => ({ f:AT.cheer+i%4, ms:110, act:'cheer', y:[0,2,3,1][i%4], out:cheerOut }));
    // enter chạy một lần, loop lặp lại
    const CLIPS = {
        idle:{ loop:[                                   // chào và nhìn quanh, xoay một vòng, soi lỗi, kiểm tra, báo xong
            ...run(0,80,80,'gif',i => HOLD.has(i) ? { ms:160 } : null), ...spin,
            ...inspectIn, ...inspect, ...inspectOut, ...run(80,22,80,'load'), ...cheerIn, ...cheer(16), ...cheerOut] },
        look:{ loop:run(60,15,120,'look') },            // nhìn sang biểu mẫu khi nhập tên
        shy:{ enter:hideIn, loop:[0,1].map(y => ({ f:AT.hide+3, ms:480, act:'hide', y, out:hideOut })) },   // che mắt khi nhập mật khẩu
        loading:{ loop:run(80,22,80,'load') },          // thanh tiến trình khi đang xác thực
        success:{ enter:cheerIn, loop:cheer(4) }
    };
    const STILL = { idle:2, look:66, shy:AT.hide+3, loading:90, success:AT.cheer };
    const sheet = new Image(), brush = canvas.getContext('2d');
    let clip = '', steps = [], index = 0, loopAt = 0, timer = 0, unit = 1, turns = 0;
    const mouse = { x:0, y:0, seen:-1e9 };
    let gaze = 4, drop = 0;                             // hướng đầu đang vẽ: 0 trái .. 4 giữa .. 8 phải; cúi 0..2 ô

    function pick() {
        for (const state of ['success','loading']) if (panel.classList.contains(state)) return state;
        const id = document.activeElement?.id;
        return id === 'username' ? 'look' : id === 'password' || id === 'pwdToggle' ? 'shy' : 'idle';
    }
    function cell(f,y = 0) {
        brush.drawImage(sheet,f%COLUMNS*WIDTH,Math.floor(f/COLUMNS)*HEIGHT,WIDTH,HEIGHT,0,y,WIDTH,HEIGHT);
    }
    function draw({ f, act, y = 0 }) {
        brush.clearRect(0,0,WIDTH,HEIGHT);
        const now = performance.now(), follow = act === 'gif' && now-mouse.seen < 2600 && !quiet();
        if (follow) {                                   // thân theo GIF, đầu quay về phía chuột
            const box = canvas.getBoundingClientRect(), dx = mouse.x-box.left-box.width/2, dy = mouse.y-box.top-box.height*.35;
            const reach = dx < 0 ? box.left+box.width/2 : innerWidth-box.left-box.width/2;
            gaze += Math.sign(Math.round(4+Math.max(-1,Math.min(1,dx/reach*1.5))*4)-gaze);
            drop += Math.sign(Math.round(Math.max(0,Math.min(1,dy/innerHeight*2))*2)-drop);
            cell(AT.body+f);
            cell((now%3900 < 130 ? AT.blink : AT.head)+gaze,+TOPS[f]-4+drop);
        } else { gaze = 4; drop = 0; cell(f); }
        canvas.style.transform = y ? 'translateY('+-y*unit+'px)' : '';
        Object.assign(canvas.dataset,{ clip, frame:f, act:follow ? 'follow' : act, gaze });
        guide.style.setProperty('--scan',act === 'inspect' ? 1 : 0);
        guide.style.setProperty('--done',act === 'cheer' ? 1 : 0);
    }
    function tick() {
        clearTimeout(timer);
        const next = pick(), step = steps[index];
        if (quiet()) {                                  // giảm chuyển động: mỗi trạng thái một hình đứng yên
            clip = next;
            steps = [];
            return draw({ f:STILL[next], act:'still' });
        }
        const frozen = document.hidden || document.documentElement.classList.contains('sc-freeze');
        // Đang xoay dở mà người dùng bấm vào ô nhập thì xoay cho hết rồi mới chuyển.
        const finishing = step?.act === 'spin' && step.f < AT.spin+15 && next !== 'success' && next !== 'loading';
        if (next !== clip && !finishing) {
            const lead = [...(next !== 'success' && step?.out || []), ...(CLIPS[next].enter || [])];
            steps = [...lead, ...CLIPS[next].loop];
            loopAt = lead.length;
            index = 0;
            clip = next;
        } else if (!frozen && ++index >= steps.length) index = loopAt;
        const current = steps[index];
        if (current.f === AT.spin && !frozen) guide.style.setProperty('--turn',++turns);
        draw(current);
        timer = setTimeout(tick,current.ms);
    }
    const react = () => { if (quiet() || pick() !== clip) tick(); };
    function resize() {
        // Phóng theo bội số nguyên của điểm ảnh màn hình để ô pixel luôn vuông và đều.
        const ratio = devicePixelRatio || 1;
        unit = Math.max(1,Math.floor(Math.min(host.clientWidth/WIDTH,host.clientHeight/HEIGHT)*ratio))/ratio;
        canvas.style.width = WIDTH*unit+'px';
        canvas.style.height = HEIGHT*unit+'px';
    }

    sheet.onload = () => {
        canvas.width = WIDTH;
        canvas.height = HEIGHT;
        new ResizeObserver(resize).observe(host);
        resize();
        tick();
        reduced.addEventListener('change',tick);
        new MutationObserver(react).observe(panel,{ attributes:true, attributeFilter:['class'] });
        document.addEventListener('focusin',react);
        document.addEventListener('focusout',() => queueMicrotask(react));
        document.addEventListener('pointermove',e => {
            if (e.pointerType === 'mouse') Object.assign(mouse,{ x:e.clientX, y:e.clientY, seen:performance.now() });
        },{ passive:true });
    };
    sheet.src = canvas.dataset.src;
})();
