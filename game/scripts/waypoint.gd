extends Node2D
## Waypoint — đá dịch chuyển: vòng rune vẽ _draw, chạm khi tới gần để dịch chuyển
## sang cổng còn lại (kèm VFX portal). Đứng trong bán kính 80px là dùng được.

class_name Waypoint

signal used(target: Waypoint)

const INTERACT_DIST := 80.0

var target: Waypoint = null
var player: Node2D = null
var _hint: Label = null
var _t := 0.0

func _ready() -> void:
	var area := Area2D.new()
	var shape := CollisionShape2D.new()
	var circle := CircleShape2D.new()
	circle.radius = 46.0
	shape.shape = circle
	shape.position = Vector2(0, -16)
	area.add_child(shape)
	area.input_pickable = true
	area.input_event.connect(func(_v, e, _s):
		if (e is InputEventMouseButton or e is InputEventScreenTouch) and e.pressed:
			_try_use())
	add_child(area)

	_hint = Label.new()
	_hint.text = "✨ Dịch chuyển"
	_hint.position = Vector2(-52, -92)
	_hint.add_theme_font_size_override("font_size", 10)
	_hint.add_theme_color_override("font_color", Color8(180, 220, 255))
	_hint.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hint.visible = false
	add_child(_hint)
	player = get_tree().get_first_node_in_group("player")

func _try_use() -> void:
	if target == null or player == null:
		return
	if global_position.distance_to(player.global_position) > INTERACT_DIST:
		return
	VfxLibrary.play(get_parent(), "portal", global_position + Vector2(0, -30))
	VfxLibrary.play(get_parent(), "portal", target.global_position + Vector2(0, -30))
	Sfx.play("levelup", -8.0)
	player.global_position = target.global_position
	get_tree().call_group("camera", "recenter")
	used.emit(target)

func _process(delta: float) -> void:
	_t += delta
	queue_redraw()
	_hint.visible = player != null and global_position.distance_to(player.global_position) < INTERACT_DIST

func _draw() -> void:
	# vòng rune trên đất + tinh thể giữa
	var glow := 0.55 + 0.25 * sin(_t * 2.4)
	draw_circle(Vector2(0, 0), 34.0, Color(0.35, 0.6, 1.0, 0.16 + 0.1 * glow))
	draw_arc(Vector2(0, 0), 30.0, 0.0, TAU, 40, Color8(120, 190, 255, 200), 2.0)
	draw_arc(Vector2(0, 0), 22.0, 0.0, TAU, 32, Color8(90, 150, 230, 150), 1.5)
	for i in 6:
		var a := _t * 0.6 + TAU * i / 6.0
		draw_circle(Vector2(cos(a), sin(a)) * 30.0, 3.0, Color8(170, 220, 255, 220))
	draw_colored_polygon(PackedVector2Array([Vector2(0, -46), Vector2(9, -22),
		Vector2(0, -12), Vector2(-9, -22)]), Color8(130, 200, 255, 230))
	draw_circle(Vector2(0, -28), 5.0, Color8(220, 240, 255, 240))
