extends Node
## TimeOfDay (autoload) — giờ trong ngày + 5 keyframe màu trời/đèn (design/01-art-lighting.md §5.3).
## Nội suy mượt giữa keyframe; hue dịch nhỏ để pixel art không vỡ màu.

@export var day_seconds := 600.0        # 10 phút thật = 1 ngày trong game

var hour := 8.0                         # 0..24

# 5 keyframe: rạng đông → sáng sớm → trưa → chiều tà → đêm
const KEYS := [
	{"h": 5.0,  "sky": Color(0.55, 0.52, 0.62), "mod": Color(0.82, 0.76, 0.84), "light": 0.75},
	{"h": 8.0,  "sky": Color(0.62, 0.74, 0.86), "mod": Color(0.96, 0.94, 0.92), "light": 1.00},
	{"h": 12.0, "sky": Color(0.60, 0.80, 0.92), "mod": Color(1.00, 1.00, 0.98), "light": 1.15},
	{"h": 17.5, "sky": Color(0.92, 0.66, 0.48), "mod": Color(1.00, 0.82, 0.62), "light": 1.05},
	{"h": 21.0, "sky": Color(0.12, 0.15, 0.28), "mod": Color(0.38, 0.42, 0.62), "light": 0.55},
	{"h": 24.0, "sky": Color(0.55, 0.52, 0.62), "mod": Color(0.82, 0.76, 0.84), "light": 0.75}, # = key 0
]

func _process(delta: float) -> void:
	hour = fposmod(hour + delta * 24.0 / day_seconds, 24.0)

func set_hour(h: float) -> void:
	hour = fposmod(h, 24.0)

func is_night() -> bool:
	# đêm 18:00–05:00 (music chuyển night_loop 18:00, ngày trở lại 05:00)
	return hour >= 18.0 or hour < 5.0

func hour_label() -> String:
	var h := int(hour)
	var m := int(fmod(hour, 1.0) * 60.0)
	return "%02d:%02d" % [h, m]

func sky_color() -> Color:
	return _lerp_key("sky")

func world_modulate() -> Color:
	return _lerp_key("mod")

func light_energy() -> float:
	return _lerp_key_float("light")

func _bracket() -> Array:
	for i in KEYS.size() - 1:
		if hour >= KEYS[i]["h"] and hour <= KEYS[i + 1]["h"]:
			return [KEYS[i], KEYS[i + 1]]
	return [KEYS[0], KEYS[1]]

func _t() -> float:
	var b := _bracket()
	var span: float = b[1]["h"] - b[0]["h"]
	return 0.0 if span <= 0.0 else (hour - b[0]["h"]) / span

func _lerp_key(key: String) -> Color:
	var b := _bracket()
	return (b[0][key] as Color).lerp(b[1][key] as Color, _t())

func _lerp_key_float(key: String) -> float:
	var b := _bracket()
	return lerpf(b[0][key], b[1][key], _t())
