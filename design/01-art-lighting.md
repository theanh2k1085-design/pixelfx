# Phần 1 — Thẩm mỹ hình ảnh, ánh sáng & tài liệu tham khảo (tối ưu Godot 4 Android)

Mục tiêu của chương: chốt **bản sắc hình ảnh** của game ("Tu Tiên HD-2D"), giải mã ba tham chiếu
lớn, chỉ đích danh kỹ thuật Godot 4 khả dụng trên Android, và đặt ra một **vertical slice** đầu tiên
có thể kiểm chứng được bằng mắt.

---

## 1. Tuyên ngôn phong cách: "Sơn Thủy HD-2D"

> **Pixel art có kỷ luật + ánh sáng mềm mại + chiều sâu theo tầng + khí hậu sống động.**
> Nhìn một khung hình, người chơi phải thấy: *đây là tiên hiệp, đây là buổi chiều tà ở sơn môn,
> và có gió đang thổi qua hàng tre.*

Bốn từ khóa dẫn dắt mọi quyết định mỹ thuật:

| Từ khóa | Nghĩa cụ thể trong game |
|---|---|
| **Sơn thủy** | Cảnh rộng theo chiều ngang, núi–nước–mây thành 3–5 tầng parallax, bảng màu lam–lục–ấm theo giờ |
| **Thanh khí** (linh khí hữu hình) | Đốm sáng bay (motes), vòng sáng quanh linh mạch/đan điền, sương lam ở vùng linh khí đậm |
| **Ẩm thực tế** | Đèn lồng, lửa trại, đèn đan lò phát PointLight2D có normal map; phản xạ mặt nước/mặt sàn ướt tinh tế |
| **Nhịp sống** | Chi tiết tĩnh (kiến trúc, đá, biển báo) + chi tiết động (cây lay, lá rơi, chim, bướm, khói bếp) |

### Kỷ luật pixel (không thương lượng)

- **Scale nguyên số**: mọi sprite hiển thị ở bội số nguyên của pixel gốc; bật
  `rendering/textures/canvas_textures/default_texture_filter = Nearest`.
- **Pixel-perfect**: render ở độ phân giải ảo **640×360** trong `SubViewport`, scale lên màn hình
  thật bằng bội số nguyên (chi tiết ở [Phần 3](03-world-camera.md)).
- **Bảng màu hẹp**: mỗi *biome × mùa* một palette 24–32 màu; ánh sáng thời gian thực chỉ *đẩy hue*,
  không phá palette (dùng shader grade/LUT).
- **Không viền đen cứng** (theo Octopath): phân tách bằng giá trị sáng/tối và hue shifting; viền
  mềm 1px tối màu chỉ dùng cho UI/nhân vật cần đọc rõ trên nền sáng.
- **Tỷ lệ nhân vật**: toàn thân ≈ **2× chiều cao đầu** (chibi tu tiên), sprite cao **64 px**
  (≈ 2 ô 32×32) — xem [Phần 2](02-character-ui.md).

---

## 2. Giải mã ba tham chiếu

### 2.1. Bảng đối chiếu

| | **Octopath Traveler** (Square Enix) | **The Last Night** (Odd Tales) | **LONG GONE** (Hillfort Games / Outersloth) |
|---|---|---|---|
| Công nghệ | Unreal Engine 4, "HD-2D" | Unity, 2D-in-3D | Engine 3D, "lo-fi 3D pixel" |
| Cốt lõi thị giác | Sprite 2D đặt trong **thế giới 3D**: DOF mạnh, bloom, hạt bụi, tilt-shift | Pixel art + **ánh sáng neon thời gian thực**, không gian 3D có chiều sâu, phản xạ ướt | Thế giới 3D low-poly **nhìn như pixel art**; phố 2.5D, trong nhà chuyển sang 3D đầy đủ |
| Ánh sáng | Nguồn sáng sân khấu hóa (đèn dầu, khe sáng), hạt bay trong luồng sáng | Emissive neon + shadow thời gian thực, tương phản mạnh | Ánh sáng môi trường mềm, "môi trường là nhân vật chính" |
| Bài học rút ra | *Chiều sâu & DOF tạo cảm giác "đại cảnh" dù sprite phẳng* | *Ánh sáng là linh hồn; pixel art chỉ là lớp da* | *Chỉ cần 2.5D + ánh sáng tốt đã đủ "HD"; không bắt buộc 3D full* |
| Rủi ro khi học theo | DOF/bloom đắt đỏ trên GPU mobile | Ánh sáng thời gian thực + shadow tốn draw call | Đánh mất "pixel" nếu upscale 3D không kiểm soát |

