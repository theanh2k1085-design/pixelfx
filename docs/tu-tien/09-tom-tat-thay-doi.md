# TÓM TẮT THAY ĐỔI CODE — 2 đợt (hoàn thiện gameplay + nhiệm vụ/scene)

Tài liệu gốc: `docs/tu-tien/README.md` (mục lục).
File này ghi lại **những gì đã thay đổi trong `Scripts/` ở đợt cuối**, để bạn đọc nhanh
mà không phải so lại từng file.

> ⚠️ Toàn bộ C# vẫn **chưa được biên dịch** (máy này không có Unity). Hãy làm theo
> [`04-lo-trinh-8-giai-doan.md`](04-lo-trinh-8-giai-doan.md) — mỗi giai đoạn đều có mục
> "Checklist xong" để phát hiện lỗi biên dịch sớm.

---

## 1. Lỗi logic đã sửa (quan trọng)

| # | File | Vấn đề | Cách sửa |
|---|---|---|---|
| 1 | `Cultivation/CultivationManager.cs` | Ải lớn bị kiểm tra trên **bậc hiện tại** thay vì bậc kế tiếp → không bao giờ mở độ kiếp | `TryBreakthrough()` lấy `balance.ResolveStage(globalStage + 1)` rồi mới xét `isMajorGate` |
| 2 | `Cultivation/CultivationManager.cs` | Offline tự động vượt ải lớn (người chơi ngủ dậy đã qua Trúc Cơ) | Offline dừng ở `RequiredCultivation`, không `ApplyStageUp()` qua ải |
| 3 | `Cultivation/TribulationStateMachine.cs` | Chưa dùng `baseSuccessRate` của RealmSO — độ kiếp chỉ dựa vào máu | Cuối chuỗi sét: roll `BreakthroughChance(base, Đạo Tâm, đan)`; máu <15% ⇒ −10% |
| 4 | `Cultivation/TribulationStateMachine.cs` | `using UnityEngine.Rendering.Universal` cứng ⇒ project Built-in không compile | Đọc/ghi `intensity` qua `GetComponent("Light2D")` + reflection (chạy cả 2 pipeline) |
| 5 | `Inventory/InventorySystem.cs` | Đan Cực phẩm và Hạ phẩm gộp chung 1 ô, mất phẩm chất | `ItemStack.quality` + `SameQualityGroup()` |
| 6 | `Alchemy/AlchemySystem.cs` | Không trả phẩm chất ra ngoài | `AlchemyResult.Quality` (0..6) → `ItemStack.quality` |
| 7 | `UI/AlchemyPanelUI.cs` | Gọi API không tồn tại (`TryStartBrew`, `CaptureFireMoment`, `EventBus.AlchemyFinished`, `result.OutputName`) | Đổi sang `StartBrew`, `CaptureNow`, `EventBus.AlchemyCompleted`, tra `GameBalance.GetItem()` |
| 8 | `Input/VirtualJoystick.cs` | Tay cầm lệch khi background có anchor khác 0.5 | `SetHandle()` cộng `background.rect.center`; `OnEnable` reset đúng tâm |
| 9 | `Combat/FlyingSwordController.cs` | `GetComponent` mỗi frame | cache `_autoBattle` trong `Awake` |
| 10 | `Save/SaveManager.cs` | Giá shop reset mỗi phiên (exploit mua rẻ) | `SaveData.shopSoldCounts` + capture/restore trong `CaptureData`/`ApplyToSystems` |
| 11 | 5 singleton | Enter Play Mode (domain reload tắt) giữ `Instance` đã chết | `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` reset |
| 12 | `Cultivation/TribulationStateMachine.cs` | Cờ `_forcedFailure` sót từ lần độ kiếp trước → lần sau tự thất bại | Reset về `false` ở `Begin()` |
| 13 | `Data/ManualSO.cs` | `fxId` mặc định `lightning/chain-lightning` — id này **không có** trong 11 sheet đã sync ⇒ không có hiệu ứng | Đổi mặc định sang `FxLightningStrike` |

## 2. File mới (đợt này)

