# Tu Tiên Pixel Demo — project Godot 4 (Android)

Skeleton **chạy được ngay** của tựa game tu tiên pixel art / HD-2D, triển khai theo bộ thiết kế
[`../design/`](../design/README.md). Không cần asset nhị phân: thế giới demo, nhân vật, UI đều
vẽ bằng code — mở lên là chạy, sau đó thay dần bằng art thật.

> **🧪 Test ngay:** xem [`TESTPLAN.md`](TESTPLAN.md) — tải APK từ GitHub Actions
> (tab Actions → run `game-build` → Artifacts → `tutien-apk`) hoặc mở Godot 4 → Play.
> Gửi ảnh lỗi kèm **số bước** (VD "C3") trong TESTPLAN để sửa và nâng cấp tiếp.

## Yêu cầu

- **Godot 4.4+** (renderer Mobile — khớp khi export Android) — https://godotengine.org
- Android: Android Studio/SDK + **Export Templates** cùng phiên bản Godot (Project → Export →
  Install export templates…).

## Xuất APK Android

`export_presets.cfg` đã có preset **Android** sẵn (arm64-v8a + armeabi-v7a cho máy tầm trung/thấp,
immersive, landscape). 3 bước:

1. Godot → *Project → Export…* → chọn **Android** (lần đầu bấm *Install Export Templates…*).
2. Cài Android SDK + debug keystore (Project → Export → Android → Keystore → *Create debug keystore*).
3. Bấm **Export Project** → ra `build/tutien.apk` (đổi `gradle_build/export_format=1` + đuôi file nếu muốn `.aab`;
   đổi `package/unique_name` trước khi đăng Play Store).

JSON nội dung (`content/*.json`, `assets/vfx/*.json`) nằm trong `include_filter` — export không mất dữ liệu game.

## Chạy thử trên máy tính

1. Mở Godot → *Import* → chọn `game/project.godot` → **Play (F5)** — màn hình tiêu đề hiện ra, bấm **Chơi mới** hoặc **Tiếp tục** (nếu có save) để vào game.
2. Điều khiển:
   | Cử chỉ / phím | Tác dụng |
   |---|---|
   | WASD / mũi tên / D-pad ảo | Di chuyển |
   | Vuốt 1 ngón (giữ chuột trái) | Kéo camera tự do ngắm cảnh |
   | Chụm 2 ngón (cuộn chuột) | Zoom mượt 0.5×–4× |
   | Double-tap / nút ⌂ | Camera quay về nhân vật |
   | TAB | Mở/đóng bản thông tin nhân vật (3 tab) |
   | F5 / F9 | Lưu / Tải `slot1` (JSON ở `user://saves/`) |
   | F1–F4, F6 | Nhảy thời gian: rạng đông → sáng → trưa → chiều tà → đêm |
   | F7 | **Mini-game độ kiếp**: giữ "Tụ Linh" → né lôi theo lane (◀▶) → đột phá cảnh giới |
   | F8 | Bật/tắt Dev HUD (fps · draw call · node · RAM · VFX VRAM · tier) |
   | T | Đổi thời tiết: trời quang → mưa → đom đóm → mưa + đom đóm (overlay màn hình) |
   | J / nút "Chém ⚔" | Chém yêu thú trước mặt (tầm 80 px, sát thương tăng theo Thể phách) |
   | K / nút ⚡ | **Kiếm Quang** — quét diện rộng 210 px theo hướng nhìn (hồi chiêu 6s, sát thương +Linh Lực) |
   | Esc / Back Android | Menu tạm dừng: Tiếp tục · Lưu · Cài đặt · Về tiêu đề |
   | E / chạm lò 🔥 | Luyện đan trước nhà (mini-game canh lửa — xem `content/recipes.json`) |
   | R / chạm người nón lá 🛒 | Tiệm buôn trong nhà: mua theo giá items.json, bán ½ giá |
   | — | **Cổng dịch chuyển ✨**: đá rune làng (600,460) ↔ vùng hoang (2112,1712) — chạm khi đứng gần |
   | — | Sổ tay → **Tu luyện công pháp**: đổi công pháp theo điều kiện cảnh giới + linh căn · quái ánh cam 0.35s = sắp cắn |
   | E / chạm 🎣 (bờ sông) | Câu cá: giật cần 2 vòng → Linh Ngư (+25 khí huyết) / Kim Ngư (+25 KH, +50 tu vi) |
   | ⚙ (thanh trên) | Cài đặt: âm lượng · chất lượng · tốc độ ngày · **lưu/tải 3 slot** · xoá save |
   | — | Thanh Khí huyết (đỏ) + Tu vi (xanh) góc trái-trên · **chạm tracker** = nhật ký nhiệm vụ |
   | — | Boss **Yêu Xà Vương** (tím, to 1.6×) chỉ xuất hiện ở vùng hoang cách làng > 1400px — loot riêng |
   | — | **Đêm**: quái aggro +35% · **Mưa**: tu vi thấm dần (+0.35/s) · **Autosave** mỗi 60s (slot auto) |
   | — | Chí mạng 5% cơ bản (×1.6) — tăng qua `crit_rate`/`crit_dmg` trong effects; số cam + "!" là crit |
   | 🏆 (thanh trên) | Sổ thành tựu: hạ quái / nhặt đồ / lên cảnh giới / làm nhiệm vụ → mở khoá + thưởng |
   | — | **Âm môi trường**: mưa / dế đêm / gió theo thời tiết & giờ · **công pháp** có passive thật (rút chiêu, +sát thương) |
   | — | Minimap góc phải: mũi tên hướng đi, yêu thú (đỏ), vật phẩm (xanh), làng (vàng) |
   | — | Nhặt linh thạch/linh thảo quanh làng (tới gần là tự nhặt) · tracker nhiệm vụ góc trái |
   | Nút "VFX ▶" | Phát lần lượt 18 VFX (12 gốc + 6 biến thể ngũ hành) tại nhân vật |
   | Nút "Chất lượng" | Xoay tier Thấp → Trung → Cao (30/60 fps) |

