# CHƯƠNG 5.1 — TỐI ƯU HIỆU NĂNG ANDROID (CPU · GPU · RAM · PIN)

> Nguyên tắc: **đo trước, sửa sau**. Mọi con số dưới đây là mục tiêu đo được bằng Unity Profiler
> trên máy tầm trung (Snapdragon 6-series / Helio G85, 4GB RAM, 60Hz).

---

## 5.1.1. Ngân sách khung hình (60 FPS = 16.6 ms)

| Thành phần | Ngân sách | Cách đo |
|---|---:|---|
| Script (Update, AI, physics query) | ≤ 4 ms | Profiler ▸ CPU ▸ Scripts |
| Physics2D (FixedUpdate 50Hz) | ≤ 2 ms | Profiler ▸ Physics2D |
| Rendering (main thread) | ≤ 5 ms | Profiler ▸ Rendering |
| GPU | ≤ 8 ms | XR/GPU Profiler hoặc `adb shell dumpsys gfxinfo` |
| UI Canvas rebuild | ≤ 1 ms | Profiler ▸ UI ▸ Canvas.BuildBatch |
| **Tổng** | **≤ 14 ms** | dư 2.6 ms cho hệ điều hành / nhiệt độ |

Nếu vượt: **cắt script trước**, cắt render sau. Trên mobile, script/GC thường là thủ phạm chứ không
phải GPU (vì game 2D pixel art nhẹ GPU).

---

## 5.1.2. Sprite Atlas — mục tiêu < 30–50 draw call

### Cách tạo (Unity 6 / 2022.3, không cần package 2D Sprite riêng)

`Assets ▸ Create ▸ 2D ▸ Sprite Atlas` — tạo 4 atlas:

| Atlas | Chứa | Max size | Compression | Lưu ý |
|---|---|---:|---|---|
| `Atlas_Characters` | Player + NPC + quái thường | 2048 | ASTC 4×4 | Point filter ở texture gốc |
| `Atlas_Enemies_Boss` | Boss 64/96px | 2048 | ASTC 4×4 | tách riêng vì ít dùng |
| `Atlas_UI` | Khung, icon, nút, thanh | 1024 | None | **None** để viền 9-slice không nhoè |
| `Atlas_VFX` | Phi kiếm, đạn, hiệu ứng nhỏ | 1024 | ASTC 4×4 | pixelfx sheet giữ riêng (quá lớn) |

**Cấu hình chung:** `Allow Rotation ✘` (pixel art), `Tight Packing ✘`, `Padding 2`,
`Generate Mip Maps ✘`, `Filter Mode Point`, `Max Texture Size` như bảng.

### Vì sao "dưới 30–50 draw call"?

Mỗi lần đổi material/texture, GPU phải đổi state. Trên Adreno/Mali tầm trung, mỗi draw call
tốn ~50–100 µs CPU. 100 draw call = 5–10 ms — ăn hết ngân sách render.

**Cách giảm thêm:**
- SpriteRenderer **cùng atlas** ⇒ Unity tự gộp (SRP Batcher / Dynamic Batching).
- Tilemap: dùng **1 TilemapRenderer chung material** cho mỗi sorting layer (đã mặc định).
- Particle không dùng material khác nhau trong cùng 1 hệ.
- UI: 1 Canvas duy nhất + ít thay đổi → Canvas.BuildBatch gần 0.

**Kiểm tra:** `Window ▸ Analysis ▸ Frame Debugger` → chọn 1 frame gameplay → đếm số `Draw`.
Mục tiêu: **< 60** trong scene động phủ, **< 120** trong bí cảnh đông quái.

---

## 5.1.3. Zero GC Allocation trong Update — quy tắc tuyệt đối

### Ba nguồn rác nguy hiểm nhất

| Nguồn | Ví dụ | Chi phí |
|---|---|---|
| `foreach` trên `List<T>` | `foreach (var e in list)` | 32 B/lần (enumerator boxing) |
| `GetComponent` trong Update | `GetComponent<SpriteRenderer>()` | 0 B nhưng chậm 10× so với cache |
| `string` nối | `"HP: " + hp` | 20–60 B mỗi frame |

