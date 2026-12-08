# CHƯƠNG 10 — HỆ NHIỆM VỤ & SINH SCENE BẰNG MỘT CÚ BẤM

> Chương này giải quyết hai câu hỏi mà 9 chương trước **chưa trả lời thoả đáng**:
>
> 1. *"Tôi đã dựng xong hệ thống, nhưng người chơi mới vào thì làm gì trước?"*
> 2. *"Dựng 120 GameObject trong Hierarchy bằng tay — có cách nào nhanh hơn không?"*
>
> Cả hai đều được giải bằng code thật đã có trong repo, kèm hướng dẫn thao tác Editor.
> Toàn bộ theo đúng chuỗi: **Ý tưởng → Kiến trúc dữ liệu → Thuật toán & công thức →
> Code C# hoàn chỉnh → Thao tác trong Unity Editor**.

---

## 10.1. HỆ NHIỆM VỤ

### 10.1.1. Ý tưởng thiết kế

Một game tu tiên mobile sống bằng **chu kỳ "mục tiêu ngắn → thưởng → mục tiêu mới"**.
Nếu không có lớp nhiệm vụ, người chơi mở game thấy 6 nút nhưng không quyết định được
bấm gì — đây là nguyên nhân số 1 khiến người chơi rời game trong 60 giây đầu.

Ba nguyên tắc thiết kế nhiệm vụ cho tu tiên:

**a) Nhiệm vụ phải dạy cơ chế, không chỉ bắt làm việc.**
Nhiệm vụ "Hái 3 linh thảo" không phải để lấy cỏ — nó dạy người chơi rằng *linh thảo mọc
quanh động phủ và bấm TƯƠNG TÁC để hái*. Nhiệm vụ "Tĩnh tọa 30 giây" dạy rằng *đứng yên +
thiền mới là nguồn tu vi bền vững*, quan trọng hơn giết quái.

**b) Chuỗi tuyến tính cho 15 phút đầu, phân nhánh sau đó.**
Người mới cần **một** hướng đi. Nếu hiện 5 nhiệm vụ cùng lúc ở màn hình đầu, họ sẽ tê liệt.
Chuỗi 7 nhiệm vụ tân thủ nối bằng `nextQuest` giải quyết việc này: luôn chỉ có 1–2 nhiệm vụ mở.

**c) Phần thưởng phải "mở ra cơ chế mới", không chỉ là số.**
Thưởng 2 Tụ Khí Đan ở nhiệm vụ 2 dạy người chơi rằng *đan dược dùng được từ túi đồ*.
Thưởng 150 linh thạch ở nhiệm vụ 3 dạy rằng *linh thạch mua được ở cửa hàng*.
Con số chỉ là phương tiện.

**Bảng 10.1 — 7 nhiệm vụ tân thủ và cơ chế chúng dạy**

| # | Nhiệm vụ | Cơ chế được dạy | Thời gian |
|---|---|---|---|
| 1 | Khai mở linh căn | Thanh tu vi tự chạy, bậc cảnh giới là gì | 2–4 phút |
| 2 | Hái linh thảo | Joystick + nút TƯƠNG TÁC + layer Interactable | 2 phút |
| 3 | Luyện đan đầu tay | Panel luyện đan + thanh hỏa hầu + vùng vàng | 3 phút |
| 4 | Trừ yêu bảo vệ động phủ | Chiến đấu + phi kiếm bay tự đánh | 3 phút |
| 5 | Tĩnh tọa ngộ đạo | Nút TĨNH TỌA + tốc độ tu vi khi thiền | 30 giây |
| 6 | Lần đột phá đầu tiên | Nút ĐỘT PHÁ + ải bậc (chưa có lôi kiếp) | 1 phút |
| 7 | Bậc 5 — mở bí cảnh | Điều kiện mở khoá nội dung (cổng bí cảnh) | 15–30 phút |

→ Tổng **~30 phút** đến hết chuỗi. Đúng khung "core loop trung bình 15–60 phút" của Chương 1.

---

### 10.1.2. Kiến trúc dữ liệu

**Hình 10.1 — Sơ đồ quan hệ**

```
                    ┌──────────────┐
                    │   QuestSO    │  (ScriptableObject, 1 asset = 1 nhiệm vụ)
                    ├──────────────┤
                    │ questId      │◄──── khoá duy nhất, dùng trong save
                    │ displayName  │
                    │ description  │
                    │ category     │
                    │ prerequisite │────┐ tự tham chiếu (đồ thị có hướng)
                    │ nextQuest    │────┘
                    │ objectives[] │───► QuestObjective { type, targetId, requiredCount }
                    │ reward       │───► QuestReward { stones, exp, itemIds[], counts[] }
                    └──────────────┘
                            │
                            │  GameBalance.quests[]  (mảng registry)
                            ▼
                    ┌──────────────┐
                    │ QuestManager │  (MonoBehaviour singleton)
                    ├──────────────┤
                    │ _byId        │ Dictionary<string, QuestSO>
                    │ _progress    │ Dictionary<string, int[]>
                    │ _active      │ List<string>   (≤ 6)
                    │ _completed   │ List<string>
                    └──────────────┘
                       ▲       │
        EventBus ──────┘       └──────► EventBus.QuestProgressChanged
     (EnemyKilled,                        QuestListChanged
      ItemAdded, …)                      QuestAccepted / QuestCompleted
                                              │
                                              ▼
                                    ┌──────────────────┐
                                    │  QuestPanelUI    │
                                    │  panel + tracker │
                                    └──────────────────┘
```

