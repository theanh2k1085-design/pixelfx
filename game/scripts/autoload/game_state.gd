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

var _autosave_accum := 0.0

func _ready() -> void:
	_build_party_from_content()

func _process(delta: float) -> void:
	play_time += delta
	_autosave_accum += delta
	if _autosave_accum >= 300.0:      # autosave 5 phút/lần
		_autosave_accum = 0.0
		SaveMgr.save_game("autosave")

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

# --- Snapshot / hồi phục cho Save (chỉ dữ liệu thuần, không lưu node) ---

func snapshot() -> Dictionary:
	return {
		"play_time": play_time,
		"world_seed": world_seed,
		"active": active.id if active else "",
		"party": party.map(func(c): return c.to_dict()),
		"flags": flags,
		"chunk_state": dirty_chunks,
	}

func apply(state: Dictionary) -> void:
	play_time = float(state.get("play_time", 0.0))
	world_seed = int(state.get("world_seed", world_seed))
	flags = state.get("flags", {})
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
