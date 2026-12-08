# CHƯƠNG 2 — MÔI TRƯỜNG UNITY & QUY CHUẨN PIXEL ART

> Mục tiêu: dựng project **đúng ngay từ đầu** để không phải sửa 200 texture về sau.
> Mọi bước dưới đây thực hiện được trên **Unity 6 LTS (6000.0)** và **Unity 2022.3 LTS**;
> chỗ nào khác biệt giữa hai bản đều ghi chú rõ.

---

## 2.1. Cấu hình dự án Unity & Package

### 2.1.1. Phiên bản Unity

| Lựa chọn | Khi nào dùng |
|---|---|
| **Unity 6 LTS (6000.0.x)** ✅ khuyến nghị | Dự án mới, muốn 2D Renderer mới nhất, URP 17, build tool mới |
| Unity 2022.3 LTS | Máy cấu hình thấp, hoặc cần tương thích plugin cũ |
| Tránh | Bản Tech Stream (2023.x, 6000.1+) cho dự án sắp ship |

### 2.1.2. Module cần cài (Unity Hub → Installs → Add modules)

```
✔ Android Build Support
    ✔ Android SDK & NDK Tools
    ✔ OpenJDK
✔ Windows/Mac Build Support (để test nhanh trên PC)
```

Nếu Unity báo lỗi SDK khi build: mở **Preferences → External Tools → Android**,
bấm *Install with Unity (recommended)* — đừng dùng SDK Android Studio trừ khi bạn biết mình làm gì.

### 2.1.3. Project template

Tạo project bằng template **2D (URP)** — template này có sẵn:
- `UniversalRenderPipelineAsset` + `Renderer2D` (2D Renderer)
- Camera Orthographic
- Light2D đã cấu hình

Nếu đã lỡ tạo template **2D (Built-in)**: mở **Window → Package Manager**, cài `Universal RP`,
rồi **Assets → Create → Rendering → URP Asset (with 2D Renderer)**, gán vào *Project Settings → Graphics*.

### 2.1.4. Danh sách package bắt buộc

**Window → Package Manager → Unity Registry**, cài:

| Package | Phiên bản gợi ý | Vì sao bắt buộc |
|---|---|---|
| `Universal RP` | 17.x (U6) / 14.x (2022.3) | 2D Lights cho linh thạch phát sáng, sét, kiếm khí |
| `2D Pixel Perfect` | 5.x | Giữ pixel sắc nét trên mọi tỉ lệ màn hình Android |
| `2D Tilemap Editor` | built-in | Vẽ map |
| `2D Tilemap Extras` | 3.x | `RuleTile` tự nối địa hình (núi, sông, sân) |
| `TextMeshPro` | built-in | Font tiếng Việt có dấu, sắc nét |
| `Input System` | 1.7+ | Đa chạm cảm ứng (EnhancedTouch) |
| `2D Sprite` | built-in | Sprite Editor, atlas |
| `2D Animation` *(tuỳ chọn)* | 10.x | Nếu muốn rig xương cho nhân vật |
| `Cinemachine` *(tuỳ chọn)* | 3.x | Camera follow mượt cho chế độ bí cảnh |

**KHÔNG cần cho MVP:** Addressables (Resources đủ cho <50MB), DOTween (code tự làm hiệu ứng),
Odin Inspector, PlayFab, Firebase.

### 2.1.5. Player Settings "đúng ngay" (chi tiết build ở Chương 7)

```
Project Settings → Player → Android
  Company Name        : TenStudio
  Product Name        : Tu Tien Pixel
  Package Name        : com.tenstudio.tutienpixel
  Version             : 0.4.0        ← đã đặt sẵn trong ProjectSettings.asset
  Bundle Version Code : 4            ← tăng 1 mỗi lần upload Play
  Minimum API Level   : Android 7.0 (API 24)
  Target API Level    : Automatic (highest installed)   ← Google Play bắt buộc
  Scripting Backend   : IL2CPP
  Target Architectures: ✔ ARM64   ✔ ARMv7   (dev: cả hai; khi publish: chỉ ARM64)
  Api Compatibility   : .NET Standard 2.1
  Strip Engine Code   : ✔
  Managed Stripping   : Medium
```

