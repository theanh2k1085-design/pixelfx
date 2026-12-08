# CHƯƠNG 1 — THIẾT KẾ GAMEPLAY & HỆ THỐNG TU TIÊN

> Mục tiêu chương này: chốt **góc nhìn, vòng lặp chơi, toàn bộ 8 hệ thống cốt lõi**, kèm số liệu và
> công thức **cụ thể** — để các chương sau chỉ còn việc hiện thực hoá, không phải quyết định thiết kế nữa.

---

## 1.1. Góc nhìn, điều khiển, vòng lặp gameplay

### 1.1.1. Phương án A — 2D Top-down ARPG, màn hình ngang (Landscape)

**Bố cục màn hình (1280×720 điểm ảnh tham chiếu 320×180 ×4):**

```
┌──────────────────────────────────────────────────────────────────────────┐
│ [HP ████████████] [MP ██████]                    Bậc 12 · Trúc Cơ Trung kỳ│  ← HUD trên (an toàn tai thỏ)
│                                                                          │
│                         ☁     ⚡       ☁                                  │
│              🐺        ⚔️  🗡️🗡️🗡️        🐺        🌿🌿                  │  ← thế giới 2D top-down
│                            🧘 (nhân vật)                                  │
│                                                                          │
│   [Joystick trái]                                    [Tĩnh tọa] [Q][E]  │  ← vùng ngón cái (thumb zone)
└──────────────────────────────────────────────────────────────────────────┘
```

| Ưu điểm | Nhược điểm |
|---|---|
| Có **cảm giác nhập vai** — thị trường game tiên hiệp ARPG rất quen (Thiên Long, Võ Lâm) | **Tốn asset**: mỗi hướng 4–8 frame × nhiều bộ giáp |
| Tự do khám phá bí cảnh, hái thuốc, mở rương | **Mỏi tay trên mobile**, người chơi phải "lái" liên tục |
| Hệ thống phi kiếm/chiến đấu phát huy tối đa | Solo dev **khó làm nội dung nhanh**: 1 map mới = tile + quái + puzzle |
| Dễ bán skin pháp bảo (hiển thị trên người) | Trên máy yếu, nhiều sprite + ánh sáng 2D dễ tụt FPS |

### 1.1.2. Phương án B — "Sân khấu" pixel + UI, màn hình dọc (Portrait)

**Bố cục màn hình (720×1280, tham chiếu pixel 180×320):**

```
┌────────────────────────┐
│  ☁☁    ⚡     ☁☁      │  ← "sân khấu": nhân vật ngồi thiền trong trận pháp
│    🗡️  🧘  🗡️          │     phi kiếm bay quanh, quái tiến vào từ hai bên
│  🐺   🌿   🐺          │     (tự động chiến đấu hoặc chờ lôi kiếp giáng)
├────────────────────────┤
│ Tu vi ████████░░ 62%   │  ← nửa dưới: bảng điều khiển tu luyện
│ [Tĩnh Tọa] [Đan Dược]  │
│ [Túi Đồ]  [Luyện Đan]  │
│ [Tông Môn] [Pháp Bảo]  │
└────────────────────────┘
```

| Ưu điểm | Nhược điểm |
|---|---|
| **Chơi một tay, mọi lúc** (đi xe bus, xếp hàng) — hợp idle/casual | Ít "chất game", dễ bị coi là app tu tiên treo máy |
| **Rẻ asset**: 1 cảnh nền + vài animation cảnh | Khó thể hiện khám phá, bí cảnh nhiều tầng |
| **Thời gian phát triển ngắn** — solo dev làm MVP trong 30 ngày là thực tế | Cảm xúc "một bước lên trời" phải bù bằng hiệu ứng |
| UI dọc tận dụng 100% chiều cao, chữ dễ đọc | |

### 1.1.3. Đề xuất kiến trúc lai (Hybrid) — **lựa chọn của tài liệu này**

