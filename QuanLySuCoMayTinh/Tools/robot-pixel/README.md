# Robot pixel ở trang đăng nhập

`robot-pixel.gif` là hình gốc (121 khung, mỗi ô pixel rộng 6 px). `ve-robot.py` tách nền, bỏ bóng dưới chân, rồi dựng thêm các động tác từ chính đầu, thân và tay của robot: đầu quay theo chuột, xoay một vòng, soi kính lúp, giơ tay mừng và che mắt. Kết quả là một tấm PNG, mỗi khung 96x100:

```
python Tools/robot-pixel/ve-robot.py Tools/robot-pixel/robot-pixel.gif wwwroot/images/robot-pixel.png
```

Cần `numpy` và `Pillow`. Script in ra vị trí từng động tác (`MUC`) và độ cao đầu ở 80 khung đầu (`DINH`); khi đổi hình thì cập nhật `AT` và `TOPS` trong `wwwroot/js/auth-deskai.js`.

`ve-danh-gia.py` dựng `robot-danh-gia.png` (5 nét mặt cho trang đánh giá) từ `robot-pixel.png`; chạy lại mỗi khi đổi tấm ảnh gốc.
