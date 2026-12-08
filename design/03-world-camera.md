# Phần 3 — Thế giới mở & góc nhìn camera tự do (Godot 4 · Android)

Mục tiêu: một thế giới mở **liên mạch, có bản sắc, chạy được trên điện thoại**, với camera tự do
cảm ứng mượt mà — zoom chụm ngón tay, kéo ngắm cảnh độc lập, pixel-perfect không nhòe.

---

## 1. Thế giới mở: vùng đất & linh khí

### 1.1. Bản đồ vùng (region map)

Thế giới là **một bản đồ lớn duy nhất** (không load màn hình), chia vùng theo địa hình–khí hậu–linh
khí. Tọa độ thế giới tính bằng **tile 32×32 px**:

| Vùng | Khí hậu / Linh khí | Đặc trưng gameplay | Nguy hiểm |
|---|---|---|---|
| **Sơn Môn** (làng Vân Khê) | Ôn hòa, linh khí thấp | Khu an toàn, tông môn nhỏ, chợ, nhiệm vụ tân thủ | Không |
| **Linh Điền** | Mùa vụ, linh khí trung | Trồng linh thảo, thu hoạch theo mùa, đan lô | Sâu linh (nhỏ) |
| **Trúc Lâm Hải** | Ẩm, gió, linh khí mộc | Khai thác trúc/linh mộc, bí cảnh nhỏ, tầm nhìn thấp | Xà yêu, sương độc |
| **Huyền Cốc** | Lạnh, linh khí thủy–kim | Khoáng mạch, hang động, puzzle trận pháp | Yêu thú trung |
| **Cấm Địa Côn Lôn** | Cực đoan, linh khí cuồng | Boss thế giới, tài nguyên hiếm, độ kiếp | Cao (theo cảnh giới) |
| **Bí Cảnh** (instance) | Đặc thù theo mùa | Roguelite-lite: vào theo mùa/thời gian, loot lớn | Tùy bí cảnh |
| **Thị trấn Phàm Trần** | Không linh khí | Cốt truyện phàm nhân, nhân quả, thương điếm | Chính trị (không combat) |

Nguyên tắc thiết kế vùng: **mỗi vùng có 1 màu chủ đạo, 1 âm thanh chủ đạo, 1 loại tài nguyên, 1 loại
mối đe dọa**. Người chơi phải nhận ra vùng qua… 1/4 màn hình bên trái.

### 1.2. Kích thước & mật độ (realistic cho solo dev)

- Thế giới khởi đầu: **2048×1536 tile** (≈ 65k×49k px) — đủ "lớn" khi đi bộ, vừa sức nội dung.
- Mỗi vùng: 3–7 **POI** (điểm quan tâm) + 1 **điểm sự kiện** + 2–3 **khối procedural** (rừng, đá).
- Mở rộng sau này = thêm region file mới + nối vào portal/cổng, không sửa vùng cũ.

---

## 2. Kiến trúc bản đồ lớn: chunk loading & streaming

### 2.1. Phân hoạch

- **Chunk = 32×32 tile** (1024×1024 px). Mỗi chunk là 1 scene `.tscn` đóng gói: `TileMapLayer` +
  node trang trí + spawn points, sinh từ **bản đồ dữ liệu hybrid** (xem §2.3).
- Chunk lưu dạng file riêng `content/world/chunks/<x>_<y>.tscn` (hoặc sinh lúc chạy) → nạp dần.

```
                    ┌─────────────┐
   camera/player →  │ ChunkManager│ (autoload)
                    └──────┬──────┘
        nạp khi vào bán kính │ unload khi ra xa
   ┌────────┬────────┬───────┴───┬─────────┐
   │chunk   │chunk   │chunk ★    │chunk    │
   │(-1,0)  │(0,0)   │(1,0) đang │(2,0)    │
   │visible │visible │ streaming │queued   │
   └────────┴────────┴───────────┴─────────┘
```

### 2.2. ChunkManager (khung tham chiếu)

```gdscript
extends Node
# chunk_manager.gd — autoload "World"

const CHUNK := 32            # tile
const PX := CHUNK * 32       # 1024 px
@export var radius_load := 2     # chunk
@export var radius_unload := 3

var _loaded := {}            # Vector2i -> Node
var _pending := []           # hàng đợi nạp, mỗi khung 1 chunk

func _process(_d: float) -> void:
    if _pending.is_empty(): return
    var key: Vector2i = _pending.pop_front()
    var path := "res://content/world/chunks/%d_%d.tscn" % [key.x, key.y]
    if not ResourceLoader.exists(path): return
    ResourceLoader.load_threaded_request(path)   # nạp nền, không giật khung
    # .finished → add_child vào container; register spawn points (§2.4)

func update_around(world_pos: Vector2) -> void:
    var c := Vector2i(floori(world_pos.x / PX), floori(world_pos.y / PX))
    for y in range(-radius_load, radius_load + 1):
        for x in range(-radius_load, radius_load + 1):
            var key := c + Vector2i(x, y)
            if not _loaded.has(key) and not _pending.has(key):
                _pending.append(key)     # ưu tiên chunk gần camera trước
    for key in _loaded.keys():
        if (key - c).length() > radius_unload:
            _loaded[key].queue_free(); _loaded.erase(key)
```

