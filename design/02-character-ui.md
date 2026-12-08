# Phần 2 — Thiết kế nhân vật nam & nữ + Bản thông tin nhân vật (UI cảm ứng Android)

Mục tiêu: hai nhân vật có **bản sắc tu tiên rõ nét**, hoán vai được trong thế giới mở, và một
**bảng thông tin** gọn – đẹp – dễ chạm trên màn hình cảm ứng, không nhồi số liệu.

---

## 1. Bộ đôi nhân vật

### 1.1. Nam chính — **Lôi Kiếm / Kiếm đạo** (thiên kiên định, ngoại công, ngự kiếm)

| Hạng mục | Thiết kế |
|---|---|
| Tên / Đạo hiệu | Ví dụ: **Lâm Vấn Kiếm** · đạo hiệu *"Trảm Phong"* |
| Sắc thái | Kiếm tu thuần túy: một thanh bản mệnh phi kiếm, cương trực, ít nói |
| Hệ | **Kim + Phong** (dị linh căn: **Lôi**) — sát thương cao, tốc độ ngự kiếm nhanh |
| Vũ khí bản mệnh | Phi kiếm "Thanh Phong" — có thể ngự (bay) và triệu hồi |
| Cách chiến đấu | Kiếm khí cận–trung (chém xa bằng kiếm khí), tuyệt kỹ **Lôi Kiếm Quyết** |
| Chỉ số thiên phú | Khí huyết/Thể phách cao, Tốc độ cao, Thần thức trung bình |
| VFX gắn | `moves/sword-combo`, `arcane/arcane-beam`, `lightning/*` (pixelfx) |

### 1.2. Nữ chính — **Linh Thảo / Đan đạo** (thiên nhu hòa, thuật pháp, thân pháp)

| Hạng mục | Thiết kế |
|---|---|
| Tên / Đạo hiệu | Ví dụ: **Tô Linh Chi** · đạo hiệu *"Mộc Tâm"* |
| Sắc thái | Đan sư + thuật sư: chữa trị, độc/thuật mộc, thân pháp thoắt ẩn thoắt hiện |
| Hệ | **Thủy + Mộc** (dị linh căn: **Ngọc khí** — linh khí ngưng tụ thành cánh hoa/ngọc) |
| Vũ khí bản mệnh | Đan lô mini "Thanh Tâm Lô" + quạt ngọc; linh sủng bướm |
| Cách chiến đấu | Trung–xa (độc, dây mộc, thuật thủy), buff/hồi phục, **Thân Pháp Hoa Vũ** |
| Chỉ số thiên phú | Thần thức cao, Linh lực lớn, Khí huyết thấp hơn nam |
| VFX gắn | `nature/*`, `fire/spirit-flame`, `holy/*`, `arcane/mana-burst` (pixelfx) |

### 1.3. Cơ chế vai (đối với gameplay & UI)

- **Vai chính** (leader): điều khiển trực tiếp, camera mặc định bám theo.
- **Đổi vai**: nút hoán đổi trên HUD (không cần vào menu) — chuyển "vai chính" trong 0.3 s kèm
  hiệu ứng `arcane/blink-out` → `blink-in`.
- **Đồng hành**: nhân vật còn lại đi theo AI đơn giản (bám 1–2 ô, tự đánh khi giao tranh, tự nhặt
  linh thảo). Không cần pathfinding phức tạp giai đoạn đầu — teleport mượt khi cách > 8 ô.
- Cả hai **dùng chung hệ thống chỉ số**, khác ở: linh căn, công pháp, pháp bảo, thiên phú hệ
  (xem [Phần 4](04-gameplay-data-driven.md)).

---

## 2. Tiêu chuẩn sprite (áp dụng cho cả NPC sau này)

