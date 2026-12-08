# CHƯƠNG 3+4 — LỘ TRÌNH 8 GIAI ĐOẠN THỰC CHIẾN

> Mỗi giai đoạn gồm 4 phần cố định:
> **[A] Việc cần làm** · **[B] Tạo GameObject/Component gì, gắn ở đâu** ·
> **[C] Logic & code** (đường dẫn file thật trong repo) · **[D] Kiểm tra "xong"**.
>
> Tất cả đường dẫn code tính từ `tutien/unity-project/Assets/_Project/Scripts/…`.

---

## Lối tắt: muốn chơi được trong 5 phút?

Nếu bạn chưa muốn dựng tay 8 giai đoạn, có **một lối tắt** đã có sẵn trong repo:

```
Tu Tiên ▸ 1. Import Realm Table (CSV)      → 10 RealmSO + GameBalance
Tu Tiên ▸ 5. Seed Content Mẫu              → 8 ItemSO + 3 ManualSO + 3 RecipeSO
Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ        → 7 QuestSO nối chuỗi
Tu Tiên ▸ 2. Validate Data                 → kiểm tra dữ liệu
Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)    → sinh scene ~120 GameObject
```

Rồi bấm **Play**. Chi tiết: [`10-nhiem-vu-va-scene.md`](10-nhiem-vu-va-scene.md).

**Lối tắt KHÔNG thay thế 8 giai đoạn** — nó cho bạn thấy kết quả cuối trước, sau đó quay lại
dựng tay từng giai đoạn để hiểu và thay art thật. Scene sinh ra có cùng cấu trúc với hướng dẫn
bên dưới nên dùng được như "đáp án" để đối chiếu.

---

## Mục lục giai đoạn

| # | Giai đoạn | Thời lượng gợi ý | Kết quả chạy được |
|---|---|---:|---|
| 1 | Thế giới pixel, nhân vật, điều khiển cảm ứng | 3–4 ngày | Đi lại trong map, joystick + nút tĩnh tọa |
| 2 | ScriptableObject & EventBus | 1–2 ngày | 10 cảnh giới + dữ liệu, HUD nghe event |
| 3 | Tu luyện, offline | 2 ngày | Thanh tu vi chạy, bảng bế quan |
| 4 | Đột phá & Lôi Kiếp | 2–3 ngày | Độ kiếp có sét + kết quả |
| 5 | Chiến đấu, phi kiếm, quái | 3–4 ngày | Quái đánh nhau, kiếm tự bay |
| 6 | Túi đồ, trang bị, luyện đan | 3 ngày | Nhặt đồ, luyện đan có hỏa hầu |
| 7 | UI/UX cổ phong & game feel | 2–3 ngày | Màn hình hoàn chỉnh, an toàn tai thỏ |
| 8 | Save/Load mã hoá | 1–2 ngày | Tắt app mở lại vẫn còn tiến trình |

---

# GIAI ĐOẠN 1 — Thế giới Pixel 2D, Nhân vật & Điều khiển cảm ứng Android

## [A] Việc cần làm

1. Tạo scene `Cave_Stage`, dựng Grid + 4 Tilemap.
2. Tạo nhân vật `Player` với Rigidbody2D, Collider, Animator 4 hướng.
3. Dựng Canvas + `VirtualJoystick` + nút ngữ cảnh.
4. Gắn `PlayerController` + `CultivationManager` (chưa cần logic tu vi hoàn chỉnh).

## [B] GameObject / Component — từng bước

### B1. Grid & 4 Tilemap

```
Hierarchy
└── Grid  (Component: Grid — Cell Size 1,1,0 · Cell Layout: Rectangle)
    ├── Tilemap_Ground        (Tilemap + TilemapRenderer: Sorting Layer Ground, Order 0)
    ├── Tilemap_Decoration    (Sorting Layer Decoration, Order 10)
    ├── Tilemap_Collision     (Tilemap + TilemapCollider2D + CompositeCollider2D)
    │                         Rigidbody2D: Body Type = Static
    └── Tilemap_Overhead      (Sorting Layer Overhead, Order 100 — mái nhà, tán cây)
```

**Kiểm tra chi tiết:**

| Bước | Thao tác | Kết quả |
|---|---|---|
| 1 | `GameObject ▸ 2D Object ▸ Tilemap ▸ Rectangular` | Có Grid + Tilemap |
| 2 | Đổi tên thành `Tilemap_Ground`, thêm 3 Tilemap con khác bằng cách **Duplicate** và đổi tên | 4 lớp |
| 3 | Mỗi TilemapRenderer: đặt **Sorting Layer** đúng bảng trên | Không bị che sai |
| 4 | `Tilemap_Collision`: Add `TilemapCollider2D`, tick **Used By Composite**, Add `CompositeCollider2D`, Rigidbody2D → Static | Va chạm gộp 1 collider, nhẹ CPU |
| 5 | Project Settings → Tags and Layers → tạo Sorting Layer: `Ground, Decoration, Entity, Overhead, VFX, UI` | — |
| 6 | Tạo `Ground_Water.asset` (Rule Tile) cho nước: `Assets ▸ Create ▸ 2D ▸ Tiles ▸ Rule Tile` | Tự nối bờ nước |
| 7 | Vẽ thử 20×12 tile ở Ground (đủ 1 màn hình 320×180) | Map cơ bản |

**Vì sao `CompositeCollider2D`?** Tilemap 500 ô = 500 BoxCollider2D nếu không gộp.
Composite gộp thành vài polygon ⇒ vẽ Physics ít hơn 10–50 lần trên máy yếu.

### B2. Nhân vật Player

```
Player  (Layer: Player · Tag: Player)
├── Components:
│   ├── Rigidbody2D       Gravity Scale 0 · Freeze Rotation Z ✔ · Interpolate: Interpolate
│   ├── CapsuleCollider2D Size (0.55, 0.45) · Offset (0, -0.02)   ← chỉ chân, không cả thân
│   ├── CharacterStats    (xem Giai đoạn 2)
│   ├── PlayerController
│   └── AudioSource       (SFX bước chân)
└── Visual  (Transform)              ← child để flip sprite không lật collider
    ├── SpriteRenderer   (sorting: Entity, Order 20)
    └── Animator         (Controller: PlayerAC)
```

**Animator 4 hướng — cây trạng thái tối giản:**

```
Parameters: Speed (float) · MoveX (float) · MoveY (float) · Meditate (bool) · Attack (trigger)

Base Layer
  Entry → Idle_Blend (2D Simple Directional, param MoveX/MoveY)
            ├── Idle_Down / Idle_Up / Idle_Left / Idle_Right   (speed 0)
            └── Walk_Down / Walk_Up / Walk_Left / Walk_Right   (speed > 0.1)
  Any State → Meditate  (Meditate == true, exit 0.1)
  Any State → Attack    (trigger)
```

**Cách đặt Blend Tree (từng click):**
1. Mở `PlayerAC` → tab Parameters thêm `Speed, MoveX, MoveY, Meditate, Attack`.
2. Chuột phải `Idle_Blend` → **Add Motion** 4 lần: `Idle_Down (0,-1)`, `Idle_Left (-1,0)`,
   `Idle_Right (1,0)`, `Idle_Up (0,1)`.
3. Tương tự tạo `Walk_Blend` với 4 motion walk, `Blend Type: 2D Simple Directional`, gán
   `MoveX`, `MoveY`.
4. Transition `Idle_Blend → Walk_Blend`: điều kiện `Speed Greater 0.1`, **Has Exit Time ✘**,
   Transition Duration 0.
5. Transition ngược lại: `Speed Less 0.1`, Duration 0.
6. `Attack`: trigger, 1 state, **Has Exit Time ✔** (để animation chạy hết), Duration 0.05.
7. `Meditate`: bool, 1 state, có Exit Time ✘ để bấm là ngồi ngay.

> **Sprite sheet 4 hướng:** 16×24 px, mỗi hướng 4 frame idle + 6 frame walk. Cắt trong
> Sprite Editor (Slice ▸ Grid By Cell Size 16×24) rồi kéo vào Blend Tree. Nếu chưa có art,
> dùng tạm 4 khối màu khác nhau — **đừng chờ art mới code**, đó là bẫy chết người của solo dev.

