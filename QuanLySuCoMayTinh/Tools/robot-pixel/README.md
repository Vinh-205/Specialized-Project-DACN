# Robot pixel ở trang đăng nhập

`robot-pixel.gif` là hình gốc (121 khung, mỗi ô pixel rộng 6 px). `tach-khung.py` tách nền, bỏ bóng dưới chân và ghép các khung thành một tấm PNG 96x100 mỗi khung:

```
python Tools/robot-pixel/tach-khung.py Tools/robot-pixel/robot-pixel.gif wwwroot/images/robot-pixel.png
```

Cần `numpy` và `Pillow`. Đoạn khung cho từng trạng thái nằm trong `CLIPS` của `wwwroot/js/auth-deskai.js`.
