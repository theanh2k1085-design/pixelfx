class_name VfxSheet
extends RefCounted
## Một sprite sheet VFX từ pixelfx (PNG + JSON Aseprite-style, xem design/01 §8).
## JSON: frames[].frame {x,y,w,h}, frames[].duration (ms), meta.pixelfx {loop, pivot, frameSize}.

var name := ""
var display_name := ""
var texture: Texture2D = null
var frames := []                 # [{rect: Rect2, duration_ms: float}]
var loop := false
var pivot := Vector2.ZERO        # điểm neo trong frame (px)
var frame_size := Vector2.ZERO

static func load_pair(base_path: String) -> VfxSheet:
	var json_text := FileAccess.get_file_as_string(base_path + ".json")
	if json_text.is_empty():
		push_error("[Vfx] Không đọc được: %s.json" % base_path)
		return null
	var data = JSON.parse_string(json_text)
	if typeof(data) != TYPE_DICTIONARY or not data.has("frames"):
		push_error("[Vfx] JSON sai format: %s.json" % base_path)
		return null
	var s := VfxSheet.new()
	s.name = base_path.get_file()
	s.texture = load(base_path + ".png")
	if s.texture == null:
		push_error("[Vfx] Không tải được texture: %s.png" % base_path)
		return null
	for f in data["frames"]:
		var r: Dictionary = f["frame"]
		s.frames.append({
			"rect": Rect2(float(r.x), float(r.y), float(r.w), float(r.h)),
			"duration_ms": maxf(8.0, float(f.get("duration", 33))),
		})
	var pf: Dictionary = data.get("meta", {}).get("pixelfx", {})
	s.display_name = str(pf.get("name", s.name))
	s.loop = bool(pf.get("loop", false))
	var pv = pf.get("pivot", [0, 0])
	s.pivot = Vector2(float(pv[0]), float(pv[1]))
	var fs = pf.get("frameSize", [0, 0])
	s.frame_size = Vector2(float(fs[0]), float(fs[1]))
	return s

func duration_ms() -> float:
	var total := 0.0
	for f in frames:
		total += f.duration_ms
	return total