### B3. Canvas & Virtual Joystick

```
Hierarchy
└── Canvas (Screen Space - Overlay · Canvas Scaler: Scale With Screen Size 720×1280 · Match 0.5)
    └── SafeArea (RectTransform stretch · SafeAreaHandler)
        ├── Joystick  (RectTransform neo góc trái dưới · Image mờ 96×96 · Raycast Target ✔)
        │   ├── Background (Image 96×96)
        │   └── Handle     (Image 56×56)
        ├── Btn_Meditate (Button · Image · 128×128 · neo phải dưới)
        ├── Btn_Interact (Button · 128×128 · trên Btn_Meditate)
        └── HUD (xem Giai đoạn 7)
```

**Gắn script:**

| GameObject | Component | Field cần kéo |
|---|---|---|
| `Joystick` | `VirtualJoystick` | background = Background, handle = Handle |
| `Player` | `PlayerController` | joystick = Joystick, stats = self, cultivation = (Giai đoạn 3), visualRoot = Visual |
| `Btn_Meditate` | Button | OnClick → `PlayerController.ToggleMeditation` |
| `Btn_Interact` | Button | OnClick → `PlayerController.Interact` |
| `SafeArea` | `SafeAreaHandler` | extraPadding (4, 4) |

**EventSystem:** phải có 1 `EventSystem` trong scene. Với **Input System mới**:
`EventSystem` + `InputSystemUIInputModule` (thay cho `StandaloneInputModule`), nếu không UI sẽ không nhận chạm.

## [C] Logic & code

| File | Vai trò | Điểm cần đọc |
|---|---|---|
| `Player/PlayerController.cs` | Di chuyển bằng `Rigidbody2D.velocity`, xử lý flip, nút tĩnh tọa, tương tác ngữ cảnh | `FixedUpdate()` gia tốc/giảm tốc; `UpdateInteractButton()` dùng `OverlapCircleNonAlloc` |
| `Input/VirtualJoystick.cs` | Multi-touch joystick | Kế thừa `IPointerDownHandler`… ⇒ EventSystem tách pointerId từng ngón |
| `UI/SafeAreaHandler.cs` | Né tai thỏ | `Apply()` chuẩn hoá `Screen.safeArea` thành anchor |

**Vì sao joystick không bị "kẹt" khi tay kia bấm nút kỹ năng:**

```csharp
// VirtualJoystick.cs — chỉ nhận sự kiện từ ĐÚNG pointer đã bắt đầu trên joystick
public void OnDrag(PointerEventData eventData)
{
    if (eventData.pointerId != _activePointerId) return;   // ← mấu chốt
    ...
}
```

Nếu bạn tự viết bằng `Input.GetMouseButton(0)`, ngón bấm kỹ năng cũng kéo joystick ⇒ nhân vật
chạy loạn. Đây là lỗi phổ biến nhất của game mobile 2D làm bằng Unity.

**Gắn `VirtualJoystick` floating mode** (`floatingMode = true`) để nền joystick chạy theo ngón:
người chơi không cần nhìn xuống tìm nút — trải nghiệm "console cầm tay" chuẩn.

## [D] Kiểm tra "xong"

- [ ] Build lên điện thoại thật (không chỉ Editor): joystick di chuyển mượt, không trôi.
- [ ] Bấm giữ joystick, đồng thời chạm góc phải: nhân vật **vẫn đi đúng hướng**, không giật.
- [ ] Nhân vật đi vào collider đá: dừng lại, không xuyên, không rung.
- [ ] Xoay máy (hoặc bật "Display cutout" trong Developer Options): HUD không bị che.
- [ ] FPS ổn định (xem Profiler, Giai đoạn 6 tối ưu).

### Thêm "map có việc để làm" ngay từ giai đoạn này

Hai script đã có sẵn (`World/HerbPickup.cs`, `World/ScenePortal.cs`) — gắn trong 10 phút:

| Bước | Thao tác |
|---|---|
| 1 | Tạo prefab `Herb_Base`: SpriteRenderer 16×16 (sprite tạm hình lá), CircleCollider2D **Is Trigger ✔**, layer **Interactable 11** |
| 2 | Gắn `HerbPickup`, đặt `itemId = herb_linh_thao`, `respawnSeconds = 90` |
| 3 | Rải 5–10 cây quanh map; **không cần đặt tay từng cây** — duplicate prefab, đổi vị trí |
| 4 | Prefab `Portal`: sprite cổng + BoxCollider2D Is Trigger (layer Interactable) + `ScenePortal`, `targetSceneName = Cave_Stage` (hoặc scene test) |
| 5 | Ở scene HUD: `Canvas_Popup/Panel_Fade` (Image đen phủ full) + `ScreenFader`, kéo Image vào |

Kết quả: đi lại → hái thảo → đi qua cổng có fade. Đây là **vòng lặp khám phá tối thiểu** trước khi
có combat (giai đoạn 5).

---

# GIAI ĐOẠN 2 — Kiến trúc dữ liệu ScriptableObject & EventBus

## [A] Việc cần làm

0. Import bảng 42 bậc → 10 `RealmSO` + `GameBalance.asset` (menu 1) **trước** — vì bước seed
   cần ghi vào `GameBalance.asset`.
1. (1 cú bấm) Menu **Tu Tiên ▸ 5. Seed Content Mẫu** — sinh 8 ItemSO, 3 ManualSO,
   3 RecipeSO và vật phẩm tân thủ. Nếu chưa chạy bước này, các panel Túi/Luyện Đan/Shop
   sẽ trống trơn dù code đúng.
2. Tạo `EventBus` (đã có trong code) — UI không reference trực tiếp logic.
3. Tạo các SO khuôn mẫu: `SpiritRootSO`, `ItemSO`, `ManualSO`, `RecipeSO`, `QuestSO`.
4. (1 cú bấm) Menu **Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ** — 7 `QuestSO` nối chuỗi,
   gán vào `GameBalance.quests`. Nếu chưa làm, tracker HUD sẽ trống ở giai đoạn 7.

## [B] Editor — từng bước

### B1. Import bảng cảnh giới

```
Menu: Tu Tiên ▸ 1. Import Realm Table (CSV)
```

Script `Editor/RealmTableImporter.cs` đọc `Assets/_Project/Resources/Data/bang-canh-gioi.csv` và:

| Sinh ra | Số lượng | Vị trí |
|---|---:|---|
| `Realm_0_Phàm Nhân.asset` … `Realm_9_Độ Kiếp.asset` | 10 | `Resources/Data/` |
| `CultivationBalance.asset` | 1 | `Resources/Data/` |
| `GameBalance.asset` (trỏ tới tất cả) | 1 | `Resources/Data/` |

Mỗi `RealmSO` có đúng số bậc: Phàm Nhân 1, Luyện Khí 9, 8 realm còn lại ×4 = **42**.

**Kiểm tra trong Inspector của `Realm_3_Kim Đan`:**

```
Realm Index        : 3
Display Name       : Kim Đan
Ui Color           : #FFD166 (vàng)
Sub Stages (4)
  [0] Sơ kỳ     requiredCultivation 3 050   isMajorGate ✔  tribulation LucCuu  baseSuccessRate 0.80
  [1] Trung kỳ   3 844
  [2] Hậu kỳ     4 843
  [3] Đỉnh phong 6 102
Flying Sword Count: 6
```

### B2. Tạo GameBalance & gán reference

`GameBalance.asset` phải có:

```
Realms[10]        : 10 file Realm_*.asset (kéo theo thứ tự 0→9)
Cultivation       : CultivationBalance.asset
Items[]           : (Giai đoạn 6 mới có)
Starting Items    : 3× pill_tu_khi_1  (tuỳ)
Combat Frame Rate : 60
Idle Frame Rate   : 30
```

Nếu import tự sinh, phần Realms đã đủ; chỉ cần tạo item ở Giai đoạn 6.

### B3. Tạo các SO khuôn mẫu

Chuột phải trong `Assets/_Project/ScriptableObjects/…`:

| Menu | Tạo | Điền gì |
|---|---|---|
| Create ▸ Tu Tiên ▸ Spirit Root | `SpiritRoot_Kim_DonHe` | Quality = DiaLinhCan, Primary = Kim, dropWeight 5 |
| Create ▸ Tu Tiên ▸ Item | `Item_pill_tu_khi_1` | itemId `pill_tu_khi_1`, category DanDuoc, quality LinhPham, consumable BoostCultivation, cultivationBoost 200, maxStack 20 |
| Create ▸ Tu Tiên ▸ Item | `Item_linh_thao_1` | itemId `herb_linh_thao`, category DuocLieu, alchemyPotency 12 |
| Create ▸ Tu Tiên ▸ Cultivation Manual | `Manual_ThuongThanhKiemQuyet` | element Kim, cultivationMultiplier 1.3, damageMultiplier 1.8, fxId `melee/sword-slash` |
| Create ▸ Tu Tiên ▸ Alchemy Recipe | `Recipe_TuKhiDan` | ingredients: Quân ×2 linh thảo, output = pill_tu_khi_1, requiredPotency 30 |

Sau khi tạo, kéo hết vào `GameBalance.items / manuals / recipes`.

## [C] Logic & code — kiến trúc quan trọng nhất

```
                 ┌────────────────────┐
                 │  CultivationManager │  (logic)
                 │  CharacterStats     │
                 │  InventorySystem    │
                 └─────────┬───────────┘
                           │ EventBus.RaiseXxx(struct)
                           ▼
                 ┌────────────────────┐
                 │      EventBus      │  (static, typed, zero-alloc)
                 └─────────┬───────────┘
                           │ Action<Struct> XxxChanged
                           ▼
                 ┌────────────────────┐
                 │  HudController      │  (UI — không biết logic tồn tại)
                 │  TribulationHud     │
                 │  OfflineReportPanel │
                 └────────────────────┘
```

**Vì sao cần EventBus thay vì kéo reference?**

| Cách | Khi thêm 1 hệ thống mới | Khi đổi tên class |
|---|---|---|
| Reference trực tiếp | Phải sửa Canvas, prefab, animation event... | Hỏng hàng loạt prefab |
| **EventBus** | Chỉ viết listener mới | Không ảnh hưởng UI |

**Mẫu publish** (logic):
```csharp
// CultivationManager.UpdateDisplay()
EventBus.RaiseCultivationChanged(new CultivationSnapshot { ... });
```

**Mẫu subscribe** (UI) — luôn cặp `OnEnable/OnDisable`:
```csharp
private void OnEnable()  => EventBus.CultivationChanged += HandleCultivation;
private void OnDisable() => EventBus.CultivationChanged -= HandleCultivation;
```

