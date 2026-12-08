class_name VfxLibrary
extends RefCounted
## VfxLibrary — thư viện VFX từ assets/vfx/*.png|json (xuất từ repo pixelfx).
## Nạp LAZY: chỉ tải sheet khi phát lần đầu (giữ RAM mobile trong tầm, design/05 §3).

const DIR := "res://assets/vfx"

# Tên file -> blend additive ("khí"/ánh sáng) hay thường
const ADDITIVE := {
	"rune-circle": true, "magic-circle-cast": true, "mana-burst": true,
	"portal": true, "spirit-flame": true, "lightning-strike": true,
	"heal-aoe": true, "level-up": true, "gem-spin": true,
	"fireflies": true, "rain": false, "sword-slash": false,
}

static var _sheets := {}      # name -> VfxSheet (lazy)
static var _names := []       # thứ tự duyệt

static func discover() -> Array:
	_names.clear()
	var dir := DirAccess.open(DIR)
	if dir == null:
		push_warning("[VfxLib] Không mở được %s" % DIR)
		return []
	for f in dir.get_files():
		if f.ends_with(".json"):
			_names.append(f.trim_suffix(".json"))
	_names.sort()
	return _names

static func names() -> Array:
	if _names.is_empty():
		discover()
	return _names

static func display_name(vfx_name: String) -> String:
	var s := get_sheet(vfx_name)
	return s.display_name if s else vfx_name

static func get_sheet(vfx_name: String) -> VfxSheet:
	if _sheets.has(vfx_name):
		return _sheets[vfx_name]
	var s := VfxSheet.load_pair("%s/%s" % [DIR, vfx_name])
	if s:
		_sheets[vfx_name] = s
	return s

static func play(parent: Node, vfx_name: String, pos: Vector2, flip := false, element := "", scale_factor := 1.0) -> VfxPlayer:
	var name := vfx_name
	if element != "" and FileAccess.file_exists("%s/%s-%s.json" % [DIR, vfx_name, element]):
		name = "%s-%s" % [vfx_name, element]
	var s := get_sheet(name)
	if s == null:
		return null
	return VfxPlayer.spawn(parent, s, pos, flip, bool(ADDITIVE.get(vfx_name, true)), scale_factor)

static func play_for(parent: Node, vfx_name: String, pos: Vector2, flip := false) -> VfxPlayer:
	# Đổi palette theo linh căn nhân vật (dị hệ trước, rồi hệ chính) — design/01 §8.
	var candidates := []
	if GameState.active != null:
		var lc: Dictionary = GameState.active.linh_can
		for he in [str(lc.get("di", "")), str(lc.get("chinh", ""))]:
			if he != "" and FileAccess.file_exists("%s/%s-%s.json" % [DIR, vfx_name, he]):
				candidates.append(he)
	if candidates.is_empty():
		return play(parent, vfx_name, pos, flip)
	return play(parent, vfx_name, pos, flip, candidates[0])

static func vram_kb() -> int:
	var total := 0
	for k in _sheets:
		var t: Texture2D = _sheets[k].texture
		if t:
			total += t.get_width() * t.get_height() * 4
	return total / 1024