```
┌─────────────────────────────────────────┐
│      LỚP "SÂN KHẤU" (pixel, landscape   │   ← Khung 16:9 chạy trên nền dọc:
│      khung 16:9 neo giữa màn hình)      │     trận pháp, phi kiếm, quái, lôi kiếp
├─────────────────────────────────────────┤
│      LỚP "BẢNG ĐIỀU KHIỂN" (UI dọc)     │   ← Thẻ ngọc/cuộn giấy: tu luyện, túi, đan
└─────────────────────────────────────────┘
```

**Cách hoạt động cụ thể:**

1. **Màn hình dọc 720×1280.** Nửa trên (khoảng 58% chiều cao) là một `Camera` phụ render "sân khấu 2D"
   với reference 320×180, letterbox hai bên bằng nền tối + viền vàng cổ phong.
2. **Nửa dưới** là UI (Canvas Screen Space Overlay) — các nút lớn, chữ 24–32sp, vùng chạm ≥ 48dp.
3. **Khi vào "Bí cảnh"** (màn hình thứ 2): tạm ẩn bảng điều khiển, sân khấu **phóng toàn màn hình**,
   hiện joystick ảo + nút kỹ năng ⇒ có nguyên trải nghiệm ARPG của phương án A **trong cùng một game**.
4. **Điều khiển:**
   - Ngoài bí cảnh: **không cần joystick**. Người chơi chọn "Tĩnh Tọa / Xuất Quan", bấm skill,
     dùng đan, còn nhân vật tự đánh quái quanh động phủ (auto-battle có can thiệp).
   - Trong bí cảnh: joystick + nút kỹ năng (multi-touch, xem `VirtualJoystick.cs`).
5. **Ưu điểm cho solo dev:** 80% thời gian người chơi ở chế độ "sân khấu" (rẻ asset), nhưng vẫn có
   khoảnh khắc ARPG "wow" khi mở bí cảnh ⇒ bán được cảm giác nhập vai mà không phải làm 20 map.

> **Quyết định thiết kế:** Hybrid. Code trong `code/` hỗ trợ cả hai chế độ:
> `PlayerController` + `VirtualJoystick` cho chế độ ARPG; `CultivationManager` + HUD/nút cho chế độ sân khấu.

### 1.1.4. Vòng lặp Gameplay (Core Loop) — 3 tầng

```
┌───────────────────── VÒNG NGẮN (1–5 phút) ─────────────────────┐
│  Hấp thụ linh khí ──► Đánh yêu thú quanh động phủ ──► Nhặt      │
│        ▲              (phi kiếm tự đánh)        linh thảo,      │
│        │                                          linh thạch    │
│        └────────── Đột phá tiểu cảnh giới ◄────────────────────┘
│                    (bấm nút khi đầy thanh tu vi)
└─────────────────────────────────────────────────────────────────┘
                                │
┌──────────────── VÒNG TRUNG (15–60 phút) ────────────────────────┐
│  Luyện đan dược ──► Đột phá ĐẠI cảnh giới ──► Độ lôi kiếp       │
│        │                     │                    │             │
│        │              (thành công: "một bước      │             │
│        │               lên trời", mở kỹ năng)     ▼             │
│        │                                    Chế tạo / nâng cấp  │
│        ◄──── Khiêu chiến Bí cảnh ◄──── (drop nguyên liệu) ──────┤
│                (map ARPG, boss, 5–8 phút)          Pháp bảo     │
└─────────────────────────────────────────────────────────────────┘
                                │
┌──────────────── VÒNG DÀI (nhiều ngày) ──────────────────────────┐
│  Gia nhập / sáng lập Tông môn ──► Lĩnh ngộ Ngũ hành thần thông  │
│            │                                │                    │
│            ▼                                ▼                    │
│  Nhiệm vụ tông môn, tỷ thí         Bản mệnh phi kiếm, kiếm trận  │
│            │                                │                    │
│            └──────────► Độ kiếp Phi Thăng ◄─┘                    │
│                         (nội dung end-game, reset NG+ tuỳ chọn)  │
└─────────────────────────────────────────────────────────────────┘
```

**Thời lượng mục tiêu cho MVP (dựa trên bảng cân bằng, xem `03-so-lieu.md`):**