> **Không muốn gõ tay?** Menu `Tu Tiên ▸ 7d. Kiểm tra cấu hình build` sẽ đặt + kiểm tra
> toàn bộ các giá trị trên bằng API. Xem `11-build-apk-khong-can-unity.md` nếu máy chưa có Unity.

```
Project Settings → Quality (Android)
  Texture Quality     : Full Res
  VSync Count         : Don't Sync          ← dùng Application.targetFrameRate
  Anti Aliasing       : Disabled            ← pixel art KHÔNG khử răng cưa
  Shadows             : Disabled (2D)
  Resolution Scaling  : 1.0
```

---

## 2.2. Quy chuẩn Nghệ thuật Pixel Art (Pixel Consistency)

### 2.2.1. PPU — Pixels Per Unit

**Chọn `PPU = 16` cho toàn dự án.** Lý do:

| | PPU 16 | PPU 32 |
|---|---|---|
| 1 unit = | 16 px | 32 px |
| Nhân vật 16×24 px | 1.0 × 1.5 unit | 0.5 × 0.75 unit |
| Tile 16×16 | 1 unit | 0.5 unit |
| Di chuyển 3.2 unit/s | 51.2 px/s | 102.4 px/s |
| Số tile quanh nhân vật trên map 320×180 | 20×11 tile | 20×11 tile (cùng) |

Cả hai đều đúng về mặt toán; **PPU 16** dễ nhớ hơn (1 tile = 1 unit) và khớp mặc định của
`PixelPerfectCamera` khi reference 320×180. **Không trộn PPU** trong một project — mọi texture
phải cùng 16, nếu asset gốc 32px thì phóng to ×2 trước khi import.

### 2.2.2. Kích thước chuẩn

| Loại | Kích thước | Ghi chú |
|---|---|---|
| Tile nền | **16×16** | Ground / Water / Cliff / Path |
| Tile trang trí | 16×16 (có thể 16×32) | Cây, cột đá, bụi cỏ |
| Nhân vật chính | **16×24** hoặc 32×32 | 16×24 đủ chi tiết, dễ animate 4 hướng |
| Yêu thú nhỏ | 16×24 | Lang, thỏ yêu, dơi… |
| Yêu thú trung | 32×32 | Hổ yêu, heo rừng |
| Boss / Yêu Vương | **64×64** hoặc 96×96 | 1 khung = 4×4 tile |
| Phi kiếm | 16×8 | Bay ngang, xoay theo quỹ đạo |
| Icon đan dược / pháp bảo | **16×16** hoặc 24×24 | Trong túi 60 ô, icon 24px hiển thị 48dp (×2) hoặc 72dp (×3) tuỳ UI |
| Hiệu ứng pixelfx (lôi, trận pháp) | 80×128 … 288×264 | Có sẵn, giữ nguyên kích thước gốc |
| UI 9-slice (khung giấy) | 32×32 (viền 8px) | Kéo giãn bằng Sprite Border |

### 2.2.3. Texture Import Settings chuẩn (**bắt buộc** cho mọi file pixel art)

Chọn texture → Inspector:

```
Texture Type              : Sprite (2D and UI)
Sprite Mode               : Single (nhân vật/icon) | Multiple (sprite sheet)
Pixels Per Unit (PPU)     : 16
Mesh Type                 : Tight (nhân vật) | Full Rect (UI, hiệu ứng)
Extrude Edges             : 0
▼ Advanced
  Wrap Mode               : Clamp
  Filter Mode             : Point (no filter)      ← BẮT BUỘC
  Aniso Level             : 0
▼ Compression
  Compression             : None                    ← nếu <2048px
                            (ASTC 4×4 nếu atlas >2048px, xem Chương 6)
  Use Crunch Compression  : Off
  Max Size                : 2048 (atlas lớn) | 512 (icon)
▼ Generate Mip Maps       : OFF (2D top-down không cần; bật nếu có zoom xa)
▼ Alpha Is Transparency   : ON (nếu dùng UI sprite)
```

**Tự động hoá:** tạo `Preset` từ một texture đã cấu hình đúng, rồi:
`Project Settings → Preset Manager → Add Default Preset` cho `TextureImporter` trong thư mục `Assets/_Project/Art`.
Từ đó mọi file mới trong thư mục này tự áp đúng.

**Kiểm tra:** chọn texture, xem trước ở chế độ *Compressed* (nút nhỏ trong cửa sổ Preview) —
nếu thấy viền nhoè hoặc răng cưa màu ⇒ đang bị compressed/filter sai.

