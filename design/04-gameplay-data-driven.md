# Phần 4 — Gameplay loop tu tiên & kiến trúc Data-Driven (Godot 4)

Mục tiêu: vòng lặp chơi **ngắn–trung–dài hạn** bám vào thế giới mở, hệ thống tu tiên có chiều sâu
vừa sức solo dev, và kiến trúc dữ liệu **mở rộng không sửa code** (JSON/Resource + Save/Load gọn).

---

## 1. Vòng lặp chơi

### 1.1. Ba nhịp

| Nhịp | Thời lượng | Vòng lặp | Cảm xúc |
|---|---|---|---|
| **Ngắn** (phiêu lưu) | 5–15 phút | Rời động phủ → khám phá vùng → hái linh thảo / săn yêu thú / nhặt linh thạch → sự kiện ngẫu nhiên → về | Tò mò, "đi một lúc lại thấy cái mới" |
| **Trung** (tu luyện) | 1–3 giờ | Tích lũy tu vi & tài nguyên → **đột phá cảnh giới** / luyện đan / luyện khí / học công pháp mới → mở vùng & kỹ năng | Tiến bộ thấy được, "tu vi lên tay" |
| **Dài** (nhân quả) | 10–30 giờ | Tông môn, ân oán, boss thế giới, **độ kiếp → phi thăng**, thành lập/ủng hộ tông phái, kết thúc theo nhân quả | Huyền sử, "đạo của mình" |

### 1.2. Quy tắc liên kết map ↔ hệ thống

Mọi hệ thống tu tiên **phải** trả về thế giới mở (đây là khác biệt với RPG tu tiên menu-based):

- Tu luyện → cần **linh khí tại chỗ** (đứng gần linh mạch/động phủ tu nhanh hơn) → khuyến khích đi tìm nơi tốt.
- Đột phá → cần **địa điểm** (trận pháp/linh mạch) + có **độ kiếp** (weather event trên map).
- Luyện đan → nguyên liệu **mọc trên map theo mùa** (Linh Điền, rừng, hang).
- Ngự kiếm → vừa là di chuyển nhanh (fast-travel có cảm xúc) vừa là cách **ngắm map từ trên cao**.
- Tông môn/nhân quả → nhiệm vụ & phe phái đặt ở **thị trấn/phàm trần**, ảnh hưởng giá cả & NPC.

---

## 2. Hệ thống cảnh giới & đột phá

### 2.1. Thang cảnh giới (dữ liệu, không hardcode)

```
Phàm Nhân → Luyện Khí (9 tầng) → Trúc Cơ (3 tầng) → Kim Đan → Nguyên Anh
→ Hóa Thần → Luyện Hư → Hợp Thể → Đại Thừa → Độ Kiếp → Phi Thăng
```

Mỗi bậc là **1 dòng dữ liệu** (xem §5.1): % tu vi cần, hệ số chỉ số, thời gian thọ nguyên, yêu cầu
căn cơ, địa điểm đột phá hợp lệ. Thêm/cắt cảnh giới = sửa JSON.

### 2.2. Đột phá (khoảnh khắc "wow" của game)

1. **Chuẩn bị**: đủ tu vi 100% + tài nguyên (linh thạch, đan dược hỗ trợ) + **nơi đột phá**
   (linh mạch / trận pháp trên map — luôn có 1 điểm gần người chơi mới).
2. **Thiên kiếp** (từ Trúc Cơ trở đi): đổi weather preset sang `thien_kiep` (mây đen, sấm
   `lightning/*`, gió lớn) — **cảnh giới càng cao, kiếp càng dày** (3 → 9 đạo lôi).
3. **Mechanic mini**: QTE đơn giản/giữ nút + di chuyển tránh lôi (nhẹ nhàng, không hành động hardcore).
4. **Thành công**: cảnh giới mới + hiệu ứng `arcane/rune-circle` → `mana-burst` + nâng chỉ số theo
   bảng dữ liệu + mở khóa ô công pháp/pháp bảo.
5. **Thất bại**: tổn thất tu vi % (không mất trắng), thương nhẹ — "thiên kiếp" vẫn vui.

### 2.3. Linh căn & công pháp

- **Linh căn**: ngũ hành (Kim Mộc Thủy Hỏa Thổ) + tỉ lệ **dị linh căn** (Lôi, Băng, Phong, Quang,
  Ám…). Linh căn = **tỉ lệ học công pháp hệ đó + sát thương + màu VFX** (đổi palette VFX pixelfx).