| Mốc | Thời gian chơi tích cực (nền) | Ghi chú |
|---|---|---|
| Luyện Khí Tầng 1 → Tầng 9 | ~0.5 giờ | Tutorial tự nhiên, dạy mọi cơ chế |
| Đạt Trúc Cơ (ải lớn đầu tiên) | ~1 giờ | Trận độ kiếp đầu tiên = "hook" marketing |
| Đạt Kim Đan | ~2 giờ | Mở Luyện Đan nâng cao, phi kiếm 6 thanh |
| Đạt Nguyên Anh | ~3 giờ | Mở Tâm Ma Kiếp, bí cảnh cấp 2 |
| Đạt Độ Kiếp Đỉnh phong | ~21 giờ | ≈ 7 giờ nếu build tối ưu linh căn + công pháp |

---

## 1.2. Hệ thống Cảnh Giới, Tu Vi & Cân Bằng Số Liệu

### 1.2.1. Cấu trúc 10 đại cảnh giới × 42 bậc

| # | Đại cảnh giới | Số bậc | Bậc con | Ải lớn (độ kiếp) khi vào |
|---:|---|---:|---|---|
| 1 | Phàm Nhân | 1 | Phàm Nhân | — |
| 2 | Luyện Khí | 9 | Tầng 1 … Tầng 9 | — |
| 3 | Trúc Cơ | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Tam Cửu** (3 đạo sét) · 90% |
| 4 | Kim Đan | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Lục Cửu** (6 đạo) · 80% |
| 5 | Nguyên Anh | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Lục Cửu** (6 đạo) · 70% · **+ Tâm Ma** |
| 6 | Hóa Thần | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Cửu Cửu** (9 đạo) · 62% · + Tâm Ma |
| 7 | Luyện Hư | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Cửu Cửu** · 55% · + Tâm Ma |
| 8 | Hợp Thể | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Cửu Cửu** · 48% · + Tâm Ma |
| 9 | Đại Thừa | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Cửu Cửu** · 42% · + Tâm Ma |
| 10 | Độ Kiếp | 4 | Sơ / Trung / Hậu / Đỉnh phong | **Cửu Cửu** · 36% · + Tâm Ma |

> "Tỉ lệ" là **tỉ lệ sống sót cơ sở** của chuỗi lôi kiếp (chưa tính pháp bảo hộ thân, trận pháp, đan dược,
> Đạo Tâm). Công thức đầy đủ ở `03-so-lieu.md §3.3`. Bảng 42 dòng chi tiết: `du-lieu/bang-canh-gioi.md`.

### 1.2.2. Công thức Tu vi yêu cầu

```
RequiredCultivation(stage) = 120 × 1.26^(stage − 1)          stage = 1…42
```

| stage | 1 | 10 | 11 (Trúc Cơ) | 19 (Nguyên Anh) | 30 | 42 (Độ Kiếp Đỉnh phong) |
|---|---:|---:|---:|---:|---:|---:|
| Tu vi cần | 120 | 961 | 1 210 | 7 689 | 97 707 | 1 564 493 |

Tổng tu vi từ bậc 1 đến hết bậc 42: **≈ 7.58 triệu** — nằm gọn trong `float` (7 chữ số có nghĩa tới ~16 triệu)
và `int` nếu quy đổi, không cần `double`. Đây là lý do chọn 1.26 thay vì 2.0 (sẽ nổ số ở cảnh giới 20+).

### 1.2.3. Công thức tăng trưởng chỉ số (chống vỡ số nhưng vẫn "một bước lên trời")

```
Stat(bậc 1)          = {HP 180, Linh lực 60, Công 18, Phòng 6, Thần thức 8}
Stat(bậc kế tiếp)    = Stat(bậc trước) × 1.18        nếu cùng đại cảnh giới
Stat(khi qua ải lớn) = Stat(bậc trước) × 1.55        nếu sang đại cảnh giới mới
```

- Hệ số **1.18** trong nội bộ realm: 4 bậc × 1.18 ≈ **×1.94** — người chơi cảm nhận rõ từng bậc.
- Hệ số **1.55** khi qua ải: "một bước lên trời", chênh ~31% so với bậc nhỏ ⇒ khác biệt cảm xúc.
- Sau 42 bậc: HP = 180 × 1.18^(36 bậc nhỏ) × 1.55^(8 ải) ≈ **1.86 triệu**.
  Vẫn hiển thị gọn bằng `HudController.FormatNumber()` (1.86M) — không tràn chữ, không tràn `int`.