### 2.2.4. Pixel Perfect Camera

Chọn **Main Camera** → **Add Component → Pixel Perfect Camera**.

**Cấu hình màn hình ngang — dùng cho khung "sân khấu" 16:9:**

```
Assets Pixels Per Unit      : 16
Reference Resolution        : 320 × 180
Upscale Render Texture      : ✔
Pixel Snapping              : ✔
Crop Frame                  : ✔  Windowbox
Stretch Fill                : ✘
```

**Cấu hình màn hình dọc — dùng cho UI dọc / camera phụ:**

```
Reference Resolution        : 180 × 320
Crop Frame                  : ✔  Pillarbox (nếu phủ cả màn hình dọc)
```

**Vì sao bật `Upscale Render Texture`?**
Màn hình điện thoại thực (1080×2400) không chia hết cho 320×180. Bật lên, game render vào
RT 320×180 rồi phóng to bằng điểm ảnh (nearest) ⇒ **không pixel nào bị nửa nọ nửa kia**.
Tắt đi thì Unity dùng canvas world-space + snapping, đôi khi vẫn lệch 1px ở mép.

**Vì sao `Crop Frame = Windowbox` (ngang)?**
Giữ đúng 16:9 để người chơi thấy **toàn bộ khu vực quan trọng**; phần thừa trên dưới/trái phải
được phủ bằng khung UI (viền vàng, logo tông môn, nền tối) — đồng thời là nơi đặt
thanh HP/MP/joystick mà **không che gameplay**. Lưu ý: `Crop Frame` với Windowbox tạo viền đen;
nếu muốn "tràn" hoàn toàn, dùng `Stretch Fill` + thiết kế art có vùng an toàn 16:9.

### 2.2.5. Bảng "safe zone" cho 3 tỉ lệ màn hình phổ biến

| Tỉ lệ | Ví dụ | Vùng 16:9 neo giữa | Nguy cơ |
|---|---|---|---|
| 20:9 | Samsung A54, Xiaomi | dư trái/phải 15% mỗi bên | Joystick quá sát mép |
| 19.5:9 | iPhone-like Android | dư ~12% mỗi bên | Tai thỏ che HUD |
| 4:3 | Tablet cũ | thiếu ngang | Cắt nhân vật nếu Cap Frame |

⇒ **Quy tắc:** mọi UI tương tác nằm trong **80% giữa** của safe area; dùng `SafeAreaHandler.cs`
để tự né tai thỏ (xem Giai đoạn 7).

---

## 2.3. Kiến trúc thư mục dự án

