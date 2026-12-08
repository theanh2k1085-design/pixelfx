extends Node
## ContentDB (autoload) — nạp toàn bộ dữ liệu game từ content/*.json.
## Thêm nội dung = thêm dòng JSON, KHÔNG sửa file này (xem design/04-gameplay-data-driven.md).

var realms := {}       # id -> Dictionary
var items := {}
var techniques := {}
var loot_tables := {}
var characters := {}   # template nhân vật (nam/nữ, NPC)
var quests := {}
var enemies := {}
var recipes := {}
var achievements := {}

func _ready() -> void:
	_load_table("res://content/realms.json", realms)
	_load_table("res://content/items.json", items)
	_load_table("res://content/techniques.json", techniques)
	_load_table("res://content/loot_tables.json", loot_tables)
	_load_table("res://content/characters.json", characters)
	_load_table("res://content/quests.json", quests)
	_load_table("res://content/enemies.json", enemies)
	_load_table("res://content/recipes.json", recipes)
	_load_table("res://content/achievements.json", achievements)
	print("[ContentDB] realms=%d items=%d techniques=%d loot=%d characters=%d quests=%d enemies=%d recipes=%d ach=%d" %
		[realms.size(), items.size(), techniques.size(), loot_tables.size(), characters.size(), quests.size(), enemies.size(), recipes.size(), achievements.size()])

func _load_table(path: String, into: Dictionary) -> void:
	var text := FileAccess.get_file_as_string(path)
	if text.is_empty():
		push_error("[ContentDB] Không đọc được file: %s" % path)
		return
	var data = JSON.parse_string(text)
	if typeof(data) != TYPE_DICTIONARY:
		push_error("[ContentDB] JSON không phải object: %s" % path)
		return
	for key in data.keys():
		if key == "schema":
			continue
		var rows = data[key]
		if typeof(rows) != TYPE_ARRAY:
			continue
		for row in rows:
			if typeof(row) == TYPE_DICTIONARY and row.has("id"):
				into[row["id"]] = row
			else:
				push_error("[ContentDB] Dòng thiếu id trong %s" % path)

# --- Tra cứu (trả Dictionary rỗng + báo lỗi thay vì crash) ---

func realm(id: String) -> Dictionary:
	return _get(realms, id, "realm")

func item(id: String) -> Dictionary:
	return _get(items, id, "item")

func technique(id: String) -> Dictionary:
	return _get(techniques, id, "technique")

func loot_table(id: String) -> Dictionary:
	return _get(loot_tables, id, "loot_table")

func quest(id: String) -> Dictionary:
	return _get(quests, id, "quest")

func enemy(id: String) -> Dictionary:
	return _get(enemies, id, "enemy")

func recipe(id: String) -> Dictionary:
	return _get(recipes, id, "recipe")

func achievement(id: String) -> Dictionary:
	return _get(achievements, id, "achievement")

func _get(table: Dictionary, id: String, kind: String) -> Dictionary:
	if table.has(id):
		return table[id]
	push_error("[ContentDB] %s id không tồn tại: %s" % [kind, id])
	return {}
