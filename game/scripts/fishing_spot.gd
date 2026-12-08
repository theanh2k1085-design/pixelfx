extends Node2D
## FishingSpot — điểm câu cá trên bờ sông: sóng nước vẽ _draw, chạm/E để mở
## mini-game giật cần. Chunk tự đặt trên ô cát sát nước (tối đa 2/chunk).

class_name FishingSpot

signal activated

const INTERACT_DIST := 96.0

var player: Node2D = null
var _hint: Label = null
var _t := 0.0

func _ready() -> void:
	add_to_group("fishing_spots")
	var area := Area2D.new()
	var shape := CollisionShape2D.new()
	var circle := CircleShape2D.new()
	circle.radius = 48.0
	shape.shape = circle
	shape.position = Vector2(0, -10)
	area.add_child(shape)
	area.input_pickable = true
	area.input_event.connect(func(_v, e, _s):
		if (e is InputEventMouseButton or e is InputEventScreenTouch) and e.pressed:
			_try_use())
	add_child(area)

	_hint = Label.new()
	_hint.text = "🎣 Câu cá [E / chạm]"
	_hint.position = Vector2(-58, -76)
	_hint.add_theme_font_size_override("font_size", 10)
	_hint.add_theme_color_override("font_color", Color8(150, 220, 255))
	_hint.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hint.visible = false
	add_child(_hint)
	player = get_tree().get_first_node_in_group("player")

func _try_use() -> void:
	if player == null or global_position.distance_to(player.global_position) > INTERACT_DIST:
		return
	var ui := get_tree().get_first_node_in_group("ui_root")
	if ui:
		var mg := FishingMiniGame.new()
		ui.add_child(mg)
		Sfx.play("pickup", -6.0)

func _process(delta: float) -> void:
	_t += delta
	queue_redraw()
	_hint.visible = player != null and global_position.distance_to(player.global_position) < INTERACT_DIST

func _draw() -> void:
	# 3 vòng sóng lan
	for i in 3:
		var r := fmod(_t * 16.0 + i * 13.0, 34.0)
		draw_arc(Vector2(0, 0), r, 0.0, TAU, 24, Color(0.6, 0.85, 1.0, 0.5 * (1.0 - r / 34.0)), 1.5)
	draw_circle(Vector2(0, 0), 3.0, Color8(220, 240, 255, 230))