Chiến thuật tiết kiệm:
- **Nạp nền**: `ResourceLoader.load_threaded_request` + hàng đợi **1 chunk/khung** → không bao giờ
  spike frame khi chạy ngựa/phi kiếm qua vùng mới.
- **Giữ chunk quanh nhân vật cả khi camera đi ngắm cảnh** (bán kính nạp theo *max(player, camera)*,
  bán kính unload theo *player*) — tránh "thế giới sập" sau lưng khi đang zoom out ngắm cảnh.
- **SubViewport nhỏ cho minimap** vẽ lại 1 chunk/2 giây, không vẽ mỗi khung.

### 2.3. Nội dung hybrid: tay + procedural

- **Sinh thủ công**: thôn xóm, POI, hang, cửa bí cảnh, tuyến đường chính (chi tiết, có chủ đích).
- **Sinh procedural**: khối rừng/đá/cỏ theo noise (FastNoiseLite) + biome map; seed lưu trong
  `world_seed.json` → **trùng lặp được** khi nạp lại.
- **Quy tắc vàng**: procedural tạo *nền*, tay tạo *điểm nhấn*. Người chơi nhớ POI, không nhớ bãi cỏ.

### 2.4. Quản lý thực thể ở xa (entity LOD)

| Khoảng cách tới camera | NPC / Yêu thú | Linh thảo / tài nguyên | Sự kiện |
|---|---|---|---|
| ≤ 16 tile | Update đầy đủ (AI, animation, path) | Update đầy đủ | Chạy |
| 16–32 tile | Update **1/6 nhịp** (0.1 s/lần), không animation | Tĩnh, chỉ hiện sprite | Chậm lại |
| 32–48 tile | **Bóng mờ / cờ hiệu** (1 sprite thay 5 node) | Ẩn, giữ dữ liệu | Tạm dừng |
| > 48 tile | **Despawn về pool** (lưu state vào chunk data) | Despawn (state lưu) | Tồn tại dạng "đếm ngược" |

- **Pooling**: quái/NPC tái sử dụng node (`set_process(false)` thay vì `queue_free`) — giảm GC spike
  trên Android (ART GC + Godot GC đều ghét spike).
- **Mô phỏng nền** (off-screen sim): đan lô, cây trồng, hồi sinh tài nguyên = **đếm thời gian**
  (`TimeManager` ghi mốc thời gian thật), không cần node — khi player quay lại mới "chốt" kết quả.
  Vừa rẻ, vừa tạo cảm giác "thế giới vẫn sống".
- **VisibleOnScreenNotifier2D** cho trang trí nặng (thác nước, cối xay): tắt particles khi ra khỏi màn.

---

## 3. Địa hình & TileMap (Godot 4.3+)

- Dùng **TileMapLayer** (mỗi layer 1 node: nền, đường, nước, trang trí trên) + **Y-sort** cho lớp
  "đứng" (cây, nhà, nhân vật).
- **Occlusion**: gán `LightOccluder2D` cho tường/nhà lớn để đèn lồng tạo bóng đổ cục bộ (chỉ ở
  tier Trung+, xem [Phần 5](05-performance-android.md)).
- **Đường đi**: `NavigationRegion2D` per-chunk (đơn giản, bake lúc export) cho NPC/đồng hành;
  player di chuyển tự do va chạm tile.
- **Nước**: layer riêng + shader sóng; vùng nước sâu = Area2D (bơi/đi thuyền sau này).
- Cỏ bụi: `MultiMeshInstance2D` (1 draw call cho cả bãi) + shader gió (Phần 1).

---

## 4. Camera tự do trên cảm ứng

### 4.1. Ba chế độ

| Chế độ | Cử chỉ | Ghi chú |
|---|---|---|
| **Follow** (mặc định) | — | Bám nhân vật, offset lệch nhẹ theo hướng di chuyển, damping 0.25 s |
| **Free-look** | Vuốt 1 ngón trên vùng world | Camera trượt độc lập; nút ⌂/Pin hiện ra để quay lại nhân vật |
| **Zoom** | Chụm 2 ngón | 0.5×–4×, mượt (nội suy mũ), snap nhẹ về các bội số nguyên ở cuối cử chỉ |

- **Double-tap** = quay về nhân vật ngay. **Chạm giữ** = ghim camera (không follow trong lúc ngắm).
- Cạnh màn hình **24 dp** là dead zone cho UI; vuốt bắt đầu từ đây không ăn camera.
- Con lăn/ pinch trên PC cũng hoạt động (InputEventMouseButton) để test trong editor.

### 4.2. Khung tham chiếu pinch-zoom + pixel snap