- **Ngũ hành tương sinh/tương khắc** (đơn giản 1 vòng): Kim→Thủy→Mộc→Hỏa→Thổ→Kim (sinh);
  khắc ngược chiều. Áp cho sát thương (+25%/−25%) và đan phương (nguyên liệu khắc hệ = đan dược
  phụ trợ).
- **Công pháp**: 9 tầng/thứ bậc (Phàm–Hoàng–Huyền–Địa–Thiên); mỗi công pháp = 1–3 **thức**
  (skill) + nội tại (hồi linh lực, tốc độ ngự kiếm…). Học = sách/cơ duyên trong thế giới mở.
- Nam chính hợp công pháp **Kim/Phong/Lôi** (kiếm); Nữ chính hợp **Thủy/Mộc/Đan** — nhưng
  **không khóa cứng**: linh căn của nhân vật quyết định, khuyến khích build khác nhau mỗi lần chơi.

---

## 3. Ngự kiếm, pháp bảo, luyện đan & nhân quả

| Hệ thống | Cơ chế cốt lõi | Bám map thế nào |
|---|---|---|
| **Ngự kiếm phi hành** | Mở từ Trúc Cơ; bay tự do trên map (camera zoom out 0.5×, gió, mây); tiêu hao linh lực theo quãng đường | Bay cao = cách ngắm map (chiều sâu 3 tầng của Phần 1 tỏa sáng); vùng hạn chế bay (cấm địa) |
| **Pháp bảo** | 1 **bản mệnh** (ôn dưỡng theo thời gian thật, tăng "linh tính") + 2 ô dùng; skill active/cooldown | Rương boss, bí cảnh, thợ rèn ở thị trấn |
| **Luyện đan / Luyện khí** | Công thức = nguyên liệu + hỏa hầu (mini-game giữ nhiệt); phẩm chất 4 bậc | Nguyên liệu theo mùa/vùng; đan lò ở động phủ & thị trấn |
| **Tông môn** | Gia nhập 2–3 tông; cống hiến → công pháp, lương bổng, nhiệm vụ tuần | Mỗi tông 1 khu trên map (Sơn Môn, Huyền Cốc…) |
| **Nhân quả** | 3 biến: **Danh vọng** (phe phái), **Thiện–Ác** (−100…+100), **Nhân quả** (nợ/ân, tích tụ theo sự kiện) | NPC phản ứng, giá cả, nhiệm vụ mở/đóng, cảnh kết khác nhau |

> **Phạm vi solo dev**: mỗi hệ thống trên thiết kế **đủ 1 vòng lặp hay** trước khi mở rộng. Luyện đan
> 10 công thức hay hơn 100 công thức dở.

---

## 4. Kiến trúc dữ liệu: nguyên tắc

1. **Nội dung = file dữ liệu** (`content/*.json` + `*.tres`); **code = quy tắc**. Thêm công pháp
   mới không sửa `combat.gd`.
2. **Mọi tham chiếu bằng `id`** (string), có công cụ validate khi export — sai id = fail CI, không
   phải crash lúc chơi.
3. **Resource cho thứ cần editor** (skill có node VFX, scene bí cảnh); **JSON cho thứ số liệu hàng
   loạt** (vật phẩm, loot, cảnh giới) — sửa nhanh, diff rõ, hợp CI.
4. **Save = snapshot của runtime state**, không lưu ngược vào `content/` (content chỉ đọc).
5. **Phiên bản schema** (`"schema": 1`) trong mọi file save để migrate.

### 4.1. Cấu trúc thư mục dự án game

```
game/
├── project.godot
├── content/                     # ← dữ liệu game (JSON), KHÔNG code
│   ├── realms.json              # cảnh giới
│   ├── techniques.json          # công pháp
│   ├── items.json               # vật phẩm/đan dược/pháp bảo
│   ├── loot_tables.json
│   ├── characters.json          # template nam/nữ + NPC
│   ├── quests.json
│   ├── biomes.json
│   └── world/                   # chunk data / scene chunk
├── data/                        # Resource .tres: skill, VFX binding
├── scenes/  scripts/  assets/
└── tools/validate_content.gd    # chạy headless trong CI
```

---

## 5. Schema dữ liệu (JSON)

### 5.1. Cảnh giới — `content/realms.json`

