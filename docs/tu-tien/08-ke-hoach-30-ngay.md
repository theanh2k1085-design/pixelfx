# CHƯƠNG 6 — KẾ HOẠCH 30 NGÀY CHO SOLO DEV

> Giả định: **1 người**, làm **4–6 giờ/ngày**, đã biết C# cơ bản, **chưa từng làm game mobile**.
> Mục tiêu cuối: **APK chơi được trên Android** (không phải bản demo 5 phút).
> Mọi ngày đều có "Definition of Done" — nếu chưa đạt, **không đi tiếp** (nợ kỹ thuật ở giai đoạn 1
> sẽ ăn hết thời gian giai đoạn 4).
>
> Bảng cân bằng & code đã có sẵn trong repo này — nghĩa là bạn **không mất 1–2 tuần đầu** để nghĩ
> số liệu và viết hệ thống nền. Đây là lợi thế lớn nhất: 30 ngày này thực chất là 30 ngày
> "lắp ráp + làm nội dung", không phải 30 ngày "vừa nghĩ vừa code".

---

## Tuần 1 (Ngày 1–7) — "Có cái để đi lại"

**Mục tiêu tuần:** một scene 2D pixel, nhân vật điều khiển được bằng joystick trên **máy thật**,
tích tu vi, có save/load tối thiểu.

| Ngày | Việc chính | Chi tiết | DoD (xong khi) |
|---:|---|---|---|
| **1** | Cài đặt môi trường | Unity 6 LTS + Android module; tạo project 2D URP; copy `tutien/unity-project/Assets/_Project` vào; cài 6 package | Project mở không lỗi, có thư mục `_Project`, Console sạch |
| **2** | Data pipeline | Chạy `node tutien/tools/sync-fx.mjs` + `realm-balance.mjs`; menu Tu Tiên ▸ 1 Import → ▸ 5 Seed Content → ▸ 5c Seed Nhiệm Vụ → ▸ 2 Validate | `OK — 10 cảnh giới, 42 bậc`; 11 sheet trong `Resources/Atlas`; 8 ItemSO + 3 ManualSO + 3 RecipeSO + **7 QuestSO** |
| **2b** | **Lối tắt 5 phút** *(tuỳ chọn, nên làm)* | Menu **Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)** → bấm Play | Scene chạy được: joystick, quái, hái thảo, 8 panel, tracker nhiệm vụ. **Dùng làm mốc đối chiếu** cho các ngày sau |
| **3** | Grid & Tilemap | Tạo `Cave_Stage`, Grid + 4 Tilemap, sorting layer, CompositeCollider2D | Vẽ được map 20×12, nhân vật placeholder va chạm đá |
| **4** | Player + Animator | Prefab Player đủ component GĐ1; Blend Tree 4 hướng (dùng sprite tạm 16×24 nếu chưa có art) | Nhân vật chạy 4 hướng, animation idle/walk |
| **5** | Joystick cảm ứng + **APK đầu tiên** | Canvas + VirtualJoystick + nút Tĩnh Tọa; build bằng `Tu Tiên ▸ 7` (hoặc `./tutien/build-apk.sh` nếu không mở Editor) | Đi lại mượt trên điện thoại, đa chạm không kẹt; file `.apk` cài được |
| **6** | Tu luyện online | Gắn CultivationManager + CharacterStats; HUD thanh tu vi đơn giản; test bấm Đột Phá ải nhỏ | Thanh tu vi chạy 1.0/s, bấm Đột Phá lên bậc, HP tăng |
| **7** | Save/Load tối thiểu | Gắn SaveManager + GameManager; lưu khi pause; đọc lại | Kill app mở lại: vẫn ở bậc cũ, tu vi còn |

**Rủi ro tuần 1 (biết trước để tránh):**

