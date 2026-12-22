const assert = require('node:assert/strict');
const { matchCatalog } = require('../wwwroot/js/diagnosis-filter.js');

// IDs intentionally differ from the demo database.
const symptoms = [
    { id: 10, name: 'Màn hình đơn sắc' },
    { id: 11, name: 'Pin không sạc được', en: 'Battery does not charge' },
    { id: 12, name: 'Pin hao nhanh', en: 'Battery drains fast' },
    { id: 13, name: 'WiFi yếu', en: 'Unstable Wi-Fi' },
    { id: 14, name: 'Quạt tản nhiệt không quay', en: 'Fan does not spin' },
    { id: 15, name: 'BSOD 0x0000001A' },
    { id: 16, name: 'BSOD 0x00000050' },
    { id: 17, name: 'Bàn phím bị liệt', en: 'Keyboard not working' },
    { id: 18, name: 'Lỗi máy in', en: 'Printer error' }
];
const faults = [
    { id: 30, name: 'Hỏng màn hình', symptoms: [10] },
    { id: 31, name: 'Chai pin', symptoms: [11,12] },
    { id: 32, name: 'Cổng sạc lỏng', symptoms: [11] },
    { id: 33, name: 'Driver WiFi', symptoms: [13] },
    { id: 34, name: 'Quạt bị kẹt', symptoms: [14] },
    { id: 35, name: 'BSOD 0x0000001A', symptoms: [15] },
    { id: 36, name: 'BSOD 0x00000050', symptoms: [16] },
    { id: 37, name: 'Bàn phím hỏng', symptoms: [17] },
    { id: 38, name: 'Máy in bị kẹt', symptoms: [18] }
];
const match = (text, selected = []) => matchCatalog(text, symptoms, faults, selected);
assert.deepEqual(match('battery').symptoms.sort(), [11,12]);
assert.deepEqual(match('PIN').faults, [31,32]);
assert.deepEqual(match('wifi').faults, [33]);
assert.deepEqual(match('Wi-Fi').symptoms, [13]);
assert.deepEqual(match('quat tan nhiet').faults, [34]);
assert.deepEqual(match('BÀN PHÍM').faults, [37]);
assert.deepEqual(match('máy in').faults, [38]);
assert.deepEqual(match('BSOD 0x00000050').faults, [36]);
assert.deepEqual(match('battery', [12]).faults, [31]);
assert.deepEqual(match('battery', [13]).faults, [33]);
assert.deepEqual(match('', [11,12]).faults, [31,32]);
assert.deepEqual(match('battery, wifi').faults.sort(), [31,32,33]);
assert.deepEqual(match('máy bị lỗi').faults, []);
assert.deepEqual(match('spinning').faults, []);
assert.deepEqual(match('').symptoms, []);
assert.deepEqual(match('pin khong sac duoc').faults.sort(), [31,32]);
assert.deepEqual(match('pin hao nhanh').faults, [31]);
assert.deepEqual(match('battery drains fast').symptoms, [12]);
assert.deepEqual(match('quạt, wifi yếu').faults.sort(), [33,34]);
assert.deepEqual(match('máy có lỗi #34').symptoms, [14]);
console.log('Diagnosis filter tests passed');