```json
{
  "schema": 1,
  "realms": [
    {
      "id": "truc_co",
      "name": "Trúc Cơ",
      "order": 20,
      "tiers": 3,
      "tu_vi_per_tier": 10000,
      "stat_bonus": { "linh_luc_max": 400, "the_phach": 120, "than_thuc": 80 },
      "tho_nguyen": 300,
      "breakthrough": {
        "required_căn_cơ": "trung_pham",
        "location_tags": ["linh_mach", "trận_pháp"],
        "items": [ { "id": "linh_thach_ha", "count": 50 }, { "id": "tru_khi_dan", "count": 2 } ],
        "thien_kiep": { "lightning_bolts": 3, "weather": "thien_kiep_1" }
      }
    }
  ]
}
```

### 5.2. Công pháp — `content/techniques.json`

```json
{
  "schema": 1,
  "techniques": [
    {
      "id": "loi_van_tam_thuc",
      "name": "Lôi Vân Tam Thức",
      "grade": "hoang",
      "element": ["kim", "loi"],
      "tiers": 9,
      "learn": { "realm": "lam_khi_6", "linh_can_any": ["kim", "loi", "phong"] },
      "passives": [ { "stat": "toc_do_ngu_kiem", "per_tier": 0.05 } ],
      "skills": ["kiem_khi_tram", "loi_hoa_thien", "kiem_quyet_lech"]
    }
  ]
}
```

### 5.3. Vật phẩm & loot — `content/items.json`, `loot_tables.json`

```json
{
  "schema": 1,
  "items": [
    {
      "id": "tru_khi_dan",
      "name": "Tụ Khí Đan",
      "type": "dan_duoc",
      "rank": "hoang",
      "icon": "res://assets/items/tru_khi_dan.png",
      "effects": [ { "stat": "tu_vi", "value": 200, "when": "use" } ],
      "price": { "currency": "linh_thach_ha", "value": 12 },
      "stack": 99
    }
  ],
  "loot_tables": [
    {
      "id": "yeu_xa_huyen_coc",
      "rolls": [1, 2],
      "entries": [
        { "item": "linh_thach_ha", "weight": 60, "count": [2, 6] },
        { "item": "xa_dan", "weight": 25, "count": [1, 2] },
        { "item": "tru_khi_dan", "weight": 10, "count": [1, 1] },
        { "item": "ngoc_bich_ho", "weight": 5,  "count": [1, 1] }
      ]
    }
  ]
}
```

### 5.4. Nhân vật — `content/characters.json` (template) + save runtime

```json
{
  "schema": 1,
  "characters": [
    {
      "id": "lam_van_kiem",
      "display_name": "Lâm Vấn Kiếm",
      "dao_hieu": "Trảm Phong",
      "gender": "nam",
      "faction": "tan_tu",
      "linh_can": { "chinh": "kim", "phu": "phong", "di": "loi", "di_rate": 0.03 },
      "realm_start": "lam_khi_1",
      "base_stats": { "linh_luc": 120, "khi_huyet": 90, "the_phach": 85, "than_thuc": 60 },
      "start_items": ["kiem_thanh_phong", "tru_khi_dan"],
      "sprite": "res://assets/chars/lam_van_kiem.tres"
    },
    {
      "id": "to_linh_chi",
      "display_name": "Tô Linh Chi",
      "dao_hieu": "Mộc Tâm",
      "gender": "nu",
      "faction": "tan_tu",
      "linh_can": { "chinh": "moc", "phu": "thuy", "di": "ngoc_khi", "di_rate": 0.05 },
      "realm_start": "lam_khi_1",
      "base_stats": { "linh_luc": 160, "khi_huyet": 70, "the_phach": 65, "than_thuc": 95 },
      "start_items": ["dan_lo_thanh_tam", "thao_linh_chi"],
      "sprite": "res://assets/chars/to_linh_chi.tres"
    }
  ]
}
```

---

## 6. Runtime: ContentDB, GameState, Save/Load

### 6.1. ContentDB (autoload) — nạp & tra cứu

```gdscript
extends Node
# content_db.gd — autoload "ContentDB"

var realms := {}      # id -> Dictionary
var items := {}
var techniques := {}

func _ready() -> void:
    _load("res://content/realms.json", realms)
    _load("res://content/items.json", items)
    _load("res://content/techniques.json", techniques)

func _load(path: String, into: Dictionary) -> void:
    var text := FileAccess.get_file_as_string(path)
    var data: Dictionary = JSON.parse_string(text)
    assert(data != null, "JSON hỏng: %s" % path)
    var key: String = data.keys().filter(func(k): return k != "schema")[0]
    for row: Dictionary in data[key]:
        into[row["id"]] = row

func item(id: String) -> Dictionary:
    assert(items.has(id), "item id không tồn tại: %s" % id)
    return items[id]
```