- Sát thương dùng **công thức giảm thương theo tỷ lệ**, không trừ thẳng:
  `Damage = ATK × 100/(100+DEF) × (1−Reduction)` ⇒ DEF 100 giảm 50%, DEF tăng tuyến tính
  không bao giờ về 0. Code: `CharacterStats.TakeDamage()`.

### 1.2.4. Vì sao `gainGrowth = 1.14` < `cultivationGrowth = 1.26`?

Tốc độ tu luyện nền tăng ×1.14 mỗi bậc, nhưng tu vi cần tăng ×1.26 ⇒ **thời gian mỗi bậc dài hơn ~10.5%**.
Đây là "độ dốc" kinh điển của idle/MMO: không bao giờ kẹt cứng (vẫn luôn tiến), nhưng càng lên cao
càng cần tối ưu (linh căn, công pháp, môi trường, đan dược). Nếu để `gainGrowth ≥ cultivationGrowth`,
người chơi sẽ "phi mã" và hết nội dung trong 2 ngày — `CultivationBalance.OnValidate()` sẽ **cảnh báo** đúng lỗi này.

---

## 1.3. Linh Căn, Thể Chất & Ngũ Hành Tương Khắc

### 1.3.1. Các hệ linh căn

| Nhóm | Hệ | Đặc trưng chiến đấu |
|---|---|---|
| Ngũ hành cơ bản | **Kim · Mộc · Thủy · Hỏa · Thổ** | Có bảng tương khắc, sát thương +25%/−20% |
| Biến dị | **Lôi · Băng · Phong · Ám · Quang** | Không có bảng khắc, nhưng chỉ số thần thông mạnh hơn 10–15% |

### 1.3.2. Phẩm chất linh căn & hệ số tu luyện

| Phẩm chất | Số hệ | Hệ số | Tỉ lệ bốc | Cảm giác khi bốc được |
|---|---|---:|---:|---|
| **Phế Linh Căn** | 5 hệ tạp | ×0.50 | 12% | "Chơi hard mode" — người chơi thường tái sinh |
| **Tạp Linh Căn** | 3–4 hệ | ×0.80 | 30% | Mặc định, ai cũng chơi được |
| **Chân Linh Căn** | 2 hệ | ×1.20 | 33% | Khá giả, cảm giác may mắn |
| **Địa Linh Căn** | 1 hệ | ×1.80 | 20% | Rất tốt — mở đầu mạnh |
| **Thiên Linh Căn** | 1 hệ thuần khiết | ×2.50 | 5% | "Vạn người có một" — muốn khoe ngay |
| **Hỗn Độn Thể** | biến dị đặc biệt | ×3.00 | (bản mở rộng) | End-game chase |

> Code bốc: `SpiritRootSO.Roll(seed)` — **deterministic theo seed**, nên save/load ra **đúng** linh căn cũ.
> Bảng tỉ lệ cài trong code: 12/30/33/20/5.

### 1.3.3. Bảng tương khắc ngũ hành

```
        Kim ──khắc──► Mộc ──khắc──► Thổ ──khắc──► Thủy ──khắc──► Hỏa ──khắc──► Kim
         ▲                                                              │
         └──────────────────── vòng tròn khép kín ─────────────────────┘

Tương sinh (dùng cho UI, buff đội, luyện đan):  Kim → Thủy → Mộc → Hỏa → Thổ → Kim
```

| Trường hợp | Hệ số sát thương | Ví dụ |
|---|---:|---|
| Tấn công khắc hệ phòng thủ | **×1.25** | Hỏa đánh Kim |
| Tấn công bị hệ phòng thủ khắc | **×0.80** | Hỏa đánh Thủy |
| Cùng hệ / không liên quan | ×1.00 | Kim đánh Kim |
| Biến dị (Lôi/Băng/…) | ×1.00 (không khắc ai, không bị khắc) | Lôi đánh Mộc vẫn ×1.00 |

