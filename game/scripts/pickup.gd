extends Node2D
## Pickup — vật phẩm nhặt trong thế giới (linh thạch, linh thảo) — design/04 §1 (vòng lặp ngắn).
## Tự nhặt khi player tới gần, biến mất + hồi sinh sau 45 giây.

class_name Pickup

const COLLECT_DIST := 30.0
const RESPAWN_SEC := 45.0

var item_id := "linh_thach_ha"
var amount := 1

var _player: Node2D = null
var _respawn_t := 0.0
var _active := true
var _bob_t := 0.0

func setup(id: String, n: int) -> void:
	item_id = id
	amount = n

func _ready() -> void:
	add_to_group("pickups")            # minimap nhọn xanh
	_player = get_tree().get_first_node_in_group("player")

func _process(delta: float) -> void:
	if not _active:
		_respawn_t -= delta
		if _respawn_t <= 0.0:
			_active = true
			visible = true
		return
	_bob_t += delta
	queue_redraw()
	if _player and global_position.distance_to(_player.global_position) < COLLECT_DIST:
		_collect()

func _collect() -> void:
	_active = false
	visible = false
	_respawn_t = RESPAWN_SEC
	GameState.add_item(item_id, amount)
	var item := ContentDB.item(item_id)
	FloatText.spawn(get_parent(), global_position, "+%d %s" % [amount, str(item.get("name", item_id))], Color8(150, 235, 255))
	VfxLibrary.play(get_parent(), "gem-spin", global_position + Vector2(0, -12))
	Sfx.play("pickup")

func _draw() -> void:
	var bob := sin(_bob_t * 2.2) * 2.0
	# bóng
	draw_circle(Vector2(0, 2), 7, Color(0, 0, 0, 0.22))
	if item_id == "linh_thach_ha":
		# linh thạch: khối ngọc phát sáng
		var pts := PackedVector2Array([Vector2(0, -18 + bob), Vector2(8, -8 + bob),
			Vector2(0, 4 + bob), Vector2(-8, -8 + bob)])
		draw_colored_polygon(pts, Color8(120, 210, 240))
		var pts2 := PackedVector2Array([Vector2(0, -18 + bob), Vector2(4, -10 + bob),
			Vector2(0, -2 + bob), Vector2(-4, -10 + bob)])
		draw_colored_polygon(pts2, Color8(210, 245, 255))
	else:
		# linh thảo: 3 nhánh lá
		for i in 3:
			var ang := -0.9 + i * 0.9
			var tip := Vector2(sin(ang) * 10, -14 - cos(ang) * 6 + bob)
			draw_line(Vector2(0, 2), tip, Color8(70, 140, 80), 2.0)
			draw_circle(tip, 4.0, Color8(110, 190, 110))
