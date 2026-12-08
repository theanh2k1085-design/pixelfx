class_name CharacterSprites
extends RefCounted
## Bộ frame sprite nhân vật từ assets/chars/<nam|nu>.png + _n.png (normal map).
## Bố cục sheet: cột 0/1 = idle A/B, hàng 0..3 = down/up/left/right (tools/gen_characters.py).

const FRAME := 64
const ROWS := {"down": 0, "up": 1, "left": 2, "right": 3}

static var _cache := {}

static func pick(female: bool) -> Dictionary:
	# trả { "down": [{"tex","norm"}, {"tex","norm"}], ... }
	var key := "nu" if female else "nam"
	if _cache.has(key):
		return _cache[key]
	var color: Texture2D = load("res://assets/chars/%s.png" % key)
	var norm: Texture2D = load("res://assets/chars/%s_n.png" % key)
	if color == null or norm == null:
		push_error("[CharSprites] Thiếu sheet: %s" % key)
		return {}
	var data := {}
	for dir_name in ROWS:
		var frames := []
		for col in 2:
			var region := Rect2(col * FRAME, ROWS[dir_name] * FRAME, FRAME, FRAME)
			var t := AtlasTexture.new()
			t.atlas = color
			t.region = region
			var n := AtlasTexture.new()
			n.atlas = norm
			n.region = region
			frames.append({"tex": t, "norm": n})
		data[dir_name] = frames
	_cache[key] = data
	return data
