(() => {
    'use strict';
    const form = document.querySelector('#loginForm');
    const password = form.elements.password;
    const username = form.elements.username;
    const toggle = document.querySelector('#pwdToggle');
    const submit = document.querySelector('#submitBtn');
    const label = document.querySelector('#submitText');
    const caps = document.querySelector('.caps');
    const status = document.querySelector('#loginStatus');
    const panel = document.querySelector('.panel');
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const quiet = () => reduced.matches || document.documentElement.classList.contains('reduce-motion');
    const text = (vi, en) => document.documentElement.lang === 'en' ? en : vi;
    let failure = '';
    let state = 'ready';
    let scene = null;

    // The original PIN illustration has four dot positions. Only its frame is animated.
    const pinBox = document.querySelector('#authPinAnim');
    if (pinBox && window.lottie) {
        const frames = [0, 28, 36, 46, 53];
        const playhead = { frame:0 };
        const pin = lottie.loadAnimation({
            container:pinBox, renderer:'svg', loop:false, autoplay:false, path:pinBox.dataset.src
        });
        function syncPin() {
            if (!pin.isLoaded || scene) return;
            const frame = frames[Math.min(password.value.length, frames.length - 1)];
            if (quiet() || !window.gsap) {
                window.gsap?.killTweensOf(playhead);
                playhead.frame = frame;
                pin.goToAndStop(frame, true);
                return;
            }
            gsap.to(playhead, {
                frame, overwrite:true, duration:Math.abs(frame-playhead.frame)/100, ease:'none',
                onUpdate:() => pin.goToAndStop(playhead.frame, true)
            });
        }
        pin.addEventListener('DOMLoaded', syncPin);
        pin.addEventListener('data_failed', () => { pinBox.hidden = true; });
        for (const event of ['input','change','focus']) password.addEventListener(event, syncPin);
        reduced.addEventListener('change', syncPin);
        addEventListener('hdscene:open', () => window.gsap?.killTweensOf(playhead));
        addEventListener('hdscene:close', syncPin);
        addEventListener('pageshow', syncPin);
    }
    function closeScene() {
        const exiting = scene;
        scene = null;
        panel.inert = false;
        document.querySelector('header').inert = false;
        return exiting?.close();
    }
    function render() {
        const visible = password.type === 'text';
        toggle.setAttribute('aria-pressed', String(visible));
        toggle.title = visible ? text('Ẩn mật khẩu','Hide password') : text('Hiện mật khẩu','Show password');
        toggle.setAttribute('aria-label', toggle.title);
        username.setCustomValidity('');
        password.setCustomValidity('');
        const busy = state !== 'ready';
        submit.disabled = busy;
        form.setAttribute('aria-busy', String(busy));
        panel.classList.toggle('success', state === 'success');
        panel.classList.toggle('loading', state === 'loading');
        label.textContent = state === 'loading' ? text('Đang xác thực…','Signing in…')
            : state === 'success' ? text('Đăng nhập thành công','Signed in') : text('Đăng nhập','Sign in');
        status.classList.toggle('error', !!failure);
        status.textContent = failure;
    }
    label.removeAttribute('data-ui-en');
    toggle.addEventListener('click', () => {
        password.type = password.type === 'password' ? 'text' : 'password';
        render();
        password.focus({ preventScroll:true });
    });
    ['keydown','keyup'].forEach(event => password.addEventListener(event, e => {
        caps.hidden = !e.getModifierState('CapsLock');
    }));
    password.addEventListener('blur', () => { caps.hidden = true; });
    for (const field of [username, password]) {
        field.addEventListener('input', () => { field.setCustomValidity(''); });
        field.addEventListener('invalid', () => {
            if (!field.value) field.setCustomValidity(field === username
                ? text('Vui lòng nhập tên đăng nhập.', 'Enter your username.')
                : text('Vui lòng nhập mật khẩu.', 'Enter your password.'));
        });
    }
    addEventListener('sitelanguagechange', render);
    addEventListener('pageshow', event => {
        if (event.persisted) {
            closeScene();
            state = 'ready';
            failure = '';
            password.type = 'password';
            render();
        }
    });
    // Keep the native form submission available if fetch is unsupported.
    if (!window.fetch || !window.AbortController) return;
    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (state !== 'ready') return;
        panel.querySelector('.message')?.remove();
        state = 'loading';
        failure = '';
        render();
        const abort = new AbortController();
        const timeout = setTimeout(() => abort.abort(), 20000);
        try {
            if (!quiet() && window.HDScene) {
                scene = HDScene.open('login');
                panel.inert = true;
                document.querySelector('header').inert = true;
            }
            const response = await fetch(form.action, {
                method:'POST', body:new FormData(form), credentials:'same-origin',
                headers:{ Accept:'application/json' }, signal:abort.signal
            });
            const data = response.headers.get('content-type')?.includes('application/json')
                ? await response.json() : null;
            if (!response.ok || data?.success !== true || typeof data.redirectUrl !== 'string') {
                throw new Error(data?.message || (response.status === 400
                    ? 'Phiên đăng nhập đã hết hạn. Vui lòng tải lại trang.'
                    : 'Không thể đăng nhập lúc này. Vui lòng thử lại.'));
            }
            const destination = new URL(data.redirectUrl, location.href);
            if (destination.origin !== location.origin) throw new Error('Đường dẫn chuyển tiếp không hợp lệ.');
            // The 2.2 seconds include time spent waiting for the server.
            if (scene) await scene.wait(2200);
            state = 'success';
            render();
            window.dispatchEvent(new Event('deskai:success'));
            if (scene) {
                scene.morph();
                await new Promise(resolve => setTimeout(resolve, 800));
                HDScene.markArrival();
            }
            location.assign(destination.href);
        } catch (error) {
            await closeScene();
            state = 'ready';
            failure = error.name === 'AbortError' || error instanceof TypeError
                ? 'Kết nối bị gián đoạn. Vui lòng thử lại.' : error.message;
            render();
            status.focus({preventScroll:true});
            if (status.getBoundingClientRect().bottom > innerHeight) status.scrollIntoView({block:'nearest'});
            if (!quiet() && panel.animate) panel.animate(
                [0, -6, 5, -3, 0].map(x => ({ transform:'translateX(' + x + 'px)' })), { duration:300 });
        } finally { clearTimeout(timeout); }
    });
    render();
})();