| Rủi ro | Cách tránh |
|---|---|
| Loay hoay tìm sprite art | Dùng **sprite hình học tô màu** cho tuần 1–2, art thật làm tuần 3 |
| Xài `Input.GetMouseButton` cho joystick | Dùng `VirtualJoystick` có sẵn (đa chạm) |
| Build lần đầu lỗi SDK/Gradle | Làm ngày 5 chứ không để cuối tuần — lỗi build dễ tốn 1 ngày |
| Đặt PPU lộn xộn | Dùng preset import (Chương 2) ngay ngày 2 |
| Không có "mốc đối chiếu" nên không biết mình lắp đúng chưa | Ngày 2b sinh scene demo rồi so từng component — thấy thiếu gì thì bổ sung |
| **Máy không có Unity** hoặc chưa cài Android module | Dùng **GitHub Actions** (chương 11) — build trên cloud, không cần cài gì. Đừng để tới ngày 5 mới phát hiện |

---

## Tuần 2 (Ngày 8–14) — "Có cái để đánh nhau"

**Mục tiêu tuần:** quái, phi kiếm, sát thương, độ kiếp, chữ bay — vòng lặp ngắn hoàn chỉnh.

| Ngày | Việc chính | Chi tiết | DoD |
|---:|---|---|---|
| **8** | Prefab quái + AI | `YeuThuLang` với EnemyAI 3 state; layer Enemy; thanh máu mini | Quái tuần tra, đuổi, đánh; HP giảm khi bị đánh |
| **9** | Phi kiếm | FlyingSwordController + prefab PhiKiem_Visual (TrailRenderer); test 1 kiếm → 9 kiếm | Kiếm bay quanh, lao tới quái, gây dmg 1 lần, quay về |
| **10** | Sát thương & phản hồi | FloatingTextPool + hit flash; ngũ hành tính hệ | Số bay lên, quái nháy trắng, có crit vàng |
| **11** | Rơi đồ & túi cơ bản | LootDropper + InventorySystem 60 ô; toast nhặt đồ | Giết quái rơi linh thạch + linh thảo vào túi |
| **12** | Độ kiếp | TribulationStateMachine + TribulationHud + CameraShaker + FxSpawner | Đứng ở bậc 10 bấm Đột Phá: sét giáng 3 đạo, rung màn hình, kết quả |
| **13** | Cân bằng & build thứ 2 | Chỉnh theo bảng `03-so-lieu.md`; build test lên máy yếu | Ải nhỏ không sét, ải lớn có sét; FPS ≥ 50 trên máy tầm trung |
| **14** | **Ngày đệm + refactor** | Dọn code, xoá Debug.Log thừa, viết 5 dòng ghi chú bug đã gặp | Không còn bug nào mức "must fix"; build mới cài được |

**Mẹo tuần 2:**
- **Đừng** làm 10 loại quái. Làm **1 loại quái đúng** (AI, animation, drop), rồi duplicate prefab
  đổi `enemyLevel/damage/element` — ra 4 loại trong 30 phút.
- **Đừng** làm hệ thống boss. Đợi đến tuần 4 (sau khi có bí cảnh).

---

## Tuần 3 (Ngày 15–21) — "Có cái để cày"

**Mục tiêu tuần:** luyện đan, trang bị, offline, UI đẹp, bí cảnh (map ARPG).