**Tại sao `QuestSO` chứ không phải JSON/CSV?**

| Tiêu chí | `QuestSO` | JSON | CSV |
|---|---|---|---|
| Tham chiếu trực tiếp asset khác (`nextQuest`, `icon`) | ✅ kéo thả | ❌ phải ghi id | ❌ |
| Unity Inspector sửa được | ✅ | ❌ | ❌ |
| Version control (diff đọc được) | ✅ YAML text | ✅ | ✅ |
| Build không cần parser riêng | ✅ | ❌ | ❌ |
| Designer không cần lập trình | ✅ | ⚠️ | ⚠️ |

→ `QuestSO` thắng tuyệt đối cho **nội dung có tham chiếu chéo**. CSV chỉ hợp cho bảng số
thuần (như `bang-canh-gioi.csv` của Chương 2).

**Bảng 10.2 — Từng field của `QuestSO`**

| Field | Kiểu | Ý nghĩa | Ghi chú |
|---|---|---|---|
| `questId` | `string` | Khoá duy nhất | Chữ thường + `_`; dùng trong save, không đổi sau khi phát hành |
| `displayName` | `string` | Tên hiện trên UI | |
| `description` | `string` | Lời thoại / mô tả | `[TextArea(3,8)]` cho nhiều dòng |
| `icon` | `Sprite` | Icon 24×24 | Tuỳ chọn |
| `category` | `QuestCategory` | Tân Thủ / Chính Tuyến / Phụ / Ngày / Sự Kiện | Dùng để lọc UI |
| `requiredGlobalStage` | `int` | Bậc tối thiểu để mở | 1 = từ đầu |
| `prerequisite` | `QuestSO` | Phải xong nhiệm vụ này trước | Tạo thành chuỗi |
| `nextQuest` | `QuestSO` | Tự nhận khi xong nhiệm vụ này | |
| `objectives[]` | `QuestObjective[]` | Danh sách mục tiêu | Xong **tất cả** mới hoàn thành |
| `reward` | `QuestReward` | Linh thạch / tu vi / vật phẩm | |
| `autoAccept` | `bool` | Tự nhận khi đủ điều kiện | Bật cho nhiệm vụ tân thủ |
| `showInHudTracker` | `bool` | Hiện ở tracker góc màn hình | Tắt cho nhiệm vụ phụ |

---

### 10.1.3. Thuật toán & công thức

#### (1) Tiến độ và phần trăm hoàn thành

Mỗi mục tiêu có tiến độ `p[i] ∈ [0, requiredCount[i]]`. Phần trăm nhiệm vụ:

```
completion = Σ p[i]  /  Σ requiredCount[i]
```

Ví dụ nhiệm vụ có 2 mục tiêu: giết 3 quái (`p=3`) và thu 5 thảo (`p=2`):

```
completion = (3 + 2) / (3 + 5) = 5/8 = 62,5%
```

Thanh tiến độ HUD hiện `Mathf.RoundToInt(completion × 100)`.

#### (2) Cộng dồn mục tiêu — quy tắc khớp

Khi có event `(type, targetId, amount)`, mục tiêu `i` được cộng nếu:

```
khop  ⟺  obj[i].type == type
        AND  ( obj[i].targetId == ""  OR  obj[i].targetId == targetId )
        AND  p[i] < obj[i].requiredCount
```

Sau đó:

```
p[i] = min( obj[i].requiredCount,  p[i] + amount )
```

**Quan trọng:** `targetId` rỗng nghĩa là "đếm mọi thứ thuộc loại đó". Nhờ vậy cùng một code
xử lý được cả "diệt 5 quái bất kỳ" và "diệt 3 Yêu Thú Lang cụ thể" mà không cần if riêng.

#### (3) `ReachStage` — mục tiêu KHÔNG cộng dồn

Với mục tiêu "đạt bậc N", việc cộng `+1` khi `StageChanged` là **sai** — người chơi có thể
nhảy 2 bậc một lúc (qua độ kiếp), hoặc đã ở bậc cao hơn N khi nhận nhiệm vụ.

Công thức đúng:

```
p[i] = (currentGlobalStage >= N) ? requiredCount : 0
```