## Export Android (APK/AAB)

1. *Project → Export… → Add… → Android* (preset "Android" đã có sẵn trong `export_presets.cfg`).
2. Cài **Android SDK** (Preferences → Export → Android: đường dẫn SDK, debug keystore — nút
   *Create debug keystore* của editor sẽ tự sinh).
3. Đổi `package/unique_name` trong preset (mặc định `com.example.tutien`).
4. *Export Project* → APK (debug) hoặc AAB (release, cần keystore release của bạn).
5. Cài lên máy: `adb install build/tutien-debug.apk` (đã bật *emulate touch from mouse* để test
   cử chỉ cảm ứng ngay trên desktop).

CI/CD: [`.github/workflows/game-build.yml`](../.github/workflows/game-build.yml) — validate JSON
mỗi push, build APK khi chạy tay (`workflow_dispatch`), chi tiết ở
[`design/06-github-pipeline.md`](../design/06-github-pipeline.md).

## Cấu trúc

```
game/
├── project.godot            # 640×360 stretch viewport + scale NGUYÊN SỐ (pixel-perfect),
│                            # filter Nearest, renderer Mobile, snap 2D pixel
├── export_presets.cfg       # preset Android (arm64 + armeabi-v7a)
├── main.tscn                # scene gốc — mọi thứ được main.gd dựng bằng code
├── content/                 # ★ DỮ LIỆU GAME (JSON) — thêm nội dung không sửa code
│   ├── realms.json          #   cảnh giới & đột phá (Phàm → Kim Đan…)
│   ├── techniques.json      #   công pháp
│   ├── items.json           #   vật phẩm / đan dược / pháp bảo
│   ├── loot_tables.json     #   bảng rơi
│   ├── characters.json      #   template nam (Lâm Vấn Kiếm) & nữ (Tô Linh Chi)
│   ├── enemies.json         #   yêu thú (xà/thỏ/hắc lang) + boss Yêu Xà Vương
│   ├── recipes.json         #   công thức luyện đan (inputs/outputs/tu_vi_bonus)
│   ├── achievements.json    #   thành tựu (kill/collect/realm/quests + thưởng)
│   └── quests.json          #   nhiệm vụ: collect / realm / flag / kill (hạ quái)
├── assets/
│   ├── tiles/atlas.png      # tileset 22 ô 32×32 (sinh bởi tools/gen_atlas.py)
│   ├── chars/               # sprite 2 nhân vật 128×256 (4 hướng × idle 2 frame) + normal map:
│   │                        #   nam.png/nam_n.png · nu.png/nu_n.png (tools/gen_characters.py)
│   └── vfx/                 # sprite sheet PNG+JSON xuất từ repo pixelfx (tools/export_vfx.sh):
│                            # 12 effect gốc (rune-circle, magic-circle-cast, mana-burst, portal,
│                            # spirit-flame, lightning-strike, heal-aoe, level-up, gem-spin,
│                            # fireflies, rain, sword-slash) + 6 biến thể ngũ hành mana-burst-kim/
│                            # moc/thuy/hoa/tho/loi — tự đổi theo linh căn nhân vật
├── scripts/
│   ├── main.gd              # dựng scene demo: trời → parallax → chunk → player → camera → HUD
│   ├── benchmark.gd         # scene stress hiệu năng (kèm benchmark.tscn, design/05 §5)
│   ├── dev_hud.gd           # overlay fps/draw/RAM (F8)
│   ├── character_data.gd    # Resource nhân vật (UI chỉ bind, không tự tính)
│   ├── character_sprites.gd # bảng frame sprite 4 hướng + normal map (nạp lazy)
│   ├── player.gd            # Sprite2D + texture_normal + idle 2 frame, di chuyển 4 hướng
│   ├── npc.gd               # bạn đồng hành: bám vai chính, tự đổi sprite khi đổi vai
│   ├── enemy.gd             # yêu thú: lang thang/đuổi/trốn, chết rơi loot theo bảng
│   ├── pickup.gd            # vật phẩm nhặt trong thế giới (tự nhặt khi tới gần)
│   ├── float_text.gd        # số liệu bay: sát thương / nhặt đồ (Label, tự xoá)
│   ├── minimap.gd           # bản đồ nhỏ góc phải (_draw, 4 lần/giây)
│   ├── alchemy_furnace.gd   # đan lô vẽ _draw + ánh lửa nhấp nháy, chạm để nấu
│   ├── alchemy_minigame.gd  # mini-game canh lửa 3 lần (chất lượng 0–3 → số đan)
│   ├── settings_popup.gd    # cài đặt: âm lượng / chất lượng / tốc độ ngày / xoá save
│   ├── merchant.gd          # thương nhân nón lá trong nhà (chạm/R mở tiệm)
│   ├── shop_popup.gd        # tiệm buôn 2 cột: mua theo giá JSON · bán ½ giá
│   ├── title_menu.gd        # màn hình tiêu đề: Chơi mới / Tiếp tục / Cài đặt / Thoát
│   ├── quest_journal.gd     # nhật ký nhiệm vụ (chạm tracker để mở)
│   ├── pause_menu.gd        # menu tạm dừng (Esc / Back Android)
│   ├── achievements_popup.gd # sổ thành tựu (nút 🏆)
│   ├── waypoint.gd          # cổng dịch chuyển làng ↔ vùng hoang (VFX portal)
│   ├── technique_popup.gd   # chọn/đổi công pháp theo điều kiện learn (passive áp ngay)
│   ├── fishing_spot.gd      # điểm câu trên bờ sông (sóng nước vẽ _draw)
│   ├── fishing_minigame.gd  # mini-game giật cần 2 vòng → cá + tu vi
│   ├── breakthrough_minigame.gd  # mini-game độ kiếp (tụ linh + né lôi, F7)
│   ├── chunk.gd             # chunk 32×32 tile vẽ procedural, tất định theo toạ độ
│   ├── hills_layer.gd       # đồi parallax (chiều sâu giả lập — design/01 §3.3)
│   ├── free_camera_2d.gd    # camera cảm ứng: pinch zoom, vuốt, double-tap, pixel snap
│   ├── motes.gd             # đốm linh khí (CPUParticles2D + budget theo tier)
│   ├── hud.gd               # D-pad, Sổ/Lưu/Tải/Chất lượng/VFX, nhãn giờ
│   ├── character_sheet.gd   # bản thông tin nhân vật 3 tab (design/02 §3)
│   ├── weather_overlay.gd   # mưa/đom đóm phủ màn hình (không theo camera)
│   ├── tileset_builder.gd   # TileSet runtime từ atlas.png (TileMapLayer, Godot 4.3+)
│   ├── vfx_sheet.gd         # đọc sheet PNG+JSON kiểu Aseprite từ pixelfx
│   ├── vfx_player.gd        # phát VFX (loop/one-shot, blend additive cho "khí")
│   ├── vfx_library.gd       # thư viện VFX nạp LAZY (giữ RAM mobile trong tầm)
│   ├── gfx.gd               # tiện ích không asset (texture đèn radial…)
│   └── autoload/            # ContentDB · GameState · SaveMgr · Quality · TimeOfDay · World · Sfx
└── tools/
    ├── validate_content.gd  # check JSON/id — chạy trong CI
    ├── smoke_test.gd        # smoke không GPU: script/asset/VFX/tileset/save roundtrip (CI)
    ├── gen_audio.py         # sinh 10 SFX WAV tổng hợp -> game/assets/audio/
    └── gen_characters.py    # sinh sprite sheet nam/nữ + normal map -> game/assets/chars/
```

