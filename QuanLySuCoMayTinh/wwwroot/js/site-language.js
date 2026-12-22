(() => {
    const picker = document.getElementById('siteLanguage');
    const cookieLanguage = document.cookie.match(/(?:^|; *)HelpdeskLanguage=(vi|en)(?:;|$)/)?.[1];
    let language = cookieLanguage || 'vi';
    try {
        const saved = localStorage.getItem('diagnosisLanguage');
        if (saved === 'en' || saved === 'vi') language = saved;
    } catch {}
    let animation;
    function loadAnimation() {
        if (!picker?.dataset.animation) return;
        const host = picker.querySelector('.site-language-icon');
        const mount = () => {
            if (!window.lottie || animation) return;
            animation = window.lottie.loadAnimation({
                container: host, renderer: 'svg', loop: false, autoplay: false, path: picker.dataset.animation
            });
            animation.addEventListener('DOMLoaded', () => animation.goToAndStop(0, true));
        };
        if (window.lottie) mount();
        else {
            const existing = document.querySelector('script[src*="lottie_light.min.js"]');
            if (existing) existing.addEventListener('load', mount, { once: true });
            else {
                const player = document.createElement('script');
                player.src = 'https://cdnjs.cloudflare.com/ajax/libs/lottie-web/5.12.2/lottie_light.min.js';
                player.addEventListener('load', mount, { once: true });
                document.head.append(player);
            }
        }
    }

    // Remember source text per node so reversing language never requires a second dictionary.
    const originals = new WeakMap();
    window.uiOriginalText = option => originals.get(option.firstChild)?.text?.original ?? option.text;
    const excluded = 'script,style,noscript,textarea,code,pre,template,svg,[translate="no"],[contenteditable],[data-diagnosis-id],[data-en]';
    const attrs = ['placeholder', 'title', 'aria-label', 'alt', 'data-bs-title'];
    function translate(node, key, value, explicit) {
        let state = originals.get(node);
        let source = state?.[key];
        if (!source || value !== source.rendered) source = { original:value };
        const vi = source.original;
        const validation = key === 'text' && node.parentElement.matches('.field-validation-error, .validation-summary-errors li, [data-valmsg-for] *')
            ? window.uiValidation?.(vi.trim(), language) : null;
        let result = validation ?? vi;
        if (!validation && language === 'en') {
            const clean = vi.trim();
            const en = explicit != null && explicit !== clean ? explicit : window.uiText?.(clean);
            if (en != null && en !== clean) result = vi.replace(clean, () => en);
        }
        if (value !== result) {
            if (!state) originals.set(node, state = {});
            state[key] = { original:vi, rendered:result };
            if (key === 'text') {
                const option = node.parentElement;
                if (option instanceof HTMLOptionElement && !option.hasAttribute('value'))
                    option.value = option.text;
                node.data = result;
            } else node.setAttribute(key, result);
        }
    }
    function translateNode(node) {
        if (node.nodeType === Node.TEXT_NODE) {
            if (!node.data.trim()) return;
            const parent = node.parentElement;
            if (!parent || parent.closest(excluded)) return;
            const explicit = parent.childElementCount === 0 ? parent.dataset.uiEn : undefined;
            if (explicit != null || window.uiText) translate(node,'text',node.data,explicit);
            return;
        }
        if (node.nodeType !== Node.ELEMENT_NODE || node.getAttribute('translate') === 'no') return;
        for (const attr of attrs) {
            const current = node.getAttribute(attr);
            if (current !== null) translate(node,attr,current,node.getAttribute('data-en-'+attr));
        }
    }
    function translateTree(root) {
        if (!root?.isConnected || root.parentElement?.closest('[translate="no"],svg')) return;
        translateNode(root);
        if (root.nodeType !== Node.ELEMENT_NODE || root.closest(excluded)) return;
        if (!window.uiText) {
            // Home drives its own animated text. Only visit nodes explicitly marked for translation.
            for (const node of root.querySelectorAll('[data-ui-en],[data-en-placeholder],[data-en-title],[data-en-aria-label],[data-en-alt]')) {
                translateNode(node);
                if (node.firstChild?.nodeType === Node.TEXT_NODE) translateNode(node.firstChild);
            }
            if (root.dataset.uiEn && root.firstChild?.nodeType === Node.TEXT_NODE) translateNode(root.firstChild);
            return;
        }
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, {
            acceptNode(n) {
                if (n.nodeType !== Node.ELEMENT_NODE || !n.matches(excluded)) return NodeFilter.FILTER_ACCEPT;
                // SVG charts and textareas have translatable descriptions, not translatable contents.
                if (n.matches('svg,textarea')) translateNode(n);
                return NodeFilter.FILTER_REJECT;
            }
        });
        while (walker.nextNode()) translateNode(walker.currentNode);
    }

    function apply() {
        document.documentElement.lang = language;
        if (!document.cookie.split('; ').includes('HelpdeskLanguage=' + language)) {
            document.cookie = 'HelpdeskLanguage=' + language + '; Path=/; Max-Age=31536000; SameSite=Lax' + (location.protocol === 'https:' ? '; Secure' : '');
        }
        if (picker) {
            picker.querySelector('.site-language-code').textContent = language.toUpperCase();
            picker.setAttribute('aria-label', language === 'en' ? 'Chuyển sang tiếng Việt' : 'Switch to English');
        }
        translateTree(document.querySelector('title'));
        translateTree(document.body);
        window.dispatchEvent(new CustomEvent('sitelanguagechange', { detail: language }));
    }
    picker?.addEventListener('click', () => {
        language = language === 'en' ? 'vi' : 'en';
        if (!matchMedia('(prefers-reduced-motion: reduce)').matches) animation?.goToAndPlay(0, true);
        try { localStorage.setItem('diagnosisLanguage', language); } catch {}
        apply();
    });
    window.addEventListener('storage', event => {
        if (event.key !== 'diagnosisLanguage' || !['vi','en'].includes(event.newValue)) return;
        language = event.newValue;
        apply();
    });
    apply();
    loadAnimation();
    const observer = new MutationObserver(records => {
        // MVC validation can insert English defaults even on Vietnamese forms.
        if (language !== 'en') {
            for (const r of records) {
                if (r.target.parentElement?.closest('[data-valmsg-for], .validation-summary-errors') ||
                    r.target.matches?.('[data-valmsg-for], .validation-summary-errors')) translateTree(r.target);
            }
            return;
        }
        const roots = new Set();
        for (const record of records) {
            if (record.type !== 'childList') translateNode(record.target);
            else for (const node of record.addedNodes) roots.add(node);
        }
        for (const root of roots) translateTree(root);
    });
    observer.observe(document.body, {
        childList:true, subtree:true, characterData:true,
        attributes:true, attributeFilter:attrs
    });
})();