| File | Dòng | Vai trò |
|---|---:|---|
| `UI/InventoryPanelUI.cs` | ~230 | Panel túi đồ 60 ô: sinh slot 1 lần, chỉ update ô đổi, lọc theo loại, dùng/trang bị |
| `UI/AlchemyPanelUI.cs` | ~230 | Panel luyện đan: danh sách đơn, thanh hỏa hầu, vùng vàng, popup kết quả |
| `UI/SettingsPanelUI.cs` | ~110 | Âm lượng, haptics, tiết kiệm pin (30 FPS), tự tu offline |
| `UI/ToastUI.cs` | ~140 | Toast trượt lên, pool 3 label, chống spam, không cấp phát khi Update |
| `Combat/AutoBattleController.cs` | ~170 | "Treo máy": quét mục tiêu mỗi 0.25 s, bắn skill công pháp, tự tắt khi độ kiếp |
| `Economy/ShopSystem.cs` | ~160 | Shop linh thạch: lạm phát giá, giới hạn tồn kho, bán lại |
| `UI/ScreenFader.cs` | ~150 | Fade/chuyển scene, flash đen, chạy unscaled (pause vẫn fade) |
| `World/HerbPickup.cs` | ~100 | Linh thảo ngoài map: hái bằng nút Tương Tác, respawn 90 s |
| `World/ScenePortal.cs` | ~80 | Cổng bí cảnh: lưu game → fade → load scene |
| `UI/ShopPanelUI.cs` | ~180 | Panel cửa hàng: dựng slot 1 lần, mua/bán, chống đệ quy khi event phát từ Button |
| `Core/DebugConsole.cs` | ~150 | Bảng lệnh dev (3 ngón chạm / phím `~`), chỉ tồn tại ở Development Build |
| `Editor/ContentSeeder.cs` | ~415 | Menu **Tu Tiên ▸ 5**: sinh 8 ItemSO + 3 ManualSO + 3 RecipeSO + đồ tân thủ |

## 3. Nâng cấp API có sẵn

- `CultivationManager.UpgradeCost(int)` / `UpgradeSuccessChance(int)` / `TryUpgradeWeapon(int, out int, out string)`
  — công thức `50 × 1.55^(n−1)`, tỉ lệ `max(0.35, 0.95 − 0.04(n−1))`, +3% ATK/+2% DEF mỗi cấp.
- `AlchemySystem.PerfectZoneCenter` / `PerfectZoneRadius` / `RemainingSeconds` / `CanCaptureNow` / `Recipes`
  — để `AlchemyPanelUI` vẽ thanh và bật nút mà **không cần tự tính lại**.
- `GameManager.Alchemy` — cache `FindObjectOfType` 1 lần (không gọi mỗi frame).
- `ObjectPooler.GetPrefab(key)` + `PrefabRegistry` — cho `LootDropper` spawn hiệu ứng rơi theo ID.
- `LootDropper.dropFxPrefab` + `groundLifetime` — rơi có hiệu ứng, tự despawn.
- `HudController.autoBattleButton` / `autoBattleLabel` — nút Treo Máy.

## 4. Hiệu ứng pixelfx: 11 sheet (5,2 MB)

`tutien/tools/sync-fx.mjs` dựng lại **toàn bộ** `FxIndex.json` từ các `.png` đang có trong
`Resources/Atlas`, nên chạy nhiều lần với danh sách khác nhau không làm mất entry.

| Asset | pixelfx id | Frame | Dùng cho |
|---|---|---:|---|
| `FxLightningStrike` | `lightning/lightning-strike` | 91 | Đạo sét trong độ kiếp |
| `FxStormCloud` | `lightning/storm-cloud` | 90 loop | Kiếp vân |
| `FxMagicCircleCast` | `arcane/magic-circle-cast` | 118 | Trận pháp tĩnh tọa |
| `FxBlessing` | `holy/blessing` | 90 loop | Hào quang thăng cảnh |
| `FxCoinSpin` | `pickups/coin-spin` | 48 loop | Linh thạch rơi |
| `FxLevelUp` | `ui/level-up` | 97 | Popup đột phá |
| `FxSwordSlash` | `melee/sword-slash` | 24 | Kiếm khí |
| `FxFireBreath` | `fire/fire-breath` | 45 loop | Hỏa hệ |
| `FxIceLance` | `ice/ice-lance` | 24 loop | Băng hệ |
| `FxHeal` | `holy/heal` | 58 | Hồi huyết |
| `FxEnergyDisc` | `projectiles/energy-disc` | 15 loop | Đạn quái |

## 4b. Ba file "thế giới" làm map có việc để làm

Trước đợt này, map chỉ có quái và lò đan — thiếu vòng lặp "đi hái thuốc". Ba file mới vá đúng lỗ hổng đó:

1. `HerbPickup` — đặt 20–30 cây thảo quanh động phủ; respawn 90 s nên **không cạn tài nguyên**.
2. `ScenePortal` — nối `Cave_Stage` ⇄ `SecretRealm_01`; tự lưu trước khi chuyển cảnh.
3. `ScreenFader` — **không có nó** thì chuyển cảnh trông như game bị treo 1 giây.