## Thay art thật vào đâu

| Placeholder hiện tại | Thay bằng | Ghi chú |
|---|---|---|
| `chunk.gd._draw()` | `TileMapLayer` scene per-chunk (32×32 tile, atlas ≤ 2048²) | Chuẩn tile & bảng màu: [design/01 §5–7](../design/01-art-lighting.md) |
| `player.gd._draw()` | `SpriteFrames` 64×64 (2 đầu) + normal map `_n` | [design/02 §2](../design/02-character-ui.md) |
| Đèn placeholder | `PointLight2D` + `texture_normal` | Ngân sách đèn: [design/05](../design/05-performance-android.md) |
| Hiệu ứng (chưa có) | Sprite sheet từ **pixelfx**: `node tools/render.mjs <id> --sheet` | [design/01 §8](../design/01-art-lighting.md) |

## Sinh lại asset (tái tạo được, không cần phần mềm vẽ)

```bash
# Tileset: 22 ô pixel art 32×32 -> game/assets/tiles/atlas.png
python3 game/tools/gen_atlas.py

# Nhân vật: sheet 4 hướng × 2 frame idle + normal map -> game/assets/chars/
python3 game/tools/gen_characters.py

# VFX: 12 effect + 6 biến thể ngũ hành từ repo pixelfx -> game/assets/vfx/
bash game/tools/export_vfx.sh

# Âm thanh: 10 SFX tổng hợp (click/pickup/hit/slash/levelup/quest/faint/thunder/die/craft)
python3 game/tools/gen_audio.py
```