Hàm này chạy ở **hai thời điểm**: khi nhận nhiệm vụ (`EvaluateInstantObjectives`) và khi
`StageChanged`. Nhờ vậy nhiệm vụ "đạt bậc 5" mà người chơi đang ở bậc 7 sẽ hoàn thành tức thì.

#### (4) Điều kiện mở khoá

```
unlocked(q) ⟺  q.prerequisite == null  OR  isCompleted(q.prerequisite)
             AND  currentGlobalStage >= q.requiredGlobalStage
```

#### (5) Phần thưởng tu vi — KHÔNG nhân hệ số linh căn

Đây là quyết định cân bằng quan trọng. Tu vi từ **thiền** đi qua công thức đầy đủ:

```
Gain_thiền = BaseRate × RootMultiplier × ManualMultiplier × DensityMultiplier
```

Nhưng tu vi thưởng nhiệm vụ là **"ngộ đạo" một lần** — cộng thẳng:

```
currentCultivation += reward.cultivationExp
```

**Lý do:** nếu nhân hệ số, người chơi có Thiên Linh Căn (×2,5–3,0) sẽ nhận gấp 3 lần thưởng
nhiệm vụ so với người có Phế Linh Căn — biến một hệ thống **hướng dẫn** thành hệ thống
**khuếch đại bất công**. Thưởng nhiệm vụ phải công bằng cho mọi linh căn.

---

### 10.1.4. Code C# hoàn chỉnh

> **Đã có trong repo — không viết lại ở đây.** Ba file dưới đây là bản đầy đủ, không có `...`:
>
> | File | Dòng | Nội dung |
> |---|---|---|
> | `Scripts/Data/QuestSO.cs` | ~160 | `QuestObjectiveType` (7 loại), `QuestObjective`, `QuestReward`, `QuestCategory`, `QuestSO` + `Validate()` |
> | `Scripts/Core/QuestManager.cs` | ~575 | Singleton, 5 event hook, cộng dồn, hoàn thành, thưởng, save/load, `DebugDumpState()` |
> | `Scripts/UI/QuestPanelUI.cs` | ~330 | Panel danh sách + tracker HUD 3 dòng, tách host/content |
>
> Đọc trực tiếp trên đĩa hoặc bản mirror `docs/tu-tien/code/`.

**Các đoạn quan trọng nhất, trích nguyên văn:**

**a) Cộng dồn mục tiêu** — `QuestManager.AdvanceMatching()`:

```csharp
private void AdvanceMatching(QuestObjectiveType type, string targetId, int amount)
{
    if (amount <= 0) return;

    for (int a = 0; a < _active.Count; a++)
    {
        QuestSO quest = GetQuest(_active[a]);
        if (quest == null || quest.objectives == null) continue;
        if (!_progress.TryGetValue(quest.questId, out int[] arr) || arr == null) continue;

        bool changed = false;

        for (int i = 0; i < quest.objectives.Length && i < arr.Length; i++)
        {
            QuestObjective o = quest.objectives[i];
            if (o == null || o.type != type) continue;

            // targetId rỗng trong mục tiêu = đếm mọi thứ.
            if (!string.IsNullOrEmpty(o.targetId) &&
                !string.Equals(o.targetId, targetId, StringComparison.Ordinal))
                continue;

            int need = Mathf.Max(1, o.requiredCount);
            if (arr[i] >= need) continue;

            arr[i] = Mathf.Min(need, arr[i] + amount);
            changed = true;
        }

        if (!changed) continue;

        RaiseProgress(quest);
        CheckCompletion(quest);
    }
}
```

**b) Đánh giá tức thì khi nhận nhiệm vụ** — `EvaluateInstantObjectives()`:

```csharp
if (o.type == QuestObjectiveType.ReachStage)
{
    int stage = cultivation != null ? cultivation.GlobalStage : 1;
    int target = Mathf.Max(1, o.requiredGlobalStage);
    arr[i] = Mathf.Clamp(stage >= target ? o.requiredCount : 0, 0, o.requiredCount);
}
```

**c) Lưu tiến độ theo khoá ghép** — `Capture()`:

```csharp
foreach (KeyValuePair<string, int[]> kv in _progress)
{
    int[] arr = kv.Value;
    if (arr == null) continue;
    for (int i = 0; i < arr.Length; i++)
    {
        if (arr[i] <= 0) continue;
        list.Add(new ObjectiveProgress(kv.Key, i, arr[i]));
    }
}
```

`ObjectiveProgress` là `struct` `{ questId, objectiveIndex, current }` — **không** phụ thuộc
thứ tự mảng, nên chèn thêm mục tiêu vào giữa asset không làm hỏng save cũ.

---

### 10.1.5. Hướng dẫn thao tác trong Unity Editor

#### Bước 1 — Chạy seeder (10 giây)

```
Menu: Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ
```

Console phải hiện:

```
[QuestSeeder] ✅ Đã tạo 7 nhiệm vụ tân thủ tại Resources/Data/Quests.
```

