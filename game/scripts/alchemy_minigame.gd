extends Control
## AlchemyMiniGame — luyện đan: canh lửa 3 lần (kim quét qua thanh, bấm khi vào
## vùng xanh). Số lần trúng = chất lượng đan (0–3). Thuần Control + _draw, không .tscn.

class_name AlchemyMiniGame

signal finished(success: bool, quality: int)

const NEEDLE_SPEED := 1.15        # nhịp quét / giây
const ZONE_W := 0.18              # bề rộng vùng xanh (tỷ lệ thanh)

var recipe := {}                  # dòng từ content/recipes.json
var _phase := "intro"             # intro → fire → done
var _round := 0
var _hits := 0
var _needle := 0.0
var _needle_dir := 1.0
var _zones: Array = []            # tâm vùng xanh của vòng hiện tại (0..1)
var _rng := RandomNumberGenerator.new()
var _fire_btn: Button = null
var _info: Label = null
var _bar: _Bar = null

class _Bar extends Control:
	var mini = null
	func _process(_d: float) -> void:
		queue_redraw()
	func _draw() -> void:
		var m = mini
		if m == null:
			return
		var w := size.x
		draw_rect(Rect2(0, 6, w, 22), Color8(46, 38, 64), true)
		for z in m._zones:
			draw_rect(Rect2((z - m.ZONE_W * 0.5) * w, 6, m.ZONE_W * w, 22), Color8(86, 170, 110), true)
		var nx: float = m._needle * w
		draw_rect(Rect2(nx - 2, 0, 4, 34), Color8(240, 230, 200), true)

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	_rng.randomize()
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(460, 264)
	panel.position = Vector2(90, 44)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(30, 24, 26, 246)
	sb.border_color = Color8(216, 140, 60)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 8)
	panel.add_child(v)

	var title := Label.new()
	title.text = "🔥 ĐAN LÔ"
	title.add_theme_font_size_override("font_size", 15)
	title.add_theme_color_override("font_color", Color8(240, 180, 100))
	v.add_child(title)

	_info = Label.new()
	_info.custom_minimum_size = Vector2(430, 64)
	_info.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_info.add_theme_font_size_override("font_size", 11)
	v.add_child(_info)

	_bar = _Bar.new()
	_bar.mini = self
	_bar.custom_minimum_size = Vector2(430, 36)
	v.add_child(_bar)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	v.add_child(row)
	_fire_btn = Button.new()
	_fire_btn.text = "Canh lửa! (SPACE)"
	_fire_btn.custom_minimum_size = Vector2(180, 46)
	_fire_btn.pressed.connect(_on_fire)
	row.add_child(_fire_btn)
	var cancel := Button.new()
	cancel.text = "✕ Đóng lò"
	cancel.custom_minimum_size = Vector2(130, 46)
	cancel.pressed.connect(func():
		finished.emit(false, 0)
		queue_free())
	row.add_child(cancel)

	_show_intro()

func _show_intro() -> void:
	_phase = "intro"
	var lines := PackedStringArray(["Công thức: %s" % str(recipe.get("name", "")),
		str(recipe.get("desc", "")), "",
		"Nguyên liệu đã ném vào lò. Canh lửa 3 lần — trúng vùng xanh càng nhiều, đan càng tốt."])
	_info.text = "\n".join(lines)
	_fire_btn.text = "Bắt đầu nấu ▸"

func _start_fire() -> void:
	_phase = "fire"
	_round = 0
	_hits = 0
	_next_round()

func _next_round() -> void:
	_zones = [_rng.randf_range(0.25, 0.75)]
	if _round >= 1:
		_zones.append(_rng.randf_range(0.15, 0.85))
	_needle = 0.0
	_needle_dir = 1.0
	_fire_btn.text = "Canh lửa! (SPACE)"
	_info.text = "Vòng %d/3 — bấm khi kim vào vùng xanh." % (_round + 1)

func _on_fire() -> void:
	match _phase:
		"intro":
			_start_fire()
		"fire":
			var ok := false
			for z in _zones:
				if absf(_needle - z) <= ZONE_W * 0.5:
					ok = true
					break
			if ok:
				_hits += 1
				Sfx.play("click", -2.0)
			else:
				Sfx.play("hit", -6.0)
			_round += 1
			if _round >= 3:
				_show_done()
			else:
				_next_round()
		"done":
			finished.emit(_hits >= 2, _hits)
			queue_free()

func _show_done() -> void:
	_phase = "done"
	var ok := _hits >= 2
	_info.text = ("✅ Trúng %d/3 — lửa ổn, đan thành hình!" % _hits) if ok \
		else ("❌ Trúng %d/3 — lửa yếu, lò sắp nổ..." % _hits)
	_fire_btn.text = "Nhận đan ▸" if ok else "Xem kết cục ▸"

func _process(delta: float) -> void:
	if _phase != "fire":
		return
	_needle += _needle_dir * NEEDLE_SPEED * delta
	if _needle >= 1.0:
		_needle = 1.0
		_needle_dir = -1.0
	elif _needle <= 0.0:
		_needle = 0.0
		_needle_dir = 1.0

func _unhandled_key_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode == KEY_SPACE:
			_on_fire()
			get_viewport().set_input_as_handled()