Cả ba dùng chung `IInteractable` đã có trong `PlayerController` (`Interact(GameObject interactor)`),
nên nút **Tương Tác** trên HUD hoạt động với cả hái thảo lẫn cổng bí cảnh mà không cần code thêm.

> Đã thêm hướng dẫn gắn nhanh vào **Giai đoạn 1** của `04-lo-trinh-8-giai-doan.md`
> (mục "Thêm map có việc để làm ngay từ giai đoạn này").

## 4c. Công cụ Editor: từ "0 asset" đến "chơi được" trong 2 cú bấm

Trước đợt này, `GameBalance.items/manuals/recipes` là **mảng rỗng** — chạy game sẽ thấy túi đồ
trống, lò đan không có đan phương, shop không có hàng. `ContentSeeder` giải quyết:

| Menu | Việc |
|---|---|
| **Tu Tiên ▸ 1** | CSV → 10 RealmSO + CultivationBalance + GameBalance |
| **Tu Tiên ▸ 5** | 8 ItemSO (3 dược liệu, 3 đan, 2 pháp bảo) + 3 ManualSO + 3 RecipeSO + 3 vật phẩm tân thủ |
| **Tu Tiên ▸ 2** | Validate: bắt cảnh giới thiếu, item trùng ID, recipe trỏ item rỗng… |
| **Tu Tiên ▸ 5b** | Xoá sạch nội dung mẫu (có hộp thoại xác nhận) |
| **Tu Tiên ▸ 5c** | 7 `QuestSO` nối chuỗi tân thủ + gán vào `GameBalance.quests` |
| **Tu Tiên ▸ 5d** | Xoá nhiệm vụ do seeder tạo |
| **Tu Tiên ▸ 6** | **Sinh scene chơi được** (`PlayableSceneBuilder`, 2.204 dòng) |
| **Tu Tiên ▸ 6b** | Sinh scene ở thư mục tuỳ chọn |

`DebugConsole` bù phần còn lại: test trên máy thật cần cộng tiền/nhảy bậc mà không có Console —
chạm 3 ngón là mở. Toàn bộ nằm trong `#if DEVELOPMENT_BUILD || UNITY_EDITOR`, nên **bản release
không chứa** (không thể bị lợi dụng).

---

## 4d. ĐỢT 2 — Hệ nhiệm vụ & sinh scene

### 4d.1. File mới (đợt 2)

| File | Dòng | Nội dung |
|---|---|---|
| `Scripts/Data/QuestSO.cs` | ~160 | `QuestObjectiveType` (7), `QuestObjective`, `QuestReward`, `QuestCategory`, `QuestSO` + `Validate()` |
| `Scripts/Core/QuestManager.cs` | ~575 | Singleton, 5 event hook, cộng dồn, hoàn thành, thưởng, save/load, `DebugDumpState()` |
| `Scripts/UI/QuestPanelUI.cs` | ~330 | Panel + tracker HUD; tách host/content để tracker chạy khi panel đóng |
| `Scripts/UI/SimpleButtonTint.cs` | ~70 | Phản hồi chạm (nhún + đổi màu) cho nút tự sinh |
| `Editor/PlayableSceneBuilder.cs` | 2.204 | Sinh scene ~120 GameObject + gán reference bằng `SerializedObject` |
| `Editor/QuestSeeder.cs` | ~186 | 7 nhiệm vụ tân thủ nối chuỗi |

### 4d.2. File sửa (đợt 2)

| File | Thay đổi |
|---|---|
| `Core/EventBus.cs` | +4 event (`QuestAccepted`, `QuestProgressChanged`, `QuestCompleted`, `QuestListChanged`) + 4 `Raise*` + `ResetAll()` gỡ |
| `Core/GameBalance.cs` | +`public QuestSO[] quests` (registry nhiệm vụ) |
| `Core/GameManager.cs` | +`questManager` field, `Quests` property, tự tìm, gọi `InitializeFromSave()` **sau** save/cultivation/inventory |
| `Save/SaveManager.cs` | +`SaveData.quests`; `CaptureData()` chụp; `ApplyToSystems()` nạp **trước** cultivation |
| `Cultivation/CultivationManager.cs` | +hook `ReportMeditationSecond()` mỗi **giây** khi thiền (không phải mỗi frame) |
| `UI/HudController` | (không sửa) — nút NHIỆM VỤ nối trực tiếp `onClick` trong builder |

### 4d.3. Sáu lỗi "âm thầm" phát hiện & sửa khi viết scene builder

Đây là giá trị lớn nhất của đợt này — mỗi lỗi đều **không gây lỗi biên dịch**, chỉ gây hành vi sai:

| # | Lỗi | Triệu chứng | Sửa |
|---|---|---|---|
| 1 | Sprite từ `new Texture2D()` là object runtime, không GUID | Lưu scene → mở lại: hình biến mất | Ghi PNG + `ImportAsset` + `LoadAssetAtPath` |
| 2 | Layer chưa khai báo → `NameToLayer` trả −1 | Kiếm bay không đánh, nút Tương Tác không hiện | `EnsureLayers()` ghi vào TagManager |
| 3 | `Image.Type.Filled` bỏ qua `fillAmount` khi `sprite == null` | Thanh máu/tu vi đầy 100% vĩnh viễn | Gán `UiSprite` 8×8 trắng |
| 4 | Tắt cả panel → `OnEnable` không chạy | Bảng offline/độ kiếp/tracker im lặng | Host active, chỉ ẩn `Content` con |
| 5 | `AddComponent<CanvasGroup>()` lần 2 | Unity error + trả `null` | `GetComponent` thay vì `Add` |
| 6 | `enumValueIndex` vs `intValue`; `intValue` cho field `long` | Tràn số `lastActiveUtcTicks`; enum lệch nếu có giá trị âm | Dùng `intValue` cho enum, `longValue` cho `long` |

### 4d.4. Tài liệu mới

| File | Nội dung |
|---|---|
| `10-nhiem-vu-va-scene.md` | 735 dòng: hệ nhiệm vụ + scene builder, đủ chuỗi 5 bước |
| `05-tham-chieu-code.md` §4.12–4.13 | API nhiệm vụ + giải thích 6 lỗi |
| `README.md` | Bắt đầu nhanh 8 bước (thêm bước 5c và 6) |

Đọc chi tiết: **[`10-nhiem-vu-va-scene.md`](10-nhiem-vu-va-scene.md)**.

---

## 4e. ĐỢT 3 — "Máy không có Unity vẫn ra APK"

### 4e.1. Vấn đề

Yêu cầu: *"Máy không có Unity, làm tiếp và biến thành APK."*

Hai rào chắn thật:

1. **Repo chưa phải Unity project.** Trước đợt này chỉ có `Assets/_Project/` — muốn mở phải
   "tạo project 2D URP mới rồi copy Assets vào", tức là **vẫn phải có Unity**. Vòng luẩn quẩn.
2. **APK là đầu ra của Unity + Android SDK.** Không có bộ công cụ đó thì không ai tạo được
   `.apk` thật — kể cả AI. Nói khác đi là nói dối.

### 4e.2. Giải pháp: 3 tầng

| Tầng | Việc | File |
|---|---|---|
| **1. Project tự chứa** | Thêm `Packages/manifest.json` + 16 `ProjectSettings/*` → mở thẳng bằng Unity Hub, **không tạo project mới** | `tutien/unity-project/Packages/` `ProjectSettings/` |
| **2. Build 1 cú bấm** | Menu `▸ 8` tự chạy Import → Seed → Scene → PlayerSettings → Build. Có cả CLI (`build-apk.sh`) | `Editor/BuildAndroid.cs`, `tutien/build-apk.sh` |
| **3. Build trên cloud** | GitHub Actions dùng Unity miễn phí (GameCI) → tải `.apk` từ tab Actions. **Không cài gì trên máy** | `.github/workflows/build-apk.yml` |

### 4e.3. File mới (đợt 3) — 4 file Editor

| File | Dòng | Vì sao phải có |
|---|---:|---|
| `Editor/BuildAndroid.cs` | 645 | Build APK/AAB; 16 method tĩnh gồm 6 entry point cho CLI/CI. Ép `Exit(0/1)` để CI không báo xanh sai |
| `Editor/AssetImportSetup.cs` | 213 | Tự đặt atlas `Read/Write + Point + no-nén`. Thiếu bước này: **Editor có FX, APK không có** — lỗi khó đoán nhất |
| `Editor/IconGenerator.cs` | 344 | Vẽ 6 icon PNG bằng code (`EncodeToPNG`, không dùng `System.Drawing`) + gán đúng thứ tự `SetIconsForTargetGroup` |
| `Editor/EditorDialogs.cs` | 59 | `DisplayDialog` trả `false` ngay trong `-batchmode` → mọi `if (!dialog) return;` **âm thầm bỏ bước** trên CI |

### 4e.4. File sửa (đợt 3)