**Nơi code áp dụng** (`ElementRules.cs`):
- `FlyingSwordController.DealSwordDamage()` — hệ phi kiếm = linh căn chính của người chơi.
- `EnemyAI` / `EnemyProjectile` — quái mang hệ (yêu thú rừng = Mộc, thủy quái = Thủy…).
- Hiệu ứng màu số sát thương: `ElementRules.UiColor()` (Hỏa = đỏ cam, Thủy = lam…).
- `EnemyProjectile`/`DamageInfo.Element` — UI có thể hiện "Khắc hệ!" khi ×1.25.

### 1.3.4. Thể chất (mở rộng, dùng cho đa dạng build)

| Thể chất | Hiệu ứng | Cách nhận |
|---|---|---|
| **Phàm Thể** | Mặc định | Tạo nhân vật |
| **Kim Cương Thể** | +15% Phòng, −5% Tốc chạy | Uống đan "Kim Cương Đan" ×3 |
| **Băng Tâm Thể** | +10% kháng sát thương Băng, +Đạo Tâm | Sự kiện bí cảnh băng |
| **Lôi Linh Thể** | +15% sát thương Lôi, +10% tốc độ nạp lôi kiếp (nguy hiểm hơn) | Độ kiếp sống sót với <10% máu |
| **Hỗn Độn Thể** | ×3.0 tốc tu luyện, mọi hệ ×1.0 | 0.1% khi tái sinh |

> Thể chất hiện thực bằng `StatModifier` + `PlayerStatusEffects` — không cần class mới cho MVP.

---

## 1.4. Hệ thống Độ Kiếp (Lôi Kiếp & Tâm Ma Kiếp)

### 1.4.1. Luồng trạng thái

```
                bấm "Đột Phá" khi đầy tu vi & bậc = ải lớn (Trúc Cơ Sơ kỳ, Kim Đan Sơ kỳ…)

   ┌────────────┐   0.8s   ┌────────────────┐  3.0s   ┌──────────────┐
   │ Preparing  │─────────►│ CloudGathering │────────►│  MentalDemon │ (nếu bậc ≥ Nguyên Anh)
   │ (khoá tay) │          │ tối trời, sấm  │         │ 3 lượt chọn  │
   └────────────┘          └────────────────┘         └──────┬───────┘
                                                            │
              ┌─────────────────────────────────────────────┘
              ▼
   ┌───────────────────────────── có 3 / 6 / 9 đạo ─────────────────────────────┐
   │  Strike #1 → Rest 1.8s → Strike #2 → Rest → … → Strike #N                   │
   │  (mỗi đạo mạnh hơn đạo trước ×1.30; người chơi bấm pháp bảo hộ thân/đan)   │
   └───────────────────────────────────┬────────────────────────────────────────┘
                                       ▼
                            ┌────────────────────┐
                            │      Result        │
                            │ sống: thăng cấp     │
                            │ chết: tẩu hỏa       │
                            └────────────────────┘
```

Code: `TribulationStateMachine.RunTribulation()` — coroutine, không dùng Update; UI nghe
`EventBus.TribulationPhaseChanged`.

### 1.4.2. Sát thương từng đạo sét

```
BoltFraction(i) = 0.12 × (1.30)^i        i = 0…N−1   (% KHÍ HUYẾT TỐI ĐA, không phải số tuyệt đối)
```

| Loại kiếp | Số đạo | Tổng % máu (trước giảm trừ) | Nhận xét |
|---|---:|---:|---|
| Tam Cửu | 3 | 48% | Sống sót nếu chuẩn bị cơ bản |
| Lục Cửu | 6 | 153% | **Bắt buộc** có 1 pháp bảo hộ thân hoặc đan |
| Cửu Cửu | 9 | 384% | **Bắt buộc** pháp bảo + trận pháp + đan + Đạo Tâm |

> Vì tính theo **% máu tối đa**, dù ở Nguyên Anh (12 440 HP) hay Đại Thừa (728 625 HP),
> trải nghiệm "căng thẳng" là như nhau. Không bao giờ vỡ số.

