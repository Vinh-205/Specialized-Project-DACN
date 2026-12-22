const assert = require('node:assert/strict');
const { relatedSolutions } = require('../wwwroot/js/diagnosis-result.js');

// Deliberately use different solution IDs and include incidental mentions of batteries.
const catalog = [
    { value: 70, original: 'Tắt máy, rút pin rồi tháo viền nhựa xung quanh màn hình.' },
    { value: 23, original: 'Nếu pin phồng, ngừng sử dụng.' },
    { value: 4, original: 'Kiểm tra bo mạch DC-in jack.' },
    { value: 8, original: 'Không liên quan đến nguồn.' },
    { value: 33, original: 'Dùng công cụ DDU để gỡ driver.' },
    { value: 52, original: 'Kiểm tra khe PCIe và nguồn.' }
];
const ids = (name, list = catalog) => relatedSolutions(name, list).map(item => item.value);
assert.deepEqual(ids('Pin Lithium bị phồng, chai hoặc hỏng tế bào'), [23]);
assert.deepEqual(ids('CHAI PIN'), [23]);
assert.deepEqual(ids('Kết nối nội bộ màn hình laptop bị lỏng'), [70]);
assert.deepEqual(ids('cong sac DC-in bi long'), [4]);
assert.deepEqual(ids('Driver đồ họa bị lỗi'), [33]);
assert.deepEqual(ids('lỗi mới'), []);
assert.deepEqual(ids(''), []);
assert.deepEqual(ids('pin lithium', catalog.slice(2)), []);
assert.deepEqual(ids('pin lithium', [...catalog, { value: 61, original: 'Quy trình thay pin lithium' }]), [23,61]);
console.log('Solution matching checks passed');