| Thông số | Chuẩn |
|---|---|
| Tỷ lệ | **Toàn thân ≈ 2× chiều cao đầu** (đầu ~28–32 px trên sprite 64 px) |
| Khung sprite | 64×64 px (chừa chỗ cho tóc/kiếm/hiệu ứng), pivot giữa chân |
| Frame ban đầu | **Tĩnh 1 frame + idle 2–4 frame** (chưa cần animation đi/chạy ở bước này) |
| Hướng | 4 hướng (trước/sau/trái/phải); mirror ngang cho phải |
| Normal map | 1 bản `_n` cho mỗi frame — ăn đèn lồng/đêm (điểm nhấn HD-2D) |
| Trang phục | Nam: lam–trắng kiếm phục, áo choàng ngắn; Nữ: lục–trắng yếm + áo tứ thân cách điệu, dải lụa |
| Cấp detail | Mắt 2 px, miệng 1 px; chi tiết "kể chuyện" đặt ở thắt lưng (bội kiếm / hồ lô đan dược) |

> **Lưu ý thiết kế**: với tỷ lệ 2 đầu, cảm xúc và bản sắc đến từ **silhouette + màu + phụ kiện**
> (kiếm sau lưng vs đan lô bên hông), không đến từ nét mặt. Đây là chủ ý — giống LONG GONE, bối
> cảnh và tạo hình kể chuyện nhiều hơn biểu cảm.

---

## 3. Bản thông tin nhân vật (Character Sheet) — UI cảm ứng

### 3.1. Nguyên tắc thiết kế

1. **3 tab, không hơn**: `Cơ bản` · `Tu luyện` · `Trang bị & Nhân quả`. Mọi số liệu phải thuộc 1
   trong 3 tab; nếu không → cắt khỏi game hoặc dời sang màn hình chuyên biệt (ví dụ sổ đan phương).
2. **Mục tiêu chạm ≥ 48×48 dp**; khoảng cách giữa các mục ≥ 8 dp; không có ô chỉ đọc mà vẫn "như nút".
3. **Số liệu có cảm xúc**: "Tu vi: Trúc Cơ tầng 3 · 62%" + thanh tiến độ; đừng "exp: 6214/10000"
   kiểu spreadsheet. Số chi tiết nằm sau chạm giữ (long-press) hoặc dấu ⓘ.
4. **Tỷ lệ màn hình**: thiết kế gốc **960×540 dp**, dùng anchor + `AspectRatioContainer`, hỗ trợ
   16:9 → 20:9 (cắt 2 bên) và 4:3 máy tính bảng (giãn padding). Ưu tiên **landscape**; portrait
   hiển thị lời khuyên xoay máy.
5. Pixel UI nhưng **text vẫn đọc được**: dùng font pixel ở cỡ ≥ 16 px logic (scale nguyên số),
   font sans (Roboto/Inter) cho số liệu phụ khi cỡ nhỏ.

### 3.2. Wireframe (landscape, tab `Cơ bản`)

```
┌────────────────────────────────────────────────────────────────────┐
│  [≡]  THÔNG TIN NHÂN VẬT                        [đổi vai ⇄] [✕]   │
├──────────────────────────────┬─────────────────────────────────────┤
│   ┌────────┐                 │  TÊN / ĐẠO HIỆU                    │
│   │        │  Lâm Vấn Kiếm   │  Lâm Vấn Kiếm · "Trảm Phong"       │
│   │ sprite │  Trảm Phong      │─────────────────────────────────────│
│   │ 64×64  │  ♂ Nam · Tán tu  │  CẢNH GIỚI   Trúc Cơ tầng 3        │
│   │ (+đổi  │  21 tuổi         │  ████████████░░░░ 62% tu vi         │
│   │  hướng)│                  │  Thọ nguyên: 180 / 240 năm          │
│   └────────┘                  │  Căn cơ: Thượng phẩm (Kim)          │
│   [Nam][Nữ] chọn vai chính   │─────────────────────────────────────│
│                               │  TÔNG MÔN   Vân Kiếm Tông · Nội môn│
│                               │  DANH VỌNG  +320 · Thiện ác: Chính │
├──────────────────────────────┴─────────────────────────────────────┤
│  [ ① Cơ bản ]  [ ② Tu luyện ]  [ ③ Trang bị & Nhân quả ]          │
└────────────────────────────────────────────────────────────────────┘
```

### 3.3. Wireframe tab `Tu luyện` (nhóm đúng chất tu tiên)