### 1.4.3. Cách người chơi tương tác trong lúc độ kiếp

| Hành động | Hiệu quả | Điều kiện |
|---|---|---|
| **Pháp bảo hộ thân** | Giảm 80% sát thương **một đạo sét** | 1 lần / pháp bảo; tự bật khi HP <35% hoặc bấm nút |
| **Trận pháp dẫn lôi** (bật trước) | Giảm 20% toàn bộ chuỗi | Cần "Tụ Linh Trận" trong túi, bật ở UI Pháp Bảo |
| **Đan hồi máu** | Hồi 35–60% HP | Bấm nút trong lúc Rest (1.8s) |
| **Đan Phá Cảnh** | +10% tỉ lệ sống / viên (tối đa 3 viên) | Tiêu hao tự động khi bắt đầu |
| **Đạo Tâm** | +25% tỉ lệ sống tối đa | Tích luỹ bằng thiền, sự kiện, Tâm Ma thành công |
| **Tâm Ma** | Chọn đúng 3/3 lượt ⇒ +5% Đạo Tâm; sai ⇒ mất 20% HP | Chỉ bậc ≥ Nguyên Anh |

**Trần giảm sát thương** từ trang bị/trận pháp: **60%** (`tribulationReductionCap`) — chống build bất tử.

### 1.4.4. Hậu quả thất bại — Tẩu hỏa nhập ma

| Hậu quả | Số liệu | Ý nghĩa thiết kế |
|---|---|---|
| Rớt bậc | −1 tiểu cảnh giới | "Mất một tầng tu luyện" — đau nhưng không xoá tiến trình |
| Mất tu vi | −50% tu vi hiện tại | Buộc chơi lại 1–2 giờ nhẹ nhàng |
| Debuff **Đạo Thương** | 10 phút · −30% Công/Thủ · −30% tốc tu luyện | Tạo lý do dùng "Hồi Xuân Đan" |
| Hồi sinh | 30% HP tại chỗ | Không mất save, không mất vàng |
| **Không bao giờ** | Mất trang bị / mất save / tụt đại cảnh giới | Giữ người chơi ở lại game |

Công thức & hằng số ở `CultivationBalance` (`failureCultivationLoss`, `failureStageDrop`,
`daoThuongMinutes`, `daoThuongPenalty`) — chỉnh được không cần sửa code.

---

## 1.5. Công Pháp, Pháp Bảo, Đan Dược & Tông Môn

### 1.5.1. Phân cấp 7 phẩm chất

| Phẩm | Màu | Hệ số chỉ số | Nguồn rơi chính |
|---|---|---:|---|
| Phàm phẩm | trắng ngà | ×1.0 | Quái thường, hái |
| Linh phẩm | xanh lục | ×1.6 | Quái thường cấp cao |
| Bảo phẩm | xanh lam | ×2.4 | Bí cảnh cấp 1, luyện đan |
| Huyền phẩm | tím | ×3.6 | Bí cảnh cấp 2, boss |
| Địa phẩm | cam | ×5.2 | Boss bí cảnh cấp 3 |
| Thiên phẩm | đỏ | ×7.5 | Độ kiếp thưởng, sự kiện |
| Tiên phẩm | vàng kim | ×10.0 | End-game, chế tạo |

Màu dùng chung: `QualityColors.Get()` — túi đồ, tooltip, chữ rơi đều khớp.

### 1.5.2. Cơ chế Ngự Kiếm / Pháp Bảo bay quanh người

| Cảnh giới | Số phi kiếm | Hình thái |
|---|---:|---|
| Luyện Khí | 1 | Một thanh bay quanh |
| Trúc Cơ | 3 | Ba thanh xoay đều 120° — bắt đầu "kiếm trận" |
| Kim Đan | 6 | Sáu thanh, hai lớp so le |
| Nguyên Anh trở lên | 9 | **Kiếm Trận Cửu Cung** — quỹ đạo elip dẹt, tự khoá mục tiêu |