```
Assets/
└── _Project/                        ← dấu "_" để nằm trên cùng
    ├── Art/
    │   ├── Characters/
    │   │   ├── Player/              player_idle_*.png, player_walk_*.png
    │   │   └── NPC/
    │   ├── Enemies/
    │   │   ├── Common/              lang_01.png …
    │   │   └── Boss/
    │   ├── Tiles/
    │   │   ├── Ground/              ground_grass_16.png …
    │   │   ├── Nature/
    │   │   └── Structures/
    │   ├── VFX/
    │   │   ├── Sword/               phi kiếm, kiếm khí
    │   │   ├── Spell/               thần thông
    │   │   └── Pixelfx/ → (link mềm tới Resources/Atlas, xem dưới)
    │   ├── UI/
    │   │   ├── Frames/              khung giấy, thẻ ngọc 9-slice
    │   │   ├── Icons/
    │   │   └── Fonts/
    │   ├── Generated/               ← output của tools/sync-fx.mjs (nếu muốn ngoài Resources)
    │   └── Palettes/                bảng màu .aseprite, .txt
    ├── Audio/
    │   ├── Music/                   loop 60–90s, OGG Vorbis, ~96kbps
    │   └── SFX/                     WAV 44.1kHz 16-bit, ngắn <1s
    ├── Prefabs/
    │   ├── Player/
    │   ├── Enemies/
    │   ├── VFX/
    │   ├── Items/
    │   └── UI/
    ├── Resources/                   ← CHỈ asset cần load bằng string
    │   ├── Atlas/                   FxLightningStrike.png/.json … (11 hiệu ứng)
    │   ├── Data/                    GameBalance.asset, bang-canh-gioi.csv,
    │   │                            Realm_0_PhamNhan.asset … Realm_9_DoKiep.asset
    │   └── FxIndex.json
    ├── Scenes/
    │   ├── Boot.unity               load save, hiện OfflineReport
    │   ├── MainMenu.unity
    │   ├── Cave_Stage.unity         "sân khấu" chính (UI dọc)
    │   ├── SecretRealm_01.unity     map ARPG (joystick)
    │   └── Test/
    ├── ScriptableObjects/
    │   ├── Realms/                  (import từ CSV — thực tế nằm trong Resources/Data)
    │   ├── Items/
    │   ├── Manuals/
    │   ├── Recipes/
    │   ├── SpiritRoots/
    │   └── Enemies/
    ├── Scripts/                     ← namespace TuTien
    │   ├── Core/                    GameEnums, GameEvents, EventBus, ElementRules,
    │   │                            GameBalance, GameManager
    │   ├── Data/                    RealmSO, SpiritRootSO, ItemSO, ManualSO, RecipeSO
    │   ├── Stats/                   (CharacterStats nằm ở Combat/)
    │   ├── Cultivation/             CultivationBalance, CultivationManager, TribulationStateMachine
    │   ├── Combat/                  CharacterStats, FlyingSwordController, EnemyAI, LootDropper
    │   ├── Player/                  PlayerController, PlayerStatusEffects
    │   ├── Input/                   VirtualJoystick
    │   ├── Inventory/               InventorySystem
    │   ├── Alchemy/                 AlchemySystem
    │   ├── UI/                      HudController, SafeAreaHandler, FloatingTextPool, OfflineReportPanel, TribulationHud
    │   ├── Effects/                 ObjectPooler, UnityFxLoader, FxSpawner, CameraShaker
    │   └── Save/                    SaveManager
    ├── Editor/                      RealmTableImporter, TuTienValidators
    ├── Shaders/                     HitFlash2D.shader (tuỳ chọn)
    └── Settings/                    URP assets, Input Actions, Presets
```

### 2.3.1. Quy tắc đặt tên

| Loại | Mẫu | Ví dụ |
|---|---|---|
| Script C# | `PascalCase.cs` | `CultivationManager.cs` |
| ScriptableObject | `Loại_Tên.asset` | `Realm_5_HoaThan.asset`, `Item_pill_tu_khi_1.asset` |
| Sprite nhân vật | `entity_action_facing_index` | `player_walk_down_02.png` |
| Sprite sheet pixel art | `name.png` (không số) | `lang_01.png` |
| Prefab | `PascalCase.prefab` | `YeuThuLang.prefab` |
| Scene | `PascalCase.unity` | `Cave_Stage.unity` |
| Audio | `category_action_variant` | `sfx_thunder_01.wav` |
| Item ID (trong save) | `snake_case`, **không bao giờ đổi** | `pill_tu_khi_1` |

### 2.3.2. Quy tắc `Resources` (quan trọng cho size APK)

- `Resources/` **chỉ chứa** thứ cần load bằng chuỗi: 11 hiệu ứng pixelfx, `GameBalance.asset`,
  10 `RealmSO`, `FxIndex.json`.
- **Không** bỏ toàn bộ tile/prefab vào `Resources` — Unity sẽ nhét hết vào APK dù không dùng,
  không strip được, làm APK phình 2–3 lần.
- Các asset khác tham chiếu qua ScriptableObject/prefab (Unity tự kéo theo dependency).

---

## 2.4. Lấy sprite hiệu ứng từ pixelfx (repo này) — quy trình có sẵn

Repo này **chính là** thư viện hiệu ứng pixel code-driven `pixelfx`. Với game Tu Tiên, ta dùng nó như
"công cụ tạo sprite sheet": chạy bằng Node, xuất PNG lưới + JSON Aseprite, nạp vào Unity bằng code.

### 2.4.1. Chạy script đồng bộ

```bash
# Đứng ở gốc repo
node tutien/tools/sync-fx.mjs
```

Kết quả (đã có sẵn trong repo này — 11 hiệu ứng, 5,2 MB):

