class_name CharacterData
extends Resource
## Dữ liệu nhân vật runtime (nam/nữ). UI chỉ bind từ đây (design/02 §4.2, design/04 §5.4).

@export var id := ""
@export var display_name := ""
@export var dao_hieu := ""
@export var gender := "nam"            # "nam" | "nu"
@export var faction := "tan_tu"

var linh_can := {}                     # {chinh, phu, di, di_rate}
var realm_id := "pham_nhan"
var realm_tier := 1
var technique_id := ""                 # công pháp đang tu (content/techniques.json)
var technique_tier := 1                # tầng công pháp (passives per_tier)
var tu_vi := 0.0                       # điểm tu vi trong cảnh giới hiện tại
var stats := {}                        # linh_luc, linh_luc_max, khi_huyet, the_phach, than_thuc...
var inventory := []                    # [{id, count}]
var position := Vector2.ZERO           # vị trí trong thế giới

static func from_template(t: Dictionary) -> CharacterData:
	var c := CharacterData.new()
	c.id = str(t.get("id", ""))
	c.display_name = str(t.get("display_name", ""))
	c.dao_hieu = str(t.get("dao_hieu", ""))
	c.gender = str(t.get("gender", "nam"))
	c.faction = str(t.get("faction", "tan_tu"))
	c.linh_can = t.get("linh_can", {})
	var realm: Dictionary = t.get("realm", {})
	c.realm_id = str(realm.get("id", "pham_nhan"))
	c.realm_tier = int(realm.get("tier", 1))
	c.technique_id = str(t.get("technique", ""))
	c.tu_vi = float(t.get("tu_vi", 0.0))
	c.stats = t.get("base_stats", {}).duplicate()
	for it in t.get("start_items", []):
		c.inventory.append({"id": it, "count": 1})
	return c

func to_dict() -> Dictionary:
	return {
		"id": id, "display_name": display_name, "dao_hieu": dao_hieu,
		"gender": gender, "faction": faction, "linh_can": linh_can,
		"realm": {"id": realm_id, "tier": realm_tier}, "tu_vi": tu_vi,
		"technique": technique_id, "technique_tier": technique_tier,
		"base_stats": stats, "start_items": inventory.map(func(e): return e.id),
		"inventory": inventory.map(func(e): return {"id": str(e.id), "count": int(e.count)}),
		"pos": [position.x, position.y],
	}

func from_dict(d: Dictionary) -> void:
	var t := d.duplicate(true)
	t["start_items"] = d.get("start_items", [])
	var built := CharacterData.from_template(t)
	id = built.id
	display_name = built.display_name
	dao_hieu = built.dao_hieu
	gender = built.gender
	faction = built.faction
	linh_can = built.linh_can
	realm_id = built.realm_id
	realm_tier = built.realm_tier
	technique_id = built.technique_id
	technique_tier = int(d.get("technique_tier", 1))
	tu_vi = built.tu_vi
	stats = built.stats
	inventory = built.inventory
	# lưu theo dòng {id, count} (giữ số lượng stack) — fallback cho save cũ
	var rows = d.get("inventory", [])
	if rows is Array and rows.size() > 0:
		inventory = []
		for r in rows:
			inventory.append({"id": str(r.get("id", "")), "count": int(r.get("count", 1))})
	var pos = d.get("pos", [0, 0])
	position = Vector2(pos[0], pos[1])

# --- Nhãn hiển thị (UI chỉ đọc, không tự tính) ---

func realm_label() -> String:
	var r := ContentDB.realm(realm_id)
	var name := str(r.get("name", realm_id))
	if int(r.get("tiers", 1)) <= 1:
		return name
	return "%s tầng %d" % [name, realm_tier]

func tu_vi_percent() -> float:
	var r := ContentDB.realm(realm_id)
	var need := float(r.get("tu_vi_per_tier", 1000.0))
	return clampf(tu_vi / need * 100.0, 0.0, 100.0)

func tho_nguyen_label() -> String:
	var r := ContentDB.realm(realm_id)
	return str(int(r.get("tho_nguyen", 100)))

func linh_can_label() -> String:
	var chinh := str(linh_can.get("chinh", "?"))
	var di := str(linh_can.get("di", ""))
	if di != "":
		return "%s · Dị: %s" % [chinh.capitalize(), di.capitalize()]
	return chinh.capitalize()

func technique_label() -> String:
	var t := ContentDB.technique(technique_id)
	if t.is_empty():
		return "—"
	return "%s · %s" % [str(t.get("name", technique_id)), str(t.get("grade", "")).capitalize()]

func technique_element_label() -> String:
	var t := ContentDB.technique(technique_id)
	if t.is_empty():
		return "—"
	var parts: Array = t.get("element", [])
	var names := PackedStringArray()
	for e in parts:
		names.append(str(e).capitalize())
	return " / ".join(names)

func first_phap_bao_label() -> String:
	for e in inventory:
		var row := ContentDB.item(str(e.id))
		if str(row.get("type", "")) == "phap_bao":
			return str(row.get("name", e.id))
	return "—"