## Benchmark hiệu năng (design/05)

- **Chất lượng tự thích ứng**: nếu FPS trung bình < 26 kéo dài, game tự hạ 1 bậc đồ hoạ
  (tối đa 2 lần/phiên) và hiện toast — chỉnh tay ở ⚙ sẽ reset bộ đếm.
- **LOD yêu thú**: quái cách > 640 px chỉ suy nghĩ 5 lần/giây và không vẽ lại mỗi frame.

1. Mở `benchmark.tscn` trong editor → **Play Scene** (Ctrl+Shift+F5).
2. Đứng yên 10 giây: Dev HUD hiện fps/draw/RAM; console log **gợi ý tier** (Thấp/Trung/Cao).
3. F1/F2/F3 ép tier ngay tại chỗ để so chất lượng — số liệu cơ sở (baseline) ghi vào bảng tính
   theo [design/07 §7](../design/07-research-roadmap.md).

## Kiểm tra dữ liệu trước khi build

```bash
godot --headless --path game -s res://tools/validate_content.gd   # JSON, id, tham chiếu chéo
godot --headless --path game -s res://tools/smoke_test.gd         # script/asset/save roundtrip
BENCH_SECONDS=5 BENCH_QUIT=1 godot --headless --path game res://benchmark.tscn  # bench CPU (CI)
```

→ Exit 0: JSON hợp lệ (id duy nhất, tham chiếu realm/item/technique đều tồn tại).
CI chạy đủ 3 lệnh trên mỗi push (xem `.github/workflows/game-build.yml`).