Kiểm tra: `Project ▸ Assets/_Project/Resources/Data/Quests/` phải có 7 asset
`Quest_01_LinhCan` … `Quest_07_BiCanh`.

#### Bước 2 — Gán QuestManager vào scene

Bấm **`Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)`** — builder tự tạo `QuestManager` trên
`=== SYSTEMS ===` và gán `inventory` reference.

Nếu dựng tay:

```
Hierarchy ▸ chuột phải ▸ Create Empty  →  đặt tên "QuestManager"
Inspector ▸ Add Component ▸ Quest Manager
  ├─ All Quests        : (để trống — tự lấy từ GameBalance.quests)
  ├─ Auto Accept       : ✔
  ├─ Auto Start First  : ✔
  ├─ Inventory         : kéo === SYSTEMS === (InventorySystem) vào
  └─ Cultivation       : kéo Player (CultivationManager) vào
```

#### Bước 3 — Kiểm tra GameBalance

```
Project ▸ Resources/Data/GameBalance.asset ▸ Inspector
  └─ Header "Nhiệm vụ"
     └─ Quests  [7]   ◄── phải có 7 phần tử, kéo thả được
```

Nếu mảng rỗng: chạy lại menu `5c`.

#### Bước 4 — Gắn panel nhiệm vụ

```
Canvas_Quest (Canvas, sortingOrder 24)
└─ Panel_Quest        ← CanvasGroup (alpha 0 lúc đầu) + QuestPanelUI
   └─ Content         ← Image nền + VerticalLayoutGroup
      ├─ Title        TMP_Text "NHIỆM VỤ"
      ├─ Txt_Empty    TMP_Text "Chưa có nhiệm vụ nào."
      └─ List         (VerticalLayoutGroup, spacing 10)
```

`Inspector ▸ QuestPanelUI`:

| Field | Gán |
|---|---|
| `Panel Root` | `Panel_Quest/Content` |
| `Canvas Group` | `Content` (CanvasGroup) |
| `List Container` | `Panel_Quest/Content/List` |
| `Quest Entry Prefab` | `Prefabs/QuestEntry.prefab` |
| `Close Button` | `Btn_Close` |
| `Header Text` | `Title` |
| `Empty Text` | `Txt_Empty` |
| `Tracker Text` | `Canvas_HUD/.../Txt_QuestTracker` |

> ⚠️ **Bẫy quan trọng:** `QuestPanelUI` phải nằm trên `Panel_Quest` (host **luôn active**),
> còn object `Content` mới là thứ bị `SetActive(false)`. Nếu gắn script lên `Content` và tắt nó,
> `OnEnable` không chạy ⇒ tracker HUD **không bao giờ** cập nhật.

#### Bước 5 — Prefab `QuestEntry` (nếu chưa có)

Builder tự sinh `Prefabs/QuestEntry.prefab`. Cấu trúc:

```
QuestEntry (Image + Button, RectTransform 780×148)
├─ Name     TMP 26px, màu giấy      ← đọc bởi labels[0]
├─ Desc     TMP 20px, màu xám       ← labels[1]
└─ Status   TMP 20px, canh phải     ← labels[2]
```

> Thứ tự 3 TMP trong Hierarchy **phải đúng** thứ tự trên — script đọc theo
> `GetComponentsInChildren<TMP_Text>()`, tức thứ tự duyệt cây.

#### Bước 6 — Test trong Play mode

1. Bấm **Play**. Tracker góc phải trên phải hiện: `▸ Khai mở linh căn  0%`
2. Bấm nút **NHIỆM VỤ** → bảng mở, 1 nhiệm vụ "Khai mở linh căn".
3. Mở **Debug Console** (phím `~` trong Editor) → bấm **+10.000 tu vi** → **Nhảy +5 bậc**.
4. `EventBus.StageChanged` bắn ⇒ nhiệm vụ 1 hoàn thành ⇒ `Toast` hiện "Hoàn thành: Khai mở linh căn"
   ⇒ nhiệm vụ 2 tự nhận (do `nextQuest`) ⇒ tracker hiện `▸ Hái linh thảo  0%`.
5. Đi hái 3 Linh Thảo → tracker nhảy `33% → 66% → 100%` → thưởng 2 Tụ Khí Đan.
6. Kiểm tra Console: không có `NullReferenceException`.

#### Bước 7 — Debug khi nhiệm vụ không tiến triển

| Triệu chứng | Nguyên nhân | Cách sửa |
|---|---|---|
| Tracker trống | `QuestPanelUI` bị tắt cùng panel | Script lên host active, chỉ ẩn `Content` |
| Giết quái không tăng | `EnemyAI.enemyId` khác `targetId` trong QuestSO | Mở `EnemyAI` xem `enemyId`, sửa QuestSO cho khớp |
| `CollectItem` không tăng | `ItemAdded` bị `silent: true` | Kiểm tra `InventorySystem.AddItem(..., silent: false)` |
| Không tự nhận nhiệm vụ 2 | `nextQuest` chưa gán | Mở `Quest_01_LinhCan.asset` ▸ Next Quest |
| Toàn bộ không có gì | `GameBalance.quests` rỗng | Chạy lại menu `5c` |