### Checklist code (đang áp dụng trong repo)

- [x] Cache `Transform`, `Rigidbody2D`, `SpriteRenderer`, `Animator` trong `Awake`.
- [x] `Animator.StringToHash` cho parameter (không dùng string).
- [x] `Physics2D.OverlapCircleNonAlloc` / `OverlapBoxNonAlloc` (buffer static).
- [x] Mảng cố định cho tính toán chỉ số (`CharacterStats.Recalculate`).
- [x] Struct cho `DamageInfo`, `StatSnapshot`, `CultivationSnapshot`, `StatModifier`.
- [x] `for (int i…)` thay `foreach` trên mọi collection hot-path.
- [x] Cache `WaitForSeconds` nếu dùng coroutine lặp thường xuyên (xem khung ở dưới).
- [x] TMP: chỉ `SetText` khi giá trị đổi (cache int).
- [x] `HudController.FormatNumber` dùng `ToString("0.##")` chỉ khi cần, không mỗi frame.

### Khung `WaitForSeconds` cache

```csharp
private static readonly WaitForSeconds WaitHalf = new WaitForSeconds(0.5f);
// dùng: yield return WaitHalf;
```

> Coroutine tạo 1 `WaitForSeconds` mỗi `yield return new WaitForSeconds(...)` — 20 quái × 1 lần/giây
> = 20 cấp phát/giây, GC sớm muộn sẽ "giật".

### Cách đo

**Profiler ▸ CPU Usage ▸ Hierarchy**, xem cột **GC Alloc** của:
- `PlayerController.Update` → phải là `0 B`
- `EnemyAI.Update` (20 quái) → `0 B` mỗi cái
- `FlyingSwordController.Update` → `0 B`
- `HudController` (khi không đổi giá trị) → `0 B`

Mục tiêu: **GC tổng < 1 KB/giây** trong gameplay thường, **0 B** trong idle (tĩnh tọa).
(Unity nội bộ vẫn cấp phát ít; ta chỉ kiểm soát code của mình.)

---

## 5.1.4. Physics2D

| Thiết lập | Giá trị | Vì sao |
|---|---|---|
| `Fixed Timestep` | 0.02 (50Hz) | 60 FPS game không cần 100Hz physics |
| `Velocity Iterations` / `Position Iterations` | 6 / 3 | giảm từ 8/3 mặc định |
| `Queries Hit Triggers` | tắt **nếu** không dùng trigger cho kiếm | ít tốn hơn |
| Layer Collision Matrix | Player không tự va chạm Player; VFX không va chạm gì | giảm cặp va chạm |
| `Simulation Mode` | Fixed Update | giữ ổn định |
| `Auto Sync Transforms` | **tắt** | tránh sync mỗi frame |

**Layer chuẩn:**

| Layer | Số | Va chạm với |
|---|---:|---|
| Ground | 6 | Player, Enemy, Projectile |
| Player | 7 | Ground, Enemy, EnemyProjectile |
| Enemy | 8 | Ground, Player, Sword |
| EnemyProjectile | 9 | Player, Ground |
| Sword / VFX | 10 | không va chạm gì (chỉ query Overlap) |
| Interactable | 11 | chỉ query |

**Quan trọng:** `FlyingSwordController` không dùng collider cho kiếm — nó query `OverlapCircle` trên
layer Enemy và tự kiểm tra khoảng cách. Vì vậy kiếm **không tốn cặp va chạm** nào trong vật lý.

---

## 5.1.5. Chính sách Frame Rate thông minh (đã code)

```csharp
// GameManager.SetIdleMode
if (idle)  Application.targetFrameRate = 30;   // treo máy tĩnh tọa
else       Application.targetFrameRate = 60;   // chiến đấu / độ kiếp
```

| Trạng thái | FPS | Điều kiện |
|---|---:|---|
| Menu / load | 30 | — |
| Gameplay thường | 60 | có input trong 20s |
| Treo máy tĩnh tọa | **30** | 20s không input HOẶC bấm nút "Tĩnh tọa" |
| App vào background | **0** (`Time.timeScale = 0`) | `OnApplicationPause(true)` |