```
├──────────────────────────────┬─────────────────────────────────────┤
│  LINH CĂN                    │  CÔNG PHÁP ĐANG TU                  │
│  ▣ Kim (chính) ▣ Phong       │  Lôi Vân Tam Thức · Tầng 2/9        │
│  ▢ Mộc ▢ Thủy ▢ Hỏa ▢ Thổ   │  [xem chi tiết →]                   │
│  ✦ Dị: Lôi (tỉ lệ 3%)       │─────────────────────────────────────│
│──────────────────────────────│  THỂ CHẤT & TINH THẦN               │
│  LINH LỰC                    │  Thần thức   ████████░░  780/1000   │
│  ██████████░░ 1240/1600      │  Khí huyết   ██████░░░░  520/600    │
│  Hồi: +12/phút (linh khí)    │  Thể phách   ████████░░  780/1000   │
│──────────────────────────────│  Tốc độ ngự kiếm  ████████░░  8.2   │
│  TỐC ĐỘ DI CHUYỂN            │  Tốc độ di chuyển  ██████░░░░  6.5   │
│  ███ 1.0× (trong thôn)       │                                     │
└──────────────────────────────┴─────────────────────────────────────┘
```

### 3.4. Wireframe tab `Trang bị & Nhân quả`

```
├──────────────────────────────┬─────────────────────────────────────┤
│  BẢN MỆNH PHÁP BẢO           │  TÚI NHẪN CẤT GIỮ (grid 4×3)       │
│  ┌────┐ Thanh Phong (Kiếm)   │  [Đan][Đan][Thạch][Thảo]           │
│  │icon│ +3 · linh tính 40%    │  [ ][ ][ ][ ]  …                   │
│  └────┘ [triệu hồi] [ôn dưỡng]│  Đan dược: Tụ Khí Đan ×12         │
│  PHÁP BẢO ĐANG DÙNG          │  Linh thạch: Hạ phẩm ×340          │
│  [ Hộ Tâm Kính ] [ Phù Tốc ] │  [mở túi đầy đủ →]                 │
│──────────────────────────────│─────────────────────────────────────│
│  NHÂN QUẢ                    │  GHI CHÚ ĐẠO                       │
│  Danh vọng ████░ +320        │  "Trảm yêu xà ở Huyền Cốc,          │
│  Thiện–Ác  ◀──●──▶  Chính    │   không hại phàm nhân."             │
│  Nhân quả  ●○○○○  Nhẹ        │  [sổ nhân quả đầy đủ →]            │
└──────────────────────────────┴─────────────────────────────────────┘
```

> Ba chỉ số **Danh vọng / Thiện–Ác / Nhân quả** = 3 thanh ngang, không phải 3 chục biến ẩn.
> Chi tiết công thức nằm ở [Phần 4](04-gameplay-data-driven.md).

---

## 4. Kỹ thuật triển khai trong Godot 4

### 4.1. Cấu trúc scene UI

```
CharacterSheet (Control, full-rect)
├── Dim (ColorRect, bắt chuột chặn world input)
├── Panel (NinePatchRect / PanelContainer — theme "ngọc bích")
│   ├── Header (tên, nút đổi vai, đóng — nút ≥ 48 dp)
│   ├── Body (HBoxContainer)
│   │   ├── PortraitBox (Aspect: sprite 3D-less, xoay hướng, viền sáng theo hệ)
│   │   └── Stats (TabContainer, 3 tab)
│   └── TabBar tùy biến (icon + nhãn, không tab text mặc định)
└── MarginContainer (safe area: notch, viền cong)
```

- **Theme 1 nguồn**: `theme/ui_theme.tres` — StyleBoxFlat bo góc 8 dp (mềm, không "vuông pixel"
  cứng), viền 2 dp màu ngọc, panel nền lam–đen trong suốt 92%; font pixel + fallback sans.
- **Thanh chỉ số**: `TextureProgressBar` 9-slice (nội dung pixel art, viền pixel), đổi màu theo
  nhóm (linh lực = lam ngọc, khí huyết = đỏ son, thần thức = tím).
