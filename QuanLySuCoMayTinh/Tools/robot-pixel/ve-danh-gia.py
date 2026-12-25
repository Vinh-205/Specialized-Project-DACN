"""Dựng wwwroot/images/robot-danh-gia.png: 5 nét mặt robot cho trang đánh giá, từ 1 đến 5 sao.
Lấy khung có sẵn trong robot-pixel.png rồi vẽ lại mắt và miệng cho mức 1, 2, 3. Chạy: python ve-danh-gia.py"""
from pathlib import Path
from PIL import Image

ANH = Path(__file__).resolve().parents[2] / 'wwwroot/images'
W, H, COT = 96, 100, 11
SANG, NEN = (159, 227, 255, 255), (16, 41, 59, 255)
tam = Image.open(ANH / 'robot-pixel.png').convert('RGBA')


def khung(n):
    x, y = n % COT * W, n // COT * H
    return tam.crop((x, y, x + W, y + H))


def ve(anh, x0, y0, *hang):
    for y, dong in enumerate(hang):
        for x, o in enumerate(dong):
            if o == '#':
                anh.putpixel((x0 + x, y0 + y), SANG)


def net_mat(muc):
    if muc == 5:
        return khung(246)   # giơ hai tay
    if muc == 4:
        return khung(3)     # cười, vẫy tay
    anh = khung(249)        # hạ tay; xóa miệng, mức 1 và 2 xóa cả mắt
    for y in range(36 if muc == 3 else 26, 44):
        for x in range(30, 64):
            if anh.getpixel((x, y)) == SANG:
                anh.putpixel((x, y), NEN)
    if muc == 3:
        ve(anh, 44, 37, '########')
    elif muc == 2:
        for x in (37, 54):
            ve(anh, x, 29, '.##.', '####', '####', '####', '####', '.##.')
        ve(anh, 44, 37, '.######.', '#......#')
    else:
        for x in (37, 54):
            ve(anh, x, 32, '.##.', '####', '####', '.##.')
        ve(anh, 36, 27, '....#', '..##.', '##...')
        ve(anh, 54, 27, '#....', '.##..', '...##')
        ve(anh, 44, 37, '..####..', '.#....#.', '#......#')
    return anh


ra = Image.new('RGBA', (W * 5, H))
for muc in range(1, 6):
    ra.paste(net_mat(muc), ((muc - 1) * W, 0))
ra.save(ANH / 'robot-danh-gia.png', optimize=True)
