extends Node
## SaveMgr (autoload) — Save/Load JSON vào user://, ghi nguyên tử + có schema version.
## Xem design/04-gameplay-data-driven.md §6.

const SCHEMA := 1

func save_game(slot := "slot1") -> Error:
	var state: Dictionary = GameState.snapshot()
	state["schema"] = SCHEMA
	DirAccess.make_dir_recursive_absolute("user://saves")
	var path := "user://saves/%s.json" % slot
	var tmp := FileAccess.open(path + ".tmp", FileAccess.WRITE)
	if tmp == null:
		push_error("[Save] Không ghi được: %s" % path)
		return ERR_CANT_CREATE
	tmp.store_string(JSON.stringify(state, "  "))
	tmp.close()
	DirAccess.rename_absolute(path + ".tmp", path)   # hỏng giữa chừng không mất save cũ
	print("[Save] Đã lưu: %s" % path)
	return OK

func load_game(slot := "slot1") -> Error:
	var path := "user://saves/%s.json" % slot
	var text := FileAccess.get_file_as_string(path)
	if text.is_empty():
		push_error("[Save] Không có save: %s" % path)
		return ERR_FILE_NOT_FOUND
	var state = JSON.parse_string(text)
	if typeof(state) != TYPE_DICTIONARY:
		push_error("[Save] Save hỏng: %s" % path)
		return ERR_FILE_CORRUPT
	state = _migrate(state)
	GameState.apply(state)
	print("[Save] Đã tải: %s" % path)
	return OK

func has_save(slot := "slot1") -> bool:
	return FileAccess.file_exists("user://saves/%s.json" % slot)

func erase(slot := "slot1") -> void:
	var path := "user://saves/%s.json" % slot
	if FileAccess.file_exists(path):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(path))

## Slot có file mới nhất (cho nút "Tiếp tục"): so sánh thời gian sửa file.
func latest_slot() -> String:
	var best := ""
	var best_t := 0
	var dir := DirAccess.open("user://saves")
	if dir:
		for f in dir.get_files():
			if f.ends_with(".json"):
				var t := FileAccess.get_modified_time("user://saves/" + f)
				if t >= best_t:
					best_t = t
					best = f.get_basename()
	return best

func _migrate(s: Dictionary) -> Dictionary:
	var v := int(s.get("schema", 1))
	# Chuỗi migrate tuần tự khi bump schema. Ví dụ:
	# if v == 1:
	#     s["heroes"] = s.get("party", []); s["schema"] = 2; v = 2
	if v == SCHEMA:
		return s
	push_error("[Save] Schema %d không hỗ trợ (hiện tại: %d)" % [v, SCHEMA])
	return s