| File | Frame | Kích thước sheet | Dùng cho |
|---|---:|---|---|
| `FxLightningStrike.png` | 91 | 2640×2376 (11 cột) | Đạo sét giáng trong độ kiếp |
| `FxStormCloud.png` | 90 loop | 2016×1056 (12 cột) | Kiếp vân tụ hội |
| `FxMagicCircleCast.png` | 118 | 2400×2200 (12 cột) | Trận pháp tĩnh tọa / tụ linh |
| `FxBlessing.png` | 90 loop | 960×1536 | Hào quang khi thăng cảnh giới |
| `FxCoinSpin.png` | 48 loop | 448×336 | Linh thạch rơi (dùng pool) |
| `FxLevelUp.png` | 97 | 1584×1242 | Popup đột phá thành công |
| `FxSwordSlash.png` | 24 | 816×624 | Kiếm khí chém (skill) |
| `FxFireBreath.png` | 45 loop | 960×696 | Hỏa hệ thần thông |
| `FxIceLance.png` | 24 loop | 2112×768 | Băng hệ thần thông |
| `FxHeal.png` | 58 | 800×1040 | Hồi huyết đan |
| `FxEnergyDisc.png` | 15 loop | 1800×780 | Đạn linh lực của quái |

Kèm `Resources/FxIndex.json` mô tả fps, kích thước frame, pivot (điểm neo = chân nhân vật).

**Gọi bằng tên nào?** `UnityFxLoader` tra index theo **cả `name` (tên asset, ví dụ `FxLightningStrike`)
và `id` (pixelfx id, ví dụ `lightning/lightning-strike`)**. Trong Inspector nên dùng tên asset
(`FxLightningStrike`) vì ngắn và không có dấu `/` — tránh gõ sai.

> **Kích thước sheet 2640×2376 > giới hạn 4096?** Không: 2640 < 4096 nên OK. Nhưng texture này
> chiếm 2640×2376×4 = 25 MB RAM khi không nén — đó là lý do phải **ASTC 4×4** (còn ~6 MB) và chỉ
> giữ những hiệu ứng thực dùng. Một hiệu ứng 11–25 MB RAM × 11 = quá tải máy 4GB nếu không nén.

### 2.4.2. Thêm hiệu ứng khác

```bash
# Ví dụ dùng kiếm khí và đạn linh lực cho combat
node tutien/tools/sync-fx.mjs melee/sword-slash projectiles/energy-disc
# → Assets/_Project/Resources/Atlas/FxSwordSlash.png + FxEnergyDisc.png
```

Script tự sinh entry trong `FxIndex.json`, và `UnityFxLoader.GetSprites("melee/sword-slash")`
hoặc `("FxSwordSlash")` đều tìm được.

> Danh sách 244 hiệu ứng: `docs/CATALOG.md`; tìm theo từ khoá: `node tools/list.mjs slash`.
> Tất cả đều **MIT license**, dùng thương mại được (xem `NOTICE.md`).

### 2.4.3. Import texture hiệu ứng — lưu ý riêng

Vì sheet rất lớn (2640×2376) và ta **cắt frame bằng code** (`Sprite.Create`), cần:

```
Texture Type        : Default            ← KHÔNG phải Sprite! Ta tự cắt bằng code
sRGB                : ✔
Filter Mode         : Point
Compression         : None               ← hoặc ASTC 4×4 nếu APK quá lớn
Non-Power of 2      : None
Read/Write Enabled  : ✔                  ← bắt buộc để Sprite.Create đọc pixel
Generate Mip Maps   : ✘
Max Size            : 4096
```

`UnityFxLoader` cũng tự ép `filterMode = Point` sau khi load để phòng import sai.

---

## 2.5. Checklist chương 2

- [ ] Unity 6 LTS (hoặc 2022.3 LTS) + Android module đã cài
- [ ] Template **2D (URP)**, đã cài 6 package bắt buộc
- [ ] `PPU = 16` mọi texture, preset import đã đặt
- [ ] `PixelPerfectCamera` cấu hình 320×180, Upscale Render Texture ✔
- [ ] Player Settings: IL2CPP/ARM64/API24, Anti-Aliasing tắt
- [ ] Cây thư mục `Assets/_Project/…` đã tạo (dùng menu `Tu Tiên ▸ 3. Tạo Folder Chuẩn`)
- [ ] Chạy `node tutien/tools/sync-fx.mjs` → 11 file + FxIndex.json trong `Resources/Atlas`

Tiếp: **`03-so-lieu.md`** — toàn bộ con số, công thức và mô phỏng.
