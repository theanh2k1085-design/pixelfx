extends Camera2D
## FreeCamera2D — camera tự do cảm ứng: chụm 2 ngón zoom, vuốt 1 ngón ngắm cảnh,
## double-tap / nút ⌂ quay về nhân vật, pixel snap chống nhòe (design/03 §4).

class_name FreeCamera2D

@export var zoom_min := 0.5
@export var zoom_max := 4.0
@export var free_radius := 1400.0     # giới hạn kéo tự do quanh nhân vật

var follow_target: Node2D = null
var free_look := false

var _touches := {}                    # index -> position (màn hình)
var _pinch_last := -1.0
var _zoom_target := 1.0
var _last_tap_msec := -1000
var _last_tap_pos := Vector2.ZERO
var _mouse_dragging := false
var _shake_str := 0.0
var _shake_t := 0.0

func shake(strength: float, dur: float) -> void:
	# rung máy ảnh (đòn đánh / lôi kiếp) — offset nguyên giữ pixel sắc
	_shake_str = maxf(_shake_str, strength)
	_shake_t = maxf(_shake_t, dur)

func _ready() -> void:
	position_smoothing_enabled = false   # tự damping trong _process

func _unhandled_input(e: InputEvent) -> void:
	if e is InputEventScreenTouch:
		if e.pressed:
			_touches[e.index] = e.position
			# double-tap = quay về nhân vật
			var now := Time.get_ticks_msec()
			if e.index == 0 and now - _last_tap_msec < 300 and e.position.distance_to(_last_tap_pos) < 48:
				recenter()
				_last_tap_msec = -1000
			else:
				_last_tap_msec = now
				_last_tap_pos = e.position
		else:
			_touches.erase(e.index)
			_pinch_last = -1.0
			if _touches.is_empty():
				_snap_zoom()
		get_viewport().set_input_as_handled()
	elif e is InputEventScreenDrag:
		_touches[e.index] = e.position
		match _touches.size():
			1:
				free_look = true
				_pan(-e.relative / zoom.x)
			2:
				var pts := _touches.values()
				var d: float = pts[0].distance_to(pts[1])
				if _pinch_last > 0.0 and d > 0.0:
					_zoom_target = clampf(_zoom_target * _pinch_last / d, zoom_min, zoom_max)
				_pinch_last = d
		get_viewport().set_input_as_handled()
	elif e is InputEventMouseButton:
		# chuột (test trên desktop): cuộn = zoom, giữ trái = kéo cảnh
		if e.pressed:
			if e.button_index == MOUSE_BUTTON_WHEEL_UP:
				_zoom_target = clampf(_zoom_target * 1.1, zoom_min, zoom_max)
				_snap_zoom()
			elif e.button_index == MOUSE_BUTTON_WHEEL_DOWN:
				_zoom_target = clampf(_zoom_target / 1.1, zoom_min, zoom_max)
				_snap_zoom()
			elif e.button_index == MOUSE_BUTTON_LEFT:
				_mouse_dragging = true
		else:
			if e.button_index == MOUSE_BUTTON_LEFT:
				_mouse_dragging = false
				_snap_zoom()
	elif e is InputEventMouseMotion and _mouse_dragging:
		free_look = true
		_pan(-e.relative / zoom.x)

func _process(delta: float) -> void:
	# zoom mượt (nội suy mũ — không phụ thuộc framerate)
	var k := 1.0 - exp(-10.0 * delta)
	zoom = zoom.lerp(Vector2.ONE * _zoom_target, k)
	# follow có damping
	if not free_look and follow_target:
		global_position = global_position.lerp(follow_target.global_position, 1.0 - exp(-6.0 * delta))
	# pixel snap theo pixel ảo 640×360 — chống rung viền sprite
	global_position = global_position.round()
	# rung camera (offset nguyên — giữ pixel sắc)
	if _shake_t > 0.0:
		_shake_t -= delta
		if _shake_t <= 0.0:
			_shake_t = 0.0
			_shake_str = 0.0
			offset = Vector2.ZERO
		else:
			var s := _shake_str * clampf(_shake_t / 0.35, 0.0, 1.0)
			offset = Vector2(randf_range(-s, s), randf_range(-s, s)).round()
	else:
		offset = Vector2.ZERO

func _pan(delta_world: Vector2) -> void:
	var target := follow_target.global_position if follow_target else Vector2.ZERO
	global_position = _clamp_to_radius(global_position + delta_world, target)

func _clamp_to_radius(p: Vector2, center: Vector2) -> Vector2:
	var offset := p - center
	if offset.length() > free_radius:
		offset = offset.normalized() * free_radius
	return center + offset

func _snap_zoom() -> void:
	# eased snap về bội số nguyên gần nhất nếu chênh < 8% — ảnh nét khi đứng yên (design/03 §4.2)
	for z in [0.5, 0.75, 1.0, 1.5, 2.0, 3.0, 4.0]:
		if absf(_zoom_target - z) / z < 0.08:
			_zoom_target = z
			return

func recenter() -> void:
	free_look = false
	if follow_target:
		global_position = follow_target.global_position

func zoom_target() -> float:
	return _zoom_target
