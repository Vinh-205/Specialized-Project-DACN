(() => {
    'use strict';
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const animations = new Set();
    const tweens = new Set();
    const hover = matchMedia('(hover: hover) and (pointer: fine)');
    document.querySelectorAll('.sketchbook-page .plate').forEach(plate => {
        plate.addEventListener('pointermove', event => {
            if (!hover.matches || reduced.matches) return;
            const bounds = plate.getBoundingClientRect();
            plate.style.setProperty('--hd-pointer-x', (event.clientX - bounds.left) + 'px');
            plate.style.setProperty('--hd-pointer-y', (event.clientY - bounds.top) + 'px');
        });
    });
    const seen = new WeakSet();
    function reveal(element, delay = 0) {
        if (seen.has(element)) return;
        seen.add(element);
        if (reduced.matches) return;
        if (window.gsap) {
            const tween = window.gsap.fromTo(element, { opacity: 0, y: 18 }, {
                opacity: 1, y: 0, duration: .62, delay: delay / 1000, ease: 'power2.out',
                clearProps: 'opacity,transform', onComplete: () => tweens.delete(tween)
            });
            tweens.add(tween);
            return;
        }
        const animation = element.animate([
            { opacity:0, translate:'0 18px' },
            { opacity:1, translate:'0 0' }
        ], { duration:620, delay, easing:'cubic-bezier(.2,.75,.25,1)', fill:'backwards' });
        animations.add(animation);
        animation.finished.catch(() => {}).finally(() => animations.delete(animation));
    }
    const selector = '.welcome-copy > *, .welcome-lede, .welcome-mascot, .welcome-card, .welcome-next > *, .sk-intro > *, .sb-stage, .sk-about > *, .sk-plates > *, .plate';
    const observer = new IntersectionObserver(entries => {
        let order = 0;
        entries.forEach(entry => {
            if (!entry.isIntersecting) return;
            reveal(entry.target, Math.min(order++ * 65, 260));
            observer.unobserve(entry.target);
        });
    }, { threshold:.08 });
    document.querySelectorAll(selector).forEach(element => observer.observe(element));
    reduced.addEventListener('change', () => {
        if (!reduced.matches) return;
        animations.forEach(animation => animation.cancel());
        tweens.forEach(tween => {
            const targets = tween.targets();
            tween.kill();
            window.gsap.set(targets, { clearProps: 'opacity,transform' });
        });
        tweens.clear();
    });
})();