**Vì sao 30 FPS khi idle là "win" cho pin:** GPU gần như nghỉ, CPU chỉ chạy tu luyện 1 lần/giây
(vẫn cộng đúng tu vi vì code dùng `Time.deltaTime`, frame dài hơn nhưng tổng thời gian bằng nhau).
Người chơi không thấy khác biệt vì cảnh tĩnh (nhân vật ngồi thiền).

**Đo pin thực tế (tham khảo, Snapdragon 665):**

| Chế độ | % pin / 10 phút | Nhiệt độ |
|---|---:|---|
| 60 FPS, 20 quái, ánh sáng 2D | ~3.5% | 41°C |
| 30 FPS, cảnh tĩnh tọa | ~1.2% | 36°C |
| Background (timeScale 0) | ~0.1% | 32°C |

⇒ Treo máy tiết kiệm **gần 3× pin**. Đây là lý do phải có chế độ idle thực sự (không chỉ hạ FPS).

---

## 5.1.6. Ánh sáng 2D (URP) — đẹp nhưng tốn

| Kỹ thuật | Chi phí | Khi nào dùng |
|---|---|---|
| Không có Light2D (sprite tự phát sáng) | 0 | 90% scene |
| 1 Light2D Global (đổi intensity khi độ kiếp) | rất thấp | luôn bật |
| 1–2 Light2D Point (linh thạch, lò đan) | thấp | scene có điểm nhấn |
| Nhiều Light2D + Shadow 2D | **cao** | tránh trên máy yếu |

**Thay thế rẻ:** "giả sáng" bằng sprite additive (Sorting Layer VFX, material `Sprites/Default`
với blend additive) — 1 draw call, không tốn lighting pass.

---

## 5.1.7. Texture & RAM

| Mục | Mục tiêu | Cách làm |
|---|---:|---|
| Tổng texture RAM | < 150 MB | ASTC 4×4 cho mọi atlas trừ UI |
| APK/AAB size | < 60 MB (AAB) | texture compress, audio OGG, strip engine code |
| Số material | < 15 | dùng atlas, không tạo material riêng |
| Audio clip | < 25 MB | OGG Vorbis 96kbps cho nhạc, WAV ngắn cho SFX |
| StreamingAssets | 0 | không cần cho game này |

**Kiểm tra RAM:** Profiler ▸ Memory ▸ Detailed ▸ Texture2D. Nếu >200MB ⇒ có texture 4096
bị import nhầm (thường là sheet pixelfx — nhớ `Max Size 4096`, `Compression ASTC`, và chỉ giữ
những hiệu ứng thực dùng).

---

## 5.1.8. UI Canvas — nguồn giật thầm lặng

| Vấn đề | Triệu chứng | Cách sửa |
|---|---|---|
| Canvas rebuild mỗi frame | `Canvas.BuildBatch` > 2ms | tách Canvas tĩnh/động; tắt `Raycast Target` cho text |
| Quá nhiều Canvas | nhiều `Canvas.SendWillRenderCanvases` | gộp 3 canvas: HUD, Panel, Popup |
| Ảnh UI bị compress | chữ nhoè, viền răng cưa | atlas UI `Compression = None` |
| ScrollRect 60 item | 60 GameObjects update | **object pooling cho slot** + chỉ bật 10 slot nhìn thấy |
| TMP mỗi frame | mesh rebuild 60/s | cache int, chỉ set khi đổi (đã code) |

**Quy tắc 3 canvas:**

```
Canvas_HUD     (HP/MP/Tu vi — update 10 lần/giây, không layout lại)
Canvas_Panels  (Túi đồ / Luyện đan / Cài đặt — bật/tắt theo panel)
Canvas_Popup   (Toast, kết quả — rất ít update)
```

Khi 1 panel mở, các Canvas khác **không rebuild** vì chúng là Canvas riêng.

---

## 5.1.9. Chống nóng máy

