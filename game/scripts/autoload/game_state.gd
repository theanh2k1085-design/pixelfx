extends Node
## GameState (autoload) — runtime state thuần: party, thời gian chơi, cờ sự kiện, chunk dirty.
## UI chỉ ĐỌC state này; mọi system gameplay GỌI state này (single source of truth).

var active: CharacterData = null
var party: Array = []            # Array[CharacterData]
var play_time := 0.0             # giây
var world_seed := 20261208
var flags := {}                  # cờ quest/nhân quả: id -> giá trị
var dirty_chunks := {}           # "chunk:x,y" -> Dictionary state đã đổi

signal active_changed(c: CharacterData)
signal quest_completed(quest: Dictionary)
signal player_fainted
signal player_damaged(amount: float)
signal achievement_unlocked(a: Dictionary)

var quest_done := {}               # id -> true
var kill_counts := {}              # enemy id (hoặc "*") -> số đã hạ
var collect_counts := {}           # item id -> tổng số đã nhặt (thành tựu)
var ach_done := {}                 # achievement id -> true
var _check_accum := 0.0

var _autosave_accum := 0.0

func _ready() -> void:
	_build_party_from_content()

func _process(delta: float) -> void:
	play_time += delta
	_autosave_accum += delta
	if _autosave_accum >= 300.0:      # autosave 5 phút/lần
		_autosave_accum = 0.0
		SaveMgr.save_game("autosave")
	_check_accum += delta
	if _check_accum >= 5.0:           # nhiệm vụ kiểm tra định kỳ (loại collect/realm)
		_check_accum = 0.0
		check_quests()
		check_achievements()

func _build_party_from_content() -> void:
	for id in ContentDB.characters:
		var t: Dictionary = ContentDB.characters[id]
		party.append(CharacterData.from_template(t))
	if party.size() > 0:
		active = party[0]

func switch_active() -> void:
	if party.size() < 2:
		return
	var idx := party.find(active)
	active = party[(idx + 1) % party.size()]
	print("[GameState] Vai chính: %s" % active.display_name)
	active_changed.emit(active)

# --- Túi đồ (inventory của vai chính) ---

func count_item(id: String) -> int:
	if active == null:
		return 0
	var total := 0
	for e in active.inventory:
		if str(e.id) == id:
			total += int(e.count)
	return total

## Bonus thụ động từ công pháp (techniques.json passives: stat × per_tier × tầng).
func technique_passive(stat: String) -> float:
	if active == null or active.technique_id == "":
		return 0.0
	var t := ContentDB.technique(active.technique_id)
	for p in t.get("passives", []):
		if str(p.get("stat", "")) == stat:
			return float(p.get("per_tier", 0.0)) * active.technique_tier
	return 0.0

## Túi đồ dạng map {id: count} cho UI (inventory gốc là mảng [{id, count}]).
func inventory_map() -> Dictionary:
	var out := {}
	if active == null:
		return out
	for e in active.inventory:
		out[str(e.id)] = int(e.get("count", 0))
	return out

func add_item(id: String, n: int) -> void:
	if active == null or n == 0:
		return
	if n > 0:
		collect_counts[id] = int(collect_counts.get(id, 0)) + n
	for e in active.inventory:
		if str(e.id) == id:
			e.count = int(e.count) + n
			check_quests()
			check_achievements()
			return
	active.inventory.append({"id": id, "count": n})
	check_quests()
	check_achievements()

# --- Sát thương (yêu thú chạm người) ---

func player_take_damage(n: float) -> void:
	if active == null or n <= 0.0:
		return
	var kh := maxf(0.0, float(active.stats.get("khi_huyet", 100)) - n)
	active.stats["khi_huyet"] = kh
	player_damaged.emit(n)
	if kh <= 0.0:
		active.stats["khi_huyet"] = float(active.stats.get("khi_huyet_max", 100)) * 0.5
		player_fainted.emit()

## Dùng vật phẩm (đan dược...): áp effects [{stat,value,when}] từ content/items.json, trừ 1 phần.
func use_item(id: String) -> bool:
	var c := active
	if c == null or count_item(id) <= 0:
		return false
	var item := ContentDB.item(id)
	if item.is_empty():
		return false
	for e in item.get("effects", []):
		if str(e.get("when", "use")) != "use":
			continue
		var v := float(e.get("value", 0))
		var key := str(e.get("stat", ""))
		if key == "":
			continue
		if key == "tu_vi":
			c.tu_vi = maxf(0.0, c.tu_vi + v)
		elif key == "khi_huyet":
			var mx := float(c.stats.get("khi_huyet_max", 100))
			c.stats["khi_huyet"] = clampf(float(c.stats.get("khi_huyet", mx)) + v, 1.0, mx)
		else:
			c.stats[key] = float(c.stats.get(key, 0.0)) + v
	add_item(id, -1)
	return true

# --- Nhiệm vụ (data-driven, design/04 §1) ---

