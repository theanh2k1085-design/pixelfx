# tutien/ — Project Unity + công cụ cho game Tu Tiên Pixel

Thư mục này là **phần "ship được"** của bộ tài liệu trong `docs/tu-tien/`.
Tài liệu giải thích *tại sao*; ở đây là *thứ chạy được*.

```
tutien/
├─ unity-project/                    ← MỞ THẲNG BẰNG UNITY HUB (không tạo project mới)
│   ├─ Packages/manifest.json        danh sách package (Built-in 2D, không URP)
│   ├─ ProjectSettings/              16 file: version, PlayerSettings, layers, quality, physics…
│   └─ Assets/_Project/
│       ├─ Scripts/          49 file C# runtime (namespace TuTien)
│       ├─ Editor/           8 file Editor (import CSV, seed content, validate,
│       │                    sinh scene 1 cú bấm, seed nhiệm vụ, **build APK**, icon, import)
│       └─ Resources/
│           ├─ Atlas/        11 sprite sheet pixelfx + JSON (5,2 MB)
│           ├─ FxIndex.json  chỉ mục hiệu ứng cho UnityFxLoader
│           └─ Data/         bang-canh-gioi.csv (nguồn 42 bậc)
├─ build-apk.sh                      build dòng lệnh (tự dò Unity, in bảng file)
└─ tools/
    ├─ sync-fx.mjs           pixelfx → Resources/Atlas + FxIndex.json
    └─ realm-balance.mjs     6 tham số → bảng 42 bậc (CSV/MD/Unity)
```

## Có Unity — 1 cú bấm ra APK

```
Unity Hub ▸ Add ▸ chọn thư mục  tutien/unity-project  ▸ Open
Menu  Tu Tiên ▸ 8. Pipeline đầy đủ: Sinh Scene → Build APK
      → Builds/Android/tutien-v0.4.0.apk
```

Menu 8 tự chạy đúng thứ tự: Import CSV → Seed item → Seed nhiệm vụ → cấu hình import
(atlas Read/Write) → sinh scene → áp PlayerSettings → build. Không cần nhớ 6 bước.

Muốn đi từng bước:

| # | Menu | Kết quả |
|---|---|---|
| 1 | `1. Import Realm Table (CSV)` | 10 `RealmSO` + `GameBalance.asset` + 42 bậc |
| 2 | `5. Seed Content Mẫu` | 8 `ItemSO` + 3 `ManualSO` + 3 `RecipeSO` |
| 3 | `5c. Seed Nhiệm Vụ Tân Thủ` | 7 `QuestSO` nối chuỗi |
| 4 | `2. Validate Data` | `OK — dữ liệu hợp lệ. 10 cảnh giới, 42 bậc` |
| 5 | `6. Tạo Scene Chơi Được (Demo)` | `Scenes/Demo_Cave.unity` — **bấm Play là chơi** |
| 6 | `6c. Sinh Icon App` | 6 icon + gán PlayerSettings |
| 7 | `9. Cấu hình lại import` | atlas readable → FX chạy trên máy thật |
| 8 | `7. Build APK (Test)` | `Builds/Android/tutien-v0.4.0.apk` |

```bash
cd tutien
./build-apk.sh          # APK release (tự dò Unity + SDK)
./build-apk.sh --aab    # AAB cho Play Store
./build-apk.sh --check  # chỉ kiểm tra cấu hình
```

## KHÔNG có Unity — vẫn ra APK

→ Đọc **`../docs/tu-tien/11-build-apk-khong-can-unity.md`**.

Tóm tắt: GitHub Actions build hộ bạn (`.github/workflows/build-apk.yml` đã có sẵn),
bạn chỉ push code → tab **Actions** → **Run workflow** → tải `.apk` ở mục **Artifacts**.
Không cài gì trên máy.

> **Trung thực:** file `.apk` là đầu ra của Unity + Android SDK. Không có bộ đó thì
> không tạo được APK thật. Đường GitHub Actions là cách duy nhất không cần cài gì
> trên máy bạn — nhưng APK vẫn phải đi qua Unity (trên máy ảo của GitHub).

## Công cụ sinh dữ liệu (không bắt buộc)

```bash
node tutien/tools/sync-fx.mjs        # pixelfx → Resources/Atlas + FxIndex.json
node tutien/tools/realm-balance.mjs  # 6 tham số → bảng 42 bậc (CSV/MD/Unity)
```

## Muốn xem code mà không mở Unity?

Bản mirror đọc được trên GitHub: [`../docs/tu-tien/code/`](../docs/tu-tien/code/).

## Ghi chú trung thực

- **Chưa biên dịch**: repo không có Unity Editor nên toàn bộ C# chưa qua compiler.
  Đã kiểm tra bằng lexer riêng (58 file, 0 lỗi cú pháp) + đối chiếu chéo mọi API được gọi
  giữa các file, nhưng **chưa chứng minh biên dịch được**. Lần mở Unity đầu tiên sẽ là
  lần kiểm chứng thật — nếu có lỗi `CS…`, đọc số dòng trong Console là ra ngay.
- **ProjectSettings viết tay**: 16 file trong `ProjectSettings/` do script sinh, không phải
  Unity xuất ra. Unity sẽ tự chuẩn hoá khi mở (thêm khoá thiếu, đổi format). Các khoá quan trọng
  đã được đối chiếu: `bundleVersion 0.4.0`, `AndroidBundleVersionCode 4`, `AndroidMinSdkVersion 24`,
  `AndroidTargetArchitectures 3` (ARMv7+ARM64), `scriptingBackend Android: 1` (IL2CPP),
  `activeInputHandler 0`, `defaultScreenOrientation 1` (portrait), `m_ActiveColorSpace 0` (Gamma).
- **Không có art nhân vật/tilemap**: pixelfx chỉ cung cấp hiệu ứng (VFX). Nhân vật,
  tile, UI bạn cần tự vẽ hoặc mua asset pack — Chương 2 nói rõ quy chuẩn (PPU 16, 16×16).
  `PlayableSceneBuilder` sinh **sprite placeholder** (PNG 16×24, 16×16, Point filter) để
  chạy được ngay; thay bằng art thật bằng cách ghi đè file trong `Art/Generated/`.
- **Không có file `.unity` trong repo**: scene phụ thuộc GUID sinh theo từng máy, không
  version-control được. Đó là lý do có `PlayableSceneBuilder` — sinh scene **trong** project
  của bạn bằng API Editor.
