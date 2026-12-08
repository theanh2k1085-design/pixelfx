# tutien/ — Project Unity + công cụ cho game Tu Tiên Pixel

Thư mục này là **phần "ship được"** của bộ tài liệu trong `docs/tu-tien/`.
Tài liệu giải thích *tại sao*; ở đây là *thứ chạy được*.

```
tutien/
├─ unity-project/
│   └─ Assets/_Project/
│       ├─ Scripts/          49 file C# runtime (namespace TuTien)
│       ├─ Editor/           5 file Editor (import CSV, seed content, validate,
│       │                    sinh scene 1 cú bấm, seed nhiệm vụ)
│       └─ Resources/
│           ├─ Atlas/        11 sprite sheet pixelfx + JSON (5,2 MB)
│           ├─ FxIndex.json  chỉ mục hiệu ứng cho UnityFxLoader
│           └─ Data/         bang-canh-gioi.csv (nguồn 42 bậc)
└─ tools/
    ├─ sync-fx.mjs           pixelfx → Resources/Atlas + FxIndex.json
    └─ realm-balance.mjs     6 tham số → bảng 42 bậc (CSV/MD/Unity)
```

## Dùng trong 8 bước

```bash
# 1. Sinh hiệu ứng (nếu chưa có trong Resources/Atlas)
node tutien/tools/sync-fx.mjs

# 2. (tuỳ chọn) đổi tham số cân bằng rồi sinh lại 42 bậc
node tutien/tools/realm-balance.mjs

# 3. (tuỳ chọn) xem nhanh 11 hiệu ứng đang có trong Resources/Atlas
ls tutien/unity-project/Assets/_Project/Resources/Atlas/*.png
```

Trong Unity 6 LTS (2D URP):

1. Copy `tutien/unity-project/Assets/_Project` vào `Assets/` của project mới.
2. Cài package: 2D Pixel Perfect · 2D Tilemap Extras · Input System · TextMeshPro.
3. Menu **Tu Tiên ▸ 1. Import Realm Table (CSV)** → 10 `RealmSO` + `GameBalance.asset`.
4. Menu **Tu Tiên ▸ 5. Seed Content Mẫu** → 8 `ItemSO` + 3 `ManualSO` + 3 `RecipeSO`.
5. Menu **Tu Tiên ▸ 5c. Seed Nhiệm Vụ Tân Thủ** → 7 `QuestSO` nối chuỗi tân thủ.
6. Menu **Tu Tiên ▸ 2. Validate Data** → phải báo `OK — dữ liệu hợp lệ`.
7. **Menu `Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)`** → sinh scene đầy đủ, **bấm Play là chơi được**
   (Player, 4 quái, 6 linh thảo, cổng bí cảnh, 5 Canvas, 8 panel, tracker nhiệm vụ, FX).
8. Muốn hiểu sâu hoặc thay art thật: làm **Giai đoạn 1 → 8** trong
   `../docs/tu-tien/04-lo-trinh-8-giai-doan.md` (scene sinh ra có cùng cấu trúc để đối chiếu).

## Muốn xem code mà không mở Unity?

Bản mirror đọc được trên GitHub: [`../docs/tu-tien/code/`](../docs/tu-tien/code/).

## Ghi chú trung thực

- **Chưa biên dịch**: repo không có Unity Editor nên toàn bộ C# chưa qua compiler.
  Hướng dẫn từng bước trong `04` có checklist để phát hiện lỗi sớm.
- **Không có art nhân vật/tilemap**: pixelfx chỉ cung cấp hiệu ứng (VFX). Nhân vật,
  tile, UI bạn cần tự vẽ hoặc mua asset pack — Chương 2 nói rõ quy chuẩn (PPU 16, 16×16).
  `PlayableSceneBuilder` sinh **sprite placeholder** (PNG 16×24, 16×16, Point filter) để
  chạy được ngay; thay bằng art thật bằng cách ghi đè file trong `Art/Generated/`.
- **Không có file `.unity` trong repo**: scene phụ thuộc GUID sinh theo từng máy, không
  version-control được. Đó là lý do có `PlayableSceneBuilder` — sinh scene **trong** project
  của bạn bằng API Editor.
