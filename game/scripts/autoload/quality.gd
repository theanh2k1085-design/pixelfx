extends Node
## Quality (autoload) — phân hạng thiết bị + áp chất lượng tức thì (design/05-performance-android.md).

enum Tier { LOW, MID, HIGH }

var tier: int = Tier.MID

func _ready() -> void:
	auto_detect()
	apply()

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