Dùng `ContextMenu ▸ Debug: In trạng thái nhiệm vụ` trên component `QuestManager` để in
toàn bộ trạng thái ra Console.

---

## 10.2. SINH SCENE BẰNG MỘT CÚ BẤM

### 10.2.1. Ý tưởng thiết kế

Chương 3 (`04-lo-trinh-8-giai-doan.md`) hướng dẫn dựng tay 8 giai đoạn — cần thiết để **hiểu**
kiến trúc, nhưng mất 4–8 giờ. Với người chỉ muốn *thấy game chạy được* trước khi tin vào
tài liệu, đó là rào cản quá lớn.

**Giải pháp:** một script Editor dựng đúng cấu trúc bằng API và gán reference bằng
`SerializedObject`. Chạy 5 giây, bấm Play, có game.

**Hai chế độ song song — không loại trừ nhau:**

| Cách | Thời gian | Dùng khi |
|---|---|---|
| Dựng tay theo Chương 3 | 4–8 giờ | Muốn hiểu từng reference; sẽ thay art thật |
| `PlayableSceneBuilder` | 5 giây | Muốn thấy kết quả trước; sau đó sửa dần scene sinh ra |

Scene builder sinh ra **cùng cấu trúc** mà Chương 3 hướng dẫn — nên có thể dùng nó như
"đáp án" để đối chiếu khi dựng tay.

---

### 10.2.2. Kiến trúc dữ liệu

Scene builder không có "dữ liệu" riêng — nó đọc từ ba nguồn:

```
GameBalance.asset ──┬──► realms[10]    → CharacterStats.realms (để ResolveSubStage)
                    ├──► items[]       → LootDropper.commonLoot, ShopSystem.entries
                    ├──► manuals[]     → AutoBattleController.activeManual
                    └──► quests[]      → QuestManager (gián tiếp qua GameBalance)

Layer names ────────┴──► EnsureLayers() ghi vào ProjectSettings/TagManager.asset

Sprite placeholder ─────► SaveSpriteAsset() ghi PNG vào Art/Generated rồi import
```

**Bảng 10.3 — Cấu trúc Hierarchy mà builder sinh ra**

| Nhóm | GameObject | Component |
|---|---|---|
| Bootstrap | `=== BOOTSTRAP ===` | `GameBootstrap` (tạo hệ thống còn thiếu) |
| Game | `=== GAME ===` | `SaveManager`, `GameManager` |
| Systems | `=== SYSTEMS ===` | `InventorySystem`, `AlchemySystem`, `ShopSystem`, `LootDropper`, `QuestManager` |
| FX | `=== FX ===` | `FxSpawner`, `FloatingTextPool`, `ObjectPooler` |
| Tribulation | `TribulationDirector` | `TribulationStateMachine` + `StormCloud` (SpriteRenderer ẩn) |
| Player | `Player` | `SpriteRenderer` + `Rigidbody2D` + `CapsuleCollider2D` + `CharacterStats` + `CultivationManager` + `PlayerController` + `FlyingSwordController` + `AutoBattleController` |
| Camera | `Main Camera` | `Camera` (ortho 10) + `AudioListener` + `CameraShaker` + `PixelPerfectCamera`* + `SimpleCameraFollow` |
| World | `World` / `Ground`, `Decor_Rock_0..7`, `Walls` ×4 | `SpriteRenderer`, `BoxCollider2D` |
| Enemies | `Enemies/Enemy_YeuThuLang_0..3` | `SpriteRenderer` + `Rigidbody2D` + `CapsuleCollider2D` + `CharacterStats` + `EnemyAI` |
| Interactables | `World_Interactables/Portal`, `Herb_0..5` | `SpriteRenderer` + `BoxCollider2D`/`CircleCollider2D` + `ScenePortal`/`HerbPickup` |
| HUD | `Canvas_HUD` (10) | `HudController` + 3 thanh + 7 nút + `VirtualJoystick` + `Txt_QuestTracker` |
| Panels | `Canvas_Inventory` (20), `Canvas_Alchemy` (21), `Canvas_Settings` (22), `Canvas_Shop` (23), `Canvas_Quest` (24) | `InventoryPanelUI`, `AlchemyPanelUI`, `SettingsPanelUI`, `ShopPanelUI`, `QuestPanelUI` |
| Popup | `Canvas_Popup` (40) | `ToastUI`, `OfflineReportPanel`, `TribulationHud`, `ScreenFader` |
| Event | `EventSystem` | `EventSystem` + `StandaloneInputModule` |

\* `PixelPerfectCamera` là **tuỳ chọn** — builder tìm bằng reflection, không có package thì bỏ qua.

---

### 10.2.3. Thuật toán & công thức

