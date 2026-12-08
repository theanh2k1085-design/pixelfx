extends SceneTree
## smoke_test.gd — CI smoke không cần GPU: tải script/asset/JSON chính, dựng object, save roundtrip.
## Chạy:  godot --headless --path game -s res://tools/smoke_test.gd   (exit 0 = OK)
## Dùng preload thay class_name để chạy được cả khi .godot cache chưa sinh.

const CD := preload("res://scripts/character_data.gd")
const VS := preload("res://scripts/vfx_sheet.gd")
const TB := preload("res://scripts/tileset_builder.gd")

var errors := 0

func _initialize() -> void:
	_check_scripts()
	_check_characters()
	_check_vfx()
	_check_tileset()
	if errors == 0:
		print("✅ Smoke OK — script/asset/JSON/save roundtrip đều đạt")
		quit(0)
	else:
		print("❌ Smoke: %d lỗi" % errors)
		quit(1)

func _check_scripts() -> void:
	for p in [
		"res://scripts/player.gd", "res://scripts/chunk.gd", "res://scripts/free_camera_2d.gd",
		"res://scripts/npc.gd", "res://scripts/breakthrough_minigame.gd",
		"res://scripts/pickup.gd", "res://scripts/inventory_popup.gd",
		"res://scripts/enemy.gd", "res://scripts/float_text.gd",
		"res://scripts/minimap.gd", "res://scripts/autoload/audio_manager.gd",
		"res://scripts/alchemy_furnace.gd", "res://scripts/alchemy_minigame.gd",
		"res://scripts/settings_popup.gd", "res://scripts/merchant.gd",
		"res://scripts/shop_popup.gd",
		"res://scripts/title_menu.gd", "res://scripts/quest_journal.gd",
		"res://scripts/pause_menu.gd", "res://scripts/achievements_popup.gd",
		"res://scripts/waypoint.gd", "res://scripts/technique_popup.gd",
		"res://scripts/fishing_spot.gd", "res://scripts/fishing_minigame.gd",
		"res://scripts/sun_moon.gd", "res://scripts/cloud_layer.gd",
		"res://scripts/character_sheet.gd", "res://scripts/character_data.gd",
		"res://scripts/vfx_player.gd", "res://scripts/vfx_library.gd", "res://scripts/vfx_sheet.gd",
		"res://scripts/hud.gd", "res://scripts/benchmark.gd", "res://scripts/weather_overlay.gd",
		"res://scripts/dev_hud.gd", "res://scripts/tileset_builder.gd", "res://scripts/motes.gd",
		"res://scripts/main.gd", "res://scripts/autoload/game_state.gd",
		"res://scripts/autoload/save_manager.gd", "res://scripts/autoload/quality.gd",
		"res://scripts/autoload/content_db.gd", "res://scripts/autoload/time_of_day.gd",
		"res://scripts/autoload/chunk_manager.gd", "res://scripts/autoload/gfx.gd",
		"res://scripts/character_sprites.gd", "res://scripts/hills_layer.gd",
		"res://scripts/alchemy_bar.gd", "res://scripts/alchemy_furnace.gd",
	]:
		var s = load(p)
		if s == null:
			_err("Không tải được script (sai cú pháp?): %s" % p)
		elif s is GDScript and not s.can_instantiate():
			_err("Script lỗi biên dịch (parse/compile): %s" % p)

func _check_characters() -> void:
	var text := FileAccess.get_file_as_string("res://content/characters.json")
	var data = JSON.parse_string(text)
	if typeof(data) != TYPE_DICTIONARY:
		_err("characters.json hỏng")
		return
	for row in data["characters"]:
		var c = CD.from_template(row)
		if c.id == "" or c.technique_id == "":
			_err("Template thiếu id/technique: %s" % str(row.get("id", "?")))
		# roundtrip save: dict -> object -> dict -> object
		var d: Dictionary = c.to_dict()
		var c2 = CD.new()
		c2.from_dict(d)
		if c2.id != c.id or c2.technique_id != c.technique_id or c2.realm_tier != c.realm_tier:
			_err("Save roundtrip lệch dữ liệu: %s" % c.id)
	print("  · characters: %d template roundtrip OK" % data["characters"].size())

func _check_vfx() -> void:
	var n := 0
	var dir := DirAccess.open("res://assets/vfx")
	for f in dir.get_files():
		if not f.ends_with(".json"):
			continue
		var s = VS.load_pair("res://assets/vfx/" + f.trim_suffix(".json"))
		if s == null or s.frames.is_empty() or s.texture == null:
			_err("VFX sheet hỏng: %s" % f)
		else:
			n += 1
	print("  · vfx: %d sheet nạp OK" % n)

func _check_tileset() -> void:
	var ts = TB.build()
	if ts == null or ts.get_source_count() == 0:
		_err("TileSet dựng thất bại")
	else:
		print("  · tileset: %d ô, %d source OK" % [TB.TILES.size(), ts.get_source_count()])

func _err(msg: String) -> void:
	errors += 1
	printerr("  ✗ " + msg)
	if OS.has_environment("GITHUB_ACTIONS"):
		print("::error::smoke: " + msg)