Cơ chế (đã code trong `FlyingSwordController.cs`):
- Quỹ đạo **elip nghiêng** (`orbitRadiusX = 1.6`, `orbitRadiusY = 0.65`) + nhún `sin` nhẹ ⇒ cảm giác 3D.
- Quét mục tiêu mỗi **0.15 s** bằng `Physics2D.OverlapCircleNonAlloc` (zero-GC).
- Khi có mục tiêu: kiếm chuyển `DASHING` → gây sát thương **đúng một lần** khi đi qua (khoảng cách <0.65)
  → bay xuyên qua 2.2 unit → `RETURNING` về quỹ đạo.
- Sát thương: `ATK × (crit ? CritDamage : 1) × ElementMultiplier`, số bay lên + hit flash.
- Khi độ kiếp: kiếm co vào **bán kính 0.6×** quanh người — trực quan "kiếm trận hộ thân".

### 1.5.3. Hệ thống Luyện Đan: Quân – Thần – Tá + Hỏa Hầu

**Ba vai trò dược liệu:**

| Vai trò | Số loại | Vai trò trong công thức | Hệ số dược lực |
|---|---|---:|---|
| **Quân dược** | 1–2 | Quyết định đan thành phẩm | ×1.00 |
| **Thần dược** | 0–2 | Tăng phẩm chất (giảm phế đan) | ×0.60 |
| **Tá dược** | 0–1 | Dung môi, ổn định hỏa hầu | ×0.25 |

**Thanh hỏa hầu 3 vùng + cửa sổ "Ngưng Đan":**

```
 0%          35%         62%          70%                    100%
 ├───────────┼───────────▓▓▓─────────┼────────────────────────┤
 │ LỬA NHỎ   │  LỬA VỪA  ▓ VÀNG ▓    │   LỬA LỚN             │
 │ (chưa chín)│            ▲         │                        │
 │            │     bấm "Ngưng Đan" ở đây = Cực phẩm          │
 └────────────┴─────────────────────┴────────────────────────┘
```

```
fireAccuracy   = 1 − |t_bấm − 0.62| / perfectWindow              (kẹp 0..1; không bấm ⇒ 0.25)
qualityScore   = Clamp01( (Σ potentci / requiredPotency) × (0.6 + 0.4 × fireAccuracy) × (1 + 0.03×(level−1)) )

qualityScore ≥ 0.90  → Cực phẩm   (+1 viên thưởng, phẩm Thiên)
             ≥ 0.70  → Thượng phẩm (Huyền)
             ≥ 0.45  → Trung phẩm  (Bảo)
             ≥ 0.30  → Hạ phẩm     (Linh)
             < 0.30  → Phế đan     (nổ lò, mất nguyên liệu)
```

Code: `AlchemySystem.cs` (`StartBrew`, `CaptureNow`, `EvaluateBrew`) + UI gọi `FireBar01` mỗi frame.

**Ví dụ đan phương thực tế — "Tụ Khí Đan" (hồi 35% linh lực):**

| Vai trò | Nguyên liệu | Số lượng | Dược lực đơn vị | Đóng góp |
|---|---|---:|---:|---:|
| Quân | Linh Cốc | 2 | 12 | 24.0 |
| Thần | Ngọc Lộ Hoa | 1 | 18 | 10.8 |
| Tá | Thanh Mộc Tâm | 1 | 8 | 2.0 |
| | | | **Tổng** | **36.8** |

`requiredPotency = 30` ⇒ `potencyRatio = 1.23`; bấm đúng vùng vàng (`fireAccuracy = 1`) ⇒
`qualityScore = 1.23 × 1.0 × 1.0 = 1.0` ⇒ **Cực phẩm, 2 viên**. Bấm lệch hẳn (`fireAccuracy = 0`)
⇒ `1.23 × 0.6 = 0.74` ⇒ **Thượng phẩm**. Không bấm ⇒ `1.23 × 0.7 = 0.86` ⇒ vẫn Thượng phẩm —
nghĩa là **công thức nguyên liệu quyết định 60% phẩm chất, kỹ năng hỏa hầu quyết định 40%**.
Đây là tỷ lệ tốt: người chơi giỏi vẫn cần nông dân trồng thuốc.

### 1.5.4. Tông Môn