### 6.2. Save/Load — `user://`, JSON, có phiên bản

```gdscript
extends Node
# save_manager.gd — autoload "Save"

const SCHEMA := 1

func save_game(slot := "slot1") -> Error:
    var state := {
        "schema": SCHEMA,
        "play_time": GameState.play_time,
        "world_seed": GameState.world_seed,
        "active": GameState.active_character.id,
        "party": GameState.party.map(func(c): return _char_snapshot(c)),
        "chunk_state": GameState.dirty_chunks,     # { "chunk:3,-1": {...} }
        "flags": GameState.flags                    # quest/karma flags
    }
    var path := "user://saves/%s.json" % slot
    DirAccess.make_dir_recursive_absolute("user://saves")
    var tmp := FileAccess.open(path + ".tmp", FileAccess.WRITE)
    tmp.store_string(JSON.stringify(state, "  "))
    tmp.close()
    DirAccess.rename_absolute(path + ".tmp", path)   # ghi nguyên tử: hỏng giữa chừng không mất save cũ
    return OK

func load_game(slot := "slot1") -> Error:
    var text := FileAccess.get_file_as_string("user://saves/%s.json" % slot)
    var state: Dictionary = JSON.parse_string(text)
    state = _migrate(state)        # if state.schema < SCHEMA: chuỗi migrate tuần tự
    GameState.apply(state)
    return OK

func _migrate(s: Dictionary) -> Dictionary:
    var v := int(s.get("schema", 1))
    if v == 1: return s
    # ví dụ: if v == 2: s["party"] = s["heroes"]; s["schema"] = 3; ...
    push_error("Save version %d không hỗ trợ" % v)
    return s
```

Quy ước save:
- **3 slot thủ công + 1 autosave** (mỗi 5 phút & khi đổi vùng) — autosave xoay vòng 2 bản.
- Snapshot nhân vật gồm: chỉ số, cảnh giới/tu vi, túi, công pháp + tầng, pháp bảo + linh tính,
  kỹ năng cooldown, vị trí, thời gian chơi.
- **Không lưu** particle, node, animation — chỉ dữ liệu thuần (save nhẹ < 200 KB cho 3 slot).
- Xuất/nhập save dạng JSON text → dễ chia sẻ/debug (thiện ích cho cộng đồng mod/save-sharing).

### 6.3. GameState (autoload)

Giữ runtime thuần: `active_character`, `party`, `world_seed`, `dirty_chunks`, `flags`, `play_time`.
Mọi system (combat, loot, quest) **gọi GameState**, không giữ state cục bộ. UI (Phần 2) chỉ đọc.

---

## 7. Mở rộng & chống "code cứng"

| Muốn thêm | Cần làm | Không cần sửa |
|---|---|---|
| Cảnh giới mới | +1 object `realms.json` | `breakthrough.gd` |
| Công pháp/thức mới | +1 dòng `techniques.json` + skill `.tres` | combat core |
| Vật phẩm/loot | +1 dòng `items.json` / `loot_tables.json` | loot.gd |
| NPC/nhân vật | +1 dòng `characters.json` + sprite | party.gd |
| Biome/sự kiện | +1 dòng `biomes.json` + scene chunk | chunk manager |
| Save fields mới | bump `schema` + 1 hàm migrate | mọi save cũ |

**Validate trong CI** (headless): `godot --headless -s tools/validate_content.gd` — kiểm tra id
duy nhất, tham chiếu hợp lệ, loot weight > 0, save schema đúng. Chạy ở mọi PR
(xem [Phần 6](06-github-pipeline.md)).

---

## 8. Hành động kế tiếp

1. Chốt danh sách **nội dung tối thiểu M1**: 2 cảnh giới đầu (Phàm Nhân, Luyện Khí), 6 công pháp,
   20 vật phẩm, 5 loot table — viết JSON thật theo schema §5.
2. Code `ContentDB` + `Save` (§6), viết 1 test headless: nạp JSON → build nhân vật → save → load →
   so khớp.
3. Mini-game đột phá (§2.2) prototype 1 ngày — đo xem có "đã" không trước khi làm hệ thống khác.
4. Ghi các id nội dung vào bảng tra (1 sheet CSV) để tránh trùng khi thêm hàng loạt.
