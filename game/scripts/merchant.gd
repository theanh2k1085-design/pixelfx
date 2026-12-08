extends Node2D
## Merchant — thương nhân đứng trong nhà làng Vân Khê (bán nguyên liệu/đan,
## mua lại chiến lợi phẩm). Vẽ bằng _draw (nón lá + áo choàng), chạm/R để mở tiệm.

class_name Merchant

signal activated

const INTERACT_DIST := 96.0

var player: Node2D = null
var _hint: Label = null

func _ready() -> void:
	var area := Area2D.new()
	var shape := CollisionShape2D.new()
	var circle := CircleShape2D.new()
	circle.radius = 50.0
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
	_hint.text = "🛒 Mua bán [R / chạm]"
	_hint.position = Vector2(-66, -100)
	_hint.add_theme_font_size_override("font_size", 10)
	_hint.add_theme_color_override("font_color", Color8(160, 230, 180))
	_hint.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_hint.visible = false
	add_child(_hint)
	player = get_tree().get_first_node_in_group("player")

func _process(_d: float) -> void:
	_hint.visible = player != null and global_position.distance_to(player.global_position) < INTERACT_DIST

func _draw() -> void:
	# bóng
	draw_circle(Vector2(0, 2), 20.0, Color(0, 0, 0, 0.2))
	# áo choàng
	draw_colored_polygon(PackedVector2Array([Vector2(-14, -4), Vector2(14, -4),
		Vector2(10, -40), Vector2(-10, -40)]), Color8(96, 70, 120))
	# tay áo
	draw_rect(Rect2(-18, -34, 6, 18), Color8(80, 58, 104))
	draw_rect(Rect2(12, -34, 6, 18), Color8(80, 58, 104))
	# đầu
	draw_circle(Vector2(0, -50), 10.0, Color8(222, 190, 152))
	# nón lá
	draw_colored_polygon(PackedVector2Array([Vector2(-22, -56), Vector2(22, -56),
		Vector2(0, -70)]), Color8(196, 168, 108))
	draw_rect(Rect2(-22, -58, 44, 3), Color8(160, 132, 82))
	# mắt
	draw_circle(Vector2(-4, -50), 1.6, Color8(40, 30, 30))
	draw_circle(Vector2(4, -50), 1.6, Color8(40, 30, 30))
