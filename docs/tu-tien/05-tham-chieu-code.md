# CHƯƠNG 4 — THAM CHIẾU CODE (bộ source thật trong repo)

> **Vị trí source:** `tutien/unity-project/Assets/_Project/Scripts/` (**49 file C#** + 1 shader, namespace `TuTien`)
> và `tutien/unity-project/Assets/_Project/Editor/` (**9 file**, namespace `TuTien.EditorTools`).
>
> File này là **bản đồ API** + giải thích các quyết định thiết kế trong code. Để đọc code đầy đủ,
> mở trực tiếp file — không có đoạn `...` nào trong repo.

```
Scripts/                              49 file + 1 shader
├─ Core/ (8)        GameEnums · GameEvents · EventBus · ElementRules · GameBalance
│                   GameManager · DebugConsole · QuestManager
├─ Data/ (6)        RealmSO · SpiritRootSO · ItemSO · ManualSO · RecipeSO · QuestSO
├─ Cultivation/ (3) CultivationBalance · CultivationManager · TribulationStateMachine
├─ Combat/ (5)      CharacterStats · FlyingSwordController · EnemyAI · LootDropper · AutoBattleController
├─ Player/ (2)      PlayerController · PlayerStatusEffects
├─ Input/ (1)       VirtualJoystick
├─ Inventory/ (1)   InventorySystem
├─ Alchemy/ (1)     AlchemySystem
├─ Economy/ (1)     ShopSystem
├─ UI/ (13)         HudController · SafeAreaHandler · FloatingTextPool · OfflineReportPanel
│                   TribulationHud · InventoryPanelUI · AlchemyPanelUI · SettingsPanelUI
│                   ToastUI · ScreenFader · ShopPanelUI · QuestPanelUI · SimpleButtonTint
├─ Effects/ (4)     ObjectPooler · UnityFxLoader · FxSpawner · CameraShaker
├─ World/ (2)       HerbPickup · ScenePortal
├─ Save/ (1)        SaveManager
└─ (root) (1)       GameBootstrap

Editor/ (9)          RealmTableImporter · TuTienValidators · ContentSeeder · QuestSeeder
                     PlayableSceneBuilder · BuildAndroid · AssetImportSetup
                     IconGenerator · EditorDialogs
```

Đếm trên đĩa: **49 file `.cs`** (13 UI, 2 World, cộng `GameBootstrap.cs` ở gốc `Scripts/`,
và shader `HitFlash2D.shader` trong `Effects/`). Editor có **9 file**:
`PlayableSceneBuilder` (sinh scene chơi được bằng 1 cú bấm, 2.204 dòng) · `QuestSeeder` (7 nhiệm vụ tân thủ) ·
`BuildAndroid` (build APK/AAB từ menu & dòng lệnh, 645 dòng) · `AssetImportSetup` (tự cấu hình import atlas) ·
`IconGenerator` (vẽ + gán icon 6 kích thước) · `EditorDialogs` (hộp thoại an toàn cho batchmode/CI).

---

## 4.1. Sáu script cốt lõi (yêu cầu của đề bài)

### 4.1.1. `Data/RealmSO.cs` — định nghĩa cảnh giới

**Trách nhiệm:** một asset = một đại cảnh giới. Chứa **mọi** số liệu của các bậc con (không chỉ 1 bậc),
vì vậy chỉ cần đúng 10 asset cho toàn bộ 42 bậc.

```csharp
[CreateAssetMenu(fileName = "Realm_", menuName = "Tu Tiên/Realm")]
public class RealmSO : ScriptableObject
{
    public int realmIndex;                    // 0..9
    public string displayName;
    public Color uiColor;
    public List<SubStage> subStages;          // 1 (Phàm Nhân) / 9 (Luyện Khí) / 4 (còn lại)
    public int flyingSwordCount;              // 0,1,3,6,9
    public int lifespanYears;

    [Serializable]
    public class SubStage
    {
        public string name;                   // "Tầng 1" … "Sơ kỳ"
        public float requiredCultivation;     // để RỜI bậc này
        public float maxHealth, maxSpirit, attack, defense;
        public float moveSpeed, critChance, critDamage, divineSense;
        public bool isMajorGate;              // true ở bậc ĐẦU của realm (trừ Luyện Khí)
        public TribulationType tribulation;   // KhongCo / TamCuu / LucCuu / CuuCuu
        public float baseSuccessRate;         // 0.90 → 0.36
        public bool requiresMentalDemon;      // true từ Nguyên Anh
    }

    public SubStage GetSubStage(int index);  // có kẹp biên — save cũ không crash
    public List<string> Validate();          // kiểm tra số bậc, thứ tự tăng dần, ải lớn có kiếp
}
```

**Quyết định thiết kế:**
- `SubStage` là **class lồng Serializable**, không phải SO riêng ⇒ không có 42 file lẻ trong project,
  kéo 10 asset là xong, import CSV một phát.
- `GetSubStage` **kẹp biên** thay vì ném `IndexOutOfRangeException` — vì người chơi có save cũ
  khi bạn thêm realm mới, game phải "sống sót" chứ không crash.
- `Validate()` gọi được từ Editor (menu) và từ `GameBalance.ValidateAll`.

### 4.1.2. `Combat/CharacterStats.cs` — chỉ số động với StatModifier

**Trách nhiệm:** base chỉ số theo cảnh giới + modifier từ trang bị/buff + máu/linh lực runtime.

```csharp
public class CharacterStats : MonoBehaviour, IDamageable
{
    // 10 chỉ số: MaxHealth, MaxSpirit, Attack, Defense, MoveSpeed,
    //            CritChance, CritDamage, DivineSense, DamageReduction, Lifesteal

    public float GetStat(StatType type);          // đọc chỉ số cuối (rẻ)
    public StatSnapshot Snapshot();               // chụp 1 lần cho UI
    public void ApplyStage(int stage, RealmSO.SubStage sub, SpiritElement el);
    public void AddModifier(StatModifier m);
    public void RemoveModifiersFrom(object source);   // gỡ trang bị/buff theo nguồn
    public void Recalculate(bool resetResources);     // 0 cấp phát (mảng cache dùng lại)
    public void TakeDamage(in DamageInfo info);       // IDamageable
}
```

**Thứ tự tính (quan trọng — ghi nhớ để debug):**

```
Base       = RealmSO.SubStage + innate (đan dược hậu thiên)
Flat       = Σ modifier Flat
Percent    = Σ modifier Percent          (cộng dồn: +10% +15% = +25%)
Override   = nếu có, thay toàn bộ
Final      = Override ?? (Base + Flat) × (1 + Percent)
```

**Vì sao `Recalculate` không cấp phát:** mọi mảng (`_baseCache`, `_flatCache`, `_percentCache`,
`_overrideCache`) là field khởi tạo sẵn. Người chơi thay trang bị 20 lần/phút × 20 quái = 0 GC.

**Công thức giảm thương:**

```
Damage = Amount × 100/(100 + DEF) × (1 − DamageReduction)
```

- DEF 0 ⇒ 100%; DEF 100 ⇒ 50%; DEF 300 ⇒ 25% — **không bao giờ về 0**, không cần "DEF cap".
- Sát thương lôi kiếp **xuyên 35% giáp** (`DamageInfo.SourceTag == "tribulation"`) — thiên uy không cản nổi.

### 4.1.3. `Cultivation/CultivationManager.cs` — tu luyện, offline, đột phá

**Trách nhiệm:** tick tu vi, tính offline, kiểm tra điều kiện đột phá, chuyển sang độ kiếp.

```csharp
public class CultivationManager : MonoBehaviour
{
    public int GlobalStage { get; }
    public float CurrentCultivation { get; }
    public float RequiredCultivation { get; }         // từ SubStage hiện tại
    public SpiritRootSnapshot SpiritRoot { get; }
    public bool IsTribulationActive { get; }

    public void InitializeFromSave();                  // bốc linh căn nếu new game, nạp offline
    public float ComputeGainPerSecond();               // Base × Root × Manual × Density × State
    public void SetMeditating(bool value);
    public void SetDensity(SpiritDensity d);
    public void SetManualMultiplier(float m);
    public bool TryBreakthrough();                     // ải nhỏ: xác suất; ải lớn: mở độ kiếp
    public void ApplyStageUp();                        // +1 bậc, trừ tu vi, gán chỉ số, FX
    public void OnTribulationFinished(bool success, bool major);
    public void AddCultivation(float amount);          // từ đan dược/nhiệm vụ
    public CultivationState Capture();                 // cho SaveManager
    public void Restore(CultivationState state);
    public void MarkOfflineStart();                    // GameManager gọi khi pause
    public void ApplyOfflineProgressOnResume();
}
```

**Ba chi tiết dễ sai (đã xử lý trong code):**

1. **Không cộng tu vi khi đã đầy** — chờ người chơi bấm Đột Phá. Nếu cộng tràn, người chơi
   để qua đêm sẽ "nhảy" 5 bậc một lúc, mất cảm giác.
2. **Offline tràn bậc tối đa 3 lần** — phần dư **không mất**, dồn bậc kế; nhưng chặn 3 để không
   "bế quan 1 năm" trong 1 sự kiện.
3. **`UpdateDisplay` có throttle**: chỉ phát event khi tiến độ đổi ≥ 0.2% hoặc gọi `force`. Nếu phát
   mỗi frame, TMP rebuild mesh 60 lần/giây ⇒ nóng máy.

### 4.1.4. `Combat/FlyingSwordController.cs` — phi kiếm tự đánh

```csharp
public class FlyingSwordController : MonoBehaviour
{
    public int SwordCount { get; }
    public void SetSwordCount(int total);              // tạo/huỷ visual, dàn góc ban đầu
    public void SetBonusSwords(int bonus);             // từ trang bị
    public void OnRealmChanged(RealmSO realm, int bonusFromEquipment = 0);
}
```

**Vòng đời 1 thanh kiếm:**

```
 StateOrbit ──── có mục tiêu trong 4.5 unit ────► StateDashing
   (elip nghiêng, 110°/s)                          (16 u/s, hướng xuyên qua 2.2 unit)
     ▲                                                    │
     │          về quỹ đạo                              │ cách mục tiêu < 0.65
     └──────── StateReturning ◄── bay hết đà ───────────┘ ⇒ gây DMG 1 lần
                    (10 u/s)
```

**Điểm tối ưu:**
- `Physics2D.OverlapCircleNonAlloc` + buffer static 24 phần tử ⇒ quét 0 cấp phát.
- Quét mỗi 0.15s, không mỗi frame.
- `TrailRenderer.Clear()` khi về quỹ đạo — tránh vệt dài vô tận.
- Sát thương tính **một lần** khi `dist < 0.65`, cờ `HasDealtDamage` chống tick nhiều.

**Khi độ kiếp:** `UpdateOrbitOnly()` — kiếm co vào bán kính 0.6×, không đánh (nhập kiếm trận hộ thân).
Đây là chi tiết "kể chuyện bằng cơ chế": người chơi *thấy* kiếm bảo vệ mình, không cần lời thoại.

### 4.1.5. `Effects/ObjectPooler.cs` — tái sử dụng object

```csharp
public class ObjectPooler : MonoBehaviour
{
    public GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, bool activate = true);
    public void Despawn(GameObject go);                // gọi IPoolable.OnDespawn() trước
    public void DespawnAfter(GameObject go, float s);
    public void ClearAll();
}
```

**Nguyên lý và các bẫy đã xử lý:**

| Bẫy | Cách xử lý trong code |
|---|---|
| Prefab bị destroy bên ngoài ⇒ queue chứa null | `while (q.Count > 0 && go == null) go = q.Dequeue();` |
| Quên reset trail/rigidbody khi tái dùng | `IPoolable.OnDespawn()` — mỗi prefab tự reset |
| Pool phình vô hạn khi game nặng | `maxRetainedPerPrefab = 32`, vượt thì `Destroy` |
| Lần đầu combat bị giật do Instantiate | `prewarm` trong `Start()` — cấp phát lúc load scene |
| Object nằm rải rác gốc Hierarchy | Container `Pool_<prefab>` cho gọn |

**Dùng trong game:** `FxSpawner` dùng `UnityFxLoader` (sprite sheet) chứ không dùng pool —
vì hiệu ứng pixelfx tự huỷ sau khi chạy xong, tần suất thấp hơn đạn. Đạn quái
(`EnemyProjectile`) và phi kiếm visual là khách hàng chính của pool.

### 4.1.6. `Save/SaveManager.cs` — lưu/tải an toàn

```csharp
public class SaveManager : MonoBehaviour
{
    public SaveData Current { get; }
    public void SaveGame(SaveReason reason);        // Manual/Auto/Breakthrough/AppPause/AppQuit
    public void LoadGame();                          // thử save chính → .bak → save mới
    public void DeleteSave();
    public SettingsState Settings { get; }
    public void SetSettings(SettingsState s);
}
```

**Bố cục file** (kèm `debugPlainJson` cho Editor):

```
[4B "TT01"] [1B version] [4B payloadLength] [N byte AES(JSON)] [32B SHA-256]
```

**Bảo mật 4 lớp:** magic → AES-CBC (PBKDF2 50k vòng, salt riêng) → SHA-256 checksum → atomic write + .bak.

**Giới hạn cần biết (ghi thẳng trong code):** đây là chống "hack đồ" đơn giản cho game offline 1 người,
**không** phải bảo mật tuyệt đối. Nếu game có leaderboard/PvP, dữ liệu quan trọng phải xác thực server-side.

---

## 4.2. Nhóm Core

### `Core/GameEnums.cs`

| Enum | Giá trị | Dùng ở |
|---|---|---|
| `SpiritElement` | None, Kim…Thổ, Lôi, Băng, Phong, Ám, Quang | linh căn, sát thương, UI |
| `SpiritRootQuality` | Phep→Thien | bốc linh căn, hệ số tu luyện |
| `ItemQuality` | Pham→Tien (7) | màu item, phẩm đan |
| `ItemCategory` | DanDuoc…LinhThach | lọc túi, logic dùng |
| `StatType` | 10 chỉ số | mọi hệ thống |
| `ModifierKind` | Flat / Percent / Override | trang bị, buff |
| `SpiritDensity` | NhieuMaKhi…TienThien | tu luyện |
| `TribulationType` | KhongCo / TamCuu(3) / LucCuu(6) / CuuCuu(9) | độ kiếp |
| `ConsumableKind` | HealHealth…BreakthroughPill | đan dược |

### `Core/EventBus.cs` + `Core/GameEvents.cs`

**Danh sách sự kiện đầy đủ:**

| Sự kiện | Payload | Ai phát | Ai nghe |
|---|---|---|---|
| `StatsChanged` | `StatSnapshot` | CharacterStats | HudController |
| `CultivationChanged` | `CultivationSnapshot` | CultivationManager | HudController |
| `StageChanged` | (int, int) | CultivationManager | Hud, FX |
| `BreakthroughResolved` | `BreakthroughResult` | CultivationManager | Popup |
| `TribulationPhaseChanged` | `TribulationPhase` | TribulationStateMachine | TribulationHud |
| `TribulationStarted` | `TribulationInfo` | TribulationStateMachine | TribulationHud |
| `TribulationBoltStruck` | int | TribulationStateMachine | TribulationHud, CameraShaker |
| `TribulationEnded` | (bool, string) | TribulationStateMachine | TribulationHud |
| `DamageDealt` | `DamageInfo` | CharacterStats | FloatingText, VFX |
| `EnemyKilled` | `EnemyKilledInfo` | EnemyAI | LootDropper |
| `PlayerDied` | Object | CharacterStats | UI hồi sinh |
| `PlayerDebuffChanged` | (string, float) | PlayerStatusEffects | HUD debuff icon |
| `ItemAdded/Removed` | (string, int) | InventorySystem | Toast, túi |
| `AlchemyCompleted` | `AlchemyResult` | AlchemySystem | Popup luyện đan |
| `SpiritStoneChanged` | int | InventorySystem | HUD |
| `SpiritRootAssigned` | `SpiritRootSnapshot` | CultivationManager | Màn tái sinh |
| `OfflineReportReady` | `OfflineReport` | CultivationManager | OfflineReportPanel |
| `Toast` | string | nhiều nơi | Toast UI |
| `SaveCompleted` | — | SaveManager | Icon "đang lưu" |

**Mẫu dùng đúng (bắt buộc cặp):**

```csharp
private void OnEnable()  => EventBus.DamageDealt += OnDamage;
private void OnDisable() => EventBus.DamageDealt -= OnDamage;
```

### `Core/ElementRules.cs`

| Hàm | Trả về |
|---|---|
| `IsCounterStrong(atk, def)` | Kim→Mộc→Thổ→Thủy→Hỏa→Kim |
| `ElementDamageMultiplier(atk, def)` | 1.25 / 0.80 / 1.00 |
| `UiColor(e)` | Color theo hệ |
| `DisplayName(e)` | "Kim", "Lôi"… |
| `QualityColors.Get(q)` | Màu 7 phẩm |

### `Core/GameBalance.cs`

Registry trung tâm. `Resources/Data/GameBalance.asset`.
- `GetItem(id)` / `GetManual(id)` / `GetRecipe(id)` — Dictionary dựng 1 lần.
- `ResolveStage(globalStage, out realm, out subIndex)` — **một chỗ duy nhất** giải mã 1..42 → SubStage.
  `CultivationManager` và `CharacterStats` đều gọi vào đây ⇒ không thể lệch logic.
- `TotalStages`, `FirstStageOfRealm`, `TotalCultivationTo` — cho UI bảng cảnh giới.
- `ValidateAll(list)` — gọi từ Editor menu.

### `Core/GameManager.cs`

- Singleton `DontDestroyOnLoad`, `[DefaultExecutionOrder(-1000)]` để chạy trước mọi thứ.
- `Start()`: `LoadGame()` → `cultivation.InitializeFromSave()` → `inventory.InitializeFromSave()`.
- Chính sách FPS: 60 khi combat, 30 khi idle 20s không input.
- `OnApplicationPause(true)`: lưu + `MarkOfflineStart()` + `Time.timeScale = 0`.
- `OnApplicationPause(false)`: `timeScale = 1` + `ApplyOfflineProgressOnResume()`.

---

## 4.3. Nhóm Data

| File | Tạo bằng menu | Field chính | Dùng ở |
|---|---|---|---|
| `RealmSO` | Create ▸ Tu Tiên ▸ Realm | subStages, flyingSwordCount | CultivationManager, CharacterStats |
| `SpiritRootSO` | … Spirit Root | quality, elements, dropWeight | `Roll(seed)` — deterministic |
| `ItemSO` | … Item | itemId, category, consumable/equipment | InventorySystem |
| `ManualSO` | … Cultivation Manual | cultivationMultiplier, skill, passives | InventorySystem.EquipManual |
| `RecipeSO` | … Alchemy Recipe | ingredients (Quân/Thần/Tá), output | AlchemySystem |

**`SpiritRootSO.Roll(seed)` — 3 bước:**
1. `new System.Random(seed)` → chọn phẩm chất theo trọng số 12/30/33/20/5.
2. Fisher–Yates bốc hệ không trùng từ 5 hệ cơ bản.
3. 30% nếu là Thiên Linh Căn ⇒ đổi thành hệ biến dị (Lôi/Băng/Phong/Ám/Quang), hệ số ×3.0.

Vì deterministic theo seed, save chỉ cần lưu **1 số int** thay vì cả struct linh căn — nhưng code
vẫn lưu cả struct để đề phòng bạn đổi bảng tỉ lệ (bug "linh căn đổi sau update" là bug đáng sợ nhất
trong game gacha/tu tiên).

---

## 4.4. Nhóm Player / Input / Stats

### `PlayerController.cs`

| API | Dùng khi |
|---|---|
| `ToggleMeditation()` | OnClick nút Tĩnh Tọa |
| `Interact()` | OnClick nút Tương Tác (nút tự đổi theo vật gần nhất) |
| `SetControlLocked(bool)` | Độ kiếp / hội thoại / cutscene |
| `PlayAttack()` | Kỹ năng chém (trigger Animator) |
| `Teleport(pos)` | Load save |
| `HasMoveInput` | GameManager dùng để phát hiện input (hạ FPS khi idle) |

`IInteractable` interface cho linh thảo / rương / NPC.

### `PlayerStatusEffects.cs`

Lưu: Đạo Tâm (0..1), Đạo Thương (giây còn lại), trận pháp dẫn lôi, số pháp bảo hộ thân,
số đan Phá Cảnh. `CultivationMultiplier` = 1 +0.2 (trận) −0.3 (Đạo Thương).
Singleton tự `EnsureExists()` — GameManager có thể gọi để chắc chắn có.

### `VirtualJoystick.cs`

`IPointerDownHandler/IDragHandler/IPointerUpHandler`, `pointerId` filter, deadzone 15%,
floating mode. `Input` property trả `Vector2` mỗi frame cho `PlayerController`.

---

## 4.5. Nhóm Inventory / Alchemy

### `InventorySystem.cs`

| API | Ghi chú |
|---|---|
| `AddItem(id, count, silent)` | trả **số thực thêm** (có thể < count khi đầy) |
| `RemoveItem(id, count)` | false nếu không đủ — **không bao giờ âm** |
| `CountItem(id)` | — |
| `CountsById()` | Dictionary cho `RecipeSO.CanCraft` |
| `UseItem(slotIndex)` | đan dược → tác dụng tức thời |
| `EquipWeapon(slot)` / `EquipManual(slot)` | gỡ modifier cũ + áp mới |
| `AddSpiritStones / SpendSpiritStones` | — |
| `Capture() / Restore()` | save |

### `AlchemySystem.cs`

| API | Ghi chú |
|---|---|
| `CanBrew(recipe, out reason)` | lý do tiếng Việt để hiện toast |
| `StartBrew(recipe)` | trừ nguyên liệu **ngay**, chạy coroutine |
| `CaptureNow()` | người chơi bấm Ngưng Đan |
| `FireBar01` / `PerfectMoment` / `PerfectWindow01` | cho UI vẽ thanh |
| `ExpToNextLevel(level)` | `⌊100 × level^1.6⌋` |

---

## 4.6. Nhóm UI

| File | Việc | Ghi chú tối ưu |
|---|---|---|
| `HudController` | HP/MP/Tu vi/cảnh giới/nút đột phá | cache int, chỉ set TMP khi đổi |
| `SafeAreaHandler` | né tai thỏ | kiểm tra `Screen.safeArea` mỗi frame (rất rẻ) |
| `FloatingTextPool` | số bay | 5 SpriteRenderer/số, dùng chung material ⇒ 1 batch |
| `OfflineReportPanel` | bảng bế quan | count-up 1.2s unscaled |
| `TribulationHud` | HUD độ kiếp | nghe 4 event, tự ẩn |

**`HudController.FormatNumber`:** `1 250 → "1.2K"`, `3.4M`, `1.2B` — dùng chung cho mọi text số.

---

## 4.7. Nhóm Effects

| File | Việc | API chính |
|---|---|---|
| `UnityFxLoader` | cắt sprite sheet pixelfx | `SpawnFx(key, pos, parent, scale, order)`, `SpawnLooping` |
| `SpriteSheetPlayer` | chạy frame theo fps | `Setup()`, `PlayFromStart()`, `Stop()` |
| `FxSpawner` | wrapper game | `SpawnOneShotAt`, `SpawnLoopingAt`, `StopLoop` |
| `CameraShaker` | rung | `Shake(duration, amplitudePixels)`, `ShakeLight/Heavy` |
| `ObjectPooler` | pool | `Spawn`, `Despawn`, `DespawnAfter` |

**Cách `UnityFxLoader` đọc pivot:** JSON pixelfx cho pivot tính từ góc **trên trái** (pixel),
Sprite.Create cần 0..1 tính từ **dưới lên** ⇒ `py = 1 − pivotY/frameHeight`. Nếu quên đảo,
hiệu ứng sẽ "lơ lửng" trên đầu nhân vật — lỗi rất dễ gặp khi tự viết loader Aseprite.

---

## 4.8. Nhóm Editor (chỉ chạy trong Editor)

| Menu | Script | Chức năng |
|---|---|---|
| Tu Tiên ▸ 1. Import Realm Table (CSV) | `RealmTableImporter` | CSV → 10 RealmSO + GameBalance |
| Tu Tiên ▸ 1b. Import từ file… | " | chọn CSV khác |
| Tu Tiên ▸ 2. Validate Data | `TuTienValidators` | quét lỗi dữ liệu |
| Tu Tiên ▸ 3. Tạo Folder Chuẩn | " | tạo cây thư mục |
| Tu Tiên ▸ 4. Xuất JSON bảng cảnh giới | " | debug |
| Tu Tiên ▸ 5. Seed Content Mẫu | `ContentSeeder` | sinh 8 ItemSO + 3 ManualSO + 3 RecipeSO + khởi đầu |
| Tu Tiên ▸ 5b. Xoá nội dung mẫu | " | xoá asset mẫu (rõ ràng, có xác nhận) |

---

## 4.9. Bản đồ phụ thuộc (dependency graph)

```
GameManager ──► GameBalance ──► RealmSO ×10 / CultivationBalance / ItemSO* / ManualSO* / RecipeSO*
     │
     ├──► SaveManager ──► (CultivationManager, InventorySystem, PlayerStatusEffects, AlchemySystem).Capture()
     ├──► CultivationManager ──► CharacterStats.ApplyStage(), TribulationStateMachine.Begin()
     ├──► InventorySystem ──► ItemSO.ApplyTo(CharacterStats)
     └──► PlayerController ──► VirtualJoystick, CultivationManager

CharacterStats ◄── FlyingSwordController, EnemyAI, EnemyProjectile, PlayerController
EventBus ◄────── mọi logic phát; mọi UI nghe
FxSpawner ──► UnityFxLoader ──► Resources/FxIndex.json + Atlas/*.png
```

**Không có vòng phụ thuộc** (UI không reference logic; logic không reference UI). Đây là điều
kiện để test từng hệ thống riêng và để thêm màn hình mới mà không sửa code gameplay.

---

## 4.9b. Nhóm UI/Economy mới (bổ sung)

| File | Vai trò | API chính |
|---|---|---|
| `UI/InventoryPanelUI` | Panel túi 60 ô | `Open()`, `Close()`, `SetFilter(cat)`, `UseSelected()` |
| `UI/AlchemyPanelUI` | Panel luyện đan | `Open()`, `Close()`; đọc `AlchemySystem.PerfectZoneCenter/Radius/RemainingSeconds/CanCaptureNow` |
| `UI/SettingsPanelUI` | Cài đặt | `Open()`, `Close()` → `SaveManager.Settings` + `ApplySettings()` |
| `UI/ToastUI` | Thông báo | nghe `EventBus.Toast`; pool 3 label, không cấp phát |
| `Combat/AutoBattleController` | Treo máy | `Enabled`, `ToggleAutoBattle()`, `SetManual(ManualSO)` |
| `Economy/ShopSystem` | Shop linh thạch | `PriceOf`, `CanBuy`, `Buy`, `Sell`, `CaptureSoldCounts/RestoreSoldCounts` |

## 4.10. Những gì code **chưa** có (và nên viết thêm)

| Thiếu | Ưu tiên | Gợi ý hiện thực |
|---|---|---|
| `InventorySlotUI` (prefab con) | Cao | Chỉ cần 1 prefab `Slot` (Frame/Icon/Count) — `InventoryPanelUI` sinh 60 ô và update theo event |
| `InventoryPanelUI` | ✅ có sẵn | 60 ô, lọc theo `ItemCategory`, dùng/trang bị, viền màu phẩm |
| `AlchemyPanelUI` | ✅ có sẵn | Thanh hỏa hầu + vùng vàng + popup kết quả 4 phẩm |
| `ShopUI` | Trung | `ShopSystem.CanBuy(entry, out reason)` → nút Buy; hiện `PriceOf(entry)` |
| `ManualPanelUI` (bảng công pháp) | Trung | kéo `ManualSO` vào slot |
| `SettingsPanelUI` | ✅ có sẵn | 3 slider/toggle → `SaveManager.Settings` |
| `ToastUI` | ✅ có sẵn | nghe `EventBus.Toast` |
| `HitStop.cs` | Thấp | `Time.timeScale` 0.05 trong 60ms (nhớ `unscaledDeltaTime` trong UI) |
| `GameBootstrap.cs` | ✅ có sẵn | Dựng scene tự động cho prototype — dùng khi muốn "chạy được ngay" mà chưa dựng tay |
| `QuestSO` + `QuestManager` | ✅ có sẵn | 7 loại mục tiêu, chuỗi nhiệm vụ qua `nextQuest`, lưu tiến độ theo `questId` |
| `QuestPanelUI` | ✅ có sẵn | panel danh sách + tracker HUD 3 dòng |
| Nhiệm vụ tông môn (điều kiện phức tạp) | Trung | mở rộng `QuestObjectiveType` — xem §4.12 |
| `BossPhaseAI` | Trung | kế thừa `EnemyAI` hoặc state machine riêng |
| `MinimapRenderer` | Thấp | camera phụ render layer map |
| `DebugConsole.cs` | ✅ có sẵn | chỉ tồn tại ở Development Build (`#if DEVELOPMENT_BUILD`) |

Tất cả đều là **UI/logic thuần**, không cần kiến trúc mới — móc vào EventBus đã có.

---

## 4.11. Quy ước code bắt buộc (đang áp dụng trong repo)

1. **Namespace `TuTien`** cho mọi file runtime, `TuTien.EditorTools` cho Editor.
2. **Không LINQ** trong runtime (cấp phát + khó đọc trên mobile).
3. **Không `foreach` trên List trong Update** (boxing enumerator) — dùng `for (int i…)`.
4. **`in DamageInfo`** cho struct truyền tham chiếu-đọc (tránh copy 40 byte mỗi đòn).
5. **`[SerializeField] private`** thay cho `public` field — Inspector vẫn thấy, code ngoài không sửa bừa.
6. **Comment tiếng Việt** cho mọi quyết định phi hiển nhiên; tên biến/hàm tiếng Anh.
7. **Một class một file**, tên file = tên class (trừ class phụ nhỏ như `PooledObject`).

---

## 4.12. Hệ nhiệm vụ (mới) — `QuestSO` · `QuestManager` · `QuestPanelUI`

### 4.12.1. Vì sao thêm hệ nhiệm vụ

Bản 45-file đầu tiên có đủ 8 giai đoạn kỹ thuật nhưng **thiếu lớp dẫn dắt**: người chơi mới
vào game đứng giữa động phủ, có joystick, có 6 nút… và không biết bấm gì trước. Hệ nhiệm vụ
là thứ biến "bộ công cụ" thành "game". Nó cũng là **khung mở rộng** cho nội dung về sau
(nhiệm vụ tông môn, sự kiện, điểm danh) mà không phải sửa lại kiến trúc.

### 4.12.2. Kiến trúc dữ liệu

```
QuestSO (ScriptableObject)          ← 1 asset = 1 nhiệm vụ; nối chuỗi bằng nextQuest
├─ questId, displayName, description, icon
├─ category (Tân Thủ / Chính Tuyến / Phụ / Ngày / Sự Kiện)
├─ requiredGlobalStage, prerequisite, nextQuest
├─ objectives[]  : QuestObjective { type, targetId, requiredCount, requiredGlobalStage }
└─ reward        : QuestReward { spiritStones, cultivationExp, itemIds[], itemCounts[], itemQuality }

QuestManager (MonoBehaviour, singleton)
├─ _byId      : Dictionary<string, QuestSO>      → tra O(1)
├─ _progress  : Dictionary<string, int[]>        → tiến độ theo questId
├─ _active    : List<string>                     → đang theo (tối đa 6)
└─ _completed : List<string>                     → đã xong

QuestSaveState (Serializable)  → nằm trong SaveData.quests
```

### 4.12.3. Bảy loại mục tiêu và nguồn event

| `QuestObjectiveType` | Event / nguồn | Ghi chú |
|---|---|---|
| `KillEnemy` | `EventBus.EnemyKilled` | lọc theo `enemyId` nếu `targetId` khác rỗng |
| `CollectItem` | `EventBus.ItemAdded` | cộng dồn số lượng thực nhận |
| `ReachStage` | `EventBus.StageChanged` | **không cộng dồn** — nhảy thẳng khi đạt bậc |
| `BrewPill` | `EventBus.AlchemyCompleted` (chỉ khi `Success`) | lọc theo `OutputItemId` |
| `MeditateSeconds` | `CultivationManager` gọi `ReportMeditationSecond()` **mỗi giây** | không phải mỗi frame |
| `Breakthrough` | `EventBus.BreakthroughResolved` (chỉ khi `Success`) | |
| `UseItem` | `EventBus.ItemRemoved` | dự phòng, chưa dùng trong seed |

### 4.12.4. Ba quyết định kỹ thuật quan trọng

**(1) Lưu tiến độ theo `(questId, objectiveIndex)`, không theo thứ tự mảng.**
Nếu lưu "mục tiêu thứ 0 của nhiệm vụ thứ 2" thì việc chèn thêm một mục tiêu vào giữa asset
sẽ làm toàn bộ save cũ lệch. Dùng `ObjectiveProgress { questId, objectiveIndex, current }`
nên chèn/xoá mục tiêu vẫn an toàn.

**(2) `EvaluateInstantObjectives()` — đánh giá lại khi nhận nhiệm vụ.**
Mục tiêu kiểu "đạt bậc 5" mà người chơi đã ở bậc 7 thì phải hoàn thành **ngay**, không chờ
event `StageChanged` tiếp theo (có thể không bao giờ xảy ra). Tương tự với "sở hữu 3 linh thảo"
khi túi đã có sẵn.

**(3) Tách HOST (luôn active) khỏi CONTENT (ẩn/hiện) trong UI.**
`OnEnable` chỉ chạy khi GameObject active. Nếu cả panel bị `SetActive(false)` từ đầu thì
`QuestPanelUI` **không bao giờ** đăng ký `EventBus` ⇒ tracker HUD im lặng vĩnh viễn.
Cách đúng: script + host luôn active, chỉ object con `Content` bị ẩn. Áp dụng giống nhau cho
`OfflineReportPanel` và `TribulationHud`.

### 4.12.5. API công khai

| Thành viên | Dùng cho |
|---|---|
| `QuestManager.Instance` | truy cập singleton |
| `AcceptQuest(QuestSO, bool silent)` | nhận nhiệm vụ |
| `AbandonQuest(string questId)` | bỏ theo dõi (giữ tiến độ) |
| `IsActive / IsCompleted / IsUnlocked` | truy vấn trạng thái |
| `GetProgress(questId, index)` | tiến độ 1 mục tiêu |
| `GetCompletion01(QuestSO)` | % tổng (0..1) cho thanh tiến độ |
| `Capture() / Restore(QuestSaveState)` | SaveManager gọi |
| `ReportMeditationSecond()` | `CultivationManager` gọi mỗi giây khi thiền |
| `DebugDumpState()` | ContextMenu, in trạng thái ra Console |

### 4.12.6. Event mới trong `EventBus`

```csharp
public static event Action<string> QuestAccepted;             // questId
public static event Action<string, float> QuestProgressChanged; // (questId, 0..1)
public static event Action<string> QuestCompleted;            // questId
public static event Action QuestListChanged;                  // nhận/bỏ/xong → UI dựng lại
```

Cả 4 đều được `ResetAll()` gỡ subscriber (chống double-subscribe khi tắt Domain Reload).

---

## 4.13. `PlayableSceneBuilder` — sinh scene chơi được bằng 1 cú bấm

### 4.13.1. Vấn đề

Repo **không thể** chứa file `.unity`: scene lưu GUID của mọi asset, mà GUID sinh theo từng
máy. Kéo `.unity` từ repo về máy khác sẽ ra scene đầy reference "Missing". Dựng tay thì
~120 GameObject (5 Canvas + 8 panel + Player + 4 quái + cổng + 6 linh thảo + FX) mất 4–8 giờ.

### 4.13.2. Giải pháp

`Editor/PlayableSceneBuilder.cs` (2.204 dòng) dựng **đúng cấu trúc** bằng API Editor và gán
toàn bộ reference qua `SerializedObject`, nên chạy xong là **bấm Play được ngay**.

**Menu:** `Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)`

**Điều kiện:** đã chạy menu `1` (Import) → `5` (Seed) → `5c` (Seed nhiệm vụ).

**Sinh ra:** `Assets/_Project/Scenes/Demo_Cave.unity` + tự thêm vào Scenes In Build.

### 4.13.3. Sáu lỗi "âm thầm" mà builder phải xử lý

Đây là phần đáng đọc nhất — mỗi mục là một lỗi mà nếu dựng tay bạn sẽ gặp và rất khó tìm:

| # | Lỗi | Hậu quả nếu bỏ qua | Cách xử lý trong builder |
|---|---|---|---|
| 1 | Sprite tạo bằng `new Texture2D()` là object **runtime**, không có GUID | Lưu scene xong mở lại: toàn bộ hình biến mất / ô hồng | Ghi PNG vào `Art/Generated`, `ImportAsset` với Point/PPU 16/Uncompressed, rồi `LoadAssetAtPath` |
| 2 | `LayerMask.NameToLayer("Enemy")` trả **−1** khi layer chưa khai báo | Gán `layer = -1` ném lỗi; `OverlapCircle` không tìm thấy gì ⇒ kiếm bay/nút tương tác "chết" | `EnsureLayers()` ghi layer còn thiếu vào `ProjectSettings/TagManager.asset` |
| 3 | `Image.type = Filled` **không hoạt động khi `sprite == null`** | Thanh máu / tu vi / lò đan đầy 100% vĩnh viễn | Gán `UiSprite` (PNG 8×8 trắng) cho mọi Image Filled |
| 4 | Tắt cả panel ⇒ `OnEnable` không chạy | `OfflineReportPanel`, `TribulationHud`, `QuestPanelUI` không nhận event | Host luôn active, chỉ object con `Content` bị ẩn |
| 5 | `AddComponent<CanvasGroup>()` lần 2 trên cùng object | Unity log error + component trả về `null` | Lấy `GetComponent<CanvasGroup>()` (đã thêm trong `MakePanelRoot`) |
| 6 | `SetField` vào field `long` bằng `intValue` | Tràn số (`cultivationReward`, `lastActiveUtcTicks`) | Kiểm tra `prop.type == "long"` → dùng `longValue` |

### 4.13.4. Vì sao gán reference bằng `SerializedObject` chứ không reflection

```csharp
var so = new SerializedObject(target);
SerializedProperty prop = so.FindProperty("fieldName");   // tìm theo TÊN
prop.objectReferenceValue = value;
so.ApplyModifiedPropertiesWithoutUndo();
```

- Ghi đúng vào **serialized data** ⇒ scene/prefab dirty đúng cách, lưu được.
- Không cần `BindingFlags.NonPublic`, không phá đóng gói.
- Nếu ai đó đổi tên field, `FindProperty` trả `null` và builder **in cảnh báo rõ ràng**
  thay vì im lặng bỏ qua — đây là lý do chính khiến lỗi tool sinh scene khó debug.

### 4.13.5. `QuestSeeder` — 7 nhiệm vụ tân thủ

**Menu:** `Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ` (xoá: `5d`)

| # | Nhiệm vụ | Mục tiêu | Thưởng |
|---|---|---|---|
| 1 | Khai mở linh căn | đạt bậc 2 | 200 tu vi |
| 2 | Hái linh thảo | 3 × `herb_linh_thao` | 2 Tụ Khí Đan |
| 3 | Luyện đan đầu tay | luyện 1 đan thành công | 150 linh thạch + 100 tu vi |
| 4 | Trừ yêu bảo vệ động phủ | diệt 3 × `yeu_thu_lang` | 500 tu vi + 100 linh thạch |
| 5 | Tĩnh tọa ngộ đạo | thiền 30 giây | 300 tu vi |
| 6 | Lần đột phá đầu tiên | đột phá 1 lần | 2 Hồi Huyết Đan |
| 7 | Bậc 5 — mở bí cảnh | đạt bậc 5 | 1000 linh thạch + 800 tu vi |

Chuỗi nối bằng `nextQuest`/`prerequisite`; asset lưu ở `Resources/Data/Quests` và gán vào
`GameBalance.quests` để `QuestManager` tự tìm.

---

## 4.14. Bốn file Editor của đợt "ra APK" (mới)

Bốn file này không tham gia gameplay — chúng tồn tại để **biến source thành file `.apk`**
mà người dùng không phải biết gì về Unity. Mỗi file giải quyết đúng một lỗi có thật.

### 4.14.1. `BuildAndroid.cs` — build APK/AAB, 16 method tĩnh

**Menu:** `7.` APK test · `7b.` APK dev · `7c.` AAB · `7d.` kiểm tra cấu hình · `8.` pipeline đầy đủ

**Vì sao cần script thay vì bấm File ▸ Build Settings:** 6 thứ trong Build Settings dễ sai mà
**không báo lỗi**, chỉ hỏng âm thầm:

| # | Nếu sai | Triệu chứng thật |
|---|---|---|
| 1 | Scene In Build rỗng | APK cài được, mở ra **màn hình đen** |
| 2 | Scripting Backend = Mono | Play Store từ chối (ARM64 bắt buộc IL2CPP) |
| 3 | Chỉ ARMv7 | Máy 64-bit không cài được |
| 4 | Không có keystore | Ký bằng debug key → không cập nhật được app |
| 5 | Min SDK < 24 | Android 7 không chạy được, Play cảnh báo |
| 6 | Development Build bật | APK nặng gấp đôi, chậm 20–40% |

`ApplyPlayerSettings()` đặt **tất cả** bằng API. Ba API từng bị loại bỏ vì không ổn định
giữa các bản Unity LTS:

```csharp
// KHÔNG dùng (obsolete/bị bỏ ở 2022.3):
//   PlayerSettings.Android.targetDevices = AndroidTargetDevice.FAT;
//   PlayerSettings.Android.blitType = AndroidBlitType.Always;

// DÙNG ép int thay vì enum — tên enum đổi giữa các bản, GIÁ TRỊ SỐ thì không:
PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;         // 24 = Android 7.0
PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android,
    (ManagedStrippingLevel)(development ? 1 : 2));                     // Low / Medium
PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android,
    (Il2CppCompilerConfiguration)(development ? 0 : 1));               // Debug / Release
```

**11 entry point cho CI/dòng lệnh** — điểm quan trọng: **phải gọi `EditorApplication.Exit(0/1)`**,
không được chỉ `return`. Unity batchmode thoát code 0 dù build fail ⇒ CI báo "xanh" sai.

```csharp
public static void BuildApkFromCommandLine()            // APK release
public static void BuildDevApkFromCommandLine()         // APK development
public static void BuildAabFromCommandLine()            // AAB
public static void FullPipelineFromCommandLine()        // Import → Seed → Scene → APK   ★ CI dùng cái này
public static void FullPipelineDevFromCommandLine()     // như trên, bản dev
public static void FullPipelineAabFromCommandLine()     // như trên, ra AAB
```

Kết thúc build in báo cáo có thể copy thẳng vào issue:

```
[BuildAndroid] ✅ BUILD THÀNH CÔNG sau 214s
  File     : …/Builds/Android/tutien-v0.4.0.apk
  Kích thước: 52.3 MB
  Lỗi      : 0 · Cảnh báo: 14
```

### 4.14.2. `AssetImportSetup.cs` — lỗi "FX chạy trên Editor nhưng chết trên máy thật"

Đây là file **quan trọng nhất mà ít ai nghĩ tới**. Unity import PNG mặc định:
`Texture type = Default`, `Read/Write = OFF`, `Filter = Bilinear`, `Compression = Normal`.
Với `UnityFxLoader` (cắt atlas bằng `Sprite.Create`) thì **mặc định đó làm hỏng 4 thứ**:

| Setting mặc định | Hậu quả |
|---|---|
| `Read/Write = OFF` | `Sprite.Create` ném lỗi "Texture is not readable" → **không có FX nào** |
| `Filter = Bilinear` | Pixel art nhoè |
| `Compression = Normal` | DXT/ASTC làm biến màu sprite 16×16 |
| `PPU = 100` | Nhân vật 16 px cao 0.16 unit thay vì 1 unit |

Script chạy **tự động** ở lần mở project đầu (`[InitializeOnLoad]` + `EditorPrefs` marker),
được gọi trong `BuildAndroid.PrepareBuild()`, và có menu `9.` để chạy tay.

> **Vì sao không dùng `AssetPostprocessor`:** postprocessor chỉ chạy *khi import lại*. Asset đã
> import rồi (trong `Library/`) thì nó không chạy. Phải quét `AssetDatabase.FindAssets` và set
> trực tiếp `TextureImporter` — idempotent, chạy bao nhiêu lần cũng được.

`FindUnreadableAtlases()` được `Validate()` gọi trước mỗi build và cảnh báo rất rõ:

```
⚠ 11 atlas CHƯA bật Read/Write → hiệu ứng sẽ không chạy: FxBlessing.png, …
  · Sửa: Tu Tiên ▸ 9. Cấu hình lại import
```

### 4.14.3. `IconGenerator.cs` — icon 6 kích thước, vẽ bằng code

Không cần file PNG nguồn. Vẽ pixel bằng `Texture2D` + `EncodeToPNG` (không dùng
`System.Drawing` — thư viện đó không có trên Linux/macOS):

```
Nền: gradient chéo xanh đêm → vignette 4 góc
Trăng: hình tròn bán kính 0.175 (toạ độ chuẩn hoá), rìa mềm 0.012
Kiếm: trục nghiêng 12°, lưỡi thuôn nhọn (0.030 → 0.002), chuôi + chắn tay
Khí:  3 dải sin(34·t) quanh lưỡi, falloff theo khoảng cách ngang
```

Gán vào PlayerSettings đúng **thứ tự Unity mong đợi** (số phần tử phải khớp
`GetIconSizesForTargetGroup().Length`, nếu không Unity bỏ qua và icon vẫn xám):

```
[0] 48   [1] 72   [2] 96   [3] 144   [4] 192   [5] 512 (Play Store)
```

### 4.14.4. `EditorDialogs.cs` — lớp chống treo CI

`EditorUtility.DisplayDialog` trong `-batchmode` **không có người bấm**. Unity trả `false`
ngay ⇒ mọi luồng kiểu

```csharp
if (!EditorUtility.DisplayDialog("Xoá?", …)) return;   // ← âm thầm bỏ qua trên CI
```

sẽ **im lặng bỏ qua bước đang cần chạy**. Đây là lỗi chỉ lộ khi build trên máy khác.
`EditorDialogs` thay thế:

```csharp
EditorDialogs.Info(title, msg);                              // log ở batchmode
EditorDialogs.Error(title, msg);                             // LogError + dialog ở Editor
EditorDialogs.Confirm(title, msg, defaultInBatch: false);    // CI = không xoá dữ liệu
```

Chọn `defaultInBatch` theo hướng **an toàn**: hành động phá huỷ → `false`,
hành động cần thiết để build → `true`.

---

## 4.15. Bảng "yêu cầu → nơi hiện thực"

| Yêu cầu | Nơi hiện thực | Kiểm chứng |
|---|---|---|
| Code C# thật, không `...` | `Scripts/` 49 file + `Editor/` 9 file | 6 lần `...` đều **trong comment** (giải thích), 0 trong code chạy |
| 42 bậc cảnh giới, 8 giai đoạn | `docs/tu-tien/03-so-lieu.md` + `du-lieu/bang-canh-gioi.csv` | `realm-balance.mjs` sinh lại được |
| Hệ nhiệm vụ | `QuestSO` + `QuestManager` (575 dòng) + `QuestPanelUI` + `QuestSeeder` | 7 nhiệm vụ nối chuỗi, chương 10 |
| Scene chơi được | `Editor/PlayableSceneBuilder.cs` (2.204 dòng) | Menu 6, ~120 GameObject |
| FX pixelfx | `Resources/Atlas` 11 sheet + `UnityFxLoader` | `sync-fx.mjs` render lại được |
| Tối ưu Android | `docs/tu-tien/06-toi-uu-android.md` + QualitySettings | ngân sách ms/GC ghi rõ |
| **Ra file APK** | `Editor/BuildAndroid.cs` + `build-apk.sh` + `.github/workflows/build-apk.yml` | **chương 11** |
| **Không có Unity vẫn ra APK** | `.github/workflows/build-apk.yml` (GameCI) | chương 11 §1 |
| Mở project không cần tạo mới | `Packages/manifest.json` + `ProjectSettings/` 16 file | chương 11 §2.2 |
| FX chạy được trên máy thật | `Editor/AssetImportSetup.cs` | `FindUnreadableAtlases()` trước build |
| Icon app không xám | `Editor/IconGenerator.cs` | menu 6c |
| CI không treo vì dialog | `Editor/EditorDialogs.cs` | `Application.isBatchMode` |

Tiếp: **`06-toi-uu-android.md`**.
