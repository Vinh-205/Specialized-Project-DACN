// Robot DeskAI kiểu pixel ở trang đăng nhập. Ảnh khung hình tách từ GIF bằng Tools/robot-pixel/tach-khung.py.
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
    const HOLD = new Set([0,29,34,63,116]);             // các khung GIF gốc giữ lâu gấp đôi
    // Đoạn khung [đầu, cuối, ms mỗi khung] cho từng trạng thái của biểu mẫu
    const CLIPS = {
        idle:[0,120,80],                                // cả vòng: chào, nhìn quanh, kiểm tra, vui
        look:[60,74,120],                               // nhìn sang biểu mẫu khi nhập tên
        shy:[0,1,420],                                  // nhắm mắt khi nhập mật khẩu
        loading:[80,101,80],                            // thanh tiến trình khi đang xác thực
        success:[102,119,80]
    };
    const sheet = new Image(), brush = canvas.getContext('2d');
    let clip = 'idle', frame = 0, timer = 0;

    function pick() {
        for (const state of ['success','loading']) if (panel.classList.contains(state)) return state;
        const id = document.activeElement?.id;
        return id === 'username' ? 'look' : id === 'password' || id === 'pwdToggle' ? 'shy' : 'idle';
    }
    function draw() {
        brush.clearRect(0,0,WIDTH,HEIGHT);
        brush.drawImage(sheet,frame%COLUMNS*WIDTH,Math.floor(frame/COLUMNS)*HEIGHT,WIDTH,HEIGHT,0,0,WIDTH,HEIGHT);
        canvas.dataset.clip = clip;
        canvas.dataset.frame = frame;
    }
    function tick(restart) {
        clearTimeout(timer);
        const next = pick(), [first,last,ms] = CLIPS[next];
        if (quiet()) {                                  // giảm chuyển động: mỗi trạng thái một hình đứng yên
            clip = next;
            frame = { idle:2, look:66, shy:0, loading:90, success:110 }[next];
            return draw();
        }
        if (next !== clip || restart === true) { clip = next; frame = first; }
        else if (!document.hidden && !document.documentElement.classList.contains('sc-freeze')) frame = frame >= last ? first : frame+1;
        draw();
        timer = setTimeout(tick,clip === 'idle' && HOLD.has(frame) ? ms*2 : ms);
    }
    function resize() {
        // Phóng theo bội số nguyên của điểm ảnh màn hình để ô pixel luôn vuông và đều.
        const ratio = devicePixelRatio || 1;
        const scale = Math.max(1,Math.floor(Math.min(host.clientWidth/WIDTH,host.clientHeight/HEIGHT)*ratio))/ratio;
        canvas.style.width = WIDTH*scale+'px';
        canvas.style.height = HEIGHT*scale+'px';
    }

    sheet.onload = () => {
        canvas.width = WIDTH;
        canvas.height = HEIGHT;
        new ResizeObserver(resize).observe(host);
        resize();
        tick(true);
        reduced.addEventListener('change',tick);
        new MutationObserver(() => tick()).observe(panel,{ attributes:true, attributeFilter:['class'] });
        document.addEventListener('focusin',() => tick());
        document.addEventListener('focusout',() => queueMicrotask(tick));
    };
    sheet.src = canvas.dataset.src;
})();