- LONG GONE: [Steam page](https://store.steampowered.com/app/1977610/Long_Gone/) ·
  [trang chủ](https://www.longgonegame.com/) · dev diary trên YouTube của Hillfort Games —
  đáng học ở **cách sắp đặt cảnh kể chuyện** (mỗi sân, mỗi ngăn kéo là một mẩu truyện) và ở
  **tính kinh tế**: solo dev, 2.5D thay vì 3D full.
- The Last Night: tìm "The Last Night Odd Tales trailer" để xem cách neon, phản xạ ướt và
  bố cục ngang hoạt động — cảm giác "một thành phố thở" đến từ *nhấp nháy nhỏ*: bảng hiệu chớp,
  cửa sổ sáng, hơi nước.
- Octopath Traveler: tìm "Octopath Traveler HD-2D GDC" cho các talk/postmortem chính thức;
  quan trọng nhất là cách họ dùng **DOF + hạt + ánh sáng sân khấu** để sprite 2D "đứng" vào
  không gian 3D.

### 2.2. Cái gì học, cái gì không

**Học:**
1. Tầng sâu: xa–trung–gần rõ ràng, DOF/sương *chỉ* cho tầng xa.
2. Ánh sáng sân khấu: mỗi cảnh có 2–5 nguồn sáng "diễn viên" (đèn lồng, đan lò, khe núi, đốm linh
   khí), phần còn lại để CanvasModulate lo.
3. Chi tiết động mật độ thấp nhưng liên tục (lá, khói, chim) — *ít mà luôn*.
4. Kể chuyện bằng cảnh (environmental storytelling) như LONG GONE.

**Không học (ở giai đoạn này):**
1. DOF thật (depth texture trong 3D) → thay bằng blur nửa phân giải + sương theo tầng.
2. Shadow thời gian thực cho mọi đèn → chỉ 1–2 đèn "hero" bật shadow ở máy mạnh.
3. Đổi không gian 2D↔3D giữa phố và trong nhà như LONG GONE → vượt sức solo dev.

---

## 3. Stack hình ảnh trên Godot 4 (2D thuần, mobile-first)

### 3.1. Sơ đồ lớp cảnh (scene layering)

```
[CanvasLayer 5] Hậu kỳ        ColorRect + shader: grade/LUT theo giờ–mùa, vignette, grain nhẹ
[CanvasLayer 4] Thời tiết     mưa/tuyết/lá GPUParticles2D, sương cuộn, pollen (linh khí motes)
[CanvasLayer 3] Gameplay      TileMapLayer + Y-sort: nhân vật, cây, nhà, đá  ← PointLight2D + normal map
[CanvasLayer 2] Trung cảnh    đồi, rừng xa, thác — parallax 0.5–0.7, blur nhẹ + khử bão hòa
[CanvasLayer 1] Xa            núi, biển mây — parallax 0.2–0.4, sương đậm, blur nửa res
[CanvasLayer 0] Bầu trời      gradient TextureRect theo giờ (5 keyframe), mặt trời/trăng, mây lớn
```

Quy tắc: **mọi Node2D phát sáng nằm ở CanvasLayer 3**; các tầng 0–2 được "làm mờ dần" bằng shader
(depth haze) thay cho DOF thật.

### 3.2. Ánh sáng — bốn công cụ, dùng đúng việc

| Công cụ Godot 4 | Dùng cho | Lưu ý Android |
|---|---|---|
| `CanvasModulate` | Tông màu chung theo giờ (sáng→trưa→tà→đêm) | Gần như miễn phí — xương sống của time-of-day |
| `PointLight2D` + `texture_normal` (normal map) | Đèn lồng, lửa, đan lò, đốm linh khí; tạo mô-đun trên tường/gạch | Budget: ≤ 8 đèn đang hoạt động trên máy yếu; ≤ 3 đèn bật shadow (máy trung/cao) |
| `DirectionalLight2D` | Ánh nắng chiều xiên, ánh trăng | 1 cái/scene; đổi năng lượng & góc theo giờ |
| Shader `canvas_item` | Gió, nước, phát sáng (emission), grade màu | Fullscreen shader = 1 pass đắt; giữ shader cục bộ trên sprite |

**Shader gió (vertex, rất rẻ)** — áp cho cỏ/lá/cờ/treo:

```gdscript
shader_type canvas_item;
uniform float strength = 2.0;      // px
uniform float speed = 1.5;
uniform sampler2D mask;            // trắng ở ngọn, đen ở gốc

void vertex() {
    float sway = mask ? texture(mask, UV).r : UV.y;   // giữ gốc đứng yên
    VERTEX.x += sin(TIME * speed + VERTEX.x * 0.05) * strength * sway;
}
```

**Normal map cho sprite pixel art**: vẽ normal map đơn sắc 8-direction (đè sáng từ trên–trái),
lưu cùng atlas với hậu tố `_n`; gán vào `Sprite2D.texture_normal`. Hiệu ứng: tường gạch, mái ngói,
mặt đất đá "ăn" ánh sáng đèn lồng trông như HD-2D thật, với chi phí gần 0 trên mobile (2D lighting
là một nhánh của canvas renderer).

### 3.3. Chiều sâu & DOF giả lập (thay cho DOF 3D)

1. **Depth haze**: mỗi tầng parallax có `CanvasModulate` riêng + overlay gradient lam–trắng theo
   khoảng cách (giống aerial perspective trong hội họa sơn thủy).
2. **Blur nửa phân giải**: tầng xa render qua `SubViewport` 320×180 rồi upscale — mắt đọc là
   "out-of-focus" mà GPU chỉ tốn ¼ phép tính.
3. **Tilt-shift band**: shader hậu kỳ làm mờ nhẹ dải trên/dưới khung — cảm giác "thu nhỏ kỳ ảo"
   đúng chất Octopath; chỉ bật ở preset Cao.
4. **Hạt trong luồng sáng**: GPUParticles2D bụi/pollen bay qua "khe sáng" (vệt sáng xiên vẽ sẵn +
   hạt) — đây là "gia vị" rẻ nhất tạo chất điện ảnh.

### 3.4. Phản xạ tinh tế (không dùng planar reflection)

- **Mặt nước**: nhân bản layer cảnh gần bờ (`scale.y = -1`), shader sóng (đẩy UV theo sin) +
  alpha 0.25–0.4 + tint lam.
- **Sàn đá ướt sau mưa**: overlay sprite phản xạ mờ của đèn lồng, alpha theo "độ ẩm" (biến uniform).
- **Kim loại/pháp bảo**: dải sáng trắng 1px chạy dọc viền khi vật xoay (shader fresnel 2D giả).

### 3.5. Hậu kỳ mobile-safe (thứ tự ưu tiên cắt giảm)

| Chất lượng | Hậu kỳ |
|---|---|
| Cực thấp / Thấp | CanvasModulate + vignette (1 shader pass, không blur) |
| Trung | + grade LUT theo giờ–mùa, grain nhẹ |
| Cao | + tilt-shift band, blur nửa res cho tầng xa, hạt dày hơn |

Ngân sách chi tiết: [Phần 5](05-performance-android.md).

---

## 4. Thí nghiệm: "tái hiện The Last Night trên Godot 4"

Mục tiêu spike (timebox **5–7 ngày**, xem [Phần 7](07-research-roadmap.md)): chứng minh game có
được *cảm giác* The Last Night — sprite pixel nhân vật trong không gian có chiều sâu, ánh sáng neon
thời gian thực, mặt ướt phản chiếu — mà vẫn 60 fps trên máy tầm trung.

| Mức | Thiết lập | Tiêu chí đạt |
|---|---|---|
| **A. 2D thuần** | Parallax 3 tầng + PointLight2D + normal map + phản xạ gương giả | Nhìn là thấy "đêm neon ướt"; 60 fps trên máy yếu |
| **B. Hybrid** (khuyến nghị đích) | A + SubViewport blur tầng xa + hạt trong luồng sáng + shader emission cho biển hiệu | Người xem không phân biệt được với screenshot The Last Night ở cỡ thumbnail |
| **C. 3D billboard** | Node3D, sprite làm QuadMesh billboard, WorldEnvironment + glow + DOF thật | Chỉ làm nếu B chưa đủ và thiết bị mục tiêu chạy được ≥ 45 fps |

Kết thúc spike: quay 15 giây video so sánh side-by-side, ghi kết quả fps vào decision log. **Mức B
là đích của game**; mức C được đánh giá lại ở M2 (xem roadmap) — không mặc định theo.

---

## 5. Cảnh thị trấn thu nhỏ trải dài theo chiều ngang (vertical slice đầu tiên)

"Postcard scene": một dải cảnh **1280×360** (2 màn hình ảo), ấm áp/thư giãn, thay đổi theo mùa và
giờ — dùng để chốt pipeline mỹ thuật + ánh sáng + hiệu năng cùng lúc.

### 5.1. Bố cục

```
Trời/mây (đổi gradient theo giờ)
────────────────────────────────────────────────────────
   Chùa trên đồi ▸            ▸ Tháp chuông          ▸ Cổng làng
 ▂▃▅▂   rừng tre    nhà sàn   ruộng bậc thang   hồ   đường đất S-curve
[........... đường làng uốn chữ S ............]  →  bến nước
────────────────────────────────────────────────────────
  Đèn lồng ●        ●         ●        đốm linh khí ✦ bay
```

- **3–5 điểm neo thị giác** (chùa, tháp chuông, cổng làng, cây đa, bến nước) — mắt đi theo đường S.
- Mỗi neo có **1 nguồn sáng "diễn viên"** (đèn lồng, lửa bếp, đèn đan lò) với normal map riêng.
- Chi tiết tĩnh: mái ngói, hàng rào đá, chuông gió, thuyền nan, cối giã gạo.
- Chi tiết động (liên tục, mật độ thấp): khói bếp (3 ống), gà mổ thóc, bướm bay quanh luống rau,
  2 con chim bay vòng, lá tre rơi, cờ phướn đu theo shader gió, sóng lăn tinh tế trên hồ.

### 5.2. Bảng màu theo mùa (mỗi mùa 1 palette 28–32 màu)

| Mùa | Tông chủ đạo | Nét đặc trưng |
|---|---|---|
| Xuân | Lục non + phấn hoa + lam sương | Hoa đào bay, mưa xuân nhẹ, ruộng ngậm nước |
| Hạ | Lục đậm + lam ngọc + nắng vàng gắt | Ve (âm), đốm nắng trên đường, bóng cây đậm |
| Thu | Cam–hổ phách + lam chiều + nâu đỏ | Lá rơi dày, ruộng chín vàng, sương chiều sớm |
| Đông | Lam xám + trắng + điểm đèn ấm | Tuyết, hơi thở, đèn lồng sáng sớm hơn |

### 5.3. Bảng màu theo giờ (5 keyframe, nội suy mượt)

`rạng đông → sáng sớm → trưa → chiều tà → đêm` — mỗi keyframe = 1 LUT (ma trận grade nhỏ 16×1×3
hoặc bảng gradient), `TimeOfDay` autoload nội suy giữa các keyframe (xem snippet trong
[Phần 4](04-gameplay-data-driven.md)). Quy tắc: **hue dịch ≤ 20°** so với palette gốc để pixel art
không "vỡ màu".

---

## 6. Tiêu chuẩn cảnh & chi tiết sống

| Loại | Chuẩn |
|---|---|
| Tile | 32×32 px, atlas ≤ 2048×2048 (máy yếu: 2 atlas/region), autotile 47-quad hoặc terrain set |
| Kiến trúc | Module 32 px (trụ, tường, mái); cao 3–8 tile; lối vào sáng hơn nền 2 bậc giá trị |
| Cây/cỏ | Cây: 2–4 frame gió (shader thay cho frame); cỏ: `MultiMeshInstance2D` + shader gió |
| Hiệu ứng khí | Sương cuộn (texture noise trượt), đốm linh khí (particle additive, ≤ 40 hạt/khung) |
| Động vật | Chim/bướm/gà: 4–6 frame, di chuyển theo đường cong đơn giản, despawn khi ra khỏi 48 tile |
| Thời tiết | Mưa (dày/thưa), tuyết, gió lớn, sương mù — mỗi loại 1 preset particle + 1 biến grade |

**Mật độ quy tắc:** trên 1 màn hình 640×360 có tối đa **2 chi tiết động "chính"** (khói, nước) và
**3–5 chi tiết động "phụ"** (lá, chim, bướm) — nhiều hơn sẽ thành "chợ", không còn "tiên".

---

## 7. Pipeline mỹ thuật (solo dev, quan trọng ngang thiết kế)

1. **Phần mềm**: Aseprite (trả phí, chuẩn ngành) hoặc Pixelorama/Krita (miễn phí). Lưới 32 px.
2. **Thứ tự vẽ**: palette trước → tile nền → kiến trúc → cây cỏ → sprite nhân vật → normal map →
   VFX. Không vẽ VFX trước khi palette chốt.
3. **Normal map**: quy ước ánh sáng chuẩn **trên–trái 45°**; bảng màu normal 3–4 bậc xám lam.
4. **Kiểm tra**: mọi asset phải qua "bài test 3 cự ly" — nhìn ở 100% (pixel), ở zoom out 0.5×
   (silhouette), và ở screenshot đóng khung (bố cục).
5. **VFX lấy từ repo pixelfx này** (xem §8) — không vẽ tay VFX trừ khi pixelfx không có.

---

## 8. VFX từ pixelfx (studio VFX của dự án)

Repo này export sprite sheet PNG + JSON metadata cho mọi engine:

```bash
node tools/render.mjs arcane/magic-circle-cast --sheet   # → PNG atlas + JSON frame data
node tools/render.mjs arcane --sheet                     # cả category
```

Ánh xạ trực tiếp sang game tu tiên (import vào Godot làm `SpriteFrames`):

| Ý nghĩa game | Effect pixelfx | Ghi chú |
|---|---|---|
| Vòng trận pháp / đột phá | `arcane/rune-circle`, `arcane/magic-circle-cast` | Đặt dưới chân khi ngồi thiền |
| Tụ linh / niệm chú | `arcane/spell-charge`, `arcane/mana-burst` | Sáng xanh–bạch tùy linh căn |
| Dịch chuyển / bí cảnh | `arcane/portal`, `arcane/blink-in`, `spawn/*` | Cổng bí cảnh |
| Ngự kiếm / kiếm khí | `moves/sword-combo`, `melee/*`, `arcane/arcane-beam` | Kiếm đạo nam chính |
| Lôi kiếp / thuật lôi | `lightning/*`, `moves/lightning-call` | Cảnh độ kiếp |
| Linh thảo / độc / mộc | `nature/*`, `fire/spirit-flame` | Nữ chính (đan đạo) |
| Đan lò | `fire/campfire`, `fire/flame-pillar`, `explosions/small-explosion` | Nổ lò = fail state vui |
| Khí hậu | `weather/*` | Mưa, tuyết, aurora cho linh mạch |
| UI tu vi | `ui/*` | Level-up, numbers, toasts |
| Nhặt nhặt | `pickups/*` | Linh thạch, đan dược |

**Quy trình**: chọn palette tu tiên (lam–bạch–vàng ngọc, hoặc ngũ hành) bằng `--opts
'{"palette":[...]}'` → render `--sheet` → drop vào `assets/vfx/<tên>/` của dự án game → đổi
blend mode sang `additive` cho loại "khí". Các effect nhân vật (moves) đã "diễn" đủ 4 pha
wind-up → hit → freeze → recovery — dùng trực tiếp làm hoạt ảnh chiến đấu.

---

## 9. Ràng buộc hiệu năng (trích, chi tiết ở [Phần 5](05-performance-android.md))

- ≤ **250 draw call/khung** (máy yếu ≤ 150), ≤ **6 texture unit hoạt động**.
- PointLight2D: 8 / 4 / 2 theo tier Thấp–Trung–Cao; shadow chỉ ở tier Trung+.
- Fullscreen shader (hậu kỳ): 1 pass ở 640×360 — luôn rẻ hơn 1 DOF 3D.
- Particle: ≤ 300 hạt sống cùng lúc (máy yếu ≤ 120); CPU particle cho hiệu ứng vĩnh viễn,
  GPU particle cho one-shot.

---

## 10. Tài liệu & nguồn tham khảo

**Game:**
- Octopath Traveler — Steam/Nintendo; tìm "Octopath Traveler HD-2D GDC" (talk/postmortem).
- The Last Night — Odd Tales; trailer & dev blog (tìm "The Last Night Odd Tales").
- LONG GONE — [Steam](https://store.steampowered.com/app/1977610/Long_Gone/) ·
  [longgonegame.com](https://www.longgonegame.com/) · dev diary YouTube (Hillfort Games).
- Tham chiếu phụ cho "thế giới sống theo mùa": Stardew Valley (nhịp mùa), Eastward (đô thị pixel
  chi tiết, ánh sáng ấm), Sea of Stars (HD-2D 2.5D hiện đại).

**Kỹ thuật Godot 4:**
- Docs chính thức: *CanvasItem shaders*, *2D lights and shadows*, *Using tilemaps* (TileMapLayer),
  *2D parallax*, *GPUParticles2D* — https://docs.godotengine.org
- https://godotshaders.com — thư viện shader canvas_item (gió, nước, dissolve, outline).
- GDQuest & KidsCanCode — tutorial 2D lighting / pixel-perfect viewport.
- Phương pháp "pixel VFX bằng code" của Hugo Duprez (Sprite Fusion) — nền tảng của repo pixelfx này.

**Pixel art:**
- Lospec (palette library + tutorials), PixelLogic (ebook), *Aseprite* docs cho pipeline atlas.

---

## 11. Hành động kế tiếp

1. Chốt palette 4 mùa × 5 giờ (bảng màu trong Aseprite) — **ưu tiên 1**, mọi thứ khác phụ thuộc.
2. Dựng "postcard scene" 1280×360 ở mức A (§4) trong 3 ngày, test trên 1 máy Android yếu thật.
3. Chạy spike "The Last Night" mức B trong 5–7 ngày, quay video so sánh, ghi decision log.
4. Render 10 effect pixelfx đầu tiên (rune-circle, portal, spirit-flame, sword-combo, lightning-call,
   weather/rain, ui/level-up, pickups gem) bằng `--sheet` và import thử vào Godot.
