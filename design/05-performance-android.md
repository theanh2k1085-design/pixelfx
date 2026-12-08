# Phần 5 — Hiệu năng trên Android: ngân sách, phân hạng thiết bị, profiling *(phần suy luận)*

> Chương này được suy luận từ yêu cầu "tối ưu cho phần cứng Android từ tầm trung đến thấp/cũ".
> Nếu bạn có ý định khác cho Phần 5, báo lại để viết lại.

Mục tiêu: biến "chạy mượt trên máy yếu" thành **con số đo được**, không phải cảm tính.

---

## 1. Mục tiêu & phân hạng thiết bị

| Tier | Đại diện | RAM | Mục tiêu | Chính sách chất lượng |
|---|---|---|---|---|
| **Cao** | Snapdragon 8xx, Dimensity 9xxx, iPhone cấp tương đương | ≥ 6 GB | **60 fps** | Đầy đủ: shadow 3 đèn, tilt-shift, hạt dày, normal map |
| **Trung** (thiết kế chính) | Snapdragon 6xx/7xx, Mali-G7x, Dimensity 7xx | 4 GB | **60 fps** | Normal map + 4–6 đèn, hạt vừa, hậu kỳ trung |
| **Thấp** | Snapdragon 4xx, Mali-G5x, máy 2018–2020 | 2–3 GB | **30 fps ổn định** (không tụt dưới 25) | CanvasModulate + ≤2 đèn, hạt tối thiểu, không blur |
| **Rất thấp** (best-effort) | 2 GB, 720p, Android 8 | 2 GB | 25–30 fps | Giống Thấp + giảm xa nhìn, tắt weather dày |

- **Framerate không tụt quan trọng hơn framerate cao**: ưu tiên giữ 30 ổn định hơn 60 chập chờn.
- Tự động chọn tier bằng **benchmark scene 10 giây** khi chạy lần đầu (đo fps + GPU model),
  người chơi vẫn chỉnh tay được trong Cài đặt.

---

## 2. Ngân sách khung hình (mục tiêu 16,6 ms @ 60 fps)

| Hạng mục | Ngân sách | Ghi chú |
|---|---|---|
| Render (GPU) | ≤ 10 ms | SubViewport 640×360 giúp GPU nhàn (Phần 3) |
| Game logic (CPU) | ≤ 3 ms | Entity LOD (Phần 3 §2.4) |
| Physics | ≤ 1.5 ms | Giảm `physics_ticks_per_second` 60→30 ở tier Thấp cho entity xa |
| Particle | ≤ 1.5 ms | Tổng hạt sống: 300 / 150 / 80 theo tier |
| UI + hậu kỳ | ≤ 1 ms | UI CanvasLayer riêng, không repaint khi ẩn |

**Draw call**: ≤ 250 (Trung), ≤ 150 (Thấp). Quy tắc: atlas mọi thứ; MultiMesh cho cỏ; 1 node
`Sprite2D`/`AnimatedSprite2D` trên 1 sprite sheet; tránh `Node2D` lồng > 4 cấp cho entity thường.

**Overdraw** (kẻ thù mobile): lớp phủ fullscreen (sương, vignette, weather) tối đa **2 lớp**
đồng thời; particle additive nhỏ nhưng dày = overdraw — thà ít hạt to hơn nhiều hạt mờ.

---

## 3. Kỹ thuật cụ thể theo hạng mục

### 3.1. Texture & asset

- Atlas ≤ 2048×2048 (máy yếu: 1024×1024/region) — tránh "mega atlas" 4096 (VRAM mảnh vụn).
- Filter **Nearest** cho pixel art (Project Settings) — vừa đúng thẩm mỹ vừa rẻ hơn bilinear.
- **Không mipmap** cho sprite 2D (pixel art scale nguyên số không cần; tiết kiệm 33% VRAM).
- Nén Android: ETC2/ASTC cho atlas lớn có gradient; PNG thuần cho sprite nét (nhỏ, không cần nén).
- Âm thanh: `.ogg` streaming cho nhạc nền; `.wav` ngắn cho SFX; ≤ 8 voice cùng lúc.

### 3.2. Ánh sáng

- 2D lighting là "mềm" trên mobile nhưng **đèn shadow là đắt nhất** — shadow chỉ cho 1–2 đèn hero
  và chỉ tier Trung+.
- `LightOccluder2D` chỉ gán cho tường/nhà lớn (≤ 20 occluder/chunk), không gán cho cây cỏ.
- Đèn nhấp nháy (lửa, đèn lồng): đổi `energy` qua shader/animation trên **1 node**, không tạo
  đèn mới.

### 3.3. Particle & weather

