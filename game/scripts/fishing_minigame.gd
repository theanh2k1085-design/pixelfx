extends Control
## FishingMiniGame — giật cần 2 vòng: kim quét thanh, bấm khi vào vùng xanh.
#  Trúng → cá (Linh Ngư/Kim Ngư) + tu vi; trượt → cá thoát. Tự trao thưởng.

class_name FishingMiniGame

const NEEDLE_SPEED := 1.3
const ZONE_W := 0.16

var _round := 0
var _hits := 0
var _needle := 0.0
var _needle_dir := 1.0
var _zone := 0.5
var _rng := RandomNumberGenerator.new()
var _info: Label = null
var _btn: Button = null
var _bar: _Bar = null
var _done := false

class _Bar extends Control:
	var mini = null
	func _process(_d: float) -> void:
		queue_redraw()
	func _draw() -> void:
		var m = mini
		if m == null:
			return
		var w := size.x
		draw_rect(Rect2(0, 6, w, 22), Color8(30, 44, 62), true)
		draw_rect(Rect2((m._zone - m.ZONE_W * 0.5) * w, 6, m.ZONE_W * w, 22), Color8(90, 190, 220), true)
		draw_rect(Rect2(m._needle * w - 2, 0, 4, 34), Color8(240, 240, 230), true)

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	_rng.randomize()
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.55)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(420, 220)
	panel.position = Vector2(110, 70)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(22, 34, 46, 246)
	sb.border_color = Color8(110, 190, 230)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 8)
	panel.add_child(v)

	var title := Label.new()
	title.text = "🎣 GIẬT CẦN"
	title.add_theme_font_size_override("font_size", 15)
	title.add_theme_color_override("font_color", Color8(150, 215, 250))
	v.add_child(title)

	_info = Label.new()
	_info.custom_minimum_size = Vector2(390, 40)
	_info.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_info.add_theme_font_size_override("font_size", 11)
	_info.text = "2 lần giật cần — bấm khi kim vào vùng xanh."
	v.add_child(_info)

	_bar = _Bar.new()
	_bar.mini = self
	_bar.custom_minimum_size = Vector2(390, 36)
	v.add_child(_bar)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	v.add_child(row)
	_btn = Button.new()
	_btn.text = "Giật cần! (SPACE)"
	_btn.custom_minimum_size = Vector2(180, 46)
	_btn.pressed.connect(_on_pull)
	row.add_child(_btn)
	var close := Button.new()
	close.text = "✕ Cuộn dây"
	close.custom_minimum_size = Vector2(130, 46)
	close.pressed.connect(queue_free)
	row.add_child(close)

	_next_round()

func _next_round() -> void:
	_zone = _rng.randf_range(0.25, 0.75)
	_needle = 0.0
	_needle_dir = 1.0
	_info.text = "Vòng %d/2 — chờ kim vào vùng xanh rồi giật!" % (_round + 1)

func _on_pull() -> void:
	if _done:
		queue_free()
		return
	if absf(_needle - _zone) <= ZONE_W * 0.5:
		_hits += 1
		Sfx.play("pickup", -2.0)
	else:
		Sfx.play("hit", -6.0)
	_round += 1
	if _round >= 2:
		_show_result()
	else:
		_next_round()

func _show_result() -> void:
	_done = true
	if _hits > 0:
		var fish := "ca_vang" if _hits >= 2 or _rng.randf() < 0.25 else "ca_linh"
		var n := _hits
		GameState.add_item(fish, n)
		if GameState.active:
			GameState.active.tu_vi += 10.0 * _hits
		var item := ContentDB.item(fish)
		_info.text = "✅ Trúng %d/2 — câu được %s ×%d (+%d tu vi)!" % [_hits, str(item.get("name", fish)), n, 10 * _hits]
		Sfx.play("craft", -4.0)
	else:
		_info.text = "❌ Trượt cả 2 — cá bơi mất rồi..."
		Sfx.play("faint", -8.0)
	_btn.text = "Xong ▸"

func _process(delta: float) -> void:
	if _done:
		return
	_needle += _needle_dir * NEEDLE_SPEED * delta
	if _needle >= 1.0:
		_needle = 1.0
		_needle_dir = -1.0
	elif _needle <= 0.0:
		_needle = 0.0
		_needle_dir = 1.0

func _unhandled_key_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_SPACE:
		_on_pull()
		get_viewport().set_input_as_handled()