| Ngày | Việc chính | Chi tiết | DoD |
|---:|---|---|---|
| **15** | Item & trang bị | Đã có 8 `ItemSO` từ Seed (ngày 2) — bổ sung 4 món nữa (kiếm cấp 2, bí tịch, 2 dược liệu); test EquipWeapon/EquipManual | Trang bị kiếm: Công tăng, tháo ra về bình thường |
| **16** | Luyện đan (logic) | 3 RecipeSO; AlchemySystem; test bằng nút debug | Bấm Khai Lò → thanh chạy → Ngưng Đan → ra đan đúng phẩm |
| **17** | Luyện đan (UI) | Gắn `AlchemyPanelUI` (đã có sẵn): kéo 2 Image thanh hỏa hầu + vùng vàng, 3 Button, 1 TMP kết quả | Người chơi luyện được đan không cần debug |
| **18** | Túi đồ UI | Gắn `InventoryPanelUI` (đã có sẵn) + prefab Slot (Frame/Icon/Count); GridLayout 5 cột + ScrollRect | Mở túi, dùng đan, thấy icon + số lượng + phẩm màu |
| **19** | Tu luyện offline + tiện ích | `OfflineReportPanel`; gắn `ToastUI` (Panel_Toast) + `SettingsPanelUI`; test thoát app 5 phút → mở lại | Panel "Bế quan xuất quan" hiện, số đếm nhảy; đổi âm lượng lưu được |
| **20** | Bí cảnh + tiêu tiền | Scene `SecretRealm_01`: tilemap nhỏ, 8 quái, rương cuối; gắn `ShopSystem` (5-8 món) + `AutoBattleController` trên Player | Đi joystick trong bí cảnh, giết hết quái, mở rương; mua được đan bằng linh thạch |
| **21** | **Ngày đệm + playtest** | Nhờ 2–3 người chơi thử trên máy mình (không hướng dẫn) | Ghi lại 5 điểm người chơi bối rối nhất |

**Điều bất ngờ sẽ xảy ra ở ngày 21:** người chơi test **không hiểu** nút Đột Phá (vì mờ khi chưa đủ),
hoặc **không biết** phải luyện đan. Đó là lỗi UX, không phải lỗi người chơi — tuần 4 dành 1 ngày
sửa luồng hướng dẫn.

---

## Tuần 4 (Ngày 22–30) — "Có cái để phát hành"

**Mục tiêu tuần:** UI/UX hoàn chỉnh, tối ưu, build AAB, publish.

| Ngày | Việc chính | Chi tiết | DoD |
|---:|---|---|---|
| **22** | UI cổ phong | Khung giấy 9-slice, font tiếng Việt TMP, màu phẩm chất, SafeArea | Chữ đủ dấu, không bị tai thỏ che, trông "game" chứ không "prototype" |
| **23** | Game feel | Rung, haptics, âm thanh (6 SFX + 1 nhạc), hit-stop 60ms, transition vào bí cảnh. Nếu chưa có SFX: dùng tạm 3 clip bíp tự tạo bằng Audacity | Mỗi hành động có 3 phản hồi trong 100ms |
| **24** | Hướng dẫn & onboarding | 3 bước chỉ dẫn (tap-to-continue): Tĩnh Tọa → Đột Phá → Luyện Đan; toast nhắc khi đủ tu vi | Người mới hiểu mà không cần đọc |
| **25** | Tối ưu lần 1 | Atlas 4 nhóm, Frame Debugger, profiler GC; sửa mọi GC Alloc > 0 trong Update | Draw call < 60, GC gameplay < 1KB/s |
| **26** | Tối ưu lần 2 | Pin: 30 FPS idle; test 10 phút đo % pin; kiểm tra nhiệt độ | Idle < 2%/10phút, combat < 4%/10phút |
| **27** | Ổn định & lỗi | Chơi 2 giờ liên tục, ghi mọi crash/lỗi; sửa; test save corruption (sửa 1 byte file save → phải load backup) | 2 giờ không crash, xoá file save vẫn tạo mới an toàn |
| **28** | Store assets | Icon, 6 screenshot, feature graphic, mô tả 4000 ký tự, privacy policy | Bộ asset đủ yêu cầu Play |
| **29** | Build AAB + Internal test | Tạo AAB, upload Internal testing, mời 5 người, sửa lỗi phát sinh | 5 người cài được từ Play, chơi 10 phút không lỗi |
| **30** | Production & tổng kết | Upload Production, viết roadmap mở rộng (tuần 5–8), backup keystore | App ở trạng thái "In review", có kế hoạch 30 ngày tiếp |

---

## Bảng tổng: 30 ngày → 4 mốc bàn giao

