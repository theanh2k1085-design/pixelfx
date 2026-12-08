extends Control
## Minimap — bản đồ nhỏ góc phải: người chơi (mũi tên hướng), bạn đồng hành,
## yêu thú (đỏ), vật phẩm (xanh), làng (vàng). Vẽ bằng _draw, cập nhật 4 lần/giây.

class_name Minimap

const SIZE := 96.0
const WORLD_PER_PX := 12.0        # 1 px minimap = 12 px thế giới → thấy ~1150 px quanh mình
const HOME := Vector2(64, 304)    # khu nhà chunk (0,0)

var player: Node2D = null

func _ready() -> void:
	custom_minimum_size = Vector2(SIZE, SIZE)
	mouse_filter = Control.MOUSE_FILTER_IGNORE

func _process(_d: float) -> void:
	queue_redraw()

func _to_map(world_pos: Vector2, origin: Vector2) -> Vector2:
	return Vector2(SIZE, SIZE) * 0.5 + (world_pos - origin) / WORLD_PER_PX

func _dot(world_pos: Vector2, origin: Vector2, color: Color, r: float) -> void:
	draw_circle(_to_map(world_pos, origin), r, color)

func _draw() -> void:
	draw_rect(Rect2(Vector2.ZERO, Vector2(SIZE, SIZE)), Color(0.05, 0.07, 0.12, 0.62), true)
	draw_rect(Rect2(Vector2.ZERO, Vector2(SIZE, SIZE)), Color8(201, 162, 39, 200), false, 1.0)
	if player == null:
		return
	var origin: Vector2 = player.global_position
	_dot(HOME, origin, Color8(230, 190, 90), 3.0)                    # làng Vân Khê
	for poi in get_tree().get_nodes_in_group("map_poi"):
		_dot(poi.global_position, origin, Color8(150, 220, 255), 3.0)  # đan lô/tiệm/cổng
	for e in get_tree().get_nodes_in_group("enemies"):
		_dot(e.global_position, origin, Color8(230, 90, 80), 2.0)     # yêu thú
	for p in get_tree().get_nodes_in_group("pickups"):
		_dot(p.global_position, origin, Color8(110, 220, 240), 1.5)   # vật phẩm
	for n in get_tree().get_nodes_in_group("companions"):
		_dot(n.global_position, origin, Color8(255, 230, 120), 2.5)   # bạn đồng hành
	# người chơi: mũi tên hướng ở giữa
	var dir := Vector2.DOWN
	if player.has_method("facing_dir"):
		dir = player.facing_dir()
	var c := Vector2(SIZE, SIZE) * 0.5
	var pts := PackedVector2Array([c + dir * 6.0,
		c + dir.rotated(2.5) * 5.0, c + dir.rotated(-2.5) * 5.0])
	draw_colored_polygon(pts, Color(1, 1, 1, 0.95))