| Giai đoạn | Nội dung | Code/Asset cần |
|---|---|---|
| Tuần 1 | NPC chưởng môn, gia nhập, nhận nhiệm vụ "giết 10 yêu thú" | `QuestSO` + UI đơn giản |
| Tuần 2 | Đóng góp tông môn → đổi công pháp, đan dược | `SpiritStone` + bảng shop |
| Tuần 3 | Tỷ thí nội môn (PvP với AI copy stats người chơi) | `EnemyAI` với prefab "đệ tử" |
| Tuần 4 | Sáng lập tông môn riêng, mời NPC, nâng cấp trận pháp | Save mở rộng, UI bảng |

> Trong code hiện tại, Tông Môn mới có **hook**: `PlayerStatusEffects.hasLightningFormation` (trận pháp
> dẫn lôi — thưởng tông môn) và `dao_tam` (Đạo Tâm — từ thiền/sự kiện). Phần nhiệm vụ/tỷ thí nằm trong
> checklist mở rộng ở Chương 6.

---

## 1.6. Bảng "một trang" cho toàn bộ hệ thống

| Hệ thống | Dữ liệu | Logic | UI | Đã code |
|---|---|---|---|---|
| Cảnh giới / Tu vi | `RealmSO` ×10, `CultivationBalance` | `CultivationManager` | `HudController` | ✅ |
| Linh căn | `SpiritRootSO` | `SpiritRootSO.Roll()` | (tái sinh) | ✅ |
| Ngũ hành | `ElementRules` | ×1.25/×0.80 | Màu chữ, icon | ✅ |
| Đột phá / Độ kiếp | `RealmSO.SubStage` | `TribulationStateMachine` | `TribulationHud` | ✅ |
| Chỉ số động | `StatModifier` | `CharacterStats` | `HudController` | ✅ |
| Phi kiếm | `RealmSO.flyingSwordCount` | `FlyingSwordController` | (vẽ trên map) | ✅ |
| Quái / AI | prefab + `EnemyAI` | 3 state | thanh máu mini | ✅ |
| Rơi đồ | `LootDropper` | bảng tỉ lệ | (toast) | ✅ |
| Túi đồ | `ItemStack[60]` + `quality` | `InventorySystem` | `InventoryPanelUI` | ✅ |
| Trang bị / công pháp | `ItemSO`, `ManualSO` | `ApplyTo/RemoveFrom` (nhân phẩm chất) | `InventoryPanelUI` | ✅ |
| Luyện đan | `RecipeSO` | `AlchemySystem` | `AlchemyPanelUI` (hỏa hầu + vùng vàng) | ✅ |
| Nâng cấp pháp bảo +1→+15 | `InventoryState.EquippedWeaponQuality` | `CultivationManager.TryUpgradeWeapon` | popup (tự làm) | ✅ |
| Shop linh thạch | `ShopSystem.ShopEntry[]` | lạm phát giá + tồn kho | `ShopUI` (tự làm) | ✅ (logic) |
| Treo máy tự đánh | `ManualSO` + `AutoBattleController` | skill theo công pháp chủ tu | nút trên HUD | ✅ |
| Hái thảo / cổng bí cảnh | `HerbPickup`, `ScenePortal` | `IInteractable` | nút Tương Tác | ✅ |
| Cài đặt / Toast / Fade | `SettingsState` | `SettingsPanelUI`, `ToastUI`, `ScreenFader` | 3 panel | ✅ |
| Offline | `CultivationState.LastActiveUtcTicks` | `ComputeOfflineGain` | `OfflineReportPanel` | ✅ |
| Save/Load | `SaveData` | `SaveManager` (AES+SHA) | (toast) | ✅ |
| Hiệu ứng | `Resources/Atlas/*.png` | `UnityFxLoader` | — | ✅ |
| Tông môn | (chưa) | hooks (`dao_tam`, `hasLightningFormation`) | (chưa) | ⏳ |
| Bí cảnh (map ARPG) | Tilemap | `VirtualJoystick` + `PlayerController` | joystick | ✅ (điều khiển) |

Tiếp: **`02-quy-chuan-pixel-art.md`** — dựng project Unity và chuẩn hoá pixel art.
