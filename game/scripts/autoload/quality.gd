extends Node
## Quality (autoload) — phân hạng thiết bị + áp chất lượng tức thì (design/05-performance-android.md).

enum Tier { LOW, MID, HIGH }

signal tier_changed(msg: String)

var tier: int = Tier.MID

# --- chất lượng tự thích ứng: FPS thấp kéo dài → tự hạ 1 bậc (không tự nâng) ---
var _fps_accum := 0.0
var _fps_frames := 0
var _adapt_t := 8.0               # cho game ấm 8s đầu rồi mới đo
var _auto_dropped := 0

func _ready() -> void:
	auto_detect()
	apply()

func _process(delta: float) -> void:
	_fps_accum += delta
	_fps_frames += 1
	_adapt_t -= delta
	if _adapt_t > 0.0:
		return
	_adapt_t = 5.0
	if _fps_accum > 0.5 and _fps_frames > 10:
		var avg := _fps_frames / _fps_accum
		if avg < 26.0 and tier != Tier.LOW and _auto_dropped < 2:
			tier = maxi(Tier.LOW, tier - 1)
			_auto_dropped += 1
			apply()
			tier_changed.emit("FPS thấp (%.0f) — tự hạ đồ hoạ xuống %s" % [avg, tier_name()])
	_fps_accum = 0.0
	_fps_frames = 0

func auto_detect() -> void:
	# Benchmark 10 giây sẽ thay heuristic này ở milestone M1; tạm thời dựa theo model.
	var model := OS.get_model_name()
	if OS.get_name() == "Android":
		tier = Tier.MID if model != "" else Tier.LOW   # giả định thiết bị lạ = máy yếu
	else:
		tier = Tier.HIGH                                 # desktop/editor = thử max
	print("[Quality] Tier: %s (model: %s)" % [tier_name(), model])

func tier_name() -> String:
	match tier:
		Tier.LOW: return "Thấp"
		Tier.HIGH: return "Cao"
	return "Trung"

func cycle_tier() -> void:
	tier = (tier + 1) % 3
	_auto_dropped = 0
	apply()

func apply() -> void:
	match tier:
		Tier.LOW:
			Engine.max_fps = 30
			get_tree().call_group("motes", "set_budget", 0.25)
			get_tree().call_group("lights", "set_shadow_enabled", false)
			get_tree().call_group("hero_lights", "set_shadow_enabled", false)
			get_tree().call_group("weather_heavy", "set_visible", false)   # mưa dày: tắt ở máy yếu
		Tier.MID:
			Engine.max_fps = 60
			get_tree().call_group("motes", "set_budget", 0.7)
			get_tree().call_group("lights", "set_shadow_enabled", false)
			get_tree().call_group("hero_lights", "set_shadow_enabled", true)
			get_tree().call_group("weather_heavy", "set_visible", true)
		Tier.HIGH:
			Engine.max_fps = 60
			get_tree().call_group("motes", "set_budget", 1.0)
			get_tree().call_group("lights", "set_shadow_enabled", true)
			get_tree().call_group("hero_lights", "set_shadow_enabled", true)
			get_tree().call_group("weather_heavy", "set_visible", true)
	print("[Quality] Áp dụng tier %s (max_fps=%d)" % [tier_name(), Engine.max_fps])
