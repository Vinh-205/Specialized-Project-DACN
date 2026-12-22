# Robot DeskAI (trang đăng nhập)

`dung-robot.py` dựng robot trong Blender 5.3 rồi xuất `robot-deskai.glb`, kèm file `robot-deskai.blend` để mở và chỉnh tay.

Dựng lại, chạy từ thư mục `QuanLySuCoMayTinh`:

```
blender --background --factory-startup --python Tools/robot-deskai/dung-robot.py -- <thư mục tạm>
```

Chép `robot-deskai.glb` trong thư mục tạm vào `wwwroot/models/`.
Động tác tự diễn nằm trong `wwwroot/js/auth-deskai.js`, phần `TRACKS` (tư thế) và `BEATS` (nhịp).