**Chống rò rỉ khi chạy Play nhiều lần** (đã có sẵn):
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
public static void ResetAll() { StatsChanged = null; ... }
```

## [D] Kiểm tra "xong"

- [ ] Menu `Tu Tiên ▸ 2. Validate Data` in ra `OK — 10 cảnh giới, 42 bậc`.
- [ ] Mở `Realm_1_Luyện Khí`: có đúng 9 bậc, bậc 9 (Tầng 9) yêu cầu 961 tu vi.
- [ ] `Realm_2_Trúc Cơ` bậc [0] có `isMajorGate = true`, `tribulation = TamCuu`.
- [ ] Console không có warning "Resources.Load failed" khi Play.

---

# GIAI ĐOẠN 3 — Tu luyện, tích luỹ linh khí, offline

## [A] Việc cần làm

1. Gắn `CultivationManager` + `CharacterStats` vào Player.
2. Chạy thanh tu vi online theo công thức.
3. Cơ chế Tĩnh tọa (trận pháp + particle).
4. Tu luyện offline + panel "Bế quan xuất quan".

## [B] GameObject / Component

### B1. Gắn vào Player

```
Player (đã có từ GĐ1)
├── CharacterStats
│   ├── Realms[10]  ← kéo 10 RealmSO theo thứ tự 0→9
│   │   (KHÔNG để trống: stats cần biết bậc để tính chỉ số)
│   └── Is Player ✔
├── CultivationManager     (tự AddComponent TribulationStateMachine nếu thiếu)
└── FlyingSwordController  (Giai đoạn 5)
```

### B2. Trận pháp tĩnh tọa (pixelfx có sẵn)

Tạo prefab `FxMeditationCircle`:
1. Kéo `Resources/Atlas/FxMagicCircleCast.png` vào scene → GameObject `FX_Meditation`.
2. Add `SpriteSheetPlayer`, gán `target = SpriteRenderer`, kéo **tất cả** frame vào `frames` (hoặc
   để trống — `FxSpawner` sẽ tự cấu hình từ `FxIndex.json`).
3. Đặt `sortingOrder = 15` (dưới nhân vật 20) để trận pháp nằm dưới chân.
4. **Scale = 2** (sheet 200×220 px @ PPU16 = 12.5×13.75 unit, scale 2 hơi lớn — thử 1 rồi chỉnh).

> Cách "đúng code" hơn: **không cần prefab**. `PlayerController.ToggleMeditation()` đã gọi
> `FxSpawner.Instance.SpawnLoopingAt("FxMagicCircleCast", pos)`. Chỉ cần có GameObject
> `FxSpawner` trong scene (Add Component `FxSpawner` lên một object trống `=== FX ===`).

### B3. Panel Offline

```
Canvas/SafeArea/Panel_Offline  (CanvasGroup)
├── Background   (Image màu #0E0C14, alpha 0.92)
├── Frame        (Image khung giấy 9-slice)
├── Title        (TMP: "BẾ QUAN XUẤT QUAN", 40sp, màu vàng #FFD95A)
├── TimeText     (TMP: "Ngươi đã bế quan 6 giờ 12 phút.")
├── CultivationText (TMP: "+18 500 tu vi", 56sp, xanh lá #7ED957)
├── CapWarning   (TMP nhỏ, đỏ nhạt)
└── Btn_Claim    (Button: "Thu Nhận")
```
Gắn `OfflineReportPanel`, kéo đủ field. Script tự ẩn panel lúc Awake, tự mở khi nhận event.

## [C] Logic & code — công thức và chống gian lận

### C1. Tốc độ tu luyện (mỗi frame)

```csharp
// CultivationManager.Update()
_gainPerSecond = ComputeGainPerSecond();
currentCultivation += _gainPerSecond * dt;      // dừng cộng khi đã đầy (chờ bấm Đột Phá)
```

```csharp
// CultivationBalance.ComputeGainPerSecond()
Gain = Base(stage) × RootMultiplier × ManualMultiplier × Density × StateMultiplier × OtherBonus

Base(stage)   = 1.0 × 1.14^(stage−1)
RootMultiplier= 0.5 / 0.8 / 1.2 / 1.8 / 2.5 / 3.0
Density       = 0.5 (ma khí) / 1.0 (thường) / 1.6 (linh mạch) / 2.5 (phúc địa)
StateMultiplier = 1.0 nếu đang tĩnh tọa, 0.35 nếu đang đi/đánh
```

### C2. Ví dụ số cụ thể (kiểm tra bằng máy tính)

| Bậc | Base (tu vi/s) | Linh căn ×1.2 | Công pháp ×1.2 | Môi trường ×1.0 | Tĩnh tọa | Thực nhận |
|---|---:|---:|---:|---:|---:|---:|
| 1 Phàm Nhân | 1.00 | 1.2 | 1.2 | ×1 | ✔ | **1.44/s** → đầy 120 tu vi sau **83 s** |
| 10 Luyện Khí T9 | 3.71 | 1.2 | 1.2 | ×1 | ✔ | **5.34/s** → đầy 961 sau **3 phút** |
| 11 Trúc Cơ Sơ | 4.23 | 1.2 | 1.2 | ×1 | ✔ | **6.09/s** → đầy 1 210 sau **3.3 phút** |
| 20 Nguyên Anh T2 | 12.06 | 1.2 | 1.2 | ×1 | ✔ | **17.4/s** → đầy 9 688 sau **9.3 phút** |
| 30 Luyện Hư ĐP | 44.7 | 1.2 | 1.2 | ×1.6 (linh mạch) | ✔ | **103/s** → đầy 97 707 sau **15.8 phút** |

⇒ Bậc đầu ~1.5 phút, bậc giữa ~10 phút, bậc cao ~16 phút (khi đã có linh mạch).
Đó là **nhịp đúng** cho mobile: mỗi phiên 10–20 phút thấy tiến bộ.

### C3. Code chống gian lận offline

```csharp
// CultivationManager.ApplyOfflineProgress()
double seconds = (DateTime.UtcNow - last).TotalSeconds;
if (seconds < 60) return;                       // vắng < 1 phút: không báo
if (seconds > 365 * 86400) seconds = 0;         // đồng hồ lùi/vô lý: bỏ qua
long counted = Math.Min((long)seconds, 12 * 3600);  // trần 12 giờ
```

Ba lớp bảo vệ: **UTC** (không bị đổi múi giờ), **ngưỡng âm/vô lý**, **trần 12 giờ**.
Người chơi chỉnh đồng hồ lên 1 năm ⇒ `seconds` vô lý ⇒ bỏ qua. Chỉnh 3 giờ ⇒ chỉ được 3 giờ — chấp nhận
được (offline game 1 người, không đáng chặn tuyệt đối).

## [D] Kiểm tra "xong"

- [ ] Play: thanh tu vi chạy; ở bậc 1, `RatePerSecond` = **1×1.2 (linh căn) ×0.25 (công pháp phụ) = 0.30/s**
      khi *không* tĩnh tọa, hoặc **0.86/s** khi tĩnh tọa (×1.0). Chỉ khi gắn công pháp vào slot Chủ Tu
      (multiplier 1.2) mới thấy 1.44/s — xem Giai đoạn 6.
      *Lưu ý:* nếu chưa lắp công pháp/linh căn ở giai đoạn này, số hiện là 1.0/s — đúng. Chỉ sau Giai đoạn 6 (trang bị công pháp) mới thấy 1.44/s.
- [ ] Bấm Tĩnh Tọa: nhân vật ngồi, trận pháp hiện, tốc độ tăng lên ×(1/0.35).
- [ ] Đứng dậy: trận pháp biến mất, tốc độ về bình thường.
- [ ] Thoát app 2 phút, mở lại: panel bế quan hiện số tu vi > 0, đếm số nhảy.

---

# GIAI ĐOẠN 4 — Đột phá cảnh giới & Lôi Kiếp sinh tử

## [A] Việc cần làm

1. Nút "Đột Phá" trên HUD, gọi `CultivationManager.TryBreakthrough()`.
2. `TribulationStateMachine` điều khiển chuỗi: Preparing → Cloud → (Tâm Ma) → Strike… → Result.
Cuối chuỗi (còn sống) có **một lần roll tỉ lệ thành công** = `BreakthroughChance(base, Đạo Tâm, đan Phá Cảnh)`,
giảm 10% nếu máu <15% — nên độ kiếp có cả "sống sót" lẫn "may mắn tu tiên".
3. Hiệu ứng sét pixel (pixelfx `FxLightningStrike`) + rung màn hình + âm thanh + làm tối Light2D.
4. Hậu quả thất bại: tẩu hỏa nhập ma.

## [B] GameObject / Component

### B1. Scene FX độ kiếp

```
=== FX ===  (GameObject trống, add FxSpawner + CameraShaker ở Main Camera)
Main Camera
├── Pixel Perfect Camera
└── CameraShaker        (Amplitude 3px, Frequency 28Hz)

=== TRIBULATION ===
├── StormCloudFx   (SpriteRenderer · sprite = FxStormCloud frame 0 · sorting VFX, order 5 · enabled = false)
├── LightningFx    (SpriteRenderer · sprite = FxLightningStrike frame 0 · order 45 · enabled = false)
├── ThunderAudio   (AudioSource · Play On Awake ✘)
└── TribulationMachine (TribulationStateMachine · kéo StormCloudFx, LightningFx, CameraShaker, ThunderAudio)
```

> Thực ra `TribulationStateMachine.Begin()` tự gọi `FxSpawner.SpawnOneShotAt("FxLightningStrike")`
> cho từng đạo sét; các field `StormCloudFx/LightningFx` chỉ dùng nếu bạn muốn giữ 1 sprite cố định.
> Đặt `StormCloudFx.enabled = false` từ đầu, machine sẽ bật khi vào CloudGathering.

### B2. HUD độ kiếp

```
Canvas/SafeArea/Panel_Tribulation (ẩn mặc định)
├── PhaseText  (TMP 48sp, giữa trên)
├── BoltText   (TMP 32sp: "Lôi kiếp: 3 / 9 đạo")
├── ProgressFill (Image Filled Horizontal — tiến độ đạo sét)
├── Btn_Guardian (Button "Pháp Bảo Hộ Thân" — chỉ bật trong Strike/Rest)
└── WarningAudio (AudioSource — tiếng sấm xa khi bắt đầu)
```
Gắn `TribulationHud`, kéo field.

### B3. Ánh sáng tối dần (URP 2D)

- Tạo `Light2D` (Global) trong scene, Intensity 1, Color trắng ngà.
- `TribulationStateMachine` lerp `RenderSettings.ambientLight` — với **URP 2D**, dùng
  `Light2D.globalLight.intensity` thay ambient. Nếu dùng URP, thêm dòng:
  ```csharp
  // Tuỳ chọn: kéo Light2D global trong Inspector và lerp intensity 1 → 0.25
  [SerializeField] private UnityEngine.Rendering.Universal.Light2D globalLight;
  ```
  (Code hiện dùng `RenderSettings.ambientLight` cho scene 3D/Built-in; với URP 2D, thay bằng Light2D.)

## [C] Logic & code — state machine

### C1. Từng bước trong `TribulationStateMachine.RunTribulation()`

```csharp
SwitchPhase(Preparing);                     // EventBus → HUD hiện "TỤ LINH…"
SetPlayerLocked(true);                      // khoá joystick
yield return WaitForSeconds(0.8f);

SwitchPhase(CloudGathering);
stormCloudFx.enabled = true;                // kiếp vân
SoundThunder(soft: true);
// 3 giây tối dần môi trường (lerp mỗi frame)

if (gate.requiresMentalDemon) yield return RunMentalDemon();   // 3 lượt, 1.2s/lượt

for (int i = 0; i < bolts && !stats.IsDead; i++)
{
    SwitchPhase(Strike);
    EventBus.RaiseTribulationBoltStruck(i + 1);

    float fraction = 0.12f * Mathf.Pow(1.30f, i);      // đạo sau mạnh hơn 30%
    fraction *= (1f - _damageReduction);               // trận pháp + pháp bảo
    if (guardianActive) fraction *= 0.2f;              // pháp bảo "nuốt" 80%

    SpawnLightningFx();                                // FX + sound + camera shake
    stats.TakeDamage(new DamageInfo(... maxHp * fraction ...));

    SwitchPhase(Rest);
    yield return WaitForSeconds(1.8f);                 // cửa sổ để dùng đan/pháp bảo
}
yield return Resolve();                                // thành công / tẩu hỏa
```

### C2. Bảng tra "khi nào dùng gì"

| Thời điểm | Người chơi nên làm | Vì sao |
|---|---|---|
| CloudGathering (3s) | Mở túi, chuẩn bị đan | Cảnh báo trước, không "đánh úp" |
| MentalDemon (3.6s) | Bấm "Giữ Đạo Tâm" khi thanh sáng | Sai ⇒ −20% HP trước khi sét |
| Giữa Strike và Rest | Bấm Pháp Bảo Hộ Thân | Giảm 80% đạo sét **kế tiếp** — đúng lúc nhất là ngay trước đạo 7–9 |
| Cuối mỗi Rest | Uống đan hồi máu | Cửa sổ 1.8s đủ để hồi trước đạo sau |

### C3. Hiệu ứng hình ảnh & âm thanh "đắt tiền nhưng rẻ"

| Hiệu ứng | Cách làm | Chi phí |
|---|---|---|
| Sét giáng | pixelfx `FxLightningStrike` (91 frame, sheet có sẵn) | 0 đồ hoạ mới |
| Màn hình chớp trắng | 1 `Image` fullscreen, alpha 0.6 → 0 trong 80ms | 1 UI |
| Rung camera | `CameraShaker.Shake(0.25f, 0.18f + i*0.02f)` — rung tăng dần theo đạo | 0 asset |
| Tối trời | Lerp ambient/Light2D intensity về 0.25 trong 3s | 0 asset |
| Sấm | 2–3 clip WAV 1–2s, pitch random 0.9–1.1 | 3 file ~50KB |
| Số sát thương đạo sét | `FloatingTextPool.Spawn(pos, dmg, crit:false, màu Lôi)` | 0 asset |

Tổng "cảm giác bom tấn" của độ kiếp: **1 sprite sheet có sẵn + 3 file âm thanh + 1 Image chớp**.
Đây là cách solo dev làm game "trông đắt tiền" — tập trung hiệu ứng vào **1 khoảnh khắc** người chơi nhớ.

## [D] Kiểm tra "xong"

- [ ] **Hiểu đúng "ải lớn":** ải lớn là bậc **ĐẦU TIÊN của một đại cảnh giới** — muốn *vào* realm đó thì phải vượt ải.
      Vậy đứng ở bậc 10 (Luyện Khí Tầng 9), bấm Đột Phá ⇒ **Tam Cửu 3 đạo** để vào Trúc Cơ.
      Đứng ở bậc 14 (Trúc Cơ Đỉnh phong), bấm Đột Phá ⇒ **Lục Cửu 6 đạo** để vào Kim Đan.
      Giữa các bậc nhỏ (11→12, 12→13, 13→14) **không** có sét.
- [ ] Máu tụt đúng: mỗi đạo −12%, −15.6%, −20.3% (×1.3 mỗi đạo), thấy rõ qua thanh HP.
- [ ] Đứng yên không bấm gì với 3 pháp bảo: tự bật khi HP < 35%, toast hiện.
- [ ] Thất bại (ép bằng cách xoá hết pháp bảo + tăng `firstBoltHealthFraction = 0.4` trong
      `CultivationBalance.asset`): tụt 1 bậc, tu vi còn 50%, debuff Đạo Thương 10 phút hiện trong HUD.
- [ ] Roll tỉ lệ: đặt `baseSuccessRate` về 0.05 trong `RealmSO` để test — sống sót qua sét vẫn có thể
      thất bại ("Thiên kiếp không thuận"), không thăng cấp.

---

# GIAI ĐOẠN 5 — Chiến đấu, Pháp Bảo Phi Kiếm & Quái Bí Cảnh

## [A] Việc cần làm

1. `CharacterStats` đã có; bổ sung prefab quái dùng nó.
2. `FlyingSwordController` — phi kiếm tự bay, tự đâm.
3. `EnemyAI` 3 trạng thái + thanh máu mini + rơi đồ.
4. Chữ sát thương bay (FloatingTextPool) + hit flash.

## [B] GameObject / Component

### B1. Prefab quái `YeuThuLang`

```
YeuThuLang (Layer: Enemy · Tag: Enemy)
├── Rigidbody2D              Gravity 0 · Freeze Rotation · Interpolate
├── CapsuleCollider2D        (0.7, 0.55)
├── CharacterStats           Realms = 10 RealmSO, Is Player ✘, Base = bậc 3 (Luyện Khí T2)
├── EnemyAI                  Body Renderer, Health Bar Fill, Detect 5, Attack 1.1,
│                            Element = Mộc, CultivationReward = 8
├── LootDropper?             KHÔNG (đặt trên scene LootManager)
└── Visuals
    ├── SpriteRenderer       sorting Entity, order 18
    └── Animator             Idle / Walk / Attack / Hurt / Dead
└── HealthBar (World Space Canvas hoặc SpriteRenderer)
    ├── BG    (sprite 24×3 đỏ sẫm)
    └── Fill  (sprite 24×2 đỏ tươi — localScale.x = %máu)
```

### B2. Phi kiếm

```
Player/SwordRoot  (GameObject trống, vị trí ngang hông nhân vật)
└── (không gì — FlyingSwordController tự Instantiate kiếm từ swordPrefab)

Prefab PhiKiem_Visual:
├── SpriteRenderer (sprite phi kiếm 16×8, sorting VFX order 20)
└── TrailRenderer  (Time 0.18 · Width 0.12 → 0 · Material: Sprite Unlit · Color vàng nhạt)
```

Gắn `FlyingSwordController` lên Player:
```
Owner           : Player (CharacterStats)
Orbit Center    : Player/SwordRoot
Sword Prefab    : PhiKiem_Visual   (PHẢI có SpriteRenderer + TrailRenderer)
Enemy Mask      : Layer "Enemy"
Sword Element   : Kim              (chỉ là fallback — code dùng linh căn chính của chủ nhân)
Orbit Radius X  : 1.6   Radius Y : 0.65   Speed 110°/s
Scan Radius     : 4.5   Attack Cooldown : 0.55
Base Sword Count: 1               (sẽ tự đổi theo RealmSO.flyingSwordCount khi đột phá)
```

> **Bẫy hay gặp:** nếu `Sword Prefab` để trống, code tự tạo GameObject chỉ có SpriteRenderer
> với `swordSprite` — hãy gán `swordSprite` (16×8). Nếu quên cả hai, kiếm vô hình nhưng **vẫn gây
> sát thương** (khó debug!). Luôn gán prefab trong prefab Player.

### B3. FloatingTextPool & LootDropper

- Object trống `=== FLOATING TEXT ===` + `FloatingTextPool`.
  Gán `DigitSprites[10]` = 10 sprite chữ số 8×8 (tự vẽ hoặc cắt từ font pixel).
- Object trống `=== LOOT ===` + `LootDropper`.
  Gán `commonLoot`: `{ herb_linh_thao, 0.55, 1, 2 }`, `{ pill_tu_khi_1, 0.12, 1, 1 }`.

## [C] Logic & code — ba điểm cốt lõi

### C1. Quỹ đạo elip nghiêng (cảm giác 3D)

```csharp
// FlyingSwordController.UpdateSword — StateOrbit
float x = Mathf.Cos(rad) * orbitRadiusX;      // 1.6
float y = Mathf.Sin(rad) * orbitRadiusY       // 0.65  ← dẹt theo Y
        + Mathf.Sin(rad * 2f) * 0.08f;        // nhún nhẹ như "lơ lửng"
```

Nếu để tròn đều (`RadiusY = 1.6`), kiếm sẽ như "vệ tinh 2D" — **rất sáo**. Dẹt Y + nhún 2 tần số
cho cảm giác kiếm đang bay lượn trong **không gian 3D nhìn nghiêng** — đây là mẹo TA quan trọng.

### C2. Không cấp phát khi quét mục tiêu

```csharp
private static readonly Collider2D[] OverlapBuffer = new Collider2D[24];

int count = Physics2D.OverlapCircleNonAlloc(
    orbitCenter.position, scanRadius, OverlapBuffer, enemyMask);
```

`OverlapCircleAll` cấp phát mảng mỗi lần gọi (0.15s/lần × 20 quái = rác liên tục). `NonAlloc` = 0 byte.
Đây là **quy tắc số 1** của Unity mobile (xem `06-toi-uu-android.md`).

### C3. Công thức sát thương phi kiếm

```
DMG = ATK × (crit ? CritDamage : 1) × ElementMultiplier(atk, def)
ATK lấy từ CharacterStats.GetStat(StatType.Attack) — đã gồm trang bị
CritChance 5%→13% theo bậc, CritDamage 1.5→1.71
ElementMultiplier: 1.25 (khắc) / 0.80 (bị khắc) / 1.00
```

Cùng công thức dùng cho đòn cận chiến của quái — **một hàm, mọi đòn đánh**, tránh mỗi hệ thống
tự tính một kiểu (nguồn gốc của mọi bug cân bằng).

## [D] Kiểm tra "xong"

- [ ] Đứng gần quái: kiếm rời quỹ đạo, lao tới, gây sát thương **một lần** (không tick nhiều),
      rồi bay về. Số sát thương bay lên màu vàng (Kim) hoặc đỏ cam (Hỏa)…
- [ ] Đứng xa: quái tuần tra trong bán kính 2.5, không rơi xuống vực (vì gravity 0).
- [ ] Quái chết: tắt, drop linh thạch + linh thảo, tu vi tăng.
- [ ] Tăng bậc nhân vật lên Nguyên Anh: có **9 kiếm** bay thành vòng.
- [ ] Profiler → GC Alloc trong frame có 20 quái: **0 B/Frame** cho phần AI + kiếm (xem `06`).

---

# GIAI ĐOẠN 6 — Túi đồ, Trang bị & Luyện Đan lò Bát Quái

## [A] Việc cần làm

1. `InventorySystem` 60 ô (gộp stack, lọc loại, dùng đan).
2. Trang bị pháp bảo + công pháp (áp modifier).
3. Luyện đan: thanh hỏa hầu 3 vùng + nút Ngưng Đan.
4. UI túi đồ dạng "thẻ ngọc" (Giai đoạn 7 làm đẹp).

## [B] GameObject / Component

### B1. Túi đồ

```
Canvas/SafeArea/Panel_Inventory (ẩn mặc định — gắn InventoryPanelUI)
├── Header       (TMP "TÚI ĐỒ" + "Túi: 23/60" + "Linh thạch: 1.870")
├── ScrollRect
│   └── Viewport/Content (GridLayoutGroup: Cell 120×120, Spacing 8, Constraint 5 cột)
│       └── (60 slot được sinh tự động từ SlotPrefab)
├── FilterBar    (Toggle: Tất cả / Đan dược / Dược liệu / Pháp bảo / Bí tịch)
├── Btn_Use      ("Dùng" — dùng đan đang chọn)
└── Btn_Close
```

`SlotPrefab` (tên con **phải đúng** vì script `transform.Find`):
```
Slot
├── Frame  (Image — viền màu phẩm chất)
├── Icon   (Image — sprite ItemSO.icon)
└── Count  (TMP — số lượng, ẩn khi = 1)
+ Button (Raycast Target ✔, Transition: Color Tint)
```

Gắn `InventoryPanelUI` lên Panel_Inventory, kéo: slotPrefab, content = Viewport/Content,
closeButton, useButton (gọi `UseSelected`), stoneText.

> `InventoryPanelUI` đã sinh đúng 60 slot lúc Awake và **chỉ update ô khi dữ liệu đổi** —
> không Instantiate/Destroy mỗi lần mở túi (nguồn giật phổ biến của game mobile).

### B2. Lò đan Bát Quái

```
Canvas/SafeArea/Panel_Alchemy
├── RecipeList (ScrollRect — các nút đan phương)
├── IngredientList (TMP: Quân/Thần/Tá + số lượng có/thiếu, màu đỏ nếu thiếu)
├── FireBar        (Image Filled Horizontal, gradient xanh→vàng→đỏ)
├── PerfectZone    (Image mờ 0.5, neo trong FireBar tại 62% ± window)
├── FireLabel      (TMP: "Lửa nhỏ / Lửa vừa / Lửa lớn")
├── Btn_StartBrew  ("Khai Lò")
└── Btn_Capture    ("NGƯNG ĐAN" — chỉ bật khi đang brew)
```

Gắn `AlchemySystem` lên `=== SYSTEMS ===`.

### B3. Item & Recipe mẫu (gõ tay hoặc copy)

| Item ID | Tên | Loại | Phẩm | Ghi chú |
|---|---|---|---|---|
| `herb_linh_thao` | Linh Thảo | Dược liệu | Phàm | alchemyPotency 12 |
| `herb_ngoc_lo_hoa` | Ngọc Lộ Hoa | Dược liệu | Linh | potency 18 |
| `herb_thanh_moc_tam` | Thanh Mộc Tâm | Dược liệu | Phàm | potency 8 |
| `pill_tu_khi_1` | Tụ Khí Đan | Đan dược | Linh | BoostCultivation +200 |
| `pill_hoi_huyet_1` | Hồi Huyết Đan | Đan dược | Linh | HealHealth 35% |
| `pill_pha_canh` | Phá Cảnh Đan | Đan dược | Huyền | BreakthroughPill |
| `sword_thanh_phong` | Thanh Phong Kiếm | Pháp bảo | Bảo | +12% Công, +3% Tốc, bonusFlyingSwords 1 |
| `treasure_ho_than` | Hộ Thân Ấn | Pháp bảo | Huyền | isGuardianTreasure = true |

Đan phương `Recipe_TuKhiDan`:

```
ingredients:
  [0] herb_linh_thao × 2   role = QuanDuoc
  [1] herb_ngoc_lo_hoa × 1 role = ThanDuoc
  [2] herb_thanh_moc_tam×1 role = TaDuoc
output           : pill_tu_khi_1
requiredPotency  : 30
brewDuration     : 4
perfectWindow    : 0.5
expReward        : 12
```

## [C] Logic & code — ba cơ chế

### C1. Gộp ô & chống tràn

`AddItem` chạy **2 lượt**: (1) gộp vào ô cùng item còn chỗ, (2) mới tìm ô trống.
Trả về **số thực sự thêm** — UI/loot dùng số này để báo "Túi đầy, mất 3 vật phẩm". Không bao giờ
âm thầm mất đồ mà không báo.

### C1b. Phẩm chất của từng ô (Cực/Thượng/Trung/Hạ)

`ItemStack` có thêm field `quality` (0..6, −1 = phẩm mặc định của ItemSO). Nhờ vậy:
- Đan Cực phẩm và Hạ phẩm **không gộp chung ô** (`SameQualityGroup`).
- `ItemSO.ApplyTo(stats, quality)` nhân chỉ số phẳng theo `QualityScale` (Phàm ×1.0 → Tiên ×10.0).
- `AlchemySystem` trả `AlchemyResult.Quality` để `AddItem(..., quality:)` ghi đúng phẩm.
- `InventorySlotUI` hiển thị viền màu theo `QualityColors.Get(stack.ResolveQuality(def))`.

### C1c. Shop linh thạch (`Economy/ShopSystem.cs`)

- Gắn `ShopSystem` vào GameObject system, kéo `InventorySystem` + `GameBalance`.
- `entries[]`: mỗi món có `item`, `basePrice`, `inflationPerPurchase` (0.0–0.15), `stockLimit`
  (−1 = vô hạn, 1 = bí tịch duy nhất), `requiredAlchemyLevel`.
- Giá hiện tại: `basePrice × (1 + inflation × soldCount)` — lạm phát lưu vào save
  (`SaveData.shopSoldCounts`) nên không reset khi mở lại.
- API: `CanBuy(entry, out reason)`, `Buy(entry)`, `Sell(item, count)`, `PriceOf(entry)`.

### C2. Trang bị = Modifier theo nguồn

```csharp
// Khi trang bị (truyền phẩm chất của ô túi để nhân chỉ số phẳng đúng phẩm)
def.ApplyTo(stats, stack.quality);

// Khi tháo: gỡ mọi modifier có Source == ItemSO này
stats.RemoveModifiersFrom(def);
```

Vì sao **không** `stats.ClearModifiers()`? Vì sẽ xoá cả buff đan dược/trận pháp. Gỡ theo nguồn
là **cách duy nhất đúng** khi có nhiều nguồn cộng chỉ số.

### C3. Hỏa hầu — code đã có, chỉ cần UI gọi

```csharp
// AlchemySystem mỗi frame khi đang brew:
FireBar01 = _elapsed / recipe.brewDuration;      // UI: fireBar.fillAmount = alchemy.FireBar01;

// Người chơi bấm:
alchemy.CaptureNow();                            // ghi _capturedTime01

// Kết quả (EvaluateBrew):
fireAccuracy = 1 − |captured − 0.62| / perfectWindow;
qualityScore = potencyRatio × (0.6 + 0.4×fireAccuracy) × (1 + 0.03×(level−1));
```

### C4. Bảng phẩm chất hiển thị

| qualityScore | Nhãn | Màu | Thưởng |
|---|---|---|---|
| ≥ 0.90 | Cực phẩm | Đỏ Thiên phẩm | +1 viên |
| ≥ 0.70 | Thượng phẩm | Tím | — |
| ≥ 0.45 | Trung phẩm | Lam | — |
| ≥ 0.30 | Hạ phẩm | Lục | — |
| < 0.30 | Phế đan | Xám | Mất nguyên liệu |

## [D] Kiểm tra "xong"

- [ ] Nhặt 2 linh thảo vào túi: cùng ô, stack tăng.
- [ ] Túi đầy 60 ô: nhặt thêm → toast "Túi đồ đã đầy!", không crash.
- [ ] Trang bị kiếm: Công tăng đúng 12%, số phi kiếm tăng 1 (nếu có bonus).
- [ ] Tháo kiếm: chỉ số về như trước, **buff đan vẫn còn**.
- [ ] Luyện đan: bấm Khai Lò → thanh chạy 4s → bấm đúng vùng vàng → "Cực phẩm ×2".
- [ ] Thiếu nguyên liệu: nút Khai Lò báo đúng lý do ("Thiếu Linh Thảo (cần 2, có 1)").

---

# GIAI ĐOẠN 7 — UI/UX cổ phong Pixel & Game Feel trên Mobile

## [A] Việc cần làm

1. SafeArea cho mọi dòng máy (đã có script — cần gắn đúng chỗ).
2. Bộ UI "cuộn giấy / thẻ ngọc": thanh HP đỏ, linh lực lam, tu vi vàng-tím.
3. Floating text, hit flash, haptics, camera shake.
4. Typography tiếng Việt có dấu.

## [B] GameObject / Component

### B1. Bộ khung UI chuẩn

```
Canvas (Overlay · 720×1280 · Match 0.5)
└── SafeArea (SafeAreaHandler)
    ├── TopBar
    │   ├── HP_Group  (Image BG + Image Fill (Filled Horizontal) + TMP "1 250/1 250")
    │   ├── MP_Group  (Image BG + Image Fill + TMP)
    │   ├── RealmText (TMP 28sp, phải trên: "Trúc Cơ · Trung kỳ")
    │   └── StageText (TMP 20sp: "Bậc 13/42")
    ├── CultivationBar (Image BG + Image Fill — Gradient vàng→tím)
    │   └── RateText (TMP nhỏ dưới: "+6.1 tu vi/giây (Tĩnh tọa)")
    ├── Btn_Breakthrough (Image + TMP "ĐỘT PHÁ", CanvasGroup để mờ khi chưa đủ)
    ├── Txt_QuestTracker  (TMP canh phải-trên, 3 dòng — xem Giai đoạn 7b)
    ├── Joystick          (VirtualJoystick, nửa trái dưới)
    └── BottomNav (5 nút: Túi Đồ · Luyện Đan · Nhiệm Vụ · Cửa Hàng · Cài Đặt)
```

Gắn `HudController`, kéo đủ 12 field (xem script — có field cho từng thanh).

> **Lưu ý bố cục:** 4 nút chức năng xếp **một hàng ngang** ở đáy phải (mỗi nút 112 px + 8 px
> khoảng cách trên canvas 1080 rộng), nút thứ 5 (Cài Đặt) đặt hàng trên. Nếu dồn cả 5 nút vào
> một hàng sẽ tràn ra ngoài safe area trên máy 18:9.

### B1b. Tracker nhiệm vụ (Giai đoạn 7b — 30 phút)

Panel nhiệm vụ đầy đủ nằm ở file riêng, nhưng **tracker** là thứ quan trọng hơn: nó luôn
hiện trên HUD nên người chơi không bao giờ "quên mất đang làm gì".

```
SafeArea
└── Txt_QuestTracker (TMP, anchor phải-trên, 520×160, canh TopRight, màu #60B28A)
```

Gắn `QuestPanelUI` lên **một object luôn active** (ví dụ `Canvas_HUD/SafeArea`), gán:

| Field | Giá trị |
|---|---|
| `Panel Root` | `Canvas_Quest/Panel_Quest/Content` (hoặc để trống nếu chưa có panel) |
| `Tracker Text` | `Txt_QuestTracker` |
| `Tracker Max Lines` | 3 |

Kết quả hiển thị:

```
▸ Khai mở linh căn  0%
▸ Hái linh thảo  33%
```

Chi tiết đầy đủ: [`10-nhiem-vu-va-scene.md`](10-nhiem-vu-va-scene.md) §10.1.5.

### B2. Thanh máu "thẻ ngọc" — 9-slice chuẩn pixel

1. Vẽ khung 32×32 px: viền vàng 2px, nền ngọc đen 1px trong, viền ngoài cùng 1px tối.
2. Sprite Editor → **Border**: Left 8, Right 8, Top 8, Bottom 8.
3. Image: `Type = Sliced`, `Pixels Per Unit Multiplier = 3` (để khung không quá dày trên màn 720).
4. Image Fill (bên trong): `Type = Filled`, `Fill Method = Horizontal`, màu `#E5484D` (HP) / `#4CC9F0` (MP).

> **Quy tắc 9-slice pixel:** border **phải** là số pixel nguyên và ảnh gốc không bị compress —
> nếu không viền sẽ nhoè. Đặt texture UI trong một atlas riêng có Compression = None.

### B3. Typography tiếng Việt

| Bước | Làm gì |
|---|---|
| 1 | Tải font pixel có đủ dấu Việt: **m5x7**, **Silkscreen** (Google Fonts, hỗ trợ Latin Extended?), hoặc tự vẽ ~60 glyph (ă â đ ê ô ơ ư + dấu) |
| 2 | Kéo TTF vào `Assets/_Project/Art/UI/Fonts` |
| 3 | `Window ▸ TextMeshPro ▸ Font Asset Creator`: **Character Set = Custom Characters**, dán: `` 0123456789AaĂÂBbCcDdĐđEeÊê... (đủ 134 ký tự tiếng Việt) ``, Render Mode = **SDFAA** (không dùng Smooth!), Atlas 1024×1024, Padding 4 |
| 4 | Lưu `Font_CoPhong SDF`, gán vào TMP component |
| 5 | Kiểm tra: chữ "Độ Kiếp Đỉnh phong" không bị ô vuông, dấu không lệch |

> Nếu **không** dùng được Font Asset Creator vì thiếu glyph: dùng **TextMeshPro Dynamic font**
> + TTF gốc — Unity tự sinh glyph runtime. Chậm hơn một chút lần đầu, nhưng chắc chắn hiện đủ dấu.
> Với game có <200 chữ khác nhau, chênh lệch không đáng kể.

### B4. Hit flash sprite (không cần shader)

Cách rẻ nhất — **đổi màu SpriteRenderer** trong 80ms (đã code trong `EnemyAI.OnHitFeedback`):

```csharp
_hitFlashTimer = 0.08f;
bodyRenderer.color = Color.white;        // nháy trắng
// Update lại _originalColor sau khi hết
```

Cách đẹp hơn nếu muốn cả quái có sprite nhiều màu: tạo `HitFlash2D.shader` (URP 2D Sprite Unlit)
với property `_FlashAmount`, dùng MaterialPropertyBlock để set — 0 draw call thêm. Xem khung shader
trong `05-tham-chieu-code.md`.

## [C] Logic & code — game feel có số liệu

| Hiệu ứng | Số liệu "đúng" | Code |
|---|---|---|
| Số sát thương bay | Bay cao 1.2 unit trong 0.9s, alpha tắt nửa sau | `FloatingTextPool` |
| Rung màn hình | Đạo sét: 3px/0.25s · bạo kích: 1px/0.12s | `CameraShaker` |
| Haptic | Bật/tắt trong Settings; rung 1 lần khi kéo joystick vượt deadzone | `VirtualJoystick` |
| Hit-stop | Dừng 0.06s khi bạo kích: `Time.timeScale = 0.05f` rồi trả lại | thêm vào `CameraShaker`/`HitStop.cs` (tuỳ chọn) |
| Nháy sprite | 80ms trắng | `EnemyAI.OnHitFeedback` |
| Trận pháp tĩnh tọa | Loop pixelfx, scale 1, dưới chân | `FxSpawner.SpawnLoopingAt` |

**Quy tắc vàng của game feel mobile:** mỗi hành động của người chơi phải có **3 phản hồi trong 100ms**:
hình (số bay/nháy), âm (click/hit), xúc giác (rung ngắn). Thiếu 1 trong 3 ⇒ game "cảm giác rẻ".
Code hiện tại đã móc sẵn 3 chỗ — chỉ cần gán âm thanh.

### B5. Năm panel + công cụ "có sẵn script" còn lại

| Panel | Script | Gắn ở đâu |
|---|---|---|
| Toast thông báo | `ToastUI` | `Panel_Toast` (CanvasGroup), 3 TMP_Text xếp dọc 1/3 dưới |
| Cài đặt | `SettingsPanelUI` | `Panel_Settings` (CanvasGroup) + 2 Slider + 3 Toggle |
| Treo máy / tự đánh | `AutoBattleController` | Player (cùng CharacterStats); nút "Treo Máy" trên HUD |
| Cửa hàng | `ShopPanelUI` | `Panel_Shop` (CanvasGroup) + `ShopSystem` + slotPrefab |
| Bảng lệnh dev | `DebugConsole` | GameObject `=== DEBUG ===` bất kỳ; chỉ có ở Development Build |

`HudController` đã có field `autoBattleButton` + `autoBattleLabel` — kéo nút vào là xong.
Nó cũng có sẵn `inventoryButton/alchemyButton/settingsButton/shopButton` + 4 field panel:
kéo panel tương ứng vào là **nút mở panel hoạt động ngay**, không cần viết thêm code.

## [D] Kiểm tra "xong"

- [ ] Chạy trên 3 máy khác tỉ lệ (20:9, 19.5:9, 16:9): HUD không bị tai thỏ che, nút không sát mép.
- [ ] Chữ tiếng Việt **có dấu** hiển thị đủ: "Độ Kiếp", "Luyện Hư", "Hỗn Độn Thể".
- [ ] Bấm nút: có âm + rung + hiệu ứng trong 100ms.
- [ ] Profiler: UI Canvas không rebuild mesh mỗi frame (`Canvas.BuildBatch` < 1ms).
- [ ] Bật chế độ treo máy: FPS chuyển 60 → 30, pin tụt chậm hơn rõ rệt (đo 10 phút).

---

# GIAI ĐOẠN 8 — Save/Load mã hoá & tuần tự hoá JSON

## [A] Việc cần làm

1. `SaveManager` lưu toàn bộ tiến trình vào `Application.persistentDataPath`.
2. AES-256 + SHA-256 checksum + ghi nguyên tử + file .bak.
3. AutoSave 60s + khi pause + khi quit.
4. Panel Settings: âm lượng, haptics, battery saver.

## [B] GameObject / Component

```
=== GAME ===  (DontDestroyOnLoad)
├── GameManager   (balance, saveManager, cultivation, inventory, playerStats)
└── SaveManager   (cultivation, inventory, statusEffects, alchemy, settings)

Boot.unity:
  === GAME ===
  Canvas/Overlay (Loading) — 0.5s rồi LoadScene("Cave_Stage")
```

`GameManager.Start()` sẽ gọi `saveManager.LoadGame()` → `cultivation.InitializeFromSave()` →
`inventory.InitializeFromSave()`. **Thứ tự này bắt buộc** — nạp dữ liệu trước, khởi tạo sau.

## [C] Logic & code — định dạng file

```
save_v1.dat
┌──────────────┬──────────────┬──────────────┬───────────────┬──────────────┬──────────────┐
│ "TT01" (4B)  │ version (1B) │ length (4B)  │ AES(payload)  │ SHA-256 (32B)│              │
└──────────────┴──────────────┴──────────────┴───────────────┴──────────────┴──────────────┘
                                              ↑ JSON SaveData     ↑ checksum của payload
```

| Lớp bảo vệ | Chống được gì |
|---|---|
| Magic "TT01" | Mở file linh tinh ⇒ báo lỗi rõ ràng, không crash |
| AES-CBC + PBKDF2 50k vòng + `deviceUniqueIdentifier` | Mở file bằng text editor ⇒ không đọc được; chép save sang máy khác ⇒ không giải mã |
| SHA-256 checksum | Sửa 1 byte ⇒ phát hiện ngay, không load |
| Ghi file .tmp rồi Replace | Tắt app giữa lúc save ⇒ không hỏng file chính |
| File .bak | Nếu file chính hỏng ⇒ tự phục hồi |

**Ví dụ nội dung JSON (sau giải mã):**

```json
{
  "meta": { "version": 1, "createdAtUtcTicks": 638999000000000000,
            "savedAtUtcTicks": 638999123456789012, "saveCount": 42, "playerName": "Đạo Hữu" },
  "cultivation": { "GlobalStage": 13, "CurrentCultivation": 913.4, "HasSpiritRoot": true,
                   "RootQuality": 2, "RootMultiplier": 1.2, "RootPrimary": 1,
                   "RootSecondary": 2, "RootSeed": 187234, "RootDisplayName": "Kim – Mộc · Chân Linh Căn",
                   "ManualMultiplier": 1.3, "Density": 1, "LastActiveUtcTicks": 638999123456789012 },
  "inventory": { "Capacity": 60,
                 "Items": [ {"itemId":"herb_linh_thao","count":14},
                            {"itemId":"pill_tu_khi_1","count":3} ],
                 "SpiritStones": 1870, "EquippedWeaponId": "sword_thanh_phong",
                 "EquippedManualId": "manual_thuong_thanh_kiem_quyet" },
  "effects": { "DaoTam01": 0.35, "DaoThuongRemaining": 0, "GuardianTreasureCount": 2 },
  "alchemy": { "Level": 3, "Exp": 402 },
  "settings": { "masterVolume": 0.8, "hapticsEnabled": true, "batterySaver": false }
}
```

**Vị trí thật trên Android:**

```
/storage/emulated/0/Android/data/<package>/files/save_v1.dat
```
(người dùng không thấy được khi chưa root — thêm một lớp bảo vệ "tự nhiên")

## [D] Kiểm tra "xong"

- [ ] Chơi 2 phút, bấm Home, mở lại: tiến trình còn nguyên (log `SaveReason.AppPause`).
- [ ] Kill app (vuốt khỏi recent apps), mở lại: vẫn còn (đã lưu lúc pause).
- [ ] Dùng `adb shell run-as <package> cat files/save_v1.dat`: thấy rác nhị phân, không đọc được JSON.
- [ ] Sửa 1 byte file save → mở game: báo lỗi "checksum sai", tự load .bak.
- [ ] Xoá .bak + sửa file chính → game tạo save mới, không crash.
- [ ] AutoSave chạy đúng 60s (log mỗi lần lưu).

---

## Bảng ánh xạ: giai đoạn → file code

| Giai đoạn | File chính | File phụ |
|---|---|---|
| 1 | `PlayerController.cs`, `VirtualJoystick.cs`, `SafeAreaHandler.cs` | `CharacterStats.cs` |
| 2 | `RealmSO.cs`, `GameBalance.cs`, `EventBus.cs`, `GameEvents.cs` | `Editor/RealmTableImporter.cs` |
| 3 | `CultivationManager.cs`, `CultivationBalance.cs` | `OfflineReportPanel.cs`, `FxSpawner.cs` |
| 4 | `TribulationStateMachine.cs` | `TribulationHud.cs`, `CameraShaker.cs`, `PlayerStatusEffects.cs` |
| 5 | `FlyingSwordController.cs`, `EnemyAI.cs`, `LootDropper.cs` | `FloatingTextPool.cs` |
| 6 | `InventorySystem.cs`, `AlchemySystem.cs` | `ItemSO.cs`, `RecipeSO.cs`, `ManualSO.cs` |
| 7 | `HudController.cs`, `FloatingTextPool.cs` | `SafeAreaHandler.cs`, `CameraShaker.cs` |
| 8 | `SaveManager.cs` | `GameManager.cs` |

Tiếp: **`05-tham-chieu-code.md`** — API chi tiết của từng script.
