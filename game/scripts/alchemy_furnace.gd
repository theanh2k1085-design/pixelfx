extends Node2D
## AlchemyFurnace — đan lô đặt trước nhà làng Vân Khê. Vẽ bằng _draw + ánh lửa
## nhấp nháy; hiện gợi ý khi player tới gần; bấm/chạm vào lò (Area2D) để mở mini-game.

class_name AlchemyFurnace

signal activated

const INTERACT_DIST := 96.0

var player: Node2D = null
var _hint: Label = null
var _flick := 0.0

func _ready() -> void:
	var area := Area2D.new()
	var shape := CollisionShape2D.new()
	var circle := CircleShape2D.new()
	circle.radius = 52.0
	shape.shape = circle
	shape.position = Vector2(0, -18)
	area.add_child(shape)
	area.input_pickable = true
	area.input_event.connect(func(_v, e, _s):
		if e is InputEventMouseButton and e.pressed:
			activated.emit()
		elif e is InputEventScreenTouch and e.pressed:
			activated.emit())
	add_child(area)

	_hint = Label.new()
	_hint.text = "🔥 Luyện đan [E / chạm]"
	_hint.position = Vector2(-70, -86)
	_hint.add_theme_font_size_override("font_size", 10)
	_hint.add_theme_color_override("font_color", Color8(255, 210, 130))
	_hint.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hint.visible = false
	add_child(_hint)
	player = get_tree().get_first_node_in_group("player")

func _process(delta: float) -> void:
	_flick += delta
	var near := player != null and global_position.distance_to(player.global_position) < INTERACT_DIST
	_hint.visible = near
	if near:
		queue_redraw()   # chỉ tốn redraw khi đứng gần lò

func _draw() -> void:
	# chân + thân nồi
	draw_rect(Rect2(-20, -6, 6, 12), Color8(60, 46, 40))
	draw_rect(Rect2(14, -6, 6, 12), Color8(60, 46, 40))
	draw_circle(Vector2(0, -22), 26.0, Color8(84, 66, 62))          # bụng lò
	draw_circle(Vector2(0, -30), 22.0, Color8(104, 82, 72))
	draw_rect(Rect2(-16, -48, 32, 8), Color8(70, 54, 48))           # miệng
	# lửa trong lò — nhấp nháy nhẹ
	var glow := 0.55 + 0.2 * sin(_flick * 6.0) + 0.1 * sin(_flick * 13.0)
	draw_circle(Vector2(0, -40), 11.0, Color(1.0, 0.55, 0.2, clampf(glow, 0.2, 0.95)))
	draw_circle(Vector2(0, -40), 6.0, Color(1.0, 0.85, 0.4, clampf(glow, 0.2, 1.0)))
	# bóng
	draw_circle(Vector2(0, 2), 24.0, Color(0, 0, 0, 0.2))
