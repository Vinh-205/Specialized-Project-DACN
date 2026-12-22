// Match against both catalog languages. IDs and links come from the active database.
(function () {
    const common = new Set(('may tinh laptop pc bi co khong duoc loi hu hong va hoac khi dung hay rat ' +
        'kiem tra can cho voi tu len bat thuong lai ketnoi the a an my is has does not no on or to of after with and ' +
        'computer issue problem error faulty damaged working').split(' '));
    function terms(text) {
        const normalized = text.toLowerCase().normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/[^a-z0-9]+/g, ' ')
            .replace(/\bwi fi\b/g, 'wifi')
            .replace(/\bdon sac\b/g, 'donsac')
            .replace(/\b(khong (len nguon|bat duoc)|will not turn on)\b/g, 'nguon')
            .replace(/\bbatter(y|ies)\b/g, 'pin')
            .replace(/\b(charging|charge|charger)\b/g, 'sac')
            .replace(/\b(may in|man hinh|ban phim|am thanh|o cung|tan nhiet|mat khau|ket noi|khoi dong|ban le|du lieu|do hoa|he dieu hanh)\b/g,
                phrase => phrase.replaceAll(' ', ''));
        return new Set(normalized.split(' ').filter(word => word.length > 1 && !common.has(word)));
    }

    function matchCatalog(text, symptoms, faults, selected) {
        // Keep separate issues even when one description is more specific than another.
        const phrases = text.split(/[,;\n+]|(?:^|\s)(?:và|va|and)(?:\s|$)/i).map(terms).filter(set => set.size);
        const codes = [...text.matchAll(/\b0x[0-9a-f]{8}\b/ig)].map(m => m[0].toLowerCase());
        const ids = [...text.matchAll(/#(\d+)\b/g)].map(m => Number(m[1]));
        const matching = new Set();
        const direct = new Map();
        const catalog = [...symptoms, ...faults].map(item => ({ item, words: terms(item.name + ' ' + (item.en || '')) }));
        if (codes.length || ids.length) {
            for (const { item, words } of catalog) {
                if (item.symptoms && (ids.includes(item.id) || codes.some(c => words.has(c)))) direct.set(item.id, 1);
                if (!item.symptoms && codes.some(c => words.has(c))) matching.add(item.id);
            }
        } else for (const phrase of phrases) {
            const scores = catalog.map(({ words }) => [...phrase].filter(word => words.has(word)).length);
            const best = Math.max(1, ...scores);
            catalog.forEach(({ item }, i) => {
                if (scores[i] !== best) return;
                if (item.symptoms) direct.set(item.id, best);
                else matching.add(item.id);
            });
        }
        // A component can appear only in the fault name (for example DNS).
        if (!matching.size) {
            for (const fault of faults) if (direct.has(fault.id))
                for (const id of fault.symptoms) matching.add(id);
        }
        const observed = selected.length ? new Set(selected) : matching;
        const exact = direct.size > 0 && (codes.length > 0 || ids.length > 0);
        const related = faults.map(fault => ({
            id: fault.id, hits: fault.symptoms.filter(id => observed.has(id)).length, direct: direct.get(fault.id) || 0
        })).filter(fault => {
            if (selected.length) return fault.hits > 0;
            return exact ? fault.direct > 0 : fault.hits + fault.direct > 0;
        });
        related.sort((a, b) => b.hits - a.hits || b.direct - a.direct || a.id - b.id);
        return { symptoms: [...matching], faults: related.map(item => item.id) };
    }

    if (typeof module !== 'undefined') module.exports = { matchCatalog };
    else window.matchDiagnosisCatalog = matchCatalog;
})();