- Loại vĩnh viễn (sương, đốm linh khí): **CPUParticles2D** + lifetime ngắn + đệm hạt (không burst).
- Loại one-shot (nổ, đột phá, sấm): **GPUParticles2D** burst, tự hủy.
- Weather dày (mưa/tuyết): 1 emitter duy nhất, hạt hình line texture (không hạt tròn nhỏ xíu);
  tier Thấp: giảm 70% hạt + tăng kích thước — mắt vẫn thấy "mưa" mà GPU không khóc.

### 3.4. Streaming & bộ nhớ

- Chunk unload chủ động (Phần 3) + **pool entity** — tránh GC spike (hiện tượng "giật 1 khung").
- Ngân sách RAM: ≤ 700 MB tổng (tier Thấp); texture cache ≤ 256 MB.
- `ResourceLoader` có cache; không `load()` trong `_process`; không preload mọi content lúc boot
  (nạp theo gói: boot = 2 scene đầu + content JSON).

### 3.5. Pin & nhiệt

- Tùy chọn **"Chặn 30 fps"** (mặc định ở tier Thấp) — giảm nhiệt & pin ~40% so với 60 fps.
- Giảm tần suất update khi game pause/minimize (`NOTIFICATION_APPLICATION_PAUSED` → dừng sim).
- Không rung (vibration) liên tục; GPS/không dùng.

---

## 4. Hệ thống chất lượng (QualitySettings)

```gdscript
extends Node
# quality.gd — autoload "Quality"

enum Tier { LOW, MID, HIGH }
var tier := Tier.MID

func apply() -> void:
    match tier:
        Tier.LOW:
            RenderingServer.directional_shadow_atlas_set_size(0, false)
            get_tree().call_group("particles", "set_amount_ratio", 0.35)
            get_tree().call_group("lights", "set_shadow_enabled", false)
            Engine.max_fps = 30
        Tier.MID:
            get_tree().call_group("particles", "set_amount_ratio", 0.7)
            get_tree().call_group("hero_lights", "set_shadow_enabled", true)
            Engine.max_fps = 60
        Tier.HIGH:
            get_tree().call_group("particles", "set_amount_ratio", 1.0)
            get_tree().call_group("hero_lights", "set_shadow_enabled", true)
            Engine.max_fps = 60
```

Cài đặt người chơi (Menu): Chất lượng (Thấp/Tự động/Cao) · FPS (30/60) · Độ phân giải render
(75%/100%) · Hậu kỳ (Tắt/Mở) · Thời tiết dày (Tắt/Mở). Mọi thay đổi áp dụng **ngay**, không cần
khởi động lại.

---

## 5. Profiling & QA hiệu năng

| Công cụ | Dùng khi nào |
|---|---|
| Godot Editor Profiler / Visual Profiler | Xác định CPU vs GPU bound trong editor |
| `adb shell dumpsys gfxinfo <package>` | Đọc frame time thực trên máy Android |
| Android GPU Inspector (AGI) | GPU-bound, overdraw, bandwidth |
| Dev HUD (debug overlay) | fps, draw call, số hạt, số node, RAM — bật bằng 3 ngón chạm |
| Màn hình benchmark chuẩn | Scene "postcard" + scene "đông hạt + 3 đèn" — chạy trước mỗi release |

**Checklist trước mỗi milestone** (chạy trên 3 máy thật: 1 mỗi tier):
1. Chạy bộ benchmark, ghi fps trung/bậc 1% low vào bảng.
2. Chạy 10 phút liên tục (nhiệt): fps sau 10 phút ≥ 90% fps đầu.
3. Đi xuyên 8 chunk bằng ngựa/ngự kiếm: **0 lần giật > 50 ms**.
4. Mở/đóng Character Sheet 20 lần: không rò RAM (> 20 MB tăng là fail).
5. Vừa sạc vừa chơi (worst case nhiệt) 5 phút.

---

## 6. Rủi ro hiệu năng thường gặp (và cách ngừa)

| Rủi ro | Dấu hiệu | Ngừa |
|---|---|---|
| Overdraw từ overlay | GPU bound, fps tụt khi trời mưa | ≤ 2 lớp fullscreen; weather = line texture |
| Đèn shadow tràn lan | Draw call + shadow pass tăng vọt | Shadow whitelist "hero lights" |
| GC spike | Khung > 50 ms ngẫu nhiên khi chiến đấu | Pool entity, không spawn/queue_free trong combat |
| Atlas fragmentation | VRAM > dự kiến | Atlas theo vùng 1024, gom sheet khi export |
| Shader fullscreen "tiện tay" | Nhiệt & pin | Mỗi pass hậu kỳ phải qua tier check (§4) |

---

## 7. Hành động kế tiếp

1. Dựng scene benchmark 2 cái (postcard + stress) + Dev HUD — **trước khi** làm thêm nội dung.
2. Chạy benchmark trên 3 máy thật, chốt tier mặc định & số liệu cơ sở (baseline) vào bảng tính.
3. Đặt CI smoke: build APK → chạy headless scene benchmark 30 s → log fps (fail nếu < ngưỡng).
