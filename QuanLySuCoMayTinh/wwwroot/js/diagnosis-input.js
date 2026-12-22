(() => {
    const form = document.getElementById('frmChanDoan');
    const search = document.getElementById('tcSearch');
    const status = document.getElementById('tcMatchStatus');
    const toggle = document.getElementById('tcShowAll');
    const preview = document.getElementById('tcFaults');
    const ticket = form.elements.MaPhieu;
    const faults = JSON.parse(document.getElementById('diagnosisCatalog').textContent);
    for (const fault of faults) fault.en = diagnosisEnglish('fault', fault.id);
    const symptoms = Array.from(form.querySelectorAll('[data-tc-name]'), pill => {
        const input = pill.querySelector('input');
        const id = Number(input.value);
        return { id, input, pill, name: pill.dataset.tcName, en: diagnosisEnglish('symptom', id) };
    });
    const groups = [...form.querySelectorAll('.tc-group')];
    const normalize = text => text.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/wi-fi/g, 'wifi');
    let showAll = false;
    let filtering = false;
    let previousTicket = ticket.value;
    const ticketDescription = () => ticket.selectedOptions[0]?.dataset.moTa ?? '';
    let previousDescription = ticketDescription();
    let timer;

    function refresh() {
        const en = document.documentElement.lang === 'en';
        const text = diagnosticText();
        const selected = symptoms.filter(s => s.input.checked).map(s => s.id);
        const match = matchDiagnosisCatalog(text, symptoms, faults, selected);
        const query = normalize(search.value.trim());
        const automatic = !query && !showAll && match.symptoms.length > 0;
        const count = match.faults.length;
        document.getElementById('tcMatch').hidden = !text && !selected.length;
        status.textContent = count
            ? (en ? count + (count === 1 ? ' related fault code' : ' related fault codes') : count + ' mã lỗi liên quan')
            : (en ? 'No matching fault code. Select symptoms below.' : 'Chưa khớp mã lỗi. Hãy chọn triệu chứng bên dưới.');
        if (count && selected.length) status.textContent += en ? ' from selected symptoms' : ' theo triệu chứng đã chọn';
        if (count > 3) status.textContent += en ? ' · Showing the first 3' : ' · Hiển thị 3 mã đầu';
        toggle.hidden = !match.symptoms.length || Boolean(query);
        toggle.textContent = showAll
            ? (en ? 'Filter symptoms' : 'Lọc triệu chứng')
            : (en ? 'Show all symptoms' : 'Xem tất cả triệu chứng');
        preview.replaceChildren();
        for (const id of match.faults.slice(0, 3)) {
            const fault = faults.find(f => f.id === id);
            const li = document.createElement('li');
            const code = document.createElement('strong');
            code.textContent = '#' + id;
            li.append(code, diagnosisLabel('fault', id, fault.name));
            preview.append(li);
        }
        for (const item of symptoms) {
            const visible = query ? normalize(item.name + ' ' + item.en).includes(query)
                : !automatic || match.symptoms.includes(item.id);
            item.pill.classList.toggle('tc-hidden', !visible);
        }
        const active = automatic || Boolean(query);
        for (const group of groups) {
            const visible = group.querySelectorAll('.tc-pill-wrapper:not(.tc-hidden)').length;
            group.classList.toggle('tc-hidden', !visible);
            group.querySelector('.tc-visible-count').textContent = visible;
            const header = group.querySelector('.tc-group-header');
            const open = header.classList.contains('active');
            if (active && !filtering) group.dataset.wasOpen = String(open);
            const restore = !active && filtering && open !== (group.dataset.wasOpen === 'true');
            if ((active && visible && !open) || restore) toggleTrieuChungGroup(header);
        }
        filtering = active;
        document.getElementById('tcNoResult').style.display =
            groups.every(group => group.classList.contains('tc-hidden')) ? 'block' : 'none';
    }

    window.refreshDiagnosisFilter = refresh;
    toggle.addEventListener('click', () => { showAll = !showAll; refresh(); });
    search.addEventListener('input', refresh);
    for (const field of [descriptionInput, noteInput]) field.addEventListener('input', () => {
        showAll = false;
        clearTimeout(timer);
        timer = setTimeout(refresh, 180);
    });
    ticket.addEventListener('change', () => {
        if (previousTicket && previousTicket !== ticket.value) {
            noteInput.value = search.value = '';
            showAll = false;
            clearAll();
        }
        // Chỉ thay mô tả lấy từ phiếu trước; chữ người dùng tự gõ thì giữ nguyên.
        const typed = descriptionInput.value.trim();
        if (!typed || typed === previousDescription) descriptionInput.value = ticketDescription();
        previousDescription = ticketDescription();
        clearSuggestions();
        previousTicket = ticket.value;
        checkAccepted();
        refresh();
    });
    // Phiếu chưa có người nhận: phải nhận ca trước, nút chẩn đoán tạm khóa.
    function checkAccepted() {
        const waiting = ticket.selectedOptions[0]?.dataset.canNhan === '1';
        document.getElementById('canNhanCa').hidden = !waiting;
        document.getElementById('frmNhanCa').elements.id.value = ticket.value;
        form.querySelector('.btn-submit').disabled = waiting;
    }
    window.addEventListener('pageshow', () => { updateCount(); checkAccepted(); });
    checkAccepted();
    refresh();
})();