| File | Thay đổi |
|---|---|
| `Editor/PlayableSceneBuilder.cs` | Thêm `EnsurePlayableScene()` (idempotent, tự import+seed nếu thiếu) + `BuildFromCommandLine()` (Exit 0/1); 2.204 dòng |
| `Editor/RealmTableImporter.cs` | `DefaultCsv` → `public const DefaultCsvPath` để builder/CI dùng lại |
| `Editor/ContentSeeder.cs` · `QuestSeeder.cs` | `DisplayDialog` → `EditorDialogs.*` (an toàn batchmode) |
| `ProjectSettings/ProjectSettings.asset` | `AndroidTargetArchitectures 2 → 3` (ARMv7+ARM64); `il2cppCompilerConfiguration Android 0 → 1` (Release) |
| `.gitignore` | Thêm `Library/`, `Temp/`, `Builds/`, `*.apk`, `*.aab`, `*.keystore`, `keystore/` |
| `05-tham-chieu-code.md` | §4.14 (4 file Editor mới) + §4.15 **bảng "yêu cầu → nơi hiện thực"** |
| `07-build-va-publish.md` | Cảnh báo đầu chương: chưa có Unity → đọc chương 11; version 0.1.0 → 0.4.0 |
| `02-quy-chuan-pixel-art.md` | Player Settings khớp scaffolding (0.4.0/4, ARMv7+ARM64) |
|  `08-ke-hoach-30-ngay.md` | Ngày 5 dùng menu 7; thêm rủi ro "máy không có Unity" |

### 4e.5. Tài liệu mới

| File | Nội dung |
|---|---|
| `11-build-apk-khong-can-unity.md` | 389 dòng: 3 đường ra APK, GitHub Actions từng bước, bảng chẩn đoán 11 lỗi build, vì sao Built-in 2D thay URP, những gì **chưa** có trong APK đầu |

### 4e.6. Điều **không** làm được — và đã nói rõ

- ❌ **Không tạo ra file `.apk` trong repo này.** Không có Unity/Android SDK/JDK/NDK trong môi
  trường soạn code. Đã ghi rõ ở đầu chương 11 và trong `tutien/README.md`.
- ❌ **Chưa biên dịch C#.** 58 file đã qua lexer (0 lỗi cú pháp) và đối chiếu chéo mọi API
  gọi giữa các file, nhưng chưa qua `csc`. Lần mở Unity đầu tiên là lần kiểm chứng thật.
- ❌ **16 file `ProjectSettings/` viết tay**, không do Unity xuất. Các khoá quan trọng đã đối
  chiếu, nhưng Unity sẽ tự chuẩn hoá (thêm khoá thiếu, đổi format) khi mở lần đầu.

---

## 5. Việc còn lại (theo thứ tự)

### Nếu máy **có** Unity

1. Cài Unity **2022.3.62f1** + module Android (SDK/NDK/OpenJDK) — xem chương 11 §2.1.
2. Unity Hub ▸ **Add** ▸ chọn `tutien/unity-project` (**không** tạo project mới).
3. Menu **Tu Tiên ▸ 8. Pipeline đầy đủ** → có `.apk` sau ~4 phút. Hoặc đi từng bước:
   **▸ 1 → 5 → 5c → 2 → 6 → 6c → 9 → 7**.
4. Cài lên máy thật, chơi 2 phút, ghi lại lỗi. Sửa xong build lại bằng **▸ 7**.
5. Khi có lỗi biên dịch: so tên file/thành viên với `05-tham-chieu-code.md` (API từng script).
6. Đo hiệu năng theo `06-toi-uu-android.md`; publish theo `07-build-va-publish.md`.

### Nếu máy **không** có Unity

1. Push repo lên GitHub (repo public để miễn phí phút Actions).
2. Tạo secret `UNITY_LICENSE` (Unity Personal, miễn phí) — chương 11 §1.1.b.
3. Tab **Actions** ▸ "Build Android APK" ▸ **Run workflow** ▸ chọn `apk-release`.
4. Đợi ~20–25 phút ▸ tải `.apk` ở mục **Artifacts** ▸ cài lên điện thoại.

### Việc của dự án (sau khi có APK chạy được)

| # | Việc | Ghi chú |
|---|---|---|
| 1 | Thay sprite placeholder bằng art thật | Quy chuẩn PPU 16, 16×16 — chương 2 |
| 2 | Thêm âm thanh | Chưa có file audio; gắn trong `PlayableSceneBuilder` (tìm `// AUDIO`) |
| 3 | Font tiếng Việt cho TMP | Chương 2 §2.4 |
| 4 | Menu chính + chọn nhân vật | Hiện vào thẳng gameplay |
| 5 | Keystore riêng + AAB khi lên Play Store | Chương 7 §7.2, §7.4 |