func active_quests() -> Array:
	# trả [{name, progress}] — tối đa 3 cho HUD tracker
	var out := []
	for id in ContentDB.quests:
		if quest_done.has(id):
			continue
		var q: Dictionary = ContentDB.quests[id]
		out.append({"name": str(q.get("name", id)), "progress": _quest_progress(q)})
		if out.size() >= 3:
			break
	return out

func check_quests() -> void:
	for id in ContentDB.quests:
		if quest_done.has(id):
			continue
		var q: Dictionary = ContentDB.quests[id]
		if not _quest_ok(q):
			continue
		quest_done[id] = true
		var reward: Dictionary = q.get("reward", {})
		if active:
			active.tu_vi += float(reward.get("tu_vi", 0))
		for it in reward.get("items", []):
			add_item(str(it.get("id", "")), int(it.get("count", 1)))
		print("[Quest] Hoàn thành: %s" % str(q.get("name", id)))
		quest_completed.emit(q)

func _quest_ok(q: Dictionary) -> bool:
	match str(q.get("type", "")):
		"collect":
			return count_item(str(q.get("item", ""))) >= int(q.get("count", 1))
		"realm":
			var r := ContentDB.realm(active.realm_id) if active else {}
			return int(r.get("order", 0)) >= int(ContentDB.realm(str(q.get("realm", ""))).get("order", 0))
		"flag":
			return bool(flags.get(str(q.get("flag", "")), false))
		"kill":
			return int(kill_counts.get(str(q.get("enemy", "*")), 0)) >= int(q.get("count", 1))
	return false

func _quest_progress(q: Dictionary) -> String:
	match str(q.get("type", "")):
		"collect":
			return "%d/%d" % [count_item(str(q.get("item", ""))), int(q.get("count", 1))]
		"realm":
			return ContentDB.realm(str(q.get("realm", ""))).get("name", "")
		"flag":
			return "0/1"
		"kill":
			return "%d/%d" % [int(kill_counts.get(str(q.get("enemy", "*")), 0)), int(q.get("count", 1))]
	return ""

## Ghi nhận 1 lần hạ quái (enemy.gd gọi lúc chết) — chạy quest type "kill".
func register_kill(enemy_id: String) -> void:
	kill_counts[enemy_id] = int(kill_counts.get(enemy_id, 0)) + 1
	kill_counts["*"] = int(kill_counts.get("*", 0)) + 1
	check_quests()
	check_achievements()

# --- Thành tựu (content/achievements.json) ---

func check_achievements() -> void:
	for id in ContentDB.achievements:
		if ach_done.has(id):
			continue
		var a: Dictionary = ContentDB.achievements[id]
		if not _ach_ok(a):
			continue
		ach_done[id] = true                  # đánh dấu TRƯỚC khi thưởng (chống chạy lại)
		for it in a.get("reward", {}).get("items", []):
			add_item(str(it.get("id", "")), int(it.get("count", 1)))
		if active and float(a.get("reward", {}).get("tu_vi", 0)) > 0:
			active.tu_vi += float(a["reward"].get("tu_vi", 0))
		achievement_unlocked.emit(a)

func _ach_ok(a: Dictionary) -> bool:
	match str(a.get("type", "")):
		"kill":
			return int(kill_counts.get(str(a.get("enemy", "*")), 0)) >= int(a.get("count", 1))
		"collect":
			return int(collect_counts.get(str(a.get("item", "")), 0)) >= int(a.get("count", 1))
		"realm":
			var r := ContentDB.realm(active.realm_id) if active else {}
			return int(r.get("order", 0)) >= int(ContentDB.realm(str(a.get("realm", ""))).get("order", 0))
		"flag":
			return bool(flags.get(str(a.get("flag", "")), false))
		"quests":
			return quest_done.size() >= int(a.get("count", 1))
	return false

# --- Snapshot / hồi phục cho Save (chỉ dữ liệu thuần, không lưu node) ---

func snapshot() -> Dictionary:
	return {
		"play_time": play_time,
		"world_seed": world_seed,
		"active": active.id if active else "",
		"party": party.map(func(c): return c.to_dict()),
		"flags": flags,
		"quest_done": quest_done,
		"kill_counts": kill_counts,
		"collect_counts": collect_counts,
		"ach_done": ach_done,
		"chunk_state": dirty_chunks,
	}

func apply(state: Dictionary) -> void:
	play_time = float(state.get("play_time", 0.0))
	world_seed = int(state.get("world_seed", world_seed))
	flags = state.get("flags", {})
	quest_done = state.get("quest_done", {})
	kill_counts = state.get("kill_counts", {})
	collect_counts = state.get("collect_counts", {})
	ach_done = state.get("ach_done", {})
	dirty_chunks = state.get("chunk_state", {})
	var rows = state.get("party", [])
	party.clear()
	for row in rows:
		var c := CharacterData.new()
		c.from_dict(row)
		party.append(c)
	active = null
	for c in party:
		if c.id == state.get("active", ""):
			active = c
	if active == null and party.size() > 0:
		active = party[0]
	active_changed.emit(active)