#### (1) Đảm bảo layer tồn tại trước khi dùng

`LayerMask.NameToLayer("Enemy")` trả **−1** nếu layer chưa khai báo. Gán
`gameObject.layer = -1` sẽ ném lỗi và **mọi** `Physics2D.OverlapCircle` với mask `Enemy`
không tìm thấy gì — kiếm bay không đánh, nút Tương Tác không hiện.

```
for name in ["Ground","Player","Enemy","EnemyProjectile","Sword","Interactable"]:
    if name not in existing_layers:
        find first empty slot index 8..31
        write name into slot
```

Slot `0..7` là layer builtin (Default, TransparentFX, Ignore Raycast, …, UI) — **không** được ghi đè.

#### (2) Sprite placeholder phải là **asset**, không phải texture runtime

```
sai:  Texture2D tex = new Texture2D(...)      → object runtime, không GUID
      Sprite.Create(tex, ...)                  → lưu scene: reference = null

đúng: Texture2D → EncodeToPNG() → File.WriteAllBytes(Art/Generated/x.png)
      AssetDatabase.ImportAsset()
      TextureImporter: Point / PPU 16 / Uncompressed / Single
      AssetDatabase.LoadAssetAtPath<Sprite>(path)   → có GUID thật
```

Đây là lỗi **tệ nhất** có thể gặp khi viết tool sinh scene: chạy thấy đẹp, lưu scene, mở lại
project → toàn bộ hình biến mất và không có log lỗi nào.

#### (3) `Image.type = Filled` yêu cầu `sprite != null`

Unity bỏ qua `fillAmount` khi `Image.sprite == null`. Thanh máu sẽ **đầy 100% vĩnh viễn**
dù người chơi mất máu.

```
fix: gán một sprite 8×8 trắng (UiSprite) cho mọi Image dùng Type.Filled:
     thanh máu, thanh linh lực, thanh tu vi, thanh hỏa hầu, thanh tiến độ độ kiếp
```

#### (4) Gán field `long` phải dùng `longValue`

`SerializedPropertyType.Integer` bao gồm cả `int`, `long`, `ulong`, `byte`… Nhưng `intValue`
chỉ 32-bit. Field `EnemyAI.cultivationReward` (`long`) và `CultivationManager.lastActiveUtcTicks`
(`long`, ~6×10¹⁷) sẽ **tràn số** nếu dùng `intValue`.

```
if prop.propertyType == Integer:
    if prop.type in {"long", "ulong"}:  prop.longValue = value
    else:                               prop.intValue  = (int)value
```

#### (5) Gán enum phải dùng `intValue`, không phải `enumValueIndex`

```
enumValueIndex = chỉ số trong danh sách tên
intValue       = giá trị số thật
```

Với `SpiritElement { None = 0, Kim = 1, Mộc = 2, … }` hai giá trị trùng nhau nên bug **không
biểu hiện**. Nhưng chỉ cần ai đó viết `None = -1` (thói quen phổ biến để biểu diễn "chưa gán")
là toàn bộ enum lệch một bậc — và bug xuất hiện ở nơi khác hoàn toàn.

#### (6) Host active / Content ẩn

```
sai:   panel.SetActive(false)          → OnEnable không chạy → không nhận event
đúng:  panel (host, script ở đây) luôn active
       panel/Content.SetActive(false)  → chỉ nội dung ẩn
```

Áp dụng cho `OfflineReportPanel`, `TribulationHud`, `QuestPanelUI`.

---

### 10.2.4. Code C# hoàn chỉnh

> **Đã có trong repo:**
>
> | File | Dòng | Nội dung |
> |---|---|---|
> | `Editor/PlayableSceneBuilder.cs` | ~2.100 | 62 hàm: `Build()`, `BuildEnvironment()`, `BuildPlayer()`, `BuildSystems()`, `BuildUI()`, 5 hàm `Build*Panel()`, `WirePlayer()`, `EnsureLayers()`, `SaveSpriteAsset()`, `SetField()` |
> | `Editor/QuestSeeder.cs` | ~186 | 7 nhiệm vụ + `CreateQuest()` + `EnsureFolder()` |
> | `Scripts/UI/SimpleButtonTint.cs` | ~70 | phản hồi chạm cho nút tự sinh (không cần sprite trạng thái) |
>
> Không có đoạn `...` nào — mở file trên đĩa.

**Hàm `SetField` — trái tim của builder** (trích nguyên văn):

