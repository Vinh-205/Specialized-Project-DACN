(() => {
    const label = document.getElementById('dashboardGreeting');
    const icon = document.getElementById('dashboardGreetingIcon');
    if (!label || !icon) return;

    const motion = matchMedia('(prefers-reduced-motion: reduce)');
    const vietnamHour = new Intl.DateTimeFormat('en-GB', {
        hour: 'numeric', hourCycle: 'h23', timeZone: 'Asia/Ho_Chi_Minh'
    });
    const scenes = [
        ['morning', 'Chào buổi sáng', 'Good morning', '☀'],
        ['noon', 'Chào buổi trưa', 'Good afternoon', '☀'],
        ['afternoon', 'Chào buổi chiều', 'Good afternoon', '◒'],
        ['night', 'Chào buổi tối', 'Good evening', '☾']
    ];
    const fallback = icon.firstElementChild;
    const animationHost = document.createElement('span');
    animationHost.className = 'dh-greeting-animation';
    icon.append(animationHost);
    let animation;
    let activeScene;

    function update() {
        const hour = Number(vietnamHour.format(new Date()));
        const [scene, vi, en, symbol] = scenes[hour < 5 || hour >= 18 ? 3 : hour < 11 ? 0 : hour < 14 ? 1 : 2];
        label.textContent = document.documentElement.lang === 'en' ? en : vi;
        icon.dataset.scene = scene;
        fallback.textContent = symbol;

        if (!window.lottie || scene === activeScene) return;
        animation?.destroy();
        activeScene = scene;
        fallback.hidden = false;
        animation = window.lottie.loadAnimation({
            container: animationHost,
            renderer: 'svg',
            loop: true,
            autoplay: !motion.matches,
            path: icon.dataset.animationBase + 'greeting-' + scene + '.json'
        });
        animation.addEventListener('DOMLoaded', () => { fallback.hidden = true; });
    }

    window.addEventListener('sitelanguagechange', update);
    document.addEventListener('visibilitychange', () => { if (!document.hidden) update(); });
    motion.addEventListener('change', () => {
        if (motion.matches) animation?.goToAndStop(0, true);
        else animation?.play();
    });
    update();
    const player = document.querySelector('script[src*="lottie_light.min.js"]');
    player?.addEventListener('load', update, { once: true });
    setInterval(update, 1000);
})();
