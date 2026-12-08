# TU TIÊN PIXEL — Hồ sơ kỹ thuật & Cẩm nang thực chiến (Unity 2D · Android)

> Một bộ tài liệu **đầy đủ, không cắt bớt**: thiết kế gameplay → số liệu cân bằng có thể kiểm chứng →
> **source code C# thật trong repo** → hướng dẫn gắn từng component trong Unity Editor → tối ưu
> Android → build APK/AAB → kế hoạch 30 ngày cho solo dev.

---

## 0. Đọc gì trước?

| Bạn là… | Đọc theo thứ tự này |
|---|---|
| **Mới hoàn toàn**, muốn làm theo từng bước | `01-thiet-ke-gameplay.md` → `04-lo-trinh-8-giai-doan.md` → `06-toi-uu-android.md` |
| **Muốn con số cân bằng ngay** | `03-so-lieu.md` (bảng 42 bậc, công thức, mô phỏng lôi kiếp) |
| **Developer, muốn code** | `code/` (49 file C# + shader) → `09-tom-tat-thay-doi.md` (đọc 5 phút) → `04-lo-trinh-8-giai-doan.md` (gắn trong Editor) |
| **Artist / TA** | `02-quy-chuan-pixel-art.md` (PPU, import settings, Pixel Perfect Camera, xuất sprite từ pixelfx) |
| **Sắp publish** | `06-toi-uu-android.md` → `07-build-va-publish.md` |
| **Không có Unity trên máy, chỉ muốn APK** | **`11-build-apk-khong-can-unity.md`** ← đọc mỗi chương này |
| **Quản lý thời gian** | `08-ke-hoach-30-ngay.md` |

---

## 1. Tài liệu này khác gì một "prompt trả lời" thông thường?

Bản này được viết như một **Technical Design Document có sản phẩm bàn giao thực**:

- **Code C# nằm trong repo, không nằm trong khung chat.** 49 file C# + 1 shader, ~10.110 dòng (runtime), 9 file Editor, có comment tiếng Việt,
  namespace `TuTien`, tổ chức theo thư mục giống hệt một project Unity thật:
  `tutien/unity-project/Assets/_Project/Scripts/…`
- **Số liệu không phải "ước chừng"**: toàn bộ 42 bậc cảnh giới được **sinh bằng script**
  (`tutien/tools/realm-balance.mjs`) từ 6 tham số cân bằng. Bạn đổi một số, chạy lại, cả bảng 42 dòng,
  CSV dùng trong Unity, và bảng trong tài liệu đều đổi theo — không còn cảnh "tài liệu nói 1 đằng, game chạy 1 nẻo".
- **Không bịa đường dẫn API.** Những chỗ Unity thực sự không cho phép (ví dụ: `AnimatorController` không
  thể tạo bằng API runtime), tài liệu chỉ rõ và đưa **đường thay thế chạy được** (`SpriteSheetPlayer`).
- **Hiệu ứng minh hoạ có thật**: 11 hiệu ứng pixel (lôi kiếp, kiếp vân, trận pháp, kiếm khí, hỏa/băng thần thông, hồi máu, linh thạch…)
  được xuất từ thư viện mã nguồn mở **pixelfx** của chính repo này thành sprite sheet + JSON Aseprite,
  kèm loader Unity tự cắt frame (`UnityFxLoader.cs`).

---

## 2. Cấu trúc bộ tài liệu

```
docs/tu-tien/
├─ README.md                    ← bạn đang ở đây
├─ 01-thiet-ke-gameplay.md      Chương 1: kiến trúc góc nhìn, core loop, linh căn, ngũ hành,
│                               độ kiếp, phi kiếm, luyện đan, tông môn
├─ 02-quy-chuan-pixel-art.md    Chương 2: Unity LTS + package, PPU/Pixel Perfect, import settings,
│                               cây thư mục, lấy sprite từ pixelfx
├─ 03-so-lieu.md                Công thức + bảng 42 bậc đầy đủ + mô phỏng lôi kiếp + luyện đan +
│                               nâng cấp pháp bảo + thuật toán offline
├─ 04-lo-trinh-8-giai-doan.md   Chương 3+4: 8 giai đoạn thực chiến, từng bước gắn trong Editor,
│                               giải thích code (ánh xạ 1-1 với file trong code/)
├─ 05-tham-chieu-code.md        Chương 4: API 6 script cốt lõi + API từng script + hệ nhiệm vụ (§4.12)
│                               + PlayableSceneBuilder & 6 lỗi "âm thầm" khi dựng scene (§4.13)
├─ 06-toi-uu-android.md         Chương 5.1: atlas, zero-GC, FPS, pin, nhiệt
├─ 07-build-va-publish.md       Chương 5.2: Player Settings, IL2CPP/ARM64, keystore, APK/AAB, Play
├─ 08-ke-hoach-30-ngay.md       Chương 6: lịch 30 ngày chia theo ngày
├─ 09-tom-tat-thay-doi.md       Nhật ký: lỗi đã sửa, file mới, việc còn lại (2 đợt)
├─ 10-nhiem-vu-va-scene.md      Hệ nhiệm vụ + sinh scene 1 cú bấm: thiết kế → code → thao tác
├─ 11-build-apk-khong-can-unity.md  **Ra APK khi máy không có Unity**: GitHub Actions, 1-cú-bấm,
│                               bảng chẩn đoán lỗi build, vì sao Built-in 2D thay vì URP
├─ du-lieu/                     CSV + Markdown sinh tự động (nguồn dữ liệu chuẩn)
│   ├─ bang-canh-gioi.csv       ← file Unity import
│   ├─ bang-canh-gioi.md        bảng 42 bậc để đọc
│   └─ nhip-do-tien-trinh.md    thời gian tiến trình theo cảnh giới
└─ code/                        Code y hệt bản trong unity-project, để đọc nhanh trên web
```

Và trong repo:

```
tutien/
├─ unity-project/Assets/_Project/
│  ├─ Scripts/                  ← Source C# thật (49 file + 1 shader)
│  ├─ Editor/                   ← Import CSV · validator · Seed · sinh scene · **build APK** (8 file)
│  ├─ Resources/Atlas/          ← 11 sprite sheet pixelfx + JSON (5,2 MB)
│  └─ Resources/Data/           ← bang-canh-gioi.csv
├─ Unity project scaffolding    ← Packages/manifest.json + ProjectSettings/ (mở bằng Hub là xong)
├─ build-apk.sh                 ← Build dòng lệnh, tự dò Unity, in bảng file
└─ tools/
   ├─ sync-fx.mjs               Render + copy sprite sheet pixelfx → Resources/Atlas
   └─ realm-balance.mjs         Sinh lại bảng cân bằng 42 bậc

.github/workflows/build-apk.yml ← Build trên cloud (không cần cài Unity)
```

---

## 3. Bản đồ công nghệ (stack)

| Lớp | Lựa chọn | Ghi chú |
|---|---|---|
| Engine | **Unity 6 LTS (6000.0.x)** hoặc **Unity 2022.3 LTS** | Tài liệu dùng API ổn định ở cả hai; chỗ nào khác biệt đều ghi rõ |
| Render | **Built-in 2D** (không URP) | Ít lỗi package hơn cho người mới. Code dùng `reflection` cho `Light2D` → thiếu URP vẫn chạy, chỉ không có đèn 2D. Đổi sang URP sau không phải sửa code |
| Pixel | **2D Pixel Perfect** (package riêng) | Reference 180×320 (dọc, portrait) · PPU 16 |
| Input | **Input Manager cũ** (+ UI joystick) | `activeInputHandler: 0`. Joystick là UI nên không cần Input System |
| Text | **TextMeshPro** | Font tiếng Việt có dấu (xem 02) |
| Data | **ScriptableObject + JSON** | 10 RealmSO + bảng item + save mã hoá |
| Build | **IL2CPP · ARM64 · AAB** | API 24+, target theo Google Play |

---

## 4. Trạng thái & mức độ hoàn chỉnh

| Hạng mục | Trạng thái |
|---|---|
| Thiết kế gameplay, số liệu cân bằng, mô phỏng | ✅ Hoàn chỉnh (có script sinh số) |
| 49 script C# + 1 shader (core, combat, save, UI, alchemy, input, auto-battle, **nhiệm vụ**) | ✅ Hoàn chỉnh, sẵn sàng copy vào project |
| Editor tools (import CSV → 10 RealmSO + GameBalance, validator, seeder, **PlayableSceneBuilder**) | ✅ Hoàn chỉnh |
| **Unity project scaffolding** (`manifest.json` + 9 `ProjectSettings`) | ✅ Mở bằng Hub là chạy, không cần tạo project mới |
| **Build 1 cú bấm** (`▸ 8`), CLI (`build-apk.sh`), cloud (`.github/workflows`) | ✅ Có — xem chương **11** |
| 11 sprite sheet hiệu ứng pixelfx + loader | ✅ Có file thật trong `Resources/Atlas` (5,2 MB) |
| Hướng dẫn gắn component trong Unity Editor | ✅ Từng bước cho 8 giai đoạn |
| Tối ưu Android, build, keystore, publish | ✅ Checklist có số liệu |
| Kế hoạch 30 ngày | ✅ Chia theo ngày |
| **Chưa bao gồm** (cần tự làm theo nhu cầu) | Tilemap art thật, âm thanh, nội dung 50+ item, backend/leaderboard, hệ thống tông môn mạng |

---

## 5. Bắt đầu nhanh

### 5.1. **Máy bạn KHÔNG có Unity** → đọc `11-build-apk-khong-can-unity.md`

Đây là chương trả lời đúng câu hỏi đó. Tóm tắt 3 đường ra APK:

| Đường | Cần gì | Ra APK? |
|---|---|---|
| **A. GitHub Actions** (khuyến nghị) | Tài khoản GitHub. Không cài gì. | ✅ push → tab Actions → Run workflow → tải artifact |
| **B. Máy có Unity** | Unity Hub + 2022.3 LTS + Android module | ✅ 1 cú bấm: `Tu Tiên ▸ 8` |
| **C. Nhờ người có Unity** | 1 file zip + 3 lần bấm phía họ | ✅ |

> ⚠ **Nói thẳng:** file `.apk` là sản phẩm của Unity + Android SDK. Không có bộ đó thì
> không tạo ra được APK thật — kể cả AI. Đường A là cách duy nhất **không cần cài gì trên máy bạn**:
> GitHub cho bạn máy ảo có sẵn Unity, build xong bạn tải `.apk` về.

### 5.2. Máy đã có Unity — mở project trực tiếp (KHÔNG tạo project mới)

Repo **đã là một Unity project hợp lệ**: có `Packages/manifest.json`,
`ProjectSettings/*.asset`, `ProjectVersion.txt`. Không cần "tạo project 2D URP rồi copy Assets".

```
1. Unity Hub ▸ Add ▸ chọn thư mục  <repo>/tutien/unity-project  ▸ Open
   (Unity 2022.3.62f1; đã cài Android Build Support + SDK/NDK/OpenJDK nếu muốn build)
2. Menu  Tu Tiên ▸ 8. Pipeline đầy đủ: Sinh Scene → Build APK
   → tự chạy 1 → 5 → 5c → sinh scene → build → Builds/Android/tutien-v0.4.0.apk
```

Muốn đi từng bước để hiểu, dùng 8 menu theo thứ tự:

| # | Menu | Kết quả |
|---|---|---|
| 1 | `1. Import Realm Table (CSV)` | 10 `RealmSO` + `GameBalance.asset` + 42 bậc |
| 2 | `5. Seed Content Mẫu` | 8 `ItemSO` + 3 `ManualSO` + 3 `RecipeSO` |
| 3 | `5c. Seed Nhiệm Vụ Tân Thủ` | 7 `QuestSO` nối chuỗi |
| 4 | `2. Validate Data` | Console: `OK — dữ liệu hợp lệ. 10 cảnh giới, 42 bậc` |
| 5 | `6. Tạo Scene Chơi Được (Demo)` | `Scenes/Demo_Cave.unity` (~120 GameObject) — **bấm Play là chơi** |
| 6 | `6c. Sinh Icon App` | 6 icon PNG + gán Player Settings (không còn icon xám) |
| 7 | `9. Cấu hình lại import` | atlas Read/Write + Point + no-nén → **FX chạy trên máy thật** |
| 8 | `7. Build APK (Test)` | `Builds/Android/tutien-v0.4.0.apk` |

```bash
# Hoặc dòng lệnh, không mở Editor:
cd tutien && ./build-apk.sh          # APK release
./build-apk.sh --aab                 # AAB cho Play Store
./build-apk.sh --check               # chỉ kiểm tra cấu hình
```

### 5.3. Công cụ sinh dữ liệu (không bắt buộc)

```bash
node tutien/tools/sync-fx.mjs        # render 11 hiệu ứng pixelfx → Resources/Atlas
node tutien/tools/realm-balance.mjs  # đổi số cân bằng → sinh lại 42 bậc (CSV + docs)
```

---

## 6. Quy ước thuật ngữ

| Việt | Code/API | Nghĩa |
|---|---|---|
| Cảnh giới | `RealmSO`, `GlobalStage` | Đại cảnh giới (10) · bậc toàn cục 1–42 |
| Bậc | `SubStage` | Sơ/Trung/Hậu/Đỉnh phong; Luyện Khí Tầng 1–9 |
| Tu vi | `Cultivation` | Điểm kinh nghiệm của hệ thống tu luyện |
| Linh căn | `SpiritRoot` | 5 hệ cơ bản + 5 biến dị |
| Đột phá | `Breakthrough` | Lên bậc; ải lớn = độ kiếp |
| Độ kiếp | `Tribulation` | Lôi kiếp + Tâm ma kiếp |
| Tĩnh tọa | `Meditate` | Ngồi thiền tăng tốc hấp thụ |
| Pháp bảo | `Treasure` / `ItemSO` | Trang bị, phi kiếm, ấn, lò |
| Đạo Thương | `DaoThuong` | Debuff sau khi độ kiếp thất bại |
| Nhiệm vụ | `QuestSO` / `QuestManager` | Chuỗi mục tiêu + thưởng, 7 loại mục tiêu |

---

## 7. Giấy phép & ghi công

Tài liệu và code trong `tutien/` viết cho dự án này (MIT, theo giấy phép repo).
Sprite sheet hiệu ứng sinh từ thư viện **pixelfx** (MIT) — tác giả gốc: Hugo Duprez (Sprite Fusion) và
những người đóng góp của repo pixelfx; xem `NOTICE.md` ở gốc repo.