```csharp
private static void SetField(UnityEngine.Object target, string fieldName, object value)
{
    if (target == null)
    {
        Debug.LogWarning($"[SceneBuilder] SetField: target null (field '{fieldName}').");
        return;
    }

    var so = new SerializedObject(target);
    SerializedProperty prop = so.FindProperty(fieldName);
    if (prop == null)
    {
        Debug.LogWarning($"[SceneBuilder] '{target.GetType().Name}' không có field tuần tự hoá '{fieldName}'.");
        return;
    }

    switch (prop.propertyType)
    {
        case SerializedPropertyType.ObjectReference:
            prop.objectReferenceValue = value as UnityEngine.Object;
            break;

        case SerializedPropertyType.String:
            prop.stringValue = value as string ?? string.Empty;
            break;

        case SerializedPropertyType.Boolean:
            prop.boolValue = value is bool b && b;
            break;

        case SerializedPropertyType.Integer:
            // long/ulong dùng chung propertyType Integer nhưng phải set longValue,
            // set intValue sẽ tràn số khi giá trị > 2.1 tỷ.
            if (prop.type == "long" || prop.type == "ulong" || prop.type == "long long")
                prop.longValue = Convert.ToInt64(value);
            else
                prop.intValue = Convert.ToInt32(value);
            break;

        case SerializedPropertyType.LayerMask:
            prop.intValue = value is LayerMask lm ? lm.value : Convert.ToInt32(value);
            break;

        case SerializedPropertyType.Float:
            prop.floatValue = Convert.ToSingle(value);
            break;

        case SerializedPropertyType.Enum:
            // `enumValueIndex` là CHỈ SỐ trong danh sách tên enum, KHÔNG phải giá trị.
            // `intValue` mới là giá trị thật.
            prop.intValue = Convert.ToInt32(value);
            break;

        default:
            Debug.LogWarning($"[SceneBuilder] Field '{fieldName}' kiểu {prop.propertyType} chưa hỗ trợ.");
            break;
    }

    so.ApplyModifiedPropertiesWithoutUndo();
}
```

---

### 10.2.5. Hướng dẫn thao tác trong Unity Editor

#### Điều kiện tiên quyết

| # | Việc cần làm | Menu |
|---|---|---|
| 1 | Import bảng cảnh giới | `Tu Tiên ▸ 1. Import Realm Table (CSV)` |
| 2 | Seed vật phẩm / công pháp | `Tu Tiên ▸ 5. Seed Content Mẫu` |
| 3 | Seed nhiệm vụ | `Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ` |
| 4 | Kiểm tra | `Tu Tiên ▸ 2. Validate Data` → `OK — dữ liệu hợp lệ` |

#### Chạy builder

```
Menu: Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)
```

Script sẽ:

1. Kiểm tra `GameBalance.asset` tồn tại và có ≥ 10 `RealmSO` (nếu thiếu → hộp thoại chặn).
2. Tạo **6 layer** còn thiếu trong `ProjectSettings/TagManager.asset`.
3. Tạo thư mục `Scenes/`, `Prefabs/`, `Art/Generated/` bằng `AssetDatabase.CreateFolder`.
4. Sinh **~18 sprite PNG** vào `Art/Generated` (lần đầu), import với Point/PPU 16.
5. Tạo scene mới, dựng toàn bộ Hierarchy theo Bảng 10.3.
6. Gán reference bằng `SerializedObject`.
7. Lưu `Assets/_Project/Scenes/Demo_Cave.unity` + thêm vào **Scenes In Build**.

Console kết thúc bằng:

```
[SceneBuilder] ✅ Đã tạo Assets/_Project/Scenes/Demo_Cave.unity
  • Bấm Play để chơi thử ngay (Editor).
  • Build APK: File ▸ Build Settings ▸ Build.
  • Đã thêm scene vào Scenes In Build (tổng 1).
  • Quái trong demo máu thấp và tắt rơi đồ — an toàn để test.
  • Đổi sang sprite thật: thay SpriteRenderer của Player/Enemy (PPU 16, Point filter).
```

#### Kiểm tra sau khi sinh

| Kiểm tra | Kỳ vọng |
|---|---|
| Hierarchy | 8 nhóm gốc: `=== BOOTSTRAP ===`, `=== GAME ===`, `=== SYSTEMS ===`, `=== FX ===`, `Main Camera`, `Player`, `World`, `Enemies`, `World_Interactables`, 6 Canvas, `EventSystem` |
| `Player ▸ Inspector` | 7 component, `CharacterStats.realms` có **10 phần tử** |
| `=== SYSTEMS === ▸ LootDropper` | `Common Loot` có các dòng dược liệu (không rỗng) |
| `=== SYSTEMS === ▸ ShopSystem` | `Entries` có tối đa 8 món |
| `Main Camera` | Orthographic, Size = 10, có `SimpleCameraFollow.target = Player` |
| `Project Settings ▸ Tags and Layers` | Layer 8..13: `Ground`, `Player`, `Enemy`, `EnemyProjectile`, `Sword`, `Interactable` |
| `File ▸ Build Settings ▸ Scenes In Build` | `Demo_Cave` đã được tick |

#### Bấm Play — những gì phải xảy ra

