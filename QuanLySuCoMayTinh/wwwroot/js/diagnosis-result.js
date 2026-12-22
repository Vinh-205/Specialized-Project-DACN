// Recognise the subject of a procedure, not incidental steps such as "rút pin".
// Use words from the catalog so that edited or re-imported rows need not share IDs.
function relatedSolutions(fault, solutions) {
    const words = text => ' ' + text.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '')
        .replace(/đ/g, 'd').replace(/[^a-z0-9]+/g, ' ').trim() + ' ';
    const rules = [
        ['slot PCIe', 'khe PCIe'], ['HDMI/DP/VGA', 'cáp HDMI'], ['driver đồ họa', 'công cụ DDU'],
        ['màn hình LCD', 'đèn nền'], ['nội bộ màn hình', 'tháo viền nhựa xung quanh màn hình'],
        ['nguồn PSU', 'PSU'], ['pin lithium|chai pin|pin phồng|hỏng pin|battery', 'pin phồng|chai pin|thay pin lithium|swollen battery'],
        ['IC sạc', 'lỗi IC sạc đòi hỏi|thay IC sạc'], ['cổng sạc', 'DC-in jack|thay cổng sạc'],
        ['nghẹt bụi', 'bụi trong các cánh quạt'], ['thermal paste', 'tháo cụm tản nhiệt'], ['RAM lỏng', 'tháo tất cả thanh RAM'],
        ['bad sector', 'CrystalDiskInfo'], ['SSD bị lỗi firmware', 'Samsung Magician'],
        ['file hệ thống', 'SFC báo lỗi'], ['MBR/GPT', 'diskpart'], ['BOOTMGR', 'boot từ USB DVD cài Windows'],
        ['Windows Registry', 'Registry Cleaner'], ['sau Windows Update', 'lịch sử cập nhật'],
        ['ransomware', 'tiền chuộc'], ['adware', 'AdwCleaner'], ['Visual C++ Redistributable', 'MSVCP140'],
        ['0x0000007E', 'tên file gây lỗi'], ['0x000000D1', 'eventvwr msc'],
        ['0xC000021A', 'winlogon exe'], ['0x0000001A', 'Windows Memory Diagnostic'],
        ['0x00000050', 'pagefile'], ['driver WiFi', 'WiFi adapter'], ['WiFi card bị lỏng', 'card WiFi'],
        ['DNS', 'đổi DNS thủ công'], ['TCP/IP', 'netsh int ipv4 reset'], ['driver Ethernet', 'Ethernet adapter'],
        ['bàn phím', 'tràn nước'], ['touchpad', 'touchpad'], ['driver âm thanh', 'biểu tượng loa'],
        ['driver USB', 'thiết bị USB'], ['đầy dung lượng', 'Storage Sense'], ['Bluetooth', 'bật Bluetooth trong Settings'],
        ['webcam', 'privacy camera'], ['jack âm thanh', 'làm sạch jack âm thanh'], ['máy in', 'Print Spooler'],
        ['tài khoản Windows', 'tài khoản Microsoft'], ['chuyển dữ liệu', 'loại dữ liệu cần giữ'],
        ['hệ điều hành cũ', 'đủ cấu hình cho phiên bản mới'], ['nút nguồn', 'ruy băng nút nguồn'],
        ['bản lề', 'bản lề chỉ lỏng'], ['quạt tản nhiệt', 'xoay cánh quạt'], ['UEFI', 'cấu hình khởi động hiện tại']
    ];
    const matches = (text, keys) => keys.split('|').some(key => text.includes(words(key)));
    const name = words(fault);
    const subjects = rules.filter(([keys]) => matches(name, keys));
    return solutions.filter(option => {
        const text = words(option.original);
        return subjects.some(([, keys]) => matches(text, keys));
    });
}

