// Ô tiền (data-tien): nhận 155000, 155.000, 155,000 hoặc 155 000 và gửi đi 155000.
// Ô kiểu number hiểu 155.000 là 155, nên phải tự đọc dấu phân cách hàng nghìn.
(() => {
    const doc = s => {
        s = s.trim();
        if (!s) return 0;
        return /^\d+$/.test(s) || /^\d{1,3}([., \u00a0])\d{3}(\1\d{3})*$/.test(s) ? Number(s.replace(/\D/g, '')) : NaN;
    };
    window.docTien = doc;
    const xet = o => o.setCustomValidity(Number.isNaN(doc(o.value))
        ? (document.documentElement.lang === 'en' ? 'Enter a whole amount, for example 155000 or 155.000.' : 'Nhập số tiền nguyên, ví dụ 155000 hoặc 155.000.') : '');
    document.addEventListener('input', e => { if (e.target.matches?.('[data-tien]')) xet(e.target); });
    // Đọc xong thì viết lại có dấu chấm để người dùng thấy đúng số tiền sẽ ghi.
    document.addEventListener('change', e => {
        const o = e.target;
        if (o.matches?.('[data-tien]') && o.value.trim() && !Number.isNaN(doc(o.value))) o.value = doc(o.value).toLocaleString('vi-VN');
    });
    document.addEventListener('formdata', e => {
        for (const o of e.target.querySelectorAll('[data-tien]'))
            if (o.name && !o.disabled && o.value.trim() && !Number.isNaN(doc(o.value))) e.formData.set(o.name, String(doc(o.value)));
    });
})();