- **Hiệu ứng mở**: panel trượt lên + fade 0.15 s; đổi tab = fade chéo 0.1 s. Không animation dài.
- **Safe area**: `DisplayServer.get_display_safe_area()` → padding cho MarginContainer.

### 4.2. Dữ liệu hiển thị = dữ liệu game (single source of truth)

UI **không bao giờ tự tính** chỉ số — chỉ đọc từ `GameState.active_character` (Resource
`CharacterData`, xem [Phần 4](04-gameplay-data-driven.md)). Quy tắc:

```gdscript
# stats_panel.gd — hiển thị thuần, không logic
func bind(c: CharacterData) -> void:
    name_label.text = "%s · \"%s\"" % [c.display_name, c.dao_hieu]
    realm_label.text = c.realm.get_stage_label()          # "Trúc Cơ tầng 3"
    realm_bar.value = c.realm.progress                    # 0..100
    linh_luc_bar.max_value = c.stats.linh_luc_max
    linh_luc_bar.value = c.stats.linh_luc
```

→ Thêm chỉ số mới = thêm field vào `CharacterData` + 1 dòng bind. Không có số liệu "UI tự bịa".

### 4.3. Đa tỷ lệ màn hình (adaptive)

| Vấn đề | Giải pháp |
|---|---|
| 16:9 / 18:9 / 20:9 / 4:3 | `Aspect: expand`, panel căn giữa theo anchor, khoảng trống hai bên = trang trí (mây, hoa rơi nhẹ) — biến "chỗ thừa" thành thẩm mỹ |
| Màn hình nhỏ (720p) | scale theme 0.9×, rút gọn nhãn ("Linh lực" → icon + số) |
| Màn hình lớn / tablet | scale 1.1×, hiện thêm lore mỗi tab |
| Mật độ điểm ảnh | stretch `canvas_items`, `scale_mode = fractional` cho UI (text mượt), world giữ `viewport` pixel-perfect — **UI và world dùng 2 stretch khác nhau** (UI đặt ở SubViewport riêng hoặc CanvasLayer với transform riêng) |
| Ngón tay cái che | Panel số liệu đặt **phải trên**; nút đóng góc trên–trái (đối diện tay cầm) |

---

## 5. HUD tối giản (bên ngoài bảng thông tin)

- **Góc trái–dưới**: avatar 2 nhân vật (chip tròn 48 dp) + thanh sinh lực/linh lực mỏng; chạm
  avatar = mở Character Sheet đúng tab `Cơ bản`; nút ⇄ giữa 2 avatar = đổi vai.
- **Góc phải–dưới**: 3 nút tròn: Túi · Bản đồ · Menu (48–56 dp).
- **Không hiển thị** số liệu chi tiết trên HUD — giữ khung hình cho cảnh.
- Cảnh giới/thăng cấp: toast + `ui/level-up` (pixelfx) giữa màn hình, tự mờ sau 2.5 s.

---

## 6. Truy cập & i18n

- Ngôn ngữ: **Tiếng Việt là nguồn** (chuỗi trong file `.csv`/JSON `id → vi/en`), font hỗ trợ
  đầy đủ dấu tiếng Việt (PatchPixel của repo này thiếu dấu → dùng font như *Pixelify Sans* hoặc
  *Jupiter Hadron* + fallback Roboto).
- Màu bổ trợ cho người mù màu: thanh chỉ số luôn kèm nhãn + % (không chỉ phân biệt bằng màu).
- Haptic nhẹ khi mở tab / đổi vai (`HapticFeedback.vibrate` — Android).

---

## 7. Hành động kế tiếp

1. Vẽ 2 sprite 64×64 (1 frame tĩnh + 2 frame idle) + normal map — **đúng tỷ lệ 2 đầu**.
2. Dựng scene `CharacterSheet` với 3 tab, bind vào `CharacterData` mẫu (JSON ở [Phần 4](04-gameplay-data-driven.md)).
3. Test trên 3 tỷ lệ màn hình thật: 16:9 (720p), 20:9 (1080p), 4:3 (tablet) — checklist §4.3.
4. Chốt danh sách **chỉ số hiển thị cuối cùng** (nguyên tắc: nếu không đưa ra quyết định gameplay
   được → không hiển thị).