if (typeof module !== 'undefined' && module.exports) module.exports = { relatedSolutions };
if (typeof document !== 'undefined') (() => {
    const rows = document.getElementById('faultRows');
    const template = rows.firstElementChild.cloneNode(true);
    const all = document.getElementById('allFaults');
    if (all) document.getElementById('faultFilterLabel').hidden = false;
    const selectors = () => rows.querySelectorAll('select[name="MaLoiIds"]');
    function refilter() {
        for (const select of selectors())
            select.closest('.fault-field').querySelector('input[type="search"]').dispatchEvent(new Event('input'));
    }
    all?.addEventListener('change', refilter);
    const normalize = value => value.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd');

    function enhance(field) {
        const select = field.querySelector('select');
        const nativeLabel = field.querySelector('label');
        const label = field.dataset.label;
        const isSolution = select.name === 'MaGiaiPhapIds';
        const picker = document.createElement('details');
        picker.className = 'fault-picker';
        picker.innerHTML = '<summary><span></span><i class="bi bi-chevron-down" aria-hidden="true"></i></summary>' +
            '<div class="fault-picker-panel"><input type="search" class="form-control form-control-sm">' +
            '<div class="fault-options"></div><div class="small text-muted" role="status" hidden data-ui-en="No results found.">Không tìm thấy kết quả.</div></div>';

        const caption = document.createElement('div');
        caption.textContent = label;
        caption.dataset.uiEn = isSolution ? 'Solution' : 'Fault code';
        const trigger = picker.querySelector('summary');
        const search = picker.querySelector('input');
        const list = picker.querySelector('.fault-options');
        const empty = picker.querySelector('[role="status"]');
        const preview = document.createElement('details');
        preview.className = 'fault-instructions';
        preview.hidden = true;
        preview.innerHTML = '<summary data-ui-en="View full instructions">Xem hướng dẫn đầy đủ</summary><p class="mt-2 mb-0"></p>';
        search.placeholder = 'Tìm ' + label.toLowerCase() + '…';
        search.setAttribute('aria-label', search.placeholder);
        search.dataset.enPlaceholder = search.dataset.enAriaLabel = isSolution ? 'Search solutions…' : 'Search fault codes…';
        search.addEventListener('keydown', event => {
            if (event.key === 'Enter') event.preventDefault();
        });

        const options = Array.from(select.options).filter(option => option.value).map(option => {
            const original = option.dataset.vi ?? option.textContent.trim();
            const full = isSolution ? original : '#' + option.value + ' ' + diagnosisLabel('fault', option.value, original);
            const short = full.length > 105 && isSolution ? full.slice(0, 102).replace(/\s+\S*$/, '') + '…' : full;
            const button = document.createElement('button');
            button.type = 'button';
            button.textContent = short;
            button.addEventListener('click', () => {
                if (select.value !== option.value) {
                    select.value = option.value;
                    select.dispatchEvent(new Event('change'));
                    if (!isSolution) refilter();
                }
                picker.open = false;
                trigger.focus();
            });
            list.append(button);
            return { value: option.value, short, full, original, button, related: option.dataset.related === 'yes',
                searchable: normalize(isSolution ? full : '#' + option.value + ' ' + original + ' ' + diagnosisEnglish('fault', option.value)) };
        });

        const fault = field.closest('.fault-row').querySelector('select[name="MaLoiIds"]');
        let matches = [];
        const showAll = document.createElement('input');
        const toggle = document.createElement('label');
        const hint = document.createElement('div');
        function syncSolution() {
            const option = fault.selectedOptions[0];
            matches = fault.value ? relatedSolutions(option.dataset.vi ?? option.textContent, options) : [];
            showAll.checked = false;
            select.value = matches.length === 1 ? matches[0].value : '';
            search.value = '';
            picker.open = false;
            refresh();
            search.dispatchEvent(new Event('input'));
        }

        function describeMatch(chosen) {
            const en = document.documentElement.lang === 'en';
            const outside = !!chosen && matches.length > 0 && !matches.includes(chosen);
            const code = '#' + fault.value;
            toggle.hidden = !matches.length || matches.length === options.length;
            toggle.lastChild.textContent = (en ? 'All solutions' : 'Tất cả giải pháp') + ' (' + options.length + ')';
            hint.classList.toggle('text-warning-emphasis', outside);
            hint.classList.toggle('text-muted', !outside);
            field.toggleAttribute('data-outside', outside);
            if (!fault.value) hint.textContent = en ? 'Select a fault to filter solutions.' : 'Chọn mã lỗi để lọc giải pháp.';
            else if (!matches.length) hint.textContent = en ? 'No match. Choose from the full catalog.' : 'Chưa có gợi ý. Chọn trong toàn bộ danh mục.';
            else if (outside) hint.textContent = en ? 'Outside the suggestions for ' + code + '. Check before confirming.' : 'Ngoài gợi ý cho lỗi ' + code + '. Kiểm tra trước khi chốt.';
            else if (matches.length === 1) hint.textContent = en ? 'Suggested for fault ' + code + '. Review before confirming.' : 'Gợi ý cho lỗi ' + code + '. Kiểm tra trước khi chốt.';
            else hint.textContent = matches.length + (en ? ' solutions for fault ' : ' giải pháp cho lỗi ') + code;
            trigger.setAttribute('aria-disabled', String(!fault.value));
        }

        function refresh() {
            const chosen = options.find(option => option.value === select.value);
            trigger.firstElementChild.textContent = chosen?.short ?? (document.documentElement.lang === 'en'
                ? (isSolution ? 'Select a solution' : 'Select a fault')
                : (isSolution ? 'Chọn giải pháp' : 'Chọn mã lỗi'));
            trigger.setAttribute('aria-label', caption.textContent + ': ' + trigger.firstElementChild.textContent);
            trigger.removeAttribute('aria-invalid');
            for (const option of options) option.button.setAttribute('aria-pressed', option === chosen);
            if (isSolution) describeMatch(chosen);
            preview.hidden = !isSolution || !chosen;
            preview.open = false;
            preview.querySelector('p').textContent = chosen?.full ?? '';
        }

        search.addEventListener('input', () => {
            const query = normalize(search.value.trim());
            const used = new Set(Array.from(selectors()).filter(other => other !== select).map(other => other.value));
            for (const option of options) {
                const outside = !isSolution && all && !all.checked && !option.related && select.value !== option.value;
                const filtered = isSolution && (!fault.value || (matches.length && !showAll.checked && !matches.includes(option)));
                option.button.hidden = filtered || outside || (!isSolution && used.has(option.value)) || !option.searchable.includes(query);
            }
            empty.hidden = options.some(option => !option.button.hidden);
        });
        picker.addEventListener('toggle', () => {
            if (!picker.open) return;
            rows.querySelectorAll('.fault-picker[open]').forEach(other => {
                if (other !== picker) other.open = false;
            });
            search.value = '';
            search.dispatchEvent(new Event('input'));
            search.focus();
        });
        select.addEventListener('invalid', event => {
            event.preventDefault();
            trigger.setAttribute('aria-invalid', 'true');
            const firstInvalid = rows.querySelector('select:invalid');
            if (firstInvalid === select) {
                picker.open = true;
                search.focus();
            }
        });
        nativeLabel.hidden = true;
        nativeLabel.style.display = 'none';
        field.append(caption, picker, preview);
        select.addEventListener('change', refresh);
        field.addEventListener('translatepicker', () => {
            if (!isSolution) for (const option of options) {
                option.button.textContent = option.short = '#' + option.value + ' ' + diagnosisLabel('fault', option.value, option.original);
            }
            refresh();
        });
        if (isSolution) {
            const controls = document.createElement('div');
            controls.className = 'fault-filter small mb-0';
            hint.setAttribute('role', 'status');
            showAll.type = 'checkbox';
            toggle.append(showAll, document.createTextNode(''));
            controls.append(hint, toggle);
            field.insertBefore(controls, preview);
            showAll.addEventListener('change', () => {
                if (!showAll.checked && !matches.some(item => item.value === select.value))
                    select.value = matches.length === 1 ? matches[0].value : '';
                search.value = '';
                refresh();
                search.dispatchEvent(new Event('input'));
            });
            trigger.addEventListener('click', event => {
                if (fault.value) return;
                event.preventDefault();
                fault.closest('.fault-field').querySelector('summary').focus();
            });
            fault.addEventListener('change', syncSolution);
            syncSolution();
        } else refresh();
    }

    rows.closest('[data-diagnosis]').addEventListener('diagnosislanguagechange', () => {
        for (const field of rows.querySelectorAll('.fault-field')) field.dispatchEvent(new Event('translatepicker'));
    });
    rows.querySelectorAll('.fault-field').forEach(enhance);
    refilter();
    // Listen on document: Escape must also work when focus has left the open picker.
    document.addEventListener('keydown', event => {
        const open = event.key === 'Escape' && rows.querySelector('.fault-picker[open]');
        if (!open) return;
        open.open = false;
        open.querySelector('summary').focus();
    });
    // Gỡ lỗi chọn sai khi chẩn đoán lại: nêu rõ lỗi nào sẽ bị gỡ và chặn vừa gỡ vừa chọn lại.
    const oldFaults = document.getElementById('loiCu');
    const removed = () => Array.from(oldFaults?.querySelectorAll('input:checked') ?? [], box => ({
        id: box.value, name: box.closest('label').querySelector('.phieu-loi-ten').textContent.trim() }));
    const conflicts = () => removed().filter(item => Array.from(selectors()).some(select => select.value === item.id));
    function describeRemoval() {
        if (!oldFaults) return;
        const en = document.documentElement.lang === 'en';
        const clash = conflicts(), list = clash.length ? clash : removed();
        const note = document.getElementById('loiSeGo');
        note.hidden = !list.length;
        note.textContent = (clash.length ? (en ? 'Both selected and marked for removal: ' : 'Vừa chọn vừa đánh dấu gỡ: ')
            : (en ? 'Will be removed: ' : 'Sẽ gỡ: ')) + list.map(item => item.name).join('; ');
    }
    oldFaults?.addEventListener('change', describeRemoval);
    rows.addEventListener('change', describeRemoval, true);
    rows.closest('[data-diagnosis]').addEventListener('diagnosislanguagechange', describeRemoval);

    rows.closest('form').addEventListener('submit', event => {
        if (conflicts().length) {
            event.preventDefault();
            describeRemoval();
            oldFaults.scrollIntoView({ block: 'center' });
            oldFaults.querySelector('input:checked').focus();
            return;
        }
        const going = removed();
        const warning = (rows.querySelector('[data-outside]') ? (document.documentElement.lang === 'en'
            ? 'A solution is outside the suggestions for the selected fault.\n'
            : 'Có giải pháp nằm ngoài gợi ý cho mã lỗi đã chọn.\n') : '')
            + (going.length ? (document.documentElement.lang === 'en' ? 'Will be removed: ' : 'Sẽ gỡ: ') + going.map(item => item.name).join('; ') + '\n' : '');
        if (!confirm(warning + (document.documentElement.lang === 'en' ? 'Confirm diagnosis and send this device for repair?' : 'Xác nhận chốt đơn mang máy đi sửa chữa?')))
            event.preventDefault();
    });
    document.getElementById('addFaultRow').addEventListener('click', () => {
        const row = template.cloneNode(true);
        for (const select of row.querySelectorAll('select')) select.value = '';
        const remove = document.createElement('button');
        remove.type = 'button';
        remove.className = 'ai-btn-outline mb-2';
        remove.dataset.uiEn = 'Remove row';
        remove.textContent = 'Bỏ dòng';
        remove.addEventListener('click', () => {
            row.remove();
            remove.remove();
            refilter();
            document.getElementById('addFaultRow').focus();
        });
        rows.append(row, remove);
        row.querySelectorAll('.fault-field').forEach(enhance);
        if (all && selectors().length > row.querySelectorAll('[data-related="yes"]').length) all.checked = true;
        refilter();
        row.querySelector('summary').focus();
    });
})();