```gdscript
extends Camera2D
class_name FreeCamera2D

@export var zoom_min := 0.5
@export var zoom_max := 4.0
@export var follow_target: Node2D

var _touches := {}                # index -> screen pos
var _pinch_last := -1.0
var _zoom_target := 1.0
var free_look := false

func _input(e: InputEvent) -> void:
    if e is InputEventScreenTouch:
        if e.pressed: _touches[e.index] = e.position
        else:
            _touches.erase(e.index); _pinch_last = -1.0
    elif e is InputEventScreenDrag:
        _touches[e.index] = e.position
        match _touches.size():
            1:
                if free_look:
                    global_position -= e.relative / zoom     # kéo cảnh
            2:
                var pts := _touches.values()
                var d := pts[0].distance_to(pts[1])
                if _pinch_last > 0.0:
                    _zoom_target = clampf(_zoom_target * _pinch_last / d, zoom_min, zoom_max)
                _pinch_last = d

func _process(delta: float) -> void:
    # 1) zoom mượt: nội suy mũ (không phụ thuộc framerate)
    var k := 1.0 - exp(-10.0 * delta)
    zoom = zoom.lerp(Vector2.ONE * _zoom_target, k)
    # 2) follow có damping
    if not free_look and follow_target:
        global_position = global_position.lerp(follow_target.global_position, 1.0 - exp(-6.0 * delta))
    # 3) pixel snap theo pixel ẢO của SubViewport (chống rung viền sprite)
    global_position = (global_position * _px_scale()).round() / _px_scale()

func recenter() -> void:            # nút ⌂ / double-tap
    free_look = false
    if follow_target: global_position = follow_target.global_position
```

Chống nhòe/rung — 4 lớp phòng vệ (chi tiết nguyên lý ở §4.3):

1. Render world trong `SubViewport` **640×360**, filter Nearest, scale **nguyên số** lên màn hình.
2. `snap_2d_transforms_to_pixel = true` (Project Settings → Rendering → 2D → Snap).
3. Camera position làm tròn về **pixel ảo** mỗi khung (như `recenter`/_process ở trên).
4. Zoom kết thúc → **eased snap** về bội số nguyên gần nhất (2.0×, 3.0×…) nếu chênh < 8% — sprite
   không bao giờ bị interpolate "nửa pixel".

### 4.3. Nguyên lý pixel-perfect (vì sao 4 lớp trên)

- Pixel art bị nhòe khi **tỷ lệ scale không nguyên**: bộ lọc (kể cả Nearest) phải "bịa" thêm pixel
  → viền gợn sóng khi camera trượt. Khóa scale về **bội số nguyên** (2×, 3×…) triệt tiêu vấn đề.
- Khi zoom **không nguyên** (0.5–4× tự do): chấp nhận blur nhẹ trong lúc pinch (cảm giác "mượt"),
  rồi snap về nguyên khi ngón tay nhấc — người chơi luôn thấy ảnh nét khi đứng yên.
- `SubViewport` 640×360 cũng là **ngân sách render**: GPU mobile vẽ 230k pixel thay vì 2M pixel
  (1080p) → nhàn cho lighting + particles (xem [Phần 5](05-performance-android.md)).

### 4.4. Chiều sâu cho camera tự do

- Khi zoom out xa: tự **giảm particle** (đốm linh khí, lá) còn 50%, tăng strength sương mù — vừa
  che LOD thô vừa tạo cảm giác "nhìn từ mây".
- Khi zoom in gần (≥ 2×): bật nhẹ tilt-shift band (tier Cao) — cảm giác "thu nhỏ kỳ ảo".
- Camera **không xoay** (giữ trục) — xoay 2D pixel art trên mobile là nguồn nhòe vô tận. Nếu cần
  "xoay" cho các cảnh cinematic: xoay cả SubViewport ở góc bội số 90°.

---

## 5. Streaming & tiến trình người chơi

- **Vùng sương mù (fog of war) nhẹ**: đã đến = giữ sáng trên minimap; chưa đến = ẩn POI. Không che
  world (game ngắm cảnh là chính).
- **Điểm dịch chuyển**: truyền tống qua cổng/bí cảnh = fade 0.4 s + nạp trước chunk đích
  (`ResourceLoader.load_threaded_request` trước khi fade xong) → không giật.
- **Save liên quan thế giới** (xem [Phần 4](04-gameplay-data-driven.md)): mỗi chunk dirty có state
  (rừng đã đốn, rương đã mở, quái đã giết) lưu vào save theo khóa `chunk:x,y` — không lưu node.

---

## 6. Hành động kế tiếp

1. Dựng prototype ChunkManager + 4 chunk × 4 chunk quanh làng Vân Khê, đo frame khi chạy xuyên
   vùng (mục tiêu: **0 frame > 33 ms** do streaming).
2. Viết `FreeCamera2D` (§4.2) + test 3 cử chỉ (vuốt/chụm/double-tap) trên 2 máy Android thật.
3. Chốt SubViewport 640×360 + 4 lớp snap (§4.3) bằng "bài test đường chéo": sprite 1px đen trắng
   chéo qua lại, zoom 0.5–4× — mắt thấy gợn = chưa đạt.
4. Vẽ 2 region đầu (Sơn Môn, Linh Điền) theo chuẩn [Phần 1](01-art-lighting.md) §5–6.