| Mốc | Ngày | Trạng thái sản phẩm | Có thể khoe? |
|---|---:|---|---|
| M1 | 7 | APK đi lại được, có tu vi + save | Gửi bạn bè cười |
| M2 | 14 | Combat + độ kiếp | Quay video demo 30s |
| M3 | 21 | Cày cuốc + luyện đan + bí cảnh | Mời 5 người test kín |
| M4 | 30 | AAB trên Play | Chính thức |

---

## Nếu bạn chậm tiến độ (chắc chắn sẽ xảy ra) — cắt gì trước?

| Cắt | Được | Mất | Cắt từ ngày |
|---|---|---|---|
| Bí cảnh (map ARPG thứ 2) | Tuần 3 nhẹ đi 2 ngày | Ít "wow", vẫn có combat ở động phủ | 18 |
| Tâm Ma Kiếp | 1 ngày | Ít chiều sâu end-game | 12 |
| Tông môn | Vốn đã ngoài 30 ngày | — | — |
| Hệ thống thể chất | 0.5 ngày | Không đáng kể | 15 |
| Animation 4 hướng → 2 hướng | 1–2 ngày art | Nhân vật "cứng" hơn | 4 |
| **Không bao giờ cắt** | — | — | — |
| ⛔ Save/Load | — | Mất toàn bộ niềm tin người chơi | — |
| ⛔ SafeArea | — | App trông "lỗi" trên 70% máy | — |
| ⛔ Tỉ lệ đột phá / độ kiếp | — | Vô nghĩa thể loại | — |

---

## Ngân sách (nếu định chi tiền)

| Hạng mục | Chi phí | Bắt buộc? |
|---|---:|---|
| Unity Personal | 0đ | ✔ |
| Google Play Console | ~650.000đ (25 USD, một lần) | ✔ khi publish |
| Domain + privacy policy (GitHub Pages) | 0đ | ✔ |
| Asset pixel art (nếu thuê) | 1–5 triệu | ✘ — pixelfx có sẵn, có thể dùng CC0 (Kenney, itch.io free) |
| Nhạc/SFX (freesound, OpenGameArt CC0) | 0đ | ✘ nhưng nên có |
| Font pixel tiếng Việt | 0đ (tự vẽ glyph dấu) | ✔ |
| **Tổng tối thiểu** | **~650.000đ** | |

---

## Sau 30 ngày — Roadmap mở rộng

| Tuần | Nội dung | Ghi chú |
|---|---|---|
| 5–6 | Tông môn (NPC, nhiệm vụ, shop), 10 item mới | Dùng `QuestSO` |
| 7 | Bí cảnh 2–3 + boss đa pha | `BossPhaseAI` kế thừa `EnemyAI` |
| 8 | PvP "Tỷ thí" với AI copy stats; leaderboard | cần backend (Firebase/Play Games) |
| 9 | Sự kiện theo mùa, cân bằng lại 6 tham số qua Remote Config | Không cần update app |
| 10 | Localization EN/TH, monetize (IAP đan, no-ads) | — |
| 11+ | Nội dung NG+ "Phi Thăng", server save | — |

**Nguyên tắc mở rộng:** mỗi tính năng mới phải **không sửa code cũ** — chỉ thêm ScriptableObject,
thêm listener EventBus, thêm scene. Nếu phải sửa `CultivationManager` để thêm 1 skin kiếm, kiến trúc
đang bị phá — dừng lại, refactor 1 ngày, rồi mới thêm.

---

## Lời cuối (thành thật)

30 ngày đủ để có **một game chơi được, phát hành được**, không đủ để có **một game hay**. Game hay
đến từ 6 tháng "sau publish": xem người chơi bỏ game ở đâu, sửa đó, thêm 1 hệ thống mỗi tháng.
Nhưng nếu không ship ngày 30, bạn sẽ không bao giờ biết người chơi bỏ ở đâu.

**Ngày 30: bấm nút upload. Đó là kỹ năng quan trọng nhất của solo dev.**
