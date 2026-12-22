(() => {
    'use strict';
    const dialog = document.getElementById('cdLoading');
    if (!dialog?.showModal) return; // Keep native POST and validation on older browsers.
    const pendingKey = 'helpdesk.pendingDiagnosis';
    const soundKey = 'helpdesk.diagnosisSound';
    const quiet = () => document.documentElement.classList.contains('reduce-motion')
        || matchMedia('(prefers-reduced-motion: reduce)').matches;

    function show(ticket, count) {
        document.getElementById('cdTicket').textContent = '#HD-' + String(ticket).padStart(4, '0');
        document.getElementById('cdSymptomCount').textContent = count;
        const label = document.getElementById('cdSymptomLabel');
        label.dataset.uiEn = count === 1 ? 'symptom' : 'symptoms';
        if (document.documentElement.lang === 'en') label.textContent = label.dataset.uiEn;
        dialog.showModal();
    }

    function chime() {
        if (!window.AudioContext || document.hidden) return;
        try {
            const audio = new AudioContext();
            // A soft rising major chord. Never replay a blocked sound on a later click.
            const start = audio.currentTime + .05;
            for (const [offset, hz, peak] of [[0, 523.25, .072], [.1, 659.25, .06], [.2, 783.99, .052]]) {
                const bell = audio.createOscillator();
                const envelope = audio.createGain();
                bell.connect(envelope).connect(audio.destination);
                bell.frequency.value = hz;
                const t = start + offset;
                envelope.gain.setValueAtTime(0, t);
                envelope.gain.linearRampToValueAtTime(peak, t + .016);
                envelope.gain.exponentialRampToValueAtTime(.0001, t + .58);
                bell.start(t);
                bell.stop(t + .6);
            }
            setTimeout(() => audio.close().catch(() => {}), 1100);
            audio.resume().catch(() => {});
        } catch { /* An unavailable audio device must not block the result. */ }
    }

    // Only a fresh server-rendered result for this ticket can complete the animation.
    if (dialog.dataset.resultTicket) {
        let pending;
        try {
            pending = JSON.parse(sessionStorage.getItem(pendingKey));
            sessionStorage.removeItem(pendingKey);
        } catch { return; }
        if (pending?.ticket !== dialog.dataset.resultTicket || Date.now() - pending.at > 120000
            || ['reload','back_forward'].includes(performance.getEntriesByType('navigation')[0]?.type)) return;
        const matched = dialog.dataset.matched === 'yes';
        if (!quiet()) {
            dialog.classList.add('cd-complete');
            document.documentElement.classList.add('cd-arrival');
            show(pending.ticket, pending.count);
            // Keep the same chip in place across the native POST, then reveal the new view.
            const finish = () => {
                dialog.close();
                document.documentElement.classList.remove('cd-arrival');
            };
            dialog.addEventListener('animationend', event => {
                if (event.animationName === 'cd-leave') dialog.close();
            });
            setTimeout(() => dialog.close(), 1050);
            setTimeout(finish, 2200);
            addEventListener('pagehide', finish, { once:true });
        }
        if (matched && pending.sound) chime();
        return;
    }

    const form = document.getElementById('frmChanDoan');
    const sound = document.getElementById('cdSound');
    const submit = form.querySelector('.btn-submit');
    let enabled = true;
    try {
        sessionStorage.removeItem(pendingKey);
        const preference = sessionStorage.getItem(soundKey);
        enabled = preference === null ? sessionStorage.getItem('helpdesk.muted') !== '1' : preference === 'on';
    } catch { /* Per-tab storage can be unavailable. */ }
    sound.hidden = false;
    sound.setAttribute('aria-pressed', String(enabled));
    sound.addEventListener('click', () => {
        enabled = !enabled;
        sound.setAttribute('aria-pressed', String(enabled));
        try { sessionStorage.setItem(soundKey, enabled ? 'on' : 'off'); } catch {}
    });

    // ML.NET is fast locally. Show two cycles of the supplied Lottie before posting.
    const scanMs = 4250;
    dialog.style.setProperty('--cd-scan', scanMs + 'ms');
    const dots = dialog.querySelector('.cd-dots');
    let halo;
    if (!quiet() && window.lottie && dots) {
        halo = lottie.loadAnimation({
            container:dots, path:dots.dataset.src, renderer:'svg', loop:true, autoplay:false
        });
        halo.addEventListener('DOMLoaded', () => {
            halo.setSpeed(halo.getDuration() * 2000 / scanMs);
            dialog.classList.add('cd-with-dots');
            if (dialog.open && !quiet()) halo.play();
        });
    }

    let timer;
    function reset() {
        clearTimeout(timer);
        halo?.stop();
        dialog.close();
        submit.disabled = false;
        form.removeAttribute('aria-busy');
    }
    dialog.addEventListener('cancel', reset);
    addEventListener('pageshow', event => { if (event.persisted) reset(); });
    // Don't hide the outgoing dialog just before the next document paints.
    addEventListener('pagehide', () => clearTimeout(timer));
    form.addEventListener('submit', event => {
        if (submit.disabled) { event.preventDefault(); return; }
        const values = new FormData(form);
        const ticket = values.get('MaPhieu');
        const count = values.getAll('selectedTrieuChungs').length;
        if (!ticket || !count) return; // Let the server show validation without a loading sequence.
        event.preventDefault();
        show(ticket, count);
        submit.disabled = true;
        form.setAttribute('aria-busy','true');
        const duration = quiet() ? 0 : scanMs;
        if (duration && halo?.isLoaded) halo.goToAndPlay(0, true);
        timer = setTimeout(() => {
            try {
                sessionStorage.setItem(pendingKey, JSON.stringify({ticket, count, sound:enabled, at:Date.now()}));
            } catch {}
            form.submit();
        }, duration);
    });
})();