| Thời điểm | Hiện tượng |
|---|---|
| 0,0 s | Scene sáng lên, Player (hình người 16×24 màu ngà) ở giữa |
| 0,1 s | 3 thanh HUD hiện giá trị: máu 180/180, tu vi 0/120 |
| 0,5 s | Tracker góc phải: `▸ Khai mở linh căn  0%` |
| Ngay | 1 phi kiếm bay vòng quanh Player |
| Chạm nửa trái | Joystick nổi lên dưới ngón, Player di chuyển |
| Lại gần bụi cỏ | Nút **TƯƠNG TÁC** hiện → bấm → nhận Linh Thảo + toast |
| Đứng yên 0,3 s | Nút **TĨNH TỌA** hiện → bấm → vòng tròn phép + tu vi tăng nhanh |
| Lại gần Yêu Thú Lang | Kiếm bay tự lao tới, quái mất máu, số sát thương bay lên |
| Bấm **TÚI ĐỒ** | Panel 60 ô, có 3 Hồi Huyết Đan + 2 Tụ Khí Đan |
| Bấm **NHIỆM VỤ** | Panel danh sách, 1 nhiệm vụ đang theo |

#### Sửa sau khi sinh

Builder sinh ra scene **thật**, không phải prefab tạm. Bạn sửa trực tiếp:

| Muốn đổi | Sửa ở đâu |
|---|---|
| Sprite nhân vật | `Project ▸ Art/Generated/char_*.png` → thay bằng sprite thật (giữ PPU 16, Point) |
| Tốc độ quái | `Enemies/Enemy_YeuThuLang_* ▸ EnemyAI ▸ Move Speed / Chase Speed` |
| Số kiếm bay | `Player ▸ FlyingSwordController ▸ Base Sword Count` (1 → 3 → 6 → 9) |
| Bố cục HUD | Kéo thả trực tiếp trong `Canvas_HUD/SafeArea` |
| Màu nền | `World/Ground ▸ SpriteRenderer ▸ Color` |

#### Nếu muốn sinh ở thư mục khác

```
Menu: Tu Tiên ▸ 6b. Tạo Scene Demo ở thư mục tuỳ chọn…
```

Chọn thư mục **bên trong `Assets/`** — scene ngoài `Assets` không được Unity lưu (script
chặn sớm bằng hộp thoại thay vì lỗi giữa chừng).

#### Xử lý sự cố

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Thiếu GameBalance` | Chưa chạy menu 1 | Chạy `Tu Tiên ▸ 1` |
| `Bảng cảnh giới chưa đủ` | CSV import lỗi | Chạy lại menu 1, xem Console |
| Console: `không có field tuần tự hoá 'xxx'` | Bạn đổi tên field trong script | Sửa tên trong `SetField(...)`, hoặc bỏ dòng đó |
| Console: `type … không có field` | Cùng nguyên nhân trên | |
| Hình nhân vật biến mất sau khi mở lại project | Ai đó sửa `SaveSpriteAsset` dùng `new Texture2D` | Xem §10.2.3 (2) |
| Thanh máu luôn đầy | `UiSprite` chưa được gán | Xem §10.2.3 (3) |
| Kiếm bay không đánh được quái | Layer `Enemy` chưa có | Chạy builder (tự tạo layer) hoặc tạo tay trong Tags and Layers |
| Bảng độ kiếp / bế quan không hiện | Host bị tắt cùng panel | Xem §10.2.3 (6) |

---

## 10.3. Ánh xạ yêu cầu → nơi đã hiện thực

| Yêu cầu | Nơi hiện thực |
|---|---|
| Lớp hướng dẫn người chơi mới | `QuestSO` + `QuestManager` + 7 nhiệm vụ tân thủ (§10.1) |
| Nhiệm vụ "giết N quái" | `QuestObjectiveType.KillEnemy` ← `EventBus.EnemyKilled` |
| Nhiệm vụ "thu thập N vật phẩm" | `QuestObjectiveType.CollectItem` ← `EventBus.ItemAdded` |
| Nhiệm vụ "đạt bậc X" | `QuestObjectiveType.ReachStage` ← `EventBus.StageChanged` |
| Nhiệm vụ "luyện đan" | `QuestObjectiveType.BrewPill` ← `EventBus.AlchemyCompleted` |
| Phần thưởng cấu hình được | `QuestReward` trong Inspector |
| Chuỗi nhiệm vụ | `nextQuest` / `prerequisite` (đồ thị có hướng) |
| Lưu tiến độ nhiệm vụ | `QuestSaveState` trong `SaveData.quests` |
| Tracker HUD | `QuestPanelUI.trackerText` (3 dòng) |
| Không phải dựng 120 GameObject bằng tay | `PlayableSceneBuilder` (§10.2) |
| Danh sách API | `05-tham-chieu-code.md` §4.12 |
| Nhật ký thay đổi | `09-tom-tat-thay-doi.md` §5 |

Tiếp: quay lại **`04-lo-trinh-8-giai-doan.md`** để dựng tay từng giai đoạn, hoặc
**`06-toi-uu-android.md`** nếu đã chạy được trên máy thật.