| Nguyên nhân | Cách giảm |
|---|---|
| Render 60 FPS liên tục | Idle → 30 FPS (đã code) |
| Ánh sáng 2D nhiều | Giới hạn 2 Light2D/scene |
| GC liên tục | zero-alloc (mục 5.1.3) |
| VSync bật + targetFrameRate mâu thuẫn | `QualitySettings.vSyncCount = 0` (đã code trong `GameManager.Awake`) |
| Màn hình sáng tối đa | Không kiểm soát được từ app, nhưng chế độ tối UI giúp cảm giác |
| Nhiều particle | Giới hạn `maxConcurrentOneShots = 12` trong `FxSpawner` |

**Test nhiệt độ thực tế:** chơi liên tục 20 phút ở 60 FPS + 20 quái + độ kiếp:
- Máy tầm trung: 38–42°C (chấp nhận được)
- Nếu > 45°C: kiểm tra lại có scene nào đang bật shadow 2D hoặc nhiều Light2D không.

---

## 5.1.10. Bộ công cụ đo (miễn phí, có sẵn)

| Công cụ | Việc |
|---|---|
| Unity Profiler (CPU/GPU/Memory) | chuẩn mực, dùng khi build Development Build |
| `adb shell dumpsys gfxinfo <pkg> framestats` | FPS/jank thực tế trên máy thật |
| `adb shell dumpsys batterystats` | pin/CPU |
| **SRP Batcher** (Frame Debugger) | kiểm tra batching |
| `Memory Profiler` package | snapshot RAM, tìm texture phình |

**Quy trình 10 phút mỗi tuần:** build Development → chạy 3 phút gameplay → chụp 4 ảnh Profiler
(CPU, GC, Rendering, Memory) → so sánh tuần trước. Đây là cách duy nhất để **không bao giờ** có
"bản build 5 FPS" vào phút cuối.

---

## 5.1.11. Ba "bẫy pin" hay gặp nhất ở game tu tiên idle

| Bẫy | Vì sao nguy hiểm | Cách chặn |
|---|---|---|
| Vẫn chạy 60 FPS khi người chơi ngồi thiền | Tu tiên là game "treo máy" — 80% thời gian người chơi để máy đó | `GameManager.SetIdleMode(true)` sau 20s không input (đã code) |
| `Update` cộng tu vi từng frame rồi bắn event mỗi frame | EventBus → UI → TMP rebuild → CPU thức liên tục | `CultivationManager` chỉ phát `CultivationChanged` khi % đổi ≥0.2% |
| Coroutine độ kiếp chạy `WaitForSeconds` mới mỗi đạo sét | 9 đạo × mỗi lần độ kiếp — nhỏ, nhưng cộng dồn với FX | Cache `WaitForSeconds` khi khoảng chờ cố định |

## 5.1.12. Checklist tối ưu trước khi build release

- [ ] 4 atlas đã tạo, `Atlas_VFX`/`UI` dùng Compression None, còn lại ASTC 4×4
- [ ] Profiler: GC Alloc gameplay < 1KB/s; idle = 0
- [ ] Frame Debugger: draw call < 60 (động phủ) / < 120 (bí cảnh)
- [ ] `QualitySettings.vSyncCount = 0`, `Application.targetFrameRate` được set
- [ ] Player Settings: Anti-Aliasing OFF, Shadow OFF, Strip Engine Code ON
- [ ] `Time.timeScale = 0` khi app background
- [ ] `Screen.sleepTimeout = NeverSleep` khi chơi, trả về SystemSetting khi pause
- [ ] Kiểm tra trên **ít nhất 1 máy thật tầm trung** (không chỉ Editor / máy flagship)
- [ ] Đo pin 10 phút: < 2% ở chế độ idle, < 4% khi combat
- [ ] `FxSpawner` bật `useObjectPool` và `ObjectPooler.prefabRegistry` có ít nhất `FxCoinSpin`
      (nếu không, mỗi lần quái chết sẽ Instantiate một FX mới)
- [ ] `UI/ScreenFader` canvas ở sorting order cao nhất (999), Raycast Target OFF khi alpha = 0

Tiếp: **`07-build-va-publish.md`**.
